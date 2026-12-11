# Events (Lufia II)

The Events page (in the **World** group) lists every event of a map: what happens when you talk to a character, step onto an area, enter the map, or arrive in a scene. Pick one and it opens in the event editor on the right. The page also has a **Flags** tab, where you name and track story flags and the other flags, and a **Story characters** tab for the people the game remembers the place of, such as Tia.

![The Events page with the first map picked: the map list, the map's events and the event editor](images/l2-events.png)

## Some game ideas first

- An **event** is a list of steps the game runs from top to bottom: text boxes, character moves, flags, items, camera moves and so on. The steps themselves are edited in the [event editor](l2-event-editor).
- Each map has its own events, in a few lists: talking to a character, stepping onto an area (a "trigger area"), scenes, and a few events the game runs by itself (when the map is shown, on entering it, before it loads).
- A **story flag** is an on/off switch the whole game shares and keeps in the save. Events turn flags on and off and check them ("if flag 3C is on, go to step 9"), and a map's start-up script checks them to decide who stands where. This is how the game remembers what has happened.
- A **scene** is a numbered event that only plays when a "Go to another map" step sends the party there (or when a new game starts with it). Cutscenes are built from scenes and the other events; see [Cutscenes](l2-cutscenes).

## The Events tab

The tab has two parts. On the left is **Maps and events**, on the right the editor.

### Finding an event

1. Pick a map in the **MAP** list (each one shows its number in hex and its name).
2. The **EVENTS OF THE MAP** list fills with that map's events. Each entry shows what starts it and, under it, its first line of text.
3. Click an event to open it in the editor.

The entries you will see:

- **Start-up script (sets up the map)**: always first. It runs all at once as the map loads and adds the map's characters, music and map settings. Steps that wait do nothing here.
- **Talk to ...**: talking to a character. The name and the character's tile are shown, for example a townsperson at (12,5).
- **Step on area n (x,y)-(x,y)**: stepping onto a trigger area. The tiles of the area are shown. "(no area on the map)" means the event is there but its area is gone.
- **Scene nn: when the party enters the map**: a scene the map's "on entering" event starts once, sometimes only while a story flag is on or off (shown in brackets).
- **Scene nn (started from ...)**: a scene another event sends the party to, and which event that is (for example another map's scene, or a talk). If nothing in the game goes there, it says "started by "Go to another map"".
- **When the map is shown**, **On entering the map or one of its rooms**, **Before the map loads**: the game's own events of the map, run by the game itself. The game runs them in one go while the map loads, so a text box in them stops the game. For text when the party arrives, use a cutscene that plays "When the party enters the map" (on the world map: the event below).
- **When the party arrives on the world map** (world map only): plays once the world map shows after the party arrives from another map (not after the menu). Its text shows in a box at the bottom of the screen, over the map. Make it with **New event...** on the world map; a patch that runs it goes into the ROM. Text, questions, music, sounds, story flags, counters, items and waits work in it; characters, the camera and map changes don't (the world map has none for events). The world map never runs talk events, step-on areas or scenes.
- **Puzzle scripts** come last on dungeon maps. They use their own commands (switches, doors, blocks to push) and are made on the [Maps](l2-maps) page. In the editor they are shown command by command and can only be changed byte for byte.

Under the list a line counts the map's events. "This map has no event block" means the map can't hold events at all.

The Flags and Story characters tabs open an event here at the right step (double-click a use there). The [Maps](l2-maps) page opens events in a window of its own instead.

> Tip: Edits in the editor are written by themselves when you pick another event or another map, save the project, or press **Apply**. If they can't be written, you are asked whether to drop them; say No to stay on the event.

### Making a new event

Press **New event...** under the list. The **New event** window opens for the map you picked (the editor writes any unsaved steps first).

![The New event window, with "Talking to a character of the map" picked and the map on the right](images/l2-events-new.png)

On the left, under **What starts it?**, pick one:

- **Talking to a character of the map**: pick the character in the list. The list holds the map's characters and the story characters that stand there. One marked "(has an event already)" can't get a second one: pick it in the events list to change its event instead.
- **Talking to a new character: click where it stands**: type its **Sprite (hex)** (the picture appears next to it; 0A-1B are townsfolk, 00-06 the heroes, 77-7C story characters, 80-F0 monsters), pick how it **Moves** (wanders, or stands facing a way and turns back after talking), then click its tile on the map. The character is added to the map's start-up script with a place of its own and a walk area 2 tiles around.
- **Stepping onto an area: drag a rectangle on the map**: drag over the tiles that start the event. It plays each time the leader steps onto one of them, unless it plays only once.
- **When the party arrives on the world map** (only on the world map, where the other three can't run): the event plays when the party arrives on the world map, its text in a box at the bottom of the screen. A map has one at most.
- **Right after another event (it goes on with new steps)**: pick the event in the list. Nothing new is made on the map; the new steps are added at the end of that event, and every place where it ended now goes on with them. An End step at the very bottom is just removed.

Under **First text**, type the first line (it starts as "Hello!"). The line under the box says who says it: the character talked to for a talk event, Maxim for an area or a continued event. You can use the same codes as in the editor ([Name], [Pause 20] and so on).

**Plays only once** (ticked at first) uses a story flag that no event and no game code uses. The window shows which one. The event checks it first ("if it is on, go to the end") and turns it on right after, so the event plays one time only. If no story flag is free, the box can't be ticked: add the extra story flags on the **Flags** tab.

The map on the right shows the map's characters in yellow (with their start numbers) and the areas that already start events in pink. The gold box is what you are making. Use **-** and **+** to zoom; hold the middle mouse button to drag the map.

Press **Make the event**. The event opens in the editor, ready for more steps. **Edit > Undo** takes it back.

**Maps with a sky.** The outsides of the towers (maps 1E, 37, 4B, 57, 6C, 93 and B7) draw a sky far behind on the layer the game uses for text boxes, and maps DA-E3 draw cloud shadows there. The game itself never shows text on these maps: a box comes out cut up, and the sky turns black once it closes. When an event with text is made or saved on such a map, a patch goes into the ROM that keeps the box and the sky apart. The sky stands still while a box is open and moves again when it closes. On the tower outsides the boxes look like anywhere else. On maps DA-E3 the text sits in place, but the box is see-through and its corners look odd (the game blends that layer with the forest). Until the patch is in, the text steps there carry a warning; saving the event puts it in, even with nothing changed.

### Removing and putting back events

**Remove** takes the picked event off the map. A message asks first and says what else changes:

- A scene that plays when the party enters the map loses that check too. Left in, the game would go to a scene that isn't there and the screen would stay black.
- Other steps that still go to a removed scene are named, so you can change them. They would leave the screen black too.

The start-up script and puzzle scripts can't be removed.

The project keeps a copy of every event you remove. **Recover...** opens the **Recover an event** window for the picked map:

- The list shows the removed events of this map that the project kept, with how many steps each has and when it was kept.
- If the project kept none, the window looks in older copies right away. Otherwise press **Look in older copies**: it reads the project's backup (.lfproj.bak) and the ROM files in the project's folder for events this map had then (also ones that were changed since).
- **Another file...** looks in a project or ROM file somewhere else.
- Pick one and press **Put back** (or double-click it). It goes back with its own number, or as a new scene if its number is used by something else now. The editor opens it.

## The Flags tab

The Flags tab is the flags manager: every flag of the game, which ones are free, your own names and notes, and every place each one is used.

![The Flags tab with the used story flags listed and one picked](images/l2-events-flags.png)

### The list

At the top left, pick the kind of flag:

- **Story flags**: on/off, shared by the whole game and kept in the save. The game uses 218 of the 256. Flags F0-FF are cleared on every map change, so don't use them to remember things.
- **Event counters**: a number 0-255 each, kept in the save. "Set a counter", "Add to a counter" and the counter checks use them. The game uses 01-0E.
- **Treasure chest flags**: every chest and hidden treasure has an opened flag (512 of them). Two chests with one flag share it: opening one empties both. Chests are changed on the [Maps](l2-maps) page.
- **Puzzle switches**: the on/off flags of puzzle scripts. Switches 00-1F are kept in the save and shared by every map; 20 and up are cleared whenever a map loads.
- **Doors**: the doors of each map. They close again whenever the map loads. Naming them here makes the editor's door lists easier to read.

The second box picks what the list shows: **All**, **Used**, **Free** or **Named by you**. The text box finds flags by number, name, note, map or item. A free flag shows dimmed.

### The picked flag

On the right:

- **NAME**: your name for it. The editor shows it in its lists and on the steps instead of the bare number.
- **NOTE**: what it means and where it goes on and off, for you and anyone you share the project with.
- Under them: whether the names are kept (they are kept in the project; without an open project they last until Lufia Forge closes), what the game itself uses it for, a warning if the game's own code uses it ("Don't use it for your own story"), and where it is in RAM.
- **WHERE IT IS USED**: every step of every event that turns it on, off or checks it. Double-click a line to open that event at that step on the Events tab.

The flag button on a step in the editor (the one next to a story flag field) jumps here.

### New flags and the extra story flags

**New flag** (for story flags, counters and puzzle switches) takes a free one that nothing in the game uses and gives it a name like "My flag 3A". Give it your own name and note, then use it in events.

**Add 128 more story flags** adds story flags 100-17F to the game. A small change to the game's event code keeps them in event counters 10-1F, which the game never uses, so they are saved with the game. They then work everywhere a story flag does. The button is only there while the patch isn't in. If you ask for a new story flag and none is free, Lufia Forge offers to add them.

> Note: With the extra flags in, counters 10-1F hold those flags. Use counter 0F or below for your own counters. If events already use counters 10-1F, you are warned before the flags are added (better: move those counters first). A step that changes such a counter gets a red warning in the editor.

## The Story characters tab

Story characters (numbers 10-4E) are the people the game remembers the place of. A new game puts each one on its map, and after that only an event moves it, with a "Send a story character to another map" step, to another map or "away" (the way the game sends Tia off when she joins). The start-up script doesn't make them, so **When...** doesn't apply to them. A story character shows up on its new map from the next time that map loads.

### The list

The box at the top shows **In the game**, **All 10-4E**, **Free** or **Named by you**; the text box finds them by number, name, note or map. Each row has the character's number, sprite and where it is.

**New story character** takes a free number and asks for its sprite (one of the game's own: a story character goes from map to map). It starts "away": give it a new-game place, or send it with an event.

### The picked story character

- **NAME** and **NOTE**: your own, shown in the editor's lists and steps.
- **FROM A NEW GAME**: its sprite and where a new game puts it.
- **Pick its new-game place...**: click where a new game puts it, on any map. A character start on that tile is used, or one is made.
- **Sprite...**: its sprite on every map, from a new game on. An event can still change it for one scene.
- **Away from a new game**: a new game puts it nowhere the party sees; it shows up once an event sends it to a map.
- **Take out of the game**: it no longer shows up anywhere and its number is free again. This only works when no event uses it; take those steps out first.
- **EVENTS THAT SEND IT, TALK TO IT OR USE IT**: double-click one to open that event at that step.

> Tip: To have someone else stand in a story character's place, send the story character away, then make a map character there that the start-up script makes only while a story flag is on (**When...** in the editor's Characters section).

## Related pages

- [Event editor](l2-event-editor): the steps, the text box, the stage, saving and testing.
- [Cutscenes](l2-cutscenes): every event of every map in one list, built on the stage.
- [Maps](l2-maps): double-click a character or a step-on area to open its event in a window of its own.
- [Game start](l2-game-start): where a new game starts and which cutscene plays.
