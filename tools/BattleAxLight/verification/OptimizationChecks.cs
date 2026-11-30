using System;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;

namespace Campbell.BattleAxLight
{
    internal static class OptimizationChecks
    {
        private static int Main(string[] args)
        {
            try
            {
                Settings legacy=new JavaScriptSerializer().Deserialize<Settings>("{\"Version\":2,\"Effect\":\"Rainbow\",\"Speed\":1}");legacy.Validate();
                if(legacy.Version!=3||legacy.EffectSpeeds.Length!=9)throw new Exception("Speed memory migration failed");
                foreach(int value in legacy.EffectSpeeds)if(value!=1)throw new Exception("Legacy speed not preserved");
                legacy.Effect="Breathe";legacy.Speed=4;legacy.Validate();
                legacy.Effect="ColorBreathe";legacy.Speed=3;legacy.Validate();
                Settings roundtrip=new JavaScriptSerializer().Deserialize<Settings>(new JavaScriptSerializer().Serialize(legacy));roundtrip.Validate();
                if(roundtrip.Speed!=3||roundtrip.EffectSpeeds[(int)EffectKind.Rainbow]!=1||roundtrip.EffectSpeeds[(int)EffectKind.Breathe]!=4||roundtrip.EffectSpeeds[(int)EffectKind.ColorBreathe]!=3)throw new Exception("Independent speed persistence failed");
                Settings snapshot=roundtrip.Copy();roundtrip.EffectSpeeds[(int)EffectKind.Rainbow]=5;
                if(snapshot.EffectSpeeds[(int)EffectKind.Rainbow]!=1)throw new Exception("Speed snapshots share mutable data");
                bool invalid=false;try{new Settings{EffectSpeeds=new int[8]}.Validate();}catch(InvalidDataException){invalid=true;}
                if(!invalid)throw new Exception("Invalid speed history accepted");
                Assembly previous=Assembly.LoadFrom(args[0]);
                Type settingsType=previous.GetType("Campbell.BattleAxLight.Settings"),specType=previous.GetType("Campbell.BattleAxLight.EffectSpec"),rgbType=previous.GetType("Campbell.BattleAxLight.Rgb");
                ConstructorInfo constructor=specType.GetConstructor(BindingFlags.Instance|BindingFlags.NonPublic,null,new Type[]{settingsType},null);
                MethodInfo sample=specType.GetMethod("Sample",BindingFlags.Instance|BindingFlags.NonPublic);
                FieldInfo red=rgbType.GetField("R",BindingFlags.Instance|BindingFlags.NonPublic),green=rgbType.GetField("G",BindingFlags.Instance|BindingFlags.NonPublic),blue=rgbType.GetField("B",BindingFlags.Instance|BindingFlags.NonPublic);
                int comparisons=0;
                foreach(EffectKind kind in Enum.GetValues(typeof(EffectKind)))
                foreach(int speed in new int[]{1,2,5})
                {
                    if(kind==EffectKind.Rainbow&&Array.IndexOf(args,"--all-effects")<0)continue;
                    if(kind==EffectKind.ColorBreathe&&Array.IndexOf(args,"--color-breathe-change")>=0)continue;
                    if((kind==EffectKind.Breathe||kind==EffectKind.ColorBreathe)&&Array.IndexOf(args,"--breathing-change")>=0)continue;
                    Settings settings=new Settings{Effect=kind.ToString(),Color="#FF8001",SecondaryColor="#1264EF",Speed=speed};
                    object oldSettings=new JavaScriptSerializer().Deserialize(new JavaScriptSerializer().Serialize(new{Version=2,settings.Effect,settings.Color,settings.SecondaryColor,settings.Speed,settings.Brightness}),settingsType);
                    object oldSpec=constructor.Invoke(new object[]{oldSettings});EffectSpec current=new EffectSpec(settings);
                    EffectSpec direct=new EffectSpec(kind,current.Primary,current.Secondary,current.Brightness,speed);
                    for(int i=0;i<2000;i++)
                    {
                        double seconds=i*.017;object old=sample.Invoke(oldSpec,new object[]{seconds});Rgb now=current.Sample(seconds),ui=direct.Sample(seconds);
                        if((byte)red.GetValue(old)!=now.R||(byte)green.GetValue(old)!=now.G||(byte)blue.GetValue(old)!=now.B||now.R!=ui.R||now.G!=ui.G||now.B!=ui.B)throw new Exception("Output changed: "+kind+" "+seconds);
                        comparisons++;
                    }
                }
                EffectCatalog.SelfTest();
                EffectSpec rainbow=new EffectSpec(new Settings{Effect="Rainbow",Speed=1}),breath=new EffectSpec(new Settings{Effect="ColorBreathe",Speed=1});
                int darkRainbow=0,darkBreath=0;int minBreathPeak=255,maxBreathPeak=0;
                for(int i=0;i<=8000;i++)
                {
                    Rgb r=rainbow.Sample(i*.001),b=breath.Sample(i*.001);
                    if(r.R+r.G+r.B==0)darkRainbow++;if(b.R+b.G+b.B==0)darkBreath++;
                    int peak=Math.Max(b.R,Math.Max(b.G,b.B));minBreathPeak=Math.Min(minBreathPeak,peak);maxBreathPeak=Math.Max(maxBreathPeak,peak);
                }
                if(darkRainbow!=0||darkBreath!=0||minBreathPeak!=13||maxBreathPeak!=255)throw new Exception("Rainbow/ColorBreathe distinction or breathing floor failed");
                CheckBreathe();
                CheckColorBreathe();
                Console.WriteLine("PASS: speed migration, independent persistence and snapshot isolation; "+comparisons+" effect samples unchanged; both breathing effects retain a 5% floor and existing periods.");return 0;
            }
            catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
        private static void CheckBreathe()
        {
            for(int speed=1;speed<=5;speed++)
            {
                EffectSpec spec=new EffectSpec(new Settings{Effect="Breathe",Speed=speed,Color="#FF008C"});double period=8.0/speed;
                EffectSpec direct=new EffectSpec(EffectKind.Breathe,spec.Primary,spec.Secondary,spec.Brightness,speed);
                foreach(double phase in new double[]{0,.25,.5,.75,1})
                {
                    Rgb actual=spec.Sample(phase*period),ui=direct.Sample(phase*period);
                    double level=phase==.5?1:phase==.25||phase==.75?.525:.05;
                    if(Math.Abs(actual.R-Math.Round(255*level))>1||actual.G!=0||Math.Abs(actual.B-Math.Round(140*level))>1||actual.R!=ui.R||actual.G!=ui.G||actual.B!=ui.B)throw new Exception("Breathe floor, peak, timing or preview differs");
                }
            }
        }
        private static void CheckColorBreathe()
        {
            string[] colors={"FF3030","30F0FF","FF8C20","609CFF","FFD42A","C060FF","40FF70","FF409C","2040FF"};
            for(int speed=1;speed<=5;speed++)
            {
                EffectSpec spec=new EffectSpec(new Settings{Effect="ColorBreathe",Speed=speed});double period=8.0/speed;
                for(int cycle=0;cycle<18;cycle++)
                {
                    byte red,green,blue;Settings.ParseColor(colors[cycle%colors.Length],out red,out green,out blue);
                    Rgb peak=spec.Sample((cycle+.5)*period);
                    if(peak.R!=red||peak.G!=green||peak.B!=blue)throw new Exception("ColorBreathe palette or speed changed");
                    foreach(double phase in new double[]{.5,.6,.75,.9,.95,1})
                    {
                        Rgb actual=spec.Sample((cycle+phase)*period);
                        double level=.05+.95*(1-Math.Cos(phase*2*Math.PI))*.5;
                        if(Math.Abs(actual.R-Math.Round(red*level))>1||Math.Abs(actual.G-Math.Round(green*level))>1||Math.Abs(actual.B-Math.Round(blue*level))>1)throw new Exception("ColorBreathe changed hue while descending or at minimum");
                    }
                    byte previousRed,previousGreen,previousBlue;Settings.ParseColor(colors[(cycle+colors.Length-1)%colors.Length],out previousRed,out previousGreen,out previousBlue);
                    Rgb minimum=spec.Sample(cycle*period),rising=spec.Sample((cycle+.25)*period);
                    Rgb halfway=Rgb.Blend(new Rgb(previousRed,previousGreen,previousBlue),new Rgb(red,green,blue),.5);
                    halfway=halfway.Scale(255.0/Math.Max(halfway.R,Math.Max(halfway.G,halfway.B))).Scale(.525);
                    if(minimum.R!=Math.Round(previousRed*.05)||minimum.G!=Math.Round(previousGreen*.05)||minimum.B!=Math.Round(previousBlue*.05)||Math.Abs(rising.R-halfway.R)>1||Math.Abs(rising.G-halfway.G)>1||Math.Abs(rising.B-halfway.B)>1)throw new Exception("ColorBreathe does not retain the previous minimum and blend halfway through the rise");
                }
                EffectSpec direct=new EffectSpec(EffectKind.ColorBreathe,spec.Primary,spec.Secondary,spec.Brightness,speed);
                Rgb last=spec.Sample(0);
                for(int tick=1;tick<=(int)Math.Round(18*period*1000);tick++)
                {
                    double seconds=tick*.001;Rgb now=spec.Sample(seconds),ui=direct.Sample(seconds);
                    int peak=Math.Max(now.R,Math.Max(now.G,now.B));
                    if(peak<13||peak>255||now.R!=ui.R||now.G!=ui.G||now.B!=ui.B||Math.Abs(now.R-last.R)>2||Math.Abs(now.G-last.G)>2||Math.Abs(now.B-last.B)>2)throw new Exception("ColorBreathe has a dark frame, discontinuity or preview mismatch at speed="+speed+" seconds="+seconds+" previous="+last.R+","+last.G+","+last.B+" current="+now.R+","+now.G+","+now.B+" peak="+peak);
                    last=now;
                }
            }
            Console.WriteLine("PASS: all 9 non-white colors retain hue while dimming, blend during the next rise, wrap correctly and retain all 5 speed periods; preview samples agree.");
        }
    }
}
