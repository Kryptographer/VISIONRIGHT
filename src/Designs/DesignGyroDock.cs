using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // A small orthographic model space for the three museum scenes. Y points up;
        // changing the pose places a model without moving the light or the camera.
        private struct ExhibitPoint
        {
            internal PointF P;
            internal float D;
            internal ExhibitPoint(float x, float y, float depth) { P = new PointF(x, y); D = depth; }
        }
        private sealed class ExhibitView
        {
            private struct Face
            {
                internal float Depth, Width;
                internal int Order;
                internal PointF[] P;
                internal Color Color;
            }
            private readonly List<Face> faces = new List<Face>(360);
            private readonly float cx, cy, tilt, up, ca, sa;
            internal readonly float Scale;
            private float ox, oy, od, cos, sin;
            internal ExhibitView(float x, float y, float scale, double yaw, float elevation)
            {
                cx = x; cy = y; Scale = scale; tilt = elevation;
                up = (float)Math.Sqrt(1 - elevation * elevation);
                ca = (float)Math.Cos(yaw); sa = (float)Math.Sin(yaw);
                Pose(0, 0, 0, 0);
            }
            internal void Pose(float x, float y, float z, double angle)
            {
                float ac = (float)Math.Cos(angle), sn = (float)Math.Sin(angle);
                cos = ca * ac - sa * sn; sin = sa * ac + ca * sn;
                float front = x * sa + z * ca;
                ox = cx + Scale * (x * ca - z * sa);
                oy = cy + Scale * (front * tilt - y * up); od = front * up + y * tilt;
            }
            internal ExhibitPoint P(float x, float y, float z)
            {
                float front = x * sin + z * cos;
                return new ExhibitPoint(ox + Scale * (x * cos - z * sin),
                    oy + Scale * (front * tilt - y * up), od + front * up + y * tilt);
            }
            internal void Tri(Color c, ExhibitPoint a, ExhibitPoint b, ExhibitPoint d)
            {
                faces.Add(new Face { Color = c, P = new[] { a.P, b.P, d.P },
                    Depth = (a.D + b.D + d.D) / 3, Order = faces.Count });
            }
            internal void Quad(Color c, ExhibitPoint a, ExhibitPoint b, ExhibitPoint d, ExhibitPoint e)
            {
                faces.Add(new Face { Color = c, P = new[] { a.P, b.P, d.P, e.P },
                    Depth = (a.D + b.D + d.D + e.D) * .25f, Order = faces.Count });
            }
            internal void Edge(Color c, float width, ExhibitPoint a, ExhibitPoint b)
            {
                faces.Add(new Face { Color = c, Width = Math.Max(.65f, width * Scale), P = new[] { a.P, b.P },
                    Depth = (a.D + b.D) / 2 + .004f, Order = faces.Count });
            }
            internal void Box(float x, float y, float z, float w, float h, float d, Color top, Color end, Color side)
            {
                float l = x - w / 2, r = x + w / 2, b = z - d / 2, f = z + d / 2, t = y + h;
                ExhibitPoint lb = P(l, t, b), rb = P(r, t, b), rf = P(r, t, f), lf = P(l, t, f);
                Quad(top, lb, rb, rf, lf);
                if (sin >= 0) Quad(end, rb, rf, P(r, y, f), P(r, y, b));
                else Quad(end, lf, lb, P(l, y, b), P(l, y, f));
                if (cos >= 0) Quad(side, rf, lf, P(l, y, f), P(r, y, f));
                else Quad(side, lb, rb, P(r, y, b), P(l, y, b));
            }
            internal void Paint(Graphics g)
            {
                faces.Sort(delegate(Face a, Face b) {
                    int z = a.Depth.CompareTo(b.Depth); return z != 0 ? z : a.Order.CompareTo(b.Order); });
                using (var br = new SolidBrush(Color.Black))
                using (var pen = new Pen(Color.Black) { LineJoin = LineJoin.Round })
                    foreach (Face f in faces)
                    {
                        if (f.Width > 0) { pen.Color = f.Color; pen.Width = f.Width; g.DrawLine(pen, f.P[0], f.P[1]); }
                        else { br.Color = f.Color; g.FillPolygon(br, f.P); }
                    }
                faces.Clear();
            }
        }

        private static float ExhibitLoad(Scene sc)
        {
            float sum = 0; int n = 0;
            foreach (Meter m in sc.M) if (m.Ready) { sum += m.Level; n++; }
            return n > 0 ? sum / n : 0;
        }
        private static ExhibitPoint GyroR(ExhibitView v, float r, float y, double angle)
        {
            return v.P(r * (float)Math.Cos(angle), y, r * (float)Math.Sin(angle));
        }
        private static void GyroRing(ExhibitView v, float outer, float inner, float lo, float hi, int cuts,
            Color top, Color lip, bool marks)
        {
            for (int i = 0; i < cuts; i++)
            {
                double a = Math.PI * 2 * i / cuts, b = Math.PI * 2 * (i + 1) / cuts;
                ExhibitPoint at = GyroR(v, outer, hi, a), bt = GyroR(v, outer, hi, b);
                ExhibitPoint ai = GyroR(v, inner, hi, a), bi = GyroR(v, inner, hi, b);
                float light = .5f + .5f * (float)Math.Cos(a - .5);
                Color face = marks && i % 6 < 2 ? Hex(0xF2FBFF) : Mix(top, Color.White, .10f * light);
                if (at.P.X > bt.P.X)
                    v.Quad(Mix(lip, Color.White, light * .14f), at, bt, GyroR(v, outer, lo, b), GyroR(v, outer, lo, a));
                else v.Quad(Mix(lip, Color.Black, .35f), bi, ai, GyroR(v, inner, lo, a), GyroR(v, inner, lo, b));
                v.Quad(face, at, bt, bi, ai);
            }
        }
        private static void GyroSpacecraft(Scene sc, RectangleF r)
        {
            Graphics g = sc.G; Skin s = sc.S; float phase = Loop(sc.Phase, 1, 0);
            var save = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                using (var space = new LinearGradientBrush(r, Hex(0x10182F), Hex(0x121E3A), 78)) g.FillRectangle(space, r);
                for (int i = 0; i < 90; i++)
                {
                    float x = r.X + r.Width * Hash(i, 9, 41), y = r.Y + r.Height * Hash(i, 13, 41);
                    float size = .55f + Hash(i, 19, 41);
                    Dot(g, Fade(s.Ink, 42 + (int)(81 * Pulse(phase, 1, i * .127f))), x, y, size);
                }
                // A sliver of atmosphere, behind the transparent attitude reticle.
                var limb = new RectangleF(r.X - r.Width * .75f, r.Y + r.Height * .78f, r.Width * 2.05f, r.Height * 1.36f);
                using (var haze = new Pen(Hex(0x3673A2, 40), 13))
                using (var rim = new Pen(Hex(0x8CC8DD, 130), 2))
                using (var land = new LinearGradientBrush(limb, Hex(0x25496B), Hex(0x14243B), 70))
                { g.DrawEllipse(haze, limb); g.FillEllipse(land, limb); g.DrawEllipse(rim, limb); }
                var globeClip = g.Save();
                try
                {
                    using (var globe = new GraphicsPath())
                    {
                        globe.AddEllipse(limb); g.SetClip(globe, CombineMode.Intersect);
                    }
                    for (int band = 0; band < 7; band++)
                    {
                        var streak = new PointF[24];
                        for (int j = 0; j < streak.Length / 2; j++)
                        {
                            float u = j / 11f;
                            float x = r.X + r.Width * (-.09f + u * 1.20f);
                            float y = limb.Y + r.Height * (.016f + .031f * band + .085f * u * u +
                                .019f * (float)Math.Sin(u * 12 + band * .85) + .005f * Pulse(phase, 1, u + band * .09f));
                            streak[j] = new PointF(x, y);
                            streak[streak.Length - 1 - j] = new PointF(x, y + r.Height * (.005f + .018f * Hash(j, band, 82)));
                        }
                        Shape(g, Hex(band % 2 == 0 ? 0x70A0B9 : 0xB5CFD4, band % 2 == 0 ? 33 : 28), streak);
                    }
                }
                finally { g.Restore(globeClip); }
                float scale = Math.Min(r.Width / 8.65f, r.Height / 4.80f);
                float cx = r.X + r.Width * .50f, cy = r.Y + r.Height * .53f, load = ExhibitLoad(sc);
                Halo(g, new RectangleF(cx - 2.3f * scale, cy - 1.65f * scale, 4.6f * scale, 3.3f * scale), Fade(s.Secondary, 34));
                using (var gauge = new Pen(Hex(0x8CB6D6, 158), 1.5f))
                {
                    float arc = 1.92f * scale;
                    g.DrawArc(gauge, cx - arc, cy - arc, arc * 2, arc * 2, 197, 111);
                    for (int i = 0; i <= 24; i++)
                    {
                        float a = 197 + 111 * i / 24f; PointF p = Polar(cx, cy, arc, a);
                        gauge.Color = i < load * 24 ? s.Secondary : s.Rule;
                        g.DrawLine(gauge, p, Polar(cx, cy, arc + (i % 4 == 0 ? 12 : 6), a));
                    }
                    PointF pin = Polar(cx, cy, arc, 197 + 111 * load);
                    if (Array.Exists(sc.M, m => m.Ready)) Dot(g, s.Primary, pin.X, pin.Y, 5);
                }
                double time = phase * Math.PI * 2, exchange = load * .60 * Math.Sin(time);
                double hull = .16 - time - exchange, rotor = .40 + time * 2 + exchange * 2;
                var v = new ExhibitView(cx, cy + scale * .12f, scale, .42, .56f);
                v.Pose(0, 0, 0, hull);
                Color metal = Hex(0xCCDCE5), edge = Hex(0x687F96), shadow = Hex(0x3B526B);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    v.Box(sign * 1.52f, -.19f, 0, .89f, .14f, .15f, metal, edge, shadow);
                    v.Box(sign * 2.94f, -.22f, 0, 2.18f, .10f, 1.27f, Hex(0xBAD6E9), edge, shadow);
                }
                // Keep the dark photovoltaic cells above their long substrate irrespective of camera angle.
                v.Paint(g);
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int col = 0; col < 7; col++)
                        for (int row = 0; row < 3; row++)
                        {
                            int i = (col + 2 * row + (sign + 1) * 2) % sc.Count;
                            Meter m = sc.M[i]; float light = m.Ready ? m.Level : 0;
                            float x = sign * (1.911f + col * .306f), z = (row - 1) * .405f;
                            Color cell = Mix(Hex(0x243664), m.High ? s.Primary : Hex(0x75ACFB), .16f + light * .65f + .15f * Pulse(phase, 1, col * .09f));
                            float tileX = x + sign * .115f;
                            v.Box(tileX, -.113f, z, .278f, .024f, .365f, cell, Hex(0x273859), Hex(0x364E82));
                            for (int finger = -1; finger <= 1; finger += 2)
                                v.Edge(Hex(0xADC4E5, 138), .010f, v.P(tileX + finger * .059f, -.081f, z - .167f),
                                    v.P(tileX + finger * .059f, -.081f, z + .167f));
                        }
                v.Box(0, -.43f, 0, 2.28f, .30f, 1.95f, metal, edge, shadow);
                v.Paint(g);
                GyroRing(v, 1.03f, .42f, -.14f, -.025f, 16, Hex(0x546579), Hex(0x4D5868), false);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (v.P(0, 0, side).D < v.P(0, 0, 0).D) continue;
                    for (int i = 0; i < 6; i++)
                    {
                        float xx = -.72f + i * .286f;
                        Color face = i == 1 ? s.Primary : i == 2 ? s.Secondary : Hex(0x889EB2);
                        v.Box(xx, -.335f, side * .983f, .20f, .087f, .027f, metal, edge, face);
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    float x = i < 2 ? -1.03f : 1.03f, z = (i & 1) == 0 ? -.87f : .87f;
                    v.Box(x, -.14f, z, .33f, .38f, .33f, metal, edge, shadow);
                    v.Box(x, .24f, z, .23f, .07f, .23f, s.Secondary, edge, shadow);
                }
                v.Pose(0, 0, 0, rotor);
                Color copper = Hex(0xF9A24D), bronze = Hex(0x984E2D);
                GyroRing(v, .98f, .73f, .20f, .51f, 24, s.Primary, bronze, true);
                for (int i = 0; i < 6; i++)
                {
                    v.Pose(0, 0, 0, rotor + i * Math.PI / 3);
                    v.Box(.50f, .27f, .026f, .64f, .115f, .125f, copper, bronze, Hex(0xB66732));
                }
                v.Pose(0, 0, 0, rotor);
                GyroRing(v, .23f, .085f, .20f, .55f, 12, metal, edge, false);
                v.Paint(g);
            }
            finally { g.Restore(save); }
        }
        private static void GyroDock(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            float split = sc.Tall ? Math.Min(h * .46f, w * 1.32f) : w * .63f;
            RectangleF art = sc.Tall ? new RectangleF(0, 0, w, split) : new RectangleF(0, 0, split, h);
            GyroSpacecraft(sc, art);
            FittedLabel(g, "FIG 01     /     ATTITUDE LAB", new RectangleF(20, 12, art.Width - 40, 28), 16,
                s.Ink, "Consolas", FontStyle.Bold);
            float by = art.Bottom - 41;
            Fill(g, new RectangleF(20, by, 3, 22), s.Primary);
            FittedLabel(g, "COUNTER-ROTATING ASSEMBLY", new RectangleF(30, by - 1, art.Width - 60, 25), 15, s.Ink, "Consolas", FontStyle.Bold);
            RectangleF desk = sc.Tall ? RectangleF.FromLTRB(0, split, w, h) : RectangleF.FromLTRB(split, 0, w, h);
            Fill(g, desk, s.Background);
            float x = desk.X + 20, y = desk.Y + 15, right = desk.Right - 20;
            Fill(g, new RectangleF(x, y + 4, 8, 8), s.Secondary);
            FittedLabel(g, "SPACE SYSTEMS    /    INSTRUMENTATION", new RectangleF(x + 16, y, right - x - 16, 20), 13,
                s.Label, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(x - 3, y + 24, right - x + 3, 61), 52,
                s.Ink, "Segoe UI Semibold,Segoe UI", FontStyle.Bold);
            y += 94;
            Line(g, s.Rule, 1, x, y, right, y);
            FittedLabel(g, "TRANSDUCERS  /  " + sc.Blocks, new RectangleF(x, y + 3, right - x, 25), 13,
                s.Secondary, "Consolas", FontStyle.Bold);
            float baseY = desk.Bottom - 37;
            int cols = sc.Count > 6 ? 2 : 1;
            RectangleF[] rows = Cells(RectangleF.FromLTRB(x, y + 34, right, baseY - 5), sc.Count, cols, cols == 2 ? 5 : 3);
            for (int i = 0; i < rows.Length; i++)
            {
                Meter m = sc.M[i]; RectangleF q = rows[i]; bool compact = cols > 1;
                Fill(g, q, i % 2 == 0 ? s.Panel : Mix(s.Background, s.Panel, .63f));
                float headH = q.Height * .40f, nameW = compact ? q.Width - 12 : q.Width * .46f;
                FittedLabel(g, m.Tag + "  " + m.Short, new RectangleF(q.X + 6, q.Y + 1, nameW, compact ? headH : q.Height - 8),
                    21, s.Ink, "Consolas", FontStyle.Bold);
                RectangleF value = compact ? RectangleF.FromLTRB(q.X + 6, q.Y + headH - 1, q.Right - 6, q.Bottom - 6) :
                    RectangleF.FromLTRB(q.X + nameW + 8, q.Y, q.Right - 8, q.Bottom - 7);
                Color light = m.High ? s.Primary : s.Secondary;
                Readout(g, m, RectangleF.Inflate(value, 0, -3), compact ? 33 : 53, m.Ready ? s.Ink : s.Label,
                    light, Numeral, compact ? StringAlignment.Near : StringAlignment.Far);
                float span = q.Width - 14, yy = q.Bottom - 4;
                Line(g, s.Rule, 2, q.X + 7, yy, q.Right - 7, yy);
                if (m.Ready)
                {
                    float end = q.X + 7 + span * m.Level;
                    Line(g, light, 4, q.X + 7, yy, end, yy);
                    Dot(g, s.Ink, end, yy, 3);
                }
            }
            FittedLabel(g, "TLM  /  " + sc.Clock, new RectangleF(x, baseY + 4, right - x, 25), 14, s.Label,
                "Consolas", FontStyle.Regular, StringAlignment.Far);
        }
    }
}
