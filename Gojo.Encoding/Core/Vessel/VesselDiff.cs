namespace Gojo.Encoding.Core.Vessel;

/// <summary>Honest three-way diff disposition. <see cref="Unobserved"/> never collapses
/// into <see cref="Unchanged"/>; unread cells, AllMask, empty support, overlapping non-nested
/// word supports, open slots, and refused runs never certify as <see cref="Unchanged"/>.</summary>
public enum VesselDiffDisposition
{
    Changed,
    Unchanged,
    Unobserved
}

/// <summary>Set-relation refinement on settled word lanes whose supports differ.</summary>
public enum VesselWordRefinement
{
    None,
    Narrowed,
    Widened,
    Overlapping
}

/// <summary>Per-side reason why a lane or passage could not be cleanly settled in a diff.
/// Keeps all Core unknowns, empty support (!), and world refusals distinct per side.</summary>
public enum VesselReadGap
{
    None,
    AbsentRole,
    OpenSlot,
    Unknown,
    EmptySupport,
    Refused,
    RanWithWorldRefusal,
    OutOfHorizon,
    KindMismatch
}

/// <summary>Whether an address was selected by a diff's recorded projection.</summary>
public enum VesselSelection
{
    Selected,
    NotSelected
}

/// <summary>One concrete structural site in an assembly (either a lane reference or a pipe).</summary>
public readonly record struct VesselSiteAddress(int Machine, VesselRef? Lane, int? Pipe)
{
    public static VesselSiteAddress OfLane(VesselLaneRef lane) => new(lane.Machine, lane.Ref, null);
    public static VesselSiteAddress OfPipe(VesselPassageAddress passage) => new(passage.Machine, null, passage.Pipe);

    public override string ToString() =>
        Pipe is int p ? $"M{Machine}.P{p}" : Lane is VesselRef r ? $"M{Machine}.{r}" : $"M{Machine}";
}

/// <summary>Provenance of one side of a diff: world revision, projection revision, tick,
/// refusal kind, hard world-refusal count, and open-slot note count.</summary>
public readonly record struct VesselDiffSide(
    uint WorldRevision,
    uint Revision,
    int Tick,
    VesselTraceRefusalKind Refusal,
    int WorldRefusals,
    int OpenSlotNotes = 0);

/// <summary>Declared scope under which two samples were compared, retaining BOTH sides'
/// projections so cross-assembly and asymmetric comparisons never lose right-side addresses.</summary>
public sealed record VesselDiffScope(
    VesselProjection BeforeProjection,
    VesselProjection AfterProjection,
    VesselDiffSide Before,
    VesselDiffSide After)
{
    /// <summary>Primary projection alias (BeforeProjection) for same-projection callers.</summary>
    public VesselProjection Projection => BeforeProjection;

    /// <summary>True only when both sides share a non-zero world revision fingerprint.</summary>
    public bool SameWorld => Before.WorldRevision != 0 && Before.WorldRevision == After.WorldRevision;
}

/// <summary>Directed delta for one projected lane. <paramref name="Direction"/> is a pure
/// 4-state ODV mask: <c>Bit(After)</c> for upward change, <c>Bit(Before)</c> for downward
/// change, at-bits for unchanged, and <c>AllMask</c> when no order applies or unobserved.</summary>
public readonly record struct VesselLaneDelta(
    int Lane,
    VesselDiffDisposition Disposition,
    VesselWordRefinement Refinement,
    VesselReadGap BeforeGap,
    VesselReadGap AfterGap,
    VesselProjectedValue? Before,
    VesselProjectedValue? After,
    int Direction);

/// <summary>Directed delta for one projected passage. <paramref name="Crossings"/> sums
/// <c>|Flow|</c> over <c>(min(beforeTick, afterTick), max(beforeTick, afterTick)]</c> when
/// both sides share the same world and matching passage address.</summary>
public readonly record struct VesselPassageDelta(
    int Passage,
    VesselDiffDisposition Disposition,
    VesselReadGap BeforeGap,
    VesselReadGap AfterGap,
    int? TotalBefore,
    int? TotalAfter,
    int? Crossings);

