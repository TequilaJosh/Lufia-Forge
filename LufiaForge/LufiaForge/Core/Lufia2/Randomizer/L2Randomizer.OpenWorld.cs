namespace LufiaForge.Core.Lufia2.Randomizer;

// open world: a new game starts in elcid with the story as it stands just before the shrine of daos (every town calm,
// every door open, the story's bosses beaten), maxim on his own (or a random hero, then maxim is freed like the others),
// the airship by the town, every key and field tool.
// guardians stand where the story's bosses stood: beat one and it frees a hero (who joins at a level that suits the
// place) or gives an item. once every guardian is beaten, iris in elcid opens the way to the shrine of daos: gades,
// amon, erim and daos as plain battles, then the game's own ending (maxim breaks the mystic stones).
// checked in the game 2026-11-21: the start flags give calm towns with their people in 36 towns and dungeons
public static partial class L2Randomizer
{
    // the story flags on at the start: the ones the story has on just before the shrine of daos. left off: the party
    // (02-07, joins turn them on), the capsule monsters (08-10), the ending (0B, 70-75, 82-84), the steps the story
    // turns on and later off again (36, 3F, 65, 68, 6B, 7B, 7C, 80, 81, 8A, 90, 93, A6, B0, B2-B6, B8, BB, BC, BF, C7),
    // the egg dragon (C1), the per-visit ones (C0, C2), the ancient cave's (C3, C8-DB) and the storming of the shrine (C6)
    public static readonly int[] OpenWorldFlags = Enumerable.Range(0, 0x100).Where(f =>
        f is 0x01 or 0x0A
        || (f is >= 0x15 and <= 0x6F && f is not (0x36 or 0x3F or 0x65 or 0x68 or 0x6B))
        || f is 0x77 or 0x78 or 0x79 or 0x7D or 0x7E or 0x7F or 0x85 or 0x87 or 0x88 or 0x89
        || (f is >= 0x8B and <= 0x8F) || f is 0x91 or 0x92 || (f is >= 0x94 and <= 0xA4)
        || (f is >= 0xA7 and <= 0xAF) || f is 0xB1 or 0xB7 or 0xB9 or 0xBA or 0xBE or 0xC4 or 0xC5).ToArray();

    // a guardian's room: the map, where it stands, and the story event the game has there (head, id, its battle), to
    // check the room is still the game's
    private sealed record Room(int Map, int X, int Y, int Head, int Id, int Battle);

    // the rooms of the story's boss fights (the town fights in tanbel, the shrine of daos, the egg dragon and the
    // ancient cave's master left out). where the boss stood, or the middle of the area that started the fight.
    // not lake cave B1 (map 0A): that's the goblin ambush where tia catches up, a corridor with the normal battle song
    private static readonly Room[] Rooms =
    {
        new(0x07, 33, 16, 8, 0x01, 0x01), new(0x0C, 9, 13, 8, 0x02, 0x02),
        new(0x1B, 63, 6, 8, 0x01, 0x05), new(0x24, 17, 8, 8, 0x01, 0x07), new(0x2A, 24, 15, 8, 0x01, 0x08),
        new(0x33, 5, 18, 6, 0x50, 0x09), new(0x33, 11, 18, 6, 0x51, 0x0A), new(0x3D, 15, 15, 8, 0x01, 0x0B),
        new(0x4A, 27, 10, 8, 0x01, 0x0C), new(0x52, 10, 38, 8, 0x01, 0x0E), new(0x5D, 10, 10, 8, 0x01, 0x0F),
        new(0x67, 8, 25, 8, 0x01, 0x12), new(0x72, 14, 27, 8, 0x01, 0x13), new(0x77, 22, 20, 8, 0x02, 0x14),
        new(0x7E, 48, 38, 8, 0x02, 0x15), new(0x90, 52, 37, 8, 0x01, 0x16), new(0xA3, 48, 28, 8, 0x02, 0x17),
        new(0xB2, 7, 18, 8, 0x01, 0x18), new(0xBD, 16, 20, 6, 0x12, 0x19), new(0xC7, 29, 27, 6, 0x2D, 0x1A),
        new(0xCC, 8, 10, 8, 0x01, 0x1B), new(0xD5, 6, 27, 8, 0x01, 0x1C), new(0xD6, 35, 17, 8, 0x02, 0x1D),
        new(0xDC, 16, 12, 8, 0x01, 0x1F), new(0xE0, 10, 15, 8, 0x01, 0x20),
    };

    // the guardians: a story battle, the sprite its boss has on the map and the map the game has the fight on (the
    // sinistrals, who can't be beaten before the end, and the egg dragon left out)
    private static readonly (int Battle, int Sprite, int Map)[] Guardians =
    {
        (0x01, 0x9E, 0x07), (0x02, 0xC5, 0x0C), (0x03, 0x9D, 0x0A), (0x05, 0x9D, 0x1B), (0x06, 0x76, 0x1C), (0x07, 0x75, 0x24),
        (0x08, 0xC6, 0x2A), (0x09, 0x77, 0x33), (0x0A, 0x78, 0x33), (0x0C, 0xA8, 0x4A), (0x0D, 0xA9, 0x4A), (0x0F, 0x74, 0x5D),
        (0x12, 0xB7, 0x67), (0x13, 0x74, 0x72), (0x14, 0x74, 0x77), (0x15, 0x96, 0x7E), (0x16, 0x18, 0x90), (0x17, 0xC4, 0xA3),
        (0x18, 0xD0, 0xB2), (0x19, 0xC0, 0xBD), (0x1A, 0xC0, 0xC7), (0x1B, 0xC8, 0xCC), (0x1C, 0x19, 0xD5), (0x1D, 0x18, 0xD6),
        (0x1E, 0xC7, 0xD6),
    };

    // the sinistrals' fights before the end (gordovan, the ancient tower, the maidens' towers): those rooms go by their
    // own monsters
    private static readonly int[] SinistralBattles = { 0x0B, 0x0E, 0x1F, 0x20 };

    // every key and field tool, given at the start (no story hands them out any more)
    private static readonly int[] StartItems =
    {
        0x1A7, 0x1A8, 0x1A9, 0x1AA, 0x1AB, 0x1AD, 0x1AE, 0x1AF, 0x1B0, 0x1B1, 0x1B2, 0x1B3, 0x1B4, 0x1B5, 0x1B6, 0x1B7,
        0x1B8, 0x1B9, 0x1BA, 0x1BB, 0x1BC, 0x1BD, 0x1BE, 0x1BF, 0x1C0, 0x1C2,
    };

