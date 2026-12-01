# Cutscenes

The **Cutscenes** page (Lufia tab, **World** group) lists every event that moves characters, the camera or the screen, and opens it in the event editor's cutscene layout: the lines on the left, a **stage** that shows the scene at the picked line, and a **timeline** that places every line in time. You can play the scene back with its music, click on the stage to place characters and the camera, and draw walks.

![The Cutscenes page with the opening intro open: the cutscene list, the lines, the stage and the timeline](images/l1-cutscenes.png)

A cutscene is an ordinary event (see [Events](l1-events)); this page just gives it more room and the tools for staging. Everything you change here is the same event you would see on the Events page.

## The cutscene list

- The list finds the cutscenes when the project opens (the status line says "Finding the cutscenes..." meanwhile). The well-known ones come first in story order: **Opening intro (before the title)**, **Prologue: the heroes enter the Fortress of Doom**, **Ending (after the final battle)** and **Ending credits (staff roll, THE END)**. The rest follow by map.
- Each entry shows the map and event number, what the event seems to do (green), and how many stage commands and text boxes it has.
- The search box searches names and what the cutscene does. The map list under it shows only one map's cutscenes. **Only bigger scenes (6+ stage commands)** hides the small ones.
- **New cutscene...** makes a new event and opens it here. It uses the same window as **New event...** on the Events page: pick the map, then what starts it (walking onto an area, right after another event, or talking to a character), and whether it plays only once.
- **Delete** empties the picked cutscene's event, switches off its step-on areas and turns "run event" commands that lead to it into an end. It says exactly what changes first, and Edit > Undo takes it back.

## The lines

The lines work just like in the event editor on the Events page: dialogue boxes and commands, **+** to add a line below, **x** to delete one, drag to reorder, **Lines**, **Flow** and **Bytes** views. Click a line to see the stage at that moment.

The add menu here also offers the cutscene-only commands, such as the **Emote bubble** over a character. The groups you will use most are **Characters**, **Camera & screen**, **Music & sound** and **Timing**.

> Tip: A cutscene often continues in another event with **Run an event of another map**. That line has a button to open the next part; **Back** returns to where you were.

## The stage

The stage draws the cutscene's map with every character where they stand after the picked line, the walks that line starts, the camera's frame and the dialogue box. The line under the stage sums up the moment: screen black, which music, shaking, where the camera is, and whether the event leaves the map.

Toolbar:

- **Play** plays the event from the picked line. It follows the lines in order and doesn't take branches. **Stop** stops it.
- **Party**: who is in the party for the preview: the Hero alone, the Hero with Lufia, Aguro and Jerin, the prologue party (Maxim, Selan, Guy, Artea) or no party. It only changes the preview, not the game.
- **Party start...**: click the tile where the party stands when the event begins.
- **Zoom**: or **Ctrl + mouse wheel** on the stage. Hold the middle mouse button to drag the map.
- **Sound**: plays the music while you preview, through the game's own sound driver on an emulated SNES sound chip.
- **Camera** shows the camera frame, **All paths** draws every walk of the map.

Clicking on the stage:

- If the picked line has a position (**Place a character**, **Move the camera to**, and other lines with X and Y), clicking a tile moves that line's position there.
- Click a character to pick it, then click a tile: a menu offers to make it walk there, appear there, turn to face that tile, or point the camera there. Click it again (or `Esc`) to let go.
- Click (or right-click) an empty tile for a menu: any character can **Walk here**, **Appear here** or **Turn to face this tile**, the **Camera jumps here**, or **The party starts the event here**. The new line is added after the picked line.

A walk made with **Walk here** goes sideways first, then up or down, on a new path of the map.

## The walk editor

When the picked line is **Move a character along a path**, the walk editor opens under the stage. Paths belong to the map, and a map can have up to 255.

- **Path**: which of the map's paths the line uses. **+ New path** adds one starting where the character stands and uses it on this line.
- **Event waits**: the event waits until the walk ends. **Repeat forever**: the walk loops. **Camera follows**: the camera follows the walker. **Walk to the start**: the character walks from where it stands to the path's start (otherwise it appears there).
- **Start**: the path's start tile. **Set start on stage...** lets you click it.
- **Draw steps on the stage**: each click on the stage walks there from the end of the path (sideways first, then up or down).
- **+ Step** adds a step, **Clear steps** removes them all. Each step has a number of tiles, a direction, a speed, a facing and its own **x** to remove it.

> Note: One path can be used by several lines of the map's events. The walk editor says so, and changing the path changes all of them.

## The timeline

The timeline puts every line on a track (each character, the camera, dialogue, the screen, sound, waits, logic) at the moment it happens. A tick is one second (60 frames).

- **Rewind** plays from the start, **Play** plays from the picked line, **Stop** stops.
- **Add at playhead...** adds a line where the playhead is. Click empty space to move the playhead there; the stage shows that exact frame.
- Click a block to edit its line. Drag a block sideways to change the wait before it. Drag its right edge to change how long it takes: waits, walk speed, scroll speed and fades can change; instant lines can't. Dialogue lasts until the player closes it, so its length is only an estimate.
- **Zoom** sets pixels per frame.
- **Follow the game** moves the playhead to the line BizHawk is running (with the Lufia Forge tool open in BizHawk). See [Memory Monitor](memory-monitor).

The splitters between the lines, the stage and the timeline remember where you drag them. Double-click one to get the normal sizes back.

![The walk editor under the stage, with a path's steps](images/l1-cutscenes-walk.png)

## Saving

The cutscene is written by itself when you pick another cutscene, leave the page, save the project or click **Apply** in the main top bar. Changed walks are written along with it, and when you save the project. **Undo**, **Redo** and **Revert** at the bottom work as in the event editor. A cutscene that grows, or walks that no longer fit in the map's space, may need the ROM expanded from 1 MB to 2 MB. Expanded ROMs work in BizHawk, Snes9x and bsnes; savestates made before the expansion undo anything stored in the new space.

> Tip: Use the Map Editor's **Camera** chip to check what the screen shows from a spot before you place the camera here.