/// <summary>Scoped three-way state diff over recorded <see cref="VesselProjection"/>s.</summary>
public sealed record VesselStateDiff(
    VesselDiffScope Scope,
    IReadOnlyList<VesselLaneDelta> Lanes,
    IReadOnlyList<VesselPassageDelta> Passages)
{
    public VesselSelection Covers(VesselLaneRef lane) => CoversIn(Scope.BeforeProjection, lane);
    public VesselSelection CoversBefore(VesselLaneRef lane) => CoversIn(Scope.BeforeProjection, lane);
    public VesselSelection CoversAfter(VesselLaneRef lane) => CoversIn(Scope.AfterProjection, lane);

    public VesselSelection CoversPassage(VesselPassageAddress passage) => CoversPassageIn(Scope.BeforeProjection, passage);
    public VesselSelection CoversPassageBefore(VesselPassageAddress passage) => CoversPassageIn(Scope.BeforeProjection, passage);
    public VesselSelection CoversPassageAfter(VesselPassageAddress passage) => CoversPassageIn(Scope.AfterProjection, passage);

    public int Count(VesselDiffDisposition disposition)
    {
        var n = 0;
        for (var i = 0; i < Lanes.Count; i++)
        {
            if (Lanes[i].Disposition == disposition)
                n++;
        }
        return n;
    }

    private static VesselSelection CoversIn(VesselProjection proj, VesselLaneRef lane)
    {
        for (var i = 0; i < proj.Lanes.Count; i++)
        {
            if (proj.Lanes[i] == lane)
                return VesselSelection.Selected;
        }
        return VesselSelection.NotSelected;
    }

    private static VesselSelection CoversPassageIn(VesselProjection proj, VesselPassageAddress passage)
    {
        var passages = proj.Passages;
        if (passages is null)
            return VesselSelection.NotSelected;
        for (var i = 0; i < passages.Count; i++)
        {
            if (passages[i] == passage)
                return VesselSelection.Selected;
        }
        return VesselSelection.NotSelected;
    }
}

/// <summary>Pure, search-free directed state comparison over <see cref="VesselProjectedTrace"/>.</summary>
public static class VesselDiff
{
    private static readonly int AtMask = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

    public static VesselStateDiff Within(VesselProjectedTrace trace, int fromTick, int toTick) =>
        Between(trace, fromTick, trace, toTick);

