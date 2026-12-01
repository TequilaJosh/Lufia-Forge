# Patch Manager

The **Patch Manager** tab adds ready-made fixes and features to your ROM with one click, holds the fan-made community patches that ship with Lufia Forge, lets you swap the font and grow the ROM, and applies or exports IPS patches. It works for both games: a Lufia 1 ROM shows the Lufia 1 patches, a Lufia II ROM shows the Lufia II ones. Everything you do here goes into your project, and **Save Project** keeps it.

![The Patch Manager with the built-in patches shown as cards, grouped by kind](images/patch-manager.png)

## How the page is laid out

- At the top, a short header says what the page is for.
- Below it are the patch cards, in groups. For Lufia 1 the groups are **Community patches (by fans, built in)**, **Battle**, **Magic**, **Items**, **Maps**, **Events**, **Testing** and **Other**. For Lufia II there are two: **Community patches (by fans, built in)** and **Lufia II**.
- Then **Look and ROM**, with the **Font** card (Lufia 1 only) and the **ROM size** card.
- Then **IPS patches**, for your own or other people's IPS files.
- The bar at the bottom tells you what the last action did, or why it didn't happen.

## Reading a patch card

Each card has the patch name, who made it (for community patches), a one-line summary and a **Details** expander with the full description and the patch's state in this ROM.

The coloured badge at the bottom left tells you where the patch stands:

- **Not added**: the patch can go in. The button says **Add**.
- **In this ROM** (green): the patch is in. The button says **Remove**, or **Added** (greyed out) when the patch can't be taken out again.
- **Update available** (gold): an older version of the patch is in this ROM. Click **Update** to bring it up to date.
- **Can't be added** (red): the bytes the patch changes aren't the game's own any more, usually because another patch or a fan hack changed them. **Details** says why.

## Adding and removing a built-in patch

1. Find the card and open **Details** if you want to read exactly what it does.
2. Click **Add**. Some patches ask first (the big community patches do).
3. Many Lufia 1 patches put a small routine in the expanded part of the ROM. If the ROM is still 1 MB, you are asked to expand it to 2 MB first. The game plays the same; say **No** and nothing is added.
4. The status bar says **Added:** and the patch name. Click **Remove** on the same card to take it out again.

What Lufia Forge checks for you:

