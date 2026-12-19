using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Seven-segment masks, bit order a b c d e f g (top, top-right, bottom-right, bottom, bottom-left, top-left, middle).
        private static readonly int[] ClockDigitalMasks = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
        private const float ClockDigitalSkew = .09f;

        // Digital clock: chamfered seven-segment digits with ghost segments, a seconds ruler and a glowing baseline.
        private static void ClockDigital(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, p = sc.Phase;
            DateTime t = sc.Time;
            bool colon = Loop(p, 6, 0) < .5f;
            float glow = .7f + .3f * Pulse(p, 3, 0);
            float m = 32;

            ClockDigitalHeader(sc, m);
            if (!sc.Tall)
            {
                float dw = 176, dh = 296, dt = 33, gap = 30, y = 70;
                float pairW = 2 * dw + gap;
                float x = m + 6;
                ClockDigitalPair(g, x, y, dw, dh, dt, gap, t.Hour, s.Primary, s.Rule, glow);
                float cx = x + pairW + 44;
                ClockDigitalColon(g, cx, y + dh / 2, dh, 15, s.Primary, s.Rule, colon, glow);
                ClockDigitalPair(g, cx + 44, y, dw, dh, dt, gap, t.Minute, s.Primary, s.Rule, glow);

                float sw = 104, sh = 184, st = 21, sg = 18, sx = w - m - (2 * sw + sg), sy = y + dh - sh;
                ClockDigitalWeek(sc, sx - 8, y, 242);
                Write(g, "SECONDS", w - m, y + 67, 20, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
                ClockDigitalPair(g, sx, sy, sw, sh, st, sg, t.Second, s.Secondary, s.Rule, glow);

                ClockDigitalBaseline(g, s, m, w - m, 392, p);
                ClockDigitalRuler(g, s, t.Second, m, w - m, 410, 36, 60);
            }
            else
            {
                float dw = 188, dh = 350, dt = 36, gap = 34, y = 76;
                float x = (w - (2 * dw + gap)) / 2;
                ClockDigitalPair(g, x, y, dw, dh, dt, gap, t.Hour, s.Primary, s.Rule, glow);
                ClockDigitalColonWide(g, w / 2, y + dh + 35, 11, s.Primary, s.Rule, colon, glow);
                ClockDigitalPair(g, x, y + dh + 70, dw, dh, dt, gap, t.Minute, s.Primary, s.Rule, glow);

                float by = y + 2 * dh + 70 + 36;
                ClockDigitalBaseline(g, s, m, w - m, by, p);
                float sw = 100, sh = 176, st = 20, sg = 16, sy = by + 34;
                ClockDigitalPair(g, m + 6, sy, sw, sh, st, sg, t.Second, s.Secondary, s.Rule, glow);
                float tx = m + 6 + 2 * sw + sg + 34;
                Write(g, "SECONDS", tx, sy + 4, 19, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                string day = t.ToString("dddd", Inv).ToUpperInvariant();
                float dp = Fit(g, ref day, Numeral, FontStyle.Regular, 40, 20, w - m - tx);
                Write(g, day, tx, sy + 60, dp, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
                FittedLabel(g, t.ToString("d MMMM yyyy", Inv).ToUpperInvariant(), new RectangleF(tx, sy + 60 + dp * 1.25f, w - m - tx, 36),
                    20, s.Label, "Consolas", FontStyle.Bold);
                ClockDigitalRuler(g, s, t.Second, m, w - m, sy + sh + 30, 34, 30);
                ClockDigitalWeek(sc, m, sc.H - 63, w - m * 2);
            }
        }

        private static void ClockDigitalWeek(Scene sc, float x, float y, float width)
        {
            float pitch = width / 7;
            int today = ((int)sc.Time.DayOfWeek + 6) % 7;
            for (int i = 0; i < 7; i++)
            {
                var r = new RectangleF(x + i * pitch, y, pitch - 4, 38);
                FillRound(sc.G, r, 4, i == today ? sc.S.Primary : sc.S.Rule);
                Center(sc.G, "MTWTFSS"[i].ToString(), r, 23, i == today ? sc.S.Background : sc.S.Ink, "Consolas", FontStyle.Bold);
            }
        }

        private static void ClockDigitalHeader(Scene sc, float m)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float live = .6f + .4f * Pulse(sc.Phase, 3, 0);
            Color tone = s.Primary;
            Dot(g, Fade(tone, (int)(70 * live)), m + 8, 33, 9);
            Dot(g, tone, m + 8, 33, 4);
            string title = sc.Title;
            float limit = (sc.Tall ? sc.W - 2 * m - 24 : sc.W * .5f - m - 24);
            float px = Fit(g, ref title, "Consolas", FontStyle.Bold, 28, 12, limit);
            Write(g, title, m + 26, 33 - px * .62f, px, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Near);
            if (!sc.Tall)
            {
                string date = sc.Time.ToString("ddd d MMM yyyy", Inv).ToUpperInvariant();
                Write(g, date, sc.W - m, 18, 25, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            }
        }

        // Two seven-segment digits of a 00..99 value on a shared ghost "88".
        private static void ClockDigitalPair(Graphics g, float x, float y, float dw, float dh, float t, float gap, int value,
            Color lit, Color dim, float glow)
        {
            var state = g.Save();
            using (var shear = new Matrix(1, 0, -ClockDigitalSkew, 1, ClockDigitalSkew * (y + dh / 2), 0))
                g.MultiplyTransform(shear);
            ClockDigitalGlyph(g, x, y, dw, dh, t, value / 10, lit, dim, glow);
            ClockDigitalGlyph(g, x + dw + gap, y, dw, dh, t, value % 10, lit, dim, glow);
            g.Restore(state);
        }

        private static void ClockDigitalGlyph(Graphics g, float x, float y, float w, float h, float t, int digit, Color lit,
            Color dim, float glow)
        {
            int mask = ClockDigitalMasks[digit];
            using (var off = new GraphicsPath())
            using (var on = new GraphicsPath())
            {
                for (int seg = 0; seg < 7; seg++)
                {
                    PointF[] pts = ClockDigitalSegment(seg, x, y, w, h, t);
                    if ((mask & (1 << seg)) != 0) on.AddPolygon(pts); else off.AddPolygon(pts);
                }
                using (var brush = new SolidBrush(dim)) g.FillPath(brush, off);
                if (on.PointCount == 0) return;
                using (var wide = new Pen(Fade(lit, (int)(22 * glow)), t * .95f) { LineJoin = LineJoin.Round })
                using (var near = new Pen(Fade(lit, (int)(40 * glow)), t * .5f) { LineJoin = LineJoin.Round })
                using (var fill = new SolidBrush(lit))
                {
                    g.DrawPath(wide, on);
                    g.DrawPath(near, on);
                    g.FillPath(fill, on);
                }
            }
        }

        private static PointF[] ClockDigitalSegment(int seg, float x, float y, float w, float h, float t)
        {
            float ht = t / 2, gp = t * .2f;
            switch (seg)
            {
                case 0: return ClockDigitalBar(x, y + ht, w, ht, gp);
                case 6: return ClockDigitalBar(x, y + h / 2, w, ht, gp);
                case 3: return ClockDigitalBar(x, y + h - ht, w, ht, gp);
                case 1: return ClockDigitalPost(x + w - ht, y + ht + gp, y + h / 2 - gp, ht);
                case 5: return ClockDigitalPost(x + ht, y + ht + gp, y + h / 2 - gp, ht);
                case 2: return ClockDigitalPost(x + w - ht, y + h / 2 + gp, y + h - ht - gp, ht);
                default: return ClockDigitalPost(x + ht, y + h / 2 + gp, y + h - ht - gp, ht);
            }
        }
        private static PointF[] ClockDigitalBar(float x, float yc, float w, float ht, float gp)
        {
            float xa = x + ht + gp, xb = x + w - ht - gp;
            return new[] { new PointF(xa, yc), new PointF(xa + ht, yc - ht), new PointF(xb - ht, yc - ht), new PointF(xb, yc),
                new PointF(xb - ht, yc + ht), new PointF(xa + ht, yc + ht) };
        }
        private static PointF[] ClockDigitalPost(float xc, float ya, float yb, float ht)
        {
            return new[] { new PointF(xc, ya), new PointF(xc + ht, ya + ht), new PointF(xc + ht, yb - ht), new PointF(xc, yb),
                new PointF(xc - ht, yb - ht), new PointF(xc - ht, ya + ht) };
        }

        private static void ClockDigitalColon(Graphics g, float cx, float cy, float dh, float r, Color lit, Color dim, bool on, float glow)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float y = cy + i * dh * .2f, x = cx + ClockDigitalSkew * (cy - y);
                ClockDigitalLamp(g, x, y, r, lit, dim, on, glow);
            }
        }
        private static void ClockDigitalColonWide(Graphics g, float cx, float cy, float r, Color lit, Color dim, bool on, float glow)
        {
            for (int i = -1; i <= 1; i += 2) ClockDigitalLamp(g, cx + i * 46, cy, r, lit, dim, on, glow);
        }
        private static void ClockDigitalLamp(Graphics g, float x, float y, float r, Color lit, Color dim, bool on, float glow)
        {
            if (!on) { Dot(g, dim, x, y, r); return; }
            Dot(g, Fade(lit, (int)(30 * glow)), x, y, r * 2);
            Dot(g, Fade(lit, (int)(60 * glow)), x, y, r * 1.45f);
            Dot(g, lit, x, y, r);
        }

        // Thin glowing rule with a slow comet travelling along it.
        private static void ClockDigitalBaseline(Graphics g, Skin s, float x0, float x1, float y, float phase)
        {
            Line(g, Fade(s.Primary, 28), 9, x0, y, x1, y);
            Line(g, Fade(s.Primary, 70), 4, x0, y, x1, y);
            Line(g, s.Primary, 1.6f, x0, y, x1, y);
            float head = x0 + (x1 - x0) * Loop(phase, 2, 0);
            for (int i = 0; i < 14; i++)
            {
                float a = Math.Max(x0, head - (i + 1) * 12), b = Math.Max(x0, head - i * 12);
                if (b > a) Line(g, Fade(Color.White, 200 - i * 14), 2.4f, a, y, b, y);
            }
        }

        // Seconds ruler: one tick per second, elapsed ticks lit, current tick in the secondary colour.
        private static void ClockDigitalRuler(Graphics g, Skin s, int second, float x0, float x1, float y, float tall, int perRow)
        {
            float pitch = (x1 - x0) / perRow, tw = pitch * .55f;
            float rowH = tall + 10;
            for (int i = 0; i < 60; i++)
            {
                int row = i / perRow, col = i % perRow;
                float x = x0 + col * pitch + (pitch - tw) / 2, ty = y + row * rowH;
                bool five = i % 5 == 0;
                float hh = five ? tall : tall * .72f, top = ty + (tall - hh);
                var r = new RectangleF(x, top, tw, hh);
                if (i == second)
                {
                    FillRound(g, RectangleF.Inflate(r, 3, 3), 3, Fade(s.Secondary, 60));
                    FillRound(g, new RectangleF(x, ty - 4, tw, tall + 4), 1.5f, s.Secondary);
                }
                else FillRound(g, r, 1.5f, i < second ? s.Primary : s.Rule);
                if (perRow == 60 && i % 10 == 0)
                    Write(g, i.ToString("00", Inv), x, ty + tall + 4, 16, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
            }
        }
    }
}

