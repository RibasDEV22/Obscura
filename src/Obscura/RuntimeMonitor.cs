using System.ComponentModel;
using System.Diagnostics;

namespace Obscura;

internal static class RuntimeMonitor
{
    public static bool? TorAlreadyRunning(string torExe)
    {
        foreach (Process process in Process.GetProcessesByName("firefox"))
        {
            using (process)
            {
                try
                {
                    if (string.Equals(process.MainModule?.FileName, torExe, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                    // Cannot prove another Firefox is unrelated to Tor Browser.
                    return null;
                }
            }
        }
        return false;
    }
}
