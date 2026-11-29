using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core.Lufia2;
using LufiaForge.Modules.Common;
using Color = System.Windows.Media.Color;

namespace LufiaForge.Modules.Lufia2;

// a row of numbers (a growth row: 7 stats + the EXP growth)
public sealed class L2Row
{
    public string Label { get; init; } = "";
    public List<L2Word> Cells { get; init; } = new();
}

// a band of levels and how much a stat grows per level in it (shown as a decimal or a percentage)
public partial class L2Band : ObservableObject
{
    public string Label { get; init; } = "";
    public string Unit { get; init; } = "";
    [ObservableProperty] private double _value;
    public Action? Changed { get; set; }
    partial void OnValueChanged(double value) => Changed?.Invoke();
}

// the heroes: starting stats, growth per level (as a chart and as gains per level), the EXP curve, what each one
// starts the game with (level, EXP, magic, equipment), the Ancient Cave's bonuses, and a new game's party, gold and items
public partial class L2CharactersPage : L2Page
{
    private L2Characters.Start? _start;
    private List<L2Characters.HeroRecord> _cave = new();
    private int[][] _rows = Array.Empty<int[]>();
    private List<int> _spellOrder = new();

    [ObservableProperty] private int _hp, _mp, _str, _agl, _int, _gut, _mgr;
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private int _level, _exp, _ip;
    [ObservableProperty] private double _expBase;
    [ObservableProperty] private List<L2Slot> _equipment = new();
    [ObservableProperty] private List<L2Flag> _startSpells = new();
    [ObservableProperty] private string _spellsHint = "";
    [ObservableProperty] private List<L2Word> _caveBonuses = new();
    [ObservableProperty] private string _expHint = "";

    // growth: the stat shown, its bands, the chart and the table of levels
    public List<L2Option> GrowthStats { get; } = L2Characters.Stats.Select((s, i) => new L2Option(i, s)).Append(new L2Option(7, "EXP")).ToList();
    [ObservableProperty] private int _growthStat;
    [ObservableProperty] private List<L2Band> _bands = new();
    [ObservableProperty] private string _bandsHint = "";
    [ObservableProperty] private IReadOnlyList<ChartSeries>? _chart;
    // the levels where you can drag the chart's line: the end of each band (none for EXP)
    [ObservableProperty] private IReadOnlyList<int>? _chartHandles;
    [ObservableProperty] private string _levelTable = "";

    // the new game as a whole
    [ObservableProperty] private int _gold;
    [ObservableProperty] private List<L2Slot> _party = new();
    [ObservableProperty] private List<L2Slot> _inventory = new();
    [ObservableProperty] private List<L2Word> _inventoryCounts = new();

    // making this place a new hero: take over how another hero fights, the name in the dialogue
    [ObservableProperty] private List<L2Option> _otherHeroes = new();
    [ObservableProperty] private int _copyFrom;
    [ObservableProperty] private bool _copyStats = true, _copyGrowth = true, _copyEquip = true, _copyMagic = true, _copyStart;
    [ObservableProperty] private string _heroNote = "";
    [ObservableProperty] private string _looksHint = "";
    // the name the hero had before the last rename (to offer changing it in the dialogue)
    private string? _nameBefore;

    // heroes 8-10 (L2Heroes): the one shown is a new hero, its looks and the hero whose animations and EXP curve it uses
    [ObservableProperty] private bool _isNewHero;
    [ObservableProperty] private bool _isGameHero = true;
    [ObservableProperty] private List<L2Option> _lookOptions = new();
    [ObservableProperty] private List<L2Option> _styleOptions = new();
    [ObservableProperty] private int _lookFrom;
    [ObservableProperty] private int _mapSprite;
    [ObservableProperty] private int _palette;
    [ObservableProperty] private int _style;
    // the hero colour sets (L2HeroPalettes): the game's two, then added ones
    [ObservableProperty] private List<L2Option> _paletteOptions = new();
    [ObservableProperty] private string _paletteHint = "";
    // adding one
    [ObservableProperty] private string _addName = "";
    [ObservableProperty] private int _addFrom;
    [ObservableProperty] private string _addNote = "";
    [ObservableProperty] private string _addHint = "";
    [ObservableProperty] private bool _canAdd;
    [ObservableProperty] private bool _canRemove;
    [ObservableProperty] private List<L2Option> _gameHeroes = new();
    private L2Heroes.NewHero? _newHero;

