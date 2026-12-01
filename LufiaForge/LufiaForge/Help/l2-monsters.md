# Monsters (Lufia II)

The Monsters page holds every monster the heroes can fight: its name, level, stats, battle picture, reward and drop, what it does on its turn and when it is hit, how much each element hurts it, its monster type and Lufia Forge's new statuses. You can also add brand new monsters here.

![The Monsters page with the first monster selected](images/l2-monsters.png)

## How the page works

The **Monster list** on the left shows each monster as its number (hex) and name. Type in the **Find** box above the list to jump to a name or number (Enter goes to the next match). Pick a monster and the cards on the right show it.

Every change is written to the ROM as soon as you leave the box or pick from a list, and **Edit > Undo** takes it back (see [Undo](undo)). Both panels have a pop-out button in their top right corner, so you can put the list or the cards in a window of their own.

The line at the top says how many monsters the ROM has. The US game has 224 (`00` to `DF`). A fan hack can have a longer table; then the line says how many entries are real monsters and how many are unused slots.

> Note: If another hack moved the game's monster table, the page is read only (a banner at the top of the Lufia II tab says why), so Lufia Forge can't write over that hack's data.

### Notes about a record in a hack

An orange line under the buttons warns you when the record shown is special:

- **An unused slot**: the hack points this id at a placeholder record that other ids share, so an edit changes them all.
- **Ids ... use the same record**: several monster numbers share one record, and an edit changes all of them.
- **The name can have up to ... letters**: in some hacks part of the name field holds battle script bytes, so the name box takes fewer letters.

## Adding a new monster

**Add a new monster** makes a copy of the monster shown: its record (name, stats, sprite and palette, drop, gold and EXP) and both of its battle scripts. The copy gets the next free id (`E0` in the US game, up to `FE`) and is named "New xx". The note next to the button tells you the id it will get and how much room is left.

1. Pick the monster that is closest to what you want.
2. Click **Add a new monster**. The list jumps to the copy.
3. Change its name, stats, sprite and scripts.
4. Put it in a monster group or a story battle on the [Encounters](l2-encounters) page, or the game will never use it.

In a fan hack whose monster bank is full, the first new monster moves the monsters to a bank of their own. Lufia Forge first shows you what moves and asks; making the room and adding the monster are one Undo step.

## MONSTER

- **Name**: the name shown in the battle's target box (up to 13 letters in the US game).
- **Level**: 0 to 255.

## BATTLE SPRITE

- **Sprite**: the picture the monster shows in battle. Each entry shows the sprite number, its size in pixels and the monsters that use it. The game has sprites `01` to `86`; new ones can be made on the [Graphics](l2-graphics) page (Monster battle sprites).
- **Palette**: which of the sprite's own colour sets it is shown with. Graphics can add more.

The picture on the right shows the monster with that sprite and palette, at double size. Under the lists you can read where the sprite is kept, how many palettes it has, and how it moves in battle (stands still, floats, shakes or twitches; that is set for the sprite on the Graphics page).

> Note: Sprites are shared. If other monsters use the same sprite, painting it on the Graphics page changes them all.

### Sprite room

All the kinds of monster in one battle share 64 squares of 16 x 16 pixels for their sprites. The last note in the card tells you how many squares this sprite takes and whether every monster group and story battle that has this monster still fits. If one is too big, the note turns red and lists those battles: their pictures would come out wrong in the game. Pick a smaller sprite, or change those battles on the [Encounters](l2-encounters) page.

## STATS

**HP**, **MP**, **ATP** (attack), **DFP** (defence), **AGL** (agility, who acts first), **INT** (magic power), **GUT** (guts) and **MGR** (magic defence). HP, MP, ATP and DFP take 0 to 65535; AGL, INT, GUT and MGR take 0 to 255. A number out of range is kept in range and the box shows what was written.

## REWARD

