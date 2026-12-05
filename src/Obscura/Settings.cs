namespace Obscura;

internal sealed record Settings(string TorExe, string TorSha256, string SandboxieStart, string SandboxieSha256, string SandboxName)
{
    public static Settings Load(string file)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string raw in File.ReadAllLines(file))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            int pos = line.IndexOf('=');
            if (pos < 1 || !values.TryAdd(line[..pos].Trim(), line[(pos + 1)..].Trim()))
                throw new InvalidDataException("Configuração inválida ou chave duplicada.");
        }
        string get(string key) => values.TryGetValue(key, out string? value) ? value : "";
        var result = new Settings(get("TorExe"), get("TorSha256"), get("SandboxieStart"), get("SandboxieSha256"), get("SandboxName"));
        if (!Path.IsPathFullyQualified(result.TorExe) || !Path.IsPathFullyQualified(result.SandboxieStart)
            || result.SandboxName.Length is < 1 or > 32
            || !result.SandboxName.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
            || result.TorSha256.Length != 64 || !result.TorSha256.All(Uri.IsHexDigit)
            || result.SandboxieSha256.Length != 64 || !result.SandboxieSha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("Use caminhos absolutos, SHA-256 de 64 dígitos e nome de caixa alfanumérico.");
        return result;
    }
}
