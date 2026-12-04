using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Classification output of a paired driven vs. driver-inert control run across all slice cases.</summary>
public sealed record VesselSliceClassification(
    VesselAffordance Verdict,
    bool ResponseMet,
    VesselResistCause? Resist,
    IReadOnlyList<VesselCollateral> Collateral,
    VesselAffordanceWitness? Witness,
    bool MeterExhausted,
    int FirstFailingResponseClause)
{
    public bool IdentityErasedInResponse { get; init; }
}

/// <summary>Total collateral classifier separating <see cref="VesselAffordance.Supports"/>,
/// <see cref="VesselAffordance.Resists"/>, <see cref="VesselAffordance.Breaks"/>, and
/// <see cref="VesselAffordance.Untested"/> (no witness) across EVERY case of a paired no-drive control run.</summary>
public static class VesselCollateralClassifier
{
    public static VesselSliceClassification Classify(
        VesselPathCertificate drivenCert,
        VesselPathCertificate controlCert,
        IReadOnlyList<int> responseClauseCounts,
        IReadOnlyList<int> normativeClauseStarts,
        int normativeClauseCount,
        IReadOnlyList<int> protectedClauseStarts,
        int protectedClauseCount,
        IReadOnlyList<VesselLaneRef> normativeClauseSites,
        IReadOnlyList<VesselLaneRef> protectedClauseSites,
        IReadOnlySet<(int Machine, int Pipe)> preDormantSpares,
        IReadOnlySet<(int Machine, int Cell)> bodyExteriors,
        int bodyMachineCount,
        int horizon,
        VesselWitnessScope scope,
        bool readied,
        VesselPathCertificate? recoveryCert = null,
        IReadOnlySet<(int Machine, int Cell)>? recoveryExteriorCells = null,
        VesselPhysicalGoal? drivenGoal = null,
        IReadOnlyList<VesselGoalClause>? protectedClauses = null)
    {
        if (drivenCert.MeterExhausted || controlCert.MeterExhausted || (recoveryCert?.MeterExhausted ?? false))
        {
            return new VesselSliceClassification(
                VesselAffordance.Untested, false, null, [], null, MeterExhausted: true, FirstFailingResponseClause: -1);
        }

        // World refusals, stitch refusals, or open/absent/unobserved terms stay Untested (NEVER Resists or Supports!).
        if (drivenCert.Refusal != VesselTraceRefusalKind.None || controlCert.Refusal != VesselTraceRefusalKind.None)
        {
            return new VesselSliceClassification(
                VesselAffordance.Untested, false, null, [], null, MeterExhausted: false, FirstFailingResponseClause: -1);
        }
        if (recoveryCert is not null && recoveryCert.Refusal != VesselTraceRefusalKind.None)
        {
            return new VesselSliceClassification(
                VesselAffordance.Untested, false, null, [], null, MeterExhausted: false, FirstFailingResponseClause: -1);
        }

        var caseCount = responseClauseCounts.Count;
        var responseMet = true;
        var identityErasedInResponse = false;
        var standingProtectionUnmet = false;
        var anyUnresolved = false;
        var firstFailClause = -1;
        VesselResistCause? resistCause = null;
        var collateral = new List<VesselCollateral>();

        for (var ci = 0; ci < caseCount; ci++)
        {
            var respCount = responseClauseCounts[ci];
            var normStart = normativeClauseStarts[ci];
            var protStart = protectedClauseStarts[ci];

            var drivenPressure = ci < drivenCert.Pressures.Count ? drivenCert.Pressures[ci] : null;
            var controlPressure = ci < controlCert.Pressures.Count ? controlCert.Pressures[ci] : null;

            // 1. Evaluate every response clause on case ci
            for (var ki = 0; ki < respCount; ki++)
            {
                var term = drivenCert.Goal.Terms.FirstOrDefault(t => t.CaseIndex == ci && t.ClauseIndex == ki);
                if (term is null || term.Status is VesselTermStatus.Open or VesselTermStatus.AbsentRole
                    or VesselTermStatus.Refused or VesselTermStatus.Unobserved)
                {
                    anyUnresolved = true;
                    break;
                }
                if (term.Status == VesselTermStatus.Unmet)
                {
                    responseMet = false;
                    if (term.IdentityErased)
                        identityErasedInResponse = true;
                    if (firstFailClause < 0)
                        firstFailClause = ki;
                    if (resistCause is null)
                    {
                        if (term.ExpectationEvidence?.Cause == VesselExpectationCause.DeadlineMissed)
                        {
                            resistCause = VesselResistCause.DeadlineMissed;
                        }
                        else if (IsExcessFlowViolation(drivenGoal, ci, ki, term, drivenPressure))
                        {
                            resistCause = VesselResistCause.ExcessFlow;
                        }
                    }
                }
            }

            if (anyUnresolved)
                break;

            if (!responseMet && resistCause is null)
                resistCause = ExtractResistCause(drivenPressure);

            // 2. Normative clauses: any Unresolved protected/normative read prevents Supports;
            //    Conforming in control + Deviating in driven -> drive-caused NormativeDeviation!
            for (var i = 0; i < normativeClauseCount; i++)
            {
                var idx = normStart + i;
                var cTerm = controlCert.Goal.Terms.FirstOrDefault(t => t.CaseIndex == ci && t.ClauseIndex == idx);
                var dTerm = drivenCert.Goal.Terms.FirstOrDefault(t => t.CaseIndex == ci && t.ClauseIndex == idx);
                if (IsUnresolvedTerm(cTerm) || IsUnresolvedTerm(dTerm))
                {
                    anyUnresolved = true;
                    break;
                }
                if (cTerm!.Status == VesselTermStatus.Met && dTerm!.Status == VesselTermStatus.Unmet)
                {
                    var site = i < normativeClauseSites.Count
                        ? normativeClauseSites[i]
                        : new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0));
                    collateral.Add(new VesselCollateral(
                        VesselBreakKind.NormativeDeviation,
                        site.Machine,
                        site.Ref,
                        dTerm.FirstFailTick ?? dTerm.ExpectationEvidence?.FirstDeviationTick ?? 0));
                }
            }

