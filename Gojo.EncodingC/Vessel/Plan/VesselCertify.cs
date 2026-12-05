using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>One candidate replay-anchored edit schedule.
/// Tracks both constituent primitive edit count (<c>Steps.Count</c>) and skeleton <paramref name="StepCount"/>.</summary>
public sealed record VesselPath(
    IReadOnlyList<VesselTimedEdit> Steps,
    int StepCount = 0)
{
    public static VesselPath Empty { get; } = new([], 0);
    public int EditCount => Steps.Count;
}

/// <summary>Pre-recording reservation meter (M2.0 B1 fix). Checked BEFORE every Core recording call
/// (<c>VesselPressureRead.Record</c>, <c>VesselProject.Record</c>, <c>VesselExpectation.CheckPassivity</c>×2,
/// and binder sensitivity recordings) so recording limits cannot be overshot.</summary>
public interface IVesselReplayMeter
{
    int RecordingsReserved { get; }
    int TicksReserved { get; }
    bool Exhausted { get; }
    bool TryReserve(int recordings, int ticks);
}

/// <summary>Scoped certificate issued by <see cref="VesselCertify.Path"/> for exactly one candidate path.
/// Always reflects deterministic replay from the initial program plus edits (never arbitrary live continuation).</summary>
public sealed record VesselPathCertificate(
    VesselGoalVerdict Verdict,
    VesselPath Path,
    VesselGoalDiff Goal,
    IReadOnlyList<VesselPressureTrace?> Pressures,
    IReadOnlyList<VesselProjectedTrace?> CaseTraces,
    int? RefusedStep,
    VesselTraceRefusalKind Refusal,
    uint BaseWorldRevision,
    IReadOnlyList<uint> PathWorldRevisions,
    bool CallerUntouched,
    bool IsReplayFromRoot = true,
    int Recordings = 0,
    bool MeterExhausted = false);

/// <summary>Single-path certifier (Axiom 1). Never enumerates, ranks, or repairs candidates;
/// enforces Fiat-edit prohibition and <see cref="VesselAssemble.TryEdit"/> seam guards, and
/// delegates all execution and contract evaluation strictly to <c>Gojo.Encoding.Core.Vessel</c>.</summary>
public static class VesselCertify
{
    public const int MaxGoalTicks = 24;
    private static readonly int AtMask = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

    private readonly record struct TaggedEdit(VesselTimedEdit Edit, bool IsPath, int OriginalIndex);

    /// <summary>Returns true if the edit verb is a Fiat / stock-creating operation forbidden as a path action.
    /// Probes in <see cref="VesselGoalCase.Probe"/> may still use Fiat edits to construct counterfactuals.</summary>
    public static bool IsFiatAction(string edit)
    {
        // The empty edit is refused as a path action; everything else is decided by Core's structured edit effect.
        if (string.IsNullOrWhiteSpace(edit))
            return true;
        return (VesselEdits.ClassifyEdit(edit) & (VesselEditEffect.Stock | VesselEditEffect.Law | VesselEditEffect.Containment)) != 0;
    }

