using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core;
using LufiaForge.Core.Audio;
using LufiaForge.Core.Lufia2.Randomizer;

namespace LufiaForge.Modules.GameData;

// the "songs from other games" tab, lufia 1's side of it (lufia 2's is L2MusicPage.Library): the fan arrangements
// that come with lufia forge, searched, heard the way the song picked in the list would play them, and put in its
// place. L1ForeignSongs turns them into lufia 1 songs (its instruments, channels in step, checked on its driver)
public partial class MusicEditorViewModel
{
    public sealed record LibrarySong(L2Randomizer.ForeignSong Song, string Text);

    public ObservableCollection<LibrarySong> Library { get; } = new();
    private List<L2Randomizer.ForeignSong>? _library;
    private IReadOnlyDictionary<int, string>? _sampleNames;

    [ObservableProperty] private string _librarySearch = "";
    [ObservableProperty] private LibrarySong? _librarySelected;
    [ObservableProperty] private string _libraryInfo = "";
    [ObservableProperty] private string _libraryStatus = "";
    [ObservableProperty] private bool _libraryReady;

    partial void OnLibrarySearchChanged(string value) => FilterLibrary();
    partial void OnLibrarySelectedChanged(LibrarySong? value) => LibraryInfo = value == null ? "" : Describe(value.Song);

    // the folder is read once, in the background
    private async void LoadLibrary()
    {
        if (_library != null || LibraryReady) return;
        string folder = Lufia2.L2RandomizerPage.MusicFolder;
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
    // the game's own sound driver first
    private byte[]? BuildFor(int slot, L2Randomizer.ForeignSong song, bool checkOnDriver, out string why, out int bars)
    {
        why = ""; bars = 0;
        var rom = Ctx!.Rom;
        var current = LufiaCompression.DecompressResource(rom, slot, out _);
        LufiaSound? sound = null;
        try
        {
            if (checkOnDriver) sound = LufiaSound.Create(rom);
            foreach (int b in slot == L1ForeignSongs.VictorySong ? new[] { 8, 4, 2 } : new[] { 0 })
            {
                int ticks = b * MmlSong.TicksPerWhole, max = b > 0 ? L1ForeignSongs.VictoryMaxSize : L1ForeignSongs.MaxSize;
                var data = checkOnDriver
                    ? L1ForeignSongs.BuildChecked(current, song.Song, _sampleNames!, rom, ref sound, out why, ticks, max)
                    : L1ForeignSongs.Build(current, song.Song, _sampleNames!, rom, out why, false, ticks, max);
                if (data != null) { bars = b; return data; }
            }
            return null;
        }
        finally { sound?.Dispose(); }
    }

    [RelayCommand]
    private void LibraryListen()
    {
        if (Ctx == null || LibrarySelected == null || _sampleNames == null) return;
        if (SelectedIndex < 0) { LibraryStatus = "Pick the song on the left to hear it as (where it goes)."; return; }
        int slot = SelectedIndex;
        byte[]? data;
        string why; int bars;
        try { data = BuildFor(slot, LibrarySelected.Song, false, out why, out bars); }
        catch (Exception ex) { LibraryStatus = "It can't be made: " + ex.Message; return; }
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
        if (Ctx == null || LibrarySelected == null || _sampleNames == null) return;
        if (SelectedIndex < 0) { LibraryStatus = "Pick the song on the left that this one replaces."; return; }
        int slot = SelectedIndex;
        var song = LibrarySelected.Song;
        if (System.Windows.MessageBox.Show($"Replace song {Songs[slot]} with \"{TitleOf(song)}\"{(song.Song.Album.Length > 0 ? $" ({song.Song.Album})" : "")}?" +
                (slot == L1ForeignSongs.VictorySong ? "\n\nThis is the victory fanfare: only the song's first bars fit there, repeating." : "") +
                (song.Song.Arranged.Length > 0 ? $"\n\nArranged by {song.Song.Arranged}: credit them when you share your hack." : ""),
                "Songs from other games", System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.OK) return;
        PutInto(slot, song);
    }

    // writes song into slot (checked on the driver first). LibraryStatus says how it went
    public bool PutInto(int slot, L2Randomizer.ForeignSong song)
    {
        if (Ctx == null || _sampleNames == null || slot < 0 || slot >= LufiaSound.SongCount) return false;
        string title = TitleOf(song);
        StopPlaying();
        byte[]? data;
        string why; int bars;
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try { data = BuildFor(slot, song, true, out why, out bars); }
        catch (Exception ex) { data = null; why = ex.Message; bars = 0; }
        finally { System.Windows.Input.Mouse.OverrideCursor = null; }
        if (data == null) { LibraryStatus = "Not put in: " + why; return false; }
        if (SelectedIndex != slot) SelectedIndex = slot;
        // the notes being edited on this song give way to the new one (asked above)
        Notes.Dirty = false;
        int before = Ctx.Rom.Length;
        string what = $"Song {slot:X2} is now \"{title}\"" + (song.Song.Album.Length > 0 ? $" ({song.Song.Album})" : "") +
                      (song.Song.Arranged.Length > 0 ? $", arranged by {song.Song.Arranged}" : "");
        if (!Write(data, what)) { LibraryStatus = "Not written: " + Status; return false; }
        LibraryStatus = $"Song {slot:X2} is now \"{title}\" ({data.Length - 2:N0} bytes" + (bars > 0 ? $", its first {bars} bars" : "") + ")." +
                        (Ctx.Rom.Length > before ? " The ROM grew to make room for it." : "") +
                        (song.Song.Arranged.Length > 0 ? $" Credit {song.Song.Arranged} for the arrangement when you share your hack." : "");
        return true;
    }

    // the radio (Radio tab): the game's songs, or the library's (the ones the search finds)
    public Common.MusicRadio Radio { get; }

    private List<Common.MusicRadio.Track> RadioGameTracks()
    {
        var rom = Ctx?.Rom;
        if (rom == null) return new();
        return Enumerable.Range(0, LufiaSound.SongCount).Select(s => new Common.MusicRadio.Track(
            s < Songs.Count ? Songs[s][4..].Trim() : $"Song {s:X2}", $"Song {s:X2} of this game", () => LufiaCompression.DecompressResource(rom, s, out _))).ToList();
    }

    private List<Common.MusicRadio.Track> RadioLibraryTracks()
    {
        var rom = Ctx?.Rom;
        var names = _sampleNames;
        if (rom == null || names == null) return new();
        // (as the village's song: the slot only gives the header)
        var current = LufiaCompression.DecompressResource(rom, 0x01, out _);
        return Library.Select(l => new Common.MusicRadio.Track(TitleOf(l.Song), RadioDetail(l.Song.Song), () =>
        {
            var sound = LufiaSound.Create(rom);
            try { return L1ForeignSongs.BuildChecked(current, l.Song.Song, names, rom, ref sound, out _); }
            finally { sound?.Dispose(); }
        })).ToList();
    }

    internal static string RadioDetail(MmlSong song) =>
        string.Join(", ", new[] { song.Album, song.Arranged.Length > 0 ? "arranged by " + song.Arranged : "" }.Where(x => x.Length > 0));

    private Common.MusicRadio.IRenderer? RadioStart(byte[] data)
    {
        var rom = Ctx?.Rom;
        if (rom == null || LufiaSound.Create(rom) is not { } sound) return null;
        try { sound.PlaySongData(data); }
        catch (Exception) { sound.Dispose(); return null; }
        return Common.MusicRadio.Wrap(sound, sound.Render);
    }
}
