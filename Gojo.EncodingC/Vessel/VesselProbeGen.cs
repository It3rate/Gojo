using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel;

/// <summary>The fixed perturbation vocabulary. Each kind targets one structural role.</summary>
public enum VesselPerturbationKind
{
    Baseline,
    FillZero,
    FillOne,
    FillThreshold,
    FillOverThreshold,
    CutStart,
    CutMid,
    Plug,
    Unplug,
    PlugDelayed,
    WidthOne,
    MarkMinusOne,
    MarkPlusOne,
    RecruitSpare,
    WithdrawDriverMidRun,
    SecondForeignTaker
}

/// <summary>The structural role a generated probe is lowered onto.</summary>
public enum VesselProbeRole
{
    None,
    StoreCell,
    TriggerCell,
    TriggerPipe,
    ReleasePipe,
    ThresholdMark,
    SparePipe,
    Driver,
    ExportedCellLane,
    SocketSlot
}

public enum VesselProbeSource
{
    Generated,
    HandContrast
}

/// <summary>Purely structural role handles of one candidate, all on machine
/// <paramref name="Machine"/>. A null role is absent: probes aimed at it report
/// <see cref="VesselProbeOutcome.AbsentRole"/> for that candidate, never a silent baseline.
/// A driver is a pipe (<paramref name="DriverPipe"/>, cut mid-run) or a cell
/// (<paramref name="DriverCell"/>, emptied mid-run). Optional <paramref name="PlugPeerMachine"/>
/// and <paramref name="PlugPeerLane"/> supply a target endpoint for <see cref="VesselPerturbationKind.Plug"/>
/// on a formal socket.</summary>
public sealed record VesselProbeRoles(
    int Machine = 0,
    int? StoreCell = null,
    int? TriggerCell = null,
    int? TriggerPipe = null,
    int? ReleasePipe = null,
    int? ThresholdMark = null,
    int? SparePipe = null,
    int? DriverPipe = null,
    int? DriverCell = null,
    int? ExportedCellLane = null,
    int? SocketSlot = null,
    int? PlugPeerMachine = null,
    int? PlugPeerLane = null);

/// <summary>One rival realization with its role-aligned projection and role handles.
/// <paramref name="Name"/> is a lens for people; nothing reads it.</summary>
public sealed record VesselCandidateSpec(string Name, VesselAssembly Assembly, VesselProjection Projection, VesselProbeRoles Roles);

/// <summary>A hand-written contrast probe: <c>Edits[i]</c> for candidate <c>i</c>
/// (null = no mapping). Counted apart from generated probes. <paramref name="Name"/> is a lens.</summary>
public sealed record VesselHandProbe(string Name, IReadOnlyList<IReadOnlyList<VesselTimedEdit>?> Edits);

/// <summary>Hard budget: at most 12 kept generated cases (and at most 12 hand probes),
/// at most 24 ticks. Anything outside bounds is refused as data, never silently widened.</summary>
public sealed record VesselProbeBudget(int MaxCases = 12, int MaxTicks = 24, int? MidTick = null, bool AllowTiming = true)
{
    public const int CaseCap = 12;
    public const int TickCap = 24;

    public string? Problem() =>
        MaxCases < 1 || MaxCases > CaseCap ? $"MaxCases {MaxCases} outside [1, {CaseCap}]"
        : MaxTicks < 1 || MaxTicks > TickCap ? $"MaxTicks {MaxTicks} outside [1, {TickCap}]"
        : MidTick is { } m && (m < 1 || m > MaxTicks) ? $"MidTick {m} outside [1, {MaxTicks}]"
        : null;
}

