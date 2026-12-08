namespace LufiaForge.Core.Lufia2;

// what kind of value a field of a lufia 2 event command holds (picks the editor and the wording)
public enum L2Kind
{
    Number,     // plain number
    Hex,        // a byte shown as hex
    Signed,     // -128..127
    Word,       // u16 number
    Flag,       // story flag 00-FF
    Variable,   // event variable 00-FF
    Hero,       // 0 Maxim .. 6 Lexis
    Who,        // actor: party member, map character, story character
    WhoOrAll,   // the same, FF = everyone
    Item,       // item 000-1FF
    Spell, Song, Sound, Map, Shop, Capsule, Battle, Sprite,
    Point,      // preset point of this map (map info list +0E)
    Path,       // path of this map (list +12)
    Area,       // area of this map (list +14)
    Exit,       // exit of this map (list +06)
    Door,       // door of this map (list +02)
    Scene,      // scene (event block +4 list) of the map in the command's "map" field
    ArrivalPoint, // preset point of the map in the command's "map" field
    Frames,     // a count of frames (60 = 1 second)
    Jump,       // another step of the event
    Choice,     // one of a fixed list (Options)
}

// one field of a command: where it sits in the bytes (opcode at 0) and what it means
public sealed class L2ParamDef
{
    public string Label { get; init; } = "";
    public L2Kind Kind { get; init; }
    public Func<byte[], int> Get { get; init; } = _ => 0;
    public Action<byte[], int> Set { get; init; } = (_, _) => { };
    public int Min { get; init; }
    public int Max { get; init; } = 255;
    // the fixed choices of an L2Kind.Choice field
    public IReadOnlyList<(int Value, string Name)>? Options { get; init; }
    // which jump of the command (Jump fields)
    public int JumpIndex { get; init; } = -1;
    // a short explanation shown under the field
    public string Hint { get; init; } = "";
    // for fields that change the command's shape (a camera form, a check added or taken out, the number of answers):
    // new bytes for the value, and for each jump of the new bytes the old jump it keeps (-1 = a new one).
    // null = Set is enough
    public Func<byte[], int, (byte[] Bytes, int[]? JumpMap)>? Rebuild { get; init; }

    public static L2ParamDef Byte(string label, L2Kind kind, int pos, int max = 255, string hint = "", int min = 0) => new()
    {
        Label = label, Kind = kind, Min = min, Max = max, Hint = hint,
        Get = b => kind == L2Kind.Signed ? (sbyte)b[pos] : b[pos],
        Set = (b, v) => b[pos] = (byte)v,
    };

    public static L2ParamDef Word(string label, L2Kind kind, int pos, string hint = "") => new()
    {
        Label = label, Kind = kind, Max = 0xFFFF, Hint = hint,
        Get = b => b[pos] | b[pos + 1] << 8,
        Set = (b, v) => { b[pos] = (byte)v; b[pos + 1] = (byte)(v >> 8); },
    };

    public static L2ParamDef Pick(string label, int pos, IReadOnlyList<(int, string)> options, string hint = "") => new()
    {
        Label = label, Kind = L2Kind.Choice, Options = options, Hint = hint,
        Get = b => b[pos], Set = (b, v) => b[pos] = (byte)v,
    };

    public static L2ParamDef Nibble(string label, L2Kind kind, int pos, bool high, int max = 15, string hint = "", IReadOnlyList<(int, string)>? options = null) => new()
    {
        Label = label, Kind = options != null ? L2Kind.Choice : kind, Max = max, Hint = hint, Options = options,
        Get = b => high ? b[pos] >> 4 : b[pos] & 15,
        Set = (b, v) => b[pos] = (byte)(high ? (b[pos] & 0x0F) | (v & 15) << 4 : (b[pos] & 0xF0) | (v & 15)),
    };

    public static L2ParamDef Jump(string label, int k) => new() { Label = label, Kind = L2Kind.Jump, JumpIndex = k };
}

// a command (or a family of opcodes shown as one, like "Give an item" = 20 and 21)
public sealed class L2CommandDef
{
    public int[] Ops { get; init; } = Array.Empty<int>();
    public string Name { get; init; } = "";
    public string Category { get; init; } = "";
    public string Help { get; init; } = "";
    public L2ParamDef[] Params { get; init; } = Array.Empty<L2ParamDef>();
    // fields that depend on the bytes (command 41's forms, 14's conditions), null = Params
    public Func<byte[], L2ParamDef[]>? ParamsFor { get; init; }
    public Func<byte[], L2EventCommands.Words, string> Describe { get; init; } = (_, _) => "";
    // bytes of the command when added from the menu (null = not offered)
    public byte[]? Template { get; init; }
    // the event waits here until something finishes
    public string Waits { get; init; } = "";
    // how sure the meaning is: G = checked in the game, C = read from the game's code, D = from how the game's own
    // scripts use it, ? = a guess
    public char Sure { get; init; } = 'C';
    // only meaningful in a map's start-up script (or never used by the game: offered under "Rarely used")
    public bool Rare { get; init; }

    public L2ParamDef[] FieldsFor(byte[] b) => ParamsFor?.Invoke(b) ?? Params;

    public string SureText => Sure switch
    {
        'G' => "Checked in the game.",
        'C' => "Read from the game's code.",
        'D' => "From how the game's own events use it.",
        _ => "A best guess (not confirmed).",
    };
}

// every lufia 2 event command in plain words, with its fields (research of 2026-10-25 from the interpreter at
// $80:9D32 and the 2962 scripts of the 242 maps, docs/lufia2/events.md has the evidence). directions in commands 31
// and 41: 1 up, 2 down, 3 left, 4 right. characters: 0-6 the heroes, 10-4F story characters (they keep their map and
// hidden state), 50 + n map character n (the map's character start n + 1)
public static class L2EventCommands
{
    // names for descriptions, the editor fills them in for the map being edited
    public sealed class Words
    {
        public Func<int, string> Who { get; init; } = DefaultWho;
        public Func<int, string> Item { get; init; } = i => $"item {i:X3}";
        public Func<int, string> Spell { get; init; } = i => $"spell {i:X2}";
        public Func<int, string> Song { get; init; } = i => $"song {i:X2}";
        public Func<int, string> Map { get; init; } = m => $"map {m:X2}";
        public Func<int, string> Flag { get; init; } = f => $"story flag {f:X2}";
        public Func<int, string> Jump { get; init; } = k => "another step";
        public Func<int, string> Point { get; init; } = p => $"point {p}";
        public Func<int, string> Path { get; init; } = p => $"path {p}";
        public Func<int, string> Area { get; init; } = a => $"area {a}";
        public Func<int, string> Exit { get; init; } = e => $"exit {e}";
        public Func<int, string> Door { get; init; } = d => $"door {d}";
        public Func<int, string> Shop { get; init; } = s => $"shop {s:X2}";
        public Func<int, string> Capsule { get; init; } = c => c < CapsuleNames.Length ? CapsuleNames[c] : $"capsule monster {c}";
    }

    public static string DefaultWho(int id) => id switch
    {
        < 7 => HeroNames[id],
        < 10 when id < L2Characters.AllNames.Length => L2Characters.AllNames[id],
        0xFF => "everyone",
        >= 0x50 and < 0x80 => $"character {id - 0x4F}",
        >= 0x10 and < 0x50 => $"story character {id:X2}",
        _ => $"actor {id:X2}",
    };

    // follows the open rom (a renamed hero shows the new name)
    public static string[] HeroNames => L2Characters.Names;
    public static readonly string[] CapsuleNames = { "Jelze", "Flash", "Gusto", "Zeppy", "Darbi", "Sully", "Blaze" };
    // who speaks for 61-67 (the code maps them to actors 0, 1, 2, 3, 5, 4, 6)
    public static readonly int[] SpeakerOf61 = { 0, 1, 2, 3, 5, 4, 6 };

    // a character's name without its ", sprite xx" (the command says which sprite it gets)
    private static string NoSprite(string who) => System.Text.RegularExpressions.Regex.Replace(who, @", sprite [0-9A-F]{2}$", "");

    private static (int, string)[] L(params string[] names) => names.Select((n, i) => (i, n)).ToArray();
    private static (int, string)[] L(params (int, string)[] items) => items;

    public static readonly (int, string)[] Directions = L((1, "up"), (2, "down"), (3, "left"), (4, "right"));
    public static readonly (int, string)[] Facings = L((0, "down"), (2, "left"), (4, "up"), (6, "right"));
    public static readonly (int, string)[] Stats = L("HP", "MP", "STR", "AGL", "INT", "GUT", "MGR");
    public static readonly (int, string)[] MoveModes = L(
        (0x00, "Wander around (inside its walk area)"), (0x02, "Wander, more often"), (0x04, "Stand still, never turn"),
        (0x05, "Stand facing down (turns back after talking)"), (0x06, "Stand facing up (turns back after talking)"),
        (0x07, "Stand facing right (turns back after talking)"), (0x08, "Stand facing left (turns back after talking)"),
        (0x09, "Stand still, keep facing"), (0x0A, "Follow the party"));

    // actions (A3, 86, BF, the game's table at $91:8000). groups of four go up, down, left, right
    public static readonly (int, string)[] Actions = L(
        (0x00, "Step up one tile"), (0x01, "Step down one tile"), (0x02, "Step left one tile"), (0x03, "Step right one tile"),
        (0x04, "Walk in place (up)"), (0x05, "Walk in place (down)"), (0x06, "Walk in place (left)"), (0x07, "Walk in place (right)"),
        (0x08, "Back away one tile (down, facing up)"), (0x09, "Jump down off a ledge (3 tiles)"), (0x0A, "Jump down-left off a ledge"), (0x0B, "Jump down-right off a ledge"),
        (0x0C, "Swing (up)"), (0x0D, "Swing (down)"), (0x0E, "Swing (left)"), (0x0F, "Swing (right)"),
        (0x10, "Lift from the tile above"), (0x11, "Lift from the tile below"), (0x12, "Lift from the left"), (0x13, "Lift from the right"),
        (0x14, "Spin while hopping left"),
        (0x18, "Face up"), (0x19, "Face down"), (0x1A, "Face left"), (0x1B, "Face right"),
        (0x1C, "Change to the sprite set by the action settings"), (0x1D, "Stick to the party leader"),
        (0x1E, "Drop from the sky onto its tile"), (0x1F, "Block its tile again"),
        (0x20, "Quick gesture (up)"), (0x21, "Quick gesture (down)"), (0x22, "Quick gesture (left)"), (0x23, "Quick gesture (right)"),
        (0x28, "Turn right, then up"), (0x29, "Turn left, then down"), (0x2A, "Turn up, then left"), (0x2B, "Turn down, then right"),
        (0x30, "Long gesture (up)"), (0x31, "Long gesture (down)"), (0x32, "Long gesture (left)"), (0x33, "Long gesture (right)"),
        (0x3C, "Fall 2 tiles (up)"), (0x3D, "Fall 2 tiles (down)"), (0x3E, "Fall 2 tiles (left)"), (0x3F, "Fall 2 tiles (right)"),
        // all four end facing the screen ($91:86F1), they only differ in a short turn first
        (0x40, "Hold up an item (turns right for a moment first)"), (0x41, "Hold up an item"), (0x42, "Hold up an item (turns down first)"), (0x43, "Hold up an item (turns down first, other)"),
        (0x44, "Hop up onto the tile above"), (0x45, "Hop up from below"), (0x46, "Hop up from the left"), (0x47, "Hop up from the right"),
        (0x50, "Fall 6 tiles (up)"), (0x51, "Fall 6 tiles (down)"), (0x52, "Fall 6 tiles (left)"), (0x53, "Fall 6 tiles (right)"),
        (0x54, "Shift one tile up at once"), (0x55, "Shift one tile down at once"), (0x56, "Shift one tile left at once"), (0x57, "Shift one tile right at once"),
        (0x58, "Slide one tile up"), (0x59, "Slide one tile down"), (0x5A, "Slide one tile left"), (0x5B, "Slide one tile right"),
        (0x5D, "Remove from the map"), (0x5F, "Vanish in a burst"), (0x60, "Reappear in a burst"),
        (0x61, "Vanish (flash)"), (0x62, "Appear (flash)"), (0x63, "Flicker and vanish"),
        (0x64, "Hop in surprise"), (0x68, "Hop one tile up"), (0x69, "Hop one tile down"), (0x6A, "Hop one tile left"), (0x6B, "Hop one tile right"),
        (0x6C, "Big jump 2 tiles up"), (0x6D, "Drop 2 tiles down"),
        (0x6E, "Set down onto the tile above"), (0x6F, "Set down onto the tile below"), (0x70, "Set down onto the left tile"), (0x71, "Set down onto the right tile"),
        (0x74, "Walk up without turning"), (0x75, "Walk down without turning"), (0x76, "Walk left without turning"), (0x77, "Walk right without turning"),
        (0x79, "Collapse (up)"), (0x7A, "Collapse (down)"), (0x7B, "Collapse (left)"), (0x7C, "Collapse (right)"),
        (0x81, "Step back up"), (0x82, "Step back down"), (0x83, "Step back left"), (0x84, "Step back right"),
        (0x85, "Vanish in a flash (warp out)"), (0x86, "Appear in a flash (warp in)"), (0x87, "Blink out and back"),
        (0x88, "Slide slowly up"), (0x89, "Slide slowly down"), (0x8A, "Slide slowly left"), (0x8B, "Slide slowly right"),
        (0x8C, "Tremble (slow, keeps going until Stop the action)"), (0x8D, "Tremble (fast, keeps going until Stop the action)"),
        // 8E's motion script is a lone 00 (action over): the game ends map 7D's tremble with it
        (0x8E, "Stop the action (ends a tremble or shake)"),
        (0x8F, "Shake (keeps going until Stop the action)"), (0x90, "Shake, other pose (keeps going until Stop the action)"),
        (0x91, "Fly off up-left"), (0x92, "Ride along with another character (spinning)"), (0x93, "Ride along with another character"),
        (0x94, "Walk up through anything"), (0x95, "Walk down through anything"), (0x96, "Walk left through anything"), (0x97, "Walk right through anything"),
        (0x9A, "Jump 2 tiles up (with a sound)"), (0x9B, "Rocket off into the sky"), (0x9C, "Do nothing for a second"), (0x9D, "Slide one tile up slowly"));

