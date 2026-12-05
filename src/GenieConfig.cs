using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace DuskdreamGUI
{
    // Changes DuskdreamGUI makes to Genie itself. Everything it adds to
    // highlights.cfg carries the class "duskdream", so it can be found and
    // taken out again without touching anything else.
    internal class GenieConfig
    {
        public const string ClassName = "duskdream";

        readonly Plugin plugin;
        readonly string configDir;

        public GenieConfig(Plugin plugin, string pluginPath)
        {
            this.plugin = plugin;
            string root = Path.GetDirectoryName(pluginPath.TrimEnd('\\', '/'));
            configDir = Path.Combine(root, "Config");
        }

        string HighlightFile { get { return Path.Combine(configDir, "highlights.cfg"); } }

        static bool IsOurs(string line)
        {
            return line.TrimEnd().EndsWith("{" + ClassName + "}", StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------ highlights
        // Genie saves its highlights first, so nothing the person changed in
        // this session is lost; then our lines are swapped in and reloaded.
        public void WriteHighlights(List<string> ours, Action done)
        {
            plugin.Send("#highlight save");
            plugin.Later(700, delegate
            {
                try
                {
                    string file = HighlightFile;
                    List<string> keep = new List<string>();
                    if (File.Exists(file))
                    {
                        string backup = file + ".dd-backup";
                        if (!File.Exists(backup)) File.Copy(file, backup);
                        foreach (string line in File.ReadAllLines(file, Encoding.Default))
                            if (!IsOurs(line)) keep.Add(line);
                    }
                    keep.AddRange(ours);
                    File.WriteAllLines(file, keep.ToArray(), Encoding.Default);
                    plugin.Send("#class " + ClassName + " true");
                    plugin.Send("#highlight clear");
                    plugin.Send("#highlight load");
                }
                catch (Exception ex)
                {
                    plugin.Echo("Couldn't update highlights.cfg: " + ex.Message);
                }
                if (done != null) done();
            });
        }

        public void RemoveHighlights(Action done)
        {
            WriteHighlights(new List<string>(), done);
        }

        public static string RegexLine(string color, string pattern)
        {
            return "#highlight {regexp} {" + color + "} {" + pattern + "} {" + ClassName + "}";
        }

        // ------------------------------------------------------------ presets
        // Genie's own colors (speech, whispers, room name, bars, menus...).
        // The first time a theme is applied the old presets are kept in
        // presets.cfg.dd-backup, and "/dd uninstall" puts them back.
        public void ApplyPresets(ThemeDef t)
        {
            string file = Path.Combine(configDir, "presets.cfg");
            try
            {
                string backup = file + ".dd-backup";
                if (File.Exists(file) && !File.Exists(backup)) File.Copy(file, backup);
            }
            catch { }

            Color bg = t.Background;
            Func<string, string> fit = delegate(string hex) { return Colors.FitHex(hex, bg); };
            string B = Colors.ToHex(t.Background), P = Colors.ToHex(t.Panel), F = Colors.ToHex(t.Foreground);
            string A = Colors.ToHex(t.Accent), BT = Colors.ToHex(t.Button), BA = Colors.ToHex(t.ButtonActive);

            Preset("roomname", Colors.ToHex(Colors.Fit(t.RoomTitle, bg)));
            Preset("roomdesc", F);
            Preset("speech", fit("#5FB7E6"));
            Preset("whispers", fit("#B98AE6"));
            Preset("thoughts", fit("#56C2E6"));
            Preset("familiar", fit("#8FCB8F"));
            Preset("creatures", fit("#E06C5A"));
            Preset("scriptecho", fit(Colors.ToHex(t.Accent)));
            Preset("inputuser", fit("#E6E682"));
            Preset("inputother", fit("#A5E63B"));
            Preset("health", "#B0413E");
            Preset("mana", "#3E6DB0");
            Preset("concentration", "#3E9AB0");
            Preset("stamina", "#4E9A4B");
            Preset("spirit", "#8A5BB0");
            Preset("roundtime", A);
            Preset("castbar", fit("#B289DE"));
            Preset("ui.window", F + ", " + B);
            Preset("ui.status", F + ", " + P);
            Preset("ui.textbox", F + ", " + B);
            Preset("ui.button", F + ", " + BT);
            Preset("ui.menu", F + ", " + P);
            Preset("ui.menu.checked", BA);
            Preset("ui.menu.highlight", BA);
            plugin.Send("#preset save");
        }

        void Preset(string name, string color)
        {
            plugin.Send("#preset {" + name + "} {" + color + "}");
        }

        public bool RestorePresets()
        {
            string file = Path.Combine(configDir, "presets.cfg");
            string backup = file + ".dd-backup";
            try
            {
                if (!File.Exists(backup)) return false;
                File.Copy(backup, file, true);
                File.Delete(backup);
                plugin.Send("#preset load");
                return true;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------ windows
        // Recolors Genie's open text windows (Game, Thoughts, Room...).
        // Genie keeps these colors in the layout when it saves it.
        public void ColorWindows(Form parent, ThemeDef t)
        {
            if (parent == null) return;
            try
            {
                foreach (Control c in parent.Controls)
                    if (c is MdiClient) c.BackColor = Colors.Mix(t.Background, Color.Black, 0.25);
                foreach (Form child in parent.MdiChildren)
                {
                    if (child.GetType().Name != "FormSkin") continue;
                    child.BackColor = t.Background;
                    Paint(child, t);
                }
                // the main game window lives on the parent form itself
                Paint(parent, t);

                // the strip under the game window: input box and the space beside it
                foreach (Control c in parent.Controls.Find("_PanelInput", true)) c.BackColor = t.Panel;
                foreach (Control c in parent.Controls.Find("_TextBoxInput", true))
                {
                    c.BackColor = Colors.Mix(t.Background, t.Panel, 0.5);
                    c.ForeColor = t.Foreground;
                }
                // status bar ("Ready") at the very bottom
                foreach (Control c in parent.Controls.Find("_StatusStripMain", true))
                {
                    StatusStrip strip = c as StatusStrip;
                    if (strip == null) continue;
                    strip.RenderMode = ToolStripRenderMode.System;
                    strip.BackColor = t.Panel;
                    strip.ForeColor = t.Muted;
                    foreach (ToolStripItem item in strip.Items) { item.BackColor = t.Panel; item.ForeColor = t.Muted; }
                }
            }
            catch { }
        }

        static void Paint(Control root, ThemeDef t)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Sidebar || c is MdiClient) continue;
                string type = c.GetType().Name;
                if (type == "ComponentRichTextBox" || c is RichTextBox)
                {
                    c.BackColor = t.Background;
                    c.ForeColor = t.Foreground;
                    // text already in the window keeps the old background color; repaint it
                    RichTextBox rtb = c as RichTextBox;
                    if (rtb != null && rtb.TextLength > 0)
                    {
                        try
                        {
                            int start = rtb.SelectionStart, len = rtb.SelectionLength;
                            rtb.SelectAll();
                            rtb.SelectionBackColor = t.Background;
                            rtb.Select(start, len);
                        }
                        catch { }
                    }
                    c.Invalidate();
                }
                else if (c is TextBox && root is Form)
                {
                    c.BackColor = t.Background;
                    c.ForeColor = t.Foreground;
                }
                if (c.HasChildren && !(c is Form)) Paint(c, t);
            }
        }
    }
}
