# Game settings (Lufia II)

The Lufia II Settings page holds settings for the whole game: how often random battles happen, walking speed, selling prices, the highest level and the higher limits patch, the map name box, the mini map, the ROM's size, tools for fan hacks' data, and the names of the game's sounds.

![The Lufia II Settings page](images/l2-settings.png)

Each change is written to the ROM at once. **Edit > Undo** takes it back. If a setting is greyed out, that part of the ROM has been changed some other way (by another patch or a fan hack), and the line at the top of the page says so.

For Lufia Forge's own settings (not the game's), see [Settings](settings).

## Random battles

Pick how often battles happen, from **Off: no random battles** through **Normal (the game's)** to **Many more (2x)**. The line below says about how many steps one battle takes, and there are none for the first 6 steps.

Only the world map has random battles. In dungeons the monsters walk around and you fight them by touching them. To change who you meet, see [Encounters](l2-encounters).

## Walking

- **World map**: **Slow (1 pixel a frame)**, **Normal (2 pixels a frame)**, **Fast (4)** or **Very fast (8)**.
- **Towns and dungeons**: **Normal (the game's)**, **Normal, hold R to run**, or **Always fast (twice the speed)**.

Running turns on code the developers left in the game. It ran with B, but B opens a window, so Lufia Forge uses R.

## Shops and levels

- **Shops buy items for**: **Half the price (the game's)**, **The full price** or **A quarter of the price**.
- **Highest level**: the level heroes stop at, from 2 to 99 (or to 255 with the higher limits).
- **Higher limits: levels to 255, HP and MP to 9999**: a patch. Levels show with 3 digits (Colmines92's patch) and HP and MP with 4, in the menus and the battle bar. Saves keep levels past 127 and HP and MP past 1023, and old saves load as before. EXP goes on past level 99 and growth past level 104. Untick it to take the patch out.

> Tip: Ticking the higher limits doesn't raise the level cap by itself. Raise **Highest level** above 99 too, or the heroes still stop at 99.

Without the patch the game stops at level 99 (its EXP and growth tables end there, and saves keep 7 bits of the level) and shows HP and MP up to 999. If another patch or fan hack already changed this code (a 3-digit level patch, Frue Lufia and so on), the box is greyed out. The growth for the higher levels is on the [Characters](l2-characters) page.

## Map names

The game shows a map's name in a box for 2 seconds when you walk into a town or dungeon whose name differs from the last one (not on the world map, and not at the start of a new game).

- **Show the map's name on entering**: **Never**, **When the name changes (the game's)** or **On every map**.
- **Where**: **Top middle (the game's)** or one of the four corners.

Other boxes (Found ..., doors) stay where they were. You name maps on the [Maps](l2-maps) page, with **Rename or delete this map** under the map list.

## World map

- **Mini map and full-screen map**: a patch. On the world map, Start shows or hides a small map of the whole world in a corner, and Select opens the full map with the party blinking and the towns' names. Untick it to take it out.
- **Mini map corner**: bottom right, bottom left, top right or top left.
- **Place names...**: the names on the full map (only with the patch in).

Lufia Forge draws both maps again from the world map when you save or play, so your world map edits show up by themselves. Each world has its own (see [World maps](l2-worlds)).

### Place names

**Place names...** opens a window with the full map and a list of places for each **World**. Towns show as red marks with their names, other places (caves, towers, shrines) as small dark marks.

1. Pick a place in the list and click the picture to move it there. Change its **Name**, **X**, **Y** or **Town** in the list.
2. **Add** makes a new place, **Remove** takes one out, and **Fill from the entrances** puts back the world's places from its entrances (after asking).
3. Press **Keep these places**.

Names with no free room next to their mark are left out of the picture, so shorter names fit better.

## ROM size

The card says how big the ROM is and how much room is free for what Lufia Forge adds. A normal ROM grows to 3 and then 4 MB by itself as that room is used.

**Make the ROM 8 MB...** (after asking) adds 4 MB more: about 2 MB for new cutscenes and events, and about 2 MB for map sprites and map characters' lists. The game itself doesn't move. Edit > Undo takes it back.

> Note: An 8 MB ROM plays in Snes9x, bsnes and BizHawk's BSNESv115+ core. BizHawk's older BSNES core can't run it, and some flash carts may not either.

With an 8 MB ROM, the card also shows the free room in the upper 4 MB. Snes9x 1.51 and other old versions can't read the last 2 MB of an 8 MB ROM. With **Snes9x 1.51 mode** on in Lufia Forge's [Settings](settings), those 2 MB stay empty; with it off, Lufia Forge uses them for data first, and the card says how much is free there.

## Hack data

These two tools are for projects made from fan hacks such as Spekkio and Kureji Lufia. When there is nothing to do (as on a project of the plain US game), the card says why and the button stays greyed out.

- **Tidy the hack's data...**: some hacks keep monster battle scripts in the unused end of other monsters' names, and spell scripts in the spell table's spare entries. Tidying moves them to space of their own and points the game there. The card says what it found (and how many monster names could have 13 letters again). It asks before doing it.
- **Make room for new monsters...**: the fan hacks keep their monsters in bank `$D0`, which Spekkio and Kureji Lufia fill. This copies the monsters (table, records, battle scripts) to a bank of their own and points the game there, tidying first if needed. Bank `$D0` keeps the monster attack names. Adding a monster on the [Monsters](l2-monsters) page does this by itself when the bank is full.

Both are worked out and checked on a copy first (every monster, script, item, spell, IP attack, description and shop must read the same), write your other pages' edits first, and are one step for Edit > Undo.

## Sound names

The game doesn't name its sounds. The **SOUND NAMES** card names each one from where the game plays it (hover a row to see where); a sound the game is never seen to use is named by how it sounds.

- **Find** filters the list.
- Type a name of your own to rename a sound. Leave it empty to put the given name back, or press the round arrow button.
- **Listen** plays the sound as the game does (click again to stop).

The names show in the event editors' sound lists, for every project of this game.
