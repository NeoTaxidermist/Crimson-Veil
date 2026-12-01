param([string]$Tag, [string]$Dest = "")
Add-Type -AssemblyName System.Drawing
$sp = $env:VEIL_SHOTS_ROOT; if (-not $sp) { $sp = Join-Path $PSScriptRoot "work" }
$c = [System.Drawing.Bitmap]::FromFile("C:\Dev\CrimsonVeil\ArtSource\ref\veil\veil_forms_v1.png")
$a = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_1_flow_idle.png")
$b = [System.Drawing.Bitmap]::FromFile("$sp\shots\${Tag}_1_flow_walk.png")
$bmp = New-Object System.Drawing.Bitmap 1800, 340
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::White)
$g.InterpolationMode = 'HighQualityBicubic'
$g.DrawImage($c, (New-Object System.Drawing.Rectangle 0, 40, 600, 300), (New-Object System.Drawing.Rectangle 0, 0, 724, 362), 'Pixel')
$g.DrawImage($a, (New-Object System.Drawing.Rectangle 600, 40, 600, 300), (New-Object System.Drawing.Rectangle 0, 60, 1000, 500), 'Pixel')
$g.DrawImage($b, (New-Object System.Drawing.Rectangle 1200, 40, 600, 300), (New-Object System.Drawing.Rectangle 0, 60, 1000, 500), 'Pixel')
$f = New-Object System.Drawing.Font "Arial", 16
$g.DrawString("Koncept", $f, [System.Drawing.Brushes]::Black, 10, 8)
$g.DrawString("Hra - stoji", $f, [System.Drawing.Brushes]::Black, 610, 8)
$g.DrawString("Hra - jde", $f, [System.Drawing.Brushes]::Black, 1210, 8)
if (-not $Dest) { $Dest = "$sp\cmp_$Tag.png" }
$bmp.Save($Dest); $c.Dispose(); $a.Dispose(); $b.Dispose()
$Dest
