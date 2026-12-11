namespace LufiaForge.Core.Lufia2;

// text boxes on maps with a sky. the game's tower outsides (maps 1E, 37, 4B, 57, 6C, 93, B7) load a sky far behind,
// maps DA-E3 cloud shadows over a forest ($CF:F90E entry: $28 low nibble = its map layer, $29 high nibble = its
// graphics). that layer is bg3, the text layer. the game itself never shows text there, and a box breaks three ways (checked in the game
// 2026-12-11, Artemis's project, map B7):
// - every frame the field's layer scroll ($8E:BD77) moves bg3 with the camera, so the box sits wherever the sky is
//   scrolled to, cut and wrapped around the screen edges
// - the sky's graphics ($80:F28A, 0x2000 bytes to vram $1000) cover the box frame's tiles ($1680, the font loader's
//   second block). the sky itself only uses tiles 10-7F, the letters are drawn at $1800 and up while the box is open
// - closing a box clears bg3 ($84:8328), so the sky turns black, and the next box opens on a black sky
// this patch:
// - holds the sky while a box is open ($099C bit 0): its layer isn't scrolled, bg3 stays where the box wants it
//   (x 0, the box's own y). the sky around the box stands still, a bit shifted. once the box closes the sky is drawn
//   again from its scroll ($80:F47A) and sent to vram ($74 bit 08)
// - draws the sky again just before a box opens ($80:C23D), so every box has the sky around it. only when the field's
//   layer scroll ran in the last frames (not in battle or on the world map). the direct page bytes the drawing
//   uses are kept and put back
// - sends the frame's tiles again right after the towers' sky graphics, while the screen is still off. not for maps
//   DA-E3: their sky is cloud shadows over a forest, drawn with tiles D0-F5, so a box there keeps odd frame corners
// hooks: $8E:BDAE (LDA $7FD020,X in the layer loop: gives back the layer's mode, or FF to skip it), $80:C23D (LDA #1 /
// TRB $09A9 at the start of OpenTextBox), $80:F2AB (LDA #1 / STA $420B, the sky graphics' dma)
// ram $7F:FE72 (1 = the sky was held), $7F:FE73 (the frame counter $40 when the layer scroll last ran, 16 bits),
// $7F:FE75-FE9E (direct page kept)
// the block: "LF2SK", version, code at +10
public static class L2SkyText
{
    private const string Magic = "LF2SK";
    private const int Version = 1, CodeAt = 0x10, BlockSize = 0x180;
    private const int Held = 0x7FFE72, LastFrame = 0x7FFE73, Kept = 0x7FFE75;
    public const int RamFrom = 0x7FFE72, RamTo = 0x7FFE9E;
    // the direct page the sky drawing writes ($80:F47A, $80:F734, $80:F6C6): first byte, count
    private static readonly (int From, int Count)[] DrawDp = { (0x11, 7), (0x22, 15), (0x5D, 9), (0x83, 11) };

    private sealed record Site(int At, byte[] Original);
    private static readonly Site Layer = new(0x73DAE, new byte[] { 0xBF, 0x20, 0xD0, 0x7F, 0x10, 0x03 });
    private static readonly Site BoxOpen = new(0x0423D, new byte[] { 0xA9, 0x01, 0x1C, 0xA9, 0x09 });
    private static readonly Site SkyLoad = new(0x072AB, new byte[] { 0xA9, 0x01, 0x8D, 0x0B, 0x42 });
    private static readonly Site[] Sites = { Layer, BoxOpen, SkyLoad };

    public static int Block(RomBuffer rom)
    {
        if (!rom.IsLufia2 || rom.Length <= Layer.At + 4 || rom.ReadByte(Layer.At) != 0x22) return -1;
        // the layer hook jumps to the code's first routine
        int block = L2Rom.SnesToFile((int)rom.ReadUInt24Le(Layer.At + 1)) - CodeAt;
        return block >= 0 && block + BlockSize <= rom.Length && System.Text.Encoding.ASCII.GetString(rom.ReadBytes(block, Magic.Length)) == Magic ? block : -1;
    }

    public static bool IsIn(RomBuffer rom) => Block(rom) >= 0;

    public static string? CantInstall(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "Only Lufia II has this.";
        if (IsIn(rom)) return null;
        if (!Sites.All(s => rom.ReadBytes(s.At, s.Original.Length).SequenceEqual(s.Original)))
            return "This ROM's layer scroll or text box code isn't the US game's (another patch changed it).";
        if (L2WorldText.FontSources(rom) == null) return "This ROM's font loader isn't the US game's.";
        return null;
    }

