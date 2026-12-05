using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using GeniePlugin.Interfaces;

namespace DuskdreamGUI
{
    public class Plugin : IPlugin
    {
        public const string PluginVersion = "1.0.0";

        IHost host;
        bool enabled = true;
        internal GameState State = new GameState();
        internal Settings Settings;
        internal Players Players;
        internal GenieConfig Config;
        internal ThemeDef Theme;
        Sidebar sidebar;          // floating window (/dd float)
        SidebarDock dock;         // docked on the left (default)
        Control[] genieBars;
        bool clientHooked;
        System.Threading.Timer ticker;
        bool announced;

        // ------------------------------------------------------------ IPlugin
        public string Name { get { return "DuskdreamGUI"; } }
        public string Version { get { return PluginVersion; } }
        public string Description { get { return "A Wrayth-style DragonRealms sidebar with themes and highlights. Type /dd help."; } }
        public string Author { get { return "Fahrein"; } }
        public bool Enabled { get { return enabled; } set { enabled = value; } }

        public void Initialize(IHost host)
        {
            this.host = host;
            string pluginPath = host.get_Variable("PluginPath");
            Settings = new Settings(pluginPath);
            Players = new Players(this, Settings);
            Config = new GenieConfig(this, pluginPath);
            Theme = ThemeDef.Find(Settings.Get("theme", "shadowsteel")) ?? Data.Themes[1];
            ticker = new System.Threading.Timer(Tick, null, 1000, 250);
        }

        public void Show()
        {
            ShowSidebar();
        }

        public void VariableChanged(string variable)
        {
            if (!enabled) return;
            if (variable == "$charactername" && !announced)
            {
                announced = true;
                OnUi(delegate
                {
                    if (Settings.GetBool("autoshow", true)) ShowSidebar();
                    if (!Settings.GetBool("installed", false))
                        Echo("Type  /dd install  to add DuskdreamGUI's highlights and theme colors to Genie, or  /dd help  for everything.");
                });
            }
        }

        public string ParseText(string text, string window)
        {
            if (!enabled || text == null) return text;
            try
            {
                State.OnText(text, window);
                if (text.StartsWith("You see ", StringComparison.Ordinal) && Players.LearnLook(text))
                {
                    Players.Save();
                    if (Settings.GetBool("installed", false)) Later(1500, WriteHighlights);
                }
            }
            catch { }
            return text;
        }

        public string ParseInput(string text)
        {
            if (text == null) return text;
            string t = text.Trim();
            if (t.Equals("/dd", StringComparison.OrdinalIgnoreCase) || t.StartsWith("/dd ", StringComparison.OrdinalIgnoreCase))
            {
                try { Command(t.Length > 3 ? t.Substring(4).Trim() : ""); }
                catch (Exception ex) { Echo("Error: " + ex.Message); }
                return "";
            }
            if (enabled) State.OnInput(text);
            return text;
        }

        public void ParseXML(string xml)
        {
            if (!enabled) return;
            try { State.OnXml(xml); } catch { }
        }

        public void ParentClosing()
        {
            if (sidebar != null && !sidebar.IsDisposed) RememberSidebar(sidebar);
            if (dock != null && !dock.IsDisposed) Settings.Set("dock.width", dock.Width);
            Settings.Save();
            Players.Save();
        }

        // ------------------------------------------------------------ helpers
        void Tick(object _)
        {
            try
            {
                SidebarView view = ActiveView();
                if (view == null && !announced)
                {
                    // already logged in when the plugin loaded: no $charactername change comes
                    OnUi(delegate { if (!announced && (host.get_Variable("charactername") ?? "") != "") VariableChanged("$charactername"); });
                    return;
                }
                if (view == null || !view.IsHandleCreated) return;
                // Genie's variables are read on its own (window) thread
                view.BeginInvoke((MethodInvoker)delegate
                {
                    try
                    {
                        State.Refresh(delegate(string v) { return host.get_Variable(v) ?? ""; });
                        Identity();
                        KeepBarsHidden();
                        bool live;
                        lock (State.Lock)
                        {
                            live = State.Dirty || State.LagPending != DateTime.MinValue ||
                                   State.RoundtimeEnd > DateTime.Now.AddSeconds(-1) || State.CasttimeEnd > DateTime.Now.AddSeconds(-1);
                            State.Dirty = false;
                        }
                        if (live && !view.IsDisposed) view.Invalidate();
                    }
                    catch { }
                });
            }
            catch { }
        }

        internal void OnUi(MethodInvoker a)
        {
            Form f = host.ParentForm;
            if (f != null && f.IsHandleCreated && f.InvokeRequired) f.BeginInvoke(a);
            else a();
        }

