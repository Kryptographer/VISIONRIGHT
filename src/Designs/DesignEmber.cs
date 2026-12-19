using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static Color Heat(Skin s, float v)
        {
            if (v < 0) return s.Rule;
            return v < .5f ? Mix(Hex(0x5A1A08), s.Primary, v * 2) : Mix(s.Primary, s.Secondary, (v - .5f) * 2);
        }

        // Forge: rising sparks, an info sidebar and one molten crucible per block with a heat-history strip.
        private static void Ember(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            var glow = new RectangleF(0, h * .4f, w, h * .6f);
            using (var brush = new LinearGradientBrush(RectangleF.Inflate(glow, 0, 1), Color.Transparent, Fade(s.Primary, 64), LinearGradientMode.Vertical))
                g.FillRectangle(brush, glow);
            for (int i = 0; i < 48; i++)
            {
                int speed = 1 + (int)(Hash(i, 4, 13) * 2);
                float t = Loop(p, speed, Hash(i, 5, 13));
                float x = Hash(i, 6, 13) * w + 16 * (float)Math.Sin(2 * Math.PI * (2 * t + Hash(i, 7, 13)));
                Dot(g, Fade(Mix(s.Secondary, s.Primary, Hash(i, 9, 13)), (int)(230 * (1 - t))), x, h - t * h * .95f, 1 + Hash(i, 8, 13) * 2);
            }

            RectangleF info = sc.Tall ? new RectangleF(18, 18, w - 36, 232) : new RectangleF(18, 18, 300, h - 36);
            FillRound(g, info, 18, Fade(s.Panel, 230));
            StrokeRound(g, info, 18, s.Rule, 1.5f);
            float x0 = info.X + 20, y = info.Y + 18;
            Write(g, "HEAT MAP  /  LIVE LOAD", x0, y, 11, s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Near);
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, "Segoe UI Black,Arial Black", FontStyle.Regular, 30, 14, info.Width - 40);
            Write(g, title, x0 - 2, y + 18 + (30 - size) * .5f, size, s.Ink, "Segoe UI Black,Arial Black", FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Clock, x0 - 3, y + 64, 56, s.Ink, "Bahnschrift Light,Bahnschrift,Segoe UI Light", FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Date + "  /  " + sc.Blocks, x0, y + 136, 13, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
            Meter hot = null;
            foreach (Meter m in sc.M) if (m.Ready && (hot == null || m.Level > hot.Level)) hot = m;
            float hx = sc.Tall ? info.X + info.Width * .58f : x0, hy = sc.Tall ? info.Y + 82 : info.Bottom - 120;
            float hw = sc.Tall ? info.Right - 20 - hx : info.Width - 40;
            if (!sc.Tall)
            {
                float my = info.Y + 186, mb = hy - 22;
                Write(g, "LAST 60 S", x0, my, 10, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                my += 18;
                float rowH = Math.Min(18, (mb - my) / Math.Max(1, sc.Count)), cellW = (hw - 70) / 20;
                for (int i = 0; i < sc.Count && rowH >= 6; i++)
                {
                    float ry = my + i * rowH;
                    Write(g, sc.M[i].Short, x0, ry + (rowH - 13) / 2, 9, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
                    float[] heat = Buckets(sc.M[i], 20);
                    for (int k = 0; k < 20; k++)
                        Fill(g, new RectangleF(x0 + 70 + k * cellW, ry + 2, cellW - 1.5f, rowH - 4), Heat(s, heat[k]));
                }
            }
            Line(g, s.Rule, 1, hx, hy - 10, hx + hw, hy - 10);
            Write(g, "HOTTEST BLOCK", hx, hy, 11, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
            if (hot != null)
            {
                string name = hot.Name;
                float ns = Fit(g, ref name, Semibold, FontStyle.Regular, 15, 10, hw);
                Write(g, name, hx, hy + 18, ns, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                Readout(g, hot, new RectangleF(hx, hy + 40, hw, 40), 41, hot.High ? s.Secondary : s.Primary, s.Ink, Numeral);
                var bar = new RectangleF(hx, hy + 88, hw, 6);
                FillRound(g, bar, 3, s.Rule);
                FillRound(g, new RectangleF(bar.X, bar.Y, Math.Max(6, bar.Width * hot.Level), 6), 3, Heat(s, hot.Level));
            }
            else Write(g, "WAITING FOR HEAT", hx, hy + 22, 15, s.Label, Semibold, FontStyle.Regular, StringAlignment.Near);

            var area = sc.Tall ? RectangleF.FromLTRB(18, info.Bottom + 18, w - 18, h - 18) : RectangleF.FromLTRB(info.Right + 24, 18, w - 18, h - 18);
            int columns = sc.Tall && sc.Count > 3 ? (sc.Count + 1) / 2 : sc.Count;
            RectangleF[] cells = Cells(area, sc.Count, columns, 16);
            for (int i = 0; i < sc.Count; i++) Crucible(sc, sc.M[i], cells[i], i);
        }

        private static void Crucible(Scene sc, Meter m, RectangleF r, int index)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            if (r.Width < 50 || r.Height < 140) return;
            float head = Math.Min(84, r.Height * .20f);
            FittedLabel(g, m.Ready ? m.Value : m.State, new RectangleF(r.X, r.Y, r.Width, head * .68f),
                54, m.High ? s.Secondary : m.Ready ? s.Ink : s.Label, Numeral, FontStyle.Bold, StringAlignment.Center);
            FittedLabel(g, m.Ready ? m.Unit : "", new RectangleF(r.X, r.Y + head * .66f, r.Width, head * .32f),
                20, s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Center);
            float tw = Math.Min(86, r.Width * .5f), top = r.Y + head + 6, bottom = r.Bottom - 54;
            if (bottom - top < 40) return;
            var tube = new RectangleF(r.X + (r.Width - tw) / 2, top, tw, bottom - top);
            float radius = tw / 2;
            if (m.High)
                using (var path = Rounded(RectangleF.Inflate(tube, 10, 10), radius + 10))
                using (var brush = new PathGradientBrush(path) { CenterColor = Fade(s.Primary, (int)(60 + 60 * Pulse(p, 4, 0))), SurroundColors = new[] { Color.Transparent } })
                    g.FillPath(brush, path);
            FillRound(g, tube, radius, Hex(0x1A0A06));
            var inner = RectangleF.Inflate(tube, -5, -5);
            GraphicsState state = g.Save();
            try
            {
                using (var clip = Rounded(inner, radius - 5)) g.SetClip(clip, CombineMode.Intersect);
                if (m.Ready && m.Level > 0)
                {
                    float level = Math.Max(.02f, m.Level), surface = inner.Bottom - level * inner.Height;
                    var pts = new PointF[26];
                    for (int i = 0; i < 24; i++)
                    {
                        float u = i / 23f;
                        pts[i] = new PointF(inner.X + u * inner.Width, surface + 3.5f * (float)Math.Sin(2 * Math.PI * (u * 1.5 + 2 * p + index * .2)));
                    }
                    pts[24] = new PointF(inner.Right, inner.Bottom + 1);
                    pts[25] = new PointF(inner.X, inner.Bottom + 1);
                    var span = RectangleF.FromLTRB(inner.X, surface - 6, inner.Right, inner.Bottom + 2);
                    using (var brush = new LinearGradientBrush(span, s.Secondary, Hex(0x8A1C05), LinearGradientMode.Vertical))
                    {
                        brush.InterpolationColors = new ColorBlend { Colors = new[] { s.Secondary, s.Primary, Hex(0x8A1C05) }, Positions = new[] { 0f, .35f, 1f } };
                        g.FillPolygon(brush, pts);
                    }
                    float depth = inner.Bottom - surface;
                    if (depth > 14)
                        for (int k = 0; k < 6; k++)
                        {
                            float t = Loop(p, 1 + k % 2, Hash(k, index, 21));
                            float bx = inner.X + inner.Width * (.2f + .6f * Hash(k, index, 22)), by = inner.Bottom - 4 - t * (depth - 8);
                            using (var pen = new Pen(Fade(s.Secondary, (int)(200 * (1 - t))), 1.2f))
                            {
                                float br = 1.5f + 2.5f * Hash(k, index, 23);
                                g.DrawEllipse(pen, bx - br, by - br, br * 2, br * 2);
                            }
                        }
                }
            }
            finally { g.Restore(state); }
            StrokeRound(g, tube, radius, s.Rule, 2);
            Line(g, Fade(Color.White, 30), 3, tube.X + tw * .26f, tube.Y + radius, tube.X + tw * .26f, tube.Bottom - radius);
            if (m.Ready && !IsLive(sc.Codes[index]))
            {
                float py = inner.Bottom - inner.Height * m.Peak;
                Shape(g, s.Secondary, new PointF(tube.X - 3, py), new PointF(tube.X - 13, py - 6), new PointF(tube.X - 13, py + 6));
            }
            using (var pen = new Pen(s.Label, 1.6f))
                for (int k = 0; k <= 10; k++)
                {
                    float ty = inner.Bottom - inner.Height * k / 10;
                    g.DrawLine(pen, tube.Right + 5, ty, tube.Right + (k % 5 == 0 ? 14 : 9), ty);
                }
            float[] buckets = Buckets(m, 20);
            float sw = Math.Min(r.Width - 8, 180), sx = r.X + (r.Width - sw) / 2, cell = sw / 20;
            for (int k = 0; k < 20; k++)
                Fill(g, new RectangleF(sx + k * cell, bottom + 10, cell - 1.5f, 10), Heat(s, buckets[k]));
            FittedLabel(g, m.Short, new RectangleF(r.X, bottom + 25, r.Width, 27), 21, s.Ink, Semibold, FontStyle.Bold, StringAlignment.Center);
        }
    }
}
