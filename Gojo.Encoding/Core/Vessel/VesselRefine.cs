namespace Gojo.Encoding.Core.Vessel;

public enum VesselRefineVerdict
{
    /// <summary>Every declared probe ran and the child met the parent contract in each.</summary>
    Refines,

    /// <summary>Some probe ran and the child broke the parent contract; the first one is named.</summary>
    Violated,

    /// <summary>No violation was seen, but some probe could not decide (or there were none).</summary>
    Unresolved
}

public enum VesselRefineCause
{
    None,

    /// <summary>A forbidden state, transition or anchor in a phase contract.</summary>
    PhaseViolated,

    /// <summary>The parent promises an occurrence; the child ran to its horizon without it.</summary>
    NotDelivered,

    /// <summary>An expectation contract deviated.</summary>
    Deviated,

    /// <summary>A declared probe has no lane mapping in this child (<c>Projection == null</c>).</summary>
    MissingProbe,

    /// <summary>A probe edit or world step was refused.</summary>
    RefusedProbe,

    /// <summary>A role was absent or open, a read stayed unknown, or the horizon was too short.</summary>
    Undecided,

    NoProbes
}

/// <summary>One declared probe for <see cref="VesselRefine"/>, allowing per-probe lane
/// mappings and horizons. A <c>null</c> <paramref name="Projection"/> marks a missing role
/// mapping explicitly rather than collapsing it into a refusal.</summary>
public sealed record VesselRefineProbe(
    VesselProjection? Projection,
    int Ticks,
    IReadOnlyList<VesselTimedEdit>? Edits = null);

/// <summary>One probe's outcome: at most one of the two evidence kinds is set (both null
/// when <see cref="VesselRefineProbe.Projection"/> was null).</summary>
public sealed record VesselRefineCase(int Probe, VesselPhaseEvidence? Phase, VesselExpectationEvidence? Expectation);

/// <summary>Scoped REFINE evidence: never a bare yes/no. It names the first violating
/// probe and tick, keeps every case, and states the scope (the declared probe suite and horizon).</summary>
public sealed record VesselRefineEvidence(
    VesselRefineVerdict Verdict,
    VesselRefineCause Cause,
    int? FirstViolatingProbe,
    int? FirstViolatingTick,
    IReadOnlyList<VesselRefineCase> Cases,
    string Scope);

/// <summary>REFINE as behavioral subtyping: a child refines a parent contract when, over the
/// declared probe suite and through the declared lane mapping, it satisfies that contract in
/// every probe. Contract and suite are declared before the runs; nothing is learned from them.
/// A probe is a list of timed edits applied to an isolated copy (empty for "as built").</summary>
public static class VesselRefine
{
    public static VesselRefineEvidence Check(
        VesselPhaseContract parent,
        VesselAssembly child,
        VesselProjection lanes,
        IReadOnlyList<IReadOnlyList<VesselTimedEdit>> probes,
        int ticks) =>
        Check(parent, child, [.. probes.Select(ed => new VesselRefineProbe(lanes, ticks, ed))]);

    public static VesselRefineEvidence Check(
        VesselPhaseContract parent,
        VesselAssembly child,
        IReadOnlyList<VesselRefineProbe> probes)
    {
        var cases = new List<VesselRefineCase>(probes.Count);
        (VesselRefineCause, int?)? violation = null;
        int? violatingProbe = null;
        VesselRefineCause? unresolved = null;
        for (var pi = 0; pi < probes.Count; pi++)
        {
            var probe = probes[pi];
            if (probe.Projection is not { } lanes)
            {
                cases.Add(new VesselRefineCase(pi, null, null));
                unresolved ??= VesselRefineCause.MissingProbe;
                continue;
            }
            var e = VesselPhase.Check(parent, VesselOperators.View(child, lanes, probe.Ticks, probe.Edits));
            cases.Add(new VesselRefineCase(pi, e, null));
            (VesselRefineCause, int?)? v = e switch
            {
                { Verdict: VesselPhaseVerdict.Violated } => (VesselRefineCause.PhaseViolated, e.Tick),
                { Verdict: VesselPhaseVerdict.NotEstablished, Cause: VesselPhaseCause.Horizon } => (VesselRefineCause.NotDelivered, e.Horizon),
                _ => null
            };
            if (v is not null && violation is null)
            {
                violation = v;
                violatingProbe = pi;
            }
            if (v is null && e.Verdict != VesselPhaseVerdict.Established)
                unresolved ??= e.Cause == VesselPhaseCause.Refusal ? VesselRefineCause.RefusedProbe : VesselRefineCause.Undecided;
        }
        return Conclude(cases, violation, violatingProbe, unresolved, probes);
    }

    public static VesselRefineEvidence Check(
        VesselExpectationContract parent,
        VesselAssembly child,
        VesselProjection lanes,
        IReadOnlyList<IReadOnlyList<VesselTimedEdit>> probes,
        int ticks) =>
        Check(parent, child, [.. probes.Select(ed => new VesselRefineProbe(lanes, ticks, ed))]);

    public static VesselRefineEvidence Check(
        VesselExpectationContract parent,
        VesselAssembly child,
        IReadOnlyList<VesselRefineProbe> probes)
    {
        var cases = new List<VesselRefineCase>(probes.Count);
        (VesselRefineCause, int?)? violation = null;
        int? violatingProbe = null;
        VesselRefineCause? unresolved = null;
        for (var pi = 0; pi < probes.Count; pi++)
        {
            var probe = probes[pi];
            if (probe.Projection is not { } lanes)
            {
                cases.Add(new VesselRefineCase(pi, null, null));
                unresolved ??= VesselRefineCause.MissingProbe;
                continue;
            }
            var e = VesselExpectation.Evaluate(parent, child, lanes, probe.Ticks, probe.Edits);
            cases.Add(new VesselRefineCase(pi, null, e));
            if (e.Verdict == VesselExpectationVerdict.Deviating && violation is null)
            {
                violation = (VesselRefineCause.Deviated, e.FirstDeviationTick);
                violatingProbe = pi;
            }
            if (e.Verdict == VesselExpectationVerdict.Unresolved)
                unresolved ??= e.Cause == VesselExpectationCause.Refusal ? VesselRefineCause.RefusedProbe : VesselRefineCause.Undecided;
        }
        return Conclude(cases, violation, violatingProbe, unresolved, probes);
    }

    private static VesselRefineEvidence Conclude(
        IReadOnlyList<VesselRefineCase> cases,
        (VesselRefineCause Cause, int? Tick)? violation,
        int? probe,
        VesselRefineCause? unresolved,
        IReadOnlyList<VesselRefineProbe> probes)
    {
        var maxTicks = probes.Count == 0 ? 0 : probes.Max(p => p.Ticks);
        var scope = $"{probes.Count} declared probe(s), horizon {maxTicks}: this suite only";
        if (probes.Count == 0)
            return new(VesselRefineVerdict.Unresolved, VesselRefineCause.NoProbes, null, null, cases, scope);
        if (violation is { } v)
            return new(VesselRefineVerdict.Violated, v.Cause, probe, v.Tick, cases, scope);
        return unresolved is { } u
            ? new(VesselRefineVerdict.Unresolved, u, null, null, cases, scope)
            : new(VesselRefineVerdict.Refines, VesselRefineCause.None, null, null, cases, scope);
    }
}
