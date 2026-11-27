using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string BentoText = "Segoe UI Semibold,Segoe UI";

        // Light bento grid: a treemap of tiles with different widgets (hero, donut, progress, histogram).
        private static void Bento(Scene sc)
        {
            float top = BentoHeader(sc);
            int n = sc.Count;
            if (n == 0) return;
            var area = RectangleF.FromLTRB(16, top, sc.W - 16, sc.H - 16);
            var weights = new float[n];
            for (int i = 0; i < n; i++) weights[i] = i == 0 ? 2f : i == 1 ? 1.4f : 1f;
            var tiles = new RectangleF[n];
            BentoSplit(area, 0, n, weights, tiles);
            for (int i = 0; i < n; i++) BentoTile(sc, sc.M[i], tiles[i], i);
        }

        private static void BentoSplit(RectangleF area, int from, int to, float[] weights, RectangleF[] result)
        {
            if (to <= from) return;
            if (to - from == 1) { result[from] = area; return; }
            float total = 0;
            for (int k = from; k < to; k++) total += weights[k];
            int cut = from + 1;
            float acc = 0, best = float.MaxValue;
            for (int k = from; k < to - 1; k++)
            {
                acc += weights[k];
                float d = Math.Abs(acc - total / 2);
                if (d < best) { best = d; cut = k + 1; }
            }
            float lead = 0;
            for (int k = from; k < cut; k++) lead += weights[k];
            float frac = lead / total;
            const float gap = 12;
            if (area.Width >= area.Height)
            {
                float lw = Math.Max(1, (area.Width - gap) * frac);
                BentoSplit(new RectangleF(area.X, area.Y, lw, area.Height), from, cut, weights, result);
                BentoSplit(new RectangleF(area.X + lw + gap, area.Y, Math.Max(1, area.Width - lw - gap), area.Height), cut, to, weights, result);
            }
            else
            {
                float lh = Math.Max(1, (area.Height - gap) * frac);
                BentoSplit(new RectangleF(area.X, area.Y, area.Width, lh), from, cut, weights, result);
                BentoSplit(new RectangleF(area.X, area.Y + lh + gap, area.Width, Math.Max(1, area.Height - lh - gap)), cut, to, weights, result);
            }
        }

        private static float BentoHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            float hh = sc.Tall ? 104 : 56;
            // Bento glyph: four rounded squares.
            float gy = sc.Tall ? 18 : 12;
            FillRound(g, new RectangleF(18, gy, 14, 14), 4, s.Primary);
            FillRound(g, new RectangleF(35, gy, 14, 14), 4, s.Secondary);
            FillRound(g, new RectangleF(18, gy + 17, 14, 14), 4, s.Secondary);
            FillRound(g, new RectangleF(35, gy + 17, 14, 14), 4, s.Primary);
            string title = sc.Title;
            float tx = 62;
            float maxTitle = sc.Tall ? w - tx - 16 : w * .5f;
            float size = Fit(g, ref title, "Segoe UI", FontStyle.Bold, sc.Tall ? 32 : 30, 14, maxTitle);
            Write(g, title, tx - 2, gy + 15 - size * .62f, size, s.Ink, "Segoe UI", FontStyle.Bold, StringAlignment.Near);
            Color chip = sc.Live ? s.Panel : Mix(s.Secondary, s.Panel, .8f);
            string date = sc.Date;
            float dsz = 14;
            float dw = Measure(g, date, BentoText, FontStyle.Regular, dsz) + 28;
            if (sc.Tall)
            {
                Write(g, sc.Clock, 14, 56, 40, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
                var pill = new RectangleF(w - 16 - dw, 62, dw, 30);
                FillRound(g, pill, 15, chip);
                Dot(g, sc.Live ? s.Primary : s.Secondary, pill.X + 13, pill.Y + 15, 3.5f + 1.5f * Pulse(sc.Phase, 4, 0));
                Write(g, date, pill.X + 22, pill.Y + 6, dsz, s.Label, BentoText, FontStyle.Regular, StringAlignment.Near);
            }
            else
            {
                float cw = Write(g, sc.Clock, w - 14, 8, 38, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
                var pill = new RectangleF(w - 28 - cw - dw, 13, dw, 30);
                FillRound(g, pill, 15, chip);
                Dot(g, sc.Live ? s.Primary : s.Secondary, pill.X + 13, pill.Y + 15, 3.5f + 1.5f * Pulse(sc.Phase, 4, 0));
                Write(g, date, pill.X + 22, pill.Y + 6, dsz, s.Label, BentoText, FontStyle.Regular, StringAlignment.Near);
            }
            return hh + 8;
        }

        private static void BentoTile(Scene sc, Meter m, RectangleF r, int index)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Width < 24 || r.Height < 24) return;
            int kind = index % 4;
            float radius = Math.Min(22, Math.Min(r.Width, r.Height) * .2f);
            Color fillColor = kind == 0 ? s.Primary : kind == 3 ? s.Secondary : s.Panel;
            if (kind == 1 || kind == 2)
            {
                FillRound(g, new RectangleF(r.X, r.Y + 3, r.Width, r.Height), radius, Fade(Color.Black, 10));
                FillRound(g, new RectangleF(r.X, r.Y + 1.5f, r.Width, r.Height), radius, Fade(Color.Black, 8));
            }
            FillRound(g, r, radius, fillColor);
            float pad = Math.Max(8, Math.Min(22, Math.Min(r.Width, r.Height) * .09f));
            var inner = RectangleF.Inflate(r, -pad, -pad);
            if (kind == 0) BentoHighlight(sc, r, radius);
            if (r.Width < 90 || r.Height < 56)
            {
                BentoCompact(sc, m, r, kind);
                return;
            }
            switch (kind)
            {
                case 0: BentoHero(sc, m, r, inner); break;
                case 1: BentoDonut(sc, m, inner); break;
                case 2: BentoProgress(sc, m, inner); break;
                default: BentoHistogram(sc, m, inner); break;
            }
        }

        private static Color BentoInk(Skin s, int kind) { return kind == 0 || kind == 3 ? Color.White : s.Ink; }
        private static Color BentoSoft(Skin s, int kind) { return kind == 0 || kind == 3 ? Fade(Color.White, 215) : s.Label; }

        private static void BentoCompact(Scene sc, Meter m, RectangleF r, int kind)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float vs = Math.Max(10, Math.Min(r.Height * .4f, 32));
            string v = m.Value;
            float size = Fit(g, ref v, Numeral, FontStyle.Regular, vs, 8, r.Width - 8);
            Center(g, v, new RectangleF(r.X, r.Y + r.Height * .08f, r.Width, r.Height * .55f), size, BentoInk(s, kind), Numeral, FontStyle.Regular);
            string name = m.Short;
            float ns = Fit(g, ref name, BentoText, FontStyle.Regular, Math.Max(8, Math.Min(13, r.Height * .22f)), 7, r.Width - 8);
            Center(g, name, new RectangleF(r.X, r.Y + r.Height * .62f, r.Width, r.Height * .3f), ns, BentoSoft(s, kind), BentoText, FontStyle.Regular);
        }

        private static void BentoHighlight(Scene sc, RectangleF r, float radius)
        {
            Graphics g = sc.G;
            float a = (float)(2 * Math.PI * sc.Phase);
            float cx = r.X + r.Width * (.5f + .38f * (float)Math.Sin(a));
            float cy = r.Y + r.Height * (.4f + .3f * (float)Math.Cos(a));
            float rad = Math.Max(r.Width, r.Height) * .55f;
            GraphicsState state = g.Save();
            try
            {
                using (var clip = Rounded(r, radius)) g.SetClip(clip, CombineMode.Intersect);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(cx - rad, cy - rad, rad * 2, rad * 2);
                    using (var brush = new PathGradientBrush(path) { CenterColor = Fade(Color.White, 64), SurroundColors = new[] { Fade(Color.White, 0) } })
                        g.FillPath(brush, path);
                }
            }
            finally { g.Restore(state); }
        }

        // Name (small) over a large value + unit; returns the bottom of the value line.
        private static float BentoReadout(Scene sc, Meter m, RectangleF inner, int kind, float maxValueWidth)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float h = inner.Height + 2 * Math.Max(8, Math.Min(22, Math.Min(inner.Width, inner.Height) * .1f));
            float nsz = Math.Max(11, Math.Min(18, h * .09f));
            string name = m.Name;
            float ns = Fit(g, ref name, BentoText, FontStyle.Regular, nsz, 9, maxValueWidth);
            Write(g, name, inner.X - 1, inner.Y - 2, ns, BentoSoft(s, kind), BentoText, FontStyle.Regular, StringAlignment.Near);
            float vs = Math.Max(18, Math.Min(84, Math.Min(h * .34f, (inner.Width + 40) * .2f)));
            float us = Math.Max(11, vs * .36f);
            string unit = m.Ready ? m.Unit : "";
            float uw = Measure(g, unit, BentoText, FontStyle.Regular, us);
            string value = m.Value;
            float size = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 14, Math.Max(20, maxValueWidth - uw));
            float vy = inner.Y + ns * 1.35f;
            float vw = Write(g, value, inner.X - 4, vy, size, BentoInk(s, kind), Numeral, FontStyle.Regular, StringAlignment.Near);
            float usz = Math.Min(us, size * .55f);
            if (unit.Length > 0)
                Write(g, unit, inner.X + vw - size * .2f, vy + .93f * (size - usz), usz, BentoSoft(s, kind), BentoText, FontStyle.Regular, StringAlignment.Near);
            return vy + size * 1.2f;
        }

        private static void BentoHero(Scene sc, Meter m, RectangleF r, RectangleF inner)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float bottom = BentoReadout(sc, m, inner, 0, inner.Width * (inner.Width > 260 ? .7f : 1f));
            if (inner.Width > 240)
            {
                string state = m.State;
                float sw = Measure(g, state, "Consolas", FontStyle.Bold, 12) + 22;
                var pill = new RectangleF(inner.Right - sw, inner.Y - 2, sw, 24);
                FillRound(g, pill, 12, Fade(Color.White, 48));
                Center(g, state, pill, 12, Color.White, "Consolas", FontStyle.Bold);
            }
            float chartH = Math.Min(r.Height * .42f, inner.Bottom - bottom - 4);
            if (!m.Ready)
            {
                Write(g, m.Detail, inner.X, inner.Bottom - 22, 14, Fade(Color.White, 220), BentoText, FontStyle.Regular, StringAlignment.Near);
                return;
            }
            if (chartH < 32) return;
            var chart = new RectangleF(inner.X, inner.Bottom - chartH, inner.Width, chartH - 3);
            PointF head;
            if (Spark(g, m, chart, Color.White, 3, Fade(Color.White, 46), out head))
            {
                float pu = Pulse(sc.Phase, 3, 0);
                Dot(g, Fade(Color.White, (int)(90 * (1 - pu))), head.X, head.Y, 5 + 7 * pu);
                Dot(g, Color.White, head.X, head.Y, 4.5f);
            }
            else Write(g, "Collecting history", chart.X, chart.Bottom - 20, 13, Fade(Color.White, 200), BentoText, FontStyle.Regular, StringAlignment.Near);
        }

        private static void BentoDonut(Scene sc, Meter m, RectangleF inner)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            bool wide = inner.Width > inner.Height * 1.25f;
            float d, dx, dy;
            RectangleF text;
            if (wide)
            {
                d = Math.Min(inner.Height, inner.Width * .5f);
                dx = inner.X; dy = inner.Y + (inner.Height - d) / 2;
                text = RectangleF.FromLTRB(dx + d + 16, inner.Y, inner.Right, inner.Bottom);
            }
            else
            {
                float label = Math.Max(26, Math.Min(46, inner.Height * .2f));
                d = Math.Min(inner.Width, inner.Height - label - 6);
                dx = inner.X + (inner.Width - d) / 2; dy = inner.Y;
                text = new RectangleF(inner.X, dy + d + 6, inner.Width, label);
            }
            if (d < 40) return;
            float thick = Math.Max(5, d * .13f);
            var ring = new RectangleF(dx + thick / 2, dy + thick / 2, d - thick, d - thick);
            Color arc = m.High ? s.Secondary : s.Primary;
            using (var pen = new Pen(Mix(s.Panel, s.Rule, .7f), thick)) g.DrawEllipse(pen, ring);
            if (m.Ready)
            {
                float sweep = Math.Max(2, m.Level * 359.9f);
                using (var pen = new Pen(arc, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(pen, ring, -90, sweep);
                PointF tip = Polar(ring.X + ring.Width / 2, ring.Y + ring.Height / 2, ring.Width / 2, -90 + sweep);
                float pu = Pulse(sc.Phase, 3, 0);
                Dot(g, Fade(arc, (int)(110 * (1 - pu))), tip.X, tip.Y, thick * (.6f + .7f * pu));
                Dot(g, Color.White, tip.X, tip.Y, thick * .22f);
            }
            float vs = Math.Max(12, Math.Min(56, d * .26f));
            string value = m.Value;
            float size = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 9, d - thick * 2 - 8);
            bool unitRow = m.Ready && m.Unit.Length > 0 && d > 90;
            Center(g, value, new RectangleF(dx, dy + d * .5f - size * (unitRow ? .78f : .62f), d, size * 1.25f), size, m.Ready ? s.Ink : s.Label, Numeral, FontStyle.Regular);
            if (unitRow)
                Center(g, m.Unit, new RectangleF(dx, dy + d * .5f + size * .38f, d, size * .6f), Math.Max(10, Math.Min(18, size * .4f)), s.Label, BentoText, FontStyle.Regular);
            string name = m.Name;
            if (wide)
            {
                float ns = Fit(g, ref name, BentoText, FontStyle.Regular, Math.Max(13, Math.Min(26, inner.Height * .11f)), 9, text.Width);
                Write(g, name, text.X, text.Y + text.Height * .5f - ns * 1.15f, ns, s.Ink, BentoText, FontStyle.Regular, StringAlignment.Near);
                string sub = m.Ready ? "Peak " + Math.Round(m.Peak * 100).ToString("0", Inv) + "%  \u00B7  " + m.Scale : m.Detail;
                float ss = Fit(g, ref sub, BentoText, FontStyle.Regular, 14, 9, text.Width);
                Write(g, sub, text.X, text.Y + text.Height * .5f + 2, ss, s.Label, BentoText, FontStyle.Regular, StringAlignment.Near);
                if (text.Height > 70) BentoChip(g, s, m, text.X, text.Y + text.Height * .5f + ss * 1.4f + 10);
            }
            else
            {
                float ns = Fit(g, ref name, BentoText, FontStyle.Regular, Math.Max(11, Math.Min(18, text.Height * .5f)), 8, text.Width);
                Center(g, name, text, ns, s.Ink, BentoText, FontStyle.Regular);
            }
        }

        private static void BentoChip(Graphics g, Skin s, Meter m, float x, float y)
        {
            string state = m.State;
            float w = Measure(g, state, "Consolas", FontStyle.Bold, 12) + 22;
            var pill = new RectangleF(x, y, w, 24);
            FillRound(g, pill, 12, Fade(m.High ? s.Secondary : s.Primary, 28));
            Center(g, state, pill, 12, m.High ? s.Secondary : s.Primary, "Consolas", FontStyle.Bold);
        }

        private static void BentoProgress(Scene sc, Meter m, RectangleF inner)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float bottom = BentoReadout(sc, m, inner, 2, inner.Width);
            float y = bottom + 2;
            if (inner.Bottom - y < 14) return;
            Color c = m.High ? s.Secondary : s.Primary;
            float bh = Math.Max(8, Math.Min(14, inner.Height * .08f));
            var track = new RectangleF(inner.X, y, inner.Width, bh);
            FillRound(g, track, bh / 2, Mix(s.Panel, s.Rule, .7f));
            if (m.Ready) FillRound(g, new RectangleF(track.X, track.Y, Math.Max(bh, track.Width * m.Level), bh), bh / 2, c);
            y += bh + 12;
            float sh = inner.Bottom - y;
            if (sh < 34) return;
            var chart = new RectangleF(inner.X, y, inner.Width, sh - 2);
            PointF head;
            if (m.Ready && Spark(g, m, chart, s.Primary, 2.5f, Fade(s.Primary, 36), out head))
            {
                float pu = Pulse(sc.Phase, 3, .3f);
                Dot(g, Fade(s.Primary, (int)(90 * (1 - pu))), head.X, head.Y, 4 + 6 * pu);
                Dot(g, s.Primary, head.X, head.Y, 3.5f);
            }
            else if (!m.Ready) Write(g, m.Detail, chart.X, chart.Bottom - 20, 13, s.Label, BentoText, FontStyle.Regular, StringAlignment.Near);
        }

        private static void BentoHistogram(Scene sc, Meter m, RectangleF inner)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float bottom = BentoReadout(sc, m, inner, 3, inner.Width);
            float chartH = inner.Bottom - bottom - 2;
            if (!m.Ready)
            {
                Write(g, m.Detail, inner.X, inner.Bottom - 22, 14, Fade(Color.White, 220), BentoText, FontStyle.Regular, StringAlignment.Near);
                return;
            }
            if (chartH < 28) return;
            chartH = Math.Min(chartH, inner.Height * .5f);
            float[] b = Buckets(m, 20);
            float pitch = inner.Width / 20, barW = Math.Max(2, pitch * .62f);
            float baseY = inner.Bottom;
            int newest = -1;
            for (int k = 0; k < 20; k++) if (b[k] >= 0) newest = k;
            for (int k = 0; k < 20; k++)
            {
                float x = inner.X + k * pitch + (pitch - barW) / 2;
                if (b[k] < 0)
                {
                    Dot(g, Fade(Color.White, 90), x + barW / 2, baseY - 2, Math.Min(2, barW / 2));
                    continue;
                }
                float bh = Math.Max(barW, 4 + b[k] * (chartH - 4));
                FillRound(g, new RectangleF(x, baseY - bh, barW, bh), barW / 2, Fade(Color.White, k == newest ? 255 : 120 + (int)(80f * k / 19)));
                if (k == newest)
                {
                    float pu = Pulse(sc.Phase, 3, 0);
                    Dot(g, Fade(Color.White, (int)(110 * (1 - pu))), x + barW / 2, baseY - bh, barW * (.5f + .9f * pu));
                }
            }
        }
    }
}
