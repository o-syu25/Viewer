# Viewer - build a signed MSIX package for sideloading.
#
# Usage (from the repository root):
#   powershell -ExecutionPolicy Bypass -File tools\build-package.ps1
#
# What it does:
#   1. Creates a self-signed signing certificate (CN=o-syu) if none exists.
#      The subject must match the Publisher in Viewer\Package.appxmanifest.
#   2. Exports the public certificate (Viewer.cer) so the target PC can trust it.
#   3. Builds and signs the MSIX package (Release / win-x64).
# Output: artifacts folder. See docs (install guide) for how to install.
#
# NOTE: This file is intentionally ASCII-only. Windows PowerShell 5.1 reads
# BOM-less files as ANSI, which corrupts non-ASCII text and breaks parsing.
#
# The build step checks $LASTEXITCODE explicitly: $ErrorActionPreference
# 'Stop' does not stop the script when an external command such as dotnet
# exits with a non-zero code, so without the check a failed build would
# still print a success message.

$ErrorActionPreference = 'Stop'

$repoRoot  = Split-Path -Parent $PSScriptRoot
$project   = Join-Path $repoRoot 'Viewer\Viewer.csproj'
$artifacts = Join-Path $repoRoot 'artifacts'
New-Item -ItemType Directory -Force $artifacts | Out-Null

# --- 1. Signing certificate ---
$subject = 'CN=o-syu'
$cert = Get-ChildItem Cert:\CurrentUser\My |
    Where-Object { $_.Subject -eq $subject } |
    Select-Object -First 1

if (-not $cert) {
    Write-Host 'Creating a self-signed signing certificate...'
    $cert = New-SelfSignedCertificate -Type Custom -Subject $subject `
        -KeyUsage DigitalSignature -FriendlyName 'Viewer Sideload Signing' `
        -CertStoreLocation 'Cert:\CurrentUser\My' `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
}
Write-Host "Certificate thumbprint: $($cert.Thumbprint)"

# --- 2. Export the public certificate (to trust on the target PC) ---
Export-Certificate -Cert $cert -FilePath (Join-Path $artifacts 'Viewer.cer') | Out-Null

# --- 3. Build and sign the MSIX package ---
dotnet publish $project -c Release -r win-x64 `
    -p:GenerateAppxPackageOnBuild=true `
    -p:AppxPackageSigningEnabled=true `
    -p:PackageCertificateThumbprint=$($cert.Thumbprint) `
    -p:AppxPackageDir="$artifacts\"

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed (exit code: $LASTEXITCODE). No .msix was written to artifacts."
}

# artifacts keeps the packages of older versions too (and the runtime packages under Dependencies),
# so report the package body that was written last, not the first one in name order
$package = Get-ChildItem $artifacts -Recurse -Filter 'Viewer_*_x64.msix*' |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1
if (-not $package) {
    throw 'dotnet publish finished, but no .msix / .msixbundle was found in artifacts.'
}

Write-Host ''
Write-Host "Done: $($package.Name) and Viewer.cer are in $artifacts"
Write-Host 'See the install guide in the docs folder for the install steps.'
