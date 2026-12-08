# Event editor (Lufia II)

The event editor is where you change what an event does, step by step. The same editor is on the [Events](l2-events) page (on the right), on the [Cutscenes](l2-cutscenes) page, and in a window of its own that the [Maps](l2-maps) page opens when you double-click a character or a step-on area. Each step is a card you edit in place; next to the steps is the stage, the map with its characters, which shows what happens at each step.

![The event editor on the Events page, with a talk event open: the step cards on the left and the stage on the right](images/l2-event-editor.png)

## How an event works

The game runs an event's steps from the top down. Some steps make the game wait (a text box until the player presses a button, a walk until it is done, a fade); the others run at once and the next step follows in the same moment. Checks and "go to" steps jump to another step. The event stops at an End step, at a step that leaves the map, or when a shop or church opens.

## The layout

At the top:

- The title: the map and what starts the event. Under it, **What it does** in a few words, where the script is in the ROM, its size, and how many steps and text boxes it has. If an event can't be read as steps, it says why and it can't be changed here.
- **How cutscenes work**: a short guide that opens and shuts.
- **Characters: n on this map, m in this event**: the Characters section (see below).
- **Stage** and **Timeline** turn the stage and the timeline on and off. The stage comes on by itself for an event that moves characters, the camera or the screen.
- **Steps** and **Bytes**: the step cards, or the bytes of every step as they will be written, with what each does.
- **Show bytes**: shows each step's bytes (hex) on its card.
- **Insert at start...**: adds a step at the very top.

At the bottom: **Copy steps**, **Paste**, **Undo**, **Redo**, **Revert**, **Save** (and **Close** in the pop-up window), with the status line on the left. The status line tells you what the last action did; read it after you save.

The Steps, Stage and Timeline panels can each be popped out into a window of their own with the small button at their top right.

## The step cards

Each card has, on the left, its step number (hover it for its place in the ROM), a grip and the up and down arrows. On the right are **+** (insert a step below) and **X** (delete it).

- Click a card to pick it. The stage shows the map as it is right after that step, and new steps from the stage go below it.
- Drag the grip to move a step, or use the arrows.
- **X** deletes a step, after asking (it sits right next to **+**). Steps that jumped to it go to the next step instead. An event needs at least one step.
- Shift+click a second card to mark all the steps between, for **Copy steps**.

Under a command's fields the card says what the step does in plain words, where the event waits ("The event waits here until the walk is done"), which steps jump to it ("from step 4"), and whether its code is shared with another event ("shared with talking to ..."). It also says in blue where a check or jump goes with the story flags ticked under the stage, or that playback doesn't reach the step (such cards are greyed out). The picked card also shows the command's help: what it does, its catches (for example a step that acts on the last character named when the character is hidden), and what each of its values means. Problems show in red, often with a button that fixes them. Hover a command's name to see how sure its meaning is (checked in the game, read from the game's code, or from how the game's own events use it).

### Fields

A command's values are boxes and lists on its card. Lists hold names (characters, items, maps, songs, story flags with your names from the Flags tab); number boxes say so in red if a value is out of range. Some fields have a button:

- The arrow button: go to the step this jump leads to.
- **Listen**: hear the song or sound (click again to stop).
- The flag button: where else this story flag is used (opens the Flags tab).
- **Pick on the stage**: click the place on the stage (a point there is used or made, a door or exit is found).
- **Pick on the map...**: for where "Go to another map" arrives, or where a story character is sent: click the place on that map.
- **Draw on the stage**: draw the path a character walks (see "Drawing a path").
- **Pick on the stage** on a tile copy: pick where the map changes and where its new look comes from.

## Adding steps

**+** on a card (or **Insert at start...**) opens a menu:

- **Dialogue: the person talked to says** (talk events only), **Dialogue: Maxim says**, **Dialogue: a character of the map says**, **Dialogue: narration**, **Dialogue: a question (yes / no)**.
- **Ready-made**: **Sparkles on a spot**, the game's warp sparkles (they appear, turn, close in and go, and the event waits for them). You pick the spot on the stage.
- Then every command, sorted into groups. Hover a command to read what it does. The ones the game hardly uses are under **Rarely used**.

You can also add steps by clicking the stage (see "The stage").

## The step kinds

Here is what each group holds. Each command's card explains its fields.

### Text