/// <summary>Lexicographic cost of a separating probe: fewer interventions first, then
/// fewer jointly watched lanes (1 for single-lane or passage splits, 2 for cross-lane
/// untimed order splits), then earliest separating step (de-stuttered step when untimed,
/// tick when timed), then untimed before timed.</summary>
public readonly record struct VesselProbeCost(int Interventions, int ObservedLanes, int FirstStep, bool RequiresTiming)
    : IComparable<VesselProbeCost>
{
    public int CompareTo(VesselProbeCost other)
    {
        if (Interventions != other.Interventions) return Interventions < other.Interventions ? -1 : 1;
        if (ObservedLanes != other.ObservedLanes) return ObservedLanes < other.ObservedLanes ? -1 : 1;
        if (FirstStep != other.FirstStep) return FirstStep < other.FirstStep ? -1 : 1;
        if (RequiresTiming != other.RequiresTiming) return RequiresTiming ? 1 : -1;
        return 0;
    }
}

public enum VesselProbeOutcome
{
    Ran,
    RanWithWorldRefusal,
    AbsentRole,
    StitchRefused,
    EditRefused,
    ShapeMismatch
}

/// <summary>One kept probe case and how it was lowered. <paramref name="Kind"/> is null
/// for <see cref="VesselProbeSource.HandContrast"/> probes so they never masquerade as
/// generated vocabulary items.</summary>
public sealed record VesselProbeCase(
    int Index,
    VesselProbeSource Source,
    VesselPerturbationKind? Kind,
    VesselProbeRole Role,
    int Interventions);

public sealed record VesselProbeRow(int Case, int Candidate, VesselProbeOutcome Outcome);

public enum VesselPairVerdict
{
    Separated,
    Unresolved
}

/// <summary>For one candidate pair: the cheapest separating case and its cost, or
/// <see cref="VesselPairVerdict.Unresolved"/> scoped as "not split within budget".</summary>
public sealed record VesselPairSeparation(
    int Left,
    int Right,
    VesselPairVerdict Verdict,
    int? Case,
    VesselProbeSource? Source,
    VesselPerturbationKind? Kind,
    VesselProbeRole? Role,
    VesselProbeCost? Cost,
    int? Lane,
    bool Passage,
    IReadOnlyList<int>? JointLanes,
    int SeparatingCases,
    string Scope);

/// <summary>A separating (case, pair) witness with its cost; the list is sorted by cost.</summary>
public sealed record VesselRankedProbe(
    int Case,
    VesselProbeSource Source,
    VesselPerturbationKind? Kind,
    VesselProbeRole Role,
    int Left,
    int Right,
    int? Lane,
    bool Passage,
    IReadOnlyList<int>? JointLanes,
    VesselProbeCost Cost);

/// <summary>Structural outcome partition for one case (e.g. clean run vs stitch/edit/world refusal),
/// kept strictly separate from behavioral separations.</summary>
public sealed record VesselStructuralOutcomeSplit(int Case, VesselProbeSource Source, VesselPerturbationKind? Kind, IReadOnlyList<VesselProbeRow> Rows);

public sealed record VesselProbeSuiteResult(
    VesselProbeBudget Budget,
    int Ticks,
    int GeneratedCount,
    int HandContrastCount,
    int SkippedByCap,
    int SkippedInapplicable,
    int SkippedDuplicate,
    IReadOnlyList<VesselProbeCase> Cases,
    IReadOnlyList<VesselProbeRow> Rows,
    IReadOnlyList<VesselPairSeparation> Pairs,
    IReadOnlyList<VesselRankedProbe> Ranked,
    IReadOnlyList<VesselStructuralOutcomeSplit> StructuralOutcomeSplits,
    string? Refusal);

