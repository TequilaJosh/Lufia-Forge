# Spells (Lufia II)

The Spells page holds the heroes' magic: each spell's name, MP cost, shop price, where it can be cast, who it targets, who can learn it, its battle animation, its effect and its description. You can also add new spells.

![The Spells page with the first spell selected](images/l2-spells.png)

## How the page works

The **Spell list** on the left shows each spell by number (hex) and name; spells you added say "(new)". Type in the **Find** box to jump to one. The line at the top says how many spells the ROM has: the game has 40 and can have up to 255.

Every change is written to the ROM at once, and **Edit > Undo** takes it back.

> Note: If another hack moved the game's spell table, the page is read only.

## Adding a new spell

**Add a new spell** makes a copy of the spell shown (its numbers, effect, animation and description) with a number of its own, named "New nn". Then change what you like.

A new spell does nothing until heroes can get it. They learn spells from a shop ([Shops](l2-shops) page, Spells list), from their starting spells ([Characters](l2-characters) page) or from an event. Also tick who can learn it under **LEARNED BY**.

## SPELL

- **Name**: up to 8 letters.
- **MP**: what it costs to cast.
- **Price**: what a spell shop charges.
- **Usable in the menu** and **Usable in battle**: where it can be cast.
- **Who it targets**: **One enemy**, **One enemy, or all of them with L or R**, **One ally**, **One ally, or all of them with L or R**, or **Nobody to pick (the effect chooses)**.

## LEARNED BY

Tick the heroes who can learn it, including heroes added on the [Characters](l2-characters) page.

## ANIMATION

The battle animation it shows, from the list of animations (each named by the spells, IP attacks and items that use it). A monster casting the spell shows the same animation, aimed at the heroes.

If the spell's effect starts an animation of its own (a "Battle animation" step), the note says so: that one plays instead of the animation picked here.

The first time you change a spell's animation, Lufia Forge moves the spells to make room for it. New animations are made, painted and previewed on the [Animations](l2-animations) page.

## EFFECT

The spell's effect script as text: damage, element, statuses, healing, stat changes and so on. "(edited in Lufia Forge)" means it is Lufia Forge's edited script.

**Edit the effect** opens the battle script window to change it step by step. See [Monster attacks](l2-monster-attacks) for how the window works.

## DESCRIPTION

The text the game shows for the spell with the X button (for example in a shop). Press Enter for a new line; it is written when you leave the box. The note says how much of the room for descriptions is used.

## STRONG AGAINST

Tick a monster type (Dragon, Insect, Undead, Flying, Hard shell, Beast, Aquatic, Plant, Humanoid) to make the spell do double damage to monsters of that type (set on the [Monsters](l2-monsters) page). It adds the type's element to the spell's attack, on top of any it has. Undead adds light.

## NEW STATUSES

Lufia Forge's 16 new statuses, in three columns:

- **Causes**: the chance in percent the spell gives the status to its targets.
- **Cures**: the chance it cures it.
- **Wards**: a tick; its targets can't get the status for the rest of the battle.

The **Every status** row (cure and ward columns) sets all 16 at once. The new battle code goes into the game with the first one you set. Hover a status for what it does.

## Common jobs

### Make a stronger copy of a spell

1. Pick the spell (for example Fireball).
2. Click **Add a new spell**.
3. Rename it, raise its **MP**, and click **Edit the effect** to raise its damage.
4. Tick who learns it under **LEARNED BY**, and put it in a spell shop on the [Shops](l2-shops) page.
