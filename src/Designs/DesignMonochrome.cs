using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void MonochromePrint(Scene sc, bool stairs)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF a = EditorialHeader(sc, ThemeNames[s.Id].ToUpperInvariant() + (stairs ? "  /  PLATE 02" : "  /  PLATE 01"),
                "Georgia", s.Ink, s.Ink);
            RectangleF plate = new RectangleF(a.X, a.Y, sc.Tall ? a.Width : a.Width * .56f,
                sc.Tall ? a.Height * .46f : a.Height);
            RectangleF r = RectangleF.Inflate(plate, -8, -8);
            float phase = sc.Animated ? sc.Phase : .25f;
            using (var frame = new Pen(s.Ink))
            {
                Box(g, frame, plate);
                Box(g, frame, RectangleF.Inflate(plate, -4, -4));
            }
            var state = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                if (stairs) StairPrint(g, r, s, phase);
                else CurrentPrint(g, r, s, phase);
            }
            finally { g.Restore(state); }

            var readings = sc.Tall ? RectangleF.FromLTRB(a.Left, plate.Bottom + 20, a.Right, a.Bottom) :
                RectangleF.FromLTRB(plate.Right + 25, a.Top, a.Right, a.Bottom);
            float foot = sc.Count == 1 ? readings.Bottom : readings.Y + readings.Height * (sc.Tall ? .48f : .57f);
            EditorialLead(sc, RectangleF.FromLTRB(readings.Left + 4, readings.Top, readings.Right, foot - 6),
                "Georgia", s.Ink, s.Label, s.Ink, 160);
            EditorialIndex(sc, RectangleF.FromLTRB(readings.Left, foot + 3, readings.Right, readings.Bottom),
                sc.Tall ? 2 : 3, s.Ink, s.Label, s.Ink, true);
        }

        private static PointF CurrentPoint(RectangleF r, float tile, int x, int y, float phase)
        {
            double wave = (x * .72 + y * .48 + phase * Math.PI * 2);
            float px = (x + ((y & 1) == 0 ? 0 : .5f)) * tile;
            return new PointF(r.X + px + tile * .22f * (float)Math.Sin(wave),
                r.Y + tile * (y * .53f + .25f * (float)Math.Cos(wave - y * .8f)));
        }

        private static void CurrentPrint(Graphics g, RectangleF r, Skin s, float phase)
        {
            float tile = Math.Min(r.Width, r.Height) * .23f;
            int cols = (int)Math.Ceiling(r.Width / tile) + 2, rows = (int)Math.Ceiling(r.Height / (tile * .53f)) + 2;
            using (var ink = new SolidBrush(s.Ink))
            using (var hatch = new Pen(Fade(s.Ink, 130), 1.2f))
            {
                for (int y = -2; y < rows; y++)
                    for (int x = -2; x < cols; x++)
                    {
                        PointF a = CurrentPoint(r, tile, x, y, phase);
                        PointF b = CurrentPoint(r, tile, x + 1, y, phase);
                        PointF c = CurrentPoint(r, tile, x + ((y & 1) == 0 ? 0 : 1), y + 1, phase);
                        PointF d = CurrentPoint(r, tile, x + ((y & 1) == 0 ? 0 : 1), y - 1, phase);
                        bool reverse = ((x + y) & 1) == 0;
                        PointF filled = reverse ? c : d, ruled = reverse ? d : c;
                        g.FillPolygon(ink, new[] { a, b, filled });
                        // The line families share the triangle's vertices, so the pattern stays joined while it bends.
                        for (int k = 1; k < 8; k++)
                        {
                            float t = k / 8f;
                            g.DrawLine(hatch, FoldBetween(ruled, a, t), FoldBetween(ruled, b, t));
                        }
                    }
            }
        }

        private static PointF StairPoint(RectangleF r, float unit, float x, float y, float z)
        {
            return new PointF(r.X + r.Width / 2 + (x - y) * unit, r.Y + r.Height * .59f + ((x + y) * .51f - z) * unit);
        }

        private static void StairPrint(Graphics g, RectangleF r, Skin s, float phase)
        {
            const int steps = 12;
            float unit = Math.Min(r.Width / 31, r.Height / 22);
            var corners = new[] { new PointF(-6, -6), new PointF(6, -6), new PointF(6, 6), new PointF(-6, 6) };
            using (var ink = new Pen(s.Ink, Math.Max(1, unit * .085f)))
            using (var etched = new Pen(Fade(s.Ink, 135), 1))
            using (var riser = new SolidBrush(s.Ink))
            using (var paper = new SolidBrush(s.Background))
            {
                foreach (PointF corner in corners)
                {
                    PointF high = StairPoint(r, unit, corner.X, corner.Y, steps * .38f);
                    PointF low = StairPoint(r, unit, corner.X, corner.Y, 0);
                    PointF[] stringer = { high, new PointF(high.X + unit * .66f, high.Y + unit * .33f),
                        new PointF(low.X + unit * .66f, low.Y + unit * .33f), low };
                    g.FillPolygon(paper, stringer);
                    g.DrawPolygon(ink, stringer);
                    for (int j = 1; j < steps; j++)
                    {
                        PointF tick = FoldBetween(high, low, j / (float)steps);
                        g.DrawLine(etched, tick.X, tick.Y, tick.X + unit * .66f, tick.Y + unit * .33f);
                    }
                }
                // Back flights go down first; each flight climbs toward the next at a contradictory height.
                foreach (int side in new[] { 0, 3, 1, 2 })
                {
                    PointF a = corners[side], b = corners[(side + 1) % 4];
                    float ox = (b.Y - a.Y) / 5, oy = (a.X - b.X) / 5;
                    for (int i = 0; i < steps; i++)
                    {
                        float z = i * .38f;
                        PointF p = FoldBetween(a, b, i / (float)steps), q = FoldBetween(a, b, (i + 1f) / steps);
                        PointF inner = StairPoint(r, unit, p.X, p.Y, z), outer = StairPoint(r, unit, p.X + ox, p.Y + oy, z);
                        PointF end = StairPoint(r, unit, q.X, q.Y, z), endOuter = StairPoint(r, unit, q.X + ox, q.Y + oy, z);
                        PointF lip = StairPoint(r, unit, q.X, q.Y, z + .38f), lipOuter = StairPoint(r, unit, q.X + ox, q.Y + oy, z + .38f);
                        PointF[] tread = { inner, outer, endOuter, end };
                        g.FillPolygon(paper, tread);
                        g.DrawPolygon(ink, tread);
                        g.FillPolygon(riser, new[] { end, endOuter, lipOuter, lip });
                        for (int j = 1; j < 6; j++)
                        {
                            float t = j / 6f;
                            g.DrawLine(etched, FoldBetween(inner, outer, t), FoldBetween(end, endOuter, t));
                        }
                    }
                }
                // Fade through the impossible joints instead of drawing a jump between heights.
                float lap = (phase + .125f) % 1 * 4;
                int flight = (int)lap;
                float fraction = lap - flight;
                PointF from = corners[flight], to = corners[(flight + 1) % 4];
                PointF pos = FoldBetween(from, to, fraction);
                PointF bead = StairPoint(r, unit, pos.X + (to.Y - from.Y) / 10, pos.Y + (from.X - to.X) / 10,
                    (float)Math.Floor(fraction * steps) * .38f + .48f);
                float opacity = Math.Min(1, Math.Min(fraction, 1 - fraction) * 12);
                Dot(g, Fade(s.Background, (int)(255 * opacity)), bead.X, bead.Y, unit * .45f);
                Dot(g, Fade(s.Ink, (int)(255 * opacity)), bead.X, bead.Y, unit * .32f);
            }
        }
    }
}