/// <summary>Stage 3: bounded structural probe generator over role-aligned rivals.</summary>
public static class VesselProbeGen
{
    /// <summary>The fixed vocabulary in generation order. Entries inapplicable to every
    /// candidate or producing identical lowered edits across all candidates are skipped
    /// (counted separately); the first <c>MaxCases</c> unique applicable entries are kept.</summary>
    public static IReadOnlyList<(VesselPerturbationKind Kind, VesselProbeRole Role)> Vocabulary { get; } =
    [
        (VesselPerturbationKind.Baseline, VesselProbeRole.None),
        (VesselPerturbationKind.FillZero, VesselProbeRole.StoreCell),
        (VesselPerturbationKind.FillOne, VesselProbeRole.StoreCell),
        (VesselPerturbationKind.FillZero, VesselProbeRole.TriggerCell),
        (VesselPerturbationKind.CutStart, VesselProbeRole.TriggerPipe),
        (VesselPerturbationKind.WithdrawDriverMidRun, VesselProbeRole.Driver),
        (VesselPerturbationKind.SecondForeignTaker, VesselProbeRole.ExportedCellLane),
        (VesselPerturbationKind.WidthOne, VesselProbeRole.ReleasePipe),
        (VesselPerturbationKind.CutMid, VesselProbeRole.ReleasePipe),
        (VesselPerturbationKind.RecruitSpare, VesselProbeRole.SparePipe),
        (VesselPerturbationKind.FillOverThreshold, VesselProbeRole.StoreCell),
        (VesselPerturbationKind.MarkMinusOne, VesselProbeRole.ThresholdMark),
        (VesselPerturbationKind.FillThreshold, VesselProbeRole.StoreCell),
        (VesselPerturbationKind.MarkPlusOne, VesselProbeRole.ThresholdMark),
        (VesselPerturbationKind.Plug, VesselProbeRole.SocketSlot),
        (VesselPerturbationKind.Unplug, VesselProbeRole.SocketSlot),
        (VesselPerturbationKind.PlugDelayed, VesselProbeRole.SocketSlot)
    ];

    private sealed record Lowered(IReadOnlyList<VesselTimedEdit> Edits, bool ForeignTaker)
    {
        public int Cost => Edits.Count + (ForeignTaker ? 1 : 0);
    }

    private sealed record SplitWitness(VesselProbeCost Cost, int? Lane, bool Passage, IReadOnlyList<int>? JointLanes);

