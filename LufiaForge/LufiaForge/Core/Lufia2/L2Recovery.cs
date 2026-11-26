using System.IO;
using System.Text.Json;

namespace LufiaForge.Core.Lufia2;

// getting a removed event back. removing one only takes it out of the map's lists, and the next save on that map lays
// the block out again over its steps, so they're gone from the rom for good. so the steps are kept in the project
// when it's removed (Keep), and events can also be found in older copies: the project's .bak, play roms, dated copies
// (InCopy). Restore puts one back on its map
public static class L2Recovery
{
    // an event found to put back: where it came from, its list and id there, a title, and its steps (detached)
    public sealed record Found(string Source, DateTime When, int Head, int Id, string Title, L2EventScript Script, RemovedEvent? Kept = null);

    private sealed class KeptStep
    {
        public string B { get; set; } = "";
        public bool X { get; set; }
        public string R { get; set; } = "";
        public string T { get; set; } = "";
        public byte E { get; set; } = 1;
        public bool K { get; set; }
        // per jump: the target step's index, or -1 with A the file offset outside the script
        public int[] J { get; set; } = Array.Empty<int>();
        public int[] A { get; set; } = Array.Empty<int>();
    }

    // the event's steps as text for the project (RemovedEvent.Steps), or null if it can't be read
    public static string? StepsOf(RomBuffer rom, int map, L2EventBlocks.Entry entry)
    {
        int block = L2Events.Block(rom, map);
        if (block < 0 || !entry.IsScript) return null;
        L2EventScript script;
        try { script = L2EventScript.Read(rom, block + entry.Offset, block); } catch (Exception) { return null; }
        if (script.Problem != null) return null;
        var steps = script.Steps;
        var kept = steps.Select(s => new KeptStep
        {
            B = Convert.ToHexString(s.Bytes), X = s.IsText, R = Convert.ToHexString(s.TextRaw), T = s.Text, E = s.End, K = s.HasBackReference,
            J = s.Jumps.Select(j => j.Step != null ? steps.IndexOf(j.Step) : -1).ToArray(),
            A = s.Jumps.Select(j => j.Step != null ? -1 : j.Absolute).ToArray(),
        }).ToList();
        return JsonSerializer.Serialize(kept);
    }

    // the steps kept by StepsOf, as a script that belongs nowhere yet (laid out when added)
    public static L2EventScript? ScriptOf(string stepsText)
    {
        List<KeptStep>? kept;
        try { kept = JsonSerializer.Deserialize<List<KeptStep>>(stepsText); } catch (JsonException) { return null; }
        if (kept == null || kept.Count == 0) return null;
        var script = L2EventScript.New(0);
        script.Steps.Clear();
        foreach (var k in kept)
        {
            var bytes = Convert.FromHexString(k.B);
            script.Steps.Add(new L2Step
            {
                Bytes = bytes, OriginalBytes = bytes, IsText = k.X, TextRaw = Convert.FromHexString(k.R), Text = k.T, OriginalText = k.T,
                End = k.E, OriginalEnd = k.E, HasBackReference = k.K,
            });
        }
        for (int i = 0; i < kept.Count; i++)
            for (int j = 0; j < kept[i].J.Length; j++)
                script.Steps[i].Jumps.Add(kept[i].J[j] >= 0 && kept[i].J[j] < kept.Count
                    ? new L2Jump { Step = script.Steps[kept[i].J[j]] }
                    : new L2Jump { Absolute = j < kept[i].A.Length ? kept[i].A[j] : -1 });
        return script;
    }

    // a removed event to keep in the project, or null when its steps can't be read
    public static RemovedEvent? Keep(RomBuffer rom, int map, L2EventBlocks.Entry entry, string title) =>
        StepsOf(rom, map, entry) is { } steps ? new RemovedEvent(map, entry.Head, entry.Id, title, DateTime.Now, steps) : null;

    // the events of map in an older copy of the rom that the map doesn't have now (gone, or changed since: then the
    // copy's steps are offered too). the game's own +2 list and the start scenes Test and Game start make are left out
    public static List<Found> InCopy(RomBuffer now, RomBuffer old, int map, string source, DateTime when)
    {
        var found = new List<Found>();
        if (map >= L2Maps.Count(old)) return found;
        int oldBlock, block;
        try { oldBlock = L2Events.Block(old, map); block = L2Events.Block(now, map); } catch (Exception) { return found; }
        if (oldBlock < 0) return found;
        var current = Current(now, map, block);
        List<L2EventBlocks.Entry> lists;
        try { lists = L2EventBlocks.ReadLists(old, oldBlock); } catch (Exception) { return found; }
        foreach (var entry in lists.Where(e => e.IsScript && e.Head != L2EventBlocks.GameList))
        {
            int at = oldBlock + entry.Offset;
            if (entry.Head == L2EventBlocks.SceneList && entry.Id >= 0xF0 && (L2GameStart.IsLeaderScene(old, at) || L2GameStart.Setter(old, at) != null)) continue;
            L2EventScript script;
            try { script = L2EventScript.Read(old, at, oldBlock); } catch (Exception) { continue; }
            if (script.Problem != null || current.Any(c => Same(c, script.Steps))) continue;
            found.Add(new Found(source, when, entry.Head, entry.Id, TitleOf(entry.Head, entry.Id, script.Steps), script.Detached()));
        }
        return found;
    }

