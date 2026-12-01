# Monster attacks (Lufia II)

The Monster attacks page lists every named attack the monsters use (the name the battle shows at the top of the screen, like a breath attack or a poison bite) and lets you change how each one works: who it hits, its damage, element, critical hits, animation, sound and extra effects. This page also explains the battle script window, which the Monsters, Items, Spells and IP attacks pages open to edit a script step by step.

![The Monster attacks page with the first attack selected](images/l2-monster-attacks.png)

## What a battle script is

In Lufia II a monster's behaviour is a small program called a battle script. Each monster has two: one for **its turn** (pick a target, then attack, cast a spell, call for help...) and one for **when it is hit** (resistances, counters). A named attack is a part of a turn script: a step that shows the name, plus the steps around it that set the target, the damage, the element and the effects.

Lufia Forge never changes the game's own script bytes. An edited script is saved in Lufia Forge's added space and the game runs that one instead, so you can always go back to the game's script.

## The attack list

The **Attack list** on the left shows each attack name by number. After the name:

- nothing: one monster uses it;
- a number in brackets, like `(3)`: that many monsters (or scripts) use it;
- **(not used)**: no monster uses it. You can still rename it.

Every change is written at once and **Edit > Undo** takes it back.

## ATTACK

- **Name (up to 26 letters; every monster that uses it shows it)**: renaming changes the name for every monster that uses this attack.
- **Give it a name of its own**: gives the monster shown (or every monster, with the box below ticked) a new name for this attack, starting as a copy of this name and its animation. The others keep the old one. The list then jumps to the new name so you can type over it. Up to 117 names can be added.
- **Monster**: whose attack the cards show and change. "(when it is hit)" means the attack is in its "when hit" script; "(#2)" means the second time the attack appears in the same script.
- **Change it for all N at once**: tick this to change every monster that uses the attack. Only the part you change is written; each monster keeps its other values.
- **Its whole battle script...**: opens the battle script window for that monster, for what this page doesn't show (when it uses the attack, counters, chances).
- **Back to the game's**: shown when the monster's script was edited. It puts back the game's own script for that monster, and every Lufia Forge change to it goes.

The gold line at the top of the cards tells you what the last change did ("Changed for ..."), or why it could not be made.

## HOW IT HITS

- **Who it goes to**: one random foe, all foes, itself, all of its own side, one of its own side, a random hero, or "the target picked before" (the script set it earlier, not here).
- **What it does**: one of the four below.
- **a normal attack under this name**: its ATP against the target's DFP, with this name shown.
- **its own damage (set below)**: damage with its own power.
- **only its effects (no damage)**: only the effects in the EFFECTS card happen.
- **only shows the name (nothing happens)**: the game's taunts and laughs.

With its own damage you also get:

- **Damage**: **physical** (the target's DFP blocks part) or **magic** (adds the monster's INT, the target's MGR blocks part). A third kind, "23: power only", is only offered for an attack that already has it; in a monster's attack it hits unpredictably.
- **Power**: 0 to 32767. The note under it gives the damage formula. Physical damage is about (power - DFP / 2) / 2, and a target in the back row or defending takes less. For reference, Gades's Destructo-wave is 350. Magic against several targets gives each a share.
- **Spread (of 256)**: up to this many 256ths more damage at random. The game's attacks all use 32 (about 12%); 0 always does the same.
- **Critical hits**: tick to give the attack critical hits, with a **Chance %** and **Damage (x/16)** (16 is normal, 24 is 1.5 times, 32 is double). A critical hit also goes through the target's DFP, so 100% and 16 make an attack that ignores DFP.

## ELEMENT

Tick the attack's elements. None ticked is neutral. "vs beasts", "vs aquatic", "vs plants" and "vs humanoids" belong to Lufia Forge's monster types.

## STRONG AGAINST

Tick the monster types (set on the [Monsters](l2-monsters) page, TYPE card) this attack does double damage to. It adds the type's element on top of the ones the attack has (Undead: light, Flying: thrown, Hard shell: blunt).

## LOOK AND SOUND

- **Animation**: the battle animation it plays. "the name's own animation" uses the one the attack name brings (the note under it says which). Below it a small preview plays the animation with the monster's own sprite, using the game's own code. The heroes and windows aren't drawn.
- **Sound**: a sound of its own, on top of the animation's (most of the game's attacks have none). **Listen** plays it as the game does; click again to stop.

New animations are made on the [Animations](l2-animations) page.

## EFFECTS

Each effect the attack has is a row: its kind, then its values (a status, a stat, a chance, an amount). Change a value in place, or click the x button on the right to take the effect out. Hover a row for what it does.