    public static VesselProbeSuiteResult GenerateAndEvaluate(
        IReadOnlyList<VesselCandidateSpec> candidates,
        int ticks,
        VesselProbeBudget? budget = null,
        IReadOnlyList<VesselHandProbe>? hand = null)
    {
        var b = budget ?? new VesselProbeBudget();
        hand ??= [];
        VesselProbeSuiteResult Refuse(string why) => new(b, ticks, 0, 0, 0, 0, 0, [], [], [], [], [], why);
        if (b.Problem() is { } bad)
            return Refuse(bad);
        if (ticks < 1 || ticks > b.MaxTicks)
            return Refuse($"horizon {ticks} outside [1, {b.MaxTicks}]");
        if (b.MidTick is { } midCheck && midCheck >= ticks && ticks > 1)
            return Refuse($"MidTick {midCheck} must be strictly inside horizon {ticks}");
        if (hand.Count > b.MaxCases)
            return Refuse($"{hand.Count} hand probes exceed the case cap {b.MaxCases}");

        var mid = b.MidTick ?? (ticks / 2);

        // 1. Generate and lower (with edit-signature deduplication).
        var cases = new List<VesselProbeCase>();
        var lowered = new List<IReadOnlyList<Lowered?>>();
        var seenSignatures = new HashSet<string>(StringComparer.Ordinal);
        int skippedCap = 0, skippedInapplicable = 0, skippedDup = 0;

        foreach (var (kind, role) in Vocabulary)
        {
            var perCandidate = candidates.Select(c => Lower(kind, role, c, ticks, mid)).ToList();
            if (kind != VesselPerturbationKind.Baseline && perCandidate.All(l => l is null))
            {
                skippedInapplicable++;
                continue;
            }
            var sig = EditSignature(perCandidate);
            if (!seenSignatures.Add(sig))
            {
                skippedDup++;
                continue;
            }
            if (cases.Count >= b.MaxCases)
            {
                skippedCap++;
                continue;
            }
            var interventions = perCandidate.Where(l => l is not null).Select(l => l!.Cost).DefaultIfEmpty(0).Max();
            cases.Add(new VesselProbeCase(cases.Count, VesselProbeSource.Generated, kind, role, interventions));
            lowered.Add(perCandidate);
        }

        var generated = cases.Count;
        foreach (var h in hand)
        {
            var perCandidate = candidates.Select((_, i) => i < h.Edits.Count && h.Edits[i] is { } e ? new Lowered(e, false) : null).ToList();
            var interventions = perCandidate.Where(l => l is not null).Select(l => l!.Cost).DefaultIfEmpty(0).Max();
            cases.Add(new VesselProbeCase(cases.Count, VesselProbeSource.HandContrast, null, VesselProbeRole.None, interventions));
            lowered.Add(perCandidate);
        }

        // 2. Run every (case, candidate) on isolated copies with projection shape check.
        var rows = new List<VesselProbeRow>();
        var traces = new VesselProjectedTrace?[cases.Count, candidates.Count];
        var structuralSplits = new List<VesselStructuralOutcomeSplit>();
        var arity = candidates.Count > 0 ? candidates[0].Projection.Lanes.Count : 0;
        var passageArity = candidates.Count > 0 ? (candidates[0].Projection.Passages?.Count ?? 0) : 0;

        for (var ci = 0; ci < cases.Count; ci++)
        {
            var caseRows = new List<VesselProbeRow>(candidates.Count);
            for (var k = 0; k < candidates.Count; k++)
            {
                VesselProbeOutcome outcome;
                VesselProjectedTrace? trace = null;
                if (candidates[k].Projection.Lanes.Count != arity || (candidates[k].Projection.Passages?.Count ?? 0) != passageArity)
                {
                    outcome = VesselProbeOutcome.ShapeMismatch;
                }
                else
                {
                    (outcome, trace) = Run(candidates[k], lowered[ci][k], ticks);
                }
                var row = new VesselProbeRow(ci, k, outcome);
                rows.Add(row);
                caseRows.Add(row);
                traces[ci, k] = outcome == VesselProbeOutcome.Ran ? trace : null;
            }
            if (caseRows.Select(r => r.Outcome).Distinct().Count() > 1)
                structuralSplits.Add(new VesselStructuralOutcomeSplit(ci, cases[ci].Source, cases[ci].Kind, caseRows));
        }

        // 3. Pairwise separation, cheapest lexicographic witness first (pair-local interventions).
        var ranked = new List<VesselRankedProbe>();
        var pairs = new List<VesselPairSeparation>();
        for (var i = 0; i < candidates.Count; i++)
        {
            for (var j = i + 1; j < candidates.Count; j++)
            {
                var found = new List<VesselRankedProbe>();
                for (var ci = 0; ci < cases.Count; ci++)
                {
                    if (traces[ci, i] is not { } a || traces[ci, j] is not { } bb)
                        continue;
                    var li = lowered[ci][i]!.Cost;
                    var lj = lowered[ci][j]!.Cost;
                    var pairInterventions = li > lj ? li : lj;
                    if (CheapestSplit(a, bb, pairInterventions, b.AllowTiming) is { } w)
                        found.Add(new VesselRankedProbe(ci, cases[ci].Source, cases[ci].Kind, cases[ci].Role, i, j, w.Lane, w.Passage, w.JointLanes, w.Cost));
                }
                ranked.AddRange(found);
                var scope = $"{generated} generated + {cases.Count - generated} hand case(s), horizon {ticks}";
                if (found.Count == 0)
                {
                    pairs.Add(new VesselPairSeparation(i, j, VesselPairVerdict.Unresolved, null, null, null, null, null, null, false, null, 0,
                        "not split within budget: " + scope));
                    continue;
                }
                var best = found.OrderBy(f => f.Cost).ThenBy(f => f.Case).First();
                pairs.Add(new VesselPairSeparation(i, j, VesselPairVerdict.Separated, best.Case, best.Source, best.Kind, best.Role, best.Cost,
                    best.Lane, best.Passage, best.JointLanes, found.Count, "separated within budget: " + scope));
            }
        }
        var sorted = ranked.OrderBy(r => r.Cost).ThenBy(r => r.Case).ThenBy(r => r.Left).ThenBy(r => r.Right).ToList();
        return new VesselProbeSuiteResult(b, ticks, generated, cases.Count - generated, skippedCap, skippedInapplicable, skippedDup,
            cases, rows, pairs, sorted, structuralSplits, null);
    }

