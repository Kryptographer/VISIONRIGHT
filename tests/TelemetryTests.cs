using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Visionright
{
    internal static class TelemetryTests
    {
        private static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Telemetry: " + message);
        }

        internal static void Run()
        {
            Require(TelemetryDashboard.ValidLayout(TelemetryDashboard.DefaultLayout), "valid default layout");
            Require(TelemetryDashboard.ValidLayout("net-up,cpu") && TelemetryDashboard.ValidLayout("vram"), "ordered subsets");
            foreach (string invalid in new[] { null, "", "cpu,cpu", "cpu,", "unknown", " cpu", "cpu,gpu,ram,vram,disk,net,commit" })
                Require(!TelemetryDashboard.ValidLayout(invalid), "reject malformed layout: " + invalid);

            Require(TelemetryDashboard.CpuBusy(170, 240, 190, 120, 150, 180) == 50, "kernel includes idle");
            Require(Double.IsNaN(TelemetryDashboard.CpuBusy(99, 200, 200, 100, 100, 100)), "reject CPU counter reset");
            Require(Double.IsNaN(TelemetryDashboard.CpuBusy(10, 50, 50, 10, 50, 50)), "wait for nonzero interval");

            var engines = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            TelemetryDashboard.AddGpuEngine(engines, "_Total", 100);
            TelemetryDashboard.AddGpuEngine(engines, "unrecognized", 80);
            Require(Double.IsNaN(TelemetryDashboard.BusiestGpu(engines)), "unrecognized GPU instances are not zero load");
            TelemetryDashboard.AddGpuEngine(engines, "pid_6_luid_0x0_0x1_phys_0_eng_3_engtype_3D", 29);
            TelemetryDashboard.AddGpuEngine(engines, "pid_9_luid_0x0_0x1_phys_0_eng_3_engtype_3D#1", 31);
            TelemetryDashboard.AddGpuEngine(engines, "pid_9_luid_0x0_0x1_phys_0_eng_1_engtype_Copy", 55);
            TelemetryDashboard.AddGpuEngine(engines, "pid_9_luid_0x0_0x2_phys_0_eng_3_engtype_3D", 34);
            TelemetryDashboard.AddGpuEngine(engines, "pid_9_luid_0x0_0x1_phys_0_eng_3_engtype_3D", Double.NaN);
            Require(engines.Count == 3 && TelemetryDashboard.BusiestGpu(engines) == 60, "sum clients, not distinct engines/adapters");

            TelemetryDashboard.CheckDesigns();
            TelemetryDashboard.CheckReadouts();
            TelemetryDashboard.CheckQuietReadings();
            TelemetryDashboard.CheckDeckReadings();
            TelemetryDashboard.CheckPixelSampling();
            using (var dash = new TelemetryDashboard())
            {
                foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
                using (var frame = new Bitmap(size.Width, size.Height))
                using (var g = Graphics.FromImage(frame))
                {
                    string layout = "";
                    for (int n = 0; n < 6; n++)
                    {
                        layout += (n == 0 ? "" : ",") + TelemetryDashboard.MetricIds[n];
                        dash.Draw(g, size, layout);
                        Require(frame.GetPixel(22, 74).ToArgb() != frame.GetPixel(3, 3).ToArgb(), "tile is drawn for " + layout);
                    }
                }
            }
        }

#if TELEMETRY_TEST
        // A blank or "-" argument means "not given" (PowerShell drops empty arguments).
        private static string Option(string[] args, int index)
        {
            return args.Length > index && args[index].Length > 0 && args[index] != "-" ? args[index] : null;
        }

        [STAThread]
        private static void Main(string[] args)
        {
            Run();
            if (Array.IndexOf(args, "--stress") >= 0) TelemetryDashboard.CheckCadence();
            if (args.Length == 3 && args[0] == "--sheet") TelemetryDashboard.RenderSheet(args[1], Int32.Parse(args[2]));
            if (args.Length >= 2 && args[0] == "--contact") TelemetryDashboard.RenderContact(args[1], Option(args, 2));
            if (args.Length >= 6 && args[0] == "--studio") TelemetryDashboard.RenderStudio(args[1], args[2], Int32.Parse(args[3]), args[4], Int32.Parse(args[5]), Option(args, 6));
            if (args.Length == 4 && args[0] == "--live-real") TelemetryDashboard.RenderRealSheet(args[1], args[2], args[3]);
            if (args.Length == 5 && args[0] == "--docs") TelemetryDashboard.RenderDocs(args[1], args[2], args[3], args[4]);
            if (args.Length >= 2 && args[0] == "--live-sheet")
                TelemetryDashboard.RenderLiveSheet(args[1], Option(args, 2), Option(args, 3), Option(args, 4), Option(args, 5));
            Console.WriteLine("Telemetry tests passed.");
        }
#endif
    }

    internal sealed partial class TelemetryDashboard
    {
#if TELEMETRY_TEST
        [DllImport("user32.dll")]
        private static extern uint GetGuiResources(IntPtr process, uint flags);
        internal static void CheckCadence()
        {
            using (var dash = new TelemetryDashboard())
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
            using (var bmp = new Bitmap(1280, 480))
            using (var g = Graphics.FromImage(bmp))
            {
                IntPtr processHandle = process.Handle;
                uint first = GetGuiResources(processHandle, 0);
                double start = Seconds(), drawSeconds = 0;
                for (int i = 0; i < 72; i++)
                {
                    double before = Seconds();
                    dash.Draw(g, bmp.Size, DefaultLayout, i % 10, true);
                    drawSeconds += Seconds() - before;
                    int wait = (int)((start + (i + 1) * .1 - Seconds()) * 1000);
                    if (wait > 0) System.Threading.Thread.Sleep(wait);
                }
                lock (dash.gate)
                {
                    if (dash.trail.Count < 2 || dash.trail.Count > Math.Ceiling(Seconds() - start) + 1)
                        throw new Exception("Sample cadence followed paint cadence.");
                    Sample latest = null;
                    foreach (Sample s in dash.trail) latest = s;
                    var names = new List<string>();
                    for (int i = 0; i < latest.Values.Length; i++)
                        if (latest.Values[i].State == Status.Ready) names.Add(MetricIds[i]);
                    uint end = GetGuiResources(processHandle, 0);
                    if (end > first + 4) throw new Exception("Unexpected GDI handle growth.");
                    Console.WriteLine("72 renders; {0} samples in {1:F1} s; {2:F1} ms/paint; GDI objects {3} -> {4}; ready: {5}",
                        dash.trail.Count, Seconds() - start, drawSeconds * 1000 / 72, first, end, String.Join(",", names.ToArray()));
                }
            }
        }
#endif
        // Frozen fixture: live, idle, unavailable and warming traces without requiring a GPU.
        private static Sample[] Fixture()
        {
            var frames = new Sample[44];
            for (int i = 0; i < frames.Length; i++)
            {
                var s = new Sample { At = 100 + i, Clock = new DateTime(2024, 1, 1, 12, 0, i) };
                for (int j = 0; j < (int)Channel.Count; j++)
                    if (i != 13)
                        s.Values[j] = Reading.From(Percent((Channel)j) ? 40 + Math.Sin(i * .3 + j) * 33 : i * 11531, "Local measurement");
                frames[i] = s;
            }
            Sample last = frames[frames.Length - 1];
            last[Channel.Gpu] = new Reading(); last[Channel.Vram] = Reading.Warm;
            return frames;
        }
#if TELEMETRY_TEST
        // Writes every design at both panel orientations to <folder>\NN-name-landscape.png / -portrait.png.
        internal static void RenderSheet(string folder, int blocks)
        {
            Sample[] frames = Fixture();
            Sample last = frames[frames.Length - 1];
            if (blocks < 1 || blocks > MetricIds.Length) throw new ArgumentOutOfRangeException("blocks");
            var channels = new int[blocks];
            for (int i = 0; i < blocks; i++) channels[i] = i;
            System.IO.Directory.CreateDirectory(folder);
            foreach (Skin skin in Skins)
                foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
                using (var frame = new Bitmap(size.Width, size.Height))
                using (var g = Graphics.FromImage(frame))
                {
                    PaintFixture(g, size, channels, frames, skin, last, .25f, "ZERO", last.Clock);
                    frame.Save(System.IO.Path.Combine(folder, skin.Id.ToString("00") + "-" + ThemeNames[skin.Id].Replace(' ', '-').ToLowerInvariant() +
                        (size.Width > size.Height ? "-landscape" : "-portrait") + ".png"), ImageFormat.Png);
                }
        }
#endif
        private static void PaintFixture(Graphics g, Size size, int[] channels, Sample[] history, Skin skin,
            Sample last, float phase, string title, DateTime localTime)
        {
            if (!UsesWallClock(skin.Id))
            {
                Paint(g, size, channels, history, skin, last.At, phase, title);
                return;
            }
            var state = g.Save();
            try
            {
                // These fixtures are captured at the panel's native short side (480), without scaling.
                g.Clear(skin.Background);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Compose(g, size.Width, size.Height, channels, last, history, skin, phase, title, localTime);
            }
            finally { g.Restore(state); }
        }

        private static void CheckCivilClock(Graphics g, Bitmap frame, int[] channels, Sample[] history, Skin skin, Sample last)
        {
            Size size = frame.Size;
            const float paused = .25f;
            DateTime justBefore = new DateTime(2024, 12, 31, 23, 59, 59);
            foreach (Sample source in new[] { last, null })
            {
                PaintFixture(g, size, channels, history, skin, source, paused, "TEST-RIG", justBefore);
                int at59 = Fingerprint(frame);
                PaintFixture(g, size, channels, history, skin, source, paused, "TEST-RIG", justBefore.AddMilliseconds(900));
                if (Fingerprint(frame) != at59) throw new Exception("Decoration moved with animation off: " + ThemeNames[skin.Id]);
                PaintFixture(g, size, channels, history, skin, source, paused, "TEST-RIG", justBefore.AddSeconds(1));
                if (Fingerprint(frame) == at59) throw new Exception("Civil clock missed midnight: " + ThemeNames[skin.Id]);
            }
            if (!ClockOnly(skin.Id))
            {
                PaintFixture(g, size, new[] { (int)Channel.Gpu }, history, skin, last, paused, "TEST-RIG", justBefore);
                int noGpu = Fingerprint(frame);
                Reading saved = last[Channel.Gpu];
                try
                {
                    last[Channel.Gpu] = Reading.From(74, "Local measurement");
                    PaintFixture(g, size, new[] { (int)Channel.Gpu }, history, skin, last, paused, "TEST-RIG", justBefore);
                    if (Fingerprint(frame) == noGpu) throw new Exception("Configured reading missing: " + ThemeNames[skin.Id]);
                }
                finally { last[Channel.Gpu] = saved; }
            }

            // The production entry point must read wall time, not the frozen telemetry sample or animation phase.
            DateTime before = DateTime.Now;
            Paint(g, size, channels, history, skin, last.At, paused, "TEST-RIG");
            DateTime after = DateTime.Now;
            int actual = Fingerprint(frame);
            PaintFixture(g, size, channels, history, skin, last, paused, "TEST-RIG", before);
            if (Fingerprint(frame) != actual)
            {
                PaintFixture(g, size, channels, history, skin, last, paused, "TEST-RIG", after);
                if (Fingerprint(frame) != actual) throw new Exception("Clock did not show local render time: " + ThemeNames[skin.Id]);
            }
        }

        internal static void CheckPixelSampling()
        {
            using (var stream = typeof(TelemetryDashboard).Assembly.GetManifestResourceStream("Visionright.PixelCartridges.png"))
            using (var atlas = new Bitmap(stream))
            using (var frame = new Bitmap(48, 48))
            using (var g = Graphics.FromImage(frame))
            {
                foreach (Sprite sprite in Enum.GetValues(typeof(Sprite)))
                {
                    g.Clear(Color.Magenta);
                    using (var stage = new PixelStage(g, new RectangleF(0, 0, 48, 48), 1))
                        stage.Stamp(sprite, 0, 0, 3);
                    for (int y = 0; y < 48; y++)
                        for (int x = 0; x < 48; x++)
                        {
                            Color source = atlas.GetPixel(((int)sprite % 8) * 16 + x / 3, ((int)sprite / 8) * 16 + y / 3);
                            if (frame.GetPixel(x, y).ToArgb() != (source.A == 0 ? Color.Magenta : source).ToArgb())
                                throw new Exception("Sprite sampling must retain hard edges and transparency: " + sprite);
                        }
                }
            }
        }
        internal static void CheckDesigns()
        {
            Sample[] frames = Fixture();
            Sample last = frames[frames.Length - 1];
            var timing = new Meter { Runs = new List<PointF[]> { new[] { new PointF(0, 0), new PointF(.30f, .5f) },
                new[] { new PointF(2f / 3, .5f), new PointF(1, 1) } } };
            var sectors = SectorMeans(timing);
            if (sectors[0] != .25f || sectors[1] != -1 || sectors[2] != .75f)
                throw new Exception("Sector history must include zero, preserve empty windows and include the latest sample.");
            if (ThemeNames.Length != Skins.Length) throw new Exception("Every design needs a picker name and a skin.");
            var seen = new HashSet<int>();
            foreach (int[] section in SectionDesigns)
                foreach (int id in section)
                    if (id < 0 || id >= Skins.Length || !seen.Add(id)) throw new Exception("Design listed twice or out of range: " + id);
            if (seen.Count != Skins.Length || SectionNames.Length != SectionDesigns.Length || BrowseOrder().Length != Skins.Length)
                throw new Exception("Every design needs exactly one section.");
            foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
            using (var frame = new Bitmap(size.Width, size.Height))
            using (var g = Graphics.FromImage(frame))
            {
                var signatures = new HashSet<int>();
                var channels = new int[MetricIds.Length];
                for (int i = 0; i < channels.Length; i++) channels[i] = i;
                foreach (Skin skin in Skins)
                {
                    PaintFixture(g, size, channels, frames, skin, last, .25f, "TEST-RIG", last.Clock);
                    int paused = Fingerprint(frame);
                    PaintFixture(g, size, channels, frames, skin, last, .25f, "TEST-RIG", last.Clock);
                    if (Fingerprint(frame) != paused || !signatures.Add(paused))
                        throw new Exception("Unstable paused or duplicate design: " + ThemeNames[skin.Id]);
                    PaintFixture(g, size, channels, frames, skin, last, .70f, "TEST-RIG", last.Clock);
                    if (Fingerprint(frame) == paused) throw new Exception("No motion in " + ThemeNames[skin.Id]);
                    PaintFixture(g, size, channels, frames, skin, last, .25f, "OTHER-RIG", last.Clock);
                    if (Fingerprint(frame) == paused) throw new Exception("Title not drawn in " + ThemeNames[skin.Id]);
                    if (UsesWallClock(skin.Id)) CheckCivilClock(g, frame, channels, frames, skin, last);
                    if (skin.Id >= 50 && skin.Id <= 53) CheckFieldInstrument(g, frame, frames, skin, last);
                    if (skin.Id >= 73 && skin.Id <= 79)
                    {
                        var plate = new Rectangle(28, 111, size.Width > size.Height ? 670 : 420, 335);
                        int print = Fingerprint(frame, plate);
                        PaintFixture(g, size, channels, frames, skin, last, .70f, "OTHER-RIG", last.Clock);
                        if (Fingerprint(frame, plate) == print)
                            throw new Exception("The instrument artwork itself did not animate: " + ThemeNames[skin.Id]);
                    }
                }
                // Every layout must cope with one to twelve blocks, a maximum-length title and a stale feed.
                string longest = new string('W', TitleLimit);
                for (int n = 1; n <= MetricIds.Length; n++)
                {
                    var subset = new int[n];
                    Array.Copy(channels, subset, n);
                    foreach (Skin skin in Skins)
                    {
                        Paint(g, size, subset, frames, skin, last.At, .5f, longest);
                        Paint(g, size, subset, frames, skin, last.At + 60, .5f, longest);
                    }
                }
            }
        }
        internal static void CheckDeckReadings()
        {
            var sample = new Sample { At = 10 };
            sample[Channel.Gpu] = Reading.From(0, "");
            sample[Channel.Cpu] = Reading.Warm;
            sample[Channel.Vram] = Reading.From(2684354560, "");
            sample[Channel.Down] = Reading.From(1048576, "");
            sample[Channel.Processes] = Reading.From(42, "");
            var values = DeckReadings(sample, 11);
            if (values[(int)Channel.Gpu] != "0%" || values[(int)Channel.Cpu] != "Warming up" || values[(int)Channel.Ram] != "Unavailable" ||
                values[(int)Channel.Vram] != "2.5 GiB" || values[(int)Channel.Down] != "1 MiB/s" || values[(int)Channel.Processes] != "42" ||
                DeckReadings(null, 10)[(int)Channel.Gpu] != "Warming up" || DeckReadings(sample, 16)[(int)Channel.Gpu] != "Unavailable")
                throw new Exception("Deck readings must distinguish measured zero, warm-up and missing/stale counters, and retain units.");
            var board = LinkDeck.Empty.SetStat(0, "Graphics", "gpu", Color.Teal).Set(1, "Notes", "https://example.org", Color.Navy);
            using (var first = board.Render(values))
            {
                sample[Channel.Gpu] = Reading.From(73, "");
                using (var next = board.Render(DeckReadings(sample, 12)))
                {
                    var valueBox = new Rectangle(12, 132, 224, 90);
                    var linkBox = new Rectangle(256, 0, 256, 240);
                    if (Fingerprint(first, valueBox) == Fingerprint(next, valueBox) ||
                        Fingerprint(first, linkBox) != Fingerprint(next, linkBox))
                        throw new Exception("A new GPU sample must update the visible number without changing neighboring link tiles.");
                }
            }
        }

        internal static void CheckReadouts()
        {
            var sample = new Sample { At = 23 };
            sample[Channel.Down] = Reading.From(128 * 1048576, "");
            sample[Channel.Cpu] = Reading.From(0, "");
            sample[Channel.Vram] = Reading.Warm;
            int[] channels = Parse("net-down,cpu,gpu,vram");
            Meter[] meters = Meters(channels, sample, new[] { sample });
            Meter[] expired = Meters(channels, null, new[] { sample });
            Meter[] starting = Meters(channels, null, new Sample[0]);
            if (!meters[1].Ready || meters[1].Value != "0" || meters[2].State != "OFFLINE" || meters[3].State != "WARMING" ||
                expired[0].Ready || expired[0].Warming || expired[0].Runs.Count != 0 || !starting[0].Warming)
                throw new Exception("The panel must distinguish zero, startup, missing and expired samples.");

            using (var frame = new Bitmap(178, 78))
            using (var g = Graphics.FromImage(frame))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                var box = new Rectangle(16, 10, 146, 58);
                foreach (var align in new[] { StringAlignment.Near, StringAlignment.Center, StringAlignment.Far })
                {
                    g.Clear(Color.Black);
                    Readout(g, meters[0], box, 110, Color.White, Color.Red, Numeral, align);
                    int digits = 0, unit = 0;
                    for (int y = 0; y < frame.Height; y++)
                        for (int x = 0; x < frame.Width; x++)
                        {
                            Color pixel = frame.GetPixel(x, y);
                            if (pixel.R == 0) continue;
                            if (!box.Contains(x, y)) throw new Exception("A rate escaped its readout box.");
                            if (pixel.G > 160) digits++;
                            else if (pixel.R > 160) unit++;
                        }
                    if (digits == 0 || unit == 0) throw new Exception("A narrow readout lost its number or rate unit.");
                }
            }
        }

        // Near-idle sensors (or a quiet minute after a spike) give tiny nonzero levels. GDI+ reports
        // wide-pen arcs shorter than about 0.2 px as "Out of memory", which used to stop the stream.
        internal static void CheckQuietReadings()
        {
            Sample[] frames = Fixture();
            Sample last = frames[frames.Length - 1];
            int[] channels = Parse(DefaultLayout);
            foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
            using (var frame = new Bitmap(size.Width, size.Height))
            using (var g = Graphics.FromImage(frame))
                foreach (double level in new[] { 1e-6, 1e-5, 1e-4, 4e-4, 1e-3, 3e-3 })
                {
                    for (int j = 0; j < (int)Channel.Count; j++)
                        if (Percent((Channel)j)) last.Values[j] = Reading.From(level * 100, "Fixture");
                    foreach (Skin skin in Skins)
                    {
                        try { PaintFixture(g, size, channels, frames, skin, last, .25f, "TEST-RIG", last.Clock); }
                        catch (OutOfMemoryException) { throw new Exception("Near-idle level " + level + " broke " + ThemeNames[skin.Id]); }
                    }
                }
        }
        // Inspect the mechanism or trace, not its numeric label: a dial with moving digits but static art is a regression.
        private static void CheckFieldInstrument(Graphics g, Bitmap frame, Sample[] history, Skin skin, Sample last)
        {
            bool tall = frame.Height > frame.Width;
            Rectangle area = skin.Id == 50 ? (tall ? new Rectangle(24,160,400,320) : new Rectangle(20,118,675,282)) :
                skin.Id == 51 ? (tall ? new Rectangle(18,170,445,430) : new Rectangle(16,87,1246,215)) :
                skin.Id == 52 ? (tall ? new Rectangle(30,145,406,305) : new Rectangle(45,99,448,355)) :
                (tall ? new Rectangle(240,240,123,962) : new Rectangle(660,95,374,332));
            int[] lead = { (int)Channel.Cpu };
            Reading saved = last[Channel.Cpu];
            try
            {
                last[Channel.Cpu] = Reading.From(5, "Fixture");
                Paint(g, frame.Size, lead, history, skin, last.At, .25f, "RIG");
                int low = Fingerprint(frame, area);
                last[Channel.Cpu] = Reading.From(95, "Fixture");
                Paint(g, frame.Size, lead, history, skin, last.At, .25f, "RIG");
                if (Fingerprint(frame, area) == low) throw new Exception("Art did not respond to the selected sensor: " + ThemeNames[skin.Id]);
            }
            finally { last[Channel.Cpu] = saved; }
        }
        private static int Fingerprint(Bitmap image)
        {
            return Fingerprint(image, new Rectangle(0, 0, image.Width, image.Height));
        }
        private static int Fingerprint(Bitmap image, Rectangle area)
        {
            int hash = 17;
            BitmapData data = image.LockBits(area,
                ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int[] row = new int[area.Width];
                for (int y = 0; y < area.Height; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, data.Stride * y), row, 0, row.Length);
                    foreach (int pixel in row) hash = unchecked(hash * 31 + pixel);
                }
            }
            finally { image.UnlockBits(data); }
            return hash;
        }
    }
}
