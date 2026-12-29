using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace Visionright
{
    internal static class SettingsStore
    {
        internal static readonly double[] Scales = { 1, 1.5, 2, 3 };
        internal static readonly int[] Qualities = { 90, 80, 65 };
        internal static readonly int[] Rotations = { 0, 90, 180, 270 };
        internal static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visionright");
        internal static readonly string FilePath = Path.Combine(Folder, "settings.ini");
        private static readonly string PrimaryPanelPath = Path.Combine(Folder, "primary-panel.txt");
        private static readonly string LegacyPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ThermalrightDesktop", "settings.ini");

        // A monitor already sized like the panel (for example a virtual display) is mirrored 1:1 in full.
        internal static CaptureOptions Defaults()
        {
            Screen panel = Array.Find(Screen.AllScreens, item =>
                item.Bounds.Size == new Size(FrameCodec.Width, FrameCodec.Height) ||
                item.Bounds.Size == new Size(FrameCodec.Height, FrameCodec.Width));
            if (panel != null)
                return new CaptureOptions { Monitor = panel.DeviceName, Mode = CaptureMode.Zone,
                    Rotation = panel.Bounds.Width < panel.Bounds.Height ? 90 : 0 };
            Screen screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
            var options = new CaptureOptions { Monitor = screen.DeviceName, Mode = CaptureMode.Zone };
            Point corner = DesktopCapture.Preset(screen.Bounds, screen.WorkingArea,
                DesktopCapture.ZoneSize(screen.Bounds.Size, DesktopCapture.Canvas(0), 1), ContentAlignment.BottomRight);
            options.ZoneX = corner.X;
            options.ZoneY = corner.Y;
            return options;
        }

        internal static string PanelFolder(PanelDevice panel)
        {
            return panel == null ? Folder : Path.Combine(Folder, "Panels", panel.Id);
        }

        internal static string LoadPrimaryPanel()
        {
            if (!File.Exists(PrimaryPanelPath)) return null;
            string id = File.ReadAllText(PrimaryPanelPath).Trim();
            if (id.Length != 64 || !Array.TrueForAll(id.ToCharArray(), c => c >= 'a' && c <= 'f' || c >= '0' && c <= '9'))
                throw new IOException("The saved primary panel identity is invalid.");
            return id;
        }

        internal static void SavePrimaryPanel(PanelDevice panel)
        {
            Write(PrimaryPanelPath, new[] { panel.Id });
        }

        internal static CaptureOptions Load(PanelDevice panel = null)
        {
            CaptureOptions defaults = Defaults();
            if (panel != null) defaults.Mode = CaptureMode.Telemetry;
            string local = Path.Combine(PanelFolder(panel), "settings.ini");
            string path = panel == null && !File.Exists(local) ? LegacyPath : local;
            if (!File.Exists(path)) return defaults;
            using (var input = File.OpenRead(path))
            {
                if (input.Length > 65536) throw new IOException("Visionright settings exceed 64 KiB.");
                using (var reader = new StreamReader(input))
                    return Parse(reader.ReadToEnd().Split('\n'), defaults);
            }
        }

        internal static void Save(CaptureOptions options, PanelDevice panel = null)
        {
            Write(Path.Combine(PanelFolder(panel), "settings.ini"), Format(options));
        }

        private static void Write(string path, string[] lines)
        {
            string folder = Path.GetDirectoryName(path);
            Directory.CreateDirectory(folder);
            string temp = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllLines(temp, lines);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        internal static string[] Format(CaptureOptions options)
        {
            VideoSource clip = options.Video;
            var lines = new List<string>
            {
                "Monitor=" + options.Monitor,
                "MonitorKey=" + options.MonitorKey,
                "Dashboard=" + options.DashboardLayout,
                "DashboardTheme=" + options.DashboardTheme,
                "DashboardMotion=" + (options.DashboardMotion ? 1 : 0),
                "DashboardTitle=" + TelemetryDashboard.CleanTitle(options.DashboardTitle),
                "LivePlace=" + options.Live.Place,
                "LiveRadar=" + options.Live.Radar,
                "LiveUnits=" + (options.Live.Metric ? "metric" : "us"),
                "LiveWatchlist=" + options.Live.WatchlistText,
                "Mode=" + (int)options.Mode,
                "VideoKind=" + (clip == null ? "" : clip.IsYouTube ? "youtube" : "file"),
                "VideoSource=" + (clip == null ? "" : clip.Input),
                "VideoSegment=" + (clip != null && clip.Segment ? 1 : 0),
                "VideoStart=" + VideoSource.SecondsText(clip == null ? 0 : clip.StartSeconds),
                "VideoEnd=" + VideoSource.SecondsText(clip == null ? 0 : clip.EndSeconds),
                "VideoFit=" + (int)options.Picture.Mode,
                "VideoZoom=" + options.Picture.Zoom,
                "VideoPanX=" + options.Picture.X,
                "VideoPanY=" + options.Picture.Y,
                "YouTubeSize=" + options.Picture.YouTubeSize,
                "StandaloneTarget=" + options.StandaloneKey,
                "Scale=" + options.ZoneScale.ToString("R", CultureInfo.InvariantCulture),
                "X=" + options.ZoneX,
                "Y=" + options.ZoneY,
                "FPS=" + options.FramesPerSecond,
                "Quality=" + options.Quality,
                "Rotation=" + options.Rotation,
                "Cursor=" + (options.Cursor ? 1 : 0),
                "Outline=" + (options.Outline ? 1 : 0),
                "LeagueLayout=" + (int)options.LeagueLayout,
                "LeagueAuto=" + (options.LeagueAuto ? 1 : 0),
                "LeagueSize=" + options.LeagueSize
            };
            if (options.DeckAnchor != null)
            {
                lines.Add("DeckAnchor=" + options.DeckAnchor.Anchor);
                lines.Add("DeckEdge=" + options.DeckAnchor.Side);
                lines.Add("DeckOffset=" + options.DeckAnchor.Offset.ToString(CultureInfo.InvariantCulture));
            }
            for (int i = 0; i < LinkDeck.Count; i++)
            {
                var tile = options.Deck[i];
                if (tile == null) continue;
                string key = "Deck" + (i + 1).ToString(CultureInfo.InvariantCulture);
                lines.Add(key + "Label=" + tile.Label);
                lines.Add(tile.IsStat ? key + "Metric=" + TelemetryDashboard.StatIds[tile.MetricIndex] : key + "Url=" + tile.Url.AbsoluteUri);
                lines.Add(key + "Color=" + LinkDeck.Hex(tile.Fill));
            }
            return lines.ToArray();
        }

        // Unknown, malformed, or out-of-range values keep the supplied defaults.
        internal static CaptureOptions Parse(string[] lines, CaptureOptions defaults)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in lines)
            {
                int split = line.IndexOf('=');
                if (split > 0) values[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
            }
            CaptureOptions options = defaults.Clone();
            string text;
            if (values.TryGetValue("Monitor", out text) && text.Length > 0) options.Monitor = text;
            if (values.TryGetValue("MonitorKey", out text)) options.MonitorKey = text;
            if (values.TryGetValue("Dashboard", out text) && TelemetryDashboard.ValidLayout(text)) options.DashboardLayout = text;
            if (values.TryGetValue("DashboardTitle", out text) && TelemetryDashboard.ValidTitle(text)) options.DashboardTitle = text;
            string place = defaults.Live.Place, radar = defaults.Live.Radar;
            bool useMetric = defaults.Live.Metric;
            string[] symbols = defaults.Live.Watchlist;
            if (values.TryGetValue("LivePlace", out text) && text.Length <= LiveSettings.PlaceLimit) place = text;
            if (values.TryGetValue("LiveRadar", out text) && (text.Length == 0 || LiveSettings.CleanRadar(text).Length > 0)) radar = text;
            if (values.TryGetValue("LiveUnits", out text) && (text == "us" || text == "metric")) useMetric = text == "metric";
            if (values.TryGetValue("LiveWatchlist", out text)) symbols = LiveSettings.SplitSymbols(text);
            options.Live = new LiveSettings(place, radar, useMetric, symbols);
            int number;
            if (Integer(values, "DashboardTheme", 0, TelemetryDashboard.ThemeNames.Length - 1, out number)) options.DashboardTheme = number;
            if (Integer(values, "DashboardMotion", 0, 1, out number)) options.DashboardMotion = number == 1;
            if (Integer(values, "Mode", 0, (int)CaptureMode.Deck, out number)) options.Mode = (CaptureMode)number;
            for (int i = 0; i < LinkDeck.Count; i++)
            {
                string key = "Deck" + (i + 1).ToString(CultureInfo.InvariantCulture), label, address, metric;
                bool hasLabel = values.TryGetValue(key + "Label", out label), hasUrl = values.TryGetValue(key + "Url", out address);
                bool hasMetric = values.TryGetValue(key + "Metric", out metric);
                if (!hasLabel && !hasUrl && !hasMetric) continue;
                Color fill = LinkDeck.DefaultColor;
                string hex;
                if (values.TryGetValue(key + "Color", out hex) && !LinkDeck.TryColor(hex, out fill))
                {
                    Console.Error.WriteLine("Using the default color for saved deck tile {0}: expected #RRGGBB.", i + 1);
                    fill = LinkDeck.DefaultColor;
                }
                try
                {
                    if (hasMetric && hasUrl) throw new FormatException("A tile cannot be both a link and a live stat.");
                    options.Deck = hasMetric ? options.Deck.SetStat(i, label, metric, fill) : options.Deck.Set(i, label, address, fill);
                }
                catch (FormatException error) { Console.Error.WriteLine("Ignoring invalid saved deck tile {0}: {1}", i + 1, error.Message); }
            }
            if (Integer(values, "VideoFit", 0, (int)VideoFit.Stretch, out number)) options.Picture.Mode = (VideoFit)number;
            if (Integer(values, "VideoZoom", 50, 250, out number)) options.Picture.Zoom = number;
            if (Integer(values, "VideoPanX", 0, 100, out number)) options.Picture.X = number;
            if (Integer(values, "VideoPanY", 0, 100, out number)) options.Picture.Y = number;
            if (Integer(values, "YouTubeSize", 50, 100, out number)) options.Picture.YouTubeSize = number;
            string kind, input, from, until;
            if (values.TryGetValue("VideoKind", out kind) && (kind == "youtube" || kind == "file") &&
                values.TryGetValue("VideoSource", out input) && Integer(values, "VideoSegment", 0, 1, out number))
            {
                values.TryGetValue("VideoStart", out from); values.TryGetValue("VideoEnd", out until);
                try { options.Video = VideoSource.Parse(kind == "youtube", input, number == 1, from, until); }
                catch (FormatException error) { Console.Error.WriteLine("Ignoring invalid saved video: " + error.Message); }
            }
            if (values.TryGetValue("StandaloneTarget", out text)) options.StandaloneKey = text;
            string anchor, edge;
            if (values.TryGetValue("DeckAnchor", out anchor) || values.ContainsKey("DeckEdge") || values.ContainsKey("DeckOffset"))
            {
                DeckPlacement.Edge side;
                if (!String.IsNullOrEmpty(anchor) && anchor.Length <= 256 && !Array.Exists(anchor.ToCharArray(), Char.IsControl) &&
                    values.TryGetValue("DeckEdge", out edge) && Enum.IsDefined(typeof(DeckPlacement.Edge), edge) &&
                    Enum.TryParse(edge, out side) && Integer(values, "DeckOffset", Int32.MinValue, Int32.MaxValue, out number))
                    options.DeckAnchor = new DeckPlacement(anchor, side, number);
                else Console.Error.WriteLine("Ignoring invalid saved Deck monitor placement; the current Windows layout will be used.");
            }
            if (Integer(values, "X", 0, 32767, out number)) options.ZoneX = number;
            if (Integer(values, "Y", 0, 32767, out number)) options.ZoneY = number;
            if (Integer(values, "FPS", 1, 30, out number)) options.FramesPerSecond = number;
            if (Integer(values, "Quality", 0, 100, out number) && Array.IndexOf(Qualities, number) >= 0) options.Quality = number;
            if (Integer(values, "Rotation", 0, 270, out number) && Array.IndexOf(Rotations, number) >= 0) options.Rotation = number;
            if (Integer(values, "Cursor", 0, 1, out number)) options.Cursor = number == 1;
            if (Integer(values, "Outline", 0, 1, out number)) options.Outline = number == 1;
            if (Integer(values, "LeagueLayout", 0, 1, out number)) options.LeagueLayout = (LeagueLayout)number;
            if (Integer(values, "LeagueAuto", 0, 1, out number)) options.LeagueAuto = number == 1;
            if (Integer(values, "LeagueSize", 120, 2160, out number)) options.LeagueSize = number;
            double scale;
            if (values.TryGetValue("Scale", out text) &&
                Double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out scale) &&
                scale > 0 && scale <= Int32.MaxValue / (double)Math.Max(FrameCodec.Width, FrameCodec.Height)) options.ZoneScale = scale;
            return options;
        }

        private static bool Integer(Dictionary<string, string> values, string key, int minimum, int maximum, out int value)
        {
            string text;
            if (values.TryGetValue(key, out text) &&
                Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
                value >= minimum && value <= maximum) return true;
            value = 0;
            return false;
        }
    }
}
