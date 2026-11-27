using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visionright
{
    internal static class LoginStartup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "Visionright";
        private static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }

        internal static bool IsEnabled()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key != null && String.Equals(key.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
        }

        internal static void SetEnabled(bool enable)
        {
            if (enable)
            {
                if (Command.Length > 260) throw new IOException("Move Visionright.exe to a shorter path before enabling startup.");
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                    key.SetValue(Name, Command, RegistryValueKind.String);
            }
            else
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    if (key != null && String.Equals(key.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase))
                        key.DeleteValue(Name, false);
        }
    }
}