        internal void Later(int ms, MethodInvoker a)
        {
            OnUi(delegate
            {
                Timer t = new Timer();
                t.Interval = ms;
                t.Tick += delegate { t.Stop(); t.Dispose(); a(); };
                t.Start();
            });
        }

        internal void Send(string command)
        {
            OnUi(delegate { host.SendText(command); });
        }

        internal void Echo(string text)
        {
            OnUi(delegate { host.EchoText("[DuskdreamGUI] " + text); });
        }

        void Line(string text)
        {
            OnUi(delegate { host.EchoText(text); });
        }

        SidebarView ActiveView()
        {
            if (dock != null && !dock.IsDisposed) return dock.View;
            if (sidebar != null && !sidebar.IsDisposed) return sidebar.View;
            return null;
        }

        // race, guild and circle are kept per character (INFO fills them in)
        void Identity()
        {
            lock (State.Lock)
            {
                string key = "char." + State.Name.ToLower() + ".";
                if (State.NameChanged)
                {
                    State.NameChanged = false;
                    State.Race = Settings.Get(key + "race", "");
                    State.Guild = Settings.Get(key + "guild", "");
                    State.Circle = Settings.Get(key + "circle", "");
                    State.Dirty = true;
                }
                if (State.InfoChanged && State.Name != "")
                {
                    State.InfoChanged = false;
                    Settings.Set(key + "race", State.Race);
                    Settings.Set(key + "guild", State.Guild);
                    Settings.Set(key + "circle", State.Circle);
                    Settings.Save();
                }
            }
        }

        void ShowSidebar()
        {
            OnUi(delegate
            {
                Form parent = host.ParentForm;
                if (Settings.Get("mode", "dock") == "dock" && parent != null && Layout.Client(parent) != null)
                {
                    if (sidebar != null && !sidebar.IsDisposed) { RememberSidebar(sidebar); sidebar.Close(); }
                    if (dock == null || dock.IsDisposed)
                    {
                        dock = new SidebarDock(this);
                        dock.Width = Settings.GetInt("dock.width", 290);
                        dock.ApplyTheme(Theme);
                        parent.Controls.Add(dock);
                        // WinForms docks from the back of the z-order to the front, and the
                        // MDI area (Fill) has to go last: put the sidebar just behind it.
                        MdiClient client = Layout.Client(parent);
                        parent.Controls.SetChildIndex(dock, parent.Controls.GetChildIndex(client) + 1);
                        parent.PerformLayout();
                        if (client.Left < dock.Right)
                        {
                            parent.Controls.SetChildIndex(client, 0);
                            parent.PerformLayout();
                        }
                    }
                    dock.Visible = true;
                    // Genie loads the profile's layout around login and moves its windows
                    // back; arrange again a few times while that settles
                    if (Settings.GetBool("layout", true))
                    {
                        Later(300, ApplyLayout);
                        Later(2500, ApplyLayout);
                        Later(6000, ApplyLayout);
                    }
                }
                else
                {
                    if (dock != null && !dock.IsDisposed) { MenuTheme.Restore(parent); parent.Controls.Remove(dock); dock.Dispose(); dock = null; }
                    if (sidebar == null || sidebar.IsDisposed)
                    {
                        sidebar = new Sidebar(this);
                        if (parent != null && parent.IsMdiContainer) sidebar.MdiParent = parent;
                        sidebar.Width = Settings.GetInt("sidebar.width", 290);
                        sidebar.Height = Settings.GetInt("sidebar.height", 900);
                        sidebar.Left = Settings.GetInt("sidebar.left", 0);
                        sidebar.Top = Settings.GetInt("sidebar.top", 0);
                        sidebar.ApplyTheme(Theme);
                    }
                    sidebar.Show();
                    sidebar.BringToFront();
                }
                State.Dirty = true;
            });
        }

        void HideSidebar()
        {
            OnUi(delegate
            {
                if (sidebar != null && !sidebar.IsDisposed) sidebar.Close();
                if (dock != null && !dock.IsDisposed)
                {
                    Settings.Set("dock.width", dock.Width);
                    host.ParentForm.Controls.Remove(dock);
                    dock.Dispose();
                    dock = null;
                }
                Form parent = host.ParentForm;
                if (parent != null) { MenuTheme.Restore(parent); Layout.SetGenieBars(parent, true); }
                genieBars = null;
            });
        }

