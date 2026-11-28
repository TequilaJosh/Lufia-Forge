namespace LufiaForge.Core.Maps;

// lufia 1: a mini map in a corner of the world map (Start shows or hides it) and a full-screen map of the world
// (Select, while the party can walk) with the party blinking on it and the towns' names. the code is
// tools/worldmap/l1worldmap.asm (US rom):
// - $81:A3D3, the end of the field's sprite builder: the mini map's 20 sprites (16 x 16) and the party's dot go in
//   sprites 107-127 (the game fills from sprite 0, with bottom halves 64 on)
// - $80:8249, the nmi right after it sends the sprites: one tile row of the mini map a frame to sprite table 1 (vram
//   $5000) and then its colours (sprite palette 3, unused on the field, also into the game's copy at $7E:033F).
//   the menu and battles fill table 1 and never put it back, so whenever the field's sprites stopped for 4 frames it
//   all goes up again, and the mini map waits till it has
// - $81:823E, the field loop's menu check (B), which only runs while the party can walk: Select there shows the full
//   map with the nmi off. bg 1 shows it (map at vram $3800, tiles at $6000, both unused on the field; bg 3's map at
//   $6000 is empty while walking and is cleared again after), the field's registers come back from the boot's
//   values ($80:8190) and the game's copies ($7E:033B-033E). that check is also lufia forge's menu button setting
//   (MenuButtonPatch): while the mini map is in, the button lives in the code's settings (+3 / +7), the full map
//   isn't offered when the menu opens with Select, nor the Start toggle when it opens with Start
// the pictures: one 32 KB region (WorldMapPictures, the world at 3/4 size from 8, 16 on the full map), found through
// the 16 bytes after the code; place names in a block of their own (only lufia forge reads them). ram $7E:1B00-1B0F
public static class L1MapScreens
{
    public const int CodeSpaceId = 43, RegionSpaceId = 44, PlacesSpaceId = 45;
    public const int RamFrom = 0x7E1B00, RamTo = 0x7E1B0F;
    public const int MiniW = 80, MiniH = 64, MaxTiles = 512;
    private const int DirSize = 0x10, RegionSize = 0x8000, PlacesSize = 0x1000;
    private const int MiniTilesAt = 0x0000, MiniColoursAt = 0x1000, FullColoursAt = 0x1020, FullMapAt = 0x1040, FullTilesAt = 0x1800;
    private const string PlacesMagic = "LF1PL";

    // the world (320 x 256 blocks) on the full map: 240 x 192 from 8, 16 (the code's marker sums use the same)
    public static readonly WorldMapPictures.Area FullArea = new(8, 16, 240, 192);

    public enum Corner { BottomRight, BottomLeft, TopRight, TopLeft }

    private static int FileOffset(int snes) => (snes >> 16 & 0x7F) * 0x8000 + (snes & 0x7FFF);
    private static int SnesAddress(int file) => (file / 0x8000 | 0x80) << 16 | (file % 0x8000 | 0x8000);

    private static HookPatch? _patch;
    private static HookPatch Patch => _patch ??= new(Sites, Code);

    // the three places: the sprite builder's end and vblank are shared hook points (HookHub: the emote bubble and the
    // cave's floor counter use them too), the menu check is ours alone (the menu button setting goes through us)
    private static HookPatch.Site SpritesSite => Sites[0];
    private static HookPatch.Site VBlankSite => Sites[1];
    private static HookPatch.Site MenuSite => Sites[2];

    // the code is found through the menu check's hook (the only place that's always ours)
    private static int CodeAt(RomBuffer rom)
    {
        if (rom.IsLufia2 || MenuSite.At + 4 > rom.Length || rom.ReadByte(MenuSite.At) != 0x22) return -1;
        int block = FileOffset((int)rom.ReadUInt24Le(MenuSite.At + 1)) - HookPatch.OffsetOf(MenuSite);
        return Patch.CodeMatches(rom, block) ? block : -1;
    }
    public static bool IsInstalled(RomBuffer rom) => CodeAt(rom) >= 0;
    public static bool CanInstall(RomBuffer rom) =>
        IsInstalled(rom) || (!rom.IsLufia2 && WithGameMenuButton(rom, r => r.ReadBytes(MenuSite.At, 4).AsSpan().SequenceEqual(MenuSite.Original)));

