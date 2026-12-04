using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>Hard integer search limits charged BEFORE each fork execution (pure integer arithmetic, zero exponential bloat).</summary>
public sealed record VesselPlanBudget(
    int MaxSteps = 4,
    int MaxEditCost = 8,
    int MaxSubgoalDepth = 3,
    int MaxForks = 128,
    int MaxExecutedTicks = 2048,
    int MaxBindingsPerAnchor = 16,
    int MaxResults = 8,
    IReadOnlySet<int>? AllowedActors = null,
    int? MaxRecordings = null)
{
    public const int AbsoluteMaxSteps = 8;
    public const int AbsoluteMaxEditCost = 16;
    public const int AbsoluteMaxSubgoalDepth = 4;
    public const int AbsoluteMaxForks = 512;
    public const int AbsoluteMaxExecutedTicks = 8192;
    public const int AbsoluteMaxBindingsPerAnchor = 64;
    public const int AbsoluteMaxResults = 32;
    public const int AbsoluteMaxRecordings = 16384;

    public string? Problem()
    {
        if (MaxSteps < 1 || MaxSteps > AbsoluteMaxSteps) return $"MaxSteps {MaxSteps} outside [1, {AbsoluteMaxSteps}]";
        if (MaxEditCost < 1 || MaxEditCost > AbsoluteMaxEditCost) return $"MaxEditCost {MaxEditCost} outside [1, {AbsoluteMaxEditCost}]";
        if (MaxSubgoalDepth < 0 || MaxSubgoalDepth > AbsoluteMaxSubgoalDepth) return $"MaxSubgoalDepth {MaxSubgoalDepth} outside [0, {AbsoluteMaxSubgoalDepth}]";
        if (MaxForks < 1 || MaxForks > AbsoluteMaxForks) return $"MaxForks {MaxForks} outside [1, {AbsoluteMaxForks}]";
        if (MaxExecutedTicks < 1 || MaxExecutedTicks > AbsoluteMaxExecutedTicks) return $"MaxExecutedTicks {MaxExecutedTicks} outside [1, {AbsoluteMaxExecutedTicks}]";
        if (MaxBindingsPerAnchor < 1 || MaxBindingsPerAnchor > AbsoluteMaxBindingsPerAnchor) return $"MaxBindingsPerAnchor {MaxBindingsPerAnchor} outside [1, {AbsoluteMaxBindingsPerAnchor}]";
        if (MaxResults < 1 || MaxResults > AbsoluteMaxResults) return $"MaxResults {MaxResults} outside [1, {AbsoluteMaxResults}]";
        if (MaxRecordings is int mr && (mr < 1 || mr > AbsoluteMaxRecordings)) return $"MaxRecordings {mr} outside [1, {AbsoluteMaxRecordings}]";
        return null;
    }

    public static VesselPlanBudget DefaultLive(IReadOnlySet<int>? actors = null) =>
        new(MaxSteps: 4, MaxEditCost: 6, MaxSubgoalDepth: 3, MaxForks: 128, MaxExecutedTicks: 2048, MaxBindingsPerAnchor: 16, MaxResults: 8, AllowedActors: actors);

    public static VesselPlanBudget DefaultRepair(IReadOnlySet<int>? actors = null) =>
        new(MaxSteps: 5, MaxEditCost: 8, MaxSubgoalDepth: 2, MaxForks: 256, MaxExecutedTicks: 4096, MaxBindingsPerAnchor: 24, MaxResults: 8, AllowedActors: actors);

    public static VesselPlanBudget DefaultStaged(IReadOnlySet<int>? actors = null) =>
        new(MaxSteps: 6, MaxEditCost: 12, MaxSubgoalDepth: 2, MaxForks: 128, MaxExecutedTicks: 2048, MaxBindingsPerAnchor: 18, MaxResults: 8, AllowedActors: actors);
}

public readonly record struct VesselSubgoalKey(VesselPressureKind Kind, int Machine, VesselRef Ref, int WantMask);

public enum VesselPlanOutcome
{
    Certified,
    Unresolved,
    Refused
}

