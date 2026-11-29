namespace LufiaForge.Core.Lufia2;

// up to 10 playable heroes for lufia 2 (tools/heroes/l2heroes.asm, 2026-11-28). the game keeps its 7 hero blocks and
// slot numbers 0-6 everywhere; heroes 7-9 are new ones. a hero who isn't with the party can be moved out of its slot
// into cartridge ram (grown to 32 KB) so another hero gets the slot. a table there says which hero is in each slot:
// - event commands naming a hero (14 hero checks, 23, 29, B9, BA, 2B, 2C) and actor ids 7-9 go from hero to slot,
//   moving the hero into a slot first when it has none (a slot whose hero isn't in the party, never maxim's)
// - per-hero data (battle palette and sprite sheet, swing / cast animations, growth, start stats, EXP curve, map
//   sprite, menu sprite sheet and palette, who can equip / learn) goes from slot to hero
// - each save slot keeps its own copy, checked against the save's bytes (an old save loads with every hero at home)
// - a new hero's block is made the first time it gets a slot, by the game's own new-game code, from its record
// the new heroes' data lives in the patch's block: palette choice, animation hero (also its EXP curve), map sprite,
// sprite sheet, growth table, start stats, new-game record, and a byte per item / spell for who can equip / learn
public static partial class L2Heroes
{
    public const int First = 7, MaxNew = 3, Total = First + MaxNew, RecordSize = 64;
    // the ram the patch keeps its table and the stored heroes in
    public const int RamStart = 0x702000, RamEnd = 0x705000;

    private static HookPatch? _patch;
    // the data after the code (the new heroes) changes, so only the code is compared when finding the patch
    private static HookPatch Patch => _patch ??= new(Sites, Code with { CheckLength = AtHeroData });

    public static int BlockAt(RomBuffer rom) => rom.IsLufia2 ? Patch.AppliedAt(rom, L2Rom.SnesToFile) : -1;
    public static bool IsApplied(RomBuffer rom) => BlockAt(rom) >= 0;
    public static bool CanApply(RomBuffer rom) => IsApplied(rom) || Patch.IsOriginal(rom);

    // why the patch can't go in, or null
    public static string? CantApply(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "This isn't a Lufia II ROM.";
        if (CanApply(rom)) return null;
        var changed = Sites.Where(s => s.At + s.Original.Length > rom.Length || !rom.ReadBytes(s.At, s.Original.Length).AsSpan().SequenceEqual(s.Original))
            .Select(s => $"${L2Rom.FileToSnes(s.At) >> 16:X2}:{L2Rom.FileToSnes(s.At) & 0xFFFF:X4}").Take(6);
        return "The game code the new heroes need isn't the US game's here (another patch or a fan hack changed it at " +
               string.Join(", ", changed) + "), so they can't be added safely.";
    }

    public static void Apply(RomBuffer rom)
    {
        if (IsApplied(rom)) return;
        if (CantApply(rom) is string why) throw new InvalidOperationException(why);
        L2Rom.AllOrNothing(rom, () =>
        {
            int codeAt = L2Rom.Allocate(rom, Patch.Code.Bytes.Length);
            Patch.Write(rom, codeAt, L2Rom.FileToSnes(codeAt));
            rom.WriteBytes(codeAt + AtHeroData, new byte[] { (byte)'L', (byte)'F', (byte)'N', (byte)'H' });
            return codeAt;
        });
    }

    // how many new heroes the rom has (0 without the patch)
    public static int Count(RomBuffer rom) => BlockAt(rom) is int b and >= 0 ? Math.Min((int)rom.ReadByte(b + AtCount), MaxNew) : 0;

    // every hero of the rom: the game's 7 and the new ones
    public static int HeroCount(RomBuffer rom) => L2Characters.Count + Count(rom);

