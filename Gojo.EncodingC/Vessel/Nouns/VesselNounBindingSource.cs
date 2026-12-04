using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>A scene assembly paired with its indexed <see cref="VesselNoun"/> handles.</summary>
public sealed record VesselNounScene(
    IReadOnlyList<VesselMachine> Machines,
    IReadOnlyList<VesselNoun> Nouns,
    VesselAssembly? Assembly = null);

/// <summary>Explicit exploration and metering policy for two-stage noun retrieval.</summary>
public sealed record VesselNounPolicy(
    int MaxUntestedPerAnchor = 1,
    int MaxUntestedPerPlan = 2,
    int MaxHarnessProbes = 8,
    int MaxRecordings = 2048);

/// <summary>Audit record explaining why a candidate noun binding was pruned in Stage 1.</summary>
public sealed record VesselPruneRecord(
    VesselLaneRef Target,
    VesselProfileKey Key,
    VesselAffordanceSummary Why);

/// <summary>One withheld <see cref="VesselAffordance.Untested"/> target eligible for Stage-2 bounded harness probing.
/// Captures the exact <paramref name="ForkMachines"/> snapshot on which <paramref name="Key"/> was computed.</summary>
public sealed record VesselWithheldCandidate(
    VesselNoun Noun,
    int LocalMachine,
    int PortLane,
    VesselFacetSlice Slice,
    VesselProfileKey Key,
    IReadOnlyList<VesselMachine> ForkMachines);

/// <summary>Full audit trail of pruning, withholding, write-back, surprises, and recordings across a retrieval plan.</summary>
public sealed record VesselNounReport(
    IReadOnlyList<VesselPruneRecord> Pruned,
    int UntestedWithheld,
    IReadOnlyList<(VesselProfileKey Key, VesselAffordanceWitness Witness)> WrittenBack,
    IReadOnlyList<VesselProfileKey> Surprises,
    int HarnessProbes,
    int Recordings);

/// <summary>Stage-1/Stage-2 binding source and post-certify observer plugging cleanly into M1's
/// <see cref="IVesselBindingSource"/> and <see cref="IVesselCertificateObserver"/> seams.
/// Reads <see cref="VesselSkeletonBinding.Target"/> directly (zero edit-string parsing), never silently extends
/// caller goals, checks collateral before writing Scene Supports, never writes Scene Resists on incomplete
/// multi-step prefixes, and tracks exact bound targets per path for warning annotation.</summary>
public sealed class VesselNounBindingSource : IVesselBindingSource, IVesselCertificateObserver
{
    private readonly IVesselBindingSource _inner;
    private readonly VesselNounScene _scene;
    private readonly VesselProfileStore _store;
    private readonly IVesselSliceOracle _slices;
    private readonly VesselNounPolicy _policy;
    private readonly uint _sceneRevision;
    private readonly HashSet<(int Machine, VesselRef Ref)> _callerProtectedSites;

    private readonly List<VesselPruneRecord> _pruned = [];
    private readonly HashSet<(VesselLaneRef, VesselProfileKey)> _prunedDedup = [];
    private readonly List<VesselWithheldCandidate> _withheld = [];
    private readonly HashSet<VesselProfileKey> _withheldDedup = [];
    private readonly List<(VesselProfileKey Key, VesselAffordanceWitness Witness)> _writtenBack = [];
    private readonly List<VesselProfileKey> _surprises = [];
    private readonly Dictionary<VesselSkeletonBinding, BindingContext> _emittedContexts = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<VesselLaneRef, IReadOnlyList<VesselCollateral>> _unprotectedBreakWarnings = [];
    private readonly Dictionary<string, HashSet<VesselLaneRef>> _pathTargets = new(StringComparer.Ordinal);
    private int _untestedUsedInPlan;

    private readonly record struct BindingContext(
        VesselNoun Noun,
        VesselLaneRef Target,
        VesselProfileKey Key,
        VesselAffordanceSummary SummaryAtEmission,
        VesselFacetSlice Slice,
        int Horizon);

