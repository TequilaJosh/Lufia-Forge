# Growth & EXP

The Growth & EXP page sets how the four main characters level up: how much EXP each level needs, and how much each stat grows. A preview works out every level up to 99 the way the game's own level-up code does.

![The Growth & EXP page with the Hero selected](images/l1-growth.png)

Only the Hero, Lufia, Aguro and Jerin are listed: the prologue party never levels up. Their starting level, stats and EXP are on the [Characters](l1-characters) page.

## How the page is laid out

- The list on the left picks the character.
- The middle has two cards: **EXP CURVE** and **STAT GROWTH PER 16 LEVEL-UPS**.
- The right side is the **PREVIEW (without the random -2..+2)** table: one row per level with **EXP to reach**, **HP**, **MP**, **STR**, **INT**, **AGL** and **MGR**. The line above it says what level 99 needs and what the stats are then.
- The preview changes as you type, before anything is written. Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page.

## EXP curve

- **First level-up at EXP**: the EXP total of the first level-up.
- **EXP step (starting)**: the EXP between level-ups at the start.
- **Growth counter at start**: counts level-ups. It picks the band of 16 level-ups the stats grow by, and the thresholds compare with it. Usually `0`.
- **Step growth thresholds**: five numbers (0-255) that slow the step's growth down.

After every level-up the EXP step grows. Before the first threshold it grows by itself (it doubles); after the first by half of itself, then a quarter, an eighth and a sixteenth. Past the last threshold it stops growing. The thresholds count level-ups (growth counter + 1).

> Tip: Change a number and watch the **EXP to reach** column and the level 99 line above the preview. That is the quickest way to get the curve you want.

## Stat growth

The **STAT GROWTH PER 16 LEVEL-UPS** card has one row per stat (**HP**, **MP**, **STR**, **INT**, **AGL**, **MGR**) and seven columns: level-ups 1-16, 17-32, 33-48, 49-64, 65-80, 81-96 and 97 on.

Each number (0-255) is what the stat gains over those 16 level-ups, spread evenly. A stat never goes down at a level-up.

> Note: In the game every level-up also adds a random -2 to +2 to each stat that grows. The preview leaves that out, so real numbers can be a little different.

The maximum level itself is set on the [Settings & patches](l1-settings) page (**Max level**).
