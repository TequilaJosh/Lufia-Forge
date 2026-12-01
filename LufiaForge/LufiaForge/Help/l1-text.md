# Text

The **Text** page (Lufia tab, **World** group) lists every dialogue box in Lufia 1 in one place: where it happens, who says it, with a picture of the character. Pick a box to rewrite it. This is the quickest way to fix a typo, translate the game or rewrite a character's lines without hunting through events.

![The Text page: all dialogue on the left, the picked box in the editor on the right](images/l1-text.png)

## The dialogue list

When the project opens, the page collects every dialogue box of every map (the status bar counts the maps as it goes). Each row shows:

- the character's picture, when a character says it;
- where it is: the map, and what starts the event (for example **Character 2 (talk)**) or the event number;
- who speaks;
- the start of the text, and **edited** once you have changed it.

Filters at the top:

- **Search**: words in the text, a map name or a character number.
- **Character**: everything one character says, on every map. Characters are recognised by their sprite (a character keeps the same sprite on every map); party members are listed as **Party leader** and **Party member** with their number. Each entry says how many lines, events and maps it has.
- **Map**: one map's dialogue only.
- **Characters only**: only lines from a character's talk event or spoken by one of the map's characters.

The status bar says how many boxes are shown out of the total.

## Editing a box

1. Pick a row. The editor shows the character, where the box is (map, event, line, speaker and its ROM offset) and the text.
2. Type the new text. `Enter` starts a new line in the box.
3. Use tags for names and codes: `[Hero]` `[Lufia]` `[Aguro]` `[Jerin]` `[Maxim]` `[Selan]` `[Guy]` `[Artea]` print a name, `[ITEM:xx]` `[SPELL:xx]` `[TOWN:xx]` print an item, spell or town name, and `[xx]` or `[xx:yy]` are other text codes. Keep the codes that are already there.
4. Pick another row, or save the project. The box is written then.

The line under the text box shows its size:

- **same size: saved in place** means the event keeps its place in the ROM.
- **was ... bytes: the event will be moved** means the event grows or shrinks and has to move to the ROM's added space. The first time, the ROM is expanded from 1 MB to 2 MB. Expanded ROMs work in BizHawk, Snes9x and bsnes; savestates made before the expansion undo anything stored in the new space, so continue from an in-game save.
- A few boxes sit in code an event jumps to. Those can't be moved, so keep them the same size (the size line says so).
- **Can't be saved** means the text has letters the game's font can't write; the line says which.

Buttons:

- **Open the event...** opens the whole script the box is part of in the event editor, in its own window. Use it to change who speaks or what happens around the line (see [Events](l1-events)).
- **Export all dialogue...** saves every box to a text file, each with its map, event, speaker and ROM offset. Handy for proofreading or translating.
- **Revert** puts the box back to the text it had before you started typing.

> Tip: To change who speaks a line, or to add a new box, use the event editor ([Events](l1-events)). The Text page only changes the words.

![The event editor opened from Open the event...](images/l1-text-event.png)

## When your text is written

- Your text is written by itself when you pick another box, save the project or click **Apply** in the main top bar. A written box gets the **edited** mark and the status bar says **Saved in the project**.
- If it can't be written, your text is kept and the box is picked again, with the reason in the status bar. Change it so it can be written, or **Revert**.
- If another page, Undo or a patch changed the box since the list was read, it can't be written from here. The page reads the list again, and if the box is gone a message shows your text so you can copy it (`Ctrl+C`) and put it back.
- When you come back to the page after changes elsewhere, the list is read again by itself (unless you have text that isn't written yet).

Saving the project (`Ctrl+S`) keeps your work, and File > Export ROM writes a playable ROM.
