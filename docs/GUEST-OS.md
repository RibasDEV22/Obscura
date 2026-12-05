# Guest OS Foundation

This milestone is an offline Debian installer prototype, not a browser product.

## Prepare
1. Obtain an official Debian stable amd64 DVD installation image from https://www.debian.org/distrib/. Use a DVD rather than the small network installer for offline setup.
2. Independently authenticate the signed checksum manifest following https://www.debian.org/CD/verify. The script compares an expected SHA-512 digest; it does not authenticate signatures itself.
3. Obtain trusted QEMU Windows binaries with WHPX and SDL support. Place the complete required runtime distribution in the launcher's runtime directory, including qemu-img.exe.
4. Run scripts/Prepare-Guest.ps1 from the repository using PowerShell. Supply the published launcher directory, ISO path and independently verified SHA-512 checksum. The script refuses existing destination files and creates a dynamically allocated 8 GiB guest disk.
5. Open Obscura and select Install Debian. Use the normal Debian installer and its standard installation options. Select only the virtual disk; no host disk or shared folders are configured. Choose a minimal package selection, then shut down or allow the installer to exit. Start Linux for subsequent boots. A lightweight graphical environment is a later milestone.

## Test criteria
- Incorrect checksum is rejected before any guest files are created.
- Existing guest files are not overwritten by preparation.
- Missing/invalid QCOW2 header disables launch.
- Installer mode requires an ISO.
- Installation and ordinary disk boot work without networking.
- Confirm the guest cannot see host drives in a real Windows test.
- Verify guest updates before enabling any future online use.

## Limitations
The script assumes a trusted local runtime and directory. Disk-header detection is not full integrity verification; the guest disk is persistent. Installation and hardware compatibility still need manual testing. There is no bundled Debian image, graphical desktop configuration, browser integration, or audited isolation. Offline media may contain outdated packages; do not use this guest for sensitive browsing.
