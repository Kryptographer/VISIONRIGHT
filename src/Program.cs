using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace Visionright
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(uint processId);
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetStdHandle(int id);

        [STAThread]
        private static int Main(string[] args)
        {
            // A Windows-subsystem EXE has no console flash. Keep redirected diagnostic streams;
            // attach only when a command was run from a console without inherited handles.
            if (args.Length != 0 && GetStdHandle(-11) == IntPtr.Zero && GetStdHandle(-12) == IntPtr.Zero)
                AttachConsole(UInt32.MaxValue);
            EmbeddedSdk.Register();
            return Run(args);
        }

        // Install the resolver before the JIT sees MainForm or any of its WebView2 field types.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Run(string[] args)
        {
            if (RequestsDriverServicing(args))
            {
                Console.Error.WriteLine("Driver servicing is disabled in portable Visionright. Nothing was changed. " +
                    "For installation or removal, ask your administrator to use the signed driver's own tools. " +
                    "Use --display-status alone for read-only diagnostics.");
                return 2;
            }
            bool status = Array.Exists(args, value => String.Equals(value, "--display-status", StringComparison.OrdinalIgnoreCase));
            if (status && args.Length != 1)
            {
                Console.Error.WriteLine("Use --display-status alone for read-only local display diagnostics. Nothing was changed.");
                return 2;
            }
            bool start = Array.IndexOf(args, "--start") >= 0, smoke = Array.IndexOf(args, "--gui-smoke") >= 0,
                telemetry = Array.IndexOf(args, "--telemetry") >= 0;
            bool gui = args.Length == 0 || (args.Length == 1 && (start || smoke || telemetry)) ||
                (args.Length == 2 && start && telemetry);
            if (!gui && (start || smoke || telemetry))
            {
                Console.Error.WriteLine("Use --gui-smoke alone, or open the GUI with optional --telemetry and --start.");
                return 2;
            }
            try
            {
                SetProcessDpiAwarenessContext(new IntPtr(-4));
                if (status) return VirtualScreen.Status();
                if (args.Length == 1 && args[0] == "--self-test") return SelfTest.Run();
                if (args.Length == 1 && args[0] == "--licenses") { EmbeddedSdk.PrintLicenses(); return 0; }
                if (args.Length == 1 && args[0] == "--panels")
                {
                    var panels = PanelDevice.Find();
                    Console.WriteLine("Matching Thermalright HID interfaces: " + panels.Count);
                    foreach (PanelDevice panel in panels) Console.WriteLine(panel.Label);
                    return 0;
                }
                if (args.Length == 3 && args[0] == "--video-self-test") return SelfTest.LocalPlayback(args[1], args[2]);
                if (args.Length == 1 && args[0] == "--displays")
                {
                    var targets = StandaloneDisplay.Find();
                    Console.WriteLine("Independent 1280x480 virtual outputs: " + targets.Count);
                    foreach (var target in targets) Console.WriteLine(target);
                    return 0;
                }
                if ((args.Length == 3 || args.Length == 4) && args[0] == "--league-preview")
                    return LeaguePreview(args[1], args[2], args.Length == 4 ? args[3] : null);
                if (gui)
                {
                    bool created;
                    using (var single = new Mutex(true, Instance, out created))
                    {
                        if (!created && args.Length == 0) return 0;
                        if (!created) throw new IOException("Visionright is already running. Open its tray icon.");
                        Application.EnableVisualStyles();
                        Application.SetCompatibleTextRenderingDefault(false);
                        using (var form = new MainForm(start || smoke, smoke, telemetry))
                        {
                            if (smoke) Application.Run(form);
                            else form.RunInTray();
                            return form.ExitCode;
                        }
                    }
                }
                if (args.Length < 1 || args.Length > 2 ||
                    Array.IndexOf(new[] { "--inspect", "--probe", "--test", "--capture-test", "--benchmark" }, args[0]) < 0)
                    throw new ArgumentException(
                        "Options: --telemetry [--start], --start, --displays, --display-status, --league-preview <screenshot> <out.png> [allgamedata.json], " +
                        "--panels, --inspect/--probe/--test/--capture-test/--benchmark [panel ID], --gui-smoke, --self-test, " +
                        "--video-self-test <moving local clip> <new test-data folder>, --licenses.");
                bool acquired;
                using (var single = new Mutex(true, Instance, out acquired))
                {
                    if (!acquired) throw new IOException("Close the running Visionright app before using diagnostics.");
                    RunDiagnostic(args[0], args.Length == 2 ? args[1] : null);
                }
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("ERROR: " + error.Message);
                if (smoke) Console.Error.WriteLine(error.StackTrace);
                if (gui && !smoke)
                    MessageBox.Show(error.Message, "Visionright", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private const string Instance = "Local\\Visionright-0416-5302";

        internal static bool RequestsDriverServicing(string[] args)
        {
            return Array.Exists(args, value => String.Equals(value, "--install-display", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(value, "--remove-display", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(value, "--remove-display-elevated", StringComparison.OrdinalIgnoreCase));
        }

        // Renders what League mode would put on the panel for a saved full-client screenshot, using the same detection.
        private static int LeaguePreview(string screenshot, string output, string json)
        {
            using (var shot = new Bitmap(screenshot))
            using (var panel = new Bitmap(FrameCodec.Width, FrameCodec.Height, PixelFormat.Format24bppRgb))
            {
                var client = new Rectangle(Point.Empty, shot.Size);
                int span = LeagueMinimap.SearchSide(client.Size);
                bool left;
                int side;
                using (Bitmap strip = shot.Clone(new Rectangle(0, client.Height - span, client.Width, span), PixelFormat.Format24bppRgb))
                    side = LeagueScene.Detect(strip, span, out left);
                bool detected = side > 0;
                if (!detected) { side = LeagueMinimap.EstimateSide(client.Size); left = false; }
                Rectangle region = LeagueMinimap.Corner(client, side, left);
                LeagueSnapshot snapshot = json == null ? null : LeagueSnapshot.Parse(File.ReadAllText(json));
                Rectangle map, stats;
                LeagueCard.Layout(panel.Size, LeagueLayout.MapAndStats, left, out map, out stats);
                using (Graphics g = Graphics.FromImage(panel))
                {
                    g.Clear(Color.Black);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(shot, map, region, GraphicsUnit.Pixel);
                    LeagueCard.Stats(g, stats, snapshot, left, false);
                }
                panel.Save(output, ImageFormat.Png);
                Console.WriteLine("Client " + client.Width + "x" + client.Height + ": minimap " + region + (detected ? " auto-detected" : " estimated") +
                    (left ? " (left corner)" : " (right corner)") + "; card " + (snapshot == null ? "without match data" :
                    snapshot.Champion + " " + snapshot.Kills + "/" + snapshot.Deaths + "/" + snapshot.Assists + " at " + LeagueCard.Clock(snapshot.GameTime)) +
                    " -> " + output);
            }
            return 0;
        }

        private static void RunDiagnostic(string command, string id)
        {
            Console.WriteLine("Windows monitors: " + Screen.AllScreens.Length);
            foreach (Screen screen in Screen.AllScreens)
                Console.WriteLine("Monitor: " + screen.DeviceName + " " + screen.Bounds);
            PanelDevice panel = PanelDevice.Select(PanelDevice.Find(), id);
            using (var device = new HidDevice(panel))
            {
                Console.WriteLine("Panel " + panel.Label + ": 0416:5302 firmware " + device.Version.ToString("X4"));
                Console.WriteLine("HID reports: input=" + device.Caps.InputLength +
                    " output=" + device.Caps.OutputLength + " feature=" + device.Caps.FeatureLength);
                if (command == "--inspect") return;
                device.Identify();
                Console.WriteLine("Verified profile: PM=128 SUB=1, 1280x480 JPEG.");
                if (command == "--probe") return;
                if (command != "--test" && Screen.PrimaryScreen == null)
                    throw new IOException("No desktop monitor is available for capture.");
                if (command == "--benchmark") { Benchmark(device); return; }
                var clock = Stopwatch.StartNew();
                long bytes = 0;
                int sent = 0;
                if (command == "--capture-test")
                {
                    CaptureOptions[] cases = Cases();
                    CaptureOptions rotated = PrimaryZone(1, 90);
                    using (var renderer = new FrameRenderer())
                        foreach (CaptureOptions options in new[] { cases[0], cases[2], cases[3], cases[4], FollowPointer(), rotated })
                        {
                            for (int frame = 0; frame < 8; frame++)
                            {
                                byte[] packet = FrameCodec.Encode(renderer.Render(options), options.Quality);
                                device.Write(packet);
                                bytes += packet.Length;
                                sent++;
                                Thread.Sleep(150);
                            }
                            Console.WriteLine("Capture " + options.Mode + " scale=" + options.ZoneScale + " rotation=" +
                                options.Rotation + ": region=" + renderer.LastRegion + " -> 1280x480");
                        }
                }
                else
                    for (int frame = 0; frame < 30; frame++)
                    {
                        using (Bitmap image = FrameCodec.Pattern(frame))
                        {
                            byte[] packet = FrameCodec.Encode(image);
                            device.Write(packet);
                            bytes += packet.Length;
                            sent++;
                        }
                        Thread.Sleep(200);
                    }
                Console.WriteLine("USB stream completed: frames=" + sent + " bytes=" + bytes +
                    " elapsed_ms=" + clock.ElapsedMilliseconds + " errors=0");
                Console.WriteLine("USB transfer completion is not visual confirmation of the physical panel.");
            }
        }

        private static CaptureOptions PrimaryZone(double scale, int rotation)
        {
            Screen screen = Screen.PrimaryScreen;
            var options = new CaptureOptions { Monitor = screen.DeviceName, MonitorKey = StandaloneDisplay.MirrorKey(screen.DeviceName),
                Mode = CaptureMode.Zone, ZoneScale = scale, Rotation = rotation };
            Point corner = DesktopCapture.Preset(screen.Bounds, screen.WorkingArea,
                DesktopCapture.ZoneSize(screen.Bounds.Size, DesktopCapture.Canvas(rotation), scale), ContentAlignment.BottomRight);
            options.ZoneX = corner.X;
            options.ZoneY = corner.Y;
            return options;
        }

        private static CaptureOptions FollowPointer()
        {
            string name = Screen.PrimaryScreen.DeviceName;
            return new CaptureOptions { Monitor = name, MonitorKey = StandaloneDisplay.MirrorKey(name), Mode = CaptureMode.FollowPointer };
        }

        private static CaptureOptions[] Cases()
        {
            string name = Screen.PrimaryScreen.DeviceName;
            string key = StandaloneDisplay.MirrorKey(name);
            return new[]
            {
                PrimaryZone(1, 0), PrimaryZone(2, 0),
                new CaptureOptions { Monitor = name, MonitorKey = key, Mode = CaptureMode.Fill },
                new CaptureOptions { Monitor = name, MonitorKey = key, Mode = CaptureMode.Fit },
                PrimaryZone(3, 0)
            };
        }

        // Measures each pipeline stage on the primary monitor so FPS and quality defaults can be chosen from data.
        private static void Benchmark(HidDevice device)
        {
            string[] names = { "Panel area 1:1", "Panel area 2x", "Whole monitor fill", "Whole monitor fit", "Panel area 3x" };
            CaptureOptions[] cases = Cases();
            using (var renderer = new FrameRenderer())
            {
                for (int index = 0; index < cases.Length; index++)
                {
                    renderer.Render(cases[index]);
                    var clock = Stopwatch.StartNew();
                    Bitmap frame = null;
                    for (int run = 0; run < 10; run++) frame = renderer.Render(cases[index]);
                    string line = String.Format("{0,-19} region={1}x{2} render={3:0.0}ms", names[index],
                        renderer.LastRegion.Width, renderer.LastRegion.Height, clock.Elapsed.TotalMilliseconds / 10);
                    foreach (int quality in SettingsStore.Qualities)
                    {
                        clock.Restart();
                        byte[] packet = null;
                        for (int run = 0; run < 5; run++) packet = FrameCodec.Encode(frame, quality);
                        line += String.Format("  q{0}: {1:0.0}ms {2:0}KB", quality, clock.Elapsed.TotalMilliseconds / 5,
                            packet.Length / 1024.0);
                    }
                    Console.WriteLine(line);
                }
                Bitmap zone = renderer.Render(cases[0]);
                var detector = new ChangeDetector();
                detector.Changed(zone);
                var timer = Stopwatch.StartNew();
                for (int run = 0; run < 20; run++) detector.Changed(zone);
                Console.WriteLine(String.Format("Unchanged-frame check: {0:0.00}ms", timer.Elapsed.TotalMilliseconds / 20));
                foreach (int quality in new[] { SettingsStore.Qualities[0], SettingsStore.Qualities[2] })
                {
                    byte[] packet = FrameCodec.Encode(zone, quality);
                    timer.Restart();
                    for (int run = 0; run < 30; run++) device.Write(packet);
                    double milliseconds = timer.Elapsed.TotalMilliseconds / 30;
                    Console.WriteLine(String.Format("USB q{0}: {1:0}KB/frame {2:0.0}ms/frame = {3:0.00}MB/s, transfer limit {4:0} FPS",
                        quality, packet.Length / 1024.0, milliseconds, packet.Length / 1000.0 / milliseconds, 1000 / milliseconds));
                }
            }
            Console.WriteLine("USB transfer completion is not visual confirmation of the physical panel.");
        }
    }
}
