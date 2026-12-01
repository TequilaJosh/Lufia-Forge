# Backgrounds

The Backgrounds page gives Lufia 1 real battle backgrounds. In the original game a fight shows the map you were on, darkened. Here you can add pictures as battle backgrounds and choose which kinds of area (or which single maps) show them.

![The Backgrounds page](images/l1-backgrounds.png)

A clean ROM has no backgrounds yet, so the list starts empty and the status line says so.

## How the page is laid out

- **BATTLE BACKGROUNDS** on the left: the list of backgrounds with a small picture and how many tiles and palettes each uses, the buttons, and the selected background's **Name** (up to 16 letters).
- **PREVIEW** in the middle: the selected background at twice its size, with how many maps use it.
- **WHERE THEY SHOW** on the right: a background for each kind of area, and **Single maps**.
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page.

## Adding backgrounds

- **Add picture...**: pick any picture. It is made 256 x 224 and fitted to the game's colours and tiles. The status line says what was changed to make it fit.
- **Add Lufia 2 backgrounds...**: adds all 24 battle backgrounds of Lufia II and gives them to the areas that have none yet (the world map and towns get Grassland, caves Red Cave, towers Tower, and so on). If your copy of Lufia Forge doesn't carry the pictures, it asks for your Lufia II (USA) ROM to read them from.
- **Replace picture...**: a new picture for the selected background.
- **Save as picture...**: saves the background as a 256 x 224 PNG, in the colours the game shows. Edit it and bring it back with **Replace picture...**.
- **Remove**: takes the selected background out; the maps that used it show the darkened map again.

There can be up to 64 backgrounds.

> Note: A background is 256 x 224 with up to 511 different 8 x 8 squares and 6 palettes of 15 colours. Any picture works: Lufia Forge scales it, brings its colours down and merges the most alike squares when it has to. Plain areas and repeating patterns keep the most detail.

**Show where the monsters and the party's windows go** draws boxes on the preview: yellow where the monsters stand, white where the party's windows cover the picture. Spell flashes tint the background just as they tint the map.

## Where they show

Each row is a kind of area, with the maps it covers: **World map**, the **Ancient Cave** floors (when the ROM has the Ancient Cave), **Towns**, **Castles**, **Palaces**, **Shrines**, **Caves**, **Towers**, **Island**, **Ruins**, **Fortress of Doom**, and rows for any other tilesets. Pick a background for each, or **None (the darkened map)** to keep the game's own look.

**Single maps** lists every map on its own, so one map can have a different background from the rest of its kind. A kind of area whose maps have different backgrounds shows an empty choice.

> Note: Battle backgrounds need the 2 MB expanded ROM. The first time they are written Lufia Forge asks to expand it; say no and nothing is written.
