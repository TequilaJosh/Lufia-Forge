# Disassembler

The **Disassembler** tab turns the game's machine code (65816, the SNES processor) back into readable instructions, so you can study how the game does something before you change it. You can follow jumps, name routines with bookmarks, mark tables as data, find out who calls a routine, and, with BizHawk running, watch the code the game is running right now. It works with both Lufia 1 and Lufia II. It only reads the ROM: nothing here changes your project.

![The Disassembler with its toolbar, the code listing and the Bookmarks and Cross Reference panels](images/disassembler.png)

## How the page is laid out

- Two toolbar rows at the top: the address and decoding settings, then the live-PC and cross-reference tools.
- The code listing in the middle, with the columns **Address**, **Bytes**, **Mnem** (the instruction), **Operand** and **Comment**.
- On the right, **Bookmarks** above and **Cross Reference** below. Drag the splitters to resize them.
- The status bar at the bottom says what the last action did.

The listing and the side panels can each pop out into their own window (hover over one and click its small pop-out button), handy on a second screen.

## Disassembling code

1. Type an address in **Address:**. It takes a SNES address (`$808000`) or a hex number (`0x808000`); a plain number is read as hex too. When a ROM opens, the box is filled with the address the game starts at (its reset vector).
2. **Bytes:** is how many ROM bytes to decode, in hex (default `0x200`).
3. Set **M (8-bit acc)** and **X (8-bit idx)** to the processor's register sizes at that spot (ticked = 8-bit, the default). Many instructions are a byte longer in 16-bit mode, so the wrong setting makes everything after the first such instruction come out wrong.
4. Click **Disassemble**.

Decoding goes on until the byte count runs out or it reaches an instruction that ends a routine (a return or a break). `REP` and `SEP` instructions change the register sizes, and the listing follows them; their comment shows the new sizes (for example `; M=0 X=1 after this`). Other ways of changing the sizes, like `PLP`, aren't followed.

![The game's start-up code decoded from the reset vector, with the first line selected](images/disassembler-listing.png)

Hover over a line to see how many cycles it takes.

> Tip: if the listing turns to nonsense halfway, either the M / X setting is wrong for that spot or you've run into a data table. Try the other setting, or mark the table as data (see below).

## Moving around

- A jump or call whose target can be read from the bytes has its operand underlined. Double-click the line, or right-click it and pick **Follow Jump Target**, to go there.
- **Back** and **Fwd** step through the places you've been, like a web browser.
- Clicking an entry in the **Cross Reference** panel, or double-clicking a bookmark, also takes you there.

## The right-click menu

Right-click a line in the listing for:

- **Follow Jump Target**: go to where the instruction jumps or calls.
- **Add Bookmark...**: bookmark this address (see below).
- **Add to Watchlist**: sends an address to the [Memory Monitor](memory-monitor) watchlist. If the operand names a RAM address (`$7Exxxx`, `$7Fxxxx`, or `$0000`-`$1FFF`), that address is watched; otherwise the instruction's own address. The label is the instruction itself, so you can tell where it came from.
- **Mark as Data**: the bytes of this line are data, not code.
- **Copy Line** and **Copy Address**: copy to the clipboard.

## Bookmarks

A bookmark gives an address a name. Its name shows in the **Comment** column wherever that address appears in the listing, and in the cross-reference lists.

1. Select a line in the listing.
2. Type a name in the box at the bottom of the **Bookmarks** panel and click **+** (or use **Add Bookmark...** from the right-click menu, which takes the same name).
3. With the box empty, the name is `sub_` and the address, like `sub_808000`.

Double-click a bookmark to go to it. Right-click it for **Navigate to Address** and **Remove Bookmark**.

Bookmarks are saved as you make them, in a file next to your project named after it: `<project>.lfbookmarks.json`. They go along when you use **Save Project As**, and a `.lfbookmarks.json` file kept next to a ROM comes along when you start a new project from that ROM. See [Projects](projects).

## Marking data

Tables of numbers in the middle of code decode as garbage instructions. Right-click the first line of a table and pick **Mark as Data**: the listing is decoded again, and those bytes show as data lines (8 bytes a line) in a different colour.

- Mark the next line too to grow the region; regions right next to each other join up.
- A data region is kept as a red bookmark named `DATA_` and the address. Remove that bookmark to undo the mark.
- The cross-reference search skips marked data, so marking tables also removes false hits there.

## Cross reference

Click **Build XRef...** to scan the whole ROM for jumps and calls (a progress bar shows while it works). When **XRef ready** shows, selecting a line fills the **Cross Reference** panel:

- **Called from:** every place that jumps to or calls this address.
- **Calls to:** where this instruction jumps or calls.

It's a best guess: data that happens to look like a jump gives false hits, and jumps whose target depends on RAM or registers (like `JMP ($1234,X)`) can't be followed. The status bar says how many of those there are. The index is cleared when another ROM is opened.

## Following the running game

With BizHawk running in the [Memory Monitor](memory-monitor) and its Lufia Forge Monitor tool open, the toolbar shows **PC:** with the address the game is running right now, and that line is highlighted in the listing.

- **Follow PC**: when the game runs outside the listed code, the listing is decoded again around it, using the processor's real M and X sizes at that moment.
- **Auto-scroll**: keeps the highlighted line in view.

Code running from RAM isn't followed. The program counter needs a BizHawk core that reports CPU registers (BSNES); with Snes9x the Lufia Forge Monitor tool says the PC is unavailable.

## Exporting

**Export .asm** saves the lines now in the listing as a text file (.asm or .txt), with addresses, bytes, instructions, comments and cycle counts.
