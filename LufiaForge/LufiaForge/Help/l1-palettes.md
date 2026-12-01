# Palettes

The Palettes page edits the colours the game uses: the map palettes, the rows every map shares, the map sprites, the battle sprites and each monster picture's two palettes.

![The Palettes page with the first map palette selected](images/l1-palettes.png)

## How the page is laid out

- The **Palette list** on the left has every palette:
  - **Map rows 0-1 (all maps)**: rows 0 and 1 of every town, dungeon and world map, and the title screen.
  - **Map palette xx**: rows 2-7 of the maps using that palette (the card says which maps).
  - **Character sprites**: the 8 rows of the field sprites (party and other characters); a sprite picks its row on the [Sprites](l1-sprites) page.
  - **Battle sprites**: the 4 rows of the party in battle, the command ring and the numbers.
  - **Monster picture xx**: a monster picture's two palettes (a monster picks 0 or 1 on the [Monsters](l1-monsters) page; 1 is often the recoloured twin).
- **COLOURS** shows the palette's rows of 16 colours. Click a colour to pick it.
- **SELECTED COLOUR** changes the picked colour.

Colour 0 of each row is see-through on sprites and background layers.

## Changing a colour

1. Pick the palette in the list.
2. Click a colour in **COLOURS**.
3. Move the **Red**, **Green** and **Blue** sliders (0-31 each), or type a **Web colour** like `#E8B84B`.
4. Pick another palette (or click **Apply** in the top bar). The whole palette is written.

The SNES has 32 shades per channel, so web colours are rounded to the nearest one. Edits are saved like on every Lufia page: see "How your edits are saved" on the [Characters](l1-characters) page.

> Note: Some palettes (character sprites, monster pictures) are stored packed. If one no longer fits where it was, Lufia Forge asks to expand the ROM to 2 MB so it can move; the game plays the same.

## Export and import

- **Export palette...** saves the palette as a PNG of colour cells: 16 across, one row per palette row. It is an indexed PNG whose own palette is these colours, in order.
- **Import palette...** reads colours back. An indexed PNG gives its palette in order; any other picture is read as a grid of colour cells, 16 across and one row of cells per palette row. The colours show at once; they are written like any other edit.
