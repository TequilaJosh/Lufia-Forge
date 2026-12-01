# Character Magic

The Character Magic page sets which spells each spell caster learns, and at which level. In the original game only the Hero, Lufia and Jerin learn magic.

![The Character Magic page with the Hero's spell list](images/l1-magic.png)

## How the page is laid out

- The **Spell casters** list on the left has the characters that learn spells. Under it a hint says what the lists can and can't do in this ROM.
- The **SPELLS LEARNED** card on the right lists the selected character's entries: the entry number (**#**), the **Level** and the **Spell**.
- Edits are saved by themselves, like on every Lufia page: see "How your edits are saved" on the [Characters](l1-characters) page.

## How the lists work

Each entry is a level and the spell the character learns at it. The game checks the entries in order, so:

- Keep the levels going up from the top of the list to the bottom.
- Level `0` means the character knows the spell from the start.
- Levels go up to `254` (`FF` would read as the end of the list).

> Note: The original game has a bug: the Hero's first entry is level 1, a level the Hero never reaches through a level-up, so that spell is never learned. Set it to 2 to fix it.

## Changing a spell or a level

1. Pick the character in **Spell casters**.
2. Type a new **Level** or pick a new **Spell** on any row.
3. Pick another character (or click **Apply** in the top bar) and the list is written.

## Longer lists, and magic for Aguro

In the original game the lists can't change length: you can change each entry, but not add or remove one, and Aguro learns no magic. The hint under the list says so.

Two patches in the [Patch Manager](patch-manager) change that:

- **Up to 128 spells, 64 per character** moves the lists to a block of their own. Then the **+ Add entry** and **Remove last entry** buttons work, and each character can learn up to 64 spells.
- **Spells and MP for Guy / Aguro** gives Aguro magic. With it, Aguro shows up in the **Spell casters** list with a list of his own.

**+ Add entry** adds a row at the end (one level above the last one) for you to fill in; **Remove last entry** takes the last row off. Both are written like any other edit.

> Note: With the longer lists, an entry with spell `00` (Nothing) is left out when the list is written, so it doesn't show up as an empty line in the field Magic menu.

> Tip: A ROM with an older version of the Guy / Aguro patch shows its lists the same way, and the first write brings the spell patch up to date (64 spells each). The status line tells you when that happens.

New spells themselves are made on the [Spells](l1-spells) page.
