using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string NewsprintSerif = "Georgia,Times New Roman,Segoe UI";
        private const string NewsprintNum = "Times New Roman,Georgia,Segoe UI";

        private static string NewsprintVerdict(Meter m)
        {
            if (m.Warming) return "AWAITING REPORT";
            if (!m.Ready) return "NO REPORT FILED";
            if (m.High) return "RUNNING HOT";
            if (m.Level < .2f) return "QUIET";
            return m.Level < .6f ? "HOLDING STEADY" : "BUSY";
        }

        // Broadsheet front page: nameplate, a ruled column per block, and a live ticker along the foot.
        private static void Newsprint(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            using (var brush = new SolidBrush(Fade(s.Ink, 15)))
                for (int i = 0; i < 380; i++)
                    g.FillRectangle(brush, Hash(i, 1, 51) * w, Hash(i, 2, 51) * h, 1.4f, 1.4f);

            float top = NewsprintMasthead(sc);
            float tickerH = 24, tickerY = h - 16 - tickerH;
            RectangleF body = RectangleF.FromLTRB(16, top, w - 16, tickerY - 12);
            int n = Math.Max(1, sc.Count);
            int columns = sc.Tall ? (n == 1 ? 1 : 2) : (n <= 6 ? n : (n + 1) / 2);
            float gap = 24;
            RectangleF[] cells = Cells(body, n, columns, gap);
            int rows = (n + columns - 1) / columns;
            for (int i = 0; i < sc.Count; i++)
            {
                RectangleF c = cells[i];
                if (i % columns < columns - 1 && i < sc.Count - 1)
                    Line(g, s.Rule, 1, c.Right + gap / 2, c.Y, c.Right + gap / 2, c.Bottom);
                if (i / columns < rows - 1)
                    Line(g, s.Rule, 1, c.X, c.Bottom + gap / 2, c.Right, c.Bottom + gap / 2);
                NewsprintArticle(sc, sc.M[i], c);
            }
            NewsprintTicker(sc, new RectangleF(16, tickerY, w - 32, tickerH));
        }

        private static float NewsprintMasthead(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W;
            Fill(g, new RectangleF(16, 12, w - 32, 3), s.Ink);
            Fill(g, new RectangleF(16, 17.5f, w - 32, 1), s.Ink);
            float earW = sc.Tall ? 0 : 210, size = sc.Tall ? 54 : 50, ty = 22;
            string title = sc.Title;
            float fs = Fit(g, ref title, NewsprintSerif, FontStyle.Bold, size, 18, w - 32 - 2 * earW - (sc.Tall ? 0 : 50));
            Write(g, title, w / 2, ty + (size - fs) * .5f, fs, s.Ink, NewsprintSerif, FontStyle.Bold, StringAlignment.Center);
            if (!sc.Tall)
            {
                var left = new RectangleF(16, 28, earW, 40);
                var right = new RectangleF(w - 16 - earW, 28, earW, 40);
                StrokeRound(g, left, 2, s.Rule, 1);
                StrokeRound(g, right, 2, s.Rule, 1);
                Center(g, "ALL THE LOAD", new RectangleF(left.X, left.Y + 2, left.Width, 20), 14, s.Ink, NewsprintSerif, FontStyle.Bold);
                Center(g, "THAT'S FIT TO MEASURE", new RectangleF(left.X, left.Y + 20, left.Width, 16), 10, s.Label, NewsprintSerif, FontStyle.Italic);
                Center(g, "FINAL EDITION", new RectangleF(right.X, right.Y + 2, right.Width, 20), 14, s.Primary, NewsprintSerif, FontStyle.Bold);
                Center(g, sc.Blocks + " ON FILE", new RectangleF(right.X, right.Y + 20, right.Width, 16), 10, s.Label, "Consolas", FontStyle.Bold);
            }
            float ry = sc.Tall ? 88 : 76;
            Fill(g, new RectangleF(16, ry, w - 32, 3), s.Ink);
            Fill(g, new RectangleF(16, ry + 5.5f, w - 32, 1), s.Ink);
            float dy = ry + 12;
            string date = "VOL. " + (sc.Day > 0 ? sc.Day.ToString() : "--") + " - " + sc.Date + " - LIVE EDITION";
            float clockW = Measure(g, sc.Clock, "Consolas", FontStyle.Bold, 15);
            float dsz = Fit(g, ref date, NewsprintNum, FontStyle.Bold, 14, 9, w - 32 - clockW - 40);
            Write(g, date, 16, dy - 1, dsz, s.Ink, NewsprintNum, FontStyle.Bold, StringAlignment.Near);
            Write(g, sc.Clock, w - 16, dy - 1, 15, sc.Live ? s.Primary : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            if (!sc.Tall)
                Write(g, "- " + sc.Blocks + " REPORTING -", w / 2, dy + 1, 12, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Center);
            Line(g, s.Ink, 1, 16, dy + 22, w - 16, dy + 22);
            return dy + 32;
        }

        private static void NewsprintTicker(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            Fill(g, r, s.Ink);
            float labelW = 86;
            Fill(g, new RectangleF(r.X, r.Y, labelW, r.Height), sc.Live ? s.Primary : s.Label);
            bool on = sc.Live ? Loop(sc.Phase, 6, 0) < .6f : true;
            Dot(g, on ? Color.White : Mix(s.Primary, s.Ink, .5f), r.X + 16, r.Y + r.Height / 2, 4.5f);
            Write(g, sc.Live ? "LIVE" : "OFFLINE", r.X + 28, r.Y + (r.Height - 14 * 1.3f) / 2, 14, Color.White, "Consolas", FontStyle.Bold, StringAlignment.Near);
            var text = new StringBuilder();
            if (!sc.Live) text.Append("NO SIGNAL  +++  FEED INTERRUPTED  +++  ");
            else
            {
                text.Append("LIVE: ");
                for (int i = 0; i < sc.Count; i++)
                {
                    Meter m = sc.M[i];
                    text.Append(m.Short.ToUpperInvariant()).Append(' ').Append(m.Ready ? m.Full.ToUpperInvariant() : m.Detail.ToUpperInvariant());
                    text.Append(i < sc.Count - 1 ? " - " : "  +++  ");
                }
            }
            Marquee(g, new RectangleF(r.X + labelW + 10, r.Y, r.Width - labelW - 20, r.Height), text.ToString(), 14, s.Background, "Consolas", FontStyle.Bold, sc.Phase, 1);
        }

        private static void NewsprintArticle(Scene sc, Meter m, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Width < 60 || r.Height < 60) return;
            if (m.High)
            {
                var tint = RectangleF.Inflate(r, 6, 4);
                FillRound(g, tint, 3, Fade(s.Primary, 22));
            }
            float k = Math.Max(.5f, Math.Min(1.5f, Math.Min(r.Height / 330f, r.Width / 190f)));
            bool wide = r.Width > r.Height * 2.4f;
            if (wide)
            {
                float lw = r.Width * .42f;
                NewsprintText(sc, m, new RectangleF(r.X, r.Y, lw, r.Height), k);
                NewsprintChart(sc, m, new RectangleF(r.X + lw + 28, r.Y + 4, r.Width - lw - 28, r.Height - 4));
                Line(g, s.Rule, 1, r.X + lw + 14, r.Y, r.X + lw + 14, r.Bottom);
                return;
            }
            float bottom = NewsprintText(sc, m, r, k);
            NewsprintChart(sc, m, RectangleF.FromLTRB(r.X, bottom + 2, r.Right, r.Bottom));
        }

        // Kicker, headline, drop-cap value, verdict and halftone strip; returns the y where the text block ends.
        private static float NewsprintText(Scene sc, Meter m, RectangleF r, float k)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase, x = r.X, w = r.Width, y = r.Y;
            bool roomy = r.Height >= 190;
            float ks = Math.Max(9, 10 * k), kh = ks * 1.45f;
            if (m.High)
            {
                float bw = Measure(g, "ALERT", "Consolas", FontStyle.Bold, ks) + 14;
                Fill(g, new RectangleF(x, y, bw, kh), s.Primary);
                Center(g, "ALERT", new RectangleF(x, y, bw, kh), ks, Color.White, "Consolas", FontStyle.Bold);
            }
            else Write(g, "NO. " + m.Tag, x, y + 1, ks, s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Near);
            if (m.Ready)
                Write(g, "PEAK " + (int)Math.Round(m.Peak * 100) + "%", x + w, y + 1, ks, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            y += kh + 3;

            float hp = Math.Max(13, 22 * k);
            string[] lines = NewsprintHeadline(g, m.Name, w, hp, roomy);
            float hs = NewsprintHeadSize(g, lines, w, hp);
            float reserve = (roomy ? 2 : 1) * hs * 1.16f;
            int count = lines[1].Length > 0 ? 2 : 1;
            float hy = y + reserve - count * hs * 1.16f;
            for (int i = 0; i < count; i++)
                Write(g, lines[i], x, hy + i * hs * 1.16f, hs, s.Ink, NewsprintSerif, FontStyle.Bold, StringAlignment.Near);
            y += reserve + 2;
            Fill(g, new RectangleF(x, y, w, 2.2f), s.Ink);
            y += 5;

            float vs = Math.Min(Math.Max(26, 82 * k), r.Height * .3f);
            string value = m.Value;
            float us = Math.Max(11, vs * .24f);
            string unit = m.Ready ? m.Unit.ToUpperInvariant() : "";
            float unitW = unit.Length == 0 ? 0 : Measure(g, unit, NewsprintSerif, FontStyle.Bold, us) + 4;
            float vfit = Fit(g, ref value, NewsprintNum, FontStyle.Bold, vs, 14, w - unitW);
            float vw = Write(g, value, x - vfit * .03f, y + (vs - vfit) * .85f, vfit, m.High ? s.Primary : m.Ready ? s.Ink : s.Rule, NewsprintNum, FontStyle.Bold, StringAlignment.Near);
            if (unit.Length > 0)
                Write(g, unit, x + vw - vfit * .04f, y + (vs - us) * .86f, us, s.Secondary, NewsprintSerif, FontStyle.Bold, StringAlignment.Near);
            y += vs * 1.08f;

            float vz = Math.Max(10, 13 * k);
            string verdict = NewsprintVerdict(m);
            float vzf = Fit(g, ref verdict, NewsprintSerif, FontStyle.Italic, vz, 8, w);
            Write(g, verdict, x, y, vzf, m.High ? s.Primary : s.Label, NewsprintSerif, FontStyle.Italic, StringAlignment.Near);
            y += vzf * 1.45f;

            float strip = Math.Max(12, Math.Min(30, 26 * k));
            float[] b = Buckets(m, 20);
            float cell = w / 20f, maxR = Math.Min(cell * .52f, strip / 2);
            for (int i = 0; i < 20; i++)
            {
                float cx = x + cell * (i + .5f), cy = y + strip / 2;
                if (b[i] < 0) { Dot(g, Fade(s.Label, 170), cx, cy, 1); continue; }
                float breath = 1 + .1f * (float)Math.Sin(2 * Math.PI * (2 * p + i * .05));
                float rad = Math.Min(maxR * 1.06f, maxR * (.16f + .84f * b[i]) * breath);
                Dot(g, b[i] >= .9f || i == 19 && m.High ? s.Primary : s.Ink, cx, cy, Math.Max(.8f, rad));
            }
            return y + strip + 6;
        }

        // One or two headline lines (line 2 is "" when the name fits on one line).
        private static string[] NewsprintHeadline(Graphics g, string name, float width, float px, bool allowTwo)
        {
            string a = name, b = "";
            if (Measure(g, name, NewsprintSerif, FontStyle.Bold, px) > width && allowTwo)
            {
                int mid = name.Length / 2, best = -1;
                for (int i = 1; i < name.Length - 1; i++)
                    if (name[i] == ' ' && (best < 0 || Math.Abs(i - mid) < Math.Abs(best - mid))) best = i;
                if (best > 0)
                {
                    a = name.Substring(0, best);
                    b = name.Substring(best + 1);
                }
            }
            return new[] { a, b };
        }

        private static float NewsprintHeadSize(Graphics g, string[] lines, float width, float px)
        {
            float size = px;
            for (int i = 0; i < 2; i++)
            {
                string t = lines[i];
                if (t.Length == 0) continue;
                size = Math.Min(size, Fit(g, ref t, NewsprintSerif, FontStyle.Bold, px, 11, width));
                lines[i] = t;
            }
            for (int i = 0; i < 2; i++)
            {
                string t = lines[i];
                if (t.Length == 0) continue;
                Fit(g, ref t, NewsprintSerif, FontStyle.Bold, size, 11, width);
                lines[i] = t;
            }
            return size;
        }

        private static void NewsprintChart(Scene sc, Meter m, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Height < 20 || r.Width < 40) return;
            bool labels = r.Height >= 46;
            RectangleF frame = labels ? new RectangleF(r.X, r.Y, r.Width, r.Height - 14) : r;
            Fill(g, frame, Fade(s.Panel, 255));
            using (var pen = new Pen(Fade(s.Rule, 150), 1) { DashStyle = DashStyle.Dot })
                for (int i = 1; i < 4; i++) g.DrawLine(pen, frame.X, frame.Y + frame.Height * i / 4, frame.Right, frame.Y + frame.Height * i / 4);
            RectangleF inner = RectangleF.Inflate(frame, -4, -5);
            PointF head;
            if (Spark(g, m, inner, s.Ink, 1.8f, Fade(s.Secondary, 38), out head))
            {
                Dot(g, s.Primary, head.X, head.Y, 3.4f);
            }
            else Center(g, m.Ready ? "AWAITING DATA" : "NO REPORT", frame, 12, s.Label, NewsprintSerif, FontStyle.Italic);
            StrokeRound(g, frame, 0, s.Ink, 1);
            if (labels)
            {
                float y = frame.Bottom + 2;
                Write(g, "-60 S", r.X, y, 9, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, "MAX " + m.Scale, r.Right, y, 9, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            }
        }
    }
}
