param(
    [string]$Version = '1.3.1'
)

$ErrorActionPreference = 'Stop'
$installerDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $installerDir
$appDir = Join-Path $root 'src\P16Toolkit.App'
$nativeDir = Join-Path $appDir 'Native'
$proj = Join-Path $appDir 'P16Toolkit.App.csproj'
$stageDir = Join-Path $installerDir 'stage'
$outDir = Join-Path $installerDir 'out'
$issPath = Join-Path $installerDir 'ColorfulToolkit.iss'
$licenseDir = Join-Path $installerDir 'licenses'

New-Item -ItemType Directory -Force -Path $nativeDir, $outDir, $licenseDir | Out-Null
if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

# Ensure native OEM / PawnIO DLLs exist if present on machine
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

$fnKeyDir = Join-Path $installerDir 'fnkey'
$fnKeyBundle = Join-Path $fnKeyDir 'FnKey.appxbundle'
if (-not (Test-Path $fnKeyBundle)) {
    $srcFnDir = "${env:ProgramFiles(x86)}\ControlCenter\AppInstall\FnKey"
    if (Test-Path (Join-Path $srcFnDir 'FnKey.appxbundle')) {
        New-Item -ItemType Directory -Force -Path $fnKeyDir | Out-Null
        Copy-Item (Join-Path $srcFnDir 'FnKey.appxbundle') $fnKeyDir -Force
        if (Test-Path (Join-Path $srcFnDir 'FnKey_License1.xml')) {
            Copy-Item (Join-Path $srcFnDir 'FnKey_License1.xml') $fnKeyDir -Force
        }
    }
}

Write-Host "=== Publishing ColorfulToolkit v$Version to staging folder ===" -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=false -o $stageDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Remove PDB debug symbols from installer payload
Get-ChildItem $stageDir -Filter '*.pdb' -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

# Ensure UTF-8 with BOM on Inno Setup script and localized licenses
$utf8Bom = [System.Text.UTF8Encoding]::new($true)
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$textFiles = @($issPath) + (Get-ChildItem $licenseDir -Filter '*.txt' | Select-Object -ExpandProperty FullName)
foreach ($tf in $textFiles) {
    $content = [System.IO.File]::ReadAllText($tf, $utf8NoBom)
    [System.IO.File]::WriteAllText($tf, $content, $utf8Bom)
}

$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 7\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if (-not $iscc) {
    throw 'Inno Setup compiler (ISCC.exe) not found. Please install Inno Setup 6 or 7.'
}

Write-Host "=== Compiling lightweight online installer via $iscc ===" -ForegroundColor Cyan
& $iscc "/DAppVersion=$Version" $issPath
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$setupExe = Join-Path $outDir "ColorfulToolkit-v$Version-Setup.exe"
Write-Host "`nInstaller ready: $setupExe" -ForegroundColor Green
Get-Item $setupExe | Select-Object Name, Length, FullName
