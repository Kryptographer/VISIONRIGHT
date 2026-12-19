using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private const string FieldGrot = "Arial Black,Segoe UI Black,Arial";
        private const string FieldNarrow = "Bahnschrift SemiCondensed,Bahnschrift,Arial Narrow,Arial";
        private const string FieldMono = "Consolas,Lucida Console";

        private static void FieldReadings(Scene sc, RectangleF area, int columns)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            bool diode = s.Id == 55, shutter = s.Id == 56;
            RectangleF[] cells = Cells(area, sc.Count, columns, diode ? 5 : 6);
            for (int i = 0; i < cells.Length; i++)
            {
                RectangleF r = cells[i];
                Meter m = sc.M[i];
                Color ink = !m.Ready ? s.Label : m.High || m.Stale ? s.Primary : s.Ink;
                bool flat = r.Height < 50;
                if (diode)
                {
                    Fill(g, r, s.Panel);
                    for (int j = 0; j < 5; j++)
                        Dot(g, m.Ready && j < m.Level * 5 ? s.Primary : s.Rule, r.Left + 9,
                            r.Bottom - (j + 1) * r.Height / 6, Math.Min(3.6f, r.Height / 15));
                }
                else
                {
                    Line(g, s.Rule, 1, r.X, r.Y + 1, r.Right, r.Y + 1);
                    if (m.Ready)
                    {
                        float end = r.X + r.Width * m.Level;
                        if (shutter) Fill(g, new RectangleF(r.X, r.Y, end - r.X, 4), s.Primary);
                        else
                        {
                            for (int j = 0; j < 10; j++)
                                Fill(g, new RectangleF(r.X + r.Width * j / 10, r.Y, r.Width * .084f, 4), j < 10 * m.Level ? s.Primary : s.Rule);
                        }
                    }
                }
                float x = r.X + (diode ? 15 : 3), width = r.Right - x - 5;
                string face = diode ? FieldMono : shutter ? FieldGrot : FieldNarrow;
                if (flat)
                {
                    float split = Math.Min(width * .46f, 93);
                    FittedLabel(g, m.Short, new RectangleF(x, r.Y + 2, split - 2, r.Height - 3), 13, s.Label, FieldNarrow, FontStyle.Bold);
                    Readout(g, m, new RectangleF(x + split, r.Y + 5, width - split, r.Height - 7),
                        23, ink, s.Secondary, face, StringAlignment.Far);
                    continue;
                }
                bool plot = r.Height > 102 && r.Width > 105;
                float plotH = plot ? Math.Min(75, r.Height * .29f) : 0;
                float labelH = Math.Min(27, r.Height * .34f), valueH = Math.Min(54, r.Height - labelH - plotH - 9);
                float top = r.Y + (r.Height - labelH - valueH - plotH) * .5f;
                FittedLabel(g, m.Short, new RectangleF(x, top, width, labelH), 19, s.Label, FieldNarrow, FontStyle.Bold);
                Readout(g, m, new RectangleF(x, top + labelH, width, valueH), 40, ink, s.Secondary, face);
                if (plot)
                {
                    RectangleF band = new RectangleF(x + 1, top + labelH + valueH + 3, width - 2, plotH - 6);
                    Line(g, s.Rule, 1, band.X, band.Bottom, band.Right, band.Bottom);
                    if (m.Ready && m.Runs.Count > 0)
                    {
                        PointF head;
                        if (Spark(g, m, band, s.Secondary, 2.4f, Fade(s.Secondary, 42), out head))
                            Dot(g, s.Primary, head.X, head.Y, 3.4f);
                    }
                    else
                        FittedLabel(g, "NO TRACE", band, 10, s.Label, FieldMono, FontStyle.Regular);
                }
            }
        }

        // Fit the actual outline, not the line box, to the metal type bed.
        private static void FieldDie(Graphics g, char digit, RectangleF seat, Color ink)
        {
            using (var type = Type(FieldGrot, 64, FontStyle.Regular))
            using (var family = type.FontFamily)
            using (var path = new GraphicsPath())
            using (var brush = new SolidBrush(ink))
            using (var format = StringFormat.GenericTypographic)
            using (var fit = new Matrix())
            {
                path.AddString(digit.ToString(), family, (int)type.Style, 72, PointF.Empty, format);
                RectangleF b = path.GetBounds();
                float w = seat.Width * (digit == '1' ? .68f : 1);
                fit.Translate(seat.X + (seat.Width - w) / 2, seat.Y);
                fit.Scale(w / b.Width, seat.Height / b.Height);
                fit.Translate(-b.X, -b.Y);
                path.Transform(fit);
                g.FillPath(brush, path);
            }
        }
    }
}
