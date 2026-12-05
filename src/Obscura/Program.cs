using System.Runtime.InteropServices;

namespace Obscura;

internal static partial class Program
{
    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBox(nint hwnd, string message, string caption, uint type);

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 2 && args[0] == "--probe-read") return IsolationGuard.ProbeRead(args[1]);
            if (args.Length > 0 && args[0] is "--help" or "-h")
            {
                Notice("Obscura: clique para iniciar o Tor via Sandboxie Plus.\n--diagnose <arquivo.txt>: gravar relatório local.\n--help: ajuda.");
                return 0;
            }
            bool diagnostics = args.Length == 2 && args[0] == "--diagnose";
            if (args.Length != 0 && !diagnostics) { Notice("Argumentos inválidos. Use --help."); return 2; }
            using var instance = new Mutex(true, "Local\\ObscuraLauncher", out bool first);
            if (!first) { Notice("Obscura já está iniciando."); return 2; }
            string config = Path.Combine(AppContext.BaseDirectory, "obscura.conf");
            if (!File.Exists(config)) { Notice("Configuração ausente. Consulte README.md e obscura.conf.example."); return 2; }
            Settings settings = Settings.Load(config);
            Report report = Guards.Inspect(settings);
            if (diagnostics)
            {
                File.WriteAllText(args[1], report.Render() + Environment.NewLine);
                Notice("Diagnóstico salvo no arquivo informado.");
                return report.CanLaunch ? 0 : 1;
            }
            if (!report.CanLaunch) { Notice(report.Render()); return 1; }
            if (RuntimeMonitor.TorAlreadyRunning(settings.TorExe) is not false)
            { Notice("Tor Browser já está aberto ou não foi possível verificar instâncias existentes."); return 1; }
            // Recheck both inputs immediately before spawning to narrow the replacement window.
            if (!IntegrityCore.HashMatches(settings.TorExe, settings.TorSha256)
                || !IntegrityCore.HashMatches(settings.SandboxieStart, settings.SandboxieSha256))
                { Notice("Arquivos alterados durante a inicialização."); return 1; }
            string? failure = Guards.Launch(settings);
            if (failure is not null) { Notice(failure); return 1; }
            return 0;
        }
        catch (Exception ex)
        {
            Notice("Falha segura: " + ex.GetType().Name + ". " + ex.Message);
            return 1;
        }
    }

    private static void Notice(string text) => _ = MessageBox(0, text, "Obscura", 0x00000030);
}
