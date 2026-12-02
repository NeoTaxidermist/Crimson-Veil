param([string]$Tag, [string]$Out, [double]$Zoom = 1.6)
# Each weapon close up: the concept's panel and the game's shot side by side at the same scale, aligned on the fist
# (the shield on the feet). Metres: the concept's hero is 310 px of a panel tall (1.8 m), the game's 149.3 px a metre
# (read from <Tag>_marks.txt, which TempVeilShots writes). A grid every 0.5 m from the fist.
Add-Type -AssemblyName System.Drawing
$sp = $env:VEIL_SHOTS_ROOT; if (-not $sp) { $sp = Join-Path $PSScriptRoot "work" }
$c = [System.Drawing.Bitmap]::FromFile("C:\Dev\CrimsonVeil\ArtSource\ref\veil\veil_forms_v1.png")
$pw = [int]($c.Width / 3); $ph = [int]($c.Height / 2)
# (the hero is drawn a little smaller in some panels: px a metre from each panel's own hero, 1.8 m tall)
$marks = @{}
foreach ($l in Get-Content "$sp\shots\${Tag}_marks.txt") {
  $f = $l -split ' '
  $marks[$f[0]] = @([double]($f[2] -replace ',', '.'), [double]($f[3] -replace ',', '.'), [double]($f[5] -replace ',', '.'), [double]($f[6] -replace ',', '.'), [double]($f[8] -replace ',', '.'))
}
# (shot, panel col, row, the concept's fist (panel px), window in metres from it: left, right, down, up, align on feet?, name, the panel's hero height in px)
$ws = @(
  @('3_Sword_held', 1, 0, 418, 188, 0.4, 1.9, 1.0, 0.7, $false, ('Me' + [char]0x010D), 308),
  @('2_Whip_held', 2, 0, 275, 168, 0.3, 2.5, 0.6, 0.9, $false, ('Bi' + [char]0x010D), 312),
  @('4_Spear_held', 0, 1, 340, 123, 0.5, 2.3, 0.5, 0.5, $false, ('Kop' + [char]0x00ED), 313),
  @('5_Shield_held', 1, 1, 370, 338, 1.3, 1.3, 0.1, 2.2, $true, ([string][char]0x0160 + 't' + [char]0x00ED + 't'), 268),
  @('6_Bow_held', 2, 1, 500, 108, 1.0, 0.8, 1.0, 0.75, $false, 'Luk', 300))
$font = New-Object System.Drawing.Font 'Arial', 13
$rows = @()
$total = 0; $maxW = 0
foreach ($w in $ws) { $Wm = $w[5] + $w[6]; $Hm = $w[7] + $w[8]; $wpx = [int]($Wm * 149.3 * $Zoom); $hpx = [int]($Hm * 149.3 * $Zoom); $total += $hpx + 26; $maxW = [Math]::Max($maxW, $wpx) }
$bmp = New-Object System.Drawing.Bitmap ($maxW * 2 + 12), $total
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::White); $g.InterpolationMode = 'HighQualityBicubic'
$pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 0, 0, 255)), 1
$y = 0
foreach ($w in $ws) {
  $m = $marks[$w[0]]
  $cPerM = $w[11] / 1.8
  $Wm = $w[5] + $w[6]; $Hm = $w[7] + $w[8]
  $wpx = [int]($Wm * 149.3 * $Zoom); $hpx = [int]($Hm * 149.3 * $Zoom)
  $g.DrawString("$($w[10]) - koncept", $font, [System.Drawing.Brushes]::Black, 4, $y + 3)
  $g.DrawString("$($w[10]) - hra", $font, [System.Drawing.Brushes]::Black, $maxW + 16, $y + 3)
  # concept: source rect in panel px
  $cx = $w[1] * $pw + $w[3]; $cy = $w[2] * $ph + $w[4]
  $src = New-Object System.Drawing.RectangleF ([single]($cx - $w[5] * $cPerM)), ([single]($cy - $w[8] * $cPerM)), ([single]($Wm * $cPerM)), ([single]($Hm * $cPerM))
  $g.DrawImage($c, (New-Object System.Drawing.RectangleF 0, ($y + 26), $wpx, $hpx), $src, [System.Drawing.GraphicsUnit]::Pixel)
  # game
  $gi = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_$($w[0]).png")
  $gx = if ($w[9]) { $m[2] } else { $m[0] }; $gy = if ($w[9]) { $m[3] } else { $m[1] }
  $gs = New-Object System.Drawing.RectangleF ([single]($gx - $w[5] * 149.3)), ([single]($gy - $w[8] * 149.3)), ([single]($Wm * 149.3)), ([single]($Hm * 149.3))
  $g.DrawImage($gi, (New-Object System.Drawing.RectangleF ($maxW + 12), ($y + 26), $wpx, $hpx), $gs, [System.Drawing.GraphicsUnit]::Pixel)
  $gi.Dispose()
  # grid every 0.5 m from the fist on both
  foreach ($ox in 0, ($maxW + 12)) {
    for ($k = -10; $k -le 10; $k++) {
      $xx = $ox + ($w[5] + 0.5 * $k) * 149.3 * $Zoom; if ($xx -ge $ox -and $xx -le $ox + $wpx) { $g.DrawLine($pen, [single]$xx, $y + 26, [single]$xx, $y + 26 + $hpx) }
      $yy = $y + 26 + ($w[8] - 0.5 * $k) * 149.3 * $Zoom; if ($yy -ge $y + 26 -and $yy -le $y + 26 + $hpx) { $g.DrawLine($pen, [single]$ox, [single]$yy, [single]($ox + $wpx), [single]$yy) }
    }
  }
  $y += $hpx + 26
}
$bmp.Save($Out); "saved $Out"