            if (anyUnresolved)
                break;

            // 3. Caller-protected clauses: any Unresolved prevents Supports;
            //    Met in control + Unmet in driven -> drive-caused IdentitySwap / Contamination / ProtectedDeviation!
            //    Unmet in BOTH driven and control -> standing protection failure withholds Supports without claiming Breaks!
            for (var i = 0; i < protectedClauseCount; i++)
            {
                var idx = protStart + i;
                var cTerm = controlCert.Goal.Terms.FirstOrDefault(t => t.CaseIndex == ci && t.ClauseIndex == idx);
                var dTerm = drivenCert.Goal.Terms.FirstOrDefault(t => t.CaseIndex == ci && t.ClauseIndex == idx);
                if (IsUnresolvedTerm(cTerm) || IsUnresolvedTerm(dTerm))
                {
                    anyUnresolved = true;
                    break;
                }
                if (cTerm!.Status == VesselTermStatus.Met && dTerm!.Status == VesselTermStatus.Unmet)
                {
                    var site = i < protectedClauseSites.Count
                        ? protectedClauseSites[i]
                        : new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0));
                    var protClause = protectedClauses is not null && i < protectedClauses.Count ? protectedClauses[i] : null;
                    var breakKind = VesselBreakKind.ProtectedDeviation;
                    if (protClause is not null && IsWitnessedIdentitySwap(protClause, drivenPressure, controlPressure))
                        breakKind = VesselBreakKind.IdentitySwap;
                    else if (protClause is not null && IsContaminationViolation(protClause, dTerm))
                        breakKind = VesselBreakKind.Contamination;
                    collateral.Add(new VesselCollateral(
                        breakKind,
                        site.Machine,
                        site.Ref,
                        dTerm.FirstFailTick ?? dTerm.ExpectationEvidence?.FirstDeviationTick ?? 0));
                }
                else if (dTerm!.Status == VesselTermStatus.Unmet)
                {
                    standingProtectionUnmet = true;
                }
            }

            if (anyUnresolved)
                break;

            // 4. Rupture: accepted transfer across a body P~ spare that was dormant at t=0, absent in control!
            if (drivenPressure is not null && preDormantSpares.Count > 0)
            {
                var controlSpareTransfers = new HashSet<(int Machine, int Pipe)>();
                if (controlPressure is not null)
                {
                    foreach (var tr in controlPressure.Transfers)
                    {
                        if (preDormantSpares.Contains((tr.PipeMachine, tr.Pipe)))
                            controlSpareTransfers.Add((tr.PipeMachine, tr.Pipe));
                    }
                }

                var reportedSpares = new HashSet<(int Machine, int Pipe)>();
                foreach (var tr in drivenPressure.Transfers)
                {
                    var key = (tr.PipeMachine, tr.Pipe);
                    if (preDormantSpares.Contains(key) && !controlSpareTransfers.Contains(key) && reportedSpares.Add(key))
                    {
                        collateral.Add(new VesselCollateral(
                            VesselBreakKind.Rupture,
                            tr.SrcOwnerMachine,
                            new VesselRef(VesselRefKind.Cell, tr.SrcOwnerCell),
                            tr.Tick,
                            PipeIndex: tr.Pipe));
                    }
                }
            }

            // 5. Unauthorized exterior loss: accepted transfer from ANY owned body cell into a body-owned exterior cell
            //    (transfers into driver machines are NOT body-owned exteriors!) strictly exceeding matched control outflow!
            if (drivenPressure is not null && bodyExteriors.Count > 0)
            {
                var ctrlLoss = new Dictionary<(int Machine, int Cell), int>();
                if (controlPressure is not null)
                {
                    foreach (var tr in controlPressure.Transfers)
                    {
                        if (tr.SrcOwnerMachine < bodyMachineCount
                            && tr.DstOwnerMachine < bodyMachineCount
                            && bodyExteriors.Contains((tr.DstOwnerMachine, tr.DstOwnerCell)))
                        {
                            var k = (tr.SrcOwnerMachine, tr.SrcOwnerCell);
                            ctrlLoss[k] = ctrlLoss.GetValueOrDefault(k) + tr.Amount;
                        }
                    }
                }

                var drvLoss = new Dictionary<(int Machine, int Cell), (int Total, int FirstTick, int Pipe)>();
                foreach (var tr in drivenPressure.Transfers)
                {
                    if (tr.SrcOwnerMachine < bodyMachineCount
                        && tr.DstOwnerMachine < bodyMachineCount
                        && bodyExteriors.Contains((tr.DstOwnerMachine, tr.DstOwnerCell)))
                    {
                        var k = (tr.SrcOwnerMachine, tr.SrcOwnerCell);
                        if (drvLoss.TryGetValue(k, out var cur))
                            drvLoss[k] = (cur.Total + tr.Amount, cur.FirstTick, cur.Pipe);
                        else
                            drvLoss[k] = (tr.Amount, tr.Tick, tr.Pipe);
                    }
                }

                foreach (var (cellKey, info) in drvLoss)
                {
                    if (info.Total > ctrlLoss.GetValueOrDefault(cellKey))
                    {
                        collateral.Add(new VesselCollateral(
                            VesselBreakKind.ExteriorLoss,
                            cellKey.Machine,
                            new VesselRef(VesselRefKind.Cell, cellKey.Cell),
                            info.FirstTick,
                            PipeIndex: info.Pipe));
                    }
                }
            }
        }

        if (anyUnresolved)
        {
            return new VesselSliceClassification(
                VesselAffordance.Untested, false, null, [], null, MeterExhausted: false, FirstFailingResponseClause: -1);
        }

        // 6. Optional recovery/persistence probe: continued exterior loss AFTER drive removal + refill!
        if (recoveryCert is not null && recoveryCert.Pressures.Count > 0 && recoveryCert.Pressures[0] is { } recPressure)
        {
            var extSet = recoveryExteriorCells ?? bodyExteriors;
            foreach (var tr in recPressure.Transfers)
            {
                if (tr.SrcOwnerMachine < bodyMachineCount
                    && tr.DstOwnerMachine < bodyMachineCount
                    && extSet.Contains((tr.DstOwnerMachine, tr.DstOwnerCell)))
                {
                    collateral.Add(new VesselCollateral(
                        VesselBreakKind.PersistentDamage,
                        tr.SrcOwnerMachine,
                        new VesselRef(VesselRefKind.Cell, tr.SrcOwnerCell),
                        tr.Tick,
                        PipeIndex: tr.Pipe));
                    break;
                }
            }
        }

        var drivenRev = drivenCert.PathWorldRevisions.Count > 0 ? drivenCert.PathWorldRevisions[0] : drivenCert.BaseWorldRevision;
        var ctrlRev = controlCert.PathWorldRevisions.Count > 0 ? controlCert.PathWorldRevisions[0] : controlCert.BaseWorldRevision;

        VesselAffordance verdict;
        if (collateral.Count > 0)
            verdict = VesselAffordance.Breaks;
        else if (!responseMet || standingProtectionUnmet)
            verdict = VesselAffordance.Resists;
        else
            verdict = VesselAffordance.Supports;

        VesselResistCause? effectiveResist = responseMet && !standingProtectionUnmet ? null : (resistCause ?? VesselResistCause.Other);
        var witness = new VesselAffordanceWitness(
            verdict,
            scope,
            readied,
            responseMet,
            responseMet ? null : resistCause,
            collateral,
            horizon,
            drivenRev,
            ctrlRev);

        return new VesselSliceClassification(
            verdict, responseMet, verdict == VesselAffordance.Supports ? null : (responseMet ? effectiveResist : resistCause),
            collateral, witness,
            MeterExhausted: false, FirstFailingResponseClause: firstFailClause)
        {
            IdentityErasedInResponse = identityErasedInResponse
        };
    }

    private static bool IsContaminationViolation(VesselGoalClause clause, VesselGoalTermDiff td) => clause switch
    {
        VesselFlowTerm ft => ft.Kind is not null && ft.MaxAccepted is int mx && td.ObservedAmount is int obs && obs > mx,
        VesselCountClause cc => cc.Lane.Kind is not null && cc.Max is int cmx && td.ObservedAmount is int cobs && cobs > cmx,
        _ => false
    };

    private static bool IsWitnessedIdentitySwap(
        VesselGoalClause clause,
        VesselPressureTrace? drivenTrace,
        VesselPressureTrace? controlTrace)
    {
        if (drivenTrace is null || controlTrace is null) return false;

        static (int Om, int Oc)? ResolveOwner(VesselTickSnapshot snap, int mi, int ci)
        {
            if (mi < 0 || mi >= snap.Topology.Count) return null;
            var topo = snap.Topology[mi];
            if (ci < 0 || ci >= topo.Cap.Count) return null;
            if (topo.Proxy.TryGetValue(ci, out var ep))
            {
                if (ep.Formal || !topo.ResolvedProxyOwners.TryGetValue(ci, out var pair) || pair is null)
                    return null;
                return pair.Value;
            }
            return (mi, ci);
        }

        if (clause is VesselParcelAtClause pa && pa.Present)
        {
            int? expectedLocalKind = null;
            for (var t = pa.Window.First; t <= pa.Window.Last && t < controlTrace.Snapshots.Count; t++)
            {
                var cSnap = controlTrace.Snapshots[t];
                var owner = ResolveOwner(cSnap, pa.Machine, pa.Cell);
                if (owner is null) continue;
                var parcels = cSnap.States[owner.Value.Om].Parcels;
                if (parcels is null || owner.Value.Oc >= parcels.Length) continue;
                foreach (var p in parcels[owner.Value.Oc])
                {
                    if (p.Id == pa.ParcelId) { expectedLocalKind = p.Kind; break; }
                }
                if (expectedLocalKind is not null) break;
            }
            if (expectedLocalKind is null) return false;

            for (var t = pa.Window.First; t <= pa.Window.Last && t < drivenTrace.Snapshots.Count; t++)
            {
                var dSnap = drivenTrace.Snapshots[t];
                var owner = ResolveOwner(dSnap, pa.Machine, pa.Cell);
                if (owner is null) continue;
                var (om, oc) = owner.Value;
                var parcels = dSnap.States[om].Parcels;
                if (parcels is null || oc >= parcels.Length) continue;
                foreach (var p in parcels[oc])
                {
                    if (p.Id <= 0 || p.Id == pa.ParcelId || p.Kind != expectedLocalKind.Value)
                        continue;
                    var witnessedArrival = drivenTrace.UnitTransfers.Any(u =>
                        u.Tick >= 1 && u.Tick <= t
                        && u.DstOwnerMachine == om && u.DstOwnerCell == oc
                        && u.DstParcelId == p.Id && u.DstLocalKind == expectedLocalKind.Value);
                    if (!witnessedArrival)
                        continue;
                    var alsoInControl = controlTrace.UnitTransfers.Any(cu =>
                        cu.Tick >= 1 && cu.Tick <= pa.Window.Last
                        && cu.DstOwnerMachine == om && cu.DstOwnerCell == oc
                        && cu.DstParcelId == p.Id && cu.DstLocalKind == expectedLocalKind.Value);
                    if (!alsoInControl)
                        return true;
                }
            }
            return false;
        }

        if (clause is VesselParcelDeliveredClause pd && pd.Expected)
        {
            var isInto = pd.Direction == VesselWords.Bit(VesselWords.After);

            bool MatchesLocationAndFilters(VesselTickSnapshot snap, VesselUnitTransfer u)
            {
                if (pd.Cell is int targetCell)
                {
                    var owner = ResolveOwner(snap, pd.Machine, targetCell);
                    if (owner is null) return false;
                    var obsM = isInto ? u.DstOwnerMachine : u.SrcOwnerMachine;
                    var obsC = isInto ? u.DstOwnerCell : u.SrcOwnerCell;
                    if (obsM != owner.Value.Om || obsC != owner.Value.Oc) return false;
                }
                else
                {
                    if (snap.Topology.Count >= 2 && u.SrcOwnerMachine == u.DstOwnerMachine) return false;
                    if ((isInto ? u.DstOwnerMachine : u.SrcOwnerMachine) != pd.Machine) return false;
                }
                if (pd.CounterpartOwners.Count > 0 && !pd.CounterpartOwners.Contains(isInto ? u.SrcOwnerMachine : u.DstOwnerMachine))
                    return false;
                if (pd.PipeOwners.Count > 0 && !pd.PipeOwners.Contains(u.PipeMachine))
                    return false;
                return true;
            }

            int? expectedLocalKind = null;
            foreach (var cu in controlTrace.UnitTransfers)
            {
                if (cu.Tick < pd.Window.First || cu.Tick > pd.Window.Last || cu.Tick >= controlTrace.Snapshots.Count) continue;
                if (cu.SrcParcelId != pd.ParcelId) continue;
                if (pd.RequireRetained && (cu.IdErased || cu.DstParcelId != pd.ParcelId)) continue;
                if (!MatchesLocationAndFilters(controlTrace.Snapshots[cu.Tick], cu)) continue;
                expectedLocalKind = isInto ? cu.DstLocalKind : cu.SrcLocalKind;
                break;
            }
            if (expectedLocalKind is null) return false;

            var controlOtherIds = new HashSet<int>();
            foreach (var cu in controlTrace.UnitTransfers)
            {
                if (cu.Tick < pd.Window.First || cu.Tick > pd.Window.Last || cu.Tick >= controlTrace.Snapshots.Count) continue;
                if (!MatchesLocationAndFilters(controlTrace.Snapshots[cu.Tick], cu)) continue;
                var cId = isInto ? cu.DstParcelId : cu.SrcParcelId;
                var cKind = isInto ? cu.DstLocalKind : cu.SrcLocalKind;
                if (cId > 0 && cId != pd.ParcelId && cKind == expectedLocalKind.Value)
                    controlOtherIds.Add(cId);
            }

            foreach (var du in drivenTrace.UnitTransfers)
            {
                if (du.Tick < pd.Window.First || du.Tick > pd.Window.Last || du.Tick >= drivenTrace.Snapshots.Count) continue;
                if (!MatchesLocationAndFilters(drivenTrace.Snapshots[du.Tick], du)) continue;
                var obsId = isInto ? du.DstParcelId : du.SrcParcelId;
                var obsKind = isInto ? du.DstLocalKind : du.SrcLocalKind;
                if (obsId > 0 && obsId != pd.ParcelId && obsKind == expectedLocalKind.Value && !controlOtherIds.Contains(obsId))
                    return true;
            }
            return false;
        }

        return false;
    }

    private static bool IsUnresolvedTerm(VesselGoalTermDiff? term) =>
        term is null || term.Status is VesselTermStatus.Open or VesselTermStatus.AbsentRole
            or VesselTermStatus.Refused or VesselTermStatus.Unobserved;

    private static bool IsExcessFlowViolation(
        VesselPhysicalGoal? drivenGoal,
        int caseIndex,
        int clauseIndex,
        VesselGoalTermDiff term,
        VesselPressureTrace? pressure)
    {
        if (drivenGoal is null || term.GapDirection != VesselWords.Bit(VesselWords.Before))
            return false;
        if (caseIndex < 0 || caseIndex >= drivenGoal.Cases.Count)
            return false;
        var clauses = drivenGoal.Cases[caseIndex].Clauses;
        if (clauseIndex < 0 || clauseIndex >= clauses.Count)
            return false;

        switch (clauses[clauseIndex])
        {
            case VesselFlowTerm:
                // A FlowTerm with GapDirection == Before strictly means total accepted transfers exceeded MaxAccepted.
                return true;

            case VesselCountClause cc when cc.Lane.Ref.Kind == VesselRefKind.Cell && pressure is not null:
            {
                // For a CountClause exceeding Max, distinguish genuine excess inflow into a receiver
                // from a sender that could not drain because downstream was blocked (e.g. BlockedByRoom)!
                var failTick = term.FirstFailTick ?? cc.Window.Last;
                var receivedInflow = pressure.Transfers.Any(tr =>
                    tr.Tick <= failTick
                    && tr.DstOwnerMachine == cc.Lane.Machine
                    && tr.DstOwnerCell == cc.Lane.Ref.Index);
                var hadBlockedOutflow = pressure.Events.Any(ev =>
                    ev.Tick <= failTick
                    && ev.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomShort
                        or VesselPressureKind.RoomContested or VesselPressureKind.GateClosed
                    && ev.Machine == cc.Lane.Machine);
                return receivedInflow && !hadBlockedOutflow;
            }

            default:
                return false;
        }
    }

    public static VesselResistCause ExtractResistCause(VesselPressureTrace? pressure)
    {
        if (pressure is null)
            return VesselResistCause.Other;
        foreach (var ev in pressure.Events)
        {
            switch (ev.Kind)
            {
                case VesselPressureKind.BlockedByRoom: return VesselResistCause.BlockedByRoom;
                case VesselPressureKind.RoomShort: return VesselResistCause.RoomShort;
                case VesselPressureKind.ShortAtSource: return VesselResistCause.ShortAtSource;
                case VesselPressureKind.GateClosed: return VesselResistCause.GateClosed;
            }
        }
        return VesselResistCause.Other;
    }
}
