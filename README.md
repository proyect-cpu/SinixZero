<p align="center">
  <img src="docs/logo.png" width="84" alt="">
</p>

<h1 align="center">SinixZero</h1>

<p align="center">
  A Windows 11 cleaner and tweaker that tells you what it is about to do.<br>
  By <a href="https://github.com/proyect-cpu">sinixmo</a>
</p>

<p align="center">
  <a href="docs/TWEAKS.md">All 99 tweaks</a> ·
  <a href="docs/GUIDE.md">Guide</a> ·
  <a href="RELEASE_NOTES.md">Release notes</a> ·
  <a href="docs/README.es.md">Español</a>
</p>

<h3 align="center"><a href="https://github.com/proyect-cpu/SinixZero/releases/latest/download/SinixZero.exe">Download SinixZero.exe</a></h3>

<p align="center"><sub>Windows 11. One file for Intel, AMD and ARM, nothing to install.</sub></p>

<p align="center"><img src="docs/en/demo.webp" alt="Searching tweaks, cleaning, freeing memory and applying the recommended settings" width="860"></p>

Windows 11 ships with telemetry, ads in the Start menu, Copilot in several places and a handful of services most people never use. You can turn nearly all of it off, but the switches are scattered across Settings, the Registry and group policies.

SinixZero puts 99 of them in one window. Each one says what it changes, what you lose, and whether it is safe, moderate or unsafe. The original value is saved first, so you can put it back.

It is a single 750 KB file and it speaks English and Spanish.

## Getting started

1. [Download SinixZero.exe](https://github.com/proyect-cpu/SinixZero/releases/latest/download/SinixZero.exe) and open it.
2. The file isn't signed yet, so Windows may show a blue "Windows protected your PC" box. If you downloaded it from here, press **More info** and then **Run anyway**.
3. Press **Take it to zero** and review the list before applying.

To look around first without changing anything on your PC, run the demo from a terminal:

```powershell
.\SinixZero.exe --demo
```

The [releases page](https://github.com/proyect-cpu/SinixZero/releases) also has a zip with the license and notes, and the SHA256 of each file. If you'd rather not trust a download, you can [build it yourself](docs/GUIDE.md#building) with the compiler that comes with Windows.

It is still a beta, tested on very few machines. The [release notes](RELEASE_NOTES.md) list what has been tested and what hasn't.

## What's in it

### Tweaks

![The list of tweaks, with a risk label on each one](docs/en/tweaks.webp)

Telemetry, Copilot and other AI features, Edge, ads, performance, games, services, built-in apps and a few personal preferences. Search, filter by risk, or let it select what makes sense for your PC. "See what changes" shows the exact Registry values before you apply anything, and the [full list](docs/TWEAKS.md) is public.

After a Windows update, it checks whether your tweaks are still in place and shows which ones were reverted.

### Cleanup

![Cleanup results grouped by browser, Windows, programs and games](docs/en/cleanup.webp)

Temporary files, browser caches, game launchers, old drivers and logs. It also finds apps it has no entry for, because anything built on Chromium or Firefox stores its cache the same way. Cookies and history are never selected by default. There are tabs for large files, duplicates and installed programs too.

### Memory

![Memory usage and the list of programs using it](docs/en/memory.webp)

It asks idle programs to release memory they aren't using, and leaves alone whatever you have in front of you. Then it measures again ten seconds later and tells you how much of the gain is left. If you already have plenty of free RAM, it says so.

### Game mode

While a game is full screen, background programs are moved to Windows' efficiency mode, and restored when you leave. Calls, audio, recording software and Vanguard are left alone.

How much it helps depends on what you have open. In a test program on a Core Ultra 7 155H, eight background tasks dropped it to 55 fps, and game mode brought it up to 68. With nothing running in the background there was no difference.

## What it won't do

- Touch Defender, the firewall, UAC or the Windows Update services.
- Uninstall Edge or WebView2. Other apps need them.
- Select an unsafe tweak for you.
- Make a modern PC twice as fast. Expect less noise and more privacy, not miracles.

Two things can't be undone from the app: files you delete with the cleaner, and built-in apps you remove. Those have to be reinstalled from the Store.

## Can I trust it?

It's reasonable to be wary of a program that asks for administrator rights, so here is what you can check:

- It has no networking code. It collects nothing and sends nothing.
- [Every tweak](docs/TWEAKS.md) is listed with the exact value it changes, and the cleanup paths are in [limpieza.json](src/limpieza.json) and, for browsers and apps it detects, in [Limpieza.cs](src/Limpieza.cs). The tweak list is generated from the program, and the tests fail if the two don't match.
- Each change to the code is [built and tested in public](https://github.com/proyect-cpu/SinixZero/actions). The tests apply, undo and clean for real on throwaway machines.
- It builds with the compiler that comes with Windows, so you don't have to take the download on faith.

### Antivirus warnings

Some antivirus programs flag SinixZero. On January 1, 2027, [VirusTotal](https://www.virustotal.com/gui/file/d22133ee5f4f2b28438faaa456d7975bcd3eea34bd9d77a671d3d6914c873ff2) showed 12 of 70 for version 0.7.1, Microsoft and Bitdefender among them. Seven of the 12 give the same Bitdefender name. The names are generic ("Variant", "ML", "Anomalous") rather than a known virus. Defender on my own PC found nothing.

I believe these are false positives. The program is new, it isn't signed, and it changes the Registry, services and other processes, which is also what malware does. I'm reporting it to the vendors. Version 0.7.1 also stopped using an encoded PowerShell command, but that didn't change the result.

Don't turn off your antivirus to use it. If yours blocks the file and you aren't sure, wait, or read the source and [build it yourself](docs/GUIDE.md#building).

### Testing

It is still new and has been tested on few PCs. If it works on yours, or doesn't, [let me know](https://github.com/proyect-cpu/SinixZero/issues/new/choose).

## Resource use

With the window open and idle it sits between 8 and 17 MB in Task Manager. It climbs to around 73 MB while you move through the pages and drops again when you stop. The optional background mode reserves about 17 MB.

More numbers, and how they were measured, are in the [guide](docs/GUIDE.md#resource-use).

## Setting up several PCs

```powershell
Start-Process .\SinixZero.exe '--apply recommended --output result.txt' -Wait
```

Run it as administrator. It only applies safe tweaks unless you ask for more. See [all the options](docs/GUIDE.md#command-line).

## Feedback

Report bugs and ideas in [Issues](https://github.com/proyect-cpu/SinixZero/issues/new/choose). To fix a translation or add a tweak, see [CONTRIBUTING](CONTRIBUTING.md). For security problems, see [SECURITY](SECURITY.md).

Made by [sinixmo](https://github.com/proyect-cpu) and released under the [MIT license](LICENSE).
