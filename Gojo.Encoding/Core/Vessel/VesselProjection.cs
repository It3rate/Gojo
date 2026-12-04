namespace Gojo.Encoding.Core.Vessel;

/// <summary>One observable lane of a world: a reference read on one machine (with optional V4 local <paramref name="Kind"/>).</summary>
public readonly record struct VesselLaneRef(int Machine, VesselRef Ref, int? Kind = null)
{
    public override string ToString() => Kind is int k ? $"M{Machine}.{Ref}#{k}" : $"M{Machine}.{Ref}";
}

/// <summary>One concrete pipe whose accepted flow and cumulative total are sampled directly
/// alongside projected lanes so repeated equal-valued crossings are never merged away.</summary>
public readonly record struct VesselPassageAddress(int Machine, int Pipe)
{
    public override string ToString() => $"M{Machine}.P{Pipe}";
}

/// <summary>Accepted flow on a passage during one tick and its signed running total.</summary>
public readonly record struct VesselPassageSample(int Flow, int Total)
{
    public override string ToString() => $"f={Flow},t={Total}";
}

/// <summary>Structural metadata for a projected lane, captured directly from the compiled
/// machine so phase checkers can validate odometer anchors without inspecting English labels.</summary>
public readonly record struct VesselLaneMeta(
    bool IsCell,
    VesselMarkKind? MarkKind,
    char? AtomKind,
    int? MarkAtomIndex);

/// <summary>Structured reason why a projected recording could not run.</summary>
public enum VesselTraceRefusalKind
{
    None,
    AbsentRole,
    EditRefused,
    StitchRefused,
    OutOfHorizon
}

/// <summary>An ordered selection of lanes plus optional passage addresses. Two realizations
/// with different interiors are compared through projections of equal arity and matching lane
/// kinds whose positions stand for the same role; the alignment is chosen by the author.</summary>
public sealed record VesselProjection(
    IReadOnlyList<VesselLaneRef> Lanes,
    IReadOnlyList<VesselPassageAddress>? Passages = null);

/// <summary>One projected value. <paramref name="Open"/> marks a lane that reads an
/// unbound formal slot (<c>K ?</c> or <c>C ?</c>): structurally open, which is a
/// different fact from a bound lane reading <c>?</c> or a settled zero.</summary>
public readonly record struct VesselProjectedValue(VesselLaneValue Value, bool Open)
{
    public string Key => Open ? "open" : Value.ToString();

    /// <summary>Typed grouping key that keeps cell values, word values, open proxies,
    /// open sockets, unread cells, and unread words strictly distinct.</summary>
    public string TypedKey => Open
        ? (Value.IsCell ? "open:C?" : "open:K?")
        : Value.IsCell
            ? (Value.Unread ? "cell:unread" : $"cell:{Value.Value}")
            : $"word:{Value}";

    public override string ToString() => Key;
}

/// <summary>A run read through a projection, never through publication: rows are
/// <c>[tick][lane]</c>. <paramref name="Jumped"/> marks, per tick and lane, that the
/// lane's machine passed a mark between samples. <paramref name="PassageSamples"/> records
/// accepted flow and running total for each declared passage per tick.
/// <paramref name="OpenSlotNotes"/> holds skips structurally caused by pipes touching an
/// unbound formal proxy (<c>C ?</c>); <paramref name="WorldRefusals"/> holds genuine runtime
/// refusals (such as a second taker or dangling proxy). <paramref name="Revision"/>
/// fingerprints the program text, projection, and probe edits; it holds no names.</summary>
public sealed record VesselProjectedTrace(
    VesselProjection Projection,
    IReadOnlyList<VesselLaneMeta> LaneMeta,
    IReadOnlyList<IReadOnlyList<VesselProjectedValue>> Rows,
    IReadOnlyList<IReadOnlyList<bool>> Jumped,
    IReadOnlyList<IReadOnlyList<VesselPassageSample>> PassageSamples,
    IReadOnlyList<string> OpenSlotNotes,
    IReadOnlyList<string> WorldRefusals,
    VesselTraceRefusalKind RefusalKind,
    string? Refusal,
    uint Revision,
    uint WorldRevision = 0)
{
    public bool QuantumWorkCapped { get; init; }
}

/// <summary>A de-stuttered step: consecutive samples whose projected values did not
/// change, unless a mark was passed between them or a selected passage carried nonzero
/// accepted flow (jumps and crossings are never merged away).</summary>
public sealed record VesselProjectedStep(
    IReadOnlyList<VesselProjectedValue> Values,
    IReadOnlyList<VesselPassageSample> Passages,
    int FirstTick,
    int LastTick,
    bool HadJump);

