using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Explicit W-identity collateral break taxonomy extending M3a with <see cref="IdentitySwap"/>.</summary>
public enum VesselIdBreakKind
{
    None,
    IdentitySwap,
    Contamination,
    ProtectedDeviation
}

/// <summary>Pure data-defined W-identity facet slice (zero opaque delegates, zero English capability tags).
/// Driver clauses use driver-local machine indices (<c>0..Drivers.Count-1</c>) and driver-local parcel IDs
/// (with optional <c>SeedPart</c> when multiple drivers share raw IDs), automatically rebased by
/// <see cref="VesselIdHarness.Evaluate"/> via <see cref="VesselIdStitch.StitchWithRebase"/>.</summary>
public sealed record VesselIdSlice(
    IReadOnlyList<VesselTypedSlicePort> Ports,
    IReadOnlyList<VesselIdMachine> Drivers,
    IReadOnlyList<VesselSliceDriverEndpoint> PortSlots,
    VesselIdGoal Response);

/// <summary>Result of paired driven vs. driver-inert control evaluation of a <see cref="VesselIdSlice"/>.</summary>
public sealed record VesselIdHarnessResult(
    VesselAffordance Affordance,
    VesselIdBreakKind BreakKind,
    VesselIdPathCertificate? DrivenCert,
    VesselIdPathCertificate? ControlCert,
    IReadOnlyList<VesselIdRefusal> StitchRefusals,
    bool IdentityErasedInResponse,
    bool MeterExhausted,
    bool CallerUntouched);

