using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace DuskdreamGUI
{
    // Player guilds and categories, and the highlight lines built from them.
    //   wiki-guilds.txt   name -> guild, from Elanthipedia (Prime players)
    //   look-guilds.txt   name -> guild, learned from LOOK
    //   guilds.txt        name -> guild, set by hand (/dd guild)
    //   players.txt       name -> category (Me, Spouse, Enemy, Friend, Acquaintance)
    //   colors.txt        guild or category -> #hex (overrides)
    internal class Players
    {
        readonly Plugin plugin;
        readonly Settings settings;
        public Dictionary<string, string> Wiki, Look, Manual, Category, ColorOverride;

        public Players(Plugin plugin, Settings settings)
        {
            this.plugin = plugin;
            this.settings = settings;
            Wiki = settings.LoadMap("wiki-guilds.txt");
            Look = settings.LoadMap("look-guilds.txt");
            Manual = settings.LoadMap("guilds.txt");
            Category = settings.LoadMap("players.txt");
            ColorOverride = settings.LoadMap("colors.txt");
        }

        public void Save()
        {
            settings.SaveMap("wiki-guilds.txt", Wiki);
            settings.SaveMap("look-guilds.txt", Look);
            settings.SaveMap("guilds.txt", Manual);
            settings.SaveMap("players.txt", Category);
            settings.SaveMap("colors.txt", ColorOverride);
        }

        public static string NormalizeGuild(string text)
        {
            string k = Regex.Replace((text ?? "").ToLower(), @"[\s_]", "");
            if (k == "mm") return "Moon Mage";
            if (k == "wm") return "Warrior Mage";
            if (k == "necro") return "Necromancer";
            foreach (string[] g in Data.Guilds)
                if (g[0].ToLower().Replace(" ", "") == k) return g[0];
            return null;
        }

        public static string NormalizeCategory(string text)
        {
            foreach (string[] c in Data.Categories)
                if (string.Equals(c[0], text, StringComparison.OrdinalIgnoreCase)) return c[0];
            return null;
        }

        public string GuildOf(string name)
        {
            string g;
            if (Manual.TryGetValue(name, out g)) return g;
            if (Wiki.TryGetValue(name, out g)) return g;
            if (Look.TryGetValue(name, out g)) return g;
            return null;
        }

        public string ColorOf(string key)
        {
            string c;
            if (ColorOverride.TryGetValue(key, out c)) return c;
            foreach (string[] g in Data.Guilds) if (g[0] == key) return g[1];
            foreach (string[] k in Data.Categories) if (k[0] == key) return k[1];
            return null;
        }

        // Color for a name in the sidebar, or null.
        public string NameColor(string name, string me)
        {
            string cat;
            if (string.Equals(name, me, StringComparison.OrdinalIgnoreCase)) return ColorOf("Me");
            if (Category.TryGetValue(name, out cat) && (cat == "Spouse" || cat == "Enemy")) return ColorOf(cat);
            string g = GuildOf(name);
            if (g != null) return ColorOf(g);
            if (Category.TryGetValue(name, out cat)) return ColorOf(cat);
            return null;
        }

        // ------------------------------------------------------------ highlight lines
        // One regexp per guild and per category. Later lines win in Genie,
        // so categories come after guilds and Spouse / Enemy come last.
        public List<string> HighlightLines(ThemeDef theme, string me)
        {
            List<string> lines = new List<string>();
            Dictionary<string, List<string>> byKey = new Dictionary<string, List<string>>();
            Action<string, string> add = delegate(string key, string name)
            {
                if (!Regex.IsMatch(name, @"^[A-Z][A-Za-z'\-]+$")) return;
                List<string> l;
                if (!byKey.TryGetValue(key, out l)) { l = new List<string>(); byKey[key] = l; }
                if (!l.Contains(name)) l.Add(name);
            };

            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string n in Wiki.Keys) names.Add(n);
            foreach (string n in Look.Keys) names.Add(n);
            foreach (string n in Manual.Keys) names.Add(n);
            foreach (string n in names)
            {
                string g = GuildOf(n);
                if (g != null) add(g, n);
            }
            foreach (KeyValuePair<string, string> kv in Category) add(kv.Value, kv.Key);
            if (!string.IsNullOrEmpty(me)) add("Me", me);

            List<string> order = new List<string>();
            foreach (string[] g in Data.Guilds) order.Add(g[0]);
            order.Add("Acquaintance"); order.Add("Friend"); order.Add("Me"); order.Add("Enemy"); order.Add("Spouse");

            foreach (string key in order)
            {
                List<string> l;
                if (!byKey.TryGetValue(key, out l) || l.Count == 0) continue;
                l.Sort(StringComparer.Ordinal);
                string color = Colors.FitHex(ColorOf(key) ?? "#B0B0B0", theme.Background);
                // keep each line a sensible size
                for (int i = 0; i < l.Count; i += 400)
                {
                    List<string> chunk = l.GetRange(i, Math.Min(400, l.Count - i));
                    lines.Add(GenieConfig.RegexLine(color, @"\b(?:" + string.Join("|", chunk.ToArray()) + @")\b"));
                }
            }
            return lines;
        }

        // ------------------------------------------------------------ LOOK
        // "You see Lord Lasciel Surname, a Human Barbarian."
        static readonly Regex LookLine = new Regex(@"^You see ([A-Z][^,]*?), (?:.*, )?an? ([A-Za-z' \-]+)\.\s*$", RegexOptions.Compiled);

        public bool LearnLook(string text)
        {
            Match m = LookLine.Match(text.Trim());
            if (!m.Success) return false;
            string desc = m.Groups[2].Value;
            string guild = null;
            foreach (string[] g in Data.Guilds)
                if (desc.EndsWith(" " + g[0], StringComparison.OrdinalIgnoreCase)) guild = g[0];
            if (guild == null) return false;
            string who = Regex.Replace(m.Groups[1].Value, @"\s*\(.*?\)", "");
            string[] words = who.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return false;
            string name = words.Length >= 2 ? words[words.Length - 2] : words[0];
            if (!Regex.IsMatch(name, @"^[A-Z][a-z'\-]+$")) name = words[words.Length - 1];
            string old;
            if (Look.TryGetValue(name, out old) && old == guild) return false;
            Look[name] = guild;
            return true;
        }

        // ------------------------------------------------------------ Elanthipedia
        const string Api = "https://elanthipedia.play.net/api.php?action=query&format=json&formatversion=2&list=categorymembers&cmtype=page&cmlimit=500&cmtitle=";

        static List<string> CategoryMembers(string category)
        {
            List<string> titles = new List<string>();
            string cont = null;
            for (int guard = 0; guard < 40; guard++)
            {
                string url = Api + Uri.EscapeDataString(category) + (cont != null ? "&cmcontinue=" + Uri.EscapeDataString(cont) : "");
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "DuskdreamGUI-Genie";
                req.Timeout = 20000;
                string body;
                using (WebResponse resp = req.GetResponse())
                using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    body = r.ReadToEnd();
                foreach (Match m in Regex.Matches(body, "\"title\":\"((?:[^\"\\\\]|\\\\.)*)\""))
                    titles.Add(Regex.Unescape(m.Groups[1].Value));
                Match c = Regex.Match(body, "\"cmcontinue\":\"((?:[^\"\\\\]|\\\\.)*)\"");
                if (!c.Success) break;
                cont = Regex.Unescape(c.Groups[1].Value);
            }
            return titles;
        }

        // Reads the Prime player guild lists in the background, then calls done(count) or done(-1).
        public void RefreshWiki(Action<int> done)
        {
            Thread t = new Thread(delegate()
            {
                int count = -1;
                try
                {
                    try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
                    HashSet<string> prime = new HashSet<string>(CategoryMembers("Category:Player_Prime"));
                    Dictionary<string, string> guilds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string[] g in Data.Guilds)
                    {
                        foreach (string name in CategoryMembers("Category:Player_" + g[0].Replace(" ", "_")))
                            if (prime.Contains(name) && name.IndexOf(':') < 0 && name.IndexOf('/') < 0)
                                guilds[name] = g[0];
                    }
                    if (guilds.Count > 0)
                    {
                        Wiki = guilds;
                        settings.Set("wikiTime", DateTime.UtcNow.ToString("o"));
                        count = guilds.Count;
                    }
                }
                catch (Exception ex)
                {
                    plugin.Echo("Elanthipedia: " + ex.Message);
                }
                done(count);
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