    public sealed class NewHero
    {
        public string Name { get; set; } = "";
        // the hero colour set it shows with (as $97:B411: 0 / 1 the game's, 2 up L2HeroPalettes')
        public int Palette { get; set; }
        // the game's hero (0-6) whose swing and cast animations and EXP curve it uses
        public int Style { get; set; }
        public int MapSprite { get; set; }
        // long address of its battle / menu sprite sheet (as $8E:E5C2)
        public int Sheet { get; set; }
        public int[][] Growth { get; set; } = Enumerable.Range(0, L2Characters.GrowthRows).Select(_ => new int[8]).ToArray();
        // HP MP STR AGL INT GUT MGR at level 1 (the game reads the low byte of each)
        public int[] Start { get; set; } = new int[7];
        public int Level { get; set; } = 1;
        public int Unknown { get; set; }
        public List<int> Spells { get; set; } = new();
        public int Exp { get; set; }
        // weapon, armor, shield, helmet, ring, jewel, field tool
        public int[] Equipment { get; set; } = new int[7];
        public int Ip { get; set; }
    }

    private static int Data(RomBuffer rom) => BlockAt(rom) is int b and >= 0 ? b : throw new InvalidOperationException("The new heroes patch isn't in this ROM.");

    public static NewHero Read(RomBuffer rom, int e)
    {
        int b = Data(rom), rec = b + AtRecX + e * RecordSize;
        var hero = new NewHero
        {
            Palette = rom.ReadByte(b + AtPalX + e),
            Style = Math.Min((int)rom.ReadByte(b + AtStyleX + e), L2Characters.Count - 1),
            MapSprite = rom.ReadByte(b + AtMapSprX + e),
            Sheet = (int)rom.ReadUInt24Le(b + AtSheetX + e * 3),
        };
        for (int r = 0; r < L2Characters.GrowthRows; r++)
            hero.Growth[r] = rom.ReadBytes(b + AtGrowthX + e * L2Characters.GrowthSize + r * 8, 8).Select(x => (int)x).ToArray();
        for (int i = 0; i < 7; i++) hero.Start[i] = rom.ReadUInt16Le(b + AtStartX + e * 14 + i * 2);
        hero.Name = System.Text.Encoding.ASCII.GetString(rom.ReadBytes(rec, 6)).TrimEnd('\0', ' ');
        hero.Level = Math.Max(1, (int)rom.ReadUInt16Le(rec + 6));
        hero.Unknown = rom.ReadUInt16Le(rec + 8);
        int p = rec + 10;
        while (rom.ReadByte(p) != 0xFF && hero.Spells.Count < 36 && p < rec + RecordSize - 18) hero.Spells.Add(rom.ReadByte(p++));
        p++;
        hero.Exp = rom.ReadByte(p) | rom.ReadByte(p + 1) << 8 | rom.ReadByte(p + 2) << 16;
        p += 3;
        for (int i = 0; i < 7; i++) hero.Equipment[i] = rom.ReadUInt16Le(p + i * 2);
        hero.Ip = rom.ReadByte(p + 14);
        return hero;
    }

    // the room a record has for spells: 64 bytes less name, level, ?, the FF, EXP, 7 items and IP
    public const int MaxSpells = RecordSize - 6 - 4 - 1 - 3 - 14 - 1;

