using System.Text;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;

namespace Gojo.EncodingC.Vessel;

// ---- Forensic side-effects & discriminating clues (zero floats, zero English strings) ---------

public enum VesselSideEffectKind
{
    StockChanged,
    ParcelMoved,
    SocketChanged,
    RecipeRan
}

public readonly record struct VesselForensicSideEffect(
    VesselSideEffectKind Kind,
    int Machine,
    int LocusA,
    int LocusB,
    int StartValue,
    int EndValue);

public enum VesselClueKind
{
    EndStock,
    EndParcelHost,
    EndSocketOcclusion,
    EndSocketWord,
    EndRecipeCount,
    IntermediateStock,
    IntermediateParcelHost,
    IntermediateSocketOcclusion,
    IntermediateEventStep
}

/// <summary>A single minimal observation separating two distinct certified stories.</summary>
public sealed record VesselDiscriminatingClue(
    int StoryIndexA,
    int StoryIndexB,
    VesselClueKind Kind,
    int Tick,
    int Machine,
    int LocusA,
    int LocusB,
    int ValueA,
    int ValueB,
    bool RequiresIntermediateTick);

/// <summary>One certified narrative story with its actions, chronological event path,
/// end-state fingerprint, and forensic side-effects relative to t=0.</summary>
public sealed record VesselNarrativeStory(
    IReadOnlyList<VesselTimedEdit> Actions,
    VesselEventPath EventPath,
    VesselPathCertificate Certificate,
    IReadOnlyList<VesselForensicSideEffect> SideEffects,
    string CanonicalActionKey,
    string EndStateFingerprint);

/// <summary>Comparison of anchor-guided planning vs. bounded brute-force live actuation search.</summary>
public sealed record VesselMysteryComparison(
    VesselStateDiffResult SmartResult,
    IReadOnlyList<VesselNarrativeStory> SmartStories,
    IReadOnlyList<VesselNarrativeStory> BruteForceStories,
    int BruteForceCandidatesChecked,
    int? SmartMinCost,
    int? BruteForceMinCost,
    bool SmartMissedReachableStory,
    bool SmartMissedOptimalCost,
    IReadOnlyList<VesselDiscriminatingClue> DiscriminatingClues,
    bool EndStatesObservationallyIdentical);

/// <summary>Distinct reachable ending discovered from a Start world under bounded Live actuations.</summary>
public sealed record VesselReachableEnding(
    string EndStateFingerprint,
    VesselNarrativeStory RepresentativeStory,
    int VariantCount);

/// <summary>Milestone 6 Phase 1 experimental helper: compares anchor-guided planning against
/// bounded brute-force Live actuation enumeration, extracts forensic side-effects, finds
/// minimal discriminating clues between ambiguous stories, and enumerates multi-ending worlds.</summary>
public static class VesselM6MysteryExplorer
{
    /// <summary>Runs both anchor-guided planning (<see cref="VesselStateDiffExplorer.Solve"/>)
    /// and bounded brute-force Live actuation search on the same lowered goal, then extracts
    /// forensic side-effects and minimal discriminating clues across all reachable stories.</summary>
    public static VesselMysteryComparison Analyze(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        VesselGoalTarget target,
        int bruteMaxDepth = 2,
        int[]? bruteTickGrid = null,
        bool bruteMinimalCostOnly = true,
        bool bruteIncludeCuts = true,
        VesselPlanBudget? smartBudget = null,
        IVesselReplayMeter? meter = null)
    {
        var smart = VesselStateDiffExplorer.Solve(machines, ticks, target, VesselRegime.Live, smartBudget, meter);
        var smartStories = smart.Certificates.Select(BuildStory).ToList();

        var (bruteStories, checkedCount) = ExploreBruteForce(
            machines, ticks, smart.LoweredGoal, bruteMaxDepth, bruteTickGrid, bruteMinimalCostOnly, bruteIncludeCuts, meter);

        int? smartMin = smartStories.Count > 0 ? smartStories.Min(s => s.Actions.Count) : null;
        int? bruteMin = bruteStories.Count > 0 ? bruteStories.Min(s => s.Actions.Count) : null;

        var smartKeys = new HashSet<string>(smartStories.Select(s => s.CanonicalActionKey), StringComparer.Ordinal);
        var smartEventKeys = new HashSet<string>(smartStories.Select(EventSignature), StringComparer.Ordinal);

        var missedOptimal = bruteMin is int bm && (smartMin is not int sm || bm < sm);
        var missedAny = missedOptimal || bruteStories.Any(b => !smartEventKeys.Contains(EventSignature(b)) && !smartKeys.Contains(b.CanonicalActionKey));

        var storyPool = bruteStories.Count > 0 ? bruteStories : smartStories;
        var clues = FindDiscriminatingClues(storyPool, ticks);
        var endIdentical = storyPool.Count >= 2
            && storyPool.Select(s => s.EndStateFingerprint).Distinct(StringComparer.Ordinal).Count() == 1;

        return new VesselMysteryComparison(
            smart,
            smartStories,
            bruteStories,
            checkedCount,
            smartMin,
            bruteMin,
            missedAny,
            missedOptimal,
            clues,
            endIdentical);
    }

