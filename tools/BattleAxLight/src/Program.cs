using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Campbell.BattleAxLight
{
    internal static class Program
    {
        private const string InstanceName=@"Local\CampbellBattleAxLight.Studio";
        internal const string ShowEvent=@"Local\CampbellBattleAxLight.Show",StopEvent=@"Local\CampbellBattleAxLight.Stop";
        [STAThread]
        private static int Main(string[] args)
        {
            Application.SetCompatibleTextRenderingDefault(false);
            bool quiet=Array.IndexOf(args,"--startup")>=0;
            try
            {
                if(args.Length==1&&args[0]=="--stop-engine")
                {try{using(EventWaitHandle signal=EventWaitHandle.OpenExisting(StopEvent))signal.Set();}catch(WaitHandleCannotBeOpenedException){}return 0;}
                if(args.Length==1&&args[0]=="--self-test")
                {
                    Lighting.SelfTest();EffectCatalog.SelfTest();
                    Storage.Log(new{SelfTest="PASS",Effects=9,HardwareAccessed=false,Time=DateTimeOffset.Now.ToString("o")});return 0;
                }
                if(args.Length==1&&(args[0]=="--render-preview"||args[0]=="--render-picker"))
                {
                    Visuals();
                    using(Form form=args[0]=="--render-picker"?(Form)new ColorPicker(Theme.Parse(Storage.Load(false).Color)):new MainForm(new EffectEngine()))
                    {
                        form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-16000,-16000);form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                        using(Bitmap bitmap=new Bitmap(form.Width,form.Height))
                        {form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height));bitmap.Save(Path.Combine(Storage.Root,args[0]=="--render-picker"?"picker-preview.png":"preview.png"),ImageFormat.Png);}
                        form.Close();
                    }
                    return 0;
                }
                if(args.Length==1&&args[0]=="--engine-smoke")return Smoke().GetAwaiter().GetResult();
                if(args.Length==2&&args[0]=="--preview-effect")
                {
                    Settings temporary=Storage.Load(false);temporary.Effect=args[1];temporary.Validate();
                    if(temporary.Effect=="Static")throw new ArgumentException("临时预览请选择动态灯效。");
                    return RunStudio(temporary);
                }
                if(args.Length==1&&args[0]=="--enable-startup"){Storage.SetStartup(true);return 0;}
                if(args.Length==1&&args[0]=="--disable-startup"){Storage.SetStartup(false);return 0;}
                bool saved=args.Length>=1&&args[0]=="--apply-saved",explicitColor=args.Length==2&&args[0]=="--apply-hex";
                if(args.Length==0)return RunStudio(null);
                if((!saved&&!explicitColor)||(saved&&!(args.Length==1||(args.Length==2&&args[1]=="--startup"))))throw new ArgumentException("不支持的参数。");
                Settings settings=saved?Storage.Load(true):new Settings{Color=args[1],Brightness=100};settings.Validate();
                if(saved||settings.Effect!="Static")return RunStudio(settings);
                Lighting.Result result=Lighting.Apply(settings);Storage.Log(result);if(!result.TransmissionAccepted)return 2;
                if(!saved)Storage.Save(settings);return 0;
            }
            catch(Exception ex)
            {
                try{Storage.Log(new{Error=ex.Message,Time=DateTimeOffset.Now.ToString("o")});}catch{}
                if(!quiet&&args.Length==0)MessageBox.Show(ex.Message,"战斧灯光",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;
            }
        }
        private static bool visualsReady;
        internal static void Visuals(){if(visualsReady)return;Application.EnableVisualStyles();visualsReady=true;}
        private static int RunStudio(Settings initial)
        {
            using(Mutex instance=new Mutex(false,InstanceName))
            {
                bool owned;try{owned=instance.WaitOne(0);}catch(AbandonedMutexException){owned=true;}
                if(!owned)
                {
                    if(initial==null)try{using(EventWaitHandle signal=EventWaitHandle.OpenExisting(ShowEvent))signal.Set();}catch(WaitHandleCannotBeOpenedException){}
                    return 0;
                }
                try{using(StudioContext context=new StudioContext(initial??Storage.Load(false))){context.Start(initial!=null);Application.Run(context);}}finally{instance.ReleaseMutex();}
            }
            return 0;
        }
        private static async Task<int> Smoke()
        {
            EffectEngine engine=new EffectEngine();Settings settings=Storage.Load(false);bool auto=Storage.StartupEnabled();
            byte[] before=File.ReadAllBytes(Storage.SettingsPath);
            Lighting.Result first=null,second=null,third=null,stream=null,restore=null;
            Exception failure=null;
            try
            {
                settings.Effect="Rainbow";first=await engine.ApplyAsync(settings);await Task.Delay(2200);
                settings.Effect="Breathe";second=await engine.ApplyAsync(settings);await Task.Delay(2200);
                settings.Effect="Gradient";third=await engine.ApplyAsync(settings);await Task.Delay(2200);
            }
            catch(Exception ex){failure=ex;}
            await engine.StopAsync();stream=engine.LastResult;
            restore=await engine.ApplyAsync(new Settings{Color="#FF0000",Brightness=100});
            if(failure!=null)throw failure;
            bool unchanged=Convert.ToBase64String(before)==Convert.ToBase64String(File.ReadAllBytes(Storage.SettingsPath))&&auto==Storage.StartupEnabled();
            bool pass=first.TransmissionAccepted&&second.TransmissionAccepted&&third.TransmissionAccepted&&stream.TransmissionAccepted&&stream.IdentityRequests==1&&stream.ColorWrites>=90&&stream.UnloadStatus==0&&restore.TransmissionAccepted&&unchanged;
            File.WriteAllText(Path.Combine(Storage.Root,"studio-smoke.json"),new JavaScriptSerializer().Serialize(new{Pass=pass,First=first,Second=second,Third=third,Stream=stream,ElapsedSeconds=engine.LastSeconds,Restore=restore,SettingsAndStartupUnchanged=unchanged}));return pass?0:3;
        }
    }

    internal sealed class StudioContext : ApplicationContext
    {
        private readonly EffectEngine engine=new EffectEngine();
        private MainForm form;
        private readonly NotifyIcon tray;
        private readonly Icon trayIcon;
        private readonly SignalWindow signals;
        private readonly EventWaitHandle show,stop;
        private readonly RegisteredWaitHandle showWait,stopWait;
        private ContextMenuStrip menu;
        private Settings current;
        private volatile string failure;
        private bool disposed,exiting,hasApplied;
        private const int OpenMessage=0x8001,StopMessage=0x8002,ApplyMessage=0x8003,FailureMessage=0x8004;
        internal StudioContext(Settings initial)
        {
            current=initial.Copy();signals=new SignalWindow(Receive);
            trayIcon=Icon.ExtractAssociatedIcon(Storage.Executable)??(Icon)SystemIcons.Application.Clone();
            tray=new NotifyIcon{Text="战斧灯光",Icon=trayIcon,Visible=true};tray.DoubleClick+=delegate{Open();};
            tray.MouseUp+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Right)ShowMenu();};
            show=new EventWaitHandle(false,EventResetMode.AutoReset,Program.ShowEvent);stop=new EventWaitHandle(false,EventResetMode.AutoReset,Program.StopEvent);
            showWait=ThreadPool.RegisterWaitForSingleObject(show,delegate{Post(OpenMessage);},null,Timeout.Infinite,false);
            stopWait=ThreadPool.RegisterWaitForSingleObject(stop,delegate{Post(StopMessage);},null,Timeout.Infinite,false);
            engine.Failed+=OnFailure;
        }
        internal void Start(bool applySaved){if(applySaved)Post(ApplyMessage);else Open();}
        private void Post(int message){if(!disposed)signals.Post(message);}
        private void Receive(int message)
        {
            if(disposed)return;
            if(message==OpenMessage)Open();
            else if(message==StopMessage)Quit();
            else if(message==ApplyMessage)ApplyInitial();
            else if(message==FailureMessage)tray.ShowBalloonTip(5000,"灯效已停止",failure,ToolTipIcon.Error);
        }
        private async void ApplyInitial()
        {
            try
            {
                Lighting.Result result=await engine.ApplyAsync(current);Storage.Log(result);
                if(!result.TransmissionAccepted)throw new InvalidOperationException(result.Error??"显卡未接受灯光设置。");hasApplied=true;
                if(form!=null)form.MarkApplied(current);
            }
            catch(Exception ex){if(disposed||exiting)return;Storage.Log(new{Error=ex.Message});tray.ShowBalloonTip(5000,"灯效未启动",ex.Message,ToolTipIcon.Error);}
        }
        private void OnFailure(string message){failure=message;Post(FailureMessage);}
        private void Applied(Settings settings){current=settings.Copy();hasApplied=true;}
        internal void Open()
        {
            if(disposed||exiting)return;
            if(form==null)
            {
                Program.Visuals();form=new MainForm(engine,current);
                form.CollapseRequested+=Collapse;form.SettingsApplied+=Applied;form.ClosingFinished+=WindowFinished;
                if(hasApplied)form.MarkApplied(current);
            }
            form.Show();form.WindowState=FormWindowState.Normal;form.Activate();
        }
        internal void Collapse()
        {
            MainForm closing=form;if(closing==null)return;form=null;
            closing.CollapseRequested-=Collapse;closing.SettingsApplied-=Applied;closing.ClosingFinished-=WindowFinished;
            closing.CloseToTray();Theme.ReleaseUiResources();
        }
        private void WindowFinished(){form=null;Theme.ReleaseUiResources();ExitThread();}
        private async void Quit()
        {
            if(form!=null){form.Close();return;}
            if(exiting)return;exiting=true;await engine.StopAsync();ExitThread();
        }
        private void ShowMenu()
        {
            if(menu!=null||disposed||exiting)return;Program.Visuals();
            menu=new ContextMenuStrip();menu.Items.Add("打开灯光设置",null,delegate{Open();});menu.Items.Add("停止灯效并退出",null,delegate{Quit();});
            menu.Closed+=delegate{ContextMenuStrip closing=menu;menu=null;closing.Dispose();};menu.Show(Cursor.Position);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing&&!disposed)
            {
                disposed=true;engine.Failed-=OnFailure;showWait.Unregister(null);stopWait.Unregister(null);show.Dispose();stop.Dispose();signals.Dispose();
                if(menu!=null){menu.Dispose();menu=null;}
                tray.Visible=false;tray.Dispose();trayIcon.Dispose();
                if(form!=null){form.CloseToTray();form=null;Theme.ReleaseUiResources();}
            }
            base.Dispose(disposing);
        }

        // Message-only window: no Form, controls, theme fonts or preview timer at startup.
        private sealed class SignalWindow : NativeWindow,IDisposable
        {
            [DllImport("user32.dll")]private static extern bool PostMessage(IntPtr window,int message,IntPtr wParam,IntPtr lParam);
            private readonly Action<int> receive;
            internal SignalWindow(Action<int> callback){receive=callback;CreateHandle(new CreateParams{Caption="BattleAxLight signals",Parent=new IntPtr(-3)});}
            internal void Post(int message){PostMessage(Handle,message,IntPtr.Zero,IntPtr.Zero);}
            protected override void WndProc(ref Message message)
            {if(message.Msg>=OpenMessage&&message.Msg<=FailureMessage){receive(message.Msg);return;}base.WndProc(ref message);}
            public void Dispose(){DestroyHandle();}
        }
    }
}
