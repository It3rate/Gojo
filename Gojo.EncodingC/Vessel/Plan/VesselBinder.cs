using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>Diff-as-constraint anchor extractor and static domain-independent binding source.
/// Resolves unmet goal terms and physical pressures to structural anchors (recursing through
/// sockets up to 3 hops) and generates bounded, TryEdit-safe candidate bindings strictly from
/// the current fork's structure and cross-case sensitivity diffs.</summary>
public sealed class VesselStaticBindingSource : IVesselBindingSource
{
    public const int MaxSocketHops = 3;

    /// <summary>Optional pre-recording meter (M2.0 B1 fix) charged before sensitivity recordings.</summary>
    public IVesselReplayMeter? Meter { get; set; }

    public VesselStaticBindingSource(IVesselReplayMeter? meter = null) => Meter = meter;

    /// <summary>Extracts prioritized structural anchors from a non-Reached certificate's unmet terms
    /// and blocking pressures.</summary>
    public static IReadOnlyList<VesselAnchor> ExtractAnchors(
        IReadOnlyList<VesselMachine> postZeroMachines,
        VesselPathCertificate cert,
        VesselPhysicalGoal goal)
    {
        var anchors = new List<VesselAnchor>();
        var seen = new HashSet<(VesselAnchorKind, int, int?, int?, int?, int?)>();

        void Add(VesselAnchor a)
        {
            var key = (a.Kind, a.Machine, a.Cell, a.Pipe, a.WantMask, a.FirstFailTick);
            if (seen.Add(key))
                anchors.Add(a);
        }

        for (var ti = 0; ti < cert.Goal.Terms.Count; ti++)
        {
            var td = cert.Goal.Terms[ti];
            if (td.Status == VesselTermStatus.Met)
                continue;
            var gc = goal.Cases[td.CaseIndex];
            var clause = gc.Clauses[td.ClauseIndex];
            var pressure = td.CaseIndex < cert.Pressures.Count ? cert.Pressures[td.CaseIndex] : null;

            switch (clause)
            {
                case VesselCountClause cc:
                {
                    var (ownerM, ownerC) = ResolveCellOwner(postZeroMachines, cc.Lane.Machine, cc.Lane.Ref.Index);
                    if (td.GapDirection == VesselWords.Bit(VesselWords.After))
                    {
                        Add(new VesselAnchor(VesselAnchorKind.CellInflow, ownerM, ownerC, null, td.FirstFailTick, null, [], [], td.CaseIndex));
                    }
                    else if (td.GapDirection == VesselWords.Bit(VesselWords.Before))
                    {
                        Add(new VesselAnchor(VesselAnchorKind.CellOutflow, ownerM, ownerC, null, td.FirstFailTick, null, [], [], td.CaseIndex));
                    }
                    else
                    {
                        Add(new VesselAnchor(VesselAnchorKind.CellInflow, ownerM, ownerC, null, td.FirstFailTick, null, [], [], td.CaseIndex));
                        Add(new VesselAnchor(VesselAnchorKind.CellOutflow, ownerM, ownerC, null, td.FirstFailTick, null, [], [], td.CaseIndex));
                    }
                    break;
                }

                case VesselWordClause wc:
                {
                    ResolveRefToAnchors(postZeroMachines, wc.Lane.Machine, wc.Lane.Ref, wc.WantMask, td.GapDirection, td.FirstFailTick, td.CaseIndex, pressure, 0, Add);
                    break;
                }

                case VesselFlowTerm ft:
                {
                    var isInto = ft.Direction == VesselWords.Bit(VesselWords.After);
                    var needMore = td.GapDirection == VesselWords.Bit(VesselWords.After);
                    if (needMore)
                    {
                        if (isInto)
                        {
                            Add(new VesselAnchor(
                                ft.CounterpartOwners.Count > 0 ? VesselAnchorKind.FlowOrigin : VesselAnchorKind.CellInflow,
                                ft.Machine, ft.Cell, null, td.FirstFailTick, null, ft.CounterpartOwners, ft.PipeOwners, td.CaseIndex));
                        }
                        else
                        {
                            Add(new VesselAnchor(
                                ft.PipeOwners.Count > 0 ? VesselAnchorKind.FlowAgency : VesselAnchorKind.CellOutflow,
                                ft.Machine, ft.Cell, null, td.FirstFailTick, null, ft.CounterpartOwners, ft.PipeOwners, td.CaseIndex));
                        }
                    }
                    else
                    {
                        // Exceeded MaxAccepted (e.g. forbidden direct pull from M0.c0 by M1, or unwanted return flow)
                        if (pressure is not null)
                        {
                            foreach (var tr in pressure.Transfers)
                            {
                                if (tr.Tick < ft.Window.First || tr.Tick > ft.Window.Last)
                                    continue;
                                var matchCell = isInto
                                    ? (tr.DstOwnerMachine == ft.Machine && (ft.Cell is null || tr.DstOwnerCell == ft.Cell))
                                    : (tr.SrcOwnerMachine == ft.Machine && (ft.Cell is null || tr.SrcOwnerCell == ft.Cell));
                                var matchPipeOwner = ft.PipeOwners.Count == 0 || ft.PipeOwners.Contains(tr.PipeMachine);
                                if (matchCell && matchPipeOwner)
                                {
                                    Add(new VesselAnchor(
                                        VesselAnchorKind.PipeDisable, tr.PipeMachine, null, tr.Pipe, tr.Tick, null,
                                        ft.CounterpartOwners, ft.PipeOwners, td.CaseIndex));
                                }
                            }
                        }
                    }
                    break;
                }

                case VesselExpectationGoalClause ec:
                {
                    if (ec.Contract.Test.Lane >= 0 && ec.Contract.Test.Lane < ec.Projection.Lanes.Count)
                    {
                        var lr = ec.Projection.Lanes[ec.Contract.Test.Lane];
                        ResolveRefToAnchors(postZeroMachines, lr.Machine, lr.Ref, ec.Contract.Test.YesMask, td.GapDirection, td.FirstFailTick, td.CaseIndex, pressure, 0, Add);
                    }
                    break;
                }

                case VesselPhaseGoalClause pc:
                {
                    if (pc.Contract.Occurrence.Lane >= 0 && pc.Contract.Occurrence.Lane < pc.Projection.Lanes.Count)
                    {
                        var lr = pc.Projection.Lanes[pc.Contract.Occurrence.Lane];
                        ResolveRefToAnchors(postZeroMachines, lr.Machine, lr.Ref, pc.Contract.Occurrence.YesMask, VesselWords.Bit(VesselWords.After), td.FirstFailTick, td.CaseIndex, pressure, 0, Add);
                    }
                    break;
                }
            }
        }

        // Also surface open-slot anchors directly from pressures
        for (var ci = 0; ci < cert.Pressures.Count; ci++)
        {
            var pr = cert.Pressures[ci];
            if (pr is null)
                continue;
            foreach (var ev in pr.Events)
            {
                if (ev.Kind is VesselPressureKind.UnboundFormalProxy or VesselPressureKind.UnboundFormalSocket)
                {
                    Add(new VesselAnchor(VesselAnchorKind.OpenSlot, ev.Machine, ev.OwnerCell, ev.Pipe, ev.Tick, null, [], [], ci));
                }
            }
        }

        return anchors;
    }