    /// <summary>Bounded brute-force enumerator over legal non-fiat Live actuations (`recruit`/`cut`
    /// on declared pipes and recipes). Every candidate is certified strictly through
    /// <see cref="VesselCertify.Path"/>.</summary>
    public static (IReadOnlyList<VesselNarrativeStory> Stories, int CandidatesChecked) ExploreBruteForce(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        VesselPhysicalGoal goal,
        int maxDepth = 2,
        int[]? tickGrid = null,
        bool minimalCostOnly = true,
        bool includeCuts = true,
        IVesselReplayMeter? meter = null)
    {
        var grid = tickGrid ?? Enumerable.Range(1, ticks > 1 ? ticks : 1).ToArray();
        var primitives = CollectLivePrimitives(machines, includeCuts);
        var winners = new List<VesselNarrativeStory>();
        var seenActions = new HashSet<string>(StringComparer.Ordinal);
        var checkedCount = 0;

        for (var depth = 0; depth <= maxDepth; depth++)
        {
            if (minimalCostOnly && winners.Count > 0)
                break;

            foreach (var seq in EnumerateSequences(machines, primitives, grid, depth))
            {
                var key = CanonicalKey(seq);
                if (!seenActions.Add(key))
                    continue;
                checkedCount++;
                var cert = VesselCertify.Path(machines, new VesselPath(seq, seq.Count), goal, meter: meter);
                if (cert.Verdict == VesselGoalVerdict.Reached)
                    winners.Add(BuildStory(cert));
            }
        }

        return (winners, checkedCount);
    }

    /// <summary>Enumerates all distinct reachable final states (at <c>t = ticks</c>) from a Start world
    /// under bounded Live actuations (proving multi-ending branching capacity).</summary>
    public static IReadOnlyList<VesselReachableEnding> DiscoverReachableEndings(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        int maxDepth = 2,
        int[]? tickGrid = null,
        bool includeCuts = false,
        IVesselReplayMeter? meter = null)
    {
        var grid = tickGrid ?? [1];
        var primitives = CollectLivePrimitives(machines, includeCuts);
        var trivialGoal = new VesselPhysicalGoal(ticks, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
        var byEnd = new Dictionary<string, (VesselNarrativeStory Rep, int Count)>(StringComparer.Ordinal);
        var seenActions = new HashSet<string>(StringComparer.Ordinal);

        for (var depth = 0; depth <= maxDepth; depth++)
        {
            foreach (var seq in EnumerateSequences(machines, primitives, grid, depth))
            {
                var key = CanonicalKey(seq);
                if (!seenActions.Add(key))
                    continue;
                var cert = VesselCertify.Path(machines, new VesselPath(seq, seq.Count), trivialGoal, meter: meter);
                if (cert.Refusal != VesselTraceRefusalKind.None || cert.Pressures.Count == 0 || cert.Pressures[0] is null)
                    continue;
                var story = BuildStory(cert);
                if (byEnd.TryGetValue(story.EndStateFingerprint, out var existing))
                    byEnd[story.EndStateFingerprint] = (existing.Rep, existing.Count + 1);
                else
                    byEnd[story.EndStateFingerprint] = (story, 1);
            }
        }

        return byEnd
            .OrderBy(kv => kv.Value.Rep.Actions.Count)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new VesselReachableEnding(kv.Key, kv.Value.Rep, kv.Value.Count))
            .ToList();
    }

