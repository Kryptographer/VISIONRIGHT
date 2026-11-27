using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visionright
{
    internal sealed class StandaloneDisplay
    {
        internal string Source, Target;
        internal Rectangle Bounds;
        internal bool Primary;
        internal string WindowsName { get { return Source.Replace(@"\\.\DISPLAY", "Display "); } }

        [StructLayout(LayoutKind.Sequential)]
        private struct Luid { internal uint Low; internal int High; }
        [StructLayout(LayoutKind.Sequential)]
        private struct SourcePath { internal Luid Adapter; internal uint Id, Mode, Status; }
        [StructLayout(LayoutKind.Sequential)]
        private struct TargetPath
        {
            internal Luid Adapter;
            internal uint Id, Mode, Technology, Rotation, Scaling, Numerator, Denominator, Ordering, Available, Status;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Path { internal SourcePath Source; internal TargetPath Target; internal uint Flags; }
        [StructLayout(LayoutKind.Sequential, Size = 64)]
        private struct Mode { internal uint Type; }
        [StructLayout(LayoutKind.Sequential)]
        private struct Header { internal uint Type, Size; internal Luid Adapter; internal uint Id; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SourceName
        {
            internal Header Header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct TargetName
        {
            internal Header Header;
            internal uint Flags, Technology;
            internal ushort Manufacturer, Product;
            internal uint Connector;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] internal string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Device;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct AdapterName
        {
            internal Header Header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Device;
        }
        [DllImport("user32.dll")] private static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
        [DllImport("user32.dll")] private static extern int QueryDisplayConfig(uint flags, ref uint pathCount,
            [Out] Path[] paths, ref uint modeCount, [Out] Mode[] modes, IntPtr topology);
        [DllImport("user32.dll")] private static extern int DisplayConfigGetDeviceInfo(ref SourceName request);
        [DllImport("user32.dll")] private static extern int DisplayConfigGetDeviceInfo(ref TargetName request);
        [DllImport("user32.dll")] private static extern int DisplayConfigGetDeviceInfo(ref AdapterName request);

        private static void Check(int result)
        {
            if (result != 0) throw new IOException("Windows display discovery: " + new Win32Exception(result).Message);
        }

        // MttVDD advertises HDMI rather than INDIRECT_VIRTUAL. Identify the adapter by its
        // installed hardware ID, not a changeable friendly name or the monitor's resolution.
        private static bool IsVirtualAdapter(Luid adapter)
        {
            var request = new AdapterName { Header = new Header { Type = 4, Size = (uint)Marshal.SizeOf(typeof(AdapterName)), Adapter = adapter } };
            Check(DisplayConfigGetDeviceInfo(ref request));
            if (!request.Device.StartsWith(@"\\?\", StringComparison.Ordinal)) return false;
            string[] fields = request.Device.Substring(4).Split('#');
            if (fields.Length != 4 || !String.Equals(fields[0], "ROOT", StringComparison.OrdinalIgnoreCase)) return false;
            string key = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Enum\" + String.Join("\\", fields, 0, 3);
            string[] ids = Registry.GetValue(key, "HardwareID", null) as string[];
            return ids != null && Array.Exists(ids, id => String.Equals(id, @"Root\MttVDD", StringComparison.OrdinalIgnoreCase)
                || String.Equals(id, "MttVDD", StringComparison.OrdinalIgnoreCase));
        }

        internal static bool Eligible(bool virtualTarget, bool primary, int copies, Size size)
        {
            return virtualTarget && !primary && copies == 1 && size == new Size(FrameCodec.Width, FrameCodec.Height);
        }

        internal static List<StandaloneDisplay> Find() { return Query(true); }

        internal static string MirrorKey(string source)
        {
            StandaloneDisplay display = Query(false).Find(item => item.Source == source);
            return display == null ? "" : display.Target;
        }

        internal static List<StandaloneDisplay> Query(bool independent)
        {
            const uint activeOnly = 2;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                uint count, modeCount;
                Check(GetDisplayConfigBufferSizes(activeOnly, out count, out modeCount));
                var paths = new Path[count];
                var modes = new Mode[modeCount];
                int result = QueryDisplayConfig(activeOnly, ref count, paths, ref modeCount, modes, IntPtr.Zero);
                if (result == 122) continue;
                Check(result);
                var displays = new List<StandaloneDisplay>();
                Screen[] screens = Screen.AllScreens;
                for (int i = 0; i < count; i++)
                {
                    Path path = paths[i];
                    int copies = 0;
                    for (int j = 0; j < count; j++)
                        if (paths[j].Source.Id == path.Source.Id && paths[j].Source.Adapter.Equals(path.Source.Adapter)) copies++;
                    var source = new SourceName { Header = new Header { Type = 1, Size = (uint)Marshal.SizeOf(typeof(SourceName)),
                        Adapter = path.Source.Adapter, Id = path.Source.Id } };
                    Check(DisplayConfigGetDeviceInfo(ref source));
                    Screen screen = Array.Find(screens, item => item.DeviceName == source.Name);
                    if (screen == null || copies != 1) continue;
                    if (independent && (screen.Bounds.Size != new Size(FrameCodec.Width, FrameCodec.Height) ||
                        !Eligible(IsVirtualAdapter(path.Target.Adapter), screen.Primary, copies, screen.Bounds.Size))) continue;
                    var target = new TargetName { Header = new Header { Type = 2, Size = (uint)Marshal.SizeOf(typeof(TargetName)),
                        Adapter = path.Target.Adapter, Id = path.Target.Id } };
                    Check(DisplayConfigGetDeviceInfo(ref target));
                    if (!String.IsNullOrEmpty(target.Device))
                        displays.Add(new StandaloneDisplay { Source = source.Name, Target = target.Device, Bounds = screen.Bounds, Primary = screen.Primary });
                }
                return displays;
            }
            throw new IOException("The Windows monitor layout is changing. Retry when it settles.");
        }

        internal static StandaloneDisplay Select(List<StandaloneDisplay> displays, string key)
        {
            if (String.IsNullOrEmpty(key)) return displays.Count == 1 ? displays[0] : null;
            StandaloneDisplay match = null;
            foreach (var item in displays)
                if (String.Equals(item.Target, key, StringComparison.OrdinalIgnoreCase))
                {
                    if (match != null) return null;
                    match = item;
                }
            return match;
        }
        internal bool IsAt(string source, Rectangle bounds)
        {
            return String.Equals(Source, source, StringComparison.OrdinalIgnoreCase) && Bounds == bounds;
        }
        public override string ToString() { return Source.Replace(@"\\.\", "") + "   /   1280 × 480"; }
    }
}
