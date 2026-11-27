using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string Thin = "Segoe UI Light,Segoe UI";
        private const string Numeral = "Bahnschrift SemiBold,Bahnschrift,Segoe UI Semibold";

        private static bool Ascii(string text)
        {
            foreach (char ch in text) if (ch > 126) return false;
            return true;
        }

        // Warp starfield with one glowing lane per block; each lane carries a comet trace of the last minute.
        private static void Hyperlane(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            Warp(sc);
            float titleSize = sc.Tall ? 30 : 34, top = 14;
            string title = sc.Title.ToUpperInvariant();
            bool spaced = Ascii(title);
            float room = sc.Tall ? w - 40 : w - 520;
            titleSize = Fit(g, ref title, Thin, FontStyle.Regular, titleSize, 16, room - (spaced ? 6 * title.Length : 0));
            float used = spaced && !title.EndsWith("\u2026")
                ? Tracked(g, title, w / 2, top + (34 - titleSize) * .5f, titleSize, s.Ink, Thin, FontStyle.Regular, 6, StringAlignment.Center)
                : Write(g, title, w / 2, top + (34 - titleSize) * .5f, titleSize, s.Ink, Thin, FontStyle.Regular, StringAlignment.Center);
            float lineW = Math.Min(w - 40, used + 120), lineY = top + 48, lineX = (w - lineW) / 2;
            using (var brush = new LinearGradientBrush(new RectangleF(lineX - 1, lineY, lineW + 2, 2), s.Primary, s.Secondary, LinearGradientMode.Horizontal))
                g.FillRectangle(brush, lineX, lineY, lineW, 2);
            float glint = lineX + Loop(p, 1, 0) * lineW;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(glint - 40, lineY - 6, 80, 14);
                using (var brush = new PathGradientBrush(path) { CenterColor = Fade(Color.White, 220), SurroundColors = new[] { Color.Transparent } })
                    g.FillPath(brush, path);
            }
            float infoY = sc.Tall ? lineY + 12 : top + 8;
            Write(g, sc.Count.ToString("00", Inv) + (sc.Count == 1 ? " LANE" : " LANES"), 22, infoY, 13, s.Label, "Consolas", FontStyle.Bold,
                StringAlignment.Near);
            Write(g, sc.Live ? "LIVE / 60 S TRAILS" : "SIGNAL LOST", 22, infoY + 18, 11, sc.Live ? s.Primary : s.Label, "Consolas",
                FontStyle.Regular, StringAlignment.Near);
            Write(g, sc.Clock, w - 22, infoY - 4, 24, s.Ink, Numeral, FontStyle.Regular, StringAlignment.Far);
            Write(g, sc.Date, w - 22, infoY + 24, 11, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);

            var area = RectangleF.FromLTRB(22, sc.Tall ? lineY + 62 : lineY + 20, w - 22, h - 30);
            float gap = sc.Tall ? 14 : 8, laneH = Math.Min(sc.Tall ? 170 : 116, (area.Height - gap * (sc.Count - 1)) / sc.Count);
            float y = area.Y + (area.Height - laneH * sc.Count - gap * (sc.Count - 1)) / 2;
            for (int i = 0; i < sc.Count; i++, y += laneH + gap)
                Lane(sc, sc.M[i], new RectangleF(area.X, y, area.Width, laneH), i % 2 == 0 ? s.Primary : s.Secondary, i);
            Write(g, "LOCAL TELEMETRY  /  " + sc.Title.ToUpperInvariant(), 22, h - 22, 11, Fade(s.Label, 200), "Consolas", FontStyle.Regular,
                StringAlignment.Near);
            Write(g, "SCALE  0 - FULL", w - 22, h - 22, 11, Fade(s.Label, 200), "Consolas", FontStyle.Regular, StringAlignment.Far);
        }

        private static void Warp(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H, p = sc.Phase;
            float cx = w / 2, cy = h * (sc.Tall ? .42f : .54f), reach = (float)Math.Sqrt(w * w + h * h) / 2;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - 300, cy - 220, 600, 440);
                using (var brush = new PathGradientBrush(path) { CenterColor = Fade(s.Secondary, 46), SurroundColors = new[] { Color.Transparent } })
                    g.FillPath(brush, path);
            }
            using (var pen = new Pen(Color.White, 1))
                for (int i = 0; i < 150; i++)
                {
                    float angle = Hash(i, 1, 77) * 360;
                    int speed = 1 + (int)(Hash(i, 2, 77) * 3);
                    float t = Loop(p, speed, Hash(i, 3, 77)), ease = t * t;
                    float r0 = 16 + ease * reach, r1 = r0 + 3 + ease * 70;
                    pen.Color = Fade(i % 5 == 0 ? s.Secondary : i % 3 == 0 ? s.Primary : Color.White, (int)(20 + 200 * t));
                    pen.Width = .8f + 1.6f * t;
                    g.DrawLine(pen, Polar(cx, cy, r0, angle), Polar(cx, cy, r1, angle));
                }
        }

        private static void Lane(Scene sc, Meter m, RectangleF r, Color tint, int index)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            bool split = r.Width < 700;
            RectangleF track;
            float nameSize = Math.Min(15, Math.Max(11, r.Height * .2f)), valueSize = Math.Min(split ? 40 : 34, r.Height * (split ? .26f : .46f));
            if (split)
            {
                string name = m.Name.ToUpperInvariant();
                float fitted = Fit(g, ref name, Semibold, FontStyle.Regular, nameSize, 10, r.Width * .55f);
                Write(g, name, r.X, r.Y + 4, fitted, s.Label, Semibold, FontStyle.Regular, StringAlignment.Near);
                float unitW = m.Unit.Length == 0 ? 0 : Write(g, m.Unit, r.Right, r.Y + valueSize * .5f, 14, tint, "Consolas", FontStyle.Bold,
                    StringAlignment.Far) + 4;
                Write(g, m.Value, r.Right - unitW, r.Y - 2, valueSize, m.Ready ? s.Ink : s.Label, Numeral, FontStyle.Regular, StringAlignment.Far);
                if (!m.Ready) Write(g, m.Detail.ToUpperInvariant(), r.X, r.Y + 8 + fitted * 1.4f, 11, s.Label, "Consolas", FontStyle.Regular,
                    StringAlignment.Near);
                track = RectangleF.FromLTRB(r.X, r.Y + valueSize * 1.3f + 6, r.Right, r.Bottom);
            }
            else
            {
                string name = m.Name.ToUpperInvariant();
                FillRound(g, new RectangleF(r.X - 8, r.Y + 2, 246, r.Height - 4), 12, Fade(s.Background, 205));
                float fitted = Fit(g, ref name, Semibold, FontStyle.Regular, nameSize, 9, 218);
                Write(g, m.Tag, r.X, r.Y + r.Height / 2 - 9, 13, tint, "Consolas", FontStyle.Bold, StringAlignment.Near);
                Write(g, name, r.X + 30, r.Y + r.Height / 2 - valueSize * .62f - fitted * 1.1f, fitted, s.Label, Semibold, FontStyle.Regular,
                    StringAlignment.Near);
                float used = Write(g, m.Value, r.X + 28, r.Y + r.Height / 2 - valueSize * .62f, valueSize, m.Ready ? s.Ink : s.Label, Numeral,
                    FontStyle.Regular, StringAlignment.Near);
                string unit = m.Ready ? m.Unit : m.Detail.ToUpperInvariant();
                Write(g, unit, r.X + 30 + used, r.Y + r.Height / 2 - valueSize * .05f, 12, tint, "Consolas", FontStyle.Bold, StringAlignment.Near);
                track = RectangleF.FromLTRB(r.X + 250, r.Y + 4, r.Right, r.Bottom - 4);
            }
            if (track.Height < 10) return;
            float radius = Math.Min(track.Height / 2, 22);
            FillRound(g, track, radius, Fade(s.Panel, 215));
            GraphicsState state = g.Save();
            try
            {
                using (var clip = Rounded(track, radius)) g.SetClip(clip, CombineMode.Intersect);
                if (m.Ready && m.Level > .003f)
                {
                    var lit = new RectangleF(track.X, track.Y, Math.Max(2, track.Width * m.Level), track.Height);
                    using (var brush = new LinearGradientBrush(RectangleF.Inflate(lit, 1, 0), Fade(tint, 0), Fade(tint, 80), LinearGradientMode.Horizontal))
                        g.FillRectangle(brush, lit);
                }
                using (var pen = new Pen(Fade(tint, 60), 1.4f))
                    for (int k = 0; k < 7; k++)
                    {
                        float t = Loop(p, 2, k / 7f + index * .11f), x = track.X + t * (track.Width + 80) - 40;
                        float yy = track.Y + track.Height * (.2f + .6f * Hash(k, index, 5));
                        pen.Color = Fade(tint, (int)(90 * Math.Sin(Math.PI * t)));
                        g.DrawLine(pen, x, yy, x + 46, yy);
                    }
                var plot = RectangleF.Inflate(track, -radius * .6f, -Math.Min(8, track.Height * .16f));
                PointF head;
                Spark(g, m, plot, Fade(tint, 46), 8, Color.Transparent, out head);
                if (Spark(g, m, plot, tint, 2.2f, Fade(tint, 26), out head))
                {
                    float flare = 1 + .35f * Pulse(p, 6, index * .2f);
                    Dot(g, Fade(tint, 50), head.X, head.Y, 12 * flare);
                    Dot(g, Fade(tint, 130), head.X, head.Y, 6 * flare);
                    Line(g, Fade(Color.White, 140), 1, head.X - 22 * flare, head.Y, head.X + 22 * flare, head.Y);
                    Dot(g, Color.White, head.X, head.Y, 2.6f);
                }
            }
            finally { g.Restore(state); }
            using (var pen = new Pen(Fade(tint, 90), 1)) using (var path = Rounded(track, radius)) g.DrawPath(pen, path);
            Line(g, Fade(Color.White, 24), 1, track.X + radius, track.Y + 1.5f, track.Right - radius, track.Y + 1.5f);
        }
    }
}
