# Characters (Lufia II)

The Characters page holds the heroes: who they are when a new game starts, their stats and how those grow, the magic they know at the start, their element resistances, their battle colours, and the new game's party, gold and items. It is also where you add heroes 8 to 10, or turn one of the game's heroes into somebody new.

![The Characters page with Maxim selected](images/l2-characters.png)

## How the page works

The **Character list** on the left shows the game's 7 heroes (Maxim, Selan, Guy, Artea, Tia, Dekar, Lexis) and any heroes you have added. Pick one and the cards on the right show that hero.

Every change is written to the ROM as soon as you leave the box (or pick from a list). **Edit > Undo** takes it back. Both panels have a pop-out button, so you can put the list or the cards in a window of their own.

A hero's state on this page is set when a new game starts. When a hero joins the party later in the story, the game only adds them to the party; it does not set their level or gear again.

> Note: If another hack moved the game's hero tables, the page is shown read only, so it can't write over that hack's data.

## At the start

The **AT THE START** card sets the hero as a new game makes them:

- **Name (6 letters)**: up to 6 letters, digits, spaces, `-`, `.` and `'` (the game's font has no others here). Renaming a hero changes the name in the menus, in battles and in every list in Lufia Forge. See "Renaming a hero" below.
- **Level** and **EXP**: the level and the EXP the hero starts with. The line under the card tells you which EXP range that level covers. If the EXP you typed belongs to another level, it warns you, because the game would put the hero at that other level.
- **IP gauge (0-255)**: how full the IP gauge is at the start.

**STATS AT LEVEL 1** holds HP, MP, STR, AGL, INT, GUT and MGR at level 1. The game works out higher levels from these and the growth below.

**EQUIPMENT** has a list for each slot: **Weapon**, **Armor**, **Shield**, **Helmet**, **Ring**, **Jewel** and **Field tool**. Pick what the hero wears when a new game starts.

## Battle colours

**BATTLE COLOURS** picks the hero colour set the hero's battle and menu sprites use. The game has two sets: **Hero colours 1 (most heroes)** and **Hero colours 2 (Guy's)**. You can change the colours of a set, or add new sets, in [Graphics](l2-graphics) under **Hero battle sprites**.

> Note: A battle has room for only two hero colour sets at once. If a party has heroes with three different sets, the hero with the third set shows with the first set's colours. The menus always show every hero with their own set.

## Elements

The **ELEMENTS** card (game heroes only) holds the hero's own element percents: a plus number means the hero takes more damage from that element, a minus number less, `-100` none, and below `-100` it heals. Leave a box empty for 0. The items the hero wears add their own percents on top (set on the [Items](l2-items) page), and the STATUS screen in the game shows the total with Y.

If the ROM doesn't have Lufia Forge's element table yet, the card says so: the first change puts the table in.

## Starting magic

**STARTING MAGIC** lists every spell. Tick the ones the hero knows when the game starts; the count shows in the hint line. Any hero can start with any spell, but they still need the MP to cast it. Spells you already had keep their place in the hero's spell list, and newly ticked ones go at the end.

What a hero learns later on is set on the [Spells](l2-spells) page.

> Note: If another patch changed the game's new-game code, the starting magic can't be changed here and the card says so.

## Growth

The **GROWTH** card shows how the hero's stats rise per level.

1. Pick the stat to edit at **Show and edit**: HP, MP, STR, AGL, INT, GUT, MGR or EXP.
2. The chart shows all stats, with the picked one highlighted. Move the mouse over it to read values at a level.
3. Change the curve either by typing in the bands on the right, or by dragging a dot on the chart up or down. Each dot is the end of a band of levels.

The levels are split into bands of 8 (**Levels 2-8**, **Levels 9-16** and so on; the last band goes on to the highest level). For each band you type how much the stat grows per level. Dragging a dot sets the band before it so the line reaches that point, and adjusts the band after it so the next dot stays where it was.

- Most stats grow by the band's number plus 0 to 4 at random each level. The chart and the table leave the random part out.
- GUT grows by exactly the band's number.
- For EXP, the bands are "% more EXP each level": how much more EXP each level needs than the one before. **EXP curve start (20 in the game)** sets where the curve begins.

Under the chart, a table shows each stat and the EXP needed for the next level at levels 1, 5, 10, 20 and so on up to 99 (and up to 255 if the higher limits are on, see [Settings](l2-settings)).

