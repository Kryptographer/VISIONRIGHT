using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static RectangleF EditorialHeader(Scene sc, string name, string family, Color ink, Color mark)
        {
            Graphics g = sc.G;
            float w = sc.W - 40, right = sc.W - 20, clock = sc.Tall ? 119 : 180;
            FittedLabel(g, name, new RectangleF(20, 8, w - clock, 24), 18, mark, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(18, 33, w - clock - 10, 48), 41, ink, family, FontStyle.Regular);
            FittedLabel(g, sc.Clock, new RectangleF(right - clock, 36, clock, 42), 25, ink,
                "Consolas", FontStyle.Regular, StringAlignment.Far);
            Line(g, sc.S.Rule, 1, 20, 87, right, 87);
            float x = sc.Animated ? 20 + (w - 44) * Pulse(sc.Phase, 1, 0) : 20;
            Line(g, mark, 3, x, 87, x + 44, 87);
            return new RectangleF(20, 103, w, sc.H - 123);
        }

        private static Color EditorialSignal(Skin s, Meter m)
        {
            return !m.Ready ? s.Label : m.High || m.Stale ? s.Secondary : s.Primary;
        }

        private static void EditorialIndex(Scene sc, RectangleF area, int columns, Color ink, Color label, Color signal, bool numbered)
        {
            if (sc.Count < 2) return;
            RectangleF[] cells = Cells(area, sc.Count - 1, columns, 8);
            for (int i = 0; i < cells.Length; i++)
            {
                Meter m = sc.M[i + 1];
                RectangleF r = cells[i];
                Line(sc.G, sc.S.Rule, 1, r.X, r.Y, r.Right, r.Y);
                float labelH = Math.Min(25, r.Height * .33f);
                string name = numbered ? m.Tag + "  " + m.Short : m.Short;
                bool alert = m.Ready && (m.High || m.Stale);
                float badge = alert ? Math.Min(70, r.Width * .31f) : 0;
                FittedLabel(sc.G, name, new RectangleF(r.X + 3, r.Y + 2, r.Width - badge - 6, labelH),
                    20, label, "Consolas", FontStyle.Bold);
                if (alert)
                    FittedLabel(sc.G, m.State, new RectangleF(r.Right - badge, r.Y + 2, badge - 3, labelH),
                        16, signal, "Consolas", FontStyle.Bold, StringAlignment.Far);
                Readout(sc.G, m, new RectangleF(r.X + 1, r.Y + labelH + 2, r.Width - 5, r.Height - labelH - 5),
                    67, m.Ready ? ink : label, label, Numeral, StringAlignment.Near);
            }
        }

        private static void EditorialLead(Scene sc, RectangleF r, string family, Color ink, Color label, Color signal, float size)
        {
            Meter m = sc.M[0];
            FittedLabel(sc.G, m.Name, new RectangleF(r.X, r.Y, r.Width, 32), 27, label, "Consolas", FontStyle.Bold);
            Readout(sc.G, m, RectangleF.FromLTRB(r.X - 3, r.Y + 34, r.Right, r.Bottom - 49), size, ink, label,
                family, StringAlignment.Near, FontStyle.Regular);
            FittedLabel(sc.G, m.Ready ? m.State : m.Detail, new RectangleF(r.X, r.Bottom - 28, r.Width, 26),
                21, signal, "Consolas", FontStyle.Bold);
        }

        private static void LimeSector(Scene sc)
        {
            Skin s = sc.S;
            Graphics g = sc.G;
            RectangleF a = EditorialHeader(sc, "LIME SECTOR  /  SESSION BOARD", Heavy, s.Ink, s.Primary);
            float edge = sc.Count == 1 ? a.Bottom : a.Y + a.Height * (sc.Tall ? .52f : .70f);
            var board = RectangleF.FromLTRB(a.Left, a.Top, a.Right, edge - 8);
            float mid = board.X + board.Width * .53f;
            PointF[] outline = { new PointF(board.X, board.Y), new PointF(board.Right, board.Y),
                new PointF(board.Right, board.Bottom), new PointF(mid + 22, board.Bottom),
                new PointF(mid, board.Bottom - 22), new PointF(board.X, board.Bottom - 22) };
            using (var fill = new SolidBrush(s.Panel))
            using (var rule = new Pen(s.Rule))
            {
                g.FillPolygon(fill, outline);
                g.DrawPolygon(rule, outline);
            }
            Meter lead = sc.M[0];
            Color accent = EditorialSignal(s, lead);
            Line(g, accent, 4, board.X + 1, board.Y + 1, board.X + 1, board.Bottom - 22);
            var hero = RectangleF.FromLTRB(board.X + 19, board.Y + 12,
                sc.Tall ? board.Right - 18 : mid - 14, sc.Tall ? board.Y + board.Height * .59f : board.Bottom - 30);
            var plot = sc.Tall ? RectangleF.FromLTRB(hero.X + 3, hero.Bottom + 20, hero.Right, board.Bottom - 45) :
                RectangleF.FromLTRB(mid + 20, board.Y + 28, board.Right - 25, board.Bottom - 46);
            EditorialLead(sc, hero, Heavy, s.Ink, s.Label, accent, 197);
            using (var contour = new Pen(Fade(s.Rule, 150)))
            {
                for (int row = 0; row < 6; row++)
                {
                    var trace = new PointF[33];
                    for (int i = 0; i < trace.Length; i++)
                    {
                        float t = (float)i / (trace.Length - 1);
                        trace[i] = new PointF(plot.X + t * plot.Width, plot.Y + plot.Height *
                            (.12f + row * .14f + .065f * (float)Math.Sin(t * 11 + row * .38)));
                    }
                    g.DrawLines(contour, trace);
                }
            }
            EditorialPlot(sc, plot, accent, 3);
            FittedLabel(g, MeterNote(sc, 0), new RectangleF(mid + 24, board.Bottom - 29, board.Right - mid - 41, 23),
                17, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            EditorialIndex(sc, RectangleF.FromLTRB(a.Left, edge + 4, a.Right, a.Bottom),
                sc.Tall ? 2 : Math.Min(6, sc.Count - 1), s.Ink, s.Label, s.Secondary, true);
        }

        private static void CutSlate(Scene sc)
        {
            Skin s = sc.S;
            Graphics g = sc.G;
            RectangleF a = EditorialHeader(sc, "CUT SLATE  /  CURRENT TAKE", Heavy, s.Ink, s.Primary);
            var shot = new RectangleF(a.X, a.Y, sc.Tall ? a.Width : a.Width * .49f,
                sc.Tall ? a.Height * (sc.Count == 1 ? .46f : .30f) : a.Height);
            FillRound(g, shot, 13, s.Panel);
            var plot = RectangleF.Inflate(shot, -18, -56);
            float horizon = plot.Bottom + 10;
            for (int i = 0; i < 13; i++)
            {
                float t = i / 12f;
                Line(g, Fade(s.Primary, 65), 1, plot.X + plot.Width * (.25f + t * .5f), plot.Y,
                    plot.X + t * plot.Width, horizon);
            }
            EditorialPlot(sc, plot, s.Primary, 5);
            FittedLabel(g, IsLive(sc.Codes[0]) ? "LIVE READING" : "FRAME / LAST 60 S",
                new RectangleF(shot.X + 16, shot.Bottom - 38, shot.Width * .53f - 16, 30), 18, s.Ink, "Consolas", FontStyle.Regular);
            FittedLabel(g, "on record", new RectangleF(shot.X + shot.Width * .55f, shot.Bottom - 46, shot.Width * .45f - 16, 39),
                36, s.Primary, "Segoe Script", FontStyle.Italic, StringAlignment.Far);
            var type = sc.Tall ? RectangleF.FromLTRB(a.Left, shot.Bottom + 13, a.Right, a.Bottom) :
                RectangleF.FromLTRB(shot.Right + 31, a.Top, a.Right, a.Bottom);
            float foot = sc.Count == 1 ? type.Bottom : type.Y + type.Height * (sc.Tall ? .55f : .62f);
            EditorialLead(sc, RectangleF.FromLTRB(type.Left, type.Top, type.Right, foot - 7), Heavy,
                s.Ink, s.Label, s.Primary, 175);
            EditorialIndex(sc, RectangleF.FromLTRB(type.Left, foot + 3, type.Right, type.Bottom),
                sc.Tall ? 2 : 3, s.Ink, s.Label, s.Secondary, false);
        }

        private static void NightEtching(Scene sc)
        {
            Skin s = sc.S;
            Graphics g = sc.G;
            RectangleF a = EditorialHeader(sc, "NIGHT ETCHING  /  OBSERVATION PLATE", "Georgia", s.Panel, s.Secondary);
            Fill(g, a, s.Panel);
            RectangleF paper = RectangleF.Inflate(a, -12, -10);
            using (var rule = new Pen(s.Rule)) Box(g, rule, paper);
            RectangleF inside = RectangleF.Inflate(paper, -14, -10);
            float bottom = sc.Count == 1 ? inside.Bottom : inside.Y + inside.Height * (sc.Tall ? .64f : .68f);
            RectangleF plate = sc.Tall ? RectangleF.FromLTRB(inside.X, inside.Y + (bottom - inside.Y) * .48f, inside.Right, bottom - 10) :
                RectangleF.FromLTRB(inside.X + inside.Width * .56f, inside.Y, inside.Right, bottom - 12);
            Line(g, s.Rule, 1, plate.X, plate.Bottom, plate.Right, plate.Bottom);
            var print = RectangleF.Inflate(plate, -8, -12);
            using (var texture = new HatchBrush(HatchStyle.ForwardDiagonal, Fade(s.Rule, 55), s.Panel))
                g.FillRectangle(texture, print);
            EditorialPlot(sc, RectangleF.Inflate(print, -7, -10), s.Primary, 4);
            var lead = sc.Tall ? RectangleF.FromLTRB(inside.X, inside.Y, inside.Right, plate.Top - 8) :
                RectangleF.FromLTRB(inside.X, inside.Y, plate.X - 22, plate.Bottom);
            EditorialLead(sc, lead, "Georgia", s.Ink, s.Label, s.Primary, 166);
            EditorialIndex(sc, RectangleF.FromLTRB(inside.Left, bottom + 4, inside.Right, inside.Bottom),
                sc.Tall ? 2 : Math.Min(6, sc.Count - 1), s.Ink, s.Label, s.Primary, true);
        }

        private static void SignalRegister(Scene sc)
        {
            Skin s = sc.S;
            Graphics g = sc.G;
            RectangleF a = EditorialHeader(sc, "SIGNAL REGISTER  /  CHANNEL 01", Semibold, s.Ink, s.Primary);
            bool others = sc.Count > 1;
            var main = new RectangleF(a.X + 15, a.Y + 8, sc.Tall || !others ? a.Width - 30 : a.Width * .63f - 15,
                sc.Tall && others ? a.Height * .58f : a.Height - 16);
            var frame = RectangleF.Inflate(main, 15, 8);
            using (var pen = new Pen(s.Rule, 2))
            {
                foreach (float x in new[] { frame.Left, frame.Right })
                    foreach (float y in new[] { frame.Top, frame.Bottom })
                    {
                        g.DrawLine(pen, x, y, x + (x == frame.Left ? 19 : -19), y);
                        g.DrawLine(pen, x, y, x, y + (y == frame.Top ? 19 : -19));
                    }
            }
            Meter m = sc.M[0];
            Color signal = EditorialSignal(s, m);
            EditorialLead(sc, new RectangleF(main.X, main.Y, main.Width, main.Height * .68f),
                Semibold, m.Ready ? signal : s.Ink, s.Label, signal, 235);
            const int ticks = 46;
            float step = main.Width / ticks;
            for (int i = 0; i < ticks; i++)
            {
                bool major = i % 5 == 0;
                float x = main.X + i * step;
                Fill(g, new RectangleF(x, main.Bottom - 52, step * .56f, major ? 25 : 15),
                    m.Ready && (i + 1f) / ticks <= m.Level ? signal : s.Rule);
            }
            FittedLabel(g, m.Ready ? "SCALE  /  " + m.Scale : "NO CURRENT SAMPLE",
                new RectangleF(main.X, main.Bottom - 21, main.Width, 20), 18, s.Label, "Consolas", FontStyle.Regular);
            if (others)
                EditorialIndex(sc, sc.Tall ? RectangleF.FromLTRB(a.X, frame.Bottom + 18, a.Right, a.Bottom) :
                    RectangleF.FromLTRB(frame.Right + 22, a.Y, a.Right, a.Bottom), 2, s.Ink, s.Label, s.Secondary, true);
        }

        private static void EditorialPlot(Scene sc, RectangleF plot, Color tone, float weight)
        {
            Meter m = sc.M[0];
            PointF head;
            if (Spark(sc.G, m, plot, tone, weight, Fade(tone, 30), out head))
            {
                if (m.Ready) Dot(sc.G, tone, head.X, head.Y, weight + 2);
            }
            else if (m.Ready && IsLive(sc.Codes[0]))
            {
                float y = plot.Top + plot.Height * .5f;
                Line(sc.G, sc.S.Rule, 1, plot.X, y, plot.Right, y);
                float x = plot.X + plot.Width * m.Level;
                Line(sc.G, tone, weight, plot.X, y, x, y);
                Dot(sc.G, tone, x, y, weight + 2);
            }
        }
    }
}
