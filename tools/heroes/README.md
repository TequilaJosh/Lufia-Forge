# Up to 10 heroes (Lufia II)

`l2heroes.asm` lets the US Lufia II have 3 more playable heroes (8, 9 and 10). `gen.py` assembles it with
`tools/limits/asm65.py` and writes `LufiaForge/Core/Lufia2/L2Heroes.Data.cs`: the places it changes, with the game's
bytes, the added block, and where the new heroes' tables sit in the block.

```
python tools/heroes/gen.py "<clean US Lufia II ROM>"
```

## How it works

* The game keeps 7 hero blocks in low RAM (`$7E:0BAD + slot * $BE`), and every party list (`$0A7B`, `$0926`, battle
  `$153D`, actor ids) holds slot numbers 0-6. That all stays. A table in cartridge RAM says which hero (0-9) is in each
  slot.
* Low RAM has no room for more blocks (BizHawk survey, `docs/lufia2/characters.md` section 6), so the cartridge RAM
  grows to 32 KB (header byte 0x7FD8, 03 -> 05) and the heroes who aren't in a slot are kept there. The game's boot
  check that wants 8 KB mirrored at `$70:2000` (`$80:809A`) becomes the table's set-up.
* Hero to slot: event commands that name a hero (14's hero checks through `$80:A1CC`, 23, 29, B9, BA, 2B, 2C) read the
  hero byte through a small routine in bank `$80` (`$80:9BE8`, after the extra flags' bytes) that moves the hero into a
  slot when it has none: its own slot when that hero isn't with the party, else a slot holding a new hero, else any slot
  whose hero isn't with the party (never Maxim's slot 0). Actor ids 7-9 in the actor lookups (`$80:BF6F`, `$80:BF92`)
  become the new hero's slot.
* Slot to hero: battle palette choice (`$81:856F`, `$81:CA25`), battle sprite sheet (`$81:BB91`), swing and cast
  animations (`$81:94D7`, `$81:B031`), level-up growth (`$81:F8B2` plus the 7 `LDA ($B2),Y` made `LDA [$B2],Y`),
  starting stats (`$81:F95B`), the EXP curve (`$81:F9F4`), the walking party's sprite (`$84:822A`), the menu sprite
  sheet and palette (`$86:8F7F`, `$86:9132`), the file screen (`$82:F3D0`), and who can equip / learn (`$82:BE39`,
  `$82:E56B`, `$82:E6C2`, `$82:FD59`).
* A new hero's block is made the first time it gets a slot, by the game's own InitHeroBlock (`$81:ED8E`) from its
  record. It ends with RTS, so it's called with a return address that lands on the RTL at `$81:F978`.
* Saves: right after packing (`$80:90D7`) the 7 slot blocks go into the store, then the table and the store go into the
  save slot's copy (`$70:3000 + slot * $800`) with a sum of the save buffer. Loading (UnpackSaveData `$85:C614` and
  `$85:C749`) brings back the copy whose sum matches, before unpacking (stats come from growth), and gives the slots
  holding another hero their saved block after (the save keeps only Maxim's name). No match: every hero at home. A new
  game resets the table at `$81:EC3C` (NewGameParty; UnpackSaveData runs the hero set-up too).
* A new hero's sheet of its own sits in added space (banks `$C0` up), where `$2180` isn't the WRAM port, so the battle
  copy for new heroes is done in the added code with `STA $002180`.

The block ends with the new heroes' data, which Lufia Forge writes (only the code is compared when finding the patch):
count, palette choice, animation hero (also its EXP curve), map sprite, sprite sheet, the hero shown on the file
screen, growth (`3 x $70`), starting stats (`3 x 14`), new-game record (`3 x 64`), and a byte per item / spell for who
can equip / learn (bit = new hero).

Lufia Forge: Characters page, "Add a hero" card (a new hero starts as a copy of a game hero) and the "New hero: looks
and moves" card; the Items and Spells pages tick new heroes too; event steps list them.

Checked in BizHawk (2026-11-28): joining, leaving, swapping back, two new heroes at once, battle (sprite, level-up),
menu, map sprite, equip list, spell learning, saving and loading (also a save from the unpatched game), the file
screen, and a hero made in the window. Kits: scratchpad `hero/kit` (herokit heroes / openhero), `hero/ten` (run.lua,
steps.lua, go.ps1, goload.ps1), `herowin` (window test).

Not done: the report screen (SCENARIO) still shows the game's 7 heroes' sprites; the Ancient Cave treats a new hero like
the hero whose slot it has.
