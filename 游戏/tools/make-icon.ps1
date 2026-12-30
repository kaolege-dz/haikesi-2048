Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'assets'
if (-not (Test-Path -LiteralPath $assets)) {
    New-Item -ItemType Directory -Path $assets | Out-Null
}

$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.Clear([System.Drawing.Color]::Transparent)

function New-RoundPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

$shadow = New-RoundPath 20 23 216 216 52
$shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(42, 16, 62, 58))
$g.FillPath($shadowBrush, $shadow)
$shadowBrush.Dispose()
$shadow.Dispose()

$body = New-RoundPath 16 14 224 224 52
$bodyBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(84, 151, 72))
$g.FillPath($bodyBrush, $body)
$bodyBrush.Dispose()
$body.Dispose()

$tile = New-RoundPath 151 37 68 52 16
$tileBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(244, 185, 86))
$g.FillPath($tileBrush, $tile)
$tileBrush.Dispose()
$tile.Dispose()

$plusFont = New-Object System.Drawing.Font('Bahnschrift', 31, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$plusBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(65, 49, 24))
$plusFormat = New-Object System.Drawing.StringFormat
$plusFormat.Alignment = [System.Drawing.StringAlignment]::Center
$plusFormat.LineAlignment = [System.Drawing.StringAlignment]::Center
$g.DrawString('+', $plusFont, $plusBrush, (New-Object System.Drawing.RectangleF(151, 34, 68, 52)), $plusFormat)
$plusFont.Dispose()
$plusBrush.Dispose()
$plusFormat.Dispose()

$font = New-Object System.Drawing.Font('Bahnschrift', 62, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 243, 187))
$format = New-Object System.Drawing.StringFormat
$format.Alignment = [System.Drawing.StringAlignment]::Center
$format.LineAlignment = [System.Drawing.StringAlignment]::Center
$g.DrawString('2048', $font, $white, (New-Object System.Drawing.RectangleF(16, 74, 224, 108)), $format)
$font.Dispose()
$white.Dispose()
$format.Dispose()
$g.Dispose()

$pngPath = Join-Path $assets 'app.png'
$bmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
$pngBytes = [System.IO.File]::ReadAllBytes($pngPath)

# ICO container with one 256px PNG image (supported by Windows Vista and later).
$icoPath = Join-Path $assets 'app.ico'
$stream = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter($stream)
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]1)
$writer.Write([Byte]0)
$writer.Write([Byte]0)
$writer.Write([Byte]0)
$writer.Write([Byte]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]32)
$writer.Write([UInt32]$pngBytes.Length)
$writer.Write([UInt32]22)
$writer.Write($pngBytes)
$writer.Flush()
$writer.Dispose()
$stream.Dispose()

Write-Output "ICON_OK $icoPath"
