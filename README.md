<p align="center">
  <img src="docs/logo.png" width="84" alt="">
</p>

<h1 align="center">SinixZero</h1>

<p align="center">
  A Windows 11 cleaner and tweaker that tells you what it is about to do.<br>
  By <a href="https://github.com/proyect-cpu">sinixmo</a>
</p>

<p align="center">
  <a href="https://github.com/proyect-cpu/SinixZero/releases">Download</a> ·
  <a href="docs/GUIDE.md">Guide</a> ·
  <a href="NOTAS.md">Release notes</a> ·
  <a href="README.es.md">Español</a>
</p>

<p align="center"><img src="docs/en/demo.webp" alt="Searching tweaks, cleaning, freeing memory and applying the recommended settings" width="860"></p>

Windows 11 ships with telemetry, ads in the Start menu, Copilot in several places and a handful of services most people never use. You can turn nearly all of it off, but the switches are scattered across Settings, the Registry and group policies.

SinixZero puts 99 of them in one window. Each one says what it changes, what you lose, and whether it is safe, moderate or unsafe. The original value is saved first, so you can put it back.

It is a single 750 KB `.exe`. Nothing to install, and it speaks English and Spanish.

## Try it

Download the zip from [Releases](https://github.com/proyect-cpu/SinixZero/releases) and extract it. To look around without touching your PC, run the demo:

```powershell
.\SinixZero.exe --demo
```

When you want the real thing, open `SinixZero.exe`. The file is not signed, so SmartScreen will probably complain. Every release includes a SHA256, and you can [build it yourself](docs/GUIDE.md#building) with the compiler that comes with Windows.

It is still a beta, tested on very few machines. The [release notes](NOTAS.md) list what has been tested and what hasn't.

## What's in it

### Tweaks

![The list of tweaks, with a risk label on each one](docs/en/tweaks.webp)

Telemetry, Copilot and other AI features, Edge, ads, performance, games, services, built-in apps and a few personal preferences. Search, filter by risk, or let it select what makes sense for your PC. "See what changes" shows the exact Registry values before you apply anything.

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

## Resource use

With the window open and idle it sits between 8 and 17 MB in Task Manager. It climbs to around 73 MB while you move through the pages and drops again when you stop. The optional background mode reserves about 17 MB.

More numbers, and how they were measured, are in the [guide](docs/GUIDE.md#resource-use).

## Setting up several PCs

```powershell
Start-Process .\SinixZero.exe '--apply recommended --output result.txt' -Wait
```

Run it as administrator. It only applies safe tweaks unless you ask for more. See [all the options](docs/GUIDE.md#command-line).

## Feedback

Bugs, ideas and bad translations go in [Issues](https://github.com/proyect-cpu/SinixZero/issues).

Made by [sinixmo](https://github.com/proyect-cpu) and released under the [MIT license](LICENSE).
