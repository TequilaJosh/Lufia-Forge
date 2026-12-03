# Maps (Lufia II)

The Maps page is where you draw and build Lufia II's places: towns, dungeons, the world map and the sea floor. You paint blocks on the ground and the upper layer, draw walls, and place exits, step-on areas, characters, preset points, chests, hidden items, doors and puzzles. It also changes a map's graphics, size, night look and name, makes brand new maps and sets a test start.

![The Maps page with Elcid (map 03) open](images/l2-maps.png)

## How the page is laid out

- **Top bar**: the tools (Select, Paint, Fill, Pick, Area, Collision and the + tools), **Undo** and **Redo** for this map, and on the right the **Edited** badge, **Revert** and **Apply**.
- **Map list** (left): every map as its number (hex) and name. Type a name or a hex number in **Search maps** to narrow it. Under the list, **Rename or delete this map** opens the name boxes.
- **The map** (middle): the map itself. Under it is a bar with the **Show** buttons, the **Story** list, **Paint on**, **Size**, **Fill the layer**, the options of the tool you picked, a hint line that tells you what the tool does next, and the zoom buttons.
- **Right side**: the inspector (what you picked on the map), the **Blocks** card and, at the bottom, the **Map settings, size, characters, new map, test start** box (click it to open it).
- **Status bar** (bottom): what just happened, and while the mouse is over the map, the block under it (both layers' block numbers, its walls and anything that stands there), then the map's size, graphics sets and how many characters, exits and step-on areas it has.

Each of the three columns has a pop-out button, so you can put the map list, the map or the inspector in a window of its own. The columns can be resized with the bars between them.

## Saving your changes

Most edits on this page stay in the page until they are written. The gold **Edited** badge shows that the map has changes that aren't in the project yet. They are written by themselves when you pick another map, switch to another page or save the project, or at once with **Apply**. **Revert** throws away the changes that aren't written yet.

**Undo** and **Redo** (or Ctrl+Z and Ctrl+Y while the map has the focus) take back each change to this map, up to 300 steps (100 on the world map). Hover over the buttons to see what the next step is. When this map has nothing left to undo, Ctrl+Z goes to the app's own **Edit > Undo** (see [Undo](undo)).

Some changes go into the ROM at once instead, and **Edit > Undo** is the way back for them: the block editor, the night look, map names, new maps, the test start, puzzles and door presets, and blocks or tiles added to the map's graphics (by a chest picture, a piece from other graphics, the **From** list or a turned block).

> Note: Adding a puzzle or a door, bomb or spikes preset writes the map first and clears this page's Undo list for the map. Use Edit > Undo to take the puzzle out.

## Tools

Click a tool in the top bar, or click the map and press its letter. The hint line under the map always says what the tool does and what to click next.

### Select (S)

Click an exit, step-on area, character, preset point, chest, hidden item or door to pick it and see it in the inspector. Drag it to move it. Dragging the bottom-right block of an exit or step-on area that is bigger than one block resizes it. Clicking the same block again picks what lies under the first thing. **Del** takes the picked thing out and **Esc** drops the pick.

Double-click an exit to go to the map it leads to, a character to open its talk event, or a step-on area to open its event. Events open in the pop-up event editor (see [The event editor](l2-event-editor)).

Doors are shown (yellow boxes) but can't be moved or taken out: they belong to the map's puzzles and keys.

### Paint (B)

Paints the brush on the layer picked in **Paint on**: **Ground** or **Upper layer**. Drag to paint more. **Size** makes a one-block brush paint a 1 x 1, 3 x 3, 5 x 5 or 7 x 7 square around the mouse (the `[` and `]` keys change it). A brush of several blocks (dragged on the block list) paints just as it was picked. Right-click or Ctrl + click picks the block under the mouse as the brush. A see-through preview shows where the brush lands.

### Fill (G)

Click a block: it and every block joined to it (side by side) that is the same become the brush, on the layer you paint. A brush of several blocks repeats. Shift + click, or the **Fill the layer** button, fills the whole layer. It is one Undo step. Right-click picks a block.

### Pick (I)

Click the map to take its block (on the layer being painted) as the brush.

### Area (M)

Drag a rectangle. Buttons for it appear in the top bar:

- **Copy** (Ctrl+C) copies both layers and their walls.
- **Cut** (Ctrl+X) copies, then fills the area with the brush block.
- **Paste** (Ctrl+V) places what you copied: click on the map, right-click or Esc stops. You can paste on any map. A copy from other graphics has its blocks added to this map's graphics first (see **From** below).
- **Fill** fills the area with the brush block, **Delete** (Del) clears the painted layer there (block `000`).
- **Save as preset...** keeps the piece under a name so you can place it again on any map (see Pieces and presets below).

### Collision (L)

Paints where the party can and can't walk. Pick the kind in **Collision to paint**:

- **Wall line**: drag along the grid lines to draw walls the party can't cross, like the game's borders. Right-drag takes them away. A wall is the top or left edge of a block, so the line under a block is the top edge of the block below.
- **Can't walk here (obstacle)**, **Doorway**, **Wall on the top edge**, **Wall on the left edge**, **Upper level** and **Room border** paint whole blocks. Right-click clears a block.

Collision turns on the **Collision** view by itself: red is can't walk, blue a doorway, orange a wall on the top or left edge.

### + Exit (E)

Drag a rectangle where the party leaves the map. The new exit leads back to this map for now, so click **Pick on map...** in the inspector to choose where it goes. A new exit takes the arrival style most of the map's exits use.

### + Step-on area (T)

Drag a rectangle. Walking onto it plays an event, which is made (empty) when the map is written. Pick the area and click **Event...** to write the map and open the event in the event editor. The event plays every time the party steps on: a story flag makes it play only once. A map without an event block can't have step-on areas.

### + Character (C)

Click the block where the character stands. It starts with sprite `0C`, standing facing down, with a small walk area around it. Pick its sprite and how it moves in the inspector, and use **Talk event...** to give it something to say. A map can have up to 32 characters. **+ Add character** in Map settings does the same.

### + Point (A)

Click a block to add a preset point. Scenes put the party (Go to another map) or characters (Put a character on a point) on preset points, and the test start and the [Game start](l2-game-start) page start a new game on one. Pick a point to see what uses it in the inspector: a new game, Go to another map steps from any map, exits that land on it, step-on areas and the steps of this map's events. Adding a point turns on the **Points** view.

### + Chest (K) and + Hidden item (H)

**+ Chest**: click a block. The chest gets the picture picked in **Chest picture** under the map, and its own opened flag (so it gives its item once). Pick what it holds in the inspector.

The **Chest picture** list shows this map's own chest first, then every chest of the game, those marked **(same graphics)** and **(same tiles)** first, each shown closed and open. A chest from another map is drawn with this map's blocks: the blocks it needs are found in the map's block set or added to it, and when the tile set has no tiles of that shape (towns have no chest tiles) the chest's tiles are copied in, recoloured to this map's closest colours. The status says what was added. This goes into the ROM at once (one Edit > Undo step). The chest is refused, saying why, when the block set is full (1024 blocks) or the tile set has no free tile left. The open and closed pictures are also kept on two blocks the camera never shows, and the status says where.

**+ Hidden item**: click a block. Nothing shows there, and pressing A facing it finds the item, once. The block can't be walked onto (like a chest), so put it on furniture, a wall or a dead end.

Both kinds show as pink boxes labelled with what they hold (`$` a chest, `?` hidden). See also the [Treasure](l2-treasure) page.

### + Door / bomb / spikes (R)

Ready-made puzzles from the game's own pieces. Pick what to place in the first list under the map:

- **Door (one of the game's)** and **Bomb piece (a wall, statue or pillar a bomb breaks)**: pick the piece in the picture list (closed on the left, open on the right; this map's graphics first). Click where it goes (its top-left block), then click where its open (or broken) look is kept: anywhere, best where the camera never goes.
- For a door, pick what opens it: **Facing it and pressing A**, **A floor plate** (click the plate's block after the door; the party or a pushed block stepping on it opens the door), **A lever or wall switch** (click the lever's block), **A key item** (pick the item and whether it is **Used up**; without it the party reads "It's locked.") or **A story flag** (the door is drawn open when the party enters the map with that flag on).
- **Spikes** are painted by you first, raised where they stand and the lowered look somewhere else on the map. Drag over the raised spikes, click the top-left of the lowered look, then (for a lever or steps) click where a copy of the raised look is kept (it is painted there for you), then the lever or plate. **Spikes a lever raises and lowers** change at each press, **Spikes a floor plate lowers** go down once, **Spikes that go up and down as the party walks** change every number of steps typed in **Change every ... steps**.

The puzzle is made after the last click. Right-click starts again (Ctrl+Z takes back what was painted). A piece from other graphics needs room in this map's block set. A key door needs a free story flag to remember it is open: if none is free, free one on the Flags tab of the Events page.

### + Puzzle (U)

Your own tile change, set off by something: a wall blasted open, a passage cut, a door drawn open. First paint the look it changes to somewhere else on the map (with Paint and Collision, walls and all), as the game's own maps keep their opened walls off to the side. Pick what sets it off in **Set off by**: a bomb, a sword hit, an arrow, the hammer or the action button. Then:

1. Drag over what changes: the wall or door and the floor block in front of it (walls are flags on both).
2. Click the top-left block of the look it changes to.
3. Click the block that sets it off (where the bomb goes off, the sword or hammer hits, the arrow lands, or the party faces and presses the action button).

It is written at once. The game remembers it with one of the map's puzzle switches and draws it open again when the party comes back. The game runs puzzles only with dungeon controls, so the map's start-up script gets them (and field tools for a bomb, sword, arrow or hammer); the map's start-up script needs a Map settings step for that. Right-click starts again. You can see the puzzle scripts on the [Events](l2-events) page.

## Show, Story, zoom and camera

The **Show** buttons turn each thing on or off on the map: **Ground**, **Upper**, **Collision**, **Characters** (blue, with the walk area of the picked one as a dotted box), **Exits** (green, labelled with the map they lead to), **Step-on areas** (orange), **Treasure** (pink), **Doors** (yellow) and **Points** (cyan). Things that are hidden can't be clicked either. A speech mark on a character means talking to it plays an event, a play mark on an area means it has an event.

**Camera** shows what the game screen sees (16 x 14 blocks) with the party on the block under the mouse. The camera stops at the map's edges.

**Story** shows when the map's characters change with the story: its start-up script makes some only while story flags are on or off (Tia in Elcid, later someone else in her place). Pick a point in the story to see only the characters the game makes then, with the sprite they have then. The inspector says when the game makes a character, or that the start-up script never makes it (an event does, or the game never shows it).

Zoom with **-**, **+**, **100%** and **Fit**, or Ctrl + mouse wheel over the map. Hold the middle mouse button to drag the map.

Ground block `000` draws nothing in the game (the screen keeps whatever was there), so the page shows it as purple stripes. The game's maps put a black block around their rooms instead.

## The inspector

Pick something with Select to edit it here.

- **Exit**: **Leads to map**, **arriving at X** and **Y**, and **style** (how the party arrives, hex: `F3` is what most of the game's exits use, `F0` to the world map, which is set for you when you point an exit at map 00). **Pick on map...** opens a window with the map list: pick the map, click the block where the party arrives (on the world map the towns' entrances are labelled), then **Use this place** (or double-click). **Go there** jumps to that map and place. The area boxes **X**, **Y**, **W**, **H** move and resize the exit.
- **Step-on area**: its place and size, **Event...** and **Delete** (the area and its event).
- **Character**: **Stands at X / Y** (the walk area moves with it), **Sprite** with its picture (see [Graphics](l2-graphics) for map sprites), **Moves** (wander, stand facing a way, stand still, follow the party), **Walks within** (the dotted box), a preview of what it says, **Talk event...** (writes the map and opens what it says in the event editor, making a short one if it has none) and **Remove** (its place, its creation in the start-up script and its talk event go when the map is written).
- **Preset point**: **X** and **Y**. Events that put someone on a deleted point find nothing there.
- **Chest or hidden item**: **Holds** (any item), or tick **Gold** and type the amount (1 to 9,999,999). Its X and Y move it; a chest's picture moves with it and the block it stood on gets the floor back. The details show its opened flag.
- **Door**: where it is and where it opens onto. Doors are shown, not edited.

![Pick on map: choose the map, then click where the party arrives](images/l2-maps-pick-place.png)

Persistent characters (like Tia in Elcid) aren't made by the map: the game keeps where each one is and puts it on one of the map's character starts. The inspector says which persistent character stands on a start, and whether a new game puts it there or which map's event sends it. See [Characters](l2-characters).

## Blocks

The **Blocks** card is the brush. The gold line says what the brush is and which layer it paints.

- Click a block in the list to make it the brush, or drag over several (in block set order) for a brush of several blocks. Clicking the list switches to Paint. The **size** slider (or Ctrl + mouse wheel over the list) makes the blocks bigger.
- **Order**: **Block set order**, **Used most on maps with these graphics** or **Used on this map**.
- **Rotate** (Q), **Flip** across (F) and **Flip** up/down (D) turn the brush, or the piece being placed (a paste or a preset), walls and all. A turned block the block set lacks is added to it, with turned tiles added to the tile set (Edit > Undo takes them out). Four quarter turns come back to the same block. World map blocks can't be turned.
- **Recent**: the last brushes you painted with on this block set.
- **Goes with this block**: what the game's maps put to the right, left, below and above the brush, most often first. Click one to paint with it.
- **From** (when other graphics exist): show the blocks of other graphics. A block picked there (or several dragged over) is added to this map's block set, its tiles to the tile set recoloured to this map's colours, and then it paints like any other. The map keeps its own look. One Edit > Undo step per pick.

### Pieces and presets

**Pieces and presets...** opens a window with two lists:

- **My presets**: every piece you kept with **Save as preset...**, on any map. Presets are kept on your computer for every project, not in the ROM. Pick one and **Use it**; **Delete this preset** removes it.
- **Pieces of maps**: the maps with the same block set as this one. Pick a map, drag a rectangle around the piece you want (both layers and their walls are copied), then **Use it**.

Then click on the map to place the piece (Q, F and D turn it first; right-click or Esc stops). A preset from other graphics has its blocks added to this map's block set first (and tiles to its tile set). That is refused, saying why, when the block set is full or the tile set has no free tile.

### Block editor

**Edit blocks...** writes the map and opens the block editor. A block is four 8x8 tiles. Click a block on the left, a quarter of it in the big picture, then a tile on the right (or type its number in **Tile (hex)**). Set its **Colour row**, **Flip across**, **Flip up-down** and **Over sprites**. **Write to the ROM** writes it (Edit > Undo takes it back); closing with changes asks first.

> Note: Every map that uses the same block set changes too. The window says how many maps use it. Colour rows 2-7 are the map's colours (edit them on the Graphics page).

![The block editor](images/l2-maps-block-editor.png)

## Map settings

Open the **Map settings, size, characters, new map, test start** box at the bottom right.

### Graphics, parallax and colour cycling

- **Graphics**: draw this map with the graphics of other maps: their blocks, tiles, colours and animations go together. The list names each mix after the maps that use it. The map keeps its block numbers, so on other blocks it looks scrambled until you paint it again. To keep this map's look and add other blocks, use **From** under Blocks instead. Undo takes it back.
- **Ground layer is a far-off background (parallax)**: on the game's mountains, towers and Shrine of Daos floors the ground scrolls slower than the rest, as a drop far below the ledges. Leave it off for a town or any flat map, or the ground shows out of line with the walls in the game. A new map made from such a floor warns you about it.
- **Colour cycling**: colours the game changes over and over (lamps, water, glowing floors). The note says which blocks change. When the cycle was made for other graphics the note turns red: those spots flash colours they shouldn't. Pick **Off** or the cycle of a map with the same graphics. The editor always draws the map still.

### Night look

Darkens the whole map in the game (its layers and the sprites; the text boxes stay bright). Pick **Evening**, **Night** or **Dark night**, and **always**, **while a story flag is on** or **while a story flag is off**, with the flag in hex. It is written at once (Edit > Undo takes it back). It takes when the map loads; in a cutscene, set the flag and add the command "End colour" to switch at once. The editor draws the map in daylight, so test it in the game. The world map has no night look.

### Size

Type the width and height in blocks and click **Resize map**. At most 96 wide, 88 high and 7744 blocks in all (the game's biggest maps). New blocks get the brush block on the ground (when the brush is `000`, the block the map's edges use most). Exits, characters and areas outside the new size stay where they were, so move them in.

### New map

- **Copy of this map** makes a new map with this map's blocks, graphics, exits, characters, events, treasure (with new opened flags) and puzzles.
- **Blank (brush block)** makes an empty map with this map's graphics, music and settings, the **blank size** typed (16 to 96 wide, 14 to 88 high), the brush block on the ground and preset point 0 in the middle.

New maps take the numbers `F2` to `FF` (14 of them; the note says how many are used). Nothing leads to a new map yet: point an exit at it (**Pick on map...**) or start a test game on it. In the game it shows the name of the map it was made from until you give it one.

### Test start

Type a preset point and click **Start here**: a new game starts on this map at that point, with Maxim and no opening. **Normal start** puts the game's opening back. The line under it says where a new game starts now. A new game can't start on the world map. Set the normal start again before you share the game. The [Game start](l2-game-start) page does the same with a cutscene and story flags.

## Map names and deleting maps

Open **Rename or delete this map** under the map list.

- **Name in the game**: type the name and press Tab. It is written into the ROM and shows in the save menu and in the box on entering a map (how and where that box shows is on the [Settings](l2-settings) page, Map names). Letters of the game's font only, at most 26.
- **Name in Lufia Forge only**: a name kept in the project for the list. Clear it to go back to the game's name.
- **Delete this map...**: only for maps made with New map. It first lists every exit and event that still leads to the map. Deleting the last new map frees its number; one in the middle stays a small empty map until the next New map takes it, so the maps after it keep their numbers. Edit > Undo takes it back.

## The world map and the sea floor

Map `00` is the world map and map `01` the sea floor. They are 128 x 128 big blocks of 32 x 32 pixels, shown at full size. **Paint**, **Fill**, **Pick** and **Area** work on the big blocks; copies can't go between the world map, the sea floor and towns. The status bar shows the block, the big block, its terrain and its battle zone. Characters, treasure and step-on areas go on town and dungeon maps.

Extra world maps made on the [Worlds](l2-worlds) page open here the same way.

### Entrances

The green boxes are the world map's exits to towns and dungeons, named after where they lead. To add one, pick **+ Exit**, drag over the blocks the party walks onto (the town's picture), then click **Pick on map...** in the inspector: pick the town or dungeon and click where the party arrives. Select moves them, Del takes one out, double-click goes into its map.