    public static VesselStateDiff Between(
        VesselProjectedTrace before,
        int beforeTick,
        VesselProjectedTrace after,
        int afterTick)
    {
        var beforeSide = new VesselDiffSide(
            before.WorldRevision, before.Revision, beforeTick,
            before.RefusalKind, before.WorldRefusals.Count, before.OpenSlotNotes.Count);
        var afterSide = new VesselDiffSide(
            after.WorldRevision, after.Revision, afterTick,
            after.RefusalKind, after.WorldRefusals.Count, after.OpenSlotNotes.Count);
        var scope = new VesselDiffScope(before.Projection, after.Projection, beforeSide, afterSide);

        var laneCount = before.Projection.Lanes.Count >= after.Projection.Lanes.Count
            ? before.Projection.Lanes.Count
            : after.Projection.Lanes.Count;
        var laneDeltas = new List<VesselLaneDelta>(laneCount);

        for (var i = 0; i < laneCount; i++)
        {
            var bTickGap = SideTickGap(before, beforeTick, i, isPassage: false);
            var aTickGap = SideTickGap(after, afterTick, i, isPassage: false);
            VesselProjectedValue? bVal = bTickGap == VesselReadGap.None ? before.Rows[beforeTick][i] : null;
            VesselProjectedValue? aVal = aTickGap == VesselReadGap.None ? after.Rows[afterTick][i] : null;

            var bGap = bTickGap != VesselReadGap.None
                ? bTickGap
                : CombineWithWorldRefusal(SampleGap(bVal!.Value), before.WorldRefusals.Count);
            var aGap = aTickGap != VesselReadGap.None
                ? aTickGap
                : CombineWithWorldRefusal(SampleGap(aVal!.Value), after.WorldRefusals.Count);

            // Structural lane-kind check when both sides have valid projection refs and no missing-row gap.
            if (bTickGap == VesselReadGap.None && aTickGap == VesselReadGap.None
                && !LaneKindsCompatible(before, after, i, bVal!.Value, aVal!.Value))
            {
                laneDeltas.Add(new VesselLaneDelta(
                    i, VesselDiffDisposition.Unobserved, VesselWordRefinement.None,
                    bGap == VesselReadGap.None ? VesselReadGap.KindMismatch : bGap,
                    aGap == VesselReadGap.None ? VesselReadGap.KindMismatch : aGap,
                    bVal, aVal, VesselWords.AllMask));
                continue;
            }

            if (bGap != VesselReadGap.None || aGap != VesselReadGap.None)
            {
                laneDeltas.Add(new VesselLaneDelta(
                    i, VesselDiffDisposition.Unobserved, VesselWordRefinement.None,
                    bGap, aGap, bVal, aVal, VesselWords.AllMask));
                continue;
            }

            laneDeltas.Add(Lane(i, bVal!.Value, aVal!.Value));
        }

        var bpCount = before.Projection.Passages?.Count ?? 0;
        var apCount = after.Projection.Passages?.Count ?? 0;
        var passageCount = bpCount >= apCount ? bpCount : apCount;
        var passageDeltas = new List<VesselPassageDelta>(passageCount);
        var sameWorld = scope.SameWorld;

        for (var i = 0; i < passageCount; i++)
        {
            var bTickGap = SideTickGap(before, beforeTick, i, isPassage: true);
            var aTickGap = SideTickGap(after, afterTick, i, isPassage: true);
            int? bTot = bTickGap == VesselReadGap.None ? before.PassageSamples[beforeTick][i].Total : null;
            int? aTot = aTickGap == VesselReadGap.None ? after.PassageSamples[afterTick][i].Total : null;

            var bGap = bTickGap != VesselReadGap.None
                ? bTickGap
                : (before.WorldRefusals.Count > 0 ? VesselReadGap.RanWithWorldRefusal : VesselReadGap.None);
            var aGap = aTickGap != VesselReadGap.None
                ? aTickGap
                : (after.WorldRefusals.Count > 0 ? VesselReadGap.RanWithWorldRefusal : VesselReadGap.None);

            if (bGap != VesselReadGap.None || aGap != VesselReadGap.None)
            {
                passageDeltas.Add(new VesselPassageDelta(
                    i, VesselDiffDisposition.Unobserved, bGap, aGap, bTot, aTot, null));
                continue;
            }

            int? crossings = null;
            var samePassage = sameWorld
                && before.Projection.Passages![i] == after.Projection.Passages![i];
            if (samePassage)
            {
                var lo = beforeTick <= afterTick ? beforeTick : afterTick;
                var hi = beforeTick <= afterTick ? afterTick : beforeTick;
                var sum = 0;
                for (var t = lo + 1; t <= hi; t++)
                {
                    var f = after.PassageSamples[t][i].Flow;
                    sum += f < 0 ? -f : f;
                }
                crossings = sum;
            }

            var disp = (bTot != aTot || crossings is > 0)
                ? VesselDiffDisposition.Changed
                : VesselDiffDisposition.Unchanged;
            passageDeltas.Add(new VesselPassageDelta(
                i, disp, VesselReadGap.None, VesselReadGap.None, bTot, aTot, crossings));
        }

        return new VesselStateDiff(scope, laneDeltas, passageDeltas);
    }

    /// <summary>Shared per-lane honesty classifier. Unread cells, formal open slots,
    /// empty word masks (0), AllMask words, and non-nested overlapping word supports
    /// never collapse into Unchanged.</summary>
    public static VesselLaneDelta Lane(int lane, VesselProjectedValue before, VesselProjectedValue after)
    {
        var bGap = SampleGap(before);
        var aGap = SampleGap(after);
        if (before.Value.IsCell != after.Value.IsCell)
        {
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Unobserved, VesselWordRefinement.None,
                bGap == VesselReadGap.None ? VesselReadGap.KindMismatch : bGap,
                aGap == VesselReadGap.None ? VesselReadGap.KindMismatch : aGap,
                before, after, VesselWords.AllMask);
        }

