# Runs TRELLIS.2 (the microsoft/TRELLIS.2 Hugging Face Space) on each front view in turn:
#   Tools\trellis\work\<name>_front.png  ->  ArtSource\ai\<name>_v1.glb   (one already made is skipped)
#   powershell -File Tools\trellis\batch.ps1 -Names butcher,plague
# Needs Tools\trellis\setup.ps1 run once on this computer, and the user's Hugging Face token in HF_TOKEN.
param([string[]]$Names = @())
$here = $PSScriptRoot
$root = Split-Path (Split-Path $here)
$out = Join-Path $root "ArtSource\ai"
$py = Join-Path $here ".venv\Scripts\python.exe"
if (-not (Test-Path $py)) { Write-Output "FAIL no venv: run Tools\trellis\setup.ps1 first"; exit 1 }
if (-not $env:HF_TOKEN) { $env:HF_TOKEN = [Environment]::GetEnvironmentVariable("HF_TOKEN", "User") }
if (-not $env:HF_TOKEN) { Write-Output "FAIL no HF_TOKEN: the user saves it (setx HF_TOKEN ...), see Docs\claude\ai-models.md"; exit 1 }
$Names = $Names | ForEach-Object { $_ -split "," } | Where-Object { $_ }
foreach ($n in $Names) {
    $glb = Join-Path $out "${n}_v1.glb"
    if (Test-Path $glb) { Write-Output "SKIP $n"; continue }
    $src = Join-Path $here "work\${n}_front.png"
    if (-not (Test-Path $src)) { Write-Output "FAIL $n no $src (crop_front.py / crop_items.py first)"; continue }
    Write-Output "START $n $(Get-Date -Format HH:mm:ss)"
    & $py (Join-Path $here "gen.py") $src $glb 1024 300000 0
    if ($LASTEXITCODE -ne 0) { Write-Output "FAIL $n exit $LASTEXITCODE" } else { Write-Output "DONE $n" }
}
