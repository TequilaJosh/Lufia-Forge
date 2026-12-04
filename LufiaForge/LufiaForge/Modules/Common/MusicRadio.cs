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
    public sealed record Track(string Title, string Detail, Func<byte[]?> Build);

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
    private List<Track> _queue = new();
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

    public MusicRadio(Station station)
    {
        _station = station;
        _timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => Tick();
        SoundPreview.Stopping += () => { if (!_starting) StopRadio(); };
    }

    // the other station's button
    public bool GameSongs { get => !OtherGames; set => OtherGames = !value; }

    // another station picked while it plays: start over on it
    partial void OnOtherGamesChanged(bool value) { OnPropertyChanged(nameof(GameSongs)); if (IsOn) StartRadio(); }

    private bool _starting;

    [RelayCommand]
    public void StartRadio()
    {
        if (!SpcNative.Available) { RadioStatus = "The sound chip emulator (lufia_spc.dll) isn't available."; return; }
        List<Track> tracks;
        try { tracks = OtherGames ? _station.LibraryTracks() : _station.GameTracks(); }
        catch (Exception ex) { RadioStatus = "The songs couldn't be read: " + ex.Message; return; }
        if (tracks.Count == 0)
        {
            RadioStatus = OtherGames ? "No songs from other games to play (are they still being read, or does the search on their tab find nothing?)." : "No songs to play.";
            return;
        }
        // one radio at a time (lufia 1's page and lufia 2's each have one)
        if (_playing != null && _playing != this) _playing.StopRadio();
        _starting = true;
        try { SoundPreview.Stop(); }
        finally { _starting = false; }
        _queue = tracks;
        if (Shuffle) Mix(_queue);
        _at = -1;
        _generation++;
        _next = null;
        IsOn = true;
        _playing = this;
        RadioStatus = OtherGames ? $"{_queue.Count} songs from other games." : $"{_queue.Count} songs of this game.";
        _ = Advance(1);
    }

    [RelayCommand]
    private void NextSong() { if (IsOn) _ = Advance(1); }

    [RelayCommand]
    private void PreviousSong() { if (IsOn) { _next = null; _ = Advance(-1); } }

    [RelayCommand]
    public void StopRadio()
    {
        _generation++;
        _timer.Stop();
        Silence();
        _next = null;
        IsOn = false;
        if (_playing == this) _playing = null;
        NowPlaying = ""; NowDetail = ""; UpNext = "";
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

    // moves to the next (step 1) or the one before (-1) that plays, and starts it
    private async Task Advance(int step)
    {
        int generation = ++_generation;
        _timer.Stop();
        for (int tries = 0; tries < _queue.Count; tries++)
        {
            int index = Wrap(_at + step);
            byte[]? data;
            NowPlaying = _queue[index].Title; NowDetail = "Tuning in..."; UpNext = "";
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
                // the next one gets made while this one plays
                int after = Wrap(index + 1);
                if (after == 0 && Shuffle && step > 0) { var keep = _queue[index]; Mix(_queue); _queue.Remove(keep); _queue.Insert(0, keep); _at = 0; after = 1 % _queue.Count; }
                var track = _queue[after];
                _next = Task.Run(() => (Make(track), after));
                UpNext = "Up next: " + track.Title;
                return;
            }
            // it won't play: on to the one after it
            _at = index;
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
