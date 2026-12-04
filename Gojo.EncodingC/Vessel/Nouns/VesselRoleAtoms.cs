using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Nouns;

public enum VesselAtomGating
{
    Any,
    Ungated,
    GatedBySignalPort
}

/// <summary>Parametric, port-indexed, relabel-invariant grammar-level structural atom (zero English capability tags,
/// zero raw cell IDs — refers strictly to slice port indices).</summary>
public abstract record VesselRoleAtom;

/// <summary>Reachability from <paramref name="FromPort"/> to <paramref name="ToPort"/> through an owned finite store
/// with capacity &gt;= <paramref name="MinCap"/> and declared pipe gating.</summary>
public sealed record ReachRoleAtom(
    int FromPort,
    int ToPort,
    bool ViaOwnedStore,
    VesselAtomGating Gating,
    int? SignalPort,
    int MinCap) : VesselRoleAtom;

/// <summary>Owned store reachable from <paramref name="StorePort"/> has an exit path to an exterior cell
/// (<c>Cap == null</c>) not routed through a bound material port.</summary>
public sealed record LeakRoleAtom(
    int StorePort,
    VesselAtomGating Gating) : VesselRoleAtom;

/// <summary>Owned store reachable from <paramref name="StorePort"/> has a dormant <c>P~</c> spare to exterior
/// triggered by a landmark on <paramref name="TriggerPort"/> at threshold &lt;= <paramref name="MaxThreshold"/>.</summary>
public sealed record SpareRoleAtom(
    int StorePort,
    int TriggerPort,
    int MaxThreshold) : VesselRoleAtom;

/// <summary>Co-reference atom: an owned finite store receiving/bound on <paramref name="InPort"/> is the SAME owned cell
/// that supplies <paramref name="OutPort"/> (defeats decoy bodies with disconnected stocked cells).</summary>
public sealed record CoRefRoleAtom(
    int InPort,
    int OutPort,
    int MinCap) : VesselRoleAtom;

/// <summary>Port-to-port selective reachability witness for local kind <paramref name="Kind"/>.</summary>
public sealed record ReachKindAtom(int FromPort, int ToPort, int Kind) : VesselRoleAtom;

/// <summary>Unwanted leakage of local kind <paramref name="Kind"/> out of <paramref name="FromPort"/> into an unintended exterior.</summary>
public sealed record LeakKindAtom(int FromPort, int Kind) : VesselRoleAtom;

/// <summary>Witnessed shared-room clogging: <paramref name="PassKind"/> exits <paramref name="InPort"/>-&gt;<paramref name="OutPort"/>
/// while <paramref name="BlockKind"/> accumulates in the shared room and triggers a witnessed
/// <see cref="VesselTypedPressureKind.RoomTakenByOtherKind"/> contrast against control.</summary>
public sealed record SharedRoomClogAtom(int InPort, int OutPort, int PassKind, int BlockKind) : VesselRoleAtom;

/// <summary>Feeding finite ordered parcels <c>[1#k, 2#k]</c> into <paramref name="InPort"/> and draining
/// from <paramref name="OutPort"/> returned those exact tracked parcels in preserved order <c>[1, 2]</c>.</summary>
public sealed record OrderPreservingAtom(int InPort, int OutPort) : VesselRoleAtom;

/// <summary>Feeding finite ordered parcels <c>[1#k, 2#k]</c> into <paramref name="InPort"/> and draining
/// from <paramref name="OutPort"/> returned those exact tracked parcels in reversed order <c>[2, 1]</c>.</summary>
public sealed record OrderReversingAtom(int InPort, int OutPort) : VesselRoleAtom;

/// <summary>Feeding finite ordered parcels <c>[1#k, 2#k]</c> into <paramref name="InPort"/> caused both
/// tracked parcels to enter the body, undergo witnessed <c>IdErased</c> erasure, and produce excess
/// anonymous <c>0</c> arrivals at <paramref name="OutPort"/> relative to a feed-cut background control.</summary>
public sealed record IdentityErasingAtom(int InPort, int OutPort) : VesselRoleAtom;

/// <summary>Witnessed ordered head-of-line blocking localized to body machine <c>0</c> on a pipe proven
/// to carry <paramref name="PassKind"/> to <paramref name="OutPort"/> in a pass-first control, blocked
/// by the probe's <paramref name="BlockKind"/> parcel in the block-first driven trace.</summary>
public sealed record HeadBlockingAtom(int InPort, int OutPort, int PassKind, int BlockKind) : VesselRoleAtom;

/// <summary>Signed literal over a <see cref="VesselRoleAtom"/>.</summary>
public readonly record struct VesselAtomLiteral(VesselRoleAtom Atom, bool Positive);

