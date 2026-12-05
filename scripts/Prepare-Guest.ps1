# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$LauncherDirectory,
    [Parameter(Mandatory)][string]$IsoPath,
    [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{128}$')][string]$ExpectedSha512
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $LauncherDirectory).Path
$iso = (Resolve-Path -LiteralPath $IsoPath).Path
$qemuImg = Join-Path $root 'runtime/qemu-img.exe'
$guest = Join-Path $root 'guest'
$disk = Join-Path $guest 'debian.qcow2'
$destination = Join-Path $guest 'debian.iso'
if (-not (Test-Path -LiteralPath $qemuImg -PathType Leaf)) { throw 'Trusted qemu-img.exe is required.' }
if ((Test-Path -LiteralPath $disk) -or (Test-Path -LiteralPath $destination)) { throw 'Guest files already exist. No files were overwritten.' }
if ((Get-FileHash -LiteralPath $iso -Algorithm SHA512).Hash -ne $ExpectedSha512) { throw 'ISO checksum mismatch.' }
New-Item -ItemType Directory -Path $guest -Force | Out-Null
Copy-Item -LiteralPath $iso -Destination $destination -ErrorAction Stop
if ((Get-FileHash -LiteralPath $destination -Algorithm SHA512).Hash -ne $ExpectedSha512) { throw 'Copied ISO checksum mismatch. Inspect guest folder.' }
& $qemuImg create -f qcow2 $disk 8G
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $disk -PathType Leaf)) { throw 'Disk creation failed. Inspect guest folder before retrying.' }
Write-Host 'Prepared Debian installation media and an 8 GiB virtual disk. Start Obscura and select Install Debian.'
