# Foundation v0.2 — offline VM test

## Host requirements
- Windows x64 with hardware virtualization available and Windows Hypervisor Platform enabled.
- .NET 10 SDK.
- A trusted QEMU distribution with WHPX and SDL support, including required DLLs and firmware.
- A user-created Debian guest disk obtained from official installation media.

Next to Obscura.exe:

```text
runtime/qemu-system-x86_64.exe
guest/debian.qcow2
```

Build: `dotnet build src/Obscura.Launcher/Obscura.Launcher.csproj -c Release`

This prototype performs a Windows hypervisor presence check, not a full validation of QEMU compatibility or binary integrity. It starts QEMU with networking disabled for local testing. The guest disk is persistent: back it up before testing. Shut down Debian from within the guest, then close the launcher.

No bundled browser, VPN, automatic installation, Tor routing, session disposal, or anonymity guarantees. Do not use for sensitive research. The absence of configured file shares is not proof of isolation.

## Validation checklist
- Build succeeds on a clean Windows runner.
- Missing executable, disk and hypervisor produce clear diagnostics.
- Invalid guest disk fails without crashing launcher.
- Guest starts and shuts down normally on a Windows test machine.
- Guest cannot access host files or network in offline test mode.
- Test all claims before enabling networking or distributing binaries.
