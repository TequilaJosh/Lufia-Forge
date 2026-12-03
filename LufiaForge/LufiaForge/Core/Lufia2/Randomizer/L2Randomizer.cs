namespace LufiaForge.Core.Lufia2.Randomizer;

// lufia 2's randomizer: monsters, items, spells, chests, shops, capsule monsters, heroes, the monsters of each map,
// the world map's entrances and an open world. the idea (and many of the choices: a "randomness" from 0 to 1, changes
// that keep near the game's own values, items swapped for ones of about the same worth) comes from abyssonym's Terror
// Wave randomizer; this is lufia forge's own code. it works through lufia forge's readers and writers, so it sees what
// a project added: monsters past the game's, moved tables, the fan hacks' banks, the 16 new statuses (given to
// monsters and equipment at random), more world maps, added maps.
//
// a run is fixed by its seed and settings: the same seed on the same rom gives the same game. things the story needs
// stay where they are: keys, dragon eggs, the treasure sword and the field tools (and their chests), story battles'
// monsters' places
public sealed class L2RandomizerOptions
{
    public string Seed { get; set; } = "";
    // how far things move from the game's values: 0 = hardly at all, 1 = wildly
    public double Randomness { get; set; } = 0.5;
    public bool Monsters { get; set; } = true;
    public bool Items { get; set; } = true;
    public bool Spells { get; set; } = true;
    public bool Chests { get; set; } = true;
    public bool Shops { get; set; } = true;
    public bool Capsules { get; set; } = true;
    public bool Heroes { get; set; } = true;
    public bool MapMonsters { get; set; } = true;
    public bool Entrances { get; set; }
    // the 16 new statuses (put in when the project doesn't have them): monsters' attacks cause them, monsters resist
    // them, weapons cause them, armor resists them
    public bool NewStatuses { get; set; } = true;
    public bool OpenWorld { get; set; }
    public bool StartWithAirship { get; set; }
    // the mini map and full-screen world map (L2MapScreens), put in when the project doesn't have them
    public bool MiniMap { get; set; }
    // how monsters walk on the maps
    public FieldMonsterMode FieldMonsters { get; set; }
    // armor, shields, helmets, rings and jewels go in other slots now and then
    public bool EquipSlots { get; set; }
    // every monster has 1 HP
    public bool OneHit { get; set; }
    // open world: any boss in any room, not one of about the room's strength
    public bool AnyBoss { get; set; }
    // open world: a guardian's stats (and EXP, gold) follow its room's strength
    public bool ScaleGuardians { get; set; } = true;
    // open world: the four sinistrals of the shrine of daos in a random order, so the last one may be any of them
    public bool ShuffleSinistrals { get; set; }
    // open world: keys and field tools are guardian rewards (a random tool to start with), placed so the game can be
    // finished
    public bool KeyLogic { get; set; } = true;
    // open world: the new game starts with a random hero, and maxim is one of the heroes a guardian frees. always on
    // since 2026-11-23 (the page has no box for it any more), off only for kits
    public bool RandomHero { get; set; } = true;
    // the story (not the open world): the heroes join in each other's places, the game starts with whoever has maxim's.
    // always on (no box on the page), off only for kits
    public bool ShuffleJoins { get; set; } = true;
    // open world: the seven capsule monsters are guardian rewards (their own spots stay empty)
    public bool CapsuleRewards { get; set; } = true;
    // open world: townspeople who only chat say where the keys, tools, heroes and capsule monsters are
    public bool Hints { get; set; } = true;
    // open world: a seller in elcid trades a hint for a dragon egg
    public bool HintShop { get; set; } = true;
    // open world: the song of the last battle
    public FinalSong FinalBattleSong { get; set; }
    // open world: the last battle with four random heroes
    public bool RandomFinalParty { get; set; }
    // gear trades IP attacks
    public bool IpAttacks { get; set; }
    // gear that changed a lot gets a ? at the end of its name
    public bool RiddlerNames { get; set; }
    // a bingo card beside the rom
    public bool Bingo { get; set; }
    // EXP and gold multiplied (1 = as they are)
    public int ExpTimes { get; set; } = 1;
    public int GoldTimes { get; set; } = 1;
    // no battles on the world map
    public bool NoWorldBattles { get; set; }
    // the songs: as they are, swapped within their kind, all mixed, songs from other games (MusicFolder)
    public MusicMode Music { get; set; }
    // monsters look like other monsters in battle
    public bool MonsterSprites { get; set; }
    // monsters get pictures from other games (SpritesFolder); wins over MonsterSprites
    public bool MonsterPictures { get; set; }
    // the folders of songs (.mml) and monster pictures (.png) from other games that come with lufia forge
    public string MusicFolder { get; set; } = "";
    public string SpritesFolder { get; set; } = "";
    // the heroes' looks on the map
    public HeroLookMode HeroLooks { get; set; }
    // armor and jewelry that cast attack spells when used in battle (and may break)
    public bool SpellGear { get; set; }
    // monsters cast other spells
    public bool MonsterSkills { get; set; }
    // some chests in dungeons start a battle when opened
    public bool MonsterChests { get; set; }
}