/// <summary>Paired driven vs. driver-inert control harness for incubated W-identity slices.
/// Classifies <see cref="VesselIdBreakKind.IdentitySwap"/> ONLY when a protected exact-parcel clause
/// held in control, failed in driven, AND a DIFFERENT positive parcel of the same observation-local kind
/// crossed into (or was delivered to) that exact resolved protected owner — cleanly separating counterfeit
/// swaps from <c>IdentityErased</c> and pre-existing unrelated residents!</summary>
public static class VesselIdHarness
{
    public static VesselIdHarnessResult Evaluate(
        VesselIdMachine body,
        VesselIdSlice slice,
        IReadOnlyList<int> bodyPortLanes,
        IReadOnlyList<VesselIdClause>? protectedClauses = null,
        IVesselReplayMeter? meter = null)
    {
        var callerAll = new List<VesselIdMachine>(1 + slice.Drivers.Count) { body };
        callerAll.AddRange(slice.Drivers);
        var beforeText = VesselIdText.Write(callerAll, 1);
        var beforeLiveFp = VesselIdCertify.FingerprintLiveStates(callerAll);
        var beforeStates = callerAll.Select(m => m.State).ToArray();

        bool CheckUntouched()
        {
            if (VesselIdText.Write(callerAll, 1) != beforeText) return false;
            if (VesselIdCertify.FingerprintLiveStates(callerAll) != beforeLiveFp) return false;
            for (var i = 0; i < callerAll.Count; i++)
                if (!ReferenceEquals(callerAll[i].State, beforeStates[i])) return false;
            return true;
        }

        if (slice.Ports.Count == 0
            || slice.Drivers.Count == 0
            || slice.PortSlots.Count != slice.Ports.Count
            || bodyPortLanes.Count != slice.Ports.Count
            || slice.Response.Cases.Count == 0)
        {
            return new VesselIdHarnessResult(
                VesselAffordance.Untested, VesselIdBreakKind.None, null, null, [], false, false, CheckUntouched());
        }

        // Validate driver slot bounds BEFORE indexing Drivers (Codex L)
        for (var pi = 0; pi < slice.PortSlots.Count; pi++)
        {
            var slot = slice.PortSlots[pi];
            if (slot.DriverMachine < 0 || slot.DriverMachine >= slice.Drivers.Count)
            {
                return new VesselIdHarnessResult(
                    VesselAffordance.Untested, VesselIdBreakKind.None, null, null,
                    [new VesselIdRefusal(null, pi, VesselIdRefusalKind.TypedRefusal, VesselTypedRefusalKind.Structural)],
                    false, false, CheckUntouched());
            }
        }

        // Compose [body (0), drivers (1..D)] with automatic disjoint ParcelId alpha-renaming!
        var parts = new List<VesselIdMachine>(1 + slice.Drivers.Count) { body.Clone() };
        foreach (var d in slice.Drivers)
            parts.Add(d.Clone());

        var bindings = new List<VesselTypedBinding>(slice.Ports.Count);
        for (var pi = 0; pi < slice.Ports.Count; pi++)
        {
            var slot = slice.PortSlots[pi];
            var bodyLane = bodyPortLanes[pi];
            var driverAbs = 1 + slot.DriverMachine;
            var kmap = slice.Ports[pi].KindMap;
            if (slot.DriverPublishes)
            {
                var inv = InvertIfBijection(kmap, body.Typed.KindCount, slice.Drivers[slot.DriverMachine].Typed.KindCount);
                bindings.Add(new VesselTypedBinding(0, slot.Kind, bodyLane, driverAbs, slot.Index, inv));
            }
            else
            {
                bindings.Add(new VesselTypedBinding(driverAbs, slot.Kind, slot.Index, 0, bodyLane, kmap));
            }
        }

        var stitched = VesselIdStitch.StitchWithRebase(parts, bindings);
        if (!stitched.Ok)
        {
            return new VesselIdHarnessResult(
                VesselAffordance.Untested, VesselIdBreakKind.None, null, null, stitched.Refusals, false, false,
                CheckUntouched());
        }

        var idMaps = stitched.OldToNewParcelIds!;

        // Audit Codex C1 / Claude C1 & H1 / Agy C2:
        // Strict unambiguous parcel-ID rebasing!
        // Never flatten colliding driver maps, never fall back to raw IDs on miss, and never guess by observation machine!
        var rawProt = protectedClauses ?? [];
        var rebasedProt = rawProt.Select(c => RebaseComposedClauseIds(c, idMaps)).ToList();

        var drivenCases = new List<VesselIdGoalCase>(slice.Response.Cases.Count);
        var controlCases = new List<VesselIdGoalCase>(slice.Response.Cases.Count);
        var allDriverIndices = Enumerable.Range(1, slice.Drivers.Count).ToArray();

        for (var ci = 0; ci < slice.Response.Cases.Count; ci++)
        {
            var rc = slice.Response.Cases[ci];
            var rebasedResp = rc.Clauses.Select(c => RebaseDriverClause(c, 1, idMaps)).ToList();
            var drivenClauses = rebasedResp.Concat(rebasedProt).ToList();
            var rebasedProbe = rc.Probe.Select(e => new VesselTimedEdit(e.MachineIndex + 1, e.AtTick, e.Edit)).ToList();
            var rebasedInert = rc.InertMachines.Select(m => m + 1).ToList();

            drivenCases.Add(new VesselIdGoalCase(rebasedProbe, rebasedInert, drivenClauses));
            // Strip driver probes in driver-inert control!
            controlCases.Add(new VesselIdGoalCase([], allDriverIndices, rebasedProt.ToList()));
        }

        var drivenCert = VesselIdCertify.Path(stitched.Machines, VesselPath.Empty, new VesselIdGoal(slice.Response.Ticks, drivenCases), meter);
        if (drivenCert.MeterExhausted)
        {
            return new VesselIdHarnessResult(
                VesselAffordance.Untested, VesselIdBreakKind.None, drivenCert, null, [], false, true,
                CheckUntouched());
        }

        VesselIdPathCertificate? controlCert = null;
        if (rebasedProt.Count > 0)
        {
            controlCert = VesselIdCertify.Path(stitched.Machines, VesselPath.Empty, new VesselIdGoal(slice.Response.Ticks, controlCases), meter);
            if (controlCert.MeterExhausted)
            {
                return new VesselIdHarnessResult(
                    VesselAffordance.Untested, VesselIdBreakKind.None, drivenCert, controlCert, [], false, true,
                    CheckUntouched());
            }
        }

        if (drivenCert.Verdict == VesselGoalVerdict.Unresolved || controlCert is { Verdict: VesselGoalVerdict.Unresolved })
        {
            return new VesselIdHarnessResult(
                VesselAffordance.Untested, VesselIdBreakKind.None, drivenCert, controlCert, [], false, false,
                CheckUntouched());
        }

        var responseUnmet = false;
        var identityErasedInResp = false;
        var standingProtectionUnmet = false;
        var breakKind = VesselIdBreakKind.None;

        for (var ci = 0; ci < slice.Response.Cases.Count; ci++)
        {
            var respCount = slice.Response.Cases[ci].Clauses.Count;
            for (var ri = 0; ri < respCount; ri++)
            {
                var td = drivenCert.Terms.First(t => t.CaseIndex == ci && t.ClauseIndex == ri);
                if (td.Status != VesselTermStatus.Met)
                {
                    responseUnmet = true;
                    if (td.IdentityErased) identityErasedInResp = true;
                }
            }

            var dTrace = drivenCert.Pressures[ci];
            var cTrace = controlCert?.Pressures[ci];
            for (var pi = 0; pi < rebasedProt.Count; pi++)
            {
                var dTerm = drivenCert.Terms.First(t => t.CaseIndex == ci && t.ClauseIndex == respCount + pi);
                var cTerm = controlCert!.Terms.First(t => t.CaseIndex == ci && t.ClauseIndex == pi);
                if (dTerm.Status == VesselTermStatus.Unmet && cTerm.Status == VesselTermStatus.Met)
                {
                    if (IsWitnessedIdentitySwap(rebasedProt[pi], dTrace, cTrace))
                    {
                        breakKind = VesselIdBreakKind.IdentitySwap;
                    }
                    else if (IsContaminationViolation(rebasedProt[pi], dTerm))
                    {
                        if (breakKind != VesselIdBreakKind.IdentitySwap)
                            breakKind = VesselIdBreakKind.Contamination;
                    }
                    else if (breakKind == VesselIdBreakKind.None)
                    {
                        breakKind = VesselIdBreakKind.ProtectedDeviation;
                    }
                }
                else if (dTerm.Status == VesselTermStatus.Unmet)
                {
                    standingProtectionUnmet = true;
                }
            }
        }

        var affordance = breakKind != VesselIdBreakKind.None
            ? VesselAffordance.Breaks
            : (responseUnmet || standingProtectionUnmet)
                ? VesselAffordance.Resists
                : VesselAffordance.Supports;

        return new VesselIdHarnessResult(
            affordance, breakKind, drivenCert, controlCert, [], identityErasedInResp, false,
            CheckUntouched());
    }

