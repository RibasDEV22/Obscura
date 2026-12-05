namespace Obscura;

internal enum CheckState { Pass, Warning, Fail, Unknown }

internal sealed record Check(string Name, CheckState State, string Detail);

internal sealed class Report
{
    private readonly List<Check> _checks = [];
    public IReadOnlyList<Check> Checks => _checks;
    public bool CanLaunch => _checks.All(x => x.State is CheckState.Pass or CheckState.Warning)
        && _checks.Any(x => x.Name == "Tor Browser" && x.State == CheckState.Pass)
        && _checks.Any(x => x.Name == "Sandboxie Plus" && x.State == CheckState.Pass)
        && _checks.Any(x => x.Name == "Sandboxie service" && x.State == CheckState.Pass)
        && _checks.Any(x => x.Name == "Sandboxie driver" && x.State == CheckState.Pass)
        && _checks.Any(x => x.Name == "Arquivos pessoais" && x.State == CheckState.Pass)
        && _checks.Any(x => x.Name == "Defender" && x.State == CheckState.Pass)
        && _checks.Any(x => x.Name == "Firewall" && x.State == CheckState.Pass);
    public void Add(string name, CheckState state, string detail) => _checks.Add(new(name, state, detail));
    public string Render() => string.Join(Environment.NewLine, _checks.Select(c => $"[{c.State}] {c.Name}: {c.Detail}"))
        + Environment.NewLine + (CanLaunch ? "Inicialização permitida." : "Inicialização bloqueada: verifique os itens acima.");
}
