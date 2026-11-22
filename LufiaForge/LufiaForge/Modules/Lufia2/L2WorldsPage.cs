using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core;
using LufiaForge.Core.Lufia2;
using LufiaForge.ViewModels;

namespace LufiaForge.Modules.Lufia2;

// the Worlds page: more world maps (L2Worlds.AddWorld: a copy of a world, or open sea, painted on the Maps page) and
// how they join: a grid of places, each world's edges lead to the worlds next to it (L2Worlds.SetLayout)
public partial class L2WorldsPage : ObservableObject
{
    private RomBuffer? _rom;
    private MainViewModel? _main;
    private bool _loading;
    private int _readVersion = -1;

    public sealed record WorldItem(int Number, string Name, int Map)
    {
        public override string ToString() => Number == 0 ? "Lufia II's world (map 00)" : $"{Name} (map {Map:X2})";
    }

    // a place on the layout grid: which world is there (-1 none)
    public partial class Place : ObservableObject
    {
        private readonly L2WorldsPage _page;
        public int Index { get; }
        [ObservableProperty] private int _world = -1;
        public Place(L2WorldsPage page, int index) { _page = page; Index = index; }
        partial void OnWorldChanged(int value) { OnPropertyChanged(nameof(Choice)); _page.PlaceChanged(this); }
        // the drop-down's line: 0 = empty, 1 + n = world n. a list being filled again sends -1, which changes nothing
        public int Choice
        {
            get => World + 1;
            set { if (value >= 0) World = value - 1; }
        }
        public void Show() => OnPropertyChanged(nameof(Choice));
    }

    public ObservableCollection<WorldItem> Worlds { get; } = new();
    // a drop-down's line: its text changes in place (a renamed world), lines only come and go at the end, so the
    // drop-downs keep showing what's picked
    public partial class Option : ObservableObject
    {
        [ObservableProperty] private string _label = "";
    }

    public ObservableCollection<Option> PlaceOptions { get; } = new();
    public ObservableCollection<Option> StartOptions { get; } = new();
    public ObservableCollection<Place> Places { get; } = new();
    public ObservableCollection<string> Joins { get; } = new();

    [ObservableProperty] private WorldItem? _selectedWorld;
    [ObservableProperty] private string _worldName = "";
    [ObservableProperty] private string _newName = "New World";
    [ObservableProperty] private int _startAs = -1;
    // the "start it as" line: 0 = open sea, 1 + n = a copy of world n
    public int StartChoice
    {
        get => StartAs + 1;
        set { if (value >= 0) StartAs = value - 1; }
    }
    partial void OnStartAsChanged(int value) => OnPropertyChanged(nameof(StartChoice));
    [ObservableProperty] private bool _wrap = true;
    [ObservableProperty] private bool _canAdd, _hasWorlds;
    [ObservableProperty] private string _status = "", _addText = "";

    // the Maps page shows a map (wired up by Lufia2ViewModel)
    public event Action<int>? OpenMap;

    public L2WorldsPage()
    {
        for (int i = 0; i < L2Worlds.GridCols * L2Worlds.GridRows; i++) Places.Add(new Place(this, i));
    }

    public void SetRom(RomBuffer rom, MainViewModel main)
    {
        _rom = rom; _main = main;
        Reload();
    }

    public void Shown()
    {
        if (_rom != null && _rom.Version != _readVersion) Reload();
    }

    private void Reload()
    {
        if (_rom == null) return;
        var rom = _rom;
        _readVersion = rom.Version;
        _loading = true;
        int keep = SelectedWorld?.Number ?? 0;
        Worlds.Clear();
        Worlds.Add(new WorldItem(0, "Lufia II's world", 0));
        var worlds = L2Worlds.Read(rom);
        for (int i = 0; i < worlds.Count; i++) Worlds.Add(new WorldItem(i + 1, worlds[i].Name, worlds[i].InfoMap));
        SelectedWorld = Worlds.FirstOrDefault(w => w.Number == keep) ?? Worlds[0];
        WorldName = SelectedWorld.Name;
        Fill(PlaceOptions, new[] { "(empty)" }.Concat(Worlds.Select(w => w.Number == 0 ? "Lufia II's world" : w.Name)).ToList());
        Fill(StartOptions, new[] { "Open sea (paint it yourself)" }.Concat(Worlds.Select(w => "A copy of " + (w.Number == 0 ? "Lufia II's world" : w.Name))).ToList());
        if (StartAs + 1 >= StartOptions.Count) StartAs = -1;
        OnPropertyChanged(nameof(StartChoice));
        var layout = L2Worlds.ReadLayout(rom);
        for (int i = 0; i < Places.Count; i++) Places[i].World = worlds.Count == 0 ? (i == 0 ? 0 : -1) : layout.Cells[i];
        foreach (var place in Places) place.Show();
        Wrap = layout.Wrap;
        HasWorlds = worlds.Count > 0;
        string? why = L2Worlds.CantAdd(rom);
        CanAdd = why == null;
        AddText = why ?? $"Up to {L2Worlds.MaxWorlds} more worlds; {L2Worlds.MaxWorlds - worlds.Count} left.";
        _loading = false;
        DescribeJoins();
        RenameCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
        AddCommand.NotifyCanExecuteChanged();
    }

