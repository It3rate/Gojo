using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Per-clause W-identity evaluation result.</summary>
public sealed record VesselIdTermDiff(
    int CaseIndex,
    int ClauseIndex,
    VesselTermStatus Status,
    int GapDirection,
    int? FirstFailTick,
    int? ObservedAmount,
    bool IdentityErased = false);

/// <summary>Scoped certificate issued by <see cref="VesselIdCertify.Path"/> for one candidate path.</summary>
public sealed record VesselIdPathCertificate(
    VesselGoalVerdict Verdict,
    VesselPath Path,
    IReadOnlyList<VesselIdTermDiff> Terms,
    IReadOnlyList<VesselIdPressureTrace?> Pressures,
    int? RefusedStep,
    VesselTraceRefusalKind Refusal,
    bool CallerUntouched,
    int Recordings,
    bool MeterExhausted,
    int MetCount,
    int UnmetCount,
    int UnresolvedCount);

/// <summary>Single-path metered certifier for incubated W-identity worlds.
/// Enforces Fiat prohibition, inert-actor counterfactual protection, pre-recording meter reservation,
/// tick-local topology sampling, and strict refusal/erasure/open-slot honesty.</summary>
public static class VesselIdCertify
{
    public const int MaxGoalTicks = 24;
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);
    private static readonly int BitBefore = VesselWords.Bit(VesselWords.Before);

    public static bool IsFiatAction(string edit)
    {
        if (VesselTypedCertify.IsFiatAction(edit)) return true;
        var tokens = (edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        // Audit Codex H3: forbid unbounded exterior source creation (`cell *`) as a Fiat action!
        if (tokens.Length == 2 && tokens[0] == "cell" && tokens[1] == "*")
            return true;
        return false;
    }

    public static VesselIdPathCertificate Path(
        IReadOnlyList<VesselIdMachine> machines,
        VesselPath path,
        VesselIdGoal goal,
        IVesselReplayMeter? meter = null)
    {
        var safeTicks = goal.Ticks >= 0 ? goal.Ticks : 0;
        var beforeText = VesselIdText.Write(machines, safeTicks);
        var beforeStates = machines.Select(m => m.State).ToArray();
        var beforeLiveFp = FingerprintLiveStates(machines);
        var recordings = 0;
        var meterExhausted = false;

        // Collect all known positive parcel IDs seeded in the initial root
        var knownSeedIds = new HashSet<int>();
        foreach (var im in machines)
            foreach (var list in im.InitialParcels)
                foreach (var p in list)
                    if (p.Id > 0) knownSeedIds.Add(p.Id);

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
            if (VesselIdText.Write(machines, safeTicks) != beforeText)
                return false;
            for (var i = 0; i < machines.Count; i++)
                if (!ReferenceEquals(machines[i].State, beforeStates[i])) return false;
            return FingerprintLiveStates(machines) == beforeLiveFp;
        }

        VesselIdPathCertificate FailEarly(VesselTraceRefusalKind refusal, int? refusedStep)
        {
            var terms = new List<VesselIdTermDiff>();
            for (var ci = 0; ci < goal.Cases.Count; ci++)
                for (var ki = 0; ki < goal.Cases[ci].Clauses.Count; ki++)
                    terms.Add(new VesselIdTermDiff(ci, ki,
                        refusal == VesselTraceRefusalKind.AbsentRole ? VesselTermStatus.AbsentRole : VesselTermStatus.Refused,
                        0, null, null));
            return new VesselIdPathCertificate(
                VesselGoalVerdict.Unresolved, path, terms,
                new VesselIdPressureTrace?[goal.Cases.Count],
                refusedStep, refusal, CheckUntouched(), recordings, meterExhausted,
                0, 0, terms.Count);
        }

        if (goal.Ticks < 0 || goal.Ticks > MaxGoalTicks || goal.Cases.Count == 0)
            return FailEarly(VesselTraceRefusalKind.OutOfHorizon, null);

        // 1. Validate path edits (horizon, machine bounds, Fiat prohibition) and all case probes + inert actors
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
            var inertSet = new HashSet<int>();
            foreach (var mi in gc.InertMachines)
            {
                if (mi < 0 || mi >= machines.Count)
                    return FailEarly(VesselTraceRefusalKind.AbsentRole, null);
                inertSet.Add(mi);
            }

            // Track pipes cut by case probes so path steps cannot defeat probe cuts!
            var probeCutPipes = new List<(int Machine, int Pipe, int Tick)>();
            foreach (var pr in gc.Probe)
            {
                if (pr.AtTick < 0 || pr.AtTick > goal.Ticks)
                    return FailEarly(VesselTraceRefusalKind.OutOfHorizon, null);
                if (pr.MachineIndex < 0 || pr.MachineIndex >= machines.Count)
                    return FailEarly(VesselTraceRefusalKind.EditRefused, null);
                if (inertSet.Contains(pr.MachineIndex))
                    return FailEarly(VesselTraceRefusalKind.EditRefused, null);
                var ptoks = (pr.Edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (ptoks.Length == 2 && ptoks[0] == "cut" && VesselText.TryParseNonNegative(ptoks[1], out var cpk))
                    probeCutPipes.Add((pr.MachineIndex, cpk, pr.AtTick));
            }
            if (inertSet.Count > 0)
            {
                for (var si = 0; si < path.Steps.Count; si++)
                    if (inertSet.Contains(path.Steps[si].MachineIndex))
                        return FailEarly(VesselTraceRefusalKind.EditRefused, si);
            }
            if (probeCutPipes.Count > 0)
            {
                for (var si = 0; si < path.Steps.Count; si++)
                {
                    var st = path.Steps[si];
                    var stoks = (st.Edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                    if (stoks.Length == 2 && stoks[0] == "recruit" && VesselText.TryParseNonNegative(stoks[1], out var rpk))
                    {
                        if (probeCutPipes.Any(pc => pc.Machine == st.MachineIndex && pc.Pipe == rpk && st.AtTick >= pc.Tick))
                            return FailEarly(VesselTraceRefusalKind.EditRefused, si);
                    }
                }
            }
        }

        // 2. Evaluate each case independently on fresh clones
        var allTerms = new List<VesselIdTermDiff>();
        var pressures = new VesselIdPressureTrace?[goal.Cases.Count];
        var anyRefusal = VesselTraceRefusalKind.None;
        var anyCaseStructuralFailure = false;
        int? firstRefusedStep = null;

        for (var ci = 0; ci < goal.Cases.Count; ci++)
        {
            var gc = goal.Cases[ci];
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
                    var inertSet = new HashSet<int>(gc.InertMachines);
                    foreach (var mi in inertSet)
                    {
                        if (mi < 0 || mi >= machines.Count) continue;
                        var addedAt0 = combinedEdits.Count(e =>
                        {
                            if (e.MachineIndex != mi || e.AtTick != 0) return false;
                            var toks = (e.Edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                            return toks.Length > 0 && toks[0] is "add" or "spare";
                        });
                        var pCount = machines[mi].Typed.Template.Pipes.Count + addedAt0;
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
                    allTerms.Add(new VesselIdTermDiff(ci, ki, VesselTermStatus.Unobserved, 0, null, null));
                continue;
            }

            var trace = VesselIdPressure.Record(machines, goal.Ticks, combinedEdits);
            pressures[ci] = trace;

            if (trace.TypedTrace.CoreTrace.Refusal != VesselTraceRefusalKind.None)
            {
                if (anyRefusal == VesselTraceRefusalKind.None)
                {
                    anyRefusal = trace.TypedTrace.CoreTrace.Refusal;
                    if (trace.TypedTrace.CoreTrace.RefusedEditIndex is int rei && rei >= 0 && rei < editIsPath.Count && editIsPath[rei])
                        firstRefusedStep = editOrigIdx[rei];
                }
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselIdTermDiff(ci, ki, VesselTermStatus.Refused, 0, trace.TypedTrace.CoreTrace.RefusedTick, null));
                continue;
            }

            if (trace.IdentityRefusals.Count > 0
                || trace.TypedTrace.StructuralRefusals.Count > 0
                || trace.TypedTrace.CoreTrace.WorldRefusalCount > 0
                || trace.TypedTrace.QuantumWorkCapped)
            {
                anyCaseStructuralFailure = true;
                for (var ki = 0; ki < gc.Clauses.Count; ki++)
                    allTerms.Add(new VesselIdTermDiff(ci, ki, VesselTermStatus.Refused, 0, 0, null));
                continue;
            }

            for (var ki = 0; ki < gc.Clauses.Count; ki++)
                allTerms.Add(EvaluateClause(ci, ki, gc.Clauses[ki], machines, trace, goal.Ticks, knownSeedIds));
        }

        var met = 0; var unmet = 0; var unresolved = 0;
        foreach (var td in allTerms)
        {
            if (td.Status == VesselTermStatus.Met) met++;
            else if (td.Status == VesselTermStatus.Unmet) unmet++;
            else unresolved++;
        }

        var verdict = meterExhausted || unresolved > 0 || anyCaseStructuralFailure || anyRefusal != VesselTraceRefusalKind.None
            ? VesselGoalVerdict.Unresolved
            : unmet == 0 ? VesselGoalVerdict.Reached : VesselGoalVerdict.NotReached;

        return new VesselIdPathCertificate(
            verdict, path, allTerms, pressures, firstRefusedStep, anyRefusal,
            CheckUntouched(), recordings, meterExhausted, met, unmet, unresolved);
    }

    private static VesselIdTermDiff EvaluateClause(
        int caseIdx,
        int clauseIdx,
        VesselIdClause clause,
        IReadOnlyList<VesselIdMachine> machines,
        VesselIdPressureTrace trace,
        int horizon,
        HashSet<int> knownSeedIds) => clause switch
        {
            VesselIdTypedClause tc => EvalTyped(caseIdx, clauseIdx, tc.Inner, machines, trace.TypedTrace, horizon),
            VesselIdParcelAtClause pa => EvalParcelAt(caseIdx, clauseIdx, pa, machines, trace, horizon, knownSeedIds),
            VesselIdParcelDeliveredClause pd => EvalParcelDelivered(caseIdx, clauseIdx, pd, machines, trace, horizon, knownSeedIds),
            VesselIdOrderClause oc => EvalOrder(caseIdx, clauseIdx, oc, machines, trace, horizon, knownSeedIds),
            _ => new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, 0, null, null)
        };

    private static VesselIdTermDiff EvalParcelAt(
        int caseIdx,
        int clauseIdx,
        VesselIdParcelAtClause pa,
        IReadOnlyList<VesselIdMachine> machines,
        VesselIdPressureTrace trace,
        int horizon,
        HashSet<int> knownSeedIds)
    {
        if (pa.Machine < 0 || pa.Machine >= machines.Count
            || pa.Window.First < 0 || pa.Window.Last < pa.Window.First || pa.Window.Last > horizon)
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        if (pa.ParcelId <= 0 || !knownSeedIds.Contains(pa.ParcelId))
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        if (!pa.Present && trace.TypedTrace.CoreTrace.OpenSlotSkipCount > 0)
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, null, null);

        var erasedBefore = trace.UnitTransfers.Any(u => u.SrcParcelId == pa.ParcelId && u.IdErased && u.Tick <= pa.Window.Last);
        var anyMet = false;
        var anyUnmet = false;
        int? firstFail = null;
        int? lastDepth = null;

        for (var t = pa.Window.First; t <= pa.Window.Last; t++)
        {
            if (t >= trace.IdSnapshots.Count)
                return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);

            var snap = trace.IdSnapshots[t];
            var topo = snap.Topology[pa.Machine];
            if (pa.Cell < 0 || pa.Cell >= topo.Cap.Count)
                return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);

            var ownerM = pa.Machine;
            var ownerC = pa.Cell;
            if (topo.Proxy.TryGetValue(pa.Cell, out var ep))
            {
                if (ep.Formal)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
                if (!topo.ResolvedProxyOwners.TryGetValue(pa.Cell, out var pair) || pair is null)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                (ownerM, ownerC) = pair.Value;
            }

            if (snap.Topology[ownerM].Cap[ownerC] is null)
                return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);

            var disc = snap.Disciplines[ownerM][ownerC];
            var list = snap.States[ownerM].Parcels[ownerC];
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

        var satisfied = pa.Quantifier == VesselWindowQuantifier.All ? !anyUnmet : anyMet;
        return new VesselIdTermDiff(
            caseIdx, clauseIdx,
            satisfied ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            satisfied ? 0 : (pa.Present ? BitAfter : BitBefore),
            satisfied ? null : firstFail,
            lastDepth,
            IdentityErased: !satisfied && pa.Present && erasedBefore);
    }

    private static VesselIdTermDiff EvalParcelDelivered(
        int caseIdx,
        int clauseIdx,
        VesselIdParcelDeliveredClause pd,
        IReadOnlyList<VesselIdMachine> machines,
        VesselIdPressureTrace trace,
        int horizon,
        HashSet<int> knownSeedIds)
    {
        if (pd.Machine < 0 || pd.Machine >= machines.Count
            || pd.Window.First < 1 || pd.Window.Last < pd.Window.First || pd.Window.Last > horizon
            || (pd.Direction != BitAfter && pd.Direction != BitBefore))
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        if (pd.ParcelId <= 0 || !knownSeedIds.Contains(pd.ParcelId))
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        if (pd.CounterpartOwners.Any(c => c < 0 || c >= machines.Count)
            || pd.PipeOwners.Any(p => p < 0 || p >= machines.Count))
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);

        // Audit Codex H1 / Agy C3: validate Cell role & formal proxy across the window before concluding zero!
        var resolvedTargetOwners = new Dictionary<int, (int Om, int Oc)>();
        if (pd.Cell is int targetCell)
        {
            for (var t = pd.Window.First; t <= pd.Window.Last; t++)
            {
                if (t >= trace.IdSnapshots.Count)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                var topo = trace.IdSnapshots[t].Topology[pd.Machine];
                if (targetCell < 0 || targetCell >= topo.Cap.Count)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);
                if (topo.Proxy.TryGetValue(targetCell, out var ep))
                {
                    if (ep.Formal)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
                    if (!topo.ResolvedProxyOwners.TryGetValue(targetCell, out var pair) || pair is null)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                    resolvedTargetOwners[t] = pair.Value;
                }
                else
                {
                    resolvedTargetOwners[t] = (pd.Machine, targetCell);
                }
            }
        }

        if (!pd.Expected && trace.TypedTrace.CoreTrace.OpenSlotSkipCount > 0)
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, null, null);

        var isInto = pd.Direction == BitAfter;
        var matchedCount = 0;
        var sawErasedAttempt = false;
        int? firstTick = null;

        foreach (var u in trace.UnitTransfers)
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
                var matchM = isInto ? u.DstOwnerMachine == pd.Machine : u.SrcOwnerMachine == pd.Machine;
                if (!matchM) continue;
            }
            if (pd.CounterpartOwners.Count > 0 && !pd.CounterpartOwners.Contains(isInto ? u.SrcOwnerMachine : u.DstOwnerMachine)) continue;
            if (pd.PipeOwners.Count > 0 && !pd.PipeOwners.Contains(u.PipeMachine)) continue;

            if (u.SrcParcelId != pd.ParcelId) continue;
            // Audit Claude H2: for avoidance (Expected == false), count ANY physical crossing of SrcParcelId
            // (ignoring RequireRetained) so dumping a protected parcel into an erasing Bag/'*' NEVER certifies Met!
            if (pd.Expected && pd.RequireRetained && (u.IdErased || u.DstParcelId != pd.ParcelId))
            {
                sawErasedAttempt = true;
                continue;
            }
            matchedCount++;
            firstTick ??= u.Tick;
        }

        var erasedAnywhere = sawErasedAttempt || trace.UnitTransfers.Any(u => u.SrcParcelId == pd.ParcelId && u.IdErased && u.Tick <= pd.Window.Last);
        var satisfied = pd.Expected ? matchedCount >= 1 : matchedCount == 0;
        return new VesselIdTermDiff(
            caseIdx, clauseIdx,
            satisfied ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            satisfied ? 0 : (pd.Expected ? BitAfter : BitBefore),
            satisfied ? null : (pd.Expected ? pd.Window.Last : firstTick),
            matchedCount,
            IdentityErased: !satisfied && pd.Expected && erasedAnywhere);
    }

    private static VesselIdTermDiff EvalOrder(
        int caseIdx,
        int clauseIdx,
        VesselIdOrderClause oc,
        IReadOnlyList<VesselIdMachine> machines,
        VesselIdPressureTrace trace,
        int horizon,
        HashSet<int> knownSeedIds)
    {
        if (oc.Machine < 0 || oc.Machine >= machines.Count
            || oc.Window.First < 1 || oc.Window.Last < oc.Window.First || oc.Window.Last > horizon
            || (oc.Direction != BitAfter && oc.Direction != BitBefore))
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
        foreach (var eid in oc.ExpectedParcelIds)
            if (eid < 0 || (eid > 0 && !knownSeedIds.Contains(eid)))
                return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);

        var resolvedTargetOwners = new Dictionary<int, (int Om, int Oc)>();
        if (oc.Cell is int targetCell)
        {
            for (var t = oc.Window.First; t <= oc.Window.Last; t++)
            {
                if (t >= trace.IdSnapshots.Count)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                var topo = trace.IdSnapshots[t].Topology[oc.Machine];
                if (targetCell < 0 || targetCell >= topo.Cap.Count)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);
                if (topo.Proxy.TryGetValue(targetCell, out var ep))
                {
                    if (ep.Formal)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
                    if (!topo.ResolvedProxyOwners.TryGetValue(targetCell, out var pair) || pair is null)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                    resolvedTargetOwners[t] = pair.Value;
                }
                else
                {
                    resolvedTargetOwners[t] = (oc.Machine, targetCell);
                }
            }
        }

        if (trace.TypedTrace.CoreTrace.OpenSlotSkipCount > 0)
            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, null, null);

        var isInto = oc.Direction == BitAfter;
        var matched = trace.UnitTransfers
            .Where(u =>
            {
                if (u.Tick < oc.Window.First || u.Tick > oc.Window.Last) return false;
                if (oc.Cell is not null)
                {
                    var (wantM, wantC) = resolvedTargetOwners[u.Tick];
                    return (isInto ? u.DstOwnerMachine : u.SrcOwnerMachine) == wantM
                        && (isInto ? u.DstOwnerCell : u.SrcOwnerCell) == wantC;
                }
                return (isInto ? u.DstOwnerMachine : u.SrcOwnerMachine) == oc.Machine;
            })
            .ToList();

        // Audit Codex H2 / Agy C3: refuse ambiguous multi-cell same-tick total order when Cell == null!
        if (oc.Cell is null && oc.ExactSequence)
        {
            var byTick = matched.GroupBy(u => u.Tick);
            foreach (var grp in byTick)
            {
                var distinctClocks = grp.Select(u => isInto ? u.DstOwnerCell : u.SrcOwnerCell).Distinct().Count();
                if (distinctClocks >= 2)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, grp.Key, matched.Count);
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

        return new VesselIdTermDiff(
            caseIdx, clauseIdx,
            ok ? VesselTermStatus.Met : VesselTermStatus.Unmet,
            ok ? 0 : BitAfter,
            ok ? null : oc.Window.Last,
            observed.Count);
    }

    private static VesselIdTermDiff EvalTyped(
        int caseIdx,
        int clauseIdx,
        VesselTypedClause inner,
        IReadOnlyList<VesselIdMachine> machines,
        VesselTypedPressureTrace trace,
        int horizon)
    {
        switch (inner)
        {
            case VesselTypedCountClause cc:
            {
                var lane = cc.Lane;
                if (lane.Ref.Kind != VesselRefKind.Cell || lane.Machine < 0 || lane.Machine >= machines.Count
                    || cc.Window.First < 0 || cc.Window.Last < cc.Window.First || cc.Window.Last > horizon)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
                var anyMet = false; var anyUnmet = false; int? firstFail = null; var failDir = 0; int? lastObs = null;
                for (var t = cc.Window.First; t <= cc.Window.Last; t++)
                {
                    if (t >= trace.Snapshots.Count)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                    var snap = trace.Snapshots[t];
                    if (lane.Ref.Index < 0 || lane.Ref.Index >= snap.Topology[lane.Machine].Cap.Count)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);
                    var sample = VesselTypedDiff.SampleLane(snap, lane);
                    if (sample.Open) return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
                    if (!sample.Value.IsCell || sample.Value.Unread)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                    var val = sample.Value.Value;
                    lastObs = val;
                    var below = cc.Min is int mn && val < mn;
                    var above = cc.Max is int mx && val > mx;
                    if (!below && !above) anyMet = true;
                    else { anyUnmet = true; if (firstFail is null) { firstFail = t; failDir = below ? BitAfter : BitBefore; } }
                }
                var sat = cc.Quantifier == VesselWindowQuantifier.All ? !anyUnmet : anyMet;
                return new VesselIdTermDiff(caseIdx, clauseIdx, sat ? VesselTermStatus.Met : VesselTermStatus.Unmet, sat ? 0 : failDir, sat ? null : firstFail, lastObs);
            }
            case VesselTypedFlowTerm ft:
            {
                if (ft.Machine < 0 || ft.Machine >= machines.Count
                    || ft.Window.First < 1 || ft.Window.Last < ft.Window.First || ft.Window.Last > horizon
                    || (ft.Direction != BitAfter && ft.Direction != BitBefore))
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
                if (ft.Kind is int ftk && (ftk < 0 || ftk >= machines[ft.Machine].Typed.KindCount))
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
                if (ft.CounterpartOwners.Any(c => c < 0 || c >= machines.Count)
                    || ft.PipeOwners.Any(p => p < 0 || p >= machines.Count))
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
                if (ft.Cell is int ftCell)
                {
                    for (var t = ft.Window.First; t <= ft.Window.Last; t++)
                    {
                        if (t >= trace.Snapshots.Count)
                            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                        var topo = trace.Snapshots[t].Topology[ft.Machine];
                        if (ftCell < 0 || ftCell >= topo.Cap.Count)
                            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);
                        if (topo.Proxy.TryGetValue(ftCell, out var ep) && ep.Formal)
                            return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
                    }
                }
                if (ft.MaxAccepted is not null && trace.CoreTrace.OpenSlotSkipCount > 0)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, null, null);
                var isInto = ft.Direction == BitAfter;
                var total = 0; int? firstEx = null;
                foreach (var tr in trace.TypedTransfers)
                {
                    if (tr.Tick < ft.Window.First || tr.Tick > ft.Window.Last) continue;
                    if (isInto ? tr.DstOwnerMachine != ft.Machine : tr.SrcOwnerMachine != ft.Machine) continue;
                    if (ft.Cell is int tc && (isInto ? tr.DstOwnerCell : tr.SrcOwnerCell) != tc) continue;
                    if (ft.Kind is int tk && (isInto ? tr.DstLocalKind : tr.SrcLocalKind) != tk) continue;
                    if (ft.CounterpartOwners.Count > 0 && !ft.CounterpartOwners.Contains(isInto ? tr.SrcOwnerMachine : tr.DstOwnerMachine)) continue;
                    if (ft.PipeOwners.Count > 0 && !ft.PipeOwners.Contains(tr.PipeMachine)) continue;
                    total += tr.Amount;
                    if (ft.MaxAccepted is int mx && total > mx && firstEx is null) firstEx = tr.Tick;
                }
                var below = total < ft.MinAccepted;
                var above = ft.MaxAccepted is int maxA && total > maxA;
                return (!below && !above)
                    ? new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Met, 0, null, total)
                    : new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unmet, below ? BitAfter : BitBefore, above ? firstEx : ft.Window.Last, total);
            }
            case VesselTypedWordClause wc:
            {
                if (wc.Lane.Machine < 0 || wc.Lane.Machine >= machines.Count || wc.Lane.Ref.Kind == VesselRefKind.Cell
                    || wc.Window.First < 0 || wc.Window.Last < wc.Window.First || wc.Window.Last > horizon)
                    return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, null, null);
                var anyMet = false; var anyUnmet = false; int? firstFail = null;
                for (var t = wc.Window.First; t <= wc.Window.Last; t++)
                {
                    if (t >= trace.Snapshots.Count)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                    var snap = trace.Snapshots[t];
                    var topo = snap.Topology[wc.Lane.Machine];
                    var limit = wc.Lane.Ref.Kind switch { VesselRefKind.Landmark => topo.MarkCount, VesselRefKind.Goal => topo.GoalCount, VesselRefKind.Socket => topo.Sockets.Count, _ => 0 };
                    if (wc.Lane.Ref.Index < 0 || wc.Lane.Ref.Index >= limit)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.AbsentRole, 0, t, null);
                    if (wc.Lane.Ref.Kind == VesselRefKind.Socket && topo.Sockets[wc.Lane.Ref.Index].Formal)
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Open, 0, t, null);
                    var sc = snap.States[wc.Lane.Machine].Scalar;
                    var sup = wc.Lane.Ref.Kind switch { VesselRefKind.Landmark => sc.L[wc.Lane.Ref.Index], VesselRefKind.Goal => sc.GWord[wc.Lane.Ref.Index], VesselRefKind.Socket => sc.K[wc.Lane.Ref.Index], _ => VesselWords.AllMask };
                    if (sup == 0 || (sup == VesselWords.AllMask && wc.WantMask != VesselWords.AllMask))
                        return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Unobserved, 0, t, null);
                    if (VesselWords.Holds(sup, wc.WantMask, wc.Certain)) anyMet = true;
                    else { anyUnmet = true; firstFail ??= t; }
                }
                var sat = wc.Quantifier == VesselWindowQuantifier.All ? !anyUnmet : anyMet;
                return new VesselIdTermDiff(caseIdx, clauseIdx, sat ? VesselTermStatus.Met : VesselTermStatus.Unmet, sat ? 0 : BitAfter, sat ? null : firstFail, null);
            }
            default:
                return new VesselIdTermDiff(caseIdx, clauseIdx, VesselTermStatus.Refused, 0, null, null);
        }
    }

    internal static string FingerprintLiveStates(IReadOnlyList<VesselIdMachine> machines)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var im in machines)
        {
            if (im.State is null) { sb.Append("N|"); continue; }
            sb.Append("S:");
            sb.Append(string.Join(",", im.State.Typed.Scalar.N));
            sb.Append(';');
            foreach (var list in im.State.Parcels)
            {
                sb.Append('[');
                for (var i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(list[i].Id).Append('#').Append(list[i].Kind);
                }
                sb.Append(']');
            }
            sb.Append('|');
        }
        return sb.ToString();
    }
}
