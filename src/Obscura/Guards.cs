using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;

namespace Obscura;

internal static class Guards
{
    public static Report Inspect(Settings settings)
    {
        var report = new Report();
        CheckFile(report, "Tor Browser", settings.TorExe, settings.TorSha256, requireAuthenticode: false);
        CheckFile(report, "Sandboxie Plus", settings.SandboxieStart, settings.SandboxieSha256, requireAuthenticode: true);
        report.Add("Sandboxie service", WindowsProbe.IsServiceRunning("SbieSvc") ? CheckState.Pass : CheckState.Fail,
            "SbieSvc precisa estar ativo.");
        report.Add("Sandboxie driver", WindowsProbe.IsServiceRunning("SbieDrv") ? CheckState.Pass : CheckState.Fail,
            "SbieDrv precisa estar ativo.");
        bool safeToProbe = report.Checks.All(x => x.State == CheckState.Pass);
        report.Add("Arquivos pessoais", safeToProbe && IsolationGuard.Probe(settings) ? CheckState.Pass : CheckState.Fail,
            "A caixa deve negar leitura de um arquivo temporário em Documentos; erro ou leitura permitida bloqueia a abertura.");
        AddProbe(report, "Defender", "try {$x=Get-MpComputerStatus -ErrorAction Stop; if($x.AMServiceEnabled -and $x.AntivirusEnabled -and $x.RealTimeProtectionEnabled){'PASS'}else{'FAIL'}} catch {exit 2}");
        AddProbe(report, "Firewall", "try {$x=@(Get-NetFirewallProfile -ErrorAction Stop); if($x.Count -eq 3 -and @($x | Where-Object { -not $_.Enabled }).Count -eq 0){'PASS'}else{'FAIL'}} catch {exit 2}");
        report.Add("Exploit Protection", CheckState.Warning,
            "A política por processo não é validada por esta versão; confira em Segurança do Windows.");
        try
        {
            using var id = WindowsIdentity.GetCurrent();
            report.Add("Privilégios", new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator) ? CheckState.Warning : CheckState.Pass,
                "O Obscura não solicita elevação; execute como usuário padrão.");
        }
        catch (Exception) { report.Add("Privilégios", CheckState.Unknown, "Não foi possível ler o token do processo."); }
        CheckOptional(report, "Proton VPN", settings.ProtonVpnExe, settings.ProtonVpnSha256,
            "Assinatura e arquivo conferidos; conexão, Kill Switch e túnel não verificados.");
        CheckOptional(report, "GnuPG", settings.GpgExe, settings.GpgSha256,
            "Assinatura e arquivo conferidos; verificação da assinatura do pacote Tor permanece manual.");
        return report;
    }

    private static void CheckOptional(Report report, string name, string file, string hash, string detail)
    {
        if (file.Length == 0) { report.Add(name, CheckState.Warning, "Componente opcional não configurado."); return; }
        CheckFile(report, name, file, hash, requireAuthenticode: true);
        if (report.Checks[^1].State == CheckState.Pass)
        {
            // A valid local executable says nothing about the user's VPN connection or package signature.
            report.Add(name + " estado", CheckState.Warning, detail);
        }
    }

    private static void CheckFile(Report report, string label, string file, string hash, bool requireAuthenticode)
    {
        try
        {
            if (!File.Exists(file)) { report.Add(label, CheckState.Fail, "Executável ausente."); return; }
            if (!IntegrityCore.HashMatches(file, hash)) { report.Add(label, CheckState.Fail, "Hash SHA-256 diferente da referência configurada."); return; }
            if (requireAuthenticode && !IntegrityCore.IsAuthenticodeTrusted(file))
            {
                report.Add(label, CheckState.Fail, "Assinatura Authenticode inválida ou não verificável."); return;
            }
            report.Add(label, CheckState.Pass, "Hash confirmado" + (requireAuthenticode ? " e assinatura válida." : "; procedência do pacote deve ser verificada manualmente."));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or FormatException)
        { report.Add(label, CheckState.Unknown, "Não foi possível verificar o executável: " + ex.GetType().Name); }
    }

    private static void AddProbe(Report report, string name, string script)
    {
        try
        {
            bool? enabled = WindowsProbe.RunFixedPowerShell(script);
            report.Add(name, enabled switch { true => CheckState.Pass, false => CheckState.Fail, _ => CheckState.Unknown },
                enabled switch { true => "Proteção ativa.", false => "Proteção desativada.", _ => "Não foi possível consultar a proteção." });
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        { report.Add(name, CheckState.Unknown, "Consulta indisponível: " + ex.GetType().Name); }
    }

    public static string? Launch(Settings settings)
    {
        // The native Sandboxie launcher performs the actual sandboxed start; do not launch Tor directly.
        var start = new ProcessStartInfo(settings.SandboxieStart) { UseShellExecute = false, CreateNoWindow = true };
        start.ArgumentList.Add("/box:" + settings.SandboxName);
        start.ArgumentList.Add(settings.TorExe);
        using var process = Process.Start(start);
        if (process is null) return "Sandboxie não iniciou.";
        if (!process.WaitForExit(15000)) return "Sandboxie Start.exe não confirmou a inicialização a tempo.";
        return process.ExitCode == 0 ? null : $"Sandboxie retornou erro {process.ExitCode}.";
    }
}
