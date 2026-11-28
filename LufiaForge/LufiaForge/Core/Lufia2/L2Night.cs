namespace LufiaForge.Core.Lufia2;

// a night look for maps: the whole map darker (and a little blue), the text boxes as bright as ever.
// every map's file starts with 6 bytes, 1-5 being the colour maths the map gets ($80:F2F3 puts them from $7F:0001-0005
// into TM, TS, CGWSEL, CGADSUB, COLDATA; 0 in TM = none). the undersea maps use it (0F 12 02 41 00, their shading).
// the night look is a set of those: subtract a fixed colour from the map's layers, sprites and backdrop (BG3, the text,
// left out), halved for night.
// a map gets it always, or while a story flag is on, or while it's off. two places call $80:F2F3 with M 8 / X 16:
//   $80:EFAF  map graphics loading (every map load)
//   $80:AF6B  event command 97, "end colour" (after a flash or a darken): so a cutscene can turn the flag on (or off)
//             and give a 97 to switch the look at once, and flashes don't wash the night out
// both get JSL to our routine, which looks the map ($05AC) up in a table and, when the entry's flag says so, writes its
// five bytes over $7F:0001-0005 (the map file's copy) before it carries on into $80:F2F3. other calls (battles) are
// left alone. story flags 00-FF ($7E:077E + n / 8, bit n % 8)
public static class L2Night
{
    public enum When { Always = 0, FlagOn = 1, FlagOff = 2 }
    public enum Strength { Evening, Night, DarkNight }

    public sealed record Entry(int Map, When When, int Flag, Strength Strength);

    public static readonly string[] StrengthNames = { "Evening (a little darker)", "Night (half bright, blue)", "Dark night (darker, bluer)" };
    public static readonly string[] WhenNames = { "always", "while a story flag is on", "while a story flag is off" };

    // TM, TS, CGWSEL, CGADSUB, COLDATA for each strength. CGADSUB B3 = subtract from BG1, BG2, sprites and the backdrop,
    // F3 = the same halved. COLDATA: E0 + n = n off every colour, 60 + n = n off red and green (bluer)
    private static readonly byte[][] Looks =
    {
        new byte[] { 0x1F, 0x00, 0x00, 0xB3, 0xE4 },
        new byte[] { 0x1F, 0x00, 0x00, 0xF3, 0x63 },
        new byte[] { 0x1F, 0x00, 0x00, 0xF3, 0x68 },
    };

    private static readonly int[] Sites = { L2Rom.SnesToFile(0x80EFAF), L2Rom.SnesToFile(0x80AF6B) };
    private static readonly byte[] SiteOriginal = { 0x22, 0xF3, 0xF2, 0x80 };   // JSL $80F2F3
    private const string Magic = "LF2NT";
    private const int CodeAt = 0x08, MasksAt = CodeAt + 0x94, TableAt = CodeAt + 0x9C, EntrySize = 8;
    public const int MaxEntries = 64;
    private const int BlockSize = TableAt + MaxEntries * EntrySize + 1;

    // the block (file offset) or -1
    public static int Block(RomBuffer rom)
    {
        int site = Sites[0];
        if (!rom.IsLufia2 || rom.Length <= site + 4 || rom.ReadByte(site) != 0x22) return -1;
        int block = L2Rom.SnesToFile((int)rom.ReadUInt24Le(site + 1)) - CodeAt;
        return block >= 0 && block + BlockSize <= rom.Length && System.Text.Encoding.ASCII.GetString(rom.ReadBytes(block, Magic.Length)) == Magic ? block : -1;
    }

    public static bool IsInstalled(RomBuffer rom) => Block(rom) >= 0;

    // the two places still have the game's call (or ours): a night look can go in
    public static bool CanInstall(RomBuffer rom) =>
        rom.IsLufia2 && (IsInstalled(rom) || Sites.All(s => s + 4 <= rom.Length && rom.ReadBytes(s, 4).AsSpan().SequenceEqual(SiteOriginal)));

    public static List<Entry> Read(RomBuffer rom)
    {
        var list = new List<Entry>();
        int block = Block(rom);
        if (block < 0) return list;
        for (int i = 0; i < MaxEntries; i++)
        {
            int at = block + TableAt + i * EntrySize;
            int map = rom.ReadByte(at);
            if (map == 0xFF) break;
            var look = rom.ReadBytes(at + 3, 5);
            int strength = Array.FindIndex(Looks, l => l.AsSpan().SequenceEqual(look));
            list.Add(new Entry(map, (When)Math.Min(2, (int)rom.ReadByte(at + 2)), rom.ReadByte(at + 1), (Strength)Math.Max(0, strength)));
        }
        return list;
    }

    public static Entry? Of(RomBuffer rom, int map) => Read(rom).FirstOrDefault(e => e.Map == map);

