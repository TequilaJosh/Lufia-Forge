# Third-party notices

Lufia Forge's own code is under the MIT license (`LICENSE`). It ships with, or is built on, the work below,
which keeps its own license.

## Software shipped with Lufia Forge

| Part | Made by | License |
|------|---------|---------|
| BizHawk (the `BizHawk` folder: the emulator the Memory Monitor and test runs use) | TASEmulators | MIT. Its emulator cores keep their own licenses: see <https://github.com/TASEmulators/BizHawk> |
| `lufia_spc.dll`: blargg's SPC-700 and DSP emulator from Game_Music_Emu, unchanged, with Lufia Forge's small C interface (`LufiaForge/native/spc`) | Shay Green (blargg), the libgme project | GNU LGPL 2.1 (`licenses\lufia_spc-LGPL-2.1.txt`). The source is in `LufiaForge/native/spc`, and the DLL can be swapped for your own build |
| .NET runtime (the installer includes it) | .NET Foundation and contributors | MIT |
| CommunityToolkit.Mvvm | .NET Foundation and contributors | MIT |
| Microsoft.Xaml.Behaviors.Wpf | Microsoft | MIT |
| Velopack (installer and updates) | Velopack contributors | MIT |

## Fan patches built in

Shipped as patches with their readmes in `licenses\patches`. Each keeps its makers' terms:

- **Lufia & the Fortress of Doom Restored v3.2**: FlamePurge and others; Always Retry Mode by Justin3009.
  Non-commercial use only.
- **Lufia Recolor 1.0** and **Just the Shadows**.
- **Frue Lufia, Spekkio Lufia, Kureji Lufia v8.2 and The Wrath of Foomy**: the Frue Lufia project, built on
  relnqshd's patches and many others' work (`Lufia2_AboutTheProjects.txt`).

## Songs and monster pictures from other games (the Lufia II randomizer)

Shipped in `Randomizer\Music` and `Randomizer\Sprites` for the randomizer's **Songs from other games** and **Monsters
get pictures from other games**. None of it is Lufia Forge's own work, and it isn't covered by Lufia Forge's MIT
license:

- **The songs** (`.mml`, 637 of them): fan arrangements in mfvitools MML, made for the Final Fantasy VI randomizers.
  Arranged by emberling (most of them), Gi Nattak, Rushlight, HoxNorf, Royaken, Cecil188, tsushiy, MetroidQuest and
  others, as each file's `#ARRANGED` line says. The music itself belongs to the composers and companies of the games
  each file names in `#ALBUM` and `#COMPOSER`.
- **The monster pictures** (`.png`, 13,418 of them, one folder per game): sprites from other games. They belong to the
  makers of those games.

## Research Lufia Forge builds on

- **L1ME (Lufia 1 Multi Editor)**: its character, item, magic, monster and shop offsets were the starting point
  of the Lufia 1 Game Data editors.
- **Vegetaman, Digisalt and flobo**: Lufia 1 text encoding research and the AllOriginal table.
- **Colmines92**: the 3-digit level patches behind the higher limits, the menu button remap, hold R to turn and
  the Foul Water fix.

## The games

Lufia & the Fortress of Doom and Lufia II: Rise of the Sinistrals are (c) Taito / Neverland / Square Enix.
Lufia Forge is an unofficial fan tool, not connected to them, and contains no game data. It edits ROMs you own.
