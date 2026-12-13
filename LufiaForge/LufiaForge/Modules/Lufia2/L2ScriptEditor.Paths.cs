using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LufiaForge.Core.Lufia2;

namespace LufiaForge.Modules.Lufia2;

// drawing a path on the stage. a character is picked, each click adds a place it heads for (sideways first, then up
// or down, like the game walks a path), and Done writes the path to the map (L2Paths, the map info's +12 list and a
// walk program in the info block) and adds "A character walks a path" (33 path who), or points the step being
// edited at it
public partial class L2ScriptEditor
{
    private int _pathWho = -1, _pathId = -1, _pathInsertAt = -1;
    private L2Step? _pathStep;
    // where the walk is drawn from: the path's own start if it has one, else where the character stands (_pathStands,
    // null when the stage doesn't know where it is)
    private (int X, int Y) _pathFrom;
    private (int X, int Y)? _pathStart, _pathStands;
    private readonly List<(int X, int Y)> _pathCorners = new();

    [ObservableProperty] private bool _isDrawingPath;
    [ObservableProperty] private bool _pathHasStart;
    [ObservableProperty] private bool _isPickingPathStart;
    [ObservableProperty] private string _pathInfo = "";
    [ObservableProperty] private L2Option? _pathSpeed;
    [ObservableProperty] private L2Option? _pathFace;
    [ObservableProperty] private bool _pathCameraFollows;
    [ObservableProperty] private bool _pathEventGoesOn;
    [ObservableProperty] private string _pathWait = "0";

    // the route being drawn: a mark for each tile it goes over, the places numbered
    public ObservableCollection<L2StageMark> PathMarks { get; } = new();

    public IReadOnlyList<L2Option> PathSpeeds => Speeds;
    private static readonly L2Option[] Speeds = new[]
    {
        // only speeds that go into 64: with any other the walker never lands on its goal (L2Paths.IsSafeSpeed)
        new L2Option(2, "Very slow"), new L2Option(4, "Slow"), new L2Option(8, "Normal"), new L2Option(16, "Running"), new L2Option(32, "Very fast"),
    };

    public IReadOnlyList<L2Option> PathFaces => Faces;
    private static readonly L2Option[] Faces = new[]
    {
        new L2Option(-1, "the way it walked"), new L2Option(0, "up"), new L2Option(1, "down"), new L2Option(2, "left"), new L2Option(3, "right"),
    };

    private void ReadPaths() =>
        _paths = L2Paths.Read(_rom!, _map).Select(p => (p.Id, $"path {p.Id} (to {p.X},{p.Y})")).ToList();

    // from the stage's menu: who walks a new path whose first place is (x, y)
    // (a character the stage doesn't know the place of starts its path on (x, y) instead)
    public void StartPath(int who, int x, int y)
    {
        var state = StateForInsert();
        if (state == null) return;
        if (!state.Actors.TryGetValue(who, out var actor) || !actor.Placed) { StartPathHere(who, x, y); return; }
        BeginPath(who, (actor.X, actor.Y), -1, null, new L2Paths.Plan());
        _pathInsertAt = InsertIndex;
        if (x != actor.X || y != actor.Y) _pathCorners.Add((x, y));
        DrawPath();
    }

    // from the stage's menu: who gets put on (x, y) and walks a new path from there, wherever it stood before
    public void StartPathHere(int who, int x, int y)
    {
        var state = StateForInsert();
        if (state == null) return;
        var stands = state.Actors.TryGetValue(who, out var actor) && actor.Placed ? (actor.X, actor.Y) : ((int, int)?)null;
        BeginPath(who, stands, -1, null, new L2Paths.Plan { Start = (x, y) });
        _pathInsertAt = InsertIndex;
        DrawPath();
    }

    // from a "walks a path" card: draws its path on the stage so it can be changed
    public void EditPath(L2FieldVm field)
    {
        if (_rom == null || _script == null || !CanEdit || IsPlaying) return;
        var step = field.Step;
        if (step.IsText || step.Op != 0x33 || step.Bytes.Length < 3) return;
        int index = _script.Steps.IndexOf(step);
        int who = step.Bytes[2], id = step.Bytes[1];
        var before = Before(index) ?? _start;
        var stands = before != null && before.Actors.TryGetValue(who, out var actor) && actor.Placed ? (actor.X, actor.Y) : ((int X, int Y)?)null;
        var path = L2Paths.Read(_rom, _map).FirstOrDefault(p => p.Id == id);
        var from = path != null && L2Paths.StartOf(path.Program) is { } own ? own : stands;
        if (from == null)
        {
            // nowhere known to walk from: the path gets a start of its own, on its first place (moved with Set the start)
            if (path == null) { StageInfo = $"The map has no path {id}, and {Name(who)} isn't on the map before step {index + 1}: make it appear first, or start a new path from the stage's menu."; return; }
            from = (path.X, path.Y);
        }
        var plan = path != null ? L2Paths.ToPlan(path, from.Value.X, from.Value.Y) : null;
        if (plan != null && stands == null && plan.Start == null) plan.Start = from;
        // a path that other steps of the map walk too gets a new number, so they keep theirs
        bool shared = path != null && L2Script.MapScripts(_rom, _map).SelectMany(s => s.Ops)
            .Any(o => !o.IsText && o.At != step.At && o.At + 2 < _rom.Length && _rom.ReadByte(o.At) == 0x33 && _rom.ReadByte(o.At + 1) == id);
        BeginPath(who, stands, path != null && plan != null && !shared ? id : -1, step, plan ?? new L2Paths.Plan { Start = stands == null ? from : null });
        DrawPath();
        if (path == null) PathInfo = $"The map has no path {id}: click the places to walk to. " + PathInfo;
        else if (plan == null) PathInfo = $"Path {id} does more than walk to places (it checks the leader, walks at random or jumps), so it can't be drawn here: drawing makes a new path for this step. " + PathInfo;
        else if (shared) PathInfo = $"Other steps of this map walk path {id} too: the changes go into a new path for this step only. " + PathInfo;
    }

