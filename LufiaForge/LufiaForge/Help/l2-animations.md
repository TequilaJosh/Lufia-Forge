# Animations (Lufia II)

The Animations page shows the battle animations of spells, IP attacks, weapon swings and items, played by the game's own code inside Lufia Forge. You can paint their graphics or import them from a PNG, change their colours and speed, make a copy to change on its own, and give an animation to a spell, an IP attack or an item.

![The Animations page with animation 12 playing](images/l2-animations.png)

## How the page works

The **Animation list** on the left shows each animation by number (hex) and a name made from the spells, IP attacks and items that use it. Pick one and it plays on the right. The page starts on animation `12`.

The line at the top gives the animation's number, how many steps its script has and where it is kept. A gold line under it shows what the last change did.

> Note: The game's animations share graphics, colours and steps. Painting or retiming one of the game's animations changes every animation that uses the same parts. To change one alone, make a copy first (see below).

## AS THE GAME PLAYS IT

The preview plays the animation as the game would, at double size.

- **Play** plays it again, **Stop** stops it, **Loop** plays it over and over.
- **Background**: the battle background behind it.
- **Monster**: the monster shown on screen (one per sprite and palette), or "(none)".
- **Hero**: who attacks. A weapon swing (animations `00` to `11`) plays the script of the hero swinging it.

The line under it gives the length in frames and seconds. There is no sound, and the heroes and the battle's windows aren't drawn. The preview only plays while the page is on screen.

## NEW ANIMATION, GIVE IT TO A SPELL, IP ATTACK OR WEAPON

**Make a copy** makes a new animation number with its own scripts, graphics and colours, so changing it changes nothing else. A weapon swing has a script for each hero; a copy keeps all seven.

1. Pick the animation to start from.
2. Type a **Name** for the copy (if you leave it empty it is called "Copy of xx").
3. Click **Make a copy**. The list jumps to the new animation.
4. Paint it, change its colours and step lengths.
5. Give it to something with the lists below.

**Rename** changes the name of an animation you made (the game's own can't be renamed).

To give the animation shown to something, pick it in a list and click the button next to it. Each entry says which animation it shows now:

- **Give to this spell**
- **Give to this IP attack**
- **Give to this weapon or item**: a weapon swings with it; an item used in battle shows it. Weapons are listed first.

> Note: A monster casting a spell shows the same animation, aimed at the heroes. A weapon swing works only for a hero: played for a monster or a capsule monster it stops the game.

The [Spells](l2-spells), [IP attacks](l2-ip-attacks) and [Items](l2-items) pages can pick an animation too.

## STEP LENGTHS

How many frames each wait lasts in the animation's scripts, one line per place that sets it. Longer steps play it slower. Lines marked "(1-20)" only take 1, 2, 3, 4, 5, 6, 8, 10 or 20. An animation whose steps keep their starting length (one frame) has nothing to change here.

- **Slower** doubles every length, **Faster** halves them.
- **Write step lengths** writes them to the ROM and plays it again.

> Tip: Slower, Faster and typing in the boxes only change the boxes. Nothing is written until you click **Write step lengths**. The message after writing tells you which other animations run the same steps.

## GRAPHICS AND COLOURS

- The first list picks the graphics: **Sprites** (the sprites' tiles) or **Other graphics** (background maps and pictures some animations draw with).
- The second list picks the colour set the picture is shown and painted with.
- **Export PNG...** saves the graphics as a 16 colour PNG (colour 0 is see-through).
- **Import PNG...** loads a picture back. It must be the same size as the export (128 pixels wide). A 16 colour palette PNG keeps its colour numbers; any other picture is matched to the colours shown, and see-through pixels become colour 0.

The line under the lists tells you whether other animations use these graphics (painting changes them too).

### Painting

- Click a colour in the row of swatches to pick it.
- Left button paints with the picked colour; right button picks the colour under the pointer.
- The change is written when you let go of the button. Click **Play** to see it.

### Changing a colour

Pick the swatch, type the new colour in the box next to the swatches, and click **Set colour**. A colour is 4 hex digits (BGR555, as the game keeps it) or `#RRGGBB`. The message says which other animations use these colours.

## Steps (the animation's scripts)

Open this at the bottom of the page to read the animation's scripts as text. It is read only.
