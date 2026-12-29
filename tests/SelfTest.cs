using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Visionright
{
    internal static class SelfTest
    {
        private static int assertions;

        internal static int Run()
        {
            using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using (var mark = icon == null ? null : icon.ToBitmap())
                Check(mark != null && mark.GetPixel(mark.Width / 2, mark.Height / 4).ToArgb() == Color.Red.ToArgb() &&
                    mark.GetPixel(mark.Width / 3, mark.Height / 2).GetBrightness() > .8f &&
                    mark.GetPixel(mark.Width * 3 / 4, mark.Height / 2).ToArgb() == Color.Black.ToArgb(),
                    "Windows reads the Visionright desktop icon from the executable");
            // Construct the real studio with defaults; never show it, start USB, or load user settings.
            using (var studio = new MainForm(false, true))
                Check(studio.Controls.Count > 0 && studio.Text == "Visionright", "Studio initialized");
            LoaderIntegrity();
            Check(FrameCodec.Fit(new Size(5120, 1440), new Size(1280, 480)) ==
                new Rectangle(0, 60, 1280, 360), "Ultrawide aspect ratio preserved");
            Check(FrameCodec.Fit(new Size(1920, 1080), new Size(1280, 480)) ==
                new Rectangle(213, 0, 853, 480), "16:9 aspect ratio preserved");
            Check(DesktopCapture.Crop(new Rectangle(-1920, 0, 1920, 1080), new Point(-2500, -5), new Size(1280, 480)) ==
                new Rectangle(-1920, 0, 1280, 480), "Negative-coordinate left edge clamps");
            Check(DesktopCapture.Crop(new Rectangle(-1920, 0, 1920, 1080), new Point(100, 2000), new Size(1280, 480)) ==
                new Rectangle(-1280, 600, 1280, 480), "Right and bottom edges clamp");
            Check(DesktopCapture.Crop(new Rectangle(10, 20, 800, 600), Point.Empty, new Size(1280, 480)) ==
                new Rectangle(10, 20, 800, 480), "Small monitors never capture beyond bounds");
            foreach (int length in new[] { 492, 493, 1024 })
            {
                var jpeg = new byte[length];
                jpeg[0] = 0xFF; jpeg[1] = 0xD8; jpeg[length - 2] = 0xFF; jpeg[length - 1] = 0xD9;
                byte[] packet = FrameCodec.Packet(jpeg);
                Check(packet.Length == (length == 492 ? 512 : length == 493 ? 1024 : 1536), "Boundary padding " + length);
                Check(BitConverter.ToInt32(packet, 16) == length && packet[20] == 0xFF, "Payload offset/length " + length);
                Check(packet[packet.Length - 1] == (length == 492 ? 0xD9 : 0), "Zero padding " + length);
            }
            ExpectArgument(delegate { FrameCodec.Packet(new byte[4]); }, "Invalid JPEG rejected");
            var identity = new byte[36];
            identity[0] = 0xDA; identity[1] = 0xDB; identity[2] = 0xDC; identity[3] = 0xDD;
            identity[4] = 1; identity[5] = 128; identity[12] = 1;
            HidDevice.ValidateIdentity(identity);
            identity[5] = 52;
            ExpectIdentityRejection(identity, "A different panel sharing the USB ID is rejected");
            identity[5] = 128; identity[12] = 0;
            ExpectIdentityRejection(identity, "A failed identity query is rejected");
            ExpectIdentityRejection(new byte[6], "A truncated identity query is rejected");
            ExpectArgument(delegate
            {
                var oversized = new byte[450000];
                oversized[0] = 0xFF; oversized[1] = 0xD8;
                oversized[449998] = 0xFF; oversized[449999] = 0xD9;
                FrameCodec.Packet(oversized);
            }, "Firmware payload limit enforced");
            using (Bitmap image = FrameCodec.Pattern(1))
            {
                byte[] packet = FrameCodec.Encode(image);
                Check(packet[0] == 0xDA && packet[1] == 0xDB && packet[2] == 0xDC && packet[3] == 0xDD &&
                    packet[4] == 2 && packet[6] == 0 && BitConverter.ToUInt16(packet, 8) == 1280 &&
                    BitConverter.ToUInt16(packet, 10) == 480 && BitConverter.ToInt32(packet, 12) == 2,
                    "Documented JPEG frame header");
                using (var stream = new MemoryStream(packet, 20, BitConverter.ToInt32(packet, 16)))
                using (Image decoded = Image.FromStream(stream))
                    Check(decoded.Width == 1280 && decoded.Height == 480, "Actual JPEG decodes at native resolution");
                Check(FrameCodec.Encode(image, 90).Length > FrameCodec.Encode(image, 65).Length,
                    "Sharp-text quality keeps more detail than smooth-motion quality");
                ExpectArgument(delegate { FrameCodec.Encode(image, 20); }, "Out-of-range JPEG quality rejected");
            }
            PanelGeometry();
            SettingsRoundTrip();
            DeckButtons();
            VideoSources();
            TelemetryTests.Run();
            LiveTests.Run();
            var layout = new CaptureOptions { Mode = CaptureMode.Telemetry, DashboardLayout = "gpu,cpu", DashboardTheme = 17, DashboardMotion = false,
                DashboardTitle = "Rig = Alpha 01" };
            var restoredDashboard = SettingsStore.Parse(SettingsStore.Format(layout), new CaptureOptions());
            Check(restoredDashboard.Mode == CaptureMode.Telemetry && restoredDashboard.DashboardLayout == "gpu,cpu" &&
                restoredDashboard.DashboardTheme == 17 && !restoredDashboard.DashboardMotion && restoredDashboard.DashboardTitle == "Rig = Alpha 01",
                "Telemetry order, design, motion and title persist");
            Check(SettingsStore.Parse(new[] { "Dashboard=cpu,cpu", "DashboardTheme=99", "DashboardMotion=-1" }, new CaptureOptions()).DashboardLayout ==
                TelemetryDashboard.DefaultLayout, "Malformed dashboard does not replace a valid layout");
            Check(SettingsStore.Parse(new[] { "DashboardTheme=" + TelemetryDashboard.ThemeNames.Length }, new CaptureOptions()).DashboardTheme == 0,
                "Out-of-range dashboard design is ignored");
            var named = new CaptureOptions { DashboardTitle = "Desk" };
            Check(SettingsStore.Parse(new[] { "DashboardTitle=" + new string('W', TelemetryDashboard.TitleLimit + 1) }, named).DashboardTitle == "Desk" &&
                SettingsStore.Parse(new[] { "DashboardTitle=Bad\u0007Bell" }, named).DashboardTitle == "Desk" &&
                SettingsStore.Parse(new[] { "DashboardTitle=" }, named).DashboardTitle == "", "Over-long and control-character titles are rejected; blank restores the PC name");
            Check(Array.IndexOf(SettingsStore.Format(new CaptureOptions { DashboardTitle = "  Two\r\nLines  " }), "DashboardTitle=TwoLines") >= 0,
                "Saved titles cannot inject extra settings lines");
            DashboardArrows();
            ChangeDetection();
            Sender();
            DualPanels();
            IndependentScreen();
            DeckDisplayLayout();
            VirtualScreenPolicy();
            League();
            Console.WriteLine("Self-test passed: " + assertions + " assertions.");
            return 0;
        }

        private static void DeckButtons()
        {
            const string address = "https://example.org/search?q=a%20b&tab=1#top";
            Color custom;
            Check(LinkDeck.TryColor("#42b9c1", out custom) && LinkDeck.Hex(custom) == "#42B9C1", "Custom six-digit RGB color accepted");
            Color invalid;
            Check(!LinkDeck.TryColor("#12 456", out invalid) && !LinkDeck.TryColor("#123", out invalid) && !LinkDeck.TryColor("#ABCDEF00", out invalid),
                "Hex tile color rejects malformed, shorthand and alpha input");
            var deck = LinkDeck.Empty.Set(9, "Docs = search", address, custom).SetStat(3, "", "gpu", Color.Navy);
            var loaded = SettingsStore.Parse(SettingsStore.Format(new CaptureOptions { Mode = CaptureMode.Deck, Deck = deck }), new CaptureOptions());
            Check(loaded.Mode == CaptureMode.Deck && loaded.Deck[9].Label == "Docs = search" && loaded.Deck[9].Url.AbsoluteUri == address &&
                loaded.Deck[9].Fill.ToArgb() == custom.ToArgb() && loaded.Deck[0] == null && LinkDeck.Empty[9] == null,
                "Named web buttons and custom colors round-trip without changing other slots");
            Check(LinkDeck.Ink(Color.Navy) == Color.White && LinkDeck.Ink(Color.Yellow) == Color.Black, "Tile text contrasts on dark and light colors");
            Check(loaded.Deck.HasStats && loaded.Deck[3].IsStat && loaded.Deck[3].Url == null && loaded.Deck[3].Label == "" &&
                TelemetryDashboard.MetricIds[loaded.Deck[3].MetricIndex] == "gpu" && loaded.Deck[3].Fill.ToArgb() == Color.Navy.ToArgb(),
                "A live GPU tile restores next to a web link without needing a URL");
            var old = SettingsStore.Parse(new[] { "Deck4Label=Guide", "Deck4Url=https://example.org/" }, new CaptureOptions());
            Check(!old.Deck.HasStats && old.Deck[3].Url.Host == "example.org", "Older URL-only boards remain static and clickable");
            var switched = deck.SetStat(9, "Disk reads", "disk-read", custom).Set(3, "Guide", address, Color.Navy);
            Check(switched[9].Url == null && switched[9].Label == "Disk reads" && !switched[3].IsStat && !switched.Clear(9).HasStats,
                "Changing tile type discards the old action; clearing the last metric returns to static rendering");
            var preview = new Rectangle(70, 50, 640, 240);
            Check(LinkDeck.Hit(preview, new Point(646, 230)) == 9 && LinkDeck.Hit(preview, new Point(198, 100)) == -1 &&
                LinkDeck.Hit(preview, new Point(50, 30)) == -1, "Scaled preview targets the right cell but not gutters or chrome");
            using (var editor = new DeckEditor())
            {
                var opened = new List<Uri>();
                editor.OpenRequested += opened.Add;
                editor.SetDeck(loaded.Deck); editor.Press(3); editor.Press(0);
                Check(opened.Count == 0, "Restoring the deck or pressing a stat or empty tile cannot launch a link");
                editor.Press(9); editor.SetDeck(deck.Clear(9)); editor.Press(9);
                Check(opened.Count == 1 && opened[0].AbsoluteUri == address, "Only an explicit press on a configured tile launches its saved URL");
                editor.SetDeck(loaded.Deck); editor.OpenLink(3); editor.OpenLink(0); editor.OpenLink(-1); editor.OpenLink(9);
                Check(opened.Count == 2 && opened[1].AbsoluteUri == address, "Monitor clicks launch only saved links; stats, empty tiles and gaps do nothing");
            }
            using (Bitmap empty = LinkDeck.Empty.Render(), populated = deck.Render())
            {
                var detector = new ChangeDetector();
                detector.Changed(empty);
                Check(populated.Size == new Size(1280, 480) && populated.GetPixel(1250, 445).ToArgb() == custom.ToArgb() &&
                    empty.GetPixel(1250, 445).ToArgb() != custom.ToArgb() && detector.Changed(populated) && !detector.Changed(populated) &&
                    FrameCodec.Encode(populated).Length > 0, "An edited deck yields a changed native USB frame without capturing a monitor");
            }
            foreach (string input in new[] { "file:///C:/test.txt", "javascript:void(0)", @"\\server\share", "https://user:pass@example.org",
                "https://example.org\r\nMode=1", "ms-settings:", "https://example.org/\" argument" })
            {
                bool rejected = false;
                try { deck.Set(0, "Blocked", input, custom); }
                catch (FormatException) { rejected = true; }
                Check(rejected, "Only an unambiguous web destination can be assigned");
            }
        }

        private static void LoaderIntegrity()
        {
            string root = Path.Combine(Path.GetTempPath(), "Visionright-loader-" + Guid.NewGuid().ToString("N"));
            try
            {
                string path;
                using (var loader = EmbeddedSdk.OpenLoader(root)) path = loader.Name;
                using (var edit = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    int first = edit.ReadByte();
                    edit.Position = 0;
                    edit.WriteByte((byte)(first ^ 1));
                }
                bool rejected = false;
                try { using (EmbeddedSdk.OpenLoader(root)) { } }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected, "A same-length modified SDK cache entry is rejected before use");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        internal static int LocalPlayback(string file, string testFolder)
        {
            var source = VideoSource.Parse(false, Path.GetFullPath(file), false, "", "");
            string root = Path.GetFullPath(testFolder);
            if (Directory.Exists(root)) throw new IOException("Specify a new folder for the disposable video test data.");
            Directory.CreateDirectory(root);
            using (var form = new Form { Text = "Visionright local playback check", ClientSize = new Size(640, 280) })
            using (var stage = new DeviceStage { Dock = DockStyle.Fill })
            using (var player = new VideoPlayer(root))
            using (var timer = new System.Windows.Forms.Timer { Interval = 100 })
            {
                int frames = 0, changes = 0;
                long seen = -1;
                string error = null;
                var elapsed = Stopwatch.StartNew();
                var detector = new ChangeDetector();
                form.Controls.Add(stage);
                player.ClosedOrFailed += reason => { error = reason; form.Close(); };
                form.Shown += delegate { player.Open(stage, source, 12, VideoFraming.Default); timer.Start(); };
                timer.Tick += delegate {
                    if (elapsed.Elapsed.TotalSeconds > 60) { error = "No changing decoded video frames within 60 seconds."; form.Close(); return; }
                    using (var frame = player.Copy(ref seen))
                    {
                        if (frame == null) return;
                        if (!player.IsMuted || frame.Size != new Size(FrameCodec.Width, FrameCodec.Height))
                            error = "Expected muted, panel-sized decoded frames.";
                        if (detector.Changed(frame)) changes++;
                        if ((++frames >= 5 && changes >= 2) || error != null) form.Close();
                    }
                };
                Application.Run(form);
                if (error != null || frames < 5 || changes < 2) throw new IOException(error ?? "Playback check closed early.");
                using (var loader = EmbeddedSdk.OpenLoader(root))
                using (var process = Process.GetCurrentProcess())
                {
                    bool found = false;
                    foreach (ProcessModule module in process.Modules)
                        if (String.Equals(module.FileName, loader.Name, StringComparison.OrdinalIgnoreCase)) found = true;
                    if (!found) throw new IOException("Playback did not use the packaged x64 WebView2 loader.");
                }
                Console.WriteLine("Local video: {0} decoded 1280x480 frames ({1} different from previous); controller muted; packaged x64 loader verified.", frames, changes);
            }
            return 0;
        }

        private static void VideoSources()
        {
            const string id = "M7lc1UVf-VE";
            foreach (string link in new[] { "https://www.youtube.com/watch?v=" + id + "&t=9", "https://youtu.be/" + id + "?si=q",
                "youtube.com/shorts/" + id })
            {
                VideoSource source = VideoSource.Parse(true, link, true, "1:02.5", "1:01:04");
                Check(source.Location == id && source.StartSeconds == 62.5 && source.EndSeconds == 3664, "YouTube ID and loop markers parsed");
                CaptureOptions roundTrip = SettingsStore.Parse(SettingsStore.Format(new CaptureOptions { Mode = CaptureMode.Video, Video = source }), new CaptureOptions());
                Check(roundTrip.Mode == CaptureMode.Video && source.SameAs(roundTrip.Video), "Muted video mode and section survive settings reload");
            }
            VideoSource local = VideoSource.Parse(false, @"C:\Movies\mood = rain.webm", false, "bad", "bad");
            Check(!local.IsYouTube && !local.Segment && local.SameAs(SettingsStore.Parse(
                SettingsStore.Format(new CaptureOptions { Video = local }), new CaptureOptions()).Video), "Whole-file loop ignores unused markers");
            var framing = new VideoFraming { Mode = VideoFit.Fill, Zoom = 165, X = 7, Y = 90, YouTubeSize = 65 };
            var saved = SettingsStore.Parse(SettingsStore.Format(new CaptureOptions { Video = local, Picture = framing }), new CaptureOptions());
            Check(saved.Picture.Mode == VideoFit.Fill && saved.Picture.Zoom == 165 && saved.Picture.X == 7 &&
                saved.Picture.Y == 90 && saved.Picture.YouTubeSize == 65, "Local crop, zoom, position and independent YouTube size survive a restart");
            var invalid = SettingsStore.Parse(new[] { "VideoFit=4", "VideoZoom=0", "VideoPanX=-1", "VideoPanY=101", "YouTubeSize=200" }, new CaptureOptions());
            Check(invalid.Picture.Mode == VideoFit.Fit && invalid.Picture.Zoom == 100 && invalid.Picture.X == 50 &&
                invalid.Picture.Y == 50 && invalid.Picture.YouTubeSize == 100, "Invalid or legacy picture settings keep the centered, uncropped default");
            foreach (string[] bad in new[] {
                new[]{"yt", "https://youtube.com.example/watch?v=" + id, "0", "10"},
                new[]{"yt", "https://www.youtube.com/watch?v=" + id + "&v=another_idX", "0", "10"},
                new[]{"yt", "https://youtu.be/" + id, "1:60", "3:00"},
                new[]{"yt", "https://youtu.be/" + id, "2", "2"},
                new[]{"file", @"\\server\share\clip.mp4", "0", "2"},
                new[]{"file", @"C:\Movies\page.html", "0", "2"} })
            {
                bool rejected = false;
                try { VideoSource.Parse(bad[0] == "yt", bad[1], true, bad[2], bad[3]); }
                catch (FormatException) { rejected = true; }
                Check(rejected, "Invalid video input rejected");
            }
        }

        private static void DashboardArrows()
        {
            using (var editor = new DashboardEditor())
            {
                int changes = 0;
                int[] order = TelemetryDashboard.BrowseOrder();
                int first = order[0], last = order[order.Length - 1];
                var seen = new System.Collections.Generic.HashSet<int>(order);
                Check(order.Length == TelemetryDashboard.ThemeNames.Length && seen.Count == order.Length &&
                    TelemetryDashboard.SectionNames.Length == TelemetryDashboard.SectionDesigns.Length,
                    "Every dashboard design belongs to exactly one section");
                for (int d = 0; d < order.Length; d++)
                    Check(Array.IndexOf(TelemetryDashboard.SectionDesigns[TelemetryDashboard.SectionOf(d)], d) >= 0, "Section lookup finds design " + d);
                Check(editor.Theme == first, "The picker opens on the first design of the first section");
                editor.Changed += delegate { changes++; };
                editor.Cycle(-1);
                Check(editor.Theme == last && changes == 1, "Previous design wraps from the first to the last across sections");
                editor.Cycle(1);
                Check(editor.Theme == first && changes == 2, "Next design wraps back to the first and applies live");
                int hop = TelemetryDashboard.SectionDesigns[0].Length;
                editor.Cycle(hop);
                Check(editor.Theme == TelemetryDashboard.SectionDesigns[1][0] && changes == 3, "The arrows continue into the next section");
                editor.Theme = 0;
                Check(editor.Theme == 0 && changes == 4, "A saved design opens in its own section");
                editor.Theme = 0;
                Check(changes == 4, "Re-selecting the same design is not a change");
                editor.TitleValue = "  Rig\tOne  ";
                Check(editor.TitleValue == "RigOne" && changes == 5, "Typed titles are cleaned and applied live");
                editor.TitleValue = "";
                Check(editor.TitleValue == "", "Use PC name clears the custom title");
            }
        }

        private static void VirtualScreenPolicy()
        {
            foreach (string flag in new[] { "--install-display", "--remove-display", "--remove-display-elevated" })
                Check(Program.RequestsDriverServicing(new[] { "--start", flag.ToUpperInvariant(), "--self-test" }),
                    "Legacy servicing switch takes precedence: " + flag);
            Check(!Program.RequestsDriverServicing(new[] { "--display-status" }), "Read-only status is not a servicing request");
            Check(VirtualScreen.IsHardwareId(@"root\MTTVDD") && !VirtualScreen.IsHardwareId(@"ROOT\MttVDDSimilar") &&
                !VirtualScreen.IsHardwareId("Other MttVDD display"), "Only exact supported hardware IDs match");
            var panel = new VirtualScreen.Output { Source = "screen2", Target = "path2" };
            var list = new List<VirtualScreen.Output> { panel };
            Check(VirtualScreen.SelectOutput(list, "", false) == panel && VirtualScreen.SelectOutput(list, "absent", false) == null,
                "Only first-time attach may select a unique target without its key");
            var other = new VirtualScreen.Output { Source = "screen3", Target = "path3" };
            list.Add(other);
            Check(VirtualScreen.SelectOutput(list, "", false) == null && VirtualScreen.SelectOutput(list, "PATH2", false) == panel,
                "Multiple sources cannot be inferred; an exact known target may reattach");
            other.Target = "PATH2";
            Check(VirtualScreen.SelectOutput(list, "path2", false) == null, "An ambiguous saved target cannot reattach");
            other.Target = null;
            Check(VirtualScreen.SelectOutput(list, "path2", false) == null, "An unresolved source prevents automatic changes");
            list.Remove(other);
            panel.Active = true;
            Check(VirtualScreen.SelectOutput(list, "path2", false) == null, "An already active source cannot be claimed or resized");
            Check(VirtualScreen.SelectOutput(list, "", true) == null && VirtualScreen.SelectOutput(list, "absent", true) == null &&
                VirtualScreen.SelectOutput(list, "PATH2", true) == panel, "Detach requires the exact nonempty target even with only one output");
            panel.Protected = true;
            Check(VirtualScreen.SelectOutput(list, "path2", true) == null, "A primary or otherwise protected source cannot be detached");
        }

        private static void League()
        {
            Color gold = Color.FromArgb(142, 121, 71);
            using (var right = new Bitmap(300, 300, PixelFormat.Format24bppRgb))
            using (var left = new Bitmap(300, 300, PixelFormat.Format24bppRgb))
            using (var none = new Bitmap(300, 300, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(right))
                using (var pen = new Pen(gold))
                {
                    g.Clear(Color.Black);
                    g.DrawLine(pen, 100, 100, 299, 100);
                    g.DrawLine(pen, 100, 100, 100, 299);
                }
                using (Graphics g = Graphics.FromImage(left))
                using (var pen = new Pen(gold))
                {
                    g.Clear(Color.Black);
                    g.DrawLine(pen, 0, 100, 199, 100);
                    g.DrawLine(pen, 199, 100, 199, 299);
                }
                using (Graphics g = Graphics.FromImage(none)) g.Clear(Color.FromArgb(40, 60, 30));
                bool onLeft;
                Check(LeagueMinimap.Detect(right, out onLeft) == 200 && !onLeft, "Minimap frame found in the right corner");
                Check(LeagueMinimap.Detect(left, out onLeft) == 200 && onLeft, "Minimap frame found in the left corner");
                Check(LeagueMinimap.Detect(none, out onLeft) == 0, "No frame, no minimap");
                using (var dark = new Bitmap(64, 64, PixelFormat.Format24bppRgb))
                    Check(LeagueMinimap.Black(dark) && !LeagueMinimap.Black(none), "Exclusive-fullscreen black capture is recognised");
            }
            Rectangle map, stats;
            Size wide = new Size(1280, 480);
            LeagueCard.Layout(wide, LeagueLayout.MapAndStats, false, out map, out stats);
            Check(map == new Rectangle(800, 0, 480, 480) && stats == new Rectangle(0, 0, 800, 480), "Map beside stats on the right");
            LeagueCard.Layout(wide, LeagueLayout.MapAndStats, true, out map, out stats);
            Check(map == new Rectangle(0, 0, 480, 480) && stats == new Rectangle(480, 0, 800, 480), "Mirrored HUD puts the map on the left");
            LeagueCard.Layout(wide, LeagueLayout.MapOnly, false, out map, out stats);
            Check(map == new Rectangle(400, 0, 480, 480) && stats.IsEmpty, "Map-only layout centres the square map");
            Check(LeagueMinimap.EstimateSide(new Size(5120, 1440)) == 558 &&
                LeagueMinimap.Corner(new Rectangle(0, 0, 5120, 1440), 558, false) == new Rectangle(4562, 882, 558, 558),
                "Largest minimap estimate on the ultrawide client");
            LeagueSnapshot snapshot = LeagueSnapshot.Parse("{\"activePlayer\":{\"riotId\":\"Me#NA1\",\"currentGold\":1234.5,\"level\":7}," +
                "\"allPlayers\":[{\"riotId\":\"Me#NA1\",\"championName\":\"Ahri\",\"team\":\"CHAOS\",\"level\":7,\"isDead\":false," +
                "\"scores\":{\"kills\":3,\"deaths\":1,\"assists\":4,\"creepScore\":88,\"wardScore\":5.2}}," +
                "{\"riotId\":\"You#NA1\",\"championName\":\"Lux\",\"team\":\"ORDER\",\"scores\":{\"kills\":2}}]," +
                "\"events\":{\"Events\":[{\"EventName\":\"TurretKilled\",\"TurretKilled\":\"Turret_T1_L_03_A\"}," +
                "{\"EventName\":\"DragonKill\",\"KillerName\":\"You#NA1\"}]},\"gameData\":{\"gameMode\":\"CLASSIC\",\"gameTime\":754.2}}");
            Check(snapshot != null && snapshot.Champion == "Ahri" && snapshot.Team == "CHAOS" && snapshot.Kills == 3 &&
                snapshot.Deaths == 1 && snapshot.Assists == 4 && snapshot.CreepScore == 88 && snapshot.Gold == 1234.5 &&
                snapshot.ChaosKills == 3 && snapshot.OrderKills == 2 && snapshot.ChaosTowers == 1 && snapshot.OrderDragons == 1 &&
                snapshot.Mode == "CLASSIC" && LeagueCard.Clock(snapshot.GameTime) == "12:34", "Live Client Data parsed");
            var saved = new CaptureOptions { Mode = CaptureMode.League, LeagueLayout = LeagueLayout.MapOnly, LeagueAuto = false, LeagueSize = 420 };
            CaptureOptions loaded = SettingsStore.Parse(SettingsStore.Format(saved), new CaptureOptions());
            Check(loaded.Mode == CaptureMode.League && loaded.LeagueLayout == LeagueLayout.MapOnly && !loaded.LeagueAuto &&
                loaded.LeagueSize == 420, "League settings persist");
            Check(SettingsStore.Parse(new[] { "LeagueSize=9999", "LeagueLayout=4" }, new CaptureOptions()).LeagueSize == 560,
                "Out-of-range League settings keep defaults");
        }

        private static void IndependentScreen()
        {
            Size native = new Size(1280, 480);
            Check(StandaloneDisplay.Eligible(true, false, 1, native), "Extended non-primary native virtual screen is eligible");
            Check(!StandaloneDisplay.Eligible(false, false, 1, native) && !StandaloneDisplay.Eligible(true, true, 1, native) &&
                !StandaloneDisplay.Eligible(true, false, 2, native) && !StandaloneDisplay.Eligible(true, false, 1, new Size(1920, 1080)),
                "Physical, primary, duplicated and wrong-size screens are not independent panel targets");
            var first = new StandaloneDisplay { Source = "screen1", Target = "path1" };
            var list = new List<StandaloneDisplay> { first };
            Check(StandaloneDisplay.Select(list, "") == first && StandaloneDisplay.Select(list, "missing") == null,
                "Disconnected saved target is not substituted");
            list.Add(new StandaloneDisplay { Source = "screen2", Target = "path2" });
            Check(StandaloneDisplay.Select(list, "") == null && StandaloneDisplay.Select(list, "PATH1") == first,
                "Multiple virtual desktops require a choice");
            list.Add(new StandaloneDisplay { Source = "screen3", Target = "PATH1" });
            Check(StandaloneDisplay.Select(list, "path1") == null, "Duplicate target identities cannot receive deck input or supply capture frames");
            first.Bounds = new Rectangle(-1280, -120, 1280, 480);
            Check(first.IsAt("SCREEN1", first.Bounds) && !first.IsAt("screen2", first.Bounds) &&
                !first.IsAt("screen1", new Rectangle(0, 0, 1280, 480)), "A moved or rebound monitor invalidates the sampled desktop rectangle");
            var interactive = new CaptureOptions { Mode = CaptureMode.Deck, DeckOnMonitor = true };
            using (var renderer = new FrameRenderer())
            {
                bool refused = false;
                try { renderer.Render(interactive); } catch (IOException) { refused = true; }
                Check(refused, "Deck monitor capture with no verified target never falls back to the primary monitor");
            }
            Check(!SettingsStore.Parse(SettingsStore.Format(interactive), new CaptureOptions()).DeckOnMonitor,
                "Restoring a deck does not opt a user into changing Windows display topology");
            using (var window = new DeckMonitor(() => null, () => null,
                slot => { throw new Exception("Unexpected deck click"); }, message => { throw new Exception(message); }))
            {
                bool refused = false;
                try { window.PlaceOnTarget(); } catch (IOException) { refused = true; }
                Check(refused && !window.Visible && !window.IsHandleCreated,
                    "No eligible target: refuse placement before showing a window on any screen");
            }
            var restored = SettingsStore.Parse(SettingsStore.Format(new CaptureOptions { Mode = CaptureMode.Standalone,
                StandaloneKey = "path2" }), new CaptureOptions());
            Check(restored.Mode == CaptureMode.Standalone && restored.StandaloneKey == "path2", "Standalone choice persists");
        }

        private static void DeckDisplayLayout()
        {
            var main = new StandaloneDisplay { Source = @"\\.\DISPLAY7", Target = "monitor-a", Primary = true, Bounds = new Rectangle(0, 0, 1920, 1080) };
            var left = new StandaloneDisplay { Source = @"\\.\DISPLAY2", Target = "monitor-b", Bounds = new Rectangle(-1080, -420, 1080, 1920) };
            var screens = new List<StandaloneDisplay> { left, main };
            var deck = new StandaloneDisplay { Source = @"\\.\DISPLAY9", Target = "deck", Bounds = DeckPlacement.Choose(screens, null) };
            string directions;
            var learned = DeckPlacement.Observe(screens, deck, out directions);
            Check(deck.Bounds == new Rectangle(320, 1080, 1280, 480) && learned.Side == DeckPlacement.Edge.Bottom &&
                directions.Contains("main display (Display 7)") && directions.Contains("bottom edge at its midpoint") && directions.Contains("Deck (Display 9)"),
                "First Deck attachment uses a reachable edge beneath the actual primary and describes its entry point");

            var lower = new StandaloneDisplay { Source = "lower", Target = "", Bounds = new Rectangle(1280, 1080, 900, 1080) };
            screens.Add(lower);
            Check(DeckPlacement.Choose(screens, learned) == new Rectangle(0, 1080, 1280, 480),
                "An unidentified monitor blocks the middle; slide to a free part of the same edge without overlap");
            lower.Bounds = new Rectangle(0, 1080, 1920, 1080);
            Check(DeckPlacement.Choose(screens, null) == new Rectangle(1920, 300, 1280, 480),
                "If below is occupied, use a reachable alternative on the primary");
            screens.Remove(lower);

            deck.Bounds = new Rectangle(-2360, -200, 1280, 480);
            learned = DeckPlacement.Observe(screens, deck, out directions);
            Check(learned.Anchor == left.Target && learned.Side == DeckPlacement.Edge.Left && directions.Contains("Display 2") &&
                directions.Contains("left edge"), "An already extended Deck on the left of a portrait secondary is discovered in place");
            var restored = SettingsStore.Parse(SettingsStore.Format(new CaptureOptions { DeckAnchor = learned, Mode = CaptureMode.Deck }),
                new CaptureOptions());
            Check(!restored.DeckOnMonitor && DeckPlacement.Choose(screens, restored.DeckAnchor) == deck.Bounds,
                "Reopening restores the actual non-centered Deck edge, but settings alone do not open it");
            left.Source = @"\\.\DISPLAY8"; left.Bounds = new Rectangle(1920, -100, 1080, 1920);
            // The old left position would now overlap the primary. Keep the saved side if a full-width opening exists.
            Rectangle safe = DeckPlacement.Choose(screens, restored.DeckAnchor);
            Check(!screens.Exists(s => s.Bounds.IntersectsWith(safe)) && safe.Right == left.Bounds.Left && safe.Top >= main.Bounds.Bottom,
                "Restoration never overlaps an occupied display after the neighbouring monitor moves");
            left.Bounds = new Rectangle(-1080, -100, 1080, 1920);
            Check(DeckPlacement.Choose(screens, restored.DeckAnchor) == new Rectangle(-2360, 120, 1280, 480),
                "Saved placement follows the stable monitor identity across renumbering and desktop translation");
            screens.Remove(left);
            Check(DeckPlacement.Choose(screens, restored.DeckAnchor) == new Rectangle(320, 1080, 1280, 480),
                "A disconnected neighbour falls back to the current primary rather than old coordinates");
            deck.Bounds = new Rectangle(main.Bounds.Right, main.Bounds.Bottom, 1280, 480);
            Check(DeckPlacement.Observe(screens, deck, out directions) == null && directions.Contains("No shared mouse edge"),
                "Corner-only contact cannot be advertised as a traversable edge");
            left.Bounds = new Rectangle(-3200, 900, 1080, 1920);
            screens.Add(left);
            deck.Bounds = new Rectangle(left.Bounds.Right, left.Bounds.Top, 1280, 480);
            Check(DeckPlacement.Observe(screens, deck, out directions) == null &&
                DeckPlacement.Choose(screens, restored.DeckAnchor) == new Rectangle(320, 1080, 1280, 480),
                "A shared edge on an isolated desktop island is neither an entry route nor a safe restore");
            main.Target = "";
            deck.Bounds = new Rectangle(500, -480, 1280, 480);
            learned = DeckPlacement.Observe(screens, deck, out directions);
            Check(learned != null && DeckPlacement.Choose(screens, learned) == deck.Bounds,
                "A primary desktop without a unique monitor interface can still restore its custom top edge");
            main.Target = "monitor-a";

            foreach (Size size in new[] { new Size(800, 600), new Size(1080, 1920), new Size(3840, 2160) })
            {
                main.Bounds = new Rectangle(-700, -250, size.Width, size.Height);
                var tiles = new List<StandaloneDisplay> { main };
                // Fill each primary edge; the fallback must be adjacent to a real secondary, never a diagonal gap.
                foreach (Point step in new[] { new Point(0,-1), new Point(0,1), new Point(-1,0), new Point(1,0) })
                    tiles.Add(new StandaloneDisplay { Source = "secondary", Target = step.ToString(),
                        Bounds = new Rectangle(main.Bounds.X + step.X * size.Width, main.Bounds.Y + step.Y * size.Height, size.Width, size.Height) });
                deck.Bounds = DeckPlacement.Choose(tiles, new DeckPlacement(main.Target, DeckPlacement.Edge.Bottom, Int32.MaxValue));
                Check(!tiles.Exists(t => t.Bounds.IntersectsWith(deck.Bounds)) && DeckPlacement.Observe(tiles, deck, out directions) != null,
                    "A surrounded primary still yields a collision-free shared edge on " + size);
            }
        }

        private static void Sender()
        {
            byte[] first = { 1 }, stale = { 2 }, newest = { 3 };
            var written = new List<byte[]>();
            using (var writing = new ManualResetEvent(false))
            using (var release = new ManualResetEvent(false))
            {
                using (var sender = new FrameSender(delegate(byte[] packet)
                {
                    lock (written) written.Add(packet);
                    if (packet == first) { writing.Set(); release.WaitOne(); }
                }, 150))
                {
                    sender.Post(first);
                    Check(writing.WaitOne(2000), "Sender starts writing");
                    sender.Post(stale);
                    sender.Post(newest);
                    release.Set();
                    Thread.Sleep(500);
                    Check(sender.Dropped == 1, "A frame superseded during a transfer is dropped");
                }
                lock (written)
                    Check(written.Count >= 3 && written[0] == first && written[1] == newest && !written.Contains(stale) &&
                        written[written.Count - 1] == newest,
                        "Newest frame is sent next, then repeated as a keep-alive");
            }
            using (var sender = new FrameSender(delegate { throw new IOException("unplugged"); }, 1000))
            {
                sender.Post(first);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                bool failed = false;
                while (!failed && clock.ElapsedMilliseconds < 2000)
                {
                    try { sender.ThrowIfFailed(); Thread.Sleep(10); }
                    catch (IOException error) { failed = error.Message == "unplugged"; }
                }
                Check(failed, "USB failure reaches the capture loop");
            }
        }

        private static void DualPanels()
        {
            const string first = @"\\?\hid#vid_0416&pid_5302&mi_00#7&abc&0&0000#{hid}";
            const string second = @"\\?\hid#vid_0416&pid_5302&mi_00#7&def&0&0000#{hid}";
            var panels = PanelDevice.FromPaths(new[] { second, first, first.ToUpperInvariant(),
                @"\\?\hid#vid_0416&pid_5302&mi_01#7&abc&0&0000#{hid}" });
            PanelDevice a = PanelDevice.Select(PanelDevice.FromPaths(new[] { first }), null);
            PanelDevice b = PanelDevice.Select(PanelDevice.FromPaths(new[] { second }), null);
            Check(panels.Count == 2 && a.Id != b.Id, "Identical model units have distinct identities; other interfaces and duplicates are filtered");
            Check(PanelDevice.Select(panels, a.Id).Path == first && PanelDevice.Select(panels, b.Label).Path == second &&
                PanelDevice.Select(PanelDevice.FromPaths(new[] { first.ToUpperInvariant(), second }), a.Id).Id == a.Id,
                "Primary and secondary resolve their exact paths regardless of enumeration order or casing");
            bool refused = false;
            try { PanelDevice.Select(panels, null); }
            catch (IOException) { refused = true; }
            Check(refused, "More than one panel requires explicit selection");
            refused = false;
            try { PanelDevice.Select(PanelDevice.FromPaths(new[] { second }), a.Id); }
            catch (IOException) { refused = true; }
            Check(refused, "A disconnected panel never falls back to the remaining one");
            Check(SettingsStore.PanelFolder(null) == SettingsStore.Folder &&
                SettingsStore.PanelFolder(a) != SettingsStore.PanelFolder(b) &&
                SettingsStore.PanelFolder(b) == SettingsStore.PanelFolder(PanelDevice.Select(panels, b.Id)),
                "The legacy profile remains in place and second-panel settings are keyed to identity");
            bool openedPrimary = false;
            using (var studio = new MainForm(false, true, false, b, () => openedPrimary = true))
            using (var menu = new ContextMenuStrip())
            {
                studio.AddPanelTargets(menu.Items, panels);
                Check(studio.Text.Contains(b.Label) && ((ToolStripMenuItem)menu.Items[1]).Checked &&
                    menu.Items[1].Text.Contains(b.Label), "The second studio's USB screen menu marks its own target");
                menu.Items[0].PerformClick();
                Check(openedPrimary, "The second studio's USB screen menu opens Panel 1's controls");
            }
            using (var studio = new MainForm(false, true))
            using (var menu = new ContextMenuStrip())
            {
                studio.AddPanelTargets(menu.Items, panels);
                Check(menu.Items.Count == 2 && menu.Items[0].Text.StartsWith("Use as Panel 1 (") &&
                    menu.Items[0].Text.Contains(panels[0].Label) && menu.Items[1].Text.Contains(panels[1].Label),
                    "An unbound first studio offers both physical target identities");
            }

            byte[] frameA = { 1 }, frameB = { 2 }, newB = { 3 };
            var writesA = new List<byte[]>();
            var writesB = new List<byte[]>();
            using (var aWritten = new AutoResetEvent(false))
            using (var bWritten = new AutoResetEvent(false))
            using (var senderB = new FrameSender(packet => { writesB.Add(packet); bWritten.Set(); }, 30000))
            {
                using (var senderA = new FrameSender(packet => { writesA.Add(packet); aWritten.Set(); }, 30000))
                {
                    senderA.Post(frameA);
                    senderB.Post(frameB);
                    Check(aWritten.WaitOne(2000) && bWritten.WaitOne(2000), "Both independent senders write while active");
                }
                senderB.Post(newB);
                Check(bWritten.WaitOne(2000) && writesA.Count == 1 && writesA[0] == frameA &&
                    writesB.Count == 2 && writesB[0] == frameB && writesB[1] == newB,
                    "Closing the first sender leaves the second running without sharing packets");
            }
        }

        private static void PanelGeometry()
        {
            Size wide = new Size(1280, 480), tall = new Size(480, 1280);
            Check(DesktopCapture.Canvas(0) == wide && DesktopCapture.Canvas(180) == wide &&
                DesktopCapture.Canvas(90) == tall && DesktopCapture.Canvas(270) == tall, "Rotation selects capture orientation");
            Check(DesktopCapture.ZoneSize(new Size(5120, 1440), wide, 1) == wide, "1:1 zone matches panel pixels");
            Check(DesktopCapture.ZoneSize(new Size(1920, 1080), wide, 2) == new Size(1920, 720), "2x zone keeps 8:3");
            Check(DesktopCapture.ZoneSize(new Size(5120, 1440), wide, 3) == new Size(3840, 1440), "3x zone keeps 8:3");
            Check(DesktopCapture.ZoneSize(new Size(1920, 1080), tall, 1) == new Size(405, 1080),
                "Portrait zone shrinks to fit the monitor height");
            double scale;
            var start = new Rectangle(3840, 912, 1280, 480);
            Rectangle smaller = DesktopCapture.ResizeZone(start, new Size(5120, 1440), wide,
                new Point(-1, -1), new Point(320, 120), out scale);
            Check(smaller == new Rectangle(4160, 1032, 960, 360) && scale == 0.75,
                "Dragging the top-left grip shrinks around the fixed bottom-right corner");
            Check(DesktopCapture.ResizeZone(start, new Size(5120, 1440), wide, new Point(1, 1),
                new Point(2048, 1024), out scale) == start, "Pinned corner cannot expand past the monitor");
            Check(DesktopCapture.ResizeZone(start, new Size(5120, 1440), wide, new Point(-1, 0),
                new Point(2500, 0), out scale) == new Rectangle(4960, 1122, 160, 60),
                "Dragging past the opposite edge stops at the minimum and keeps the vertical center");
            Check(DesktopCapture.ResizeZone(new Rectangle(20, 100, 240, 640), new Size(1920, 1080), tall,
                new Point(0, 1), new Point(800, 320), out scale) == new Rectangle(0, 100, 360, 960),
                "Portrait side resize ignores perpendicular motion and keeps the box on screen");
            Check(DesktopCapture.FillSource(new Size(5120, 1440), wide) == new Rectangle(640, 0, 3840, 1440),
                "Ultrawide fill crops sides to 8:3");
            Check(DesktopCapture.FillSource(new Size(1920, 1080), wide) == new Rectangle(0, 180, 1920, 720),
                "16:9 fill crops top and bottom to 8:3");
            var fill = new CaptureOptions { Mode = CaptureMode.Fill };
            Check(DesktopCapture.Region(fill, new Rectangle(5120, 0, 2560, 1440), Point.Empty) ==
                new Rectangle(5120, 240, 2560, 960), "Fill region follows the monitor position");
            Check(DesktopCapture.Destination(CaptureMode.Fit, new Size(5120, 1440), wide) == new Rectangle(0, 60, 1280, 360) &&
                DesktopCapture.Destination(CaptureMode.Fill, new Size(3840, 1440), wide) == new Rectangle(Point.Empty, wide),
                "Only fit mode leaves bars");
            Rectangle ultrawide = new Rectangle(0, 0, 5120, 1440), work = new Rectangle(0, 0, 5120, 1392);
            Check(DesktopCapture.Preset(ultrawide, work, wide, ContentAlignment.BottomRight) == new Point(3840, 912) &&
                DesktopCapture.Preset(ultrawide, work, wide, ContentAlignment.TopLeft) == Point.Empty &&
                DesktopCapture.Preset(ultrawide, work, wide, ContentAlignment.MiddleCenter) == new Point(1920, 456),
                "Presets stay inside the work area");
            Rectangle left = new Rectangle(-1920, 0, 1920, 1080);
            Point corner = DesktopCapture.Preset(left, new Rectangle(-1920, 0, 1920, 1032), wide, ContentAlignment.BottomRight);
            Check(corner == new Point(640, 552), "Presets are relative to a negative-coordinate monitor");
            var zone = new CaptureOptions { Mode = CaptureMode.Zone, ZoneX = corner.X, ZoneY = corner.Y };
            Check(DesktopCapture.Region(zone, left, Point.Empty) == new Rectangle(-1280, 552, 1280, 480),
                "Zone offset maps to desktop coordinates");
            zone.ZoneX = 30000;
            Check(DesktopCapture.Region(zone, left, Point.Empty) == new Rectangle(-1280, 552, 1280, 480),
                "Zone outside the monitor is clamped");
            var pointer = new CaptureOptions { Mode = CaptureMode.FollowPointer };
            Check(DesktopCapture.Region(pointer, ultrawide, new Point(5000, 10)) == new Rectangle(3840, 0, 1280, 480),
                "Pointer view clamps at the monitor corner");
            Check(WindowSnapper.SnapBounds(new Rectangle(100, 100, 1000, 800), new Rectangle(107, 100, 986, 793),
                new Rectangle(3840, 912, 1280, 480)) == new Rectangle(3833, 912, 1294, 487),
                "Window snap compensates for invisible resize borders");
            ExpectArgument(delegate { DesktopCapture.ZoneSize(new Size(1920, 1080), wide, 0); }, "Zero zone scale rejected");
        }

        private static void SettingsRoundTrip()
        {
            var defaults = new CaptureOptions { Monitor = @"\\.\DISPLAY1", ZoneX = 3840, ZoneY = 912 };
            var saved = new CaptureOptions { Monitor = @"\\.\DISPLAY2", Mode = CaptureMode.Zone, ZoneScale = 883.0 / 1280,
                ZoneX = 10, ZoneY = 20, FramesPerSecond = 24, Quality = 80, Rotation = 270, Cursor = false, Outline = false };
            CaptureOptions loaded = SettingsStore.Parse(SettingsStore.Format(saved), defaults);
            Check(loaded.Monitor == saved.Monitor && loaded.Mode == saved.Mode && loaded.ZoneScale == saved.ZoneScale &&
                loaded.ZoneX == 10 && loaded.ZoneY == 20 && loaded.FramesPerSecond == 24 && loaded.Quality == 80 &&
                loaded.Rotation == 270 && !loaded.Cursor && !loaded.Outline, "Settings round-trip");
            CaptureOptions rejected = SettingsStore.Parse(new[] { "FPS=0", "Quality=75", "Rotation=45", "Scale=NaN",
                "Mode=9", "X=-1", "Y=abc", "Cursor=2", "garbage" }, defaults);
            Check(rejected.FramesPerSecond == 30 && rejected.Quality == 90 && rejected.Rotation == 0 &&
                rejected.ZoneScale == 1 && rejected.Mode == CaptureMode.Zone && rejected.ZoneX == 3840 &&
                rejected.ZoneY == 912 && rejected.Cursor && rejected.Monitor == defaults.Monitor,
                "Invalid settings keep defaults");
            Check(SettingsStore.Parse(new[] { "FPS=12" }, defaults).FramesPerSecond == 12 &&
                SettingsStore.Parse(new[] { "FPS=31" }, defaults).FramesPerSecond == 30, "FPS limited to 1-30");
        }

        private static void ChangeDetection()
        {
            using (Bitmap frame = new Bitmap(1280, 480, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
            {
                var detector = new ChangeDetector();
                Check(detector.Changed(frame), "First frame is sent");
                Check(!detector.Changed(frame), "Identical frame is skipped");
                frame.SetPixel(1279, 479, Color.White);
                Check(detector.Changed(frame), "A single changed pixel is sent");
                Check(!detector.Changed(frame), "Skipping resumes after the change");
                detector.Reset();
                Check(detector.Changed(frame), "Reset forces the next frame");
            }
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Self-test failed: " + label);
            assertions++;
        }

        private static void ExpectArgument(Action action, string label)
        {
            try { action(); }
            catch (ArgumentException) { assertions++; return; }
            throw new InvalidOperationException("Self-test failed: " + label);
        }

        private static void ExpectIdentityRejection(byte[] response, string label)
        {
            try { HidDevice.ValidateIdentity(response); }
            catch (IOException) { assertions++; return; }
            throw new InvalidOperationException("Self-test failed: " + label);
        }
    }
}