/// <summary>Role-aligned, non-publishing projection (Stage 0). Recording reads lanes
/// directly from each machine's live state, the way a <see cref="VesselWatch"/> overlay
/// does, so ports, sockets and peer timing are untouched.</summary>
public static class VesselProject
{
    public static VesselProjectedTrace Record(
        IReadOnlyList<VesselMachine> machines,
        VesselProjection projection,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null)
    {
        var all = edits ?? [];
        var revision = Revision(machines, projection, ticks, all);
        var worldRevision = WorldRevisionOf(machines, ticks, all);
        VesselProjectedTrace Refused(VesselTraceRefusalKind kind, string why) =>
            new(projection, [], [], [], [], [], [], kind, why, revision, worldRevision);

        var copy = machines.Select(m => m.Clone()).ToList();
        foreach (var te in all)
        {
            if (te.AtTick < 0 || te.AtTick > ticks)
                return Refused(VesselTraceRefusalKind.OutOfHorizon, $"M{te.MachineIndex} edit '{te.Edit}' @{te.AtTick}: tick outside [0, {ticks}]");
            if (te.MachineIndex < 0 || te.MachineIndex >= copy.Count)
                return Refused(VesselTraceRefusalKind.EditRefused, $"edit '{te.Edit}' names machine {te.MachineIndex}, which does not exist");
        }

        string? Apply(int tick)
        {
            foreach (var te in all.Where(e => e.AtTick == tick))
            {
                if (!VesselEdits.TryApply(copy[te.MachineIndex], te.Edit, out var why, out _, scope: copy, machineIndex: te.MachineIndex))
                    return $"M{te.MachineIndex} edit '{te.Edit}' @{tick}: {why}";
            }
            return null;
        }

        if (Apply(0) is { } r0)
            return Refused(VesselTraceRefusalKind.EditRefused, r0);

        foreach (var lane in projection.Lanes)
        {
            if (LaneProblem(copy, lane) is { } why)
                return Refused(VesselTraceRefusalKind.AbsentRole, why);
        }
        var passages = projection.Passages ?? [];
        foreach (var passage in passages)
        {
            if (PassageProblem(copy, passage) is { } why)
                return Refused(VesselTraceRefusalKind.AbsentRole, why);
        }

        var laneMeta = projection.Lanes.Select(l => MetaOf(copy[l.Machine], l.Ref)).ToList();

        var world = new VesselWorld(copy);
        var openSlotNotes = new List<string>();
        var worldRefusals = new List<string>();
        void HarvestStructuralRefusals()
        {
            foreach (var sr in world.StructuralRefusals)
            {
                var msg = $"V4 structural refusal: {sr.Kind}";
                if (!worldRefusals.Contains(msg))
                    worldRefusals.Add(msg);
            }
        }
        ClassifyRefusals(copy, world.Refused, openSlotNotes, worldRefusals);
        HarvestStructuralRefusals();
        world.Init();

        var rows = new List<IReadOnlyList<VesselProjectedValue>>();
        var jumped = new List<IReadOnlyList<bool>>();
        var passageRows = new List<IReadOnlyList<VesselPassageSample>>();
        var prevJumps = copy.Select(m => m.Jumps).ToArray();

        void Snap()
        {
            var row = new List<VesselProjectedValue>(projection.Lanes.Count);
            var jr = new List<bool>(projection.Lanes.Count);
            foreach (var lane in projection.Lanes)
            {
                row.Add(Read(copy[lane.Machine], lane));
                jr.Add(copy[lane.Machine].Jumps != prevJumps[lane.Machine]);
            }
            var pr = new List<VesselPassageSample>(passages.Count);
            foreach (var p in passages)
            {
                var st = copy[p.Machine].State!;
                pr.Add(new VesselPassageSample(st.F[p.Pipe], st.T[p.Pipe]));
            }
            for (var mi = 0; mi < copy.Count; mi++)
                prevJumps[mi] = copy[mi].Jumps;
            rows.Add(row);
            jumped.Add(jr);
            passageRows.Add(pr);
        }

        var quantumWorkCapped = false;
        Snap();
        for (var t = 1; t <= ticks; t++)
        {
            if (Apply(t) is { } rt)
                return Refused(VesselTraceRefusalKind.EditRefused, rt);
            HarvestStructuralRefusals();
            world.Tick();
            if (world.LastTick?.QuantumWorkCapped == true)
                quantumWorkCapped = true;
            ClassifyRefusals(copy, world.Refused, openSlotNotes, worldRefusals);
            HarvestStructuralRefusals();
            Snap();
        }
        if (quantumWorkCapped && !worldRefusals.Contains("quantum work cap reached"))
            worldRefusals.Add("quantum work cap reached");
        return new VesselProjectedTrace(
            projection, laneMeta, rows, jumped, passageRows,
            openSlotNotes, worldRefusals, VesselTraceRefusalKind.None, null, revision, worldRevision)
        {
            QuantumWorkCapped = quantumWorkCapped
        };
    }

