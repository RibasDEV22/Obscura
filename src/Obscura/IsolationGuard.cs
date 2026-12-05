using System.Diagnostics;
using System.Security.Cryptography;

namespace Obscura;

internal static class IsolationGuard
{
    public static int ProbeRead(string file)
    {
        try
        {
            using var input = File.OpenRead(file);
            return input.ReadByte() >= 0 ? 17 : 18;
        }
        catch (UnauthorizedAccessException) { return 0; }
        catch (IOException) { return 0; }
    }

    public static bool Probe(Settings settings)
    {
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return false;
        string sentinel = Path.Combine(folder, "ObscuraProbe-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(sentinel, RandomNumberGenerator.GetBytes(32));
            string self = Environment.ProcessPath ?? "";
            if (!Path.IsPathFullyQualified(self)) return false;
            var start = new ProcessStartInfo(settings.SandboxieStart) { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add("/box:" + settings.SandboxName);
            start.ArgumentList.Add("/wait");
            start.ArgumentList.Add(self);
            start.ArgumentList.Add("--probe-read");
            start.ArgumentList.Add(sentinel);
            using var process = Process.Start(start);
            if (process is null) return false;
            if (!process.WaitForExit(12000)) { process.Kill(); process.WaitForExit(); return false; }
            return process.ExitCode == 0 && File.Exists(sentinel)
                && new FileInfo(sentinel).Length == 32;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        { return false; }
        finally { try { File.Delete(sentinel); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
}
