using System.Text;

namespace LufiaForge.Core.Lufia2;

// lufia 2 dialogue the way the event editor shows it: plain text with a few tokens. [Name] = the hero's name
// (Maxim's, 09), [Pause 20] = a pause of 20 frames (04 82), [Voice 3] = the letters' sound (04 03), [Glyph 41] = a
// letter of the third font page (07 41), [0C] etc. for other codes. dictionary words (05/06/80-FF) and repeats of
// earlier text (0A) get written out. when the text changes it gets packed again with the dictionary (L2Text.Encode).
// the code that ends the text (00 end, 01 wait and go on, 0B question cursor) is kept apart
public static class L2EventText
{
    // reads text from at to its end code. next is the byte after the end code (or where reading stopped)
    public static string Decode(RomBuffer rom, int at, out int next, out byte end, out bool backReference) =>
        DecodeCore(rom, at, int.MaxValue, 0, out next, out end, out backReference);

    // decodes up to limit bytes (a back-reference copies that many bytes of earlier text)
    private static string DecodeCore(RomBuffer rom, int at, int limit, int depth, out int next, out byte end, out bool backReference)
    {
        var words = L2Text.Words(rom);
        var sb = new StringBuilder();
        int position = at;
        end = 0xFF;
        backReference = false;
        for (int guard = 0; guard < 4000 && position < rom.Length && position - at < limit; guard++)
        {
            byte b = rom.ReadByte(position++);
            if (b is 0x00 or 0x01 or 0x0B) { end = b; break; }
            // the space that fills up a shortened text (before its 04 80s) isn't part of what was typed
            if (b == 0x20 && PadFollows(rom, position)) continue;
            switch (b)
            {
                case 0x03: sb.Append('\n'); break;
                case 0x04:
                {
                    byte value = rom.ReadByte(position++);
                    if (value != 0x80) sb.Append(value > 0x80 ? $"[Pause {(value & 0x7F) * 10}]" : $"[Voice {value}]");   // 04 80 (no pause) fills up shortened text
                    break;
                }
                case 0x05: sb.Append(words[rom.ReadByte(position++)]); break;
                case 0x06: sb.Append(words[0x100 + rom.ReadByte(position++)]); break;
                case 0x07: sb.Append($"[Glyph {rom.ReadByte(position++):X2}]"); break;
                case 0x09: sb.Append("[Name]"); break;
                case 0x0A:
                {
                    byte lo = rom.ReadByte(position), hi = rom.ReadByte(position + 1);
                    int distance = lo | (hi & 0x0F) << 8, count = (hi >> 4) + 2;
                    // count bytes of the text distance bytes back (bytes, not letters: a Dutch letter 10-1F or a word is one byte)
                    if (depth < 4) sb.Append(DecodeCore(rom, position - distance, count, depth + 1, out _, out _, out _));
                    backReference = true;
                    position += 2;
                    break;
                }
                case >= 0x0C and <= 0x0F: sb.Append("?!,."[b - 0x0C]).Append('\n'); break;
                case >= 0x80: sb.Append(words[0x200 + (b & 0x7F)]); break;
                case not 0x5B when L2Charset.ToChar(rom, b) is char ch: sb.Append(ch); break;   // "[" itself shows as [5B], so it reads back
                default: sb.Append($"[{b:X2}]"); break;
            }
        }
        next = position;
        return sb.ToString();
    }

    // only 04 80s (one or more) from at up to the end code: the fill of a text written over a longer one
    // (L2EventScript.Encode). the game's own texts never have 04 80
    private static bool PadFollows(RomBuffer rom, int at)
    {
        int count = 0;
        while (at + 1 < rom.Length && rom.ReadByte(at) == 0x04 && rom.ReadByte(at + 1) == 0x80) { at += 2; count++; }
        return count > 0 && at < rom.Length && rom.ReadByte(at) is 0x00 or 0x01 or 0x0B;
    }

    // true if packed text (end code included or not) has the fill space before 04 80s at its end
    public static bool HasPadSpace(byte[] raw)
    {
        int at = raw.Length;
        if (at > 0 && raw[at - 1] is 0x00 or 0x01 or 0x0B) at--;
        int pads = 0;
        while (at >= 2 && raw[at - 2] == 0x04 && raw[at - 1] == 0x80) { at -= 2; pads++; }
        return pads > 0 && at >= 1 && raw[at - 1] == 0x20;
    }