    // stands = where the stage has the character before the walk (null if it doesn't know)
    private void BeginPath(int who, (int X, int Y)? stands, int id, L2Step? step, L2Paths.Plan plan)
    {
        _picked = -1;
        _pathWho = who; _pathId = id; _pathStep = step;
        _pathStands = stands; _pathStart = plan.Start;
        _pathFrom = plan.Start ?? stands ?? (0, 0);
        PathHasStart = plan.Start != null;
        IsPickingPathStart = false;
        _pathCorners.Clear();
        _pathCorners.AddRange(plan.Corners);
        PathSpeed = Speeds.FirstOrDefault(o => o.Value == L2Paths.SafeSpeed(plan.Speed)) ?? AddSpeed(L2Paths.SafeSpeed(plan.Speed));
        PathFace = Faces.FirstOrDefault(o => o.Value == plan.FaceAtEnd) ?? Faces[0];
        PathCameraFollows = plan.CameraFollows;
        PathEventGoesOn = plan.EventGoesOn;
        PathWait = plan.WaitFirst.ToString();
        IsDrawingPath = true;
        ShowStage();
    }

    private static L2Option AddSpeed(int speed) => new(speed, $"speed {speed}");

    // a click on the stage while drawing: a place to head for (clicking the last one again takes it back)
    public void PathClick(int x, int y)
    {
        if (!IsDrawingPath) return;
        if (IsPickingPathStart)
        {
            IsPickingPathStart = false;
            _pathStart = _pathFrom = (x, y);
            PathHasStart = true;
            DrawPath();
            return;
        }
        var last = _pathCorners.Count > 0 ? _pathCorners[^1] : _pathFrom;
        if ((x, y) == last) { if (_pathCorners.Count > 0) _pathCorners.RemoveAt(_pathCorners.Count - 1); }
        else if (_pathCorners.Count >= 80) { PathInfo = "That's as many places as one path takes here."; return; }
        else _pathCorners.Add((x, y));
        DrawPath();
    }

    [RelayCommand]
    public void PathUndoCorner()
    {
        if (!IsDrawingPath || _pathCorners.Count == 0) return;
        _pathCorners.RemoveAt(_pathCorners.Count - 1);
        DrawPath();
    }

    // Set the start: the next click on the stage is where the character gets put before it walks
    [RelayCommand]
    public void PathPickStart()
    {
        if (!IsDrawingPath) return;
        IsPickingPathStart = !IsPickingPathStart;
        DrawPath();
    }

    // Start where it stands: no start of its own (only when the stage knows where the character is)
    [RelayCommand]
    public void PathClearStart()
    {
        if (!IsDrawingPath || _pathStart == null) return;
        if (_pathStands is not { } stands)
        {
            PathInfo = $"The stage doesn't know where {Name(_pathWho)} stands at this point, so the path keeps its start. Make it appear first (✨ appears here) to walk from there.";
            return;
        }
        _pathStart = null;
        _pathFrom = stands;
        PathHasStart = false;
        IsPickingPathStart = false;
        DrawPath();
    }

    [RelayCommand]
    public void PathCancel()
    {
        if (!IsDrawingPath) return;
        IsPickingPathStart = false;
        IsDrawingPath = false;
        PathMarks.Clear();
        StageInfo = "The path wasn't saved.";
        ShowStage();
    }

