using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    // Full-frame designs own their layout and type scale. Decorative motion depends only on phase;
    // clocks keep civil time separate from that loop and from the telemetry refresh rate.
    internal sealed partial class TelemetryDashboard
    {
        private static readonly string[] ShortNames = { "CPU", "GPU", "MEMORY", "VRAM", "DISK", "NETWORK",
            "DISK READ", "DISK WRITE", "NET DOWN", "NET UP", "COMMIT", "PROCESSES" };

        private sealed class Meter
        {
            internal Channel C;
            internal int Ordinal;
            internal string Name, Short, Value, Unit, Detail, Scale, Notice;
            internal bool Ready, Warming, High, Stale;
            internal float Level, Peak;
            internal double Ceiling;
            internal List<PointF[]> Runs;
            // Live blocks name their own scale; sensors format through their Channel.
            internal Func<float, string> Scaler;
            internal string Tag { get { return Ordinal.ToString("00", Inv); } }
            internal string Full { get { return Unit.Length == 0 ? Value : Value + " " + Unit; } }
            internal string State
            {
                get
                {
                    if (!Ready) return Notice ?? (Warming ? "WARMING" : "OFFLINE");
                    return Stale ? "STALE" : High ? "HIGH" : "OK";
                }
            }
        }

        private sealed class Scene
        {
            internal Graphics G;
            internal Skin S;
            internal float W, H, Phase;
            internal bool Tall, Live, Animated = true;
            internal Meter[] M;
            internal int[] Codes;
            internal LiveSnapshot Net = LiveSnapshot.Empty;
            internal string Title, Clock, Date;
            // A clock may follow civil time even when a telemetry sample is late or absent.
            internal DateTime Time;
            internal int Day;
            internal int Count { get { return M.Length; } }
            internal string Blocks { get { return M.Length.ToString("00", Inv) + (M.Length == 1 ? " BLOCK" : " BLOCKS"); } }
        }

        private static bool ClockOnly(int id) { return id >= 26 && id <= 31; }
        private static bool UsesWallClock(int id) { return ClockOnly(id) || (id >= 47 && id <= 49) || (id >= 54 && id <= 57); }

        private static void Compose(Graphics g, float w, float h, int[] channels, Sample last, Sample[] history, Skin skin,
            float phase, string title, DateTime? localTime = null, LiveSnapshot live = null, bool animated = true)
        {
            live = live ?? LiveSnapshot.Empty;
            var scene = new Scene { G = g, S = skin, W = w, H = h, Phase = phase, Tall = h > w, Live = last != null,
                Title = title, M = Meters(channels, last, history, live), Codes = channels, Net = live, Animated = animated };
            scene.Clock = last == null ? "--:--:--" : last.Clock.ToString("HH:mm:ss", Inv);
            scene.Date = last == null ? "NO SIGNAL" : last.Clock.ToString("ddd dd MMM", Inv).ToUpperInvariant();
            scene.Day = last == null ? 0 : last.Clock.DayOfYear;
            scene.Time = UsesWallClock(skin.Id) || last == null ? localTime ?? DateTime.Now : last.Clock;
            switch (skin.Id)
            {
                case 10: One(scene); break;
                case 11: Mission(scene); break;
                case 12: Camo(scene); break;
                case 13: Hyperlane(scene); break;
                case 14: Ember(scene); break;
                case 15: Redline(scene); break;
                case 16: Hive(scene); break;
                case 17: Departures(scene); break;
                case 18: Aurora(scene); break;
                case 19: Reactor(scene); break;
                case 20: Mainframe(scene); break;
                case 21: Equalizer(scene); break;
                case 22: Radar(scene); break;
                case 23: Bento(scene); break;
                case 24: Metro(scene); break;
                case 25: Newsprint(scene); break;
                case 26: ClockDigital(scene); break;
                case 27: ClockAnalog(scene); break;
                case 28: ClockFlip(scene); break;
                case 29: ClockWord(scene); break;
                case 30: ClockBinary(scene); break;
                case 31: ClockMinimal(scene); break;
                case 32: Cipherfall(scene); break;
                case 33: NightWatch(scene); break;
                case 34: CobaltCircuit(scene); break;
                case 35: Bathyscope(scene); break;
                case 36: GrooveCut(scene); break;
                case 37: ApexSectors(scene); break;
                case 38: Glasshouse(scene); break;
                case 39: Foldform(scene); break;
                case 40: PhotonLoom(scene); break;
                case 41: EmberVault(scene); break;
                case 42: FrogwaterFarm(scene); break;
                case 43: MidnightNoodles(scene); break;
                case 44: GyroDock(scene); break;
                case 45: BerthShift(scene); break;
                case 46: IslandRelay(scene); break;
                case 47: ClockVernier(scene); break;
                case 48: ClockMinuteGlass(scene); break;
                case 49: ClockMeridianAlmanac(scene); break;
                case 50: GaitBench(scene); break;
                case 51: RangeRidges(scene); break;
                case 52: Counterweight(scene); break;
                case 53: StripRecorder(scene); break;
                case 54: ClockIndexDrum(scene); break;
                case 55: ClockDiodeRail(scene); break;
                case 56: ClockShutterCode(scene); break;
                case 57: ClockEpochTile(scene); break;
                case 58: LocoSky(scene); break;
                case 59: RadarRoom(scene); break;
                case 60: ForecastLedger(scene); break;
                case 61: LocoTapeDesign(scene); break;
                case 62: LedgerBoard(scene); break;
                case 63: LocoIndex(scene); break;
                case 64: LocoNoir(scene); break;
                case 65: LocoScroll(scene); break;
                case 66: ColorPress(scene); break;
                case 67: FrontRow(scene); break;
                case 68: Beacon(scene); break;
                case 69: LimeSector(scene); break;
                case 70: CutSlate(scene); break;
                case 71: NightEtching(scene); break;
                case 72: SignalRegister(scene); break;
                case 73:
                case 74: MonochromePrint(scene, false); break;
                case 75:
                case 76: MonochromePrint(scene, true); break;
                case 77: OrbitalRelay(scene); break;
                case 78: BlackArchive(scene); break;
                case 79: DeepSignal(scene); break;
                default: throw new ArgumentOutOfRangeException("skin");
            }
        }

        private static Meter[] Meters(int[] channels, Sample last, Sample[] history, LiveSnapshot live = null)
        {
            var meters = new Meter[channels.Length];
            for (int i = 0; i < channels.Length; i++)
            {
                if (IsLive(channels[i])) { meters[i] = LiveMeter(channels[i], i + 1, live); continue; }
                var c = (Channel)channels[i];
                var m = new Meter { C = c, Ordinal = i + 1, Name = MetricNames[(int)c], Short = ShortNames[(int)c],
                    Runs = new List<PointF[]>() };
                Reading reading = last != null ? last[c] : history.Length == 0 ? Reading.Warm : new Reading();
                double ceiling = Ceiling(c, last, history);
                m.Ceiling = ceiling;
                string number, unit;
                Format(c, ceiling, out number, out unit);
                m.Scale = unit.Length == 0 ? number : number + " " + unit;
                m.Ready = reading.State == Status.Ready;
                m.Warming = reading.State == Status.Warming;
                if (m.Ready)
                {
                    Format(c, reading.Value, out number, out unit);
                    m.Value = number; m.Unit = unit; m.Detail = reading.Detail ?? "";
                    m.Level = (float)Math.Max(0, Math.Min(1, reading.Value / ceiling));
                    m.High = Percent(c) && reading.Value >= 90;
                }
                else
                {
                    m.Value = "--"; m.Unit = "";
                    m.Detail = m.Warming ? "Warming up" : "Unavailable";
                }
                if (last != null)
                {
                    double start = last.At - 60, previous = Double.NegativeInfinity;
                    var run = new List<PointF>();
                    foreach (Sample frame in history)
                    {
                        if (frame.At < start) continue;
                        Reading v = frame[c];
                        if (v.State != Status.Ready || frame.At - previous > 3.5) Flush(m.Runs, run);
                        if (v.State == Status.Ready)
                        {
                            float y = (float)Math.Max(0, Math.Min(1, v.Value / ceiling));
                            run.Add(new PointF((float)((frame.At - start) / 60), y));
                            m.Peak = Math.Max(m.Peak, y);
                        }
                        previous = frame.At;
                    }
                    Flush(m.Runs, run);
                }
                meters[i] = m;
            }
            return meters;
        }
        private static void Flush(List<PointF[]> runs, List<PointF> run)
        {
            if (run.Count > 0) runs.Add(run.ToArray());
            run.Clear();
        }
        private static PointF Place(PointF p, RectangleF r) { return new PointF(r.Left + p.X * r.Width, r.Bottom - p.Y * r.Height); }
        // Max level per time bucket over the last minute; -1 marks a bucket with no reading.
        private static float[] Buckets(Meter m, int count)
        {
            var result = new float[count];
            for (int i = 0; i < count; i++) result[i] = -1;
            foreach (PointF[] run in m.Runs)
                foreach (PointF p in run)
                {
                    int k = Math.Max(0, Math.Min(count - 1, (int)(p.X * count)));
                    result[k] = Math.Max(result[k], p.Y);
                }
            return result;
        }
        private static bool Spark(Graphics g, Meter m, RectangleF r, Color line, float width, Color fill, out PointF head)
        {
            head = PointF.Empty;
            bool any = false;
            if (r.Width < 4 || r.Height < 2) return false;
            using (var pen = new Pen(line, width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var brush = new SolidBrush(fill))
            {
                foreach (PointF[] run in m.Runs)
                {
                    var pts = new PointF[run.Length];
                    for (int i = 0; i < run.Length; i++) pts[i] = Place(run[i], r);
                    if (pts.Length > 1)
                    {
                        if (fill.A > 0)
                        {
                            var area = new PointF[pts.Length + 2];
                            Array.Copy(pts, area, pts.Length);
                            area[pts.Length] = new PointF(pts[pts.Length - 1].X, r.Bottom);
                            area[pts.Length + 1] = new PointF(pts[0].X, r.Bottom);
                            g.FillPolygon(brush, area);
                        }
                        g.DrawLines(pen, pts);
                    }
                    else using (var dot = new SolidBrush(line)) g.FillEllipse(dot, pts[0].X - width, pts[0].Y - width, width * 2, width * 2);
                    head = pts[pts.Length - 1];
                    any = true;
                }
            }
            return any;
        }
        // Splits an area into `count` cells, `columns` per row; a short last row stretches to fill the width.
        private static RectangleF[] Cells(RectangleF area, int count, int columns, float gap)
        {
            var cells = new RectangleF[count];
            if (count == 0) return cells;
            columns = Math.Max(1, Math.Min(columns, count));
            int rows = (count + columns - 1) / columns;
            float rh = (area.Height - gap * (rows - 1)) / rows;
            for (int i = 0; i < count; i++)
            {
                int row = i / columns, col = i % columns, n = Math.Min(columns, count - row * columns);
                float rw = (area.Width - gap * (n - 1)) / n;
                cells[i] = new RectangleF(area.X + col * (rw + gap), area.Y + row * (rh + gap), rw, rh);
            }
            return cells;
        }

        private static Color Hex(int rgb) { return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        private static Color Hex(int rgb, int alpha) { return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), Hex(rgb)); }
        private static Color Fade(Color c, int alpha) { return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c); }
        private static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        // 0..1 sine pulse completing `cycles` (integer) loops per phase cycle.
        private static float Pulse(float phase, int cycles, float offset)
        {
            return (float)(.5 + .5 * Math.Sin(2 * Math.PI * (cycles * phase + offset)));
        }
        private static float Loop(float phase, int cycles, float offset)
        {
            double v = (cycles * phase + offset) % 1;
            return (float)(v < 0 ? v + 1 : v);
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 1) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
        private static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var path = Rounded(r, radius))
            using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
        }
        private static void StrokeRound(Graphics g, RectangleF r, float radius, Color color, float width)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var path = Rounded(r, radius))
            using (var pen = new Pen(color, width)) g.DrawPath(pen, path);
        }
        private static void Fill(Graphics g, RectangleF r, Color color)
        {
            using (var brush = new SolidBrush(color)) g.FillRectangle(brush, r);
        }
        private static void Line(Graphics g, Color color, float width, float x1, float y1, float x2, float y2)
        {
            using (var pen = new Pen(color, width)) g.DrawLine(pen, x1, y1, x2, y2);
        }
        private static void Dot(Graphics g, Color color, float x, float y, float radius)
        {
            using (var brush = new SolidBrush(color)) g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
        }
        private static GraphicsPath Chamfer(RectangleF r, float cut)
        {
            cut = Math.Min(cut, Math.Min(r.Width, r.Height) / 2);
            var path = new GraphicsPath();
            path.AddPolygon(new[] { new PointF(r.X + cut, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, r.Bottom - cut),
                new PointF(r.Right - cut, r.Bottom), new PointF(r.X, r.Bottom), new PointF(r.X, r.Y + cut) });
            return path;
        }
        private static GraphicsPath Hexagon(float cx, float cy, float radius, bool flat)
        {
            var pts = new PointF[6];
            for (int i = 0; i < 6; i++) pts[i] = Polar(cx, cy, radius, i * 60 + (flat ? 0 : 30));
            var path = new GraphicsPath();
            path.AddPolygon(pts);
            return path;
        }
        // Card with a raised tab on its top-left edge and a soft shoulder down to the body.
        private static GraphicsPath Folder(RectangleF r, float tabWidth, float tabHeight, float radius)
        {
            radius = Math.Max(1, Math.Min(radius, Math.Min((r.Height - tabHeight) / 2, r.Width / 4)));
            float d = radius * 2, top = r.Y + tabHeight, s = tabHeight * 1.4f;
            tabWidth = Math.Min(tabWidth, r.Width - s - d);
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddLine(r.X + radius, r.Y, r.X + tabWidth, r.Y);
            path.AddBezier(r.X + tabWidth, r.Y, r.X + tabWidth + s * .55f, r.Y, r.X + tabWidth + s * .45f, top,
                r.X + tabWidth + s, top);
            path.AddLine(r.X + tabWidth + s, top, r.Right - radius, top);
            path.AddArc(r.Right - d, top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
        private static float Noise(float x, float y, int seed)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static readonly object TypeGate = new object();
        private static readonly Dictionary<string, string> TypeCache = new Dictionary<string, string>();
        // First installed family from a comma-separated list that supports the style; Segoe UI otherwise.
        private static Font Type(string families, float px, FontStyle style)
        {
            string key = families + "|" + (int)style, chosen;
            lock (TypeGate)
            {
                if (!TypeCache.TryGetValue(key, out chosen))
                {
                    chosen = "Segoe UI";
                    foreach (string name in families.Split(','))
                    {
                        try
                        {
                            using (var family = new FontFamily(name.Trim()))
                                if (family.IsStyleAvailable(style)) { chosen = family.Name; break; }
                        }
                        catch (ArgumentException) { }
                    }
                    TypeCache[key] = chosen;
                }
            }
            return new Font(chosen, Math.Max(1, px), style, GraphicsUnit.Pixel);
        }
        private static StringFormat Plain(StringAlignment align)
        {
            var fmt = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip);
            fmt.Alignment = align;
            fmt.Trimming = StringTrimming.None;
            return fmt;
        }
        private static float Write(Graphics g, string text, float x, float y, float px, Color color, string families,
            FontStyle style, StringAlignment align)
        {
            if (String.IsNullOrEmpty(text) || px < 2) return 0;
            using (var font = Type(families, px, style))
            using (var brush = new SolidBrush(color))
            using (var fmt = Plain(align))
            {
                g.DrawString(text, font, brush, x, y, fmt);
                return g.MeasureString(text, font, PointF.Empty, fmt).Width;
            }
        }
        private static float Measure(Graphics g, string text, string families, FontStyle style, float px)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            using (var font = Type(families, px, style))
            using (var fmt = Plain(StringAlignment.Near)) return g.MeasureString(text, font, PointF.Empty, fmt).Width;
        }
        // Shrinks toward `min`, then trims with an ellipsis so the text never exceeds `width`.
        private static float Fit(Graphics g, ref string text, string families, FontStyle style, float px, float min, float width)
        {
            if (text == null) text = "";
            float used = Measure(g, text, families, style, px);
            if (used <= width) return px;
            float size = Math.Max(min, Math.Min(px, px * width / Math.Max(1, used) * .98f));
            if (Measure(g, text, families, style, size) <= width) return size;
            string cut = text;
            while (cut.Length > 1)
            {
                cut = cut.Substring(0, cut.Length - 1).TrimEnd();
                if (cut.Length > 0 && Char.IsHighSurrogate(cut[cut.Length - 1])) cut = cut.Substring(0, cut.Length - 1);
                if (Measure(g, cut + "\u2026", families, style, size) <= width) break;
            }
            text = cut + "\u2026";
            return size;
        }
        private static void Center(Graphics g, string text, RectangleF r, float px, Color color, string families, FontStyle style)
        {
            if (String.IsNullOrEmpty(text)) return;
            using (var font = Type(families, px, style))
            using (var brush = new SolidBrush(color))
            using (var fmt = Plain(StringAlignment.Center))
            {
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString(text, font, brush, r, fmt);
            }
        }
        private static void FittedLabel(Graphics g, string text, RectangleF box, float size, Color color, string family,
            FontStyle style, StringAlignment align = StringAlignment.Near)
        {
            size = Fit(g, ref text, family, style, Math.Min(size, box.Height * .74f), 8, box.Width);
            float x = align == StringAlignment.Far ? box.Right : align == StringAlignment.Center ? box.X + box.Width / 2 : box.X;
            Write(g, text, x, box.Y + (box.Height - size * 1.32f) / 2, size, color, family, style, align);
        }
        private static string ScaleLabel(Meter m, float fraction)
        {
            if (fraction < 0) return "--";
            if (m.Scaler != null) return m.Scaler(fraction);
            string value, unit;
            Format(m.C, fraction * m.Ceiling, out value, out unit);
            return unit.Length == 0 ? value : value + " " + unit;
        }
        private static string ReadingLabel(Meter m) { return m.Ready ? m.Full : m.State; }
        private static string MeterNote(Scene sc, int index)
        {
            Meter m = sc.M[index];
            if (m.Stale) return "STALE";
            if (!m.Ready || IsLive(sc.Codes[index])) return m.Detail;
            return "PEAK  " + ScaleLabel(m, m.Peak);
        }
        // Fit the number and its suffix as a pair. Never ellipsize a unit or let it drift onto another baseline.
        private static void Readout(Graphics g, Meter m, RectangleF box, float px, Color ink, Color unit, string family,
            StringAlignment align = StringAlignment.Near, FontStyle style = FontStyle.Bold)
        {
            if (box.Width < 2 || box.Height < 2) return;
            string value = m.Ready ? m.Value : m.State;
            string suffix = m.Ready ? m.Unit : "";
            float cap = CapOf(family, style)[1];
            px = Math.Min(px, box.Height * .84f / cap);
            float small = Math.Min(px, Math.Max(20, px * .52f));
            float gap = suffix.Length == 0 ? 0 : px * (suffix == "%" ? .07f : .12f);
            float number = Span(g, value, px, family, style);
            float total = number + gap + Span(g, suffix, small, family, style);
            float fit = Math.Min(1, (box.Width - 2) / Math.Max(1, total));
            float x = box.X + (box.Width - total * fit) * (align == StringAlignment.Far ? 1 : align == StringAlignment.Center ? .5f : 0);
            float baseline = box.Y + (box.Height + cap * px * fit) / 2;
            Print(g, value, x, baseline - cap * px * fit, px * fit, ink, family, style, StringAlignment.Near);
            if (suffix.Length > 0)
                Print(g, suffix, x + (number + gap) * fit, baseline - cap * small * fit, small * fit, unit, family, style, StringAlignment.Near);
        }
        private static void Shape(Graphics g, Color color, params PointF[] points)
        {
            using (var brush = new SolidBrush(color)) g.FillPolygon(brush, points);
        }
        private static void Halo(Graphics g, RectangleF bounds, Color center)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(bounds);
                using (var light = new PathGradientBrush(path) { CenterColor = center, SurroundColors = new[] { Fade(center, 0) } })
                    g.FillPath(light, path);
            }
        }
        // Letter-spaced text for short ASCII labels.
        private static float Tracked(Graphics g, string text, float x, float y, float px, Color color, string families,
            FontStyle style, float spacing, StringAlignment align)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            using (var font = Type(families, px, style))
            using (var brush = new SolidBrush(color))
            using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip;
                var widths = new float[text.Length];
                float total = 0;
                for (int i = 0; i < text.Length; i++)
                {
                    widths[i] = g.MeasureString(text[i].ToString(), font, PointF.Empty, fmt).Width;
                    total += widths[i] + (i == 0 ? 0 : spacing);
                }
                float cx = align == StringAlignment.Far ? x - total : align == StringAlignment.Center ? x - total / 2 : x;
                for (int i = 0; i < text.Length; i++)
                {
                    g.DrawString(text[i].ToString(), font, brush, cx, y, fmt);
                    cx += widths[i] + spacing;
                }
                return total;
            }
        }
        // Horizontal ticker: `text` repeats seamlessly and scrolls exactly one copy per phase cycle.
        private static void Marquee(Graphics g, RectangleF strip, string text, float px, Color color, string families,
            FontStyle style, float phase, int cycles)
        {
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(strip, CombineMode.Intersect);
                float span = Measure(g, text, families, style, px);
                if (span < 20) return;
                float y = strip.Y + (strip.Height - px * 1.33f) / 2, x = strip.X - Loop(phase, cycles, 0) * span;
                for (; x < strip.Right; x += span) Write(g, text, x, y, px, color, families, style, StringAlignment.Near);
            }
            finally { g.Restore(state); }
        }
    }
}
