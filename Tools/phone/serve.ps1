# Starts the phone's server (serve.js): the phone downloads the APK from it and a development build sends its log
# to it. Keeps running until the window is closed / Ctrl+C. See Docs/claude/phone-build.md.
#   powershell -ExecutionPolicy Bypass -File Tools\phone\serve.ps1
#   ... -Port 8766                       (another port; a development build logs to 8765 = AndroidBuild.LogPort)
param([int]$Port = 8765, [string]$Folder = "")
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $Folder) { $Folder = Join-Path $here "..\..\Builds\Android" }
$Folder = [System.IO.Path]::GetFullPath($Folder)
$node = (Get-Command node -ErrorAction SilentlyContinue).Source
if (-not $node) { $node = "C:\Program Files\nodejs\node.exe" }
if (-not (Test-Path $node)) { Write-Host "Node.js not found: install it (winget install OpenJS.NodeJS.LTS)"; exit 1 }
$ips = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
    Where-Object { $_.IPAddress -match '^(192\.168\.|10\.|172\.)' -and $_.PrefixOrigin -ne 'WellKnown' } |
    Select-Object -ExpandProperty IPAddress
foreach ($ip in $ips) { Write-Host "On the phone open: http://$($ip):$Port/" }
Write-Host "Builds from: $Folder"
Write-Host "Phone log:   $(Join-Path $Folder 'phone.log')"
Write-Host "(The first start may ask Windows Firewall to allow Node.js on private networks: allow it.)"
& $node (Join-Path $here "serve.js") $Folder $Port