    public static void Write(RomBuffer rom, int e, NewHero hero)
    {
        int b = Data(rom), rec = b + AtRecX + e * RecordSize;
        rom.WriteByte(b + AtPalX + e, (byte)Math.Clamp(hero.Palette, 0, L2HeroPalettes.GameSets + L2HeroPalettes.MaxNew - 1));
        rom.WriteByte(b + AtStyleX + e, (byte)Math.Clamp(hero.Style, 0, L2Characters.Count - 1));
        rom.WriteByte(b + AtMapSprX + e, (byte)hero.MapSprite);
        rom.WriteByte(b + AtSheetX + e * 3, (byte)hero.Sheet);
        rom.WriteByte(b + AtSheetX + e * 3 + 1, (byte)(hero.Sheet >> 8));
        rom.WriteByte(b + AtSheetX + e * 3 + 2, (byte)(hero.Sheet >> 16));
        // the file screen only has the game's heroes' sprites: the one with the same sheet, else the animation hero
        int look = Enumerable.Range(0, L2Characters.Count).FirstOrDefault(g => GameSheet(rom, g) == hero.Sheet, -1);
        rom.WriteByte(b + AtLookX + e, (byte)(look >= 0 ? look : Math.Clamp(hero.Style, 0, L2Characters.Count - 1)));
        for (int r = 0; r < L2Characters.GrowthRows; r++)
            for (int i = 0; i < 8; i++) rom.WriteByte(b + AtGrowthX + e * L2Characters.GrowthSize + r * 8 + i, (byte)Math.Clamp(hero.Growth[r][i], 0, 255));
        for (int i = 0; i < 7; i++) rom.WriteUInt16Le(b + AtStartX + e * 14 + i * 2, (ushort)Math.Clamp(hero.Start[i], 0, 255));
        var bytes = new List<byte>();
        var name = new byte[6];
        var nameBytes = System.Text.Encoding.ASCII.GetBytes(hero.Name.Length > 6 ? hero.Name[..6] : hero.Name);
        Array.Copy(nameBytes, name, nameBytes.Length);
        bytes.AddRange(name);
        int level = Math.Clamp(hero.Level, 1, L2Characters.MaxLevelOf(rom));
        bytes.Add((byte)level); bytes.Add((byte)(level >> 8));
        bytes.Add((byte)hero.Unknown); bytes.Add((byte)(hero.Unknown >> 8));
        bytes.AddRange(hero.Spells.Take(MaxSpells).Select(s => (byte)s));
        bytes.Add(0xFF);
        int exp = Math.Clamp(hero.Exp, 0, 0xFFFFFF);
        bytes.Add((byte)exp); bytes.Add((byte)(exp >> 8)); bytes.Add((byte)(exp >> 16));
        for (int i = 0; i < 7; i++) { bytes.Add((byte)hero.Equipment[i]); bytes.Add((byte)(hero.Equipment[i] >> 8)); }
        bytes.Add((byte)Math.Clamp(hero.Ip, 0, 255));
        while (bytes.Count < RecordSize) bytes.Add(0);
        rom.WriteBytes(rec, bytes.ToArray());
    }

    // new hero 7 + e can equip item / learn spell
    public static bool CanEquip(RomBuffer rom, int e, int item) => (rom.ReadByte(Data(rom) + AtEquipExt + (item & 0x1FF)) >> e & 1) != 0;
    public static bool CanLearn(RomBuffer rom, int e, int spell) => (rom.ReadByte(Data(rom) + AtLearnExt + (spell & 0xFF)) >> e & 1) != 0;

    public static void SetEquip(RomBuffer rom, int e, int item, bool can)
    {
        int at = Data(rom) + AtEquipExt + (item & 0x1FF);
        rom.WriteByte(at, (byte)(can ? rom.ReadByte(at) | 1 << e : rom.ReadByte(at) & ~(1 << e)));
    }

    public static void SetLearn(RomBuffer rom, int e, int spell, bool can)
    {
        int at = Data(rom) + AtLearnExt + (spell & 0xFF);
        rom.WriteByte(at, (byte)(can ? rom.ReadByte(at) | 1 << e : rom.ReadByte(at) & ~(1 << e)));
    }

    // the battle / menu sprite sheet of one of the game's heroes ($8E:E5C2)
    public const int SheetTable = 0x765C2;
    public static int GameSheet(RomBuffer rom, int h) => (int)rom.ReadUInt24Le(SheetTable + h * 3);
    // the palette choice of one of the game's heroes ($97:B411, the menus' copy is $86:9165)
    public const int PaletteTable = 0xBB411;

