namespace LufiaForge.Core.Lufia2;

// more than one world map. the game already keeps a world number at $7E:09EA (0 the surface, 1 the sea floor, 2 the
// world map scenes) and an 18-byte record per world at $86:CE32 (tiles file, map file, map info number, palette, big
// blocks, small blocks, extra palette, WorldMapSelectWorld $86:CDF5 puts its offset in $09EB). bank $86 has no room
// for more records, so the surface world's reads get hooked instead: while event counter 0F ($7E:07AD) holds a world
// number 1-n, the surface uses that world's map file, big block table, battle zones and map info (its own exits: town
// entrances, the gate), and skips lufia 2's story changes to the map ($86:AE4D, they're lufia 2's places). everything
// else (tiles, small blocks, palettes, walking, ships) stays the surface's, so every world is drawn with lufia 2's
// blocks.
//
// the worlds join through gates: a shrine on each world leads to the hall of worlds (a blank map), whose edges lead
// to each world's gate. a map exit puts the party on the world map at its x, y ($05B0 / $05B1), so the world gets
// picked by where the party arrives: arriving on a gate's tile sets counter 0F to its world (lufia 2's own gate gives
// 0). an event can't do it, command 16 to map 00 only sets x ($80:A2BA)
//
// hooks (bank $86, checked against the US rom):
// - $CE09 (15 bytes) LDY $CE3B,X ... STA $E5: the big block table pointer ($DF / $E3, bank $E1 / $E5)
// - $CD11 (8 bytes) LDX $09EB / LDY $CE34,X / STY $54: the map file
// - $CD29 (5 bytes) LDA $09EA / BNE: the battle zones (file 193 for lufia 2, a copy from the rom for the others)
// - $9F37 (11 bytes, A 16-bit) the map info number times 3 (WorldMapExitList)
// - $AE4D (8 bytes) LDA $09EA / BNE / LDY #0: no story changes on the other worlds
// - $9E4F (12 bytes) the start of the entrance check (each tile centre, LDA $09E1 / BEQ / LDA $09E0 / CMP #2 / BEQ,
//   the "flying: no entrances" test, now in our code): the worlds' edges. the world map wraps round at its edges;
//   when the party's tile ($11F2 / $11F4) jumps from the last quarter to the first (or back) and that world has a
//   neighbour that way (Links: east, west, north, south), counter 0F becomes the neighbour and the party leaves for map 00 at the same tile
//   through the entrance check's own ending ($9EB7: arrival point, fade, the ship parked, back to the map loader), so
//   the neighbour world loads with the party (on foot, on the ship or flying) where it crossed. the last tile is
//   forgotten whenever a world loads ($7F:FEF8-FEFA), so arriving somewhere else isn't a crossing
// the code, the world list, the gate list, the links and the layout they were made from (a grid of 4 x 3 places, the
// Worlds page) live in one "LF2WX" block in the added space. a gate at x FF is none (worlds joined only by their edges)
//
// a new world (AddWorld) is a map file (ids 2A9-2AF), a copy of a big block table (lufia 2's or another world's: its
// look), 4 KB of battle zones and a blank new map (16 x 14) that holds its map info: its entrances
public static class L2Worlds
{
    public const int Counter = 0x0F, CounterRam = 0x7E079E + Counter;
    // file ids the game leaves unused (its files end at 2A8, new maps start at 2B0), in the LF2MX file table
    public const int FirstFile = 0x2A9, MaxWorlds = 7;
    public const int GateExitId = 0x60;
    private const string Magic = "LF2WX";
    private const int EntriesAt = 0x10, EntrySize = 0x20, LinksAt = 0xF0, HomeAt = 0x110, GridAt = 0x114, FlagsAt = 0x07, CodeAt = 0x120, BlockSize = 0x600;
    public const int GridCols = 4, GridRows = 3, NoGate = 0xFF;
    // ram for the edges: the tile at the last tile centre, whether there was one since the world loaded
    private const int LastX = 0x7FFEF8, LastY = 0x7FFEF9, LastValid = 0x7FFEFA;
    public const int NoLink = 0xFF;

    private static readonly (int At, byte[] Original)[] Sites =
    {
        (0x34E09, new byte[] { 0xBC, 0x3B, 0xCE, 0x84, 0xDF, 0x84, 0xE3, 0xBD, 0x3D, 0xCE, 0x85, 0xE1, 0x1A, 0x85, 0xE5 }),
        (0x34D11, new byte[] { 0xAE, 0xEB, 0x09, 0xBC, 0x34, 0xCE, 0x84, 0x54 }),
        (0x34D29, new byte[] { 0xAD, 0xEA, 0x09, 0xD0, 0x12 }),
        (0x31F37, new byte[] { 0xAC, 0xEB, 0x09, 0xB9, 0x36, 0xCE, 0x0A, 0x79, 0x36, 0xCE, 0xAA }),
        (0x32E4D, new byte[] { 0xAD, 0xEA, 0x09, 0xD0, 0x44, 0xA0, 0x00, 0x00 }),
        (0x31E4F, new byte[] { 0xAD, 0xE1, 0x09, 0xF0, 0x07, 0xAD, 0xE0, 0x09, 0xC9, 0x02, 0xF0, 0x15 }),
    };

