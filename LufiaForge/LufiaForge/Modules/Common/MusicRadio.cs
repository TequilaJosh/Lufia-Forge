using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core.Audio;

namespace LufiaForge.Modules.Common;

// the Music pages' radio: plays songs one after another on the game's own sound driver, either the game's songs or
// the songs from other games (the library tab's search picks which). each song plays its intro and its loop twice
// (40 s to 3 min), fades out and the next one starts. it has its own sound chip, so it keeps playing while you
// pick songs or work on other pages; playing something on a Music page (or any Listen button) stops it
public partial class MusicRadio : ObservableObject
{
    // a song on the radio. Build makes its data (null = skip it); it may run on a background thread
    public sealed record Track(string Title, string Detail, Func<byte[]?> Build)
    {
        // its line in the playlist
        public string Text => Detail.Length > 0 ? $"{Title}  -  {Detail}" : Title;
    }

    // what the page gives the radio: its game's tracks, the library's tracks, how to start the driver on song
    // data (null when it won't play) and how to read the song back (for its length)
    public sealed record Station(Func<List<Track>> GameTracks, Func<List<Track>> LibraryTracks,
        Func<byte[], IRenderer?> Start, Func<byte[], SongCodec.Song> Decode);

    public interface IRenderer : IDisposable { void Render(short[] buffer, int count); }

    // a driver as a renderer
    public static IRenderer Wrap(IDisposable driver, Action<short[], int> render) => new Driver(driver, render);
    private sealed record Driver(IDisposable Owner, Action<short[], int> Fill) : IRenderer
    {
        public void Render(short[] buffer, int count) => Fill(buffer, count);
        public void Dispose() => Owner.Dispose();
    }

    private const int SampleRate = LufiaSound.SampleRate;
    private const double FadeSeconds = 4, MinSeconds = 40, MaxSeconds = 180, ShortJingle = 6;

    private readonly Station _station;
    // the songs in the order they play (shuffled or not), and the station they're from
    private List<Track> _queue = new(), _inOrder = new();
    private bool? _queueOtherGames;
    private int _at = -1;
    private int _generation;
    private Task<(byte[]? Data, int Index)>? _next;

    private IRenderer? _player;
    private AudioOut? _audio;
    private long _rendered, _length;
    private readonly System.Windows.Threading.DispatcherTimer _timer;
    private static MusicRadio? _playing;
    private volatile bool _heard;

    // for tests: the song playing has made a sound, and how far it is
    public bool WasHeard => _heard;
    public double PlayedSeconds => _rendered / (double)SampleRate;

    [ObservableProperty] private bool _otherGames;
    [ObservableProperty] private bool _shuffle = true;
    [ObservableProperty] private bool _isOn;
    [ObservableProperty] private string _nowPlaying = "";
    [ObservableProperty] private string _nowDetail = "";
    [ObservableProperty] private string _upNext = "";
    [ObservableProperty] private string _radioStatus = "";

    // the playlist (what the list shows) and the song playing in it. picking a song in the list plays it
    public System.Collections.ObjectModel.ObservableCollection<Track> Playlist { get; } = new();
    [ObservableProperty] private Track? _current;
    private bool _settingCurrent;

    public MusicRadio(Station station)
    {
        _station = station;
        _timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Tick();
        SoundPreview.Stopping += () => { if (!_starting) StopRadio(); };
    }

    // the other station's button
    public bool GameSongs { get => !OtherGames; set => OtherGames = !value; }

    // a station button clicked ("game" or "other"). both buttons get told again, so clicking the one that's
    // already picked doesn't leave it looking unpicked
    [RelayCommand]
    private void PickStation(string which)
    {
        OtherGames = which == "other";
        OnPropertyChanged(nameof(OtherGames));
        OnPropertyChanged(nameof(GameSongs));
    }

    // another station picked: its songs in the list, and if the radio is on, they start playing
    partial void OnOtherGamesChanged(bool value)
    {
        OnPropertyChanged(nameof(GameSongs));
        if (IsOn) StartRadio(); else LoadPlaylist();
    }

    // shuffle switched: the songs get mixed (or back in order), the one playing stays first
    partial void OnShuffleChanged(bool value)
    {
        if (_inOrder.Count == 0) return;
        var playing = IsOn && _at >= 0 && _at < _queue.Count ? _queue[_at] : null;
        _queue = _inOrder.ToList();
        if (value) Mix(_queue);
        if (playing != null) { _queue.Remove(playing); _queue.Insert(0, playing); _at = 0; Prefetch(); }
        else _at = -1;
        ShowPlaylist();
    }

    partial void OnCurrentChanged(Track? value)
    {
        if (_settingCurrent || value == null) return;
        PlayTrack(value);
    }

    private void SetCurrent(Track? track)
    {
        _settingCurrent = true;
        try { Current = track; }
        finally { _settingCurrent = false; }
    }

