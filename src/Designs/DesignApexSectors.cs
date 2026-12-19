using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Layout coordinates for a fictional circuit. The moving marker is decorative, not a simulated lap time.
        private static readonly PointF[] ApexKnots = {
            new PointF(.08f,.64f),new PointF(.18f,.50f),new PointF(.37f,.46f),new PointF(.63f,.13f),
            new PointF(.86f,.12f),new PointF(.92f,.23f),new PointF(.77f,.33f),new PointF(.73f,.47f),
            new PointF(.86f,.53f),new PointF(.84f,.68f),new PointF(.67f,.84f),new PointF(.53f,.78f),
            new PointF(.50f,.62f),new PointF(.40f,.68f),new PointF(.32f,.85f),new PointF(.12f,.92f),
            new PointF(.056f,.82f),new PointF(.05f,.72f) };
        private static readonly Color[] SectorColors = { Hex(0xFF674E), Hex(0xBD98FC), Hex(0xBAFF5D) };
        private static float[] SectorMeans(Meter m)
        {
            var sums = new float[3];
            var counts = new int[3];
            foreach (PointF[] run in m.Runs)
                foreach (PointF p in run)
                {
                    int k = Math.Max(0, Math.Min(2, (int)(p.X * 3)));
                    sums[k] += p.Y; counts[k]++;
                }
            for (int i = 0; i < 3; i++) sums[i] = counts[i] == 0 ? -1 : sums[i] / counts[i];
            return sums;
        }
        private static void CircuitMap(Scene sc, RectangleF map)
        {
            Graphics g = sc.G;
            for (int i = 0; i <= 18; i++)
                for (int j = 0; j <= 7; j++)
                    Fill(g, new RectangleF(map.X + i * map.Width / 18, map.Y + j * map.Height / 7, 1.5f, 1.5f), sc.S.Rule);
            var pts = new PointF[ApexKnots.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                PointF p = ApexKnots[i];
                pts[i] = new PointF(map.X + p.X * map.Width, map.Y + p.Y * map.Height);
            }
            using (var path = new GraphicsPath())
            {
                path.AddClosedCurve(pts, .28f);
                using (var road = new Pen(sc.S.Background, 17)) g.DrawPath(road, path);
                path.Flatten(null, .6f);
                var line = path.PathPoints;
                for (int sector = 0; sector < 3; sector++)
                {
                    int from = (sector * line.Length + 2) / 3, to = ((sector + 1) * line.Length + 2) / 3;
                    using (var pen = new Pen(SectorColors[sector], 5) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int i = from; i < to; i++) g.DrawLine(pen, line[i], line[(i + 1) % line.Length]);
                    PointF anchor = line[(from + to) / 2];
                    var tag = new RectangleF(Math.Max(map.Left, anchor.X - 16), Math.Max(map.Top, anchor.Y - 25), 34, 18);
                    FillRound(g, tag, 3, sc.S.Background);
                    FittedLabel(g, "S" + (sector + 1), tag, 13, SectorColors[sector], "Consolas", FontStyle.Bold, StringAlignment.Center);
                }
                float pos = Loop(sc.Phase, 1, 0) * line.Length;
                int k = Math.Min(line.Length - 1, (int)pos); float frac = pos - k;
                PointF a = line[k], b = line[(k + 1) % line.Length];
                float x = a.X + (b.X - a.X) * frac, y = a.Y + (b.Y - a.Y) * frac;
                Dot(g, Fade(Color.White, 56), x, y, 12); Dot(g, Color.White, x, y, 5);
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 4; col++)
                        Fill(g, new RectangleF(pts[0].X - 8 + col * 4, pts[0].Y - 4 + row * 4, 4, 4),
                            (col + row) % 2 == 0 ? sc.S.Ink : sc.S.Background);
            }
        }
        private static void ApexSectors(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S;
            float w = sc.W, h = sc.H, split = sc.Tall ? w : 538, deck = sc.Tall ? 469 : h;
            var board = new RectangleF(0, 0, split, deck);
            using (var bg = new LinearGradientBrush(board, Hex(0x413146), s.Background, 70)) g.FillRectangle(bg, board);
            for (int i = 0; i < 9; i++)
                Line(g, Fade(s.Primary, 34), 3, split - 210 + i * 15, 0, split - 270 + i * 15, 78);
            Fill(g, new RectangleF(20, 20, 54, 6), s.Primary);
            FittedLabel(g, "PIT ENGINEERING    /    TELEMETRY", new RectangleF(20, 32, split - 40, 22), 15, s.Ink, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(16, 54, split - 30, 68), 64, s.Ink, Condensed, FontStyle.Bold | FontStyle.Italic);
            CircuitMap(sc, new RectangleF(20, 124, split - 40, deck - 260));
            Meter lead = sc.M[0];
            FittedLabel(g, "CHANNEL 01   /   " + lead.Name.ToUpperInvariant(), new RectangleF(22, deck - 129, split - 40, 24), 16, s.Label, "Consolas", FontStyle.Bold);
            Readout(g, lead, new RectangleF(20, deck - 103, split * .55f - 22, 80), 94, s.Secondary, s.Ink, Condensed,
                StringAlignment.Near, FontStyle.Bold | FontStyle.Italic);
            var history = new RectangleF(split * .57f, deck - 88, split * .39f, 47);
            PointF head;
            Spark(g, lead, history, s.Secondary, 2, Fade(s.Secondary, 26), out head);
            Line(g, s.Rule, 1, history.X, history.Bottom, history.Right, history.Bottom);
            float x0 = sc.Tall ? 16 : split + 16, top = sc.Tall ? deck + 10 : 12, width = w - x0 - 16;
            Fill(g, new RectangleF(x0, top, width, 48), s.Ink);
            FittedLabel(g, "SECTOR TIMING", new RectangleF(x0 + 10, top, width * .62f, 48), 30, s.Background, Condensed, FontStyle.Bold | FontStyle.Italic);
            FittedLabel(g, sc.Live ? sc.Clock : "NO SIGNAL", new RectangleF(x0 + width * .62f, top, width * .38f - 12, 48),
                18, s.Background, "Consolas", FontStyle.Bold, StringAlignment.Far);
            string[] headers = { "S1", "S2", "S3", "NOW" };
            float nameW = width * .19f, col = (width - nameW) / 4.4f;
            for (int j = 0; j < 4; j++)
            {
                float x = x0 + nameW + j * col;
                float span = j == 3 ? col * 1.4f : col;
                FittedLabel(g, headers[j], new RectangleF(x, top + 50, span, 28), 19, j < 3 ? SectorColors[j] : s.Ink,
                    "Consolas", FontStyle.Bold, StringAlignment.Center);
                Fill(g, new RectangleF(x + 2, top + 79, span - 4, 3), j < 3 ? SectorColors[j] : s.Ink);
            }
            RectangleF[] rows = Cells(RectangleF.FromLTRB(x0, top + 88, w - 16, h - 54), sc.Count, 1, 3);
            for (int i = 0; i < rows.Length; i++)
            {
                Meter m = sc.M[i]; RectangleF r = rows[i]; float[] means = SectorMeans(m);
                Fill(g, r, i % 2 == 0 ? s.Panel : Hex(0x191C29));
                FittedLabel(g, m.Short, new RectangleF(x0 + 6, r.Y, nameW - 10, r.Height), 22, s.Ink, Condensed, FontStyle.Bold);
                for (int j = 0; j < 3; j++)
                {
                    float x = x0 + nameW + j * col + 3;
                    FittedLabel(g, ScaleLabel(m, means[j]), new RectangleF(x, r.Y, col - 6, r.Height - 6), 23,
                        s.Ink, Condensed, FontStyle.Bold, StringAlignment.Center);
                    if (means[j] >= 0) Fill(g, new RectangleF(x, r.Bottom - 7, (col - 6) * means[j], 4), SectorColors[j]);
                }
                var now = new RectangleF(x0 + nameW + 3 * col, r.Y, col * 1.4f, r.Height);
                Fill(g, now, m.High ? s.Primary : s.Secondary);
                Readout(g, m, RectangleF.Inflate(now, -5, -4), 40, s.Background, s.Background, Condensed, StringAlignment.Center);
            }
            string window = Array.Exists(sc.Codes, IsLive) ? "TRACE    /    3 SECTOR MEANS" : "60 S HISTORY    /    3 x 20 S SAMPLE MEANS";
            FittedLabel(g, window, new RectangleF(x0, h - 43, width, 33), 17, s.Label, "Consolas", FontStyle.Bold);
        }
    }
}