    // the corner map is in (both its routines on their hook points). without it Select still opens the full map
    public static bool HasCornerMap(RomBuffer rom)
    {
        int code = CodeAt(rom);
        if (code < 0) return false;
        int snes = SnesAddress(code);
        return HookHub.Has(rom, HookHub.SpritesBuilt, snes + HookPatch.OffsetOf(SpritesSite)) && HookHub.Has(rom, HookHub.VBlank, snes + HookPatch.OffsetOf(VBlankSite));
    }

    // the corner map can go in: no other hack's code holds the two hook points it needs
    public static bool CornerMapPossible(RomBuffer rom) => HookHub.CanAttach(rom, HookHub.SpritesBuilt) && HookHub.CanAttach(rom, HookHub.VBlank);

    // puts the corner map's routines on the shared hook points when they're free of other hacks' code (both or none).
    // true when the corner map is in afterwards
    public static bool AttachCorner(RomBuffer rom)
    {
        int code = CodeAt(rom);
        if (code < 0) return false;
        if (HasCornerMap(rom)) return true;
        if (!CornerMapPossible(rom)) return false;
        int snes = SnesAddress(code);
        HookHub.Attach(rom, HookHub.SpritesBuilt, snes + HookPatch.OffsetOf(SpritesSite));
        HookHub.Attach(rom, HookHub.VBlank, snes + HookPatch.OffsetOf(VBlankSite));
        rom.FixChecksum();
        return true;
    }

    // check with the menu check at $01:823E as the game has it (B), whatever button the menu button setting picked
    private static T WithGameMenuButton<T>(RomBuffer rom, Func<RomBuffer, T> check)
    {
        int button = MenuButtonPatch.Current(rom);
        if (button <= 0) return check(rom);
        var copy = new RomBuffer(rom.ToArray(), "menu.sfc");
        MenuButtonPatch.Set(copy, 0);
        return check(copy);
    }

    // the menu's button while the mini map is in: (byte $30 or $31, bit), else null
    public static (byte Reg, byte Mask)? MenuButton(RomBuffer rom)
    {
        int dir = DirAt(rom);
        return dir < 0 ? null : ((byte)(0x30 + rom.ReadByte(dir + 3)), rom.ReadByte(dir + 7));
    }

    // sets it (the press byte the game's TRB after the hook clears goes with it)
    public static void SetMenuButton(RomBuffer rom, byte reg, byte mask)
    {
        int dir = DirAt(rom);
        if (dir < 0) return;
        rom.WriteByte(dir + 3, (byte)(reg - 0x30));
        rom.WriteByte(dir + 7, mask);
        rom.WriteByte(MenuButtonPatch.Site + 7, (byte)(reg + 4));
    }
    private static int DirAt(RomBuffer rom) { int at = CodeAt(rom); return at < 0 ? -1 : at + Code.Bytes.Length; }

    public static void Install(RomBuffer rom, Corner corner = Corner.BottomRight)
    {
        if (!IsInstalled(rom))
        {
            // the menu button setting changes the check we hook: put the game's B back first, the button goes in our settings
            int button = MenuButtonPatch.Current(rom);
            if (button > 0) MenuButtonPatch.Set(rom, 0);
            if (!rom.ReadBytes(MenuSite.At, 4).AsSpan().SequenceEqual(MenuSite.Original))
            {
                if (button > 0) MenuButtonPatch.Set(rom, button);
                throw new InvalidOperationException("The field's menu check ($01:823E) isn't the US game's (another patch changed it), so the world maps can't be added.");
            }
            if (rom.Length < MapWriter.ExpandedSize) rom.Expand(MapWriter.ExpandedSize);
            var space = ExpansionSpace.Load(rom);
            int at = space.AllocateInOneBank(Code.Bytes.Length + DirSize, ExpansionSpace.Kind.Patch, CodeSpaceId);
            space.Save();
            Patch.WriteCode(rom, at, SnesAddress(at));
            Patch.WriteSite(rom, MenuSite, SnesAddress(at));
            rom.WriteBytes(at + Code.Bytes.Length, new byte[DirSize]);
            var (_, reg, mask) = MenuButtonPatch.Buttons[Math.Max(0, button)];
            SetMenuButton(rom, reg, mask);
        }
        // the corner map when its hook points are free of other hacks' code, else the full map on Select alone
        AttachCorner(rom);
        SetCorner(rom, corner);
        if (PlacesAt(rom) < 0) WritePlaces(rom, DefaultPlaces(rom));
        Refresh(rom, force: true);
        rom.FixChecksum();
    }