    private static string EditSignature(IReadOnlyList<Lowered?> perCandidate)
    {
        var parts = new string[perCandidate.Count];
        for (var i = 0; i < perCandidate.Count; i++)
        {
            var l = perCandidate[i];
            if (l is null)
            {
                parts[i] = "-";
                continue;
            }
            var es = string.Join(",", l.Edits.Select(e => $"{e.MachineIndex}@{e.AtTick}:{e.Edit}"));
            parts[i] = (l.ForeignTaker ? "FT;" : "") + es;
        }
        return string.Join("|", parts);
    }

    /// <summary>Finds the lexicographically cheapest contradiction between two clean traces:
    /// checks single lanes (untimed + timed), passages (untimed + timed), and bounded two-lane
    /// joint untimed ordering witnesses. Never treats Open/Unread/AllMask as a behavioral split.</summary>
    private static SplitWitness? CheapestSplit(VesselProjectedTrace a, VesselProjectedTrace b, int interventions, bool allowTiming)
    {
        SplitWitness? best = null;
        void Consider(SplitWitness w)
        {
            if (best is null || w.Cost.CompareTo(best.Cost) < 0)
                best = w;
        }

        var laneCount = a.LaneMeta.Count;
        // 1. Single-lane splits (ObservedLanes = 1).
        for (var l = 0; l < laneCount; l++)
        {
            if (a.LaneMeta[l].IsCell != b.LaneMeta[l].IsCell)
                continue;
            var av = new VesselProjectedValue[a.Rows.Count];
            var bv = new VesselProjectedValue[b.Rows.Count];
            for (var t = 0; t < a.Rows.Count; t++) av[t] = a.Rows[t][l];
            for (var t = 0; t < b.Rows.Count; t++) bv[t] = b.Rows[t][l];

            // Timed single-lane split.
            if (allowTiming)
            {
                var minT = av.Length < bv.Length ? av.Length : bv.Length;
                for (var t = 0; t < minT; t++)
                {
                    if (Conflicts(av[t], bv[t]))
                    {
                        Consider(new SplitWitness(new VesselProbeCost(interventions, 1, t, true), l, false, null));
                        break;
                    }
                }
            }

            // Untimed single-lane split (only when every sample is settled — no Open/Unread/AllMask).
            if (av.All(Settled) && bv.All(Settled))
            {
                var asu = CollapseLane(av);
                var bsu = CollapseLane(bv);
                var minS = asu.Length < bsu.Length ? asu.Length : bsu.Length;
                int? diffStep = null;
                for (var s = 0; s < minS; s++)
                {
                    if (Conflicts(asu[s], bsu[s]))
                    {
                        diffStep = s;
                        break;
                    }
                }
                if (diffStep is null && asu.Length != bsu.Length)
                    diffStep = minS;
                if (diffStep is { } ds)
                    Consider(new SplitWitness(new VesselProbeCost(interventions, 1, ds, false), l, false, null));
            }
        }

        // 2. Single-passage splits (ObservedLanes = 1).
        var pCount = a.Projection.Passages?.Count ?? 0;
        for (var p = 0; p < pCount; p++)
        {
            var av = a.PassageSamples.Select(r => r[p]).ToArray();
            var bv = b.PassageSamples.Select(r => r[p]).ToArray();
            if (allowTiming)
            {
                var minT = av.Length < bv.Length ? av.Length : bv.Length;
                for (var t = 0; t < minT; t++)
                {
                    if (av[t] != bv[t])
                    {
                        Consider(new SplitWitness(new VesselProbeCost(interventions, 1, t, true), p, true, null));
                        break;
                    }
                }
            }
            var asu = CollapsePassages(av);
            var bsu = CollapsePassages(bv);
            var minS = asu.Length < bsu.Length ? asu.Length : bsu.Length;
            int? diffStep = null;
            for (var s = 0; s < minS; s++)
            {
                if (asu[s] != bsu[s])
                {
                    diffStep = s;
                    break;
                }
            }
            if (diffStep is null && asu.Length != bsu.Length)
                diffStep = minS;
            if (diffStep is { } ds)
                Consider(new SplitWitness(new VesselProbeCost(interventions, 1, ds, false), p, true, null));
        }

        // 3. Bounded two-lane joint untimed ordering splits (ObservedLanes = 2).
        for (var l1 = 0; l1 < laneCount; l1++)
        {
            for (var l2 = l1 + 1; l2 < laneCount; l2++)
            {
                if (a.LaneMeta[l1].IsCell != b.LaneMeta[l1].IsCell || a.LaneMeta[l2].IsCell != b.LaneMeta[l2].IsCell)
                    continue;
                var ax = new (VesselProjectedValue, VesselProjectedValue)[a.Rows.Count];
                var bx = new (VesselProjectedValue, VesselProjectedValue)[b.Rows.Count];
                var ok = true;
                for (var t = 0; t < a.Rows.Count; t++)
                {
                    ax[t] = (a.Rows[t][l1], a.Rows[t][l2]);
                    if (!Settled(ax[t].Item1) || !Settled(ax[t].Item2)) { ok = false; break; }
                }
                if (!ok) continue;
                for (var t = 0; t < b.Rows.Count; t++)
                {
                    bx[t] = (b.Rows[t][l1], b.Rows[t][l2]);
                    if (!Settled(bx[t].Item1) || !Settled(bx[t].Item2)) { ok = false; break; }
                }
                if (!ok) continue;
                var asu = CollapsePairs(ax);
                var bsu = CollapsePairs(bx);
                var minS = asu.Length < bsu.Length ? asu.Length : bsu.Length;
                int? diffStep = null;
                for (var s = 0; s < minS; s++)
                {
                    if (Conflicts(asu[s].Item1, bsu[s].Item1) || Conflicts(asu[s].Item2, bsu[s].Item2))
                    {
                        diffStep = s;
                        break;
                    }
                }
                if (diffStep is null && asu.Length != bsu.Length)
                    diffStep = minS;
                if (diffStep is { } ds)
                    Consider(new SplitWitness(new VesselProbeCost(interventions, 2, ds, false), null, false, [l1, l2]));
            }
        }

        return best;
    }

