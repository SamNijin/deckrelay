# One monorepo build entry point; requires the V1.0 projects to be implemented.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$mobile = Join-Path $root "mobile_app"
$desktop = Join-Path $root "desktop_companion"
$solution = Join-Path $desktop "DeckRelay.sln"

function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command $($Arguments -join ' ') failed (exit $LASTEXITCODE)."
    }
}

if ($env:OS -ne "Windows_NT") {
    throw "The combined build requires Windows for the WPF companion. Use individual Flutter/core checks on other platforms."
}
if (!(Test-Path (Join-Path $mobile "pubspec.yaml")) -or !(Test-Path $solution)) {
    throw "Both project scaffolds must be initialized and implemented in mobile_app/ and desktop_companion/ first. See README.md."
}
foreach ($required in @("flutter", "dotnet")) {
    if (!(Get-Command $required -ErrorAction SilentlyContinue)) {
        throw "Required tool '$required' is not installed or on PATH."
    }
}

Push-Location $mobile
try {
    Invoke-Checked "flutter" @("pub", "get")
    Invoke-Checked "flutter" @("analyze")
    Invoke-Checked "flutter" @("test")
    Invoke-Checked "flutter" @("build", "apk", "--release")
} finally {
    Pop-Location
}

Push-Location $desktop
try {
    Invoke-Checked "dotnet" @("restore", $solution)
    Invoke-Checked "dotnet" @("build", $solution, "-c", "Release", "--no-restore")
    Invoke-Checked "dotnet" @("test", $solution, "-c", "Release", "--no-build")
} finally {
    Pop-Location
}
Write-Host "Both application build/test steps succeeded. Real PowerPoint/LAN acceptance is separate."
