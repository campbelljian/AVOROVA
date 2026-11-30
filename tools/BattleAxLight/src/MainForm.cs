using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Campbell.BattleAxLight
{
    internal sealed class MainForm : Form
    {
        private readonly EffectEngine engine;
        private readonly EffectTile[] tiles=new EffectTile[9];
        private readonly LightPreview preview;
        private readonly ColorButton primary,secondary;
        private readonly StudioButton apply,finish,minimize,close;
        private readonly LightSwitch lamp;
        private readonly StudioSlider brightness,speed;
        private readonly Label brightnessValue,speedValue,note;
        private readonly StatusBadge status,previewStatus;
        private readonly CheckBox startup;
        private readonly Timer visualTimer=new Timer{Interval=40};
        private readonly Stopwatch visualClock=Stopwatch.StartNew();
        private Settings draft;
        private Settings appliedSettings;
        private Icon windowIcon;
        private EffectSpec visual;
        private EffectKind selected;
        private string appliedName;
        private bool busy,allowClose;
        private static readonly string[] SpeedNames={"很慢","舒缓","适中","较快","很快"};
        internal event Action CollapseRequested;
        internal event Action ClosingFinished;
        internal event Action<Settings> SettingsApplied;

        internal MainForm(EffectEngine controller,Settings initial=null)
        {
            engine=controller;draft=(initial??Storage.Load(false)).Copy();appliedSettings=draft.Copy();selected=(EffectKind)Enum.Parse(typeof(EffectKind),draft.Effect);
            Text="战斧灯光 · Campbell";Font=Theme.BodyFont;AutoScaleMode=AutoScaleMode.Dpi;
            BackColor=Theme.Background;ForeColor=Theme.Text;ClientSize=new Size(840,588);FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            try{windowIcon=Icon.ExtractAssociatedIcon(Storage.Executable);Icon=windowIcon;}catch{}
            Theme.Label(this,"战斧灯光",74,14,190,36,21,Theme.Text,true);
            Theme.Label(this,"LIGHT STUDIO",276,24,200,25,11,Theme.Muted,true);
            lamp=new LightSwitch{Location=new Point(620,13),Size=new Size(108,34),Checked=draft.LightsEnabled};Controls.Add(lamp);lamp.Click+=async delegate{await ToggleLights();};
            minimize=Theme.Button(this,"—",740,12,34,30,false);minimize.Click+=delegate{WindowState=FormWindowState.Minimized;};
            close=Theme.Button(this,"×",788,12,34,30,false);close.Click+=delegate{Close();};
            preview=new LightPreview{Location=new Point(22,78),Size=new Size(348,66)};Controls.Add(preview);
            status=new StatusBadge{Location=new Point(34,147),Size=new Size(152,27)};Controls.Add(status);
            previewStatus=new StatusBadge{Location=new Point(194,147),Size=new Size(168,27)};Controls.Add(previewStatus);
            Theme.Label(this,"主色",401,113,42,30,10,Theme.Text);
            primary=new ColorButton{Location=new Point(444,101),Size=new Size(143,45),ColorValue=Theme.Parse(draft.Color),AccessibleName="编辑主色"};Controls.Add(primary);primary.Click+=delegate{PickColor(false);};
            Theme.Label(this,"辅色",601,113,42,30,10,Theme.Text);
            secondary=new ColorButton{Location=new Point(645,101),Size=new Size(143,45),ColorValue=Theme.Parse(draft.SecondaryColor),AccessibleName="编辑辅色"};Controls.Add(secondary);secondary.Click+=delegate{PickColor(true);};
            for(int i=0;i<9;i++)
            {
                int index=i;EffectTile tile=new EffectTile((EffectKind)i){Location=new Point(20+(i%3)*270,200+(i/3)*84),Size=new Size(260,72)};
                tiles[i]=tile;Controls.Add(tile);tile.Click+=delegate{if(selected==(EffectKind)index)return;selected=(EffectKind)index;draft.Speed=draft.EffectSpeeds[index];speed.Value=draft.Speed;RefreshDraft(true);};
            }
            Theme.Label(this,"亮度",34,480,50,26,10,Theme.Text);brightnessValue=Theme.Label(this,"",333,480,58,26,10,Theme.Text);
            brightness=new StudioSlider{Location=new Point(88,474),Size=new Size(233,32),Minimum=0,Maximum=100,Value=draft.Brightness,AccessibleName="亮度"};Controls.Add(brightness);
            Theme.Label(this,"速度",438,480,50,26,10,Theme.Text);speedValue=Theme.Label(this,"",742,480,65,26,10,Theme.Text);
            speed=new StudioSlider{Location=new Point(491,474),Size=new Size(235,32),Minimum=1,Maximum=5,Value=draft.Speed,AccessibleName="速度"};Controls.Add(speed);
            brightness.ValueChanged+=delegate{draft.Brightness=brightness.Value;brightnessValue.Text=draft.Brightness+"%";RefreshPreview();};
            speed.ValueChanged+=delegate{if(draft.Speed==speed.Value)return;draft.Speed=speed.Value;draft.EffectSpeeds[(int)selected]=draft.Speed;speedValue.Text=SpeedNames[draft.Speed-1];RefreshPreview();};
            startup=new CheckBox{Text="登录后自动应用",Location=new Point(26,544),Size=new Size(172,25),ForeColor=Theme.Text,BackColor=Color.Transparent,Checked=Storage.StartupEnabled()};Controls.Add(startup);
            note=Theme.Label(this,"",214,547,300,24,9.5f,Theme.Muted);
            apply=Theme.Button(this,"应用",540,535,102,40,false);finish=Theme.Button(this,"应用并收起",656,535,164,40,true);
            apply.Click+=async delegate{await ApplyDraft(false);};finish.Click+=async delegate{await ApplyDraft(true);};
            visualTimer.Tick+=delegate{UpdatePreview();};VisibleChanged+=delegate{UpdateTimer();};Resize+=delegate{UpdateTimer();};
            FormClosing+=OnClosing;engine.Failed+=OnEngineFailed;RefreshDraft(false);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);Graphics g=e.Graphics;Theme.Surface(g,ClientRectangle,false);Theme.Brand(g,23,23);
            using(Pen p=new Pen(Theme.Line))g.DrawLine(p,20,65,Width-20,65);
            Theme.Surface(g,new Rectangle(20,76,800,106),false);Theme.Surface(g,new Rectangle(20,460,800,62),false);
            using(Pen p=new Pen(Theme.Line)){g.DrawLine(p,385,90,385,169);g.DrawLine(p,420,473,420,509);}
            using(Pen p=new Pen(Theme.Accent,2)){g.DrawLine(p,20,65,88,65);g.DrawLine(p,Width-44,Height-10,Width-15,Height-10);}
        }
        protected override void WndProc(ref Message message)
        {
            if((message.Msg==0xA3&&message.WParam==(IntPtr)2)||(message.Msg==0x112&&(message.WParam.ToInt64()&0xfff0)==0xf030))
            {message.Result=IntPtr.Zero;return;}
            base.WndProc(ref message);
            if(message.Msg==0x84&&message.Result==(IntPtr)1)
            {long position=message.LParam.ToInt64();Point p=PointToClient(new Point((short)(position&0xffff),(short)((position>>16)&0xffff)));if(IsTitleDragPoint(p))message.Result=(IntPtr)2;}
        }
        internal bool IsTitleDragPoint(Point point)
        {return point.X>=0&&point.X<ClientSize.Width&&point.Y>=0&&point.Y<65*DeviceDpi/96&&!lamp.Bounds.Contains(point)&&!minimize.Bounds.Contains(point)&&!close.Bounds.Contains(point);}
        private void PickColor(bool second)
        {
            Color beforePrimary=primary.ColorValue,beforeSecondary=secondary.ColorValue;
            using(ColorPicker picker=new ColorPicker(beforePrimary,beforeSecondary,second))
            {
                picker.AllowSecondary=EffectCatalog.TwoColors(selected);
                picker.ColorsChanged+=delegate{UpdateColors(picker.PrimaryColor,picker.SecondaryColor);};
                Point anchor=PointToScreen(new Point(Width-picker.Width-20,156));Rectangle work=Screen.FromControl(this).WorkingArea;
                picker.Location=new Point(Math.Max(work.Left,Math.Min(work.Right-picker.Width,anchor.X)),Math.Max(work.Top,Math.Min(work.Bottom-picker.Height,anchor.Y)));
                if(picker.ShowDialog(this)!=DialogResult.OK)UpdateColors(beforePrimary,beforeSecondary);
            }
        }
        private void UpdateColors(Color first,Color second)
        {
            bool changed=false;
            if(primary.ColorValue.ToArgb()!=first.ToArgb()){primary.ColorValue=first;draft.Color=Theme.Hex(first);changed=true;}
            if(secondary.ColorValue.ToArgb()!=second.ToArgb()){secondary.ColorValue=second;draft.SecondaryColor=Theme.Hex(second);changed=true;}
            if(changed)RefreshPreview();
        }
        private void RefreshDraft(bool restart)
        {
            draft.Effect=selected.ToString();draft.Brightness=brightness.Value;draft.Speed=speed.Value;
            if(restart)visualClock.Restart();
            for(int i=0;i<tiles.Length;i++){bool active=i==(int)selected;if(tiles[i].Selected!=active){tiles[i].Selected=active;tiles[i].Invalidate();}}
            primary.Enabled=EffectCatalog.UsesPrimary(selected);secondary.Enabled=EffectCatalog.TwoColors(selected);
            speed.Enabled=selected!=EffectKind.Static;brightnessValue.Text=draft.Brightness+"%";speedValue.Text=SpeedNames[draft.Speed-1];
            finish.Text="应用并收起";UpdateAppliedStatus();
            previewStatus.SetValue("当前预览："+EffectCatalog.Names[(int)selected],Theme.Accent);RefreshPreview();
        }
        private void RefreshPreview()
        {
            Color a=primary.ColorValue,b=secondary.ColorValue;
            visual=new EffectSpec(selected,new Rgb(a.R,a.G,a.B),new Rgb(b.R,b.G,b.B),draft.Brightness,draft.Speed);
            UpdatePreview();UpdateTimer();
        }
        private void UpdateTimer(){visualTimer.Enabled=Visible&&WindowState!=FormWindowState.Minimized&&selected!=EffectKind.Static&&draft.Brightness>0&&!allowClose;}
        private bool UpdatePreview()
        {
            if(visual==null)return false;Color color=Theme.ToColor(visual.Sample(visualClock.Elapsed.TotalSeconds).Scale(draft.Brightness/100.0));
            if(preview.LightColor==color)return false;preview.LightColor=color;preview.Invalidate();return true;
        }
        internal void MarkApplied(Settings settings)
        {
            appliedSettings=settings.Copy();draft.LightsEnabled=settings.LightsEnabled;lamp.Checked=settings.LightsEnabled;
            appliedName=EffectCatalog.Names[(int)Enum.Parse(typeof(EffectKind),settings.Effect)];
            UpdateAppliedStatus();
        }
        private void UpdateAppliedStatus()
        {
            status.SetValue(!appliedSettings.LightsEnabled?"灯光已关闭":appliedName==null?"尚未应用":"已应用："+appliedName,!appliedSettings.LightsEnabled?Theme.Muted:appliedName==null?Theme.Muted:Color.FromArgb(45,220,123));
            note.Text=!appliedSettings.LightsEnabled?"灯光已关闭，设置已保留":selected==EffectKind.Static?"常亮设置后可收起到托盘":"动态灯效需后台运行";
        }
        private void SetBusy(bool value)
        {busy=value;apply.Enabled=finish.Enabled=lamp.Enabled=!value;}
        private async Task ToggleLights()
        {
            if(busy)return;busy=true;
            Settings snapshot=appliedSettings.Copy();snapshot.LightsEnabled=!snapshot.LightsEnabled;
            try
            {
                Lighting.Result result=await engine.ApplyAsync(snapshot);Storage.Log(result);
                if(!result.TransmissionAccepted)throw new InvalidOperationException(result.Error??"显卡未接受灯光开关。");
                Storage.Save(snapshot);MarkApplied(snapshot);if(SettingsApplied!=null)SettingsApplied(snapshot);
            }
            catch(Exception ex){status.SetValue("开关操作失败",Color.FromArgb(255,155,145));MessageBox.Show(this,ex.Message,"战斧灯光",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            finally{busy=false;}
        }
        private async Task ApplyDraft(bool collapse)
        {
            if(busy)return;SetBusy(true);status.SetValue("正在应用…",Theme.Accent);
            Settings snapshot=draft.Copy();bool auto=startup.Checked;
            try
            {
                Lighting.Result result=await engine.ApplyAsync(snapshot);Storage.Log(result);
                if(!result.TransmissionAccepted)throw new InvalidOperationException(result.Error??"显卡未接受颜色。");
                Storage.Save(snapshot);Storage.SetStartup(auto);MarkApplied(snapshot);
                if(SettingsApplied!=null)SettingsApplied(snapshot);
                if(collapse&&CollapseRequested!=null)CollapseRequested();
            }
            catch(Exception ex){status.SetValue("应用失败",Color.FromArgb(255,155,145));MessageBox.Show(this,ex.Message,"战斧灯光",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            finally{busy=false;if(!IsDisposed)SetBusy(false);}
        }
        private void OnEngineFailed(string message)
        {
            if(IsDisposed||!IsHandleCreated)return;BeginInvoke((Action)delegate{status.SetValue("灯效已停止",Color.FromArgb(255,155,145));});
        }
        internal void CloseToTray(){allowClose=true;visualTimer.Stop();Close();}
        private async void OnClosing(object sender,FormClosingEventArgs e)
        {
            if(allowClose)return;e.Cancel=true;if(busy)return;busy=true;visualTimer.Stop();
            await engine.StopAsync();allowClose=true;busy=false;Close();if(ClosingFinished!=null)ClosingFinished();
        }
        protected override void Dispose(bool disposing){if(disposing){visualTimer.Dispose();engine.Failed-=OnEngineFailed;}base.Dispose(disposing);if(disposing&&windowIcon!=null){windowIcon.Dispose();windowIcon=null;}}
    }
}
