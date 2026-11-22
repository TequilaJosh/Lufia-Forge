namespace LufiaForge.Core.Lufia2.Randomizer;

// open world hint shop: a seller by iris in elcid trades a hint for a dragon egg. its hints are plain (which guardian
// holds what), keys and tools first, then heroes, then capsule monsters. "hear them again" goes over the ones bought.
// a counter nobody uses keeps how many were bought (09 in the game). the idea of a hint shop paid in eggs comes from
// abyssonym's Terror Wave, the event and words are lufia forge's own
public static partial class L2Randomizer
{
    private const int DragonEgg = 0x2B, SellerSprite = 0x19;

    private static void HintShop(RomBuffer rom, L2RandomizerOptions options, List<Placed> placed, Catalog catalog,
        List<L2Battle.Monster> monsters, L2RandomizerReport report)
    {
        var rng = new Rng(options.Seed, "hint shop");
        var targets = HintTargets(rom, placed, catalog);
        if (targets.Count == 0) return;
        int counter = FreeCounter(rom);
        if (counter < 0) throw new InvalidOperationException("every event counter is in use, so the shop can't count what it sold.");

        // what's for sale: keys and tools, then heroes, then capsule monsters, each kind in a random order. as many as
        // there are eggs to buy them with (at least 8)
        var sale = new List<HintTarget>();
        foreach (var weight in targets.Select(t => t.Weight).Distinct().OrderByDescending(w => w))
        {
            var kind = targets.Where(t => t.Weight == weight).ToList();
            rng.Shuffle(kind);
            sale.AddRange(kind);
        }
        int eggs = 0;
        for (int map = 2; map < L2Maps.Count(rom); map++)
            try { eggs += L2Chests.Read(rom, map).Count(c => c.Item == DragonEgg); } catch (Exception) { }
        sale = sale.Take(Math.Max(8, eggs)).ToList();
        var hints = sale.Select(ShopHint).ToList();

        string ShopHint(HintTarget t)
        {
            var p = t.Holder;
            string place = L2Maps.Name(rom, p.Room.Map).Trim();
            string sentence;
            if (place.Length > 0 && char.IsUpper(place[0]) && !place.Contains('~')) sentence = $"{t.Subject} is held by the guardian in {place}.";
            else
            {
                // a garbled name: the guardian and what the place looks like
                var boss = L2Encounters.StoryBattle(rom, p.Battle).Where(s => s.Monster != 0xFF && s.Monster < monsters.Count)
                    .Select(s => monsters[s.Monster].Name.Trim()).FirstOrDefault(n => n.Length > 0) ?? "a guardian";
                int bg = MapBackground(rom, p.Room.Map);
                sentence = $"{t.Subject} is held by {boss}, {(bg >= 0 && bg < BgClues.Length ? BgClues[bg] : "somewhere far")}.";
            }
            return char.ToUpperInvariant(sentence[0]) + sentence[1..];
        }

        // the event. flag FF says "going over the old ones" (the egg check uses it too, then it's put off)
        var end = End();
        var nothing = Says("Come back any time.", ends: true);
        var soldOut = Says("I have nothing more to tell you.", ends: true);
        var noEgg = Says("You have no Dragon egg. Come back with one.", ends: true);
        var none = Says("You haven't bought a hint from me yet.", ends: true);
        var listEnd = IfFlag(0xFF, false, end);
        // hint k: in the list while counter >= k, said when going over them all or when it's the one just bought
        var heads = new L2Step[hints.Count + 1];
        heads[hints.Count] = listEnd;
        var list = new List<L2Step>();
        for (int k = hints.Count - 1; k >= 0; k--)
        {
            var say = Says($"{k + 1}. {hints[k]}");
            var part = new List<L2Step>
            {
                CounterIs(counter, 5, k + 1, listEnd),        // fewer than k + 1 bought: done
                IfFlag(0xFF, true, say[0]),
                CounterIs(counter, 1, k + 1, heads[k + 1]),   // not the one just bought
            };
            part.AddRange(say);
            part.Add(Goto(heads[k + 1]));
            heads[k] = part[0];
            list.InsertRange(0, part);
        }

        var buy = new List<L2Step>
        {
            CounterIs(counter, 2, hints.Count, soldOut[0]),
            Cmd(0xAB, 0x01),
            IfFlag(0xFF, false, noEgg[0]),
            Cmd(0x24 + (DragonEgg >> 8), DragonEgg & 0xFF, 1),
            Cmd(0x1E, counter, 1),
            FlagOff(0xFF),
        };
        buy.AddRange(Says("A fine egg. Listen well."));
        buy.Add(Goto(heads[0]));
        var again = new List<L2Step> { CounterIs(counter, 0, 0, none[0]), FlagOn(0xFF), Goto(heads[0]) };

        var talk = new List<L2Step>();
        talk.AddRange(Says("I know what every guardian keeps. One Dragon egg buys a hint."));
        talk.Add(Say("What will it be?"));
        talk.Add(Choose("Buy a hint.\nHear my hints again.\nNothing.", buy[0], again[0], nothing[0]));
        talk.AddRange(nothing);
        talk.AddRange(buy);
        talk.AddRange(again);
        talk.AddRange(list);
        talk.Add(listEnd);
        talk.Add(FlagOff(0xFF));
        talk.AddRange(Says("That is all you have bought from me.", ends: true));
        talk.AddRange(soldOut);
        talk.AddRange(noEgg);
        talk.AddRange(none);
        talk.Add(end);

        // by iris, on the other side of the start
        var points = L2StoryClear.PresetPoints(rom, Elcid);
        var (px, py) = (points[0].X, points[0].Y);
        int seller = StandingCharacter(rom, Elcid, px - 1, py - 1, SellerSprite);
        AddTalk(rom, Elcid, seller, talk);

        report.Summary.Add($"Hint shop: a seller beside Iris in Elcid trades a hint for each Dragon egg ({hints.Count} hints, keys and tools first, then heroes, then capsule monsters).");
        report.Spoiler.Add("Hint shop (in the order they're sold):");
        report.Spoiler.AddRange(hints.Select((h, k) => $"  {k + 1}. {h}"));
    }

