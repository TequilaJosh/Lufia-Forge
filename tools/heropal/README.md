# Hero colour sets (Lufia II US)

`l2heropal.asm` lets the heroes' battle and menu sprites use colour sets beyond the game's two (`$97:CCF8` most
heroes, `$97:CD18` Guy). `gen.py <clean US ROM>` assembles it with `tools/limits/asm65.py` and writes
`LufiaForge/LufiaForge/Core/Lufia2/L2HeroPalettes.Data.cs`; `Core/Lufia2/L2HeroPalettes.cs` puts it in and keeps the
sets.

A hero's choice stays where the game keeps it (`$97:B411` and `$86:9165` for heroes 1-7, the 10 heroes patch's data for
8-10). 0 and 1 are the game's sets, 2 up are this patch's (its block, after the code: "LFHP", a word count, 30 sets).

Sites:

| Address | Game bytes | What the hook does |
|---|---|---|
| `$81:858C` | `STZ $15A8` `STZ $15A9` | battle start, after `$139C` gets each hero's choice: choices -> rows 0 / 1 |
| `$81:CA3E` | `JSL $8591A1` | the formation swap, after its loop: the same |
| `$85:8ABF` | `LDX #0` `LDA $CCF8,X` | LoadHeroSpritePalettes: loads the two sets the battle picked |
| `$86:913E` | `AND #$00FF` `ASL A` | LoadPartyPalettes: a set from 2 up is copied from the block |

A battle has two sprite rows for heroes (palettes 4 and 5); 6 is the hit flash and 7 the capsule monster. The lowest
choice in the party gets row 0, the next one row 1, and any third different choice shows with row 0's colours. RAM:
`$7F:FEE0` = $A5 once a battle picked its sets, `$7F:FEE1` / `$7F:FEE2` the sets in rows 0 and 1.

The sites don't touch the 10 heroes patch's (its `$86:9132` hook ends with a branch to `$86:913E`, where this one
starts), and both can be in a ROM in any order.
