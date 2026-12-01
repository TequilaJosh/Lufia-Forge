# Graphics

The Graphics page shows the packed graphics in the ROM (map tiles, the world map tiles, the title screen, the battle sprites and more) and lets you export them as a picture, draw on them and import them back. It can also show raw graphics bytes at any ROM offset.

![The Graphics page](images/l1-graphics.png)

Some graphics have pages of their own that are easier to use: monster pictures on [Monsters](l1-monsters), map sprites on [Sprites](l1-sprites) and the title on [Title screen](l1-title).

## How the page is laid out

- **GRAPHICS IN THE ROM** on the left: the packed graphics resources by number, named where the game's tables say what they are (**Title screen graphics**, **World map tiles**, **Battle sprites (party, command ring, numbers)**, **Town / dungeon tiles (tileset n)**, or just `resource`), with their size in tiles.
- **Raw bytes at an offset instead**: tick it to show raw graphics at an **Offset** in the ROM instead, with the number of **Tiles** to show.
- The right side has the view settings and the picture, twice its size.

## View settings

- **Depth**: **2bpp (4 colours)**, **4bpp (16 colours)** or **8bpp (256 colours)**. Pick the one that makes the picture look right (the list counts tiles at 4bpp).
- **Tiles per row**: how wide the picture is laid out.
- **Colours**: **Grey**, **Map palette** (type the map **palette** number, see the map summary in the [Map Editor](l1-maps), and the **row** 0-7; rows 0-1 are shared by the whole game) or **Colours at a ROM offset** (type the **offset** of the colours).

These only change how the graphics are shown and exported; they change nothing in the ROM.

## Drawing on graphics

1. Pick the graphics and set the depth and colours until they look right.
2. Click **Export picture...** and save the PNG (indexed).
3. Draw on it in any paint program. Keep it indexed to keep the exact colour numbers.
4. Click **Import picture...** with the same settings. It must be the same size as exported.

Indexed pictures keep their colour numbers; full-colour ones are matched to the colours shown.

Imports are written at once (there is nothing else to save on this page). Packed resources are packed again, and moved to the expanded ROM if they grow (Lufia Forge asks to expand the ROM to 2 MB first). Raw graphics are written in place.
