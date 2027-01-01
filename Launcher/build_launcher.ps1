$ErrorActionPreference = "Stop"
$launcherDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$coversDir = Join-Path $launcherDir "Covers"
New-Item -ItemType Directory -Force -Path $coversDir | Out-Null

# 1. Copy permanent stylized camp cover art for 65,340,285 Boars
$coverSrc = Join-Path (Split-Path -Parent $launcherDir) "Temp\UIReview\stylized_camp_hero_v2.png"
$coverDst = Join-Path $coversDir "65340285_boars.png"
if (Test-Path $coverSrc) {
    Copy-Item -Force $coverSrc $coverDst
}

# 2. Generate crisp custom stylized .ico icon (256x256 PNG embedded in ICO)
Add-Type -AssemblyName System.Drawing
$icoPath = Join-Path $launcherDir "launcher.ico"
$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

# Rounded obsidian badge
$gp = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 46; $pad = 12; $w = $size - 2 * $pad
$gp.AddArc($pad, $pad, $r, $r, 180, 90)
$gp.AddArc($pad + $w - $r, $pad, $r, $r, 270, 90)
$gp.AddArc($pad + $w - $r, $pad + $w - $r, $r, $r, 0, 90)
$gp.AddArc($pad, $pad + $w - $r, $r, $r, 90, 90)
$gp.CloseFigure()

$bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(0, 0)),
    (New-Object System.Drawing.Point($size, $size)),
    [System.Drawing.Color]::FromArgb(255, 38, 30, 22),
    [System.Drawing.Color]::FromArgb(255, 16, 17, 24))
$g.FillPath($bgBrush, $gp)

$borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 240, 194, 82), 10)
$g.DrawPath($borderPen, $gp)

# Bold golden Play emblem inside
$playPts = @(
    (New-Object System.Drawing.PointF(94, 68)),
    (New-Object System.Drawing.PointF(192, 128)),
    (New-Object System.Drawing.PointF(94, 188))
)
$goldBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(80, 60)),
    (New-Object System.Drawing.Point(190, 200)),
    [System.Drawing.Color]::FromArgb(255, 252, 214, 102),
    [System.Drawing.Color]::FromArgb(255, 212, 126, 32))
$g.FillPolygon($goldBrush, $playPts)
$g.Dispose()

$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $ms.ToArray()
$ms.Dispose()
$bmp.Dispose()

$fs = [System.IO.File]::Open($icoPath, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header (6 bytes)
$bw.Write([UInt16]0)     # reserved
$bw.Write([UInt16]1)     # type = ICO
$bw.Write([UInt16]1)     # count = 1
# ICONDIRENTRY (16 bytes)
$bw.Write([Byte]0)       # width 0 = 256
$bw.Write([Byte]0)       # height 0 = 256
$bw.Write([Byte]0)       # color count
$bw.Write([Byte]0)       # reserved
$bw.Write([UInt16]1)     # color planes
$bw.Write([UInt16]32)    # bpp
$bw.Write([UInt32]$pngBytes.Length)
$bw.Write([UInt32]22)    # offset = 6 + 16
$bw.Write($pngBytes)
$bw.Close()
$fs.Close()

# 3. Compile native 64-bit WPF Windows executable with csc.exe
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$srcFile = Join-Path $launcherDir "GameLauncher.cs"
$outExe = Join-Path $launcherDir "GameLauncher.exe"

& $csc /nologo /optimize+ /target:winexe "/win32icon:$icoPath" "/out:$outExe" `
    "/r:$wpfDir\PresentationFramework.dll" `
    "/r:$wpfDir\PresentationCore.dll" `
    "/r:$wpfDir\WindowsBase.dll" `
    "/r:System.Xaml.dll" `
    "/r:System.Web.Extensions.dll" `
    "/r:System.IO.Compression.dll" `
    "/r:System.IO.Compression.FileSystem.dll" `
    "$srcFile"

if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

Write-Output "Built GameLauncher.exe cleanly at: $outExe"
