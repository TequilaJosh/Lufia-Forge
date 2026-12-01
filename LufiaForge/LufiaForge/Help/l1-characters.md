# Characters

The Characters page sets how each playable character starts the game: their name, starting level, stats, EXP and the equipment they wear when they join. It is the first page of the **Party** group on the **Lufia** tab, and it also explains how all the Lufia data pages save your edits.

![The Characters page with the Hero selected](images/l1-characters.png)

## How the page is laid out

- The **Character list** on the left has the game's 8 character slots: `0` Hero, `1` Lufia, `2` Aguro, `3` Jerin, then the prologue party `4` Maxim, `5` Selan, `6` Guy and `7` Artea. Each line shows the slot number, the name the ROM has now and, in brackets, which slot it is.
- The cards on the right show the selected character: **STARTING STATS** and **STARTING EQUIPMENT**.
- The footer at the bottom has the **Revert** button and the status line (see "How your edits are saved" below).

## Starting stats

- **Name**: up to 5 letters. The Hero's name can't be changed here, because the player types it when a new game starts. Renaming a character changes the name in every list in Lufia Forge that shows it (Character Magic, Growth and others).
- **Level**: the level the character joins with (0-255).
- **HP**, **MP**, **STR**, **AGL**, **INT**, **MGR**: the starting stats (0-65535 each).
- **EXP**: the EXP the character starts with (up to 16,777,215).

> Tip: The ROM can hold numbers up to 65535, but the game is balanced for HP and MP up to 999 and stats up to 5000. The menus show HP and MP with 3 digits; the **Higher limits** patch on the [Settings & patches](l1-settings) page raises that to 9999.

How the stats grow after this (the EXP curve and the gain per level) is on the [Growth & EXP](l1-growth) page.

## Starting equipment

**Weapon**, **Armor**, **Shield**, **Helmet**, **Shoes** and **Ring** each pick an item from the full item list. `00` is an empty slot.

The page doesn't check who may wear what, so pick items the character is allowed to equip. Who can equip an item is set with the **Can be equipped by** boxes on the [Items](l1-items) page.

> Note: Maxim, Selan, Guy and Artea (slots 4-7) are the prologue party. The items they carry in their bag are on the [Prologue Items](l1-prologue-items) page.

## How your edits are saved

This works the same on every page of the Lufia tab (Characters, Items, Monsters, Music and the rest), so it is explained once here.

There is no Apply button on the page itself. What you type, tick or pick is written into the project by itself when you:

- pick another record in the list (another character, item, monster...);
- switch to another page or tab;
- save the project, export a ROM or play it in the emulator;
- click **Apply** in the top bar.

The footer at the bottom of the page shows what happened:

- **Revert** throws away the edits that aren't in the project yet and reads the record again as the project has it.
- The gold status line says what was written ("... saved in the project."), that nothing changed, or why an edit couldn't be written.
- The grey line under it shows where the record is in the ROM, for those who want to look at the bytes.

If an edit can't be written (a number out of range, hex bytes of the wrong length, a letter the font doesn't have), the record stays selected with your edits still on screen and the status line says why. Fix it and pick another record again.

Every write is one step in the project's history, so **Undo** and **Redo** in the top bar (or **Edit > Undo**) take it back. See [Undo and redo](undo). **Save Project** keeps everything on disk; see [Projects](projects).

> Note: When another page or tool changes the same data (for example the [Patch Manager](patch-manager) adding spells), a page reads the ROM again the next time you show it, as long as it has no unwritten edits of its own.

## Finding and arranging

- The box above a list says **Find... (Enter = next)**. Type part of a name or a number and the first match is selected. Enter goes to the next match, Shift+Enter to the one before, Esc clears it and the Down arrow moves into the list.
- Drag the splitters between the sections to make them wider or narrower. Lufia Forge remembers the sizes; double-click a splitter to put it back as it was.
- When the mouse is over a section, a small pop-out button shows in its top right corner. Click it to put that section in a window of its own (on another screen, as big as you like). Close the window, or click **Bring it back**, to put it back.
