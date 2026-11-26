using LufiaForge.Core.Lufia2;

namespace LufiaForge.Modules.Lufia2;

// what saving puts in by itself when the event uses something the map doesn't have at that step (like Tidy.cs does
// for colours and rings). these need the stage (where the leader stands, who is hidden), so they're worked out before
// the texts get fitted (that adds steps and the stage's step numbers would be off), as step objects, then put in.
// the ones that change the map (a character made in an event, the leader's stand-in, a scene on another map) are in
// L2EventFixes and run after the write. none of them change the game's own events (checked against all 1322)
public partial class L2ScriptEditor
{
    // what the stage says about the steps, read before anything is added
    private sealed class StagePlan
    {
        // a step that moves a hidden character: show it first (who)
        public List<(L2Step Step, int Who)> ShowFirst { get; } = new();
        // an end reached with Maxim hidden by this event (an End step, or a text that ends the event)
        public List<L2Step> ShowLeaderAt { get; } = new();
        // the leader's tile and facing at each step that makes him flicker away, in order
        public Dictionary<L2Step, (int X, int Y, int Dir)> LeaderAt { get; } = new();
        // the leader's tile at each step that makes a character (68), where it goes if it has no start of its own
        public Dictionary<L2Step, (int X, int Y)> MadeAt { get; } = new();
    }

    private StagePlan PlanFromStage()
    {
        var plan = new StagePlan();
        if (_script == null || _rom == null || _event?.Entry == null || _run.Count == 0) return plan;
        HashSet<int> cast;
        try { cast = L2Cutscene.CastIds(_rom, _map); } catch (Exception) { cast = new(); }
        bool leaderShownAtStart = _start?.Actors.GetValueOrDefault(0) is { Visible: true };
        // below a map change (16 / 5E) steps are only reached by jumps, so reading top to bottom says nothing about
        // them: only playback's own path counts there
        bool leaving = false;
        for (int i = 0; i < _script.Steps.Count; i++)
        {
            var step = _script.Steps[i];
            if (!step.IsText && step.Bytes.Length > 0 && step.Op is 0x16 or 0x5E) leaving = true;
            if (step.Bytes.Length == 0 || Before(i) is not { } state) continue;
            var leader = state.Actors.GetValueOrDefault(0);
            // the event hid Maxim and ends without showing him again: the player would walk about unseen. (one that
            // starts with him hidden is left alone, the game's map 02 has one, and so is one after a map change, the
            // game's have 13.) ends playback doesn't reach too, read top to bottom: showing him when he's there already
            // does nothing
            bool endsHidden = _event.Entry.Head != L2EventBlocks.GameList && leaderShownAtStart && (!leaving || _firstVisit.ContainsKey(i)) && leader is { Visible: false };
            if (step.IsText)
            {
                if (step.End == 0x00 && endsHidden) plan.ShowLeaderAt.Add(step);
                continue;
            }
            if (step.Op == 0x00 && endsHidden) plan.ShowLeaderAt.Add(step);
            if (L2EventFixes.LeaderVanishes(step))
                plan.LeaderAt[step] = leader is { Placed: true } ? (leader.X, leader.Y, leader.Dir) : (0, 0, 1);
            if (step.Op == 0x68 && step.Bytes.Length >= 3 && leader is { Placed: true })
                plan.MadeAt[step] = (leader.X, leader.Y);
            if (!_firstVisit.ContainsKey(i)) continue;
            // put, turned or walked while hidden, the game moves another character instead. only a cutscene character
            // (made hidden for cutscenes) or one this event hid: the stage can't always tell for the others (the game's
            // own events have 12 such steps where the stage is wrong)
            if (step.Op is 0x2F or 0x30 or 0x31 or 0x33 && step.Bytes.Length >= 2)
            {
                int who = step.Bytes[1];
                if (who < 0x50 || !state.Actors.TryGetValue(who, out var actor) || actor.Visible || !actor.Placed) continue;
                bool hidHere = _run.TakeWhile(r => r.Step != i).Any(r => _script.Steps[r.Step] is { IsText: false } hide && hide.Bytes.Length >= 2 && hide.Bytes[0] == 0x2E && hide.Bytes[1] == who);
                if (cast.Contains(who) || hidHere) plan.ShowFirst.Add((step, who));
            }
        }
        return plan;
    }

