using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Explicit typed collateral break categories (Vote 6B).</summary>
public enum VesselTypedBreakKind
{
    None,
    Contamination,
    ProtectedDeviation,
    ExcessFlow
}

/// <summary>One port of a typed facet slice with an optional seam <paramref name="KindMap"/>.</summary>
public sealed record VesselTypedSlicePort(
    VesselPortKind Kind,
    VesselPortDir Dir,
    IReadOnlyList<int>? KindMap = null);

/// <summary>Pure data-defined typed facet slice (zero opaque delegates, zero English capability tags).
/// Driver machines sit after the body in the composed assembly; <paramref name="Response"/> clauses
/// use driver-local machine indices (<c>0..Drivers.Count-1</c>) and are rebased by the harness.</summary>
public sealed record VesselTypedSlice(
    IReadOnlyList<VesselTypedSlicePort> Ports,
    IReadOnlyList<VesselTypedMachine> Drivers,
    IReadOnlyList<VesselSliceDriverEndpoint> PortSlots,
    VesselTypedGoal Response);

/// <summary>Result of evaluating a <see cref="VesselTypedSlice"/> against a typed body with paired driver-inert control.</summary>
public sealed record VesselTypedHarnessResult(
    VesselAffordance Affordance,
    VesselTypedBreakKind BreakKind,
    VesselTypedPathCertificate? DrivenCert,
    VesselTypedPathCertificate? ControlCert,
    IReadOnlyList<VesselTypedRefusal> StitchRefusals,
    bool MeterExhausted,
    bool CallerUntouched);

