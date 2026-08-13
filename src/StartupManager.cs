using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Nowz
{
    internal static class StartupManager
    {
        private const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "Nowz";

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath, true))
            {
                if (key == null) throw new InvalidOperationException("无法打开 Windows 启动项设置。");

                if (enabled)
                    key.SetValue(ValueName, BuildStartupCommand(Application.ExecutablePath));
                else
                    key.DeleteValue(ValueName, false);
            }
        }

        internal static string BuildStartupCommand(string executablePath)
        {
            return "\"" + executablePath + "\" --background";
        }
    }
}
