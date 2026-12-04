using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Base record for incubated W-typed goal clauses.
/// Intentionally distinct from <see cref="VesselGoalClause"/> (Vote 6B) so typed clauses
/// can never enter closed M1/M2 switches.</summary>
public abstract record VesselTypedClause;

/// <summary>Integer count constraint on a typed cell lane (<c>Kind = null</c> for total, <c>Kind = k</c> for owner-local kind k).</summary>
public sealed record VesselTypedCountClause(
    VesselTypedLaneRef Lane,
    VesselTickWindow Window,
    int? Min = null,
    int? Max = null,
    VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All) : VesselTypedClause;

/// <summary>Origin, agency, and kind constraint over accepted typed crossings.
/// <paramref name="Kind"/> is interpreted in <paramref name="Machine"/>'s owner-local coordinate
/// (destination kind when <paramref name="Direction"/> is <c>Bit(After)</c>, source kind when <c>Bit(Before)</c>;
/// null matches aggregate across all kinds).</summary>
public sealed record VesselTypedFlowTerm(
    int Machine,
    int? Cell,
    int? Kind,
    int Direction,
    IReadOnlyList<int> CounterpartOwners,
    IReadOnlyList<int> PipeOwners,
    VesselTickWindow Window,
    int MinAccepted = 1,
    int? MaxAccepted = null) : VesselTypedClause;

/// <summary>4-state ODV word mask constraint on any landmark, goal, or socket lane.</summary>
public sealed record VesselTypedWordClause(
    VesselLaneRef Lane,
    VesselTickWindow Window,
    int WantMask,
    bool Certain = true,
    VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All) : VesselTypedClause;

/// <summary>One baseline or counterfactual case of a typed goal.</summary>
public sealed record VesselTypedGoalCase(
    IReadOnlyList<VesselTimedEdit> Probe,
    IReadOnlyList<int> InertMachines,
    IReadOnlyList<VesselTypedClause> Clauses);

/// <summary>Multi-case typed physical goal specification without English strings or domain enums.</summary>
public sealed record VesselTypedGoal(
    int Ticks,
    IReadOnlyList<VesselTypedGoalCase> Cases);

/// <summary>Per-clause typed evaluation result.</summary>
public sealed record VesselTypedTermDiff(
    int CaseIndex,
    int ClauseIndex,
    VesselTermStatus Status,
    int GapDirection,
    int? FirstFailTick,
    int? ObservedAmount);

/// <summary>Scoped certificate issued by <see cref="VesselTypedCertify.Path"/> for one candidate path.</summary>
public sealed record VesselTypedPathCertificate(
    VesselGoalVerdict Verdict,
    VesselPath Path,
    IReadOnlyList<VesselTypedTermDiff> Terms,
    IReadOnlyList<VesselTypedPressureTrace?> Pressures,
    int? RefusedStep,
    VesselTraceRefusalKind Refusal,
    bool CallerUntouched,
    int Recordings,
    bool MeterExhausted,
    int MetCount,
    int UnmetCount,
    int UnresolvedCount);

