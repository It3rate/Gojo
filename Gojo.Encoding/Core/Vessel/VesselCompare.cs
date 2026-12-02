namespace Gojo.Encoding.Core.Vessel;

/// <summary>One published port lane at one tick: a cell lane's count (or unread), or a
/// word lane's support mask.</summary>
public readonly record struct VesselLaneValue(bool IsCell, int Value, bool Unread)
{
    public static VesselLaneValue Word(int mask) => new(false, mask, false);
    public static VesselLaneValue Count(int? count) => count is null ? new(true, 0, true) : new(true, count.Value, false);

    public override string ToString() => IsCell ? (Unread ? "?" : Value.ToString(System.Globalization.CultureInfo.InvariantCulture)) : VesselWords.FormatSupport(Value);
}

/// <summary>Port traces of one run: <c>Rows[tick][machine][lane]</c>, plus everything
/// refused along the way (edits and the world's own refusals) as data.</summary>
public sealed record VesselRecording(
    IReadOnlyList<IReadOnlyList<IReadOnlyList<VesselLaneValue>>> Rows,
    IReadOnlyList<string> Refusals,
    IReadOnlyList<VesselMachine> Machines)
{
    public bool EditsRefused { get; init; }
}

/// <summary>A non-publishing observation overlay for one machine: reads the specified
/// references during recording without mutating <see cref="VesselMachine.Port"/>, so
/// coupled peers' sockets and proxies remain undisturbed.</summary>
public sealed record VesselWatch(int Machine, IReadOnlyList<VesselRef> Lanes)
{
    public static bool TryParse(int machine, string spec, out VesselWatch? watch, out string? refusal)
    {
        watch = null;
        refusal = null;
        var lanes = new List<VesselRef>();
        foreach (var tok in (spec ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!VesselText.TryParsePortItem(tok, out var r, out refusal))
                return false;
            lanes.Add(r);
        }
        watch = new VesselWatch(machine, lanes);
        return true;
    }
}

/// <summary>Runs copies of machines and records their published lanes (or non-publishing
/// <see cref="VesselWatch"/> overlays). Never mutates its input and never throws on a
/// refused edit.</summary>
public static class VesselRecorder
{
    public static VesselRecording Record(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        IReadOnlyList<VesselWatch>? watches = null)
    {
        var copy = machines.Select(m => m.Clone()).ToList();
        var refusals = new List<string>();
        var editRefused = false;
        var all = edits ?? [];

        var watchMap = new Dictionary<int, IReadOnlyList<VesselRef>>();
        if (watches is not null)
        {
            foreach (var w in watches)
            {
                if (w.Machine < 0 || w.Machine >= copy.Count)
                {
                    refusals.Add($"watch names machine {w.Machine}, which does not exist");
                    editRefused = true;
                    continue;
                }
                watchMap[w.Machine] = w.Lanes;
            }
        }

        foreach (var te in all)
        {
            if (te.AtTick < 0 || te.AtTick > ticks)
            {
                refusals.Add($"M{te.MachineIndex} edit '{te.Edit}' @{te.AtTick}: tick outside [0, {ticks}]");
                editRefused = true;
            }
        }

        bool Edit(VesselTimedEdit te)
        {
            if (te.MachineIndex < 0 || te.MachineIndex >= copy.Count)
            {
                refusals.Add($"edit '{te.Edit}' names machine {te.MachineIndex}, which does not exist");
                return false;
            }
            if (VesselEdits.TryApply(copy[te.MachineIndex], te.Edit, out var why))
                return true;
            refusals.Add($"M{te.MachineIndex} edit '{te.Edit}' @{te.AtTick}: {why}");
            return false;
        }

        foreach (var te in all.Where(e => e.AtTick == 0))
            editRefused |= !Edit(te);

        var world = new VesselWorld(copy);
        refusals.AddRange(world.Refused.Select(r => "world: " + r));
        world.Init();

        IReadOnlyList<VesselLaneValue> SnapMachine(int mi)
        {
            var m = copy[mi];
            var lanes = watchMap.TryGetValue(mi, out var ov) ? ov : m.Port;
            var vals = new List<VesselLaneValue>(lanes.Count);
            foreach (var r in lanes)
            {
                if (r.Kind == VesselRefKind.Cell)
                {
                    vals.Add(r.Index >= 0 && r.Index < m.Cap.Count
                        ? VesselLaneValue.Count(m.Count(r.Index))
                        : VesselLaneValue.Count(null));
                }
                else
                {
                    var inRange = r.Kind switch
                    {
                        VesselRefKind.Landmark => r.Index >= 0 && r.Index < m.Marks.Count,
                        VesselRefKind.Goal => r.Index >= 0 && r.Index < m.Goals.Count,
                        VesselRefKind.Socket => r.Index >= 0 && r.Index < m.Sockets.Count,
                        _ => false
                    };
                    vals.Add(VesselLaneValue.Word(inRange ? m.Word(r, m.State!) : VesselWords.AllMask));
                }
            }
            return vals;
        }

        IReadOnlyList<IReadOnlyList<VesselLaneValue>> Snap() =>
            Enumerable.Range(0, copy.Count).Select(SnapMachine).ToList();

        var rows = new List<IReadOnlyList<IReadOnlyList<VesselLaneValue>>> { Snap() };
        for (var t = 1; t <= ticks; t++)
        {
            foreach (var te in all.Where(e => e.AtTick == t))
                editRefused |= !Edit(te);
            world.Tick();
            rows.Add(Snap());
        }
        return new VesselRecording(rows, refusals, copy) { EditsRefused = editRefused };
    }
}