    // takes the hooks out and frees the code, the pictures and the names
    public static void Remove(RomBuffer rom)
    {
        int code = CodeAt(rom);
        if (code < 0) return;
        int dir = code + Code.Bytes.Length;
        int region = (int)rom.ReadUInt24Le(dir + 8), places = (int)rom.ReadUInt24Le(dir + 4);
        int button = MenuButtonPatch.Current(rom);
        HookHub.DetachRange(rom, HookHub.SpritesBuilt, code, code + Code.Bytes.Length);
        HookHub.DetachRange(rom, HookHub.VBlank, code, code + Code.Bytes.Length);
        rom.WriteBytes(MenuSite.At, MenuSite.Original);
        rom.WriteByte(MenuButtonPatch.Site + 7, 0x35);
        if (button > 0) MenuButtonPatch.Set(rom, button);
        var space = ExpansionSpace.Load(rom);
        space.Free(code);
        if (region != 0) space.Free(FileOffset(region));
        if (places != 0) space.Free(FileOffset(places));
        space.Save();
        rom.FixChecksum();
    }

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
        rom.WriteByte(dir + 1, (byte)(left ? 12 : 256 - 12 - MiniW));
        rom.WriteByte(dir + 2, (byte)(top ? 12 : 224 - 12 - MiniH));
    }

    // places (tiles of the 320 x 256 world). Town: shown with its name

    public sealed record Place(int X, int Y, string Name, bool Town = true);

    private static int PlacesAt(RomBuffer rom)
    {
        int dir = DirAt(rom);
        if (dir < 0) return -1;
        int snes = (int)rom.ReadUInt24Le(dir + 4);
        if (snes == 0) return -1;
        int at = FileOffset(snes);
        return at + PlacesSize <= rom.Length && rom.ReadBytes(at, 5).SequenceEqual(System.Text.Encoding.ASCII.GetBytes(PlacesMagic)) ? at : -1;
    }

    public static List<Place> ReadPlaces(RomBuffer rom)
    {
        var list = new List<Place>();
        int at = PlacesAt(rom);
        if (at < 0) return list;
        int count = rom.ReadUInt16Le(at + 5), p = at + 8;
        for (int i = 0; i < count && p + 6 <= at + PlacesSize; i++)
        {
            int x = rom.ReadUInt16Le(p), y = rom.ReadUInt16Le(p + 2), flags = rom.ReadByte(p + 4), length = rom.ReadByte(p + 5);
            list.Add(new Place(x, y, new string(rom.ReadBytes(p + 6, length).Select(b => (char)b).ToArray()), (flags & 1) != 0));
            p += 6 + length;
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
            int x = Math.Clamp(p.X, 0, 319), y = Math.Clamp(p.Y, 0, 255);
            bytes.AddRange(new[] { (byte)x, (byte)(x >> 8), (byte)y, (byte)(y >> 8), (byte)(p.Town ? 1 : 0), (byte)name.Length });
            bytes.AddRange(name);
        }
        if (bytes.Count > PlacesSize) throw new InvalidOperationException("Too many place names (they take more than 4 KB).");
        int at = PlacesAt(rom);
        if (at < 0)
        {
            var space = ExpansionSpace.Load(rom);
            at = space.AllocateInOneBank(PlacesSize, ExpansionSpace.Kind.Patch, PlacesSpaceId);
            space.Save();
            int snes = SnesAddress(at);
            rom.WriteBytes(dir + 4, new[] { (byte)snes, (byte)(snes >> 8), (byte)(snes >> 16) });
        }
        var block = new byte[PlacesSize];
        bytes.CopyTo(block);
        if (!rom.ReadBytes(at, PlacesSize).SequenceEqual(block)) rom.WriteBytes(at, block);
    }

    // the world map's exits, one per place (the map they lead to, by its name in the map list); towns are the maps the
    // game counts as towns (its town table $E93E)
    public static List<Place> DefaultPlaces(RomBuffer rom)
    {
        var list = new List<Place>();
        var names = MapCatalog.ScanNamed(rom).ToDictionary(m => m.MapId, m => m.Name);
        foreach (var e in LufiaMap.ReadExits(rom, LufiaMap.WorldMap).Where(e => !e.IsUnused && e.DestMap > 1))
        {
            string name = System.Text.RegularExpressions.Regex.Replace(names.GetValueOrDefault(e.DestMap, "").Trim(), @"\s*\(\d+\)$", "");
            if (name.Length == 0) continue;
            int x = (e.X1 + Math.Max(e.X1, e.X2 - 1)) / 2, y = (e.Y1 + Math.Max(e.Y1, e.Y2 - 1)) / 2;
            if (list.Any(p => p.Name == name && Math.Abs(p.X - x) < 20 && Math.Abs(p.Y - y) < 20)) continue;
            int code = rom.ReadByte(MapNames.TownTable + e.DestMap);
            bool town = code is >= 1 and < 0x80 && Lufia1Constants.TownNames.ContainsKey((byte)code);
            list.Add(new Place(x, y, name, town));
        }
        return list;
    }

    // the pictures

    public static bool Refresh(RomBuffer rom, bool force = false)
    {
        int dir = DirAt(rom);
        if (dir < 0) return false;
        var map = LufiaMap.Load(rom, LufiaMap.WorldMap);
        var places = ReadPlaces(rom);
        ulong hash = Hash(rom, map, places);
        if (!force && rom.ReadByte(dir) == 1 && rom.ReadUInt24Le(dir + 13) == ((uint)hash & 0xFFFFFF)) return false;
        var pictures = Pictures(rom, map, places.Select(p => new WorldMapPictures.Place(p.X, p.Y, p.Name, p.Town)).ToList());
        var region = Region(pictures);
        int at = (int)rom.ReadUInt24Le(dir + 8) is var snes && snes != 0 ? FileOffset(snes) : -1;
        if (at < 0)
        {
            var space = ExpansionSpace.Load(rom);
            at = space.AllocateInOneBank(RegionSize, ExpansionSpace.Kind.Patch, RegionSpaceId);
            space.Save();
            int s = SnesAddress(at);
            rom.WriteBytes(dir + 8, new[] { (byte)s, (byte)(s >> 8), (byte)(s >> 16) });
        }
        if (!rom.ReadBytes(at, RegionSize).SequenceEqual(region)) rom.WriteBytes(at, region);
        int size = pictures.FullTiles.Length;
        rom.WriteBytes(dir + 11, new[] { (byte)size, (byte)(size >> 8) });
        rom.WriteByte(dir, 1);
        rom.WriteBytes(dir + 13, new[] { (byte)hash, (byte)(hash >> 8), (byte)(hash >> 16) });   // a check of what they were drawn from
        return true;
    }

    private static byte[] Region(WorldMapPictures.Result p)
    {
        if (FullTilesAt + p.FullTiles.Length > RegionSize) throw new InvalidOperationException("The full map has too many different tiles.");
        var region = new byte[RegionSize];
        WorldMapPictures.MiniSheet(p.MiniPixels, p.MiniW, p.MiniH).CopyTo(region, MiniTilesAt);
        for (int i = 0; i < 16; i++)
        {
            region[MiniColoursAt + i * 2] = (byte)p.MiniColours[i]; region[MiniColoursAt + i * 2 + 1] = (byte)(p.MiniColours[i] >> 8);
            region[FullColoursAt + i * 2] = (byte)p.FullColours[i]; region[FullColoursAt + i * 2 + 1] = (byte)(p.FullColours[i] >> 8);
        }
        for (int i = 0; i < 32 * 28; i++) { region[FullMapAt + i * 2] = (byte)p.FullMap[i]; region[FullMapAt + i * 2 + 1] = (byte)(p.FullMap[i] >> 8); }
        p.FullTiles.CopyTo(region, FullTilesAt);
        return region;
    }

    // the pictures as the game will show them (with places: those instead of the rom's)
    public static WorldMapPictures.Result Pictures(RomBuffer rom, IReadOnlyList<WorldMapPictures.Place>? places = null) =>
        Pictures(rom, LufiaMap.Load(rom, LufiaMap.WorldMap),
            places ?? ReadPlaces(rom).Select(p => new WorldMapPictures.Place(p.X, p.Y, p.Name, p.Town)).ToList());

    private static (RomBuffer Rom, int Version, uint[] Colours, bool[] Water)? _cache;

    private static WorldMapPictures.Result Pictures(RomBuffer rom, LufiaMap map, IReadOnlyList<WorldMapPictures.Place> places)
    {
        if (_cache is not { } c || c.Rom != rom || c.Version != rom.Version)
        {
            var tileset = MapTileset.ForMap(rom, map);
            var blockColour = new Dictionary<int, (uint, bool)>();
            var colours = new uint[map.Width * map.Height];
            var water = new bool[colours.Length];
            for (int i = 0; i < colours.Length; i++)
            {
                int block = map.Layer[i] & 0x3FF;
                if (!blockColour.TryGetValue(block, out var bc))
                {
                    var px = tileset.MetatilePixels(block);
                    long r = 0, g = 0, b = 0;
                    int blue = 0;
                    foreach (uint p in px)
                    {
                        int pr = (int)(p >> 16 & 0xFF), pg = (int)(p >> 8 & 0xFF), pb = (int)(p & 0xFF);
                        r += pr; g += pg; b += pb;
                        if (pb > pr + 60 && pb > pg + 30) blue++;
                    }
                    bc = (0xFF000000u | (uint)(r / px.Length) << 16 | (uint)(g / px.Length) << 8 | (uint)(b / px.Length), blue * 2 > px.Length);
                    blockColour[block] = bc;
                }
                colours[i] = bc.Item1;
                water[i] = bc.Item2;
            }
            _cache = (rom, rom.Version, colours, water);
        }
        return WorldMapPictures.Make(_cache.Value.Colours, _cache.Value.Water, map.Width, map.Height, places, g => Glyph(rom, g), FullArea,
            MiniW, MiniH, MaxTiles);
    }

    // the map tile at a pixel of the full map, or null off the world
    public static (int X, int Y)? ToTile(int x, int y)
    {
        int tx = (x - FullArea.X) * 320 / FullArea.W, ty = (y - FullArea.Y) * 256 / FullArea.H;
        return x < FullArea.X || y < FullArea.Y || tx > 319 || ty > 255 ? null : (tx, ty);
    }

    // a letter of the small font (2bpp 8 x 8 at 0x10000, the letter's code = its tile)
    private static bool[,]? Glyph(RomBuffer rom, char c)
    {
        if (c < 0x20 || c >= 0x80) return null;
        int at = FontPatch.Lufia1Small + c * 16;
        var g = new bool[8, 8];
        for (int y = 0; y < 8; y++)
        {
            int p0 = rom.ReadByte(at + y * 2), p1 = rom.ReadByte(at + y * 2 + 1);
            for (int x = 0; x < 8; x++) g[y, x] = ((p0 | p1) >> (7 - x) & 1) != 0;
        }
        return g;
    }

    private static ulong Hash(RomBuffer rom, LufiaMap map, List<Place> places)
    {
        ulong h = 14695981039346656037UL;
        void Add(byte[] bytes) { foreach (var b in bytes) { h ^= b; h *= 1099511628211UL; } }
        Add(BitConverter.GetBytes(1));
        foreach (var v in map.Layer) { h ^= v; h *= 1099511628211UL; }
        Add(map.WorldBlocks);
        var tileset = MapTileset.ForMap(rom, map);
        Add(tileset.Tiles);
        foreach (var v in tileset.Palette555) { h ^= v; h *= 1099511628211UL; }
        Add(rom.ReadBytes(FontPatch.Lufia1Small + 0x200, 0x600));
        foreach (var p in places) Add(System.Text.Encoding.UTF8.GetBytes($"{p.X},{p.Y},{p.Town},{p.Name};"));
        return h;
    }

    // generated by tools/limits/gen_cs.py from tools/worldmap/l1worldmap.asm
    private static readonly HookPatch.Site[] Sites =
    {
        new(0x0A3D3, "A9 FF 85 3E", "22 00 00 00", 1),   // $81:A3D3
        new(0x00249, "64 3E A5 A3", "22 4F 01 00", 1),   // $80:8249
        new(0x0823E, "A5 31 29 80", "22 45 02 00", 1),   // $81:823E
    };
    private static readonly HookPatch.Block Code = new("A9 01 8F 0F 1B 7E AF 31 00 7E 29 10 8F 08 1B 7E AF 4A 05 00 C9 10 D0 0C AF 46 05 00 F0 06 A9 00 8F 08 1B 7E AF 01 1B 7E 49 FF 2F 08 1B 7E F0 12 AF 00 1B 7E C9 A5 F0 04 A9 A5 80 02 A9 00 8F 00 1B 7E AF 08 1B 7E 8F 01 1B 7E A9 00 8F 02 1B 7E AF 15 0D 7E C9 01 D0 20 AF 43 05 00 F0 1A A9 01 8F 02 1B 7E AF 00 1B 7E C9 A5 F0 0C AF 03 1B 7E C9 09 90 04 22 7D 00 00 A9 FF 85 3E 6B DA A2 BA 02 A9 00 8F 0A 1B 7E A9 00 8F 08 1B 7E AF 08 1B 7E 0A 0A 0A 0A 18 6F 44 05 00 9F 00 00 7E AF 0A 1B 7E 0A 0A 0A 0A 18 6F 45 05 00 9F 01 00 7E AF 0A 1B 7E 0A 0A 0A 0A 0A 18 6F 08 1B 7E 6F 08 1B 7E 9F 02 00 7E A9 37 9F 03 00 7E E8 E8 E8 E8 AF 08 1B 7E 1A 8F 08 1B 7E C9 05 D0 B1 AF 0A 1B 7E 1A 8F 0A 1B 7E C9 04 D0 9E A9 AA 8F 25 03 7E 8F 26 03 7E 8F 27 03 7E 8F 28 03 7E 8F 29 03 7E FA AF 38 00 7E 29 18 C9 18 F0 44 C2 20 AF FF 07 7E 4A 4A E2 20 18 6F 44 05 00 38 E9 07 8F B6 02 7E C2 20 AF 02 08 7E 4A 4A E2 20 18 6F 45 05 00 38 E9 08 8F B7 02 7E A9 0A 8F B8 02 7E A9 37 8F B9 02 7E AF 24 03 7E 29 3F 09 80 8F 24 03 7E 6B AF 0F 1B 7E D0 19 AF 04 1B 7E C9 04 B0 08 1A 8F 04 1B 7E 82 DB 00 A9 00 8F 03 1B 7E 82 D2 00 A9 00 8F 0F 1B 7E 8F 04 1B 7E AF 02 1B 7E F0 E7 AF 03 1B 7E C9 09 90 03 82 B7 00 C9 08 F0 37 C2 20 29 FF 00 EB 8F 08 1B 7E 18 69 00 50 8D 16 21 AF 08 1B 7E 0A 18 6F 4B 05 00 8D 72 43 A9 00 02 8D 75 43 E2 20 A9 80 8D 15 21 A9 01 8D 70 43 A9 18 8D 71 43 80 24 A9 B0 8D 21 21 C2 20 AF 4B 05 00 18 69 00 10 8D 72 43 A9 20 00 8D 75 43 E2 20 A9 00 8D 70 43 A9 22 8D 71 43 AF 4D 05 00 8D 74 43 A9 80 8D 0B 42 A9 00 8D 70 43 A9 04 8D 71 43 A9 7E 8D 74 43 AF 03 1B 7E C9 08 D0 2C 5A 0B F4 00 1B 2B C2 20 AF 4B 05 00 18 69 00 10 85 0C E2 20 AF 4D 05 00 85 0E C2 20 A0 1E 00 B7 0C 99 9F 04 88 88 10 F7 E2 20 2B 7A AF 03 1B 7E 1A 8F 03 1B 7E 64 3E A5 A3 6B 08 E2 20 AF 15 0D 7E C9 01 D0 34 AF 43 05 00 F0 2E AF 4A 05 00 C9 20 D0 06 AF 46 05 00 D0 20 AF 35 00 7E 2F 31 00 7E 29 20 F0 14 AF 35 00 7E 29 DF 8F 35 00 7E C2 10 22 93 02 00 28 A9 00 6B 28 AF 46 05 00 AA BF 30 00 7E 2F 4A 05 00 6B 08 8B A9 80 48 AB A9 01 8D 00 42 A9 0F 22 28 05 00 8D 00 21 3A 10 F6 A9 80 8D 00 21 A9 38 8D 07 21 A9 16 8D 0B 21 9C 0D 21 9C 0D 21 A9 FF 8D 0E 21 A9 03 8D 0E 21 A9 11 8D 2C 21 9C 2D 21 9C 30 21 9C 31 21 A9 80 8D 15 21 C2 20 A9 00 60 8D 16 21 AF 4B 05 00 18 69 00 18 8D 72 43 AF 4E 05 00 8D 75 43 E2 20 AF 4D 05 00 8D 74 43 A9 01 8D 70 43 A9 18 8D 71 43 A9 80 8D 0B 42 C2 20 A9 00 38 8D 16 21 AF 4B 05 00 18 69 40 10 8D 72 43 A9 00 07 8D 75 43 E2 20 A9 80 8D 0B 42 9C 21 21 C2 20 AF 4B 05 00 18 69 20 10 8D 72 43 A9 20 00 8D 75 43 E2 20 9C 70 43 A9 22 8D 71 43 A9 80 8D 0B 42 C2 20 A9 C0 50 8D 16 21 AF 4B 05 00 18 69 80 01 8D 72 43 A9 20 00 8D 75 43 E2 20 A9 01 8D 70 43 A9 18 8D 71 43 A9 80 8D 0B 42 A9 B0 8D 21 21 C2 20 AF 4B 05 00 18 69 00 10 8D 72 43 A9 20 00 8D 75 43 E2 20 9C 70 43 A9 22 8D 71 43 A9 80 8D 0B 42 9C 02 21 9C 03 21 A2 80 00 A9 00 8D 04 21 A9 F0 8D 04 21 A9 00 8D 04 21 8D 04 21 CA D0 EB A2 20 00 9C 04 21 CA D0 FA C2 20 AF FF 07 7E 4A 4A 8F 08 1B 7E AF FF 07 7E 38 EF 08 1B 7E 18 69 04 00 E2 20 8F 06 1B 7E C2 20 AF 02 08 7E 4A 4A 8F 08 1B 7E AF 02 08 7E 38 EF 08 1B 7E 18 69 0B 00 E2 20 8F 07 1B 7E 22 09 05 00 A9 00 8F 05 1B 7E A9 01 22 28 05 00 8D 00 21 1A C9 10 D0 F4 22 28 05 00 22 35 05 00 D0 F6 22 28 05 00 AF 05 1B 7E 1A 8F 05 1B 7E 29 10 D0 06 22 09 05 00 80 10 9C 02 21 9C 03 21 A9 00 8D 04 21 A9 F0 8D 04 21 22 35 05 00 F0 D3 A9 0F 22 28 05 00 8D 00 21 3A 10 F6 A9 80 8D 00 21 22 28 05 00 22 35 05 00 D0 F6 A9 01 8D 07 21 A9 11 8D 0B 21 AF 3B 03 7E 8D 2C 21 AF 3C 03 7E 8D 2D 21 AF 3D 03 7E 8D 30 21 AF 3E 03 7E 8D 31 21 C2 20 A9 00 60 8D 16 21 A9 00 08 8D 75 43 E2 20 A9 09 8D 70 43 A9 18 8D 71 43 C2 20 AF 4B 05 00 18 69 00 10 8D 72 43 E2 20 AF 4D 05 00 8D 74 43 A9 80 8D 0B 42 9C 21 21 C2 20 A9 3F 03 8D 72 43 A9 20 00 8D 75 43 E2 20 A9 7E 8D 74 43 9C 70 43 A9 22 8D 71 43 A9 80 8D 0B 42 A9 81 8D 00 42 A9 00 22 28 05 00 8D 00 21 1A C9 10 D0 F4 AB 28 6B 9C 02 21 9C 03 21 AF 06 1B 7E 8D 04 21 AF 07 1B 7E 8D 04 21 A9 0C 8D 04 21 A9 37 8D 04 21 6B 48 AD 12 42 30 FB AD 12 42 10 FB 68 6B AD 12 42 29 01 D0 F9 AD 18 42 0D 19 42 6B", 17, 25, 89, 117, 151, 168, 278, 300, 421, 460, 489, 532, 544, 593, 599, 607, 637, 646, 655, 673, 741, 752, 761, 791, 820, 860, 901, 1034, 1046, 1058, 1062, 1068, 1085, 1107, 1115, 1130, 1134, 1206, 1219, 1275);
}
