using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Campbell.BattleAxLight
{
    public sealed class Settings
    {
        public int Version = 3;
        public string Color = "#FFFFFF";
        public int Brightness = 100;
        public string Effect = "Static";
        public string SecondaryColor = "#3C8DFF";
        public int Speed = 2;
        public int[] EffectSpeeds;
        public bool LightsEnabled = true;

        internal void Validate()
        {
            byte r, g, b;
            if ((Version < 1 || Version > 3) || Brightness < 0 || Brightness > 100 || Speed < 1 || Speed > 5) throw new InvalidDataException("设置文件版本、亮度或速度无效。");
            EffectKind kind;
            if (!Enum.TryParse<EffectKind>(Effect, false, out kind) || !Enum.IsDefined(typeof(EffectKind), kind)) throw new InvalidDataException("灯效名称无效。");
            if(Version<3||EffectSpeeds==null){EffectSpeeds=new int[9];for(int i=0;i<9;i++)EffectSpeeds[i]=Speed;}
            if(EffectSpeeds.Length!=9)throw new InvalidDataException("灯效速度记录无效。");
            for(int i=0;i<9;i++)if(EffectSpeeds[i]<1||EffectSpeeds[i]>5)throw new InvalidDataException("灯效速度超出范围。");
            EffectSpeeds[(int)kind]=Speed;
            ParseColor(Color, out r, out g, out b);
            Color = "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
            ParseColor(SecondaryColor, out r, out g, out b);
            SecondaryColor = "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
            Version = 3;
        }

        internal Settings Copy(){Settings copy=(Settings)MemberwiseClone();if(EffectSpeeds!=null)copy.EffectSpeeds=(int[])EffectSpeeds.Clone();return copy;}

        internal static void ParseColor(string text, out byte red, out byte green, out byte blue)
        {
            string value = (text ?? "").Trim();
            if (value.StartsWith("#", StringComparison.Ordinal)) value = value.Substring(1);
            uint rgb;
            if (value.Length != 6 || !uint.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb)) throw new FormatException("颜色请填写六位十六进制，例如 #FFFFFF。");
            red = (byte)(rgb >> 16); green = (byte)(rgb >> 8); blue = (byte)rgb;
        }
    }

    internal static class Storage
    {
        internal static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
        internal static readonly string SettingsPath = Path.Combine(Root, "settings.json");
        internal static readonly string Executable = System.Reflection.Assembly.GetEntryAssembly().Location;
        private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "CampbellBattleAxLight";
        internal static string StartupCommand { get { return "\"" + Executable + "\" --apply-saved --startup"; } }

        internal static Settings Load(bool required)
        {
            if (!File.Exists(SettingsPath))
            {
                if (required) throw new FileNotFoundException("还没有保存颜色，请先打开工具应用一次。");
                Settings defaults=new Settings();defaults.Validate();return defaults;
            }
            Settings settings = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(SettingsPath, Encoding.UTF8));
            if (settings == null) throw new InvalidDataException("设置文件为空。");
            settings.Validate();
            return settings;
        }

        internal static void Save(Settings settings)
        {
            settings.Validate();
            string temporary = SettingsPath + ".tmp";
            File.WriteAllText(temporary, new JavaScriptSerializer().Serialize(settings), new UTF8Encoding(false));
            if (File.Exists(SettingsPath)) File.Replace(temporary, SettingsPath, SettingsPath + ".bak");
            else File.Move(temporary, SettingsPath);
        }

        internal static void Log(object value)
        {
            File.WriteAllText(Path.Combine(Root, "last-result.json"), new JavaScriptSerializer().Serialize(value), new UTF8Encoding(false));
        }

        internal static bool StartupEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunPath, false))
                return key != null && string.Equals(key.GetValue(RunName) as string, StartupCommand, StringComparison.OrdinalIgnoreCase);
        }

        internal static void SetStartup(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunPath))
            {
                string old = key.GetValue(RunName) as string;
                if (old != null && !string.Equals(old, StartupCommand, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("发现同名的其他启动项，未覆盖。请先核对旧工具位置。");
                if (enabled)
                {
                    Load(true);
                    if (!File.Exists(Executable)) throw new FileNotFoundException("程序路径不存在，无法添加启动项。");
                    if (StartupCommand.Length > 260) throw new InvalidOperationException("程序路径太长，无法添加启动项。");
                    key.SetValue(RunName, StartupCommand, RegistryValueKind.String);
                }
                else if (old != null) key.DeleteValue(RunName, false);
            }
        }
    }
}
