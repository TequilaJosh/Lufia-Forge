# Graphics (Lufia II)

The Graphics page shows the game's pictures and colours, and lets you change them: paint pixel by pixel, edit colours, or save a picture as PNG, draw on it in another program and bring it back. It is also where you make new map sprites, new monster battle sprites, and new colour sets for map sprites and heroes.

![The Graphics page with the first battle background selected](images/l2-graphics.png)

## The picture list

The **Picture list** on the left is grouped by kind:

- **Battle backgrounds**
- **Capsule monsters**: every form, 48 x 48.
- **Monster battle sprites**: named after the monsters that use each sprite.
- **Hero battle sprites**: the heroes' battle and menu sprites (a new hero with sprites of its own is listed too).
- **Title screen**: sea and island, sky, trees, sparkles and the Lufia II logo.
- **Fonts**: the dialogue font, the menu font and icons, the second font and the credits font.
- **Menu graphics** and **Battle graphics**: windows, labels, cursors, the status bar, command icons, status balloons.
- **Map sprites**: the people, monsters and objects that walk on maps.
- **Palettes**: the game's colour sets (battle backgrounds, capsule monsters, hero battle colours, map sprite colours, title, world map, menus, battle).
- **Map palettes**: the colour sets maps use, named by the first map that uses each.

Pick a picture and it shows on the right, with a line about it: its size, how many colours it has, and where it is in the ROM. The note also says what the picture shares with others (for example a battle background that shares its tiles or colours with another).

## Colours

The row of small squares above the picture is its colours. If a picture can be shown with more than one colour set, the **Colours** list picks which one; the picture is shown, saved and matched with that set.

Click a colour square to paint with it and to edit it in the **COLOUR** card:

1. Move the **Red**, **Green** and **Blue** sliders (0 to 31 each), or type the **SNES value** (4 hex digits, 0000 to 7FFF). The box above shows the colour.
2. Press **Apply** to write it into the ROM. The picture is drawn again.

A colour is stored once, so every picture that uses it changes too. The card tells you where the colour sits. Some colours aren't stored in the ROM with those graphics (fonts and menu tiles borrow colours from elsewhere); the card says so, and you pick a set in **Colours** instead.

> Tip: For a map sprite or hero, Lufia Forge protects the others: if the colour you change is in a row or set that other sprites or heroes use too, **Apply** gives this one colours of its own (a copy with your change) and only it changes. To change a shared row or set for everyone, pick it under **Palettes** (**Map sprite colours** or **Hero battle colours**) and edit it there.

Colour 0 of a row is see-through in sprites.

## Painting

Below the colour cards is the paint bar (not for palettes, which have no pixels):

- **Pencil** paints pixels: click, or drag for a line. **Fill** fills the area of one colour you click (inside one frame for a map sprite).
- **Colour** shows the colour you paint with. Click a colour square above, or right click the picture, to pick another.
- The minus and **+** buttons zoom out and in (or hold Ctrl and turn the mouse wheel on the picture). **Grid** draws lines between pixels, 8 x 8 squares, and in gold between sprite frames.
- **Undo** and **Redo** (Ctrl+Z and Ctrl+Y) take strokes back, until you write the painting.
- **Write the painting** puts it into the ROM, the same way **Import PNG** does. One step for Edit > Undo.
- **Throw it away** forgets the painting; the picture goes back to the game's.

The line under the picture shows the pixel and colour number under the mouse, and whether you have strokes not written yet.

> Note: A painting is not in the ROM until you write it. If you pick another picture, Lufia Forge asks whether to write it first (No throws it away). Leaving the page or saving the project writes it by itself.

On battle backgrounds and the title screen, each 8 x 8 square can show only one row of colours. If you paint a colour of another row into a square that already has colours, the painter refuses and tells you which row the square uses. Pick a colour of that row, or paint the square's other pixels see-through first.

## Export PNG and Import PNG

To draw in another program:

1. Press **Export PNG**. The picture is saved as a palette PNG, with its colour numbers as in the game.
2. Draw on it with the same colours, keeping the same size.
3. Press **Import PNG** and pick the file.

