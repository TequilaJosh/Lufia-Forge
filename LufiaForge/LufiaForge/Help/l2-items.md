# Items (Lufia II)

The Items page holds all of Lufia II's items, weapons and armor: name, price, icon, who can equip them, their stat bonuses and IP attack, what they do when used or worn, how likely they are to break, their description, and the element, type and status cards that come with Lufia Forge's battle additions.

![The Items page with the first item selected](images/l2-items.png)

## How the page works

The **Item list** on the left shows all 467 items by number (hex) and name. Type in the **Find** box above the list to jump to a name or number. Pick an item and the cards on the right show it.

Every change is written to the ROM as soon as you leave the box or tick a box, and **Edit > Undo** takes it back. Both panels have a pop-out button in their top right corner.

> Note: If another hack moved the game's item table, the page is read only, so it can't write over that hack's data.

## ITEM

- **Name**: up to 12 letters.
- **Price**: what shops charge (0 to 65535).
- **Icon**: the item's icon number (0 to 255).
- **Equipment**: **(not equipment)**, **Weapon**, **Armor**, **Shield**, **Helmet**, **Ring** or **Jewel**: the slot it goes in.

## USE

Tick boxes for what the item is: **Used on a hero**, **Equipment**, **Boots?**, **Cursed**, **Fruit**, **Can't be dropped**, **Usable in the menu**, **Usable in battle**.

### Break chance

**Break chance %** is the chance the item is used up each time a hero uses it, in battle or from the menu (0 to 100):

- Empty is the default: equipment never breaks, other items always do.
- `100` is used up every time, `0` never.
- Anything between gives a chance; in battle the game says "... broke!".

The note under the box says what the item does now. The game itself uses up every item a hero uses, equipment too, so the first number you type puts Lufia Forge's code for this in the ROM. Equipment that can be used (like a weapon you can use in battle) gets the code too, so it is no longer used up.

## EQUIPPED BY

Tick the heroes who can equip it. Heroes added on the [Characters](l2-characters) page show here too.

## BONUSES AND IP ATTACK

One row per bonus: **ATP**, **DFP**, **STR**, **AGL**, **INT**, **GUT**, **MGR**, **Battle animation** and **IP attack**. Tick a bonus to give it to the item (ATP for weapons, DFP for armor and so on), then type its value or pick it from the list.

- The bonuses the game's record already has can be changed but not taken away; set them to 0 instead.
- **Battle animation**: the animation a weapon swings with, or an item used in battle shows. "(default)" plays the usual one. See [Animations](l2-animations).
- **IP attack**: the IP attack its wearer can use. New IP attacks are made on the [IP attacks](l2-ip-attacks) page.

## EFFECT

The item's battle scripts as text: what it does **as a weapon** (when its wearer attacks), **as armor** (when its wearer is hit), **used in battle** and **used from the menu**. "No effect yet" means it has none of them.

The four buttons, **Edit: as a weapon**, **Edit: as armor**, **Edit: used in battle** and **Edit: used from the menu**, open the battle script window for that script. A weapon with no script starts as a plain weapon attack, so you can add effects around it (an element, a status, critical hits). See [Monster attacks](l2-monster-attacks) for how the window works.

## DESCRIPTION

The text the game shows for the item with the X button (for example in a shop). Press Enter for a new line. It is written when you leave the box. The note under it says how many bytes all descriptions use of the room there is; if the text doesn't fit, it says "Not written" and why.

## ELEMENTS

Shown for equipment only. What wearing the item adds to the hero's element percents: `+` takes more, `-` less, `-100` nothing, below `-100` heals. Any equipment slot counts, the weapon too. The hero's own percents are on the [Characters](l2-characters) page, and the game's STATUS screen shows the total with Y.

## STRONG AGAINST

Shown for weapons and for items used in battle. Tick a monster type (Dragon, Insect, Undead, Flying, Hard shell, Beast, Aquatic, Plant, Humanoid) to make the attack do double damage to monsters of that type (set on the [Monsters](l2-monsters) page). It adds the type's element to the attack, on top of any it has: a fire sword strong against dragons is both. Undead adds light.

## NEW STATUSES

Lufia Forge's 16 new statuses. Each column is a chance in percent:

- **Weapon hit causes**: the chance its hit gives the status.
- **Worn: resists**: the wearer's chance of getting it drops by this percent (100 = immune).
- **Used: causes** and **Used: cures**: used in battle.
- **Menu: cures**: used from the menu, for the statuses that stay after a battle (Zombie, Decay, Burnt, Blind).

The **Every status** row sets all 16 at once in the resist and cure columns. The new battle code goes in with the first one you set.

## BOUNCE AND FOCUS

- **Its wearer starts every battle with Bounce**: physical hits on the wearer go back at the attacker. Equipment only.
- **Used in battle: gives Bounce** / **Used in battle: cures Bounce**: needs **Usable in battle** ticked first.
- **Focus when worn (as the Tag ring)**: a hero with focus hits harder each turn in a row it attacks the same foe with its weapon.
- **Used in battle: focus for the battle (as the Tag candy)**.
- **Focus bonus**: the extra damage on the 2nd, 3rd, 4th, 5th and 6th+ attack in a row, in percent (0 to 255). One set for the whole game.
- **Make the Tag ring and Tag candy focus items**: shown until you use it. The game never uses these two items; this turns them into focus items.

## Common jobs

### Make a new weapon stronger

1. Pick the weapon.
2. Change **ATP** under BONUSES AND IP ATTACK.
3. Change **Price** if it should cost more.

### Give a weapon a status hit

1. Pick the weapon.
2. In NEW STATUSES, type a chance in **Weapon hit causes** for the status.
3. Or, for the game's own statuses (poison, sleep...), click **Edit: as a weapon** and add a step that causes the status.

### Let an item be used up only sometimes

Type a number in **Break chance %**, for example `25` for a 25% chance to break.
