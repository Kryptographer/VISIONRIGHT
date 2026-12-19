using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard : IDisposable
    {
        internal const string DefaultLayout = "cpu,gpu,ram,vram,disk,net";
        internal static readonly string[] MetricIds = { "cpu", "gpu", "ram", "vram", "disk", "net",
            "disk-read", "disk-write", "net-down", "net-up", "commit", "processes" };
        internal static readonly string[] MetricNames = { "CPU load", "GPU load", "Physical memory", "Dedicated GPU memory",
            "Disk activity", "Network activity", "Disk read", "Disk write", "Network receive", "Network send",
            "Committed memory", "Processes" };
        internal static readonly string[] MetricDescriptions = { "Windows CPU busy time",
            "Busiest GPU engine, summed across its processes", "Physical memory in use / installed usable memory",
            "Dedicated GPU memory used across reporting adapters", "Read + write across physical disks",
            "Receive + send across reporting interfaces, including virtual", "Read throughput across physical disks",
            "Write throughput across physical disks", "Bytes received across reporting interfaces",
            "Bytes sent across reporting interfaces", "System commit charge / commit limit", "Running system processes" };

        private enum Channel { Cpu, Gpu, Ram, Vram, Disk, Net, Read, Write, Down, Up, Commit, Processes, Count }
        private static readonly Color Ice = Color.FromArgb(103, 222, 249), Mint = Color.FromArgb(118, 231, 183),
            Violet = Color.FromArgb(190, 172, 255), Gold = Color.FromArgb(255, 195, 115);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const int HistoryLimit = 64;
        private readonly object gate = new object();
        private readonly Queue<Sample> trail = new Queue<Sample>(HistoryLimit);
        private readonly Instruments instruments = new Instruments();
        private double requested = Double.NegativeInfinity;
        private bool working, disposed;

        private static int[] Parse(string layout)
        {
            if (String.IsNullOrEmpty(layout) || layout.Length > 96) return null;
            string[] ids = layout.Split(',');
            if (ids.Length > MaxBlocks) return null;
            int[] blocks = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                int k = BlockCode(ids[i]);
                if (k < 0 || Array.IndexOf(blocks, k, 0, i) >= 0) return null;
                blocks[i] = k;
            }
            return blocks;
        }

        internal static bool ValidLayout(string layout) { return Parse(layout) != null; }

        private enum Status { Missing, Warming, Ready }
        private struct Reading
        {
            internal Status State;
            internal double Value;
            internal string Detail;
            internal static Reading Warm { get { return new Reading { State = Status.Warming }; } }
            internal static Reading From(double v, string detail)
            {
                return Good(v) ? new Reading { State = Status.Ready, Value = v, Detail = detail } : new Reading();
            }
        }
        private sealed class Sample
        {
            internal double At;
            internal DateTime Clock;
            internal readonly Reading[] Values = new Reading[(int)Channel.Count];
            internal Reading this[Channel c] { get { return Values[(int)c]; } set { Values[(int)c] = value; } }
        }
        private static double Seconds() { return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency; }
        private static bool Good(double v) { return v >= 0 && !Double.IsInfinity(v); }

        // Demand driven: no polling when the dashboard is hidden, no sampling on the USB/render thread.
        // Only the worker touches the query. If Dispose races an in-flight PDH call the worker closes it.
        private Sample[] GetTrail()
        {
            lock (gate)
            {
                if (disposed) throw new ObjectDisposedException("TelemetryDashboard");
                double now = Seconds();
                if (!working && now - requested >= 1)
                {
                    requested = now;
                    working = true;
                    if (!ThreadPool.QueueUserWorkItem(Collect)) working = false;
                }
                return trail.ToArray();
            }
        }

        private void Collect(object unused)
        {
            Sample result = new Sample();
            try { instruments.Read(result, Seconds()); }
            finally
            {
                lock (gate)
                {
                    if (disposed) instruments.Dispose();
                    else
                    {
                        result.At = Seconds();
                        result.Clock = DateTime.Now;
                        if (trail.Count == HistoryLimit) trail.Dequeue();
                        trail.Enqueue(result);
                    }
                    working = false;
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                trail.Clear();
                if (!working) instruments.Dispose();
            }
        }

        // GetSystemTimes includes idle time in kernel time. A counter reset is not a zero reading.
        internal static double CpuBusy(ulong idle, ulong kernel, ulong user, ulong lastIdle, ulong lastKernel, ulong lastUser)
        {
            if (idle < lastIdle || kernel < lastKernel || user < lastUser) return Double.NaN;
            double total = (double)(kernel - lastKernel) + (user - lastUser), inactive = idle - lastIdle;
            return total > 0 && inactive <= total ? 100 * (total - inactive) / total : Double.NaN;
        }

        // The same hardware engine exposes one PID-prefixed PDH instance per client. Different engines
        // run in parallel, so sum clients by adapter LUID + physical index + engine index, then take max.
        internal static void AddGpuEngine(Dictionary<string, double> totals, string instance, double percent)
        {
            if (!Good(percent) || instance == null || !instance.StartsWith("pid_", StringComparison.OrdinalIgnoreCase)) return;
            int a = instance.IndexOf("_luid_", 4, StringComparison.OrdinalIgnoreCase);
            if (a < 5) return;
            int p = instance.IndexOf("_phys_", a + 6, StringComparison.OrdinalIgnoreCase);
            if (p < 0) return;
            int e = instance.IndexOf("_eng_", p + 6, StringComparison.OrdinalIgnoreCase);
            if (e < 0) return;
            int end = e + 5;
            while (end < instance.Length && instance[end] >= '0' && instance[end] <= '9') end++;
            if (end == e + 5 || (end < instance.Length && instance[end] != '_' && instance[end] != '#')) return;
            string key = instance.Substring(a + 1, end - a - 1);
            double sum;
            totals.TryGetValue(key, out sum);
            totals[key] = sum + percent;
        }
        internal static double BusiestGpu(Dictionary<string, double> totals)
        {
            if (totals.Count == 0) return Double.NaN;
            double max = 0;
            foreach (double sum in totals.Values) max = Math.Max(max, sum);
            return Math.Min(100, max);
        }

        private sealed class Instruments : IDisposable
        {
            private bool haveCpu;
            private ulong idle, kernel, user;
            private double previous = Double.NegativeInfinity;
            private readonly Counters counters = new Counters();

            [DllImport("kernel32.dll")]
            private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

            [StructLayout(LayoutKind.Sequential)]
            private struct PerfInfo
            {
                internal uint Size;
                internal UIntPtr Commit, Limit, Peak, Physical, Available, Cache, Kernel, Paged, Nonpaged, PageSize;
                internal uint Handles, Processes, Threads;
            }
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("psapi.dll")]
            private static extern bool GetPerformanceInfo(out PerfInfo info, uint size);

            internal void Read(Sample s, double now)
            {
                if (now - previous > 5) { haveCpu = false; counters.Reset(); }
                previous = now;
                try
                {
                    ulong i, k, u;
                    if (GetSystemTimes(out i, out k, out u))
                    {
                        s[Channel.Cpu] = haveCpu ? Reading.From(CpuBusy(i, k, u, idle, kernel, user), "System busy time") : Reading.Warm;
                        idle = i; kernel = k; user = u; haveCpu = true;
                    }
                    else haveCpu = false;
                }
                catch (DllNotFoundException) { haveCpu = false; }
                catch (EntryPointNotFoundException) { haveCpu = false; }
                try
                {
                    PerfInfo m;
                    if (GetPerformanceInfo(out m, (uint)Marshal.SizeOf(typeof(PerfInfo))))
                    {
                        ulong total = m.Physical.ToUInt64(), avail = m.Available.ToUInt64();
                        if (avail <= total) s[Channel.Ram] = Pages(total - avail, total, m.PageSize.ToUInt64());
                        s[Channel.Commit] = Pages(m.Commit.ToUInt64(), m.Limit.ToUInt64(), m.PageSize.ToUInt64());
                        s[Channel.Processes] = Reading.From(m.Processes, "Running processes");
                    }
                }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
                try { counters.Read(s, now); }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
            }
            private static Reading Pages(ulong used, ulong capacity, ulong pageSize)
            {
                if (capacity == 0 || pageSize == 0) return new Reading();
                return Reading.From(100.0 * used / capacity,
                    ShortBytes((double)used * pageSize) + " of " + ShortBytes((double)capacity * pageSize));
            }
            public void Dispose() { counters.Reset(); }
        }

        private sealed class Query : SafeHandleZeroOrMinusOneIsInvalid
        {
            private Query() : base(true) { }
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("pdh.dll")]
            private static extern uint PdhCloseQuery(IntPtr query);
            protected override bool ReleaseHandle() { return PdhCloseQuery(handle) == 0; }
        }

        private sealed class Counters
        {
            private const uint MoreData = 0x800007D2, DoubleFormat = 0x8200; // DOUBLE | NOCAP100
            private const int MaxBytes = 4 * 1024 * 1024, MaxItems = 16384;
            private static readonly string[] Paths = { @"\GPU Engine(*)\Utilization Percentage",
                @"\GPU Adapter Memory(*)\Dedicated Usage", @"\PhysicalDisk(_Total)\Disk Read Bytes/sec",
                @"\PhysicalDisk(_Total)\Disk Write Bytes/sec", @"\Network Interface(*)\Bytes Received/sec",
                @"\Network Interface(*)\Bytes Sent/sec" };
            private Query query;
            private readonly IntPtr[] handles = new IntPtr[Paths.Length];
            private double retry = Double.NegativeInfinity;
            private readonly bool[] baseline = new bool[Paths.Length];

            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
            private static extern uint PdhOpenQueryW(string source, UIntPtr data, out Query query);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
            private static extern uint PdhAddEnglishCounterW(Query query, string path, UIntPtr data, out IntPtr counter);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("pdh.dll")]
            private static extern uint PdhCollectQueryData(Query query);
            [StructLayout(LayoutKind.Explicit, Size = 16)]
            private struct Value
            {
                [FieldOffset(0)] internal uint Status;
                [FieldOffset(8)] internal double Number;
            }
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("pdh.dll")]
            private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, out Value value);
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("pdh.dll", ExactSpelling = true)]
            private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, out uint count, IntPtr items);

            internal void Reset()
            {
                if (query != null) query.Dispose();
                query = null;
                Array.Clear(handles, 0, handles.Length);
                Array.Clear(baseline, 0, baseline.Length);
                retry = Double.NegativeInfinity;
            }
            internal void Read(Sample s, double now)
            {
                if (now >= retry)
                {
                    retry = now + 60;
                    if (query == null && PdhOpenQueryW(null, UIntPtr.Zero, out query) != 0)
                    {
                        if (query != null) query.Dispose();
                        query = null;
                        return;
                    }
                    for (int i = 0; i < handles.Length; i++)
                        if (handles[i] == IntPtr.Zero)
                        {
                            IntPtr h;
                            if (PdhAddEnglishCounterW(query, Paths[i], UIntPtr.Zero, out h) == 0) handles[i] = h;
                        }
                }
                if (query == null || PdhCollectQueryData(query) != 0)
                {
                    Array.Clear(baseline, 0, baseline.Length);
                    return;
                }
                s[Channel.Gpu] = ReadOne(0, "Busiest hardware engine");
                s[Channel.Vram] = ReadOne(1, "Dedicated use / all adapters");
                s[Channel.Read] = ReadOne(2, "Read / all physical disks");
                s[Channel.Write] = ReadOne(3, "Write / all physical disks");
                s[Channel.Down] = ReadOne(4, "Receive / all interfaces");
                s[Channel.Up] = ReadOne(5, "Send / all interfaces");
                s[Channel.Disk] = Combined(s[Channel.Read], s[Channel.Write], "R", "W");
                s[Channel.Net] = Combined(s[Channel.Down], s[Channel.Up], "RX", "TX");
            }
            private Reading ReadOne(int i, string detail)
            {
                if (handles[i] == IntPtr.Zero) return new Reading();
                bool first = !baseline[i];
                baseline[i] = true;
                if (first && i != 1) return Reading.Warm;
                if (i == 2 || i == 3)
                {
                    Value v;
                    return PdhGetFormattedCounterValue(handles[i], DoubleFormat, IntPtr.Zero, out v) == 0 && v.Status <= 1
                        ? Reading.From(v.Number, detail) : new Reading();
                }
                return Reading.From(ArrayValue(handles[i], i == 0), detail);
            }
            private static Reading Combined(Reading a, Reading b, string left, string right)
            {
                if (a.State == Status.Missing || b.State == Status.Missing) return new Reading();
                if (a.State != Status.Ready || b.State != Status.Ready) return Reading.Warm;
                return Reading.From(a.Value + b.Value, left + "  " + ShortBytes(a.Value) + "/s     " + right + "  " + ShortBytes(b.Value) + "/s");
            }
            private static double ArrayValue(IntPtr handle, bool gpu)
            {
                uint bytes = 0, count;
                if (PdhGetFormattedCounterArrayW(handle, DoubleFormat, ref bytes, out count, IntPtr.Zero) != MoreData) return Double.NaN;
                for (int attempt = 0; attempt < 2 && bytes > 0 && bytes <= MaxBytes; attempt++)
                {
                    uint capacity = bytes;
                    IntPtr data = Marshal.AllocHGlobal((int)capacity);
                    try
                    {
                        uint status = PdhGetFormattedCounterArrayW(handle, DoubleFormat, ref bytes, out count, data);
                        if (status == MoreData) continue; // processes or adapters changed between the size and data calls
                        // PDH_FMT_COUNTERVALUE_ITEM_W on x64: pointer, status/padding, double.
                        const int stride = 24;
                        if (status != 0 || count == 0 || count > MaxItems || count * stride > capacity) return Double.NaN;
                        var engines = gpu ? new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase) : null;
                        double sum = 0;
                        bool found = false;
                        for (int i = 0; i < count; i++)
                        {
                            int offset = i * stride;
                            if ((uint)Marshal.ReadInt32(data, offset + 8) > 1) continue;
                            double value = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(data, offset + 16));
                            if (!Good(value)) continue;
                            string name = Marshal.PtrToStringUni(Marshal.ReadIntPtr(data, offset));
                            if (String.IsNullOrEmpty(name) || String.Equals(name, "_Total", StringComparison.OrdinalIgnoreCase)) continue;
                            if (gpu) AddGpuEngine(engines, name, value);
                            else { sum += value; found = true; }
                        }
                        return gpu ? BusiestGpu(engines) : found ? sum : Double.NaN;
                    }
                    finally { Marshal.FreeHGlobal(data); }
                }
                return Double.NaN;
            }
        }

        private static bool Percent(Channel c) { return c == Channel.Cpu || c == Channel.Gpu || c == Channel.Ram || c == Channel.Commit; }
        private static Color Accent(Channel c)
        {
            switch (c)
            {
                case Channel.Gpu: case Channel.Vram: return Violet;
                case Channel.Net: case Channel.Down: case Channel.Up: return Mint;
                case Channel.Disk: case Channel.Read: case Channel.Write: return Gold;
                default: return Ice;
            }
        }
        private static void Format(Channel c, double v, out string number, out string unit)
        {
            if (Percent(c)) { number = v.ToString("0", Inv); unit = "%"; return; }
            if (c == Channel.Processes) { number = v.ToString("0", Inv); unit = ""; return; }
            unit = "B";
            if (v >= 1099511627776.0) { v /= 1099511627776.0; unit = "TiB"; }
            else if (v >= 1073741824) { v /= 1073741824; unit = "GiB"; }
            else if (v >= 1048576) { v /= 1048576; unit = "MiB"; }
            else if (v >= 1024) { v /= 1024; unit = "KiB"; }
            number = v.ToString(v < 100 && unit != "B" ? "0.#" : "0", Inv);
            if (c != Channel.Vram) unit += "/s";
        }
        private static string ShortBytes(double bytes)
        {
            string number, unit;
            Format(Channel.Vram, bytes, out number, out unit);
            return number + " " + unit;
        }

        internal string[] DeckReadings()
        {
            return DeckReadings((LiveSnapshot)null);
        }

        // One reading per deck stat: the PC counters first, then any weather and market stats.
        internal string[] DeckReadings(LiveSnapshot live)
        {
            Sample[] history = GetTrail();
            string[] pc = DeckReadings(history.Length == 0 ? null : history[history.Length - 1], Seconds());
            var all = new string[StatIds.Length];
            pc.CopyTo(all, 0);
            for (int i = 0; i < DeckLiveIds.Length; i++) all[MetricIds.Length + i] = DeckLiveReading(i, live);
            return all;
        }

        // Captions that depend on settings, such as a quote tile's symbol; blank entries use the stat name.
        internal static string[] DeckCaptions(LiveSnapshot live)
        {
            var captions = new string[StatIds.Length];
            for (int i = 0; i < DeckLiveIds.Length; i++) captions[MetricIds.Length + i] = DeckLiveCaption(i, live);
            return captions;
        }

        private static string[] DeckReadings(Sample latest, double now)
        {
            var values = new string[MetricIds.Length];
            for (int i = 0; i < values.Length; i++)
            {
                var channel = (Channel)i;
                Reading reading = latest == null ? Reading.Warm : latest[channel];
                if (latest != null && now - latest.At > 5 || reading.State == Status.Missing) values[i] = "Unavailable";
                else if (reading.State == Status.Warming) values[i] = "Warming up";
                else
                {
                    string number, unit;
                    Format(channel, reading.Value, out number, out unit);
                    values[i] = number + (unit.Length == 0 || unit == "%" ? "" : " ") + unit;
                }
            }
            return values;
        }

        internal void Draw(Graphics graphics, Size canvas, string layout)
        {
            Draw(graphics, canvas, layout, 0, false, null);
        }
        internal void Draw(Graphics graphics, Size canvas, string layout, int theme, bool motion)
        {
            Draw(graphics, canvas, layout, theme, motion, null);
        }
        internal void Draw(Graphics graphics, Size canvas, string layout, int theme, bool motion, string title)
        {
            Draw(graphics, canvas, layout, theme, motion, title, null);
        }
        // `live` is the latest weather and market snapshot; null draws live widgets in their waiting state.
        internal void Draw(Graphics graphics, Size canvas, string layout, int theme, bool motion, string title, LiveSnapshot live)
        {
            if (graphics == null) throw new ArgumentNullException("graphics");
            if (canvas.Width <= 0 || canvas.Height <= 0) return;
            Sample[] history = GetTrail();
            int[] channels = Parse(layout) ?? Parse(DefaultLayout);
            Skin skin = Skins[theme >= 0 && theme < Skins.Length ? theme : 0];
            double now = Seconds();
            Paint(graphics, canvas, channels, history, skin, now, motion ? (float)((now % 12) / 12) : .25f, DisplayTitle(title), live, motion);
        }

        internal const int TitleLimit = 32;
        // Blank means "this PC": the dashboard shows the computer name, never the design name.
        internal static bool ValidTitle(string title)
        {
            if (title == null) return true;
            if (title.Length > TitleLimit || title.Trim() != title) return false;
            foreach (char ch in title) if (Char.IsControl(ch)) return false;
            return true;
        }
        internal static string CleanTitle(string title)
        {
            if (title == null) return "";
            var text = new System.Text.StringBuilder(title.Length);
            foreach (char ch in title) if (!Char.IsControl(ch)) text.Append(ch);
            string clean = text.ToString().Trim();
            if (clean.Length > TitleLimit) clean = clean.Substring(0, TitleLimit).TrimEnd();
            if (clean.Length > 0 && Char.IsHighSurrogate(clean[clean.Length - 1])) clean = clean.Substring(0, clean.Length - 1).TrimEnd();
            return clean;
        }
        internal static string MachineTitle()
        {
            try { return CleanTitle(Environment.MachineName); }
            catch (InvalidOperationException) { return "THIS PC"; }
        }
        private static string DisplayTitle(string title)
        {
            string clean = CleanTitle(title);
            if (clean.Length == 0) clean = MachineTitle();
            return clean.Length == 0 ? "THIS PC" : clean;
        }

        private static void Paint(Graphics graphics, Size canvas, int[] channels, Sample[] history, Skin skin, double now, float phase,
            string title, LiveSnapshot live = null, bool animated = true)
        {
            GraphicsState state = graphics.Save();
            try
            {
                float scale = Math.Min(canvas.Width, canvas.Height) / 480f;
                float w = canvas.Width / scale, h = canvas.Height / scale;
                graphics.ScaleTransform(scale, scale);
                graphics.SmoothingMode = SmoothingMode.None;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var brush = new SolidBrush(skin.Background)) graphics.FillRectangle(brush, 0, 0, w, h);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Sample last = history.Length == 0 ? null : history[history.Length - 1];
                if (last != null && now - last.At > 5) last = null;
                if (skin.Id >= FirstComposition)
                {
                    Compose(graphics, w, h, channels, last, history, skin, phase, title, null, live, animated);
                    return;
                }
                SkinBoard(graphics, w, h, skin, phase, title, last, channels, Meters(channels, last, history, live));
            }
            finally { graphics.Restore(state); }
        }

        // Percentages use 0-100; rates and counts use a 1-2-5 ceiling over the last minute.
        private static double Ceiling(Channel c, Sample last, Sample[] history)
        {
            if (Percent(c)) return 100;
            double start = last == null ? Double.PositiveInfinity : last.At - 60, max = c == Channel.Processes ? 1 : 1024;
            foreach (Sample frame in history)
                if (frame.At >= start && frame[c].State == Status.Ready) max = Math.Max(max, frame[c].Value);
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(max))), norm = max / magnitude;
            return magnitude * (norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 5 ? 5 : 10);
        }
        private static void Segment(Graphics g, float bottom, List<PointF> points, Pen pen, Brush fill, Brush dot)
        {
            if (points.Count == 0) return;
            PointF first = points[0], end = points[points.Count - 1];
            if (points.Count > 1)
            {
                PointF[] line = points.ToArray();
                points.Add(new PointF(end.X, bottom)); points.Add(new PointF(first.X, bottom));
                g.FillPolygon(fill, points.ToArray());
                g.DrawLines(pen, line);
            }
            g.FillEllipse(dot, end.X - 2, end.Y - 2, 4, 4);
            points.Clear();
        }
    }
}
