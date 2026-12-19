using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // A relief survey: depth lines are scenery; the orange sounding and printed values are measured channels.
        private static void ReliefMap(Scene sc, RectangleF area)
        {
            Graphics g = sc.G; Skin s = sc.S;
            var save = g.Save();
            try
            {
                g.SetClip(area, CombineMode.Intersect);
                using (var wash = new LinearGradientBrush(area, Hex(0x133D50), s.Background, 22)) g.FillRectangle(wash, area);
                for (int row = 0; row < 32; row++)
                {
                    var line = new PointF[64]; float v = row / 31f;
                    for (int j = 0; j < line.Length; j++)
                    {
                        float u = j / 63f;
                        double ridge = .25 * Math.Sin(u * 7 + v * 3) + .12 * Math.Cos(u * 12 - v * 6);
                        double swell = Math.Exp(-Math.Pow((u - .61) * 4.1, 2) - Math.Pow((v - .54) * 2.3, 2));
                        float lift = (float)((ridge + swell) * (.95 + .05 * Pulse(sc.Phase, 1, 0)));
                        line[j] = new PointF(area.X + area.Width * u, area.Y + area.Height * (.43f + v * .8f - lift * .60f));
                    }
                    Color tone = Mix(s.Rule, s.Primary, .19f + .65f * v);
                    using (var pen = new Pen(Fade(tone, row % 5 == 0 ? 240 : 127), row % 5 == 0 ? 2 : 1)) g.DrawLines(pen, line);
                }
                var trace = RectangleF.Inflate(area, -24, -45);
                PointF tip;
                Spark(g, sc.M[0], trace, Fade(s.Background, 200), 9, Color.Transparent, out tip);
                if (Spark(g, sc.M[0], trace, s.Secondary, 4, Color.Transparent, out tip) && sc.M[0].Ready)
                {
                    Line(g, s.Secondary, 2, tip.X, tip.Y, tip.X, trace.Bottom);
                    Dot(g, s.Secondary, tip.X, tip.Y, 5);
                    float rr = 6 + 13 * Loop(sc.Phase, 2, 0);
                    using (var ring = new Pen(s.Secondary, 1)) g.DrawEllipse(ring, tip.X - rr, tip.Y - rr, rr * 2, rr * 2);
                }
                Line(g, s.Label, 1, trace.X, trace.Bottom, trace.Right, trace.Bottom);
            }
            finally { g.Restore(save); }
        }
        private static void Bathyscope(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            float head = sc.Tall ? 158 : 91, foot = sc.Tall ? 553 : 306;
            Fill(g, new RectangleF(0, 0, w, head), Hex(0xDBE9D8));
            FittedLabel(g, "OCEANOGRAPHIC SURVEY    /    PLATE 07", new RectangleF(23, 6, w - 46, 25), 16, s.Panel, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(17, 28, w - 35, head - 30), 58, s.Background, "Georgia", FontStyle.Italic);
            var area = RectangleF.FromLTRB(0, head, w, foot);
            ReliefMap(sc, area);
            string lead = sc.M[0].Short;
            Fill(g, new RectangleF(14, head + 8, Math.Min(w - 28, 369), 32), Fade(s.Background, 230));
            FittedLabel(g, lead + "   /   " + ReadingLabel(sc.M[0]), new RectangleF(20, head + 8, 353, 32), 21, s.Secondary, "Consolas", FontStyle.Bold);
            RectangleF[] soundings = Cells(RectangleF.FromLTRB(16, foot + 12, w - 16, h - 12), sc.Count, sc.Tall ? 2 : Math.Min(sc.Count, 6), 6);
            for (int i = 0; i < soundings.Length; i++)
            {
                RectangleF r = soundings[i]; Meter m = sc.M[i];
                float pad = 7; float[] hist = Buckets(m, 30);
                Fill(g, r, Mix(s.Background, s.Panel, i == 0 ? .98f : .50f));
                Line(g, i == 0 ? s.Secondary : s.Primary, 2, r.X, r.Y, r.Right, r.Y);
                FittedLabel(g, m.Tag + "  " + m.Short, new RectangleF(r.X + pad, r.Y + 3, r.Width - 2 * pad, r.Height * .20f),
                    20, s.Label, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(r.X + pad, r.Y + r.Height * .24f, r.Width - pad * 2, r.Height * .39f),
                    61, s.Ink, i == 0 || m.High ? s.Secondary : s.Primary, "Georgia");
                for (int j = 0; j < hist.Length; j++)
                {
                    if (hist[j] < 0) continue;
                    float xx = r.X + pad + (r.Width - 2 * pad) * j / 30f, length = (2 + r.Height * .23f * hist[j]);
                    Line(g, i == 0 ? s.Secondary : s.Primary, 3, xx, r.Bottom - 6, xx, r.Bottom - 6 - length);
                }
            }
        }
    }
}
