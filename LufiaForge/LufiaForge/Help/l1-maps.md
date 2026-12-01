# Map Editor

The **Map Editor** page (Lufia tab, **World** group) is where you change the towns, dungeons and the world map of Lufia 1. You paint blocks, move characters, draw exits and arrival points, change what is in chests, add step-on areas that start events, build new maps and new tilesets, and set a test start so a test ROM begins on your map.

![The Map Editor with a map open: the map list on the left, the map in the middle and the inspector with the block palette on the right](images/l1-maps.png)

## How the page is laid out

- **Top bar**: the tools (**Select**, **Paint**, **Fill**, **Pick**, **Area**, **+ Exit**, **+ Arrival**, **+ Step-on area**), the Area tool's buttons, **Undo** and **Redo** for this map, and on the right the **Edited** badge and **Revert**.
- **Map list** (left): every map of the game. Type in **Search maps (name or number)** to filter it. Hover a map for its details.
- **Map** (middle): the map itself. Under it is a bar with the **Show** chips, zoom buttons, **Brush size**, **Fill the map** and a hint line that explains the tool you have picked.
- **Map inspector** (right): the selected thing at the top, the **Blocks** card in the middle, and the **Map settings, new map, characters, test start** section at the bottom.
- **Status bar** (bottom): what just happened, and under it what is under the mouse (block position, block number, its attribute byte) and a summary of the map (size, tileset, palette, how many characters, exits and treasures).

Each of the three panels has a pop-out button in its top corner, so you can move it into its own window (handy with two screens). You can also drag the bars between the panels to resize them.

## Getting around the map

- **Ctrl + mouse wheel** zooms around the mouse. The **-** and **+** buttons do the same, **100%** shows the map at its real size and **Fit** fits the whole map in view.
- Hold the **middle mouse button** and drag to move around the map.
- Hover anything on the map (a chest, an exit, an arrival point, a character) to get a tooltip that says what it is and where it leads.

### The Show chips

Under the map you can switch each kind of marker on or off:

- **Characters**: yellow boxes with their number. A faint yellow box around one is the area it wanders in.
- **Exits**: red boxes. Dotted orange lines join an exit to the arrival point it leads to when that point is on the same map.
- **Arrival points**: small cyan squares, where the party appears when it comes in.
- **Treasure**: gold boxes are chests, pink boxes are hidden items.
- **Step-on areas**: pink boxes that play an event when the party walks in. A faded box marked **(off)** is switched off.
- **Camera**: a dashed frame that shows what the game screen sees (16 x 14 blocks) with the party on the block under the mouse. The camera stops at the map's edges, so near an edge the frame stays inside the map. Use it to check what the player will see when a cutscene or a step-on area plays.
- **Battle zones** (world map only): see The world map below.

Markers you switch off can't be clicked either, which helps when several things sit on top of each other.

## Tools and keys

The one-letter keys work while no text box has the keyboard.

- **Select** (`S`): click a character, exit, arrival point, chest or step-on area to edit it in the inspector; drag it to move it. If several things are on one block, click the same block again to get the next one (the status bar says "2 things on this block" and so on). Double-click an exit to go to the map it leads to.
- **Paint** (`B`): click or drag to paint the brush block. A see-through copy of the brush follows the mouse. **Brush size** paints 1, 3, 5 or 7 blocks square (`[` and `]` change it). **Ctrl + click** picks a block from the map without leaving the tool.
- **Fill** (`G`): click a block and it, plus every same block joined to it, becomes the brush block. **Shift + click** fills the whole map. **Fill the map** under the map does the same.
- **Pick** (`I`): click the map to take its block as the brush. The tool then switches to Paint.
- **Area** (`M`): drag a rectangle of blocks. Then **Copy** (`Ctrl+C`), **Cut** (`Ctrl+X`, copies and fills with the brush block), **Fill** (with the brush block), or `Del` to clear it to the brush block. **Paste** (`Ctrl+V`) stamps the copied blocks: click on the map as often as you like, `Esc` or right-click stops. **Save as preset...** keeps the selected piece for later (see Buildings, pieces and presets below).
- **+ Exit** (`E`): drag a rectangle where the party should leave, then choose where it leads.
- **+ Arrival** (`A`): click where the party should appear.
- **+ Step-on area** (`T`): drag a rectangle; walking into it plays a new event.

Turning the brush:

- `Q` (or **Rotate**) turns the brush, or the piece being placed, a quarter clockwise.
- `F` (or the first **Flip** button) flips it across, `D` (the second **Flip**) flips it up and down. Walls flip with it.
- **Alt + mouse wheel** steps the brush block through normal, flipped across, turned 180 degrees and flipped up and down.