    // puts in the steps the plan asks for: Show before a hidden character moves, Show Maxim before an end he'd be
    // hidden at. returns (shown first, leader shown)
    private (int Shown, int Leader) FitFromStage(StagePlan plan)
    {
        if (_script == null) return (0, 0);
        int shown = 0, leader = 0;
        foreach (var (step, who) in plan.ShowFirst)
        {
            int at = _script.Steps.IndexOf(step);
            // shown already right before it (two steps on the same character)
            if (at < 0 || at > 0 && _script.Steps[at - 1] is { IsText: false } prev && prev.Bytes.Length >= 2 && prev.Bytes[0] == 0x2D && prev.Bytes[1] == who) continue;
            InsertBefore(at, new L2Step { Bytes = new byte[] { 0x2D, (byte)who } });
            shown++;
        }
        foreach (var end in plan.ShowLeaderAt)
        {
            int at = _script.Steps.IndexOf(end);
            if (at < 0) continue;
            if (end.IsText)
            {
                // a text that ends the event goes on instead, to Show Maxim and an End (him hidden while it's read)
                end.End = 0x01;
                _script.Steps.InsertRange(at + 1, new[] { new L2Step { Bytes = new byte[] { 0x2D, 0x00 } }, new L2Step { Bytes = new byte[] { 0x00 } } });
            }
            else InsertBefore(at, new L2Step { Bytes = new byte[] { 0x2D, 0x00 } });
            leader++;
        }
        return (shown, leader);
    }

    // puts added before the step at index: jumps to that step now go to added, so every way there gets it too
    private void InsertBefore(int index, L2Step added)
    {
        var old = _script!.Steps[index];
        foreach (var other in _script.Steps)
            foreach (var jump in other.Jumps)
                if (jump.Step == old) jump.Step = added;
        _script.Steps.Insert(index, added);
    }

    // after the event is written: the fixes that change the map (the start-up script, the leader's stand-in) and
    // other maps (a scene to arrive in). returns what they did
    private List<string> FixMapAfterSave(StagePlan plan, int head, int id, bool isInit)
    {
        var notes = new List<string>();
        var rom = _rom!;
        // the k-th character made (68) in the open event, where the leader stands then
        var madeSpots = _script!.Steps.Where(s => !s.IsText && s.Op == 0x68 && s.Bytes.Length >= 3).Select(s => plan.MadeAt.TryGetValue(s, out var at) ? at : ((int X, int Y)?)null).ToList();
        try
        {
            notes.AddRange(L2EventFixes.MadeInEvents(rom, _map, (h, i, k) => !isInit && h == head && i == id && k < madeSpots.Count ? madeSpots[k] : null));
        }
        catch (Exception ex) { notes.Add("(A character made in an event couldn't be moved to the start-up script: " + ex.Message + ")"); }
        if (!isInit && head != L2EventBlocks.GameList)
        {
            var places = _script.Steps.Where(L2EventFixes.LeaderVanishes).Select(s => plan.LeaderAt.TryGetValue(s, out var at) ? at : (0, 0, 1)).ToList();
            if (places.Count > 0)
            {
                try { notes.AddRange(L2EventFixes.StandInForLeader(rom, _map, head, id, places)); }
                catch (Exception ex) { notes.Add("(Maxim flickering away couldn't be given a look-alike: " + ex.Message + ")"); }
            }
        }
        // any save on the map, the start-up script's too
        try { notes.AddRange(L2EventFixes.LeftoverStarters(rom, _map)); }
        catch (Exception ex) { notes.Add("(The \"on entering\" event goes to a scene that isn't there, and it couldn't be taken out: " + ex.Message + ")"); }
        return notes;
    }
}
