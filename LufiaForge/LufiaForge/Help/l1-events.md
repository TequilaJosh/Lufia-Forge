# Events

The **Events** page (Lufia tab, **World** group) lists every event script of a map and opens it in the event editor. Events are the little programs the game runs when you talk to someone, walk onto a spot, or when one scene leads into the next: they show dialogue, move characters, give items, start battles, check and set story flags, and much more. This page also has the **Story flags** list and a **Live flags** tracker that watches the running game.

![The Events page: maps on the left, the events of the picked map in the middle, and the event editor on the right](images/l1-events.png)

## How the page is laid out

- **MAPS** (left): every map of the game. Pick one.
- The middle panel has three tabs: **Events of this map**, **Story flags** and **Live flags**.
- The **event editor** (right): the picked event, line by line. It is the same editor that opens from the Map Editor, the Text page and the Cutscenes page.
- The status bar at the bottom says what happened last, and sums up the map: how many events characters and step-on areas use, how many others there are, and the map's **event base** (see below).

## Events of this map

Each entry shows the event number and what starts it, for example **Character 3 (talk)** or **Step-on area D2**, with a picture of the character when a character starts it. Under that, a green line says what the event seems to do (a church, an inn, gives an item, a cutscene...) and a grey line shows the start of its first dialogue.

- Pick an event to open it on the right.
- **Also show events nothing on this map starts**: also lists events that no character or step-on area on this map starts. These are cutscenes, events another event continues with, shared code or unused events.
- **Open event number**: type a number (0 to 255) and press **Open** to open any event of the map, listed or not.
- **New event...**: makes a new event (see below).
- **Delete event**: empties the selected event (see below).

### How the game picks an event

Every map has its own numbered events. What starts them:

- **Talking to a character**: talking to character N of a map runs event N of that map. Characters are placed in the [Map Editor](l1-maps).
- **Walking onto a step-on area**: area number N runs event (event base + N + 1). The event base is a number each map has; the status bar shows it. Some areas are only switched on at certain points in the story (the list says **story-dependent**).
- **Another event**: the command **Run an event of another map** ends one event and continues with another, on the same map or a different one. Cutscenes are often chains like this.
- **The game itself**: a few events (the opening intro, for example) are started by the game's code.

### Making a new event

1. Pick the map, then press **New event...**. The **New event** window opens on that map (you can pick another map on its left).
2. Under **What starts it?** choose **Walking onto an area** and drag a rectangle on the map below, **Right after another event** and pick the event it follows, or **Talking to a character** and pick the character.
3. **Plays only once** is ticked at first: the event only happens the first time, using a free story flag that is named for you ("Once: map, event"). Untick it if the event should play every time.
4. Press **Create and open**. The new event is empty and opens in the editor, ready for dialogue, moves and camera work.

What the three choices do:

- **Walking onto an area** adds a step-on area to the map. On the map, pink boxes are step-on areas already in use (dashed ones are switched off) and yellow boxes are characters.
- **Right after another event** adds a "Run an event" command at the end of the event you pick, so the new one plays when that one ends.
- **Talking to a character** only lists characters that have no event yet. To get a new character, add one in the Map Editor first.

New events go in the ROM's added space, so if the ROM is still 1 MB the window asks to expand it to 2 MB first. If anything goes wrong while making it, nothing is changed.

![The New event window: what starts the event, and the map to draw a step-on area on](images/l1-events-new.png)

### Deleting an event

**Delete event** first tells you exactly what changes:

- Its lines are removed and it becomes an empty event, so nothing that still points at it can crash the game.
- Talking to its character will do nothing (the character stays on the map).
- Its step-on areas are switched off.
- Events that continued with it end there instead (their "run event" commands become an end).

Edit > Undo takes it all back.

## The event editor

The editor shows the event's header, a line saying what the event does, where its script sits in the ROM, how many bytes and lines it has, and a short help line with the dialogue tags. Under that are the lines, and at the bottom **Undo**, **Redo**, **Revert** and a status line.

At the top right you choose how to see the event:

- **Lines**: edit it line by line (the normal view).
- **Flow**: the event as a graph.
- **Bytes**: the raw bytes of every line.
- **Show bytes**: shows each command's byte (hex) in the Lines view.
- **Stage** and **Timeline**: the cutscene stage and timeline (see [Cutscenes](l1-cutscenes)). The stage opens by itself for events that move characters or the camera.
- **Insert at start...**: adds a line at the very beginning.

### Lines

Each line is either a dialogue box or a command. On the left of each line is its number (hover it for its ROM offset), a grip to drag the line to a new place, and up and down buttons. On the right, **+** inserts a line below and **x** deletes the line.

Dialogue lines:

- Pick who speaks from the list (narration, a text box, the leader, a party member, a character...), when the line allows it.
- Type the text in the box. `Enter` starts a new line in the box.
- Tags: `[Hero]` `[Lufia]` `[Aguro]` `[Jerin]` `[Maxim]` `[Selan]` `[Guy]` `[Artea]` print a name, `[ITEM:xx]` `[SPELL:xx]` `[TOWN:xx]` print an item, spell or town name, and `[xx]` or `[xx:yy]` are other text codes. Keep the codes that are already there.
- The line under the box shows its size in bytes.

Command lines:

- The command's name in gold, then its values. Most values are lists (who, which direction, which item, which map, which song); others are numbers (hex where the label says so). Type a value and leave the box to apply it.
- Jump values ("go to", "first time", "later") are picked by line. **→** goes to where the jump leads: a line of this event, the start of another event, or code outside it (**Back** brings you back).
- A story flag value has a flag button: it shows the flag in the **Story flags** tab with every place it is used. The flag's name shows next to it.
- A song or sound value has **Listen**: hear it as the game plays it (click again to stop).
- A **Run an event of another map** line has a button to open the event it continues with (**Back** comes back).
- A grey line describes what the command does, and another says when the event waits there (for example "until the walk ends").
- With **Show bytes** on, the command byte itself can be changed (hex).

