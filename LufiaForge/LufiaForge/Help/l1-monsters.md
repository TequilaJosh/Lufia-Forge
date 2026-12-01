# Monsters

The Monsters page edits every monster: its name, stats, rewards, type, weaknesses, battle picture and AI script (what it does each turn). You can also make new monsters and give a monster a picture of its own.

![The Monsters page with monster 00 selected](images/l1-monsters.png)

## How the page is laid out

- The **Monster list** on the left has every monster by number. Use the find box to jump to one.
- The cards on the right show the selected monster: **STATS**, **REWARDS**, **TYPE & GRAPHICS**, **BATTLE PICTURE**, **AI SCRIPT (WHAT IT DOES EACH TURN)** and **GIVE SPELLS**.
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page.

Which monsters you meet where is set on the [Encounters](l1-encounters) page.

## Stats

- **Name**: up to 10 letters. Use `@` for a space between words.
- **HP**, **ATP**, **DFP**: 0-65535.
- **Magic defense**, **AGL (speed)**, **MGR**: 0-255.
- **MP**: spells cost the monster MP; without enough it attacks instead.

**Randomize stats** rolls HP, ATP, DFP, AGL and MGR to a random value between 50% and 150% of the values in the project. Each click rolls again from the project's values (it doesn't pile up); the rolled values are written like any other edit.

## Rewards

**EXP**, **Gold** (0-65535 each), **Item dropped** and **Drop rate (0-255)**. The chance per battle shows next to the rate (255 is 100%).

## Type & graphics

- **Type**: Normal, Flying, Ghost, Undead, Sea, Dragon (and two unknown ones).
- **Boss: stays on screen when defeated**: for the Sinistrals and story bosses. When beaten the monster doesn't fade out and the defeat sound isn't played. Leave it off for normal monsters, or they stay on screen after dying.
- **Doesn't shake when hit**: for big monsters and bosses. The picture stays still instead of jittering when hit or defeated.
- **Weapon weakness** and the percent next to it: attacks with a weapon of that element do that much damage (100 = normal, 150 = 1.5 times).
- **Graphic #**: which battle picture it uses. **Palette**: which of the picture's two palettes (`1` is the recoloured twin, for example Red Wolf).
- **SPELL DAMAGE BY ELEMENT (%)**: how much damage the monster takes from spells of each element: 100 = normal, 200 = weak (double), 50 = resists. Light and Dark are elements the game never used; spells of those elements work like the others.
- **Unknown bytes +11 +29 (hex)**: two bytes nobody knows the meaning of yet, shown raw. Keep them 2 hex bytes.

## Battle picture

The card shows the picture the monster uses, its size and palette, and which other monsters share it.

1. Click **Export picture...** to save it as an indexed 16-colour PNG.
2. Draw over it and keep it indexed: its palette becomes the monster's colours.
3. Click **Import picture...**. Width and height must be multiples of 16 pixels, up to 128 x 112. Transparent pixels are see-through.

A full-colour picture is matched to the monster's palette. When it has up to 15 colours that aren't all in the palette, Lufia Forge asks: **Yes** makes the palette from the picture's colours, **No** uses the nearest colours of the current palette.

The import is written into the project right away. If the new picture doesn't fit in its old space, Lufia Forge asks to expand the ROM to 2 MB.

> Note: Monsters that share the picture change with it. If a recoloured twin uses the same picture with the other palette, Lufia Forge warns that it will show the new picture in its own colours. To change only this monster, click **New picture for this monster** first: it gets a copy of its picture with a new graphic number.

> Tip: When the picture changes size, check the battle in an emulator: a big picture can overlap the other monsters.

The Sinistrals' pictures (graphics `60`-`64`) have colours 1-3 animated by the game itself in battle, whatever the palette says.

## AI script

Every turn the monster starts at step 1 and works down its script until a step chooses what it does: attack, a spell, an item, a special attack, guard, run away.

The card shows:

- **Edit AI script...**, which opens the AI script window (below).
- A spell list for every "cast a spell" step, so you can swap a spell quickly.
- The script in plain words, one numbered step per line.
- **Script bytes (hex)** for those who edit bytes: change them in place, the length can't change. The byte guide under it lists every command.

A monster with no script just attacks.

### The AI script window

Click **Edit AI script...** to open it (the monster's other edits are written first).

- The left side lists the steps. **+ Add step** adds one after the selected step, **Delete** removes it, and the up and down arrow buttons move it.
- The right side edits the selected step: pick a **Command** and fill in its values. Commands that jump ("Go to", "If ... go to") get a list of the steps to go to. A hint under them explains the command.
- The line at the bottom says how many steps and bytes the script has and where it will go.
- **Use this script** writes it; **Cancel** leaves the old one.

The commands come in kinds:

- **Do**: attack, cast a spell (if it has the MP; otherwise it carries on with the next step), use an item, special attack, guard, run away, call for help, bonus damage this turn, several actions this turn.
- **Target**: the party member with the lowest or highest HP (or any other value), a party member the game's way, itself, a random monster on its side.
- **If ... go to**: a random chance, its own HP or MP above a share of its max, a party member's HP below a share, from turn N on, every N turns, it's the only monster left, N or fewer party members standing, a switch is on, a party member check (level, HP, MP, status), a number compares.
- **Phase** and **Numbers**: each monster has 8 switches and 4 numbers (0-255), all off or 0 when the battle starts. Use them for boss phases and counters.
- **Go to**, **End of the script**, and **Other** (battle message, silent next action, set its HP or MP).

> Note: Many commands (turn counts, party HP checks, switches, numbers and others) are Lufia Forge's own, from Ok Impala's AI extensions. When a script uses them, Lufia Forge's new AI commands are added to the ROM with it.

A script can be up to 510 bytes. It stays in its old place if it fits there, otherwise it goes in the free space for monster scripts in bank 0, and when that is full in Lufia Forge's script space in the ROM's added space. If the last step could carry on past the end, the window tells you to add **End of the script** (or an attack) after it.

![The AI script window, with a monster's steps on the left and the selected step on the right](images/l1-monsters-ai.png)

## Give spells

A quick way to make a monster a spell caster without the AI script window:

1. Each row is a share of turns and a spell: "25 % of turns: Spark". **+ Spell** adds a row (up to 8), **- Spell** removes the last one. The rows start with the spells the monster already casts.
2. Keep the shares at 100% or less in total; the rest of the turns it attacks.
3. Click **Write new AI script**.

This replaces the monster's old script (calling for help, special attacks and so on). If the monster had no MP, it gets 40, since a caster needs MP.

## Making a new monster

1. Pick a monster close to what you want.
2. Click **New monster (copy of this one)** and say OK.
3. The new monster gets this one's name, stats, picture, drops and its own copy of the AI script, and is selected.
4. Rename it, change it, give it its own picture (**New picture for this monster**), and put it in encounters on the [Encounters](l1-encounters) page.

The line under the button says how many more monsters there is room for (up to 255 in all).
