using System;
using System.Drawing;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void IsoCell(Graphics g, float x, float y, float a, float rise, Color top, Color left, Color right)
        {
            float d = a * .42f;
            PointF l = new PointF(x - a, y), t = new PointF(x, y - d), r = new PointF(x + a, y), f = new PointF(x, y + d);
            Shape(g, left, l, f, new PointF(f.X, f.Y + rise), new PointF(l.X, l.Y + rise));
            Shape(g, right, f, r, new PointF(r.X, r.Y + rise), new PointF(f.X, f.Y + rise));
            Shape(g, top, l, t, r, f);
        }
        private static void CobaltCircuit(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H, head = sc.Tall ? 157 : 106;
            Fill(g, new RectangleF(0, 0, w, head), s.Ink);
            Shape(g, s.Secondary, new PointF(w * .72f, 0), new PointF(w, 0), new PointF(w, head), new PointF(w * .72f - 52, head));
            for (int j = 0; j < 4; j++)
                Line(g, s.Background, 3, w * .72f + 12 + 9 * j, 0, w * .72f - 40 + 9 * j, head);
            FittedLabel(g, "ENERGY WORKS   //   ARCADE SYSTEM", new RectangleF(19, 7, w * .65f, 25), 16, s.Panel, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(13, 31, w * .62f, head - 35), 68, s.Background, Condensed, FontStyle.Bold | FontStyle.Italic);
            FittedLabel(g, sc.Blocks, new RectangleF(w * .77f, head * .3f, w * .21f, head * .4f), 28, s.Background, Condensed, FontStyle.Bold, StringAlignment.Center);
            var floor = RectangleF.FromLTRB(13, head + 10, w - 13, h - 11);
            var stations = Cells(floor, sc.Count, sc.Tall ? 2 : Math.Min(6, sc.Count), 6);
            for (int i = 0; i < stations.Length; i++)
            {
                RectangleF r = stations[i]; Meter m = sc.M[i];
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height * .59f;
                float a = Math.Min(91, Math.Min(r.Width * .44f, r.Height * .24f));
                float step = (cy - r.Y - a * .60f - 12) / 8;
                Color charge = m.High ? s.Secondary : s.Primary;
                Halo(g, new RectangleF(cx - a, cy - a, a * 2, a * 1.56f), Fade(s.Primary, 100));
                IsoCell(g, cx, cy, a, 10, s.Rule, s.Panel, Hex(0x08102C));
                int full = m.Ready ? (int)Math.Round(m.Level * 7) : 0;
                for (int j = 0; j < 7; j++)
                {
                    float y = cy - 7 - (j + 1) * step, b = a * .73f;
                    if (j < full)
                        IsoCell(g, cx, y, b, step * .77f, Mix(charge, s.Ink, .38f), Mix(s.Panel, charge, .14f + j * .055f), Mix(charge, s.Panel, .30f));
                    else
                    {
                        Color wire = Fade(s.Label, 75);
                        Line(g, wire, 1, cx - b, y, cx, y + b * .42f);
                        Line(g, wire, 1, cx, y + b * .42f, cx + b, y);
                    }
                }
                float drone = cy - 7 - (1 + full) * step - a * .13f + 3 * Pulse(sc.Phase, 2, i * .15f);
                IsoCell(g, cx, drone, a * .32f, a * .22f, s.Ink, charge, s.Rule);
                IsoCell(g, cx - a * .11f, drone - a * .10f, a * .12f, a * .10f, s.Secondary, s.Rule, s.Panel);
                Shape(g, s.Background, new PointF(cx - a * .30f, drone + 2), new PointF(cx, drone + a * .14f + 2),
                    new PointF(cx, drone + a * .23f), new PointF(cx - a * .30f, drone + a * .09f));
                Line(g, s.Secondary, 2, cx - a * .20f, drone + a * .09f, cx - a * .07f, drone + a * .15f);
                float labelY = cy + a * .42f + 14;
                Fill(g, RectangleF.FromLTRB(r.X, labelY, r.Right, r.Bottom), s.Panel);
                if (m.Ready) Fill(g, new RectangleF(r.X, labelY, r.Width * m.Level, 4), charge);
                FittedLabel(g, m.Tag + "   " + m.Short, new RectangleF(r.X, labelY, r.Width, (r.Bottom - labelY) * .39f),
                    21, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Center);
                Readout(g, m, RectangleF.FromLTRB(r.X + 5, labelY + (r.Bottom - labelY) * .37f, r.Right - 5, r.Bottom - 5),
                    66, m.Ready ? s.Ink : s.Label, charge, Numeral, StringAlignment.Center);
            }
        }
    }
}
