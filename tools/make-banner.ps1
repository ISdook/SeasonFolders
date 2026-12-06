# Draws docs\banner.png: a square card with the app icon and name, for the top of the README.
# Run from the project folder: powershell -ExecutionPolicy Bypass -File tools\make-banner.ps1
Add-Type -AssemblyName System.Drawing
$bytes = [IO.File]::ReadAllBytes((Join-Path (Get-Location) 'icon.ico'))
$count = [BitConverter]::ToUInt16($bytes, 4); $png = $null
for ($i = 0; $i -lt $count; $i++) {
  $e = 6 + 16 * $i
  if ($bytes[$e] -eq 0) {   # width byte 0 = 256 px
    $len = [BitConverter]::ToUInt32($bytes, $e + 8); $off = [BitConverter]::ToUInt32($bytes, $e + 12)
    $png = New-Object byte[] $len; [Array]::Copy($bytes, $off, $png, 0, $len)
  }
}
$icon = [Drawing.Image]::FromStream((New-Object IO.MemoryStream (, $png)))
$fonts = New-Object Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path (Get-Location) 'fonts\Lexend-Bold.ttf')); $fonts.AddFontFile((Join-Path (Get-Location) 'fonts\Lexend-Medium.ttf'))
$bold = $fonts.Families | ? { $_.Name -match 'Lexend' } | Select -First 1
$S = 512
$bmp = New-Object Drawing.Bitmap $S, $S, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'; $g.InterpolationMode = 'HighQualityBicubic'
$r = 56; $d = $r * 2; $rect = New-Object Drawing.RectangleF 1, 1, ($S - 3), ($S - 3)
$p = New-Object Drawing.Drawing2D.GraphicsPath
$p.AddArc($rect.X, $rect.Y, $d, $d, 180, 90); $p.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90); $p.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90); $p.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90); $p.CloseFigure()
$fill = New-Object Drawing.Drawing2D.LinearGradientBrush $rect, ([Drawing.Color]::FromArgb(255, 48, 48, 51)), ([Drawing.Color]::FromArgb(255, 32, 32, 34)), 90
$g.FillPath($fill, $p); $g.DrawPath((New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, 62, 62, 62)), 2), $p)
$g.DrawImage($icon, 146, 60, 220, 220)
$sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
$f1 = New-Object Drawing.Font $bold, 46, ([Drawing.FontStyle]::Bold), 'Pixel'
$g.DrawString('Season Folders', $f1, (New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(242, 242, 242))), (New-Object Drawing.RectangleF 0, 318, $S, 64), $sf)
$f2 = New-Object Drawing.Font $bold, 26, ([Drawing.FontStyle]::Regular), 'Pixel'
$g.DrawString('a helper tool for Blend', $f2, (New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(130, 160, 200))), (New-Object Drawing.RectangleF 0, 392, $S, 44), $sf)
$g.Dispose(); $bmp.Save((Join-Path (Get-Location) 'docs\banner.png'), [Drawing.Imaging.ImageFormat]::Png)
