using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const int AuroraSteps = 64;

        // Northern lights: overlapping translucent ribbons (one per block) under a twinkling sky, with a glass legend.
        private static void Aurora(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            int n = sc.Count;
            bool tall = sc.Tall;

            int columns = tall ? Math.Min(2, Math.Max(1, n)) : (n <= 6 ? Math.Max(1, n) : (n + 1) / 2);
            int rows = (n + columns - 1) / Math.Max(1, columns);
            float legendGap = 12;
            float maxLegend = tall ? h * .4f : h * .34f;
            float chipH = Math.Max(30, Math.Min(tall ? 74 : 76, (maxLegend - legendGap * (rows - 1)) / Math.Max(1, rows)));
            float legendH = rows * chipH + (rows - 1) * legendGap;
            var legend = new RectangleF(24, h - 18 - legendH, w - 48, legendH);
            float headH = tall ? 204 : 104;
            float rTop = headH - (tall ? 8 : 6), rBottom = legend.Y - 14;

            AuroraSky(g, s, w, h, p);

            float amp = Math.Max(40, (rBottom - rTop) * (tall ? .6f : .58f));
            float step = n > 1 ? Math.Max(0, (rBottom - rTop - amp) / (n - 1)) : 0;
            if (n > 1) step = Math.Min(step, tall ? 64 : 40);
            float firstBase = n > 1 ? rBottom - step * (n - 1) : rBottom;
            for (int i = 0; i < n; i++)
                AuroraRibbon(g, sc.M[i], i, w, firstBase + step * i, amp, AuroraColor(s, i, n), p);

            AuroraHeader(sc, headH);
            AuroraLegend(sc, legend, columns);
        }

        private static Color AuroraColor(Skin s, int i, int n)
        {
            return Mix(s.Primary, s.Secondary, n > 1 ? i / (float)(n - 1) : 0);
        }

        private static void AuroraSky(Graphics g, Skin s, float w, float h, float p)
        {
            var sky = new RectangleF(0, 0, w, h);
            using (var brush = new LinearGradientBrush(RectangleF.Inflate(sky, 1, 1), s.Background, s.Background, LinearGradientMode.Vertical))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Mix(s.Background, s.Secondary, .14f), s.Background, Mix(s.Background, s.Primary, .1f) },
                    Positions = new[] { 0f, .55f, 1f }
                };
                g.FillRectangle(brush, sky);
            }
            int stars = (int)Math.Min(110, w * h / 6500);
            float limit = h * (w > h ? .62f : .55f);
            for (int i = 0; i < stars; i++)
            {
                float x = Hash(i, 1, 41) * w, y = Hash(i, 2, 41) * limit;
                float r = .6f + Hash(i, 3, 41) * 1.1f;
                int cycles = 1 + (int)(Hash(i, 4, 41) * 3);
                float tw = Pulse(p, cycles, Hash(i, 5, 41));
                Color c = Mix(Color.White, Mix(s.Primary, s.Secondary, Hash(i, 6, 41)), .35f);
                Dot(g, Fade(c, (int)(50 + 190 * tw)), x, y, r * (.8f + .5f * tw));
                if (i % 17 == 0)
                {
                    int a = (int)(30 + 120 * tw);
                    Line(g, Fade(c, a), 1, x - 4 - 3 * tw, y, x + 4 + 3 * tw, y);
                    Line(g, Fade(c, a), 1, x, y - 4 - 3 * tw, x, y + 4 + 3 * tw);
                }
            }
        }

        // Smooth heights (0..1), AuroraSteps + 1 of them, from the history buckets; gaps are bridged from their neighbours.
        private static float[] AuroraCurve(Meter m)
        {
            const int count = 32;
            float[] b = Buckets(m, count);
            var filled = new float[count];
            bool any = false;
            for (int i = 0; i < count; i++) if (b[i] >= 0) any = true;
            for (int i = 0; i < count; i++)
            {
                if (!any) { filled[i] = m.Ready ? Math.Max(.03f, m.Level) : .05f; continue; }
                if (b[i] >= 0) { filled[i] = b[i]; continue; }
                int lo = i - 1, hi = i + 1;
                while (lo >= 0 && b[lo] < 0) lo--;
                while (hi < count && b[hi] < 0) hi++;
                if (lo >= 0 && hi < count) filled[i] = b[lo] + (b[hi] - b[lo]) * (i - lo) / (float)(hi - lo);
                else filled[i] = lo >= 0 ? b[lo] : b[hi];
            }
            var result = new float[AuroraSteps + 1];
            for (int j = 0; j <= AuroraSteps; j++)
            {
                float pos = Math.Max(0, Math.Min(count - 1, j / (float)AuroraSteps * count - .5f));
                int k = (int)pos;
                float t = pos - k;
                float p0 = filled[Math.Max(0, k - 1)], p1 = filled[k], p2 = filled[Math.Min(count - 1, k + 1)], p3 = filled[Math.Min(count - 1, k + 2)];
                float v = .5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t * t * t);
                result[j] = Math.Max(.02f, Math.Min(1, v));
            }
            return result;
        }

        private static void AuroraRibbon(Graphics g, Meter m, int index, float w, float baseline, float amp, Color c, float p)
        {
            float[] curve = AuroraCurve(m);
            float alive = m.Ready ? 1f : .45f;
            float swell = 1 + .06f * (float)Math.Sin(2 * Math.PI * (p + index * .21));
            var crest = new PointF[AuroraSteps + 1];
            float top = baseline;
            for (int j = 0; j <= AuroraSteps; j++)
            {
                float u = j / (float)AuroraSteps;
                float shimmer = .035f * (float)Math.Sin(2 * Math.PI * (u * 2.5f + 2 * p + index * .37f))
                    + .02f * (float)Math.Sin(2 * Math.PI * (u * 6 - 3 * p + index * .11f));
                float y = baseline - amp * (curve[j] * swell + shimmer * (.4f + curve[j]));
                crest[j] = new PointF(u * w, Math.Min(baseline, y));
                top = Math.Min(top, crest[j].Y);
            }

            var poly = new PointF[crest.Length + 2];
            Array.Copy(crest, poly, crest.Length);
            poly[crest.Length] = new PointF(w, baseline);
            poly[crest.Length + 1] = new PointF(0, baseline);
            var span = new RectangleF(0, top - 2, w, baseline - top + 4);
            using (var brush = new LinearGradientBrush(span, c, c, LinearGradientMode.Vertical))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Fade(c, (int)(170 * alive)), Fade(Mix(c, Color.White, .05f), (int)(70 * alive)), Fade(c, 0) },
                    Positions = new[] { 0f, .55f, 1f }
                };
                g.FillPolygon(brush, poly);
            }

            using (var pen = new Pen(Color.Transparent, 1.4f))
            {
                float spacing = w > 600 ? 15 : 12;
                int rays = (int)(w / spacing);
                Color ray = Mix(c, Color.White, .25f);
                for (int k = 1; k < rays; k++)
                {
                    int j = Math.Min(AuroraSteps, (int)(k * spacing / w * AuroraSteps + .5f));
                    float len = (14 + 52 * Hash(k, index, 31)) * (.55f + .45f * Pulse(p, 1 + (k + index) % 3, Hash(k, index, 32)));
                    len *= .4f + curve[j];
                    float x = crest[j].X, y = crest[j].Y;
                    for (int seg = 0; seg < 3; seg++)
                    {
                        pen.Color = Fade(ray, (int)((72 - seg * 22) * alive));
                        g.DrawLine(pen, x, y - len * seg / 3, x, y - len * (seg + 1) / 3);
                    }
                }
            }

            using (var pen = new Pen(Fade(c, (int)(34 * alive)), 11) { LineJoin = LineJoin.Round })
            {
                g.DrawLines(pen, crest);
                pen.Width = 5; pen.Color = Fade(c, (int)(80 * alive));
                g.DrawLines(pen, crest);
                pen.Width = 1.8f; pen.Color = Fade(Mix(c, Color.White, .45f), (int)(235 * alive));
                g.DrawLines(pen, crest);
            }
        }

        private static void AuroraHeader(Scene sc, float headH)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            string title = sc.Title;
            if (!sc.Tall)
            {
                float size = Fit(g, ref title, Thin, FontStyle.Regular, 50, 22, w * .56f);
                Write(g, title, 26, 12 + (50 - size) * .35f, size, s.Ink, Thin, FontStyle.Regular, StringAlignment.Near);
                Tracked(g, sc.Blocks + "  \u2022  " + (sc.Live ? "LIVE FEED" : "NO SIGNAL"), 30, 72, 12, s.Primary, "Consolas", FontStyle.Bold, 2, StringAlignment.Near);
                Write(g, sc.Clock, w - 24, 8, 52, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
                Tracked(g, sc.Date, w - 26, 68, 14, s.Secondary, "Consolas", FontStyle.Bold, 3, StringAlignment.Far);
            }
            else
            {
                float size = Fit(g, ref title, Thin, FontStyle.Regular, 46, 20, w - 48);
                Write(g, title, 22, 16 + (46 - size) * .35f, size, s.Ink, Thin, FontStyle.Regular, StringAlignment.Near);
                Write(g, sc.Clock, 22, 76, 62, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Near);
                Tracked(g, sc.Date, 26, 160, 14, s.Secondary, "Consolas", FontStyle.Bold, 3, StringAlignment.Near);
                Tracked(g, sc.Blocks, w - 24, 160, 12, s.Primary, "Consolas", FontStyle.Bold, 2, StringAlignment.Far);
            }
            Line(g, Fade(s.Primary, 60), 1, 24, headH - 10, w - 24, headH - 10);
        }

        private static void AuroraLegend(Scene sc, RectangleF area, int columns)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            int n = sc.Count;
            RectangleF[] cells = Cells(area, n, columns, 12);
            for (int i = 0; i < n; i++)
            {
                Meter m = sc.M[i];
                RectangleF r = cells[i];
                Color c = AuroraColor(s, i, n);
                FillRound(g, r, 14, Fade(s.Panel, 196));
                using (var path = Rounded(r, 14))
                using (var brush = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Fade(Color.White, 34), Fade(Color.White, 4), LinearGradientMode.Vertical))
                using (var pen = new Pen(brush, 1.2f))
                    g.DrawPath(pen, path);
                Fill(g, new RectangleF(r.X + 14, r.Y + 1, Math.Max(2, r.Width - 28), 1.5f), Fade(c, 150));
                float pad = Math.Min(12, r.Height * .16f);
                float nameSize = r.Height >= 60 ? 12.5f : 10.5f;
                float x = r.X + pad + 4;
                Dot(g, Fade(c, 70), x + 4, r.Y + pad + nameSize * .7f, 7);
                Dot(g, c, x + 4, r.Y + pad + nameSize * .7f, 3.8f);
                string name = m.Short;
                float ns = Fit(g, ref name, "Consolas", FontStyle.Bold, nameSize, 8, r.Width - pad * 2 - 20);
                Write(g, name, x + 14, r.Y + pad, ns, m.Ready ? s.Label : Fade(s.Label, 150), "Consolas", FontStyle.Bold, StringAlignment.Near);
                float vs = Math.Min(34, (r.Height - pad * 2 - nameSize * 1.3f) / 1.28f);
                float vy = r.Y + pad + nameSize * 1.3f;
                float avail = r.Width - pad * 2 - 6;
                string unit = m.Ready ? m.Unit : "";
                float us = Math.Max(9, vs * .42f);
                float uw = unit.Length > 0 ? Measure(g, unit, "Consolas", FontStyle.Bold, us) + 4 : 0;
                string value = m.Value;
                float fs = Fit(g, ref value, Numeral, FontStyle.Regular, vs, 10, Math.Max(10, avail - uw));
                float vw = Write(g, value, x, vy + (vs - fs) * .5f, fs, m.High ? s.Secondary : m.Ready ? s.Ink : s.Label, Numeral, FontStyle.Regular, StringAlignment.Near);
                if (unit.Length > 0 && vw + uw <= avail + 4)
                    Write(g, unit, x + vw, vy + (vs - fs) * .5f + fs * .72f - us * .6f, us, c, "Consolas", FontStyle.Bold, StringAlignment.Near);
            }
        }
    }
}


