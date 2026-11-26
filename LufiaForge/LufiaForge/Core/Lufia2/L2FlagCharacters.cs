namespace LufiaForge.Core.Lufia2;

// characters that should appear in the middle of an event. a map's start-up script only runs when the map loads, so
// "add character N only if story flag X is on" there, with an event of the same map that turns X on and then moves
// or talks through N, leaves the event working on a character that isn't on the map (it shows up only after the map
// loads again). FixMap makes the start-up script add N either way: with its own sprite while X is on, and with sprite
// FE (an event object: there, but nothing drawn) while X is off; the event gives N its sprite back ("looks like", 34)
// right after turning X on. hiding it at load (2E in the start-up script) doesn't work: the character never gets set
// up at all, and the game's own start-up scripts never hide anyone (checked in BizHawk 2026-11-22 with Artemis's
// project: Idura on map 89, tied to flag E0)
public static class L2FlagCharacters
{
    // a character the start-up script adds only while a story flag is on: its add step, the check in front of it
    private sealed record Tied(int Character, int Flag, L2Step Check, L2Step Add)
    {
        public int Sprite => Add.Bytes[2];
    }

    // rewrites what needs it on the map, and says what it did (empty when nothing needed it)
    public static List<string> FixMap(RomBuffer rom, int map)
    {
        var notes = new List<string>();
        int init = L2EventBlocks.InitScript(rom, map);
        if (init < 0) return notes;
        var start = L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init));
        if (start.Problem != null) return notes;
        var tied = TiedCharacters(start);
        if (tied.Count == 0) return notes;

        // the map's other events: one that turns the flag on and then uses the character before showing it
        var needed = new HashSet<Tied>();
        int block = L2Events.Block(rom, map);
        foreach (var entry in L2EventBlocks.ReadLists(rom, block).Where(e => e.IsScript).ToList())
        {
            // read again each time: a save before may have moved the map's events
            var fresh = L2EventBlocks.ReadLists(rom, L2Events.Block(rom, map)).FirstOrDefault(e => e.IsScript && e.Head == entry.Head && e.Id == entry.Id);
            if (fresh == null) continue;
            int at = L2Events.Block(rom, map);
            L2EventScript script;
            try { script = L2EventScript.Read(rom, at + fresh.Offset, at); } catch { continue; }
            if (script.Problem != null) continue;
            bool changed = false;
            foreach (var t in tied)
            {
                int on = script.Steps.FindIndex(s => !s.IsText && L2ExtraFlags.Of(s.Bytes) == (L2ExtraFlags.Use.On, t.Flag));
                if (on < 0) continue;
                int use = -1;
                for (int i = on + 1; i < script.Steps.Count && use < 0; i++)
                {
                    var s = script.Steps[i];
                    if (!s.IsText && s.Bytes.Length >= 3 && s.Bytes[0] == 0x34 && s.Bytes[1] == t.Character) break;   // given a look already
                    if (Uses(s, t.Character)) use = i;
                }
                if (use < 0) continue;
                script.Steps.Insert(on + 1, new L2Step { Bytes = new byte[] { 0x34, (byte)t.Character, (byte)t.Sprite } });
                needed.Add(t);
                changed = true;
                notes.Add($"Event {fresh.Id:X2} turns story flag {t.Flag:X2} on and then uses character {t.Character - 0x4F}, which the start-up script adds only while that flag is on (it only runs when the map loads): \"Character {t.Character - 0x4F} looks like sprite {t.Sprite:X2}\" was put right after the flag goes on.");
            }
            if (changed) L2EventBlocks.Save(rom, map, fresh, script);
        }
        if (needed.Count == 0) return notes;

        // the start-up script: the check's "if not" goes to an add with sprite FE, the add with the sprite jumps past it
        init = L2EventBlocks.InitScript(rom, map);
        start = L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init));
        if (start.Problem != null) return notes;
        foreach (var t in TiedCharacters(start).Where(t => needed.Any(n => n.Character == t.Character && n.Flag == t.Flag)))
        {
            int addAt = start.Steps.IndexOf(t.Add);
            var after = start.Steps[addAt + 1];
            var past = new L2Step { Bytes = new byte[] { 0x1C, 0x00, 0x00 } };
            past.Jumps.Add(new L2Jump { Step = after });
            var unseen = new L2Step { Bytes = new byte[] { 0x68, (byte)t.Character, 0xFE } };
            t.Check.Jumps[0].Step = unseen;
            start.Steps.InsertRange(addAt + 1, new[] { past, unseen });
            notes.Add($"The start-up script now adds character {t.Character - 0x4F} while story flag {t.Flag:X2} is off too, as an event object (sprite FE: it's there but nothing is drawn), so the event has it to work with.");
        }
        L2EventBlocks.SaveInit(rom, map, start);
        return notes;
    }

    // "only if flag X is on" in front of an add: a check (14) "flag X on, if not go to" / "flag X off, if so go to",
    // or "if flag X is off, go to" (6A), jumping to the step right after the add
    private static List<Tied> TiedCharacters(L2EventScript script)
    {
        var list = new List<Tied>();
        for (int i = 0; i + 2 < script.Steps.Count; i++)
        {
            var check = script.Steps[i];
            var add = script.Steps[i + 1];
            if (check.IsText || add.IsText || add.Bytes.Length < 3 || add.Bytes[0] != 0x68) continue;
            if (check.Jumps.Count != 1 || check.Jumps[0].Step != script.Steps[i + 2]) continue;
            int flag = OnlyWhenOn(check.Bytes);
            if (flag >= 0) list.Add(new Tied(add.Bytes[1], flag, check, add));
        }
        return list;
    }

    // the flag a step lets past only while it's on, or -1
    private static int OnlyWhenOn(byte[] bytes)
    {
        var (use, flag) = L2ExtraFlags.Of(bytes);
        if (use == L2ExtraFlags.Use.IfOff) return flag;
        if (bytes.Length == 0 || bytes[0] != 0x14) return -1;
        var checks = L2Conditions.Parse(bytes);
        if (checks.Count != 2 || checks[0].Kind != L2Conditions.KFlag || (checks[0].Code & 0x80) != 0) return -1;
        bool off = (checks[0].Code & 1) != 0;
        bool goIfNot = checks[1].Kind == L2Conditions.KIfFalse;
        if (off == goIfNot) return -1;   // "on, if not go to" or "off, if so go to"
        int value = bytes[checks[0].At + 1];
        return (checks[0].Code & L2ExtraFlags.CheckBit) != 0 ? L2ExtraFlags.First + value : value;
    }

    // the step works on the character: one of its fields names it, or the character says the text
    private static bool Uses(L2Step step, int character)
    {
        if (step.IsText) return step.Bytes.Length >= 2 && step.Bytes[0] == 0x13 && step.Bytes[1] == character;
        var def = L2EventCommands.Find(step.Bytes[0]);
        if (def == null) return false;
        var fields = def.ParamsFor?.Invoke(step.Bytes) ?? def.Params;
        return fields.Any(p => p.Kind is L2Kind.Who or L2Kind.WhoOrAll && p.Get(step.Bytes) == character);
    }
}
