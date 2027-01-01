<p align="center"><a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="docs/portada.en.png" alt="SinixZero, by sinixmo: Windows 11, back to zero" width="100%"></a></p>

<p align="center">
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/badge/%E2%AC%87%20Download-3ee0e6?style=for-the-badge&labelColor=0b1220&color=1aa7b8" alt="Download"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/v/release/proyect-cpu/SinixZero?include_prereleases&style=for-the-badge&label=beta&labelColor=0b1220&color=3b82f6" alt="Latest beta"></a>
  <img src="https://img.shields.io/badge/Windows-11-4d96ff?style=for-the-badge&labelColor=0b1220" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-7c6cff?style=for-the-badge&labelColor=0b1220" alt="MIT"></a>
</p>

<p align="center">
  <b>Strip Windows 11 of telemetry, Copilot, ads and everything you don't use.</b><br>
  Every tweak tells you what changes, what you lose and how risky it is. A single <code>.exe</code>, nothing to install.
</p>

<p align="center"><a href="README.md">Español</a> · <a href="docs/GUIA.md">Full guide (Spanish)</a></p>

<p align="center"><img src="docs/demo.en.webp" alt="Tour of SinixZero" width="100%"></p>

> [!NOTE]
> It is a beta, tested on few PCs. The app follows the language of your Windows, and the **Español / English** button in the sidebar switches it.

## 🚀 Try it, risk-free

1. Download the `.zip` from [**Releases**](https://github.com/proyect-cpu/SinixZero/releases) and extract it.
2. Open a terminal in that folder and run the demo, which **changes nothing on your PC**:

```powershell
.\SinixZero.exe --demo
```

3. When you are ready, open `SinixZero.exe` and review everything before applying.

## ✨ What it does

<table>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/en/tweaks.webp"><img src="docs/en/card-tweaks.webp" alt="99 explained tweaks"></a>
      <h3>99 explained tweaks</h3>
      <p>Telemetry, Copilot, Edge, ads, services, apps and games, with search and a risk filter: safe, moderate or unsafe.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/en/cleanup.webp"><img src="docs/en/card-cleanup.webp" alt="Deep cleaning"></a>
      <h3>Deep cleaning</h3>
      <p>Windows, browsers, games, and even apps it has never heard of: it recognizes the shape of their cache. Large files and duplicates too.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/en/memory.webp"><img src="docs/en/card-memory.webp" alt="Honest memory cleaner"></a>
      <h3>Honest memory cleaner</h3>
      <p>It tells you how much it will free, measures it again 10 seconds later, and says what it left alone and why.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/en/game.webp"><img src="docs/en/card-game.webp" alt="Game mode"></a>
      <h3>Game mode</h3>
      <p>While you play, background apps go into efficiency mode, and back to normal when you quit. Vanguard, calls and recording are left alone.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/en/update.webp"><img src="docs/en/card-update.webp" alt="Windows Update watch"></a>
      <h3>Windows Update watch</h3>
      <p>If an update reverts a tweak, you see which one, which value changed and what was installed.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/en/undo.webp"><img src="docs/en/card-undo.webp" alt="Undo anything"></a>
      <h3>Undo anything</h3>
      <p>The original value is saved before each change. Undo one tweak or all of them. Removed apps must be reinstalled from the Store.</p>
    </td>
  </tr>
</table>

<details>
<summary><b>More screenshots</b>: Home, Startup and light theme</summary>
<br>

![Home](docs/en/home.webp)
![Startup](docs/en/startup.webp)
![Light theme](docs/en/light.webp)

</details>

## 📊 Measured numbers

On a laptop with a Core Ultra 7 155H and 16 GB.

| What | How much |
| --- | --- |
| **Opening the app** | 0.7 to 1.6 seconds |
| **Searching the 99 tweaks** | Under 50 ms |
| **Memory with the window idle** | 10 to 20 MB in Task Manager, 67 reserved |
| **Memory in the background** | 17 MB, with a 67 MB cap enforced by Windows |
| **CPU when idle** | 1 to 3% of one core |
| **Freeing memory**, normal use | 1.1 GB, and 1.0 GB after 10 seconds |
| **Game mode**, with 8 background tasks | From 55 to 68 frames per second in a test program |

If nothing is working in the background, Game mode gains nothing, and the app tells you so.

## 🛡 Safety

- It never touches Defender, the firewall, UAC or the Windows Update services, and never uninstalls Edge or WebView2.
- Unsafe tweaks are never selected for you.
- Files deleted by the cleaner cannot be recovered.
- The `.exe` is not signed, so SmartScreen may warn you. Each release has its `SHA256`, and you can build it yourself with `compilar.ps1`.

## ⌨️ Unattended

From a terminal **as administrator**:

```powershell
Start-Process .\SinixZero.exe '--apply recommended --output result.txt' -Wait
```

| Option | What it does |
| --- | --- |
| `--apply recommended` | The tweaks the app recommends for that PC. Doesn't remove apps. |
| `--apply my-selection.json` | Your selection, saved from **Tweaks > Save selection**. |
| `--risk moderate` or `unsafe` | Allows up to that level. Without it, only **Safe** tweaks are applied. |
| `--no-restore-point` | Skips the restore point. Without it, if Windows can't create one, nothing changes. |
| `--output file.txt` | Saves what was applied, what was skipped and why. |

## 💬 Useful?

Leave a ⭐: it helps others find it. If something fails or a translation sounds off, tell me in [Issues](https://github.com/proyect-cpu/SinixZero/issues). All the English text is in [`src/ingles.txt`](src/ingles.txt).

<p align="center"><a href="https://github.com/proyect-cpu"><img src="docs/firma.en.png" alt="sinixmo, creator of SinixZero" width="100%"></a></p>

<p align="center">
  SinixZero is a project created by <a href="https://github.com/proyect-cpu"><b>sinixmo</b></a>.<br>
  <sub>© 2026-2027 sinixmo · <a href="LICENSE">MIT</a> license · Use it at your own risk</sub>
</p>