    [RelayCommand]
    public void PathDone()
    {
        if (!IsDrawingPath || _rom == null || _main == null || _script == null) return;
        if (_pathCorners.Count == 0) { PathInfo = "Click at least one place to walk to first."; return; }
        if (!int.TryParse(PathWait.Trim(), out int wait) || wait is < 0 or > 255) { PathInfo = "The wait before it sets off is 0 to 255 frames (60 a second)."; return; }
        IsPickingPathStart = false;
        var plan = new L2Paths.Plan
        {
            Start = _pathStart,
            Speed = PathSpeed?.Value ?? L2Paths.NormalSpeed, FaceAtEnd = PathFace?.Value ?? -1, WaitFirst = wait,
            CameraFollows = PathCameraFollows, EventGoesOn = PathEventGoesOn,
        };
        plan.Corners.AddRange(_pathCorners);
        int id;
        try
        {
            var edit = new L2MapEdit(_rom, _map);
            id = _pathId >= 0 ? _pathId : edit.NextPathId();
            edit.SetPath(id, _pathCorners[0].X, _pathCorners[0].Y, plan.Flags, L2Paths.Build(plan));
            edit.Apply(_rom);
        }
        catch (Exception ex) { PathInfo = "Not saved: " + ex.Message; return; }
        _main.NotifyRomModified($"Lufia II: map {_map:X2} path");
        ReadPaths();
        IsDrawingPath = false;
        PathMarks.Clear();
        string who = L2EventCommands.Cap(Name(_pathWho));
        // (a step being changed that's no longer in the event gets no new step instead: that made it twice)
        if (_pathStep != null && !_script.Steps.Contains(_pathStep))
            StageInfo = $"Path {id} saved to the map, but the step that walked it isn't in the event any more: pick the path in a \"walks a path\" step.";
        else if (_pathStep != null)
        {
            if (_pathStep.Bytes[1] != id)
            {
                Remember();
                var bytes = (byte[])_pathStep.Bytes.Clone(); bytes[1] = (byte)id; _pathStep.Bytes = bytes;
            }
            Changed(true);
            StageInfo = $"Path {id} saved to the map; step {_script.Steps.IndexOf(_pathStep) + 1} walks it.";
        }
        else
        {
            Insert(_pathInsertAt, new L2Step { Bytes = new byte[] { 0x33, (byte)id, (byte)_pathWho } });
            StageInfo = $"Path {id} saved to the map, and a step added: {who} walks it.";
        }
        StageInfo += (plan.EventGoesOn ? " The event goes on while it walks (\"Wait for a character to stop walking\" waits for it)." : " The event waits until the walk is done.") +
                     " A path doesn't go round walls or people: a step that's blocked waits until the way is free, so check the red marks in playback.";
        Status = $"Path {id} written to map {_map:X2}.";
    }

    partial void OnPathSpeedChanged(L2Option? value) => DrawPath();
    partial void OnPathFaceChanged(L2Option? value) => DrawPath();

    // the route on the stage: each tile it walks over, the places numbered, a red mark where a wall stops it
    private void DrawPath()
    {
        PathMarks.Clear();
        if (!IsDrawingPath) return;
        var route = L2Paths.Route(_pathFrom.X, _pathFrom.Y, _pathCorners);
        L2StageMap? map = null;
        try { map = L2StageMap.Read(_rom!, _map); } catch (Exception) { }
        string? blocked = null;
        var (prevX, prevY) = _pathFrom;
        foreach (var (x, y, dir) in route)
        {
            string? hit = map?.Wall(prevX, prevY, dir);
            if (hit != null && blocked == null) blocked = $"a wall or {hit} stops it at ({x}, {y}): in the game it would wait there for good";
            PathMarks.Add(new L2StageMark { Left = x * 16 + 4, Top = y * 16 + 4, Width = 8, Height = 8, IsSource = hit != null });
            (prevX, prevY) = (x, y);
        }
        PathMarks.Add(new L2StageMark { Left = _pathFrom.X * 16, Top = _pathFrom.Y * 16, Width = 16, Height = 16, Label = "start", IsCorner = true });
        for (int k = 0; k < _pathCorners.Count; k++)
            PathMarks.Add(new L2StageMark { Left = _pathCorners[k].X * 16, Top = _pathCorners[k].Y * 16, Width = 16, Height = 16, Label = $"{k + 1}", IsCorner = true });
        int frames = route.Count * 64 / Math.Max(1, PathSpeed?.Value ?? L2Paths.NormalSpeed);
        string who = L2EventCommands.Cap(Name(_pathWho));
        if (IsPickingPathStart)
        {
            PathInfo = $"Click the tile where {Name(_pathWho)} should start: it gets put there first, then walks the path. (Click 📍 Set the start again to keep the start as it is.)";
            return;
        }
        string start = _pathStart is { } s
            ? $"It starts on ({s.X}, {s.Y}): {Name(_pathWho)} gets put there first, wherever it stood. "
            : $"It starts where {Name(_pathWho)} stands ({_pathFrom.X}, {_pathFrom.Y}); 📍 Set the start to pick another tile. ";
        PathInfo = $"{who}'s path{(_pathId >= 0 ? $" {_pathId}" : " (new)")}: {_pathCorners.Count} place{(_pathCorners.Count == 1 ? "" : "s")}, {route.Count} steps, about {frames / 60.0:0.#} s. " + start +
                   "Click tiles to add the places it walks to in turn (sideways first, then up or down); click the last one again or right-click to take it back." +
                   (blocked != null ? $" Careful: {blocked}." : "");
    }
}
