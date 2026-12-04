using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LufiaForge.Core.Audio;

namespace LufiaForge.Core.Lufia2.Randomizer;

// songs and monster pictures from other games (the Music and Sprites folders that come with lufia forge):
// - songs: mfvitools MML (MmlSong) played out and written as lufia 2 songs into the song numbers the shuffle uses
//   (towns, dungeons, the world map, battles, the story's moods; not the opening, the ending, jingles, the inn or the
//   casino). instruments by the name the song gives them -> a General MIDI program -> lufia 2's nearest sample (the
//   shared ones cost nothing, the song's own ones fit the most any game song loads, 0x12BD bytes), drums by name onto
//   the driver's drum notes. a song that doesn't fit the driver's room drops its quietest channels, or gets skipped
// - monster pictures: each battle sprite the monsters use gets a random picture no bigger than its own (a battle's
//   monsters share 64 squares of sprite room), as a new sprite. a sprite with several palettes (the same monster in
//   other colours) gets the picture's colours turned round the colour wheel for each, so they still look different
public static partial class L2Randomizer
{
    public const int OwnSampleBudget = 0x12BD;

    // samples a song can load into its own slots (20 and up): the game's 20-38 without the empty 25. and the shared
    // ones (00-1F) that are instruments rather than drums or empty slots
    private static readonly int[] OwnSamples = Enumerable.Range(0x20, 0x19).Where(s => s != 0x25).ToArray();
    private static readonly int[] SharedMelodic = { 0x0E, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x19, 0x1C, 0x1D, 0x1E, 0x1F };

    // the bytes a sample takes in sound RAM (its stream length, read like $80:98A5 does), -1 if there's none
    public static int SampleLength(RomBuffer rom, int id)
    {
        int entry = 0x0C0000 + (id & 0xFF) * 3;
        int word = rom.ReadUInt16Le(entry), high = rom.ReadByte(entry + 2);
        int y = (word & 0x7FFF) | 0x8000, rol = high << 1 | word >> 15;
        int bank = (rol + 0x98 + (rol >> 8)) & 0xFF;
        int at = L2Rom.SnesToFile(bank << 16 | y);
        return at + 2 <= rom.Length ? rom.ReadUInt16Le(at) : -1;
    }

    // ---- instrument names

    // a drum note of lufia 2's driver for a percussion name, or -1 if the name isn't a drum. toms pick high, middle or
    // low by the note played
    public static int DrumNote(string name, int pitch)
    {
        if (Regex.IsMatch(name, @"timp|steel ?drum|bell|glock|xylo|marimba|vibra")) return -1;
        if (Regex.IsMatch(name, @"kick|bass ?drum|\bbd\b|taiko|big ?drum")) return 0x24;
        if (Regex.IsMatch(name, @"snare|\bsd\b|clap|rim")) return 0x26;
        if (Regex.IsMatch(name, @"open ?h|ohh")) return 0x2E;
        if (Regex.IsMatch(name, @"crash|cymbal|ride|splash|china|gong")) return 0x31;
        if (Regex.IsMatch(name, @"tom|conga|bongo|timbale|tabla|djembe|cajon")) return pitch >= 64 ? 0x30 : pitch >= 55 ? 0x2D : 0x29;
        if (Regex.IsMatch(name, @"hat|\bhh\b|shaker|tamb|maraca|cabasa|triangle|cowbell|block|clave|agogo|noise|guiro|castanet|perc|whip|click")) return 0x2A;
        if (Regex.IsMatch(name, @"\bdrum")) return 0x24;
        return -1;
    }

