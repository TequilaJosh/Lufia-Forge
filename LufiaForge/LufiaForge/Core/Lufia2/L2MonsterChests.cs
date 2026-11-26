namespace LufiaForge.Core.Lufia2;

// monster-in-a-box chests: opening certain chests starts a story battle first, then the chest gives its item as usual
// (an idea from beyond chaos). read from the game's code 2026-11-22:
// - $8E:C05F (open treasure, from pressing A facing a treasure spot) reaches $8E:C153 with X = the chest record. when
//   the opened flag is clear it does LDA $58 (the spot) / STA $7FD4EE at $8E:C162, then gives the item ($8E:C1DE)
// - $83:83EB (a field monster's battle, JSL/RTL) waits for the redraws, plays song 18, runs the battle
//   ($83:845B: story battle $7FF8A4 when $7FF8A3 = FF), restarts the game when the party lost, fades back in. event
//   53 does the same with $0BBB copied to $7FD4F7 first
// the hook: those 6 bytes at $8E:C162 become a JSL to our code (and 2 NOPs). it looks (map $05AC, spot $58) up in our
// table and, when found, fights the battle, then puts back $8B (the record) and $58 and reads the chest's flag again
// ($8E:C338, the battle uses that RAM), and does the 2 instructions it took the place of
// the block: "LF2MC", version, entry count, code at +10, table at +80 (map, spot, battle; FF ends)
public static class L2MonsterChests
{
    private const string Magic = "LF2MC";
    private const int Version = 1, CodeAt = 0x10, TableAt = 0x80, MaxEntries = 0xA0, BlockSize = TableAt + MaxEntries * 3 + 1;
    private const int Site = 0x74162;   // $8E:C162
    private static readonly byte[] Original = { 0xA5, 0x58, 0x8F, 0xEE, 0xD4, 0x7F };

    public sealed record Entry(int Map, int Spot, int Battle);

    // file offset of our block, or -1
    public static int Block(RomBuffer rom)
    {
        if (!rom.IsLufia2 || rom.Length <= Site + 6 || rom.ReadByte(Site) != 0x22) return -1;
        int block = L2Rom.SnesToFile((int)rom.ReadUInt24Le(Site + 1)) - CodeAt;
        return block >= 0 && block + BlockSize <= rom.Length && System.Text.Encoding.ASCII.GetString(rom.ReadBytes(block, Magic.Length)) == Magic ? block : -1;
    }

    public static bool IsIn(RomBuffer rom) => Block(rom) >= 0;

    // why the hook can't go in, or null
    public static string? CantInstall(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "Only Lufia II has this.";
        if (IsIn(rom)) return null;
        return rom.ReadBytes(Site, Original.Length).SequenceEqual(Original) ? null : "This ROM's chest code isn't the US game's where the hook goes.";
    }

    public static List<Entry> Entries(RomBuffer rom)
    {
        var list = new List<Entry>();
        int block = Block(rom);
        if (block < 0) return list;
        for (int i = 0; i < MaxEntries; i++)
        {
            int at = block + TableAt + i * 3;
            if (rom.ReadByte(at) == 0xFF) break;
            list.Add(new Entry(rom.ReadByte(at), rom.ReadByte(at + 1), rom.ReadByte(at + 2)));
        }
        return list;
    }

    // puts the hook in (once) and writes the table
    public static void Set(RomBuffer rom, IReadOnlyList<Entry> entries)
    {
        if (CantInstall(rom) is string why) throw new InvalidOperationException(why);
        if (entries.Count > MaxEntries) throw new InvalidOperationException($"At most {MaxEntries} monster chests.");
        if (entries.Any(e => e.Map is < 0 or > 0xFE || e.Spot is < 0 or > 0x1F || e.Battle is < 0 or > 0xFF)) throw new ArgumentException("A monster chest's map, spot or battle is out of range.");
        int block = Block(rom);
        if (block < 0)
        {
            block = L2Rom.Allocate(rom, BlockSize);
            rom.WriteBytes(block, new byte[BlockSize]);
            rom.WriteBytes(block, System.Text.Encoding.ASCII.GetBytes(Magic));
            rom.WriteByte(block + 5, Version);
            rom.WriteBytes(block + CodeAt, Code(L2Rom.FileToSnes(block + TableAt)));
            int snes = L2Rom.FileToSnes(block + CodeAt);
            rom.WriteBytes(Site, new byte[] { 0x22, (byte)snes, (byte)(snes >> 8), (byte)(snes >> 16), 0xEA, 0xEA });
        }
        for (int i = 0; i < entries.Count; i++)
            rom.WriteBytes(block + TableAt + i * 3, new[] { (byte)entries[i].Map, (byte)entries[i].Spot, (byte)entries[i].Battle });
        rom.WriteByte(block + TableAt + entries.Count * 3, 0xFF);
        rom.WriteByte(block + 6, (byte)entries.Count);
    }

