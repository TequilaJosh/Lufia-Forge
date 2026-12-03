namespace LufiaForge.Core.Lufia2.Randomizer;

public static partial class L2Randomizer
{
    // the new-game code that sets up the ship ($83:AE74, 27 bytes), as the US game has it
    private const int ShipCode = 0x1AE74;
    private static readonly byte[] ShipOriginal = HookPatch.Hex("A9 FF 8D E0 09 9C EE 09 9C EF 09 9C E1 09 9C E2 09 A9 20 8D E3 09 A9 CC 8D E4 09");

    // a new game has the ship, flying allowed (the game's own default), parked on the sea at (x, y), story flag 95 set
    // so leaving a town doesn't send it back to its dock: STZ $09E0 / STZ $09EE / STZ $09EF / STZ $09E1 / STZ $09E2 /
    // LDX #yyxx / STX $09E3 / LDA #$20 / TSB $0790 / NOP
    public static void SetStartShip(RomBuffer rom, int x, int y)
    {
        var now = rom.ReadBytes(ShipCode, ShipOriginal.Length);
        bool ours = now[0] == 0x9C && now[15] == 0xA2;
        if (!ours && !now.SequenceEqual(ShipOriginal)) throw new InvalidOperationException("The new-game ship code isn't the game's, so the airship can't be given at the start.");
        rom.WriteBytes(ShipCode, HookPatch.Hex($"9C E0 09 9C EE 09 9C EF 09 9C E1 09 9C E2 09 A2 {x:X2} {y:X2} 8E E3 09 A9 20 0C 90 07 EA"));
    }

    // the sea tile with land beside it nearest to (x, y) on lufia 2's world
    public static (int X, int Y) SeaNear(RomBuffer rom, int x, int y)
    {
        var cells = L2WorldMap.Cells(L2Rom.ReadFile(rom, L2WorldMap.MapFile));
        int Terrain(int tx, int ty)
        {
            int big = cells[(ty / 2) * 128 + tx / 2];
            int small = rom.ReadUInt16Le(L2WorldMap.BigBlocks + big * 8 + ((ty & 1) * 2 + (tx & 1)) * 2);
            return L2WorldMap.Terrain(rom, small);
        }
        (int, int)? best = null;
        int bestD = int.MaxValue;
        for (int ty = 3; ty < 253; ty++)
            for (int tx = 3; tx < 253; tx++)
            {
                int d = Math.Abs(tx - x) + Math.Abs(ty - y);
                if (d >= bestD || Terrain(tx, ty) != 0x30) continue;
                bool land = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(o => Terrain(tx + o.Item1, ty + o.Item2) is 0x00 or 0x10 or 0x20);
                if (land) { best = (tx, ty); bestD = d; }
            }
        return best ?? (x, y);
    }

    // where a map's exits to the world map put the party (the first one), or null
    private static (int X, int Y)? WorldSpotOf(RomBuffer rom, int map) =>
        L2MapInfo.Read(rom, map).Where(e => e.Kind == "Exit" && e.DestMap == 0).Select(e => ((int, int)?)(e.DestX, e.DestY)).FirstOrDefault();

    // the airship from the start, on the sea next to the town the game starts in (Elcid)
    private static void GiveAirship(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var spot = WorldSpotOf(rom, 0x03) ?? (38, 204);
        var (x, y) = SeaNear(rom, spot.X, spot.Y);
        SetStartShip(rom, x, y);
        report.Summary.Add($"Airship: a new game has it, on the sea at ({x},{y}) by Elcid. Walk onto it, L to take off.");
    }

