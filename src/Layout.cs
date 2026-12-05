using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace DuskdreamGUI
{
    // The DuskdreamGUI layout: sidebar docked on the left, the game window
    // in the middle, a column of stream windows on the right. Genie's own
    // health bars and hands/round time strip are hidden (the sidebar has them).
    // Genie remembers the positions when it saves its layout.
    internal static class Layout
    {
        // Right column, top to bottom. Two IDs on one row share it side by side.
        static readonly string[][] Column = {
            new string[] { "thoughts" },
            new string[] { "talk" },
            new string[] { "whispers" },
            new string[] { "logons", "death" },
            new string[] { "experience", "log" },
            new string[] { "atmospherics" } };
        static readonly double[] Share = { 0.27, 0.17, 0.13, 0.14, 0.17, 0.12 };

        // Shown by the sidebar, so their Genie windows are closed.
        static readonly string[] Hidden = { "room", "percwindow", "inv", "portrait", "familiar", "conversation", "debug", "raw", "combat", "assess", "group", "ooc", "expmods" };

        public static string IdOf(Form f)
        {
            try
            {
                PropertyInfo p = f.GetType().GetProperty("ID", BindingFlags.Public | BindingFlags.Instance);
                if (p != null) return (p.GetValue(f, null) as string ?? "").ToLower();
            }
            catch { }
            return "";
        }

        public static MdiClient Client(Form parent)
        {
            foreach (Control c in parent.Controls) if (c is MdiClient) return (MdiClient)c;
            return null;
        }

        public static void SetGenieBars(Form parent, bool visible)
        {
            foreach (string name in new string[] { "_PanelBars", "_PanelStatus" })
                foreach (Control c in parent.Controls.Find(name, true)) c.Visible = visible;
        }

        // Genie snaps windows to each other while they move, unless it is
        // changing the layout itself; say we are, so the sizes stick.
        static void ChangingLayout(Form parent, bool on)
        {
            try
            {
                FieldInfo f = parent.GetType().GetField("m_IsChangingLayout", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null) f.SetValue(parent, on);
            }
            catch { }
        }

        public static bool IsChangingLayout(Form parent)
        {
            try
            {
                FieldInfo f = parent.GetType().GetField("m_IsChangingLayout", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                return f != null && (bool)f.GetValue(parent);
            }
            catch { return false; }
        }

        public static bool arranging;

        public static void Arrange(Form parent)
        {
            arranging = true;
            ChangingLayout(parent, true);
            try { ArrangeWindows(parent); }
            finally { ChangingLayout(parent, false); arranging = false; }
        }

        static void ArrangeWindows(Form parent)
        {
            MdiClient client = Client(parent);
            if (client == null) return;
            Size area = client.ClientSize;
            int W = area.Width, H = area.Height;
            if (W < 400 || H < 300) return;

            Dictionary<string, Form> windows = new Dictionary<string, Form>();
            foreach (Form f in parent.MdiChildren)
            {
                if (f.GetType().Name != "FormSkin") continue;
                string id = IdOf(f);
                if (id != "" && !windows.ContainsKey(id)) windows[id] = f;
            }

            int right = Math.Max(320, Math.Min(560, (int)(W * 0.3)));
            int gameW = W - right;

            Form main;
            if (windows.TryGetValue("main", out main)) Place(main, new Rectangle(0, 0, gameW, H));

            // only rows with at least one window take space
            List<int> rows = new List<int>();
            double total = 0;
            for (int i = 0; i < Column.Length; i++)
            {
                bool any = false;
                foreach (string id in Column[i]) if (windows.ContainsKey(id)) any = true;
                if (any) { rows.Add(i); total += Share[i]; }
            }
            int y = 0;
            for (int r = 0; r < rows.Count; r++)
            {
                int i = rows[r];
                int h = r == rows.Count - 1 ? H - y : (int)(H * Share[i] / total);
                List<Form> cells = new List<Form>();
                foreach (string id in Column[i]) { Form f; if (windows.TryGetValue(id, out f)) cells.Add(f); }
                int x = gameW;
                for (int c = 0; c < cells.Count; c++)
                {
                    int w = c == cells.Count - 1 ? W - x : right / cells.Count;
                    Place(cells[c], new Rectangle(x, y, w, h));
                    x += w;
                }
                y += h;
            }

            foreach (string id in Hidden)
            {
                Form f;
                if (windows.TryGetValue(id, out f) && f.Visible) f.Hide();
            }
        }

        static void Place(Form f, Rectangle r)
        {
            if (f.WindowState != FormWindowState.Normal) f.WindowState = FormWindowState.Normal;
            if (!f.Visible) f.Show();
            f.Bounds = r;
        }
    }
}
