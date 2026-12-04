using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

public sealed class VesselM1PlanTests
{
    private static readonly string RepoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

    private static Dictionary<string, string> LoadM1Fixtures()
    {
        var path = Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "m1_fixtures.md");
        return VesselParser.ExtractBlocks(File.ReadAllText(path)).ToDictionary(b => b.Name, b => b.Body);
    }

    private sealed class RogueRepairInLiveSource : IVesselBindingSource
    {
        public IEnumerable<VesselSkeletonBinding> Candidates(
            VesselAnchor anchor,
            IReadOnlyList<VesselMachine> postZeroMachines,
            VesselPathCertificate currentCert,
            VesselPhysicalGoal goal,
            VesselRegime regime,
            IReadOnlySet<int>? allowedActors)
        {
            yield return new VesselSkeletonBinding("rogue-rewire", VesselEditClass.Actuate, [new VesselTimedEdit(0, 0, "add 0-1 1")]);
            yield return new VesselSkeletonBinding("rogue-fiat", VesselEditClass.Actuate, [new VesselTimedEdit(0, 1, "fill\t0\t5")]);
        }
    }

    private sealed class ShuffledBindingSource(IVesselBindingSource inner) : IVesselBindingSource
    {
        public IEnumerable<VesselSkeletonBinding> Candidates(
            VesselAnchor anchor,
            IReadOnlyList<VesselMachine> postZeroMachines,
            VesselPathCertificate currentCert,
            VesselPhysicalGoal goal,
            VesselRegime regime,
            IReadOnlySet<int>? allowedActors)
        {
            var list = inner.Candidates(anchor, postZeroMachines, currentCert, goal, regime, allowedActors).ToList();
            list.Reverse();
            return list;
        }
    }

    [Fact]
    public void TargetC_SpareFiniteSink_SpawnsClearSubgoal_AndCertifiesTwoStepPath()
    {
        var fx = LoadM1Fixtures();
        var prog = VesselParser.Parse(fx["m1-c-spare"]);
        var before = VesselText.Write(prog.Machines, prog.Ticks);
        var plus = VesselWords.Bit(VesselWords.After);

        var goal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);

        var res = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.False(res.MinimalityUnproved);
        Assert.NotEmpty(res.MinimalClass);
        Assert.All(res.MinimalClass, c => Assert.Equal(2, c.Path.EditCount));
        Assert.True(res.ForksUsed <= 32, $"Expected <= 32 forks, used {res.ForksUsed}");
        Assert.Contains(res.Trace, n => n.Spawned is { Kind: VesselPressureKind.BlockedByRoom, Machine: 1 });
        Assert.Equal(before, VesselText.Write(prog.Machines, prog.Ticks));
    }

    [Fact]
    public void TargetC_ExteriorRelapse_SpawnsClearThenTimedCut_ReturningFullMinimalClass()
    {
        var fx = LoadM1Fixtures();
        var prog = VesselParser.Parse(fx["m1-c-exterior"]);
        var before = VesselText.Write(prog.Machines, prog.Ticks);
        var plus = VesselWords.Bit(VesselWords.After);

        var goal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);

        var res = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.False(res.MinimalityUnproved);
        Assert.All(res.MinimalClass, c => Assert.Equal(3, c.Path.EditCount));
        // Full minimal class must contain BOTH cut @2 and cut @3!
        Assert.Contains(res.MinimalClass, c => c.Path.Steps.Any(s => s.MachineIndex == 1 && s.AtTick == 2 && s.Edit == "cut 0"));
        Assert.Contains(res.MinimalClass, c => c.Path.Steps.Any(s => s.MachineIndex == 1 && s.AtTick == 3 && s.Edit == "cut 0"));
        Assert.True(res.ForksUsed <= 64, $"Expected <= 64 forks, used {res.ForksUsed}");
        Assert.Equal(before, VesselText.Write(prog.Machines, prog.Ticks));

        // C1: Odometer/flow-only goal (no custody hold) stops at 2 edits (no cut needed!)
        var flowOnlyGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1)
            ])
        ]);
        var resFlow = VesselPlanner.Plan(prog.Machines, flowOnlyGoal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, resFlow.Outcome);
        Assert.All(resFlow.MinimalClass, c => Assert.Equal(2, c.Path.EditCount));

        // D3b: Shuffled IVesselBindingSource produces the EXACT same minimal class as a set!
        var shuffled = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live, bindingSource: new ShuffledBindingSource(new VesselStaticBindingSource()));
        Assert.Equal(VesselPlanOutcome.Certified, shuffled.Outcome);
        var set1 = res.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)).ToHashSet();
        var set2 = shuffled.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)).ToHashSet();
        Assert.Equal(set1, set2);
    }

    [Fact]
    public void TargetC_BuildVariant_IsNoLegalActionInLive_AndSucceedsInRepair()
    {
        var fx = LoadM1Fixtures();
        var prog = VesselParser.Parse(fx["m1-c-build"]);
        var plus = VesselWords.Bit(VesselWords.After);

        var goal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);

        // Live mode cannot add a drain pipe -> honest Unresolved
        var liveRes = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Unresolved, liveRes.Outcome);
        Assert.Empty(liveRes.MinimalClass);

        // Repair mode adds the drain pipe (M1: add 0-1 1) and recruits M0.P0 -> Certified!
        var repairRes = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, repairRes.Outcome);
        Assert.Contains(repairRes.MinimalClass, c => c.Path.Steps.Any(s => s.MachineIndex == 1 && s.Edit == "add 0-1 1"));
    }

    [Fact]
    public void TargetC_GateChain3Hop_And_ContestedTakerOutsideActorScope()
    {
        var fx = LoadM1Fixtures();
        var plus = VesselWords.Bit(VesselWords.After);

        // C4: M0.P0 gated on ?K0:0 reading M1.L0 (n0 0) -> GateClosed spawns subgoal through socket -> recruits M1.P0 drain!
        var gateProg = VesselParser.Parse(fx["m1-c-gate"]);
        var gateGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1)
            ])
        ]);
        var gateRes = VesselPlanner.Plan(gateProg.Machines, gateGoal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, gateRes.Outcome);
        Assert.Contains(gateRes.MinimalClass, c => c.Path.EditCount == 1 && c.Path.Steps[0].MachineIndex == 1 && c.Path.Steps[0].Edit == "recruit 0");
        Assert.Contains(gateRes.Trace, n => n.Spawned is { Kind: VesselPressureKind.GateClosed, Machine: 0 });

        // C5: Contested taker with M2 outside allowed actors -> Unresolved(OutsideActorScope)
        var contProg = VesselParser.Parse(fx["m1-c-contested"]);
        var contGoal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(1, 6), Min: 1, Quantifier: VesselWindowQuantifier.Exists)
            ])
        ]);
        var actorsOnly01 = new HashSet<int> { 0, 1 };
        var contRes = VesselPlanner.Plan(contProg.Machines, contGoal, VesselRegime.Live, VesselPlanBudget.DefaultLive(actorsOnly01));
        Assert.Equal(VesselPlanOutcome.Unresolved, contRes.Outcome);
        Assert.Equal(VesselPlanCause.OutsideActorScope, contRes.Cause);
    }

    [Fact]
    public void TargetD_Negatives_Cycle_BudgetExhaustion_ImpossibleGoal_AlreadyReached_AndPartialProgress()
    {
        var fx = LoadM1Fixtures();
        var plus = VesselWords.Bit(VesselWords.After);

        // D2f: Mutual-blocker cycle terminates cleanly via ancestor cycle guard
        var cycProg = VesselParser.Parse(fx["m1-c-cycle"]);
        var cycGoal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 6), MinAccepted: 1)
            ])
        ]);
        var cycRes = VesselPlanner.Plan(cycProg.Machines, cycGoal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Unresolved, cycRes.Outcome);
        Assert.Contains(cycRes.Trace, n => n.Cause == VesselPlanCause.Cycle);

        // D2a: Impossible capacity goal (Min: 5 on cap 1) -> Unresolved, zero confabulation
        var spareProg = VesselParser.Parse(fx["m1-c-spare"]);
        var impossible = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(1, 6), Min: 5, Quantifier: VesselWindowQuantifier.Exists)
            ])
        ]);
        var impRes = VesselPlanner.Plan(spareProg.Machines, impossible, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Unresolved, impRes.Outcome);
        Assert.Empty(impRes.MinimalClass);

        // D2c: Tight fork budget on m1-c-exterior -> BudgetExhausted + MinimalityUnproved + BestPartial retained (1/2 terms met)!
        var extProg = VesselParser.Parse(fx["m1-c-exterior"]);
        var extGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);
        var tight = new VesselPlanBudget(MaxSteps: 4, MaxEditCost: 6, MaxSubgoalDepth: 2, MaxForks: 12, MaxExecutedTicks: 2048);
        var budRes = VesselPlanner.Plan(extProg.Machines, extGoal, VesselRegime.Live, tight);
        Assert.Equal(VesselPlanOutcome.Unresolved, budRes.Outcome);
        Assert.Equal(VesselPlanCause.BudgetExhausted, budRes.Cause);
        Assert.True(budRes.MinimalityUnproved);
        Assert.True(budRes.ForksUsed <= 12);
        Assert.NotNull(budRes.BestPartial);
        Assert.True(budRes.BestPartial!.Goal.MetCount >= 1);

        // Order preservation in CanonicalPathKey + whitespace-safe Fiat check + planner-boundary rogue source enforcement
        var pRecruitCut = new VesselPath([new VesselTimedEdit(0, 1, "recruit 0"), new VesselTimedEdit(0, 1, "cut 0")], 2);
        var pCutRecruit = new VesselPath([new VesselTimedEdit(0, 1, "cut 0"), new VesselTimedEdit(0, 1, "recruit 0")], 2);
        Assert.NotEqual(VesselPlanner.CanonicalPathKey(pRecruitCut), VesselPlanner.CanonicalPathKey(pCutRecruit));
        Assert.True(VesselCertify.IsFiatAction("fill\t0\t0"));
        var rogueRes = VesselPlanner.Plan(spareProg.Machines, impossible, VesselRegime.Live, bindingSource: new RogueRepairInLiveSource());
        Assert.Equal(VesselPlanOutcome.Unresolved, rogueRes.Outcome);
        Assert.Equal(1, rogueRes.ForksUsed);

        // D2d: Absent role goal -> GoalUnobservable with 1 fork
        var absentGoal = new VesselPhysicalGoal(4, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(9, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(0, 4), Min: 1)
            ])
        ]);
        var absRes = VesselPlanner.Plan(spareProg.Machines, absentGoal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Unresolved, absRes.Outcome);
        Assert.Equal(VesselPlanCause.GoalUnobservable, absRes.Cause);
        Assert.Equal(1, absRes.ForksUsed);

        // D2g: AlreadyReached returns empty path in 1 fork
        var c07 = VesselParser.Parse(fx["C07"]);
        var alreadyGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(4, 8), Min: 1)
            ])
        ]);
        var alreadyRes = VesselPlanner.Plan(c07.Machines, alreadyGoal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, alreadyRes.Outcome);
        Assert.Equal(VesselPlanCause.AlreadyReached, alreadyRes.Cause);
        Assert.Empty(alreadyRes.MinimalClass[0].Path.Steps);
        Assert.Equal(1, alreadyRes.ForksUsed);

        // Invalid budget is refused as data
        var badBudget = new VesselPlanBudget(MaxForks: 99999);
        var refRes = VesselPlanner.Plan(spareProg.Machines, alreadyGoal, VesselRegime.Live, badBudget);
        Assert.Equal(VesselPlanOutcome.Refused, refRes.Outcome);
        Assert.Equal(VesselPlanCause.InvalidBudget, refRes.Cause);
    }
}