    // gives the map a night look (or takes it off with null). the patch goes in with the first map and comes out
    // (the game's bytes back) with the last
    public static void Set(RomBuffer rom, int map, Entry? entry)
    {
        if (map is < 0 or >= 0xFF) throw new ArgumentOutOfRangeException(nameof(map));
        if (entry != null && entry.Flag is < 0 or > 0xFF) throw new InvalidOperationException("The night look follows story flags 00-FF.");
        var list = Read(rom).Where(e => e.Map != map).ToList();
        if (entry != null) list.Add(entry with { Map = map });
        list = list.OrderBy(e => e.Map).ToList();
        if (list.Count > MaxEntries) throw new InvalidOperationException($"At most {MaxEntries} maps can have a night look.");
        int block = Block(rom);
        if (list.Count == 0)
        {
            if (block >= 0) foreach (int s in Sites) rom.WriteBytes(s, SiteOriginal);
            return;
        }
        if (block < 0)
        {
            if (!CanInstall(rom)) throw new InvalidOperationException("The game's colour maths calls ($80:EFAF, $80:AF6B) aren't the US game's, so the night look can't be added.");
            block = L2Rom.Allocate(rom, BlockSize);
            rom.WriteBytes(block, new byte[BlockSize]);
            rom.WriteBytes(block, System.Text.Encoding.ASCII.GetBytes(Magic));
            rom.WriteBytes(block + CodeAt, Code(L2Rom.FileToSnes(block + TableAt), L2Rom.FileToSnes(block + MasksAt)));
            rom.WriteBytes(block + MasksAt, new byte[] { 0x01, 0x02, 0x04, 0x08, 0x10, 0x20, 0x40, 0x80 });
            int code = L2Rom.FileToSnes(block + CodeAt);
            foreach (int s in Sites) rom.WriteBytes(s, new byte[] { 0x22, (byte)code, (byte)(code >> 8), (byte)(code >> 16) });
        }
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            int at = block + TableAt + i * EntrySize;
            rom.WriteBytes(at, new[] { (byte)e.Map, (byte)e.Flag, (byte)e.When });
            rom.WriteBytes(at + 3, Looks[(int)e.Strength]);
        }
        rom.WriteByte(block + TableAt + list.Count * EntrySize, 0xFF);
    }

    // the routine (hand assembled; offsets in the comments). entry M 8, X 16, any DB
    private static byte[] Code(int table, int masks)
    {
        byte[] L(int a) => new[] { (byte)a, (byte)(a >> 8), (byte)(a >> 16) };
        var c = new List<byte>();
        void B(params byte[] b) => c.AddRange(b);
        B(0x08, 0xDA, 0x5A);                         // 00 PHP / PHX / PHY
        B(0xC2, 0x30);                               // 03 REP #$30
        B(0xA2, 0x00, 0x00);                         // 05 LDX #0
        B(0xE2, 0x20);                               // 08 SEP #$20
        B(0xBF); B(L(table));                        // 0A .loop: LDA.l table,X (map)
        B(0xC9, 0xFF);                               // 0E CMP #$FF
        B(0xF0, 0x7B);                               // 10 BEQ .done (8D)
        B(0xCF, 0xAC, 0x05, 0x7E);                   // 12 CMP.l $7E05AC (the map)
        B(0xD0, 0x68);                               // 16 BNE .next (80)
        B(0xBF); B(L(table + 2));                    // 18 LDA.l table+2,X (when)
        B(0xF0, 0x38);                               // 1C BEQ .apply (56): always
        B(0x48);                                     // 1E PHA
        B(0xC2, 0x20);                               // 1F REP #$20
        B(0xBF); B(L(table + 1));                    // 21 LDA.l table+1,X (flag)
        B(0x29, 0xFF, 0x00);                         // 25 AND #$00FF
        B(0xDA, 0x48);                               // 28 PHX / PHA
        B(0x4A, 0x4A, 0x4A);                         // 2A LSR x3
        B(0xAA);                                     // 2D TAX (flag / 8)
        B(0xBF, 0x7E, 0x07, 0x7E);                   // 2E LDA.l $7E077E,X
        B(0x29, 0xFF, 0x00);                         // 32 AND #$00FF
        B(0xA8);                                     // 35 TAY
        B(0x68);                                     // 36 PLA (flag)
        B(0x29, 0x07, 0x00);                         // 37 AND #$0007
        B(0xAA, 0x98);                               // 3A TAX / TYA
        B(0xE2, 0x20);                               // 3C SEP #$20
        B(0x3F); B(L(masks));                        // 3E AND.l masks,X
        B(0xA8);                                     // 42 TAY (the flag's bit)
        B(0xFA, 0x68);                               // 43 PLX / PLA (when)
        B(0xC0, 0x00, 0x00);                         // 45 CPY #0
        B(0xF0, 0x06);                               // 48 BEQ .off (50)
        B(0xC9, 0x01, 0xF0, 0x08);                   // 4A CMP #1 / BEQ .apply (56)
        B(0x80, 0x30);                               // 4E BRA .next (80)
        B(0xC9, 0x02, 0xF0, 0x02);                   // 50 .off: CMP #2 / BEQ .apply (56)
        B(0x80, 0x2A);                               // 54 BRA .next (80)
        for (int k = 0; k < 5; k++)                  // 56 .apply: the five bytes over the map file's copy
        { B(0xBF); B(L(table + 3 + k)); B(0x8F); B(L(0x7F0001 + k)); }
        B(0x80, 0x0D);                               // 7E BRA .done (8D)
        B(0xC2, 0x20);                               // 80 .next: REP #$20
        B(0x8A, 0x18, 0x69, EntrySize, 0x00);        // 82 TXA / CLC / ADC #8
        B(0xAA);                                     // 87 TAX
        B(0xE2, 0x20);                               // 88 SEP #$20
        B(0x82, 0x7D, 0xFF);                         // 8A BRL .loop (0A)
        B(0x7A, 0xFA, 0x28);                         // 8D .done: PLY / PLX / PLP
        B(0x5C, 0xF3, 0xF2, 0x80);                   // 90 JML $80F2F3
        if (c.Count != MasksAt - CodeAt) throw new InvalidOperationException($"night code is {c.Count:X} bytes, expected {MasksAt - CodeAt:X}");
        return c.ToArray();
    }
}
