namespace LufiaForge.Core.Lufia2;

// things an event made on the events page can need on its map and not have yet, put in by itself when the event is
// saved (the way L2FlagCharacters does it for a character tied to a story flag). none of these change the game's own
// events: checked 2026-11-23 against all 1322 events of the US game (no 68 outside a start-up script, no leader
// flickering away, every map change arrives in a scene that fades in)
public static class L2EventFixes
{
    private static bool Is(L2Step step, int op, int length) => !step.IsText && step.Bytes.Length >= length && step.Bytes[0] == op;

    // steps that point at old now point at first
    private static void Retarget(L2EventScript script, L2Step old, L2Step first)
    {
        foreach (var other in script.Steps)
            foreach (var jump in other.Jumps)
                if (jump.Step == old) jump.Step = first;
    }

    // the map's events (not the start-up script or the game's own +2 list), read fresh
    private static IEnumerable<(L2EventBlocks.Entry Entry, L2EventScript Script)> Events(RomBuffer rom, int map)
    {
        int block = L2Events.Block(rom, map);
        if (block < 0) yield break;
        foreach (var entry in L2EventBlocks.ReadLists(rom, block).Where(e => e.IsScript && e.Head != L2EventBlocks.GameList))
        {
            L2EventScript script;
            try { script = L2EventScript.Read(rom, block + entry.Offset, block); } catch (Exception) { continue; }
            if (script.Problem == null) yield return (entry, script);
        }
    }

    private static (L2EventBlocks.Entry Entry, L2EventScript Script)? Fresh(RomBuffer rom, int map, int head, int id) =>
        Events(rom, map).Where(e => e.Entry.Head == head && e.Entry.Id == id).Select(e => ((L2EventBlocks.Entry, L2EventScript)?)e).FirstOrDefault();

    // "Add a map character" (68) only works in the start-up script: in an event the game puts Maxim on that
    // character's place (checked in the game 2026-11-10). so the start-up script makes it instead, hidden until the
    // event gets there, and the event's 68 becomes "Show" (and "looks like" when the start-up script made it with
    // another sprite already). a character with no start of its own gets one at spot(list, id, k) for the event's k-th
    // 68 (the leader's tile at that step when the editor knows it), else the map's first preset point. returns what
    // it did
    public static List<string> MadeInEvents(RomBuffer rom, int map, Func<int, int, int, (int X, int Y)?>? spot = null)
    {
        var notes = new List<string>();
        var skipped = new HashSet<(int, int, int)>();
        var replaced = new Dictionary<(int, int), int>();
        for (int guard = 0; guard < 32; guard++)
        {
            var found = Events(rom, map).SelectMany(e => e.Script.Steps.Select((s, i) => (e.Entry, e.Script, Step: s, Index: i)))
                .FirstOrDefault(x => Is(x.Step, 0x68, 3) && !skipped.Contains((x.Entry.Head, x.Entry.Id, x.Index)));
            if (found.Step == null) break;
            var (entry, script, step, index) = found;
            int id = step.Bytes[1], spriteByte = step.Bytes[2];
            if (id is < 0x50 or > 0x6F) { skipped.Add((entry.Head, entry.Id, index)); continue; }
            var creates = L2Cutscene.Creates(rom, map);
            int sprite = L2Sprites.ToEditor(rom, map, spriteByte);
            bool madeAlready = creates.TryGetValue(id, out int madeSprite);
            if (!madeAlready)
            {
                int k = script.Steps.Take(index).Count(s => Is(s, 0x68, 3)) + replaced.GetValueOrDefault((entry.Head, entry.Id));
                var (x, y) = spot?.Invoke(entry.Head, entry.Id, k) ?? FirstPoint(rom, map);
                // a scene plays every time the party arrives; another event that plays once has its flag: after it, the
                // start-up script doesn't make the character any more (like + Add a character does it)
                int once = entry.Head != L2EventBlocks.SceneList ? L2Cutscene.OnceFlag(script) : -1;
                try { L2Cutscene.AddCast(rom, map, sprite, once, x, y, hidden: true, id: id, spriteByte: spriteByte); }
                catch (Exception ex)
                {
                    notes.Add($"(Event {entry.Id:X2} makes character {id - 0x4F} itself, which only the start-up script can do, and it couldn't be moved there: {ex.Message})");
                    skipped.Add((entry.Head, entry.Id, index));
                    continue;
                }
                // the map's events moved: the same event read again (the step is at the same place in it)
                if (Fresh(rom, map, entry.Head, entry.Id) is not { } again || index >= again.Script.Steps.Count || !Is(again.Script.Steps[index], 0x68, 3))
                    throw new InvalidOperationException("the event went missing after its character was added to the start-up script.");
                (entry, script) = again;
                step = script.Steps[index];
            }
            var instead = new List<L2Step>();
            if (madeAlready && madeSprite != sprite) instead.Add(new L2Step { Bytes = new byte[] { 0x34, (byte)id, (byte)spriteByte } });
            instead.Add(new L2Step { Bytes = new byte[] { 0x2D, (byte)id } });
            Retarget(script, step, instead[0]);
            script.Steps.RemoveAt(index);
            script.Steps.InsertRange(index, instead);
            L2EventBlocks.Save(rom, map, entry, script);
            replaced[(entry.Head, entry.Id)] = replaced.GetValueOrDefault((entry.Head, entry.Id)) + 1;
            notes.Add(madeAlready
                ? $"Event {entry.Id:X2} made character {id - 0x4F} itself (only the start-up script can, in an event the game puts Maxim there instead): the start-up script makes it already, so the step now shows it{(instead.Count > 1 ? " with that sprite" : "")}."
                : $"Event {entry.Id:X2} made character {id - 0x4F} itself (only the start-up script can, in an event the game puts Maxim there instead): the start-up script now makes it, hidden, and the step shows it.");
        }
        return notes;
    }

