param([string]$Tag, [string]$Dest = "")
Add-Type -AssemblyName System.Drawing
$sp = $env:VEIL_SHOTS_ROOT; if (-not $sp) { $sp = Join-Path $PSScriptRoot "work" }
$c = [System.Drawing.Bitmap]::FromFile("C:\Dev\CrimsonVeil\ArtSource\ref\veil\veil_forms_v1.png")
$a = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_1_flow_idle.png")
$b = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_1_flow_walk.png")
$bmp = New-Object System.Drawing.Bitmap 1500, 500
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = 'HighQualityBicubic'
$g.DrawImage($c, (New-Object System.Drawing.Rectangle 0, 0, 500, 500), (New-Object System.Drawing.Rectangle 300, 20, 240, 240), 'Pixel')
$g.DrawImage($a, (New-Object System.Drawing.Rectangle 500, 0, 500, 500), (New-Object System.Drawing.Rectangle 500, 150, 240, 240), 'Pixel')
$g.DrawImage($b, (New-Object System.Drawing.Rectangle 1000, 0, 500, 500), (New-Object System.Drawing.Rectangle 520, 150, 240, 240), 'Pixel')
if (-not $Dest) { $Dest = "$sp\neck_$Tag.png" }
$bmp.Save($Dest); $c.Dispose(); $a.Dispose(); $b.Dispose()
$Dest
