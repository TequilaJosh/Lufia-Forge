namespace LufiaForge.Core.Maps;

// the pictures behind the mini map and the full-screen world map (both games). the world comes in as one colour per
// map tile and which tiles are water; out come snes 4bpp tiles and 16 colours each:
// - the mini map: 64 x 64 for lufia 2, 80 x 64 for lufia 1 (the whole world), drawn as sprites. colours: 0 see-through, 1 black (the frame, the dot's
//   ring), 2 white, 3 red (the party's dot), 4 yellow (towns), 5-15 the world
// - the full map: 256 x 224, the world drawn smaller (Area) with a dark edge round it, towns as red marks
//   with their names, other places (caves, towers...) as small dark marks. colours: 0 the edge, 1 black, 2 white, 3 red, 4 dark red, 5-15 the world
public static class WorldMapPictures
{
    public sealed record Place(int X, int Y, string Name, bool Town = true);   // a place on the world, in map tiles; towns get their name

    // where the world sits on the full map (pixels) and how big it is there
    public sealed record Area(int X, int Y, int W, int H)
    {
        public Area(int x, int y, int size) : this(x, y, size, size) { }
    }

    public sealed class Result
    {
        public required byte[] MiniPixels { get; init; }     // MiniW x MiniH colour numbers
        public int MiniW { get; init; } = 64;
        public int MiniH { get; init; } = 64;
        public required ushort[] MiniColours { get; init; }
        public required byte[] FullPixels { get; init; }     // 256 x 224 colour numbers
        public required ushort[] FullColours { get; init; }
        public required byte[] FullTiles { get; init; }      // 32 bytes a tile
        public required ushort[] FullMap { get; init; }      // 32 x 28 tile numbers
        public int FullTileCount => FullTiles.Length / 32;
    }

    public const int MiniSize = 64, FullWidth = 256, FullHeight = 224;
    private const int WorldColours = 11, FirstWorldColour = 5;

    // glyph(c) = the letter's pixels (true = ink), or null for none; letters are glyphHeight tall
    // miniW x miniH: the mini map's size, maxTiles: the most different tiles the full map may have
    public static Result Make(uint[] tileColours, bool[] water, int width, int height, IReadOnlyList<Place> places,
        Func<char, bool[,]?> glyph, Area area, int miniW = MiniSize, int miniH = MiniSize, int maxTiles = 832)
    {
        var (colours, index) = Quantise(tileColours, water);

        // the mini map: each pixel the most common colour of its tiles, land first when a quarter of them are land
        var mini = new byte[miniW * miniH];
        for (int y = 0; y < miniH; y++)
            for (int x = 0; x < miniW; x++)
                mini[y * miniW + x] = (byte)(FirstWorldColour + Pick(index, water, width, x * width / miniW, (x + 1) * width / miniW, y * height / miniH, (y + 1) * height / miniH));
        foreach (var p in places.Where(p => p.Town))
        {
            int px = p.X * miniW / width, py = p.Y * miniH / height;
            if (px > 0 && py > 0 && px < miniW - 1 && py < miniH - 1) mini[py * miniW + px] = 4;
        }
        for (int i = 0; i < miniW; i++) mini[i] = mini[(miniH - 1) * miniW + i] = 1;
        for (int i = 0; i < miniH; i++) mini[i * miniW] = mini[i * miniW + miniW - 1] = 1;
        var miniColours = new ushort[16];
        miniColours[1] = 0x0000; miniColours[2] = 0x7FFF; miniColours[3] = 0x001F; miniColours[4] = 0x03FF;
        for (int i = 0; i < WorldColours; i++) miniColours[FirstWorldColour + i] = Snes(colours[i]);

        // the full map
        var full = new byte[FullWidth * FullHeight];
        for (int y = 0; y < area.H; y++)
            for (int x = 0; x < area.W; x++)
            {
                int sx0 = x * width / area.W, sx1 = Math.Max(sx0 + 1, (x + 1) * width / area.W);
                int sy0 = y * height / area.H, sy1 = Math.Max(sy0 + 1, (y + 1) * height / area.H);
                int fx = area.X + x, fy = area.Y + y;
                if (fx >= 0 && fy >= 0 && fx < FullWidth && fy < FullHeight)
                    full[fy * FullWidth + fx] = (byte)(FirstWorldColour + Pick(index, water, width, sx0, sx1, sy0, sy1));
            }
        DrawPlaces(full, places, width, height, area, glyph);
        var fullColours = new ushort[16];
        fullColours[0] = 0x1081; fullColours[1] = 0x0000; fullColours[2] = 0x7FFF; fullColours[3] = 0x001F; fullColours[4] = 0x000C;
        for (int i = 0; i < WorldColours; i++) fullColours[FirstWorldColour + i] = Snes(colours[i]);
        var (tiles, map) = Tiles(full, FullWidth, FullHeight, maxTiles);
        return new Result { MiniPixels = mini, MiniW = miniW, MiniH = miniH, MiniColours = miniColours, FullPixels = full, FullColours = fullColours, FullTiles = tiles, FullMap = map };
    }

