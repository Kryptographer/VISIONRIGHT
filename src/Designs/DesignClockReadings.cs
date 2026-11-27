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
            string valueFace = sc.S.Id == 47 ? Condensed : sc.S.Id == 48 ? Thin : "Palatino Linotype,Georgia";
            FontStyle valueStyle = sc.S.Id == 47 ? FontStyle.Bold : FontStyle.Regular;
            string labelFace = sc.S.Id == 48 ? Semibold : sc.S.Id == 49 ? Condensed : "Consolas";
            RectangleF[] cells = Cells(area, sc.Count, columns, 6);
            for (int i = 0; i < cells.Length; i++)
            {
                RectangleF r = cells[i];
                Meter m = sc.M[i];
                Color signal = m.Ready ? (m.High ? sc.S.Primary : sc.S.Ink) : sc.S.Label;
                string value = sc.Live ? ReadingLabel(m) : "NO FEED";
                Fill(sc.G, new RectangleF(r.X, r.Y, r.Width, 1), sc.S.Rule);
                if (r.Height < 38)
                {
                    float labelWidth = r.Width * .47f;
                    FittedLabel(sc.G, m.Short, new RectangleF(r.X, r.Y, labelWidth - 2, r.Height), 14,
                        sc.S.Label, labelFace, FontStyle.Bold);
                    FittedLabel(sc.G, value, new RectangleF(r.X + labelWidth, r.Y, r.Width - labelWidth, r.Height),
                        16, signal, valueFace, valueStyle, StringAlignment.Far);
                }
                else
                {
                    float labelH = Math.Min(30, r.Height * .43f);
                    float valueH = Math.Min(r.Height - labelH, 65);
                    bool plot = sc.Count < 4 && m.Ready && m.Runs.Count != 0 && r.Height >= 135 && r.Width >= 160;
                    float plotH = plot ? Math.Min(94, r.Height * .32f) : 0;
                    float y = r.Y + (r.Height - labelH - valueH - plotH) / 2;
                    FittedLabel(sc.G, m.Short, new RectangleF(r.X + 3, y, r.Width - 6, labelH), 15,
                        sc.S.Label, labelFace, FontStyle.Bold);
                    FittedLabel(sc.G, value, new RectangleF(r.X + 3, y + labelH, r.Width - 6, valueH),
                        Math.Min(34, valueH * .77f), signal, valueFace, valueStyle);
                    if (plot)
                    {
                        var chart = new RectangleF(r.X + 4, y + labelH + valueH, r.Width - 8, plotH - 16);
                        Line(sc.G, sc.S.Rule, 1, chart.Left, chart.Bottom, chart.Right, chart.Bottom);
                        PointF head;
                        if (Spark(sc.G, m, chart, sc.S.Secondary, 1.8f, Fade(sc.S.Secondary, 25), out head))
                            Dot(sc.G, sc.S.Secondary, head.X, head.Y, 2.5f);
                        Write(sc.G, "60 s", chart.Left, chart.Bottom + 1, 11, sc.S.Label, "Consolas", FontStyle.Regular,
                            StringAlignment.Near);
                    }
                }
            }
        }
    }
}
