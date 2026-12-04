using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Result of bounded anchor-driven W-identity planning/repair.</summary>
public sealed record VesselIdPlanResult(
    bool Found,
    VesselIdPathCertificate? WinningCertificate,
    VesselIdPathCertificate? BestPartial,
    int Attempts,
    bool BudgetExhausted,
    bool MeterExhausted,
    int DroppedByMaxSteps = 0);

/// <summary>Bounded buried-parcel &amp; head-block planner for W-identity (Vote 5A).
/// Supports BOTH existing-pipe/spare staging (preferred) AND licensed <c>retarget</c>/<c>add</c> staging,
/// strictly using <c>@(t0+d+1)</c> switch timing (edits apply BEFORE tick t!), closing ALL active extraction
/// doors during staging, resolving cross-machine proxy targets, protecting tracked blockers from erasing
/// <c>Bag</c>/<c>*</c> cells, and wrapping every replay in <c>PlanRecordingMeter</c>.</summary>
public static class VesselIdPlanner
{
    public const int MaxBuriedDepth = 4;
    public const int MaxStagingCells = 3;
    public const int MaxCandidatesPerAnchor = 18;

    public static VesselIdPlanResult Plan(
        IReadOnlyList<VesselIdMachine> machines,
        VesselIdGoal goal,
        VesselPlanBudget? budget = null,
        IVesselReplayMeter? meter = null)
    {
        // Audit Claude H4: default MaxSteps = 6 so Family 1 preferred spare staging fits inside default budget!
        var b = budget ?? new VesselPlanBudget(MaxSteps: 6, MaxForks: 48, MaxRecordings: 96);
        var planMeter = new PlanRecordingMeter(b.MaxRecordings, b.MaxExecutedTicks, meter);
        var attempts = 0;

        bool OverBudget() => attempts >= b.MaxForks || planMeter.Exhausted;

        // 0. Always certify empty baseline first
        var baseline = VesselIdCertify.Path(machines, VesselPath.Empty, goal, planMeter);
        attempts++;
        if (baseline.Verdict == VesselGoalVerdict.Reached)
            return new VesselIdPlanResult(true, baseline, baseline, attempts, false, baseline.MeterExhausted);
        if (baseline.MeterExhausted)
            return new VesselIdPlanResult(false, null, baseline, attempts, planMeter.LocalExhausted, true);

        var bestPartial = baseline;
        var seen = new HashSet<string>(StringComparer.Ordinal) { "" };

        // Collect all positive ParcelIds protected by any ParcelAt/ParcelDelivered/Order clause so blockers aren't erased!
        var protectedIds = CollectProtectedParcelIds(goal);

        var (candidates, droppedByMaxSteps) = ProposeAnchoredPaths(machines, goal, baseline, protectedIds, b.AllowedActors, b.MaxSteps);
        foreach (var cand in candidates)
        {
            if (OverBudget())
                return new VesselIdPlanResult(false, null, bestPartial, attempts, true, planMeter.Exhausted, droppedByMaxSteps);

            var key = PathKey(cand);
            if (!seen.Add(key)) continue;

            var cert = VesselIdCertify.Path(machines, cand, goal, planMeter);
            attempts++;
            if (IsBetter(cert, bestPartial)) bestPartial = cert;
            if (cert.Verdict == VesselGoalVerdict.Reached)
                return new VesselIdPlanResult(true, cert, bestPartial, attempts, false, cert.MeterExhausted, droppedByMaxSteps);
            if (cert.MeterExhausted)
                return new VesselIdPlanResult(false, null, bestPartial, attempts, planMeter.LocalExhausted, true, droppedByMaxSteps);
        }

        return new VesselIdPlanResult(false, null, bestPartial, attempts, false, planMeter.Exhausted, droppedByMaxSteps);
    }

