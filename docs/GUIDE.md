# SinixZero guide

[Back to the main page](../README.md) · [Español](GUIA.md)

[Using it](#using-it) · [Recommended tweaks](#recommended-tweaks) · [Game mode](#game-mode) · [Cleanup](#cleanup) · [Memory](#memory) · [Good to know](#good-to-know) · [Resource use](#resource-use) · [Command line](#command-line) · [Shortcuts](#shortcuts) · [Building](#building) · [Contributing](#contributing)

## Using it

1. Open `SinixZero.exe`, or `SinixZero.exe --demo` to look around without changing anything.
2. Press **Take it to zero**, pick a selection, or choose tweaks one by one. **See what changes** lists every value.
3. Accept the administrator prompt and press **Apply**.

To go back, press **Undo** on a tweak, or **Repair > Undo all**. Original values are stored in `C:\ProgramData\SinixZero\originales.json`. If you delete that file, SinixZero can no longer undo anything.

| Risk | Meaning |
| --- | --- |
| Safe | Doesn't break common features. Anything you lose is listed in the tweak. |
| Moderate | You may lose something you use, such as the printer or Game Pass. |
| Unsafe | Lowers your PC's protection. Never selected for you, and you have to accept the risk. |

There are two unsafe tweaks: turning off memory integrity, and turning off automatic updates.

## Recommended tweaks

Recommended mode selects the safe tweaks that suit your PC. It leaves out:

- matters of taste, like where the taskbar icons go;
- anything that could delete your data, like removing Solitaire;
- removing animations and transparency, if you have more than 8 GB of RAM;
- turning off game recording, if you have the Xbox app;
- anything that breaks Windows Insider, if you are in the program.

## Game mode

Game mode adds three tweaks to the recommended ones: mouse acceleration, the Sticky Keys prompt and the controller's center button. It also blocks the tweaks that turn off something Vanguard may require. If Vanguard is installed, SinixZero starts in this mode.

With the background mode on, it slows down other programs while a game is full screen. They go into Windows' efficiency mode with a lower priority, and each one is restored when you leave the game. It doesn't need administrator rights.

These figures come from a test program that splits its work across 6 threads, on a laptop with a Core Ultra 7 155H running on battery. It isn't a real game, and other processors will behave differently.

| In the background | Without it | With it |
| --- | --- | --- |
| Almost nothing | 55 fps | 55 fps |
| 8 tasks at half load | 55 fps | 68 fps |
| Every core busy | 2 to 11 fps | 104 fps |

It never touches the game or its folder, Windows, Vanguard or other anti-cheats, calls, audio, recording, controllers, or anything you mark as **Don't touch**.

## Cleanup

Leftover files are measured first and deleted only when you press the button. Programs that are open are skipped, and it can ask them to close if you agree. At the end you see how much each item freed and what was in use.

What you delete here doesn't go to the Recycle Bin. Large files and duplicates do.

In the Temp folder, it sets aside folders that look like someone's work, for example if they contain a `.git` folder or documents. It judges by file type, so check **See files** if you keep things there.

There is no Registry cleaner. Microsoft [doesn't support them](https://support.microsoft.com/topic/microsoft-support-policy-for-the-use-of-registry-cleaning-utilities-0485f4df-9520-3691-2461-7b0fd54e8b3a).

## Memory

**Free up** watches which processes are working for a second and trims the idle ones. It doesn't close them. They may take a moment to respond when you go back to them.

Optional, all off by default:

- **Free up when memory is low**: below 10, 20 or 30%, at most every 5 minutes.
- **Keep running in the background**: an icon next to the clock. Twice a day it also checks whether something reverted your tweaks.
- **Free up when a game starts**, and **Trim what you've forgotten** for programs idle for 10 minutes. Both need the background mode.

**Deep clean** also empties the file cache. That doesn't give you more available memory, because Windows already counts it as available. It's there for games that stutter with a full cache.

## Good to know

- Telemetry can't be turned off completely on Home and Pro. Microsoft [only allows level 0 on Enterprise, Education and Server](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-system).
- Edge and Chrome will say they are managed by your organization. That's normal: these are their official policies.
- A major update can revert tweaks. The update SinixZero points to is a guess based on dates, not proof.
- There are no tweaks for HPET, IPv6 or Nagle's algorithm. Their effect isn't proven.

## Resource use

Measured on a Windows 11 laptop with a 2880x1800 screen at 200%.

| State | Task Manager | Reserved | CPU |
| --- | --- | --- | --- |
| Window open, idle | 8 to 17 MB | 67 MB | 1 to 2% of a core |
| Moving through every page | up to 73 MB | up to 106 MB | depends |
| Background mode | about 5 MB | 17 MB | close to 0 |

The background process can't go over 67 MB, because Windows enforces a limit on it. For reference, an empty window of the same size built with the same toolkit (WPF) already reserves 45 MB.

When you stop using it for 8 seconds, SinixZero returns memory it no longer needs. Windows gives it back if it's needed again.

On first run it writes `%LOCALAPPDATA%\SinixZero\arranque.jit`, about 6 KB, so it opens faster next time. You can delete it.

## Command line

Run these as administrator.

| Option | What it does |
| --- | --- |
| `--apply recommended` | Applies what the app recommends for that PC. Doesn't remove apps. |
| `--apply file.json` | Applies a selection saved with **Tweaks > Save…**. |
| `--risk moderate` or `unsafe` | Allows up to that level. By default, only safe tweaks. |
| `--no-restore-point` | Skips the restore point. Otherwise, if Windows can't create one, nothing is changed. |
| `--output file.txt` | Writes what was applied, what was skipped and why. |
| `--demo` | Opens the demo. |
| `--idioma en` or `es` | Sets the language. By default it follows Windows. |

Exit codes: 0 done, 1 a tweak failed, 2 bad command, 3 not administrator, 4 no restore point.

If Vanguard is installed, tweaks that affect it are always skipped.

## Shortcuts

`Ctrl+1` to `Ctrl+7` switch pages, `Ctrl+F` searches and `Esc` clears the search box.

## Building

You don't need to install anything. It uses the .NET Framework compiler included in Windows.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

`-Pruebas` runs the tests against a simulated PC. `-Botones` builds a version that opens the demo and presses every button. `-Paquete` creates the release zip.

On GitHub, the `Windows limpio` workflow applies, undoes and cleans for real on throwaway machines.

## Contributing

The code and its comments are in Spanish. Tweaks are in [`src/catalogo.json`](../src/catalogo.json), cleanup paths in [`src/limpieza.json`](../src/limpieza.json) and the English text in [`src/ingles.txt`](../src/ingles.txt), one line each: Spanish, a tab, English. The tests fail if a translation is missing.

SinixZero was written from scratch. Some ideas and Registry keys were checked against [WinUtil](https://github.com/ChrisTitusTech/winutil), [Win11Debloat](https://github.com/Raphire/Win11Debloat), [privacy.sexy](https://github.com/undergroundwires/privacy.sexy), [Winhance](https://github.com/memstechtips/Winhance), [BleachBit](https://github.com/bleachbit/bleachbit), [WinMemoryCleaner](https://github.com/IgorMundstein/WinMemoryCleaner) and Microsoft's documentation. The [Spanish guide](GUIA.md#referencias-consultadas) has the full list.