        if (bGap != VesselReadGap.None || aGap != VesselReadGap.None)
        {
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Unobserved, VesselWordRefinement.None,
                bGap, aGap, before, after, VesselWords.AllMask);
        }

        if (before.Value.IsCell)
        {
            var bv = before.Value.Value;
            var av = after.Value.Value;
            if (bv == av)
            {
                return new VesselLaneDelta(
                    lane, VesselDiffDisposition.Unchanged, VesselWordRefinement.None,
                    VesselReadGap.None, VesselReadGap.None, before, after, AtMask);
            }
            var dir = av > bv
                ? VesselWords.Bit(VesselWords.After)
                : VesselWords.Bit(VesselWords.Before);
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Changed, VesselWordRefinement.None,
                VesselReadGap.None, VesselReadGap.None, before, after, dir);
        }

        var bm = before.Value.Value;
        var am = after.Value.Value;
        if (bm == am)
        {
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Unchanged, VesselWordRefinement.None,
                VesselReadGap.None, VesselReadGap.None, before, after, AtMask);
        }

        var overlap = bm & am;
        if (overlap == 0)
        {
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Changed, VesselWordRefinement.None,
                VesselReadGap.None, VesselReadGap.None, before, after, WordOrderDirection(bm, am));
        }

        if ((am & ~bm) == 0)
        {
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Changed, VesselWordRefinement.Narrowed,
                VesselReadGap.None, VesselReadGap.None, before, after, VesselWords.AllMask);
        }
        if ((bm & ~am) == 0)
        {
            return new VesselLaneDelta(
                lane, VesselDiffDisposition.Changed, VesselWordRefinement.Widened,
                VesselReadGap.None, VesselReadGap.None, before, after, VesselWords.AllMask);
        }

        // Overlapping non-nested supports share a common word, so change is unproved.
        return new VesselLaneDelta(
            lane, VesselDiffDisposition.Unobserved, VesselWordRefinement.Overlapping,
            VesselReadGap.None, VesselReadGap.None, before, after, VesselWords.AllMask);
    }

    /// <summary>Derived audit helper: lists every owned or formal-proxy cell, mark, goal,
    /// socket, and pipe in <paramref name="machines"/> NOT selected by <paramref name="projection"/>.</summary>
    public static IReadOnlyList<VesselSiteAddress> UnselectedSites(
        IReadOnlyList<VesselMachine> machines,
        VesselProjection projection)
    {
        var selectedLanes = new HashSet<VesselLaneRef>(projection.Lanes);
        var selectedPassages = projection.Passages is { Count: > 0 }
            ? new HashSet<VesselPassageAddress>(projection.Passages)
            : [];
        var result = new List<VesselSiteAddress>();

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (m.Proxy.TryGetValue(ci, out var ep) && !ep.Formal)
                    continue;
                var lr = new VesselLaneRef(mi, new VesselRef(VesselRefKind.Cell, ci));
                if (!selectedLanes.Contains(lr))
                    result.Add(VesselSiteAddress.OfLane(lr));
            }
            for (var li = 0; li < m.Marks.Count; li++)
            {
                var lr = new VesselLaneRef(mi, new VesselRef(VesselRefKind.Landmark, li));
                if (!selectedLanes.Contains(lr))
                    result.Add(VesselSiteAddress.OfLane(lr));
            }
            for (var gi = 0; gi < m.Goals.Count; gi++)
            {
                var lr = new VesselLaneRef(mi, new VesselRef(VesselRefKind.Goal, gi));
                if (!selectedLanes.Contains(lr))
                    result.Add(VesselSiteAddress.OfLane(lr));
            }
            for (var si = 0; si < m.Sockets.Count; si++)
            {
                var lr = new VesselLaneRef(mi, new VesselRef(VesselRefKind.Socket, si));
                if (!selectedLanes.Contains(lr))
                    result.Add(VesselSiteAddress.OfLane(lr));
            }
            for (var pi = 0; pi < m.Pipes.Count; pi++)
            {
                var pa = new VesselPassageAddress(mi, pi);
                if (!selectedPassages.Contains(pa))
                    result.Add(VesselSiteAddress.OfPipe(pa));
            }
        }

        return result;
    }

    private static bool LaneKindsCompatible(
        VesselProjectedTrace before,
        VesselProjectedTrace after,
        int i,
        VesselProjectedValue bVal,
        VesselProjectedValue aVal)
    {
        if (bVal.Value.IsCell != aVal.Value.IsCell)
            return false;
        if (i < before.Projection.Lanes.Count && i < after.Projection.Lanes.Count)
        {
            var bk = before.Projection.Lanes[i].Ref.Kind;
            var ak = after.Projection.Lanes[i].Ref.Kind;
            if (bk != ak)
                return false;
        }
        if (i < before.LaneMeta.Count && i < after.LaneMeta.Count)
        {
            if (before.LaneMeta[i].IsCell != after.LaneMeta[i].IsCell)
                return false;
            if (before.LaneMeta[i].MarkKind != after.LaneMeta[i].MarkKind)
                return false;
        }
        return true;
    }

    private static VesselReadGap CombineWithWorldRefusal(VesselReadGap sampleGap, int worldRefusals) =>
        sampleGap != VesselReadGap.None
            ? sampleGap
            : (worldRefusals > 0 ? VesselReadGap.RanWithWorldRefusal : VesselReadGap.None);

    private static VesselReadGap SideTickGap(VesselProjectedTrace trace, int tick, int index, bool isPassage)
    {
        if (trace.RefusalKind != VesselTraceRefusalKind.None)
        {
            return trace.RefusalKind switch
            {
                VesselTraceRefusalKind.AbsentRole => VesselReadGap.AbsentRole,
                VesselTraceRefusalKind.OutOfHorizon => VesselReadGap.OutOfHorizon,
                _ => VesselReadGap.Refused
            };
        }

        var count = isPassage ? (trace.Projection.Passages?.Count ?? 0) : trace.Projection.Lanes.Count;
        if (index >= count)
            return VesselReadGap.AbsentRole;

        var rowCount = isPassage ? trace.PassageSamples.Count : trace.Rows.Count;
        if (tick < 0 || tick >= rowCount)
            return VesselReadGap.OutOfHorizon;

        var rowArity = isPassage ? trace.PassageSamples[tick].Count : trace.Rows[tick].Count;
        return index >= rowArity ? VesselReadGap.AbsentRole : VesselReadGap.None;
    }

    private static VesselReadGap SampleGap(VesselProjectedValue sample)
    {
        if (sample.Open)
            return VesselReadGap.OpenSlot;
        if (sample.Value.IsCell)
            return sample.Value.Unread ? VesselReadGap.Unknown : VesselReadGap.None;
        if (sample.Value.Value == 0)
            return VesselReadGap.EmptySupport;
        return sample.Value.Value == VesselWords.AllMask
            ? VesselReadGap.Unknown
            : VesselReadGap.None;
    }

    private static int WordOrderDirection(int beforeMask, int afterMask)
    {
        var bMin = int.MaxValue;
        var bMax = int.MinValue;
        var aMin = int.MaxValue;
        var aMax = int.MinValue;
        for (var i = 0; i < VesselWords.Order.Length; i++)
        {
            var bit = VesselWords.Bit(VesselWords.Order[i]);
            if ((beforeMask & bit) != 0)
            {
                if (i < bMin) bMin = i;
                if (i > bMax) bMax = i;
            }
            if ((afterMask & bit) != 0)
            {
                if (i < aMin) aMin = i;
                if (i > aMax) aMax = i;
            }
        }
        if (aMin > bMax)
            return VesselWords.Bit(VesselWords.After);
        if (aMax < bMin)
            return VesselWords.Bit(VesselWords.Before);
        return VesselWords.AllMask;
    }
}
