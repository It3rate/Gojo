namespace Gojo.Encoding.Core.Vessel;

/// <summary>A declared expectation read, written before any run is looked at. It names
/// one projected lane and the support that counts as "conforming" there
/// (<see cref="VesselLaneTest"/>), and a window: the read must conform at every sample from
/// <paramref name="HoldFrom"/> on (an invariant, such as retention), or, when
/// <paramref name="ReachBy"/> is given, it must first conform at or before that tick and then
/// keep conforming (a course with a deadline, such as drainage). An optional
/// <paramref name="Breach"/> lane reports an explicit latched violation when its test reads
/// <see cref="VesselPhaseStatus.Yes"/>. There is no kind enumeration: what an expectation
/// means lives in the VESSEL machine whose lane it reads.</summary>
public sealed record VesselExpectationContract(
    VesselLaneTest Test,
    int HoldFrom = 0,
    int? ReachBy = null,
    VesselLaneTest? Breach = null);

public enum VesselExpectationVerdict
{
    /// <summary>Every sample the window covers conforms (or, for a course, the read reached
    /// conformance in time and held it), with no breach.</summary>
    Conforming,

    /// <summary>A sample inside the window contradicts the expectation or triggers its breach lane.</summary>
    Deviating,

    /// <summary>This run cannot decide: refused, an absent role, an open slot, an unknown
    /// read, or a horizon too short for the window. Never counted as conforming.</summary>
    Unresolved
}

public enum VesselExpectationCause
{
    None,
    Deviated,
    DeadlineMissed,
    Relapsed,
    Breached,
    OpenSlot,
    Unknown,
    AbsentRole,
    Refusal,
    Horizon
}

/// <summary>Scoped expectation evidence. <paramref name="Revision"/> fingerprints program,
/// projection and probe; <paramref name="WorldRevision"/> fingerprints program and probe
/// alone (projection-independent). It speaks for this recorded run only.</summary>
public sealed record VesselExpectationEvidence(
    VesselExpectationVerdict Verdict,
    VesselExpectationCause Cause,
    int? FirstDeviationTick,
    int? FirstConformanceTick,
    VesselPhaseStatus? FinalStatus,
    int Horizon,
    uint Revision,
    uint WorldRevision,
    string Scope);

public enum VesselPassivityVerdict
{
    /// <summary>Non-taking, causally unread, and the body runs tick-for-tick as without it.</summary>
    Passive,

    /// <summary>A pipe of the expectation touches a proxy of an outside cell: it takes or offers material.</summary>
    Taking,

    /// <summary>Some machine outside the expectation reads one of its ports: it drives, not observes.</summary>
    Read,

    /// <summary>Structurally clean, yet the body's own trace differs with it attached.</summary>
    Perturbing,

    /// <summary>The part path does not exist, the body has no observable surface, or the body could not be run.</summary>
    Unresolved
}

/// <summary>Result of the passivity audit, with the first offending machine and slot when
/// structural, and the body-trace comparison when behavioral.</summary>
public sealed record VesselPassivityEvidence(
    VesselPassivityVerdict Verdict,
    int? Machine,
    int? Slot,
    string Detail,
    VesselComparison? BodyComparison);

public enum VesselProvenanceVerdict
{
    /// <summary>Replaying the derivation from an empty machine writes exactly the given machine.</summary>
    Reproduces,

    /// <summary>The derivation replays, but writes a different machine.</summary>
    Differs,

    /// <summary>A derivation step was refused.</summary>
    Refused
}

/// <summary>A non-semantic provenance read: does this build history produce this machine?
/// <see cref="VesselDerivation.Target"/> is carried for people and never read.</summary>
public sealed record VesselProvenance(VesselDerivation Derivation, VesselProvenanceVerdict Verdict, int? RefusedStep, string? Detail);

/// <summary>Stage 2: passive expectation machines. An expectation is an ordinary VESSEL-3
/// observer attached beside a live body; this class only composes, audits and reads it.</summary>
public static class VesselExpectation
{
    // ---- Attach and audit ----------------------------------------------------------