The picture must be the same size as the exported one. A palette PNG keeps its colour numbers. With **Take the colours from the picture** ticked, its colours are also written into the game's colours (the rows the picture uses); untick it to take only the colour numbers. Any other picture has its colours matched to the ones shown (for a picture with several rows, each 8 x 8 square goes to its best row).

Packed pictures are packed again when you write them, and move to added space if they grow. The ROM grows to make room when it has to (the status line says so). Edit > Undo takes any import back.

## Map sprites

Picking a map sprite shows the **MAP SPRITE** card. Its **Colours** list picks one of the 8 sprite colour rows, or one of your new palettes.

- **New palette for this sprite**: **Empty (black)** makes 16 black colours, **Copy of these colours** starts from the colours shown. Either way the new palette is given to this sprite, so you can change its colours without changing other sprites.
- **New map sprite (3 on one map)**: **Copy of this sprite** makes a new sprite with its own tiles (painting it leaves the original alone). **Empty, this size** makes an empty sprite with this one's size, frames, colours and way of walking.

![A map sprite selected, with the MAP SPRITE card](images/l2-graphics-mapsprite.png)

How new sprites work in the game: a character shows a new sprite when the Maps page gives it that sprite. The game keeps a sprite number in one byte, so on each map a new sprite becomes `FB`, `FC` or `FD`: one map can show 3 new sprites. Lufia Forge can add up to 128. In events, steps `68` and `7B` create a character and `34` changes a character's sprite (see [Maps](l2-maps) and [Events](l2-events)).

On a map, the game puts a new palette into a sprite colour row that no other character there is using (field monster rows first). The card also tells you when two sprites use the same tiles (painting one paints both) or share an entry (a colour row change changes both).

## Hero battle sprites

Picking a hero shows the **HERO BATTLE SPRITE** card. The **Colours** list picks the hero colour set this hero shows with in battles and the menus (the same choice as **BATTLE COLOURS** on the [Characters](l2-characters) page).

**New colour set for this hero**: **Empty (black)** or **Copy of these colours** makes a new set and gives it to this hero, so you can change it without changing the others. Lufia Forge can add up to 30 sets.

![A hero battle sprite selected, with the HERO BATTLE SPRITE card](images/l2-graphics-hero.png)

> Note: A battle has room for two hero colour sets at once: the lowest-numbered set in the party and the next one up. A hero with a third different set shows with the first one's colours. The menus show every hero with their own set.

Importing a picture with its colours onto a hero whose set other heroes share puts the colours into a new set of the hero's own instead of changing everyone.

## Monster battle sprites

Picking a monster sprite shows the **MONSTER BATTLE SPRITE** card. A monster shows a sprite when its **Battle sprite** field on the [Monsters](l2-monsters) page holds that number, with the palette its **Palette** field names. The **Colours** list here picks among the sprite's own palettes.

- **New palette for this sprite**: **Empty (black)** or **Copy of these colours** adds a palette to the sprite, so a monster can show it in other colours.
- **New monster sprite**: **Copy of this sprite** makes a copy (size, palettes and tiles) in added space, so painting it leaves this one alone. **From a picture...** makes a sprite from a PNG.
- **Movement in battle (every monster with this sprite)**: tick **Floats** (bobs up and down; wins over the others), **Shakes** (a fast tremble; wins over Twitches) or **Twitches** (a restless twitch, most of the game's monsters). None of the three: it stands still. The other bits have no effect. A status can take over the movement.
- **Give it to a monster (this sprite, the palette shown)**: pick a monster and press **Give it** to set its Battle sprite and Palette fields to this sprite and the palette shown.

![A monster battle sprite selected, with the MONSTER BATTLE SPRITE card](images/l2-graphics-monster.png)

Limits for a picture made into a monster sprite:

- A multiple of 16 pixels across and down, at most 240 x 240.
- At most 64 squares of 16 x 16. All the kinds of monster in one battle share those 64 squares, and the biggest bosses fill it alone.
- A palette PNG of up to 16 colours keeps its colours (colour 0 see-through). Other pictures are brought down to 15 colours of their own.
- A monster keeps its sprite number in one byte, so the last number is 255.

The new sprite moves in battle like the sprite you made it from.

> Note: The buttons that add palettes or sprites, and Give it, are greyed out while you have a painting not written yet. Write it or throw it away first.