- **Dialogue** steps: a text box said by the person talked to, a hero, a character of the map, or narration (a box centred on its text, at a row of the screen). See "Text steps" below.
- **Ask a question**: the text, then one line per answer at the end. Each answer goes to its own step; pressing B closes the box and the event goes on with the next step.
- **Text box style**, **Text box position** (for the next box only), **Text turns pages by itself** (after a number of frames), **Next message stays up while the player walks on** (like a sign), and the text voice commands (rarely used).

### Characters

- **Show a character**, **Hide a character**, **Put a character on a point** or on a tile, **A character turns**, **A character walks a path**, **Change a character's sprite**, **Show a sprite frame**, **A character blinks**, characters facing each other.
- **Let a character move on its own**, **Hold a character still**, **Everyone stands still**, **Wait for everyone to stop walking**.
- **Send a story character to another map**: for story characters (10-4E). From the next time that map loads they stand there. Map 02 starts 7-14 are "away", where the game sends story characters it is done with.
- **Draw a character shifted** and **Nudge a character**: pixel moves, as the Sinistrals use to stand between two tiles.
- **Add a map character (start-up script)**: only works in a start-up script. In an event the game puts Maxim on that character's place instead; saving fixes this for you (see "What saving fixes by itself").

### Character actions

- **A character does an action**: hop in surprise, collapse, hold up an item, step back, gestures, vanish or appear in a flash, walking one tile, and more. Follow it with **Wait for the action** to wait until it is done.
- **A character appears on a point (flash)**, **A character vanishes (flash)**, **A character flickers away**, **A character rides along with another**.
- Animations on a character, a point or scattered over an area, and rings of sparkles (grow, shrink, tilt, remove, wait for a ring).

### Party and items

- **Give an item** / **Take an item** (no message by itself: say it in a text box first), **Give gold** / **Take gold**.
- **A hero joins the party** / **A hero leaves the party**. Follow a join with **Line up the party** so the new member's sprite shows. The last member never leaves. Each join turns on that hero's "in the party" story flag (02-07) and each leave turns it off.
- **A hero learns a spell**, **Raise a hero's stat**, **Fill a hero's IP gauge**, **Take off a hero's equipment**, **Fully restore the party** (no fade and no music, unlike the inn), **A capsule monster joins**, **The party gathers on the leader**.

### Story flags and counters

- **Turn a story flag on** / **off**. Story flags are shared by the whole game, so change the game's own flags with care.
- **Set a counter**, **Add to a counter**, **Take from a counter** (counters hold 0-255; use 0F or below when the extra story flags are in).

### Flow and checks

- **End the event**: closes any text box, brings the camera back and ends.
- **Go to a step**, **If a story flag is on, go to a step**, **If a story flag is off, go to a step**.
- **Check conditions**: several checks in a row (story flags joined with "and" / "or", counters, items, HP, MP, spells, levels, facing, beaten monsters) with "if so, go to" and "if not, go to".
- **Say something different each time**: a counter picks the next of several steps (the last one repeats).
- **Check casino coins**, **Check whether a door is open**, **Check Dragon eggs**: the answer goes into flag FF; follow it with "If a story flag is on" for flag FF.

### Maps and places

- **Go to another map**: fades to black, loads the map with the party on a point (Maxim hidden) and plays that map's scene. Nothing after this step runs. The scene there has to show Maxim and fade the screen in, or the screen stays black for good. **Open scene nn of map nn** on the card opens that scene in the editor (**Back** returns).
- **Leave through an exit**, **Open a door** / **Close a door**, **Where Escape leads**, **Map settings**, the ship commands.
- **Copy map tiles from one area to another**: changes how part of the map looks and where the party can walk (a door opens, a bridge appears). See "Changing the map".
- **Update where the party can walk**: after changing map tiles with the quick copy.

### Shops and services

**Rest at the inn**, **Open a shop**, **Open the church** (the event ends when these close), **Start a story battle** (afterwards story flag FF is on if the party did not win; losing is game over except battles 0B and 25), **Game over**.

### Camera, screen, music, waiting