A map cell can't flip a block by itself, so a turned block is really another block of the tileset. If the tileset already has that block the brush becomes it; if not, Lufia Forge adds the turned block to the tileset (other maps using the tileset don't change, and Edit > Undo takes it out). The world map's blocks can't be turned.

> Tip: A piece copied on a map with a different tileset can't be turned. Copy it again from this map first.

## Painting blocks

### What a block is

A map is a grid of 16 x 16 pixel blocks. Each block is made of four 8 x 8 tiles from the tileset's graphics, plus an **attribute** byte that holds its walls (which sides the party can't walk through). A tileset is the set of blocks and graphics a group of maps share, and the palette sets their colours. Some town tilesets also have **composite blocks** (tree tops, roofs): the game draws them as a ground block with an overlay block on top. The brush line and the status bar show these as "ground ... + overlay ...".

### The Blocks card

- **Graphics**: the map's tileset and palette as one choice. Each entry is a tileset and palette pair the game's maps use, named after those maps. Picking one shows the map with it at once. Block numbers stay the same, so a tileset made for other maps can look scrambled until you paint the map again. It is written with the map, and Undo takes it back.
- The gold line under it shows the brush: its block number, its attribute byte and, for a composite block, its two parts.
- **Rotate**, **Flip**, **Flip**: see the keys above.
- **Buildings...** and **Pieces...**: ready-made structures to stamp (see below).
- **Recent**: the last brushes you used, one click away.
- **Goes with this block**: for the brush block, the blocks the game's own maps (with this tileset) put to its right, left, below and above, most often first. Click one to paint with it. This is the quickest way to find the matching river bank, wall end or roof edge.
- **From** (only when other graphics exist): paint with the blocks of other graphics too. A block you pick there is added to this map's tileset with its tiles recoloured to this map's palette, and the map keeps its own look. Blocks the tileset already has are used as they are.
- **Order**: **Tileset order**, **Most used in the game first**, or **Used on this map**.
- **size**: the slider zooms the blocks (or use **Ctrl + mouse wheel** over them).
- The block picture: click a block to make it the brush. In **Tileset order** you can drag a rectangle over several blocks to get a multi-block brush, which you then stamp like a paste.

### Editing the blocks themselves

- **Edit blocks...** opens the **Block editor** for this map's tileset (or for the world map's blocks).
- **Redraw...** draws a picture over the brush block and the blocks after it. The picture must be a multiple of 16 x 16 pixels (one block each), and its colours are matched to the map's palette. Every map that uses the tileset shows the new graphics.
- **Add...** adds a picture as new blocks at the end of the tileset. New blocks copy the walls of the brush block. This doesn't work for tilesets with composite blocks after their normal ones; redraw unused blocks instead.

Redraw and Add only work on town and dungeon maps, not the world map.

