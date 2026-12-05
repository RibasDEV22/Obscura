using Obscura;
using System.Security.Cryptography;

int passed = 0;
void Assert(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    passed++;
}
string dir = Path.Combine(Path.GetTempPath(), "ObscuraTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    string bin = Path.Combine(dir, "tor.exe");
    File.WriteAllText(bin, "original");
    string digest = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(bin)));
    Assert(IntegrityCore.HashMatches(bin, digest), "Hash válido rejeitado.");
    File.WriteAllText(bin, "tampered");
    Assert(!IntegrityCore.HashMatches(bin, digest), "Modificação não detectada.");

    string config = Path.Combine(dir, "obscura.conf");
    File.WriteAllText(config, "TorExe=" + bin + "\nTorSha256=" + digest + "\nSandboxieStart=" + bin
        + "\nSandboxieSha256=" + digest + "\nSandboxName=Obscura\n");
    Assert(Settings.Load(config).SandboxName == "Obscura", "Configuração válida rejeitada.");
    File.AppendAllText(config, "SandboxName=other\n");
    try { _ = Settings.Load(config); throw new Exception("Chave duplicada aceita."); }
    catch (InvalidDataException) { passed++; }
    File.WriteAllText(config, "UnknownSecurityOption=true\n");
    try { _ = Settings.Load(config); throw new Exception("Chave desconhecida aceita."); }
    catch (InvalidDataException) { passed++; }

    var report = new Report();
    report.Add("Tor Browser", CheckState.Pass, "ok");
    report.Add("Sandboxie Plus", CheckState.Pass, "ok");
    report.Add("Sandboxie service", CheckState.Pass, "ok");
    report.Add("Sandboxie driver", CheckState.Pass, "ok");
    report.Add("Arquivos pessoais", CheckState.Pass, "ok");
    report.Add("Defender", CheckState.Pass, "ok");
    report.Add("Firewall", CheckState.Pass, "ok");
    Assert(report.CanLaunch, "Relatório válido bloqueado.");
    report.Add("Arquivos pessoais", CheckState.Fail, "readable");
    Assert(!report.CanLaunch, "Falha de isolamento ignorada.");
    Assert(IsolationGuard.ProbeRead(bin) == 17, "Sentinela legível não foi detectada.");
}
finally { Directory.Delete(dir, recursive: true); }
Console.WriteLine($"{passed} verificações passaram.");
