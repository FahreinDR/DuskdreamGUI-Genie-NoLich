using System;
using System.Drawing;
using System.Globalization;

namespace DuskdreamGUI
{
    // One theme, ported from the Mudlet DRThemeManager.
    internal class ThemeDef
    {
        public string Id, Name, Description;
        public Color Background, Panel, Foreground, Muted, Border, Accent, Secondary, Button, ButtonActive, RoomTitle;
        public string InterfaceFont, DataFont;

        public ThemeDef(string id, string name, string description, string background, string panel, string foreground,
            string muted, string border, string accent, string secondary, string button, string buttonActive,
            string roomTitle, string interfaceFont, string dataFont)
        {
            Id = id; Name = name; Description = description;
            Background = Colors.Hex(background); Panel = Colors.Hex(panel); Foreground = Colors.Hex(foreground);
            Muted = Colors.Hex(muted); Border = Colors.Hex(border); Accent = Colors.Hex(accent);
            Secondary = Colors.Hex(secondary); Button = Colors.Hex(button); ButtonActive = Colors.Hex(buttonActive);
            RoomTitle = Colors.Hex(roomTitle);
            InterfaceFont = interfaceFont; DataFont = dataFont;
        }

        public bool IsDark { get { return Colors.Luminance(Background) < 0.4; } }

        public static ThemeDef Find(string id)
        {
            if (string.Equals(id, "mudlet", StringComparison.OrdinalIgnoreCase)) id = "default";   // old name
            foreach (ThemeDef t in Data.Themes)
                if (string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(t.Name, id, StringComparison.OrdinalIgnoreCase))
                    return t;
            return null;
        }
    }

    internal static class Colors
    {
        public static Color Hex(string hex)
        {
            try
            {
                hex = (hex ?? "").Trim().TrimStart('#');
                if (hex.Length != 6) return Color.Gray;
                return Color.FromArgb(int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber),
                    int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber),
                    int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber));
            }
            catch { return Color.Gray; }
        }

        public static string ToHex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        static double Channel(double v)
        {
            v = v / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        public static double Luminance(Color c)
        {
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        public static double Contrast(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        // Moves a color toward white (dark theme) or black (light theme)
        // until it is readable on the background. Same rule as HL.fit.
        public static Color Fit(Color c, Color background)
        {
            bool dark = Luminance(background) < 0.4;
            double target = dark ? 255 : 0;
            double r = c.R, g = c.G, b = c.B;
            int step = 0;
            while (Contrast(Color.FromArgb((int)r, (int)g, (int)b), background) < 3.5 && step < 25)
            {
                r += (target - r) * 0.12; g += (target - g) * 0.12; b += (target - b) * 0.12;
                step++;
            }
            return Color.FromArgb((int)Math.Round(r), (int)Math.Round(g), (int)Math.Round(b));
        }

        public static string FitHex(string hex, Color background)
        {
            return ToHex(Fit(Hex(hex), background));
        }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }
}