    // where each world's edges lead: the neighbour world past its east, west, north and south edges, for worlds 0-n.
    // NoLink = that edge just wraps round to the world's other side, like lufia 2's
    public sealed record Link(int East, int West, int North, int South)
    {
        public static readonly Link None = new(NoLink, NoLink, NoLink, NoLink);
    }

    public static List<Link> Links(RomBuffer rom)
    {
        int block = Block(rom);
        var list = new List<Link>();
        if (block < 0) return list;
        int count = rom.ReadByte(block + 6) + 1, version = rom.ReadByte(block + 5);
        for (int w = 0; w < count; w++)
        {
            int at = block + LinksAt;
            list.Add(version >= 3 ? new Link(rom.ReadByte(at + w * 4), rom.ReadByte(at + w * 4 + 1), rom.ReadByte(at + w * 4 + 2), rom.ReadByte(at + w * 4 + 3))
                : version == 2 ? new Link(rom.ReadByte(at + w * 2), rom.ReadByte(at + w * 2), rom.ReadByte(at + w * 2 + 1), rom.ReadByte(at + w * 2 + 1))
                : Link.None);
        }
        return list;
    }

    // the layout the links come from: a grid of GridCols x GridRows places, each a world number or -1; Wrap = a row's
    // or a column's two ends join (the world maps wrap round, so going off the end comes back at the other one)
    public sealed record Layout(int[] Cells, bool Wrap)
    {
        public static Layout Empty => new(Enumerable.Repeat(-1, GridCols * GridRows).ToArray(), true);
        public int At(int col, int row) => Cells[row * GridCols + col];
        public (int Col, int Row)? Find(int world) { int i = Array.IndexOf(Cells, world); return i < 0 ? null : (i % GridCols, i / GridCols); }
    }

    public static Layout ReadLayout(RomBuffer rom)
    {
        int block = Block(rom);
        if (block < 0) return Layout.Empty;
        if (rom.ReadByte(block + 5) >= 3 && (rom.ReadByte(block + FlagsAt) & 2) != 0)
            return new Layout(Enumerable.Range(0, GridCols * GridRows).Select(i => rom.ReadByte(block + GridAt + i) is var c && c == 0xFF ? -1 : (int)c).ToArray(),
                (rom.ReadByte(block + FlagsAt) & 1) != 0);
        return FromLinks(Links(rom));
    }

    // the links a layout makes: each world's neighbours are the worlds in the places next to it. with Wrap, past the
    // last world of a row (or column) is the first one; a world alone in its row (column) just wraps onto itself.
    // an empty place next to a world: that edge leads nowhere new
    public static List<Link> LinksFrom(Layout layout, int worldCount)
    {
        var links = Enumerable.Range(0, worldCount + 1).Select(_ => Link.None).ToList();
        int Step(int col, int row, int dc, int dr)
        {
            int c = col + dc, r = row + dr;
            if (c >= 0 && c < GridCols && r >= 0 && r < GridRows) return layout.At(c, r) is var near && near >= 0 ? near : NoLink;
            if (!layout.Wrap) return NoLink;
            // past the grid's end: the furthest world the other way along the same row / column, if the places between are full
            int w = NoLink;
            for (c = col - dc, r = row - dr; c >= 0 && c < GridCols && r >= 0 && r < GridRows; c -= dc, r -= dr)
            {
                if (layout.At(c, r) < 0) break;
                w = layout.At(c, r);
            }
            return w;
        }
        for (int row = 0; row < GridRows; row++)
            for (int col = 0; col < GridCols; col++)
            {
                int w = layout.At(col, row);
                if (w < 0 || w > worldCount) continue;
                // a row's end that has an empty place after it wraps too: treat that place as the grid's end
                int east = Step(col, row, 1, 0), west = Step(col, row, -1, 0), north = Step(col, row, 0, -1), south = Step(col, row, 0, 1);
                if (layout.Wrap)
                {
                    if (east == NoLink) east = Far(layout, col, row, -1, 0);
                    if (west == NoLink) west = Far(layout, col, row, 1, 0);
                    if (north == NoLink) north = Far(layout, col, row, 0, 1);
                    if (south == NoLink) south = Far(layout, col, row, 0, -1);
                }
                links[w] = new Link(Keep(east, w), Keep(west, w), Keep(north, w), Keep(south, w));
            }
        return links;
    }

    // the last world going (dc, dr) from (col, row) before an empty place or the grid's end
    private static int Far(Layout layout, int col, int row, int dc, int dr)
    {
        int w = NoLink;
        for (int c = col + dc, r = row + dr; c >= 0 && c < GridCols && r >= 0 && r < GridRows && layout.At(c, r) >= 0; c += dc, r += dr) w = layout.At(c, r);
        return w;
    }

    private static int Keep(int link, int self) => link == self ? NoLink : link;

