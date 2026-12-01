# Exits (Lufia II)

The Exits page is a quick list of where every exit of every map leads: the map, and the place on it where the party arrives. It is handy for pointing many exits somewhere else without opening each map.

![The Exits page with the first map selected](images/l2-exits.png)

## How it works

- **Exit list** (left): each map that has exits, as its number (hex), its name and how many exits it has.
- **EXITS** card (right): one row per exit, **Exit nn at (x,y)** (where it is on this map), then the map it leads to and the **x** and **y** of the block where the party arrives. Places are in 16x16 blocks, as on the Maps page.

Pick another map or type a new x or y (the number is written when you leave the box) and the change goes into the ROM at once. **Edit > Undo** takes it back.

## What to do on the Maps page instead

This page only changes where an exit leads. On the [Maps](l2-maps) page you can also:

- add, move, resize and delete exits,
- pick the arrival place by clicking on the map (**Pick on map...**),
- change the arrival style (how the party arrives).

> Note: An exit pointed at the world map (map 00) here keeps its old arrival style. On the Maps page the world map arrival style is set for you, so point exits at the world map there.

Exits changed on the Maps page and here don't write over each other: this page writes only the rows you changed, to the exits as the ROM has them then. If another hack moved the tables this page edits, it is read only.
