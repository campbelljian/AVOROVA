using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Campbell.BattleAxLight
{
    internal sealed class EffectEngine
    {
        private sealed class Command
        {
            internal readonly EffectSpec Spec;
            internal readonly TaskCompletionSource<Lighting.Result> Applied = new TaskCompletionSource<Lighting.Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            internal Command(EffectSpec spec) { Spec=spec; }
        }
        private readonly object gate = new object();
        private Command current;
        private CancellationTokenSource cancellation;
        private Task worker;
        private bool running;
        internal Lighting.Result LastResult;
        internal double LastSeconds;
        internal event Action<string> Failed;

        internal async Task<Lighting.Result> ApplyAsync(Settings settings)
        {
            EffectSpec spec=new EffectSpec(settings);
            if(!settings.LightsEnabled||spec.Kind==EffectKind.Static)
            {
                await StopAsync();
                Settings output=settings.Copy();
                if(!output.LightsEnabled){output.Color="#000000";output.Brightness=0;}
                return await Task.Run(delegate { return Lighting.Apply(output); });
            }
            Command next=new Command(spec);
            lock(gate)
            {
                Command previous=Volatile.Read(ref current);
                if(previous!=null&&!previous.Applied.Task.IsCompleted) previous.Applied.TrySetCanceled();
                Volatile.Write(ref current,next);
                if(!running)
                {
                    if(cancellation!=null)cancellation.Dispose();
                    cancellation=new CancellationTokenSource();
                    CancellationToken token=cancellation.Token;
                    running=true;
                    worker=Task.Run(delegate { Run(token); });
                }
            }
            return await next.Applied.Task;
        }

        private void Run(CancellationToken token)
        {
            Lighting.Session session=null;
            Stopwatch clock=Stopwatch.StartNew();
            Exception failure=null;
            Command active=null;
            Rgb last=new Rgb();
            int lastBrightness=-1;
            try
            {
                session=Lighting.OpenSession();
                double origin=clock.Elapsed.TotalSeconds, deadline=origin;
                while(!token.IsCancellationRequested)
                {
                    Command next=Volatile.Read(ref current);
                    if(next!=active){active=next;origin=clock.Elapsed.TotalSeconds;}
                    double now=clock.Elapsed.TotalSeconds;
                    int brightness=active.Spec.Brightness;
                    Rgb rgb=brightness==0?new Rgb():active.Spec.Sample(now-origin);
                    // Always acknowledge a new application; otherwise write only changed output.
                    if(!active.Applied.Task.IsCompleted||brightness!=lastBrightness||rgb.R!=last.R||rgb.G!=last.G||rgb.B!=last.B)
                    {
                        session.SendColor(rgb.R,rgb.G,rgb.B,brightness);
                        last=rgb;lastBrightness=brightness;
                    }
                    if(!active.Applied.Task.IsCompleted) active.Applied.TrySetResult(session.CaptureResult().Copy());
                    // Time based animation; skip missed deadlines rather than queueing old frames.
                    deadline+=.04;
                    double after=clock.Elapsed.TotalSeconds;
                    if(deadline<after)deadline=after+.04;
                    int wait=(int)Math.Max(1,Math.Ceiling((deadline-after)*1000));
                    token.WaitHandle.WaitOne(wait);
                }
            }
            catch(Exception ex){failure=ex;}
            finally
            {
                if(session!=null)
                {
                    session.CaptureResult(); session.Dispose(); LastResult=session.Status.Copy();
                }
                LastSeconds=clock.Elapsed.TotalSeconds;
                lock(gate)
                {
                    running=false;
                    Command pending=Volatile.Read(ref current);
                    if(pending!=null&&!pending.Applied.Task.IsCompleted)
                        pending.Applied.TrySetException(failure??new OperationCanceledException("灯效已停止。"));
                }
            }
            if(failure!=null)
            {
                Action<string> handler=Failed;
                if(handler!=null)handler(failure.Message);
            }
        }

        internal async Task StopAsync()
        {
            Task wait;
            CancellationTokenSource source;
            lock(gate){wait=worker;source=cancellation;if(source!=null)source.Cancel();}
            if(wait!=null)await wait;
            lock(gate)
            {
                if(worker==wait){worker=null;cancellation=null;if(source!=null)source.Dispose();}
            }
        }
    }
}