    /// <summary>Audit Claude H5 / Agy C2 / Codex M2:
    /// Resolves proxies, compares kind in the OBSERVATION owner's local coordinates (read directly from the
    /// matched control witness, so bijection swaps like [1,0] compare exact owner-local kinds!), enforces
    /// CounterpartOwners/PipeOwners filters, and requires a WITNESSED crossing into the protected owner cell
    /// (preventing unrelated pre-existing residents from causing false IdentitySwap).</summary>
    private static bool IsWitnessedIdentitySwap(
        VesselIdClause clause,
        VesselIdPressureTrace? drivenTrace,
        VesselIdPressureTrace? controlTrace)
    {
        if (drivenTrace is null || controlTrace is null) return false;

        static (int Om, int Oc)? ResolveOwner(VesselIdTickSnapshot snap, int mi, int ci)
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

        if (clause is VesselIdParcelAtClause pa && pa.Present)
        {
            // 1. Read the protected parcel's EXACT local kind in the observation owner's coordinates from controlTrace!
            int? expectedLocalKind = null;
            for (var t = pa.Window.First; t <= pa.Window.Last && t < controlTrace.IdSnapshots.Count; t++)
            {
                var cSnap = controlTrace.IdSnapshots[t];
                var owner = ResolveOwner(cSnap, pa.Machine, pa.Cell);
                if (owner is null) continue;
                var list = cSnap.States[owner.Value.Om].Parcels[owner.Value.Oc];
                foreach (var p in list)
                {
                    if (p.Id == pa.ParcelId) { expectedLocalKind = p.Kind; break; }
                }
                if (expectedLocalKind is not null) break;
            }
            if (expectedLocalKind is null) return false;

            // 2. Require a WITNESSED arrival into that resolved owner cell of a DIFFERENT positive parcel of expectedLocalKind
            //    that resides there during pa.Window!
            for (var t = pa.Window.First; t <= pa.Window.Last && t < drivenTrace.IdSnapshots.Count; t++)
            {
                var dSnap = drivenTrace.IdSnapshots[t];
                var owner = ResolveOwner(dSnap, pa.Machine, pa.Cell);
                if (owner is null) continue;
                var (om, oc) = owner.Value;
                var list = dSnap.States[om].Parcels[oc];
                foreach (var p in list)
                {
                    if (p.Id <= 0 || p.Id == pa.ParcelId || p.Kind != expectedLocalKind.Value)
                        continue;
                    // Must be backed by a witnessed arrival into (om, oc) by tick t (not mere pre-existing resident!)
                    var witnessedArrival = drivenTrace.UnitTransfers.Any(u =>
                        u.Tick >= 1 && u.Tick <= t
                        && u.DstOwnerMachine == om && u.DstOwnerCell == oc
                        && u.DstParcelId == p.Id && u.DstLocalKind == expectedLocalKind.Value);
                    if (witnessedArrival)
                        return true;
                }
            }
            return false;
        }

        if (clause is VesselIdParcelDeliveredClause pd && pd.Expected)
        {
            var isInto = pd.Direction == VesselWords.Bit(VesselWords.After);

            bool MatchesLocationAndFilters(VesselIdTickSnapshot snap, VesselIdTransfer u)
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
                    if ((isInto ? u.DstOwnerMachine : u.SrcOwnerMachine) != pd.Machine) return false;
                }
                if (pd.CounterpartOwners.Count > 0 && !pd.CounterpartOwners.Contains(isInto ? u.SrcOwnerMachine : u.DstOwnerMachine))
                    return false;
                if (pd.PipeOwners.Count > 0 && !pd.PipeOwners.Contains(u.PipeMachine))
                    return false;
                return true;
            }

