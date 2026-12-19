using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void ClockMinuteGlass(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            RectangleF art = sc.Tall ? new RectangleF(18, 16, w - 36, h * .385f)
                : new RectangleF(18, 12, w * .35f - 18, h - 24);
            GlassCabinet(sc, art);
            float x = sc.Tall ? 26 : art.Right + 26;
            float y = sc.Tall ? art.Bottom + 23 : 17;
            float width = w - x - 26;
            Tracked(g, "CHAMBER 02", x, y + 2, 14, s.Secondary, Thin, FontStyle.Bold, 3.4f, StringAlignment.Near);
            float titleH = sc.Tall ? 62 : 49;
            FittedLabel(g, sc.Title, new RectangleF(x, y + 23, width, titleH), 40, s.Ink, Semibold, FontStyle.Regular);
            y += titleH + 27;
            Line(g, s.Rule, 1, x, y, x + width, y);
            float clockH = sc.Tall ? 140 : 125, secW = sc.Tall ? 67 : 100;
            TubeTime(g, sc.Time.ToString("HH:mm", Inv), new RectangleF(x, y + 3, width - secW - 12, clockH - 5), s);
            float sx = x + width - secW, sy = y + clockH / 2;
            Line(g, s.Rule, 1, sx, sy - 29, sx, sy + 28);
            TubeTime(g, sc.Time.ToString("ss", Inv), new RectangleF(sx + 8, sy - 36, secW - 12, 49), s);
            Center(g, "SEC", new RectangleF(sx, sy + 17, secW, 21), 13, s.Label, "Consolas", FontStyle.Bold);
            y += clockH;
            FittedLabel(g, sc.Time.ToString("dddd, d MMMM yyyy", Inv), new RectangleF(x, y, width, 35), 24,
                s.Secondary, Semibold, FontStyle.Regular);
            y += sc.Tall ? 67 : 44;
            Tracked(g, "INSTRUMENTS", x, y, 13, s.Label, Thin, FontStyle.Bold, 1.8f, StringAlignment.Near);
            Write(g, sc.Blocks, x + width, y, 14, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            y += 25;
            ClockReadings(sc, new RectangleF(x, y, width, h - y - 20), sc.Tall ? 2 : sc.Count > 6 ? 4 : 3);
        }

        private static void GlassCabinet(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float scale = Math.Min(r.Width, r.Height) / 360;
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(r.X + (r.Width - 360 * scale) / 2, r.Y + (r.Height - 360 * scale) / 2);
                g.ScaleTransform(scale, scale);
                using (var arch = new GraphicsPath())
                {
                    arch.AddArc(12, 6, 336, 204, 180, 180);
                    arch.AddLine(348, 108, 348, 347);
                    arch.AddLine(348, 347, 12, 347);
                    arch.CloseFigure();
                    using (var body = new SolidBrush(s.Panel)) g.FillPath(body, arch);
                    using (var rim = new Pen(Fade(s.Secondary, 160), 1.5f)) g.DrawPath(rim, arch);
                }
                using (var ray = new Pen(Fade(s.Secondary, 46), 1))
                {
                    g.DrawArc(ray, 24, 18, 312, 196, 180, 180);
                    for (int i = 0; i <= 24; i++)
                    {
                        float angle = 189 + i * 162f / 24;
                        PointF a = Polar(180, 176, i % 3 == 0 ? 117 : 128, angle);
                        PointF b = Polar(180, 176, 139, angle);
                        g.DrawLine(ray, a, b);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float cx = 180 + side * 95;
                    Line(g, s.Rule, 4, cx, 80, cx, 274);
                    Line(g, s.Secondary, 1, cx - 1, 84, cx - 1, 270);
                    Dot(g, s.Primary, cx, 177, 4);
                    Shape(g, Fade(s.Secondary, 150), new PointF(cx, 136), new PointF(cx + 4, 146),
                        new PointF(cx, 156), new PointF(cx - 4, 146));
                    Shape(g, Fade(s.Secondary, 150), new PointF(cx, 198), new PointF(cx + 4, 208),
                        new PointF(cx, 218), new PointF(cx - 4, 208));
                }
                using (var glass = new GraphicsPath())
                {
                    glass.AddBezier(106, 78, 107, 131, 137, 144, 170, 169);
                    glass.AddBezier(170, 169, 178, 175, 178, 180, 170, 186);
                    glass.AddBezier(170, 186, 138, 210, 107, 223, 106, 274);
                    glass.AddLine(106, 274, 254, 274);
                    glass.AddBezier(254, 274, 253, 223, 222, 210, 190, 186);
                    glass.AddBezier(190, 186, 182, 180, 182, 175, 190, 169);
                    glass.AddBezier(190, 169, 223, 144, 253, 131, 254, 78);
                    glass.CloseFigure();
                    using (var glaze = new LinearGradientBrush(new RectangleF(104, 78, 152, 198),
                        Hex(0x356471), Hex(0x1A3945), 18)) g.FillPath(glaze, glass);
                    float elapsed = sc.Time.Second / 60f;
                    float surface = 174 - 93 * (float)Math.Sqrt(1 - elapsed);
                    GraphicsState mask = g.Save();
                    try
                    {
                        g.SetClip(glass, CombineMode.Intersect);
                        Fill(g, new RectangleF(104, surface, 152, 177 - surface), Hex(0xE16286));
                        Line(g, s.Primary, 3, 104, surface, 256, surface);
                        float pile = 273 - 76 * elapsed;
                        Shape(g, s.Primary, new PointF(104, 274 - elapsed * 37), new PointF(180, pile),
                            new PointF(256, 274 - elapsed * 37), new PointF(256, 276), new PointF(104, 276));
                        Shape(g, Hex(0xDB5C80), new PointF(180, pile), new PointF(256, 274 - elapsed * 37),
                            new PointF(256, 276), new PointF(166, 276));
                        for (int i = 0; i < 13; i++)
                        {
                            float k = Loop(sc.Phase, 7, i / 13f), drop = k * k;
                            float spread = Math.Min(1, k * 5) * ((i % 3) - 1) * 1.8f;
                            float fade = Math.Min(1, Math.Min(k, 1 - k) * 12);
                            Dot(g, Fade(s.Primary, (int)(fade * 215)), 180 + spread, 176 + (pile - 176) * drop, .95f + k * .55f);
                        }
                    }
                    finally { g.Restore(mask); }
                    using (var edge = new Pen(s.Secondary, 2)) g.DrawPath(edge, glass);
                    // The section leader terminates at the same sand surface that the readout describes.
                    using (var leader = new Pen(s.Primary, 1))
                        g.DrawLines(leader, new[] { new PointF(180, surface), new PointF(244, surface), new PointF(264, surface - 14), new PointF(279, surface - 14) });
                    Dot(g, s.Primary, 180, surface, 2);
                    FittedLabel(g, (60 - sc.Time.Second).ToString("00", Inv) + " s", new RectangleF(281, surface - 27, 46, 20), 15,
                        s.Ink, Condensed, FontStyle.Bold);
                    FittedLabel(g, "LEFT", new RectangleF(282, surface - 10, 43, 12), 9, s.Label, "Consolas", FontStyle.Regular);
                    using (var glint = new Pen(Fade(s.Ink, 170), 2.2f))
                    {
                        g.DrawBezier(glint, 115, 88, 116, 103, 121, 114, 130, 124);
                        g.DrawBezier(glint, 246, 263, 245, 248, 239, 235, 232, 226);
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    float rail = i == 0 ? 73 : 275;
                    FillRound(g, new RectangleF(78, rail - 3, 204, 9), 4, s.Secondary);
                    Line(g, s.Ink, 1.5f, 87, rail - 2, 273, rail - 2);
                }
                Center(g, "SAND REGISTER", new RectangleF(56, 287, 248, 25), 13, s.Label, "Consolas", FontStyle.Bold);
                for (int i = 0; i < 60; i++)
                {
                    float x = 45 + i * 270f / 59;
                    Line(g, i == sc.Time.Second ? s.Ink : i < sc.Time.Second ? s.Primary : s.Rule, 3, x, 322,
                        x, i == sc.Time.Second ? 306 : i % 5 == 0 ? 311 : 316);
                }
            }
            finally { g.Restore(state); }
        }
    }
}
