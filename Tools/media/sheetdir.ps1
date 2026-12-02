param([string]$Dir, [string]$Out, [int]$Cols = 4, [int]$Rows = 2)
# A contact sheet of any frame folder: evenly spaced frames, 400 px wide each, with the time.
Add-Type -AssemblyName System.Drawing
$files = Get-ChildItem $Dir -Filter f*.png | Sort-Object Name
$n = $Cols * $Rows; $w = 400; $h = 225
$bmp = New-Object System.Drawing.Bitmap ($w * $Cols), ($h * $Rows)
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'
$font = New-Object System.Drawing.Font 'Arial', 12
for ($i = 0; $i -lt $n; $i++) {
  $k = [int][Math]::Floor($i * ($files.Count - 1) / ($n - 1))
  $img = [System.Drawing.Bitmap]::FromFile($files[$k].FullName)
  $x = ($i % $Cols) * $w; $y = [Math]::Floor($i / $Cols) * $h
  $g.DrawImage($img, $x, $y, $w, $h); $img.Dispose()
  $g.DrawString(("{0:F1} s" -f ($k / 30)), $font, [System.Drawing.Brushes]::Yellow, $x + 4, $y + 4)
}
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png); "saved $Out ($($files.Count) frames)"