            // 1. Read expected local kind from the matched control delivery!
            int? expectedLocalKind = null;
            foreach (var cu in controlTrace.UnitTransfers)
            {
                if (cu.Tick < pd.Window.First || cu.Tick > pd.Window.Last || cu.Tick >= controlTrace.IdSnapshots.Count) continue;
                if (cu.SrcParcelId != pd.ParcelId) continue;
                if (pd.RequireRetained && (cu.IdErased || cu.DstParcelId != pd.ParcelId)) continue;
                if (!MatchesLocationAndFilters(controlTrace.IdSnapshots[cu.Tick], cu)) continue;
                expectedLocalKind = isInto ? cu.DstLocalKind : cu.SrcLocalKind;
                break;
            }
            if (expectedLocalKind is null) return false;

            // 2. Check drivenTrace for a comparable crossing of a DIFFERENT positive parcel of expectedLocalKind!
            foreach (var du in drivenTrace.UnitTransfers)
            {
                if (du.Tick < pd.Window.First || du.Tick > pd.Window.Last || du.Tick >= drivenTrace.IdSnapshots.Count) continue;
                if (!MatchesLocationAndFilters(drivenTrace.IdSnapshots[du.Tick], du)) continue;
                var obsId = isInto ? du.DstParcelId : du.SrcParcelId;
                var obsKind = isInto ? du.DstLocalKind : du.SrcLocalKind;
                if (obsId > 0 && obsId != pd.ParcelId && obsKind == expectedLocalKind.Value)
                    return true;
            }
            return false;
        }

        return false;
    }

    private static bool IsContaminationViolation(VesselIdClause clause, VesselIdTermDiff td) => clause switch
    {
        VesselIdTypedClause { Inner: VesselTypedFlowTerm ft } => ft.Kind is not null && ft.MaxAccepted is int mx && td.ObservedAmount is int obs && obs > mx,
        VesselIdTypedClause { Inner: VesselTypedCountClause cc } => cc.Lane.Kind is not null && cc.Max is int cmx && td.ObservedAmount is int cobs && cobs > cmx,
        _ => false
    };

    /// <summary>Rebases one positive handle strictly from its seed part; returns <c>-1</c> (forcing AbsentRole)
    /// when missing or ambiguous across multiple parts — NEVER passes through a raw colliding ID!</summary>
    private static int MapStrict(int rawId, int? explicitPart, int partStart, int partEndExclusive, IReadOnlyList<IReadOnlyDictionary<int, int>> perPartMaps)
    {
        if (rawId == 0) return 0;
        if (rawId < 0) return -1;
        if (explicitPart is int ep)
        {
            if (ep < partStart || ep >= partEndExclusive || ep >= perPartMaps.Count) return -1;
            return perPartMaps[ep].TryGetValue(rawId, out var direct) ? direct : -1;
        }
        int? found = null;
        for (var p = partStart; p < partEndExclusive && p < perPartMaps.Count; p++)
        {
            if (perPartMaps[p].TryGetValue(rawId, out var mapped))
            {
                if (found is not null) return -1; // Ambiguous across multiple parts -> must specify SeedPart!
                found = mapped;
            }
        }
        return found ?? -1;
    }

    private static VesselIdClause RebaseDriverClause(VesselIdClause clause, int offset, IReadOnlyList<IReadOnlyDictionary<int, int>> perPartMaps)
    {
        int MapDriver(int id, int? driverSeedPart) =>
            MapStrict(id, driverSeedPart is int sp ? sp + offset : null, offset, perPartMaps.Count, perPartMaps);

        return clause switch
        {
            VesselIdTypedClause tc => new VesselIdTypedClause(RebaseTypedClause(tc.Inner, offset)),
            VesselIdParcelAtClause pa => pa with { Machine = pa.Machine + offset, ParcelId = MapDriver(pa.ParcelId, pa.SeedPart) },
            VesselIdParcelDeliveredClause pd => pd with
            {
                Machine = pd.Machine + offset,
                ParcelId = MapDriver(pd.ParcelId, pd.SeedPart),
                CounterpartOwners = pd.CounterpartOwners.Select(m => m + offset).ToArray(),
                PipeOwners = pd.PipeOwners.Select(m => m + offset).ToArray()
            },
            VesselIdOrderClause oc => oc with
            {
                Machine = oc.Machine + offset,
                ExpectedParcelIds = oc.ExpectedParcelIds.Select((id, idx) =>
                    MapDriver(id, oc.SeedParts is not null && idx < oc.SeedParts.Count ? oc.SeedParts[idx] : null)).ToArray()
            },
            _ => clause
        };
    }

    private static VesselIdClause RebaseComposedClauseIds(VesselIdClause clause, IReadOnlyList<IReadOnlyDictionary<int, int>> perPartMaps)
    {
        int MapComposed(int id, int? seedPart) =>
            MapStrict(id, seedPart, 0, perPartMaps.Count, perPartMaps);

        return clause switch
        {
            VesselIdParcelAtClause pa => pa with { ParcelId = MapComposed(pa.ParcelId, pa.SeedPart) },
            VesselIdParcelDeliveredClause pd => pd with { ParcelId = MapComposed(pd.ParcelId, pd.SeedPart) },
            VesselIdOrderClause oc => oc with
            {
                ExpectedParcelIds = oc.ExpectedParcelIds.Select((id, idx) =>
                    MapComposed(id, oc.SeedParts is not null && idx < oc.SeedParts.Count ? oc.SeedParts[idx] : null)).ToArray()
            },
            _ => clause
        };
    }

    private static VesselTypedClause RebaseTypedClause(VesselTypedClause clause, int offset) => clause switch
    {
        VesselTypedCountClause cc => cc with { Lane = cc.Lane with { Machine = cc.Lane.Machine + offset } },
        VesselTypedWordClause wc => wc with { Lane = wc.Lane with { Machine = wc.Lane.Machine + offset } },
        VesselTypedFlowTerm ft => ft with
        {
            Machine = ft.Machine + offset,
            CounterpartOwners = ft.CounterpartOwners.Select(m => m + offset).ToArray(),
            PipeOwners = ft.PipeOwners.Select(m => m + offset).ToArray()
        },
        _ => clause
    };

    private static IReadOnlyList<int>? InvertIfBijection(IReadOnlyList<int>? driverToBody, int bodyK, int driverK)
    {
        if (driverToBody is null || driverK != bodyK || driverToBody.Count != driverK)
            return driverToBody;
        var inv = new int[bodyK];
        Array.Fill(inv, -1);
        for (var dk = 0; dk < driverK; dk++)
        {
            var bk = driverToBody[dk];
            if (bk < 0 || bk >= bodyK || inv[bk] != -1) return driverToBody;
            inv[bk] = dk;
        }
        return inv;
    }
}
