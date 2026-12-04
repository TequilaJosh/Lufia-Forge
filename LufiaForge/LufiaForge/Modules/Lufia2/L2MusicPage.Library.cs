using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core.Audio;
using LufiaForge.Core.Lufia2;
using LufiaForge.Core.Lufia2.Randomizer;

namespace LufiaForge.Modules.Lufia2;

// the "songs from other games" tab: the fan arrangements that come with lufia forge (the randomizer's Music folder,
// mfvitools MML). search them, listen to one the way the song picked in the list would play it, and put it in that
// song. it goes through the randomizer's converter: lufia 2's own instruments, channels in step, checked on the
// game's sound driver, and for the victory fanfare only its first bars (the fanfare's room is small)
public partial class L2MusicPage
{
    public sealed record LibrarySong(L2Randomizer.ForeignSong Song, string Text);

    public ObservableCollection<LibrarySong> Library { get; } = new();
    private List<L2Randomizer.ForeignSong>? _library;
    private IReadOnlyDictionary<int, string>? _sampleNames;

    [ObservableProperty] private string _librarySearch = "";
    [ObservableProperty] private LibrarySong? _librarySelected;
    [ObservableProperty] private string _libraryInfo = "";
    [ObservableProperty] private string _libraryStatus = "";
    // its name on screen when it starts (towns and dungeons)
    [ObservableProperty] private bool _libraryBanner = true;
    [ObservableProperty] private bool _libraryReady;

    partial void OnLibrarySearchChanged(string value) => FilterLibrary();
    partial void OnLibrarySelectedChanged(LibrarySong? value) => LibraryInfo = value == null ? "" : Describe(value.Song);

    // the folder is read once, in the background (637 files take a second or two)
    private async void LoadLibrary()
    {
        if (_library != null || LibraryReady) return;
        string folder = L2RandomizerPage.MusicFolder;
        if (!Directory.Exists(folder)) { LibraryStatus = $"The songs aren't there ({folder})."; return; }
        LibraryStatus = "Reading the songs...";
        try
        {
            var (songs, names) = await Task.Run(() =>
            {
                var read = L2Randomizer.ReadForeignSongs(folder);
                return (read, L2Randomizer.SampleNames(read.Select(s => s.Song)));
            });
            _library = songs.OrderBy(s => s.Song.Album, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Song.Title, StringComparer.OrdinalIgnoreCase).ToList();
            _sampleNames = names;
            LibraryReady = true;
            FilterLibrary();
            LibraryStatus = $"{_library.Count} songs. Pick a song in the list on the left first: Listen plays the one picked here the way it would sound there, Put it in replaces it.";
        }
        catch (Exception ex) { LibraryStatus = "The songs couldn't be read: " + ex.Message; }
    }

    private void FilterLibrary()
    {
        if (_library == null) return;
        var words = LibrarySearch.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Library.Clear();
        foreach (var s in _library)
        {
            string all = $"{s.Song.Title} {s.Song.Album} {s.Song.Composer} {s.Song.Arranged} {Path.GetFileNameWithoutExtension(s.File)}";
            if (words.All(w => all.Contains(w, StringComparison.OrdinalIgnoreCase)))
                Library.Add(new LibrarySong(s, TitleOf(s) + (s.Song.Album.Length > 0 ? "  -  " + s.Song.Album : "")));
        }
    }

    private static string TitleOf(L2Randomizer.ForeignSong s) => s.Song.Title.Length > 0 ? s.Song.Title : Path.GetFileNameWithoutExtension(s.File);

    private static string Describe(L2Randomizer.ForeignSong s) =>
        $"\"{TitleOf(s)}\"" + (s.Song.Album.Length > 0 ? $" from {s.Song.Album}" : "") + "." +
        (s.Song.Composer.Length > 0 ? $" Composed by {s.Song.Composer}." : "") +
        (s.Song.Arranged.Length > 0 ? $" Arranged by {s.Song.Arranged} (credit them when you share your hack)." : "") +
        $" {s.Song.Channels.Count(c => c.Any(e => e.Kind == MmlSong.Kind.Note))} channels, {s.Song.Tempo} BPM.";

    // the song made for slot: the victory fanfare gets the song's first 8, 4 or 2 bars. checked = played through on
    // the game's own sound driver first (one that would stop the music is rebuilt or refused)
    private byte[]? BuildFor(int slot, L2Randomizer.ForeignSong song, bool checkOnDriver, out string why, out int bars)
    {
        why = ""; bars = 0;
        L2Sound? sound = null;
        try
        {
            if (checkOnDriver) sound = L2Sound.Create(Rom!);
            foreach (int b in slot == L2Randomizer.VictorySong ? new[] { 8, 4, 2 } : new[] { 0 })
            {
                int ticks = b * MmlSong.TicksPerWhole, max = b > 0 ? L2Randomizer.VictoryMaxSize : L2Randomizer.ForeignMaxSize;
                var data = checkOnDriver
                    ? L2Randomizer.BuildCheckedForeignSong(Rom!, slot, song.Song, _sampleNames!, ref sound, out why, ticks, max)
                    : L2Randomizer.BuildForeignSong(Rom!, slot, song.Song, _sampleNames!, out why, false, ticks, max);
                if (data != null) { bars = b; return data; }
            }
            return null;
        }
        finally { sound?.Dispose(); }
    }

