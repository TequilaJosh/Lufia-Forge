namespace LufiaForge.Core.Lufia2.Randomizer;

// the extra settings: how monsters walk on the maps, equipment in other slots, one-hit monsters. the ideas come from
// terror wave's flags and codes, the code is lufia forge's own
public static partial class L2Randomizer
{
    // a field monster's walking script ($070A, from the game's table $CF:F6B5 by sprite; the scripts at $91:A1D4).
    // 0F steps at the party from anywhere, 1F waits till the party is 3 tiles off then vanishes and pops up right in
    // front of it, 1B steps away when it's 2 tiles off (checked in BizHawk 2026-11-21)
    private const int ChaseWalk = 0x0F, AmbushWalk = 0x1F, FleeWalk = 0x1B;
    // what a character that stands on its tile gets instead of its sprite's script: stand, keep facing
    private const int StandWalk = 0x09;

    private static void FieldMonsterMoves(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        // monsters that stand on their tile (bosses, the open world's guardians) go by their sprite's script too, so
        // they get one of their own first: a boss that ran away couldn't be fought
        int pinned = 0;
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            L2EventScript init;
            List<(int At, byte[] Bytes)> records;
            try
            {
                int at = L2EventBlocks.InitScript(rom, map);
                if (at < 0) continue;
                init = L2EventScript.Read(rom, at, L2EventBlocks.InitBase(at));
                records = L2MapInfo.Records(rom, map, L2MapInfo.Characters, 8);
            }
            catch (Exception) { continue; }
            foreach (var create in init.Steps.Where(s => !s.IsText && s.Op == 0x68 && s.Bytes.Length >= 3 && s.Bytes[2] >= 0x80 && s.Bytes[2] != 0xFE && s.Bytes[2] != 0xFF))
            {
                var record = records.FirstOrDefault(r => 0x4F + r.Bytes[0] == create.Bytes[1]);
                if (record.Bytes == null || record.Bytes[7] != 0) continue;
                if (record.Bytes[5] - record.Bytes[3] > 1 || record.Bytes[6] - record.Bytes[4] > 1) continue;
                rom.WriteByte(record.At + 7, StandWalk);
                pinned++;
            }
        }

