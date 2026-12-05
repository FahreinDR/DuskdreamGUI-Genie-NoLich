using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DuskdreamGUI
{
    // Help text. Item kinds: "t" text, "c" command + description, "s" step.
    internal static class Help
    {
        public class Section
        {
            public string Key, Title;
            public List<string[]> Items = new List<string[]>();
            public Section(string key, string title) { Key = key; Title = title; }
            public Section T(string text) { Items.Add(new string[] { "t", text }); return this; }
            public Section C(string cmd, string desc) { Items.Add(new string[] { "c", cmd, desc }); return this; }
        }

        public static readonly List<Section> Sections = new List<Section>();

        static Help()
        {
            Sections.Add(new Section("start", "Getting started")
                .T("DuskdreamGUI " + Plugin.PluginVersion + " - a Wrayth-style DragonRealms interface for Genie 4, by Fahrein.")
                .T("No Lich needed: everything comes from the game through Genie.")
                .T("")
                .T("1. The sidebar opens by itself on the left when you log in and arranges Genie's windows around it (or type /dd).")
                .T("2. Type INFO once so it learns your race, guild and circle.")
                .T("3. Type /dd install to add the highlights (player guild colors and material colors) and let themes recolor Genie too.")
                .T("   Your own highlights are kept. A copy of highlights.cfg and presets.cfg is saved as .dd-backup first.")
                .T("4. Pick a theme with the Themes button at the bottom of the sidebar.")
                .T("")
                .T("/dd uninstall takes the highlights out again and puts your old Genie colors back."));

            Sections.Add(new Section("sidebar", "The sidebar")
                .T("Portrait, with name, race, guild and circle (type INFO to fill them in).")
                .T("Lag dot (top right): green / amber / red reply time, with the milliseconds under it. It counts up while a command waits for an answer. Hover for the average, click for the last ten.")
                .T("Vitals: health, mana, concentration, stamina, spirit.")
                .T("Hands: right, left and the prepared spell, with round time (gold) and cast time (purple).")
                .T("Compass: open exits light up; click one to walk that way. Next to it, a figure shows your stance.")
                .T("Status icons: bleeding, stunned, webbed, hidden, invisible, joined, poisoned, diseased, dead.")
                .T("Injuries: the body doll. W shows wounds, S shows scars; hover a part for details.")
                .T("Current location: room name and map id, players in their guild colors (click to LOOK), creatures.")
                .T("Active spells with their time left; under 3 minutes turns amber.")
                .T("Buttons: Themes, Inventory, Help.")
                .T("")
                .T("")
                .T("The sidebar sits on the left edge of Genie and takes over the layout: the game window in the middle, Thoughts, Talk, Whispers, Arrivals, Deaths, Experience, Log and Atmospherics down the right. Genie's own health bars and hands strip are hidden, and its Room and Active Spells windows are closed (the sidebar shows both).")
                .C("/dd layout", "arrange the windows again")
                .C("/dd layout off", "bring Genie's bars back and leave your windows alone")
                .C("/dd width <pixels>", "sidebar width, e.g.  /dd width 320")
                .C("/dd menu top|sidebar", "Genie's menu bar (File, Edit...) at the top of Genie, or at the top of the sidebar (default)")
                .C("/dd float", "the sidebar as a separate movable window instead")
                .C("/dd dock", "back on the left edge")
                .C("/dd hide", "close the sidebar (/dd brings it back)")
                .C("/dd autoshow on|off", "open the sidebar by itself at login (on by default)"));

            Sections.Add(new Section("themes", "Themes")
                .T("The Themes button (bottom of the sidebar) picks a theme. The sidebar always follows it.")
                .T("After /dd install, a theme also recolors Genie: its text windows, menus, status bar, room names, speech, whispers and thoughts, and the highlight colors are adjusted to stay readable.")
                .C("/dd theme", "list the themes")
                .C("/dd theme <name>", "pick one, e.g.  /dd theme shadowsteel")
                .C("/dd genie on|off", "whether themes also recolor Genie itself"));

            Sections.Add(new Section("highlights", "Highlights")
                .T("Players are colored by guild: from Elanthipedia (Prime players), then from LOOK (\"a Human Barbarian\"), or set by hand.")
                .T("Spouse and Enemy override the guild color. Every metal, wood, fabric, leather, bone, gem and stone is colored by type.")
                .T("All of it lives in Genie's highlights under the class \"duskdream\", so  #class duskdream off  turns it all off for a while.")
                .C("/dd add <name> <category>", "Me, Spouse, Enemy, Friend or Acquaintance, e.g.  /dd add PLAYERNAME friend")
                .C("/dd remove <name>", "take a player out of your lists")
                .C("/dd guild <name> <guild>", "set a player's guild by hand")
                .C("/dd color <what> <#hex>", "recolor a guild, category or material, e.g.  /dd color paladin #9FB4E6")
                .C("/dd materials on|off", "material colors")
                .C("/dd list", "your players")
                .C("/dd refresh", "read the player guilds from Elanthipedia again"));

            Sections.Add(new Section("portrait", "Your portrait")
                .T("Click the empty portrait box to open the portraits folder:")
                .T("   Genie Client 4\\Plugins\\DuskdreamGUI\\portraits\\")
                .T("Put a picture there named after the character: YOURCHARNAME.png (or .jpg).")
                .T("Shape: portrait, about 112 x 140 pixels (4:5). Other shapes are stretched, so crop to 4:5 first.")
                .T("It shows within a few seconds."));

            Sections.Add(new Section("problems", "Fixing problems")
                .T("Sidebar empty or not moving: are you logged in? It reads Genie's own game data.")
                .T("Race, guild or circle unknown: type INFO.")
                .T("No player colors: /dd install, then /dd refresh. A player not on Elanthipedia gets a color after you LOOK at them.")
                .T("Colors hard to read: pick another theme, or /dd genie off to leave Genie's colors alone.")
                .T("Want everything back the way it was: /dd uninstall, then untick DuskdreamGUI in the Plugins menu.")
                .T("Settings live in Genie Client 4\\Plugins\\DuskdreamGUI\\."));

            Sections.Add(new Section("commands", "Commands")
                .C("/dd", "show the sidebar")
                .C("/dd layout [off] / width / float / dock / hide", "the sidebar and layout")
                .C("/dd help [section]", "this help")
                .C("/dd install / uninstall", "add or remove the highlights and Genie colors")
                .C("/dd theme [name]", "themes")
                .C("/dd add / remove / guild / color / list", "highlights")
                .C("/dd refresh", "Elanthipedia guilds")
                .C("/dd lag", "the last ten reply times")
                .C("/dd materials | genie | autoshow on|off", "switches"));

            Sections.Add(new Section("credits", "Credits")
                .T("If you need help, contact Fahrein.")
                .T("")
                .T("Genie 4 (GenieClient on GitHub): the client and its plugin interface.")
                .T("Elanthipedia: player guilds and material lists, read through its public API.")
                .T("Wrayth: the layout it is modeled on; the starting highlight colors are adapted from Wrayth settings.")
                .T("")
                .T("DragonRealms, Wrayth and Elanthipedia belong to Simutronics. DuskdreamGUI is a fan-made project, not affiliated with or endorsed by Simutronics. MIT license."));
        }
    }

    internal class HelpForm : Form
    {
        readonly ListBox list = new ListBox();
        readonly RichTextBox body = new RichTextBox();
        ThemeDef theme;

        public HelpForm()
        {
            Text = "DuskdreamGUI Help";
            Size = new Size(760, 520);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(320, 40);
            list.Dock = DockStyle.Left;
            list.Width = 150;
            list.BorderStyle = BorderStyle.None;
            list.IntegralHeight = false;
            foreach (Help.Section s in Help.Sections) list.Items.Add(s.Title);
            list.SelectedIndexChanged += delegate { if (list.SelectedIndex >= 0) Render(Help.Sections[list.SelectedIndex]); };
            body.Dock = DockStyle.Fill;
            body.ReadOnly = true;
            body.BorderStyle = BorderStyle.None;
            body.DetectUrls = false;
            Controls.Add(body);
            Controls.Add(list);
        }

        public void ApplyTheme(ThemeDef t)
        {
            theme = t;
            BackColor = t.Background;
            list.BackColor = t.Panel; list.ForeColor = t.Foreground;
            body.BackColor = t.Background; body.ForeColor = t.Foreground;
            if (list.SelectedIndex >= 0) Render(Help.Sections[list.SelectedIndex]);
        }

        public void ShowSection(string key)
        {
            int index = 0;
            for (int i = 0; i < Help.Sections.Count; i++)
                if (Help.Sections[i].Key == key) index = i;
            if (list.SelectedIndex == index) Render(Help.Sections[index]);
            else list.SelectedIndex = index;
        }

        void Add(string text, Color color, bool bold)
        {
            body.SelectionStart = body.TextLength;
            body.SelectionLength = 0;
            body.SelectionColor = color;
            body.SelectionFont = new Font("Segoe UI", bold ? 12f : 10f, bold ? FontStyle.Bold : FontStyle.Regular);
            body.AppendText(text);
        }

        void Render(Help.Section s)
        {
            if (theme == null) return;
            Color bg = theme.Background;
            Color gold = Colors.Fit(Colors.Hex("#D1A643"), bg), blue = Colors.Fit(Colors.Hex("#5FB7E6"), bg);
            Color green = Colors.Fit(Colors.Hex("#7DC86A"), bg);
            body.Clear();
            Add(s.Title.ToUpper() + "\n\n", gold, true);
            foreach (string[] it in s.Items)
            {
                if (it[0] == "c")
                {
                    Add("  " + it[1], blue, false);
                    Add("\n      " + it[2] + "\n", theme.Foreground, false);
                }
                else
                {
                    // commands (/dd ...) and YOURCHARNAME / PLAYERNAME stand out
                    string line = it[1];
                    foreach (string word in Split(line))
                    {
                        Color c = theme.Foreground;
                        if (word.StartsWith("/dd") || word.StartsWith("#class")) c = blue;
                        else if (word.Contains("YOURCHARNAME") || word.Contains("PLAYERNAME")) c = green;
                        Add(word, c, false);
                    }
                    Add("\n", theme.Foreground, false);
                }
            }
            body.SelectionStart = 0;
            body.ScrollToCaret();
        }

        // Splits a line into pieces, keeping "/dd xxx" commands together up to two spaces or punctuation.
        static IEnumerable<string> Split(string line)
        {
            int i = 0;
            while (i < line.Length)
            {
                int cmd = line.IndexOf("/dd", i, StringComparison.Ordinal);
                if (cmd < 0) { yield return line.Substring(i); yield break; }
                if (cmd > i) yield return line.Substring(i, cmd - i);
                int end = cmd;
                while (end < line.Length && line[end] != ',' && line[end] != ')' && !(line[end] == '.' && (end + 1 == line.Length || line[end + 1] == ' ')) &&
                       !(end + 1 < line.Length && line[end] == ' ' && line[end + 1] == ' ') &&
                       !(line.Substring(end).StartsWith(" to ") || line.Substring(end).StartsWith(" takes ") || line.Substring(end).StartsWith(" then") || line.Substring(end).StartsWith(" or ") || line.Substring(end).StartsWith(" turns")))
                    end++;
                yield return line.Substring(cmd, end - cmd);
                i = end;
            }
        }
    }
}
