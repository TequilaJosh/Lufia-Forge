namespace LufiaForge.Core.Lufia2;

// more than one world map. the game already keeps a world number at $7E:09EA (0 the surface, 1 the sea floor, 2 the
// world map scenes) and an 18-byte record per world at $86:CE32 (tiles file, map file, map info number, palette, big
// blocks, small blocks, extra palette, WorldMapSelectWorld $86:CDF5 puts its offset in $09EB). bank $86 has no room
// for more records, so the surface world's reads get hooked instead: while event counter 0F ($7E:07AD) holds a world
// number 1-n, the surface uses that world's map file, big block table, battle zones and map info (its own exits: town
// entrances, the gate), and skips lufia 2's story changes to the map ($86:AE4D, they're lufia 2's places). everything
// else (tiles, small blocks, palettes, walking, ships) stays the surface's, so every world is drawn with lufia 2's
// blocks.
//
// the worlds join through gates: a shrine on each world leads to the hall of worlds (a blank map), whose edges lead
// to each world's gate. a map exit puts the party on the world map at its x, y ($05B0 / $05B1), so the world gets
// picked by where the party arrives: arriving on a gate's tile sets counter 0F to its world (lufia 2's own gate gives
// 0). an event can't do it, command 16 to map 00 only sets x ($80:A2BA)
//
// hooks (bank $86, checked against the US rom):
// - $CE09 (15 bytes) LDY $CE3B,X ... STA $E5: the big block table pointer ($DF / $E3, bank $E1 / $E5)
// - $CD11 (8 bytes) LDX $09EB / LDY $CE34,X / STY $54: the map file
// - $CD29 (5 bytes) LDA $09EA / BNE: the battle zones (file 193 for lufia 2, a copy from the rom for the others)
// - $9F37 (11 bytes, A 16-bit) the map info number times 3 (WorldMapExitList)
// - $AE4D (8 bytes) LDA $09EA / BNE / LDY #0: no story changes on the other worlds
// the code, the world list and the gate list live in one "LF2WX" block in the added space
public static class L2Worlds
{
    public const int Counter = 0x0F, CounterRam = 0x7E079E + Counter;
    // file ids the game leaves unused (its files end at 2A8, new maps start at 2B0), in the LF2MX file table
    public const int FirstFile = 0x2A9, MaxWorlds = 7;
    public const int GateExitId = 0x60;
    private const string Magic = "LF2WX";
    private const int EntriesAt = 0x10, EntrySize = 0x20, HomeAt = 0x110, CodeAt = 0x120, BlockSize = 0x600;

    private static readonly (int At, byte[] Original)[] Sites =
    {
        (0x34E09, new byte[] { 0xBC, 0x3B, 0xCE, 0x84, 0xDF, 0x84, 0xE3, 0xBD, 0x3D, 0xCE, 0x85, 0xE1, 0x1A, 0x85, 0xE5 }),
        (0x34D11, new byte[] { 0xAE, 0xEB, 0x09, 0xBC, 0x34, 0xCE, 0x84, 0x54 }),
        (0x34D29, new byte[] { 0xAD, 0xEA, 0x09, 0xD0, 0x12 }),
        (0x31F37, new byte[] { 0xAC, 0xEB, 0x09, 0xB9, 0x36, 0xCE, 0x0A, 0x79, 0x36, 0xCE, 0xAA }),
        (0x32E4D, new byte[] { 0xAD, 0xEA, 0x09, 0xD0, 0x44, 0xA0, 0x00, 0x00 }),
    };

    // one more world: its name, map file, big block table (each 4 small blocks: top left, top right, bottom left,
    // bottom right), battle zones (64 x 64), the map whose info holds its exits, and its gate (top left tile)
    public sealed record World(string Name, int FileId, int TableAt, int BlockCount, int ZonesAt, int InfoMap, int GateX, int GateY);

    // the world map file of world n (0 = lufia 2's)
    public static int FileOf(int world) => world == 0 ? L2WorldMap.MapFile : FirstFile + world - 1;

    // the block, found from the first hook: it jumps to the first entry of the code's jump table
    public static int Block(RomBuffer rom)
    {
        if (rom.ReadByte(Sites[0].At) != 0x22) return -1;
        int at = L2Rom.SnesToFile((int)rom.ReadUInt24Le(Sites[0].At + 1)) - CodeAt;
        if (at < 0 || at + 8 > rom.Length) return -1;
        return rom.ReadByte(at) == 'L' && rom.ReadByte(at + 1) == 'F' && rom.ReadByte(at + 2) == '2' && rom.ReadByte(at + 3) == 'W' && rom.ReadByte(at + 4) == 'X' ? at : -1;
    }

