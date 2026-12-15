$ErrorActionPreference = "Stop"
$fw   = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$root = Split-Path $PSScriptRoot -Parent
& (Join-Path $root "build.ps1")   # builds bin\LoginLogo.dll
$out = Join-Path $root "dist"
New-Item -ItemType Directory -Force $out | Out-Null

& "$fw\csc.exe" /nologo /target:winexe /optimize "/out:$out\AroniumLogoChanger.exe" `
  "/win32manifest:$PSScriptRoot\app.manifest" "/win32icon:$PSScriptRoot\app.ico" `
  "/resource:$root\bin\LoginLogo.dll,LoginLogo.dll" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll `
  "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
  (Join-Path $PSScriptRoot "LogoChanger.cs")
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built $out\AroniumLogoChanger.exe"
