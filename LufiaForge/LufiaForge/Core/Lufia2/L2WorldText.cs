namespace LufiaForge.Core.Lufia2;

// text on the world map. the game can't show any there: the world map is mode 7 (one layer, its map and tiles fill
// vram words $0000-$3FFF), and its only event, "when the map is shown" (+2 00), runs in one go before the screen fades
// in, so a text box in it freezes the game (checked in the game 2026-12-10, Artemis's project)
// this patch adds a world map event that runs a frame at a time once the world map shows: the event block's +2 list
// id 04 (the game never reads it). it runs when the party arrives on the world map (not after the menu), from the end
// of the world map's loop a few frames in (before that the loop hasn't set the view yet, the screen would show sea).
// its text shows in a box at the bottom of the screen with the world map above it:
// - the screen switches to mode 1 at the box's top line (hdma channel 3 on BGMODE). colours 1-3 (the text colours,
//   palette 0) are swapped for the field's on the three lines before it (hdma channel 5 on CGRAM), the nmi puts the
//   world's colours back every frame
// - bg3 (the text layer) lives in the vram the world map leaves free: letters at $6000 (the field's $1000), its map
//   at $7800 (the field's $0800). while the event runs, the game's vram uploads to $0800-$0BFF / $1000-$1FFF go there
//   ($80:884F queued ones, $80:882E tilemaps), others are dropped (they'd land in the mode 7 map or the sprites)
// - bg1 in mode 1 points at an empty map ($7C00, tile 0 at $7000 cleared). tm = bg1 + bg3 + obj (bg3 doesn't exist in
//   mode 7, so the map above doesn't change)
// - the box always sits at the bottom, centred ($80:C335, where the frame code picks its place)
// - the event runs through the field's own event engine ($80:9C72 each frame), so text, questions, music, sounds,
//   flags, counters, items and waits work. characters, the camera and map changes don't: the world map has none
// hooks: $86:91A8 (arriving: STZ $09EA / LDA $09E0), $86:9299 (the end of the loop: JSR $973E / JSR $974F),
// $80:882E, $80:884F, $80:C335
// ram $7F:FE40-$7F:FE71 (nothing of the game or our other lufia 2 patches uses it)
// the block: "LF2WT", version, code at +10
public static class L2WorldText
{
    private const string Magic = "LF2WT";
    private const int Version = 1, CodeAt = 0x10, BlockSize = 0x600;
    // the +2 list id of the world map event
    public const int EventId = 4;

    private const int Active = 0x7FFE40, Step = 0x7FFE41, Top = 0x7FFE42, Saved81 = 0x7FFE43, Saved1261 = 0x7FFE44,
        SavedHook = 0x7FFE45, Pending = 0x7FFE4A, Temp = 0x7FFE4B, Temp16 = 0x7FFE4C, LineSave = 0x7FFE4E, NmiTemp = 0x7FFE4F,
        ModeTable = 0x7FFE50, ColourTable = 0x7FFE58;
    public const int RamFrom = 0x7FFE40, RamTo = 0x7FFE71;

    private sealed record Site(int At, byte[] Original);
    private static readonly Site Fresh = new(0x311A8, new byte[] { 0x9C, 0xEA, 0x09, 0xAD, 0xE0, 0x09 });
    private static readonly Site LoopEnd = new(0x31299, new byte[] { 0x20, 0x3E, 0x97, 0x20, 0x4F, 0x97 });
    private static readonly Site MapUpload = new(0x0082E, new byte[] { 0x8C, 0x16, 0x21, 0x8E });
    private static readonly Site QueuedDma = new(0x0084F, new byte[] { 0x48, 0x29, 0xC0, 0xC9 });
    private static readonly Site BoxPlace = new(0x04335, new byte[] { 0xAC, 0x5D, 0x12, 0xF0, 0x05, 0x84, 0x60 });
    private static readonly Site[] Sites = { Fresh, LoopEnd, MapUpload, QueuedDma, BoxPlace };
    // the font loader ($83:B007): its two sources are read from it (a font changed by another tool stays as it is)
    private const int FontLoader = 0x1B007;
    // the field's text colours 1-3 (its palette 0 is $A6:FB0D, ResetFieldDisplay copies it to the colour buffer)
    private const int TextColours = 0xA6FB0F;

