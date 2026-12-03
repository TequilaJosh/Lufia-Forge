using System.Text.RegularExpressions;

namespace LufiaForge.Core.Lufia2.Randomizer;

// open world hints: townspeople who only chat (their talk is just speech, nothing else) say where a key, a field tool,
// a hero or a capsule monster is. the clue is vague most of the time: the guardian that holds it, a monster that lives
// there, what the place looks like (its battle background), how strong its monsters are, now and then the place's name.
// the idea of townspeople with hints comes from abyssonym's Terror Wave, the clues and words are lufia forge's own
public static partial class L2Randomizer
{
    // a reward to hint at, and how often (keys and tools most, then heroes, then capsule monsters)
    private sealed record HintTarget(string Subject, Placed Holder, int Weight);

    // what the battle backgrounds (L2Gfx.BgNames) look like, in a few words
    private static readonly string[] BgClues =
    {
        "out in the sand", "deep in a dark cave", "close to the water", "out at sea", "out on the grass", "in a shrine",
        "in a mossy cave", "up on a mountain", "in a tower", "in old brick halls", "in a green hall", "in a cave",
        "in a cave", "in a wet cave", "in a cave", "in a wet cave", "in a cave", "in a cave full of vines",
        "in a hot place", "in a hot place", "deep in a dark cave", "in a tower", "in a hall of pillars", "in a green hall",
    };

    private static readonly string[] HintOpeners = { "They say ", "I heard ", "Word is, ", "Someone told me ", "Rumor has it ", "" };

    private static void GiveHints(RomBuffer rom, L2RandomizerOptions options, List<Placed> placed, Catalog catalog,
        List<L2Battle.Monster> monsters, L2RandomizerReport report)
    {
        // its own random numbers, so hints on or off doesn't change the rest of the seed
        var rng = new Rng(options.Seed, "hints");
        var targets = HintTargets(rom, placed, catalog);
        if (targets.Count == 0) return;

        // who can say them: talk events of plain speech only. events that share a script share the hint
        var talkers = new List<(int Map, List<L2EventBlocks.Entry> Entries)>();
        var blocks = new HashSet<int>();
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            int block = L2Events.Block(rom, map);
            // maps that share a block: once
            if (block < 0 || !blocks.Add(block)) continue;
            try
            {
                foreach (var same in L2EventBlocks.ReadLists(rom, block).Where(e => e.Head == L2EventBlocks.TalkList).GroupBy(e => e.Offset))
                    if (JustTalk(L2EventScript.Read(rom, block + same.Key, block))) talkers.Add((map, same.ToList()));
            }
            catch (Exception) { }
        }
        if (talkers.Count == 0) throw new InvalidOperationException("nobody in this ROM just chats, so there's nobody to give hints.");

        // every target at least once (while there are people), the rest by weight
        var said = new List<HintTarget>();
        var first = targets.OrderByDescending(t => t.Weight).ThenBy(_ => rng.Next(1000)).ToList();
        int total = targets.Sum(t => t.Weight);
        for (int i = 0; i < talkers.Count; i++)
        {
            if (i < first.Count) { said.Add(first[i]); continue; }
            int roll = rng.Next(total);
            said.Add(targets.First(t => (roll -= t.Weight) < 0));
        }
        rng.Shuffle(said);

