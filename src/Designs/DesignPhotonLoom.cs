using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly Color[] LoomDyes = { Hex(0xFF72AB), Hex(0x57EFFF), Hex(0xFBE477),
            Hex(0xB29BFF), Hex(0xFFAA63), Hex(0x93FFD0), Hex(0xFE8991), Hex(0x80B5FF),
            Hex(0xABEE6D), Hex(0xF2A0FF), Hex(0x8BF1E6), Hex(0xFFD3AF) };

        // In portrait the spindles sit above and below the weave, not on its left and right.
        private static PointF LoomPoint(Scene sc, RectangleF r, float along, float across)
        {
            return sc.Tall ? new PointF(r.X + across * r.Width, r.Y + along * r.Height) :
                new PointF(r.X + along * r.Width, r.Y + across * r.Height);
        }
        private static void LoomOptics(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            Halo(g, r, Fade(Hex(0x8036B5), 77));
            using (var rim = new Pen(sc.S.Rule, 1))
                for (int j = -2; j <= 2; j++)
                {
                    float u = j * .053f, span = .32f + Math.Abs(j) * .045f;
                    RectangleF lens = sc.Tall
                        ? new RectangleF(cx - r.Width * span, cy + r.Height * u - 13, 2 * span * r.Width, 26)
                        : new RectangleF(cx + r.Width * u - 19, cy - r.Height * span, 38, 2 * span * r.Height);
                    rim.Color = Fade(sc.S.Label, j == 0 ? 83 : 41);
                    g.DrawEllipse(rim, lens);
                    if (j == 0)
                    {
                        double a = Loop(sc.Phase, 1, 0) * Math.PI * 2;
                        Dot(g, sc.S.Label, lens.X + (float)(.5 + .5 * Math.Cos(a)) * lens.Width,
                            lens.Y + (float)(.5 + .5 * Math.Sin(a)) * lens.Height, 2.1f);
                    }
                }
        }
        private static void LoomYarn(Scene sc, RectangleF r, Meter m, int index)
        {
            Graphics g = sc.G; int count = sc.Count;
            float lane = (index + .5f) / count, level = m.Level;
            Color dye = LoomDyes[(int)m.C];
            PointF start = LoomPoint(sc, r, 0, lane), end = LoomPoint(sc, r, 1, lane);
            if (!m.Ready)
            {
                using (var guide = new Pen(Fade(dye, 78), 1) { DashStyle = DashStyle.Dot }) g.DrawLine(guide, start, end);
                using (var socket = new Pen(Fade(dye, 140), 1.5f))
                {
                    g.DrawEllipse(socket, start.X - 3, start.Y - 3, 6, 6);
                    g.DrawEllipse(socket, end.X - 3, end.Y - 3, 6, 6);
                }
                return;
            }
            const int steps = 56;
            int fibers = count == 1 ? 18 : count <= 4 ? 12 : count <= 6 ? 9 : 6;
            float phase01 = Loop(sc.Phase, 1, 0);
            double phase = phase01 * Math.PI * 2, id = (int)m.C * 1.27;
            float spread = (count == 1 ? .084f : .042f) + .097f * level;
            var mid = new float[steps + 1]; var width = new float[steps + 1]; var twist = new double[steps + 1];
            var spine = new PointF[steps + 1]; var line = new PointF[steps + 1];
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps;
                float bow = (float)Math.Sin(Math.PI * t), throat = bow * bow;
                float sweep = (float)Math.Sin(2 * Math.PI * t * 1.22 - phase + id);
                mid[k] = lane + (.5f - lane) * .84f * throat + bow * sweep * ((count == 1 ? .115f : .073f) + level * .13f);
                mid[k] += throat * .035f * (float)Math.Sin(4 * Math.PI * t + phase + id);
                width[k] = spread * bow * (.44f + .56f * (float)Math.Abs(Math.Cos(2.5 * Math.PI * t + .5 * id)));
                twist[k] = t * (9.9 + .24 * ((int)m.C % 4)) + phase + id;
                spine[k] = LoomPoint(sc, r, t, mid[k]);
            }
            using (var glow = new Pen(Fade(dye, 16 + (int)(22 * level)), 5 + 8 * level) { LineJoin = LineJoin.Round })
                g.DrawLines(glow, spine);
            using (var filament = new Pen(dye, 1) { LineJoin = LineJoin.Round })
            {
                int sparks = 1 + (int)(level * 4);
                for (int f = 0; f < fibers; f++)
                {
                    double offset = f * Math.PI * 2 / fibers;
                    Color thread = Mix(dye, (f & 1) == 0 ? Color.White : sc.S.Secondary, .10f + .31f * f / fibers);
                    for (int k = 0; k <= steps; k++)
                    {
                        float cross = mid[k] + width[k] * (float)Math.Sin(twist[k] + offset);
                        line[k] = LoomPoint(sc, r, k / (float)steps, cross);
                    }
                    if (f % 4 == 0)
                    {
                        filament.Color = Fade(dye, 26 + (int)(level * 22)); filament.Width = 3.2f;
                        g.DrawLines(filament, line);
                    }
                    filament.Width = (f % 4 == 0 ? 1.3f : .8f);
                    filament.Color = Fade(thread, 86 + (int)(level * 64) + (f % 4 == 0 ? 55 : 0));
                    g.DrawLines(filament, line);
                    if (f % 3 != 0) continue;
                    for (int p = 0; p < sparks; p++)
                    {
                        float at = Loop(phase01, 1 + f % 2, (p + .39f * f + .23f * index) / sparks) * steps;
                        int k = Math.Min(steps - 1, (int)at); float frac = at - k;
                        float x = line[k].X + (line[k + 1].X - line[k].X) * frac;
                        float y = line[k].Y + (line[k + 1].Y - line[k].Y) * frac;
                        Dot(g, Fade(dye, 64), x, y, 2.8f + level);
                        Dot(g, Mix(thread, Color.White, .72f), x, y, 1 + .7f * level);
                    }
                }
            }
            Dot(g, Fade(dye, 52), start.X, start.Y, 7);
            Dot(g, dye, start.X, start.Y, 2.7f);
            Dot(g, Fade(dye, 62), end.X, end.Y, 8);
            Dot(g, Mix(dye, Color.White, .50f), end.X, end.Y, 3.3f);
        }
        private static void LoomMark(Graphics g, Skin s, float x, float y)
        {
            Color[] colors = { s.Primary, s.Ink, s.Secondary };
            for (int i = 0; i < 3; i++)
            {
                using (var p = new Pen(colors[i], 2.5f))
                    g.DrawBezier(p, x, y + i * 7, x + 15, y + i * 7, x + 7, y + (2 - i) * 7, x + 24, y + (2 - i) * 7);
            }
        }
        private static void PhotonLoom(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S;
            float w = sc.W, h = sc.H;
            var canvas = new RectangleF(0, 0, w, h);
            using (var velvet = new LinearGradientBrush(canvas, s.Background, s.Panel, 72)) g.FillRectangle(velvet, canvas);
            LoomMark(g, s, 23, 18);
            FittedLabel(g, "F I B E R   S I G N A L", new RectangleF(54, 11, w * .66f, 30), 16, s.Ink, "Segoe UI", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(19, 38, w - (sc.Tall ? 38 : 300), sc.Tall ? 80 : 66), 59,
                s.Ink, Semibold, FontStyle.Regular);
            if (!sc.Tall)
                FittedLabel(g, "OPTICAL SYNTHESIS   /   03", new RectangleF(w - 280, 37, 254, 53), 16,
                    s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            float rail = sc.Tall ? 128 : 107;
            Line(g, s.Rule, 1, 23, rail, w - 23, rail);
            RectangleF field = sc.Tall ? RectangleF.FromLTRB(27, rail + 60, w - 27, h * (sc.Count > 6 ? .54f : .61f)) :
                RectangleF.FromLTRB(194, rail + 23, w - 255, h - 50);
            float bottom = sc.Tall ? field.Bottom + 45 : h - 38;
            if (sc.Tall)
                FittedLabel(g, "IN   /   EMITTER BANK", new RectangleF(20, rail + 5, w - 40, 27), 14, s.Label, "Consolas", FontStyle.Regular);
            LoomOptics(sc, field);
            for (int i = 0; i < sc.Count; i++) LoomYarn(sc, field, sc.M[i], i);
            if (sc.Tall)
            {
                for (int i = 0; i < sc.Count; i++)
                {
                    PointF socket = LoomPoint(sc, field, 1, (i + .5f) / sc.Count);
                    FittedLabel(g, sc.M[i].Tag, new RectangleF(socket.X - 16, field.Bottom + 7, 32, 22), 14,
                        LoomDyes[(int)sc.M[i].C], "Consolas", FontStyle.Bold, StringAlignment.Center);
                }
                Line(g, s.Rule, 1, 23, bottom, w - 23, bottom);
                FittedLabel(g, "OUT  /  RECEIVER BANK", new RectangleF(20, bottom + 5, w - 40, 27), 14,
                    s.Label, "Consolas", FontStyle.Regular);
            }
            int cols = sc.Tall && sc.Count > 6 ? 2 : 1;
            var rows = sc.Tall ? Cells(RectangleF.FromLTRB(22, bottom + 40, w - 22, h - 53), sc.Count, cols, 6) : null;
            for (int i = 0; i < sc.Count; i++)
            {
                Meter m = sc.M[i]; Color color = LoomDyes[(int)m.C];
                RectangleF nameBox, valueBox;
                if (sc.Tall)
                {
                    RectangleF r = rows[i];
                    Line(g, Fade(s.Label, 48), 1, r.Left, r.Top, r.Right, r.Top);
                    float nameW = cols == 2 ? r.Width : r.Width * .48f;
                    float nameH = cols == 2 ? r.Height * .43f : r.Height;
                    nameBox = new RectangleF(r.X + 4, r.Y, nameW - 4, nameH);
                    valueBox = cols == 2 ? RectangleF.FromLTRB(r.X + 4, r.Y + nameH, r.Right, r.Bottom) :
                        RectangleF.FromLTRB(r.X + nameW, r.Y, r.Right, r.Bottom);
                }
                else
                {
                    float step = field.Height / sc.Count, y = field.Y + i * step;
                    nameBox = new RectangleF(22, y, field.X - 34, step);
                    valueBox = new RectangleF(field.Right + 14, y, w - field.Right - 35, step);
                }
                if (valueBox.Height > 38)
                {
                    float y = valueBox.Bottom - 3, level = valueBox.X + valueBox.Width * m.Level;
                    Line(g, s.Rule, 2, valueBox.Left, y, valueBox.Right, y);
                    if (m.Ready)
                    {
                        Line(g, color, 3, valueBox.Left, y, level, y);
                        Dot(g, color, level, y, 4);
                        Dot(g, s.Ink, level, y, 2);
                    }
                    valueBox.Height -= 10;
                }
                FittedLabel(g, m.Tag + "  " + m.Short, nameBox, 24, color, "Consolas", FontStyle.Bold);
                Readout(g, m, valueBox, 58, m.Ready ? s.Ink : s.Label, color, Numeral, StringAlignment.Far);
            }
            Line(g, s.Rule, 1, 23, h - 36, w - 23, h - 36);
            FittedLabel(g, "FILAMENT APERTURE  /  CURRENT LEVEL", new RectangleF(21, h - 34, w - 42, 30), 14,
                s.Label, "Consolas", FontStyle.Regular);
        }
    }
}