Problems show in red under the line, for example a value out of range.

### Adding lines

**+** on a line (or **Insert at start...**) opens a menu:

- **Dialogue: narration**, **Dialogue: text box**, **Dialogue: the leader speaks**, **Dialogue: character 1 speaks**.
- Commands by group: **Flow**, **Story flags**, **Characters**, **Camera & screen**, **Music & sound**, **Timing**, **Party & items**, **Places & map**, **Shops & services** and **Text window**. Hover a command to see whether the event waits there.
- **Other command (type its bytes)**: a raw command for anything the list doesn't have. Turn on **Show bytes** to type its command byte.

Some commands (like the emote bubble) are only offered on the Cutscenes page.

Some useful commands:

- **If flag is set, go to** / **If flag is not set, go to**, **Set story flag**, **Clear story flag**: the story's memory (see Story flags below).
- **First time only**: goes one way the first time and another way later, using a map flag.
- **Choice targets (for the next text box)**: the next text box asks a question, and each answer jumps to its own line.
- **If the party has an item**, **If character knows a spell**, **If level is at least**: branch on the party.
- **End**: the event stops here.

### Moving and deleting lines

- Drag a line by its grip, or use the up and down buttons. Jumps keep pointing at the same lines.
- **x** deletes a line, after asking (it sits right next to **+**). Jumps to it move to the line after.

### Flow

The Flow view draws the event as cards. A card is a run of lines that play one after the other. Gold arrows are jumps, grey arrows run on to the next card.

- Click a card to edit its lines in the list under the graph.
- Drag cards to arrange them, and **Auto-layout** to tidy them.
- Drag a gold port onto a card to change where that jump goes.
- Right-click a card for **Insert a line after this card...**, **Duplicate these lines** and **Delete these lines**. Right-click empty space for **Add a line at the end...** and **Auto-layout**.
- Middle mouse drags the graph, **Ctrl + wheel** zooms.

![The Flow view: cards for runs of lines, gold arrows for jumps](images/l1-events-flow.png)

### Bytes

The Bytes view shows the bytes as they will be written, with the jumps already worked out. Gold is a command, white is text, light gold is text codes, cyan underlined is a jump target and orange is an unknown command. Edit a command's hex and press `Enter`: several commands split the line, an empty box deletes it, and a new jump value moves the jump to the line at that offset. Dialogue is edited in the Lines view.

### Undo, revert and saving

- **Undo** and **Redo** (`Ctrl+Z`, `Ctrl+Y`) step through the editor's changes, up to 50 steps. Typing in one box within 2 seconds counts as one step. Inside a text box, the box's own undo applies.
- **Revert** puts the event back as the project has it.
- The status line says whether an edit keeps the event the same size (it is written in place) or changes its size (the event is moved when written).
- The event is written by itself when you pick another event, leave the page, save the project or click **Apply** in the main top bar.
- An event that changes size needs the ROM's added space, so the ROM may be expanded from 1 MB to 2 MB. Expanded ROMs work in BizHawk, Snes9x and bsnes. Savestates made before the expansion undo anything stored in the new space, so continue from an in-game save.
- If another page, Undo or a patch changed the event while you had edits here, the editor won't write over it. The status line says so: **Revert**, then make the edits again.

> Tip: Some events jump into code outside their own script. Following such a jump opens that code on its own ("code at ..."). There you can only make same-size edits; open the event itself to add or remove lines.

## Story flags

Story flags are on/off switches the whole game shares, for example "Lufia joined". Events set and clear them, and check them to choose what happens. Map setup scripts check them to change what a map shows (who stands where, which doors are open). Because every event shares them, change them with care.

- The list shows each flag in use with its name and how often it is set, cleared and checked. **Find** filters by name or number.
- **Show free flags**: also lists the flags nothing in the game uses (no event, map setup or game code). The line under it says how many are left for your own quests.
- **What it is and does**: a description worked out from where the flag is used.
- **Name of this flag**: your own name for it. It is kept for every copy of the ROM; leave it empty for the automatic name.
- **New flag**: claims the first free flag and names it "My flag xx", ready to rename. Use it in your events with **Set story flag** and **If flag is set, go to**.
- **Free this flag**: gives a flag back to the free list. Its name goes; events that use it are left as they are (you are warned if any still do).
- **Where it's used**: every place the flag appears, sets first. Click one to open that event with the line highlighted. A map setup script use only shows its address in the status bar.

![The Story flags tab with a flag picked and the places it is used](images/l1-events-flags.png)

## Live flags

**Live flags** watches the game while you play it in BizHawk, and shows which story flags are on.

1. Start BizHawk from the [Memory Monitor](memory-monitor) with the Lufia Forge tool open, and load the game. The top line changes from **Not connected** to **Connected** with the frame number, and the next line shows the map and whether an event is running.
2. The list shows every flag with its value, name and RAM address. Rows flash green when a flag turns on and red when it turns off.
3. Filter with **All flags**, **Changed while tracking** or **Only ON**, or search by number or name.
4. **Watch**: type any WRAM address (hex, like `1296` or `7E1296`), a **bit** (0 to 7) and a name, then **Add**, to watch your own bits too.
5. **Import names (CSV)...** reads lines `flag,name,description` (flag in hex) to name story flags, and `$address,bit,name` to add bits to watch.
6. The **Event log** lists every change while you play, with the frame and time. **Auto-scroll** follows the newest one, **Export CSV...** saves the log and **Clear** empties it.

> Tip: Play through a scene with Live flags open to see exactly which flags it sets, then use the same flags in your own events.
