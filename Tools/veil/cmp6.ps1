param([string]$Tag, [string]$Out)
# Each concept panel beside the game shot of the same form, both heroes the same height (concept hero 291 px,
# game 270 px), feet on the same line and the hero's back at the same place as in that panel.
Add-Type -AssemblyName System.Drawing
$d = 'C:\Users\vasek\AppData\Local\Temp\claude\274a736f577a24aa\2dce20c4-0efd-4168-bd63-922ee69212ac\scratchpad'
$c = [System.Drawing.Bitmap]::FromFile('C:\Dev\CrimsonVeil\ArtSource\ref\veil\veil_forms_v1.png')
$pw = [int]($c.Width / 3); $ph = [int]($c.Height / 2)
$S = [char]0x0160; $a = [char]0x00E1; $cc = [char]0x010D; $ii = [char]0x00ED
# (col, row, shot, name, the hero's back in the concept panel as a share of its width)
$panels = @(
  @(0, 0, '1_flow_idle', "${S}${a}la", 0.66),
  @(1, 0, '3_Sword_held', "Me$cc", 0.47),
  @(2, 0, '2_Whip_held', "Bi$cc", 0.25),
  @(0, 1, '4_Spear_held', "Kop$ii", 0.29),
  @(1, 1, '5_Shield_held', "${S}t${ii}t", 0.5),
  @(2, 1, '6_Bow_held', 'Luk', 0.41))
$s = 270.0 / 291.0
$W = [int]($pw * $s); $H = [int]($ph * $s)
$bmp = New-Object System.Drawing.Bitmap ($W * 2 + 10), (($H + 24) * 6)
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::White); $g.InterpolationMode = 'HighQualityBicubic'
$font = New-Object System.Drawing.Font 'Arial', 13
for ($i = 0; $i -lt 6; $i++) {
  $p = $panels[$i]; $y = $i * ($H + 24)
  $g.DrawString("$($p[3]) - koncept", $font, [System.Drawing.Brushes]::Black, 4, $y + 2)
  $g.DrawString("$($p[3]) - hra", $font, [System.Drawing.Brushes]::Black, $W + 14, $y + 2)
  $g.DrawImage($c, (New-Object System.Drawing.Rectangle 0, ($y + 24), $W, $H), (New-Object System.Drawing.Rectangle ($p[0] * $pw), ($p[1] * $ph), $pw, $ph), [System.Drawing.GraphicsUnit]::Pixel)
  $gi = [System.Drawing.Bitmap]::FromFile("$d\shots\${Tag}_$($p[2]).png")
  # concept: feet ~ 0.89 of the panel height; game: feet y 458, back x ~690
  $feetC = 0.89 * $H; $backC = $p[4] * $W
  $sx = 690 - $backC; $sy = 458 - $feetC
  $g.DrawImage($gi, (New-Object System.Drawing.Rectangle ($W + 10), ($y + 24), $W, $H), (New-Object System.Drawing.Rectangle ([int]$sx), ([int]$sy), $W, $H), [System.Drawing.GraphicsUnit]::Pixel)
  $gi.Dispose()
}
$bmp.Save($Out); "saved $Out"
