# Text (Lufia II)

The Text page lists the lines people say in each map's scenes and lets you rewrite them. It is the quick way to change dialogue; to add new lines, change who speaks or change what happens around a line, use the [Events](l2-events) page and the [event editor](l2-event-editor).

![The Text page with the first map and its first line selected](images/l2-text.png)

## How the page is laid out

- **Map list** (left): each map that has text, as its number (hex), its name and how many lines it has. The line at the top of the right side says how many lines there are in all.
- **Line list** (middle): the map's lines as "speaker: text".
- **LINE** card (right): who says the line and where it is in the ROM, the text box, warnings, and **Apply**.

Each column has a pop-out button.

## Changing a line

1. Pick the map, then the line.
2. Type the new text in the box. A line break (Enter) is a new line in the text box of the game.
3. Click **Apply**. The line is written and **Edit > Undo** takes it back.

The text has to end the way the original does: with `[WAIT]`, `[END]` or `[CHOICE]`. Apply refuses it otherwise.

## Tags

- `[NAME]` is the hero's name.
- `[WAIT]` waits for a button.
- `[END]` ends the scene's text.
- `[CHOICE]` ends a line that asks a question.
- `[PAUSE xx]` waits a moment (`xx` is hex).
- `[GLYPH xx]` and `[xx]` are special letters and codes the game uses; leave them as they are unless you know what they do.

## Length and the box

A box shows 4 lines of 28 letters. When a line is wider, or the text has more lines, an orange warning shows: a longer line spills into the lines under it, and lines after the fourth come out garbled. The text is still written as typed, so break long lines with Enter and put the rest in another text (in the event editor).

Under the box, the counter says how many bytes the text takes and how many its place holds. Text that fits is written in place. Longer text is fine too: Apply writes the map's events again in added space, so a line can be as long as you like.

> Note: If another page changed the map's events since the list was read, Apply reads the list again instead of writing, keeps what you typed, and asks you to check the line and press Apply again.
