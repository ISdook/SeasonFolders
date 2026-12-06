# Draws icon.ico (PNG frames, 16..256 px): Blend-style accent tile with a folder and a play mark.
# Run from the project folder: powershell -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$sizes = 16, 24, 32, 48, 64, 128, 256
$accent = [Drawing.Color]::FromArgb(107, 130, 158)
function Mix($a, $b, $t) { [Drawing.Color]::FromArgb(255, [int]($a.R + ($b.R - $a.R) * $t), [int]($a.G + ($b.G - $a.G) * $t), [int]($a.B + ($b.B - $a.B) * $t)) }
function Round($x, $y, $w, $h, $r) {
  $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = $r * 2
  $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
  $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); $p
}
$frames = foreach ($n in $sizes) {
  $bmp = New-Object Drawing.Bitmap $n, $n, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($n / 256.0, $n / 256.0)
  $tile = Round 6 6 244 244 58
  $br = New-Object Drawing.Drawing2D.LinearGradientBrush ((New-Object Drawing.RectangleF 0, 6, 256, 244)), (Mix $accent ([Drawing.Color]::White) 0.18), (Mix $accent ([Drawing.Color]::Black) 0.18), 90
  $g.FillPath($br, $tile)
  $tab = Round 46 68 84 50 14;  $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(205, 255, 255, 255))), $tab)
  $body = Round 46 92 164 118 18
  $fb = New-Object Drawing.Drawing2D.LinearGradientBrush ((New-Object Drawing.RectangleF 0, 92, 256, 118)), ([Drawing.Color]::FromArgb(255, 255, 255, 255)), ([Drawing.Color]::FromArgb(255, 222, 229, 238)), 90
  $g.FillPath($fb, $body)
  $tri = [Drawing.PointF[]]@((New-Object Drawing.PointF 113, 120), (New-Object Drawing.PointF 113, 182), (New-Object Drawing.PointF 165, 151))
  $g.FillPolygon((New-Object Drawing.SolidBrush (Mix $accent ([Drawing.Color]::Black) 0.45)), $tri)
  $g.Dispose()
  $ms = New-Object IO.MemoryStream; $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
  , @($n, $ms.ToArray())
}
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$frames.Count)
$off = 6 + 16 * $frames.Count
foreach ($f in $frames) {
  $n = $f[0]; $d = $f[1]
  $w.Write([byte]($n % 256)); $w.Write([byte]($n % 256)); $w.Write([byte]0); $w.Write([byte]0)
  $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$d.Length); $w.Write([uint32]$off); $off += $d.Length
}
foreach ($f in $frames) { $w.Write($f[1]) }
[IO.File]::WriteAllBytes((Join-Path (Get-Location) 'icon.ico'), $out.ToArray())
# a preview sheet of the biggest frame next to the small ones, for a quick look
$prev = New-Object Drawing.Bitmap 420, 270; $pg = [Drawing.Graphics]::FromImage($prev); $pg.Clear([Drawing.Color]::FromArgb(32, 32, 32))
$x = 10; foreach ($f in $frames) { if ($f[0] -eq 256) { $im = [Drawing.Image]::FromStream((New-Object IO.MemoryStream (, $f[1]))); $pg.DrawImage($im, 10, 7, 256, 256) } elseif ($f[0] -ge 16 -and $f[0] -le 128) { $im = [Drawing.Image]::FromStream((New-Object IO.MemoryStream (, $f[1]))); $pg.DrawImage($im, 285, [Math]::Max(10, 270 - 10 - $f[0] - 0) - 0, $f[0], $f[0]) } }
$prev.Save((Join-Path $env:TEMP 'sf-icon-preview.png'))
