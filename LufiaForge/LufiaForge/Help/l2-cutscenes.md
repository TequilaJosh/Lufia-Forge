# Cutscenes (Lufia II)

The Cutscenes page (in the **World** group) is for building scenes: characters appearing, walking, turning and speaking, the camera moving, fades and music. It lists every event of every map in one place and opens the picked one in the [event editor](l2-event-editor) with the stage and the timeline always on, so you can see who stands where after each step and build the scene by clicking the map.

![The Cutscenes page with a cutscene picked (Arek Daos Shrine, scene 01): the list on the left, the steps, the stage and the timeline on the right](images/l2-cutscenes.png)

A cutscene is an ordinary event of a map, saved the same way as on the [Events](l2-events) page. The two pages show the same events; this one is laid out for scenes.

## The cutscene list

The list on the left holds every event of every map, except the game's own map events (when the map is shown, on entering, before it loads). Each entry shows:

- the map number and name, and what starts it: **Scene nn: when the party enters** (with the story flag that decides it, if any), **Scene nn: on arrival from another cutscene**, **Talking to ...** (with the character's tile), or **Stepping onto (x,y)-(x,y)**;
- in green, how many stage commands (moves, appearances, camera, fades) and text boxes it has, the story flags it turns on, and whether it goes to another map;
- its first line of text, and the sprite of the character talked to.

To narrow it down:

- Type in the search box: it searches the map, what starts the cutscene, what it does and its first line.
- Pick a map in the box under it (**All maps** shows everything).
- Tick **Only bigger scenes (6+ stage commands)** to see only the real scenes.

The line under the list says how many are shown. If the project locks the events (a red note at the top of the list says why), they can't be changed.

Click a cutscene to open it. The editor writes the one you leave first, by itself.

## Building a cutscene

The editor works as on the Events page (see [Event editor](l2-event-editor) for every part). Here the stage is always shown and gets most of the room, and the timeline is on.

1. **Pick a step** on the left to see the stage right after it: who stands where, which way they face, the camera's box, the screen after a fade and the text box of a line.
2. **Add steps**: **+** on a card inserts a step below it (text first, then every command by group). Or click a character on the stage, then a tile: it walks there, walks a path, appears there, turns to face it or leaves. Right-click a tile for the camera, the party's start, changing the map's tiles, sparkles and a new character.
3. **Watch it**: **Play** plays from the picked step, roughly at the game's speed, following checks and jumps with the story flags ticked under **PLAYBACK STARTS WITH**. Walks are drawn tile by tile; a walk the game would stop (a wall, another character, the walk area) stops on the stage too, with a red box and a warning.
4. **Go on elsewhere**: **Go to another map...** makes a scene on another map (it shows Maxim and fades in) and adds the step that goes there. **Open scene** on that step opens it; **Back** comes back.
5. **Test it**: open **Test in the game (or start the game here)** under the stage and press **Test in the game**. A new game starts on this map with the cutscene ready to play. **Normal start** puts the game's opening back.

Edits are written when you leave the cutscene, save the project or press **Save**. **Undo** and **Redo** (Ctrl+Z, Ctrl+Y) work on the steps before that; **Edit > Undo** takes a save back.

> Tip: For new characters that only cutscenes use, press **Cutscene character...** above the stage, pick a sprite and click a tile. The character is made with the map but stays hidden until a step makes it appear. For a cutscene that plays once, it is gone the next time the map loads after the cutscene has played.

## Making a new cutscene

Press **New cutscene...** above the list. The **New cutscene** window opens.

![The New cutscene window, with "When the party enters the map" picked, the party's point marked on the map](images/l2-cutscenes-new.png)

1. Pick the **Map**. It starts on the map of the cutscene you had picked. Only maps that can hold events are listed.
2. Under **What starts it?**, pick what starts it (the choices are below).
3. **Plays only once** (for an area or a talk): a free story flag is checked first and turned on, so it plays one time. A "when the party enters" cutscene always plays once.
4. Press **Make the cutscene**.

The choices under **What starts it?**:

- **When the party enters the map (plays once)**: pick the point **The party stands on**. To play it only at one point of the story, type a story flag in hex under **Only while story flag** and tick **is on** (plays while the flag is on) or untick it (while it is off); leave it empty to play the first time the party enters. Flags F0-FF can't be used (they are cleared on every map change); the extra flags 100-17F can, once they are in. The map needs a preset point; add one on the [Maps](l2-maps) page if it has none.
- **Walking onto an area: drag a rectangle on the map**: drag over the tiles that start it.
- **Talking to a character of the map**: pick the character. One with "(has an event already)" can't get another; pick its event in the list instead.
- **Talking to a new character: click where it stands**: pick its **Sprite** and click its tile. It stands there from the start (not hidden), with the whole map as its walk area so it can walk in the cutscene.
- **When another cutscene sends the party here (a scene)**: a scene that a "Go to another map" step in another cutscene starts with its number. A new game can start with it too (Test in the game).

On the map, yellow boxes are the map's characters (with their start numbers), pink boxes the areas that already start events, and cyan boxes the preset points (P0, P1...). The gold box is your choice. Use **-** and **+** to zoom.

The new cutscene opens in the editor with one line of text ("...") as a placeholder. Change it, then add the rest.

What gets made:

- **When the party enters the map**: a scene that shows the leader and fades in, and a few steps at the top of the map's "on entering" event that send the party to it once (while the flag allows). The map loads again with the scene, the party on the point you picked.
- **Walking onto an area**: a trigger area and its event.
- **Talking to a character**: a talk event for that character, or a new character on the tile and its talk event.
- **When another cutscene sends the party here**: a scene that shows the leader and fades in, ready for a "Go to another map" step to point at.

## Deleting a cutscene

**Delete** takes the picked cutscene off its map. A message says exactly what changes before you say yes:

- A talk cutscene: talking to that character will do nothing.
- An area cutscene: stepping on the area will do nothing (the area stays on the Maps page).
- A scene: if it plays when the party enters the map, that check goes too (left in, the screen would stay black). Other steps that still go to it are named, so you can change them; they would leave the screen black too.

The project keeps a copy: **Recover...** on the [Events](l2-events) page puts it back.

## Gotchas

- A scene only plays when a "Go to another map" step (or a new game) sends the party there. The scene has to show Maxim and fade the screen in, or the screen stays black; the editor warns you and saving fixes it for scenes on other maps.
- A hero who isn't in the party at that point of the story can't be moved or speak over their own head: the game moves Maxim instead. Use a map character that looks like that hero (the card offers a button for it).
- Story characters (such as Tia) only show up on the map the story sent them to. Test in the game sends the ones the cutscene uses there for the test.
- The stage doesn't know where wandering characters have gone, or where the party members behind the leader stand.
