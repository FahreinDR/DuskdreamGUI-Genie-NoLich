using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace DuskdreamGUI
{
    // Restyles Genie's text windows to match the sidebar: no beveled frame,
    // a flat title strip in the theme's panel color with a small uppercase
    // title. Genie paints its skin first; this paints over it.
    internal static class Skin
    {
        static ThemeDef theme;
        static readonly HashSet<Form> hooked = new HashSet<Form>();
        static Font titleFont;

        public static void Apply(Form parent, ThemeDef t)
        {
            if (parent == null) return;
            theme = t;
            if (titleFont == null) titleFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            foreach (Form f in parent.MdiChildren)
            {
                if (f.GetType().Name != "FormSkin") continue;
                if (!hooked.Contains(f))
                {
                    hooked.Add(f);
                    SquareCorners(f);
                    f.Paint += OnPaint;
                    f.Disposed += delegate { hooked.Remove(f); };
                }
                f.BackColor = t.Panel;
                foreach (Control c in f.Controls) if (!(c is RichTextBox)) c.BackColor = t.Background;
                f.Invalidate();
            }
        }

        // Genie cuts rounded corners out of each window using the magenta
        // pixels of its corner pictures; plain pictures give square corners.
        static void SquareCorners(Form f)
        {
            foreach (string name in new string[] { "oTopLeft", "oTopRight" })
            {
                try
                {
                    FieldInfo fi = f.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
                    if (fi == null) continue;
                    Bitmap old = fi.GetValue(f) as Bitmap;
                    if (old == null) continue;
                    Bitmap plain = new Bitmap(old.Width, old.Height);
                    using (Graphics g = Graphics.FromImage(plain)) g.Clear(Color.FromArgb(40, 40, 40));
                    fi.SetValue(f, plain);
                }
                catch { }
            }
            try
            {
                MethodInfo m = f.GetType().GetMethod("SetRegion", BindingFlags.NonPublic | BindingFlags.Instance);
                if (m != null) m.Invoke(f, null);
                else f.Region = null;
            }
            catch { f.Region = null; }
            f.Resize += delegate { f.Region = null; };
        }

        static void OnPaint(object sender, PaintEventArgs e)
        {
            Form f = sender as Form;
            if (f == null || theme == null) return;
            Graphics g = e.Graphics;
            int w = f.Width, h = f.Height;
            Padding pad = f.Padding;
            int top = Math.Max(pad.Top, 14);
            using (SolidBrush panel = new SolidBrush(theme.Panel))
            {
                // frame: title strip and the thin edges around the text
                g.FillRectangle(panel, 0, 0, w, top);
                g.FillRectangle(panel, 0, 0, Math.Max(pad.Left, 1), h);
                g.FillRectangle(panel, w - Math.Max(pad.Right, 1), 0, Math.Max(pad.Right, 1), h);
                g.FillRectangle(panel, 0, h - Math.Max(pad.Bottom, 1), w, Math.Max(pad.Bottom, 1));
            }
            // a hairline under the title, in the accent color, faded
            using (Pen line = new Pen(Colors.Mix(theme.Panel, theme.Accent, 0.35)))
                g.DrawLine(line, 6, top - 1, w - 6, top - 1);
            string title = (f.Text ?? "").ToUpper();
            TextRenderer.DrawText(g, title, titleFont, new Rectangle(7, 0, w - 14, top),
                Colors.Fit(theme.Muted, theme.Panel), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