    public VesselNounRef? PinnedTrialBody { get; set; }
    public int UntestedWithheldCount { get; private set; }
    public IReadOnlyList<VesselPruneRecord> Pruned => _pruned;
    public IReadOnlyList<VesselWithheldCandidate> WithheldCandidates => _withheld;
    public IReadOnlyList<(VesselProfileKey Key, VesselAffordanceWitness Witness)> WrittenBack => _writtenBack;
    public IReadOnlyList<VesselProfileKey> Surprises => _surprises;
    public IReadOnlyDictionary<VesselLaneRef, IReadOnlyList<VesselCollateral>> UnprotectedBreakWarnings => _unprotectedBreakWarnings;
    public IReadOnlyDictionary<string, HashSet<VesselLaneRef>> PathTargets => _pathTargets;

    public VesselNounBindingSource(
        IVesselBindingSource inner,
        VesselNounScene scene,
        VesselPhysicalGoal goal,
        VesselProfileStore store,
        IVesselSliceOracle slices,
        VesselNounPolicy policy)
    {
        _inner = inner;
        _scene = scene;
        _store = store;
        _slices = slices;
        _policy = policy;
        _sceneRevision = VesselProject.WorldRevisionOf(scene.Machines, goal.Ticks >= 0 ? goal.Ticks : 0, []);
        _callerProtectedSites = CollectCallerGoalSites(goal);
    }

    public IEnumerable<VesselSkeletonBinding> Candidates(
        VesselAnchor anchor,
        IReadOnlyList<VesselMachine> postZeroMachines,
        VesselPathCertificate currentCert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        IReadOnlySet<int>? allowedActors)
    {
        var raw = _inner.Candidates(anchor, postZeroMachines, currentCert, goal, regime, allowedActors).ToList();
        if (raw.Count == 0)
            return raw;

        if (PinnedTrialBody is VesselNounRef pinned)
        {
            raw = raw.Where(b =>
                b.Target is null
                || !TryFindNoun(b.Target.Value.Machine, out var targetNoun)
                || targetNoun.Body == pinned).ToList();
        }

        var slice = _slices.SliceFor(anchor, goal, postZeroMachines);
        if (slice is null)
            return raw;

        var compiled = VesselSliceCompile.Compile(slice);
        if (compiled.Status != VesselSliceCompileStatus.Valid)
            return raw;

        var tier0 = new List<VesselSkeletonBinding>();
        var tier1 = new List<VesselSkeletonBinding>();
        var tier2 = new List<VesselSkeletonBinding>();
        var tier3 = new List<VesselSkeletonBinding>();

        var untestedForAnchor = 0;

        foreach (var b in raw)
        {
            if (b.Target is not VesselLaneRef target || !TryFindNoun(target.Machine, out var noun))
            {
                tier1.Add(b);
                continue;
            }

            var localM = target.Machine - noun.Body.FirstMachine;
            var portLane = FindPortLane(postZeroMachines[target.Machine], target.Ref);
            if (portLane < 0)
            {
                tier1.Add(b);
                continue;
            }

            var bodyKey = VesselBodyKey.Compute(postZeroMachines, noun.Body);
            var facetMap = $"0->{localM}.{portLane}";
            var pKey = new VesselProfileKey(bodyKey, compiled.Key, facetMap);
            var summary = _store.Summarize(pKey, goal.Ticks, _sceneRevision);

            // 1. Matching-horizon Resists -> prune
            if (summary.Verdict == VesselAffordance.Resists)
            {
                if (_prunedDedup.Add((target, pKey)))
                    _pruned.Add(new VesselPruneRecord(target, pKey, summary));
                continue;
            }

            // 2. Breaks -> prune ONLY when a collateral site is protected by a caller goal clause!
            if (summary.Verdict == VesselAffordance.Breaks)
            {
                if (IsGoalProtected(noun.Body, summary.Collateral))
                {
                    if (_prunedDedup.Add((target, pKey)))
                        _pruned.Add(new VesselPruneRecord(target, pKey, summary));
                    continue;
                }

                // Unprotected Breaks: never silently extend caller goal -> demote to Tier 3 + annotate!
                _unprotectedBreakWarnings[target] = summary.Collateral;
                _emittedContexts[b] = new BindingContext(noun, target, pKey, summary, slice, goal.Ticks);
                tier3.Add(b);
                continue;
            }

            // 3. Ready Supports -> Tier 0
            if (summary.Verdict == VesselAffordance.Supports && !summary.Readied)
            {
                _emittedContexts[b] = new BindingContext(noun, target, pKey, summary, slice, goal.Ticks);
                tier0.Add(b);
                continue;
            }

            // 4. Untested (or Readied-only Supports) -> Tier 2 under hard exploration ration!
            if (untestedForAnchor < _policy.MaxUntestedPerAnchor && _untestedUsedInPlan < _policy.MaxUntestedPerPlan)
            {
                untestedForAnchor++;
                _untestedUsedInPlan++;
                _emittedContexts[b] = new BindingContext(noun, target, pKey, summary, slice, goal.Ticks);
                tier2.Add(b);
            }
            else
            {
                UntestedWithheldCount++;
                if (summary.Verdict == VesselAffordance.Untested && _withheldDedup.Add(pKey))
                {
                    var snapshot = postZeroMachines.Select(m => m.Clone()).ToList();
                    _withheld.Add(new VesselWithheldCandidate(noun, localM, portLane, slice, pKey, snapshot));
                }
            }
        }

        var ordered = new List<VesselSkeletonBinding>(tier0.Count + tier1.Count + tier2.Count + tier3.Count);
        ordered.AddRange(tier0);
        ordered.AddRange(tier1);
        ordered.AddRange(tier2);
        ordered.AddRange(tier3);
        return ordered;
    }

