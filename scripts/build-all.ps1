# Checks and packages both applications on Windows. Output goes to artifacts/, which Git ignores.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$mobile = Join-Path $root "mobile_app"
$desktop = Join-Path $root "desktop_companion"
$artifacts = Join-Path $root "artifacts"

function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command $($Arguments -join ' ') failed (exit $LASTEXITCODE)."
    }
}

if ($env:OS -ne "Windows_NT") {
    throw "This script packages the Windows companion. On other platforms, use the commands in the two service READMEs."
}
foreach ($required in @("flutter", "dart", "dotnet")) {
    if (!(Get-Command $required -ErrorAction SilentlyContinue)) {
        throw "Required tool '$required' is not installed or on PATH."
    }
}

if (Test-Path $artifacts) { Remove-Item -Recurse -Force $artifacts }
New-Item -ItemType Directory $artifacts | Out-Null
$devHost = Join-Path $artifacts "devhost"
$package = Join-Path $artifacts "desktop"

Push-Location $desktop
try {
    Invoke-Checked "dotnet" @("restore", "DeckRelay.sln", "--locked-mode")
    Invoke-Checked "dotnet" @("format", "DeckRelay.sln", "--verify-no-changes", "--no-restore")
    Invoke-Checked "dotnet" @("build", "DeckRelay.sln", "-c", "Release", "--no-restore")
    Invoke-Checked "dotnet" @("test", "DeckRelay.sln", "-c", "Release", "--no-build")
    Invoke-Checked "dotnet" @("build", "src/DeckRelay.DevHost", "-c", "Release", "-o", $devHost)
    Invoke-Checked "dotnet" @("publish", "src/DeckRelay.Desktop", "-c", "Release", "-r", "win-x64", "--self-contained", "-o", $package)
} finally {
    Pop-Location
}

$previousDevHost = $env:DECKRELAY_DEV_HOST
Push-Location $mobile
try {
    # Includes the end-to-end tests against the host built above.
    $env:DECKRELAY_DEV_HOST = Join-Path $devHost "DeckRelay.DevHost.dll"
    Invoke-Checked "flutter" @("pub", "get", "--enforce-lockfile")
    Invoke-Checked "dart" @("format", "--output=none", "--set-exit-if-changed", "lib", "test")
    Invoke-Checked "flutter" @("analyze")
    Invoke-Checked "flutter" @("test")
    Invoke-Checked "flutter" @("build", "apk", "--release")
} finally {
    $env:DECKRELAY_DEV_HOST = $previousDevHost
    Pop-Location
}

$apk = Join-Path $artifacts "DeckRelay.apk"
$zip = Join-Path $artifacts "DeckRelay-win-x64.zip"
Copy-Item (Join-Path $mobile "build/app/outputs/flutter-apk/app-release.apk") $apk
Compress-Archive -Path (Join-Path $package "*") -DestinationPath $zip
Get-FileHash -Algorithm SHA256 $apk, $zip |
    ForEach-Object { "$($_.Hash.ToLowerInvariant())  $(Split-Path -Leaf $_.Path)" } |
    Set-Content -Encoding ascii (Join-Path $artifacts "SHA256SUMS")

Write-Host "Both applications passed their checks. Packages and checksums are in $artifacts."
Write-Host "The Windows package is unsigned. Without android/key.properties the APK has a debug signature."
Write-Host "PowerPoint and phone acceptance is separate: docs/development/MANUAL_ACCEPTANCE.md"