    public static VesselNarrativeStory BuildStory(VesselPathCertificate cert)
    {
        var ep = VesselEventPath.FromCertificate(cert);
        var tr = cert.Pressures.Count > 0 ? cert.Pressures[0] : null;
        var sideEffects = ExtractSideEffects(tr);
        var endFp = tr is { Snapshots.Count: > 0 } ? FingerprintSnapshot(tr.Snapshots[^1]) : "";
        return new VesselNarrativeStory(
            cert.Path.Steps,
            ep,
            cert,
            sideEffects,
            CanonicalKey(cert.Path.Steps),
            endFp);
    }

    public static string FingerprintSnapshot(VesselTickSnapshot snap)
    {
        var sb = new StringBuilder();
        for (var mi = 0; mi < snap.States.Count; mi++)
        {
            var st = snap.States[mi];
            sb.Append('M').Append(mi).Append(':');
            if (st.Vec is not null)
            {
                for (var c = 0; c < st.Vec.Length; c++)
                {
                    if (c > 0) sb.Append('/');
                    sb.Append(string.Join(',', st.Vec[c]));
                }
            }
            else
            {
                sb.Append(string.Join(',', st.N));
            }
            if (st.Parcels is not null)
            {
                sb.Append(";P:");
                for (var c = 0; c < st.Parcels.Length; c++)
                {
                    sb.Append('[');
                    for (var i = 0; i < st.Parcels[c].Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append(st.Parcels[c][i].Id).Append('#').Append(st.Parcels[c][i].Kind);
                    }
                    sb.Append(']');
                }
            }
            if (st.K.Length > 0)
            {
                sb.Append(";K:");
                for (var k = 0; k < st.K.Length; k++)
                {
                    if (k > 0) sb.Append(',');
                    sb.Append(st.IsSocketOccluded(k) ? -1 : st.K[k]);
                }
            }
            sb.Append('|');
        }
        return sb.ToString();
    }

    /// <summary>Finds a minimal discriminating clue for each pair of distinct stories
    /// (preferring end-state observations at <c>t = ticks</c>, falling back to earliest intermediate tick).</summary>
    public static IReadOnlyList<VesselDiscriminatingClue> FindDiscriminatingClues(
        IReadOnlyList<VesselNarrativeStory> stories,
        int ticks)
    {
        var clues = new List<VesselDiscriminatingClue>();
        for (var i = 0; i < stories.Count; i++)
        {
            for (var j = i + 1; j < stories.Count; j++)
            {
                if (FindPairClue(i, stories[i], j, stories[j], ticks) is { } clue)
                    clues.Add(clue);
            }
        }
        return clues;
    }

    private static VesselDiscriminatingClue? FindPairClue(
        int idxA, VesselNarrativeStory a, int idxB, VesselNarrativeStory b, int ticks)
    {
        var trA = a.Certificate.Pressures.Count > 0 ? a.Certificate.Pressures[0] : null;
        var trB = b.Certificate.Pressures.Count > 0 ? b.Certificate.Pressures[0] : null;
        if (trA is null || trB is null || trA.Snapshots.Count == 0 || trB.Snapshots.Count == 0)
            return null;

        var snapEnd = trA.Snapshots.Count < trB.Snapshots.Count ? trA.Snapshots.Count - 1 : trB.Snapshots.Count - 1;
        var endTick = ticks < snapEnd ? ticks : snapEnd;
        if (DiffSnapshots(idxA, trA.Snapshots[endTick], idxB, trB.Snapshots[endTick], endTick, isEnd: true) is { } endClue)
            return endClue;

        // Check cumulative recipe counts at end tick.
        for (var mi = 0; mi < trA.Snapshots[endTick].States.Count && mi < trB.Snapshots[endTick].States.Count; mi++)
        {
            var xA = trA.Snapshots[endTick].States[mi].X;
            var xB = trB.Snapshots[endTick].States[mi].X;
            for (var r = 0; r < xA.Length && r < xB.Length; r++)
            {
                var sumA = trA.RecipeFirings.Where(f => f.Machine == mi && f.Recipe == r).Sum(f => f.Batches);
                var sumB = trB.RecipeFirings.Where(f => f.Machine == mi && f.Recipe == r).Sum(f => f.Batches);
                if (sumA != sumB)
                    return new VesselDiscriminatingClue(idxA, idxB, VesselClueKind.EndRecipeCount, endTick, mi, r, 0, sumA, sumB, RequiresIntermediateTick: false);
            }
        }

        // End states are observationally identical: scan earliest intermediate tick 1 .. endTick - 1.
        for (var t = 1; t < endTick; t++)
        {
            if (DiffSnapshots(idxA, trA.Snapshots[t], idxB, trB.Snapshots[t], t, isEnd: false) is { } midClue)
                return midClue;
        }

        // Fallback: first differing non-Action event step.
        var nonActA = a.EventPath.Steps.Where(s => s.Kind != VesselEventStepKind.Action).ToList();
        var nonActB = b.EventPath.Steps.Where(s => s.Kind != VesselEventStepKind.Action).ToList();
        var len = nonActA.Count > nonActB.Count ? nonActA.Count : nonActB.Count;
        for (var k = 0; k < len; k++)
        {
            var sa = k < nonActA.Count ? nonActA[k] : default;
            var sb = k < nonActB.Count ? nonActB[k] : default;
            if (sa != sb)
            {
                var tick = k < nonActA.Count ? sa.Tick : sb.Tick;
                return new VesselDiscriminatingClue(
                    idxA, idxB, VesselClueKind.IntermediateEventStep, tick,
                    k < nonActA.Count ? sa.Machine : sb.Machine,
                    (int)sa.Kind, (int)sb.Kind, sa.A, sb.A,
                    RequiresIntermediateTick: true);
            }
        }

        return null;
    }

