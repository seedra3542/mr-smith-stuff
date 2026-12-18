using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace MrSmithPet
{
    public sealed class Settings
    {
        public List<string> Worn { get; set; } = new List<string>();
        public double Size { get; set; } = 16;
        public bool Wander { get; set; } = true;
        public bool Mute { get; set; }

        static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MrSmithPet", "settings.json"); }
        }

        public static Settings Load()
        {
            try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings(); }
            catch { return new Settings(); }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
            }
            catch { /* settings are best-effort */ }
        }
    }
}
