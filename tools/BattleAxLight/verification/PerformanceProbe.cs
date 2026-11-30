using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Campbell.BattleAxLight
{
    internal static class PerformanceProbe
    {
        [DllImport("kernel32.dll")]private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetProcessTimes(IntPtr handle,out long created,out long exited,out long kernel,out long user);
        [StructLayout(LayoutKind.Sequential)]private struct Io{public ulong ReadOps,WriteOps,OtherOps,ReadBytes,WriteBytes,OtherBytes;}
        [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetProcessIoCounters(IntPtr handle,out Io counters);
        private static long CpuTicks(){long c,e,k,u;if(!GetProcessTimes(GetCurrentProcess(),out c,out e,out k,out u))throw new Exception("GetProcessTimes failed");return k+u;}
        private static Io IoNow(){Io value;if(!GetProcessIoCounters(GetCurrentProcess(),out value))throw new Exception("GetProcessIoCounters failed");return value;}
        private static T Field<T>(object value,string name){return (T)value.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(value);}
        private sealed class Measurement
        {
            public string Mode;public double Seconds,CpuMilliseconds,CpuPercent,OneCorePercent,WorkingSetMB,PrivateMB;public ulong ReadBytes,WriteBytes;public int ColorWrites,IdentityQueries;public bool Released;
        }
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==1&&args[0]=="--switch")return SwitchCheck();
            Settings saved=Storage.Load(false);EffectEngine engine=new EffectEngine();List<Measurement> results=new List<Measurement>();string error=null;bool duplicateAck=false;
            using(MainForm form=new MainForm(engine))
            {
                form.ShowInTaskbar=false;
                form.Shown+=async delegate
                {
                    try
                    {
                        Settings check=saved.Copy();check.LightsEnabled=true;check.Effect="Blink";check.Brightness=100;check.Speed=2;
                        await engine.ApplyAsync(check);Lighting.Result twice=await engine.ApplyAsync(check);await Task.Delay(500);await engine.StopAsync();
                        duplicateAck=twice.TransmissionAccepted&&engine.LastResult.ColorWrites==2;
                        if(!duplicateAck)throw new Exception("Repeated application acknowledgement or duplicate-frame suppression failed");
                        string[] names={"Static window","Rainbow window + preview","Rainbow tray","Blink tray","Brightness 0 tray"};
                        EffectKind[] kinds={EffectKind.Static,EffectKind.Rainbow,EffectKind.Rainbow,EffectKind.Blink,EffectKind.Rainbow};
                        for(int i=0;i<names.Length;i++)
                        {
                            Settings settings=saved.Copy();settings.LightsEnabled=true;settings.Effect=kinds[i].ToString();settings.Speed=2;settings.Brightness=i==4?0:100;
                            typeof(Control).GetMethod("OnClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(Field<EffectTile[]>(form,"tiles")[(int)kinds[i]],new object[]{EventArgs.Empty});
                            Field<StudioSlider>(form,"speed").Value=2;Field<StudioSlider>(form,"brightness").Value=settings.Brightness;
                            if(i<2){form.TopMost=true;form.Show();form.Activate();}else{form.TopMost=false;form.Hide();}
                            Lighting.Result applied=await engine.ApplyAsync(settings);if(!applied.TransmissionAccepted)throw new Exception(applied.Error);
                            form.MarkApplied(settings);await Task.Delay(2000);
                            Console.WriteLine("MEASURING "+names[i]+" PID="+Process.GetCurrentProcess().Id);Console.Out.Flush();
                            long cpu=CpuTicks();Io io=IoNow();Stopwatch clock=Stopwatch.StartNew();
                            await Task.Delay(20000);
                            double seconds=clock.Elapsed.TotalSeconds,milliseconds=(CpuTicks()-cpu)/10000.0;Io after=IoNow();
                            Process process=Process.GetCurrentProcess();process.Refresh();
                            Measurement row=new Measurement{Mode=names[i],Seconds=seconds,CpuMilliseconds=milliseconds,OneCorePercent=milliseconds/(seconds*10),CpuPercent=milliseconds/(seconds*10*Environment.ProcessorCount),WorkingSetMB=process.WorkingSet64/1048576.0,PrivateMB=process.PrivateMemorySize64/1048576.0,ReadBytes=after.ReadBytes-io.ReadBytes,WriteBytes=after.WriteBytes-io.WriteBytes};
                            await engine.StopAsync();
                            if(kinds[i]!=EffectKind.Static){row.ColorWrites=engine.LastResult.ColorWrites;row.IdentityQueries=engine.LastResult.IdentityRequests;row.Released=engine.LastResult.UnloadStatus==0;}
                            else{row.ColorWrites=applied.ColorWrites;row.IdentityQueries=applied.IdentityRequests;row.Released=applied.UnloadStatus==0;}
                            results.Add(row);Console.WriteLine(new JavaScriptSerializer().Serialize(row));Console.Out.Flush();
                        }
                    }
                    catch(Exception ex){error=ex.ToString();}
                    await engine.StopAsync();
                    Settings restore=saved.Copy();restore.Effect="Static";Lighting.Result restored=await engine.ApplyAsync(restore);
                    File.WriteAllText(Path.Combine(Storage.Root,"performance-optimized.json"),new JavaScriptSerializer().Serialize(new{LogicalProcessors=Environment.ProcessorCount,RepeatedApplyAcknowledged=duplicateAck,Results=results,Error=error,TemporaryColorRestored=restored.TransmissionAccepted,Note="Same production UI/engine source hosted by a measurement entry point; startup and saved settings untouched. CPU uses native GetProcessTimes over 20 seconds per mode; final normal app restarts saved effect."}));
                    form.Close();
                };
                Application.Run(form);
            }
            Console.WriteLine(error??"PERFORMANCE_PROBE_PASS");return error==null?0:1;
        }
        private static int SwitchCheck()
        {
            Settings saved=Storage.Load(true);saved.LightsEnabled=true;saved.Validate();string expected=new JavaScriptSerializer().Serialize(saved),error=null;
            EffectEngine engine=new EffectEngine();bool offStopped=false,previewPreserved=false,settingsRestored=false;Lighting.Result off=null,on=null;
            using(MainForm form=new MainForm(engine,saved))
            {
                form.Location=new System.Drawing.Point(-16000,-16000);form.StartPosition=FormStartPosition.Manual;form.ShowInTaskbar=false;
                form.Shown+=async delegate
                {
                    try
                    {
                        Lighting.Result initial=await engine.ApplyAsync(saved);if(!initial.TransmissionAccepted)throw new Exception(initial.Error);form.MarkApplied(saved);
                        typeof(Control).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(Field<EffectTile[]>(form,"tiles")[(int)EffectKind.Gradient],new object[]{EventArgs.Empty});
                        Field<StudioSlider>(form,"brightness").Value=37;Field<StudioSlider>(form,"speed").Value=4;
                        string draft=new JavaScriptSerializer().Serialize(Field<Settings>(form,"draft"));
                        int footerStateChanges=0;
                        Field<StudioButton>(form,"apply").EnabledChanged+=delegate{footerStateChanges++;};
                        Field<StudioButton>(form,"finish").EnabledChanged+=delegate{footerStateChanges++;};
                        MethodInfo toggle=typeof(MainForm).GetMethod("ToggleLights",BindingFlags.Instance|BindingFlags.NonPublic);
                        await (Task)toggle.Invoke(form,null);
                        off=new JavaScriptSerializer().Deserialize<Lighting.Result>(File.ReadAllText(Path.Combine(Storage.Root,"last-result.json")));
                        offStopped=Field<object>(engine,"worker")==null;
                        Settings disabled=Storage.Load(true);disabled.LightsEnabled=true;
                        if(!off.TransmissionAccepted||off.RequestedColor!="#000000"||off.RequestedBrightness!=0||off.ColorWrites!=1||off.UnloadStatus!=0||!offStopped||new JavaScriptSerializer().Serialize(disabled)!=expected)throw new Exception("Off did not stop the worker, send one black frame or preserve the applied settings");
                        await (Task)toggle.Invoke(form,null);
                        on=new JavaScriptSerializer().Deserialize<Lighting.Result>(File.ReadAllText(Path.Combine(Storage.Root,"last-result.json")));
                        settingsRestored=new JavaScriptSerializer().Serialize(Storage.Load(true))==expected;
                        previewPreserved=new JavaScriptSerializer().Serialize(Field<Settings>(form,"draft"))==draft;
                        if(!on.TransmissionAccepted||!settingsRestored||!previewPreserved||off.FanOrClockApiUsed||on.FanOrClockApiUsed||footerStateChanges!=0)throw new Exception("On failed to restore applied settings, affected the draft preview or toggled footer button states");
                    }
                    catch(Exception ex){error=ex.ToString();}
                    await engine.StopAsync();Storage.Save(saved);
                    File.WriteAllText(Path.Combine(Storage.Root,"switch-check.json"),new JavaScriptSerializer().Serialize(new{Pass=error==null,OffWorkerStopped=offStopped,AppliedSettingsRestored=settingsRestored,DraftPreviewPreserved=previewPreserved,Off=off,On=on,Error=error}));form.Close();
                };
                Application.Run(form);
            }
            Console.WriteLine(error??"PASS: real UI off/on, one black frame, worker stopped, applied effect restored, no footer enable/disable changes, draft preview and fan/clock settings untouched.");return error==null?0:1;
        }
    }
}
