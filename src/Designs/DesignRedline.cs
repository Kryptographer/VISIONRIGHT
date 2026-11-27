using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Instrument cluster: shift lights, up to two analog dials and a center LCD for the remaining blocks.
        private static void Redline(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            using (var weave = new HatchBrush(HatchStyle.SmallCheckerBoard, Hex(0x141417), Hex(0x0B0B0D))) g.FillRectangle(weave, 0, 0, w, h);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(-w * .1f, -h * .1f, w * 1.2f, h * 1.2f);
                using (var brush = new PathGradientBrush(path) { CenterColor = Color.Transparent, SurroundColors = new[] { Fade(Color.Black, 170) } })
                    g.FillPath(brush, path);
            }
            const float d = 400;
            bool two = sc.Count >= 2;
            RectangleF panel;
            if (sc.Tall)
            {
                Shift(sc, w / 2, 26);
                Tach(sc, sc.M[0], w / 2, 52 + d / 2, d / 2);
                panel = two ? RectangleF.FromLTRB(20, 52 + d + 14, w - 20, h - 52 - d - 14) : RectangleF.FromLTRB(20, 52 + d + 14, w - 20, h - 20);
                if (two) Tach(sc, sc.M[1], w / 2, h - 30 - d / 2, d / 2);
            }
            else
            {
                float cy = h / 2 + 10, r = Math.Min(d, h - 64) / 2;
                Tach(sc, sc.M[0], 24 + r, cy, r);
                if (two) Tach(sc, sc.M[1], w - 24 - r, cy, r);
                panel = RectangleF.FromLTRB(24 + 2 * r + 18, 50, two ? w - 24 - 2 * r - 18 : w - 24, h - 20);
                Shift(sc, panel.X + panel.Width / 2, 24);
            }
            Cockpit(sc, panel);
        }

        private static void Shift(Scene sc, float cx, float cy)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            Meter lead = sc.M[0];
            int lit = lead.Ready ? (int)Math.Round(lead.Level * 15) : 0;
            bool flash = lead.Ready && lead.Level >= .9f, on = Pulse(sc.Phase, 12, .25f) > .5f;
            for (int i = 0; i < 15; i++)
            {
                float x = cx + (i - 7) * 25;
                Color color = i < 5 ? Go : i < 10 ? s.Secondary : s.Primary;
                bool glow = flash ? on : i < lit;
                if (flash) color = s.Primary;
                Dot(g, Hex(0x1C1C20), x, cy, 10);
                if (glow) Dot(g, Fade(color, 70), x, cy, 13);
                Dot(g, glow ? color : Fade(color, 40), x, cy, 7.5f);
                if (glow) Dot(g, Fade(Color.White, 150), x - 2, cy - 2, 2.2f);
            }
        }

        private static void Tach(Scene sc, Meter m, float cx, float cy, float radius)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            Dot(g, Hex(0x2C2C33), cx, cy, radius);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - radius * .95f, cy - radius * .95f, radius * 1.9f, radius * 1.9f);
                using (var brush = new PathGradientBrush(path) { CenterColor = Hex(0x222227), SurroundColors = new[] { Hex(0x09090B) } })
                    g.FillPath(brush, path);
            }
            float band = radius * .82f;
            using (var pen = new Pen(Fade(s.Primary, 200), radius * .07f))
                g.DrawArc(pen, cx - band, cy - band, band * 2, band * 2, 150 + 240 * .9f, 240 * .1f);
            using (var pen = new Pen(s.Ink, 3))
                for (int i = 0; i <= 50; i++)
                {
                    float a = 150 + 240f * i / 50;
                    bool major = i % 5 == 0;
                    pen.Color = i >= 45 ? s.Primary : major ? s.Ink : s.Label;
                    pen.Width = major ? 3 : 1.4f;
                    g.DrawLine(pen, Polar(cx, cy, radius * (major ? .74f : .8f), a), Polar(cx, cy, radius * .88f, a));
                }
            float numeral = radius * .1f;
            for (int k = 0; k <= 10; k++)
            {
                PointF at = Polar(cx, cy, radius * .61f, 150 + 24 * k);
                Center(g, k.ToString(Inv), new RectangleF(at.X - numeral * 1.4f, at.Y - numeral, numeral * 2.8f, numeral * 2), numeral,
                    k >= 9 ? s.Primary : s.Ink, Numeral, FontStyle.Regular);
            }
            string name = m.Short;
            Center(g, name, new RectangleF(cx - radius * .5f, cy - radius * .4f, radius, 20), Math.Min(15, radius * .075f), s.Label, "Consolas", FontStyle.Bold);
            Center(g, "FULL SCALE  " + m.Scale, new RectangleF(cx - radius * .6f, cy + radius * .62f, radius * 1.2f, 16), Math.Min(11, radius * .055f),
                s.Label, "Consolas", FontStyle.Regular);
            var lcd = new RectangleF(cx - radius * .36f, cy + radius * .24f, radius * .72f, radius * .26f);
            FillRound(g, lcd, 6, Hex(0x050506));
            StrokeRound(g, lcd, 6, s.Rule, 1);
            string readout = m.Ready ? m.Full : m.Warming ? "WARM" : "OFF";
            string fitted = readout;
            float rs = Fit(g, ref fitted, "Consolas", FontStyle.Bold, lcd.Height * .55f, 9, lcd.Width - 12);
            Center(g, fitted, lcd, rs, m.High ? s.Primary : s.Secondary, "Consolas", FontStyle.Bold);
            if (m.Ready)
            {
                float peak = 150 + 240 * m.Peak;
                using (var brush = new SolidBrush(s.Secondary))
                    g.FillPolygon(brush, new[] { Polar(cx, cy, radius * .9f, peak), Polar(cx, cy, radius * .98f, peak - 2.5f), Polar(cx, cy, radius * .98f, peak + 2.5f) });
            }
            float jitter = m.Ready ? 1.2f * (float)Math.Sin(2 * Math.PI * 9 * p) : 0;
            float angle = 150 + 240 * (m.Ready ? m.Level : 0) + jitter;
            using (var brush = new SolidBrush(s.Primary))
                g.FillPolygon(brush, new[] { Polar(cx, cy, radius * .84f, angle), Polar(cx, cy, radius * .05f, angle + 90),
                    Polar(cx, cy, radius * .14f, angle + 180), Polar(cx, cy, radius * .05f, angle - 90) });
            Dot(g, Hex(0x2C2C33), cx, cy, radius * .075f);
            Dot(g, s.Primary, cx, cy, radius * .025f);
        }

        private static void Cockpit(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float p = sc.Phase;
            if (r.Width < 120 || r.Height < 120) return;
            FillRound(g, r, 16, Hex(0x0E0E11));
            StrokeRound(g, r, 16, s.Rule, 1.5f);
            using (var brush = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width, 41), Fade(Color.White, 18), Color.Transparent, LinearGradientMode.Vertical))
                g.FillRectangle(brush, r.X + 8, r.Y + 2, r.Width - 16, 40);
            bool left = Pulse(p, 4, 0) > .5f, right = Pulse(p, 4, .5f) > .5f;
            Arrow(g, r.X + 24, r.Y + 30, -1, left ? Go : Fade(Go, 40));
            Arrow(g, r.Right - 24, r.Y + 30, 1, right ? Go : Fade(Go, 40));
            string title = sc.Title.ToUpperInvariant();
            float size = Fit(g, ref title, Condensed, FontStyle.Regular, 30, 14, r.Width - 110);
            Center(g, title, new RectangleF(r.X, r.Y + 12, r.Width, 38), size, s.Ink, Condensed, FontStyle.Regular);
            Center(g, sc.Clock, new RectangleF(r.X, r.Y + 52, r.Width, 40), 32, s.Secondary, "Consolas", FontStyle.Bold);
            Center(g, sc.Date + "  /  " + sc.Blocks, new RectangleF(r.X, r.Y + 92, r.Width, 16), 11, s.Label, "Consolas", FontStyle.Regular);
            var body = RectangleF.FromLTRB(r.X + 20, r.Y + 122, r.Right - 20, r.Bottom - 16);
            if (body.Height < 30) return;
            if (sc.Count <= 2)
            {
                RectangleF[] cells = Cells(body, sc.Count, 1, 12);
                Color[] tints = { s.Primary, s.Secondary };
                for (int i = 0; i < sc.Count; i++)
                {
                    Meter m = sc.M[i];
                    Write(g, m.Short + "  /  60 S", cells[i].X, cells[i].Y, 11, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                    var plot = RectangleF.FromLTRB(cells[i].X, cells[i].Y + 18, cells[i].Right, cells[i].Bottom);
                    using (var pen = new Pen(s.Rule) { DashStyle = DashStyle.Dot }) g.DrawLine(pen, plot.X, plot.Bottom, plot.Right, plot.Bottom);
                    PointF head;
                    if (Spark(g, m, plot, tints[i], 2, Fade(tints[i], 34), out head)) Dot(g, tints[i], head.X, head.Y, 3.5f);
                }
                return;
            }
            int rows = sc.Count - 2;
            float rowH = Math.Min(110, body.Height / rows);
            for (int i = 0; i < rows; i++)
            {
                Meter m = sc.M[i + 2];
                float y = body.Y + i * rowH;
                Write(g, m.Short, body.X, y + 2, 12, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Near);
                float unitW = m.Unit.Length == 0 ? 0 : Write(g, m.Unit, body.Right, y + 6, 11, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far) + 3;
                Write(g, m.Value, body.Right - unitW, y - 1, 19, m.Ready ? s.Ink : s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
                float segY = y + 24, segH = Math.Max(6, Math.Min(14, rowH - 34)), segW = (body.Width - 19 * 3) / 20;
                int on = m.Ready ? (int)Math.Round(m.Level * 20) : 0;
                for (int k = 0; k < 20; k++)
                {
                    Color c = k < 12 ? Go : k < 17 ? s.Secondary : s.Primary;
                    Fill(g, new RectangleF(body.X + k * (segW + 3), segY, segW, segH), k < on ? c : Fade(c, 26));
                }
                float spare = y + rowH - (segY + segH) - 14;
                if (spare < 24) continue;
                PointF head;
                if (Spark(g, m, new RectangleF(body.X, segY + segH + 8, body.Width, spare - 4), s.Secondary, 1.6f, Fade(s.Secondary, 22), out head))
                    Dot(g, s.Secondary, head.X, head.Y, 3);
            }
        }

        private static void Arrow(Graphics g, float cx, float cy, int direction, Color color)
        {
            using (var brush = new SolidBrush(color))
                g.FillPolygon(brush, new[] { new PointF(cx + 10 * direction, cy), new PointF(cx - 2 * direction, cy - 10),
                    new PointF(cx - 2 * direction, cy - 4), new PointF(cx - 10 * direction, cy - 4), new PointF(cx - 10 * direction, cy + 4),
                    new PointF(cx - 2 * direction, cy + 4), new PointF(cx - 2 * direction, cy + 10) });
        }
    }
}
