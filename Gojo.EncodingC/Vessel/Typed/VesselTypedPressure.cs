using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Typed pressure detail kinds extending Core <see cref="VesselPressureKind"/> without conflating them.</summary>
public enum VesselTypedPressureKind
{
    KindAbsentAtSource,
    RoomTakenByOtherKind,
    UntranslatableKind,
    AmbiguousExteriorSupply,
    UnsupportedTypedCost,
    OneToManyRefused,
    KindCycleConflict,
    QuantumWorkCapped
}

/// <summary>One typed pressure witness paired with Core pressure events.</summary>
public readonly record struct VesselTypedPressureDetail(
    int Tick,
    int Machine,
    int? Pipe,
    VesselTypedPressureKind Kind,
    int Amount,
    int? OwnerMachine,
    int? OwnerCell,
    int? SourceKindMask,
    int? CompetingKindsMask);

/// <summary>Tick-local topology snapshot for one machine so projections and certifiers always read
/// the exact post-edit cells, resolved proxies, and sockets active at tick <c>t</c>.</summary>
public sealed record VesselTypedMachineTopology(
    int KindCount,
    IReadOnlyList<int?> Cap,
    IReadOnlyDictionary<int, VesselEndpoint> Proxy,
    IReadOnlyDictionary<int, int[]> ProxyKindMaps,
    IReadOnlyDictionary<int, (int OwnerMachine, int OwnerCell)?> ResolvedProxyOwners,
    IReadOnlyList<VesselEndpoint> Sockets,
    int MarkCount,
    int GoalCount);

/// <summary>Complete per-tick state and topology snapshot retained for K=1 parity, projection, and certification.</summary>
public sealed record VesselTypedTickSnapshot(
    int Tick,
    IReadOnlyList<VesselTypedMachineState> States,
    IReadOnlyList<int> Jumps,
    IReadOnlyList<VesselTypedMachineTopology> Topology);

/// <summary>Complete typed pressure, transfer, and state trace from a single non-mutating fork run.</summary>
public sealed record VesselTypedPressureTrace(
    VesselPressureTrace CoreTrace,
    IReadOnlyList<VesselTypedAcceptedTransfer> TypedTransfers,
    IReadOnlyList<VesselTypedPressureDetail> Details,
    IReadOnlyList<VesselTypedTickSnapshot> Snapshots,
    int CoreRefusedCount,
    int CoreUnboundCount,
    IReadOnlyList<VesselTypedRefusal> StructuralRefusals,
    bool QuantumWorkCapped);

/// <summary>Read-only structured typed pressure and transfer sampler over a cloned <see cref="VesselTypedWorld"/>.
/// Leaves caller machines untouched and reproduces Core <see cref="VesselPressureRead.Record"/> bit-for-bit at K=1.</summary>
public static class VesselTypedPressure
{
    private readonly record struct PrePipeInfo(
        bool EffectiveActive,
        bool Skipped,
        bool Gated,
        int Step,
        int? SrcGid,
        int? DstGid,
        int? DstStartRoom,
        int SrcEffectiveMask,
        int? FailGateIndex,
        VesselGate? FailGate,
        int? FailGateSupport,
        bool FailGateFormalSocket,
        int? FailRecruitIndex,
        VesselGate? FailRecruitGate,
        int? FailRecruitSupport);

    private readonly record struct RefusalKey(int Kind, int Machine, int Index, int OwnerMachine, int OwnerCell);

    public static VesselTypedPressureTrace Record(
        IReadOnlyList<VesselTypedMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null)
    {
        var all = edits ?? [];
        var baseTemplates = machines.Select(m => m.ToVessel3Base()).ToList();
        var worldRevision = VesselProject.WorldRevisionOf(baseTemplates, ticks >= 0 ? ticks : 0, all);

        if (ticks < 0)
        {
            return new VesselTypedPressureTrace(
                new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.OutOfHorizon, null, null, 0, 0, 0),
                [], [], [], 0, 0, [], false);
        }

        var copy = machines.Select(m => m.Clone()).ToList();

