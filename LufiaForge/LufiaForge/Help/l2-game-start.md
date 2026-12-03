# Game start (Lufia II)

The Game start page sets where a new game begins: the map, the cutscene that plays, the preset point the party stands on and the story flags that are on. Use it to start your own story somewhere else, or to jump straight to a scene you are testing. The party, gold and items a new game starts with are on the [Characters](l2-characters) page.

![The Game start page of a project made from the US ROM](images/l2-game-start.png)

The start is written to the ROM at once, and **Edit > Undo** takes it back.

## NOW

The **NOW** card says where a new game starts at the moment: the game's own opening, or the map, point, story flags and cutscene set here (or by the Maps page's test start, or by Test in the game on the [Cutscenes](l2-cutscenes) page). If the cutscene changed since the start was set, it says so: set the start again to play it as it is now.

## Starting the game somewhere else

1. Pick the **Map**. Only maps with an event block and at least one preset point are listed (add points with **+ Point** on the [Maps](l2-maps) page).
2. Pick the **Cutscene that plays**: **No cutscene: the party stands on the point**, one of the map's scenes (marked when it plays as the party enters the map), talking to a character (it plays when you talk to them), or stepping onto an area. Each shows the start of its first line.
3. Pick the point **The party stands on**. For a stepping-on cutscene a point on its area is picked for you, so its walks start from there; if the area has no point, the note says so.
4. Check the **Story flags the cutscene checks**. The ticks are the ones it needs to play to the end, worked out by playing it back. Change them only to start it another way.
5. Type any **More story flags on** (hex, with spaces between, for example `0B 1A`), for the story so far.
6. Leave **Skip the opening and the title at power on** unticked for a game to share: turning the game on plays the opening and the title as usual, and **New game** starts here (**Continue** loads a save). Tick it to try the start quickly: turning the game on goes straight in, with no title and no Continue. Either way a new game after a game over starts here too.
7. Click **Set the start**.
8. Click **Play in BizHawk** to write the ROM as it is now and open it in BizHawk, then start a new game.

**The game's opening** makes a new game start with the game's own opening again.

> Tip: Put the game's opening back before you share your hack, unless your story really starts somewhere else.

A story flag is an on/off switch the game uses to remember what has happened (a boss beaten, a door opened). See [Events](l2-events) for more about flags.

## Limits

- A new game can't start on the world map (the party would stand in the sea). Start in a town next to an exit to the world map.
- If the ROM's new-game code isn't the US game's (another hack changed it), the start can't be moved and the page says so.
