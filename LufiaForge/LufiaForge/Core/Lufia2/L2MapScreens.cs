using System.Text.RegularExpressions;
using LufiaForge.Core.Maps;

namespace LufiaForge.Core.Lufia2;

// lufia 2: a mini map in a corner of the world map (Start shows or hides it) and a full-screen map of the world
// (Select, on any tile the menu could open on) with the party blinking on it and the places' names.
// the code is tools/worldmap/l2worldmap.asm, hooked into the world map (US rom, bank $86):
// - $9ADB, the loop's X (menu) check on a tile centre: Select held there sets a flag and takes the menu's path, which
//   fades out, parks the ship and saves the party's tile ($11F2 / $11F4). $9B02, that path's JSL to the field menu,
//   shows the full map instead when the flag is set; the game then redraws the world map like after the menu
// - $CD61, the set-up with the screen off: the mini map's tiles go to vram $5000 (sprite table 1, which the world
//   map's objects never use: their 32 vram slots are all in table 0) and its colours to sprite palette 3 (no world
//   map object uses it) and its place in the colour buffer
// - $E1BC, every frame's sprites after the game clears them: sprites 123-127 (the dot, 4 of 32 x 32)
// the full map runs its own loop with the nmi off (mode 1, our tiles in vram, the party's marker as sprite 0) and
// leaves the screen off, the game puts everything back in its redraw.
// the pictures: a 32 KB region per world (WorldMapPictures), found through the 64 bytes after the code (Dir); the
// place names live in a block of their own, only lufia forge reads them. ram $7F:FEF0-FEF7
public static class L2MapScreens
{
    public const int RamFrom = 0x7FFEF0, RamTo = 0x7FFEF7;
    private const int DirSize = 0x40, RegionSize = 0x8000, MaxWorlds = 8, PlacesSize = 0x2000;
    private const int MiniTilesAt = 0x0000, MiniColoursAt = 0x1000, FullColoursAt = 0x1020, FullMapAt = 0x1040, FullTilesAt = 0x1800;
    private const string PlacesMagic = "LF2PL";

    // the world on the full map: 224 x 224 from x 16 (the code's marker sums use the same)
    public static readonly WorldMapPictures.Area FullArea = new(16, 0, 224);

    public enum Corner { BottomRight, BottomLeft, TopRight, TopLeft }

    private static HookPatch? _patch;
    private static HookPatch Patch => _patch ??= new(Sites, Code);

    private static int CodeAt(RomBuffer rom) => Patch.AppliedAt(rom, L2Rom.SnesToFile);
    public static bool IsInstalled(RomBuffer rom) => CodeAt(rom) >= 0;
    public static bool CanInstall(RomBuffer rom) => IsInstalled(rom) || Patch.IsOriginal(rom);
    private static int DirAt(RomBuffer rom) { int at = CodeAt(rom); return at < 0 ? -1 : at + Code.Bytes.Length; }

    // puts the code in (with lufia 2's places from the world map's entrances if it has none yet) and draws the pictures
    public static void Install(RomBuffer rom, Corner corner = Corner.BottomRight)
    {
        if (!IsInstalled(rom))
        {
            if (!Patch.IsOriginal(rom))
                throw new InvalidOperationException("This ROM's world map code isn't the US game's (another patch changed it), so the mini map can't be added.");
            int at = L2Rom.Allocate(rom, Code.Bytes.Length + DirSize);
            Patch.Write(rom, at, L2Rom.FileToSnes(at));
            rom.WriteBytes(at + Code.Bytes.Length, new byte[DirSize]);
        }
        SetCorner(rom, corner);
        if (PlacesAt(rom) < 0) WritePlaces(rom, DefaultPlaces(rom));
        Refresh(rom, force: true);
    }

    // takes the hooks out (the pictures stay, unused)
    public static void Remove(RomBuffer rom)
    {
        if (IsInstalled(rom)) Patch.Restore(rom);
    }

