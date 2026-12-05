using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>Inclusive tick window <c>[First, Last]</c>.</summary>
public readonly record struct VesselTickWindow(int First, int Last);

/// <summary>Temporal quantifier over a <see cref="VesselTickWindow"/>.</summary>
public enum VesselWindowQuantifier
{
    All,
    Exists
}

/// <summary>Base record for English-free structural/behavioral goal clauses.</summary>
public abstract record VesselGoalClause;

/// <summary>Integer count constraint on a cell lane over a tick window.
/// Destination room constraints are expressed directly via <c>Max = cap - requiredRoom</c>.</summary>
public sealed record VesselCountClause(
    VesselLaneRef Lane,
    VesselTickWindow Window,
    int? Min = null,
    int? Max = null,
    VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All) : VesselGoalClause;

/// <summary>4-state ODV word mask constraint on any landmark, goal, or socket lane.</summary>
public sealed record VesselWordClause(
    VesselLaneRef Lane,
    VesselTickWindow Window,
    int WantMask,
    bool Certain = true,
    VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All) : VesselGoalClause;

/// <summary>Origin and agency constraint over accepted material crossings resolved through proxies.
/// <paramref name="Cell"/> = <c>null</c> matches any owned cell of <paramref name="Machine"/>.
/// <paramref name="Direction"/> is <c>Bit(After)</c> (into cell) or <c>Bit(Before)</c> (out of cell).
/// Empty owner lists mean unconstrained. Optional <paramref name="Kind"/> filters to one local kind on <paramref name="Machine"/>.</summary>
public sealed record VesselFlowTerm(
    int Machine,
    int? Cell,
    int Direction,
    IReadOnlyList<int> CounterpartOwners,
    IReadOnlyList<int> PipeOwners,
    VesselTickWindow Window,
    int MinAccepted = 1,
    int? MaxAccepted = null,
    int? Kind = null) : VesselGoalClause;

/// <summary>Asserts whether a specific positive parcel <paramref name="ParcelId"/> is present in
/// <c>(Machine, Cell)</c> (and optionally at exact <paramref name="DepthFromHead"/>, where <c>0</c>
/// is front of FIFO / top of LIFO) across <paramref name="Window"/>.</summary>
public sealed record VesselParcelAtClause(
    int Machine,
    int Cell,
    int ParcelId,
    VesselTickWindow Window,
    bool Present = true,
    int? DepthFromHead = null,
    VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All,
    int? SeedPart = null) : VesselGoalClause;

/// <summary>Asserts whether a specific positive parcel <paramref name="ParcelId"/> crossed in
/// <paramref name="Direction"/> (<c>Bit(After)</c> into or <c>Bit(Before)</c> out of <c>(Machine, Cell)</c>)
/// during <paramref name="Window"/>, optionally requiring retained non-erased identity (<paramref name="RequireRetained"/>).</summary>
public sealed record VesselParcelDeliveredClause(
    int Machine,
    int? Cell,
    int ParcelId,
    int Direction,
    IReadOnlyList<int> CounterpartOwners,
    IReadOnlyList<int> PipeOwners,
    VesselTickWindow Window,
    bool Expected = true,
    bool RequireRetained = true,
    int? SeedPart = null) : VesselGoalClause;

/// <summary>Asserts the exact or relative crossing order of parcels in <paramref name="Direction"/>
/// (<c>Bit(After)</c> arrival order or <c>Bit(Before)</c> exit order) at <c>(Machine, Cell)</c>
/// during <paramref name="Window"/>. When <paramref name="ExactSequence"/> is true, anonymous <c>0</c>
/// or unlisted crossings cannot be silently filtered out.</summary>
public sealed record VesselOrderClause(
    int Machine,
    int? Cell,
    IReadOnlyList<int> ExpectedParcelIds,
    int Direction,
    VesselTickWindow Window,
    bool ExactSequence = true,
    IReadOnlyList<int>? SeedParts = null) : VesselGoalClause;

/// <summary>An M4A/M4B reading used as a goal term, evaluated on the same certified replay as every other clause
/// of its case. The reading must name only the factual case (its interventions carry no probe edits).</summary>
public sealed record VesselReadingClause(Readings.VesselReading Reading) : VesselGoalClause;

/// <summary>Wraps Core <see cref="VesselPhase.Check"/> directly.</summary>
public sealed record VesselPhaseGoalClause(
    VesselProjection Projection,
    VesselPhaseContract Contract,
    bool RequireEstablished = true) : VesselGoalClause;

/// <summary>Wraps Core <see cref="VesselExpectation.Evaluate"/> directly.</summary>
public sealed record VesselExpectationGoalClause(
    VesselProjection Projection,
    VesselExpectationContract Contract) : VesselGoalClause;

/// <summary>Wraps Core <see cref="VesselExpectation.CheckPassivity"/> directly.</summary>
public sealed record VesselPassivityGoalClause(
    IReadOnlyList<int> ObserverPartPath) : VesselGoalClause;

/// <summary>One baseline or counterfactual case of a goal.
/// <paramref name="InertMachines"/> have all their pipes cut at @0 AFTER the candidate path's @0 edits,
/// so pipes added to an inert participant by a repair are also withheld.</summary>
public sealed record VesselGoalCase(
    IReadOnlyList<VesselTimedEdit> Probe,
    IReadOnlyList<int> InertMachines,
    IReadOnlyList<VesselGoalClause> Clauses);

/// <summary>Multi-case physical goal specification without English strings or domain enums.</summary>
public sealed record VesselPhysicalGoal(
    int Ticks,
    IReadOnlyList<VesselGoalCase> Cases,
    VesselProjection? Focus = null);

public enum VesselGoalVerdict
{
    Reached,
    NotReached,
    Unresolved
}

public enum VesselTermStatus
{
    Met,
    Unmet,
    Unobserved,
    Open,
    AbsentRole,
    Refused
}

/// <summary>Per-clause certified evaluation result with ODV gap direction and exact witness.</summary>
public sealed record VesselGoalTermDiff(
    int CaseIndex,
    int ClauseIndex,
    VesselTermStatus Status,
    int GapDirection,
    int? FirstFailTick,
    int? ObservedAmount,
    VesselPhaseEvidence? PhaseEvidence,
    VesselExpectationEvidence? ExpectationEvidence,
    VesselPassivityEvidence? PassivityEvidence)
{
    public bool IdentityErased { get; init; }
}

/// <summary>Structured goal evaluation summary supporting honest partial-progress inspection.</summary>
public sealed record VesselGoalDiff(
    VesselGoalVerdict Verdict,
    IReadOnlyList<VesselGoalTermDiff> Terms,
    IReadOnlyList<uint> CaseWorldRevisions,
    int MetCount,
    int UnmetCount,
    int UnresolvedCount);
