using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Obscura;

internal static partial class WindowsProbe
{
    [LibraryImport("advapi32.dll", EntryPoint = "OpenSCManagerW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial nint OpenManager(string? machine, string? database, uint access);
    [LibraryImport("advapi32.dll", EntryPoint = "OpenServiceW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial nint OpenService(nint manager, string name, uint access);
    [LibraryImport("advapi32.dll", EntryPoint = "QueryServiceStatus", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryServiceStatus(nint service, out ServiceStatus status);
    [LibraryImport("advapi32.dll", EntryPoint = "CloseServiceHandle")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatus
    {
        public uint ServiceType, CurrentState, ControlsAccepted, Win32ExitCode, ServiceSpecificExitCode, CheckPoint, WaitHint;
    }

    public static bool IsServiceRunning(string name)
    {
        nint manager = OpenManager(null, null, 1);
        if (manager == 0) return false;
        try
        {
            nint service = OpenService(manager, name, 4);
            if (service == 0) return false;
            try { return QueryServiceStatus(service, out var status) && status.CurrentState == 4; }
            finally { _ = CloseHandle(service); }
        }
        finally { _ = CloseHandle(manager); }
    }

    public static bool? RunFixedPowerShell(string script)
    {
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
        if (!File.Exists(exe)) return null;
        var info = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-Command");
        info.ArgumentList.Add(script);
        using var process = Process.Start(info);
        if (process is null) return null;
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(12000))
        {
            process.Kill();
            process.WaitForExit();
            return null;
        }
        string value = output.GetAwaiter().GetResult().Trim();
        _ = error.GetAwaiter().GetResult();
        return process.ExitCode == 0 ? value switch { "PASS" => true, "FAIL" => false, _ => null } : null;
    }
}
