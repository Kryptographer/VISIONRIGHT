using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const int EqualizerBars = 12;

        // Spectrum analyser: one LED bar group per block, 12 time buckets of the last minute, oldest on the left.
        private static void Equalizer(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            var wash = new RectangleF(0, h * .45f, w, h * .55f + 1);
            using (var brush = new LinearGradientBrush(wash, Color.Transparent, Fade(s.Primary, 26), LinearGradientMode.Vertical))
                g.FillRectangle(brush, wash);

            float top = EqualizerHeader(sc);
            int n = sc.Count;
            if (n == 0) return;
            var area = RectangleF.FromLTRB(16, top, w - 16, h - 16);
            int columns = sc.Tall ? (n == 1 ? 1 : 2) : (n <= 6 ? n : (n + 1) / 2);
            RectangleF[] cells = Cells(area, n, columns, n > 6 ? 10 : 14);
            for (int i = 0; i < n; i++) EqualizerGroup(sc, sc.M[i], cells[i]);
        }

        private static float EqualizerHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            float bottom = sc.Tall ? 108 : 58;
            // Tiny animated logo: three bouncing bars.
            float lx = 18, ly = sc.Tall ? 18 : 12, lh = sc.Tall ? 34 : 32;
            for (int k = 0; k < 3; k++)
            {
                float v = .35f + .65f * Pulse(sc.Phase, 2 + k, k * .27f);
                Color c = k == 0 ? s.Primary : k == 1 ? s.Secondary : Mix(s.Primary, s.Secondary, .5f);
                FillRound(g, new RectangleF(lx + k * 10, ly + lh * (1 - v), 7, lh * v), 2, c);
            }
            string title = sc.Title.ToUpperInvariant();
            float tx = 62;
            float maxTitle = sc.Tall ? w - tx - 16 : w * .55f;
            float tsize = Fit(g, ref title, Heavy, FontStyle.Regular, sc.Tall ? 32 : 30, 14, maxTitle);
            Write(g, title, tx - 2, (sc.Tall ? 18 : 10) + (30 - tsize) * .5f, tsize, s.Ink, Heavy, FontStyle.Regular, StringAlignment.Near);
            Color live = sc.Live ? s.Secondary : Hex(0xFF3B3B);
            int glow = (int)(120 + 135 * Pulse(sc.Phase, 4, 0));
            if (sc.Tall)
            {
                Write(g, sc.Clock, 14, 58, 38, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
                float dw = Write(g, sc.Date, w - 16, 68, 15, s.Label, Numeral, FontStyle.Regular, StringAlignment.Far);
                Dot(g, Fade(live, glow), w - 26 - dw, 78, 4);
            }
            else
            {
                float cw = Write(g, sc.Clock, w - 14, 9, 36, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
                float dw = Write(g, sc.Date, w - 26 - cw, 18, 15, s.Label, Numeral, FontStyle.Regular, StringAlignment.Far);
                Dot(g, Fade(live, glow), w - 38 - cw - dw, 29, 4.5f);
            }
            Line(g, s.Rule, 1, 16, bottom, w - 16, bottom);
            Line(g, s.Primary, 2, 16, bottom, 16 + Math.Min(140, w * .25f), bottom);
            return bottom + 12;
        }

        private static void EqualizerGroup(Scene sc, Meter m, RectangleF cell)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (cell.Width < 40 || cell.Height < 70) return;
            FillRound(g, cell, 12, Fade(s.Panel, 215));
            StrokeRound(g, cell, 12, Fade(s.Rule, 170), 1);
            float pad = Math.Max(6, Math.Min(14, cell.Width * .05f));
            RectangleF inner = RectangleF.Inflate(cell, -pad, -pad);
            Color valueColor = !m.Ready ? s.Label : m.High ? Hex(0xFF3B3B) : s.Ink;
            RectangleF bars;
            if (!sc.Tall && cell.Width >= 520 && cell.Height > 200)
            {
                float lw = Math.Min(310, inner.Width * .36f);
                var left = new RectangleF(inner.X, inner.Y, lw, inner.Height);
                string name = m.Name.ToUpperInvariant();
                float ts = Fit(g, ref name, Semibold, FontStyle.Regular, 17, 10, lw - 38);
                FillRound(g, new RectangleF(left.X, left.Y + 2, 28, 20), 5, s.Primary);
                Center(g, m.Tag, new RectangleF(left.X, left.Y + 2, 28, 20), 12, s.Background, "Consolas", FontStyle.Bold);
                Write(g, name, left.X + 36, left.Y + 1 + (17 - ts) * .5f, ts, s.Label, Semibold, FontStyle.Regular, StringAlignment.Near);
                float vs = Math.Max(24, Math.Min(Math.Min(left.Height * .32f, lw * .5f), 120));
                string value = m.Value;
                float us = Math.Max(12, vs * .34f);
                float uw = Measure(g, m.Unit, Semibold, FontStyle.Regular, us);
                float vsize = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 18, lw - uw - 4);
                float vy = left.Y + 36;
                float vw = Write(g, value, left.X - 4, vy, vsize, valueColor, Numeral, FontStyle.Regular, StringAlignment.Near);
                Write(g, m.Unit, left.X + vw - vsize * .2f, vy + .93f * (vsize - us), us, s.Secondary, Semibold, FontStyle.Regular, StringAlignment.Near);
                float ly = left.Bottom - 46;
                Line(g, s.Rule, 1, left.X, ly - 10, left.Right, ly - 10);
                string peak = m.Ready ? "PEAK  " + Math.Round(m.Peak * 100).ToString("0", Inv) + "%" : m.State;
                Write(g, peak, left.X, ly, 13, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, "SCALE  " + m.Scale, left.X, ly + 20, 13, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
                Write(g, m.State, left.Right, ly, 13, m.High ? Hex(0xFF3B3B) : s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Far);
                bars = new RectangleF(left.Right + 18, inner.Y + 4, inner.Width - lw - 18, inner.Height - 8);
            }
            else
            {
                float vs = Math.Max(14, Math.Min(60, Math.Min(inner.Height * .17f, inner.Width * .24f)));
                float us = Math.Max(10, vs * .42f);
                float uw = Measure(g, m.Unit, Semibold, FontStyle.Regular, us);
                string value = m.Value;
                float vsize = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 10, Math.Max(10, inner.Width - uw - 6));
                float vw = Measure(g, value, Numeral, FontStyle.Regular, vsize);
                float usize = Math.Min(us, vsize * .6f);
                float x0 = inner.X + (inner.Width - vw - uw) / 2;
                float vwr = Write(g, value, x0 - 4, inner.Y, vsize, valueColor, Numeral, FontStyle.Regular, StringAlignment.Near);
                if (uw > 0)
                    Write(g, m.Unit, x0 + vwr - vsize * .2f - 2, inner.Y + .93f * (vsize - usize), usize, s.Secondary, Semibold, FontStyle.Regular, StringAlignment.Near);
                float footH = Math.Max(13, Math.Min(22, inner.Height * .08f));
                string name = m.Name.ToUpperInvariant();
                float ns = Math.Min(footH * .8f, 13);
                float tagW = Measure(g, m.Tag, "Consolas", FontStyle.Bold, ns) + 4;
                float fs = Fit(g, ref name, Semibold, FontStyle.Regular, ns, 8, Math.Max(10, inner.Width - tagW - 4));
                float nw = Measure(g, name, Semibold, FontStyle.Regular, fs);
                float nx = inner.X + Math.Max(0, (inner.Width - tagW - nw) / 2);
                float ny = inner.Bottom - footH + (footH - ns) * .3f;
                Write(g, m.Tag, nx - 2, ny, ns, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, name, nx + tagW - 2, ny, fs, s.Label, Semibold, FontStyle.Regular, StringAlignment.Near);
                float bt = inner.Y + vsize * 1.3f + 4;
                bars = RectangleF.FromLTRB(inner.X, bt, inner.Right, inner.Bottom - footH - 6);
            }
            EqualizerLeds(sc, m, bars);
        }

        private static void EqualizerLeds(Scene sc, Meter m, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Width < 24 || r.Height < 24) return;
            int segs = Math.Max(6, Math.Min(44, (int)(r.Height / (sc.Tall ? 11f : 12.5f))));
            float segP = r.Height / segs;
            float segGap = Math.Max(1.2f, segP * .2f), segH = Math.Max(1.5f, segP - segGap);
            float pitch = r.Width / EqualizerBars;
            float barW = Math.Max(2, pitch - Math.Max(2, pitch * .24f));
            float[] b = Buckets(m, EqualizerBars);
            int newest = -1;
            for (int k = 0; k < EqualizerBars; k++) if (b[k] >= 0) newest = k;
            Color red = Hex(0xFF3B3B);
            Color[] zone = { s.Primary, s.Secondary, red };
            Color dark = Mix(s.Background, s.Rule, .55f);
            var lit = new SolidBrush[3];
            var old = new SolidBrush[3];
            var off = new SolidBrush[3];
            try
            {
                for (int z = 0; z < 3; z++)
                {
                    lit[z] = new SolidBrush(Mix(zone[z], Color.White, .08f));
                    old[z] = new SolidBrush(Mix(zone[z], s.Panel, .22f));
                    off[z] = new SolidBrush(Mix(dark, zone[z], .07f));
                }
                using (var pen = new Pen(Fade(s.Rule, 190), 1) { DashStyle = DashStyle.Dot })
                    for (int q = 1; q <= 3; q++)
                    {
                        float gy = r.Bottom - r.Height * q / 4;
                        g.DrawLine(pen, r.X, gy, r.Right, gy);
                    }
                if (newest >= 0 && m.Ready)
                {
                    float gx = r.X + newest * pitch + (pitch - barW) / 2;
                    FillRound(g, new RectangleF(gx - 4, r.Y - 2, barW + 8, r.Height + 4), 6, Fade(s.Primary, 24));
                }
                for (int k = 0; k < EqualizerBars; k++)
                {
                    float x = r.X + k * pitch + (pitch - barW) / 2;
                    float v = 0;
                    if (m.Ready && b[k] >= 0)
                    {
                        v = b[k] * (1 + .04f * (float)Math.Sin(2 * Math.PI * (3 * sc.Phase + k * .2)));
                        v = Math.Max(0, Math.Min(1, v));
                    }
                    float litSegs = v * segs;
                    for (int j = 0; j < segs; j++)
                    {
                        float frac = (j + .5f) / segs;
                        int z = frac < .6f ? 0 : frac < .85f ? 1 : 2;
                        bool on = j < litSegs;
                        SolidBrush brush = on ? (k == newest ? lit[z] : old[z]) : off[z];
                        g.FillRectangle(brush, x, r.Bottom - (j + 1) * segP + segGap * .5f, barW, segH);
                    }
                    if (k == newest && litSegs > 0)
                    {
                        int top = Math.Min(segs, (int)Math.Ceiling(litSegs)) - 1;
                        float tf = (top + .5f) / segs;
                        Fill(g, new RectangleF(x, r.Bottom - (top + 1) * segP + segGap * .5f, barW, segH),
                            Mix(zone[tf < .6f ? 0 : tf < .85f ? 1 : 2], Color.White, .55f));
                    }
                }
            }
            finally
            {
                for (int z = 0; z < 3; z++)
                {
                    if (lit[z] != null) lit[z].Dispose();
                    if (old[z] != null) old[z].Dispose();
                    if (off[z] != null) off[z].Dispose();
                }
            }
            if (m.Ready && m.Peak > 0)
            {
                float py = r.Bottom - (float)Math.Ceiling(m.Peak * segs) * segP + segGap * .5f;
                Line(g, Fade(s.Ink, 235), 1.6f, r.X, py, r.Right, py);
                Dot(g, s.Ink, r.Right, py, 2.2f);
            }
            if (!m.Ready)
                Center(g, m.Warming ? "WARMING UP" : "NO SIGNAL", RectangleF.Inflate(r, 0, -r.Height * .3f),
                    Math.Max(11, Math.Min(18, r.Width * .12f)), s.Label, "Consolas", FontStyle.Bold);
        }
    }
}
