using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void ClockVernier(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            Fill(g, new RectangleF(24, 15, 34, 17), s.Ink);
            Center(g, "A-1", new RectangleF(24, 15, 34, 17), 12, s.Background, Condensed, FontStyle.Bold);
            Tracked(g, "LINEAR CHRONOGRAPH", 67, 16, 13, s.Secondary, Condensed, FontStyle.Bold, 2.6f, StringAlignment.Near);
            FittedLabel(g, sc.Title, new RectangleF(21, 35, w - 48, 55), 49, s.Ink, Condensed, FontStyle.Bold | FontStyle.Italic);
            float tapesW = sc.Tall ? w - 48 : w * .68f;
            float tapesY = sc.Tall ? 134 : 100, tapesH = sc.Tall ? h * .43f : h - 169;
            float gap = sc.Tall ? 12 : 8, row = (tapesH - 2 * gap) / 3;
            DateTime t = sc.Time;
            for (int i = 0; i < 3; i++)
            {
                float value = i == 0 ? t.Hour + t.Minute / 60f : i == 1 ? t.Minute + t.Second / 60f : t.Second;
                VernierTape(sc, new RectangleF(24, tapesY + i * (row + gap), tapesW, row), i, value);
            }
            float benchY = tapesY + tapesH + 8;
            FittedLabel(g, "SEC / " + (t.Second * 6).ToString("000", Inv) + "\u00B0", new RectangleF(24, benchY, 107, 32), 17, s.Ink, Condensed, FontStyle.Bold);
            float x0 = 148, track = tapesW - 146, cy = benchY + 16;
            Line(g, s.Rule, 2, x0, cy, x0 + track, cy);
            for (int i = 0; i <= 8; i++)
                Line(g, s.Rule, 1, x0 + track * i / 8, cy - 5, x0 + track * i / 8, cy + 5);
            float pos = t.Second / 60f, shuttle = x0 + pos * track;
            Fill(g, new RectangleF(x0, cy - 1, track * pos, 2), s.Primary);
            float halo = 6 + 4 * ClockShuttle(sc.Phase);
            Dot(g, Fade(s.Primary, 38), shuttle, cy, halo);
            Dot(g, s.Primary, shuttle, cy, 4);

            float mx = sc.Tall ? 24 : 24 + tapesW + 28;
            float my = sc.Tall ? benchY + 76 : tapesY;
            float mw = w - mx - 24;
            FittedLabel(g, "READOUT REGISTER", new RectangleF(mx, my, mw * .65f, 32), 18, s.Secondary, "Consolas", FontStyle.Bold);
            FittedLabel(g, t.ToString("dd MMM", Inv).ToUpperInvariant(), new RectangleF(mx + mw * .65f, my, mw * .35f, 32),
                15, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            ClockReadings(sc, new RectangleF(mx, my + 38, mw, h - my - 68), sc.Count > 3 ? 2 : 1);
        }

        private static void VernierTape(Scene sc, RectangleF r, int band, float value)
        {
            Graphics g = sc.G;
            float labelW = sc.Tall ? 74 : 98;
            int n = band == 0 ? 24 : 60;
            int v = Math.Min(n - 1, (int)value);
            Fill(g, r, sc.S.Panel);
            float tagH = r.Height * .31f;
            Center(g, band == 0 ? "HOURS" : band == 1 ? "MIN" : "SEC",
                new RectangleF(r.X, r.Bottom - tagH - 4, labelW, tagH), 18, sc.S.Background, Condensed, FontStyle.Bold);
            GaugeStamp(g, v.ToString("00", Inv), new RectangleF(r.X + 10, r.Y + 7, labelW - 20, r.Height - tagH - 10), Hex(0xFF9A72));
            RectangleF tape = new RectangleF(r.X + labelW, r.Y + 2, r.Width - labelW - 2, r.Height - 4);
            Color paper = Hex(0xFFF9E9), engrave = sc.S.Ink, faded = Hex(0x56625B);
            Fill(g, tape, paper);
            float mid = tape.X + tape.Width / 2, pitch = sc.Tall ? 76 : 102;
            float baseY = tape.Bottom - (sc.Tall ? 36 : 24);
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(tape, CombineMode.Intersect);
                Line(g, faded, 1, tape.X, baseY, tape.Right, baseY);
                int radius = (int)Math.Ceiling(tape.Width / (2 * pitch)) + 1;
                for (int j = -radius; j <= radius; j++)
                {
                    float tick = mid + (v + j - value) * pitch;
                    if (j == 0) Fill(g, new RectangleF(tick - pitch * .45f, tape.Y, pitch * .9f, baseY - tape.Y), Fade(sc.S.Primary, 36));
                    for (int k = 0; k < 5; k++)
                    {
                        float x = tick + k * pitch / 5;
                        Line(g, k == 0 ? engrave : faded, k == 0 ? 2 : 1, x, baseY, x, baseY - (k == 0 ? 15 : 7));
                    }
                    int numeral = (v + j + n) % n;
                    GaugeStamp(g, numeral.ToString("00", Inv), new RectangleF(tick - pitch * .31f, tape.Y + 6, pitch * .62f, baseY - tape.Y - 25),
                        j == 0 ? sc.S.Primary : faded);
                }
                Color index = sc.S.Primary;
                Shape(g, index, new PointF(mid, baseY + 1), new PointF(mid + 7, baseY + 12), new PointF(mid - 7, baseY + 12));
                Line(g, index, 2, mid, baseY + 12, mid, tape.Bottom);
                Fill(g, new RectangleF(tape.X, tape.Y, 6, tape.Height), Fade(engrave, 45));
                Fill(g, new RectangleF(tape.Right - 6, tape.Y, 6, tape.Height), Fade(engrave, 45));
            }
            finally { g.Restore(state); }
        }
    }
}