    private static readonly Color[] StatColors =
    {
        Color.FromRgb(0xE8, 0x60, 0x60), Color.FromRgb(0x60, 0x90, 0xF0), Color.FromRgb(0xF0, 0xB0, 0x40), Color.FromRgb(0x60, 0xD0, 0x80),
        Color.FromRgb(0xB0, 0x80, 0xF0), Color.FromRgb(0xD0, 0xD0, 0x60), Color.FromRgb(0x60, 0xD0, 0xD0), Color.FromRgb(0xF0, 0xF0, 0xF0),
    };

    protected override IEnumerable<string> ReadNames() => L2Characters.AllNames;

    protected override void Load(int index)
    {
        var rom = Rom!;
        _start = L2Characters.ReadStart(rom);
        _cave = L2Characters.ReadCave(rom);
        var items = L2Battle.Items(rom).Select(i => new L2Option(i.Index, $"{i.Index:X3} {i.Name}")).ToList();

        var baseStats = L2Characters.Read(rom, index);
        Hp = baseStats[0]; Mp = baseStats[1]; Str = baseStats[2]; Agl = baseStats[3]; Int = baseStats[4]; Gut = baseStats[5]; Mgr = baseStats[6];
        ExpBase = L2Characters.ReadExpBase(rom, index);
        _rows = Enumerable.Range(0, L2Characters.GrowthRows).Select(r => L2Characters.ReadGrowth(rom, index, r)).ToArray();

        ShowAdd();
        IsNewHero = index >= L2Characters.Count;
        IsGameHero = !IsNewHero;
        PaletteOptions = Enumerable.Range(0, L2HeroPalettes.SetCount(rom)).Select(n => new L2Option(n, L2HeroPalettes.SetName(n))).ToList();
        PaletteHint = "In battles and the menus. Change the colours or add a set in Graphics > Hero battle sprites. A battle has room for two sets at once: " +
                      "a hero with a third different set in the party shows with the first one's colours.";
        if (IsNewHero) { LoadNew(index, items); return; }
        Palette = L2HeroPalettes.ChoiceOf(rom, index);
        _newHero = null;
        var hero = _start.Heroes[index];
        Name = hero.Name; Level = hero.Level; Exp = hero.Exp; Ip = hero.Ip;
        string shown = L2Characters.Names[index];
        OtherHeroes = L2Characters.Names.Select((n, i) => new L2Option(i, n)).Where(o => o.Value != index).ToList();
        if (CopyFrom == index || CopyFrom < 0 || CopyFrom >= L2Characters.Count) CopyFrom = index == 0 ? 1 : 0;
        HeroNote = "";
        LooksHint = $"Looks: Graphics > Hero battle sprites > {shown} (in battle) and Graphics > Map sprites > {index:X2} (on the map). " +
                    $"Joining: an event step \"A hero joins the party\" ({shown}). The game's own story still has {L2Characters.Stock[index]}'s scenes, " +
                    "joins and leaves: change those events to tell the new hero's story.";
        Equipment = hero.Words.Select((w, i) => new L2Slot { Label = L2Characters.EquipSlots[i], Options = items, Value = w, Changed = Edited }).ToList();

        // starting magic: every spell, ticked if known at the start (in the order the game lists them)
        _spellOrder = L2StartSpells.Of(rom, index);
        StartSpells = L2Battle.Spells(rom).Select(s => new L2Flag { Label = $"{s.Index:X2} {s.Name}", Bit = s.Index, IsChecked = _spellOrder.Contains(s.Index), Changed = Edited }).ToList();
        SpellsHint = L2StartSpells.CanChange(rom)
            ? $"Ticked spells are known from the start ({_spellOrder.Count}). Any hero can start with any spell; they still need the MP."
            : "This ROM's new-game code was changed by another patch, so the starting magic can't be changed here.";

        CaveBonuses = _cave[index].Words.Select((w, i) => new L2Word { Label = L2Characters.CaveBonuses[i], Bit = i, Value = w, Changed = Edited }).ToList();
        LoadNewGame(items);
    }

