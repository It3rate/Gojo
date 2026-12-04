using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Result of bounded anchor-driven typed planning/repair.</summary>
public sealed record VesselTypedPlanResult(
    bool Found,
    VesselTypedPathCertificate? WinningCertificate,
    VesselTypedPathCertificate? BestPartial,
    int Attempts,
    bool BudgetExhausted,
    bool MeterExhausted);

/// <summary>Thin O(K)-per-anchor bounded planner/repair adapter for W-typed worlds (Vote 6B).
/// Solves shared-room unblocking (A10: "drain #j to unblock #k") and selective routing / contamination repair
/// (B05: "mask accept #0 / mask reject #1") without 2^K powerset search, strictly bounded by
/// <see cref="VesselPlanBudget"/> and <see cref="IVesselReplayMeter"/>.</summary>
public static class VesselTypedPlanner
{
    public static VesselTypedPlanResult Plan(
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedGoal goal,
        VesselPlanBudget? budget = null,
        IVesselReplayMeter? meter = null)
    {
        var b = budget ?? new VesselPlanBudget(MaxSteps: 2, MaxForks: 32, MaxRecordings: 64);
        var planMeter = new PlanRecordingMeter(b.MaxRecordings, b.MaxExecutedTicks, meter);
        var attempts = 0;

        bool OverBudget() => attempts >= b.MaxForks || planMeter.Exhausted;

        // 0. Always certify empty baseline first
        var baseline = VesselTypedCertify.Path(machines, VesselPath.Empty, goal, planMeter);
        attempts++;
        if (baseline.Verdict == VesselGoalVerdict.Reached)
            return new VesselTypedPlanResult(true, baseline, baseline, attempts, false, baseline.MeterExhausted);
        if (baseline.MeterExhausted)
            return new VesselTypedPlanResult(false, null, baseline, attempts, planMeter.LocalExhausted, true);

        var bestPartial = baseline;
        var seen = new HashSet<string>(StringComparer.Ordinal) { "" };

        // Depth-1 anchored proposals from baseline pressure & failing typed terms
        var depth1 = ProposeAnchoredSteps(machines, goal, baseline, b.AllowedActors);
        var frontier = new List<(VesselPath Path, VesselTypedPathCertificate Cert)>();

        foreach (var step in depth1)
        {
            if (OverBudget())
                return new VesselTypedPlanResult(false, null, bestPartial, attempts, true, planMeter.Exhausted);

            var candidate = new VesselPath([step], StepCount: 1);
            var key = PathKey(candidate);
            if (!seen.Add(key))
                continue;

            var cert = VesselTypedCertify.Path(machines, candidate, goal, planMeter);
            attempts++;
            if (IsBetter(cert, bestPartial))
                bestPartial = cert;
            if (cert.Verdict == VesselGoalVerdict.Reached)
                return new VesselTypedPlanResult(true, cert, bestPartial, attempts, false, cert.MeterExhausted);
            if (cert.MeterExhausted)
                return new VesselTypedPlanResult(false, null, bestPartial, attempts, planMeter.LocalExhausted, true);
            if (cert.Refusal == VesselTraceRefusalKind.None && b.MaxSteps >= 2)
                frontier.Add((candidate, cert));
        }

        // Depth-2 bounded expansion from promising depth-1 partials (re-proposing anchors from depth-1 failures!)
        if (b.MaxSteps >= 2)
        {
            foreach (var (prefix, prefixCert) in frontier.OrderByDescending(x => x.Cert.MetCount))
            {
                var nextSteps = ProposeAnchoredSteps(machines, goal, prefixCert, b.AllowedActors);
                foreach (var step in nextSteps)
                {
                    if (OverBudget())
                        return new VesselTypedPlanResult(false, null, bestPartial, attempts, true, planMeter.Exhausted);

                    var combinedSteps = prefix.Steps.Concat([step]).ToArray();
                    var candidate = new VesselPath(combinedSteps, StepCount: combinedSteps.Length);
                    var key = PathKey(candidate);
                    if (!seen.Add(key))
                        continue;

                    var cert = VesselTypedCertify.Path(machines, candidate, goal, planMeter);
                    attempts++;
                    if (IsBetter(cert, bestPartial))
                        bestPartial = cert;
                    if (cert.Verdict == VesselGoalVerdict.Reached)
                        return new VesselTypedPlanResult(true, cert, bestPartial, attempts, false, cert.MeterExhausted);
                    if (cert.MeterExhausted)
                        return new VesselTypedPlanResult(false, null, bestPartial, attempts, planMeter.LocalExhausted, true);
                }
            }
        }

        return new VesselTypedPlanResult(false, null, bestPartial, attempts, false, planMeter.Exhausted);
    }

    private sealed class PlanRecordingMeter(int? maxRecordings, int maxTicks, IVesselReplayMeter? parent) : IVesselReplayMeter
    {
        public int RecordingsReserved { get; private set; }
        public int TicksReserved { get; private set; }
        public bool LocalExhausted { get; private set; }
        public bool Exhausted => LocalExhausted || (parent?.Exhausted ?? false);

