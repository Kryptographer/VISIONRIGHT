using System;
using System.Drawing;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // A bounded out-and-back excursion with a dwell at each end, sampled directly from the loop.
        private static float ClockShuttle(float phase)
        {
            float t = Loop(phase, 1, 0);
            t = Math.Max(0, Math.Min(1, (Math.Min(t, 1 - t) - .045f) / .405f));
            return (float)(.5 - .5 * Math.Cos(Math.PI * t));
        }

        private static void ClockReadings(Scene sc, RectangleF area, int columns)
        {
            string valueFace = sc.S.Id == 47 ? Condensed : sc.S.Id == 48 ? Semibold : "Palatino Linotype,Georgia";
            string labelFace = sc.S.Id == 48 ? Semibold : sc.S.Id == 49 ? Condensed : "Consolas";
            RectangleF[] cells = Cells(area, sc.Count, columns, 6);
            for (int i = 0; i < cells.Length; i++)
            {
                RectangleF r = cells[i];
                Meter m = sc.M[i];
                Color signal = m.Ready ? (m.High ? sc.S.Primary : sc.S.Ink) : sc.S.Label;
                Fill(sc.G, new RectangleF(r.X, r.Y, r.Width, 3), sc.S.Rule);
                if (m.Ready)
                {
                    float x = r.X + r.Width * m.Level;
                    Fill(sc.G, new RectangleF(r.X, r.Y, r.Width * m.Level, 3), sc.S.Primary);
                    if (sc.S.Id == 47)
                    {
                        for (int k = 0; k <= 10; k++)
                            Line(sc.G, sc.S.Rule, 1, r.X + k * r.Width / 10, r.Y + 3, r.X + k * r.Width / 10, r.Y + (k % 5 == 0 ? 8 : 5));
                        Line(sc.G, sc.S.Primary, 3, x, r.Y, x, r.Y + 8);
                    }
                    else if (sc.S.Id == 48) Dot(sc.G, sc.S.Ink, x, r.Y + 1, 4);
                    else Shape(sc.G, sc.S.Primary, new PointF(x - 5, r.Y), new PointF(x + 5, r.Y), new PointF(x, r.Y + 8));
                }
                r.Y += 6; r.Height -= 6;
                if (r.Height < 38)
                {
                    float labelWidth = r.Width * .47f;
                    FittedLabel(sc.G, m.Short, new RectangleF(r.X, r.Y, labelWidth - 2, r.Height), 14,
                        sc.S.Label, labelFace, FontStyle.Bold);
                    Readout(sc.G, m, new RectangleF(r.X + labelWidth, r.Y, r.Width - labelWidth, r.Height),
                        22, signal, sc.S.Secondary, valueFace, StringAlignment.Far);
                }
                else
                {
                    float labelH = Math.Min(30, r.Height * .37f);
                    bool plot = m.Ready && m.Runs.Count != 0 && r.Height >= 121 && r.Width >= 146;
                    float plotH = plot ? Math.Min(94, r.Height * .34f) : 0;
                    float valueH = Math.Min(r.Height - labelH - plotH, 73);
                    float y = r.Y + (r.Height - labelH - valueH - plotH) / 2;
                    FittedLabel(sc.G, m.Short, new RectangleF(r.X + 3, y, r.Width - 6, labelH), 18,
                        sc.S.Label, labelFace, FontStyle.Bold);
                    Readout(sc.G, m, new RectangleF(r.X + 4, y + labelH, r.Width - 8, valueH - 5), 45, signal, sc.S.Secondary, valueFace);
                    if (plot)
                    {
                        var chart = new RectangleF(r.X + 4, y + labelH + valueH, r.Width - 8, plotH - 16);
                        Line(sc.G, sc.S.Rule, 1, chart.Left, chart.Bottom, chart.Right, chart.Bottom);
                        PointF head;
                        if (Spark(sc.G, m, chart, sc.S.Secondary, 1.8f, Fade(sc.S.Secondary, 25), out head))
                            Dot(sc.G, sc.S.Secondary, head.X, head.Y, 2.5f);
                        FittedLabel(sc.G, MeterNote(sc, i), new RectangleF(chart.Left, chart.Bottom, chart.Width, 16), 13, sc.S.Label, "Consolas", FontStyle.Bold);
                    }
                }
            }
        }
    }
}