    // file offset of the block, -1 if the patch isn't in
    public static int Block(RomBuffer rom)
    {
        if (!rom.IsLufia2 || rom.Length <= Fresh.At + 6 || rom.ReadByte(Fresh.At) != 0x22) return -1;
        // the arrival hook jumps to the code's first routine
        int block = L2Rom.SnesToFile((int)rom.ReadUInt24Le(Fresh.At + 1)) - CodeAt;
        return block >= 0 && block + BlockSize <= rom.Length && System.Text.Encoding.ASCII.GetString(rom.ReadBytes(block, Magic.Length)) == Magic ? block : -1;
    }

    public static bool IsIn(RomBuffer rom) => Block(rom) >= 0;

    // why the patch can't go in, or null if it can (or is in)
    public static string? CantInstall(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "Only Lufia II has this.";
        if (IsIn(rom)) return null;
        if (!Sites.All(s => rom.ReadBytes(s.At, s.Original.Length).SequenceEqual(s.Original)))
            return "This ROM's world map or text box code isn't the US game's (another patch changed it).";
        if (FontSources(rom) == null) return "This ROM's font loader isn't the US game's.";
        if (RtlIn86(rom) < 0) return "No way back from bank $86 was found.";
        return null;
    }

    // maps 00 and 01 are shown as the world map (ChangeMap: map < 2)
    public static bool IsWorldMap(int map) => map is 0 or 1;

    public const string Title = "When the party arrives on the world map";

    // the patch in when a world map has its event (+2 04) and it isn't in yet: what was done, or null
    public static string? EnsureFor(RomBuffer rom)
    {
        if (!rom.IsLufia2 || IsIn(rom) || !Enumerable.Range(0, 2).Any(m => Event(rom, m) != null)) return null;
        if (CantInstall(rom) is { } whyNot) return "The world map's text patch can't go in: " + whyNot;
        Install(rom);
        return "The patch that shows text on the world map was put in.";
    }

    // the map's world map event (+2 04), or null
    public static L2EventBlocks.Entry? Event(RomBuffer rom, int map)
    {
        int block = L2Events.Block(rom, map);
        return block < 0 ? null : L2EventBlocks.ReadLists(rom, block).FirstOrDefault(e => e.Head == L2EventBlocks.GameList && e.Id == EventId);
    }

    // puts the patch in (once)
    public static int Install(RomBuffer rom)
    {
        int existing = Block(rom);
        if (existing >= 0) return existing;
        if (CantInstall(rom) is { } whyNot) throw new InvalidOperationException(whyNot);
        int block = L2Rom.Allocate(rom, BlockSize);
        int code = L2Rom.FileToSnes(block + CodeAt);
        var (font1, font2) = FontSources(rom)!.Value;
        var textColours = rom.ReadBytes(L2Rom.SnesToFile(TextColours), 6);
        var bytes = Assemble(code, font1, font2, textColours, 0x860000 | RtlIn86(rom), out var entries);
        if (CodeAt + bytes.Length > BlockSize) throw new InvalidOperationException($"The world map text code doesn't fit ({bytes.Length:X} bytes).");
        rom.WriteBytes(block, new byte[BlockSize]);
        rom.WriteBytes(block, System.Text.Encoding.ASCII.GetBytes(Magic));
        rom.WriteByte(block + Magic.Length, Version);
        rom.WriteBytes(block + CodeAt, bytes);
        byte[] Jump(byte op, int addr) => new[] { op, (byte)addr, (byte)(addr >> 8), (byte)(addr >> 16) };
        byte[] Nops(int n) => Enumerable.Repeat((byte)0xEA, n).ToArray();
        rom.WriteBytes(LoopEnd.At, Jump(0x22, code + entries["loopend"]).Concat(Nops(2)).ToArray());
        rom.WriteBytes(Fresh.At, Jump(0x22, code + entries["fresh"]).Concat(Nops(2)).ToArray());
        rom.WriteBytes(MapUpload.At, Jump(0x5C, code + entries["mapup"]));
        rom.WriteBytes(QueuedDma.At, Jump(0x5C, code + entries["queued"]));
        // JSL pos / BEQ $C33F / NOP, the BRL $C431 after it stays
        rom.WriteBytes(BoxPlace.At, Jump(0x22, code + entries["pos"]).Concat(new byte[] { 0xF0, 0x04, 0xEA }).ToArray());
        return block;
    }

