<p align="center"><a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="docs/portada.en.png" alt="SinixZero, by sinixmo: your Windows 11, back to zero" width="100%"></a></p>

<p align="center">
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/badge/%E2%AC%87%20Download-3ee0e6?style=for-the-badge&labelColor=0b1220&color=1aa7b8" alt="Download"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/v/release/proyect-cpu/SinixZero?include_prereleases&style=for-the-badge&label=beta&labelColor=0b1220&color=3b82f6" alt="Latest beta"></a>
  <img src="https://img.shields.io/badge/Windows-11-4d96ff?style=for-the-badge&labelColor=0b1220" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-7c6cff?style=for-the-badge&labelColor=0b1220" alt="MIT"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/stargazers"><img src="https://img.shields.io/github/stars/proyect-cpu/SinixZero?style=for-the-badge&label=%E2%98%85&labelColor=0b1220&color=f5b942" alt="Stars"></a>
</p>

<p align="center">
  <b>Strip Windows 11 of telemetry, Copilot, ads and everything you don't use.</b><br>
  Every tweak tells you what changes, what you lose and how risky it is. A single <code>.exe</code>, nothing to install.
</p>

<p align="center"><a href="README.md">Español</a> · <a href="docs/GUIA.md">Full guide (Spanish)</a></p>

<p align="center"><img src="docs/demo.webp" alt="Tour of SinixZero" width="100%"></p>

> [!IMPORTANT]
> The app is in Spanish only for now. It is a beta, tested on few PCs.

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
      <a href="docs/ajustes.png"><img src="docs/ajustes.png" alt="99 explained tweaks"></a>
      <h3>99 explained tweaks</h3>
      <p>Telemetry, Copilot, Edge, ads, services, apps and games, with search and a risk filter: safe, moderate or unsafe.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/limpieza.png"><img src="docs/limpieza.png" alt="Deep cleaning"></a>
      <h3>Deep cleaning</h3>
      <p>Windows, browsers, games, and even apps it has never heard of: it recognizes the shape of their cache. Large files and duplicates too.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/memoria.png"><img src="docs/memoria.png" alt="Honest memory cleaner"></a>
      <h3>Honest memory cleaner</h3>
      <p>It tells you how much it will free, measures it again 10 seconds later, and says what it left alone and why.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/juego.png"><img src="docs/juego.png" alt="Game mode"></a>
      <h3>Game mode</h3>
      <p>While you play, background apps go into efficiency mode, and back to normal when you quit. Vanguard, calls and recording are left alone.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/update.png"><img src="docs/update.png" alt="Windows Update watch"></a>
      <h3>Windows Update watch</h3>
      <p>If an update reverts a tweak, you see which one, which value changed and what was installed.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/reparar.png"><img src="docs/reparar.png" alt="Undo anything"></a>
      <h3>Undo anything</h3>
      <p>The original value is saved before each change. Undo one tweak or all of them. Removed apps must be reinstalled from the Store.</p>
    </td>
  </tr>
</table>

## 🛡 Safety

- It never touches Defender, the firewall, UAC or the Windows Update services, and never uninstalls Edge or WebView2.
- Unsafe tweaks are never selected for you.
- Files deleted by the cleaner cannot be recovered.
- The `.exe` is not signed, so SmartScreen may warn you. Each release has its `SHA256`, and you can build it yourself with `compilar.ps1`.

## ⌨️ Unattended

`SinixZero.exe --aplicar recomendado` applies the recommended tweaks with no window. Only safe ones, unless you add `--riesgo moderado` or `--riesgo inseguro`.

<p align="center"><a href="https://github.com/proyect-cpu"><img src="docs/firma.png" alt="sinixmo, creator of SinixZero" width="100%"></a></p>

<p align="center">
  SinixZero is a project created by <a href="https://github.com/proyect-cpu"><b>sinixmo</b></a>.<br>
  <sub>© 2026-2027 sinixmo · <a href="LICENSE">MIT</a> license · Use it at your own risk</sub>
</p>
