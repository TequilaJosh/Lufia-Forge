# Capsule monsters (Lufia II)

The Capsule monsters page edits the 7 capsule monsters in each of their 5 forms: names, type, attack names, level 1 stats, growth, AI, and how feeding works (points, prices, the items they ask for and the fruits).

![The Capsule monsters page with the first form of the first capsule monster selected](images/l2-capsules.png)

## The game idea

Each capsule monster has 5 forms. Feeding it items with **Capsule > Feed** in the game fills a meter; when the meter is full, the monster moves up a form. The 5th form comes from a certain fruit instead. So there are 35 records in all, one for each monster and form.

## How the page works

The **Capsule monster list** shows every form as the monster's name, the form number and the form's name. Pick one and the cards on the right show it.

Every change is written to the ROM as soon as you leave the box (or pick from a list). **Edit > Undo** takes it back.

## Capsule monster

- **Its name (5 letters, all forms)**: the monster's own name. It is the same for all 5 forms, so changing it here changes it everywhere.
- **Form name (12 letters)**: the name of this form only.
- **Type**: Neutral, Light, Wind, Water, Dark, Soil or Fire.

Under the boxes is the form's picture. To paint it, go to [Graphics](l2-graphics) under **Capsule monsters**.

## Attacks

**Attack 1** to **Attack 3** are the attack names shown on the monster's status page. **Learned 1** to **Learned 3** are the names that replace the attack in the same slot once the monster learns it in battle. These lists are only the names: what the attacks do is set in the AI (see below).

## Level 1 stats

HP, ATP, DFP, STR, AGL, INT, GUT and MGR at level 1, from 0 to 255. ATP and DFP don't grow with levels.

## Growth

Capsule monster growth works with shared curves. Each stat (HP, STR, AGL, INT, GUT and MGR) of a form names one of the game's curves, and many forms use the same curve.

1. Pick a stat at **Show and edit**. The chart shows every stat, with the picked one highlighted; hover to read the values at a level.
2. **Curve** shows which curve this stat uses. Each entry describes the curve (its growth early, mid and late) and how many stats use it. Pick another curve to give this stat a different growth.
3. The bands below are the curve itself, as growth per level in 7 bands of 16 levels (**Levels 2-16**, **Levels 17-32** and so on to 99). Type in a band, or drag a dot on the chart up or down.

A form doesn't get all of a band's growth. It grows fully in the bands below its form number x 16 levels, by half in the next band, and by a quarter after that. The text beside each band says how much this form gets.

> Note: Changing a band changes the curve, so every form that uses the same curve changes with it. The note above the bands lists who shares it. To change only this form, pick another curve for it first.

The table under the chart shows the stats at levels 1, 10, 20 and so on to 99. The game adds equipment-like bonuses on top of ATP and DFP.

## Feeding (all capsule monsters)

This card is the same for every monster, because the game uses one set of feeding rules. In the game:

- The meter is full at 32 points. Then the monster moves up a form.
- Only a monster's highest form, up to form 3, can be fed for points.
- An item counts by its price: its tier is the first price tier whose price it is at or under.
- Each monster has a pickiness (a tier). It eats an item whose tier is at least its pickiness, and the pickiness then becomes that item's tier. It refuses a cheaper item: the item is used up and the pickiness drops by one.

The settings you can change:

- **Points an eaten item gives**: a row for each of forms 1 to 3, with a box for each group of 4 price tiers (the header shows the tiers and their gold range). Points can be 0 to 32.
- **Pickiness it starts at**: the tier (0 to 15) a monster gets when it reaches that form, and after eating its own fruit.
- **The item it asks for gives**: the monster asks for one item at a time; feeding it that item multiplies the points by x1 to x4 (x3 in the game). Then it asks for another.
- **Lowest price that counts (G)**: an item under this price is always refused.
- **Its own fruit gives (points)** and **The Magic fruit gives (points)**.
- **Most points one feeding gives**: 16 in the game, so an asked-for item worth 8 gives 16, not 24. The meter fills while sparkles fall, and 16 is all the sparkles the game has room for, so this can only be lowered (1 to 16).
- **The Magic fruit is**: the item that gives every monster the Magic fruit's points.
- **Price tiers (gold)**: the top price of tiers 0 to 14. Tier 15 is anything above tier 14's price. Keep them rising.

> Note: If another hack changed the game's feeding code, the orange note says so and the feeding cards are shown but can't be edited.

## Items they ask for

In the capsule menu, the game shows the item a monster wants, drawn at random from the list for its pickiness tier. In the game all 7 monsters share these 16 lists.

1. Pick whose lists to edit at the top: **All capsules (the game's lists)**, or one monster.
2. Pick a tier in the tier list. Each entry shows its gold range and how many items it holds.
3. Change an item with its list, take one out with **Remove**, or pick an item at the bottom and press **Add**.

In the game's lists, an empty tier makes a monster at that tier ask for the first item of the next list that has items. Up to the game's own room, the lists stay where the game keeps them; more items go to added space. A list holds up to 255 items.

### A monster's own lists

Pick a monster at the top to give it lists of its own. A second list then lets you pick **All its forms** or one of forms 1 to 3.

- **Copy the game's lists** starts this monster's (or form's) lists as a copy of the game's 16.
- **Use the game's lists** removes its own lists, so it asks for the game's items again.
- A tier left empty uses the next lists along: a form's own lists, then the monster's lists for all its forms, then the game's. The note under the list says which one an empty tier uses, and what it holds.

## Fruits

The card titled with the selected monster's name (for example **JELZE'S FRUITS**) sets that monster's fruits:

- **Its own fruit**: gives the points set under Feeding and makes the monster as picky as when it reached its form.
- **Fruit for its 5th form**: fed in the form below, turns the monster into its 5th form.
- **Fed in form**: the form (1 to 4) the 5th-form fruit works in. Its own fruit turns a 5th-form monster back to this form.

The 5th-form fruit only works when the monster can't be fed for points: at form 4, or in a form below the highest one picked in the capsule menu. A form that can still be fed just eats it as an item.

### What an item gives

Pick any item under **WHAT AN ITEM GIVES** to see what feeding it does: its tier, the points it gives in each form (and when it is the asked-for item), whether it is a fruit, whether it can't be dropped (and so can't be fed), and which wish lists it is in.

## AI

The **AI** card shows the monster's battle scripts as text.

- **Edit its turn (AI)...** opens the script editor for what the form does on its turn: capsule attacks, spells and targets by name.
- **Edit when hit...** opens the script that runs when it is hit (its defense script, such as resistances).

The script editor works the same as for monsters; see [Monsters](l2-monsters).

![The script editor opened with Edit its turn (AI)...](images/l2-capsules-ai.png)
