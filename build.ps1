param(
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version 2.0

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceRoot = Join-Path $projectRoot "src"
$testRoot = Join-Path $projectRoot "tests"
$binRoot = Join-Path $projectRoot "bin"
$assetRoot = Join-Path $projectRoot "assets"
$distRoot = Join-Path $projectRoot "dist"
$releaseRoot = Join-Path $projectRoot "releases"

$compilerCandidates = @(
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$compiler = $compilerCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) {
    throw "Windows .NET Framework C# compiler was not found."
}

New-Item -ItemType Directory -Force -Path $binRoot, $assetRoot, $distRoot, $releaseRoot | Out-Null

function New-NowzIcon {
    param([string]$Path)

    Add-Type -AssemblyName System.Drawing
    if (-not ("NowzBuildNative" -as [type])) {
        $nativeSource = @'
using System;
using System.Runtime.InteropServices;
public static class NowzBuildNative {
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr handle);
}
'@
        Add-Type -TypeDefinition $nativeSource
    }

    $bitmap = New-Object System.Drawing.Bitmap 64, 64
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $background = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(48, 102, 246))
    $foreground = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $font = New-Object System.Drawing.Font -ArgumentList @("Segoe UI", [single]36, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $graphics.FillEllipse($background, 2, 2, 60, 60)
    $rectangle = New-Object System.Drawing.RectangleF -ArgumentList @([single]0, [single]-2, [single]64, [single]64)
    $graphics.DrawString("N", $font, $foreground, $rectangle, $format)

    $handle = $bitmap.GetHicon()
    $icon = [System.Drawing.Icon]::FromHandle($handle)
    $stream = [System.IO.File]::Create($Path)
    try { $icon.Save($stream) }
    finally {
        $stream.Dispose()
        $icon.Dispose()
        [NowzBuildNative]::DestroyIcon($handle) | Out-Null
        $format.Dispose()
        $font.Dispose()
        $foreground.Dispose()
        $background.Dispose()
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

$iconPath = Join-Path $assetRoot "Nowz.ico"
New-NowzIcon -Path $iconPath

$references = @(
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Runtime.Serialization.dll"
)
$sources = @(Get-ChildItem -LiteralPath $sourceRoot -Filter "*.cs" | Select-Object -ExpandProperty FullName)
$appPath = Join-Path $binRoot "Nowz.exe"

& $compiler /nologo /target:winexe /optimize+ /platform:anycpu "/out:$appPath" "/win32icon:$iconPath" "/win32manifest:$(Join-Path $projectRoot 'app.manifest')" $references $sources
if ($LASTEXITCODE -ne 0) { throw "Nowz compilation failed." }

if (-not $SkipTests) {
    $testPath = Join-Path $binRoot "Nowz.SmokeTests.exe"
    $testSources = @(Get-ChildItem -LiteralPath $testRoot -Filter "*.cs" | Select-Object -ExpandProperty FullName)
    & $compiler /nologo /target:exe /platform:anycpu /main:Nowz.Tests.SmokeTests "/out:$testPath" "/win32manifest:$(Join-Path $projectRoot 'app.manifest')" $references $sources $testSources
    if ($LASTEXITCODE -ne 0) { throw "Smoke test compilation failed." }
    & $testPath
    if ($LASTEXITCODE -ne 0) { throw "Nowz smoke tests failed." }

    $layoutTestPath = Join-Path $binRoot "Nowz.DpiLayoutTests.exe"
    & $compiler /nologo /target:exe /platform:anycpu /main:Nowz.Tests.SmokeTests "/out:$layoutTestPath" $references $sources $testSources
    if ($LASTEXITCODE -ne 0) { throw "DPI layout test compilation failed." }
    & $layoutTestPath --layout-variants
    if ($LASTEXITCODE -ne 0) { throw "Nowz DPI layout tests failed." }
}

Copy-Item -LiteralPath $appPath -Destination (Join-Path $distRoot "Nowz.exe") -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "README.md") -Destination (Join-Path $distRoot "README.md") -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "LICENSE") -Destination (Join-Path $distRoot "LICENSE") -Force
$appHash = (Get-FileHash -LiteralPath (Join-Path $distRoot "Nowz.exe") -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText((Join-Path $distRoot "SHA256SUMS.txt"), $appHash + "  Nowz.exe`r`n", [System.Text.Encoding]::ASCII)

$archivePath = Join-Path $releaseRoot "Nowz-0.2.1-windows.zip"
Compress-Archive -LiteralPath (Join-Path $distRoot "Nowz.exe"), (Join-Path $distRoot "README.md"), (Join-Path $distRoot "LICENSE"), (Join-Path $distRoot "SHA256SUMS.txt") -DestinationPath $archivePath -Force

Write-Host ""
Write-Host "Build complete:" -ForegroundColor Green
Write-Host "  App:     $appPath"
Write-Host "  Dist:    $distRoot"
Write-Host "  Archive: $archivePath"