    private void LoadNewGame(List<L2Option> items)
    {
        Gold = _start!.Gold;
        var heroes = new[] { new L2Option(0xFF, "(empty)") }.Concat(L2Characters.Names.Select((n, i) => new L2Option(i, n))).ToList();
        Party = _start.Party.Select((p, i) => new L2Slot { Label = $"{i + 1}.", Options = heroes, Value = p, Changed = PartyEdited }).ToList();
        Inventory = _start.Inventory.Select((it, i) => new L2Slot { Label = $"{i + 1}.", Options = items, Value = it.Item, Changed = PartyEdited }).ToList();
        InventoryCounts = _start.Inventory.Select((it, i) => new L2Word { Label = "x", Bit = i, Value = it.Count, Changed = PartyEdited }).ToList();
        ShowBands();
        Refresh();
    }

    // a new hero (8-10): its record, stats and growth live in the patch's block (L2Heroes)
    private void LoadNew(int index, List<L2Option> items)
    {
        var rom = Rom!;
        int e = index - L2Characters.Count;
        var hero = _newHero = L2Heroes.Read(rom, e);
        Hp = hero.Start[0]; Mp = hero.Start[1]; Str = hero.Start[2]; Agl = hero.Start[3]; Int = hero.Start[4]; Gut = hero.Start[5]; Mgr = hero.Start[6];
        ExpBase = L2Characters.ReadExpBase(rom, hero.Style);
        _rows = hero.Growth.Select(r => r.ToArray()).ToArray();
        Name = hero.Name; Level = hero.Level; Exp = hero.Exp; Ip = hero.Ip;
        Equipment = hero.Equipment.Select((w, i) => new L2Slot { Label = L2Characters.EquipSlots[i], Options = items, Value = w, Changed = Edited }).ToList();
        _spellOrder = hero.Spells.ToList();
        StartSpells = L2Battle.Spells(rom).Select(s => new L2Flag { Label = $"{s.Index:X2} {s.Name}", Bit = s.Index, IsChecked = _spellOrder.Contains(s.Index), Changed = Edited }).ToList();
        SpellsHint = $"Ticked spells are known from the start ({_spellOrder.Count}, up to {L2Heroes.MaxSpells}). What it can learn later: the Spells page.";
        CaveBonuses = new();
        OtherHeroes = new();
        HeroNote = "";
        var game = L2Characters.Names.Select((n, i) => new L2Option(i, n)).ToList();
        StyleOptions = game;
        LookOptions = game.Select(o => new L2Option(o.Value, $"{o.Label}'s")).Append(new L2Option(-1, "its own (imported)")).ToList();
        LookFrom = Enumerable.Range(0, L2Characters.Count).FirstOrDefault(g => L2Heroes.GameSheet(rom, g) == hero.Sheet, -1);
        MapSprite = hero.MapSprite; Palette = hero.Palette; Style = hero.Style;
        string name = L2Characters.AllNames[index];
        LooksHint = $"{name} is hero {index + 1} of {L2Heroes.HeroCount(rom)}. An event step \"A hero joins the party\" with {name} brings it in: it takes the place of a hero who isn't " +
                    "with the party then (never Maxim's), and that hero comes back as they were when an event names them again. In the Ancient Cave it gets the bonuses of the hero whose place it has.";
        LoadNewGame(items);
    }