public enum VesselPlanCause
{
    None,
    AlreadyReached,
    BudgetExhausted,
    DepthExceeded,
    NoLegalAction,
    Cycle,
    OutsideActorScope,
    GoalUnobservable,
    GoalRefused,
    InvalidBudget
}

public sealed record VesselPlanNode(
    int Id,
    int? ParentId,
    VesselPath Path,
    VesselGoalVerdict Verdict,
    VesselPressure? Blocking,
    VesselSubgoalKey? Spawned,
    VesselPlanCause Cause,
    int MetCount,
    int UnmetCount);

/// <summary>Read-only observer invoked after every <see cref="VesselCertify.Path"/> fork during planning (M2 lazy write-back seam).</summary>
public interface IVesselCertificateObserver
{
    void Observed(VesselPathCertificate cert, VesselSkeletonBinding? lastBinding);
}

/// <summary>Result of bounded state-to-goal or repair planning.
/// Retains <paramref name="MinimalClass"/> on certification, <paramref name="MinimalityUnproved"/>
/// when budget truncated search before exhausting the winning layer, and <paramref name="BestPartial"/>
/// for honest partial-progress visibility when a full solution is out of reach.</summary>
public sealed record VesselPlanResult(
    VesselPlanOutcome Outcome,
    VesselPlanCause Cause,
    IReadOnlyList<VesselPathCertificate> MinimalClass,
    bool MinimalityUnproved,
    VesselPathCertificate? BestPartial,
    IReadOnlyList<VesselPlanNode> Trace,
    int ForksUsed,
    int TicksExecuted,
    VesselPlanBudget Budget,
    int RecordingsUsed = 0)
{
    public int DroppedByMaxSteps { get; init; }
}

/// <summary>External, bounded, cost-layered subgoal planner (Axiom 1: proposes outside Core,
/// certifies every fork through <see cref="VesselCertify.Path"/>).</summary>
public static class VesselPlanner
{
    private sealed class PlanReplayMeter(int? maxRecordings, IVesselReplayMeter? inner = null) : IVesselReplayMeter
    {
        private int _localReserved;
        private int _localTicks;
        private bool _localExhausted;

        public int RecordingsReserved => inner is not null ? inner.RecordingsReserved : _localReserved;
        public int TicksReserved => inner is not null ? inner.TicksReserved : _localTicks;
        public bool Exhausted => _localExhausted || (inner?.Exhausted ?? false);

        public bool TryReserve(int recordings, int ticks)
        {
            if (recordings < 0 || ticks < 0)
            {
                _localExhausted = true;
                return false;
            }
            var addRec = (long)_localReserved + recordings;
            var addTicks = (long)_localTicks + (long)recordings * (ticks > 0 ? ticks : 1);
            if (addRec > int.MaxValue || addTicks > int.MaxValue)
            {
                _localExhausted = true;
                return false;
            }
            if (maxRecordings is int cap && addRec > cap)
            {
                _localExhausted = true;
                return false;
            }
            if (inner is not null && !inner.TryReserve(recordings, ticks))
            {
                _localExhausted = true;
                return false;
            }
            _localReserved = (int)addRec;
            _localTicks = (int)addTicks;
            return true;
        }
    }

    private sealed class SharedCounters
    {
        public int ForksUsed;
        public int TicksExecuted;
        public int NextNodeId;
        public bool BudgetHit;
        public bool SawCycle;
        public bool SawOutsideActor;
        public readonly List<VesselPlanNode> Trace = [];

        public bool TryCharge(VesselPlanBudget budget, int cases, int ticks)
        {
            var addForks = cases > 0 ? cases : 1;
            var addTicks = addForks * (ticks > 0 ? ticks : 1);
            if (ForksUsed + addForks > budget.MaxForks || TicksExecuted + addTicks > budget.MaxExecutedTicks)
            {
                BudgetHit = true;
                return false;
            }
            ForksUsed += addForks;
            TicksExecuted += addTicks;
            return true;
        }
    }

