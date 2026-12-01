# Treasure (Lufia II)

The Treasure page lists every chest and hidden item in the game, map by map, and lets you change what each one holds: any item, or an amount of gold. To add, move or take out treasure, use **+ Chest** and **+ Hidden item** on the [Maps](l2-maps) page.

![The Treasure page with the first map selected](images/l2-treasure.png)

## How it works

- **Chest list** (left): each map that has treasure, as its number (hex), its name and how many it has.
- **TREASURE** card (right): one row per treasure, **Chest nn at (x,y)**, with what it holds. Places are in 16x16 blocks, as on the Maps page. The line above says how many treasures the map has and how many the game has in all.

Pick a new item in a row's list and it is written to the ROM at once. **Edit > Undo** takes it back.

Each treasure has its own opened flag, so it is found once and the item can be anything. A `*` after a row means the treasure is left out of the game's count of opened chests.

## Gold

Pick **Gold** at the top of a row's list and type the amount (1 to 9,999,999), then press Tab to write it. In the game the party reads "Found 500 GOLD" and the gold is added once. Up to 32 different amounts can be used in the whole game (treasure with the same amount shares one).

## With the Maps page

The Maps page edits the same treasure. When you open this page, the Maps page's unwritten edits go in first, and a change here is written only to the treasure you changed. Back on the Maps page, the map shows the change. Neither page writes over the other's changes.

If another hack moved the treasure tables, the page is read only.
