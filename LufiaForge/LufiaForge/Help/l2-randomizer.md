# Randomizer (Lufia II)

The Randomizer page shuffles the game up, starting from your project as it is now. You can write a new randomized ROM and leave the project alone, or randomize the project itself and keep building on it. The ideas come from abyssonym's Terror Wave randomizer and from Beyond Chaos (the Final Fantasy VI randomizer); the code is Lufia Forge's own.

![The Randomizer page](images/l2-randomizer.png)

Whatever your project added (new monsters, the new statuses, more world maps, new maps) gets randomized too. Keys, dragon eggs and the field tools stay where the story needs them.

## Seed and randomness

- **SEED**: the same seed with the same settings always makes the same game, so you can share the seed and settings and someone else gets the same game from the same project. **New seed** picks a new one.
- **RANDOMNESS**: how far stats, prices and items move from the game's own, from "hardly changed" to "wild" (about 0.5 is Terror Wave's usual). Bosses move half as far.

## Make it

- **Make a ROM** writes a new ROM next to the project, named with the project and the seed, plus a spoiler list (where everything went) beside it. The project stays as it is.
- **Randomize the project...** changes the project itself, after asking. Use it to keep building on the randomized game. Edit > Undo takes it all back in one step. A spoiler list is written next to the project too.

The spoiler list reads like a guide: the seed and settings at the top, a numbered list of sections, then each section under a banner: an overview of what changed, the heroes, the open world (each guardian with its battle, what it gives and frees and what you need to reach it), spells, gear, treasure by place, monster chests, shops by town with prices, a stat box for every monster (what it drops, where it is met, what it looks like now), the music, hints by town and the hint shop.

Both write any edits you have not written yet first. After a run, the card shows a summary of what changed, and a list of anything that was left as it was.

> Tip: Try **Make a ROM** first. It never changes your project, so you can play a few seeds before deciding.

## What to randomize

- **Monsters (stats, EXP, gold, what they drop)**
- **Items and equipment (worth, stats, who wears what)**
- **Equipment slots (armor may become a helmet...)**: armor, shields, helmets, rings and jewels sometimes go in another slot (weapons stay weapons). The menu's Strongest still fills only weapon, armor, shield and helmet, as in the game.
- **Spells (who learns them, MP, price)**
- **Treasure (what each chest holds)**
- **Shops (what they sell)**
- **Capsule monsters (stats)**
- **Heroes (stats, growth, starting equipment)**
- **Monsters on the maps (who you meet where)**
- **How they walk**: how field monsters move: as the game has it, shuffled, they all run at you, they jump out in front of you, or they all run away. Bosses standing in their rooms stay put.
- **Dungeon doors on the world map (where each leads)**: each cave, tower and shrine door on the world map leads into another dungeon, and that dungeon's way out comes back to the door you took. Towns stay where they are. A dungeon may need a field tool you don't have yet.
- **The new statuses, handed out at random**: monsters attack with and resist the 16 new statuses, weapons cause them and armor resists them. If the project doesn't have the new statuses yet, the randomizer puts them into the made ROM (the project only gets them from Randomize the project). The box is greyed out if another patch changed the battle code they need.
- **Start with the airship (by Elcid)**
- **Add the mini map and full-screen world map**: Start shows or hides a mini map on the world map, Select opens a full map with the party and the towns' names. If the project already has the mini map, it always comes along. See [Settings](l2-settings).

The randomized game starts like the game: the opening and the title screen, with **New game** and **Continue**. If the project had a test start (Test in the game), the randomized ROM moves it to **New game**.

Whatever you tick, the heroes always join in a random order: the game starts with whoever got Maxim's place, and each hero joins where another would, at that place's level. The texts still say the old names. The spoiler list says who is where.

## Extras