    // the "add a hero" card: how many there are, what's in the way
    private void ShowAdd()
    {
        var rom = Rom!;
        int count = L2Heroes.Count(rom);
        string? why = L2Heroes.CantApply(rom);
        CanAdd = count < L2Heroes.MaxNew && why == null;
        CanRemove = count > 0;
        GameHeroes = L2Characters.Names.Select((n, i) => new L2Option(i, n)).ToList();
        if (AddName.Length == 0) AddName = "Hero";
        if (AddFrom < 0 || AddFrom >= L2Characters.Count) AddFrom = 0;
        AddHint = why ?? (count >= L2Heroes.MaxNew
            ? $"The ROM has the most heroes it can: 10 ({L2Heroes.MaxNew} new ones)."
            : $"The game has 7 heroes; Lufia Forge can add {L2Heroes.MaxNew - count} more ({count} added so far). A new hero starts as a copy of the one picked " +
              "(stats, growth, looks, animations, start record, what it can equip and learn); change it after. Adding the first one makes the cartridge RAM 32 KB (old saves still load).");
    }

    // the levels a growth row is used for: row r takes a hero from level 8r (at least 1) to the next, so it
    // makes levels 8r+1 to 8r+8
    private string BandLabel(int row) => $"Levels {Math.Max(2, row * 8 + 1)}-{BandEnd(row)}";

    // the highest level: 99, or 255 with the higher limits (the last row goes on up to it)
    private int MaxLv => Rom != null ? L2Characters.MaxLevelOf(Rom) : L2Characters.MaxLevel;

    partial void OnGrowthStatChanged(int value) { if (Rom != null && SelectedIndex >= 0) { bool wasLoading = Loading; Loading = true; try { ShowBands(); } finally { Loading = wasLoading; } Refresh(); } }

    private void ShowBands()
    {
        int stat = Math.Clamp(GrowthStat, 0, 7);
        bool exp = stat == 7;
        Bands = Enumerable.Range(0, _rows.Length).Select(r => new L2Band
        {
            Label = BandLabel(r),
            Unit = exp ? "% more EXP each level" : $"{L2Characters.Stats[stat]} per level",
            Value = exp ? Math.Round((_rows[r][7] + 1) * 100.0 / 256, 1) : Math.Round(_rows[r][stat] / 16.0, 2),
            Changed = Edited,
        }).ToList();
        BandsHint = exp
            ? "How much more EXP each level needs than the one before, in each band of levels (the game keeps it the same for every hero). The curve starts at 'EXP curve start'."
            : stat == 5
                ? "GUT grows by exactly this much each level."
                : "Each level adds this much, plus 0 to 4 at random (the chart and the table leave the random part out).";
    }

    private void Refresh()
    {
        if (Rom == null || SelectedIndex < 0) return;
        int hero = SelectedIndex;
        var levels = Enumerable.Range(1, MaxLv).ToArray();
        var stats = levels.Select(StatsAt).ToArray();
        // a new hero's EXP curve is the one of the hero whose animations it uses
        if (IsNewHero && _newHero != null) hero = _newHero.Style;
        ChartHandles = GrowthStat == 7 ? null : Enumerable.Range(0, _rows.Length).Select(BandEnd).ToList();
        if (GrowthStat == 7)
            Chart = new[] { new ChartSeries("EXP for the next level", levels.Take(MaxLv > 99 ? MaxLv - 1 : 97).Select(lv => (double)L2Characters.ExpNeeded(Rom, hero, lv)).ToArray(), StatColors[7], true) };
        else
            Chart = Enumerable.Range(0, 7).Select(i => new ChartSeries(L2Characters.Stats[i], stats.Select(x => (double)x[i]).ToArray(), StatColors[i], i == GrowthStat)).ToList();
        string Row(int lv) => $"{lv,5}  " + string.Join("", stats[lv - 1].Select(x => $"{x,6}")) + $"  {L2Characters.ExpNeeded(Rom, hero, lv),12:N0}";
        LevelTable = "Level" + string.Join("", L2Characters.Stats.Select(x => $"{x,6}")) + "  EXP for next\n" +
                     string.Join("\n", new[] { 1, 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 99 }.Concat(MaxLv > 99 ? new[] { 120, 150, 200, MaxLv } : Array.Empty<int>()).Select(Row));
        int lowExp = Level <= 1 ? 0 : L2Characters.ExpNeeded(Rom, hero, Level - 1), highExp = L2Characters.ExpNeeded(Rom, hero, Level);
        ExpHint = Exp >= lowExp && Exp < highExp
            ? $"Level {Level} covers {lowExp:N0} to {highExp - 1:N0} EXP."
            : $"Level {Level} needs {lowExp:N0} to {highExp - 1:N0} EXP: with {Exp:N0} the game would put the hero at another level.";
    }

