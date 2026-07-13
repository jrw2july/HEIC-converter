[CmdletBinding()]
param(
    [string]$SettingsPath = ".\windows\store\StoreSettings.psd1",
    [string]$PackageIdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName = "559 Solutions",
    [ValidatePattern('^\d{1,5}\.\d{1,5}\.\d{1,5}\.\d{1,5}$')]
    [string]$Version = "2026.7.10.0",
    [string]$MakeAppxPath,
    [switch]$PrepareOnly,
    [switch]$SkipDesktopBuild
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$workspaceRoot = (Resolve-Path $root).Path
$settingsFile = if ([IO.Path]::IsPathRooted($SettingsPath)) { $SettingsPath } else { Join-Path $root $SettingsPath }

if (Test-Path -LiteralPath $settingsFile) {
    $settings = Import-PowerShellDataFile -LiteralPath $settingsFile
    if (-not $PackageIdentityName) { $PackageIdentityName = $settings.PackageIdentityName }
    if (-not $Publisher) { $Publisher = $settings.Publisher }
    if ($settings.PublisherDisplayName -and $PublisherDisplayName -eq "559 Solutions") { $PublisherDisplayName = $settings.PublisherDisplayName }
    if ($settings.Version -and $Version -eq "2026.7.10.0") { $Version = $settings.Version }
}

if (-not $PackageIdentityName -or $PackageIdentityName -like "Replace.*") {
    throw "Set PackageIdentityName to the exact Package/Identity/Name value from Partner Center."
}
if (-not $Publisher -or $Publisher -like "*ReplaceWith*") {
    throw "Set Publisher to the exact Package/Identity/Publisher value from Partner Center."
}

function Remove-WorkspaceDirectory([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $resolved = (Resolve-Path -LiteralPath $Path).Path
    if (-not $resolved.StartsWith($workspaceRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove path outside workspace: $resolved"
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}

function New-StoreAsset(
    [string]$SourcePath,
    [string]$DestinationPath,
    [int]$Width,
    [int]$Height
) {
    $source = [Drawing.Image]::FromFile($SourcePath)
    try {
        $bitmap = New-Object Drawing.Bitmap($Width, $Height, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $graphics = [Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.Clear([Drawing.Color]::Transparent)
                $graphics.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
                $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality

                $availableWidth = [Math]::Max(1, [int]($Width * 0.9))
                $availableHeight = [Math]::Max(1, [int]($Height * 0.9))
                $scale = [Math]::Min($availableWidth / $source.Width, $availableHeight / $source.Height)
                $drawWidth = [Math]::Max(1, [int]($source.Width * $scale))
                $drawHeight = [Math]::Max(1, [int]($source.Height * $scale))
                $x = [int](($Width - $drawWidth) / 2)
                $y = [int](($Height - $drawHeight) / 2)
                $graphics.DrawImage($source, $x, $y, $drawWidth, $drawHeight)
            } finally {
                $graphics.Dispose()
            }
            $bitmap.Save($DestinationPath, [Drawing.Imaging.ImageFormat]::Png)
        } finally {
            $bitmap.Dispose()
        }
    } finally {
        $source.Dispose()
    }
}

function Find-MakeAppx {
    if ($MakeAppxPath) {
        if (-not (Test-Path -LiteralPath $MakeAppxPath)) { throw "MakeAppx.exe was not found at $MakeAppxPath" }
        return (Resolve-Path -LiteralPath $MakeAppxPath).Path
    }

    $command = Get-Command MakeAppx.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }

    $sdkRoot = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\bin"
    if (Test-Path -LiteralPath $sdkRoot) {
        $candidate = Get-ChildItem -LiteralPath $sdkRoot -Recurse -Filter MakeAppx.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.DirectoryName -match '\\x64$' } |
            Sort-Object FullName -Descending |
            Select-Object -First 1
        if ($candidate) { return $candidate.FullName }
    }

    $certKitPath = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\App Certification Kit\MakeAppx.exe"
    if (Test-Path -LiteralPath $certKitPath) { return $certKitPath }
    return $null
}

if (-not $SkipDesktopBuild) {
    & (Join-Path $root "build_windows.ps1")
}

$desktopApp = Join-Path $root "dist\HEIC Converter"
if (-not (Test-Path -LiteralPath (Join-Path $desktopApp "HEIC Converter.exe"))) {
    throw "The desktop build was not found. Run build_windows.ps1 or omit -SkipDesktopBuild."
}
if (-not (Test-Path -LiteralPath (Join-Path $desktopApp "libheif\heif-convert.exe"))) {
    throw "The desktop build is missing libheif\heif-convert.exe. Run build_windows.ps1 before packaging."
}

Add-Type -AssemblyName System.Drawing

$stage = Join-Path $root "build\msix"
Remove-WorkspaceDirectory $stage
New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item -Path (Join-Path $desktopApp "*") -Destination $stage -Recurse -Force

$assets = Join-Path $stage "Assets"
New-Item -ItemType Directory -Force -Path $assets | Out-Null
$sourceLogo = Join-Path $root "HEIC-Converter-icon-512.png"
New-StoreAsset $sourceLogo (Join-Path $assets "StoreLogo.png") 50 50
New-StoreAsset $sourceLogo (Join-Path $assets "Square44x44Logo.png") 44 44
New-StoreAsset $sourceLogo (Join-Path $assets "Square150x150Logo.png") 150 150
New-StoreAsset $sourceLogo (Join-Path $assets "Wide310x150Logo.png") 310 150
New-StoreAsset $sourceLogo (Join-Path $assets "Square310x310Logo.png") 310 310

$manifestTemplate = Join-Path $root "windows\store\AppxManifest.template.xml"
$manifestPath = Join-Path $stage "AppxManifest.xml"
Copy-Item -LiteralPath $manifestTemplate -Destination $manifestPath -Force
[xml]$manifest = Get-Content -LiteralPath $manifestPath -Raw
$namespace = New-Object Xml.XmlNamespaceManager($manifest.NameTable)
$namespace.AddNamespace("f", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
$identity = $manifest.SelectSingleNode("/f:Package/f:Identity", $namespace)
$identity.SetAttribute("Name", $PackageIdentityName)
$identity.SetAttribute("Publisher", $Publisher)
$identity.SetAttribute("Version", $Version)
$publisherName = $manifest.SelectSingleNode("/f:Package/f:Properties/f:PublisherDisplayName", $namespace)
$publisherName.InnerText = $PublisherDisplayName
$manifest.Save($manifestPath)

Write-Host "Prepared MSIX content at $stage"
if ($PrepareOnly) {
    Write-Host "Preparation complete. MakeAppx was not invoked."
    exit 0
}

$makeAppx = Find-MakeAppx
if (-not $makeAppx) {
    throw "MakeAppx.exe was not found. Install the Windows 10/11 SDK or run with -PrepareOnly."
}

$releaseDir = Join-Path $root "release"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
$packagePath = Join-Path $releaseDir ("HEIC-Converter-{0}-x64.msix" -f $Version)
if (Test-Path -LiteralPath $packagePath) { Remove-Item -LiteralPath $packagePath -Force }

& $makeAppx pack /d $stage /p $packagePath /o /h SHA256
if ($LASTEXITCODE -ne 0) { throw "MakeAppx failed with exit code $LASTEXITCODE." }
Write-Host "Built $packagePath"
