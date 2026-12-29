using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Visionright
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct InterfaceData
        {
            public int Size;
            public Guid ClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Attributes
        {
            public int Size;
            public ushort Vendor, Product, Version;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct HidCaps
        {
            public ushort Usage, UsagePage, InputLength, OutputLength, FeatureLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort LinkCollections, InputButtons, InputValues, InputData;
            public ushort OutputButtons, OutputValues, OutputData;
            public ushort FeatureButtons, FeatureValues, FeatureData;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Overlapped
        {
            public IntPtr Internal, InternalHigh;
            public uint Offset, OffsetHigh;
            public IntPtr Event;
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        internal static extern bool SetupDiEnumDeviceInterfaces(IntPtr list, IntPtr device, ref Guid guid, uint index, ref InterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr list, ref InterfaceData data, IntPtr detail, uint size, out uint required, IntPtr device);
        [DllImport("setupapi.dll")]
        internal static extern bool SetupDiDestroyDeviceInfoList(IntPtr list);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [DllImport("hid.dll")]
        internal static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll", SetLastError = true)]
        internal static extern bool HidD_GetAttributes(SafeFileHandle handle, ref Attributes attributes);
        [DllImport("hid.dll", SetLastError = true)]
        internal static extern bool HidD_GetPreparsedData(SafeFileHandle handle, out IntPtr data);
        [DllImport("hid.dll")]
        internal static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")]
        internal static extern int HidP_GetCaps(IntPtr data, out HidCaps caps);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool ReadFile(SafeFileHandle handle, IntPtr buffer, uint length, out uint count, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool WriteFile(SafeFileHandle handle, IntPtr buffer, uint length, out uint count, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool GetOverlappedResult(SafeFileHandle handle, IntPtr overlapped, out uint count, bool wait);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool CancelIoEx(SafeFileHandle handle, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern IntPtr CreateEvent(IntPtr attributes, bool manualReset, bool initialState, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("kernel32.dll")]
        internal static extern bool CloseHandle(IntPtr handle);

        internal static IOException Error(string operation)
        {
            int code = Marshal.GetLastWin32Error();
            return new IOException(operation + ": " + new Win32Exception(code).Message + " (Windows " + code + ")");
        }

        internal static List<string> Interfaces(Guid guid)
        {
            var paths = new List<string>();
            IntPtr list = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (list == new IntPtr(-1)) throw Error("Enumerate USB devices");
            try
            {
                for (uint index = 0; ; index++)
                {
                    var data = new InterfaceData { Size = Marshal.SizeOf(typeof(InterfaceData)) };
                    if (!SetupDiEnumDeviceInterfaces(list, IntPtr.Zero, ref guid, index, ref data))
                    {
                        if (Marshal.GetLastWin32Error() == 259) break;
                        throw Error("Enumerate USB interface");
                    }
                    uint size;
                    SetupDiGetDeviceInterfaceDetail(list, ref data, IntPtr.Zero, 0, out size, IntPtr.Zero);
                    if (size < 8) throw Error("Read USB interface size");
                    IntPtr detail = Marshal.AllocHGlobal((int)size);
                    try
                    {
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(list, ref data, detail, size, out size, IntPtr.Zero))
                            throw Error("Read USB interface");
                        paths.Add(Marshal.PtrToStringUni(IntPtr.Add(detail, 4)));
                    }
                    finally { Marshal.FreeHGlobal(detail); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(list); }
            return paths;
        }
    }

    internal sealed class PanelDevice
    {
        private const string InterfacePrefix = @"\\?\hid#vid_0416&pid_5302&mi_00";
        internal readonly string Id, Path;
        internal string Label { get { return Id.Substring(0, 12); } }

        private PanelDevice(string path)
        {
            Path = path;
            using (var hash = SHA256.Create())
                Id = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant())))
                    .Replace("-", "").ToLowerInvariant();
        }

        internal static List<PanelDevice> Find()
        {
            Guid guid;
            Native.HidD_GetHidGuid(out guid);
            return FromPaths(Native.Interfaces(guid));
        }

        internal static List<PanelDevice> FromPaths(IEnumerable<string> paths)
        {
            var panels = new List<PanelDevice>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths)
            {
                if ((path.StartsWith(InterfacePrefix + "#", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(InterfacePrefix + "&col", StringComparison.OrdinalIgnoreCase)) && seen.Add(path))
                    panels.Add(new PanelDevice(path));
            }
            panels.Sort((a, b) => String.CompareOrdinal(a.Id, b.Id));
            return panels;
        }

        internal static PanelDevice Select(List<PanelDevice> panels, string id)
        {
            if (String.IsNullOrEmpty(id))
            {
                if (panels.Count == 1) return panels[0];
                throw new IOException(panels.Count == 0 ? "No Thermalright 0416:5302 HID interface found." :
                    "Multiple Thermalright interfaces found. Choose a panel explicitly.");
            }
            var matches = panels.FindAll(panel => String.Equals(panel.Id, id, StringComparison.OrdinalIgnoreCase) ||
                String.Equals(panel.Label, id, StringComparison.OrdinalIgnoreCase));
            if (matches.Count != 1)
                throw new IOException("Panel " + id.Substring(0, Math.Min(12, id.Length)) + " is missing or ambiguous. No other panel was used.");
            return matches[0];
        }
    }

    internal sealed class HidDevice : IDisposable
    {
        private readonly SafeFileHandle handle;
        internal readonly Native.HidCaps Caps;
        internal readonly ushort Version;

        internal HidDevice(PanelDevice panel)
        {
            handle = Native.CreateFile(panel.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            try
            {
                if (handle.IsInvalid) throw Native.Error("Open Thermalright panel " + panel.Label);
                var attributes = new Native.Attributes { Size = Marshal.SizeOf(typeof(Native.Attributes)) };
                if (!Native.HidD_GetAttributes(handle, ref attributes)) throw Native.Error("Read USB identity");
                if (attributes.Vendor != 0x0416 || attributes.Product != 0x5302)
                    throw new IOException("USB identity mismatch; refusing to send commands.");
                Version = attributes.Version;
                IntPtr parsed;
                if (!Native.HidD_GetPreparsedData(handle, out parsed)) throw Native.Error("Read HID descriptor");
                try
                {
                    if (Native.HidP_GetCaps(parsed, out Caps) != 0x00110000)
                        throw new IOException("Cannot parse HID report capabilities.");
                }
                finally { Native.HidD_FreePreparsedData(parsed); }
            }
            catch { handle.Dispose(); throw; }
        }

        internal byte[] Read(int timeout)
        {
            var report = new byte[Caps.InputLength];
            int length = Transfer(report, false, timeout);
            if (length < 1 || report[0] != 0)
                throw new IOException("Unexpected HID report ID or empty report.");
            var payload = new byte[length - 1];
            Buffer.BlockCopy(report, 1, payload, 0, payload.Length);
            return payload;
        }

        internal void Identify()
        {
            if (Caps.InputLength != 37 || Caps.OutputLength != 513)
                throw new IOException("This build only supports the 1280x480 display's 37/513-byte HID reports.");
            var init = new byte[512];
            init[0] = 0xDA; init[1] = 0xDB; init[2] = 0xDC; init[3] = 0xDD;
            init[12] = 1;
            Write(init);
            ValidateIdentity(Read(2000));
        }

        internal static void ValidateIdentity(byte[] response)
        {
            if (response.Length < 20 || response[0] != 0xDA || response[1] != 0xDB ||
                response[2] != 0xDC || response[3] != 0xDD || response[12] != 1)
                throw new IOException("Invalid screen identity response; no image frames sent.");
            if (response[5] != 128 || response[4] != 1)
                throw new IOException("Unsupported screen profile PM=" + response[5] + " SUB=" + response[4] +
                    "; this build supports PM=128 SUB=1 only. No image frames sent.");
        }

        internal void Write(byte[] payload)
        {
            if (Caps.OutputLength != 513)
                throw new IOException("Unsupported HID output report length: " + Caps.OutputLength + ".");
            if (payload.Length % 512 != 0) throw new ArgumentException("Payload must be aligned to 512 bytes.");
            var report = new byte[513];
            for (int offset = 0; offset < payload.Length; offset += 512)
            {
                Buffer.BlockCopy(payload, offset, report, 1, 512);
                if (Transfer(report, true, 2000) != report.Length)
                    throw new IOException("Incomplete HID output report; streaming stopped.");
            }
        }

        private int Transfer(byte[] buffer, bool write, int timeout)
        {
            IntPtr data = Marshal.AllocHGlobal(buffer.Length);
            IntPtr ov = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.Overlapped)));
            IntPtr signal = Native.CreateEvent(IntPtr.Zero, true, false, null);
            try
            {
                if (signal == IntPtr.Zero) throw Native.Error("Create USB transfer event");
                Marshal.StructureToPtr(new Native.Overlapped { Event = signal }, ov, false);
                if (write) Marshal.Copy(buffer, 0, data, buffer.Length);
                uint count;
                bool done = write
                    ? Native.WriteFile(handle, data, (uint)buffer.Length, out count, ov)
                    : Native.ReadFile(handle, data, (uint)buffer.Length, out count, ov);
                if (!done)
                {
                    if (Marshal.GetLastWin32Error() != 997) throw Native.Error(write ? "Write HID report" : "Read HID report");
                    uint status = Native.WaitForSingleObject(signal, (uint)timeout);
                    if (status != 0)
                    {
                        Native.CancelIoEx(handle, ov);
                        Native.GetOverlappedResult(handle, ov, out count, true);
                        if (status == 258) throw new TimeoutException("USB " + (write ? "write" : "read") + " timed out.");
                        throw new IOException("USB event wait failed: " + status + ".");
                    }
                    if (!Native.GetOverlappedResult(handle, ov, out count, false))
                        throw Native.Error("Complete HID transfer");
                }
                if (!write) Marshal.Copy(data, buffer, 0, (int)count);
                return (int)count;
            }
            finally
            {
                if (signal != IntPtr.Zero) Native.CloseHandle(signal);
                Marshal.FreeHGlobal(ov);
                Marshal.FreeHGlobal(data);
            }
        }

        public void Dispose() { handle.Dispose(); }
    }
}