    private static bool IsBindingAllowed(VesselSkeletonBinding binding, VesselRegime regime, VesselPlanBudget budget)
    {
        if (binding.Edits.Count == 0 || binding.StepWeight < 1)
            return false;
        foreach (var e in binding.Edits)
        {
            if (VesselCertify.IsFiatAction(e.Edit))
                return false;
            var cls = VesselSkeletons.ClassifyVerb(e.Edit);
            if (!VesselSkeletons.IsAllowedInRegime(cls, regime))
                return false;
            if (regime == VesselRegime.Live && e.AtTick < 1)
                return false;
            if (regime == VesselRegime.Repair && e.AtTick != 0)
                return false;
            if (regime == VesselRegime.Staged && e.AtTick < 0)
                return false;
            if (budget.AllowedActors is not null && !budget.AllowedActors.Contains(e.MachineIndex))
                return false;
        }
        return true;
    }

    private readonly record struct FrontierEntry(int NodeId, VesselPath Path, VesselPathCertificate Cert);

    public static VesselPlanResult Plan(
        IReadOnlyList<VesselMachine> machines,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        VesselPlanBudget? budget = null,
        IVesselBindingSource? bindingSource = null,
        VesselAssembly? assembly = null,
        IVesselCertificateObserver? observer = null,
        IVesselReplayMeter? meter = null)
    {
        var b = budget ?? regime switch
        {
            VesselRegime.Live => VesselPlanBudget.DefaultLive(),
            VesselRegime.Repair => VesselPlanBudget.DefaultRepair(),
            VesselRegime.Staged => VesselPlanBudget.DefaultStaged(),
            _ => VesselPlanBudget.DefaultRepair()
        };
        if (b.Problem() is not null)
        {
            return new VesselPlanResult(
                VesselPlanOutcome.Refused, VesselPlanCause.InvalidBudget,
                [], false, null, [], 0, 0, b, 0);
        }

        // Enforce BOTH budget.MaxRecordings AND any caller-supplied meter at every reservation!
        IVesselReplayMeter activeMeter = (meter, b.MaxRecordings) switch
        {
            (null, _) => new PlanReplayMeter(b.MaxRecordings),
            (not null, null) => meter,
            (not null, int cap) => new PlanReplayMeter(cap, meter)
        };
        var source = bindingSource ?? new VesselStaticBindingSource(activeMeter);
        IVesselReplayMeter? savedStaticMeter = null;
        var swappedStaticMeter = false;
        if (bindingSource is VesselStaticBindingSource staticSrc)
        {
            savedStaticMeter = staticSrc.Meter;
            staticSrc.Meter = activeMeter;
            swappedStaticMeter = true;
        }
        try
        {
            var counters = new SharedCounters();
            var ancestors = new HashSet<VesselSubgoalKey>();
            return PlanCore(machines, goal, regime, b, source, assembly, counters, ancestors, subDepth: 0, parentNodeId: null, observer, activeMeter);
        }
        finally
        {
            if (swappedStaticMeter && bindingSource is VesselStaticBindingSource staticSrcRestore)
                staticSrcRestore.Meter = savedStaticMeter;
        }
    }

