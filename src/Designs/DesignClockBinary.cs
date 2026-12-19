using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    // Binary clock: BCD columns (H tens/ones, M tens/ones, S tens/ones) of round LEDs plus the plain digital time.
    internal sealed partial class TelemetryDashboard
    {
        private static readonly int[] ClockBinaryBits = { 2, 4, 3, 4, 3, 4 };

        private static void ClockBinaryLed(Scene sc, float x, float y, float r, bool on, Color color, float near, float breath)
        {
            Graphics g = sc.G;
            if (on)
            {
                Dot(g, Fade(color, 16 + (int)(20 * breath + 30 * near)), x, y, r * 1.9f);
                Dot(g, Fade(color, 34 + (int)(26 * breath + 40 * near)), x, y, r * 1.4f);
                Dot(g, Mix(color, Color.White, .1f + .25f * breath + .3f * near), x, y, r);
            }
            else
            {
                Dot(g, Fade(sc.S.Rule, 70), x, y, r);
                using (var pen = new Pen(Mix(sc.S.Rule, sc.S.Label, .15f + .7f * near), 2.2f))
                    g.DrawEllipse(pen, x - r, y - r, r * 2, r * 2);
                Dot(g, Mix(sc.S.Rule, sc.S.Label, .3f + .6f * near), x, y, r * .16f);
            }
        }

        private static void ClockBinary(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            int h = sc.Time.Hour, m = sc.Time.Minute, sec = sc.Time.Second;
            int[] digits = { h / 10, h % 10, m / 10, m % 10, sec / 10, sec % 10 };
            string title = sc.Title;
            string date = sc.Time.ToString("dddd d MMMM", Inv).ToUpperInvariant();

            float pitchX, pitchY, r, gap, labelW, valuePx, left, top;
            if (sc.Tall) { pitchX = 60; pitchY = 70; r = 22; gap = 20; labelW = 28; valuePx = 34; }
            else { pitchX = 84; pitchY = 76; r = 28; gap = 44; labelW = 36; valuePx = 40; }
            float gridW = pitchX * 6 + gap * 2;
            if (sc.Tall) { left = (sc.W - (gridW + labelW)) / 2 + labelW; top = 170; }
            else { left = 40 + labelW; top = 130; }
            float bottom = top + pitchY * 3;
            Func<int, float> colX = i => left + i * pitchX + (i / 2) * gap + pitchX / 2;

            // Header.
            float hw = sc.Tall ? sc.W - 48 : 400;
            float tp = Fit(g, ref title, Semibold, FontStyle.Regular, sc.Tall ? 30 : 26, 12, hw);
            if (sc.Tall)
            {
                Write(g, title, sc.W / 2, 22, tp, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Center);
                FittedLabel(g, date, new RectangleF(24, 61, hw, 37), 23, s.Ink, Semibold, FontStyle.Bold, StringAlignment.Center);
            }
            else
            {
                Write(g, title, 40, 22, tp, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                Tracked(g, date, sc.W - 24, 26, 22, s.Ink, Semibold, FontStyle.Regular, 3, StringAlignment.Far);
                Line(g, s.Rule, 1.5f, 40, 62, sc.W - 24, 62);
            }

            // Group captions and separators.
            string[] caps = { "HOURS", "MINUTES", "SECONDS" };
            for (int k = 0; k < 3; k++)
            {
                float cx = (colX(k * 2) + colX(k * 2 + 1)) / 2;
                FillRound(g, new RectangleF(cx - pitchX, top - r - 8, 2 * pitchX, 3 * pitchY + 2 * r + 16), 18, s.Panel);
                Tracked(g, caps[k], cx, top - r - (sc.Tall ? 38 : 34), 16, k == 2 ? s.Secondary : s.Primary, Semibold,
                    FontStyle.Regular, 3, StringAlignment.Center);
                if (k > 0)
                {
                    float sx = (colX(k * 2 - 1) + colX(k * 2)) / 2;
                    Line(g, Fade(s.Rule, 200), 1.5f, sx, top - r, sx, bottom + r);
                }
            }

            // Row labels.
            string[] weights = { "1", "2", "4", "8" };
            for (int b = 0; b < 4; b++)
                Write(g, weights[b], left - 14, bottom - b * pitchY - 14, 26, s.Ink, Numeral, FontStyle.Bold, StringAlignment.Far);

            // LEDs with the sweeping scan.
            float scan = left + Loop(sc.Phase, 1, 0) * gridW;
            float band = pitchX * 1.1f;
            for (int c = 0; c < 6; c++)
            {
                float x = colX(c);
                float near = Math.Max(0, 1 - Math.Abs(x - scan) / band);
                for (int b = 0; b < ClockBinaryBits[c]; b++)
                {
                    bool on = ((digits[c] >> b) & 1) != 0;
                    ClockBinaryLed(sc, x, bottom - b * pitchY, r, on, c >= 4 ? s.Secondary : s.Primary, near,
                        Pulse(sc.Phase, 6, c * .11f + b * .07f));
                    if (on) Center(g, weights[b], new RectangleF(x - r, bottom - b * pitchY - r, 2 * r, 2 * r),
                        r, s.Background, Numeral, FontStyle.Bold);
                }
                Center(g, digits[c].ToString(Inv), new RectangleF(x - pitchX / 2, bottom + r + 8, pitchX, valuePx * 1.5f), valuePx,
                    c >= 4 ? s.Secondary : s.Ink, Numeral, FontStyle.Regular);
            }
            using (var brush = new LinearGradientBrush(new RectangleF(scan - band, top - r - 8, band * 2, pitchY * 3 + r * 2 + 16),
                Fade(s.Primary, 0), Fade(s.Primary, 46), LinearGradientMode.Horizontal))
            {
                brush.SetBlendTriangularShape(.5f);
                g.FillRectangle(brush, scan - band, top - r - 8, band * 2, pitchY * 3 + r * 2 + 16);
            }
            Line(g, Fade(s.Primary, 110), 1.5f, scan, top - r - 8, scan, bottom + r + 8);

            // Colons between the digit pairs.
            for (int k = 1; k < 3; k++)
            {
                float sx = (colX(k * 2 - 1) + colX(k * 2)) / 2, cy = bottom + r + 8 + valuePx * .75f;
                Color cc = Fade(k == 2 ? s.Secondary : s.Primary, 120 + (int)(120 * Pulse(sc.Phase, 12, 0)));
                Dot(g, cc, sx, cy - 6, 3);
                Dot(g, cc, sx, cy + 6, 3);
            }

            // Digital readout.
            string ss = sec.ToString("00", Inv);
            if (!sc.Tall)
            {
                float x0 = left + gridW + 70, w = sc.W - 24 - x0;
                float px = Math.Min(230, w / ClockWordTimeFactor(sc));
                ClockWordTime(sc, x0 + w / 2, 218, px);
                Tracked(g, "SECONDS", x0 + w / 2 - 70, 362, 16, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Far);
                Write(g, ss, x0 + w / 2 - 56, 332, 84, s.Secondary, Numeral, FontStyle.Regular, StringAlignment.Near);
            }
            else
            {
                float x0 = 24, w = sc.W - 48, px = 300;
                float wd = Measure(g, "00", Numeral, FontStyle.Regular, px) - px * .2f;
                if (wd > w) px *= w / wd;
                float cy1 = 660 + px * .2f, cy2 = cy1 + px * .86f;
                Center(g, sc.Time.Hour.ToString("00", Inv), new RectangleF(x0, cy1 - px, w, px * 2), px, s.Ink, Numeral, FontStyle.Regular);
                Center(g, sc.Time.Minute.ToString("00", Inv), new RectangleF(x0, cy2 - px, w, px * 2), px, s.Primary, Numeral, FontStyle.Regular);
                Tracked(g, "SECONDS", x0 + w / 2 - 20, 1170, 18, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Far);
                Write(g, ss, x0 + w / 2 + 8, 1130, 100, s.Secondary, Numeral, FontStyle.Regular, StringAlignment.Near);
            }
        }
    }
}