    // whether the map has the sky on the text layer: its animation entry loads the sky's layer
    public static bool HasSky(RomBuffer rom, int map)
    {
        if (!rom.IsLufia2 || L2WorldText.IsWorldMap(map) || map < 0 || map >= L2Maps.Count(rom)) return false;
        int index = rom.ReadByte(L2Maps.AnimIndexAt(rom, map));
        return index != 0 && (rom.ReadByte(L2Maps.AnimData + index * 2) & 0x0F) != 0;
    }

    // the patch in when a sky map has an event with text and it isn't in yet: what was done, or null
    public static string? EnsureFor(RomBuffer rom, int map, bool hasText)
    {
        if (!hasText || !HasSky(rom, map) || IsIn(rom)) return null;
        if (CantInstall(rom) is { } whyNot) return "The patch for text boxes on maps with a sky can't go in: " + whyNot;
        Install(rom);
        return "The patch that shows text boxes on maps with a sky (tower outsides) was put in.";
    }

    public static int Install(RomBuffer rom)
    {
        int existing = Block(rom);
        if (existing >= 0) return existing;
        if (CantInstall(rom) is { } whyNot) throw new InvalidOperationException(whyNot);
        int block = L2Rom.Allocate(rom, BlockSize);
        int code = L2Rom.FileToSnes(block + CodeAt);
        var frame = L2WorldText.FontSources(rom)!.Value.Second;
        var bytes = Assemble(code, frame, out var entries);
        if (CodeAt + bytes.Length > BlockSize) throw new InvalidOperationException($"The sky text code doesn't fit ({bytes.Length:X} bytes).");
        rom.WriteBytes(block, new byte[BlockSize]);
        rom.WriteBytes(block, System.Text.Encoding.ASCII.GetBytes(Magic));
        rom.WriteByte(block + Magic.Length, Version);
        rom.WriteBytes(block + CodeAt, bytes);
        byte[] Jsl(int addr) => new byte[] { 0x22, (byte)addr, (byte)(addr >> 8), (byte)(addr >> 16) };
        // the BPL after it tests what the routine gives back
        rom.WriteBytes(Layer.At, Jsl(code + entries["layer"]));
        rom.WriteBytes(BoxOpen.At, Jsl(code + entries["box"]).Append((byte)0xEA).ToArray());
        rom.WriteBytes(SkyLoad.At, Jsl(code + entries["load"]).Append((byte)0xEA).ToArray());
        return block;
    }