    private static VesselPlanResult PlanCore(
        IReadOnlyList<VesselMachine> machines,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        VesselPlanBudget budget,
        IVesselBindingSource source,
        VesselAssembly? assembly,
        SharedCounters counters,
        HashSet<VesselSubgoalKey> ancestors,
        int subDepth,
        int? parentNodeId,
        IVesselCertificateObserver? observer,
        IVesselReplayMeter meter)
    {
        // Charge and certify baseline (empty path)
        if (!counters.TryCharge(budget, goal.Cases.Count, goal.Ticks))
        {
            return new VesselPlanResult(
                VesselPlanOutcome.Unresolved, VesselPlanCause.BudgetExhausted,
                [], true, null, counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved);
        }

        var c0 = VesselCertify.Path(machines, VesselPath.Empty, goal, assembly, meter);
        observer?.Observed(c0, null);
        if (c0.MeterExhausted || meter.Exhausted)
        {
            counters.BudgetHit = true;
            return new VesselPlanResult(
                VesselPlanOutcome.Unresolved, VesselPlanCause.BudgetExhausted,
                [], true, null, counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved);
        }

        var rootId = counters.NextNodeId++;
        var rootBlocking = FirstBlockingPressure(c0);

        if (c0.Verdict == VesselGoalVerdict.Reached)
        {
            counters.Trace.Add(new VesselPlanNode(rootId, parentNodeId, VesselPath.Empty, c0.Verdict, null, null, VesselPlanCause.AlreadyReached, c0.Goal.MetCount, c0.Goal.UnmetCount));
            return new VesselPlanResult(
                VesselPlanOutcome.Certified, VesselPlanCause.AlreadyReached,
                [c0], false, null, counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved);
        }

        // Check for malformed goal or unobservable absent roles before expanding search
        if (c0.Refusal is VesselTraceRefusalKind.OutOfHorizon)
        {
            counters.Trace.Add(new VesselPlanNode(rootId, parentNodeId, VesselPath.Empty, c0.Verdict, rootBlocking, null, VesselPlanCause.GoalRefused, c0.Goal.MetCount, c0.Goal.UnmetCount));
            return new VesselPlanResult(
                VesselPlanOutcome.Refused, VesselPlanCause.GoalRefused,
                [], false, null, counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved);
        }

        var allAbsent = c0.Goal.Terms.Count > 0 && c0.Goal.Terms.All(t => t.Status == VesselTermStatus.AbsentRole);
        if (allAbsent)
        {
            counters.Trace.Add(new VesselPlanNode(rootId, parentNodeId, VesselPath.Empty, c0.Verdict, rootBlocking, null, VesselPlanCause.GoalUnobservable, c0.Goal.MetCount, c0.Goal.UnmetCount));
            return new VesselPlanResult(
                VesselPlanOutcome.Unresolved, VesselPlanCause.GoalUnobservable,
                [], false, null, counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved);
        }

        // Contested taker at baseline: report OutsideActorScope when either competing machine is outside allowed actors
        if (rootBlocking is { Kind: VesselPressureKind.SkippedContested } contested)
        {
            var outside = budget.AllowedActors is not null
                && (!budget.AllowedActors.Contains(contested.Machine)
                    || (contested.RivalMachine is int rm && !budget.AllowedActors.Contains(rm)));
            var cause = outside ? VesselPlanCause.OutsideActorScope : VesselPlanCause.NoLegalAction;
            if (outside) counters.SawOutsideActor = true;
            counters.Trace.Add(new VesselPlanNode(rootId, parentNodeId, VesselPath.Empty, c0.Verdict, contested, null, cause, c0.Goal.MetCount, c0.Goal.UnmetCount));
            return new VesselPlanResult(
                VesselPlanOutcome.Unresolved, cause,
                [], false, null, counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved);
        }

        counters.Trace.Add(new VesselPlanNode(rootId, parentNodeId, VesselPath.Empty, c0.Verdict, rootBlocking, null, VesselPlanCause.None, c0.Goal.MetCount, c0.Goal.UnmetCount));

        // Cost-layered frontier buckets indexed by EditCount [0 .. budget.MaxEditCost]
        var buckets = new List<FrontierEntry>[budget.MaxEditCost + 1];
        for (var i = 0; i < buckets.Length; i++)
            buckets[i] = [];
        buckets[0].Add(new FrontierEntry(rootId, VesselPath.Empty, c0));

        var visited = new HashSet<string>(StringComparer.Ordinal) { CanonicalPathKey(VesselPath.Empty) };
        var winningCost = int.MaxValue;
        var winners = new List<VesselPathCertificate>();
        var winnerKeys = new HashSet<string>(StringComparer.Ordinal);
        VesselPathCertificate? bestPartial = c0.Goal.MetCount > 0 ? c0 : null;
        var bestPartialMet = c0.Goal.MetCount;
        var bestPartialBlocks = BlockingPressuresOf(c0).Count();
        var truncatedByCap = false;
        var anyCandidateGenerated = false;
        var anyDepthBlocked = false;
        var droppedByMaxSteps = 0;
        var subDepthReached = false;

        void ConsiderCandidate(int fromNodeId, VesselPath nextPath, VesselSubgoalKey? viaSubgoal, VesselSkeletonBinding? lastBinding)
        {
            if (nextPath.EditCount > budget.MaxEditCost)
            {
                anyDepthBlocked = true;
                return;
            }
            if (nextPath.StepCount > budget.MaxSteps)
            {
                anyDepthBlocked = true;
                droppedByMaxSteps++;
                if (nextPath.EditCount <= winningCost)
                    truncatedByCap = true;
                return;
            }
            if (nextPath.EditCount > winningCost)
                return;

            var key = CanonicalPathKey(nextPath);
            if (!visited.Add(key))
                return;

            anyCandidateGenerated = true;
            if (!counters.TryCharge(budget, goal.Cases.Count, goal.Ticks))
            {
                truncatedByCap = true;
                return;
            }

            var cert = VesselCertify.Path(machines, nextPath, goal, assembly, meter);
            observer?.Observed(cert, lastBinding);
            var nodeId = counters.NextNodeId++;
            var blocking = FirstBlockingPressure(cert);
            counters.Trace.Add(new VesselPlanNode(nodeId, fromNodeId, nextPath, cert.Verdict, blocking, viaSubgoal, VesselPlanCause.None, cert.Goal.MetCount, cert.Goal.UnmetCount));

            if (cert.MeterExhausted || meter.Exhausted)
            {
                counters.BudgetHit = true;
                truncatedByCap = true;
                return;
            }

            if (cert.Verdict == VesselGoalVerdict.Reached)
            {
                if (nextPath.EditCount < winningCost)
                {
                    winningCost = nextPath.EditCount;
                    winners.Clear();
                    winnerKeys.Clear();
                }
                if (nextPath.EditCount == winningCost && winnerKeys.Add(key))
                {
                    if (winners.Count < budget.MaxResults)
                        winners.Add(cert);
                    else
                        truncatedByCap = true;
                }
                return;
            }

            if (cert.Verdict == VesselGoalVerdict.NotReached)
            {
                var blocks = BlockingPressuresOf(cert).Count();
                if (cert.Goal.MetCount > bestPartialMet
                    || (cert.Goal.MetCount == bestPartialMet && cert.Goal.MetCount > 0 && blocks < bestPartialBlocks))
                {
                    bestPartialMet = cert.Goal.MetCount;
                    bestPartialBlocks = blocks;
                    bestPartial = cert;
                }
            }

            // Enqueue for further expansion only if strictly cheaper than current winningCost
            if (nextPath.EditCount < budget.MaxEditCost && nextPath.EditCount < winningCost && nextPath.StepCount < budget.MaxSteps)
            {
                if (cert.Verdict != VesselGoalVerdict.Unresolved || cert.Refusal == VesselTraceRefusalKind.None)
                    buckets[nextPath.EditCount].Add(new FrontierEntry(nodeId, nextPath, cert));
            }
            else if (nextPath.StepCount >= budget.MaxSteps || nextPath.EditCount >= budget.MaxEditCost)
            {
                anyDepthBlocked = true;
            }
        }

        for (var cost = 0; cost <= budget.MaxEditCost; cost++)
        {
            // Expanding buckets[winningCost] can only yield EditCount > winningCost, so stop cleanly once cost >= winningCost!
            if (cost >= winningCost)
                break;

            var layer = buckets[cost];
            for (var idx = 0; idx < layer.Count; idx++)
            {
                if (counters.BudgetHit)
                {
                    truncatedByCap = true;
                    break;
                }

                var entry = layer[idx];
                var postZero = ApplyZeroSteps(machines, entry.Path);
                if (postZero is null)
                    continue;

                // 1. Spawn bounded subgoals from active blocking pressures (BlockedByRoom, RoomContested, GateClosed, ShortAtSource)
                var blockingList = BlockingPressuresOf(entry.Cert).ToList();
                if (blockingList.Count > 0 && subDepth >= budget.MaxSubgoalDepth)
                {
                    subDepthReached = true;
                }
                else if (subDepth < budget.MaxSubgoalDepth)
                {
                    foreach (var p in blockingList)
                    {
                        if (counters.BudgetHit)
                        {
                            truncatedByCap = true;
                            break;
                        }
                        if (p.Kind == VesselPressureKind.SkippedContested)
                        {
                            if (budget.AllowedActors is not null
                                && (!budget.AllowedActors.Contains(p.Machine)
                                    || (p.RivalMachine is int rm && !budget.AllowedActors.Contains(rm))))
                            {
                                counters.SawOutsideActor = true;
                            }
                            continue;
                        }
                        if (BuildSubgoalFromPressure(postZero, p, goal.Ticks) is not { } subSpec)
                            continue;

                        if (ancestors.Contains(subSpec.Key))
                        {
                            counters.SawCycle = true;
                            var cycId = counters.NextNodeId++;
                            counters.Trace.Add(new VesselPlanNode(cycId, entry.NodeId, entry.Path, entry.Cert.Verdict, p, subSpec.Key, VesselPlanCause.Cycle, entry.Cert.Goal.MetCount, entry.Cert.Goal.UnmetCount));
                            continue;
                        }

                        var childAncestors = new HashSet<VesselSubgoalKey>(ancestors) { subSpec.Key };
                        // Plan subgoal on postZero so parent @0 topology changes are visible to the child!
                        var subRes = PlanCore(postZero, subSpec.Goal, regime, budget, source, assembly: null, counters, childAncestors, subDepth + 1, entry.NodeId, observer, meter);
                        if (subRes.MinimalityUnproved)
                            truncatedByCap = true;
                        if (subRes.Outcome == VesselPlanOutcome.Certified)
                        {
                            foreach (var subCert in subRes.MinimalClass)
                            {
                                var merged = MergePaths(entry.Path, subCert.Path);
                                ConsiderCandidate(entry.NodeId, merged, subSpec.Key, lastBinding: null);
                            }
                        }
                    }
                }

                // 2. Direct anchor bindings from IVesselBindingSource (policy-checked at planner boundary!)
                var anchors = VesselStaticBindingSource.ExtractAnchors(postZero, entry.Cert, goal);
                foreach (var anchor in anchors)
                {
                    if (counters.BudgetHit || meter.Exhausted)
                    {
                        counters.BudgetHit = true;
                        truncatedByCap = true;
                        break;
                    }
                    var emittedForAnchor = 0;
                    foreach (var binding in source.Candidates(anchor, postZero, entry.Cert, goal, regime, budget.AllowedActors))
                    {
                        if (meter.Exhausted)
                        {
                            counters.BudgetHit = true;
                            truncatedByCap = true;
                            break;
                        }
                        if (!IsBindingAllowed(binding, regime, budget))
                            continue;
                        if (emittedForAnchor >= budget.MaxBindingsPerAnchor)
                        {
                            truncatedByCap = true;
                            break;
                        }
                        emittedForAnchor++;
                        var nextPath = AppendBinding(entry.Path, binding);
                        ConsiderCandidate(entry.NodeId, nextPath, viaSubgoal: null, lastBinding: binding);
                        if (counters.BudgetHit || meter.Exhausted)
                        {
                            counters.BudgetHit = true;
                            truncatedByCap = true;
                            break;
                        }
                    }
                    if (meter.Exhausted)
                    {
                        counters.BudgetHit = true;
                        truncatedByCap = true;
                        break;
                    }
                }
            }

            if (winners.Count > 0 && winningCost == cost)
                break;
        }

        if (winners.Count > 0)
        {
            return new VesselPlanResult(
                VesselPlanOutcome.Certified, VesselPlanCause.None,
                winners, truncatedByCap || counters.BudgetHit, null,
                counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved)
            {
                DroppedByMaxSteps = droppedByMaxSteps
            };
        }

        VesselPlanCause failCause;
        if (counters.BudgetHit)
            failCause = VesselPlanCause.BudgetExhausted;
        else if (counters.SawCycle && !anyCandidateGenerated)
            failCause = VesselPlanCause.Cycle;
        else if (counters.SawOutsideActor && !anyCandidateGenerated)
            failCause = VesselPlanCause.OutsideActorScope;
        else if (subDepthReached && !anyCandidateGenerated)
            failCause = VesselPlanCause.DepthExceeded;
        else if (!anyCandidateGenerated)
            failCause = VesselPlanCause.NoLegalAction;
        else if (anyDepthBlocked || subDepthReached)
            failCause = VesselPlanCause.DepthExceeded;
        else
            failCause = counters.SawCycle ? VesselPlanCause.Cycle : VesselPlanCause.NoLegalAction;

        return new VesselPlanResult(
            VesselPlanOutcome.Unresolved, failCause,
            [], truncatedByCap || counters.BudgetHit, bestPartial,
            counters.Trace, counters.ForksUsed, counters.TicksExecuted, budget, meter.RecordingsReserved)
        {
            DroppedByMaxSteps = droppedByMaxSteps
        };
    }