    // each capsule monster's story flag (the game's own capsule events turn it on just before "81 monster": jelze in
    // foomy woods, flash north dungeon, gusto tower of sacrifice, zeppy map EF, darbi the capsule monsters' shrine,
    // sully flower mountain, blaze ruby cave). on, their own spots stay empty
    private static readonly int[] CapsuleFlags = { 0x08, 0x09, 0x0C, 0x0D, 0x0E, 0x0F, 0x10 };

    private const int Elcid = 0x03, DualBlade = 0x036, IrisSprite = 0x6D, BossSong = 0x19, SinistralSong = 0x1B, LastBattleSong = 0x1C, Fanfare = 0x33;

    // a placed guardian: its room, its battle and sprite, the flag that says it's beaten, its reward (hero 0-6, or an
    // item when Hero is -1)
    private sealed class Placed
    {
        public Room Room = null!;
        public int Battle, Sprite, Flag, Hero = -1, Item = -1, Level, Capsule = -1;
        // keys and tools it hands out (with the key logic): item, how many
        public List<(int Item, int Count)> Gives = new();
    }

    // who the new game starts with (always in the party, never asked to stay behind) and each hero's "in the party"
    // story flag: 02-07 for heroes 1-6 like the game, a free one for maxim when he isn't the one who starts
    private sealed record Crew(int Start, int[] Flag)
    {
        public IEnumerable<int> Freed => Enumerable.Range(0, 7).Where(h => h != Start);
    }

    private static void MakeOpenWorld(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, L2RandomizerReport report) =>
        L2Rom.AllOrNothing(rom, () => { OpenWorldCore(rom, catalog, options, report); return 0; });

