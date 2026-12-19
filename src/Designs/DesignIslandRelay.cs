using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private struct IslandNode
        {
            internal float X, Y, Z;
            internal IslandNode(float x, float y, float z) { X = x; Y = y; Z = z; }
            internal ExhibitPoint Project(ExhibitView v) { return v.P(X, Y, Z); }
        }
        private sealed class IslandTerrain
        {
            private struct Patch { internal IslandNode A, B, C; internal Color Tint; }
            private readonly List<Patch> land = new List<Patch>();
            private readonly IslandNode[] coast;
            private readonly float ox, oz;
            private readonly int key;
            internal IslandTerrain(float x, float z, float width, float depth, float height, int seed)
            {
                ox = x; oz = z; key = seed;
                const int sides = 19;
                float[] radius = { 1, .91f, .72f, .45f, .18f };
                float[] rise = { .012f, .071f, .16f, .43f, .81f };
                var rings = new IslandNode[radius.Length, sides]; coast = new IslandNode[sides];
                for (int j = 0; j < radius.Length; j++)
                    for (int i = 0; i < sides; i++)
                    {
                        double a = Math.PI * 2 * (i + .25 * Hash(i, 2, key) + (j % 2) * .31) / sides;
                        float radiusJ = radius[j], jag = .91f + .13f * Hash(i, 7, key);
                        float xx = x + width * ((float)Math.Cos(a) * radiusJ * jag - (1 - radiusJ) * .29f);
                        float zz = z + depth * ((float)Math.Sin(a) * radiusJ * jag - (1 - radiusJ) * .41f);
                        float sun = (float)(.5 + .5 * Math.Cos(2 * a + .7));
                        float yy = height * rise[j] * (.77f + .30f * sun + .12f * Hash(i, j, key));
                        rings[j, i] = new IslandNode(xx, yy, zz);
                        if (j == 0) coast[i] = rings[j, i];
                    }
                Color[] bands = { Hex(0xEED19A), Hex(0xA6B875), Hex(0x73965C), Hex(0x608A60), Hex(0x688568) };
                var peak = new IslandNode(x - width * .29f, height, z - depth * .45f);
                for (int j = 0; j < radius.Length; j++)
                    for (int i = 0; i < sides; i++)
                    {
                        int n = (i + 1) % sides;
                        IslandNode a = rings[j, i], b = rings[j, n];
                        if (j == radius.Length - 1) Add(a, b, peak, bands[j], j, i);
                        else
                        {
                            IslandNode c = rings[j + 1, n], d = rings[j + 1, i];
                            Add(a, b, d, bands[j], j, i); Add(b, c, d, bands[j], j, i + sides);
                        }
                    }
            }
            private void Add(IslandNode a, IslandNode b, IslandNode c, Color col, int band, int num)
            {
                float x1 = b.X - a.X, y1 = b.Y - a.Y, z1 = b.Z - a.Z;
                float x2 = c.X - a.X, y2 = c.Y - a.Y, z2 = c.Z - a.Z;
                float nx = z1 * y2 - y1 * z2, ny = x1 * z2 - z1 * x2, nz = y1 * x2 - x1 * y2;
                float norm = Math.Max(.001f, (float)Math.Sqrt(nx * nx + ny * ny + nz * nz));
                float light = (-.72f * nx + .61f * ny + .26f * nz) / norm;
                float grain = Hash(num, band, key);
                col = Mix(col, Hex(0x1E6358), Math.Max(0, .53f - light * .55f) + grain * .13f);
                col = Mix(col, Hex(0xF7DAA2), Math.Max(0, light - .48f) * .72f + .07f * grain);
                land.Add(new Patch { A = a, B = b, C = c, Tint = col });
            }
            internal float Ground(float x, float z)
            {
                foreach (Patch p in land)
                {
                    float ax = p.B.X - p.A.X, az = p.B.Z - p.A.Z, bx = p.C.X - p.A.X, bz = p.C.Z - p.A.Z;
                    float k = ax * bz - az * bx;
                    if (Math.Abs(k) < .000001f) continue;
                    float u = ((x - p.A.X) * bz - (z - p.A.Z) * bx) / k;
                    float v = (ax * (z - p.A.Z) - az * (x - p.A.X)) / k;
                    if (u >= -.0001f && v >= -.0001f && u + v <= 1.0001f)
                        return p.A.Y + u * (p.B.Y - p.A.Y) + v * (p.C.Y - p.A.Y);
                }
                return 0;
            }
            internal void Reef(Graphics g, ExhibitView v, float phase)
            {
                var pts = new PointF[coast.Length]; float[] scales = { 1.27f, 1.16f, 1.065f, 1.023f };
                Color[] colors = { Hex(0x64B9AD), Hex(0x78CDC0), Hex(0xB8DED0), Hex(0xF0EAC7) };
                for (int j = 0; j < scales.Length; j++)
                {
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float f = scales[j] + .018f * Pulse(phase, 2, .09f * i);
                        pts[i] = v.P(ox + (coast[i].X - ox) * f, 0, oz + (coast[i].Z - oz) * f).P;
                    }
                    Shape(g, colors[j], pts);
                }
            }
            internal void Model(ExhibitView v)
            {
                foreach (Patch p in land) v.Tri(p.Tint, p.A.Project(v), p.B.Project(v), p.C.Project(v));
            }
        }
        private static readonly IslandTerrain IslandGround = new IslandTerrain(-.29f, -.14f, 2.95f, 1.79f, 1.80f, 803);
        private static readonly IslandTerrain IslandCay = new IslandTerrain(2.89f, -1.03f, .74f, .62f, .36f, 294);

        private static void IslandPalm(ExhibitView v, float x, float ground, float z, float ht, int seed, float t)
        {
            float w = .057f * ht, sway = (Pulse(t, 1, seed * .24f) - .5f) * ht * .085f;
            float bend = (.10f + .12f * Hash(seed, 3, 283)) * ht;
            var baseL = v.P(x - w, ground - .05f, z); var baseR = v.P(x + w, ground - .05f, z);
            var midL = v.P(x - w * .65f, ground + ht * .52f, z + .03f);
            var midR = v.P(x + w * .70f, ground + ht * .52f, z + .03f);
            x += bend + sway;
            var top = v.P(x, ground + ht, z);
            v.Quad(Hex(0x8B694D), baseL, baseR, midR, midL);
            v.Quad(Hex(0xA98655), midL, midR, v.P(x + w * .36f, ground + ht, z), top);
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI * .25 + seed * .78;
                float dx = (float)Math.Cos(a), dz = (float)Math.Sin(a), l = ht * (.45f + .19f * Hash(i, seed, 330));
                float xx = x + dx * l * .52f + sway, zz = z + dz * l * .52f, yy = ground + ht + l * .30f;
                float frond = l * .145f;
                var mid = v.P(xx, yy + l * .047f, zz);
                var left = v.P(xx - dz * frond, yy - l * .052f, zz + dx * frond);
                var right = v.P(xx + dz * frond, yy - l * .04f, zz - dx * frond);
                var tip = v.P(x + dx * l + sway * 1.4f, ground + ht - l * (.08f + .23f * Hash(i, seed, 274)), z + dz * l);
                Color green = Mix(Hex(0x256952), Hex(0x93A65F), .14f + .63f * Hash(i, seed, 142));
                v.Tri(green, top, mid, left); v.Tri(green, left, mid, tip);
                Color lit = Mix(green, Hex(0xDAD58B), .34f);
                v.Tri(lit, top, right, mid); v.Tri(lit, mid, right, tip);
            }
        }
        private static void IslandHouse(ExhibitView v, float x, float z, float size, double angle)
        {
            v.Pose(x, IslandGround.Ground(x, z) + .035f, z, angle);
            float w = size, d = size * .52f, floor = size * .20f, e = size * .62f, ridge = size * .96f;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    v.Edge(Hex(0x684C37), size * .045f, v.P(i * w * .42f, -.17f * size, j * d * .39f),
                        v.P(i * w * .42f, e, j * d * .39f));
            v.Box(0, floor, 0, w * .90f, .04f, d * .90f, Hex(0xCAA168), Hex(0x775636), Hex(0x917147));
            v.Box(0, floor + .04f, -.04f, w * .80f, e - floor - .06f, d * .68f,
                Hex(0xCFAC72), Hex(0x926C48), Hex(0xBB935F));
            v.Quad(Hex(0x634D3B), v.P(-w * .12f, floor + .04f, d * .35f), v.P(w * .095f, floor + .04f, d * .35f),
                v.P(w * .095f, e - .035f, d * .35f), v.P(-w * .12f, e - .035f, d * .35f));
            for (int side = -1; side <= 1; side += 2)
            {
                Color straw = side < 0 ? Hex(0xB0814F) : Hex(0xD4A568);
                const int strips = 7;
                for (int i = 0; i < strips; i++)
                {
                    float a = w * (i / (float)strips - .5f), b = w * ((i + 1) / (float)strips - .5f);
                    v.Quad(Mix(straw, Hex(0xF5D18A), .10f + .19f * Hash(i, side, 712)),
                        v.P(a, ridge, 0), v.P(b, ridge, 0), v.P(b, e, d * .69f * side), v.P(a, e, d * .69f * side));
                    v.Edge(Hex(0x885F42, 130), .013f, v.P(a + .025f * size, ridge - (ridge - e) * .36f + .005f, d * .25f * side),
                        v.P(a + .020f * size, e - .035f * size, d * .71f * side));
                }
                v.Tri(side > 0 ? Hex(0x846449) : Hex(0xBD9961), v.P(w * .49f * side, e, d * .57f),
                    v.P(w * .49f * side, e, -d * .57f), v.P(w * .49f * side, ridge, 0));
            }
            v.Pose(0, 0, 0, 0);
        }
        private static void IslandGrove(ExhibitView v, float x, float z, float size, int k)
        {
            float y = IslandGround.Ground(x, z);
            var crown = v.P(x - size * .08f, y + size * .90f, z - size * .10f);
            for (int j = 0; j < 6; j++)
            {
                double a = j * Math.PI / 3 + k, b = a + Math.PI / 3;
                var p = v.P(x + size * (float)Math.Cos(a), y + size * .08f, z + size * .67f * (float)Math.Sin(a));
                var q = v.P(x + size * (float)Math.Cos(b), y + size * .08f, z + size * .67f * (float)Math.Sin(b));
                v.Tri(Mix(Hex(0x387957), Hex(0x9CAD69), .14f + .57f * Hash(j, k, 349)), p, q, crown);
            }
        }
        private static ExhibitPoint IslandAt(ExhibitView v, float x, float z, float lift)
        { return v.P(x, IslandGround.Ground(x, z) + lift, z); }
        private static void IslandGarden(ExhibitView v, Scene sc)
        {
            for (int j = 0; j < 4; j++)
            {
                float z = .47f + j * .16f;
                v.Quad(Hex(0xA28153), IslandAt(v, .33f, z - .04f, .012f), IslandAt(v, 1.56f, z - .04f, .012f),
                    IslandAt(v, 1.56f, z + .04f, .012f), IslandAt(v, .33f, z + .04f, .012f));
                for (int i = 0; i < 6; i++)
                {
                    float x = .39f + i * .218f; Meter m = sc.M[(j * 6 + i) % sc.Count];
                    float ht = .10f + .085f * (m.Ready ? m.Level : 0), y = IslandGround.Ground(x, z);
                    v.Tri(Hex(0x517D50), v.P(x - .018f, y, z), v.P(x + .010f, y, z + .02f), v.P(x - ht * .60f, y + ht, z - .018f));
                    v.Tri(m.Ready ? Hex(0xAFBD69) : Hex(0x718A5C), v.P(x, y, z), v.P(x + .035f, y, z),
                        v.P(x + ht * .62f, y + ht * .81f, z + .035f));
                }
            }
        }
        private static readonly PointF[] IslandWaterPath = { new PointF(-.38f, 1.88f), new PointF(.15f, 2.16f),
            new PointF(1.02f, 2.21f), new PointF(2.03f, 1.96f), new PointF(2.77f, 1.41f),
            new PointF(3.20f, .71f), new PointF(3.32f, .04f), new PointF(3.10f, -.48f) };
        private static PointF IslandTrack(float t)
        {
            var path = IslandWaterPath; float k = Math.Max(0, Math.Min(1, t)) * (path.Length - 1);
            int i = Math.Min((int)k, path.Length - 2); float u = k - i, u2 = u * u, u3 = u * u2;
            PointF a = path[Math.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Math.Min(path.Length - 1, i + 2)];
            float wa = -.5f * u + u2 - .5f * u3, wb = 1 - 2.5f * u2 + 1.5f * u3;
            float wc = .5f * u + 2 * u2 - 1.5f * u3, wd = -.5f * u2 + .5f * u3;
            return new PointF(a.X * wa + b.X * wb + c.X * wc + d.X * wd, a.Y * wa + b.Y * wb + c.Y * wc + d.Y * wd);
        }
        private static PointF IslandVoyage(double a)
        {
            float t = (float)((1 - Math.Cos(a)) / 2), side = (float)Math.Sin(a) * .16f;
            PointF p = IslandTrack(t), b = IslandTrack(t + .002f), c = IslandTrack(t - .002f);
            float dx = b.X - c.X, dz = b.Y - c.Y, d = Math.Max(.00001f, (float)Math.Sqrt(dx * dx + dz * dz));
            return new PointF(p.X - dz / d * side, p.Y + dx / d * side);
        }
        private static void IslandCanoe(ExhibitView v, Scene sc, float phase)
        {
            bool active = false; foreach (Meter m in sc.M) if (m.Ready) active = true;
            float load = ExhibitLoad(sc); double a = active ? 2 * Math.PI * phase : .04;
            a += .48 * load * Math.Sin(a);
            PointF p = IslandVoyage(a), next = IslandVoyage(a + .009), prev = IslandVoyage(a - .009);
            v.Pose(p.X, .012f + .011f * Pulse(phase, 2, .1f), p.Y, Math.Atan2(next.Y - prev.Y, next.X - prev.X));
            Color dark = Hex(0x63493B), cedar = Hex(0xB97550), coral = Hex(0xD4885C);
            if (active)
                for (int i = 0; i < 3; i++)
                {
                    float x = -.30f - i * (.15f + load * .08f), span = .10f + i * .037f;
                    v.Edge(Hex(0xE2E9CD, 140 - i * 28), .027f, v.P(x - .12f, 0, span + .05f), v.P(x, 0, span));
                    v.Edge(Hex(0xE2E9CD, 140 - i * 28), .027f, v.P(x - .12f, 0, -span - .05f), v.P(x, 0, -span));
                }
            for (int side = -1; side <= 1; side += 2)
            {
                var front = v.P(.52f, .14f, 0); var back = v.P(-.48f, .11f, 0);
                var p1 = v.P(.20f, .095f, side * .105f); var p2 = v.P(-.26f, .09f, side * .095f);
                var keel = v.P(-.06f, -.01f, 0);
                v.Tri(side > 0 ? cedar : dark, front, p1, keel); v.Tri(cedar, p1, p2, keel);
                v.Tri(side > 0 ? coral : cedar, p2, back, keel);
                v.Edge(Hex(0xE4B97B), .021f, p1, p2);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = -.19f + i * .34f;
                v.Edge(dark, .038f, v.P(x, .08f, -.05f), v.P(x + .04f, .055f, .31f));
                float swing = active ? (Pulse(phase, 4, .08f * i) - .5f) * .20f : 0;
                v.Edge(dark, .023f, v.P(x - .05f, .21f, -.05f), v.P(x + swing, 0, -.19f));
            }
            v.Edge(cedar, .057f, v.P(-.30f, .045f, .31f), v.P(.30f, .045f, .31f));
            v.Pose(0, 0, 0, 0);
        }
        private static void IslandScene(Scene sc, RectangleF r)
        {
            Graphics g = sc.G; float t = Loop(sc.Phase, 1, 0);
            var save = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                using (var sky = new LinearGradientBrush(r, Hex(0xF4C998), Hex(0xF6E9C8), 90)) g.FillRectangle(sky, r);
                float horizon = r.Y + r.Height * .285f;
                Dot(g, Hex(0xFFEDBA), r.X + r.Width * .74f, horizon - r.Height * .08f, r.Height * .112f);
                for (int layer = 0; layer < 2; layer++)
                {
                    int n = 24; var hills = new PointF[n + 3];
                    for (int i = 0; i <= n; i++)
                    {
                        float u = i / (float)n;
                        float ridge = (float)(.50 + .44 * Math.Cos(u * 7.1 + layer * 3.2));
                        hills[i] = new PointF(r.X + r.Width * u, horizon - r.Height * (.012f + ridge * .115f *
                            (.58f + .42f * Hash(i, layer, 600))));
                    }
                    hills[n + 1] = new PointF(r.Right, horizon + 2); hills[n + 2] = new PointF(r.X, horizon + 2);
                    Shape(g, layer == 0 ? Hex(0xB7C4AE) : Hex(0x87AA9B), hills);
                }
                var sea = RectangleF.FromLTRB(r.X, horizon, r.Right, r.Bottom);
                using (var wash = new LinearGradientBrush(sea, Hex(0xB7D8C6), Hex(0x399D9E), 90)) g.FillRectangle(wash, sea);
                for (int i = 0; i < 83; i++)
                {
                    float v0 = Hash(i, 11, 700), x = r.X + r.Width * Hash(i, 9, 700) + 7 * Pulse(t, 1, .12f * i);
                    float y = horizon + sea.Height * v0 * v0, size = (2 + 14 * v0) * (.46f + .54f * Pulse(t, 2, .43f * i));
                    Line(g, Hex(0xF1EBCF, 92), .75f + .6f * v0, x, y, x + size, y);
                }
                float sca = Math.Min(r.Width / (sc.Tall ? 7.35f : 7.92f), r.Height / 4.68f);
                var v = new ExhibitView(r.X + r.Width * .465f, r.Y + r.Height * .57f, sca, sc.Tall ? -.39 : -.19,
                    sc.Tall ? .54f : .46f);
                IslandGround.Reef(g, v, t); IslandCay.Reef(g, v, t);
                IslandGround.Model(v); IslandCay.Model(v); v.Paint(g);
                var walk = new[] { new PointF(-.40f, 1.56f), new PointF(-.48f, 1.30f), new PointF(-.41f, .99f),
                    new PointF(-.06f, .86f), new PointF(.24f, .72f), new PointF(.30f, .39f) };
                for (int i = 1; i < walk.Length; i++)
                {
                    PointF a = walk[i - 1], b = walk[i];
                    v.Quad(Hex(0xD0B37A), IslandAt(v, a.X - .045f, a.Y, .014f), IslandAt(v, a.X + .045f, a.Y, .014f),
                        IslandAt(v, b.X + .045f, b.Y, .014f), IslandAt(v, b.X - .045f, b.Y, .014f));
                }
                IslandGarden(v, sc); v.Paint(g);
                for (int i = 0; i < 8; i++)
                    v.Box(-.38f, .10f, 1.36f + .069f * i, .26f, .037f, .057f,
                        Hex(0xC4A173), Hex(0x826B50), Hex(0x967451));
                for (int i = 0; i < 2; i++)
                    for (int j = 0; j < 2; j++)
                        v.Edge(Hex(0x886C4C), .028f, v.P(-.50f + i * .24f, 0, 1.55f + .28f * j),
                            v.P(-.50f + i * .24f, .20f, 1.55f + .28f * j));
                IslandHouse(v, -1.22f, .85f, .83f, -.20);
                IslandHouse(v, -.12f, .44f, .73f, .35);
                IslandHouse(v, -1.91f, .32f, .56f, -.41);
                float[] px = { -2.45f, -2.10f, -.26f, .61f, 1.94f, 1.77f, 2.92f, 2.66f };
                float[] pz = { .04f, -.19f, -.37f, -.57f, -.12f, .23f, -.92f, -1.13f };
                for (int i = 0; i < px.Length; i++)
                    IslandPalm(v, px[i], (i >= 6 ? IslandCay : IslandGround).Ground(px[i], pz[i]), pz[i],
                        (i >= 6 || i == 2 ? .60f : .81f) + .24f * Hash(i, 2, 388), i, t);
                for (int i = 0; i < 18; i++)
                {
                    float x = -1.67f + 2.8f * Hash(i, 2, 182), z = -.87f + .72f * Hash(i, 8, 182);
                    IslandGrove(v, x, z, .085f + .15f * Hash(i, 4, 182), i);
                }
                v.Paint(g);
                // Hollow waypoints indicate a missing input; no invented resource or vessel counts.
                for (int i = 0; i < sc.Count; i++)
                {
                    Meter m = sc.M[i]; PointF pos = IslandTrack((i + .5f) / sc.Count), p = v.P(pos.X, .012f, pos.Y).P;
                    float ripple = 3 + Loop(t, 3, i * .21f) * 8;
                    using (var dot = new Pen(Hex(0xFCF2CF, 180), 1.3f))
                        g.DrawEllipse(dot, p.X - ripple, p.Y - ripple * .5f, ripple * 2, ripple);
                    if (m.Ready)
                    {
                        float mast = 5 + 17 * m.Level;
                        Line(g, sc.S.Ink, 2, p.X, p.Y, p.X, p.Y - mast);
                        Dot(g, m.High ? sc.S.Primary : Hex(0xFFEBB8), p.X, p.Y - mast, 4);
                    }
                }
                IslandCanoe(v, sc, t); v.Paint(g);
                float fx = r.X + 17, fy = r.Bottom - 37;
                Line(g, Hex(0xCEE8D2), 1, fx, fy, r.Right - 17, fy);
                FittedLabel(g, "SHORELINE   /   GARDENS   /   PASSAGE", new RectangleF(fx, fy + 2, r.Width - 34, 27), 14,
                    Hex(0x123F41), "Consolas", FontStyle.Bold);
            }
            finally { g.Restore(save); }
        }
        private static void IslandRelay(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            float side = sc.Tall ? w : w * .352f, head = sc.Tall ? 125 : 116;
            Fill(g, new RectangleF(0, 0, w, h), s.Background);
            float cut = sc.Tall ? Math.Min(h * (sc.Count > 6 ? .52f : .57f), head + w * 1.27f) : 0;
            IslandScene(sc, sc.Tall ? RectangleF.FromLTRB(0, head, w, cut) : RectangleF.FromLTRB(side, 0, w, h));
            float left = 20, right = side - 20, y = sc.Tall ? cut + 13 : head + 2;
            Fill(g, new RectangleF(left, 17, 23, 8), s.Primary);
            Fill(g, new RectangleF(left, 27, 23, 3), s.Secondary);
            FittedLabel(g, "FIELD NOTES    /    COASTAL STUDY", new RectangleF(left + 32, 9, right - left - 32, 30), 14,
                s.Label, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(left - 4, 40, right - left + 5, head - 50), 62,
                s.Ink, "Georgia,Cambria", FontStyle.Italic);
            Line(g, s.Ink, 1.3f, left, y, right, y);
            FittedLabel(g, "OBSERVATIONS   /   " + sc.Blocks, new RectangleF(left, y + 6, right - left, 24), 14,
                s.Primary, "Consolas", FontStyle.Bold);
            RectangleF[] cards = Cells(RectangleF.FromLTRB(left, y + 35, right, h - 38), sc.Count,
                sc.Count <= 3 ? 1 : 2, sc.Count > 6 ? 4 : 8);
            for (int i = 0; i < cards.Length; i++)
            {
                RectangleF r = cards[i]; Meter m = sc.M[i]; float hh = Math.Min(40, r.Height * .34f);
                Fill(g, r, s.Panel);
                Color signal = m.High ? s.Primary : s.Secondary;
                Fill(g, new RectangleF(r.X, r.Y, r.Width, 4), s.Rule);
                if (m.Ready) Fill(g, new RectangleF(r.X, r.Y, r.Width * m.Level, 4), signal);
                FittedLabel(g, m.Tag + "   " + m.Short, new RectangleF(r.X + 6, r.Y + 4, r.Width - 12, hh), 20,
                    signal, "Consolas", FontStyle.Bold);
                bool trace = r.Height > 125 && m.Runs.Count > 0;
                Readout(g, m, RectangleF.FromLTRB(r.X + 8, r.Y + hh + 5, r.Right - 8, r.Bottom - (trace ? 51 : 7)),
                    56, m.Ready ? s.Ink : s.Label, signal, "Georgia,Cambria");
                if (trace)
                {
                    PointF tip;
                    Spark(g, m, new RectangleF(r.X + 8, r.Bottom - 41, r.Width - 16, 33), signal, 2.3f, Fade(signal, 36), out tip);
                }
            }
            FittedLabel(g, "PLATE 03", new RectangleF(left, h - 32, (right - left) / 2, 25), 13, s.Label,
                "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Clock, new RectangleF((right + left) / 2, h - 32, (right - left) / 2, 25), 14, s.Label,
                "Consolas", FontStyle.Regular, StringAlignment.Far);
        }
    }
}
