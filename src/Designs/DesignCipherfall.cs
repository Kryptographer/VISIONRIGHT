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
            using (var font = Type("Consolas", side == 0 ? 10 : 17, FontStyle.Bold))
            using (var brush = new SolidBrush(s.Primary))
            {
                for (int col = 0; col < 54; col++)
                {
                    double a = 2 * Math.PI * (col + sc.Phase * 2) / 54;
                    float z = (float)Math.Sin(a);
                    if ((z < 0) != (side == 0)) continue;
                    float x = cx + radius * (float)Math.Cos(a), y = cy + .16f * ht * z;
                    const string glyphs = "017:<>/\\|+=!*";
                    int lane = col % 2, slots = side == 0 ? 20 : 13;
                    Meter stream = sc.M[col % sc.Count];
                    Color phosphor = stream.High ? s.Secondary : s.Primary;
                    for (int i = 0; i < slots; i++)
                    {
                        float t = Loop(sc.Phase, 1 + lane, (float)i / slots + .37f * lane);
                        float gain = Loop(sc.Phase, 2, (float)i / slots + .5f * lane);
                        brush.Color = Mix(s.Background, gain > .87f ? s.Ink : phosphor,
                            (.26f + gain * .74f) * (side == 0 ? .30f : stream.Ready ? .52f + stream.Level * .48f : .22f));
                        char ch = gain > .87f ? stream.Value[i % stream.Value.Length] : glyphs[(i * 7 + lane * 3) % glyphs.Length];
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
            float dataW = sc.Tall ? w - 52 : w * .46f;
            FittedLabel(g, "CH.01   //   " + lead.Name.ToUpperInvariant(), new RectangleF(26, tagY, dataW, 29), 22, s.Label, "Consolas", FontStyle.Bold);
            Readout(g, lead, new RectangleF(26, tagY + 34, dataW, sc.Tall ? 76 : 113), 144, s.Ink, s.Primary, Numeral);
            if (!sc.Tall) FittedLabel(g, MeterNote(sc, 0), new RectangleF(26, tagY + 153, dataW, 31), 20, s.Primary, "Consolas", FontStyle.Bold);
            var bottom = RectangleF.FromLTRB(20, split, w - 20, h - 17);
            var cells = Cells(bottom, sc.Count, sc.Tall ? 2 : Math.Min(sc.Count, 6), 6);
            for (int i = 0; i < cells.Length; i++)
            {
                RectangleF r = cells[i]; Meter m = sc.M[i];
                Fill(g, r, s.Panel);
                var plot = RectangleF.FromLTRB(r.X + 9, r.Y + r.Height * .74f, r.Right - 9, r.Bottom - 7);
                PointF head;
                Color glow = m.High ? s.Secondary : s.Primary;
                if (Spark(g, m, plot, glow, 2, Fade(glow, 48), out head)) Dot(g, s.Ink, head.X, head.Y, 3);
                Color tone = m.Ready ? s.Ink : s.Label;
                FittedLabel(g, m.Tag + " : " + m.Short, new RectangleF(r.X + 9, r.Y + 3, r.Width - 18, r.Height * .27f),
                    19, glow, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(r.X + 9, r.Y + r.Height * .29f, r.Width - 18, r.Height * .38f), 58, tone, glow, Numeral);
            }
        }
    }
}
