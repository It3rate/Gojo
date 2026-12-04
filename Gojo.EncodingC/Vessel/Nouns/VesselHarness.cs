using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Result of evaluating a <see cref="VesselFacetSlice"/> against a concrete noun body (<see cref="VesselSliceUse.OnInstance"/>)
/// or a source-free target filler (<see cref="VesselSliceUse.Abstract"/>).</summary>
public sealed record VesselHarnessRunResult(
    VesselSliceCompileStatus CompileStatus,
    VesselSliceUse UseMode,
    VesselSliceClassification Classification,
    VesselPathCertificate? DrivenCert,
    VesselPathCertificate? ControlCert,
    IReadOnlyList<int> ComposedBodyMachineIndices,
    bool ContainsAnySourceMachine);

/// <summary>Result of a post-load-removal recovery &amp; refill persistence probe (distinguishing latched <c>P~</c> rupture
/// from both a transient stateless gate AND a pre-existing leak via a matched no-load refill control).</summary>
public sealed record VesselRecoveryProbeResult(
    bool PersistsAfterRecovery,
    bool Unresolved,
    bool MeterExhausted,
    VesselPathCertificate? Certificate);

/// <summary>Whole-body and source-free harness runner. Every execution goes strictly through <see cref="VesselCertify.Path"/>
/// across ALL cases of <see cref="VesselFacetSlice.Response"/> with paired driver-inert control runs and shared metering.</summary>
public static class VesselHarness
{
    public static VesselHarnessRunResult Evaluate(
        IReadOnlyList<VesselMachine> sceneMachines,
        VesselNoun noun,
        VesselFacetSlice slice,
        VesselFacetBinding binding,
        VesselSliceUse useMode = VesselSliceUse.OnInstance,
        IReadOnlyList<VesselTimedEdit>? bodyDose = null,
        IReadOnlyList<VesselGoalClause>? protectedClauses = null,
        IReadOnlyList<VesselLaneRef>? protectedSites = null,
        VesselWitnessScope scope = VesselWitnessScope.Harness,
        bool readied = false,
        IVesselReplayMeter? meter = null,
        IReadOnlySet<VesselMachine>? forbiddenSourceMachines = null)
    {
        var compiled = VesselSliceCompile.Compile(slice);
        if (compiled.Status != VesselSliceCompileStatus.Valid)
        {
            return new VesselHarnessRunResult(
                VesselSliceCompileStatus.NoContract, useMode,
                new VesselSliceClassification(VesselAffordance.Untested, false, null, [], null, false, -1),
                null, null, [], ContainsAnySourceMachine: false);
        }

        if (binding.PortLanes.Count != slice.Ports.Count
            || binding.Body.FirstMachine < 0
            || binding.Body.MachineCount <= 0
            || binding.Body.FirstMachine + binding.Body.MachineCount > sceneMachines.Count)
        {
            return new VesselHarnessRunResult(
                VesselSliceCompileStatus.Valid, useMode,
                new VesselSliceClassification(VesselAffordance.Untested, false, null, [], null, false, -1),
                null, null, [], ContainsAnySourceMachine: false);
        }

        // Compute forbidden source structural keys (checking both reference AND structural key so cloned source bodies cannot slip into Abstract!)
        HashSet<string>? forbiddenStructKeys = null;
        if (forbiddenSourceMachines is { Count: > 0 })
        {
            forbiddenStructKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var fm in forbiddenSourceMachines)
            {
                var fk = VesselBodyKey.Compute(fm);
                if (!fk.Unique)
                    forbiddenStructKeys.Add(fk.Structure);
            }
        }

        // Extract whole body machines (cloned fresh + internal seams rebased to local [0..bodyCount-1], external seams made formal!)
        var bodyCount = binding.Body.MachineCount;
        var bodyMachines = new List<VesselMachine>(bodyCount);
        var containsSource = false;
        for (var i = 0; i < bodyCount; i++)
        {
            var srcM = sceneMachines[binding.Body.FirstMachine + i];
            if (forbiddenSourceMachines is not null
                && (forbiddenSourceMachines.Contains(srcM)
                    || (forbiddenStructKeys is not null && forbiddenStructKeys.Contains(VesselBodyKey.Compute(srcM).Structure))))
            {
                containsSource = true;
            }
            bodyMachines.Add(CloneAndRebaseBodyMachine(srcM, binding.Body));
        }

