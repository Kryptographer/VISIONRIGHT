using System;
using System.Drawing;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static RectangleF BoldHeader(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            for (int i = 0; i < 3; i++)
            {
                float h = 10 + 20 * Pulse(sc.Phase, 2, i / 3f);
                Fill(g, new RectangleF(17 + i * 10, 41 - h, 7, h), i == 1 ? s.Secondary : s.Primary);
            }
            FittedLabel(g, sc.Title, new RectangleF(53, 1, sc.W - 236, 52), 30, s.Ink, Heavy, FontStyle.Regular);
            FittedLabel(g, sc.Clock, new RectangleF(sc.W - 177, 1, 163, 52), 30, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            return new RectangleF(8, 56, sc.W - 16, sc.H - 64);
        }

        private static Color SignalColor(Skin s, Meter m)
        {
            return !m.Ready ? s.Label : m.Stale || m.High ? s.Secondary : s.Primary;
        }

        // A sheet of ink panels. Keep the registration bar and type on the same ground.
        private static readonly Color[] PressPaper = { Hex(0xDAFF38), Hex(0x304CDB), Hex(0xFFC1DB),
            Hex(0xF8F6E9), Hex(0xFF7046), Hex(0x68E8C5) };
        private static void ColorPress(Scene sc)
        {
            Graphics g = sc.G;
            int cols = sc.Tall ? (sc.Count > 6 ? 2 : 1) : sc.Count == 4 ? 2 : 3;
            RectangleF[] cells = Cells(BoldHeader(sc), sc.Count, cols, 7);
            for (int i = 0; i < cells.Length; i++)
            {
                Meter m = sc.M[i];
                RectangleF r = cells[i];
                int color = i % PressPaper.Length;
                Color paper = m.Ready ? PressPaper[color] : Hex(0xCCD2DA);
                Color ink = m.Ready && color == 1 ? sc.S.Ink : sc.S.Background;
                Fill(g, r, paper);
                float pad = Math.Min(20, r.Width * .045f), x = r.X + pad, width = r.Width - pad * 2;
                float head = Math.Min(73, r.Height * .26f);
                string mark = m.Ready && (m.Stale || m.High) ? m.State : m.Tag;
                float tag = Math.Min(width * .32f, mark.Length * 14 + 16);
                FittedLabel(g, m.Short, new RectangleF(x - 3, r.Y + 3, width - tag, head), 35, ink, Heavy, FontStyle.Regular);
                Chip(g, new RectangleF(r.Right - pad - tag, r.Y + head * .25f + 3, tag, head * .5f), mark, paper, ink, Math.Min(19, head * .39f));
                float bottom = r.Bottom - Math.Min(27, r.Height * .13f);
                var type = RectangleF.FromLTRB(x - 4, r.Y + head + 1, r.Right - pad, bottom - 6);
                if (r.Width > r.Height * 2.7f || r.Height > r.Width * 1.4f)
                {
                    var graph = RectangleF.Inflate(type, -12, -18);
                    if (r.Width > r.Height)
                    {
                        type.Width *= .55f;
                        graph = RectangleF.FromLTRB(type.Right + 14, graph.Top, graph.Right, graph.Bottom);
                    }
                    else
                    {
                        type.Height = Math.Min(type.Height * .55f, r.Width * .7f);
                        graph = RectangleF.FromLTRB(graph.X, type.Bottom + 32, graph.Right, graph.Bottom);
                    }
                    FittedLabel(g, MeterNote(sc, i), new RectangleF(graph.X, graph.Y, graph.Width, 38), 26, ink, Semibold, FontStyle.Bold);
                    PointF tip;
                    if (Spark(g, m, RectangleF.FromLTRB(graph.Left, graph.Y + 52, graph.Right, graph.Bottom), ink, 5, Fade(ink, 34), out tip))
                        Dot(g, ink, tip.X, tip.Y, 7);
                }
                Readout(g, m, type, 288, ink, ink, Heavy, StringAlignment.Near, FontStyle.Regular);
                if (!m.Ready) continue;
                float y = bottom + 2, height = Math.Min(10, r.Height * .055f);
                Fill(g, new RectangleF(x, y, width, height), Fade(ink, 48));
                Fill(g, new RectangleF(x, y, width * m.Level, height), ink);
                if (!IsLive(sc.Codes[i]))
                {
                    float peak = x + width * m.Peak;
                    Line(g, ink, 3, peak, y - 4, peak, y + height + 4);
                }
            }
        }

        // The first block stays in focus; changing the order in Studio chooses the headline.
        private static void FrontRow(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            RectangleF area = RectangleF.Inflate(BoldHeader(sc), -10, -6);
            RectangleF hero = area;
            if (sc.Count > 1)
            {
                if (sc.Tall) hero.Height *= sc.Count == 2 ? .62f : .44f;
                else hero.Width *= .54f;
            }
            Meter lead = sc.M[0];
            Color accent = SignalColor(s, lead);
            float head = Math.Min(76, hero.Height * .15f);
            Fill(g, new RectangleF(hero.X, hero.Y, hero.Width, 4), accent);
            FittedLabel(g, lead.Name, new RectangleF(hero.X - 4, hero.Y + 6, hero.Width * .75f, head), 39, s.Ink, Semibold, FontStyle.Bold);
            if (lead.Ready)
                FittedLabel(g, lead.State, new RectangleF(hero.X + hero.Width * .75f, hero.Y + 6, hero.Width * .25f, head),
                    25, accent, "Consolas", FontStyle.Bold, StringAlignment.Far);
            float plotH = Math.Min(hero.Height * .36f, hero.Width * .55f);
            var plot = new RectangleF(hero.X + 4, hero.Bottom - plotH, hero.Width - 8, plotH - 10);
            Readout(g, lead, RectangleF.FromLTRB(hero.X - 6, hero.Y + head + 4, hero.Right, plot.Top - 50), 310, s.Ink, accent, Heavy,
                StringAlignment.Near, FontStyle.Regular);
            FittedLabel(g, lead.Stale ? lead.Detail : MeterNote(sc, 0), new RectangleF(hero.X, plot.Top - 45, hero.Width * .76f, 35),
                23, accent, Semibold, FontStyle.Bold);
            if (!IsLive(sc.Codes[0]))
                FittedLabel(g, "60 s", new RectangleF(hero.X + hero.Width * .76f, plot.Top - 45, hero.Width * .24f, 35),
                    19, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            for (int k = 0; k <= 4; k++) Line(g, s.Rule, 1, plot.X, plot.Y + k * plot.Height / 4, plot.Right, plot.Y + k * plot.Height / 4);
            PointF tip;
            if (Spark(g, lead, plot, accent, 5, Fade(accent, 50), out tip) && lead.Ready)
            {
                Dot(g, s.Background, tip.X, tip.Y, 9);
                Dot(g, s.Ink, tip.X, tip.Y, 6);
            }
            if (sc.Count == 1) return;
            var list = sc.Tall ? RectangleF.FromLTRB(area.X, hero.Bottom + 24, area.Right, area.Bottom)
                : RectangleF.FromLTRB(hero.Right + 32, area.Y, area.Right, area.Bottom);
            RectangleF[] rows = Cells(list, sc.Count - 1, 1, 5);
            for (int i = 0; i < rows.Length; i++)
            {
                Meter m = sc.M[i + 1];
                Color tone = SignalColor(s, m);
                RectangleF r = rows[i];
                Fill(g, r, s.Panel);
                float left = r.X + 13, width = r.Width - 26;
                float h = r.Height > 150 ? r.Height * .66f : r.Height;
                bool flag = m.Ready && (m.High || m.Stale) && h > 52;
                FittedLabel(g, m.Short, new RectangleF(left, r.Y, width * .37f, h - (flag ? 21 : 0)), 30, s.Ink, Semibold, FontStyle.Bold);
                if (flag)
                    FittedLabel(g, m.State, new RectangleF(left, r.Y + h / 2 + 7, width * .35f, 21), 17, tone, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(left + width * .39f, r.Y + h * .09f, width * .61f, h * .78f), 92, m.Ready ? tone : s.Label, s.Ink,
                    Numeral, StringAlignment.Far);
                if (h < r.Height)
                    FittedLabel(g, MeterNote(sc, i + 1), new RectangleF(left, r.Y + h, width, r.Height - h - 7), 21, s.Label, Semibold, FontStyle.Bold);
                if (m.Ready) Fill(g, new RectangleF(r.X, r.Bottom - 4, r.Width * m.Level, 4), tone);
            }
        }

        // Daylight instruments: a wide sweep for the present reading, a pin for the recent peak.
        private static void Beacon(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            int cols = sc.Tall ? (sc.Count < 3 ? 1 : 2) : sc.Count == 4 ? 2 : 3;
            RectangleF[] cells = Cells(BoldHeader(sc), sc.Count, cols, 8);
            for (int i = 0; i < cells.Length; i++)
            {
                Meter m = sc.M[i];
                RectangleF r = cells[i];
                Color tone = SignalColor(s, m);
                FillRound(g, r, 18, s.Panel);
                float radius = Math.Min(r.Width * .42f, r.Height * .60f);
                bool extended = r.Height - radius * 1.6f > 118;
                float cx = r.X + r.Width / 2, cy = r.Y + (extended ? radius * 1.18f + 12 : r.Height * .5f + radius * .30f);
                const float start = 158, span = 224;
                var dial = new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2);
                using (var track = new Pen(s.Rule, radius * .135f))
                using (var sweep = new Pen(tone, track.Width))
                using (var tick = new Pen(s.Label, 2))
                {
                    g.DrawArc(track, dial, start, span);
                    if (m.Ready && m.Level * radius > .2f) g.DrawArc(sweep, dial, start, m.Level * span);
                    for (int n = 0; n <= 10; n++)
                    {
                        float angle = start + span * n / 10;
                        g.DrawLine(tick, Polar(cx, cy, radius * .89f, angle), Polar(cx, cy, radius * (n % 5 == 0 ? .79f : .84f), angle));
                    }
                    if (m.Ready && !IsLive(sc.Codes[i]))
                    {
                        float angle = start + span * m.Peak;
                        tick.Color = s.Ink; tick.Width = 4;
                        g.DrawLine(tick, Polar(cx, cy, radius * .91f, angle), Polar(cx, cy, radius * 1.10f, angle));
                    }
                }
                FittedLabel(g, m.Short, new RectangleF(cx - radius * .61f, cy - radius * .59f, radius * 1.22f, radius * .31f),
                    36, s.Label, Numeral, FontStyle.Bold, StringAlignment.Center);
                Readout(g, m, new RectangleF(cx - radius * .76f, cy - radius * .28f, radius * 1.52f, radius * .56f),
                    radius * .68f, s.Ink, tone, Condensed, StringAlignment.Center);
                float y = cy + radius * .32f;
                if (extended)
                {
                    Chip(g, new RectangleF(cx - 55, y + 3, 110, 30), m.State, s.Panel, tone, 20);
                    var graph = RectangleF.FromLTRB(r.X + 17, y + 54, r.Right - 17, r.Bottom - 59);
                    PointF tip;
                    if (Spark(g, m, graph, tone, 3, Fade(tone, 35), out tip) && m.Ready) Dot(g, tone, tip.X, tip.Y, 5);
                    FittedLabel(g, m.Stale ? m.Detail : MeterNote(sc, i), new RectangleF(r.X + 9, r.Bottom - 49, r.Width - 18, 40),
                        22, s.Ink, Semibold, FontStyle.Bold, StringAlignment.Center);
                }
                else if (m.Ready && (m.High || m.Stale))
                    FittedLabel(g, m.State, new RectangleF(r.X + 10, y, r.Width - 20, Math.Min(39, r.Bottom - y - 3)),
                        22, tone, Semibold, FontStyle.Bold, StringAlignment.Center);
            }
        }
    }
}
