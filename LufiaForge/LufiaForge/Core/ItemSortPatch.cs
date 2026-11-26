using LufiaForge.Core.Battle;
using LufiaForge.Core.Maps;

namespace LufiaForge.Core;

// lufia 1: press X in the items list of the field menu to sort the bag. the bag is 60 slots at $14F7 (item, count),
// the menu draws it straight from there. every menu button goes through one dispatch at $00:CEDE: Y = the button x 2
// (A 0, X 1, B 2, L 3, R 4, up 5, down 6, left 7, right 8), ($1F) = the menu's tables (the field menu's are at $AF4A),
// $16 = its state x 2 (state 8 = the cursor in the items list, where X does nothing in the game: it goes to the RTS
// at $9F17). we hook the dispatch: X in that state sorts the bag, then goes to that same RTS, so the menu draws the
// list again on its own.
// the order: each item gets a category from its record (equipment by its slot, the rest by its type), the categories
// come in the order the user picked, items in a category by number. empty slots go to the end
//   $00:CEDE  22 Hook EA EA   (was LDA ($1F),Y / TAY / LDA ($16),Y / TAY)
// block: "LFIS", version, the category order (10 bytes), a rank per item (256 bytes), the code
public static class ItemSortPatch
{
    public const int SpaceId = 47;
    private const int Site = 0x4EDE;   // $00:CEDE
    private static readonly byte[] Original = { 0xB1, 0x1F, 0xA8, 0xB1, 0x16, 0xA8 };
    private static readonly byte[] Magic = "LFIS"u8.ToArray();
    private const byte Version = 1;
    private const int OrderAt = 5, RankAt = OrderAt + CategoryCount, CodeAt = RankAt + 256;

    public const int CategoryCount = 10;
    public static readonly string[] Categories =
    {
        "Usable anywhere", "Battle only", "Field only", "Weapons", "Armor", "Shields", "Helmets", "Shoes", "Rings and jewels", "Other (story items)",
    };
    public static readonly int[] DefaultOrder = Enumerable.Range(0, CategoryCount).ToArray();

    private static int FileOffset(int snesAddress) => (snesAddress >> 16 & 0x7F) * 0x8000 + (snesAddress & 0x7FFF);
    private static int SnesAddress(int fileOffset) => (fileOffset / 0x8000 | 0x80) << 16 | (fileOffset % 0x8000 | 0x8000);

    // the item's category: equipment by its slot (+0D 1-6), the rest by its type (+0C: C1 in and out of battle,
    // 81 in battle, 41 out of battle)
    public static int CategoryOf(RomBuffer rom, int item)
    {
        int record = ItemTable.RecordOffset(rom, item);
        int slot = rom.ReadByte(record + 13);
        if (slot is >= 1 and <= 6) return 2 + slot;
        return rom.ReadByte(record + 12) switch { 0xC1 => 0, 0x81 => 1, 0x41 => 2, _ => 9 };
    }

    private static string Source(int rankSnes) => $$"""
        Hook:                       ; $00:CEDE, M = X = 16, Y = the button x 2
            CPY.w #$0002            ; X
            BNE .plain
            LDA $1F
            CMP.w #$AF4A            ; the field menu
            BNE .plain
            LDA $16
            CMP.w #$0010            ; the cursor in the items list
            BNE .plain
            JSR Sort
            LDY.w #$9F17            ; the game's do-nothing handler (an RTS), the menu draws the list again after it
            RTL
        .plain
            LDA ($1F),y             ; (replaced) this button's handler in this state
            TAY
            LDA ($16),y
            TAY
            RTL

        Sort:                       ; insertion sort of the 60 slots by Key (stable)
            PHP
            REP #$30
            LDY.w #$0002
        .next
            LDA $14F7,y
            PHA                     ; the slot being placed at $03,s
            JSR Key
            PHA                     ; its key at $01,s
            TYX
        .back
            CPX.w #$0000
            BEQ .put
            LDA $14F5,x
            JSR Key
            CMP $01,s
            BCC .put
            BEQ .put
            LDA $14F5,x             ; the one before goes after it
            STA $14F7,x
            DEX
            DEX
            BRA .back
        .put
            PLA
            PLA
            STA $14F7,x
            INY
            INY
            CPY.w #$0078
            BNE .next
            PLP
            RTS

        Key:                        ; A = a slot (item, count) -> category rank x 256 + item, FFFF when empty. keeps X, Y
            PHX
            TAX
            AND.w #$00FF
            BEQ .empty
            TXA
            AND.w #$FF00
            BEQ .empty
            TXA
            AND.w #$00FF
            TAX
            SEP #$20
            LDA ${{rankSnes:X6}},x
            XBA
            TXA
            REP #$20
            PLX
            RTS
        .empty
            LDA.w #$FFFF
            PLX
            RTS
        """;

