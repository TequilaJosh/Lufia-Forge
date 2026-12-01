# Credits (Lufia II)

The Credits page edits the staff roll that scrolls at the end of the game. You edit it as plain text, one line per part of the roll, and press **Apply** to write it into the ROM.

![The Credits page showing the game's staff roll](images/l2-credits.png)

## The text

The roll is read from top to bottom. Each line starts with one of these words:

- `heading: text`: a heading.
- `name: text`: a name, centred. Spaces after `name: ` are kept, so a name padded with spaces stays as it is.
- `gap: n`: `n` blank lines of scrolling (0 to 255).
- `picture: tile`: a picture tile, as a hex number. It shows as two rows: the tile and the tile `40` (hex) after it.
- `effect`: a screen effect.

Empty lines are skipped. Headings and names can only use plain letters, digits and punctuation, because the credits font has nothing else.

## Writing it

1. Change the text in the box.
2. Press **Apply**. If a line can't be read, nothing is written and the status line names the line and what is wrong with it.
3. If it worked, the status line says **Written** and how much room is used. Edit > Undo takes it back.

**Revert** throws away your typing and shows the roll as the ROM has it now.

> Note: The credits have a fixed room of 1749 bytes, shared by all the lines. The status line shows how many are used. A longer line needs room from a shorter one; if the text is too long, Apply tells you by how many bytes.

If another hack moved where the game keeps its credits, **Apply** refuses and says so, so it can't write over that hack's data.

To change the font the credits are drawn with, see **Fonts > Credits font** on the [Graphics](l2-graphics) page.