    private static VesselDiscriminatingClue? DiffSnapshots(
        int idxA, VesselTickSnapshot sA, int idxB, VesselTickSnapshot sB, int tick, bool isEnd)
    {
        for (var mi = 0; mi < sA.States.Count && mi < sB.States.Count; mi++)
        {
            var stA = sA.States[mi];
            var stB = sB.States[mi];

            // 1. Stock/kind vector differences
            if (stA.Vec is not null && stB.Vec is not null)
            {
                for (var c = 0; c < stA.Vec.Length && c < stB.Vec.Length; c++)
                {
                    for (var k = 0; k < stA.Vec[c].Length && k < stB.Vec[c].Length; k++)
                    {
                        if (stA.Vec[c][k] != stB.Vec[c][k])
                            return new VesselDiscriminatingClue(
                                idxA, idxB,
                                isEnd ? VesselClueKind.EndStock : VesselClueKind.IntermediateStock,
                                tick, mi, c, k, stA.Vec[c][k], stB.Vec[c][k],
                                RequiresIntermediateTick: !isEnd);
                    }
                }
            }
            else
            {
                for (var c = 0; c < stA.N.Length && c < stB.N.Length; c++)
                {
                    if (stA.N[c] != stB.N[c])
                        return new VesselDiscriminatingClue(
                            idxA, idxB,
                            isEnd ? VesselClueKind.EndStock : VesselClueKind.IntermediateStock,
                            tick, mi, c, 0, stA.N[c], stB.N[c],
                            RequiresIntermediateTick: !isEnd);
                }
            }

            // 2. Socket occlusion or word differences
            for (var s = 0; s < stA.K.Length && s < stB.K.Length; s++)
            {
                var occA = stA.IsSocketOccluded(s) ? 1 : 0;
                var occB = stB.IsSocketOccluded(s) ? 1 : 0;
                if (occA != occB)
                    return new VesselDiscriminatingClue(
                        idxA, idxB,
                        isEnd ? VesselClueKind.EndSocketOcclusion : VesselClueKind.IntermediateSocketOcclusion,
                        tick, mi, s, 0, occA, occB,
                        RequiresIntermediateTick: !isEnd);
                if (stA.K[s] != stB.K[s])
                    return new VesselDiscriminatingClue(
                        idxA, idxB,
                        VesselClueKind.EndSocketWord,
                        tick, mi, s, 0, stA.K[s], stB.K[s],
                        RequiresIntermediateTick: !isEnd);
            }
        }

        // 3. Parcel host differences
        var parcelIds = new SortedSet<int>();
        foreach (var st in sA.States)
            if (st.Parcels is not null)
                foreach (var list in st.Parcels)
                    foreach (var p in list)
                        if (p.Id > 0) parcelIds.Add(p.Id);

        foreach (var pid in parcelIds)
        {
            var hA = VesselContainment.ParcelHost(sA, pid);
            var hB = VesselContainment.ParcelHost(sB, pid);
            if (hA != hB)
                return new VesselDiscriminatingClue(
                    idxA, idxB,
                    isEnd ? VesselClueKind.EndParcelHost : VesselClueKind.IntermediateParcelHost,
                    tick, hA?.Machine ?? -1, pid, hB?.Machine ?? -1, hA?.Cell ?? -1, hB?.Cell ?? -1,
                    RequiresIntermediateTick: !isEnd);
        }

        return null;
    }