        if (forbiddenSourceMachines is not null)
        {
            foreach (var drv in slice.Drivers)
            {
                if (forbiddenSourceMachines.Contains(drv)
                    || (forbiddenStructKeys is not null && forbiddenStructKeys.Contains(VesselBodyKey.Compute(drv).Structure)))
                {
                    containsSource = true;
                    break;
                }
            }
        }

        // In Abstract transfer mode, presence of a source-domain machine invalidates the abstract transfer!
        if (useMode == VesselSliceUse.Abstract && containsSource)
        {
            return new VesselHarnessRunResult(
                VesselSliceCompileStatus.Valid, useMode,
                new VesselSliceClassification(VesselAffordance.Untested, false, null, [], null, false, -1),
                null, null, Enumerable.Range(0, bodyCount).ToArray(), ContainsAnySourceMachine: true);
        }

        // 1. Port-kind preflight (zero recordings spent on port-kind mismatch!)
        var bindings = new List<VesselPartBinding>(slice.Ports.Count);
        var bodyRev = VesselProject.WorldRevisionOf(bodyMachines, slice.Response.Ticks, []);
        for (var pi = 0; pi < slice.Ports.Count; pi++)
        {
            var localM = binding.LocalMachineFor(pi);
            var lane = binding.PortLanes[pi];
            if (localM < 0 || localM >= bodyCount)
                return OutOfRangeMismatchResult(useMode, bodyCount, containsSource);

            var bm = bodyMachines[localM];
            var slot = slice.PortSlots[pi];

            if (slot.DriverPublishes)
            {
                if (slice.Ports[pi].Kind == VesselPortKind.Signal)
                {
                    if (lane < 0 || lane >= bm.Sockets.Count || !bm.Sockets[lane].Formal)
                        return PortKindMismatchResult(useMode, slice.Response.Ticks, scope, readied, bodyCount, containsSource, bodyRev);
                    bindings.Add(new VesselPartBinding(
                        Part: 0, Machine: localM, Kind: VesselSlotKind.Socket, Slot: lane,
                        PeerPart: 1, PeerMachine: slot.DriverMachine, PeerLane: slot.Index));
                }
                else
                {
                    if (!bm.Proxy.TryGetValue(lane, out var ep) || !ep.Formal)
                        return PortKindMismatchResult(useMode, slice.Response.Ticks, scope, readied, bodyCount, containsSource, bodyRev);
                    bindings.Add(new VesselPartBinding(
                        Part: 0, Machine: localM, Kind: VesselSlotKind.Proxy, Slot: lane,
                        PeerPart: 1, PeerMachine: slot.DriverMachine, PeerLane: slot.Index));
                }
            }
            else
            {
                if (lane < 0 || lane >= bm.Port.Count)
                    return OutOfRangeMismatchResult(useMode, bodyCount, containsSource);

                var portRef = bm.Port[lane];
                var isMaterial = portRef.Kind == VesselRefKind.Cell;
                if (slice.Ports[pi].Kind == VesselPortKind.Material && !isMaterial)
                    return PortKindMismatchResult(useMode, slice.Response.Ticks, scope, readied, bodyCount, containsSource, bodyRev);
                if (slice.Ports[pi].Kind == VesselPortKind.Signal && isMaterial)
                    return PortKindMismatchResult(useMode, slice.Response.Ticks, scope, readied, bodyCount, containsSource, bodyRev);

                bindings.Add(new VesselPartBinding(
                    Part: 1, Machine: slot.DriverMachine, Kind: slot.Kind, Slot: slot.Index,
                    PeerPart: 0, PeerMachine: localM, PeerLane: lane));
            }
        }

        // 2. Compose whole body (part 0) + drivers (part 1) via VesselAssemble.Combine
        var bodyAsm = VesselAssembly.Of(bodyMachines);
        var driverAsm = VesselAssembly.Of(slice.Drivers);
        var combined = VesselAssemble.Combine([bodyAsm, driverAsm], bindings);
        if (combined.Assembly is null || combined.Refusals.Count > 0)
        {
            return new VesselHarnessRunResult(
                VesselSliceCompileStatus.Valid, useMode,
                new VesselSliceClassification(VesselAffordance.Untested, false, null, [], null, false, -1),
                null, null, Enumerable.Range(0, bodyCount).ToArray(), containsSource);
        }

        var composedAsm = combined.Assembly;

