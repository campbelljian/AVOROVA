using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Campbell.BattleAxLight
{
    internal sealed class ColorPlane : Control
    {
        internal double Hue,Saturation,Value;
        internal readonly bool HueOnly;
        internal event EventHandler Changed;
        internal ColorPlane(bool hueOnly){HueOnly=hueOnly;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Cross;}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;Rectangle rect=new Rectangle(0,0,Width-1,Height-1);
            if(HueOnly)
            {
                using(LinearGradientBrush b=new LinearGradientBrush(rect,Color.Red,Color.Red,0f))
                {b.InterpolationColors=new ColorBlend{Colors=new Color[]{Color.Red,Color.Yellow,Color.Lime,Color.Cyan,Color.Blue,Color.Magenta,Color.Red},Positions=new float[]{0,1f/6,2f/6,.5f,4f/6,5f/6,1}};g.FillRectangle(b,rect);}
                float x=(float)(Hue/360*(Width-1));using(Pen p=new Pen(Color.White,2))g.DrawRectangle(p,x-3,1,6,Height-3);
            }
            else
            {
                using(SolidBrush b=new SolidBrush(Theme.ToColor(Rgb.Hsv(Hue,1,1))))g.FillRectangle(b,rect);
                using(LinearGradientBrush b=new LinearGradientBrush(rect,Color.White,Color.FromArgb(0,255,255,255),0f))g.FillRectangle(b,rect);
                using(LinearGradientBrush b=new LinearGradientBrush(rect,Color.FromArgb(0,0,0,0),Color.Black,90f))g.FillRectangle(b,rect);
                g.SmoothingMode=SmoothingMode.AntiAlias;float x=(float)(Saturation*(Width-1)),y=(float)((1-Value)*(Height-1));
                using(Pen p=new Pen(Color.FromArgb(180,0,0,0),4))g.DrawEllipse(p,x-6,y-6,12,12);
                using(Pen p=new Pen(Color.White,2))g.DrawEllipse(p,x-6,y-6,12,12);
            }
        }
        private void Pick(MouseEventArgs e)
        {
            if(HueOnly)
            {double next=Math.Max(0,Math.Min(359.999,360.0*e.X/(Width-1)));if(next==Hue)return;Hue=next;}
            else
            {double nextS=Math.Max(0,Math.Min(1,(double)e.X/(Width-1))),nextV=1-Math.Max(0,Math.Min(1,(double)e.Y/(Height-1)));if(nextS==Saturation&&nextV==Value)return;Saturation=nextS;Value=nextV;}
            Invalidate();if(Changed!=null)Changed(this,EventArgs.Empty);
        }
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Capture=true;Pick(e);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)Pick(e);}
        protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
    }

    internal sealed class ColorPicker : Form
    {
        private readonly ColorPlane plane,hue;
        private readonly TextBox hex;
        private readonly NumericUpDown[] rgb=new NumericUpDown[3];
        private readonly Panel original,sample;
        private readonly Label error;
        private readonly StudioButton primaryTab,secondaryTab;
        private readonly Color originalPrimary,originalSecondary;
        private static readonly List<Color> Recent=new List<Color>{Color.FromArgb(35,220,242),Color.FromArgb(167,120,251),Color.FromArgb(75,150,255),Color.FromArgb(240,105,202),Color.White,Color.FromArgb(255,174,94)};
        private bool syncing,editingSecondary;
        internal event EventHandler ColorsChanged;
        internal Color PrimaryColor,SecondaryColor,SelectedColor;
        internal bool AllowSecondary{set{secondaryTab.Enabled=value;}}
        internal ColorPicker(Color initial):this(initial,initial,false){}
        internal ColorPicker(Color first,Color second,bool editSecondary)
        {
            PrimaryColor=originalPrimary=first;SecondaryColor=originalSecondary=second;editingSecondary=editSecondary;
            Text="主色调节";Font=Theme.BodyFont;BackColor=Theme.Background;ForeColor=Theme.Text;AutoScaleMode=AutoScaleMode.Dpi;
            ClientSize=new Size(670,390);FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            Theme.Label(this,"颜色调节",75,18,180,32,16,Theme.Text);
            primaryTab=Theme.Button(this,"主色",389,17,86,33,false);
            secondaryTab=Theme.Button(this,"辅色",484,17,86,33,false);
            primaryTab.Click+=delegate{if(editingSecondary)Switch(false);};secondaryTab.Click+=delegate{if(!editingSecondary)Switch(true);};
            Theme.Button(this,"×",620,17,28,30,false).Click+=delegate{DialogResult=DialogResult.Cancel;Close();};
            plane=new ColorPlane(false){Location=new Point(22,76),Size=new Size(350,206)};Controls.Add(plane);
            hue=new ColorPlane(true){Location=new Point(22,296),Size=new Size(350,16)};Controls.Add(hue);
            plane.Changed+=delegate{SetRgb(Theme.ToColor(Rgb.Hsv(plane.Hue,plane.Saturation,plane.Value)),false);};
            hue.Changed+=delegate{plane.Hue=hue.Hue;plane.Invalidate();SetRgb(Theme.ToColor(Rgb.Hsv(plane.Hue,plane.Saturation,plane.Value)),false);};
            Theme.Label(this,"原色",402,80,86,24,10,Theme.Muted);Theme.Label(this,"新色",541,80,86,24,10,Theme.Muted);
            original=new Panel{Location=new Point(402,108),Size=new Size(86,44)};sample=new Panel{Location=new Point(541,108),Size=new Size(86,44)};Controls.Add(original);Controls.Add(sample);
            Theme.Label(this,"HEX",402,167,86,24,9,Theme.Muted);
            hex=new TextBox{Location=new Point(402,192),Size=new Size(225,26),BackColor=Theme.Card,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle,MaxLength=7};Controls.Add(hex);
            hex.TextChanged+=delegate{if(syncing)return;try{SetRgb(Theme.Parse(hex.Text),true);error.Text="";}catch{error.Text="请输入六位色值";}};
            string[] names={"R","G","B"};
            for(int i=0;i<3;i++)
            {
                Theme.Label(this,names[i],402+i*78,234,68,20,9,Theme.Muted);
                rgb[i]=new NumericUpDown{Minimum=0,Maximum=255,Location=new Point(402+i*78,258),Size=new Size(68,25),BackColor=Theme.Card,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle};
                Controls.Add(rgb[i]);rgb[i].ValueChanged+=delegate{if(!syncing)SetRgb(Color.FromArgb((int)rgb[0].Value,(int)rgb[1].Value,(int)rgb[2].Value),true);};
            }
            error=Theme.Label(this,"",402,298,225,22,9,Color.FromArgb(255,155,145));Theme.Label(this,"最近使用",22,329,120,21,9,Theme.Muted);
            for(int i=0;i<Recent.Count&&i<8;i++)
            {
                Color color=Recent[i];Panel chip=new Panel{Location=new Point(22+i*36,353),Size=new Size(27,21),BackColor=color,Cursor=Cursors.Hand};Controls.Add(chip);chip.Click+=delegate{SetRgb(color,true);};
            }
            StudioButton cancel=Theme.Button(this,"取消",430,339,86,35,false),ok=Theme.Button(this,"确认颜色",528,339,120,35,true);cancel.DialogResult=DialogResult.Cancel;
            ok.Click+=delegate
            {
                try{SetRgb(Theme.Parse(hex.Text),true);Remember(PrimaryColor);Remember(SecondaryColor);DialogResult=DialogResult.OK;Close();}
                catch(FormatException){error.Text="请输入六位色值";}
            };
            AcceptButton=ok;CancelButton=cancel;Switch(editSecondary);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);Theme.Surface(e.Graphics,ClientRectangle,true);Theme.Brand(e.Graphics,22,24);
            using(Pen p=new Pen(Theme.Line)){e.Graphics.DrawLine(p,22,61,648,61);e.Graphics.DrawLine(p,386,77,386,312);}
        }
        private static void Remember(Color color){Recent.Remove(color);Recent.Insert(0,color);if(Recent.Count>8)Recent.RemoveAt(8);}
        private void Switch(bool second)
        {
            editingSecondary=second;primaryTab.Primary=!second;secondaryTab.Primary=second;primaryTab.Invalidate();secondaryTab.Invalidate();
            original.BackColor=second?originalSecondary:originalPrimary;
            SetRgb(second?SecondaryColor:PrimaryColor,true);
        }
        private void SetRgb(Color color,bool setPlane)
        {
            bool changed=(editingSecondary?SecondaryColor:PrimaryColor).ToArgb()!=color.ToArgb();
            syncing=true;
            try
            {
                SelectedColor=color;if(editingSecondary)SecondaryColor=color;else PrimaryColor=color;
                sample.BackColor=color;
                if(!hex.Focused||!setPlane)hex.Text=Theme.Hex(color);
                rgb[0].Value=color.R;rgb[1].Value=color.G;rgb[2].Value=color.B;error.Text="";
                if(setPlane)
                {
                    double max=Math.Max(color.R,Math.Max(color.G,color.B))/255.0,min=Math.Min(color.R,Math.Min(color.G,color.B))/255.0;
                    double nextHue=max>min?color.GetHue():plane.Hue,nextS=max==0?0:(max-min)/max;
                    if(plane.Hue!=nextHue||plane.Saturation!=nextS||plane.Value!=max)
                    {plane.Hue=nextHue;plane.Saturation=nextS;plane.Value=max;plane.Invalidate();}
                    if(hue.Hue!=nextHue){hue.Hue=nextHue;hue.Invalidate();}
                }
            }
            finally{syncing=false;}
            if(changed&&ColorsChanged!=null)ColorsChanged(this,EventArgs.Empty);
        }
    }
}