    internal static string FingerprintLiveStates(IReadOnlyList<VesselMachine> machines)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var m in machines)
        {
            if (m.State is null) { sb.Append("N|"); continue; }
            sb.Append("S:");
            sb.Append(string.Join(",", m.State.N));
            if (m.State.Vec is { } vec)
            {
                sb.Append(";V:");
                for (var c = 0; c < vec.Length; c++)
                {
                    if (c > 0) sb.Append('/');
                    sb.Append(string.Join(",", vec[c]));
                }
            }
            if (m.State.Parcels is { } parcels)
            {
                sb.Append(";P:");
                for (var c = 0; c < parcels.Length; c++)
                {
                    sb.Append('[');
                    for (var i = 0; i < parcels[c].Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append(parcels[c][i].Id).Append('#').Append(parcels[c][i].Kind);
                    }
                    sb.Append(']');
                }
            }
            sb.Append('|');
        }
        return sb.ToString();
    }

    /// <summary>Certifies exactly one <paramref name="path"/> against <paramref name="goal"/>
    /// on fresh clones without mutating caller machines or assemblies.</summary>
    public static VesselPathCertificate Path(
        IReadOnlyList<VesselMachine> machines,
        VesselPath path,
        VesselPhysicalGoal goal,
        VesselAssembly? assembly = null,
        IVesselReplayMeter? meter = null)
    {
        var authoredCaseCount = goal.Cases.Count;
        var arms = new Dictionary<(int Case, string Key), int>();
        if (goal.Cases.Any(c => c.Clauses.Any(clause => clause is VesselReadingClause)))
        {
            var expanded = goal.Cases.ToList();
            var shares = new Dictionary<(string Probe, string Inert), int>();
            static string InertKey(VesselGoalCase c) => string.Join(',', c.InertMachines.Order());
            for (var ci = 0; ci < authoredCaseCount; ci++)
                shares.TryAdd((new Readings.VesselIntervention(expanded[ci].Probe).Key, InertKey(expanded[ci])), ci);
            for (var ci = 0; ci < authoredCaseCount; ci++)
            {
                var original = expanded[ci];
                foreach (var iv in original.Clauses.OfType<VesselReadingClause>().SelectMany(x => x.Reading.Interventions()))
                {
                    var armKey = (ci, iv.Key);
                    if (iv.Edits.Count == 0 || arms.ContainsKey(armKey))
                        continue;
                    IReadOnlyList<VesselTimedEdit> probes = [.. original.Probe, .. iv.Edits];
                    if (probes.Any(e => e.AtTick < 0 || e.AtTick > goal.Ticks
                        || e.MachineIndex < 0 || e.MachineIndex >= machines.Count))
                    {
                        arms[armKey] = -1;
                        continue;
                    }
                    var key = (new Readings.VesselIntervention(probes).Key, InertKey(original));
                    if (!shares.TryGetValue(key, out var arm))
                    {
                        shares.Add(key, arm = expanded.Count);
                        expanded.Add(new(probes, original.InertMachines, [new VesselReadingClause(new Readings.VesselAllOf([]))]));
                    }
                    arms[armKey] = arm;
                }
            }
            goal = goal with { Cases = expanded };
        }
        var safeTicks = goal.Ticks >= 0 ? goal.Ticks : 0;
        var baseRev = VesselProject.WorldRevisionOf(machines, safeTicks, []);
        var beforeText = VesselText.Write(machines, safeTicks);
        var beforeStates = machines.Select(m => m.State).ToArray();
        var beforeLiveFp = FingerprintLiveStates(machines);
        var beforeAsmText = assembly is not null ? VesselText.Write(assembly.Machines, safeTicks) : null;
        var recordings = 0;
        var meterExhausted = false;

        var rootSeedIds = new HashSet<int>();
        foreach (var rm in machines)
            foreach (var list in rm.InitialParcels.Values)
                foreach (var p in list)
                    if (p.Id > 0) rootSeedIds.Add(p.Id);

        bool TryReserve(int count)
        {
            if (meter is not null && !meter.TryReserve(count, safeTicks > 0 ? safeTicks : 1))
            {
                meterExhausted = true;
                return false;
            }
            recordings += count;
            return true;
        }

        bool CheckUntouched()
        {
            if (VesselText.Write(machines, safeTicks) != beforeText)
                return false;
            for (var i = 0; i < machines.Count; i++)
            {
                if (!ReferenceEquals(machines[i].State, beforeStates[i]))
                    return false;
            }
            if (FingerprintLiveStates(machines) != beforeLiveFp)
                return false;
            if (assembly is not null && VesselText.Write(assembly.Machines, safeTicks) != beforeAsmText)
                return false;
            return true;
        }

        VesselPathCertificate FailEarly(VesselTraceRefusalKind refusal, int? refusedStep)
        {
            var terms = new List<VesselGoalTermDiff>();
            for (var ci = 0; ci < goal.Cases.Count; ci++)
            {
                for (var ki = 0; ki < goal.Cases[ci].Clauses.Count; ki++)
                {
                    terms.Add(new VesselGoalTermDiff(
                        ci, ki,
                        refusal == VesselTraceRefusalKind.AbsentRole ? VesselTermStatus.AbsentRole : VesselTermStatus.Refused,
                        VesselWords.AllMask, null, null, null, null, null));
                }
            }
            var diff = new VesselGoalDiff(VesselGoalVerdict.Unresolved, terms, [], 0, 0, terms.Count);
            return new VesselPathCertificate(
                VesselGoalVerdict.Unresolved, path, diff, [], [],
                refusedStep, refusal, baseRev, [], CheckUntouched(), IsReplayFromRoot: true,
                Recordings: recordings, MeterExhausted: meterExhausted);
        }

        if (goal.Ticks < 0 || goal.Ticks > MaxGoalTicks || goal.Cases.Count == 0)
            return FailEarly(VesselTraceRefusalKind.OutOfHorizon, null);

        // Bind machines and optional assembly to one root.
        if (assembly is not null && beforeAsmText != beforeText)
            return FailEarly(VesselTraceRefusalKind.EditRefused, null);

        foreach (var gc in goal.Cases)
        {
            if (gc.Clauses.Count == 0)
                return FailEarly(VesselTraceRefusalKind.EditRefused, null);
            foreach (var pe in gc.Probe)
            {
                if (pe.AtTick < 0 || pe.AtTick > goal.Ticks)
                    return FailEarly(VesselTraceRefusalKind.OutOfHorizon, null);
                if (pe.MachineIndex < 0 || pe.MachineIndex >= machines.Count)
                    return FailEarly(VesselTraceRefusalKind.AbsentRole, null);
            }
            foreach (var im in gc.InertMachines)
            {
                if (im < 0 || im >= machines.Count)
                    return FailEarly(VesselTraceRefusalKind.AbsentRole, null);
            }
        }

        // Validate every path step: tick bounds, machine index, and Fiat prohibition.
        for (var i = 0; i < path.Steps.Count; i++)
        {
            var st = path.Steps[i];
            if (st.AtTick < 0 || st.AtTick > goal.Ticks)
                return FailEarly(VesselTraceRefusalKind.OutOfHorizon, i);
            if (st.MachineIndex < 0 || st.MachineIndex >= machines.Count)
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
            if (IsFiatAction(st.Edit))
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
        }

        // Always guard @0 AND @t>0 path edits through VesselAssemble.TryEdit (defaulting to VesselAssembly.Of(machines)).
        var rootAsm = assembly ?? VesselAssembly.Of(machines);
        var originalTakingProxies = new HashSet<(int Machine, int Cell)>();
        for (var rmi = 0; rmi < rootAsm.Machines.Count; rmi++)
        {
            var rm = rootAsm.Machines[rmi];
            foreach (var (pCell, ep) in rm.Proxy)
            {
                if (!ep.Formal && rm.Pipes.Any(p => p.A == pCell || p.B == pCell))
                    originalTakingProxies.Add((rmi, pCell));
            }
        }

        var curAsm = rootAsm;
        for (var i = 0; i < path.Steps.Count; i++)
        {
            var st = path.Steps[i];
            if (st.AtTick != 0)
                continue;
            var editRes = VesselAssemble.TryEdit(curAsm, st.MachineIndex, st.Edit, originalTakingProxies);
            if (editRes.Assembly is null || editRes.Refusals.Count > 0)
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
            curAsm = editRes.Assembly;
        }
        var postZeroAsm = curAsm;

        // Also seam-guard every @t > 0 path edit in tick order against the post-@0 assembly when no case probe adds topology!
        var anyProbeAddsTopology = goal.Cases.Any(gc => gc.Probe.Any(pe =>
        {
            var toks = (pe.Edit ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return toks.Length > 0 && toks[0] is "add" or "spare" or "cell" or "socket" or "landmark";
        }));
        if (!anyProbeAddsTopology)
        {
            var timedGuardAsm = postZeroAsm;
            var timedIndices = Enumerable.Range(0, path.Steps.Count)
                .Where(i => path.Steps[i].AtTick > 0)
                .OrderBy(i => path.Steps[i].AtTick)
                .ThenBy(i => i);
            foreach (var i in timedIndices)
            {
                var st = path.Steps[i];
                var editRes = VesselAssemble.TryEdit(timedGuardAsm, st.MachineIndex, st.Edit, originalTakingProxies);
                if (editRes.Assembly is null || editRes.Refusals.Count > 0)
                    return FailEarly(VesselTraceRefusalKind.EditRefused, i);
                timedGuardAsm = editRes.Assembly;
            }
        }

        var postZeroBase = postZeroAsm.Machines.Select(m => m.Clone()).ToList();
        var timedPathTagged = new List<TaggedEdit>();
        for (var i = 0; i < path.Steps.Count; i++)
        {
            if (path.Steps[i].AtTick > 0)
                timedPathTagged.Add(new TaggedEdit(path.Steps[i], IsPath: true, OriginalIndex: i));
        }

        var allTerms = new List<VesselGoalTermDiff>();
        var pressures = new List<VesselPressureTrace?>(goal.Cases.Count);
        var caseTraces = new List<VesselProjectedTrace?>(goal.Cases.Count);
        var caseRevs = new List<uint>(goal.Cases.Count);
        var savedCases = new List<(IReadOnlyList<VesselMachine> Machines, IReadOnlyList<VesselTimedEdit> Edits)?>(goal.Cases.Count);
        var anyHardRefusal = false;
        int? firstRefusedStep = null;
        var topRefusal = VesselTraceRefusalKind.None;

        for (var ci = 0; ci < goal.Cases.Count; ci++)
        {
            var gc = goal.Cases[ci];
            var isAuthoredCase = ci < authoredCaseCount;

            // 1. Reject timed path actions on inert machines OR any path step undoing a probe-cut pipe on a counterfactual case.
            var inertSet = new HashSet<int>(gc.InertMachines);
            var probeCutPipes = CollectProbeCutPipes(gc.Probe);
            int? illegalTimedStep = null;
            for (var si = 0; si < path.Steps.Count; si++)
            {
                var st = path.Steps[si];
                if (UndoesProbeCut(st, probeCutPipes))
                {
                    illegalTimedStep = si;
                    break;
                }
                if (st.AtTick > 0 && inertSet.Contains(st.MachineIndex))
                {
                    illegalTimedStep = si;
                    break;
                }
            }

            if (illegalTimedStep is int badStep)
            {
                if (isAuthoredCase)
                {
                    anyHardRefusal = true;
                    firstRefusedStep ??= badStep;
                    if (topRefusal == VesselTraceRefusalKind.None)
                        topRefusal = VesselTraceRefusalKind.EditRefused;
                }
                pressures.Add(null);
                caseTraces.Add(null);
                caseRevs.Add(0);
                savedCases.Add(null);
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                {
                    allTerms.Add(new VesselGoalTermDiff(
                        ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, path.Steps[badStep].AtTick, null, null, null, null));
                }
                continue;
            }

            // 2. Apply probe @0 edits first on caseMachines, THEN cut ALL pipes on InertMachines (catches probe-added pipes too).
            var caseMachines = postZeroBase.Select(m => m.Clone()).ToList();
            var probeZeroFailed = false;
            foreach (var pe in gc.Probe)
            {
                if (pe.AtTick != 0)
                    continue;
                if (!VesselEdits.TryApply(caseMachines[pe.MachineIndex], pe.Edit, out _, out _, caseMachines, pe.MachineIndex))
                {
                    probeZeroFailed = true;
                    break;
                }
            }
            if (probeZeroFailed)
            {
                if (isAuthoredCase)
                {
                    anyHardRefusal = true;
                    if (topRefusal == VesselTraceRefusalKind.None)
                        topRefusal = VesselTraceRefusalKind.EditRefused;
                }
                pressures.Add(null);
                caseTraces.Add(null);
                caseRevs.Add(0);
                savedCases.Add(null);
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselGoalTermDiff(ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, 0, null, null, null, null));
                continue;
            }

            // Collect known positive parcel IDs for this case (initial root + any @0 probe seeds)
            var knownSeedIds = new HashSet<int>(rootSeedIds);
            foreach (var cm in caseMachines)
                foreach (var list in cm.InitialParcels.Values)
                    foreach (var p in list)
                        if (p.Id > 0) knownSeedIds.Add(p.Id);

            // If probes added topology, run per-case TryEdit guard on @t > 0 path steps interleaved with @t > 0 probe edits in tick order
            if (anyProbeAddsTopology && timedPathTagged.Count > 0)
            {
                var caseGuardAsm = VesselAssembly.Of(caseMachines);
                var interleaved = new List<TaggedEdit>(timedPathTagged.Count + gc.Probe.Count);
                interleaved.AddRange(timedPathTagged);
                for (var pi = 0; pi < gc.Probe.Count; pi++)
                {
                    if (gc.Probe[pi].AtTick > 0)
                        interleaved.Add(new TaggedEdit(gc.Probe[pi], IsPath: false, OriginalIndex: pi));
                }
                int? caseBadStep = null;
                foreach (var item in interleaved.OrderBy(t => t.Edit.AtTick).ThenBy(t => t.IsPath ? 0 : 1).ThenBy(t => t.OriginalIndex))
                {
                    if (item.IsPath)
                    {
                        var editRes = VesselAssemble.TryEdit(caseGuardAsm, item.Edit.MachineIndex, item.Edit.Edit, originalTakingProxies);
                        if (editRes.Assembly is null || editRes.Refusals.Count > 0)
                        {
                            caseBadStep = item.OriginalIndex;
                            break;
                        }
                        caseGuardAsm = editRes.Assembly;
                    }
                    else
                    {
                        var nextMachines = caseGuardAsm.Machines.Select(m => m.Clone()).ToList();
                        if (VesselEdits.TryApply(nextMachines[item.Edit.MachineIndex], item.Edit.Edit, out _, out _, nextMachines, item.Edit.MachineIndex))
                            caseGuardAsm = new VesselAssembly(nextMachines, caseGuardAsm.Witness);
                    }
                }
                if (caseBadStep is int bs)
                {
                    if (isAuthoredCase)
                    {
                        anyHardRefusal = true;
                        firstRefusedStep ??= bs;
                        if (topRefusal == VesselTraceRefusalKind.None)
                            topRefusal = VesselTraceRefusalKind.EditRefused;
                    }
                    pressures.Add(null);
                    caseTraces.Add(null);
                    caseRevs.Add(0);
                    savedCases.Add(null);
                    for (var ki = 0; ki < gc.Clauses.Count; ki++)
                        allTerms.Add(new VesselGoalTermDiff(ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, path.Steps[bs].AtTick, null, null, null, null));
                    continue;
                }
            }

            var taggedCaseEdits = new List<TaggedEdit>();
            foreach (var inertMi in gc.InertMachines)
            {
                for (var pk = 0; pk < caseMachines[inertMi].Pipes.Count; pk++)
                    taggedCaseEdits.Add(new TaggedEdit(new VesselTimedEdit(inertMi, 0, $"cut {pk}"), IsPath: false, OriginalIndex: -1));
            }

            // Stable ordering by AtTick: path steps precede probe steps at equal ticks, preserving within-source order.
            var timedUnsorted = new List<TaggedEdit>(timedPathTagged.Count + gc.Probe.Count);
            timedUnsorted.AddRange(timedPathTagged);
            for (var pi = 0; pi < gc.Probe.Count; pi++)
            {
                if (gc.Probe[pi].AtTick > 0)
                    timedUnsorted.Add(new TaggedEdit(gc.Probe[pi], IsPath: false, OriginalIndex: pi));
            }
            taggedCaseEdits.AddRange(timedUnsorted.OrderBy(t => t.Edit.AtTick));
            var caseEdits = taggedCaseEdits.Select(t => t.Edit).ToList();
            savedCases.Add((caseMachines, caseEdits));

            // Build non-publishing projection covering Focus plus all Count/Word clauses.
            var projLanes = new List<VesselLaneRef>();
            var laneIndex = new Dictionary<VesselLaneRef, int>();
            if (goal.Focus is not null)
            {
                foreach (var l in goal.Focus.Lanes)
                {
                    if (!laneIndex.ContainsKey(l))
                    {
                        laneIndex[l] = projLanes.Count;
                        projLanes.Add(l);
                    }
                }
            }
            foreach (var cl in gc.Clauses)
            {
                if (cl is VesselCountClause cc && !laneIndex.ContainsKey(cc.Lane))
                {
                    laneIndex[cc.Lane] = projLanes.Count;
                    projLanes.Add(cc.Lane);
                }
                else if (cl is VesselWordClause wc && !laneIndex.ContainsKey(wc.Lane))
                {
                    laneIndex[wc.Lane] = projLanes.Count;
                    projLanes.Add(wc.Lane);
                }
            }

            var caseProj = new VesselProjection(projLanes, goal.Focus?.Passages);
            if (!TryReserve(2))
            {
                pressures.Add(null);
                caseTraces.Add(null);
                caseRevs.Add(0);
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselGoalTermDiff(ci, ki, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null));
                break;
            }
            var pressure = VesselPressureRead.Record(caseMachines, goal.Ticks, caseEdits);
            var trace = VesselProject.Record(caseMachines, caseProj, goal.Ticks, caseEdits);

            pressures.Add(pressure);
            caseTraces.Add(trace);
            caseRevs.Add(pressure.WorldRevision);

            // Check explicit Focus validity (a nonexistent Focus lane must not silently certify Reached!)
            if (goal.Focus is not null && trace.RefusalKind != VesselTraceRefusalKind.None)
            {
                if (!TryReserve(1))
                {
                    for (var ki = 0; ki < gc.Clauses.Count; ki++)
                        allTerms.Add(new VesselGoalTermDiff(ci, ki, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null));
                    break;
                }
                var focusTrace = VesselProject.Record(caseMachines, goal.Focus, goal.Ticks, caseEdits);
                if (focusTrace.RefusalKind != VesselTraceRefusalKind.None)
                {
                    if (isAuthoredCase)
                    {
                        anyHardRefusal = true;
                        if (topRefusal == VesselTraceRefusalKind.None)
                            topRefusal = focusTrace.RefusalKind;
                    }
                    var st = focusTrace.RefusalKind == VesselTraceRefusalKind.AbsentRole
                        ? VesselTermStatus.AbsentRole
                        : VesselTermStatus.Refused;
                    for (var ki = 0; ki < gc.Clauses.Count; ki++)
                        allTerms.Add(new VesselGoalTermDiff(ci, ki, st, VesselWords.AllMask, null, null, null, null, null));
                    continue;
                }
            }

            if (pressure.Refusal != VesselTraceRefusalKind.None)
            {
                if (isAuthoredCase)
                {
                    anyHardRefusal = true;
                    if (topRefusal == VesselTraceRefusalKind.None)
                        topRefusal = pressure.Refusal;
                    if (firstRefusedStep is null && pressure.RefusedEditIndex is int ei && ei >= 0 && ei < taggedCaseEdits.Count)
                    {
                        var te = taggedCaseEdits[ei];
                        if (te.IsPath)
                            firstRefusedStep = te.OriginalIndex;
                    }
                }
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                {
                    allTerms.Add(new VesselGoalTermDiff(
                        ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, pressure.RefusedTick, null, null, null, null));
                }
                continue;
            }

            if (pressure.WorldRefusalCount > 0 || trace.WorldRefusals.Count > 0
                || pressure.StructuralRefusals.Count > 0 || pressure.QuantumWorkCapped)
            {
                if (isAuthoredCase)
                {
                    anyHardRefusal = true;
                    if (topRefusal == VesselTraceRefusalKind.None)
                        topRefusal = VesselTraceRefusalKind.StitchRefused;
                }
                var firstRefTick = pressure.Events
                    .Where(e => e.Kind is VesselPressureKind.SkippedContested or VesselPressureKind.SkippedDangling)
                    .Select(e => (int?)e.Tick)
                    .FirstOrDefault() ?? 0;
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                {
                    allTerms.Add(new VesselGoalTermDiff(
                        ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, firstRefTick, null, null, null, null));
                }
                continue;
            }

            // Build case-adjusted assembly for any Passivity clause on this case (preserving witness if same machine count).
            var caseAsmForPassivity = postZeroAsm.Machines.Count == caseMachines.Count
                ? new VesselAssembly(caseMachines.Select(m => m.Clone()).ToList(), postZeroAsm.Witness)
                : VesselAssembly.Of(caseMachines);
            // Apply inert cuts @0 onto caseAsmForPassivity machines so passivity matches the actual case @0 world.
            foreach (var inertMi in gc.InertMachines)
            {
                for (var pk = 0; pk < caseAsmForPassivity.Machines[inertMi].Pipes.Count; pk++)
                    VesselEdits.TryApply(caseAsmForPassivity.Machines[inertMi], $"cut {pk}", out _);
            }

            for (var ki = 0; ki < gc.Clauses.Count; ki++)
            {
                if (meterExhausted)
                {
                    allTerms.Add(new VesselGoalTermDiff(ci, ki, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null));
                    continue;
                }
                var clause = gc.Clauses[ki];
                var term = EvaluateClause(
                    ci, ki, clause, caseMachines, caseEdits, goal.Ticks,
                    trace, pressure, laneIndex, caseAsmForPassivity, timedPathTagged, knownSeedIds, TryReserve);
                allTerms.Add(term);
            }
            if (meterExhausted)
                break;
        }

        // Fill remaining untouched cases as Unobserved if meter stopped mid-goal
        for (var remCi = pressures.Count; remCi < goal.Cases.Count; remCi++)
        {
            pressures.Add(null);
            caseTraces.Add(null);
            caseRevs.Add(0);
            for (var ki = 0; ki < goal.Cases[remCi].Clauses.Count; ki++)
                allTerms.Add(new VesselGoalTermDiff(remCi, ki, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null));
        }

        // Resolve any multi-intervention VesselReadingClause terms across deduplicated arms in this single certificate
        if (arms.Count > 0)
        {
            allTerms.RemoveAll(t => t.CaseIndex >= authoredCaseCount);
            for (var i = 0; i < allTerms.Count; i++)
            {
                var term = allTerms[i];
                var ci = term.CaseIndex;
                if (term.Status == VesselTermStatus.Refused || pressures[ci] is not { } factualTrace
                    || goal.Cases[ci].Clauses[term.ClauseIndex] is not VesselReadingClause rc
                    || !rc.Reading.Interventions().Any(iv => iv.Edits.Count > 0))
                    continue;
                var fSaved = ci < savedCases.Count ? savedCases[ci] : null;
                var fMachines = fSaved?.Machines ?? machines;
                var fEdits = fSaved?.Edits ?? [];
                var dict = new Dictionary<string, Readings.VesselCaseObservation>
                {
                    [Readings.VesselIntervention.Factual.Key] = Readings.VesselReadings.ObservationOf(fMachines, goal.Ticks, fEdits, factualTrace)
                };
                foreach (var iv in rc.Reading.Interventions())
                {
                    if (iv.Edits.Count == 0 || dict.ContainsKey(iv.Key))
                        continue;
                    var arm = arms.GetValueOrDefault((ci, iv.Key), -1);
                    var armTrace = arm >= 0 && arm < pressures.Count ? pressures[arm] : null;
                    var aSaved = arm >= 0 && arm < savedCases.Count ? savedCases[arm] : null;
                    var aMachines = aSaved?.Machines ?? machines;
                    var aEdits = aSaved?.Edits ?? [];
                    dict[iv.Key] = Readings.VesselReadings.ObservationOf(aMachines, goal.Ticks, aEdits, armTrace, meterExhausted);
                }
                var r = rc.Reading.Evaluate(new Readings.VesselReadingContext(dict));
                allTerms[i] = ReadingResultToTerm(ci, term.ClauseIndex, r);
            }
            pressures.RemoveRange(authoredCaseCount, pressures.Count - authoredCaseCount);
            caseTraces.RemoveRange(authoredCaseCount, caseTraces.Count - authoredCaseCount);
            caseRevs.RemoveRange(authoredCaseCount, caseRevs.Count - authoredCaseCount);
        }

        var met = 0;
        var unmet = 0;
        var unresolved = 0;
        foreach (var t in allTerms)
        {
            if (t.Status == VesselTermStatus.Met) met++;
            else if (t.Status == VesselTermStatus.Unmet) unmet++;
            else unresolved++;
        }

        VesselGoalVerdict verdict;
        if (meterExhausted || anyHardRefusal)
            verdict = VesselGoalVerdict.Unresolved;
        else if (unmet > 0)
            verdict = VesselGoalVerdict.NotReached;
        else if (unresolved > 0)
            verdict = VesselGoalVerdict.Unresolved;
        else
            verdict = VesselGoalVerdict.Reached;

        var goalDiff = new VesselGoalDiff(verdict, allTerms, caseRevs, met, unmet, unresolved);
        return new VesselPathCertificate(
            verdict, path, goalDiff, pressures, caseTraces,
            firstRefusedStep, topRefusal, baseRev, caseRevs, CheckUntouched(), IsReplayFromRoot: true,
            Recordings: recordings, MeterExhausted: meterExhausted);
    }

    private static List<(int Machine, int Pipe, int Tick)> CollectProbeCutPipes(IReadOnlyList<VesselTimedEdit> probe)
    {
        var cuts = new List<(int, int, int)>();
        foreach (var pe in probe)
        {
            var tokens = (pe.Edit ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 2 && tokens[0] == "cut" && int.TryParse(tokens[1], out var p))
                cuts.Add((pe.MachineIndex, p, pe.AtTick));
        }
        return cuts;
    }

    private static bool UndoesProbeCut(VesselTimedEdit step, List<(int Machine, int Pipe, int Tick)> probeCuts)
    {
        if (probeCuts.Count == 0)
            return false;
        var tokens = (step.Edit ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 2 && tokens[0] == "recruit" && int.TryParse(tokens[1], out var p))
            return probeCuts.Any(pc => pc.Machine == step.MachineIndex && pc.Pipe == p && step.AtTick >= pc.Tick);
        return false;
    }

    private static VesselGoalTermDiff ReadingResultToTerm(int caseIdx, int clauseIdx, Readings.VesselReadingResult r)
    {
        var status = r.Truth switch
        {
            Readings.VesselTruth.Met => VesselTermStatus.Met,
            Readings.VesselTruth.Unmet => VesselTermStatus.Unmet,
            _ => r.Cause switch
            {
                Readings.VesselUnknownCause.OpenSlot => VesselTermStatus.Open,
                Readings.VesselUnknownCause.AbsentRole => VesselTermStatus.AbsentRole,
                Readings.VesselUnknownCause.Refused => VesselTermStatus.Refused,
                _ => VesselTermStatus.Unobserved
            }
        };
        return new VesselGoalTermDiff(
            caseIdx, clauseIdx, status,
            status == VesselTermStatus.Met ? AtMask : VesselWords.AllMask,
            r.WitnessTick, null, null, null, null);
    }

    /// <summary>Evaluates an M4A/M4B reading as a goal term on this case's own certified replay (no second executor).
    /// Multi-intervention readings are evaluated in the post-loop arm merge above.</summary>
    private static VesselGoalTermDiff EvaluateReading(
        int caseIdx,
        int clauseIdx,
        VesselReadingClause rc,
        IReadOnlyList<VesselMachine> caseMachines,
        IReadOnlyList<VesselTimedEdit> caseEdits,
        int ticks,
        VesselPressureTrace pressure)
    {
        if (rc.Reading.Interventions().Any(i => i.Edits.Count > 0))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);
        var ctx = Readings.VesselReadings.ContextOf(caseMachines, ticks, caseEdits, pressure);
        return ReadingResultToTerm(caseIdx, clauseIdx, rc.Reading.Evaluate(ctx));
    }

    private static VesselGoalTermDiff EvaluateClause(
        int caseIdx,
        int clauseIdx,
        VesselGoalClause clause,
        IReadOnlyList<VesselMachine> caseMachines,
        IReadOnlyList<VesselTimedEdit> caseEdits,
        int ticks,
        VesselProjectedTrace sharedTrace,
        VesselPressureTrace pressure,
        Dictionary<VesselLaneRef, int> laneIndex,
        VesselAssembly caseAssembly,
        IReadOnlyList<TaggedEdit> timedPathSteps,
        HashSet<int> knownSeedIds,
        Func<int, bool> tryReserve)
    {
        switch (clause)
        {
            case VesselCountClause cc:
                return EvaluateCount(caseIdx, clauseIdx, cc, caseMachines, caseEdits, ticks, sharedTrace, laneIndex, tryReserve);

            case VesselWordClause wc:
                return EvaluateWord(caseIdx, clauseIdx, wc, caseMachines, caseEdits, ticks, sharedTrace, laneIndex, tryReserve);

            case VesselFlowTerm ft:
                return EvaluateFlow(caseIdx, clauseIdx, ft, caseMachines, ticks, pressure);

            case VesselParcelAtClause pa:
                return EvaluateParcelAt(caseIdx, clauseIdx, pa, caseMachines, ticks, pressure, knownSeedIds);

            case VesselParcelDeliveredClause pd:
                return EvaluateParcelDelivered(caseIdx, clauseIdx, pd, caseMachines, ticks, pressure, knownSeedIds);

            case VesselOrderClause oc:
                return EvaluateOrder(caseIdx, clauseIdx, oc, caseMachines, ticks, pressure, knownSeedIds);

            case VesselReadingClause rc:
                return EvaluateReading(caseIdx, clauseIdx, rc, caseMachines, caseEdits, ticks, pressure);

            case VesselPhaseGoalClause pc:
            {
                if (!tryReserve(1))
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);
                var pt = VesselProject.Record(caseMachines, pc.Projection, ticks, caseEdits);
                if (pt.RefusalKind != VesselTraceRefusalKind.None)
                {
                    var st = pt.RefusalKind == VesselTraceRefusalKind.AbsentRole
                        ? VesselTermStatus.AbsentRole
                        : VesselTermStatus.Refused;
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, st, VesselWords.AllMask, null, null, null, null, null);
                }
                var ev = VesselPhase.Check(pc.Contract, pt);
                var status = ev.Verdict switch
                {
                    VesselPhaseVerdict.Established => VesselTermStatus.Met,
                    VesselPhaseVerdict.NotEstablished when !pc.RequireEstablished
                        && ev.Cause is VesselPhaseCause.None or VesselPhaseCause.Horizon => VesselTermStatus.Met,
                    VesselPhaseVerdict.Violated => VesselTermStatus.Unmet,
                    _ => ev.Cause == VesselPhaseCause.AbsentRole ? VesselTermStatus.AbsentRole
                        : ev.Cause == VesselPhaseCause.Refusal ? VesselTermStatus.Refused
                        : ev.Cause == VesselPhaseCause.Horizon ? VesselTermStatus.Unmet
                        : ev.Cause == VesselPhaseCause.None ? VesselTermStatus.Unmet
                        : VesselTermStatus.Unobserved
                };
                return new VesselGoalTermDiff(
                    caseIdx, clauseIdx, status,
                    status == VesselTermStatus.Met ? AtMask : VesselWords.AllMask,
                    ev.Tick, null, ev, null, null);
            }

            case VesselExpectationGoalClause ec:
            {
                if (!tryReserve(1))
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);
                var et = VesselProject.Record(caseMachines, ec.Projection, ticks, caseEdits);
                if (et.RefusalKind != VesselTraceRefusalKind.None)
                {
                    var st = et.RefusalKind == VesselTraceRefusalKind.AbsentRole
                        ? VesselTermStatus.AbsentRole
                        : VesselTermStatus.Refused;
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, st, VesselWords.AllMask, null, null, null, null, null);
                }
                var ev = VesselExpectation.Evaluate(ec.Contract, et);
                var status = ev.Verdict switch
                {
                    VesselExpectationVerdict.Conforming => VesselTermStatus.Met,
                    VesselExpectationVerdict.Deviating => VesselTermStatus.Unmet,
                    _ => ev.Cause == VesselExpectationCause.OpenSlot ? VesselTermStatus.Open
                        : ev.Cause == VesselExpectationCause.AbsentRole ? VesselTermStatus.AbsentRole
                        : ev.Cause == VesselExpectationCause.Refusal ? VesselTermStatus.Refused
                        : VesselTermStatus.Unobserved
                };
                var isCell = ec.Contract.Test.Lane >= 0 && ec.Contract.Test.Lane < et.LaneMeta.Count && et.LaneMeta[ec.Contract.Test.Lane].IsCell;
                var dir = status == VesselTermStatus.Met
                    ? AtMask
                    : isCell
                        ? VesselWords.Bit(VesselWords.After)
                        : VesselWords.AllMask;
                return new VesselGoalTermDiff(
                    caseIdx, clauseIdx, status, dir,
                    ev.FirstDeviationTick, null, null, ev, null);
            }

            case VesselPassivityGoalClause pass:
            {
                // If timed path edits exist on this case, CheckPassivity cannot certify mid-run mutation of the observer.
                if (timedPathSteps.Count > 0)
                {
                    return new VesselGoalTermDiff(
                        caseIdx, clauseIdx, VesselTermStatus.Unobserved,
                        VesselWords.AllMask, timedPathSteps[0].Edit.AtTick, null, null, null, null);
                }
                if (!tryReserve(2))
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);
                var ev = VesselExpectation.CheckPassivity(caseAssembly, pass.ObserverPartPath, ticks);
                var status = ev.Verdict switch
                {
                    VesselPassivityVerdict.Passive => VesselTermStatus.Met,
                    VesselPassivityVerdict.Taking or VesselPassivityVerdict.Read or VesselPassivityVerdict.Perturbing => VesselTermStatus.Unmet,
                    _ => VesselTermStatus.Refused
                };
                return new VesselGoalTermDiff(
                    caseIdx, clauseIdx, status,
                    status == VesselTermStatus.Met ? AtMask : VesselWords.AllMask,
                    ev.BodyComparison?.Tick, null, null, null, ev);
            }

            default:
                return new VesselGoalTermDiff(
                    caseIdx, clauseIdx, VesselTermStatus.Refused,
                    VesselWords.AllMask, null, null, null, null, null);
        }
    }

    private static VesselGoalTermDiff EvaluateCount(
        int caseIdx,
        int clauseIdx,
        VesselCountClause cc,
        IReadOnlyList<VesselMachine> caseMachines,
        IReadOnlyList<VesselTimedEdit> caseEdits,
        int ticks,
        VesselProjectedTrace sharedTrace,
        Dictionary<VesselLaneRef, int> laneIndex,
        Func<int, bool> tryReserve)
    {
        if (cc.Window.First < 0 || cc.Window.Last < cc.Window.First || cc.Window.Last > ticks)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);
        if (cc.Min is int mn && cc.Max is int mx && mn > mx)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);

        var trace = sharedTrace;
        int col;
        if (sharedTrace.RefusalKind == VesselTraceRefusalKind.None && laneIndex.TryGetValue(cc.Lane, out col))
        {
            // reuse sharedTrace
        }
        else
        {
            if (!tryReserve(1))
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);
            trace = VesselProject.Record(caseMachines, new VesselProjection([cc.Lane]), ticks, caseEdits);
            if (trace.RefusalKind != VesselTraceRefusalKind.None)
            {
                var st = trace.RefusalKind == VesselTraceRefusalKind.AbsentRole
                    ? VesselTermStatus.AbsentRole
                    : VesselTermStatus.Refused;
                return new VesselGoalTermDiff(caseIdx, clauseIdx, st, VesselWords.AllMask, null, null, null, null, null);
            }
            col = 0;
        }

        if (!trace.LaneMeta[col].IsCell)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);

        if (cc.Quantifier == VesselWindowQuantifier.All)
        {
            int? lastObs = null;
            for (var t = cc.Window.First; t <= cc.Window.Last; t++)
            {
                var sample = trace.Rows[t][col];
                if (sample.Open)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, t, null, null, null, null);
                if (sample.Value.Unread)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);

                var v = sample.Value.Value;
                lastObs = v;
                if (cc.Min is int min && v < min)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unmet, VesselWords.Bit(VesselWords.After), t, v, null, null, null);
                if (cc.Max is int max && v > max)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unmet, VesselWords.Bit(VesselWords.Before), t, v, null, null, null);
            }
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, AtMask, null, lastObs, null, null, null);
        }

        var sawOpen = false;
        var sawUnread = false;
        int? firstFailTick = null;
        int? lastFailVal = null;
        var failDir = VesselWords.AllMask;

        for (var t = cc.Window.First; t <= cc.Window.Last; t++)
        {
            var sample = trace.Rows[t][col];
            if (sample.Open) { sawOpen = true; firstFailTick ??= t; continue; }
            if (sample.Value.Unread) { sawUnread = true; firstFailTick ??= t; continue; }

            var v = sample.Value.Value;
            var okMin = cc.Min is not int min || v >= min;
            var okMax = cc.Max is not int max || v <= max;
            if (okMin && okMax)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, AtMask, null, v, null, null, null);

            firstFailTick ??= t;
            lastFailVal = v;
            failDir = !okMin ? VesselWords.Bit(VesselWords.After) : VesselWords.Bit(VesselWords.Before);
        }

        if (sawOpen)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, firstFailTick, null, null, null, null);
        if (sawUnread)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, firstFailTick, null, null, null, null);
        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unmet, failDir, firstFailTick, lastFailVal, null, null, null);
    }

    private static VesselGoalTermDiff EvaluateWord(
        int caseIdx,
        int clauseIdx,
        VesselWordClause wc,
        IReadOnlyList<VesselMachine> caseMachines,
        IReadOnlyList<VesselTimedEdit> caseEdits,
        int ticks,
        VesselProjectedTrace sharedTrace,
        Dictionary<VesselLaneRef, int> laneIndex,
        Func<int, bool> tryReserve)
    {
        if (wc.Window.First < 0 || wc.Window.Last < wc.Window.First || wc.Window.Last > ticks)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);

        var trace = sharedTrace;
        int col;
        if (sharedTrace.RefusalKind == VesselTraceRefusalKind.None && laneIndex.TryGetValue(wc.Lane, out col))
        {
            // reuse sharedTrace
        }
        else
        {
            if (!tryReserve(1))
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);
            trace = VesselProject.Record(caseMachines, new VesselProjection([wc.Lane]), ticks, caseEdits);
            if (trace.RefusalKind != VesselTraceRefusalKind.None)
            {
                var st = trace.RefusalKind == VesselTraceRefusalKind.AbsentRole
                    ? VesselTermStatus.AbsentRole
                    : VesselTermStatus.Refused;
                return new VesselGoalTermDiff(caseIdx, clauseIdx, st, VesselWords.AllMask, null, null, null, null, null);
            }
            col = 0;
        }

        if (trace.LaneMeta[col].IsCell)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);

        if (wc.Quantifier == VesselWindowQuantifier.All)
        {
            for (var t = wc.Window.First; t <= wc.Window.Last; t++)
            {
                var sample = trace.Rows[t][col];
                if (sample.Open)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, t, null, null, null, null);
                var mask = sample.Value.Value;
                if (mask == 0 || mask == VesselWords.AllMask)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, mask, null, null, null);
                if (!VesselWords.Holds(mask, wc.WantMask, wc.Certain))
                {
                    // Straddling support under Certain mode is inconclusive (Unobserved), matching VesselPhase.Status.
                    if (wc.Certain && (mask & wc.WantMask) != 0)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, mask, null, null, null);
                    var dir = DirectionToward(mask, wc.WantMask);
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unmet, dir, t, mask, null, null, null);
                }
            }
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, AtMask, null, null, null, null, null);
        }

        var sawOpen = false;
        var sawUnknown = false;
        int? firstFail = null;
        int? lastMask = null;
        var lastDir = VesselWords.AllMask;

        for (var t = wc.Window.First; t <= wc.Window.Last; t++)
        {
            var sample = trace.Rows[t][col];
            if (sample.Open) { sawOpen = true; firstFail ??= t; continue; }
            var mask = sample.Value.Value;
            if (mask == 0 || mask == VesselWords.AllMask) { sawUnknown = true; firstFail ??= t; continue; }
            if (VesselWords.Holds(mask, wc.WantMask, wc.Certain))
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, AtMask, null, mask, null, null, null);

            if (wc.Certain && (mask & wc.WantMask) != 0)
            {
                sawUnknown = true;
                firstFail ??= t;
                continue;
            }
            firstFail ??= t;
            lastMask = mask;
            lastDir = DirectionToward(mask, wc.WantMask);
        }

        if (sawOpen)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, firstFail, null, null, null, null);
        if (sawUnknown)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, firstFail, null, null, null, null);
        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unmet, lastDir, firstFail, lastMask, null, null, null);
    }

    private static VesselGoalTermDiff EvaluateFlow(
        int caseIdx,
        int clauseIdx,
        VesselFlowTerm ft,
        IReadOnlyList<VesselMachine> caseMachines,
        int ticks,
        VesselPressureTrace pressure)
    {
        if (ft.Window.First < 0 || ft.Window.Last < ft.Window.First || ft.Window.Last > ticks)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);
        if (ft.MinAccepted < 0 || (ft.MaxAccepted is int mx && mx < ft.MinAccepted))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);
        if (ft.Machine < 0 || ft.Machine >= caseMachines.Count)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        if (ft.Kind is int ftk && (ftk < 0 || ftk >= caseMachines[ft.Machine].KindCount))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);

        foreach (var om in ft.CounterpartOwners)
        {
            if (om < 0 || om >= caseMachines.Count)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        }
        foreach (var pm in ft.PipeOwners)
        {
            if (pm < 0 || pm >= caseMachines.Count)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        }

        var isInto = ft.Direction == VesselWords.Bit(VesselWords.After);
        var isOut = ft.Direction == VesselWords.Bit(VesselWords.Before);
        if (!isInto && !isOut)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);

        // Resolve target cell + local kind per tick from pressure snapshots (supporting mid-run plug/replug & CollapseToBulk refusal).
        var resolvedByTick = new Dictionary<int, (int Om, int Oc, int? OwnerKind)>();
        if (ft.Cell is int ci)
        {
            for (var t = ft.Window.First; t <= ft.Window.Last; t++)
            {
                if (t >= pressure.Snapshots.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                var snap = pressure.Snapshots[t];
                var topo = snap.Topology[ft.Machine];
                if (ci < 0 || ci >= topo.Cap.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, t, null, null, null, null);
                if (topo.Proxy.TryGetValue(ci, out var ep))
                {
                    if (ep.Formal)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, t, null, null, null, null);
                    if (!topo.ResolvedProxyOwners.TryGetValue(ci, out var pair) || pair is null)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, t, null, null, null, null);
                    var (om, oc) = pair.Value;
                    var peerK = snap.Topology[om].KindCount;
                    int[]? explicitMap = topo.ProxyKindMaps.TryGetValue(ci, out var kmap) ? kmap : null;
                    if (!VesselStitch.TryClassifyKindMap(topo.KindCount, peerK, explicitMap, out var seamKind, out var rmap))
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, t, null, null, null, null);
                    int? ownerKind = null;
                    if (ft.Kind is int tk)
                    {
                        if (seamKind == VesselSeamKind.CollapseToBulk)
                            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                        if (tk < 0 || tk >= rmap.Length || rmap[tk] < 0 || rmap[tk] >= peerK)
                            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, t, null, null, null, null);
                        ownerKind = rmap[tk];
                    }
                    resolvedByTick[t] = (om, oc, ownerKind);
                }
                else
                {
                    resolvedByTick[t] = (ft.Machine, ci, ft.Kind);
                }
            }
        }

        var total = 0;
        int? firstExceedTick = null;
        if (ft.Kind is not null)
        {
            foreach (var tr in pressure.TypedTransfers)
            {
                if (tr.Tick < ft.Window.First || tr.Tick > ft.Window.Last)
                    continue;
                if (tr.SrcOwnerMachine == tr.DstOwnerMachine && tr.SrcOwnerCell == tr.DstOwnerCell)
                    continue;

                var targetM = ft.Machine;
                int? targetC = null;
                var wantKind = ft.Kind.Value;
                if (ft.Cell is not null)
                {
                    var r = resolvedByTick[tr.Tick];
                    targetM = r.Om;
                    targetC = r.Oc;
                    wantKind = r.OwnerKind!.Value;
                }

                int counterpartOwner;
                if (isInto)
                {
                    if (tr.DstOwnerMachine != targetM || (targetC is int tc && tr.DstOwnerCell != tc) || tr.DstLocalKind != wantKind)
                        continue;
                    counterpartOwner = tr.SrcOwnerMachine;
                }
                else
                {
                    if (tr.SrcOwnerMachine != targetM || (targetC is int tc && tr.SrcOwnerCell != tc) || tr.SrcLocalKind != wantKind)
                        continue;
                    counterpartOwner = tr.DstOwnerMachine;
                }

                if (ft.CounterpartOwners.Count > 0 && !ContainsInt(ft.CounterpartOwners, counterpartOwner))
                    continue;
                if (ft.PipeOwners.Count > 0 && !ContainsInt(ft.PipeOwners, tr.PipeMachine))
                    continue;

                checked { total += tr.Amount; }
                if (ft.MaxAccepted is int maxA && total > maxA && firstExceedTick is null)
                    firstExceedTick = tr.Tick;
            }
        }
        else
        {
            foreach (var tr in pressure.Transfers)
            {
                if (tr.Tick < ft.Window.First || tr.Tick > ft.Window.Last)
                    continue;
                if (tr.SrcOwnerMachine == tr.DstOwnerMachine && tr.SrcOwnerCell == tr.DstOwnerCell)
                    continue;

                var targetM = ft.Machine;
                int? targetC = null;
                if (ft.Cell is not null)
                {
                    var r = resolvedByTick[tr.Tick];
                    targetM = r.Om;
                    targetC = r.Oc;
                }

                int counterpartOwner;
                if (isInto)
                {
                    if (tr.DstOwnerMachine != targetM || (targetC is int tc && tr.DstOwnerCell != tc))
                        continue;
                    counterpartOwner = tr.SrcOwnerMachine;
                }
                else
                {
                    if (tr.SrcOwnerMachine != targetM || (targetC is int tc && tr.SrcOwnerCell != tc))
                        continue;
                    counterpartOwner = tr.DstOwnerMachine;
                }

                if (ft.CounterpartOwners.Count > 0 && !ContainsInt(ft.CounterpartOwners, counterpartOwner))
                    continue;
                if (ft.PipeOwners.Count > 0 && !ContainsInt(ft.PipeOwners, tr.PipeMachine))
                    continue;

                checked { total += tr.Amount; }
                if (ft.MaxAccepted is int maxA && total > maxA && firstExceedTick is null)
                    firstExceedTick = tr.Tick;
            }
        }

        if (total < ft.MinAccepted)
        {
            return new VesselGoalTermDiff(
                caseIdx, clauseIdx, VesselTermStatus.Unmet,
                VesselWords.Bit(VesselWords.After), ft.Window.Last, total, null, null, null);
        }
        if (ft.MaxAccepted is int max && total > max)
        {
            return new VesselGoalTermDiff(
                caseIdx, clauseIdx, VesselTermStatus.Unmet,
                VesselWords.Bit(VesselWords.Before), firstExceedTick ?? ft.Window.Last, total, null, null, null);
        }
        // An open formal proxy skip cannot certify a clean upper-bound absence claim (e.g. MaxAccepted == 0).
        if (ft.MaxAccepted is not null && pressure.OpenSlotSkipCount > 0)
        {
            return new VesselGoalTermDiff(
                caseIdx, clauseIdx, VesselTermStatus.Open,
                VesselWords.AllMask, 0, total, null, null, null);
        }
        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, AtMask, null, total, null, null, null);
    }

    private static VesselGoalTermDiff EvaluateParcelAt(
        int caseIdx,
        int clauseIdx,
        VesselParcelAtClause pa,
        IReadOnlyList<VesselMachine> caseMachines,
        int ticks,
        VesselPressureTrace pressure,
        HashSet<int> knownSeedIds)
    {
        if (pa.Machine < 0 || pa.Machine >= caseMachines.Count
            || pa.Window.First < 0 || pa.Window.Last < pa.Window.First || pa.Window.Last > ticks)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        if (pa.ParcelId <= 0 || !knownSeedIds.Contains(pa.ParcelId))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        if (!pa.Present && pressure.OpenSlotSkipCount > 0)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);

        var erasedBefore = pressure.UnitTransfers.Any(u => u.SrcParcelId == pa.ParcelId && u.IdErased && u.Tick <= pa.Window.Last);
        var anyMet = false;
        var anyUnmet = false;
        var sawOpen = false;
        var sawUnobserved = false;
        int? firstUnresolvedTick = null;
        int? firstFail = null;
        int? lastDepth = null;

        for (var t = pa.Window.First; t <= pa.Window.Last; t++)
        {
            if (t >= pressure.Snapshots.Count)
            {
                if (pa.Quantifier == VesselWindowQuantifier.All)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                sawUnobserved = true;
                firstUnresolvedTick ??= t;
                continue;
            }

            var snap = pressure.Snapshots[t];
            var topo = snap.Topology[pa.Machine];
            if (pa.Cell < 0 || pa.Cell >= topo.Cap.Count)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, t, null, null, null, null);

            var ownerM = pa.Machine;
            var ownerC = pa.Cell;
            if (topo.Proxy.TryGetValue(pa.Cell, out var ep))
            {
                if (ep.Formal)
                {
                    if (pa.Quantifier == VesselWindowQuantifier.All)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, t, null, null, null, null);
                    sawOpen = true;
                    firstUnresolvedTick ??= t;
                    continue;
                }
                if (!topo.ResolvedProxyOwners.TryGetValue(pa.Cell, out var pair) || pair is null)
                {
                    if (pa.Quantifier == VesselWindowQuantifier.All)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                    sawUnobserved = true;
                    firstUnresolvedTick ??= t;
                    continue;
                }
                (ownerM, ownerC) = pair.Value;
            }

            if (snap.Topology[ownerM].Cap[ownerC] is null)
            {
                if (pa.Quantifier == VesselWindowQuantifier.All)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                sawUnobserved = true;
                firstUnresolvedTick ??= t;
                continue;
            }

            var disc = snap.Topology[ownerM].Disciplines[ownerC];
            var parcels = snap.States[ownerM].Parcels;
            var list = parcels is not null && ownerC < parcels.Length ? parcels[ownerC] : [];
            var idx = -1;
            for (var i = 0; i < list.Count; i++)
                if (list[i].Id == pa.ParcelId) { idx = i; break; }

            var foundHere = disc != VesselCellDiscipline.Bag && idx >= 0;
            int? depth = foundHere ? (disc == VesselCellDiscipline.Fifo ? idx : list.Count - 1 - idx) : null;
            lastDepth = depth;

            var matches = pa.Present
                ? foundHere && (pa.DepthFromHead is null || depth == pa.DepthFromHead.Value)
                : !foundHere;

            if (matches) anyMet = true;
            else
            {
                anyUnmet = true;
                firstFail ??= t;
            }
        }

        if (pa.Quantifier == VesselWindowQuantifier.Exists && !anyMet)
        {
            if (sawOpen)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, firstUnresolvedTick, null, null, null, null);
            if (sawUnobserved)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, firstUnresolvedTick, null, null, null, null);
        }

        var satisfied = pa.Quantifier == VesselWindowQuantifier.All ? !anyUnmet : anyMet;
        return new VesselGoalTermDiff(
            caseIdx, clauseIdx,
            satisfied ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            satisfied ? AtMask : (pa.Present ? VesselWords.Bit(VesselWords.After) : VesselWords.Bit(VesselWords.Before)),
            satisfied ? null : firstFail,
            lastDepth, null, null, null)
        {
            IdentityErased = !satisfied && pa.Present && erasedBefore
        };
    }

    private static VesselGoalTermDiff EvaluateParcelDelivered(
        int caseIdx,
        int clauseIdx,
        VesselParcelDeliveredClause pd,
        IReadOnlyList<VesselMachine> caseMachines,
        int ticks,
        VesselPressureTrace pressure,
        HashSet<int> knownSeedIds)
    {
        var bitAfter = VesselWords.Bit(VesselWords.After);
        var bitBefore = VesselWords.Bit(VesselWords.Before);
        if (pd.Machine < 0 || pd.Machine >= caseMachines.Count
            || pd.Window.First < 1 || pd.Window.Last < pd.Window.First || pd.Window.Last > ticks
            || (pd.Direction != bitAfter && pd.Direction != bitBefore))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        if (pd.ParcelId <= 0 || !knownSeedIds.Contains(pd.ParcelId))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        if (pd.CounterpartOwners.Any(c => c < 0 || c >= caseMachines.Count)
            || pd.PipeOwners.Any(p => p < 0 || p >= caseMachines.Count))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);

        var resolvedTargetOwners = new Dictionary<int, (int Om, int Oc)>();
        if (pd.Cell is int targetCell)
        {
            for (var t = pd.Window.First; t <= pd.Window.Last; t++)
            {
                if (t >= pressure.Snapshots.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                var topo = pressure.Snapshots[t].Topology[pd.Machine];
                if (targetCell < 0 || targetCell >= topo.Cap.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, t, null, null, null, null);
                if (topo.Proxy.TryGetValue(targetCell, out var ep))
                {
                    if (ep.Formal)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, t, null, null, null, null);
                    if (!topo.ResolvedProxyOwners.TryGetValue(targetCell, out var pair) || pair is null)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                    resolvedTargetOwners[t] = pair.Value;
                }
                else
                {
                    resolvedTargetOwners[t] = (pd.Machine, targetCell);
                }
            }
        }

        if (!pd.Expected && pressure.OpenSlotSkipCount > 0)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);

        var isInto = pd.Direction == bitAfter;
        var matchedCount = 0;
        var sawErasedAttempt = false;
        int? firstTick = null;

        foreach (var u in pressure.UnitTransfers)
        {
            if (u.Tick < pd.Window.First || u.Tick > pd.Window.Last) continue;
            if (pd.Cell is not null)
            {
                var (wantM, wantC) = resolvedTargetOwners[u.Tick];
                var obsM = isInto ? u.DstOwnerMachine : u.SrcOwnerMachine;
                var obsC = isInto ? u.DstOwnerCell : u.SrcOwnerCell;
                if (obsM != wantM || obsC != wantC) continue;
            }
            else
            {
                if (caseMachines.Count >= 2 && u.SrcOwnerMachine == u.DstOwnerMachine) continue;
                var matchM = isInto ? u.DstOwnerMachine == pd.Machine : u.SrcOwnerMachine == pd.Machine;
                if (!matchM) continue;
            }
            if (pd.CounterpartOwners.Count > 0 && !ContainsInt(pd.CounterpartOwners, isInto ? u.SrcOwnerMachine : u.DstOwnerMachine)) continue;
            if (pd.PipeOwners.Count > 0 && !ContainsInt(pd.PipeOwners, u.PipeMachine)) continue;
            if (u.SrcParcelId != pd.ParcelId) continue;

            // For avoidance (Expected == false), count ANY physical crossing of SrcParcelId (ignoring RequireRetained)
            // so dumping a protected parcel into an erasing Bag/'*' NEVER certifies Met!
            if (pd.Expected && pd.RequireRetained && (u.IdErased || u.DstParcelId != pd.ParcelId))
            {
                sawErasedAttempt = true;
                continue;
            }
            matchedCount++;
            firstTick ??= u.Tick;
        }

        var erasedAnywhere = sawErasedAttempt || pressure.UnitTransfers.Any(u => u.SrcParcelId == pd.ParcelId && u.IdErased && u.Tick <= pd.Window.Last);
        var satisfied = pd.Expected ? matchedCount >= 1 : matchedCount == 0;
        return new VesselGoalTermDiff(
            caseIdx, clauseIdx,
            satisfied ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            satisfied ? AtMask : (pd.Expected ? bitAfter : bitBefore),
            satisfied ? null : (pd.Expected ? pd.Window.Last : firstTick),
            matchedCount, null, null, null)
        {
            IdentityErased = !satisfied && pd.Expected && erasedAnywhere
        };
    }

    private static VesselGoalTermDiff EvaluateOrder(
        int caseIdx,
        int clauseIdx,
        VesselOrderClause oc,
        IReadOnlyList<VesselMachine> caseMachines,
        int ticks,
        VesselPressureTrace pressure,
        HashSet<int> knownSeedIds)
    {
        var bitAfter = VesselWords.Bit(VesselWords.After);
        var bitBefore = VesselWords.Bit(VesselWords.Before);
        if (oc.Machine < 0 || oc.Machine >= caseMachines.Count
            || oc.Window.First < 1 || oc.Window.Last < oc.Window.First || oc.Window.Last > ticks
            || (oc.Direction != bitAfter && oc.Direction != bitBefore))
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
        foreach (var eid in oc.ExpectedParcelIds)
            if (eid < 0 || (eid > 0 && !knownSeedIds.Contains(eid)))
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);

        var resolvedTargetOwners = new Dictionary<int, (int Om, int Oc)>();
        if (oc.Cell is int targetCell)
        {
            for (var t = oc.Window.First; t <= oc.Window.Last; t++)
            {
                if (t >= pressure.Snapshots.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                var topo = pressure.Snapshots[t].Topology[oc.Machine];
                if (targetCell < 0 || targetCell >= topo.Cap.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, t, null, null, null, null);
                if (topo.Proxy.TryGetValue(targetCell, out var ep))
                {
                    if (ep.Formal)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, t, null, null, null, null);
                    if (!topo.ResolvedProxyOwners.TryGetValue(targetCell, out var pair) || pair is null)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, t, null, null, null, null);
                    resolvedTargetOwners[t] = pair.Value;
                }
                else
                {
                    resolvedTargetOwners[t] = (oc.Machine, targetCell);
                }
            }
        }

        if (pressure.OpenSlotSkipCount > 0)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, null, null, null, null, null);

        var isInto = oc.Direction == bitAfter;
        var matched = pressure.UnitTransfers
            .Where(u =>
            {
                if (u.Tick < oc.Window.First || u.Tick > oc.Window.Last) return false;
                if (oc.Cell is not null)
                {
                    var (wantM, wantC) = resolvedTargetOwners[u.Tick];
                    return (isInto ? u.DstOwnerMachine : u.SrcOwnerMachine) == wantM
                        && (isInto ? u.DstOwnerCell : u.SrcOwnerCell) == wantC;
                }
                if (caseMachines.Count >= 2 && u.SrcOwnerMachine == u.DstOwnerMachine) return false;
                return (isInto ? u.DstOwnerMachine : u.SrcOwnerMachine) == oc.Machine;
            })
            .ToList();

        // Refuse ambiguous multi-cell same-tick ordering when Cell == null (both ExactSequence and subsequence).
        if (oc.Cell is null)
        {
            if (oc.ExactSequence)
            {
                foreach (var grp in matched.GroupBy(u => u.Tick))
                {
                    var distinctCells = grp.Select(u => isInto ? u.DstOwnerCell : u.SrcOwnerCell).Distinct().Count();
                    if (distinctCells >= 2)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, grp.Key, matched.Count, null, null, null);
                }
            }
            else
            {
                var expectedSet = new HashSet<int>(oc.ExpectedParcelIds);
                foreach (var grp in matched.GroupBy(u => u.Tick))
                {
                    var expHits = grp.Where(u => expectedSet.Contains(isInto ? u.DstParcelId : u.SrcParcelId)).ToList();
                    if (expHits.Count >= 2 && expHits.Select(u => isInto ? u.DstOwnerCell : u.SrcOwnerCell).Distinct().Count() >= 2)
                        return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, VesselWords.AllMask, grp.Key, matched.Count, null, null, null);
                }
            }
        }

        var observed = matched
            .OrderBy(u => u.Tick)
            .ThenBy(u => isInto ? u.ArrivalOrdinal : u.ExitOrdinal)
            .Select(u => isInto ? u.DstParcelId : u.SrcParcelId)
            .ToList();

        bool ok;
        if (oc.ExactSequence)
        {
            ok = observed.SequenceEqual(oc.ExpectedParcelIds);
        }
        else
        {
            var pos = 0;
            foreach (var id in observed)
            {
                if (pos < oc.ExpectedParcelIds.Count && id == oc.ExpectedParcelIds[pos])
                    pos++;
            }
            ok = pos == oc.ExpectedParcelIds.Count;
        }

        return new VesselGoalTermDiff(
            caseIdx, clauseIdx,
            ok ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            ok ? AtMask : bitAfter,
            ok ? null : oc.Window.Last,
            observed.Count, null, null, null);
    }

    private static bool ContainsInt(IReadOnlyList<int> list, int value)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] == value)
                return true;
        }
        return false;
    }

    private static int DirectionToward(int currentMask, int wantMask)
    {
        var cMin = int.MaxValue;
        var cMax = int.MinValue;
        var wMin = int.MaxValue;
        var wMax = int.MinValue;
        for (var i = 0; i < VesselWords.Order.Length; i++)
        {
            var bit = VesselWords.Bit(VesselWords.Order[i]);
            if ((currentMask & bit) != 0)
            {
                if (i < cMin) cMin = i;
                if (i > cMax) cMax = i;
            }
            if ((wantMask & bit) != 0)
            {
                if (i < wMin) wMin = i;
                if (i > wMax) wMax = i;
            }
        }
        if (wMin > cMax) return VesselWords.Bit(VesselWords.After);
        if (wMax < cMin) return VesselWords.Bit(VesselWords.Before);
        return VesselWords.AllMask;
    }
}