    public static bool IsInstalled(RomBuffer rom) => Block(rom) >= 0;

    // the worlds after lufia 2's (empty if none)
    public static List<World> Read(RomBuffer rom)
    {
        var list = new List<World>();
        int block = Block(rom);
        if (block < 0) return list;
        int count = rom.ReadByte(block + 6);
        for (int i = 0; i < count; i++)
        {
            int e = block + EntriesAt + i * EntrySize;
            string name = new string(rom.ReadBytes(e + 14, 18).TakeWhile(c => c != 0).Select(c => (char)c).ToArray());
            list.Add(new World(name, rom.ReadUInt16Le(e), (int)rom.ReadUInt24Le(e + 2), rom.ReadUInt16Le(e + 5), (int)rom.ReadUInt24Le(e + 7),
                rom.ReadByte(e + 10), rom.ReadByte(e + 11), rom.ReadByte(e + 12)));
        }
        return list;
    }

    // which world map a map number stands for in the editor: 0 for the world map, n for the map holding world n's
    // entrances, -1 for any other map
    public static int WorldOf(RomBuffer rom, int map)
    {
        if (map == 0) return 0;
        if (map < L2NewMaps.GameCount) return -1;
        var worlds = Read(rom);
        int i = worlds.FindIndex(w => w.InfoMap == map);
        return i < 0 ? -1 : i + 1;
    }

    // lufia 2's own gate (x, y) and the hall of worlds map, or null
    public static (int GateX, int GateY, int Hall)? Home(RomBuffer rom)
    {
        int block = Block(rom);
        if (block < 0) return null;
        return (rom.ReadByte(block + HomeAt), rom.ReadByte(block + HomeAt + 1), rom.ReadByte(block + HomeAt + 3));
    }

    // the parts the editor reads world n with (0 = lufia 2's)
    public static L2WorldMap.Parts PartsOf(RomBuffer rom, int world)
    {
        if (world == 0) return L2WorldMap.World;
        var w = Read(rom)[world - 1];
        return L2WorldMap.World with { MapFile = w.FileId, BigBlocks = w.TableAt };
    }

    // writes the world list, the gates and the code, and puts the hooks in. lufia 2's gate at (homeX, homeY)
    public static void Write(RomBuffer rom, IReadOnlyList<World> worlds, int homeX, int homeY, int hall)
    {
        if (worlds.Count > MaxWorlds) throw new InvalidOperationException($"At most {MaxWorlds} more worlds.");
        foreach (var (at, original) in Sites)
        {
            byte first = rom.ReadByte(at);
            if (first != 0x22 && !rom.ReadBytes(at, original.Length).AsSpan().SequenceEqual(original))
                throw new InvalidOperationException("This ROM's world map code isn't the US game's, so more worlds can't be added.");
        }
        int block = Block(rom);
        if (block < 0) block = L2Rom.Allocate(rom, BlockSize);
        var data = new byte[BlockSize];
        System.Text.Encoding.ASCII.GetBytes(Magic).CopyTo(data, 0);
        data[5] = 1;
        data[6] = (byte)worlds.Count;
        for (int i = 0; i < worlds.Count; i++)
        {
            var w = worlds[i];
            int e = EntriesAt + i * EntrySize;
            data[e] = (byte)w.FileId; data[e + 1] = (byte)(w.FileId >> 8);
            data[e + 2] = (byte)w.TableAt; data[e + 3] = (byte)(w.TableAt >> 8); data[e + 4] = (byte)(w.TableAt >> 16);
            data[e + 5] = (byte)w.BlockCount; data[e + 6] = (byte)(w.BlockCount >> 8);
            data[e + 7] = (byte)w.ZonesAt; data[e + 8] = (byte)(w.ZonesAt >> 8); data[e + 9] = (byte)(w.ZonesAt >> 16);
            data[e + 10] = (byte)w.InfoMap; data[e + 11] = (byte)w.GateX; data[e + 12] = (byte)w.GateY; data[e + 13] = GateExitId;
            var name = System.Text.Encoding.ASCII.GetBytes(w.Name);
            Array.Copy(name, 0, data, e + 14, Math.Min(17, name.Length));
        }
        data[HomeAt] = (byte)homeX; data[HomeAt + 1] = (byte)homeY; data[HomeAt + 2] = GateExitId; data[HomeAt + 3] = (byte)hall;
        int codeSnes = L2Rom.FileToSnes(block + CodeAt);
        var code = Code(codeSnes, worlds, homeX, homeY, out var entries);
        if (CodeAt + code.Length > BlockSize) throw new InvalidOperationException("The world code doesn't fit its block.");
        code.CopyTo(data, CodeAt);
        rom.WriteBytes(block, data);
        // the hooks: JSL to each entry, the rest of the replaced bytes skipped
        byte[] Jsl(int target) => new byte[] { 0x22, (byte)target, (byte)(target >> 8), (byte)(target >> 16) };
        rom.WriteBytes(Sites[0].At, Jsl(entries[0]).Concat(new byte[] { 0x80, 0x09 }).Concat(Enumerable.Repeat((byte)0xEA, 9)).ToArray());
        rom.WriteBytes(Sites[1].At, Jsl(entries[1]).Concat(Enumerable.Repeat((byte)0xEA, 4)).ToArray());
        rom.WriteBytes(Sites[2].At, Jsl(entries[2]).Concat(new byte[] { 0x60 }).ToArray());
        rom.WriteBytes(Sites[3].At, Jsl(entries[3]).Concat(Enumerable.Repeat((byte)0xEA, 7)).ToArray());
        rom.WriteBytes(Sites[4].At, Jsl(entries[4]).Concat(new byte[] { 0xD0, 0x43, 0xEA, 0xEA }).ToArray());
    }

