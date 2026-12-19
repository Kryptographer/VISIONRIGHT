using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly Color[] SleeveInks = { Hex(0xAF392C), Hex(0x145E57), Hex(0x4C4D93),
            Hex(0xC16D22), Hex(0x8A3B65), Hex(0x294C67) };
        private static void Pressing(Scene sc, Meter m, RectangleF sleeve)
        {
            Graphics g = sc.G; Skin s = sc.S; Color pigment = SleeveInks[(m.Ordinal - 1) % SleeveInks.Length];
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(sleeve, CombineMode.Intersect);
                Fill(g, sleeve, pigment);
                float cx = sleeve.X + sleeve.Width * .78f, cy = sleeve.Y + sleeve.Height * .22f;
                float rad = Math.Min(sleeve.Width * .67f, sleeve.Height * .80f);
                for (int i = 0; i < 7; i++)
                {
                    float t = (i + 1) / 7f, span = sleeve.Width * t;
                    Shape(g, Mix(pigment, s.Background, .10f + t * .34f), new PointF(sleeve.X + span, sleeve.Y),
                        new PointF(sleeve.X + span - 8, sleeve.Y), new PointF(sleeve.X, sleeve.Bottom - span * .32f));
                }
                Dot(g, Fade(s.Ink, 140), cx + 3, cy + 6, rad);
                Dot(g, s.Ink, cx, cy, rad);
                using (var ring = new Pen(Hex(0x625565), 1))
                using (var gloss = new Pen(Fade(s.Background, 120), 1))
                    for (float r = rad * .39f; r < rad - 2; r += 4)
                    {
                        g.DrawEllipse(ring, cx - r, cy - r, r * 2, r * 2);
                        g.DrawArc(gloss, cx - r, cy - r, r * 2, r * 2, 25 + 8 * Pulse(sc.Phase, 1, m.Ordinal * .2f), 36);
                    }
                if (m.Ready)
                {
                    float groove = rad * (.43f + .53f * m.Level);
                    using (var signal = new Pen(Fade(s.Background, 205), 2))
                        g.DrawEllipse(signal, cx - groove, cy - groove, 2 * groove, 2 * groove);
                }
                float label = rad * .37f;
                Dot(g, s.Background, cx, cy, label);
                if (m.Ready && m.Level > 0)
                    using (var ink = new SolidBrush(pigment))
                        g.FillPie(ink, cx - label, cy - label, label * 2, label * 2, 360 * sc.Phase + 25 * m.Ordinal, 360 * m.Level);
                Dot(g, s.Ink, cx, cy, Math.Max(2, label * .075f));
                var band = RectangleF.FromLTRB(sleeve.X, sleeve.Bottom - sleeve.Height * .47f, sleeve.Right, sleeve.Bottom);
                Fill(g, band, s.Panel);
                Color print = Mix(pigment, s.Ink, .32f);
                FittedLabel(g, m.Short, new RectangleF(band.X + 8, band.Y, band.Width - 16, band.Height * .34f), 21, print, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(band.X + 10, band.Y + band.Height * .34f, band.Width - 20, band.Height * .56f),
                    66, s.Ink, print, "Georgia");
                var seal = new RectangleF(sleeve.X + 7, sleeve.Y + 7, Math.Min(sleeve.Width * .20f, 44), Math.Min(sleeve.Height * .27f, 38));
                Fill(g, seal, s.Background);
                FittedLabel(g, m.Tag, seal, 27, s.Ink, Condensed, FontStyle.Bold, StringAlignment.Center);
            }
            finally { g.Restore(state); }
        }
        private static void GrooveCut(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            float left = sc.Tall ? 0 : w * .26f, top = sc.Tall ? 212 : 0;
            var spine = new RectangleF(0, 0, sc.Tall ? w : left, sc.Tall ? top : h);
            Fill(g, spine, s.Ink);
            FittedLabel(g, "INDEPENDENT PRESSINGS", new RectangleF(19, 11, spine.Width - 38, 25), 16, s.Background, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(13, 44, spine.Width - 26, sc.Tall ? 74 : 98), 77, s.Background, "Georgia", FontStyle.Italic);
            if (!sc.Tall)
            {
                FittedLabel(g, "SIDE A   /   " + sc.M[0].Short, new RectangleF(18, 152, spine.Width - 36, 38),
                    23, s.Background, "Consolas", FontStyle.Bold);
                Readout(g, sc.M[0], new RectangleF(21, 194, spine.Width - 42, 97), 101, Hex(0xFF916D), s.Background, "Georgia");
                float[] levels = Buckets(sc.M[0], 40);
                for (int i = 0; i < levels.Length; i++)
                {
                    if (levels[i] < 0) continue;
                    float xx = 20 + i * (left - 40) / 40f, amp = 2 + levels[i] * 28;
                    Line(g, s.Background, 2, xx, 345 - amp, xx, 345 + amp);
                }
            }
            FittedLabel(g, "CAT. " + sc.Count.ToString("00", Inv) + "   /   " + sc.Clock, new RectangleF(20, spine.Bottom - 57, spine.Width - 40, 40),
                19, s.Background, "Consolas", FontStyle.Bold);
            var sleeves = Cells(RectangleF.FromLTRB(left + 10, top + 10, w - 10, h - 10), sc.Count, sc.Tall ? 2 : sc.Count <= 3 ? sc.Count : (sc.Count + 1) / 2, 8);
            for (int i = 0; i < sleeves.Length; i++) Pressing(sc, sc.M[i], sleeves[i]);
        }
    }
}
