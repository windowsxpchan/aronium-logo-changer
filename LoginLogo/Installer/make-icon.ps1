# Generates app.ico (16-256 px, PNG-compressed entries): a rounded tile with a
# picture frame and a circular "swap" arrow.
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot "app.ico"

function New-IconBitmap([int]$s) {
    $bmp = New-Object Drawing.Bitmap $s, $s
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.Clear([Drawing.Color]::Transparent)
    $k = $s / 256.0

    # Rounded tile with gradient
    $r = 56 * $k; $p = New-Object Drawing.Drawing2D.GraphicsPath
    $m = 8 * $k; $w = $s - 2 * $m
    $p.AddArc($m, $m, $r, $r, 180, 90); $p.AddArc($m + $w - $r, $m, $r, $r, 270, 90)
    $p.AddArc($m + $w - $r, $m + $w - $r, $r, $r, 0, 90); $p.AddArc($m, $m + $w - $r, $r, $r, 90, 90); $p.CloseFigure()
    $br = New-Object Drawing.Drawing2D.LinearGradientBrush ((New-Object Drawing.Point 0,0), (New-Object Drawing.Point $s,$s),
        [Drawing.Color]::FromArgb(255, 124, 77, 255), [Drawing.Color]::FromArgb(255, 236, 72, 153))
    $g.FillPath($br, $p)

    # Picture frame
    $white = [Drawing.Color]::White
    $pen = New-Object Drawing.Pen $white, ([Math]::Max(1.5, 14 * $k))
    $pen.LineJoin = 'Round'
    $g.DrawRectangle($pen, [float](52*$k), [float](64*$k), [float](152*$k), [float](116*$k))
    # Sun + mountains
    $sb = New-Object Drawing.SolidBrush $white
    if ($s -ge 32) { $g.FillEllipse($sb, [float](150*$k), [float](84*$k), [float](30*$k), [float](30*$k)) }
    $mt = [Drawing.PointF[]]@(
        (New-Object Drawing.PointF ([float](60*$k)), ([float](172*$k))),
        (New-Object Drawing.PointF ([float](105*$k)), ([float](112*$k))),
        (New-Object Drawing.PointF ([float](140*$k)), ([float](152*$k))),
        (New-Object Drawing.PointF ([float](160*$k)), ([float](132*$k))),
        (New-Object Drawing.PointF ([float](196*$k)), ([float](172*$k))))
    $g.FillPolygon($sb, $mt)

    # Swap badge (bottom right)
    if ($s -ge 32) {
        $bx = 150*$k; $by = 150*$k; $bd = 92*$k
        $g.FillEllipse($sb, [float]$bx, [float]$by, [float]$bd, [float]$bd)
        $ap = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, 124, 77, 255)), ([float](11*$k))
        $ap.StartCap = 'Round'; $ap.CustomEndCap = New-Object Drawing.Drawing2D.AdjustableArrowCap 2.2, 2.2
        $c = 22*$k
        $g.DrawArc($ap, [float]($bx+$c), [float]($by+$c), [float]($bd-2*$c), [float]($bd-2*$c), 200, 150)
        $g.DrawArc($ap, [float]($bx+$c), [float]($by+$c), [float]($bd-2*$c), [float]($bd-2*$c), 20, 150)
    }
    $g.Dispose(); return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) {
    $b = New-IconBitmap $s; $ms = New-Object IO.MemoryStream
    $b.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); , $ms.ToArray()
}
$fs = [IO.File]::Create($out); $bw = New-Object IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $d = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$d); $bw.Write([byte]$d); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$pngs[$i].Length); $bw.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($b in $pngs) { $bw.Write($b) }
$bw.Close()
# Preview for checking
$prev = New-IconBitmap 256; $prev.Save((Join-Path $PSScriptRoot "..\..\docs\icon.png"), [Drawing.Imaging.ImageFormat]::Png); $prev.Dispose()
"Wrote $out"