    // the same packed text one byte longer, showing the same: one packed piece written out (a 2-letter word of one
    // byte, a 3-letter word of two, or "." + line break as two). lets a text written over a longer one be filled up
    // with 04 80s only, as a fill space at the end of the last line makes it a letter wider in the game (Artemis's
    // thought bubble, 2026-11-29). null if it has no such piece
    public static byte[]? OneLonger(RomBuffer rom, byte[] text)
    {
        var words = L2Text.Words(rom);
        byte[]? Letters(string word)
        {
            var letters = word.Select(c => L2Charset.ToByte(rom, c)).ToArray();
            return letters.All(l => l is >= 0x20) ? letters.Select(l => l!.Value).ToArray() : null;
        }
        byte[] Splice(int at, int length, byte[] with) => text.Take(at).Concat(with).Concat(text.Skip(at + length)).ToArray();
        int breakAt = -1;
        for (int i = 0; i < text.Length; i++)
        {
            byte b = text[i];
            if (b is 0x04 or 0x07) { i++; continue; }
            if (b == 0x0A) { i += 2; continue; }
            if (b is 0x05 or 0x06 && i + 1 < text.Length)
            {
                string word = words[(b == 0x05 ? 0 : 0x100) + text[i + 1]];
                if (word.Length == 3 && Letters(word) is { } three) return Splice(i, 2, three);
                i++;
                continue;
            }
            if (b >= 0x80 && words[0x200 + (b & 0x7F)] is { Length: 2 } two && Letters(two) is { } letters) return Splice(i, 1, letters);
            if (b is >= 0x0C and <= 0x0F && breakAt < 0) breakAt = i;
        }
        if (breakAt >= 0 && L2Charset.ToByte(rom, "?!,."[text[breakAt] - 0x0C]) is byte mark) return Splice(breakAt, 1, new byte[] { mark, 0x03 });
        return null;
    }

    // checks typed text: returns what's wrong, or null
    public static string? Check(string text, RomBuffer? rom = null)
    {
        foreach (var token in Tokens(text))
        {
            if (token is "Name") continue;
            if (Pause(token) is int frames) { if (frames is < 0 or > 250) return $"[{token}]: pauses are 0 to 250 frames."; continue; }
            if (token.StartsWith("Voice ") && int.TryParse(token[6..], out int voice)) { if (voice is < 0 or > 0x7F) return $"[{token}]: voices are 0 to 127."; continue; }
            if (token.StartsWith("Glyph ") && token.Length == 8 && IsHex(token[6..])) continue;
            // codes shown as [XX] that get written back as they are (08 opens the game's questions: inns, shops...).
            // not the end codes 00-02 and 0B. 5B is "[" itself (in the Dutch font "(")
            if (token.Length == 2 && IsHex(token) && Convert.ToInt32(token, 16) is 0x03 or 0x08 or >= 0x0C and <= 0x1F or 0x5B or 0x7F) continue;
            return $"[{token}] isn't a known code. Use [Name], [Pause 20], [Voice 3] or [Glyph 41].";
        }
        foreach (char c in text)
            if (c != '\n' && !(rom != null ? L2Charset.CanShow(rom, c) : c is >= ' ' and <= '~'))
                return $"The game has no letter for '{c}'." + (rom != null && !L2Charset.IsDutch(rom) && c > 0x7F ? " Accented letters come with the Dutch font (Import the Dutch translation)." : "");
        return null;
    }

    private static bool IsHex(string text) => text.All(Uri.IsHexDigit);
    private static int? Pause(string token) => token.StartsWith("Pause ") && int.TryParse(token[6..], out int frames) ? frames : null;

    private static IEnumerable<string> Tokens(string text)
    {
        for (int i = text.IndexOf('['); i >= 0; i = text.IndexOf('[', i + 1))
        {
            int close = text.IndexOf(']', i);
            if (close < 0) yield break;
            yield return text.Substring(i + 1, close - i - 1);
        }
    }

    // line breaks at the very end of a text. the game sizes the box by counting every break up to the end code
    // ($80:C652), so a break there is an empty line at the bottom of the box (Artemis's 3-line box, 2026-11-28: an
    // Enter after the last line). none of the game's own 5,452 texts end with one
    public static bool EndsWithBreak(string text) => text.Replace("\r", "").EndsWith('\n');
    public static string TrimEndBreaks(string text) => text.Replace("\r", "").TrimEnd('\n');

    // the text packed for the game (without the end code). breaks at the end are left out (see EndsWithBreak)
    public static byte[] Encode(RomBuffer rom, string text)
    {
        text = TrimEndBreaks(text);
        var sb = new StringBuilder();
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '[' && text.IndexOf(']', i) is int close && close > i)
            {
                string token = text.Substring(i + 1, close - i - 1);
                if (token == "Name") sb.Append("[NAME]");
                else if (Pause(token) is int frames) sb.Append($"[PAUSE {0x80 | Math.Clamp((frames + 5) / 10, 0, 25):X2}]");
                else if (token.StartsWith("Voice ") && int.TryParse(token[6..], out int voice)) sb.Append($"[PAUSE {voice & 0x7F:X2}]");
                else if (token.StartsWith("Glyph ")) sb.Append($"[GLYPH {token[6..]}]");
                else if (token.Length == 2 && IsHex(token)) sb.Append('[').Append(token).Append(']');
                else throw new InvalidOperationException(Check($"[{token}]") ?? $"[{token}] isn't a known code. Use [Name], [Pause 20], [Voice 3] or [Glyph 41].");
                i = close + 1;
                continue;
            }
            sb.Append(text[i] == '\r' ? "" : text[i].ToString());
            i++;
        }
        return L2Text.Encode(rom, sb.ToString());
    }
}
