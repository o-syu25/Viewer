# Viewer の MSIX パッケージを作成するスクリプト
#
# 使い方 (リポジトリのルートで実行):
#   powershell -ExecutionPolicy Bypass -File tools\build-package.ps1
#
# やること:
#   1. 署名用の自己署名証明書 (CN=o-syu) が無ければ作成する
#      ※ Package.appxmanifest の Publisher と一致している必要がある
#   2. インストール先 PC で信頼するための公開証明書 Viewer.cer を書き出す
#   3. Release / win-x64 で MSIX パッケージをビルドして署名する
# 出力先: artifacts フォルダー
# インストール方法は docs/インストール.md を参照。

$ErrorActionPreference = 'Stop'

$repoRoot  = Split-Path -Parent $PSScriptRoot
$project   = Join-Path $repoRoot 'Viewer\Viewer.csproj'
$artifacts = Join-Path $repoRoot 'artifacts'
New-Item -ItemType Directory -Force $artifacts | Out-Null

# --- 1. 署名用証明書 ---
$subject = 'CN=o-syu'
$cert = Get-ChildItem Cert:\CurrentUser\My |
    Where-Object { $_.Subject -eq $subject } |
    Select-Object -First 1

if (-not $cert) {
    Write-Host '署名用証明書を作成します...'
    $cert = New-SelfSignedCertificate -Type Custom -Subject $subject `
        -KeyUsage DigitalSignature -FriendlyName 'Viewer Sideload Signing' `
        -CertStoreLocation 'Cert:\CurrentUser\My' `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
}
Write-Host "証明書の拇印: $($cert.Thumbprint)"

# --- 2. 公開証明書の書き出し (インストール先 PC で信頼するために使う) ---
Export-Certificate -Cert $cert -FilePath (Join-Path $artifacts 'Viewer.cer') | Out-Null

# --- 3. MSIX パッケージのビルドと署名 ---
dotnet publish $project -c Release -r win-x64 `
    -p:GenerateAppxPackageOnBuild=true `
    -p:AppxPackageSigningEnabled=true `
    -p:PackageCertificateThumbprint=$($cert.Thumbprint) `
    -p:AppxPackageDir="$artifacts\"

Write-Host ''
Write-Host "完了: $artifacts に .msix と Viewer.cer が出力されました。"
Write-Host 'インストール方法は docs/インストール.md を参照してください。'
