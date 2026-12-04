using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Per-tick identity state + topology snapshot (retaining ordered parcel queues per cell).</summary>
public sealed record VesselIdTickSnapshot(
    int Tick,
    IReadOnlyList<VesselIdMachineState> States,
    IReadOnlyList<int> Jumps,
    IReadOnlyList<VesselTypedMachineTopology> Topology,
    IReadOnlyList<IReadOnlyList<VesselCellDiscipline>> Disciplines);

/// <summary>Complete W-identity pressure, unit-transfer, typed-trace, and snapshot bundle.</summary>
public sealed record VesselIdPressureTrace(
    VesselTypedPressureTrace TypedTrace,
    IReadOnlyList<VesselIdTransfer> UnitTransfers,
    IReadOnlyList<VesselIdPressureDetail> IdentityDetails,
    IReadOnlyList<VesselIdTickSnapshot> IdSnapshots,
    IReadOnlyList<VesselIdRefusal> IdentityRefusals,
    bool DelegatedToTyped);

/// <summary>Read-only structured W-identity pressure &amp; transfer recorder.
/// All-Bag scenes delegate directly to frozen M3a <see cref="VesselTypedPressure.Record"/> unless
/// <c>forceGeneral: true</c> is requested (used by Suite I1 to prove bit-identical parity of the general executor!).</summary>
public static class VesselIdPressure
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
        bool SrcIsOrdered,
        int? FailGateIndex,
        VesselGate? FailGate,
        int? FailGateSupport,
        bool FailGateFormalSocket,
        int? FailRecruitIndex,
        VesselGate? FailRecruitGate,
        int? FailRecruitSupport);

    private readonly record struct RefusalKey(int Kind, int Machine, int Index, int OwnerMachine, int OwnerCell);

    public static VesselIdPressureTrace Record(
        IReadOnlyList<VesselIdMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        bool forceGeneral = false)
    {
        var all = edits ?? [];

        // Fast-path delegation for all-Bag worlds (unless forceGeneral parity check is requested!)
        if (!forceGeneral && machines.All(m => !m.HasAnyOrderedCell))
        {
            var localIssues = VesselIdMachine.ValidateWorld(machines);
            if (localIssues.Count == 0)
            {
                var typedOnly = machines.Select(m => m.Typed).ToList();
                var tt = VesselTypedPressure.Record(typedOnly, ticks, all);
                var delegSnaps = tt.Snapshots.Select(s => new VesselIdTickSnapshot(
                    s.Tick,
                    s.States.Select(st => new VesselIdMachineState(st, Enumerable.Range(0, st.Scalar.N.Length).Select(_ => new List<VesselParcel>()).ToArray())).ToList(),
                    s.Jumps,
                    s.Topology,
                    s.Topology.Select(tp => (IReadOnlyList<VesselCellDiscipline>)Enumerable.Repeat(VesselCellDiscipline.Bag, tp.Cap.Count).ToArray()).ToList()
                )).ToList();

                // Audit Agy H2: expand delegated TypedTransfers into unit-level anonymous (0 -> 0) VesselIdTransfer records!
                var delegUnits = new List<VesselIdTransfer>();
                var arrOrd = new Dictionary<(int Tick, int Dm, int Dc), int>();
                var extOrd = new Dictionary<(int Tick, int Sm, int Sc), int>();
                foreach (var tr in tt.TypedTransfers)
                {
                    var step = tr.SignedFlow >= 0 ? 1 : -1;
                    for (var u = 0; u < tr.Amount; u++)
                    {
                        var aKey = (tr.Tick, tr.DstOwnerMachine, tr.DstOwnerCell);
                        arrOrd.TryGetValue(aKey, out var ao);
                        arrOrd[aKey] = ao + 1;

                        var eKey = (tr.Tick, tr.SrcOwnerMachine, tr.SrcOwnerCell);
                        extOrd.TryGetValue(eKey, out var eo);
                        extOrd[eKey] = eo + 1;

                        delegUnits.Add(new VesselIdTransfer(
                            tr.Tick, tr.PipeMachine, tr.Pipe,
                            tr.SrcOwnerMachine, tr.SrcOwnerCell, tr.SrcLocalKind,
                            tr.DstOwnerMachine, tr.DstOwnerCell, tr.DstLocalKind,
                            step, SrcParcelId: 0, DstParcelId: 0, ArrivalOrdinal: ao,
                            tr.Coarsened, IdErased: false, ExitOrdinal: eo));
                    }
                }
                return new VesselIdPressureTrace(tt, delegUnits, [], delegSnaps, [], DelegatedToTyped: true);
            }
        }

        var baseTemplates = machines.Select(m => m.Typed.ToVessel3Base()).ToList();
        var worldRevision = VesselProject.WorldRevisionOf(baseTemplates, ticks >= 0 ? ticks : 0, all);

        if (ticks < 0)
        {
            var emptyTyped = new VesselTypedPressureTrace(
                new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.OutOfHorizon, null, null, 0, 0, 0),
                [], [], [], 0, 0, [], false);
            return new VesselIdPressureTrace(emptyTyped, [], [], [], [], DelegatedToTyped: false);
        }

        var copy = machines.Select(m => m.Clone()).ToList();
        var initIssues = VesselIdMachine.ValidateWorld(copy);
        if (initIssues.Count > 0)
        {
            var typedIssues = initIssues
                .Select(i => new VesselTypedRefusal(i.Machine, i.SlotOrPipe, i.Kind == VesselIdRefusalKind.TypedRefusal ? i.TypedKind : VesselTypedRefusalKind.Structural, i.DetailA, i.DetailB))
                .ToList();
            var emptyTyped = new VesselTypedPressureTrace(
                new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.None, null, null, 0, 0, 0),
                [], [], [], 0, 0, typedIssues, false);
            return new VesselIdPressureTrace(emptyTyped, [], [], [], initIssues, DelegatedToTyped: false);
        }

        for (var i = 0; i < all.Count; i++)
        {
            var te = all[i];
            if (te.AtTick < 0 || te.AtTick > ticks)
            {
                var emptyTyped = new VesselTypedPressureTrace(
                    new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.OutOfHorizon, i, te.AtTick, 0, 0, 0),
                    [], [], [], 0, 0, [], false);
                return new VesselIdPressureTrace(emptyTyped, [], [], [], [], DelegatedToTyped: false);
            }
            if (te.MachineIndex < 0 || te.MachineIndex >= copy.Count)
            {
                var emptyTyped = new VesselTypedPressureTrace(
                    new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.EditRefused, i, te.AtTick, 0, 0, 0),
                    [], [], [], 0, 0, [], false);
                return new VesselIdPressureTrace(emptyTyped, [], [], [], [], DelegatedToTyped: false);
            }
        }

        int? Apply(int tick, VesselIdWorld? liveWorld)
        {
            for (var i = 0; i < all.Count; i++)
            {
                var te = all[i];
                if (te.AtTick != tick) continue;
                if (!VesselIdEdits.TryApply(copy[te.MachineIndex], te.Edit, out _, liveWorld, te.MachineIndex, scope: copy))
                    return i;
            }
            return null;
        }

        if (Apply(0, null) is int bad0)
        {
            var emptyTyped = new VesselTypedPressureTrace(
                new VesselPressureTrace([], [], ticks, worldRevision, VesselTraceRefusalKind.EditRefused, bad0, 0, 0, 0, 0),
                [], [], [], 0, 0, [], false);
            return new VesselIdPressureTrace(emptyTyped, [], [], [], [], DelegatedToTyped: false);
        }

        var world = new VesselIdWorld(copy);
        world.Init();

        var events = new List<VesselPressure>();
        var coreTransfers = new List<VesselAcceptedTransfer>();
        var typedTransfers = new List<VesselTypedAcceptedTransfer>();
        var unitTransfers = new List<VesselIdTransfer>();
        var typedDetails = new List<VesselTypedPressureDetail>();
        var idDetails = new List<VesselIdPressureDetail>();
        var typedSnaps = new List<VesselTypedTickSnapshot>(ticks + 1);
        var idSnaps = new List<VesselIdTickSnapshot>(ticks + 1);

        var seenWorldRefusals = new HashSet<RefusalKey>();
        var seenOpenSkips = new HashSet<RefusalKey>();
        var seenDanglingCells = new HashSet<RefusalKey>();
        var seenTypedRefusals = new HashSet<VesselTypedRefusal>();
        var allTypedRefusals = new List<VesselTypedRefusal>();
        var seenIdRefusals = new HashSet<VesselIdRefusal>();
        var allIdRefusals = new List<VesselIdRefusal>();
        var anyQuantumCapped = false;

        var (ts0, is0) = CaptureSnapshots(0, world, copy);
        typedSnaps.Add(ts0);
        idSnaps.Add(is0);
        CollectSkipEvents(world, 0, events, typedDetails, seenWorldRefusals, seenOpenSkips, seenDanglingCells, seenTypedRefusals, allTypedRefusals, seenIdRefusals, allIdRefusals);
        CollectJoinContradictions(copy, 0, events);

        for (var t = 1; t <= ticks; t++)
        {
            if (Apply(t, world) is int badT)
            {
                var partialTyped = new VesselTypedPressureTrace(
                    new VesselPressureTrace(events, coreTransfers, ticks, worldRevision, VesselTraceRefusalKind.EditRefused, badT, t,
                        seenWorldRefusals.Count, seenOpenSkips.Count, seenDanglingCells.Count),
                    typedTransfers, typedDetails, typedSnaps, world.CoreRefusedCount, world.CoreUnboundCount, allTypedRefusals, anyQuantumCapped);
                return new VesselIdPressureTrace(partialTyped, unitTransfers, idDetails, idSnaps, allIdRefusals, DelegatedToTyped: false);
            }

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
            var typedCopies = copy.Select(x => x.Typed).ToList();

            for (var mi = 0; mi < copy.Count; mi++)
            {
                var tm = copy[mi].Typed;
                var m = tm.Template;
                var st = copy[mi].State!.Typed.Scalar;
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
                        pre[mi][k] = new PrePipeInfo(effectiveActive, skipped, false, 0, null, null, null, 0, false,
                            null, null, null, false, failRecruitIdx, failRecruitGate, failRecruitSupport);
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
                    var srcIsOrdered = false;
                    if (gated && step != 0)
                    {
                        var (a, b) = VesselMachine.Ends(p, step);
                        srcGid = world.GlobalCell(mi, a);
                        dstGid = world.GlobalCell(mi, b);
                        var dir = VesselTypedWorld.CompilePipeDirection(typedCopies, mi, k, a, b, world.Gid);
                        srcEffMask = dir.Valid ? dir.SrcEffectiveMask : 0;
                        if (srcGid is int sg)
                        {
                            outgoingMoves[sg]++;
                            srcIsOrdered = world.DisciplineOf(sg) != VesselCellDiscipline.Bag;
                        }
                        if (dstGid is int dg)
                        {
                            incomingMoves[dg]++;
                            if (caps[dg] is int c) dstRoom = c - n0Tot[dg];
                        }
                    }

                    pre[mi][k] = new PrePipeInfo(effectiveActive, skipped, gated, step,
                        srcGid, dstGid, dstRoom, srcEffMask, srcIsOrdered,
                        failIdx, failGate, failSupport, failFormalSocket, null, null, null);
                }
            }

            world.Tick();
            var (tsT, isT) = CaptureSnapshots(t, world, copy);
            typedSnaps.Add(tsT);
            idSnaps.Add(isT);

            if (world.LastTick is { } lt)
            {
                typedTransfers.AddRange(lt.AggregatedTypedTransfers);
                unitTransfers.AddRange(lt.UnitTransfers);
                idDetails.AddRange(lt.IdentityDetails);
                if (lt.QuantumWorkCapped)
                {
                    anyQuantumCapped = true;
                    typedDetails.Add(new VesselTypedPressureDetail(t, -1, null, VesselTypedPressureKind.QuantumWorkCapped, 0, null, null, null, null));
                }
            }

            CollectSkipEvents(world, t, events, typedDetails, seenWorldRefusals, seenOpenSkips, seenDanglingCells, seenTypedRefusals, allTypedRefusals, seenIdRefusals, allIdRefusals);

            // Track pipes that were HeadBlocked/OrderHeld/BlockedByOrder this tick so we do NOT pollute Core ShortAtSource (Claude T3 & M4!)
            var headOrOrderBlockedPipes = new HashSet<(int Mi, int K)>();
            if (world.LastTick is { } lt2)
            {
                foreach (var d in lt2.IdentityDetails)
                    if (d.Kind is VesselIdPressureKind.HeadBlocked or VesselIdPressureKind.OrderHeld or VesselIdPressureKind.BlockedByOrder && d.Pipe is int dp)
                        headOrOrderBlockedPipes.Add((d.Machine, dp));
            }

            for (var mi = 0; mi < copy.Count; mi++)
            {
                var tm = copy[mi].Typed;
                var m = tm.Template;
                var st = copy[mi].State!.Typed.Scalar;
                for (var k = 0; k < m.Pipes.Count; k++)
                {
                    var p = m.Pipes[k];
                    var info = pre[mi][k];
                    if (info.Skipped) continue;

                    if (!info.EffectiveActive)
                    {
                        if (p.Spare)
                        {
                            events.Add(new VesselPressure(t, mi, k, VesselPressureKind.SpareInactive, 0,
                                null, null, null, info.FailRecruitIndex, info.FailRecruitGate?.Ref,
                                info.FailRecruitSupport, info.FailRecruitGate?.Mask, info.FailRecruitGate?.Certain, null, null));
                        }
                        continue;
                    }

                    if (!info.Gated)
                    {
                        var g = info.FailGate!.Value;
                        var kind = info.FailGateFormalSocket ? VesselPressureKind.UnboundFormalSocket : VesselPressureKind.GateClosed;
                        events.Add(new VesselPressure(t, mi, k, kind, 0, null, null, null,
                            info.FailGateIndex, g.Ref, info.FailGateSupport, g.Mask, g.Certain, null, null));
                        continue;
                    }

                    if (info.Step == 0)
                    {
                        events.Add(new VesselPressure(t, mi, k, VesselPressureKind.StepZeroOrAmbiguous, 0,
                            null, null, null, null, null, null, null, null, null, null));
                        continue;
                    }

                    if (st.B[k] > 0)
                    {
                        int? dstMi = null; int? dstCi = null; var rivals = 0;
                        if (info.DstGid is int dg)
                        {
                            (dstMi, dstCi) = world.Cells[dg];
                            rivals = incomingMoves[dg];
                        }
                        var kind = info.DstStartRoom == 0 ? VesselPressureKind.BlockedByRoom
                            : rivals >= 2 ? VesselPressureKind.RoomContested : VesselPressureKind.RoomShort;
                        events.Add(new VesselPressure(t, mi, k, kind, st.B[k], dstMi, dstCi, info.DstStartRoom,
                            null, null, null, null, null, null, null));

                        if (info.DstGid is int dgTyped)
                        {
                            var (dm, dc) = world.Cells[dgTyped];
                            if (copy[dm].Typed.KindCount >= 2)
                            {
                                var (a, b) = VesselMachine.Ends(p, info.Step);
                                var dir = VesselTypedWorld.CompilePipeDirection(typedCopies, mi, k, a, b, world.Gid);
                                var myDstMask = 0;
                                if (dir.Valid)
                                    for (var sk = 0; sk < dir.DstKindOf.Length; sk++)
                                        if (((dir.SrcEffectiveMask >> sk) & 1) != 0 && dir.DstKindOf[sk] >= 0)
                                            myDstMask |= 1 << dir.DstKindOf[sk];
                                var otherKindsMask = 0;
                                for (var dk = 0; dk < n0Vec[dgTyped].Length; dk++)
                                    if (((myDstMask >> dk) & 1) == 0 && n0Vec[dgTyped][dk] > 0)
                                        otherKindsMask |= 1 << dk;
                                if (world.LastTick is not null && world.LastTick.AcceptedIntoCellByKind.TryGetValue(dgTyped, out var accByK))
                                    for (var dk = 0; dk < accByK.Length; dk++)
                                        if (((myDstMask >> dk) & 1) == 0 && accByK[dk] > 0)
                                            otherKindsMask |= 1 << dk;
                                if (otherKindsMask != 0)
                                {
                                    typedDetails.Add(new VesselTypedPressureDetail(
                                        t, mi, k, VesselTypedPressureKind.RoomTakenByOtherKind, st.B[k],
                                        dm, dc, myDstMask, otherKindsMask));
                                }
                            }
                        }
                    }

                    // Audit Claude T3: do NOT emit Core ShortAtSource when an ordered pipe was HeadBlocked or BlockedByOrder!
                    if (st.D[k] > 0 && !headOrOrderBlockedPipes.Contains((mi, k)))
                    {
                        int? srcMi = null; int? srcCi = null; var outRivals = 0;
                        if (info.SrcGid is int sg)
                        {
                            (srcMi, srcCi) = world.Cells[sg];
                            outRivals = outgoingMoves[sg];
                        }
                        var kind = outRivals >= 2 ? VesselPressureKind.SourceContested : VesselPressureKind.ShortAtSource;
                        events.Add(new VesselPressure(t, mi, k, kind, st.D[k], srcMi, srcCi, null,
                            null, null, null, null, null, null, null));

                        if (info.SrcGid is int sgTyped && n0Vec[sgTyped].Length >= 2)
                        {
                            var maskedTotal = 0; var otherMask = 0;
                            for (var sk = 0; sk < n0Vec[sgTyped].Length; sk++)
                            {
                                if (((info.SrcEffectiveMask >> sk) & 1) != 0) maskedTotal += n0Vec[sgTyped][sk];
                                else if (n0Vec[sgTyped][sk] > 0) otherMask |= 1 << sk;
                            }
                            if (maskedTotal == 0 && otherMask != 0)
                            {
                                typedDetails.Add(new VesselTypedPressureDetail(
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
                        coreTransfers.Add(new VesselAcceptedTransfer(t, mi, k, srcM, srcC, dstM, dstC, st.F[k], amt));
                    }
                }
            }

            CollectJoinContradictions(copy, t, events);
        }

        var coreTrace = new VesselPressureTrace(events, coreTransfers, ticks, worldRevision,
            VesselTraceRefusalKind.None, null, null, seenWorldRefusals.Count, seenOpenSkips.Count, seenDanglingCells.Count);
        var fullTypedTrace = new VesselTypedPressureTrace(
            coreTrace, typedTransfers, typedDetails, typedSnaps,
            world.CoreRefusedCount, world.CoreUnboundCount, allTypedRefusals, anyQuantumCapped);

        return new VesselIdPressureTrace(fullTypedTrace, unitTransfers, idDetails, idSnaps, allIdRefusals, DelegatedToTyped: false);
    }

    private static (VesselTypedTickSnapshot Typed, VesselIdTickSnapshot Id) CaptureSnapshots(
        int tick,
        VesselIdWorld world,
        List<VesselIdMachine> machines)
    {
        var tStates = new VesselTypedMachineState[machines.Count];
        var iStates = new VesselIdMachineState[machines.Count];
        var jumps = new int[machines.Count];
        var topo = new VesselTypedMachineTopology[machines.Count];
        var discs = new IReadOnlyList<VesselCellDiscipline>[machines.Count];

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var im = machines[mi];
            var tm = im.Typed;
            var m = tm.Template;
            iStates[mi] = im.State!.Clone();
            tStates[mi] = iStates[mi].Typed;
            jumps[mi] = im.Jumps;
            discs[mi] = im.CellDisciplines.ToArray();

            var resolved = new Dictionary<int, (int, int)?>(m.Proxy.Count);
            foreach (var (ci, _) in m.Proxy)
            {
                var gid = world.GlobalCell(mi, ci);
                resolved[ci] = gid is int g ? world.Cells[g] : null;
            }
            topo[mi] = new VesselTypedMachineTopology(
                tm.KindCount, [.. m.Cap], new Dictionary<int, VesselEndpoint>(m.Proxy),
                tm.ProxyKindMaps.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone()),
                resolved, [.. m.Sockets], m.Marks.Count, m.Goals.Count);
        }

        return (new VesselTypedTickSnapshot(tick, tStates, jumps, topo),
            new VesselIdTickSnapshot(tick, iStates, jumps, topo, discs));
    }

    private static void CollectJoinContradictions(IReadOnlyList<VesselIdMachine> machines, int tick, List<VesselPressure> events)
    {
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi].Typed.Template;
            var st = machines[mi].State!.Typed.Scalar;
            for (var j = 0; j < m.Joins.Count; j++)
            {
                if (st.A[j] == 0)
                    events.Add(new VesselPressure(tick, mi, null, VesselPressureKind.JoinContradiction, 0,
                        null, null, null, null, null, null, null, null, null, j));
            }
        }
    }

    private static void CollectSkipEvents(
        VesselIdWorld world,
        int tick,
        List<VesselPressure> events,
        List<VesselTypedPressureDetail> details,
        HashSet<RefusalKey> seenWorldRefusals,
        HashSet<RefusalKey> seenOpenSkips,
        HashSet<RefusalKey> seenDanglingCells,
        HashSet<VesselTypedRefusal> seenTypedRefusals,
        List<VesselTypedRefusal> allTypedRefusals,
        HashSet<VesselIdRefusal> seenIdRefusals,
        List<VesselIdRefusal> allIdRefusals)
    {
        for (var mi = 0; mi < world.Machines.Count; mi++)
        {
            var m = world.Machines[mi].Typed.Template;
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
            var m = world.Machines[mi].Typed.Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                for (var endIdx = 0; endIdx < 2; endIdx++)
                {
                    var c = endIdx == 0 ? p.A : p.B;
                    if (!m.Proxy.TryGetValue(c, out var ep)) continue;
                    var gid = world.Gid.TryGetValue((mi, c), out var g) ? g : null;
                    if (gid is null)
                    {
                        var added = skippedHere.Add((mi, k));
                        if (ep.Formal)
                        {
                            if (added)
                            {
                                seenOpenSkips.Add(new RefusalKey(2, mi, k, mi, c));
                                events.Add(new VesselPressure(tick, mi, k, VesselPressureKind.UnboundFormalProxy, 0,
                                    mi, c, null, null, null, null, null, null, null, null));
                            }
                        }
                        else if (added)
                        {
                            events.Add(new VesselPressure(tick, mi, k, VesselPressureKind.SkippedDangling, 0,
                                mi, c, null, null, null, null, null, null, null, null));
                        }
                    }
                    else
                    {
                        if (!takers.TryGetValue(gid.Value, out var list)) takers[gid.Value] = list = [];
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
                    events.Add(new VesselPressure(tick, mi, k, VesselPressureKind.SkippedContested, 0,
                        ownerM, ownerC, null, null, null, null, null, null, first, null));
                }
            }
        }

        foreach (var tr in world.TypedRefusals)
        {
            if (!seenTypedRefusals.Add(tr)) continue;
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
                details.Add(new VesselTypedPressureDetail(tick, tr.Machine ?? -1, tr.SlotOrPipe, pk, 0, null, null, tr.DetailA, tr.DetailB));
        }
        foreach (var ir in world.IdRefusals)
            if (seenIdRefusals.Add(ir)) allIdRefusals.Add(ir);
    }
}