- **EXP** and **Gold**: what the party gets for beating it (0 to 65535).
- **Drops**: the item it can leave behind.
- **Drop chance (0-127)**: how likely the drop is.

A monster that drops nothing in the game can't be given a drop here (its record would have to grow), so these two boxes are greyed out for it.

## BATTLE AI

The card lists the monster's two battle scripts as text:

- **ITS TURN**: what it does when it acts. "No script: it just attacks" means the game gives it a plain attack.
- **WHEN HIT**: what runs when it is hit (resistances, counters and so on).

"(edited in Lufia Forge)" next to a title means that script is Lufia Forge's edited one; the game's own bytes are kept.

**Edit its turn (AI)...** and **Edit when hit...** open the battle script window, where you change the script step by step with spells, monsters and items picked by name. It works for monsters without a script too. See [Monster attacks](l2-monster-attacks) for how the window works, and that page for changing one named attack (its damage, element, effects) without opening the whole script.

## ELEMENTS

One box per element (fire, water, ice, thunder, earth, light, dark, blunt, thrown, plain, vs dragons and the other "vs" elements). Each is a percent of how much that element hurts the monster:

- `+22` takes 22% more, `-42` takes 42% less.
- `-100` takes nothing.
- `-200` heals it as much as it would have hurt.
- Empty means 0 (normal). The range is -200 to +900.

Several elements in one attack multiply (fire +50 and light +50 make x2.25). The percent changes the attack's power before DFP, as the game's own weaknesses do.

> Note: The game keeps its weaknesses inside each monster's "when hit" script. The first change here puts Lufia Forge's element table in the ROM and moves every monster's weaknesses into it. Until then the boxes show what the game's scripts do now.

## TYPE

Tick a type to give the monster a set of element percents (the ELEMENTS card shows them). Unticking sets them back to 0. Hover a type for what it does:

- **Dragon**: vs dragons +100% (Dragon tooth, Lizard blow and the dragon IP attacks).
- **Insect**: vs insects +100% (Insect crush).
- **Undead**: light +100%, healing hurts it and instant death can't work on it.
- **Flying**: thrown weapons +100% and earth -100%.
- **Hard shell**: blunt weapons (maces, rods) +100%.
- **Golem**: every element does half damage.
- **Shadow**: plain attacks (no element) do half damage.
- **Beast**, **Aquatic**, **Plant**, **Humanoid**: Lufia Forge's own types, each with its own "vs" element.

A weapon, spell or monster attack that is strong against a type is set on the [Items](l2-items), [Spells](l2-spells) and [Monster attacks](l2-monster-attacks) pages (**STRONG AGAINST**).

## NEW STATUSES

Lufia Forge adds 16 new statuses to the game (Zombie, Frozen, Decay, Burnt, Berserk, Spooked, Amnesia, Piety, Regen, Doom, Blind, Stone, Bleed, Curse, Stop and Mana leak). Hover a status name for what it does. For a monster the card has two columns:

- **Resists**: its chance of getting the status drops by this percent (100 = immune). This is a step in its "when hit" script.
- **From the start**: it has the status from the moment it is in a battle (Zombie makes an undead monster).

The first row, **Every status**, sets all 16 at once (resist it 100 to be immune to every one). The new battle code goes into the game with the first status you set here.

## BOUNCE AND FOCUS

Bounce sends physical attacks (plain attacks too) back at the attacker, as Mirror does with magic. It lasts until it is cured or the battle ends. The game never gives Bounce out on its own.

- **Starts every battle with Bounce**: physical hits on this monster come back at whoever hit it.

A monster's attack can also cause or cure Bounce (on the [Monster attacks](l2-monster-attacks) page). Like the new statuses, this is new battle code that goes in with the first change.

## Tips

- After you rename a monster or change its sprite or palette, the Encounters page shows the new name and picture straight away.
- Try your monster in a real fight with [Testing](testing): put it in a group near the start of the game, or in a story battle.