    private static IReadOnlyList<VesselForensicSideEffect> ExtractSideEffects(VesselPressureTrace? tr)
    {
        var list = new List<VesselForensicSideEffect>();
        if (tr is null || tr.Snapshots.Count < 2)
            return list;
        var s0 = tr.Snapshots[0];
        var sEnd = tr.Snapshots[^1];

        for (var mi = 0; mi < s0.States.Count && mi < sEnd.States.Count; mi++)
        {
            var a = s0.States[mi];
            var b = sEnd.States[mi];
            if (a.Vec is not null && b.Vec is not null)
            {
                for (var c = 0; c < a.Vec.Length && c < b.Vec.Length; c++)
                    for (var k = 0; k < a.Vec[c].Length && k < b.Vec[c].Length; k++)
                        if (a.Vec[c][k] != b.Vec[c][k])
                            list.Add(new VesselForensicSideEffect(VesselSideEffectKind.StockChanged, mi, c, k, a.Vec[c][k], b.Vec[c][k]));
            }
            else
            {
                for (var c = 0; c < a.N.Length && c < b.N.Length; c++)
                    if (a.N[c] != b.N[c])
                        list.Add(new VesselForensicSideEffect(VesselSideEffectKind.StockChanged, mi, c, 0, a.N[c], b.N[c]));
            }

            for (var s = 0; s < a.K.Length && s < b.K.Length; s++)
            {
                var v0 = a.IsSocketOccluded(s) ? -1 : a.K[s];
                var v1 = b.IsSocketOccluded(s) ? -1 : b.K[s];
                if (v0 != v1)
                    list.Add(new VesselForensicSideEffect(VesselSideEffectKind.SocketChanged, mi, s, 0, v0, v1));
            }
        }

        var parcelIds = new SortedSet<int>();
        foreach (var st in s0.States)
            if (st.Parcels is not null)
                foreach (var cell in st.Parcels)
                    foreach (var p in cell)
                        if (p.Id > 0) parcelIds.Add(p.Id);
        foreach (var pid in parcelIds)
        {
            var h0 = VesselContainment.ParcelHost(s0, pid);
            var h1 = VesselContainment.ParcelHost(sEnd, pid);
            if (h0 != h1)
                list.Add(new VesselForensicSideEffect(VesselSideEffectKind.ParcelMoved, h1?.Machine ?? -1, pid, h0?.Machine ?? -1, h0?.Cell ?? -1, h1?.Cell ?? -1));
        }

        foreach (var grp in tr.RecipeFirings.GroupBy(f => (f.Machine, f.Recipe)).OrderBy(g => g.Key.Machine).ThenBy(g => g.Key.Recipe))
        {
            var total = grp.Sum(x => x.Batches);
            if (total > 0)
                list.Add(new VesselForensicSideEffect(VesselSideEffectKind.RecipeRan, grp.Key.Machine, grp.Key.Recipe, 0, 0, total));
        }

        return list;
    }

    private readonly record struct LivePrimitive(int Machine, int TargetId, bool IsRecipe, bool Recruit, string Edit);

