namespace LufiaForge.Core.Lufia2.Randomizer;

// fun extras, ideas from beyond chaos (the final fantasy vi randomizer by the ff6 beyond chaos team): IP attacks on
// other gear, "riddler" names for items that changed a lot, a bingo card, more EXP and gold, no world map battles,
// the songs shuffled, a random party for the last battle. lufia forge's own code, only the ideas are theirs
public static partial class L2Randomizer
{
    // IP attacks

    // the IP attack an item gives (its record's word, or one we added), 0 = none
    private static int IpOf(RomBuffer rom, L2Battle.Item item) =>
        item.Values.TryGetValue(0x8000, out var word) ? word : L2AiScripts.ItemAddedWords(rom, item.Index).GetValueOrDefault(0x8000);

    private static void SetIp(RomBuffer rom, L2Battle.Item item, int ip)
    {
        if (item.Values.ContainsKey(0x8000)) { item.Values[0x8000] = (ushort)ip; L2Battle.WriteItem(rom, item); }
        else L2AiScripts.SetItemAddedWord(rom, item.Index, 0x8000, ip);
    }

    // gear trades IP attacks with gear of about the same worth (further apart the more random), and the attacks' IP
    // costs move a little. the dual blade keeps its own
    private static void ShuffleIpAttacks(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "ip attacks");
        var gear = catalog.Items.Where(it => it.EquipType is > 0 and < 64 && !Catalog.IsStory(it) && it.Index != 0x036 && it.Name.Trim().Length > 0 && IpOf(rom, it) > 0)
            .OrderBy(it => it.Price).ThenBy(it => it.Index).ToList();
        if (gear.Count < 2) { report.Skipped.Add("IP attacks: no gear with an IP attack to trade."); return; }
        var before = gear.Select(it => IpOf(rom, it)).ToList();
        var ips = before.ToList();
        // at randomness 1 an attack can land anywhere on the list, at 0.5 within half of it
        int reach = Math.Max(1, (int)Math.Round(gear.Count * Math.Max(r, 0.15)));
        for (int i = 0; i < ips.Count; i++)
        {
            int j = Math.Clamp(i + rng.Range(-reach, reach), 0, ips.Count - 1);
            (ips[i], ips[j]) = (ips[j], ips[i]);
        }
        var attacks = L2Battle.IpAttacks(rom);
        string Name(int ip) => ip > 0 && ip <= attacks.Count ? attacks[ip - 1].Name.Trim() : $"IP {ip:X2}";
        int moved = 0;
        for (int i = 0; i < gear.Count; i++)
        {
            if (ips[i] == before[i]) continue;
            SetIp(rom, gear[i], ips[i]);
            report.Add(L2RandomizerReport.Gear, "IP attacks", gear[i].Name.Trim(), Name(ips[i]), $"(was {Name(before[i])})");
            moved++;
        }
        // costs: the ones gear has now, a dual blade style 255 stays
        int costs = 0;
        foreach (int ip in ips.Distinct())
        {
            if (ip <= 0 || ip > attacks.Count || attacks[ip - 1].Cost is 0 or >= 255) continue;
            var attack = attacks[ip - 1];
            byte cost = (byte)rng.Mutate(attack.Cost, r * 0.5, 8, 254);
            if (cost == attack.Cost) continue;
            attack.Cost = cost;
            L2Battle.WriteIp(rom, attack);
            costs++;
        }
        report.Summary.Add($"IP attacks: {moved} pieces of gear have another IP attack, {costs} attacks cost a little more or less IP.");
    }

    // spell gear: some armor, shields, helmets, rings and jewels can be used in battle to cast an attack spell (pricier
    // gear, stronger spells), the way the game's charms do, and each has a chance to break when used (the item break
    // patch). weapons stay out: their animation word is their swing
    private static void SpellGear(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        if (L2ItemBreak.CantInstall(rom) is string why) { report.Skipped.Add("Spell gear: " + why); return; }
        var rng = new Rng(options.Seed, "spell gear");
        // attack spells (their script does magic damage), weakest first
        var spells = L2Battle.Spells(rom).Where(s => s.Name.Trim().Length > 0)
            .Select(s => (Spell: s, Steps: TryLoad(rom, L2AiScripts.Kind.Spell, s.Index)))
            .Where(x => x.Steps != null && x.Steps.Any(st => st.Op == 0x22))
            .OrderBy(x => x.Steps!.Where(st => st.Op == 0x22).Max(st => L2AiScripts.ArgValue(st, 1))).ThenBy(x => x.Spell.Index).ToList();
        var gear = catalog.Items.Where(it => it.EquipType is > 1 and < 64 && !Catalog.IsStory(it) && it.Price > 0 && it.Name.Trim().Length > 0 && (it.Use & 0x80) == 0)
            .OrderBy(it => it.Price).ThenBy(it => it.Index).ToList();
        if (spells.Count == 0 || gear.Count == 0) { report.Skipped.Add("Spell gear: no attack spells or no gear to give them to."); return; }
        int target = L2Battle.ReadItem(rom, 0x21).Target;   // the fire ball's: an enemy or a group
        int wanted = Math.Max(4, (int)Math.Round(gear.Count * (0.08 + 0.12 * r)));
        var picked = gear.ToList();
        rng.Shuffle(picked);
        int made = 0;
        foreach (var item in picked.Take(wanted).OrderBy(it => it.Price))
        {
            // the gear's place in the worth list picks a spell at about the same place in the spell list
            double at = gear.IndexOf(item) / (double)Math.Max(1, gear.Count - 1);
            int s = Math.Clamp((int)Math.Round(at * (spells.Count - 1) + rng.Range(-2, 2) * r), 0, spells.Count - 1);
            var spell = spells[s];
            item.Use |= 0x80;
            item.Target = (byte)target;
            L2Battle.WriteItem(rom, item);
            L2AiScripts.Save(rom, L2AiScripts.Kind.ItemBattle, item.Index, spell.Steps!);
            L2AiScripts.SetItemAddedWord(rom, item.Index, 0x2000, L2Magic.SpellAnimation(rom, spell.Spell.Index));
            int chance = rng.Range(10, 40);
            L2ItemBreak.Set(rom, item.Index, chance);
            report.Add(L2RandomizerReport.Gear, "Gear that casts a spell in battle", item.Name.Trim(), spell.Spell.Name.Trim(), $"{chance}% chance it breaks");
            made++;
        }
        report.Summary.Add($"Spell gear: {made} pieces of armor and jewelry cast an attack spell when used in battle, and may break doing it.");
    }

    // monster skills: the spells monsters cast (2C, and 54 for free) become other spells of the same kind and about the
    // same strength, further off with more randomness. kinds: attack spells (magic damage), other spells cast at foes
    // (sleep, death, fear...: target byte 81) and the ones for allies (healing, cures, boosts: target 01), so a monster
    // that heals itself never curses itself instead. the field spells (warp, escape, reset, light) stay out. each
    // monster gets its own copy of its script
    private static void MonsterSkills(RomBuffer rom, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "monster skills");
        var spells = L2Battle.Spells(rom);
        var field = spells.Where(s => s.Name.Trim() is "Warp" or "Escape" or "Reset" or "Light").Select(s => s.Index).ToHashSet();
        var attack = new List<(int Spell, int Power)>();
        var foes = new List<(int Spell, int Power)>();
        var allies = new List<(int Spell, int Power)>();
        foreach (var s in spells)
        {
            if (s.Name.Trim().Length == 0 || field.Contains(s.Index)) continue;
            var steps = TryLoad(rom, L2AiScripts.Kind.Spell, s.Index);
            if (steps == null) continue;
            var damage = steps.Where(st => st.Op == 0x22).ToList();
            if (damage.Count > 0) attack.Add((s.Index, damage.Max(st => L2AiScripts.ArgValue(st, 1))));
            else if ((s.Target & 0x80) != 0) foes.Add((s.Index, s.Mp));
            else allies.Add((s.Index, s.Mp));
        }
        var kinds = new[] { attack, foes, allies }.Select(k => k.OrderBy(a => a.Power).ThenBy(a => a.Spell).ToList()).ToList();
        int Similar(int spell)
        {
            var list = kinds.FirstOrDefault(k => k.Any(a => a.Spell == spell));
            if (list == null || list.Count < 2) return spell;
            int at = list.FindIndex(a => a.Spell == spell);
            int reach = Math.Max(1, (int)Math.Round(list.Count * 0.4 * Math.Max(r, 0.2)));
            int pick = at;
            for (int tries = 0; tries < 8 && pick == at; tries++) pick = Math.Clamp(at + rng.Range(-reach, reach), 0, list.Count - 1);
            return list[pick].Spell;
        }
        int monstersChanged = 0, casts = 0;
        var monsters = L2Battle.Monsters(rom);
        foreach (var m in monsters)
        {
            var steps = TryLoad(rom, L2AiScripts.Kind.MonsterAttack, m.Index);
            if (steps == null || !steps.Any(st => st.Op is 0x2C or 0x54)) continue;
            int here = 0;
            foreach (var st in steps.Where(st => st.Op is 0x2C or 0x54))
            {
                int spell = L2AiScripts.ArgValue(st, 0), now = Similar(spell);
                if (now == spell) continue;
                L2AiScripts.SetArg(st, 0, now);
                here++;
            }
            if (here == 0) continue;
            try { L2AiScripts.Save(rom, L2AiScripts.Kind.MonsterAttack, m.Index, steps); }
            catch (InvalidOperationException ex) { report.Skipped.Add($"Monster skills: {m.Name.Trim()} kept its spells ({ex.Message})"); continue; }
            monstersChanged++; casts += here;
        }
        report.Summary.Add($"Monster skills: {monstersChanged} monsters cast other spells ({casts} spells changed, each to one of the same kind and about the same strength).");
    }

    private static List<L2AiScripts.Step>? TryLoad(RomBuffer rom, L2AiScripts.Kind kind, int index)
    {
        try { return L2AiScripts.Load(rom, kind, index).Steps; } catch { return null; }
    }

    // riddler names

    // items that changed a lot get a ? at the end of their name, so you know to look before buying
    private static void RiddlerNames(RomBuffer rom, Catalog catalog, IReadOnlyList<L2Battle.Item> before, L2RandomizerReport report)
    {
        var now = L2Battle.Items(rom);
        int marked = 0;
        foreach (var item in now)
        {
            if (item.Index >= before.Count || item.EquipType is 0 or >= 64 || Catalog.IsStory(item)) continue;
            var old = before[item.Index];
            string name = item.Name.TrimEnd();
            if (name.Length == 0 || name.EndsWith("?")) continue;
            if (!ChangedALot(rom, old, item)) continue;
            // a full-length name loses its space first ("Battleknife?"), only then its last letter
            if (name.Length >= L2Battle.ItemNameLength && name.Contains(' ')) name = name.Remove(name.LastIndexOf(' '), 1);
            name = name.Length < L2Battle.ItemNameLength ? name + "?" : name[..(L2Battle.ItemNameLength - 1)] + "?";
            L2Rom.WriteName(rom, L2Battle.ItemNames + item.Index * L2Battle.ItemNameLength, L2Battle.ItemNameLength, name);
            if (item.Index < catalog.Items.Count) catalog.Items[item.Index].Name = name;
            marked++;
        }
        report.Summary.Add($"Riddler names: {marked} pieces of gear that changed a lot have a ? at the end of their name.");
    }

    // another slot, a use in battle, a stat that appeared, went or turned around, or moved by 40% or more. not the IP
    // attack: with IP attacks moving, nearly all gear would get one (the spoiler list has them)
    private static bool ChangedALot(RomBuffer rom, L2Battle.Item old, L2Battle.Item item)
    {
        if (old.EquipType != item.EquipType || (old.Use & 0x80) != (item.Use & 0x80)) return true;
        for (int bit = 0x10; bit <= 0x400; bit <<= 1)
        {
            int a = old.Values.TryGetValue(bit, out var x) ? (short)x : 0, b = item.Values.TryGetValue(bit, out var y) ? (short)y : 0;
            if (a == b) continue;
            if (a == 0 || b == 0 || Math.Sign(a) != Math.Sign(b)) return true;
            if (Math.Abs(b - a) >= Math.Max(3, Math.Abs(a) * 0.4)) return true;
        }
        return false;
    }

    // more EXP and gold

    private static void Boosts(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        int exp = Math.Clamp(options.ExpTimes, 1, 10), gold = Math.Clamp(options.GoldTimes, 1, 10);
        foreach (var m in L2Battle.Monsters(rom))
        {
            m.Exp = (ushort)Math.Min(0xFFFF, m.Exp * exp);
            m.Gold = (ushort)Math.Min(0xFFFF, m.Gold * gold);
            L2Battle.WriteMonster(rom, m);
        }
        var parts = new List<string>();
        if (exp > 1) parts.Add($"{exp} times the EXP");
        if (gold > 1) parts.Add($"{gold} times the gold");
        report.Summary.Add($"Boosts: every battle gives {string.Join(" and ", parts)}.");
    }

    // no world map battles: every zone of the world map gets weight 0 (the game's own "no battles here")
    private static void NoWorldBattles(RomBuffer rom, L2RandomizerReport report)
    {
        int zones = L2Encounters.ZoneCountIn(rom);
        for (int z = 0; z < zones; z++) L2Encounters.WriteZone(rom, z, Array.Empty<L2Encounters.ZoneSlot>());
        report.Summary.Add("No world map battles: walking and sailing the world map is calm (dungeons still have their monsters).");
    }

    // songs

    // the songs by what they're for (read from which maps play them). the opening, the ending (they bring their own
    // samples), the jingles, the inn, the casino's slots and the empty "DAMY" ones stay
    private static readonly int[][] SongKinds =
    {
        new[] { 0x01, 0x02, 0x03, 0x15, 0x21, 0x22, 0x3D },                                 // castles, towns, villages, ports
        new[] { 0x05, 0x08, 0x09, 0x13, 0x14, 0x17, 0x1E, 0x1F, 0x20, 0x2C, 0x2F },         // towers, caves, shrines, labs
        new[] { 0x00, 0x12, 0x39 },                                                         // the world map, the sea, the sky
        new[] { 0x18, 0x19, 0x1B, 0x1C },                                                   // battles and bosses
        new[] { 0x07, 0x0A, 0x0B, 0x0F, 0x10, 0x11, 0x16, 0x1A, 0x27, 0x28, 0x29, 0x2A, 0x2E, 0x32, 0x37, 0x38, 0x3A, 0x3B },   // the story's moods
    };

    // a song number plays another song's file: towns with towns, dungeons with dungeons... or all of them mixed
    private static void ShuffleMusic(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "music");
        var groups = options.Music == MusicMode.Chaos ? new[] { SongKinds.SelectMany(k => k).ToArray() } : SongKinds;
        var offsets = groups.SelectMany(g => g).ToDictionary(s => s, s => L2Rom.FileOffset(rom, s));
        int moved = 0;
        foreach (var group in groups)
        {
            var files = group.ToList();
            rng.Shuffle(files);
            for (int i = 0; i < group.Length; i++)
            {
                L2Rom.SetFileOffset(rom, group[i], offsets[files[i]]);
                if (files[i] != group[i]) { moved++; report.Add(L2RandomizerReport.Music, "", $"{group[i]:X2} {L2SongNames.Get(group[i])}", "->", L2SongNames.Get(files[i])); }
            }
        }
        report.Summary.Add(options.Music == MusicMode.Chaos
            ? $"Music: {moved} songs play some other song, any kind with any kind."
            : $"Music: {moved} songs play another of their kind (towns, dungeons, the world map, battles, the story's moods).");
    }

    // monster looks: the battle sprites trade places among sprites of the very same size (a battle's monsters share
    // 64 squares of sprite room, so same sizes keep every battle fitting), each monster keeps its palette number when
    // the new sprite has that many. the map sprites stay
    private static void MonsterLooks(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "monster looks");
        var monsters = L2Battle.Monsters(rom);
        var used = monsters.Select(m => (int)m.Sprite).Where(s => s >= 1 && s <= L2MonsterSprites.Count(rom)).Distinct().OrderBy(s => s).ToList();
        var map = new Dictionary<int, int>();
        foreach (var bySize in used.GroupBy(s => L2MonsterSprites.Size(rom, s) is var z ? (z.Across, z.Down) : default))
        {
            var from = bySize.ToList();
            var to = from.ToList();
            rng.Shuffle(to);
            for (int i = 0; i < from.Count; i++) map[from[i]] = to[i];
        }
        var palettes = new Dictionary<int, int>();
        int PaletteCount(int sprite)
        {
            if (!palettes.TryGetValue(sprite, out int n)) { try { n = L2MonsterSprites.PaletteCount(rom, sprite); } catch { n = 1; } palettes[sprite] = n; }
            return Math.Max(1, n);
        }
        int changed = 0;
        foreach (var m in monsters)
        {
            if (!map.TryGetValue(m.Sprite, out int sprite) || sprite == m.Sprite) continue;
            m.Sprite = (byte)sprite;
            m.Palette = (byte)(m.Palette % PaletteCount(sprite));
            L2Battle.WriteMonster(rom, m);
            changed++;
        }
        report.Summary.Add($"Monster looks: {changed} monsters look like another monster in battle (one of the same size).");
    }

    // hero disguises on the map: the seven heroes' map sprites (5-byte entries: flags, colour row, tiles) traded
    // around, or all of them one hero's. artea and lexis get their pose frames first, so whoever wears their look
    // can still lift and use tools. battle sprites stay (their sheets differ in size and their colours aren't traced)
    private static void HeroLooks(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "hero looks");
        foreach (int h in L2Sprites.WalkOnlyHeroes) L2Sprites.GivePoses(rom, h);
        var entries = Enumerable.Range(0, 7).Select(h => rom.ReadBytes(L2Sprites.EntryAt(rom, h), 5)).ToList();
        var look = Enumerable.Range(0, 7).ToList();
        if (options.HeroLooks == HeroLookMode.AllOne) { int one = rng.Next(7); look = look.Select(_ => one).ToList(); }
        else
        {
            // nobody keeps their own (a shuffle that moves everyone)
            do rng.Shuffle(look); while (look.Where((l, h) => l == h).Any());
        }
        for (int h = 0; h < 7; h++) rom.WriteBytes(L2Sprites.EntryAt(rom, h), entries[look[h]]);
        for (int h = 0; h < 7; h++) report.Add(L2RandomizerReport.Heroes, "Looks on the map", L2Rom.Heroes[h], "looks like " + L2Rom.Heroes[look[h]]);
        report.Summary.Add(options.HeroLooks == HeroLookMode.AllOne
            ? $"Hero looks: on the map every hero looks like {L2Rom.Heroes[look[0]]}."
            : "Hero looks: on the map the heroes wear each other's looks (the spoiler list says who's who).");
    }

    // monster chests (beyond chaos's monster-in-a-box): some chests in dungeons start a battle when opened, against 2-4
    // of that map's own monsters (a new story battle each), then give their item. not hidden treasure, not keys and
    // the like, not the ancient cave
    private static void MonsterChests(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        if (L2MonsterChests.CantInstall(rom) is string why) { report.Skipped.Add("Monster chests: " + why); return; }
        if (L2Encounters.CantAddStoryBattle(rom) is string cant) { report.Skipped.Add("Monster chests: " + cant); return; }
        var rng = new Rng(options.Seed, "monster chests");
        var monsters = L2Battle.Monsters(rom);
        var entries = L2MonsterChests.Entries(rom).ToList();
        double chance = 0.12 + 0.18 * r;
        int made = 0;
        for (int map = 2; map < Math.Min(L2Maps.Count(rom), 0xF0); map++)
        {
            // the map's field monsters: the groups its list names
            List<int> groups;
            try
            {
                var (at, length) = L2Encounters.MapList(rom, map);
                groups = Enumerable.Range(0, length).Select(i => (int)rom.ReadByte(at + i)).TakeWhile(g => g != 0xFF).Where(g => g < L2Encounters.GroupCount).Distinct().ToList();
            }
            catch { continue; }
            var kinds = groups.Select(g => L2Encounters.Group(rom, g).Where(m => m != 0xFF && m < monsters.Count).Distinct().ToList()).Where(k => k.Count > 0).ToList();
            if (kinds.Count == 0) continue;
            List<L2Chests.Chest> chests;
            try { chests = L2Chests.Read(rom, map); } catch { continue; }
            var spots = L2MapInfo.Records(rom, map, L2MapEdit.Treasure, 4);
            var looks = L2MapInfo.Records(rom, map, L2MapEdit.Looks, 10);
            foreach (var c in chests)
            {
                if (c.Special || c.Item >= catalog.Items.Count || catalog.Story.Contains(c.Item) || entries.Any(e => e.Map == map && e.Spot == c.Spot)) continue;
                var spot = spots.FirstOrDefault(s => s.Bytes[0] == c.Spot).Bytes;
                if (spot == null || L2MapEdit.IsSelfLook(looks.FirstOrDefault(l => l.Bytes[0] == spot[3]).Bytes)) continue;
                if (!rng.Chance(chance)) continue;
                var pick = rng.Pick(kinds);
                var two = pick.Take(2).ToList();
                int count = rng.Range(2, 4);
                var line = Enumerable.Range(0, count).Select(i => two[i % two.Count]).ToList();
                var slots = Layout(rom, monsters, line);
                if (slots.Count == 0) continue;
                int battle;
                try { battle = L2Encounters.AddStoryBattle(rom, 0x04); }
                catch (InvalidOperationException ex) { report.Skipped.Add("Monster chests: " + ex.Message); break; }
                while (slots.Count < 6) slots.Add((0xFF, 0, 0));
                L2Encounters.WriteStoryBattle(rom, battle, slots);
                entries.Add(new L2MonsterChests.Entry(map, c.Spot, battle));
                report.Add(L2RandomizerReport.MonsterChests, PlaceName(rom, map), $"({c.X},{c.Y})", catalog.Items[c.Item].Name.Trim(), "guarded by " + string.Join(", ", slots.Where(s => s.Monster != 0xFF).GroupBy(s => monsters[s.Monster].Name.Trim()).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key)));
                made++;
                if (entries.Count >= 0xA0) break;
            }
            if (entries.Count >= 0xA0) break;
        }
        if (made == 0) { report.Skipped.Add("Monster chests: no chest was picked."); return; }
        L2MonsterChests.Set(rom, entries);
        report.Summary.Add($"Monster chests: {made} chests in dungeons hold monsters: opening one starts a battle, and the item comes after.");
    }

    // story battle places for a row of monsters: side by side, centred, standing on the same line (bottoms at 104, like
    // the game's story battles). fewer monsters when they don't fit the screen
    private static List<(int Monster, int X, int Y)> Layout(RomBuffer rom, List<L2Battle.Monster> monsters, List<int> line)
    {
        while (line.Count > 0)
        {
            var sizes = line.Select(m => L2MonsterSprites.Size(rom, Math.Max(1, (int)monsters[m].Sprite))).Select(z => (W: z.Across * 8, H: z.Down * 8)).ToList();
            int width = sizes.Sum(z => z.W) + 8 * (line.Count - 1);
            if (width <= 232 || line.Count == 1)
            {
                var slots = new List<(int Monster, int X, int Y)>();
                int x = Math.Max(0, (256 - width) / 2);
                for (int i = 0; i < line.Count; i++)
                {
                    slots.Add((line[i], x, Math.Max(0, 104 - sizes[i].H)));
                    x += sizes[i].W + 8;
                }
                return slots;
            }
            line = line.Take(line.Count - 1).ToList();
        }
        return new();
    }

    // a bingo card for the spoiler side: things to see on the way. nothing in the rom knows about it
    private static void Bingo(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "bingo");
        var monsters = L2Battle.Monsters(rom);
        var squares = new List<(string Kind, string Text, int Points)>();
        // monsters you meet in battles (not the story's), points by level
        var met = new HashSet<int>();
        for (int g = 0; g < L2Encounters.GroupCount; g++)
            foreach (int m in L2Encounters.Group(rom, g)) if (m != 0xFF && m < monsters.Count) met.Add(m);
        foreach (int m in met)
        {
            string name = monsters[m].Name.Trim();
            if (name.Length > 0) squares.Add(("monster", "Beat " + A(name), 5 + monsters[m].Level / 3));
        }
        // IP attacks gear gives
        var attacks = L2Battle.IpAttacks(rom);
        foreach (int ip in catalog.Items.Where(it => it.EquipType is > 0 and < 64).Select(it => IpOf(rom, it)).Where(ip => ip > 0 && ip <= attacks.Count).Distinct())
            squares.Add(("ip", "Use " + attacks[ip - 1].Name.Trim(), 10 + attacks[ip - 1].Cost / 16));
        // spells
        foreach (var spell in L2Battle.Spells(rom).Where(s => s.Name.Trim().Length > 0))
            squares.Add(("spell", "Cast " + spell.Name.Trim(), 10));
        // capsule monsters
        for (int c = 0; c < 7; c++) squares.Add(("capsule", "Get " + CapsuleName(rom, c), 20));
        // gear worth finding
        foreach (int i in catalog.Ranked.Where(i => catalog.IsEquipment(i)).Skip(catalog.Ranked.Count / 3))
            squares.Add(("gear", "Find " + A(catalog.Items[i].Name.Trim()), 10 + Math.Min(40, catalog.Items[i].Price / 1000)));
        // up to 6 of a kind, 24 in all, the middle is free
        var picked = new List<(string Kind, string Text, int Points)>();
        rng.Shuffle(squares);
        foreach (var s in squares)
        {
            if (picked.Count == 24) break;
            if (picked.Count(p => p.Kind == s.Kind) < 6 && picked.All(p => p.Text != s.Text)) picked.Add(s);
        }
        picked.Insert(12, ("free", "FREE", 0));
        const int width = 18;
        string Line() => "+" + string.Concat(Enumerable.Repeat(new string('-', width) + "+", 5));
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Lufia Forge bingo, seed {options.Seed}. Mark a square when you've done it; five in a row (across, down or corner to corner) is a bingo. Most points wins.");
        sb.AppendLine();
        sb.AppendLine(Line());
        for (int row = 0; row < 5; row++)
        {
            var cells = picked.Skip(row * 5).Take(5).ToList();
            var wrapped = cells.Select(c => Wrap(c.Text, width - 2)).ToList();
            int lines = wrapped.Max(w => w.Count);
            for (int l = 0; l < lines; l++)
                sb.AppendLine("|" + string.Concat(wrapped.Select(w => " " + (l < w.Count ? w[l] : "").PadRight(width - 1) + "|")));
            sb.AppendLine("|" + string.Concat(cells.Select(c => " " + (c.Points > 0 ? $"{c.Points} points" : "").PadRight(width - 1) + "|")));
            sb.AppendLine(Line());
        }
        report.Bingo = sb.ToString();
        report.Summary.Add("Bingo: a card of things to do is written beside the rom.");
    }

    // "a bat", "an armor bee"
    private static string A(string name) => (name.Length > 0 && "AEIOUaeiou".Contains(name[0]) ? "an " : "a ") + name;

    private static List<string> Wrap(string text, int width)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in text.Split(' '))
        {
            string w = word.Length > width ? word[..width] : word;
            if (line.Length == 0) line = w;
            else if (line.Length + 1 + w.Length <= width) line += " " + w;
            else { lines.Add(line); line = w; }
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }

    // a random party for the last battle (open world): four of the seven heroes, whoever was with you. the steps go
    // in front of the battle; the starting hero comes back for the ending
    private static List<L2Step> FinalPartySteps(Rng rng, Crew crew, out List<int> chosen)
    {
        var heroes = Enumerable.Range(0, 7).ToList();
        rng.Shuffle(heroes);
        var four = heroes.Take(4).ToList();
        chosen = four;
        var steps = new List<L2Step>();
        var others = Enumerable.Range(0, 7).Where(h => !four.Contains(h)).ToList();
        // the others leave (the last one can't, when none of the four is in yet: 2C won't empty the party)
        foreach (int h in others)
        {
            var skip = Cmd(0x38, 0x00);
            steps.Add(IfFlag(crew.Flag[h], false, skip));
            steps.Add(Cmd(0x2C, h));
            steps.Add(skip);
        }
        // the first of the four joins, then the others leave again for sure (2C on someone not in the party does
        // nothing), then the rest of the four join
        AddJoin(four[0]);
        foreach (int h in others) { steps.Add(Cmd(0x2C, h)); steps.Add(FlagOff(crew.Flag[h])); }
        foreach (int h in four.Skip(1)) AddJoin(h);
        return steps;

        void AddJoin(int h)
        {
            var skip = Cmd(0x38, 0x00);
            steps.Add(IfFlag(crew.Flag[h], true, skip));
            steps.Add(Cmd(0x2B, h));
            steps.Add(FlagOn(crew.Flag[h]));
            steps.Add(skip);
        }
    }
}

