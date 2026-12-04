using System.Text.RegularExpressions;
using LufiaForge.Core.Lufia2.Randomizer;

namespace LufiaForge.Core.Audio;

// the fan arrangements that come with lufia forge (mfvitools MML, the lufia 2 randomizer's Music folder) as lufia 1
// songs. the same idea as the lufia 2 converter (L2Randomizer.BuildForeignSong), on lufia 1's driver:
// - instruments by the name the song gives them -> a General MIDI program -> lufia 1's nearest instrument. 00-0C are
//   always in sound RAM, 10-1A get loaded by the song (8 at most, and no more bytes than the game's songs load)
// - drums by name onto drum channel notes (the game's drum channels use the same General MIDI numbers)
// - channels that loop out of step get evened (L2Randomizer.EvenLoops), too big songs lose their quietest channels
// - checked on the game's own driver (LufiaSound) before it goes in
public static class L1ForeignSongs
{
    // the game's biggest load list is song 24's (18, 11, 16: 0xF4B bytes of sound RAM)
    public const int OwnSampleBudget = 0xF4B;
    public const int MaxLoads = 8;
    private static readonly int[] Shared = Enumerable.Range(0x00, 0x0D).ToArray();
    private static readonly int[] Loadable = Enumerable.Range(0x10, 0x0B).ToArray();

    // a song gets unpacked at $7E:6000 ($00:8E13) before it goes to the sound chip, and on the world map the
    // encounter zones sit at $7E:7000 (read by the step code at $01:88F6): a bigger song would write over them. the
    // game's songs all stay below it except the ending's
    public const int MaxSize = 0x1000 - 2;

    // the victory fanfare (SYOURI2): only a song's first bars go in, repeating. it unpacks in the middle of the
    // battle ($08:8890), while the battle's pictures sit at $7E:6000-$7FFF ($08:D529, $08:D961), so it stays as
    // small as the game's own (0x2C0 bytes)
    public const int VictorySong = 0x1F;
    public const int VictoryMaxSize = 0x2C0;

    // levels: lufia 1's songs come out a third as loud with lufia 2's (volume x 0.55, notes at 64). these put them
    // near the game's own (RMS ~3400 against the game's 3400-4400, measured on the emulated chip 2026-12-03)
    private const double VolumeScale = 1.0;
    private const int Velocity = 100, DrumChannelVolume = 110, DrumVelocityPercent = 75;

    // fine tuning the game's songs give these instruments (F6 00 t 00 before their notes, 80 = as recorded)
    private static readonly Dictionary<int, int> Tuning = new()
    {
        [0x02] = 0x81, [0x03] = 0x7D, [0x04] = 0x7E, [0x0B] = 0x81, [0x11] = 0x7E, [0x16] = 0x82, [0x18] = 0x86,
    };

    // the bytes an instrument takes in sound RAM (its stream length)
    public static int SampleLength(RomBuffer rom, int id)
    {
        int pointer = Lufia1Constants.SnesAddressToFileOffset(0x098000) + id * 3;
        int bank = rom.ReadByte(pointer + 2), address = rom.ReadUInt16Le(pointer);
        return rom.ReadUInt16Le(Lufia1Constants.SnesAddressToFileOffset(bank, address));
    }