/// <summary>Pure graph-read extractor computing the finite relabel-invariant atom universe and per-body valuations
/// strictly from <see cref="VesselMachine"/> structure and slice port bindings.</summary>
public static class VesselRoleAtomExtractor
{
    public static IReadOnlyList<VesselRoleAtom> BuildUniverse(
        VesselFacetSlice slice,
        IReadOnlyList<int> capThresholds,
        IReadOnlyList<int>? spareThresholds = null)
    {
        var atoms = new List<VesselRoleAtom>();
        var matPorts = new List<int>();
        var sigPorts = new List<int>();

        for (var i = 0; i < slice.Ports.Count; i++)
        {
            if (slice.Ports[i].Kind == VesselPortKind.Material) matPorts.Add(i);
            else sigPorts.Add(i);
        }

        // 1. Reach atoms between material ports (including self-port store presence)
        foreach (var fp in matPorts)
        {
            foreach (var tp in matPorts)
            {
                foreach (var minCap in capThresholds)
                {
                    atoms.Add(new ReachRoleAtom(fp, tp, ViaOwnedStore: true, VesselAtomGating.Any, null, minCap));
                    atoms.Add(new ReachRoleAtom(fp, tp, ViaOwnedStore: true, VesselAtomGating.Ungated, null, minCap));
                    foreach (var sp in sigPorts)
                        atoms.Add(new ReachRoleAtom(fp, tp, ViaOwnedStore: true, VesselAtomGating.GatedBySignalPort, sp, minCap));
                }
            }
        }

        // 2. Co-reference atoms for distinct material port pairs
        foreach (var ip in matPorts)
        {
            foreach (var op in matPorts)
            {
                if (ip == op)
                    continue;
                foreach (var minCap in capThresholds)
                    atoms.Add(new CoRefRoleAtom(ip, op, minCap));
            }
        }

        // 3. Leak atoms per material port
        foreach (var mp in matPorts)
        {
            atoms.Add(new LeakRoleAtom(mp, VesselAtomGating.Ungated));
            atoms.Add(new LeakRoleAtom(mp, VesselAtomGating.Any));
        }

        // 4. Spare rupture coupling atoms
        if (spareThresholds is { Count: > 0 })
        {
            foreach (var sp in matPorts)
            {
                foreach (var tp in matPorts)
                {
                    foreach (var th in spareThresholds)
                        atoms.Add(new SpareRoleAtom(sp, tp, th));
                }
            }
        }

        return atoms;
    }

    public static bool Evaluate(
        VesselMachine body,
        VesselFacetSlice slice,
        VesselFacetBinding binding,
        VesselRoleAtom atom)
    {
        if (binding.PortLanes.Count != slice.Ports.Count)
            return false;

        int? ResolveMaterialCell(int portIdx)
        {
            if (portIdx < 0 || portIdx >= slice.Ports.Count || slice.Ports[portIdx].Kind != VesselPortKind.Material)
                return null;
            var lane = binding.PortLanes[portIdx];
            if (slice.PortSlots[portIdx].DriverPublishes)
                return body.Proxy.ContainsKey(lane) ? lane : null;
            if (lane < 0 || lane >= body.Port.Count || body.Port[lane].Kind != VesselRefKind.Cell)
                return null;
            return body.Port[lane].Index;
        }

        int? ResolveSignalSocket(int portIdx)
        {
            if (portIdx < 0 || portIdx >= slice.Ports.Count || slice.Ports[portIdx].Kind != VesselPortKind.Signal)
                return null;
            var lane = binding.PortLanes[portIdx];
            if (!slice.PortSlots[portIdx].DriverPublishes)
                return null;
            return lane >= 0 && lane < body.Sockets.Count ? lane : null;
        }

        switch (atom)
        {
            case ReachRoleAtom ra:
            {
                var fromCell = ResolveMaterialCell(ra.FromPort);
                var toCell = ResolveMaterialCell(ra.ToPort);
                if (fromCell is null || toCell is null)
                    return false;
                int? reqSock = ra.Gating == VesselAtomGating.GatedBySignalPort && ra.SignalPort is int sp
                    ? ResolveSignalSocket(sp)
                    : null;
                if (ra.Gating == VesselAtomGating.GatedBySignalPort && reqSock is null)
                    return false;

                return ExistsReachPath(body, fromCell.Value, toCell.Value, ra.ViaOwnedStore, ra.Gating, reqSock, ra.MinCap);
            }

            case CoRefRoleAtom cr:
            {
                var inCell = ResolveMaterialCell(cr.InPort);
                var outCell = ResolveMaterialCell(cr.OutPort);
                if (inCell is null || outCell is null)
                    return false;
                var fromIn = ReachableCells(body, inCell.Value, forward: true);
                var toOut = ReachableCells(body, outCell.Value, forward: false);
                foreach (var c in fromIn)
                {
                    if (toOut.Contains(c) && IsOwnedStoreWithCap(body, c, cr.MinCap))
                        return true;
                }
                return false;
            }

            case LeakRoleAtom la:
            {
                var startCell = ResolveMaterialCell(la.StorePort);
                if (startCell is null)
                    return false;
                var reach = ReachableCells(body, startCell.Value, forward: true);
                if (slice.Ports[la.StorePort].Dir == VesselPortDir.Out)
                    reach.UnionWith(ReachableCells(body, startCell.Value, forward: false));
                foreach (var p in body.Pipes)
                {
                    if (!p.Active)
                        continue;
                    if (!reach.Contains(p.A))
                        continue;
                    if (p.B >= 0 && p.B < body.Cap.Count && body.Cap[p.B] is null && !body.Proxy.ContainsKey(p.B))
                    {
                        if (la.Gating == VesselAtomGating.Ungated && p.Gates.Count == 0)
                            return true;
                        if (la.Gating == VesselAtomGating.Any)
                            return true;
                    }
                }
                return false;
            }

            case SpareRoleAtom sa:
            {
                var storeCell = ResolveMaterialCell(sa.StorePort);
                var trigCell = ResolveMaterialCell(sa.TriggerPort);
                if (storeCell is null || trigCell is null)
                    return false;
                var reach = ReachableCells(body, storeCell.Value, forward: true);
                if (slice.Ports[sa.StorePort].Dir == VesselPortDir.Out)
                    reach.UnionWith(ReachableCells(body, storeCell.Value, forward: false));
                var overloadBit = body.Orient == 1
                    ? VesselWords.Bit(VesselWords.After)
                    : VesselWords.Bit(VesselWords.Before);
                foreach (var p in body.Pipes)
                {
                    if (!p.Spare || p.Active || p.Recruit is not { Count: > 0 })
                        continue;
                    if (!reach.Contains(p.A))
                        continue;
                    if (p.B < 0 || p.B >= body.Cap.Count || body.Cap[p.B] is not null || body.Proxy.ContainsKey(p.B))
                        continue;
                    foreach (var g in p.Recruit)
                    {
                        if ((g.Mask & overloadBit) == 0)
                            continue;
                        if (g.Ref.Kind == VesselRefKind.Landmark && g.Ref.Index >= 0 && g.Ref.Index < body.Marks.Count)
                        {
                            var mk = body.Marks[g.Ref.Index];
                            if (mk.Atom == $"n{trigCell.Value}" && mk.MarkInt is int th && th <= sa.MaxThreshold)
                                return true;
                        }
                    }
                }
                return false;
            }

            default:
                return false;
        }
    }

