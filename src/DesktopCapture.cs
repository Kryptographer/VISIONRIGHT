using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Visionright
{
    internal enum CaptureMode { Zone = 0, FollowPointer = 1, Fill = 2, Fit = 3, Standalone = 4, League = 5, Telemetry = 6, Video = 7, Deck = 8 }

    internal sealed class CaptureOptions
    {
        internal string Monitor;
        internal string MonitorKey = "", DashboardLayout = TelemetryDashboard.DefaultLayout, DashboardTitle = "";
        internal int DashboardTheme;
        internal LiveSettings Live = LiveSettings.Default;
        internal bool DashboardMotion = true;
        internal string StandaloneKey = "";
        internal DeckPlacement DeckAnchor;
        internal CaptureMode Mode;
        internal VideoSource Video;
        internal LinkDeck Deck = LinkDeck.Empty;
        // Session-only: never attach a monitor just because a saved Deck is restored.
        internal bool DeckOnMonitor;
        internal static bool IsPanelSource(CaptureMode mode) { return mode == CaptureMode.Telemetry || mode == CaptureMode.Video || mode == CaptureMode.Deck; }
        internal VideoFraming Picture = VideoFraming.Default;
        internal int Rotation, ZoneX, ZoneY;
        internal int FramesPerSecond = 30, Quality = 90;
        internal double ZoneScale = 1;
        internal bool Cursor = true, Outline = true;
        internal LeagueLayout LeagueLayout = LeagueLayout.MapAndStats;
        internal bool LeagueAuto = true;
        internal int LeagueSize = 560;

        internal CaptureOptions Clone() { return (CaptureOptions)MemberwiseClone(); }
    }

    internal static class DesktopCapture
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct CursorInfo
        {
            public int Size, Flags;
            public IntPtr Cursor;
            public Point Position;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IconInfo
        {
            public bool IsIcon;
            public int HotspotX, HotspotY;
            public IntPtr Mask, Color;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetCursorInfo(ref CursorInfo info);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetIconInfo(IntPtr icon, out IconInfo info);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int width, int height,
            uint step, IntPtr brush, uint flags);
        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        // Panel pixels in the orientation the desktop is captured (portrait when the panel is mounted rotated).
        internal static Size Canvas(int rotation)
        {
            return rotation == 90 || rotation == 270 ? new Size(FrameCodec.Height, FrameCodec.Width) :
                new Size(FrameCodec.Width, FrameCodec.Height);
        }

        internal static Rectangle Crop(Rectangle monitor, Point desired, Size size)
        {
            if (monitor.Width <= 0 || monitor.Height <= 0 || size.Width <= 0 || size.Height <= 0)
                throw new ArgumentException("Capture dimensions must be positive.");
            int width = Math.Min(size.Width, monitor.Width);
            int height = Math.Min(size.Height, monitor.Height);
            int x = Math.Max(monitor.Left, Math.Min(desired.X, monitor.Right - width));
            int y = Math.Max(monitor.Top, Math.Min(desired.Y, monitor.Bottom - height));
            return new Rectangle(x, y, width, height);
        }

        // Desktop area mirrored by a zone: the panel size times scale, shrunk (keeping 8:3) to fit the monitor.
        internal static Size ZoneSize(Size monitor, Size canvas, double scale)
        {
            if (monitor.Width <= 0 || monitor.Height <= 0 || canvas.Width <= 0 || canvas.Height <= 0 || scale <= 0)
                throw new ArgumentException("Zone dimensions must be positive.");
            double width = canvas.Width * scale, height = canvas.Height * scale;
            double shrink = Math.Min(1, Math.Min(monitor.Width / width, monitor.Height / height));
            return new Size(Math.Max(1, Math.Min(monitor.Width, (int)Math.Round(width * shrink))),
                Math.Max(1, Math.Min(monitor.Height, (int)Math.Round(height * shrink))));
        }

        internal const double MinimumZoneScale = 0.125;

        // Edges (-1, 0, +1) identify the grip. Project corner motion onto the panel diagonal;
        // a side grip uses only its own axis and keeps the perpendicular center when possible.
        internal static Rectangle ResizeZone(Rectangle start, Size monitor, Size canvas, Point edges, Point delta, out double scale)
        {
            int dx = edges.X * canvas.Width, dy = edges.Y * canvas.Height;
            double width = edges.X * start.Width + delta.X, height = edges.Y * start.Height + delta.Y;
            double requested = (width * dx + height * dy) / ((double)dx * dx + (double)dy * dy);
            int roomX = edges.X < 0 ? start.Right : edges.X > 0 ? monitor.Width - start.Left : monitor.Width;
            int roomY = edges.Y < 0 ? start.Bottom : edges.Y > 0 ? monitor.Height - start.Top : monitor.Height;
            scale = Math.Min(Math.Max(MinimumZoneScale, requested),
                Math.Min((double)roomX / canvas.Width, (double)roomY / canvas.Height));
            Size size = ZoneSize(monitor, canvas, scale);
            int x = edges.X < 0 ? start.Right - size.Width : edges.X > 0 ? start.Left : start.X + (start.Width - size.Width) / 2;
            int y = edges.Y < 0 ? start.Bottom - size.Height : edges.Y > 0 ? start.Top : start.Y + (start.Height - size.Height) / 2;
            return Crop(new Rectangle(Point.Empty, monitor), new Point(x, y), size);
        }

        // Largest centered source area with the destination's aspect ratio, so the panel is filled without bars.
        internal static Rectangle FillSource(Size source, Size destination)
        {
            if (source.Width <= 0 || source.Height <= 0 || destination.Width <= 0 || destination.Height <= 0)
                throw new ArgumentException("Image dimensions must be positive.");
            double scale = Math.Max((double)destination.Width / source.Width, (double)destination.Height / source.Height);
            int width = Math.Max(1, Math.Min(source.Width, (int)Math.Round(destination.Width / scale)));
            int height = Math.Max(1, Math.Min(source.Height, (int)Math.Round(destination.Height / scale)));
            return new Rectangle((source.Width - width) / 2, (source.Height - height) / 2, width, height);
        }

        internal static Point Preset(Rectangle monitor, Rectangle workArea, Size zone, ContentAlignment where)
        {
            Rectangle work = Rectangle.Intersect(workArea, monitor);
            if (work.Width < zone.Width || work.Height < zone.Height) work = monitor;
            int left = work.Left - monitor.Left, top = work.Top - monitor.Top;
            int right = work.Right - monitor.Left - zone.Width, bottom = work.Bottom - monitor.Top - zone.Height;
            int x = where == ContentAlignment.TopLeft || where == ContentAlignment.BottomLeft ? left :
                where == ContentAlignment.TopRight || where == ContentAlignment.BottomRight ? right : (left + right) / 2;
            int y = where == ContentAlignment.TopLeft || where == ContentAlignment.TopRight ? top :
                where == ContentAlignment.BottomLeft || where == ContentAlignment.BottomRight ? bottom : (top + bottom) / 2;
            return new Point(Math.Max(0, Math.Min(x, monitor.Width - zone.Width)),
                Math.Max(0, Math.Min(y, monitor.Height - zone.Height)));
        }

        internal static Rectangle Region(CaptureOptions options, Rectangle monitor, Point pointer)
        {
            Size canvas = Canvas(options.Rotation);
            Size zone = ZoneSize(monitor.Size, canvas, options.ZoneScale);
            switch (options.Mode)
            {
                case CaptureMode.Zone:
                    return Crop(monitor, new Point(monitor.X + options.ZoneX, monitor.Y + options.ZoneY), zone);
                case CaptureMode.FollowPointer:
                    return Crop(monitor, new Point(pointer.X - zone.Width / 2, pointer.Y - zone.Height / 2), zone);
                case CaptureMode.Fill:
                    Rectangle source = FillSource(monitor.Size, canvas);
                    source.Offset(monitor.Location);
                    return source;
                default:
                    return monitor;
            }
        }

        internal static Rectangle Destination(CaptureMode mode, Size region, Size canvas)
        {
            return mode == CaptureMode.Fit ? FrameCodec.Fit(region, canvas) : new Rectangle(Point.Empty, canvas);
        }

        internal static Screen FindScreen(string name)
        {
            Screen screen = Array.Find(Screen.AllScreens, item => item.DeviceName == name);
            if (screen == null)
                throw new IOException("The selected monitor was disconnected. Select a monitor and start again.");
            return screen;
        }

        // Drawn after scaling at its real size so the pointer stays visible on the small panel.
        internal static void PaintCursor(Graphics graphics, Rectangle region, Rectangle destination)
        {
            var cursor = new CursorInfo { Size = Marshal.SizeOf(typeof(CursorInfo)) };
            if (!GetCursorInfo(ref cursor)) throw Native.Error("Read desktop cursor");
            if ((cursor.Flags & 1) == 0 || !region.Contains(cursor.Position)) return;
            IconInfo icon;
            if (!GetIconInfo(cursor.Cursor, out icon)) throw Native.Error("Read cursor icon");
            try
            {
                int x = destination.X + (int)((long)(cursor.Position.X - region.X) * destination.Width / region.Width);
                int y = destination.Y + (int)((long)(cursor.Position.Y - region.Y) * destination.Height / region.Height);
                IntPtr dc = graphics.GetHdc();
                try
                {
                    if (!DrawIconEx(dc, x - icon.HotspotX, y - icon.HotspotY, cursor.Cursor, 0, 0, 0, IntPtr.Zero, 3))
                        throw Native.Error("Draw desktop cursor");
                }
                finally { graphics.ReleaseHdc(dc); }
            }
            finally
            {
                if (icon.Mask != IntPtr.Zero) DeleteObject(icon.Mask);
                if (icon.Color != IntPtr.Zero) DeleteObject(icon.Color);
            }
        }
    }

    // Renders panel frames into reused bitmaps. A 1:1 region is copied straight from the screen with no scaling pass;
    // larger regions are averaged down by GDI HALFTONE stretching straight from the screen, which is several times
    // faster than capturing at full size and resampling with GDI+.
    internal sealed class FrameRenderer : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")]
        private static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")]
        private static extern bool SetBrushOrgEx(IntPtr dc, int x, int y, IntPtr previous);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool StretchBlt(IntPtr destination, int x, int y, int width, int height,
            IntPtr source, int sourceX, int sourceY, int sourceWidth, int sourceHeight, uint operation);

        private Bitmap frame;
        private LeagueScene league;
        internal Rectangle LastRegion { get; private set; }
        internal string LeagueDetail { get { return league == null ? "" : league.Detail ?? ""; } }

        internal Bitmap Render(CaptureOptions options)
        {
            bool independent = options.Mode == CaptureMode.Standalone || (options.Mode == CaptureMode.Deck && options.DeckOnMonitor);
            if (CaptureOptions.IsPanelSource(options.Mode) && !independent)
                throw new InvalidOperationException("This mode is not a desktop capture source.");
            if (options.Mode == CaptureMode.League) return RenderLeague(options);
            if (league != null) { league.Dispose(); league = null; }
            Rectangle monitor;
            string sourceName, targetKey;
            if (independent)
            {
                var target = String.IsNullOrEmpty(options.StandaloneKey) ? null :
                    StandaloneDisplay.Select(StandaloneDisplay.Find(), options.StandaloneKey);
                if (target == null) throw new IOException("Standalone display disconnected, duplicated or resized. Mirroring was not substituted.");
                monitor = target.Bounds;
                sourceName = target.Source; targetKey = target.Target;
            }
            else
            {
                if (String.IsNullOrEmpty(options.MonitorKey) ||
                    !String.Equals(StandaloneDisplay.MirrorKey(options.Monitor), options.MonitorKey, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The selected display changed. Select your monitor again before streaming.");
                monitor = DesktopCapture.FindScreen(options.Monitor).Bounds;
                sourceName = options.Monitor; targetKey = options.MonitorKey;
            }
            Size canvas = DesktopCapture.Canvas(options.Rotation);
            Rectangle region = DesktopCapture.Region(options, monitor, Cursor.Position);
            Rectangle destination = DesktopCapture.Destination(options.Mode, region.Size, canvas);
            frame = Reuse(frame, canvas);
            using (Graphics graphics = Graphics.FromImage(frame))
            {
                if (destination.Size != canvas) graphics.Clear(Color.Black);
                if (destination.Size == region.Size)
                    graphics.CopyFromScreen(region.Location, destination.Location, region.Size, CopyPixelOperation.SourceCopy);
                else Stretch(graphics, region, destination);
                if (options.Cursor) DesktopCapture.PaintCursor(graphics, region, destination);
            }
            var confirmed = independent ? StandaloneDisplay.Select(StandaloneDisplay.Find(), targetKey) : null;
            // Windows can move the same Deck output during the copy. Never publish those pixels;
            // the next capture will resolve its new bounds. Target loss still stops the stream.
            if (options.DeckOnMonitor && confirmed != null && confirmed.Source == sourceName && confirmed.Bounds != monitor) return null;
            if (independent ? (confirmed == null || !confirmed.IsAt(sourceName, monitor)) :
                (!String.Equals(StandaloneDisplay.MirrorKey(sourceName), targetKey, StringComparison.OrdinalIgnoreCase) ||
                 DesktopCapture.FindScreen(sourceName).Bounds != monitor))
                throw new IOException("The display changed during capture. The frame was discarded.");
            LastRegion = region;
            Rotate(frame, options.Rotation);
            return frame;
        }

        // The minimap is scaled into a square beside an optional live match card; nothing but screen pixels is read
        // from the game, plus the official local Live Client Data API for the card.
        private Bitmap RenderLeague(CaptureOptions options)
        {
            if (league == null) league = new LeagueScene();
            league.Update(options);
            Size canvas = DesktopCapture.Canvas(options.Rotation);
            frame = Reuse(frame, canvas);
            using (Graphics graphics = Graphics.FromImage(frame))
            {
                if (!league.Found || league.Black)
                {
                    league.Stats(false);
                    LastRegion = Rectangle.Empty;
                    if (league.Black)
                        LeagueCard.Waiting(graphics, canvas, "Switch League to Borderless",
                            "Exclusive fullscreen hides the game from capture. In League: Settings / Video / Window Mode / Borderless.");
                    else if (league.Minimized)
                        LeagueCard.Waiting(graphics, canvas, "League is minimized", "Restore the game window and the minimap returns here.");
                    else
                        LeagueCard.Waiting(graphics, canvas, "Waiting for a match",
                            "The minimap appears here as soon as a game is on screen. Use Borderless or Windowed mode.");
                }
                else
                {
                    Rectangle map, stats;
                    LeagueCard.Layout(canvas, options.LeagueLayout, league.MapOnLeft, out map, out stats);
                    graphics.Clear(Color.Black);
                    Rectangle region = league.Region;
                    if (map.Size == region.Size)
                        graphics.CopyFromScreen(region.Location, map.Location, region.Size, CopyPixelOperation.SourceCopy);
                    else Stretch(graphics, region, map);
                    LeagueSnapshot snapshot = league.Stats(!stats.IsEmpty);
                    if (!stats.IsEmpty)
                        graphics.DrawImageUnscaled(league.Card(stats.Size, snapshot, league.MapOnLeft, canvas.Height > canvas.Width), stats.Location);
                    if (options.Cursor) DesktopCapture.PaintCursor(graphics, region, map);
                    LastRegion = region;
                }
            }
            Rotate(frame, options.Rotation);
            return frame;
        }

        internal static void Rotate(Bitmap bitmap, int rotation)
        {
            if (rotation == 90) bitmap.RotateFlip(RotateFlipType.Rotate90FlipNone);
            else if (rotation == 180) bitmap.RotateFlip(RotateFlipType.Rotate180FlipNone);
            else if (rotation == 270) bitmap.RotateFlip(RotateFlipType.Rotate270FlipNone);
        }

        internal static void Stretch(Graphics graphics, Rectangle region, Rectangle destination)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) throw new IOException("Cannot open the desktop for capture.");
            try
            {
                IntPtr target = graphics.GetHdc();
                try
                {
                    SetStretchBltMode(target, 4);
                    SetBrushOrgEx(target, 0, 0, IntPtr.Zero);
                    if (!StretchBlt(target, destination.X, destination.Y, destination.Width, destination.Height,
                        screen, region.X, region.Y, region.Width, region.Height, 0x00CC0020))
                        throw Native.Error("Scale desktop capture");
                }
                finally { graphics.ReleaseHdc(target); }
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }

        private static Bitmap Reuse(Bitmap bitmap, Size size)
        {
            if (bitmap != null && bitmap.Size == size) return bitmap;
            if (bitmap != null) bitmap.Dispose();
            return new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
        }

        public void Dispose()
        {
            if (league != null) league.Dispose();
            league = null;
            if (frame != null) frame.Dispose();
            frame = null;
        }
    }

    // Detects identical consecutive frames so static content is not re-encoded and re-sent every tick.
    internal sealed class ChangeDetector
    {
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int memcmp(byte[] first, byte[] second, UIntPtr count);

        private byte[] previous, current;

        internal bool Changed(Bitmap image)
        {
            BitmapData data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly,
                PixelFormat.Format24bppRgb);
            int length;
            try
            {
                length = Math.Abs(data.Stride) * data.Height;
                if (current == null || current.Length != length)
                {
                    current = new byte[length];
                    previous = null;
                }
                Marshal.Copy(data.Scan0, current, 0, length);
            }
            finally { image.UnlockBits(data); }
            bool changed = previous == null || memcmp(previous, current, new UIntPtr((uint)length)) != 0;
            byte[] swap = previous ?? new byte[length];
            previous = current;
            current = swap;
            return changed;
        }

        internal void Reset() { previous = null; }
    }
}