        // Validate local machines before running; refuse cleanly as data before Init/Tick!
        var initIssues = new List<VesselTypedRefusal>();
        for (var mi = 0; mi < copy.Count; mi++)
            initIssues.AddRange(copy[mi].Validate(mi));
        if (initIssues.Count > 0)
        {
            return new VesselTypedPressureTrace(
                new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.None, null, null, 0, 0, 0),
                [], [], [], 0, 0, initIssues, false);
        }

        for (var i = 0; i < all.Count; i++)
        {
            var te = all[i];
            if (te.AtTick < 0 || te.AtTick > ticks)
            {
                return new VesselTypedPressureTrace(
                    new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.OutOfHorizon, i, te.AtTick, 0, 0, 0),
                    [], [], [], 0, 0, initIssues, false);
            }
            if (te.MachineIndex < 0 || te.MachineIndex >= copy.Count)
            {
                return new VesselTypedPressureTrace(
                    new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.EditRefused, i, te.AtTick, 0, 0, 0),
                    [], [], [], 0, 0, initIssues, false);
            }
        }

        int? Apply(int tick, VesselTypedWorld? liveWorld)
        {
            for (var i = 0; i < all.Count; i++)
            {
                var te = all[i];
                if (te.AtTick != tick)
                    continue;
                if (!VesselTypedEdits.TryApply(copy[te.MachineIndex], te.Edit, out _, liveWorld, te.MachineIndex))
                    return i;
            }
            return null;
        }

        if (Apply(0, null) is int bad0)
        {
            return new VesselTypedPressureTrace(
                new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.EditRefused, bad0, 0, 0, 0, 0),
                [], [], [], 0, 0, initIssues, false);
        }

        var world = new VesselTypedWorld(copy);
        world.Init();

        var events = new List<VesselPressure>();
        var coreTransfers = new List<VesselAcceptedTransfer>();
        var typedTransfers = new List<VesselTypedAcceptedTransfer>();
        var details = new List<VesselTypedPressureDetail>();
        var snapshots = new List<VesselTypedTickSnapshot>(ticks + 1);
        var seenWorldRefusals = new HashSet<RefusalKey>();
        var seenOpenSkips = new HashSet<RefusalKey>();
        var seenDanglingCells = new HashSet<RefusalKey>();
        var seenTypedRefusals = new HashSet<VesselTypedRefusal>();
        var allTypedRefusals = new List<VesselTypedRefusal>();
        var anyQuantumCapped = false;

        snapshots.Add(CaptureSnapshot(0, world, copy));
        CollectSkipEvents(world, 0, events, details, seenWorldRefusals, seenOpenSkips, seenDanglingCells, seenTypedRefusals, allTypedRefusals);
        CollectJoinContradictions(copy, 0, events);

        for (var t = 1; t <= ticks; t++)
        {
            if (Apply(t, world) is int badT)
            {
                return new VesselTypedPressureTrace(
                    new VesselPressureTrace(
                        events, coreTransfers, ticks, worldRevision,
                        VesselTraceRefusalKind.EditRefused, badT, t,
                        seenWorldRefusals.Count, seenOpenSkips.Count, seenDanglingCells.Count),
                    typedTransfers, details, snapshots,
                    world.CoreRefusedCount, world.CoreUnboundCount, allTypedRefusals, anyQuantumCapped);
            }

            // Snapshot pre-tick state BEFORE world.Tick() mutates state
            var n0Tot = new int[world.Cells.Count];
            var n0Vec = new int[world.Cells.Count][];
            var caps = new int?[world.Cells.Count];
            for (var g = 0; g < world.Cells.Count; g++)
            {
                n0Tot[g] = world.CountTotal(g);
                n0Vec[g] = (int[])world.CountVec(g).Clone();
                caps[g] = world.CapOf(g);
            }

            var incomingMoves = new int[world.Cells.Count];
            var outgoingMoves = new int[world.Cells.Count];
            var pre = new PrePipeInfo[copy.Count][];

            for (var mi = 0; mi < copy.Count; mi++)
            {
                var tm = copy[mi];
                var m = tm.Template;
                var st = tm.State!.Scalar;
                pre[mi] = new PrePipeInfo[m.Pipes.Count];
                for (var k = 0; k < m.Pipes.Count; k++)
                {
                    var p = m.Pipes[k];
                    var skipped = world.Skip.Contains((mi, k));
                    int? failRecruitIdx = null;
                    VesselGate? failRecruitGate = null;
                    int? failRecruitSupport = null;
                    var willRecruit = false;

                    if (p.Spare && !p.Active && !skipped && p.Recruit is { Count: > 0 })
                    {
                        var allHold = true;
                        for (var ri = 0; ri < p.Recruit.Count; ri++)
                        {
                            var rg = p.Recruit[ri];
                            var sup = m.Word(rg.Ref, st);
                            if (!VesselWords.Holds(sup, rg.Mask, rg.Certain))
                            {
                                allHold = false;
                                failRecruitIdx = ri;
                                failRecruitGate = rg;
                                failRecruitSupport = sup;
                                break;
                            }
                        }
                        willRecruit = allHold;
                    }

                    var effectiveActive = p.Active || willRecruit;
                    if (!effectiveActive || skipped)
                    {
                        pre[mi][k] = new PrePipeInfo(
                            effectiveActive, skipped, false, 0, null, null, null, 0,
                            null, null, null, false,
                            failRecruitIdx, failRecruitGate, failRecruitSupport);
                        continue;
                    }

                    int? failIdx = null;
                    VesselGate? failGate = null;
                    int? failSupport = null;
                    var failFormalSocket = false;
                    for (var gi = 0; gi < p.Gates.Count; gi++)
                    {
                        var gate = p.Gates[gi];
                        var support = m.Word(gate.Ref, st);
                        if (!VesselWords.Holds(support, gate.Mask, gate.Certain))
                        {
                            failIdx = gi;
                            failGate = gate;
                            failSupport = support;
                            failFormalSocket = gate.Ref.Kind == VesselRefKind.Socket
                                && gate.Ref.Index >= 0 && gate.Ref.Index < m.Sockets.Count
                                && m.Sockets[gate.Ref.Index].Formal;
                            break;
                        }
                    }

                    var gated = failIdx is null;
                    var step = gated ? m.Step(p, st) : 0;
                    int? srcGid = null;
                    int? dstGid = null;
                    int? dstRoom = null;
                    var srcEffMask = 0;
                    if (gated && step != 0)
                    {
                        var (a, b) = VesselMachine.Ends(p, step);
                        srcGid = world.GlobalCell(mi, a);
                        dstGid = world.GlobalCell(mi, b);
                        var dir = VesselTypedWorld.CompilePipeDirection(copy, mi, k, a, b, world.Gid);
                        srcEffMask = dir.Valid ? dir.SrcEffectiveMask : 0;
                        if (srcGid is int sg)
                            outgoingMoves[sg]++;
                        if (dstGid is int dg)
                        {
                            incomingMoves[dg]++;
                            if (caps[dg] is int c)
                                dstRoom = c - n0Tot[dg];
                        }
                    }

                    pre[mi][k] = new PrePipeInfo(
                        effectiveActive, skipped, gated, step,
                        srcGid, dstGid, dstRoom, srcEffMask,
                        failIdx, failGate, failSupport, failFormalSocket,
                        null, null, null);
                }
            }

            world.Tick();
            snapshots.Add(CaptureSnapshot(t, world, copy));

            if (world.LastTick is { } lt)
            {
                typedTransfers.AddRange(lt.Transfers);
                if (lt.QuantumWorkCapped)
                {
                    anyQuantumCapped = true;
                    details.Add(new VesselTypedPressureDetail(t, -1, null, VesselTypedPressureKind.QuantumWorkCapped, 0, null, null, null, null));
                }
            }

            CollectSkipEvents(world, t, events, details, seenWorldRefusals, seenOpenSkips, seenDanglingCells, seenTypedRefusals, allTypedRefusals);

            for (var mi = 0; mi < copy.Count; mi++)
            {
                var tm = copy[mi];
                var m = tm.Template;
                var st = tm.State!.Scalar;
                for (var k = 0; k < m.Pipes.Count; k++)
                {
                    var p = m.Pipes[k];
                    var info = pre[mi][k];
                    if (info.Skipped)
                        continue;

                    if (!info.EffectiveActive)
                    {
                        if (p.Spare)
                        {
                            events.Add(new VesselPressure(
                                t, mi, k, VesselPressureKind.SpareInactive, 0,
                                null, null, null,
                                info.FailRecruitIndex,
                                info.FailRecruitGate?.Ref,
                                info.FailRecruitSupport,
                                info.FailRecruitGate?.Mask,
                                info.FailRecruitGate?.Certain,
                                null, null));
                        }
                        continue;
                    }

                    if (!info.Gated)
                    {
                        var g = info.FailGate!.Value;
                        var kind = info.FailGateFormalSocket
                            ? VesselPressureKind.UnboundFormalSocket
                            : VesselPressureKind.GateClosed;
                        events.Add(new VesselPressure(
                            t, mi, k, kind, 0,
                            null, null, null,
                            info.FailGateIndex, g.Ref, info.FailGateSupport, g.Mask, g.Certain,
                            null, null));
                        continue;
                    }

                    if (info.Step == 0)
                    {
                        events.Add(new VesselPressure(
                            t, mi, k, VesselPressureKind.StepZeroOrAmbiguous, 0,
                            null, null, null, null, null, null, null, null, null, null));
                        continue;
                    }

                    if (st.B[k] > 0)
                    {
                        int? dstMi = null;
                        int? dstCi = null;
                        var rivals = 0;
                        if (info.DstGid is int dg)
                        {
                            (dstMi, dstCi) = world.Cells[dg];
                            rivals = incomingMoves[dg];
                        }
                        var kind = info.DstStartRoom == 0
                            ? VesselPressureKind.BlockedByRoom
                            : rivals >= 2
                                ? VesselPressureKind.RoomContested
                                : VesselPressureKind.RoomShort;
                        events.Add(new VesselPressure(
                            t, mi, k, kind, st.B[k],
                            dstMi, dstCi, info.DstStartRoom,
                            null, null, null, null, null, null, null));

                        // Typed detail: RoomTakenByOtherKind when destination held or accepted units of a DIFFERENT kind!
                        if (info.DstGid is int dgTyped)
                        {
                            var (dm, dc) = world.Cells[dgTyped];
                            var dstK = copy[dm].KindCount;
                            if (dstK >= 2)
                            {
                                var (a, b) = VesselMachine.Ends(p, info.Step);
                                var dir = VesselTypedWorld.CompilePipeDirection(copy, mi, k, a, b, world.Gid);
                                var myDstMask = 0;
                                if (dir.Valid)
                                {
                                    for (var sk = 0; sk < dir.DstKindOf.Length; sk++)
                                        if (((dir.SrcEffectiveMask >> sk) & 1) != 0 && dir.DstKindOf[sk] >= 0)
                                            myDstMask |= 1 << dir.DstKindOf[sk];
                                }
                                var otherKindsMask = 0;
                                // Check pre-tick occupants of other kinds in destination cell
                                for (var dk = 0; dk < n0Vec[dgTyped].Length; dk++)
                                    if (((myDstMask >> dk) & 1) == 0 && n0Vec[dgTyped][dk] > 0)
                                        otherKindsMask |= 1 << dk;
                                // Check same-tick accepted units of other kinds into destination cell
                                if (world.LastTick is not null && world.LastTick.AcceptedIntoCellByKind.TryGetValue(dgTyped, out var accByK))
                                {
                                    for (var dk = 0; dk < accByK.Length; dk++)
                                        if (((myDstMask >> dk) & 1) == 0 && accByK[dk] > 0)
                                            otherKindsMask |= 1 << dk;
                                }
                                if (otherKindsMask != 0)
                                {
                                    details.Add(new VesselTypedPressureDetail(
                                        t, mi, k, VesselTypedPressureKind.RoomTakenByOtherKind, st.B[k],
                                        dm, dc, myDstMask, otherKindsMask));
                                }
                            }
                        }
                    }

                    if (st.D[k] > 0)
                    {
                        int? srcMi = null;
                        int? srcCi = null;
                        var outRivals = 0;
                        if (info.SrcGid is int sg)
                        {
                            (srcMi, srcCi) = world.Cells[sg];
                            outRivals = outgoingMoves[sg];
                        }
                        var kind = outRivals >= 2
                            ? VesselPressureKind.SourceContested
                            : VesselPressureKind.ShortAtSource;
                        events.Add(new VesselPressure(
                            t, mi, k, kind, st.D[k],
                            srcMi, srcCi, null,
                            null, null, null, null, null, null, null));

                        // Typed detail: KindAbsentAtSource when masked kinds total 0 while source holds other kinds!
                        if (info.SrcGid is int sgTyped && n0Vec[sgTyped].Length >= 2)
                        {
                            var maskedTotal = 0;
                            var otherMask = 0;
                            for (var sk = 0; sk < n0Vec[sgTyped].Length; sk++)
                            {
                                if (((info.SrcEffectiveMask >> sk) & 1) != 0)
                                    maskedTotal += n0Vec[sgTyped][sk];
                                else if (n0Vec[sgTyped][sk] > 0)
                                    otherMask |= 1 << sk;
                            }
                            if (maskedTotal == 0 && otherMask != 0)
                            {
                                details.Add(new VesselTypedPressureDetail(
                                    t, mi, k, VesselTypedPressureKind.KindAbsentAtSource, st.D[k],
                                    srcMi, srcCi, info.SrcEffectiveMask, otherMask));
                            }
                        }
                    }

                    if (st.F[k] != 0 && info.SrcGid is int sGid && info.DstGid is int dGid)
                    {
                        var (srcM, srcC) = world.Cells[sGid];
                        var (dstM, dstC) = world.Cells[dGid];
                        var amt = st.F[k] < 0 ? -st.F[k] : st.F[k];
                        coreTransfers.Add(new VesselAcceptedTransfer(
                            t, mi, k, srcM, srcC, dstM, dstC, st.F[k], amt));
                    }
                }
            }

            CollectJoinContradictions(copy, t, events);
        }

        var coreTrace = new VesselPressureTrace(
            events, coreTransfers, ticks, worldRevision,
            VesselTraceRefusalKind.None, null, null,
            seenWorldRefusals.Count, seenOpenSkips.Count, seenDanglingCells.Count);

        return new VesselTypedPressureTrace(
            coreTrace, typedTransfers, details, snapshots,
            world.CoreRefusedCount, world.CoreUnboundCount, allTypedRefusals, anyQuantumCapped);
    }

    private static VesselTypedTickSnapshot CaptureSnapshot(int tick, VesselTypedWorld world, List<VesselTypedMachine> machines)
    {
        var states = new VesselTypedMachineState[machines.Count];
        var jumps = new int[machines.Count];
        var topo = new VesselTypedMachineTopology[machines.Count];
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var tm = machines[mi];
            var m = tm.Template;
            states[mi] = tm.State!.Clone();
            jumps[mi] = tm.Jumps;
            var resolved = new Dictionary<int, (int, int)?>(m.Proxy.Count);
            foreach (var (ci, _) in m.Proxy)
            {
                var gid = world.GlobalCell(mi, ci);
                resolved[ci] = gid is int g ? world.Cells[g] : null;
            }
            topo[mi] = new VesselTypedMachineTopology(
                tm.KindCount,
                [.. m.Cap],
                new Dictionary<int, VesselEndpoint>(m.Proxy),
                tm.ProxyKindMaps.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone()),
                resolved,
                [.. m.Sockets],
                m.Marks.Count,
                m.Goals.Count);
        }
        return new VesselTypedTickSnapshot(tick, states, jumps, topo);
    }

    private static void CollectJoinContradictions(
        IReadOnlyList<VesselTypedMachine> machines,
        int tick,
        List<VesselPressure> events)
    {
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi].Template;
            var st = machines[mi].State!.Scalar;
            for (var j = 0; j < m.Joins.Count; j++)
            {
                if (st.A[j] == 0)
                {
                    events.Add(new VesselPressure(
                        tick, mi, null, VesselPressureKind.JoinContradiction, 0,
                        null, null, null, null, null, null, null, null, null, j));
                }
            }
        }
    }

    private static void CollectSkipEvents(
        VesselTypedWorld world,
        int tick,
        List<VesselPressure> events,
        List<VesselTypedPressureDetail> details,
        HashSet<RefusalKey> seenWorldRefusals,
        HashSet<RefusalKey> seenOpenSkips,
        HashSet<RefusalKey> seenDanglingCells,
        HashSet<VesselTypedRefusal> seenTypedRefusals,
        List<VesselTypedRefusal> allTypedRefusals)
    {
        for (var mi = 0; mi < world.Machines.Count; mi++)
        {
            var m = world.Machines[mi].Template;
            foreach (var (ci, ep) in m.Proxy)
            {
                if (!ep.Formal && world.Gid.TryGetValue((mi, ci), out var gid) && gid is null)
                {
                    var key = new RefusalKey(1, mi, ci, ep.Peer, ep.Lane);
                    seenDanglingCells.Add(key);
                    seenWorldRefusals.Add(key);
                }
            }
        }

        var skippedHere = new HashSet<(int Mi, int K)>();
        var takers = new Dictionary<int, List<(int Mi, int K)>>();

        for (var mi = 0; mi < world.Machines.Count; mi++)
        {
            var m = world.Machines[mi].Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                for (var endIdx = 0; endIdx < 2; endIdx++)
                {
                    var c = endIdx == 0 ? p.A : p.B;
                    if (!m.Proxy.TryGetValue(c, out var ep))
                        continue;
                    var gid = world.Gid.TryGetValue((mi, c), out var g) ? g : null;
                    if (gid is null)
                    {
                        var added = skippedHere.Add((mi, k));
                        if (ep.Formal)
                        {
                            if (added)
                            {
                                seenOpenSkips.Add(new RefusalKey(2, mi, k, mi, c));
                                events.Add(new VesselPressure(
                                    tick, mi, k, VesselPressureKind.UnboundFormalProxy, 0,
                                    mi, c, null, null, null, null, null, null, null, null));
                            }
                        }
                        else if (added)
                        {
                            events.Add(new VesselPressure(
                                tick, mi, k, VesselPressureKind.SkippedDangling, 0,
                                mi, c, null, null, null, null, null, null, null, null));
                        }
                    }
                    else
                    {
                        if (!takers.TryGetValue(gid.Value, out var list))
                            takers[gid.Value] = list = [];
                        list.Add((mi, k));
                    }
                }
            }
        }

        foreach (var (g, uses) in takers)
        {
            var first = uses[0].Mi;
            var (ownerM, ownerC) = world.Cells[g];
            foreach (var (mi, k) in uses)
            {
                if (mi != first)
                {
                    skippedHere.Add((mi, k));
                    seenWorldRefusals.Add(new RefusalKey(3, mi, k, ownerM, ownerC));
                    events.Add(new VesselPressure(
                        tick, mi, k, VesselPressureKind.SkippedContested, 0,
                        ownerM, ownerC, null, null, null, null, null, null, first, null));
                }
            }
        }

        // Emit typed structural refusal details (deduplicated & retained across Reresolve!)
        foreach (var tr in world.TypedRefusals)
        {
            if (!seenTypedRefusals.Add(tr))
                continue;
            allTypedRefusals.Add(tr);
            var pkind = tr.Kind switch
            {
                VesselTypedRefusalKind.UntranslatableKind => VesselTypedPressureKind.UntranslatableKind,
                VesselTypedRefusalKind.AmbiguousExteriorSupply => VesselTypedPressureKind.AmbiguousExteriorSupply,
                VesselTypedRefusalKind.UnsupportedTypedCost => VesselTypedPressureKind.UnsupportedTypedCost,
                VesselTypedRefusalKind.OneToManyRefused => VesselTypedPressureKind.OneToManyRefused,
                VesselTypedRefusalKind.KindCycleConflict => VesselTypedPressureKind.KindCycleConflict,
                _ => (VesselTypedPressureKind?)null
            };
            if (pkind is { } pk)
            {
                details.Add(new VesselTypedPressureDetail(
                    tick, tr.Machine ?? -1, tr.SlotOrPipe, pk, 0, null, null, tr.DetailA, tr.DetailB));
            }
        }
    }
}
