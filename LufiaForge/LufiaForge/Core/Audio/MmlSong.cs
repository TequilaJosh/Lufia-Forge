using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LufiaForge.Core.Audio;

// songs written in emberling's mfvitools MML (the Final Fantasy VI randomizers' song files), played out into timed
// notes per channel so another game's driver can be fed them. 192 ticks to a whole note (48 to a quarter, the same as
// SongCodec). what's read:
// - #WAVE program sample [name...], #def name= body, #cdef c body, #drum "k"=5f+ |8 v40 p60, #VARIANT delims [name]
//   (the first variant is played: text between the other variants' delimiters goes), #TITLE #ALBUM #COMPOSER #ARRANGED
// - 'macro' calls with tweaks ('st*v.67', 'fl+o1', 'kf*v,2'), drum letters inside their delimiter ("s8sss")
// - {n} channel starts (1-8), notes a-g with + -, r rests, ^ ties, lengths 1 2 3 4 6 8 12 16 24 32 48 64 with dots,
//   &n one-off length in ticks, l o < (up) > (down), t v p (first argument, or the target of a fade), @n @0xHH |h,
//   %k transpose, m n (adds to transpose), [n ... ] loops with j exits, $ and ; (loop back to $), $n ;n %jn labels
// everything else (echo, envelopes, vibrato, detune, tremolo...) is skipped
public sealed class MmlSong
{
    public enum Kind { Note, Volume, Pan, Program, Tempo, LoopStart, LoopEnd, End }

    // Note: A = pitch (octave * 12 + note, o5 c = 60), B = length in ticks. Volume / Pan / Tempo / Program: A
    public sealed record Event(int Tick, Kind Kind, int A, int B = 0);

    public const int TicksPerWhole = 192;

    public string Title { get; private set; } = "";
    public string Album { get; private set; } = "";
    public string Composer { get; private set; } = "";
    public string Arranged { get; private set; } = "";
    // program (0x20-0x2F) -> sample number and the name the file gives it (may be empty)
    public Dictionary<int, (int Sample, string Name)> Waves { get; } = new();
    public List<Event>[] Channels { get; } = Enumerable.Range(0, 8).Select(_ => new List<Event>()).ToArray();
    public List<string> Warnings { get; } = new();

    // the first tempo the song sets (120 if none)
    public int Tempo => Channels.SelectMany(c => c).Where(e => e.Kind == Kind.Tempo).OrderBy(e => e.Tick).Select(e => e.A).FirstOrDefault(120);

    private sealed record Drum(char Key, string Text);
    private sealed record Token(string Cmd, string Args, int Segment);

    public static MmlSong Parse(string text, int maxTicks = TicksPerWhole * 256)
    {
        var song = new MmlSong();
        song.Read(text, maxTicks);
        return song;
    }

    private void Read(string text, int maxTicks)
    {
        var lines = text.Replace("\r", "").Split('\n');
        var defs = new Dictionary<string, string>();
        var cdefs = new Dictionary<char, string>();
        var drums = new Dictionary<string, Drum>();
        var drumDelims = new HashSet<char>();
        var variants = new List<string>();
        var track = new StringBuilder();
        foreach (var raw in lines)
        {
            string line = raw.TrimEnd();
            if (line.StartsWith("#VARIANT")) { var parts = line[8..].Trim().Split(' ', 2); variants.Add(parts.Length > 0 ? parts[0] : ""); continue; }
        }
        // the first variant is played: the other variants' delimiters cut what's between them
        string keep = variants.Count > 0 ? variants[0] : "";
        var cut = variants.SelectMany(v => v).Where(c => !keep.Contains(c)).Distinct().ToList();
        string Variant(string s)
        {
            foreach (char d in cut)
            {
                var sb = new StringBuilder(); bool inside = false;
                foreach (char c in s) { if (c == d) { inside = !inside; continue; } if (!inside) sb.Append(c); }
                s = sb.ToString();
            }
            foreach (char d in keep) s = s.Replace(d.ToString(), "");
            return s;
        }

        foreach (var raw in lines)
        {
            string line = raw.TrimEnd();
            string lower = line.ToLowerInvariant();
            if (line.StartsWith("#"))
            {
                if (lower.StartsWith("#title")) Title = line[6..].Trim();
                else if (lower.StartsWith("#album")) Album = line[6..].Trim();
                else if (lower.StartsWith("#composer")) Composer = line[9..].Trim();
                else if (lower.StartsWith("#arranged")) Arranged = line[9..].Trim();
                else if (lower.StartsWith("#wave") || lower.StartsWith("#brr")) ReadWave(line[(lower.StartsWith("#wave") ? 5 : 4)..]);
                else if (lower.StartsWith("#cdef"))
                {
                    string rest = Variant(line[5..]).TrimStart();
                    if (rest.Length > 0) cdefs[char.ToLowerInvariant(rest[0])] = CutComment(rest[1..]).Trim().ToLowerInvariant();
                }
                else if (lower.StartsWith("#def"))
                {
                    string rest = line[4..];
                    int eq = rest.IndexOf('=');
                    if (eq > 0)
                    {
                        string name = rest[..eq].Replace("'", "").Replace("\"", "").Replace(" ", "").ToLowerInvariant();
                        defs[name] = Variant(CutComment(rest[(eq + 1)..])).ToLowerInvariant();
                    }
                }
                else if (lower.StartsWith("#drum")) ReadDrum(Variant(line[5..]), drums, drumDelims);
                continue;
            }
            track.Append(' ').Append(CutComment(line));
        }

        string body = Variant(track.ToString());
        body = Expand(body, defs).ToLowerInvariant();
        var tokens = new List<Token>();
        var starts = new Dictionary<int, int>();
        int segment = 1;
        Tokenize(body, tokens, starts, cdefs, drums, drumDelims, ref segment, 0);
        for (int ch = 1; ch <= 8; ch++)
            if (starts.TryGetValue(ch, out int at)) Play(tokens, at, Channels[ch - 1], maxTicks);
    }

