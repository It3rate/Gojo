using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Base record for incubated W-identity goal clauses.
/// Intentionally distinct from both <see cref="VesselGoalClause"/> and <see cref="VesselTypedClause"/>
/// so identity clauses can never enter closed Core/M1/M2/M3a switches.</summary>
public abstract record VesselIdClause;

/// <summary>Wraps any M3a <see cref="VesselTypedClause"/> (Count, Flow, Word) inside an identity goal.</summary>
public sealed record VesselIdTypedClause(VesselTypedClause Inner) : VesselIdClause;

/// <summary>Asserts whether a specific positive parcel <paramref name="ParcelId"/> is present in
/// <c>(Machine, Cell)</c> (and optionally at exact <paramref name="DepthFromHead"/>, where <c>0</c>
/// is front of FIFO / top of LIFO) across <paramref name="Window"/>.</summary>
public sealed record VesselIdParcelAtClause(
    int Machine,
    int Cell,
    int ParcelId,
    VesselTickWindow Window,
    bool Present = true,
    int? DepthFromHead = null,
    VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All,
    int? SeedPart = null) : VesselIdClause;

/// <summary>Asserts whether a specific positive parcel <paramref name="ParcelId"/> crossed in
/// <paramref name="Direction"/> (<c>Bit(After)</c> into or <c>Bit(Before)</c> out of <c>(Machine, Cell)</c>)
/// during <paramref name="Window"/>, optionally requiring retained non-erased identity (<paramref name="RequireRetained"/>).</summary>
public sealed record VesselIdParcelDeliveredClause(
    int Machine,
    int? Cell,
    int ParcelId,
    int Direction,
    IReadOnlyList<int> CounterpartOwners,
    IReadOnlyList<int> PipeOwners,
    VesselTickWindow Window,
    bool Expected = true,
    bool RequireRetained = true,
    int? SeedPart = null) : VesselIdClause;

/// <summary>Asserts the exact or relative crossing order of parcels in <paramref name="Direction"/>
/// (<c>Bit(After)</c> arrival order or <c>Bit(Before)</c> exit order) at <c>(Machine, Cell)</c>
/// during <paramref name="Window"/>. When <paramref name="ExactSequence"/> is true, anonymous <c>0</c>
/// or unlisted crossings cannot be silently filtered out.</summary>
public sealed record VesselIdOrderClause(
    int Machine,
    int? Cell,
    IReadOnlyList<int> ExpectedParcelIds,
    int Direction,
    VesselTickWindow Window,
    bool ExactSequence = true,
    IReadOnlyList<int>? SeedParts = null) : VesselIdClause;

/// <summary>One baseline or counterfactual case of an identity goal.</summary>
public sealed record VesselIdGoalCase(
    IReadOnlyList<VesselTimedEdit> Probe,
    IReadOnlyList<int> InertMachines,
    IReadOnlyList<VesselIdClause> Clauses);

/// <summary>Multi-case W-identity physical goal specification (zero English tags).</summary>
public sealed record VesselIdGoal(
    int Ticks,
    IReadOnlyList<VesselIdGoalCase> Cases);
