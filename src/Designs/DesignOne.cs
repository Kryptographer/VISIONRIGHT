using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string Condensed = "Bahnschrift SemiBold Condensed,Bahnschrift Condensed,Arial Narrow,Segoe UI Semibold";
        private const string Semibold = "Segoe UI Semibold,Segoe UI";

        // Cream sheet inside an olive frame: lime hero folder, white folder cards, corner arcs and a scrolling ticker.
        private static void One(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            var sheet = new RectangleF(10, 10, w - 20, h - 20);
            FillRound(g, sheet, 30, s.Panel);
            GraphicsState state = g.Save();
            try
            {
                using (var clip = Rounded(sheet, 30)) g.SetClip(clip, CombineMode.Intersect);
                OneBackdrop(sc);
                float top = OneHeader(sc);
                var ticker = new RectangleF(30, h - 60, w - 60, 34);
                var body = RectangleF.FromLTRB(30, top, w - 30, ticker.Y - 14);
                RectangleF hero, rest;
                if (sc.Tall)
                {
                    hero = new RectangleF(body.X, body.Y, body.Width, sc.Count == 1 ? body.Height : Math.Min(360, body.Height * .42f));
                    rest = RectangleF.FromLTRB(body.X, hero.Bottom + 14, body.Right, body.Bottom);
                }
                else
                {
                    hero = new RectangleF(body.X, body.Y, sc.Count == 1 ? body.Width : body.Width * .38f, body.Height);
                    rest = RectangleF.FromLTRB(hero.Right + 14, body.Y, body.Right, body.Bottom);
                }
                OneCard(sc, sc.M[0], hero, true);
                int others = sc.Count - 1;
                if (others > 0)
                {
                    int columns = sc.Tall ? (others <= 2 ? 1 : 2) : (others <= 3 ? others : others == 4 ? 2 : 3);
                    RectangleF[] cells = Cells(rest, others, columns, 14);
                    for (int i = 0; i < others; i++) OneCard(sc, sc.M[i + 1], cells[i], false);
                }
                FillRound(g, ticker, 17, s.Background);
                string text = sc.Title.ToUpperInvariant() + "   \u2022   ";
                foreach (Meter m in sc.M) text += m.Short + "  " + ReadingLabel(m) + "   \u2022   ";
                Marquee(g, RectangleF.Inflate(ticker, -18, 0), text, 19, s.Primary, Condensed, FontStyle.Bold, sc.Phase, 1);
            }
            finally { g.Restore(state); }
        }

        private static void OneBackdrop(Scene sc)
        {
            Graphics g = sc.G;
            float w = sc.W, h = sc.H, p = sc.Phase;
            var pts = new PointF[10];
            float cx = w * (sc.Tall ? .5f : .63f), cy = h * (sc.Tall ? .36f : .56f), radius = Math.Min(w, h) * .44f;
            for (int i = 0; i < pts.Length; i++)
            {
                float swell = 1 + .14f * (float)Math.Sin(2 * Math.PI * (2 * p + i * .37))
                    + .06f * (float)Math.Cos(2 * Math.PI * (3 * p + i * .61));
                pts[i] = Polar(cx, cy, radius * swell * (i % 2 == 0 ? 1f : .86f), i * 36 + 360 * p);
            }
            using (var brush = new SolidBrush(Hex(0xEBEEE0))) g.FillClosedCurve(brush, pts, FillMode.Winding, .62f);
            using (var pen = new Pen(sc.S.Primary, 16) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float sweep = 64 + 36 * Pulse(p, 1, 0);
                g.DrawArc(pen, w - 250, -170, 400, 400, 95 + 40 * Pulse(p, 1, .25f), sweep);
                g.DrawArc(pen, -190, h - 210, 380, 380, 275 + 40 * Pulse(p, 1, .75f), sweep);
            }
        }

        // Returns the y where the cards start.
        private static float OneHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, p = sc.Phase;
            Tracked(g, "VISIONRIGHT", 36, 28, 13, s.Label, "Georgia", FontStyle.Italic, 3, StringAlignment.Near);
            float controlsY = sc.Tall ? 126 : 36;
            float x = w - 30;
            float clockWidth = Measure(g, sc.Clock, Condensed, FontStyle.Regular, 24) + 34;
            var pill = new RectangleF(x - clockWidth, controlsY, clockWidth, 42);
            FillRound(g, pill, 21, s.Primary);
            Center(g, sc.Clock, pill, 24, s.Ink, Condensed, FontStyle.Regular);
            x = pill.X - 12;
            var ring = new RectangleF(x - 42, controlsY, 42, 42);
            using (var pen = new Pen(s.Ink, 1.6f)) g.DrawEllipse(pen, ring);
            Center(g, sc.Count.ToString("00", Inv), ring, 17, s.Ink, Condensed, FontStyle.Regular);
            x = ring.X - 16;
            string live = sc.Live ? "LIVE" : "PAUSED";
            float liveWidth = Measure(g, live, Condensed, FontStyle.Regular, 16);
            Write(g, live, x, controlsY + 10, 16, s.Ink, Condensed, FontStyle.Regular, StringAlignment.Far);
            float dx = x - liveWidth - 12, dy = controlsY + 21;
            Color lamp = sc.Live ? s.Secondary : s.Label;
            if (sc.Live)
            {
                float t = Loop(p, 3, 0);
                using (var pen = new Pen(Fade(lamp, (int)(200 * (1 - t))), 2)) g.DrawEllipse(pen, dx - 6 - 10 * t, dy - 6 - 10 * t, 12 + 20 * t, 12 + 20 * t);
            }
            Dot(g, lamp, dx, dy, 6);
            float titleRight = sc.Tall ? w - 36 : dx - 30, max = sc.Tall ? 58 : 50;
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, Condensed, FontStyle.Bold, max, 22, titleRight - 34);
            Write(g, title, 32, 44 + (max - size) * .55f, size, s.Ink, Condensed, FontStyle.Bold, StringAlignment.Near);
            return sc.Tall ? 184 : 120;
        }

        private static void OneCard(Scene sc, Meter m, RectangleF r, bool hero)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            if (r.Width < 60 || r.Height < 60) return;
            float tabH = hero ? 40 : 29, tabW = Math.Min(r.Width * .69f, hero ? 308 : 236);
            using (var path = Folder(r, tabW, tabH, hero ? 26 : 20))
            {
                using (var brush = new SolidBrush(hero ? s.Primary : Color.White)) g.FillPath(brush, path);
                if (!hero) using (var pen = new Pen(s.Rule, 1.5f)) g.DrawPath(pen, path);
            }
            string name = r.Width < 275 ? m.Short : m.Name.ToUpperInvariant();
            FittedLabel(g, name, new RectangleF(r.X + 13, r.Y + 2, tabW - 17, tabH), hero ? 24 : 18, s.Ink, Semibold, FontStyle.Bold);
            var inner = RectangleF.FromLTRB(r.X + 16, r.Y + tabH + 3, r.Right - 16, r.Bottom - 13);
            float numberH = Math.Min(hero ? 147 : 86, inner.Height * (hero ? .48f : .46f));
            string mark = m.High || m.Stale ? m.State : m.Tag;
            float chipW = mark.Length * 9 + 14;
            var pill = new RectangleF(inner.Right - chipW, inner.Y + 2, chipW, 23);
            FillRound(g, pill, 12, s.Background);
            Center(g, mark, pill, 15, m.High || m.Stale ? Hex(0xFFB583) : s.Primary, "Consolas", FontStyle.Bold);
            Readout(g, m, new RectangleF(inner.X, inner.Y, inner.Width - chipW - 6, numberH), 155,
                m.High ? Hex(0xAC3600) : m.Ready ? s.Ink : s.Label, s.Background, Condensed);
            float y = inner.Y + numberH;
            if (hero && m.Ready && m.Detail.Length > 0 && inner.Bottom - y > 60)
            {
                string detail = m.Detail;
                FittedLabel(g, detail, new RectangleF(inner.X, y, inner.Width, 27), 19, s.Background, Semibold, FontStyle.Bold);
                y += 28;
            }
            float bottom = hero ? inner.Bottom : inner.Bottom - 16;
            var plot = RectangleF.FromLTRB(inner.X, y + 4, inner.Right, bottom);
            PointF head;
            Color line = hero ? s.Background : Hex(0x3A3F2C);
            if (plot.Height >= 12 && Spark(g, m, plot, line, hero ? 3 : 2, hero ? Fade(s.Background, 46) : Fade(s.Primary, 150), out head))
            {
                Dot(g, s.Secondary, head.X, head.Y, hero ? 6 : 4.5f);
                Dot(g, hero ? s.Primary : Color.White, head.X, head.Y, hero ? 2.5f : 2);
            }
            else if (plot.Height >= 12)
                using (var pen = new Pen(Fade(line, 120), 1.5f) { DashStyle = DashStyle.Dash }) g.DrawLine(pen, plot.X, plot.Bottom - 1, plot.Right, plot.Bottom - 1);
            if (!hero)
            {
                var track = new RectangleF(inner.X, inner.Bottom - 8, inner.Width, 8);
                FillRound(g, track, 4, s.Rule);
                if (m.Ready)
                {
                    float filled = track.Width * m.Level;
                    FillRound(g, new RectangleF(track.X, track.Y, filled, 8), 4, s.Background);
                    Dot(g, s.Secondary, track.X + filled, track.Y + 4, 5);
                }
            }
        }
    }
}