    /// <summary>Structurally separates pipes touching an unbound formal proxy (<c>C ?</c>)
    /// from genuine runtime refusals (such as a contested second taker or dangling proxy),
    /// using the machine's proxy table and pipe endpoints rather than English message wording.</summary>
    private static void ClassifyRefusals(
        IReadOnlyList<VesselMachine> machines,
        IReadOnlyList<string> rawRefused,
        List<string> openSlotNotes,
        List<string> worldRefusals)
    {
        var formalPipePrefixes = new HashSet<string>(StringComparer.Ordinal);
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                var touchesFormal = (m.Proxy.TryGetValue(p.A, out var ea) && ea.Formal)
                                    || (m.Proxy.TryGetValue(p.B, out var eb) && eb.Formal);
                if (touchesFormal)
                    formalPipePrefixes.Add($"M{mi} pipe {k}:");
            }
        }
        foreach (var entry in rawRefused)
        {
            var colon = entry.IndexOf(':');
            var prefix = colon > 0 ? entry[..(colon + 1)] : string.Empty;
            var target = formalPipePrefixes.Contains(prefix) ? openSlotNotes : worldRefusals;
            if (!target.Contains(entry))
                target.Add(entry);
        }
    }

    private static string? LaneProblem(IReadOnlyList<VesselMachine> machines, VesselLaneRef lane)
    {
        if (lane.Machine < 0 || lane.Machine >= machines.Count)
            return $"projection names {lane}, but machine {lane.Machine} does not exist";
        var m = machines[lane.Machine];
        var limit = lane.Ref.Kind switch
        {
            VesselRefKind.Landmark => m.Marks.Count,
            VesselRefKind.Goal => m.Goals.Count,
            VesselRefKind.Socket => m.Sockets.Count,
            _ => m.Cap.Count
        };
        if (lane.Ref.Index < 0 || lane.Ref.Index >= limit)
            return $"projection names {lane}, which does not exist";
        if (lane.Kind is int k)
        {
            if (lane.Ref.Kind != VesselRefKind.Cell)
                return $"projection names kind #{k} on non-cell lane {lane}";
            if (k < 0 || k >= m.KindCount)
                return $"projection names kind #{k} outside M{lane.Machine} KindCount={m.KindCount}";
        }
        return null;
    }

    private static string? PassageProblem(IReadOnlyList<VesselMachine> machines, VesselPassageAddress passage)
    {
        if (passage.Machine < 0 || passage.Machine >= machines.Count)
            return $"projection names passage {passage}, but machine {passage.Machine} does not exist";
        var m = machines[passage.Machine];
        return passage.Pipe >= 0 && passage.Pipe < m.Pipes.Count
            ? null
            : $"projection names passage {passage}, which does not exist";
    }

    private static VesselLaneMeta MetaOf(VesselMachine m, VesselRef r)
    {
        if (r.Kind == VesselRefKind.Cell)
            return new VesselLaneMeta(true, null, null, null);
        if (r.Kind == VesselRefKind.Landmark)
        {
            var mk = m.Marks[r.Index];
            if (mk.Kind == VesselMarkKind.Read && mk.Atom is { Length: > 1 } && int.TryParse(mk.Atom[1..], out var idx))
                return new VesselLaneMeta(false, mk.Kind, mk.Atom[0], idx);
            return new VesselLaneMeta(false, mk.Kind, null, mk.PathCell);
        }
        return new VesselLaneMeta(false, null, null, null);
    }

    private static VesselProjectedValue Read(VesselMachine m, VesselLaneRef lane)
    {
        var r = lane.Ref;
        if (r.Kind == VesselRefKind.Cell)
        {
            var open = m.Proxy.TryGetValue(r.Index, out var ep) && ep.Formal;
            var cnt = lane.Kind is int k && m.World is not null
                ? m.World.CountKind(lane.Machine, r.Index, k)
                : m.Count(r.Index);
            return new VesselProjectedValue(VesselLaneValue.Count(cnt), open);
        }
        var formalSocket = r.Kind == VesselRefKind.Socket && m.Sockets[r.Index].Formal;
        return new VesselProjectedValue(VesselLaneValue.Word(m.Word(r, m.State!)), formalSocket);
    }

    /// <summary>Projection-independent FNV-1a over the written program, horizon, and probe edits.
    /// Two separate VIEW projections over the exact same run share this fingerprint.</summary>
    public static uint WorldRevisionOf(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit> edits)
    {
        var text = VesselText.Write(machines, ticks)
            + string.Concat(edits.Select(e => $"\n{e.MachineIndex}@{e.AtTick}:{e.Edit}"));
        var h = 2166136261u;
        foreach (var ch in text)
        {
            h ^= ch;
            h *= 16777619u;
        }
        return h;
    }

    /// <summary>FNV-1a over the written program, projected lanes/passages, and probe edits:
    /// a revision fingerprint for scoping evidence. Names never enter it.</summary>
    public static uint Revision(
        IReadOnlyList<VesselMachine> machines,
        VesselProjection projection,
        int ticks,
        IReadOnlyList<VesselTimedEdit> edits)
    {
        var lanes = string.Join(",", projection.Lanes.Select(l => l.Kind is int k ? $"{l.Machine}.{l.Ref}#{k}" : $"{l.Machine}.{l.Ref}"));
        var passages = projection.Passages is { Count: > 0 }
            ? "|" + string.Join(",", projection.Passages.Select(p => $"{p.Machine}.P{p.Pipe}"))
            : string.Empty;
        var text = VesselText.Write(machines, ticks)
            + "\n#" + lanes + passages
            + string.Concat(edits.Select(e => $"\n{e.MachineIndex}@{e.AtTick}:{e.Edit}"));
        var h = 2166136261u;
        foreach (var ch in text)
        {
            h ^= ch;
            h *= 16777619u;
        }
        return h;
    }

    /// <summary>Collapses unchanged consecutive observations. A sample where a mark was
    /// passed between samples OR where any selected passage carried nonzero accepted flow
    /// starts its own step, so jumps and repeated crossings are never merged away.</summary>
    public static IReadOnlyList<VesselProjectedStep> Collapse(VesselProjectedTrace trace)
    {
        var steps = new List<VesselProjectedStep>();
        for (var t = 0; t < trace.Rows.Count; t++)
        {
            var row = trace.Rows[t];
            var pRow = t < trace.PassageSamples.Count ? trace.PassageSamples[t] : [];
            var jump = trace.Jumped[t].Any(j => j);
            var hasFlow = pRow.Any(p => p.Flow != 0);
            if (steps.Count > 0 && !jump && !hasFlow && Same(steps[^1].Values, row) && SamePassages(steps[^1].Passages, pRow))
            {
                steps[^1] = steps[^1] with { LastTick = t };
                continue;
            }
            steps.Add(new VesselProjectedStep(row, pRow, t, t, jump));
        }
        return steps;
    }

    private static bool Same(IReadOnlyList<VesselProjectedValue> a, IReadOnlyList<VesselProjectedValue> b)
    {
        if (a.Count != b.Count)
            return false;
        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
                return false;
        }
        return true;
    }

    private static bool SamePassages(IReadOnlyList<VesselPassageSample> a, IReadOnlyList<VesselPassageSample> b)
    {
        if (a.Count != b.Count)
            return false;
        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
                return false;
        }
        return true;
    }

    /// <summary>Compares two projected runs. With <paramref name="timing"/> the samples
    /// are aligned tick by tick; without it the de-stuttered steps are aligned without
    /// padding, preserving jumps and selected passage crossings. A refused run, a hard
    /// world refusal, or differing arity/lane-kind/passage-arity is
    /// <see cref="VesselVerdict.Incomparable"/>; an open lane facing a bound lane diverges.</summary>
    public static VesselComparison Compare(VesselProjectedTrace left, VesselProjectedTrace right, bool timing)
    {
        static VesselComparison Inc(string why) => new(VesselVerdict.Incomparable, VesselSide.None, null, null, null, null, null, why);
        if (left.Refusal is not null || right.Refusal is not null)
            return Inc("a run was refused: " + (left.Refusal ?? right.Refusal));
        if (left.WorldRefusals.Count > 0 || right.WorldRefusals.Count > 0)
            return Inc("the world refused part of a run: " + string.Join("; ", left.WorldRefusals.Concat(right.WorldRefusals)));
        if (left.Projection.Lanes.Count != right.Projection.Lanes.Count)
            return Inc($"projection arities differ ({left.Projection.Lanes.Count} vs {right.Projection.Lanes.Count})");
        for (var l = 0; l < left.LaneMeta.Count && l < right.LaneMeta.Count; l++)
        {
            if (left.LaneMeta[l].IsCell != right.LaneMeta[l].IsCell)
                return Inc($"lane {l} kinds differ (cell vs word)");
        }
        var lp = left.Projection.Passages?.Count ?? 0;
        var rp = right.Projection.Passages?.Count ?? 0;
        if (lp != rp)
            return Inc($"passage counts differ ({lp} vs {rp})");

        if (timing)
        {
            if (left.Rows.Count != right.Rows.Count)
                return Inc($"recording horizons differ ({left.Rows.Count} vs {right.Rows.Count} samples)");
            for (var t = 0; t < left.Rows.Count; t++)
            {
                for (var l = 0; l < left.Rows[t].Count; l++)
                {
                    if (left.Rows[t][l].Open != right.Rows[t][l].Open)
                        return new(VesselVerdict.Diverges, VesselSide.None, t, 0, l, left.Rows[t][l].TypedKey, right.Rows[t][l].TypedKey,
                            $"tick {t} lane {l}: {left.Rows[t][l].TypedKey} vs {right.Rows[t][l].TypedKey} (open slot against bound lane)");
                }
                if (lp > 0 && !SamePassages(left.PassageSamples[t], right.PassageSamples[t]))
                    return new(VesselVerdict.Diverges, VesselSide.None, t, 0, 0,
                        string.Join(";", left.PassageSamples[t]), string.Join(";", right.PassageSamples[t]),
                        $"tick {t}: passage evidence differs");
            }
            return VesselCompare.Compare(Rec(left.Rows), Rec(right.Rows));
        }

        var sa = Collapse(left);
        var sb = Collapse(right);
        if (sa.Count == 0 || sb.Count == 0)
            return Inc("a run has no samples");

        var minSteps = sa.Count < sb.Count ? sa.Count : sb.Count;
        for (var i = 0; i < minSteps; i++)
        {
            for (var l = 0; l < sa[i].Values.Count; l++)
            {
                if (sa[i].Values[l].Open != sb[i].Values[l].Open)
                    return new(VesselVerdict.Diverges, VesselSide.None, i, 0, l, sa[i].Values[l].TypedKey, sb[i].Values[l].TypedKey,
                        $"untimed (de-stuttered steps): step {i} lane {l}: {sa[i].Values[l].TypedKey} vs {sb[i].Values[l].TypedKey} (open slot against bound lane)");
            }
            if (sa[i].HadJump != sb[i].HadJump)
                return new(VesselVerdict.Diverges, VesselSide.None, i, 0, 0,
                    sa[i].HadJump ? "jump" : "continuous", sb[i].HadJump ? "jump" : "continuous",
                    $"untimed (de-stuttered steps): step {i}: jump evidence differs");
            if (lp > 0 && !SamePassages(sa[i].Passages, sb[i].Passages))
                return new(VesselVerdict.Diverges, VesselSide.None, i, 0, 0,
                    string.Join(";", sa[i].Passages), string.Join(";", sb[i].Passages),
                    $"untimed (de-stuttered steps): step {i}: passage evidence differs");
        }
        if (sa.Count != sb.Count)
            return new(VesselVerdict.Diverges, VesselSide.None, minSteps, 0, 0,
                sa.Count > minSteps ? $"step {minSteps}" : "ended",
                sb.Count > minSteps ? $"step {minSteps}" : "ended",
                $"untimed (de-stuttered steps): step counts differ ({sa.Count} vs {sb.Count})");

        var cmp = VesselCompare.Compare(Rec(sa.Select(s => s.Values)), Rec(sb.Select(s => s.Values)));
        return Untimed(cmp);
    }

    private static VesselComparison Untimed(VesselComparison c) =>
        c.Reason.StartsWith("untimed", StringComparison.Ordinal) ? c : c with { Reason = "untimed (de-stuttered steps): " + c.Reason };

    private static VesselRecording Rec(IEnumerable<IReadOnlyList<VesselProjectedValue>> rows) =>
        new([.. rows.Select(r => (IReadOnlyList<IReadOnlyList<VesselLaneValue>>)[r.Select(v => v.Value).ToList()])], [], []);
}
