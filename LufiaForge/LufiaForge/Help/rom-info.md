# ROM Info

The **ROM Info** tab is a read-only summary of the open ROM: which game it is, what its header says, how big it is and, for Lufia 1, what has been done to it so far. It's the quickest way to check that you opened the right file, or to see which built-in patches and fan hacks a ROM already has. It works with both games; Lufia II shows the header part only.

![The ROM Info tab for a clean Lufia 1 ROM](images/rom-info.png)

## The header rows (both games)

- **Game:** Lufia & the Fortress of Doom or Lufia II, as Lufia Forge detected it.
- **Internal Title:** the name stored in the ROM's header.
- **File:** the name of the ROM file the project plays (the copy next to your project).
- **ROM Size:** in KB and bytes.
- **Mapping Mode:** how the cartridge maps its memory, read from the header (**LoROM (0x20)** or **LoROM, FastROM (0x30)**).
- **Stored Checksum:** and **Stored Complement:** the two check values in the header.
- **Sum Check:** **Valid (sums to 0xFFFF)** when the two values fit together. Lufia Forge puts the checksum right whenever it writes a ROM, so an **Invalid** here usually means the ROM came from somewhere else.
- **SNES Header Offset:** where the header sits in the file (`0x07FC0`).

Lufia 1 also shows **Dict Start:** and **Dict End:**, where the game's text dictionary (the common words the dialogue is packed with) begins and ends.

## What has been done to the ROM (Lufia 1)

These rows are read from the ROM itself, so they are the same in every session, whoever edited it:

- **Started from:** what the project's starting ROM was: the clean US game, a known fan hack by name (Lufia Restored v3.2, for example), the US game with small changes, or a hack Lufia Forge doesn't know. When it changed, the parts that changed are listed (game code, events, maps and so on).
- **Kept as they are:** tables another hack moved to its own place. Lufia Forge doesn't write there, so those editors leave them alone.
- **ROM size:** 1 MB (the original size), 2 MB (expanded), 4 MB (the most a Lufia cartridge can address), or another size from another hack.
- **Lufia Forge edits:** how many maps, event script blocks, graphics/music/data resources and patch routines Lufia Forge has stored in the added space (expanded ROMs only).
- **Kept safe:** other data found in the added space (from other hacks or older copies), which is never overwritten.
- **Added space free:** how much of the added space is still free.
- **Built-in patches:** the [Patch Manager](patch-manager) patches that are in, or **none**. An older version that needs updating says so, with what to click.
- **Title screen:** shown when the title screen is animated with colour cycling.
- **Other hacks found:** for example Lufia Restored's item descriptions, which you can edit in [Items](l1-items).

When you open a changed Lufia 1 ROM, a one-line summary of the size, the Lufia Forge edits and other hacks also shows in the status bar.

> Tip: nothing on this page can be edited. To change the ROM size, use **Expand to 4 MB** in the [Patch Manager](patch-manager).