    public void Observed(VesselPathCertificate cert, VesselSkeletonBinding? lastBinding)
    {
        if (lastBinding is null)
            return;

        // Track exact bound targets per canonical path key for accurate warning annotation (including Signal targets!)
        var pathKey = VesselPlanner.CanonicalPathKey(cert.Path);
        if (lastBinding.Target is VesselLaneRef bTarget)
        {
            if (!_pathTargets.TryGetValue(pathKey, out var set))
            {
                set = [];
                _pathTargets[pathKey] = set;
            }
            set.Add(bTarget);
        }

        if (!_emittedContexts.TryGetValue(lastBinding, out var ctx))
            return;
        if (cert.MeterExhausted || cert.Refusal != VesselTraceRefusalKind.None || cert.Verdict == VesselGoalVerdict.Unresolved)
            return;

        // Never attribute a live-edited (AtTick > 0) modification of the noun back to the unmodified noun's key!
        if (cert.Path.Steps.Any(s => s.AtTick > 0 && ctx.Noun.Body.Contains(s.MachineIndex)))
            return;

        // Compute BodyKey on the actual @0 fork when Repair edits touched the noun itself!
        var writeKey = ctx.Key;
        var forkMachines = _scene.Machines;
        var nounEditedAtZero = cert.Path.Steps.Any(s => s.AtTick == 0 && ctx.Noun.Body.Contains(s.MachineIndex));
        if (nounEditedAtZero)
        {
            var copy = _scene.Machines.Select(m => m.Clone()).ToList();
            foreach (var st in cert.Path.Steps)
            {
                if (st.AtTick != 0)
                    continue;
                if (!VesselEdits.TryApply(copy[st.MachineIndex], st.Edit, out _))
                    return;
            }
            forkMachines = copy;
            writeKey = ctx.Key with { Body = VesselBodyKey.Compute(copy, ctx.Noun.Body) };
        }

        var pathRev = cert.PathWorldRevisions.Count > 0 ? cert.PathWorldRevisions[0] : _sceneRevision;

        if (cert.Verdict == VesselGoalVerdict.Reached)
        {
            // Check body-local collateral (P~ rupture or body exterior loss) BEFORE ever writing clean Scene Supports!
            var sceneCollateral = DetectSceneCollateralOnNoun(forkMachines, ctx.Noun.Body, cert);
            if (sceneCollateral.Count > 0)
            {
                var bw = new VesselAffordanceWitness(
                    VesselAffordance.Breaks,
                    VesselWitnessScope.Scene,
                    Readied: false,
                    ResponseMet: true,
                    Resist: null,
                    Collateral: sceneCollateral,
                    Horizon: ctx.Horizon,
                    WorldRevision: _sceneRevision,
                    ControlWorldRevision: pathRev);
                _store.Record(writeKey, bw);
                _writtenBack.Add((writeKey, bw));
                _unprotectedBreakWarnings[ctx.Target] = sceneCollateral;
                return;
            }

            var w = new VesselAffordanceWitness(
                VesselAffordance.Supports,
                VesselWitnessScope.Scene,
                Readied: false,
                ResponseMet: true,
                Resist: null,
                Collateral: [],
                Horizon: ctx.Horizon,
                WorldRevision: _sceneRevision,
                ControlWorldRevision: pathRev);
            _store.Record(writeKey, w);
            _writtenBack.Add((writeKey, w));
        }
        else if (cert.Verdict == VesselGoalVerdict.NotReached)
        {
            // Only write Scene Resists when this binding was the SOLE step on the path (incomplete multi-step prefixes
            // must NOT poison valid nouns with fabricated Resists!).
            if (cert.Path.StepCount != lastBinding.StepWeight)
                return;

            var pr = cert.Pressures.Count > 0 ? cert.Pressures[0] : null;
            var cause = VesselCollateralClassifier.ExtractResistCause(pr);
            var w = new VesselAffordanceWitness(
                VesselAffordance.Resists,
                VesselWitnessScope.Scene,
                Readied: false,
                ResponseMet: false,
                Resist: cause,
                Collateral: [],
                Horizon: ctx.Horizon,
                WorldRevision: _sceneRevision,
                ControlWorldRevision: pathRev);
            _store.Record(writeKey, w);
            _writtenBack.Add((writeKey, w));

            // Surprise: a Tier-0 (Supports) candidate failed live in this scene!
            if (ctx.SummaryAtEmission.Verdict == VesselAffordance.Supports && !_surprises.Contains(writeKey))
                _surprises.Add(writeKey);
        }
    }