    // a layout for links made some other way (version 2 blocks): the worlds placed by walking their links from
    // lufia 2's world, wrapping on
    private static Layout FromLinks(List<Link> links)
    {
        var at = new Dictionary<int, (int C, int R)> { [0] = (0, 0) };
        var queue = new Queue<int>(new[] { 0 });
        while (queue.Count > 0)
        {
            int w = queue.Dequeue();
            var (c, r) = at[w];
            if (w >= links.Count) continue;
            foreach (var (n, dc, dr) in new[] { (links[w].East, 1, 0), (links[w].West, -1, 0), (links[w].South, 0, 1), (links[w].North, 0, -1) })
                if (n != NoLink && n < links.Count && !at.ContainsKey(n) && !at.ContainsValue((c + dc, r + dr))) { at[n] = (c + dc, r + dr); queue.Enqueue(n); }
        }
        int minC = at.Values.Min(v => v.C), minR = at.Values.Min(v => v.R);
        var cells = Enumerable.Repeat(-1, GridCols * GridRows).ToArray();
        foreach (var (w, (c, r)) in at)
            if (c - minC < GridCols && r - minR < GridRows) cells[(r - minR) * GridCols + c - minC] = w;
        return new Layout(cells, true);
    }

    // one more world: its name, map file, big block table (each 4 small blocks: top left, top right, bottom left,
    // bottom right), battle zones (64 x 64), the map whose info holds its exits, and its gate (top left tile)
    public sealed record World(string Name, int FileId, int TableAt, int BlockCount, int ZonesAt, int InfoMap, int GateX, int GateY);

    // the world map file of world n (0 = lufia 2's)
    public static int FileOf(int world) => world == 0 ? L2WorldMap.MapFile : FirstFile + world - 1;

    // the block, found from the first hook: it jumps to the first entry of the code's jump table
    public static int Block(RomBuffer rom)
    {
        if (rom.ReadByte(Sites[0].At) != 0x22) return -1;
        int at = L2Rom.SnesToFile((int)rom.ReadUInt24Le(Sites[0].At + 1)) - CodeAt;
        if (at < 0 || at + 8 > rom.Length) return -1;
        return rom.ReadByte(at) == 'L' && rom.ReadByte(at + 1) == 'F' && rom.ReadByte(at + 2) == '2' && rom.ReadByte(at + 3) == 'W' && rom.ReadByte(at + 4) == 'X' ? at : -1;
    }

    public static bool IsInstalled(RomBuffer rom) => Block(rom) >= 0;

    // the worlds after lufia 2's (empty if none)
    public static List<World> Read(RomBuffer rom)
    {
        var list = new List<World>();
        int block = Block(rom);
        if (block < 0) return list;
        int count = rom.ReadByte(block + 6);
        for (int i = 0; i < count; i++)
        {
            int e = block + EntriesAt + i * EntrySize;
            string name = new string(rom.ReadBytes(e + 14, 18).TakeWhile(c => c != 0).Select(c => (char)c).ToArray());
            list.Add(new World(name, rom.ReadUInt16Le(e), (int)rom.ReadUInt24Le(e + 2), rom.ReadUInt16Le(e + 5), (int)rom.ReadUInt24Le(e + 7),
                rom.ReadByte(e + 10), rom.ReadByte(e + 11), rom.ReadByte(e + 12)));
        }
        return list;
    }

    // which world map a map number stands for in the editor: 0 for the world map, n for the map holding world n's
    // entrances, -1 for any other map
    public static int WorldOf(RomBuffer rom, int map)
    {
        if (map == 0) return 0;
        if (map < L2NewMaps.GameCount) return -1;
        var worlds = Read(rom);
        int i = worlds.FindIndex(w => w.InfoMap == map);
        return i < 0 ? -1 : i + 1;
    }

    // lufia 2's own gate (x, y) and the hall of worlds map, or null
    public static (int GateX, int GateY, int Hall)? Home(RomBuffer rom)
    {
        int block = Block(rom);
        if (block < 0) return null;
        return (rom.ReadByte(block + HomeAt), rom.ReadByte(block + HomeAt + 1), rom.ReadByte(block + HomeAt + 3));
    }

    // the parts the editor reads world n with (0 = lufia 2's)
    public static L2WorldMap.Parts PartsOf(RomBuffer rom, int world)
    {
        if (world == 0) return L2WorldMap.World;
        var w = Read(rom)[world - 1];
        return L2WorldMap.World with { MapFile = w.FileId, BigBlocks = w.TableAt };
    }