    private static List<LivePrimitive> CollectLivePrimitives(IReadOnlyList<VesselMachine> machines, bool includeCuts)
    {
        var list = new List<LivePrimitive>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                if (!m.Pipes[k].Active)
                    list.Add(new LivePrimitive(mi, k, IsRecipe: false, Recruit: true, $"recruit {k}"));
                if (includeCuts && (m.Pipes[k].Active || m.Pipes[k].Spare))
                    list.Add(new LivePrimitive(mi, k, IsRecipe: false, Recruit: false, $"cut {k}"));
            }
            for (var r = 0; r < m.Recipes.Count; r++)
            {
                if (!m.Recipes[r].Active)
                    list.Add(new LivePrimitive(mi, r, IsRecipe: true, Recruit: true, $"recruit R{r}"));
                if (includeCuts && (m.Recipes[r].Active || m.Recipes[r].Spare))
                    list.Add(new LivePrimitive(mi, r, IsRecipe: true, Recruit: false, $"cut R{r}"));
            }
        }
        return list;
    }

    private static IEnumerable<IReadOnlyList<VesselTimedEdit>> EnumerateSequences(
        IReadOnlyList<VesselMachine> machines,
        List<LivePrimitive> primitives,
        int[] grid,
        int depth)
    {
        if (depth == 0)
        {
            yield return [];
            yield break;
        }

        // Track active state of pipes and recipes to prune no-op edits (e.g. cut an already-inactive spare).
        var pipeActive = new bool[machines.Count][];
        var recipeActive = new bool[machines.Count][];
        for (var mi = 0; mi < machines.Count; mi++)
        {
            pipeActive[mi] = machines[mi].Pipes.Select(p => p.Active).ToArray();
            recipeActive[mi] = machines[mi].Recipes.Select(r => r.Active).ToArray();
        }

        var buffer = new VesselTimedEdit[depth];
        var results = new List<IReadOnlyList<VesselTimedEdit>>();

        void Recurse(int pos, int minTickIdx, int minPrimIdxAtSameTick)
        {
            if (pos == depth)
            {
                results.Add(buffer.ToArray());
                return;
            }
            for (var ti = minTickIdx; ti < grid.Length; ti++)
            {
                var startPi = ti == minTickIdx ? minPrimIdxAtSameTick : 0;
                for (var pi = startPi; pi < primitives.Count; pi++)
                {
                    var pr = primitives[pi];
                    var curActive = pr.IsRecipe ? recipeActive[pr.Machine][pr.TargetId] : pipeActive[pr.Machine][pr.TargetId];
                    if (pr.Recruit == curActive)
                        continue; // prune no-op (recruiting active or cutting inactive)

                    if (pr.IsRecipe) recipeActive[pr.Machine][pr.TargetId] = pr.Recruit;
                    else pipeActive[pr.Machine][pr.TargetId] = pr.Recruit;

                    buffer[pos] = new VesselTimedEdit(pr.Machine, grid[ti], pr.Edit);
                    Recurse(pos + 1, ti, pi + 1);

                    if (pr.IsRecipe) recipeActive[pr.Machine][pr.TargetId] = curActive;
                    else pipeActive[pr.Machine][pr.TargetId] = curActive;
                }
            }
        }

        Recurse(0, 0, 0);
        foreach (var r in results)
            yield return r;
    }

    private static string CanonicalKey(IReadOnlyList<VesselTimedEdit> steps) =>
        string.Join(";", steps
            .OrderBy(s => s.AtTick)
            .ThenBy(s => s.MachineIndex)
            .ThenBy(s => s.Edit, StringComparer.Ordinal)
            .Select(s => $"{s.AtTick}:{s.MachineIndex}:{s.Edit}"));

    private static string EventSignature(VesselNarrativeStory story) =>
        string.Join("|", story.EventPath.Steps
            .Where(s => s.Kind != VesselEventStepKind.Action)
            .Select(s => $"{s.Tick}:{(int)s.Kind}:{s.Machine}:{s.A}:{s.B}"));
}

// ---- Part B: Structural Memory Bank & English-Free Lookup Engine ------------------------------

/// <summary>One indexed runnable machine in the structural memory bank (no English used by lookup).</summary>
public sealed record VesselMemoryBankEntry(
    int EntryId,
    string Label,
    IReadOnlyList<VesselMachine> Machines,
    int Horizon,
    VesselSkeletonSignature StaticOnlySignature,
    VesselSkeletonSignature FactualSignature,
    IReadOnlyList<VesselSkeletonSignature> ReachableSignatures);

/// <summary>An anonymized behavioral query used for lookup-assisted mystery solving.</summary>
public sealed record VesselLookupMysteryQuery(
    VesselSkeletonFlags RequiredFlags,
    VesselSkeletonFlags ForbiddenFlags = VesselSkeletonFlags.None,
    UInt128 RequiredMotifs = default,
    uint RequiredRevealedMotifs = 0,
    bool RequireRevealed = false,
    bool ForbidRevealed = false);

public sealed record VesselLookupCandidate(
    VesselMemoryBankEntry Entry,
    int Score,
    int MatchedFlagCount,
    int MatchedMotifCount,
    bool RevealedMatch);

/// <summary>English-free structural lookup engine comparing pre-M6 (16-flag) vs upgraded M6
/// (22-flag + 128-bit motifs + 24-bit RevealedMotifs) indexing over a runnable V5 bank.</summary>
public static class VesselM6StructuralBank
{
    public const VesselSkeletonFlags PreM6FlagMask = (VesselSkeletonFlags)((1u << 16) - 1u);

