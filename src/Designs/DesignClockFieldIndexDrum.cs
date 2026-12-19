using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void ClockIndexDrum(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, left = 22;
            float bay = sc.Tall ? w - 44 : w * .72f - 30;
            Fill(g, new RectangleF(left, 18, 53, 26), s.Primary);
            Center(g, "D.06", new RectangleF(left, 18, 53, 26), 16, s.Background, FieldGrot, FontStyle.Regular);
            Tracked(g, "COUNTER ASSEMBLY", left + 65, 22, 14, s.Secondary, FieldNarrow, FontStyle.Bold, 1.8f, StringAlignment.Near);
            FittedLabel(g, sc.Title, new RectangleF(left - 2, 46, bay, sc.Tall ? 61 : 57), 49,
                s.Ink, FieldNarrow, FontStyle.Bold);
            float y = sc.Tall ? 123 : 117;
            float drumH = sc.Tall ? Math.Min(190, h * .14f) : h * .48f;
            if (sc.Tall)
            {
                for (int i = 0; i < 3; i++)
                {
                    DrumAxle(sc, new RectangleF(left, y, bay, drumH), 2 * i, 2);
                    y += drumH + 10;
                }
            }
            else
            {
                DrumAxle(sc, new RectangleF(left, y, bay, drumH), 0, 6);
                y += drumH + 14;
            }
            float lower = sc.Tall ? Math.Min(77, h * .067f) : h - y - 16;
            DrumDrive(sc, new RectangleF(left, y, bay, lower));
            float mx = sc.Tall ? left : left + bay + 30;
            float my = sc.Tall ? y + lower + 22 : 22;
            float mw = w - mx - left;
            if (!sc.Tall) Line(g, s.Rule, 1, mx - 14, my, mx - 14, h - 22);
            FittedLabel(g, "SERVICE PORTS", new RectangleF(mx, my, mw - 66, 30), 21, s.Ink, FieldNarrow, FontStyle.Bold);
            FittedLabel(g, sc.Count.ToString("00", Inv) + " / IN", new RectangleF(mx + mw - 66, my, 66, 30), 13,
                s.Secondary, FieldMono, FontStyle.Regular, StringAlignment.Far);
            FieldReadings(sc, new RectangleF(mx, my + 39, mw, h - my - 58), sc.Count > 3 ? 2 : 1);
        }

        private static int DrumNeighbor(DateTime t, int index, int n, int dir)
        {
            if (index == 1) return ((t.Hour + 24 + dir) % 24) % 10;
            int modulo = index == 0 ? 3 : (index & 1) == 0 ? 6 : 10;
            return (n + modulo + dir) % modulo;
        }

        private static void DrumAxle(Scene sc, RectangleF r, int first, int count)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float mid = r.Y + r.Height * .51f, cap = count == 2 ? r.Width * .13f : r.Width * .042f;
            float gap = Math.Min(17, r.Width * .022f), rim = count == 2 ? 10 : 9;
            float x = r.X + cap, dy = r.Y + 24, dh = r.Height - 44;
            float pitch = (r.Width - 2 * cap - (count / 2 - 1) * gap) / count;
            string number = sc.Time.ToString("HHmmss", Inv);
            using (var shell = Chamfer(r, 12))
            using (var metal = new SolidBrush(s.Panel))
            using (var edge = new Pen(s.Rule, 1.3f))
            {
                g.FillPath(metal, shell); g.DrawPath(edge, shell);
            }
            Fill(g, new RectangleF(x - 6, dy - 4, r.Width - 2 * cap + 12, dh + 8), Hex(0x0C1010));
            Line(g, s.Rule, 9, r.Left + 7, mid, r.Right - 7, mid);
            Line(g, s.Label, 1, r.Left + 7, mid - 3, r.Right - 7, mid - 3);
            for (int i = 0; i < count; i++)
            {
                if (i > 0 && (i & 1) == 0)
                {
                    float cy = dy + dh / 2;
                    Dot(g, s.Primary, x + gap / 2, cy - dh * .075f, 3.2f);
                    Dot(g, s.Primary, x + gap / 2, cy + dh * .075f, 3.2f);
                    x += gap;
                }
                int idx = first + i, digit = number[idx] - '0';
                var wheel = new RectangleF(x + 2, dy, pitch - 4, dh);
                Color face = idx >= 4 ? Hex(0xE2C8A4) : Hex(0xD6DCD1);
                using (var finish = new LinearGradientBrush(wheel, s.Rule, face, LinearGradientMode.Vertical))
                {
                    finish.InterpolationColors = new ColorBlend {
                        Colors = new[] { Hex(0x2C3434), Hex(0x79837F), face, Mix(face, Color.White, .30f),
                            Mix(face, s.Rule, .17f), Hex(0x6E756D), Hex(0x272E2C) },
                        Positions = new[] { 0f, .10f, .31f, .48f, .72f, .92f, 1f } };
                    g.FillRectangle(finish, wheel);
                }
                Line(g, Fade(Color.White, 82), 1, wheel.X + 1, dy + 3, wheel.X + 1, wheel.Bottom - 3);
                float nx = wheel.X + rim, nw = wheel.Width - 2 * rim;
                float typeH = dh * (count == 2 ? .59f : .53f), typeW = Math.Min(nw * .84f, typeH * 1.06f);
                FieldDie(g, number[idx], new RectangleF(nx + (nw - typeW) / 2, dy + (dh - typeH) / 2, typeW, typeH), Hex(0x1B2221));
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    RectangleF ghost = new RectangleF(nx + nw * .16f, dy + dh * (dir < 0 ? -.035f : .91f), nw * .68f, dh * .121f);
                    var state = g.Save();
                    try
                    {
                        g.SetClip(wheel, CombineMode.Intersect);
                        FieldDie(g, (char)('0' + DrumNeighbor(sc.Time, idx, digit, dir)), ghost, Hex(0x424B46));
                    }
                    finally { g.Restore(state); }
                }
                if ((i & 1) == 0)
                {
                    string unit = idx == 0 ? "HOURS" : idx == 2 ? "MINUTES" : "SECONDS";
                    Center(g, unit, new RectangleF(x, r.Y + 1, 2 * pitch, 22), 12, s.Label, FieldMono, FontStyle.Bold);
                    float rx = x + pitch;
                    Shape(g, s.Primary, new PointF(rx, wheel.Bottom + 1), new PointF(rx - 4, wheel.Bottom + 8),
                        new PointF(rx + 4, wheel.Bottom + 8));
                }
                x += pitch;
            }
            foreach (float cx in new[] { r.Left + cap * .44f, r.Right - cap * .44f })
            {
                float b = Math.Min(14, cap * .30f);
                Dot(g, Hex(0x111615), cx, mid, b);
                Dot(g, s.Rule, cx, mid, b * .76f);
                Line(g, s.Secondary, 2, cx - b * .39f, mid + b * .33f, cx + b * .39f, mid - b * .33f);
                Line(g, s.Rule, 1, cx, r.Y + 13, cx, mid - b - 5);
            }
        }

        private static void DrumDrive(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float cx = r.X + 25, cy = r.Y + r.Height / 2, rad = Math.Min(22, r.Height * .34f);
            using (var rim = new Pen(s.Rule, 2))
                g.DrawEllipse(rim, cx - rad, cy - rad, 2 * rad, 2 * rad);
            using (var teeth = new Pen(s.Secondary, 2))
                for (int i = 0; i < 12; i++)
                {
                    float a = sc.Phase * 360 + 30 * i;
                    g.DrawLine(teeth, Polar(cx, cy, rad * .73f, a), Polar(cx, cy, rad * .9f, a));
                }
            PointF pin = Polar(cx, cy, rad * .51f, sc.Phase * 360);
            float end = cx + rad + 24 + (pin.X - cx) * .75f;
            Line(g, s.Rule, 5, cx + rad, cy, cx + rad + 44, cy);
            Line(g, s.Primary, 3.2f, pin.X, pin.Y, end, cy);
            Dot(g, s.Ink, pin.X, pin.Y, 3);
            Fill(g, new RectangleF(end - 3, cy - 5, 6, 10), s.Primary);
            float tx = r.X + 112;
            FittedLabel(g, "LOCAL  /  24 H", new RectangleF(tx, cy - 26, r.Width - 116, 23), 17, s.Label, FieldMono, FontStyle.Bold);
            FittedLabel(g, sc.Time.ToString("ddd, dd MMM yyyy", Inv).ToUpperInvariant(),
                new RectangleF(tx, cy, r.Width - 116, 28), 21, s.Ink, FieldNarrow, FontStyle.Bold);
            if (!sc.Tall && r.Width > 630)
            {
                float start = r.Right - 207;
                for (int k = 0; k < 24; k++)
                    Fill(g, new RectangleF(start + k * 8.6f, cy - 26, 6, k % 6 == 0 ? 15 : 10),
                        k == sc.Time.Hour ? s.Primary : k < sc.Time.Hour ? s.Secondary : s.Rule);
                float ay = cy + 10;
                using (var edge = new Pen(s.Label, 1.15f))
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        g.DrawLines(edge, new[] {new PointF(start, ay + 2 * j), new PointF(start + 24, ay + 2 * j),
                            new PointF(start + 24, ay + 5 * j), new PointF(start + 48, ay + 5 * j), new PointF(start + 54, ay + 10 * j),
                            new PointF(start + 125, ay + 10 * j), new PointF(start + 132, ay + 6 * j), new PointF(start + 174, ay + 6 * j),
                            new PointF(start + 174, ay + 3 * j), new PointF(r.Right - 4, ay + 3 * j)});
                    }
                    for (int k = 0; k < 8; k++) g.DrawLine(edge, start + 58 + k * 9, ay + 9, start + 64 + k * 9, ay - 9);
                }
                using (var axis = new Pen(s.Primary, 1) { DashPattern = new[] { 9f, 3f, 2f, 3f } })
                    g.DrawLine(axis, start, ay, r.Right, ay);
            }
        }
    }
}