    // the two blocks the font loader sends: ($9F:8500, 0x1000 bytes to vram $1000) and ($A5:E2FC, 0x300 to $1680)
    internal static ((int Source, int Length, int Vram) First, (int Source, int Length, int Vram) Second)? FontSources(RomBuffer rom)
    {
        var parts = new List<(int, int, int)>();
        int at = FontLoader, end = FontLoader + 0x60;
        bool Is(int offset, params byte[] bytes) => rom.ReadBytes(offset, bytes.Length).SequenceEqual(bytes);
        while (at < end && parts.Count < 2)
        {
            // LDX #src / STX $4302 / LDA #bank / STA $4304 / LDX #len / STX $4305 / LDA #$18 / STA $4301 / LDX #vram / STX $2116
            if (rom.ReadByte(at) == 0xA2 && Is(at + 3, 0x8E, 0x02, 0x43) && rom.ReadByte(at + 6) == 0xA9 && Is(at + 8, 0x8D, 0x04, 0x43) &&
                rom.ReadByte(at + 11) == 0xA2 && Is(at + 14, 0x8E, 0x05, 0x43) && Is(at + 17, 0xA9, 0x18, 0x8D, 0x01, 0x43) &&
                rom.ReadByte(at + 22) == 0xA2 && Is(at + 25, 0x8E, 0x16, 0x21))
            {
                int source = rom.ReadByte(at + 7) << 16 | rom.ReadByte(at + 1) | rom.ReadByte(at + 2) << 8;
                int length = rom.ReadByte(at + 12) | rom.ReadByte(at + 13) << 8, vram = rom.ReadByte(at + 23) | rom.ReadByte(at + 24) << 8;
                // the letters have to land where the redirect sends them, in one bank
                if (vram < 0x1000 || vram + length / 2 > 0x2000 || (source & 0xFFFF) + length > 0x10000) return null;
                parts.Add((source, length, vram));
                at += 28;
            }
            else at++;
        }
        return parts.Count == 2 ? (parts[0], parts[1]) : null;
    }

    // an RTL byte in bank $86 (calling the world map's RTS routines from our bank: they return onto it, it returns to us)
    private static int RtlIn86(RomBuffer rom)
    {
        int bankAt = L2Rom.SnesToFile(0x868000);
        if (bankAt < 0 || bankAt + 0x8000 > rom.Length) return -1;
        if (rom.ReadByte(L2Rom.SnesToFile(0x86D1A0)) == 0x6B) return 0xD1A0;   // the end of the world map's nmi hook
        for (int i = 0x7FFF; i >= 0; i--) if (rom.ReadByte(bankAt + i) == 0x6B) return 0x8000 + i;
        return -1;
    }

    private sealed class Asm(int origin)
    {
        private readonly List<byte> _bytes = new();
        private readonly Dictionary<string, int> _labels = new();
        // 0 = 8-bit branch, 1 = 16-bit address, 2 = 16-bit address - 1 (PEA for a return)
        private readonly List<(int At, string Label, int Kind, int Add)> _fixups = new();
        public int Here => _bytes.Count;
        public IReadOnlyDictionary<string, int> Labels => _labels;
        public int At(string label) => _labels[label];
        public void B(params int[] bytes) { foreach (var b in bytes) _bytes.Add((byte)b); }
        public void Label(string label) => _labels.Add(label, _bytes.Count);
        public void Br(int op, string label) { B(op); _fixups.Add((_bytes.Count, label, 0, 0)); B(0); }
        public void Abs(int op, string label) { B(op); _fixups.Add((_bytes.Count, label, 1, 0)); B(0, 0); }
        // a long operand: the label's address + add, in the code's bank
        public void Long(int op, string label, int add = 0) { B(op); _fixups.Add((_bytes.Count, label, 1, add)); B(0, 0, origin >> 16); }
        public void Pea(string label) { B(0xF4); _fixups.Add((_bytes.Count, label, 2, 0)); B(0, 0); }
        public void Long(int op, int addr) => B(op, addr, addr >> 8, addr >> 16);
        public void Imm16(int op, int value) => B(op, value, value >> 8);
        public byte[] Done()
        {
            foreach (var (at, label, kind, add) in _fixups)
            {
                int to = _labels[label] + add;
                if (kind > 0) { int addr = (origin + to - (kind == 2 ? 1 : 0)) & 0xFFFF; _bytes[at] = (byte)addr; _bytes[at + 1] = (byte)(addr >> 8); continue; }
                int rel = to - (at + 1);
                if (rel is < -128 or > 127) throw new InvalidOperationException($"Branch to {label} too far.");
                _bytes[at] = (byte)rel;
            }
            return _bytes.ToArray();
        }
    }