    // a new hero made from one of the game's (looks, animations, growth, start stats, start record, equip and learn
    // lists), named name. returns its number (7-9)
    public static int Add(RomBuffer rom, int from, string name)
    {
        if (from is < 0 or >= L2Characters.Count) throw new ArgumentOutOfRangeException(nameof(from));
        if (L2Characters.NameProblem(name) is string bad) throw new InvalidOperationException(bad);
        int made = -1;
        L2Rom.AllOrNothing(rom, () =>
        {
            Apply(rom);
            int e = Count(rom);
            if (e >= MaxNew) throw new InvalidOperationException($"The ROM has {MaxNew} new heroes already (10 in all).");
            var start = L2Characters.ReadStart(rom).Heroes[from];
            var hero = new NewHero
            {
                Name = name.Trim(),
                Palette = rom.ReadByte(PaletteTable + from),
                Style = from,
                MapSprite = from,
                Sheet = GameSheet(rom, from),
                Growth = Enumerable.Range(0, L2Characters.GrowthRows).Select(r => L2Characters.ReadGrowth(rom, from, r)).ToArray(),
                Start = L2Characters.Read(rom, from),
                Level = start.Level, Unknown = start.Unknown, Spells = start.Spells.ToList(), Exp = start.Exp,
                Equipment = start.Words.Take(7).ToArray(), Ip = start.Ip,
            };
            if (from != 0) hero.Equipment[6] = 0;   // maxim's field tool stays his
            Write(rom, e, hero);
            foreach (var item in L2Battle.Items(rom)) SetEquip(rom, e, item.Index, (item.EquipBy >> from & 1) != 0);
            foreach (var spell in L2Battle.Spells(rom)) SetLearn(rom, e, spell.Index, (spell.LearnBy >> from & 1) != 0);
            rom.WriteByte(Data(rom) + AtCount, (byte)(e + 1));
            made = First + e;
            return 0;
        });
        return made;
    }

    // takes the last new hero away (events that name it would then name nobody)
    public static void RemoveLast(RomBuffer rom)
    {
        int n = Count(rom);
        if (n == 0) return;
        int b = Data(rom), e = n - 1;
        rom.WriteBytes(b + AtRecX + e * RecordSize, new byte[RecordSize]);
        for (int i = 0; i < 0x200; i++) SetEquip(rom, e, i, false);
        for (int i = 0; i < 0x100; i++) SetLearn(rom, e, i, false);
        rom.WriteByte(b + AtCount, (byte)e);
    }

    // a whole hero battle sheet: 16 poses of 0x200 bytes (the pose table $97:B534 goes up to 0x1E00; the battle code
    // copies 0x200 bytes a pose), so a new hero's own sheet gets this much room
    public const int SheetSize = 0x2000;

    // the game hero (0-6) whose battle sheet new hero e shares, or -1 when it has its own
    public static int SharesSheet(RomBuffer rom, int e)
    {
        int sheet = Read(rom, e).Sheet;
        return Enumerable.Range(0, L2Characters.Count).FirstOrDefault(g => GameSheet(rom, g) == sheet, -1);
    }

    // gives new hero e a battle sheet of its own (a copy of the one it shows now) so importing over it changes only it.
    // returns the sheet's file offset
    public static int OwnSheet(RomBuffer rom, int e)
    {
        var hero = Read(rom, e);
        if (SharesSheet(rom, e) < 0) return L2Rom.SnesToFile(hero.Sheet);
        int from = L2Rom.SnesToFile(hero.Sheet);
        var bytes = rom.ReadBytes(from, Math.Min(SheetSize, rom.Length - from));
        int at = L2Rom.Allocate(rom, SheetSize);
        rom.WriteBytes(at, bytes);
        hero.Sheet = L2Rom.FileToSnes(at);
        Write(rom, e, hero);
        return at;
    }

    // a new hero's stats at level, the way the formula gives them (as L2Characters.StatsAt: the game adds 0-4 at random)
    public static int[] StatsAt(RomBuffer rom, NewHero hero, int level)
    {
        var sums = new int[7];
        for (int k = 1; k < Math.Min(level, L2Characters.MaxLevelOf(rom)); k++)
            for (int i = 0; i < 7; i++) sums[i] += hero.Growth[Math.Min(k / 8, L2Characters.GrowthRows - 1)][i];
        return hero.Start.Select((s, i) => (s & 0xFF) + (sums[i] >> 4)).ToArray();
    }

    // the map sprite actor id 7-9 shows in the open rom (L2Characters.NamesRom), -1 for any other id
    public static int MapSpriteOf(int actor)
    {
        var rom = L2Characters.NamesRom;
        if (rom == null || actor < First || actor >= Total) return -1;
        try { return actor - First < Count(rom) ? Read(rom, actor - First).MapSprite : -1; }
        catch (Exception) { return -1; }
    }

    // the names of the new heroes (7, 8, 9 in order)
    public static string[] NewNames(RomBuffer rom) => Enumerable.Range(0, Count(rom)).Select(e => Read(rom, e).Name).ToArray();
}