    private static bool Settled(VesselProjectedValue x) =>
        !x.Open && !x.Value.Unread && (x.Value.IsCell || (x.Value.Value != 0 && x.Value.Value != VesselWords.AllMask));

    private static bool Conflicts(VesselProjectedValue x, VesselProjectedValue y) =>
        Settled(x) && Settled(y) && x.Value.IsCell == y.Value.IsCell &&
        (x.Value.IsCell ? x.Value.Value != y.Value.Value : (x.Value.Value & y.Value.Value) == 0);

    private static VesselProjectedValue[] CollapseLane(VesselProjectedValue[] values)
    {
        var list = new List<VesselProjectedValue>(values.Length);
        for (var i = 0; i < values.Length; i++)
        {
            if (i == 0 || values[i] != values[i - 1])
                list.Add(values[i]);
        }
        return [.. list];
    }

    private static (VesselProjectedValue, VesselProjectedValue)[] CollapsePairs((VesselProjectedValue, VesselProjectedValue)[] values)
    {
        var list = new List<(VesselProjectedValue, VesselProjectedValue)>(values.Length);
        for (var i = 0; i < values.Length; i++)
        {
            if (i == 0 || values[i] != values[i - 1])
                list.Add(values[i]);
        }
        return [.. list];
    }

    private static VesselPassageSample[] CollapsePassages(VesselPassageSample[] values)
    {
        var list = new List<VesselPassageSample>(values.Length);
        for (var i = 0; i < values.Length; i++)
        {
            if (i == 0 || values[i].Flow != 0 || values[i] != values[i - 1])
                list.Add(values[i]);
        }
        return [.. list];
    }