    public static readonly (int, string)[] ActionGroups = L(
        // 86 adds 0-3 by the leader's facing ($83:C1A5): only "up" gives 08, the others give 09-0B, the ledge jumps
        (0x08, "Back away (only when the leader faces up, else a ledge jump)"), (0x40, "Hold up an item"), (0x64, "Hop in surprise"), (0x79, "Collapse"),
        (0x00, "Step one tile"), (0x18, "Face"), (0x3C, "Fall 2 tiles"), (0x68, "Hop one tile"), (0x81, "Step back"));

    public static readonly (int, string)[] Speeds = Enumerable.Range(0, 16).Select(i => (i, i == 0 ? "at once" : $"{i} px a frame")).ToArray();
    // the camera's (41): at once leaves old map rows on the screen. the camera adds the speed each frame until it's
    // exactly on its spot ($8E:BE78, no clamp), spots are whole tiles, so only 1 2 4 8 land: 3 goes 15, 18, 15... for good
    public static readonly (int, string)[] CameraSpeeds = Enumerable.Range(0, 16).Select(i => (i,
        i == 0 ? $"at once (not drawn right: saved as {SafeCameraSpeed(0)})"
        : SafeCameraSpeed(i) == i ? $"{i} px a frame" : $"{i} px a frame (misses its spot and shakes there: saved as {SafeCameraSpeed(i)})")).ToArray();

    // the speed a camera step really gets: 0 (at once) becomes 4, others the nearest of 1, 2, 4, 8 below
    public static int SafeCameraSpeed(int speed) => speed switch { 0 => 4, >= 8 => 8, >= 4 => 4, >= 2 => 2, _ => 1 };
    public static readonly (int, string)[] FadeSteps = Enumerable.Range(1, 15).Select(i => (i, i == 1 ? "1 (smooth)" : $"{i}")).Prepend((0, "0")).ToArray();
    public static readonly (int, string)[] TextStyles = L((0x00, "Normal speech box"), (0x10, "Thought box (no voice)"));
    public static readonly (int, string)[] MapModeBits = L((0x01, "dungeon controls"), (0x02, "intro-style text and palette (wide box, no voice, the box stays)"), (0x04, "(unknown)"),
        (0x08, "no Escape"), (0x10, "no Warp"), (0x20, "(unknown, no code reads it)"), (0x40, "no field tools"), (0x80, "no Reset spell"));
    public static readonly (int, string)[] ShipAbilities = L((0, "Sail only"), (1, "Sail and dive"), (2, "Sail, dive and fly"));
    public static readonly (int, string)[] ShipStates = L((0x00, "On the sea"), (0x01, "Under the sea"), (0x02, "In the air"), (0xFF, "No ship"));
    public static readonly (int, string)[] Ferries = L((2, "Aleyn to Narcysus"), (3, "Narcysus to Aleyn"), (4, "Aleyn to Gruberik"),
        (5, "Gruberik to Aleyn"), (6, "Narcysus to Gruberik"), (7, "Gruberik to Narcysus"));
    public static readonly (int, string)[] OnOff = L((0, "off"), (1, "on"));
    public static readonly (int, string)[] Compare = L((0, "is"), (1, "is not"), (2, "is at least"), (3, "is at most"), (4, "is more than"), (5, "is less than"));

    private static string SpeedText(int s) => s == 0 ? "at once" : $"speed {s}";
    private static string Frames(int f) => f == 1 ? "1 frame" : f % 60 == 0 && f > 0 ? $"{f} frames ({f / 60} s)" : $"{f} frames ({f / 60.0:0.#} s)";
    private static string DirName(int d) => d is >= 1 and <= 4 ? Directions[d - 1].Item2 : $"direction {d}";
    private static string Opt(IReadOnlyList<(int, string)> list, int v) => list.FirstOrDefault(o => o.Item1 == v).Item2 ?? $"{v:X2}";

    // a ring change's rate: the signed step (high nibble) and the frames between steps (low nibble)
    public static (int Step, int Every) RingRate(int rate) => ((rate >> 4) >= 8 ? (rate >> 4) - 16 : rate >> 4, rate & 0x0F);
    // a ring change's stop: bit 7 set = it stops (at the rest x 2), else it keeps going
    public static bool RingStops(int stop) => (stop & 0x80) != 0;

    private static string Every(int frames) => frames switch { 0 => "every 256 frames", 1 => "every frame", _ => $"every {frames} frames" };

    private static string RingSize(int stop, int rate)
    {
        var (step, every) = RingRate(rate);
        if (step == 0) return "its size stays (rate 0)";
        string how = $"{(step < 0 ? "closes in" : "spreads out")} by {Math.Abs(step)} {Every(every)}";
        return how + (RingStops(stop) ? $" to {(stop & 0x7F) * 2} pixels" : " (keeps going)");
    }

    private static string RingTurn(int stop, int rate)
    {
        var (step, every) = RingRate(rate);
        if (step == 0) return "not at all (rate 0)";
        return $"by {step} {Every(every)}" + (RingStops(stop) ? $" until angle {((stop << 1) & 0xFF):X2}" : " (keeps turning)");
    }
    private static int W(byte[] b, int p) => b[p] | b[p + 1] << 8;

    private static readonly List<L2CommandDef> All = Build();
    private static readonly Dictionary<int, L2CommandDef> ByOp = All.SelectMany(d => d.Ops.Select(o => (o, d))).GroupBy(p => p.o).ToDictionary(g => g.Key, g => g.First().d);

    public static IReadOnlyList<L2CommandDef> Definitions => All;
    public static L2CommandDef? Find(int op) => ByOp.GetValueOrDefault(op);

    public const string Text = "Text", Flow = "Flow and checks", Flags = "Story flags and counters", Chars = "Characters",
        Moves = "Character actions", Party = "Party and items", Cam = "Camera", Screen = "Screen effects", Sound = "Music and sound",
        Places = "Maps and places", Shops = "Shops and services", Time = "Waiting", Special = "Rarely used";

    // the order categories are offered in
    public static readonly string[] Categories = { Text, Chars, Moves, Party, Flags, Flow, Places, Shops, Cam, Screen, Sound, Time, Special };

    // these look the character up and never check they found it ($80:BF6F only finds shown ones, $80:BF92 hidden ones too):
    // when it isn't there the step lands on whoever the last lookup found
    // (a switch, not sets: All is built by a static field above any set declared here)
    private static string NotFoundNote(int op, string help)
    {
        string note = op switch
        {
            0x77 or 0xBE or 0x7A or 0x36 or 0x34 or 0xA3 or 0x86 or 0x89 or 0x99 or 0x9D or 0xBF or 0x8C or 0xA0 or 0xC3 or 0xC9 =>
                "If the character is hidden or isn't on this map, this step acts on the last character an earlier step named.",
            0x6C or 0x8B or 0xC0 or 0x98 or 0xC6 =>
                "If the character isn't on this map, this step acts on the last character an earlier step named. Hidden characters work.",
            _ => "",
        };
        return note == "" ? help : help == "" ? note : help + " " + note;
    }