public enum FieldMonsterMode { AsTheyAre, Shuffled, Chase, Ambush, RunAway }

// the sinistrals' theme (as the game has it), the last battle's, the bosses'
public enum FinalSong { Sinistrals, LastBattle, Boss }

public static partial class L2Randomizer
{
    // a seed's random numbers (xorshift64*, the same on every machine and every .NET)
    public sealed class Rng
    {
        private ulong _state;

        public Rng(string seed, string part)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in seed + "/" + part) { h ^= c; h *= 1099511628211UL; }
            _state = h == 0 ? 0x9E3779B97F4A7C15UL : h;
        }

        public ulong Next64()
        {
            _state ^= _state >> 12; _state ^= _state << 25; _state ^= _state >> 27;
            return _state * 2685821657736338717UL;
        }

        public double NextDouble() => (Next64() >> 11) * (1.0 / (1UL << 53));
        public int Next(int max) => max <= 1 ? 0 : (int)(Next64() % (ulong)max);
        public int Range(int min, int max) => min + Next(max - min + 1);
        public bool Chance(double p) => NextDouble() < p;
        public T Pick<T>(IReadOnlyList<T> list) => list[Next(list.Count)];

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }

        // a value moved by randomness r: multiplied by a factor between 1 / (1 + 1.5 r) and 1 + 1.5 r, closer to 1
        // more often (two draws averaged)
        public double Factor(double r)
        {
            if (r <= 0) return 1;
            double spread = Math.Log(1 + 1.5 * r);
            double u = (NextDouble() + NextDouble()) - 1;   // -1 .. 1, middle-heavy
            return Math.Exp(u * spread);
        }

        public int Mutate(int value, double r, int min, int max) =>
            value <= 0 ? value : Math.Clamp((int)Math.Round(value * Factor(r)), min, max);
    }

    // a randomized copy of the rom, and what was done. the rom passed in isn't changed
    public static (RomBuffer Rom, L2RandomizerReport Report) Make(RomBuffer rom, L2RandomizerOptions options)
    {
        var copy = new RomBuffer(rom.ToArray(), rom.FilePath);
        var report = Run(copy, options);
        return (copy, report);
    }

    // randomizes the rom in place
    public static L2RandomizerReport Run(RomBuffer rom, L2RandomizerOptions options)
    {
        if (!rom.IsLufia2) throw new InvalidOperationException("The randomizer is for Lufia II.");
        if (string.IsNullOrWhiteSpace(options.Seed)) options.Seed = NewSeed();
        var report = new L2RandomizerReport { Seed = options.Seed, Randomness = options.Randomness, Settings = L2RandomizerReport.SettingsText(options) };
        double r = Math.Clamp(options.Randomness, 0, 1);
        // the new statuses go in first when the project doesn't have them (their battle code, and the game's weaknesses
        // move to their element table), so items and monsters can be handed them
        if (options.NewStatuses && (options.Items || options.Monsters) && !L2StatusPatch.IsApplied(rom))
            Step(report, "New statuses", () =>
            {
                L2StatusPatch.Apply(rom);
                report.Summary.Add("New statuses: the 16 new statuses are in this game (the project didn't have them).");
            });
        var catalog = new Catalog(rom);
        var itemsBefore = options.RiddlerNames ? L2Battle.Items(rom) : null;
        // order matters a little: items first (their worth decides drops, chests and shops), then what uses them
        if (options.Items) Step(report, "Items and equipment", () => RandomizeItems(rom, catalog, options, r, report));
        if (options.EquipSlots) Step(report, "Equipment slots", () => RandomizeSlots(rom, catalog, options, r, report));
        if (options.IpAttacks) Step(report, "IP attacks", () => ShuffleIpAttacks(rom, catalog, options, r, report));
        if (options.SpellGear) Step(report, "Spell gear", () => SpellGear(rom, catalog, options, r, report));
        // after everything that changes gear, before anything names it (shops, chests, the open world's texts)
        if (itemsBefore != null) Step(report, "Riddler names", () => RiddlerNames(rom, catalog, itemsBefore, report));
        if (options.Spells) Step(report, "Spells", () => RandomizeSpells(rom, options, r, report));
        if (options.Monsters) Step(report, "Monsters", () => RandomizeMonsters(rom, catalog, options, r, report));
        if (options.Chests) Step(report, "Treasure", () => RandomizeChests(rom, catalog, options, r, report));
        if (options.Shops) Step(report, "Shops", () => RandomizeShops(rom, catalog, options, r, report));
        if (options.Capsules) Step(report, "Capsule monsters", () => RandomizeCapsules(rom, options, r, report));
        if (options.Heroes) Step(report, "Heroes", () => RandomizeHeroes(rom, catalog, options, r, report));
        if (options.MapMonsters) Step(report, "Monsters on the maps", () => RandomizeMapMonsters(rom, options, r, report));
        if (options.Entrances) Step(report, "Entrances", () => RandomizeEntrances(rom, options, report));
        if (options.OpenWorld) Step(report, "Open world", () => MakeOpenWorld(rom, catalog, options, report));
        else if (options.StartWithAirship) Step(report, "Airship", () => GiveAirship(rom, options, report));
        // the story with the heroes in a random order, always (the open world picks its own starting hero). after the
        // airship, which can change the new game's first scene
        if (!options.OpenWorld && options.ShuffleJoins) Step(report, "Hero order", () => ShuffleJoins(rom, options, report));
        // after the open world: its guardians stand like the game's bosses
        if (options.FieldMonsters != FieldMonsterMode.AsTheyAre) Step(report, "Monster movements", () => FieldMonsterMoves(rom, options, report));
        if (options.OneHit) Step(report, "One hit", () => OneHitMonsters(rom, report));
        // after the open world and the monsters of the maps: its battles are made of each map's monsters
        if (options.MonsterChests) Step(report, "Monster chests", () => MonsterChests(rom, catalog, options, r, report));
        if (options.ExpTimes > 1 || options.GoldTimes > 1) Step(report, "Boosts", () => Boosts(rom, options, report));
        if (options.NoWorldBattles) Step(report, "No world map battles", () => NoWorldBattles(rom, report));
        // (song names from an earlier run go: the songs are about to move)
        if (options.Music != MusicMode.AsTheyAre) L2SongBanner.ClearTitles(rom);
        if (options.Music == MusicMode.OtherGames) Step(report, "Music", () => ForeignSongs(rom, options, report));
        else if (options.Music != MusicMode.AsTheyAre) Step(report, "Music", () => ShuffleMusic(rom, options, report));
        // (said, so a list that wasn't changed shows in the spoilers)
        else report.Summary.Add("Music: as the game has it (the Music list was left on that).");
        if (options.MonsterSkills) Step(report, "Monster skills", () => MonsterSkills(rom, options, r, report));
        if (options.MonsterPictures) Step(report, "Monster looks", () => ForeignMonsterLooks(rom, options, report));
        else if (options.MonsterSprites) Step(report, "Monster looks", () => MonsterLooks(rom, options, report));
        // after the open world (its start gives a leading artea or lexis their poses)
        if (options.HeroLooks != HeroLookMode.AsTheyAre) Step(report, "Hero looks", () => HeroLooks(rom, options, report));
        // the spoiler file's monster boxes: the monsters as the run left them
        if (options.Monsters || options.MonsterPictures || options.MonsterSprites || options.MonsterSkills || options.OneHit)
            Step(report, "Monster list", () => MonsterBoxes(rom, report));
        // last: it reads what the run left
        if (options.Bingo) Step(report, "Bingo", () => Bingo(rom, catalog, options, report));
        // open world heroes just join, nobody follows behind
        if (options.OpenWorld) Step(report, "Only the leader walks", () => LeaderWalksAlone(rom, report));
        // the mini map last: its pictures are drawn from the world map and places as the run left them
        if (options.MiniMap || L2MapScreens.IsInstalled(rom)) Step(report, "Mini map", () => AddMiniMap(rom, options, report));
        // a game to play: power on plays the opening and the title (New game, Continue). a start the run (or a test start
        // of the project) moved goes to the title's New game, so after a game over a new game starts there again too
        if (L2StoryClear.SkipsTitle(rom))
            Step(report, "Title screen", () =>
            {
                if (!L2StoryClear.KeepTitle(rom)) throw new InvalidOperationException("this ROM's title code was changed by another patch (or the opening is gone), so a new game starts at power on, with no Continue");
                report.Summary.Add("Title screen: the game starts with the opening and the title as usual (New game, Continue); New game starts the randomized game, after a game over too.");
            });
        rom.FixChecksum();
        return report;
    }

    private static void AddMiniMap(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        if (L2MapScreens.IsInstalled(rom))
        {
            L2MapScreens.Refresh(rom);
            if (options.MiniMap) report.Summary.Add("Mini map: the project already has it (Start shows or hides it, Select opens the full map).");
            return;
        }
        if (!L2MapScreens.CanInstall(rom))
            throw new InvalidOperationException("this ROM's world map code was changed by another patch, so the mini map can't go in");
        L2MapScreens.Install(rom);
        report.Summary.Add("Mini map: on the world map Start shows or hides it, Select opens the full map with the party and the towns' names.");
    }

    private static void Step(L2RandomizerReport report, string what, Action run)
    {
        try { run(); }
        catch (Exception ex) { report.Skipped.Add($"{what}: {ex.Message}"); }
    }

    // a seed to type in again: two words and a number
    public static string NewSeed()
    {
        string[] a = { "Brave", "Quiet", "Iron", "Lost", "Bright", "Wild", "Hidden", "Ancient", "Crimson", "Silver", "Frozen", "Sunken" };
        string[] b = { "Dragon", "Shrine", "Tower", "Jelly", "Capsule", "Blade", "Island", "Gate", "Sinistral", "Egg", "Lighthouse", "Mountain" };
        var rng = new Random();
        return $"{a[rng.Next(a.Length)]}{b[rng.Next(b.Length)]}{rng.Next(100, 1000)}";
    }

    // what the parts share: the items and how much each is worth, which ones the story needs
    public sealed class Catalog
    {
        public List<L2Battle.Item> Items { get; }
        public HashSet<int> Story { get; } = new();
        // items worth handing out (not story items, not unnamed or unused slots), cheapest first
        public List<int> Ranked { get; }

        public Catalog(RomBuffer rom)
        {
            Items = L2Battle.Items(rom);
            foreach (var it in Items)
                if (IsStory(it)) Story.Add(it.Index);
            Ranked = Items.Where(it => !Story.Contains(it.Index) && it.Name.Trim().Length > 0 && it.Price > 0 && !it.Name.Trim().StartsWith("?"))
                .OrderBy(it => it.Price).ThenBy(it => it.Index).Select(it => it.Index).ToList();
        }

        // keys, dragon eggs, the treasure sword (can't be dropped, worth nothing) and the field tools
        public static bool IsStory(L2Battle.Item it) => (it.Use & 0x20) != 0 && it.Price == 0 || it.EquipType == 64;

        public bool IsEquipment(int item) => item < Items.Count && Items[item].EquipType is > 0 and < 64;

        // an item of about the same worth as item (same kind when kind says so): its place in the worth list moved
        // by up to randomness x a fifth of the list
        public int Similar(Rng rng, int item, double r, Func<L2Battle.Item, bool>? kind = null)
        {
            var pool = kind == null ? Ranked : Ranked.Where(i => kind(Items[i])).ToList();
            if (pool.Count == 0) return item;
            int at = pool.IndexOf(item);
            if (at < 0)
            {
                int price = item < Items.Count ? Items[item].Price : 0;
                at = pool.FindIndex(i => Items[i].Price >= price);
                if (at < 0) at = pool.Count - 1;
            }
            int reach = Math.Max(1, (int)Math.Round(pool.Count * 0.2 * r));
            int pick = Math.Clamp(at + rng.Range(-reach, reach), 0, pool.Count - 1);
            return pool[pick];
        }
    }
}
