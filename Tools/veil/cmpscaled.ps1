param([string]$Tag, [string]$Dest = "")
# Concept and game side by side at the same scale: both heroes the same height, feet on the same line, necks aligned.
Add-Type -AssemblyName System.Drawing
$sp = $env:VEIL_SHOTS_ROOT; if (-not $sp) { $sp = Join-Path $PSScriptRoot "work" }
$c = [System.Drawing.Bitmap]::FromFile("C:\Dev\CrimsonVeil\ArtSource\ref\veil\veil_forms_v1.png")
$a = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_1_flow_idle.png")
$b = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_1_flow_walk.png")
# concept: hero 291 px tall, feet at y 322, hero's back at x ~470 ; game: hero 270 px, feet 458, back ~690
$H = 400.0                       # output hero height
$sc = $H / 291.0; $sg = $H / 270.0
$W = 1000; $Ht = 520; $feet = 480
$bmp = New-Object System.Drawing.Bitmap ($W * 3), $Ht
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::White)
$g.InterpolationMode = 'HighQualityBicubic'
function Put($img, $s, $srcFeet, $srcBack, $ox) {
  # destination: back of hero at x = ox + 620, feet at y = feet
  $dx = $ox + 860 - $srcBack * $s; $dy = $feet - $srcFeet * $s
  $g.SetClip((New-Object System.Drawing.Rectangle $ox, 0, $W, $Ht))
  $g.DrawImage($img, [float]$dx, [float]$dy, [float]($img.Width * $s), [float]($img.Height * $s))
  $g.ResetClip()
}
Put $c $sc 322 520 0
Put $a $sg 458 690 $W
Put $b $sg 458 700 ($W * 2)
$f = New-Object System.Drawing.Font "Arial", 18
$g.DrawString("Koncept", $f, [System.Drawing.Brushes]::Black, 10, 8)
$g.DrawString("Hra - stoji", $f, [System.Drawing.Brushes]::Black, $W + 10, 8)
$g.DrawString("Hra - jde", $f, [System.Drawing.Brushes]::Black, 2 * $W + 10, 8)
if (-not $Dest) { $Dest = "$sp\scaled_$Tag.png" }
$bmp.Save($Dest); $c.Dispose(); $a.Dispose(); $b.Dispose()
$Dest
