# Encounters (Lufia II)

The Encounters page decides which monsters the heroes fight and where: the random battles of the world map, the monsters that walk around in towns and dungeons, the monster groups those battles come from, and the story battles (boss fights) that events start.

![The Encounters page with world map zone 01 shown](images/l2-encounters.png)

## The game ideas

- A **monster group** is a list of up to 8 kinds of monster that can come in a battle together. The game has 192 groups (`00` to `BF`).
- A **battle zone** is a part of the world map. Each zone has up to 5 groups, each with a chance. When a random battle starts there, one of the zone's groups is picked by its chance.
- In **towns and dungeons** there are no random battles: the monsters walk on the map, and touching one starts a battle with its group.
- A **story battle** is a fixed fight with up to six monsters in set places, started by an event (the bosses, for example).

How often random battles come is the same everywhere; it is set on the [Settings](l2-settings) page.

## Layout

The page has three columns:

- On the left, three tabs: **World zones**, **Dungeons** and **All groups**.
- In the middle, the zone or the dungeon map you picked.
- On the right, the monster group you are editing, and under it the **STORY BATTLES** card.

The bar at the bottom shows what the last change did. Every change is written at once and **Edit > Undo** takes it back.

> Note: If another hack moved the game's monster groups, zones or map encounters, the page won't write them and the bottom bar says why.

## World zones

Pick a zone in the **World zones** list. Each line says how many groups it has, and "not on the map" if no part of the world map is painted with it.

The middle card shows:

- where the zone is: how many squares of the world map it covers and which places it is near, plus a small world map with the zone lit up and outlined in white;
- **BATTLES HERE**: one row per group in use. **Group** picks the monster group, **chance** is how likely it is against the zone's other groups (0 to 255; 0 = not used), and the text after it gives its share of the battles in percent. Small pictures show the group's monsters.

On each row, **Edit monsters** shows that group on the right, and the x button takes the group out of the zone (sets its chance to 0).

**+ Add a group to this zone** adds the group shown on the right, with a chance of 50. A zone has at most 5 groups.

Zone `00` has no battles: paint it where the party should walk in peace.

### Adding a zone

**+ New zone** adds a battle zone. The game has 17; the first new one moves the zone table to the added space, with room for up to 256.

1. Click **+ New zone**. The new zone is picked.
2. Pick a group on the right and click **+ Add a group to this zone**. Repeat for more groups and set their chances.
3. Paint the zone on the world map in [Maps](l2-maps) (World map, Battle zones).

## Dungeons

The **Dungeons** tab lists every map with walking monsters, with how many it has. Pick one and the middle card lists the map's monsters in the order the map places them (**Monster 1**, **Monster 2**...). For each, pick the **group** it fights; **Edit monsters** shows that group on the right.

> Note: Some maps share one list. The card says so ("Maps ... use the same list"), and a change there changes them too.

## The monster group

The right card shows the group picked in **All groups**, or the one a zone or map row sent there. Its title is the group number. Under it you can read where the group is fought (which zones, with their share, and which maps).

How a battle uses the group: it starts with the monster in place 1 or 2 (picked at random) and adds monsters of up to 2 more kinds from the list. How many come depends on the size of the party (1 or 2 for Maxim alone, up to about 7 for a full party).

For each place you see the monster's picture, a list to pick another monster (with pictures), its level, HP, EXP and gold, and a **Remove** button. To add a monster, pick it under **ADD A MONSTER** and click **+ Add**: it goes in the group's first empty place.

The rules the page keeps:

- A group holds at most 8 monsters, and needs at least one.
- If you remove the monster in place 1, the one in place 2 moves up (place 1 empty with place 2 filled would make it a fixed battle).
- **Fixed battles**: in a group whose place 1 is empty, the game takes the monster in place 2 and reads the other places as layout data, not monsters. The page shows a note and lets you change only place 2.

### Sprite room

All the kinds of monster in one battle share 64 squares of 16 x 16 pixels for their sprites (a sprite two kinds share counts once). The line above the places says how many squares the group's battles can need. If it is too many, the line turns red: in the game their pictures would come out wrong. Use smaller sprites or fewer big kinds together. In the **All groups** list, a group that is too big shows "(! N squares)".

## STORY BATTLES

Pick a battle in the list. It starts on battle `04`. Each line shows its monsters, and a warning mark if it has a problem.

- Event command `53 xx` ("Start a story battle" on the [Events](l2-events) and [Cutscenes](l2-cutscenes) pages) starts battle `xx`.
- Six rows, **Monster 1** to **Monster 6**: pick a monster ("-" for none) and its place on the screen, **x** and **y**. The game's own battles go from about 30 to 200 across and 0 to 72 down.
- If other battles use the same record, the card says so, and a change changes them too.

The note under the text checks the battle:

- At most **3 different kinds** of monster. On a 4th kind the game drops back to its title screen.
- Their sprites must fit the 64 squares, as for groups.

**+ New story battle** makes a copy of the battle shown with a new number and a record of its own; then change its monsters. The game has 39 (`00` to `26`); the first new one moves the story battles to space of their own, with room for 256.

> Tip: To try a monster quickly, make a story battle with it and start it from an early event. See [Testing](testing).