    // a command 14 check of a counter (op: 0 is, 1 is not, 2 at least, 3 at most, 4 more than, 5 less than) that goes
    // to "to" when it holds
    private static L2Step CounterIs(int counter, int op, int value, L2Step to) =>
        Jump(new byte[] { 0x14, (byte)(0x10 | op), (byte)counter, (byte)value, 0x20, 0, 0, 0xFF }, to);

    // a question of 2 or 3 answers (each a line), after a speech box
    private static L2Step Choose(string answers, params L2Step[] to)
    {
        var bytes = new byte[2 + 2 * to.Length];
        bytes[0] = 0x10; bytes[1] = (byte)to.Length;
        var step = new L2Step { Bytes = bytes, IsText = true, Text = "[08]" + answers, End = 0x0B, OriginalEnd = 0xFF, OriginalText = "\u0001" };
        foreach (var t in to) step.Jumps.Add(new L2Jump { Step = t });
        return step;
    }

    // an event counter no script of the rom touches (09 first: the game never uses it; 0F is the worlds', 10-1F the
    // extra flags'), or -1
    private static int FreeCounter(RomBuffer rom)
    {
        var used = new HashSet<int>();
        void Look(L2EventScript script)
        {
            foreach (var s in script.Steps.Where(s => !s.IsText))
            {
                if (s.Op is 0x1D or 0x1E or 0x1F or 0x12 && s.Bytes.Length > 1) used.Add(s.Bytes[1]);
                if (s.Op == 0x14)
                    foreach (var check in L2Conditions.Parse(s.Bytes).Where(c => c.Kind == L2Conditions.KCounter && c.At + 1 < s.Bytes.Length))
                        used.Add(s.Bytes[check.At + 1]);
            }
        }
        var blocks = new HashSet<int>();
        for (int map = 0; map < L2Maps.Count(rom); map++)
        {
            try { int init = L2EventBlocks.InitScript(rom, map); Look(L2EventScript.Read(rom, init, L2EventBlocks.InitBase(init))); } catch (Exception) { }
            int block = L2Events.Block(rom, map);
            if (block < 0 || !blocks.Add(block)) continue;
            try { foreach (var e in L2EventBlocks.ReadLists(rom, block).Where(e => e.IsScript)) Look(L2EventScript.Read(rom, block + e.Offset, block)); } catch (Exception) { }
        }
        return new[] { 0x09, 0x0E, 0x0D, 0x0C, 0x0B, 0x0A, 0x08, 0x07, 0x06, 0x05, 0x04, 0x03, 0x02, 0x01 }.FirstOrDefault(c => !used.Contains(c), -1);
    }
}