    private bool _starting;

    // reads the station's songs into the playlist (the view calls it when it shows, so the list is there before
    // anything plays; the songs from other games follow their tab's search). false when there are none
    public bool LoadPlaylist() => ReadTracks() is { } tracks && LoadPlaylist(tracks);

    private List<Track>? ReadTracks()
    {
        try { return OtherGames ? _station.LibraryTracks() : _station.GameTracks(); }
        catch (Exception ex) { RadioStatus = "The songs couldn't be read: " + ex.Message; return null; }
    }

    private bool LoadPlaylist(List<Track> tracks)
    {
        _inOrder = tracks;
        _queue = tracks.ToList();
        if (Shuffle) Mix(_queue);
        _queueOtherGames = OtherGames;
        _at = -1;
        _next = null;
        ShowPlaylist();
        if (tracks.Count == 0)
        {
            RadioStatus = OtherGames ? "No songs from other games to play (are they still being read, or does the search on their tab find nothing?)." : "No songs to play.";
            return false;
        }
        RadioStatus = OtherGames ? $"{_queue.Count} songs from other games." : $"{_queue.Count} songs of this game.";
        return true;
    }

    // the list again while the radio is off (a search typed in the meantime, the project changed)
    // (the same songs as before keep their order)
    public void EnsurePlaylist()
    {
        if (IsOn || ReadTracks() is not { } tracks) return;
        if (_queueOtherGames == OtherGames && tracks.Count > 0 && tracks.Select(t => (t.Title, t.Detail)).SequenceEqual(_inOrder.Select(t => (t.Title, t.Detail)))) return;
        LoadPlaylist(tracks);
    }

    private void ShowPlaylist()
    {
        Playlist.Clear();
        foreach (var t in _queue) Playlist.Add(t);
        SetCurrent(IsOn && _at >= 0 && _at < _queue.Count ? _queue[_at] : null);
    }

    [RelayCommand]
    public void StartRadio()
    {
        if (!SpcNative.Available) { RadioStatus = "The sound chip emulator (lufia_spc.dll) isn't available."; return; }
        if (IsOn || _queue.Count == 0 || _queueOtherGames != OtherGames) { StopSound(); if (!LoadPlaylist()) return; }
        TurnOn();
        _at = -1;
        _ = Advance(1);
    }

    // plays a song of the playlist (turns the radio on if it's off)
    public void PlayTrack(Track track)
    {
        if (!SpcNative.Available) { RadioStatus = "The sound chip emulator (lufia_spc.dll) isn't available."; return; }
        int index = _queue.IndexOf(track);
        if (index < 0) return;
        if (!IsOn) TurnOn();
        _at = index - 1;
        _next = null;
        _ = Advance(1);
    }

    private void TurnOn()
    {
        // one radio at a time (lufia 1's page and lufia 2's each have one)
        if (_playing != null && _playing != this) _playing.StopRadio();
        _starting = true;
        try { SoundPreview.Stop(); }
        finally { _starting = false; }
        _generation++;
        _next = null;
        IsOn = true;
        _playing = this;
    }

    [RelayCommand]
    private void NextSong() { if (IsOn) _ = Advance(1); }

    [RelayCommand]
    private void PreviousSong() { if (IsOn) { _next = null; _ = Advance(-1); } }

    [RelayCommand]
    public void StopRadio()
    {
        StopSound();
        IsOn = false;
        if (_playing == this) _playing = null;
        NowPlaying = ""; NowDetail = ""; UpNext = "";
        SetCurrent(null);
    }

    private void StopSound()
    {
        _generation++;
        _timer.Stop();
        Silence();
        _next = null;
    }

    private void Silence()
    {
        _audio?.Dispose(); _audio = null;
        if (_player != null) { lock (_player) _player.Dispose(); _player = null; }
    }

    private static void Mix(List<Track> list)
    {
        var rng = new Random();
        for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
    }

    // the next song gets made while this one plays
    private void Prefetch()
    {
        if (_queue.Count == 0) { _next = null; UpNext = ""; return; }
        int after = Wrap(_at + 1);
        var track = _queue[after];
        _next = Task.Run(() => (Make(track), after));
        UpNext = "Up next: " + track.Title;
    }

