using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Optical-reader dies: an asymmetric shoulder, a straight foot and a square witness in zero.
        private static readonly PointF[][] EpochDigits = {
            GaugePoints(5,1, 15,1, 18,4, 18,25, 13,30, 3,30, 1,28, 1,6, 5,1),
            GaugePoints(2,7, 9,1, 12,1, 12,30, 4,30, 18,30),
            GaugePoints(1,7, 1,5, 5,1, 15,1, 18,4, 18,10, 15,14, 4,21, 1,25, 1,30, 18,30),
            GaugePoints(1,1, 18,1, 18,5, 9,13, 14,13, 18,17, 18,25, 13,30, 1,30),
            GaugePoints(15,30, 15,1, 12,1, 1,18, 1,21, 19,21),
            GaugePoints(18,1, 2,1, 2,14, 13,14, 18,19, 18,25, 13,30, 3,30, 1,28),
            GaugePoints(15,1, 10,1, 1,12, 1,27, 4,30, 13,30, 18,25, 18,18, 14,14, 6,14, 1,18),
            GaugePoints(1,6, 1,1, 18,1, 18,6, 8,22, 8,30),
            GaugePoints(5,1, 15,1, 18,4, 18,10, 13,15, 5,15, 1,19, 1,27, 4,30, 13,30, 18,25, 18,20, 13,15, 5,15, 1,11, 1,5, 5,1),
            GaugePoints(4,30, 10,30, 18,19, 18,4, 15,1, 5,1, 1,5, 1,12, 5,16, 13,16, 18,12)
        };

        private static void ClockEpochTile(Scene sc)
        {
            Skin s = sc.S;
            Graphics g = sc.G;
            float w = sc.W, h = sc.H, margin = sc.Tall ? 13 : 17;
            var r = new RectangleF(margin, 13, w - margin * 2 - 3, h - 29);
            float clip = Math.Min(37, r.Width * .07f), seam = sc.Tall ? r.Y + r.Height * .525f : r.X + r.Width * .637f;
            using (var card = new GraphicsPath(FillMode.Alternate))
            using (var paper = new SolidBrush(s.Panel))
            using (var shadow = new SolidBrush(Mix(s.Background, Color.Black, .35f)))
            {
                card.AddPolygon(new[] { new PointF(r.X, r.Y), new PointF(r.Right - clip, r.Y), new PointF(r.Right, r.Y + clip),
                    new PointF(r.Right, r.Bottom), new PointF(r.X, r.Bottom) });
                for (float y = r.Y + 17; y < r.Bottom - 9; y += 24)
                    card.AddEllipse(r.X + 8, y - 3.5f, 7, 7);
                var drop = g.Save();
                g.TranslateTransform(3, 5);
                g.FillPath(shadow, card);
                g.Restore(drop);
                g.FillPath(paper, card);
                var stock = g.Save();
                try
                {
                    g.SetClip(card, CombineMode.Intersect);
                    RectangleF stub = sc.Tall ? new RectangleF(r.X, seam, r.Width, r.Bottom - seam) : new RectangleF(seam, r.Y, r.Right - seam, r.Height);
                    Fill(g, stub, Fade(s.Secondary, 12));
                    using (var fiber = new Pen(Fade(s.Label, 27), .7f))
                        for (int i = 0; i < 145; i++)
                        {
                            float xx = r.X + r.Width * Hash(i, 0, 57), yy = r.Y + r.Height * Hash(i, 1, 57);
                            g.DrawLine(fiber, xx, yy, xx + 2 + Hash(i, 2, 57) * 4, yy + (i % 3 - 1));
                        }
                }
                finally { g.Restore(stock); }
            }
            float left = r.X + 33, right = r.Right - 19, cy = r.Y + 17;
            Line(g, s.Rule, 1, left - 12, r.Y, left - 12, r.Bottom);
            float mw = sc.Tall ? right - left : seam - left - 17;
            Fill(g, new RectangleF(left, cy, 49, 18), s.Secondary);
            Center(g, "E / 04", new RectangleF(left, cy, 49, 18), 11, s.Panel, FieldMono, FontStyle.Bold);
            Tracked(g, "CHRONOMETRY RECORD", left + 58, cy + 1, 12, s.Secondary, FieldNarrow, FontStyle.Bold, 1.7f, StringAlignment.Near);
            float titleH = sc.Tall ? 65 : 56;
            FittedLabel(g, sc.Title, new RectangleF(left - 2, cy + 24, mw, titleH), 43, s.Ink, FieldNarrow, FontStyle.Bold);
            float timeY = cy + 24 + titleH + 10;
            Line(g, s.Ink, 2, left, timeY, left + mw, timeY);
            Write(g, "01  /  LOCAL TIME", left, timeY + 5, 12, s.Label, FieldMono, FontStyle.Bold, StringAlignment.Near);
            float timeH = sc.Tall ? Math.Min(127, h * .11f) : 114;
            EpochTime(g, sc.Time.ToString("HH:mm:ss", Inv), new RectangleF(left + 3, timeY + 23, mw - 6, timeH), s);
            float dateY = timeY + 30 + timeH;
            Line(g, s.Rule, 1, left, dateY, left + mw, dateY);
            FittedLabel(g, sc.Time.ToString("ddd, dd MMM yyyy", Inv).ToUpperInvariant(),
                new RectangleF(left, dateY + 3, mw * .71f, 31), 19, s.Ink, FieldMono, FontStyle.Bold);
            FittedLabel(g, "DAY " + sc.Time.DayOfYear.ToString("000", Inv), new RectangleF(left + mw * .71f, dateY + 3, mw * .29f, 31),
                16, s.Primary, FieldMono, FontStyle.Bold, StringAlignment.Far);
            float punchesY = dateY + 44, punchBottom = sc.Tall ? seam - 81 : r.Bottom - 14;
            float pw = sc.Tall ? mw : mw * .57f;
            EpochPunches(sc, new RectangleF(left, punchesY, pw, punchBottom - punchesY));
            float ux = sc.Tall ? left : left + pw + 18, uy = sc.Tall ? punchBottom + 10 : punchesY;
            float uw = sc.Tall ? mw : mw - pw - 18;
            Line(g, s.Rule, 1, ux, uy, ux + uw, uy);
            FittedLabel(g, "03  /  UNIX SECONDS", new RectangleF(ux, uy + 1, uw, 25), 13,
                s.Label, FieldMono, FontStyle.Bold);
            long unix = sc.Time.ToUniversalTime().Ticks / TimeSpan.TicksPerSecond - 62135596800L;
            FittedLabel(g, unix.ToString(Inv), new RectangleF(ux, uy + 24, uw, sc.Tall ? 37 : 46),
                31, s.Secondary, FieldMono, FontStyle.Bold);

            float mx = sc.Tall ? left : seam + 19, my = sc.Tall ? seam + 19 : r.Y + 17;
            using (var perforation = new Pen(s.Label, 1) { DashPattern = new[] { 4f, 4f } })
            {
                if (sc.Tall) g.DrawLine(perforation, r.X + 2, seam, r.Right - 2, seam);
                else g.DrawLine(perforation, seam, r.Y + 2, seam, r.Bottom - 2);
            }
            if (sc.Tall)
            {
                Dot(g, s.Background, r.X, seam, 5); Dot(g, s.Background, r.Right, seam, 5);
            }
            else
            {
                Dot(g, s.Background, seam, r.Y, 5); Dot(g, s.Background, seam, r.Bottom, 5);
            }
            float aw = right - mx;
            FittedLabel(g, "INSTRUMENT STUB", new RectangleF(mx, my + 1, aw - 71, 32), 20, s.Ink, FieldNarrow, FontStyle.Bold);
            FittedLabel(g, "N: " + sc.Count.ToString("00", Inv), new RectangleF(right - 69, my + 1, 57, 32), 15,
                s.Primary, FieldMono, FontStyle.Bold, StringAlignment.Far);
            EpochStub(sc, new RectangleF(mx, my + 44, aw, r.Bottom - my - 64));
        }

        private static void EpochTime(Graphics g, string str, RectangleF r, Skin s)
        {
            const float units = 156;
            float scale = Math.Min(r.Width / units, r.Height / 35);
            float y = r.Y + (r.Height - 31 * scale) / 2;
            var state = g.Save();
            try
            {
                g.TranslateTransform(r.X + 1.8f * scale, y); g.ScaleTransform(scale, scale);
                using (var die = new Pen(s.Ink, 2.95f) { LineJoin = LineJoin.Bevel, StartCap = LineCap.Square, EndCap = LineCap.Square })
                    foreach (char c in str)
                    {
                        if (c == ':')
                        {
                            Fill(g, new RectangleF(1, 9, 3.1f, 3.1f), s.Primary);
                            Fill(g, new RectangleF(1, 21, 3.1f, 3.1f), s.Primary);
                            g.TranslateTransform(8, 0);
                        }
                        else
                        {
                            g.DrawLines(die, EpochDigits[c - '0']);
                            if (c == '0') Fill(g, new RectangleF(8, 14.2f, 2.7f, 2.7f), s.Ink);
                            g.TranslateTransform(23.5f, 0);
                        }
                    }
            }
            finally { g.Restore(state); }
        }

        private static void EpochPunches(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Height < 45) return;
            Line(g, s.Rule, 1, r.X, r.Y, r.Right, r.Y);
            FittedLabel(g, "02  /  DECIMAL PUNCH", new RectangleF(r.X, r.Y + 2, r.Width, 20), 12, s.Label, FieldMono, FontStyle.Bold);
            string value = sc.Time.ToString("HHmmss", Inv);
            float top = r.Y + 25, row = Math.Min(37, (r.Height - 48) / 4);
            float dx = (r.Width - 36) / 6, end = top + row * 4;
            for (int j = 0; j < 4; j++)
            {
                int bit = 8 >> j;
                Center(g, bit.ToString(Inv), new RectangleF(r.Left + 1, top + j * row, 19, row),
                    Math.Min(13, row * .70f), s.Label, FieldMono, FontStyle.Bold);
            }
            for (int i = 0; i < 6; i++)
            {
                float xx = r.X + 31 + (i + .5f) * dx;
                for (int j = 0; j < 4; j++)
                {
                    float yy = top + (j + .5f) * row, bh = Math.Min(16, row * .59f), bw = Math.Min(11, dx * .28f);
                    var slot = new RectangleF(xx - bw / 2, yy - bh / 2, bw, bh);
                    if (((value[i] - '0') & (8 >> j)) != 0)
                    {
                        Fill(g, slot, s.Background);
                        Line(g, Mix(s.Panel, Color.White, .72f), 1.4f, slot.X, slot.Bottom + 1, slot.Right, slot.Bottom + 1);
                    }
                    else
                    {
                        Line(g, s.Rule, 1, slot.X - 1, yy, slot.Right + 1, yy);
                        Line(g, s.Rule, 1, xx, yy - 3, xx, yy + 3);
                    }
                }
                if ((i & 1) == 1)
                    Center(g, i == 1 ? "HR" : i == 3 ? "MN" : "SC",
                        new RectangleF(xx - dx * 1.5f, end + 2, 2 * dx, 15), 11, s.Label, FieldMono, FontStyle.Bold);
            }
            float lx = r.X + 31 + dx * (.5f + 5 * ClockShuttle(sc.Phase));
            Shape(g, s.Primary, new PointF(lx - 4, top - 4), new PointF(lx + 4, top - 4), new PointF(lx, top + 1));
        }

        private static void EpochStub(Scene sc, RectangleF area)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF[] rows = Cells(area, sc.Count, 1, 0);
            for (int i = 0; i < rows.Length; i++)
            {
                RectangleF r = rows[i];
                Meter m = sc.M[i];
                Line(g, s.Rule, 1, r.X, r.Y, r.Right, r.Y);
                float split = r.Width * .5f;
                bool plot = r.Height > 99 && m.Ready && m.Runs.Count > 0;
                float info = plot ? r.Height * .60f : r.Height;
                Color ink = !m.Ready ? s.Label : m.High ? s.Primary : s.Ink;
                FittedLabel(g, m.Tag, new RectangleF(r.X, r.Y, 28, info), 16, s.Primary, FieldMono, FontStyle.Bold);
                FittedLabel(g, m.Short, new RectangleF(r.X + 32, r.Y, split - 98, info), 22, s.Ink, FieldNarrow, FontStyle.Bold);
                for (int k = 0; k < 5; k++)
                    Fill(g, new RectangleF(r.X + split - 62 + k * 12, r.Y + info / 2 - 6, 7, 12),
                        m.Ready && k < m.Level * 5 ? ink : s.Rule);
                Readout(g, m, new RectangleF(r.X + split + 3, r.Y + 4, r.Width - split - 3, info - 8),
                    36, ink, s.Secondary, FieldMono, StringAlignment.Far);
                if (plot)
                {
                    var band = new RectangleF(r.X + 32, r.Y + info, r.Width - 34, Math.Min(88, r.Height - info - 8));
                    PointF head;
                    Spark(g, m, band, s.Secondary, 2, Fade(s.Secondary, 18), out head);
                }
            }
        }
    }
}
