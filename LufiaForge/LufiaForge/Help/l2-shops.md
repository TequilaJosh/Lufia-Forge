# Shops (Lufia II)

The Shops page holds every shop in the game: which lists it has (items, weapons, armor, spells), what is in each list, and whether it buys from the party. You can make lists longer or shorter, and add new shops that an event opens.

![The Shops page with the first shop selected](images/l2-shops.png)

## How the page works

The **Shop list** on the left shows each shop by number (hex), its lists, and the first map whose event opens it. Shops you added say "(added)". Pick a shop and its lists show on the right as cards.

The line above the cards tells you which maps open the shop, whether it also buys, and how many slots a list can have. If no event opens the shop yet, it tells you the event command to use.

Every change is written to the ROM at once, and **Edit > Undo** takes it back.

> Note: If another hack moved the game's shop table, changes are refused with a message saying why.

## Its menu

The tick boxes in **Its menu** set which lists the shop has: **Items**, **Weapons**, **Armor**, **Spells** and **Buys (Sell)**. Ticking a list adds it with one slot; unticking takes the list away.

## The lists

Each list is a card with its slots, numbered from 1. Pick any item (or spell, in a spell list) for a slot. Each choice shows its number, name and price.

- **+** adds one more slot (a copy of the last one).
- **-** takes the last slot away.
- A list can have up to 40 slots and keeps at least one. To remove a list, untick it in **Its menu**.

> Note: Item `000` ends a list in the game, so a slot can't hold it. Take the slot away with **-** instead.

A shop's price for each item and spell is the price set on the [Items](l2-items) and [Spells](l2-spells) pages.

### The second-hand shop

One shop's first list is made by the game itself: every item with a count in a table in RAM (probably items sold earlier). The page says so, and that list has nothing to edit.

## Adding a new shop

**Add a new shop** makes a copy of the shop shown, with the next free id (`3F` in the US game). The note next to the button tells you the id it will get.

1. Pick a shop close to what you want.
2. Click **Add a new shop**. The list jumps to the copy.
3. Change its menu and lists.
4. Open it from an event: add **Open a shop** (event command `18 xx`, with the shop's id) to an event on the [Events](l2-events) page, for example a shopkeeper's talk event.

The first new shop or longer list moves the shops to a bank of Lufia Forge's to make room. That happens by itself.
