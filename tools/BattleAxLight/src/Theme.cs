using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Campbell.BattleAxLight
{
    internal static class Theme
    {
        internal static readonly Color Background=Color.FromArgb(7,15,24), Card=Color.FromArgb(13,25,38), Line=Color.FromArgb(43,62,80), Text=Color.FromArgb(235,244,252), Muted=Color.FromArgb(139,164,187), Accent=Color.FromArgb(35,220,242), Purple=Color.FromArgb(167,120,251);
        private static readonly Dictionary<float,Font> fonts=new Dictionary<float,Font>();
        private static Font tileFont;
        internal static Font BodyFont{get{return TextFont(10);}}
        internal static Font SmallFont{get{return TextFont(8.5f);}}
        internal static Font TileFont{get{return tileFont??(tileFont=new Font("Microsoft YaHei UI",12,FontStyle.Bold));}}
        private static Font TextFont(float size)
        {Font font;if(!fonts.TryGetValue(size,out font)){font=new Font("Microsoft YaHei UI",size);fonts.Add(size,font);}return font;}
        internal static void ReleaseUiResources()
        {foreach(Font font in fonts.Values)font.Dispose();fonts.Clear();if(tileFont!=null){tileFont.Dispose();tileFont=null;}BufferedGraphicsManager.Current.Invalidate();}
        internal static GraphicsPath Round(RectangleF r,float radius)
        {
            float d=radius*2;GraphicsPath p=new GraphicsPath();
            p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
        }
        internal static void Surface(Graphics g,Rectangle r,bool selected)
        {
            if(r.Width<2||r.Height<2)return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(GraphicsPath path=Round(new RectangleF(r.X+1,r.Y+1,r.Width-3,r.Height-3),10))
            {
                using(LinearGradientBrush b=new LinearGradientBrush(r,selected?Color.FromArgb(19,55,72):Color.FromArgb(18,32,46),selected?Color.FromArgb(29,29,58):Color.FromArgb(9,20,32),30f))g.FillPath(b,path);
                using(LinearGradientBrush b=new LinearGradientBrush(r,selected?Accent:Line,selected?Purple:Color.FromArgb(34,49,66),25f))
                using(Pen pen=new Pen(b,selected?2:1))g.DrawPath(pen,path);
            }
        }
        internal static Label Label(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool draggable=false)
        {
            Label l=draggable?(Label)new HeaderLabel():new Label();
            l.Text=text;l.Location=new Point(x,y);l.Size=new Size(w,h);l.ForeColor=color;l.Font=TextFont(size);l.BackColor=Color.Transparent;parent.Controls.Add(l);return l;
        }
        internal static StudioButton Button(Control parent,string text,int x,int y,int w,int h,bool accent)
        {
            StudioButton b=new StudioButton{Text=text,Location=new Point(x,y),Size=new Size(w,h),Primary=accent,Font=BodyFont};parent.Controls.Add(b);return b;
        }
        internal static Color ToColor(Rgb rgb){return Color.FromArgb(rgb.R,rgb.G,rgb.B);}
        internal static string Hex(Color c){return "#"+c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");}
        internal static Color Parse(string text){byte r,g,b;Settings.ParseColor(text,out r,out g,out b);return Color.FromArgb(r,g,b);}
        internal static void Brand(Graphics g,int x,int y)
        {
            using(SolidBrush b=new SolidBrush(Accent))for(int i=0;i<3;i++)g.FillPolygon(b,new Point[]{new Point(x+12+i*12,y),new Point(x+20+i*12,y),new Point(x+8+i*12,y+19),new Point(x+i*12,y+19)});
        }
    }

    internal sealed class HeaderLabel : Label
    {
        protected override void WndProc(ref Message message)
        {if(message.Msg==0x84){message.Result=(IntPtr)(-1);return;}base.WndProc(ref message);}
    }

    internal sealed class StatusBadge : Control
    {
        private string value="";
        private Color dot=Theme.Muted;
        internal StatusBadge(){Font=Theme.BodyFont;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
        internal void SetValue(string text,Color color)
        {if(value==text&&dot==color)return;value=text;dot=color;AccessibleName=text;Invalidate();}
        public override string Text{get{return value;}set{SetValue(value??"",dot);}}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.Clear(Theme.Card);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(GraphicsPath path=Theme.Round(new RectangleF(1,1,Width-3,Height-3),12))
            using(Pen pen=new Pen(Theme.Line))g.DrawPath(pen,path);
            using(SolidBrush brush=new SolidBrush(dot))g.FillEllipse(brush,10,(Height-9)/2f,9,9);
            TextRenderer.DrawText(g,value,Font,new Rectangle(25,0,Width-29,Height),Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
        }
    }

    internal sealed class LightSwitch : StudioButton
    {
        private bool enabled=true;
        internal bool Checked{get{return enabled;}set{if(enabled==value)return;enabled=value;AccessibleDescription=value?"灯光开启":"灯光关闭";Invalidate();}}
        protected override bool HoverAffectsPaint{get{return false;}}
        internal LightSwitch(){AccessibleName="灯光开关";AccessibleRole=AccessibleRole.CheckButton;}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            TextRenderer.DrawText(g,"灯光",Theme.BodyFont,new Rectangle(0,0,43,Height),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.VerticalCenter);
            RectangleF track=new RectangleF(50,(Height-23)/2f,49,23);
            using(GraphicsPath path=Theme.Round(track,11.5f))
            using(SolidBrush brush=new SolidBrush(Checked&&Enabled?Theme.Accent:Theme.Line))g.FillPath(brush,path);
            using(SolidBrush brush=new SolidBrush(Enabled?Theme.Text:Theme.Muted))g.FillEllipse(brush,Checked?77:53,(Height-17)/2f,17,17);
        }
    }

    // A plain control has no native Button chrome competing with the rounded paint.
    internal class StudioButton : Control,IButtonControl
    {
        internal bool Primary;
        private bool hover;
        protected virtual bool HoverAffectsPaint{get{return true;}}
        public DialogResult DialogResult{get;set;}
        internal StudioButton(){Cursor=Cursors.Hand;ForeColor=Theme.Text;TabStop=true;AccessibleRole=AccessibleRole.PushButton;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor|ControlStyles.Selectable,true);BackColor=Color.Transparent;}
        public void NotifyDefault(bool value){}
        public void PerformClick(){if(Enabled&&Visible)OnClick(EventArgs.Empty);}
        protected override void OnClick(EventArgs e)
        {
            if(!Enabled)return;
            Form form=FindForm();if(form!=null&&DialogResult!=DialogResult.None)form.DialogResult=DialogResult;
            base.OnClick(e);
        }
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left)Focus();base.OnMouseDown(e);}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);if(!Primary)Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);if(!Primary)Invalidate();}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Space){e.Handled=true;e.SuppressKeyPress=true;PerformClick();}}
        protected override void OnMouseEnter(EventArgs e){hover=true;if(HoverAffectsPaint&&(Primary||!Focused))Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;if(HoverAffectsPaint&&(Primary||!Focused))Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            if(Primary)
            {
                using(GraphicsPath p=Theme.Round(new RectangleF(1,1,Width-3,Height-3),8))
                using(LinearGradientBrush b=new LinearGradientBrush(ClientRectangle,hover?Color.FromArgb(95,238,250):Theme.Accent,Color.FromArgb(0,179,215),20f))g.FillPath(b,p);
            }
            else Theme.Surface(g,ClientRectangle,hover||Focused);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,Enabled?(Primary?Theme.Background:Theme.Text):Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }

    internal sealed class ColorButton : StudioButton
    {
        private Color color=Color.White;
        private string colorText="#FFFFFF";
        protected override bool HoverAffectsPaint{get{return false;}}
        internal Color ColorValue{get{return color;}set{if(color.ToArgb()==value.ToArgb())return;color=value;colorText=Theme.Hex(value);Invalidate();}}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;Theme.Surface(g,ClientRectangle,Focused);
            using(GraphicsPath p=Theme.Round(new RectangleF(11,10,28,Height-21),5))
            using(SolidBrush b=new SolidBrush(Enabled?color:Color.FromArgb(57,69,83)))g.FillPath(b,p);
            TextRenderer.DrawText(g,colorText,Theme.BodyFont,new Rectangle(46,0,Width-66,Height),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
            using(Pen p=new Pen(Theme.Muted,1.5f))g.DrawLines(p,new Point[]{new Point(Width-19,Height/2-2),new Point(Width-15,Height/2+2),new Point(Width-11,Height/2-2)});
        }
    }

    internal sealed class StudioSlider : Control
    {
        internal int Minimum=0,Maximum=100;
        private int current;
        internal event EventHandler ValueChanged;
        internal int Value{get{return current;}set{int v=Math.Max(Minimum,Math.Min(Maximum,value));if(v==current)return;current=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
        internal StudioSlider(){Height=32;Cursor=Cursors.Hand;TabStop=true;AccessibleRole=AccessibleRole.Slider;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float y=Height/2f,x=11+(Width-22f)*(Value-Minimum)/Math.Max(1,Maximum-Minimum);
            using(Pen p=new Pen(Theme.Line,5)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,11,y,Width-11,y);}
            using(Pen p=new Pen(Enabled?Theme.Accent:Theme.Muted,5)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,11,y,x,y);}
            using(SolidBrush b=new SolidBrush(Color.FromArgb(25,Theme.Accent)))g.FillEllipse(b,x-11,y-11,22,22);
            using(SolidBrush b=new SolidBrush(Enabled?Theme.Text:Theme.Muted))g.FillEllipse(b,x-7,y-7,14,14);
            if(Focused)using(Pen p=new Pen(Theme.Accent))g.DrawEllipse(p,x-10,y-10,20,20);
        }
        private void Pick(int x){Value=Minimum+(int)Math.Round((double)(Maximum-Minimum)*Math.Max(0,Math.Min(Width-22,x-11))/Math.Max(1,Width-22));}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Pick(e.X);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)Pick(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
        protected override bool IsInputKey(Keys key){return key==Keys.Left||key==Keys.Right||key==Keys.Home||key==Keys.End||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Left)Value--;else if(e.KeyCode==Keys.Right)Value++;else if(e.KeyCode==Keys.Home)Value=Minimum;else if(e.KeyCode==Keys.End)Value=Maximum;else return;e.Handled=true;}
    }

    internal sealed class EffectTile : Control
    {
        internal bool Selected;
        internal readonly EffectKind Kind;
        private bool hover;
        internal EffectTile(EffectKind kind){Kind=kind;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Cursor=Cursors.Hand;TabStop=true;Font=Theme.TileFont;AccessibleName=EffectCatalog.Names[(int)kind];AccessibleRole=AccessibleRole.RadioButton;}
        protected override void OnMouseEnter(EventArgs e){hover=true;if(!Selected)Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;if(!Selected)Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;Theme.Surface(g,ClientRectangle,Selected||hover);float y=Height/2f;
            g.TranslateTransform(43,y);DrawIcon(g,Kind);g.ResetTransform();
            TextRenderer.DrawText(g,EffectCatalog.Names[(int)Kind],Font,new Rectangle(82,0,Width-94,Height),Theme.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
            if(Selected)using(Pen p=new Pen(Theme.Accent,2))g.DrawLines(p,new Point[]{new Point(Width-24,13),new Point(Width-20,17),new Point(Width-13,9)});
            if(Focused)ControlPaint.DrawFocusRectangle(g,new Rectangle(7,7,Width-14,Height-14),Theme.Muted,Theme.Card);
        }
        private static void DrawIcon(Graphics g,EffectKind kind)
        {
            using(Pen p=new Pen(kind==EffectKind.Candle?Color.FromArgb(255,179,94):Theme.Accent,2.2f))
            using(Pen q=new Pen(Theme.Purple,2.2f))
            {
                p.StartCap=p.EndCap=q.StartCap=q.EndCap=LineCap.Round;
                switch(kind)
                {
                    case EffectKind.Static:
                        g.DrawEllipse(p,-9,-9,18,18);for(int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(p,(float)Math.Cos(a)*14,(float)Math.Sin(a)*14,(float)Math.Cos(a)*20,(float)Math.Sin(a)*20);}break;
                    case EffectKind.Breathe:g.DrawBezier(p,-24,3,-10,3,-10,-20,0,-12);g.DrawBezier(q,0,-12,10,-4,10,20,24,0);break;
                    case EffectKind.Rainbow:g.DrawArc(p,-22,-18,44,44,190,160);g.DrawArc(q,-15,-11,30,30,190,160);g.DrawArc(p,-8,-4,16,16,190,160);break;
                    case EffectKind.Gradient:g.DrawBezier(p,0,0,-35,-38,-35,38,0,0);g.DrawBezier(q,0,0,35,-38,35,38,0,0);break;
                    case EffectKind.Pulse:g.DrawLines(p,new Point[]{new Point(-24,1),new Point(-12,1),new Point(-6,-16),new Point(3,17),new Point(10,-8),new Point(15,1),new Point(24,1)});break;
                    case EffectKind.Blink:for(int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(p,(float)Math.Cos(a)*10,(float)Math.Sin(a)*10,(float)Math.Cos(a)*21,(float)Math.Sin(a)*21);}break;
                    case EffectKind.Candle:g.DrawBezier(p,0,-23,-2,-8,-24,6,-9,19);g.DrawBezier(p,-9,19,18,31,23,-2,0,-23);g.DrawBezier(p,-1,1,-15,13,4,23,7,12);break;
                    case EffectKind.ColorBreathe:g.DrawArc(p,-23,-23,46,46,20,280);g.DrawArc(q,-16,-16,32,32,80,280);g.DrawEllipse(p,-8,-8,16,16);break;
                    case EffectKind.Alternate:g.DrawEllipse(p,-24,-15,30,30);g.DrawEllipse(q,-6,-15,30,30);break;
                }
            }
        }
    }

    internal sealed class LightPreview : Control
    {
        internal Color LightColor=Color.White;
        private GraphicsPath logo;
        private readonly Pen borderPen=new Pen(Theme.Line),outerGlow=new Pen(Color.FromArgb(12,Color.White),16),innerGlow=new Pen(Color.FromArgb(28,Color.White),7);
        private readonly SolidBrush fill=new SolidBrush(Color.White);
        private Color paintedColor=Color.White;
        internal LightPreview(){SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);}
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);if(logo!=null)logo.Dispose();logo=new GraphicsPath();
            using(Font f=new Font("Arial",30,FontStyle.Bold|FontStyle.Italic))
                logo.AddString("COLORFUL",f.FontFamily,(int)f.Style,Height*.66f,PointF.Empty,StringFormat.GenericTypographic);
            RectangleF bounds=logo.GetBounds();using(Matrix m=new Matrix()){m.Translate((Width-bounds.Width)/2-bounds.X,Height*.25f-bounds.Y);logo.Transform(m);}
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.Clear(Theme.Card);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawLine(borderPen,0,Height-1,22,Height-1);g.DrawLine(borderPen,Width-23,0,Width-1,0);
            if(logo!=null)
            {
                if(paintedColor!=LightColor)
                {outerGlow.Color=Color.FromArgb(12,LightColor);innerGlow.Color=Color.FromArgb(28,LightColor);fill.Color=LightColor;paintedColor=LightColor;}
                g.DrawPath(outerGlow,logo);g.DrawPath(innerGlow,logo);g.FillPath(fill,logo);
            }
        }
        protected override void Dispose(bool disposing){if(disposing){if(logo!=null)logo.Dispose();borderPen.Dispose();outerGlow.Dispose();innerGlow.Dispose();fill.Dispose();}base.Dispose(disposing);}
    }
}
