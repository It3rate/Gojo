using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Maps a planner anchor + goal to a data-defined <see cref="VesselFacetSlice"/> purely from structure
/// (zero English labels, zero Lens reads). Returning <c>null</c> means pass-through in M1 order.</summary>
public interface IVesselSliceOracle
{
    VesselFacetSlice? SliceFor(
        VesselAnchor anchor,
        VesselPhysicalGoal goal,
        IReadOnlyList<VesselMachine> machines);
}

/// <summary>Always returns <c>null</c> (used to verify exact M1 baseline equivalence).</summary>
public sealed class VesselNullSliceOracle : IVesselSliceOracle
{
    public VesselFacetSlice? SliceFor(
        VesselAnchor anchor,
        VesselPhysicalGoal goal,
        IReadOnlyList<VesselMachine> machines) => null;
}

/// <summary>Pure structural oracle: when an anchor targets an open formal proxy on a single driver machine
/// whose goal clauses are grounded on that machine, derives the corresponding 1-port material slice.</summary>
public sealed class VesselStructuralSliceOracle : IVesselSliceOracle
{
    public VesselFacetSlice? SliceFor(
        VesselAnchor anchor,
        VesselPhysicalGoal goal,
        IReadOnlyList<VesselMachine> machines)
    {
        if (goal.Cases.Count == 0 || goal.Ticks < 1)
            return null;

        var drvIdx = anchor.Machine;
        if (drvIdx < 0 || drvIdx >= machines.Count)
            return null;
        var drv = machines[drvIdx];

        // Locate a single formal proxy cell on the driver machine
        int? formalProxy = null;
        foreach (var (ci, ep) in drv.Proxy)
        {
            if (ep.Formal)
            {
                if (formalProxy is not null)
                    return null; // Ambiguous multi-slot driver -> stay pass-through
                formalProxy = ci;
            }
        }
        if (formalProxy is null)
            return null;

        // Project goal clauses grounded strictly on drvIdx and rebase to driver index 0
        var baseCase = goal.Cases[0];
        var drvClauses = new List<VesselGoalClause>();
        foreach (var cl in baseCase.Clauses)
        {
            if (IsGroundedOnMachine(cl, drvIdx))
                drvClauses.Add(VesselHarness.RebaseClause(cl, -drvIdx));
        }
        if (drvClauses.Count == 0)
            return null;

        var drvProbes = new List<VesselTimedEdit>();
        foreach (var pe in baseCase.Probe)
        {
            if (pe.MachineIndex == drvIdx)
                drvProbes.Add(new VesselTimedEdit(0, pe.AtTick, pe.Edit));
        }

        // Determine direction purely from pipe incidence on formalProxy
        var pushesIntoBody = drv.Pipes.Any(p => p.B == formalProxy.Value);
        var dir = pushesIntoBody ? VesselPortDir.In : VesselPortDir.Out;

        var response = new VesselPhysicalGoal(goal.Ticks, [new VesselGoalCase(drvProbes, [], drvClauses)]);
        var slice = new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, dir)],
            Drivers: [drv.Clone()],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, formalProxy.Value, DriverPublishes: false)],
            Response: response);

        return VesselSliceCompile.Compile(slice).Status == VesselSliceCompileStatus.Valid ? slice : null;
    }

    private static bool IsGroundedOnMachine(VesselGoalClause cl, int mi) => cl switch
    {
        VesselCountClause cc => cc.Lane.Machine == mi,
        VesselWordClause wc => wc.Lane.Machine == mi,
        VesselFlowTerm ft => ft.Machine == mi
            && ft.CounterpartOwners.All(m => m == mi)
            && ft.PipeOwners.All(m => m == mi),
        VesselExpectationGoalClause ec => ec.Projection.Lanes.Count > 0
            && ec.Projection.Lanes.All(l => l.Machine == mi),
        VesselPhaseGoalClause pc => pc.Projection.Lanes.Count > 0
            && pc.Projection.Lanes.All(l => l.Machine == mi),
        _ => false
    };
}