- **Camera**: move it, scroll to a point or tile, go back to the leader, wait until it stops. **Camera scrolls to a tile**, **Camera jumps to a point** or tile, **Camera stays where the leader is now**. The camera stays where the event put it until it goes back (or the event ends). Camera speeds are 1, 2, 4 or 8 pixels a frame: other speeds step past the spot and the camera shakes there for good, so saving changes them to the nearest of those.
- **Fade the screen out** / **in** (follow them with **Wait for the fade**), **Shake the screen** / **Stop the shaking**, **Flash a colour**, **Darken with a colour**, **End the colour**, screen on and off, **Draw the map again**, **Battle background**.
- **End the colour** also switches a map's night look (set on the Maps page) on or off at once, so an event can turn the night look's story flag on or off and then use **End the colour** to show the change straight away.
- **Set the map's music**, **Play a song now**, **Fade the music out**, **Stop the music**, **Play a sound**, **Sounds on or off**.
- **Wait (frames)** (60 frames are a second) and **Wait (seconds)**.

### Rarely used

Special scenes (ferry crossings, the title sequence, cinema bars), the Ancient Cave, the report screen, credits text, message speed and a few commands that do nothing or crash the game (shown so you can recognise them).

## Text steps

A text card has the speaker list, the text box, a line about who the game puts the box over, the size line and the ending list.

**Speaker**: **The person talked to**, one of the heroes, **A character of the map...** (a **Speaker** list appears to pick who), or **Narration (no speaker)** (with the row of the screen the box goes on). A question speaks as the current speaker.

**Ending**: what happens after the text:

- **then the event goes on**: the player presses a button and the next step runs.
- **then the event ends**.
- **the answers follow**: the question cursor (for a question).

### Typing text

- **Enter** starts a new line in the box.
- A box shows **4 lines of 28 letters**. The size line under the text says how many bytes it takes, its longest line and how many lines it has. If a line is wider than 28 letters, or the text has more than 4 lines, the line turns orange with a warning: in the game a long line spills into the lines under it, and lines after the 4th come out garbled.
- The game's dictionary words and repeated text are written out in full; when you change a text it is packed again for the game.
- A line break at the very end of a text would be an empty line at the bottom of the box, so it is left out when the text is written. An old event saved with one opens as edited with the break taken off: press **Save** to fix it.

Codes in square brackets:

- `[Name]`: the hero's name (Maxim's, or the new name if you renamed him). It counts as that many letters on the line.
- `[Pause 20]`: a pause of 20 frames (0 to 250, rounded to steps of 10). Takes no room.
- `[Voice 3]`: the sound the letters make (0 to 127). Takes no room.
- `[Glyph 41]`: a letter of the font's third page (two hex digits). Counts as one letter.
- Other codes show as two hex digits, for example `[0C]`, and are written back as they are. A plain `[` shows as `[5B]`. A code the app doesn't know stops the save with a message.

A text that gets longer than it was moves the map's events to Lufia Forge's event space when you save (the size line says so). That is fine: it just means the map's events are written to a new place.

The stage shows the text box of the picked text step, with the speaker's name, roughly as the game shows it.

> Tip: When a hero isn't in the party at that point of the story, the game points their text box at someone else. If the hero also stands on the map as a character of their own, the card tells you which one to pick as the speaker under **A character of the map...**.

## The Characters section

**Characters: n on this map, m in this event** lists who is on the map: each one's sprite, the start-up script line that makes it (and the story flags it is made under), where it stands, and the lines of this event that use it. The ones this event uses come first. Click **Start-up line n** to open the start-up script at that line, or **Line n** to pick that step. Open or shut, it stays that way for the next event.

- **Add a character...**: pick a sprite, then click a tile on the stage. A new character is made with the map (hidden) and appears there at the picked step.
- **Story character here...**: pick a story character (or make a new one), then click a tile: from the picked step on it stands there, from the next time this map loads.
- **When...** on a row: when the start-up script makes this character: **Always**, **Only while this story flag is on**, or **Only while this story flag is off**. Two characters can share a place this way, one before a flag and the other after.
- **Sprite...**: another sprite for it in this event (a "Change a character's sprite" step goes in before its first use).
- **Send away**: a "Send a story character" step at the picked step that sends it away, as the game does with Tia: gone from this map at once and seen nowhere after, until a later send brings it back.
- **Story character...**: opens it on the Events page's Story characters tab.
- **Make it a story character**: turns a map character into a story character. It gets a free story character number, a new game puts it on its place, and events can send it elsewhere. The start-up script no longer makes it, and this map's events use the new number. **Edit > Undo** takes it back.

## The stage

The stage is the map with its characters: the ones the start-up script makes, the story characters that stand there, and the leader where the event starts. Click a step to see the stage after it: who stands where (a gold frame marks who moved in that step), the camera's box (the dashed box, what the screen shows; untick **Camera** to hide it), the screen darkened after a fade, and the text box of a line.

