# Projects

Everything you make in Lufia Forge lives in a project: a `.lfproj` file that holds the ROM you started from and every change you made to it. The ROM you pick is never changed. When you want to play or share your hack, you export a ROM from the project. All of this is in the **File** menu.

## Starting a project from a ROM

1. Click **File > New Project from a ROM...** (`Ctrl+N`), or **New project from a ROM...** on the welcome screen.
2. Pick the ROM: Lufia 1 or Lufia II, `.sfc` or `.smc` (a copier header is taken off by itself). Fan hacks built on the US games work too, for example Restored and Recolor for Lufia 1, or Frue, Spekkio and the others for Lufia II.
3. The **New project** window opens. Give the project a name and check where it goes (see below).
4. Click **Create project**. The project is made and saved straight away, and the game's tab opens.

In the **New project** window:

- **Project name** starts as the ROM's file name (a date stamp from an exported copy is taken off).
- **Saved in** is the folder that holds your projects, by default `Documents\Lufia Forge Projects`. **Browse...** picks another.
- Under it you see the full path. Each project gets a folder of its own: `<folder>\<name>\<name>.lfproj`.

![The New project window: the project name, where it is saved, and the file it will be](images/projects-new.png)

If a project with that name is already in that folder, the window says **A project with this name is already there: pick another name.**

Some things can come up when you pick the ROM:

- **Checksum Warning**: the ROM's stored checksum doesn't match its contents. The ROM may be edited already, or a bad dump. You can still go on and make the project.
- **Wrong ROM**: the file isn't a game Lufia Forge edits. Nothing is made.
- **The Dutch Lufia II**: Lufia Forge edits the US layout, so it asks you for a Lufia II (USA) ROM, or a hack built on one, next, and puts the Dutch text, names and fonts into it. You can also pick the Dutch ROM inside a `.zip`.

Bookmarks and flag names you kept next to the ROM (the `.lfbookmarks.json` and `.lfflags.json` files) are copied along with the new project.

## Opening a project

- **File > Open Project...** (`Ctrl+O`), or **Open Project** on the toolbar. It starts in `Documents\Lufia Forge Projects`.
- **File > Recent Projects**, or the **Recent projects** list on the welcome screen: the last 12 projects you opened, newest first. If a project isn't where it was any more, Lufia Forge asks whether to take it off the list.
- **Double click a `.lfproj` file** in Explorer. The installed Lufia Forge sets this up for your Windows user, and puts it back if it goes missing.

If something isn't saved in the project you have open, Lufia Forge asks first: **Yes** saves it, **No** leaves without saving, **Cancel** stays.

### Fixes made when a project opens

When a project opens, Lufia Forge puts right a few known problems, either in the game itself or in what older versions of Lufia Forge wrote. Each one is a normal change: the status bar says what was fixed, and **Edit > Undo** takes it back. Examples: Lufia II's shrine maps `CF` and `F1`, which are drawn wrong in the US game; the battle window border on 8 MB Lufia II ROMs; data in the top 2 MB of an 8 MB Lufia II ROM when **Snes9x 1.51 mode** is on (see [Settings](settings)); and, in Lufia 1, the **Hold L to avoid random battles** patch and Foul Water with fast walking.

A project saved by a newer Lufia Forge doesn't open: update the app first (**Help > Check for Updates...**).

## Saving

- **File > Save Project** (`Ctrl+S`), or **Save Project** on the toolbar. Edits still waiting in a page are written in first.
- **Autosave**: the project saves itself every 5 minutes when something changed. It waits for a pause: not while you type, drag or have a dialog open (it tries again 20 seconds later). The status bar then says **Project saved on its own at** and the time.
- **Closing Lufia Forge** asks to save if something isn't saved.

If an edit in a page can't be written (a value out of range, say), the rest is saved and you are told which edits stayed in their tab.

### Save Project As

**File > Save Project As...** (`Ctrl+Shift+S`) saves the project as another file and goes on in that file. The project's name becomes the new file's name. Bookmarks and flag names go along. The old file stays as it was last saved.

### New Project From This One

**File > New Project From This One...** is the easy way to keep a version to go back to:

1. The window starts with the next name: a number at the end counts up (`p2` becomes `p3`, `Hack v9` becomes `Hack v10`), otherwise ` 2` is added. The folder starts as the one your project's folder is in.
2. Click **Make the copy**. Your project is saved, then copied into a new project in a folder of its own, and you go on working in the copy.
3. The old project stays exactly as it was. Open it from **File > Open Project...** or **Recent Projects** to go back to it.

The copy keeps everything: the changes, the map names, the bookmarks and the flag names.

![The New project from this one window](images/projects-copy.png)

## Exporting a playable ROM

- **File > Export ROM (dated copy)**, or **Export ROM** on the toolbar, writes a new ROM next to the project each time, named with the date and time, for example `My Hack_2026-11-29_14-05-33.sfc`. A window tells you where it went.
- **File > Export ROM As...** asks where to write it and what to call it.

The exported ROM has everything in the project, with its checksum fixed. Exporting doesn't save the project: **Save Project** does that.

> Tip: when you load a new export in your emulator, start a new game or load an in-game save. A savestate holds the old ROM's contents, so it can bring old data back.

## What is in a project file

A `.lfproj` file is a zip with:

- `project.json`: the project's name, when it was made and saved, the starting ROM's file name and checksum, the change log, and the names you gave maps and story flags.
- `base.sfc`: the ROM as it was when the project started, so the project works even if the ROM file is moved or deleted.
- `changes.bin`: the bytes that differ from that ROM now.
- `removed.json` (when there are any): Lufia II events you took off a map, kept so they can be put back.

The **change log** is a line for every change you made, with the date. It is also what [merging](merge) uses to tell which version two projects share.

Map names and flag names are kept in the project, not in the ROM. They don't take an undo step, but they do count as unsaved changes.

## Files next to the project

- `<project>.lfproj.bak`: the save before the last one. Each save writes a new file and swaps it in, so a failed save never leaves a broken project. If a project ever won't open, copy the `.bak` file and rename the copy to `.lfproj`.
- `<project>.sfc`: the ROM Lufia Forge writes for BizHawk when you test (see [Testing in the game](testing)). If some other file already has that name (your original ROM, say), it is never overwritten: the test ROM goes to `<project>.play.sfc` instead.
- Exported ROMs (`<project>_<date>.sfc`).
- `<project> (recovered <date>).lfproj`: only if Lufia Forge ever has to close after an error. It holds the changes that weren't saved yet; open it with **Open Project**. The project file itself is left alone.

> Note: most errors don't close Lufia Forge. It shows a message and keeps running, with the project still open. Save the project and open it again if a page acts oddly after that.

## Merging and exiting

- **File > Merge Another Project Into This One...** takes another project's changes into this one. See [Merging projects](merge).
- **File > Exit** closes Lufia Forge (asking to save first if needed).
