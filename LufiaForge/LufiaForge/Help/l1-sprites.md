# Sprites

The Sprites page holds the sprites that walk around on the maps (the party members and every other character) and the party's battle sprites. You draw them in any paint program: export a sheet, draw over it, import it back.

![The Sprites page with the first map sprite selected](images/l1-sprites.png)

## How the page is laid out

- The **Sprite list** on the left shows every map sprite with a small picture, its number and its size (16x16, 16x24 or 32x32). Sprites you made yourself say `new`.
- The **MAP SPRITE (8 FRAMES)** card shows the selected sprite's 8 frames side by side, three times bigger.
- The **BATTLE SPRITES (PARTY POSES, COMMAND ICONS, NUMBERS)** card shows the battle sheet.

## Map sprites

Under the frames a line tells you the frame size, the palette row and which tiles the frames start at. When some frames share their graphics it says so: drawing on one of them changes the others too.

### Drawing a sprite

1. Pick the sprite in the list.
2. Click **Export sheet...** and save the PNG. It is an indexed picture with the 16 colours of the sprite's palette row; colour 0 is see-through.
3. Draw on it in your paint program. Keep it indexed and the same size.
4. Click **Import sheet...** and pick the picture.

An indexed picture (as exported) keeps its colour numbers. Any other picture has its colours matched to the sprite's palette row, and see-through pixels stay see-through.

> Note: Importing writes into the project right away; **Save Project** keeps it on disk. **Undo** in the top bar takes an import back.

### Palette row

**Palette row** picks which of the 8 rows of the sprite palette the sprite is drawn with. Changing it is written at once. The colours of the rows themselves are edited on the [Palettes](l1-palettes) page, under **Character sprites**.

### A new sprite

**New sprite (copy of this one)** makes a new sprite the same size as the selected one, with its own graphics for all 8 frames. Pick a sprite of the size you want first. The line next to the button says how many more sprites there is room for.

After making it: export it, draw it, import it back, and give it to characters in the [Map Editor](l1-maps).

## Battle sprites

This sheet (resource `13D`) has the party's battle poses, the command ring icons, the damage digits and the status icons.

- **View in palette** picks which of the 4 battle palette rows the preview uses.
- **Export sheet...** saves it as an indexed 16-colour picture.
- **Import sheet...** reads it back. It must be the exported size.

In battle each sprite is drawn in its own palette row, so keep the picture indexed: then every sprite keeps its colours. A full-colour picture is matched to the row picked in **View in palette** instead.

> Note: If the new battle sheet doesn't fit in its old space, Lufia Forge asks to expand the ROM to 2 MB. Say no and nothing is written.