    // where a place shows on the full map
    public static (int X, int Y) OnFull(Place p, int width, int height, Area area) =>
        (area.X + (p.X * area.W + area.W / 2) / width, area.Y + (p.Y * area.H + area.H / 2) / height);

    private static void DrawPlaces(byte[] full, IReadOnlyList<Place> places, int width, int height, Area area, Func<char, bool[,]?> glyph)
    {
        var marks = places.Select(p => OnFull(p, width, height, area)).ToList();
        // other places first: a small black mark, dark red in the middle (names may cover them)
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i].Town) continue;
            var (mx, my) = marks[i];
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) Set(full, mx + dx, my + dy, (byte)(dx == 0 && dy == 0 ? 4 : 1));
        }
        var taken = new List<(int X0, int Y0, int X1, int Y1)>();
        for (int i = 0; i < places.Count; i++)
            if (places[i].Town) taken.Add((marks[i].X - 2, marks[i].Y - 2, marks[i].X + 3, marks[i].Y + 3));
        // the towns' names: right of the mark, else left, above, below, then round the corners; skipped when nowhere is free
        for (int i = 0; i < places.Count; i++)
        {
            if (!places[i].Town) continue;
            var text = Text(places[i].Name, glyph);
            if (text == null) continue;
            int w = text.GetLength(1) + 2, h = text.GetLength(0) + 2;
            var (mx, my) = marks[i];
            var tries = new[]
            {
                (mx + 4, my - h / 2), (mx - 4 - w, my - h / 2), (mx - w / 2, my - 3 - h), (mx - w / 2, my + 4),
                (mx + 3, my - h - 1), (mx + 3, my + 2), (mx - w - 2, my - h - 1), (mx - w - 2, my + 2),
                (mx + 4, my - h / 2 - 5), (mx + 4, my - h / 2 + 5), (mx - 4 - w, my - h / 2 - 5), (mx - 4 - w, my - h / 2 + 5),
            };
            foreach (var (tx0, ty0) in tries)
            {
                int tx = Math.Clamp(tx0, area.X, area.X + area.W - w), ty = Math.Clamp(ty0, area.Y, area.Y + area.H - h);
                if (Math.Abs(tx - tx0) > 2 || Math.Abs(ty - ty0) > 2) continue;
                if (taken.Any(t => tx < t.X1 && tx + w > t.X0 && ty < t.Y1 && ty + h > t.Y0)) continue;
                taken.Add((tx, ty, tx + w, ty + h));
                // black round the letters, then the letters
                for (int y = 0; y < text.GetLength(0); y++)
                    for (int x = 0; x < text.GetLength(1); x++)
                        if (text[y, x])
                            for (int dy = 0; dy <= 2; dy++)
                                for (int dx = 0; dx <= 2; dx++) Set(full, tx + x + dx, ty + y + dy, 1);
                for (int y = 0; y < text.GetLength(0); y++)
                    for (int x = 0; x < text.GetLength(1); x++)
                        if (text[y, x]) Set(full, tx + x + 1, ty + y + 1, 2);
                break;
            }
        }
        // the towns' marks on top: red, black edge
        for (int i = 0; i < places.Count; i++)
        {
            if (!places[i].Town) continue;
            var (mx, my) = marks[i];
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (Math.Abs(dx) == 2 && Math.Abs(dy) == 2) continue;
                    Set(full, mx + dx, my + dy, (byte)(Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 ? 3 : 1));
                }
        }
    }

    private static void Set(byte[] full, int x, int y, byte c)
    {
        if (x >= 0 && y >= 0 && x < FullWidth && y < FullHeight) full[y * FullWidth + x] = c;
    }

    // a name as pixels: letters side by side, each as wide as its ink and one blank column
    public static bool[,]? Text(string name, Func<char, bool[,]?> glyph)
    {
        var letters = new List<bool[,]>();
        var widths = new List<int>();
        int height = 0;
        foreach (char c in name)
        {
            var g = glyph(c);
            if (g == null) continue;
            height = Math.Max(height, g.GetLength(0));
            int last = -1;
            for (int x = 0; x < g.GetLength(1); x++)
                for (int y = 0; y < g.GetLength(0); y++)
                    if (g[y, x]) last = Math.Max(last, x);
            int first = g.GetLength(1);
            for (int x = 0; x < g.GetLength(1); x++)
                for (int y = 0; y < g.GetLength(0); y++)
                    if (g[y, x]) first = Math.Min(first, x);
            if (last < 0) { letters.Add(g); widths.Add(-3); continue; }   // a space
            letters.Add(g); widths.Add(first << 8 | last);
        }
        if (letters.Count == 0 || height == 0) return null;
        int total = 0;
        foreach (int w in widths) total += w == -3 ? 3 : (w & 0xFF) - (w >> 8) + 2;
        total = Math.Max(1, total - 1);
        // rows with no ink at the top and bottom go
        var pixels = new bool[height, total];
        int at = 0;
        for (int i = 0; i < letters.Count; i++)
        {
            if (widths[i] == -3) { at += 3; continue; }
            int first = widths[i] >> 8, last = widths[i] & 0xFF;
            for (int y = 0; y < letters[i].GetLength(0); y++)
                for (int x = first; x <= last; x++)
                    if (letters[i][y, x] && at + x - first < total) pixels[y, at + x - first] = true;
            at += last - first + 2;
        }
        int top = 0, bottom = height - 1;
        while (top < height && !Row(pixels, top)) top++;
        while (bottom > top && !Row(pixels, bottom)) bottom--;
        if (top >= height) return null;
        var trimmed = new bool[bottom - top + 1, total];
        for (int y = top; y <= bottom; y++)
            for (int x = 0; x < total; x++) trimmed[y - top, x] = pixels[y, x];
        return trimmed;
    }

    private static bool Row(bool[,] p, int y)
    {
        for (int x = 0; x < p.GetLength(1); x++) if (p[y, x]) return true;
        return false;
    }

    // the most common colour among tiles x0-x1, y0-y1 (land's when at least a quarter of them are land)
    private static int Pick(int[] index, bool[] water, int width, int x0, int x1, int y0, int y1)
    {
        x1 = Math.Max(x1, x0 + 1); y1 = Math.Max(y1, y0 + 1);
        Span<int> land = stackalloc int[WorldColours], sea = stackalloc int[WorldColours];
        int landCount = 0, all = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * width + x;
                if (i < 0 || i >= index.Length) continue;
                all++;
                if (water[i]) sea[index[i]]++;
                else { land[index[i]]++; landCount++; }
            }
        var pick = landCount * 4 >= Math.Max(1, all) ? land : sea;
        int best = 0;
        for (int k = 1; k < WorldColours; k++) if (pick[k] > pick[best]) best = k;
        return best;
    }

    // 11 colours for the world (3 for water, 8 for land, fewer of one when the other has none), and each tile's
    private static (uint[] Colours, int[] Index) Quantise(uint[] tileColours, bool[] water)
    {
        bool anyWater = water.Any(w => w), anyLand = water.Any(w => !w);
        int seaCount = !anyWater ? 0 : !anyLand ? WorldColours : 3;
        var sea = MedianCut(tileColours.Where((c, i) => water[i]).ToList(), seaCount);
        var land = MedianCut(tileColours.Where((c, i) => !water[i]).ToList(), WorldColours - sea.Count);
        var colours = sea.Concat(land).ToList();
        while (colours.Count < WorldColours) colours.Add(colours.Count > 0 ? colours[^1] : 0xFF000000u);
        var index = new int[tileColours.Length];
        var cache = new Dictionary<(uint, bool), int>();
        for (int i = 0; i < tileColours.Length; i++)
        {
            var key = (tileColours[i], water[i]);
            if (!cache.TryGetValue(key, out int best))
            {
                int from = water[i] && sea.Count > 0 ? 0 : sea.Count, to = water[i] && sea.Count > 0 ? sea.Count : colours.Count;
                if (from >= to) { from = 0; to = colours.Count; }
                best = from;
                long bestD = long.MaxValue;
                for (int k = from; k < to; k++)
                {
                    long d = Distance(colours[k], tileColours[i]);
                    if (d < bestD) { bestD = d; best = k; }
                }
                cache[key] = best;
            }
            index[i] = best;
        }
        return (colours.ToArray(), index);
    }

    private static long Distance(uint a, uint b)
    {
        long dr = (a >> 16 & 0xFF) - (long)(b >> 16 & 0xFF), dg = (a >> 8 & 0xFF) - (long)(b >> 8 & 0xFF), db = (a & 0xFF) - (long)(b & 0xFF);
        return dr * dr * 3 + dg * dg * 4 + db * db * 2;
    }

    private static List<uint> MedianCut(List<uint> pixels, int count)
    {
        var result = new List<uint>();
        if (count <= 0 || pixels.Count == 0) return result;
        var boxes = new List<List<uint>> { pixels };
        while (boxes.Count < count)
        {
            // split the box with the widest spread
            int pickBox = -1, pickChannel = 0, pickRange = 0;
            for (int b = 0; b < boxes.Count; b++)
                for (int ch = 0; ch < 3; ch++)
                {
                    int shift = 16 - ch * 8;
                    int lo = 255, hi = 0;
                    foreach (var c in boxes[b]) { int v = (int)(c >> shift & 0xFF); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
                    if (boxes[b].Count > 1 && hi - lo > pickRange) { pickRange = hi - lo; pickBox = b; pickChannel = shift; }
                }
            if (pickBox < 0) break;
            var sorted = boxes[pickBox].OrderBy(c => c >> pickChannel & 0xFF).ToList();
            boxes[pickBox] = sorted.Take(sorted.Count / 2).ToList();
            boxes.Add(sorted.Skip(sorted.Count / 2).ToList());
        }
        foreach (var box in boxes)
        {
            long r = 0, g = 0, b = 0;
            foreach (var c in box) { r += c >> 16 & 0xFF; g += c >> 8 & 0xFF; b += c & 0xFF; }
            int n = box.Count;
            result.Add(0xFF000000u | (uint)(r / n) << 16 | (uint)(g / n) << 8 | (uint)(b / n));
        }
        return result;
    }

    public static ushort Snes(uint argb) => (ushort)(((argb & 0xFF) >> 3) << 10 | ((argb >> 8 & 0xFF) >> 3) << 5 | (argb >> 16 & 0xFF) >> 3);

    public static uint Argb(ushort snes) => 0xFF000000u | (uint)((snes & 31) * 255 / 31) << 16 | (uint)((snes >> 5 & 31) * 255 / 31) << 8 | (uint)((snes >> 10 & 31) * 255 / 31);

    // a picture as 4bpp tiles, the same ones kept once, and the map of them (32 wide). with more than maxTiles
    // different ones, the least used get drawn with the most alike of the others (the picture's pixels change too)
    public static (byte[] Tiles, ushort[] Map) Tiles(byte[] pixels, int width, int height, int maxTiles = 1024)
    {
        int cols = width / 8, rows = height / 8;
        var cells = new byte[cols * rows][];
        for (int ty = 0; ty < rows; ty++)
            for (int tx = 0; tx < cols; tx++)
            {
                var cell = new byte[64];
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++) cell[y * 8 + x] = pixels[(ty * 8 + y) * width + tx * 8 + x];
                cells[ty * cols + tx] = cell;
            }
        var unique = new List<byte[]>();
        var seen = new Dictionary<string, int>();
        var use = new List<int>();
        var of = new int[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            string key = Convert.ToHexString(cells[i]);
            if (!seen.TryGetValue(key, out int n)) { n = unique.Count; unique.Add(cells[i]); seen[key] = n; use.Add(0); }
            use[n]++;
            of[i] = n;
        }
        var keep = Enumerable.Range(0, unique.Count).OrderByDescending(n => use[n]).ToList();
        var map = new ushort[cols * rows];
        if (unique.Count > maxTiles)
        {
            var kept = keep.Take(maxTiles).ToList();
            var place = new int[unique.Count];
            for (int k = 0; k < kept.Count; k++) place[kept[k]] = k;
            foreach (int n in keep.Skip(maxTiles))
            {
                int best = 0, bestD = int.MaxValue;
                for (int k = 0; k < kept.Count; k++)
                {
                    int d = 0;
                    var a = unique[n]; var b = unique[kept[k]];
                    for (int q = 0; q < 64 && d < bestD; q++) if (a[q] != b[q]) d++;
                    if (d < bestD) { bestD = d; best = k; }
                }
                place[n] = best;
            }
            for (int i = 0; i < cells.Length; i++)
            {
                map[i] = (ushort)place[of[i]];
                var cell = unique[kept[place[of[i]]]];
                int tx = i % cols, ty = i / cols;
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++) pixels[(ty * 8 + y) * width + tx * 8 + x] = cell[y * 8 + x];
            }
            unique = kept.Select(n => unique[n]).ToList();
        }
        else for (int i = 0; i < cells.Length; i++) map[i] = (ushort)of[i];
        var bytes = new byte[unique.Count * 32];
        for (int n = 0; n < unique.Count; n++) Tile4bpp(unique[n], 8, 0, 0).CopyTo(bytes, n * 32);
        return (bytes, map);
    }

    // one 8 x 8 tile of colour numbers at (x0, y0) as snes 4bpp (planes 0-1 by row, then planes 2-3)
    public static byte[] Tile4bpp(byte[] pixels, int width, int x0, int y0)
    {
        var tile = new byte[32];
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int c = pixels[(y0 + y) * width + x0 + x];
                int bit = 7 - x;
                if ((c & 1) != 0) tile[y * 2] |= (byte)(1 << bit);
                if ((c & 2) != 0) tile[y * 2 + 1] |= (byte)(1 << bit);
                if ((c & 4) != 0) tile[16 + y * 2] |= (byte)(1 << bit);
                if ((c & 8) != 0) tile[16 + y * 2 + 1] |= (byte)(1 << bit);
            }
        return tile;
    }

    // the mini map as sprite tiles: 16 tiles a row, the map from column 0 of rows 0-7 (lufia 2: 4 sprites of 32 x 32,
    // lufia 1: 20 of 16 x 16), the party's dot (16 x 16, its middle at 7, 7) right after it (columns 8-9, lufia 1
    // 10-11) and the full map's marker (8 x 8, lufia 1) in column 12 of row 0. 4 KB
    public static byte[] MiniSheet(byte[] mini, int miniW = MiniSize, int miniH = MiniSize)
    {
        var sheet = new byte[128 * 64];
        for (int y = 0; y < miniH; y++)
            for (int x = 0; x < miniW; x++) sheet[y * 128 + x] = mini[y * miniW + x];
        int dotX = (miniW + 15) / 16 * 16;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                if (Math.Abs(dx) == 2 && Math.Abs(dy) == 2) continue;
                sheet[(7 + dy) * 128 + dotX + 7 + dx] = (byte)(Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 ? 3 : 1);
            }
        // the marker: a red dot ringed in white and black, its middle at 4, 4
        string[] marker = { "........", "..1111..", ".122221.", ".123321.", ".123321.", ".122221.", "..1111..", "........" };
        if (dotX + 16 <= 96)
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++) if (marker[y][x] != '.') sheet[y * 128 + 96 + x] = (byte)(marker[y][x] - '0');
        var bytes = new byte[4096];
        for (int t = 0; t < 128; t++)
            Tile4bpp(sheet, 128, t % 16 * 8, t / 16 * 8).CopyTo(bytes, t * 32);
        return bytes;
    }

    // a picture of colour numbers as argb (for previews)
    public static uint[] ToArgb(byte[] pixels, ushort[] colours) => pixels.Select(p => Argb(colours[p])).ToArray();
}
