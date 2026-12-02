# One row of 5 frames per README clip (all clips in one sheet) + one sheet of all portraits.
Add-Type -AssemblyName System.Drawing
$s = (Join-Path $env:TEMP "cv_media")
$clips = Get-ChildItem "$s\readme\moves" -Directory | Sort-Object Name
$w = 240; $h = 135; $cols = 5
$bmp = New-Object System.Drawing.Bitmap ($w * $cols + 90), ($h * $clips.Count)
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'; $g.Clear([System.Drawing.Color]::Black)
$font = New-Object System.Drawing.Font 'Arial', 11
for ($r = 0; $r -lt $clips.Count; $r++) {
  $files = Get-ChildItem $clips[$r].FullName -Filter f*.png | Sort-Object Name
  $g.DrawString($clips[$r].Name, $font, [System.Drawing.Brushes]::Yellow, 2, $r * $h + 4)
  for ($i = 0; $i -lt $cols; $i++) {
    $k = [int][Math]::Floor($i * ($files.Count - 1) / ($cols - 1))
    $img = [System.Drawing.Bitmap]::FromFile($files[$k].FullName)
    $g.DrawImage($img, 90 + $i * $w, $r * $h, $w, $h); $img.Dispose()
  }
}
$half = [Math]::Ceiling($clips.Count / 2)
$a = $bmp.Clone((New-Object System.Drawing.Rectangle 0, 0, $bmp.Width, ($h * $half)), $bmp.PixelFormat); $a.Save("$s\ov_moves_a.png")
$b = $bmp.Clone((New-Object System.Drawing.Rectangle 0, ($h * $half), $bmp.Width, ($h * ($clips.Count - $half))), $bmp.PixelFormat); $b.Save("$s\ov_moves_b.png")
$ports = Get-ChildItem "$s\readme\enemies" -Filter *.png | Sort-Object Name
$pw = 300; $ph = 300; $pc = 5
$pb = New-Object System.Drawing.Bitmap ($pw * $pc), ($ph * [Math]::Ceiling($ports.Count / $pc))
$pg = [System.Drawing.Graphics]::FromImage($pb); $pg.InterpolationMode = 'HighQualityBicubic'
for ($i = 0; $i -lt $ports.Count; $i++) {
  $img = [System.Drawing.Bitmap]::FromFile($ports[$i].FullName)
  $x = ($i % $pc) * $pw; $y = [Math]::Floor($i / $pc) * $ph
  $sw = [int]($ph * $img.Width / $img.Height); $pg.DrawImage($img, $x + ($pw - $sw) / 2, $y, $sw, $ph); $img.Dispose()
  $pg.DrawString($ports[$i].BaseName, $font, [System.Drawing.Brushes]::Yellow, $x + 4, $y + 4)
}
$pb.Save("$s\ov_portraits.png"); "ok $($clips.Count) clips, $($ports.Count) portraits"
