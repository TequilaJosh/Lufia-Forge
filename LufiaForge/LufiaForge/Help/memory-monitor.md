# Memory Monitor

The **Memory Monitor** tab plays your project in the BizHawk emulator, right inside Lufia Forge, and shows the game's memory (its 128 KB of work RAM, called WRAM) live while you play. Use it to watch values like HP, gold or the current map change, to hunt down where the game keeps a value, and to check that your edits do what you expect. It works with both Lufia 1 and Lufia II.

![The Memory Monitor: the BizHawk area on the left and the memory tools on the right](images/memory-monitor.png)

## How the page is laid out

- The top bar has **Launch BizHawk**, the **Undock** / **Re-dock** button, a light that turns on when memory is streaming, the connection message, and the frame counter.
- The left side is where BizHawk sits while it is docked.
- The right side holds the memory tools in three tabs: **Hex View**, **Watchlist** and **Search**. Drag the splitter between the two sides to give either more room. The memory tools can also pop out into their own window: hover over them and click the small pop-out button.

## Connecting to BizHawk

1. Click **Launch BizHawk**. Lufia Forge writes a fresh copy of your project's ROM (with every edit, including ones still sitting in a tab) next to the project, as `<project>.sfc`, and starts the BizHawk that comes with Lufia Forge with that ROM.
2. BizHawk's window moves into the left side of the tab. The message says when it is embedded.
3. For the memory to stream, the Lufia Forge tool has to be open inside BizHawk: in BizHawk pick **Tools > External Tools > Lufia Forge Monitor**. The light turns on and the message reads **Connected - live WRAM streaming**.

Good to know:

- If BizHawk was already open, Lufia Forge docks that one and tells it to load the project's ROM (it does so within a second).
- A BizHawk you started yourself, outside Lufia Forge, stays in its own window, but its memory still shows on the right. Click **Launch BizHawk** to dock it.
- **Undock** turns BizHawk into a floating window that stays on top of Lufia Forge, so you can keep playing while you work on another tab. **Re-dock** puts it back.
- If BizHawk closes or crashes, the page notices within a few seconds and says so. Click **Launch BizHawk** to start again.
- A copy of the ROM is never written over a file that isn't one of Lufia Forge's own play copies (the ROM your project started from, for example). In that case it goes to `<project>.play.sfc` instead.

> Note: an 8 MB Lufia II ROM can't run in BizHawk's older **BSNES** core (the game stops at the Natsume logo). Lufia Forge warns you when BizHawk is set to it. In BizHawk pick **Config > Preferred Cores > SNES > BSNESv115+** (or Snes9x), then open the ROM again.

See also [Testing your hack](testing) for the other ways to play your project.

## Hex View

Shows 512 bytes of WRAM at a time, 16 bytes a row, with each row's address on the left (`$7E0000` to `$7FFFFF`) and the bytes as text on the right. It updates about 30 times a second.

- **Address: $** is where the view starts, in hex like the rest of the page. Type a full address (`7E0A8A`, `7F0000`) or just the part after `7E` (`0A8A`). The view starts at the row that holds it.
- **-** moves the view 256 bytes back (up), **+** moves it 256 bytes on (down).

## Watchlist

The watchlist follows chosen addresses every frame.

![The Watchlist tab with the known-address search at the top and the watches below](images/memory-monitor-watchlist.png)

The table columns are:

- **Addr**: the address.
- **Label**: its name.
- **Cur**: the value now.
- **Prev**: the value on the frame before.
- **Delta**: how much it changed since that frame.

Each row has **Save**, which keeps the watch as a label of your own for every later session, and **X**, which takes it off the list. Values show as normal (decimal) numbers.

### Adding watches

- **From the known addresses**: type in the **Search:** box (for example `HP`, `Gold`, `Hero` or `Map`). The list below shows matching labels, categories or addresses; double-click one to add it.
- **A whole category**: pick a category in the drop-down next to the search box and click **+ Category**.
- **By hand**: type the address in hex in the address box (for example `7E14CF`), a label next to it if you like, pick the size and click **+ Add**.
- **From the Disassembler**: right-click a line there and pick **Add to Watchlist**. See [Disassembler](disassembler).

The sizes are **U8** (one byte), **U16** (two bytes), **U32** (four bytes), **S8** and **S16** (one or two bytes that can be negative).

### Known addresses (RAM names)

The known addresses depend on the game of the open ROM:

- **Lufia 1**: System, Battle, Inventory, Party, and the Hero, Lufia, Aguro and Jerin (HP, MP, stats and more), checked against PAR codes and save research.
- **Lufia II**: Map (current map, hero position, world map position), Inventory (gold, the first item slots), Maxim (level, HP, MP, stats, weapon, IP gauge) and Battle (monster values, from notes made on the German game).

Labels you save with **Save** go under the **Custom** category and show for both games. They are kept in `custom_addresses.json` in Lufia Forge's settings folder (`%APPDATA%\LufiaForge`).

> Note: the watchlist starts with a few watches for the open game: for Lufia 1 the Hero's HP, MP, gold, experience and stats, for Lufia II Maxim's HP, MP and level, the gold, the map and the hero's position. The watchlist itself isn't saved; use **Save** for addresses you want back next time.

## Search

Search finds the address where the game keeps a value you can see on screen, like a cheat finder.

1. Type the value you see in the value box (decimal, or hex starting with `$` or `0x`) and pick its size.
2. Click **First**. Every WRAM address holding that value is listed.
3. Change the value in the game (spend some gold, take a hit), type the new value and click **Next**. Only the addresses that now hold the new value stay.
4. Repeat until a few are left, then click **+Watch** on a result to put it on the watchlist.

**Reset** clears the search. The search compares exact values only. Up to 500 results are shown at a time; with more, the message tells you to keep using **Next**. Searching needs BizHawk connected.

> Tip: gold in Lufia 1 is three bytes at `$7E14CF`; a **U16** search finds its low two bytes, which is enough for amounts under 65536.
