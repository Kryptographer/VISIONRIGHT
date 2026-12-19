using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private struct GlassVertex
        {
            internal PointF P;
            internal float Depth;
        }
        private struct GlassFacet
        {
            internal PointF[] Points;
            internal float Depth;
            internal Color Color;
        }

        private static PointF GlassPoint(RectangleF r, float x, float y)
        {
            return new PointF(r.X + x * r.Width, r.Y + y * r.Height);
        }
        private static GlassVertex GlassProject(float x, float y, float z, float cx, float cy,
            float scale, float cos, float sin)
        {
            float depth = z * cos + x * sin;
            return new GlassVertex { Depth = depth, P = new PointF(cx + (x * cos - z * sin) * scale,
                cy + (depth * .19f - y) * scale) };
        }
        private static void GlassTriangle(List<GlassFacet> facets, GlassVertex a, GlassVertex b,
            GlassVertex c, Color color)
        {
            facets.Add(new GlassFacet { Depth = (a.Depth + b.Depth + c.Depth) / 3,
                Points = new[] { a.P, b.P, c.P }, Color = color });
        }
        private static void GlassCrystal(Scene sc, RectangleF r, List<GlassFacet> facets, int index, int total)
        {
            // The satellites flare away from the spine. Every triangular cut enters the same depth sort.
            Skin s = sc.S;
            double turn = sc.Phase * Math.PI * 2, orbit = (index - 1) * Math.PI * 2 / Math.Max(1, total - 1) + .4;
            float dx = index == 0 ? 0 : (float)Math.Cos(orbit), dz = index == 0 ? 0 : (float)Math.Sin(orbit);
            float x = dx * .57f, z = dz * .57f;
            Meter m = sc.M[index % sc.Count];
            float energy = m.Ready ? m.Level : 0, scale = Math.Min(r.Width * .39f, r.Height * .39f);
            float cy = r.Y + r.Height * (.53f + (Pulse(sc.Phase, 1, .13f) - .5f) * .025f), cx = r.X + r.Width * .5f;
            float sin = (float)Math.Sin(turn), cos = (float)Math.Cos(turn);
            float radius = index == 0 ? .42f : .21f + .04f * energy;
            float offset = index == 0 ? 0 : -.23f + .1f * (float)Math.Cos(orbit * 2);
            float high = index == 0 ? .73f + .22f * energy : .30f + .29f * energy;
            float low = index == 0 ? -.64f : -.39f;
            GlassVertex tip = GlassProject(x + .11f + dx * .40f, high + offset, z + dz * .40f, cx, cy, scale, cos, sin);
            GlassVertex foot = GlassProject(x - .07f - dx * .12f, low + offset, z - dz * .12f, cx, cy, scale, cos, sin);
            const int cuts = 5;
            var belt = new GlassVertex[cuts];
            var heel = new GlassVertex[cuts];
            for (int k = 0; k < cuts; k++)
            {
                double a = Math.PI * 2 * k / cuts + .41 * index;
                float rx = radius * (float)Math.Cos(a), rz = radius * (float)Math.Sin(a);
                belt[k] = GlassProject(x + rx, offset + .19f + .09f * (float)Math.Cos(a + .7), z + rz, cx, cy, scale, cos, sin);
                heel[k] = GlassProject(x + rx * .85f - rz * .15f, offset - .18f + .07f * (float)Math.Sin(a),
                    z + rz * .85f + rx * .15f, cx, cy, scale, cos, sin);
            }
            for (int k = 0; k < cuts; k++)
            {
                int next = (k + 1) % cuts;
                double normal = Math.PI * 2 * (k + .5) / cuts + index * .41 + turn;
                float key = (float)(.5 + .5 * Math.Cos(normal - .44));
                Color tint = CrystalTint(s, m);
                Color blue = Mix(s.Panel, tint, .20f + key * .8f);
                Color refract = Mix(blue, m.High ? Hex(0xFC85AD) : s.Secondary, .08f + .53f * (float)Math.Pow(.5 + .5 * Math.Sin(normal + .3), 3));
                GlassTriangle(facets, tip, belt[k], belt[next], Mix(refract, s.Ink, key * key * .83f));
                GlassTriangle(facets, belt[k], heel[k], belt[next], Mix(refract, s.Ink, .26f + .42f * (1 - key)));
                GlassTriangle(facets, belt[next], heel[k], heel[next], Mix(s.Panel, refract, .29f + .51f * key));
                GlassTriangle(facets, heel[k], foot, heel[next], Mix(s.Panel, refract, .37f + .59f * (1 - key)));
            }
        }
        private static Color CrystalTint(Skin s, Meter m)
        {
            return !m.Ready ? s.Rule : m.High ? Hex(0xFFCB8B) : Mix(s.Secondary, s.Primary, m.Level);
        }
        private static void GlassCase(Scene sc, RectangleF r)
        {
            Graphics g = sc.G; Skin s = sc.S;
            Halo(g, new RectangleF(r.X, r.Y, r.Width, r.Height), Fade(s.Primary, 43));
            PointF[] top = { GlassPoint(r, .055f, .165f), GlassPoint(r, .58f, .02f),
                GlassPoint(r, .945f, .145f), GlassPoint(r, .425f, .31f) };
            PointF[] floor = new PointF[4], slab = new PointF[4];
            for (int i = 0; i < 4; i++)
            {
                floor[i] = new PointF(top[i].X, top[i].Y + r.Height * .615f);
                slab[i] = new PointF(top[i].X, floor[i].Y + r.Height * .034f);
            }
            Shape(g, Fade(s.Primary, 18), top[0], top[1], floor[1], floor[0]);
            Shape(g, Fade(s.Secondary, 20), top[1], top[2], floor[2], floor[1]);
            using (var rear = new Pen(Fade(s.Primary, 67), 1))
            {
                g.DrawLines(rear, new[] { top[0], top[1], top[2] });
                g.DrawLine(rear, top[1], floor[1]);
            }
            Shape(g, Mix(s.Panel, s.Primary, .27f), floor);
            Shape(g, Mix(s.Panel, s.Primary, .11f), floor[0], floor[3], slab[3], slab[0]);
            Shape(g, Mix(s.Panel, s.Secondary, .30f), floor[3], floor[2], slab[2], slab[3]);
            for (int i = 1; i < 12; i++)
            {
                float t = i / 12f;
                Line(g, Fade(s.Primary, 44), 1, floor[0].X + (floor[1].X - floor[0].X) * t,
                    floor[0].Y + (floor[1].Y - floor[0].Y) * t, floor[3].X + (floor[2].X - floor[3].X) * t,
                    floor[3].Y + (floor[2].Y - floor[3].Y) * t);
            }
            Halo(g, new RectangleF(r.X + r.Width * .18f, r.Y + r.Height * .69f, r.Width * .65f, r.Height * .16f), Fade(s.Primary, 144));
            int total = Math.Min(7, Math.Max(4, sc.Count));
            var facets = new List<GlassFacet>(total * 20);
            for (int i = 0; i < total; i++) GlassCrystal(sc, r, facets, i, total);
            facets.Sort(delegate(GlassFacet a, GlassFacet b) { return a.Depth.CompareTo(b.Depth); });
            using (var brush = new SolidBrush(s.Ink))
            using (var joint = new Pen(Fade(s.Ink, 64), .8f))
                foreach (GlassFacet f in facets)
                {
                    brush.Color = f.Color;
                    g.FillPolygon(brush, f.Points);
                    g.DrawPolygon(joint, f.Points);
                }
            using (var frame = new Pen(Fade(s.Primary, 124), 1.1f))
            {
                g.DrawLines(frame, new[] { top[0], top[3], top[2] });
                g.DrawLines(frame, new[] { floor[0], floor[3], floor[2] });
                for (int i = 0; i < 4; i++) if (i != 1) g.DrawLine(frame, top[i], floor[i]);
            }
            for (int i = 0; i < 11; i++)
            {
                float y = top[2].Y + (floor[2].Y - top[2].Y) * i / 10;
                Line(g, Fade(s.Ink, i % 5 == 0 ? 147 : 65), 1, top[2].X - (i % 5 == 0 ? 12 : 6), y + 2, top[2].X, y);
            }
        }

        private static void Glasshouse(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S;
            float w = sc.W, h = sc.H, galleryW = sc.Tall ? w : w * .555f;
            float galleryH = sc.Tall ? Math.Min(h * .455f, w * 1.26f) : h;
            var gallery = new RectangleF(0, 0, galleryW, galleryH);
            using (var wash = new LinearGradientBrush(gallery, Hex(0x194356), s.Background, 58)) g.FillRectangle(wash, gallery);
            FittedLabel(g, "F A C E T   S T U D Y", new RectangleF(23, 10, galleryW * .60f, 33), 20,
                s.Ink, "Segoe UI", FontStyle.Bold);
            FittedLabel(g, "CRYO  /  01", new RectangleF(galleryW * .62f, 12, galleryW * .38f - 25, 30), 14,
                s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            GlassCase(sc, new RectangleF(6, 47, galleryW - 12, galleryH - 90));
            Line(g, s.Rule, 1, 24, galleryH - 37, galleryW - 24, galleryH - 37);
            FittedLabel(g, "FIG. 01     /     SUSPENDED CRYSTAL ARRAY", new RectangleF(21, galleryH - 35, galleryW - 42, 29),
                14, s.Label, "Consolas", FontStyle.Regular);

            RectangleF desk = sc.Tall ? RectangleF.FromLTRB(0, galleryH, w, h) : RectangleF.FromLTRB(galleryW, 0, w, h);
            Fill(g, desk, s.Panel);
            float left = desk.X + 25, right = desk.Right - 25, width = right - left, y = desk.Y + 15;
            FittedLabel(g, "SPECIMEN RECORD", new RectangleF(left, y, width, 19), 13, s.Primary, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(left - 2, y + 22, width, 55), 46, s.Ink, Semibold, FontStyle.Bold);
            y += 87;
            Line(g, s.Rule, 1, left, y, right, y);
            Meter lead = sc.M[0];
            FittedLabel(g, "01  /  " + lead.Name.ToUpperInvariant(), new RectangleF(left, y + 6, width, 26), 17,
                s.Label, "Consolas", FontStyle.Bold);
            float heroH = sc.Count == 1 ? 111 : sc.Tall ? 100 : 77;
            Readout(g, lead, new RectangleF(left, y + 31, width, heroH), heroH, lead.Ready ? CrystalTint(s, lead) : s.Label, s.Ink, Semibold);
            y += 35 + heroH;
            int others = sc.Count - 1;
            if (others == 0)
            {
                RectangleF plot = RectangleF.FromLTRB(left, y + 44, right, desk.Bottom - 32);
                FittedLabel(g, "OBSERVATION  /  LAST 60 S", new RectangleF(left, y + 6, width, 30), 15,
                    s.Label, "Consolas", FontStyle.Regular);
                for (int i = 0; i < 5; i++) Line(g, s.Rule, 1, left, plot.Y + plot.Height * i / 4, right, plot.Y + plot.Height * i / 4);
                PointF head;
                if (Spark(g, lead, plot, s.Primary, 2.5f, Fade(s.Primary, 27), out head)) Dot(g, s.Ink, head.X, head.Y, 3);
                return;
            }
            RectangleF[] cells = Cells(RectangleF.FromLTRB(left, y + 7, right, desk.Bottom - 18), others, others > 6 ? 2 : 1, 5);
            for (int i = 0; i < others; i++)
            {
                Meter m = sc.M[i + 1]; RectangleF r = cells[i];
                Color tint = CrystalTint(s, m);
                Line(g, s.Rule, 1, r.X, r.Y, r.Right, r.Y);
                float cy = r.Y + r.Height / 2;
                Shape(g, tint, new PointF(r.X, cy), new PointF(r.X + 8, cy - 12), new PointF(r.X + 16, cy), new PointF(r.X + 8, cy + 12));
                FittedLabel(g, m.Short, new RectangleF(r.X + 21, r.Y, r.Width * .30f - 21, r.Height), 21, s.Ink, Semibold, FontStyle.Bold);
                PointF tip;
                if (Spark(g, m, new RectangleF(r.X + r.Width * .31f, r.Y + 9, r.Width * .21f, r.Height - 18), tint,
                    2, Fade(tint, 45), out tip)) Dot(g, tint, tip.X, tip.Y, 3);
                Readout(g, m, new RectangleF(r.X + r.Width * .54f, r.Y + 4, r.Width * .46f, r.Height - 8),
                    46, m.Ready ? s.Ink : s.Label, tint, Numeral, StringAlignment.Far);
            }
        }
    }
}