    // the lines' texts, lines added or taken away at the end only
    private static void Fill(ObservableCollection<Option> list, List<string> labels)
    {
        while (list.Count > labels.Count) list.RemoveAt(list.Count - 1);
        for (int i = 0; i < labels.Count; i++)
        {
            if (i < list.Count) list[i].Label = labels[i];
            else list.Add(new Option { Label = labels[i] });
        }
    }

    private void DescribeJoins()
    {
        Joins.Clear();
        if (_rom == null) return;
        if (!L2Worlds.IsInstalled(_rom)) { Joins.Add("Add a world to join it to Lufia II's."); return; }
        foreach (var w in Worlds) Joins.Add($"{(w.Number == 0 ? "Lufia II's world" : w.Name)}: {L2Worlds.Describe(_rom, w.Number)}");
    }

    partial void OnSelectedWorldChanged(WorldItem? value)
    {
        WorldName = value?.Name ?? "";
        RenameCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
    }

    private void Change(string what, Action<RomBuffer> write, string done)
    {
        if (_rom == null || _main == null) return;
        try
        {
            write(_rom);
            _main.NotifyRomModified("Lufia II: " + what);
            Reload();
            Status = done;
        }
        catch (Exception ex) { Reload(); Status = "Not changed: " + ex.Message; }
    }

    private bool CanAddWorld() => CanAdd;

    // a new world, placed on the grid's first free place next to the others
    [RelayCommand(CanExecute = nameof(CanAddWorld))]
    private void Add()
    {
        string name = NewName.Trim();
        int number = 0;
        Change("world added: " + name, rom =>
        {
            var before = L2Worlds.IsInstalled(rom) ? L2Worlds.ReadLayout(rom) : null;
            number = L2Worlds.AddWorld(rom, name, StartAs);
            var cells = (before ?? L2Worlds.Layout.Empty).Cells.ToArray();
            if (before == null) cells[0] = 0;   // the first world: lufia 2's goes top left
            int free = FreePlaceNear(cells);
            if (free >= 0) cells[free] = number;
            L2Worlds.SetLayout(rom, new L2Worlds.Layout(cells, before?.Wrap ?? true));
        }, $"\"{name}\" added. Paint it on the Maps page (Edit this world), and give it towns and caves there the way Lufia II's world has them.");
        SelectedWorld = Worlds.FirstOrDefault(w => w.Number == number) ?? SelectedWorld;
        NewName = "New World";
    }

    // a free place beside a placed world (right first, then below), else any free place
    private static int FreePlaceNear(int[] cells)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i] < 0) continue;
            int col = i % L2Worlds.GridCols, row = i / L2Worlds.GridCols;
            if (col + 1 < L2Worlds.GridCols && cells[i + 1] < 0) return i + 1;
        }
        for (int i = 0; i < cells.Length; i++)
            if (cells[i] < 0 && i >= L2Worlds.GridCols && cells[i - L2Worlds.GridCols] >= 0) return i;
        return Array.IndexOf(cells, -1);
    }

    private bool CanRename() => SelectedWorld is { Number: > 0 };

    [RelayCommand(CanExecute = nameof(CanRename))]
    private void Rename()
    {
        if (SelectedWorld is not { Number: > 0 } w) return;
        string name = WorldName.Trim();
        Change($"world {w.Number} renamed {name}", rom => L2Worlds.RenameWorld(rom, w.Number, name), $"Renamed \"{name}\".");
    }

    [RelayCommand(CanExecute = nameof(CanRename))]
    private void Delete()
    {
        if (SelectedWorld is not { Number: > 0 } w) return;
        if (System.Windows.MessageBox.Show($"Take \"{w.Name}\" out of the game? The worlds after it move down a number, and the grid and the mini map's place names follow. " +
                $"Its map (map {w.Map:X2}) stays in the list for now; delete it on the Maps page if you don't need it. Edit, Undo takes it back.",
                "Delete a world", System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.OK) return;
        Change($"world {w.Number} ({w.Name}) deleted", rom => L2Worlds.RemoveWorld(rom, w.Number), $"\"{w.Name}\" is gone.");
    }

    // shows the picked world on the Maps page (lufia 2's is map 00, the others are edited through the map holding their entrances)
    [RelayCommand]
    private void Edit()
    {
        if (SelectedWorld is { } w) OpenMap?.Invoke(w.Number == 0 ? 0 : w.Map);
    }

    // a place on the grid changed: a world goes in one place only, then the joins are written
    private void PlaceChanged(Place place)
    {
        if (_loading || _rom == null) return;
        if (!L2Worlds.IsInstalled(_rom)) { _loading = true; Reload(); _loading = false; Status = "Add a world first, then place the worlds to join them."; return; }
        _loading = true;
        if (place.World >= 0)
            foreach (var other in Places.Where(p => p != place && p.World == place.World)) other.World = -1;
        _loading = false;
        WriteLayout();
    }

    partial void OnWrapChanged(bool value)
    {
        if (!_loading) WriteLayout();
    }

    private void WriteLayout()
    {
        var layout = new L2Worlds.Layout(Places.Select(p => p.World).ToArray(), Wrap);
        Change("worlds joined", rom => L2Worlds.SetLayout(rom, layout), "Joined. Sail or fly off a world's edge to reach the world next to it on the grid.");
    }
}
