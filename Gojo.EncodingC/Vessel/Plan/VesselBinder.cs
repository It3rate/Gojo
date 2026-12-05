using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Readings;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>Diff-as-constraint anchor extractor and static domain-independent binding source.
/// Resolves unmet goal terms and physical pressures to structural anchors (recursing through
/// sockets up to 3 hops) and generates bounded, TryEdit-safe candidate bindings strictly from
/// the current fork's structure and cross-case sensitivity diffs.</summary>
public sealed partial class VesselStaticBindingSource : IVesselBindingSource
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
        var seen = new HashSet<(VesselAnchorKind, int, int?, int?, int?, int?, int?, int?, int?, (int?, int?, VesselRecipePressureKind?))>();

        void Add(VesselAnchor a)
        {
            var key = (a.Kind, a.Machine, a.Cell, a.Pipe, a.WantMask, a.FirstFailTick, a.KindIndex, a.ParcelId, a.ClauseIndex, (a.Socket, a.Recipe, a.RecipePressure));
            if (seen.Add(key))
                anchors.Add(a);
        }

        var unmetCases = new HashSet<int>();
        for (var ti = 0; ti < cert.Goal.Terms.Count; ti++)
            if (cert.Goal.Terms[ti].Status == VesselTermStatus.Unmet)
                unmetCases.Add(cert.Goal.Terms[ti].CaseIndex);

        for (var ti = 0; ti < cert.Goal.Terms.Count; ti++)
        {
            var td = cert.Goal.Terms[ti];
            var isUnmetOrPending = td.Status != VesselTermStatus.Met;
            var isBuriedCandidateInUnmetCase = !isUnmetOrPending && unmetCases.Contains(td.CaseIndex);
            if (!isUnmetOrPending && !isBuriedCandidateInUnmetCase)
                continue;
            var gc = goal.Cases[td.CaseIndex];
            var clause = gc.Clauses[td.ClauseIndex];
            var pressure = td.CaseIndex < cert.Pressures.Count ? cert.Pressures[td.CaseIndex] : null;

            if (isBuriedCandidateInUnmetCase)
            {
                if (clause is VesselParcelAtClause { Present: true } bpa)
                    Add(new VesselAnchor(VesselAnchorKind.BuriedParcel, bpa.Machine, bpa.Cell, null, td.FirstFailTick, null, [], [], td.CaseIndex, ParcelId: bpa.ParcelId, ClauseIndex: td.ClauseIndex));
                else if (clause is VesselParcelDeliveredClause { Expected: true } bpd)
                    Add(new VesselAnchor(VesselAnchorKind.BuriedParcel, bpd.Machine, bpd.Cell, null, td.FirstFailTick, null, bpd.CounterpartOwners, bpd.PipeOwners, td.CaseIndex, ParcelId: bpd.ParcelId, ClauseIndex: td.ClauseIndex));
                continue;
            }

            // Surface V4 typed RoomTakenByOtherKind and identity HeadBlocked anchors directly from pressure details
            if (pressure is not null && td.Status == VesselTermStatus.Unmet)
            {
                foreach (var detail in pressure.TypedDetails)
                {
                    if (detail.Kind == VesselTypedPressureKind.RoomTakenByOtherKind
                        && detail.OwnerMachine is int om && detail.OwnerCell is int oc && detail.CompetingKindsMask is int compMask)
                    {
                        Add(new VesselAnchor(VesselAnchorKind.TypedRoomBlocked, om, oc, null, detail.Tick, compMask, [], [], td.CaseIndex, ClauseIndex: td.ClauseIndex));
                    }
                }
                foreach (var idet in pressure.IdentityDetails)
                {
                    if (idet.Kind == VesselIdPressureKind.HeadBlocked
                        && idet.OwnerMachine is int om && idet.OwnerCell is int oc && idet.BlockingKind is int bk)
                    {
                        Add(new VesselAnchor(VesselAnchorKind.HeadBlocked, om, oc, null, idet.Tick, null, [], [], td.CaseIndex, KindIndex: bk, ParcelId: idet.BlockingParcelId, ClauseIndex: td.ClauseIndex));
                    }
                }
            }

            switch (clause)
            {
                case VesselCountClause cc:
                {
                    var (ownerM, ownerC) = ResolveCellOwner(postZeroMachines, cc.Lane.Machine, cc.Lane.Ref.Index);
                    if (cc.Lane.Kind is int laneKind)
                    {
                        if (cc.Max is int cmx && td.ObservedAmount is int obs && obs > cmx)
                            Add(new VesselAnchor(VesselAnchorKind.TypedContamination, cc.Lane.Machine, cc.Lane.Ref.Index, null, td.FirstFailTick, null, [], [], td.CaseIndex, KindIndex: laneKind, ClauseIndex: td.ClauseIndex));
                        else if (cc.Min is int cmn && (td.ObservedAmount is null || td.ObservedAmount.Value < cmn))
                            Add(new VesselAnchor(VesselAnchorKind.TypedDelivery, cc.Lane.Machine, cc.Lane.Ref.Index, null, td.FirstFailTick, null, [], [], td.CaseIndex, KindIndex: laneKind, ClauseIndex: td.ClauseIndex));
                    }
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
                    if (ft.Kind is int ftKind)
                    {
                        if (ft.MaxAccepted is int mx && td.ObservedAmount is int obs && obs > mx)
                            Add(new VesselAnchor(VesselAnchorKind.TypedContamination, ft.Machine, ft.Cell, null, td.FirstFailTick, null, ft.CounterpartOwners, ft.PipeOwners, td.CaseIndex, KindIndex: ftKind, ClauseIndex: td.ClauseIndex));
                        else if (td.ObservedAmount is null || td.ObservedAmount.Value < ft.MinAccepted)
                            Add(new VesselAnchor(VesselAnchorKind.TypedDelivery, ft.Machine, ft.Cell, null, td.FirstFailTick, null, ft.CounterpartOwners, ft.PipeOwners, td.CaseIndex, KindIndex: ftKind, ClauseIndex: td.ClauseIndex));
                    }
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

                case VesselReadingClause rc when td.Status is VesselTermStatus.Unmet or VesselTermStatus.Unobserved:
                {
                    AddReadingAnchors(postZeroMachines, rc.Reading, td, pressure, Add);
                    break;
                }

                case VesselParcelAtClause pa:
                {
                    if (pa.Present)
                        Add(new VesselAnchor(VesselAnchorKind.BuriedParcel, pa.Machine, pa.Cell, null, td.FirstFailTick, null, [], [], td.CaseIndex, ParcelId: pa.ParcelId, ClauseIndex: td.ClauseIndex));
                    break;
                }

                case VesselParcelDeliveredClause pd:
                {
                    if (pd.Expected)
                        Add(new VesselAnchor(VesselAnchorKind.BuriedParcel, pd.Machine, pd.Cell, null, td.FirstFailTick, null, pd.CounterpartOwners, pd.PipeOwners, td.CaseIndex, ParcelId: pd.ParcelId, ClauseIndex: td.ClauseIndex));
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
                    else if (atomKind is 'x' or 'z' && idx >= 0 && idx < m.Recipes.Count)
                    {
                        var rec = m.Recipes[idx];
                        if (!rec.Active)
                            add(new VesselAnchor(VesselAnchorKind.RecipeBlocked, mi, null, null, failTick, null, [], [], caseIdx, Recipe: idx, RecipePressure: VesselRecipePressureKind.SpareInactive));
                        if (pressure is not null)
                        {
                            var kinds = new HashSet<VesselRecipePressureKind>();
                            foreach (var d in pressure.RecipeDetails)
                            {
                                if (d.Machine != mi || d.Recipe != idx || d.Kind == VesselRecipePressureKind.WorkCapped || !kinds.Add(d.Kind))
                                    continue;
                                add(new VesselAnchor(VesselAnchorKind.RecipeBlocked, mi, d.Cell, null, d.Tick, null, [], [], caseIdx, KindIndex: d.KindIndex, Recipe: idx, RecipePressure: d.Kind));
                            }
                        }
                        foreach (var rg in rec.Gates)
                            ResolveRefToAnchors(machines, mi, rg.Ref, rg.Mask, VesselWords.Bit(VesselWords.After), failTick, caseIdx, pressure, depth + 1, add);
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
                EmitPipeEnable(postZeroMachines, anchor, currentCert, regime, liveTicks, Emit);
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

            case VesselAnchorKind.TypedRoomBlocked:
                EmitTypedRoomBlocked(postZeroMachines, anchor, regime, Emit);
                break;

            case VesselAnchorKind.TypedContamination:
                EmitTypedContamination(postZeroMachines, anchor, currentCert, regime, Emit);
                break;

            case VesselAnchorKind.TypedDelivery:
                EmitTypedDelivery(postZeroMachines, anchor, regime, Emit);
                break;

            case VesselAnchorKind.HeadBlocked:
                EmitHeadBlocked(postZeroMachines, anchor, goal, regime, Emit);
                break;

            case VesselAnchorKind.BuriedParcel:
                EmitBuriedParcel(postZeroMachines, anchor, currentCert, goal, regime, Emit);
                break;

            case VesselAnchorKind.CarrierNotInRegion:
                EmitCarrierNotInRegion(postZeroMachines, anchor, currentCert, liveTicks, Emit);
                break;

            case VesselAnchorKind.ViewOccluded:
                EmitViewOccluded(postZeroMachines, anchor, currentCert, liveTicks, Emit);
                break;

            case VesselAnchorKind.RecipeBlocked:
                EmitRecipeBlocked(postZeroMachines, anchor, currentCert, liveTicks, Emit);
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
        VesselPathCertificate cert,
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
        else if (regime == VesselRegime.Live && p.Gates.Count > 0)
        {
            EmitGateCellsLive(machines, anchor.Machine, p.Gates, FrameOf(cert, anchor), liveTicks, emit, "open-pipe-gate");
        }
        if (regime != VesselRegime.Live && p.Gates.Count > 0)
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

        // In Repair/Staged mode, if a pipe must be prevented from pulling directly from a peer cell,
        // retargeting it to another exported cell on the same peer (e.g. a newly created handoff cell) is also admissible!
        if (regime != VesselRegime.Live && p.Active)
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
        if (regime == VesselRegime.Live || anchor.Pipe is not int pk)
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
                var (_, dstEnd) = Ends(p);
                var (dstM, dstC) = ResolveCellOwner(machines, mi, dstEnd);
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
                else if (regime == VesselRegime.Live && p.Gates.Count > 0)
                {
                    EmitGateCellsLive(machines, mi, p.Gates, FrameOf(cert, anchor), liveTicks, emit, "open-inflow-gate");
                }
                else if (regime != VesselRegime.Live && p.Gates.Count > 0)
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

        if (regime == VesselRegime.Live)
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
                var (srcEnd, _) = Ends(p);
                var (srcM, srcC) = ResolveCellOwner(machines, mi, srcEnd);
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
                else if (regime == VesselRegime.Live && p.Gates.Count > 0)
                {
                    EmitGateCellsLive(machines, mi, p.Gates, FrameOf(cert, anchor), liveTicks, emit, "open-outflow-gate");
                }
                else if (regime != VesselRegime.Live && p.Gates.Count > 0)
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

        if (regime == VesselRegime.Live)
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

        if (regime == VesselRegime.Live)
            return;

        // Repair/Staged: route a pipe from an allowed supplier/pipe-owner machine into anchor.Machine (existing or fresh receipt cell!)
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
        if (regime == VesselRegime.Live || anchor.Cell is not int srcCell)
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

    private const int MaxBuriedDepth = 4;
    private const int MaxStagingCells = 3;

    private static void EmitTypedRoomBlocked(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit)
    {
        if (regime == VesselRegime.Live || anchor.Cell is not int oc || anchor.WantMask is not int compMask)
            return;
        var om = anchor.Machine;
        if (om < 0 || om >= machines.Count)
            return;
        var m = machines[om];
        // (1a) Recruit any existing spare pipe draining a competing kind out of oc
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            if (p.Spare && !p.Active && p.A == oc && (m.GetPipeMask(pk) & compMask) != 0)
                emit(new VesselSkeletonBinding("S1:recruit-typed-drain", VesselEditClass.Actuate, [new VesselTimedEdit(om, 0, $"recruit {pk}")]));
        }
        // (1b) Add a selective #j drain pipe from oc to an existing exterior '*' (preferred) or sink cell on om
        for (var jk = 0; jk < m.KindCount; jk++)
        {
            if (((compMask >> jk) & 1) == 0)
                continue;
            for (var pass = 0; pass < 2; pass++)
            {
                for (var sink = 0; sink < m.Cap.Count; sink++)
                {
                    if (sink == oc || m.Proxy.ContainsKey(sink))
                        continue;
                    var isExt = m.Cap[sink] is null;
                    if (pass == 0 && isExt)
                        emit(new VesselSkeletonBinding("S4:add-typed-drain-ext", VesselEditClass.Rewire, [new VesselTimedEdit(om, 0, $"add {oc}-{sink} 1 #{jk}")]));
                    else if (pass == 1 && !isExt && m.InitialN[sink] < m.Cap[sink]!.Value)
                        emit(new VesselSkeletonBinding("S4:add-typed-drain", VesselEditClass.Rewire, [new VesselTimedEdit(om, 0, $"add {oc}-{sink} 1 #{jk}")]));
                }
            }
        }
    }

    private static void EmitTypedContamination(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit)
    {
        if (regime == VesselRegime.Live || anchor.KindIndex is not int badKind)
            return;
        var trace = anchor.CaseIndex < cert.Pressures.Count ? cert.Pressures[anchor.CaseIndex] : null;
        if (trace is null)
            return;

        // Resolve target if anchor points to a proxy cell
        var targetMachine = anchor.Machine;
        var targetCell = anchor.Cell;
        var resolvedBadKind = badKind;
        if (targetCell is int tcCell && targetMachine >= 0 && targetMachine < machines.Count
            && machines[targetMachine].Proxy.TryGetValue(tcCell, out var ep) && !ep.Formal
            && ep.Peer >= 0 && ep.Peer < machines.Count && ep.Lane >= 0 && ep.Lane < machines[ep.Peer].Port.Count
            && machines[ep.Peer].Port[ep.Lane].Kind == VesselRefKind.Cell)
        {
            if (machines[targetMachine].ProxyKindMaps.TryGetValue(tcCell, out var km) && resolvedBadKind >= 0 && resolvedBadKind < km.Length)
                resolvedBadKind = km[resolvedBadKind];
            targetMachine = ep.Peer;
            targetCell = machines[ep.Peer].Port[ep.Lane].Index;
        }

        foreach (var tr in trace.TypedTransfers)
        {
            if (tr.DstOwnerMachine != targetMachine || tr.DstLocalKind != resolvedBadKind)
                continue;
            if (targetCell is int tc && tr.DstOwnerCell != tc)
                continue;

            var pm = tr.PipeMachine;
            var pk = tr.Pipe;
            if (pm < 0 || pm >= machines.Count || pk < 0 || pk >= machines[pm].Pipes.Count)
                continue;

            var m = machines[pm];
            var localDstCell = tr.SignedFlow >= 0 ? m.Pipes[pk].B : m.Pipes[pk].A;
            var pipeLocalBadK = ResolvePipeLocalKindForDst(m, localDstCell, resolvedBadKind);
            if (pipeLocalBadK < 0 || pipeLocalBadK >= m.KindCount)
                continue;

            var curMask = m.GetPipeMask(pk);
            var narrowed = curMask & ~(1 << pipeLocalBadK);
            if (narrowed != 0 && narrowed != curMask)
                emit(new VesselSkeletonBinding("S11:mask-narrow", VesselEditClass.Rewire, [new VesselTimedEdit(pm, 0, $"mask {pk} {VesselText.FormatMask(narrowed, m.KindCount)}")]));

            for (var jk = 0; jk < m.KindCount; jk++)
            {
                if (jk != pipeLocalBadK && ((curMask >> jk) & 1) != 0)
                    emit(new VesselSkeletonBinding("S11:mask-single", VesselEditClass.Rewire, [new VesselTimedEdit(pm, 0, $"mask {pk} #{jk}")]));
            }

            var srcCell = m.Pipes[pk].A;
            for (var opk = 0; opk < m.Pipes.Count; opk++)
            {
                if (opk == pk) continue;
                var op = m.Pipes[opk];
                if (op.A == srcCell)
                {
                    if (op.Spare && !op.Active)
                        emit(new VesselSkeletonBinding("S1:recruit-diverter", VesselEditClass.Actuate, [new VesselTimedEdit(pm, 0, $"recruit {opk}")]));
                    if (m.GetPipeMask(opk) != (1 << pipeLocalBadK))
                        emit(new VesselSkeletonBinding("S11:mask-diverter", VesselEditClass.Rewire, [new VesselTimedEdit(pm, 0, $"mask {opk} #{pipeLocalBadK}")]));
                }
            }
        }
    }

    private static void EmitTypedDelivery(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit)
    {
        if (regime == VesselRegime.Live || anchor.KindIndex is not int wantKind)
            return;
        var targetMachine = anchor.Machine;
        var targetCell = anchor.Cell;
        var resolvedWant = wantKind;
        if (targetMachine < 0 || targetMachine >= machines.Count)
            return;
        if (targetCell is int tcCell && machines[targetMachine].Proxy.TryGetValue(tcCell, out var ep) && !ep.Formal
            && ep.Peer >= 0 && ep.Peer < machines.Count && ep.Lane >= 0 && ep.Lane < machines[ep.Peer].Port.Count
            && machines[ep.Peer].Port[ep.Lane].Kind == VesselRefKind.Cell)
        {
            if (machines[targetMachine].ProxyKindMaps.TryGetValue(tcCell, out var km) && resolvedWant >= 0 && resolvedWant < km.Length)
                resolvedWant = km[resolvedWant];
            targetMachine = ep.Peer;
            targetCell = machines[ep.Peer].Port[ep.Lane].Index;
        }

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                var matches = false;
                var pipeLocalWant = resolvedWant;
                if (mi == targetMachine && !m.Proxy.ContainsKey(p.B))
                {
                    matches = targetCell is null || p.B == targetCell.Value;
                }
                else if (m.Proxy.TryGetValue(p.B, out var pep) && !pep.Formal && pep.Peer == targetMachine)
                {
                    var peer = machines[targetMachine];
                    if (pep.Lane >= 0 && pep.Lane < peer.Port.Count && peer.Port[pep.Lane].Kind == VesselRefKind.Cell
                        && (targetCell is null || peer.Port[pep.Lane].Index == targetCell.Value))
                    {
                        matches = true;
                        pipeLocalWant = ResolvePipeLocalKindForDst(m, p.B, resolvedWant);
                    }
                }
                if (!matches || pipeLocalWant < 0 || pipeLocalWant >= m.KindCount)
                    continue;
                if (p.Spare && !p.Active)
                    emit(new VesselSkeletonBinding("S1:recruit-typed", VesselEditClass.Actuate, [new VesselTimedEdit(mi, 0, $"recruit {pk}")]));
                if (m.GetPipeMask(pk) != (1 << pipeLocalWant))
                    emit(new VesselSkeletonBinding("S11:mask-typed", VesselEditClass.Rewire, [new VesselTimedEdit(mi, 0, $"mask {pk} #{pipeLocalWant}")]));
            }
        }
    }

    private static int ResolvePipeLocalKindForDst(VesselMachine pipeMachine, int localDstCell, int dstOwnerKind)
    {
        if (!pipeMachine.Proxy.ContainsKey(localDstCell))
            return dstOwnerKind;
        if (!pipeMachine.ProxyKindMaps.TryGetValue(localDstCell, out var map))
            return dstOwnerKind;
        for (var pk = 0; pk < map.Length; pk++)
            if (map[pk] == dstOwnerKind) return pk;
        return -1;
    }

    private static void EmitHeadBlocked(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit)
    {
        if (regime == VesselRegime.Live || anchor.Cell is not int oc || anchor.KindIndex is not int bk)
            return;
        var om = anchor.Machine;
        if (om < 0 || om >= machines.Count)
            return;

        var protectedIds = CollectProtectedParcelIds(goal);
        var blockerProtected = anchor.ParcelId is int bp && protectedIds.Contains(bp);
        var m = machines[om];

        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            if (p.Spare && !p.Active && p.A == oc && ((m.GetPipeMask(pk) >> bk) & 1) != 0)
            {
                if (blockerProtected && !IsIdentityPreservingCell(m, p.B)) continue;
                emit(new VesselSkeletonBinding("S1:recruit-unblock-head", VesselEditClass.Actuate, [new VesselTimedEdit(om, 0, $"recruit {pk}")]));
            }
        }

        int? targetCell = null;
        if (anchor.CaseIndex < goal.Cases.Count && anchor.ClauseIndex is int ci && ci >= 0 && ci < goal.Cases[anchor.CaseIndex].Clauses.Count)
            targetCell = ExtractTargetCell(goal.Cases[anchor.CaseIndex].Clauses[ci], om);

        foreach (var stage in FindStagingCells(m, oc, targetCell, requiredRoom: 1, requireNonErasing: blockerProtected))
            emit(new VesselSkeletonBinding("S4:add-unblock-head", VesselEditClass.Rewire, [new VesselTimedEdit(om, 0, $"add {oc}-{stage} 1 #{bk}")]));
    }

    private static void EmitBuriedParcel(
        IReadOnlyList<VesselMachine> machines,
        VesselAnchor anchor,
        VesselPathCertificate cert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        Action<VesselSkeletonBinding?> emit)
    {
        if (regime == VesselRegime.Repair || anchor.ParcelId is not int tid)
            return;
        if (anchor.CaseIndex < 0 || anchor.CaseIndex >= cert.Pressures.Count || anchor.CaseIndex >= goal.Cases.Count)
            return;
        var trace = cert.Pressures[anchor.CaseIndex];
        if (trace is null || trace.Snapshots.Count == 0)
            return;
        var tmIdx = anchor.Machine;
        if (tmIdx < 0 || tmIdx >= machines.Count)
            return;

        var loc = LocateEarliestBuried(trace, tid);
        if (loc is not { Depth: >= 1 and <= MaxBuriedDepth } buried)
            return;

        var om = buried.Machine;
        var oc = buried.Cell;
        var depth = buried.Depth;
        var stageTick = regime == VesselRegime.Live && buried.AtTick == 0 ? 1 : buried.AtTick;
        var switchTick = (stageTick == 0 ? 1 : stageTick) + depth;
        if (switchTick > goal.Ticks)
            return;

        var m = machines[om];
        var protectedIds = CollectProtectedParcelIds(goal);
        var blockersProtected = buried.BlockerIds.Any(id => id > 0 && protectedIds.Contains(id));

        var snapTick = stageTick < trace.Snapshots.Count ? stageTick : 0;
        var localDstCell = ResolveLocalTargetCell(trace.Snapshots[snapTick], om, tmIdx, anchor.Cell);
        if (localDstCell is not int dstC)
            return;

        static bool PipeLeavesCell(VesselPipe pipe, int cell) =>
            pipe.Use is null ? (!pipe.Neg ? pipe.A == cell : pipe.B == cell) : (pipe.A == cell || pipe.B == cell);
        static int PipeOtherEnd(VesselPipe pipe, int cell) => pipe.A == cell ? pipe.B : pipe.A;

        var extractPipes = new List<int>();
        var activeExitsFromOc = new List<int>();
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            if (!PipeLeavesCell(p, oc)) continue;
            if (p.Active) activeExitsFromOc.Add(pk);
            if (PipeOtherEnd(p, oc) == dstC)
                extractPipes.Add(pk);
        }

        // In VesselCertify, path @0 runs BEFORE probe @0, and at equal ticks t >= 1 path runs BEFORE probe;
        // so probe add/spare strictly BEFORE stageTick AND prior timed path add/spare in (0, stageTick] shift the new staging pipe's index.
        var gc = goal.Cases[anchor.CaseIndex];
        var probeAddedBeforeStage = gc.Probe.Count(e =>
        {
            if (e.MachineIndex != om || e.AtTick >= stageTick) return false;
            var toks = (e.Edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return toks.Length > 0 && toks[0] is "add" or "spare";
        });
        var pathAddedBeforeStage = cert.Path.Steps.Count(e =>
        {
            if (e.MachineIndex != om || e.AtTick <= 0 || e.AtTick > stageTick) return false;
            var toks = (e.Edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return toks.Length > 0 && toks[0] is "add" or "spare";
        });

        // Family 1 (Preferred): existing staging spare / gated pipes leaving oc -> staging cell
        var stagedUsed = 0;
        for (var pk = 0; pk < m.Pipes.Count && stagedUsed < MaxStagingCells; pk++)
        {
            var p = m.Pipes[pk];
            if (!PipeLeavesCell(p, oc)) continue;
            var stageDest = PipeOtherEnd(p, oc);
            if (stageDest == dstC || m.Proxy.ContainsKey(stageDest)) continue;
            var isExt = m.Cap[stageDest] is null;
            if (isExt)
            {
                if (blockersProtected) continue;
            }
            else if (!HasRoom(m, stageDest, depth)) continue;
            if (blockersProtected && !IsIdentityPreservingCell(m, stageDest)) continue;
            if (!p.Spare && p.Gates.Count == 0) continue;

            stagedUsed++;
            var steps = new List<VesselTimedEdit>();
            foreach (var ap in activeExitsFromOc)
                if (ap != pk)
                    steps.Add(new VesselTimedEdit(om, stageTick, $"cut {ap}"));
            if (p.Width > 1)
                steps.Add(new VesselTimedEdit(om, stageTick, $"width {pk} 1"));
            if (p.Spare)
                steps.Add(new VesselTimedEdit(om, stageTick, $"recruit {pk}"));
            else
                steps.Add(new VesselTimedEdit(om, stageTick, $"ungate {pk}"));
            steps.Add(new VesselTimedEdit(om, switchTick, $"cut {pk}"));

            var inactiveSpareExt = extractPipes.Where(epk => m.Pipes[epk].Spare && !m.Pipes[epk].Active).ToList();
            if (inactiveSpareExt.Count > 0)
                steps.Add(new VesselTimedEdit(om, switchTick, $"recruit {inactiveSpareExt[0]}"));
            else
                steps.Add(new VesselTimedEdit(om, switchTick, $"add {oc}-{dstC} 1"));

            var editCls = steps.All(s => VesselSkeletons.ClassifyVerb(s.Edit) == VesselEditClass.Actuate)
                ? VesselEditClass.Actuate
                : VesselEditClass.Rewire;
            emit(new VesselSkeletonBinding("S12:stage-spare", editCls, steps, StepWeight: steps.Count));
        }

        if (regime == VesselRegime.Live)
            return;

        // Family 2 (Licensed retarget / add fallback): up to MaxStagingCells staging cells
        var stages = FindStagingCells(m, oc, dstC, requiredRoom: depth, requireNonErasing: blockersProtected);
        var activeExtracts = extractPipes.Where(epk => m.Pipes[epk].Active).ToList();
        foreach (var stage in stages)
        {
            if (activeExtracts.Count > 0)
            {
                var primary = activeExtracts[0];
                var ep = m.Pipes[primary];
                var steps = new List<VesselTimedEdit>();
                foreach (var ap in activeExitsFromOc)
                    if (ap != primary)
                        steps.Add(new VesselTimedEdit(om, stageTick, $"cut {ap}"));
                if (ep.Width > 1)
                    steps.Add(new VesselTimedEdit(om, stageTick, $"width {primary} 1"));
                var rev = ep.Use is null && ep.Neg;
                steps.Add(new VesselTimedEdit(om, stageTick, rev ? $"retarget {primary} {stage}-{oc}" : $"retarget {primary} {oc}-{stage}"));
                steps.Add(new VesselTimedEdit(om, switchTick, rev ? $"retarget {primary} {dstC}-{oc}" : $"retarget {primary} {oc}-{dstC}"));
                emit(new VesselSkeletonBinding("S12:stage-retarget", VesselEditClass.Rewire, steps, StepWeight: steps.Count));
            }
            else
            {
                var newStageIdx = m.Pipes.Count + probeAddedBeforeStage + pathAddedBeforeStage;
                var steps = new List<VesselTimedEdit>();
                foreach (var ap in activeExitsFromOc)
                    steps.Add(new VesselTimedEdit(om, stageTick, $"cut {ap}"));
                steps.Add(new VesselTimedEdit(om, stageTick, $"add {oc}-{stage} 1"));
                steps.Add(new VesselTimedEdit(om, switchTick, $"cut {newStageIdx}"));
                steps.Add(new VesselTimedEdit(om, switchTick, $"add {oc}-{dstC} 1"));
                emit(new VesselSkeletonBinding("S12:stage-add", VesselEditClass.Rewire, steps, StepWeight: steps.Count));
            }
        }
    }

    private readonly record struct BuriedLocation(int AtTick, int Machine, int Cell, int Depth, List<int> BlockerIds);

    private static BuriedLocation? LocateEarliestBuried(VesselPressureTrace trace, int parcelId)
    {
        for (var t = 0; t < trace.Snapshots.Count; t++)
        {
            var loc = LocateParcelInSnapshot(trace.Snapshots[t], t, parcelId);
            if (loc is { Depth: >= 1 })
                return loc;
        }
        return null;
    }

    private static BuriedLocation? LocateParcelInSnapshot(VesselTickSnapshot snap, int tick, int parcelId)
    {
        for (var mi = 0; mi < snap.States.Count; mi++)
        {
            var st = snap.States[mi];
            var parcels = st.Parcels;
            if (parcels is null) continue;
            var discs = snap.Topology[mi].Disciplines;
            for (var ci = 0; ci < parcels.Length && ci < discs.Count; ci++)
            {
                var disc = discs[ci];
                if (disc == VesselCellDiscipline.Bag) continue;
                var list = parcels[ci];
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i].Id != parcelId) continue;
                    var depth = disc == VesselCellDiscipline.Fifo ? i : list.Count - 1 - i;
                    var blockers = new List<int>(depth);
                    for (var b = 0; b < depth; b++)
                    {
                        var bi = disc == VesselCellDiscipline.Fifo ? b : list.Count - 1 - b;
                        blockers.Add(list[bi].Id);
                    }
                    return new BuriedLocation(tick, mi, ci, depth, blockers);
                }
            }
        }
        return null;
    }

    private static int? ResolveLocalTargetCell(VesselTickSnapshot snap, int ownerMachine, int targetMachine, int? targetCell)
    {
        if (ownerMachine == targetMachine)
            return targetCell;
        if (ownerMachine < 0 || ownerMachine >= snap.Topology.Count)
            return null;
        var topo = snap.Topology[ownerMachine];
        foreach (var (localCell, resolved) in topo.ResolvedProxyOwners)
        {
            if (resolved is { } pair && pair.OwnerMachine == targetMachine
                && (targetCell is null || pair.OwnerCell == targetCell.Value))
            {
                return localCell;
            }
        }
        return null;
    }

    private static List<int> FindStagingCells(
        VesselMachine m,
        int sourceCell,
        int? forbiddenTargetCell,
        int requiredRoom,
        bool requireNonErasing)
    {
        var ordered = new List<int>();
        var bags = new List<int>();
        var exts = new List<int>();
        for (var ci = 0; ci < m.Cap.Count; ci++)
        {
            if (ci == sourceCell || ci == forbiddenTargetCell || m.Proxy.ContainsKey(ci)) continue;
            if (m.Cap[ci] is null)
            {
                if (!requireNonErasing) exts.Add(ci);
                continue;
            }
            if (!HasRoom(m, ci, requiredRoom)) continue;
            if (m.GetDiscipline(ci) != VesselCellDiscipline.Bag) ordered.Add(ci);
            else if (!requireNonErasing) bags.Add(ci);
        }
        return ordered.Concat(bags).Concat(exts).Take(MaxStagingCells).ToList();
    }

    private static bool IsIdentityPreservingCell(VesselMachine m, int cell) =>
        cell >= 0 && cell < m.Cap.Count
        && !m.Proxy.ContainsKey(cell)
        && m.Cap[cell] is not null
        && m.GetDiscipline(cell) != VesselCellDiscipline.Bag;

    private static bool HasRoom(VesselMachine m, int cell, int needed) =>
        cell >= 0 && cell < m.Cap.Count
        && m.Cap[cell] is int cap
        && (cap - m.InitialN[cell]) >= needed;

    private static int? ExtractTargetCell(VesselGoalClause clause, int om) => clause switch
    {
        VesselParcelAtClause pa when pa.Machine == om => pa.Cell,
        VesselParcelDeliveredClause pd when pd.Machine == om => pd.Cell,
        VesselFlowTerm ft when ft.Machine == om => ft.Cell,
        VesselCountClause cc when cc.Lane.Machine == om => cc.Lane.Ref.Index,
        _ => null
    };

    private static HashSet<int> CollectProtectedParcelIds(VesselPhysicalGoal goal)
    {
        var ids = new HashSet<int>();
        foreach (var gc in goal.Cases)
        {
            foreach (var cl in gc.Clauses)
            {
                if (cl is VesselParcelAtClause { Present: true } pa) ids.Add(pa.ParcelId);
                else if (cl is VesselParcelDeliveredClause { Expected: true } pd) ids.Add(pd.ParcelId);
                else if (cl is VesselOrderClause oc)
                {
                    foreach (var eid in oc.ExpectedParcelIds)
                        if (eid > 0) ids.Add(eid);
                }
            }
        }
        return ids;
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
                VesselEdits.TryApply(copy[pe.MachineIndex], pe.Edit, out _, out _, copy, pe.MachineIndex);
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

/// <summary>V5 anchors: a reading used as a goal clause is mined for its V5 roles (region membership, screened view,
/// recipe), and each anchor proposes only declared-mechanism actuations (recruit / cut of existing pipes and recipes).
/// The planner never edits an observer's eyes, mints stock, rewrites a recipe, or attaches a hold to pass a goal.</summary>
public sealed partial class VesselStaticBindingSource
{
    /// <summary>Every tick predicate a reading tree is built from (finite, structural walk; no evaluation).</summary>
    internal static IEnumerable<VesselTickPredicate> PredicatesOf(VesselReading reading)
    {
        switch (reading)
        {
            case VesselHoldsAt h: yield return h.Predicate; break;
            case VesselOccursIn o: yield return o.Predicate; break;
            case VesselPersists p: yield return p.Predicate; break;
            case VesselAlready a: yield return a.Predicate; break;
            case VesselJustOccurred j: yield return j.Predicate; break;
            case VesselInTime i: yield return i.Predicate; break;
            case VesselNot n:
                foreach (var x in PredicatesOf(n.Inner)) yield return x;
                break;
            case VesselAllOf all:
                foreach (var m in all.Members)
                    foreach (var x in PredicatesOf(m)) yield return x;
                break;
            case VesselAnyOf any:
                foreach (var m in any.Members)
                    foreach (var x in PredicatesOf(m)) yield return x;
                break;
            case VesselThen th:
                foreach (var x in PredicatesOf(th.First)) yield return x;
                foreach (var x in PredicatesOf(th.Second)) yield return x;
                break;
        }
    }

    private static void AddReadingAnchors(
        IReadOnlyList<VesselMachine> machines,
        VesselReading reading,
        VesselGoalTermDiff td,
        VesselPressureTrace? pressure,
        Action<VesselAnchor> add)
    {
        foreach (var pred in PredicatesOf(reading))
        {
            switch (pred)
            {
                case VesselInRegion ir:
                {
                    var carrier = ir.ParcelId;
                    if (carrier is null && ir.Subject.Machine >= 0 && ir.Subject.Machine < machines.Count
                        && machines[ir.Subject.Machine].Holds.TryGetValue(ir.Subject.Cell, out var held))
                        carrier = held;
                    if (carrier is not int id)
                        break;
                    var (rm, rc) = ResolveCellOwner(machines, ir.Region.Machine, ir.Region.Cell);
                    add(new VesselAnchor(VesselAnchorKind.CarrierNotInRegion, rm, rc, null, td.FirstFailTick, null, [], [], td.CaseIndex, ParcelId: id, ClauseIndex: td.ClauseIndex));
                    break;
                }
                case VesselViewOccluded vo:
                    add(new VesselAnchor(VesselAnchorKind.ViewOccluded, vo.Machine, null, null, td.FirstFailTick, null, [], [], td.CaseIndex, ClauseIndex: td.ClauseIndex, Socket: vo.Socket));
                    break;
                case VesselSocketWordIn sw:
                    if (IsScreenable(machines, sw.Machine, sw.Socket))
                        add(new VesselAnchor(VesselAnchorKind.ViewOccluded, sw.Machine, null, null, td.FirstFailTick, null, [], [], td.CaseIndex, ClauseIndex: td.ClauseIndex, Socket: sw.Socket));
                    ResolveRefToAnchors(machines, sw.Machine, new VesselRef(VesselRefKind.Socket, sw.Socket), sw.WantMask, td.GapDirection, td.FirstFailTick, td.CaseIndex, pressure, 0, add);
                    break;
                case VesselSocketUnread su when IsScreenable(machines, su.Machine, su.Socket):
                    add(new VesselAnchor(VesselAnchorKind.ViewOccluded, su.Machine, null, null, td.FirstFailTick, null, [], [], td.CaseIndex, ClauseIndex: td.ClauseIndex, Socket: su.Socket));
                    break;
                case VesselRecipeFired or VesselRecipeBlocked:
                {
                    var (fm, fr) = pred switch
                    {
                        VesselRecipeFired f => (f.Machine, f.Recipe),
                        VesselRecipeBlocked b => (b.Machine, b.Recipe),
                        _ => (-1, -1)
                    };
                    if (pressure is null)
                        break;
                    var kinds = new HashSet<VesselRecipePressureKind>();
                    foreach (var d in pressure.RecipeDetails)
                    {
                        if (d.Machine != fm || d.Recipe != fr || d.Kind == VesselRecipePressureKind.WorkCapped || !kinds.Add(d.Kind))
                            continue;
                        add(new VesselAnchor(VesselAnchorKind.RecipeBlocked, fm, d.Cell, null, d.Tick, null, [], [], td.CaseIndex,
                            KindIndex: d.KindIndex, ClauseIndex: td.ClauseIndex, Recipe: fr, RecipePressure: d.Kind));
                    }
                    break;
                }
            }
        }
    }

    private static bool IsScreenable(IReadOnlyList<VesselMachine> machines, int mi, int socket) =>
        mi >= 0 && mi < machines.Count && machines[mi].SocketGates.ContainsKey(socket);

    // ---- emitters --------------------------------------------------------------

    private static (int Src, int Dst) Ends(VesselPipe p) => p.Neg ? (p.B, p.A) : (p.A, p.B);

    /// <summary>Emits a single actuation of pipe <paramref name="k"/> on machine <paramref name="mi"/> at each live tick:
    /// <c>recruit</c> when it is dormant and <paramref name="wantOn"/>, <c>cut</c> when it runs and not <paramref name="wantOn"/>.</summary>
    private static void ActuatePipe(
        IReadOnlyList<VesselMachine> machines, int mi, int k, bool wantOn, IReadOnlyList<int> liveTicks, Action<VesselSkeletonBinding?> emit, string lens)
    {
        var p = machines[mi].Pipes[k];
        if (p.Active == wantOn)
            return;
        var verb = wantOn ? "recruit" : "cut";
        foreach (var t in liveTicks)
            emit(new VesselSkeletonBinding(lens, VesselEditClass.Actuate, [new VesselTimedEdit(mi, t, $"{verb} {k}")]));
    }

    /// <summary>Actuates every declared pipe with a resolved source (<paramref name="fromOwner"/>) or destination
    /// (<paramref name="toOwner"/>) owner cell: dormant ones are recruited when <paramref name="recruit"/>, running ones cut when <paramref name="cut"/>.</summary>
    private static void ActuateTouching(
        IReadOnlyList<VesselMachine> machines,
        (int M, int C)? fromOwner,
        (int M, int C)? toOwner,
        bool recruit,
        bool cut,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit,
        string lens)
    {
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var (s, d) = Ends(m.Pipes[k]);
                var so = ResolveCellOwner(machines, mi, s);
                var dO = ResolveCellOwner(machines, mi, d);
                var hit = (fromOwner is { } f && so == f) || (toOwner is { } t && dO == t);
                if (!hit)
                    continue;
                if (recruit) ActuatePipe(machines, mi, k, wantOn: true, liveTicks, emit, lens);
                if (cut) ActuatePipe(machines, mi, k, wantOn: false, liveTicks, emit, lens);
            }
        }
    }

    private static VesselTickSnapshot? FrameOf(VesselPathCertificate cert, VesselAnchor anchor)
    {
        if (anchor.CaseIndex >= cert.Pressures.Count || cert.Pressures[anchor.CaseIndex] is not { Snapshots.Count: > 0 } pr)
            return null;
        var t = anchor.FirstFailTick is int ft && ft >= 0 && ft < pr.Snapshots.Count ? ft : 0;
        return pr.Snapshots[t];
    }

    /// <summary>Moves a carrier toward a region: recruit a dormant pipe that delivers into the region cell, or one that
    /// takes the carrier out of the cell it currently sits in.</summary>
    private static void EmitCarrierNotInRegion(
        IReadOnlyList<VesselMachine> machines, VesselAnchor anchor, VesselPathCertificate cert, IReadOnlyList<int> liveTicks, Action<VesselSkeletonBinding?> emit)
    {
        if (anchor.Cell is not int rc || anchor.ParcelId is not int id)
            return;
        (int, int)? host = FrameOf(cert, anchor) is { } snap && VesselContainment.ParcelHost(snap, id) is { } h ? (h.Machine, h.Cell) : null;
        ActuateTouching(machines, fromOwner: null, toOwner: (anchor.Machine, rc), recruit: true, cut: false, liveTicks, emit, "carry-into-region");
        if (host is { } hc)
            ActuateTouching(machines, fromOwner: hc, toOwner: null, recruit: true, cut: false, liveTicks, emit, "carry-out-of-host");
    }

    /// <summary>Cells a gate reference depends on: follows Goal references, bounded Socket relays (up to depth 4),
    /// read gauge cells, and membership landmark subject/region/carrier hosts.</summary>
    private static IEnumerable<(int M, int C)> GaugeCells(
        IReadOnlyList<VesselMachine> machines,
        int mi,
        VesselRef gateRef,
        VesselTickSnapshot? frame,
        HashSet<(int, VesselRef)>? visited = null,
        int depth = 0)
    {
        if (depth > 4 || mi < 0 || mi >= machines.Count)
            yield break;
        visited ??= [];
        if (!visited.Add((mi, gateRef)))
            yield break;
        var m = machines[mi];
        if (gateRef.Kind == VesselRefKind.Goal)
        {
            if (gateRef.Index >= 0 && gateRef.Index < m.Goals.Count)
                foreach (var c in GaugeCells(machines, mi, m.Goals[gateRef.Index].Ref, frame, visited, depth + 1))
                    yield return c;
            yield break;
        }
        if (gateRef.Kind == VesselRefKind.Socket)
        {
            if (gateRef.Index >= 0 && gateRef.Index < m.Sockets.Count)
            {
                var sep = m.Sockets[gateRef.Index];
                if (!sep.Formal && sep.Peer >= 0 && sep.Peer < machines.Count && sep.Lane >= 0 && sep.Lane < machines[sep.Peer].Port.Count)
                {
                    foreach (var c in GaugeCells(machines, sep.Peer, machines[sep.Peer].Port[sep.Lane], frame, visited, depth + 1))
                        yield return c;
                }
            }
            yield break;
        }
        if (gateRef.Kind != VesselRefKind.Landmark)
            yield break;
        if (gateRef.Index < 0 || gateRef.Index >= m.Marks.Count)
            yield break;
        var mk = m.Marks[gateRef.Index];
        if (mk.Kind == VesselMarkKind.InRegion && mk.PathCell is int sc && mk.RegionCell is int rc)
        {
            yield return ResolveCellOwner(machines, mi, sc);
            yield return ResolveCellOwner(machines, mi, rc);
            if (m.Holds.TryGetValue(sc, out var id) && frame is not null && VesselContainment.ParcelHost(frame, id) is { } h)
                yield return (h.Machine, h.Cell);
            yield break;
        }
        if (mk.Kind == VesselMarkKind.Read && mk.Atom is { Length: >= 2 } atom)
        {
            if (atom[0] is 'n' or 'm')
            {
                var digits = atom[1..];
                var hash = digits.IndexOf('#');
                if (hash >= 0) digits = digits[..hash];
                if (int.TryParse(digits, out var c))
                    yield return ResolveCellOwner(machines, mi, c);
            }
            else if (atom[0] is 'x' or 'z' && int.TryParse(atom[1..], out var rIdx) && rIdx >= 0 && rIdx < m.Recipes.Count)
            {
                var rec = m.Recipes[rIdx];
                foreach (var term in rec.Inputs)
                    yield return ResolveCellOwner(machines, mi, term.Cell);
                foreach (var term in rec.Outputs)
                    yield return ResolveCellOwner(machines, mi, term.Cell);
                foreach (var rg in rec.Gates)
                    foreach (var c in GaugeCells(machines, mi, rg.Ref, frame, visited, depth + 1))
                        yield return c;
            }
        }
    }

    private static void EmitGateCellsLive(
        IReadOnlyList<VesselMachine> machines,
        int mi,
        IReadOnlyList<VesselGate> gates,
        VesselTickSnapshot? frame,
        IReadOnlyList<int> liveTicks,
        Action<VesselSkeletonBinding?> emit,
        string lens)
    {
        var m = machines[mi];
        foreach (var g in gates)
        {
            foreach (var gc in GaugeCells(machines, mi, g.Ref, frame))
                ActuateTouching(machines, gc, gc, recruit: true, cut: true, liveTicks, emit, lens);
            if (g.Ref.Kind == VesselRefKind.Landmark && g.Ref.Index >= 0 && g.Ref.Index < m.Marks.Count)
            {
                var mk = m.Marks[g.Ref.Index];
                if (mk.Kind == VesselMarkKind.Read && mk.Atom is { Length: >= 2 } atom && atom[0] is 'x' or 'z'
                    && int.TryParse(atom[1..], out var rIdx) && rIdx >= 0 && rIdx < m.Recipes.Count && !m.Recipes[rIdx].Active)
                {
                    foreach (var t in liveTicks)
                        emit(new VesselSkeletonBinding($"{lens}-recipe", VesselEditClass.Actuate, [new VesselTimedEdit(mi, t, $"recruit R{rIdx}")]));
                }
            }
        }
    }

    /// <summary>Changes what screens a socket by actuating the pipes that fill or empty the cells its view gates read
    /// (moving the curtain). Never proposes <c>gate</c>/<c>ungate</c> on the socket itself.</summary>
    private static void EmitViewOccluded(
        IReadOnlyList<VesselMachine> machines, VesselAnchor anchor, VesselPathCertificate cert, IReadOnlyList<int> liveTicks, Action<VesselSkeletonBinding?> emit)
    {
        if (anchor.Socket is not int j || anchor.Machine < 0 || anchor.Machine >= machines.Count)
            return;
        if (!machines[anchor.Machine].SocketGates.TryGetValue(j, out var gates))
            return;
        var frame = FrameOf(cert, anchor);
        foreach (var g in gates)
            foreach (var cell in GaugeCells(machines, anchor.Machine, g.Ref, frame))
                ActuateTouching(machines, cell, cell, recruit: true, cut: true, liveTicks, emit, "move-the-screen");
    }

    /// <summary>Unblocks a recipe by its structured reason: recruit a spare recipe; satisfy its gate by moving what the
    /// gate reads; supply a short input or cut a rival draining it; drain a full cell or cut what fills it.</summary>
    private static void EmitRecipeBlocked(
        IReadOnlyList<VesselMachine> machines, VesselAnchor anchor, VesselPathCertificate cert, IReadOnlyList<int> liveTicks, Action<VesselSkeletonBinding?> emit)
    {
        if (anchor.Recipe is not int r || anchor.Machine < 0 || anchor.Machine >= machines.Count)
            return;
        var m = machines[anchor.Machine];
        if (r < 0 || r >= m.Recipes.Count)
            return;
        var recipe = m.Recipes[r];
        (int, int)? cell = anchor.Cell is int c ? ResolveCellOwner(machines, anchor.Machine, c) : null;
        switch (anchor.RecipePressure)
        {
            case VesselRecipePressureKind.SpareInactive:
                if (!recipe.Active)
                    foreach (var t in liveTicks)
                        emit(new VesselSkeletonBinding("recruit-recipe", VesselEditClass.Actuate, [new VesselTimedEdit(anchor.Machine, t, $"recruit R{r}")]));
                break;
            case VesselRecipePressureKind.GateClosed:
                var frame = FrameOf(cert, anchor);
                foreach (var g in recipe.Gates)
                    foreach (var gc in GaugeCells(machines, anchor.Machine, g.Ref, frame))
                        ActuateTouching(machines, gc, gc, recruit: true, cut: false, liveTicks, emit, "open-recipe-gate");
                break;
            case VesselRecipePressureKind.InputShort:
            case VesselRecipePressureKind.InputContested:
                if (cell is { } ic)
                {
                    ActuateTouching(machines, null, ic, recruit: true, cut: false, liveTicks, emit, "supply-input");
                    ActuateTouching(machines, ic, null, recruit: false, cut: true, liveTicks, emit, "cut-rival");
                }
                break;
            case VesselRecipePressureKind.RoomShort:
                if (cell is { } oc)
                {
                    ActuateTouching(machines, oc, null, recruit: true, cut: false, liveTicks, emit, "drain-room");
                    ActuateTouching(machines, null, oc, recruit: false, cut: true, liveTicks, emit, "stop-filling");
                }
                break;
        }
    }
}
