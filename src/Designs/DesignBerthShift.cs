using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly Color[] BerthPaint = { Hex(0xD85A40), Hex(0x397A84), Hex(0xECA44F),
            Hex(0x92ABA4), Hex(0x597690), Hex(0xD8896B) };

        private static float BerthEase(float t)
        {
            t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t);
        }
        private static void BerthBox(ExhibitView v, float x, float y, float z, float w, float h, float d, Color c)
        {
            v.Box(x, y, z, w, h, d, Mix(c, Hex(0xFFF0CF), .22f), Mix(c, Hex(0x132F38), .33f), c);
        }
        private static void BerthCargo(ExhibitView v, float x, float y, float z, float w, float h, float d, Color c)
        {
            BerthBox(v, x, y, z, w, h, d, c);
            for (int i = 1; i < 6; i++)
            {
                float xx = x + w * (i / 6f - .5f);
                v.Edge(Mix(c, Hex(0x163B44), .28f), .013f, v.P(xx, y + .025f, z + d / 2 + .008f),
                    v.P(xx, y + h - .025f, z + d / 2 + .008f));
            }
        }
        private static void BerthVessel(ExhibitView v, Scene sc, int berth, float length, float beam, bool hull)
        {
            float deck = length * .067f, top = deck + .065f;
            Color hullC = berth == 1 ? Hex(0x426D72) : berth == 0 ? Hex(0x324E65) : Hex(0x755957);
            if (hull)
            {
                float[] x = { .50f, .37f, .23f, -.43f, -.50f, -.50f, -.43f, .23f, .37f };
                float[] z = { 0, .37f, .50f, .50f, .30f, -.30f, -.50f, -.50f, -.37f };
                for (int i = 0; i < x.Length; i++)
                {
                    int j = (i + 1) % x.Length;
                    ExhibitPoint a = v.P(x[i] * length, top, z[i] * beam), b = v.P(x[j] * length, top, z[j] * beam);
                    v.Tri(Hex(0xD8C6A1), a, b, v.P(0, top, 0));
                    if (a.P.X < b.P.X) continue;
                    ExhibitPoint am = v.P(x[i] * length, deck * .58f, z[i] * beam), bm = v.P(x[j] * length, deck * .58f, z[j] * beam);
                    v.Quad(Mix(hullC, Hex(0xD0D3BA), i % 3 * .085f), a, b, bm, am);
                    v.Quad(Hex(0xAA543E), am, bm, v.P(x[j] * length * .93f, 0, z[j] * beam * .74f),
                        v.P(x[i] * length * .93f, 0, z[i] * beam * .74f));
                }
                return;
            }
            float bh = length * .043f;
            BerthBox(v, -length * .34f, top, 0, length * .16f, bh, beam * .73f, Hex(0xD9E1D6));
            BerthBox(v, -length * .34f, top + bh, 0, length * .185f, bh * .43f, beam * .78f, Hex(0x465E68));
            BerthBox(v, -length * .34f, top + bh * 1.43f, 0, length * .19f, .045f, beam * .81f, Hex(0xF0E9CF));
            BerthBox(v, -length * .375f, top + bh * 1.43f + .04f, 0, length * .055f, bh * .85f,
                beam * .25f, Hex(0xCC7951));
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 3; i++)
                {
                    int n = (Math.Max(0, berth) * 6 + j * 3 + i) % sc.Count; Meter m = sc.M[n];
                    float xx = length * (-.137f + .164f * i), zz = beam * (j == 0 ? -.235f : .235f);
                    float ch = length * .062f; int high = m.Ready && m.Level > .54f ? 2 : 1;
                    Color paint = m.Ready ? BerthPaint[(int)m.C % BerthPaint.Length] : Hex(0x819495);
                    for (int k = 0; k < high; k++)
                        BerthCargo(v, xx, top + k * ch, zz, length * .151f, ch - .014f, beam * .405f, paint);
                }
        }
        private static void BerthCrane(ExhibitView v, Scene sc, float t)
        {
            float travel = BerthEase((t - .13f) / .30f) - BerthEase((t - .62f) / .30f);
            float load = ExhibitLoad(sc), x = 2.57f * (travel * 2 - 1);
            float drop = (float)Math.Pow(Math.Abs(Math.Cos(t * 2 * Math.PI)), 9);
            float zz = -.71f + 1.30f * drop, hook = 1.54f - (.44f + load * .29f) * drop;
            Color red = Hex(0xD64F32), light = Hex(0xFF9B62), steel = Hex(0x45565C), white = Hex(0xF9DBAD);
            v.Pose(x, 0, 0, 0);
            for (int k = 0; k < 2; k++)
            {
                float dx = k == 0 ? -.48f : .48f;
                for (int j = 0; j < 2; j++)
                {
                    float z = j == 0 ? -1.78f : -.18f;
                    BerthBox(v, dx, .29f, z, .35f, .18f, .22f, steel);
                    BerthBox(v, dx, .47f, z, .115f, 1.95f, .14f, red);
                }
                for (int j = 0; j < 2; j++)
                {
                    v.Edge(light, .055f, v.P(dx, .56f + j * .77f, -1.78f), v.P(dx, 1.33f + j * .77f, -.18f));
                    v.Edge(red, .055f, v.P(dx, .56f + j * .77f, -.18f), v.P(dx, 1.33f + j * .77f, -1.78f));
                }
                BerthBox(v, dx, 2.34f, -.38f, .13f, .17f, 3.43f, red);
                v.Edge(steel, .024f, v.P(dx, 2.50f, -1.87f), v.P(dx, 3.08f, -.76f));
                v.Edge(steel, .024f, v.P(dx, 3.08f, -.76f), v.P(dx, 2.51f, 1.27f));
                v.Edge(red, .070f, v.P(dx, 2.44f, -.76f), v.P(dx, 3.08f, -.76f));
                v.Edge(white, .034f, v.P(dx, 2.54f, -2.05f), v.P(dx, 2.54f, 1.29f));
            }
            BerthBox(v, 0, 2.35f, -.77f, 1.12f, .22f, .48f, light);
            BerthBox(v, 0, 2.39f, 1.29f, 1.1f, .12f, .105f, white);
            BerthBox(v, 0, 2.20f, zz, .80f, .14f, .25f, steel);
            for (int i = -1; i <= 1; i += 2)
                v.Edge(steel, .020f, v.P(i * .30f, 2.22f, zz), v.P(i * .30f, hook + .16f, zz));
            BerthBox(v, 0, hook + .12f, zz, .76f, .06f, .25f, white);
            Meter parcel = sc.M[0];
            if (parcel.Ready) BerthCargo(v, 0, hook - .11f, zz, .72f, .23f, .30f, BerthPaint[(int)parcel.C % BerthPaint.Length]);
            BerthBox(v, .52f, 1.85f, -.07f, .29f, .25f, .33f, white);
            BerthBox(v, .52f, 2.01f, -.07f, .30f, .10f, .34f, steel);
            v.Pose(0, 0, 0, 0);
        }
        private static void BerthWaterfront(Scene sc, RectangleF r)
        {
            Graphics g = sc.G; float t = Loop(sc.Phase, 1, 0);
            var save = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                float horizon = r.Y + r.Height * .22f;
                using (var sky = new LinearGradientBrush(r, Hex(0xF3D4AD), Hex(0xD1E1CF), 90)) g.FillRectangle(sky, r);
                float sunX = r.X + r.Width * .79f, sunY = horizon - r.Height * .052f;
                Dot(g, Hex(0xFFE9B8), sunX, sunY, r.Height * .12f);
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < 35; i++)
                    {
                        float x = r.X + r.Width * (i + .28f * k) / 34;
                        float ww = r.Width * (.018f + .03f * Hash(i, k, 81)), height = r.Height * (.012f + .09f * Hash(i, k, 84));
                        Color c = k == 0 ? Hex(0xC0C4B0) : Hex(0x8FA89B);
                        Fill(g, new RectangleF(x, horizon - height, ww, height + 1), c);
                        if (i % 6 == 0)
                            Shape(g, c, new PointF(x, horizon - height), new PointF(x + ww * .5f, horizon - height * 1.34f),
                                new PointF(x + ww, horizon - height));
                    }
                RectangleF sea = RectangleF.FromLTRB(r.X, horizon, r.Right, r.Bottom);
                using (var water = new LinearGradientBrush(sea, Hex(0x83B4AB), Hex(0x296B74), 90)) g.FillRectangle(water, sea);
                for (int i = 0; i < 95; i++)
                {
                    float k = Hash(i, 9, 75), y = horizon + sea.Height * k * k;
                    float x = r.X + r.Width * Hash(i, 7, 75) + 8 * (Pulse(t, 1, i * .105f) - .5f);
                    float w = (2 + 26 * k) * (.6f + Pulse(t, 2, i * .13f) * .7f);
                    Line(g, Hex(0xE5E4BE, 36 + (int)(40 * k)), 1 + k, x, y, x + w, y);
                }
                float scale = Math.Min(r.Width / (sc.Tall ? 10.35f : 12.3f), r.Height / (sc.Tall ? 7.9f : 4.95f));
                var v = new ExhibitView(r.X + r.Width * (sc.Tall ? .465f : .57f), r.Y + r.Height * (sc.Tall ? .59f : .72f),
                    scale, sc.Tall ? .84 : .24, sc.Tall ? .56f : .36f);
                v.Box(0, -.15f, -1.04f, 10.65f, .43f, 2.13f, Hex(0xD2BE9D), Hex(0x737F74), Hex(0x8A8978));
                v.Paint(g);
                for (int i = 0; i < 2; i++)
                {
                    float zz = i == 0 ? -1.78f : -.18f;
                    v.Edge(Hex(0x6A7068), .045f, v.P(-5.23f, .298f, zz), v.P(5.23f, .298f, zz));
                }
                for (int i = 0; i < 24; i++)
                {
                    float xx = -5.13f + i * .448f;
                    BerthBox(v, xx, -.02f, .051f, .12f, .24f, .105f, Hex(0x475B58));
                    if (i % 3 == 0) BerthBox(v, xx, .29f, -.035f, .115f, .11f, .115f, Hex(0xCF904A));
                }
                for (int i = 0; i < 8; i++)
                {
                    float xx = -4.67f + i * 1.32f;
                    BerthCargo(v, xx, .29f, -1.26f, .89f, .26f, .35f, BerthPaint[(i + 3) % 6]);
                    if (i % 3 == 0) BerthCargo(v, xx, .55f, -1.26f, .89f, .26f, .35f, BerthPaint[(i + 1) % 6]);
                }
                v.Paint(g);
                float waitingX = .8f + .35f * Pulse(t, 1, .31f);
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float bob = .015f * (Pulse(t, 2, .23f * i) - .5f);
                        if (i < 2) v.Pose((i == 0 ? -2.57f : 2.57f), bob, .62f, 0);
                        else v.Pose(waitingX, bob, 2.62f, -.11);
                        BerthVessel(v, sc, i, i == 2 ? 2.85f : 4.22f, i == 2 ? .67f : .91f, pass == 0);
                    }
                    if (pass == 1) BerthCrane(v, sc, t);
                    v.Paint(g);
                }
                float chartW = sc.Tall ? Math.Min(260, r.Width * .59f) : Math.Min(218, r.Width * .19f);
                float cx = r.X + 16, cy = r.Bottom - 91;
                Fill(g, new RectangleF(cx, cy, chartW, 76), Hex(0x12383E, 219));
                Fill(g, new RectangleF(cx, cy, 25, 3), sc.S.Primary);
                FittedLabel(g, "MODEL  /  BERTH WINDOWS", new RectangleF(cx + 8, cy + 4, chartW - 16, 22), 13,
                    sc.S.Ink, "Consolas", FontStyle.Bold);
                float start = cx + 30, length = chartW - 41;
                for (int i = 0; i < 2; i++)
                {
                    float row = cy + 35 + i * 23;
                    FittedLabel(g, i == 0 ? "A" : "B", new RectangleF(cx + 7, row - 10, 19, 21), 16,
                        sc.S.Ink, "Consolas", FontStyle.Bold);
                    Fill(g, new RectangleF(start, row - 4, length, 8), Hex(0x517274));
                    if (i == 0)
                    {
                        Fill(g, new RectangleF(start, row - 3, length * .13f, 6), sc.S.Secondary);
                        Fill(g, new RectangleF(start + length * .92f, row - 3, length * .08f, 6), sc.S.Secondary);
                    }
                    else Fill(g, new RectangleF(start + length * .43f, row - 3, length * .19f, 6), sc.S.Secondary);
                }
                Line(g, sc.S.Primary, 2, start + length * t, cy + 26, start + length * t, cy + 62);
            }
            finally { g.Restore(save); }
        }
        private static void BerthShift(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H;
            bool narrow = sc.Tall || w < 850;
            float header = narrow ? 111 : 64;
            float cut = sc.Tall ? h * (sc.Count > 6 ? .53f : .60f) : h - (sc.Count > 6 ? 153 : 133);
            Fill(g, new RectangleF(0, 0, w, header), s.Background);
            for (int i = 0; i < 3; i++)
            {
                float x = 18 + i * 10;
                Shape(g, i == 1 ? s.Secondary : s.Primary, new PointF(x, 30), new PointF(x + 9, 13),
                    new PointF(x + 15, 13), new PointF(x + 6, 30));
            }
            FittedLabel(g, "PORT AUTHORITY  /  WATCH BILL", new RectangleF(60, 9, narrow ? w - 75 : 260, 24), 15,
                s.Label, "Consolas", FontStyle.Bold);
            if (!narrow)
                FittedLabel(g, "QUAYSIDE DISPATCH", new RectangleF(17, 33, 242, 22), 13, s.Secondary, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, narrow ? new RectangleF(14, 36, w - 30, 66) : new RectangleF(330, 4, w - 585, header - 7),
                narrow ? 49 : 43, s.Ink, "Bahnschrift,Segoe UI", FontStyle.Bold);
            if (!narrow)
                FittedLabel(g, "WATCH   " + sc.Clock, new RectangleF(w - 237, 12, 215, 40), 18,
                    s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Far);
            BerthWaterfront(sc, RectangleF.FromLTRB(0, header, w, cut));
            Fill(g, RectangleF.FromLTRB(0, cut, w, h), s.Panel);
            FittedLabel(g, "SIGNAL MANIFEST    /    " + sc.Blocks, new RectangleF(15, cut + 3, w - 30, 21), 13,
                s.Secondary, "Consolas", FontStyle.Bold);
            int cols = sc.Tall ? (sc.Count > 1 ? 2 : 1) : Math.Min(6, sc.Count);
            RectangleF[] tickets = Cells(RectangleF.FromLTRB(13, cut + 28, w - 13, h - 7), sc.Count, cols, 4);
            foreach (Meter m in sc.M)
            {
                RectangleF r = tickets[m.Ordinal - 1]; float x = r.X + 9;
                Line(g, s.Rule, 1, r.X, r.Y + 2, r.X, r.Bottom - 2);
                Color signal = m.Ready ? m.High ? s.Primary : s.Secondary : s.Label;
                float nameH = Math.Min(32, r.Height * .32f);
                FittedLabel(g, m.Tag + "  /  " + m.Short, new RectangleF(x, r.Y, r.Width - 15, nameH),
                    20, s.Ink, "Consolas", FontStyle.Bold);
                Readout(g, m, RectangleF.FromLTRB(x, r.Y + nameH, r.Right - 8, r.Bottom - 18),
                    62, m.Ready ? s.Ink : s.Label, signal, Numeral);
                float pitch = (r.Width - 15) / 12;
                for (int j = 0; j < 12; j++)
                {
                    float xx = x + j * pitch;
                    bool loaded = m.Ready && j + .5f <= m.Level * 12;
                    Fill(g, new RectangleF(xx, r.Bottom - 11, pitch - 3, 9), loaded ? signal : s.Rule);
                    if (loaded) Line(g, s.Panel, 1, xx + 4, r.Bottom - 10, xx + 4, r.Bottom - 3);
                }
            }
        }
    }
}
