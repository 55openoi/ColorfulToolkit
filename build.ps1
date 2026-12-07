$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$appDir = Join-Path $root 'src\P16Toolkit.App'
$nativeDir = Join-Path $appDir 'Native'
$proj = Join-Path $appDir 'P16Toolkit.App.csproj'
$dist = Join-Path $root 'dist'

New-Item -ItemType Directory -Force -Path $nativeDir | Out-Null

# Auto-locate native OEM / PawnIO DLLs on contributor machines if absent
$dchuTarget = Join-Path $nativeDir 'InsydeDCHU.dll'
if (-not (Test-Path $dchuTarget)) {
    $dchuCandidates = @(
        "$env:ProgramFiles\P15 CONTROL\InsydeDCHU.dll",
        "${env:ProgramFiles(x86)}\ControlCenter\DCHU\InsydeDCHU.dll",
        "${env:ProgramFiles(x86)}\ControlCenter\AppInstall\InsydeDCHU.dll",
        "${env:ProgramFiles(x86)}\ControlCenter\InsydeDCHU.dll"
    )
    $found = $dchuCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($found) { Copy-Item $found $dchuTarget -Force }
}

$pawnTarget = Join-Path $nativeDir 'PawnIOLib.dll'
if (-not (Test-Path $pawnTarget)) {
    $pawnSrc = "$env:ProgramFiles\PawnIO\PawnIOLib.dll"
    if (Test-Path $pawnSrc) { Copy-Item $pawnSrc $pawnTarget -Force }
}

Write-Host '=== Building ColorfulToolkit (Release / win-x64) ===' -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --no-self-contained -o $dist
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "`nBuild output ready at: $dist\ColorfulToolkit.exe" -ForegroundColor Green
