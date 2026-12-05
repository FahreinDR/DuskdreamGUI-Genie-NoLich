using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DuskdreamGUI
{
    // Plain key=value settings in Plugins\DuskdreamGUI\settings.txt.
    // Lists (players, guilds) live in their own files beside it.
    internal class Settings
    {
        public readonly string Folder;
        readonly string file;
        readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Settings(string pluginPath)
        {
            Folder = Path.Combine(pluginPath, "DuskdreamGUI");
            try { Directory.CreateDirectory(Folder); } catch { }
            try { Directory.CreateDirectory(Path.Combine(Folder, "portraits")); } catch { }
            file = Path.Combine(Folder, "settings.txt");
            Load();
        }

        public void Load()
        {
            values.Clear();
            try
            {
                if (!File.Exists(file)) return;
                foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) values[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                List<string> lines = new List<string>();
                List<string> keys = new List<string>(values.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                foreach (string k in keys) lines.Add(k + "=" + values[k]);
                File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }

        public string Get(string key, string fallback)
        {
            string v;
            return values.TryGetValue(key, out v) && v.Length > 0 ? v : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            int v;
            return int.TryParse(Get(key, ""), out v) ? v : fallback;
        }

        public bool GetBool(string key, bool fallback)
        {
            string v = Get(key, "");
            if (v == "") return fallback;
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public void Set(string key, string value) { values[key] = value ?? ""; }
        public void Set(string key, int value) { values[key] = value.ToString(); }
        public void Set(string key, bool value) { values[key] = value ? "1" : "0"; }

        // name<TAB>value lists
        public Dictionary<string, string> LoadMap(string name)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string path = Path.Combine(Folder, name);
                if (!File.Exists(path)) return map;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int i = line.IndexOf('\t');
                    if (i > 0) map[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch { }
            return map;
        }

        public void SaveMap(string name, Dictionary<string, string> map)
        {
            try
            {
                List<string> keys = new List<string>(map.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                List<string> lines = new List<string>();
                foreach (string k in keys) lines.Add(k + "\t" + map[k]);
                File.WriteAllLines(Path.Combine(Folder, name), lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }
}
