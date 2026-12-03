namespace LufiaForge.Core.Lufia2.Randomizer;

// the spoiler file's monster section: a box of stats a monster as the run left it (like beyond chaos's), what it drops,
// where it's met and what it looks like now
public static partial class L2Randomizer
{
    private static void MonsterBoxes(RomBuffer rom, L2RandomizerReport report)
    {
        var monsters = L2Battle.Monsters(rom);
        var items = L2Battle.Items(rom);
        // where each monster is met: the maps whose field monsters fight a group with it, the world map's zones
        var where = new Dictionary<int, List<string>>();
        void Met(int monster, string place)
        {
            if (!where.TryGetValue(monster, out var list)) where[monster] = list = new();
            if (!list.Contains(place)) list.Add(place);
        }
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            try
            {
                var (listAt, length) = L2Encounters.MapList(rom, map);
                if (length <= 0) continue;
                string place = L2Maps.Name(rom, map).Trim();
                if (place.Length == 0 || !place.All(c => char.IsLetterOrDigit(c) || " '.-".Contains(c))) place = $"map {map:X2}";
                for (int i = 0; i < length; i++)
                {
                    int group = rom.ReadByte(listAt + i);
                    if (group >= L2Encounters.GroupCount) continue;
                    foreach (int m in L2Encounters.Group(rom, group)) if (m != 0xFF) Met(m, place);
                }
            }
            catch (Exception) { }
        }
        try
        {
            for (int zone = 1; zone < L2Encounters.ZoneCountIn(rom); zone++)
                foreach (var slot in L2Encounters.ZoneGroups(rom, zone))
                    foreach (int m in L2Encounters.Group(rom, slot.Group)) if (m != 0xFF) Met(m, "the world map");
        }
        catch (Exception) { }

        // one box a monster (a boss met twice once), by name
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in monsters.Where(m => !m.Unused && m.Name.Trim().Length > 0).OrderBy(m => m.Name.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            string name = m.Name.Trim();
            if (!seen.Add(name)) continue;
            string Cell(string label, int value) => $"{label,-5}{value,6}";
            var cells = new[]
            {
                new[] { Cell("HP:", m.Hp), Cell("ATP:", m.Atp), Cell("AGL:", m.Agl) },
                new[] { Cell("MP:", m.Mp), Cell("DFP:", m.Dfp), Cell("INT:", m.Int) },
                new[] { Cell("EXP:", m.Exp), Cell("GUT:", m.Gut), Cell("MGR:", m.Mgr) },
                new[] { Cell("GOLD:", m.Gold), new string(' ', 11), new string(' ', 11) },
            };
            var box = new List<string> { new('~', 40), $"{name} (level {m.Level})" };
            string edge = new('-', 3 * 11 + 3 * 3 - 1);
            box.Add("/" + edge + "\\");
            foreach (var row in cells) box.Add("| " + string.Join(" | ", row) + " |");
            box.Add("\\" + edge + "/");
            box.Add("DROPS: " + (m.DropAt > 0 && m.DropItem > 0 && m.DropItem < items.Count ? $"{items[m.DropItem].Name.Trim()} (drop chance {m.DropChance} of 127)" : "nothing"));
            // every record of the name counts for where it's met
            var places = monsters.Where(x => string.Equals(x.Name.Trim(), name, StringComparison.OrdinalIgnoreCase))
                .SelectMany(x => where.TryGetValue(x.Index, out var list) ? list : new List<string>()).Distinct().ToList();
            box.Add("MET IN: " + (places.Count > 0 ? string.Join(", ", places) : "story battles only (or nowhere)"));
            if (report.MonsterNotes.TryGetValue(name, out var notes)) box.AddRange(notes);
            report.AddBlock(L2RandomizerReport.Monsters, string.Join("\n", box));
        }
    }
}
