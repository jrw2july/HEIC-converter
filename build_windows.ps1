$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$workspaceRoot = (Resolve-Path $root).Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$source = Join-Path $root "windows\HeicConverterWinForms.cs"
$icon = Join-Path $root "HEIC-Converter.ico"
$libheifBin = if ($env:LIBHEIF_BIN) {
    $env:LIBHEIF_BIN
} else {
    Join-Path $env:USERPROFILE ".cache\codex-runtimes\codex-primary-runtime\dependencies\native\libheif\libheif\bin"
}

if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "The .NET Framework C# compiler was not found."
}
if (-not (Test-Path $source)) {
    throw "Missing source file: $source"
}
if (-not (Test-Path $icon)) {
    throw "Missing icon file: $icon"
}
if (-not (Test-Path (Join-Path $libheifBin "heif-convert.exe"))) {
    throw "heif-convert.exe was not found. Set LIBHEIF_BIN to the folder containing heif-convert.exe."
}

$cleanupTargets = @("build", "dist", "release")
foreach ($target in $cleanupTargets) {
    $targetPath = Join-Path $root $target
    if (Test-Path $targetPath) {
        $resolved = (Resolve-Path $targetPath).Path
        if (-not $resolved.StartsWith($workspaceRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to remove path outside workspace: $resolved"
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}

$appDir = Join-Path $root "dist\HEIC Converter"
$libDir = Join-Path $appDir "libheif"
New-Item -ItemType Directory -Force -Path $libDir | Out-Null

& $csc `
    /nologo `
    /target:winexe `
    /win32icon:"$icon" `
    /out:"$(Join-Path $appDir 'HEIC Converter.exe')" `
    /reference:System.Windows.Forms.dll `
    /reference:System.Drawing.dll `
    $source

Copy-Item -Path (Join-Path $libheifBin "*") -Destination $libDir -Recurse -Force
Copy-Item -Path (Join-Path $root "windows\PACKAGE_README.txt") -Destination (Join-Path $appDir "README.txt") -Force
Copy-Item -Path (Join-Path $root "HEIC-Converter-icon-512.png") -Destination (Join-Path $appDir "HEIC-Converter-icon-512.png") -Force

$releaseDir = Join-Path $root "release"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
$zipPath = Join-Path $releaseDir "HEIC-Converter-Windows.zip"
Compress-Archive -Path (Join-Path $appDir "*") -DestinationPath $zipPath -Force
Write-Host "Built $zipPath"