Leaving a town works the other way: a town exit that leads to map 00 picks its spot on the world map in **Pick on map...**, and gets the world map arrival style by itself.

### Battle zones

Turn on **Battle zones (paint)** to see the world map's random-battle zones in colour, with the **Battle zones** list on the right. Each zone lists its monster groups, each group's share of the zone's battles and their monsters. Walking there, a battle comes every 25 steps or so (the [Settings](l2-settings) page changes how often), and the zone decides which group it is.

1. Click **Paint** beside a zone in the list (or type the zone in the **zone** box, hex; right-click or Ctrl + click the map picks the zone under the mouse).
2. Click or drag on the map. Each square is 2 x 2 big blocks. Zone `00` means no battles.
3. **Monsters...** opens the zone on the [Encounters](l2-encounters) page to change its groups.

**+ New zone** adds a zone past the game's 17 (up to 256) and picks it to paint. Give it groups with **Monsters...**. A zone that doesn't exist yet can't be painted. Turn Battle zones off to paint blocks or add entrances again.

![The world map with the battle zones shown and the zone list on the right](images/l2-maps-zones.png)

## Tips

- The game keeps a town's insides on a map of their own, black all round, with the doors as exits between the two maps. Rooms built on the outdoor map show the grass from the other side of the map past its edge.
- Put chests and hidden items where the party can reach the block in front of them.
- If another hack moved the tables this page edits, the page is read only and the status says why.
- After an edit, try it in the game: see [Testing](testing).