    // dungeon doors on lufia 2's world map shuffled: each door is a world map exit and the exits (of any map) that lead
    // back onto its tile. two doors swap where they lead, and the ways out of each dungeon now come out at its new
    // door. towns stay put, and so do doors with no way back (one-way) and the hall of worlds' gate
    private static void RandomizeEntrances(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "entrances");
        int hall = L2Worlds.Home(rom)?.Hall ?? -1;
        var world = L2MapInfo.Read(rom, 0).Where(e => e.Kind == "Exit" && e.DestMap > 1 && e.DestMap < L2Maps.Count(rom) && e.DestMap != hall).ToList();
        var backs = new List<(int Map, L2MapInfo.Entry Exit)>();
        for (int m = 2; m < L2Maps.Count(rom); m++)
            foreach (var e in L2MapInfo.Read(rom, m).Where(e => e.Kind == "Exit" && e.DestMap == 0)) backs.Add((m, e));
        var doors = new List<(L2MapInfo.Entry Door, List<(int Map, L2MapInfo.Entry Exit)> Back)>();
        foreach (var e in world)
        {
            if (L2MapScreens.IsTown(L2Maps.Name(rom, e.DestMap))) continue;
            // the ways back come out on the door or a tile or two beside it
            var back = backs.Where(b => b.Exit.DestX >= e.X1 - 2 && b.Exit.DestX <= e.X2 + 2 && b.Exit.DestY >= e.Y1 - 2 && b.Exit.DestY <= e.Y2 + 2).ToList();
            if (back.Count == 0) continue;
            doors.Add((e, back));
        }
        // passages (a dungeon with more than one door on the world map, like the cave from Elcid to Sundletan) stay: they
        // join the lands
        var doorsInto = world.GroupBy(e => e.DestMap).ToDictionary(g => g.Key, g => g.Count());
        doors.RemoveAll(d => doorsInto[d.Door.DestMap] > 1);
        // doors only swap with doors of the same land (walkable ground joined up), so what the story needs next is still
        // reached at the same time as before
        var land = Lands(rom);
        int LandOf(L2MapInfo.Entry e)
        {
            for (int r = 0; r <= 3; r++)
                for (int y = e.Y1 - r; y <= e.Y2 + r; y++)
                    for (int x = e.X1 - r; x <= e.X2 + r; x++)
                        if (x >= 0 && y >= 0 && x < 256 && y < 256 && land[y * 256 + x] > 0) return land[y * 256 + x];
            return -1;
        }
        // a way back that two doors could own goes with the nearer one
        foreach (var (map, exit) in backs)
        {
            var owners = doors.Where(d => d.Back.Any(x => x.Exit.At == exit.At)).ToList();
            if (owners.Count < 2) continue;
            var keep = owners.OrderBy(d => Math.Abs(d.Door.X1 - exit.DestX) + Math.Abs(d.Door.Y1 - exit.DestY)).First();
            foreach (var o in owners.Where(o => o.Door.At != keep.Door.At)) o.Back.RemoveAll(x => x.Exit.At == exit.At);
        }
        var order = Enumerable.Range(0, doors.Count).ToList();
        foreach (var group in Enumerable.Range(0, doors.Count).GroupBy(i => LandOf(doors[i].Door)))
        {
            var members = group.ToList();
            if (group.Key < 0 || members.Count < 2) continue;
            // every door of the land moves (a shuffle that leaves one where it was is shuffled again)
            var shuffled = members.ToList();
            do rng.Shuffle(shuffled); while (shuffled.Where((o, k) => o == members[k]).Any());
            for (int k = 0; k < members.Count; k++) order[members[k]] = shuffled[k];
        }
        if (order.Select((o, i) => o != i).All(moved => !moved)) { report.Skipped.Add("Entrances: no two dungeon doors share a land, so none were swapped."); return; }
        // door i now leads where door order[i] led; the ways back from there come out at door i
        int moved = 0;
        for (int i = 0; i < doors.Count; i++)
        {
            if (order[i] == i) continue;
            moved++;
            var (door, _) = doors[i];
            var (from, fromBack) = doors[order[i]];
            L2MapInfo.WriteExit(rom, door, from.DestMap, from.DestX, from.DestY);
            foreach (var (map, exit) in fromBack) L2MapInfo.WriteExit(rom, exit, 0, door.X1, door.Y1);
            report.Add(L2RandomizerReport.Entrances, "World map doors", $"({door.X1},{door.Y1})", "leads to " + PlaceName(rom, from.DestMap), $"(was {PlaceName(rom, door.DestMap)})");
        }
        report.Summary.Add($"Entrances: {moved} dungeon doors on the world map lead to other dungeons of the same land (towns and passages stay).");
    }

    // lufia 2's world map's lands: each walkable tile (plain, desert, forest) numbered by the ground it joins up with
    // (0 = water or mountain)
    private static int[] Lands(RomBuffer rom)
    {
        var cells = L2WorldMap.Cells(L2Rom.ReadFile(rom, L2WorldMap.MapFile));
        var walk = new bool[256 * 256];
        for (int ty = 0; ty < 256; ty++)
            for (int tx = 0; tx < 256; tx++)
            {
                int small = rom.ReadUInt16Le(L2WorldMap.BigBlocks + cells[(ty / 2) * 128 + tx / 2] * 8 + ((ty & 1) * 2 + (tx & 1)) * 2);
                walk[ty * 256 + tx] = L2WorldMap.Terrain(rom, small) is 0x00 or 0x10 or 0x20;
            }
        var land = new int[256 * 256];
        int next = 0;
        var queue = new Queue<int>();
        for (int start = 0; start < land.Length; start++)
        {
            if (!walk[start] || land[start] != 0) continue;
            land[start] = ++next;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int at = queue.Dequeue(), x = at % 256, y = at / 256;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = (x + dx) & 255, ny = (y + dy) & 255, n = ny * 256 + nx;
                    if (walk[n] && land[n] == 0) { land[n] = next; queue.Enqueue(n); }
                }
            }
        }
        return land;
    }
}
