# Title screen

The Title screen page is a small paint program for the game's title screen. You can paint on it directly, change its colours, make colours flow, or draw it in another paint program and import it.

![The Title screen page](images/l1-title.png)

## How the title is built

The title screen has two layers:

- The **front layer** is the black cover with the letters cut out, and the subtitle.
- The **back layer** is behind it: the colours that show through the letters (the game's rainbow).

Both layers are 288 x 256 pixels; the dashed gold frame on the canvas is the part the screen shows.

The SNES gives every 8 x 8 square one row of 16 colours. The title has 8 rows: rows 0 and 1 are shared with the rest of the game (you can paint with them but not change them here), rows 2-7 belong to the title. Colour 0 of a row is see-through.

## How the page is laid out

- The canvas on the left, with its options on top: **Front layer (letters)** or **Back layer (behind the letters)** picks the layer you paint on; **Show both layers** shows them together (off: only your layer, with see-through parts checkered); **8x8 grid** shows the squares; **Zoom** 1x to 4x.
- The tools on the right: **PAINT**, **COLOURS**, **ANIMATION** and **PICTURE FILES**.
- A line `edited (saved by itself, or Apply in the top bar)` shows while you have changes not yet written. They are written like every Lufia page's edits: see "How your edits are saved" on the [Characters](l1-characters) page.

## Painting

- Tools: **Pencil**, **Line**, **Box**, **Fill**, **Eraser** (makes pixels see-through; on the front layer the back layer shows there) and **Pick colour**.
- **Brush size**: 1 to 8.
- Left-click or drag paints; right-click picks the colour under the mouse with any tool.
- **Undo** and **Redo** (Ctrl+Z, Ctrl+Y) step through your painting.

> Note: Painting with a colour from another row moves that whole 8 x 8 square to the new row, and its other pixels get that row's closest colours. Turn on **8x8 grid** to see the squares. The status line says how many squares switched.

## Colours

The 128 swatches are the 8 rows of 16. Click one to paint with it; the line under them says its row and number. For a colour in rows 2-7 (not colour 0) the **Red**, **Green** and **Blue** sliders (0-31) change it.

## Animation

The game can cycle the colours of palette rows 2 and 3 (it does this for water in towns): colours 1 to N of the row move one step every few frames, so whatever is painted with them shimmers or flows.

- Tick **Row 2** or **Row 3**, set **colours 1 to** (2-15) and **every** how many frames it steps (60 frames = 1 second).
- **Play animation** shows it on the canvas.
- **Make the rainbow flow** moves the rainbow behind the letters into row 3 (14 colours by hue) and cycles row 3, so it flows through the letters.

## Picture files

- **Front layer** and **Back layer**: **Export...** saves the layer as an indexed picture (colour number = 16 x row + colour); **Import...** reads it back.
- **Export the whole screen (picture)...** saves what the screen shows.

Layer pictures must be 288 x 256. Keep a picture indexed and its colours become the title's colours (rows 2-7); a full-colour picture is matched to the current colours instead, each 8 x 8 square to its best row. The title can have up to 512 different 8 x 8 tiles and 256 different 16 x 16 blocks; the line at the bottom says how many it uses.

> Note: If the new title doesn't fit in its old space, Lufia Forge asks to expand the ROM to 2 MB.
