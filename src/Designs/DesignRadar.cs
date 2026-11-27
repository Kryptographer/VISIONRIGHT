using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Sonar scope: one blip per block (bearing = slot, range = load) lit by a sweep that turns once per cycle.
        private static void Radar(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            float cx, cy, r;
            RectangleF table;
            if (sc.Tall)
            {
                float d = w - 36;
                r = d / 2 - 16;
                cx = w / 2;
                cy = 112 + 8 + d / 2;
                table = RectangleF.FromLTRB(18, cy + d / 2 + 4, w - 18, h - 18);
                RadarHeaderTall(sc);
            }
            else
            {
                float d = h - 36;
                r = d / 2 - 16;
                cx = 18 + d / 2;
                cy = h / 2;
                table = RectangleF.FromLTRB(18 + d + 24, 18, w - 18, h - 18);
                RadarHeaderWide(sc, table);
                table = RectangleF.FromLTRB(table.X, table.Y + 76, table.Right, table.Bottom);
            }
            RadarScope(sc, cx, cy, r);
            RadarTable(sc, table);
        }

        private static float RadarBearing(int i, int n) { return (22 + i * 360f / Math.Max(1, n)) % 360; }

        private static void RadarHeaderWide(Scene sc, RectangleF t)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float cw = Write(g, sc.Clock, t.Right, 10, 38, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, Heavy, FontStyle.Regular, 32, 14, t.Width - cw - 24);
            Write(g, title, t.X - 2, t.Y + (32 - size) * .5f - 2, size, s.Ink, Heavy, FontStyle.Regular, StringAlignment.Near);
            Tracked(g, "CONTACTS", t.X, t.Y + 52, 13, s.Primary, "Consolas", FontStyle.Bold, 3, StringAlignment.Near);
            Write(g, sc.Date + "   " + sc.Blocks, t.Right, t.Y + 50, 14, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            Line(g, s.Rule, 1, t.X, t.Y + 72, t.Right, t.Y + 72);
            Line(g, s.Primary, 2, t.X, t.Y + 72, t.X + 90, t.Y + 72);
        }

        private static void RadarHeaderTall(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, Heavy, FontStyle.Regular, 32, 14, sc.W - 36);
            Write(g, title, 16, 14 + (32 - size) * .5f, size, s.Ink, Heavy, FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Clock, 14, 54, 38, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Date, sc.W - 18, 56, 14, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            Write(g, sc.Blocks, sc.W - 18, 76, 14, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Far);
        }

        private static void RadarScope(Scene sc, float cx, float cy, float r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float sweep = sc.Phase * 360;
            var disc = new RectangleF(cx - r, cy - r, r * 2, r * 2);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(disc);
                using (var brush = new PathGradientBrush(path) { CenterColor = Mix(s.Panel, s.Primary, .12f), SurroundColors = new[] { Fade(s.Panel, 235) } })
                    g.FillPath(brush, path);
            }
            using (var pen = new Pen(Fade(s.Rule, 230), 1))
                for (int q = 1; q <= 4; q++)
                {
                    float rr = r * q / 4;
                    g.DrawEllipse(pen, cx - rr, cy - rr, rr * 2, rr * 2);
                }
            Line(g, Fade(s.Rule, 230), 1, cx - r, cy, cx + r, cy);
            Line(g, Fade(s.Rule, 230), 1, cx, cy - r, cx, cy + r);
            using (var pen = new Pen(Fade(s.Primary, 150), 2)) g.DrawEllipse(pen, disc);
            for (int q = 1; q <= 4; q++)
            {
                PointF lp = Polar(cx, cy, r * q / 4, -45);
                Write(g, (q * 25).ToString(Inv), lp.X + 2, lp.Y - 12, 10, Fade(s.Label, 200), "Consolas", FontStyle.Regular, StringAlignment.Near);
            }
            string[] cardinal = { "N", "E", "S", "W" };
            for (int a = 0; a < 360; a += 10)
            {
                float ang = a - 90;
                bool major = a % 30 == 0;
                using (var pen = new Pen(major ? s.Primary : Fade(s.Primary, 130), major ? 2 : 1))
                    g.DrawLine(pen, Polar(cx, cy, r, ang), Polar(cx, cy, r + (major ? 8 : 4), ang));
                if (major)
                {
                    string text = a % 90 == 0 ? cardinal[a / 90] : a.ToString("000", Inv);
                    PointF lp = Polar(cx, cy, r + 18, ang);
                    Center(g, text, new RectangleF(lp.X - 16, lp.Y - 8, 32, 16), 11, a % 90 == 0 ? s.Ink : s.Label, "Consolas", FontStyle.Bold);
                }
            }

            const int slices = 26;
            for (int i = slices; i >= 1; i--)
                using (var brush = new SolidBrush(Fade(s.Primary, 4)))
                    g.FillPie(brush, disc.X, disc.Y, disc.Width, disc.Height, sweep - 90 - i * 2.4f, i * 2.4f);
            PointF tip = Polar(cx, cy, r, sweep - 90);
            Line(g, Fade(s.Primary, 70), 7, cx, cy, tip.X, tip.Y);
            Line(g, Mix(s.Primary, Color.White, .45f), 2, cx, cy, tip.X, tip.Y);

            int n = sc.Count;
            for (int i = 0; i < n; i++) RadarBlip(sc, sc.M[i], cx, cy, r, RadarBearing(i, n), sweep);
            Dot(g, s.Primary, cx, cy, 3);
        }

        private static float RadarAge(float sweep, float bearing)
        {
            float d = (sweep - bearing) % 360;
            if (d < 0) d += 360;
            return d / 360;
        }

        private static void RadarBlip(Scene sc, Meter m, float cx, float cy, float r, float bearing, float sweep)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (!m.Ready) return;
            Color c = m.High ? s.Secondary : s.Primary;
            float age = RadarAge(sweep, bearing);
            int alpha = Math.Max(90, (int)(255 * Math.Pow(1 - age, 1.5)));
            float[] trail = Buckets(m, 10);
            for (int k = 0; k < 9; k++)
            {
                if (trail[k] < 0) continue;
                int back = 9 - k;
                PointF tp = Polar(cx, cy, Math.Max(.05f, trail[k]) * r, bearing - 90 - back * 3.2f);
                Dot(g, Fade(c, (int)(alpha * .5f * (1 - back / 10f))), tp.X, tp.Y, 1.2f + 2.2f * (1 - back / 9f));
            }
            PointF p = Polar(cx, cy, Math.Max(.05f, m.Level) * r, bearing - 90);
            float size = m.High ? 7 : 5;
            Dot(g, Fade(c, alpha / 5), p.X, p.Y, size * 3);
            if (age < .12f)
            {
                float t = age / .12f;
                using (var pen = new Pen(Fade(c, (int)(220 * (1 - t))), 1.5f))
                    g.DrawEllipse(pen, p.X - size - t * 12, p.Y - size - t * 12, (size + t * 12) * 2, (size + t * 12) * 2);
            }
            if (m.High)
            {
                float pu = Pulse(sc.Phase, 6, 0);
                using (var pen = new Pen(Fade(c, (int)(230 - 150 * pu)), 2))
                    g.DrawEllipse(pen, p.X - size - 5 - 8 * pu, p.Y - size - 5 - 8 * pu, (size + 5 + 8 * pu) * 2, (size + 5 + 8 * pu) * 2);
            }
            Dot(g, Fade(c, alpha), p.X, p.Y, size);
            Dot(g, Fade(Color.White, alpha / 2), p.X, p.Y, size * .4f);
            bool right = p.X >= cx;
            Write(g, m.Tag, p.X + (right ? size + 4 : -size - 4), p.Y - 8, 13, Fade(s.Ink, Math.Max(190, alpha)), "Consolas", FontStyle.Bold,
                right ? StringAlignment.Near : StringAlignment.Far);
        }

        private static void RadarTable(Scene sc, RectangleF t)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            int n = sc.Count;
            float footer = 34;
            float sweep = sc.Phase * 360;
            int alerts = 0;
            foreach (Meter m in sc.M) if (m.High) alerts++;
            float fy = t.Bottom - 22;
            Line(g, s.Rule, 1, t.X, fy - 8, t.Right, fy - 8);
            string status = "SWEEP " + ((int)sweep).ToString("000", Inv) + "\u00B0   CONTACTS " + n.ToString("00", Inv) + "   ALERTS " + alerts.ToString("00", Inv);
            string shown = status;
            float fs = Fit(g, ref shown, "Consolas", FontStyle.Bold, 14, 9, t.Width);
            Write(g, shown, t.X, fy, fs, alerts > 0 ? s.Secondary : s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Near);
            if (n == 0) return;
            float top = t.Y + (sc.Tall ? 8 : 0);
            float avail = t.Bottom - footer - top - 6;
            float cap = sc.Tall ? 104 : n <= 3 ? 80 : 64;
            float rh = Math.Min(cap, avail / n);
            if (rh < 12) return;
            bool two = sc.Tall && rh >= 64;
            float gap = Math.Max(2, Math.Min(8, rh * .1f));
            for (int i = 0; i < n; i++)
                RadarRow(sc, sc.M[i], new RectangleF(t.X, top + i * rh, t.Width, rh - gap), RadarBearing(i, n), sweep, two);
            float traceTop = top + n * rh + 10;
            float traceH = Math.Min(sc.Tall ? 300 : 220, fy - 12 - traceTop);
            if (traceH >= 80) RadarTrace(sc, new RectangleF(t.X, traceTop, t.Width, traceH));
        }

        // Overlaid 60 s history of every block under the contacts.
        private static void RadarTrace(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            FillRound(g, r, 10, Fade(s.Panel, 200));
            Tracked(g, "HISTORY  60 S", r.X + 14, r.Y + 10, 11, s.Label, "Consolas", FontStyle.Bold, 2, StringAlignment.Near);
            var plot = RectangleF.FromLTRB(r.X + 14, r.Y + 34, r.Right - 40, r.Bottom - 14);
            for (int q = 0; q <= 4; q++)
            {
                float gy = plot.Bottom - plot.Height * q / 4;
                Line(g, Fade(s.Rule, q == 0 ? 255 : 170), 1, plot.X, gy, plot.Right, gy);
            }
            Color[] tint = { s.Primary, Mix(s.Primary, Color.White, .55f), Mix(s.Primary, s.Secondary, .45f), Mix(s.Primary, s.Background, .35f) };
            for (int i = 0; i < sc.Count; i++)
            {
                Meter m = sc.M[i];
                if (!m.Ready) continue;
                Color c = m.High ? s.Secondary : tint[i % tint.Length];
                PointF head;
                if (Spark(g, m, plot, Fade(c, 235), 2f, Color.Transparent, out head))
                    Write(g, m.Tag, head.X + 5, head.Y - 8, 12, c, "Consolas", FontStyle.Bold, StringAlignment.Near);
            }
        }

        private static void RadarRow(Scene sc, Meter m, RectangleF row, float bearing, float sweep, bool two)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float age = RadarAge(sweep, bearing);
            Color c = !m.Ready ? s.Label : m.High ? s.Secondary : s.Primary;
            FillRound(g, row, Math.Min(10, row.Height / 3), Fade(s.Panel, 220));
            Fill(g, new RectangleF(row.X, row.Y + 3, 4, row.Height - 6), Fade(c, Math.Max(70, (int)(255 * Math.Pow(1 - age, 1.5)))));
            float tagH = Math.Min(26, row.Height * .7f), tagY = row.Y + (two ? 10 : (row.Height - tagH) / 2);
            var chip = new RectangleF(row.X + 12, tagY, Math.Min(38, tagH * 1.5f), tagH);
            FillRound(g, chip, 5, c);
            Center(g, m.Tag, chip, Math.Max(9, tagH * .5f), s.Background, "Consolas", FontStyle.Bold);
            float vs = two ? 32 : Math.Max(12, Math.Min(44, row.Height * .58f));
            string value = m.Ready ? m.Value : "--";
            string unit = m.Ready ? m.Unit : "";
            float us = Math.Max(9, vs * .42f);
            float uw = Measure(g, unit, Semibold, FontStyle.Regular, us);
            float maxValue = row.Width * (two ? .42f : .3f);
            float vsz = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 9, maxValue - uw);
            float usz = Math.Min(us, vsz * .6f);
            float ux = row.Right - 12;
            float vy = two ? row.Y + 6 : row.Y + (row.Height - vsz * 1.2f) / 2;
            if (unit.Length > 0)
            {
                Write(g, unit, ux, vy + .93f * (vsz - usz), usz, s.Label, Semibold, FontStyle.Regular, StringAlignment.Far);
                ux -= Measure(g, unit, Semibold, FontStyle.Regular, usz) - 4;
            }
            Write(g, value, ux, vy, vsz, m.High ? s.Secondary : s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
            float vwidth = Measure(g, value, Numeral, FontStyle.Regular, vsz) + uw + 16;
            float nx = chip.Right + 12;
            string name = m.Name.ToUpperInvariant();
            string range = m.Ready ? "RNG " + Math.Round(m.Level * 100).ToString("00", Inv) : "RNG --";
            string brg = "BRG " + ((int)Math.Round(bearing)).ToString("000", Inv);
            if (two)
            {
                float ns = Fit(g, ref name, Semibold, FontStyle.Regular, 20, 11, row.Right - vwidth - 12 - nx);
                Write(g, name, nx, row.Y + 8 + (20 - ns) * .5f, ns, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                float ly = row.Bottom - 28;
                Write(g, brg + "\u00B0   " + range, nx, ly, 13, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
                float bx = nx + 190, bw = row.Right - 14 - bx;
                if (bw > 30)
                {
                    FillRound(g, new RectangleF(bx, ly + 7, bw, 5), 2.5f, s.Rule);
                    if (m.Ready) FillRound(g, new RectangleF(bx, ly + 7, Math.Max(5, bw * m.Level), 5), 2.5f, c);
                }
            }
            else
            {
                float fsz = Math.Max(9, Math.Min(18, row.Height * .5f));
                bool wide = row.Width >= 600;
                float colW = fsz * 6.8f;
                float cols = wide ? colW * 2 + 24 : colW + 12;
                float ns = Fit(g, ref name, Semibold, FontStyle.Regular, Math.Max(10, Math.Min(28, row.Height * .5f)), 9,
                    Math.Max(20, row.Right - vwidth - cols - nx - 8));
                float ty = row.Y + (row.Height - ns * 1.2f) / 2;
                Write(g, name, nx, ty, ns, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                float cy = row.Y + (row.Height - fsz * 1.2f) / 2;
                float rx = row.Right - vwidth - colW - 8;
                Write(g, range, rx, cy, fsz, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
                if (wide) Write(g, brg + "\u00B0", rx - colW - 12, cy, fsz, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
            }
        }
    }
}