    // moves to the next (step 1) or the one before (-1) that plays, and starts it
    private async Task Advance(int step)
    {
        int generation = ++_generation;
        _timer.Stop();
        var skipped = new List<string>();
        for (int tries = 0; tries < _queue.Count; tries++)
        {
            int index = Wrap(_at + step);
            byte[]? data;
            NowPlaying = _queue[index].Title; NowDetail = "Tuning in..."; UpNext = "";
            SetCurrent(_queue[index]);
            if (_next != null && step > 0)
            {
                var (made, madeFor) = await _next;
                data = madeFor == index ? made : await Task.Run(() => Make(_queue[index]));
            }
            else data = await Task.Run(() => Make(_queue[index]));
            _next = null;
            if (generation != _generation) return;   // stopped, skipped or started over meanwhile
            _at = index;
            if (data != null && Play(_queue[index], data))
            {
                if (skipped.Count > 0)
                    RadioStatus = $"Skipped {string.Join(", ", skipped.Take(3).Select(t => $"\"{t}\""))}{(skipped.Count > 3 ? " and more" : "")}: no notes, or only a few seconds long.";
                else if (RadioStatus.StartsWith("Skipped")) RadioStatus = $"{_queue.Count} songs.";
                // round the list once: a new mix for the next time round (the one playing stays first)
                if (Wrap(index + 1) == 0 && Shuffle && step > 0 && _queue.Count > 2)
                {
                    var keep = _queue[index];
                    Mix(_queue); _queue.Remove(keep); _queue.Insert(0, keep); _at = 0;
                    ShowPlaylist();
                }
                Prefetch();
                return;
            }
            // it won't play: on to the one after it
            skipped.Add(_queue[index].Title);
            step = step > 0 ? 1 : -1;
        }
        RadioStatus = "None of the songs would play.";
        StopRadio();
    }

    private int Wrap(int i) => ((i % _queue.Count) + _queue.Count) % _queue.Count;

    private static byte[]? Make(Track track)
    {
        try { return track.Build(); } catch (Exception) { return null; }
    }

    private bool Play(Track track, byte[] data)
    {
        Silence();
        double seconds = Length(data);
        if (seconds <= 0) return false;
        IRenderer? player;
        try { player = _station.Start(data); } catch (Exception) { player = null; }
        if (player == null) return false;
        _player = player;
        _rendered = 0;
        _heard = false;
        _length = (long)(seconds * SampleRate);
        long fade = (long)(Math.Min(FadeSeconds, seconds / 4) * SampleRate);
        _audio = new AudioOut(SampleRate, (buffer, pairs) =>
        {
            lock (player) player.Render(buffer, pairs * 2);
            // the last seconds fade out
            for (int k = 0; k < pairs; k++)
            {
                long left = _length - (_rendered + k);
                if (left >= fade) continue;
                double gain = Math.Max(0, left / (double)fade);
                buffer[2 * k] = (short)(buffer[2 * k] * gain);
                buffer[2 * k + 1] = (short)(buffer[2 * k + 1] * gain);
            }
            _rendered += pairs;
            if (!_heard) for (int k = 0; k < pairs * 2; k++) if (Math.Abs((int)buffer[k]) > 500) { _heard = true; break; }
        });
        if (!_audio.Start()) { Silence(); RadioStatus = "No sound device."; StopRadio(); return false; }
        NowPlaying = track.Title;
        NowDetail = track.Detail + $" ({(int)seconds / 60}:{(int)seconds % 60:00})";
        _timer.Start();
        return true;
    }

    private void Tick()
    {
        if (!IsOn || _audio == null) return;
        if (_audio.Error != null || _rendered >= _length) _ = Advance(1);
    }

    // how long a song plays on the radio: its intro and its loop twice, or to its end when it doesn't repeat.
    // 0 = not worth playing (no notes, or a jingle of a few seconds)
    private double Length(byte[] data)
    {
        SongCodec.Song song;
        try { song = _station.Decode(data); } catch (Exception) { return 0; }
        if (!song.Channels.Any(c => c.Any(e => e.Kind == SongCodec.Kind.Note && e.B > 0))) return 0;
        double tick = song.Tempo * 125e-6;
        int loopEnd = 0, loopStart = 0, end = 0;
        foreach (var channel in song.Channels)
        {
            int le = channel.Where(e => e.Kind == SongCodec.Kind.LoopEnd).Select(e => e.Tick).DefaultIfEmpty(0).Max();
            if (le > loopEnd) { loopEnd = le; loopStart = channel.Where(e => e.Kind == SongCodec.Kind.LoopStart).Select(e => e.Tick).DefaultIfEmpty(0).Min(); }
            end = Math.Max(end, channel.Where(e => e.Kind == SongCodec.Kind.End).Select(e => e.Tick).DefaultIfEmpty(0).Max());
            end = Math.Max(end, channel.Where(e => e.Kind == SongCodec.Kind.Note).Select(e => e.Tick + e.B).DefaultIfEmpty(0).Max());
        }
        if (loopEnd > 0)
            return Math.Clamp((loopEnd + (loopEnd - loopStart)) * tick + FadeSeconds / 2, MinSeconds, MaxSeconds);
        double once = end * tick + 1.5;
        return once < ShortJingle ? 0 : Math.Min(once, MaxSeconds);
    }
}