/// <summary>Single-path metered certifier for incubated W-typed worlds.
/// Enforces Fiat prohibition, reserves ticks via <see cref="IVesselReplayMeter"/> BEFORE recording,
/// never mutates caller machines, and never treats omitted/refused reads as zero.</summary>
public static class VesselTypedCertify
{
    public const int MaxGoalTicks = 24;
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);
    private static readonly int BitBefore = VesselWords.Bit(VesselWords.Before);

    public static bool IsFiatAction(string edit)
    {
        var tokens = (edit ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return true;
        var verb = tokens[0];
        if (verb is "fill" or "cap" or "mark" or "res" or "goal" or "want" or "invert" or "negate")
            return true;
        if (verb == "cell" && tokens.Length == 3)
        {
            // Any cell edit with non-zero stock (scalar or vector) fabricates stock by fiat!
            foreach (var part in tokens[2].Split(','))
            {
                if (!int.TryParse(part, out var v) || v != 0)
                    return true;
            }
        }
        return false;
    }

    public static VesselTypedPathCertificate Path(
        IReadOnlyList<VesselTypedMachine> machines,
        VesselPath path,
        VesselTypedGoal goal,
        IVesselReplayMeter? meter = null)
    {
        var safeTicks = goal.Ticks >= 0 ? goal.Ticks : 0;
        var beforeText = VesselTypedText.Write(machines, safeTicks);
        var beforeStates = machines.Select(m => m.State).ToArray();
        var recordings = 0;
        var meterExhausted = false;

        bool TryReserve(int count)
        {
            var ticksToReserve = safeTicks > 0 ? safeTicks : 1;
            if (meter is not null && !meter.TryReserve(count, ticksToReserve))
            {
                meterExhausted = true;
                return false;
            }
            recordings += count;
            return true;
        }

        bool CheckUntouched()
        {
            if (VesselTypedText.Write(machines, safeTicks) != beforeText)
                return false;
            for (var i = 0; i < machines.Count; i++)
            {
                if (!ReferenceEquals(machines[i].State, beforeStates[i]))
                    return false;
            }
            return true;
        }

        VesselTypedPathCertificate FailEarly(VesselTraceRefusalKind refusal, int? refusedStep)
        {
            var terms = new List<VesselTypedTermDiff>();
            for (var ci = 0; ci < goal.Cases.Count; ci++)
            {
                for (var ki = 0; ki < goal.Cases[ci].Clauses.Count; ki++)
                {
                    terms.Add(new VesselTypedTermDiff(
                        ci, ki,
                        refusal == VesselTraceRefusalKind.AbsentRole ? VesselTermStatus.AbsentRole : VesselTermStatus.Refused,
                        0, null, null));
                }
            }
            return new VesselTypedPathCertificate(
                VesselGoalVerdict.Unresolved, path, terms,
                new VesselTypedPressureTrace?[goal.Cases.Count],
                refusedStep, refusal, CheckUntouched(), recordings, meterExhausted,
                0, 0, terms.Count);
        }

        if (goal.Ticks < 0 || goal.Ticks > MaxGoalTicks || goal.Cases.Count == 0)
            return FailEarly(VesselTraceRefusalKind.OutOfHorizon, null);

        // 1. Validate path edits (horizon, machine bounds, Fiat prohibition) AND all case probes!
        for (var i = 0; i < path.Steps.Count; i++)
        {
            var step = path.Steps[i];
            if (step.AtTick < 0 || step.AtTick > goal.Ticks)
                return FailEarly(VesselTraceRefusalKind.OutOfHorizon, i);
            if (step.MachineIndex < 0 || step.MachineIndex >= machines.Count)
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
            if (IsFiatAction(step.Edit))
                return FailEarly(VesselTraceRefusalKind.EditRefused, i);
        }

        for (var ci = 0; ci < goal.Cases.Count; ci++)
        {
            var gc = goal.Cases[ci];
            foreach (var pr in gc.Probe)
            {
                if (pr.AtTick < 0 || pr.AtTick > goal.Ticks)
                    return FailEarly(VesselTraceRefusalKind.OutOfHorizon, null);
                if (pr.MachineIndex < 0 || pr.MachineIndex >= machines.Count)
                    return FailEarly(VesselTraceRefusalKind.EditRefused, null);
            }
            // Audit Codex/Agy: path steps cannot target an inert counterfactual machine at ANY tick t >= 0!
            if (gc.InertMachines.Count > 0)
            {
                var inertSet = new HashSet<int>(gc.InertMachines);
                for (var si = 0; si < path.Steps.Count; si++)
                {
                    if (inertSet.Contains(path.Steps[si].MachineIndex))
                        return FailEarly(VesselTraceRefusalKind.EditRefused, si);
                }
            }
        }

        // 2. Evaluate every case independently on fresh clones
        var allTerms = new List<VesselTypedTermDiff>();
        var pressures = new VesselTypedPressureTrace?[goal.Cases.Count];
        var anyRefusal = VesselTraceRefusalKind.None;
        var anyCaseStructuralFailure = false;
        int? firstRefusedStep = null;

        for (var ci = 0; ci < goal.Cases.Count; ci++)
        {
            var gc = goal.Cases[ci];

            // Build combined edit list: @0 probe -> @0 path -> @0 inert cuts -> @t probe -> @t path
            var combinedEdits = new List<VesselTimedEdit>();
            var editIsPath = new List<bool>();
            var editOrigIdx = new List<int>();

            void AddEditsAtTick(int tick)
            {
                for (var pi = 0; pi < gc.Probe.Count; pi++)
                {
                    if (gc.Probe[pi].AtTick == tick)
                    {
                        combinedEdits.Add(gc.Probe[pi]);
                        editIsPath.Add(false);
                        editOrigIdx.Add(pi);
                    }
                }
                for (var si = 0; si < path.Steps.Count; si++)
                {
                    if (path.Steps[si].AtTick == tick)
                    {
                        combinedEdits.Add(path.Steps[si]);
                        editIsPath.Add(true);
                        editOrigIdx.Add(si);
                    }
                }
                if (tick == 0)
                {
                    // Cut every existing pipe on inert machines + any pipe added at @0 to an inert machine
                    var inertSet = new HashSet<int>(gc.InertMachines);
                    foreach (var mi in inertSet)
                    {
                        if (mi < 0 || mi >= machines.Count)
                            continue;
                        var addedAt0 = combinedEdits.Count(e => e.MachineIndex == mi && e.AtTick == 0
                            && (e.Edit.StartsWith("add ", StringComparison.Ordinal) || e.Edit.StartsWith("spare ", StringComparison.Ordinal)));
                        var pCount = machines[mi].Template.Pipes.Count + addedAt0;
                        for (var pk = 0; pk < pCount; pk++)
                        {
                            combinedEdits.Add(new VesselTimedEdit(mi, 0, $"cut {pk}"));
                            editIsPath.Add(false);
                            editOrigIdx.Add(-1);
                        }
                    }
                }
            }

            for (var t = 0; t <= goal.Ticks; t++)
                AddEditsAtTick(t);

            if (!TryReserve(1))
            {
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselTypedTermDiff(ci, ki, VesselTermStatus.Unobserved, 0, null, null));
                continue;
            }

            var trace = VesselTypedPressure.Record(machines, goal.Ticks, combinedEdits);
            pressures[ci] = trace;

            if (trace.CoreTrace.Refusal != VesselTraceRefusalKind.None)
            {
                if (anyRefusal == VesselTraceRefusalKind.None)
                {
                    anyRefusal = trace.CoreTrace.Refusal;
                    if (trace.CoreTrace.RefusedEditIndex is int rei && rei >= 0 && rei < editIsPath.Count && editIsPath[rei])
                        firstRefusedStep = editOrigIdx[rei];
                }
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselTypedTermDiff(ci, ki, VesselTermStatus.Refused, 0, trace.CoreTrace.RefusedTick, null));
                continue;
            }

            if (trace.StructuralRefusals.Count > 0 || trace.CoreTrace.WorldRefusalCount > 0 || trace.QuantumWorkCapped)
            {
                anyCaseStructuralFailure = true;
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselTypedTermDiff(ci, ki, VesselTermStatus.Refused, 0, 0, null));
                continue;
            }

            for (var ki = 0; ki < gc.Clauses.Count; ki++)
                allTerms.Add(EvaluateClause(ci, ki, gc.Clauses[ki], machines, trace, goal.Ticks));
        }

        var met = 0;
        var unmet = 0;
        var unresolved = 0;
        foreach (var td in allTerms)
        {
            if (td.Status == VesselTermStatus.Met) met++;
            else if (td.Status == VesselTermStatus.Unmet) unmet++;
            else unresolved++;
        }

        var verdict = meterExhausted || unresolved > 0 || anyCaseStructuralFailure || anyRefusal != VesselTraceRefusalKind.None
            ? VesselGoalVerdict.Unresolved
            : unmet == 0
                ? VesselGoalVerdict.Reached
                : VesselGoalVerdict.NotReached;

        return new VesselTypedPathCertificate(
            verdict, path, allTerms, pressures,
            firstRefusedStep, anyRefusal, CheckUntouched(), recordings, meterExhausted,
            met, unmet, unresolved);
    }

    private static VesselTypedTermDiff EvaluateClause(
        int caseIdx,
        int clauseIdx,
        VesselTypedClause clause,
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedPressureTrace trace,
        int horizon)
    {
        switch (clause)
        {
            case VesselTypedCountClause cc:
                return EvalCount(caseIdx, clauseIdx, cc, machines, trace, horizon);
            case VesselTypedFlowTerm ft:
                return EvalFlow(caseIdx, clauseIdx, ft, machines, trace, horizon);
            case VesselTypedWordClause wc:
                return EvalWord(caseIdx, clauseIdx, wc, machines, trace, horizon);
            default:
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, 0, null, null);
        }
    }

    private static VesselTypedTermDiff EvalCount(
        int caseIdx,
        int clauseIdx,
        VesselTypedCountClause cc,
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedPressureTrace trace,
        int horizon)
    {
        var lane = cc.Lane;
        if (lane.Ref.Kind != VesselRefKind.Cell
            || lane.Machine < 0 || lane.Machine >= machines.Count
            || cc.Window.First < 0 || cc.Window.Last < cc.Window.First || cc.Window.Last > horizon)
        {
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        }

        var anyMet = false;
        var anyUnmet = false;
        int? firstFailTick = null;
        var failDir = 0;
        int? lastObs = null;

        for (var t = cc.Window.First; t <= cc.Window.Last; t++)
        {
            if (t >= trace.Snapshots.Count)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);

            var snap = trace.Snapshots[t];
            var topo = snap.Topology[lane.Machine];
            var ci = lane.Ref.Index;
            if (ci < 0 || ci >= topo.Cap.Count)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);

            var sample = VesselTypedDiff.SampleLane(snap, lane);
            if (sample.Open)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
            if (!sample.Value.IsCell || sample.Value.Unread)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);

            var val = sample.Value.Value;
            lastObs = val;

            var belowMin = cc.Min is int mn && val < mn;
            var aboveMax = cc.Max is int mx && val > mx;
            if (!belowMin && !aboveMax)
            {
                anyMet = true;
            }
            else
            {
                anyUnmet = true;
                if (firstFailTick is null)
                {
                    firstFailTick = t;
                    failDir = belowMin ? BitAfter : BitBefore;
                }
            }
        }

        var satisfied = cc.Quantifier == VesselWindowQuantifier.All ? !anyUnmet : anyMet;
        return new VesselTypedTermDiff(
            caseIdx, clauseIdx,
            satisfied ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            satisfied ? 0 : failDir,
            satisfied ? null : firstFailTick,
            lastObs);
    }

    private static VesselTypedTermDiff EvalFlow(
        int caseIdx,
        int clauseIdx,
        VesselTypedFlowTerm ft,
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedPressureTrace trace,
        int horizon)
    {
        if (ft.Machine < 0 || ft.Machine >= machines.Count
            || ft.Window.First < 1 || ft.Window.Last < ft.Window.First || ft.Window.Last > horizon
            || (ft.Direction != BitAfter && ft.Direction != BitBefore))
        {
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        }

        var tm = machines[ft.Machine];
        if (ft.Cell is int fc && (fc < 0 || fc >= tm.Template.Cap.Count))
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        if (ft.Kind is int fk && (fk < 0 || fk >= tm.KindCount))
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, null, null);

        // Audit Agy C4: open formal proxy skips cannot certify an upper bound MaxAccepted as Met!
        if (ft.MaxAccepted is not null && trace.CoreTrace.OpenSlotSkipCount > 0)
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, null, null);

        var totalAccepted = 0;
        int? firstExceedTick = null;

        foreach (var tr in trace.TypedTransfers)
        {
            if (tr.Tick < ft.Window.First || tr.Tick > ft.Window.Last)
                continue;

            var isInto = ft.Direction == BitAfter;
            var matchMachine = isInto ? tr.DstOwnerMachine == ft.Machine : tr.SrcOwnerMachine == ft.Machine;
            if (!matchMachine) continue;

            if (ft.Cell is int targetCell)
            {
                var actualCell = isInto ? tr.DstOwnerCell : tr.SrcOwnerCell;
                if (actualCell != targetCell) continue;
            }

            if (ft.Kind is int targetKind)
            {
                var actualKind = isInto ? tr.DstLocalKind : tr.SrcLocalKind;
                if (actualKind != targetKind) continue;
            }

            if (ft.CounterpartOwners.Count > 0)
            {
                var cp = isInto ? tr.SrcOwnerMachine : tr.DstOwnerMachine;
                if (!ft.CounterpartOwners.Contains(cp)) continue;
            }

            if (ft.PipeOwners.Count > 0 && !ft.PipeOwners.Contains(tr.PipeMachine))
                continue;

            totalAccepted += tr.Amount;
            if (ft.MaxAccepted is int mx && totalAccepted > mx && firstExceedTick is null)
                firstExceedTick = tr.Tick;
        }

        var belowMin = totalAccepted < ft.MinAccepted;
        var aboveMax = ft.MaxAccepted is int maxA && totalAccepted > maxA;
        if (!belowMin && !aboveMax)
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, 0, null, totalAccepted);

        return new VesselTypedTermDiff(
            caseIdx, clauseIdx, VesselTermStatus.Unmet,
            belowMin ? BitAfter : BitBefore,
            aboveMax ? firstExceedTick : ft.Window.Last,
            totalAccepted);
    }

    private static VesselTypedTermDiff EvalWord(
        int caseIdx,
        int clauseIdx,
        VesselTypedWordClause wc,
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedPressureTrace trace,
        int horizon)
    {
        if (wc.Lane.Machine < 0 || wc.Lane.Machine >= machines.Count
            || wc.Lane.Ref.Kind == VesselRefKind.Cell
            || wc.Window.First < 0 || wc.Window.Last < wc.Window.First || wc.Window.Last > horizon)
        {
            return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        }

        var anyMet = false;
        var anyUnmet = false;
        int? firstFailTick = null;

        for (var t = wc.Window.First; t <= wc.Window.Last; t++)
        {
            if (t >= trace.Snapshots.Count)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);

            var snap = trace.Snapshots[t];
            var topo = snap.Topology[wc.Lane.Machine];
            var limit = wc.Lane.Ref.Kind switch
            {
                VesselRefKind.Landmark => topo.MarkCount,
                VesselRefKind.Goal => topo.GoalCount,
                VesselRefKind.Socket => topo.Sockets.Count,
                _ => 0
            };
            if (wc.Lane.Ref.Index < 0 || wc.Lane.Ref.Index >= limit)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);

            if (wc.Lane.Ref.Kind == VesselRefKind.Socket && topo.Sockets[wc.Lane.Ref.Index].Formal)
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);

            var st = snap.States[wc.Lane.Machine].Scalar;
            var sup = wc.Lane.Ref.Kind switch
            {
                VesselRefKind.Landmark => st.L[wc.Lane.Ref.Index],
                VesselRefKind.Goal => st.GWord[wc.Lane.Ref.Index],
                VesselRefKind.Socket => st.K[wc.Lane.Ref.Index],
                _ => VesselWords.AllMask
            };
            if (sup == 0 || (sup == VesselWords.AllMask && wc.WantMask != VesselWords.AllMask))
                return new VesselTypedTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);

            if (VesselWords.Holds(sup, wc.WantMask, wc.Certain))
                anyMet = true;
            else
            {
                anyUnmet = true;
                firstFailTick ??= t;
            }
        }

        var satisfied = wc.Quantifier == VesselWindowQuantifier.All ? !anyUnmet : anyMet;
        return new VesselTypedTermDiff(
            caseIdx, clauseIdx,
            satisfied ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            satisfied ? 0 : BitAfter,
            satisfied ? null : firstFailTick,
            null);
    }
}
