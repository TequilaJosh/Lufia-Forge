namespace LufiaForge.Core.Lufia2;

// what each preset point of a map is used for, in short phrases: the new game's start, the "Go to another map" steps
// (of any map) that put the party there, exits of other maps that land on it, the step-on areas it lies in and this
// map's own steps that name it (put a character there, an animation, a ring, the camera). so you can tell which
// point goes with which event instead of guessing
public static class L2PointUses
{
    public static Dictionary<int, List<string>> Of(RomBuffer rom, int map)
    {
        var uses = new Dictionary<int, List<string>>();
        void Add(int point, string what)
        {
            if (!uses.TryGetValue(point, out var list)) uses[point] = list = new();
            if (!list.Contains(what)) list.Add(what);
        }
        string MapText(int m) => m == map ? "this map's" : $"{L2Maps.Name(rom, m)} ({m:X2})";
        var points = L2StoryClear.PresetPoints(rom, map);

        // the new game
        var (startMap, startScene, startPoint) = L2MapEdit.NewGame(rom);
        if (startMap == map) Add(startPoint, startScene >= 0xF0 ? "a new game starts here (Test in the game)" : "a new game starts here");

        // "go to another map" into this map, from anywhere (test starts left out)
        try
        {
            foreach (var (scene, starters) in L2Cutscene.GoTos(rom, map))
                foreach (var g in starters)
                    Add(g.Point, $"{MapText(g.Map)} {EventName(g.Head, g.Id)} brings the party here (scene {scene:X2} plays)");
        }
        catch (Exception) { }

        // exits of other maps that land on a point
        for (int m = 0; m < L2Maps.Count(rom); m++)
        {
            if (m == map) continue;
            try
            {
                foreach (var exit in L2MapInfo.Records(rom, m, L2MapInfo.Exits, 9))
                    if (exit.Bytes[8] == map)
                        foreach (var p in points.Where(p => p.X == exit.Bytes[6] && p.Y == exit.Bytes[7]))
                            Add(p.Id, $"the exit from {L2Maps.Name(rom, m)} ({m:X2}) arrives here");
            }
            catch (Exception) { }
        }

        // step-on areas a point lies in (a test start there is where the event plays)
        foreach (var area in L2MapInfo.Records(rom, map, L2MapInfo.Triggers, 5))
            foreach (var p in points.Where(p => p.X >= area.Bytes[1] && p.X < area.Bytes[3] && p.Y >= area.Bytes[2] && p.Y < area.Bytes[4]))
                Add(p.Id, $"on step-on area {area.Bytes[0]}");

        // this map's steps that name a point
        int block = L2Events.Block(rom, map);
        if (block >= 0)
        {
            List<L2EventBlocks.Entry> lists;
            try { lists = L2EventBlocks.ReadLists(rom, block); } catch (Exception) { lists = new(); }
            foreach (var e in lists.Where(e => e.IsScript && !(e.Head == L2EventBlocks.SceneList && e.Id >= 0xF0)))
            {
                List<L2Step> steps;
                try { steps = L2EventScript.Read(rom, block + e.Offset, block).Steps; } catch (Exception) { continue; }
                var named = new SortedDictionary<int, List<int>>();
                for (int i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    if (step.IsText || step.Bytes.Length == 0 || step.Op == 0x16 || L2EventCommands.Find(step.Op) is not { } def) continue;
                    L2ParamDef[] fields;
                    try { fields = def.FieldsFor(step.Bytes); } catch (Exception) { continue; }
                    foreach (var field in fields.Where(f => f.Kind == L2Kind.Point))
                    {
                        int point;
                        try { point = field.Get(step.Bytes); } catch (Exception) { continue; }
                        if (!named.TryGetValue(point, out var at)) named[point] = at = new();
                        if (!at.Contains(i + 1)) at.Add(i + 1);
                    }
                }
                foreach (var (point, at) in named)
                    Add(point, $"{EventName(e.Head, e.Id)} uses it (step{(at.Count > 1 ? "s" : "")} {string.Join(", ", at.Take(6))}{(at.Count > 6 ? ", ..." : "")})");
            }
        }
        return uses;
    }

    // the uses of one point in a line, or "" (nothing uses it)
    public static string Line(Dictionary<int, List<string>> uses, int point) =>
        uses.TryGetValue(point, out var list) && list.Count > 0 ? string.Join("; ", list) : "";

    public static string EventName(int head, int id) => head switch
    {
        L2EventBlocks.SceneList => $"scene {id:X2}",
        L2EventBlocks.TalkList => id >= 0x50 ? $"talk to character {id - 0x4F}" : $"talk to story character {id:X2}",
        L2EventBlocks.TriggerList => $"step-on area {id}",
        L2EventBlocks.GameList => id switch { 0 => "\"when the map is shown\"", 1 => "\"on entering\"", 2 => "\"before the map loads\"", _ => $"game event {id:X2}" },
        _ => $"event {id:X2}",
    };
}
