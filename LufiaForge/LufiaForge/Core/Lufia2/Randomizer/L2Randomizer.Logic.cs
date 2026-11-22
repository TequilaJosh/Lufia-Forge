namespace LufiaForge.Core.Lufia2.Randomizer;

// open world keys and tools (the idea from terror wave, the rules are our own): the field tools and the keys are
// guardian rewards, handed out so the game can always be finished. what a guardian's room needs is worked out from
// the rom:
// - keys: every key the key tables of its dungeon's maps name (its dungeon = the maps joined to the room by exits, up
//   to the world map). keys are scenario items (a bit each at $7E:091E, list $97:FDA0): walking into a door with
//   its key opens it ($8E:B63B) and the key stays, so one of each is enough
// - tools: a tool the story has handed out by the room's own fight (so the game's own way there could have needed it)
//   that the dungeon's puzzles react to (arrow spots for the arrows, bomb spots, hammer spots). the hook works on
//   the map's blocks, not on puzzle spots (only 2 maps have its event 0B), so every room from its tower on needs it
// both rules ask for more than the game really needs, never less, so a seed can't be stuck
public static partial class L2Randomizer
{
    private const int Hook = 0x1A7, Bomb = 0x1A8, Arrow = 0x1A9, FireArrow = 0x1AA, Hammer = 0x1AB;
    private static readonly int[] FieldTools = { Arrow, Bomb, Hook, FireArrow, Hammer };

    // the story battle from which the game has handed each tool out: the arrow from the start, the bomb in alunze
    // castle (taken a little early), the hook in gordovan west tower, the fire arrow on phantom tree mountain, the
    // hammer on flower mountain
    private static readonly Dictionary<int, int> ToolFrom = new() { [Arrow] = 0, [Bomb] = 0x03, [Hook] = 0x0B, [FireArrow] = 0x12, [Hammer] = 0x15 };

    // the keys a reward hands out: the ones with a door in some key table (not the ancient cave's)
    private static bool IsLogicKey(int item) => item is >= 0x1AD and <= 0x1C0 && item != 0x1AE;

    private sealed class Need
    {
        public HashSet<int> Tools { get; } = new();
        public Dictionary<int, int> Keys { get; } = new();
        public List<int> Maps { get; } = new();
        public IEnumerable<int> All => Tools.Concat(Keys.Keys);
    }

    // the maps joined to map by exits, not through a world map
    private static List<int> Dungeon(RomBuffer rom, int map)
    {
        var worlds = new HashSet<int> { 0, 1 };
        try { foreach (var w in L2Worlds.Read(rom)) worlds.Add(w.InfoMap); } catch (Exception) { }
        var seen = new List<int> { map };
        var queue = new Queue<int>();
        queue.Enqueue(map);
        while (queue.Count > 0 && seen.Count < 40)
        {
            int at = queue.Dequeue();
            List<int> exits;
            try { exits = L2MapInfo.Read(rom, at).Where(e => e.Kind == "Exit").Select(e => e.DestMap).Distinct().ToList(); }
            catch (Exception) { continue; }
            foreach (int to in exits)
                if (!worlds.Contains(to) && to < L2Maps.Count(rom) && !seen.Contains(to)) { seen.Add(to); queue.Enqueue(to); }
        }
        return seen;
    }

    // a map's key table (event block, head 2 id 03): door number + 1, the key item (u16), ended by 0
    private static List<int> KeyTable(RomBuffer rom, int map)
    {
        var list = new List<int>();
        try
        {
            int block = L2Events.Block(rom, map);
            if (block < 0) return list;
            var e = L2EventBlocks.ReadLists(rom, block).FirstOrDefault(x => x.Head == 2 && x.Id == 3);
            if (e == null) return list;
            for (int at = block + e.Offset; rom.ReadByte(at) != 0 && list.Count < 40; at += 3)
                list.Add(rom.ReadByte(at + 1) | rom.ReadByte(at + 2) << 8);
        }
        catch (Exception) { }
        return list;
    }

    // the puzzle categories a map has scripts for (03 arrow spots, 04 bomb, 07 hammer)
    private static HashSet<int> PuzzleKinds(RomBuffer rom, int map)
    {
        try
        {
            int block = L2Puzzles.Block(rom, map);
            if (block < 0) return new HashSet<int>();
            var entries = L2Puzzles.Entries(rom, block);
            var kinds = entries.Select(e => e.Category).ToHashSet();
            return kinds;
        }
        catch (Exception) { return new HashSet<int>(); }
    }

