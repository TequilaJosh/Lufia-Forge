# Worlds (Lufia II)

The Worlds page adds more world maps to Lufia II and joins them at their edges: sail or fly off one world's edge and you come out on the world next to it. You paint each new world on the [Maps](l2-maps) page, the same way as Lufia II's own world map.

![The Worlds page of a project made from the US ROM](images/l2-worlds.png)

Each change on this page is written to the ROM at once, and **Edit > Undo** takes it back. A line at the top says what the last change did.

## World maps

The **WORLD MAPS** list starts with **Lufia II's world (map 00)**, then every world you added, each with the map that holds its entrances.

- **Rename**: type a new name in the box (up to 17 letters) and click **Rename**. Lufia II's own world keeps its name.
- **Edit this world on the Maps page**: opens the world on the Maps page. There you paint it, place its towns and caves (entrances, with **+ Exit**) and its battle zones.
- **Delete...**: takes the world out of the game. The worlds after it move down a number, and the grid and the mini map's place names follow. Its map stays in the map list; delete it on the Maps page if you don't need it.

## Adding a world

1. Type a **Name** under **NEW WORLD**.
2. Pick what to **Start it as**: **Open sea (paint it yourself)**, or **A copy of** an existing world (its land and battle zones).
3. Click **+ Add the world**. It goes on the grid next to the other worlds.
4. Click **Edit this world on the Maps page** and paint it.

A new world is drawn with Lufia II's world map pieces (or the copied world's), and starts with its battle zones. A copy brings the land, not the towns: give it its own entrances on the Maps page. You can add up to 7 more worlds; the line under the button says how many are left.

> Note: Each new world takes one of the new map numbers (`F2` to `FF`) for the map that holds its entrances, so it counts toward the 14 new maps.

## How they join

Under **HOW THEY JOIN** is a grid of 4 x 3 places. Pick a world in each place you want:

- Worlds side by side join at their east and west edges.
- Worlds one above the other join at their north and south edges.
- An empty place between two worlds keeps them apart.
- A world can only be in one place: putting it somewhere else empties its old place.

**Join round at the ends** joins the last world of a row or column back to the first, as world maps wrap round at their edges anyway. With it on, a row of two joins at both its ends.

**Where each world's edges lead** spells out, for each world, which world lies past each edge.

## In the game

World edges are usually open sea, so the ship or the airship is the way across. You arrive at the same row (or column) you left from, on foot, sailing or flying as you were. With the mini map on ([Settings](l2-settings), WORLD MAP), each world shows its own mini map and full map.

Which world the party is on is kept in event counter `0F`, so don't use that counter for anything else in your events once you have more worlds.

If another patch changed the game's world map code, worlds can't be added and the page says so.