    private static List<L2CommandDef> Build()
    {
        var commands = new List<L2CommandDef>();
        void Add(int[] ops, string name, string cat, Func<byte[], Words, string> describe, byte[]? template, string help = "",
                 char sure = 'C', string waits = "", bool rare = false, params L2ParamDef[] ps) =>
            commands.Add(new L2CommandDef { Ops = ops, Name = name, Category = cat, Describe = describe, Template = template, Help = NotFoundNote(ops[0], help), Sure = sure, Waits = waits, Rare = rare, Params = ps });
        void One(int op, string name, string cat, Func<byte[], Words, string> describe, byte[]? template, string help = "",
                 char sure = 'C', string waits = "", bool rare = false, params L2ParamDef[] ps) =>
            Add(new[] { op }, name, cat, describe, template, help, sure, waits, rare, ps);
        L2ParamDef P(string label, L2Kind kind, int pos, int max = 255, string hint = "", int min = 0) => L2ParamDef.Byte(label, kind, pos, max, hint, min);
        L2ParamDef Wd(string label, L2Kind kind, int pos) => L2ParamDef.Word(label, kind, pos);
        L2ParamDef Pk(string label, int pos, IReadOnlyList<(int, string)> options, string hint = "") => L2ParamDef.Pick(label, pos, options, hint);
        // counters live in 32 bytes at $079E: a higher number writes over other saved data (where story characters are...)
        L2ParamDef Counter(int pos) => P("counter", L2Kind.Variable, pos, 0x1F,
            "00-0F (the game uses 01-0E; 10-1F hold the extra story flags when they are in). Higher numbers would write over other saved data.");
        L2ParamDef Who(int pos, string label = "who") => P(label, L2Kind.Who, pos);
        // a story flag 00-FF or an extra flag 100-17F (L2ExtraFlags): the command follows the flag (1A / CD and so on)
        L2ParamDef FlagField() => new()
        {
            Label = "story flag", Kind = L2Kind.Flag, Max = L2ExtraFlags.Last,
            Get = L2ExtraFlags.FlagOf,
            Set = L2ExtraFlags.SetFlag,
        };
        L2ParamDef ItemOf(int lowOp) => new()
        {
            Label = "item", Kind = L2Kind.Item, Max = 0x1FF,
            Get = b => (b[0] == lowOp + 1 ? 0x100 : 0) + b[1],
            Set = (b, v) => { b[0] = (byte)(lowOp + (v >= 0x100 ? 1 : 0)); b[1] = (byte)v; },
        };

        // text (the text itself is edited in the step, these are the commands around it)
        One(0x08, "Text: the person talked to speaks", Text, (_, _) => "The person talked to says:", new byte[] { 0x08 },
            "Opens the text box for the current speaker: in a talk event, the character the player talked to. In an event started by stepping on an area, " +
            "or a scene after a map change, nobody was talked to: the box goes over the last character the event used. Use \"Text: a character speaks\" there.", sure: 'G');
        One(0x13, "Text: a character speaks", Text, (b, w) => $"{Cap(w.Who(b[1]))} says:", new byte[] { 0x13, 0x50 },
            "Opens the text box for this character (the voice is the character's). The character must be shown on this map: if it is hidden or not here, " +
            "the box appears over someone else (the last character the event used).", ps: Who(1, "speaker"));
        Add(new[] { 0x61, 0x62, 0x63, 0x64, 0x65, 0x66, 0x67 }, "Text: a hero speaks", Text,
            (b, w) => $"{HeroNames[SpeakerOf61[b[0] - 0x61]]} says:", new byte[] { 0x61 },
            "Opens the text box for a hero of the party. The hero must be walking with the party on this map; if not (not in the party, or a map with " +
            "dungeon controls before \"Line up the party\"), the box appears over someone else.", 'G', ps: new L2ParamDef
            {
                Label = "hero", Kind = L2Kind.Choice, Options = Enumerable.Range(0, 7).Select(i => (0x61 + i, HeroNames[SpeakerOf61[i]])).OrderBy(o => SpeakerOf61[o.Item1 - 0x61]).ToArray(),
                Get = b => b[0], Set = (b, v) => b[0] = (byte)v,
            });
        One(0x9E, "Text: narration (centred box)", Text, (b, _) => $"Narration (box at row {b[1]}):", new byte[] { 0x9E, 0x05 },
            "A text box centred on its text, at this row of the screen. The voice is off.",
            ps: P("row", L2Kind.Number, 1, 27, "Screen row of the top of the box, in 8-pixel rows (0 = top). A box takes 2 rows per line plus 2: a 2-line box fits up to row 22, a 4-line box up to row 18."));
        commands.Add(new L2CommandDef
        {
            Ops = new[] { 0x10 }, Name = "Ask a question", Category = Text, Template = new byte[] { 0x10, 0x02, 0, 0, 0, 0 },
            Describe = (b, w) => "Ask: " + string.Join(", ", Enumerable.Range(0, b[1]).Select(k => $"answer {k + 1} goes to {w.Jump(k)}")),
            Help = "Opens a new box with the answers, one per line; the cursor starts on the first line. Ask the question in a text step just before. " +
                   "Each answer goes to its step. B closes the box and the event carries on with the next step.",
            ParamsFor = b => Enumerable.Range(0, b[1]).Select(k => L2ParamDef.Jump($"answer {k + 1} goes to", k)).Prepend(Count("answers", 1, 1, 2, 4, "1-4 (a box has 4 lines)")).ToArray(),
        });
        One(0x47, "Text box style", Text, (b, _) => $"Text box style: {Opt(TextStyles, b[1]).ToLowerInvariant()}", new byte[] { 0x47, 0x10 },
            "Applies to the text boxes that follow in this event. Every event starts with the normal box.", 'G', ps: Pk("style", 1, TextStyles));
        One(0x48, "Text box position", Text, (b, _) => $"Put the next text box at column {b[1]}, row {b[2]}", new byte[] { 0x48, 0x02, 0x02 },
            "For the next text box only: puts it at a fixed place on the screen instead of over the speaker (for voices from off screen). Column 0 with row 0 does nothing. " +
            "Turns the voice off when the box is opened with \"Text: the person talked to speaks\"; \"a character speaks\" and \"a hero speaks\" bring the voice back.", 'G',
            ps: new[] { P("column", L2Kind.Number, 1, 31, "Screen column of the box's left edge, in 8-pixel columns (0 = left edge, 31 = right edge)."),
                        P("row", L2Kind.Number, 2, 27, "Screen row of the box's top edge, in 8-pixel rows (0 = top, 27 = bottom). A box takes 2 rows per line plus 2.") });
        One(0x49, "Text turns pages by itself", Text, (b, _) => b[1] == 0 ? "Text waits for a button again" : $"Text goes on by itself after {Frames(b[1])}",
            new byte[] { 0x49, 0xB4 }, "Every text box after this turns its page by itself after this many frames; the player can't speed it up. It lasts for the rest of the event: " +
            "set it back to 0 before the event ends, or later events (people's talk too) keep it.", ps: P("frames", L2Kind.Frames, 1, 255, "60 frames = 1 second. 0 = wait for a button (the normal way)."));
        One(0x4A, "Text background", Text, (b, _) => $"Text background: {(b[1] == 0 ? "normal" : "see-through")}", new byte[] { 0x4A, 0x00 },
            "The game's opening uses it for its text without a box.", 'G', rare: true, ps: Pk("background", 1, L((0, "normal"), (1, "see-through"))));
        One(0x50, "Text voice off", Text, (_, _) => "Text voice off", new byte[] { 0x50 }, "Works for the next box opened with \"Text: the person talked to speaks\" or narration. " +
            "\"A character speaks\" and \"a hero speaks\" set the speaker's voice again, and so does the end of each text.", rare: true);
        One(0x51, "Text voice from the speaker", Text, (_, _) => "Text voice: the speaker's", new byte[] { 0x51 }, "", rare: true);
        One(0x52, "Text voice: a sound", Text, (b, _) => $"Text voice: sound {b[1]:X2} ({Audio.SoundNames.Name(true, b[1])})", new byte[] { 0x52, 0x45 }, "Played every other letter. Works for the next box opened with \"Text: the person talked to speaks\"; \"a character speaks\" and \"a hero speaks\" set the speaker's voice again, and so does the end of each text.", rare: true,
            ps: P("sound", L2Kind.Sound, 1, 0x8E));
        One(0xB8, "Next message stays up while the player walks on", Text, (_, _) => "The next message stays up while the player walks on (like a sign)",
            new byte[] { 0xB8 }, "The event ends as soon as the next message is shown; the box stays up for 4 seconds or until the player moves.");

        // flow
        One(0x00, "End the event", Flow, (_, _) => "End of the event", new byte[] { 0x00 }, "Waits for a button if a text box is still open, brings the camera back to the leader, and ends. Every character the event held is let go: " +
            "characters that wander or follow start moving again.", 'G');
        One(0x42, "End the event", Flow, (_, _) => "End of the event", new byte[] { 0x42 }, "The same as \"End the event\" (00).", rare: true);
        One(0x1C, "Go to a step", Flow, (_, w) => $"Go to {w.Jump(0)}", new byte[] { 0x1C, 0, 0 }, "", 'G', ps: L2ParamDef.Jump("go to", 0));
        Add(new[] { 0x15, L2ExtraFlags.OpIfOn }, "If a story flag is on, go to a step", Flow, (b, w) => $"If {w.Flag(L2ExtraFlags.FlagOf(b))} is on, go to {w.Jump(0)}", new byte[] { 0x15, 0, 0, 0 },
            "", 'G', ps: new[] { FlagField(), L2ParamDef.Jump("go to", 0) });
        Add(new[] { 0x6A, L2ExtraFlags.OpIfOff }, "If a story flag is off, go to a step", Flow, (b, w) => $"If {w.Flag(L2ExtraFlags.FlagOf(b))} is off, go to {w.Jump(0)}", new byte[] { 0x6A, 0, 0, 0 },
            "", ps: new[] { FlagField(), L2ParamDef.Jump("go to", 0) });
        commands.Add(new L2CommandDef
        {
            Ops = new[] { 0x14 }, Name = "Check conditions", Category = Flow, Template = new byte[] { 0x14, 0x00, 0x00, 0x30, 0, 0, 0xFF },
            Help = "The checks run in order; story flag checks can be joined with \"and\" / \"or\". \"If so, go to\" and \"if not, go to\" jump on the result so far; when no jump is taken the event carries on with the next step. " +
                   "\"Is more than\" is wrongly true when the value is 0: use \"is at least\" with one more. \"A field monster was beaten\" never turns the answer to no: put it first, or right after an \"if not, go to\". " +
                   "Item counts look at the first stack only; a key item counts as 1. Use counters 00-0F.",
            Describe = (b, w) => "Check whether " + L2Conditions.Describe(b, w), ParamsFor = L2Conditions.Fields,
        });
        commands.Add(new L2CommandDef
        {
            Ops = new[] { 0x12 }, Name = "Say something different each time", Category = Flow, Template = new byte[] { 0x12, 0x0F, 0x02, 0, 0, 0, 0 },
            Describe = (b, w) => $"Counter {b[1]:X2} picks the next of: " + string.Join(", ", Enumerable.Range(0, b[2]).Select(k => w.Jump(k))) + " (the last one repeats)",
            Help = "Goes to the first step the first time, the second the next time, and so on; the counter is an event variable (start it at 0).",
            ParamsFor = b => Enumerable.Range(0, b[2]).Select(k => L2ParamDef.Jump($"time {k + 1} goes to", k))
                .Prepend(Count("choices", 2, 2, 3)).Prepend(Counter(1)).ToArray(),
        });
        One(0x84, "Stop here forever", Flow, (_, _) => "Stop here forever", null, "The event never goes on (the game never uses it).", rare: true);
        One(0x91, "Check casino coins", Flow, (b, _) => $"Check: at least {W(b, 1)} casino coins (the answer goes in flag FF)", new byte[] { 0x91, 0x01, 0x00 },
            "Follow it right away with \"If a story flag is on\" for flag FF: flag FF is shared with other checks and story battles, and is cleared when a map loads.", 'D', ps: Wd("coins", L2Kind.Word, 1));
        One(0x92, "Check whether a door is open", Flow, (b, w) => $"Check: is {w.Door(b[1])} open (the answer goes in flag FF)", new byte[] { 0x92, 0x00 },
            "Follow it right away with \"If a story flag is on\" for flag FF: flag FF is shared with other checks and story battles, and is cleared when a map loads.", ps: P("door", L2Kind.Door, 1));
        One(0xAB, "Check Dragon eggs", Flow, (b, _) => $"Check: at least {b[1]} Dragon eggs (the answer goes in flag FF)", new byte[] { 0xAB, 0x08 },
            "Follow it right away with \"If a story flag is on\" for flag FF: flag FF is shared with other checks and story battles, and is cleared when a map loads." + " It counts the first stack of eggs in the bag.", ps: P("eggs", L2Kind.Number, 1, 255, "1 or more (0 always answers no).", min: 1));

        // story flags and counters
        Add(new[] { 0x1A, L2ExtraFlags.OpOn }, "Turn a story flag on", Flags, (b, w) => $"Turn {w.Flag(L2ExtraFlags.FlagOf(b))} on", new byte[] { 0x1A, 0x00 },
            "Story flags remember what happened (shared by the whole game). Flags F0-FF are cleared each time a map loads, and FE / FF are used by the game " +
            "(the answer of checks and story battles): don't use them to remember anything.", 'G', ps: FlagField());
        Add(new[] { 0x1B, L2ExtraFlags.OpOff }, "Turn a story flag off", Flags, (b, w) => $"Turn {w.Flag(L2ExtraFlags.FlagOf(b))} off", new byte[] { 0x1B, 0x00 }, "", ps: FlagField());
        One(0x1D, "Set a counter", Flags, (b, _) => $"Counter {b[1]:X2} = {b[2]}", new byte[] { 0x1D, 0x0F, 0x00 },
            "Counters are event variables (0-255) that stay in the save. The game uses 01-0E. With the extra story flags in, counters 10-1F hold them: use 0F or below.", ps: new[] { Counter(1), P("value", L2Kind.Number, 2) });
        One(0x1E, "Add to a counter", Flags, (b, _) => $"Counter {b[1]:X2} + {b[2]}", new byte[] { 0x1E, 0x0F, 0x01 }, "Values go from 0 to 255: adding past 255 starts again from 0.", ps: new[] { Counter(1), P("add", L2Kind.Number, 2) });
        One(0x1F, "Take from a counter", Flags, (b, _) => $"Counter {b[1]:X2} - {b[2]}", new byte[] { 0x1F, 0x0F, 0x01 }, "Taking below 0 starts again from 255.", ps: new[] { Counter(1), P("take", L2Kind.Number, 2) });

        // party and items
        Add(new[] { 0x20, 0x21 }, "Give an item", Party, (b, w) => $"Give {w.Item((b[0] - 0x20) * 0x100 + b[1])}{(b[2] != 1 ? $" x{b[2]}" : "")}",
            new byte[] { 0x20, 0x01, 0x01 }, "No message is shown by itself: say it in a text box before. Items are given one at a time; when the bag is full " +
            "the game opens its full-bag screen for each one that doesn't fit.", ps: new[] { ItemOf(0x20), P("how many", L2Kind.Number, 2, 99, min: 1) });
        Add(new[] { 0x24, 0x25 }, "Take an item", Party, (b, w) => $"Take {w.Item((b[0] - 0x24) * 0x100 + b[1])}{(b[2] != 1 ? $" x{b[2]}" : "")}",
            new byte[] { 0x24, 0x01, 0x01 }, "Takes the item from the bag (only the first stack; equipped items aren't in the bag). Nothing happens when the party doesn't have it. " +
            "Never take more than the party has: the count wraps around and the party ends up with a lot of them (check the number first with \"Check conditions\"). " +
            "A key item is simply taken away (the number doesn't matter).",
            ps: new[] { ItemOf(0x24), P("how many", L2Kind.Number, 2, 99, "At most what the party has (check it first).", min: 1) });
        One(0x22, "Give gold", Party, (b, _) => $"Give {W(b, 1)} gold", new byte[] { 0x22, 0x64, 0x00 }, "Up to 65,535 per step. The party's gold stops at 9,999,999.", ps: Wd("gold", L2Kind.Word, 1));
        One(0x26, "Take gold", Party, (b, _) => $"Take {W(b, 1)} gold", new byte[] { 0x26, 0x64, 0x00 }, "Nothing is taken when the party has less, and the event can't tell: there is no check for gold, so the event goes on as if it was paid.", ps: Wd("gold", L2Kind.Word, 1));
        One(0x23, "A hero learns a spell", Party, (b, w) => $"{HeroName(b[1])} learns {w.Spell(b[2])}", new byte[] { 0x23, 0x00, 0x00 },
            "Only when the spell can be learned by that hero; no message.", ps: new[] { P("hero", L2Kind.Hero, 1, L2Heroes.Total - 1), P("spell", L2Kind.Spell, 2) });
        One(0x2B, "A hero joins the party", Party, (b, _) => $"{HeroName(b[1])} joins the party", new byte[] { 0x2B, 0x01 },
            "The hero's sprite appears with the party at once, on the leader's tile; on a map with dungeon controls only the leader shows until \"Line up the party\". " +
            "The party's sprites are made again: sprite changes, poses and holds on party members are undone. With 4 in the party already, the hero walks with " +
            "them on the map but isn't in the party (no menus, no battles).", ps: P("hero", L2Kind.Hero, 1, L2Heroes.Total - 1));
        One(0x2C, "A hero leaves the party", Party, (b, _) => $"{HeroName(b[1])} leaves the party", new byte[] { 0x2C, 0x01 }, "Never use it on the last member: the hero stays in the party but its sprite is taken off the map, leaving no leader. " +
            "The party's sprites are made again on the leader's tile (sprite changes, poses and holds on party members are undone).", ps: P("hero", L2Kind.Hero, 1, L2Heroes.Total - 1));
        One(0x28, "Fully restore the party", Party, (_, _) => "Fully restore the party (HP, MP, revives)", new byte[] { 0x28 }, "HP, MP and status of the heroes in the party (knocked-out heroes come back). Heroes not in the party aren't touched. No fade and no music, unlike the inn.");
        One(0x29, "Raise a hero's stat", Party, (b, _) => $"{HeroName(b[1])}: {Opt(Stats, b[2])} + {b[3]}/256 of its base", new byte[] { 0x29, 0x00, 0x00, 0x10 },
            "A permanent bonus of base x amount / 256.", ps: new[] { P("hero", L2Kind.Hero, 1, L2Heroes.Total - 1), Pk("stat", 2, Stats),
            P("amount", L2Kind.Number, 3, 255, "In 256ths of the stat's base value at the hero's level: 26 adds about a tenth, 128 half, 255 almost all of it.") });
        One(0xB9, "Fill a hero's IP gauge", Party, (b, _) => $"Fill {HeroName(b[1])}'s IP gauge", new byte[] { 0xB9, 0x00 }, "Nothing happens when the hero is knocked out.", ps: P("hero", L2Kind.Hero, 1, L2Heroes.Total - 1));
        One(0xBA, "Take off a hero's equipment", Party, (b, _) => $"Take off all of {HeroName(b[1])}'s equipment", new byte[] { 0xBA, 0x00 },
            "Used when a hero leaves for good; the items can be bought back in a shop.", 'D', ps: P("hero", L2Kind.Hero, 1, L2Heroes.Total - 1));
        One(0x81, "A capsule monster joins", Party, (b, w) => $"{w.Capsule(b[1])} joins", new byte[] { 0x81, 0x00 },
            "Shows the capsule monster screen, then the event goes on with the next step (the game always ends it right after).", 'G', ps: P("capsule monster", L2Kind.Capsule, 1, 6));
        One(0x3C, "The party gathers on the leader", Party, (_, _) => "The party walks together onto the leader", new byte[] { 0x3C },
            "Every follower walks onto the leader's tile and stays there until the event ends. On a map with dungeon controls the followers are hidden once they arrive (only the leader shows).",
            waits: "until they are there");
        One(0x3D, "Line up the party", Party, (_, _) => "Line up the party behind the leader (after members join or leave)", new byte[] { 0x3D, 0x00 }, "Makes the party's sprites again behind the leader, all on the leader's tile (after members join or leave). " +
            "On a map with dungeon controls it shows the whole party, not only the leader. Sprite changes, poses and holds on party members are undone.", 'C');

        // characters
        One(0x2D, "Show a character", Chars, (b, w) => $"Show {w.Who(b[1])}", new byte[] { 0x2D, 0x50 },
            "Story characters (10-4E) stay shown. Only works on a character that is on this map (hidden is fine): a story character on another map has to be sent here first. " +
            "It also undoes \"Character drawing\" set to not drawn.", ps: Who(1));
        One(0x2E, "Hide a character", Chars, (b, w) => $"Hide {w.Who(b[1])}", new byte[] { 0x2E, 0x50 }, "Story characters (10-4E) stay hidden. While hidden, steps that move, turn, put or hold it act on another character (the last one the event used): show it again first.", ps: Who(1));
        One(0x30, "Put a character on a point", Chars, (b, w) => $"Put {w.Who(b[1])} on {w.Point(b[2])}", new byte[] { 0x30, 0x50, 0x01 },
            "Moves it there at once and holds it still. A map or story character also stops wandering for good (its way of moving becomes \"Stand still, keep facing\" " +
            "until the map loads again): use \"Let a character move on its own\" to give it back. A point this map doesn't have puts it on the top-left tile.", ps: new[] { Who(1), P("point", L2Kind.Point, 2) });
        One(0x2F, "Put a character on a tile", Chars, (b, w) => $"Put {w.Who(b[1])} on tile ({b[2]}, {b[3]})", new byte[] { 0x2F, 0x50, 0, 0 },
            "Moves it there at once and holds it still. A map or story character also stops wandering for good (its way of moving becomes \"Stand still, keep facing\" " +
            "until the map loads again): use \"Let a character move on its own\" to give it back.", rare: true,
            ps: new[] { Who(1), P("x", L2Kind.Number, 2, 255, "Tile column on this map (0 = left edge)."), P("y", L2Kind.Number, 3, 255, "Tile row on this map (0 = top edge).") });
        One(0x31, "A character turns", Chars, (b, w) => $"{Cap(w.Who(b[1]))} turns {DirName(b[2])}", new byte[] { 0x31, 0x00, 0x02 },
            "A character that wanders may turn again on its own: hold it still first.", ps: new[] { Who(1), Pk("to face", 2, Directions) });
        One(0x33, "A character walks a path", Chars, (b, w) => $"{Cap(w.Who(b[2]))} walks {w.Path(b[1])}", new byte[] { 0x33, 0x00, 0x00 },
            "Paths belong to the map; most make the event wait until the walk is done. Every other map character stands still until the event ends. " +
            "The camera follows the walker unless the path says not to. If the walker is in the middle of an action, the walk waits for it to end " +
            "(an action that keeps going, like a tremble, makes it wait forever). A path into a wall or a character waits until the way is free. " +
            "A walker that isn't shown, or a path the map doesn't have: nothing happens.", ps: new[] { Who(2), P("path", L2Kind.Path, 1) });
        One(0x32, "Let a character move on its own", Chars,
            (b, w) => b[1] == 0xFF ? "Everyone held by the event moves on their own again" : $"{Cap(w.Who(b[1]))}: {Opt(MoveModes, b[2]).ToLowerInvariant()}",
            new byte[] { 0x32, 0x50, 0x05 }, "Lets a character the event holds move again, with the way of moving picked here (it keeps it until the map loads again). " +
            "With everyone, every held character (heroes too) is let go and goes on with the way of moving it has now: a character put on a tile or point has " +
            "\"Stand still, keep facing\" by then, so give it a way of moving one by one.",
            ps: new[] { P("who", L2Kind.WhoOrAll, 1), Pk("moves", 2, MoveModes, "Not used when \"who\" is everyone.") });
        One(0x77, "Hold a character still", Chars, (b, w) => $"Hold {w.Who(b[1])} still", new byte[] { 0x77, 0x50 }, "It stays where it is (it stops wandering or following) until the event ends or \"Let a character move on its own\" lets it go. It still does actions it's given, " +
            "but an action lets it go again (\"Wait for the action\" holds it again).", ps: Who(1));
        One(0xBE, "Hold a character still", Chars, (b, w) => $"Hold {w.Who(b[1])} still", new byte[] { 0xBE, 0x00 }, "The same as 77 (the game's code runs the same steps for both).", ps: Who(1));
        One(0x78, "Everyone stands still", Chars, (_, _) => "All map characters stand still", new byte[] { 0x78 },
            "Every map character stops where it is and keeps facing the same way, also after the event, until the map loads again. It doesn't hold them: " +
            "to let one move again use \"Let a character move on its own\" with that character. \"Let everyone move on their own\" only frees characters the event holds " +
            "(in an event started by talking to someone, only that person until the event walks a path).", 'C');
        One(0x79, "Wait for everyone to stop walking", Chars, (_, _) => "Wait until nobody is walking a path", new byte[] { 0x79 }, "Waits until every shown character, party included, has finished its path. Paths set to let the event go on count too. " +
            "A path that loops never finishes, so the event would wait forever.", waits: "until every walk is done");
        One(0x36, "Wait for a character to stop walking", Chars, (b, w) => $"Wait until {w.Who(b[1])} is done walking", new byte[] { 0x36, 0x00 }, "Use it after a walk whose path lets the event go on, to wait for that one character. A path that loops never finishes, so the event would wait forever.",
            waits: "until the walk is done", rare: true, ps: Who(1));
        One(0x34, "Change a character's sprite", Chars, (b, w) => $"{Cap(w.Who(b[1]))} looks like sprite {b[2]:X2}", new byte[] { 0x34, 0x50, 0x0A },
            "Lasts until the map loads again (then the character has its usual sprite). It also undoes \"Draw a character shifted\" and lets a character stopped by " +
            "\"Everyone stands still\" move its own way again (unless the event holds it).", ps: new[] { Who(1), P("sprite", L2Kind.Sprite, 2) });
        One(0x35, "Send a story character to another map", Chars, (b, w) => L2Persistent.IsAway(b[2], b[3])
                ? $"{Cap(w.Who(b[1]))} is sent away (to no map the party sees)"
                : $"{Cap(w.Who(b[1]))} goes to {w.Map(b[2])}, character start {b[3]}",
            new byte[] { 0x35, 0x10, 0x03, 0x01 }, "For story characters (10-4E): from now on they stand on that map at that start, from the next time it loads. " +
            "Gone from the map shown at once. Map 02 starts 7-14 are \"away\": the game sends story characters it is done with there.",
            ps: new[] { P("story character", L2Kind.Who, 1, L2Persistent.LastUsable, "10-4E. 4F is where the game keeps the parked ship, not a character.", min: 0x10), P("map", L2Kind.Map, 2), P("start", L2Kind.Number, 3) });
        One(0x68, "Add a map character (start-up script)", Chars, (b, w) => $"Add {NoSprite(w.Who(b[1]))} with sprite {b[2]:X2}", new byte[] { 0x68, 0x50, 0x00 },
            "Only in a map's start-up script, before anything else that uses characters.", 'G', rare: true,
            ps: new[] { P("who", L2Kind.Who, 1, 255, "Map character n (50 + n - 1) stands on the map's character start n. The map needs that start, or the character appears in the top-left corner.", min: 0x50), P("sprite", L2Kind.Sprite, 2) });
        One(0x7B, "Add a field monster (start-up script)", Chars, (b, w) => $"Add field monster {NoSprite(w.Who(b[1]))} with sprite {b[2]:X2}", new byte[] { 0x7B, 0x50, 0x00 },
            "Only in a map's start-up script, before anything else that uses characters. Field monster n uses the n-th group of this map's encounter list (Encounters). " +
            "Like a map character, it stands on character start n.", rare: true,
            ps: new[] { P("who", L2Kind.Who, 1, 0x6F, "50-6F (map characters 1-32). A higher one stops the game.", min: 0x50), P("sprite", L2Kind.Sprite, 2) });
        One(0x6C, "Draw a character shifted", Chars, (b, w) => $"Draw {w.Who(b[1])} shifted by ({(sbyte)b[2]}, {(sbyte)b[3]}) pixels", new byte[] { 0x6C, 0x50, 0, 0 },
            "Only the picture moves; the character stays on its tile (0, 0 draws it on its place again). To leave someone standing between two tiles, use Nudge.",
            ps: new[] { Who(1), P("x pixels", L2Kind.Signed, 2, 127, "+ moves it right, - left.", min: -128), P("y pixels", L2Kind.Signed, 3, 127, "+ moves it down, - up.", min: -128) });
        One(0x8B, "Nudge a character", Chars, (b, w) => $"Nudge {w.Who(b[1])} by ({(sbyte)b[2]}, {(sbyte)b[3]}) pixels", new byte[] { 0x8B, 0x50, 0, 0 },
            "It stands that many pixels off its tile until it is put on a tile or point again (-8, 0: between two tiles, as the Sinistrals appear). " +
            "After \"appears in a flash\", nudge only after \"Wait for the action\"; the game's way: appear, Draw shifted (-8, 0), Wait for the action, Draw shifted (0, 0), Nudge (-8, 0).",
            ps: new[] { Who(1), P("x pixels", L2Kind.Signed, 2, 127, "+ moves it right, - left.", min: -128), P("y pixels", L2Kind.Signed, 3, 127, "+ moves it down, - up.", min: -128) });
        One(0xC0, "Nudge a character onto another tile", Chars, (b, w) => $"Nudge {w.Who(b[1])} by ({(sbyte)b[2]}, {(sbyte)b[3]}) pixels and settle it on that tile",
            new byte[] { 0xC0, 0x50, 0, 0x10 }, "Moves it by that many pixels and makes the tile it ends on its tile (where it can be talked to and where it walks from). " +
            "Nudge by 16 to move one whole tile. The tile it left may still block the way until the map loads again; to move someone for good use \"Put a character on a point\".", ps: new[] { Who(1), P("x pixels", L2Kind.Signed, 2, 127, "+ moves it right, - left.", min: -128), P("y pixels", L2Kind.Signed, 3, 127, "+ moves it down, - up.", min: -128) });
        One(0x7A, "Show a sprite frame", Chars, (b, w) => $"{Cap(w.Who(b[1]))} shows frame {b[2]:X2}", new byte[] { 0x7A, 0x50, 0x00 },
            "00/01 down, 02/03 left, 04/05 up, 06/07 right; more poses follow from 08. The frame lasts until the character turns or moves, so hold it still first.", 'G', rare: true, ps: new[] { Who(1), P("frame", L2Kind.Hex, 2) });
        One(0xAF, "A character blinks", Chars, (b, w) => $"{Cap(w.Who(b[1]))} blinks", new byte[] { 0xAF, 0x50, 0x11 }, "It keeps blinking until \"A character stops blinking\" (also after the event).",
            ps: new[] { Who(1), P("rate", L2Kind.Hex, 2, 255, "Two digits: the first is how many frames between each on/off (1 fastest, F slowest), the second how many frames before it starts. 11 = fast flicker.") });
        One(0xB0, "A character stops blinking", Chars, (b, w) => $"{Cap(w.Who(b[1]))} stops blinking", new byte[] { 0xB0, 0x50 }, "It is drawn again, even if \"Character drawing\" had turned its drawing off.", ps: Who(1));
        One(0xB6, "Character drawing", Chars, (b, w) => $"{Cap(w.Who(b[1]))}: drawing {(b[2] & 0x80) switch { 0 => "on", _ => "off" }} (setting {b[2]:X2})",
            new byte[] { 0xB6, 0x50, 0x20 }, "20 = normal, A0 = not drawn (still blocks the way).", 'G',
            ps: new[] { Who(1), P("setting", L2Kind.Hex, 2, 255, "20 = drawn as normal, A0 = not drawn (it still blocks the way and still walks). Other values are untested.") });
        One(0xB1, "A character faces another", Chars, (b, w) => $"{Cap(w.Who(b[1]))} turns to face {w.Who(b[2])}", new byte[] { 0xB1, 0x00, 0x50 }, "", rare: true,
            ps: new[] { Who(1), Who(2, "toward") });
        One(0xB2, "Two characters face each other", Chars, (b, w) => $"{Cap(w.Who(b[1]))} and {w.Who(b[2])} face each other", new byte[] { 0xB2, 0x00, 0x50 }, "", rare: true,
            ps: new[] { Who(1), Who(2, "and") });
        One(0xB3, "The party looks at a character", Chars, (b, w) => $"The party turns to look at {w.Who(b[1])}", new byte[] { 0xB3, 0x50 }, "", rare: true, ps: Who(1));
        // record 4F of the story character table is the parked ship's place ($83:9123), not a character
        One(0xB5, "Remove the parked ship", Chars, (_, _) => "The parked ship is taken off the map", new byte[] { 0xB5 },
            "The ship's parked place (the game keeps it where story character 4F would be) is cleared, so the ship no longer stands on a map. " +
            "The ship shown now stays until the map loads again.", 'C', rare: true);
        One(0xB7, "Bring back a defeated field monster", Chars, (b, w) => $"Bring back {w.Who(b[1])}", new byte[] { 0xB7, 0x50 }, "Shows the field monster again with its monsters, and it walks again. On any other character it just shows it " +
            "(a story character is hidden again from the next map load; use \"Show a character\" for that).", 'C', rare: true, ps: Who(1));
        One(0xBD, "Add an effect character", Chars, (b, _) => $"Add effect character {b[1]:X2} (type {b[2]:X2})", new byte[] { 0xBD, 0x5E, 0x00 }, "Makes a character that looks like one of the map's movable pieces. It starts in the top-left corner (tile 0, 0), held: " +
            "put it somewhere with \"Put a character on a point\". The game uses it once.", 'C', rare: true,
            ps: new[] { P("id", L2Kind.Hex, 1, 0x6F, "48 + the actor slot it takes (the game uses 5E). Whatever character uses that slot is replaced.", min: 0x48),
                        P("type", L2Kind.Hex, 2, 255, "Which of the map's movable pieces it looks like.") });

        // character actions
        One(0xA3, "A character does an action", Moves, (b, w) => $"{Cap(w.Who(b[1]))}: {Opt(Actions, b[2]).ToLowerInvariant()}", new byte[] { 0xA3, 0x00, 0x64 },
            "Follow it with \"Wait for the action\" to wait until it's done (that also keeps the character where it is afterwards). A tremble or shake keeps going " +
            "(don't wait for it, the event would never go on): end it with the action \"Stop the action\" (or any other action). An action lets the character go: " +
            "one that wanders or follows walks off once the action is over, unless the event waits for the action or holds it (saving puts \"Hold a character still\" after it by itself). " +
            "A step (step up/down/left/right one tile) only happens when the tile ahead is free and inside the character's walk area; otherwise nothing happens.",
            ps: new[] { Who(1), Pk("action", 2, Actions) });
        One(0x86, "A character acts toward the leader's facing", Moves, (b, w) => $"{Cap(w.Who(b[1]))}: {Opt(ActionGroups, b[2]).ToLowerInvariant()} (turned the way the leader faces)",
            new byte[] { 0x86, 0x00, 0x64 }, "The action's up/down/left/right version is picked by the way the party leader faces. \"Back away\" only works while the leader faces up; " +
            "otherwise the character jumps down as if off a ledge. The same waiting and holding rules as \"A character does an action\".", ps: new[] { Who(1), Pk("action", 2, ActionGroups) });
        One(0x89, "Wait for the action", Moves, (b, w) => $"Wait until {w.Who(b[1])} finishes the action", new byte[] { 0x89, 0x00 }, "Then holds the character still. Never use it after an action that keeps going (tremble, shake, riding along with another character): " +
            "the event would wait forever.", waits: "until the action ends", ps: Who(1));
        One(0x98, "A character appears on a point (flash)", Moves, (b, w) => $"{Cap(w.Who(b[1]))} appears in a flash on {w.Point(b[2])}", new byte[] { 0x98, 0x50, 0x01 },
            "Works on a hidden character. It shows up after a moment; the event goes on at once (follow with \"Wait for the action\" to wait). " +
            "A story character shown this way is hidden again when the map loads: follow it with \"Show a character\" to keep it shown. " +
            "A point this map doesn't have puts it on the top-left tile.", ps: new[] { Who(1), P("point", L2Kind.Point, 2) });
        One(0x99, "A character vanishes (flash)", Moves, (b, w) => $"{Cap(w.Who(b[1]))} vanishes in a flash", new byte[] { 0x99, 0x50 }, "It isn't really hidden: it's no longer drawn and is moved to the top-left corner of the map. To have it gone for good (and a story character stay gone), " +
            "follow it with \"Hide a character\". To bring it back, use \"A character appears on a point (flash)\".", ps: Who(1));
        One(0x9D, "A character flickers away", Moves, (b, w) => $"{Cap(w.Who(b[1]))} flickers and vanishes", new byte[] { 0x9D, 0x50 }, "It isn't really hidden: it's no longer drawn and is moved to the top-left corner of the map. To have it gone for good (and a story character stay gone), " +
            "follow it with \"Hide a character\". To bring it back, use \"A character appears on a point (flash)\".", ps: Who(1));
        One(0xBF, "A character rides along with another", Moves, (b, w) => $"{Cap(w.Who(b[3]))} rides along with {w.Who(b[2])}", new byte[] { 0xBF, 0x93, 0x50, 0x51 },
            "The rider keeps riding until it's given another action (for example the action \"Stop the action\"). Don't \"Wait for the action\" on the rider: " +
            "the event would wait forever. It uses the rider's Picture setting, so give \"Action settings\" again after it if needed.", ps: new[] { Who(3, "rider"), Who(2, "carried by"), Pk("how", 1, L((0x93, "still"), (0x92, "spinning"))) });
        // 8C who a b: $7FE5CE = a, $7FE5A6 = b. "hold up an item" makes object 08 with graphics set a and frame b (the
        // game: 20 uses, all Maxim right before 86 00 40; a = 0A ordinary items, b 00-17; 0C 16 18 1A 1B = story items).
        // the sprite-change action (1C) gives the character sprite b
        One(0x8C, "Action settings", Moves, (b, w) => $"Action settings for {w.Who(b[1])}: picture set {b[2]:X2}, picture {b[3]:X2}", new byte[] { 0x8C, 0x00, 0x0A, 0x00 },
            "Picks the picture the character shows with the next \"Hold up an item\": the picture set (0A = the ordinary item pictures; the game's story items use 0C, 16, 18, 1A, 1B) " +
            "and the picture in it (00-17 in set 0A). The game always puts it right before \"Hold up an item\". " +
            "The action \"Change to the sprite set by the action settings\" gives the character the sprite numbered by Picture.", 'D',
            ps: new[] { Who(1), P("picture set", L2Kind.Hex, 2), P("picture", L2Kind.Hex, 3) });
        One(0xC6, "Play an animation on a character", Moves, (b, w) => $"Animation {b[1]:X2} on {w.Who(b[2])}", new byte[] { 0xC6, 0x00, 0x50 }, "Plays on the tile the character stands on now; it doesn't follow it if it moves. Up to 32 animations, rings and effect sprites can be on screen at once.",
            ps: new[] { P("animation", L2Kind.Hex, 1, 0x56, "00-0D and 15-56 (0E-14 are empty)."), Who(2, "on") });
        One(0x73, "Play an animation on a point", Moves, (b, w) => $"Animation {b[1]:X2} on {w.Point(b[2])}", new byte[] { 0x73, 0x25, 0x01 }, "Up to 32 animations, rings and effect sprites can be on screen at once. A point this map doesn't have puts it on the top-left tile.",
            ps: new[] { P("animation", L2Kind.Hex, 1, 0x56, "00-0D and 15-56 (0E-14 are empty)."), P("point", L2Kind.Point, 2) });
        One(0x9C, "Scatter animations over an area", Moves, (b, w) => $"{b[2]} x animation {b[3]:X2} scattered over {w.Area(b[1])}", new byte[] { 0x9C, 0x01, 0x08, 0x26 }, "Each one at a random tile of the area.",
            ps: new[] { P("area", L2Kind.Area, 1), P("how many", L2Kind.Number, 2, 32, "1-32 (only 32 effect sprites fit on screen, shared with rings and other animations).", min: 1),
                        P("animation", L2Kind.Hex, 3, 0x56, "00-0D and 15-56 (0E-14 are empty).") });
        // rings, the way the game makes them ($80:AA20, $83:C729, moved each frame at $83:E27D): how many sprites, their
        // distance from the centre in pixels, two tilt angles. changes (8E/9F size, 8F/90 the tilts): "rate" high nibble =
        // signed step, low nibble = every that many frames. "stop" with bit 7 = stop at (stop & 7F) x 2, without = keeps
        // going. 9F removes the ring when its size change stops. the game's warps: ring 0A 78 40 00, 8F 00 41, 9F 84 E1, A2
        const string ringHelp = "Sparkles around {0}, as in the game's warps (the Sinistrals at Shrine of Daos, characters appearing in a flash). " +
                                "On its own a ring stands still and stays: the game always follows it with Tilt a ring (it keeps turning), " +
                                "Grow or shrink then remove it (it closes in and goes) and Wait until a ring is gone, and adding it from the + menu adds those too. " +
                                "Values: how many sprites, their distance from the centre in pixels, and the ring's tilt at the start (40 = a quarter turn); the game's warps use 10, 120, 40 and 00. " +
                                "Up to 32 effect sprites can be on screen at once, shared with animations.{1}";
        const string ringFollow = " The ring stays where the character was; it doesn't follow it.";
        const string ringPoint = " A point this map doesn't have puts the ring in the top-left corner.";
        L2ParamDef RingNo(int pos, bool making) => P("ring", L2Kind.Hex, pos, 0xFE, making
            ? "A number you pick for this ring (00-FE) so later steps can change it. Not FF. Rings 01 and 02 are used by recovery spots' sparkles."
            : "The number the ring was given when it was made.");
        L2ParamDef RingCount(int pos) => P("how many", L2Kind.Number, pos, 32, "1-32 (32 effect sprites at most, shared with animations).", min: 1);
        foreach (var (op, from, kind) in new[] { (0x8D, "a point", 0x3C), (0xA0, "a character", 0x3C), (0xC2, "a point", 0x4F), (0xC3, "a character", 0x4F) })
        {
            bool point = from == "a point";
            One(op, $"Ring of sparkles around {from}" + (kind == 0x4F ? " (second kind)" : ""), Moves,
                (b, w) => $"Ring {b[1]:X2}: {b[3]} sparkle{(b[3] == 1 ? "" : "s")} around {(point ? w.Point(b[2]) : w.Who(b[2]))}, {b[4]} pixels out",
                new byte[] { (byte)op, 0x00, point ? (byte)1 : (byte)0, 0x0A, 0x78, 0x40, 0x00 },
                string.Format(ringHelp, from, point ? ringPoint : ringFollow), 'D', rare: false,
                ps: new[] { RingNo(1, true), point ? P("point", L2Kind.Point, 2) : Who(2, "around"), RingCount(3),
                            P("distance (pixels)", L2Kind.Number, 4), P("tilt at the start", L2Kind.Hex, 5), P("other tilt at the start", L2Kind.Hex, 6) });
        }
        foreach (var (op, from) in new[] { (0xC8, "a point"), (0xC9, "a character") })
        {
            bool point = from == "a point";
            One(op, $"Ring of effect sprites around {from}", Moves, (b, w) => $"Ring {b[1]:X2}: {b[4]} x sprite {b[3]:X2} around {(point ? w.Point(b[2]) : w.Who(b[2]))}, {b[5]} pixels out",
                new byte[] { (byte)op, 0x00, point ? (byte)1 : (byte)0, 0x55, 0x06, 0x40, 0x40, 0x00 }, string.Format(ringHelp, from, point ? ringPoint : ringFollow), 'D', rare: false,
                ps: new[] { RingNo(1, true), point ? P("point", L2Kind.Point, 2) : Who(2, "around"),
                            P("effect", L2Kind.Hex, 3, 0x56, "Which effect makes the ring: 3C and 4F are the two sparkle kinds, 30 and 55 also make rings. Others may not circle."), RingCount(4),
                            P("distance (pixels)", L2Kind.Number, 5), P("tilt at the start", L2Kind.Hex, 6), P("other tilt at the start", L2Kind.Hex, 7) });
        }
        One(0x8E, "Grow or shrink a ring", Moves, (b, _) => $"Ring {b[1]:X2}: {RingSize(b[2], b[3])}", new byte[] { 0x8E, 0x00, 0xB0, 0x21 },
            "Rate: the first digit is how far it moves each time (1-7 out, 8-F in: F = 1, E = 2 ... 8 = 8), the second how many frames between moves. " +
            "Stop: 80 and up stops at twice the rest in pixels (84 = 8 pixels); under 80 it keeps going.", 'C', rare: false,
            ps: new[] { RingNo(1, false), P("stop at", L2Kind.Hex, 2, 255, "80 and up: stops at twice the rest in pixels (84 = 8 pixels). Under 80: keeps going."), P("rate", L2Kind.Hex, 3, 255, "First digit: how far each time (1-7 out, 8-F in). Second: frames between moves.") });
        One(0x9F, "Grow or shrink a ring, then remove it", Moves, (b, _) => $"Ring {b[1]:X2}: {RingSize(b[2], b[3])}, then it goes", new byte[] { 0x9F, 0x00, 0x84, 0xE1 },
            "The game's warps close the ring in by 2 pixels a frame to 8 pixels (stop 84, rate E1), then it goes. It only goes once it stops: the stop must be 80 or more.", 'C', rare: false,
            ps: new[] { RingNo(1, false), P("stop at", L2Kind.Hex, 2, 255, "80 and up: stops at twice the rest in pixels (84 = 8 pixels). Under 80: keeps going."), P("rate", L2Kind.Hex, 3, 255, "First digit: how far each time (1-7 out, 8-F in). Second: frames between moves.") });
        One(0x8F, "Tilt a ring", Moves, (b, _) => $"Ring {b[1]:X2}: turns {RingTurn(b[2], b[3])}", new byte[] { 0x8F, 0x00, 0x00, 0x41 },
            "Makes the ring turn. Rate: the first digit is how far each time (1-7 one way, 8-F the other), the second how many frames between. Stop: under 80 it keeps turning (the game's warps: stop 00, rate 41).", 'C', rare: false,
            ps: new[] { RingNo(1, false), P("stop at", L2Kind.Hex, 2, 255, "Under 80: keeps turning. 80 and up: stops at angle (value - 80) x 2 (80 = 00, A0 = 40, a quarter turn)."), P("rate", L2Kind.Hex, 3, 255, "First digit: how far each time (1-7 one way, 8-F the other). Second: frames between turns.") });
        One(0x90, "Tilt a ring the other way", Moves, (b, _) => $"Ring {b[1]:X2}: turns the other way {RingTurn(b[2], b[3])}", new byte[] { 0x90, 0x00, 0x00, 0x21 },
            "Turns the ring about its other axis (the game uses it with Tilt a ring for a ring that wobbles as it turns). Same values as Tilt a ring.", 'C', rare: false,
            ps: new[] { RingNo(1, false), P("stop at", L2Kind.Hex, 2, 255, "Under 80: keeps turning. 80 and up: stops at angle (value - 80) x 2 (80 = 00, A0 = 40, a quarter turn)."), P("rate", L2Kind.Hex, 3, 255, "First digit: how far each time (1-7 one way, 8-F the other). Second: frames between turns.") });
        One(0x9A, "Remove a ring", Moves, (b, _) => $"Ring {b[1]:X2} fades away", new byte[] { 0x9A, 0x00 }, "The ring's sparkles fade out and go. Follow it with \"Wait until a ring is gone\" to wait for that. A ring that doesn't exist: nothing happens.", 'C', rare: false, ps: RingNo(1, false));
        One(0xA1, "Wait for a ring", Moves, (b, _) => $"Wait until ring {b[1]:X2} is done changing", new byte[] { 0xA1, 0x00, 0x00 }, "Waits until that change of the ring has stopped. A change set to keep going (stop under 80) never stops, so the event would wait forever. " +
            "If there's no such ring, the event goes on at once.", 'C', "until it stops changing", false,
            RingNo(1, false), Pk("change", 2, L((0, "size"), (1, "tilt"), (2, "other tilt"))));
        One(0xA2, "Wait until a ring is gone", Moves, (b, _) => $"Wait until ring {b[1]:X2} is gone", new byte[] { 0xA2, 0x00 }, "Waits until every sparkle of the ring is gone. Use it after \"Remove a ring\", or after \"Grow or shrink a ring, then remove it\" " +
            "(with a stop of 80 or more). A ring that is never removed keeps the event waiting forever. A ring that isn't on screen goes on at once.", 'C', "until it is gone", false, RingNo(1, false));
        One(0xC1, "Effect settings", Moves, (b, _) => $"Effect settings {b[1]:X2}, {b[2]:X2}", new byte[] { 0xC1, 0x1D, 0x00 }, "The game puts it right before \"Ring of sparkles around a point (second kind)\". It stores two values that no game code we have found reads, so it may do nothing.", '?', rare: true,
            ps: new[] { P("first", L2Kind.Hex, 1), P("second", L2Kind.Hex, 2) });

        // maps and places
        One(0x16, "Go to another map", Places, (b, w) => $"Go to {w.Map(b[1])}, arriving at point {b[3]}, and play its scene {b[2]}", new byte[] { 0x16, 0x03, 0x01, 0x01 },
            "The screen fades to black, the map loads with the party on the point (facing down, Maxim hidden) and that map's scene plays. " +
            "The scene has to exist there and fade the screen in (Show Maxim, Fade in), or the screen stays black for good. Nothing after this step runs. " +
            "Not for the world map (maps 00 and 01): leave through an exit for that.", 'D',
            ps: new[] { P("map", L2Kind.Map, 1), P("scene", L2Kind.Scene, 2), P("arrival point", L2Kind.ArrivalPoint, 3) });
        One(0x5E, "Leave through an exit", Places, (b, w) => $"Leave through {w.Exit(b[1])}", new byte[] { 0x5E, 0x00 }, "As if the party walked through that exit of the map. The event ends here. The exit must be one of this map's exits: any other number sends the party somewhere random.",
            ps: P("exit", L2Kind.Exit, 1));
        One(0x83, "Send the player elsewhere (before the map loads)", Places, (b, w) => $"Instead, go through {w.Exit(b[1])}", new byte[] { 0x83, 0x0A },
            "Only in the \"before the map loads\" event. The exit must be one of this map's exits. The game then loads that map and runs its own \"before the map loads\" event: " +
            "if that sends the party back (or the exit leads to this same map) the game hangs, so put a check (a story flag) around it.", rare: true, ps: P("exit", L2Kind.Exit, 1));
        One(0x85, "Choose where the player arrives (before the map loads)", Places, (b, w) => $"Arrive at {w.Point(b[1])}, facing {Opt(Facings, b[2] & 15)}", new byte[] { 0x85, 0x01, 0x00 },
            "Only in the \"before the map loads\" event. Works when the party comes in through an exit or from the world map; after \"Go to another map\" or the Escape spell " +
            "the party lands somewhere else. A point this map doesn't have puts the party on the top-left tile.", rare: true, ps: new[] { P("point", L2Kind.Point, 1), new L2ParamDef { Label = "facing", Kind = L2Kind.Choice, Options = Facings, Get = b => b[2] & 15, Set = (b, v) => b[2] = (byte)(v & 15) } });   // the byte is the facing ($80:BE04 shifts it into $05B2's high nibble)
        One(0x69, "Map settings", Places, (b, _) => "Map settings: " + (b[1] == 0 ? "none" : string.Join(", ", MapModeBits.Where(m => (b[1] & m.Item1) != 0).Select(m => m.Item2))),
            new byte[] { 0x69, 0x08 }, "Put it in the start-up script: every map load clears it first, and it sets all the settings at once (towns use 08 or 98, dungeons 01 or 11).",
            ps: P("settings", L2Kind.Hex, 1, 255, "Add up the parts: 01 dungeon controls, 02 intro-style text, 08 no Escape, 10 no Warp, 40 no field tools, 80 no Reset spell."));
        One(0xA9, "Where Escape leads", Places, (b, w) => b[1] >= 2 ? $"Escape leads to {w.Map(b[1])}, point {b[2]}" : $"Escape leads to world map spot {b[2]}", new byte[] { 0xA9, 0x10, 0x07 },
            "Put it in the start-up script: every map load forgets it. Without it, Escape leads to the world map where the party last entered a place.", 'C', rare: true,
            ps: new[] { P("map", L2Kind.Map, 1, 255, "00 = a spot on the world map; any other map = that map."),
                        P("point", L2Kind.Number, 2, 255, "With a map: one of that map's points. With 00: the world map place number (its list of entrances).") });
        // $80:AC48 sets $05BD-$05BF: only the reset spell and a puzzle restart read it ($83:B4..), not battles or the menu
        One(0xAC, "Where the Reset spell puts the party", Places, (b, w) => $"Reset puts the party on {w.Point(b[1])}, facing {Opt(Facings, b[2])}", null,
            "The place the Reset spell (and a puzzle's restart) puts the party back to. The game also changes it by itself each time the party walks through a door " +
            "into another room, and sets it to the arrival place on entering the map.", 'C', rare: true,
            ps: new[] { P("point", L2Kind.Point, 1), Pk("facing", 2, Facings) });
        One(0x54, "Open a door", Places, (b, w) => $"Open {w.Door(b[1])}", new byte[] { 0x54, 0x00 },
            "The door stays open only while the party is on this map. To keep it open, open it again in the start-up script, behind a story flag check.", 'D', ps: P("door", L2Kind.Door, 1));
        One(0x55, "Close a door", Places, (b, w) => $"Close {w.Door(b[1])}", new byte[] { 0x55, 0x00 },
            "Close it while the screen is showing (not faded to black), or it may show open again later. Every door is closed again when a map loads.", 'D', ps: P("door", L2Kind.Door, 1));
        One(0x43, "Copy map tiles from one area to another", Places, (b, w) => $"Copy the tiles of {w.Area(b[2])} onto {w.Area(b[1])}", new byte[] { 0x43, 0x01, 0x02 },
            "Changes the map (pictures and walls of both layers) and where the party can walk. Only the top-left corner of the \"onto\" area counts: the size comes from the \"from\" area. " +
            "Do it while the screen is showing: a copy made while the screen is black isn't drawn (add \"Draw the map again\" before fading in).", ps: new[] { P("onto area", L2Kind.Area, 1, 255, "Only its top-left corner is used."), P("from area", L2Kind.Area, 2, 255, "The tiles to copy (this sets the size).") });
        One(0x87, "Copy map tiles (quick, for animations)", Places, (b, w) => $"Copy the tiles of {w.Area(b[2])} onto {w.Area(b[1])} (quick)", new byte[] { 0x87, 0x01, 0x02 },
            "Follow it with \"Update where the party can walk\". Only the top-left corner of the \"onto\" area counts: the size comes from the \"from\" area. Not drawn while the screen is black.", 'D',
            ps: new[] { P("onto area", L2Kind.Area, 1, 255, "Only its top-left corner is used."), P("from area", L2Kind.Area, 2, 255, "The tiles to copy (this sets the size).") });
        One(0xB4, "Copy map tiles on chosen layers", Places, (b, w) => $"Copy the tiles of {w.Area(b[2])} onto {w.Area(b[1])} (layers {b[3]:X2})", new byte[] { 0xB4, 0x05, 0x04, 0x02 }, "Like \"Copy map tiles\", on the layers you pick. Only the top-left corner of the \"onto\" area counts.", rare: true,
            ps: new[] { P("onto area", L2Kind.Area, 1, 255, "Only its top-left corner is used."), P("from area", L2Kind.Area, 2, 255, "The tiles to copy (this sets the size)."), P("layers", L2Kind.Hex, 3, 255, "01 layer 1 pictures, 02 layer 2 pictures, 10 layer 1 walls, 20 layer 2 walls; add them up " +
                "(33 = everything, like Copy map tiles). Walls need \"Update where the party can walk\" after it.") });
        One(0x6B, "Update where the party can walk", Places, (_, _) => "Update where the party can walk", new byte[] { 0x6B }, "After changing map tiles.");
        One(0x88, "Update where the party can walk", Places, (_, _) => "Update where the party can walk", new byte[] { 0x88 }, "The same as the other \"Update where the party can walk\".", rare: true);
        One(0x7C, "Ship: what it can do", Places, (b, _) => $"Ship: {Opt(ShipAbilities, b[1]).ToLowerInvariant()}", new byte[] { 0x7C, 0x00 }, "", '?', rare: true, ps: Pk("can", 1, ShipAbilities));
        One(0x7D, "Ship: park it on the world map", Places, (b, _) => $"Park the ship at world map point {b[1]}", new byte[] { 0x7D, 0x01 }, "", 'C', rare: true,
            ps: P("point", L2Kind.Number, 1, 255, "A place on the world map (its own numbering; the game uses 01, 02, E0 and E4), not a point of this map."));
        One(0x7E, "Ship: where it is", Places, (b, _) => $"Ship: {Opt(ShipStates, b[1]).ToLowerInvariant()}", new byte[] { 0x7E, 0x00 }, "", 'C', rare: true, ps: Pk("state", 1, ShipStates));
        One(0x7F, "Ship: party aboard", Places, (b, _) => b[1] == 0 ? "The party is on foot" : "The party is aboard the ship", new byte[] { 0x7F, 0xFF }, "", 'C', rare: true, ps: Pk("party", 1, L((0, "on foot"), (0xFF, "aboard"))));
        One(0x80, "Ship: facing", Places, (b, _) => $"Ship faces {b[1]:X2}", null, "", '?', rare: true, ps: P("facing", L2Kind.Hex, 1));

        // shops and services
        One(0x17, "Rest at the inn", Shops, (b, _) => $"Rest at the inn ({b[1]} gold)", new byte[] { 0x17, 0x0A }, "Inn music, fade out and in, then everyone standing gets full HP and MP (fallen heroes stay down), then the price is paid. " +
            "If the party has less gold, the rest is free (nothing is taken).", waits: "until the rest is over", ps: P("price", L2Kind.Number, 1, 255, "Gold, 0-255."));
        One(0x18, "Open a shop", Shops, (b, w) => $"Open {w.Shop(b[1])} (the event ends)", new byte[] { 0x18, 0x01 }, "The event ends when the shop closes.", 'G', ps: P("shop", L2Kind.Shop, 1));
        One(0x19, "Open the church", Shops, (_, _) => "Open the church menu (the event ends)", new byte[] { 0x19 }, "Save, cure and so on; the event ends there.");
        One(0x53, "Start a story battle", Shops, (b, _) => $"Story battle {b[1]:X2}", new byte[] { 0x53, 0x00 },
            "Afterwards story flag FF is on when the party did not win (losing is game over except battles 0B and 25).", 'G', ps: P("battle", L2Kind.Battle, 1, 0x26));
        One(0xA5, "Game over", Shops, (_, _) => "Game over (back to the title screen)", new byte[] { 0xA5 }, "", rare: true);

        // camera
        commands.Add(new L2CommandDef
        {
            Ops = new[] { 0x41 }, Name = "Camera", Category = Cam, ParamsFor = CameraFields,
            Describe = (b, w) => CameraForm(b) switch
            {
                4 => "Wait until the camera stops",
                3 => $"Camera scrolls to tile ({b[2] + 1}, {b[3]}) at the top left, {SpeedText(b[1] & 15)}",
                2 => $"Camera scrolls so {w.Point(b[2])} is at the top left, {SpeedText(b[1] & 15)}",
                0 => $"Camera goes back to the leader, {SpeedText(b[1] & 15)}, and waits",
                _ => $"Camera moves {b[2]} tile{(b[2] == 1 ? "" : "s")} {DirName(b[1] >> 4)}, {SpeedText(b[1] & 15)}",
            },
            Template = new byte[] { 0x41, 0x12, 0x04 }, Waits = "\"wait\" and \"back to the leader\" wait for the camera",
            Help = "The camera stays where the event put it until it goes back to the leader (it also does when the event ends). Moves don't wait: add \"wait until it stops\". " +
                   "Use \"wait until it stops\" only after a step that sends the camera somewhere (a move or scroll, Camera scrolls to a tile, Camera stays where the leader is now): " +
                   "anywhere else it can wait forever.",
        });
        // $80:B49B: a fixed target on the leader's tile, and the camera is held there
        One(0x75, "Camera stays where the leader is now", Cam, (_, _) => "Camera stays on the leader's tile", new byte[] { 0x75 },
            "The camera goes to the leader's tile and stays there: it stops following the leader until Camera > goes back to the leader or the event ends. " +
            "It moves at once unless another camera step is still moving.");
        One(0xC4, "Camera scrolls to a tile", Cam, (b, _) => $"Camera scrolls to tile ({b[1]}, {b[2]})", new byte[] { 0xC4, 0, 0 }, "Centred on it, 2 pixels a frame (sideways first, then up or down). It doesn't wait: add Camera > wait until it stops. " +
            "The camera stays there until it goes back to the leader.", ps: new[] { P("x", L2Kind.Number, 1, 255, "Tile column (0 = left edge of the map)."), P("y", L2Kind.Number, 2, 255, "Tile row (0 = top).") });
        One(0x3B, "Camera jumps to a point", Cam, (b, w) => $"Camera jumps to {w.Point(b[1])}", new byte[] { 0x3B, 0x01 }, "At once, centred on it (the map is drawn again). The camera stays there until Camera > goes back to the leader or the event ends.", ps: P("point", L2Kind.Point, 1));
        One(0x3A, "Camera jumps to a tile", Cam, (b, _) => $"Camera jumps to tile ({b[1]}, {b[2]})", new byte[] { 0x3A, 0, 0 }, "At once, centred on it (the map is drawn again). The camera stays there until Camera > goes back to the leader or the event ends.", rare: true,
            ps: new[] { P("x", L2Kind.Number, 1, 255, "Tile column (0 = left edge of the map)."), P("y", L2Kind.Number, 2, 255, "Tile row (0 = top).") });

        // screen effects
        One(0x58, "Fade the screen out", Screen, (b, _) => $"Fade to black (step {b[1] >> 4}, every {Math.Max(1, b[1] & 15)} frames)", new byte[] { 0x58, 0x11 },
            "Follow it with \"Wait for the fade\". Once black it also stops a shake and lets the camera go back to the leader; a colour stays (use \"End the colour\"). Step 0 never finishes.",
            ps: new[] { L2ParamDef.Nibble("step", L2Kind.Number, 1, true, hint: "How much darker each time, 1 (smoothest) to 15 (at once). Not 0."), L2ParamDef.Nibble("frames per step", L2Kind.Number, 1, false, hint: "Frames between steps; 0 and 1 both mean every frame. Step 1 every 8 frames takes about 2 seconds.") });
        One(0x59, "Fade the screen in", Screen, (b, _) => $"Fade in from black (step {b[1] >> 4}, every {Math.Max(1, b[1] & 15)} frames)", new byte[] { 0x59, 0x11 },
            "Starts from black. Use step 1, 3, 5 or 15 (others leave the screen black or dim; 0 never finishes). Follow it with \"Wait for the fade\".",
            ps: new[] { L2ParamDef.Nibble("step", L2Kind.Number, 1, true, hint: "How much brighter each time: 1, 3, 5 or 15 (others end black or dim)."), L2ParamDef.Nibble("frames per step", L2Kind.Number, 1, false, hint: "Frames between steps; 0 and 1 both mean every frame. Step 1 every 8 frames takes about 2 seconds.") });
        One(0xA4, "Fade in quickly", Screen, (_, _) => "Fade in quickly", new byte[] { 0xA4 }, "From black to full in a quarter of a second; used after story battles. It doesn't wait: add \"Wait for the fade\" if needed.");
        One(0x76, "Wait for the fade", Screen, (_, _) => "Wait for the fade", new byte[] { 0x76 }, "", waits: "until the fade is done");
        One(0x57, "Wait for every screen effect", Screen, (_, _) => "Wait until every screen effect stops", new byte[] { 0x57 }, "Never ends during a shake, after any camera step (until the camera goes back to the leader), or while a colour change runs (one that doesn't stop by itself, see Flash a colour).", rare: true,
            waits: "until all effects stop");
        One(0x5A, "Shake the screen", Screen, (b, _) => $"The screen shakes (strength {b[2]}, how often {b[3]:X2})", new byte[] { 0x5A, 0x05, 0x02, 0x7F },
            "Keeps shaking until \"Stop the shaking\", even after the event ends (a fade to black stops it too).", 'G',
            ps: new[] { P("strength", L2Kind.Number, 2, 15, "How far it jumps: up to about half this many pixels each way (the game uses 1-15)."),
                        P("how often (of 255)", L2Kind.Hex, 3, 255, "Chance each frame of a new jump: 7F (the game's value) = about every other frame, FF = every frame, 00 = never.") });
        One(0x8A, "Stop the shaking", Screen, (_, _) => "Stop the shaking", new byte[] { 0x8A }, "", 'G');
        One(0x56, "Stop all screen effects", Screen, (_, _) => "Stop all screen effects", new byte[] { 0x56 }, "Stops a shake at once. A fade or a colour stops where it is and stays (\"End the colour\" removes a colour). The camera goes back to following the leader.");
        One(0x95, "Flash a colour", Screen, (b, _) => $"Flash {ColourName(b[1])} {ColourRun(b)}", new byte[] { 0x95, 0xFF, 0x00, 0x3C },
            "Mixes a colour into the screen, going from full colour down (or from none up) toward the end strength. It only stops by itself when Frames is no more than " +
            "the bigger strength; otherwise it starts over, so end it in time with \"End the colour\" (the game: 95 FF 00 3C, Wait 60 frames, End the colour). " +
            "The colour stays until \"End the colour\".", ps: ColourFields());
        One(0x94, "Darken with a colour", Screen, (b, _) => $"Darken: {DarkenName(b[1])} {ColourRun(b)}", new byte[] { 0x94, 0xE0, 0x10, 0x10 },
            "Takes a colour away from the screen (white 31 = black), going from none up (or from full down) toward the end strength. It only stops by itself when Frames " +
            "is no more than the bigger strength; otherwise it starts over: freeze it with \"Keep the colour as it is\", or remove it with \"End the colour\". " +
            "The colour stays until \"End the colour\". The game: 94 E0 10 10 (darken by 16 in 16 frames), then Keep the colour as it is.", ps: ColourFields(darken: true));
        One(0x96, "Darken with a colour, at half brightness", Screen, (b, _) => $"Darken at half brightness: {DarkenName(b[1])} {ColourRun(b)}", null,
            "Takes a colour away from the map and the characters and also halves the brightness, so it gets darker than \"Darken with a colour\". Text boxes keep their colours. " +
            "The same rule: it only stops by itself when Frames is no more than the bigger strength. It stays until \"End the colour\".", rare: true, ps: ColourFields(darken: true));
        One(0x97, "End the colour", Screen, (_, _) => "End the colour (back to the map's look)", new byte[] { 0x97 },
            "Takes away the colour of Flash or Darken at once and puts back the map's own colour settings. It also puts back which layers show (undoes \"Write a screen register\" 2C). " +
            "It doesn't undo \"Wash the colours toward white\", \"Custom colour fade\" or palette colour changes.");
        One(0xC5, "Keep the colour as it is", Screen, (_, _) => "Keep the colour as it is now", new byte[] { 0xC5 }, "Stops a Flash or Darken where it is now, so the colour stays on the screen. \"End the colour\" takes it away later.", 'C', rare: true);
        One(0x93, "Wash the colours toward white", Screen, (b, _) => $"Colours toward white (channels {b[1]:X2}, step {(sbyte)b[2]}, every {b[3]} frames)", null,
            "Brightens the map's colours toward white in 32 steps (characters keep their colours). Use it again with step -1 to bring the colours back; \"End the colour\" doesn't.", rare: true,
            ps: new[] { P("channels", L2Kind.Hex, 1, 7, "Which colour parts get brighter: 01 red, 02 green, 04 blue; add them up (07 = all)."),
                        P("step", L2Kind.Signed, 2, 127, "1 = toward white, -1 = from white back to normal. Other values make wrong colours.", min: -128),
                        P("frames per step", L2Kind.Number, 3, 255, "Frames between the 32 steps; 0 means 256.") });
        One(0x9B, "Custom colour fade", Screen, (b, _) => "Custom colour fade", null,
            "Adds a colour to every map colour, then changes it by a step once a frame for 20 frames. Whether the step adds or takes depends on earlier effects, so test it. " +
            "The game never uses it.", rare: true);
        One(0x46, "Set a palette colour", Screen, (b, _) => $"Palette colour {b[1]:X2} = {W(b, 2):X4}", null, "It lasts until the game writes the palette again (a map load, the map's colour animation).", rare: true, ps: new[] { P("colour", L2Kind.Hex, 1, 255, "00-7F the map's colours, 80-FF the characters' colours (16 per palette row)."), Wd("value (BGR15)", L2Kind.Hex, 2) });
        One(0x44, "Add to a palette colour", Screen, (b, _) => $"Palette colour {b[1]:X2} + {W(b, 2):X4}", null, "Adds to one colour. A part that goes past full spills into the next part, so keep the sum under full. It lasts until the game writes the palette again (a map load, the map's colour animation).", rare: true, ps: new[] { P("colour", L2Kind.Hex, 1, 255, "00-7F the map's colours, 80-FF the characters' colours (16 per palette row)."), Wd("add (BGR15)", L2Kind.Hex, 2) });
        One(0x45, "Take from a palette colour", Screen, (b, _) => $"Palette colour {b[1]:X2} - {W(b, 2):X4}", null, "Takes from one colour. Taking more than a part holds changes the other parts. It lasts until the game writes the palette again (a map load, the map's colour animation).", rare: true, ps: new[] { P("colour", L2Kind.Hex, 1, 255, "00-7F the map's colours, 80-FF the characters' colours (16 per palette row)."), Wd("take (BGR15)", L2Kind.Hex, 2) });
        One(0x3E, "Screen off", Screen, (_, _) => "Screen off (black at once)", null, "", rare: true);
        One(0x3F, "Screen on", Screen, (_, _) => "Screen on (full brightness at once)", null, "", rare: true);
        One(0x40, "Draw the map again", Screen, (_, _) => "Draw the whole map again", null, "", rare: true);
        One(0xC7, "Draw the map again (dark screen)", Screen, (_, _) => "Draw the map again (while the screen is dark)", new byte[] { 0xC7 }, "", 'D', rare: true);
        One(0x82, "Open up the leader's room", Screen, (_, _) => "Show the leader's room from inside and draw the map again", new byte[] { 0x82 },
            "Works out which room the leader stands in, shows it from inside (roof off) and draws the map again. The game uses it after putting the party somewhere else, before the fade in.", 'D', rare: true);
        One(0x60, "Write a screen register", Screen, (b, _) => $"Screen register 21{b[1]:X2} = {b[2]:X2}", new byte[] { 0x60, 0x2C, 0x1F }, "For experts. The game writes some registers itself every frame or on a map load, and \"End the colour\" puts 2C back.", rare: true,
            ps: new[] { P("register", L2Kind.Hex, 1, 0x33, "The SNES register 21xx, 00-33. 2C = which layers show (1F all, 04 only the text layer), 30 / 31 / 32 = colour maths."),
                        P("value", L2Kind.Hex, 2, 255, "Written as it is.") });
        // $80:B67D: modes index LayerScrollModes, 80+ skip it, 5-7F jump past the table
        var layerModes = L((0, "follows the camera"), (1, "fixed"), (2, "parallax"), (3, "scrolls by itself"), (4, "parallax (other)"), (0x80, "left as it is"));
        One(0xCA, "Layer scrolling", Screen, (b, _) => $"Layer {b[1] / 2 + 1}: {Opt(layerModes, b[2]).ToLowerInvariant()} ({b[3]:X2})", new byte[] { 0xCA, 0x00, 0x03, 0x21 },
            "Lasts until the map loads again.", rare: true,
            ps: new[] { Pk("layer", 1, L((0, "1"), (2, "2"), (4, "3"), (6, "4"))), Pk("mode", 2, layerModes),
                        P("setting", L2Kind.Hex, 3, 255, "Two digits: the left one is across, the right one is up and down. Scrolls by itself: 0 still, 1-4 = 1 to 4 pixels a frame one way, " +
                          "5-8 = 1 to 4 pixels the other way (9-F don't work). Parallax: 0 = 1/8 of the camera's moves, 1 = 1/4, 2 = 1/2, 3 = doesn't move, 7 = moves with the camera. " +
                          "Parallax (other): 0 = 8 times, 1 = 4 times, 2 = 2 times, 3 = the same as the camera. Not used by the other modes.") });
        One(0x74, "Battle background", Screen, (b, _) => $"Battles here use background {b[1]:X2}", new byte[] { 0x74, 0x05 }, "Every map load sets it back to 00 (Desert), so put it in the map's start-up script.", rare: true,
            ps: Pk("background", 1, L2Gfx.BgNames.Select((name, k) => (k, $"{k:X2} {name}")).Append((0x18, "18 (keeps the one loaded)")).ToArray()));

        // music and sound
        One(0x4B, "Set the map's music", Sound, (b, w) => $"Music: {w.Song(b[1])}", new byte[] { 0x4B, 0x01 }, "Nothing changes when that song already plays; it comes back after a battle. After \"Play a song now\" with the same song it does nothing, so the map keeps its old song " +
            "for the next load: put \"Stop the music\" first if you need it.",
            ps: P("song", L2Kind.Song, 1, 0x3E));
        One(0x6F, "Play a song now", Sound, (b, w) => $"Play {w.Song(b[1])} now", new byte[] { 0x6F, 0x02 }, "For a scene. The map's own song comes back when a map loads. After a battle with a field monster the song from this step plays again.", ps: P("song", L2Kind.Song, 1, 0x3E));
        One(0x70, "Fade the music out", Sound, (_, _) => "Fade the music out", new byte[] { 0x70 }, "Takes a second; \"Wait for the music fade\" waits for it. Afterwards \"Set the map's music\" plays even the same song again.");
        One(0x71, "Wait for the music fade", Sound, (_, _) => "Wait for the music to fade out", new byte[] { 0x71 }, "Waits 60 frames (a second) from here. Put it right after \"Fade the music out\": without that it waits about 4 seconds.", waits: "60 frames");
        One(0x72, "Stop the music", Sound, (_, _) => "Stop the music", new byte[] { 0x72 }, "");
        One(0x4C, "Play a sound", Sound, (b, _) => $"Sound {b[1]:X2}: {Audio.SoundNames.Name(true, b[1])}", new byte[] { 0x4C, 0x15 }, "Silent while \"Sounds on or off\" is off.", ps: P("sound", L2Kind.Sound, 1, 0x8E));
        One(0xAE, "Sounds on or off", Sound, (b, _) => b[1] == 0xFF ? "Sounds on again" : "Sounds off", new byte[] { 0xAE, 0x00 }, "Off mutes sound effects, the letters' voice and door sounds too. Music keeps playing. It stays off until \"Sounds on\" or the next map.",
            ps: Pk("sounds", 1, L((0x00, "off"), (0xFF, "on"))));
        One(0x4D, "Wait for a music cue", Sound, (b, _) => $"Wait for music cue {b[1]}", new byte[] { 0x4D, 0x21 }, "Waits until the playing song reaches that point. Only songs that have cue marks get there: with another song, or no music, the event waits forever.",
            waits: "until the song gets there", rare: true, ps: P("cue", L2Kind.Number, 1, 255, "A mark inside the song: the event goes on when the song has reached it."));
        One(0x4E, "Wait for the sound to end", Sound, (_, _) => "Wait for the sound to end", null, "Waits while a sound effect plays. The game never uses it.", 'C', "until the sound ends", true);

        // waiting
        One(0x37, "Wait (frames)", Time, (b, _) => $"Wait {Frames(b[1])}", new byte[] { 0x37, 0x1E }, "60 frames are a second.", waits: "the time given", ps: P("frames", L2Kind.Frames, 1));
        One(0x38, "Wait (seconds)", Time, (b, _) => $"Wait {b[1]} second{(b[1] == 1 ? "" : "s")}", new byte[] { 0x38, 0x01 }, "", waits: "the time given", ps: P("seconds", L2Kind.Number, 1));

        // rarely used / system
        var specials = L((0, "fade the credits area"), (1, "title sequence"), (2, "cinema bars"), (3, "reset the game"), (4, "world map scene"),
                         (5, "staff roll"), (6, "hang"), (7, "big font"), (8, "normal font (screen left black)"));
        // 5B 04 runs WorldMapScene $86:AEB1: 02-07 the ship crossings, 08/09 nothing, the rest story scenes
        var worldScenes = Enumerable.Range(1, 0x16).Select(k => (k, Ferries.FirstOrDefault(f => f.Item1 == k).Item2 ?? k switch
        {
            0x08 or 0x09 => "does nothing", 0x0A => "story scene (the game: Chaed)", 0x0B or 0x0E => "story scene (the game: Shrine of Daos 5F)",
            0x0C => "story scene (the game: map DC)", 0x0D => "story scene (the game: Portravia)", 0x0F or 0x11 => "story scene (the game: map E6)",
            0x10 => "story scene (the game: Bound Kingdom)", 0x12 => "story scene (the game: Eserikto)", 0x13 => "story scene (the game: Tanbel)",
            0x14 => "story scene (the game: Kirmo Laboratory)", 0x15 => "story scene (the game: Elcid)", 0x16 => "story scene (the game: Parcelyte, the ending)",
            _ => "story scene",
        })).ToArray();
        var specialWhat = new L2ParamDef
        {
            Label = "what", Kind = L2Kind.Choice, Options = specials, Get = b => b[1], Set = (b, v) => b[1] = (byte)v,
            Rebuild = (b, v) => (v is 3 or 6 ? new byte[] { 0x5B, (byte)v } : new byte[] { 0x5B, (byte)v, (byte)(v == 4 ? 2 : b.Length > 2 ? b[2] : 0) }, null),
        };
        commands.Add(new L2CommandDef
        {
            Ops = new[] { 0x5B }, Name = "Special scene", Category = Special, Rare = true, Template = new byte[] { 0x5B, 0x04, 0x02 },
            Help = "A world map scene plays over the world map (ships, the airship, story scenes), then this map loads again: follow it with \"Go to another map\" " +
                   "(a ferry crossing goes to the port). Fading the credits area and the normal font need the cinema bars on to show anything. Values above 08 crash the game.",
            ParamsFor = b => b.Length > 2 ? new[] { specialWhat, b[1] switch
            {
                4 => Pk("scene", 2, worldScenes),
                0 => Pk("fade", 2, L((0, "in"), (1, "out"))),
                1 => Pk("which", 2, L((0, "long title scene (the opening)"), (1, "short title scene"), (2, "world fly-over (the event ends)"))),
                2 => Pk("bars", 2, L((0, "off (screen left dark)"), (1, "on"))),
                _ => P("value", L2Kind.Hex, 2),
            } } : new[] { specialWhat },
            Describe = (b, _) => Special5B(b),
        });
        string Special5B(byte[] b) => b[1] switch
        {
            0x00 => b[2] != 0 ? "Fade the credits area out" : "Fade the credits area in",
            0x01 => b[2] switch { 0 => "Play the title sequence (the opening, then the title screen)", 1 => "Play the short title scene", 2 => "Play the world fly-over and end", _ => $"Title scene {b[2]:X2}" },
            0x02 => b[2] != 0 ? "Cinema bars on" : "Cinema bars off (screen left dark)",
            0x03 => "Reset the game",
            0x04 => $"World map scene {b[2]:X2}: {Opt(worldScenes, b[2])}",
            0x05 => "Play the staff roll, then back to the map",
            0x06 => "Hang forever",
            0x07 => "Load the big font",
            0x08 => "Load the normal font again (the screen stays black: fade in)",
            _ => $"Special {b[1]:X2}",
        };
        One(0xA7, "Followers stop or resume", Special, (b, _) => b[1] == 0 ? "Followers stop following the leader's steps" : "Followers follow again", new byte[] { 0xA7, 0x00 }, "Stop: the other heroes don't copy the leader's steps. It lasts only until the leader finishes a \"walk a path\" step (outside dungeons) " +
            "or the map loads, so use it again before each walk.", 'C', rare: true,
            ps: Pk("followers", 1, L((0x00, "stop"), (0xFF, "follow"))));
        One(0xA8, "Enter or leave the Ancient Cave", Special, (b, _) => b[1] == 0 ? "Enter the Ancient Cave (party and items reset)" : "Leave the Ancient Cave", new byte[] { 0xA8, 0x01 }, "Enter keeps the party's items and equipment aside and empties them; Leave gives them back. Always pair them: entering twice keeps " +
            "the empty cave party over the real one.", 'D', rare: true,
            ps: Pk("what", 1, L((0, "enter"), (1, "leave"))));
        One(0xA6, "Place the cave floor's monsters", Special, (_, _) => "Place this floor's monsters (Ancient Cave)", new byte[] { 0xA6 }, "Only in the Ancient Cave (after \"Enter\"), elsewhere it's skipped. It adds the floor's monsters, sets dungeon controls, no Warp and no Reset, " +
            "and the floor's battle background. Use it in the start-up script only: it adds characters after the ones already made.", 'C', rare: true);
        One(0xAA, "Turn puzzle switches 00-1F off", Special, (_, _) => "Turn puzzle switches 00-1F off", new byte[] { 0xAA }, "Turns all puzzle switches 00-1F of the map off at once (these are the switches a save keeps).", 'C', rare: true);
        // $8E:BCAD: 8 random opened chests get the eggs, then the egg bag slot is cleared (with no egg the write lands on the gold)
        One(0xAD, "Hide the Dragon eggs again", Special, (_, _) => "Hide the 8 Dragon eggs in opened chests again", new byte[] { 0xAD },
            "Picks 8 chests the player has already opened, anywhere in the game, closes them again and puts the Dragon eggs in them. Every Dragon egg leaves the bag. " +
            "Only use it when the bag holds Dragon eggs: without one the party loses most of its gold.", 'C', rare: true);
        One(0xBB, "Show the report screen", Special, (_, _) => "Show the report screen (defeats and other records) and end", new byte[] { 0xBB }, "The game uses it at the very end. After it, the event stops at the next step that waits, without a normal end: held characters stay held " +
            "and the leader is held too. Follow it with \"Special scene: hang\" or a step that doesn't need the event.", 'G', rare: true);
        // $80:B646 rebuilds the walls of the last tile copy, then stops without 00's release
        One(0xBC, "Update the walls of the copied tiles and end", Special, (_, _) => "Make the last copied tiles block or free the way, and end the event", new byte[] { 0xBC },
            "Use it after \"Copy map tiles (quick)\" so the copied tiles block or free the way like they look. It ends the event without the normal end: it doesn't wait " +
            "for a text box or the camera, and only the leader is let go (other held characters stay held).", 'C', rare: true);
        One(0xCB, "Message speed", Special, (b, _) => $"Message speed = {b[1]}", new byte[] { 0xCB, 0x02 }, "Changes the player's own Message speed setting (CONFIG), and it stays changed after the event.", 'C', rare: true,
            ps: P("speed", L2Kind.Number, 1, 2, "0 fast, 1 normal, 2 slow (the CONFIG menu's speeds)."));
        One(0xCC, "Remember the last story battle", Special, (_, _) => "Remember Maxim's level from the last story battle", new byte[] { 0xCC },
            "Keeps Maxim's level at the start of the last story battle, only the first time (when nothing is kept yet). The game uses it after the Egg Dragon. " +
            "What shows it is not known.", '?', rare: true);
        One(0x6D, "Credits text", Special, (b, _) => "Credits text", null, "Clears the text layer and writes a line in small letters (A-Z, a-z, 0-9, - . / and spaces).", rare: true);
        One(0x6E, "Credits text (tall)", Special, (b, _) => "Credits text (tall letters)", null,
            "Writes a line in tall letters (two rows) without clearing. Load the big font first (\"Special scene\": cinema bars on, or big font).", rare: true);
        foreach (int op in new[] { 0x27, 0x2A, 0x39, 0x4F, 0x5F })
            One(op, "Nothing", Special, (_, _) => "(does nothing)", null, "This command does nothing.", rare: true);
        foreach (int op in new[] { 0x02, 0x11, 0x5C, 0x5D })
            One(op, "Crash", Special, (_, _) => "(crashes the game)", null, "Not a real command: the game stops here.", rare: true);
        return commands;
    }