    // the mini map's corner

    public static Corner GetCorner(RomBuffer rom)
    {
        int dir = DirAt(rom);
        if (dir < 0) return Corner.BottomRight;
        int x = rom.ReadByte(dir + 1), y = rom.ReadByte(dir + 2);
        return (x < 128, y < 112) switch { (false, false) => Corner.BottomRight, (true, false) => Corner.BottomLeft, (false, true) => Corner.TopRight, _ => Corner.TopLeft };
    }

    public static void SetCorner(RomBuffer rom, Corner corner)
    {
        int dir = DirAt(rom);
        if (dir < 0) return;
        bool left = corner is Corner.BottomLeft or Corner.TopLeft, top = corner is Corner.TopLeft or Corner.TopRight;
        rom.WriteByte(dir + 1, (byte)(left ? 12 : 256 - 12 - WorldMapPictures.MiniSize));
        rom.WriteByte(dir + 2, (byte)(top ? 12 : 224 - 12 - WorldMapPictures.MiniSize));
    }

    // places (world n = 0 lufia 2's, else L2Worlds' n)

    // Town: shown with its name (else a small mark: caves, towers, shrines)
    public sealed record Place(int World, int X, int Y, string Name, bool Town = true);

    private static int PlacesAt(RomBuffer rom)
    {
        int dir = DirAt(rom);
        if (dir < 0) return -1;
        int snes = (int)rom.ReadUInt24Le(dir + 4);
        if (snes == 0) return -1;
        int at = L2Rom.SnesToFile(snes);
        return at + PlacesSize <= rom.Length && rom.ReadBytes(at, 5).SequenceEqual(System.Text.Encoding.ASCII.GetBytes(PlacesMagic)) ? at : -1;
    }

    public static List<Place> ReadPlaces(RomBuffer rom)
    {
        var list = new List<Place>();
        int at = PlacesAt(rom);
        if (at < 0) return list;
        int count = rom.ReadUInt16Le(at + 5), p = at + 8;
        for (int i = 0; i < count && p + 5 <= at + PlacesSize; i++)
        {
            int world = rom.ReadByte(p), x = rom.ReadByte(p + 1), y = rom.ReadByte(p + 2), flags = rom.ReadByte(p + 3), length = rom.ReadByte(p + 4);
            string name = new(rom.ReadBytes(p + 5, length).Select(b => (char)b).ToArray());
            list.Add(new Place(world, x, y, name, (flags & 1) != 0));
            p += 5 + length;
        }
        return list;
    }

    public static void WritePlaces(RomBuffer rom, IReadOnlyList<Place> places)
    {
        int dir = DirAt(rom);
        if (dir < 0) throw new InvalidOperationException("The mini map isn't in this ROM.");
        var bytes = new List<byte>(System.Text.Encoding.ASCII.GetBytes(PlacesMagic)) { (byte)places.Count, (byte)(places.Count >> 8), 0 };
        foreach (var p in places)
        {
            var name = p.Name.Where(c => c >= 0x20 && c < 0x7F).Take(40).Select(c => (byte)c).ToArray();
            bytes.AddRange(new[] { (byte)p.World, (byte)Math.Clamp(p.X, 0, 255), (byte)Math.Clamp(p.Y, 0, 255), (byte)(p.Town ? 1 : 0), (byte)name.Length });
            bytes.AddRange(name);
        }
        if (bytes.Count > PlacesSize) throw new InvalidOperationException("Too many place names (they take more than 8 KB).");
        int at = PlacesAt(rom);
        if (at < 0)
        {
            at = L2Rom.Allocate(rom, PlacesSize);
            int snes = L2Rom.FileToSnes(at);
            rom.WriteBytes(dir + 4, new[] { (byte)snes, (byte)(snes >> 8), (byte)(snes >> 16) });
        }
        var block = new byte[PlacesSize];
        bytes.CopyTo(block);
        if (!rom.ReadBytes(at, PlacesSize).SequenceEqual(block)) rom.WriteBytes(at, block);
    }

