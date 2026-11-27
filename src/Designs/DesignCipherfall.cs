using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // A cylinder of falling type. Front/back lettering, perspective and the floor reflection use the same angle.
        private static void GlyphVault(Scene sc, float cx, float cy, float radius, float ht)
        {
            Graphics g = sc.G; Skin s = sc.S;
            Halo(g, new RectangleF(cx - radius * 1.45f, cy - ht * .82f, radius * 2.9f, ht * 1.7f), Fade(s.Primary, 77));
            for (int side = 0; side < 2; side++)
            using (var font = Type("Consolas", side == 0 ? 10 : 14, FontStyle.Bold))
            using (var brush = new SolidBrush(s.Primary))
            {
                for (int col = 0; col < 54; col++)
                {
                    double a = 2 * Math.PI * (col + sc.Phase * 2) / 54;
                    float z = (float)Math.Sin(a);
                    if ((z < 0) != (side == 0)) continue;
                    float x = cx + radius * (float)Math.Cos(a), y = cy + .16f * ht * z;
                    const string glyphs = "017:<>/\\|+=!*";
                    int lane = col % 2, slots = side == 0 ? 20 : 15;
                    for (int i = 0; i < slots; i++)
                    {
                        float t = Loop(sc.Phase, 1 + lane, (float)i / slots + .37f * lane);
                        float gain = Loop(sc.Phase, 2, (float)i / slots + .5f * lane);
                        brush.Color = Mix(s.Background, gain > .87f ? s.Ink : s.Primary,
                            (.18f + gain * .72f) * (side == 0 ? .36f : .92f));
                        char ch = glyphs[(i * 7 + lane * 3) % glyphs.Length];
                        float twist = (float)Math.Sin((t - .5f) * 2.8) * radius * .28f * z;
                        g.DrawString(ch.ToString(), font, brush, x + twist, y + (t - .5f) * ht);
                    }
                }
            }
            using (var pen = new Pen(Fade(s.Primary, 100), 1))
                for (int i = 0; i < 4; i++)
                {
                    float r = radius * (1 + i * .14f);
                    g.DrawEllipse(pen, cx - r, cy + ht * .57f - r * .12f, 2 * r, r * .24f);
                }
        }
        private static void Cipherfall(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            float split = sc.Tall ? 600 : 344;
            GlyphVault(sc, sc.Tall ? w * .53f : w * .71f, sc.Tall ? 305 : 159, sc.Tall ? 150 : 191, sc.Tall ? 305 : 223);
            FittedLabel(g, "TRANSMISSION     /     VOL. 01", new RectangleF(26, 16, w - 52, 25), 16, s.Primary, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(21, 45, sc.Tall ? w - 42 : w * .48f, 72), 62, s.Ink, Condensed, FontStyle.Bold);
            Meter lead = sc.M[0];
            float tagY = sc.Tall ? 474 : 145;
            FittedLabel(g, "CH.01   //   " + lead.Name.ToUpperInvariant(), new RectangleF(28, tagY, w * .78f, 29), 20, s.Label, "Consolas", FontStyle.Bold);
            FittedLabel(g, ReadingLabel(lead), new RectangleF(17, tagY + 22, sc.Tall ? w - 36 : w * .48f, sc.Tall ? 87 : 126),
                116, s.Ink, Condensed, FontStyle.Bold);
            var bottom = RectangleF.FromLTRB(20, split, w - 20, h - 17);
            var cells = Cells(bottom, sc.Count, sc.Tall ? 2 : Math.Min(sc.Count, 6), 6);
            for (int i = 0; i < cells.Length; i++)
            {
                RectangleF r = cells[i]; Meter m = sc.M[i];
                Fill(g, r, s.Panel);
                var plot = RectangleF.FromLTRB(r.X + 5, r.Y + r.Height * .42f, r.Right - 5, r.Bottom - 3);
                PointF head;
                Spark(g, m, plot, Fade(s.Primary, 126), 2, Fade(s.Primary, 24), out head);
                Color tone = m.Ready ? s.Ink : s.Label;
                FittedLabel(g, m.Tag + " : " + m.Short, new RectangleF(r.X + 9, r.Y + 3, r.Width - 18, r.Height * .27f),
                    16, s.Primary, "Consolas", FontStyle.Bold);
                FittedLabel(g, ReadingLabel(m), new RectangleF(r.X + 6, r.Y + r.Height * .28f, r.Width - 12, r.Height * .42f), 40, tone, Condensed, FontStyle.Bold);
            }
        }
    }
}