public enum VesselVerdict
{
    /// <summary>Every published lane agrees at every tick.</summary>
    Identical,

    /// <summary>Wherever they differ, one side's support is strictly sharper than,
    /// and contained in, the other's, always the same side.</summary>
    Refines,

    /// <summary>At some tick a lane's values contradict: disjoint supports, or
    /// different settled counts.</summary>
    Diverges,

    /// <summary>Port shapes differ, supports overlap without nesting, sharpening runs
    /// both ways, or the shared probe could not be applied.</summary>
    Incomparable
}

public enum VesselSide
{
    None,
    Left,
    Right
}

/// <summary>A shared probe: the horizon, timed edits, and optional non-publishing
/// <see cref="VesselWatch"/> overlays applied identically to both sides.</summary>
public sealed record VesselProbe(
    int? Ticks = null,
    IReadOnlyList<VesselTimedEdit>? Edits = null,
    IReadOnlyList<VesselWatch>? Watches = null);

/// <summary>The result of a pairwise comparison read. For <see cref="VesselVerdict.Refines"/>,
/// <see cref="Sharper"/> names the side that refines the other, and the location is
/// the first tick where it is sharper. For <see cref="VesselVerdict.Diverges"/> and
/// shape or nesting failures, the location is the earliest witness.</summary>
public sealed record VesselComparison(
    VesselVerdict Verdict,
    VesselSide Sharper,
    int? Tick,
    int? Machine,
    int? Lane,
    string? Left,
    string? Right,
    string Reason);

/// <summary>Pairwise comparison read (composition guide §3.6): two programs under one
/// probe. Equal traces are contextual evidence under this probe and horizon, not
/// substitutability under every input; a capped run says "not split within budget",
/// never "identical in general".</summary>
public static class VesselCompare
{
    private enum Relation
    {
        Equal,
        LeftSharper,
        RightSharper,
        Overlap,
        Contradict
    }

    private static Relation Relate(VesselLaneValue a, VesselLaneValue b)
    {
        if (a.IsCell)
        {
            if (a.Unread && b.Unread) return Relation.Equal;
            if (a.Unread) return Relation.RightSharper;
            if (b.Unread) return Relation.LeftSharper;
            return a.Value == b.Value ? Relation.Equal : Relation.Contradict;
        }
        if (a.Value == b.Value) return Relation.Equal;
        if ((a.Value & b.Value) == 0) return Relation.Contradict;
        if ((a.Value & ~b.Value) == 0) return Relation.LeftSharper;
        if ((b.Value & ~a.Value) == 0) return Relation.RightSharper;
        return Relation.Overlap;
    }

    public static VesselComparison Compare(VesselProgram left, VesselProgram right, VesselProbe? probe = null) =>
        Compare(left.Machines, right.Machines, probe?.Ticks ?? (left.Ticks > right.Ticks ? left.Ticks : right.Ticks), probe?.Edits, probe?.Watches);

    public static VesselComparison Compare(
        IReadOnlyList<VesselMachine> left,
        IReadOnlyList<VesselMachine> right,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? sharedEdits = null,
        IReadOnlyList<VesselWatch>? watches = null)
    {
        var a = VesselRecorder.Record(left, ticks, sharedEdits, watches);
        var b = VesselRecorder.Record(right, ticks, sharedEdits, watches);
        return Compare(a, b);
    }