    private static void OpenWorldCore(RomBuffer rom, Catalog catalog, L2RandomizerOptions options, L2RandomizerReport report)
    {
        if (!L2StoryClear.CanStart(rom)) throw new InvalidOperationException("this ROM's new-game code isn't the US game's, so the start can't be moved.");
        if (!L2ExtraFlags.CanApply(rom)) throw new InvalidOperationException("the extra story flags can't go in (the places they change aren't the US game's).");
        if (L2Encounters.StoryBattleCount(rom) < 0x25) throw new InvalidOperationException("the story battles aren't all there.");
        var rng = new Rng(options.Seed, "open world");
        double r = Math.Clamp(options.Randomness, 0, 1);
        L2ExtraFlags.Apply(rom);
        var monsters = L2Battle.Monsters(rom);

        // the rooms still as the game has them
        var rooms = Rooms.Where(room => StoryEventHas(rom, room.Map, room.Head, room.Id, room.Battle)).ToList();
        if (rooms.Count < 8) throw new InvalidOperationException("too few of the story's boss rooms are as the game has them (is this a custom story?).");
        foreach (var gone in Rooms.Except(rooms)) report.Skipped.Add($"Open world: no guardian in {PlaceName(rom, gone.Map)} (its boss event isn't the game's).");

        // how strong a place is: the higher of its story fight's boss and its own monsters (a sinistral's fight goes by
        // the monsters only). a room and the guardian from it get the same
        double Strength(int map, int battle)
        {
            var levels = MapMonsterLevels(rom, map, monsters);
            double own = levels.Count > 0 ? levels.Average() : 0;
            return SinistralBattles.Contains(battle) && own > 0 ? own : Math.Max(own, BattleLevel(rom, battle, monsters));
        }
        var roomLevel = rooms.ToDictionary(room => room, room => Strength(room.Map, room.Battle));
        // guardians to rooms by strength: both lists in order, each guardian's place nudged by the randomness
        var byStrength = Guardians.Where(g => g.Battle < L2Encounters.StoryBattleCount(rom))
            .Select(g => (g.Battle, g.Sprite, Key: Strength(g.Map, g.Battle) * rng.Factor(r))).OrderBy(g => g.Key).ToList();
        // any boss in any room: the order thrown away
        if (options.AnyBoss) rng.Shuffle(byStrength);
        var ordered = rooms.OrderBy(room => roomLevel[room]).ToList();
        var placed = new List<Placed>();
        for (int i = 0; i < ordered.Count; i++)
        {
            var g = byStrength[(int)Math.Round(i * (byStrength.Count - 1) / Math.Max(1.0, ordered.Count - 1))];
            placed.Add(new Placed { Room = ordered[i], Battle = g.Battle, Sprite = g.Sprite, Level = (int)Math.Round(roomLevel[ordered[i]]) });
        }

        // flags: the game's own the start turns on, and one per guardian nobody uses. the flag index is read again
        // first (it's kept by the rom's version number, and this copy's number can match another rom's)
        L2FlagIndex.Invalidate();
        var startFlags = OpenWorldFlags.ToList();
        var taken = new HashSet<int>(OpenWorldFlags);
        foreach (var p in placed)
        {
            p.Flag = L2FlagIndex.FreeStory(rom, true, taken);
            if (p.Flag < 0) throw new InvalidOperationException("there are no free story flags left for the guardians.");
            taken.Add(p.Flag);
        }

        // who starts: maxim, or any of the seven when asked. maxim then gets an "in the party" flag of his own like the
        // others have, so a guardian can free him
        int startHero = options.RandomHero ? rng.Next(7) : 0;
        var partyFlags = L2StoryParty.HeroFlag.ToArray();
        if (startHero != 0)
        {
            partyFlags[0] = L2FlagIndex.FreeStory(rom, true, taken);
            if (partyFlags[0] < 0) throw new InvalidOperationException("there's no free story flag left for Maxim.");
            taken.Add(partyFlags[0]);
        }
        var crew = new Crew(startHero, partyFlags);
        string starter = L2Rom.Heroes[startHero];

        // keys and tools: guardian rewards, in an order the game can always be finished in, and a random tool to start with
        int startTool = Arrow;
        var given = new HashSet<int>();
        Dictionary<Placed, Need>? needs = null;
        if (options.KeyLogic)
        {
            needs = placed.ToDictionary(p => p, p => NeedOf(rom, p.Room));
            var keys = needs.Values.SelectMany(n => n.Keys.Keys).Distinct().OrderBy(k => k).ToList();
            // the start: what one of the three weakest guardians' rooms needs (its tool goes in maxim's tool slot)
            double PlacedLevel(Placed p) => roomLevel[p.Room];
            var first = placed.OrderBy(PlacedLevel).Take(3).ToList();
            var startRoom = rng.Pick(first);
            var startSet = needs[startRoom].All.ToHashSet();
            startTool = FieldTools.FirstOrDefault(startSet.Contains, Arrow);
            startSet.Add(startTool);
            var progression = FieldTools.Concat(keys).Where(i => !startSet.Contains(i)).ToList();
            var at = FillLogic(rng, placed, needs, PlacedLevel, startSet, progression)
                ?? throw new InvalidOperationException("the keys and tools couldn't be handed out so the game can be finished.");
            if (!Beatable(placed, needs, startSet, at)) throw new InvalidOperationException("the keys and tools came out in an order that can't be finished.");
            foreach (var (p, list) in at)
                foreach (int item in list) p.Gives.Add((item, 1));
            given.UnionWith(progression);
            // maxim's tool slot holds the starting tool (the game keeps the picked tool there whoever leads, $0C1F),
            // and the new game's own bag (an arrow) loses what the guardians give now
            var newGame = L2Characters.ReadStart(rom);
            var maxim = newGame.Heroes[0];
            if (maxim.Words.Length > 6) { maxim.Words[6] = startTool; L2Characters.WriteRecord(rom, maxim); }
            int cheap = catalog.Items.Where(i => i.EquipType == 0 && i.Price > 0 && !Catalog.IsStory(i)).OrderBy(i => i.Price).Select(i => i.Index).FirstOrDefault();
            if (newGame.Inventory.Any(e => given.Contains(e.Item) || progression.Contains(e.Item)))
            {
                for (int i = 0; i < newGame.Inventory.Count; i++)
                    if (progression.Contains(newGame.Inventory[i].Item)) newGame.Inventory[i] = (cheap, 1);
                L2Characters.WriteStart(rom, newGame);
            }
            int emptied = EmptyStoryChests(rom, catalog, rng, given);
            report.Add(L2RandomizerReport.OpenWorld, "The start", "Starting with", $"{string.Join(", ", startSet.Select(i => catalog.Items[i].Name.Trim()))} (what {PlaceName(rom, startRoom.Room.Map)} needs). {emptied} chests that held a key or tool hold something else.");
        }

        // six of them free a hero (any room, a little more often an early one), the rest give an item that suits the room
        var heroes = crew.Freed.ToList();
        rng.Shuffle(heroes);
        var free = placed.ToList();
        foreach (int hero in heroes)
        {
            if (free.Count == 0) break;
            var pick = free.OrderBy(p => roomLevel[p.Room] * (0.6 + rng.NextDouble())).First();
            pick.Hero = hero;
            free.Remove(pick);
        }
        // capsule monsters: one each on seven guardians picked at random (weak or strong, so some come early). their own
        // spots stay empty (their flags on from the start)
        if (options.CapsuleRewards)
        {
            var holders = placed.ToList();
            rng.Shuffle(holders);
            for (int c = 0; c < CapsuleFlags.Length && c < holders.Count; c++) holders[c].Capsule = c;
            startFlags.AddRange(CapsuleFlags);
        }

        var pool = catalog.Ranked.Where(i => catalog.Items[i].Price > 0).ToList();
        double top = placed.Max(p => roomLevel[p.Room]), bottom = placed.Min(p => roomLevel[p.Room]);
        foreach (var p in placed.Where(p => p.Hero < 0 && p.Gives.Count == 0 && p.Capsule < 0))
        {
            double share = top > bottom ? (roomLevel[p.Room] - bottom) / (top - bottom) : 0.5;
            int at = (int)Math.Round((0.35 + 0.6 * share) * (pool.Count - 1) + rng.Range(-pool.Count / 10, pool.Count / 10) * r);
            p.Item = pool[Math.Clamp(at, 0, pool.Count - 1)];
        }

        // heroes join at about the level of the room that frees them (the new game sets every hero's stats from the
        // level, joining only adds them to the party)
        var start = L2Characters.ReadStart(rom);
        if (startHero != 0)
        {
            // the one who starts begins at maxim's level, with their own gear and spells
            var first = start.Heroes[startHero];
            first.Level = start.Heroes[0].Level;
            first.Exp = first.Level <= 1 ? 0 : L2Characters.ExpNeeded(rom, startHero, first.Level - 1);
            L2Characters.WriteRecord(rom, first);
        }
        foreach (var p in placed.Where(p => p.Hero >= 0))
        {
            var record = start.Heroes[p.Hero];
            record.Level = Math.Clamp(p.Level, 1, L2Characters.MaxLevelOf(rom));
            record.Exp = record.Level <= 1 ? 0 : L2Characters.ExpNeeded(rom, p.Hero, record.Level - 1);
            L2Characters.WriteRecord(rom, record);
        }

        // guardians as strong as their rooms
        if (options.ScaleGuardians) ScaleGuardians(rom, placed, monsters, report);

        // the guardians and what they give
        foreach (var p in placed)
            try { PlaceGuardian(rom, p, catalog, crew); }
            catch (Exception ex) { report.Skipped.Add($"Open world: no guardian in {PlaceName(rom, p.Room.Map)} ({ex.Message})"); p.Flag = -1; }
        if (placed.Any(p => p.Flag < 0 && p.Gives.Count > 0)) throw new InvalidOperationException("a guardian with a key or tool couldn't be placed.");
        placed.RemoveAll(p => p.Flag < 0);
        if (placed.Count(p => p.Hero >= 0) < heroes.Count) throw new InvalidOperationException("not every hero got a room.");

        // the start: elcid, the flags, the starting hero alone, the keys and tools, the airship close by
        StartOpenWorld(rom, startFlags, StartItems.Where(i => !given.Contains(i)).ToList(), startHero);
        // the way to the end: iris in elcid, then the shrine of daos
        PlaceIris(rom, placed.Select(p => p.Flag).ToList());
        ShrineBattles(rom, options, rng, monsters, report, crew);
        if (startHero != 0) report.Add(L2RandomizerReport.OpenWorld, "The start", "Starting hero", $"{starter}. Maxim is freed by a guardian, and joins for the ending if he isn't in the party.");

        report.Summary.Add($"Open world: a new game starts in Elcid with the story over up to the Shrine of Daos, {starter} alone with {(options.KeyLogic ? $"the {catalog.Items[startTool].Name.Trim()}, what the first dungeon needs and the airship" : "every key, the field tools and the airship")}. {placed.Count} guardians wait where the story's bosses were; six of them free a hero{(options.KeyLogic ? $", {given.Count} hand out the other field tools and the keys (in an order the game can always be finished in)" : "")}{(options.CapsuleRewards ? ", seven hold a capsule monster" : "")}. Once all are beaten, Iris in Elcid opens the way to the Shrine of Daos.");
        int guardianNumber = 0;
        foreach (var p in placed.OrderBy(p => roomLevel[p.Room]))
        {
            var things = p.Gives.Select(g => catalog.Items[g.Item].Name.Trim()).ToList();
            if (p.Hero < 0 && p.Gives.Count == 0 && p.Capsule < 0) things.Add(catalog.Items[p.Item].Name.Trim());
            if (p.Capsule >= 0) things.Add(CapsuleName(rom, p.Capsule) + " (capsule monster)");
            string guardian = $"{++guardianNumber:00}. Guardian in {PlaceName(rom, p.Room.Map)}";
            report.Add(L2RandomizerReport.OpenWorld, guardian, "Level", $"about {p.Level}");
            report.Add(L2RandomizerReport.OpenWorld, guardian, "Battle", $"{BattleNames(rom, p.Battle, monsters)} (story battle {p.Battle:X2})");
            if (things.Count > 0) report.Add(L2RandomizerReport.OpenWorld, guardian, "Gives", string.Join(" + ", things));
            if (p.Hero >= 0) report.Add(L2RandomizerReport.OpenWorld, guardian, "Frees", $"{L2Rom.Heroes[p.Hero]} (level {start.Heroes[p.Hero].Level})");
            if (needs != null && needs.TryGetValue(p, out var need) && need.All.Any())
                report.Add(L2RandomizerReport.OpenWorld, guardian, "Needs", string.Join(", ", need.All.Select(i => catalog.Items[i].Name.Trim())));
        }

        // hints last: they say where things ended up
        if (options.Hints)
            try { GiveHints(rom, options, placed, catalog, monsters, report); }
            catch (Exception ex) { report.Skipped.Add($"Hints: {ex.Message}"); }
        if (options.HintShop)
            try { HintShop(rom, options, placed, catalog, monsters, report); }
            catch (Exception ex) { report.Skipped.Add($"Hint shop: {ex.Message}"); }
    }