    // the shown hero's stats at a level (a new hero's from what the ROM has now)
    private int[] StatsAt(int level)
    {
        if (!IsNewHero || Rom == null) return L2Characters.StatsAt(Rom!, SelectedIndex, level);
        _newHero ??= L2Heroes.Read(Rom, SelectedIndex - L2Characters.Count);
        return L2Heroes.StatsAt(Rom, _newHero, level);
    }

    private int BandEnd(int row) => row == L2Characters.GrowthRows - 1 ? MaxLv : Math.Min(row * 8 + 8, MaxLv);

    // a chart handle got dragged to value. the band before it gets the gain that reaches that value, the band after
    // it the gain that still reaches the next handle (the rest stay as they are)
    public void DragBand(int band, double value)
    {
        if (Rom == null || SelectedIndex < 0 || GrowthStat is < 0 or > 6 || band < 0 || band >= Bands.Count) return;
        int hero = SelectedIndex, stat = GrowthStat;
        int Stat(int lv) => StatsAt(lv)[stat];
        int start = band == 0 ? 1 : BandEnd(band - 1), end = BandEnd(band);
        double Clamp(double gain) => Math.Round(Math.Clamp(gain, 0, 255 / 16.0), 2);
        double after = band + 1 < Bands.Count ? Stat(BandEnd(band + 1)) : 0;
        Loading = true;
        try
        {
            Bands[band].Value = Clamp((value - Stat(start)) / Math.Max(1, end - start));
            if (band + 1 < Bands.Count) Bands[band + 1].Value = Clamp((after - value) / Math.Max(1, BandEnd(band + 1) - end));
        }
        finally { Loading = false; }
        Edited();
    }

    protected override bool IsField(string p) => p is nameof(Hp) or nameof(Mp) or nameof(Str) or nameof(Agl) or nameof(Int) or nameof(Gut) or nameof(Mgr)
        or nameof(Name) or nameof(Level) or nameof(Exp) or nameof(Ip) or nameof(ExpBase)
        or nameof(LookFrom) or nameof(MapSprite) or nameof(Palette) or nameof(Style);

