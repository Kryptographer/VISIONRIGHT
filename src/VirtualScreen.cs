using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visionright
{
    internal static class VirtualScreen
    {
        internal const string Preparation = "Ask your administrator to prepare a signed MttVDD display with a 1280x480 mode, " +
            "or extend the intended MttVDD display at 1280x480 in Windows Display settings. Keep your physical monitor primary.";
        private const int Attached = 1, Primary = 4, MirroringDriver = 8, GetMonitorInterfaceName = 1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DisplayDevice
        {
            internal int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Description;
            internal int State;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Key;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string DeviceName;
            internal short SpecVersion, DriverVersion, Size, DriverExtra;
            internal int Fields, PositionX, PositionY, Orientation, FixedOutput;
            internal short Color, Duplex, YResolution, TTOption, Collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string FormName;
            internal short LogPixels;
            internal int BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, Frequency;
            internal int IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevices(string device, int index, ref DisplayDevice data, int flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string device, int index, ref DevMode mode);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ChangeDisplaySettingsEx(string device, ref DevMode mode, IntPtr window, int flags, IntPtr parameter);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsExW")]
        private static extern int ApplyRegistryMode(string device, IntPtr mode, IntPtr window, int flags, IntPtr parameter);
        private const int UpdateRegistry = 0x1, NoReset = 0x10000000, ChangeFailed = -1;

        internal sealed class Output
        {
            internal string Source, Adapter, Target;
            internal bool Active, Protected;
        }

        private static bool Same(string a, string b)
        {
            return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsHardwareId(string id)
        {
            return Same(id, @"ROOT\MttVDD") || Same(id, "MttVDD");
        }

        private static bool IsMttVdd(string id)
        {
            if (IsHardwareId(id)) return true;
            if (String.IsNullOrEmpty(id)) return false;
            string[] parts = id.Split('\\');
            if (parts.Length != 3 || !Same(parts[0], "ROOT") || parts[1].Length == 0 || parts[2].Length == 0) return false;
            string[] ids = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Enum\" + id, "HardwareID", null) as string[];
            return ids != null && Array.Exists(ids, IsHardwareId);
        }

        private static DisplayDevice NewDevice()
        {
            return new DisplayDevice { Size = Marshal.SizeOf(typeof(DisplayDevice)) };
        }

        // The monitor interface path, unlike DISPLAYn, can be compared with the saved DisplayConfig target.
        // No child, multiple children, or an incomplete interface path means we cannot prove the binding.
        private static string MonitorKey(string source)
        {
            DisplayDevice first = NewDevice(), second = NewDevice();
            if (!EnumDisplayDevices(source, 0, ref first, GetMonitorInterfaceName) ||
                EnumDisplayDevices(source, 1, ref second, GetMonitorInterfaceName)) return null;
            string id = first.Id;
            return id != null && id.StartsWith(@"\\?\", StringComparison.Ordinal) &&
                id.EndsWith("#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}", StringComparison.OrdinalIgnoreCase) ? id : null;
        }

        private static List<Output> Outputs()
        {
            var list = new List<Output>();
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; ; i++)
            {
                DisplayDevice device = NewDevice();
                if (!EnumDisplayDevices(null, i, ref device, 0)) return list;
                if (!IsMttVdd(device.Id) || String.IsNullOrEmpty(device.Name)) continue;
                string source = device.Name;
                Screen screen = Array.Find(screens, item => Same(item.DeviceName, source));
                bool active = (device.State & Attached) != 0;
                list.Add(new Output { Source = source, Adapter = device.Id, Target = MonitorKey(source), Active = active,
                    Protected = (device.State & (Primary | MirroringDriver)) != 0 || (screen != null && screen.Primary) ||
                        active != (screen != null) });
            }
        }

        internal static Output SelectOutput(List<Output> outputs, string key, bool active)
        {
            bool saved = !String.IsNullOrEmpty(key);
            if (!saved && (active || outputs.Count != 1)) return null;
            Output match = null;
            foreach (Output output in outputs)
            {
                if (String.IsNullOrEmpty(output.Target)) return null;
                if (saved && !Same(output.Target, key)) continue;
                if (match != null) return null;
                match = output;
            }
            return match != null && !match.Protected && match.Active == active ? match : null;
        }

        private static DevMode NewMode()
        {
            return new DevMode { DeviceName = "", FormName = "", SpecVersion = 0x0401, Size = (short)Marshal.SizeOf(typeof(DevMode)) };
        }

        private static bool HasPanelMode(string source)
        {
            DevMode mode = NewMode();
            for (int index = 0; EnumDisplaySettings(source, index, ref mode); index++)
                if (mode.PelsWidth == FrameCodec.Width && mode.PelsHeight == FrameCodec.Height) return true;
            return false;
        }

        private static int Change(Output output, Rectangle bounds)
        {
            DevMode mode = NewMode();
            mode.Fields = 0x20 | 0x80000 | 0x100000; // DM_POSITION | DM_PELSWIDTH | DM_PELSHEIGHT
            mode.PositionX = bounds.X;
            mode.PositionY = bounds.Y;
            mode.PelsWidth = bounds.Width;
            mode.PelsHeight = bounds.Height;
            // Only this device is ever changed; never apply a global (null-device) desktop reset.
            int result = ChangeDisplaySettingsEx(output.Source, ref mode, IntPtr.Zero, UpdateRegistry, IntPtr.Zero);
            if (result != ChangeFailed) return result;
            // Some virtual display drivers refuse a direct attach (DISP_CHANGE_FAILED) but accept the same mode
            // staged in the registry and then applied to this one device.
            result = ChangeDisplaySettingsEx(output.Source, ref mode, IntPtr.Zero, UpdateRegistry | NoReset, IntPtr.Zero);
            if (result != 0) return result;
            result = ApplyRegistryMode(output.Source, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
            if (result != 0 && !bounds.IsEmpty)
            {
                // Do not leave a staged attach behind for the next unrelated display change to apply.
                DevMode revert = NewMode();
                revert.Fields = mode.Fields;
                ChangeDisplaySettingsEx(output.Source, ref revert, IntPtr.Zero, UpdateRegistry | NoReset, IntPtr.Zero);
            }
            return result;
        }

        private static Rectangle ExtensionBounds()
        {
            Screen rightmost = null;
            bool primary = false;
            foreach (Screen screen in Screen.AllScreens)
            {
                primary |= screen.Primary;
                if (rightmost == null || screen.Bounds.Right > rightmost.Bounds.Right) rightmost = screen;
            }
            if (rightmost == null || !primary) throw new IOException("No primary desktop is available. Check Windows Display settings.");
            return new Rectangle(rightmost.Bounds.Right, rightmost.Bounds.Top, FrameCodec.Width, FrameCodec.Height);
        }

        // The caller supplies the identity it owns, not the user's current selection or an inferred default.
        internal static bool Detach(string key)
        {
            if (String.IsNullOrWhiteSpace(key)) return false;
            StandaloneDisplay ready = StandaloneDisplay.Select(StandaloneDisplay.Find(), key);
            if (ready == null || !Same(ready.Target, key)) return false;
            Output current = SelectOutput(Outputs(), key, true);
            return current != null && Same(current.Source, ready.Source) && Change(current, Rectangle.Empty) == 0;
        }

        internal static StandaloneDisplay Provision(string key, bool forDeck, DeckPlacement placement, Action<string> progress, out bool attachedByUs)
        {
            attachedByUs = false;
            StandaloneDisplay ready = StandaloneDisplay.Select(StandaloneDisplay.Find(), key);
            if (ready != null) return ready; // Already extended: never resize or claim it.

            Output selected = SelectOutput(Outputs(), key, false);
            if (selected == null)
                throw new IOException("No uniquely identifiable, inactive MttVDD display matches the requested target. " + Preparation);
            if (!HasPanelMode(selected.Source)) throw new IOException("The requested display does not offer 1280x480. " + Preparation);
            if (progress != null) progress("Extending the desktop onto the prepared 1280 x 480 independent screen...");
            Rectangle bounds = forDeck ? DeckPlacement.Choose(DeckPlacement.Desktop(null), placement) : ExtensionBounds();
            Output current = SelectOutput(Outputs(), key, false);
            if (current == null || !Same(current.Source, selected.Source) || !Same(current.Adapter, selected.Adapter) ||
                !Same(current.Target, selected.Target))
                throw new IOException("The Windows display layout changed. Check Display settings and retry.");
            if (forDeck && DeckPlacement.Choose(DeckPlacement.Desktop(null), placement) != bounds)
                throw new IOException("The Windows desktop layout changed while finding an edge for the Deck. Please retry.");
            int result = Change(current, bounds);
            if (result != 0) throw new IOException("Windows refused the requested display change (" + result + "). Check Display settings.");

            var clock = Stopwatch.StartNew();
            do
            {
                ready = StandaloneDisplay.Select(StandaloneDisplay.Find(), current.Target);
                if (ready != null && Same(ready.Target, current.Target) && Same(ready.Source, current.Source))
                {
                    attachedByUs = true;
                    return ready;
                }
                Thread.Sleep(250);
            } while (clock.ElapsedMilliseconds < 10000);
            throw new IOException("Windows did not confirm the requested independent screen. Check Display settings before retrying.");
        }

        internal static int Status()
        {
            Console.WriteLine("Read-only local display status. Portable Visionright does not install, configure, or remove drivers.");
            List<Output> outputs = Outputs();
            Console.WriteLine("Exact MttVDD display sources: " + outputs.Count);
            foreach (Output output in outputs)
                Console.WriteLine("  " + output.Source + "  " + (output.Active ? "attached" : "inactive") +
                    (output.Protected ? " (protected)" : "") + "  1280x480 mode: " + (HasPanelMode(output.Source) ? "available" : "missing") +
                    "  target: " + (output.Target ?? "not uniquely identified"));
            List<StandaloneDisplay> targets = StandaloneDisplay.Find();
            Console.WriteLine("Eligible extended 1280x480 MttVDD screens: " + targets.Count);
            foreach (StandaloneDisplay target in targets)
            {
                string directions;
                DeckPlacement.Observe(DeckPlacement.Desktop(target.Source), target, out directions);
                Console.WriteLine("  " + target + ". " + directions);
            }
            if (targets.Count == 0) Console.WriteLine(Preparation);
            return 0;
        }
    }
}