        // Genie's health bars and hands strip go away while the layout is on.
        void ApplyLayout()
        {
            Form parent = host.ParentForm;
            if (parent == null) return;
            Layout.SetGenieBars(parent, false);
            parent.PerformLayout();
            Layout.Arrange(parent);
            if (Settings.GetBool("themeGenie", true))
            {
                Config.ColorWindows(parent, Theme);
                Skin.Apply(parent, Theme);
            }
            PlaceMenu();
            MdiClient client = Layout.Client(parent);
            if (client != null && !clientHooked)
            {
                clientHooked = true;
                client.Resize += delegate
                {
                    if (dock != null && !dock.IsDisposed && Settings.GetBool("layout", true)) Later(250, delegate { Layout.Arrange(parent); });
                };
            }
        }

        // Genie's menu bar: at the top of the sidebar (default) or back at the top of Genie
        void PlaceMenu()
        {
            Form parent = host.ParentForm;
            if (parent == null) return;
            MenuTheme.SetCurrent(Theme);
            if (dock != null && !dock.IsDisposed && Settings.Get("menu", "sidebar") == "sidebar")
                MenuTheme.MoveInto(parent, dock, Theme);
            else
            {
                MenuTheme.Restore(parent);
                MenuStrip m = MenuTheme.Find(parent);
                if (m != null && Settings.GetBool("themeGenie", true)) MenuTheme.Style(m, Theme);
            }
        }

        bool genieWasChanging;

        void KeepBarsHidden()
        {
            if (dock == null || dock.IsDisposed || !Settings.GetBool("layout", true)) return;
            Form parent = host.ParentForm;
            if (parent == null) return;
            // Genie just loaded a layout (login, Layout menu): arrange again
            bool changing = !Layout.arranging && Layout.IsChangingLayout(parent);
            if (genieWasChanging && !changing) Later(300, ApplyLayout);
            genieWasChanging = changing;
            if (genieBars == null)
            {
                List<Control> list = new List<Control>();
                foreach (string name in new string[] { "_PanelBars", "_PanelStatus" }) list.AddRange(parent.Controls.Find(name, true));
                genieBars = list.ToArray();
            }
            foreach (Control c in genieBars) if (c.Visible) c.Visible = false;
        }

        internal void RememberSidebar(Form f)
        {
            if (f.WindowState != FormWindowState.Normal) return;
            Settings.Set("sidebar.left", f.Left);
            Settings.Set("sidebar.top", f.Top);
            Settings.Set("sidebar.width", f.Width);
            Settings.Set("sidebar.height", f.Height);
            Settings.Save();
        }

        internal void OpenPortraitFolder()
        {
            try { Process.Start("explorer.exe", "\"" + Path.Combine(Settings.Folder, "portraits") + "\""); } catch { }
        }

        internal void EchoLag()
        {
            List<int> l;
            lock (State.Lock) l = new List<int>(State.LagSamples);
            if (l.Count == 0) { Echo("No reply times yet."); return; }
            List<string> parts = new List<string>();
            foreach (int v in l) parts.Add(v + "ms");
            Echo("Last " + l.Count + " reply times: " + string.Join(", ", parts.ToArray()) + "   average " + (int)State.LagAverage() + "ms");
        }

        // ------------------------------------------------------------ themes and highlights
        internal void SetTheme(string id, bool announce)
        {
            ThemeDef t = ThemeDef.Find(id);
            if (t == null) { Echo("No theme called " + id + ". Type  /dd theme  for the list."); return; }
            Theme = t;
            Settings.Set("theme", t.Id);
            Settings.Save();
            OnUi(delegate
            {
                if (sidebar != null && !sidebar.IsDisposed) sidebar.ApplyTheme(t);
                if (dock != null && !dock.IsDisposed)
                {
                    dock.ApplyTheme(t);
                    if (Settings.GetBool("themeGenie", true) && Settings.GetBool("layout", true))
                    {
                        Config.ColorWindows(host.ParentForm, t);
                        Skin.Apply(host.ParentForm, t);
                    }
                }
                if (help != null && !help.IsDisposed) help.ApplyTheme(t);
                Later(800, PlaceMenu);
                if (Settings.GetBool("installed", false))
                {
                    if (Settings.GetBool("themeGenie", true))
                    {
                        Config.ApplyPresets(t);
                        Config.ColorWindows(host.ParentForm, t);
                    }
                    WriteHighlights();
                }
            });
            if (announce) Echo("Theme: " + t.Name + ".");
        }

