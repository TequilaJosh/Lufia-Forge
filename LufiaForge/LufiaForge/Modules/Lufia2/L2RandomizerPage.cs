using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core;
using LufiaForge.Core.Lufia2;
using LufiaForge.Core.Lufia2.Randomizer;
using LufiaForge.ViewModels;

namespace LufiaForge.Modules.Lufia2;

// the Randomizer page: a seed, how random, what to change. "Make a randomized ROM" writes a new rom (and its spoiler
// list) next to the project and leaves the project as it is; "Randomize this project" changes the project (one Undo step)
public partial class L2RandomizerPage : ObservableObject
{
    private RomBuffer? _rom;
    private MainViewModel? _main;

    [ObservableProperty] private string _seed = L2Randomizer.NewSeed();
    [ObservableProperty] private double _randomness = 0.5;
    [ObservableProperty] private bool _monsters = true, _items = true, _spells = true, _chests = true, _shops = true, _capsules = true,
        _heroes = true, _mapMonsters = true, _entrances, _newStatuses = true, _openWorld, _airship, _miniMap,
        _equipSlots, _oneHit, _anyBoss, _scaleGuardians = true, _shuffleSinistrals, _keyLogic = true, _randomHero, _capsuleRewards = true, _hints = true, _hintShop = true;
    // field monsters: as they are, shuffled, chase, ambush, run away. the last battle's song: sinistrals', last battle's, bosses'
    [ObservableProperty] private int _fieldMonsters, _finalSong;
    [ObservableProperty] private bool _hasStatuses, _canMiniMap;
    [ObservableProperty] private string _status = "", _result = "", _statusesText = "", _miniMapText = "";

    public string RandomnessText => Randomness switch
    {
        < 0.15 => $"{Randomness:0.00}: hardly changed",
        < 0.4 => $"{Randomness:0.00}: a little",
        < 0.65 => $"{Randomness:0.00}: noticeably (Terror Wave's usual)",
        < 0.85 => $"{Randomness:0.00}: a lot",
        _ => $"{Randomness:0.00}: wild",
    };

    partial void OnRandomnessChanged(double value) => OnPropertyChanged(nameof(RandomnessText));

    public void SetRom(RomBuffer rom, MainViewModel main)
    {
        _rom = rom; _main = main;
        Shown();
    }

    public void Shown()
    {
        if (_rom == null) return;
        HasStatuses = L2StatusPatch.IsApplied(_rom);
        StatusesText = HasStatuses
            ? "This project has the 16 new statuses: monsters attack with them and resist them, weapons cause them, armor resists them, at random."
            : "This project doesn't have the 16 new statuses yet (give any monster one on the Monsters page and they're in); then the randomizer hands them out too.";
        // the project's own mini map always comes along (drawn again for the randomized game)
        bool has = L2MapScreens.IsInstalled(_rom);
        CanMiniMap = !has && L2MapScreens.CanInstall(_rom);
        if (has) MiniMap = true;
        MiniMapText = has
            ? "This project already has the mini map, so the randomized game has it too."
            : CanMiniMap
                ? "Start shows or hides a mini map in a corner of the world map, Select opens a full-screen map with the party and the towns' names."
                : "Another patch changed this ROM's world map code, so the mini map can't go in.";
    }

    [RelayCommand]
    private void NewSeed() => Seed = L2Randomizer.NewSeed();

    private L2RandomizerOptions Options() => new()
    {
        Seed = Seed.Trim().Length > 0 ? Seed.Trim() : L2Randomizer.NewSeed(),
        Randomness = Randomness,
        Monsters = Monsters, Items = Items, Spells = Spells, Chests = Chests, Shops = Shops, Capsules = Capsules, Heroes = Heroes,
        MapMonsters = MapMonsters, Entrances = Entrances, NewStatuses = NewStatuses, OpenWorld = OpenWorld, StartWithAirship = Airship,
        MiniMap = MiniMap,
        FieldMonsters = (FieldMonsterMode)FieldMonsters, EquipSlots = EquipSlots, OneHit = OneHit,
        AnyBoss = AnyBoss, ScaleGuardians = ScaleGuardians, ShuffleSinistrals = ShuffleSinistrals, KeyLogic = KeyLogic, RandomHero = RandomHero, CapsuleRewards = CapsuleRewards, Hints = Hints, HintShop = HintShop, FinalBattleSong = (FinalSong)FinalSong,
    };

    private string OutFolder()
    {
        var path = _main?.Project?.Path;
        return path != null ? Path.GetDirectoryName(path)! : Path.GetDirectoryName(_rom!.FilePath) ?? Environment.CurrentDirectory;
    }

    private static string SafeName(string s) => new string(s.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());

    // a new rom next to the project (the project stays as it is), and its spoiler list beside it
    [RelayCommand]
    private void MakeRom()
    {
        if (_rom == null || _main == null) return;
        _main.WritePendingEdits();
        var options = Options();
        Seed = options.Seed;
        try
        {
            var (made, report) = L2Randomizer.Make(_rom, options);
            string name = SafeName($"{_main.Project?.Name ?? Path.GetFileNameWithoutExtension(_rom.FilePath)} - randomized {options.Seed}");
            string romPath = Path.Combine(OutFolder(), name + ".sfc"), spoilerPath = Path.Combine(OutFolder(), name + " (spoilers).txt");
            File.WriteAllBytes(romPath, made.ToArray());
            File.WriteAllText(spoilerPath, report.Text());
            Result = string.Join("\n", report.Summary) + (report.Skipped.Count > 0 ? "\n\nLeft as they were:\n" + string.Join("\n", report.Skipped) : "");
            Status = $"Written: {romPath}\nSpoilers: {spoilerPath}\nThe project itself didn't change.";
        }
        catch (Exception ex) { Status = "Not made: " + ex.Message; }
    }

    // the project itself, randomized (one Undo step)
    [RelayCommand]
    private void RandomizeProject()
    {
        if (_rom == null || _main == null) return;
        if (System.Windows.MessageBox.Show("Randomize this project itself? Its monsters, items, chests and the rest change the way the settings say. Edit, Undo takes it all back in one step. (Make a randomized ROM leaves the project as it is.)",
                "Randomizer", System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.OK) return;
        RandomizeProjectNow();
    }

    // the work behind Randomize this project, once it's been ok'd
    public void RandomizeProjectNow()
    {
        if (_rom == null || _main == null) return;
        _main.WritePendingEdits();
        var options = Options();
        Seed = options.Seed;
        try
        {
            var (made, report) = L2Randomizer.Make(_rom, options);
            _rom.ReplaceAll(made.ToArray());
            _main.NotifyRomModified($"Lufia II: randomized (seed {options.Seed}, randomness {options.Randomness:0.00})");
            _main.ReloadModules();
            string spoilerPath = Path.Combine(OutFolder(), SafeName($"{_main.Project?.Name ?? "Lufia II"} - randomized {options.Seed} (spoilers).txt"));
            File.WriteAllText(spoilerPath, report.Text());
            Result = string.Join("\n", report.Summary) + (report.Skipped.Count > 0 ? "\n\nLeft as they were:\n" + string.Join("\n", report.Skipped) : "");
            Status = $"The project is randomized (Edit, Undo takes it back). Spoilers: {spoilerPath}";
        }
        catch (Exception ex) { Status = "Not changed: " + ex.Message; }
    }
}
