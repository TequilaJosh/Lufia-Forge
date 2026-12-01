# Testing in the game

The best way to check a change is to play it. Lufia Forge comes with the BizHawk emulator and can open your project in it with one click, as it is right now, without exporting first. For Lufia II you can also start a new game right where a cutscene happens, with the story flags and the party set. You can also export a ROM and play it in any emulator.

![The Test in the game section of a Lufia II cutscene: the point the party starts on, the party, and the Test in the game and Normal start buttons](images/testing.png)

## How it works

Every way of testing first writes the edits still waiting in your pages into the project, then writes the project's ROM to a file next to the project, `<project>.sfc` (or `<project>.play.sfc` when some other file already has that name, so your own ROM is never overwritten). BizHawk then opens that file. You don't need to save or export first.

BizHawk is installed with Lufia Forge, in the `BizHawk` folder next to the app, and Lufia Forge finds it there by itself. If it isn't there, the status line says where it looked and where the ROM was written, so you can open it yourself.

> Tip: start a new game, or load an in-game save. Don't load a savestate made with an older version of your ROM: a savestate holds the old ROM's contents and can bring old data back. The test ROM keeps the same name each time, so BizHawk keeps your in-game saves between tests.

## Both games: the Memory Monitor

The **Memory Monitor** tab plays the game inside Lufia Forge:

1. Open the **Memory Monitor** tab.
2. Click **Launch BizHawk**. The project's ROM is written fresh and BizHawk opens docked inside the tab.
3. **Undock** floats BizHawk as its own window, always on top; **Re-dock** puts it back.

If BizHawk is already open, Lufia Forge takes that window and tells it to load the project's ROM. To see the game's memory live, the Lufia Forge tool has to be open in BizHawk (**Tools > External Tools** in BizHawk); the light next to the buttons turns green when it is connected. See [Memory Monitor](memory-monitor).

After you change something, click **Launch BizHawk** again (close BizHawk first if it is docked), or export the ROM, and start again from a new game or a save.

## Lufia II: Test in the game

On the Lufia II **Cutscenes** and **Events** pages, the event editor has a **Test in the game (or start the game here)** section under the stage. It starts a new game right on the event's map:

1. Pick the event or cutscene, and tick the story flags above for the point of the story you want to test.
2. Open **Test in the game (or start the game here)**.
3. Pick the preset point the party starts on. The game's own point is picked if there is one. On a map the party only reaches through exits, you get **a new preset point** where an exit arrives (or where the party stands on the stage), and it is added for you.
4. Check **Party**: the story's party at that point and the heroes the cutscene uses are ticked. Tick or untick to change it.
5. Click **Test in the game**.

BizHawk opens in its own window (one it opened before is closed first). Start a new game: you begin on that map with the flags on and the party you picked. A scene or a step-on event plays at once; a talk event plays when you talk to the character (or at once, if the event doesn't speak as the character talked to). If the event ends by going to another map's scene, the game carries on there.

Before testing, Lufia Forge also tidies the event: texts too long for the box are broken to fit, a ring or screen effect left going at the end is ended, and the like. The status line says what it did.

**Normal start** puts the game's own opening back.

> Note: the test start is a real change to your project (made in the scene list as scenes `F0` and up), and it stays in exported ROMs. Press **Normal start** before you share your hack, unless you want the game to start there. **Edit > Undo** also takes it back.

### Other Lufia II starts

- The **Game start** page sets where a new game starts for good (a map, a cutscene, a point and story flags) and has its own **Play in BizHawk** button. See [Game start](l2-game-start).
- The **Maps** page has **Test start (for test ROMs)** in **Map settings, size, characters, new map, test start**: type a preset point and click **Start here**, and a new game starts on this map with Maxim and no opening. **Normal start** puts the opening back. See [Lufia II maps](l2-maps).

### 8 MB Lufia II ROMs

An 8 MB Lufia II ROM needs BizHawk's **BSNESv115+** (or Snes9x) core. BizHawk's older **BSNES** core can't run it: the game stops at the Natsume logo. Lufia Forge warns you when BizHawk is set to that core. In BizHawk pick **Config > Preferred Cores > SNES > BSNESv115+**, then open the ROM again.

Old Snes9x versions (1.51, 1.52) can't read the top 2 MB of an 8 MB ROM. Keep **Snes9x 1.51 mode** on in [Settings](settings) if your players might use them.

## Lufia 1: test starts

Lufia 1 has no one-click test button, but you can skip the opening so a test run starts where you want:

- The Lufia 1 **Map Editor** has **Test start (for test ROMs)** in **Map settings, new map, characters, test start** (not on the world map). Pick a mode and click **Set**:
  **Normal start (off)** plays the opening as usual. **Fortress of Doom (prologue)** goes straight to the file select at power-on, and a new game starts the prologue. **Skip the prologue** goes to the file select, and a new game starts the Hero's game. **This map** puts the prologue party on the open map at the **arrival** point you type (1 is the first).
- The **Patch Manager** has the same thing as **Test start (skip the opening)**, under **Testing**. See [Patch Manager](patch-manager).
- **Hold L to avoid random battles** (Patch Manager, **Battle**) is handy while walking around to check things.

After setting a test start, launch BizHawk from the Memory Monitor (or export the ROM) and reset the game. A test start needs the 2 MB ROM, so a 1 MB ROM is expanded when you set one. Set it back to **Normal start (off)** before you share your hack.

While the game runs in BizHawk with the Lufia Forge tool open, the Lufia 1 **Events** page's **Live flags** tab shows the story flags changing as you play, and the cutscene timeline's **Follow the game** box follows the line the game is running. See [Lufia 1 events](l1-events) and [Lufia 1 cutscenes](l1-cutscenes).

## Other emulators

**File > Export ROM (dated copy)** or **Export ROM As...** writes a playable ROM you can load in any emulator. Expanded ROMs work in BizHawk, Snes9x and bsnes. See [Projects](projects).