- Before a patch goes in, every edit still sitting in a tab is written to the ROM first, so nothing you typed is lost when the tabs reload.
- If a patch fails partway (the ROM is full, a hack's data is in the way), the ROM is put back exactly as it was and the status bar says **Not changed:** with the reason.
- If a patch reports success but isn't actually in the ROM afterwards, it counts as a failure and is taken back.
- Adding or removing a patch is one step in **Edit > Undo**, like any other change. See [Undo and history](undo).

> Tip: other pages add some of these patches by themselves the first time you use the feature (for example the rename command, emote bubbles, status effects on equipment or items in the added space). The cards then show them as in this ROM.

## The Lufia 1 patches

### Community patches (by fans, built in)

- **Lufia & the Fortress of Doom Restored v3.2** (FlamePurge and others): names and terms from the rest of the series, faster walking, half the encounters, item descriptions and more. It grows the ROM to 1.5 MB, can't be taken out, and only goes on a clean, unedited Lufia 1 (USA) ROM. Non-commercial use only.
- **Always Retry Mode** (Justin3009): Retry Mode (4x EXP and gold) can be picked for a new game straight away. Works with or without Restored.
- **Lufia Recolor 1.0**: character, menu and dialog box colours closer to Lufia II, and black sprite shadows. Colours you changed in [Palettes](l1-palettes) at the same places block it.
- **Just the Shadows**: only the shadow part of Lufia Recolor. Not needed when Lufia Recolor is in.

### Battle

- **Party members retarget instead of missing**: when a target dies first, the attack or spell goes to another monster.
- **Level-ups fill up the HP and MP gained**: the HP and MP a level adds go to current HP and MP too.
- **Hold L to avoid random battles**: no random battles while L is held. Boss and story battles still happen.
- **More than 67 encounter subgroups**: room for up to 255 subgroups in [Encounters](l1-encounters). It stays in once added.

### Magic

- **Spells and MP for Guy / Aguro**: Aguro (and Guy in the prologue) gets MP and a spell list, editable in [Character Magic](l1-magic). The Hero keeps up to 19 spells, Aguro up to 11.
- **Up to 128 spells, 64 per character**: room for 72 new spells (`38`-`7F`) made in [Spells](l1-spells). Players set the spell order in the field Magic menu.

### Items

- **Historic bows for Jerin / Artea**: five new bows on unused item numbers; Jerin starts with the Self Bow. They stay in once added.
- **Items in the added space**: item records move to a bank of their own with 22 KB free, so items can gain properties and new items can be made in [Items](l1-items). Added by itself when an item needs more room.
- **Status effects on equipment**: weapons can inflict ailments with a chance you set, and any equipment can resist them.

### Maps

- **Visible monsters (code update)**: only for ROMs whose walking monsters were added with an older Lufia Forge. **Update** puts in the current code and keeps every monster, path and switch.
- **Ancient Cave (cave-only game)**, **Ancient Cave (from the Old Cave)** and **Ancient Cave (start at the elevator)**: three versions of a cave of random floors, like Lufia II's Ancient Cave. Only one version is in at a time; adding another replaces it. They use two free map numbers and need map `8E` (the Old Cave floor) unchanged.
- **Ancient Cave: priest and merchants**: a saving priest on floors 11, 21 ... 91 and a merchant on floors 25, 50 and 75. Add one of the cave versions first.
- **Ancient Cave demo**: the elevator start, its priest and merchants, faster walking and the retarget fix, all at once.

### Events, Testing and Other

- **Rename command for events**: event command `6E` to rename a party member (flashbacks, disguises).
- **Emote bubbles for cutscenes**: cutscene command `6F` that shows one of 12 bubbles over a character. It also adds the rename command, which it is built on.
- **Test start (skip the opening)**: power-on goes straight to the file select. Where a new game starts is set in the Map Editor (**MAP settings > Test start**); see [Maps](l1-maps) and [Testing your hack](testing).
- **32 KB cartridge RAM**: the header asks for 32 KB of save RAM instead of 8 KB, giving patches 24 KB more at `$70:2000`-`$70:7FFF`. Old saves still load. A real cartridge needs a 32 KB RAM chip.

## The Lufia II patches

### Community patches (by fans, built in)

- **Frue Lufia v8.2**: a great many bug fixes and a revised translation.
- **Spekkio Lufia v8.2**: Frue Lufia plus harder late bosses, Retry and Gift Mode from the start and more Iris treasures.
- **Kureji Lufia v8.2**: a much harder game, every boss fight changed and regular enemies buffed.
- **The Wrath of Foomy v8.2**: Frue Lufia with Foomy as the final boss (50000 HP).
- **Dutch translation**: reads your copy of the Dutch Lufia II (its .sfc or a .zip, you pick it after confirming) and puts its dialogue, names, descriptions and fonts with the Dutch letters into this ROM. Menus and battle messages stay English. On a fan hack, add the hack first, then this.

The four v8.2 hacks rewrite much of the game and grow the ROM to 4 MB. They only go on a clean, unedited Lufia II (USA) ROM, so add one right after making the project, before any edits (the shrine map fix Lufia Forge makes on opening doesn't count as an edit). Only one of the four can be in a ROM, and they can't be taken out again. Keep a copy of the clean ROM.

### Lufia II

Small patches that change a few bytes each. One only goes in if every byte it changes still has the US game's value.

- **Hold B to avoid random battles**: no random battle starts on the world map while B is held.
- **Fast walking on the world map**: twice the world map walking speed.
- **Fast walking in towns and dungeons**: always twice the speed outside the world map.
- **Hold R to run**: in towns and dungeons, hold R to walk twice as fast.
- **Free inns**: staying at an inn costs nothing. Any gold check an inn's script makes first stays.
- **Faster IP gauge**: the IP gauge fills about twice as fast when a hero is hit.

> Note: **Fast walking in towns and dungeons** and **Hold R to run** change the same code, so only one of them can be in. Take one out before adding the other.

## Look and ROM

### Font (Lufia 1 only)

Lufia II's dialogue font can be copied in from your own Lufia II ROM.

1. Leave **Small font too (names, menu titles, numbers)** ticked to also take Lufia II's thinner small font.
2. Click **Use Lufia II's font...** and pick your Lufia II ROM (.sfc, .smc or a .zip).
3. If the ROM is still 1 MB you are asked to expand it to 2 MB, because Lufia 1's own font is kept in the added space so it can come back.

**Put Lufia 1's back** restores the original font. On a Restored ROM the card tells you how close Restored's font already is.

### ROM size

The card shows how big the ROM is and how much of the added space is still free. Lufia Forge grows the ROM by itself when your edits need room (Lufia 1: 1 MB, 2 MB, 4 MB; Lufia II: 2.5 MB, 3 MB, 4 MB). **Expand to 4 MB** does it in one go now. 4 MB is the most either game's cartridge can address. The game plays the same after expanding.

## IPS patches

### Applying someone's IPS patch

1. Click **Load IPS patch...** and pick the .ips file. Its name and a summary (records, bytes changed, file size) show under the buttons, and **Patch records** lists every record (offset, size, normal or RLE).
2. Click **Apply it to the ROM**.
3. Lufia Forge then checks, and asks you, if:
   - the patch would overwrite or cut off data Lufia Forge stored in the expanded part of the ROM (moved maps, events, new spells, monsters or sprites, patch routines, the space table). The game would read garbage there. The safe answer is usually **No**: apply the patch to a clean ROM first, then make your Lufia Forge edits;
   - the patch changes the ROM size.
4. Confirm, and every tab reloads from the patched ROM.

A broken or cut-off patch file is refused as a whole, so you never end up with half a patch.

> Tip: to chain patches, put the big ones on first. A whole-game hack (Restored, Frue Lufia and the other v8.2 hacks) goes on a clean ROM, then the small built-in patches, then your own edits. The small patches refuse to go in where another patch already changed their bytes, so a red **Can't be added** badge after a hack is the check working.

### Sharing your own edits as an IPS patch

1. Click **Export my edits as IPS...**.
2. Pick the original, unedited ROM of the same game to compare against (a copier header on it is stripped).
3. Pick where to save the .ips (it is named with the game and the date and time by default).

The patch contains every edit, including ones still sitting in a tab. When your ROM is bigger than the original, the patch records the new size too, so any patcher builds exactly the same ROM.

## Readmes and credits

The readmes of the community patches are installed with Lufia Forge in the `licenses\patches` folder next to the program: `Lufia1Restored_v32.txt`, `LufiaRecolor_readme.txt`, `Lufia2_FrueLufia_v8-2.txt`, `Lufia2_SpekkioLufia_v8-2.txt`, `Lufia2_SpekkioLufia_NotableChanges.txt`, `Lufia2_KurejiLufia_v8-2.txt`, `Lufia2_WrathOfFoomy_v8-2.txt` and `Lufia2_AboutTheProjects.txt`. They list every change, and the Kureji readme has survival tips for its battles. Each card's credit line names who made the patch.
