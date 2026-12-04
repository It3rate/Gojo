using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>One normative expectation attached to a noun template (e.g., hold stock when filled, drain by tick T).
/// Evaluated via <see cref="Plan.VesselCertify.Path"/> — strictly decoupled from structural provenance.</summary>
public sealed record VesselNormativeClause(
    VesselProjection Lanes,
    VesselExpectationContract Contract,
    int Ticks,
    IReadOnlyList<VesselTimedEdit>? Probe = null,
    IReadOnlyList<int>? ObserverPartPath = null);

/// <summary>Shared, reference-held noun template: single-machine build derivation plus normative expectations.
/// Multiple noun instances share one template instance by reference without copying.</summary>
public sealed record VesselNounTemplate(
    VesselDerivation Build,
    IReadOnlyList<VesselNormativeClause> Expectations);

/// <summary>Purely structural replay status for single-machine provenance (never conflated with normative health).
/// Missing provenance or multi-machine assemblies are <see cref="Unknown"/>, NEVER "Intact".</summary>
public enum VesselProvenanceStatus
{
    Unknown,
    Reproduces,
    Differs,
    Refused
}

/// <summary>Optional structural origin for a single-machine noun: admitted template + @0 edit diff applied after build.</summary>
public sealed record VesselNounOrigin(
    VesselNounTemplate Template,
    IReadOnlyList<string> Diff);

/// <summary>A rich noun handle inside a scene: live body reference + optional structural origin.
/// Stores zero episode traces and zero English capability tags.</summary>
public sealed record VesselNoun(
    VesselNounRef Body,
    VesselNounOrigin? Origin = null)
{
    public VesselShapeBucket ShapeBucketOf(IReadOnlyList<VesselMachine> sceneMachines) =>
        VesselShapeBucket.Of(sceneMachines, Body);

    public VesselBodyKey BodyKeyOf(
        IReadOnlyList<VesselMachine> sceneMachines,
        int maxPermutations = VesselBodyKey.DefaultPermutationCap) =>
        VesselBodyKey.Compute(sceneMachines, Body, maxPermutations);
}