    // the removed events the project keeps for map, newest first, that the map doesn't have again already
    public static List<Found> InProject(RomBuffer now, IEnumerable<RemovedEvent> removed, int map)
    {
        int block = L2Events.Block(now, map);
        var current = Current(now, map, block);
        var found = new List<Found>();
        foreach (var kept in removed.Where(r => r.Map == map).Reverse())
        {
            if (ScriptOf(kept.Steps) is not { } script || current.Any(c => Same(c, script.Steps))) continue;
            found.Add(new Found("removed in this project", kept.When, kept.Head, kept.Id, kept.Title, script, kept));
        }
        return found;
    }

    // the files next to the project that hold a Lufia II rom: projects (and their .bak), roms. newest first
    public static List<(string Path, DateTime When)> Copies(string folder) =>
        !Directory.Exists(folder) ? new()
        : Directory.EnumerateFiles(folder)
            .Where(f => f.EndsWith(".lfproj", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".lfproj.bak", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".sfc", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".smc", StringComparison.OrdinalIgnoreCase))
            .Select(f => (f, File.GetLastWriteTime(f))).OrderByDescending(x => x.Item2).ToList();

    // the rom in a project file or rom file (a copier header taken off), or null
    public static RomBuffer? Open(string path)
    {
        try
        {
            byte[] bytes;
            if (path.EndsWith(".lfproj", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".lfproj.bak", StringComparison.OrdinalIgnoreCase))
                bytes = LufiaProject.Open(path).Rom;
            else
            {
                bytes = File.ReadAllBytes(path);
                if (bytes.Length % 0x8000 == 0x200) bytes = bytes[0x200..];
            }
            if (bytes.Length < 0x100000 || bytes.Length > 0x800000) return null;
            var rom = new RomBuffer(bytes, path);
            return L2Maps.Count(rom) > 0 ? rom : null;
        }
        catch (Exception) { return null; }
    }

    // puts the event back on map: in its own list with its own id when that's free (a stepping-on event needs its area
    // still there), otherwise as a scene with a free number. returns what it did and where it is now
    public static (string Note, int Head, int Id) Restore(RomBuffer rom, int map, Found found)
    {
        int block = L2Events.Block(rom, map);
        if (block < 0) throw new InvalidOperationException("This map has no event block.");
        var lists = L2EventBlocks.ReadLists(rom, block);
        bool free = !lists.Any(e => e.Head == found.Head && e.Id == found.Id);
        bool fits = found.Head switch
        {
            L2EventBlocks.SceneList or L2EventBlocks.TalkList => free,
            L2EventBlocks.TriggerList => free && L2MapInfo.Records(rom, map, L2MapInfo.Triggers, 5).Any(r => r.Bytes[0] == found.Id),
            _ => false,
        };
        // a fresh copy each time (laying out changes the steps' pad sizes)
        var script = found.Script.Detached();
        if (fits)
        {
            L2EventBlocks.Add(rom, map, found.Head, found.Id, script);
            return ($"{found.Title} is back on the map as it was{(found.Head == L2EventBlocks.SceneList ? $" (scene {found.Id:X2})" : "")}.", found.Head, found.Id);
        }
        var used = lists.Where(e => e.Head == L2EventBlocks.SceneList).Select(e => e.Id).ToHashSet();
        int scene = Enumerable.Range(0x01, 0xEF).FirstOrDefault(id => !used.Contains(id), -1);
        if (scene < 0) throw new InvalidOperationException("The map has no free scene number.");
        L2EventBlocks.Add(rom, map, L2EventBlocks.SceneList, scene, script);
        string why = found.Head == L2EventBlocks.SceneList ? $"scene {found.Id:X2} is another scene now"
            : found.Head == L2EventBlocks.TalkList ? $"talking to character {found.Id - 0x4F} starts another event now"
            : found.Head == L2EventBlocks.TriggerList ? (free ? "its area isn't on the map any more" : "its area starts another event now")
            : "it was in another list";
        return ($"{found.Title} is back as scene {scene:X2} ({why}). A scene plays when something goes to it: a \"Go to another map\" step to this map and scene {scene:X2}, or the Game start page.", L2EventBlocks.SceneList, scene);
    }

    // the events the map has now
    private static List<List<L2Step>> Current(RomBuffer rom, int map, int block)
    {
        var list = new List<List<L2Step>>();
        if (block < 0) return list;
        foreach (var entry in L2EventBlocks.ReadLists(rom, block).Where(e => e.IsScript))
        {
            try { var script = L2EventScript.Read(rom, block + entry.Offset, block); if (script.Problem == null) list.Add(script.Steps); }
            catch (Exception) { }
        }
        return list;
    }

    // the same steps (jump operands differ with the place)
    private static bool Same(List<L2Step> a, List<L2Step> b) =>
        a.Count == b.Count && a.Zip(b).All(p => p.First.IsText == p.Second.IsText && p.First.Text == p.Second.Text && p.First.End == p.Second.End &&
            p.First.Bytes.Length == p.Second.Bytes.Length && (p.First.Jumps.Count > 0 || p.First.Bytes.SequenceEqual(p.Second.Bytes)));

    private static string TitleOf(int head, int id, List<L2Step> steps)
    {
        string what = head switch
        {
            L2EventBlocks.SceneList => $"Scene {id:X2}",
            L2EventBlocks.TalkList => $"Talking to character {id - 0x4F}",
            L2EventBlocks.TriggerList => $"Stepping onto area {id}",
            _ => $"Event {id:X2}",
        };
        var first = steps.FirstOrDefault(s => s.IsText)?.Text.Replace("\n", " ") ?? "";
        return first.Length > 0 ? $"{what}: \"{(first.Length > 40 ? first[..40] + "..." : first)}\"" : what;
    }
}
