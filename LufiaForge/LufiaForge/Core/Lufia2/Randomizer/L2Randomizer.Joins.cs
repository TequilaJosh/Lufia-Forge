namespace LufiaForge.Core.Lufia2.Randomizer;

// the story with the heroes in a random order (not the open world, it has its own): each hero's place in the story
// goes to another hero. maxim's place is the start, so the game starts with whoever got it, and the one in tia's place
// joins at the lake cave. every step that names a hero follows: joins and leaves (2B / 2C), lines spoken as a hero
// (61-67), the party characters a cutscene moves (actor ids 0-6 are heroes 0-6, the game finds them by hero number),
// stats, IP, spells and gear. the "in the party" flags 02-07 are set by the events themselves, so they stay with the
// place. the texts still say the old names. the one in a place joins at that place's level
public static partial class L2Randomizer
{
    private static void ShuffleJoins(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "joins");
        // place -> hero
        var order = Enumerable.Range(0, 7).ToList();
        for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
        int changed = RemapHeroes(rom, order);

        // levels: the hero in a place starts at that place's level (the new game sets the stats from the level, joining
        // only adds them to the party)
        var start = L2Characters.ReadStart(rom);
        var levels = start.Heroes.Select(h => h.Level).ToArray();
        for (int place = 0; place < 7; place++)
        {
            var record = start.Heroes[order[place]];
            record.Level = Math.Clamp(levels[place], 1, L2Characters.MaxLevelOf(rom));
            record.Exp = record.Level <= 1 ? 0 : L2Characters.ExpNeeded(rom, order[place], record.Level - 1);
            L2Characters.WriteRecord(rom, record);
        }

        // the new game's party: whoever has maxim's place
        int lead = order[0];
        if (lead != 0)
        {
            var newGame = L2Characters.ReadStart(rom);
            for (int i = 0; i < 4; i++) if (newGame.Party[i] == 0) newGame.Party[i] = lead;
            L2Characters.WriteStart(rom, newGame);
            LeadFromTheStart(rom, lead);
        }

        report.Summary.Add($"Heroes join in a random order: the game starts with {L2Rom.Heroes[lead]}, and each hero joins in another's place (the texts still say the old names).");
        for (int place = 0; place < 7; place++)
            report.Add(L2RandomizerReport.Heroes, "Who joins where", place == 0 ? "Maxim's place (the start)" : $"{L2Rom.Heroes[place]}'s place", L2Rom.Heroes[order[place]]);
        if (changed == 0) report.Skipped.Add("Hero order: no step names a hero (the project's events are its own)");
    }

    // every script of every map (start-up scripts and events): hero h becomes order[h]. only bytes that name a hero
    // change, nothing moves, so they're written in place. returns the steps changed
    public static int RemapHeroes(RomBuffer rom, IReadOnlyList<int> order)
    {
        int Map(int hero) => hero is >= 0 and < 7 ? order[hero] : hero;
        var done = new HashSet<int>();
        int changed = 0;
        void Remap(L2EventScript script)
        {
            if (script.Problem != null) return;
            foreach (var step in script.Steps)
            {
                // a step shared by two scripts (or read twice) is changed once
                if (step.At < 0 || step.Bytes.Length == 0 || !done.Add(step.At)) continue;
                var bytes = (byte[])step.Bytes.Clone();
                int op = bytes[0];
                if (op is >= 0x61 and <= 0x67)
                {
                    // a line spoken as a hero: the opener names the hero
                    int hero = L2EventCommands.SpeakerOf61[op - 0x61];
                    bytes[0] = (byte)(0x61 + Array.IndexOf(L2EventCommands.SpeakerOf61, Map(hero)));
                }
                else if (!step.IsText && L2EventCommands.Find(op) is { } def)
                {
                    foreach (var field in def.FieldsFor(step.Bytes))
                    {
                        if (field.Kind is not (L2Kind.Hero or L2Kind.Who) || field.Rebuild != null || field.JumpIndex >= 0) continue;
                        int value;
                        try { value = field.Get(step.Bytes); } catch (Exception) { continue; }
                        if (value is >= 0 and < 7) field.Set(bytes, Map(value));
                    }
                }
                if (bytes.SequenceEqual(step.Bytes)) continue;
                rom.WriteBytes(step.At, bytes);
                changed++;
            }
        }
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            try
            {
                int init = L2EventBlocks.InitScript(rom, map);
                Remap(L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init)));
            }
            catch (Exception) { }
            int block;
            try { block = L2Events.Block(rom, map); } catch (Exception) { continue; }
            if (block < 0) continue;
            List<L2EventBlocks.Entry> lists;
            try { lists = L2EventBlocks.ReadLists(rom, block); } catch (Exception) { continue; }
            foreach (var entry in lists.Where(e => e.IsScript))
            {
                try { Remap(L2EventScript.Read(rom, block + entry.Offset, block)); } catch (Exception) { }
            }
        }
        return changed;
    }

    // a new game always walks maxim on the map ($0926 set to 00 by the reset): the new game's first scene puts the
    // leader in the walking party and takes maxim out (2B on a member only adds to it, 2C on a non-member only takes
    // out of it). with the game's own start that's map 03 scene 02, where a new game from the file select goes
    // (StartGame $83:ACEF has it in its code; map 02 scene 01 is the opening that the title screen interrupts, checked in the
    // game). a start moved by Game start or Test is its own scene. artea and lexis get poses for carrying and tools,
    // the world map the leader
    private static void LeadFromTheStart(RomBuffer rom, int lead)
    {
        L2Sprites.GivePoses(rom, lead);
        L2Sprites.SetWorldWalker(rom, lead);
        var (map, scene, point) = L2MapEdit.NewGame(rom);
        if ((map, scene, point) == (0x02, 0x01, 0x06)) (map, scene) = (0x03, 0x02);
        int block = L2Events.Block(rom, map);
        var entry = L2EventBlocks.ReadLists(rom, block).FirstOrDefault(e => e.Head == L2EventBlocks.SceneList && e.Id == scene)
            ?? throw new InvalidOperationException($"the new game's scene {scene:X2} of map {map:X2} isn't there.");
        var script = L2EventScript.Read(rom, block + entry.Offset, block);
        if (script.Problem != null) throw new InvalidOperationException("the new game's first scene can't be changed: " + script.Problem);
        var first = new[] { new L2Step { Bytes = new byte[] { 0x2B, (byte)lead } }, new L2Step { Bytes = new byte[] { 0x2C, 0x00 } } };
        foreach (var other in script.Steps)
            foreach (var jump in other.Jumps)
                if (jump.Step == script.Steps[0]) jump.Step = first[0];
        script.Steps.InsertRange(0, first);
        L2EventBlocks.Save(rom, map, entry, script);
    }
}
