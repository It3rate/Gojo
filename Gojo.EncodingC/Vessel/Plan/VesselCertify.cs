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
        var tokens = edit.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return true;
        var verb = tokens[0];
        if (verb is "fill" or "cap" or "mark" or "res" or "goal" or "want" or "invert" or "negate")
            return true;
        // Adding a pre-filled cell (cell <cap> <init> with init > 0) would fabricate stock by fiat!
        if (verb == "cell" && tokens.Length == 3 && int.TryParse(tokens[2], out var init) && init > 0)
            return true;
        return false;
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
        var safeTicks = goal.Ticks >= 0 ? goal.Ticks : 0;
        var baseRev = VesselProject.WorldRevisionOf(machines, safeTicks, []);
        var beforeText = VesselText.Write(machines, safeTicks);
        var beforeStates = machines.Select(m => m.State).ToArray();
        var beforeAsmText = assembly is not null ? VesselText.Write(assembly.Machines, safeTicks) : null;
        var recordings = 0;
        var meterExhausted = false;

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
        var curAsm = rootAsm;
        for (var i = 0; i < path.Steps.Count; i++)
        {
            var st = path.Steps[i];
            if (st.AtTick != 0)
                continue;
            var editRes = VesselAssemble.TryEdit(curAsm, st.MachineIndex, st.Edit);
            if (editRes.Assembly is null || editRes.Refusals.Count > 0)
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
            curAsm = editRes.Assembly;
        }
        var postZeroAsm = curAsm;

        // Also seam-guard every @t > 0 path edit against the post-@0 assembly so timed edits cannot bypass TryEdit!
        var timedGuardAsm = postZeroAsm;
        for (var i = 0; i < path.Steps.Count; i++)
        {
            var st = path.Steps[i];
            if (st.AtTick <= 0)
                continue;
            var editRes = VesselAssemble.TryEdit(timedGuardAsm, st.MachineIndex, st.Edit);
            if (editRes.Assembly is null || editRes.Refusals.Count > 0)
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
            timedGuardAsm = editRes.Assembly;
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
        var anyHardRefusal = false;
        int? firstRefusedStep = null;
        var topRefusal = VesselTraceRefusalKind.None;

        for (var ci = 0; ci < goal.Cases.Count; ci++)
        {
            var gc = goal.Cases[ci];

            // 1. Reject timed path actions on inert machines OR undoing a probe-cut pipe on a counterfactual case.
            var inertSet = new HashSet<int>(gc.InertMachines);
            var probeCutPipes = CollectProbeCutPipes(gc.Probe);
            int? illegalTimedStep = null;
            for (var si = 0; si < path.Steps.Count; si++)
            {
                var st = path.Steps[si];
                if (st.AtTick <= 0)
                    continue;
                if (inertSet.Contains(st.MachineIndex) || UndoesProbeCut(st, probeCutPipes))
                {
                    illegalTimedStep = si;
                    break;
                }
            }

            if (illegalTimedStep is int badStep)
            {
                anyHardRefusal = true;
                firstRefusedStep ??= badStep;
                if (topRefusal == VesselTraceRefusalKind.None)
                    topRefusal = VesselTraceRefusalKind.EditRefused;
                pressures.Add(null);
                caseTraces.Add(null);
                caseRevs.Add(0);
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
                if (!VesselEdits.TryApply(caseMachines[pe.MachineIndex], pe.Edit, out _))
                {
                    probeZeroFailed = true;
                    break;
                }
            }
            if (probeZeroFailed)
            {
                anyHardRefusal = true;
                if (topRefusal == VesselTraceRefusalKind.None)
                    topRefusal = VesselTraceRefusalKind.EditRefused;
                pressures.Add(null);
                caseTraces.Add(null);
                caseRevs.Add(0);
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselGoalTermDiff(ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, 0, null, null, null, null));
                continue;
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
                    anyHardRefusal = true;
                    if (topRefusal == VesselTraceRefusalKind.None)
                        topRefusal = focusTrace.RefusalKind;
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
                anyHardRefusal = true;
                if (topRefusal == VesselTraceRefusalKind.None)
                    topRefusal = pressure.Refusal;
                if (firstRefusedStep is null && pressure.RefusedEditIndex is int ei && ei >= 0 && ei < taggedCaseEdits.Count)
                {
                    var te = taggedCaseEdits[ei];
                    if (te.IsPath)
                        firstRefusedStep = te.OriginalIndex;
                }
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                {
                    allTerms.Add(new VesselGoalTermDiff(
                        ci, ki, VesselTermStatus.Refused, VesselWords.AllMask, pressure.RefusedTick, null, null, null, null));
                }
                continue;
            }

            if (pressure.WorldRefusalCount > 0 || trace.WorldRefusals.Count > 0)
            {
                anyHardRefusal = true;
                if (topRefusal == VesselTraceRefusalKind.None)
                    topRefusal = VesselTraceRefusalKind.StitchRefused;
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
                    trace, pressure, laneIndex, caseAsmForPassivity, timedPathTagged, TryReserve);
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

    private static HashSet<(int Machine, int Pipe)> CollectProbeCutPipes(IReadOnlyList<VesselTimedEdit> probe)
    {
        var cuts = new HashSet<(int, int)>();
        foreach (var pe in probe)
        {
            var tokens = pe.Edit.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 2 && tokens[0] == "cut" && int.TryParse(tokens[1], out var p))
                cuts.Add((pe.MachineIndex, p));
        }
        return cuts;
    }

    private static bool UndoesProbeCut(VesselTimedEdit step, HashSet<(int Machine, int Pipe)> probeCuts)
    {
        if (probeCuts.Count == 0)
            return false;
        var tokens = step.Edit.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 2 && tokens[0] == "recruit" && int.TryParse(tokens[1], out var p))
            return probeCuts.Contains((step.MachineIndex, p));
        return false;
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

        var targetM = ft.Machine;
        int? targetC = ft.Cell;
        if (targetC is int ci)
        {
            var m = caseMachines[targetM];
            if (ci < 0 || ci >= m.Cap.Count)
                return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, VesselWords.AllMask, null, null, null, null, null);
            if (m.Proxy.TryGetValue(ci, out var ep))
            {
                if (ep.Formal)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, VesselWords.AllMask, null, null, null, null, null);
                if (ep.Peer < 0 || ep.Peer >= caseMachines.Count)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);
                var peer = caseMachines[ep.Peer];
                if (ep.Lane < 0 || ep.Lane >= peer.Port.Count || peer.Port[ep.Lane].Kind != VesselRefKind.Cell)
                    return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);
                targetM = ep.Peer;
                targetC = peer.Port[ep.Lane].Index;
            }
        }

        var isInto = ft.Direction == VesselWords.Bit(VesselWords.After);
        var isOut = ft.Direction == VesselWords.Bit(VesselWords.Before);
        if (!isInto && !isOut)
            return new VesselGoalTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, VesselWords.AllMask, null, null, null, null, null);

        var total = 0;
        int? firstExceedTick = null;
        foreach (var tr in pressure.Transfers)
        {
            if (tr.Tick < ft.Window.First || tr.Tick > ft.Window.Last)
                continue;
            if (tr.SrcOwnerMachine == tr.DstOwnerMachine && tr.SrcOwnerCell == tr.DstOwnerCell)
                continue;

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