    private static (VesselProbeOutcome, VesselProjectedTrace?) Run(VesselCandidateSpec c, Lowered? l, int ticks)
    {
        if (l is null)
            return (VesselProbeOutcome.AbsentRole, null);
        IReadOnlyList<VesselMachine> machines = c.Assembly.Machines;
        if (l.ForeignTaker)
        {
            var lane = c.Roles.ExportedCellLane!.Value;
            var taker = VesselAssembly.Of(VesselParser.Parse($"M\nC ?\nC *\nP 0-1 1").Machines);
            var r = VesselAssemble.Combine([c.Assembly, taker],
                [new VesselPartBinding(1, 0, VesselSlotKind.Proxy, 0, 0, c.Roles.Machine, lane)]);
            if (r.Assembly is null)
                return (VesselProbeOutcome.StitchRefused, null);
            machines = r.Assembly.Machines;
        }
        var trace = VesselProject.Record(machines, c.Projection, ticks, l.Edits);
        if (trace.Refusal is not null)
            return (trace.RefusalKind == VesselTraceRefusalKind.AbsentRole ? VesselProbeOutcome.AbsentRole : VesselProbeOutcome.EditRefused, null);
        return trace.WorldRefusals.Count > 0 ? (VesselProbeOutcome.RanWithWorldRefusal, trace) : (VesselProbeOutcome.Ran, trace);
    }