    // writes the world list, the gates and the code, and puts the hooks in. lufia 2's gate at (homeX, homeY)
    // links: where each world's edges lead, layout: what they were made from (null keeps the rom's)
    public static void Write(RomBuffer rom, IReadOnlyList<World> worlds, int homeX, int homeY, int hall, IReadOnlyList<Link>? links = null, Layout? layout = null)
    {
        links ??= Links(rom);
        layout ??= IsInstalled(rom) ? ReadLayout(rom) : null;
        if (worlds.Count > MaxWorlds) throw new InvalidOperationException($"At most {MaxWorlds} more worlds.");
        foreach (var (at, original) in Sites)
        {
            byte first = rom.ReadByte(at);
            if (first != 0x22 && !rom.ReadBytes(at, original.Length).AsSpan().SequenceEqual(original))
                throw new InvalidOperationException("This ROM's world map code isn't the US game's, so more worlds can't be added.");
        }
        int block = Block(rom);
        if (block < 0) block = L2Rom.Allocate(rom, BlockSize);
        var data = new byte[BlockSize];
        System.Text.Encoding.ASCII.GetBytes(Magic).CopyTo(data, 0);
        data[5] = 3;   // version 3: the edges' links, a way each, and the layout
        data[6] = (byte)worlds.Count;
        var fixedLinks = Enumerable.Range(0, worlds.Count + 1).Select(w => w < links.Count ? links[w] : Link.None)
            .Select(l => new Link(Fit(l.East), Fit(l.West), Fit(l.North), Fit(l.South))).ToList();
        int Fit(int n) => n <= worlds.Count ? n : NoLink;
        for (int w = 0; w <= worlds.Count; w++)
        {
            data[LinksAt + w * 4] = (byte)fixedLinks[w].East; data[LinksAt + w * 4 + 1] = (byte)fixedLinks[w].West;
            data[LinksAt + w * 4 + 2] = (byte)fixedLinks[w].North; data[LinksAt + w * 4 + 3] = (byte)fixedLinks[w].South;
        }
        if (layout != null)
        {
            data[FlagsAt] = (byte)(2 | (layout.Wrap ? 1 : 0));
            for (int i = 0; i < GridCols * GridRows; i++) data[GridAt + i] = (byte)(layout.Cells[i] is var c && c >= 0 && c <= worlds.Count ? c : 0xFF);
        }
        for (int i = 0; i < worlds.Count; i++)
        {
            var w = worlds[i];
            int e = EntriesAt + i * EntrySize;
            data[e] = (byte)w.FileId; data[e + 1] = (byte)(w.FileId >> 8);
            data[e + 2] = (byte)w.TableAt; data[e + 3] = (byte)(w.TableAt >> 8); data[e + 4] = (byte)(w.TableAt >> 16);
            data[e + 5] = (byte)w.BlockCount; data[e + 6] = (byte)(w.BlockCount >> 8);
            data[e + 7] = (byte)w.ZonesAt; data[e + 8] = (byte)(w.ZonesAt >> 8); data[e + 9] = (byte)(w.ZonesAt >> 16);
            data[e + 10] = (byte)w.InfoMap; data[e + 11] = (byte)w.GateX; data[e + 12] = (byte)w.GateY; data[e + 13] = GateExitId;
            var name = System.Text.Encoding.ASCII.GetBytes(w.Name);
            Array.Copy(name, 0, data, e + 14, Math.Min(17, name.Length));
        }
        data[HomeAt] = (byte)homeX; data[HomeAt + 1] = (byte)homeY; data[HomeAt + 2] = GateExitId; data[HomeAt + 3] = (byte)hall;
        int codeSnes = L2Rom.FileToSnes(block + CodeAt);
        var code = Code(codeSnes, worlds, homeX, homeY, fixedLinks, out var entries);
        if (CodeAt + code.Length > BlockSize) throw new InvalidOperationException("The world code doesn't fit its block.");
        code.CopyTo(data, CodeAt);
        rom.WriteBytes(block, data);
        // the hooks: JSL to each entry, the rest of the replaced bytes skipped
        byte[] Jsl(int target) => new byte[] { 0x22, (byte)target, (byte)(target >> 8), (byte)(target >> 16) };
        rom.WriteBytes(Sites[0].At, Jsl(entries[0]).Concat(new byte[] { 0x80, 0x09 }).Concat(Enumerable.Repeat((byte)0xEA, 9)).ToArray());
        rom.WriteBytes(Sites[1].At, Jsl(entries[1]).Concat(Enumerable.Repeat((byte)0xEA, 4)).ToArray());
        rom.WriteBytes(Sites[2].At, Jsl(entries[2]).Concat(new byte[] { 0x60 }).ToArray());
        rom.WriteBytes(Sites[3].At, Jsl(entries[3]).Concat(Enumerable.Repeat((byte)0xEA, 7)).ToArray());
        rom.WriteBytes(Sites[4].At, Jsl(entries[4]).Concat(new byte[] { 0xD0, 0x43, 0xEA, 0xEA }).ToArray());
        // BCS $9E70 (flying: no entrances), then on into $9E5B
        rom.WriteBytes(Sites[5].At, Jsl(entries[5]).Concat(new byte[] { 0xB0, 0x1B }).Concat(Enumerable.Repeat((byte)0xEA, 6)).ToArray());
    }

    // puts the original code back (the worlds' data stays, unused)
    public static void Remove(RomBuffer rom)
    {
        foreach (var (at, original) in Sites) rom.WriteBytes(at, original);
    }

    // the worlds page