    protected override string? Write()
    {
        if (_start == null) return null;
        var rom = Rom!;
        int heroIndex = SelectedIndex;
        if (IsNewHero) return WriteNew(heroIndex);
        L2Characters.Write(rom, heroIndex, new[] { Hp, Mp, Str, Agl, Int, Gut, Mgr });
        L2Characters.WriteExpBase(rom, heroIndex, ExpBase);
        if (Palette != L2HeroPalettes.ChoiceOf(rom, heroIndex) && Palette >= 0 && Palette < L2HeroPalettes.SetCount(rom))
            L2HeroPalettes.SetChoice(rom, heroIndex, Palette);
        int stat = Math.Clamp(GrowthStat, 0, 7);
        for (int row = 0; row < Bands.Count && row < _rows.Length; row++)
            _rows[row][stat] = stat == 7 ? Math.Clamp((int)Math.Round(Bands[row].Value * 256 / 100) - 1, 0, 255) : Math.Clamp((int)Math.Round(Bands[row].Value * 16), 0, 255);
        for (int row = 0; row < _rows.Length; row++) L2Characters.WriteGrowth(rom, heroIndex, row, _rows[row]);
        var hero = _start.Heroes[heroIndex];
        string? renamedFrom = null;
        if (Name != hero.Name)
        {
            if (L2Characters.NameProblem(Name) is { } why) { HeroNote = $"Name not changed: {why}"; ShowBack(() => Name = hero.Name); }
            else renamedFrom = _nameBefore ?? L2Characters.Names[heroIndex];
        }
        _nameBefore = null;
        hero.Name = Name.Trim(); hero.Level = Level; hero.Exp = Exp; hero.Ip = Ip;
        for (int i = 0; i < Equipment.Count; i++) hero.Words[i] = Equipment[i].Value;
        L2Characters.WriteRecord(rom, hero);
        // magic: the ticked spells, ones already known keep their place, new ones go at the end
        var ticked = StartSpells.Where(f => f.IsChecked).Select(f => f.Bit).ToList();
        _spellOrder = _spellOrder.Where(ticked.Contains).Concat(ticked.Where(x => !_spellOrder.Contains(x))).Take(L2StartSpells.Slots).ToList();
        if (L2StartSpells.CanChange(rom)) L2StartSpells.Set(rom, heroIndex, _spellOrder);
        var cave = _cave[heroIndex];
        for (int i = 0; i < CaveBonuses.Count; i++) cave.Words[i] = CaveBonuses[i].Value;
        L2Characters.WriteRecord(rom, cave);
        Refresh();
        if (renamedFrom != null)
        {
            // asked once the rename itself is in (its own Undo step), with the new name in every list
            string after = L2Characters.Names[heroIndex];
            OtherHeroes = L2Characters.Names.Select((n, i) => new L2Option(i, n)).Where(o => o.Value != heroIndex).ToList();
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => OfferDialogue(heroIndex, renamedFrom, after));
            return $"{renamedFrom} renamed {after}";
        }
        return L2Characters.Names[heroIndex];
    }

    private string? WriteNew(int index)
    {
        var rom = Rom!;
        int e = index - L2Characters.Count;
        var hero = L2Heroes.Read(rom, e);
        hero.Start = new[] { Hp, Mp, Str, Agl, Int, Gut, Mgr }.Select(v => Math.Clamp(v, 0, 255)).ToArray();
        int stat = Math.Clamp(GrowthStat, 0, 7);
        for (int row = 0; row < Bands.Count && row < _rows.Length; row++)
            _rows[row][stat] = stat == 7 ? Math.Clamp((int)Math.Round(Bands[row].Value * 256 / 100) - 1, 0, 255) : Math.Clamp((int)Math.Round(Bands[row].Value * 16), 0, 255);
        hero.Growth = _rows.Select(r => r.ToArray()).ToArray();
        if (Name.Trim() != hero.Name)
        {
            if (L2Characters.NameProblem(Name) is { } why) { HeroNote = $"Name not changed: {why}"; string old = hero.Name; ShowBack(() => Name = old); }
            else hero.Name = Name.Trim();
        }
        hero.Level = Level; hero.Exp = Exp; hero.Ip = Ip;
        for (int i = 0; i < Equipment.Count && i < 7; i++) hero.Equipment[i] = Equipment[i].Value;
        var ticked = StartSpells.Where(f => f.IsChecked).Select(f => f.Bit).ToList();
        _spellOrder = _spellOrder.Where(ticked.Contains).Concat(ticked.Where(x => !_spellOrder.Contains(x))).Take(L2Heroes.MaxSpells).ToList();
        hero.Spells = _spellOrder.ToList();
        if (LookFrom >= 0 && LookFrom < L2Characters.Count) hero.Sheet = L2Heroes.GameSheet(rom, LookFrom);
        else if (LookFrom < 0 && L2Heroes.SharesSheet(rom, e) >= 0)
        {
            // its own: a copy of the sheet it showed, which Graphics > Hero battle sprites then imports over
            L2Heroes.Write(rom, e, hero);
            L2Heroes.OwnSheet(rom, e);
            hero.Sheet = L2Heroes.Read(rom, e).Sheet;
            HeroNote = $"{hero.Name} has battle and menu sprites of its own now: Graphics > Hero battle sprites > {hero.Name}.";
        }
        hero.MapSprite = Math.Clamp(MapSprite, 0, 0xFF);
        hero.Palette = Math.Clamp(Palette, 0, L2HeroPalettes.SetCount(rom) - 1);
        hero.Style = Math.Clamp(Style, 0, L2Characters.Count - 1);
        L2Heroes.Write(rom, e, hero);
        _newHero = hero;
        bool wasLoading = Loading;
        Loading = true;
        try { ExpBase = L2Characters.ReadExpBase(rom, hero.Style); } finally { Loading = wasLoading; }
        Refresh();
        return L2Characters.AllNames[index];
    }

    // adds hero 8, 9 or 10, a copy of the one picked, and shows it
    [RelayCommand]
    private void AddHero()
    {
        if (Rom == null || Main == null) return;
        string name = AddName.Trim();
        if (L2Characters.NameProblem(name) is { } bad) { AddNote = "Not added: " + bad; return; }
        int made;
        try { made = L2Heroes.Add(Rom, AddFrom, name); }
        catch (InvalidOperationException ex) { AddNote = ex.Message; return; }
        Main.NotifyRomModified($"Lufia II: new hero {name} (hero {made + 1}, from {L2Characters.Names[AddFrom]})");
        AddNote = $"{name} is hero {made + 1}. Bring it in with an event step \"A hero joins the party\".";
        RefreshList(made);
        MarkRead();
    }

    // takes the last new hero away again
    [RelayCommand]
    private void RemoveLastHero()
    {
        if (Rom == null || Main == null) return;
        int count = L2Heroes.Count(Rom);
        if (count == 0) return;
        int last = L2Characters.Count + count - 1;
        string name = L2Characters.AllNames.ElementAtOrDefault(last) ?? $"hero {last + 1}";
        var answer = System.Windows.MessageBox.Show(
            $"Take {name} (hero {last + 1}) out of the game? Event steps that name {name} would name nobody. Edit > Undo takes it back.",
            "Lufia Forge", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);
        if (answer != System.Windows.MessageBoxResult.Yes) return;
        L2Heroes.RemoveLast(Rom);
        Main.NotifyRomModified($"Lufia II: hero {last + 1} ({name}) taken out");
        AddNote = $"{name} was taken out.";
        RefreshList(Math.Min(SelectedIndex, last - 1));
        MarkRead();
    }

    partial void OnGoldChanged(int value) => PartyEdited();

    // the name typed: remember the one it had, so the dialogue can be offered the new one once it's written
    partial void OnNameChanged(string value)
    {
        if (Loading || Rom == null || SelectedIndex < 0 || IsNewHero) return;
        _nameBefore = L2Characters.Names[SelectedIndex];
    }

    // after a rename got written: offer to write the new name into the dialogue that says the old one
    private void OfferDialogue(int hero, string before, string after)
    {
        if (Rom == null || Main == null || before == after) return;
        var lines = L2HeroMaker.LinesSaying(Rom, before);
        if (lines.Count == 0) { HeroNote = $"{before} is now {after} in the menus, battles and Lufia Forge. No dialogue says \"{before}\"."; return; }
        var answer = System.Windows.MessageBox.Show(
            $"{before} is now called {after} in the menus, in battles and everywhere in Lufia Forge.\n\n" +
            $"{lines.Count} lines of dialogue still say \"{before}\" (the game types names into its text). Change them to \"{after}\" too?\n\n" +
            "Edit > Undo takes it back.",
            "Lufia Forge", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);
        if (answer == System.Windows.MessageBoxResult.Yes) RenameTexts(before, after);
        else HeroNote = $"The dialogue still says \"{before}\" ({lines.Count} lines). \"Change the name in the dialogue...\" does it later.";
    }

    private void RenameTexts(string before, string after)
    {
        if (Rom == null || Main == null) return;
        int changed;
        List<string> notDone;
        var cursor = System.Windows.Input.Mouse.OverrideCursor;
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try { (changed, notDone) = L2HeroMaker.RenameInTexts(Rom, before, after); }
        finally { System.Windows.Input.Mouse.OverrideCursor = cursor; }
        if (changed > 0)
        {
            L2FlagUses.Invalidate();
            Main.NotifyRomModified($"Lufia II: \"{before}\" changed to \"{after}\" in the dialogue ({changed} lines)");
            MarkRead();
        }
        HeroNote = $"\"{before}\" changed to \"{after}\" in {changed} line{(changed == 1 ? "" : "s")} of dialogue." +
                   (notDone.Count == 0 ? "" : $" {notDone.Count} couldn't be: " + string.Join("; ", notDone.Take(5)) + (notDone.Count > 5 ? "; ..." : "") + " (change them on the Text page).");
    }

    // asks which name to change in the dialogue (the game's own name of this place, or one typed) and does it
    [RelayCommand]
    private void RenameInDialogue()
    {
        if (Rom == null || Main == null || SelectedIndex < 0 || IsNewHero) return;
        var names = L2HeroDialogueWindow.Ask(System.Windows.Application.Current?.MainWindow, Rom, L2Characters.Stock[SelectedIndex], L2Characters.Names[SelectedIndex]);
        if (names is not var (before, after)) return;
        RenameTexts(before, after);
    }

    // this hero takes over how another one fights (the ticked parts)
    [RelayCommand]
    private void CopyHero()
    {
        if (Rom == null || Main == null || SelectedIndex < 0 || CopyFrom == SelectedIndex || IsNewHero) return;
        var parts = (CopyStats ? L2HeroMaker.Part.Stats : 0) | (CopyGrowth ? L2HeroMaker.Part.Growth : 0) | (CopyEquip ? L2HeroMaker.Part.Equip : 0) |
                    (CopyMagic ? L2HeroMaker.Part.Magic : 0) | (CopyStart ? L2HeroMaker.Part.Start : 0);
        if (parts == L2HeroMaker.Part.None) { HeroNote = "Tick what to take over first."; return; }
        int hero = SelectedIndex, from = CopyFrom;
        string what = L2Rom.AllOrNothing(Rom, () => L2HeroMaker.CopyFrom(Rom, from, hero, parts));
        string note = $"{L2Characters.Names[hero]} took over {L2Characters.Names[from]}'s {what}.";
        ReportChange($"{L2Characters.Names[hero]} took over {L2Characters.Names[from]}'s {what}");
        HeroNote = note;
    }

    private void PartyEdited()
    {
        if (Loading || Rom == null || Main == null || _start == null) return;
        _start.Gold = Gold;
        for (int i = 0; i < 4 && i < Party.Count; i++) _start.Party[i] = Party[i].Value;
        // the party gets packed to the front, its size = how many are in it
        var members = _start.Party.Where(p => p != 0xFF).ToList();
        if (members.Count == 0) members.Add(0);
        for (int i = 0; i < 4; i++) _start.Party[i] = i < members.Count ? members[i] : 0xFF;
        _start.PartySize = members.Count;
        for (int i = 0; i < _start.Inventory.Count; i++) _start.Inventory[i] = (Inventory[i].Value, InventoryCounts[i].Value);
        L2Characters.WriteStart(Rom, _start);
        L2StartParty.Keep(Rom);
        Main.NotifyRomModified("Lufia II: the new game's party, gold and items");
    }
}
