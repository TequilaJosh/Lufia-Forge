# Encounters

The Encounters page decides which monsters you fight where: the battle groups and their subgroups, the scripted boss formations, which group each town or dungeon uses, the battle zones of the world map, and visible monsters that walk around on a map instead of random battles.

![The Encounters page with group 01 selected](images/l1-encounters.png)

## How battles are picked

- A **group** is the set of monsters you can meet in one area. A map (or a zone of the world map) names one group.
- A group is a list of **subgroups**. Each random battle picks one entry of the list at random. A subgroup listed twice is twice as likely.
- A **subgroup** has 4 monster slots: the monsters of that battle. `FF (none)` is an empty slot, and every subgroup needs at least one monster (the game hangs looking for one otherwise).
- A subgroup is shared by every group that lists it, so changing its monsters changes them in all those groups.
- **Boss formations** (`E6`-`FA`) are the scripted battles that event command `1F` (Start a battle) starts.

How often random battles happen is set on the [Settings & patches](l1-settings) page.

## How the page is laid out

- **BATTLE GROUPS** on the left: every group, with the places that use it, then the boss formations. Under it, **New group** and **Delete group**.
- The middle has three pages: **Monsters**, **World map** and **Visible monsters**.
- **GROUP OF EACH MAP** on the right (hidden on the Visible monsters page).
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page.

## Monsters page

For a group, the **SUBGROUPS THIS GROUP CAN ROLL** card shows how many bytes the group lists use and how many are free (each extra entry takes 1 byte, a new group 4). Below it, one card per subgroup in the group:

- The card's title is the subgroup number, then its chance ("Listed 2 times of 5: 40% of this group's battles") and which other groups share it.
- Four lists pick its monsters.
- **More likely** lists it once more in this group; **Less likely** lists it once less; **Remove** takes it out of this group (other groups keep it; if none lists it, its slot becomes free).

To add subgroups:

- Pick one in the list (every subgroup with its monsters; `free` means no group lists it) and click **Add this subgroup**.
- Or click **New subgroup**: it uses a free slot and starts with a copy of the first subgroup's monsters. Then pick its monsters.

**Advanced: the list as numbers** shows the group's list as hex numbers, for example `04 05 05` (05 twice as likely). You can type it there too.

For a boss formation the page shows its 4 monster slots and nothing else.

### More subgroups

The game has a fixed number of subgroups. The line at the bottom of the card says how many are in use. **Allow more subgroups...** (shown when the patch can go in) changes a small piece of the battle code so it reads up to 255 subgroups from a bigger table, and frees the old table's space for longer group lists. It needs the 2 MB expanded ROM; Lufia Forge asks first.

### New and deleted groups

- **New group** adds a group at the end of the list, starting with one subgroup. Give it subgroups, then paint it on the world map or give it to a map. There can be up to `E5` groups, as long as the group lists have room.
- **Delete group** deletes only the last group, and only when no map or world map zone uses it. Deleting another would renumber the groups after it, which maps and zones point at by number.

## Group of each map

Towns, caves and towers pick their group in their setup script (command `0D`). This list has every such map with the group number it uses; type another number (hex) to change it. Maps not listed have no random battles.

A note under a map's name says `(only in some story states)` when the script sets the group only sometimes, and `(visible monsters instead)` when the map has visible monsters.

> Note: If a map's setup script changed since the list was read (another page changed it), the page refuses to write that map's group and asks you to open the tab again.

## World map page

The world map has no group in a script: it is cut into zones of 4 x 4 tiles, and each zone names a group (or none: no battles there).

- The tool list picks what a click does: **Pick** (click a zone to open its group), **Paint with the selected group**, **Fill an area with the selected group**, or **Rectangle: drag to cover an area**.
- **Brush** sets the paint brush size in zones.
- **Paint 'no battles'** paints or fills zones with no random battles.
- **Colour every group** colours all groups; off, only the selected group shows, in yellow.
- **Undo**, **Redo** (Ctrl+Z / Ctrl+Y) step through your strokes; **Revert** puts the zones back as the project has them.
- The line above the map tells you the zone under the mouse and its group's monsters.

To paint a group: select it in **BATTLE GROUPS** first (boss formations can't be painted), pick a tool and paint. Changes go into the project by themselves.

> Tip: "No battles" land joins up across the whole map, so Fill on it can cover far more than you meant (Lufia Forge asks before a big fill). To put a group where another was, use Rectangle or Paint.

![The World map page of the Encounters tab, with the selected group's zones in yellow](images/l1-encounters-world.png)

## Visible monsters page

Instead of random battles, a map can have monsters you can see, as in Lufia II: they move when the party moves, and a fight starts when one reaches the party. A map with visible monsters has no random battles.

- **Map** picks the map; each entry says what it has now (monsters, random battles with a group, or no battles).
- **MONSTERS ON THIS MAP** lists them. **Place** puts the chosen number of monsters (up to 12) on open floor, spread out and away from doors and arrival points, with the settings below; each click picks new places. **Take off** removes the picked one; **Remove all** takes them all off and the map's random battles come back.
- **THE PICKED MONSTER (AND NEW ONES)** sets: **Fights group** (hex; **New group** adds one for it), **Roams** (anywhere, or up to 4, 8 or 12 tiles from its start), **Comes after the party**, **Path** (no path, round and round, there and back, or once) with **Clear**, and its **Sprite**. The sprite list has the game's sprites, then Lufia II's monsters (added to the ROM when first used).
- **Use for the picked one** gives the picked monster these settings; **Use for all** gives them to every monster on the map (each keeps its own path).

On the map picture, **Click to add** picks what a click does:

- **Monsters**: click open floor (the dotted tiles) to put a monster there, click a monster to pick it, right-click to take it off.
- **Path points**: click to add a point to the picked monster's path (up to 32), right-click to take its last point off.
- **Switch tiles**: a one-tile step-on area. The party or a monster walking onto it sets it off once a visit. Pick what it does: an event of its own (write it on the [Events](l1-events) page) or opening one of the map's doors for good.

> Note: Visible monsters are characters of the map. If a cutscene on that map brings in characters of its own, try it in the game: the info line tells you which character numbers the monsters use.

![The Visible monsters page of the Encounters tab](images/l1-encounters-visible.png)