    private static readonly (string Pattern, int Program)[] GmWords =
    {
        (@"e\.? ?piano|electric piano|rhodes", 4), (@"harpsi", 6), (@"clav", 7), (@"celest", 8), (@"glock", 9), (@"music ?box", 10),
        (@"vibra", 11), (@"marimba", 12), (@"xylo", 13), (@"bell|chime", 14), (@"dulcimer|santur", 15), (@"piano|keys", 0),
        (@"rock organ", 18), (@"organ", 19), (@"accordion", 21), (@"harmonica", 22),
        (@"slap", 36), (@"fretless", 35), (@"syn\w* ?bass", 38), (@"acoustic bass|upright|wood bass", 32), (@"pick bass", 34), (@"bass", 33),
        (@"distort|dist\b", 30), (@"overdriv|over drive", 29), (@"mute\w* guitar", 28), (@"electric guitar|e\.? ?guitar|clean", 27),
        (@"steel guitar", 25), (@"guitar|gtr", 24),
        (@"violin", 40), (@"viola", 41), (@"cello", 42), (@"contrabass", 43), (@"tremolo", 44), (@"pizz", 45), (@"harp", 46), (@"timp", 47),
        (@"syn\w* ?str", 50), (@"string|str\b|orch", 48), (@"choir|aah|chorus|vox|voice|vocal", 52), (@"ooh", 53), (@"hit|stab", 55),
        (@"mute\w* trumpet", 59), (@"trumpet|tpt", 56), (@"trombone|tbn", 57), (@"tuba", 58), (@"horn", 60), (@"brass", 61),
        (@"sax", 65), (@"english horn", 69), (@"oboe", 68), (@"bassoon", 70), (@"clarinet", 71), (@"piccolo", 72), (@"pan ?flute|pan ?pipe|panpipe", 75),
        (@"flute", 73), (@"recorder", 74), (@"bottle", 76), (@"shakuhachi", 77), (@"whistle", 78), (@"ocarina", 79),
        (@"square|pulse|chip|lead", 80), (@"saw", 81), (@"calliope", 82), (@"pad|warm|crystal|atmos", 89), (@"syn", 81),
        (@"sitar", 104), (@"banjo", 105), (@"shamisen", 106), (@"koto", 107), (@"kalimba|mbira", 108), (@"bagpipe", 109), (@"fiddle", 110),
        (@"steel ?drum", 114),
    };

    // a General MIDI program for an instrument name (piano when nothing matches)
    public static int GmProgramFor(string name)
    {
        foreach (var (pattern, program) in GmWords)
            if (Regex.IsMatch(name, pattern)) return program;
        return 0;
    }

    // how far apart two General MIDI programs sound: 0 the same, 1 the same family, 2 a related family, 4 otherwise
    internal static int GmDistance(int a, int b)
    {
        if (a == b) return 0;
        int fa = a / 8, fb = b / 8;
        if (fa == fb) return 1;
        int Group(int f) => f switch { 0 or 1 => 0, 2 => 1, 3 => 2, 4 or 5 or 6 => 3, 7 or 8 or 9 => 4, 10 or 11 => 5, 12 or 13 => 6, _ => 7 };
        // keys with mallets and guitars, strings with choirs and pads, brass with reeds and pipes, leads with pipes
        int ga = Group(fa), gb = Group(fb);
        if (ga == gb) return 2;
        var near = new HashSet<(int, int)> { (0, 2), (3, 6), (4, 5), (5, 6) };
        return near.Contains((Math.Min(ga, gb), Math.Max(ga, gb))) ? 3 : 4;
    }

    // ---- songs

    public sealed class ForeignSong
    {
        public string File { get; init; } = "";
        public MmlSong Song { get; init; } = null!;
        public string Label => Song.Title.Length > 0 ? $"{Song.Title}" + (Song.Album.Length > 0 ? $" ({Song.Album})" : "") : Path.GetFileNameWithoutExtension(File);
    }

    // names of the samples the files use, from every #WAVE line that says what it is (the most common words win)
    public static Dictionary<int, string> SampleNames(IEnumerable<MmlSong> songs) =>
        songs.SelectMany(s => s.Waves.Values).Where(w => w.Name.Length > 0 && Regex.IsMatch(w.Name, "[a-z]{3}"))
            .GroupBy(w => w.Sample).ToDictionary(g => g.Key, g => g.GroupBy(w => w.Name).OrderByDescending(n => n.Count()).First().Key);