    private static (int X, int Y) FirstPoint(RomBuffer rom, int map)
    {
        try { if (L2MapInfo.Records(rom, map, L2MapInfo.Points, 3).FirstOrDefault().Bytes is { } point) return (point[1], point[2]); }
        catch (Exception) { }
        return (0, 0);
    }

    // true if the step makes the leader flicker or vanish (99 / 9D on 00)
    public static bool LeaderVanishes(L2Step step) => !step.IsText && step.Bytes.Length >= 2 && step.Bytes[0] is 0x99 or 0x9D && step.Bytes[1] == 0x00;

    // the leader flickering away (99 / 9D on 00) frees the leader's place: when the event ends he stands on another
    // tile, the view jumps and the map's characters go. the game's events hide him (2E 00) and a map character that
    // looks like Maxim flickers away in his place. every such step of the event becomes that, the k-th one with the
    // leader's tile and facing places[k] (from the editor's stage; (0, 0) facing down when it isn't known). one
    // character plays the part for the whole event. returns what it did
    public static List<string> StandInForLeader(RomBuffer rom, int map, int head, int id, IReadOnlyList<(int X, int Y, int Dir)> places)
    {
        var notes = new List<string>();
        if (Fresh(rom, map, head, id) is not { } found) return notes;
        var (entry, script) = found;
        if (!script.Steps.Any(LeaderVanishes)) return notes;
        // a Maxim look-alike the start-up script makes and this event uses already plays the part again
        var usedIds = script.Steps.Where(s => !s.IsText && s.Bytes.Length >= 2).Select(s => (int)s.Bytes[1]).ToHashSet();
        int standIn = L2Cutscene.Creates(rom, map).Where(kv => kv.Key >= 0x50 && kv.Value == 0 && usedIds.Contains(kv.Key)).Select(kv => kv.Key).DefaultIfEmpty(-1).First();
        if (standIn < 0)
        {
            var first = places.Count > 0 ? places[0] : (X: 0, Y: 0, Dir: 1);
            int once = head != L2EventBlocks.SceneList ? L2Cutscene.OnceFlag(script) : -1;
            standIn = L2Cutscene.AddCast(rom, map, 0, once, first.X, first.Y, hidden: true);
            if (Fresh(rom, map, head, id) is not { } again) throw new InvalidOperationException("the event went missing after the look-alike was added.");
            (entry, script) = again;
        }
        int k = 0, changed = 0;
        for (int i = 0; i < script.Steps.Count; i++)
        {
            var step = script.Steps[i];
            if (!LeaderVanishes(step)) continue;
            var (x, y, dir) = k < places.Count ? places[k] : (0, 0, 1);
            k++;
            // shown first: the game's character commands skip a hidden character and move the last one found instead
            var steps = new[]
            {
                new L2Step { Bytes = new byte[] { 0x2D, (byte)standIn } },
                new L2Step { Bytes = new byte[] { 0x2F, (byte)standIn, (byte)x, (byte)y } },
                new L2Step { Bytes = new byte[] { 0x31, (byte)standIn, (byte)(dir + 1) } },
                new L2Step { Bytes = new byte[] { 0x2E, 0x00 } },
                new L2Step { Bytes = new byte[] { step.Bytes[0], (byte)standIn } },
            };
            Retarget(script, step, steps[0]);
            script.Steps.RemoveAt(i);
            script.Steps.InsertRange(i, steps);
            i += steps.Length - 1;
            changed++;
        }
        L2EventBlocks.Save(rom, map, entry, script);
        notes.Add($"Maxim flickering away ({changed} step{(changed > 1 ? "s" : "")}) is now played by character {standIn - 0x4F}, which looks like him: it's put on his tile and shown, " +
                  "Maxim is hidden, then it flickers away (the game frees the leader's place when he does it himself, and he turns up on another tile when the event ends).");
        return notes;
    }