    // puts the original code back (the worlds' data stays, unused)
    public static void Remove(RomBuffer rom)
    {
        foreach (var (at, original) in Sites) rom.WriteBytes(at, original);
    }

    // a tiny 65816 assembler: bytes, labels and 8-bit branches, JSR / JMP within the block
    private sealed class Asm
    {
        public readonly List<byte> Bytes = new();
        private readonly Dictionary<string, int> _labels = new();
        private readonly List<(int At, string Label, bool Relative)> _fixups = new();
        private readonly int _base;
        public Asm(int baseSnes) => _base = baseSnes;
        public int Here => _base + Bytes.Count;
        public Asm B(params int[] b) { foreach (var x in b) Bytes.Add((byte)x); return this; }
        public Asm Label(string name) { _labels[name] = Bytes.Count; return this; }
        public Asm Branch(int op, string label) { Bytes.Add((byte)op); _fixups.Add((Bytes.Count, label, true)); Bytes.Add(0); return this; }
        public Asm Abs(int op, string label) { Bytes.Add((byte)op); _fixups.Add((Bytes.Count, label, false)); Bytes.Add(0); Bytes.Add(0); return this; }
        public Asm Long(int op, int address) => B(op, address & 0xFF, address >> 8 & 0xFF, address >> 16 & 0xFF);
        public Asm Imm16(int op, int value) => B(op, value & 0xFF, value >> 8 & 0xFF);
        public byte[] Done()
        {
            foreach (var (at, label, rel) in _fixups)
            {
                int target = _labels[label];
                if (rel)
                {
                    int d = target - (at + 1);
                    if (d < -128 || d > 127) throw new InvalidOperationException("branch too far: " + label);
                    Bytes[at] = (byte)d;
                }
                else { int a = (_base + target) & 0xFFFF; Bytes[at] = (byte)a; Bytes[at + 1] = (byte)(a >> 8); }
            }
            return Bytes.ToArray();
        }
    }

    private const int LDA_LONG = 0xAF, STA_LONG = 0x8F, LDA_IMM = 0xA9, CMP_IMM = 0xC9, BNE = 0xD0, BEQ = 0xF0, BCS = 0xB0, BRA = 0x80,
        JSR = 0x20, RTS = 0x60, RTL = 0x6B;