        // Snapshot pre-run dormant spares and body-owned exterior cells (indices 0..bodyCount-1)
        var preDormantSpares = new HashSet<(int Machine, int Pipe)>();
        var bodyExteriors = new HashSet<(int Machine, int Cell)>();
        for (var mi = 0; mi < bodyCount; mi++)
        {
            var bm = composedAsm.Machines[mi];
            for (var pk = 0; pk < bm.Pipes.Count; pk++)
            {
                if (bm.Pipes[pk].Spare && !bm.Pipes[pk].Active)
                    preDormantSpares.Add((mi, pk));
            }
            for (var ci = 0; ci < bm.Cap.Count; ci++)
            {
                if (bm.Cap[ci] is null && !bm.Proxy.ContainsKey(ci))
                    bodyExteriors.Add((mi, ci));
            }
        }

        // 3. Collect noun's live normative clauses + caller protected clauses
        var normClauses = new List<VesselGoalClause>();
        var normSites = new List<VesselLaneRef>();
        if (useMode == VesselSliceUse.OnInstance && noun.Origin is not null && bodyCount == 1)
        {
            foreach (var nc in noun.Origin.Template.Expectations)
            {
                if (nc.Probe is { Count: > 0 })
                    continue;
                normClauses.Add(new VesselExpectationGoalClause(nc.Lanes, nc.Contract));
                var testIdx = nc.Contract.Test.Lane;
                var site = testIdx >= 0 && testIdx < nc.Lanes.Lanes.Count
                    ? nc.Lanes.Lanes[testIdx]
                    : (nc.Lanes.Lanes.Count > 0 ? nc.Lanes.Lanes[0] : new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)));
                normSites.Add(site);
            }
        }

        var protClauses = new List<VesselGoalClause>();
        var protSites = new List<VesselLaneRef>();
        if (protectedClauses is not null)
        {
            for (var i = 0; i < protectedClauses.Count; i++)
            {
                protClauses.Add(protectedClauses[i]);
                protSites.Add(protectedSites is not null && i < protectedSites.Count
                    ? protectedSites[i]
                    : ExtractClauseSite(protectedClauses[i]));
            }
        }

        // 4. Lower EVERY case 0..slice.Response.Cases.Count-1 into both drivenGoal and controlGoal!
        var driverIndices = Enumerable.Range(bodyCount, slice.Drivers.Count).ToArray();
        var drivenCases = new List<VesselGoalCase>(slice.Response.Cases.Count);
        var controlCases = new List<VesselGoalCase>(slice.Response.Cases.Count);
        var responseClauseCounts = new List<int>(slice.Response.Cases.Count);
        var normStarts = new List<int>(slice.Response.Cases.Count);
        var protStarts = new List<int>(slice.Response.Cases.Count);

        foreach (var gc in slice.Response.Cases)
        {
            var caseClauses = new List<VesselGoalClause>(gc.Clauses.Count + normClauses.Count + protClauses.Count);
            foreach (var cl in gc.Clauses)
                caseClauses.Add(RebaseClause(cl, bodyCount));
            var respCount = caseClauses.Count;
            var nStart = caseClauses.Count;
            caseClauses.AddRange(normClauses);
            var pStart = caseClauses.Count;
            caseClauses.AddRange(protClauses);

            responseClauseCounts.Add(respCount);
            normStarts.Add(nStart);
            protStarts.Add(pStart);

            var drivenProbes = new List<VesselTimedEdit>();
            var controlProbes = new List<VesselTimedEdit>();
            if (bodyDose is not null)
            {
                drivenProbes.AddRange(bodyDose);
                controlProbes.AddRange(bodyDose);
            }
            foreach (var pe in gc.Probe)
                drivenProbes.Add(new VesselTimedEdit(pe.MachineIndex + bodyCount, pe.AtTick, pe.Edit));

            var drivenInert = gc.InertMachines.Select(m => m + bodyCount).ToArray();
            drivenCases.Add(new VesselGoalCase(drivenProbes, drivenInert, caseClauses));
            controlCases.Add(new VesselGoalCase(controlProbes, driverIndices, caseClauses));
        }

        VesselProjection? rebasedFocus = null;
        if (slice.Response.Focus is { } f)
        {
            rebasedFocus = new VesselProjection(
                f.Lanes.Select(l => new VesselLaneRef(l.Machine + bodyCount, l.Ref)).ToArray(),
                f.Passages?.Select(p => p with { Machine = p.Machine + bodyCount }).ToArray());
        }

        var horizon = slice.Response.Ticks;
        var drivenGoal = new VesselPhysicalGoal(horizon, drivenCases, rebasedFocus);
        var controlGoal = new VesselPhysicalGoal(horizon, controlCases, rebasedFocus);

        // 5. Execute paired driven and driver-inert control runs through VesselCertify.Path!
        var drivenCert = VesselCertify.Path(composedAsm.Machines, VesselPath.Empty, drivenGoal, composedAsm, meter);
        if (drivenCert.MeterExhausted)
        {
            return new VesselHarnessRunResult(
                VesselSliceCompileStatus.Valid, useMode,
                new VesselSliceClassification(VesselAffordance.Untested, false, null, [], null, MeterExhausted: true, -1),
                drivenCert, null, Enumerable.Range(0, bodyCount).ToArray(), containsSource);
        }

        var controlCert = VesselCertify.Path(composedAsm.Machines, VesselPath.Empty, controlGoal, composedAsm, meter);
        var cls = VesselCollateralClassifier.Classify(
            drivenCert, controlCert,
            responseClauseCounts, normStarts, normClauses.Count, protStarts, protClauses.Count,
            normSites, protSites,
            preDormantSpares, bodyExteriors,
            bodyCount, horizon, scope, readied,
            drivenGoal: drivenGoal);

        return new VesselHarnessRunResult(
            VesselSliceCompileStatus.Valid, useMode, cls, drivenCert, controlCert,
            Enumerable.Range(0, bodyCount).ToArray(), containsSource);
    }

    /// <summary>Tests whether a damage event persists after load removal relative to a matched no-load refill control:
    /// (1) Driven episode: apply load at t=0, remove load at driveOffTick, refill monitoredCell at refillTick;
    /// (2) Control episode: NO initial load, same refill monitoredCell at refillTick;
    /// Returns <c>PersistsAfterRecovery = true</c> ONLY when post-refill exterior loss exceeds the no-load control!
    /// Cleanly separates latched <c>P~</c> rupture from BOTH stateless gates AND pre-existing leaks (colanders).</summary>
    public static VesselRecoveryProbeResult ProbeRecoveryPersistence(
        VesselMachine body,
        int loadCell,
        int monitoredCell,
        int loadAmount,
        int driveOffTick,
        int refillTick,
        int horizon,
        IVesselReplayMeter? meter = null)
    {
        var extCells = new HashSet<int>();
        for (var ci = 0; ci < body.Cap.Count; ci++)
        {
            if (body.Cap[ci] is null && !body.Proxy.ContainsKey(ci))
                extCells.Add(ci);
        }

        var clause = new VesselCountClause(
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, monitoredCell)),
            new VesselTickWindow(refillTick, horizon),
            Min: 1,
            Quantifier: VesselWindowQuantifier.All);

        var drivenProbe = new List<VesselTimedEdit>
        {
            new(0, 0, $"fill {loadCell} {loadAmount}"),
            new(0, driveOffTick, $"fill {loadCell} 0"),
            new(0, refillTick, $"fill {monitoredCell} 1")
        };
        var controlProbe = new List<VesselTimedEdit>
        {
            new(0, refillTick, $"fill {monitoredCell} 1")
        };

        var goal = new VesselPhysicalGoal(horizon, [
            new VesselGoalCase(drivenProbe, [], [clause]),
            new VesselGoalCase(controlProbe, [], [clause])
        ]);

        var cert = VesselCertify.Path([body], VesselPath.Empty, goal, meter: meter);
        if (cert.MeterExhausted)
            return new VesselRecoveryProbeResult(false, Unresolved: true, MeterExhausted: true, cert);
        if (cert.Refusal != VesselTraceRefusalKind.None || cert.Pressures.Count < 2
            || cert.Pressures[0] is null || cert.Pressures[1] is null)
        {
            return new VesselRecoveryProbeResult(false, Unresolved: true, MeterExhausted: false, cert);
        }

        int SumPostRefillLoss(VesselPressureTrace pr)
        {
            var sum = 0;
            foreach (var tr in pr.Transfers)
            {
                if (tr.Tick >= refillTick
                    && tr.SrcOwnerMachine == 0 && tr.SrcOwnerCell == monitoredCell
                    && tr.DstOwnerMachine == 0 && extCells.Contains(tr.DstOwnerCell))
                {
                    sum += tr.Amount;
                }
            }
            return sum;
        }

        var drivenLoss = SumPostRefillLoss(cert.Pressures[0]!);
        var controlLoss = SumPostRefillLoss(cert.Pressures[1]!);
        return new VesselRecoveryProbeResult(drivenLoss > controlLoss, Unresolved: false, MeterExhausted: false, cert);
    }

    private static VesselMachine CloneAndRebaseBodyMachine(VesselMachine src, VesselNounRef range)
    {
        var copy = src.Clone();
        // Rebase internal seams to [0..range.MachineCount-1]; turn external seams outside range into Formal!
        foreach (var ci in copy.Proxy.Keys.ToList())
        {
            var ep = copy.Proxy[ci];
            if (ep.Formal)
                continue;
            copy.Proxy[ci] = range.Contains(ep.Peer)
                ? new VesselEndpoint(ep.Peer - range.FirstMachine, ep.Lane)
                : VesselEndpoint.Unbound;
        }
        for (var si = 0; si < copy.Sockets.Count; si++)
        {
            var ep = copy.Sockets[si];
            if (ep.Formal)
                continue;
            copy.Sockets[si] = range.Contains(ep.Peer)
                ? new VesselEndpoint(ep.Peer - range.FirstMachine, ep.Lane)
                : VesselEndpoint.Unbound;
        }
        return copy;
    }

    private static VesselHarnessRunResult OutOfRangeMismatchResult(VesselSliceUse useMode, int bodyCount, bool containsSource) =>
        new(VesselSliceCompileStatus.Valid, useMode,
            new VesselSliceClassification(VesselAffordance.Untested, false, null, [], null, false, -1),
            null, null, Enumerable.Range(0, bodyCount).ToArray(), containsSource);

    private static VesselHarnessRunResult PortKindMismatchResult(
        VesselSliceUse useMode, int horizon, VesselWitnessScope scope, bool readied, int bodyCount, bool containsSource, uint bodyRev)
    {
        var w = new VesselAffordanceWitness(
            VesselAffordance.Resists, scope, readied, ResponseMet: false,
            VesselResistCause.PortMismatch, [], horizon, bodyRev, bodyRev);
        return new VesselHarnessRunResult(
            VesselSliceCompileStatus.Valid, useMode,
            new VesselSliceClassification(VesselAffordance.Resists, false, VesselResistCause.PortMismatch, [], w, false, 0),
            null, null, Enumerable.Range(0, bodyCount).ToArray(), containsSource);
    }

    internal static VesselGoalClause RebaseClause(VesselGoalClause cl, int offset) => cl switch
    {
        VesselCountClause cc => cc with { Lane = new VesselLaneRef(cc.Lane.Machine + offset, cc.Lane.Ref) },
        VesselWordClause wc => wc with { Lane = new VesselLaneRef(wc.Lane.Machine + offset, wc.Lane.Ref) },
        VesselFlowTerm ft => ft with
        {
            Machine = ft.Machine + offset,
            CounterpartOwners = ft.CounterpartOwners.Select(m => m + offset).ToArray(),
            PipeOwners = ft.PipeOwners.Select(m => m + offset).ToArray()
        },
        VesselPhaseGoalClause pc => pc with
        {
            Projection = new VesselProjection(
                pc.Projection.Lanes.Select(l => new VesselLaneRef(l.Machine + offset, l.Ref)).ToArray(),
                pc.Projection.Passages?.Select(p => p with { Machine = p.Machine + offset }).ToArray())
        },
        VesselExpectationGoalClause ec => ec with
        {
            Projection = new VesselProjection(
                ec.Projection.Lanes.Select(l => new VesselLaneRef(l.Machine + offset, l.Ref)).ToArray(),
                ec.Projection.Passages?.Select(p => p with { Machine = p.Machine + offset }).ToArray())
        },
        _ => cl
    };

    private static VesselLaneRef ExtractClauseSite(VesselGoalClause cl) => cl switch
    {
        VesselCountClause cc => cc.Lane,
        VesselWordClause wc => wc.Lane,
        VesselFlowTerm ft => new VesselLaneRef(ft.Machine, new VesselRef(VesselRefKind.Cell, ft.Cell ?? 0)),
        VesselExpectationGoalClause ec when ec.Projection.Lanes.Count > 0 => ec.Projection.Lanes[0],
        VesselPhaseGoalClause pc when pc.Projection.Lanes.Count > 0 => pc.Projection.Lanes[0],
        _ => new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0))
    };
}