## Ancient Cave bonuses

Entering the Ancient Cave puts everyone back to level 1 with no equipment and adds the numbers in **ANCIENT CAVE BONUSES** (HP, MP, STR, AGL, INT, GUT, MGR). **ATP (sets)** and **DFP (sets)** set the value when they are not 0, instead of adding.

## New game: party, gold and items

This card is the same for every hero, because it is the new game as a whole:

- **Gold**: the gold you start with.
- **Party 1.** to **Party 4.**: who is in the party at the start. Pick **(empty)** for a free place. The party is packed to the front, so a gap is closed up, and there is always at least one hero.
- **Items**: the items in the bag at the start, with a count (1 to 127) beside each. The list keeps its length: you can change what is in each line, but not add lines.

## Renaming a hero

1. Select the hero and type a new name in **Name (6 letters)**, then leave the box.
2. The name changes in the menus, battles and Lufia Forge at once (its own Undo step).
3. Lufia Forge then counts the lines of dialogue that still say the old name (the game types names into its text) and asks if they should change too. Yes changes them all; Edit > Undo takes it back.

If you said no, or want to change a name later, use **Change the name in the dialogue...** in the **MAKE A NEW HERO IN THIS PLACE** card. It opens a small window with **The dialogue says** and **Make it say**, and counts the lines as you type. It changes whole words only ("Tia" doesn't touch "Tiara"). Lines it couldn't change are listed so you can fix them on the [Text](l2-text) page.

![The Change a name in the dialogue window](images/l2-characters-dialogue.png)

## Make a new hero in this place

This card (game heroes only) turns the selected hero into someone else for the whole game. Give it a new name first (see above), then you can take over how another hero fights:

1. Pick the hero at **Take from**.
2. Tick what to take: **Stats**, **Growth and EXP**, **What they can equip**, **What magic they can learn**, and **Level, gear and magic at the start** (off at first).
3. Press **Take over**. The name and looks stay as they are.

The hint line tells you where the hero's looks are: **Graphics > Hero battle sprites** for battle and **Graphics > Map sprites** for the map. A hero joins with an event step "A hero joins the party". The game's own story still has the old hero's scenes, joins and leaves, so change those events to tell the new hero's story (see [Events](l2-events)).

## Add a hero (up to 10)

The game has 7 heroes; Lufia Forge can add 3 more (heroes 8, 9 and 10).

1. Type a **Name** (6 letters at most).
2. Pick **Start as a copy of**: the new hero starts as a copy of that hero (stats, growth, looks, animations, start record, what it can equip and learn). You change it after.
3. Press **Add the hero**. The new hero appears in the Character list.
4. Bring it into the game with an event step "A hero joins the party" naming it.

**Take the last new hero out...** removes the most recently added hero after asking. Event steps that named that hero would name nobody. Edit > Undo takes it back.

> Note: Adding the first new hero makes the cartridge RAM 32 KB, because the extra heroes are kept there. Old saves still load. If another patch or fan hack changed the game code the new heroes need, the card says so and the button stays greyed out.

### How a new hero works in the game

A new hero takes the place of a game hero who isn't with the party at that time (never Maxim's place). That hero comes back as they were when an event names them again. In the Ancient Cave, a new hero gets the bonuses of the hero whose place it has.

### New hero: looks and moves

When a new hero is selected, the **NEW HERO: LOOKS AND MOVES** card shows:

- **Battle and menu sprites**: use another hero's sprites, or **its own (imported)**. Picking its own makes a copy that appears in [Graphics](l2-graphics) under **Hero battle sprites** with the new hero's name, so you can import a picture over it.
- **Map sprite (number, Graphics > Map sprites)**: the map sprite number it walks with.
- **Battle and menu colours**: the hero colour set it shows with.
- **Swings, casts and EXP curve like**: the game hero whose attack and cast animations it uses. Its EXP curve is that hero's too, so the EXP band and **EXP curve start** can't be edited for a new hero.

A new hero can know up to 35 spells at the start; what it learns later is ticked on the [Spells](l2-spells) page. The **BATTLE COLOURS**, **ELEMENTS**, **ANCIENT CAVE BONUSES** and **MAKE A NEW HERO IN THIS PLACE** cards don't show for new heroes.

## Story characters

Story characters are map characters whose place the game remembers, such as Tia. They are not on this page: they are on the **Story characters** tab of the [Events](l2-events) page.
