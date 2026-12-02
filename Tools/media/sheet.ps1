param([string]$Clip, [int]$Cols = 4, [int]$Rows = 4)
# A contact sheet of a reel clip: evenly spaced frames, each 480 px wide, with its time.
Add-Type -AssemblyName System.Drawing
$dir = "$(Join-Path $env:TEMP "cv_media")\reel\$Clip"
$files = Get-ChildItem $dir -Filter f*.png | Sort-Object Name
$n = $Cols * $Rows; $w = 480; $h = 270
$bmp = New-Object System.Drawing.Bitmap ($w * $Cols), ($h * $Rows)
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'
$font = New-Object System.Drawing.Font 'Arial', 14
for ($i = 0; $i -lt $n; $i++) {
  $k = [int][Math]::Floor($i * ($files.Count - 1) / ($n - 1))
  $img = [System.Drawing.Bitmap]::FromFile($files[$k].FullName)
  $x = ($i % $Cols) * $w; $y = [Math]::Floor($i / $Cols) * $h
  $g.DrawImage($img, $x, $y, $w, $h); $img.Dispose()
  $g.DrawString(("{0:F1} s" -f ($k / 30)), $font, [System.Drawing.Brushes]::Yellow, $x + 4, $y + 4)
}
$out = "$(Join-Path $env:TEMP "cv_media")\sheet_$Clip.png"
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png); "saved $out ($($files.Count) frames)"
