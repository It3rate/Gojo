using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>One observable typed lane: <paramref name="Kind"/> = null reads the scalar total (or word lane);
/// <paramref name="Kind"/> = <c>k</c> reads owner-local kind <c>k</c> on a cell lane.</summary>
public readonly record struct VesselTypedLaneRef(int Machine, VesselRef Ref, int? Kind = null)
{
    public override string ToString() => Kind is int k ? $"M{Machine}.{Ref}#{k}" : $"M{Machine}.{Ref}";
}

/// <summary>Ordered selection of typed lanes for projection and honest three-way diff.</summary>
public sealed record VesselTypedProjection(IReadOnlyList<VesselTypedLaneRef> Lanes);

/// <summary>Projected typed trace retaining per-tick values and honest gap/cap status.</summary>
public sealed record VesselTypedProjectedTrace(
    VesselTypedProjection Projection,
    IReadOnlyList<IReadOnlyList<VesselProjectedValue>> Rows,
    VesselTraceRefusalKind RefusalKind,
    int WorldRefusalCount,
    int TypedRefusalCount,
    bool QuantumWorkCapped = false);

/// <summary>Per-lane typed diff result reusing Core's three-way honesty (<see cref="VesselDiffDisposition"/>:
/// <c>Changed | Unchanged | Unobserved</c>). An omitted or out-of-range kind is NEVER defaulted to 0.</summary>
public sealed record VesselTypedLaneDiff(
    int LaneIndex,
    VesselTypedLaneRef Lane,
    VesselDiffDisposition Status,
    IReadOnlyList<VesselLaneDelta> PerTick);

public sealed record VesselTypedDiffReport(
    VesselDiffDisposition Overall,
    IReadOnlyList<VesselTypedLaneDiff> Lanes);

/// <summary>Typed projection sampler and honest three-way diff engine reusing <see cref="VesselDiff.Lane"/>.
/// Reads tick-local post-edit topology from <see cref="VesselTypedTickSnapshot.Topology"/> so timed
/// <c>plug</c> and <c>cell</c> edits are reflected accurately on every tick.</summary>
public static class VesselTypedDiff
{
    public static VesselTypedProjectedTrace Project(
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedProjection projection,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null)
    {
        var trace = VesselTypedPressure.Record(machines, ticks, edits);
        if (trace.CoreTrace.Refusal != VesselTraceRefusalKind.None || trace.Snapshots.Count == 0)
        {
            return new VesselTypedProjectedTrace(
                projection, [], trace.CoreTrace.Refusal,
                trace.CoreTrace.WorldRefusalCount, trace.StructuralRefusals.Count, trace.QuantumWorkCapped);
        }

        var rows = new List<IReadOnlyList<VesselProjectedValue>>(trace.Snapshots.Count);
        foreach (var snap in trace.Snapshots)
        {
            var row = new VesselProjectedValue[projection.Lanes.Count];
            for (var li = 0; li < projection.Lanes.Count; li++)
                row[li] = SampleLane(snap, projection.Lanes[li]);
            rows.Add(row);
        }

        return new VesselTypedProjectedTrace(
            projection, rows, VesselTraceRefusalKind.None,
            trace.CoreTrace.WorldRefusalCount, trace.StructuralRefusals.Count, trace.QuantumWorkCapped);
    }

    /// <summary>Compares two typed projected traces of equal lane arity using Core's <see cref="VesselDiff.Lane"/>.
    /// Equal totals with opposite mixes show <c>Unchanged</c> on total lanes and <c>Changed</c> on kind lanes;
    /// omitted/unread/open/refused/capped lanes stay <c>Unobserved</c> (never collapsing to 0).</summary>
    public static VesselTypedDiffReport Compare(VesselTypedProjectedTrace before, VesselTypedProjectedTrace after)
    {
        var laneCount = before.Projection.Lanes.Count < after.Projection.Lanes.Count
            ? before.Projection.Lanes.Count : after.Projection.Lanes.Count;
        var tickCount = before.Rows.Count < after.Rows.Count
            ? before.Rows.Count : after.Rows.Count;
        var laneDiffs = new List<VesselTypedLaneDiff>(laneCount);
        var anyChanged = false;
        var anyUnobserved = before.RefusalKind != VesselTraceRefusalKind.None
            || after.RefusalKind != VesselTraceRefusalKind.None
            || before.Projection.Lanes.Count != after.Projection.Lanes.Count
            || before.Rows.Count != after.Rows.Count
            || before.WorldRefusalCount > 0
            || after.WorldRefusalCount > 0
            || before.TypedRefusalCount > 0
            || after.TypedRefusalCount > 0
            || before.QuantumWorkCapped
            || after.QuantumWorkCapped;

        for (var li = 0; li < laneCount; li++)
        {
            var perTick = new List<VesselLaneDelta>(tickCount);
            var laneChanged = false;
            var laneUnobserved = anyUnobserved;
            for (var t = 0; t < tickCount; t++)
            {
                var d = VesselDiff.Lane(li, before.Rows[t][li], after.Rows[t][li]);
                perTick.Add(d);
                if (d.Disposition == VesselDiffDisposition.Changed) laneChanged = true;
                else if (d.Disposition == VesselDiffDisposition.Unobserved) laneUnobserved = true;
            }
            var laneStatus = laneChanged ? VesselDiffDisposition.Changed
                : laneUnobserved ? VesselDiffDisposition.Unobserved
                : VesselDiffDisposition.Unchanged;
            if (laneStatus == VesselDiffDisposition.Changed) anyChanged = true;
            else if (laneStatus == VesselDiffDisposition.Unobserved) anyUnobserved = true;
            laneDiffs.Add(new VesselTypedLaneDiff(li, before.Projection.Lanes[li], laneStatus, perTick));
        }

        var overall = anyChanged ? VesselDiffDisposition.Changed
            : anyUnobserved ? VesselDiffDisposition.Unobserved
            : VesselDiffDisposition.Unchanged;
        return new VesselTypedDiffReport(overall, laneDiffs);
    }