    private static List<VesselMachine>? ApplyZeroSteps(IReadOnlyList<VesselMachine> machines, VesselPath path)
    {
        var copy = machines.Select(m => m.Clone()).ToList();
        foreach (var st in path.Steps)
        {
            if (st.AtTick != 0)
                continue;
            if (st.MachineIndex < 0 || st.MachineIndex >= copy.Count)
                return null;
            if (!VesselEdits.TryApply(copy[st.MachineIndex], st.Edit, out _, out _, copy, st.MachineIndex))
                return null;
        }
        return copy;
    }

    private static VesselPressure? FirstBlockingPressure(VesselPathCertificate cert)
    {
        foreach (var pr in cert.Pressures)
        {
            if (pr is null)
                continue;
            foreach (var ev in pr.Events)
            {
                if (ev.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.GateClosed
                    or VesselPressureKind.ShortAtSource or VesselPressureKind.SkippedContested
                    or VesselPressureKind.UnboundFormalProxy or VesselPressureKind.UnboundFormalSocket)
                {
                    return ev;
                }
            }
        }
        return null;
    }

    private static IEnumerable<VesselPressure> BlockingPressuresOf(VesselPathCertificate cert)
    {
        var seen = new HashSet<(VesselPressureKind, int, int?, int?)>();
        foreach (var pr in cert.Pressures)
        {
            if (pr is null)
                continue;
            foreach (var ev in pr.Events)
            {
                if (ev.Kind is not (VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomContested
                    or VesselPressureKind.GateClosed or VesselPressureKind.ShortAtSource or VesselPressureKind.SkippedContested))
                {
                    continue;
                }
                var k = (ev.Kind, ev.OwnerMachine ?? ev.Machine, ev.OwnerCell ?? ev.Pipe, ev.GateWant);
                if (seen.Add(k))
                    yield return ev;
            }
        }
    }

