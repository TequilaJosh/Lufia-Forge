# Settings, updates and About

**Edit > Settings...** holds Lufia Forge's own settings. They are the same for every project and are kept on your computer, not in a project. The **Help** menu checks for a newer Lufia Forge and shows the version and the people behind it.

![The Settings window with Snes9x 1.51 mode](images/settings.png)

## Settings

Open **Edit > Settings...**, change what you want and click **OK** (**Cancel** keeps everything as it was). There is one setting for now.

### Snes9x 1.51 mode (Lufia II: 8 MB ROMs)

Snes9x 1.51 and other old Snes9x versions can't read the last 2 MB of an 8 MB Lufia II ROM: they show the 2 MB before it there instead, so anything kept there breaks. With **Snes9x 1.51 mode** on, Lufia Forge never writes there. New map info, chests, encounters, new maps, new sprites and the map name box go where every emulator reads them.

- It is **on** unless you turn it off.
- With it on, anything an older Lufia Forge put in those 2 MB is moved when a project opens. The status bar says what moved, and **Edit > Undo** takes it back.
- Turning it on while a project is open moves that project's data out of the top 2 MB right away, as one undo step.
- Turn it off only if your hack is played on emulators that read the whole ROM (a current Snes9x, bsnes, BizHawk). Lufia Forge then uses those 2 MB first again, which gives you 2 MB more room.

It only matters for Lufia II ROMs grown to 8 MB (see [Lufia II settings](l2-settings)). Lufia 1 and smaller Lufia II ROMs aren't affected.

## Check for Updates

**Help > Check for Updates...** asks GitHub for a newer Lufia Forge.

- If there is one, it tells you the new version and the one you have, and asks whether to download and install it. Lufia Forge then restarts in the new version.
- If your project has unsaved changes, it is saved before the restart. If it can't be saved, Lufia Forge doesn't restart, so nothing is lost: save the project (or use **Save Project As...**) and check again.
- Lufia Forge also checks quietly each time it starts, and only says something when there is an update.
- Beta versions get the newest beta releases too; stable versions only get stable releases.
- Updates only work in the installed Lufia Forge (installed with `LufiaForge-win-Setup.exe`). A copy that wasn't installed says so.

If GitHub can't be reached (no internet, say), the check tells you and Lufia Forge carries on as normal.

## About & Thanks

**Help > About & Thanks** shows the version you have, the people who helped shape Lufia Forge with testing, bug reports and ideas, and the earlier work it builds on (FlamePurge's Restored, the Lufia Recolor patch, L1ME, and the text encoding research). **Close** shuts it.

![The About and Thanks window](images/settings-about.png)

Lufia Forge is an unofficial fan tool. It contains no game data and edits ROMs you own.
