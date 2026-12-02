namespace Gojo.Encoding.Core.Vessel;

/// <summary>How one anchor lane reads at one sample. <see cref="Open"/> is an unbound
/// formal slot; <see cref="Unknown"/> is a bound lane whose read cannot be placed
/// (<c>?</c>, unread, or a support that straddles the declared "yes" set).</summary>
public enum VesselPhaseStatus
{
    No,
    Yes,
    Unknown,
    Open
}

/// <summary>A declared test on one projected lane. For a word lane, "yes" means the
/// support lies inside <paramref name="YesMask"/> and "no" means it lies outside it;
/// for a cell lane, "yes" means a settled count of at least one.</summary>
public sealed record VesselLaneTest(int Lane, int YesMask);

/// <summary>The joint reading of the two anchors: did the occurrence happen, and does
/// its consequent hold now.</summary>
public readonly record struct VesselPhaseState(VesselPhaseStatus Occurrence, VesselPhaseStatus Consequent)
{
    public override string ToString() => $"({Occurrence},{Consequent})";
}

public readonly record struct VesselPhaseTransition(VesselPhaseState From, VesselPhaseState To);

/// <summary>A contract declared before any run is read (contract first, never learned
/// from the traces it judges). The two anchors are separate lanes: an occurrence lane
/// (typically a <c>t</c> passage odometer on the decisive pipe) and a consequent lane
/// (typically a custody count <c>n</c>). When <paramref name="PassageIndex"/> is supplied,
/// the checker structurally verifies that <see cref="Occurrence"/> is a <c>t&lt;p&gt;</c>
/// total landmark on that declared passage and corroborates its reading against raw
/// accepted passage flow and total. <paramref name="Forbidden"/> lists states that must
/// never be read; <paramref name="Allowed"/> lists the only transitions between distinct
/// settled states. Repeats of one state are not transitions.</summary>
public sealed record VesselPhaseContract(
    VesselLaneTest Occurrence,
    VesselLaneTest Consequent,
    IReadOnlyList<VesselPhaseState> Forbidden,
    IReadOnlyList<VesselPhaseTransition> Allowed,
    int? PassageIndex = null);

public enum VesselPhaseVerdict
{
    /// <summary>The occurrence was read as having happened, and nothing the contract forbids was read.</summary>
    Established,

    /// <summary>A forbidden state, a transition outside the contract, a lost anchor read,
    /// or an invalid odometer anchor was observed.</summary>
    Violated,

    /// <summary>Nothing contradicted the contract, but this run does not establish the occurrence.</summary>
    NotEstablished
}

public enum VesselPhaseCause
{
    None,
    Horizon,
    AbsentRole,
    Refusal,
    Unresolved,
    ForbiddenState,
    ForbiddenTransition,
    LostRead,
    InvalidAnchor
}

/// <summary>Scoped evidence, never a bare yes/no: the verdict, its cause, the first
/// tick and state it rests on, the last state read, and the scope (revision fingerprint
/// of program, projection, and probe, plus horizon). It speaks for this recorded run only.</summary>
public sealed record VesselPhaseEvidence(
    VesselPhaseVerdict Verdict,
    VesselPhaseCause Cause,
    int? Tick,
    VesselPhaseState? At,
    VesselPhaseState? Final,
    int Horizon,
    uint Revision,
    string Scope,
    uint WorldRevision = 0);

/// <summary>Minimal contract-first phase checker (Stage 0).</summary>
public static class VesselPhase
{
    public static VesselPhaseStatus Status(VesselProjectedValue v, VesselLaneTest test)
    {
        if (v.Open)
            return VesselPhaseStatus.Open;
        var x = v.Value;
        if (x.IsCell)
            return x.Unread ? VesselPhaseStatus.Unknown : x.Value > 0 ? VesselPhaseStatus.Yes : VesselPhaseStatus.No;
        if (x.Value == 0)
            return VesselPhaseStatus.Unknown;
        if ((x.Value & ~test.YesMask) == 0)
            return VesselPhaseStatus.Yes;
        if ((x.Value & test.YesMask) == 0)
            return VesselPhaseStatus.No;
        return VesselPhaseStatus.Unknown;
    }

    public static VesselPhaseEvidence Check(VesselPhaseContract contract, VesselProjectedTrace trace)
    {
        var horizon = trace.Rows.Count == 0 ? 0 : trace.Rows.Count - 1;
        var scope = $"revision {trace.Revision:x8}, {trace.Projection.Lanes.Count} projected lanes, horizon {horizon}: this recorded run only";
        VesselPhaseEvidence E(VesselPhaseVerdict v, VesselPhaseCause c, int? tick, VesselPhaseState? at, VesselPhaseState? fin) =>
            new(v, c, tick, at, fin, horizon, trace.Revision, scope, trace.WorldRevision);

        if (trace.Refusal is not null)
        {
            var cause = trace.RefusalKind == VesselTraceRefusalKind.AbsentRole
                ? VesselPhaseCause.AbsentRole
                : VesselPhaseCause.Refusal;
            return E(VesselPhaseVerdict.NotEstablished, cause, null, null, null);
        }

        var lanes = trace.Projection.Lanes.Count;
        if (contract.Occurrence.Lane < 0 || contract.Occurrence.Lane >= lanes
            || contract.Consequent.Lane < 0 || contract.Consequent.Lane >= lanes)
            return E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.AbsentRole, null, null, null);

