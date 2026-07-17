[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repoRoot = Split-Path -Parent $PSScriptRoot
$assetDirectory = Join-Path $repoRoot 'assets'
New-Item -ItemType Directory -Force -Path $assetDirectory | Out-Null

$bitmap = [System.Drawing.Bitmap]::new(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.Clear([System.Drawing.Color]::Transparent)

$background = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 19, 120, 190))
$whiteBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
$greenBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 58, 197, 118))
$whitePen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, 13)
$softPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(220, 255, 255, 255), 9)
$bluePen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 19, 120, 190), 6)

try {
    $backgroundPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $backgroundPath.AddArc(8, 8, 76, 76, 180, 90)
        $backgroundPath.AddArc(172, 8, 76, 76, 270, 90)
        $backgroundPath.AddArc(172, 172, 76, 76, 0, 90)
        $backgroundPath.AddArc(8, 172, 76, 76, 90, 90)
        $backgroundPath.CloseFigure()
        $graphics.FillPath($background, $backgroundPath)
    }
    finally {
        $backgroundPath.Dispose()
    }

    $padPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $padPath.AddArc(44, 48, 30, 30, 180, 90)
        $padPath.AddArc(158, 48, 30, 30, 270, 90)
        $padPath.AddArc(158, 173, 30, 30, 0, 90)
        $padPath.AddArc(44, 173, 30, 30, 90, 90)
        $padPath.CloseFigure()
        $graphics.DrawPath($whitePen, $padPath)
    }
    finally {
        $padPath.Dispose()
    }

    $graphics.DrawLine($softPen, 68, 165, 163, 165)
    $graphics.DrawBezier($softPen, 182, 98, 215, 78, 229, 101, 229, 126)
    $graphics.FillEllipse($whiteBrush, 198, 116, 48, 78)
    $graphics.DrawLine($bluePen, 222, 119, 222, 144)
    $graphics.FillEllipse($greenBrush, 25, 24, 58, 58)

    $pngPath = Join-Path $assetDirectory 'PadSwitch.png'
    $bitmap.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)

    $memory = [System.IO.MemoryStream]::new()
    try {
        $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngBytes = $memory.ToArray()
        $icoPath = Join-Path $assetDirectory 'PadSwitch.ico'
        $stream = [System.IO.File]::Create($icoPath)
        $writer = [System.IO.BinaryWriter]::new($stream)
        try {
            $writer.Write([uint16]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]1)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$pngBytes.Length)
            $writer.Write([uint32]22)
            $writer.Write($pngBytes)
        }
        finally {
            $writer.Dispose()
        }
    }
    finally {
        $memory.Dispose()
    }
}
finally {
    $bluePen.Dispose()
    $whitePen.Dispose()
    $softPen.Dispose()
    $greenBrush.Dispose()
    $whiteBrush.Dispose()
    $background.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}

Write-Host "Generated $assetDirectory\PadSwitch.ico and PadSwitch.png"