- **Zoom** (or Ctrl + mouse wheel on the stage). Hold the middle mouse button to drag the map.
- **Play** plays the event from the picked step, roughly at the game's speed. **Stop** stops it.
- **Party start...**: click where the party stands when the event begins (on the stage only; the game puts it where the event starts).
- **Go to another map...**: pick a map and click where the party arrives. A new scene that shows Maxim and fades in is made there, and a step that goes to it is added after the picked step. Then press **Open scene** on that step to write what happens next.
- **Change the map's tiles...**: see "Changing the map".
- **Cutscene character...**: a new character for this map's cutscenes, made with the map and hidden until a step makes it appear.

### Adding steps from the stage

1. Click a character on the stage to pick it (a red frame). Click it again or press Esc to let go.
2. Click a tile. A menu offers: walk there, walk a path whose first place is there, walk a path starting there, appear there, turn to face it, or leave.
3. The step goes in below the picked step.

Right-click a tile (or click one with no character picked) for the same choices for every character, plus **Characters not on the stage** (the map's characters the stage has no place for at that step: they can walk a path starting there or appear there), and **Camera jumps here**, **Camera scrolls here**, **The party starts the event here**, **Change the map (copy tiles from another place)...**, **Sparkles here** and **A new character appears here...**.

A walk goes sideways first, then up or down, one step and one wait a tile. Walls, other characters and a character's walk area stop a walk in the game: the stage stops the character there too, marks the tile with a red box and explains why under the stage.

With a step picked that holds a tile (put on a tile, camera to a tile), clicking a tile moves the step there.

### Drawing a path

**walk a path** from the stage menu, or **Draw on the stage** on a "walks a path" card, starts drawing. Each click adds a place the character heads for; clicking the last one again (or right-click, or **Take back the last place**) takes it back. Set the **Speed**, how it **Faces at the end**, **Wait first** (frames before it sets off), **Camera follows it** and **The event goes on meanwhile** (off: the event waits until the walk is done; on: the next steps run while it walks, so two characters can walk at once, and "Wait for a character to stop walking" waits later). **Done** saves the path to the map and adds the step. A path other steps also walk gets a new number, so they keep theirs. Esc or **Cancel** stops.

![Drawing a path for Erim: the start (put on 9,10 first) and two places, with the path's settings and buttons over the stage](images/l2-path-start.png)

### Where a path starts

A path starts where the character stands, as far as the stage knows. To start it somewhere else, click **Set the start...** and then a tile: the character is put on that tile first (wherever it stood before) and walks the path from there. The game's own paths do this too. **Start where it stands** takes the start out again.

- **walk a path starting here** in the stage menu begins a path with its start on the clicked tile, ready for the places.
- A character the stage doesn't know the place of (it isn't listed, or the menu said it isn't on the map yet) can still walk a path: use **walk a path starting here**, under **Characters not on the stage** if it isn't listed by name. Its path always gets a start.
- After the walk the stage has the character where the path ends, so later steps can walk it on from there.

> Tip: a start puts the character there in one frame. To have someone walk in from off screen, set the start just outside the visible part of the map.

### Changing the map

**Change the map's tiles...** (or the menu entry) adds a step that changes how part of the map looks, such as a door opening or a bridge appearing:

1. Drag over the place that changes (blue).
2. Click where its new look is, on a part of the map the player doesn't see (orange), or press **Use a preset...** to use one of your presets instead.
3. The areas are made for you and the step is added.

Right-click or Esc cancels.

### Playback with story flags

**PLAYBACK STARTS WITH** (under the stage) lists the story flags and counters the event checks. Tick the flags that are on when it starts, and type the counters, to see the event play the way it would at that point of the story. Steps that turn flags on and off are followed as playback goes. **Questions take** picks the answer playback follows. Under it you see the flags that are on at the picked step.

Playback follows checks of flags and counters; checks of items, HP, spells and so on count as "not so". It stops at the end of the event, at a jump out of it, or after 3000 steps (a loop).

## The timeline

**Timeline** shows the steps in time under the stage: a track per character, the camera, the dialogue, the screen, music and sound, story flags and timing. Click a block to pick its step; a red line follows playback.

## Copy and paste

**Copy steps** (Ctrl+C) copies the picked step, or the steps marked with Shift+click. **Paste** (Ctrl+V) puts them below the picked step, in this event or another, on any map. Jumps inside the copied steps keep pointing at the copies.

Pasting onto another map opens a **Paste steps** window to match up each character, point, path and area the steps name with this map's. A map character the other map makes is added to this map by default, looking the same. Paths and areas can be copied over.

## Undo, Revert and Save

- **Undo** and **Redo** (Ctrl+Z, Ctrl+Y) take back changes to the steps before they are written.
- **Revert** puts the event back as the project has it.
- **Save** writes the event into the ROM now. It is also written by itself when you leave the event, save the project, press **Apply**, or close the pop-up window. **Edit > Undo** takes a save back.

If an event was changed on another page after you opened it here, it isn't saved; press **Revert** to read it again and make your changes again. A text with a code the game can't show stops the save and the status line names the step.

When the event keeps its size it is written over its old bytes. Otherwise the map's events move to Lufia Forge's event space (extra room past the game's own data) and are written there; you don't need to do anything.

### What saving fixes by itself

The status line lists everything that was put in:

- An **End** step at the bottom, if the last step doesn't end the event (the game would run on into whatever follows).
- A changed text wider than 28 letters or longer than 4 lines is broken at spaces to fit, and split into more text steps of the same speaker when it needs more boxes. A question only gets its lines broken.
- A colour, shaking or ring still going when the event ends gets the steps that end it.
- A wait for a ring nothing takes away (the game would wait forever) gets the game's steps first: the ring turns, closes in and goes.
- A map change while the screen is off gets **Draw the map again** after it (without it the change doesn't show).
- A camera step that scrolls "at once" (speed 0) gets speed 4. The game never scrolls at once, and when it does the map isn't drawn where the camera lands, so old rows stay on the screen. For a real jump use **Camera jumps to a point**. Projects get this fixed when they are opened.
- A hidden character that is put, turned or walked gets **Show** first (the game would move another character).
- An event that ends with Maxim hidden gets **Show Maxim** at the end (the player would walk about unseen).
- **Add a map character** in an event is moved to the start-up script: the character is made there, hidden, and the step shows it.
- Maxim flickering or vanishing (the game frees his place, and he turns up elsewhere afterwards) is played by a map character that looks like him.
- **Go to another map** to a map that has no such scene gets a scene made there that shows Maxim and fades in; a scene there that never fades in gets a fade-in at its top.
- A map's "on entering" event that goes to a scene that isn't there any more (the game would hang on a black screen) loses those steps.
- A character the start-up script only makes once a story flag is on, used by an event that turns that flag on, is made always and hidden, and shown in the event.
- Using an extra story flag (100-17F) adds the extra flags to the game if they aren't in yet.

None of these change the game's own events.

## Test in the game

**Test in the game (or start the game here)** under the stage:

1. Pick the point the party stands on (the one the game uses for this event is marked "where the game starts it"). Each point says what uses it: a new game starting there, a **Go to another map** from any map (and the scene it plays), an exit of another map landing on it, the step-on area it lies in, and the steps of this map's events that name it. A map without preset points offers a new one, where an exit into the map lands or where **Party start...** put the party. A step-on or talk event with no point where it plays offers (and picks) a new point there, so the camera and the walks start where they do in the game.
2. Tick the story flags under **PLAYBACK STARTS WITH** that should be on.
3. Check the **Party** ticks: the story's party at this event and the heroes the event uses. Tick to change it; Maxim always leads.
4. Press **Test in the game**.

The ROM is written and opened in BizHawk. A new game starts on this map with the party on that point and the flags on. A scene or a step-on event plays at once (for a step-on event the party stands on its area); for a talk event, talk to the character (one that doesn't speak as "the person talked to" plays at once). Before the test, texts too wide for the box are broken to fit and the other fixes above are made. An event that ends with "Go to another map" carries on there in the game.

Turning the game on goes straight into the test (no title screen), and a new game after a game over starts there too. It keeps starting there until you press **Normal start**, which puts the game's own opening back. You can also keep it as your hack's start; the [Game start](l2-game-start) page sets the same start in one place, and the party, gold and items a new game starts with are on the [Characters](l2-characters) page.

> Note: A hero who isn't in the party at a step can't be moved: the game skips them and moves Maxim (and the camera) instead. Such a card warns you, with a button **Use a map character that looks like ...** that makes a hidden map character with that hero's sprite and uses it in every step of the event.
