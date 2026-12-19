using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    // Minimal clock: huge light numerals, hairline rails for second / minute / day, lots of negative space.
    internal sealed partial class TelemetryDashboard
    {
        private static void ClockMinimalRail(Scene sc, float x, float y, float w, string label, string value, float frac, Color color)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            Tracked(g, label, x, y - 40, 20, s.Label, Semibold, FontStyle.Bold, 2, StringAlignment.Near);
            Tracked(g, value, x + w, y - 47, 30, color, Semibold, FontStyle.Bold, 2, StringAlignment.Far);
            Line(g, Fade(s.Ink, 65), 3, x, y, x + w, y);
            for (int i = 0; i <= 4; i++)
                Line(g, Fade(s.Ink, i == 0 || i == 4 ? 90 : 45), 1, x + w * i / 4, y - 4, x + w * i / 4, y + 4);
            float bx = x + w * Math.Max(0, Math.Min(1, frac));
            Line(g, color, 4, x, y, bx, y);
            Dot(g, Fade(color, 40 + (int)(30 * Pulse(sc.Phase, 6, 0))), bx, y, 10);
            Dot(g, color, bx, y, 5);
        }

        private static void ClockMinimalOrbit(Scene sc, float cx, float cy, float rad)
        {
            using (var pen = new Pen(Fade(sc.S.Ink, 34), 1)) sc.G.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
            float angle = sc.Time.Second * 6;
            using (var elapsed = new Pen(Fade(sc.S.Secondary, 150), 3))
                if (angle > 0) sc.G.DrawArc(elapsed, cx - rad, cy - rad, rad * 2, rad * 2, -90, angle);
            PointF o = Polar(cx, cy, rad, angle - 90);
            Dot(sc.G, Fade(sc.S.Secondary, 45), o.X, o.Y, 10 + Pulse(sc.Phase, 3, 0) * 5);
            Dot(sc.G, sc.S.Secondary, o.X, o.Y, 5);
        }

        private static void ClockMinimal(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            int hour = sc.Time.Hour, minute = sc.Time.Minute, second = sc.Time.Second;
            string hh = hour.ToString("00", Inv), mm = minute.ToString("00", Inv);
            float secFrac = second / 60f, minFrac = (minute * 60 + second) / 3600f, dayFrac = (hour * 3600 + minute * 60 + second) / 86400f;
            string pct = ((int)(dayFrac * 100)).ToString(Inv) + "%", sec2 = second.ToString("00", Inv);
            string title = (sc.Title ?? "").ToUpperInvariant();
            string date = sc.Time.ToString(sc.Tall ? "ddd d MMM" : "dddd d MMMM", Inv).ToUpperInvariant();
            const string digits = "Segoe UI,Arial";

            if (!sc.Tall)
            {
                float cx = sc.W / 2, cy = 208;
                FittedLabel(g, title, new RectangleF(36, 16, 420, 44), 25, s.Ink, Semibold, FontStyle.Bold);
                Tracked(g, date, sc.W - 40, 24, 20, s.Ink, Semibold, FontStyle.Regular, 2, StringAlignment.Far);
                ClockMinimalOrbit(sc, cx, cy, 172);

                float px = 330;
                float wH = Measure(g, "00", digits, FontStyle.Regular, px), wC = Measure(g, ":", digits, FontStyle.Regular, px);
                float trim = px * .07f, total = 2 * wH + wC - 6 * trim;
                if (total > 780)
                {
                    px *= 780 / total;
                    wH = Measure(g, "00", digits, FontStyle.Regular, px); wC = Measure(g, ":", digits, FontStyle.Regular, px);
                    trim = px * .07f; total = 2 * wH + wC - 6 * trim;
                }
                float x = cx - total / 2 - trim, ty = cy - px;
                Center(g, hh, new RectangleF(x, ty, wH, px * 2), px, s.Primary, digits, FontStyle.Regular);
                x += wH - 2 * trim;
                Center(g, ":", new RectangleF(x, ty - px * .03f, wC, px * 2), px, Fade(s.Secondary, 70 + (int)(185 * Pulse(sc.Phase, 6, 0))),
                    digits, FontStyle.Regular);
                x += wC - 2 * trim;
                Center(g, mm, new RectangleF(x, ty, wH, px * 2), px, s.Primary, digits, FontStyle.Regular);

                float railW = 300, gap = (sc.W - 80 - railW * 3) / 2, ry = 432;
                ClockMinimalRail(sc, 40, ry, railW, "SEC", sec2, secFrac, s.Secondary);
                ClockMinimalRail(sc, 40 + railW + gap, ry, railW, "MIN", mm, minFrac, s.Primary);
                ClockMinimalRail(sc, 40 + 2 * (railW + gap), ry, railW, "DAY", pct, dayFrac, s.Primary);
            }
            else
            {
                float cx = sc.W / 2, cy = 560, w = sc.W - 64;
                FittedLabel(g, title, new RectangleF(28, 20, 240, 44), 24, s.Ink, Semibold, FontStyle.Bold);
                FittedLabel(g, date, new RectangleF(275, 20, 175, 44), 21, s.Ink, Semibold, FontStyle.Bold, StringAlignment.Far);
                ClockMinimalOrbit(sc, cx, cy, 214);

                float px = 440;
                float wd = Measure(g, "00", digits, FontStyle.Regular, px) - px * .12f;
                if (wd > w) px *= w / wd;
                float step = px * .84f;
                Center(g, hh, new RectangleF(cx - w, cy - step / 2 - px, w * 2, px * 2), px, s.Primary, digits, FontStyle.Regular);
                Center(g, mm, new RectangleF(cx - w, cy + step / 2 - px, w * 2, px * 2), px, s.Primary, digits, FontStyle.Regular);
                Color blink = Fade(s.Secondary, 70 + (int)(185 * Pulse(sc.Phase, 6, 0)));
                Dot(g, blink, 36, cy - 9, 4);
                Dot(g, blink, 36, cy + 9, 4);

                float ry = 960, pitch = 100;
                ClockMinimalRail(sc, 32, ry, w, "SEC", sec2, secFrac, s.Secondary);
                ClockMinimalRail(sc, 32, ry + pitch, w, "MIN", mm, minFrac, s.Primary);
                ClockMinimalRail(sc, 32, ry + pitch * 2, w, "DAY", pct, dayFrac, s.Primary);
            }
        }
    }
}