    public static VesselMemoryBankEntry IndexEntry(
        int entryId,
        string label,
        IReadOnlyList<VesselMachine> machines,
        int horizon,
        IReadOnlyList<IReadOnlyList<VesselTimedEdit>>? sampleSchedules = null)
    {
        var staticFlags = VesselSkeleton.StaticFlags(machines);
        var staticSig = new VesselSkeletonSignature(staticFlags, 0, VesselSkeleton.DefaultLag, Observed: false, RevealedMotifs: 0);
        var factual = VesselSkeleton.Extract(machines, horizon);
        var reachable = new List<VesselSkeletonSignature> { factual };
        if (sampleSchedules is not null)
        {
            foreach (var sched in sampleSchedules)
            {
                var sig = VesselSkeleton.Extract(machines, horizon, intervention: VesselIntervention.Of(sched.ToArray()));
                if (sig.Observed && !reachable.Contains(sig))
                    reachable.Add(sig);
            }
        }
        return new VesselMemoryBankEntry(entryId, label, machines, horizon, staticSig, factual, reachable);
    }

    /// <summary>Filters and ranks bank entries strictly by structural flags, motifs, and RevealedMotifs.
    /// When <paramref name="useUpgradedM6Features"/> is false, masks out the 6 M6 recipe-shape flags
    /// and ignores <c>RevealedMotifs</c> (measuring exact before-vs-after M6 lookup gain).</summary>
    public static IReadOnlyList<VesselLookupCandidate> Query(
        IReadOnlyList<VesselMemoryBankEntry> bank,
        VesselLookupMysteryQuery query,
        bool useUpgradedM6Features = true)
    {
        var reqFlags = useUpgradedM6Features ? query.RequiredFlags : (query.RequiredFlags & PreM6FlagMask);
        var forbFlags = useUpgradedM6Features ? query.ForbiddenFlags : (query.ForbiddenFlags & PreM6FlagMask);
        var results = new List<VesselLookupCandidate>();

        foreach (var entry in bank)
        {
            var entryFlags = useUpgradedM6Features ? entry.StaticOnlySignature.Flags : (entry.StaticOnlySignature.Flags & PreM6FlagMask);
            if ((entryFlags & reqFlags) != reqFlags)
                continue;
            if ((entryFlags & forbFlags) != 0)
                continue;

            var bestScore = int.MinValue;
            var bestFlagHits = 0;
            var bestMotifHits = 0;
            var bestRevMatch = false;

            foreach (var sig in entry.ReachableSignatures)
            {
                if ((sig.Motifs & query.RequiredMotifs) != query.RequiredMotifs)
                    continue;
                if (useUpgradedM6Features)
                {
                    if (query.RequireRevealed && !sig.HasRevealed)
                        continue;
                    if (query.ForbidRevealed && sig.HasRevealed)
                        continue;
                    if ((sig.RevealedMotifs & query.RequiredRevealedMotifs) != query.RequiredRevealedMotifs)
                        continue;
                }

                // Pure structural specificity score: reward matching required features, penalize extra unmatched static flags.
                var extraFlags = PopCount((uint)(entryFlags & ~reqFlags));
                var reqFlagCount = PopCount((uint)reqFlags);
                var reqMotifCount = PopCount128(query.RequiredMotifs);
                var revMatch = useUpgradedM6Features && (query.RequireRevealed || query.RequiredRevealedMotifs != 0);
                var score = reqFlagCount * 10 + reqMotifCount * 15 + (revMatch ? 20 : 0) - extraFlags * 3;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestFlagHits = reqFlagCount;
                    bestMotifHits = reqMotifCount;
                    bestRevMatch = revMatch;
                }
            }

            if (bestScore > int.MinValue)
                results.Add(new VesselLookupCandidate(entry, bestScore, bestFlagHits, bestMotifHits, bestRevMatch));
        }

        return results
            .OrderByDescending(c => c.Score)
            .ThenBy(c => c.Entry.EntryId)
            .ToList();
    }

    private static int PopCount(uint x)
    {
        var n = 0;
        while (x != 0) { x &= x - 1; n++; }
        return n;
    }

    private static int PopCount128(UInt128 x)
    {
        var lo = (ulong)x;
        var hi = (ulong)(x >> 64);
        var n = 0;
        while (lo != 0) { lo &= lo - 1; n++; }
        while (hi != 0) { hi &= hi - 1; n++; }
        return n;
    }
}