    // a lufia 2 song file for an MML song, in the place of song slot (its header gives the channel voices and echo).
    // null with why when it can't be made to fit. fanfareTicks > 0: only the song's start, that long, repeating (the
    // victory fanfare's room is small). maxSize: the most bytes the song may take
    public static byte[]? BuildForeignSong(RomBuffer rom, int slot, MmlSong mml, IReadOnlyDictionary<int, string> sampleNames, out string why, bool loopFromStart = false,
        int fanfareTicks = 0, int maxSize = ForeignMaxSize)
    {
        why = "";
        var current = L2Songs.Read(rom, slot);
        string NameOf(int program) =>
            mml.Waves.TryGetValue(program, out var w) ? (w.Name.Length > 0 && Regex.IsMatch(w.Name, "[a-z]{3}") ? w.Name : sampleNames.GetValueOrDefault(w.Sample, "")) : "";

        // what each channel plays: per note its program's drum note (or -1) and GM program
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
                    channelNotes[ch].Add((e, program, DrumNote(name, e.A), GmProgramFor(name)));
                }
            }
        }
        // a channel is a drum channel when most of its notes are drums
        var drumChannel = channelNotes.Select(n => n.Count > 0 && n.Count(x => x.Drum >= 0) * 2 > n.Count).ToArray();

        // instruments: the most played first, each to the nearest sample (shared ones free, own ones within the budget)
        var wanted = channelNotes.Where((n, ch) => !drumChannel[ch]).SelectMany(n => n).Where(x => x.Drum < 0)
            .GroupBy(x => x.Program).OrderByDescending(g => g.Count()).Select(g => (Program: g.Key, Gm: g.First().Gm)).ToList();
        var own = new List<int>();
        int budget = OwnSampleBudget;
        var slotOf = new Dictionary<int, int>();
        foreach (var (program, gm) in wanted)
        {
            int Score(int sample) => GmDistance(gm, L2Songs.GmProgram(sample));
            var bestShared = SharedMelodic.OrderBy(Score).First();
            var ownChoices = OwnSamples.Where(s => !own.Contains(s) && SampleLength(rom, s) is int len && len > 8 && len <= budget).OrderBy(Score).ToList();
            var already = own.OrderBy(Score).FirstOrDefault(-1);
            int pick, slotNumber;
            if (already >= 0 && Score(already) <= Math.Min(Score(bestShared), ownChoices.Count > 0 ? Score(ownChoices[0]) : 9)) { pick = already; slotNumber = 0x20 + own.IndexOf(already); }
            else if (ownChoices.Count > 0 && Score(ownChoices[0]) < Score(bestShared) && own.Count < 0x1F)
            {
                pick = ownChoices[0]; own.Add(pick); budget -= SampleLength(rom, pick); slotNumber = 0x20 + own.Count - 1;
            }
            else { pick = bestShared; slotNumber = bestShared; }
            slotOf[program] = slotNumber;
        }

        int tempo = Math.Clamp((int)Math.Round(10000.0 / Math.Max(20, mml.Tempo)), 30, 255);
        var song = new SongCodec.Song { Tempo = tempo };
        var order = Enumerable.Range(0, 8).OrderByDescending(ch => channelNotes[ch].Count).ToList();
        // the driver set up like the game's songs do: the slot's own setup commands (FF xx yy before its first note:
        // levels, echo) in front of channel 0, and FF 03 00 first on every other channel. without a command like that
        // first, a channel that starts with a pan of 44 or more stops the driver answering (checked on the emulated
        // driver, 2026-11-30)
        var setup = L2Songs.Decode(current).Channels.FirstOrDefault(c => c.Count > 0)?
            .TakeWhile(e => e.Kind is not (SongCodec.Kind.Note or SongCodec.Kind.LoopStart))
            // (only the song-wide ones: FF 16 / FF 18 from the slot's song stopped the driver in other songs)
            .Where(e => e.Kind == SongCodec.Kind.Raw && e.Raw is { Length: 3 } r && r[0] == 0xFF && r[1] is 0x01 or 0x02 or 0x03 or 0x0D).ToList() ?? new();
        if (!setup.Any(e => e.Raw![1] == 0x03)) setup.Add(new SongCodec.Event(0, SongCodec.Kind.Raw, Raw: new byte[] { 0xFF, 0x03, 0x00 }));
        // where each channel goes: the instruments first, the drums last (7, 6, ...) like the game's songs. drums on
        // channel 0 stop the driver answering (checked on the emulated driver, 2026-11-30)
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
            if (target[ch] == 0) list.AddRange(setup.Select(e => e with { Tick = 0 }));
            else list.Add(new SongCodec.Event(0, SongCodec.Kind.Raw, Raw: new byte[] { 0xFF, 0x03, 0x00 }));
            int lastSlot = -1, noteAt = 0, lastVolume = -1, lastPan = -1, drumVolume = 100;
            // a drum channel: one volume and the middle, each hit's loudness goes in its velocity (every drum letter
            // sends its own volume and pan, and that many commands kept the driver too busy to answer)
            if (drumChannel[ch]) { list.Add(new SongCodec.Event(0, SongCodec.Kind.Pan, 64)); list.Add(new SongCodec.Event(0, SongCodec.Kind.Volume, 72)); }
            foreach (var e in mml.Channels[ch])
            {
                switch (e.Kind)
                {
                    case MmlSong.Kind.Note:
                    {
                        var info = channelNotes[ch][noteAt++];   // (the notes in the same order)
                        int gate = Math.Max(1, e.B - e.B / 8);
                        if (drumChannel[ch])
                        {
                            if (info.Drum < 0) break;
                            list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Note, info.Drum, gate, Math.Clamp(drumVolume * 3 / 4, 8, 120)));
                        }
                        else
                        {
                            if (info.Drum >= 0) break;
                            int slotNumber = slotOf.GetValueOrDefault(info.Program, 0x1E);
                            if (slotNumber != lastSlot) { list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Program, slotNumber)); lastSlot = slotNumber; }
                            // the game plays note n where MIDI has n + 12 (o5 c = MIDI 60 -> 48)
                            list.Add(new SongCodec.Event(e.Tick, SongCodec.Kind.Note, Math.Clamp(e.A - 12, 0, 0x6F), gate, 64));
                        }
                        break;
                    }
                    case MmlSong.Kind.Volume:
                    {
                        if (drumChannel[ch]) { drumVolume = e.A; break; }
                        int v = Math.Clamp((int)Math.Round(e.A * 0.55), 0, 120);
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
            // in time order: loop start, settings, the note, then loop end / end
            // (the setup commands stay first, OrderBy keeps their place)
            static int Rank(SongCodec.Event x) => x.Kind switch { SongCodec.Kind.Raw => -1, SongCodec.Kind.LoopStart => 0, SongCodec.Kind.Note => 2, SongCodec.Kind.LoopEnd or SongCodec.Kind.End => 3, _ => 1 };
            var sorted = list.OrderBy(x => x.Tick).ThenBy(Rank).ToList();
            // the whole channel repeats from its start (after the setup) instead of from the song's own loop point
            if (loopFromStart && sorted.Any(x => x.Kind == SongCodec.Kind.LoopStart))
            {
                sorted.RemoveAll(x => x.Kind == SongCodec.Kind.LoopStart);
                sorted.Insert(sorted.TakeWhile(x => x.Kind == SongCodec.Kind.Raw).Count(), new SongCodec.Event(0, SongCodec.Kind.LoopStart, 0));
            }
            list.Clear(); list.AddRange(sorted);
            if (!list.Any(x => x.Kind == SongCodec.Kind.Note)) list.Clear();
        }
        if (fanfareTicks > 0) CutToFanfare(song, fanfareTicks);
        EvenLoops(song);

        // the header: the slot's, with the title as its name, the shared samples kept (+18 = 0) and our sample list
        var file = (byte[])current.Clone();
        if (file.Length < 2 + L2Songs.HeaderSize) Array.Resize(ref file, 2 + L2Songs.HeaderSize);
        string title = new string(mml.Title.ToUpperInvariant().Where(c => c is >= ' ' and < (char)0x7F).Take(12).ToArray()).PadRight(12);
        for (int i = 0; i < 12; i++) file[2 + 4 + i] = (byte)title[i];
        file[2 + 0x18] = 0;
        for (int i = 0; i < 0x20; i++) file[2 + 0x30 + i] = (byte)(i < own.Count ? own[i] : 0xFF);

        // too big for the driver's room: the channels with the fewest notes go, down to 3
        var dropped = new List<int>();
        while (true)
        {
            try
            {
                var copy = new SongCodec.Song { Tempo = song.Tempo };
                for (int ch = 0; ch < 8; ch++) { copy.Drum[ch] = song.Drum[ch]; copy.Channels[ch].AddRange(dropped.Contains(ch) ? Enumerable.Empty<SongCodec.Event>() : song.Channels[ch]); }
                if (!copy.Channels.Any(c => c.Any(e => e.Kind == SongCodec.Kind.Note))) { why = "no notes"; return null; }
                var warnings = new List<string>();
                var built = L2Songs.Build(copy, file, warnings);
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

    // a song is unpacked at $7E:2022 before it goes to the sound chip ($80:941A), and the text layer's tilemap
    // buffer starts at $7E:3000: a bigger song writes over it (a victory song over the battle's results text). the
    // game's own songs all stay below it except the ending's
    public const int ForeignMaxSize = 0x3000 - 0x2022;

    // the victory fanfare (KACHI): songs from other games give it one too (it plays until the results are read)
    public const int VictorySong = 0x1D;
    // the battles' songs and the victory fanfare: no name banner for them
    private static readonly int[] BattleSongs = { 0x18, 0x19, 0x1B, 0x1C, 0x1D };
    public static bool IsBattleSong(int slot) => BattleSongs.Contains(slot);
    // the victory song unpacks at the end of a battle, while the battle's own tilemaps sit in the unpack buffer
    // ($7E:2000-): a song bigger than the game's own fanfare (0x366 bytes) broke the battle's background in the
    // results (checked in the game 2026-12-01). so the fanfare is the start of a song, as many bars as fit
    public const int VictoryMaxSize = 0x366;

    // only the first ticks of every channel, repeating: a fanfare out of a song's start
    public static void CutToFanfare(SongCodec.Song song, int ticks)
    {
        static int Rank(SongCodec.Event x) => x.Kind switch { SongCodec.Kind.Raw => -1, SongCodec.Kind.LoopStart => 0, SongCodec.Kind.Note => 2, SongCodec.Kind.LoopEnd or SongCodec.Kind.End => 3, _ => 1 };
        for (int ch = 0; ch < 8; ch++)
        {
            var list = song.Channels[ch];
            var kept = list.Where(e => e.Kind is not (SongCodec.Kind.LoopStart or SongCodec.Kind.LoopEnd or SongCodec.Kind.End) && e.Tick < ticks)
                .Select(e => e.Kind == SongCodec.Kind.Note && e.Tick + e.B > ticks ? e with { B = Math.Max(1, ticks - e.Tick) } : e).ToList();
            list.Clear();
            if (!kept.Any(e => e.Kind == SongCodec.Kind.Note)) continue;
            kept.Add(new SongCodec.Event(0, SongCodec.Kind.LoopStart, 0));
            kept.Add(new SongCodec.Event(ticks, SongCodec.Kind.LoopEnd, 0));
            list.AddRange(kept.OrderBy(e => e.Tick).ThenBy(Rank));
        }
    }

    // channels that repeat with another length than the rest drift apart a little more every time round: after a
    // minute or two the drums, the bass and the tune play different bars, like two songs at once (the user's game,
    // 2026-12-01: Costa del Sol's drums looped 6150 ticks to the others' 6144, Battle 2 had 4224, 4608 and 4704). the
    // song's loop length is the one most of its notes repeat with; a channel with another one (that isn't a part of
    // it, like a one-bar drum pattern) is cut there or waits there, and a channel the parser ran out to its end with
    // no loop of its own gets the song's loop too. returns how many channels changed
    public static int EvenLoops(SongCodec.Song song)
    {
        static int Rank(SongCodec.Event x) => x.Kind switch { SongCodec.Kind.Raw => -1, SongCodec.Kind.LoopStart => 0, SongCodec.Kind.Note => 2, SongCodec.Kind.LoopEnd or SongCodec.Kind.End => 3, _ => 1 };
        var loops = new List<(int Start, int Length, int Notes)>();
        for (int ch = 0; ch < 8; ch++)
        {
            var list = song.Channels[ch];
            int ls = list.FindIndex(e => e.Kind == SongCodec.Kind.LoopStart), le = list.FindIndex(e => e.Kind == SongCodec.Kind.LoopEnd);
            if (ls >= 0 && le > ls) loops.Add((list[ls].Tick, list[le].Tick - list[ls].Tick, list.Count(e => e.Kind == SongCodec.Kind.Note)));
        }
        if (loops.Count == 0) return 0;
        int length = loops.GroupBy(l => l.Length).OrderByDescending(g => g.Sum(l => l.Notes)).First().Key;
        int songStart = loops.GroupBy(l => l.Start).OrderByDescending(g => g.Sum(l => l.Notes)).First().Key;
        if (length <= 0) return 0;
        int changed = 0;
        for (int ch = 0; ch < 8; ch++)
        {
            var list = song.Channels[ch];
            if (!list.Any(e => e.Kind == SongCodec.Kind.Note)) continue;
            int ls = list.FindIndex(e => e.Kind == SongCodec.Kind.LoopStart), le = list.FindIndex(e => e.Kind == SongCodec.Kind.LoopEnd);
            int start;
            if (ls >= 0 && le > ls)
            {
                start = list[ls].Tick;
                int own = list[le].Tick - start;
                if (own == length || own > 0 && own < length && length % own == 0) continue;
            }
            else if (le < 0 && list.Max(e => e.Tick) > songStart + length) start = songStart;
            else continue;
            int end = start + length;
            var kept = new List<SongCodec.Event>();
            foreach (var e in list)
            {
                if (e.Kind is SongCodec.Kind.LoopEnd or SongCodec.Kind.End || e.Tick >= end) continue;
                kept.Add(e.Kind == SongCodec.Kind.Note && e.Tick + e.B > end ? e with { B = Math.Max(1, end - e.Tick) } : e);
            }
            if (!kept.Any(e => e.Kind == SongCodec.Kind.LoopStart)) kept.Add(new SongCodec.Event(start, SongCodec.Kind.LoopStart, 0));
            kept.Add(new SongCodec.Event(end, SongCodec.Kind.LoopEnd, 0));
            list.Clear();
            list.AddRange(kept.OrderBy(e => e.Tick).ThenBy(Rank));
            changed++;
        }
        return changed;
    }

    // plays a song file on lufia 2's own sound driver (L2Sound, the game's driver code on an emulated sound chip) past
    // its loop point: false if the driver ever stops answering. some converted songs stopped it (how their loops are
    // laid out, not found out exactly, 2026-11-30), and in the game that would stop the music for good. true when the
    // emulated chip isn't there (lufia_spc.dll missing)
    public static bool PlaysOnDriver(L2Sound? sound, byte[] data, out string why)
    {
        why = "";
        if (sound == null) return true;
        try
        {
            if (!sound.PlaySongData(data)) { why = "the driver doesn't take it"; return false; }
            var song = L2Songs.Decode(data);
            int ticks = song.Channels.SelectMany(c => c).Where(e => e.Kind is SongCodec.Kind.LoopEnd or SongCodec.Kind.End).Select(e => e.Tick).DefaultIfEmpty(0).Max();
            int seconds = Math.Clamp((int)Math.Ceiling(ticks * song.Tempo * 125e-6) + 10, 30, 240);
            var buffer = new short[L2Sound.SampleRate * 2];
            for (int s = 0; s < seconds; s++) { sound.Render(buffer, buffer.Length); sound.Status(); }
            sound.Stop();
            return true;
        }
        catch (Exception ex) { why = ex.Message; return false; }
    }

    // a song file that's checked on the driver (as it is, else repeating from its start), or null
    public static byte[]? BuildCheckedForeignSong(RomBuffer rom, int slot, MmlSong mml, IReadOnlyDictionary<int, string> sampleNames, ref L2Sound? sound, out string why,
        int fanfareTicks = 0, int maxSize = ForeignMaxSize)
    {
        why = "";
        foreach (bool fromStart in new[] { false, true })
        {
            var data = BuildForeignSong(rom, slot, mml, sampleNames, out why, fromStart, fanfareTicks, maxSize);
            if (data == null) return null;
            if (PlaysOnDriver(sound, data, out why)) return data;
            // a driver that stopped answering is no good for the next song: a new one
            sound?.Dispose();
            sound = L2Sound.Create(rom);
        }
        why = "the game's sound driver stopped answering while it played: " + why;
        return null;
    }

    // reads every .mml file of the folder (ones that don't read are left out)
    public static List<ForeignSong> ReadForeignSongs(string folder)
    {
        var list = new List<ForeignSong>();
        if (!Directory.Exists(folder)) return list;
        foreach (var path in Directory.EnumerateFiles(folder, "*.mml", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var song = MmlSong.Parse(File.ReadAllText(path));
                if (song.Channels.Any(c => c.Any(e => e.Kind == MmlSong.Kind.Note))) list.Add(new ForeignSong { File = path, Song = song });
            }
            catch (Exception) { }
        }
        return list;
    }

    // every song number the shuffle uses gets a song from the folder
    private static void ForeignSongs(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        var songs = ReadForeignSongs(options.MusicFolder);
        if (songs.Count == 0) throw new InvalidOperationException($"no songs were found in {options.MusicFolder}");
        var names = SampleNames(songs.Select(s => s.Song));
        var rng = new Rng(options.Seed, "songs from other games");
        var pool = songs.ToList();
        rng.Shuffle(pool);
        int next = 0, done = 0, skipped = 0, banners = 0;
        // every song is played on the game's own driver before it goes in (the driver of the rom as it is now)
        L2Sound? sound = null;
        try { sound = L2Sound.Create(rom); } catch (Exception) { }
        try
        {
        foreach (int slot in SongKinds.SelectMany(k => k).Append(VictorySong))
        {
            byte[]? data = null;
            ForeignSong? used = null;
            int bars = 0;
            while (data == null && next < pool.Count)
            {
                var candidate = pool[next++];
                if (slot == VictorySong)
                {
                    // the song's first 8 bars, or 4, or 2: whatever fits the fanfare's room
                    foreach (int b in new[] { 8, 4, 2 })
                    {
                        data = BuildCheckedForeignSong(rom, slot, candidate.Song, names, ref sound, out _, b * MmlSong.TicksPerWhole, VictoryMaxSize);
                        if (data != null) { bars = b; break; }
                    }
                }
                else data = BuildCheckedForeignSong(rom, slot, candidate.Song, names, ref sound, out _);
                if (data == null) skipped++; else used = candidate;
            }
            if (data == null || used == null) break;
            L2Rom.WriteFile(rom, slot, data);
            // its name on screen when it starts: "title - game" when that fits, else the title
            string name = used.Song.Title.Length > 0 ? used.Song.Title : Path.GetFileNameWithoutExtension(used.File);
            string both = used.Song.Album.Length > 0 ? $"{name} - {used.Song.Album}" : name;
            // (not the battle songs and the victory fanfare: no name pops up in a battle)
            if (!BattleSongs.Contains(slot))
                try { L2SongBanner.SetTitle(rom, slot, L2SongBanner.Letters(both).EndsWith("..") ? name : both); banners++; }
                catch (InvalidOperationException) { }
            done++;
            // a block a song, the way beyond chaos lists them: the song, the game, who wrote it, who arranged it
            string head = $"{slot:X2}. {L2SongNames.Get(slot)}".PadRight(22) + "-> ";
            var song = new List<string> { head + (used.Song.Title.Length > 0 ? used.Song.Title : Path.GetFileNameWithoutExtension(used.File)) + (bars > 0 ? $" (its first {bars} bars)" : "") };
            string pad = new(' ', head.Length);
            if (used.Song.Album.Length > 0) song.Add(pad + used.Song.Album);
            if (used.Song.Composer.Length > 0) song.Add(pad + "Composed by " + used.Song.Composer);
            if (used.Song.Arranged.Length > 0) song.Add(pad + "Arranged by " + used.Song.Arranged);
            report.AddBlock(L2RandomizerReport.Music, string.Join("\n", song));
        }
        }
        finally { sound?.Dispose(); }
        report.Summary.Add($"Music: {done} songs come from other games ({songs.Count} in the folder" + (skipped > 0 ? $", {skipped} tried didn't fit" : "") + ")" +
                           (banners > 0 ? "; each one's name shows at the top of the screen for 3 seconds when it starts in a town or dungeon." : "."));
    }

    // ---- monster pictures

    public sealed record ForeignPicture(string File, int Width, int Height);

    // the pictures of the folder with their sizes (from the PNG header, nothing decoded yet)
    public static List<ForeignPicture> ReadForeignPictures(string folder)
    {
        var list = new List<ForeignPicture>();
        if (!Directory.Exists(folder)) return list;
        var head = new byte[24];
        foreach (var path in Directory.EnumerateFiles(folder, "*.png", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                using var f = File.OpenRead(path);
                if (f.Read(head, 0, 24) < 24 || head[12] != 'I' || head[13] != 'H') continue;
                int w = head[16] << 24 | head[17] << 16 | head[18] << 8 | head[19], h = head[20] << 24 | head[21] << 16 | head[22] << 8 | head[23];
                if (w is > 0 and <= 240 && h is > 0 and <= 240) list.Add(new ForeignPicture(path, w, h));
            }
            catch (Exception) { }
        }
        return list;
    }

    // a picture as colour numbers (0 see-through) in a box of 16 x 16 squares, with its colours (BGR555), or null when
    // it has more than 15 colours. see-through: the PNG's own, else the top left pixel's colour
    public static (int Width, int Height, byte[] Pixels, int[] Colours)? LoadForeignPicture(string path)
    {
        var decoder = BitmapDecoder.Create(new Uri(path), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var bgra = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Bgra32, null, 0);
        int w = bgra.PixelWidth, h = bgra.PixelHeight;
        var px = new byte[w * h * 4];
        bgra.CopyPixels(px, w * 4, 0);
        bool anyClear = false;
        for (int i = 3; i < px.Length; i += 4) if (px[i] < 128) { anyClear = true; break; }
        uint corner = BitConverter.ToUInt32(px, 0) | 0xFF000000;
        var colours = new List<uint>();
        var index = new byte[w * h];
        for (int i = 0; i < w * h; i++)
        {
            uint c = BitConverter.ToUInt32(px, i * 4);
            if (anyClear ? (c >> 24) < 128 : (c | 0xFF000000) == corner) continue;
            // the game's colours are 5 bits each: colours that differ less than that are one colour
            uint key = c & 0x00F8F8F8;
            int at = colours.IndexOf(key);
            if (at < 0) { if (colours.Count == 15) return null; colours.Add(key); at = colours.Count - 1; }
            index[i] = (byte)(at + 1);
        }
        if (colours.Count == 0) return null;
        // the box: 16 x 16 squares, the picture at the bottom, in the middle
        int bw = (w + 15) / 16 * 16, bh = (h + 15) / 16 * 16, ox = (bw - w) / 2, oy = bh - h;
        var box = new byte[bw * bh];
        for (int y = 0; y < h; y++) Array.Copy(index, y * w, box, (y + oy) * bw + ox, w);
        var bgr = new int[16];
        for (int k = 0; k < colours.Count; k++)
        {
            uint c = colours[k];
            int r = (int)(c >> 16 & 0xFF) >> 3, g = (int)(c >> 8 & 0xFF) >> 3, b = (int)(c & 0xFF) >> 3;
            bgr[k + 1] = r | g << 5 | b << 10;
        }
        return (bw, bh, box, bgr);
    }

    // every monster (by name: the game's twice-met bosses are one) gets a picture of its own from the folder, and no
    // picture is used twice. the first ones go into new sprite numbers (121 of them); after that into the game's own
    // sprite numbers that no monster uses any more. a picture is never bigger than the monster's old sprite, and
    // since monsters that shared a sprite now each load their own, every battle with the monster is checked against
    // the 64 squares of sprite room (a smaller picture when it would run over)
    private static void ForeignMonsterLooks(RomBuffer rom, L2RandomizerOptions options, L2RandomizerReport report)
    {
        if (!L2MonsterSprites.CanInstall(rom, out var why)) throw new InvalidOperationException(why);
        var pictures = ReadForeignPictures(options.SpritesFolder);
        if (pictures.Count == 0) throw new InvalidOperationException($"no pictures were found in {options.SpritesFolder}");
        var rng = new Rng(options.Seed, "monster pictures from other games");
        var pool = pictures.ToList();
        var monsters = L2Battle.Monsters(rom);
        int gameSprites = L2MonsterSprites.GameCount;
        // the monsters by name, a kind with the same old sprite together, the old sprites in a random order (so a game
        // sprite number frees up once every monster that showed it has a new picture)
        var kinds = monsters.Where(m => m.Sprite >= 1 && m.Sprite <= L2MonsterSprites.Count(rom))
            .GroupBy(m => m.Name.Trim().ToUpperInvariant()).Select(g => g.ToList()).ToList();
        var bySprite = kinds.GroupBy(k => (int)k[0].Sprite).ToList();
        rng.Shuffle(bySprite);
        var order = bySprite.SelectMany(g => g).ToList();
        string folder = options.SpritesFolder.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        int changed = 0, kept = 0, reused = 0;
        foreach (var kind in order)
        {
            int oldSprite = kind[0].Sprite;
            var (tilesAcross, tilesDown, moves) = L2MonsterSprites.Size(rom, oldSprite);
            var (across, down) = L2MonsterSprites.Squares(tilesAcross, tilesDown);
            // the sprite number it gets: a new one while there are, else a game one no monster shows now
            int slot = -1;
            bool fresh = L2MonsterSprites.Count(rom) < L2MonsterSprites.MaxNumber;
            if (!fresh)
            {
                var shown = L2Battle.Monsters(rom).Select(m => (int)m.Sprite).ToHashSet();
                slot = Enumerable.Range(1, gameSprites).FirstOrDefault(s => !shown.Contains(s), -1);
                if (slot < 0) { kept += kind.Count; continue; }
            }
            int maxSquares = across * down;
            bool done = false;
            for (int tries = 0; tries < 60 && !done; tries++)
            {
                // fits its room, and not much smaller (at least half its squares) when there are such pictures
                bool Fits(ForeignPicture p) => (p.Width + 15) / 16 <= across && (p.Height + 15) / 16 <= down && (p.Width + 15) / 16 * ((p.Height + 15) / 16) <= maxSquares;
                var fit = pool.Where(Fits).ToList();
                if (fit.Count == 0) break;
                var near = fit.Where(p => (p.Width + 15) / 16 * ((p.Height + 15) / 16) * 2 >= maxSquares).ToList();
                var p = rng.Pick(near.Count > 0 ? near : fit);
                var picture = LoadForeignPicture(p.File);
                if (picture is not var (w, h, pixels, colours) || L2MonsterSprites.SizeProblem(w, h) != null) { pool.Remove(p); continue; }
                // try it: the sprite and the monsters, then every battle they're in
                var before = rom.ToArray();
                int sprite;
                if (fresh) sprite = L2MonsterSprites.AddPicture(rom, w, h, pixels, colours, moves);
                else { sprite = slot; L2MonsterSprites.ReplaceWithPicture(rom, slot, w, h, pixels, colours, moves); }
                foreach (var m in kind) { m.Sprite = (byte)sprite; m.Palette = 0; L2Battle.WriteMonster(rom, m); }
                var over = kind.SelectMany(m => L2BattleRoom.Overflows(rom, m.Index, sprite)).ToList();
                if (over.Count > 0)
                {
                    // too big beside the others in some battle: put it back and look for a smaller one
                    rom.ReplaceAll(before);
                    foreach (var m in kind) m.Sprite = (byte)oldSprite;
                    int worst = over.Max(o => o.Need.Squares);
                    maxSquares = Math.Min(maxSquares - 1, w / 16 * (h / 16) - (worst - L2BattleRoom.Squares));
                    if (maxSquares < 1) break;
                    continue;
                }
                pool.Remove(p);
                done = true;
                changed += kind.Count;
                if (!fresh) reused++;
                string file = p.File.StartsWith(folder, StringComparison.OrdinalIgnoreCase) ? p.File[folder.Length..] : Path.GetFileName(p.File);
                foreach (var m in kind) report.Note(m.Name, "LOOKS LIKE: " + Path.ChangeExtension(file, null));
            }
            if (!done) kept += kind.Count;
        }
        report.Summary.Add($"Monster looks: {changed} monsters got pictures from other games, each kind its own ({pictures.Count} in the folder" +
                           (reused > 0 ? $"; {reused} went into sprite numbers the game's own monsters no longer show" : "") + ")" +
                           (kept > 0 ? $"; {kept} kept their own look (no picture fit)." : "."));
    }
}
