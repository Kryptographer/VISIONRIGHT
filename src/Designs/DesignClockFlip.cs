using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Flip clock: split-flap cards in housings (12-hour), AM/PM tabs, engraved plates and a drifting flip shadow.
        private static void ClockFlip(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            DateTime t = sc.Time;
            int hour = t.Hour % 12 == 0 ? 12 : t.Hour % 12;
            bool pm = t.Hour >= 12, colon = Loop(sc.Phase, 6, 0) < .5f;
            string hh = hour.ToString("00", Inv), mm = t.Minute.ToString("00", Inv), ss = t.Second.ToString("00", Inv);

            if (!sc.Tall)
            {
                float fw = 200, fh = 310, sw = 90, sh = 150, pad = 8, gap = 10, between = 64, sgap = 38;
                float big = 2 * fw + gap + 2 * pad, small = 2 * sw + 6 + 2 * pad;
                float total = 2 * big + between + sgap + small, x0 = (w - total) / 2, y = 70;
                ClockFlipHeader(sc, x0, x0 + total, 22);
                ClockFlipPair(sc, hh, x0, y, fw, fh, pad, gap, s.Ink, 0);
                float mx = x0 + big + between;
                ClockFlipPair(sc, mm, mx, y, fw, fh, pad, gap, s.Ink, 2);
                ClockFlipColon(g, s, x0 + big + between / 2, y + (fh + 2 * pad) / 2, 62, 9, colon);
                float sx = mx + big + sgap;
                FlipCalendar(sc, new RectangleF(sx + 6, y + 6, small - 12, 129));
                ClockFlipPair(sc, ss, sx, y + fh + 2 * pad - (sh + 2 * pad), sw, sh, pad, 6, s.Primary, 4);
                float ly = y + fh + 2 * pad + 12;
                ClockFlipPlate(g, s, new RectangleF(x0 + 6, ly, 70, 30), "AM", !pm ? s.Background : s.Label, 15, !pm);
                ClockFlipPlate(g, s, new RectangleF(x0 + 84, ly, 70, 30), "PM", pm ? s.Background : s.Label, 15, pm);
                ClockFlipPlate(g, s, new RectangleF(mx + 6, ly, 100, 30), "MINUTES", s.Label, 14, false);
                ClockFlipPlate(g, s, new RectangleF(sx + small - 106, ly, 100, 30), "SECONDS", s.Label, 14, false);
            }
            else
            {
                float fw = 203, fh = 360, sw = 138, sh = 240, pad = 8, gap = 10, between = 50;
                float big = 2 * fw + gap + 2 * pad, x0 = (w - big) / 2, y = 78;
                ClockFlipHeader(sc, x0, x0 + big, 22);
                ClockFlipPair(sc, hh, x0, y, fw, fh, pad, gap, s.Ink, 0);
                float my = y + fh + 2 * pad + between;
                ClockFlipColon(g, s, w / 2, my - between / 2, 64, 9, colon, true);
                ClockFlipPair(sc, mm, x0, my, fw, fh, pad, gap, s.Ink, 2);
                float sy = my + fh + 2 * pad + between, small = 2 * sw + 6 + 2 * pad;
                ClockFlipPair(sc, ss, x0, sy, sw, sh, pad, 6, s.Primary, 4);
                float tx = x0 + small + 22, tw = x0 + big - tx;
                ClockFlipPlate(g, s, new RectangleF(tx, sy + 6, tw, 34), "AM", !pm ? s.Background : s.Label, 17, !pm);
                ClockFlipPlate(g, s, new RectangleF(tx, sy + 50, tw, 34), "PM", pm ? s.Background : s.Label, 17, pm);
                FlipCalendar(sc, new RectangleF(tx, sy + 98, tw, 112));
                ClockFlipPlate(g, s, new RectangleF(tx, sy + sh + 2 * pad - 30, tw, 30), "SECONDS", s.Label, 12, false);
            }
        }

        private static void FlipCalendar(Scene sc, RectangleF r)
        {
            FillRound(sc.G, r, 10, sc.S.Panel);
            FillRound(sc.G, new RectangleF(r.X, r.Y, r.Width, 33), 8, sc.S.Primary);
            Center(sc.G, sc.Time.ToString("MMM", Inv).ToUpperInvariant(), new RectangleF(r.X, r.Y, r.Width, 33),
                22, sc.S.Background, "Consolas", FontStyle.Bold);
            FittedLabel(sc.G, sc.Time.Day.ToString("00", Inv), new RectangleF(r.X, r.Y + 33, r.Width, r.Height - 33),
                76, sc.S.Ink, Heavy, FontStyle.Regular, StringAlignment.Center);
        }

        private static void ClockFlipHeader(Scene sc, float left, float right, float y)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            DateTime t = sc.Time;
            string date = t.ToString(sc.Tall ? "ddd d MMM" : "dddd d MMMM yyyy", Inv).ToUpperInvariant();
            string title = sc.Title;
            float dateW = Measure(g, date, "Consolas", FontStyle.Bold, 17) + 56;
            float room = right - left - dateW - 16;
            float px = Fit(g, ref title, "Consolas", FontStyle.Bold, 20, 11, room - 56);
            float titleW = Math.Min(room, Measure(g, title, "Consolas", FontStyle.Bold, px) + 56);
            ClockFlipPlate(g, s, new RectangleF(left, y, titleW, 36), title, s.Ink, px, false);
            ClockFlipPlate(g, s, new RectangleF(right - dateW, y, dateW, 36), date, s.Secondary, 17, false);
        }

        // Engraved plate with screws; `lit` turns it into an illuminated tab.
        private static void ClockFlipPlate(Graphics g, Skin s, RectangleF r, string text, Color ink, float px, bool lit)
        {
            FillRound(g, new RectangleF(r.X, r.Y + 2, r.Width, r.Height), 8, Fade(Color.Black, 70));
            FillRound(g, r, 8, lit ? s.Primary : s.Panel);
            using (var path = Rounded(RectangleF.Inflate(r, -.5f, -.5f), 8))
            using (var edge = new Pen(Fade(Color.White, lit ? 60 : 26), 1)) g.DrawPath(edge, path);
            if (r.Width > 110)
            {
                foreach (float sx in new[] { r.X + 13, r.Right - 13 })
                {
                    Dot(g, s.Rule, sx, r.Y + r.Height / 2, 3.4f);
                    Line(g, Fade(Color.White, 50), 1, sx - 2, r.Y + r.Height / 2 + 2, sx + 2, r.Y + r.Height / 2 - 2);
                }
            }
            var box = new RectangleF(r.X + (r.Width > 110 ? 26 : 4), r.Y, r.Width - (r.Width > 110 ? 52 : 8), r.Height);
            if (!lit) Center(g, text, new RectangleF(box.X, box.Y + 1.5f, box.Width, box.Height), px, Fade(Color.Black, 150), "Consolas", FontStyle.Bold);
            Center(g, text, box, px, ink, "Consolas", FontStyle.Bold);
        }

        // Two flaps in a recessed housing.
        private static void ClockFlipPair(Scene sc, string digits, float x, float y, float fw, float fh, float pad, float gap,
            Color ink, int index)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            var housing = new RectangleF(x, y, 2 * fw + gap + 2 * pad, fh + 2 * pad);
            for (int i = 3; i >= 1; i--)
                FillRound(g, RectangleF.Inflate(new RectangleF(housing.X, housing.Y + 6, housing.Width, housing.Height), i * 2, i * 2), 22 + i * 2,
                    Fade(Color.Black, 24));
            FillRound(g, housing, 22, s.Rule);
            StrokeRound(g, RectangleF.Inflate(housing, -.5f, -.5f), 22, Fade(Color.White, 20), 1);
            for (int i = 0; i < 2; i++)
                ClockFlipFlap(g, s, new RectangleF(x + pad + i * (fw + gap), y + pad, fw, fh), digits.Substring(i, 1), ink, sc.Phase, index + i);
        }

        private static void ClockFlipFlap(Graphics g, Skin s, RectangleF r, string digit, Color ink, float phase, int index)
        {
            float mid = r.Y + r.Height / 2;
            var top = new RectangleF(r.X, r.Y, r.Width, r.Height / 2);
            var bottom = new RectangleF(r.X, mid, r.Width, r.Height / 2);
            using (var shape = Rounded(r, 16))
            {
                GraphicsState state = g.Save();
                g.SetClip(shape);
                Fill(g, r, s.Panel);
                using (var gloss = new LinearGradientBrush(top, Fade(Color.White, 26), Fade(Color.White, 4), LinearGradientMode.Vertical))
                    g.FillRectangle(gloss, top);
                Big(g, digit, r.X + r.Width / 2, r.Y + r.Height * .105f, r.Height * .79f, r.Width * .87f, ink, Flap,
                    FontStyle.Regular, StringAlignment.Center);
                Fill(g, bottom, Fade(Color.Black, 28));
                g.Restore(state);
                state = g.Save();
                g.SetClip(shape);
                using (var below = new LinearGradientBrush(new RectangleF(r.X, mid, r.Width, 46), Fade(Color.Black, 120), Fade(Color.Black, 0),
                    LinearGradientMode.Vertical))
                    g.FillRectangle(below, r.X, mid, r.Width, 46);
                using (var above = new LinearGradientBrush(new RectangleF(r.X, mid - 20, r.Width, 20), Fade(Color.Black, 0), Fade(Color.Black, 60),
                    LinearGradientMode.Vertical))
                    g.FillRectangle(above, r.X, mid - 20, r.Width, 20);
                float band = Pulse(phase, 6, index * .1f) * r.Height / 2;
                if (band > 2)
                    for (int i = 0; i < 16; i++)
                        Fill(g, new RectangleF(r.X, mid, r.Width, band * (1 - i / 16f)), Fade(Color.Black, 4));
                g.Restore(state);
                StrokeRound(g, RectangleF.Inflate(r, -.5f, -.5f), 16, Fade(Color.White, 32), 1);
            }
            Line(g, s.Rule, 4.5f, r.X, mid, r.Right, mid);
            Line(g, Fade(Color.White, 55), 1.2f, r.X + 3, mid + 3.2f, r.Right - 3, mid + 3.2f);
            foreach (float px in new[] { r.X + 2, r.Right - 2 })
            {
                Dot(g, s.Rule, px, mid, 7);
                Dot(g, Mix(s.Label, s.Panel, .35f), px, mid, 4.2f);
                Dot(g, Fade(Color.White, 130), px - 1, mid - 1.2f, 1.5f);
            }
        }

        private static void ClockFlipColon(Graphics g, Skin s, float cx, float cy, float spacing, float r, bool on, bool horizontal)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float x = horizontal ? cx + i * spacing / 2 : cx, y = horizontal ? cy : cy + i * spacing / 2;
                if (on)
                {
                    Dot(g, Fade(s.Primary, 40), x, y, r * 1.9f);
                    Dot(g, s.Primary, x, y, r);
                }
                else Dot(g, Mix(s.Background, s.Primary, .22f), x, y, r);
            }
        }
        private static void ClockFlipColon(Graphics g, Skin s, float cx, float cy, float spacing, float r, bool on)
        {
            ClockFlipColon(g, s, cx, cy, spacing, r, on, false);
        }
    }
}
