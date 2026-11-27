using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly int[] MetroColors = { 0xE4002B, 0x0074D9, 0x2ECC40, 0xFFD400, 0xB10DC9, 0xFF851B, 0x39CCCC, 0xF012BE };
        private const int MetroStations = 12;

        private sealed class MetroGeo
        {
            internal bool Above;
            internal float Row, ZoneTop, ZoneBottom, ZoneH, D, Pw, Cx, Cy, EndX, X0, Dx, Lw, Pad, BaseY, Amp;
        }

        private static Color MetroLine(int i) { return Hex(MetroColors[i % MetroColors.Length]); }

        private static Color MetroOn(Color c)
        {
            return (c.R * 299 + c.G * 587 + c.B * 114) / 1000 > 140 ? Hex(0x14181F) : Color.White;
        }

        // Subway map: one metro line per block, stations from the last minute, a train and a value roundel at the terminus.
        private static void Metro(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            MetroBackdrop(sc);
            float top = MetroHeader(sc);
            float footer = 16;
            RectangleF area = RectangleF.FromLTRB(16, top, w - 16, h - 16 - footer);
            int n = Math.Max(1, sc.Count);
            float gap = n > 8 ? 3 : n > 4 ? 6 : 10;
            float lane = (area.Height - gap * (n - 1)) / n;
            float cap = sc.Tall ? 340 : 230;
            float space = gap, start = area.Y;
            if (lane > cap)
            {
                lane = cap;
                space = (area.Height - n * lane) / (n + 1);
                start = area.Y + space;
            }
            RectangleF first = new RectangleF(area.X, start, area.Width, lane);
            for (int i = 0; i < sc.Count; i++)
                MetroLane(sc, sc.M[i], new RectangleF(area.X, start + i * (lane + space), area.Width, lane), i);

            MetroGeo geo = MetroLayout(sc, first);
            float fy = h - 16 - 13;
            string[] marks = { "-60s", "-30s", "NOW" };
            for (int k = 0; k < 3; k++)
            {
                float x = geo.X0 + geo.Dx * (k == 0 ? 0 : k == 1 ? 5.5f : 11);
                Line(g, s.Label, 1, x, fy - 3, x, fy);
                Write(g, marks[k], x, fy, 10, k == 2 ? s.Primary : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Center);
            }
            const string scale = "1 STATION = 5 S";
            float sw = Measure(g, scale, "Consolas", FontStyle.Regular, 10);
            float nowX = geo.X0 + geo.Dx * 11;
            if (w - 16 - sw > nowX + 28) Write(g, scale, w - 16, fy, 10, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
        }

        // Faint "other lines" of the map plus a dot grid so spare space still looks like a transit diagram.
        private static void MetroBackdrop(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            using (var brush = new SolidBrush(Fade(s.Label, 46)))
                for (float y = 20; y < h; y += 32)
                    for (float x = 20; x < w; x += 32) g.FillRectangle(brush, x, y, 2, 2);
            float umax = sc.Tall ? h : w, vmax = sc.Tall ? w : h;
            for (int k = 0; k < 5; k++)
            {
                var pts = new List<PointF>();
                float u = -20, v = 40 + Hash(k, 1, 91) * (vmax - 80);
                MetroAdd(pts, u, v, sc.Tall);
                for (int j = 0; u < umax + 20 && j < 40; j++)
                {
                    u += 50 + Hash(k, j, 92) * 150;
                    MetroAdd(pts, u, v, sc.Tall);
                    float dv = (Hash(k, j, 93) < .5f ? -1 : 1) * (40 + Hash(k, j, 94) * 110);
                    if (v + dv < 20 || v + dv > vmax - 20) dv = -dv;
                    u += Math.Abs(dv);
                    v += dv;
                    MetroAdd(pts, u, v, sc.Tall);
                }
                using (var pen = new Pen(Fade(MetroLine(k + 2), 30), 13) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLines(pen, pts.ToArray());
                using (var pen = new Pen(Fade(s.Ink, 40), 2.5f))
                    for (int j = 2; j < pts.Count - 1; j += 3)
                        g.DrawEllipse(pen, pts[j].X - 7, pts[j].Y - 7, 14, 14);
            }
        }

        private static void MetroAdd(List<PointF> pts, float u, float v, bool tall)
        {
            pts.Add(tall ? new PointF(v, u) : new PointF(u, v));
        }

        private static float MetroHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            string service = sc.Live ? sc.Blocks + "  IN SERVICE" : "SERVICE SUSPENDED";
            Color serviceColor = sc.Live ? s.Label : s.Secondary;
            float ic = sc.Tall ? 20 : 19, cx = 16 + ic, cy = 16 + ic;
            using (var pen = new Pen(s.Primary, 6))
                g.DrawEllipse(pen, cx - ic + 3, cy - ic + 3, ic * 2 - 6, ic * 2 - 6);
            FillRound(g, new RectangleF(cx - ic - 5, cy - 7, ic * 2 + 10, 14), 3, s.Secondary);
            Fill(g, new RectangleF(cx - ic - 5, cy - 1, ic * 2 + 10, 2), Fade(Color.White, 150));
            float tx = 16 + ic * 2 + 14;
            if (!sc.Tall)
            {
                float clockW = Measure(g, sc.Clock, Numeral, FontStyle.Regular, 30);
                string title = sc.Title;
                float size = Fit(g, ref title, Semibold, FontStyle.Regular, 28, 14, w - tx - 16 - clockW - 30);
                Write(g, title, tx, 6 + (28 - size) * .5f, size, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                Write(g, service, tx + 1, 40, 12, serviceColor, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, sc.Clock, w - 16, 6, 30, s.Primary, Numeral, FontStyle.Regular, StringAlignment.Far);
                Write(g, sc.Date, w - 16, 40, 12, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
                Line(g, s.Rule, 1.5f, 16, 60, w - 16, 60);
                return 68;
            }
            string name = sc.Title;
            float fs = Fit(g, ref name, Semibold, FontStyle.Regular, 32, 15, w - tx - 16);
            Write(g, name, tx, 12 + (32 - fs) * .5f, fs, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Clock, 16, 64, 40, s.Primary, Numeral, FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Date, w - 16, 66, 15, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            Write(g, service, w - 16, 88, 11, serviceColor, "Consolas", FontStyle.Bold, StringAlignment.Far);
            Line(g, s.Rule, 1.5f, 16, 116, w - 16, 116);
            return 126;
        }

        private static MetroGeo MetroLayout(Scene sc, RectangleF r)
        {
            var q = new MetroGeo();
            q.Above = sc.Tall || r.Height >= 90;
            q.Row = q.Above ? Math.Min(36, Math.Max(20, r.Height * .2f)) : 0;
            q.ZoneTop = r.Y + q.Row + (q.Above ? 4 : 5);
            q.ZoneBottom = r.Bottom - 5;
            q.ZoneH = Math.Max(10, q.ZoneBottom - q.ZoneTop);
            q.D = Math.Min(q.ZoneH + (q.Above ? 0 : 6), q.Above ? (sc.Tall ? 84 : 112) : 120);
            q.Pw = q.D < 52 ? q.D * 2.1f : q.D;
            q.Cx = r.Right - 10 - q.Pw / 2;
            q.Cy = q.Above ? (q.ZoneTop + q.ZoneBottom) / 2 : r.Y + r.Height / 2;
            q.EndX = q.Cx - q.Pw / 2;
            q.X0 = q.Above ? r.X + 22 : r.X + 10 + 176 + 14;
            q.Lw = Math.Max(3.5f, Math.Min(10, q.ZoneH * .17f));
            q.Pad = q.Lw * 1.5f;
            q.BaseY = q.ZoneBottom - q.Pad;
            q.Amp = Math.Max(6, q.ZoneH - 2 * q.Pad);
            float reach = q.D <= q.ZoneH ? Math.Max(0, q.D / 2 - q.Pad) : q.ZoneH / 2;
            float lastX = q.EndX - (reach + 8);
            q.Dx = Math.Max(4, (lastX - q.X0) / (MetroStations - 1));
            return q;
        }

        private static float[] MetroSeries(Meter m)
        {
            var lv = new float[MetroStations];
            if (!m.Ready) return lv;
            float[] b = Buckets(m, MetroStations);
            bool any = false;
            foreach (float v in b) if (v >= 0) any = true;
            if (!any)
            {
                for (int i = 0; i < lv.Length; i++) lv[i] = m.Level;
                return lv;
            }
            float cur = 0;
            for (int i = 0; i < lv.Length; i++)
            {
                if (b[i] >= 0) cur = b[i];
                lv[i] = cur;
            }
            lv[lv.Length - 1] = m.Level;
            return lv;
        }

        // Horizontal run, a 45-degree diagonal centred between the stations, then another horizontal run.
        private static void MetroRoute(List<PointF> pts, float px, float py, float nx, float ny)
        {
            float run = Math.Max(0, nx - px), d = Math.Min(Math.Abs(ny - py), run), hr = (run - d) / 2;
            if (hr > .01f) MetroPush(pts, px + hr, py);
            MetroPush(pts, px + hr + d, ny);
            MetroPush(pts, nx, ny);
        }

        private static void MetroPush(List<PointF> pts, float x, float y)
        {
            PointF last = pts[pts.Count - 1];
            if (Math.Abs(last.X - x) + Math.Abs(last.Y - y) > .01f) pts.Add(new PointF(x, y));
        }

        private static PointF[] BuildMetroPath(float[] sx, float[] sy, float endX, float endY)
        {
            var pts = new List<PointF>();
            pts.Add(new PointF(sx[0], sy[0]));
            for (int i = 0; i < sx.Length; i++)
            {
                if (i < sx.Length - 1) MetroRoute(pts, sx[i], sy[i], sx[i + 1], sy[i + 1]);
                else MetroRoute(pts, sx[i], sy[i], endX, endY);
            }
            if (pts.Count < 2) pts.Add(new PointF(pts[0].X + 1, pts[0].Y));
            return pts.ToArray();
        }

        private static float MetroLength(PointF[] pts)
        {
            float total = 0;
            for (int i = 1; i < pts.Length; i++)
                total += (float)Math.Sqrt((pts[i].X - pts[i - 1].X) * (pts[i].X - pts[i - 1].X) + (pts[i].Y - pts[i - 1].Y) * (pts[i].Y - pts[i - 1].Y));
            return total;
        }

        // Point and heading (degrees) at a distance along the polyline; the distance wraps around the full length.
        private static PointF MetroAt(PointF[] pts, float total, float dist, out float angle)
        {
            angle = 0;
            if (total <= 0) return pts[0];
            dist = dist % total;
            if (dist < 0) dist += total;
            for (int i = 1; i < pts.Length; i++)
            {
                float dx = pts[i].X - pts[i - 1].X, dy = pts[i].Y - pts[i - 1].Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < .001f) continue;
                angle = (float)(Math.Atan2(dy, dx) * 180 / Math.PI);
                if (dist <= len) return new PointF(pts[i - 1].X + dx * dist / len, pts[i - 1].Y + dy * dist / len);
                dist -= len;
            }
            return pts[pts.Length - 1];
        }

        private static void MetroLane(Scene sc, Meter m, RectangleF r, int index)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            MetroGeo q = MetroLayout(sc, r);
            Color col = MetroLine(index);
            Color draw = m.Ready ? col : Mix(col, s.Rule, .7f);
            FillRound(g, r, Math.Min(10, r.Height / 4), Fade(s.Panel, 232));

            using (var pen = new Pen(Fade(s.Rule, 110), 1))
                for (int i = 0; i < MetroStations; i++)
                {
                    float x = q.X0 + i * q.Dx;
                    g.DrawLine(pen, x, r.Y + q.Row + 3, x, r.Bottom - 3);
                }

            float[] lv = MetroSeries(m);
            int levels = 10;
            float step = q.Amp / levels, limit = Math.Max(1, q.Dx * .9f);
            if (step > limit)
            {
                levels = (int)Math.Ceiling(q.Amp / limit);
                step = q.Amp / levels;
            }
            int maxK = Math.Max(1, (int)Math.Floor(limit / step));
            var ks = new int[MetroStations];
            for (int i = MetroStations - 1; i >= 0; i--)
            {
                int want = (int)Math.Round(lv[i] * levels);
                ks[i] = i == MetroStations - 1 ? want : Math.Max(ks[i + 1] - maxK, Math.Min(ks[i + 1] + maxK, want));
            }
            var sx = new float[MetroStations];
            var sy = new float[MetroStations];
            for (int i = 0; i < MetroStations; i++)
            {
                sx[i] = q.X0 + i * q.Dx;
                sy[i] = q.BaseY - ks[i] * step;
            }
            if (q.D <= q.ZoneH) q.Cy = Math.Max(q.ZoneTop + q.D / 2, Math.Min(q.ZoneBottom - q.D / 2, sy[MetroStations - 1]));
            PointF[] path = BuildMetroPath(sx, sy, q.EndX, q.Cy);
            float total = MetroLength(path);

            using (var pen = new Pen(Fade(draw, 40), q.Lw + 7) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(pen, path);
            using (var pen = new Pen(draw, q.Lw) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (!m.Ready) pen.DashStyle = DashStyle.Dash;
                g.DrawLines(pen, path);
            }

            float ring = Math.Max(1.6f, q.Lw * .28f), sr = Math.Min(q.Lw * .95f, q.Dx * .36f);
            for (int i = 0; i < MetroStations; i++)
            {
                bool now = i == MetroStations - 1;
                float rr = now ? sr * 1.5f : sr;
                if (now && m.Ready)
                {
                    float t = Loop(p, 2, index * .1f);
                    using (var pen = new Pen(Fade(col, (int)(210 * (1 - t))), Math.Max(1.5f, ring)))
                    {
                        float pr = rr + 2 + t * q.Lw * 1.8f;
                        g.DrawEllipse(pen, sx[i] - pr, sy[i] - pr, pr * 2, pr * 2);
                    }
                }
                Dot(g, Color.White, sx[i], sy[i], rr);
                using (var pen = new Pen(draw, ring)) g.DrawEllipse(pen, sx[i] - rr, sy[i] - rr, rr * 2, rr * 2);
            }

            float cl = q.Lw * 2.6f, cw = q.Lw * 1.55f, head = Loop(p, 1, index * .13f) * total;
            for (int car = 0; car < 2; car++)
            {
                float angle;
                PointF at = MetroAt(path, total, head - car * (cl + 2.5f), out angle);
                GraphicsState state = g.Save();
                try
                {
                    g.TranslateTransform(at.X, at.Y);
                    g.RotateTransform(angle);
                    var body = new RectangleF(-cl / 2, -cw / 2, cl, cw);
                    FillRound(g, body, cw * .35f, Color.White);
                    StrokeRound(g, body, cw * .35f, Hex(0x14181F), 1.2f);
                    if (cl > 10)
                    {
                        Fill(g, new RectangleF(-cl * .3f, -cw * .22f, cl * .2f, cw * .44f), draw);
                        Fill(g, new RectangleF(cl * .1f, -cw * .22f, cl * .2f, cw * .44f), draw);
                    }
                }
                finally { g.Restore(state); }
            }

            MetroRoundel(sc, m, q, col);
            MetroBadge(sc, m, r, q, col);
        }

        private static void MetroRoundel(Scene sc, Meter m, MetroGeo q, Color col)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float d = q.D, rad = d / 2, ringW = Math.Max(3, d * .09f);
            Color accent = m.Ready ? col : Mix(col, s.Rule, .7f);
            if (m.High)
            {
                float t = Pulse(sc.Phase, 3, 0);
                float pr = 3 + 3 * t;
                StrokeRound(g, new RectangleF(q.Cx - q.Pw / 2 - pr, q.Cy - rad - pr, q.Pw + pr * 2, d + pr * 2), rad + pr, Fade(Hex(0xFF3B30), (int)(90 + 150 * t)), 3);
            }
            FillRound(g, new RectangleF(q.Cx - q.Pw / 2, q.Cy - rad, q.Pw, d), rad, accent);
            FillRound(g, new RectangleF(q.Cx - q.Pw / 2 + ringW, q.Cy - rad + ringW, q.Pw - ringW * 2, d - ringW * 2), rad - ringW, Color.White);
            float inner = (q.Pw - ringW * 2) * .86f - (q.Pw > d ? d * .3f : 0);
            string value = m.Value;
            bool unit = m.Ready && m.Unit.Length > 0 && d >= 46;
            float us = Math.Max(8, Math.Min(13, d * .17f));
            float vs = Fit(g, ref value, Numeral, FontStyle.Regular, Math.Min(d * (unit ? .42f : .5f), 44), 8, inner);
            float total = vs + (unit ? us * 1.05f : 0), topY = q.Cy - total / 2 - 1;
            Color ink = Hex(0x14181F);
            Center(g, value, new RectangleF(q.Cx - inner / 2, topY, inner, vs * 1.15f), vs, m.High ? Hex(0xD0201A) : ink, Numeral, FontStyle.Regular);
            if (unit)
            {
                string u = m.Unit;
                float ufit = Fit(g, ref u, "Consolas", FontStyle.Bold, us, 7, inner);
                Center(g, u, new RectangleF(q.Cx - inner / 2, topY + vs * 1.0f, inner, ufit * 1.3f), ufit, Hex(0x4A5568), "Consolas", FontStyle.Bold);
            }
        }

        private static void MetroBadge(Scene sc, Meter m, RectangleF r, MetroGeo q, Color col)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            Color on = MetroOn(col);
            if (q.Above)
            {
                float bs = Math.Max(16, Math.Min(32, q.Row - 4));
                float by = r.Y + 4 + (q.Row - 4 - bs) / 2 + 1, bx = r.X + 10;
                FillRound(g, new RectangleF(bx, by, bs, bs), bs * .24f, col);
                Center(g, m.Tag, new RectangleF(bx, by, bs, bs), bs * .52f, on, Numeral, FontStyle.Regular);
                string status = m.Ready ? m.State + "  MAX " + m.Scale : m.Detail.ToUpperInvariant();
                float ss = Fit(g, ref status, "Consolas", FontStyle.Bold, 11, 8, r.Width * .45f);
                float sw = Measure(g, status, "Consolas", FontStyle.Bold, ss);
                Write(g, status, r.Right - 12, by + (bs - ss * 1.3f) / 2, ss, m.High ? Hex(0xFF5A4D) : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
                string name = m.Name;
                float ns = Fit(g, ref name, Semibold, FontStyle.Regular, Math.Min(22, bs * .72f), 10, r.Width - 20 - bs - 10 - sw - 18);
                Write(g, name, bx + bs + 10, by + (bs - ns * 1.33f) / 2 + 1, ns, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                return;
            }
            float bsq = Math.Min(r.Height - 12, 40), cy = r.Y + r.Height / 2;
            float x = r.X + 10;
            FillRound(g, new RectangleF(x, cy - bsq / 2, bsq, bsq), bsq * .24f, col);
            Center(g, m.Tag, new RectangleF(x, cy - bsq / 2, bsq, bsq), bsq * .5f, on, Numeral, FontStyle.Regular);
            float nx = x + bsq + 10, nw = 176 - bsq - 10;
            if (r.Height >= 48)
            {
                string name = m.Name;
                float ns = Fit(g, ref name, Semibold, FontStyle.Regular, 17, 10, nw);
                Write(g, name, nx, cy - ns * 1.33f + 2, ns, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
                string info = m.Ready ? m.State + (m.Peak > 0 ? "  PK " + (int)Math.Round(m.Peak * 100) + "%" : "") : m.Detail.ToUpperInvariant();
                float fs = Fit(g, ref info, "Consolas", FontStyle.Bold, 10, 7, nw);
                Write(g, info, nx, cy + 3, fs, m.High ? Hex(0xFF5A4D) : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
            }
            else
            {
                string name = m.Short;
                float ns = Fit(g, ref name, Semibold, FontStyle.Regular, Math.Max(10, r.Height * .46f), 8, nw);
                Write(g, name, nx, cy - ns * .67f, ns, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Near);
            }
        }
    }
}