- **IP attacks move to other gear**: gear trades IP attacks with gear of about the same worth, and IP costs move a little. The Dual Blade keeps its own.
- **Armor and jewelry that cast spells**: some armor, shields, helmets, rings and jewels can be used in battle to cast an attack spell (pricier gear, stronger spells), and may break when used.
- **Monsters cast other spells**: each spell a monster casts becomes another of the same kind and about the same strength.
- **Some chests hold monsters**: some dungeon chests start a battle against two to four of that dungeon's monsters, then give their item. More of them with more randomness.
- **Monsters look like other monsters**: battle sprites trade places among sprites of exactly the same size, so every battle still fits. Names, stats and map looks stay.
- **Monsters get pictures from other games**: every monster's battle sprite becomes a random picture from the Sprites folder that comes with Lufia Forge (over 13,000 monsters from other games). A picture is never bigger than the monster's own, so every battle still fits. Each monster gets a picture of its own (a boss met twice keeps one), and no picture is used twice: the first 121 go into new sprite numbers, the rest into the game's own numbers once no monster shows them. Monsters that shared a sprite now load one each, so every battle is checked and a monster gets a smaller picture when a battle would run out of sprite room. Names, stats and map looks stay. This wins over **Monsters look like other monsters**.
- **A ? on gear that changed a lot**: weapons and armor whose stats, slot or IP attack changed a lot get a `?` at the end of their name.
- **A bingo card beside the ROM**: a 5 x 5 card of things to do, written as a text file next to the ROM. The game doesn't know about it.
- **Music**: as the game has it, swapped within their kind (towns with towns, dungeons with dungeons, battle themes with battle themes), all mixed up, or **Songs from other games**. The opening, the ending and the jingles stay.
  **Songs from other games** puts a different random song from the Music folder that comes with Lufia Forge (637 fan arrangements of other games' music, the kind the Final Fantasy VI randomizers use) in every one of those songs. They play with Lufia II's own instruments, picked by the name each song gives its instruments, so they sound like Lufia II covers. Before a song goes in it is played through on the game's own sound driver: one that would stop the music is rebuilt to repeat from its start, or left out for another. The spoiler list names each song, its game and who arranged it. No song is used twice. The victory fanfare gets the start of a song from the folder (as many bars as fit the game's own fanfare's room). When one of these songs starts in a town or a dungeon, its name and game show at the top of the screen for 3 seconds (not on the world map, which has no text layer, and not in battles; the same song coming back after a battle doesn't show again). Every channel of a song repeats in step with the others, so a song never drifts apart into what sounds like two songs at once.
- **Hero looks**: on the map the heroes wear each other's looks, or all look like one hero. Battles show them as usual.

The spoiler list says what each extra did.

## Open world

Tick **Open world** for a game without the story: a new game (from the title screen's New game, also after a game over) starts in Elcid with the story over up to the Shrine of Daos, as a random hero on their own, with the airship by the town. Guardians stand where the story's bosses were. Six of them free a hero who joins the party (Maxim is one of them, and he joins for the ending); the rest give keys, field tools or items. Only the leader walks on the map. With a full party you pick who leaves, or the freed hero waits there. Once every guardian is beaten, Iris in Elcid opens the way to the Shrine of Daos and the game's own ending.

> Note: Leave Open world off for a project with its own story.

The open world options:

- **Keys and field tools are guardian rewards**: you start with what one of the first dungeons needs, and the guardians hand out the other tools and keys in an order the game can always be finished in. Off: every key and tool from the start.
- **Capsule monsters are guardian rewards**: seven guardians each hold one capsule monster, and their own spots stay empty.
- **Townspeople give hints**: townspeople who only chat say where a key, tool, hero or capsule monster is. Most hints are vague (the guardian that holds it, a monster that lives there, what the place looks like, how strong its monsters are); now and then one names the place.
- **A hint shop in Elcid (a Dragon egg a hint)**: a seller beside Iris trades a plain hint for each Dragon egg: keys and tools first, then heroes, then capsule monsters. They also go over the hints already bought.
- **Any boss in any room (unbalanced)**: guardians go anywhere, not to a room of about their strength. Best with the next box on.
- **Scale guardians to their dungeon**: a guardian's stats (and EXP and gold) follow the strength of its room. A boss also met elsewhere stays as it is.
- **The Sinistrals in a random order**: the four Sinistrals come in any order in the Shrine of Daos.
- **A random party for the last battle**: four of the seven heroes, picked at random, fight the last battle. Heroes who didn't travel with you are as strong as when they were freed.
- **Last battle music**: the Sinistrals' theme (the game's), the last battle theme, or the boss theme.

## Cheats

- **Every monster dies in one hit**
- **No battles on the world map**: walking and sailing are calm; dungeons keep their monsters.
- **EXP** and **Gold**: x1 to x4.
