using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly Color Navy = Color.FromArgb(11, 61, 145), Go = Color.FromArgb(57, 217, 138),
            Caution = Color.FromArgb(255, 176, 32);

        // Flight-director console: header band, orbital ground track, strip chart and a GO/NO-GO board. No agency insignia.
        private static void Mission(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            MissionHeader(sc);
            float top = sc.Tall ? 108 : 76, bottom = h - 30;
            if (sc.Tall)
            {
                var map = new RectangleF(16, top, w - 32, 290);
                var strip = new RectangleF(16, map.Bottom + 10, w - 32, 220);
                GroundTrack(sc, map);
                Strip(sc, strip);
                Board(sc, RectangleF.FromLTRB(16, strip.Bottom + 10, w - 16, bottom));
            }
            else
            {
                float left = (w - 36 - 12) * .49f, mapH = (bottom - top - 10) * .6f;
                GroundTrack(sc, new RectangleF(18, top, left, mapH));
                Strip(sc, RectangleF.FromLTRB(18, top + mapH + 10, 18 + left, bottom));
                Board(sc, RectangleF.FromLTRB(18 + left + 12, top, w - 18, bottom));
            }
            int go = 0;
            foreach (Meter m in sc.M) if (m.Ready && !m.High && !m.Stale) go++;
            string call = go == sc.Count ? "ALL STATIONS GO" : go + " OF " + sc.Count + " GO";
            Write(g, "CAPCOM  >  " + call, 18, h - 22, 12, go == sc.Count ? Go : Caution, "Consolas", FontStyle.Bold, StringAlignment.Near);
            Write(g, sc.Date + "  /  " + sc.Blocks, w - 18, h - 22, 12, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
        }

        private static void MissionHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, p = sc.Phase;
            Fill(g, new RectangleF(0, 0, w, 62), Navy);
            Fill(g, new RectangleF(0, 62, w, 3), s.Primary);
            Rocket(g, 34, 31, p, s);
            Write(g, "FLIGHT DIRECTOR CONSOLE  /  LOCAL TELEMETRY", 62, 8, 11, Hex(0xA9C3EE), "Consolas", FontStyle.Regular,
                StringAlignment.Near);
            float clusterY = sc.Tall ? 72 : 8, right = w - 18;
            float clockW = Measure(g, sc.Clock, "Consolas", FontStyle.Bold, 26);
            if (sc.Tall) Fill(g, new RectangleF(0, 66, w, 34), s.Panel);
            Write(g, sc.Clock, right, clusterY - (sc.Tall ? 4 : 0), 26, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            string doy = "DOY " + sc.Day.ToString("000", Inv);
            if (sc.Tall) Write(g, doy + "  /  " + sc.Date, 18, clusterY + 2, 12, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
            else Write(g, doy + "  /  " + sc.Date, right, 41, 11, Hex(0xA9C3EE), "Consolas", FontStyle.Regular, StringAlignment.Far);
            float lampX = right - clockW - 20, lampY = clusterY + 15 - (sc.Tall ? 2 : 0);
            bool lit = sc.Live && Pulse(p, 6, 0) > .35f;
            if (lit) Dot(g, Fade(s.Primary, 70), lampX, lampY, 11);
            Dot(g, sc.Live ? (lit ? s.Primary : Hex(0x7A2010)) : s.Label, lampX, lampY, 6);
            Write(g, sc.Live ? "LIVE" : "LOS", lampX - 12, lampY - 8, 12, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            float titleRight = sc.Tall ? w - 18 : lampX - 60;
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, "Arial Black,Segoe UI Black", FontStyle.Regular, 26, 14, titleRight - 62);
            Write(g, title, 60, 22 + (26 - size) * .5f, size, Color.White, "Arial Black,Segoe UI Black", FontStyle.Regular,
                StringAlignment.Near);
        }

        private static void Rocket(Graphics g, float cx, float cy, float p, Skin s)
        {
            Dot(g, Fade(Color.White, 26), cx, cy, 24);
            float flame = 7 + 6 * Pulse(p, 7, 0);
            using (var fire = new SolidBrush(Caution))
                g.FillPolygon(fire, new[] { new PointF(cx - 4, cy + 10), new PointF(cx, cy + 10 + flame), new PointF(cx + 4, cy + 10) });
            using (var fire = new SolidBrush(s.Primary))
                g.FillPolygon(fire, new[] { new PointF(cx - 2.5f, cy + 10), new PointF(cx, cy + 10 + flame * .6f), new PointF(cx + 2.5f, cy + 10) });
            using (var hull = new SolidBrush(Color.White))
            {
                g.FillPolygon(hull, new[] { new PointF(cx, cy - 18), new PointF(cx + 5, cy - 9), new PointF(cx + 5, cy + 10),
                    new PointF(cx - 5, cy + 10), new PointF(cx - 5, cy - 9) });
                g.FillPolygon(hull, new[] { new PointF(cx - 5, cy + 2), new PointF(cx - 11, cy + 12), new PointF(cx - 5, cy + 10) });
                g.FillPolygon(hull, new[] { new PointF(cx + 5, cy + 2), new PointF(cx + 11, cy + 12), new PointF(cx + 5, cy + 10) });
            }
            Dot(g, Navy, cx, cy - 4, 2.2f);
        }

        private static void Station(Scene sc, RectangleF r, string label)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            Fill(g, r, s.Panel);
            using (var pen = new Pen(s.Rule)) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            using (var pen = new Pen(s.Secondary, 2))
            {
                const float k = 10;
                g.DrawLines(pen, new[] { new PointF(r.X, r.Y + k), new PointF(r.X, r.Y), new PointF(r.X + k, r.Y) });
                g.DrawLines(pen, new[] { new PointF(r.Right - k, r.Bottom), new PointF(r.Right, r.Bottom), new PointF(r.Right, r.Bottom - k) });
            }
            Write(g, label, r.X + 10, r.Y + 6, 10, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
        }

        private static void GroundTrack(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            Station(sc, r, "GROUND TRACK  /  VR-1");
            var map = RectangleF.FromLTRB(r.X + 10, r.Y + 24, r.Right - 10, r.Bottom - 10);
            if (map.Width < 40 || map.Height < 30) return;
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(map, CombineMode.Intersect);
                Fill(g, map, Hex(0x0A1322));
                var dots = new List<RectangleF>();
                const float step = 6;
                for (float y = map.Y + step / 2; y < map.Bottom; y += step)
                {
                    float v = (y - map.Y) / map.Height, polar = Math.Abs(v - .5f) * 2;
                    for (float x = map.X + step / 2; x < map.Right; x += step)
                    {
                        float u = (x - map.X) / map.Width;
                        float n = Noise(u * 7, v * 3.5f, 5) * .7f + Noise(u * 17, v * 8, 9) * .3f - polar * polar * .2f;
                        if (n > .56f) dots.Add(new RectangleF(x - 1.3f, y - 1.3f, 2.6f, 2.6f));
                    }
                }
                if (dots.Count > 0) using (var land = new SolidBrush(Hex(0x2C4A70))) g.FillRectangles(land, dots.ToArray());
                using (var pen = new Pen(Fade(s.Rule, 200)))
                {
                    for (int i = 1; i < 12; i++) g.DrawLine(pen, map.X + map.Width * i / 12, map.Y, map.X + map.Width * i / 12, map.Bottom);
                    for (int i = 1; i < 6; i++) g.DrawLine(pen, map.X, map.Y + map.Height * i / 6, map.Right, map.Y + map.Height * i / 6);
                }
                Line(g, Fade(s.Secondary, 110), 1, map.X, map.Y + map.Height / 2, map.Right, map.Y + map.Height / 2);
                var path = new PointF[121];
                for (int i = 0; i < path.Length; i++) path[i] = OrbitPoint(map, i / 120f);
                int split = Math.Max(1, Math.Min(119, (int)(p * 120)));
                var past = new PointF[split + 1];
                var future = new PointF[121 - split];
                Array.Copy(path, past, past.Length);
                Array.Copy(path, split, future, 0, future.Length);
                using (var pen = new Pen(Fade(s.Secondary, 230), 2)) g.DrawLines(pen, past);
                using (var pen = new Pen(Fade(s.Secondary, 110), 1.5f) { DashStyle = DashStyle.Dash }) g.DrawLines(pen, future);
                PointF craft = OrbitPoint(map, p);
                string[] names = { "GDS", "MAD", "CBR" };
                float[] su = { .16f, .47f, .79f }, sv = { .64f, .3f, .7f };
                for (int i = 0; i < 3; i++)
                {
                    var site = new PointF(map.X + su[i] * map.Width, map.Y + sv[i] * map.Height);
                    float dx = site.X - craft.X, dy = site.Y - craft.Y;
                    bool aos = Math.Sqrt(dx * dx + dy * dy) < map.Width * .2f;
                    if (aos)
                        using (var pen = new Pen(Fade(Go, (int)(90 + 140 * Pulse(p, 8, i * .3f))), 1.5f) { DashStyle = DashStyle.Dot })
                            g.DrawLine(pen, site, craft);
                    using (var brush = new SolidBrush(aos ? Go : s.Label))
                        g.FillPolygon(brush, new[] { new PointF(site.X, site.Y - 6), new PointF(site.X + 5, site.Y + 4), new PointF(site.X - 5, site.Y + 4) });
                    Write(g, names[i], site.X + 8, site.Y - 4, 10, aos ? Go : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                }
                using (var brush = new SolidBrush(Fade(s.Secondary, 30))) g.FillEllipse(brush, craft.X - 34, craft.Y - 34, 68, 68);
                using (var pen = new Pen(Fade(s.Secondary, 120))) g.DrawEllipse(pen, craft.X - 34, craft.Y - 34, 68, 68);
                using (var brush = new SolidBrush(Color.White))
                    g.FillPolygon(brush, new[] { new PointF(craft.X, craft.Y - 7), new PointF(craft.X + 7, craft.Y), new PointF(craft.X, craft.Y + 7), new PointF(craft.X - 7, craft.Y) });
                Dot(g, s.Primary, craft.X, craft.Y, 2.5f);
                Meter lead = sc.M[0];
                string tag = "VR-1  " + lead.Short + "  " + ReadingLabel(lead);
                float tw = Measure(g, tag, "Consolas", FontStyle.Bold, 14) + 12;
                float lx = craft.X + 14 + tw > map.Right ? craft.X - 14 - tw : craft.X + 14, ly = craft.Y < map.Y + 30 ? craft.Y + 12 : craft.Y - 26;
                Fill(g, new RectangleF(lx, ly, tw, 22), s.Background);
                Write(g, tag, lx + 6, ly + 2, 14, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Near);
            }
            finally { g.Restore(state); }
        }
        private static PointF OrbitPoint(RectangleF map, float u)
        {
            return new PointF(map.X + u * map.Width, map.Y + map.Height * (.5f - .34f * (float)Math.Sin(2 * Math.PI * (u + .1))));
        }

        private static void Strip(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            Station(sc, r, "STRIP CHART  /  60 S");
            var plot = RectangleF.FromLTRB(r.X + 12, r.Y + 26, r.Right - 12, r.Bottom - 12);
            if (plot.Width < 40 || plot.Height < 20) return;
            using (var pen = new Pen(Fade(s.Rule, 220)))
            {
                for (int i = 0; i <= 4; i++) g.DrawLine(pen, plot.X, plot.Y + plot.Height * i / 4, plot.Right, plot.Y + plot.Height * i / 4);
                for (int i = 0; i <= 6; i++) g.DrawLine(pen, plot.X + plot.Width * i / 6, plot.Y, plot.X + plot.Width * i / 6, plot.Bottom);
            }
            Color[] colors = { s.Primary, s.Secondary, Go };
            float legend = r.Right - 12;
            for (int i = Math.Min(3, sc.Count) - 1; i >= 0; i--)
            {
                Meter m = sc.M[i];
                PointF head;
                if (Spark(g, m, plot, colors[i], 3, Color.Transparent, out head)) Dot(g, colors[i], head.X, head.Y, 4.5f);
                float used = Write(g, m.Short, legend, r.Y + 4, 13, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
                Fill(g, new RectangleF(legend - used - 18, r.Y + 11, 12, 3), colors[i]);
                legend -= used + 28;
            }
            float sweep = plot.X + Loop(sc.Phase, 1, 0) * plot.Width;
            using (var brush = new LinearGradientBrush(new RectangleF(sweep - 60, plot.Y, 61, plot.Height), Color.Transparent,
                Fade(s.Secondary, 60), LinearGradientMode.Horizontal))
                g.FillRectangle(brush, sweep - 60, plot.Y, 60, plot.Height);
            Line(g, Fade(Color.White, 160), 1, sweep, plot.Y, sweep, plot.Bottom);
        }

        private static void Board(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            Station(sc, r, "SUBSYSTEM STATUS");
            float pillX = r.Right - 92, valueRight = pillX - 14, nameX = r.X + 48, nameRight = valueRight - r.Width * .32f;
            Write(g, "ID", r.X + 12, r.Y + 26, 10, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
            Write(g, "SUBSYSTEM / LEVEL", nameX, r.Y + 26, 10, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Near);
            Write(g, "VALUE", valueRight, r.Y + 26, 10, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            Write(g, "STATUS", pillX + 36, r.Y + 26, 10, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Center);
            float rowsTop = r.Y + 46, rowH = (r.Bottom - 8 - rowsTop) / sc.Count;
            for (int i = 0; i < sc.Count; i++)
            {
                Meter m = sc.M[i];
                float readH = Math.Min(94, rowH);
                float y = rowsTop + i * rowH, mid = y + readH / 2;
                Line(g, s.Rule, 1, r.X + 8, y, r.Right - 8, y);
                string word;
                Color tone;
                if (!m.Ready && !m.Warming) { word = "NO-GO"; tone = s.Primary; }
                else if (m.Warming) { word = "STBY"; tone = Caution; }
                else if (m.Stale) { word = "STALE"; tone = Caution; }
                else if (m.High) { word = "HOLD"; tone = Caution; }
                else { word = "GO"; tone = Go; }
                Write(g, m.Tag, r.X + 12, mid - 9, 14, s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Near);
                FittedLabel(g, m.Name, new RectangleF(nameX, y + 1, nameRight - nameX, readH * .62f), 24, s.Ink, Semibold, FontStyle.Bold);
                var bar = new RectangleF(nameX, y + readH * .7f, nameRight - nameX, 6);
                Fill(g, bar, s.Rule);
                if (m.Ready)
                {
                    Fill(g, new RectangleF(bar.X, bar.Y, bar.Width * m.Level, bar.Height), tone);
                    if (!IsLive(sc.Codes[i])) Fill(g, new RectangleF(bar.X + bar.Width * m.Peak - 1, bar.Y - 2, 3, 10), s.Ink);
                }
                if (rowH - readH > 40)
                {
                    var trace = RectangleF.FromLTRB(nameX, y + readH, valueRight, y + rowH - 12);
                    PointF tip;
                    if (Spark(g, m, trace, tone, 3, Fade(tone, 35), out tip)) Dot(g, s.Ink, tip.X, tip.Y, 4);
                }
                Readout(g, m, new RectangleF(nameRight + 8, y + 4, valueRight - nameRight - 8, readH - 8), 43,
                    m.Ready ? s.Ink : s.Label, s.Label, Numeral, StringAlignment.Far);
                float ph = Math.Min(30, rowH - 4);
                var pill = new RectangleF(pillX, mid - ph / 2, 80, ph);
                FillRound(g, pill, 4, word == "STBY" ? Mix(tone, s.Ink, Pulse(p, 3, 0) * .25f) : tone);
                Center(g, word, pill, Math.Min(17, ph * .65f), s.Background, "Consolas", FontStyle.Bold);
            }
        }
    }
}