    private static Need NeedOf(RomBuffer rom, Room room)
    {
        var need = new Need();
        need.Maps.AddRange(Dungeon(rom, room.Map));
        var kinds = need.Maps.SelectMany(m => PuzzleKinds(rom, m)).ToHashSet();
        foreach (int tool in FieldTools)
        {
            if (ToolFrom[tool] > room.Battle) continue;
            bool reacts = tool switch { Arrow or FireArrow => kinds.Contains(3), Bomb => kinds.Contains(4), Hammer => kinds.Contains(7), _ => true };
            if (reacts) need.Tools.Add(tool);
        }
        foreach (int key in need.Maps.SelectMany(m => KeyTable(rom, m)).Where(IsLogicKey))
            need.Keys[key] = need.Keys.GetValueOrDefault(key) + 1;
        return need;
    }

    // what each guardian room needs, in words (for tests and the spoilers)
    public static List<string> KeyLogicTable(RomBuffer rom)
    {
        var items = L2Battle.Items(rom);
        return Rooms.Select(room =>
        {
            var need = NeedOf(rom, room);
            return $"{PlaceName(rom, room.Map)} battle {room.Battle:X2}: {string.Join(", ", need.Tools.Select(t => items[t].Name.Trim()))} | " +
                   string.Join(", ", need.Keys.Keys.Select(k => items[k].Name.Trim())) +
                   $" | maps {string.Join(" ", need.Maps.Select(m => m.ToString("X2")))}";
        }).ToList();
    }

    // places the tools and keys on the guardians, walking the game forward from the start in order of strength: the
    // weakest room still shut (one of the three weakest, at random) picks what it's missing, and each of those goes
    // to an open guardian no stronger than that room (one with nothing yet when there's one). so the game opens up
    // about in order of strength and the player is never sent somewhere stronger than the next place on the way.
    // up to two per guardian. null if it can't be done
    private const int MostPerGuardian = 2;

    private static Dictionary<Placed, List<int>>? FillLogic(Rng rng, List<Placed> placed, Dictionary<Placed, Need> needs, Func<Placed, double> strength,
        HashSet<int> start, List<int> progression)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            var have = new HashSet<int>(start);
            var left = new HashSet<int>(progression);
            var at = new Dictionary<Placed, List<int>>();
            int Count(Placed p) => at.TryGetValue(p, out var l) ? l.Count : 0;
            bool Open(Placed p) => needs[p].All.All(have.Contains);
            void Put(Placed p, int item) { if (!at.ContainsKey(p)) at[p] = new List<int>(); at[p].Add(item); have.Add(item); left.Remove(item); }
            bool ok = true;
            while (left.Count > 0)
            {
                var open = placed.Where(p => Open(p) && Count(p) < MostPerGuardian).ToList();
                if (open.Count == 0) { ok = false; break; }
                var shut = placed.Where(p => !Open(p)).OrderBy(strength).ToList();
                if (shut.Count == 0)
                {
                    // everything is open: the rest anywhere
                    Put(rng.Pick(open), left.First());
                    continue;
                }
                var target = shut[rng.Next(Math.Min(3, shut.Count))];
                var missing = needs[target].All.Where(i => !have.Contains(i)).ToList();
                if (missing.Any(i => !left.Contains(i))) { ok = false; break; }
                int item = rng.Pick(missing);
                var fit = open.Where(p => strength(p) <= strength(target)).ToList();
                if (fit.Count == 0) fit = open.OrderBy(strength).Take(1).ToList();
                var empty = fit.Where(p => Count(p) == 0).ToList();
                Put(rng.Pick(empty.Count > 0 ? empty : fit), item);
            }
            if (ok) return at;
        }
        return null;
    }

    // a play-through check: from the start, beat whatever can be reached, take what it gives, until nothing new.
    // true when every guardian gets beaten
    private static bool Beatable(List<Placed> placed, Dictionary<Placed, Need> needs, HashSet<int> start, Dictionary<Placed, List<int>> at)
    {
        var have = new HashSet<int>(start);
        var beaten = new HashSet<Placed>();
        for (bool more = true; more;)
        {
            more = false;
            foreach (var p in placed)
                if (!beaten.Contains(p) && needs[p].All.All(have.Contains))
                {
                    beaten.Add(p);
                    if (at.TryGetValue(p, out var given)) have.UnionWith(given);
                    more = true;
                }
        }
        return beaten.Count == placed.Count;
    }

    // treasure chests that hold a tool or a key the guardians hand out now get something of about middling worth
    private static int EmptyStoryChests(RomBuffer rom, Catalog catalog, Rng rng, HashSet<int> moved)
    {
        var pool = catalog.Ranked.Where(i => catalog.Items[i].Price > 0).ToList();
        int changed = 0;
        for (int map = 2; map < L2Maps.Count(rom); map++)
        {
            List<L2Chests.Chest> chests;
            try { chests = L2Chests.Read(rom, map); } catch (Exception) { continue; }
            foreach (var c in chests.Where(c => moved.Contains(c.Item)))
            {
                c.Item = pool[Math.Clamp((int)(pool.Count * (0.3 + 0.4 * rng.NextDouble())), 0, pool.Count - 1)];
                L2Chests.WriteItem(rom, c);
                changed++;
            }
        }
        return changed;
    }
}
