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

        private static string FieldValue(Scene sc, Meter m)
        {
            return sc.Live ? ReadingLabel(m) : "NO FEED";
        }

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
                Color ink = !sc.Live || !m.Ready ? s.Label : m.High ? s.Primary : s.Ink;
                bool flat = r.Height < 50;
                if (diode)
                {
                    Fill(g, r, s.Panel);
                    Dot(g, sc.Live && m.Ready ? s.Primary : s.Rule, r.Left + 8, r.Y + 9, 2.5f);
                }
                else
                {
                    Line(g, s.Rule, 1, r.X, r.Y + 1, r.Right, r.Y + 1);
                    if (shutter) Fill(g, new RectangleF(r.X, r.Y, 13, 3), m.Ready ? s.Primary : s.Rule);
                }
                float x = r.X + (diode ? 15 : 3), width = r.Right - x - 5;
                string text = FieldValue(sc, m), face = diode ? FieldMono : shutter ? FieldGrot : FieldNarrow;
                if (flat)
                {
                    float split = Math.Min(width * .46f, 93);
                    FittedLabel(g, m.Short, new RectangleF(x, r.Y + 2, split - 2, r.Height - 3), 13, s.Label, FieldNarrow, FontStyle.Bold);
                    FittedLabel(g, text, new RectangleF(x + split, r.Y + 2, width - split, r.Height - 3),
                        17, ink, face, FontStyle.Bold, StringAlignment.Far);
                    continue;
                }
                bool plot = r.Height > 102 && r.Width > 105;
                float plotH = plot ? Math.Min(75, r.Height * .29f) : 0;
                float labelH = Math.Min(25, r.Height * .34f), valueH = Math.Min(53, r.Height - labelH - plotH - 5);
                float top = r.Y + (r.Height - labelH - valueH - plotH) * .5f;
                FittedLabel(g, m.Short, new RectangleF(x, top, width, labelH), 15, s.Label, FieldNarrow, FontStyle.Bold);
                FittedLabel(g, text, new RectangleF(x, top + labelH, width, valueH), 30, ink, face, FontStyle.Bold);
                if (plot)
                {
                    RectangleF band = new RectangleF(x + 1, top + labelH + valueH + 3, width - 2, plotH - 6);
                    Line(g, s.Rule, 1, band.X, band.Bottom, band.Right, band.Bottom);
                    if (sc.Live && m.Ready && m.Runs.Count > 0)
                    {
                        PointF head;
                        Spark(g, m, band, s.Secondary, 1.8f, Fade(s.Secondary, 15), out head);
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