    private static void ResolveRefToAnchors(
        IReadOnlyList<VesselMachine> machines,
        int mi,
        VesselRef r,
        int wantMask,
        int gapDir,
        int? failTick,
        int caseIdx,
        VesselPressureTrace? pressure,
        int depth,
        Action<VesselAnchor> add)
    {
        if (depth > MaxSocketHops || mi < 0 || mi >= machines.Count)
            return;
        var m = machines[mi];

        switch (r.Kind)
        {
            case VesselRefKind.Cell:
            {
                var (om, oc) = ResolveCellOwner(machines, mi, r.Index);
                var kind = gapDir == VesselWords.Bit(VesselWords.Before)
                    ? VesselAnchorKind.CellOutflow
                    : VesselAnchorKind.CellInflow;
                add(new VesselAnchor(kind, om, oc, null, failTick, wantMask, [], [], caseIdx));
                break;
            }

            case VesselRefKind.Landmark:
            {
                if (r.Index < 0 || r.Index >= m.Marks.Count)
                    return;
                var mk = m.Marks[r.Index];
                if (mk.Kind == VesselMarkKind.Read && mk.Atom is { Length: > 1 } && int.TryParse(mk.Atom[1..], out var idx))
                {
                    var atomKind = mk.Atom[0];
                    if (atomKind == 'n')
                    {
                        var (om, oc) = ResolveCellOwner(machines, mi, idx);
                        var atBits = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);
                        var wantsLess = (wantMask & VesselWords.Bit(VesselWords.Before)) != 0
                            || ((wantMask & atBits) != 0 && (wantMask & VesselWords.Bit(VesselWords.After)) == 0);
                        var wantsMore = (wantMask & VesselWords.Bit(VesselWords.After)) != 0
                            || ((wantMask & atBits) != 0 && (wantMask & VesselWords.Bit(VesselWords.Before)) == 0);
                        if (wantsLess || gapDir == VesselWords.Bit(VesselWords.Before))
                        {
                            // Need cell count to stay low or decrease -> either drain cell OR condition/disable incoming pipe
                            add(new VesselAnchor(VesselAnchorKind.CellOutflow, om, oc, null, failTick, wantMask, [], [], caseIdx));
                            // Any pipe feeding (om, oc) that fired in this case is a condition/disable candidate!
                            if (pressure is not null)
                            {
                                foreach (var tr in pressure.Transfers)
                                {
                                    if (tr.DstOwnerMachine == om && tr.DstOwnerCell == oc)
                                    {
                                        add(new VesselAnchor(VesselAnchorKind.PipeCondition, tr.PipeMachine, null, tr.Pipe, tr.Tick, wantMask, [], [], caseIdx));
                                        add(new VesselAnchor(VesselAnchorKind.PipeDisable, tr.PipeMachine, null, tr.Pipe, tr.Tick, wantMask, [], [], caseIdx));
                                    }
                                }
                            }
                        }
                        if (wantsMore || gapDir == VesselWords.Bit(VesselWords.After))
                        {
                            add(new VesselAnchor(VesselAnchorKind.CellInflow, om, oc, null, failTick, wantMask, [], [], caseIdx));
                        }
                    }
                    else if (atomKind is 't' or 'f')
                    {
                        var wantsMore = gapDir != VesselWords.Bit(VesselWords.Before) && (wantMask & VesselWords.Bit(VesselWords.After)) != 0;
                        add(new VesselAnchor(
                            wantsMore ? VesselAnchorKind.PipeEnable : VesselAnchorKind.PipeDisable,
                            mi, null, idx, failTick, wantMask, [], [], caseIdx));
                        if (!wantsMore)
                            add(new VesselAnchor(VesselAnchorKind.PipeCondition, mi, null, idx, failTick, wantMask, [], [], caseIdx));
                    }
                }
                else if (mk.PathCell is int pc)
                {
                    var (om, oc) = ResolveCellOwner(machines, mi, pc);
                    add(new VesselAnchor(VesselAnchorKind.CellInflow, om, oc, null, failTick, wantMask, [], [], caseIdx));
                }
                break;
            }

            case VesselRefKind.Socket:
            {
                if (r.Index < 0 || r.Index >= m.Sockets.Count)
                    return;
                var ep = m.Sockets[r.Index];
                if (ep.Formal)
                {
                    add(new VesselAnchor(VesselAnchorKind.OpenSlot, mi, null, null, failTick, wantMask, [], [], caseIdx));
                    return;
                }
                if (ep.Peer >= 0 && ep.Peer < machines.Count && ep.Lane >= 0 && ep.Lane < machines[ep.Peer].Port.Count)
                {
                    var peer = machines[ep.Peer];
                    var peerWant = peer.Orient == m.Orient ? wantMask : VesselWords.Reorient(wantMask);
                    var peerDir = peer.Orient == m.Orient ? gapDir : VesselWords.Reorient(gapDir);
                    ResolveRefToAnchors(machines, ep.Peer, peer.Port[ep.Lane], peerWant, peerDir, failTick, caseIdx, pressure, depth + 1, add);
                }
                break;
            }

            case VesselRefKind.Goal:
            {
                if (r.Index >= 0 && r.Index < m.Goals.Count)
                {
                    var g = m.Goals[r.Index];
                    ResolveRefToAnchors(machines, mi, g.Ref, g.Want, gapDir, failTick, caseIdx, pressure, depth + 1, add);
                }
                break;
            }
        }
    }

    public IEnumerable<VesselSkeletonBinding> Candidates(
        VesselAnchor anchor,
        IReadOnlyList<VesselMachine> postZeroMachines,
        VesselPathCertificate currentCert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        IReadOnlySet<int>? allowedActors)
    {
        bool ActorAllowed(int mi) => allowedActors is null || allowedActors.Contains(mi);
        var results = new List<VesselSkeletonBinding>();
        var dedup = new HashSet<string>(StringComparer.Ordinal);

        void Emit(VesselSkeletonBinding? b)
        {
            if (b is null || b.Edits.Count == 0)
                return;
            if (!VesselSkeletons.IsAllowedInRegime(b.EditClass, regime))
                return;
            foreach (var e in b.Edits)
            {
                if (!ActorAllowed(e.MachineIndex))
                    return;
                if (VesselCertify.IsFiatAction(e.Edit))
                    return;
            }
            var key = string.Join(";", b.Edits.Select(e => $"{e.MachineIndex}@{e.AtTick}:{e.Edit}"));
            if (dedup.Add(key))
                results.Add(b);
        }

        var liveTicks = WitnessedTicks(anchor, currentCert, goal.Ticks);

        switch (anchor.Kind)
        {
            case VesselAnchorKind.PipeEnable:
                EmitPipeEnable(postZeroMachines, anchor, regime, liveTicks, Emit);
                break;

            case VesselAnchorKind.PipeDisable:
                EmitPipeDisable(postZeroMachines, anchor, currentCert, goal, regime, liveTicks, Emit, Meter);
                break;

            case VesselAnchorKind.PipeCondition:
                EmitPipeCondition(postZeroMachines, anchor, currentCert, goal, regime, Emit, Meter);
                break;

            case VesselAnchorKind.CellInflow:
                EmitCellInflow(postZeroMachines, anchor, currentCert, goal, regime, liveTicks, Emit);
                break;

            case VesselAnchorKind.CellOutflow:
                EmitCellOutflow(postZeroMachines, anchor, currentCert, goal, regime, liveTicks, Emit);
                break;

            case VesselAnchorKind.FlowOrigin:
                EmitFlowOrigin(postZeroMachines, anchor, currentCert, regime, liveTicks, Emit);
                break;

            case VesselAnchorKind.FlowAgency:
                EmitFlowAgency(postZeroMachines, anchor, regime, Emit);
                break;

            case VesselAnchorKind.OpenSlot:
                EmitOpenSlot(postZeroMachines, anchor, regime, liveTicks, Emit);
                break;
        }

        return results;
    }

    private static IReadOnlyList<int> WitnessedTicks(VesselAnchor anchor, VesselPathCertificate cert, int horizon)
    {
        var set = new SortedSet<int> { 1 };
        // For PipeDisable / cutting a draining pipe on relapse, include the exact fail/transfer ticks.
        // For enabling a dormant pipe with zero prior transfers, tick 1 is the earliest live actuation point.
        var hasTransfers = anchor.CaseIndex < cert.Pressures.Count
            && cert.Pressures[anchor.CaseIndex] is { Transfers.Count: > 0 };
        if (hasTransfers && anchor.FirstFailTick is int ft)
        {
            if (ft >= 1 && ft <= horizon) set.Add(ft);
            if (ft - 1 >= 1 && ft - 1 <= horizon) set.Add(ft - 1);
        }
        if (hasTransfers && anchor.CaseIndex < cert.Pressures.Count && cert.Pressures[anchor.CaseIndex] is { } pr)
        {
            foreach (var tr in pr.Transfers)
            {
                if (tr.Tick >= 1 && tr.Tick <= horizon)
                    set.Add(tr.Tick);
                if (tr.Tick + 1 >= 1 && tr.Tick + 1 <= horizon)
                    set.Add(tr.Tick + 1);
                if (set.Count >= 5)
                    break;
            }
        }
        return [.. set];
    }

    private static void EmitPipeEnable(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselRegime regime,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit)
    {
        if (anchor.Pipe is not int pk || anchor.Machine < 0 || anchor.Machine >= machines.Count)
            return;
        var m = machines[anchor.Machine];
        if (pk < 0 || pk >= m.Pipes.Count)
            return;
        var p = m.Pipes[pk];
        if (!p.Active)
        {
            if (regime == VesselRegime.Live)
            {
                foreach (var t in liveTicks)
                    emit(new VesselSkeletonBinding("S1:recruit", VesselEditClass.Actuate, [new VesselTimedEdit(anchor.Machine, t, $"recruit {pk}")]));
            }
            else
            {
                emit(new VesselSkeletonBinding("S1:recruit@0", VesselEditClass.Actuate, [new VesselTimedEdit(anchor.Machine, 0, $"recruit {pk}")]));
            }
        }
        if (regime == VesselRegime.Repair && p.Gates.Count > 0)
        {
            emit(new VesselSkeletonBinding("S8:ungate", VesselEditClass.Rewire, [new VesselTimedEdit(anchor.Machine, 0, $"ungate {pk}")]));
        }
    }

    private static void EmitPipeDisable(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit,
        IVesselReplayMeter? meter)
    {
        if (anchor.Pipe is not int pk || anchor.Machine < 0 || anchor.Machine >= machines.Count)
            return;
        var m = machines[anchor.Machine];
        if (pk < 0 || pk >= m.Pipes.Count)
            return;
        var p = m.Pipes[pk];
        if (p.Active)
        {
            if (regime == VesselRegime.Live)
            {
                foreach (var t in liveTicks)
                    emit(new VesselSkeletonBinding("S2:cut", VesselEditClass.Actuate, [new VesselTimedEdit(anchor.Machine, t, $"cut {pk}")]));
            }
            else
            {
                emit(new VesselSkeletonBinding("S2:cut@0", VesselEditClass.Actuate, [new VesselTimedEdit(anchor.Machine, 0, $"cut {pk}")]));
            }
        }

        // In Repair mode, if a pipe must be prevented from pulling directly from a peer cell,
        // retargeting it to another exported cell on the same peer (e.g. a newly created handoff cell) is also admissible!
        if (regime == VesselRegime.Repair && p.Active)
        {
            var (srcOwnerM, srcOwnerC) = ResolveCellOwner(machines, anchor.Machine, p.A);
            if (srcOwnerM != anchor.Machine)
            {
                var peer = machines[srcOwnerM];
                for (var c = 0; c < peer.Cap.Count; c++)
                {
                    if (c == srcOwnerC || peer.Proxy.ContainsKey(c) || peer.Cap[c] is null)
                        continue;
                    emit(VesselSkeletons.BuildCrossMachineRoute(
                        machines, srcOwnerM, c, anchor.Machine, pk, p.B, pipeTargetsOwnerCell: false));
                }
            }
            // Also try conditioning on sensitivity words in multi-case goals
            EmitPipeCondition(machines, anchor, cert, goal, regime, emit, meter);
        }
    }

    private static void EmitPipeCondition(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit,
        IVesselReplayMeter? meter)
    {
        if (regime != VesselRegime.Repair || anchor.Pipe is not int pk)
            return;
        if (anchor.Machine < 0 || anchor.Machine >= machines.Count)
            return;
        var m = machines[anchor.Machine];
        if (pk < 0 || pk >= m.Pipes.Count)
            return;

        // Multi-case sensitivity scan using Core VesselDiff.Between over published word lanes of all machines!
        var positiveCase = -1;
        for (var ci = 0; ci < goal.Cases.Count; ci++)
        {
            if (ci != anchor.CaseIndex)
            {
                positiveCase = ci;
                break;
            }
        }
        if (positiveCase < 0)
            return;

        var wordLanes = new List<VesselLaneRef>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var pm = machines[mi];
            for (var li = 0; li < pm.Port.Count; li++)
            {
                if (pm.Port[li].Kind != VesselRefKind.Cell)
                    wordLanes.Add(new VesselLaneRef(mi, pm.Port[li]));
            }
        }
        if (wordLanes.Count == 0)
            return;

        var sensProj = new VesselProjection(wordLanes);
        if (meter is not null && !meter.TryReserve(2, goal.Ticks > 0 ? goal.Ticks : 1))
            return;
        var posTrace = RecordCaseWithProjection(machines, goal.Cases[positiveCase], sensProj, goal.Ticks);
        var negTrace = RecordCaseWithProjection(machines, goal.Cases[anchor.CaseIndex], sensProj, goal.Ticks);
        if (posTrace.RefusalKind != VesselTraceRefusalKind.None || negTrace.RefusalKind != VesselTraceRefusalKind.None)
            return;

        var scanLimit = anchor.FirstFailTick is int ft && ft <= goal.Ticks ? ft : goal.Ticks;
        var seenPeerWords = new HashSet<(int, VesselRef, int)>();
        for (var t = 0; t <= scanLimit; t++)
        {
            var diff = VesselDiff.Between(negTrace, t, posTrace, t);
            for (var i = 0; i < diff.Lanes.Count; i++)
            {
                var ld = diff.Lanes[i];
                if (ld.Disposition != VesselDiffDisposition.Changed || ld.Refinement != VesselWordRefinement.None)
                    continue;
                if (ld.After is not { Open: false } posVal || posVal.Value.IsCell)
                    continue;
                var wantMask = posVal.Value.Value;
                if (wantMask == 0 || wantMask == VesselWords.AllMask)
                    continue;

                var lr = wordLanes[i];
                if (!seenPeerWords.Add((lr.Machine, lr.Ref, wantMask)))
                    continue;

                if (lr.Machine == anchor.Machine)
                {
                    var setText = VesselSkeletons.FormatGateSet(wantMask);
                    emit(new VesselSkeletonBinding("S7:local-gate", VesselEditClass.Rewire,
                        [new VesselTimedEdit(anchor.Machine, 0, $"gate {pk} {VesselSkeletons.FormatPortRef(lr.Ref)}:{setText}")]));
                }
                else
                {
                    // Conjoin gate AND replace-gate variants
                    emit(VesselSkeletons.BuildCrossMachineWordGate(
                        machines, lr.Machine, lr.Ref, anchor.Machine, pk, wantMask, replaceExisting: false));
                    if (m.Pipes[pk].Gates.Count > 0)
                    {
                        emit(VesselSkeletons.BuildCrossMachineWordGate(
                            machines, lr.Machine, lr.Ref, anchor.Machine, pk, wantMask, replaceExisting: true));
                    }
                }
            }
        }
    }

    private static void EmitCellInflow(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit)
    {
        if (anchor.Cell is not int targetCell)
            return;

        // 1. Existing pipes targeting (anchor.Machine, targetCell)
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                var (dstM, dstC) = ResolveCellOwner(machines, mi, p.B);
                if (dstM != anchor.Machine || dstC != targetCell)
                    continue;
                if (!p.Active)
                {
                    if (regime == VesselRegime.Live)
                    {
                        foreach (var t in liveTicks)
                            emit(new VesselSkeletonBinding("S1:recruit-in", VesselEditClass.Actuate, [new VesselTimedEdit(mi, t, $"recruit {k}")]));
                    }
                    else
                    {
                        emit(new VesselSkeletonBinding("S1:recruit-in@0", VesselEditClass.Actuate, [new VesselTimedEdit(mi, 0, $"recruit {k}")]));
                    }
                }
                else if (regime == VesselRegime.Repair && p.Gates.Count > 0)
                {
                    emit(new VesselSkeletonBinding("S8:ungate-in", VesselEditClass.Rewire, [new VesselTimedEdit(mi, 0, $"ungate {k}")]));
                }
            }
        }

        // 2. Active outflow pipes draining (anchor.Machine, targetCell) -> cutting them preserves custody (e.g. Lending -> Giving, C-Exterior relapse!)
        var pr = anchor.CaseIndex < cert.Pressures.Count ? cert.Pressures[anchor.CaseIndex] : null;
        if (pr is not null)
        {
            var drainingPipes = new HashSet<(int, int)>();
            foreach (var tr in pr.Transfers)
            {
                if (tr.SrcOwnerMachine == anchor.Machine && tr.SrcOwnerCell == targetCell)
                    drainingPipes.Add((tr.PipeMachine, tr.Pipe));
            }
            foreach (var (pm, pk) in drainingPipes)
            {
                if (regime == VesselRegime.Live)
                {
                    foreach (var t in liveTicks)
                        emit(new VesselSkeletonBinding("S2:cut-drain", VesselEditClass.Actuate, [new VesselTimedEdit(pm, t, $"cut {pk}")]));
                }
                else
                {
                    emit(new VesselSkeletonBinding("S2:cut-drain@0", VesselEditClass.Actuate, [new VesselTimedEdit(pm, 0, $"cut {pk}")]));
                }
            }
        }

        if (regime != VesselRegime.Repair)
            return;

        // 3. Repair: add a local pipe into targetCell (or into a proxy of targetCell on a peer machine, e.g. Giving -> Lending return pipe!)
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            int? localDst = null;
            if (mi == anchor.Machine)
            {
                localDst = targetCell;
            }
            else
            {
                foreach (var (ci, ep) in m.Proxy)
                {
                    if (!ep.Formal && ep.Peer == anchor.Machine
                        && ep.Lane >= 0 && ep.Lane < machines[anchor.Machine].Port.Count
                        && machines[anchor.Machine].Port[ep.Lane] == new VesselRef(VesselRefKind.Cell, targetCell))
                    {
                        if (m.Pipes.Any(p => p.A == ci || p.B == ci))
                        {
                            localDst = ci;
                            break;
                        }
                    }
                }
            }
            if (localDst is not int dst)
                continue;

            for (var src = 0; src < m.Cap.Count; src++)
            {
                if (src == dst || m.Proxy.ContainsKey(src) || m.Cap[src] is null)
                    continue;
                if (m.Pipes.Any(p => p.Active && p.A == src && p.B == dst))
                    continue;

                // Try ungated add AND gated on any existing landmark that fires after t0 (e.g. hold clock L1:+)
                emit(new VesselSkeletonBinding("S4:add-local", VesselEditClass.Rewire,
                    [new VesselTimedEdit(mi, 0, $"add {src}-{dst} 1")]));
                for (var li = 0; li < m.Marks.Count; li++)
                {
                    emit(new VesselSkeletonBinding("S4:add-gated", VesselEditClass.Rewire,
                        [new VesselTimedEdit(mi, 0, $"add {src}-{dst} 1 ?L{li}:+")]));
                }
            }
        }
    }

    private static void EmitCellOutflow(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit)
    {
        if (anchor.Cell is not int srcCell)
            return;

        // 1. Existing pipes draining (anchor.Machine, srcCell)
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                var (srcM, srcC) = ResolveCellOwner(machines, mi, p.A);
                if (srcM != anchor.Machine || srcC != srcCell)
                    continue;
                if (!p.Active)
                {
                    if (regime == VesselRegime.Live)
                    {
                        foreach (var t in liveTicks)
                            emit(new VesselSkeletonBinding("S1:recruit-out", VesselEditClass.Actuate, [new VesselTimedEdit(mi, t, $"recruit {k}")]));
                    }
                    else
                    {
                        emit(new VesselSkeletonBinding("S1:recruit-out@0", VesselEditClass.Actuate, [new VesselTimedEdit(mi, 0, $"recruit {k}")]));
                    }
                }
                else if (regime == VesselRegime.Repair && p.Gates.Count > 0)
                {
                    emit(new VesselSkeletonBinding("S8:ungate-out", VesselEditClass.Rewire, [new VesselTimedEdit(mi, 0, $"ungate {k}")]));
                }
            }
        }

        // 2. Cutting/conditioning pipes that feed into (anchor.Machine, srcCell) if it rose too high
        var pr = anchor.CaseIndex < cert.Pressures.Count ? cert.Pressures[anchor.CaseIndex] : null;
        if (pr is not null)
        {
            foreach (var tr in pr.Transfers)
            {
                if (tr.DstOwnerMachine == anchor.Machine && tr.DstOwnerCell == srcCell)
                {
                    if (regime == VesselRegime.Live)
                    {
                        foreach (var t in liveTicks)
                            emit(new VesselSkeletonBinding("S2:cut-inflow", VesselEditClass.Actuate, [new VesselTimedEdit(tr.PipeMachine, t, $"cut {tr.Pipe}")]));
                    }
                    else
                    {
                        emit(new VesselSkeletonBinding("S2:cut-inflow@0", VesselEditClass.Actuate, [new VesselTimedEdit(tr.PipeMachine, 0, $"cut {tr.Pipe}")]));
                    }
                }
            }
        }

        if (regime != VesselRegime.Repair)
            return;

        // 3. Repair: add a local drain pipe from srcCell to an existing free cell / exterior on anchor.Machine
        var owner = machines[anchor.Machine];
        for (var dst = 0; dst < owner.Cap.Count; dst++)
        {
            if (dst == srcCell || owner.Proxy.ContainsKey(dst))
                continue;
            if (owner.Cap[dst] is int cap && owner.InitialN[dst] >= cap)
                continue;
            if (owner.Pipes.Any(p => p.Active && p.A == srcCell && p.B == dst))
                continue;
            emit(new VesselSkeletonBinding("S4:add-drain", VesselEditClass.Rewire,
                [new VesselTimedEdit(anchor.Machine, 0, $"add {srcCell}-{dst} 1")]));
        }

        // 4. Repair: S5 add a fresh handoff cell + pipe out of srcCell
        var newCell = owner.Cap.Count;
        emit(new VesselSkeletonBinding("S5:fresh-handoff", VesselEditClass.Rewire, [
            new VesselTimedEdit(anchor.Machine, 0, "cell 1 0"),
            new VesselTimedEdit(anchor.Machine, 0, $"add {srcCell}-{newCell} 1")
        ], StepWeight: 1));
    }

    private static void EmitFlowOrigin(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselRegime regime,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit)
    {
        // First try activating any existing dormant pipes from CounterpartOwners into anchor.Machine
        for (var mi = 0; mi < machines.Count; mi++)
        {
            if (anchor.PipeOwners.Count > 0 && !anchor.PipeOwners.Contains(mi))
                continue;
            var m = machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                var (srcM, _) = ResolveCellOwner(machines, mi, p.A);
                var (dstM, dstC) = ResolveCellOwner(machines, mi, p.B);
                if (dstM == anchor.Machine && (anchor.Cell is null || dstC == anchor.Cell)
                    && (anchor.CounterpartOwners.Count == 0 || anchor.CounterpartOwners.Contains(srcM)))
                {
                    if (!p.Active)
                    {
                        if (regime == VesselRegime.Live)
                        {
                            foreach (var t in liveTicks)
                                emit(new VesselSkeletonBinding("S1:recruit-flow", VesselEditClass.Actuate, [new VesselTimedEdit(mi, t, $"recruit {k}")]));
                        }
                        else
                        {
                            emit(new VesselSkeletonBinding("S1:recruit-flow@0", VesselEditClass.Actuate, [new VesselTimedEdit(mi, 0, $"recruit {k}")]));
                        }
                    }
                }
            }
        }

        if (regime != VesselRegime.Repair)
            return;

        // Repair: route a pipe from an allowed supplier/pipe-owner machine into anchor.Machine (existing or fresh receipt cell!)
        var pr = anchor.CaseIndex < cert.Pressures.Count ? cert.Pressures[anchor.CaseIndex] : null;
        var supplierMachines = anchor.CounterpartOwners.Count > 0
            ? anchor.CounterpartOwners
            : Enumerable.Range(0, machines.Count).Where(i => i != anchor.Machine).ToList();

        foreach (var supM in supplierMachines)
        {
            if (supM < 0 || supM >= machines.Count || supM == anchor.Machine)
                continue;
            if (anchor.PipeOwners.Count > 0 && !anchor.PipeOwners.Contains(supM))
                continue;

            var sm = machines[supM];
            // Retarget any active pipe on supM whose source is owned by supM and whose destination stays internal to supM
            for (var pk = 0; pk < sm.Pipes.Count; pk++)
            {
                var p = sm.Pipes[pk];
                var (srcM, _) = ResolveCellOwner(machines, supM, p.A);
                var (dstM, _) = ResolveCellOwner(machines, supM, p.B);
                if (srcM != supM || dstM != supM)
                    continue;

                // Try routing into anchor.Cell (if specified), or a fresh cell on anchor.Machine, or an existing empty cell on anchor.Machine
                if (anchor.Cell is int explicitCell)
                {
                    emit(VesselSkeletons.BuildCrossMachineRoute(machines, anchor.Machine, explicitCell, supM, pk, p.A, pipeTargetsOwnerCell: true));
                }
                else
                {
                    emit(VesselSkeletons.BuildCrossMachineRoute(machines, anchor.Machine, null, supM, pk, p.A, pipeTargetsOwnerCell: true));
                    var dstMachine = machines[anchor.Machine];
                    for (var c = 0; c < dstMachine.Cap.Count; c++)
                    {
                        if (!dstMachine.Proxy.ContainsKey(c) && dstMachine.Cap[c] is int cap && dstMachine.InitialN[c] < cap)
                            emit(VesselSkeletons.BuildCrossMachineRoute(machines, anchor.Machine, c, supM, pk, p.A, pipeTargetsOwnerCell: true));
                    }
                }
            }

            // Also consider adding a new pipe from an owned stocked cell on supM (or any owned cell if proxy already exists)
            for (var sc = 0; sc < sm.Cap.Count; sc++)
            {
                if (sm.Proxy.ContainsKey(sc) || sm.Cap[sc] is null)
                    continue;
                // If supM already has a taking proxy to (anchor.Machine, anchor.Cell), also try gated local return pipes
                if (anchor.Cell is int ac)
                {
                    foreach (var (ci, ep) in sm.Proxy)
                    {
                        if (!ep.Formal && ep.Peer == anchor.Machine
                            && ep.Lane >= 0 && ep.Lane < machines[anchor.Machine].Port.Count
                            && machines[anchor.Machine].Port[ep.Lane] == new VesselRef(VesselRefKind.Cell, ac)
                            && sm.Pipes.Any(p => p.A == ci || p.B == ci)
                            && sc != ci)
                        {
                            for (var li = 0; li < sm.Marks.Count; li++)
                            {
                                emit(new VesselSkeletonBinding("S4:add-return-gated", VesselEditClass.Rewire,
                                    [new VesselTimedEdit(supM, 0, $"add {sc}-{ci} 1 ?L{li}:+")]));
                            }
                        }
                    }
                }
                if (sm.InitialN[sc] > 0)
                    emit(VesselSkeletons.BuildCrossMachineRoute(machines, anchor.Machine, anchor.Cell, supM, null, sc, pipeTargetsOwnerCell: true));
            }
        }

        // Suppress unused warning on pr while keeping signature uniform
        _ = pr;
    }

    private static void EmitFlowAgency(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit)
    {
        if (regime != VesselRegime.Repair || anchor.Cell is not int srcCell)
            return;

        // Require an active pipe owned by PipeOwners (typically anchor.Machine) draining (anchor.Machine, srcCell)
        var actorM = anchor.PipeOwners.Count > 0 ? anchor.PipeOwners[0] : anchor.Machine;
        if (actorM != anchor.Machine)
            return;

        var m = machines[actorM];
        // Option 1: existing empty owned cell on actorM
        for (var dst = 0; dst < m.Cap.Count; dst++)
        {
            if (dst == srcCell || m.Proxy.ContainsKey(dst) || m.Cap[dst] is null)
                continue;
            if (!m.Pipes.Any(p => p.Active && p.A == srcCell && p.B == dst))
            {
                emit(new VesselSkeletonBinding("S4:agency-local", VesselEditClass.Rewire,
                    [new VesselTimedEdit(actorM, 0, $"add {srcCell}-{dst} 1")]));
            }
        }
        // Option 2: S5 fresh handoff cell + active pipe out of srcCell
        var newCell = m.Cap.Count;
        emit(new VesselSkeletonBinding("S5:agency-handoff", VesselEditClass.Rewire, [
            new VesselTimedEdit(actorM, 0, "cell 1 0"),
            new VesselTimedEdit(actorM, 0, $"add {srcCell}-{newCell} 1")
        ], StepWeight: 1));
    }

    private static void EmitOpenSlot(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselRegime regime,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit)
    {
        var mi = anchor.Machine;
        if (mi < 0 || mi >= machines.Count)
            return;
        var m = machines[mi];
        var tick = regime == VesselRegime.Live ? liveTicks[0] : 0;

        foreach (var (ci, ep) in m.Proxy)
        {
            if (!ep.Formal)
                continue;
            for (var peer = 0; peer < machines.Count; peer++)
            {
                if (peer == mi)
                    continue;
                var pm = machines[peer];
                for (var lane = 0; lane < pm.Port.Count; lane++)
                {
                    if (pm.Port[lane].Kind == VesselRefKind.Cell && !pm.Proxy.ContainsKey(pm.Port[lane].Index))
                    {
                        emit(new VesselSkeletonBinding("S3:plug-proxy", VesselEditClass.Actuate,
                            [new VesselTimedEdit(mi, tick, $"plug c{ci} {peer}.{lane}")],
                            Target: new VesselLaneRef(peer, pm.Port[lane])));
                    }
                }
            }
        }

        for (var j = 0; j < m.Sockets.Count; j++)
        {
            if (!m.Sockets[j].Formal)
                continue;
            for (var peer = 0; peer < machines.Count; peer++)
            {
                if (peer == mi)
                    continue;
                var pm = machines[peer];
                for (var lane = 0; lane < pm.Port.Count; lane++)
                {
                    if (pm.Port[lane].Kind != VesselRefKind.Cell)
                    {
                        emit(new VesselSkeletonBinding("S3:plug-socket", VesselEditClass.Actuate,
                            [new VesselTimedEdit(mi, tick, $"plug K{j} {peer}.{lane}")],
                            Target: new VesselLaneRef(peer, pm.Port[lane])));
                    }
                }
            }
        }
    }

    private static VesselProjectedTrace RecordCaseWithProjection(
        IReadOnlyList<VesselMachine> postZeroMachines,
        VesselGoalCase gc,
        VesselProjection proj,
        int ticks)
    {
        var copy = postZeroMachines.Select(m => m.Clone()).ToList();
        foreach (var pe in gc.Probe)
        {
            if (pe.AtTick == 0)
                VesselEdits.TryApply(copy[pe.MachineIndex], pe.Edit, out _);
        }
        var edits = new List<VesselTimedEdit>();
        foreach (var inertMi in gc.InertMachines)
        {
            for (var pk = 0; pk < copy[inertMi].Pipes.Count; pk++)
                edits.Add(new VesselTimedEdit(inertMi, 0, $"cut {pk}"));
        }
        foreach (var pe in gc.Probe)
        {
            if (pe.AtTick > 0)
                edits.Add(pe);
        }
        return VesselProject.Record(copy, proj, ticks, edits);
    }

    public static (int OwnerMachine, int OwnerCell) ResolveCellOwner(
        IReadOnlyList<VesselMachine> machines,
        int mi,
        int ci)
    {
        if (mi < 0 || mi >= machines.Count)
            return (mi, ci);
        var m = machines[mi];
        if (m.Proxy.TryGetValue(ci, out var ep) && !ep.Formal
            && ep.Peer >= 0 && ep.Peer < machines.Count
            && ep.Lane >= 0 && ep.Lane < machines[ep.Peer].Port.Count
            && machines[ep.Peer].Port[ep.Lane].Kind == VesselRefKind.Cell)
        {
            return (ep.Peer, machines[ep.Peer].Port[ep.Lane].Index);
        }
        return (mi, ci);
    }
}