    private static string CutComment(string s) { int hash = s.IndexOf('#'); return hash >= 0 ? s[..hash] : s; }

    // #WAVE 0x20 0x67 strings   (numbers with x are hex, others decimal; the rest of the line names it)
    private void ReadWave(string rest)
    {
        rest = rest.Split(';')[0];
        var nums = Regex.Matches(rest, @"0x[0-9a-fA-F]+|\b\d+\b").Cast<Match>().Take(2).ToList();
        if (nums.Count < 2) return;
        int Num(string t) => t.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToInt32(t[2..], 16) : int.Parse(t, CultureInfo.InvariantCulture);
        int program = Num(nums[0].Value), sample = Num(nums[1].Value);
        if (program is < 0x20 or > 0x2F) return;
        string name = rest[(nums[1].Index + nums[1].Length)..];
        Waves[program] = (sample, CleanName(name));
    }

    // the instrument words of a #WAVE comment: "- was 0x46 strings" -> "strings", "## Piano6" -> "piano6"
    public static string CleanName(string s)
    {
        s = Regex.Replace(s.ToLowerInvariant(), @"0x[0-9a-f]+|\b(was|formerly|originally|orig|from)\b", " ");
        s = Regex.Replace(s, @"[^a-z0-9 .()]", " ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    // #drum "s"=5f+ |8 v40 p60 %e0
    private static void ReadDrum(string rest, Dictionary<string, Drum> drums, HashSet<char> delims)
    {
        var m = Regex.Match(rest.Trim(), @"^(.)(.[+\-]?)\1=\s*([0-9]?)([a-gr^])([+\-]?)\s*(.*)$");
        if (!m.Success) return;
        char delim = m.Groups[1].Value[0];
        string key = m.Groups[2].Value.ToLowerInvariant();
        string octave = m.Groups[3].Value.Length > 0 ? m.Groups[3].Value : "5";
        string note = m.Groups[4].Value + m.Groups[5].Value;
        string parameters = Regex.Replace(m.Groups[6].Value.ToLowerInvariant(), @"\s+", " ");
        delims.Add(delim);
        // what a hit plays: its settings, its octave, its note (the length comes from the call)
        drums[delim + key] = new Drum(delim, $" {parameters} o{octave} {note}");
    }

    // 'name' calls replaced by their bodies, with tweaks (+o1 *v.67 *v,2 -o3), until none are left
    private static string Expand(string text, Dictionary<string, string> defs)
    {
        for (int pass = 0; pass < 32 && text.Contains('\''); pass++)
            text = Regex.Replace(text, @"'([^']*)'", m => Call(m.Groups[1].Value, defs));
        return text.Replace("'", "");
    }

    private static string Call(string inside, Dictionary<string, string> defs)
    {
        inside = inside.ToLowerInvariant().Replace(" ", "");
        int cutAt = inside.IndexOfAny(new[] { '+', '-', '*' });
        string name = cutAt >= 0 ? inside[..cutAt] : inside;
        if (!defs.TryGetValue(name, out var body)) return " ";
        if (cutAt < 0) return " " + body + " ";
        var tweaks = Regex.Matches(inside[cutAt..], @"([+\-*])(%?[a-z]+)([0-9.,]+)").Cast<Match>()
            .Select(t => (Op: t.Groups[1].Value[0], Cmd: t.Groups[2].Value, Index: t.Groups[3].Value.TakeWhile(c => c == ',').Count(), Value: t.Groups[3].Value.TrimStart(','))).ToList();
        if (tweaks.Count == 0) return " " + body + " ";
        // commands of the body (not inside nested quotes): letter(s) and their arguments
        var sb = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < body.Length;)
        {
            char c = body[i];
            if (c == '\'') { quoted = !quoted; sb.Append(c); i++; continue; }
            if (quoted || !(char.IsLetter(c) || c == '%')) { sb.Append(c); i++; continue; }
            int j = i + (c == '%' ? 1 : 0);
            if (j >= body.Length || !char.IsLetter(body[j])) { sb.Append(c); i++; continue; }
            string cmd = body.Substring(i, j - i + 1);
            int a = j + 1;
            while (a < body.Length && "0123456789,.-".Contains(body[a])) a++;
            string args = body[(j + 1)..a];
            var hits = tweaks.Where(t => t.Cmd == cmd).ToList();
            if (hits.Count > 0 && args.Length > 0 && !"abcdefg".Contains(cmd))
            {
                var parts = args.Split(',');
                foreach (var t in hits)
                {
                    if (t.Index >= parts.Length || parts[t.Index].Length == 0) continue;
                    if (!double.TryParse(parts[t.Index], NumberStyles.Float, CultureInfo.InvariantCulture, out double old)) continue;
                    if (!double.TryParse(t.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double by)) continue;
                    double v = t.Op switch { '*' => Math.Truncate(old * by), '+' => old + by, _ => old - by };
                    int cap = cmd is "v" or "p" && t.Index <= 1 ? 127 : 255;
                    parts[t.Index] = ((int)Math.Clamp(v, 0, cap)).ToString(CultureInfo.InvariantCulture);
                }
                args = string.Join(",", parts);
            }
            sb.Append(cmd).Append(args);
            i = a;
        }
        return " " + sb + " ";
    }

    // the text into commands; {n} marks where channel n starts, drum calls and #cdef letters go in as their text
    private static void Tokenize(string s, List<Token> tokens, Dictionary<int, int> starts, Dictionary<char, string> cdefs,
        Dictionary<string, Drum> drums, HashSet<char> drumDelims, ref int segment, int depth)
    {
        if (depth > 8) return;
        for (int i = 0; i < s.Length;)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '{')
            {
                int close = s.IndexOf('}', i);
                if (close < 0) close = s.Length;
                foreach (Match n in Regex.Matches(s[(i + 1)..close], @"\d+"))
                    if (int.TryParse(n.Value, out int ch) && ch is >= 1 and <= 8 && !starts.ContainsKey(ch)) starts[ch] = tokens.Count;
                i = close + 1;
                continue;
            }
            if (drumDelims.Contains(c))
            {
                int close = s.IndexOf(c, i + 1);
                if (close < 0) close = s.Length;
                Tokenize(DrumText(c, s[(i + 1)..close], drums), tokens, starts, cdefs, drums, drumDelims, ref segment, depth + 1);
                i = close + 1;
                continue;
            }
            if (cdefs.TryGetValue(c, out var macro)) { Tokenize(macro, tokens, starts, cdefs, drums, drumDelims, ref segment, depth + 1); i++; continue; }
            string cmd;
            if (c == '%' && i + 1 < s.Length && char.IsLetter(s[i + 1])) { cmd = s.Substring(i, 2); i += 2; }
            else if (char.IsLetter(c) || "^<>[]$;:&|@".Contains(c)) { cmd = c.ToString(); i++; }
            else { i++; continue; }
            int start = i;
            if (cmd == "|") { if (i < s.Length && Uri.IsHexDigit(s[i])) i++; }
            else if (cmd == "@" && i + 1 < s.Length && s[i] == '0' && s[i + 1] == 'x') { i += 2; while (i < s.Length && Uri.IsHexDigit(s[i]) && i < start + 4) i++; }
            else while (i < s.Length && "0123456789,.+-".Contains(s[i])) i++;
            tokens.Add(new Token(cmd, s[start..i], segment));
            if (cmd == ";") segment++;
        }
    }

    // a drum call ("s8sss s8") as plain commands: each key plays its drum's settings, octave and note at the length
    // that follows it. ! resets (state isn't tracked here, so it's skipped with what it names), \ and : are skipped
    private static string DrumText(char delim, string inside, Dictionary<string, Drum> drums)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < inside.Length;)
        {
            char c = inside[i];
            if (char.IsWhiteSpace(c) || c is '\\' or ':') { i++; continue; }
            if (c == '!')
            {
                i++;
                if (i < inside.Length && inside[i] == '!') { i++; continue; }
                if (i < inside.Length && inside[i] == '%') i++;
                if (i < inside.Length && char.IsLetter(inside[i])) i++;
                while (i < inside.Length && char.IsDigit(inside[i])) i++;
                continue;
            }
            if (c is '<' or '>' || char.IsDigit(c) && sb.Length == 0) { i++; continue; }
            string key = c.ToString();
            if (i + 1 < inside.Length && inside[i + 1] is '+' or '-' && drums.ContainsKey(delim + key + inside[i + 1])) key += inside[i + 1];
            i += key.Length;
            int start = i;
            while (i < inside.Length && "0123456789^.".Contains(inside[i])) i++;
            string length = inside[start..i];
            if (drums.TryGetValue(delim + key, out var drum))
            {
                // a length with ties (s8^16) plays as a note and ties
                var parts = length.Split('^');
                sb.Append(drum.Text).Append(parts[0]);
                foreach (var tie in parts.Skip(1)) sb.Append(" ^").Append(tie);
                sb.Append(' ');
            }
            else if (key == "r" || key == "^") sb.Append(' ').Append(key).Append(length).Append(' ');
        }
        return sb.ToString();
    }

    private static readonly int[] NoteValues = { 9, 11, 0, 2, 4, 5, 7 };   // a b c d e f g

    // ticks of a length like "8", "4.", "16.." (an empty one is the default)
    private static int Length(string digits, int dots, int defaultLength)
    {
        int ticks = defaultLength;
        if (digits.Length > 0 && int.TryParse(digits, out int n) && n > 0) ticks = TicksPerWhole / n;
        int add = ticks / 2, total = ticks;
        for (int d = 0; d < dots; d++) { total += add; add /= 2; }
        return Math.Max(1, total);
    }

    private static int Arg(string args, int index, int fallback)
    {
        var parts = args.Split(',');
        if (index >= parts.Length || parts[index].Length == 0) return fallback;
        string p = parts[index].TrimEnd('.');
        if (p.StartsWith("0x")) return int.TryParse(p[2..], NumberStyles.HexNumber, null, out int h) ? h : fallback;
        return int.TryParse(p, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int v) ? v : fallback;
    }

    private static int ArgCount(string args) => args.Length == 0 ? 0 : args.Split(',').Length;

    // one channel: from its start until it stops (an end, or a loop back that's played once)
    private static void Play(List<Token> tokens, int start, List<Event> events, int maxTicks)
    {
        // where each [ ends, and the labels
        var match = new Dictionary<int, int>();
        var open = new Stack<int>();
        var labels = new Dictionary<int, int>();
        var segnos = new Dictionary<int, int>();
        for (int k = 0; k < tokens.Count; k++)
        {
            var t = tokens[k];
            if (t.Cmd == "[") open.Push(k);
            else if (t.Cmd == "]" && open.Count > 0) match[open.Pop()] = k;
            else if (t.Cmd == "$" && t.Args.Length == 0 && !segnos.ContainsKey(t.Segment)) segnos[t.Segment] = k;
            else if (t.Cmd == "$" && int.TryParse(t.Args, out int label)) labels[label] = k;
        }
        var loopEnd = match.ToDictionary(kv => kv.Value, kv => kv.Key);   // ] -> its [

        int tick = 0, octave = 5, defaultLength = 24, transpose = 0, oneOff = -1;
        var passed = new Dictionary<int, int>();   // token -> tick when first passed (for loops back to it)
        var loops = new Stack<(int Start, int Count, int Pass)>();
        int lastNote = -1;
        for (int k = start, guard = 0; k < tokens.Count && guard < 400000; k++, guard++)
        {
            if (tick > maxTicks) { events.Add(new Event(tick, Kind.End, 0)); return; }
            var t = tokens[k];
            passed.TryAdd(k, tick);
            switch (t.Cmd)
            {
                case "a" or "b" or "c" or "d" or "e" or "f" or "g" or "r" or "^":
                {
                    string digits = new string(t.Args.Where(char.IsDigit).ToArray());
                    int dots = t.Args.Count(ch => ch == '.');
                    int length = oneOff > 0 ? oneOff : Length(digits, dots, defaultLength);
                    oneOff = -1;
                    if (t.Cmd == "r") { lastNote = -1; tick += length; break; }
                    if (t.Cmd == "^")
                    {
                        if (lastNote >= 0) { var n = events[lastNote]; events[lastNote] = n with { B = n.B + length }; }
                        tick += length;
                        break;
                    }
                    int pitch = NoteValues[t.Cmd[0] - 'a'];
                    char acc = t.Args.LastOrDefault(ch => ch is '+' or '-');
                    if (acc == '+') pitch = (pitch + 1) % 12; else if (acc == '-') pitch = (pitch + 11) % 12;
                    events.Add(new Event(tick, Kind.Note, octave * 12 + pitch + transpose, length));
                    lastNote = events.Count - 1;
                    tick += length;
                    break;
                }
                case "o": octave = Math.Clamp(Arg(t.Args, 0, octave), 0, 9); break;
                case "<": octave = Math.Min(9, octave + 1); break;
                case ">": octave = Math.Max(0, octave - 1); break;
                case "l": { string digits = new string(t.Args.Where(char.IsDigit).ToArray()); defaultLength = Length(digits, t.Args.Count(ch => ch == '.'), defaultLength); break; }
                case "&": oneOff = Arg(t.Args, 0, -1); break;
                case "t": if (ArgCount(t.Args) is 1 or 2) events.Add(new Event(tick, Kind.Tempo, Math.Max(1, Arg(t.Args, ArgCount(t.Args) - 1, 120)))); break;
                case "v": if (ArgCount(t.Args) is 1 or 2) events.Add(new Event(tick, Kind.Volume, Math.Clamp(Arg(t.Args, ArgCount(t.Args) - 1, 100), 0, 127))); break;
                case "p": if (ArgCount(t.Args) is 1 or 2) events.Add(new Event(tick, Kind.Pan, Math.Clamp(Arg(t.Args, ArgCount(t.Args) - 1, 64), 0, 127))); break;
                case "@": events.Add(new Event(tick, Kind.Program, Arg(t.Args, 0, 0x20))); break;
                case "|": events.Add(new Event(tick, Kind.Program, 0x20 + (t.Args.Length == 1 ? Convert.ToInt32(t.Args, 16) : 0))); break;
                case "%k": transpose = Arg(t.Args, 0, 0); break;
                case "m": if (ArgCount(t.Args) == 1) transpose += Arg(t.Args, 0, 0); break;
                case "[":
                    loops.Push((k, Math.Max(1, Arg(t.Args, 0, 2)), 1));
                    break;
                case "]":
                    if (loops.Count > 0)
                    {
                        var (s, count, pass) = loops.Pop();
                        if (pass < count) { loops.Push((s, count, pass + 1)); k = s; }
                    }
                    break;
                case "j":
                    if (loops.Count > 0 && Arg(t.Args, 0, 1) == loops.Peek().Pass)
                    {
                        var (s, _, _) = loops.Pop();
                        if (ArgCount(t.Args) >= 2 && labels.TryGetValue(Arg(t.Args, 1, -1), out int to)) k = to;
                        else if (match.TryGetValue(s, out int end)) k = end;   // on after the loop
                    }
                    break;
                case ";":
                case "%j":
                {
                    int target = -1;
                    if (t.Args.Length > 0 && labels.TryGetValue(Arg(t.Args, 0, -1), out int label)) target = label;
                    else if (t.Cmd == ";" && segnos.TryGetValue(t.Segment, out int segno)) target = segno;
                    if (target < 0) { if (t.Cmd == ";") { events.Add(new Event(tick, Kind.End, 0)); return; } break; }
                    if (passed.TryGetValue(target, out int from))
                    {
                        // back to somewhere already played: it repeats from there forever
                        int at = events.FindIndex(e => e.Tick >= from);
                        events.Insert(at < 0 ? events.Count : at, new Event(from, Kind.LoopStart, 0));
                        events.Add(new Event(tick, Kind.LoopEnd, 0));
                        return;
                    }
                    k = target;   // forward
                    break;
                }
                default: break;   // effects, envelopes, echo, detune, $, : (conditional jumps never taken)
            }
        }
        events.Add(new Event(tick, Kind.End, 0));
    }
}
