using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Analog clock: a railway-station wall clock with a bezel, tapered hands, a stepped red seconds hand and a date window.
        private static void ClockAnalog(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            DateTime t = sc.Time;
            float r = 220;
            if (!sc.Tall)
            {
                ClockAnalogFace(sc, 24 + r + 6, h / 2, r);
                float x = 24 + 2 * r + 70, width = w - 28 - x;
                ClockAnalogText(sc, x, 30, width, 72, 60, 30, 142, 74);
            }
            else
            {
                ClockAnalogFace(sc, w / 2, 24 + r + 4, r);
                float x = 28, width = w - 2 * x;
                ClockAnalogText(sc, x, 546, width, 72, 84, 34, 200, 100);
                float ty = 1020;
                float pitch = width / 60, tw = pitch * .5f;
                for (int i = 0; i < 60; i++)
                {
                    float tx = x + i * pitch + (pitch - tw) / 2;
                    bool five = i % 5 == 0;
                    Color c = i == t.Second ? s.Primary : i < t.Second ? s.Ink : s.Rule;
                    FillRound(g, new RectangleF(tx, ty + (five ? 0 : 8), tw, five ? 46 : 38), 1.2f, c);
                }
                Write(g, "SECONDS", x, ty + 66, 15, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, t.Second.ToString("00", Inv), w - x, ty + 56, 30, s.Primary, Numeral, FontStyle.Regular, StringAlignment.Far);
                float days = DateTime.IsLeapYear(t.Year) ? 366f : 365f;
                Write(g, "DAY " + t.DayOfYear.ToString(Inv) + " OF " + days.ToString("0", Inv), x, 1190, 15,
                    s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Fill(g, new RectangleF(w - x - 90, 1198, 90, 3), s.Rule);
                Fill(g, new RectangleF(w - x - 90, 1198, 90 * t.DayOfYear / days, 3), s.Primary);
            }
        }

        // Title, weekday, date and the digital time stacked from y downward.
        private static void ClockAnalogText(Scene sc, float x, float y, float width, float titlePx, float dayPx, float datePx,
            float timePx, float secPx)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            DateTime t = sc.Time;
            FillRound(g, new RectangleF(x, y, 54, 7), 3.5f, s.Primary);
            Write(g, "LOCAL TIME  /  " + t.ToString("tt", Inv), x + 70, y - 8, 19, s.Secondary, "Consolas",
                FontStyle.Bold, StringAlignment.Near);
            string title = sc.Title;
            float tp = Fit(g, ref title, Numeral, FontStyle.Regular, titlePx, 22, width);
            Write(g, title, x - 2, y + 22, tp, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
            float ly = y + 22 + tp * 1.28f;
            FittedLabel(g, t.ToString("dddd", Inv), new RectangleF(x - 2, ly, width, dayPx * 1.25f), dayPx,
                s.Secondary, Semibold, FontStyle.Bold);
            ly += dayPx * 1.25f;
            FittedLabel(g, t.ToString("d MMMM yyyy", Inv), new RectangleF(x, ly, width, datePx * 1.43f), datePx, s.Label, Semibold, FontStyle.Bold);
            ly += datePx * 1.6f;
            Fill(g, new RectangleF(x, ly, width, 2), s.Rule);
            ly += 14;
            float tw = Measure(g, "00", Numeral, FontStyle.Regular, timePx);
            float fit = Math.Min(1, (width - secPx * 1.15f) / (tw * 1.6f + timePx * .4f));
            timePx *= fit; secPx *= fit; tw *= fit;
            Write(g, t.ToString("HH", Inv), x - 4, ly, timePx, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
            bool on = Loop(sc.Phase, 6, 0) < .5f;
            float colonX = x + tw * .8f + timePx * .13f, dot = timePx * .05f;
            Color colonTone = on ? s.Primary : Fade(s.Primary, 140);
            Dot(g, colonTone, colonX, ly + timePx * .24f, dot);
            Dot(g, colonTone, colonX, ly + timePx * .54f, dot);
            float mx = x + tw * .8f + timePx * .24f;
            Write(g, t.ToString("mm", Inv), mx, ly, timePx, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
            float sx = mx + tw * .8f + timePx * .24f;
            Write(g, t.ToString("ss", Inv), sx, ly + timePx * .1f + (timePx - secPx) * .55f, secPx, s.Primary, Numeral,
                FontStyle.Regular, StringAlignment.Near);
        }

        private static void ClockAnalogFace(Scene sc, float cx, float cy, float r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            DateTime t = sc.Time;
            float p = sc.Phase;
            float rf = r * .9f;

            for (int i = 0; i < 9; i++)
                Dot(g, Fade(Color.Black, 9), cx + i * .6f, cy + 10 + i * .8f, r + 3 + i * 1.6f);
            Dot(g, s.Ink, cx, cy, r);
            using (var ring = new Pen(Mix(s.Ink, Color.White, .3f), 2.5f))
                g.DrawEllipse(ring, cx - r + 3, cy - r + 3, 2 * r - 6, 2 * r - 6);
            float glint = Loop(p, 1, 0) * 360;
            using (var arc = new Pen(Fade(Color.White, 110), r * .035f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(arc, cx - r * .95f, cy - r * .95f, r * 1.9f, r * 1.9f, glint, 34);
            using (var arc = new Pen(Fade(Color.White, 45), r * .035f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(arc, cx - r * .95f, cy - r * .95f, r * 1.9f, r * 1.9f, glint + 180, 20);
            Dot(g, Fade(Color.Black, 70), cx, cy, rf + 3);
            Dot(g, s.Panel, cx, cy, rf);
            if (t.Second > 0)
                using (var elapsed = new Pen(s.Primary, 5))
                    g.DrawArc(elapsed, cx - rf + 5, cy - rf + 5, 2 * rf - 10, 2 * rf - 10, -90, t.Second * 6);

            for (int i = 0; i < 60; i++)
            {
                bool hour = i % 5 == 0;
                float a = i * 6 - 90;
                PointF o = Polar(cx, cy, rf * .95f, a), n = Polar(cx, cy, rf * (hour ? .82f : .895f), a);
                Line(g, i % 15 == 0 ? s.Primary : s.Ink, hour ? 8 : 2, o.X, o.Y, n.X, n.Y);
            }
            for (int i = 1; i <= 12; i++)
            {
                PointF c = Polar(cx, cy, rf * .66f, i * 30 - 90);
                float px = rf * .21f;
                Center(g, i.ToString(Inv), new RectangleF(c.X - px, c.Y - px, px * 2, px * 2), px, s.Ink, Numeral, FontStyle.Bold);
            }

            float ww = rf * .5f, wh = rf * .17f, wy = cy + rf * .31f;
            var window = new RectangleF(cx - ww / 2, wy, ww, wh);
            Fill(g, window, s.Ink);
            Fill(g, RectangleF.Inflate(window, -2, -2), Color.White);
            Center(g, t.ToString("ddd", Inv).ToUpperInvariant() + " " + t.Day.ToString(Inv), window, wh * .62f, s.Ink, Numeral, FontStyle.Regular);

            float hourAngle = ((t.Hour % 12) + t.Minute / 60f + t.Second / 3600f) * 30 - 90;
            float minuteAngle = (t.Minute + t.Second / 60f) * 6 - 90;
            float secondAngle = t.Second * 6 - 90;
            ClockAnalogHand(g, cx, cy, hourAngle, rf * .12f, rf * .52f, rf * .085f, rf * .035f, s.Ink);
            ClockAnalogHand(g, cx, cy, minuteAngle, rf * .14f, rf * .84f, rf * .06f, rf * .026f, s.Ink);

            PointF tail = Polar(cx, cy, -rf * .2f, secondAngle), tip = Polar(cx, cy, rf * .9f, secondAngle);
            PointF disc = Polar(cx, cy, rf * .72f, secondAngle);
            Line(g, Fade(Color.Black, 40), 3, tail.X + 3, tail.Y + 5, tip.X + 3, tip.Y + 5);
            Dot(g, Fade(s.Primary, (int)(28 + 60 * Pulse(p, 3, 0))), tail.X, tail.Y, rf * .075f + 4 * Pulse(p, 3, 0));
            using (var pen = new Pen(s.Primary, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, tail.X, tail.Y, tip.X, tip.Y);
            Dot(g, s.Primary, tail.X, tail.Y, rf * .045f);
            Dot(g, s.Primary, disc.X, disc.Y, rf * .06f);
            Dot(g, Color.White, disc.X, disc.Y, rf * .02f);
            Dot(g, s.Ink, cx, cy, rf * .06f);
            Dot(g, s.Primary, cx, cy, rf * .038f);
            Dot(g, Fade(Color.White, 170), cx - 1.5f, cy - 1.5f, 1.6f);
        }

        private static void ClockAnalogHand(Graphics g, float cx, float cy, float angle, float tail, float length, float baseWidth,
            float tipWidth, Color color)
        {
            double a = angle * Math.PI / 180;
            float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a);
            float[,] shape = { { -tail, -baseWidth * .35f }, { 0, -baseWidth / 2 }, { length, -tipWidth / 2 }, { length, tipWidth / 2 },
                { 0, baseWidth / 2 }, { -tail, baseWidth * .35f } };
            var pts = new PointF[6];
            var shade = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                float lx = shape[i, 0], ly = shape[i, 1];
                pts[i] = new PointF(cx + ux * lx - uy * ly, cy + uy * lx + ux * ly);
                shade[i] = new PointF(pts[i].X + 3, pts[i].Y + 5);
            }
            using (var brush = new SolidBrush(Fade(Color.Black, 38))) g.FillPolygon(brush, shade);
            using (var brush = new SolidBrush(color)) g.FillPolygon(brush, pts);
        }
    }
}