    // why worlds can't be added to this rom, or null
    public static string? CantAdd(RomBuffer rom)
    {
        if (!rom.IsLufia2) return "Only Lufia II has these world maps.";
        foreach (var (at, original) in Sites)
            if (rom.ReadByte(at) != 0x22 && !rom.ReadBytes(at, original.Length).AsSpan().SequenceEqual(original))
                return "This ROM's world map code isn't the US game's (another patch changed it), so more world maps can't be added.";
        if (Read(rom).Count >= MaxWorlds) return $"There are {MaxWorlds} more worlds already, the most there can be.";
        return null;
    }

    // the names of worlds 0-n (lufia 2's first)
    public static List<string> Names(RomBuffer rom) => new[] { "Lufia II's world" }.Concat(Read(rom).Select(w => w.Name)).ToList();

    // the big block the sea is drawn with most on lufia 2's world (all four quarters water)
    public static int SeaBlock(RomBuffer rom)
    {
        var cells = L2WorldMap.Cells(L2Rom.ReadFile(rom, L2WorldMap.MapFile));
        bool Water(int big) => Enumerable.Range(0, 4).All(q => L2WorldMap.Terrain(rom, rom.ReadUInt16Le(L2WorldMap.BigBlocks + big * 8 + q * 2)) == 0x30);
        return cells.GroupBy(c => c).OrderByDescending(g => g.Count()).Select(g => g.Key).First(Water);
    }

    // a new world: from = the world it starts as a copy of (its look, land and battle zones; not its entrances), or -1
    // for open sea drawn with lufia 2's blocks. returns its number (1-7)
    public static int AddWorld(RomBuffer rom, string name, int from) => L2Rom.AllOrNothing(rom, () =>
    {
        if (CantAdd(rom) is { } why) throw new InvalidOperationException(why);
        name = new string(name.Trim().Where(c => c >= 0x20 && c < 0x7F).Take(17).ToArray());
        if (name.Length == 0) throw new InvalidOperationException("A world needs a name.");
        var worlds = Read(rom);
        var home = Home(rom);
        if (!L2NewMaps.IsInstalled(rom)) L2NewMaps.Install(rom);
        int source = Math.Max(0, from);
        var parts = PartsOf(rom, source);
        var file = L2Rom.ReadFile(rom, parts.MapFile);
        var cells = L2WorldMap.Cells(file);
        int count = source == 0 ? L2WorldMap.BigBlockCount(L2WorldMap.World, cells) : worlds[source - 1].BlockCount;
        if (from < 0) Array.Fill(cells, SeaBlock(rom));
        var table = rom.ReadBytes(parts.BigBlocks, count * 8);
        var zones = source == 0 ? L2Rom.ReadFile(rom, 0x193).Take(0x1000).ToArray() : rom.ReadBytes(worlds[source - 1].ZonesAt, 0x1000);
        if (zones.Length < 0x1000) zones = zones.Concat(new byte[0x1000 - zones.Length]).ToArray();
        int fileId = Enumerable.Range(FirstFile, MaxWorlds).First(id => worlds.All(w => w.FileId != id));
        int tableAt = L2Rom.Allocate(rom, table.Length);
        rom.WriteBytes(tableAt, table);
        int zonesAt = L2Rom.Allocate(rom, zones.Length);
        rom.WriteBytes(zonesAt, zones);
        L2Rom.WriteNewFile(rom, fileId, L2WorldMap.WithCells(file, cells));
        // the map holding its entrances: a blank one, made from Merix Village like the worlds before
        const int Template = 0x3E;
        int grass = L2Maps.Read(rom, Template).Layers[0].Blocks.GroupBy(x => x).OrderByDescending(g => g.Count()).First().Key;
        int carrier = L2NewMaps.Create(rom, Template, blank: true, 16, 14, grass);
        try { L2MapNames.Write(rom, carrier, name); } catch (InvalidOperationException) { }
        worlds.Add(new World(name, fileId, tableAt, count, zonesAt, carrier, NoGate, NoGate));
        Write(rom, worlds, home?.GateX ?? NoGate, home?.GateY ?? NoGate, home?.Hall ?? 0);
        return worlds.Count;
    });

    // takes world n (1-7) out: the later ones move down a number, the layout and the mini map's places follow. its map
    // file, blocks and the map that held its entrances stay in the rom (that map can be deleted on the Maps page)
    public static void RemoveWorld(RomBuffer rom, int world) => L2Rom.AllOrNothing(rom, () =>
    {
        var worlds = Read(rom);
        if (world < 1 || world > worlds.Count) throw new InvalidOperationException("There's no such world.");
        var home = Home(rom)!.Value;
        var layout = ReadLayout(rom);
        int Shift(int w) => w == world ? -1 : w > world ? w - 1 : w;
        var newLayout = new Layout(layout.Cells.Select(Shift).ToArray(), layout.Wrap);
        if (L2MapScreens.IsInstalled(rom))
        {
            var places = L2MapScreens.ReadPlaces(rom).Where(p => p.World != world).Select(p => p with { World = Shift(p.World) }).ToList();
            L2MapScreens.WritePlaces(rom, places);
        }
        worlds.RemoveAt(world - 1);
        Write(rom, worlds, home.GateX, home.GateY, home.Hall, LinksFrom(newLayout, worlds.Count), newLayout);
        return 0;
    });

