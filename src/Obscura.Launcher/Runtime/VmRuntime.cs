using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Obscura.Launcher.Runtime;

public sealed class VmRuntime : IDisposable
{
    private Process? _process;
    private static string BaseDirectory => AppContext.BaseDirectory;
    private static string QemuPath => Path.Combine(BaseDirectory, "runtime", "qemu-system-x86_64.exe");
    private static string DiskPath => Path.Combine(BaseDirectory, "guest", "debian.qcow2");
    private static string IsoPath => Path.Combine(BaseDirectory, "guest", "debian.iso");

    public bool IsRunning
    {
        get { try { return _process is { HasExited: false }; } catch (InvalidOperationException) { return false; } }
    }
    public int? ExitCode
    {
        get { try { return _process is { HasExited: true } p ? p.ExitCode : null; } catch (InvalidOperationException) { return null; } }
    }

    [DllImport("WinHvPlatform.dll", ExactSpelling = true)]
    private static extern int WHvGetCapability(uint capabilityCode, out uint capabilityBuffer, uint capabilityBufferSizeInBytes, out uint writtenSizeInBytes);

    private static bool HypervisorPresent()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            return WHvGetCapability(0, out uint present, sizeof(uint), out uint written) == 0
                && written == sizeof(uint) && present != 0;
        }
        catch (DllNotFoundException) { return false; }
        catch (EntryPointNotFoundException) { return false; }
        catch (BadImageFormatException) { return false; }
    }

    public (bool Ready, string Message, string Details) Check(bool install = false)
    {
        bool qemu = File.Exists(QemuPath);
        bool disk = HasQcow2Header();
        bool iso = File.Exists(IsoPath);
        bool whpx = HypervisorPresent();
        bool ready = qemu && disk && whpx && (!install || iso);
        return (ready,
            ready ? "Ready for an offline VM test. Binary trust has not been verified." : install && !iso ? "Installer ISO missing. See docs/GUEST-OS.md." : "Missing prerequisites. See docs/SETUP.md.",
            $"QEMU file: {(qemu ? "found" : "missing")}\nDebian disk header: {(disk ? "recognized" : "missing or invalid")}\nInstaller ISO: {(iso ? "found" : "missing (optional for normal boot)")}\nWindows hypervisor: {(whpx ? "present" : "unavailable")}\nNetwork: disabled in this test build.");
    }

    private static bool HasQcow2Header()
    {
        try
        {
            using var stream = File.Open(DiskPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            Span<byte> magic = stackalloc byte[4];
            return stream.Read(magic) == 4 && magic.SequenceEqual(new byte[] { 0x51, 0x46, 0x49, 0xfb });
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public void Start(bool install = false)
    {
        if (IsRunning) throw new InvalidOperationException("VM already running.");
        var check = Check(install);
        if (!check.Ready) throw new InvalidOperationException(check.Message);
        _process?.Dispose();
        _process = null;
        var start = new ProcessStartInfo(QemuPath)
        {
            WorkingDirectory = BaseDirectory,
            UseShellExecute = false
        };
        // Separate arguments rather than passing an entire switch/value pair as one argument.
        string[] args =
        [
            "-machine", "q35,accel=whpx", "-m", "2048", "-smp", "2",
            "-drive", "file=guest/debian.qcow2,format=qcow2,if=virtio",
            "-nic", "none", "-display", "sdl", "-no-reboot"
        ];
        foreach (var arg in args) start.ArgumentList.Add(arg);
        if (install)
        {
            start.ArgumentList.Add("-cdrom");
            start.ArgumentList.Add("guest/debian.iso");
            start.ArgumentList.Add("-boot");
            start.ArgumentList.Add("once=d");
        }
        _process = Process.Start(start) ?? throw new InvalidOperationException("QEMU could not be started.");
    }

    public void Dispose() => _process?.Dispose();
}
