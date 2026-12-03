using static LufiaForge.Core.Lufia2.L2AiScripts;

namespace LufiaForge.Core.Lufia2.Randomizer;

public static partial class L2Randomizer
{
    // the new statuses a monster or a weapon may cause: all but piety and regen (they help)
    private static readonly int[] Harmful = { 0, 1, 2, 3, 4, 5, 6, 9, 10, 11, 12, 13, 14, 15 };

    private static bool StatusesOn(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        // Run puts them in first; when that couldn't be done, Skipped says why
        return options.NewStatuses && L2StatusPatch.IsApplied(rom);
    }

    // a status step, or nothing when that script can't be changed
    private static bool TrySet(RomBuffer rom, Kind kind, int index, L2StatusSteps.What what, int status, int value)
    {
        try { return L2StatusSteps.Set(rom, kind, index, what, status, value); }
        catch (InvalidOperationException) { return false; }
    }

    // items: equipment stats and prices, who can wear what; weapons cause and armor resists new statuses
    private static void RandomizeItems(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "items");
        bool statuses = StatusesOn(rom, options, report);
        int changed = 0, wearers = 0, causes = 0, resists = 0;
        foreach (var item in catalog.Items)
        {
            if (Catalog.IsStory(item) || item.Name.Trim().Length == 0) continue;
            bool any = false;
            if (item.Price > 0) { item.Price = (ushort)rng.Mutate(item.Price, r, 1, 65000); any = true; }
            if (item.EquipType is > 0 and < 64)
            {
                foreach (int bit in item.Values.Keys.Where(b => b is >= 0x10 and <= 0x400).ToList())
                {
                    int v = (short)item.Values[bit];
                    if (v == 0) continue;
                    int moved = rng.Mutate(Math.Abs(v), r, 1, 999) * Math.Sign(v);
                    item.Values[bit] = (ushort)(short)moved;
                }
                // who can wear it: one hero more or less now and then (always someone)
                if (rng.Chance(0.4 * r))
                {
                    int by = item.EquipBy ^ (1 << rng.Next(L2Rom.Heroes.Length));
                    if ((by & 0x7F) != 0) { item.EquipBy = (byte)by; wearers++; }
                }
                any = true;
            }
            if (!any) continue;
            L2Battle.WriteItem(rom, item);
            changed++;
            if (!statuses || item.EquipType is 0 or >= 64) continue;
            if (item.EquipType == 1 && rng.Chance(0.3 * r))
            {
                int status = rng.Pick(Harmful);
                if (TrySet(rom, Kind.Weapon, item.Index, L2StatusSteps.What.Cause, status, rng.Range(10, 30))) causes++;
            }
            else if (item.EquipType > 1 && rng.Chance(0.3 * r))
            {
                int status = rng.Next(16);
                if (TrySet(rom, Kind.Armor, item.Index, L2StatusSteps.What.Resist, status, rng.Range(40, 100))) resists++;
            }
        }
        report.Summary.Add($"Items: {changed} changed (worth, equipment stats), {wearers} with someone new who can wear them" +
            (statuses ? $", {causes} weapons cause a new status, {resists} pieces of armor resist one." : "."));
    }

    // spells: who learns them, MP and price
    private static void RandomizeSpells(RomBuffer rom, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "spells");
        var spells = L2Battle.Spells(rom);
        int learners = spells.Aggregate(0, (acc, s) => acc | s.LearnBy) & 0x7F;
        var heroes = Enumerable.Range(0, 7).Where(h => (learners >> h & 1) != 0).ToList();
        int moved = 0;
        foreach (var s in spells)
        {
            if (s.Name.Trim().Length == 0) continue;
            if (s.Mp > 0) s.Mp = (ushort)rng.Mutate(s.Mp, r, 1, 999);
            if (s.Price > 0) s.Price = (ushort)rng.Mutate(s.Price, r, 1, 65000);
            if (s.LearnBy != 0 && heroes.Count > 0 && rng.Chance(r))
            {
                int count = Math.Clamp(System.Numerics.BitOperations.PopCount((uint)s.LearnBy), 1, heroes.Count);
                var pick = heroes.ToList();
                rng.Shuffle(pick);
                s.LearnBy = (byte)(s.LearnBy & 0x80 | pick.Take(count).Aggregate(0, (acc, h) => acc | 1 << h));
                moved++;
            }
            L2Battle.WriteSpell(rom, s);
        }
        report.Summary.Add($"Spells: {moved} learned by other heroes, MP and prices changed.");
        foreach (var s in spells.Where(s => s.LearnBy != 0 && s.Name.Trim().Length > 0))
            report.Add(L2RandomizerReport.Spells, "Who learns them", s.Name.Trim(), string.Join(", ", Enumerable.Range(0, 7).Where(h => (s.LearnBy >> h & 1) != 0).Select(h => L2Rom.Heroes[h])));
    }

    // the monsters story battles use (bosses): their stats move half as far
    private static HashSet<int> Bosses(RomBuffer rom)
    {
        var set = new HashSet<int>();
        for (int b = 0; b < L2Encounters.StoryBattleCount(rom); b++)
            try { foreach (var (m, _, _) in L2Encounters.StoryBattle(rom, b)) if (m != 0xFF) set.Add(m); } catch (Exception) { }
        return set;
    }

    // monsters: stats, EXP, gold, what they drop; new statuses their attacks cause and they resist
    private static void RandomizeMonsters(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "monsters");
        bool statuses = StatusesOn(rom, options, report);
        var bosses = Bosses(rom);
        int changed = 0, drops = 0, causes = 0, resists = 0;
        foreach (var m in L2Battle.Monsters(rom))
        {
            if (m.Unused || m.SameAs >= 0 || m.Name.Trim().Length == 0) continue;
            double mr = bosses.Contains(m.Index) ? r / 2 : r;
            m.Hp = (ushort)rng.Mutate(m.Hp, mr, 1, 65535);
            m.Mp = (ushort)rng.Mutate(m.Mp, mr, 0, 65535);
            m.Atp = (ushort)rng.Mutate(m.Atp, mr, 1, 999);
            m.Dfp = (ushort)rng.Mutate(m.Dfp, mr, 0, 999);
            m.Agl = (byte)rng.Mutate(m.Agl, mr, 1, 255);
            m.Int = (byte)rng.Mutate(m.Int, mr, 0, 255);
            m.Gut = (byte)rng.Mutate(m.Gut, mr, 0, 255);
            m.Mgr = (byte)rng.Mutate(m.Mgr, mr, 0, 255);
            m.Exp = (ushort)rng.Mutate(m.Exp, r, 0, 65535);
            m.Gold = (ushort)rng.Mutate(m.Gold, r, 0, 65535);
            if (m.DropAt >= 0 && m.DropItem >= 0 && !catalog.Story.Contains(m.DropItem) && m.DropItem < catalog.Items.Count)
            {
                m.DropItem = catalog.Similar(rng, m.DropItem, r);
                m.DropChance = Math.Clamp(rng.Mutate(Math.Max(1, m.DropChance), r, 1, 127), 1, 127);
                drops++;
            }
            L2Battle.WriteMonster(rom, m);
            changed++;
            if (!statuses) continue;
            if (rng.Chance(0.35 * r) && TrySet(rom, Kind.MonsterAttack, m.Index, L2StatusSteps.What.Cause, rng.Pick(Harmful), rng.Range(10, 30))) causes++;
            if (rng.Chance(0.35 * r) && TrySet(rom, Kind.MonsterDefense, m.Index, L2StatusSteps.What.Resist, rng.Next(16), rng.Range(50, 100))) resists++;
        }
        report.Summary.Add($"Monsters: {changed} with new stats, EXP and gold, {drops} drop something else" +
            (statuses ? $", {causes} attack with a new status, {resists} resist one." : "."));
    }

    // treasure: each chest's item becomes one of about the same worth. story items stay, and so does gold
    private static void RandomizeChests(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "chests");
        int changed = 0, kept = 0;
        for (int map = 2; map < L2Maps.Count(rom); map++)
        {
            List<L2Chests.Chest> chests;
            try { chests = L2Chests.Read(rom, map); } catch (Exception) { continue; }
            foreach (var c in chests)
            {
                if (c.Item >= catalog.Items.Count || catalog.Story.Contains(c.Item)) { kept++; continue; }
                c.Item = catalog.Similar(rng, c.Item, Math.Max(r, 0.2));
                L2Chests.WriteItem(rom, c);
                changed++;
                report.Add(L2RandomizerReport.Treasure, PlaceName(rom, map), $"({c.X},{c.Y})", catalog.Items[c.Item].Name.Trim());
            }
        }
        report.Summary.Add($"Treasure: {changed} chests hold something else ({kept} story items and gold left in place).");
    }

    // shops: each list gets other things of its kind and about the same worth, no two the same
    private static void RandomizeShops(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "shops");
        var spells = L2Battle.Spells(rom).Where(s => s.LearnBy != 0 && s.Name.Trim().Length > 0).OrderBy(s => s.Price).Select(s => s.Index).ToList();
        int lists = 0;
        foreach (var shop in L2Shops.All(rom))
        {
            var newLists = L2Shops.Lists(shop);
            bool any = false;
            foreach (var bit in newLists.Keys.ToList())
            {
                var entries = newLists[bit].ToList();
                if (entries.Count == 0) continue;
                Func<L2Battle.Item, bool>? kind = bit switch
                {
                    2 => it => it.EquipType == 0,
                    3 => it => it.EquipType == 1,
                    4 => it => it.EquipType is > 1 and < 64,
                    _ => null,
                };
                var result = new List<int>();
                foreach (int e in entries)
                {
                    int pick = e;
                    for (int tries = 0; tries < 12; tries++)
                    {
                        pick = bit == 5 ? SimilarSpell(rng, spells, e, r) : kind != null && !catalog.Story.Contains(e) ? catalog.Similar(rng, e, Math.Max(r, 0.2), kind) : e;
                        if (!result.Contains(pick)) break;
                    }
                    if (result.Contains(pick)) pick = e;
                    if (result.Contains(pick)) continue;
                    result.Add(pick);
                }
                if (result.Count == 0) result = entries;
                newLists[bit] = result;
                any = true;
            }
            if (!any) continue;
            try
            {
                L2Shops.Rewrite(rom, shop.Id, shop.Look, shop.Mask, newLists);
                lists++;
                var towns = L2Shops.UsedOn(rom, shop.Id).Select(m => L2Maps.Name(rom, m).Trim()).Where(n => n.Length > 0 && n.All(c => char.IsLetterOrDigit(c) || " '.-".Contains(c))).Distinct().ToList();
                string where = $"Shop {shop.Id:X2}" + (towns.Count > 0 ? ": " + string.Join(", ", towns) : "");
                foreach (int i in newLists.Where(kv => kv.Key != 5).SelectMany(kv => kv.Value).Where(i => i < catalog.Items.Count))
                    report.Add(L2RandomizerReport.Shops, where, catalog.Items[i].Name.Trim(), $"{catalog.Items[i].Price,6} GP");
            }
            catch (Exception ex) { report.Skipped.Add($"Shop {shop.Id:X2}: {ex.Message}"); }
        }
        report.Summary.Add($"Shops: {lists} shops sell other things.");
    }

    private static int SimilarSpell(Rng rng, List<int> spells, int spell, double r)
    {
        int at = spells.IndexOf(spell);
        if (at < 0) return spell;
        int reach = Math.Max(1, (int)Math.Round(spells.Count * 0.25 * Math.Max(r, 0.2)));
        return spells[Math.Clamp(at + rng.Range(-reach, reach), 0, spells.Count - 1)];
    }

    // capsule monsters: their stats
    private static void RandomizeCapsules(RomBuffer rom, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "capsules");
        int changed = 0;
        foreach (var c in L2Capsules.All(rom))
        {
            for (int i = 0; i < c.Stats.Length; i++) c.Stats[i] = rng.Mutate(c.Stats[i], r, 1, i == 0 ? 65535 : 999);
            L2Capsules.Write(rom, c);
            changed++;
        }
        report.Summary.Add($"Capsule monsters: {changed} forms with new stats.");
    }

    // heroes: starting stats, growth and starting equipment (something of the same kind they can wear)
    private static void RandomizeHeroes(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "heroes");
        for (int c = 0; c < L2Characters.Count; c++)
        {
            var stats = L2Characters.Read(rom, c);
            L2Characters.Write(rom, c, stats.Select(v => rng.Mutate(v, r, 1, 999)).ToArray());
            for (int row = 0; row < L2Characters.GrowthRows; row++)
                L2Characters.WriteGrowth(rom, c, row, L2Characters.ReadGrowth(rom, c, row).Select(v => rng.Mutate(v, r / 2, 0, 255)).ToArray());
        }
        var start = L2Characters.ReadStart(rom);
        for (int c = 0; c < start.Heroes.Count; c++)
        {
            var words = start.Heroes[c].Words;
            for (int slot = 0; slot < words.Length && slot < 6; slot++)
            {
                int item = words[slot];
                if (item <= 0 || item >= catalog.Items.Count || catalog.Story.Contains(item)) continue;
                int type = catalog.Items[item].EquipType, hero = c;
                words[slot] = catalog.Similar(rng, item, r, it => it.EquipType == type && (it.EquipBy >> hero & 1) != 0);
            }
            report.Add(L2RandomizerReport.Heroes, "Starting equipment", L2Rom.Heroes[c], string.Join(", ", words.Take(6).Where(w => w > 0 && w < catalog.Items.Count).Select(w => catalog.Items[w].Name.Trim())));
        }
        L2Characters.WriteStart(rom, start);
        report.Summary.Add("Heroes: starting stats, growth and starting equipment changed.");
    }

    // the monsters met on each map and the world map: every monster of the random battle groups becomes one of about
    // the same level (bosses and story battles stay)
    private static void RandomizeMapMonsters(RomBuffer rom, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "maps");
        var monsters = L2Battle.Monsters(rom);
        var bosses = Bosses(rom);
        var used = new HashSet<int>();
        for (int g = 0; g < L2Encounters.GroupCount; g++)
            foreach (int m in L2Encounters.Group(rom, g)) if (m != 0xFF && m < monsters.Count) used.Add(m);
        var pool = used.Where(m => !bosses.Contains(m) && !monsters[m].Unused).OrderBy(m => monsters[m].Level).ThenBy(m => m).ToList();
        if (pool.Count < 2) { report.Skipped.Add("Monsters on the maps: too few kinds of monster to swap."); return; }
        int changed = 0;
        for (int g = 0; g < L2Encounters.GroupCount; g++)
        {
            var group = L2Encounters.Group(rom, g);
            var map = new Dictionary<int, int>();   // the same monster twice in a group stays the same twice
            for (int i = 0; i < group.Length; i++)
            {
                int m = group[i];
                if (m == 0xFF || !pool.Contains(m)) continue;
                if (!map.TryGetValue(m, out int swap))
                {
                    int at = pool.IndexOf(m), reach = Math.Max(1, (int)Math.Round(pool.Count * 0.12 * r));
                    swap = pool[Math.Clamp(at + rng.Range(-reach, reach), 0, pool.Count - 1)];
                    map[m] = swap;
                }
                group[i] = swap;
            }
            L2Encounters.WriteGroup(rom, g, group);
            changed++;
        }
        report.Summary.Add($"Monsters on the maps: {changed} battle groups meet other monsters of about the same level.");
    }
}