![The Block editor: the tileset's blocks on the left, the selected block with its quarters and walls in the middle, the tile sheet on the right](images/l1-maps-blocks.png)

### The Block editor

1. Click a block in **BLOCKS** on the left.
2. Click one of its four quarters.
3. Click a tile in **TILES** on the right to put it in that quarter. Set its **Colour row**, tick **Flip across** or **Flip up/down** if needed (Alt + mouse wheel steps the quarter through the four ways it can face), and **In front** to draw it in front of characters.
4. Under **WALLS (SIDES OF THIS BLOCK)** tick the sides the party can't walk through into the block: **Top**, **Left**, **Right**, **Bottom**. **Solid: can't walk onto it at all** blocks it completely. **Flag 10**, **Flag 40** and **Flag 80** are kept as they are; their meaning isn't known.
5. **+ New block (copy of this one)** adds a copy of the selected block to work on.
6. **Export tile sheet...** saves the tiles as an indexed PNG in the row shown; **Import tile sheet...** reads a PNG 128 pixels wide (16 tiles across) back. An indexed PNG keeps its colour numbers; any other picture is matched to the colours of the row shown.
7. **Apply** writes the tileset. Every map that uses it changes. **Close** asks before throwing away changes that weren't written.

If the changed graphics or blocks no longer fit in their original space, the Block editor offers to expand the ROM to 2 MB.

> Tip: To change one map's blocks without touching the other maps that share its tileset, first give it its own tileset with **+ New tileset** (in Map settings).

## Selecting and editing things on the map

With the **Select** tool, click something. The top card of the inspector shows what it is, and its fields.

### Characters

The card shows the character's number, sprite, position, its wandering area and the start of its dialogue.

- **Position X / Y**: type a block position, or drag the character on the map. Its wandering area moves with it.
- **Sprite**: which character sprite it uses (see [Sprites](l1-sprites)).
- **Event / dialogue...** opens its talk event in the event editor (see [Events](l1-events)). If it has no event yet, Lufia Forge offers to make an empty one. Clicking the character without dragging opens it too.
- **Hide / remove**: the last character of the map is removed; any other is hidden, so the characters after it keep their numbers and their events.

Talking to character N runs event N of the map, so a character's number matters. **+ Add character** (in Map settings) adds one next to the first arrival point and selects it, ready to drag into place. Numbers whose event is already used by something else (a cutscene, a step-on area) are skipped and kept as hidden characters, so the new one never starts someone else's event. A map has room for character numbers below 32.

### Exits

An exit is a rectangle the party walks into to leave the map. Its label reads like `E3→A1` (exit 3 leads to arrival point 1 on this map) or `E3→1C:A0` (to arrival point 0 of map 1C).

- **Leads to map** and **Arrival point there**: pick the destination. **This map (00)** keeps the party on the same map.
- **Pick on map...** opens a window with the destination map drawn, so you can see the arrival points (see below).
- **Go there →** (or double-click the exit) opens the destination map with the arrival point selected.
- **Delete** (or `Del`) removes the exit. The exits after it are renumbered.
- **X**, **Y**, **W**, **H**: the exit's area in blocks. You can also drag the exit to move it, and drag its bottom-right block to resize it.

When you select an exit that leads to this map, its arrival point gets a green outline.

![Where does this exit lead: pick a map on the left, then click a cyan arrival point or place a new one](images/l1-maps-destination.png)

### Choosing a destination with Pick on map

1. Choose the destination map on the left.
2. Click an arrival point (cyan) on it, or tick **Place a new arrival point** and click where the party should appear.
3. Press **Use this destination**.

A new arrival point on another map is written into the project straight away (that map is saved for you). On the same map it is added like any other edit.

### Arrival points

An arrival point is where the party appears after taking an exit. Its label lists what leads there, for example `A2←E1,world`.

- **Position X / Y**: type it or drag the point.
- The card lists every exit in the game that arrives here. Double-click the point to jump to an exit on another map that leads here (double-click again for the next one).
- **Delete arrival point**: only the last arrival point of a map can be deleted, because exits on other maps refer to arrival points by number. If exits still lead to it, you are asked first.

An arrival point nothing leads to may still be used by a cutscene or a warp.

### Treasure (chests and hidden items)

Click a gold or pink box. The card shows what is inside and where its setup script stores it.

- Pick the item from the list, or tick **Gold instead of an item** and type an amount (up to 64511 GP). Hidden items can only hold items.
- Some spots hold different things depending on story progress. Those show two sets of fields: **Contents (earlier in the story)** and **Contents (later in the story)**.

Treasure changes are written straight into the project as you make them (a green line confirms it), not with the map's other edits. Edit > Undo takes them back.

### Step-on areas

A step-on area plays an event when the party walks into it. Its label reads like `T2→ev7` (area 2 runs event 7).

- Draw one with **+ Step-on area**. When the map is written, the new area is switched on and gets an empty event. Then **Event...** opens that event.
- **Event...** on an existing area opens the event walking in plays. If that event has no script yet, Lufia Forge offers to make an empty one and switch the area on.
- Drag an area to move it, its bottom-right block to resize it.
- **Delete** (or `Del`) switches the area off when the map is written. The areas after it keep their numbers, because their events go by number. Only a brand new last area really goes away.

An area marked **(off)** is not switched on by the map's setup script, so it does nothing in the game. The game keeps a few spare ones.

## Buildings, pieces and presets

These stamp whole structures instead of single blocks. After you pick one, click on your map to place it as often as you like; `Esc` or right-click stops. `Q`, `F` and `D` turn or flip the piece before you place it.

- **Buildings...**: houses, shops, rooms and towers cut out of the game's own maps with this tileset, sorted into groups, plus your own presets under **My presets**. Pick one and press **Place it**. The dark parts around a building aren't stamped: whatever is painted there (grass, trees, paths) stays.
- **Pieces...**: shows the maps with the same tileset. Drag a rectangle over a piece you like (a river bend with its banks, a house, a bridge) and press **Use as brush**.
- **Save as preset...** (Area tool): keeps the selected piece, exactly as selected, under a name. It appears in **Buildings...** under **My presets** in every project, on maps whose tileset has the same graphics. You can delete a preset from the Buildings window.

The world map has its own blocks, so these don't work there. Copy pieces of it with the Area tool instead.

![The Buildings window: groups on the left and the structures you can place](images/l1-maps-buildings.png)

## Map settings, new map, characters, test start

Open this section at the bottom of the inspector. It is greyed out on the world map.

### This map

- **Graphics**: the same choice as on the Blocks card.
- **+ New tileset**: makes a copy of this map's tileset and gives it to this map. Then editing its blocks and tiles changes only the maps you give it.
- **Size** and **Resize map**: type a new width and height in blocks and press **Resize map**. New cells get the brush block. Cut-off cells are lost; characters, exits and arrival points outside the new size stay where they are, so move them in.
- **Make room for new blocks...**: for town tilesets with composite blocks (tree tops, roofs). It adds blank spare blocks for this map (its own copy of the tileset if it is shared), and the map looks exactly the same. New blocks (a turned brush, **+ New block** in the Block editor, blocks from other graphics) then go there. Lufia Forge also offers this by itself when it needs the room.

### Characters

- **+ Add character**: see Characters above.

### New map

- **Copy of this map**: a new map with this map's layout, characters and exits, and its own copy of the events. Chests and doors are shared with the map it was copied from.
- **Blank (brush block)**: a new map with this map's size and graphics, filled with the brush block. It has no characters, exits or step-on areas, one arrival point in the middle and its own empty events.

The line under the buttons says how many free map numbers are left. A new map isn't connected to anything: select an exit on another map and point **Leads to map** at it.

### Test start (for test ROMs)

Choose what a new game does, then press **Set**:

- **Normal start (off)**: the opening plays as usual.
- **Fortress of Doom (prologue)**: power-on goes straight to the file select, and a new game starts the prologue at the Fortress of Doom.
- **Skip the prologue**: a new game (after the Hero's name) starts the Hero's game in Alekia.
- **This map**: a new game puts the prologue party on the open map, at the **arrival** point number you type (1 = the first).

Export the ROM, or start BizHawk from the Memory Monitor, and reset the game to use it. See [Testing your changes](testing).

> Note: The test start is written into the ROM. Set it back to **Normal start (off)** before you share your hack.

## Renaming and deleting maps

Open **Rename or delete this map** under the map list.

- Type a name and press `Tab`. Clear it to go back to the automatic name. Town names come from the game; the others are worked out from where each map is entered. Your names are kept in the project.
- **Delete this map...** first lists every exit and event that still leads to the map. A map made with Lufia Forge gives its number and its space back. Deleting one of the game's own maps can break the game, because the story may take the party there. Anything that still leads to a deleted map crashes the game until you change it. Edit > Undo takes it back. The world map can't be deleted.

## The world map

The world map works a little differently:

- It has its own fixed set of blocks: you can edit them with **Edit blocks...**, but you can't turn them, use **Buildings...** or **Pieces...**, **Redraw...** or **Add...**, or change its graphics.
- The **Battle zones** chip shows its random battle zones, each 4 x 4 blocks, coloured by encounter group. While it is on, clicking paints the group typed in **group** (hex, see [Encounters](l1-encounters); `00` = no battles), and **Ctrl + click** picks a zone's group. The status bar shows the group under the mouse. Painted zones are written with the map's other edits.

## When your edits are written

Map edits (blocks, characters, exits, arrival points, step-on areas, size, graphics) stay on this page until they are written. The **Edited** badge shows there are some. They are written by themselves when you pick another map, save the project, or click **Apply** in the main top bar. **Revert** throws away the edits that aren't written yet.

- **Undo** and **Redo** on this page (or `Ctrl+Z` / `Ctrl+Y` after working in the map) step through this map's edits that aren't written yet, up to 300 steps. Hover the buttons to see what the next step is. Once the map is written, Edit > Undo in the app's history takes the whole write back.
- Editing blocks, importing pictures, making room and similar jobs write the map's pending edits first, because they read the map again afterwards.
- If the edited map no longer fits in its original space, Lufia Forge expands the ROM from 1 MB to 2 MB and stores the map in the new space. Expanded ROMs work in BizHawk, Snes9x and bsnes. Savestates made before the expansion undo anything stored in the new space, so continue from an in-game save.
- If another page, Undo or a patch changed the open map while it had edits here, those edits are not written over the newer map. The status bar says so: press **Revert** to read the map again, then make the edits again.

> Tip: Saving the project (`Ctrl+S`) keeps your work, and File > Export ROM writes a playable ROM. See [Projects](projects) and [Undo and history](undo).
