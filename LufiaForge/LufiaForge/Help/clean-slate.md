# Start from a clean slate

**Edit > Start from a Clean Slate...** takes the story out of the game so you can build your own on the same world. Every event and cutscene, every character standing on a map and all the treasure go. The maps, graphics, monsters, items, spells and music stay. You pick where a new game starts.

![The Start from a clean slate window, with the map and point where a new game starts](images/clean-slate.png)

## What goes and what stays

Taken out:

- Every event and cutscene: what happens when you enter a map, talk to someone or step somewhere.
- Every character placed on a map, including shopkeepers, innkeepers and priests, so the shops, inns and churches go with them.
- Step-on areas (Lufia 1) and cutscene triggers (Lufia II).
- All treasure: chests, gold and hidden items.

Kept:

- The maps as they are built: layout, tiles, exits, doors and arrival points.
- Graphics, monsters, encounters, items, spells and music.
- Lufia 1: the title stage (map `4F`), whose events start the game.
- Lufia II: puzzles, secret passages and preset points, and the key items of the maps' locked doors.

> Note: chests are drawn into a map's tiles, so after the clear they still show, but do nothing. Paint them over in the map editor if they shouldn't be there.

## How to do it

1. Open your project and click **Edit > Start from a Clean Slate...**. Edits still waiting in your pages are written into the project first.
2. Under **A new game starts here, with the Hero** (Lufia 1) or **A new game starts here, with Maxim** (Lufia II), pick the map.
3. Pick where the party stands on it: an **Arrival point** in Lufia 1 (numbered from 1), a **Preset point** in Lufia II. Each is shown with its x and y. The map list starts on map `04` in Lufia 1 and Elcid (`03`) in Lufia II. In Lufia II only maps with a preset point are listed; in Lufia 1, **Clear the story** stays greyed out on a map with no arrival point.
4. Click **Clear the story**.

The status bar then says how many events, characters and chests (or treasure spots) were taken out, and on which map a new game starts. All the pages read the project again.

The whole clear is one step: **Edit > Undo** takes it all back. If anything goes wrong while clearing, nothing is changed and you get a message saying why.

## What a new game does afterwards

- Lufia 1: after the file select and the name entry, the Hero alone starts on the map and arrival point you picked, with that map's music. The prologue and the opening story are skipped.
- Lufia II: Maxim alone starts on the map and preset point you picked, and the screen fades in. The game's opening is gone.

Try it with a new game in BizHawk (see [Testing in the game](testing)).

## Gotchas

- Patches that work through the story's events have nothing left to work with afterwards: Lufia 1's **Test start**, **Visible monsters** and the **Ancient Cave**.
- In Lufia II the start can only be moved on a ROM whose new-game code is the US game's, and the start map needs room for its start scene. If not, you are told and nothing changes: pick another map.
- Make a copy first if you may want the story back later: **File > New Project From This One...** (see [Projects](projects)). Undo also works, until you close the project.

## Next steps

Build your story with the event and cutscene pages: [Lufia II events](l2-events) and [Lufia II cutscenes](l2-cutscenes), or [Lufia 1 events](l1-events) and [Lufia 1 cutscenes](l1-cutscenes). In Lufia II the [Game start](l2-game-start) page changes where a new game starts later on.