    // each world's entrances, one per place: the map's name without its floor (" B1", " 1F"), the same first word
    // close by counts once (a kingdom and its castle). towns are the ones whose names don't say cave, tower...
    public static List<Place> DefaultPlaces(RomBuffer rom)
    {
        var list = new List<Place>();
        var worlds = L2Worlds.Read(rom);
        int? hall = L2Worlds.Home(rom)?.Hall;
        for (int w = 0; w <= worlds.Count; w++)
        {
            int infoMap = w == 0 ? 0 : worlds[w - 1].InfoMap;
            foreach (var e in L2MapInfo.Read(rom, infoMap).Where(e => e.Kind == "Exit" && e.DestMap > 1 && e.DestMap < L2Maps.Count(rom)))
            {
                string name = Regex.Replace(L2Maps.Name(rom, e.DestMap).Trim(), @"\s+(B\d+|\d+F)$", "");
                if (name.Length == 0 || e.DestMap == hall || Regex.IsMatch(name, @"^id\d*$")) continue;
                int x = (e.X1 + e.X2) / 2, y = (e.Y1 + e.Y2) / 2;
                string first = name.Split(' ')[0];
                if (list.Any(p => p.World == w && (p.Name == name || p.Name.Split(' ')[0] == first) && Math.Abs(p.X - x) < 8 && Math.Abs(p.Y - y) < 8)) continue;
                list.Add(new Place(w, x, y, name, IsTown(name)));
            }
        }
        return list;
    }

    private static readonly string[] NotTowns =
    {
        "cave", "tower", "shrine", "mountain", "forest", "woods", "lighthouse", "dungeon", "lake", "tree", "ruins", "temple",
        "labyrinth", "mine", "volcano", "spire", "portal", "road", "well", "sewer", "gate", "lair", "pass", "path", "hole", "capsule",
    };

    // a name that doesn't say it's a cave, tower, shrine...
    public static bool IsTown(string name) => !NotTowns.Any(word => Regex.IsMatch(name, $@"\b{word}s?\b", RegexOptions.IgnoreCase));

    // the pictures

    // draws every world's pictures again when something they're made from changed (or with force). false = nothing
    // to do (not installed, or the same as before)
    public static bool Refresh(RomBuffer rom, bool force = false)
    {
        int dir = DirAt(rom);
        if (dir < 0) return false;
        var worlds = L2Worlds.Read(rom);
        int count = Math.Min(MaxWorlds, worlds.Count + 1);
        var places = ReadPlaces(rom);
        var inputs = new List<(L2WorldMap.Parts Parts, byte[] MapFile)>();
        for (int w = 0; w < count; w++)
        {
            var parts = L2Worlds.PartsOf(rom, w);
            inputs.Add((parts, L2Rom.ReadFile(rom, parts.MapFile)));
        }
        ulong hash = Hash(rom, inputs, places, worlds);
        if (!force && rom.ReadByte(dir) == count && rom.ReadUInt32Le(dir + 56) == (uint)hash && rom.ReadUInt32Le(dir + 60) == (uint)(hash >> 32)) return false;

        var tiles = L2Rom.ReadFile(rom, L2WorldMap.TileFile);
        var colours = L2WorldMap.Colours(rom, L2WorldMap.World);
        var smallCache = new Dictionary<int, (uint Colour, bool Water)>();
        for (int w = 0; w < count; w++)
        {
            var (parts, mapFile) = inputs[w];
            var (tileColours, water) = TileColours(rom, parts, mapFile, tiles, colours, smallCache);
            var pictures = WorldMapPictures.Make(tileColours, water, 256, 256,
                places.Where(p => p.World == w).Select(p => new WorldMapPictures.Place(p.X, p.Y, p.Name, p.Town)).ToList(), g => Glyph(rom, g), FullArea);
            var region = Region(pictures);
            int entry = dir + 8 + w * 6;
            int at = (int)rom.ReadUInt24Le(entry) is var snes && snes != 0 ? L2Rom.SnesToFile(snes) : -1;
            if (at < 0)
            {
                at = L2Rom.Allocate(rom, RegionSize);
                int s = L2Rom.FileToSnes(at);
                rom.WriteBytes(entry, new[] { (byte)s, (byte)(s >> 8), (byte)(s >> 16) });
            }
            if (!rom.ReadBytes(at, RegionSize).SequenceEqual(region)) rom.WriteBytes(at, region);
            int size = pictures.FullTiles.Length;
            rom.WriteBytes(entry + 3, new[] { (byte)size, (byte)(size >> 8) });
        }
        rom.WriteByte(dir, (byte)count);
        rom.WriteBytes(dir + 56, BitConverter.GetBytes(hash));
        return true;
    }