    // a capsule monster's name as the rom has it (the game's own when it's blank)
    private static string CapsuleName(RomBuffer rom, int c)
    {
        string name = L2Capsules.MonsterName(rom, c).Trim();
        if (name.Length == 0) return L2EventCommands.CapsuleNames[c];
        // the game keeps them in capitals (JELZE): Jelze reads better in a sentence
        return name.Any(char.IsLower) ? name : name[..1] + name[1..].ToLowerInvariant();
    }

    // a map's name with its number (a few of the game's names are garbled)
    private static string PlaceName(RomBuffer rom, int map)
    {
        string name = L2Maps.Name(rom, map).Trim();
        return name.Length > 0 && name.All(c => char.IsLetterOrDigit(c) || " '.-".Contains(c)) ? $"{name} (map {map:X2})" : $"map {map:X2}";
    }

    // the story event (head, id) of map still starts battle
    private static bool StoryEventHas(RomBuffer rom, int map, int head, int id, int battle)
    {
        try
        {
            int block = L2Events.Block(rom, map);
            if (block < 0) return false;
            var entry = L2EventBlocks.ReadLists(rom, block).FirstOrDefault(e => e.Head == head && e.Id == id);
            if (entry == null) return false;
            return L2EventScript.Read(rom, block + entry.Offset, block).Steps.Any(s => !s.IsText && s.Op == 0x53 && s.Bytes.Length > 1 && s.Bytes[1] == battle);
        }
        catch (Exception) { return false; }
    }

    private static List<int> MapMonsterLevels(RomBuffer rom, int map, List<L2Battle.Monster> monsters)
    {
        var levels = new List<int>();
        var (at, length) = L2Encounters.MapList(rom, map);
        for (int i = 0; i < length; i++)
        {
            int group = rom.ReadByte(at + i);
            if (group == 0xFF || group >= L2Encounters.GroupCount) break;
            foreach (int m in L2Encounters.Group(rom, group)) if (m != 0xFF && m < monsters.Count) levels.Add(monsters[m].Level);
        }
        return levels;
    }

    private static int BattleLevel(RomBuffer rom, int battle, List<L2Battle.Monster> monsters) =>
        L2Encounters.StoryBattle(rom, battle).Where(s => s.Monster != 0xFF && s.Monster < monsters.Count).Select(s => (int)monsters[s.Monster].Level).DefaultIfEmpty(1).Max();

    private static string BattleNames(RomBuffer rom, int battle, List<L2Battle.Monster> monsters) =>
        string.Join(", ", L2Encounters.StoryBattle(rom, battle).Where(s => s.Monster != 0xFF && s.Monster < monsters.Count).GroupBy(s => s.Monster)
            .Select(g => monsters[g.Key].Name.Trim() + (g.Count() > 1 ? $" x{g.Count()}" : "")));

    // steps

    private static L2Step Cmd(params int[] bytes) => new() { Bytes = bytes.Select(b => (byte)b).ToArray() };

    private static L2Step Say(string text, bool ends = false, int opener = 0x08) =>
        new() { Bytes = opener == 0x9E ? new byte[] { 0x9E, 0x05 } : new[] { (byte)opener }, IsText = true, Text = text, End = ends ? (byte)0x00 : (byte)0x01, OriginalEnd = 0xFF, OriginalText = "\u0001" };

    // text broken into lines and boxes the way the box shows them, a step per box (the last one ends the event when
    // ends says so)
    private static List<L2Step> Says(string text, int opener = 0x08, bool ends = false)
    {
        var boxes = L2Events.FitToBoxes(text);
        return boxes.Select((box, i) => Say(box, ends && i == boxes.Count - 1, opener)).ToList();
    }

    private static L2Step Jump(byte[] bytes, params L2Step[] to)
    {
        var step = new L2Step { Bytes = bytes };
        foreach (var t in to) step.Jumps.Add(new L2Jump { Step = t });
        return step;
    }

    private static L2Step IfFlag(int flag, bool on, L2Step to) => Jump(L2ExtraFlags.Step(on ? L2ExtraFlags.Use.IfOn : L2ExtraFlags.Use.IfOff, flag), to);
    private static L2Step Goto(L2Step to) => Jump(new byte[] { 0x1C, 0, 0 }, to);
    private static L2Step FlagOn(int flag) => new() { Bytes = L2ExtraFlags.Step(L2ExtraFlags.Use.On, flag) };
    private static L2Step FlagOff(int flag) => new() { Bytes = L2ExtraFlags.Step(L2ExtraFlags.Use.Off, flag) };
    private static L2Step End() => Cmd(0x00);

    // a yes / no question: yes goes to yes, no to no
    private static L2Step Ask(L2Step yes, L2Step no)
    {
        var step = new L2Step { Bytes = new byte[] { 0x10, 0x02, 0, 0, 0, 0 }, IsText = true, Text = "[08]Yes.\nNo.", End = 0x0B, OriginalEnd = 0xFF, OriginalText = "\u0001" };
        step.Jumps.Add(new L2Jump { Step = yes });
        step.Jumps.Add(new L2Jump { Step = no });
        return step;
    }

