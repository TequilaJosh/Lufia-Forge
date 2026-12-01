# Settings & patches

The Settings & patches page has the game-wide settings of Lufia 1: walking speeds, the menu button, how often random battles happen, balance fixes, the level cap, the Dutch letters, the world map's mini map, sorting the bag, the ROM's header and the names of the game's sounds.

![The Settings & patches page](images/l1-settings.png)

Everything on the page is written together, like every Lufia page's edits: when you change page, save, or click **Apply** in the top bar (see "How your edits are saved" on the [Characters](l1-characters) page).

Many boxes here are patches: small routines Lufia Forge adds to the game. Tick one to add it, untick it to take it out again. The patches put their routines in the expanded part of the ROM, so when you tick one in a 1 MB ROM, Lufia Forge asks to expand it to 2 MB first; say no and nothing on the page is written. A patch that can't go in because another hack changed the same code is greyed out, and the line under it says why.

## Movement

- **Fast walking**: towns already walk fast; this makes the world map and dungeons as fast. Colmines92's Foul Water fix goes in with it (the game counted Foul Water's steps only at normal speed). If this ROM's Foul Water code isn't the game's, a warning says its effect may never end.
- **Lufia Restored's faster walking** (only in a ROM with Restored): untick it for the game's normal speed on the world map and in dungeons.
- **Fast sailing (ship)** and **Fast flying (airship)**.

## Controls

- **Menu button**: the button that opens the menu on the field (the game uses B): B, Y, Select, Start, X, L or R. Colmines92's remap.
- **Hold R to turn without walking**: hold R and press a direction to face that way without taking a step (no random battle), as in Lufia II. Thanks to Colmines92.

The lines under them warn about clashes, for example R as menu button together with the turn patch, or L as menu button with **Hold L to avoid random battles**.

## Random battles

- **Battles**: quick settings: **Off: no random battles**, **Rare (a quarter)**, **Fewer (half)**, **Normal (the game's)**, **More (one and a half)**, or **Custom**.
- **Encounter rate**: 0 = no random battles. Each step has a chance of rate/128 on the world map, half that elsewhere. The game uses 10.
- **Safe steps**: steps after a battle (or entering a map) with no battle. The game uses 4.
- The line under them works it out for you, for example "about 1 battle every 12.8 steps on the world map".
- **Hold L to avoid random battles**: a patch; while L is held there are no random battles. Boss and story battles still happen.

Which monsters appear where is on the [Encounters](l1-encounters) page.

## Balance

- **Party members retarget instead of missing**: a fix. When a party member's target group is already beaten, the attack or spell goes to another monster instead of missing.
- **Swamp damage per step** (0-999). Above about 50 it can wipe the party quickly.
- **Max level (displayed)** and **Max level (actual)**: the level cap (1-255). The actual one also sets the cap of the event that gives every member 2 levels.
- **Higher limits: levels to 255, HP and MP to 9999**: a patch. Levels show with 3 digits (Colmines92's patch), HP and MP with 4 in the menus, the battle windows, the save screen, battle messages and damage numbers; max HP and MP stop at 9999. Set the cap with **Max level**.

> Note: Above level 99 the original game shows only the last 2 digits of the level. Raise **Max level (actual)** above 99 and tick **Higher limits** to show 3.

## Dutch

- **Dutch letters** puts accented letters in both fonts (dialogue and names). They take the places of signs the game never shows as text (`=` is the name screen's last sign, so there it becomes an o with two dots). Type the letters themselves in the text and event editors and in names. Untick to put the signs back.
- **Dutch names from Lufia II**: the 135 items, spells and monsters Lufia 1 shares with Lufia II get the names the Dutch Lufia II gives them (Short Sword: Kort zwaard, Thunder: Donder). No Dutch ROM is needed. Names you changed yourself are left as they are, and **Edit > Undo** takes it back.

There is no Dutch Lufia 1: the rest of the names and the dialogue are yours to write on the [Text](l1-text) page.

## World map

- **Mini map and full-screen map**: a patch. A small map of the whole world in a corner of the world map (Start shows or hides it), and the full map with the towns' names on Select.
- **Mini map corner**: bottom right, bottom left, top right or top left.
- **Place names...** (once the patch is in) opens a window with the towns and other places on the full map. Towns show as red marks with their names, other places (caves, towers, shrines) as small dark marks. Pick a place and click the picture to move it; **Add**, **Remove**, and **Fill from the entrances** (put back the places as the entrances name them). **Keep these places** writes them at once.

Lufia Forge draws both maps again from the world map when you save or play, so map edits show up by themselves.

> Note: The full map needs Select, so the menu can't open with Select while it is in. If another hack's code sits where the corner map hooks in, only the full map goes in.

## Items menu

- **Sort the bag with X**: a patch. In the menu, go into ITEMS and press X: the bag gets sorted by category.
- **Sort order (first at the top)**: the categories (Usable anywhere, Battle only, Field only, Weapons, Armor, Shields, Helmets, Shoes, Rings and jewels, Other (story items)). Pick one and move it with **Up** and **Down**; **Default** puts the game order back. Items in a category go by their number.

Equipment goes by its slot and other items by their type, both set on the [Items](l1-items) page.

## ROM header

- **Internal title (21 characters)**: the name in the ROM's header that emulators show.
- **Region**: what the header says (North America for the US ROM).

## Sound names

The game doesn't name its sounds. **SOUND NAMES** gives each sound a name from where the game plays it (hover a row to see where); a sound the game is never seen to use is named by how it sounds.

- **Find** shows only the sounds whose number or name has what you type.
- Type a name of your own to rename a sound; empty puts the given name back (or click the back arrow button).
- **Listen** plays it as the game does (click again to stop).

The names show in the event editors' sound lists, for every project of this game.
