# SinixZero 0.7.1 beta 1

[Español](docs/NOTAS.md)

> If you are on 0.6.0, please update. Cleaning "Windows internet cache" in that version could delete attachments opened and edited from classic Outlook.

> Some antivirus programs flag SinixZero. VirusTotal showed [12 of 70](https://www.virustotal.com/gui/file/d22133ee5f4f2b28438faaa456d7975bcd3eea34bd9d77a671d3d6914c873ff2) for 0.7.1, with generic names. I believe they are false positives and I'm reporting them. Don't turn off your antivirus to use it. [More about this](https://github.com/proyect-cpu/SinixZero#antivirus-warnings).

## What's new in 0.7.1

- The commands it sends to PowerShell, to remove apps and create the restore point, are no longer encoded and no longer bypass the execution policy. They did nothing hidden, but malware often does the same. It didn't reduce the antivirus warnings.

## What's new in 0.7.0

- The app is now in English too. It follows the language of Windows, and a button in the sidebar switches it. The command line also accepts English: `--apply recommended`.
- Much lower memory use. On the same laptop, with the window idle, Task Manager went from 58 MB to between 8 and 17. After visiting every page it went from 85 to 11 MB, once you stop using it.
- The ring on each page has a single gradient, and lights up as you complete things.
- The whole menu fits in a small window. The last item could end up hidden.
- Opening a page for the first time no longer stutters.

## What has been tested

Tested on one Windows 11 Home PC and on GitHub's throwaway machines with Windows 11 Enterprise (ARM) and Windows Server 2025. It may fail on yours in ways it didn't here.

| Part | Result |
| --- | --- |
| Tweaks | 83 of 99 applied and undone for real. Values were the same at the end. |
| Built-in apps | 11 of 14 removed for real. |
| Cleanup | About 3.5 GB deleted. History, passwords and cookies were intact. |
| Memory | Freed 1.1 GB in normal use, 1.0 GB ten seconds later. |
| Game mode | With a full-screen test window, it slowed down 33 processes and restored all of them. Not tested with long sessions of real games. |
| Buttons | A test presses the ones in the demo, in both languages, and fails if one does nothing. |

The tweak tests confirm that a change is written, detected and undone. They don't confirm that you will notice its effect.

Not tested yet: removing the Copilot, LinkedIn and Power Automate apps; turning off the Fax service; restarting with the two unsafe tweaks on; leaving the background mode running for several days; Windows 11 Pro.

## Known problems

- Windows may refuse to remove the widgets. Do it in Settings > Personalization > Taskbar.
- The cleaner sets aside Temp folders that look like someone's work, but it judges by file type. Check **See files** if you keep things there.

## If something goes wrong

Press **Undo** on the tweak, or **Repair > Undo all**. If that isn't enough, open System Restore in Windows and choose the point called SinixZero. Then tell me in [Issues](https://github.com/proyect-cpu/SinixZero/issues).

Files deleted by the cleaner don't go to the Recycle Bin, and removed apps have to be reinstalled.