    // a lufia 1 song (unpacked, with its length word) for an MML song, in the place of song slot (it keeps the slot's
    // header). null with why when it can't be made to fit. loopFromStart: every channel repeats from its start.
    // fanfareTicks > 0: only the song's start, that long, repeating. maxSize: the most bytes the song may take
    public static byte[]? Build(byte[] current, MmlSong mml, IReadOnlyDictionary<int, string> sampleNames, RomBuffer rom, out string why,
        bool loopFromStart = false, int fanfareTicks = 0, int maxSize = MaxSize)
    {
        why = "";
        string NameOf(int program) =>
            mml.Waves.TryGetValue(program, out var w) ? (w.Name.Length > 0 && Regex.IsMatch(w.Name, "[a-z]{3}") ? w.Name : sampleNames.GetValueOrDefault(w.Sample, "")) : "";

        var channelNotes = new List<(MmlSong.Event Note, int Program, int Drum, int Gm)>[8];
        for (int ch = 0; ch < 8; ch++)
        {
            channelNotes[ch] = new();
            int program = 0x20;
            foreach (var e in mml.Channels[ch])
            {
                if (e.Kind == MmlSong.Kind.Program) program = e.A;
                else if (e.Kind == MmlSong.Kind.Note)
                {
                    string name = NameOf(program);
                    channelNotes[ch].Add((e, program, L2Randomizer.DrumNote(name, e.A), L2Randomizer.GmProgramFor(name)));
                }
            }
        }
        var drumChannel = channelNotes.Select(n => n.Count > 0 && n.Count(x => x.Drum >= 0) * 2 > n.Count).ToArray();

        // instruments: the most played first, each to the nearest one (00-0C free, 10-1A within the load budget)
        var wanted = channelNotes.Where((n, ch) => !drumChannel[ch]).SelectMany(n => n).Where(x => x.Drum < 0)
            .GroupBy(x => x.Program).OrderByDescending(g => g.Count()).Select(g => (Program: g.Key, Gm: g.First().Gm)).ToList();
        var load = new List<int>();
        int budget = OwnSampleBudget;
        var instrumentOf = new Dictionary<int, int>();
        foreach (var (program, gm) in wanted)
        {
            int Score(int i) => L2Randomizer.GmDistance(gm, SongCodec.Lufia1GmProgram(i));
            int bestShared = Shared.OrderBy(Score).First();
            int already = load.OrderBy(Score).FirstOrDefault(-1);
            var choices = load.Count < MaxLoads
                ? Loadable.Where(i => !load.Contains(i) && SampleLength(rom, i) is int len && len > 8 && len <= budget).OrderBy(Score).ToList()
                : new List<int>();
            int pick;
            if (already >= 0 && Score(already) <= Math.Min(Score(bestShared), choices.Count > 0 ? Score(choices[0]) : 9)) pick = already;
            else if (choices.Count > 0 && Score(choices[0]) < Score(bestShared)) { pick = choices[0]; load.Add(pick); budget -= SampleLength(rom, pick); }
            else pick = bestShared;
            instrumentOf[program] = pick;
        }

        int tempo = Math.Clamp((int)Math.Round(10000.0 / Math.Max(20, mml.Tempo)), 30, 255);
        var song = new SongCodec.Song { Tempo = tempo };
        var order = Enumerable.Range(0, 8).OrderByDescending(ch => channelNotes[ch].Count).ToList();
        // where each channel goes: the instruments first, the drums last (7, 6, ...) like the game's songs
        var target = new int[8];
        {
            var melodic = Enumerable.Range(0, 8).Where(ch => !drumChannel[ch] && channelNotes[ch].Count > 0).ToList();
            var drums = Enumerable.Range(0, 8).Where(ch => drumChannel[ch]).ToList();
            var rest = Enumerable.Range(0, 8).Except(melodic).Except(drums).ToList();
            var free = new List<int>(Enumerable.Range(0, 8));
            foreach (int ch in melodic) { target[ch] = free[0]; free.RemoveAt(0); }
            foreach (int ch in drums) { target[ch] = free[^1]; free.RemoveAt(free.Count - 1); }
            foreach (int ch in rest) { target[ch] = free[0]; free.RemoveAt(0); }
        }
        order = order.Select(ch => target[ch]).ToList();
        for (int ch = 0; ch < 8; ch++)
        {
            var list = song.Channels[target[ch]];
            song.Drum[target[ch]] = drumChannel[ch];
            int lastInstrument = -1, lastTune = 0x80, noteAt = 0, lastVolume = -1, lastPan = -1, drumVolume = 100;
            // a drum channel: one volume, each hit's loudness in its velocity (like the game's drum channels)
            if (drumChannel[ch]) list.Add(new SongCodec.Event(0, SongCodec.Kind.Volume, DrumChannelVolume));
            foreach (var e in mml.Channels[ch])
            {
                switch (e.Kind)
                {
                    case MmlSong.Kind.Note:
                    {
                        var info = channelNotes[ch][noteAt++];
                        int gate = Math.Max(1, e.B - e.B / 8);
                        if (drumChannel[ch])
                        {
                            if (info.Drum < 0) break;
                            list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Note, info.Drum, gate, Math.Clamp(drumVolume * DrumVelocityPercent / 100, 8, 127)));
                        }
                        else
                        {
                            if (info.Drum >= 0) break;
                            int instrument = instrumentOf.GetValueOrDefault(info.Program, 0x06);
                            if (instrument != lastInstrument)
                            {
                                int tune = Tuning.GetValueOrDefault(instrument, 0x80);
                                if (tune != lastTune) { list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Raw, Raw: new byte[] { 0xF6, 0, (byte)tune, 0 })); lastTune = tune; }
                                list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Program, instrument));
                                lastInstrument = instrument;
                            }
                            // the game plays note n where MIDI has n + 12
                            list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Note, Math.Clamp(e.A - SongCodec.Lufia1Transpose, 0, 0x6F), gate, Velocity));
                        }
                        break;
                    }
                    case MmlSong.Kind.Volume:
                    {
                        if (drumChannel[ch]) { drumVolume = e.A; break; }
                        int v = Math.Clamp((int)Math.Round(e.A * VolumeScale), 0, 120);
                        if (v != lastVolume) { list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Volume, v)); lastVolume = v; }
                        break;
                    }
                    case MmlSong.Kind.Pan:
                    {
                        if (drumChannel[ch]) break;
                        int p = Math.Clamp(e.A, 0, 127);
                        if (p != lastPan) { list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Pan, p)); lastPan = p; }
                        break;
                    }
                    case MmlSong.Kind.LoopStart: list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.LoopStart, 0)); break;
                    case MmlSong.Kind.LoopEnd: list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.LoopEnd, 0)); break;
                    case MmlSong.Kind.End: list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.End)); break;
                }
            }
            static int Rank(SongCodec.Event x) => x.Kind switch { SongCodec.Kind.LoopStart => 0, SongCodec.Kind.Note => 2, SongCodec.Kind.LoopEnd or SongCodec.Kind.End => 3, _ => 1 };
            var sorted = list.OrderBy(x => x.Tick).ThenBy(Rank).ToList();
            if (loopFromStart && sorted.Any(x => x.Kind == SongCodec.Kind.LoopStart))
            {
                sorted.RemoveAll(x => x.Kind == SongCodec.Kind.LoopStart);
                sorted.Insert(0, new SongCodec.Event(0, SongCodec.Kind.LoopStart, 0));
            }
            list.Clear(); list.AddRange(sorted);
            if (!list.Any(x => x.Kind == SongCodec.Kind.Note)) list.Clear();
        }
        if (fanfareTicks > 0) L2Randomizer.CutToFanfare(song, fanfareTicks);
        L2Randomizer.EvenLoops(song);

        // the header: the slot's, with the title as its name and our load list
        var header = current.Skip(2).Take(0x40).ToArray();
        if (header.Length < 0x40) Array.Resize(ref header, 0x40);
        string title = new string(mml.Title.ToUpperInvariant().Where(c => c is >= ' ' and < (char)0x7F).Take(12).ToArray()).PadRight(12);
        for (int i = 0; i < 12; i++) header[4 + i] = (byte)title[i];
        for (int i = 0; i < 8; i++) header[0x30 + i] = (byte)(i < load.Count ? load[i] : 0);

        // too big: the channels with the fewest notes go, down to 3
        var dropped = new List<int>();
        while (true)
        {
            try
            {
                var copy = new SongCodec.Song { Tempo = song.Tempo };
                for (int ch = 0; ch < 8; ch++) { copy.Drum[ch] = song.Drum[ch]; copy.Channels[ch].AddRange(dropped.Contains(ch) ? Enumerable.Empty<SongCodec.Event>() : song.Channels[ch]); }
                if (!copy.Channels.Any(c => c.Any(e => e.Kind == SongCodec.Kind.Note))) { why = "no notes"; return null; }
                var built = SongCodec.Encode(copy, header);
                if (built.Length - 2 > maxSize) throw new InvalidOperationException($"the song would be {built.Length - 2:X} bytes, more than the {maxSize:X} its place has");
                return built;
            }
            catch (InvalidOperationException ex)
            {
                var left = order.Where(ch => !dropped.Contains(ch) && song.Channels[ch].Any(e => e.Kind == SongCodec.Kind.Note)).ToList();
                if (left.Count <= 3) { why = ex.Message; return null; }
                dropped.Add(left[^1]);
            }
        }
    }

    // plays song data on lufia 1's own driver past its loop point: false if the driver ever stops answering. true
    // when the emulated chip isn't there
    public static bool PlaysOnDriver(LufiaSound? sound, byte[] data, out string why)
    {
        why = "";
        if (sound == null) return true;
        try
        {
            sound.PlaySongData(data);
            var song = SongCodec.Decode(data);
            int ticks = song.Channels.SelectMany(c => c).Where(e => e.Kind is SongCodec.Kind.LoopEnd or SongCodec.Kind.End).Select(e => e.Tick).DefaultIfEmpty(0).Max();
            int seconds = Math.Clamp((int)Math.Ceiling(ticks * song.Tempo * 125e-6) + 10, 30, 240);
            var buffer = new short[LufiaSound.SampleRate * 2];
            for (int s = 0; s < seconds; s++) { sound.Render(buffer, buffer.Length); sound.SyncPoint(); }
            sound.StopMusic();
            return true;
        }
        catch (Exception ex) { why = ex.Message; return false; }
    }

    // a song that's checked on the driver (as it is, else repeating from its start), or null
    public static byte[]? BuildChecked(byte[] current, MmlSong mml, IReadOnlyDictionary<int, string> sampleNames, RomBuffer rom, ref LufiaSound? sound, out string why,
        int fanfareTicks = 0, int maxSize = MaxSize)
    {
        why = "";
        foreach (bool fromStart in new[] { false, true })
        {
            var data = Build(current, mml, sampleNames, rom, out why, fromStart, fanfareTicks, maxSize);
            if (data == null) return null;
            if (PlaysOnDriver(sound, data, out why)) return data;
            sound?.Dispose();
            sound = LufiaSound.Create(rom);
        }
        why = "the game's sound driver stopped answering while it played: " + why;
        return null;
    }
}