    // a count of jumps (question answers, counter choices) at pos. the jumps follow from jumpsAt, 2 bytes each
    private static L2ParamDef Count(string label, int pos, int min, int jumpsAt, int max = 8, string hint = "") => new()
    {
        Label = label, Kind = L2Kind.Number, Min = min, Max = max, Hint = hint,
        Get = b => b[pos], Set = (_, _) => { },
        Rebuild = (b, v) =>
        {
            var bytes = new byte[jumpsAt + 2 * v];
            Array.Copy(b, bytes, Math.Min(b.Length, bytes.Length));
            bytes[pos] = (byte)v;
            return (bytes, Enumerable.Range(0, v).Select(k => k < b[pos] ? k : -1).ToArray());
        },
    };

    // the fields of a camera command (41) for the form its bytes have
    private static L2ParamDef[] CameraFields(byte[] b)
    {
        var form = new L2ParamDef
        {
            Label = "camera", Kind = L2Kind.Choice,
            Options = L((0, "goes back to the leader"), (1, "moves some tiles"), (2, "scrolls to a point (point at the top left)"), (3, "scrolls to a tile (top left)"), (4, "wait until it stops")),
            Get = CameraForm, Set = (_, _) => { },
            // (a wait has no speed, its nibble is 0: "at once", which the game never uses, so 2 then)
            Rebuild = (old, v) => (CameraBytes(v, CameraForm(old) == 4 || (old[1] & 15) == 0 ? 2 : old[1] & 15), null),
        };
        var speed = L2ParamDef.Nibble("speed", L2Kind.Number, 1, false, hint: "Pixels a frame: 1, 2, 4 or 8 (the game uses 1, 2 and 4). Other speeds step past the spot and the camera shakes there for good, " +
            "so saving makes them the nearest of those. 0 = at once, which the game never uses: the map isn't drawn where the camera lands, so saving makes it 4. " +
            "For a jump use \"Camera jumps to a point\". The camera moves sideways first, then up or down.", options: CameraSpeeds);
        return CameraForm(b) switch
        {
            1 => new[] { form, L2ParamDef.Nibble("direction", L2Kind.Choice, 1, true, options: Directions), L2ParamDef.Byte("tiles", L2Kind.Number, 2, 63, "How far, counted from where the camera is now.", min: 1), speed },
            // (the byte after the form can't be FF: "41 xx FF" is "wait for the camera", one byte shorter)
            2 => new[] { form, L2ParamDef.Byte("point", L2Kind.Point, 2, 0xFE, "The point ends up just off the top-left corner: the screen starts one tile right of it, on its row."), speed },
            // (the game's byte is one less than the left edge tile, $80:B592 adds 1)
            3 => new[] { form, new L2ParamDef { Label = "left edge tile", Kind = L2Kind.Number, Min = 1, Max = 0xFF, Hint = "The map column at the left edge of the screen.",
                                                Get = b => b[2] + 1, Set = (b, v) => b[2] = (byte)(v - 1) },
                         L2ParamDef.Byte("top edge tile", L2Kind.Number, 3, 255, "The map row at the top edge of the screen."), speed },
            4 => new[] { form },
            _ => new[] { form, speed },
        };
    }

