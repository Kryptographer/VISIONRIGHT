using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Visionright
{
    // Native widgets for the weather and market blocks, shared by every live design. Each cell draws inside its rectangle:
    // a ruled tag row, then large editorial type and a chart that scale with the space they are given.
    internal sealed partial class TelemetryDashboard
    {
        private const string LocoDisplay = "Bahnschrift SemiBold Condensed,Bahnschrift Condensed,Arial Narrow,Segoe UI Black";
        private const string LocoWide = "Segoe UI Black,Arial Black,Segoe UI Semibold";
        private const string LocoText = "Bahnschrift SemiBold,Bahnschrift,Segoe UI Semibold,Segoe UI";
        private const string LocoMono = "Cascadia Mono,Consolas";

        private struct Palette
        {
            internal Color Bg, Panel, Ink, Dim, Rule, Hot, Cool, Up, Down;
            internal bool Dark;
        }

        private static Palette PaletteOf(Skin s)
        {
            bool dark = s.Background.GetBrightness() < .5f;
            return new Palette { Bg = s.Background, Panel = s.Panel, Ink = s.Ink, Dim = s.Label, Rule = s.Rule, Hot = s.Primary, Cool = s.Secondary,
                Up = dark ? Hex(0x4BE7A7) : Hex(0x03683B), Down = dark ? Hex(0xFF7979) : Hex(0xB52822), Dark = dark };
        }

        private static float Ease(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t < .5f ? 4 * t * t * t : 1 - (float)Math.Pow(-2 * t + 2, 3) / 2;
        }

        // ---- Type placed by capital height, so a baseline sits where the layout says it does ----

        private static readonly Dictionary<string, float[]> CapCache = new Dictionary<string, float[]>();

        // { distance from the layout top to the top of a capital, capital height }, both as a fraction of the font size.
        private static float[] CapOf(string families, FontStyle style)
        {
            string key = families + "|" + (int)style;
            lock (TypeGate)
            {
                float[] cap;
                if (CapCache.TryGetValue(key, out cap)) return cap;
                using (var font = Type(families, 100, style))
                using (var path = new GraphicsPath())
                {
                    path.AddString("H", font.FontFamily, (int)font.Style, 100, PointF.Empty, StringFormat.GenericTypographic);
                    RectangleF b = path.GetBounds();
                    cap = new[] { b.Top / 100, b.Height / 100 };
                }
                CapCache[key] = cap;
                return cap;
            }
        }

        private static StringFormat Tight()
        {
            var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();
            fmt.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.NoClip | StringFormatFlags.MeasureTrailingSpaces;
            fmt.Trimming = StringTrimming.None;
            return fmt;
        }

        // One line whose capitals start at `top`; returns its width.
        private static float Print(Graphics g, string text, float x, float top, float px, Color color, string families, FontStyle style,
            StringAlignment align)
        {
            if (String.IsNullOrEmpty(text) || px < 2) return 0;
            float[] cap = CapOf(families, style);
            using (var font = Type(families, px, style))
            using (var brush = new SolidBrush(color))
            using (var fmt = Tight())
            {
                float width = g.MeasureString(text, font, PointF.Empty, fmt).Width;
                float left = align == StringAlignment.Far ? x - width : align == StringAlignment.Center ? x - width / 2 : x;
                g.DrawString(text, font, brush, left, top - cap[0] * px, fmt);
                return width;
            }
        }

        private static float Span(Graphics g, string text, float px, string families, FontStyle style)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            using (var font = Type(families, px, style))
            using (var fmt = Tight()) return g.MeasureString(text, font, PointF.Empty, fmt).Width;
        }

        // Shrinks the size, then trims with an ellipsis, so the line never exceeds `width`. Returns the size used.
        private static float Shrink(Graphics g, ref string text, string families, FontStyle style, float px, float min, float width)
        {
            if (text == null) text = "";
            float size = px;
            while (size > min && Span(g, text, size, families, style) > width) size -= Math.Max(.5f, size * .04f);
            size = Math.Max(min, size);
            if (Span(g, text, size, families, style) <= width) return size;
            string cut = text;
            while (cut.Length > 1)
            {
                cut = cut.Substring(0, cut.Length - 1).TrimEnd();
                if (cut.Length > 0 && Char.IsHighSurrogate(cut[cut.Length - 1])) cut = cut.Substring(0, cut.Length - 1);
                if (Span(g, cut + "\u2026", size, families, style) <= width) break;
            }
            text = cut + "\u2026";
            return size;
        }

        // Glyph outlines scaled so a capital (or a digit) is `height` tall, or narrower if `maxWidth` demands, with the capital line
        // at `top`. Sizing by cap height keeps a lone hyphen or comma small instead of blowing it up to fill the box.
        private static RectangleF Big(Graphics g, string text, float x, float top, float height, float maxWidth, Color color, string families,
            FontStyle style, StringAlignment align, bool outline = false, float stroke = 2)
        {
            if (String.IsNullOrEmpty(text) || height < 2) return RectangleF.Empty;
            float[] cap = CapOf(families, style);
            using (var font = Type(families, 100, style))
            using (var path = new GraphicsPath())
            {
                path.AddString(text, font.FontFamily, (int)font.Style, 100, PointF.Empty, StringFormat.GenericTypographic);
                path.FillMode = FillMode.Winding;
                RectangleF b = path.GetBounds();
                if (b.Width < .5f || b.Height < .5f) return RectangleF.Empty;
                float s = height / (cap[1] * 100);
                if (maxWidth > 0 && b.Width * s > maxWidth) s = maxWidth / b.Width;
                float w = b.Width * s, h = cap[1] * 100 * s;
                float left = align == StringAlignment.Far ? x - w : align == StringAlignment.Center ? x - w / 2 : x;
                using (var m = new Matrix())
                {
                    m.Translate(-b.X, -cap[0] * 100);
                    m.Scale(s, s, MatrixOrder.Append);
                    m.Translate(left, top, MatrixOrder.Append);
                    path.Transform(m);
                }
                if (outline) using (var pen = new Pen(color, stroke) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
                else using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
                return new RectangleF(left, top, w, h);
            }
        }

        private static string Upper(string text) { return (text ?? "").ToUpperInvariant(); }

        // Stat block: small mono label over a display value.
        private static void Stat(Graphics g, Palette k, float x, float y, float width, string label, string value, float labelPx, float valuePx)
        {
            float size = Shrink(g, ref value, LocoDisplay, FontStyle.Regular, valuePx, 8, width);
            labelPx = Shrink(g, ref label, LocoMono, FontStyle.Bold, labelPx, 9, width);
            Print(g, label, x, y, labelPx, k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Near);
            Print(g, value, x, y + labelPx * 1.27f, size, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
        }

        private static void Chip(Graphics g, RectangleF r, string text, Color fg, Color bg, float px)
        {
            Fill(g, r, bg);
            float[] cap = CapOf(LocoMono, FontStyle.Bold);
            Print(g, text, r.X + r.Width / 2, r.Y + (r.Height - cap[1] * px) / 2, px, fg, LocoMono, FontStyle.Bold, StringAlignment.Center);
        }

        // ---- Time at the place ----

        private static TimeSpan PlaceOffset(LiveSnapshot live)
        {
            if (live.Hourly != null && live.Hourly.Length > 0) return live.Hourly[0].Start.Offset;
            if (live.Forecast != null && live.Forecast.Length > 0) return live.Forecast[0].Start.Offset;
            return TimeZoneInfo.Local.GetUtcOffset(live.Clock);
        }
        private static DateTime PlaceTime(LiveSnapshot live, DateTime utc) { return utc + PlaceOffset(live); }

        // ---- State of each feed ----

        private static LiveState CellState(LiveSnapshot live, int kind)
        {
            DateTime now = live.Clock;
            switch (kind)
            {
                case 0: case 5: return Weather(live, live.ObservationInfo);
                case 1: return Weather(live, live.HourlyInfo);
                case 2: return Weather(live, live.ForecastInfo);
                case 3: return Weather(live, live.RadarInfo);
                case 4: return Weather(live, live.AlertsInfo);
                case 12:
                {
                    LiveState worst = LiveState.Live;
                    if (live.Quotes.Length == 0) return LiveState.Waiting;
                    foreach (QuoteSlot slot in live.Quotes)
                    {
                        LiveState s = slot.Info.StateAt(now);
                        if (s == LiveState.Offline && worst != LiveState.Live) continue;
                        if (s != LiveState.Live) worst = s;
                    }
                    return worst;
                }
                default:
                {
                    QuoteSlot slot = live.Slot(kind - 6);
                    return slot == null ? LiveState.Waiting : slot.Info.StateAt(now);
                }
            }
        }
        private static LiveState Weather(LiveSnapshot live, FeedInfo info)
        {
            if (!live.HasPlace) return LiveState.Waiting;
            if (live.Place == null) return live.PlaceInfo.StateAt(live.Clock);
            return info.StateAt(live.Clock);
        }

        // Null when the data can be drawn; otherwise the two lines the cell shows in its place.
        private static string[] WxGate(LiveSnapshot live, FeedInfo info, bool have)
        {
            if (!live.HasPlace) return new[] { "SET A PLACE", "Studio > Telemetry > Live data > Place" };
            if (have) return null;
            FeedInfo p = live.Place == null ? live.PlaceInfo : info;
            if (p.StateAt(live.Clock) == LiveState.Offline || p.Problem != null) return new[] { "OFFLINE", p.Problem ?? "No connection." };
            return new[] { "LOADING", "National Weather Service" };
        }

        private static string[] QuoteGate(QuoteSlot slot, DateTime now)
        {
            if (slot == null) return new[] { "ADD A SYMBOL", "Studio > Telemetry > Live data > Watchlist" };
            if (slot.Data != null) return null;
            if (slot.Info.StateAt(now) == LiveState.Offline) return new[] { "OFFLINE", slot.Info.Problem ?? "No connection." };
            return new[] { "LOADING", slot.Symbol + "  /  Yahoo Finance" };
        }

        private static void StateDot(Scene sc, Palette k, float x, float y, LiveState state)
        {
            Color color = state == LiveState.Live ? k.Up : state == LiveState.Stale ? k.Hot : state == LiveState.Offline ? k.Down : k.Dim;
            if (state == LiveState.Live)
            {
                float t = Loop(sc.Phase, 3, 0);
                using (var pen = new Pen(Fade(color, (int)(170 * (1 - t))), 1.5f)) sc.G.DrawEllipse(pen, x - 3 - 5 * t, y - 3 - 5 * t, 6 + 10 * t, 6 + 10 * t);
            }
            Dot(sc.G, color, x, y, 3);
        }

        // Rule, index and title along the top of a cell. Returns the area beneath.
        private static RectangleF CellHead(Scene sc, Palette k, RectangleF r, int ordinal, string title, LiveState state, string right)
        {
            Graphics g = sc.G;
            Line(g, k.Rule, 1, r.X, r.Y + .5f, r.Right, r.Y + .5f);
            float y = r.Y + 10;
            float w = r.Width > 280 ? 33 : 26;
            Chip(g, new RectangleF(r.X, r.Y + 4, w, 22), ordinal.ToString("00", Inv), k.Bg, k.Hot, w > 28 ? 16 : 14);
            string label = Upper(title);
            float edge = r.Right;
            if (state != LiveState.Waiting || right.Length > 0)
            {
                StateDot(sc, k, edge - 4, y + 4, state);
                edge -= 14;
            }
            if (right.Length > 0)
            {
                float px = Shrink(g, ref right, LocoMono, FontStyle.Bold, r.Width < 280 ? 11 : 14, 10, r.Width * .42f);
                edge -= Print(g, right, edge, y + 1, px, state == LiveState.Stale ? k.Hot : k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Far) + 25;
            }
            float room = Math.Max(14, edge - r.X - w - 9);
            float labelPx = Shrink(g, ref label, LocoText, FontStyle.Bold, 17, 12, room);
            Print(g, label, r.X + w + 8, y, labelPx, k.Ink, LocoText, FontStyle.Bold, StringAlignment.Near);
            return RectangleF.FromLTRB(r.X, r.Y + 32, r.Right, r.Bottom);
        }

        private static string Freshness(LiveState state, FeedInfo info, DateTime now, string live)
        {
            switch (state)
            {
                case LiveState.Live: return live;
                case LiveState.Stale: return "STALE " + info.Age(now);
                case LiveState.Offline: return "OFFLINE";
                default: return "LOADING";
            }
        }

        private static void CellMessage(Scene sc, Palette k, RectangleF r, string[] lines)
        {
            Graphics g = sc.G;
            float u = Math.Max(.6f, Math.Min(1.6f, Math.Min(r.Width / 360f, r.Height / 170f)));
            string title = lines[0], hint = lines[1];
            float size = Shrink(g, ref title, LocoDisplay, FontStyle.Regular, 46 * u, 14, r.Width - 8);
            float cap = CapOf(LocoDisplay, FontStyle.Regular)[1] * size;
            float top = r.Y + Math.Max(4, (r.Height - cap - 30 * u) / 2);
            Print(g, title, r.X, top, size, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            string h = hint;
            float hs = Shrink(g, ref h, LocoText, FontStyle.Regular, Math.Max(15, 15 * u), 12, r.Width - 8);
            Print(g, h, r.X, top + cap + 12 * u, hs, k.Dim, LocoText, FontStyle.Regular, StringAlignment.Near);
        }

        // ---- Charts ----

        private static void SmoothLine(Graphics g, PointF[] pts, Color line, float width, RectangleF area, Color fillTop, Color fillBottom)
        {
            if (pts.Length < 2) return;
            using (var path = new GraphicsPath())
            {
                path.AddCurve(pts, .35f);
                if (fillTop.A > 0 || fillBottom.A > 0)
                    using (var fill = new GraphicsPath())
                    {
                        fill.AddCurve(pts, .35f);
                        fill.AddLine(pts[pts.Length - 1].X, pts[pts.Length - 1].Y, pts[pts.Length - 1].X, area.Bottom);
                        fill.AddLine(pts[pts.Length - 1].X, area.Bottom, pts[0].X, area.Bottom);
                        fill.CloseFigure();
                        using (var brush = new LinearGradientBrush(new RectangleF(area.X, area.Y - 1, area.Width, area.Height + 2), fillTop, fillBottom, 90f))
                            g.FillPath(brush, fill);
                    }
                using (var pen = new Pen(line, width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawPath(pen, path);
            }
        }

        private static void Dashed(Graphics g, Color color, float x1, float y, float x2)
        {
            using (var pen = new Pen(color, 1) { DashStyle = DashStyle.Dash, DashPattern = new[] { 3f, 4f } }) g.DrawLine(pen, x1, y, x2, y);
        }

        // ---- Sensor cell: a PC block drawn in the same language ----

        private static void MeterCell(Scene sc, Palette k, Meter m, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveState state = m.Ready ? LiveState.Live : m.Warming ? LiveState.Waiting : LiveState.Offline;
            RectangleF c = CellHead(sc, k, r, ordinal, m.Name, state, m.Ready && m.High ? "HIGH" : "");
            bool wide = c.Width > c.Height * 1.9f;
            float nameH = Math.Min(38, c.Height * .23f), width = wide ? c.Width * .45f : c.Width;
            float numH = wide ? c.Height - nameH - 5 : c.Height * .47f;
            Readout(g, m, new RectangleF(c.X, c.Y, width, numH), 238, m.High ? k.Hot : k.Ink, k.Hot, LocoDisplay);
            FittedLabel(g, m.Detail, new RectangleF(c.X, c.Y + numH, width, nameH), 21, k.Dim, LocoText, FontStyle.Regular);
            RectangleF plot = wide ? new RectangleF(c.X + c.Width * .48f, c.Y + 8, c.Width * .52f, c.Height - 12)
                : RectangleF.FromLTRB(c.X, c.Y + numH + nameH + 4, c.Right, c.Bottom - 2);
            Sparkline(sc, k, m, plot, k.Hot);
        }

        // Filled trace from a meter's runs, with a pulsing head and a faint floor line.
        private static void Sparkline(Scene sc, Palette k, Meter m, RectangleF plot, Color color)
        {
            Graphics g = sc.G;
            if (plot.Height < 12 || plot.Width < 30) return;
            Line(g, k.Rule, 1, plot.X, plot.Bottom - .5f, plot.Right, plot.Bottom - .5f);
            RectangleF inner = RectangleF.FromLTRB(plot.X, plot.Y + 3, plot.Right - 4, plot.Bottom - 3);
            PointF head;
            if (Spark(g, m, inner, color, 2, Fade(color, k.Dark ? 38 : 48), out head))
            {
                float pulse = Loop(sc.Phase, 3, 0);
                using (var pen = new Pen(Fade(color, (int)(150 * (1 - pulse))), 1.5f)) g.DrawEllipse(pen, head.X - 4 - 6 * pulse, head.Y - 4 - 6 * pulse, 8 + 12 * pulse, 8 + 12 * pulse);
                Dot(g, color, head.X, head.Y, 3.4f);
            }
        }

        // ---- Weather: now ----

        private static void WxNowCell(Scene sc, Palette k, RectangleF r, int ordinal, bool hero = false)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            WxObservation o = live.Observation;
            bool metric = live.Settings.Metric;
            LiveState state = CellState(live, 0);
            string when = o == null ? "" : PlaceTime(live, o.TimeUtc).ToString("HH:mm", Inv);
            string name = live.Place == null ? "Weather now" : (r.Width < 330 ? "" : "Now  /  ") + live.Place.Label;
            RectangleF c = CellHead(sc, k, r, ordinal, name, state,
                state == LiveState.Live ? o == null ? "" : o.Station + "  " + when : Freshness(state, live.ObservationInfo, live.Clock, ""));
            string[] gate = WxGate(live, live.ObservationInfo, o != null);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            float u = Math.Max(.55f, Math.Min(2f, Math.Min(c.Width / 380f, c.Height / 260f)));
            bool wide = c.Width > c.Height * 1.55f;
            string temp = Degrees(o.TempC, metric);
            float numH = Math.Min(c.Height * (wide ? .6f : hero ? .6f : .46f), c.Width * (wide ? .27f : hero ? .64f : .5f));
            float bob = sc.Animated ? 1.5f * (float)Math.Sin(2 * Math.PI * sc.Phase * 2) : 0;
            float unitPx = Math.Max(18, numH * .30f);
            string unit = Double.IsNaN(o.TempC) ? "" : TempUnit(metric);
            float width = c.Width * (wide ? .44f : .96f) - Span(g, unit, unitPx, LocoDisplay, FontStyle.Regular) - 8;
            RectangleF n = Big(g, temp, c.X, c.Y + 8 + bob, numH, Math.Max(12, width), k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            Print(g, unit, n.Right + 6, n.Y + 2, unitPx, k.Hot, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            string cond = Upper(o.Text.Length > 0 ? o.Text : "Observed");
            float below = n.Bottom + 12 * u;
            float condPx = Shrink(g, ref cond, LocoDisplay, FontStyle.Regular, Math.Min(wide ? 46 : 34 * u + 6, numH * .3f), 12, wide ? c.Width * .42f : c.Width);
            Print(g, cond, c.X, below, condPx, k.Hot, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            below += CapOf(LocoDisplay, FontStyle.Regular)[1] * condPx + 14 * u;
            var facts = new List<string[]>();
            if (!Double.IsNaN(o.FeelsC)) facts.Add(new[] { "FEELS", Degrees(o.FeelsC, metric) + "\u00B0" });
            facts.Add(new[] { "WIND", WindText(o, metric) });
            if (!Double.IsNaN(o.Humidity)) facts.Add(new[] { "HUMIDITY", Math.Round(o.Humidity).ToString("0", Inv) + "%" });
            WxDay[] days = live.Days();
            if (days.Length > 0 && !Double.IsNaN(days[0].HighF)) facts.Add(new[] { "HIGH / LOW", ForecastTemp(days[0].HighF, metric) + " / " + ForecastTemp(days[0].LowF, metric) });
            if (wide)
            {
                float gx = c.X + c.Width * .47f, gw = (c.Right - gx - 12) / 2, gy = c.Y + 9;
                float step = Math.Min((c.Height - 9) / 2, 142);
                for (int i = 0; i < facts.Count && i < 4; i++)
                {
                    float cx = gx + (i % 2) * (gw + 12), cy = gy + (i / 2) * step;
                    Line(g, k.Rule, 1, cx, cy - 6, cx + gw, cy - 6);
                    Stat(g, k, cx, cy, gw, facts[i][0], facts[i][1], Math.Min(20, Math.Max(12, step * .22f)), Math.Min(58, step * .51f));
                }
                return;
            }
            bool twoRows = c.Bottom - below >= 102;
            int columns = Math.Min(twoRows ? 2 : 3, facts.Count);
            float fw = (c.Width - 12 * (columns - 1)) / columns;
            float rowH = Math.Min(127, (c.Bottom - below) / (twoRows ? 2 : 1));
            for (int i = 0; i < facts.Count && i < (twoRows ? 4 : 3) && rowH > 25; i++)
                Stat(g, k, c.X + i % columns * (fw + 12), below + i / columns * rowH, fw, facts[i][0], facts[i][1],
                    Math.Min(20, Math.Max(11, rowH * .24f)), Math.Min(57, rowH * .54f));
        }

        // ---- Weather: hourly ----

        private static void WxHourlyCell(Scene sc, Palette k, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            bool metric = live.Settings.Metric;
            LiveState state = CellState(live, 1);
            RectangleF c = CellHead(sc, k, r, ordinal, r.Width > 345 ? "Next 24 hours  /  Rain %" : "24 h / Rain %",
                state, Freshness(state, live.HourlyInfo, live.Clock, "NWS HOURLY"));
            string[] gate = WxGate(live, live.HourlyInfo, live.Hourly != null && live.Hourly.Length > 1);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            int n = Math.Min(24, live.Hourly.Length);
            double lo = Double.MaxValue, hi = Double.MinValue;
            int loAt = 0, hiAt = 0;
            for (int i = 0; i < n; i++)
            {
                double t = live.Hourly[i].TempF;
                if (Double.IsNaN(t)) continue;
                if (t < lo) { lo = t; loAt = i; }
                if (t > hi) { hi = t; hiAt = i; }
            }
            if (lo > hi) { CellMessage(sc, k, c, new[] { "NO DATA", "The forecast has no temperatures." }); return; }
            float u = Math.Max(.6f, Math.Min(1.8f, Math.Min(c.Width / 420f, c.Height / 220f)));
            float headH = Math.Min(c.Height * .38f, 71 * u);
            string high = "HIGH  " + DegreesF(hi, metric) + TempUnit(metric) + "   " + Upper(live.Hourly[hiAt].Start.ToString("h tt", Inv));
            string low = "LOW  " + DegreesF(lo, metric) + TempUnit(metric) + "   " + Upper(live.Hourly[loAt].Start.ToString("h tt", Inv));
            FittedLabel(g, high, new RectangleF(c.X, c.Y, c.Width * .49f, headH), 26, k.Ink, LocoText, FontStyle.Bold);
            FittedLabel(g, low, new RectangleF(c.X + c.Width * .51f, c.Y, c.Width * .49f, headH), 26, k.Ink, LocoText, FontStyle.Bold, StringAlignment.Far);
            RectangleF plot = RectangleF.FromLTRB(c.X + 6, c.Y + headH + 2, c.Right - 7, c.Bottom - 22);
            if (plot.Height < 24) return;
            float barH = plot.Height * .24f;
            RectangleF lineArea = RectangleF.FromLTRB(plot.X, plot.Y + 4, plot.Right, plot.Bottom - barH - 6);
            double pad = Math.Max(2, (hi - lo) * .12);
            using (var pen = new Pen(Fade(k.Rule, 200), 1))
                for (int i = 0; i <= 4; i++) g.DrawLine(pen, plot.X, lineArea.Y + lineArea.Height * i / 4, plot.Right, lineArea.Y + lineArea.Height * i / 4);
            float reveal = sc.Animated ? .55f + .45f * Ease(Loop(sc.Phase, 1, 0) * 1.6f) : 1;
            var run = new List<PointF>();
            for (int i = 0; i < n; i++)
            {
                double t = live.Hourly[i].TempF;
                if (!Double.IsNaN(t))
                {
                    var p = new PointF(plot.X + plot.Width * i / (n - 1f), lineArea.Bottom - Unit01(t, lo - pad, hi + pad) * lineArea.Height);
                    run.Add(p);
                    if (i == 0 || i == hiAt || i == loAt) Dot(g, k.Ink, p.X, p.Y, 4);
                }
                if (run.Count > 0 && (Double.IsNaN(t) || i == n - 1))
                {
                    if (run.Count == 1) Dot(g, k.Hot, run[0].X, run[0].Y, 3);
                    else SmoothLine(g, run.ToArray(), k.Hot, 3, lineArea, Fade(k.Hot, k.Dark ? 70 : 60), Fade(k.Hot, 0));
                    run.Clear();
                }
            }
            for (int i = 0; i < n; i++)
            {
                double pop = live.Hourly[i].Pop;
                if (Double.IsNaN(pop)) continue;
                float bw = plot.Width / n * .62f, bh = Math.Max(1.5f, (float)(pop / 100) * barH * reveal);
                Fill(g, new RectangleF(plot.X + plot.Width * i / (n - 1f) - bw / 2, plot.Bottom - bh, bw, bh), Fade(k.Cool, pop >= 50 ? 235 : 140));
            }
            int step = plot.Width > 330 ? 3 : 6;
            for (int i = 0; i < n; i += step)
            {
                string label = i == 0 ? "NOW" : live.Hourly[i].Start.ToString("%h", Inv) + (live.Hourly[i].Start.Hour < 12 ? "A" : "P");
                float x = plot.X + plot.Width * i / (n - 1f);
                Print(g, label, Math.Min(plot.Right - 10, Math.Max(plot.X, x)), c.Bottom - 15, 14, k.Dim, LocoMono, FontStyle.Bold, i == 0 ? StringAlignment.Near : StringAlignment.Center);
            }
        }

        // ---- Weather: outlook ----

        private static string ForecastTemp(double f, bool metric)
        {
            return Double.IsNaN(f) ? "--" : DegreesF(f, metric) + "\u00B0";
        }

        private static string RainChance(double pop)
        {
            return Double.IsNaN(pop) ? "--" : Math.Round(pop).ToString("0", Inv) + "%";
        }

        private static void WxForecastCell(Scene sc, Palette k, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            bool metric = live.Settings.Metric;
            LiveState state = CellState(live, 2);
            RectangleF c = CellHead(sc, k, r, ordinal, "Outlook  " + TempUnit(metric), state, Freshness(state, live.ForecastInfo, live.Clock, "NWS FORECAST"));
            WxDay[] days = live.Days();
            string[] gate = WxGate(live, live.ForecastInfo, days.Length > 0);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            bool tall = c.Height > c.Width * 1.1f;
            int count = Math.Min(days.Length, tall ? (c.Height >= 405 ? 7 : 6) : (int)Math.Max(2, Math.Min(7, c.Width / 86f)));
            double lo = Double.MaxValue, hi = Double.MinValue;
            for (int i = 0; i < count; i++)
            {
                foreach (double temp in new[] { days[i].HighF, days[i].LowF })
                    if (!Double.IsNaN(temp)) { lo = Math.Min(lo, temp); hi = Math.Max(hi, temp); }
            }
            if (tall)
            {
                float rowH = c.Height / count;
                for (int i = 0; i < count; i++) ForecastRow(sc, k, days[i], new RectangleF(c.X, c.Y + i * rowH, c.Width, rowH), lo, hi, metric);
                return;
            }
            float colW = c.Width / count;
            for (int i = 0; i < count; i++) ForecastColumn(sc, k, days[i], new RectangleF(c.X + i * colW, c.Y, colW, c.Height), lo, hi, metric, i);
        }

        private static void ForecastColumn(Scene sc, Palette k, WxDay d, RectangleF r, double lo, double hi, bool metric, int index)
        {
            Graphics g = sc.G;
            Fill(g, RectangleF.Inflate(r, -2, 0), k.Panel);
            float x = r.X + 9, inner = r.Width - 18;
            float head = Math.Min(34, r.Height * .17f);
            if (index == 0) Fill(g, new RectangleF(r.X + 2, r.Y, r.Width - 4, head), k.Hot);
            string day = d.Label;
            if (index != 0 && inner > 106) day += "  " + d.Date.ToString("dd", Inv);
            FittedLabel(g, day, new RectangleF(x, r.Y, inner, head), 21, index == 0 ? k.Bg : k.Ink, LocoMono, FontStyle.Bold);
            float numH = Math.Min(r.Height * .25f, inner * .57f);
            Big(g, ForecastTemp(d.HighF, metric), x + 2, r.Y + head + 6, numH, inner - 4, k.Ink,
                LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            float barTop = r.Y + head + numH + 15, barBottom = r.Bottom - Math.Min(64, r.Height * .32f);
            float bw = Math.Min(14, inner * .13f);
            if (barBottom > barTop && !Double.IsNaN(d.HighF) && !Double.IsNaN(d.LowF))
            {
                double span = Math.Max(1, hi - lo);
                float yHi = barBottom - (float)((d.HighF - lo) / span) * (barBottom - barTop);
                float yLo = barBottom - (float)((d.LowF - lo) / span) * (barBottom - barTop);
                Fill(g, new RectangleF(x, barTop, bw, barBottom - barTop), Fade(k.Rule, 135));
                using (var brush = new LinearGradientBrush(new RectangleF(x, yHi - 1, bw, Math.Max(3, yLo - yHi + 2)), k.Hot, k.Cool, 90f))
                    g.FillRectangle(brush, x, yHi, bw, Math.Max(3, yLo - yHi));
            }
            FittedLabel(g, "LOW " + ForecastTemp(d.LowF, metric), new RectangleF(x + bw + 4, barTop - 4,
                inner - bw - 4, barBottom - barTop + 8), 30, k.Cool, LocoDisplay, FontStyle.Bold);
            float foot = (r.Bottom - barBottom) * .5f;
            FittedLabel(g, "RAIN " + RainChance(d.Pop), new RectangleF(x, barBottom + 2, inner, foot),
                20, d.Pop >= 40 ? k.Cool : k.Ink, LocoText, FontStyle.Bold);
            FittedLabel(g, d.Short, new RectangleF(x, r.Bottom - foot, inner, foot), 17, k.Dim, LocoText, FontStyle.Regular);
        }

        private static void ForecastRow(Scene sc, Palette k, WxDay d, RectangleF r, double lo, double hi, bool metric)
        {
            Graphics g = sc.G;
            Line(g, k.Rule, 1, r.X, r.Y + .5f, r.Right, r.Y + .5f);
            float label = r.Width * .29f, number = r.Width * .20f;
            FittedLabel(g, d.Label, new RectangleF(r.X, r.Y + 2, label, r.Height * .5f), 21, k.Ink, LocoMono, FontStyle.Bold);
            FittedLabel(g, "RAIN " + RainChance(d.Pop), new RectangleF(r.X, r.Y + r.Height * .5f, label, r.Height * .45f),
                16, d.Pop >= 40 ? k.Cool : k.Dim, LocoText, FontStyle.Bold);
            FittedLabel(g, ForecastTemp(d.LowF, metric), new RectangleF(r.X + label, r.Y, number, r.Height), 31, k.Cool, LocoDisplay, FontStyle.Bold);
            FittedLabel(g, ForecastTemp(d.HighF, metric), new RectangleF(r.Right - number, r.Y, number, r.Height),
                38, k.Ink, LocoDisplay, FontStyle.Bold, StringAlignment.Far);
            if (Double.IsNaN(d.HighF) || Double.IsNaN(d.LowF)) return;
            float bx = r.X + label + number, bw = r.Right - bx - number, mid = r.Y + r.Height / 2;
            float x1 = bx + Unit01(d.LowF, lo, hi) * bw, x2 = bx + Unit01(d.HighF, lo, hi) * bw;
            Fill(g, new RectangleF(bx, mid - 3, bw, 6), k.Rule);
            using (var brush = new LinearGradientBrush(new RectangleF(x1 - 1, 0, Math.Max(4, x2 - x1 + 2), 1), k.Cool, k.Hot, 0f))
                g.FillRectangle(brush, x1, mid - 5, Math.Max(4, x2 - x1), 10);
        }

        // ---- Weather: radar ----

        private static readonly object RadarGate = new object();
        private static RadarLoop radarSource;
        private static bool radarDark;
        private static Bitmap[] radarFrames;

        // Frames are built here, on the render thread, from the loop's plain pixel arrays.
        private static Bitmap[] RadarBitmaps(RadarLoop loop, bool dark)
        {
            lock (RadarGate)
            {
                if (ReferenceEquals(loop, radarSource) && dark == radarDark && radarFrames != null) return radarFrames;
                if (radarFrames != null) foreach (Bitmap old in radarFrames) old.Dispose();
                radarFrames = null; radarSource = null;
                var frames = new Bitmap[loop.Frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    frames[i] = new Bitmap(loop.Width, loop.Height, PixelFormat.Format32bppArgb);
                    BitmapData data = frames[i].LockBits(new Rectangle(0, 0, loop.Width, loop.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                    try
                    {
                        int[] source = loop.Frames[i];
                        if (dark)
                        {
                            var shaded = new int[source.Length];
                            for (int p = 0; p < source.Length; p++) shaded[p] = Noir(source[p]);
                            source = shaded;
                        }
                        for (int y = 0; y < loop.Height; y++) Marshal.Copy(source, y * loop.Width, data.Scan0 + y * data.Stride, loop.Width);
                    }
                    finally { frames[i].UnlockBits(data); }
                }
                radarFrames = frames; radarSource = loop; radarDark = dark;
                return frames;
            }
        }

        // Keeps weather returns and recolors the white map to blue-black so the picture belongs on a dark panel.
        internal static int Noir(int argb)
        {
            int r = (argb >> 16) & 255, g = (argb >> 8) & 255, b = argb & 255;
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            if (max - min >= 48) return argb | unchecked((int)0xFF000000);
            int luma = (r * 299 + g * 587 + b * 114) / 1000;
            int o = 12 + (255 - luma) * 150 / 255;
            return unchecked((int)0xFF000000) | (o << 16) | ((o + 2) << 8) | Math.Min(255, o + 7);
        }

        private static int RadarFrame(Scene sc, RadarLoop loop)
        {
            int n = loop.Frames.Length;
            if (!sc.Animated || n == 1) return n - 1;
            return Math.Min(n - 1, (int)(Loop(sc.Phase, 2, 0) * (n + 1)));
        }

        // Fills `r` with the radar picture, cropped around its center rather than squashed. A window much taller than the
        // picture shows the whole image with margins instead, so a portrait panel is not a magnified sliver.
        private static void RadarPicture(Scene sc, Palette k, RectangleF r, bool dark, RadarLoop loop, float focusX, float focusY)
        {
            DrawRadarImage(sc.G, r, dark, loop, RadarFrame(sc, loop), focusX, focusY);
        }

        private static void DrawRadarImage(Graphics g, RectangleF r, bool dark, RadarLoop loop, int index, float focusX, float focusY)
        {
            Bitmap[] frames = RadarBitmaps(loop, dark);
            Bitmap frame = frames[Math.Max(0, Math.Min(frames.Length - 1, index))];
            float mismatch = (loop.Width / (float)loop.Height) / (r.Width / r.Height);
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (mismatch > 1.6f)
                {
                    float fit = Math.Min(r.Width / loop.Width, r.Height / loop.Height), dw = loop.Width * fit, dh = loop.Height * fit;
                    Fill(g, r, dark ? Color.FromArgb(12, 14, 19) : Color.White);
                    g.DrawImage(frame, new RectangleF(r.X + (r.Width - dw) / 2, r.Y + (r.Height - dh) / 2, dw, dh), new RectangleF(0, 0, loop.Width, loop.Height), GraphicsUnit.Pixel);
                    return;
                }
                float s = Math.Max(r.Width / loop.Width, r.Height / loop.Height);
                float sw = r.Width / s, sh = r.Height / s;
                float sx = Math.Max(0, Math.Min(loop.Width - sw, loop.Width * focusX - sw / 2)), sy = Math.Max(0, Math.Min(loop.Height - sh, loop.Height * focusY - sh / 2));
                g.DrawImage(frame, r, new RectangleF(sx, sy, sw, sh), GraphicsUnit.Pixel);
            }
            finally { g.Restore(state); }
        }

        // A radar loop for a deck tile: the picture fills the tile, advancing one frame a second by the clock, with the station and
        // the time of the newest frame on a plate.
        internal static void DeckRadar(Graphics g, Rectangle cell, LiveSnapshot live)
        {
            RadarLoop loop = live.Radar;
            int n = loop.Frames.Length;
            long second = live.Clock.Ticks / TimeSpan.TicksPerSecond;
            RectangleF r = RectangleF.Inflate(cell, -3, -3);
            DrawRadarImage(g, r, true, loop, n == 1 ? 0 : (int)(second % (n + 1)), .5f, .5f);
            string stamp = loop.Station + "  " + PlaceTime(live, loop.Updated).ToString("HH:mm", Inv);
            float width = Span(g, stamp, 20, LocoMono, FontStyle.Bold) + 20;
            var plate = new RectangleF(r.X + 6, r.Bottom - 38, width, 30);
            Fill(g, plate, Fade(Color.Black, 205));
            Print(g, stamp, plate.X + 10, plate.Y + (30 - CapOf(LocoMono, FontStyle.Bold)[1] * 20) / 2, 20, Hex(0xC6FF2E), LocoMono, FontStyle.Bold, StringAlignment.Near);
        }

        // Range rings, a sweeping beam, the loop position and the data time over a radar picture.
        private static void RadarOverlay(Scene sc, Palette k, RectangleF r, RadarLoop loop, string station, bool sweep, float scale)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, rad = Math.Min(r.Width, r.Height) * .46f;
                using (var pen = new Pen(Fade(k.Dark ? Color.White : Color.Black, 34), 1))
                {
                    for (int i = 1; i <= 3; i++) g.DrawEllipse(pen, cx - rad * i / 3, cy - rad * i / 3, rad * 2 * i / 3, rad * 2 * i / 3);
                    g.DrawLine(pen, cx - rad, cy, cx + rad, cy); g.DrawLine(pen, cx, cy - rad, cx, cy + rad);
                }
                if (sweep && sc.Animated)
                {
                    float angle = Loop(sc.Phase, 1, 0) * 360;
                    for (int i = 0; i < 8; i++)
                        using (var brush = new SolidBrush(Fade(k.Hot, 6 + (8 - i) * 3)))
                            g.FillPie(brush, cx - rad, cy - rad, rad * 2, rad * 2, angle - 4 * (i + 1), 4);
                    using (var pen = new Pen(Fade(k.Hot, 150), 1.3f)) { PointF tip = Polar(cx, cy, rad, angle); g.DrawLine(pen, cx, cy, tip.X, tip.Y); }
                }
                Dot(g, k.Hot, cx, cy, 3.5f);
                using (var pen = new Pen(k.Hot, 1.4f)) g.DrawEllipse(pen, cx - 7, cy - 7, 14, 14);
                // Loop position: one pip per frame along the bottom edge.
                int n = loop.Frames.Length, current = RadarFrame(sc, loop);
                float pw = Math.Min(19 * scale, (r.Width - 24) / Math.Max(1, n) - 3);
                float px = r.X + 12;
                for (int i = 0; i < n; i++)
                    Fill(g, new RectangleF(px + i * (pw + 3), r.Bottom - 13 * scale, pw, 5 * scale), i == current ? k.Hot : Fade(k.Dark ? Color.White : Color.Black, 130));
                if (sweep && n > 1)
                    Chip(g, new RectangleF(r.Right - 130, r.Bottom - 36, 122, 28),
                        "FRAME " + (current + 1) + "/" + n, k.Ink, k.Bg, 15);
            }
            finally { g.Restore(state); }
            // Label plate: station and the time of the newest frame at the place.
            string stamp = PlaceTime(live, loop.Updated).ToString("HH:mm", Inv);
            float pxSize = Math.Max(14, 18 * scale);
            float lw = Math.Min(r.Width - 16, Span(g, station + "  " + stamp, pxSize, LocoMono, FontStyle.Bold) + 24);
            var plate = new RectangleF(r.X + 8, r.Y + 8, lw, pxSize * 1.65f);
            Fill(g, plate, k.Bg);
            FittedLabel(g, station + "  " + stamp, RectangleF.Inflate(plate, -4, 0), pxSize,
                k.Ink, LocoMono, FontStyle.Bold, StringAlignment.Center);
        }

        private static void WxRadarCell(Scene sc, Palette k, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            LiveState state = CellState(live, 3);
            RadarLoop loop = live.Radar;
            RectangleF c = CellHead(sc, k, r, ordinal, "Live radar", state, Freshness(state, live.RadarInfo, live.Clock, loop == null ? "" : "NOAA RIDGE"));
            string[] gate = WxGate(live, live.RadarInfo, loop != null && loop.Frames.Length > 0);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            RectangleF window = RectangleF.FromLTRB(c.X, c.Y + 2, c.Right, c.Bottom);
            RadarPicture(sc, k, window, k.Dark, loop, .5f, .5f);
            RadarOverlay(sc, k, window, loop, loop.Station, false, Math.Max(.7f, Math.Min(1.3f, window.Height / 300f)));
            using (var pen = new Pen(k.Ink, 1)) g.DrawRectangle(pen, window.X, window.Y, window.Width - 1, window.Height - 1);
        }

        // ---- Weather: alerts ----

        private static Color AlertColor(Palette k, int rank)
        {
            return rank >= 4 ? Hex(0xFF2D55) : rank == 3 ? k.Hot : rank == 2 ? Hex(0xFFC21A) : k.Cool;
        }

        private static void WxAlertsCell(Scene sc, Palette k, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            LiveState state = CellState(live, 4);
            RectangleF c = CellHead(sc, k, r, ordinal, "Alerts", state, Freshness(state, live.AlertsInfo, live.Clock, "NWS"));
            string[] gate = WxGate(live, live.AlertsInfo, live.Alerts != null);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            float u = Math.Max(.6f, Math.Min(1.8f, Math.Min(c.Width / 380f, c.Height / 220f)));
            int count = live.Alerts.Length;
            bool wide = c.Width > c.Height * 1.7f;
            float numH = Math.Min(c.Height * (wide ? .7f : .38f), c.Width * .28f);
            Color tone = count == 0 ? k.Up : AlertColor(k, live.Alerts[0].Rank);
            RectangleF n = Big(g, count.ToString("00", Inv), c.X - 2, c.Y + 8, numH, c.Width * .4f, tone, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            if (count == 0)
            {
                float left = wide ? n.Right + 18 * u : c.X, top = wide ? n.Y + 2 : n.Bottom + 14 * u;
                float width = c.Right - left;
                FittedLabel(g, "ALL CLEAR", new RectangleF(left, top, width, 43 * u), 34 * u, k.Ink, LocoDisplay, FontStyle.Bold);
                FittedLabel(g, "No warnings or watches", new RectangleF(left, top + 43 * u, width, 26),
                    17, k.Dim, LocoText, FontStyle.Regular);
                return;
            }
            float x = wide ? n.Right + 22 * u : c.X, y = wide ? c.Y + 8 : n.Bottom + 16 * u, w = c.Right - x;
            float rowH = Math.Max(39, 52 * u);
            int shown = 0;
            for (int i = 0; i < count && y + rowH <= c.Bottom + 6; i++)
            {
                WxAlert a = live.Alerts[i];
                Fill(g, new RectangleF(x, y + 2, 4, rowH - 8), AlertColor(k, a.Rank));
                string name = Upper(a.Event);
                float size = Shrink(g, ref name, LocoDisplay, FontStyle.Regular, Math.Min(32, rowH * .54f), 14, w - 18);
                Print(g, name, x + 14, y + 2, size, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
                string until = a.Ends.HasValue ? "UNTIL " + a.Ends.Value.ToString("ddd h:mm tt", Inv).ToUpperInvariant() : a.Severity.ToUpperInvariant();
                FittedLabel(g, until, new RectangleF(x + 12, y + size * .82f, w - 15, rowH * .46f), 15, k.Dim, LocoMono, FontStyle.Bold);
                y += rowH;
                shown++;
            }
            if (shown < count && y + 16 < c.Bottom)
                Print(g, "+" + (count - shown) + " MORE", c.Right, c.Bottom - 14, 14, k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Far);
        }

        // ---- Weather: wind and air ----

        private static void WxWindCell(Scene sc, Palette k, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            WxObservation o = live.Observation;
            bool metric = live.Settings.Metric;
            LiveState state = CellState(live, 5);
            RectangleF c = CellHead(sc, k, r, ordinal, "Wind and air", state, Freshness(state, live.ObservationInfo, live.Clock, o == null ? "" : o.Station));
            string[] gate = WxGate(live, live.ObservationInfo, o != null);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            float u = Math.Max(.6f, Math.Min(1.8f, Math.Min(c.Width / 380f, c.Height / 220f)));
            bool wide = c.Width > c.Height * 1.5f;
            float dial = Math.Min(wide ? c.Height - 10 : c.Height * .5f, wide ? c.Width * .36f : c.Width * .62f);
            float dx = c.X + dial / 2 + 2, dy = c.Y + dial / 2 + 4;
            using (var pen = new Pen(k.Rule, 1.5f)) g.DrawEllipse(pen, dx - dial / 2, dy - dial / 2, dial, dial);
            for (int i = 0; i < 36; i++)
            {
                PointF a = Polar(dx, dy, dial / 2, i * 10), b = Polar(dx, dy, dial / 2 - (i % 9 == 0 ? 9 : 4) * u, i * 10);
                Line(g, i % 9 == 0 ? k.Ink : k.Dim, i % 9 == 0 ? 1.5f : 1, a.X, a.Y, b.X, b.Y);
            }
            string[] pts = { "N", "E", "S", "W" };
            for (int i = 0; i < 4; i++)
            {
                PointF p = Polar(dx, dy, dial / 2 - 22 * u, i * 90 - 90);
                Print(g, pts[i], p.X, p.Y - 5 * u, 11 * u, i == 0 ? k.Hot : k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Center);
            }
            if (!Double.IsNaN(o.WindDeg))
            {
                float heading = (float)o.WindDeg + 180 - 90;
                float sway = sc.Animated ? 2.5f * (float)Math.Sin(2 * Math.PI * sc.Phase * 3) : 0;
                PointF tip = Polar(dx, dy, dial / 2 - 30 * u, heading + sway), tail = Polar(dx, dy, dial * .16f, heading + 180 + sway);
                using (var pen = new Pen(k.Hot, 3 * Math.Min(1.4f, u)) { EndCap = LineCap.ArrowAnchor, StartCap = LineCap.Round }) g.DrawLine(pen, tail.X, tail.Y, tip.X, tip.Y);
            }
            Dot(g, k.Ink, dx, dy, 3.5f);
            float tx = c.X + dial + 22 * u, tw = c.Right - tx;
            if (!wide) { tx = c.X; tw = c.Width; }
            float ty = wide ? c.Y + 8 : c.Y + dial + 14 * u;
            string speed = Speed(o.WindKph, metric);
            RectangleF s = Big(g, speed, tx, ty, Math.Min(wide ? c.Height * .34f : 44 * u, tw * .3f), tw * .5f, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            FittedLabel(g, SpeedUnit(metric) + "  " + Bearing(o.WindDeg), new RectangleF(s.Right + 6, s.Y,
                c.Right - s.Right - 6, Math.Min(48, s.Height)), 26, k.Hot, LocoDisplay, FontStyle.Bold);
            var rows = new List<string[]>();
            if (!Double.IsNaN(o.GustKph)) rows.Add(new[] { "GUST", Speed(o.GustKph, metric) + " " + SpeedUnit(metric) });
            if (!Double.IsNaN(o.Humidity)) rows.Add(new[] { "HUMIDITY", Math.Round(o.Humidity).ToString("0", Inv) + "%" });
            if (!Double.IsNaN(o.PressurePa)) rows.Add(new[] { "PRESSURE", metric ? Math.Round(o.PressurePa / 100).ToString("0", Inv) + " hPa" : (o.PressurePa / 3386.389).ToString("0.00", Inv) + " inHg" });
            if (!Double.IsNaN(o.DewC)) rows.Add(new[] { "DEW POINT", Degrees(o.DewC, metric) + "\u00B0" });
            if (!Double.IsNaN(o.VisibilityM)) rows.Add(new[] { "VISIBILITY", metric ? (o.VisibilityM / 1000).ToString("0.#", Inv) + " km" : (o.VisibilityM / 1609.344).ToString("0.#", Inv) + " mi" });
            float ry = s.Bottom + 16 * u, rh = Math.Max(20, 24 * u);
            int columns = tw > 330 ? 2 : 1;
            float cw = (tw - (columns - 1) * 14) / columns;
            for (int i = 0; i < rows.Count; i++)
            {
                float cx = tx + (i % columns) * (cw + 14), cy = ry + (i / columns) * rh;
                if (cy + rh > c.Bottom + 4) break;
                Line(g, k.Rule, 1, cx, cy - 3, cx + cw, cy - 3);
                FittedLabel(g, rows[i][0], new RectangleF(cx, cy - 3, cw * .49f, rh), 16, k.Dim, LocoText, FontStyle.Bold);
                FittedLabel(g, rows[i][1], new RectangleF(cx + cw * .5f, cy - 3, cw * .5f, rh), 21, k.Ink, LocoText, FontStyle.Bold, StringAlignment.Far);
            }
        }

        // ---- Markets ----

        private static Color Move(Palette k, double change) { return Double.IsNaN(change) || change == 0 ? k.Dim : change > 0 ? k.Up : k.Down; }

        private static void Triangle(Graphics g, Color color, float x, float y, float size, bool up)
        {
            PointF[] pts = up ? new[] { new PointF(x, y + size), new PointF(x + size, y + size), new PointF(x + size / 2, y) }
                : new[] { new PointF(x, y), new PointF(x + size, y), new PointF(x + size / 2, y + size) };
            using (var brush = new SolidBrush(color)) g.FillPolygon(brush, pts);
        }

        // Today's trace across the trading session; a dashed line marks yesterday's close.
        private static void QuoteChart(Scene sc, Palette k, RectangleF r, Quote q, Color tone, bool grid)
        {
            Graphics g = sc.G;
            if (r.Width < 40 || r.Height < 20) return;
            if (q.Series.Length < 2)
            {
                Print(g, "NO INTRADAY TRACE", r.X, r.Y + r.Height / 2 - 6, 10.5f, k.Dim, LocoMono, FontStyle.Regular, StringAlignment.Near);
                return;
            }
            double min = Double.MaxValue, max = Double.MinValue;
            foreach (double v in q.Series) { min = Math.Min(min, v); max = Math.Max(max, v); }
            if (!Double.IsNaN(q.PreviousClose)) { min = Math.Min(min, q.PreviousClose); max = Math.Max(max, q.PreviousClose); }
            double pad = Math.Max((max - min) * .1, Math.Abs(q.Price) * 1e-4);
            min -= pad; max += pad;
            if (max - min < 1e-12) { min -= 1; max += 1; }
            long start = q.SessionStart > 0 && q.SessionEnd > q.SessionStart ? q.SessionStart : q.Times[0];
            long end = q.SessionStart > 0 && q.SessionEnd > q.SessionStart ? q.SessionEnd : q.Times[q.Times.Length - 1];
            if (end <= start) end = start + 1;
            if (grid)
                using (var pen = new Pen(Fade(k.Rule, 190), 1))
                    for (int i = 0; i <= 3; i++) g.DrawLine(pen, r.X, r.Y + r.Height * i / 3, r.Right, r.Y + r.Height * i / 3);
            if (!Double.IsNaN(q.PreviousClose))
                Dashed(g, k.Dim, r.X, r.Bottom - (float)((q.PreviousClose - min) / (max - min)) * r.Height, r.Right);
            var pts = new List<PointF>();
            foreach (var pair in Pairs(q))
            {
                float x = r.X + (float)Math.Max(0, Math.Min(1, (pair.Key - start) / (double)(end - start))) * r.Width;
                float y = r.Bottom - (float)((pair.Value - min) / (max - min)) * r.Height;
                if (pts.Count == 0 || x - pts[pts.Count - 1].X >= 1.5f) pts.Add(new PointF(x, y));
            }
            if (pts.Count < 2) return;
            // Draw by segments: a smoothed curve through hundreds of points overshoots.
            using (var area = new GraphicsPath())
            {
                area.AddLines(pts.ToArray());
                var fill = new GraphicsPath();
                fill.AddLines(pts.ToArray());
                fill.AddLine(pts[pts.Count - 1].X, pts[pts.Count - 1].Y, pts[pts.Count - 1].X, r.Bottom);
                fill.AddLine(pts[pts.Count - 1].X, r.Bottom, pts[0].X, r.Bottom);
                fill.CloseFigure();
                using (fill)
                using (var brush = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Fade(tone, k.Dark ? 80 : 70), Fade(tone, 0), 90f))
                    g.FillPath(brush, fill);
                using (var pen = new Pen(tone, 2) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawPath(pen, area);
            }
            PointF head = pts[pts.Count - 1];
            float pulse = Loop(sc.Phase, 3, 0);
            if (sc.Animated) using (var pen = new Pen(Fade(tone, (int)(160 * (1 - pulse))), 1.5f)) g.DrawEllipse(pen, head.X - 4 - 7 * pulse, head.Y - 4 - 7 * pulse, 8 + 14 * pulse, 8 + 14 * pulse);
            Dot(g, tone, head.X, head.Y, 3.6f);
        }

        private static IEnumerable<KeyValuePair<long, double>> Pairs(Quote q)
        {
            for (int i = 0; i < q.Series.Length && i < q.Times.Length; i++) yield return new KeyValuePair<long, double>(q.Times[i], q.Series[i]);
        }

        private static void QuoteCell(Scene sc, Palette k, int slotIndex, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            QuoteSlot slot = live.Slot(slotIndex);
            LiveState state = CellState(live, 6 + slotIndex);
            Quote q = slot == null ? null : slot.Data;
            DateTime now = live.Clock;
            string session = q == null ? "" : q.Session(now);
            RectangleF c = CellHead(sc, k, r, ordinal, slot == null ? "Quote " + (slotIndex + 1) : "Quote  /  " + slot.Symbol, state,
                state == LiveState.Live ? session : Freshness(state, slot == null ? FeedInfo.None : slot.Info, now, ""));
            string[] gate = QuoteGate(slot, now);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            float u = Math.Max(.55f, Math.Min(2f, Math.Min(c.Width / 380f, c.Height / 250f)));
            bool wide = c.Width > c.Height * 1.8f;
            Color tone = Move(k, q.Change);
            string symbol = slot.Symbol;
            float symH = Math.Min(wide ? c.Height * .26f : c.Height * .16f, 34 * u + 6);
            RectangleF s = Big(g, symbol, c.X, c.Y + 8, symH, (wide ? c.Width * .4f : c.Width) * .6f, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            string name = q.Name;
            float ns = Shrink(g, ref name, LocoText, FontStyle.Regular, Math.Max(15, 15 * u), 12, (wide ? c.Width * .4f : c.Width) - s.Width - 16);
            Print(g, name, s.Right + 12 * u, s.Bottom - CapOf(LocoText, FontStyle.Regular)[1] * ns, ns, k.Dim, LocoText, FontStyle.Regular, StringAlignment.Near);
            float px = c.X, py = s.Bottom + 14 * u;
            string price = Price(q.Price);
            float numH = Math.Min(wide ? (c.Bottom - py - 38) * .82f : c.Height * .26f, c.Width * .16f);
            numH = Math.Max(14, numH);
            RectangleF p = Big(g, price, px - numH * .02f, py, numH, (wide ? c.Width * .4f : c.Width) * .95f, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            float cy = p.Bottom + 5 + (price.IndexOf(',') >= 0 ? p.Height * .18f : 0);
            float deltaH = Math.Max(22, Math.Min(43, 37 * u));
            string delta = Percent2(q.Percent) + "   " + Signed(q.Change, Math.Abs(q.Price) >= 10 ? "0.00" : "0.0000");
            float deltaWidth = c.Width * (wide ? .42f : 1) - 21;
            if (Span(g, delta, 16, LocoText, FontStyle.Bold) > deltaWidth) delta = Percent2(q.Percent);
            if (!Double.IsNaN(q.Percent) && q.Change != 0) Triangle(g, tone, c.X, cy + deltaH * .30f, deltaH * .39f, q.Change > 0);
            FittedLabel(g, delta, new RectangleF(c.X + 20, cy, deltaWidth, deltaH), 30, tone, LocoText, FontStyle.Bold);
            bool statsFit = (wide ? c.Width * .56f : c.Width) > 324 && c.Height > 135;
            float floor = c.Bottom - (statsFit ? 29 : 4);
            RectangleF plot = wide ? RectangleF.FromLTRB(c.X + c.Width * .44f, c.Y + 8, c.Right - 3, floor)
                : RectangleF.FromLTRB(c.X, cy + deltaH + 4, c.Right - 3, floor);
            QuoteChart(sc, k, plot, q, tone, true);
            if (statsFit && plot.Height > 0)
            {
                string stats = "HIGH " + Price(q.DayHigh) + "   LOW " + Price(q.DayLow) + (Double.IsNaN(q.Volume) ? "" : "   VOL " + Large(q.Volume));
                FittedLabel(g, stats, new RectangleF(plot.X, plot.Bottom + 3, plot.Width, 26), 17, k.Dim, LocoMono, FontStyle.Bold);
            }
        }

        // ---- Markets: board ----

        // The slowest-updating symbol decides how fresh the board is.
        private static FeedInfo BoardInfo(LiveSnapshot live)
        {
            FeedInfo oldest = null;
            foreach (QuoteSlot slot in live.Quotes) if (oldest == null || slot.Info.Updated < oldest.Updated) oldest = slot.Info;
            return oldest ?? FeedInfo.None;
        }

        private static void BoardCell(Scene sc, Palette k, RectangleF r, int ordinal)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            LiveState state = CellState(live, 12);
            DateTime now = live.Clock;
            RectangleF c = CellHead(sc, k, r, ordinal, "Watchlist", state, state == LiveState.Live ? "YAHOO FINANCE" : Freshness(state, BoardInfo(live), now, ""));
            if (live.Quotes.Length == 0) { CellMessage(sc, k, c, new[] { "ADD A SYMBOL", "Studio > Telemetry > Live data > Watchlist" }); return; }
            int n = live.Quotes.Length;
            float rowH = c.Height / n;
            for (int i = 0; i < n; i++) BoardRow(sc, k, live.Quotes[i], new RectangleF(c.X, c.Y + i * rowH, c.Width, rowH), i);
        }

        private static void BoardRow(Scene sc, Palette k, QuoteSlot slot, RectangleF r, int index)
        {
            Graphics g = sc.G;
            if (index % 2 == 0) Fill(g, r, k.Panel);
            if (index > 0) Line(g, k.Rule, 1, r.X, r.Y + .5f, r.Right, r.Y + .5f);
            Quote q = slot.Data;
            float height = Math.Min(r.Width < 490 ? 26 : 34, r.Height * .59f), top = r.Y + (r.Height - height) * .45f;
            Big(g, slot.Symbol, r.X + 5, top, height, r.Width * .25f, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            if (q == null)
            {
                bool off = slot.Info.StateAt(sc.Net.Clock) == LiveState.Offline;
                FittedLabel(g, off ? "OFFLINE" : "LOADING", r, 21, off ? k.Down : k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Far);
                return;
            }
            Color tone = Move(k, q.Change);
            string delta = Percent2(q.Percent);
            float ph = Math.Min(44, r.Height - 4), size = Math.Min(23, ph * .81f);
            float pw = Math.Min(r.Width * .29f, Math.Max(79, Span(g, delta, size, LocoMono, FontStyle.Bold) + 20));
            var pill = new RectangleF(r.Right - pw - 3, r.Y + (r.Height - ph) / 2, pw, ph);
            size = Shrink(g, ref delta, LocoMono, FontStyle.Bold, size, 9, pw - 5);
            Chip(g, pill, delta, k.Dark ? Color.Black : Color.White, tone, size);
            RectangleF price = Big(g, Price(q.Price), pill.X - 10, top, height, r.Width * .35f,
                k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Far);
            float inset = Math.Max(5, r.Height * .18f);
            var plot = RectangleF.FromLTRB(r.X + r.Width * .28f + 7, r.Y + inset, price.X - 15, r.Bottom - inset);
            if (plot.Width > 40) MiniTrace(sc, k, q, plot, tone);
        }

        private static void MiniTrace(Scene sc, Palette k, Quote q, RectangleF r, Color tone)
        {
            Graphics g = sc.G;
            if (q.Series.Length < 2 || r.Height < 6) return;
            double min = Double.MaxValue, max = Double.MinValue;
            foreach (double v in q.Series) { min = Math.Min(min, v); max = Math.Max(max, v); }
            if (!Double.IsNaN(q.PreviousClose)) { min = Math.Min(min, q.PreviousClose); max = Math.Max(max, q.PreviousClose); }
            if (max <= min) { max = min + 1; }
            long start = q.SessionStart > 0 && q.SessionEnd > q.SessionStart ? q.SessionStart : q.Times[0];
            long end = q.SessionStart > 0 && q.SessionEnd > q.SessionStart ? q.SessionEnd : q.Times[q.Times.Length - 1];
            if (end <= start) end = start + 1;
            if (!Double.IsNaN(q.PreviousClose)) Dashed(g, Fade(k.Dim, 160), r.X, r.Bottom - (float)((q.PreviousClose - min) / (max - min)) * r.Height, r.Right);
            var pts = new List<PointF>();
            foreach (var pair in Pairs(q))
            {
                float x = r.X + (float)Math.Max(0, Math.Min(1, (pair.Key - start) / (double)(end - start))) * r.Width;
                float y = r.Bottom - (float)((pair.Value - min) / (max - min)) * r.Height;
                if (pts.Count == 0 || x - pts[pts.Count - 1].X >= 1.5f) pts.Add(new PointF(x, y));
            }
            if (pts.Count < 2) return;
            using (var pen = new Pen(tone, 1.8f) { LineJoin = LineJoin.Round }) g.DrawLines(pen, pts.ToArray());
            Dot(g, tone, pts[pts.Count - 1].X, pts[pts.Count - 1].Y, 2.6f);
        }

        // ---- Dispatch ----

        // Draws one block of the layout in the live design language. `index` is its position in the layout and `ordinal`
        // the number shown on screen (a promoted radar column reads (01)).
        private static void BlockCell(Scene sc, Palette k, int index, RectangleF r, int ordinal = 0)
        {
            Graphics g = sc.G;
            if (r.Width < 70 || r.Height < 60) return;
            int code = sc.Codes[index];
            int shown = ordinal > 0 ? ordinal : index + 1;
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                if (!IsLive(code)) { MeterCell(sc, k, sc.M[index], r, shown); return; }
                switch (code - LiveBase)
                {
                    case 0: WxNowCell(sc, k, r, shown); break;
                    case 1: WxHourlyCell(sc, k, r, shown); break;
                    case 2: WxForecastCell(sc, k, r, shown); break;
                    case 3: WxRadarCell(sc, k, r, shown); break;
                    case 4: WxAlertsCell(sc, k, r, shown); break;
                    case 5: WxWindCell(sc, k, r, shown); break;
                    case 12: BoardCell(sc, k, r, shown); break;
                    default: QuoteCell(sc, k, code - LiveBase - 6, r, shown); break;
                }
            }
            finally { g.Restore(state); }
        }

    }
}
