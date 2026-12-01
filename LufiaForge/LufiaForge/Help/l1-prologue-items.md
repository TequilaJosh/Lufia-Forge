# Prologue Items

The Prologue Items page sets the items Maxim's party (Maxim, Selan, Guy and Artea) carries in the prologue at the Fortress of Doom.

![The Prologue Items page](images/l1-prologue-items.png)

## How it works

The game gives the prologue party its bag with ten "give item" event commands in a row. This page shows those ten as rows: the slot number (**#**), the **Item** and the **Quantity**.

- Pick an item from the list for each slot. Item `00` is an empty slot.
- **Quantity** is 0-99. An empty slot is always written with quantity 0.

Edits are saved by themselves, like on every Lufia page: see "How your edits are saved" on the [Characters](l1-characters) page.

> Note: If the status line warns that the bytes don't look like the original give-item commands, this ROM's prologue event was changed by another hack. Be careful writing here, since the page writes to the same place in the ROM.

The prologue party's starting equipment and stats are on the [Characters](l1-characters) page (slots 4-7). The events themselves can be edited on the [Events](l1-events) page.