    // which form a camera command has: 0 back, 1 move, 2 to a point, 3 to a tile, 4 wait
    public static int CameraForm(byte[] b) =>
        b.Length < 3 ? 4 : b[2] == 0xFF ? 4 : (b[1] >> 4) == 6 ? 3 : (b[1] >> 4) == 7 ? 2 : b[2] == 0 ? 0 : 1;

    // a camera command of the given form, keeping the speed
    public static byte[] CameraBytes(int form, int speed) => form switch
    {
        1 => new byte[] { 0x41, (byte)(0x10 | speed), 0x02 },
        2 => new byte[] { 0x41, (byte)(0x70 | speed), 0x01 },
        3 => new byte[] { 0x41, (byte)(0x60 | speed), 0, 0 },
        4 => new byte[] { 0x41, 0x00, 0xFF },
        _ => new byte[] { 0x41, (byte)speed, 0x00 },
    };

    private static (int, string)[] FlashColours => L((0xE0, "white"), (0x20, "red"), (0x40, "green"), (0x80, "blue"), (0x60, "yellow"), (0xA0, "magenta"), (0xC0, "cyan"));
    // 94 / 96 subtract: taking red away leaves the screen cyan
    private static (int, string)[] DarkenColours => L((0xE0, "black (all colours)"), (0x20, "take red (looks cyan)"), (0x40, "take green (looks purple)"),
        (0x80, "take blue (looks yellow)"), (0x60, "take red and green (looks blue)"), (0xA0, "take red and blue (looks green)"), (0xC0, "take green and blue (looks red)"));
    private static string DarkenName(int c) => Opt(DarkenColours, c & 0xE0).ToLowerInvariant();