    /// <summary>Attaches an expectation (part 1) to a body (part 0). A binding that would
    /// let the body read the expectation is refused as causal coupling; every other binding
    /// goes through <see cref="VesselOperators.Observe"/>, which refuses any expectation
    /// proxy touched by a pipe. Inputs are never modified.</summary>
    public static VesselAssemblyResult Attach(VesselAssembly body, VesselAssembly expectation, IReadOnlyList<VesselPartBinding> bindings)
    {
        var causal = new List<VesselStitchRefusal>();
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            if (bindings[bi].Part == 0 && bindings[bi].PeerPart == 1)
                causal.Add(new VesselStitchRefusal(bi,
                    $"body M{bindings[bi].Machine} {bindings[bi].Kind} {bindings[bi].Slot} would read the expectation's lane {bindings[bi].PeerLane}: an expectation is never read back"));
        }
        return causal.Count > 0 ? new VesselAssemblyResult(null, causal) : VesselOperators.Observe(body, expectation, bindings);
    }

    /// <summary>Attaches several expectations in turn, each to the growing composite's body
    /// machines (part 0 of every binding addresses the original body's machines).</summary>
    public static VesselAssemblyResult AttachAll(VesselAssembly body, IReadOnlyList<(VesselAssembly Expectation, IReadOnlyList<VesselPartBinding> Bindings)> expectations)
    {
        var current = body;
        foreach (var (e, b) in expectations)
        {
            var r = Attach(current, e, b);
            if (r.Assembly is not { } next)
                return r;
            current = next;
        }
        return new VesselAssemblyResult(current, []);
    }

    /// <summary>Audits the attached part at <paramref name="path"/> in a composite:
    /// (1) no pipe of the part touches a proxy of a cell outside it; (2) no machine outside
    /// the part has a bound socket or proxy reading the part; (3) the rest of the world,
    /// recorded on every owned cell and published word lane (optionally under body
    /// <paramref name="edits"/>), is tick-for-tick identical with the part removed.</summary>
    public static VesselPassivityEvidence CheckPassivity(
        VesselAssembly assembly,
        IReadOnlyList<int> path,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null)
    {
        if (VesselOperators.Range(assembly, path) is not { } r)
            return new(VesselPassivityVerdict.Unresolved, null, null, "no part at that path", null);
        bool Inside(int mi) => mi >= r.Start && mi < r.Start + r.Count;
        var ms = assembly.Machines;

        for (var mi = r.Start; mi < r.Start + r.Count; mi++)
        {
            foreach (var (cell, ep) in ms[mi].Proxy)
            {
                if (ep.Formal || Inside(ep.Peer))
                    continue;
                if (ms[mi].Pipes.Any(p => p.A == cell || p.B == cell))
                    return new(VesselPassivityVerdict.Taking, mi, cell,
                        $"M{mi} proxy cell {cell} reads M{ep.Peer} and is touched by a pipe", null);
            }
        }
        for (var mi = 0; mi < ms.Count; mi++)
        {
            if (Inside(mi))
                continue;
            for (var j = 0; j < ms[mi].Sockets.Count; j++)
            {
                if (!ms[mi].Sockets[j].Formal && Inside(ms[mi].Sockets[j].Peer))
                    return new(VesselPassivityVerdict.Read, mi, j, $"M{mi} socket K{j} reads the attached part (M{ms[mi].Sockets[j].Peer})", null);
            }
            foreach (var (cell, ep) in ms[mi].Proxy)
            {
                if (!ep.Formal && Inside(ep.Peer))
                    return new(VesselPassivityVerdict.Read, mi, cell, $"M{mi} proxy cell {cell} reads the attached part (M{ep.Peer})", null);
            }
        }

        // Body alone: remove the part, shift later peers back by its size.
        var body = new List<VesselMachine>();
        var map = new Dictionary<int, int>();
        for (var mi = 0; mi < ms.Count; mi++)
        {
            if (Inside(mi))
                continue;
            map[mi] = body.Count;
            var m = ms[mi].Clone();
            foreach (var cell in m.Proxy.Keys.ToList())
            {
                var ep = m.Proxy[cell];
                if (!ep.Formal && ep.Peer >= r.Start + r.Count)
                    m.Proxy[cell] = new VesselEndpoint(ep.Peer - r.Count, ep.Lane);
            }
            for (var j = 0; j < m.Sockets.Count; j++)
            {
                var ep = m.Sockets[j];
                if (!ep.Formal && ep.Peer >= r.Start + r.Count)
                    m.Sockets[j] = new VesselEndpoint(ep.Peer - r.Count, ep.Lane);
            }
            body.Add(m);
        }

        var full = new List<VesselLaneRef>();
        var alone = new List<VesselLaneRef>();
        foreach (var (mi, bi) in map)
        {
            var m = ms[mi];
            for (var c = 0; c < m.Cap.Count; c++)
            {
                if (m.Cap[c] is null || m.Proxy.ContainsKey(c))
                    continue;
                full.Add(new VesselLaneRef(mi, new VesselRef(VesselRefKind.Cell, c)));
                alone.Add(new VesselLaneRef(bi, new VesselRef(VesselRefKind.Cell, c)));
            }
            foreach (var lane in m.Port.Where(l => l.Kind != VesselRefKind.Cell))
            {
                full.Add(new VesselLaneRef(mi, lane));
                alone.Add(new VesselLaneRef(bi, lane));
            }
        }
        if (full.Count == 0)
            return new(VesselPassivityVerdict.Unresolved, null, null, "body has no observable owned cells or published word lanes", null);

        List<VesselTimedEdit>? bodyEdits = null;
        if (edits is { Count: > 0 })
        {
            bodyEdits = new List<VesselTimedEdit>(edits.Count);
            foreach (var e in edits)
            {
                if (!map.TryGetValue(e.MachineIndex, out var mapped))
                    return new(VesselPassivityVerdict.Unresolved, e.MachineIndex, null,
                        $"edit targets M{e.MachineIndex}, which is outside the audited body", null);
                bodyEdits.Add(e with { MachineIndex = mapped });
            }
        }

        var withPart = VesselProject.Record(ms, new VesselProjection(full), ticks, edits);
        var withoutPart = VesselProject.Record(body, new VesselProjection(alone), ticks, bodyEdits);
        if (withPart.Refusal is not null || withoutPart.Refusal is not null)
            return new(VesselPassivityVerdict.Unresolved, null, null, "the body could not be recorded: " + (withPart.Refusal ?? withoutPart.Refusal), null);
        var cmp = VesselProject.Compare(withPart, withoutPart, timing: true);
        return cmp.Verdict == VesselVerdict.Identical
            ? new(VesselPassivityVerdict.Passive, null, null, "non-taking, causally unread, body trace identical", cmp)
            : new(VesselPassivityVerdict.Perturbing, null, null, "body trace differs with the part attached: " + cmp.Reason, cmp);
    }

    // ---- Evaluate ---------------------------------------------------------------------

    /// <summary>Records <paramref name="assembly"/> through <paramref name="projection"/> and
    /// reads the contract.</summary>
    public static VesselExpectationEvidence Evaluate(
        VesselExpectationContract contract,
        VesselAssembly assembly,
        VesselProjection projection,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null) =>
        Evaluate(contract, VesselOperators.View(assembly, projection, ticks, edits));

    public static VesselExpectationEvidence Evaluate(VesselExpectationContract contract, VesselProjectedTrace trace)
    {
        var horizon = trace.Rows.Count == 0 ? 0 : trace.Rows.Count - 1;
        var scope = $"revision {trace.Revision:x8}, lane {contract.Test.Lane}, horizon {horizon}" +
                    (contract.ReachBy is { } d ? $", reach by t{d}" : $", hold from t{contract.HoldFrom}") +
                    (contract.Breach is { } bSpec ? $", breach lane {bSpec.Lane}" : "") +
                    ": this recorded run only";
        VesselExpectationEvidence E(VesselExpectationVerdict v, VesselExpectationCause c, int? dev, int? conf, VesselPhaseStatus? fin) =>
            new(v, c, dev, conf, fin, horizon, trace.Revision, trace.WorldRevision, scope);

        if (trace.Refusal is not null)
            return E(VesselExpectationVerdict.Unresolved,
                trace.RefusalKind == VesselTraceRefusalKind.AbsentRole ? VesselExpectationCause.AbsentRole : VesselExpectationCause.Refusal,
                null, null, null);
        var lane = contract.Test.Lane;
        if (lane < 0 || lane >= trace.Projection.Lanes.Count)
            return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.AbsentRole, null, null, null);
        if (contract.Breach is { } br && (br.Lane < 0 || br.Lane >= trace.Projection.Lanes.Count))
            return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.AbsentRole, null, null, null);
        if (trace.WorldRefusals.Count > 0)
            return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.Refusal, null, null, null);

        VesselPhaseStatus At(int t) => VesselPhase.Status(trace.Rows[t][lane], contract.Test);
        VesselPhaseStatus? BreachAt(int t) => contract.Breach is { } b ? VesselPhase.Status(trace.Rows[t][b.Lane], b) : null;
        var final = trace.Rows.Count == 0 ? (VesselPhaseStatus?)null : At(horizon);

        var from = contract.HoldFrom < 0 ? 0 : contract.HoldFrom;
        if (from > horizon || trace.Rows.Count == 0)
            return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.Horizon, null, null, final);
        if (contract.ReachBy is { } byCheck && byCheck < from)
            return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.Horizon, null, null, final);

        // Scan any breach lane across the active window first: a witnessed breach always deviates.
        int? firstBreach = null;
        VesselPhaseStatus? breachUndecided = null;
        if (contract.Breach is not null)
        {
            for (var t = from; t <= horizon; t++)
            {
                var bs = BreachAt(t)!.Value;
                if (bs == VesselPhaseStatus.Yes)
                {
                    firstBreach = t;
                    break;
                }
                if (breachUndecided is null && bs is VesselPhaseStatus.Open or VesselPhaseStatus.Unknown)
                    breachUndecided = bs;
            }
        }

        if (contract.ReachBy is null)
        {
            // Invariant mode: scan full window so a definite violation wins over an earlier unknown.
            int? firstConf = null;
            int? firstDev = null;
            VesselPhaseStatus? firstUndecided = null;
            for (var t = from; t <= horizon; t++)
            {
                var s = At(t);
                if (s == VesselPhaseStatus.Yes)
                    firstConf ??= t;
                else if (s == VesselPhaseStatus.No)
                    firstDev ??= t;
                else if (firstUndecided is null)
                    firstUndecided = s;
            }
            if (firstBreach is { } bt && (firstDev is null || bt <= firstDev.Value))
                return E(VesselExpectationVerdict.Deviating, VesselExpectationCause.Breached, bt, firstConf, final);
            if (firstDev is { } dt)
                return E(VesselExpectationVerdict.Deviating, VesselExpectationCause.Deviated, dt, firstConf, final);
            var und = firstUndecided ?? breachUndecided;
            if (und is { } u)
                return E(VesselExpectationVerdict.Unresolved,
                    u == VesselPhaseStatus.Open ? VesselExpectationCause.OpenSlot : VesselExpectationCause.Unknown, null, firstConf, final);
            return E(VesselExpectationVerdict.Conforming, VesselExpectationCause.None, null, firstConf ?? from, final);
        }

        // Course mode: reach conformance by ReachBy, then hold through horizon, with no breach.
        var by = contract.ReachBy.Value;
        int? hit = null;
        var openBeforeHit = false;
        var unknownBeforeHit = false;
        var last = by < horizon ? by : horizon;
        for (var t = from; t <= last; t++)
        {
            var s = At(t);
            if (s == VesselPhaseStatus.Yes)
            {
                hit = t;
                break;
            }
            if (s == VesselPhaseStatus.Open)
                openBeforeHit = true;
            else if (s == VesselPhaseStatus.Unknown)
                unknownBeforeHit = true;
        }
        if (hit is null)
        {
            if (firstBreach is { } bt && (by > horizon || bt <= by))
                return E(VesselExpectationVerdict.Deviating, VesselExpectationCause.Breached, bt, null, final);
            if (by > horizon)
                return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.Horizon, null, null, final);
            if (openBeforeHit)
                return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.OpenSlot, null, null, final);
            if (unknownBeforeHit)
                return E(VesselExpectationVerdict.Unresolved, VesselExpectationCause.Unknown, null, null, final);
            return E(VesselExpectationVerdict.Deviating, VesselExpectationCause.DeadlineMissed, by, null, final);
        }

        var reached = hit.Value;
        int? firstRelapse = null;
        VesselPhaseStatus? holdUndecided = null;
        for (var t = reached; t <= horizon; t++)
        {
            var s = At(t);
            if (s == VesselPhaseStatus.No)
                firstRelapse ??= t;
            else if (s is VesselPhaseStatus.Open or VesselPhaseStatus.Unknown && holdUndecided is null)
                holdUndecided = s;
        }
        if (firstBreach is { } bt2 && (firstRelapse is null || bt2 <= firstRelapse.Value))
            return E(VesselExpectationVerdict.Deviating, VesselExpectationCause.Breached, bt2, reached, final);
        if (firstRelapse is { } rt)
            return E(VesselExpectationVerdict.Deviating, VesselExpectationCause.Relapsed, rt, reached, final);
        var holdUnd = holdUndecided ?? breachUndecided;
        if (holdUnd is { } hu)
            return E(VesselExpectationVerdict.Unresolved,
                hu == VesselPhaseStatus.Open ? VesselExpectationCause.OpenSlot : VesselExpectationCause.Unknown, null, reached, final);
        return E(VesselExpectationVerdict.Conforming, VesselExpectationCause.None, null, reached, final);
    }

    // ---- Provenance ---------------------------------------------------------------------

    /// <summary>Replays <paramref name="derivation"/> from an empty machine and compares the
    /// written structure with <paramref name="machine"/>. A read for people and audits only;
    /// no verdict reads it.</summary>
    public static VesselProvenance Provenance(VesselMachine machine, VesselDerivation derivation)
    {
        var m = new VesselMachine(derivation.Orient);
        for (var i = 0; i < derivation.Steps.Count; i++)
        {
            if (!VesselEdits.TryApply(m, derivation.Steps[i], out var why))
                return new VesselProvenance(derivation, VesselProvenanceVerdict.Refused, i, why);
        }
        return VesselText.WriteMachine(m) == VesselText.WriteMachine(machine)
            ? new VesselProvenance(derivation, VesselProvenanceVerdict.Reproduces, null, null)
            : new VesselProvenance(derivation, VesselProvenanceVerdict.Differs, null, null);
    }
}