        public bool TryReserve(int recordings, int ticks)
        {
            if ((maxRecordings is int mr && RecordingsReserved + recordings > mr)
                || TicksReserved + ticks > maxTicks)
            {
                LocalExhausted = true;
                return false;
            }
            if (parent is not null && !parent.TryReserve(recordings, ticks))
                return false;
            RecordingsReserved += recordings;
            TicksReserved += ticks;
            return true;
        }
    }

    private static List<VesselTimedEdit> ProposeAnchoredSteps(
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedGoal goal,
        VesselTypedPathCertificate cert,
        IReadOnlySet<int>? allowedActors)
    {
        var steps = new List<VesselTimedEdit>();
        var dedup = new HashSet<string>(StringComparer.Ordinal);

        void Add(int mi, int tick, string edit)
        {
            if (allowedActors is not null && !allowedActors.Contains(mi))
                return;
            var k = $"{mi}@{tick}:{edit}";
            if (dedup.Add(k))
                steps.Add(new VesselTimedEdit(mi, tick, edit));
        }

        foreach (var td in cert.Terms)
        {
            if (td.Status != VesselTermStatus.Unmet)
                continue;
            var trace = cert.Pressures[td.CaseIndex];
            if (trace is null)
                continue;

            var clause = goal.Cases[td.CaseIndex].Clauses[td.ClauseIndex];

            // Anchor 1 (A10): BlockedByRoom / RoomTakenByOtherKind blocking a wanted delivery into (dstM, dstC)
            foreach (var detail in trace.Details)
            {
                if (detail.Kind != VesselTypedPressureKind.RoomTakenByOtherKind)
                    continue;
                if (detail.OwnerMachine is not int om || detail.OwnerCell is not int oc
                    || detail.CompetingKindsMask is not int compMask || om < 0 || om >= machines.Count)
                    continue;

                var tm = machines[om];
                var m = tm.Template;
                // (1a) Recruit any existing spare pipe draining a competing kind out of oc
                for (var pk = 0; pk < m.Pipes.Count; pk++)
                {
                    var p = m.Pipes[pk];
                    if (p.Spare && !p.Active && p.A == oc && (tm.PipeMask[pk] & compMask) != 0)
                        Add(om, 0, $"recruit {pk}");
                }
                // (1b) Add a selective #j drain pipe from oc to an existing exterior '*' (preferred) or sink cell on om
                for (var jk = 0; jk < tm.KindCount; jk++)
                {
                    if (((compMask >> jk) & 1) == 0)
                        continue;
                    // Exterior '*' sinks first, then finite sinks with available room
                    for (var pass = 0; pass < 2; pass++)
                    {
                        for (var sink = 0; sink < m.Cap.Count; sink++)
                        {
                            if (sink == oc || m.Proxy.ContainsKey(sink))
                                continue;
                            var isExt = m.Cap[sink] is null;
                            if (pass == 0 && isExt)
                                Add(om, 0, $"add {oc}-{sink} 1 #{jk}");
                            else if (pass == 1 && !isExt && m.InitialN[sink] < m.Cap[sink]!.Value)
                                Add(om, 0, $"add {oc}-{sink} 1 #{jk}");
                        }
                    }
                }
            }

            // Anchor 2 (B05 / Contamination): Forbidden kind arrived (MaxAccepted == 0 or Max == 0 violated)
            if (clause is VesselTypedFlowTerm ft && ft.MaxAccepted is int mx && td.ObservedAmount > mx && ft.Kind is int badK)
            {
                ProposeContaminationFixes(machines, trace, ft.Machine, ft.Cell, badK, Add);
            }
            else if (clause is VesselTypedCountClause cc && cc.Max is int cmx && td.ObservedAmount > cmx && cc.Lane.Kind is int cBadK)
            {
                ProposeContaminationFixes(machines, trace, cc.Lane.Machine, cc.Lane.Ref.Index, cBadK, Add);
            }

            // Anchor 3: Wanted flow / count below minimum — propose narrowing mask or recruiting spare on matching pipes
            if (clause is VesselTypedFlowTerm wft && td.ObservedAmount < wft.MinAccepted && wft.Kind is int wantK)
            {
                ProposeDeliveryFixes(machines, wft.Machine, wft.Cell, wantK, Add);
            }
            else if (clause is VesselTypedCountClause wcc && wcc.Min is int wmn && td.ObservedAmount < wmn && wcc.Lane.Kind is int wKind)
            {
                ProposeDeliveryFixes(machines, wcc.Lane.Machine, wcc.Lane.Ref.Index, wKind, Add);
            }
        }

        return steps;
    }