    private static L2ParamDef[] ColourFields(bool darken = false) => new[]
    {
        new L2ParamDef { Label = "colour", Kind = L2Kind.Choice, Options = darken ? DarkenColours : FlashColours,
            Get = b => b[1] & 0xE0, Set = (b, v) => b[1] = (byte)((b[1] & 0x1F) | v) },
        new L2ParamDef { Label = "start strength", Kind = L2Kind.Number, Max = 31, Get = b => b[1] & 0x1F, Set = (b, v) => b[1] = (byte)((b[1] & 0xE0) | (v & 0x1F)),
            Hint = "Only for the first frame: going down always starts from full (31), going up from 0. The bigger of start and end sets the speed." },
        L2ParamDef.Byte("end strength", L2Kind.Number, 2, 31, "Where it stops (0-31)."),
        L2ParamDef.Byte("frames", L2Kind.Frames, 3, 255, "About how long it takes to cross the bigger strength. It stops by itself only if this is no more than the bigger strength; 0 = at once."),
    };

    // where a colour step (94 95 96) goes and whether it stops. $84:8037: the step is (bigger x 8) / frames eighths a
    // frame, the stop check only fires once a step is a whole strength or more, else the eighths wrap and it starts over
    private static string ColourRun(byte[] b)
    {
        int start = b[1] & 31, end = b[2], frames = b[3];
        string from = start >= end ? "from full" : "from none";
        bool stops = frames == 0 || frames <= Math.Max(start, end);
        return $"({from} to {end}, {Frames(frames)}{(stops ? "" : ", keeps going: end it with End the colour")})";
    }

    private static string ColourName(int c) => (c & 0xE0) switch
    {
        0xE0 => "white", 0x20 => "red", 0x40 => "green", 0x80 => "blue", 0x60 => "yellow", 0xA0 => "magenta", 0xC0 => "cyan", _ => "no colour",
    };

    public static string HeroName(int h) => h < L2Characters.AllNames.Length ? L2Characters.AllNames[h] : $"hero {h}";
    public static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
