param([string]$Path, [int]$X0, [int]$Y0, [int]$X1, [int]$Y1, [int]$HeroX0, [int]$HeroX1, [int]$FloorY)
# Measures, in a region: the hero silhouette (dark, unsaturated pixels between HeroX0..HeroX1 above FloorY) and the red
# scarf (red-dominant pixels). Prints in hero heights: the scarf's extent from the neck, its vertical thickness every
# tenth of its length, its centre line, and its colours.
Add-Type -AssemblyName System.Drawing
$b = [System.Drawing.Bitmap]::FromFile($Path)
$w = $X1 - $X0; $h = $Y1 - $Y0
$rect = New-Object System.Drawing.Rectangle $X0, $Y0, $w, $h
$data = $b.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
$stride = $data.Stride; $bytes = New-Object byte[] ($stride * $h)
[System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $bytes.Length); $b.UnlockBits($data)
function Px($x, $y) { $i = $y * $stride + $x * 3; return @($bytes[$i + 2], $bytes[$i + 1], $bytes[$i]) }
# hero: top-most dark pixel in hero columns, bottom = FloorY
$top = $h
for ($y = 0; $y -lt $h; $y++) { for ($x = $HeroX0 - $X0; $x -lt $HeroX1 - $X0; $x++) { $p = Px $x $y; $mx = [Math]::Max($p[0], [Math]::Max($p[1], $p[2])); $mn = [Math]::Min($p[0], [Math]::Min($p[1], $p[2])); if ($mx -lt 70 -and ($mx - $mn) -lt 25) { $top = $y; break } }; if ($top -lt $h) { break } }
$heroH = ($FloorY - $Y0) - $top
# red mask
$cols = @{}; $sumR=0; $sumG=0; $sumB=0; $n=0; $dark=0; $mid=0; $light=0
$minX = $w; $maxX = 0; $minY = $h; $maxY = 0
for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) {
  $p = Px $x $y; $r=$p[0]; $g=$p[1]; $bb=$p[2]
  if ($r -gt 90 -and ($r - [Math]::Max($g, $bb)) -gt 45) {
    $n++; $sumR+=$r; $sumG+=$g; $sumB+=$bb
    if ($r -lt 150) { $dark++ } elseif ($g -gt 70) { $light++ } else { $mid++ }
    if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }; if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
    if (-not $cols.ContainsKey($x)) { $cols[$x] = @($y, $y, 0) } ; $c = $cols[$x]; if ($y -lt $c[0]) { $c[0] = $y }; if ($y -gt $c[1]) { $c[1] = $y }; $c[2]++ ; $cols[$x] = $c } } }
$b.Dispose()
"hero height px: $heroH (top y $($top + $Y0))"
"scarf bbox px: x $($minX + $X0)..$($maxX + $X0)  y $($minY + $Y0)..$($maxY + $Y0)"
"scarf length (hero heights): {0:F2}   vertical extent: {1:F2}" -f (($maxX - $minX) / $heroH), (($maxY - $minY) / $heroH)
"scarf top above floor (hero h): {0:F2}  bottom: {1:F2}" -f ((($FloorY - $Y0) - $minY) / $heroH), ((($FloorY - $Y0) - $maxY) / $heroH)
"colour mean sRGB: {0:F0} {1:F0} {2:F0}   share dark/mid/light: {3:P0} {4:P0} {5:P0}" -f ($sumR/$n), ($sumG/$n), ($sumB/$n), ($dark/$n), ($mid/$n), ($light/$n)
"coverage (red px / hero h^2): {0:F2}" -f ($n / ($heroH * $heroH))
# profile every tenth of the scarf from the hero side (right) to the tail (left)
$line = "profile (from neck to tail; centre height above floor / thickness, hero heights):"
$line
for ($k = 0; $k -le 10; $k++) {
  $x = [int]($maxX - ($maxX - $minX) * $k / 10)
  $best = $null; for ($dx = -3; $dx -le 3; $dx++) { if ($cols.ContainsKey($x + $dx)) { $best = $cols[$x + $dx]; break } }
  if ($best -eq $null) { "  {0,3}%: -" -f ($k * 10); continue }
  $cy = (($FloorY - $Y0) - ($best[0] + $best[1]) / 2) / $heroH; $th = ($best[1] - $best[0]) / $heroH; $fill = $best[2] / [Math]::Max(1, ($best[1] - $best[0] + 1))
  "  {0,3}%: centre {1:F2}  thick {2:F2}  filled {3:P0}" -f ($k * 10), $cy, $th, $fill
}
