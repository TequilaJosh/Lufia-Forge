# Welcome to Lufia Forge

Lufia Forge is an editor for the SNES games **Lufia & the Fortress of Doom** (Lufia 1) and **Lufia II: Rise of the Sinistrals**, US versions, and the fan hacks built on them. You start a project from your ROM, change maps, events, cutscenes, text, monsters, items, graphics, music and more, try it in the game, and export a playable ROM. The ROM you start from is never changed: everything you do is kept in the project.

![The Lufia Forge window with a project open: the menus and buttons at the top, the game's tab with its page list on the left, and the status bar at the bottom](images/start.png)

## Using this guide

- Press **F1** on any page of Lufia Forge and the guide opens on that page. **Help > Help Guide** does the same.
- The list on the left has every page of the guide, in the same groups as the app. Type in the search box (`Ctrl+F`) to keep only the pages that have all your words; the words are marked on the page.
- Links in gold take you to another page; **Back** and **Forward** (`Alt+Left`, `Alt+Right`) go through the pages you looked at.
- Click a picture to see it full size. `Ctrl` + mouse wheel makes the text bigger or smaller.
- The guide can stay open next to Lufia Forge while you work.

## The window

From top to bottom:

- **The menus**: **File** (projects and exporting, see [Projects](projects)), **Edit** (undo, the history, [Start from a Clean Slate](clean-slate) and [Settings](settings)) and **Help** (**Help Guide**, **Check for Updates...** and **About & Thanks**).
- **The toolbar**: **Open Project**, **Save Project**, **Apply**, **Export ROM**, **Undo** and **Redo**. A green **ROM Loaded** chip shows once a project is open.
- **The tabs**: one tab for the game, then the tools.
- **The status bar**: what the last action did on the left (with more detail in grey next to it), and the game that is open on the right, for example `Lufia Forge | Lufia II (US SNES)`. Most pages also have a status line of their own at the bottom.

The window title shows the project's name, with a `*` after it while something isn't saved yet.

### The Apply button

Most pages let you change a record (a monster, an item, a map) and write it into the project when you pick another record, change page, save, export or play. **Apply** writes the edits of every tab into the project right now. You rarely need it, but it is there when you want to be sure.

## The tabs

Only one game tab shows, the one for the ROM that is open:

- **Lufia II** shows for a Lufia II ROM. See the [Lufia II overview](l2-overview).
- **Lufia** shows for a Lufia 1 ROM (and before any project is open).

The other tabs are the same for both games:

- **Patch Manager**: ready-made fixes and features, fan patches and IPS patches. See [Patch Manager](patch-manager).
- **Memory Monitor**: plays the game in BizHawk inside Lufia Forge and shows the game's memory live. See [Memory Monitor](memory-monitor).
- **Disassembler**: reads the game's code. See [Disassembler](disassembler).
- **ROM Info**: the ROM's header, size and checksum, and for Lufia 1 how the ROM has been edited. See [ROM Info](rom-info).

### The page list in a game tab

Inside a game tab, the list on the left holds the pages, in groups with gold headers. Click a page to open it.

In the **Lufia II** tab: **Overview**, then **World** (**Maps**, **Worlds**, **Text**, **Events**, **Cutscenes**, **Game start**, **Treasure**, **Exits**, **Music**), **Battle** (**Monsters**, **Monster attacks**, **Encounters**, **Items**, **Spells**, **IP attacks**, **Animations**, **Shops**), **Heroes** (**Characters**, **Capsule monsters**) and **Other** (**Graphics**, **Credits**, **Randomizer**, **Settings**).

In the **Lufia** tab: **World** (**Map Editor**, **Events**, **Cutscenes**, **Text**), **Party** (**Characters**, **Character Magic**, **Growth & EXP**, **Sprites**, **Prologue Items**), **Items & magic** (**Items**, **Shops**, **Spells**), **Battle** (**Monsters**, **Encounters**, **Backgrounds**), **Sound** (**Music**), **Look** (**Title screen**, **Credits**, **Palettes**, **Graphics**) and **Game** (**Settings & patches**).

Each page has its own guide page: see the contents list.

## The welcome screen

Before a project is open you see the welcome screen. It has **New project from a ROM...** and **Open a project...**, your **Recent projects** (click one to open it), and a short card for each part of the app. **Continue without a ROM** closes the welcome screen, for when you only want the Memory Monitor and BizHawk.

![The welcome screen, shown before any project is open](images/start-welcome.png)

## Your first hour

1. **Make a project.** Click **New project from a ROM...** (or **File > New Project from a ROM...**, `Ctrl+N`), pick your `.sfc` or `.smc` ROM, give the project a name and click **Create project**. See [Projects](projects).
2. **Look around.** Open a page from the list on the left, for example **Items** or **Monsters**, and click a few records.
3. **Change something small.** Rename an item or change a monster's HP. The status bar says what changed.
4. **Take it back if you want.** **Edit > Undo** (`Ctrl+Z`) takes back any change, in any tab. See [Undo and the history](undo).
5. **Try it in the game.** Lufia Forge comes with BizHawk. The **Memory Monitor** tab's **Launch BizHawk** button plays the project as it is now; in Lufia II the Cutscenes, Events and Game start pages have their own buttons. See [Testing in the game](testing).
6. **Save.** **Save Project** (`Ctrl+S`). The project also saves itself every 5 minutes, and asks before closing if something isn't saved.
7. **Export.** **File > Export ROM (dated copy)** writes a playable ROM next to the project, named with the date and time. Load it in any emulator.

> Tip: start your test from a new game or an in-game save, not an old savestate. A savestate holds the old ROM's contents and can undo your changes while you play.

## Where to go next

- [Projects](projects): making, saving, copying and exporting projects.
- [Undo and the history](undo): taking changes back.
- [Testing in the game](testing): playing your changes in BizHawk.
- [Merging projects](merge): bringing someone else's work into your project.
- [Start from a clean slate](clean-slate): taking the story out to build your own.
- [Settings, updates and About](settings): the app's own settings.
