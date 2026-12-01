# Spells

The Spells page edits every spell: its name, MP cost, where it can be cast, who it targets, the numbers of its effect and its battle animation. You can add new spells, make a new spell work like any other, and make new battle animations from your own pictures.

![The Spells page with spell 01 selected](images/l1-spells.png)

## How the page is laid out

- The **Spell list** on the left has every spell by number. Under it are **+ New spell**, **Remove last new spell** and a line saying how many new spells there are and how much room is left.
- The cards on the right show the selected spell: **GENERAL**, **BATTLE ANIMATION**, **WHAT IT DOES** (new spells only) and **EFFECT PARAMETERS**.
- Spell `00` is the "Nothing" placeholder and can't be edited.
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page. A rename shows in every spell list in Lufia Forge.

## General

- **Name**: up to 8 letters.
- **MP cost**: 0-255.
- **Usage**: where it can be cast: out of battle, in battle (monster side, or the party's), or both.
- **Target**: one party member, the whole party, one monster, a group, all monsters, itself...
- **Effect**: what kind of effect it is (restore HP, cure ailments, raise a stat, elemental damage, inflict ailments, drain MP, teleport, float...). Shown only.

> Note: The game's own spells keep their effect type, because their records can't grow. A new spell can work like any other spell: see "What it does" below.

## Effect parameters

What the card shows depends on the effect:

- **Restore HP**, **Raise stat**, **Lower stat**: **Affects** (HP, MP or both; or which stat: ATP, DFP, AGL, INT, MGR), **Base power** and **Random power** (0-255 each).
- **Elemental damage**: **Affects** is the element (Fire, Ice, Bolt, Water, Blast, and the unused Light and Dark), **Base power** (0-65535) and **Random power** (0-255).
- **Cure ailment(s)** and **Inflict ailment(s)**: tick the ailments, and set the **Success rate (0-255)**; the percent shows next to it.
- **Teleport**: shows the teleport kind (Warp, Escape, Elf). Not editable.
- Other effects say **This effect has no editable parameters.**

**Raw record from +8 (read-only)** shows the spell's bytes.

## Battle animation

- The list picks the animation that plays when the spell is cast. Each entry names the spells that use it (or `weapon hit`, `items / other`, `new`, `none`).
- **Sound**: the sound effect number played with it (0 = none).
- The sheet below shows the animation's pictures, and **Export sheet...** saves it as a 128 x 64 PNG (16 colours, colour 0 see-through).
- **PREVIEW** plays the animation. The game's own animations move and combine their pictures in battle, so for them only the sheet is shown.

> Tip: Spells can share an animation, and animations share sheets. To change how one spell looks, make a new animation for it (below) instead of changing a shared sheet.

### New animation from a picture

You can make a new battle animation from any picture with up to 15 colours plus see-through, the frames laid out on an even grid (side by side or in rows).

1. Pick the spell that gets the animation.
2. Pick the **Part**: **Start** (plays once), **Middle** (repeats) or **End** (plays once). A one-part animation is just a middle.
3. Click **Choose picture...** and pick the picture. The grid is found by itself and the frames play in the preview; nothing in the ROM changes yet.
4. If the grid is wrong, type the **Frame** size (the cell size on your picture) and the number of **frames** to use.
5. Set **speed** (screen frames each picture stays, 1-15; 4 = 15 pictures a second), how many times the **middle plays** (1-50), **Stands on the target's feet** (on for pillars and eruptions, off for explosions centred on the target) and an optional **Flash** colour like `#FFE080` that tints the screen while it plays.
6. Do the same for the other parts if you want them. **Clear part** takes a part's picture out.
7. Click **Make the animation**. It is added to the ROM and given to this spell.

Pixel art drawn bigger is shrunk back first, and a picture without see-through uses its top-left colour as see-through. Frames can be up to 80 x 64 pixels. All parts share the game's sheet: 8 frames of 32 x 32 and 15 colours in all; if they don't fit on one sheet, each part gets its own.

## New spells

**+ New spell** adds a spell that is a copy of the selected one (effect, animation, numbers), named after it with a `+`. The game has 56 spells; the first new spell adds the **Up to 128 spells** patch (see the [Patch Manager](patch-manager)) by itself, which makes room for up to 128.

### What it does

A new spell (number `38` and up) gets the **WHAT IT DOES** card:

1. Pick a spell in **Works like**.
2. Click **Use this effect**.

The new spell takes that spell's effect (damage, healing, ailments, stat changes, warping...), its animation, usage and target, and keeps its own name and MP. Then change its numbers under **Effect parameters**.

### Giving it to someone

New spells are learned through the [Character Magic](l1-magic) page and cast by monsters through their AI script on the [Monsters](l1-monsters) page.

**Remove last new spell** takes the newest added spell out (after you say yes). Characters stop learning it, and monsters that cast it attack instead.
