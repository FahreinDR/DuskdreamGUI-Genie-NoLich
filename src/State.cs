using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DuskdreamGUI
{
    internal class Injury
    {
        public string Kind;   // "Injury", "Scar", "Nsys"
        public int Level;     // 1-3
    }

    internal class ActiveSpell
    {
        public string Name;
        public string Time;   // "12 roisaen", "OM", "Indefinite", "87%"
        public int Minutes;   // -1 when not a number
    }

    // Everything the sidebar shows. Genie variables are read on a timer
    // (Refresh); the rest comes from ParseXML / ParseText / ParseInput.
    internal class GameState
    {
        public readonly object Lock = new object();

        // identity
        public string Name = "", Race = "", Guild = "", Circle = "";

        // vitals 0-100
        public int Health = 100, Mana = 100, Concentration = 100, Stamina = 100, Spirit = 100;

        public string RightHand = "Empty", LeftHand = "Empty", Spell = "None";
        public DateTime RoundtimeEnd = DateTime.MinValue, CasttimeEnd = DateTime.MinValue;

        public readonly HashSet<string> Exits = new HashSet<string>();
        public string Stance = "standing";
        public readonly HashSet<string> Status = new HashSet<string>();

        public string RoomName = "", RoomId = "";
        public readonly List<string> Players = new List<string>();
        public readonly List<string> Creatures = new List<string>();

        public readonly Dictionary<string, Injury> Injuries = new Dictionary<string, Injury>();
        public readonly List<ActiveSpell> Spells = new List<ActiveSpell>();
        List<ActiveSpell> pendingSpells;

        // lag
        public DateTime LagPending = DateTime.MinValue;
        public readonly List<int> LagSamples = new List<int>();
        public int LastLag = -1;

        // <roundTime value='game time'/> and <castTime value='game time'/> arrive before
        // the prompt; the prompt's time='...' says what game time it is now
        long rtStamp, ctStamp;

        public bool Dirty = true;
        public bool NameChanged, InfoChanged;

        static readonly string[] Dirs = { "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest", "up", "down", "out" };
        static readonly string[] StatusVars = { "bleeding", "stunned", "webbed", "dead", "hidden", "invisible", "joined", "poisoned", "diseased" };

        // ---------------------------------------------------------- variables
        public void Refresh(Func<string, string> get)
        {
            lock (Lock)
            {
                string n = get("charactername");
                if (n.Length > 0 && n != Name) { Name = n; NameChanged = true; Dirty = true; }

                SetInt(ref Health, get("health"));
                SetInt(ref Mana, get("mana"));
                SetInt(ref Concentration, get("concentration"));
                SetInt(ref Stamina, get("stamina"));
                SetInt(ref Spirit, get("spirit"));

                Set(ref RightHand, Blank(get("righthand"), "Empty"));
                Set(ref LeftHand, Blank(get("lefthand"), "Empty"));
                Set(ref Spell, Blank(get("preparedspell"), "None"));

                foreach (string d in Dirs)
                {
                    bool open = get(d) == "1";
                    if (open != Exits.Contains(d))
                    {
                        if (open) Exits.Add(d); else Exits.Remove(d);
                        Dirty = true;
                    }
                }

                string stance = "standing";
                if (get("prone") == "1") stance = "prone";
                else if (get("kneeling") == "1") stance = "kneeling";
                else if (get("sitting") == "1") stance = "sitting";
                Set(ref Stance, stance);

                foreach (string s in StatusVars)
                {
                    bool on = get(s) == "1";
                    if (on != Status.Contains(s))
                    {
                        if (on) Status.Add(s); else Status.Remove(s);
                        Dirty = true;
                    }
                }

                Set(ref RoomName, get("roomname"));
                string id = get("roomid");
                Set(ref RoomId, id == "0" || id == "-1" ? "" : id);
                SetPlayers(get("roomplayers"));

            }
        }

        static string Blank(string v, string fallback) { return string.IsNullOrEmpty(v) ? fallback : v; }

        void Set(ref string field, string value)
        {
            value = value ?? "";
            if (field != value) { field = value; Dirty = true; }
        }

        void SetInt(ref int field, string value)
        {
            int v;
            if (int.TryParse(value, out v) && v != field) { field = v; Dirty = true; }
        }

        string lastPlayers;
        void SetPlayers(string text)
        {
            if (text == lastPlayers) return;
            lastPlayers = text;
            Players.Clear();
            Players.AddRange(ParsePlayers(text));
            Dirty = true;
        }

        // "Also here: Lord Lasciel, Kiri who is sitting and Wren." -> Lasciel, Kiri, Wren
        public static List<string> ParsePlayers(string text)
        {
            List<string> names = new List<string>();
            if (string.IsNullOrEmpty(text)) return names;
            text = Regex.Replace(text, @"^\s*Also here:\s*", "").TrimEnd('.', ' ');
            foreach (string part in Regex.Split(text, @",\s*|\s+and\s+"))
            {
                string p = part;
                int who = p.IndexOf(" who ", StringComparison.Ordinal);
                if (who > 0) p = p.Substring(0, who);
                p = Regex.Replace(p, @"\s*\(.*?\)\s*", " ").Trim();
                MatchCollection caps = Regex.Matches(p, @"\b[A-Z][a-z'\-]+\b");
                if (caps.Count == 0) continue;
                string name = caps[caps.Count - 1].Value;
                if (!names.Contains(name)) names.Add(name);
            }
            return names;
        }

        // ---------------------------------------------------------- XML
        static readonly Regex InjuryImage = new Regex("<image\\s+id=['\"](\\w+)['\"]\\s+name=['\"](\\w+)['\"]", RegexOptions.Compiled);
        static readonly Regex BoldText = new Regex("<pushBold\\s*/>(.*?)<popBold\\s*/>", RegexOptions.Compiled);

        public void OnXml(string xml)
        {
            if (string.IsNullOrEmpty(xml)) return;
            lock (Lock)
            {
                if (xml.IndexOf("injuries", StringComparison.Ordinal) >= 0 && xml.IndexOf("dialogData", StringComparison.Ordinal) >= 0)
                {
                    if (Regex.IsMatch(xml, "clear=['\"]t['\"]")) Injuries.Clear();
                    foreach (Match m in InjuryImage.Matches(xml))
                    {
                        string part = m.Groups[1].Value, name = m.Groups[2].Value;
                        Match k = Regex.Match(name, @"^(Injury|Scar|Nsys)(\d)$", RegexOptions.IgnoreCase);
                        if (k.Success)
                        {
                            Injury inj = new Injury();
                            inj.Kind = char.ToUpper(k.Groups[1].Value[0]) + k.Groups[1].Value.Substring(1).ToLower();
                            inj.Level = int.Parse(k.Groups[2].Value);
                            Injuries[part] = inj;
                        }
                        else
                        {
                            Injuries.Remove(part);
                        }
                    }
                    Dirty = true;
                }

                if (xml.IndexOf("room objs", StringComparison.Ordinal) >= 0)
                {
                    Creatures.Clear();
                    foreach (Match m in BoldText.Matches(xml))
                    {
                        string c = Regex.Replace(m.Groups[1].Value, "<[^>]+>", "").Trim();
                        if (c.Length > 0) Creatures.Add(c);
                    }
                    Dirty = true;
                }
                else if (xml.IndexOf("room desc", StringComparison.Ordinal) >= 0 && xml.IndexOf("component", StringComparison.Ordinal) >= 0)
                {
                    Creatures.Clear();
                    Dirty = true;
                }

                if (Regex.IsMatch(xml, "<clearStream\\s+id=['\"]percWindow['\"]", RegexOptions.IgnoreCase))
                {
                    pendingSpells = new List<ActiveSpell>();
                    Spells.Clear();
                    Dirty = true;
                }

                Match rtm = Regex.Match(xml, "<roundTime\\s+value=['\"](\\d+)['\"]");
                if (rtm.Success) rtStamp = long.Parse(rtm.Groups[1].Value);
                Match ctm = Regex.Match(xml, "<castTime\\s+value=['\"](\\d+)['\"]");
                if (ctm.Success) ctStamp = long.Parse(ctm.Groups[1].Value);
                Match pm = Regex.Match(xml, "<prompt\\s+time=['\"](\\d+)['\"]");
                if (pm.Success)
                {
                    long now = long.Parse(pm.Groups[1].Value);
                    if (rtStamp > 0) { long left = rtStamp - now; if (left > 0 && left < 600) RoundtimeEnd = DateTime.Now.AddSeconds(left); rtStamp = 0; Dirty = true; }
                    if (ctStamp > 0) { long left = ctStamp - now; if (left > 0 && left < 600) CasttimeEnd = DateTime.Now.AddSeconds(left); ctStamp = 0; Dirty = true; }
                }
                if (Regex.IsMatch(xml, "<spell[ >]") && xml.IndexOf(">None<", StringComparison.Ordinal) >= 0) CasttimeEnd = DateTime.MinValue;

                if (xml.IndexOf("<prompt", StringComparison.Ordinal) >= 0 && LagPending != DateTime.MinValue)
                {
                    int ms = (int)(DateTime.Now - LagPending).TotalMilliseconds;
                    LagPending = DateTime.MinValue;
                    if (ms >= 0 && ms < 60000)
                    {
                        LastLag = ms;
                        LagSamples.Add(ms);
                        while (LagSamples.Count > 10) LagSamples.RemoveAt(0);
                    }
                    Dirty = true;
                }
            }
        }

        // ---------------------------------------------------------- text
        static readonly Regex SpellLine = new Regex(@"^\s*(.+?)\s+\((.+)\)\s*$", RegexOptions.Compiled);
        static readonly Regex InfoRace = new Regex(@"Race:\s*([A-Za-z'\- ]+?)\s+Guild:\s*([A-Za-z ]+?)\s*$", RegexOptions.Compiled);
        static readonly Regex InfoCircle = new Regex(@"Circle:\s*(\d+)", RegexOptions.Compiled);

        public void OnText(string text, string window)
        {
            if (text == null) return;
            lock (Lock)
            {
                if (string.Equals(window, "percwindow", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string raw in text.Split('\n'))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0) continue;
                        ActiveSpell s = new ActiveSpell();
                        Match m = SpellLine.Match(line);
                        if (m.Success) { s.Name = m.Groups[1].Value.Trim(); s.Time = m.Groups[2].Value.Trim(); }
                        else { s.Name = line; s.Time = ""; }
                        Match mins = Regex.Match(s.Time, @"(\d+)\s*roisaen");
                        s.Minutes = mins.Success ? int.Parse(mins.Groups[1].Value) : -1;
                        // a repeat name means a fresh list started without a clearStream
                        bool dup = false;
                        foreach (ActiveSpell old in Spells) if (old.Name == s.Name) { old.Time = s.Time; old.Minutes = s.Minutes; dup = true; }
                        if (!dup) Spells.Add(s);
                    }
                    Dirty = true;
                    return;
                }

                Match r = InfoRace.Match(text);
                if (r.Success)
                {
                    Race = r.Groups[1].Value.Trim();
                    Guild = r.Groups[2].Value.Trim();
                    InfoChanged = true;
                    Dirty = true;
                }
                Match c = InfoCircle.Match(text);
                if (c.Success && text.IndexOf("Circle:", StringComparison.Ordinal) >= 0 && text.IndexOf("Age:", StringComparison.Ordinal) >= 0)
                {
                    Circle = c.Groups[1].Value;
                    InfoChanged = true;
                    Dirty = true;
                }
            }
        }

        public void OnInput(string text)
        {
            if (text == null || text.Trim().Length == 0) return;
            char first = text.TrimStart()[0];
            if (first == '#' || first == '/' || first == '.' || first == ';') return;
            lock (Lock)
            {
                if (LagPending == DateTime.MinValue) LagPending = DateTime.Now;
                Dirty = true;
            }
        }

        public double LagAverage()
        {
            lock (Lock)
            {
                if (LagSamples.Count == 0) return -1;
                double sum = 0;
                foreach (int s in LagSamples) sum += s;
                return sum / LagSamples.Count;
            }
        }
    }
}