    private static List<VesselCollateral> DetectSceneCollateralOnNoun(
        IReadOnlyList<VesselMachine> forkMachines,
        VesselNounRef body,
        VesselPathCertificate cert)
    {
        var list = new List<VesselCollateral>();
        var dormantSpares = new HashSet<(int Machine, int Pipe)>();
        var exteriors = new HashSet<(int Machine, int Cell)>();

        for (var i = 0; i < body.MachineCount; i++)
        {
            var absM = body.FirstMachine + i;
            if (absM < 0 || absM >= forkMachines.Count)
                continue;
            var m = forkMachines[absM];
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                if (m.Pipes[pk].Spare && !m.Pipes[pk].Active)
                    dormantSpares.Add((absM, pk));
            }
            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (m.Cap[ci] is null && !m.Proxy.ContainsKey(ci))
                    exteriors.Add((absM, ci));
            }
        }

        if (dormantSpares.Count == 0 && exteriors.Count == 0)
            return list;

        var seenRupture = new HashSet<(int, int)>();
        var seenExt = new HashSet<(int, int)>();
        foreach (var pr in cert.Pressures)
        {
            if (pr is null)
                continue;
            foreach (var tr in pr.Transfers)
            {
                if (dormantSpares.Contains((tr.PipeMachine, tr.Pipe)) && seenRupture.Add((tr.PipeMachine, tr.Pipe)))
                {
                    list.Add(new VesselCollateral(
                        VesselBreakKind.Rupture,
                        tr.SrcOwnerMachine - body.FirstMachine,
                        new VesselRef(VesselRefKind.Cell, tr.SrcOwnerCell),
                        tr.Tick,
                        PipeIndex: tr.Pipe));
                }
                if (body.Contains(tr.SrcOwnerMachine)
                    && exteriors.Contains((tr.DstOwnerMachine, tr.DstOwnerCell))
                    && seenExt.Add((tr.SrcOwnerMachine, tr.SrcOwnerCell)))
                {
                    list.Add(new VesselCollateral(
                        VesselBreakKind.ExteriorLoss,
                        tr.SrcOwnerMachine - body.FirstMachine,
                        new VesselRef(VesselRefKind.Cell, tr.SrcOwnerCell),
                        tr.Tick,
                        PipeIndex: tr.Pipe));
                }
            }
        }
        return list;
    }

    private bool TryFindNoun(int machineIndex, out VesselNoun noun)
    {
        foreach (var n in _scene.Nouns)
        {
            if (n.Body.Contains(machineIndex))
            {
                noun = n;
                return true;
            }
        }
        noun = default!;
        return false;
    }

    private static int FindPortLane(VesselMachine m, VesselRef r)
    {
        for (var i = 0; i < m.Port.Count; i++)
        {
            if (m.Port[i] == r)
                return i;
        }
        return -1;
    }

    private bool IsGoalProtected(VesselNounRef body, IReadOnlyList<VesselCollateral> collateral)
    {
        foreach (var col in collateral)
        {
            var absMachine = body.FirstMachine + col.Machine;
            if (_callerProtectedSites.Contains((absMachine, col.Site)))
                return true;
            // Check cell-indexed landmarks ONLY (n, m, p, o, q — NEVER pipe landmarks like t0 or f0!)
            if (absMachine >= 0 && absMachine < _scene.Machines.Count && col.Site.Kind == VesselRefKind.Cell)
            {
                var m = _scene.Machines[absMachine];
                for (var li = 0; li < m.Marks.Count; li++)
                {
                    var mk = m.Marks[li];
                    if (mk.Atom is { Length: >= 2 }
                        && VesselBodyKey.IsCellAtomLetter(mk.Atom[0])
                        && int.TryParse(mk.Atom.AsSpan(1), out var ci)
                        && ci == col.Site.Index)
                    {
                        if (_callerProtectedSites.Contains((absMachine, new VesselRef(VesselRefKind.Landmark, li))))
                            return true;
                    }
                }
            }
        }
        return false;
    }

    private static HashSet<(int Machine, VesselRef Ref)> CollectCallerGoalSites(VesselPhysicalGoal goal)
    {
        var set = new HashSet<(int, VesselRef)>();
        foreach (var gc in goal.Cases)
        {
            foreach (var cl in gc.Clauses)
            {
                switch (cl)
                {
                    case VesselCountClause cc:
                        set.Add((cc.Lane.Machine, cc.Lane.Ref));
                        break;
                    case VesselWordClause wc:
                        set.Add((wc.Lane.Machine, wc.Lane.Ref));
                        break;
                    case VesselFlowTerm ft when ft.Cell is int fc:
                        set.Add((ft.Machine, new VesselRef(VesselRefKind.Cell, fc)));
                        break;
                    case VesselExpectationGoalClause ec:
                        foreach (var l in ec.Projection.Lanes)
                            set.Add((l.Machine, l.Ref));
                        break;
                    case VesselPhaseGoalClause pc:
                        foreach (var l in pc.Projection.Lanes)
                            set.Add((l.Machine, l.Ref));
                        break;
                }
            }
        }
        return set;
    }
}