    private static byte[] Assemble(int code, (int Source, int Length, int Vram) frame, out Dictionary<string, int> entries)
    {
        var a = new List<byte>();
        var labels = new Dictionary<string, int>();
        var fixups = new List<(int At, string Label)>();
        var fixups16 = new List<(int At, string Label)>();
        void B(params byte[] bytes) => a.AddRange(bytes);
        void Label(string name) => labels[name] = a.Count;
        void Br(byte op, string label) { B(op, 0); fixups.Add((a.Count - 1, label)); }
        void Long(byte op, int addr) => B(op, (byte)addr, (byte)(addr >> 8), (byte)(addr >> 16));
        void Imm16(byte op, int value) => B(op, (byte)value, (byte)(value >> 8));
        // MVN: A = count - 1, X = source, Y = destination
        void Move(int from, int to, int count, int toBank, int fromBank) { Imm16(0xA9, count - 1); Imm16(0xA2, from); Imm16(0xA0, to); B(0x54, (byte)toBank, (byte)fromBank); }

        // layer (8-bit a and x, x = layer * 2, bg3's layer is 4): LDA $7FD020,X for the layer loop, or FF to skip it
        Label("layer");
        B(0xE0, 0x04); Br(0xD0, "plain");                     // CPX #4 / BNE plain
        Long(0xAF, 0x7E0040); Long(0x8F, LastFrame);         // the field's layer scroll runs this frame
        Long(0xAF, 0x7E0041); Long(0x8F, LastFrame + 1);
        Long(0xAF, 0x7E099C); B(0x4A); Br(0x90, "closed");    // LDA $099C / LSR / BCC closed
        Long(0xAF, 0x7FD024); Br(0x30, "plain");              // no sky: as it was
        B(0xA9, 0x01); Long(0x8F, Held);                       // held
        B(0xA9, 0x00); Long(0x8F, 0x7E059C); Long(0x8F, 0x7E059D);   // bg3 x = 0
        B(0xA9, 0xFF, 0x6B);                                    // skip the layer
        Label("closed");
        Long(0xAF, Held); Br(0xF0, "plain");
        B(0xA9, 0x00); Long(0x8F, Held);
        Long(0x22, 0x80F47A);                                   // DrawLayerScreen (x = 4)
        Long(0xAF, 0x7E0074); B(0x09, 0x08); Long(0x8F, 0x7E0074);   // bg3's map to vram
        Label("plain");
        Long(0xBF, 0x7FD020); B(0x6B);                          // LDA $7FD020,X / RTL

        // box: the sky drawn again before the box, then LDA #1 / TRB $09A9 (a is 8 bits there)
        Label("box");
        B(0x08, 0xC2, 0x30, 0x48, 0xDA, 0x5A, 0x8B, 0xE2, 0x20);   // PHP / REP #$30 / PHA PHX PHY PHB / SEP #$20
        Long(0xAF, 0x7FD024); Br(0x30, "boxdone");             // no sky
        B(0xC2, 0x20); Long(0xAF, 0x7E0040); B(0x38); Long(0xEF, LastFrame);   // frames since the layer scroll ran
        Imm16(0xC9, 3); Br(0xB0, "boxdone");                    // not the field: leave bg3 alone
        B(0x20, 0, 0); fixups16.Add((a.Count - 2, "boxdraw"));  // JSR boxdraw
        Label("boxdone");
        B(0xC2, 0x30, 0xAB, 0x7A, 0xFA, 0x68, 0x28);            // REP #$30 / PLB PLY PLX PLA / PLP
        B(0xA9, 0x01, 0x1C, 0xA9, 0x09, 0x6B);                  // LDA #1 / TRB $09A9 / RTL
        Label("boxdraw");
        B(0xC2, 0x20);
        int kept = Kept & 0xFFFF;
        foreach (var (from, count) in DrawDp) { Move(from, kept, count, 0x7F, 0x00); kept += count; }
        // SEP #$20 / data bank 80 (the mvn left it at 7F, and the drawing writes the scroll with STA $0594,Y) / LDX #4
        B(0xE2, 0x20, 0xA9, 0x80, 0x48, 0xAB); Imm16(0xA2, 4);
        Long(0x22, 0x80F47A);                                   // DrawLayerScreen
        B(0xA9, 0x00); Long(0x8F, 0x7E059C); Long(0x8F, 0x7E059D);   // bg3 x = 0
        B(0xC2, 0x20);
        kept = Kept & 0xFFFF;
        foreach (var (from, count) in DrawDp) { Move(kept, from, count, 0x00, 0x7F); kept += count; }
        B(0xE2, 0x20, 0x60);                                    // SEP #$20 / RTS (boxdone's PLB puts the bank back)

        // load (8-bit a, screen off): the sky's dma, then the frame's tiles again (channel 0 is still set up for vram)
        Label("load");
        B(0xA9, 0x01); Long(0x8F, 0x00420B);
        // only the towers' sky (graphics file 0x165, $29 high nibble 1) leaves tiles D0-FF unused. the forest's cloud
        // shadows (maps DA-E3, file 0x166) draw with them
        B(0xA5, 0x29, 0x29, 0xF0, 0xC9, 0x10); Br(0xD0, "loaddone");   // LDA $29 / AND #$F0 / CMP #$10 / BNE

        B(0xC2, 0x20);
        Imm16(0xA9, frame.Vram); Long(0x8F, 0x002116);
        Imm16(0xA9, frame.Source); Long(0x8F, 0x004302);
        Imm16(0xA9, frame.Length); Long(0x8F, 0x004305);
        B(0xE2, 0x20);
        B(0xA9, (byte)(frame.Source >> 16)); Long(0x8F, 0x004304);
        B(0xA9, 0x01); Long(0x8F, 0x00420B);
        Label("loaddone");
        B(0x6B);

        foreach (var (at, label) in fixups)
        {
            int offset = labels[label] - (at + 1);
            if (offset is < -128 or > 127) throw new InvalidOperationException($"Branch to {label} is too far.");
            a[at] = (byte)offset;
        }
        // JSR: the address in the code's own bank
        foreach (var (at, label) in fixups16) { int to = code + labels[label]; a[at] = (byte)to; a[at + 1] = (byte)(to >> 8); }
        entries = labels;
        if (labels["layer"] != 0) throw new InvalidOperationException("layer has to come first (Block finds the code from its hook).");
        return a.ToArray();
    }
}
