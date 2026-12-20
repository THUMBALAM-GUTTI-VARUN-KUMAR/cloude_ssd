# Generates Assets\cloudplayx.ico (16-256 px PNG frames) for the VaVi CLOUDPLAY desktop app.
param([string]$Out = "$PSScriptRoot\..\src\CloudPlayX.Desktop\Assets\cloudplayx.ico")
Add-Type -AssemblyName System.Drawing

function New-Frame([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $r = [Math]::Max(2, [int]($s * 0.24))
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $r, $r, 180, 90); $path.AddArc($s - $r - 1, 0, $r, $r, 270, 90)
    $path.AddArc($s - $r - 1, $s - $r - 1, $r, $r, 0, 90); $path.AddArc(0, $s - $r - 1, $r, $r, 90, 90); $path.CloseFigure()
    $g.FillPath([System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 11, 20, 24)), $path)
    $g.DrawPath([System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 16, 185, 129), [single][Math]::Max(1, $s / 28)), $path)

    # Cloud arc at top (Cyan #06B6D4)
    $cpen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 6, 182, 212), [single][Math]::Max(1.5, $s / 13))
    $cpen.StartCap = 'Round'; $cpen.EndCap = 'Round'
    $g.DrawArc($cpen, [single]($s * 0.16), [single]($s * 0.18), [single]($s * 0.36), [single]($s * 0.34), 150, 195)
    $g.DrawArc($cpen, [single]($s * 0.38), [single]($s * 0.11), [single]($s * 0.44), [single]($s * 0.40), 190, 185)

    # Double-V ("VaVi") emblem in Emerald (#10B981) & Cyan (#34D399)
    $vp1 = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 16, 185, 129), [single][Math]::Max(2, $s / 9))
    $vp1.StartCap = 'Round'; $vp1.EndCap = 'Round'; $vp1.LineJoin = 'Round'
    $g.DrawLines($vp1, [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($s * 0.22, $s * 0.46),
        [System.Drawing.PointF]::new($s * 0.40, $s * 0.80),
        [System.Drawing.PointF]::new($s * 0.56, $s * 0.48)
    ))

    $vp2 = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 6, 182, 212), [single][Math]::Max(2, $s / 9))
    $vp2.StartCap = 'Round'; $vp2.EndCap = 'Round'; $vp2.LineJoin = 'Round'
    $g.DrawLines($vp2, [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($s * 0.44, $s * 0.46),
        [System.Drawing.PointF]::new($s * 0.60, $s * 0.80),
        [System.Drawing.PointF]::new($s * 0.78, $s * 0.46)
    ))

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return ,$ms.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$frames = $sizes | ForEach-Object { ,(New-Frame $_) }
$fs = [System.IO.File]::Create($Out)
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $len = $frames[$i].Length
    $w.Write([byte]($(if ($s -ge 256) { 0 } else { $s }))); $w.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $w.Write([byte]0); $w.Write([byte]0); $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$len); $w.Write([UInt32]$offset); $offset += $len
}
foreach ($f in $frames) { $w.Write($f) }
$w.Close()
Write-Host "Wrote $Out"