    // one world's pictures as they go in its region
    private static byte[] Region(WorldMapPictures.Result p)
    {
        if (FullTilesAt + p.FullTiles.Length > RegionSize) throw new InvalidOperationException("The full map has too many different tiles.");
        var region = new byte[RegionSize];
        WorldMapPictures.MiniSheet(p.MiniPixels).CopyTo(region, MiniTilesAt);
        for (int i = 0; i < 16; i++)
        {
            region[MiniColoursAt + i * 2] = (byte)p.MiniColours[i]; region[MiniColoursAt + i * 2 + 1] = (byte)(p.MiniColours[i] >> 8);
            region[FullColoursAt + i * 2] = (byte)p.FullColours[i]; region[FullColoursAt + i * 2 + 1] = (byte)(p.FullColours[i] >> 8);
        }
        for (int i = 0; i < 32 * 28; i++) { region[FullMapAt + i * 2] = (byte)p.FullMap[i]; region[FullMapAt + i * 2 + 1] = (byte)(p.FullMap[i] >> 8); }
        p.FullTiles.CopyTo(region, FullTilesAt);
        return region;
    }

    // the pictures of world n as the game will show them (for previews and tests)
    // (with places: those instead of the rom's, for the place editor's picture)
    public static WorldMapPictures.Result Pictures(RomBuffer rom, int world, IReadOnlyList<WorldMapPictures.Place>? places = null)
    {
        if (_tileCache is not { } cached || cached.Rom != rom || cached.Version != rom.Version || cached.World != world)
        {
            var parts = L2Worlds.PartsOf(rom, world);
            var tiles = L2Rom.ReadFile(rom, L2WorldMap.TileFile);
            var (c, w) = TileColours(rom, parts, L2Rom.ReadFile(rom, parts.MapFile), tiles, L2WorldMap.Colours(rom, L2WorldMap.World), new());
            _tileCache = (rom, rom.Version, world, c, w);
        }
        places ??= ReadPlaces(rom).Where(p => p.World == world).Select(p => new WorldMapPictures.Place(p.X, p.Y, p.Name, p.Town)).ToList();
        return WorldMapPictures.Make(_tileCache!.Value.Colours, _tileCache.Value.Water, 256, 256, places, g => Glyph(rom, g), FullArea);
    }

    private static (RomBuffer Rom, int Version, int World, uint[] Colours, bool[] Water)? _tileCache;

    // the map tile at a pixel of the full map, or null off the world
    public static (int X, int Y)? ToTile(int x, int y)
    {
        int tx = (x - FullArea.X) * 256 / FullArea.W, ty = (y - FullArea.Y) * 256 / FullArea.H;
        return x < FullArea.X || y < FullArea.Y || tx > 255 || ty > 255 ? null : (tx, ty);
    }

    // the worlds' names, lufia 2's first
    public static List<string> WorldNames(RomBuffer rom) =>
        new[] { "Lufia II's world" }.Concat(L2Worlds.Read(rom).Select(w => w.Name)).Take(MaxWorlds).ToList();

