using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private sealed class CamoTexture
        {
            internal readonly int W, H;
            internal readonly RectangleF[][] Runs;
            internal CamoTexture(int w, int h, RectangleF[][] runs) { W = w; H = h; Runs = runs; }
        }
        // Immutable once published; a resize simply builds and swaps a new texture.
        private static volatile CamoTexture CamoCache;
        private static readonly int[] CamoTones = { 0xD5DBE0, 0xAEB8C1, 0x7D8994 };
        private const string Stencil = "Bahnschrift SemiBold Condensed,Bahnschrift Condensed,Arial Narrow,Segoe UI Semibold";

        private static int CamoTone(int x, int y)
        {
            float n = Noise(x / 9f, y / 9f, 31) * .62f + Noise(x / 3.5f, y / 3.5f, 47) * .38f;
            return n < .45f ? 0 : n < .57f ? 1 : n < .67f ? 2 : 3;
        }
        private static CamoTexture CamoFor(float w, float h)
        {
            int width = (int)Math.Ceiling(w), height = (int)Math.Ceiling(h);
            CamoTexture cached = CamoCache;
            if (cached != null && cached.W == width && cached.H == height) return cached;
            const int cell = 6;
            int cols = (width + cell - 1) / cell, rows = (height + cell - 1) / cell;
            var lists = new[] { new List<RectangleF>(), new List<RectangleF>(), new List<RectangleF>() };
            for (int y = 0; y < rows; y++)
            {
                int start = 0, tone = CamoTone(0, y);
                for (int x = 1; x <= cols; x++)
                {
                    int t = x < cols ? CamoTone(x, y) : -1;
                    if (t == tone) continue;
                    if (tone > 0) lists[tone - 1].Add(new RectangleF(start * cell, y * cell, (x - start) * cell, cell));
                    start = x;
                    tone = t;
                }
            }
            cached = new CamoTexture(width, height, new[] { lists[0].ToArray(), lists[1].ToArray(), lists[2].ToArray() });
            CamoCache = cached;
            return cached;
        }

        // Snow digital pattern behind chamfered white plates, each carrying a tactical dial and a stepped trace.
        private static void Camo(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            CamoTexture texture = CamoFor(w, h);
            SmoothingMode smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            for (int i = 0; i < 3; i++)
                if (texture.Runs[i].Length > 0)
                    using (var brush = new SolidBrush(Hex(CamoTones[i]))) g.FillRectangles(brush, texture.Runs[i]);
            g.SmoothingMode = smoothing;

            var head = new RectangleF(14, 12, w - 28, sc.Tall ? 100 : 62);
            CamoPlate(g, head, s, 14);
            float cx = head.X + 32, cy = head.Y + 31;
            using (var pen = new Pen(s.Ink, 2))
            {
                g.DrawEllipse(pen, cx - 16, cy - 16, 32, 32);
                g.DrawEllipse(pen, cx - 7, cy - 7, 14, 14);
                g.DrawLine(pen, cx - 22, cy, cx - 10, cy); g.DrawLine(pen, cx + 10, cy, cx + 22, cy);
                g.DrawLine(pen, cx, cy - 22, cx, cy - 10); g.DrawLine(pen, cx, cy + 10, cx, cy + 22);
            }
            Dot(g, s.Primary, cx, cy, 3);
            Tracked(g, "FIELD TELEMETRY  /  " + sc.Blocks, head.X + 64, head.Y + 7, 10, s.Label, "Consolas", FontStyle.Bold, 1.5f,
                StringAlignment.Near);
            string clock = sc.Clock;
            float tagW = Measure(g, clock, "Consolas", FontStyle.Bold, 20) + 22;
            float rowY = sc.Tall ? head.Y + 62 : head.Y + 14;
            var tag = new RectangleF(head.Right - 14 - tagW, rowY, tagW, 32);
            using (var path = Chamfer(tag, 7)) using (var brush = new SolidBrush(s.Ink)) g.FillPath(brush, path);
            Center(g, clock, tag, 20, Color.White, "Consolas", FontStyle.Bold);
            bool rec = sc.Live && Pulse(p, 4, 0) > .45f;
            float recX = tag.X - 58;
            Dot(g, sc.Live ? (rec ? s.Primary : Fade(s.Primary, 70)) : s.Label, recX + 8, rowY + 16, 6);
            Write(g, sc.Live ? "REC" : "HOLD", recX + 18, rowY + 7, 14, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Near);
            if (sc.Tall) Write(g, sc.Date, head.X + 64, rowY + 7, 14, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
            string title = sc.Title.ToUpperInvariant();
            float titleRight = sc.Tall ? head.Right - 14 : recX - 16, size = Fit(g, ref title, Stencil, FontStyle.Bold, 34, 16, titleRight - head.X - 64);
            Write(g, title, head.X + 62, head.Y + 19 + (34 - size) * .55f, size, s.Ink, Stencil, FontStyle.Bold, StringAlignment.Near);

            var area = RectangleF.FromLTRB(14, head.Bottom + 12, w - 14, h - 42);
            RectangleF[] cells = Cells(area, sc.Count, sc.Tall ? (sc.Count == 1 ? 1 : 2) : sc.Count, 12);
            for (int i = 0; i < sc.Count; i++) CamoGauge(sc, sc.M[i], cells[i]);

            var foot = new RectangleF(14, h - 32, w - 28, 22);
            CamoPlate(g, foot, s, 6);
            string line = "UNIT " + sc.Title.ToUpperInvariant() + "  /  " + sc.Date + "  /  60 S WINDOW";
            float footSize = Fit(g, ref line, "Consolas", FontStyle.Bold, 11, 9, foot.Width - 24);
            Write(g, line, foot.X + 12, foot.Y + 4, footSize, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Near);
            float scan = foot.X + Loop(p, 1, 0) * (foot.Width - 70);
            Fill(g, new RectangleF(scan, foot.Bottom - 3, 70, 3), s.Primary);
        }

        private static void CamoPlate(Graphics g, RectangleF r, Skin s, float cut)
        {
            using (var shadow = Chamfer(new RectangleF(r.X + 3, r.Y + 3, r.Width, r.Height), cut))
            using (var brush = new SolidBrush(Fade(s.Ink, 34))) g.FillPath(brush, shadow);
            using (var path = Chamfer(r, cut))
            {
                using (var brush = new SolidBrush(Fade(s.Panel, 244))) g.FillPath(brush, path);
                using (var pen = new Pen(s.Rule, 1.5f)) g.DrawPath(pen, path);
            }
        }

        private static void CamoGauge(Scene sc, Meter m, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Width < 80 || r.Height < 120) return;
            CamoPlate(g, r, s, 16);
            string name = m.Short;
            float tagSize = Fit(g, ref name, "Consolas", FontStyle.Bold, 16, 9, r.Width - 72);
            float tagW = Measure(g, name, "Consolas", FontStyle.Bold, tagSize) + 18;
            using (var path = Chamfer(new RectangleF(r.X + 10, r.Y + 10, tagW, 22), 6))
            using (var brush = new SolidBrush(s.Ink)) g.FillPath(brush, path);
            Write(g, name, r.X + 19, r.Y + 13, tagSize, Color.White, "Consolas", FontStyle.Bold, StringAlignment.Near);
            Write(g, "#" + m.Tag, r.Right - 12, r.Y + 13, 12, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            bool wide = r.Width > r.Height * 1.45f;
            float d, cx, cy;
            RectangleF trace;
            if (wide)
            {
                d = Math.Min(r.Height - 56, r.Width * .42f);
                cx = r.X + 22 + d / 2; cy = r.Y + 40 + d / 2;
                trace = RectangleF.FromLTRB(cx + d / 2 + 34, r.Y + 64, r.Right - 18, r.Bottom - 30);
            }
            else
            {
                d = Math.Min(r.Width - 30, r.Height - 150);
                cx = r.X + r.Width / 2; cy = r.Y + 40 + d / 2;
                trace = RectangleF.FromLTRB(r.X + 14, cy + d / 2 + 34, r.Right - 14, r.Bottom - 26);
            }
            if (d > 40) CamoDial(sc, m, cx, cy, d / 2);
            FittedLabel(g, MeterNote(sc, m.Ordinal - 1), new RectangleF(trace.X, trace.Y - 24, trace.Width - 44, 23),
                15, s.Ink, "Consolas", FontStyle.Bold);
            Write(g, IsLive(sc.Codes[m.Ordinal - 1]) ? "FEED" : "60 S", trace.Right, trace.Y - 20, 13, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            if (trace.Height < 14 || trace.Width < 30) return;
            using (var pen = new Pen(s.Rule) { DashStyle = DashStyle.Dot })
            {
                g.DrawRectangle(pen, trace.X, trace.Y, trace.Width, trace.Height);
                g.DrawLine(pen, trace.X, trace.Y + trace.Height / 2, trace.Right, trace.Y + trace.Height / 2);
            }
            using (var hatch = new HatchBrush(HatchStyle.LightUpwardDiagonal, Fade(s.Secondary, 120), Color.Transparent))
            using (var pen = new Pen(s.Secondary, 2))
                foreach (PointF[] run in m.Runs)
                {
                    var steps = new List<PointF>(run.Length * 2);
                    for (int i = 0; i < run.Length; i++)
                    {
                        PointF at = Place(run[i], trace);
                        if (i > 0) steps.Add(new PointF(at.X, steps[steps.Count - 1].Y));
                        steps.Add(at);
                    }
                    if (steps.Count < 2) continue;
                    PointF[] line = steps.ToArray();
                    steps.Add(new PointF(line[line.Length - 1].X, trace.Bottom));
                    steps.Add(new PointF(line[0].X, trace.Bottom));
                    g.FillPolygon(hatch, steps.ToArray());
                    g.DrawLines(pen, line);
                }
            FittedLabel(g, m.Name, new RectangleF(trace.X, trace.Bottom + 1, trace.Width, 22), 15, s.Ink, Semibold, FontStyle.Bold);
        }

        private static void CamoDial(Scene sc, Meter m, float cx, float cy, float radius)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            using (var pen = new Pen(s.Ink, 1.5f))
                for (int i = 0; i < 60; i++)
                {
                    float a = 135 + 270f * i / 59;
                    bool major = i % 6 == 0, lit = m.Ready && i / 59f <= m.Level + .001f;
                    pen.Color = lit ? s.Primary : major ? s.Ink : s.Rule;
                    pen.Width = major ? 2.2f : 1.4f;
                    g.DrawLine(pen, Polar(cx, cy, radius * (major ? .84f : .89f), a), Polar(cx, cy, radius, a));
                }
            float track = radius * .74f;
            using (var pen = new Pen(s.Rule, 7)) g.DrawArc(pen, cx - track, cy - track, track * 2, track * 2, 135, 270);
            if (m.Ready && m.Level > .002f)
                using (var pen = new Pen(s.Primary, 7)) g.DrawArc(pen, cx - track, cy - track, track * 2, track * 2, 135, 270 * m.Level);
            float ring = radius * .58f, spin = 360 * sc.Phase;
            using (var pen = new Pen(s.Secondary, 2))
                for (int i = 0; i < 4; i++) g.DrawArc(pen, cx - ring, cy - ring, ring * 2, ring * 2, spin + i * 90 + 15, 55);
            using (var pen = new Pen(Fade(s.Secondary, 150), 1.2f))
                for (int i = 0; i < 4; i++)
                {
                    float a = -spin * 2 + i * 90;
                    g.DrawLine(pen, Polar(cx, cy, ring * .78f, a), Polar(cx, cy, ring * .94f, a));
                }
            if (m.Ready)
            {
                float angle = 135 + 270 * m.Level;
                using (var pen = new Pen(s.Ink, 3.5f) { EndCap = LineCap.Triangle })
                    g.DrawLine(pen, Polar(cx, cy, radius * .1f, angle + 180), Polar(cx, cy, radius * .66f, angle));
                PointF peak = Polar(cx, cy, radius * .94f, 135 + 270 * m.Peak);
                Dot(g, s.Secondary, peak.X, peak.Y, 4);
            }
            Dot(g, s.Ink, cx, cy, 5);
            Dot(g, s.Primary, cx, cy, 2);
            var lcd = new RectangleF(cx - radius * .79f, cy + radius * .41f, radius * 1.58f, radius * .61f);
            using (var path = Chamfer(lcd, 6))
            using (var brush = new SolidBrush(s.Ink)) g.FillPath(brush, path);
            Readout(g, m, RectangleF.Inflate(lcd, -6, -4), radius * .54f, m.High ? Hex(0xFF9150) : Color.White,
                Hex(0xBEDBFF), Condensed, StringAlignment.Center);
        }
    }
}