/// <summary>Kind of one step of a start-to-end event path.</summary>
public enum VesselEventStepKind
{
    /// <summary>A path edit (an actuation the plan chose) applied before the tick.</summary>
    Action,
    /// <summary>A tracked carrier crossed a pipe, taking its holds with it.</summary>
    Carried,
    /// <summary>A tracked non-carrier individual crossed a pipe.</summary>
    Moved,
    /// <summary>A local recipe fired (<c>A</c> = recipe, <c>B</c> = batches).</summary>
    Transformed,
    /// <summary>A local recipe was held (<c>A</c> = recipe, <c>B</c> = <see cref="VesselRecipePressureKind"/>).</summary>
    RecipeHeld,
    /// <summary>A socket view closed (<c>A</c> = socket, <c>B</c> = gate index).</summary>
    Occluded,
    /// <summary>A carrier waited at a containment guard (<c>A</c> = parcel, <c>B</c> = <see cref="VesselIdPressureKind"/>).</summary>
    CarrierHeld,
    /// <summary>A non-parcel bulk transfer crossed a pipe (<c>A</c> = pipe, <c>B</c> = amount).</summary>
    Transferred,
    /// <summary>A previously occluded socket view re-opened (<c>A</c> = socket, <c>B</c> = 0).</summary>
    ViewRestored
}

