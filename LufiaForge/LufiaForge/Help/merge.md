# Merging projects

**File > Merge Another Project Into This One...** takes the changes another project made into the project you have open. Use it when someone worked on a copy of your project (a friend writing cutscenes while you build maps), or when you kept two versions yourself and want the best of both. You see everything the other project changed, with the differences, and tick what goes in. The other project's file is only read, never changed.

## How to merge

1. Open the project you want to merge into, and save it.
2. Click **File > Merge Another Project Into This One...**.
3. Pick the other project's `.lfproj` file. You can also pick a ROM (`.sfc` or `.smc`): its changes are then counted from your project's starting ROM.
4. Lufia Forge compares the two. If the other project has nothing yours doesn't, it says so and stops.
5. The merge window opens. Look through the list, tick what should go in, untick what shouldn't.
6. Click **Merge**. A window lists what was done.
7. Play the merged scenes in BizHawk to check they run (see [Testing in the game](testing)), then **Save Project**.

The whole merge is one step: **Edit > Undo** takes it all back (map names you took stay).

> Note: both projects must be for the same game. Edits in your pages that can't be written stop the merge first, so nothing gets lost.

## The window

### The top

- The title says what goes into what: **Merge "theirs" into "yours"**.
- A line says where the changes are counted from (see "Counting from the shared version" below), with the buttons **Count from the version both were made from...** and **Count from the starting ROM**.
- Warnings, in orange, when something needs your attention (see the list below).
- A count of changes only the other project made, conflicts, how many are ticked, and how much is already the same in both.
- **Show only conflicts** hides the rest. **Tick all**, **Untick all** and **As suggested** set every tick at once. **As suggested** takes what only the other project changed and keeps your version of every conflict.

The warnings you can see:

- The two projects started from different ROMs, so where those ROMs differ the merge can't tell who changed what. Check the conflicts closely.
- The other project's ROM is bigger: yours grows to its size.
- Lufia II: the other project made new maps, which come along as they are.
- Lufia II: both projects made new maps, so the new map numbers clash. Only your new maps are kept as maps; make the other project's new maps again after the merge.

### The list

Each line is one thing the other project changed that yours doesn't have, with a tick box. Ticked means the other project's version goes in; unticked means yours stays. The line under it says which it is:

- Green, **Only the other project changed it: goes in**.
- Grey, **Only the other project changed it: left out**.
- Red, **Conflict: this project's version stays**. Both projects changed it, differently. Conflicts start unticked.
- Orange, **Conflict: the other project's version goes in**.

For Lufia II the list is grouped by map, and inside a map each event (one by one), the map's start-up script, each list of the map's info and the map's layout are separate items. So if you changed one event on a map and your friend changed another, both changes are kept. Then come **Music**, **Graphics and other packed files**, and **Other data** (code and tables, by area). For Lufia 1 the merge compares the ROM byte by byte, so the list is runs of bytes under **Other data**, by area.

### The differences

Click a line to see what differs on the right: why it is in the list, then your lines (red, `-`) against the other project's (green, `+`). Events show their steps, map info shows its records. For a run of bytes you see three rows each time: the starting ROM, your project and the other project, with `[xx]` marking the bytes the other project changed.

The expander under it shows the other project's change log since the two projects split.

### The bottom

- **Add the other project's change log lines to this one** keeps their log lines in yours, marked with the other project's name.
- **Use the other project's map and flag names where this project has none** takes the names they gave that you didn't. Names you already gave are never replaced.

## Counting from the shared version

Changes are compared three ways: the version they start from, your project and the other one. Counted from the starting ROM, anything both projects already had before they split (because one was copied from the other) looks like a change on both sides, so it shows as a conflict.

- When one project was made from the other (with **File > New Project From This One...**, say) and their change logs show it, Lufia Forge finds the shared version by itself, and the line at the top says so.
- Otherwise click **Count from the version both were made from...** and pick that project (or ROM). Far fewer things show as conflicts. **Count from the starting ROM** goes back.

> Tip: the easiest way to work together: make a copy with **File > New Project From This One...**, give the copy's `.lfproj` to your friend, and merge their file back when they are done.

## Limits and gotchas

- New data is put in the free space from a "next free byte" mark, so two projects that split often wrote their new data at the same place. Lufia II events, map info, layouts, music and graphics are merged by what is in them and written again in free room when needed, so this is handled. But other data (code, tables) that both projects put at the same place in the free space is a real conflict: whichever side you keep, the other side's change there is lost and has to be made again after the merge. **Merge** warns you before taking such a conflict.
- An event or file of the other project that can't be read isn't taken; its line says so.
- If your project changes while the merge window is open, nothing is merged: merge again.
- The merge is made on a copy and read back before it goes in, so a merge that fails changes nothing.
