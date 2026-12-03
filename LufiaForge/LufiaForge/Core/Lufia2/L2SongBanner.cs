using System.Globalization;
using System.Text;

namespace LufiaForge.Core.Lufia2;

// lufia 2: a song's name on screen for 3 seconds when it starts (tools/songbanner/l2songbanner.asm, 2026-12-01), for
// the randomizer's songs from other games. the names are a table in the patch's block: 64 songs x 32 bytes, a length
// then ASCII letters (0 = the game's own song, no banner). they show on row 1 of the text layer (BG3), field and
// battle, once the screen has been at full brightness for 40 frames and only on an empty row
public static partial class L2SongBanner
{
    public const int Songs = 64, EntrySize = 32, MaxLetters = 30;

    private static HookPatch? _patch;
    private static HookPatch Patch => _patch ??= new(Sites, Code with { CheckLength = TitlesAt });

    public static int BlockAt(RomBuffer rom) => rom.IsLufia2 ? Patch.AppliedAt(rom, L2Rom.SnesToFile) : -1;
    public static bool IsApplied(RomBuffer rom) => BlockAt(rom) >= 0;

    // why the patch can't go in, or null
    public static string? CantApply(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "This isn't a Lufia II ROM.";
        if (IsApplied(rom) || Patch.IsOriginal(rom)) return null;
        return "The game's frame or song-loading code isn't the US game's here (another patch changed $80:8634 or $80:944E), so song names can't be shown.";
    }

    public static void Apply(RomBuffer rom)
    {
        if (IsApplied(rom)) return;
        if (CantApply(rom) is string why) throw new InvalidOperationException(why);
        L2Rom.AllOrNothing(rom, () =>
        {
            int codeAt = L2Rom.Allocate(rom, Patch.Code.Bytes.Length);
            Patch.Write(rom, codeAt, L2Rom.FileToSnes(codeAt));
            return codeAt;
        });
    }

    // the name song shows (the patch goes in first); an empty name: no banner for it
    public static void SetTitle(RomBuffer rom, int song, string title)
    {
        if (song is < 0 or >= Songs) throw new ArgumentOutOfRangeException(nameof(song));
        Apply(rom);
        string text = Letters(title);
        var entry = new byte[EntrySize];
        entry[0] = (byte)text.Length;
        Encoding.ASCII.GetBytes(text).CopyTo(entry, 1);
        rom.WriteBytes(BlockAt(rom) + TitlesAt + song * EntrySize, entry);
    }

    // every song back to no banner (a run that changes the music again starts from none)
    public static void ClearTitles(RomBuffer rom)
    {
        int block = BlockAt(rom);
        if (block >= 0) rom.WriteBytes(block + TitlesAt, new byte[Songs * EntrySize]);
    }

    public static string Title(RomBuffer rom, int song)
    {
        int block = BlockAt(rom);
        if (block < 0 || song is < 0 or >= Songs) return "";
        int at = block + TitlesAt + song * EntrySize, length = Math.Min((int)rom.ReadByte(at), MaxLetters);
        return Encoding.ASCII.GetString(rom.ReadBytes(at + 1, length));
    }

    // a name in the letters the game's font has (its BG3 font: tile = ASCII, but no " # $ % & @ \ ^ ` { | }), at most
    // 30 (the screen is 32 tiles wide): accents dropped, & as "and", a long name cut at a space with ".." after it
    public static string Letters(string title)
    {
        var plain = new StringBuilder();
        foreach (char c in title.Replace("&", " and ").Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (c == '"' || c == '`') plain.Append('\'');
            else if (c is >= ' ' and < (char)0x7F && "#$%@\\^{|}".IndexOf(c) < 0) plain.Append(c);
            else if (char.IsWhiteSpace(c)) plain.Append(' ');
        }
        string text = string.Join(" ", plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= MaxLetters) return text;
        int cut = text.LastIndexOf(' ', MaxLetters - 2);
        return (cut > MaxLetters / 2 ? text[..cut] : text[..(MaxLetters - 2)]).TrimEnd() + "..";
    }
}
