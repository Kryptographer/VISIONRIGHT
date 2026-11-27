using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string MainframeFont = "Consolas";

        // CRT console: boot banner, an ASCII bar table, a scrolling system log, scanlines and vignette.
        private static void Mainframe(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            float adv = Measure(g, new string('0', 40), MainframeFont, FontStyle.Regular, 100) / 4000f;

            float y = 16;
            float margin = 22;
            string host = "HOST: " + sc.Title.ToUpperInvariant();
            float hs = Fit(g, ref host, MainframeFont, FontStyle.Bold, sc.Tall ? 26 : 32, 14, w - margin * 2);
            MainframeText(g, host, margin, y, hs, s.Primary, FontStyle.Bold);
            y += hs * 1.3f;
            float ls = sc.Tall ? 15 : 17;
            string up = "UPTIME CLOCK " + sc.Clock + "   " + sc.Date;
            float us = Fit(g, ref up, MainframeFont, FontStyle.Regular, ls, 10, w - margin * 2);
            MainframeText(g, up, margin, y, us, s.Ink, FontStyle.Regular);
            y += us * 1.3f;
            string prompt = "> monitor --live --blocks=" + sc.Count.ToString(Inv) + (sc.Live ? "" : "  [NO SIGNAL]");
            float ps = Fit(g, ref prompt, MainframeFont, FontStyle.Regular, ls, 10, w - margin * 2 - adv * ls * 2);
            MainframeText(g, prompt, margin, y, ps, sc.Live ? s.Label : s.Secondary, FontStyle.Regular);
            if (Loop(p, 2, 0) < .5f)
            {
                float cw = Measure(g, prompt, MainframeFont, FontStyle.Regular, ps) - ps * .3f;
                var cursor = new RectangleF(margin + cw + ps * .35f, y + ps * .12f, ps * .55f, ps * 1.05f);
                Fill(g, RectangleF.Inflate(cursor, 3, 3), Fade(s.Primary, 36));
                Fill(g, cursor, s.Primary);
            }
            y += ps * 1.3f + 8;

            RectangleF table, log;
            float bottom = h - 18;
            if (!sc.Tall)
            {
                float split = w * .58f;
                table = RectangleF.FromLTRB(margin - 4, y, split, bottom);
                log = RectangleF.FromLTRB(split + 14, y, w - margin + 4, bottom);
            }
            else
            {
                int nw, vw, bw;
                float tpx, trow;
                MainframeGrid(sc, w - margin * 2 + 8 - 28, 1e4f, adv, sc.Count <= 3 ? 27 : 21, out nw, out vw, out bw, out tpx, out trow);
                float wanted = 16 + sc.Count * trow + Math.Min(20, tpx) * 1.3f + 36;
                float split = y + Math.Min((bottom - y) * .62f, wanted);
                table = RectangleF.FromLTRB(margin - 4, y, w - margin + 4, split);
                log = RectangleF.FromLTRB(margin - 4, split + 12, w - margin + 4, bottom);
            }
            MainframePane(g, s, table, "SENSORS");
            MainframePane(g, s, log, "SYSLOG");
            MainframeTable(sc, table, adv);
            MainframeLog(sc, log, adv);
            MainframeScreen(g, s, w, h, p);
        }

        private static void MainframeText(Graphics g, string text, float x, float y, float px, Color c, FontStyle style)
        {
            Write(g, text, x + 1.2f, y, px, Fade(c, 60), MainframeFont, style, StringAlignment.Near);
            Write(g, text, x - .8f, y, px, Fade(c, 40), MainframeFont, style, StringAlignment.Near);
            Write(g, text, x, y, px, c, MainframeFont, style, StringAlignment.Near);
        }

        private static void MainframePane(Graphics g, Skin s, RectangleF r, string label)
        {
            Fill(g, r, Fade(s.Panel, 170));
            using (var pen = new Pen(Fade(s.Primary, 140), 1.5f))
                g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            float lw = Measure(g, " " + label + " ", MainframeFont, FontStyle.Bold, 13);
            Fill(g, new RectangleF(r.X + 14, r.Y - 5, lw, 12), s.Background);
            Write(g, " " + label + " ", r.X + 14, r.Y - 9, 13, s.Secondary, MainframeFont, FontStyle.Bold, StringAlignment.Near);
        }

        private static void MainframeGrid(Scene sc, float inner, float availH, float adv, float target, out int nameW, out int valW,
            out int bar, out float px, out float rowH)
        {
            int n = Math.Max(1, sc.Count);
            nameW = 4; valW = 5;
            for (int i = 0; i < sc.Count; i++)
            {
                nameW = Math.Max(nameW, Math.Min(10, sc.M[i].Short.Length));
                valW = Math.Max(valW, Math.Min(13, MainframeValue(sc.M[i]).Length));
            }
            int fixedChars = nameW + 2 + 2 + valW + 1 + 2;
            target = Math.Max(8, Math.Min(target, availH / (n * 1.35f)));
            int total = Math.Max(fixedChars + 6, (int)(inner / (adv * target)));
            bar = Math.Max(6, Math.Min(30, total - fixedChars));
            px = Math.Min(Math.Min(target + 2, availH / (n * 1.3f)), inner / (adv * (fixedChars + bar)));
            rowH = Math.Min(px * 1.65f, availH / n);
        }

        private static void MainframeTable(Scene sc, RectangleF pane, float adv)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            int n = sc.Count;
            if (n == 0) return;
            float pad = 14;
            float inner = pane.Width - pad * 2, availH = pane.Height - 30;
            int nameW, valW, bar;
            float px, rowH;
            MainframeGrid(sc, inner, availH, adv, sc.Tall ? (n <= 3 ? 27 : 21) : (n <= 3 ? 36 : 26), out nameW, out valW, out bar, out px, out rowH);

            float y = pane.Y + 16;
            for (int i = 0; i < n; i++)
            {
                Meter m = sc.M[i];
                string name = m.Short.Length > nameW ? m.Short.Substring(0, nameW) : m.Short;
                int filled = m.Ready ? (int)Math.Round(m.Level * bar) : 0;
                if (m.Ready && m.Level > 0 && filled == 0) filled = 1;
                string row = name.PadRight(nameW) + " [" + new string('\u2588', filled) + new string('\u2591', bar - filled) + "] " +
                    MainframeValue(m).PadLeft(valW) + " " + (m.High ? "!!" : m.Ready ? "  " : "??");
                Color c = m.High ? s.Secondary : m.Ready ? s.Primary : s.Label;
                float size = Fit(g, ref row, MainframeFont, FontStyle.Regular, px, 9, inner);
                MainframeText(g, row, pane.X + pad, y + i * rowH, size, c, FontStyle.Regular);
            }

            float ss = Math.Min(20, px);
            float ay = pane.Bottom - ss * 1.3f - 14;
            if (ay - (y + n * rowH) > 6)
            {
                Line(g, Fade(s.Primary, 70), 1, pane.X + pad, ay - 5, pane.Right - pad, ay - 5);
                int hot = 0, up = 0;
                float sum = 0;
                foreach (Meter m in sc.M)
                {
                    if (m.High) hot++;
                    if (m.Ready) { up++; sum += m.Level; }
                }
                string summary = String.Format(Inv, "{0}/{1} ONLINE  AVG {2:0}%  {3}", up, n, up == 0 ? 0 : sum / up * 100,
                    hot > 0 ? hot + " ALERT" : "ALL CLEAR");
                ss = Fit(g, ref summary, MainframeFont, FontStyle.Bold, ss, 9, inner);
                MainframeText(g, summary, pane.X + pad, ay, ss, hot > 0 ? s.Secondary : s.Ink, FontStyle.Bold);
            }
        }
        private static string MainframeValue(Meter m)
        {
            return m.Ready ? m.Full : m.Warming ? "WARMING" : "N/A";
        }

        private static string MainframeLogLine(Scene sc, int k)
        {
            string line = MainframeLogBody(sc, k);
            return line.Substring(0, 6) + " " + (4096 + k * 7).ToString("X4", Inv) + line.Substring(6);
        }

        private static string MainframeLogBody(Scene sc, int k)
        {
            Meter m = sc.M.Length == 0 ? null : sc.M[(int)(Hash(k, 1, 71) * sc.M.Length) % sc.M.Length];
            float pick = Hash(k, 2, 71);
            if (!sc.Live && pick < .5f) return "[FAIL] feed stale, retrying";
            if (m == null || pick > .78f)
            {
                string[] generic = { "[INFO] frame 1280x480 pushed to panel", "[ OK ] link heartbeat acknowledged",
                    "[INFO] flushing sample ring buffer", "[ OK ] checksum verified", "[INFO] scheduler tick" };
                return generic[(int)(Hash(k, 3, 71) * generic.Length) % generic.Length];
            }
            string id = m.Short.ToLowerInvariant().Replace(' ', '.');
            if (!m.Ready) return "[FAIL] " + id + " " + (m.Warming ? "warming up" : "unavailable");
            if (m.High) return "[WARN] " + id + " above 90% (" + m.Full + ")";
            return "[ OK ] " + id + " sampled " + m.Full;
        }

        private static void MainframeLog(Scene sc, RectangleF pane, float adv)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float px = sc.Tall ? 14 : 16, lh = px * 1.3f, pad = 12;
            int maxChars = Math.Max(8, (int)((pane.Width - pad * 2) / (adv * px)));
            int lines = (int)((pane.Height - 20) / lh) + 2;
            int cycle = lines <= 24 ? 24 : lines <= 48 ? 48 : 72;
            float pos = sc.Phase * cycle;
            int first = (int)Math.Floor(pos);
            float frac = pos - first;
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(RectangleF.FromLTRB(pane.X + 2, pane.Y + 10, pane.Right - 2, pane.Bottom - 6), CombineMode.Intersect);
                for (int j = 0; j < lines; j++)
                {
                    string text = MainframeLogLine(sc, (first + j) % cycle);
                    if (text.Length > maxChars) text = text.Substring(0, maxChars);
                    Color c = text.StartsWith("[WARN]") || text.StartsWith("[FAIL]") ? s.Secondary : text.StartsWith("[INFO]") ? s.Label : s.Primary;
                    float y = pane.Y + 14 + (j - frac) * lh;
                    float edge = Math.Min(1, Math.Max(0, Math.Min((y - pane.Y - 6) / lh, (pane.Bottom - 6 - y - lh) / lh + 1)));
                    Write(g, text, pane.X + pad, y, px, Fade(c, (int)(60 + 170 * edge)), MainframeFont, FontStyle.Regular, StringAlignment.Near);
                }
            }
            finally { g.Restore(state); }
        }

        private static void MainframeScreen(Graphics g, Skin s, float w, float h, float p)
        {
            // Slow refresh band rolling down the tube.
            float by = -90 + Loop(p, 1, 0) * (h + 90);
            var band = new RectangleF(0, by, w, 90);
            using (var brush = new LinearGradientBrush(RectangleF.Inflate(band, 0, 1), Color.Transparent, Color.Transparent, LinearGradientMode.Vertical))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Color.Transparent, Fade(s.Primary, 22), Color.Transparent },
                    Positions = new[] { 0f, .5f, 1f }
                };
                g.FillRectangle(brush, band);
            }
            using (var pen = new Pen(Fade(Color.Black, 70), 1))
                for (float y = 1; y < h; y += 3) g.DrawLine(pen, 0, y, w, y);
            using (var path = new GraphicsPath())
            {
                path.AddRectangle(new RectangleF(0, 0, w, h));
                using (var brush = new PathGradientBrush(path) { CenterColor = Color.Transparent, SurroundColors = new[] { Fade(Color.Black, 190) } })
                {
                    brush.FocusScales = new PointF(.72f, .72f);
                    g.FillRectangle(brush, 0, 0, w, h);
                }
            }
        }
    }
}