    // a command 14 check "all of these flags are on / off" that goes to otherwise when they aren't
    private static L2Step Check(IEnumerable<(int Flag, bool On)> flags, L2Step otherwise)
    {
        var bytes = new List<byte> { 0x14 };
        bool first = true;
        foreach (var (flag, on) in flags)
        {
            var (code, value) = L2ExtraFlags.CheckBytes((on ? 0x00 : 0x01) | (first ? 0 : 0x80), flag);
            bytes.Add((byte)code); bytes.Add((byte)value);
            first = false;
        }
        bytes.AddRange(new byte[] { 0x30, 0, 0, 0xFF });
        return Jump(bytes.ToArray(), otherwise);
    }

    private static L2Step GiveItem(int item) => Cmd(0x20 + (item >> 8), item & 0xFF, 1);

    // a map's own song (the first one its start-up script sets), or -1
    private static int MapSong(RomBuffer rom, int map)
    {
        int init = L2EventBlocks.InitScript(rom, map);
        var step = L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init)).Steps.FirstOrDefault(s => !s.IsText && s.Op == 0x4B && s.Bytes.Length > 1);
        return step?.Bytes[1] ?? -1;
    }

    // the song that plays on a map. a map with none of its own (most dungeon floors) keeps what the floor you came from
    // played, so it's the nearest map joined by exits that has one (not a boss song, that one is only for a fight).
    // -1 when nothing near has one
    private static int SongOn(RomBuffer rom, int map)
    {
        foreach (int near in Dungeon(rom, map))
        {
            int song;
            try { song = MapSong(rom, near); } catch (Exception) { continue; }
            if (song >= 0 && song != BossSong && song != SinistralSong && song != LastBattleSong) return song;
        }
        return -1;
    }

    // a character the start-up script makes only while the checks hold (a check of its own in front of its create)
    private static int AddCharacterWhen(RomBuffer rom, int map, int x, int y, int sprite, IEnumerable<(int Flag, bool On)> when)
    {
        int id = StandingCharacter(rom, map, x, y, sprite);
        int init = L2EventBlocks.InitScript(rom, map);
        var script = L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init));
        if (script.Problem != null) throw new InvalidOperationException("the start-up script can't be changed: " + script.Problem);
        int index = script.Steps.FindIndex(s => !s.IsText && s.Op == 0x68 && s.Bytes.Length >= 3 && s.Bytes[1] == id);
        if (index < 0 || index + 1 >= script.Steps.Count) throw new InvalidOperationException("the new character's create step went missing.");
        script.Steps.Insert(index, Check(when, script.Steps[index + 1]));
        L2EventBlocks.SaveInit(rom, map, script);
        return id;
    }

    // a character that stands on its tile: its walking area is just that tile (the way the game's bosses stand), an
    // added character otherwise wanders 2 tiles around
    private static int StandingCharacter(RomBuffer rom, int map, int x, int y, int sprite)
    {
        int id = L2EventBlocks.AddCharacter(rom, map, x, y, sprite, 0);
        var record = L2MapInfo.Records(rom, map, L2MapInfo.Characters, 8).First(r => 0x4F + r.Bytes[0] == id);
        rom.WriteBytes(record.At + 3, new[] { (byte)x, (byte)y, (byte)(x + 1), (byte)(y + 1) });
        return id;
    }

    private static void AddTalk(RomBuffer rom, int map, int actor, List<L2Step> steps)
    {
        int block = L2Events.Block(rom, map);
        var script = L2EventScript.New(block);
        script.Steps.Clear();
        script.Steps.AddRange(steps);
        L2EventBlocks.Add(rom, map, L2EventBlocks.TalkList, actor, script);
    }

    // hero joins. a full party (three heroes with the starting one) gets asked first: yes picks who leaves (they go
    // back to where they were freed, the next time that map loads), no leaves the hero standing here to talk to later.
    // done goes on after either way
    private static List<L2Step> JoinSteps(int hero, L2Step done, Crew crew)
    {
        int flag = crew.Flag[hero];
        var others = crew.Freed.Where(h => h != hero).ToList();
        // no 3D (line up the party) after the 2B: 3D shows the whole party even in a dungeon, where only the leader
        // walks, and the others then copy the leader's steps and fall out of line (jumps, pushes) until the map loads
        // again. 2B lines them up the game's own way
        var join = new List<L2Step> { Cmd(0x2B, hero), FlagOn(flag), Cmd(0x4C, 0x33) };
        join.AddRange(Says($"{L2Rom.Heroes[hero]} joins the party!", 0x9E));
        join.Add(Goto(done));
        var waits = Says($"{L2Rom.Heroes[hero]} waits here for now.", 0x9E);
        waits.Add(Goto(done));

        // who leaves: the three others in the party (their "in the party" flags), found by going down the others one
        // by one, then a question naming just those three. a question box only comes up after a speech box (08), not
        // after a narration (9E), and the one who'd speak may have gone, so both boxes go at a place of their own
        // (48 column row)
        var picks = new List<L2Step>();
        L2Step Pick(int k, List<int> inParty)
        {
            if (inParty.Count == 3)
            {
                var block = new List<L2Step> { Cmd(0x48, 0x02, 0x0A) };
                block.AddRange(Says("Who should leave the party?"));
                block.Add(Cmd(0x48, 0x02, 0x0A));
                var leaves = inParty.Select(other =>
                {
                    var leave = new List<L2Step> { Cmd(0x2C, other), FlagOff(crew.Flag[other]) };
                    leave.AddRange(Says($"{L2Rom.Heroes[other]} leaves the party.", 0x9E));
                    leave.Add(Goto(join[0]));
                    return leave;
                }).ToList();
                block.Add(Choose(string.Join("\n", inParty.Select(h => L2Rom.Heroes[h])), leaves.Select(l => l[0]).ToArray()));
                foreach (var leave in leaves) block.AddRange(leave);
                picks.AddRange(block);
                return block[0];
            }
            // fewer than three found: not full after all
            if (k == others.Count) return join[0];
            var with = Pick(k + 1, inParty.Append(others[k]).ToList());
            var without = Pick(k + 1, inParty);
            var test = new List<L2Step> { IfFlag(crew.Flag[others[k]], true, with), Goto(without) };
            picks.InsertRange(0, test);
            return test[0];
        }
        var pick = Pick(0, new List<int>());

        var ask = new List<L2Step> { Cmd(0x48, 0x02, 0x0A) };
        ask.AddRange(Says($"The party is full. Should {L2Rom.Heroes[hero]} join?"));
        ask.Add(Cmd(0x48, 0x02, 0x0A));
        ask.Add(Ask(pick, waits[0]));

        // counting the others in the party: node (k, c) looks at others[k] with c counted so far, "if they're in, go to
        // (k+1, c+1)" (the third one makes it full), then "go to (k+1, c)"
        var node = new L2Step[others.Count + 1, 3];
        for (int c = 0; c < 3; c++) node[others.Count, c] = Goto(join[0]);
        for (int k = others.Count - 1; k >= 0; k--)
            for (int c = 0; c < 3; c++)
                node[k, c] = IfFlag(crew.Flag[others[k]], true, c == 2 ? ask[0] : node[k + 1, c + 1]);
        var steps = new List<L2Step>();
        for (int k = 0; k < others.Count; k++)
            for (int c = 0; c < 3; c++) { steps.Add(node[k, c]); steps.Add(Goto(node[k + 1, c])); }
        for (int c = 0; c < 3; c++) steps.Add(node[others.Count, c]);
        steps.AddRange(join);
        steps.AddRange(ask);
        steps.AddRange(picks);
        steps.AddRange(waits);
        return steps;
    }

    // the guardian: talk to it and the battle starts. beaten, it flickers away and gives its reward. a hero it frees
    // shows up in its place (the same character, made to look like them) and stands there until they join
    private static void PlaceGuardian(RomBuffer rom, Placed p, Catalog catalog, Crew crew)
    {
        var room = p.Room;
        int song = SongOn(rom, room.Map);
        int boss = AddCharacterWhen(rom, room.Map, room.X, room.Y, p.Sprite, new[] { (p.Flag, false) });
        var end = End();
        var lose = Cmd(0xA5);
        int heroFlag = p.Hero >= 0 ? crew.Flag[p.Hero] : -1;
        // talked to again once beaten: the freed hero's talk while they haven't joined
        var beaten = p.Hero >= 0 ? HeroTalk(boss, p.Hero, crew) : new List<L2Step> { End() };
        var talk = new List<L2Step>
        {
            IfFlag(p.Flag, true, beaten[0]),
            Cmd(0x4B, BossSong),
            Cmd(0x53, p.Battle),
            IfFlag(0xFF, true, lose),
            Cmd(0x70), Cmd(0xA4), Cmd(0x76),
            FlagOn(p.Flag),
            Cmd(0x4C, 0x32), Cmd(0x9D, boss), Cmd(0x89, boss),
        };
        var after = song >= 0 ? Cmd(0x6F, song) : Cmd(0x38, 0x00);
        foreach (var (item, count) in p.Gives)
        {
            string name = catalog.Items[item].Name.Trim();
            talk.Add(Cmd(0x4C, 0x33));
            talk.Add(Cmd(0x20 + (item >> 8), item & 0xFF, count));
            talk.AddRange(Says(count > 1 ? $"Found {count} {name}s." : $"Found the {name}.", opener: 0x9E));
        }
        if (p.Hero >= 0)
        {
            // the guardian's character becomes the hero: 34 sprite, back on its tile (the flicker leaves it at 0, 0) and
            // shown again
            talk.Add(Cmd(0x34, boss, p.Hero));
            talk.Add(Cmd(0x2F, boss, room.X, room.Y));
            talk.Add(Cmd(0x2D, boss));
            talk.AddRange(Says($"{L2Rom.Heroes[p.Hero]} was held here!", opener: 0x9E));
            var hideIfJoined = IfFlag(heroFlag, false, after);
            talk.AddRange(JoinSteps(p.Hero, hideIfJoined, crew));
            talk.Add(hideIfJoined);
            talk.Add(Cmd(0x2E, boss));
        }
        else if (p.Gives.Count == 0 && p.Capsule < 0)
        {
            talk.Add(Cmd(0x4C, 0x33));
            talk.Add(GiveItem(p.Item));
            talk.AddRange(Says($"Found the {catalog.Items[p.Item].Name.Trim()}.", opener: 0x9E));
        }
        talk.Add(after);
        if (p.Capsule >= 0)
        {
            // a capsule monster: last, like the game's own capsule events (81 = the join and naming screen; the script
            // goes on after it, so the end right below matters: without it the lose part's A5 ran, a game over). just
            // the jingle, not the capsule song: that one would keep playing on the map after
            talk.Add(Cmd(0x4C, Fanfare));
            talk.AddRange(Says($"A capsule monster was sealed here! {CapsuleName(rom, p.Capsule)} joins.", opener: 0x9E));
            talk.Add(FlagOn(CapsuleFlags[p.Capsule]));
            talk.Add(Cmd(0x81, p.Capsule));
        }
        talk.Add(end);
        talk.Add(lose);
        talk.AddRange(beaten);
        AddTalk(rom, room.Map, boss, talk);
        if (p.Hero >= 0)
        {
            // the freed hero after the map loads again, there while the guardian is beaten and they aren't in the party
            int who = AddCharacterWhen(rom, room.Map, room.X, room.Y, p.Hero, new[] { (p.Flag, true), (heroFlag, false) });
            AddTalk(rom, room.Map, who, HeroTalk(who, p.Hero, crew));
        }
    }

    // talking to a freed hero who waits: they ask to come along. joining hides them right away; waiting keeps them here
    private static List<L2Step> HeroTalk(int actor, int hero, Crew crew)
    {
        var heroEnd = End();
        var joinDone = Cmd(0x38, 0x00);
        var talk = new List<L2Step> { IfFlag(crew.Flag[hero], true, heroEnd), Say("Let me come with you!") };
        talk.AddRange(JoinSteps(hero, joinDone, crew));
        talk.Add(joinDone);
        talk.Add(IfFlag(crew.Flag[hero], false, heroEnd));
        talk.Add(Cmd(0x2E, actor));
        talk.Add(heroEnd);
        return talk;
    }

    // a new game: elcid at its first preset point, the start flags, the starting hero alone, every key and tool, the
    // airship
    private static void StartOpenWorld(RomBuffer rom, List<int> flags, List<int> items, int startHero)
    {
        var points = L2StoryClear.PresetPoints(rom, Elcid);
        if (points.Count == 0) throw new InvalidOperationException("Elcid has no preset point to start on.");
        if (startHero != 0)
        {
            // the new game's party is just them (empty slots are FF), with their "in the party" flag on
            var newGame = L2Characters.ReadStart(rom);
            newGame.PartySize = 1;
            newGame.Party[0] = startHero;
            for (int i = 1; i < 4; i++) newGame.Party[i] = 0xFF;
            L2Characters.WriteStart(rom, newGame);
            flags = flags.Append(L2StoryParty.HeroFlag[startHero]).ToList();
        }
        L2MapEdit.SetTestStart(rom, Elcid, points[0].Id, flags, party: new List<int> { startHero });
        // the keys and tools go in the scene that sets the flags, before it sends the party into elcid
        var (map, scene, _) = L2MapEdit.NewGame(rom);
        int block = L2Events.Block(rom, map);
        var entry = L2EventBlocks.ReadLists(rom, block).First(e => e.Head == L2EventBlocks.SceneList && e.Id == scene);
        var script = L2EventScript.Read(rom, block + entry.Offset, block);
        int go = script.Steps.FindIndex(s => !s.IsText && s.Op == 0x16);
        if (go < 0) throw new InvalidOperationException("the start scene has no step into Elcid.");
        script.Steps.InsertRange(go, items.Select(GiveItem));
        L2EventBlocks.Save(rom, map, entry, script);
        // the airship by elcid
        var spot = WorldSpotOf(rom, Elcid) ?? (38, 204);
        var (x, y) = SeaNear(rom, spot.X, spot.Y);
        SetStartShip(rom, x, y);
    }

    // iris in elcid, by the start: once every guardian is beaten she hands over dual blade and sends the party to the
    // shrine of daos (shrine of daos 1F, point 1, its fade-in scene 63)
    private static void PlaceIris(RomBuffer rom, List<int> guardianFlags)
    {
        var points = L2StoryClear.PresetPoints(rom, Elcid);
        var (px, py) = (points[0].X, points[0].Y);
        int iris = StandingCharacter(rom, Elcid, px + 1, py - 1, IrisSprite);
        var end = End();
        var notYet = Says("Guardians still stand where the story's bosses fell. Beat every one of them, then come back to me.", ends: true);
        var no = Says("Come back when you are ready.", ends: true);
        var go = new List<L2Step> { GiveItem(DualBlade), Cmd(0x4C, 0x33), Say("Gets Dual Blade.", opener: 0x9E), Cmd(0x16, 0xE7, 0x63, 0x01) };
        var talk = new List<L2Step> { Check(guardianFlags.Select(f => (f, true)), notYet[0]) };
        talk.AddRange(Says("Every guardian is beaten. Take Dual Blade, and I will send you to the Shrine of Daos. There is no way back from there. Are you ready?"));
        talk.Add(Ask(go[0], no[0]));
        talk.AddRange(go);
        talk.AddRange(notYet);
        talk.AddRange(no);
        talk.Add(end);
        AddTalk(rom, Elcid, iris, talk);
    }

    // the sinistrals' map sprites (gades, amon, erim, daos)
    private static readonly Dictionary<int, int> SinistralSprites = new() { [0x21] = 0x7A, [0x22] = 0x79, [0x23] = 0x38, [0x24] = 0x7B };

    // the one standing on 3F (story character 29, drawn as another sprite from the start-up script), 4F and 5F
    // (character 50) looks like the sinistral fought there now
    private static void SinistralLooks(RomBuffer rom, List<int> order)
    {
        void Create(int map, int sprite)
        {
            int at = L2EventBlocks.InitScript(rom, map);
            var script = L2EventScript.Read(rom, at, L2EventBlocks.InitBase(at));
            var create = script.Steps.FirstOrDefault(s => !s.IsText && s.Op == 0x68 && s.Bytes.Length >= 3 && s.Bytes[1] == 0x50)
                ?? throw new InvalidOperationException($"the Shrine of Daos (map {map:X2}) has no sinistral standing.");
            create.Bytes[2] = (byte)sprite;
            L2EventBlocks.SaveInit(rom, map, script);
        }
        Create(0xEA, SinistralSprites[order[2]]);
        Create(0xEB, SinistralSprites[order[3]]);
        if (order[1] != 0x22)
        {
            int at = L2EventBlocks.InitScript(rom, 0xE9);
            var script = L2EventScript.Read(rom, at, L2EventBlocks.InitBase(at));
            int end = script.Steps.FindLastIndex(s => !s.IsText && s.Op == 0x00);
            script.Steps.Insert(end < 0 ? script.Steps.Count : end, Cmd(0x34, 0x29, SinistralSprites[order[1]]));
            L2EventBlocks.SaveInit(rom, 0xE9, script);
        }
    }

    // guardians' stats follow their room: hp, attack, defense... by (room level / boss level)^0.75, exp and gold by the
    // ratio itself. a monster also met in random battles or other story fights stays as it is; one in two guardians'
    // fights gets the smaller change
    private static void ScaleGuardians(RomBuffer rom, List<Placed> placed, List<L2Battle.Monster> monsters, L2RandomizerReport report)
    {
        var keep = new HashSet<int>();
        for (int g = 0; g < L2Encounters.GroupCount; g++)
            foreach (int m in L2Encounters.Group(rom, g)) if (m != 0xFF && m < monsters.Count) keep.Add(monsters[m].Offset);
        var guardianBattles = placed.Select(p => p.Battle).ToHashSet();
        for (int b = 0; b < L2Encounters.StoryBattleCount(rom); b++)
            if (!guardianBattles.Contains(b))
                try { foreach (var s in L2Encounters.StoryBattle(rom, b)) if (s.Monster != 0xFF && s.Monster < monsters.Count) keep.Add(monsters[s.Monster].Offset); } catch (Exception) { }
        var factors = new Dictionary<int, double>();
        foreach (var p in placed)
        {
            double f = Math.Clamp(p.Level / (double)Math.Max(1, BattleLevel(rom, p.Battle, monsters)), 0.25, 4);
            foreach (var s in L2Encounters.StoryBattle(rom, p.Battle))
            {
                if (s.Monster == 0xFF || s.Monster >= monsters.Count) continue;
                int key = monsters[s.Monster].Offset;
                factors[key] = factors.TryGetValue(key, out var had) && Math.Abs(had - 1) < Math.Abs(f - 1) ? had : f;
            }
        }
        int scaled = 0;
        foreach (var (offset, f) in factors)
        {
            if (keep.Contains(offset) || Math.Abs(f - 1) < 0.05) continue;
            var m = monsters.First(x => x.Offset == offset);
            double k = Math.Pow(f, 0.75);
            ushort U(int v, int max) => (ushort)Math.Clamp((int)Math.Round(v * k), v > 0 ? 1 : 0, max);
            byte B(int v) => (byte)Math.Clamp((int)Math.Round(v * k), v > 0 ? 1 : 0, 255);
            m.Hp = U(m.Hp, 65535); m.Mp = U(m.Mp, 65535); m.Atp = U(m.Atp, 999); m.Dfp = U(m.Dfp, 999);
            m.Agl = B(m.Agl); m.Int = B(m.Int); m.Gut = B(m.Gut); m.Mgr = B(m.Mgr);
            m.Exp = (ushort)Math.Clamp((int)Math.Round(m.Exp * f), 0, 65535);
            m.Gold = (ushort)Math.Clamp((int)Math.Round(m.Gold * f), 0, 65535);
            L2Battle.WriteMonster(rom, m);
            scaled++;
        }
        report.Add(L2RandomizerReport.OpenWorld, "The start", "Guardians", $"scaled to their rooms ({scaled} kinds of boss)");
    }

    // the shrine of daos as plain battles: gades on 1F, amon on 3F, erim on 4F, daos on 5F. daos beaten, the others
    // leave, the door below opens (the game's own tile copies) and story flag 73 goes on, so maxim goes down to the
    // mystic stones and the game's ending like after the story's battle
    private static void ShrineBattles(RomBuffer rom, L2RandomizerOptions options, Rng rng, List<L2Battle.Monster> monsters, L2RandomizerReport report, Crew crew)
    {
        // the sinistrals' battles by floor (1F, 3F, 4F, 5F), shuffled when asked, and how each one looks on the map
        var order = new List<int> { 0x21, 0x22, 0x23, 0x24 };
        if (options.ShuffleSinistrals)
        {
            rng.Shuffle(order);
            SinistralLooks(rom, order);
            foreach (var (floor, i) in new[] { "1F", "3F", "4F", "5F" }.Select((f, i) => (f, i))) report.Add(L2RandomizerReport.OpenWorld, "Shrine of Daos", floor, BattleNames(rom, order[i], monsters));
        }
        int finalSong = options.FinalBattleSong switch { FinalSong.LastBattle => LastBattleSong, FinalSong.Boss => BossSong, _ => SinistralSong };
        string last = BattleNames(rom, order[3], monsters);
        if (last.Length == 0) last = "Daos";
        Battle(0xE7, 0x01, order[0], 0x70, Array.Empty<L2Step>());
        Battle(0xE9, 0x01, order[1], 0x71, new[] { Cmd(0x4C, 0x32), Cmd(0x9D, 0x29), Cmd(0x89, 0x29) });
        // amon (3F, story character 29), erim (4F) and daos (5F) stand on the map until beaten: they flicker away
        Battle(0xEA, 0x01, order[2], 0x72, new[] { Cmd(0x4C, 0x32), Cmd(0x9D, 0x50), Cmd(0x89, 0x50) });
        var ending = new List<L2Step> { Cmd(0x4C, 0x32), Cmd(0x9D, 0x50), Cmd(0x89, 0x50) };
        // a random party for the last battle: the starting hero comes back after it (one of the four makes room), so
        // the ending below finds them in the party like always
        var finalParty = new List<L2Step>();
        if (options.RandomFinalParty)
        {
            finalParty = FinalPartySteps(new Rng(options.Seed, "final party"), crew, out var chosen);
            report.Add(L2RandomizerReport.OpenWorld, "Shrine of Daos", "Last party", string.Join(", ", chosen.Select(h => L2Rom.Heroes[h])));
            report.Summary.Add($"Random last battle: {last} is fought by " + string.Join(", ", chosen.Select(h => L2Rom.Heroes[h])) + ".");
            if (!chosen.Contains(crew.Start))
            {
                int room = chosen.First(h => h != 0);
                ending.Add(Cmd(0x2C, room));
                ending.Add(FlagOff(crew.Flag[room]));
                ending.Add(Cmd(0x2B, crew.Start));
                ending.Add(FlagOn(crew.Flag[crew.Start]));
            }
        }
        // the ending is maxim's: everyone else leaves. the starting hero is always in, so the party is never empty:
        // the freed ones leave first, maxim joins if he isn't there, then the starting hero goes
        foreach (int h in crew.Freed.Where(h => h != 0))
        {
            var skip = Cmd(0x38, 0x00);
            ending.Add(IfFlag(crew.Flag[h], false, skip));
            ending.Add(Cmd(0x2C, h));
            ending.Add(FlagOff(crew.Flag[h]));
            ending.Add(skip);
        }
        if (crew.Start != 0)
        {
            var inAlready = Cmd(0x38, 0x00);
            ending.Add(IfFlag(crew.Flag[0], true, inAlready));
            ending.Add(Cmd(0x2B, 0x00));
            ending.Add(FlagOn(crew.Flag[0]));
            ending.Add(inAlready);
            ending.Add(Cmd(0x2C, crew.Start));
            ending.Add(FlagOff(crew.Flag[crew.Start]));
        }
        ending.AddRange(Says($"{last} is gone... but Doom Island is falling! The Mystic Stones below must be destroyed.", 0x61));
        foreach (var (to, from) in new[] { (0x15, 0x10), (0x16, 0x11), (0x17, 0x12), (0x18, 0x13), (0x19, 0x14) }) { ending.Add(Cmd(0x43, to, from)); ending.Add(Cmd(0x37, 0x01)); }
        ending.Add(Cmd(0x28));
        Battle(0xEB, 0x01, order[3], 0x73, ending.ToArray(), finalParty);

        void Battle(int map, int trigger, int battle, int flag, L2Step[] won, List<L2Step>? first = null)
        {
            int block = L2Events.Block(rom, map);
            var entry = L2EventBlocks.ReadLists(rom, block).FirstOrDefault(e => e.Head == L2EventBlocks.TriggerList && e.Id == trigger)
                ?? throw new InvalidOperationException($"the Shrine of Daos (map {map:X2}) has no trigger {trigger:X2}.");
            var end = End();
            var lose = Cmd(0xA5);
            var steps = new List<L2Step> { IfFlag(flag, true, end) };
            if (first != null) steps.AddRange(first);
            steps.AddRange(new[] { Cmd(0x4B, map == 0xEB ? finalSong : SinistralSong), Cmd(0x53, battle), IfFlag(0xFF, true, lose), Cmd(0x70), Cmd(0xA4), Cmd(0x76) });
            steps.AddRange(won);
            steps.Add(FlagOn(flag));
            steps.Add(Cmd(0x6F, map == 0xEB ? 0x38 : 0x0A));
            steps.Add(end);
            steps.Add(lose);
            var script = L2EventScript.New(block);
            script.Steps.Clear();
            script.Steps.AddRange(steps);
            L2EventBlocks.Save(rom, map, entry, script);
        }
    }
}
