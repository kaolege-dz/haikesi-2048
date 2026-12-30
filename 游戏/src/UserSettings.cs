using System;
using System.Globalization;
using System.IO;

namespace Augment2048
{
    public sealed class UserSettings
    {
        public double MusicVolume = 0.65;
        public double SoundVolume = 0.80;
        public bool Fullscreen = true;

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Haikesi2048");
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static UserSettings Load()
        {
            UserSettings s = new UserSettings();
            try
            {
                if (!File.Exists(SettingsPath)) return s;
                string[] lines = File.ReadAllLines(SettingsPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    int eq = lines[i].IndexOf('=');
                    if (eq <= 0) continue;
                    string key = lines[i].Substring(0, eq).Trim();
                    string val = lines[i].Substring(eq + 1).Trim();
                    double number;
                    if (key == "MusicVolume" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                        s.MusicVolume = Math.Max(0.0, Math.Min(1.0, number));
                    else if (key == "SoundVolume" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                        s.SoundVolume = Math.Max(0.0, Math.Min(1.0, number));
                    else if (key == "Fullscreen") s.Fullscreen = val != "0";
                }
            }
            catch
            {
                // Corrupt or inaccessible preferences fall back to defaults.
            }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = SettingsPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, new string[]
                {
                    "MusicVolume=" + MusicVolume.ToString("0.###", CultureInfo.InvariantCulture),
                    "SoundVolume=" + SoundVolume.ToString("0.###", CultureInfo.InvariantCulture),
                    "Fullscreen=" + (Fullscreen ? "1" : "0")
                });
            }
            catch
            {
                // Preferences are optional; gameplay continues even if the profile directory is read-only.
            }
        }
    }
}