    // the map's "on entering" event going to a scene of this map that isn't there any more (left over from a scene
    // deleted before deleting took its steps along): the game hangs on entering, black (checked in the game on the
    // Jeros' Story F3, again 2026-11-23). those steps come out. the game's own maps have no go-to to a missing scene.
    // returns what it did
    public static List<string> LeftoverStarters(RomBuffer rom, int map)
    {
        var notes = new List<string>();
        int block = L2Events.Block(rom, map);
        if (block < 0) return notes;
        var lists = L2EventBlocks.ReadLists(rom, block);
        if (lists.FirstOrDefault(e => e.Head == L2EventBlocks.GameList && e.Id == 1) is not { } enter) return notes;
        var scenes = lists.Where(e => e.Head == L2EventBlocks.SceneList).Select(e => e.Id).ToHashSet();
        L2EventScript script;
        try { script = L2EventScript.Read(rom, block + enter.Offset, block); } catch (Exception) { return notes; }
        if (script.Problem != null) return notes;
        var gone = script.Steps.Where(s => Is(s, 0x16, 4) && s.Bytes[1] == map && s.Bytes[2] != 0 && !scenes.Contains(s.Bytes[2])).Select(s => (int)s.Bytes[2]).Distinct().ToList();
        foreach (int scene in gone)
            if (L2Cutscene.RemoveStarter(rom, map, scene))
                notes.Add($"The map's \"on entering\" event went to scene {scene:X2}, which isn't there any more (the game would hang on a black screen every time the party enters): those steps came out.");
        return notes;
    }

