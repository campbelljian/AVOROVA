using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;

namespace Campbell.BattleAxLight
{
    // Test-only path redirection keeps these checks away from the user's real settings.
    internal static class StorageChecks
    {
        private static void Check(bool value,string message){if(!value)throw new Exception(message);}
        private static void Redirect(string root)
        {
            Type type=typeof(Storage);string initialized=Storage.SettingsPath;
            type.GetField("Root",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,root);
            type.GetField("SettingsPath",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Path.Combine(root,"settings.json"));
        }
        private static string Json(Settings settings){return new JavaScriptSerializer().Serialize(settings);}
        private static int Main()
        {
            try
            {
                string fixture=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification","portable-fixture-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                string app=Path.Combine(fixture,"app");Directory.CreateDirectory(app);Redirect(app);
                Check(Storage.Load(false).EffectSpeeds.Length==9&&Directory.GetFiles(app).Length==0,"Defaults wrote files or lost speed memory");
                bool missing=false;try{Storage.Load(true);}catch(FileNotFoundException){missing=true;}Check(missing,"Required settings silently defaulted");
                string legacy="{\"Version\":2,\"Color\":\"#FF008C\",\"Brightness\":75,\"Effect\":\"Rainbow\",\"SecondaryColor\":\"#3C8DFF\",\"Speed\":4}";
                string legacyPath=Path.Combine(app,"settings.json");File.WriteAllText(legacyPath,legacy);
                Settings migrated=Storage.Load(true);
                Check(migrated.Version==3&&migrated.Speed==4&&migrated.Brightness==75&&migrated.LightsEnabled,"Migration lost current settings or disabled legacy lights");
                foreach(int speed in migrated.EffectSpeeds)Check(speed==4,"Migration lost legacy speed");
                Check(File.ReadAllText(legacyPath)==legacy,"Loading modified the legacy settings");
                Settings next=migrated.Copy();for(int i=0;i<9;i++)next.EffectSpeeds[i]=1+i%5;next.Effect="Breathe";next.Speed=next.EffectSpeeds[1];next.LightsEnabled=false;Storage.Save(next);
                Check(File.ReadAllText(Storage.SettingsPath+".bak")==legacy,"Previous settings backup differs");
                Settings loaded=Storage.Load(true);Check(Json(loaded)==Json(next)&&!loaded.LightsEnabled,"Per-effect settings or light switch did not round-trip");
                Settings enabled=loaded.Copy();enabled.LightsEnabled=true;enabled.Validate();
                Check(enabled.Color==loaded.Color&&enabled.SecondaryColor==loaded.SecondaryColor&&enabled.Effect==loaded.Effect&&enabled.Brightness==loaded.Brightness&&enabled.Speed==loaded.Speed&&string.Join(",",enabled.EffectSpeeds)==string.Join(",",loaded.EffectSpeeds),"Light switch changed the stored effect settings");
                DateTime written=File.GetLastWriteTimeUtc(Storage.SettingsPath);Check(Json(Storage.Load(true))==Json(next),"Reload lost settings");
                Check(File.GetLastWriteTimeUtc(Storage.SettingsPath)==written,"Loading rewrote saved settings");
                string moved=Path.Combine(fixture,"moved-app");Directory.CreateDirectory(moved);File.Copy(Storage.SettingsPath,Path.Combine(moved,"settings.json"));Redirect(moved);
                Check(Json(Storage.Load(true))==Json(next),"Moving the folder lost settings");Storage.Log(new{Test="PASS"});
                Check(!File.Exists(Storage.SettingsPath+".tmp")&&File.Exists(Path.Combine(moved,"last-result.json")),"Temporary file left behind or adjacent log missing");
                string fresh=Path.Combine(fixture,"fresh-app");Directory.CreateDirectory(fresh);Redirect(fresh);Check(Storage.Load(false).Effect=="Static"&&Directory.GetFiles(fresh).Length==0,"A fresh EXE inherited another folder's settings");
                File.WriteAllText(Storage.SettingsPath,"invalid");
                bool rejected=false;try{Storage.Load(true);}catch(ArgumentException){rejected=true;}Check(rejected&&File.ReadAllText(Storage.SettingsPath)=="invalid","Invalid settings were accepted or overwritten");
                using(Icon icon=Icon.ExtractAssociatedIcon(Storage.Executable))Check(icon!=null&&icon.Width>0,"Embedded EXE icon unavailable");
                Console.WriteLine("PASS: adjacent portable settings, legacy compatibility, nine speed records, atomic save backup, no writes on load, moved folder, fresh-folder isolation, adjacent log, invalid settings rejection, embedded icon. Fixture: "+fixture);return 0;
            }
            catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