    private static void ProposeContaminationFixes(
        IReadOnlyList<VesselTypedMachine> machines,
        VesselTypedPressureTrace trace,
        int targetMachine,
        int? targetCell,
        int badKind,
        Action<int, int, string> add)
    {
        // Find concrete pipes that actually delivered badKind into (targetMachine, targetCell)
        foreach (var tr in trace.TypedTransfers)
        {
            if (tr.DstOwnerMachine != targetMachine || tr.DstLocalKind != badKind)
                continue;
            if (targetCell is int tc && tr.DstOwnerCell != tc)
                continue;

            var pm = tr.PipeMachine;
            var pk = tr.Pipe;
            if (pm < 0 || pm >= machines.Count || pk < 0 || pk >= machines[pm].Template.Pipes.Count)
                continue;

            var tm = machines[pm];
            // Audit Agy H4: map badKind from DstOwnerMachine's local coords back to PipeMachine's local kind coordinate!
            var pipeLocalBadK = ResolvePipeLocalKindForDst(tm, pk, tr.SignedFlow >= 0 ? tm.Template.Pipes[pk].B : tm.Template.Pipes[pk].A, badKind);
            if (pipeLocalBadK < 0 || pipeLocalBadK >= tm.KindCount)
                continue;

            var curMask = tm.PipeMask[pk];
            // Never emit an empty mask (Vote 6B / Agy-Codex guard!): narrow only if at least one kind remains!
            var narrowed = curMask & ~(1 << pipeLocalBadK);
            if (narrowed != 0 && narrowed != curMask)
                add(pm, 0, $"mask {pk} {VesselTypedText.FormatMask(narrowed, tm.KindCount)}");
            // Also propose singleton masks for each other kind j != pipeLocalBadK
            for (var jk = 0; jk < tm.KindCount; jk++)
            {
                if (jk != pipeLocalBadK && ((curMask >> jk) & 1) != 0)
                    add(pm, 0, $"mask {pk} #{jk}");
            }
            // And if an alternate pipe already leaves the same source cell, propose masking it to #pipeLocalBadK (B05 reject diverter!)
            var srcCell = tm.Template.Pipes[pk].A;
            for (var opk = 0; opk < tm.Template.Pipes.Count; opk++)
            {
                if (opk == pk) continue;
                var op = tm.Template.Pipes[opk];
                if (op.A == srcCell)
                {
                    if (op.Spare && !op.Active)
                        add(pm, 0, $"recruit {opk}");
                    if (tm.PipeMask[opk] != (1 << pipeLocalBadK))
                        add(pm, 0, $"mask {opk} #{pipeLocalBadK}");
                }
            }
        }
    }

    private static int ResolvePipeLocalKindForDst(VesselTypedMachine pipeMachine, int pipeIdx, int localDstCell, int dstOwnerKind)
    {
        if (!pipeMachine.Template.Proxy.ContainsKey(localDstCell))
            return dstOwnerKind;
        if (!pipeMachine.ProxyKindMaps.TryGetValue(localDstCell, out var map))
            return dstOwnerKind;
        for (var pk = 0; pk < map.Length; pk++)
            if (map[pk] == dstOwnerKind) return pk;
        return -1;
    }

    private static void ProposeDeliveryFixes(
        IReadOnlyList<VesselTypedMachine> machines,
        int targetMachine,
        int? targetCell,
        int wantKind,
        Action<int, int, string> add)
    {
        if (targetMachine < 0 || targetMachine >= machines.Count)
            return;
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var tm = machines[mi];
            var m = tm.Template;
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                var matches = false;
                var pipeLocalWant = wantKind;
                if (mi == targetMachine && !m.Proxy.ContainsKey(p.B))
                {
                    matches = targetCell is null || p.B == targetCell.Value;
                }
                else if (m.Proxy.TryGetValue(p.B, out var ep) && !ep.Formal && ep.Peer == targetMachine)
                {
                    var peer = machines[targetMachine].Template;
                    if (ep.Lane >= 0 && ep.Lane < peer.Port.Count && peer.Port[ep.Lane].Kind == VesselRefKind.Cell
                        && (targetCell is null || peer.Port[ep.Lane].Index == targetCell.Value))
                    {
                        matches = true;
                        pipeLocalWant = ResolvePipeLocalKindForDst(tm, pk, p.B, wantKind);
                    }
                }
                if (!matches || pipeLocalWant < 0 || pipeLocalWant >= tm.KindCount)
                    continue;
                if (p.Spare && !p.Active)
                    add(mi, 0, $"recruit {pk}");
                if (tm.PipeMask[pk] != (1 << pipeLocalWant))
                    add(mi, 0, $"mask {pk} #{pipeLocalWant}");
            }
        }
    }

    private static bool IsBetter(VesselTypedPathCertificate cand, VesselTypedPathCertificate best)
    {
        if (cand.Verdict == VesselGoalVerdict.Reached && best.Verdict != VesselGoalVerdict.Reached)
            return true;
        if (cand.Refusal != VesselTraceRefusalKind.None && best.Refusal == VesselTraceRefusalKind.None)
            return false;
        return cand.MetCount > best.MetCount;
    }

    private static string PathKey(VesselPath p) =>
        string.Join("|", p.Steps.Select(s => $"{s.MachineIndex}@{s.AtTick}:{s.Edit}"));
}
