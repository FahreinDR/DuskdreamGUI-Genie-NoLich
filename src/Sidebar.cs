using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace DuskdreamGUI
{
    // The sidebar window: a Genie child window holding one drawn panel.
    internal class Sidebar : Form
    {
        readonly Plugin plugin;
        public readonly SidebarView View;

        public Sidebar(Plugin plugin)
        {
            this.plugin = plugin;
            Text = "DuskdreamGUI";
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ShowInTaskbar = false;
            AutoScroll = true;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(200, 200);
            View = new SidebarView(plugin);
            View.Dock = DockStyle.Top;
            Controls.Add(View);
            Resize += delegate { View.Width = ClientSize.Width - (VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0); View.Invalidate(); };
        }

        public void ApplyTheme(ThemeDef t)
        {
            BackColor = t.Background;
            View.ApplyTheme(t);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            plugin.RememberSidebar(this);
            base.OnFormClosing(e);
        }
    }

    // The docked sidebar: a panel on the left edge of Genie's main window.
    internal class SidebarDock : Panel
    {
        public readonly SidebarView View;

        public SidebarDock(Plugin plugin)
        {
            Dock = DockStyle.Left;
            AutoScroll = true;
            Name = "DuskdreamGUISidebar";
            View = new SidebarView(plugin);
            View.Dock = DockStyle.Top;
            Controls.Add(View);
            Resize += delegate { View.Width = ClientSize.Width; View.Invalidate(); };
        }

        public void ApplyTheme(ThemeDef t)
        {
            BackColor = t.Background;
            View.ApplyTheme(t);
        }
    }

    internal class SidebarView : Control
    {
        readonly Plugin plugin;
        ThemeDef theme;
        Font fTitle, fText, fSmall, fTiny, fData, fLabel;
        readonly List<KeyValuePair<Rectangle, Action<MouseEventArgs>>> hits = new List<KeyValuePair<Rectangle, Action<MouseEventArgs>>>();
        readonly ToolTip tip = new ToolTip();
        readonly List<KeyValuePair<Rectangle, string>> tips = new List<KeyValuePair<Rectangle, string>>();
        string tipShown;
        bool showScars;
        Image portrait;
        string portraitFor;
        DateTime portraitChecked = DateTime.MinValue;

        public SidebarView(Plugin plugin)
        {
            this.plugin = plugin;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 900;
        }

        public void ApplyTheme(ThemeDef t)
        {
            theme = t;
            string ui = Installed(t.InterfaceFont) ? t.InterfaceFont : "Segoe UI";
            string data = Installed(t.DataFont) ? t.DataFont : "Consolas";
            DisposeFonts();
            fTitle = new Font(ui, 12f, FontStyle.Bold);
            fText = new Font(ui, 9f);
            fSmall = new Font(ui, 8f);
            fLabel = new Font("Segoe UI", 8f);
            fTiny = new Font("Segoe UI", 7f, FontStyle.Bold);
            fData = new Font(data, 8.5f);
            BackColor = t.Background;
            Invalidate();
        }

        void DisposeFonts()
        {
            foreach (Font f in new Font[] { fTitle, fText, fSmall, fTiny, fData, fLabel }) if (f != null) f.Dispose();
        }

        static readonly HashSet<string> fonts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static bool Installed(string family)
        {
            if (string.IsNullOrEmpty(family)) return false;
            if (fonts.Count == 0)
                using (InstalledFontCollection c = new InstalledFontCollection())
                    foreach (FontFamily f in c.Families) fonts.Add(f.Name);
            return fonts.Contains(family);
        }

        // ------------------------------------------------------------ mouse
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            for (int i = hits.Count - 1; i >= 0; i--)
                if (hits[i].Key.Contains(e.Location)) { hits[i].Value(e); return; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string text = null;
            foreach (KeyValuePair<Rectangle, string> t in tips) if (t.Key.Contains(e.Location)) text = t.Value;
            bool hand = false;
            foreach (KeyValuePair<Rectangle, Action<MouseEventArgs>> h in hits) if (h.Key.Contains(e.Location)) hand = true;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
            if (text != tipShown)
            {
                tipShown = text;
                if (text == null) tip.Hide(this); else tip.Show(text, this, e.X + 14, e.Y + 18, 6000);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            tipShown = null;
            tip.Hide(this);
        }

        void Hit(Rectangle r, Action<MouseEventArgs> a) { hits.Add(new KeyValuePair<Rectangle, Action<MouseEventArgs>>(r, a)); }
        void Tip(Rectangle r, string s) { tips.Add(new KeyValuePair<Rectangle, string>(r, s)); }

        // ------------------------------------------------------------ paint
        protected override void OnPaint(PaintEventArgs e)
        {
            if (theme == null) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            hits.Clear();
            tips.Clear();
            GameState s = plugin.State;
            int y = 6;
            lock (s.Lock)
            {
                y = Header(g, s, y);
                y = Vitals(g, s, y + 6);
                y = Hands(g, s, y + 6);
                y = CompassRow(g, s, y + 6);
                y = Injuries(g, s, y + 6);
                y = Room(g, s, y + 6);
                y = Spells(g, s, y + 6);
            }
            y = Buttons(g, y + 8);
            int want = y + 8;
            if (Height != want) { Height = want; }
        }

        int W { get { return Width; } }

        Rectangle Box(Graphics g, int y, int h, string title)
        {
            Rectangle r = new Rectangle(6, y, W - 12, h);
            using (GraphicsPath p = Round(r, 6))
            using (SolidBrush b = new SolidBrush(theme.Panel))
            using (Pen pen = new Pen(theme.Border))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            if (title != null)
                TextAt(g, title.ToUpper(), fTiny, theme.Muted, r.X + 8, r.Y + 4);
            return r;
        }

        static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (r.Width < d || r.Height < d) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void TextAt(Graphics g, string text, Font f, Color c, int x, int y)
        {
            TextRenderer.DrawText(g, text, f, new Point(x, y), c, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        void TextIn(Graphics g, string text, Font f, Color c, Rectangle r, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, f, r, c, flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        Color Fit(string hex) { return Colors.Fit(Colors.Hex(hex), theme.Panel); }

        // portrait, name, race / guild / circle, lag dot
        int Header(Graphics g, GameState s, int y)
        {
            Rectangle box = Box(g, y, 112, null);
            Rectangle pic = new Rectangle(box.X + 8, box.Y + 8, 77, 96);
            Image img = Portrait(s.Name);
            using (Pen pen = new Pen(theme.Border))
            {
                if (img != null) g.DrawImage(img, pic);
                else
                {
                    using (SolidBrush b = new SolidBrush(theme.Background)) g.FillRectangle(b, pic);
                    TextIn(g, "portrait", fSmall, theme.Muted, pic, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                g.DrawRectangle(pen, pic);
            }
            Hit(pic, delegate { plugin.OpenPortraitFolder(); });
            Tip(pic, img == null ? "Click to open the portraits folder.\nPut " + (s.Name == "" ? "YOURCHARNAME" : s.Name) + ".png there (4:5, about 112 x 140)." : s.Name);

            int x = pic.Right + 10;
            int tw = box.Right - x - 8;
            TextIn(g, s.Name == "" ? "Not connected" : s.Name, fTitle, theme.Accent, new Rectangle(x, box.Y + 10, tw - 22, 22), TextFormatFlags.Left);
            TextIn(g, s.Race == "" ? "Race unknown" : s.Race, fText, theme.Foreground, new Rectangle(x, box.Y + 36, tw, 18), TextFormatFlags.Left);
            string gc = Players.NormalizeGuild(s.Guild) != null ? plugin.Players.ColorOf(Players.NormalizeGuild(s.Guild)) : null;
            TextIn(g, s.Guild == "" ? "Guild unknown" : s.Guild, fText, gc != null ? Fit(gc) : theme.Foreground, new Rectangle(x, box.Y + 54, tw, 18), TextFormatFlags.Left);
            TextIn(g, s.Circle == "" ? "Type INFO to fill these in" : "Circle " + s.Circle, s.Circle == "" ? fSmall : fText, theme.Muted, new Rectangle(x, box.Y + 74, tw, 30), TextFormatFlags.Left | TextFormatFlags.WordBreak);

            // lag dot
            int lag = s.LastLag;
            bool waiting = s.LagPending != DateTime.MinValue;
            int shown = waiting ? (int)(DateTime.Now - s.LagPending).TotalMilliseconds : lag;
            Color dot = shown < 0 ? theme.Muted : shown < 350 ? Color.FromArgb(90, 200, 90) : shown < 900 ? Color.FromArgb(230, 170, 50) : Color.FromArgb(225, 70, 60);
            Rectangle d = new Rectangle(box.Right - 18, box.Y + 9, 10, 10);
            using (SolidBrush b = new SolidBrush(dot)) g.FillEllipse(b, d);
            string ms = shown < 0 ? "" : shown >= 10000 ? (shown / 1000) + "s" : shown.ToString();
            Size sz = TextRenderer.MeasureText(ms, fTiny);
            TextAt(g, ms, fTiny, theme.Muted, d.X + 5 - sz.Width / 2, d.Bottom + 2);
            Rectangle lagArea = new Rectangle(d.X - 14, d.Y - 4, 32, 30);
            double avg = s.LagSamples.Count == 0 ? -1 : 0;
            foreach (int v in s.LagSamples) avg += v / (double)s.LagSamples.Count;
            Tip(lagArea, "Reply time: how long the game took to answer your last command." +
                (avg >= 0 ? "\nAverage of the last " + s.LagSamples.Count + ": " + (int)avg + " ms" : "") + "\nClick for the last ten.");
            Hit(lagArea, delegate { plugin.EchoLag(); });
            return box.Bottom;
        }

        Image Portrait(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (portraitFor == name && (DateTime.Now - portraitChecked).TotalSeconds < 15) return portrait;
            portraitFor = name;
            portraitChecked = DateTime.Now;
            try
            {
                string path = Path.Combine(Path.Combine(plugin.Settings.Folder, "portraits"), name + ".png");
                if (!File.Exists(path)) path = Path.ChangeExtension(path, ".jpg");
                if (!File.Exists(path)) { if (portrait != null) portrait.Dispose(); portrait = null; return null; }
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image raw = Image.FromStream(fs))
                {
                    if (portrait != null) portrait.Dispose();
                    portrait = new Bitmap(raw);
                }
            }
            catch { portrait = null; }
            return portrait;
        }

        int Vitals(Graphics g, GameState s, int y)
        {
            Rectangle box = Box(g, y, 18 + 5 * 17, "Vitals");
            object[][] bars = {
                new object[] { "Health", s.Health, Color.FromArgb(196, 64, 60) },
                new object[] { "Mana", s.Mana, Color.FromArgb(70, 120, 210) },
                new object[] { "Concentration", s.Concentration, Color.FromArgb(70, 170, 200) },
                new object[] { "Stamina", s.Stamina, Color.FromArgb(80, 165, 80) },
                new object[] { "Spirit", s.Spirit, Color.FromArgb(150, 100, 200) } };
            int by = box.Y + 18;
            foreach (object[] b in bars)
            {
                int v = Math.Max(0, Math.Min(100, (int)b[1]));
                Rectangle r = new Rectangle(box.X + 8, by, box.Width - 16, 14);
                using (SolidBrush bg = new SolidBrush(Colors.Mix(theme.Background, (Color)b[2], 0.18))) g.FillRectangle(bg, r);
                using (SolidBrush fg = new SolidBrush((Color)b[2])) g.FillRectangle(fg, new Rectangle(r.X, r.Y, r.Width * v / 100, r.Height));
                TextIn(g, (string)b[0], fLabel, Color.White, new Rectangle(r.X + 4, r.Y, r.Width - 8, r.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextIn(g, v + "%", fLabel, Color.White, new Rectangle(r.X + 4, r.Y, r.Width - 8, r.Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                by += 17;
            }
            return box.Bottom;
        }

        int Hands(Graphics g, GameState s, int y)
        {
            Rectangle box = Box(g, y, 18 + 3 * 17 + 14, "Hands");
            string[][] rows = { new string[] { "R", s.RightHand }, new string[] { "L", s.LeftHand }, new string[] { "S", s.Spell } };
            int ry = box.Y + 18;
            foreach (string[] r in rows)
            {
                TextAt(g, r[0], fTiny, theme.Accent, box.X + 9, ry + 2);
                bool empty = r[1] == "Empty" || r[1] == "None";
                TextIn(g, r[1], fText, empty ? theme.Muted : theme.Foreground, new Rectangle(box.X + 22, ry, box.Width - 30, 16), TextFormatFlags.Left);
                Tip(new Rectangle(box.X + 22, ry, box.Width - 30, 16), r[1]);
                ry += 17;
            }
            // round time and cast time
            double rt = (s.RoundtimeEnd - DateTime.Now).TotalSeconds;
            double ct = (s.CasttimeEnd - DateTime.Now).TotalSeconds;
            Rectangle bar = new Rectangle(box.X + 8, ry + 2, box.Width - 16, 8);
            using (SolidBrush bg = new SolidBrush(theme.Background)) g.FillRectangle(bg, bar);
            if (rt > 0)
            {
                int w = (int)Math.Min(bar.Width, bar.Width * rt / 10.0);
                using (SolidBrush b = new SolidBrush(theme.Accent)) g.FillRectangle(b, new Rectangle(bar.X, bar.Y, w, bar.Height / 2));
            }
            if (ct > 0)
            {
                int w = (int)Math.Min(bar.Width, bar.Width * ct / 10.0);
                using (SolidBrush b = new SolidBrush(Fit("#B289DE"))) g.FillRectangle(b, new Rectangle(bar.X, bar.Y + bar.Height / 2, w, bar.Height / 2));
            }
            string label = (rt > 0 ? "RT " + Math.Ceiling(rt) : "") + (ct > 0 ? (rt > 0 ? "  " : "") + "Cast " + Math.Ceiling(ct) : "");
            if (label != "") TextIn(g, label, fTiny, theme.Muted, new Rectangle(box.X + 8, box.Y + 4, box.Width - 16, 12), TextFormatFlags.Right);
            return box.Bottom;
        }

        static readonly string[,] Grid = { { "northwest", "north", "northeast" }, { "west", "", "east" }, { "southwest", "south", "southeast" } };
        static readonly string[,] GridShort = { { "nw", "n", "ne" }, { "w", "", "e" }, { "sw", "s", "se" } };

        int CompassRow(Graphics g, GameState s, int y)
        {
            string[][] icons = {
                new string[] { "bleeding", "BLEED", "#E04848" }, new string[] { "stunned", "STUN", "#E6C04A" },
                new string[] { "webbed", "WEB", "#C8C8C8" }, new string[] { "hidden", "HIDE", "#7E8EE6" },
                new string[] { "invisible", "INVIS", "#56C2E6" }, new string[] { "joined", "JOIN", "#56BC97" },
                new string[] { "poisoned", "POISON", "#8BAF46" }, new string[] { "diseased", "DISEASE", "#B0A050" },
                new string[] { "dead", "DEAD", "#FF3030" } };
            int inner = W - 12 - 16;
            int perRow = Math.Max(3, Math.Min(5, inner / 46));
            int bw = (inner - (perRow - 1) * 4) / perRow;
            int iconRows = (icons.Length + perRow - 1) / perRow;
            int cell = 24;
            Rectangle box = Box(g, y, 8 + 3 * (cell + 2) + 6 + iconRows * 21 + 4, null);

            // compass
            int cx = box.X + 8, cy = box.Y + 8;
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    Rectangle cr = new Rectangle(cx + c * (cell + 2), cy + r * (cell + 2), cell, cell);
                    string dir = Grid[r, c];
                    if (dir == "")
                    {
                        using (SolidBrush b = new SolidBrush(theme.Background)) g.FillEllipse(b, Rectangle.Inflate(cr, -6, -6));
                        continue;
                    }
                    bool open = s.Exits.Contains(dir);
                    Cell(g, cr, GridShort[r, c].ToUpper(), open);
                    if (open) { string d = dir; Hit(cr, delegate { plugin.Send(d); }); }
                }
            string[] extra = { "up", "down", "out" };
            for (int i = 0; i < 3; i++)
            {
                Rectangle er = new Rectangle(cx + 3 * (cell + 2) + 4, cy + i * (cell + 2), 44, cell);
                bool open = s.Exits.Contains(extra[i]);
                Cell(g, er, extra[i].ToUpper(), open);
                if (open) { string d = extra[i]; Hit(er, delegate { plugin.Send(d); }); }
            }

            // stance figure, centered in what's left of the row
            int left = cx + 3 * (cell + 2) + 52;
            Rectangle fig = new Rectangle(left + (box.Right - 8 - left - 40) / 2, cy, 40, 3 * cell + 4);
            Figure(g, fig, s.Stance);
            TextIn(g, s.Stance, fTiny, theme.Muted, new Rectangle(left, cy + 3 * (cell + 2) - 12, box.Right - 8 - left, 12), TextFormatFlags.HorizontalCenter);
            Tip(fig, s.Stance);

            // status icons
            int iy = cy + 3 * (cell + 2) + 6;
            for (int n = 0; n < icons.Length; n++)
            {
                string[] ic = icons[n];
                Rectangle r = new Rectangle(box.X + 8 + (n % perRow) * (bw + 4), iy + (n / perRow) * 21, bw, 17);
                bool on = s.Status.Contains(ic[0]);
                using (GraphicsPath p = Round(r, 4))
                {
                    if (on) using (SolidBrush b = new SolidBrush(Fit(ic[2]))) g.FillPath(b, p);
                    else using (Pen pen = new Pen(Colors.Mix(theme.Panel, theme.Border, 0.6))) g.DrawPath(pen, p);
                }
                TextIn(g, ic[1], fTiny, on ? Color.Black : Colors.Mix(theme.Panel, theme.Muted, 0.55), r, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                Tip(r, ic[0]);
            }
            return box.Bottom;
        }

        void Cell(Graphics g, Rectangle r, string text, bool open)
        {
            using (GraphicsPath p = Round(r, 4))
            {
                if (open) using (SolidBrush b = new SolidBrush(theme.ButtonActive)) g.FillPath(b, p);
                else using (SolidBrush b = new SolidBrush(theme.Background)) g.FillPath(b, p);
                using (Pen pen = new Pen(open ? theme.Accent : theme.Border)) g.DrawPath(pen, p);
            }
            TextIn(g, text, fTiny, open ? theme.Foreground : Colors.Mix(theme.Background, theme.Muted, 0.5), r, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        void Figure(Graphics g, Rectangle r, string stance)
        {
            using (Pen pen = new Pen(theme.Accent, 2.2f))
            using (SolidBrush b = new SolidBrush(theme.Accent))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                int mx = r.X + r.Width / 2;
                if (stance == "prone")
                {
                    int yy = r.Bottom - 12;
                    g.FillEllipse(b, r.X + 2, yy - 5, 9, 9);
                    g.DrawLine(pen, r.X + 11, yy, r.Right - 10, yy);
                    g.DrawLine(pen, r.Right - 10, yy, r.Right - 2, yy - 4);
                    g.DrawLine(pen, r.Right - 10, yy, r.Right - 2, yy + 3);
                    g.DrawLine(pen, r.X + 16, yy, r.X + 22, yy - 6);
                }
                else if (stance == "sitting")
                {
                    int top = r.Y + 16;
                    g.FillEllipse(b, mx - 5, top, 10, 10);
                    g.DrawLine(pen, mx, top + 10, mx, top + 30);
                    g.DrawLine(pen, mx, top + 30, mx + 14, top + 30);
                    g.DrawLine(pen, mx + 14, top + 30, mx + 14, top + 44);
                    g.DrawLine(pen, mx, top + 16, mx + 10, top + 22);
                }
                else if (stance == "kneeling")
                {
                    int top = r.Y + 8;
                    g.FillEllipse(b, mx - 5, top, 10, 10);
                    g.DrawLine(pen, mx, top + 10, mx, top + 34);
                    g.DrawLine(pen, mx, top + 34, mx + 12, top + 40);
                    g.DrawLine(pen, mx + 12, top + 40, mx + 12, top + 50);
                    g.DrawLine(pen, mx, top + 34, mx - 4, top + 50);
                    g.DrawLine(pen, mx, top + 16, mx - 9, top + 28);
                    g.DrawLine(pen, mx, top + 16, mx + 9, top + 28);
                }
                else
                {
                    int top = r.Y + 2;
                    g.FillEllipse(b, mx - 5, top, 10, 10);
                    g.DrawLine(pen, mx, top + 10, mx, top + 36);
                    g.DrawLine(pen, mx, top + 36, mx - 8, top + 58);
                    g.DrawLine(pen, mx, top + 36, mx + 8, top + 58);
                    g.DrawLine(pen, mx, top + 18, mx - 11, top + 34);
                    g.DrawLine(pen, mx, top + 18, mx + 11, top + 34);
                }
            }
        }

        // body doll: parts drawn as simple shapes, colored by severity
        static readonly string[] PartNames = { "head", "neck", "chest", "abdomen", "back", "leftArm", "rightArm", "leftHand", "rightHand", "leftLeg", "rightLeg", "leftEye", "rightEye", "nsys", "skin" };

        int Injuries(Graphics g, GameState s, int y)
        {
            Rectangle box = Box(g, y, 132, "Injuries");
            // wound / scar toggle
            Rectangle tw = new Rectangle(box.Right - 76, box.Y + 4, 32, 14), ts = new Rectangle(box.Right - 40, box.Y + 4, 32, 14);
            Toggle(g, tw, "W", !showScars); Toggle(g, ts, "S", showScars);
            Hit(tw, delegate { showScars = false; Invalidate(); });
            Hit(ts, delegate { showScars = true; Invalidate(); });
            Tip(tw, "Wounds"); Tip(ts, "Scars");

            int cx = box.X + 70, top = box.Y + 22;
            Dictionary<string, Rectangle> parts = new Dictionary<string, Rectangle>();
            parts["head"] = new Rectangle(cx - 10, top, 20, 20);
            parts["neck"] = new Rectangle(cx - 5, top + 20, 10, 6);
            parts["chest"] = new Rectangle(cx - 16, top + 26, 32, 24);
            parts["abdomen"] = new Rectangle(cx - 14, top + 50, 28, 18);
            parts["leftArm"] = new Rectangle(cx + 17, top + 27, 9, 36);
            parts["rightArm"] = new Rectangle(cx - 26, top + 27, 9, 36);
            parts["leftHand"] = new Rectangle(cx + 17, top + 64, 9, 9);
            parts["rightHand"] = new Rectangle(cx - 26, top + 64, 9, 9);
            parts["leftLeg"] = new Rectangle(cx + 1, top + 69, 12, 36);
            parts["rightLeg"] = new Rectangle(cx - 13, top + 69, 12, 36);
            parts["back"] = new Rectangle(cx + 40, top + 26, 26, 42);
            parts["rightEye"] = new Rectangle(cx - 6, top + 6, 4, 4);
            parts["leftEye"] = new Rectangle(cx + 2, top + 6, 4, 4);

            foreach (KeyValuePair<string, Rectangle> p in parts)
            {
                Injury inj;
                Color fill = Colors.Mix(theme.Background, theme.Border, 0.35);
                string desc = Label(p.Key) + ": fine";
                if (s.Injuries.TryGetValue(p.Key, out inj) && (showScars ? inj.Kind == "Scar" : inj.Kind != "Scar"))
                {
                    fill = Severity(inj.Level, inj.Kind == "Scar");
                    desc = Label(p.Key) + ": " + (inj.Kind == "Scar" ? "scar" : inj.Kind == "Nsys" ? "nerve damage" : "wound") + " " + inj.Level + "/3";
                }
                bool eye = p.Key.EndsWith("Eye");
                using (SolidBrush b = new SolidBrush(fill))
                using (GraphicsPath gp = eye || p.Key == "head" ? Ellipse(p.Value) : Round(p.Value, 3))
                {
                    g.FillPath(b, gp);
                    if (!eye) using (Pen pen = new Pen(theme.Border)) g.DrawPath(pen, gp);
                }
                Tip(p.Value, desc);
            }
            TextAt(g, "back", fTiny, theme.Muted, parts["back"].X + 3, parts["back"].Bottom + 2);

            // nerves / skin and a short list of what's wrong
            int lx = box.X + 150, ly = box.Y + 22;
            List<string> lines = new List<string>();
            foreach (string part in PartNames)
            {
                Injury inj;
                if (!s.Injuries.TryGetValue(part, out inj)) continue;
                if (showScars ? inj.Kind != "Scar" : inj.Kind == "Scar") continue;
                lines.Add(Label(part) + " " + inj.Level);
            }
            if (lines.Count == 0) TextAt(g, showScars ? "no scars" : "no wounds", fSmall, theme.Muted, lx, ly);
            foreach (string l in lines)
            {
                if (ly > box.Bottom - 14 || lx > box.Right - 20) break;
                TextIn(g, l, fSmall, theme.Foreground, new Rectangle(lx, ly, box.Right - lx - 6, 14), TextFormatFlags.Left);
                ly += 13;
            }
            return box.Bottom;
        }

        static GraphicsPath Ellipse(Rectangle r) { GraphicsPath p = new GraphicsPath(); p.AddEllipse(r); return p; }

        static string Label(string part)
        {
            switch (part)
            {
                case "leftArm": return "L arm"; case "rightArm": return "R arm";
                case "leftHand": return "L hand"; case "rightHand": return "R hand";
                case "leftLeg": return "L leg"; case "rightLeg": return "R leg";
                case "leftEye": return "L eye"; case "rightEye": return "R eye";
                case "nsys": return "nerves";
                default: return part;
            }
        }

        Color Severity(int level, bool scar)
        {
            if (scar) return level >= 3 ? Color.FromArgb(150, 130, 160) : level == 2 ? Color.FromArgb(125, 115, 135) : Color.FromArgb(100, 98, 108);
            return level >= 3 ? Color.FromArgb(220, 55, 50) : level == 2 ? Color.FromArgb(230, 140, 40) : Color.FromArgb(225, 205, 70);
        }

        void Toggle(Graphics g, Rectangle r, string text, bool on)
        {
            using (GraphicsPath p = Round(r, 3))
            {
                using (SolidBrush b = new SolidBrush(on ? theme.ButtonActive : theme.Button)) g.FillPath(b, p);
                using (Pen pen = new Pen(on ? theme.Accent : theme.Border)) g.DrawPath(pen, p);
            }
            TextIn(g, text, fTiny, on ? theme.Foreground : theme.Muted, r, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        bool playersOpen, creaturesOpen;
        const int MaxRows = 10;

        int Room(Graphics g, GameState s, int y)
        {
            int lineH = 15;
            List<string> players = new List<string>(s.Players);
            List<string> creatures = new List<string>(s.Creatures);
            if (players.Count <= MaxRows * 2) playersOpen = false;
            if (creatures.Count <= MaxRows) creaturesOpen = false;

            // players: one column with guilds up to 10, then two columns of up to 10;
            // past 20 the last cell becomes "+N more" (hover lists them, click shows all)
            int pCols = players.Count > MaxRows ? 2 : 1;
            int pShown = playersOpen ? players.Count : Math.Min(players.Count, MaxRows * 2);
            bool pMore = !playersOpen && players.Count > MaxRows * 2;
            if (pMore) pShown = MaxRows * 2 - 1;
            int pCells = pShown + (pMore || playersOpen ? 1 : 0);
            int pRows = Math.Max(1, (pCells + pCols - 1) / pCols);

            // creatures: one column; past 10 the last line becomes "+N more"
            bool cMore = !creaturesOpen && creatures.Count > MaxRows;
            int cShown = cMore ? MaxRows - 1 : creatures.Count;
            int cRows = Math.Max(1, cShown + (cMore || creaturesOpen ? 1 : 0));

            int rows = 2 + 1 + pRows + 1 + cRows;
            Rectangle box = Box(g, y, 22 + rows * lineH, "Current location");
            int x = box.X + 8, yy = box.Y + 18, w = box.Width - 16;
            string room = s.RoomName.Trim('[', ']', ' ');
            TextIn(g, room == "" ? "-" : room, fText, Colors.Fit(theme.RoomTitle, theme.Panel), new Rectangle(x, yy, w, lineH * 2), TextFormatFlags.Left | TextFormatFlags.WordBreak);
            yy += lineH * 2;
            if (s.RoomId != "") TextIn(g, "#" + s.RoomId, fTiny, theme.Muted, new Rectangle(box.X, box.Y + 4, box.Width - 8, 12), TextFormatFlags.Right);

            // ---- players
            string pHead = "Players" + (players.Count > 0 ? " (" + players.Count + ")" : "");
            TextAt(g, pHead, fTiny, theme.Muted, x, yy + 2);
            if (players.Count > 1) Tip(new Rectangle(x, yy, w, lineH), NameList(players, 0));
            yy += lineH;
            if (players.Count == 0) { TextAt(g, "none", fSmall, theme.Muted, x + 8, yy); yy += lineH; }
            else
            {
                int colW = (w - 8) / pCols;
                for (int i = 0; i < pCells; i++)
                {
                    int col = i / pRows, row = i % pRows;
                    Rectangle r = new Rectangle(x + 8 + col * colW, yy + row * lineH, colW - 4, lineH);
                    if (i >= pShown)
                    {
                        if (pMore)
                        {
                            Link(g, r, "+" + (players.Count - pShown) + " more");
                            Tip(r, NameList(players, pShown) + "\nClick to show everyone.");
                            Hit(r, delegate { playersOpen = true; Invalidate(); });
                        }
                        else
                        {
                            Link(g, r, "show less");
                            Hit(r, delegate { playersOpen = false; Invalidate(); });
                        }
                        continue;
                    }
                    string p = players[i];
                    string hex = plugin.Players.NameColor(p, s.Name);
                    Color c = hex != null ? Fit(hex) : theme.Foreground;
                    string guild = plugin.Players.GuildOf(p);
                    TextIn(g, p, fText, c, r, TextFormatFlags.Left);
                    if (guild != null && pCols == 1)
                    {
                        int nw = TextRenderer.MeasureText(p, fText).Width;
                        TextIn(g, guild, fSmall, theme.Muted, new Rectangle(r.X + nw + 6, r.Y + 1, r.Width - nw - 6, lineH), TextFormatFlags.Left);
                    }
                    string name = p;
                    Hit(r, delegate { plugin.Send("look " + name); });
                    Tip(r, p + (guild != null ? " (" + guild + ")" : "") + "\nClick to LOOK.");
                }
                yy += pRows * lineH;
            }

            // ---- creatures
            TextAt(g, "Creatures" + (creatures.Count > 0 ? " (" + creatures.Count + ")" : ""), fTiny, theme.Muted, x, yy + 2);
            if (creatures.Count > 1) Tip(new Rectangle(x, yy, w, lineH), NameList(creatures, 0));
            yy += lineH;
            if (creatures.Count == 0) { TextAt(g, "none", fSmall, theme.Muted, x + 8, yy); yy += lineH; }
            for (int i = 0; i < cShown; i++)
            {
                Rectangle r = new Rectangle(x + 8, yy, w - 8, lineH);
                TextIn(g, creatures[i], fText, Fit("#E06C5A"), r, TextFormatFlags.Left);
                Tip(r, creatures[i]);
                yy += lineH;
            }
            if (cMore || creaturesOpen)
            {
                Rectangle r = new Rectangle(x + 8, yy, w - 8, lineH);
                if (cMore)
                {
                    Link(g, r, "+" + (creatures.Count - cShown) + " more");
                    Tip(r, NameList(creatures, cShown) + "\nClick to show them all.");
                    Hit(r, delegate { creaturesOpen = true; Invalidate(); });
                }
                else
                {
                    Link(g, r, "show less");
                    Hit(r, delegate { creaturesOpen = false; Invalidate(); });
                }
            }
            return box.Bottom;
        }

        void Link(Graphics g, Rectangle r, string text)
        {
            TextIn(g, text, fSmall, Colors.Fit(theme.Accent, theme.Panel), r, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        // names from index on, a few per line, for a tooltip
        static string NameList(List<string> names, int from)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int n = 0;
            for (int i = from; i < names.Count; i++)
            {
                if (n > 0) sb.Append(n % 4 == 0 ? ",\n" : ", ");
                sb.Append(names[i]);
                n++;
            }
            return sb.ToString();
        }

        int Spells(Graphics g, GameState s, int y)
        {
            int lineH = 15;
            List<ActiveSpell> list = new List<ActiveSpell>(s.Spells);
            Rectangle box = Box(g, y, 22 + Math.Max(1, list.Count) * lineH, "Active spells");
            int x = box.X + 8, yy = box.Y + 18, w = box.Width - 16;
            if (list.Count == 0) TextAt(g, "none", fSmall, theme.Muted, x, yy);
            foreach (ActiveSpell sp in list)
            {
                Color tc = sp.Minutes >= 0 && sp.Minutes <= 2 ? Fit("#E6A040") : theme.Muted;
                string time = sp.Minutes >= 0 ? sp.Minutes + "m" : sp.Time;
                int tw = TextRenderer.MeasureText(time, fData).Width;
                TextIn(g, sp.Name, fText, theme.Foreground, new Rectangle(x, yy, w - tw - 6, lineH), TextFormatFlags.Left);
                TextIn(g, time, fData, tc, new Rectangle(x, yy, w, lineH), TextFormatFlags.Right);
                Tip(new Rectangle(x, yy, w, lineH), sp.Name + (sp.Time != "" ? "  (" + sp.Time + ")" : ""));
                yy += lineH;
            }
            return box.Bottom;
        }

        int Buttons(Graphics g, int y)
        {
            string[] labels = { "Themes", "Inventory", "Help" };
            int n = labels.Length, gap = 6, bw = (W - 12 - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                Rectangle r = new Rectangle(6 + i * (bw + gap), y, bw, 24);
                using (GraphicsPath p = Round(r, 5))
                {
                    using (SolidBrush b = new SolidBrush(theme.Button)) g.FillPath(b, p);
                    using (Pen pen = new Pen(theme.Border)) g.DrawPath(pen, p);
                }
                TextIn(g, labels[i], fText, theme.Foreground, r, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                string which = labels[i];
                Rectangle rr = r;
                Hit(r, delegate { OnButton(which, rr); });
            }
            return y + 24;
        }

        void OnButton(string which, Rectangle r)
        {
            if (which == "Themes")
            {
                ContextMenuStrip menu = new ContextMenuStrip();
                foreach (ThemeDef t in Data.Themes)
                {
                    ThemeDef tt = t;
                    ToolStripMenuItem item = new ToolStripMenuItem(t.Name + "   -  " + t.Description);
                    item.Checked = plugin.Theme == t;
                    item.Click += delegate { plugin.SetTheme(tt.Id, true); };
                    menu.Items.Add(item);
                }
                menu.Show(this, new Point(r.X, r.Bottom));
            }
            else if (which == "Inventory") plugin.Send("inventory");
            else plugin.ShowHelp(null);
        }
    }
}
