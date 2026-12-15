# Run as Administrator. Copies the plugin and your logo.png into Aronium's Modules folder.
$ErrorActionPreference = "Stop"
$dest = "C:\Program Files\Aronium\Modules\LoginLogo"
$logo = Join-Path $PSScriptRoot "logo.png"
if (-not (Test-Path $logo)) { throw "Put your logo.png next to install.ps1 first." }
Get-Process Aronium.Pos -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item (Join-Path $PSScriptRoot "bin\LoginLogo.dll") $dest -Force
Copy-Item $logo $dest -Force
$h = Join-Path $PSScriptRoot "logo-height.txt"
if (Test-Path $h) { Copy-Item $h $dest -Force } else { Remove-Item "$dest\logo-height.txt" -ErrorAction SilentlyContinue }
Get-Process Aronium.Pos -ErrorAction SilentlyContinue | Stop-Process -Force
"Installed to $dest - start Aronium, then check $env:LOCALAPPDATA\Aronium\Log\LoginLogo.log"
