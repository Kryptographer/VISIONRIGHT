using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void NoirCity(Scene sc, RectangleF area)
        {
            Graphics g = sc.G; float w = area.Width, h = area.Height;
            using (var sky = new LinearGradientBrush(area, Hex(0x11182B), Hex(0x93724D), 85)) g.FillRectangle(sky, area);
            float mx = w * .68f, my = h * .26f, rad = Math.Min(w, h) * .23f;
            Halo(g, new RectangleF(mx - 1.6f * rad, my - 1.6f * rad, 3.2f * rad, 3.2f * rad), Hex(0xFFC76E, 120));
            Dot(g, Hex(0xFFD99D), mx, my, rad);
            for (int layer = 0; layer < 3; layer++)
            {
                int count = 25 - 6 * layer; float step = w / count, baseY = h * (.90f + .05f * layer);
                Color wall = Hex(layer == 0 ? 0x685E62 : layer == 1 ? 0x3C3B4B : 0x141A29);
                for (int i = 0; i < count; i++)
                {
                    float x = step * i, bw = step * (.83f + .17f * Hash(i, layer, 75));
                    float ht = h * (.14f + .40f * Hash(i, layer, 43)) + (i == count * 3 / 4 ? h * .14f : 0);
                    float top = baseY - ht;
                    Fill(g, RectangleF.FromLTRB(x, top + 10, x + bw, h), wall);
                    Fill(g, new RectangleF(x + bw * .13f, top, bw * .74f, 12), wall);
                    Shape(g, wall, new PointF(x + bw * .28f, top + 1), new PointF(x + bw * .52f, top - ht * .19f), new PointF(x + bw * .72f, top + 1));
                    if (layer == 2)
                    {
                        Meter block = sc.M[i % sc.Count];
                        for (int wy = 0; wy < ht / 14 - 1; wy++)
                            for (int wx = 0; wx < 4; wx++)
                                if (block.Ready && Hash(wx + i * 4, wy, 14) < block.Level)
                                    Fill(g, new RectangleF(x + 4 + wx * bw * .21f, top + 16 + wy * 14, Math.Max(3, bw * .11f), 5),
                                        Fade(block.High ? sc.S.Primary : sc.S.Ink, 200));
                        if (block.High) Dot(g, Hex(0xFF815F), x + bw * .52f, top - ht * .19f, 3 + Pulse(sc.Phase, 3, i * .1f));
                    }
                }
                if (layer == 1)
                {
                    float beam = w * (.39f + .45f * Pulse(sc.Phase, 1, 0));
                    Shape(g, Hex(0xFFE1B1, 53), new PointF(w * .78f, h * .72f), new PointF(beam - w * .10f, 0), new PointF(beam + w * .08f, 0));
                }
            }
            using (var shade = new LinearGradientBrush(new RectangleF(0, h * .46f, w, h * .55f), Color.Transparent, Hex(0x0B101B), 90))
                g.FillRectangle(shade, 0, h * .46f, w, h * .54f);
        }
        private static void NightWatch(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            float coverW = sc.Tall ? w : w * .57f, coverH = sc.Tall ? 536 : h;
            NoirCity(sc, new RectangleF(0, 0, coverW, coverH));
            FittedLabel(g, "NIGHT EDITION    /    CITY OBSERVATORY", new RectangleF(22, 16, coverW - 44, 28), 16, s.Ink, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(18, coverH - 178, coverW - 34, 77), 71, s.Ink, "Georgia", FontStyle.Bold);
            Line(g, s.Primary, 2, 25, coverH - 97, coverW - 25, coverH - 97);
            FittedLabel(g, sc.M[0].Name.ToUpperInvariant(), new RectangleF(22, coverH - 89, coverW * .46f, 53), 24, s.Primary, Condensed, FontStyle.Bold);
            Readout(g, sc.M[0], new RectangleF(coverW * .49f, coverH - 91, coverW * .51f - 24, 75), 70, s.Ink, s.Primary, "Georgia", StringAlignment.Far);
            float x = sc.Tall ? 14 : coverW + 14, y = sc.Tall ? coverH + 16 : 13, width = w - x - 15;
            Fill(g, new RectangleF(x, y, width, 46), s.Primary);
            FittedLabel(g, "DISPATCH   /   " + sc.Clock, new RectangleF(x + 10, y, width - 20, 46), 23, s.Background, "Consolas", FontStyle.Bold);
            var rows = Cells(RectangleF.FromLTRB(x, y + 54, w - 15, h - 15), sc.Count, 1, 4);
            for (int i = 0; i < rows.Length; i++)
            {
                RectangleF r = rows[i]; Meter m = sc.M[i];
                Line(g, s.Rule, 1, r.X, r.Bottom, r.Right, r.Bottom);
                FittedLabel(g, m.Tag, new RectangleF(r.X, r.Y, width * .09f, r.Height), 21, s.Primary, "Georgia", FontStyle.Italic);
                FittedLabel(g, m.Short, new RectangleF(r.X + width * .10f, r.Y, width * .24f, r.Height), 26, s.Ink, Condensed, FontStyle.Bold);
                var bars = Buckets(m, 13);
                for (int j = 0; j < bars.Length; j++)
                {
                    float bh = Math.Max(2, bars[j] * Math.Min(37, r.Height * .7f));
                    if (bars[j] >= 0) Fill(g, new RectangleF(r.X + width * (.34f + .017f * j), r.Y + r.Height * .8f - bh,
                        width * .012f, bh), m.High ? s.Primary : s.Secondary);
                }
                Readout(g, m, new RectangleF(r.X + width * .58f, r.Y + 5, width * .42f, r.Height - 10), 48,
                    m.High ? s.Primary : s.Ink, s.Secondary, Numeral, StringAlignment.Far);
            }
        }
    }
}
