using System.Text.RegularExpressions;

namespace LufiaForge.Core.Lufia2;

// turning one of the 7 hero slots into a new hero (the game has room for exactly 7: RAM, saves, menus and the
// who-can-equip bits are all built for 7, the ids after Lexis are the capsule monsters). the name lives in the hero's
// new-game record (L2Characters), the game copies it to the hero's RAM block and the menus and battles show that.
// the dialogue doesn't: it has the names typed in (only Maxim's is a code, the name picked at the start), so a new
// name gets written into every line that says the old one
public static class L2HeroMaker
{
    private static Regex Word(string name) => new($@"(?<![A-Za-z]){Regex.Escape(name)}(?![a-z])");

    // the dialogue lines (all maps) that say name as a word ("Selan's" counts, "Tiara" doesn't for Tia)
    public static List<L2Events.Line> LinesSaying(RomBuffer rom, string name)
    {
        var word = Word(name);
        var list = new List<L2Events.Line>();
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            try { list.AddRange(L2Events.Lines(rom, map).Where(l => word.IsMatch(l.Text))); }
            catch (Exception) { }
        }
        return list;
    }

    // writes newName for oldName in every line of dialogue that says it. a line that's longer now gets its map's
    // events laid out again (as the Text page does). returns how many lines changed and the ones that couldn't be
    public static (int Changed, List<string> NotDone) RenameInTexts(RomBuffer rom, string oldName, string newName, Action<int, int>? progress = null)
    {
        var word = Word(oldName);
        int changed = 0, count = L2Maps.Count(rom);
        var notDone = new List<string>();
        for (int map = 0; map < count; map++)
        {
            progress?.Invoke(map, count);
            // offsets move when a map's events get laid out again, so the lines are read again after every write
            var skipped = new HashSet<string>();
            for (int guard = 0; guard < 400; guard++)
            {
                List<L2Events.Line> lines;
                try { lines = L2Events.Lines(rom, map); } catch (Exception) { break; }
                var line = lines.FirstOrDefault(l => word.IsMatch(l.Text) && !skipped.Contains(l.Text));
                if (line == null) break;
                string text = word.Replace(line.Text, newName);
                try
                {
                    L2Rom.AllOrNothing(rom, () => L2Events.WriteText(rom, line, text));
                    changed++;
                }
                catch (Exception ex)
                {
                    skipped.Add(line.Text);
                    notDone.Add($"map {map:X2}: \"{Short(line.Text)}\" ({ex.Message})");
                }
            }
        }
        progress?.Invoke(count, count);
        return (changed, notDone);
    }

    private static string Short(string text)
    {
        text = text.Replace("\n", " ").Replace("[WAIT]", "").Replace("[END]", "").Replace("[CHOICE]", "").Trim();
        return text.Length > 40 ? text[..40] + "..." : text;
    }

    // what a new hero can take over from another one
    [Flags]
    public enum Part { None = 0, Stats = 1, Growth = 2, Equip = 4, Magic = 8, Start = 16 }

    // hero to gets from's starting stats, growth and EXP curve, the right to equip what from can, the right to learn
    // the spells from can, and/or from's level, EXP, magic and equipment at the start (the name and looks stay).
    // returns what was done, in words
    public static string CopyFrom(RomBuffer rom, int from, int to, Part parts)
    {
        if (from == to || from is < 0 or >= L2Characters.Count || to is < 0 or >= L2Characters.Count) return "";
        var done = new List<string>();
        if (parts.HasFlag(Part.Stats))
        {
            L2Characters.Write(rom, to, L2Characters.Read(rom, from));
            done.Add("starting stats");
        }
        if (parts.HasFlag(Part.Growth))
        {
            for (int row = 0; row < L2Characters.GrowthRows; row++) L2Characters.WriteGrowth(rom, to, row, L2Characters.ReadGrowth(rom, from, row));
            L2Characters.WriteExpBase(rom, to, L2Characters.ReadExpBase(rom, from));
            done.Add("growth and EXP curve");
        }
        if (parts.HasFlag(Part.Equip))
        {
            int items = 0;
            foreach (var item in L2Battle.Items(rom))
            {
                int by = item.EquipBy & ~(1 << to) | (item.EquipBy >> from & 1) << to;
                if (by == item.EquipBy) continue;
                rom.WriteByte(item.Offset + 8, (byte)by);
                items++;
            }
            done.Add($"what they can equip ({items} item{(items == 1 ? "" : "s")} changed)");
        }
        if (parts.HasFlag(Part.Magic))
        {
            int spells = 0;
            foreach (var spell in L2Battle.Spells(rom))
            {
                int by = spell.LearnBy & ~(1 << to) | (spell.LearnBy >> from & 1) << to;
                if (by == spell.LearnBy) continue;
                rom.WriteByte(spell.Offset + 0x0A, (byte)by);
                spells++;
            }
            done.Add($"what magic they can learn ({spells} spell{(spells == 1 ? "" : "s")} changed)");
        }
        if (parts.HasFlag(Part.Start))
        {
            var start = L2Characters.ReadStart(rom);
            var source = start.Heroes[from];
            var target = start.Heroes[to];
            target.Level = source.Level; target.Exp = source.Exp; target.Ip = source.Ip;
            for (int i = 0; i < target.Words.Length && i < source.Words.Length; i++) target.Words[i] = source.Words[i];
            // maxim's 7th word is his field tool, nobody else uses theirs
            if (to != 0 && target.Words.Length > 6) target.Words[6] = 0;
            L2Characters.WriteRecord(rom, target);
            string magic = "";
            if (L2StartSpells.CanChange(rom))
            {
                L2StartSpells.Set(rom, to, L2StartSpells.Of(rom, from));
                magic = ", magic";
            }
            done.Add($"level, EXP{magic} and equipment at the start");
        }
        return string.Join(", ", done);
    }
}
