# Once per computer: the Python environment that calls TRELLIS.2 (gradio_client) in Tools\trellis\.venv (not in git),
# and a check that the user's Hugging Face token is saved.
#   powershell -ExecutionPolicy Bypass -File Tools\trellis\setup.ps1
$here = $PSScriptRoot
$uv = (Get-Command uv -ErrorAction SilentlyContinue).Source
if (-not $uv) { Write-Output "FAIL uv is missing: winget install --id astral-sh.uv -e (Docs\NovyPocitac.md step 2)"; exit 1 }
$venv = Join-Path $here ".venv"
if (-not (Test-Path (Join-Path $venv "Scripts\python.exe"))) {
    & $uv venv $venv --python 3.12
    if ($LASTEXITCODE -ne 0) { Write-Output "FAIL uv venv"; exit 1 }
}
& $uv pip install --python (Join-Path $venv "Scripts\python.exe") "gradio_client==2.7.2"
if ($LASTEXITCODE -ne 0) { Write-Output "FAIL pip install gradio_client"; exit 1 }
& (Join-Path $venv "Scripts\python.exe") -c "import gradio_client; print('gradio_client', gradio_client.__version__)"
$tok = [Environment]::GetEnvironmentVariable("HF_TOKEN", "User")
if ($tok) { Write-Output "OK HF_TOKEN is saved" }
else { Write-Output "MISSING HF_TOKEN: the user creates a Read token at https://huggingface.co/settings/tokens and saves it himself: setx HF_TOKEN <token> (then restart the Claude app)" }
