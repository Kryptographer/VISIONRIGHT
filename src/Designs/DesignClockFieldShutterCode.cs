using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly PointF[][] ShutterOutline = {
            GaugePoints(7,0, 23,0, 28,5, 28,40, 20,48, 5,48, 0,43, 0,8),
            GaugePoints(2,9, 14,0, 23,0, 23,39, 28,39, 28,48, 2,48, 2,39, 12,39, 12,13, 2,20),
            GaugePoints(1,8, 8,0, 22,0, 28,6, 28,21, 10,37, 10,39, 28,39, 28,48, 0,48, 0,33, 18,17, 18,9, 11,9, 10,16, 1,16),
            GaugePoints(0,0, 22,0, 28,6, 28,19, 22,23, 28,28, 28,41, 21,48, 0,48, 0,39, 16,39, 18,37, 18,30, 16,28, 5,28, 5,19, 16,19, 18,17, 18,11, 16,9, 0,9),
            GaugePoints(14,0, 25,0, 25,29, 28,29, 28,37, 25,37, 25,48, 15,48, 15,37, 0,37, 0,26),
            GaugePoints(1,0, 28,0, 28,9, 11,9, 11,18, 22,18, 28,24, 28,41, 21,48, 0,48, 0,39, 16,39, 18,37, 18,30, 16,28, 1,28),
            GaugePoints(8,0, 26,0, 26,9, 12,9, 10,12, 10,19, 23,19, 28,24, 28,40, 21,48, 6,48, 0,42, 0,10),
            GaugePoints(0,0, 28,0, 28,10, 15,36, 15,48, 4,48, 4,34, 17,9, 0,9),
            GaugePoints(6,0, 22,0, 28,6, 28,18, 23,23, 28,28, 28,41, 21,48, 6,48, 0,42, 0,29, 5,24, 0,19, 0,7),
            GaugePoints(7,0, 22,0, 28,6, 28,38, 21,48, 2,48, 2,39, 16,39, 18,36, 18,29, 6,29, 0,23, 0,8)
        };
        private static readonly PointF[] ShutterEye0 = GaugePoints(11,9, 18,9, 18,36, 16,39, 10,39, 10,12);
        private static readonly PointF[] ShutterEye4 = GaugePoints(7,29, 16,11, 16,29);
        private static readonly PointF[] ShutterEyeTop = GaugePoints(11,9, 17,9, 18,10, 18,18, 16,20, 10,20, 10,11);
        private static readonly PointF[] ShutterEyeBase = GaugePoints(11,28, 17,28, 18,29, 18,37, 16,39, 10,39, 10,30);

        private static void ClockShutterCode(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, margin = 15;
            var face = new RectangleF(margin, 13, w - 2 * margin, sc.Tall ? h * .555f : h * .602f);
            using (var sheet = Chamfer(face, sc.Tall ? 24 : 30))
            using (var paint = new SolidBrush(s.Primary))
                g.FillPath(paint, sheet);
            float x = face.X + 20, y = face.Y + 13, right = face.Right - 18;
            Fill(g, new RectangleF(x, y, 35, 18), s.Background);
            Center(g, "S/3", new RectangleF(x, y, 35, 18), 12, s.Primary, FieldMono, FontStyle.Bold);
            Tracked(g, "APERTURE BANK", x + 44, y + 1, 13, s.Background, FieldNarrow, FontStyle.Bold, 1.4f, StringAlignment.Near);
            Write(g, "LOCAL / 24H", right, y + 1, 13, s.Background, FieldMono, FontStyle.Bold, StringAlignment.Far);
            string text = sc.Time.ToString("HHmmss", Inv);
            float yy = face.Y + 43, usable = face.Bottom - yy - 37;
            if (sc.Tall)
            {
                float step = usable / 3;
                for (int i = 0; i < 3; i++)
                {
                    float cy = yy + i * step;
                    if (i > 0) Line(g, Fade(s.Background, 100), 1, x, cy, right, cy);
                    var box = new RectangleF(x + 9, cy + 10, face.Width * .61f, step - 20);
                    ShutterGroup(sc, text, 2 * i, 2, box);
                    float stationX = x + face.Width * .67f;
                    Write(g, "0" + (i + 1).ToString(Inv), stationX, cy + step * .30f, 19, s.Background, FieldMono, FontStyle.Bold, StringAlignment.Near);
                    Line(g, s.Background, 2, stationX, cy + step * .50f, right - 4, cy + step * .50f);
                    Write(g, i == 0 ? "HOUR" : i == 1 ? "MIN" : "SEC", stationX, cy + step * .55f, 14,
                        s.Background, FieldNarrow, FontStyle.Bold, StringAlignment.Near);
                }
            }
            else
            {
                ShutterGroup(sc, text, 0, 6, new RectangleF(x + 37, yy + 5, right - x - 74, usable - 9));
                for (int side = 0; side < 2; side++)
                {
                    float gx = side == 0 ? x + 1 : right - 15;
                    for (int j = 0; j < 5; j++)
                    {
                        float gy = yy + usable * .27f + j * 11;
                        Shape(g, s.Background, new PointF(gx, gy + 5), new PointF(gx + 12, gy), new PointF(gx + 12, gy + 4), new PointF(gx, gy + 9));
                    }
                }
            }
            float track = face.Bottom - 19, trackW = Math.Min(240, face.Width * .39f);
            Fill(g, new RectangleF(x, track - 3, trackW, 6), Mix(s.Primary, s.Background, .69f));
            float jaw = x + (trackW - 25) * sc.Time.Second / 59;
            for (int i = 0; i < 12; i++)
                Line(g, s.Background, 2, x + trackW * i / 12, track - 9, x + trackW * i / 12, track - 5);
            Fill(g, new RectangleF(jaw, track - 5, 25, 10), s.Ink);
            Line(g, s.Background, 1.3f, jaw + 12, track - 4, jaw + 12, track + 3);
            Write(g, "SECONDS / 60", right - 10, track - 10, 16, s.Background, FieldMono, FontStyle.Bold, StringAlignment.Far);

            float ty = face.Bottom + (sc.Tall ? 20 : 13), tw = sc.Tall ? w - 42 : w * .27f;
            Tracked(g, "STATION", 21, ty, 12, s.Secondary, FieldMono, FontStyle.Bold, 2.4f, StringAlignment.Near);
            FittedLabel(g, sc.Title, new RectangleF(18, ty + 18, tw, sc.Tall ? 65 : 56), 46, s.Ink, FieldGrot, FontStyle.Regular);
            FittedLabel(g, sc.Time.ToString("ddd  /  yyyy-MM-dd", Inv).ToUpperInvariant(),
                new RectangleF(21, ty + (sc.Tall ? 86 : 77), tw, 28), 18, s.Label, FieldMono, FontStyle.Regular);
            float mx = sc.Tall ? 21 : tw + 43, my = sc.Tall ? ty + 137 : ty, mw = w - mx - 20;
            FittedLabel(g, "MONITOR INPUTS", new RectangleF(mx, my, mw - 90, 21), 14, s.Secondary, FieldMono, FontStyle.Bold);
            FittedLabel(g, sc.Blocks, new RectangleF(mx + mw - 90, my, 90, 21), 13,
                s.Label, FieldMono, FontStyle.Regular, StringAlignment.Far);
            FieldReadings(sc, new RectangleF(mx, my + 26, mw, h - my - 41), sc.Tall ? 2 : sc.Count > 6 ? 6 : 3);
        }

        private static void ShutterGroup(Scene sc, string text, int start, int count, RectangleF r)
        {
            float units = count == 2 ? 61 : 213;
            float v = Math.Min(r.Width / units, r.Height / 48);
            if (v <= 0) return;
            float x = r.X + (r.Width - units * v) / 2, y = r.Y + (r.Height - 48 * v) / 2;
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    if ((i & 1) == 0)
                    {
                        foreach (int top in new[] { 15, 30 })
                            Fill(sc.G, new RectangleF(x + 5.2f * v, y + top * v, 4.3f * v, 4.3f * v), sc.S.Background);
                        x += 15 * v;
                    }
                    else x += 5 * v;
                }
                int n = text[start + i] - '0';
                var state = sc.G.Save();
                try
                {
                    sc.G.TranslateTransform(x, y);
                    sc.G.ScaleTransform(v, v);
                    using (var hole = new GraphicsPath(FillMode.Alternate))
                    using (var edge = new Pen(Hex(0x171A17), 1.15f))
                    {
                        hole.AddPolygon(ShutterOutline[n]);
                        if (n == 0) hole.AddPolygon(ShutterEye0);
                        if (n == 4) hole.AddPolygon(ShutterEye4);
                        if (n == 6 || n == 8) hole.AddPolygon(ShutterEyeBase);
                        if (n == 9 || n == 8) hole.AddPolygon(ShutterEyeTop);
                        var mask = sc.G.Save();
                        try
                        {
                            sc.G.SetClip(hole, CombineMode.Intersect);
                            Fill(sc.G, new RectangleF(-1, -1, 30, 50), sc.S.Background);
                            float offset = ClockShuttle(sc.Phase) * 4;
                            for (int j = -1; j <= 5; j++)
                            {
                                float by = j * 12 + offset;
                                Shape(sc.G, Hex(0x2B2F29), new PointF(-2, by), new PointF(30, by - 7),
                                    new PointF(30, by - 2), new PointF(-2, by + 5));
                                Line(sc.G, Hex(0x41443D), .55f, -2, by, 30, by - 7);
                            }
                            sc.G.DrawPath(edge, hole);
                        }
                        finally { sc.G.Restore(mask); }
                        if (n == 0 || n == 4 || n == 8 || n == 9)
                            Line(sc.G, sc.S.Primary, 1.45f, n == 4 ? 15 : -1, 15, n == 4 ? 28 : 12, 12.5f);
                        if (n == 6 || n == 8)
                            Line(sc.G, sc.S.Primary, 1.45f, 17, 35, 29, 32.5f);
                    }
                }
                finally { sc.G.Restore(state); }
                x += 28 * v;
            }
        }
    }
}
