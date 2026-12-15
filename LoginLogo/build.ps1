$ErrorActionPreference = "Stop"
$fw  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$ar  = "C:\Program Files\Aronium"
$out = Join-Path $PSScriptRoot "bin"
New-Item -ItemType Directory -Force $out | Out-Null

& "$fw\csc.exe" /nologo /target:library /optimize "/out:$out\LoginLogo.dll" `
  "/r:$ar\Aronium.Modularity.dll" `
  "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
  "/r:$fw\System.Xaml.dll" `
  (Join-Path $PSScriptRoot "LoginLogoModule.cs")
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built $out\LoginLogo.dll"
