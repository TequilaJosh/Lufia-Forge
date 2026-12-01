# IP attacks (Lufia II)

The IP attacks page holds the special attacks heroes use with their IP gauge. In Lufia II an IP attack belongs to a piece of equipment: a hero wearing it can use its attack once the gauge is full enough. Here you set each attack's name, IP cost, target, pointer, animation, effect and description, and add new attacks.

![The IP attacks page with the first IP attack selected](images/l2-ip-attacks.png)

## How the page works

The **IP attack list** on the left shows each attack by number (hex) and name; attacks you added say "(new)". The line at the top says how many the ROM has: the game has 168 and can have up to 255.

Every change is written to the ROM at once, and **Edit > Undo** takes it back.

> Note: If another hack moved the game's IP attack table, the page is read only.

## Adding a new IP attack

**Add a new IP attack** makes a copy of the attack shown (its numbers, description and effect as it runs now) with a number of its own, named "New attack". The copy gets an effect of its own, so changing it changes no other attack.

A new attack is only used once an item gives it:

1. Click **Add a new IP attack** and change the new attack.
2. On the [Items](l2-items) page, pick a piece of equipment.
3. Under **BONUSES AND IP ATTACK**, pick the new attack in **IP attack**.

## IP ATTACK

- **Name**: up to 14 letters (the battle list shows the first 13).
- **IP cost (out of 255)**: how much of the IP gauge it uses.
- **Who it targets**: **One enemy**, **One enemy, or all of them with L or R**, **One ally**, **One ally, or all of them with L or R**, or **Nobody to pick (the effect chooses)**.
- **Target pointer**: the look of the hand that picks the target: **Attack pointer**, **Spell pointer**, **Item pointer** or **Other pointer**.
- **Animation**: the battle animation it shows. New ones are made on the [Animations](l2-animations) page.

The line under the card lists the items that give this attack ("Given by: ..."), or tells you no item gives it yet.

## EFFECT

The attack's effect script as text. "(edited in Lufia Forge)" means it is Lufia Forge's edited one.

- **Edit the effect** opens the battle script window to change it step by step. See [Monster attacks](l2-monster-attacks) for how the window works.
- **Use its own copy**: shown when the effect is shared. Many of the game's IP attacks share one effect, and the note lists the others; a change to a shared effect changes them all. This button gives this attack a copy of the effect, so you can change it alone.

> Tip: Before you edit the effect of an attack whose note says "This effect is shared with ...", click **Use its own copy** unless you want every attack in the list changed.

## DESCRIPTION

The text the game shows for the attack with the X button. Press Enter for a new line; it is written when you leave the box. The note says how much of the room for descriptions is used.
