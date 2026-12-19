using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string Flap = "Bahnschrift SemiBold Condensed,Bahnschrift Condensed,Arial Narrow,Consolas";

        // Split-flap board: a gate/sensor/reading row per block with trends, remarks and a ticker.
        private static void Departures(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            BoardHeader(sc);
            var ticker = new RectangleF(0, h - 34, w, 34);
            Fill(g, ticker, s.Primary);
            var text = new System.Text.StringBuilder();
            text.Append(sc.Title.ToUpperInvariant()).Append("   ///   ");
            foreach (Meter m in sc.M) text.Append(m.Short).Append(' ').Append(ReadingLabel(m)).Append("   ///   ");
            Marquee(g, RectangleF.Inflate(ticker, -4, 0), text.ToString(), 20, Hex(0x111111), Flap, FontStyle.Bold, p, 1);

            int n = sc.Count, slots = Math.Max(n, 6);
            const string blank = "          ";
            if (!sc.Tall)
            {
                float top = 98, room = h - 34 - 8 - top;
                float rowH = Math.Min(62, room / slots), cellH = rowH - 10, cellW = Math.Min(30, cellH * .68f);
                float x = 20, step = cellW + 3, gate = x, sensor = gate + 2 * step + 16, reading = sensor + 10 * step + 16;
                float trend = reading + 10 * step + 16, remarks = w - 20 - 160, trendW = remarks - 16 - trend;
                Write(g, "GATE", gate, 71, 16, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, "SENSOR", sensor, 71, 16, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, "READING", reading, 71, 16, s.Primary, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, "TREND", trend, 71, 16, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, "REMARKS", remarks, 71, 16, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                for (int i = 0; i < slots; i++)
                {
                    float y = top + i * rowH;
                    if (i % 2 == 1) Fill(g, new RectangleF(0, y - 4, w, rowH), Fade(Color.White, 6));
                    if (i >= n)
                    {
                        Flaps(g, s, "  ", gate, y, cellW, cellH, -1, 0);
                        Flaps(g, s, blank, sensor, y, cellW, cellH, -1, 0);
                        Flaps(g, s, blank, reading, y, cellW, cellH, -1, 0);
                        continue;
                    }
                    Meter m = sc.M[i];
                    int flip = Flip(p, i, 22);
                    float f = FlipProgress(p, i);
                    Flaps(g, s, m.Tag, gate, y, cellW, cellH, flip, f);
                    Flaps(g, s, Pad(m.Short, 10, false), sensor, y, cellW, cellH, flip - 2, f);
                    Flaps(g, s, Pad(ReadingLabel(m), 10, true), reading, y, cellW, cellH, flip - 12, f, true);
                    if (trendW > 40)
                    {
                        var plot = new RectangleF(trend, y + 6, trendW, cellH - 10);
                        using (var pen = new Pen(s.Rule) { DashStyle = DashStyle.Dot }) g.DrawLine(pen, plot.X, plot.Bottom, plot.Right, plot.Bottom);
                        PointF head;
                        if (Spark(g, m, plot, s.Primary, 2, Fade(s.Primary, 26), out head)) Dot(g, s.Primary, head.X, head.Y, 3.5f);
                    }
                    Remark(sc, m, remarks, y + cellH / 2, 160);
                }
                return;
            }

            float cardTop = 78, avail = h - 34 - 10 - cardTop;
            float cardH = Math.Min(176, (avail - (slots - 1) * 10) / slots);
            float cw = Math.Min(30, (w - 32 - 24 - 11 * 3 - 12) / 12), ch = Math.Min(44, (cardH - 52) / 2);
            for (int i = 0; i < slots; i++)
            {
                var card = new RectangleF(16, cardTop + i * (cardH + 10), w - 32, cardH);
                FillRound(g, card, 10, i < n ? s.Panel : Fade(s.Panel, 110));
                StrokeRound(g, card, 10, s.Rule, 1);
                if (ch < 16) continue;
                float x = card.X + 12, y = card.Y + 10, step = cw + 3;
                if (i >= n)
                {
                    Flaps(g, s, "  ", x, y, cw, ch, -1, 0);
                    Flaps(g, s, blank, x + 2 * step + 12, y, cw, ch, -1, 0);
                    Flaps(g, s, blank, x, y + ch + 8, cw, ch, -1, 0);
                    continue;
                }
                Meter m = sc.M[i];
                int flip = Flip(p, i, 22);
                float f = FlipProgress(p, i);
                Flaps(g, s, m.Tag, x, y, cw, ch, flip, f);
                Flaps(g, s, Pad(m.Short, 10, false), x + 2 * step + 12, y, cw, ch, flip - 2, f);
                Flaps(g, s, Pad(ReadingLabel(m), 10, true), x, y + ch + 8, cw, ch, flip - 12, f, true);
                float rx = x + 10 * step + 12;
                Remark(sc, m, rx, y + ch + 8 + ch / 2, card.Right - 12 - rx);
                var plot = RectangleF.FromLTRB(card.X + 14, y + 2 * ch + 22, card.Right - 14, card.Bottom - 10);
                if (plot.Height >= 10)
                {
                    PointF head;
                    if (Spark(g, m, plot, s.Primary, 2, Fade(s.Primary, 26), out head)) Dot(g, s.Primary, head.X, head.Y, 3.5f);
                }
            }
        }

        private static void BoardHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            var ink = Hex(0x111111);
            Fill(g, new RectangleF(0, 0, w, 64), s.Primary);
            FillRound(g, new RectangleF(14, 10, 44, 44), 8, ink);
            using (var brush = new SolidBrush(s.Primary))
                g.FillPolygon(brush, new[] { new PointF(24, 44), new PointF(46, 22), new PointF(36, 22), new PointF(36, 17), new PointF(51, 17),
                    new PointF(51, 32), new PointF(46, 32), new PointF(46, 26), new PointF(28, 48) });
            float clockW = sc.Tall ? 130 : 190;
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, Flap, FontStyle.Regular, 36, 14, w - 74 - clockW - 16);
            Write(g, title, 70, 32 - size * .46f, size, ink, Flap, FontStyle.Regular, StringAlignment.Near);
            Write(g, "LOCAL TIME", w - 18, 8, 11, Fade(ink, 190), "Consolas", FontStyle.Bold, StringAlignment.Far);
            Write(g, sc.Clock, w - 16, 20, sc.Tall ? 28 : 34, ink, Flap, FontStyle.Regular, StringAlignment.Far);
        }

        // Each row flips one cell at a time, twelve flips per cycle, staggered so rows never flip in unison.
        private static int Flip(float phase, int row, int cells)
        {
            int index = (int)(Loop(phase, 1, row * .13f) * 12);
            return (index * 7 + row * 3) % cells;
        }
        private static float FlipProgress(float phase, int row)
        {
            float u = Loop(phase, 1, row * .13f) * 12;
            return u - (float)Math.Floor(u);
        }

        private static string Pad(string text, int cells, bool right)
        {
            if (right && text.Length > cells) text = text.Replace(" ", "").Replace(",", "");
            if (!right && text.Length > cells) text = text.Substring(0, cells);
            return right ? text.PadLeft(cells) : text.PadRight(cells);
        }

        private static void Flaps(Graphics g, Skin s, string text, float x, float y, float cw, float ch, int flipping, float f, bool reading = false)
        {
            if (text.Length > 10) cw = (cw + 3) * 10 / text.Length - 3;
            for (int i = 0; i < text.Length; i++)
            {
                var cell = new RectangleF(x + i * (cw + 3), y, cw, ch);
                using (var brush = new LinearGradientBrush(RectangleF.Inflate(cell, 0, 1), Hex(0x2A2A2A), Hex(0x161616), LinearGradientMode.Vertical))
                using (var path = Rounded(cell, 3)) g.FillPath(brush, path);
                if (text[i] != ' ')
                    Center(g, text[i].ToString(), new RectangleF(cell.X - 4, cell.Y, cell.Width + 8, cell.Height), Math.Min(ch * .79f, cw * 1.26f),
                        reading ? s.Primary : s.Ink, Flap, FontStyle.Bold);
                float mid = cell.Y + ch / 2;
                Line(g, Hex(0x050505), 1.6f, cell.X, mid, cell.Right, mid);
                Fill(g, new RectangleF(cell.X - 1, mid - 3, 2, 6), Hex(0x3A3A3A));
                Fill(g, new RectangleF(cell.Right - 1, mid - 3, 2, 6), Hex(0x3A3A3A));
                if (i != flipping) continue;
                float k = Math.Abs(1 - 2 * f), half = ch / 2 * k;
                RectangleF leaf = f < .5f ? new RectangleF(cell.X, mid - half, cw, half) : new RectangleF(cell.X, mid, cw, half);
                if (leaf.Height < 1) continue;
                Fill(g, leaf, Fade(Hex(0x262626), (int)(65 + 55 * (1 - k))));
                float edge = f < .5f ? leaf.Y : leaf.Bottom;
                Line(g, Fade(Color.White, 70), 1, leaf.X, edge, leaf.Right, edge);
            }
        }

        private static void Remark(Scene sc, Meter m, float x, float cy, float width)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            string text;
            Color color;
            int alpha = 255;
            if (m.Stale) { text = "DELAYED"; color = s.Primary; }
            else if (m.High) { text = "BUSY"; color = Hex(0xFFB020); }
            else if (m.Ready) { text = "ON TIME"; color = s.Secondary; }
            else if (m.Warming) { text = "BOARDING"; color = s.Primary; alpha = Pulse(sc.Phase, 6, 0) > .5f ? 255 : 190; }
            else { text = "CANCELLED"; color = Hex(0xFF3B30); }
            Dot(g, Fade(color, alpha), x + 6, cy, 5);
            FittedLabel(g, text, new RectangleF(x + 18, cy - 19, width - 18, 38), 26, Fade(color, alpha), Flap, FontStyle.Bold);
        }
    }
}
