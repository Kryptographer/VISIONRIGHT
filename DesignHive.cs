using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string Heavy = "Segoe UI Black,Arial Black";

        // Honeycomb: a shimmering hex lattice, a zigzag of large honey-filled cells and an active-cell counter.
        private static void Hive(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            HiveLattice(sc);
            for (int i = 0; i < 7; i++)
            {
                float t = Loop(p, 1, Hash(i, 1, 41));
                float x = sc.Tall ? w * (.15f + .7f * Hash(i, 2, 41)) + 30 * (float)Math.Sin(2 * Math.PI * (3 * t)) : t * (w + 40) - 20;
                float y = sc.Tall ? t * (h + 40) - 20 : h * (.2f + .6f * Hash(i, 2, 41)) + 18 * (float)Math.Sin(2 * Math.PI * (3 * t + i * .3));
                Dot(g, Fade(s.Primary, 60), x, y, 6);
                Dot(g, s.Primary, x, y, 2.4f);
            }

            float top = HiveHeader(sc), bottom = h - 46;
            int n = sc.Count;
            const float gap = 14;
            float sq3 = (float)Math.Sqrt(3);
            var area = RectangleF.FromLTRB(20, top + 6, w - 20, bottom - 6);
            if (!sc.Tall)
            {
                float r = Math.Min(Math.Min((area.Width - (n - 1) * gap) / (2 + 1.5f * (n - 1)), area.Height / (sq3 * (n > 1 ? 1.5f : 1))), 190);
                float span = 2 * r + (n - 1) * (1.5f * r + gap), x0 = area.X + (area.Width - span) / 2 + r, cy = area.Y + area.Height / 2;
                float shift = n > 1 ? (sq3 * r + gap) / 4 : 0;
                for (int i = 0; i < n; i++) Comb(sc, sc.M[i], x0 + i * (1.5f * r + gap), cy + (i % 2 == 0 ? -shift : shift), r, true, i);
            }
            else
            {
                float r = Math.Min(Math.Min((area.Height - (n - 1) * gap) / (2 + 1.5f * (n - 1)), (area.Width - gap) / (2 * sq3)), 190);
                float span = 2 * r + (n - 1) * (1.5f * r + gap), y0 = area.Y + (area.Height - span) / 2 + r, cx = area.X + area.Width / 2;
                float shift = n > 1 ? (sq3 * r + gap) / 4 : 0;
                for (int i = 0; i < n; i++) Comb(sc, sc.M[i], cx + (i % 2 == 0 ? -shift : shift), y0 + i * (1.5f * r + gap), r, false, i);
            }

            int active = 0;
            foreach (Meter m in sc.M) if (m.Ready) active++;
            Line(g, s.Rule, 1, 20, bottom, w - 20, bottom);
            float fy = bottom + 12;
            float used = Write(g, "ACTIVE CELLS  " + active.ToString("00", Inv) + " / " + n.ToString("00", Inv), 20, fy, 12, s.Label, "Consolas",
                FontStyle.Bold, StringAlignment.Near);
            for (int i = 0; i < n; i++)
                using (var pip = Hexagon(20 + used + 18 + i * 20, fy + 8, 7, false))
                using (var brush = new SolidBrush(sc.M[i].Ready ? (sc.M[i].High ? s.Secondary : s.Primary) : s.Rule))
                    g.FillPath(brush, pip);
            if (!sc.Tall || w > 420)
                Write(g, sc.Date + (sc.Live ? "  /  FORAGING" : "  /  DORMANT"), w - 20, fy, 12, sc.Live ? s.Secondary : s.Label, "Consolas",
                    FontStyle.Bold, StringAlignment.Far);
        }

        private static void HiveLattice(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            const float r = 24;
            float rowH = (float)Math.Sqrt(3) * r;
            using (var lattice = new GraphicsPath())
            {
                int cols = (int)(sc.W / (1.5f * r)) + 2, rows = (int)(sc.H / rowH) + 2;
                for (int c = 0; c < cols; c++)
                    for (int row = 0; row < rows; row++)
                    {
                        float cx = c * 1.5f * r, cy = row * rowH + (c % 2 == 0 ? 0 : rowH / 2);
                        PointF[] pts = HexPoints(cx, cy, r - 1.5f);
                        lattice.AddPolygon(pts);
                        float hash = Hash(c, row, 43);
                        if (hash > .9f)
                        {
                            int alpha = (int)(8 + 44 * Pulse(sc.Phase, 1 + (int)(Hash(c, row, 44) * 3), hash * 7));
                            using (var cell = new GraphicsPath())
                            using (var brush = new SolidBrush(Fade(s.Primary, alpha)))
                            {
                                cell.AddPolygon(pts);
                                g.FillPath(brush, cell);
                            }
                        }
                    }
                using (var pen = new Pen(Fade(s.Rule, 150), 1.2f)) g.DrawPath(pen, lattice);
            }
        }

        private static float HiveHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            using (var emblem = Hexagon(46, 44, 26, false))
            using (var brush = new SolidBrush(s.Primary)) g.FillPath(brush, emblem);
            using (var inner = Hexagon(46, 44, 14, false))
            using (var brush = new SolidBrush(s.Background)) g.FillPath(brush, inner);
            Dot(g, sc.Live ? Fade(s.Primary, (int)(120 + 135 * Pulse(sc.Phase, 2, 0))) : s.Rule, 46, 44, 5);
            Write(g, "COLONY STATUS", 84, 16, 11, s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Near);
            string title = sc.Title.ToUpperInvariant();
            float room = sc.Tall ? w - 104 : w - 104 - 250;
            float size = Fit(g, ref title, Heavy, FontStyle.Regular, 28, 13, room);
            Write(g, title, 82, 30 + (28 - size) * .5f, size, s.Ink, Heavy, FontStyle.Regular, StringAlignment.Near);
            if (sc.Tall)
            {
                Write(g, sc.Clock, 22, 84, 46, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
                Write(g, sc.Date, w - 22, 92, 12, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
                Write(g, sc.Blocks, w - 22, 112, 12, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Far);
                Line(g, s.Rule, 1, 20, 148, w - 20, 148);
                return 150;
            }
            Write(g, sc.Clock, w - 20, 10, 44, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
            Write(g, sc.Blocks, w - 20, 64, 11, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Far);
            return 80;
        }

        private static void Comb(Scene sc, Meter m, float cx, float cy, float r, bool flat, int index)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase, half = flat ? r * (float)Math.Sqrt(3) / 2 : r;
            if (m.High)
                using (var glow = Hexagon(cx, cy, r + 9, flat))
                using (var pen = new Pen(Fade(s.Primary, (int)(70 + 140 * Pulse(p, 4, 0))), 5)) g.DrawPath(pen, glow);
            using (var body = Hexagon(cx, cy, r, flat))
            {
                using (var brush = new SolidBrush(Fade(s.Panel, 236))) g.FillPath(brush, body);
                if (m.Ready)
                {
                    GraphicsState state = g.Save();
                    try
                    {
                        g.SetClip(body, CombineMode.Intersect);
                        float level = Math.Max(.03f, m.Level), surface = cy + half - level * 2 * half;
                        var pts = new PointF[28];
                        for (int i = 0; i < 26; i++)
                        {
                            float u = i / 25f;
                            pts[i] = new PointF(cx - r + u * 2 * r, surface + r * .035f * (float)Math.Sin(2 * Math.PI * (u * 1.4 + 2 * p + index * .17)));
                        }
                        pts[26] = new PointF(cx + r, cy + half + 2);
                        pts[27] = new PointF(cx - r, cy + half + 2);
                        var span = RectangleF.FromLTRB(cx - r, surface - r * .05f, cx + r, cy + half + 3);
                        using (var brush = new LinearGradientBrush(span, Fade(s.Primary, 190), Fade(Hex(0x8A5A00), 220), LinearGradientMode.Vertical))
                            g.FillPolygon(brush, pts);
                        using (var pen = new Pen(Fade(Hex(0xFFF0B0), 150), 1.5f)) g.DrawLines(pen, SubArray(pts, 26));
                        using (var cells = new GraphicsPath())
                        {
                            float cr = Math.Max(6, r * .12f), ch = cr * (float)Math.Sqrt(3);
                            for (float x = cx - r; x < cx + r + cr; x += cr * 1.5f)
                            {
                                int col = (int)Math.Round((x - cx + r) / (cr * 1.5f));
                                for (float y = surface + (col % 2 == 0 ? 0 : ch / 2); y < cy + half + ch; y += ch)
                                    cells.AddPolygon(HexPoints(x, y, cr - 1));
                            }
                            using (var pen = new Pen(Fade(Hex(0x3A2400), 70), 1)) g.DrawPath(pen, cells);
                        }
                    }
                    finally { g.Restore(state); }
                }
                using (var pen = new Pen(m.Ready ? s.Primary : s.Rule, m.Ready ? 2.5f : 1.5f))
                {
                    if (!m.Ready) pen.DashStyle = DashStyle.Dash;
                    g.DrawPath(pen, body);
                }
            }

            float inner = flat ? r * .62f : r * .76f;
            string name = m.Name.ToUpperInvariant();
            float ns = Fit(g, ref name, Semibold, FontStyle.Regular, Math.Max(10, Math.Min(15, r * .11f)), 8, inner * 2);
            Shadowed(g, name, new RectangleF(cx - inner, cy - r * .56f, inner * 2, ns * 1.6f), ns, s.Ink, Semibold, 1);
            float vs = Math.Max(14, r * .36f);
            string value = m.Value;
            vs = Fit(g, ref value, Heavy, FontStyle.Regular, vs, 10, inner * 1.9f);
            Shadowed(g, value, new RectangleF(cx - inner, cy - r * .36f, inner * 2, vs * 1.45f), vs, m.Ready ? s.Ink : s.Label, Heavy, 2);
            string unit = m.Ready ? m.Unit : m.Detail.ToUpperInvariant();
            if (unit.Length == 0) unit = "COUNT";
            float us = Math.Max(9, Math.Min(14, r * .1f));
            Shadowed(g, unit, new RectangleF(cx - inner, cy + r * .12f, inner * 2, us * 1.6f), us, m.High ? s.Secondary : s.Ink, "Consolas", 1);
            var plot = new RectangleF(cx - inner * .82f, cy + r * .32f, inner * 1.64f, r * .24f);
            PointF head;
            if (plot.Height >= 8 && Spark(g, m, plot, Fade(s.Ink, 220), 1.6f, Color.Transparent, out head)) Dot(g, s.Ink, head.X, head.Y, 2.5f);

            PointF corner = Polar(cx, cy, r, flat ? 240 : 210);
            float br = Math.Max(13, r * .15f);
            using (var badge = Hexagon(corner.X, corner.Y, br, flat))
            {
                using (var brush = new SolidBrush(m.Ready ? s.Primary : s.Rule)) g.FillPath(brush, badge);
                using (var pen = new Pen(s.Background, 2)) g.DrawPath(pen, badge);
            }
            Center(g, m.Tag, new RectangleF(corner.X - br, corner.Y - br, br * 2, br * 2), br * .72f, s.Background, "Consolas", FontStyle.Bold);
        }

        private static void Shadowed(Graphics g, string text, RectangleF r, float px, Color color, string families, float offset)
        {
            Center(g, text, new RectangleF(r.X + offset, r.Y + offset, r.Width, r.Height), px, Fade(Color.Black, 170), families, FontStyle.Regular);
            Center(g, text, r, px, color, families, FontStyle.Regular);
        }

        private static PointF[] HexPoints(float cx, float cy, float r)
        {
            var pts = new PointF[6];
            for (int k = 0; k < 6; k++) pts[k] = Polar(cx, cy, r, k * 60);
            return pts;
        }

        private static PointF[] SubArray(PointF[] source, int count)
        {
            var result = new PointF[count];
            Array.Copy(source, result, count);
            return result;
        }
    }
}