    public static bool IsOriginal(RomBuffer rom) => !rom.IsLufia2 && rom.Length > Site + Original.Length && rom.ReadBytes(Site, Original.Length).SequenceEqual(Original);

    // file offset of the block, or -1
    private static int Block(RomBuffer rom)
    {
        if (rom.IsLufia2 || rom.Length <= Site + 4 || rom.ReadByte(Site) != 0x22) return -1;
        int block = FileOffset(rom.ReadByte(Site + 1) | rom.ReadByte(Site + 2) << 8 | rom.ReadByte(Site + 3) << 16) - CodeAt;
        return block >= 0 && block + CodeAt <= rom.Length && rom.ReadBytes(block, 4).SequenceEqual(Magic) ? block : -1;
    }

    public static bool IsApplied(RomBuffer rom) => Block(rom) >= 0;

    // the category order in the rom (the default when the patch isn't in)
    public static int[] ReadOrder(RomBuffer rom)
    {
        int block = Block(rom);
        if (block < 0) return (int[])DefaultOrder.Clone();
        var order = rom.ReadBytes(block + OrderAt, CategoryCount).Select(b => (int)b).ToArray();
        return IsValidOrder(order) ? order : (int[])DefaultOrder.Clone();
    }

    private static bool IsValidOrder(IReadOnlyList<int> order) => order.Count == CategoryCount && order.OrderBy(c => c).SequenceEqual(DefaultOrder);

    private static byte[] Ranks(RomBuffer rom, IReadOnlyList<int> order)
    {
        var rankOf = new int[CategoryCount];
        for (int i = 0; i < CategoryCount; i++) rankOf[order[i]] = i;
        var ranks = new byte[256];
        for (int item = 0; item < 256; item++)
        {
            int category;
            try { category = item < ItemTable.Count ? CategoryOf(rom, item) : 9; } catch (Exception) { category = 9; }
            ranks[item] = (byte)rankOf[category];
        }
        return ranks;
    }

    public static void Apply(RomBuffer rom, IReadOnlyList<int> order)
    {
        if (!IsValidOrder(order)) throw new ArgumentException("The sort order has to name each category once.");
        if (IsApplied(rom)) { SetOrder(rom, order); return; }
        if (!IsOriginal(rom)) throw new InvalidOperationException("The menu's button code at $00:CEDE isn't the game's (another patch changed it), so sorting can't be added safely.");
        if (rom.Length < MapWriter.ExpandedSize) rom.Expand(MapWriter.ExpandedSize);
        var freeSpace = ExpansionSpace.Load(rom);
        int size = CodeAt + new Asm65816().Source(Source(0x808000)).Build(0x808000).Length;
        int block = freeSpace.AllocateInOneBank(size, ExpansionSpace.Kind.Patch, SpaceId);
        freeSpace.Save();
        int blockSnes = SnesAddress(block);
        var code = new Asm65816().Source(Source(blockSnes + RankAt)).Build(blockSnes + CodeAt);
        rom.WriteBytes(block, Magic);
        rom.WriteByte(block + 4, Version);
        rom.WriteBytes(block + OrderAt, order.Select(c => (byte)c).ToArray());
        rom.WriteBytes(block + RankAt, Ranks(rom, order));
        rom.WriteBytes(block + CodeAt, code);
        int hook = blockSnes + CodeAt;
        rom.WriteBytes(Site, new byte[] { 0x22, (byte)hook, (byte)(hook >> 8), (byte)(hook >> 16), 0xEA, 0xEA });
        rom.FixChecksum();
    }

    public static void SetOrder(RomBuffer rom, IReadOnlyList<int> order)
    {
        int block = Block(rom);
        if (block < 0) return;
        if (!IsValidOrder(order)) throw new ArgumentException("The sort order has to name each category once.");
        rom.WriteBytes(block + OrderAt, order.Select(c => (byte)c).ToArray());
        Refresh(rom);
        rom.FixChecksum();
    }

    // items' categories follow their records: worked out again before saving or playing (written only if changed)
    public static void Refresh(RomBuffer rom)
    {
        int block = Block(rom);
        if (block < 0) return;
        var ranks = Ranks(rom, ReadOrder(rom));
        if (rom.ReadBytes(block + RankAt, 256).SequenceEqual(ranks)) return;
        rom.WriteBytes(block + RankAt, ranks);
        rom.FixChecksum();
    }

    public static void Remove(RomBuffer rom)
    {
        int block = Block(rom);
        if (block < 0) return;
        rom.WriteBytes(Site, Original);
        var freeSpace = ExpansionSpace.Load(rom);
        freeSpace.Free(block);
        freeSpace.Save();
        rom.FixChecksum();
    }
}
