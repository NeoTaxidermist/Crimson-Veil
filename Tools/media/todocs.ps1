# README media: GIFs of every move clip, JPG portraits and world shots, into the repo's Docs/.
Add-Type -AssemblyName System.Drawing
$s = (Join-Path $env:TEMP "cv_media")
$docs = "C:\Dev\CrimsonVeil\Docs"
$jpg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$ep = New-Object System.Drawing.Imaging.EncoderParameters 1
$ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 88L
function Save-Jpg($src, $dst, $w, $h) {
  $img = [System.Drawing.Bitmap]::FromFile($src)
  $bmp = New-Object System.Drawing.Bitmap $w, $h
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
  $g.DrawImage($img, 0, 0, $w, $h); $g.Dispose(); $img.Dispose()
  $bmp.Save($dst, $jpg, $ep); $bmp.Dispose()
  "{0} {1} KB" -f (Split-Path $dst -Leaf), [int]((Get-Item $dst).Length / 1KB)
}
foreach ($f in Get-ChildItem "$s\readme\enemies" -Filter *.png) {
  $boss = $f.BaseName -in 'Butcher','Ent','Executioner','Jester','PlagueDoctor','Reaper'
  if ($boss) { Save-Jpg $f.FullName "$docs\enemies\$($f.BaseName).jpg" 600 450 } else { Save-Jpg $f.FullName "$docs\enemies\$($f.BaseName).jpg" 360 360 }
}
Save-Jpg "$s\readme\world\hero.png" "$docs\hero.jpg" 1280 720
foreach ($i in 1..4) { Save-Jpg "$s\readme\world\$i.png" "$docs\world\$i.jpg" 640 360 }
foreach ($d in Get-ChildItem "$s\readme\moves" -Directory | Sort-Object Name) {
  $r = & "$s\gif.ps1" -Dir $d.FullName -Out "$docs\moves\$($d.Name).gif"
  "$($d.Name).gif $r"
}
