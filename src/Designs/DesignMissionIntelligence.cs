using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static RectangleF IntelligencePlate(Scene sc, RectangleF area, float width, float height)
        {
            return new RectangleF(area.X, area.Y, sc.Tall ? area.Width : area.Width * width,
                sc.Tall ? area.Height * height : area.Height);
        }

        private static void IntelligenceNumbers(Scene sc, RectangleF a, RectangleF plate)
        {
            Skin s = sc.S;
            RectangleF r = sc.Tall ? RectangleF.FromLTRB(a.Left, plate.Bottom + 20, a.Right, a.Bottom) :
                RectangleF.FromLTRB(plate.Right + 22, a.Top, a.Right, a.Bottom);
            float foot = sc.Count == 1 ? r.Bottom : r.Y + r.Height * (sc.Tall ? .46f : .52f);
            EditorialLead(sc, RectangleF.FromLTRB(r.Left + 4, r.Top, r.Right, foot - 7), Numeral,
                s.Ink, s.Label, EditorialSignal(s, sc.M[0]), 171);
            EditorialIndex(sc, RectangleF.FromLTRB(r.Left, foot + 3, r.Right, r.Bottom),
                sc.Tall ? 2 : 3, s.Ink, s.Label, s.Secondary, true);
        }

        private static void OrbitalRelay(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF a = EditorialHeader(sc, "ORBITAL RELAY  /  DOWNLINK", Heavy, s.Ink, s.Primary);
            RectangleF plate = IntelligencePlate(sc, a, .55f, .46f);
            Fill(g, plate, s.Panel);
            float cx = plate.X + plate.Width * .5f, cy = plate.Y + plate.Height * .48f;
            float outer = Math.Min(plate.Width, plate.Height) * .43f;
            float phase = sc.Animated ? sc.Phase : .25f;
            // Each numbered orbit carries a configured block; the moving bead is decorative, the arc is data.
            using (var grid = new Pen(s.Rule))
            using (var data = new Pen(s.Primary, 2))
            {
                Box(g, grid, plate);
                Cross(g, grid, cx, cy, outer * 1.13f);
                for (int i = 0; i < sc.Count; i++)
                {
                    Meter m = sc.M[i];
                    float r = outer * (.39f + .61f * (i + 1) / sc.Count);
                    var bounds = new RectangleF(cx - r, cy - r, r * 2, r * 2);
                    g.DrawEllipse(grid, bounds);
                    float start = -90 + i * 24;
                    data.Color = EditorialSignal(s, m);
                    if (m.Ready && m.Level > .001f) g.DrawArc(data, bounds, start, 359 * m.Level);
                    PointF node = Polar(cx, cy, r, start + phase * 360 * (i % 2 == 0 ? 1 : -1));
                    if (m.Ready) Dot(g, s.Ink, node.X, node.Y, i == 0 ? 5 : 3);
                }
                for (int i = 0; i < 24; i++)
                {
                    PointF inner = Polar(cx, cy, outer + 7, i * 15), end = Polar(cx, cy, outer + (i % 6 == 0 ? 17 : 12), i * 15);
                    g.DrawLine(grid, inner, end);
                }
            }
            FittedLabel(g, "OUTER RING  " + sc.M[sc.Count - 1].Tag,
                new RectangleF(plate.X + 9, plate.Bottom - 25, plate.Width - 18, 21), 16, s.Label, "Consolas", FontStyle.Regular);
            IntelligenceNumbers(sc, a, plate);
        }

        private static void BlackArchive(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF a = EditorialHeader(sc, "BLACK ARCHIVE  /  LOCAL DEBRIEF", Heavy, s.Panel, s.Secondary);
            Fill(g, a, s.Panel);
            FittedLabel(g, "CHANNEL  /  READING  /  HISTORY",
                new RectangleF(a.X + 13, a.Y + 4, a.Width * .63f, 27), 18, s.Ink, "Consolas", FontStyle.Bold);
            FittedLabel(g, "FILE  " + sc.Count.ToString("00", Inv),
                new RectangleF(a.Right - 123, a.Y + 4, 110, 27), 19, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Far);
            RectangleF table = RectangleF.FromLTRB(a.X + 13, a.Y + 36, a.Right - 13, a.Bottom - 11);
            int columns = sc.Tall || sc.Count <= 6 ? 1 : 2;
            RectangleF[] rows = Cells(table, sc.Count, columns, 8);
            float phase = sc.Animated ? sc.Phase : .25f;
            for (int i = 0; i < rows.Length; i++)
            {
                Meter m = sc.M[i];
                RectangleF r = rows[i];
                float labelW = r.Width * .29f, valueW = r.Width * .31f;
                Line(g, s.Rule, 1, r.X, r.Y, r.Right, r.Y);
                FittedLabel(g, m.Tag + "  " + m.Short, new RectangleF(r.X + 3, r.Y + 4, labelW - 8, r.Height - 8),
                    25, s.Ink, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(r.X + labelW, r.Y + 5, valueW - 8, r.Height - 10),
                    67, m.Ready ? s.Ink : s.Label, s.Label, Numeral);
                var plot = new RectangleF(r.X + labelW + valueW + 6, r.Y + r.Height * .23f, r.Width - labelW - valueW - 10, r.Height * .54f);
                Line(g, s.Rule, 1, plot.X, plot.Bottom, plot.Right, plot.Bottom);
                PointF tip;
                if (!Spark(g, m, plot, s.Primary, 2, Fade(s.Primary, 33), out tip) && m.Ready)
                    Line(g, s.Primary, 3, plot.X, plot.Bottom, plot.X + plot.Width * m.Level, plot.Bottom);
                float cursor = plot.X + plot.Width * phase;
                Line(g, s.Rule, 1, cursor, plot.Top, cursor, plot.Bottom + 3);
            }
        }

        private static void DeepSignal(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF a = EditorialHeader(sc, "DEEP SIGNAL  /  TELEMETRY ARRAY", Heavy, s.Ink, s.Primary);
            RectangleF plate = IntelligencePlate(sc, a, .58f, .45f);
            Fill(g, plate, s.Panel);
            float phase = sc.Animated ? sc.Phase : .25f;
            float left = plate.X + 14, right = plate.Right - 15;
            using (var rule = new Pen(s.Rule)) Box(g, rule, plate);
            float top = plate.Y + 12, height = plate.Height - 26;
            float lane = height / sc.Count;
            var state = g.Save();
            try
            {
                g.SetClip(new RectangleF(left, top, right - left, height), CombineMode.Intersect);
                for (int i = 0; i < sc.Count; i++)
                {
                    Meter m = sc.M[i];
                    float y = top + (i + .5f) * lane;
                    float vanishing = plate.Y + plate.Height * .49f;
                    float amplitude = Math.Min(37, lane * .39f) * m.Level;
                    Line(g, s.Rule, 1, left, y, right, vanishing);
                    var trace = new PointF[81];
                    for (int n = 0; n < trace.Length; n++)
                    {
                        float t = n / (float)(trace.Length - 1);
                        float envelope = (1 - t) * (.38f + .62f * Pulse(phase, 1, t + i * .1f));
                        float wave = (float)Math.Sin((t * 10 - phase * 2 + i * .19) * Math.PI * 2);
                        trace[n] = new PointF(left + (right - left) * t, y + (vanishing - y) * t + wave * amplitude * envelope);
                    }
                    if (m.Ready)
                        using (var signal = new Pen(EditorialSignal(s, m), i == 0 ? 3 : 1.6f)) g.DrawLines(signal, trace);
                }
                for (int i = 1; i < 10; i++)
                {
                    float z = (i + phase) / 11;
                    float x = left + (right - left) * z;
                    float half = height * (1 - z) * .5f;
                    Line(g, s.Rule, 1, x, plate.Y + plate.Height * .5f - half, x, plate.Y + plate.Height * .5f + half);
                }
            }
            finally { g.Restore(state); }
            IntelligenceNumbers(sc, a, plate);
        }
    }
}