    internal static VesselProjectedValue SampleLane(VesselTypedTickSnapshot snap, VesselTypedLaneRef lane)
    {
        if (lane.Machine < 0 || lane.Machine >= snap.States.Count || lane.Machine >= snap.Topology.Count)
            return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);

        var topo = snap.Topology[lane.Machine];
        var st = snap.States[lane.Machine];

        if (lane.Ref.Kind == VesselRefKind.Cell)
        {
            var ci = lane.Ref.Index;
            if (ci < 0 || ci >= topo.Cap.Count)
                return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);

            if (topo.Proxy.TryGetValue(ci, out var ep))
            {
                if (ep.Formal)
                    return new VesselProjectedValue(VesselLaneValue.Count(null), Open: true);
                if (!topo.ResolvedProxyOwners.TryGetValue(ci, out var ownerPair) || ownerPair is null)
                    return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
                var (om, oc) = ownerPair.Value;
                if (om < 0 || om >= snap.Topology.Count || oc < 0 || oc >= snap.Topology[om].Cap.Count
                    || snap.Topology[om].Cap[oc] is null)
                    return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);

                if (lane.Kind is null)
                    return new VesselProjectedValue(VesselLaneValue.Count(snap.States[om].Scalar.N[oc]), Open: false);

                // CollapseToBulk proxy cannot read a finer kind from K=1 owner => honest Unobserved!
                if (topo.KindCount > 1 && snap.Topology[om].KindCount == 1)
                    return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);

                var map = topo.ProxyKindMaps.TryGetValue(ci, out var em) ? em : Enumerable.Range(0, topo.KindCount).ToArray();
                if (lane.Kind.Value < 0 || lane.Kind.Value >= map.Length)
                    return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
                var ok = map[lane.Kind.Value];
                var ovec = snap.States[om].Vec[oc];
                return ok >= 0 && ok < ovec.Length
                    ? new VesselProjectedValue(VesselLaneValue.Count(ovec[ok]), Open: false)
                    : new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
            }

            if (topo.Cap[ci] is null)
                return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);

            if (lane.Kind is null)
                return new VesselProjectedValue(VesselLaneValue.Count(st.Scalar.N[ci]), Open: false);

            var k = lane.Kind.Value;
            if (k < 0 || k >= topo.KindCount || ci >= st.Vec.Length || k >= st.Vec[ci].Length)
                return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
            return new VesselProjectedValue(VesselLaneValue.Count(st.Vec[ci][k]), Open: false);
        }

        // Non-cell lane with non-null Kind is invalid => Unread cell sentinel so VesselDiff.Lane reports KindMismatch/Unobserved!
        if (lane.Kind is not null)
            return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);

        if (lane.Ref.Kind == VesselRefKind.Socket)
        {
            var si = lane.Ref.Index;
            if (si < 0 || si >= topo.Sockets.Count || si >= st.Scalar.K.Length)
                return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
            if (topo.Sockets[si].Formal)
                return new VesselProjectedValue(VesselLaneValue.Word(VesselWords.AllMask), Open: true);
            return new VesselProjectedValue(VesselLaneValue.Word(st.Scalar.K[si]), Open: false);
        }

        if (lane.Ref.Kind == VesselRefKind.Landmark)
        {
            var li = lane.Ref.Index;
            if (li < 0 || li >= topo.MarkCount || li >= st.Scalar.L.Length)
                return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
            return new VesselProjectedValue(VesselLaneValue.Word(st.Scalar.L[li]), Open: false);
        }

        if (lane.Ref.Kind == VesselRefKind.Goal)
        {
            var gi = lane.Ref.Index;
            if (gi < 0 || gi >= topo.GoalCount || gi >= st.Scalar.GWord.Length)
                return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
            return new VesselProjectedValue(VesselLaneValue.Word(st.Scalar.GWord[gi]), Open: false);
        }

        return new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
    }
}