        internal void WriteHighlights()
        {
            List<string> lines = new List<string>();
            if (Settings.GetBool("materials", true))
                foreach (string[] m in Data.Materials)
                {
                    string color;
                    if (!Players.ColorOverride.TryGetValue(m[0], out color)) color = m[1];
                    lines.Add(GenieConfig.RegexLine(Colors.FitHex(color, Theme.Background), m[3]));
                }
            string me;
            lock (State.Lock) me = State.Name;
            lines.AddRange(Players.HighlightLines(Theme, me));
            Config.WriteHighlights(lines, null);
        }

        void Install()
        {
            Settings.Set("installed", true);
            Settings.Save();
            Echo("Adding highlights (class \"duskdream\") and theme colors. Your own highlights stay as they are, and a copy of highlights.cfg and presets.cfg is kept as .dd-backup.");
            SetTheme(Theme.Id, false);
            RefreshWiki();
        }

        void Uninstall()
        {
            Settings.Set("installed", false);
            Settings.Save();
            Config.RemoveHighlights(delegate
            {
                bool restored = Config.RestorePresets();
                Echo("Removed DuskdreamGUI's highlights" + (restored ? " and put your old Genie colors back." : ".") +
                     " Window colors stay until you change them (or load a saved layout). The sidebar is still here: close it, or untick the plugin under Plugins.");
            });
        }

        void RefreshWiki()
        {
            Echo("Reading player guilds from Elanthipedia...");
            Players.RefreshWiki(delegate(int count)
            {
                if (count < 0) { Echo("Couldn't reach Elanthipedia. Kept the old list."); return; }
                Players.Save();
                Settings.Save();
                Echo(count + " Prime players with a listed guild.");
                if (Settings.GetBool("installed", false)) Later(100, WriteHighlights);
                State.Dirty = true;
            });
        }