/// <summary>One witnessed step: kind, tick, machine and two integer loci whose meaning the kind fixes.</summary>
public readonly record struct VesselEventStep(int Tick, VesselEventStepKind Kind, int Machine, int A, int B);

/// <summary>A start-to-end event path: the ordered, integer-only story of one certified replay (case 0 of its goal).
/// Pure projection of the certificate's recorded trace: it never runs anything and never infers from text.</summary>
public sealed record VesselEventPath(VesselGoalVerdict Verdict, IReadOnlyList<VesselEventStep> Steps)
{
    public static VesselEventPath FromCertificate(VesselPathCertificate cert, int caseIndex = 0)
    {
        var steps = new List<VesselEventStep>();
        for (var i = 0; i < cert.Path.Steps.Count; i++)
            steps.Add(new VesselEventStep(cert.Path.Steps[i].AtTick, VesselEventStepKind.Action, cert.Path.Steps[i].MachineIndex, i, 0));
        if (caseIndex < cert.Pressures.Count && cert.Pressures[caseIndex] is { } tr)
        {
            var carriers = new HashSet<int>();
            foreach (var snap in tr.Snapshots)
                foreach (var topo in snap.Topology)
                    foreach (var id in topo.Holds.Values)
                        carriers.Add(id);
            var trackedTransfers = new HashSet<(int Tick, int Machine, int Pipe)>();
            foreach (var u in tr.UnitTransfers)
            {
                if (u.SrcParcelId > 0)
                {
                    trackedTransfers.Add((u.Tick, u.PipeMachine, u.Pipe));
                    steps.Add(new VesselEventStep(u.Tick, carriers.Contains(u.SrcParcelId) ? VesselEventStepKind.Carried : VesselEventStepKind.Moved,
                        u.DstOwnerMachine, u.SrcParcelId, u.DstOwnerCell));
                }
            }
            foreach (var x in tr.Transfers)
            {
                if (x.Amount > 0 && !trackedTransfers.Contains((x.Tick, x.PipeMachine, x.Pipe)))
                    steps.Add(new VesselEventStep(x.Tick, VesselEventStepKind.Transferred, x.PipeMachine, x.Pipe, x.Amount));
            }
            foreach (var f in tr.RecipeFirings)
                steps.Add(new VesselEventStep(f.Tick, VesselEventStepKind.Transformed, f.Machine, f.Recipe, f.Batches));
            foreach (var d in tr.RecipeDetails)
                if (d.Kind is not (VesselRecipePressureKind.SpareInactive or VesselRecipePressureKind.GateClosed))
                    steps.Add(new VesselEventStep(d.Tick, VesselEventStepKind.RecipeHeld, d.Machine, d.Recipe, (int)d.Kind));
            var viewByTick = tr.ViewDetails.GroupBy(v => v.Tick).ToDictionary(g => g.Key, g => g.ToList());
            var lastSnapTick = tr.Snapshots.Count - 1;
            var lastDetailTick = tr.ViewDetails.Count > 0 ? tr.ViewDetails.Max(v => v.Tick) : -1;
            var maxViewTick = lastSnapTick > lastDetailTick ? lastSnapTick : lastDetailTick;
            var prevOccluded = new HashSet<(int Machine, int Socket)>();
            for (var t = 0; t <= maxViewTick; t++)
            {
                var now = new HashSet<(int Machine, int Socket)>();
                if (viewByTick.TryGetValue(t, out var vdList))
                {
                    foreach (var v in vdList)
                    {
                        var key = (v.ObserverMachine, v.Socket);
                        if (now.Add(key) && !prevOccluded.Contains(key))
                            steps.Add(new VesselEventStep(t, VesselEventStepKind.Occluded, v.ObserverMachine, v.Socket, v.GateIndex));
                    }
                }
                foreach (var old in prevOccluded)
                {
                    if (!now.Contains(old))
                        steps.Add(new VesselEventStep(t, VesselEventStepKind.ViewRestored, old.Machine, old.Socket, 0));
                }
                prevOccluded = now;
            }
            foreach (var d in tr.IdentityDetails)
                if (d.Kind is VesselIdPressureKind.HoldInMotion or VesselIdPressureKind.ContainmentDepth or VesselIdPressureKind.CarrierErasureHeld
                    && d.BlockingParcelId is int pid)
                    steps.Add(new VesselEventStep(d.Tick, VesselEventStepKind.CarrierHeld, d.Machine, pid, (int)d.Kind));
        }
        var ordered = steps
            .OrderBy(s => s.Tick)
            .ThenBy(s => s.Kind == VesselEventStepKind.Action ? 0 : 1)
            .ThenBy(s => (int)s.Kind)
            .ThenBy(s => s.Machine)
            .ThenBy(s => s.A)
            .ThenBy(s => s.B)
            .ToList();
        return new VesselEventPath(cert.Verdict, ordered);
    }

    /// <summary>True iff the path contains a step of each given kind, in the given order (strictly later ticks or same tick
    /// later in canonical order).</summary>
    public bool HasSequence(params VesselEventStepKind[] kinds)
    {
        var i = 0;
        foreach (var s in Steps)
            if (i < kinds.Length && s.Kind == kinds[i])
                i++;
        return i == kinds.Length;
    }
}
