using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Leia
{
    internal sealed class Settings
    {
        public string Size { get; set; }
        public int Speed { get; set; }
        public int Intensity { get; set; }
        public int AnimationRate { get; set; }
        public string Monitor { get; set; }
        public bool Sounds { get; set; }
        public bool Autostart { get; set; }
        public bool WorkPause { get; set; }
        public bool Hidden { get; set; }
        public double DesktopSeconds { get; set; }
        public string Profile { get; set; }
        public string Theme { get; set; }
        public bool PauseFullScreen { get; set; }

        public Settings()
        {
            Size = "Media";
            Speed = 100;
            Intensity = 2;
            AnimationRate = 100;
            Monitor = "";
            Profile = "Balanced";
            Theme = "Sistema";
            PauseFullScreen = true;
        }

        public int Height() { return Size == "Piccola" ? 57 : Size == "Grande" ? 112 : 80; }
        public Settings Copy() { return (Settings)MemberwiseClone(); }

        public void Normalize()
        {
            if (Size != "Piccola" && Size != "Grande") Size = "Media";
            Speed = Math.Min(160,Math.Max(45,Speed));
            Intensity = Math.Min(3,Math.Max(0,Intensity));
            AnimationRate = Math.Min(105,Math.Max(85,AnimationRate));
            if (Profile != "Zen" && Profile != "Playful" && Profile != "Chaos") Profile = "Balanced";
            if (Theme != "Chiaro" && Theme != "Scuro") Theme = "Sistema";
            if (double.IsInfinity(DesktopSeconds) || double.IsNaN(DesktopSeconds) || DesktopSeconds < 0 ||
                DesktopSeconds > TimeSpan.MaxValue.TotalSeconds/2) DesktopSeconds = 0;
            if (Monitor == null) Monitor = "";
        }
    }

    internal sealed class SettingsManager
    {
        private readonly string file;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "LeiaDesktopCompanion";

        public SettingsManager(string directory) { file = Path.Combine(directory,"settings.json"); }

        public Settings Read(bool readAutostart)
        {
            Settings settings = ReadFile(file) ?? ReadFile(file+".bak") ?? new Settings();
            settings.Normalize();
            if (readAutostart)
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    settings.Autostart = key != null && string.Equals(key.GetValue(RunName) as string,
                        Command(),StringComparison.OrdinalIgnoreCase);
            }
            return settings;
        }

        private static string Command() { return "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --startup"; }

        private Settings ReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try { return json.Deserialize<Settings>(File.ReadAllText(path,Encoding.UTF8)); }
            catch (Exception ex)
            {
                if (!(ex is ArgumentException || ex is InvalidOperationException || ex is IOException)) throw;
                return null;
            }
        }

        public void Save(Settings settings)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string staging = file+".tmp";
            File.WriteAllText(staging,json.Serialize(settings)+Environment.NewLine,new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(staging,file,file+".bak");
            else File.Move(staging,file);
        }

        public static void SetAutostart(bool enabled)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled) key.SetValue(RunName,Command(),RegistryValueKind.String);
                else key.DeleteValue(RunName,false);
            }
        }
    }
}