    private const int LDA_IMM = 0xA9, LDA_ABS = 0xAD, LDA_DP = 0xA5, LDA_LONG = 0xAF, LDA_LONGX = 0xBF, STA_ABS = 0x8D,
        STA_DP = 0x85, STA_LONG = 0x8F, STA_LONGX = 0x9F, STZ_DP = 0x64, STZ_ABS = 0x9C, LDX_IMM = 0xA2, STX_ABS = 0x8E,
        STY_DP = 0x84, STY_ABS = 0x8C, LDY_ABS = 0xAC, CPX_IMM = 0xE0, CPY_IMM = 0xC0, INX = 0xE8, DEX = 0xCA, TAX = 0xAA,
        TAY = 0xA8, TXA = 0x8A, TYA = 0x98, AND_IMM = 0x29, ORA_IMM = 0x09, ORA_LONG = 0x0F, ADC_IMM = 0x69, ADC_LONG = 0x6F,
        SBC_IMM = 0xE9, SBC_LONG = 0xEF, SBC_DP = 0xE5, CMP_IMM = 0xC9, CMP_DP = 0xC5, ASL = 0x0A, LSR = 0x4A, INC = 0x1A,
        DEC = 0x3A, CLC = 0x18, SEC = 0x38, REP = 0xC2, SEP = 0xE2, PHP = 0x08, PLP = 0x28, PHA = 0x48, PLA = 0x68,
        PHB = 0x8B, PLB = 0xAB, PHK = 0x4B, TSB_DP = 0x04, TRB_ABS = 0x1C, BEQ = 0xF0, BNE = 0xD0, BCC = 0x90, BCS = 0xB0,
        BMI = 0x30, BPL = 0x10, BRA = 0x80, JSR = 0x20, RTS = 0x60, JSL = 0x22, RTL = 0x6B, JML = 0x5C;