    // the hook's code (A 8-bit, X/Y 16-bit on entry, D = 0)
    private static byte[] Code(int table)
    {
        var a = new Asm();
        byte T0 = (byte)table, T1 = (byte)(table >> 8), T2 = (byte)(table >> 16);
        int t1 = table + 1, t2 = table + 2;
        a.B(0x08, 0xE2, 0x20, 0xC2, 0x10);          // PHP / SEP #$20 / REP #$10
        a.B(0xA5, 0x58, 0x48);                      // LDA $58 / PHA        (the spot)
        a.B(0xA6, 0x8B, 0xDA);                      // LDX $8B / PHX        (the chest record)
        a.B(0xA2, 0x00, 0x00);                      // LDX #0
        a.Label("loop");
        a.B(0xBF, T0, T1, T2);                      // LDA table,X          (map, FF = the end)
        a.B(0xC9, 0xFF); a.Branch(0xF0, "none");    // CMP #$FF / BEQ none
        a.B(0xCF, 0xAC, 0x05, 0x7E); a.Branch(0xD0, "next");   // CMP $7E05AC / BNE next
        a.B(0xBF, (byte)t1, (byte)(t1 >> 8), (byte)(t1 >> 16));   // LDA table+1,X (spot)
        a.B(0xC3, 0x03); a.Branch(0xD0, "next");    // CMP 3,S / BNE next
        a.B(0xBF, (byte)t2, (byte)(t2 >> 8), (byte)(t2 >> 16));   // LDA table+2,X (battle)
        a.B(0x8F, 0xA4, 0xF8, 0x7F);                // STA $7FF8A4 (the story battle)
        a.B(0xAF, 0xBB, 0x0B, 0x7E, 0x8F, 0xF7, 0xD4, 0x7F);      // LDA $7E0BBB / STA $7FD4F7 (like event 53)
        a.B(0xA9, 0xFF, 0x8F, 0xA3, 0xF8, 0x7F);    // LDA #$FF / STA $7FF8A3 (no field monster)
        a.B(0x22, 0xEB, 0x83, 0x83);                // JSL $8383EB (the battle, game over when lost)
        a.B(0xE2, 0x20, 0xC2, 0x10);                // SEP #$20 / REP #$10
        a.B(0xFA, 0x86, 0x8B);                      // PLX / STX $8B
        a.B(0x22, 0x38, 0xC3, 0x8E);                // JSL $8EC338 (the chest's flag again)
        a.B(0x68, 0x85, 0x58);                      // PLA / STA $58
        a.Branch(0x80, "tail");                     // BRA tail
        a.Label("next");
        a.B(0xE8, 0xE8, 0xE8); a.Branch(0x80, "loop");   // INX x3 / BRA loop
        a.Label("none");
        a.B(0xFA, 0x68);                            // PLX / PLA
        a.Label("tail");
        a.B(0xA5, 0x58, 0x8F, 0xEE, 0xD4, 0x7F);    // LDA $58 / STA $7FD4EE (what the hook took the place of)
        a.B(0x28, 0x6B);                            // PLP / RTL
        return a.Done();
    }

    // a few bytes with 8-bit branches to labels
    private sealed class Asm
    {
        private readonly List<byte> _bytes = new();
        private readonly Dictionary<string, int> _labels = new();
        private readonly List<(int At, string Label)> _branches = new();
        public void B(params byte[] bytes) => _bytes.AddRange(bytes);
        public void Label(string name) => _labels[name] = _bytes.Count;
        public void Branch(byte op, string label) { _bytes.Add(op); _branches.Add((_bytes.Count, label)); _bytes.Add(0); }
        public byte[] Done()
        {
            foreach (var (at, label) in _branches)
            {
                int offset = _labels[label] - (at + 1);
                if (offset is < -128 or > 127) throw new InvalidOperationException("branch too far");
                _bytes[at] = (byte)(sbyte)offset;
            }
            return _bytes.ToArray();
        }
    }
}
