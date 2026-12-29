using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Visionright
{
    // Visionright's visual language: black field, white type, hairline rules, one pure-red accent, square corners
    // and tracked uppercase Bahnschrift. High Contrast themes fall back to system colours.
    internal static class ConsoleStyle
    {
        internal const string Display = "Bahnschrift SemiBold", Light = "Bahnschrift Light", Condensed = "Bahnschrift SemiBold Condensed",
            Body = "Segoe UI Variable Text", Mono = "Cascadia Mono";
        [ThreadStatic] private static float scale;
        internal static float Scale { get { return scale == 0 ? 1f : scale; } set { scale = value; } }
        [ThreadStatic] private static Dictionary<string, Font> fonts;
        [ThreadStatic] private static StringFormat typographic;

        internal static bool HighContrast { get { return SystemInformation.HighContrast; } }
        private static Color Tone(int r, int g, int b, Color accessible) { return HighContrast ? accessible : Color.FromArgb(r, g, b); }

        internal static Color Shell { get { return Tone(0, 0, 0, SystemColors.Window); } }
        internal static Color Surface { get { return Tone(7, 7, 7, SystemColors.Window); } }
        internal static Color Raised { get { return Tone(22, 22, 22, SystemColors.Control); } }
        internal static Color Hairline { get { return Tone(30, 30, 30, SystemColors.WindowFrame); } }
        internal static Color Edge { get { return Tone(48, 48, 48, SystemColors.WindowFrame); } }
        internal static Color EdgeHover { get { return Tone(92, 92, 92, SystemColors.Highlight); } }
        internal static Color Text { get { return Tone(255, 255, 255, SystemColors.WindowText); } }
        internal static Color Muted { get { return Tone(153, 153, 153, SystemColors.WindowText); } }
        internal static Color Dim { get { return Tone(102, 102, 102, SystemColors.GrayText); } }
        internal static Color Accent { get { return Tone(255, 0, 0, SystemColors.Highlight); } }
        internal static Color AccentHover { get { return Tone(255, 56, 56, SystemColors.Highlight); } }
        internal static Color AccentText { get { return Tone(0, 0, 0, SystemColors.HighlightText); } }
        internal static Color Cold { get { return Tone(12, 22, 32, SystemColors.Window); } }

        internal static int Px(float value) { return (int)Math.Round(value * Scale); }

        // Each studio caches fonts for its own UI thread.
        internal static Font Font(string family, float pixels)
        {
            float size = (float)Math.Round(Math.Max(6, pixels * Scale), 1);
            string key = family + "|" + size.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (fonts == null) fonts = new Dictionary<string, Font>();
            Font font;
            if (fonts.TryGetValue(key, out font)) return font;
            font = Create(family, size);
            fonts[key] = font;
            return font;
        }

        // A new unscaled font the caller disposes; safe on any thread. Missing families fall back to Segoe UI.
        internal static Font Create(string family, float pixels)
        {
            var font = new Font(family, pixels, GraphicsUnit.Pixel);
            if (String.Equals(font.Name, family, StringComparison.OrdinalIgnoreCase)) return font;
            font.Dispose();
            string fallback = family == Mono ? "Consolas" : family == Light ? "Segoe UI Light" : family == Body ? "Segoe UI" : "Segoe UI Semibold";
            return new Font(fallback, pixels, GraphicsUnit.Pixel);
        }

        private static StringFormat Typographic
        {
            get
            {
                if (typographic == null)
                {
                    typographic = (StringFormat)StringFormat.GenericTypographic.Clone();
                    typographic.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                }
                return typographic;
            }
        }

        internal static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.PixelOffsetMode = PixelOffsetMode.Half;
        }

        // Letter-spaced capitals; tracking is a fraction of the font size (0.12 = 12%).
        internal static SizeF Tracked(Graphics g, string text, Font font, Color color, float x, float y, float tracking, bool draw)
        {
            float spacing = font.Size * tracking, cursor = x;
            using (var brush = draw ? new SolidBrush(color) : null)
                for (int index = 0; index < text.Length; index++)
                {
                    string glyph = text[index].ToString();
                    if (draw) g.DrawString(glyph, font, brush, cursor, y, Typographic);
                    cursor += g.MeasureString(glyph, font, PointF.Empty, Typographic).Width + (index < text.Length - 1 ? spacing : 0);
                }
            return new SizeF(cursor - x, font.Size * 1.2f);
        }

        internal static float TrackedWidth(Graphics g, string text, Font font, float tracking)
        {
            return Tracked(g, text, font, Color.Empty, 0, 0, tracking, false).Width;
        }

        // Draws tracked capitals vertically centred on a line, the way every HUD label here is set.
        internal static float Label(Graphics g, string text, Font font, Color color, float x, float middle, float tracking)
        {
            return Tracked(g, text, font, color, x, middle - font.Size * 0.62f, tracking, true).Width;
        }

        internal static void Brackets(Graphics g, RectangleF r, float length, float thickness, Color color)
        {
            using (var brush = new SolidBrush(color))
            {
                g.FillRectangle(brush, r.Left, r.Top, length, thickness);
                g.FillRectangle(brush, r.Left, r.Top, thickness, length);
                g.FillRectangle(brush, r.Right - length, r.Top, length, thickness);
                g.FillRectangle(brush, r.Right - thickness, r.Top, thickness, length);
                g.FillRectangle(brush, r.Left, r.Bottom - thickness, length, thickness);
                g.FillRectangle(brush, r.Left, r.Bottom - length, thickness, length);
                g.FillRectangle(brush, r.Right - length, r.Bottom - thickness, length, thickness);
                g.FillRectangle(brush, r.Right - thickness, r.Bottom - length, thickness, length);
            }
        }

        // Hairline rule with short white end caps.
        internal static void Divider(Graphics g, float left, float right, float y)
        {
            using (var line = new SolidBrush(Hairline)) g.FillRectangle(line, left, y, right - left, Math.Max(1, Px(1)));
            using (var cap = new SolidBrush(Muted))
            {
                g.FillRectangle(cap, left, y, Px(8), Math.Max(1, Px(1)));
                g.FillRectangle(cap, right - Px(8), y, Px(8), Math.Max(1, Px(1)));
            }
        }

        internal static void Frame(Graphics g, Rectangle r, Color color)
        {
            using (var pen = new Pen(color)) g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        // The Visionright mark: an 8:3 panel outline with a live scan bar.
        internal static void Mark(Graphics g, Rectangle r)
        {
            using (var red = new SolidBrush(Accent))
            using (var black = new SolidBrush(Shell))
            using (var white = new SolidBrush(Text))
            {
                g.FillRectangle(red, r);
                int t = Math.Max(2, r.Width / 9);
                var inner = new Rectangle(r.X + t, r.Y + r.Height / 2 - (r.Width - 2 * t) * 3 / 16, r.Width - 2 * t, (r.Width - 2 * t) * 3 / 8);
                g.FillRectangle(black, inner);
                g.FillRectangle(white, inner.X + t, inner.Y + inner.Height / 2 - Math.Max(1, t / 2), inner.Width / 2, Math.Max(2, t));
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int bytes);

        // Dark title bar; on Windows 11 the caption is also painted black with a hairline border to match the app.
        internal static void TitleBar(IntPtr handle)
        {
            int dark = HighContrast ? 0 : 1;
            DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
            if (HighContrast) return;
            int caption = 0x000000, border = 0x262626, text = 0xFFFFFF;
            DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
            DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
            DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));
        }

        // Shown in the preview before the first frame. Original artwork only; drawn at panel resolution on any thread.
        internal static Bitmap IdleFrame()
        {
            var image = new Bitmap(FrameCodec.Width, FrameCodec.Height);
            Color red = Color.FromArgb(255, 0, 0), muted = Color.FromArgb(153, 153, 153);
            using (Graphics g = Graphics.FromImage(image))
            using (Font caption = Create(Display, 17))
            using (Font title = Create(Display, 112))
            using (Font size = Create(Light, 46))
            using (var accent = new SolidBrush(red))
            using (var tick = new SolidBrush(Color.FromArgb(60, 60, 60)))
            {
                Prepare(g);
                g.Clear(Color.Black);
                Glow(g, new Rectangle(560, -220, 980, 800));
                var frame = new Rectangle(24, 24, 1232, 432);
                Frame(g, frame, Color.FromArgb(28, 28, 28));
                Brackets(g, frame, 26, 3, red);
                for (int x = 64; x < 1216; x += 32) g.FillRectangle(tick, x, 438, 1, x % 128 == 0 ? 12 : 6);
                Label(g, "TROFEO VISION   /   6.86\u2033   /   USB 0416:5302", caption, muted, 62, 76, 0.16f);
                Label(g, "8:3", caption, Color.FromArgb(102, 102, 102), 1176, 76, 0.16f);
                g.FillRectangle(accent, 62, 138, 72, 6);
                Tracked(g, "VISIONRIGHT", title, Color.White, 54, 162, 0.06f, true);
                Label(g, "1280 \u00D7 480", size, muted, 60, 334, 0.08f);
                g.FillRectangle(accent, 62, 393, 10, 10);
                Label(g, "READY   /   PRESS START STREAMING", caption, Color.White, 86, 398, 0.16f);
            }
            return image;
        }
        // Cold blue haze behind hero content, echoing a dark cinematic backdrop.
        internal static void Glow(Graphics g, Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0) return;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(area);
                using (var brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Color.FromArgb(150, 24, 44, 62);
                    brush.SurroundColors = new[] { Color.FromArgb(0, 0, 0, 0) };
                    SmoothingMode mode = g.SmoothingMode;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillPath(brush, path);
                    g.SmoothingMode = mode;
                }
            }
        }
    }
}
