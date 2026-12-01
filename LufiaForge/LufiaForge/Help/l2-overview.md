# Lufia II overview

When you open a Lufia II: Rise of the Sinistrals ROM (or a project made from one), the Lufia 1 editors are hidden and the Lufia II tab shows its own pages instead. The **Overview** page is the first one: it says which ROM you have and what the other pages do.

![The Overview page of a project made from the US ROM](images/l2-overview.png)

## What the Overview page shows

- The game, the ROM's size in KB and the title in its header.
- A short tour of the pages.
- **This project started from ...**: what Lufia Forge found the ROM to be, for example the clean US game, a hack it knows by name, or a changed ROM, and which parts were changed.
- If another hack moved tables that some pages edit, a line says so. Those pages stay read only, and a gold banner at the top of the Lufia II tab names the tables, so nothing that hack put in the game's old places gets written over.

## The pages

The list on the left is grouped:

- **World**: [Maps](l2-maps) (draw maps, exits, characters, treasure, puzzles, the world map and its battle zones), [Worlds](l2-worlds) (more world maps), [Text](l2-text) (the lines of the maps' scenes), [Events](l2-events), [Cutscenes](l2-cutscenes), [Game start](l2-game-start), [Treasure](l2-treasure), [Exits](l2-exits) and [Music](l2-music).
- **Battle**: [Monsters](l2-monsters), [Monster attacks](l2-monster-attacks), [Encounters](l2-encounters), [Items](l2-items), [Spells](l2-spells), [IP attacks](l2-ip-attacks), [Animations](l2-animations) and [Shops](l2-shops).
- **Heroes**: [Characters](l2-characters) and [Capsule monsters](l2-capsules).
- **Other**: [Graphics](l2-graphics), [Credits](l2-credits), [Randomizer](l2-randomizer) and [Settings](l2-settings).

## How changes are kept

Every change goes into the project's ROM: most pages write a change as soon as you make it, and **Edit > Undo** takes it back (see [Undo](undo)). **Save Project** keeps it (see [Projects](projects)).

A few pages hold their edits for a while: the Maps page keeps a map's edits until you pick another map or click Apply, and the Music page keeps edited notes until you pick another song. When you switch to another page, those edits are written first, and the page you switch to reads anything that changed meanwhile.

**Edit > Start from a Clean Slate** takes the story out of the game, so you can build your own (see [Clean slate](clean-slate)).

> Tip: To try your changes, see [Testing](testing). The Game start page and the Maps page's test start let a new game begin right where you are working.