    public static void RenameWorld(RomBuffer rom, int world, string name) => L2Rom.AllOrNothing(rom, () =>
    {
        var worlds = Read(rom);
        if (world < 1 || world > worlds.Count) throw new InvalidOperationException("Lufia II's own world keeps its name.");
        name = new string(name.Trim().Where(c => c >= 0x20 && c < 0x7F).Take(17).ToArray());
        if (name.Length == 0) throw new InvalidOperationException("A world needs a name.");
        worlds[world - 1] = worlds[world - 1] with { Name = name };
        try { L2MapNames.Write(rom, worlds[world - 1].InfoMap, name); } catch (InvalidOperationException) { }
        var home = Home(rom)!.Value;
        Write(rom, worlds, home.GateX, home.GateY, home.Hall);
        return 0;
    });

    // places the worlds on the layout grid and joins them by it
    public static void SetLayout(RomBuffer rom, Layout layout)
    {
        var worlds = Read(rom);
        var home = Home(rom) ?? throw new InvalidOperationException("Add a world first.");
        Write(rom, worlds, home.GateX, home.GateY, home.Hall, LinksFrom(layout, worlds.Count), layout);
    }

    // where world w's edges lead, in words (for the page)
    public static string Describe(RomBuffer rom, int w)
    {
        var links = Links(rom);
        var names = Names(rom);
        if (w >= links.Count) return "";
        string To(int n) => n == NoLink || n >= names.Count ? "wraps round" : names[n];
        var l = links[w];
        return $"east: {To(l.East)}, west: {To(l.West)}, north: {To(l.North)}, south: {To(l.South)}";
    }

    // a tiny 65816 assembler: bytes, labels and 8-bit branches, JSR / JMP within the block
    private sealed class Asm
    {
        public readonly List<byte> Bytes = new();
        private readonly Dictionary<string, int> _labels = new();
        private readonly List<(int At, string Label, bool Relative)> _fixups = new();
        private readonly int _base;
        public Asm(int baseSnes) => _base = baseSnes;
        public int Here => _base + Bytes.Count;
        public Asm B(params int[] b) { foreach (var x in b) Bytes.Add((byte)x); return this; }
        public Asm Label(string name) { _labels[name] = Bytes.Count; return this; }
        public Asm Branch(int op, string label) { Bytes.Add((byte)op); _fixups.Add((Bytes.Count, label, true)); Bytes.Add(0); return this; }
        public Asm Abs(int op, string label) { Bytes.Add((byte)op); _fixups.Add((Bytes.Count, label, false)); Bytes.Add(0); Bytes.Add(0); return this; }
        public Asm Long(int op, int address) => B(op, address & 0xFF, address >> 8 & 0xFF, address >> 16 & 0xFF);
        public Asm Imm16(int op, int value) => B(op, value & 0xFF, value >> 8 & 0xFF);
        public byte[] Done()
        {
            foreach (var (at, label, rel) in _fixups)
            {
                int target = _labels[label];
                if (rel)
                {
                    int d = target - (at + 1);
                    if (d < -128 || d > 127) throw new InvalidOperationException("branch too far: " + label);
                    Bytes[at] = (byte)d;
                }
                else { int a = (_base + target) & 0xFFFF; Bytes[at] = (byte)a; Bytes[at + 1] = (byte)(a >> 8); }
            }
            return Bytes.ToArray();
        }
    }

    private const int LDA_LONG = 0xAF, STA_LONG = 0x8F, LDA_IMM = 0xA9, CMP_IMM = 0xC9, BNE = 0xD0, BEQ = 0xF0, BCS = 0xB0, BRA = 0x80,
        JSR = 0x20, RTS = 0x60, RTL = 0x6B;

