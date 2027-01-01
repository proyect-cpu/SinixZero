<p align="center"><img src="docs/portada.png" alt="SinixZero"></p>

<p align="center">
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/v/release/proyect-cpu/SinixZero?include_prereleases&label=beta&color=3ee0e6" alt="Latest beta"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/downloads/proyect-cpu/SinixZero/total?label=downloads&color=4d96ff" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-11-4d96ff" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-7c6cff" alt="License MIT"></a>
</p>

<p align="center"><b>Take Windows 11 back to zero:</b> no telemetry, Copilot, Edge nags, ads or services you don't use.<br>
Made by <a href="https://github.com/proyect-cpu">sinixmo</a> · <a href="https://github.com/proyect-cpu/SinixZero/releases"><b>Download</b></a> · <a href="README.md">Español</a></p>

> **The app is in Spanish only for now.** This page is a summary: the [Spanish README](README.md) has every detail. It is a beta, tested on very few PCs.

![Tour of SinixZero](docs/demo.webp)

## What it does

- **99 explained tweaks.** Each one shows what changes, what you lose, and whether it is safe, moderate or unsafe.
- **Undo, one by one or all at once.** The original value is saved before every change, and a before/after page shows each one. Removed apps have to be reinstalled.
- **Disk cleanup.** Windows, browser, game and app leftovers, large files, duplicates and installed programs.
- **Memory cleaner.** It only trims idle processes, never the app in front of you, and measures how long the gain lasts.
- **Windows Update watch.** It tells you which tweaks were reverted after an update. With the background mode on, it also notifies you.
- **Vanguard aware.** Game mode blocks the tweaks that Valorant and League of Legends may need.
- **Light.** One `.exe` with no installer: about 76 MB when opened, 17 MB in the background.
- **Unattended.** `SinixZero.exe --aplicar recomendado` applies the recommended tweaks with no window. Only safe ones, unless you add `--riesgo moderado` or `--riesgo inseguro`.

It never touches Defender, the firewall, UAC or the Windows Update services.

## Try it

1. Download the `.zip` from [Releases](https://github.com/proyect-cpu/SinixZero/releases) and extract it.
2. To look around **without changing anything**, run the demo from a terminal in that folder:

```powershell
.\SinixZero.exe --demo
```

3. When you are ready, open `SinixZero.exe`. It is not signed, so SmartScreen may warn you. You can also build it yourself with `compilar.ps1`.

## License

Made by **sinixmo** ([@proyect-cpu](https://github.com/proyect-cpu)). [MIT](LICENSE) license: use it at your own risk.