    private readonly record struct SubgoalSpec(VesselSubgoalKey Key, VesselPhysicalGoal Goal);

    private static SubgoalSpec? BuildSubgoalFromPressure(
        IReadOnlyList<VesselMachine> machines,
        VesselPressure p,
        int horizon)
    {
        if (horizon < 1)
            return null;

        switch (p.Kind)
        {
            case (VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomContested) when p.OwnerMachine is int om && p.OwnerCell is int oc
                && om >= 0 && om < machines.Count && oc >= 0 && oc < machines[om].Cap.Count
                && machines[om].Cap[oc] is int cap && cap >= 1:
            {
                var key = new VesselSubgoalKey(p.Kind, om, new VesselRef(VesselRefKind.Cell, oc), VesselWords.Bit(VesselWords.Before));
                var last = horizon > 1 ? horizon - 1 : 1;
                var subGoal = new VesselPhysicalGoal(horizon, [
                    new VesselGoalCase([], [], [
                        new VesselCountClause(new VesselLaneRef(om, new VesselRef(VesselRefKind.Cell, oc)), new VesselTickWindow(1, last), Max: cap - 1, Quantifier: VesselWindowQuantifier.Exists)
                    ])
                ]);
                return new SubgoalSpec(key, subGoal);
            }

            case VesselPressureKind.GateClosed when p.GateRef is VesselRef gr && p.GateWant is int want:
            {
                var key = new VesselSubgoalKey(VesselPressureKind.GateClosed, p.Machine, gr, want);
                var last = horizon > 1 ? horizon - 1 : 1;
                var subGoal = new VesselPhysicalGoal(horizon, [
                    new VesselGoalCase([], [], [
                        new VesselWordClause(new VesselLaneRef(p.Machine, gr), new VesselTickWindow(0, last), want, p.GateCertain ?? true, VesselWindowQuantifier.Exists)
                    ])
                ]);
                return new SubgoalSpec(key, subGoal);
            }

            case VesselPressureKind.ShortAtSource when p.OwnerMachine is int sm && p.OwnerCell is int sc
                && p.Pipe is int pk && p.Machine >= 0 && p.Machine < machines.Count && pk < machines[p.Machine].Pipes.Count:
            {
                var cost = machines[p.Machine].Pipes[pk].Cost;
                var key = new VesselSubgoalKey(VesselPressureKind.ShortAtSource, sm, new VesselRef(VesselRefKind.Cell, sc), VesselWords.Bit(VesselWords.After));
                var last = horizon > 1 ? horizon - 1 : 1;
                var subGoal = new VesselPhysicalGoal(horizon, [
                    new VesselGoalCase([], [], [
                        new VesselCountClause(new VesselLaneRef(sm, new VesselRef(VesselRefKind.Cell, sc)), new VesselTickWindow(1, last), Min: cost, Quantifier: VesselWindowQuantifier.Exists)
                    ])
                ]);
                return new SubgoalSpec(key, subGoal);
            }

            default:
                return null;
        }
    }