    private static Lowered? Lower(VesselPerturbationKind kind, VesselProbeRole role, VesselCandidateSpec c, int ticks, int mid)
    {
        var r = c.Roles;
        var m = r.Machine;
        if (m < 0 || m >= c.Assembly.Machines.Count)
            return null;
        var machine = c.Assembly.Machines[m];
        Lowered E(params (int At, string Edit)[] edits) => new([.. edits.Select(e => new VesselTimedEdit(m, e.At, e.Edit))], false);

        int? Threshold(bool requireStoreAtom)
        {
            if (r.ThresholdMark is not { } k || k < 0 || k >= machine.Marks.Count)
                return null;
            var mk = machine.Marks[k];
            if (mk.MarkInt is not { } v)
                return null;
            if (requireStoreAtom && r.StoreCell is { } sc && mk.Atom != $"n{sc}")
                return null;
            return v;
        }

        switch (kind)
        {
            case VesselPerturbationKind.Baseline:
                return new Lowered([], false);
            case VesselPerturbationKind.FillZero:
                return (role == VesselProbeRole.TriggerCell ? r.TriggerCell : r.StoreCell) is { } fz && fz >= 0 && fz < machine.Cap.Count
                    ? E((0, $"fill {fz} 0")) : null;
            case VesselPerturbationKind.FillOne:
                return r.StoreCell is { } f1 && f1 >= 0 && f1 < machine.Cap.Count
                    ? E((0, $"fill {f1} 1")) : null;
            case VesselPerturbationKind.FillThreshold:
                return r.StoreCell is { } ft && ft >= 0 && ft < machine.Cap.Count && Threshold(true) is { } k0 && k0 >= 0
                    ? E((0, $"fill {ft} {k0}")) : null;
            case VesselPerturbationKind.FillOverThreshold:
                return r.StoreCell is { } fo && fo >= 0 && fo < machine.Cap.Count && Threshold(true) is { } k1 && k1 >= 0 && k1 < int.MaxValue
                    ? E((0, $"fill {fo} {k1 + 1}")) : null;
            case VesselPerturbationKind.CutStart:
                return r.TriggerPipe is { } tp && tp >= 0 && tp < machine.Pipes.Count
                    ? E((0, $"cut {tp}")) : null;
            case VesselPerturbationKind.CutMid:
                return mid >= 1 && mid < ticks && r.ReleasePipe is { } rp && rp >= 0 && rp < machine.Pipes.Count
                    ? E((mid, $"cut {rp}")) : null;
            case VesselPerturbationKind.WidthOne:
                return r.ReleasePipe is { } wp && wp >= 0 && wp < machine.Pipes.Count
                    ? E((0, $"width {wp} 1")) : null;
            case VesselPerturbationKind.MarkMinusOne:
                return r.ThresholdMark is { } mm && Threshold(false) is { } k2 && k2 > int.MinValue
                    ? E((0, $"mark {mm} {k2 - 1}")) : null;
            case VesselPerturbationKind.MarkPlusOne:
                return r.ThresholdMark is { } mp && Threshold(false) is { } k3 && k3 < int.MaxValue
                    ? E((0, $"mark {mp} {k3 + 1}")) : null;
            case VesselPerturbationKind.RecruitSpare:
                return r.SparePipe is { } sp && sp >= 0 && sp < machine.Pipes.Count && machine.Pipes[sp].Spare
                    ? E((0, $"recruit {sp}")) : null;
            case VesselPerturbationKind.WithdrawDriverMidRun:
                if (mid < 1 || mid >= ticks)
                    return null;
                return r.DriverPipe is { } dp && dp >= 0 && dp < machine.Pipes.Count ? E((mid, $"cut {dp}"))
                    : r.DriverCell is { } dc && dc >= 0 && dc < machine.Cap.Count ? E((mid, $"fill {dc} 0"))
                    : null;
            case VesselPerturbationKind.SecondForeignTaker:
                return r.ExportedCellLane is { } lane && lane >= 0 && lane < machine.Port.Count && machine.Port[lane].Kind == VesselRefKind.Cell
                    ? new Lowered([], true) : null;
            case VesselPerturbationKind.Plug:
                if (r.SocketSlot is not { } jp || jp < 0 || jp >= machine.Sockets.Count || !machine.Sockets[jp].Formal)
                    return null;
                if (r.PlugPeerMachine is not { } pm || r.PlugPeerLane is not { } pl
                    || pm < 0 || pm >= c.Assembly.Machines.Count || pl < 0 || pl >= c.Assembly.Machines[pm].Port.Count)
                    return null;
                return E((0, $"plug K{jp} {pm}.{pl}"));
            case VesselPerturbationKind.Unplug:
            case VesselPerturbationKind.PlugDelayed:
                if (r.SocketSlot is not { } js || js < 0 || js >= machine.Sockets.Count)
                    return null;
                var sock = machine.Sockets[js];
                if (kind == VesselPerturbationKind.Unplug)
                    return sock.Formal ? null : E((0, $"plug K{js} ?"));
                if (mid < 1 || mid >= ticks)
                    return null;
                if (!sock.Formal)
                    return E((0, $"plug K{js} ?"), (mid, $"plug K{js} {sock.Peer}.{sock.Lane}"));
                if (r.PlugPeerMachine is { } dpm && r.PlugPeerLane is { } dpl
                    && dpm >= 0 && dpm < c.Assembly.Machines.Count && dpl >= 0 && dpl < c.Assembly.Machines[dpm].Port.Count)
                    return E((mid, $"plug K{js} {dpm}.{dpl}"));
                return null;
            default:
                return null;
        }
    }
}
