using System;
using System.Drawing;
using System.Windows.Forms;

namespace DuskdreamGUI
{
    // Genie's menu bar (File, Edit, Profile...) moved to the top of the
    // sidebar and drawn in the theme's colors, dropdowns included.
    internal static class MenuTheme
    {
        static MenuStrip menu;
        static Font font;

        public static MenuStrip Find(Form parent)
        {
            if (menu != null && !menu.IsDisposed) return menu;
            foreach (Control c in parent.Controls.Find("_MenuStripMain", true)) if (c is MenuStrip) menu = (MenuStrip)c;
            if (menu == null) menu = parent.MainMenuStrip;
            return menu;
        }

        public static void MoveInto(Form parent, Control dock, ThemeDef t)
        {
            MenuStrip m = Find(parent);
            if (m == null) return;
            if (m.Parent != dock)
            {
                dock.Controls.Add(m);
                m.Dock = DockStyle.Top;
                m.SendToBack();   // docks first: the top of the sidebar
            }
            m.LayoutStyle = ToolStripLayoutStyle.Flow;   // wraps onto two rows in the sidebar
            m.Padding = new Padding(4, 3, 4, 3);
            Style(m, t);
        }

        public static void Restore(Form parent)
        {
            MenuStrip m = Find(parent);
            if (m == null || m.Parent == parent) return;
            parent.Controls.Add(m);
            m.Dock = DockStyle.Top;
            m.LayoutStyle = ToolStripLayoutStyle.HorizontalStackWithOverflow;
            parent.Controls.SetChildIndex(m, parent.Controls.Count - 1);
            parent.PerformLayout();
        }

        public static void Style(MenuStrip m, ThemeDef t)
        {
            if (font == null) font = new Font("Segoe UI", 9f);
            m.Renderer = new Renderer(t);
            m.BackColor = t.Panel;
            m.ForeColor = t.Foreground;
            m.Font = font;
            foreach (ToolStripItem item in m.Items) Recolor(item, t);
        }

        static void Recolor(ToolStripItem item, ThemeDef t)
        {
            item.BackColor = t.Panel;
            item.ForeColor = t.Foreground;
            ToolStripDropDownItem dd = item as ToolStripDropDownItem;
            if (dd == null) return;
            dd.DropDown.Renderer = new Renderer(t);
            dd.DropDown.BackColor = t.Panel;
            foreach (ToolStripItem sub in dd.DropDownItems) Recolor(sub, t);
            // Genie fills some menus (Windows, Plugins, Script) as they open
            dd.DropDownOpening -= Opening;
            dd.DropDownOpening += Opening;
        }

        static ThemeDef current;
        static void Opening(object sender, EventArgs e)
        {
            ToolStripDropDownItem dd = sender as ToolStripDropDownItem;
            if (dd == null || current == null) return;
            foreach (ToolStripItem sub in dd.DropDownItems) Recolor(sub, current);
        }

        public static void SetCurrent(ThemeDef t) { current = t; }

        class Renderer : ToolStripProfessionalRenderer
        {
            readonly ThemeDef t;
            public Renderer(ThemeDef t) : base(new Table(t)) { this.t = t; RoundedEdges = false; }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? (e.Item.Selected || e.Item.Pressed ? Colors.Fit(t.Accent, t.ButtonActive) : t.Foreground) : t.Muted;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = t.Muted;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if (e.ToolStrip is ToolStripDropDown)
                    using (Pen p = new Pen(t.Border)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        class Table : ProfessionalColorTable
        {
            readonly ThemeDef t;
            public Table(ThemeDef t) { this.t = t; UseSystemColors = false; }
            public override Color MenuStripGradientBegin { get { return t.Panel; } }
            public override Color MenuStripGradientEnd { get { return t.Panel; } }
            public override Color ToolStripDropDownBackground { get { return t.Panel; } }
            public override Color ImageMarginGradientBegin { get { return t.Panel; } }
            public override Color ImageMarginGradientMiddle { get { return t.Panel; } }
            public override Color ImageMarginGradientEnd { get { return t.Panel; } }
            public override Color MenuBorder { get { return t.Border; } }
            public override Color MenuItemBorder { get { return Colors.Mix(t.ButtonActive, t.Accent, 0.3); } }
            public override Color MenuItemSelected { get { return t.ButtonActive; } }
            public override Color MenuItemSelectedGradientBegin { get { return t.ButtonActive; } }
            public override Color MenuItemSelectedGradientEnd { get { return t.ButtonActive; } }
            public override Color MenuItemPressedGradientBegin { get { return t.Button; } }
            public override Color MenuItemPressedGradientMiddle { get { return t.Button; } }
            public override Color MenuItemPressedGradientEnd { get { return t.Button; } }
            public override Color SeparatorDark { get { return t.Border; } }
            public override Color SeparatorLight { get { return t.Panel; } }
            public override Color CheckBackground { get { return t.ButtonActive; } }
            public override Color CheckSelectedBackground { get { return t.ButtonActive; } }
            public override Color CheckPressedBackground { get { return t.ButtonActive; } }
            public override Color ButtonSelectedHighlight { get { return t.ButtonActive; } }
            public override Color ButtonSelectedGradientBegin { get { return t.ButtonActive; } }
            public override Color ButtonSelectedGradientEnd { get { return t.ButtonActive; } }
        }
    }
}