    // camera steps (41) that scroll "at once" (speed 0), as file offsets of their speed byte, every map. the game never
    // does it (its 263 camera steps scroll at 1, 2 or 4): the map isn't drawn where the camera lands and old rows stay
    // on the screen (checked in the game 2026-12-01, Artemis' map 98 after a battle). test starts (scenes F0 up) too
    public static List<(int Map, int At)> InstantCameras(RomBuffer rom)
    {
        var found = new List<(int, int)>();
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            int block = L2Events.Block(rom, map);
            if (block < 0) continue;
            List<L2EventBlocks.Entry> lists;
            try { lists = L2EventBlocks.ReadLists(rom, block); } catch (Exception) { continue; }
            foreach (var e in lists.Where(e => e.IsScript))
            {
                L2EventScript script;
                try { script = L2EventScript.Read(rom, block + e.Offset, block); } catch (Exception) { continue; }
                foreach (var step in script.Steps)
                    if (Is(step, 0x41, 3) && L2EventCommands.CameraForm(step.Bytes) != 4 && L2EventCommands.SafeCameraSpeed(step.Bytes[1] & 0x0F) != (step.Bytes[1] & 0x0F) && step.At > 0 && !found.Contains((map, step.At + 1)))
                        found.Add((map, step.At + 1));
            }
        }
        return found;
    }

    // gives those camera steps a speed that lands (same size, written in place). returns the maps changed
    public static List<int> FixInstantCameras(RomBuffer rom)
    {
        var maps = new List<int>();
        foreach (var (map, at) in InstantCameras(rom))
        {
            int b = rom.ReadByte(at);
            rom.WriteByte(at, (byte)((b & 0xF0) | L2EventCommands.SafeCameraSpeed(b & 0x0F)));
            if (!maps.Contains(map)) maps.Add(map);
        }
        return maps;
    }

    // true if FixArrivals has something to do
    public static bool ArrivalTroubles(RomBuffer rom, int map, IEnumerable<L2Step> steps) =>
        steps.Any(step => Is(step, 0x16, 4) && step.Bytes[1] != map && step.Bytes[1] >= 2 && L2Cutscene.CheckArrival(rom, step.Bytes[1], step.Bytes[2]) is L2Cutscene.ArrivalTrouble.NoScene or L2Cutscene.ArrivalTrouble.NoFadeIn);

    // "Go to another map" steps that would leave the screen black for good (checked in the game 2026-11-18): a map with
    // no such scene gets one made that shows Maxim and fades in, a scene that never fades in gets the fade in at its
    // top. only maps other than map (the open event's own map would move under it). returns what it did
    public static List<string> FixArrivals(RomBuffer rom, int map, IEnumerable<L2Step> steps)
    {
        var notes = new List<string>();
        foreach (var step in steps)
        {
            if (!Is(step, 0x16, 4) || step.Bytes[1] == map || step.Bytes[1] < 2) continue;
            int to = step.Bytes[1], scene = step.Bytes[2];
            switch (L2Cutscene.CheckArrival(rom, to, scene))
            {
                case L2Cutscene.ArrivalTrouble.NoScene:
                    try
                    {
                        int made = L2Cutscene.MakeArrivalScene(rom, to);
                        var bytes = (byte[])step.Bytes.Clone();
                        bytes[2] = (byte)made;
                        step.Bytes = bytes;
                        notes.Add($"Map {to:X2} had no scene {scene:X2} to arrive in (the screen would stay black): scene {made:X2} was made there (it shows Maxim and fades in) and the step goes to it.");
                    }
                    catch (Exception ex) { notes.Add($"(Map {to:X2} has no scene {scene:X2} to arrive in, and one couldn't be made: {ex.Message})"); }
                    break;
                case L2Cutscene.ArrivalTrouble.NoFadeIn:
                    try
                    {
                        L2Cutscene.AddFadeIn(rom, to, scene);
                        notes.Add($"Scene {scene:X2} of map {to:X2} never faded the screen in (it would stay black after the map change): Show Maxim, Fade in and Wait for the fade were put at its top.");
                    }
                    catch (Exception ex) { notes.Add($"(Scene {scene:X2} of map {to:X2} never fades the screen in, and the fade in couldn't be added: {ex.Message})"); }
                    break;
            }
        }
        return notes;
    }
}