    // a colour per map tile (16 x 16, a small block: the average of its pixels) and whether it's water
    private static (uint[] Colours, bool[] Water) TileColours(RomBuffer rom, L2WorldMap.Parts parts, byte[] mapFile, byte[] tiles, uint[] pal,
        Dictionary<int, (uint Colour, bool Water)> cache)
    {
        var cells = L2WorldMap.Cells(mapFile);
        var colours = new uint[256 * 256];
        var water = new bool[256 * 256];
        for (int by = 0; by < 128; by++)
            for (int bx = 0; bx < 128; bx++)
            {
                int big = cells[by * 128 + bx];
                for (int q = 0; q < 4; q++)
                {
                    int small = rom.ReadUInt16Le(parts.BigBlocks + big * 8 + q * 2);
                    if (!cache.TryGetValue(small, out var c)) cache[small] = c = SmallColour(rom, parts, tiles, pal, small);
                    int i = (by * 2 + (q >> 1)) * 256 + bx * 2 + (q & 1);
                    colours[i] = c.Colour;
                    water[i] = c.Water;
                }
            }
        return (colours, water);
    }

    private static (uint, bool) SmallColour(RomBuffer rom, L2WorldMap.Parts parts, byte[] tiles, uint[] pal, int small)
    {
        long r = 0, g = 0, b = 0;
        int n = 0;
        for (int t = 0; t < 4; t++)
        {
            int tile = rom.ReadByte(parts.SmallBlocks + small * 5 + t);
            for (int k = 0; k < 64; k++)
            {
                int at = tile * 64 + k;
                if (at >= tiles.Length) continue;
                uint c = pal[((tiles[at] >> 4) & 7) * 16 + (tiles[at] & 15)];
                r += c >> 16 & 0xFF; g += c >> 8 & 0xFF; b += c & 0xFF; n++;
            }
        }
        n = Math.Max(1, n);
        bool isWater = L2WorldMap.Terrain(rom, small) == 0x30;
        return (0xFF000000u | (uint)(r / n) << 16 | (uint)(g / n) << 8 | (uint)(b / n), isWater);
    }

    // a letter of the menu font ($9F:8500, 2bpp 8 x 8, the letter's code = its tile)
    private static bool[,]? Glyph(RomBuffer rom, char c)
    {
        byte? code = L2Charset.ToByte(rom, c);
        if (code == null || code < 0x20 || code >= 0x80) return null;
        int at = L2Gfx.MenuFont + code.Value * 16;
        var g = new bool[8, 8];
        for (int y = 0; y < 8; y++)
        {
            int p0 = rom.ReadByte(at + y * 2), p1 = rom.ReadByte(at + y * 2 + 1);
            for (int x = 0; x < 8; x++) g[y, x] = ((p0 | p1) >> (7 - x) & 1) != 0;
        }
        return g;
    }

    private static ulong Hash(RomBuffer rom, List<(L2WorldMap.Parts Parts, byte[] MapFile)> inputs, List<Place> places, List<L2Worlds.World> worlds)
    {
        ulong h = 14695981039346656037UL;
        void Add(byte[] bytes) { foreach (var b in bytes) { h ^= b; h *= 1099511628211UL; } }
        Add(BitConverter.GetBytes(3));   // the drawing's version
        for (int w = 0; w < inputs.Count; w++)
        {
            Add(inputs[w].MapFile);
            int blocks = w == 0 ? 0x1000 : worlds[w - 1].BlockCount;
            Add(rom.ReadBytes(inputs[w].Parts.BigBlocks, Math.Min(blocks * 8, rom.Length - inputs[w].Parts.BigBlocks)));
        }
        Add(rom.ReadBytes(L2WorldMap.SmallBlocks, 0x1000 * 5));
        Add(rom.ReadBytes(L2WorldMap.Palettes, 0x100));
        Add(rom.ReadBytes(L2Gfx.MenuFont + 0x200, 0x600));
        foreach (var p in places) Add(System.Text.Encoding.UTF8.GetBytes($"{p.World},{p.X},{p.Y},{p.Town},{p.Name};"));
        Add(L2Rom.ReadFile(rom, L2WorldMap.TileFile));
        return h;
    }

