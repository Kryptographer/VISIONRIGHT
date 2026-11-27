using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Visionright
{
    // Miniature of the selected monitor. All gesture geometry uses monitor-relative desktop pixels.
    internal sealed class ZoneMap : Control
    {
        private Rectangle monitor = new Rectangle(0, 0, 1280, 480), work = new Rectangle(0, 0, 1280, 480);
        private Rectangle region = new Rectangle(0, 0, 1280, 480);
        private string caption = "", label = "";
        private bool draggable, dragging;
        private Point grab, press, edges;
        private Rectangle dragStart;
        private Size canvas;
        internal event Action<Point, double?> Edited;

        internal ZoneMap()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            BackColor = ConsoleStyle.Shell;
            ForeColor = ConsoleStyle.Text;
        }

        // Rectangles are in desktop pixels; region is relative to the monitor's top-left corner.
        internal void SetState(Rectangle monitor, Rectangle work, Rectangle region, Size canvas, bool draggable, string caption, string label)
        {
            if (dragging && (!draggable || monitor != this.monitor || canvas != this.canvas)) Capture = false;
            this.monitor = monitor;
            this.canvas = canvas;
            this.work = work;
            this.region = region;
            this.draggable = draggable;
            this.caption = caption;
            this.label = label;
            if (!dragging && IsHandleCreated) UpdateCursor(PointToClient(MousePosition));
            Invalidate();
        }

        private static int Header { get { return ConsoleStyle.Px(28); } }
        private static int Pad { get { return ConsoleStyle.Px(10); } }

        private float MapScale
        {
            get
            {
                return Math.Max(0.001f, Math.Min((Width - Pad * 2f) / monitor.Width, (Height - Header - Pad * 2f) / monitor.Height));
            }
        }

        private PointF Origin
        {
            get { return new PointF((Width - monitor.Width * MapScale) / 2, Header + Pad + (Height - Header - Pad * 2 - monitor.Height * MapScale) / 2); }
        }

        private RectangleF ToMap(Rectangle relative)
        {
            PointF origin = Origin;
            return new RectangleF(origin.X + relative.X * MapScale, origin.Y + relative.Y * MapScale,
                relative.Width * MapScale, relative.Height * MapScale);
        }

        private Point ToMonitor(Point mouse)
        {
            PointF origin = Origin;
            return new Point((int)Math.Round((mouse.X - origin.X) / MapScale), (int)Math.Round((mouse.Y - origin.Y) / MapScale));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ConsoleStyle.Prepare(g);
            g.Clear(BackColor);
            Font tag = ConsoleStyle.Font(ConsoleStyle.Display, 11), mono = ConsoleStyle.Font(ConsoleStyle.Mono, 11);
            ConsoleStyle.Label(g, caption.ToUpperInvariant(), tag, ConsoleStyle.Muted, 0, Header / 2f, 0.16f);
            if (label.Length > 0)
            {
                float width = ConsoleStyle.TrackedWidth(g, label, mono, 0);
                ConsoleStyle.Label(g, label, mono, draggable ? ConsoleStyle.Text : ConsoleStyle.Muted, Math.Max(0, Width - width), Header / 2f, 0);
            }
            RectangleF screen = ToMap(new Rectangle(Point.Empty, monitor.Size));
            Rectangle relativeWork = Rectangle.Intersect(work, monitor);
            relativeWork.Offset(-monitor.X, -monitor.Y);
            using (var reserved = new SolidBrush(ConsoleStyle.Raised)) g.FillRectangle(reserved, screen);
            using (var desktop = new SolidBrush(Color.FromArgb(12, 12, 12))) g.FillRectangle(desktop, ToMap(relativeWork));
            using (var grid = new Pen(Color.FromArgb(20, 20, 20)))
                for (int step = 1; step < 16; step++)
                {
                    float x = screen.Left + screen.Width * step / 16;
                    g.DrawLine(grid, x, screen.Top, x, screen.Bottom);
                    if (step < 6) { float y = screen.Top + screen.Height * step / 6; g.DrawLine(grid, screen.Left, y, screen.Right, y); }
                }
            using (var edge = new Pen(ConsoleStyle.Edge)) g.DrawRectangle(edge, screen.X, screen.Y, screen.Width, screen.Height);
            RectangleF zone = ToMap(region);
            Color accent = draggable ? ConsoleStyle.Accent : ConsoleStyle.Muted;
            using (var fill = new SolidBrush(Color.FromArgb(draggable ? 46 : 28, accent))) g.FillRectangle(fill, zone);
            using (var border = new Pen(accent, Math.Max(1, ConsoleStyle.Px(1)))) g.DrawRectangle(border, zone.X, zone.Y, zone.Width, zone.Height);
            if (draggable)
            {
                float grip = Math.Max(2, Math.Min(ConsoleStyle.Px(7), Math.Min(zone.Width, zone.Height) / 4));
                using (var brush = new SolidBrush(accent))
                    for (int y = -1; y <= 1; y++)
                        for (int x = -1; x <= 1; x++)
                            if (x != 0 || y != 0)
                                g.FillRectangle(brush, zone.Left + (x + 1) * zone.Width / 2 - grip / 2,
                                    zone.Top + (y + 1) * zone.Height / 2 - grip / 2, grip, grip);
            }
            string size = region.Width + " \u00D7 " + region.Height;
            float textWidth = ConsoleStyle.TrackedWidth(g, size, mono, 0);
            if (textWidth + ConsoleStyle.Px(12) <= zone.Width && mono.Height + ConsoleStyle.Px(4) <= zone.Height)
                ConsoleStyle.Label(g, size, mono, ConsoleStyle.Text, zone.X + (zone.Width - textWidth) / 2, zone.Y + zone.Height / 2, 0);
        }
        private Point HitEdges(Point mouse)
        {
            RectangleF box = ToMap(region);
            int reach = ConsoleStyle.Px(7);
            if (!RectangleF.Inflate(box, reach, reach).Contains(mouse)) return Point.Empty;
            float insetX = Math.Min(reach, box.Width / 4), insetY = Math.Min(reach, box.Height / 4);
            return new Point(mouse.X <= box.Left + insetX ? -1 : mouse.X >= box.Right - insetX ? 1 : 0,
                mouse.Y <= box.Top + insetY ? -1 : mouse.Y >= box.Bottom - insetY ? 1 : 0);
        }

        private void UpdateCursor(Point mouse)
        {
            Point grip = dragging ? edges : HitEdges(mouse);
            Cursor = !draggable ? Cursors.Default :
                grip.X != 0 && grip.Y != 0 ? (grip.X == grip.Y ? Cursors.SizeNWSE : Cursors.SizeNESW) :
                grip.X != 0 ? Cursors.SizeWE : grip.Y != 0 ? Cursors.SizeNS :
                dragging || ToMap(region).Contains(mouse) ? Cursors.SizeAll :
                ToMap(new Rectangle(Point.Empty, monitor.Size)).Contains(mouse) ? Cursors.Cross : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!draggable || e.Button != MouseButtons.Left) return;
            edges = HitEdges(e.Location);
            if (edges.IsEmpty && !ToMap(new Rectangle(Point.Empty, monitor.Size)).Contains(e.Location)) return;
            dragStart = region;
            press = ToMonitor(e.Location);
            bool inside = ToMap(region).Contains(e.Location);
            grab = inside ? new Point(press.X - region.X, press.Y - region.Y) :
                new Point(region.Width / 2, region.Height / 2);
            dragging = true;
            Capture = true;
            UpdateCursor(e.Location);
            if (!inside && edges.IsEmpty) MoveTo(press);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdateCursor(e.Location);
            if (!dragging) return;
            Point point = ToMonitor(e.Location);
            if (edges.IsEmpty) MoveTo(point);
            else
            {
                double scale;
                Rectangle next = DesktopCapture.ResizeZone(dragStart, monitor.Size, canvas, edges,
                    new Point(point.X - press.X, point.Y - press.Y), out scale);
                ApplyEdit(next, scale);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && dragging)
            {
                Capture = false;
                UpdateCursor(e.Location);
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) dragging = false;
        }

        private void MoveTo(Point point)
        {
            int snap = (int)Math.Ceiling(ConsoleStyle.Px(4) / MapScale);
            Rectangle relativeWork = Rectangle.Intersect(work, monitor);
            relativeWork.Offset(-monitor.X, -monitor.Y);
            int x = Snap(point.X - grab.X, snap, 0, monitor.Width - region.Width,
                relativeWork.Left, relativeWork.Right - region.Width);
            int y = Snap(point.Y - grab.Y, snap, 0, monitor.Height - region.Height,
                relativeWork.Top, relativeWork.Bottom - region.Height);
            x = Math.Max(0, Math.Min(x, monitor.Width - region.Width));
            y = Math.Max(0, Math.Min(y, monitor.Height - region.Height));
            ApplyEdit(new Rectangle(x, y, region.Width, region.Height), null);
        }

        private void ApplyEdit(Rectangle next, double? scale)
        {
            if (next == region) return;
            region = next;
            Invalidate();
            if (Edited != null) Edited(next.Location, scale);
        }

        private static int Snap(int value, int distance, params int[] edges)
        {
            int nearest = value;
            foreach (int edge in edges)
            {
                int gap = Math.Abs(value - edge);
                if (gap <= distance) { nearest = edge; distance = gap; }
            }
            return nearest;
        }
    }

    // Click-through frame drawn just outside the mirrored area, so it never appears on the panel itself.
    internal sealed class ZoneOutline : Form
    {
        private const int Thickness = 3;
        private Rectangle inner;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        internal ZoneOutline()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = ConsoleStyle.Accent;
            TransparencyKey = Color.Magenta;
            TopMost = true;
            Text = "Visionright panel area";
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8 | 0x08000000;
                return parameters;
            }
        }

        internal void ShowAround(Rectangle zone, Rectangle monitor)
        {
            Rectangle outer = Rectangle.Intersect(Rectangle.Inflate(zone, Thickness, Thickness), monitor);
            if (outer == zone)
            {
                Hide();
                return;
            }
            inner = new Rectangle(zone.X - outer.X, zone.Y - outer.Y, zone.Width, zone.Height);
            if (!Visible) Show();
            SetWindowPos(Handle, new IntPtr(-1), outer.X, outer.Y, outer.Width, outer.Height, 0x10 | 0x40);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            using (var key = new SolidBrush(TransparencyKey)) e.Graphics.FillRectangle(key, inner);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0) { m.Result = IntPtr.Zero; return; }
            if (m.Msg == 0x0084) { m.Result = new IntPtr(-1); return; }
            base.WndProc(ref m);
        }
    }

    internal sealed class WindowChoice
    {
        internal readonly IntPtr Handle;
        internal readonly string Title;
        internal WindowChoice(IntPtr handle, string title) { Handle = handle; Title = title; }
    }

    // Moves an application window so its visible frame exactly covers the mirrored panel area.
    internal static class WindowSnapper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);
        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr window, uint command);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr window);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder text, int capacity);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out Rect value, int size);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);

        private static readonly uint SelfId = (uint)Process.GetCurrentProcess().Id;
        private static readonly string[] ShellClasses = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

        internal static List<WindowChoice> List()
        {
            var windows = new List<WindowChoice>();
            EnumWindowsProc callback = delegate(IntPtr window, IntPtr parameter)
            {
                if (IsMovable(window)) windows.Add(new WindowChoice(window, Title(window)));
                return true;
            };
            EnumWindows(callback, IntPtr.Zero);
            GC.KeepAlive(callback);
            return windows;
        }

        internal static bool IsMovable(IntPtr window)
        {
            if (window == IntPtr.Zero || !IsWindow(window) || !IsWindowVisible(window) ||
                GetWindow(window, 4) != IntPtr.Zero || (GetWindowLongPtr(window, -20).ToInt64() & 0x80) != 0)
                return false;
            int cloaked;
            if (DwmGetWindowAttribute(window, 14, out cloaked, 4) == 0 && cloaked != 0) return false;
            uint process;
            GetWindowThreadProcessId(window, out process);
            if (process == SelfId || GetWindowTextLength(window) == 0) return false;
            var name = new StringBuilder(64);
            GetClassName(window, name, name.Capacity);
            return Array.IndexOf(ShellClasses, name.ToString()) < 0;
        }

        internal static string Title(IntPtr window)
        {
            var text = new StringBuilder(Math.Max(1, GetWindowTextLength(window)) + 1);
            GetWindowText(window, text, text.Capacity);
            return text.ToString();
        }

        // Windows 10/11 frames include invisible resize borders; size the outer window so the visible frame matches.
        internal static Rectangle SnapBounds(Rectangle window, Rectangle frame, Rectangle target)
        {
            int left = frame.Left - window.Left, top = frame.Top - window.Top;
            int right = window.Right - frame.Right, bottom = window.Bottom - frame.Bottom;
            return new Rectangle(target.X - left, target.Y - top, target.Width + left + right, target.Height + top + bottom);
        }

        internal static Rectangle Snap(IntPtr window, Rectangle target)
        {
            if (!IsWindow(window)) throw new InvalidOperationException("That window has closed.");
            if (IsIconic(window) || IsZoomed(window)) ShowWindow(window, 9);
            for (int pass = 0; pass < 2; pass++)
            {
                Rectangle bounds = SnapBounds(WindowBounds(window), FrameBounds(window), target);
                if (!SetWindowPos(window, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x10 | 0x200))
                    throw Native.Error("Move window (an app running as administrator cannot be moved by this app)");
            }
            SetForegroundWindow(window);
            return FrameBounds(window);
        }

        private static Rectangle WindowBounds(IntPtr window)
        {
            Rect rect;
            if (!GetWindowRect(window, out rect)) throw Native.Error("Read window position");
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        private static Rectangle FrameBounds(IntPtr window)
        {
            Rect rect;
            if (DwmGetWindowAttribute(window, 9, out rect, Marshal.SizeOf(typeof(Rect))) != 0) return WindowBounds(window);
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }
    }
}
