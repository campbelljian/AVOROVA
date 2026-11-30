using System;
using System.Web.Script.Serialization;

namespace Campbell.BattleAxLight
{
    internal enum EffectKind { Static, Breathe, Rainbow, Gradient, Pulse, Blink, Candle, ColorBreathe, Alternate }

    internal struct Rgb
    {
        internal byte R, G, B;
        internal Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }
        internal Rgb Scale(double level) { return new Rgb(ToByte(R * level), ToByte(G * level), ToByte(B * level)); }
        internal static byte ToByte(double x) { return (byte)Math.Max(0, Math.Min(255, Math.Round(x))); }
        internal static Rgb Blend(Rgb a, Rgb b, double t) { return new Rgb(ToByte(a.R + (b.R-a.R)*t), ToByte(a.G+(b.G-a.G)*t), ToByte(a.B+(b.B-a.B)*t)); }
        internal static Rgb Hsv(double h, double s, double v)
        {
            h = (h % 360 + 360) % 360;
            double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
            double r=0, g=0, b=0;
            if(h<60){r=c;g=x;} else if(h<120){r=x;g=c;} else if(h<180){g=c;b=x;}
            else if(h<240){g=x;b=c;} else if(h<300){r=x;b=c;} else{r=c;b=x;}
            return new Rgb(ToByte((r+m)*255),ToByte((g+m)*255),ToByte((b+m)*255));
        }
    }

    // Immutable, parsed once per user application. Sampling allocates nothing.
    internal sealed class EffectSpec
    {
        private static readonly Rgb[] RainbowColors={
            new Rgb(255,48,48),new Rgb(255,140,32),new Rgb(255,212,42),
            new Rgb(64,255,112),new Rgb(48,240,255),new Rgb(96,156,255),
            new Rgb(192,96,255),new Rgb(255,64,156),new Rgb(255,228,192)};
        private static readonly byte[] RainbowOrder={0,2,7,5,3,1,6,4,8};
        private static readonly Rgb[] ColorBreatheColors={
            RainbowColors[0],RainbowColors[4],RainbowColors[1],RainbowColors[5],
            RainbowColors[2],RainbowColors[6],RainbowColors[3],RainbowColors[7],new Rgb(32,64,255)};
        private static readonly double[] RainbowHold={3,2.5,2,1.5,1};
        private static readonly double[] RainbowTransition={1,.9,.8,.6,.5};
        internal readonly EffectKind Kind;
        internal readonly Rgb Primary, Secondary;
        internal readonly int Brightness, Speed;
        internal EffectSpec(Settings settings)
        {
            settings = settings.Copy(); settings.Validate();
            Kind = (EffectKind)Enum.Parse(typeof(EffectKind), settings.Effect);
            byte r,g,b; Settings.ParseColor(settings.Color,out r,out g,out b); Primary = new Rgb(r,g,b);
            Settings.ParseColor(settings.SecondaryColor,out r,out g,out b); Secondary = new Rgb(r,g,b);
            Brightness = settings.Brightness; Speed = settings.Speed;
        }
        // UI controls already constrain these values; no string conversion per edit.
        internal EffectSpec(EffectKind kind,Rgb primary,Rgb secondary,int brightness,int speed)
        {Kind=kind;Primary=primary;Secondary=secondary;Brightness=brightness;Speed=speed;}
        private static double Breath(double t){return (1-Math.Cos(t*2*Math.PI/4))*.5;}
        private static Rgb ColorBreath(double t)
        {
            double cycle=t/4,phase=cycle%1,level=.05+.95*Breath(t);
            int index=(int)(cycle%ColorBreatheColors.Length);
            Rgb color=ColorBreatheColors[index];
            // Keep the descending color through minimum; change hue during the next rise.
            if(phase<.5)
            {
                double mix=phase*2;mix=mix*mix*(3-2*mix);
                Rgb previous=ColorBreatheColors[(index+ColorBreatheColors.Length-1)%ColorBreatheColors.Length];
                double red=previous.R+(color.R-previous.R)*mix,green=previous.G+(color.G-previous.G)*mix,blue=previous.B+(color.B-previous.B)*mix;
                // Preserve the floor and round only the final output, avoiding quantized hue steps.
                double scale=level*255/Math.Max(red,Math.Max(green,blue));
                return new Rgb(Rgb.ToByte(red*scale),Rgb.ToByte(green*scale),Rgb.ToByte(blue*scale));
            }
            return color.Scale(level);
        }
        private Rgb Rainbow(double seconds)
        {
            double hold=RainbowHold[Speed-1],transition=RainbowTransition[Speed-1],slot=hold+transition;
            double cycle=seconds%(RainbowOrder.Length*slot);int index=(int)(cycle/slot);
            double mix=(cycle-index*slot-hold)/transition;
            if(mix<=0)return RainbowColors[RainbowOrder[index]];
            mix=mix*mix*(3-2*mix);
            return Rgb.Blend(RainbowColors[RainbowOrder[index]],RainbowColors[RainbowOrder[(index+1)%RainbowOrder.Length]],mix);
        }
        internal Rgb Sample(double seconds)
        {
            if(Kind==EffectKind.Rainbow)return Rainbow(seconds);
            double t = seconds * Speed / 2.0;
            switch(Kind)
            {
                case EffectKind.Breathe: return Primary.Scale(.05+.95*Breath(t));
                case EffectKind.Gradient: return Rgb.Blend(Primary, Secondary, Breath(t));
                case EffectKind.Pulse:
                    double p = t % 2.4;
                    return Primary.Scale(.05 + .95 * Math.Max(Math.Exp(-Math.Pow((p-.35)/.13,2)), .65*Math.Exp(-Math.Pow((p-.75)/.16,2))));
                case EffectKind.Blink: return Primary.Scale(t % 1.5 < .75 ? 1 : 0);
                case EffectKind.Candle: return Primary.Scale(.72 + .13*Math.Sin(t*7.1) + .09*Math.Sin(t*13.7+1) + .05*Math.Sin(t*23.3));
                case EffectKind.ColorBreathe: return ColorBreath(t);
                case EffectKind.Alternate: return t % 3 < 1.5 ? Primary : Secondary;
                default: return Primary;
            }
        }
    }

    internal static class EffectCatalog
    {
        internal static readonly string[] Names = { "常亮", "呼吸", "彩虹", "双色渐变", "心跳", "闪烁", "烛光", "彩色呼吸", "双色交替" };
        internal static bool TwoColors(EffectKind kind) { return kind == EffectKind.Gradient || kind == EffectKind.Alternate; }
        internal static bool UsesPrimary(EffectKind kind) { return kind != EffectKind.Rainbow && kind != EffectKind.ColorBreathe; }
        internal static void SelfTest()
        {
            Settings old = new JavaScriptSerializer().Deserialize<Settings>("{\"Version\":1,\"Color\":\"#BD46B7\",\"Brightness\":100}");
            old.Validate();
            if(old.Version!=3 || old.Color!="#BD46B7" || old.Effect!="Static" || old.Speed!=2||old.EffectSpeeds.Length!=9) throw new Exception("旧设置迁移失败。");
            Rgb a=Rgb.Hsv(0,1,1), b=Rgb.Hsv(120,1,1), c=Rgb.Hsv(240,1,1);
            if(a.R!=255||a.G!=0||b.G!=255||b.R!=0||c.B!=255||c.G!=0) throw new Exception("HSV基色错误。");
            foreach(EffectKind kind in Enum.GetValues(typeof(EffectKind)))
            {
                Settings s=new Settings { Effect=kind.ToString(),Color="#FF8000",SecondaryColor="#0080FF" };
                foreach(int speed in new int[]{1,2,5})
                {
                    s.Speed=speed; EffectSpec spec=new EffectSpec(s);
                    for(int i=0;i<2000;i++) spec.Sample(i*.017);
                }
            }
            string[] rainbowFixture={"FF3030","FFD42A","FF409C","609CFF","40FF70","FF8C20","C060FF","30F0FF","FFE4C0"};
            double[] holds={3,2.5,2,1.5,1},transitions={1,.9,.8,.6,.5};
            foreach(int speed in new int[]{1,2,3,4,5})
            {
                EffectSpec rainbow=new EffectSpec(new Settings{Effect="Rainbow",Speed=speed});Rgb last=rainbow.Sample(0);
                double hold=holds[speed-1],transition=transitions[speed-1],slot=hold+transition;
                if(hold<1||hold<2*transition)throw new Exception("彩虹停留时间不足。");
                for(int color=0;color<9;color++)
                {
                    byte red,green,blue;Settings.ParseColor(rainbowFixture[color],out red,out green,out blue);
                    Rgb start=rainbow.Sample(color*slot),held=rainbow.Sample(color*slot+hold-.001);
                    if(start.R!=red||start.G!=green||start.B!=blue||held.R!=red||held.G!=green||held.B!=blue)throw new Exception("彩虹色点或停留时间错误。");
                    Rgb current=new Rgb(red,green,blue);
                    Settings.ParseColor(rainbowFixture[(color+1)%rainbowFixture.Length],out red,out green,out blue);
                    Rgb midpoint=rainbow.Sample(color*slot+hold+transition*.5),expected=Rgb.Blend(current,new Rgb(red,green,blue),.5);
                    if(Math.Abs(midpoint.R-expected.R)>1||Math.Abs(midpoint.G-expected.G)>1||Math.Abs(midpoint.B-expected.B)>1)throw new Exception("彩虹过渡时间或循环顺序错误。");
                }
                for(int i=1;i<=(int)Math.Round(slot*9*1000);i++)
                {
                    Rgb now=rainbow.Sample(i*.001);
                    if(now.R+now.G+now.B<300||Math.Abs(now.R-last.R)>2||Math.Abs(now.G-last.G)>2||Math.Abs(now.B-last.B)>2)throw new Exception("彩虹出现黑帧或跳变。");
                    last=now;
                }
            }
            EffectSpec breathe=new EffectSpec(new Settings{Effect="Breathe"});
            if(breathe.Sample(0).R!=13||breathe.Sample(2).R!=255||breathe.Sample(4).R!=13) throw new Exception("呼吸底光或周期错误。");
            EffectSpec gradient=new EffectSpec(new Settings{Effect="Gradient",Color="#FF0000",SecondaryColor="#0000FF"});
            if(gradient.Sample(0).R!=255||gradient.Sample(2).B!=255)throw new Exception("渐变端点错误。");
            bool rejected=false;try{new Settings{Effect="Unknown"}.Validate();}catch{rejected=true;}
            if(!rejected)throw new Exception("未知灯效未拒绝。");
        }
    }
}