        // Hard world refusals (distinct from open-slot notes) prevent establishing any contract.
        if (trace.WorldRefusals.Count > 0)
            return E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.Refusal, null, null,
                trace.Rows.Count > 0 ? StateAt(contract, trace, trace.Rows.Count - 1) : null);

        // Optional structural odometer corroboration: Occurrence must be a t<pipe> landmark on the declared passage.
        if (contract.PassageIndex is { } pi)
        {
            var passages = trace.Projection.Passages;
            if (passages is null || pi < 0 || pi >= passages.Count)
                return E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.AbsentRole, null, null, null);
            var occLane = trace.Projection.Lanes[contract.Occurrence.Lane];
            var occMeta = trace.LaneMeta[contract.Occurrence.Lane];
            var targetPassage = passages[pi];
            if (occLane.Ref.Kind != VesselRefKind.Landmark
                || occMeta.MarkKind != VesselMarkKind.Read
                || occMeta.AtomKind != 't'
                || occLane.Machine != targetPassage.Machine
                || occMeta.MarkAtomIndex != targetPassage.Pipe)
            {
                return E(VesselPhaseVerdict.Violated, VesselPhaseCause.InvalidAnchor, 0, null, null);
            }
        }

        VesselPhaseState? prevKnown = null;
        VesselPhaseState? last = null;
        var decidedOcc = false;
        var decidedCons = false;
        int? prevTotal = null;

        for (var t = 0; t < trace.Rows.Count; t++)
        {
            var row = trace.Rows[t];
            var s = new VesselPhaseState(
                Status(row[contract.Occurrence.Lane], contract.Occurrence),
                Status(row[contract.Consequent.Lane], contract.Consequent));
            last = s;

            if (s.Occurrence == VesselPhaseStatus.Open || s.Consequent == VesselPhaseStatus.Open)
                return E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.AbsentRole, t, s, s);

            if (contract.PassageIndex is { } pIdx)
            {
                var ps = trace.PassageSamples[t][pIdx];
                if (prevTotal is { } pt && ps.Total - pt != ps.Flow)
                    return E(VesselPhaseVerdict.Violated, VesselPhaseCause.InvalidAnchor, t, s, s);
                if (s.Occurrence == VesselPhaseStatus.Yes && ps.Total <= 0)
                    return E(VesselPhaseVerdict.Violated, VesselPhaseCause.InvalidAnchor, t, s, s);
                prevTotal = ps.Total;
            }

            if (contract.Forbidden.Contains(s))
                return E(VesselPhaseVerdict.Violated, VesselPhaseCause.ForbiddenState, t, s, s);
            if ((decidedOcc && s.Occurrence == VesselPhaseStatus.Unknown) || (decidedCons && s.Consequent == VesselPhaseStatus.Unknown))
                return E(VesselPhaseVerdict.Violated, VesselPhaseCause.LostRead, t, s, s);
            decidedOcc |= s.Occurrence is VesselPhaseStatus.Yes or VesselPhaseStatus.No;
            decidedCons |= s.Consequent is VesselPhaseStatus.Yes or VesselPhaseStatus.No;
            if (s.Occurrence == VesselPhaseStatus.Unknown || s.Consequent == VesselPhaseStatus.Unknown)
                continue;
            if (prevKnown is { } p && p != s && !contract.Allowed.Contains(new VesselPhaseTransition(p, s)))
                return E(VesselPhaseVerdict.Violated, VesselPhaseCause.ForbiddenTransition, t, s, s);
            prevKnown = s;
        }

        if (last is not { } fin)
            return E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.Horizon, null, null, null);
        if (fin.Occurrence == VesselPhaseStatus.Yes)
        {
            var at = FirstOccurrence(contract, trace);
            return E(VesselPhaseVerdict.Established, VesselPhaseCause.None, at, at is { } a ? StateAt(contract, trace, a) : null, fin);
        }
        return fin.Occurrence == VesselPhaseStatus.Unknown
            ? E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.Unresolved, null, null, fin)
            : E(VesselPhaseVerdict.NotEstablished, VesselPhaseCause.Horizon, null, null, fin);
    }

    private static int? FirstOccurrence(VesselPhaseContract c, VesselProjectedTrace trace)
    {
        for (var t = 0; t < trace.Rows.Count; t++)
        {
            if (Status(trace.Rows[t][c.Occurrence.Lane], c.Occurrence) == VesselPhaseStatus.Yes)
                return t;
        }
        return null;
    }

    private static VesselPhaseState StateAt(VesselPhaseContract c, VesselProjectedTrace trace, int t) =>
        new(Status(trace.Rows[t][c.Occurrence.Lane], c.Occurrence), Status(trace.Rows[t][c.Consequent.Lane], c.Consequent));

    /// <summary>Anchor check: the first tick at which a lane that had been read
    /// (a settled word or count) turns unresolved and stays so to the end of the run.
    /// A phase anchored on a transient conduit (a carrier's path read after handoff)
    /// shows exactly this; a persisting role does not. Null when the read is never lost.</summary>
    public static int? LostRead(VesselProjectedTrace trace, int lane)
    {
        var decided = false;
        int? lostAt = null;
        for (var t = 0; t < trace.Rows.Count; t++)
        {
            var v = trace.Rows[t][lane];
            var unresolved = v.Open || (v.Value.IsCell ? v.Value.Unread : v.Value.Value == VesselWords.AllMask);
            if (!unresolved)
            {
                decided = true;
                lostAt = null;
            }
            else if (decided && lostAt is null)
            {
                lostAt = t;
            }
        }
        return lostAt;
    }
}
