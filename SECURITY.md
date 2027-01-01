# Security

SinixZero runs as administrator when it applies tweaks, so security problems matter here.

## Reporting a problem

Please don't open a public issue for anything that could be used to harm someone. Use [Report a vulnerability](https://github.com/proyect-cpu/SinixZero/security/advisories/new) instead. Only the maintainer can see it. English and Spanish are both fine.

Say which version you used, what happens, and how to reproduce it. This is a one-person project, so an answer may take a few days.

## Supported versions

Only the [latest release](https://github.com/proyect-cpu/SinixZero/releases/latest) gets fixes. Version 0.6.0 has a known bug that can delete edited attachments opened from classic Outlook. Don't use it.

## What the program does and doesn't do

- It has no networking code. It collects nothing and sends nothing. One of the repair tools, `DISM`, is Microsoft's and may download files from Windows Update.
- It asks for administrator rights only for what Windows requires them: applying or undoing tweaks, cleaning system folders, repairs, and a few settings shared by every user.
- It stores the original values in `C:\ProgramData\SinixZero`, and your preferences in `HKCU\Software\SinixZero`.
- It never changes Defender, the firewall, UAC or the Windows Update services. Two tweaks do lower your protection: turning off memory integrity and turning off automatic updates. They are marked unsafe and are never selected for you.

Every tweak is listed in [docs/TWEAKS.md](docs/TWEAKS.md), and the cleanup paths are in [src/limpieza.json](src/limpieza.json) and [src/Limpieza.cs](src/Limpieza.cs).

## Checking a download

Each release includes `SHA256SUMS.txt`. Compare it with your file:

```powershell
Get-FileHash .\SinixZero.exe -Algorithm SHA256
```

The program isn't code-signed yet, so Windows may warn you the first time you open it. Some antivirus programs also flag it. See [what is known about that](README.md#antivirus-warnings).