    private static byte[] Assemble(int code, (int Source, int Length, int Vram) font1, (int Source, int Length, int Vram) font2,
        byte[] textColours, int rtl86, out IReadOnlyDictionary<string, int> entries)
    {
        var a = new Asm(code);
        int bank = code >> 16;
        int calls = 0;
        // calls a bank $86 routine that ends in RTS: it returns onto the RTL there, which returns here
        void Call86(int addr)
        {
            string back = $"back{calls++}";
            a.B(PHK); a.Pea(back);
            a.Imm16(0xF4, (rtl86 - 1) & 0xFFFF);
            a.Long(JML, 0x860000 | addr);
            a.Label(back);
        }

        // fresh (JSL from $86:91A8, WorldMapMain: A 8-bit, X/Y 16-bit, DB = $86): the party arrives from another map, so
        // the event may run 4 loops in. then what the hook replaced (the flags of LDA $09E0 stay)
        a.Label("fresh");
        if (a.Here != 0) throw new InvalidOperationException("fresh has to come first (Block finds the code from its hook).");
        a.B(LDA_IMM, 4); a.Long(STA_LONG, Pending);
        a.B(STZ_ABS, 0xEA, 0x09);
        a.B(LDA_ABS, 0xE0, 0x09);
        a.B(RTL);

        // loopend (JSL from $86:9299, the end of WorldMapLoop: A 8-bit, X/Y 16-bit, DB = $86): what the hook replaced
        // (sprites up, a frame), then the countdown since arriving. at 0, with the party on a tile's middle, the map's
        // +2 04 event runs if it has one
        a.Label("loopend");
        Call86(0x973E);
        Call86(0x974F);
        a.Long(LDA_LONG, Pending); a.Br(BEQ, "a_none");
        a.B(DEC); a.Long(STA_LONG, Pending); a.Br(BNE, "a_none");
        a.B(LDA_ABS, 0xE8, 0x11, AND_IMM, 0x0F, CMP_IMM, 0x08); a.Br(BNE, "a_later");
        a.B(LDA_ABS, 0xEA, 0x11, AND_IMM, 0x0F, CMP_IMM, 0x08); a.Br(BEQ, "a_go");
        a.Label("a_later");
        a.B(LDA_IMM, 1); a.Long(STA_LONG, Pending); a.B(RTL);
        a.Label("a_go");
        a.B(PHB); a.Imm16(0xF4, 0x8080); a.B(PLB, PLB);       // DB = $80, like the field
        a.B(LDA_IMM, EventId); a.B(LDX_IMM, 0x02, 0x00);
        a.Long(JSL, 0x80C12E);                                 // FindEventScript: Y = FFFF when there's none
        a.B(SEP, 0x20);
        a.B(CPY_IMM, 0xFF, 0xFF); a.Br(BEQ, "a_back");
        a.Abs(JSR, "run");
        a.Label("a_back");
        a.B(PLB);
        a.Label("a_none");
        a.B(RTL);

        // run (A 8-bit, X/Y 16-bit, DB = $80): the event a frame at a time, with the text layer and the split
        a.Label("run");
        a.B(LDA_IMM, 0); a.Long(STA_LONG, Top);
        a.B(LDA_IMM, 1); a.Long(STA_LONG, Step);               // the nmi sends the letters first
        a.B(LDA_DP, 0x81); a.Long(STA_LONG, Saved81); a.B(STZ_DP, 0x81);   // the nmi's own hdma channels, none while we run
        // the end of an event waits for the camera to come back to the leader: there's no camera here, so bit 40
        // ("camera is fine") is on while we run
        a.B(LDA_ABS, 0x61, 0x12); a.Long(STA_LONG, Saved1261); a.B(ORA_IMM, 0x40); a.B(STA_ABS, 0x61, 0x12);
        a.B(REP, 0x20); a.B(STZ_ABS, 0x9C, 0x05);              // bg3 across at 0
        // the text layer's map buffer (the field's, whatever the town left in it)
        a.Imm16(LDA_IMM, 0); a.B(LDX_IMM, 0xFE, 0x07);
        a.Label("r_clear");
        a.Long(STA_LONGX, 0x7E3000); a.B(DEX, DEX); a.Br(BPL, "r_clear");
        a.B(SEP, 0x20);
        // keep the second nmi hook ($6C: JSL addr / RTS, on while $6F isn't 0) and point it at ours
        a.B(LDX_IMM, 0x04, 0x00);
        a.Label("r_save");
        a.Long(LDA_LONGX, 0x00006C); a.Long(STA_LONGX, SavedHook); a.B(DEX); a.Br(BPL, "r_save");
        a.B(STZ_DP, 0x6F);
        a.B(LDA_IMM, JSL, STA_DP, 0x6C); a.B(LDA_IMM, RTS, STA_DP, 0x70);
        a.B(REP, 0x20); a.Abs(LDA_IMM, "nmi"); a.B(STA_DP, 0x6D); a.B(SEP, 0x20);
        a.B(LDA_IMM, bank, STA_DP, 0x6F);
        a.B(LDA_IMM, 1); a.Long(STA_LONG, Active);
        a.Label("r_upload");
        a.Abs(JSR, "wait"); a.Long(LDA_LONG, Step); a.Br(BNE, "r_upload");
        a.B(LDA_IMM, 0x08, TSB_DP, 0x74);                      // the cleared map buffer goes up too (to $7800)
        a.Abs(JSR, "wait");
        // start it like a block event (the run-in-one-go bit of the map events off)
        a.B(LDA_IMM, 0x40); a.B(TRB_ABS, 0x9C, 0x09);
        a.B(LDA_IMM, EventId); a.B(LDX_IMM, 0x02, 0x00);
        a.Long(JSL, 0x83B727);                                 // StartBlockEvent
        a.Label("r_loop");
        a.B(SEP, 0x20); a.B(REP, 0x10);
        a.Long(JSL, 0x809C72);                                 // UpdateEvents
        a.B(SEP, 0x20); a.B(REP, 0x10);
        // the event engine puts the field camera in the scroll values: the world map's back (WorldMapSetScroll), and
        // its sprites sent up like its loop does
        Call86(0xA791);
        Call86(0x973E);
        a.Abs(JSR, "wait");
        a.B(LDA_ABS, 0x9B, 0x09); a.Br(BMI, "r_loop");         // running
        a.B(LDA_ABS, 0x9C, 0x09); a.B(AND_IMM, 0x01); a.Br(BNE, "r_loop");   // its box still open
        // done: a frame without the split, then everything back
        a.B(LDA_IMM, 0); a.Long(STA_LONG, Top);
        a.Abs(JSR, "wait");
        a.B(STZ_DP, 0x6F);
        foreach (int i in new[] { 0, 1, 2, 4, 3 }) { a.Long(LDA_LONG, SavedHook + i); a.B(STA_DP, 0x6C + i); }
        a.Long(LDA_LONG, Saved81); a.B(STA_DP, 0x81);
        a.Long(LDA_LONG, Saved1261); a.B(AND_IMM, 0x40); a.Br(BNE, "r_keep");
        a.B(LDA_IMM, 0x40); a.B(TRB_ABS, 0x61, 0x12);
        a.Label("r_keep");
        a.B(LDA_IMM, 0x11); a.Long(STA_LONG, 0x00212C);        // the world map's layers (bg1 + obj)
        a.B(LDA_IMM, 0x07); a.Long(STA_LONG, 0x002105);
        a.B(LDA_IMM, 0); a.Long(STA_LONG, Active);
        a.B(RTS);

        // wait: until the nmi has counted a frame
        a.Label("wait");
        a.B(LDA_DP, 0x40);
        a.Label("w_loop");
        a.B(CMP_DP, 0x40); a.Br(BEQ, "w_loop");
        a.B(RTS);

        // nmi (JSL from the hook at $6C, after the world map's own: A/X/Y 8-bit, DB = $80)
        a.Label("nmi");
        a.B(PHP); a.B(REP, 0x10); a.B(SEP, 0x20);
        a.B(LDA_IMM, 0x80, STA_ABS, 0x15, 0x21);               // vram steps of a word (the world map leaves it at 0)
        a.B(LDA_IMM, 0x78, STA_ABS, 0x09, 0x21);               // bg3 map $7800
        a.B(LDA_IMM, 0x06, STA_ABS, 0x0C, 0x21);               // bg3 letters $6000
        a.B(LDA_IMM, 0x7C, STA_ABS, 0x07, 0x21);               // bg1 map $7C00 (empty)
        a.B(LDA_IMM, 0x07, STA_ABS, 0x0B, 0x21);               // bg1 tiles $7000
        a.B(LDA_IMM, 0x15, STA_ABS, 0x2C, 0x21);               // bg1 + bg3 + obj
        a.B(LDA_IMM, 0x07, STA_ABS, 0x05, 0x21);               // mode 7 at the top
        // the world's colours 1-3 back (the split swapped them for the text's)
        a.B(LDA_IMM, 0x01, STA_ABS, 0x21, 0x21);
        a.B(LDX_IMM, 0x00, 0x00);
        a.Label("n_colour");
        a.Long(LDA_LONGX, 0x7E0322); a.B(STA_ABS, 0x22, 0x21); a.B(INX); a.B(CPX_IMM, 0x06, 0x00); a.Br(BNE, "n_colour");
        a.Long(LDA_LONG, Step); a.Br(BEQ, "n_split");
        a.Abs(JSR, "upload");
        a.Br(BRA, "n_none");
        a.Label("n_split");
        a.B(LDA_ABS, 0x9C, 0x09); a.B(AND_IMM, 0x01); a.Br(BEQ, "n_none");   // a text box open
        a.Long(LDA_LONG, Top); a.Br(BEQ, "n_none");
        a.Abs(JSR, "build");
        a.B(LDA_IMM, 0x28); a.Br(BRA, "n_mask");               // hdma channels 3 and 5
        a.Label("n_none");
        a.B(LDA_IMM, 0x00);
        a.Label("n_mask");
        a.Long(STA_LONG, NmiTemp);
        // the world map's own channels (its hook only writes HDMAEN when $11D8 is on)
        a.B(LDA_ABS, 0xD8, 0x11); a.Br(BEQ, "n_or");
        a.B(LDA_DP, 0x33);
        a.Label("n_or");
        a.Long(ORA_LONG, NmiTemp); a.B(STA_ABS, 0x0C, 0x42);
        a.B(PLP); a.B(RTL);

        // upload: one dma a frame (channel 7) from the steps table: the letters in two halves, the extra letters,
        // bg1's tile 0 and map cleared
        a.Label("upload");
        a.B(DEC); a.B(REP, 0x20); a.Imm16(AND_IMM, 0x00FF); a.B(ASL, ASL, ASL, TAX); a.B(SEP, 0x20);
        int[] regs = { 0x2116, 0x2117, 0x4372, 0x4373, 0x4374, 0x4375, 0x4376, 0x4370 };
        for (int i = 0; i < regs.Length; i++) { a.Long(LDA_LONGX, "steps", i); a.B(STA_ABS, regs[i], regs[i] >> 8); }
        a.B(LDA_IMM, 0x18, STA_ABS, 0x71, 0x43);
        a.B(LDA_IMM, 0x80, STA_ABS, 0x0B, 0x42);
        a.Long(LDA_LONG, Step); a.B(INC); a.B(CMP_IMM, 6); a.Br(BCC, "u_store");
        a.B(LDA_IMM, 0);
        a.Label("u_store");
        a.Long(STA_LONG, Step);
        a.B(RTS);

        // build: the two hdma tables for the box's top row (line L = row * 8 + 4, bg3 is 4 lines up)
        a.Label("build");
        a.Long(LDA_LONG, Top); a.B(ASL, ASL, ASL, CLC, ADC_IMM, 0x04); a.Long(STA_LONG, LineSave);
        // BGMODE: 7 for L lines, then 1 (with bg3 on top)
        a.B(LDX_IMM, 0x00, 0x00);
        a.B(CMP_IMM, 0x80); a.Br(BCC, "b_mode");
        a.B(LDA_IMM, 0x7F); a.Long(STA_LONGX, ModeTable); a.B(INX); a.B(LDA_IMM, 0x07); a.Long(STA_LONGX, ModeTable); a.B(INX);
        a.Long(LDA_LONG, LineSave); a.B(SEC, SBC_IMM, 0x7F);
        a.Label("b_mode");
        a.Long(STA_LONGX, ModeTable); a.B(INX);
        foreach (int value in new[] { 0x07, 0x01, 0x09, 0x00 }) { a.B(LDA_IMM, value); a.Long(STA_LONGX, ModeTable); if (value != 0) a.B(INX); }
        // CGRAM: the world's colour 1 for L - 3 lines (no change), then the text's colours 1, 2 and 3 a line each
        a.B(LDX_IMM, 0x00, 0x00);
        a.Long(LDA_LONG, LineSave); a.B(SEC, SBC_IMM, 0x03);
        a.B(CMP_IMM, 0x80); a.Br(BCC, "b_colour");
        a.B(PHA); a.B(LDA_IMM, 0x7F); a.Abs(JSR, "world"); a.B(PLA); a.B(SEC, SBC_IMM, 0x7F);
        a.Label("b_colour");
        a.Abs(JSR, "world");
        for (int k = 1; k <= 3; k++)
            foreach (int value in new[] { 0x01, k, k, textColours[k * 2 - 2], textColours[k * 2 - 1] })
            { a.B(LDA_IMM, value); a.Long(STA_LONGX, ColourTable); a.B(INX); }
        a.B(LDA_IMM, 0x00); a.Long(STA_LONGX, ColourTable);
        // channel 3: one byte to BGMODE. channel 5: CGRAM address twice, then the colour's two bytes
        a.B(LDA_IMM, 0x00, STA_ABS, 0x30, 0x43); a.B(LDA_IMM, 0x05, STA_ABS, 0x31, 0x43);
        a.B(LDX_IMM, ModeTable & 0xFF, (ModeTable >> 8) & 0xFF, STX_ABS, 0x32, 0x43); a.B(LDA_IMM, 0x7F, STA_ABS, 0x34, 0x43);
        a.B(LDA_IMM, 0x03, STA_ABS, 0x50, 0x43); a.B(LDA_IMM, 0x21, STA_ABS, 0x51, 0x43);
        a.B(LDX_IMM, ColourTable & 0xFF, (ColourTable >> 8) & 0xFF, STX_ABS, 0x52, 0x43); a.B(LDA_IMM, 0x7F, STA_ABS, 0x54, 0x43);
        a.B(RTS);

        // world: a colour table entry of A lines that writes the world's colour 1
        a.Label("world");
        a.Long(STA_LONGX, ColourTable); a.B(INX);
        a.B(LDA_IMM, 0x01); a.Long(STA_LONGX, ColourTable); a.B(INX); a.Long(STA_LONGX, ColourTable); a.B(INX);
        a.Long(LDA_LONG, 0x7E0322); a.Long(STA_LONGX, ColourTable); a.B(INX);
        a.Long(LDA_LONG, 0x7E0323); a.Long(STA_LONGX, ColourTable); a.B(INX);
        a.B(RTS);

        // queued (JML from $80:884F, StartQueuedDma: A = the queue byte, X = the address, A 8-bit, X/Y 16-bit, DB = $80)
        a.Label("queued");
        a.B(PHA); a.B(AND_IMM, 0xC0); a.B(CMP_IMM, 0x80); a.Br(BEQ, "q_colour");
        a.Long(LDA_LONG, Active); a.Br(BEQ, "q_vram");
        a.B(CPX_IMM, 0x00, 0x08); a.Br(BCC, "q_skip");
        a.B(CPX_IMM, 0x00, 0x0C); a.Br(BCC, "q_map");
        a.B(CPX_IMM, 0x00, 0x10); a.Br(BCC, "q_skip");
        a.B(CPX_IMM, 0x00, 0x20); a.Br(BCS, "q_skip");
        a.B(REP, 0x20, TXA, CLC); a.Imm16(ADC_IMM, 0x5000); a.B(TAX, SEP, 0x20); a.Br(BRA, "q_vram");
        a.Label("q_map");
        a.B(REP, 0x20, TXA, CLC); a.Imm16(ADC_IMM, 0x7000); a.B(TAX, SEP, 0x20);
        a.Label("q_vram");
        a.B(STX_ABS, 0x16, 0x21); a.Br(BRA, "q_go");
        a.Label("q_colour");
        a.B(TXA, STA_ABS, 0x21, 0x21);
        a.Label("q_go");
        a.B(PLA, AND_IMM, 0x3F, STA_ABS, 0x0B, 0x42);
        a.Long(JML, 0x808865);
        a.Label("q_skip");
        a.B(PLA);
        a.Long(JML, 0x808865);

        // mapup (JML from $80:882E, DmaBgMapToVram: X = source in $7E, Y = vram, A 8-bit, X/Y 16-bit, DB = $80)
        a.Label("mapup");
        a.Long(LDA_LONG, Active); a.Br(BEQ, "m_plain");
        a.B(CPY_IMM, 0x00, 0x08); a.Br(BCC, "m_skip");         // bg1 / bg2: the mode 7 map's place
        a.B(CPY_IMM, 0x00, 0x0C); a.Br(BCS, "m_plain");
        a.B(REP, 0x20, TYA, CLC); a.Imm16(ADC_IMM, 0x7000); a.B(TAY, SEP, 0x20);
        a.Label("m_plain");
        a.B(STY_ABS, 0x16, 0x21, STX_ABS, 0x62, 0x43);
        a.Long(JML, 0x808834);
        a.Label("m_skip");
        a.Long(JML, 0x80884E);

        // pos (JSL from $80:C335, the frame code: X/Y 16-bit, DB maps low ram): Y = the box's place ($125D, row * 64 +
        // column * 2), Z set when there's none. while we run: the bottom of the screen, centred
        a.Label("pos");
        a.B(PHP, REP, 0x20, PHA, SEP, 0x20);
        a.Long(LDA_LONG, Active); a.Br(BEQ, "p_game");
        a.B(LDA_ABS, 0x5C, 0x12, ASL, CLC, ADC_IMM, 0x02); a.Long(STA_LONG, Temp);   // its rows: lines * 2 + 2
        a.B(LDA_IMM, 25, SEC); a.Long(SBC_LONG, Temp); a.Br(BMI, "p_one"); a.Br(BNE, "p_row");
        a.Label("p_one");
        a.B(LDA_IMM, 1);
        a.Label("p_row");
        a.Long(STA_LONG, Top);
        a.B(REP, 0x20); a.Imm16(AND_IMM, 0x00FF); a.B(ASL, ASL, ASL, ASL, ASL, ASL); a.Long(STA_LONG, Temp16); a.B(SEP, 0x20);
        a.B(LDA_IMM, 30, SEC, SBC_DP, 0x63); a.Br(BCC, "p_left"); a.B(LSR); a.Br(BNE, "p_column");   // $63 = its width
        a.Label("p_left");
        a.B(LDA_IMM, 1);
        a.Label("p_column");
        a.B(REP, 0x20); a.Imm16(AND_IMM, 0x00FF); a.B(ASL, CLC); a.Long(ADC_LONG, Temp16); a.B(TAY);
        a.B(PLA, PLP);
        a.B(CPY_IMM, 0x00, 0x00, STY_DP, 0x60, RTL);
        a.Label("p_game");
        a.B(REP, 0x20, PLA, PLP);
        a.B(LDY_ABS, 0x5D, 0x12); a.Br(BEQ, "p_done"); a.B(STY_DP, 0x60);
        a.Label("p_done");
        a.B(RTL);

        // steps: vram address, source (3), length, dma mode. 8 bytes each
        a.Label("steps");
        void StepEntry(int vram, int source, int length, int mode) =>
            a.B(vram, vram >> 8, source, source >> 8, source >> 16, length, length >> 8, mode);
        int half = font1.Length / 2;
        StepEntry(font1.Vram + 0x5000, font1.Source, half, 0x01);
        StepEntry(font1.Vram + 0x5000 + half / 2, font1.Source + half, font1.Length - half, 0x01);
        StepEntry(font2.Vram + 0x5000, font2.Source, font2.Length, 0x01);
        int zero = code + a.At("steps") + 5 * 8;
        StepEntry(0x7000, zero, 0x20, 0x09);                   // fixed source: the zero after the table
        StepEntry(0x7C00, zero, 0x800, 0x09);
        a.B(0x00);

        var bytes = a.Done();
        entries = a.Labels;
        return bytes;
    }
}
