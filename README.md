<img src="docs/icon.png" width="64" align="left" alt="">

# Aronium Logo Changer

Replace the Aronium POS logo on the login screen with your own image — without modifying any Aronium files.

| Logo Changer | Aronium login screen with a custom logo |
|---|---|
| <img src="docs/app.png" width="320" alt="Aronium Logo Changer window"> | <img src="docs/login.png" width="520" alt="Aronium login screen showing a custom logo"> |

It has two parts:

- **LoginLogo plugin** (`LoginLogo/LoginLogoModule.cs`) – an Aronium module that, when the login screen loads, swaps the built-in logo for `logo.png` from its folder.
- **AroniumLogoChanger.exe** (`LoginLogo/Installer/`) – a small Windows app that installs the plugin with your chosen image, previews it, and can restore the original logo.

## Using the app

1. Run `AroniumLogoChanger.exe` (asks for administrator rights, since Aronium lives in Program Files).
2. **Choose logo image…** – PNG, JPG, BMP or GIF. Transparent PNGs look best.
3. Keep *Same size as the original logo*, or set a height in pixels.
4. **Apply logo**. Aronium is closed (after confirmation) and restarted.

**Restore original logo** removes the plugin completely.

If Aronium is installed somewhere unusual, use *Browse…* or pass the folder on the command line:

```
AroniumLogoChanger.exe "D:\Apps\Aronium"
```

## How it works

Aronium loads modules from `Modules\<Name>\`. The installer writes:

```
<Aronium>\Modules\LoginLogo\
    LoginLogo.dll
    logo.png
    logo-height.txt   (only if a custom height is set)
```

The plugin registers a WPF `Loaded` handler, finds the login view's `logoPanel`, and replaces its contents with the image. Diagnostics are written to `%LOCALAPPDATA%\Aronium\Log\LoginLogo.log`.

## Building

Needs only Windows with .NET Framework 4.x (uses the in-box `csc.exe`) and Aronium installed (for `Aronium.Modularity.dll`).

```powershell
.\LoginLogo\Installer\build.ps1
```

Output: `LoginLogo\dist\AroniumLogoChanger.exe` (the plugin DLL is embedded).

## Notes

- Tested with Aronium Lite 1.52.2.
- Aronium's telemetry includes counters for unapproved modules; the plugin may be reported as one. It does not affect licensing as far as observed.
- Not affiliated with Aronium.
