# Undo and the history

Every change written into your project, from any tab and any page, becomes a step you can take back. **Edit > Undo** takes back the last one, **Edit > Redo** puts it back, and **Edit > History** jumps back (or forward) several steps at once.

## Undo and Redo

- **Edit > Undo** (`Ctrl+Z`), or **Undo** on the toolbar, takes back the last step. The menu item names it, for example **Undo: Lufia II: normal new-game start**, and so does the toolbar button's tooltip.
- **Edit > Redo** (`Ctrl+Y` or `Ctrl+Shift+Z`), or **Redo** on the toolbar, puts back the last step you undid.
- After an undo or redo every tab reads the project again, and the status bar says what was undone or redone.

A step is whatever one action wrote: saving a record, a whole patch, a merge, a clean slate. Big actions are one step, so one undo takes all of them back.

### Where the keys go

- While you type in a text box, `Ctrl+Z` and `Ctrl+Y` work on that box's text, as in any Windows program.
- The map editors (the Lufia 1 **Map Editor** and the Lufia II **Maps** page) have their own undo for painting that isn't applied to the project yet. While such a map is on screen, `Ctrl+Z` takes back your last stroke there first. Once the map's edits are written, the app's history takes over.
- Everywhere else, the keys go to the app's history.

### Edits not written yet

Many pages hold your edits until you pick another record or change page. Undo writes those edits into the project first, so they are what undo takes back first. Redo also writes them first; if that made a new step, there is nothing left to redo (a new change always clears the redo list), and the status bar says so.

If an edit can't be written (a value out of range, say), Lufia Forge asks whether to go on anyway. Going on loses that edit.

## The History list

**Edit > History (click a step to go back to it)** lists the last 40 steps, newest at the top, each with the time it was made:

- A line with `â†¶` is a step that is in the project now. Click it to undo it and every step after it.
- A greyed line with `â†·` is a step you undid. Click it to redo it and every undone step before it.

If edits were waiting in a page, they are written first and you are asked to pick the step again.

## Good to know

- The history keeps up to 500 steps (fewer if they are very big), and starts fresh each time you open a project. It isn't saved in the project file.
- Undo changes the project, so a project you saved becomes unsaved again. **Save Project** keeps the undone state.
- The fixes Lufia Forge makes when a project opens are steps too, so you can undo them (see [Projects](projects)).
- Names you give maps and story flags aren't part of the history: undo doesn't change them.
- To keep a version you can always go back to, even after closing the app, use **File > New Project From This One...** (see [Projects](projects)).