        // ------------------------------------------------------------ commands
        void Command(string args)
        {
            string[] w = args.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string verb = w.Length > 0 ? w[0].ToLower() : "show";
            switch (verb)
            {
                case "show": ShowSidebar(); break;
                case "hide":
                    HideSidebar();
                    break;
                case "dock":
                    Settings.Set("mode", "dock"); Settings.Save();
                    ShowSidebar();
                    break;
                case "float":
                    Settings.Set("mode", "float"); Settings.Save();
                    OnUi(delegate { Form p = host.ParentForm; if (p != null) Layout.SetGenieBars(p, true); });
                    ShowSidebar();
                    break;
                case "menu":
                    if (w.Length > 1) { Settings.Set("menu", w[1].ToLower() == "top" ? "top" : "sidebar"); Settings.Save(); }
                    OnUi(delegate { PlaceMenu(); });
                    Echo("Genie's menu bar is " + (Settings.Get("menu", "sidebar") == "sidebar" ? "at the top of the sidebar" : "back at the top of Genie") + ".  (/dd menu sidebar|top)");
                    break;
                case "width":
                    {
                        int px;
                        if (w.Length < 2 || !int.TryParse(w[1], out px) || px < 200 || px > 600) { Echo("Usage: /dd width <200-600>   (now " + Settings.GetInt("dock.width", 290) + ")"); break; }
                        Settings.Set("dock.width", px); Settings.Save();
                        OnUi(delegate { if (dock != null && !dock.IsDisposed) { dock.Width = px; Later(200, ApplyLayout); } });
                    }
                    break;
                case "layout":
                    if (w.Length > 1) { Settings.Set("layout", w[1].ToLower() != "off"); Settings.Save(); }
                    if (Settings.GetBool("layout", true))
                    {
                        OnUi(delegate { ApplyLayout(); });
                        Echo("Layout on: Genie's windows arranged around the sidebar, its bars hidden.  (/dd layout off)");
                    }
                    else
                    {
                        OnUi(delegate { Form p = host.ParentForm; if (p != null) Layout.SetGenieBars(p, true); });
                        Echo("Layout off: Genie's bars are back and your windows stay where you put them.  (/dd layout on)");
                    }
                    break;
                case "help": ShowHelp(w.Length > 1 ? w[1].ToLower() : null); break;
                case "install": Install(); break;
                case "uninstall": Uninstall(); break;
                case "refresh": RefreshWiki(); break;
                case "lag": EchoLag(); break;
                case "theme":
                case "themes":
                    if (w.Length < 2)
                    {
                        Echo("Themes (/dd theme <name>):");
                        foreach (ThemeDef t in Data.Themes)
                            Line("   " + t.Id.PadRight(14) + t.Name + "  -  " + t.Description + (t == Theme ? "   (current)" : ""));
                    }
                    else SetTheme(string.Join(" ", w, 1, w.Length - 1), true);
                    break;
                case "genie":
                    if (w.Length > 1) Settings.Set("themeGenie", w[1].ToLower() == "on");
                    Settings.Save();
                    Echo("Themes " + (Settings.GetBool("themeGenie", true) ? "also recolor" : "no longer recolor") + " Genie's own windows and colors.  (/dd genie on|off)");
                    break;
                case "autoshow":
                    if (w.Length > 1) Settings.Set("autoshow", w[1].ToLower() == "on");
                    Settings.Save();
                    Echo("The sidebar " + (Settings.GetBool("autoshow", true) ? "opens" : "doesn't open") + " by itself when you log in.  (/dd autoshow on|off)");
                    break;
                case "materials":
                    if (w.Length > 1) Settings.Set("materials", w[1].ToLower() == "on");
                    Settings.Save();
                    Echo("Material colors " + (Settings.GetBool("materials", true) ? "on" : "off") + ".  (/dd materials on|off)");
                    if (Settings.GetBool("installed", false)) WriteHighlights();
                    break;
                case "add":
                    if (w.Length < 3) { Echo("Usage: /dd add <name> <me|spouse|enemy|friend|acquaintance>"); break; }
                    {
                        string cat = Players.NormalizeCategory(w[2]);
                        if (cat == null) { Echo("Categories: Me, Spouse, Enemy, Friend, Acquaintance."); break; }
                        string name = Title(w[1]);
                        Players.Category[name] = cat;
                        Players.Save();
                        Echo(name + " is now " + cat + ".");
                        Changed();
                    }
                    break;
                case "remove":
                    if (w.Length < 2) { Echo("Usage: /dd remove <name>"); break; }
                    {
                        string name = Title(w[1]);
                        bool any = Players.Category.Remove(name) | Players.Manual.Remove(name) | Players.Look.Remove(name);
                        Players.Save();
                        Echo(any ? "Removed " + name + "." : name + " wasn't in your lists.");
                        Changed();
                    }
                    break;
                case "guild":
                    if (w.Length < 3) { Echo("Usage: /dd guild <name> <guild>"); break; }
                    {
                        string g = Players.NormalizeGuild(string.Join(" ", w, 2, w.Length - 2));
                        if (g == null) { Echo("Unknown guild."); break; }
                        string name = Title(w[1]);
                        Players.Manual[name] = g;
                        Players.Save();
                        Echo(name + ": " + g + ".");
                        Changed();
                    }
                    break;
                case "color":
                    if (w.Length < 3 || !Regex.IsMatch(w[w.Length - 1], "^#[0-9A-Fa-f]{6}$"))
                    {
                        Echo("Usage: /dd color <guild, category or material> <#hex>    e.g.  /dd color paladin #9FB4E6");
                        break;
                    }
                    {
                        string key = string.Join(" ", w, 1, w.Length - 2);
                        string k = Players.NormalizeGuild(key) ?? Players.NormalizeCategory(key);
                        if (k == null)
                            foreach (string[] m in Data.Materials) if (string.Equals(m[0], key, StringComparison.OrdinalIgnoreCase)) k = m[0];
                        if (k == null) { Echo("Unknown guild, category or material: " + key); break; }
                        Players.ColorOverride[k] = w[w.Length - 1].ToUpper();
                        Players.Save();
                        Echo(k + " is now " + w[w.Length - 1].ToUpper() + ".");
                        Changed();
                    }
                    break;
                case "list":
                    {
                        Echo("Your players:");
                        foreach (KeyValuePair<string, string> kv in Players.Category) Line("   " + kv.Key + "  " + kv.Value);
                        foreach (KeyValuePair<string, string> kv in Players.Manual) Line("   " + kv.Key + "  " + kv.Value + " (set by hand)");
                        Echo(Players.Wiki.Count + " guilds from Elanthipedia, " + Players.Look.Count + " learned from LOOK.");
                    }
                    break;
                default:
                    Echo("Unknown command. Type  /dd help.");
                    break;
            }
        }

        void Changed()
        {
            State.Dirty = true;
            if (Settings.GetBool("installed", false)) WriteHighlights();
        }

        static string Title(string s)
        {
            s = s.Trim();
            return s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1).ToLower();
        }

        // ------------------------------------------------------------ help
        HelpForm help;

        internal void ShowHelp(string section)
        {
            OnUi(delegate
            {
                if (help == null || help.IsDisposed)
                {
                    help = new HelpForm();
                    Form parent = host.ParentForm;
                    if (parent != null && parent.IsMdiContainer) help.MdiParent = parent;
                }
                help.ApplyTheme(Theme);
                help.ShowSection(section);
                help.Show();
                help.BringToFront();
            });
        }
    }
}
