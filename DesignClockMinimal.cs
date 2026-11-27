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
            Tracked(g, label, x, y - 34, 15, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Near);
            Tracked(g, value, x + w, y - 34, 15, color, Semibold, FontStyle.Regular, 3, StringAlignment.Far);
            Line(g, Fade(s.Ink, 55), 1, x, y, x + w, y);
            for (int i = 0; i <= 4; i++)
                Line(g, Fade(s.Ink, i == 0 || i == 4 ? 90 : 45), 1, x + w * i / 4, y - 4, x + w * i / 4, y + 4);
            float bx = x + w * Math.Max(0, Math.Min(1, frac));
            Line(g, Fade(color, 200), 2, x, y, bx, y);
            Dot(g, Fade(color, 40 + (int)(30 * Pulse(sc.Phase, 6, 0))), bx, y, 10);
            Dot(g, color, bx, y, 5);
        }

        private static void ClockMinimalOrbit(Scene sc, float cx, float cy, float rad)
        {
            using (var pen = new Pen(Fade(sc.S.Ink, 34), 1)) sc.G.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
            PointF o = Polar(cx, cy, rad, Loop(sc.Phase, 1, 0) * 360 - 90);
            Dot(sc.G, Fade(sc.S.Secondary, 45), o.X, o.Y, 13);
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
            string date = sc.Live ? (sc.Tall ? sc.Time.ToString("ddd d MMM", Inv) : sc.Time.ToString("dddd d MMMM", Inv)).ToUpperInvariant()
                : "NO SIGNAL";

            if (!sc.Tall)
            {
                float cx = sc.W / 2, cy = 208;
                float tp = Fit(g, ref title, Semibold, FontStyle.Regular, 17, 11, 330);
                Tracked(g, title, 40, 28, tp, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Near);
                Tracked(g, date, sc.W - 40, 28, 17, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Far);
                ClockMinimalOrbit(sc, cx, cy, 172);

                float px = 330;
                float wH = Measure(g, "00", Thin, FontStyle.Regular, px), wC = Measure(g, ":", Thin, FontStyle.Regular, px);
                float trim = px * .07f, total = 2 * wH + wC - 6 * trim;
                if (total > 780)
                {
                    px *= 780 / total;
                    wH = Measure(g, "00", Thin, FontStyle.Regular, px); wC = Measure(g, ":", Thin, FontStyle.Regular, px);
                    trim = px * .07f; total = 2 * wH + wC - 6 * trim;
                }
                float x = cx - total / 2 - trim, ty = cy - px;
                Center(g, hh, new RectangleF(x, ty, wH, px * 2), px, s.Primary, Thin, FontStyle.Regular);
                x += wH - 2 * trim;
                Center(g, ":", new RectangleF(x, ty - px * .03f, wC, px * 2), px, Fade(s.Secondary, 70 + (int)(185 * Pulse(sc.Phase, 6, 0))),
                    Thin, FontStyle.Regular);
                x += wC - 2 * trim;
                Center(g, mm, new RectangleF(x, ty, wH, px * 2), px, s.Primary, Thin, FontStyle.Regular);

                float railW = 300, gap = (sc.W - 80 - railW * 3) / 2, ry = 432;
                ClockMinimalRail(sc, 40, ry, railW, "SEC", sec2, secFrac, s.Secondary);
                ClockMinimalRail(sc, 40 + railW + gap, ry, railW, "MIN", mm, minFrac, s.Primary);
                ClockMinimalRail(sc, 40 + 2 * (railW + gap), ry, railW, "DAY", pct, dayFrac, s.Primary);
            }
            else
            {
                float cx = sc.W / 2, cy = 560, w = sc.W - 64;
                float tp = Fit(g, ref title, Semibold, FontStyle.Regular, 16, 10, 240);
                Tracked(g, title, 32, 28, tp, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Near);
                Tracked(g, date, sc.W - 32, 28, 16, s.Label, Semibold, FontStyle.Regular, 3, StringAlignment.Far);
                ClockMinimalOrbit(sc, cx, cy, 214);

                float px = 440;
                float wd = Measure(g, "00", Thin, FontStyle.Regular, px) - px * .12f;
                if (wd > w) px *= w / wd;
                float step = px * .84f;
                Center(g, hh, new RectangleF(cx - w, cy - step / 2 - px, w * 2, px * 2), px, s.Primary, Thin, FontStyle.Regular);
                Center(g, mm, new RectangleF(cx - w, cy + step / 2 - px, w * 2, px * 2), px, s.Primary, Thin, FontStyle.Regular);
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