    private static VesselPath AppendBinding(VesselPath current, VesselSkeletonBinding binding)
    {
        var steps = new List<VesselTimedEdit>(current.Steps.Count + binding.Edits.Count);
        steps.AddRange(current.Steps);
        foreach (var e in binding.Edits)
        {
            // Only deduplicate idempotent edits (cut/recruit/ungate/gate); creation edits (cell/add/socket/landmark) keep multiplicity!
            if (VesselSkeletons.IsIdempotentEdit(e.Edit) && steps.Contains(e))
                continue;
            steps.Add(e);
        }
        return new VesselPath(steps, current.StepCount + binding.StepWeight);
    }

    private static VesselPath MergePaths(VesselPath parent, VesselPath sub)
    {
        // Preserve parent @0 steps BEFORE sub @0 steps so subgoal indices built over postZero stay valid!
        var steps = new List<VesselTimedEdit>(parent.Steps.Count + sub.Steps.Count);
        foreach (var e in parent.Steps)
        {
            if (e.AtTick == 0)
                steps.Add(e);
        }
        foreach (var e in sub.Steps)
        {
            if (e.AtTick != 0)
                continue;
            if (VesselSkeletons.IsIdempotentEdit(e.Edit) && steps.Contains(e))
                continue;
            steps.Add(e);
        }
        var timed = new List<VesselTimedEdit>();
        foreach (var e in sub.Steps)
        {
            if (e.AtTick > 0 && !(VesselSkeletons.IsIdempotentEdit(e.Edit) && timed.Contains(e)))
                timed.Add(e);
        }
        foreach (var e in parent.Steps)
        {
            if (e.AtTick > 0 && !(VesselSkeletons.IsIdempotentEdit(e.Edit) && timed.Contains(e)))
                timed.Add(e);
        }
        steps.AddRange(timed.OrderBy(e => e.AtTick));
        return new VesselPath(steps, parent.StepCount + sub.StepCount);
    }

    /// <summary>Canonical, collision-free path key (never hash-only WorldRevisionOf).
    /// Preserves exact execution order within each (tick, machine) while canonicalizing across independent machines.</summary>
    public static string CanonicalPathKey(VesselPath path)
    {
        var groups = path.Steps
            .GroupBy(s => (s.AtTick, s.MachineIndex))
            .OrderBy(g => g.Key.AtTick)
            .ThenBy(g => g.Key.MachineIndex)
            .Select(g => $"{g.Key.MachineIndex}@{g.Key.AtTick}:[" + string.Join(",", g.Select(x => x.Edit)) + "]");
        return string.Join(";", groups);
    }
}