    // generated by tools/limits/gen_cs.py from tools/worldmap/l2worldmap.asm
    private static readonly HookPatch.Site[] Sites =
    {
        new(0x31ADB, "A5 46 89 40", "22 00 00 00", 1),   // $86:9ADB
        new(0x31B02, "22 4E 9A 82", "22 2E 00 00", 1),   // $86:9B02
        new(0x34D61, "A9 81 8D 00 42", "22 74 00 00 EA", 1),   // $86:CD61
        new(0x361BC, "20 40 E6 C2 20", "22 25 01 00 EA", 1),   // $86:E1BC
    };
    private static readonly HookPatch.Block Code = new("A9 00 8F F0 FE 7F AF 47 00 7E 29 20 F0 19 AF E1 09 7E F0 06 AF E0 09 7E D0 0D 22 3C 00 00 B0 07 A9 01 8F F0 FE 7F 6B AF 46 00 7E 89 40 6B AF F0 FE 7F F0 04 5C 36 02 00 5C 4E 9A 82 AF EA 09 7E D0 18 AF AD 07 7E CF 65 04 00 90 02 A9 00 CF 65 04 00 B0 06 8F F3 FE 7F 18 6B 38 6B AF F3 FE 7F 0A 8F F7 FE 7F 0A 18 6F F7 FE 7F C2 20 29 FF 00 AA E2 20 6B 22 3C 00 00 90 07 A9 81 8F 00 42 00 6B 22 5C 00 00 A9 80 8F 15 21 00 C2 20 A9 00 50 8F 16 21 00 BF 6D 04 00 8F 72 43 00 A9 00 10 8F 75 43 00 E2 20 BF 6F 04 00 8F 74 43 00 A9 01 8F 70 43 00 A9 18 8F 71 43 00 A9 80 8F 0B 42 00 A9 B0 8F 21 21 00 C2 20 BF 6D 04 00 18 69 00 10 8F 72 43 00 A9 20 00 8F 75 43 00 E2 20 A9 00 8F 70 43 00 A9 22 8F 71 43 00 A9 80 8F 0B 42 00 C2 20 A9 80 04 8F 81 21 00 BF 6D 04 00 18 69 00 10 8F 72 43 00 A9 20 00 8F 75 43 00 E2 20 A9 00 8F 83 21 00 A9 80 8F 71 43 00 A9 80 8F 0B 42 00 A9 81 8F 00 42 00 6B C2 20 A9 00 00 A2 3E 00 9F E5 12 7E CA CA 10 F8 E2 20 22 3E 01 00 C2 20 6B AF 47 00 7E 29 10 8F F7 FE 7F AF F2 FE 7F 49 FF 2F F7 FE 7F F0 12 AF F1 FE 7F C9 A5 F0 04 A9 A5 80 02 A9 00 8F F1 FE 7F AF F7 FE 7F 8F F2 FE 7F AF F1 FE 7F C9 A5 F0 0C AF DE 11 7E 30 06 22 3C 00 00 90 01 6B AF 66 04 00 8F F0 02 7E 8F F8 02 7E 18 69 20 8F F4 02 7E 8F FC 02 7E AF 67 04 00 8F F1 02 7E 8F F5 02 7E 18 69 20 8F F9 02 7E 8F FD 02 7E A9 00 8F F2 02 7E A9 04 8F F6 02 7E A9 40 8F FA 02 7E A9 44 8F FE 02 7E A9 37 8F F3 02 7E 8F F7 02 7E 8F FB 02 7E 8F FF 02 7E A9 AA 8F 1F 03 7E AF 40 00 7E 29 18 C9 18 F0 4A C2 20 AF E8 11 7E 4A 4A 4A 4A 4A 4A E2 20 18 6F 66 04 00 38 E9 07 8F EC 02 7E C2 20 AF EA 11 7E 4A 4A 4A 4A 4A 4A E2 20 18 6F 67 04 00 38 E9 08 8F ED 02 7E A9 08 8F EE 02 7E A9 37 8F EF 02 7E AF 1E 03 7E 29 3F 8F 1E 03 7E 6B A9 00 8F F0 FE 7F 22 3C 00 00 90 01 6B 22 5C 00 00 08 8B A9 80 48 AB 9C 00 42 A9 80 8D 00 21 9C 0C 42 A9 01 8D 05 21 A9 38 8D 07 21 9C 0B 21 9C 0D 21 9C 0D 21 A9 FF 8D 0E 21 A9 03 8D 0E 21 A9 11 8D 2C 21 9C 2D 21 9C 30 21 9C 31 21 A9 03 8D 01 21 A9 80 8D 15 21 C2 20 9C 16 21 BF 6D 04 00 18 69 00 18 8D 72 43 BF 70 04 00 8D 75 43 E2 20 BF 6F 04 00 8D 74 43 A9 01 8D 70 43 A9 18 8D 71 43 A9 80 8D 0B 42 C2 20 A9 00 38 8D 16 21 BF 6D 04 00 18 69 40 10 8D 72 43 A9 00 07 8D 75 43 E2 20 A9 80 8D 0B 42 9C 21 21 C2 20 BF 6D 04 00 18 69 20 10 8D 72 43 A9 20 00 8D 75 43 E2 20 9C 70 43 A9 22 8D 71 43 A9 80 8D 0B 42 DA C2 20 A9 00 60 8D 16 21 A2 00 00 BF 3D 04 00 8D 18 21 E8 E8 E0 20 00 D0 F2 E2 20 A9 80 8D 21 21 A2 00 00 BF 5D 04 00 8D 22 21 E8 E0 08 00 D0 F3 9C 02 21 9C 03 21 A2 80 00 A9 00 8D 04 21 A9 F0 8D 04 21 A9 00 8D 04 21 8D 04 21 CA D0 EB A2 20 00 9C 04 21 CA D0 FA FA AF F2 11 7E 22 F4 03 00 18 69 0C 8F F5 FE 7F AF F4 11 7E 22 F4 03 00 38 E9 05 8F F6 FE 7F 22 03 04 00 A9 01 8D 00 42 A9 00 8F F4 FE 7F A9 01 22 22 04 00 8D 00 21 1A C9 10 D0 F4 22 22 04 00 22 2F 04 00 D0 F6 22 22 04 00 AF F4 FE 7F 1A 8F F4 FE 7F 29 10 D0 06 22 03 04 00 80 10 9C 02 21 9C 03 21 A9 00 8D 04 21 A9 F0 8D 04 21 22 2F 04 00 F0 D3 A9 0F 22 22 04 00 8D 00 21 3A 10 F6 A9 80 8D 00 21 22 22 04 00 22 2F 04 00 D0 F6 A9 62 8D 01 21 A9 81 8D 00 42 AB 28 6B 8F F7 FE 7F 4A 4A 4A 49 FF 38 6F F7 FE 7F 6B 9C 02 21 9C 03 21 AF F5 FE 7F 8D 04 21 AF F6 FE 7F 8D 04 21 A9 00 8D 04 21 A9 30 8D 04 21 6B 48 AD 12 42 30 FB AD 12 42 10 FB 68 6B AD 12 42 29 01 D0 F9 AD 18 42 0D 19 42 6B 00 00 3C 00 42 3C 5A 3C 5A 3C 42 3C 3C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 FF 7F 1F 00", 27, 53, 71, 79, 117, 130, 149, 166, 200, 248, 312, 381, 388, 411, 507, 533, 573, 580, 659, 670, 679, 709, 738, 782, 806, 863, 878, 889, 906, 918, 922, 928, 945, 967, 975, 990, 994);
}