    // entries: big blocks, map file, zones, map info, story changes
    private static byte[] Code(int baseSnes, IReadOnlyList<World> worlds, int homeX, int homeY, out int[] entries)
    {
        var a = new Asm(baseSnes);
        int n = worlds.Count;
        // a jump table first, so the hooks always land at the block's start + CodeAt + 3 k (Block finds it from there)
        for (int k = 0; k < 5; k++) a.Abs(0x4C, $"h{k}");
        // getv (A 8-bit, keeps X and Y): arriving on a gate's tile sets counter 0F to its world. then A = the world
        // the surface shows (0 = lufia 2's, also for the sea floor and the scenes), Z set when 0
        a.Label("getv");
        var gates = new List<(int X, int Y, int W)> { (homeX, homeY, 0) };
        for (int i = 0; i < n; i++) gates.Add((worlds[i].GateX, worlds[i].GateY, i + 1));
        for (int g = 0; g < gates.Count; g++)
        {
            a.Long(LDA_LONG, 0x7E05B0).B(CMP_IMM, gates[g].X).Branch(BNE, $"g{g}")
             .Long(LDA_LONG, 0x7E05B1).B(CMP_IMM, gates[g].Y).Branch(BNE, $"g{g}")
             .B(LDA_IMM, gates[g].W).Long(STA_LONG, CounterRam).Label($"g{g}");
        }
        a.Long(LDA_LONG, 0x7E09EA).Branch(BNE, "zero")
         .Long(LDA_LONG, CounterRam).B(CMP_IMM, n + 1).Branch(BCS, "zero")
         .Long(LDA_LONG, CounterRam).B(RTS)
         .Label("zero").B(LDA_IMM, 0).B(RTS);

        // big block table: Y = address, A = bank, then stored like the game does
        a.Label("h0");
        a.Abs(JSR, "getv").Branch(BEQ, "bo");
        for (int i = 0; i < n; i++)
        {
            int snes = L2Rom.FileToSnes(worlds[i].TableAt);
            a.B(CMP_IMM, i + 1).Branch(BNE, $"b{i}").Imm16(0xA0, snes & 0xFFFF).B(LDA_IMM, snes >> 16).Branch(BRA, "bs").Label($"b{i}");
        }
        a.Label("bo").B(0xBC, 0x3B, 0xCE).B(0xBD, 0x3D, 0xCE)            // LDY $CE3B,X / LDA $CE3D,X
         .Label("bs").B(0x84, 0xDF, 0x84, 0xE3, 0x85, 0xE1, 0x1A, 0x85, 0xE5, RTL);

        // map file: Y = file id, stored in $54
        a.Label("h1");
        a.B(0xAE, 0xEB, 0x09).Abs(JSR, "getv").Branch(BEQ, "fo");          // LDX $09EB
        for (int i = 0; i < n; i++) a.B(CMP_IMM, i + 1).Branch(BNE, $"f{i}").Imm16(0xA0, worlds[i].FileId).Branch(BRA, "fs").Label($"f{i}");
        a.Label("fo").B(0xBC, 0x34, 0xCE).Label("fs").B(0x84, 0x54, RTL);  // LDY $CE34,X / STY $54

        // battle zones: the surface only. lufia 2's from file 193, the others copied from the rom (4 KB to $7F:E000)
        a.Label("h2");
        a.Long(LDA_LONG, 0x7E09EA).Branch(BNE, "zd").Abs(JSR, "getv").Branch(BEQ, "zo");
        for (int i = 0; i < n; i++)
        {
            int snes = L2Rom.FileToSnes(worlds[i].ZonesAt);
            a.B(CMP_IMM, i + 1).Branch(BNE, $"z{i}")
             .B(0x8B, 0xC2, 0x20).Imm16(LDA_IMM, 0x0FFF).Imm16(0xA2, snes & 0xFFFF).Imm16(0xA0, 0xE000)   // PHB / REP #$20 / LDA / LDX / LDY
             .B(0x54, 0x7F, snes >> 16).B(0xE2, 0x20, 0xAB, RTL).Label($"z{i}");                              // MVN / SEP #$20 / PLB
        }
        a.Label("zo").Imm16(0xA2, 0x0193).B(0x86, 0x54).Imm16(0xA2, 0xE000).B(0x86, 0x60).B(LDA_IMM, 0x7F).B(0x85, 0x62)
         .Long(0x22, 0x808E9D).Label("zd").B(RTL);

        // map info (A 16-bit on entry and exit): X = info number times 3
        a.Label("h3");
        a.B(0xAC, 0xEB, 0x09).B(0xE2, 0x20).Abs(JSR, "getv").B(0xC2, 0x20).Imm16(0x29, 0x00FF).Branch(BEQ, "io");   // LDY $09EB / SEP / getv / REP / AND
        for (int i = 0; i < n; i++) a.Imm16(CMP_IMM, i + 1).Branch(BNE, $"i{i}").Imm16(LDA_IMM, worlds[i].InfoMap * 3).Branch(BRA, "is").Label($"i{i}");
        a.Label("io").B(0xB9, 0x36, 0xCE, 0x0A, 0x18, 0x79, 0x36, 0xCE)    // LDA $CE36,Y / ASL / CLC / ADC $CE36,Y
         .Label("is").B(0xAA, RTL);                                          // TAX

        // story changes: Z clear (skip them) on the sea floor, the scenes and the other worlds. Y = 0 like before
        a.Label("h4");
        a.Imm16(0xA0, 0x0000).Long(LDA_LONG, 0x7E09EA).Branch(BNE, "sd").Abs(JSR, "getv").Label("sd").B(RTL);

        entries = Enumerable.Range(0, 5).Select(k => baseSnes + k * 3).ToArray();
        return a.Done();
    }
}
