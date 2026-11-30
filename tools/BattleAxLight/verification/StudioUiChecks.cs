using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Campbell.BattleAxLight
{
    internal static class StudioUiChecks
    {
        [DllImport("user32.dll")]private static extern IntPtr SendMessage(IntPtr window,int message,IntPtr wParam,IntPtr lParam);
        private static T Field<T>(object value,string name){return (T)value.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(value);}
        private static void Check(bool value,string message){if(!value)throw new Exception(message);}
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static WeakReference OpenAndRelease(StudioContext context)
        {
            context.Open();MainForm opened=Field<MainForm>(context,"form");opened.Location=new Point(-16000,-16000);Application.DoEvents();
            Check(opened.Visible&&!opened.IsDisposed,"托盘不能按需创建窗口");WeakReference weak=new WeakReference(opened);
            context.Collapse();Application.DoEvents();
            Check(opened.IsDisposed&&Field<MainForm>(context,"form")==null,"收起后仍保留窗口");
            Check(!Field<Timer>(opened,"visualTimer").Enabled,"窗口释放后预览计时器仍运行");
            return weak;
        }
        private static void CheckTrayLifetime()
        {
            using(StudioContext context=new StudioContext(new Settings{Effect="Rainbow",Speed=2}))
            {
                Check(Field<MainForm>(context,"form")==null&&Application.OpenForms.Count==0,"托盘启动创建了主窗口");
                System.Collections.IDictionary fonts=(System.Collections.IDictionary)typeof(Theme).GetField("fonts",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                Check(fonts.Count==0,"托盘启动加载了界面字体");
                for(int cycle=0;cycle<2;cycle++)
                {
                    WeakReference weak=OpenAndRelease(context);GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
                    Check(!weak.IsAlive&&Application.OpenForms.Count==0&&fonts.Count==0,"收起后窗口或字体资源仍被引用");
                }
                Check(Field<object>(Field<EffectEngine>(context,"engine"),"worker")==null,"打开或收起界面启动了显卡线程");
            }
        }
        private static byte[] Pixels(Control control)
        {
            using(Bitmap bitmap=new Bitmap(control.Width,control.Height,System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                control.DrawToBitmap(bitmap,control.ClientRectangle);
                System.Drawing.Imaging.BitmapData data=bitmap.LockBits(control.ClientRectangle,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try{byte[] pixels=new byte[data.Stride*data.Height];Marshal.Copy(data.Scan0,pixels,0,pixels.Length);return pixels;}
                finally{bitmap.UnlockBits(data);}
            }
        }
        private static void SamePixels(Control before,Control after)
        {
            byte[] a=Pixels(before),b=Pixels(after);Check(a.Length==b.Length,"图像尺寸不同");
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])throw new Exception("优化前后像素不同："+after.GetType().Name+" offset="+i);
        }
        private static int CompareVisuals(string baselinePath)
        {
            Assembly baseline=Assembly.LoadFile(Path.GetFullPath(baselinePath));string prefix="Campbell.BattleAxLight.";int frames=0;
            using(Control before=(Control)Activator.CreateInstance(baseline.GetType(prefix+"LightPreview"),true))
            using(LightPreview after=new LightPreview())
            {
                foreach(Size size in new Size[]{new Size(348,102),new Size(522,153)})
                {
                    before.Size=after.Size=size;
                    foreach(Color color in new Color[]{Color.White,Color.Black,Color.Red,Color.FromArgb(255,48,48),Color.FromArgb(255,140,32),Color.FromArgb(255,212,42),Color.FromArgb(64,255,112),Color.FromArgb(48,240,255),Color.FromArgb(96,156,255),Color.FromArgb(192,96,255),Color.FromArgb(255,64,156),Color.FromArgb(255,228,192),Color.White})
                    {
                        before.GetType().GetField("LightColor",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(before,color);after.LightColor=color;
                        SamePixels(before,after);frames++;
                    }
                }
            }
            using(Control before=(Control)Activator.CreateInstance(baseline.GetType(prefix+"ColorPicker"),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{Color.FromArgb(189,70,183)},null))
            using(ColorPicker after=new ColorPicker(Color.FromArgb(189,70,183)))
            {SamePixels(before,after);frames++;}
            return frames;
        }
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                CheckTrayLifetime();
                int compared=args.Length==1?CompareVisuals(args[0]):0;
                byte[] settings=File.ReadAllBytes(Storage.SettingsPath);bool auto=Storage.StartupEnabled();double renderMs=0;
                using(ColorPicker picker=new ColorPicker(Color.FromArgb(189,70,183)))
                {
                    picker.Location=new Point(-16000,-16000);picker.StartPosition=FormStartPosition.Manual;picker.ShowInTaskbar=false;picker.Show();Application.DoEvents();
                    TextBox hex=Field<TextBox>(picker,"hex");NumericUpDown[] rgb=Field<NumericUpDown[]>(picker,"rgb");
                    int liveChanges=0;picker.ColorsChanged+=delegate{liveChanges++;};
                    hex.Text="#12ABEF";
                    Check(rgb[0].Value==18&&rgb[1].Value==171&&rgb[2].Value==239,"HEX输入未同步到RGB");
                    rgb[1].Value=100;Check(hex.Text=="#1264EF","RGB输入未同步到HEX");
                    ColorPlane plane=Field<ColorPlane>(picker,"plane"),hue=Field<ColorPlane>(picker,"hue");
                    MethodInfo mouse=typeof(ColorPlane).GetMethod("OnMouseDown",BindingFlags.NonPublic|BindingFlags.Instance);
                    hex.Text="#FFFFFF";
                    mouse.Invoke(hue,new object[]{new MouseEventArgs(MouseButtons.Left,1,(hue.Width-1)/3,5,0)});
                    mouse.Invoke(plane,new object[]{new MouseEventArgs(MouseButtons.Left,1,plane.Width-1,0,0)});
                    Color picked=picker.SelectedColor;
                    Check(picked.G>250&&picked.R<8&&picked.B<8,"鼠标选色或白色后调整色相异常");
                    Check(liveChanges>=3,"调色没有即时发出预览更新");
                    int planeChanges=0,planePaints=0,hueChanges=0,huePaints=0;
                    plane.Changed+=delegate{planeChanges++;};plane.Invalidated+=delegate{planePaints++;};
                    hue.Changed+=delegate{hueChanges++;};hue.Invalidated+=delegate{huePaints++;};
                    mouse.Invoke(plane,new object[]{new MouseEventArgs(MouseButtons.Left,1,plane.Width+40,-20,0)});
                    mouse.Invoke(plane,new object[]{new MouseEventArgs(MouseButtons.Left,1,plane.Width+80,-40,0)});
                    Check(planeChanges==0&&planePaints==0,"重复或边界外的相同选色仍刷新");
                    mouse.Invoke(hue,new object[]{new MouseEventArgs(MouseButtons.Left,1,(hue.Width-1)/3,5,0)});
                    Check(hueChanges==0&&huePaints==0,"重复色相位置仍刷新");
                    typeof(ColorPicker).GetMethod("SetRgb",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(picker,new object[]{picked,true});
                    planePaints=huePaints=0;
                    typeof(ColorPicker).GetMethod("SetRgb",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(picker,new object[]{picked,true});
                    Check(planePaints==0&&huePaints==0,"相同HSV值仍刷新调色区域");
                    hex.Text="#800000";planePaints=huePaints=0;hex.Text="#400000";
                    Check(planePaints>0&&huePaints==0,"仅明度变化时色相条不应重画");
                    hex.Text=Theme.Hex(picked);
                    Color first=picker.PrimaryColor;
                    Field<StudioButton>(picker,"secondaryTab").PerformClick();hex.Text="#112233";
                    Check(picker.PrimaryColor==first&&picker.SecondaryColor==Color.FromArgb(17,34,51),"主辅色编辑相互覆盖");
                    Field<StudioButton>(picker,"primaryTab").PerformClick();Check(picker.SelectedColor==first,"切回主色未保留选择");
                    int beforeSame=liveChanges;Field<StudioButton>(picker,"primaryTab").PerformClick();hex.Text=Theme.Hex(first);
                    Check(liveChanges==beforeSame,"未变的颜色或重复标签仍触发预览更新");
                    StudioButton tab=Field<StudioButton>(picker,"secondaryTab");int clicks=0;tab.Click+=delegate{clicks++;};
                    SendMessage(tab.Handle,0x201,(IntPtr)1,(IntPtr)(12|(12<<16)));SendMessage(tab.Handle,0x202,IntPtr.Zero,(IntPtr)(12|(12<<16)));
                    Check(clicks==1,"自绘按钮鼠标点击失效");
                    typeof(StudioButton).GetMethod("OnKeyDown",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(tab,new object[]{new KeyEventArgs(Keys.Space)});
                    Check(clicks==2,"自绘按钮空格操作失效");
                    hex.Text="invalid";
                    foreach(Control control in picker.Controls)if(control is StudioButton&&control.Text=="确认颜色")((StudioButton)control).PerformClick();
                    Check(picker.DialogResult==DialogResult.None&&!picker.IsDisposed,"无效色值被确认");
                    picker.Close();
                }
                foreach(bool accept in new bool[]{false,true})
                using(ColorPicker dialog=new ColorPicker(Color.Cyan))
                {
                    dialog.Location=new Point(-16000,-16000);
                    dialog.Shown+=delegate{dialog.BeginInvoke((Action)delegate{(accept?dialog.AcceptButton:dialog.CancelButton).PerformClick();});};
                    Check(dialog.ShowDialog()==(accept?DialogResult.OK:DialogResult.Cancel),"调色框确认或取消失效");
                }
                EffectEngine engine=new EffectEngine();
                using(MainForm form=new MainForm(engine))
                {
                    form.Location=new Point(-16000,-16000);form.StartPosition=FormStartPosition.Manual;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                    EffectTile[] tiles=Field<EffectTile[]>(form,"tiles");
                    MethodInfo click=typeof(Control).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic);
                    StudioSlider speed=Field<StudioSlider>(form,"speed");
                    click.Invoke(tiles[(int)EffectKind.Rainbow],new object[]{EventArgs.Empty});speed.Value=1;
                    click.Invoke(tiles[(int)EffectKind.Breathe],new object[]{EventArgs.Empty});speed.Value=4;
                    click.Invoke(tiles[(int)EffectKind.Rainbow],new object[]{EventArgs.Empty});Check(speed.Value==1,"彩虹未恢复独立速度");
                    click.Invoke(tiles[(int)EffectKind.Breathe],new object[]{EventArgs.Empty});Check(speed.Value==4,"呼吸未恢复独立速度");
                    Settings memory=Field<Settings>(form,"draft");
                    Settings reloaded=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Settings>(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(memory));reloaded.Validate();
                    Check(reloaded.EffectSpeeds[(int)EffectKind.Rainbow]==1&&reloaded.EffectSpeeds[(int)EffectKind.Breathe]==4,"速度记忆序列化丢失");
                    click.Invoke(tiles[(int)EffectKind.Gradient],new object[]{EventArgs.Empty});
                    Check(Field<StudioButton>(form,"secondary").Enabled&&Field<StudioButton>(form,"finish").Text.Contains("收起"),"双色灯效控件状态错误");
                    EffectSpec originalSpec=Field<EffectSpec>(form,"visual");
                    click.Invoke(tiles[(int)EffectKind.Gradient],new object[]{EventArgs.Empty});
                    Check(object.ReferenceEquals(originalSpec,Field<EffectSpec>(form,"visual")),"重复选择同一灯效仍重建预览");
                    typeof(MainForm).GetMethod("UpdateColors",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(form,new object[]{Field<ColorButton>(form,"primary").ColorValue,Field<ColorButton>(form,"secondary").ColorValue});
                    Check(object.ReferenceEquals(originalSpec,Field<EffectSpec>(form,"visual")),"相同配色仍重建预览");
                    int repaint=0;StudioButton colorButton=Field<StudioButton>(form,"primary");colorButton.Invalidated+=delegate{repaint++;};
                    typeof(StudioButton).GetMethod("OnMouseEnter",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(colorButton,new object[]{EventArgs.Empty});
                    typeof(StudioButton).GetMethod("OnMouseLeave",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(colorButton,new object[]{EventArgs.Empty});Check(repaint==0,"无悬停外观的色块按钮仍刷新");
                    Stopwatch phase=Field<Stopwatch>(form,"visualClock");
                    System.Threading.Thread.Sleep(80);long before=phase.ElapsedMilliseconds;
                    form.MarkApplied(new Settings{Effect="Breathe"});
                    Check(phase.ElapsedMilliseconds>=before&&Field<Timer>(form,"visualTimer").Enabled,"应用状态更新重置或停止了预览");
                    click.Invoke(tiles[(int)EffectKind.Rainbow],new object[]{EventArgs.Empty});
                    Check(!Field<StudioButton>(form,"primary").Enabled&&!Field<StudioButton>(form,"secondary").Enabled,"彩虹模式错误使用自选颜色");
                    Check(Field<EffectSpec>(form,"visual").Kind==EffectKind.Rainbow&&Field<string>(form,"appliedName")=="呼吸","重新选择预览改动了已应用状态");
                    Check(Field<object>(engine,"worker")==null,"选择预览启动了显卡发送线程");
                    LightPreview logo=Field<LightPreview>(form,"preview");
                    using(Bitmap bitmap=new Bitmap(logo.Width,logo.Height))
                    {
                        Stopwatch draw=Stopwatch.StartNew();
                        for(int i=0;i<100;i++){logo.LightColor=Theme.ToColor(Rgb.Hsv(i*3.6,1,1));logo.DrawToBitmap(bitmap,logo.ClientRectangle);}
                        renderMs=draw.Elapsed.TotalMilliseconds/100;
                    }
                    form.Hide();Application.DoEvents();Check(!Field<Timer>(form,"visualTimer").Enabled,"隐藏后预览计时器仍运行");
                    form.Show();Application.DoEvents();Check(Field<Timer>(form,"visualTimer").Enabled,"重新显示后预览未恢复");
                    form.WindowState=FormWindowState.Minimized;Application.DoEvents();Check(!Field<Timer>(form,"visualTimer").Enabled,"最小化后预览未停止");
                    form.WindowState=FormWindowState.Normal;Application.DoEvents();
                    Field<StudioSlider>(form,"brightness").Value=0;Check(!Field<Timer>(form,"visualTimer").Enabled,"零亮度仍刷新预览");
                    click.Invoke(tiles[(int)EffectKind.Static],new object[]{EventArgs.Empty});
                    Check(!Field<StudioSlider>(form,"speed").Enabled&&!Field<Timer>(form,"visualTimer").Enabled&&Field<StudioButton>(form,"finish").Text=="应用并收起","常亮收起行为或计时器错误");
                    Check(form.ClientSize==new Size(840,588),"紧凑窗口尺寸错误");
                    Check(Field<StatusBadge>(form,"status").Bottom<182&&Field<StatusBadge>(form,"previewStatus").Bottom<182,"状态文字未移到预览卡片");
                    StatusBadge appliedBadge=Field<StatusBadge>(form,"status"),previewBadge=Field<StatusBadge>(form,"previewStatus");
                    LightSwitch lamp=Field<LightSwitch>(form,"lamp");Field<StudioButton>(form,"apply").Focus();Application.DoEvents();byte[] unfocusedSwitch=Pixels(lamp);
                    lamp.Focus();Application.DoEvents();byte[] focusedSwitch=Pixels(lamp);
                    Check(unfocusedSwitch.Length==focusedSwitch.Length,"开关焦点改变了图像尺寸");
                    for(int pixel=0;pixel<unfocusedSwitch.Length;pixel++)if(unfocusedSwitch[pixel]!=focusedSwitch[pixel])throw new Exception("开关获得焦点后仍出现额外边框");
                    Check(appliedBadge.Right<previewBadge.Left&&previewBadge.Right<385,"状态标签重叠或越过预览卡片");
                    foreach(string effectName in EffectCatalog.Names)
                    {int appliedWidth=TextRenderer.MeasureText("已应用："+effectName,appliedBadge.Font,Size.Empty,TextFormatFlags.NoPadding).Width,previewWidth=TextRenderer.MeasureText("当前预览："+effectName,previewBadge.Font,Size.Empty,TextFormatFlags.NoPadding).Width;Check(appliedWidth<=appliedBadge.Width-29&&previewWidth<=previewBadge.Width-29,"完整灯效名称在状态标签中放不下："+effectName+" "+appliedWidth+"/"+(appliedBadge.Width-29)+" "+previewWidth+"/"+(previewBadge.Width-29));}
                    Check(form.IsTitleDragPoint(new Point(100,30))&&form.IsTitleDragPoint(new Point(350,30))&&form.IsTitleDragPoint(new Point(540,30)),"标题文字或空白区不能拖动");
                    Check(!form.IsTitleDragPoint(new Point(675,30))&&!form.IsTitleDragPoint(new Point(755,25))&&!form.IsTitleDragPoint(new Point(804,25))&&!form.IsTitleDragPoint(new Point(50,200)),"交互控件被当成拖动区域");
                    foreach(Control label in form.Controls)if(label is HeaderLabel)Check(SendMessage(label.Handle,0x84,IntPtr.Zero,IntPtr.Zero)==(IntPtr)(-1),"顶部标签拦住标题栏拖动");
                    Point hit=form.PointToScreen(new Point(350,30));IntPtr packed=(IntPtr)((hit.X&0xffff)|((hit.Y&0xffff)<<16));
                    Check(SendMessage(form.Handle,0x84,IntPtr.Zero,packed)==(IntPtr)2,"标题命中仍依赖当前鼠标位置");
                    Rectangle normalBounds=form.Bounds;
                    SendMessage(form.Handle,0xA3,(IntPtr)2,packed);Application.DoEvents();
                    Check(form.WindowState==FormWindowState.Normal&&form.Bounds==normalBounds,"双击标题栏仍能最大化");
                    SendMessage(form.Handle,0x112,(IntPtr)0xf030,IntPtr.Zero);Application.DoEvents();
                    Check(form.WindowState==FormWindowState.Normal&&form.Bounds==normalBounds,"系统最大化命令仍然生效");
                    Field<StudioSlider>(form,"brightness").Value=100;
                    click.Invoke(tiles[(int)EffectKind.Rainbow],new object[]{EventArgs.Empty});
                    form.MarkApplied(new Settings{Effect="Breathe",LightsEnabled=false});
                    Check(!Field<LightSwitch>(form,"lamp").Checked&&Field<StatusBadge>(form,"status").Text=="灯光已关闭"&&Field<Timer>(form,"visualTimer").Enabled,"独立关灯状态破坏了所选预览");
                    Check(Field<Settings>(form,"appliedSettings").Effect=="Breathe"&&Field<Settings>(form,"draft").Effect=="Rainbow","关灯状态混淆已应用和待应用设置");
                    Field<StudioSlider>(form,"brightness").Value=100;
                    form.Location=new Point(40,40);form.TopMost=true;form.Activate();Application.DoEvents();
                    foreach(Control control in form.Controls)
                    {
                        StudioButton button=control as StudioButton;if(button==null)continue;
                        typeof(StudioButton).GetMethod("OnMouseEnter",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(button,new object[]{EventArgs.Empty});button.Refresh();
                        typeof(StudioButton).GetMethod("OnMouseLeave",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(button,new object[]{EventArgs.Empty});button.Refresh();
                        bool enabled=button.Enabled;button.Enabled=!enabled;button.Refresh();button.Enabled=enabled;button.Refresh();
                    }
                    form.Refresh();Application.DoEvents();
                    using(Bitmap live=new Bitmap(form.ClientSize.Width,form.ClientSize.Height))
                    {
                        using(Graphics graphics=Graphics.FromImage(live))graphics.CopyFromScreen(form.PointToScreen(Point.Empty),Point.Empty,form.ClientSize);
                        live.Save(Path.Combine(Storage.Root,"compact-live-check.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();Application.DoEvents();Check(form.IsDisposed,"未应用灯效的窗口不能正常关闭");
                }
                Check(Convert.ToBase64String(settings)==Convert.ToBase64String(File.ReadAllBytes(Storage.SettingsPath))&&auto==Storage.StartupEnabled(),"界面预览改动了设置或自启");
                File.WriteAllText(Path.Combine(Storage.Root,"ui-checks.txt"),"PASS: tray starts without a MainForm or theme fonts; two open/collapse cycles release the Form, timer and font cache with no GPU worker. Title labels pass through hit tests; dragging uses message coordinates and excludes buttons/switch. Applied and preview badges are independent; lights-off keeps the draft preview. Live HEX/RGB/HSV, per-effect speed memory, preview pauses, duplicate update suppression, normal close and unchanged settings/startup also pass.\r\nIdentical baseline/candidate rendering frames: "+compared+".\r\nPreview DrawToBitmap mean (100 frames): "+renderMs.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" ms/frame. This is a local rendering microbenchmark, not total app CPU use.");return 0;
            }
            catch(Exception ex){File.WriteAllText(Path.Combine(Storage.Root,"ui-checks.txt"),ex.ToString());return 1;}
        }
    }
}