    [RelayCommand]
    private void LibraryListen()
    {
        if (Rom == null || LibrarySelected == null || _sampleNames == null) return;
        if (SelectedIndex < 0) { LibraryStatus = "Pick the song on the left to hear it as (its instruments and echo come from there)."; return; }
        int slot = SelectedIndex;
        var data = BuildFor(slot, LibrarySelected.Song, false, out string why, out int bars);
        if (data == null) { LibraryStatus = "It can't be made to fit: " + why; return; }
        if (StartData(data))
            LibraryStatus = $"Playing \"{TitleOf(LibrarySelected.Song)}\" as song {slot:X2} would play it" + (bars > 0 ? $" (the victory fanfare: its first {bars} bars)" : "") + ". Not in the ROM yet.";
        else LibraryStatus = Status;
    }

    [RelayCommand]
    private void LibraryStop() { StopPlaying(); LibraryStatus = ""; }

    [RelayCommand]
    private void LibraryUse()
    {
        if (Rom == null || Main == null || LibrarySelected == null || _sampleNames == null) return;
        if (SelectedIndex < 0) { LibraryStatus = "Pick the song on the left that this one replaces."; return; }
        int slot = SelectedIndex;
        var song = LibrarySelected.Song;
        string title = TitleOf(song);
        if (System.Windows.MessageBox.Show($"Replace song {Names[slot]} with \"{title}\"{(song.Song.Album.Length > 0 ? $" ({song.Song.Album})" : "")}?" +
                (slot == L2Randomizer.VictorySong ? "\n\nThis is the victory fanfare: only the song's first bars fit there, repeating." : "") +
                (song.Song.Arranged.Length > 0 ? $"\n\nArranged by {song.Song.Arranged}: credit them when you share your hack." : ""),
                "Songs from other games", System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.OK) return;
        PutInto(slot, song);
    }

    // writes song into slot (checked on the driver first), with its name banner when asked. LibraryStatus says how it went
    public void PutInto(int slot, L2Randomizer.ForeignSong song)
    {
        if (Rom == null || Main == null || _sampleNames == null) return;
        string title = TitleOf(song);
        StopPlaying();
        byte[]? data;
        string why; int bars;
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try { data = BuildFor(slot, song, true, out why, out bars); }
        finally { System.Windows.Input.Mouse.OverrideCursor = null; }
        if (data == null) { LibraryStatus = "Not put in: " + why; return; }
        try
        {
            int before = Rom.Length;
            L2Rom.WriteFile(Rom, slot, data);
            // its name on screen when it starts (not the battles' songs: no name pops up in a battle)
            string banner = "";
            if (LibraryBanner && !L2Randomizer.IsBattleSong(slot))
            {
                string both = song.Song.Album.Length > 0 ? $"{title} - {song.Song.Album}" : title;
                try { L2SongBanner.SetTitle(Rom, slot, L2SongBanner.Letters(both).EndsWith("..") ? title : both); banner = " Its name shows at the top of the screen for 3 seconds when it starts in a town or dungeon."; }
                catch (InvalidOperationException ex) { banner = " Its name can't be shown on screen: " + ex.Message; }
            }
            else if (L2SongBanner.IsApplied(Rom)) L2SongBanner.SetTitle(Rom, slot, "");
            Main.NotifyRomModified($"Lufia II: song {slot:X2} is now \"{title}\"" + (song.Song.Album.Length > 0 ? $" ({song.Song.Album})" : "") +
                                   (song.Song.Arranged.Length > 0 ? $", arranged by {song.Song.Arranged}" : ""));
            MarkRead();
            Notes.Dirty = false;
            RefreshList(slot);
            LibraryStatus = $"Song {slot:X2} is now \"{title}\" ({data.Length - 2:N0} bytes" + (bars > 0 ? $", its first {bars} bars" : "") + ")." +
                            (Rom.Length > before ? " The ROM grew to make room for it." : "") + banner +
                            (song.Song.Arranged.Length > 0 ? $" Credit {song.Song.Arranged} for the arrangement when you share your hack." : "");
        }
        catch (Exception ex) { LibraryStatus = "Not written: " + ex.Message; }
    }

    // the radio (Radio tab): the game's songs, or the library's (the ones the search finds)
    public Common.MusicRadio Radio { get; }

    // library songs play as this song would (a town's: its echo and levels)
    private const int RadioSlot = 0x02;

    private List<Common.MusicRadio.Track> RadioGameTracks()
    {
        var rom = Rom;
        if (rom == null) return new();
        return Enumerable.Range(0, L2Songs.Count).Select(s => new Common.MusicRadio.Track(
            s < Names.Count ? Names[s][4..].Trim() : $"Song {s:X2}", $"Song {s:X2} of this game", () => L2Rom.ReadFile(rom, s))).ToList();
    }

    private List<Common.MusicRadio.Track> RadioLibraryTracks()
    {
        var rom = Rom;
        var names = _sampleNames;
        if (rom == null || names == null) return new();
        return Library.Select(l => new Common.MusicRadio.Track(TitleOf(l.Song), GameData.MusicEditorViewModel.RadioDetail(l.Song.Song), () =>
        {
            var sound = L2Sound.Create(rom);
            try { return L2Randomizer.BuildCheckedForeignSong(rom, RadioSlot, l.Song.Song, names, ref sound, out _); }
            finally { sound?.Dispose(); }
        })).ToList();
    }

    private Common.MusicRadio.IRenderer? RadioStart(byte[] data)
    {
        var rom = Rom;
        if (rom == null || L2Sound.Create(rom) is not { } sound) return null;
        try { if (!sound.PlaySongData(data)) { sound.Dispose(); return null; } }
        catch (Exception) { sound.Dispose(); return null; }
        return Common.MusicRadio.Wrap(sound, sound.Render);
    }
}
