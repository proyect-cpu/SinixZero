# Contributing

The most useful thing you can do is try SinixZero on your PC and [tell me what broke](https://github.com/proyect-cpu/SinixZero/issues/new/choose). It has been tested on very few machines.

Issues and pull requests can be in English or Spanish. The code and its comments are in Spanish.

## Fixing a translation

Open [`src/ingles.txt`](src/ingles.txt). Each line has the Spanish text, a tab, and the English text. Edit the part after the tab. You can do it from the GitHub website without installing anything.

## Suggesting a tweak

Before it goes in, a tweak needs:

- an official source, or a test that shows it does something;
- a way to undo it;
- an honest line about what you lose.

Tweaks live in [`src/catalogo.json`](src/catalogo.json). Copy a similar one and change its data. Latency myths (HPET, Nagle, disabling IPv6), Registry cleaners, and anything that touches Defender or removes Edge won't be accepted.

## Changing the code

You only need Windows. There is nothing to install.

```powershell
.\build.ps1            # builds dist\SinixZero.exe
.\build.ps1 -Test      # runs the tests, on a simulated PC
.\build.ps1 -Buttons   # builds dist\botones\SinixZero.exe, which presses every button in the demo
.\docs\list.ps1        # updates docs/TWEAKS.md after changing the catalog
```

It compiles with the C# 5 compiler included in Windows, so newer syntax such as `?.` or `$""` won't work.

Use `SinixZero.exe --demo` while you work. It never changes your PC.
