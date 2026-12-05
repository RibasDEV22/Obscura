# Obscura

**Isolated by design. Private by default.**

Obscura is an experimental, open-source Windows launcher for a minimal Linux browsing workspace. Its goal is to reduce exposure of personal files and support independently maintained, privacy-focused browser tools.

> **Foundation v0.3.0 is an early prototype, not a hardened or anonymous browsing product. Do not use it for sensitive research.**

The application icon is embedded in the Windows executable and uses the original eclipse brand mark.

## Scope

- Windows launcher written in C# / WPF on .NET 10 LTS.
- QEMU virtualization using Windows Hypervisor Platform (WHPX), currently in offline test mode.
- User-provided Debian installation media and a dedicated virtual disk. See [Guest OS setup](docs/GUEST-OS.md).
- Browser integration is not included in this prototype.
- No automatic anonymous identity creation, credential handling, or promises of untraceability.

## Build

On Windows with the .NET 10 SDK installed:

```powershell
dotnet build src/Obscura.Launcher/Obscura.Launcher.csproj -c Release
```

See [docs/SETUP.md](docs/SETUP.md) before running. This revision does not bundle QEMU, Debian or Tor Browser.

## Security notice

A VM does not protect against server-side logging, account identification, host malware, vulnerabilities in virtualization software, or leaked data explicitly submitted to websites. Obscura is not independently audited. Security and privacy claims must be supported by reproducible tests.

Licensed under GPL-3.0; bundled third-party software, if introduced, retains its own licenses.
