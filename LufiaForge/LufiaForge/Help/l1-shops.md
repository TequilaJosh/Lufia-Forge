# Shops

The Shops page sets what each shop sells and what kind of shop it is. You can give a shop more slots, or add brand new shops that events open.

![The Shops page with shop 01 selected](images/l1-shops.png)

## How the page is laid out

- The **Shop list** on the left has every shop by number and town (`Unused` for numbers the game has but never opens). Shops given more slots say `(more slots)`; shops you added say `(added)`.
- The **SHOP** card on the right shows where the shop's data is, the event command that opens it, its **Type** and its item slots.
- Above the card are the **Add a new shop** button and a line about the next new shop.
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page.

## Changing what a shop sells

1. Pick the shop in the list.
2. Pick an item for each **Slot**.
3. Pick another shop (or click **Apply** in the top bar) to write it.

**Type** sets the shop's kind: Weapons, Armor, Weapons & armor, Items, Battle, Accessories and so on.

> Note: Choosing `00` for a slot ends the list there: the shop sells only the items before it. The status line reminds you when a shop has an empty slot.

A game shop keeps the number of slots it has in the original game. A shop with no slots at all can't be edited.

## Give it 11 slots

**Give it 11 slots** gives the game shop you're looking at room for 11 items, the most the game's shop menu takes. From then on Lufia Forge keeps that shop in a table of its own; events open it exactly as before.

## Adding a new shop

1. Pick a shop to start from (its type and items are copied).
2. Click **Add a new shop**. The new shop gets the next free number from `56`, one that no event opens yet, with room for 11 items. It is selected.
3. Pick its items.
4. Open it from an event with **Open a shop** (command `1C xx`, where `xx` is the shop number) on the [Events](l1-events) page, for example in a character's talk event.

The line next to the button tells you the number the next shop will get and the command that opens it.

> Note: The first new shop (or the first shop given 11 slots) puts a small hook in the game's shop code and needs the 2 MB expanded ROM; Lufia Forge expands it by itself. If another patch or hack already changed the game's shop code, the button is greyed out and the line says why.