        var sprites = Enumerable.Range(0x80, 0x70).Concat(Enumerable.Range(L2Sprites.GameCount, L2Sprites.Count(rom) - L2Sprites.GameCount)).ToList();
        var rng = new Rng(options.Seed, "walking");
        var pool = sprites.Where(s => s < L2Sprites.GameCount).Select(s => L2Sprites.WalkOf(rom, s)).Append(AmbushWalk).Distinct().OrderBy(w => w).ToList();
        int changed = 0;
        foreach (int sprite in sprites)
        {
            int was = L2Sprites.WalkOf(rom, sprite);
            // a new sprite made from a person keeps its script
            if (sprite >= L2Sprites.GameCount && was < 0x0B) continue;
            int walk = options.FieldMonsters switch
            {
                FieldMonsterMode.Chase => ChaseWalk,
                FieldMonsterMode.Ambush => AmbushWalk,
                FieldMonsterMode.RunAway => FleeWalk,
                _ => rng.Pick(pool),
            };
            if (walk == was) continue;
            L2Sprites.SetWalk(rom, sprite, walk);
            changed++;
        }
        report.Summary.Add("Monsters on the maps " + options.FieldMonsters switch
        {
            FieldMonsterMode.Chase => "run at the party.",
            FieldMonsterMode.Ambush => "jump out in front of the party when it comes close.",
            FieldMonsterMode.RunAway => "run away from the party.",
            _ => $"move in new ways ({changed} kinds of monster changed).",
        } + (pinned > 0 ? $" Bosses standing in their rooms ({pinned}) stay put." : ""));
    }

    // armor, shields, helmets, rings and jewels moved to another slot now and then (weapons stay weapons). the item
    // gets that slot's usual icon, and heroes who start with it wear it in its new slot
    private static void RandomizeSlots(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, double r, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "slots");
        int[] slots = { 2, 4, 8, 16, 32 };
        var icon = slots.ToDictionary(t => t, t => catalog.Items.Where(i => i.EquipType == t).GroupBy(i => i.Icon).OrderByDescending(g => g.Count()).Select(g => (int)g.Key).FirstOrDefault(-1));
        double chance = 0.25 + 0.5 * r;
        int moved = 0;
        foreach (var item in catalog.Items)
        {
            if (!slots.Contains(item.EquipType) || Catalog.IsStory(item) || item.Name.Trim().Length == 0 || !rng.Chance(chance)) continue;
            var others = slots.Where(t => t != item.EquipType).ToList();
            int to = rng.Pick(others);
            // the icon follows only when it was the old slot's usual one (a special icon stays)
            if (icon[item.EquipType] == item.Icon && icon[to] >= 0) item.Icon = (byte)icon[to];
            item.EquipType = (byte)to;
            L2Battle.WriteItem(rom, item);
            moved++;
        }

        // starting equipment in the slot it belongs to now (the slot taken already: it's left off)
        var start = L2Characters.ReadStart(rom);
        bool any = false;
        foreach (var hero in start.Heroes)
        {
            var words = hero.Words;
            if (words.Length < 6) continue;
            var worn = Enumerable.Range(1, 5).Select(s => words[s]).Where(w => w > 0 && w < catalog.Items.Count).ToList();
            var before = words.ToArray();
            for (int s = 1; s <= 5; s++) if (words[s] > 0 && words[s] < catalog.Items.Count) words[s] = 0;
            foreach (int w in worn)
            {
                int type = catalog.Items[w].EquipType, s = Array.IndexOf(new[] { 1, 2, 4, 8, 16, 32 }, type);
                if (s >= 1 && words[s] == 0) words[s] = w;
            }
            if (!before.SequenceEqual(words)) { L2Characters.WriteRecord(rom, hero); any = true; }
        }
        report.Summary.Add($"Equipment slots: {moved} pieces of armor go in another slot now (a ring that's a helmet...). The menu's Strongest fills only weapon, armor, shield and helmet, as in the game.");
        if (any) report.Add(L2RandomizerReport.Heroes, "Starting equipment", "Some heroes start with equipment in a new slot (or without a piece that lost its place).");
    }

    // only the leader walks on the map, everywhere, the way the game does it in dungeons. the party rebuild ($84:8204)
    // stops after the leader when the map's dungeon bit (01 of $09A7) is set; it now stops unless bit 04 is set, a bit
    // the game never uses. line up the party (3D, $80:B46B) cleared the dungeon bit while it rebuilt, so the game's
    // cutscenes could show everyone; it sets bit 04 instead, so they still do
    private const int RebuildTestAt = 0x2_02BC, LineUpAt = 0x3472;   // $84:82BC (BIT #$01 / BNE), $80:B472 (AND #$FE)
    private static readonly byte[] RebuildTest = { 0x89, 0x01, 0xD0 }, RebuildAlone = { 0x89, 0x04, 0xF0 };
    private static readonly byte[] LineUp = { 0x29, 0xFE }, LineUpAll = { 0x09, 0x04 };

    public static bool LeaderWalksAloneApplied(RomBuffer rom) =>
        rom.ReadBytes(RebuildTestAt, 3).SequenceEqual(RebuildAlone) && rom.ReadBytes(LineUpAt, 2).SequenceEqual(LineUpAll);

    private static void LeaderWalksAlone(RomBuffer rom, L2RandomizerReport report)
    {
        if (!LeaderWalksAloneApplied(rom))
        {
            if (!rom.ReadBytes(RebuildTestAt, 3).SequenceEqual(RebuildTest) || !rom.ReadBytes(LineUpAt, 2).SequenceEqual(LineUp))
                throw new InvalidOperationException("the party code isn't the US game's, so it was left as it was.");
            rom.WriteBytes(RebuildTestAt, RebuildAlone);
            rom.WriteBytes(LineUpAt, LineUpAll);
        }
        report.Summary.Add("Only the leader walks on the map: the others are in the party, they just don't follow behind.");
    }

    // every monster dies to one hit (1 HP)
    private static void OneHitMonsters(RomBuffer rom, L2RandomizerReport report)
    {
        int count = 0;
        foreach (var m in L2Battle.Monsters(rom))
        {
            if (m.Unused || m.SameAs >= 0 || m.Name.Trim().Length == 0 || m.Hp <= 1) continue;
            m.Hp = 1;
            L2Battle.WriteMonster(rom, m);
            count++;
        }
        report.Summary.Add($"One hit: all {count} monsters have 1 HP.");
    }
}
