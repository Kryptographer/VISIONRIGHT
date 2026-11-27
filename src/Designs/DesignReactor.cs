using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Concentric ring gauge: one 270-degree ring per block around a pulsing core, with a readout list beside it.
        private static void Reactor(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            int n = sc.Count;

            Meter hot = null;
            float sum = 0;
            int ready = 0;
            foreach (Meter m in sc.M)
                if (m.Ready)
                {
                    ready++;
                    sum += m.Level;
                    if (hot == null || m.Level > hot.Level) hot = m;
                }
            float average = ready == 0 ? 0 : sum / ready;

            RectangleF list, head;
            float cx, cy, diameter;
            if (!sc.Tall)
            {
                diameter = h - 36;
                head = new RectangleF(18, 18, 290, h - 36);
                list = new RectangleF(w - 18 - 340, 18, 340, h - 36);
                cx = head.Right + (list.X - head.Right) / 2;
                cy = h / 2;
                ReactorInfoPanel(sc, head, hot, average);
            }
            else
            {
                diameter = w - 36;
                head = new RectangleF(18, 18, w - 36, 168);
                float rowH = n == 0 ? 0 : Math.Min(92, (h - 36 - head.Height - diameter - 36) / n);
                float listH = rowH * n;
                float spare = Math.Max(0, h - 36 - head.Height - diameter - listH);
                float gap = Math.Min(40, spare / 3);
                cx = w / 2;
                cy = head.Bottom + gap + diameter / 2;
                list = new RectangleF(18, cy + diameter / 2 + gap, w - 36, listH);
                ReactorHeader(sc, head, average);
            }
            ReactorCore(sc, cx, cy, diameter / 2, hot);
            ReactorList(sc, list);
        }

        private static Color ReactorColor(Skin s, int i, int n)
        {
            return Mix(s.Primary, s.Secondary, n > 1 ? i / (float)(n - 1) : 0);
        }

        private static void ReactorArc(Graphics g, Pen pen, float cx, float cy, float r, float start, float sweep)
        {
            if (r < 1 || Math.Abs(sweep) < .05f) return;
            g.DrawArc(pen, cx - r, cy - r, r * 2, r * 2, start, sweep);
        }

        private static void ReactorCore(Scene sc, float cx, float cy, float R, Meter hot)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            int n = sc.Count;

            var halo = new RectangleF(cx - R - 6, cy - R - 6, R * 2 + 12, R * 2 + 12);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(halo);
                using (var brush = new PathGradientBrush(path) { CenterColor = Fade(s.Primary, 44), SurroundColors = new[] { Color.Transparent } })
                    g.FillPath(brush, path);
            }

            // Spinning tick ring and fixed bearing marks.
            using (var pen = new Pen(Fade(s.Primary, 190), 5))
            {
                for (int k = 0; k < 48; k++)
                {
                    bool major = k % 6 == 0;
                    pen.Color = major ? Fade(s.Secondary, 230) : Fade(s.Primary, 150);
                    ReactorArc(g, pen, cx, cy, R - 6, p * 360 + k * 7.5f, major ? 5 : 2.6f);
                }
                pen.Width = 2;
                pen.Color = Fade(s.Primary, 70);
                for (int k = 0; k < 6; k++) ReactorArc(g, pen, cx, cy, R - 16, -p * 720 + k * 60, 34);
            }
            using (var pen = new Pen(s.Label, 1))
                for (int k = 0; k < 72; k++)
                {
                    float a = k * 5, inner = R - (k % 6 == 0 ? 28 : 23);
                    pen.Color = Fade(s.Label, k % 6 == 0 ? 190 : 90);
                    g.DrawLine(pen, Polar(cx, cy, inner, a), Polar(cx, cy, R - 20, a));
                }

            float outer = R - 34;
            float floor = R * .32f;
            float pitch = n == 0 ? 0 : Math.Min(34, (outer - floor - 8) / n);
            float thick = Math.Max(3, pitch * .72f);
            float coreR = Math.Max(floor, outer - pitch * n - 8);
            for (int i = 0; i < n; i++)
            {
                Meter m = sc.M[i];
                Color c = ReactorColor(s, i, n);
                float r = outer - pitch * (i + .5f);
                using (var track = new Pen(Fade(s.Rule, 200), thick))
                    ReactorArc(g, track, cx, cy, r, 135, 270);
                if (!m.Ready) continue;
                float sweep = 270 * Math.Max(.01f, m.Level);
                if (m.High)
                    using (var glow = new Pen(Fade(c, (int)(60 + 90 * Pulse(p, 4, i * .13f))), thick + 9) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        ReactorArc(g, glow, cx, cy, r, 135, sweep);
                else
                    using (var glow = new Pen(Fade(c, 36), thick + 5) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        ReactorArc(g, glow, cx, cy, r, 135, sweep);
                using (var fill = new Pen(c, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    ReactorArc(g, fill, cx, cy, r, 135, sweep);
                PointF tip = Polar(cx, cy, r, 135 + sweep);
                Dot(g, Mix(c, Color.White, .75f), tip.X, tip.Y, Math.Max(1.6f, thick * .3f));
            }

            float pulse = Pulse(p, 2, 0);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - coreR * 1.12f, cy - coreR * 1.12f, coreR * 2.24f, coreR * 2.24f);
                using (var brush = new PathGradientBrush(path) { CenterColor = Fade(s.Primary, (int)(110 + 80 * pulse)), SurroundColors = new[] { Color.Transparent } })
                    g.FillPath(brush, path);
            }
            Dot(g, Mix(s.Background, s.Panel, .8f), cx, cy, coreR * .94f);
            using (var pen = new Pen(Fade(s.Primary, (int)(150 + 100 * pulse)), 2.5f))
                g.DrawEllipse(pen, cx - coreR * .94f, cy - coreR * .94f, coreR * 1.88f, coreR * 1.88f);
            using (var pen = new Pen(Fade(s.Secondary, 220), 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                ReactorArc(g, pen, cx, cy, coreR * .82f, p * 720, 46);
                ReactorArc(g, pen, cx, cy, coreR * .82f, p * 720 + 180, 46);
            }
            if (coreR < 38) return;

            float tw = coreR * 1.45f;
            if (hot == null)
            {
                Center(g, "--", new RectangleF(cx - tw / 2, cy - 22, tw, 44), 34, s.Label, Numeral, FontStyle.Regular);
                return;
            }
            Color tone = hot.High ? s.Secondary : s.Ink;
            string name = hot.Short;
            float ns = Fit(g, ref name, "Consolas", FontStyle.Bold, Math.Min(15, coreR * .2f), 8, tw);
            string value = hot.Value;
            float vs = Math.Min(coreR * .7f, 56);
            float fs = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 12, tw);
            string unit = hot.Unit;
            float us = Fit(g, ref unit, "Consolas", FontStyle.Bold, Math.Min(15, coreR * .2f), 8, tw);
            float total = ns * 1.3f + fs * 1.15f + (unit.Length > 0 ? us * 1.3f : 0);
            float y = cy - total / 2;
            Center(g, name, new RectangleF(cx - tw / 2, y, tw, ns * 1.3f), ns, s.Primary, "Consolas", FontStyle.Bold);
            Center(g, value, new RectangleF(cx - tw / 2, y + ns * 1.3f, tw, fs * 1.15f), fs, tone, Numeral, FontStyle.Regular);
            if (unit.Length > 0)
                Center(g, unit, new RectangleF(cx - tw / 2, y + ns * 1.3f + fs * 1.15f, tw, us * 1.3f), us, s.Label, "Consolas", FontStyle.Bold);
        }

        private static void ReactorInfoPanel(Scene sc, RectangleF r, Meter hot, float average)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            FillRound(g, r, 18, Fade(s.Panel, 225));
            StrokeRound(g, r, 18, s.Rule, 1.5f);
            float x = r.X + 22, width = r.Width - 44, y = r.Y + 20;
            Tracked(g, "POWER CORE", x, y, 12, s.Secondary, "Consolas", FontStyle.Bold, 3, StringAlignment.Near);
            string title = sc.Title.ToUpperInvariant();
            float ts = Fit(g, ref title, Condensed, FontStyle.Regular, 40, 16, width);
            Write(g, title, x - 1, y + 20 + (40 - ts) * .4f, ts, s.Ink, Condensed, FontStyle.Regular, StringAlignment.Near);
            Line(g, s.Rule, 1, x, y + 76, x + width, y + 76);
            Write(g, sc.Clock, x - 2, y + 88, 54, s.Primary, Numeral, FontStyle.Regular, StringAlignment.Near);
            Tracked(g, sc.Date, x, y + 152, 15, s.Label, "Consolas", FontStyle.Bold, 2, StringAlignment.Near);
            Line(g, s.Rule, 1, x, y + 186, x + width, y + 186);

            Tracked(g, "AVG LOAD", x, y + 198, 11, s.Label, "Consolas", FontStyle.Bold, 2, StringAlignment.Near);
            string pct = ((int)Math.Round(average * 100)).ToString(Inv);
            float vw = Write(g, pct, x - 1, y + 212, 56, hot != null && hot.High ? s.Secondary : s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
            Write(g, "%", x + vw, y + 240, 20, s.Primary, Numeral, FontStyle.Regular, StringAlignment.Near);
            int cells = 18;
            float cw = width / cells;
            for (int k = 0; k < cells; k++)
            {
                bool on = (k + .5f) / cells <= average;
                Fill(g, new RectangleF(x + k * cw, y + 280, cw - 2.5f, 12), on ? Mix(sc.S.Primary, sc.S.Secondary, k / (float)(cells - 1)) : s.Rule);
            }
            Tracked(g, sc.Blocks, x, r.Bottom - 40, 12, s.Label, "Consolas", FontStyle.Bold, 2, StringAlignment.Near);
            Dot(g, sc.Live ? s.Primary : s.Secondary, r.Right - 30, r.Bottom - 32, 5 + 1.5f * Pulse(sc.Phase, 3, 0));
        }

        private static void ReactorHeader(Scene sc, RectangleF r, float average)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            FillRound(g, r, 18, Fade(s.Panel, 225));
            StrokeRound(g, r, 18, s.Rule, 1.5f);
            float x = r.X + 20, width = r.Width - 40;
            string title = sc.Title.ToUpperInvariant();
            float ts = Fit(g, ref title, Condensed, FontStyle.Regular, 36, 16, width);
            Write(g, title, x - 1, r.Y + 12 + (36 - ts) * .4f, ts, s.Ink, Condensed, FontStyle.Regular, StringAlignment.Near);
            Line(g, s.Rule, 1, x, r.Y + 62, x + width, r.Y + 62);
            Write(g, sc.Clock, x - 2, r.Y + 72, 62, s.Primary, Numeral, FontStyle.Regular, StringAlignment.Near);
            Tracked(g, sc.Date, r.Right - 20, r.Y + 78, 15, s.Label, "Consolas", FontStyle.Bold, 2, StringAlignment.Far);
            Tracked(g, sc.Blocks, r.Right - 20, r.Y + 102, 11, s.Label, "Consolas", FontStyle.Bold, 2, StringAlignment.Far);
            Tracked(g, "AVG " + ((int)Math.Round(average * 100)).ToString(Inv) + "%", r.Right - 20, r.Y + 124, 14, s.Secondary, "Consolas", FontStyle.Bold, 2, StringAlignment.Far);
        }

        private static void ReactorList(Scene sc, RectangleF area)
        {
            int n = sc.Count;
            if (n == 0) return;
            float rowH = Math.Min(sc.Tall ? 92 : 72, area.Height / n);
            float top = sc.Tall ? area.Y : area.Y + (area.Height - rowH * n) / 2;
            for (int i = 0; i < n; i++)
                ReactorRow(sc, sc.M[i], new RectangleF(area.X, top + i * rowH, area.Width, rowH), ReactorColor(sc.S, i, n));
        }

        private static void ReactorRow(Scene sc, Meter m, RectangleF row, Color c)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF r = new RectangleF(row.X, row.Y + 2, row.Width, row.Height - 4);
            if (r.Height < 14) return;
            bool roomy = r.Height >= 52;
            FillRound(g, r, 10, Fade(s.Panel, 190));
            FillRound(g, new RectangleF(r.X, r.Y + 6, 5, r.Height - 12), 2.5f, m.Ready ? c : Fade(c, 90));
            float x = r.X + 18, right = r.Right - 14;
            float vs = Math.Min(36, r.Height * (roomy ? .5f : .62f));
            string unit = m.Ready ? m.Unit : "";
            float us = Math.Max(10, vs * .38f);
            float uw = unit.Length > 0 ? Measure(g, unit, "Consolas", FontStyle.Bold, us) + 4 : 0;
            string value = m.Value;
            float maxValue = (right - x) * .5f;
            float fs = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 12, Math.Max(20, maxValue - uw));
            float vy = r.Y + (roomy ? 5 : (r.Height - fs * 1.25f) / 2 - 1);
            Color tone = m.High ? s.Secondary : m.Ready ? s.Ink : s.Label;
            float vw = Measure(g, value, Numeral, FontStyle.Regular, fs);
            Write(g, value, right - uw, vy, fs, tone, Numeral, FontStyle.Regular, StringAlignment.Far);
            if (unit.Length > 0)
                Write(g, unit, right + 2, vy + fs * .78f - us * .62f, us, c, "Consolas", FontStyle.Bold, StringAlignment.Far);

            float nameW = Math.Max(30, right - x - vw - uw - 12);
            string name = m.Name;
            float nsize = roomy ? 16 : Math.Min(15, r.Height * .42f);
            float ns = Fit(g, ref name, Semibold, FontStyle.Regular, nsize, 9, nameW);
            Write(g, name, x, r.Y + (roomy ? 8 : (r.Height - ns * 1.3f) / 2 - 1), ns, m.Ready ? s.Ink : s.Label, Semibold, FontStyle.Regular, StringAlignment.Near);
            if (roomy)
            {
                string detail = m.State + (m.Ready ? "  /  MAX " + m.Scale : "");
                string d2 = detail;
                float ds = Fit(g, ref d2, "Consolas", FontStyle.Bold, 11, 8, nameW);
                Write(g, d2, x, r.Y + 8 + ns * 1.3f, ds, m.High ? s.Secondary : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                var bar = new RectangleF(x, r.Bottom - 14, right - x, 5);
                FillRound(g, bar, 2.5f, s.Rule);
                if (m.Ready)
                {
                    float peak = bar.X + bar.Width * m.Peak;
                    FillRound(g, new RectangleF(bar.X, bar.Y, Math.Max(5, bar.Width * m.Level), 5), 2.5f, c);
                    Fill(g, new RectangleF(peak - 1, bar.Y - 2, 2, 9), Fade(s.Ink, 170));
                }
            }
            else if (m.Ready)
            {
                var bar = new RectangleF(x, r.Bottom - 6, right - x, 3);
                FillRound(g, bar, 1.5f, s.Rule);
                FillRound(g, new RectangleF(bar.X, bar.Y, Math.Max(3, bar.Width * m.Level), 3), 1.5f, c);
            }
        }
    }
}
