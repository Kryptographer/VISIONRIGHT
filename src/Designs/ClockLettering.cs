using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Original numeric alphabets in drawing units; system fonts are used only for prose.
        private static readonly PointF[][] GaugeDigits = {
            GaugePoints(2,0, 7,0, 9,2, 9,14, 7,16, 2,16, 0,14, 0,2, 2,0),
            GaugePoints(1,4, 5,0, 5,16, 2,16, 8,16),
            GaugePoints(0,3, 2,0, 7,0, 9,2, 9,6, 0,14, 0,16, 9,16),
            GaugePoints(0,0, 9,0, 9,2, 4,7, 7,7, 9,9, 9,14, 7,16, 0,16),
            GaugePoints(7,16, 7,0, 5,0, 0,9, 0,11, 9,11),
            GaugePoints(9,0, 0,0, 0,7, 6,7, 9,9, 9,14, 7,16, 1,16, 0,15),
            GaugePoints(8,0, 4,0, 0,6, 0,14, 2,16, 7,16, 9,14, 9,9, 7,7, 0,7),
            GaugePoints(0,0, 9,0, 9,2, 3,12, 3,16),
            GaugePoints(2,0, 7,0, 9,2, 9,5, 7,8, 2,8, 0,10, 0,14, 2,16, 7,16, 9,14, 9,10, 7,8, 2,8, 0,5, 0,2, 2,0),
            GaugePoints(1,16, 5,16, 9,10, 9,2, 7,0, 2,0, 0,2, 0,7, 2,9, 9,9)
        };
        private static PointF[] GaugePoints(params int[] xy)
        {
            var pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            return pts;
        }
        private static void GaugeStamp(Graphics g, string number, RectangleF box, Color ink)
        {
            float units = number.Length * 14 - 5, scale = Math.Min((box.Width - 5) / (units + 2), (box.Height - 4) / 19);
            if (scale <= 0) return;
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(box.X + (box.Width - units * scale) / 2, box.Y + (box.Height - 16 * scale) / 2);
                g.ScaleTransform(scale, scale);
                using (var nib = new Pen(ink, 1.65f) { LineJoin = LineJoin.Bevel, StartCap = LineCap.Square, EndCap = LineCap.Square })
                    foreach (char c in number)
                    {
                        g.DrawLines(nib, GaugeDigits[c - '0']);
                        if (c == '0') g.DrawLine(nib, 3, 10, 6, 6);
                        g.TranslateTransform(14, 0);
                    }
            }
            finally { g.Restore(state); }
        }

        // Each luminous tube is a continuous bent contour, not a seven-segment font.
        private static GraphicsPath BentTube(char c)
        {
            GraphicsPath p = new GraphicsPath();
            switch (c)
            {
                case '0': p.AddEllipse(1, 1, 19, 42); break;
                case '1': p.AddLines(GaugePoints(2,10, 12,1, 12,43, 4,43, 20,43)); break;
                case '2': p.AddBezier(1,11, 1,-3, 21,-3, 20,11); p.AddBezier(20,11, 20,21, 3,24, 1,43); p.AddLine(1,43, 21,43); break;
                case '3': p.AddBezier(1,4, 24,-9, 27,19, 9,21); p.AddBezier(9,21, 28,19, 24,53, 1,40); break;
                case '4': p.AddLines(GaugePoints(16,43, 16,1, 13,1, 1,29, 22,29)); break;
                case '5': p.AddLines(GaugePoints(21,1, 3,1, 2,20)); p.AddBezier(2,20, 29,8, 26,55, 1,40); break;
                case '6': p.AddBezier(18,1, 6,2, 0,17, 1,31); p.AddBezier(1,31, 0,49, 21,48, 21,31);
                    p.AddBezier(21,31, 20,17, 6,16, 1,30); break;
                case '7': p.AddLine(0,1, 21,1); p.AddBezier(21,1, 17,12, 6,26, 6,43); break;
                case '8': p.AddBezier(10,21, -4,15, 0,0, 11,1); p.AddBezier(11,1, 24,1, 22,16, 10,21);
                    p.AddBezier(10,21, -4,26, -2,44, 11,43); p.AddBezier(11,43, 24,43, 24,28, 10,21); break;
                case '9': p.AddBezier(3,43, 16,42, 21,26, 20,14); p.AddBezier(20,14, 20,-3, 0,-4, 1,14);
                    p.AddBezier(1,14, 2,27, 16,28, 20,15); break;
            }
            return p;
        }
        private static void TubeTime(Graphics g, string text, RectangleF box, Skin skin)
        {
            float units = 0;
            foreach (char c in text) units += c == ':' ? 14 : 31;
            float scale = Math.Min((box.Width - 8) / units, (box.Height - 10) / 51);
            if (scale <= 0) return;
            var state = g.Save();
            try
            {
                g.TranslateTransform(box.X + 5, box.Y + (box.Height - 44 * scale) / 2);
                g.ScaleTransform(scale, scale);
                using (var glow = new Pen(Fade(skin.Primary, 85), 5.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var tube = new Pen(skin.Secondary, 2.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var core = new Pen(skin.Ink, .7f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    foreach (char c in text)
                    {
                        if (c == ':')
                        {
                            Dot(g, skin.Primary, 3, 14, 2.1f); Dot(g, skin.Primary, 3, 31, 2.1f);
                            g.TranslateTransform(14, 0); continue;
                        }
                        using (var path = BentTube(c))
                        {
                            g.DrawPath(glow, path); g.DrawPath(tube, path); g.DrawPath(core, path);
                        }
                        g.TranslateTransform(31, 0);
                    }
            }
            finally { g.Restore(state); }
        }

        // Rows of a five-column wood type face. Each black run is cut on a slight diagonal.
        private static readonly int[][] PressDigits = {
            new[]{14,27,27,27,27,27,14}, new[]{6,14,6,6,6,6,31}, new[]{30,3,3,14,24,24,31},
            new[]{30,3,3,14,3,3,30}, new[]{3,7,15,27,31,3,3}, new[]{31,24,24,30,3,3,30},
            new[]{14,24,24,30,27,27,14}, new[]{31,3,6,6,12,12,12}, new[]{14,27,27,14,27,27,14},
            new[]{14,27,27,15,3,3,14} };
        private static void PressTime(Graphics g, string time, RectangleF box, Skin skin)
        {
            float u = Math.Min((box.Width - 5) / 28f, (box.Height - 12) / 7.3f);
            if (u <= 0) return;
            float x = box.X + 2, y = box.Y + (box.Height - 7 * u) / 2;
            using (var print = new GraphicsPath(FillMode.Winding))
            {
                foreach (char c in time)
                {
                    if (c == ':')
                    {
                        foreach (int k in new[]{2,5}) print.AddEllipse(x, y + k * u, u * .95f, u * .95f);
                        x += 2.7f * u; continue;
                    }
                    int[] lines = PressDigits[c - '0'];
                    for (int row = 0; row < 7; row++)
                        for (int col = 0; col < 5;)
                        {
                            if ((lines[row] & (16 >> col)) == 0) { col++; continue; }
                            int left = col++;
                            while (col < 5 && (lines[row] & (16 >> col)) != 0) col++;
                            float xx = x + left * u, yy = y + row * u, ww = (col - left) * u, cut = u * .14f;
                            print.AddPolygon(new[]{new PointF(xx + cut, yy), new PointF(xx + ww, yy), new PointF(xx + ww - cut, yy + u + .3f),
                                new PointF(xx, yy + u + .3f)});
                        }
                    x += 6.15f * u;
                }
                var state = g.Save();
                g.TranslateTransform(u * .18f, u * .14f);
                using (var b = new SolidBrush(skin.Primary)) g.FillPath(b, print);
                g.Restore(state);
                using (var b = new SolidBrush(skin.Ink)) g.FillPath(b, print);
            }
        }
    }
}