/// <summary>Paired driven vs. driver-inert control harness for incubated W-typed slices (Vote 6B).
/// Routes every replay through <see cref="VesselTypedCertify.Path"/> sharing <see cref="IVesselReplayMeter"/>.</summary>
public static class VesselTypedHarness
{
    public static VesselTypedHarnessResult Evaluate(
        VesselTypedMachine body,
        VesselTypedSlice slice,
        IReadOnlyList<int> bodyPortLanes,
        IReadOnlyList<VesselTypedClause>? protectedClauses = null,
        IVesselReplayMeter? meter = null)
    {
        var beforeBody = VesselTypedText.Write([body], 1);
        if (slice.Ports.Count == 0
            || slice.Drivers.Count == 0
            || slice.PortSlots.Count != slice.Ports.Count
            || bodyPortLanes.Count != slice.Ports.Count
            || slice.Response.Cases.Count == 0)
        {
            return new VesselTypedHarnessResult(
                VesselAffordance.Untested, VesselTypedBreakKind.None, null, null, [], false, true);
        }

        // Compose [body (0), drivers (1..D)] via VesselTypedStitch
        var parts = new List<VesselTypedMachine>(1 + slice.Drivers.Count) { body.Clone() };
        foreach (var d in slice.Drivers)
            parts.Add(d.Clone());

        var bindings = new List<VesselTypedBinding>(slice.Ports.Count);
        for (var pi = 0; pi < slice.Ports.Count; pi++)
        {
            var slot = slice.PortSlots[pi];
            var bodyLane = bodyPortLanes[pi];
            var driverAbs = 1 + slot.DriverMachine;
            // Audit Claude M3: SlicePort.KindMap is defined unambiguously as driverKind -> bodyKind;
            // when DriverPublishes (body is proxy, driver is owner), invert the bijection to proxy(body) -> owner(driver)!
            var kmap = slice.Ports[pi].KindMap;
            if (slot.DriverPublishes)
            {
                var inverted = InvertIfBijection(kmap, body.KindCount, slice.Drivers[slot.DriverMachine].KindCount);
                bindings.Add(new VesselTypedBinding(0, slot.Kind, bodyLane, driverAbs, slot.Index, inverted));
            }
            else
            {
                bindings.Add(new VesselTypedBinding(driverAbs, slot.Kind, slot.Index, 0, bodyLane, kmap));
            }
        }

        var stitched = VesselTypedStitch.Stitch(parts, bindings);
        if (!stitched.Ok)
        {
            return new VesselTypedHarnessResult(
                VesselAffordance.Untested, VesselTypedBreakKind.None, null, null, stitched.Refusals, false,
                VesselTypedText.Write([body], 1) == beforeBody);
        }

        var prot = protectedClauses ?? [];

        // Build Driven goal: response clauses (rebased by +1 for body offset) + protected clauses (already in composed coords: body=0, drivers=1..D)
        var drivenCases = new List<VesselTypedGoalCase>(slice.Response.Cases.Count);
        var controlCases = new List<VesselTypedGoalCase>(slice.Response.Cases.Count);
        var allDriverIndices = Enumerable.Range(1, slice.Drivers.Count).ToArray();

        for (var ci = 0; ci < slice.Response.Cases.Count; ci++)
        {
            var rc = slice.Response.Cases[ci];
            var rebasedResp = rc.Clauses.Select(c => RebaseDriverClause(c, 1)).ToList();
            var drivenClauses = rebasedResp.Concat(prot).ToList();
            var rebasedProbe = rc.Probe.Select(e => new VesselTimedEdit(e.MachineIndex + 1, e.AtTick, e.Edit)).ToList();
            var rebasedInert = rc.InertMachines.Select(m => m + 1).ToList();

            drivenCases.Add(new VesselTypedGoalCase(rebasedProbe, rebasedInert, drivenClauses));
            // Audit Agy H2: strip driver probes from driver-inert control so driver probes cannot perturb control!
            controlCases.Add(new VesselTypedGoalCase([], allDriverIndices, prot.ToList()));
        }

        var drivenCert = VesselTypedCertify.Path(stitched.Machines, VesselPath.Empty, new VesselTypedGoal(slice.Response.Ticks, drivenCases), meter);
        if (drivenCert.MeterExhausted)
        {
            return new VesselTypedHarnessResult(
                VesselAffordance.Untested, VesselTypedBreakKind.None, drivenCert, null, [], true,
                VesselTypedText.Write([body], 1) == beforeBody);
        }

        VesselTypedPathCertificate? controlCert = null;
        if (prot.Count > 0)
        {
            controlCert = VesselTypedCertify.Path(stitched.Machines, VesselPath.Empty, new VesselTypedGoal(slice.Response.Ticks, controlCases), meter);
            if (controlCert.MeterExhausted)
            {
                return new VesselTypedHarnessResult(
                    VesselAffordance.Untested, VesselTypedBreakKind.None, drivenCert, controlCert, [], true,
                    VesselTypedText.Write([body], 1) == beforeBody);
            }
        }

        // Classify driven vs. control cleanly
        if (drivenCert.Verdict == VesselGoalVerdict.Unresolved || (controlCert is { Verdict: VesselGoalVerdict.Unresolved }))
        {
            return new VesselTypedHarnessResult(
                VesselAffordance.Untested, VesselTypedBreakKind.None, drivenCert, controlCert, [], false,
                VesselTypedText.Write([body], 1) == beforeBody);
        }

        // Check protected clauses first: breach in driven that HELD in control => Breaks!
        // Standing protection failure (unmet in BOTH driven and control) withholds Supports (Resists) without falsely claiming driver-caused Breaks!
        var responseUnmet = false;
        var standingProtectionUnmet = false;
        var breakKind = VesselTypedBreakKind.None;

        for (var ci = 0; ci < slice.Response.Cases.Count; ci++)
        {
            var respCount = slice.Response.Cases[ci].Clauses.Count;
            for (var ri = 0; ri < respCount; ri++)
            {
                var td = drivenCert.Terms.First(t => t.CaseIndex == ci && t.ClauseIndex == ri);
                if (td.Status != VesselTermStatus.Met)
                    responseUnmet = true;
            }

            for (var pi = 0; pi < prot.Count; pi++)
            {
                var dTerm = drivenCert.Terms.First(t => t.CaseIndex == ci && t.ClauseIndex == respCount + pi);
                var cTerm = controlCert!.Terms.First(t => t.CaseIndex == ci && t.ClauseIndex == pi);
                if (dTerm.Status == VesselTermStatus.Unmet && cTerm.Status == VesselTermStatus.Met)
                {
                    var isContam = IsContaminationViolation(prot[pi], dTerm);
                    if (isContam)
                        breakKind = VesselTypedBreakKind.Contamination;
                    else if (breakKind == VesselTypedBreakKind.None)
                        breakKind = VesselTypedBreakKind.ProtectedDeviation;
                }
                else if (dTerm.Status == VesselTermStatus.Unmet)
                {
                    standingProtectionUnmet = true;
                }
            }
        }

        var affordance = breakKind != VesselTypedBreakKind.None
            ? VesselAffordance.Breaks
            : (responseUnmet || standingProtectionUnmet)
                ? VesselAffordance.Resists
                : VesselAffordance.Supports;

        // Audit Agy H2: BreakKind stays None unless Affordance == Breaks!
        return new VesselTypedHarnessResult(
            affordance, breakKind, drivenCert, controlCert, [], false,
            VesselTypedText.Write([body], 1) == beforeBody);
    }

    private static bool IsContaminationViolation(VesselTypedClause clause, VesselTypedTermDiff td) => clause switch
    {
        VesselTypedFlowTerm ft => ft.Kind is not null && ft.MaxAccepted is int mx && td.ObservedAmount is int obs && obs > mx,
        VesselTypedCountClause cc => cc.Lane.Kind is not null && cc.Max is int cmx && td.ObservedAmount is int cobs && cobs > cmx,
        _ => false
    };

    private static IReadOnlyList<int>? InvertIfBijection(IReadOnlyList<int>? driverToBody, int bodyK, int driverK)
    {
        if (driverToBody is null)
            return null;
        if (driverK != bodyK || driverToBody.Count != driverK)
            return driverToBody;
        var inv = new int[bodyK];
        Array.Fill(inv, -1);
        for (var dk = 0; dk < driverK; dk++)
        {
            var bk = driverToBody[dk];
            if (bk < 0 || bk >= bodyK || inv[bk] != -1)
                return driverToBody;
            inv[bk] = dk;
        }
        return inv;
    }

    private static VesselTypedClause RebaseDriverClause(VesselTypedClause clause, int offset) => clause switch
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
}
