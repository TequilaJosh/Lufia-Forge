using System.Text;
using System.Text.RegularExpressions;

namespace LufiaForge.Core.Lufia2.Randomizer;

// what a randomizer run did: the summary (one line a part), what was left as it was, and the spoiler list. the spoiler
// list is rows by section and group (a place, a shop, a hero), the cells of a section's rows lined up in columns, plus
// blocks of text (the monsters' stat boxes). Text() lays it out like a guide, the way Beyond Chaos's spoiler file
// does: a header with the seed and settings, a numbered list of the sections, then each section under a banner
public sealed class L2RandomizerReport
{
    public string Seed { get; init; } = "";
    public double Randomness { get; set; }
    // the settings in words, for the header
    public string Settings { get; set; } = "";
    public List<string> Summary { get; } = new();
    public List<string> Skipped { get; } = new();
    // the bingo card, when one was asked for
    public string? Bingo { get; set; }

    public sealed record Row(string Section, string Group, string[] Cells);
    public List<Row> Rows { get; } = new();
    public List<(string Section, string Text)> Blocks { get; } = new();
    // lines a monster's box gets (what it looks like now), by monster name
    public Dictionary<string, List<string>> MonsterNotes { get; } = new(StringComparer.OrdinalIgnoreCase);

    // the sections in the order they come (a section nothing was written to is left out)
    public const string Heroes = "Heroes", OpenWorld = "Open world", Spells = "Spells", Gear = "Gear", Treasure = "Treasure",
        MonsterChests = "Monster chests", Shops = "Shops", Monsters = "Monsters", Music = "Music", Entrances = "Entrances",
        Hints = "Hints", HintShop = "Hint shop", More = "More";
    private static readonly string[] Order = { Heroes, OpenWorld, Spells, Gear, Treasure, MonsterChests, Shops, Monsters, Music, Entrances, Hints, HintShop, More };

    public void Add(string section, string group, params string[] cells) => Rows.Add(new Row(section, group, cells));
    public void AddBlock(string section, string text) => Blocks.Add((section, text));
    public void Note(string monster, string line)
    {
        if (!MonsterNotes.TryGetValue(monster.Trim(), out var list)) MonsterNotes[monster.Trim()] = list = new();
        if (!list.Contains(line)) list.Add(line);
    }

    private const int Width = 100;
    private const string NL = "\r\n";
    private static readonly string Banner = new('=', 60), Rule = new('-', 60);

    public string Text()
    {
        var text = new StringBuilder();
        void Line(string s = "") => text.Append(s).Append(NL);
        Line("Lufia Forge randomizer for Lufia II: Rise of the Sinistrals");
        Line($"Seed: {Seed}   Randomness: {Randomness:0.00}   Made: {DateTime.Now:yyyy-MM-dd HH:mm}");
        if (Settings.Length > 0) foreach (var s in Wrap("Settings: " + Settings, Width, "          ")) Line(s);
        Line("Same seed, same settings and the same project: the same game.");
        Line();
        // the contents
        var sections = new List<string> { "Overview" };
        sections.AddRange(Order.Where(s => Rows.Any(r => r.Section == s) || Blocks.Any(b => b.Section == s)));
        sections.AddRange(Rows.Select(r => r.Section).Concat(Blocks.Select(b => b.Section)).Distinct().Where(s => !sections.Contains(s)));
        for (int i = 0; i < sections.Count; i++) Line($"-{i + 1:00}- {sections[i]}");
        Line();
        for (int i = 0; i < sections.Count; i++)
        {
            Line(Banner);
            Line($"-{i + 1:00}- {sections[i].ToUpperInvariant()}");
            Line(Rule);
            Line();
            if (i == 0) { Overview(Line); continue; }
            Section(sections[i], Line);
        }
        return text.ToString();
    }

    private void Overview(Action<string> line)
    {
        foreach (var s in Summary)
        {
            foreach (var w in Wrap(s, Width - 2, "  ").Select((w, k) => k == 0 ? "- " + w : w)) line(w);
        }
        if (Skipped.Count > 0)
        {
            line("");
            line("Left as they were:");
            foreach (var s in Skipped) foreach (var w in Wrap(s, Width - 2, "  ").Select((w, k) => k == 0 ? "- " + w : w)) line(w);
        }
        line("");
    }

    private void Section(string section, Action<string> line)
    {
        var rows = Rows.Where(r => r.Section == section).ToList();
        // the columns line up across the section (all but a row's last cell, which runs on), at most 40 wide
        int columns = rows.Count == 0 ? 0 : rows.Max(r => r.Cells.Length);
        var widths = new int[columns];
        foreach (var r in rows)
            for (int c = 0; c < r.Cells.Length - 1; c++) widths[c] = Math.Max(widths[c], Math.Min(40, r.Cells[c].Length));
        foreach (var group in rows.GroupBy(r => r.Group))
        {
            if (group.Key.Length > 0) line(group.Key.ToUpperInvariant());
            foreach (var r in group)
            {
                var cells = r.Cells.Select((c, k) => k < r.Cells.Length - 1 ? c.PadRight(widths[k]) : c);
                string row = string.Join("  ", cells).TrimEnd();
                // a long last cell wraps under itself
                int indent = r.Cells.Length > 1 ? r.Cells.Take(r.Cells.Length - 1).Select((c, k) => Math.Max(c.Length, widths[k]) + 2).Sum() : 0;
                var wrapped = Wrap(row, Width, new string(' ', Math.Min(indent, 50)));
                foreach (var w in wrapped) line(w);
            }
            line("");
        }
        foreach (var (_, block) in Blocks.Where(b => b.Section == section))
        {
            foreach (var l in block.Replace("\r\n", "\n").Split('\n'))
            {
                int label = l.IndexOf(": ", StringComparison.Ordinal);
                foreach (var w in Wrap(l, Width, new string(' ', label is > 0 and < 20 ? label + 2 : 2))) line(w);
            }
            line("");
        }
    }

    // a line broken at spaces to width, the lines after the first starting with indent
    private static List<string> Wrap(string s, int width, string indent)
    {
        var lines = new List<string>();
        string rest = s;
        bool first = true;
        while (rest.Length > 0)
        {
            int room = first ? width : width - indent.Length;
            if (rest.Length <= room) { lines.Add((first ? "" : indent) + rest); break; }
            int cut = rest.LastIndexOf(' ', Math.Min(room, rest.Length - 1));
            if (cut <= room / 3) cut = room;
            lines.Add((first ? "" : indent) + rest[..cut].TrimEnd());
            rest = rest[cut..].TrimStart();
            first = false;
        }
        return lines;
    }

    // the settings in words: what's ticked, and the choices that aren't the game's own
    public static string SettingsText(L2RandomizerOptions options)
    {
        var words = new List<string>();
        string Words(string name) => Regex.Replace(name, "(?<=[a-z])([A-Z])", " $1").ToLowerInvariant();
        foreach (var p in typeof(L2RandomizerOptions).GetProperties())
        {
            if (p.Name is nameof(L2RandomizerOptions.RandomHero) or nameof(L2RandomizerOptions.ShuffleJoins)) continue;   // always on
            var value = p.GetValue(options);
            if (value is true) words.Add(Words(p.Name));
            else if (value is Enum e && Convert.ToInt32(e) != 0) words.Add($"{Words(p.Name)}: {Words(e.ToString())}");
            else if (value is int n && n > 1) words.Add($"{Words(p.Name)} x{n}");
        }
        return string.Join(", ", words);
    }
}