        int given = 0;
        var lines = new List<(string Place, string Hint)>();
        // the same hint once in the whole game, a thing once per map (while there's something else to say)
        var used = new HashSet<string>();
        foreach (var map in talkers.Select(t => t.Map).Distinct())
        {
            var scripts = new Dictionary<L2EventBlocks.Entry, L2EventScript>();
            var mapLines = new List<(string Place, string Hint)>();
            var here = new HashSet<HintTarget>();
            int block = L2Events.Block(rom, map);
            for (int i = 0; i < talkers.Count; i++)
            {
                if (talkers[i].Map != map) continue;
                var target = said[i];
                string sentence = HintSentence(rom, rng, target, monsters);
                for (int tries = 0; tries < 12 && (used.Contains(sentence) || here.Contains(target)); tries++)
                {
                    // a few other clues first, then another thing
                    if (tries >= 4 || here.Contains(target)) target = rng.Pick(targets.Where(t => !here.Contains(t)).DefaultIfEmpty(target).ToList());
                    sentence = HintSentence(rom, rng, target, monsters);
                }
                used.Add(sentence);
                here.Add(target);
                string opener = rng.Pick(HintOpeners);
                // "the" starts the sentence: a capital then
                string hint = opener.Length > 0 ? opener + sentence : char.ToUpperInvariant(sentence[0]) + sentence[1..];
                var script = L2EventScript.New(block);
                script.Steps.Clear();
                script.Steps.AddRange(Says(hint, ends: true));
                foreach (var e in talkers[i].Entries) scripts[e] = script;
                mapLines.Add((PlaceName(rom, map), hint));
            }
            try
            {
                L2EventBlocks.SaveAll(rom, map, scripts);
                given += mapLines.Count;
                lines.AddRange(mapLines);
            }
            catch (Exception ex) { report.Skipped.Add($"Hints: the people of {PlaceName(rom, map)} keep their own talk ({ex.Message})"); }
        }
        if (given == 0) throw new InvalidOperationException("no map took the hints.");
        report.Summary.Add($"Hints: {given} townspeople tell where the keys, tools, heroes and capsule monsters are (most of the time not in so many words).");
        foreach (var (place, hint) in lines) report.Add(L2RandomizerReport.Hints, place, hint);
    }

    // what a hint can be about: what the guardians give
    private static List<HintTarget> HintTargets(RomBuffer rom, List<Placed> placed, Catalog catalog)
    {
        var targets = new List<HintTarget>();
        foreach (var p in placed)
        {
            foreach (var (item, _) in p.Gives) targets.Add(new($"the {catalog.Items[item].Name.Trim()}", p, 3));
            if (p.Hero >= 0) targets.Add(new(L2Rom.Heroes[p.Hero], p, 2));
            if (p.Capsule >= 0) targets.Add(new($"the capsule monster {CapsuleName(rom, p.Capsule)}", p, 1));
        }
        return targets;
    }

    // a talk event that only speaks: speech boxes (08, no questions, no jumps) and maybe an end
    private static bool JustTalk(L2EventScript script) =>
        script.Problem == null && script.Steps.Count > 0
        && script.Steps.All(s => s.Jumps.Count == 0 && (s.IsText ? s.Op == 0x08 : s.Op == 0x00))
        && script.Steps.Any(s => s.IsText);

    // one hint without its opener: "the cloud key is where lizardmen roam."
    private static string HintSentence(RomBuffer rom, Rng rng, HintTarget target, List<L2Battle.Monster> monsters)
    {
        var p = target.Holder;
        var clues = new List<(string Text, int Weight)>();
        string place = Regex.Replace(L2Maps.Name(rom, p.Room.Map).Trim(), @"\s+(B\d+|\d+F|F\d+)$", "");
        // a few of the game's names are garbled ("rdi-ei Castle"): those aren't said
        if (place.Length > 0 && char.IsUpper(place[0]) && !place.Contains('~')) clues.Add(($"somewhere in {place}", 2));
        var boss = L2Encounters.StoryBattle(rom, p.Battle).Where(s => s.Monster != 0xFF && s.Monster < monsters.Count)
            .Select(s => monsters[s.Monster]).OrderByDescending(m => m.Level).FirstOrDefault();
        if (boss != null && boss.Name.Trim().Length > 0) clues.Add(($"guarded by {boss.Name.Trim()}", 2));
        var dwellers = MapMonsterNames(rom, p.Room.Map, monsters);
        if (dwellers.Count > 0) clues.Add(($"where {Plural(rng.Pick(dwellers))} roam", 3));
        int bg = MapBackground(rom, p.Room.Map);
        if (bg >= 0 && bg < BgClues.Length) clues.Add((BgClues[bg], 2));
        clues.Add(($"where the monsters are about level {Math.Max(5, (int)Math.Round(p.Level / 5.0) * 5)}", 1));

        int roll = rng.Next(clues.Sum(c => c.Weight));
        string clue = clues.First(c => (roll -= c.Weight) < 0).Text;
        return $"{target.Subject} is {clue}.";
    }

    // the names of the monsters a map's battles have
    private static List<string> MapMonsterNames(RomBuffer rom, int map, List<L2Battle.Monster> monsters)
    {
        var names = new List<string>();
        var (at, length) = L2Encounters.MapList(rom, map);
        for (int i = 0; i < length; i++)
        {
            int group = rom.ReadByte(at + i);
            if (group == 0xFF || group >= L2Encounters.GroupCount) break;
            foreach (int m in L2Encounters.Group(rom, group))
                if (m != 0xFF && m < monsters.Count && monsters[m].Name.Trim().Length > 0) names.Add(monsters[m].Name.Trim());
        }
        return names.Distinct().ToList();
    }

    // the battle background a map's start-up script sets (74 bg), or -1
    private static int MapBackground(RomBuffer rom, int map)
    {
        try
        {
            int init = L2EventBlocks.InitScript(rom, map);
            var step = L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init)).Steps.FirstOrDefault(s => !s.IsText && s.Op == 0x74 && s.Bytes.Length > 1);
            return step?.Bytes[1] ?? -1;
        }
        catch (Exception) { return -1; }
    }

    // jelly -> jellies, lizardman -> lizardmen, box -> boxes
    private static string Plural(string name)
    {
        if (name.EndsWith("man")) return name[..^3] + "men";
        if (name.EndsWith("y") && name.Length > 1 && !"aeiou".Contains(char.ToLowerInvariant(name[^2]))) return name[..^1] + "ies";
        if (name.EndsWith("s") || name.EndsWith("x") || name.EndsWith("z") || name.EndsWith("sh") || name.EndsWith("ch")) return name + "es";
        return name + "s";
    }
}