    // entries: big blocks, map file, zones, map info, story changes
    private static byte[] Code(int baseSnes, IReadOnlyList<World> worlds, int homeX, int homeY, IReadOnlyList<Link> links, out int[] entries)
    {
        var a = new Asm(baseSnes);
        int n = worlds.Count;
        // a jump table first, so the hooks always land at the block's start + CodeAt + 3 k (Block finds it from there)
        for (int k = 0; k < 6; k++) a.Abs(0x4C, $"h{k}");
        // getv (A 8-bit, keeps X and Y): arriving on a gate's tile sets counter 0F to its world. then A = the world
        // the surface shows (0 = lufia 2's, also for the sea floor and the scenes), Z set when 0
        a.Label("getv");
        var gates = new List<(int X, int Y, int W)> { (homeX, homeY, 0) };
        for (int i = 0; i < n; i++) gates.Add((worlds[i].GateX, worlds[i].GateY, i + 1));
        gates.RemoveAll(g => g.X == NoGate);
        for (int g = 0; g < gates.Count; g++)
        {
            a.Long(LDA_LONG, 0x7E05B0).B(CMP_IMM, gates[g].X).Branch(BNE, $"g{g}")
             .Long(LDA_LONG, 0x7E05B1).B(CMP_IMM, gates[g].Y).Branch(BNE, $"g{g}")
             .B(LDA_IMM, gates[g].W).Long(STA_LONG, CounterRam).Label($"g{g}");
        }
        a.Long(LDA_LONG, 0x7E09EA).Branch(BNE, "zero")
         .Long(LDA_LONG, CounterRam).B(CMP_IMM, n + 1).Branch(BCS, "zero")
         .Long(LDA_LONG, CounterRam).B(RTS)
         .Label("zero").B(LDA_IMM, 0).B(RTS);

        // big block table: Y = address, A = bank, then stored like the game does
        a.Label("h0");
        a.Abs(JSR, "getv").Branch(BEQ, "bo");
        for (int i = 0; i < n; i++)
        {
            int snes = L2Rom.FileToSnes(worlds[i].TableAt);
            a.B(CMP_IMM, i + 1).Branch(BNE, $"b{i}").Imm16(0xA0, snes & 0xFFFF).B(LDA_IMM, snes >> 16).Branch(BRA, "bs").Label($"b{i}");
        }
        a.Label("bo").B(0xBC, 0x3B, 0xCE).B(0xBD, 0x3D, 0xCE)            // LDY $CE3B,X / LDA $CE3D,X
         .Label("bs").B(0x84, 0xDF, 0x84, 0xE3, 0x85, 0xE1, 0x1A, 0x85, 0xE5, RTL);

        // map file: Y = file id, stored in $54. a world loads: the last tile is forgotten (the edges)
        a.Label("h1");
        a.B(LDA_IMM, 0).Long(STA_LONG, LastValid);
        a.B(0xAE, 0xEB, 0x09).Abs(JSR, "getv").Branch(BEQ, "fo");          // LDX $09EB
        for (int i = 0; i < n; i++) a.B(CMP_IMM, i + 1).Branch(BNE, $"f{i}").Imm16(0xA0, worlds[i].FileId).Branch(BRA, "fs").Label($"f{i}");
        a.Label("fo").B(0xBC, 0x34, 0xCE).Label("fs").B(0x84, 0x54, RTL);  // LDY $CE34,X / STY $54

        // battle zones: the surface only. lufia 2's from file 193, the others copied from the rom (4 KB to $7F:E000)
        a.Label("h2");
        a.Long(LDA_LONG, 0x7E09EA).Branch(BEQ, "zsurf").Abs(0x4C, "zd").Label("zsurf")
         .Abs(JSR, "getv").Branch(BNE, "zother").Abs(0x4C, "zo").Label("zother");   // jumps: seven worlds' copies are too long to branch over
        for (int i = 0; i < n; i++)
        {
            int snes = L2Rom.FileToSnes(worlds[i].ZonesAt);
            a.B(CMP_IMM, i + 1).Branch(BNE, $"z{i}")
             .B(0x8B, 0xC2, 0x20).Imm16(LDA_IMM, 0x0FFF).Imm16(0xA2, snes & 0xFFFF).Imm16(0xA0, 0xE000)   // PHB / REP #$20 / LDA / LDX / LDY
             .B(0x54, 0x7F, snes >> 16).B(0xE2, 0x20, 0xAB, RTL).Label($"z{i}");                              // MVN / SEP #$20 / PLB
        }
        a.Label("zo").Imm16(0xA2, 0x0193).B(0x86, 0x54).Imm16(0xA2, 0xE000).B(0x86, 0x60).B(LDA_IMM, 0x7F).B(0x85, 0x62)
         .Long(0x22, 0x808E9D).Label("zd").B(RTL);

        // map info (A 16-bit on entry and exit): X = info number times 3
        a.Label("h3");
        a.B(0xAC, 0xEB, 0x09).B(0xE2, 0x20).Abs(JSR, "getv").B(0xC2, 0x20).Imm16(0x29, 0x00FF).Branch(BEQ, "io");   // LDY $09EB / SEP / getv / REP / AND
        for (int i = 0; i < n; i++) a.Imm16(CMP_IMM, i + 1).Branch(BNE, $"i{i}").Imm16(LDA_IMM, worlds[i].InfoMap * 3).Branch(BRA, "is").Label($"i{i}");
        a.Label("io").B(0xB9, 0x36, 0xCE, 0x0A, 0x18, 0x79, 0x36, 0xCE)    // LDA $CE36,Y / ASL / CLC / ADC $CE36,Y
         .Label("is").B(0xAA, RTL);                                          // TAX

        // story changes: Z clear (skip them) on the sea floor, the scenes and the other worlds. Y = 0 like before
        a.Label("h4");
        a.Imm16(0xA0, 0x0000).Long(LDA_LONG, 0x7E09EA).Branch(BNE, "sd").Abs(JSR, "getv").Label("sd").B(RTL);

        // the edges (each tile centre, A 8-bit, X/Y 16-bit, DB = $86). C set = flying (no entrances), like the code
        // it replaces. a crossing to a linked world doesn't come back: it leaves through $86:9EB7
        a.Label("h5");
        a.Long(LDA_LONG, 0x7E09EA).Branch(BEQ, "esurf").Abs(0x4C, "eskip").Label("esurf");   // the surface only
        a.Abs(JSR, "getv").Long(STA_LONG, 0x7FFEFB);                        // the world on show
        a.Long(LDA_LONG, LastValid).Branch(BNE, "ewas").Abs(0x4C, "enew").Label("ewas");
        // east / west: from the last quarter to the first or back
        a.Long(LDA_LONG, LastX).B(CMP_IMM, 0xC0).Branch(0x90, "ew1")
         .Long(LDA_LONG, 0x7E11F2).B(CMP_IMM, 0x40).Branch(BCS, "ew1")
         .Long(LDA_LONG, 0x7FFEFB).Abs(0x4C, "eeast").Label("ew1")
         .Long(LDA_LONG, LastX).B(CMP_IMM, 0x40).Branch(BCS, "nsj")
         .Long(LDA_LONG, 0x7E11F2).B(CMP_IMM, 0xC0).Branch(BCS, "ewgo")
         .Label("nsj").Abs(0x4C, "ns");
        a.Label("ewgo").Long(LDA_LONG, 0x7FFEFB);
        // ewgo: went east (last x in the last quarter, now in the first), ewgo2: went west
        a.Abs(0x4C, "ewest");
        a.Label("eeast");
        for (int w = 0; w <= n; w++)
            if (links[w].East != NoLink) a.B(CMP_IMM, w).Branch(BNE, $"e_{w}").B(LDA_IMM, links[w].East).Abs(0x4C, "ego").Label($"e_{w}");
        a.Abs(0x4C, "enew");
        a.Label("ewest");
        for (int w = 0; w <= n; w++)
            if (links[w].West != NoLink) a.B(CMP_IMM, w).Branch(BNE, $"w_{w}").B(LDA_IMM, links[w].West).Abs(0x4C, "ego").Label($"w_{w}");
        a.Abs(0x4C, "enew");
        // north / south
        a.Label("ns").Long(LDA_LONG, LastY).B(CMP_IMM, 0xC0).Branch(0x90, "ns1")
         .Long(LDA_LONG, 0x7E11F4).B(CMP_IMM, 0x40).Branch(BCS, "ns1")
         .Long(LDA_LONG, 0x7FFEFB).Abs(0x4C, "esouth").Label("ns1")
         .Long(LDA_LONG, LastY).B(CMP_IMM, 0x40).Branch(BCS, "nsno")
         .Long(LDA_LONG, 0x7E11F4).B(CMP_IMM, 0xC0).Branch(BCS, "nsgo")
         .Label("nsno").Abs(0x4C, "enew");
        a.Label("nsgo").Long(LDA_LONG, 0x7FFEFB);
        a.Abs(0x4C, "enorth");
        a.Label("esouth");
        for (int w = 0; w <= n; w++)
            if (links[w].South != NoLink) a.B(CMP_IMM, w).Branch(BNE, $"s_{w}").B(LDA_IMM, links[w].South).Abs(0x4C, "ego").Label($"s_{w}");
        a.Abs(0x4C, "enew");
        a.Label("enorth");
        for (int w = 0; w <= n; w++)
            if (links[w].North != NoLink) a.B(CMP_IMM, w).Branch(BNE, $"n_{w}").B(LDA_IMM, links[w].North).Abs(0x4C, "ego").Label($"n_{w}");
        // no crossing (or nowhere to go): remember this tile
        a.Label("enew")
         .Long(LDA_LONG, 0x7E11F2).Long(STA_LONG, LastX)
         .Long(LDA_LONG, 0x7E11F4).Long(STA_LONG, LastY)
         .B(LDA_IMM, 1).Long(STA_LONG, LastValid);
        // flying: C set
        a.Label("eskip").Long(LDA_LONG, 0x7E09E1).Branch(BEQ, "eclc")
         .Long(LDA_LONG, 0x7E09E0).B(CMP_IMM, 2).Branch(BEQ, "esec")
         .Label("eclc").B(0x18, RTL)
         .Label("esec").B(0x38, RTL);
        // over to world A: counter 0F, map 00 at this tile (the arrival point), not "from a town's exit", then the
        // entrance check's ending with A = the facing, Y = the arrival point
        a.Label("ego").Long(STA_LONG, CounterRam)
         .B(LDA_IMM, 0).Long(STA_LONG, 0x7E05AC).Long(STA_LONG, 0x7E09C9).Long(STA_LONG, LastValid)
         .Long(LDA_LONG, 0x7E11F4).B(0xEB).Long(LDA_LONG, 0x7E11F2).B(0xA8)   // XBA / TAY: Y = y x 256 + x
         .Long(LDA_LONG, 0x7E05B2)                                           // the facing the party arrived with
         .Long(0x5C, 0x869EB7);                                              // JML
        entries = Enumerable.Range(0, 6).Select(k => baseSnes + k * 3).ToArray();
        return a.Done();
    }
}