    public static VesselComparison Compare(VesselRecording a, VesselRecording b)
    {
        if (a.EditsRefused || b.EditsRefused)
        {
            var why = string.Join("; ", a.Refusals.Concat(b.Refusals).Where(r => !r.StartsWith("world:", StringComparison.Ordinal)));
            return new(VesselVerdict.Incomparable, VesselSide.None, null, null, null, null, null, "the shared probe was refused: " + why);
        }

        VesselComparison? firstShape = null;
        if (a.Rows.Count != b.Rows.Count)
            firstShape = new(VesselVerdict.Incomparable, VesselSide.None, null, null, null, null, null,
                $"recording horizons differ ({a.Rows.Count} vs {b.Rows.Count} samples)");

        VesselComparison? firstOverlap = null;
        VesselComparison? firstLeft = null;
        VesselComparison? firstRight = null;
        var ticks = a.Rows.Count < b.Rows.Count ? a.Rows.Count : b.Rows.Count;
        for (var t = 0; t < ticks; t++)
        {
            var ra = a.Rows[t];
            var rb = b.Rows[t];
            if (ra.Count != rb.Count)
                firstShape ??= new(VesselVerdict.Incomparable, VesselSide.None, t, null, null, null, null,
                    $"machine counts differ ({ra.Count} vs {rb.Count})");
            var mCount = ra.Count < rb.Count ? ra.Count : rb.Count;
            for (var mi = 0; mi < mCount; mi++)
            {
                if (ra[mi].Count != rb[mi].Count)
                    firstShape ??= new(VesselVerdict.Incomparable, VesselSide.None, t, mi, null, null, null,
                        $"M{mi} port arity differs at t{t} ({ra[mi].Count} vs {rb[mi].Count})");
                var lCount = ra[mi].Count < rb[mi].Count ? ra[mi].Count : rb[mi].Count;
                for (var l = 0; l < lCount; l++)
                {
                    var x = ra[mi][l];
                    var y = rb[mi][l];
                    if (x.IsCell != y.IsCell)
                    {
                        firstShape ??= new(VesselVerdict.Incomparable, VesselSide.None, t, mi, l, null, null,
                            $"M{mi} lane {l} at t{t} is a {(x.IsCell ? "cell" : "word")} lane on the left and a {(y.IsCell ? "cell" : "word")} lane on the right");
                        continue;
                    }
                    VesselComparison At(VesselVerdict v, VesselSide s, string reason) =>
                        new(v, s, t, mi, l, x.ToString(), y.ToString(), reason);
                    switch (Relate(x, y))
                    {
                        case Relation.Contradict:
                            return At(VesselVerdict.Diverges, VesselSide.None, $"t{t} M{mi} lane {l}: {x} vs {y}");
                        case Relation.Overlap:
                            firstOverlap ??= At(VesselVerdict.Incomparable, VesselSide.None, $"t{t} M{mi} lane {l}: supports {x} and {y} overlap without nesting");
                            break;
                        case Relation.LeftSharper:
                            firstLeft ??= At(VesselVerdict.Refines, VesselSide.Left, $"left is sharper from t{t} M{mi} lane {l}: {x} within {y}");
                            break;
                        case Relation.RightSharper:
                            firstRight ??= At(VesselVerdict.Refines, VesselSide.Right, $"right is sharper from t{t} M{mi} lane {l}: {y} within {x}");
                            break;
                    }
                }
            }
        }

        if (firstShape is not null)
            return firstShape;
        if (firstOverlap is not null)
            return firstOverlap;
        if (firstLeft is not null && firstRight is not null)
        {
            var first = (firstLeft.Tick ?? 0) <= (firstRight.Tick ?? 0) ? firstLeft : firstRight;
            return first with { Verdict = VesselVerdict.Incomparable, Sharper = VesselSide.None, Reason = "each side is sharper somewhere: " + firstLeft.Reason + "; " + firstRight.Reason };
        }
        if (firstLeft is not null)
            return firstLeft;
        if (firstRight is not null)
            return firstRight;
        return new(VesselVerdict.Identical, VesselSide.None, null, null, null, null, null,
            $"every lane agrees for {ticks} samples (contextual: this probe and horizon only)");
    }
}
