using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Obscura.Launcher.Runtime;

public sealed class VmRuntime : IDisposable
{
    private Process? _process;
    private static string BaseDirectory => AppContext.BaseDirectory;
    private static string QemuPath => Path.Combine(BaseDirectory, "runtime", "qemu-system-x86_64.exe");
    private static string DiskPath => Path.Combine(BaseDirectory, "guest", "debian.qcow2");
    public bool IsRunning
    {
        get
        {
            try { return _process is { HasExited: false }; }
            catch { return false; }
        }
    }
    public (bool Ready, string Message, string Details) Check()
    {
        var qemu = File.Exists(QemuPath);
        var disk = File.Exists(DiskPath);
        var whpx = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && IsWhpxEnabled();
        string details = $"QEMU: {(qemu ? "found" : "missing")}\nDebian disk: {(disk ? "found" : "missing")}\nWHPX: {(whpx ? "enabled" : "unavailable")}\n";
        return (qemu && disk && whpx,
            qemu && disk && whpx ? "Ready to start the Linux guest (Tor not yet configured)." :
            "Missing prerequisites. Read docs/SETUP.md before launching.",
            details);
    }
    private static bool IsWhpxEnabled()
    {
        // The Windows optional feature state is advisory. QEMU still validates WHPX at runtime.
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages");
            // Component servicing registry layout varies by Windows release; do not rely on it.
            return key is not null && File.Exists(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System), "WinHvPlatform.dll"));
        }
        catch { return false; }
    }
    public void Start()
    {
        if (IsRunning) throw new InvalidOperationException("VM already running.");
        var check = Check();
        if (!check.Ready) throw new InvalidOperationException(check.Message);
        var args = new[]
        {
            "-machine q35,accel=whpx", "-cpu max", "-m 2048", "-smp 2",
            "-drive file=guest/debian.qcow2,format=qcow2,if=virtio",
            "-nic user,model=virtio-net-pci", "-display sdl", "-device usb-tablet",
            "-no-reboot"
        };
        var start = new ProcessStartInfo(QemuPath)
        {
            WorkingDirectory = BaseDirectory,
            UseShellExecute = false
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        _process = Process.Start(start) ?? throw new InvalidOperationException("QEMU could not be started.");
    }
    public void RequestStop()
    {
        if (!IsRunning) return;
        // A graceful ACPI power event is preferable to terminating the emulator.
        // The QMP-based shutdown controller is a future milestone.
        throw new NotSupportedException("Graceful VM shutdown is not implemented yet. Shut down Debian from within the guest.");
    }
    public void Dispose() => _process?.Dispose();
}