    private static bool IsOwnedStoreWithCap(VesselMachine body, int cell, int minCap) =>
        cell >= 0 && cell < body.Cap.Count
        && !body.Proxy.ContainsKey(cell)
        && body.Cap[cell] is int cap && cap >= minCap;

    private static HashSet<int> ReachableCells(VesselMachine body, int start, bool forward)
    {
        var visited = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            foreach (var p in body.Pipes)
            {
                if (!p.Active)
                    continue;
                if (forward && p.A == cur && visited.Add(p.B))
                    queue.Enqueue(p.B);
                else if (!forward && p.B == cur && visited.Add(p.A))
                    queue.Enqueue(p.A);
            }
        }
        return visited;
    }

    private static bool ExistsReachPath(
        VesselMachine body,
        int fromCell,
        int toCell,
        bool viaOwnedStore,
        VesselAtomGating gating,
        int? reqSock,
        int minCap)
    {
        // Self-reach (fromCell == toCell): valid when ungated/any and cell itself is an owned store with cap >= minCap
        if (fromCell == toCell)
        {
            return gating != VesselAtomGating.GatedBySignalPort
                && (!viaOwnedStore || IsOwnedStoreWithCap(body, fromCell, minCap));
        }

        // BFS over (cell, sawOwnedStoreWithCap, sawRequiredGating)
        var startOwned = IsOwnedStoreWithCap(body, fromCell, minCap);
        var startGateOk = gating == VesselAtomGating.Any;
        var visited = new HashSet<(int Cell, bool HasStore, bool GateOk)>();
        var queue = new Queue<(int Cell, bool HasStore, bool GateOk)>();
        var init = (fromCell, startOwned, startGateOk);
        visited.Add(init);
        queue.Enqueue(init);

        while (queue.Count > 0)
        {
            var (cur, hasStore, gateOk) = queue.Dequeue();
            foreach (var p in body.Pipes)
            {
                if (!p.Active || p.A != cur)
                    continue;

                bool stepGateOk;
                if (gating == VesselAtomGating.Ungated)
                {
                    if (p.Gates.Count > 0)
                        continue;
                    stepGateOk = true;
                }
                else if (gating == VesselAtomGating.GatedBySignalPort)
                {
                    var matchesSock = p.Gates.Any(g => g.Ref.Kind == VesselRefKind.Socket && g.Ref.Index == reqSock!.Value);
                    stepGateOk = gateOk || matchesSock;
                }
                else
                {
                    stepGateOk = true;
                }

                var nextStore = hasStore || IsOwnedStoreWithCap(body, p.B, minCap);
                if (p.B == toCell && (!viaOwnedStore || nextStore) && stepGateOk)
                    return true;

                var state = (p.B, nextStore, stepGateOk);
                if (visited.Add(state))
                    queue.Enqueue(state);
            }
        }

        return false;
    }
}