public enum MusicMode { AsTheyAre, Fitting, Chaos, OtherGames }

public enum HeroLookMode { AsTheyAre, Swapped, AllOne }

// the songs' names for the spoiler list (the game's own are japanese working names)
public static class L2SongNames
{
    private static readonly Dictionary<int, string> Names = new()
    {
        [0x00] = "world map", [0x01] = "castle", [0x02] = "town", [0x03] = "village", [0x05] = "tower", [0x07] = "thief",
        [0x08] = "dungeon", [0x09] = "sky garden", [0x0A] = "legend", [0x0B] = "flowers", [0x0F] = "wedding", [0x10] = "party",
        [0x11] = "farewell", [0x12] = "the sea", [0x13] = "mountain", [0x14] = "capsule monsters", [0x15] = "port town", [0x16] = "town in ruins",
        [0x17] = "cave", [0x18] = "battle", [0x19] = "boss battle", [0x1A] = "grave", [0x1B] = "Sinistrals", [0x1C] = "last battle", [0x1D] = "victory",
        [0x1E] = "shrine", [0x1F] = "laboratory", [0x20] = "undersea", [0x21] = "undersea town", [0x22] = "casino", [0x27] = "spring",
        [0x28] = "summer", [0x29] = "autumn", [0x2A] = "winter", [0x2C] = "temple", [0x2E] = "love", [0x2F] = "shrine 2",
        [0x37] = "mysterious woman", [0x38] = "Doom Island", [0x39] = "the sky", [0x3A] = "boss talk", [0x3B] = "mysterious flute",
        [0x3D] = "Narvick",
    };

    public static string Get(int song) => Names.TryGetValue(song, out var name) ? name : $"song {song:X2}";
}
