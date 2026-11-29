namespace LufiaForge.Core.Lufia2;

// lufia 2: colour sets for the heroes' battle and menu sprites (tools/heropal/l2heropal.asm, 2026-11-28). the game has
// two at $97:CCF8 (set 0, most heroes) and $97:CD18 (set 1, guy's), and a hero's choice is a byte in $97:B411 (battles)
// and $86:9165 (menus). the patch lets a choice be any set: from 2 up they're in its block.
// - menus show every party member with its own set
// - a battle has only two sprite rows for heroes (4 and 5; 6 is the hit flash, 7 the capsule monster): the lowest set
//   in the party gets the first, the next one the second, and a third different set shows with the first one's colours
// a new hero's choice (L2Heroes) is its palette byte, the same numbers
public static partial class L2HeroPalettes
{
    public const int GameSets = 2, MaxNew = 30;
    public const int BattleTable = 0xBB411, MenuTable = 0x31165;
    public static readonly int GameSetsAt = L2Rom.SnesToFile(0x97CCF8);

    private static HookPatch? _patch;
    // the sets after the code change, so only the code is compared when finding the patch
    private static HookPatch Patch => _patch ??= new(Sites, Code with { CheckLength = AtPalData });

    public static int BlockAt(RomBuffer rom) => rom.IsLufia2 ? Patch.AppliedAt(rom, L2Rom.SnesToFile) : -1;
    public static bool IsApplied(RomBuffer rom) => BlockAt(rom) >= 0;
    public static bool CanApply(RomBuffer rom) => IsApplied(rom) || Patch.IsOriginal(rom);

    // why the patch can't go in, or null
    public static string? CantApply(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "This isn't a Lufia II ROM.";
        if (CanApply(rom)) return null;
        var changed = Sites.Where(s => s.At + s.Original.Length > rom.Length || !rom.ReadBytes(s.At, s.Original.Length).AsSpan().SequenceEqual(s.Original))
            .Select(s => $"${L2Rom.FileToSnes(s.At) >> 16:X2}:{L2Rom.FileToSnes(s.At) & 0xFFFF:X4}");
        return "The game code that loads the heroes' colours isn't the US game's here (another patch or a fan hack changed it at " +
               string.Join(", ", changed) + "), so new colour sets can't be added safely.";
    }

    public static void Apply(RomBuffer rom)
    {
        if (IsApplied(rom)) return;
        if (CantApply(rom) is string why) throw new InvalidOperationException(why);
        L2Rom.AllOrNothing(rom, () =>
        {
            int codeAt = L2Rom.Allocate(rom, Patch.Code.Bytes.Length);
            Patch.Write(rom, codeAt, L2Rom.FileToSnes(codeAt));
            rom.WriteBytes(codeAt + AtPalData, "LFHP"u8.ToArray());
            return codeAt;
        });
    }

    // how many sets were added (0 without the patch)
    public static int Count(RomBuffer rom) => BlockAt(rom) is int b and >= 0 ? Math.Min((int)rom.ReadByte(b + AtCount), MaxNew) : 0;

    // every set: the game's two and the added ones
    public static int SetCount(RomBuffer rom) => GameSets + Count(rom);

    // file offset of set n's 16 colours (colour 0 is see-through)
    public static int SetAt(RomBuffer rom, int n)
    {
        if (n is >= 0 and < GameSets) return GameSetsAt + n * 32;
        if (n < GameSets || n >= SetCount(rom)) throw new ArgumentOutOfRangeException(nameof(n));
        return BlockAt(rom) + AtPal + (n - GameSets) * 32;
    }

    public static string SetName(int n) => n switch
    {
        0 => "Hero colours 1 (most heroes)",
        1 => "Hero colours 2 (Guy's)",
        _ => $"Hero colours {n + 1}",
    };

    public static int[] Colours(RomBuffer rom, int n) => Enumerable.Range(0, 16).Select(c => rom.ReadUInt16Le(SetAt(rom, n) + c * 2) & 0x7FFF).ToArray();

    // adds a set (the patch goes in first if needed). returns its number
    public static int Add(RomBuffer rom, IReadOnlyList<int> colours) => L2Rom.AllOrNothing(rom, () =>
    {
        Apply(rom);
        int count = Count(rom);
        if (count >= MaxNew) throw new InvalidOperationException($"There are already {MaxNew} new hero colour sets, the most Lufia Forge keeps.");
        int b = BlockAt(rom);
        rom.WriteUInt16Le(b + AtCount, (ushort)(count + 1));
        int n = GameSets + count, at = SetAt(rom, n);
        for (int c = 0; c < 16; c++) rom.WriteUInt16Le(at + c * 2, (ushort)(c < colours.Count ? colours[c] & 0x7FFF : 0));
        return n;
    });

    // the set a hero (0-6 the game's, 7-9 new ones) shows with
    public static int ChoiceOf(RomBuffer rom, int hero)
    {
        int n = hero < L2Characters.Count ? rom.ReadByte(BattleTable + hero) : L2Heroes.Read(rom, hero - L2Characters.Count).Palette;
        return n < SetCount(rom) ? n : 0;
    }

    // gives a hero a set (the patch goes in for one from 2 up). true if it changed
    public static bool SetChoice(RomBuffer rom, int hero, int n)
    {
        if (n < 0 || n >= SetCount(rom)) throw new ArgumentOutOfRangeException(nameof(n));
        if (ChoiceOf(rom, hero) == n && (hero >= L2Characters.Count || rom.ReadByte(MenuTable + hero) == n)) return false;
        if (n >= GameSets) Apply(rom);
        if (hero < L2Characters.Count)
        {
            rom.WriteByte(BattleTable + hero, (byte)n);
            rom.WriteByte(MenuTable + hero, (byte)n);
        }
        else
        {
            var record = L2Heroes.Read(rom, hero - L2Characters.Count);
            record.Palette = n;
            L2Heroes.Write(rom, hero - L2Characters.Count, record);
        }
        return true;
    }

    // the heroes showing set n
    public static List<int> HeroesUsing(RomBuffer rom, int n) =>
        Enumerable.Range(0, L2Heroes.HeroCount(rom)).Where(h => ChoiceOf(rom, h) == n).ToList();
}