**+ Add an effect** opens a menu:

- **Cause a status** / **Cure a status**: the game's statuses (poison, silence, death, paralysis, confusion, sleep, bounce, mirror), with a chance. The target's own resistance can stop it.
- **Cause a new status** / **Cure a new status** / **Ward against a new status**: Lufia Forge's 16 new statuses (Zombie, Frozen, Burnt, Berserk...). A ward means its targets can't get it for the rest of the battle. The new battle code goes in with the first one.
- **Raise or lower a stat**: by a percentage, for the battle (minus lowers it).
- **Restore HP, MP or a stat**: by an amount (the Potion's is 30), with an "up to" random part for HP and MP.
- **Drain: the attacker gets what it takes**: the HP the targets lose goes to the attacker, as Absorb and Vampire do.
- **Back rows and defending don't cut it**: every target takes the full damage.
- **The target's MGR blocks it (not DFP)**.
- **Ignore the target's DFP**: turns on critical hits at 100% and x1.
- **Hide the damage number**, **Show a result message**, **Screen effect** (a number; which number does what isn't named yet, so try them in the game), **Wait** (frames, 60 a second).
- **Reflect magic back (Dark reflector)**: for a "when hit" script.
- **Eerie light**, **Lose the battle if it dies by this** (as the Master's fight).

> Tip: Statuses, stats and healing work with "its own damage" or "only its effects". Adding one to a normal attack makes it "only its effects", as the game's own attacks have them.

## ITS STEPS

The card at the end lists every step of the attack, as the script has it now. It is handy to check what a change did.

## The battle script window

The battle script window opens from **Its whole battle script...** here, from **Edit its turn (AI)...** and **Edit when hit...** on the Monsters page, from the **Edit** buttons on the Items page and from **Edit the effect** on the Spells and IP attacks pages. Its title says whose script it is and which one.

![The battle script window with a monster's turn script](images/l2-monster-attacks-window.png)

The line under the title says whether this is the game's own script or one edited in Lufia Forge. If the record had no script, the window starts from what the game does then: a plain attack for a monster's turn, a plain weapon attack for a weapon, or an empty script.

### The steps

The list on the left is the script, one step per line, in words. The script runs from the top each time. A monster's turn usually picks a target and an action, then **End**. "With a chance, go to" picks between actions.

The buttons under the list:

- **Add a ready-made action**: a menu of the usual shapes of a turn, added below the picked step: attack a random hero, cast a spell (at a random hero, on itself, on all heroes), a special attack with its own name, a draining attack, an attack that ignores DFP, an attack that always does the same, a status attack, raise or lower a stat, call for help, half the time attack and half the time a spell, taunt, defend, run away. **Sinistral attacks** adds Gades's, Amon's, Erim's or Daos's wave as their own scripts do it.
- **Add below** / **Add above**: a new **End** step; then pick its command on the right.
- **Copy**: a copy of the picked step below it.
- The up and down arrow buttons move the picked step.
- **Delete**: takes the step out. Steps that went to it go to the next step instead.
- **Undo** / **Redo** (Ctrl+Z, Ctrl+Y): take back changes to the steps while the window is open.

### The picked step

The card on the right shows the picked step:

- **Command**: the step's command, from a list grouped as Actions, Choices and jumps, Show and sound, Effects of a special attack, Numbers and others. Changing it keeps the step's place, and its values start at zero.
- The help under it says what the command does, and the fields below hold its values. Spells, monsters, items, stats, statuses and targets are picked by name; elements are tick boxes; a "go to" picks a step from the list.
- **name shown**: pick one of the game's attack names, or type your own and click **Use this name** (or press Enter). A name nothing else has becomes a new name, added when you save; other monsters can use it too.
- **shared script**: the game has shared scripts many monsters call. **Copy its steps in here, to change them** copies its steps into this script, so you can change them for this monster alone.
- **ANIMATION**: a small looping preview of the animation the step (or the script) plays.
- **BYTES**: the script's size and bytes, for reference.

### Saving

- **Save** writes the script to Lufia Forge's space and closes the window. It refuses (and says why at the bottom) when the script has no steps, when a "go to" has no step picked, when a step goes to itself (the battle would never end), or when the script never ends (it needs an **End** or **Quit** step).
- **Back to the game's script** drops Lufia Forge's script, so the game's own one runs again (or none, for a monster that had none).
- **Cancel** closes without changing anything.

Once saved, the whole change is one step for **Edit > Undo** in the main window.

> Tip: Test new attacks in a real battle (see [Testing](testing)). Put the monster in a story battle you can start early, from the [Encounters](l2-encounters) page.