    private static (List<VesselPath> Paths, int DroppedByMaxSteps) ProposeAnchoredPaths(
        IReadOnlyList<VesselIdMachine> machines,
        VesselIdGoal goal,
        VesselIdPathCertificate baseline,
        HashSet<int> protectedIds,
        IReadOnlySet<int>? allowedActors,
        int maxSteps)
    {
        var paths = new List<VesselPath>();
        var dedup = new HashSet<string>(StringComparer.Ordinal);
        var dropped = 0;

        void AddPath(IReadOnlyList<VesselTimedEdit> steps)
        {
            if (steps.Count == 0) return;
            if (steps.Count > maxSteps) { dropped++; return; }
            if (allowedActors is not null && steps.Any(s => !allowedActors.Contains(s.MachineIndex))) return;
            var p = new VesselPath(steps.ToArray(), StepCount: steps.Count);
            if (dedup.Add(PathKey(p)))
                paths.Add(p);
        }

        var unmetCases = new HashSet<int>();
        foreach (var td in baseline.Terms)
            if (td.Status == VesselTermStatus.Unmet)
                unmetCases.Add(td.CaseIndex);

        foreach (var td in baseline.Terms)
        {
            var isUnmetTerm = td.Status == VesselTermStatus.Unmet;
            var isBuriedGoalInUnmetCase = !isUnmetTerm && unmetCases.Contains(td.CaseIndex);
            if (!isUnmetTerm && !isBuriedGoalInUnmetCase) continue;
            var trace = baseline.Pressures[td.CaseIndex];
            if (trace is null || trace.IdSnapshots.Count == 0) continue;

            var gc = goal.Cases[td.CaseIndex];
            var clause = gc.Clauses[td.ClauseIndex];
            var addedForAnchor = 0;

            void AddAnchored(IReadOnlyList<VesselTimedEdit> steps)
            {
                if (addedForAnchor >= MaxCandidatesPerAnchor) return;
                var beforeCount = paths.Count;
                AddPath(steps);
                if (paths.Count > beforeCount) addedForAnchor++;
            }

            // Anchor A (Distinct-kind HeadBlocked): clear blocking kind bk from (om, oc) to a staging cell!
            if (isUnmetTerm)
            {
                foreach (var d in trace.IdentityDetails)
                {
                    if (d.Kind != VesselIdPressureKind.HeadBlocked
                        || d.OwnerMachine is not int om || d.OwnerCell is not int oc
                        || d.BlockingKind is not int bk || om < 0 || om >= machines.Count)
                        continue;

                    var blockerProtected = d.BlockingParcelId is int bp && protectedIds.Contains(bp);
                    var im = machines[om];
                    var m = im.Typed.Template;

                    // Prefer recruiting an existing spare pipe admitting bk out of oc
                    for (var pk = 0; pk < m.Pipes.Count; pk++)
                    {
                        var p = m.Pipes[pk];
                        if (p.Spare && !p.Active && p.A == oc && ((im.Typed.PipeMask[pk] >> bk) & 1) != 0)
                        {
                            if (blockerProtected && !IsIdentityPreservingCell(im, p.B)) continue;
                            AddAnchored([new VesselTimedEdit(om, 0, $"recruit {pk}")]);
                        }
                    }

                    // Fallback: add selective #bk drain pipe to an available staging cell
                    var targetCell = ExtractTargetCell(clause, om);
                    foreach (var stage in FindStagingCells(im, oc, targetCell, requiredRoom: 1, requireNonErasing: blockerProtected))
                        AddAnchored([new VesselTimedEdit(om, 0, $"add {oc}-{stage} 1 #{bk}")]);
                }
            }

            // Anchor B (Buried Target Parcel at depth d >= 1 in Lifo/Fifo cell, at t=0 or earliest buried tick!):
            int? targetId = clause switch
            {
                VesselIdParcelAtClause pa when pa.Present => pa.ParcelId,
                VesselIdParcelDeliveredClause pd when pd.Expected => pd.ParcelId,
                _ => null
            };
            int? targetMachine = clause switch
            {
                VesselIdParcelAtClause pa => pa.Machine,
                VesselIdParcelDeliveredClause pd => pd.Machine,
                _ => null
            };
            int? targetCellOpt = clause switch
            {
                VesselIdParcelAtClause pa => pa.Cell,
                VesselIdParcelDeliveredClause pd => pd.Cell,
                _ => null
            };

            if (targetId is int tid && targetMachine is int tmIdx && tmIdx >= 0 && tmIdx < machines.Count)
            {
                var loc = LocateEarliestBuried(trace, tid);
                if (loc is { Depth: >= 1 and <= MaxBuriedDepth } buried)
                {
                    var om = buried.Machine;
                    var oc = buried.Cell;
                    var depth = buried.Depth;
                    var stageTick = buried.AtTick;
                    var switchTick = stageTick + depth + 1; // Exact @(t0+d+1) timing!
                    if (switchTick > goal.Ticks) continue;

                    var im = machines[om];
                    var m = im.Typed.Template;
                    var blockersProtected = buried.BlockerIds.Any(id => id > 0 && protectedIds.Contains(id));

                    // Resolve local destination cell on om (supports BOTH same-machine AND cross-machine via bound proxy!)
                    int? localDstCell = ResolveLocalTargetCell(trace.IdSnapshots[stageTick], om, tmIdx, targetCellOpt);
                    if (localDstCell is not int dstC) continue;

                    // Find ALL existing extraction pipes oc -> dstC on om
                    var extractPipes = new List<int>();
                    for (var pk = 0; pk < m.Pipes.Count; pk++)
                        if (m.Pipes[pk].A == oc && m.Pipes[pk].B == dstC)
                            extractPipes.Add(pk);

                    // Count probe-added pipes on om at stageTick so Family 2b pipe indices stay exact (Claude M7)
                    var probeAddedAtStage = gc.Probe.Count(e =>
                    {
                        if (e.MachineIndex != om || e.AtTick > stageTick) return false;
                        var toks = (e.Edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                        return toks.Length > 0 && toks[0] is "add" or "spare";
                    });

                    // Family 1 (Preferred): existing staging spare / gated pipes leaving oc -> staging cell
                    var stagedUsed = 0;
                    for (var pk = 0; pk < m.Pipes.Count && stagedUsed < MaxStagingCells; pk++)
                    {
                        var p = m.Pipes[pk];
                        if (p.A != oc || p.B == dstC) continue;
                        if (m.Proxy.ContainsKey(p.B)) continue;
                        var isExt = m.Cap[p.B] is null;
                        if (isExt)
                        {
                            if (blockersProtected) continue;
                        }
                        else if (!HasRoom(im, p.B, depth)) continue;
                        if (blockersProtected && !IsIdentityPreservingCell(im, p.B)) continue;
                        if (!p.Spare && p.Gates.Count == 0) continue;

                        stagedUsed++;
                        var steps = new List<VesselTimedEdit>();
                        // Audit Claude L3 / Agy H5: cut EVERY active extraction pipe (even already-recruited spares!)
                        foreach (var epk in extractPipes)
                            if (m.Pipes[epk].Active)
                                steps.Add(new VesselTimedEdit(om, stageTick, $"cut {epk}"));
                        if (p.Width > 1)
                            steps.Add(new VesselTimedEdit(om, stageTick, $"width {pk} 1"));
                        if (p.Spare)
                            steps.Add(new VesselTimedEdit(om, stageTick, $"recruit {pk}"));
                        else
                            steps.Add(new VesselTimedEdit(om, stageTick, $"ungate {pk}"));
                        steps.Add(new VesselTimedEdit(om, switchTick, $"cut {pk}"));

                        // Open extraction at switchTick
                        var inactiveSpareExt = extractPipes.Where(epk => m.Pipes[epk].Spare && !m.Pipes[epk].Active).ToList();
                        if (inactiveSpareExt.Count > 0)
                            steps.Add(new VesselTimedEdit(om, switchTick, $"recruit {inactiveSpareExt[0]}"));
                        else
                            steps.Add(new VesselTimedEdit(om, switchTick, $"add {oc}-{dstC} 1"));

                        AddAnchored(steps);
                    }

                    // Family 2 (Licensed retarget / add fallback): use up to MaxStagingCells available staging cells
                    var stages = FindStagingCells(im, oc, dstC, requiredRoom: depth, requireNonErasing: blockersProtected);
                    var activeExtracts = extractPipes.Where(epk => m.Pipes[epk].Active).ToList();
                    foreach (var stage in stages)
                    {
                        if (activeExtracts.Count > 0)
                        {
                            // 2a: Retarget primary active extraction pipe AND cut any secondary active extraction pipes!
                            var primary = activeExtracts[0];
                            var ep = m.Pipes[primary];
                            var steps = new List<VesselTimedEdit>();
                            for (var ei = 1; ei < activeExtracts.Count; ei++)
                                steps.Add(new VesselTimedEdit(om, stageTick, $"cut {activeExtracts[ei]}"));
                            if (ep.Width > 1)
                                steps.Add(new VesselTimedEdit(om, stageTick, $"width {primary} 1"));
                            steps.Add(new VesselTimedEdit(om, stageTick, $"retarget {primary} {oc}-{stage}"));
                            steps.Add(new VesselTimedEdit(om, switchTick, $"retarget {primary} {oc}-{dstC}"));
                            AddAnchored(steps);
                        }
                        else
                        {
                            // 2b: No active extraction pipe -> add staging at @stageTick, cut staging & add extraction at @switchTick
                            var newStageIdx = m.Pipes.Count + probeAddedAtStage;
                            AddAnchored([
                                new VesselTimedEdit(om, stageTick, $"add {oc}-{stage} 1"),
                                new VesselTimedEdit(om, switchTick, $"cut {newStageIdx}"),
                                new VesselTimedEdit(om, switchTick, $"add {oc}-{dstC} 1")
                            ]);
                        }
                    }
                }
            }
        }

        return (paths, dropped);
    }

    private readonly record struct BuriedLocation(int AtTick, int Machine, int Cell, int Depth, List<int> BlockerIds);

    private static BuriedLocation? LocateEarliestBuried(VesselIdPressureTrace trace, int parcelId)
    {
        for (var t = 0; t < trace.IdSnapshots.Count; t++)
        {
            var loc = LocateParcelInSnapshot(trace.IdSnapshots[t], t, parcelId);
            if (loc is { Depth: >= 1 })
                return loc;
        }
        return null;
    }

    private static BuriedLocation? LocateParcelInSnapshot(VesselIdTickSnapshot snap, int tick, int parcelId)
    {
        for (var mi = 0; mi < snap.States.Count; mi++)
        {
            var st = snap.States[mi];
            for (var ci = 0; ci < st.Parcels.Length; ci++)
            {
                var disc = snap.Disciplines[mi][ci];
                if (disc == VesselCellDiscipline.Bag) continue;
                var list = st.Parcels[ci];
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i].Id != parcelId) continue;
                    var depth = disc == VesselCellDiscipline.Fifo ? i : list.Count - 1 - i;
                    var blockers = new List<int>(depth);
                    for (var b = 0; b < depth; b++)
                    {
                        var bi = disc == VesselCellDiscipline.Fifo ? b : list.Count - 1 - b;
                        blockers.Add(list[bi].Id);
                    }
                    return new BuriedLocation(tick, mi, ci, depth, blockers);
                }
            }
        }
        return null;
    }

    /// <summary>Audit Claude M6: resolves the local cell on <paramref name="ownerMachine"/> corresponding to
    /// target <c>(targetMachine, targetCell)</c>, either directly when same-machine or via a bound proxy!</summary>
    private static int? ResolveLocalTargetCell(VesselIdTickSnapshot snap, int ownerMachine, int targetMachine, int? targetCell)
    {
        if (ownerMachine == targetMachine)
            return targetCell;
        if (ownerMachine < 0 || ownerMachine >= snap.Topology.Count)
            return null;
        var topo = snap.Topology[ownerMachine];
        foreach (var (localCell, resolved) in topo.ResolvedProxyOwners)
        {
            if (resolved is { } pair && pair.OwnerMachine == targetMachine
                && (targetCell is null || pair.OwnerCell == targetCell.Value))
            {
                return localCell;
            }
        }
        return null;
    }

    private static List<int> FindStagingCells(
        VesselIdMachine im,
        int sourceCell,
        int? forbiddenTargetCell,
        int requiredRoom,
        bool requireNonErasing)
    {
        var m = im.Typed.Template;
        var ordered = new List<int>();
        var bags = new List<int>();
        var exts = new List<int>();

        for (var ci = 0; ci < m.Cap.Count; ci++)
        {
            if (ci == sourceCell || ci == forbiddenTargetCell || m.Proxy.ContainsKey(ci)) continue;
            if (m.Cap[ci] is null)
            {
                if (!requireNonErasing) exts.Add(ci);
                continue;
            }
            if (!HasRoom(im, ci, requiredRoom)) continue;
            if (im.CellDisciplines[ci] != VesselCellDiscipline.Bag) ordered.Add(ci);
            else if (!requireNonErasing) bags.Add(ci);
        }

        return ordered.Concat(bags).Concat(exts).Take(MaxStagingCells).ToList();
    }

    private static bool IsIdentityPreservingCell(VesselIdMachine im, int cell) =>
        cell >= 0 && cell < im.Typed.Template.Cap.Count
        && !im.Typed.Template.Proxy.ContainsKey(cell)
        && im.Typed.Template.Cap[cell] is not null
        && im.CellDisciplines[cell] != VesselCellDiscipline.Bag;

    private static bool HasRoom(VesselIdMachine im, int cell, int needed) =>
        cell >= 0 && cell < im.Typed.Template.Cap.Count
        && im.Typed.Template.Cap[cell] is int cap
        && (cap - im.Typed.Template.InitialN[cell]) >= needed;

    private static int? ExtractTargetCell(VesselIdClause clause, int om) => clause switch
    {
        VesselIdParcelAtClause pa when pa.Machine == om => pa.Cell,
        VesselIdParcelDeliveredClause pd when pd.Machine == om => pd.Cell,
        VesselIdTypedClause { Inner: VesselTypedFlowTerm ft } when ft.Machine == om => ft.Cell,
        VesselIdTypedClause { Inner: VesselTypedCountClause cc } when cc.Lane.Machine == om => cc.Lane.Ref.Index,
        _ => null
    };

    private static HashSet<int> CollectProtectedParcelIds(VesselIdGoal goal)
    {
        var ids = new HashSet<int>();
        foreach (var gc in goal.Cases)
        {
            foreach (var cl in gc.Clauses)
            {
                if (cl is VesselIdParcelAtClause { Present: true } pa) ids.Add(pa.ParcelId);
                else if (cl is VesselIdParcelDeliveredClause { Expected: true } pd) ids.Add(pd.ParcelId);
                else if (cl is VesselIdOrderClause oc)
                {
                    foreach (var eid in oc.ExpectedParcelIds)
                        if (eid > 0) ids.Add(eid);
                }
            }
        }
        return ids;
    }

    private static bool IsBetter(VesselIdPathCertificate cand, VesselIdPathCertificate best)
    {
        if (cand.Verdict == VesselGoalVerdict.Reached && best.Verdict != VesselGoalVerdict.Reached) return true;
        if (cand.Refusal != VesselTraceRefusalKind.None && best.Refusal == VesselTraceRefusalKind.None) return false;
        return cand.MetCount > best.MetCount;
    }

    private static string PathKey(VesselPath p) =>
        string.Join("|", p.Steps.Select(s => $"{s.MachineIndex}@{s.AtTick}:{s.Edit}"));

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
}
