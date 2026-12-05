# Foundation v0.1 — setup and limitations

## Host requirements
- Windows x64 with hardware virtualization available.
- Windows Hypervisor Platform enabled using Windows Features.
- .NET 10 SDK for compiling.
- A trusted QEMU build that supports WHPX.
- A Debian installation created by the user.

## Expected local paths

Next to `Obscura.exe`:

```text
runtime/qemu-system-x86_64.exe
guest/debian.qcow2
```

This proof-of-concept does **not** install QEMU or Debian. QEMU often needs DLLs and data files alongside its executable; the loader must be packaged properly before release.

Build Debian using an official installer in a separate controlled setup procedure. Keep it patched. The launcher intentionally does not run privileged installers or download opaque binaries.

## Current prototype behavior

- Detects expected files and attempts to check WHPX availability.
- Starts QEMU with 2 vCPU and 2 GiB RAM using user-mode networking.
- Does not configure Tor Browser or force network traffic through Tor.
- Does not use temporary overlays or wipe cookies/session data.
- Does not implement graceful shutdown, snapshots, encrypted guest storage, or a network kill switch.
- Does not disable sharing or clipboard integration beyond the absence of those options in the current QEMU command line.
- Exiting the launcher leaves the VM running until it is shut down from Debian.

**Do not treat this version as a privacy or anonymity tool.**

## Next milestone

Add a guest image creation procedure, robust QMP shutdown, runtime prerequisite detection, an ephemeral qcow2 overlay, and security tests. Use the Tor Browser distributed by the Tor Project, retaining its built-in protections and update mechanism.
