using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Five address lines per row; the odd-numbered columns sit half a lens lower on the carrier.
        private static readonly byte[,] RailLamps = {
            { 14,17,19,21,25,17,14 }, { 4,12,4,4,4,4,14 }, { 14,17,1,6,8,16,31 },
            { 30,1,1,14,1,1,30 }, { 2,6,10,18,31,2,2 }, { 31,16,16,30,1,1,30 },
            { 6,8,16,30,17,17,14 }, { 31,1,2,4,8,8,8 }, { 14,17,17,14,17,17,14 },
            { 14,17,17,15,1,2,12 }
        };

        private static void ClockDiodeRail(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, left = 20;
            float titleW = sc.Tall ? w - 40 : w * .56f;
            var plate = new RectangleF(left, 17, titleW, sc.Tall ? 84 : 68);
            using (var tag = Chamfer(plate, 12))
            using (var fill = new SolidBrush(s.Primary)) g.FillPath(fill, tag);
            Tracked(g, "OPTICAL ADDRESS    /    03", plate.X + 12, plate.Y + 6, 11, s.Background, FieldMono,
                FontStyle.Bold, 1.4f, StringAlignment.Near);
            FittedLabel(g, sc.Title, new RectangleF(plate.X + 9, plate.Y + 22, titleW - 25, plate.Height - 25),
                40, s.Background, FieldGrot, FontStyle.Regular);
            float dx = sc.Tall ? left : plate.Right + 24, dy = sc.Tall ? plate.Bottom + 9 : plate.Top + 4;
            float dw = w - dx - left;
            FittedLabel(g, sc.Time.ToString(sc.Tall ? "ddd  /  dd MMM yyyy" : "dddd  /  dd MMM yyyy", Inv).ToUpperInvariant(),
                new RectangleF(dx, dy, dw, 26), 17, s.Secondary, FieldMono, FontStyle.Bold, sc.Tall ? StringAlignment.Near : StringAlignment.Far);
            if (!sc.Tall) FittedLabel(g, "LOCAL OSCILLATOR     /     24 H", new RectangleF(dx, dy + 29, dw, 22), 13,
                s.Label, FieldMono, FontStyle.Regular, StringAlignment.Far);

            float start = sc.Tall ? dy + 43 : plate.Bottom + 23;
            float artH = sc.Tall ? Math.Min(h * .47f, 600) : h * .49f;
            float low = start + artH, gap = sc.Tall ? 15 : 30;
            float bh = sc.Tall ? (artH - 2 * gap) / 3 : artH - 39;
            float bw = sc.Tall ? w - 116 : (w - left * 2 - 2 * gap) / 3;
            string str = sc.Time.ToString("HHmmss", Inv);
            for (int i = 0; i < 3; i++)
            {
                float x = sc.Tall ? left + 37 + i * 19 : left + i * (bw + gap);
                float y = sc.Tall ? start + i * (bh + gap) : start + i * 19;
                var board = new RectangleF(x, y, bw, bh);
                using (var trace = new Pen(s.Rule, 1.3f))
                    for (int j = 0; j < 3; j++)
                    {
                        if (sc.Tall)
                        {
                            float bx = left + 4 + j * 7, by = y + bh * .40f + j * 9;
                            g.DrawLines(trace, new[] {new PointF(bx, start - 8), new PointF(bx, by - 10),
                                new PointF(bx + 10, by), new PointF(x, by)});
                        }
                        else if (i < 2)
                        {
                            float yy = y + bh - 37 + j * 6;
                            g.DrawLines(trace, new[] {new PointF(board.Right - 2, yy), new PointF(board.Right + 8, yy),
                                new PointF(board.Right + 21, yy + 13), new PointF(board.Right + gap, yy + 13)});
                        }
                    }
                DiodeBoard(sc, board, str, i);
                if (!sc.Tall && i < 2)
                {
                    float nx = board.Right + gap / 2, cy = y + bh * .51f;
                    Dot(g, s.Secondary, nx, cy - 9, 3.4f);
                    Dot(g, s.Secondary, nx, cy + 9, 3.4f);
                }
            }
            float railY = low + 10, span = w - left * 2;
            Line(g, s.Rule, 1, left, railY, w - left, railY);
            for (int i = 0; i < 60; i++)
            {
                float x = left + span * i / 59;
                Color lit = i == sc.Time.Second ? s.Ink : i < sc.Time.Second ? s.Primary : s.Rule;
                Line(g, lit, 3, x, railY, x, railY + (i % 5 == 0 ? 10 : 6));
            }
            float scan = left + (span - 25) * ClockShuttle(sc.Phase);
            Fill(g, new RectangleF(scan, railY - 2, 25, 4), s.Primary);
            float my = railY + 13;
            FittedLabel(g, "INPUT LINES", new RectangleF(left, my, span / 2, 23), 15,
                s.Label, FieldMono, FontStyle.Bold);
            FittedLabel(g, sc.Blocks, new RectangleF(w / 2, my, span / 2, 23), 13,
                s.Secondary, FieldMono, FontStyle.Regular, StringAlignment.Far);
            my += 26;
            FieldReadings(sc, new RectangleF(left, my, span, h - my - 16), sc.Tall ? 2 : 6);
        }

        private static void DiodeBoard(Scene sc, RectangleF r, string text, int bank)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            using (var board = Chamfer(r, 18))
            using (var solder = new SolidBrush(s.Panel))
            using (var edge = new Pen(s.Rule, 1.4f))
            {
                g.FillPath(solder, board);
                g.DrawPath(edge, board);
            }
            string name = bank == 0 ? "HOUR" : bank == 1 ? "MIN" : "SEC";
            float lip = r.X + 15;
            Write(g, "0" + (bank + 1).ToString(Inv) + " / " + name, lip + 5, r.Y + 2, 16, s.Ink, FieldMono, FontStyle.Bold, StringAlignment.Near);
            for (int i = 0; i < 6; i++)
                Fill(g, new RectangleF(r.Right - 61 + i * 7, r.Y + 5, 3, 9), i == bank ? s.Primary : s.Rule);
            float pitch = Math.Min((r.Width - 44) / 13f, (r.Height - 37) / 7.6f);
            float xx = r.X + (r.Width - pitch * 10.6f) / 2, yy = r.Y + (r.Height - pitch * 6.28f) / 2 + 5;
            Color signal = bank == 2 ? s.Primary : s.Secondary;
            using (var socket = new SolidBrush(Mix(s.Panel, s.Rule, .58f)))
            using (var unlit = new SolidBrush(Mix(s.Background, s.Panel, .36f)))
            using (var ring = new SolidBrush(Mix(signal, s.Panel, .35f)))
            using (var lens = new SolidBrush(signal))
            using (var glint = new SolidBrush(Mix(signal, s.Ink, .56f)))
            {
                for (int k = 0; k < 2; k++)
                {
                    int digit = text[2 * bank + k] - '0';
                    for (int row = 0; row < 7; row++)
                        for (int col = 0; col < 5; col++)
                        {
                            float cx = xx + (k * 6.6f + col) * pitch;
                            float cy = yy + (row + (col % 2) * .28f) * pitch;
                            bool lit = (RailLamps[digit, row] & (16 >> col)) != 0;
                            float a = pitch * .455f, b = pitch * .38f;
                            g.FillEllipse(lit ? ring : socket, cx - a, cy - a, 2 * a, 2 * a);
                            g.FillEllipse(lit ? lens : unlit, cx - b, cy - b, 2 * b, 2 * b);
                            if (lit) g.FillEllipse(glint, cx - b * .54f, cy - b * .65f, b * .82f, b * .49f);
                        }
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? r.X + 8 : r.Right - 8, y = i == 0 ? r.Bottom - 11 : r.Y + 14;
                Dot(g, s.Rule, x, y, 3.2f); Dot(g, s.Background, x, y, 1.5f);
            }
        }
    }
}
