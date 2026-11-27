using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static PointF FoldBetween(PointF a, PointF b, float t)
        {
            return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }
        private static void FoldPavilion(Scene sc, RectangleF r)
        {
            Graphics g = sc.G; Skin s = sc.S;
            float w = r.Width, h = r.Height;
            float ox = r.X + w * .05f, oy = r.Y + h * .85f, span = w * .57f;
            float dx = w * .31f, dy = -h * .23f;
            Color paper = Hex(0xFFFBEF), earth = Hex(0xBF8763), shade = Hex(0x766755);
            PointF a = new PointF(ox - .018f * w, oy + .016f * h);
            PointF b = new PointF(ox + span + .04f * w, oy + .05f * h);
            PointF c = new PointF(b.X + dx + w * .045f, b.Y + dy);
            PointF d = new PointF(a.X + dx, a.Y + dy);
            Shape(g, Fade(shade, 24), a, b, new PointF(c.X + .02f * w, c.Y + .035f * h), d);
            Shape(g, s.Panel, a, b, c, d);
            Shape(g, Mix(s.Panel, shade, .29f), a, b, new PointF(b.X, b.Y + 7), new PointF(a.X, a.Y + 7));
            Shape(g, Mix(s.Panel, shade, .49f), b, c, new PointF(c.X, c.Y + 7), new PointF(b.X, b.Y + 7));

            const int ribs = 20;
            using (var edge = new Pen(Fade(shade, 144), .85f))
            using (var ridge = new Pen(Fade(paper, 205), 1.2f))
            {
                for (int i = ribs - 1; i >= 0; i--)
                {
                    float t = i / (float)(ribs - 1);
                    float which = t * (sc.Count - 1);
                    int k = (int)which;
                    Meter m = sc.M[k], n = sc.M[Math.Min(k + 1, sc.Count - 1)];
                    float level = (m.Ready ? m.Level : 0) * (1 - (which - k)) + (n.Ready ? n.Level : 0) * (which - k);
                    float drift = Pulse(sc.Phase, 1, t * .70f), arch = (float)Math.Sin(t * Math.PI);
                    float x = ox + t * dx, y = oy + t * dy;
                    float rise = h * (.36f + .22f * arch + .10f * level + .07f * drift);
                    float skew = .12f + .45f * t + .11f * drift;
                    var outer = new[] {
                        new PointF(x, y),
                        new PointF(x + span * (.06f + .035f * arch), y - rise * (.45f + .31f * t)),
                        new PointF(x + span * skew, y - rise),
                        new PointF(x + span * (.69f + .14f * t), y - rise * (.69f - .29f * t)),
                        new PointF(x + span, y + h * .027f)
                    };
                    var inner = new[] {
                        new PointF(x + span * .052f, y + h * .002f),
                        new PointF(outer[1].X + span * .042f, outer[1].Y + rise * .12f),
                        new PointF(outer[2].X + span * .018f, outer[2].Y + rise * (.22f + .10f * arch)),
                        new PointF(outer[3].X - span * .023f, outer[3].Y + rise * .16f),
                        new PointF(x + span * .943f, outer[4].Y - h * .001f)
                    };
                    float depth = dx / (ribs - 1) * .58f, up = dy / (ribs - 1) * .58f;
                    for (int face = 0; face < 4; face++)
                    {
                        PointF p = outer[face], q = outer[face + 1];
                        PointF backP = new PointF(p.X + depth, p.Y + up), backQ = new PointF(q.X + depth, q.Y + up);
                        Color side = face < 2 ? Mix(shade, s.Panel, .30f) : Mix(earth, s.Primary, .38f + .25f * t);
                        Shape(g, side, p, backP, backQ, q);
                        PointF u = inner[face], v = inner[face + 1];
                        Shape(g, Mix(shade, earth, .3f), u, new PointF(u.X + depth, u.Y + up),
                            new PointF(v.X + depth, v.Y + up), v);
                    }
                    for (int face = 0; face < 4; face++)
                    {
                        PointF p = outer[face], q = outer[face + 1], u = inner[face], v = inner[face + 1];
                        Color cut = face == 0 ? Mix(s.Secondary, paper, .58f) : face == 1 ? paper :
                            face == 2 ? Mix(s.Panel, earth, .15f + .14f * drift) : Mix(earth, s.Primary, .22f);
                        cut = Mix(cut, shade, .12f * t);
                        Shape(g, cut, p, q, v, u);
                        g.DrawLine(edge, q, v);
                        g.DrawLine(ridge, p, q);
                    }
                    if (i == 0)
                        for (int hatch = 1; hatch < 18; hatch++)
                        {
                            float u = hatch / 19f;
                            g.DrawLine(edge, FoldBetween(outer[3], outer[4], u),
                                FoldBetween(inner[3], inner[4], u + .027f));
                        }
                }
            }
            float axis = r.Bottom - 6;
            Line(g, s.Rule, 1, a.X, axis, c.X, axis);
            for (int i = 0; i <= 8; i++)
            {
                float x = a.X + (c.X - a.X) * i / 8;
                Line(g, i == 0 || i == 8 ? s.Primary : s.Rule, 1, x - 2, axis + 3, x + 2, axis - 3);
            }
        }

        private static void FoldLabelKey(Graphics g, Skin s, float x, float y)
        {
            Shape(g, s.Primary, new PointF(x, y + 22), new PointF(x + 12, y), new PointF(x + 21, y),
                new PointF(x + 9, y + 22));
            Shape(g, Mix(s.Primary, s.Panel, .37f), new PointF(x + 15, y + 22), new PointF(x + 27, y),
                new PointF(x + 36, y), new PointF(x + 24, y + 22));
        }
        private static void FoldEntry(Scene sc, Meter m, RectangleF r)
        {
            Graphics g = sc.G; Skin s = sc.S;
            float nameH = Math.Min(32, r.Height * .30f);
            Line(g, s.Rule, 1, r.X, r.Y + 2, r.Right, r.Y + 2);
            Fill(g, new RectangleF(r.X, r.Y, 18, 4), s.Primary);
            FittedLabel(g, m.Tag, new RectangleF(r.X, r.Y + 6, 24, nameH), 16, s.Primary, "Consolas", FontStyle.Bold);
            FittedLabel(g, m.Short, new RectangleF(r.X + 29, r.Y + 6, r.Width - 29, nameH), 17,
                s.Label, "Segoe UI", FontStyle.Bold);
            float bottom = r.Bottom - 7;
            FittedLabel(g, ReadingLabel(m), RectangleF.FromLTRB(r.X - 2, r.Y + nameH + 6, r.Right, bottom - 6),
                64, m.Ready ? s.Ink : s.Label, "Georgia,Cambria", FontStyle.Regular);
            Line(g, s.Rule, 1, r.X, bottom, r.Right, bottom);
            if (m.Ready)
            {
                float x = r.X + m.Level * (r.Width - 6) + 3;
                Shape(g, s.Primary, new PointF(x - 3, bottom - 3), new PointF(x + 3, bottom - 3), new PointF(x, bottom + 2));
            }
        }
        private static void Foldform(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S;
            float w = sc.W, h = sc.H, pad = sc.Tall ? 23 : 29;
            Fill(g, new RectangleF(0, 0, w, h), s.Background);
            float deck = sc.Tall ? (sc.Count > 6 ? h * .40f : h * .50f) : (sc.Count > 6 ? h * .55f : h * .66f);
            float titleW = sc.Tall ? w - 2 * pad : w * .27f;
            FoldLabelKey(g, s, pad, 24);
            FittedLabel(g, "STRUCTURE   /   EDITION 02", new RectangleF(pad + 48, 19, titleW - 48, 33),
                16, s.Primary, "Consolas", FontStyle.Bold);
            float titleH = sc.Tall ? 76 : 90;
            FittedLabel(g, sc.Title, new RectangleF(pad - 4, 53, titleW, titleH), 72, s.Ink,
                "Georgia,Cambria", FontStyle.Italic);
            float legendY = sc.Tall ? 136 : deck - 89;
            Line(g, s.Ink, 1.4f, pad, legendY, pad + titleW - 8, legendY);
            FittedLabel(g, "Pleated span", new RectangleF(pad - 1, legendY + 3, titleW, 36), 28, s.Ink,
                "Georgia,Cambria", FontStyle.Regular);
            FittedLabel(g, "SECTION A-A     /     FOLDED PLATE", new RectangleF(pad, legendY + 40, titleW, 25), 14,
                s.Label, "Consolas", FontStyle.Regular);
            RectangleF pavilion = sc.Tall ? RectangleF.FromLTRB(9, legendY + 77, w - 9, deck - 10) :
                RectangleF.FromLTRB(pad + titleW + 26, 10, w - pad + 6, deck - 14);
            FoldPavilion(sc, pavilion);
            Fill(g, new RectangleF(0, deck, w, h - deck), Mix(s.Background, s.Panel, .45f));
            Line(g, s.Ink, 1.6f, pad, deck, w - pad, deck);
            FittedLabel(g, "REGISTER  /  " + sc.Blocks, new RectangleF(pad, deck + 4, w - 2 * pad, 29), 15, s.Ink,
                "Consolas", FontStyle.Bold);
            float inset = deck + 40;
            if (sc.Count == 1)
            {
                bool stacked = sc.Tall;
                float split = stacked ? inset + (h - inset) * .45f : w * .42f;
                RectangleF entry = stacked ? RectangleF.FromLTRB(pad, inset, w - pad, split) :
                    RectangleF.FromLTRB(pad, inset, split - 28, h - 17);
                FoldEntry(sc, sc.M[0], entry);
                RectangleF plot = stacked ? RectangleF.FromLTRB(pad, split + 50, w - pad, h - 30) :
                    RectangleF.FromLTRB(split, inset + 27, w - pad, h - 27);
                FittedLabel(g, "MEASURED PROFILE  /  60 S", new RectangleF(plot.X, plot.Y - 28, plot.Width, 23),
                    14, s.Label, "Consolas", FontStyle.Regular);
                for (int i = 0; i < 3; i++) Line(g, s.Rule, 1, plot.X, plot.Y + plot.Height * i / 2,
                    plot.Right, plot.Y + plot.Height * i / 2);
                PointF head;
                Spark(g, sc.M[0], plot, s.Primary, 2.2f, Fade(s.Primary, 27), out head);
            }
            else
            {
                int columns = sc.Tall ? (sc.Count < 4 ? 1 : 2) : Math.Min(6, sc.Count);
                RectangleF[] entries = Cells(RectangleF.FromLTRB(pad, inset, w - pad, h - 15), sc.Count, columns, sc.Count > 6 ? 8 : 16);
                for (int i = 0; i < entries.Length; i++) FoldEntry(sc, sc.M[i], entries[i]);
            }
        }
    }
}
