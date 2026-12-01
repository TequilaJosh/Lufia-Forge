# Items

The Items page edits every item in the game: its name, type, icon, price, who can equip it, what it does, and its status effects. You can also turn a free item number into a new item.

![The Items page with item 01 selected](images/l1-items.png)

## How the page is laid out

- The **Item list** on the left has all 256 item numbers (`00`-`FF`) with their names. Use the find box to jump to one.
- The cards on the right show the selected item: **GENERAL**, **EQUIPMENT & TARGETING**, **NEW ITEM**, **STATUS EFFECTS** and **PROPERTIES / EFFECT** (and **DESCRIPTION** in a ROM with the Restored hack).
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page. A rename shows in every item list in Lufia Forge (shops, drops, equipment) right after it is written.

## General

- **Name**: up to 12 letters. Use `@` for a space between words, for example `Long@Sword`: `@` is the space the game uses inside item names.
- **Type**: what kind of item it is: **None / key item**, **Equipment**, **Equipment with special effect**, **Used out of battle**, **Used in battle**, or **Used in & out of battle**.
- **Icon**: the little picture in front of the name in the menus (sword, armor, potion, key, whip, staff, spear, bow and so on).
- **Price (GP)**: 0-65535, what shops charge for it.

A value the app doesn't know shows as `(unknown)` in a list, so it is kept as it is.

## Equipment & targeting

- **Slot**: where it is worn: **Weapon**, **Armor**, **Shield**, **Helmet**, **Shoes**, **Ring / accessory**, or **None**.
- **Target**: who an item that is used goes to (one party member, the whole party, one monster, a group, all monsters, itself...).
- **Can be equipped by**: tick who may wear it: **Hero / Maxim**, **Lufia / Selan**, **Aguro / Guy**, **Jerin / Artea**.

> Note: The prologue party uses the same four flags as the main party: Maxim shares the Hero's, Selan Lufia's, Guy Aguro's and Artea Jerin's.

> Tip: Two of the **Target** choices say **None (crashes battle)**. Don't give those to an item that can be used in battle.

## Properties / effect

Most equipment has a list of properties: each row is a **Property** (picked from a list) and a **Value**.

- The common ones are **ATP**, **DFP**, **MGR**, **AGL**, **STR** and **INT**.
- Others set an element or slayer type, an element resistance, a spell element boost, weight and hit chance, and so on (the list names them).
- Values are 16-bit: `65535` is -1, `65526` is -10, for minus modifiers. For a property with two numbers (a, b) the value is a + 256 x b.
- Property `00` ends the list, so it can't be picked for a row.
- **Raw data (read-only)** shows the bytes behind the list.

Some items (usually the ones you use, like potions) don't have a property list but an effect script, the way spells do. Then the card shows the script as hex bytes you can edit. The byte count must stay the same: records can't change size.

**Header bytes +18..+20 (hex)** are three more bytes of the item's record, shown raw. They must stay exactly 3 hex bytes.

## Status effects

Equipment with a property list also gets the **STATUS EFFECTS** card:

- **Inflicts on hit (weapons)**: tick the ailments (Paralysis, Stone, Sleep, Confuse, Poison, Death, Mute, Mirror) and set the **Chance** per hit, 1-100%. A monster's resistance to the ailment lowers it.
- **Resists (any equipment)**: pick an ailment and how likely it still works, in percent of normal: `0` makes the wearer immune, `50` half as likely.

> Note: In the original game only an accessory's resistance counts and no weapon can inflict ailments. The card says so; writing a status effect adds the **Status effects on equipment** patch by itself, and then any weapon, armor or accessory can carry them.

## Description (Lufia Restored)

In a ROM with the Restored hack, the **DESCRIPTION** card holds the text shown when X is pressed on the item. Up to 2 lines (Enter for the second line). The window shows 22 letters a line; the hint under the box says how much room is left for longer texts.

## Making a new item

Item numbers are one byte and the game uses almost all 256. New items take the numbers the game left unused (the ones named "Dummy" or "Not Use").

1. Pick an item close to what you want (for example a sword for a new sword).
2. Click **New item (copy of this one)** and say OK.
3. The first free number becomes a copy of that item (name, type, who can equip it, stats, properties, use effect) and is selected.
4. Rename it and change it. Then put it in a shop ([Shops](l1-shops)), a chest ([Map Editor](l1-maps)), an event ([Events](l1-events)) or a monster's drop ([Monsters](l1-monsters)).

The line under the button says how many bytes of item space are free. When no free number is left, the status line says so: you can still turn any item you don't need into a new one by editing it.
