using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;
using Xunit.Abstractions;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 6 Phase 1 experiments:
/// Part A: Multi-ending narrative exploration, smart-planner vs. bounded brute-force audit,
///         forensic side-effects, discriminating clues, and deliberate stress/failure probes.
/// Part B: 14-machine structural memory bank benchmarking pre-M6 vs. upgraded M6 lookup
///         (including honest collisions and decoy-outranking audit).
/// Part C: Machine verification of the 5-puzzle blind mystery pack (AGY-M1 .. AGY-M5).</summary>
public sealed class VesselM6MysteryTests(ITestOutputHelper output)
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);
    private static int Plus => VesselWords.Bit(VesselWords.After);

    private static string FormatEventPath(VesselEventPath ep) =>
        string.Join(" -> ", ep.Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"));

    private static string FormatMotifs(VesselSkeletonSignature sig)
    {
        var list = new List<string>();
        var all = Enum.GetValues<VesselSkeletonEvent>();
        foreach (var a in all)
            foreach (var b in all)
                if (sig.HasMotif(a, b))
                    list.Add($"{a}<{b}");
        return list.Count == 0 ? "(none)" : string.Join(", ", list);
    }

    private static string FormatRevealed(VesselSkeletonSignature sig)
    {
        if (!sig.HasRevealed) return "(none)";
        var list = new List<string> { "RevealedObserved" };
        foreach (var e in Enum.GetValues<VesselSkeletonEvent>())
        {
            if (sig.HasBeforeRevealed(e)) list.Add($"{e}<Revealed");
            if (sig.HasAfterRevealed(e)) list.Add($"Revealed<{e}");
        }
        return string.Join(", ", list);
    }

    // ============================================================================================
    // PART A: Multi-Ending Narrative Explorer & Smart-Planner vs. Brute-Force Audit
    // ============================================================================================

    // ---- Part A1: Multi-ending workshop world (at least 5 distinct reachable endings) ----------
    // K=4 (0=ore/carrier, 1=reagentA, 2=reagentB, 3=alloy).
    // Carrier #1 sits in dock (c0) holding crucible interior (c3 ^1, starts 1,0,0,0).
    // Bay c1 = furnace; bay c2 = cold storage. Bulk hoppers: c4 (reagentA: 0,1,0,0), c5 (reagentB: 0,0,1,0).
    // P~ 0-1 (pipe 0: to furnace), P~ 0-2 (pipe 1: to cold storage), P~ 4-3 #1 (pipe 2: dose A), P~ 5-3 #2 (pipe 3: dose B).
    // R0: 3#0+3#1 -> 3#3 ?L0:+ (in furnace + A -> alloy #3); R1: 3#0+3#2 -> 3#2:2 ?L0:+ (in furnace + B -> expands #2).
    private const string MultiEndingWorkshop = """
        V 5
        T 4
        M #4
        C 1 F [1#0]
        C 1 F []
        C 1 F []
        C 4 1,0,0,0 ^1
        C 2 0,1,0,0
        C 2 0,0,1,0
        P~ 0-1 1
        P~ 0-2 1
        P~ 4-3 1 #1
        P~ 5-3 1 #2
        L in 3 1
        R 3#0+3#1 -> 3#3 ?L0:+
        R 3#0+3#2 -> 3#2:2 ?L0:+
        """;

    [Fact]
    public void PartA1_MultiEndingWorld_ReconstructsExactBranchFromPartialEndClues()
    {
        var prog = P(MultiEndingWorkshop);
        var endings = VesselM6MysteryExplorer.DiscoverReachableEndings(prog.Machines, prog.Ticks, maxDepth: 2, tickGrid: [1]);
        output.WriteLine($"PartA1 reachable distinct endings (depth<=2, tick=1): {endings.Count}");
        Assert.True(endings.Count >= 6, $"Expected >=6 distinct endings, got {endings.Count}");

        // Secretly ran: carry to furnace (pipe 0) + dose reagentA (pipe 2) -> alloy #3 in c3.
        // Give ONLY partial end clues: c3#3 >= 1 (alloy present) and c3 inside c1 (furnace).
        var clues = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 3), new VesselCellAt(0, 1), WantInside: true)],
            Stocks: [new VesselStockTarget(0, 3, Kind: 3, Min: 1)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, clues,
            bruteMaxDepth: 2, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"PartA1 Smart={cmp.SmartResult.Outcome} (min={cmp.SmartMinCost}, stories={cmp.SmartStories.Count}), Brute(min={cmp.BruteForceMinCost}, stories={cmp.BruteForceStories.Count}, checked={cmp.BruteForceCandidatesChecked})");
        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.SmartMinCost);
        Assert.Equal(2, cmp.BruteForceMinCost);
        Assert.Single(cmp.BruteForceStories);

        var story = cmp.BruteForceStories[0];
        output.WriteLine($"PartA1 Story: {story.CanonicalActionKey} | Path: {FormatEventPath(story.EventPath)}");
        Assert.Contains(story.Actions, a => a.Edit == "recruit 0");
        Assert.Contains(story.Actions, a => a.Edit == "recruit 2");
        Assert.True(story.EventPath.HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Carried, VesselEventStepKind.Transformed));
        Assert.Contains(story.EventPath.Steps, s => s.Kind == VesselEventStepKind.Transferred); // bulk reagentA poured!
        // Forensic side-effect confirms reagentB hopper c5 stayed untouched (not in sideEffects for c5).
        Assert.DoesNotContain(story.SideEffects, se => se.Kind == VesselSideEffectKind.StockChanged && se.LocusA == 5);
    }

    // ---- Part A2: Ambiguous mystery with end-state discriminating forensic clue ----------------
    // Two distinct 1-step paths produce purple (#3) in bowl c1: R0 (red+blue) vs R1 (red+indigo).
    // Partial clue: c1#3 >= 1. Unobserved forensic clue: c0#1 (blue residue) or c0#2 (indigo residue).
    private const string AmbiguousDyeMystery = """
        V 5
        T 2
        M #4
        C 4 1,1,1,0
        C 4 0,0,0,0
        R~ 0#0+0#1 -> 1#3
        R~ 0#0+0#2 -> 1#3
        """;

    [Fact]
    public void PartA2_AmbiguousMystery_EnumeratesAllStoriesAndFindsEndDiscriminatingClue()
    {
        var prog = P(AmbiguousDyeMystery);
        var clues = new VesselGoalTarget(Stocks: [new VesselStockTarget(0, 1, Kind: 3, Min: 1)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, clues,
            bruteMaxDepth: 1, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false,
            smartBudget: new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.BruteForceStories.Count);
        Assert.False(cmp.EndStatesObservationallyIdentical);
        var clue = Assert.Single(cmp.DiscriminatingClues);
        Assert.False(clue.RequiresIntermediateTick);
        Assert.Equal(VesselClueKind.EndStock, clue.Kind);
        Assert.Equal((0, 0, 1), (clue.Machine, clue.LocusA, clue.LocusB)); // M0.c0#1 (blue) differs: 0 vs 1!
        output.WriteLine($"PartA2 Discriminating clue: {clue.Kind} t={clue.Tick} M{clue.Machine}.c{clue.LocusA}#{clue.LocusB} ({clue.ValueA} vs {clue.ValueB})");
    }

    // ---- Part A3 (Stress Probe 1): Observationally identical end states -> intermediate tick ---
    private const string IdenticalEndTwoRoutes = """
        V 5
        T 2
        M
        C 1 F [9]
        C 1 F []
        C 1 F []
        C 1 F []
        C 2 1 ^9
        P~ 0-1 1
        P~ 0-2 1
        P 1-3 1
        P 2-3 1
        """;

    [Fact]
    public void PartA3_StressProbe_EndStateIndistinguishable_RequiresIntermediateTickWitness()
    {
        var prog = P(IdenticalEndTwoRoutes);
        var clues = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 4), new VesselCellAt(0, 3), WantInside: true)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, clues,
            bruteMaxDepth: 1, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false,
            smartBudget: new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        Assert.Equal(2, cmp.BruteForceStories.Count);
        Assert.True(cmp.EndStatesObservationallyIdentical);
        var clue = Assert.Single(cmp.DiscriminatingClues);
        Assert.True(clue.RequiresIntermediateTick);
        Assert.Equal(1, clue.Tick); // ONLY tick 1 separates north cell c1 from south cell c2!
        output.WriteLine($"PartA3 EndStatesIdentical={cmp.EndStatesObservationallyIdentical}; Minimal witness: {clue.Kind} @t={clue.Tick} M{clue.Machine}.c{clue.LocusA} ({clue.ValueA} vs {clue.ValueB})");
    }

    // ---- Part A4 (Stress Probe 2): Non-monotonic recruit-then-cut exact dosing pulse -----------
    // Tank c0 starts with 3 units of reagent (#0). Dosing chamber c1 starts empty. Product flask c2 starts empty.
    // P~ 0-1 1 transfers 1/tick once open. R0: 1#0 -> 2#1 ?L0:+ fires the tick AFTER reagent enters c1.
    // Goal at t=4: product c2#1 >= 1 AND chamber c1#0 == 0 (no hazardous leftover) AND tank c0#0 >= 2 (conserved!).
    // Any single recruit @1..@4 FAILS (either overshoots c0/c1 or misses R0). Requires non-monotonic recruit + cut!
    private const string NonMonotonicDosingPulse = """
        V 5
        T 4
        M #2
        C 4 3,0
        C 4 0,0
        C 4 0,0
        P~ 0-1 1
        L n1#0 0
        R 1#0 -> 2#1 ?L0:+
        """;

    [Fact]
    public void PartA4_StressProbe_NonMonotonicRecruitThenCutPulse_SmartVsBruteForce()
    {
        var prog = P(NonMonotonicDosingPulse);
        var target = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 2, Kind: 1, Min: 1),
                new VesselStockTarget(0, 1, Kind: 0, Max: 0),
                new VesselStockTarget(0, 0, Kind: 0, Min: 2)
            ]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 2, bruteTickGrid: [1, 2, 3, 4], bruteMinimalCostOnly: true, bruteIncludeCuts: true,
            smartBudget: new VesselPlanBudget(MaxSteps: 3, MaxEditCost: 4, MaxForks: 128, MaxExecutedTicks: 2048));

        output.WriteLine($"PartA4 Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed}, minCost={cmp.SmartMinCost})");
        output.WriteLine($"PartA4 BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  BF: {s.CanonicalActionKey} | {FormatEventPath(s.EventPath)}");

        // Brute-force MUST find the 2-step non-monotonic recruit+cut pulse (e.g. recruit 0 @1 + cut 0 @2)!
        Assert.Equal(2, cmp.BruteForceMinCost);
        Assert.True(cmp.BruteForceStories.Count >= 3); // (@1,@2), (@2,@3), (@3,@4)
        Assert.Contains(cmp.BruteForceStories, s =>
            s.Actions.Any(a => a.AtTick == 1 && a.Edit == "recruit 0")
            && s.Actions.Any(a => a.AtTick == 2 && a.Edit == "cut 0"));
        Assert.True(cmp.BruteForceStories[0].EventPath.HasSequence(
            VesselEventStepKind.Action, VesselEventStepKind.Transferred, VesselEventStepKind.Action, VesselEventStepKind.Transformed));
    }

    // ---- Part A5 (Stress Probe 3): Strict mid-horizon timing-window darkroom relay -------------
    // Film carrier #1 (holding c3=[1,0,0] ^1) travels 2 hops automatically: c0 -> c1 (t=1) -> c2 (t=2).
    // At t=3, R1 develops #0 -> #2 IF in bath (L0:+) AND dark (L1:0).
    // If door opens early (@1 or @2), light floods in (L1:+) BEFORE tick 3 -> R0 FOGS/RUINS film (#0 -> #1)!
    // M1 has a 2-socket view relay (K0 reads M0.L3=door-open; K1 reads M0.L2=developed ?K0:+),
    // which adds 1 tick relay latency: opening the door at @5 is TOO LATE for K1 at t=5!
    // ONLY opening the door in the strict mid-horizon window @3 or @4 succeeds!
    private const string MidHorizonTimingWindow = """
        V 5
        T 5
        M #3
        C 1 F [1#0]
        C 1 F []
        C 1 F []
        C 2 1,0,0 ^1
        C 1 1,0,0
        C 1 0,0,0
        P 0-1 1
        P 1-2 1
        P~ 4-5 1
        L in 3 2
        L n5 0
        R 3#0 -> 3#1 ?L1:+
        R 3#0 -> 3#2 ?L0:+ ?L1:0
        L n3#2 0
        O L1 L2
        M
        K 0.0
        K 0.1 ?K0:+
        """;

    [Fact]
    public void PartA5_StressProbe_StrictMidHorizonTimingWindow_SmartAndBruteForceBothFindWindow()
    {
        var prog = P(MidHorizonTimingWindow);
        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 1, WantOccluded: false, WantWordMask: Plus)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 1, bruteTickGrid: [1, 2, 3, 4, 5], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"PartA5 Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed}, minCost={cmp.SmartMinCost}, stories={cmp.SmartStories.Count})");
        output.WriteLine($"PartA5 BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  BF: {s.CanonicalActionKey} | {FormatEventPath(s.EventPath)}");

        // Brute-force finds the EXACT valid mid-horizon timing window: ONLY @3 and @4!
        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(1, cmp.BruteForceMinCost);
        var bfTicks = cmp.BruteForceStories.Select(s => s.Actions[0].AtTick).Order().ToList();
        Assert.Equal([3, 4], bfTicks);
        Assert.Contains(cmp.BruteForceStories[0].EventPath.Steps, s => s.Kind == VesselEventStepKind.ViewRestored);

        // Verify explicitly why @1/@2 fail (film fogged!) and @5 fails (relay latency -> still Occluded/Unresolved!):
        var earlyCert = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 1, "recruit 2")], 1), cmp.SmartResult.LoweredGoal);
        Assert.Equal(VesselGoalVerdict.NotReached, earlyCert.Verdict);
        Assert.Equal([0, 1, 0], earlyCert.Pressures[0]!.Snapshots[5].States[0].Vec![3]); // ruined!
        var lateCert = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 5, "recruit 2")], 1), cmp.SmartResult.LoweredGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, lateCert.Verdict);
        Assert.True(lateCert.Pressures[0]!.Snapshots[5].States[1].IsSocketOccluded(1)); // still occluded at t=5!
    }

    // ---- Part A6a (Real Planner Blind Spot #1): Recipe-Amplified Stock -------------------------
    // Same MultiEndingWorkshop: finite pipe P~ 5-3 #2 supplies only 1 unit of #2, while R1 doubles it to 2
    // when carrier #1 is inside furnace c1. Asking for c3#2 >= 2 exposes BOTH VesselStateDiffExplorer's
    // HasPipeSupplyForKind check AND VesselBinder.EmitCellInflow's pipe-only scan (ignores recipes!).
    [Fact]
    public void PartA6a_PlannerBlindSpot_RecipeAmplifiedStock_SmartFailsWhileBruteForceCertifies()
    {
        var prog = P(MultiEndingWorkshop);
        var clues = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 3, Kind: 2, Min: 2),
                new VesselStockTarget(0, 3, Kind: 3, Max: 0)
            ]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, clues,
            bruteMaxDepth: 2, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"PartA6a Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed})");
        output.WriteLine($"PartA6a BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        Assert.NotEqual(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.True(cmp.SmartMissedReachableStory);
        Assert.True(cmp.SmartMissedOptimalCost);
        var story = Assert.Single(cmp.BruteForceStories);
        Assert.Equal(2, story.Actions.Count);
        Assert.Contains(story.Actions, a => a.Edit == "recruit 0");
        Assert.Contains(story.Actions, a => a.Edit == "recruit 3");
        output.WriteLine($"  BF Story: {story.CanonicalActionKey} | {FormatEventPath(story.EventPath)}");
    }

    // ---- Part A6b (Real Pure-VesselBinder Blind Spot #2): Spare Recipe Relieving RoomShort -----
    // Full reactor c0 (cap 3, holds 2,1,0) has NO drain pipe! Expanding R0 (0#0 -> 0#2:2) hits RoomShort.
    // Only a dormant cross-cell relief recipe R~ 0#1 -> 1#1 (R1) can free 1 unit of room in c0!
    // Even calling VesselPlanner.Plan directly with VesselRecipeFired(0, 0) fails (EmitRecipeBlocked(RoomShort)
    // only scans m.Pipes, never m.Recipes!), while Bounded Brute-Force finds [(M0,@1,"recruit R1")] immediately!
    private const string SpareRecipeRoomRelief = """
        V 5
        T 4
        M #3
        C 3 2,1,0
        C 3 0,0,0
        R 0#0 -> 0#2:2
        R~ 0#1 -> 1#1
        """;

    [Fact]
    public void PartA6b_PureVesselBinderBlindSpot_SpareRecipeRelievingRoomShort_SmartFailsWhileBruteForceCertifies()
    {
        var prog = P(SpareRecipeRoomRelief);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 0, Kind: 2, Min: 2)],
            Recipes: [new VesselRecipeTarget(0, 0, WantFired: true)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 1, bruteTickGrid: [1, 2, 3, 4], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        // Also confirm raw VesselPlanner.Plan on VesselRecipeFired(0, 0) alone fails identically!
        var rawGoal = new VesselPhysicalGoal(prog.Ticks,
            [new VesselGoalCase([], [], [new VesselReadingClause(new VesselOccursIn(new VesselRecipeFired(0, 0), new VesselTickWindow(1, 4)))])]);
        var rawPlan = VesselPlanner.Plan(prog.Machines, rawGoal, VesselRegime.Live);

        output.WriteLine($"PartA6b Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed}), RawPlan={rawPlan.Outcome} ({rawPlan.Cause})");
        output.WriteLine($"PartA6b BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  BF: {s.CanonicalActionKey} | {FormatEventPath(s.EventPath)}");

        Assert.NotEqual(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(VesselPlanCause.NoLegalAction, cmp.SmartResult.Cause);
        Assert.Equal(VesselPlanOutcome.Unresolved, rawPlan.Outcome);
        Assert.Equal(VesselPlanCause.NoLegalAction, rawPlan.Cause);
        Assert.Contains(cmp.SmartResult.Barriers.RecipeBarriers, b => b.Recipe == 0 && b.Kind == VesselRecipePressureKind.RoomShort);
        Assert.True(cmp.SmartMissedReachableStory);
        Assert.True(cmp.SmartMissedOptimalCost);
        Assert.Equal(1, cmp.BruteForceMinCost);
        Assert.Contains(cmp.BruteForceStories, s => s.Actions[0].Edit == "recruit R1");
    }

    // ============================================================================================
    // PART B: Structural Memory Bank (14 Runnable Core V5 Machines) & Lookup-Assisted Mystery Solving
    // ============================================================================================

    private static IReadOnlyList<VesselMemoryBankEntry> BuildMemoryBank() =>
    [
        // 0: DamBypass (hydrology bypass)
        VesselM6StructuralBank.IndexEntry(0, "DamBypass", P("""
            V 5
            T 8
            M
            C *
            C 9 2
            C 9 0
            C 9 0
            P 0-1 1
            P 1-2 1 ?L0:+
            P 1-3 1 ?L1:+
            L n1 9
            L n1 4
            """).Machines, 8),

        // 1: FreezerJar (carried + expanding + cross-cell crack + occluded view, NO reveal)
        VesselM6StructuralBank.IndexEntry(1, "FreezerJar", P("""
            V 5
            T 4
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 3,0 ^1
            C 9 0,0
            P 0-1 1
            L in 2 1
            R 2#0 -> 2#1:2 ?L0:+
            L z0 0
            R 2#0 -> 3#0 ?L1:+
            O L1
            M
            C 1 1
            C 1 0
            P 0-1 1
            L n0 0
            K 0.0 ?L0:+
            M
            K 0.0
            """).Machines, 4),

        // 2: BurstingPipe (stationary expanding freeze + cross-cell burst leak, NO carrier, NO view gate)
        VesselM6StructuralBank.IndexEntry(2, "BurstingPipe", P("""
            V 5
            T 6
            M #2
            C 3 3,0
            C 6 0,0
            C 2 0,0
            C 2 1,0
            P 3-2 1
            L n2 0
            R 0#0 -> 0#1:2 ?L0:+
            L z0 0
            R 0#0 -> 1#0 ?L1:+
            """).Machines, 6),

        // 3: PaintMixer (contracting multi-input local synthesis: red+blue->purple)
        VesselM6StructuralBank.IndexEntry(3, "PaintMixer", P("""
            V 5
            T 4
            M #3
            C 4 1,1,0
            R 0#0+0#1 -> 0#2
            """).Machines, 4),

        // 4: DoughMixer (contracting multi-input local synthesis: flour+water->dough — intentional collision with PaintMixer!)
        VesselM6StructuralBank.IndexEntry(4, "DoughMixer", P("""
            V 5
            T 4
            M #3
            C 4 2,2,0
            R 0#0+0#1 -> 0#2
            """).Machines, 4),

        // 5: AtomicTrade (contracting SINGLE-input stoichiometry: 3 apples -> 1 loaf — NOW separated from PaintMixer by RecipeMultiInput!)
        VesselM6StructuralBank.IndexEntry(5, "AtomicTrade", P("""
            V 5
            T 4
            M #2
            C 6 3,0
            R 0#0:3 -> 0#1
            """).Machines, 4),

        // 6: NeutralCatalystRefiner (neutral 1->1 recipe gated by non-consumed catalyst cell!)
        VesselM6StructuralBank.IndexEntry(6, "NeutralCatalystRefiner", P("""
            V 5
            T 4
            M #2
            C 2 1,0
            C 4 2,0
            L n0 0
            R 1#0 -> 1#1 ?L0:+
            """).Machines, 4),

        // 7: RecruitableAlloySmelter (recruitable spare recipe R~, contracting multi-input cross-cell)
        VesselM6StructuralBank.IndexEntry(7, "RecruitableAlloySmelter", P("""
            V 5
            T 3
            M #3
            C 4 2,1,0
            C 4 0,0,0
            R~ 0#0:2+0#1 -> 1#2
            """).Machines, 3, [[new VesselTimedEdit(0, 1, "recruit R0")]]),

        // 8: CoveredOvenReveal (carried neutral conversion while occluded, THEN view restored after conversion!)
        VesselM6StructuralBank.IndexEntry(8, "CoveredOvenReveal", P("""
            V 5
            T 6
            M #2
            C 1 F [3#0]
            C 1 F []
            C 4 2,0 ^3
            P~ 0-1 1
            L in 2 1
            L n2#1 0
            O L1
            R 2#0 -> 2#1 ?L0:+
            M
            C 1 1
            C 1 0
            P~ 0-1 1
            L n0 0
            K 0.0 ?L0:0
            """).Machines, 6, [[new VesselTimedEdit(0, 1, "recruit 0"), new VesselTimedEdit(1, 4, "recruit 0")]]),

        // 9: SealedChamberOcclude (carried expanding conversion that OCCLUDES view and NEVER restores it!)
        VesselM6StructuralBank.IndexEntry(9, "SealedChamberOcclude", P("""
            V 5
            T 4
            M
            C 1 1
            L n0 0
            O L0
            M #2
            C 1 F [8#0]
            C 1 F []
            C 3 1,0 ^8
            P~ 0-1 1
            L in 2 1
            K 0.0 ?L0:-
            R 2#0 -> 2#1:2 ?L0:+
            """).Machines, 4, [[new VesselTimedEdit(1, 2, "recruit 0")]]),

        // 10: CurtainRevealOnly (pure view-gate reveal without recipes or carriers)
        VesselM6StructuralBank.IndexEntry(10, "CurtainRevealOnly", P("""
            V 5
            T 4
            M
            C 2 1
            L n0 0
            O L0
            M
            C 1 1
            C 1 0
            P 0-1 1
            L n0 0
            K 0.0 ?L0:0
            """).Machines, 4),

        // 11: HiddenKeyConceal (pure view-gate occlusion, never revealed)
        VesselM6StructuralBank.IndexEntry(11, "HiddenKeyConceal", P("""
            V 5
            T 4
            M
            C 1 F [1]
            C 1 0
            C 1 1
            P 2-1 1
            L n0 0
            O L0 c1
            M
            C 0.1
            L n0 0
            K 0.0 ?L0:0
            """).Machines, 4),

        // 12: MovingHouse (nested ride-along carrier, no recipe, no view gate)
        VesselM6StructuralBank.IndexEntry(12, "MovingHouse", P("""
            V 5
            T 4
            M
            C 2 F [1]
            C 2 F [2] ^1
            C 3 3 ^2
            C 2 F []
            P 0-3 1
            L in 2 3
            """).Machines, 4),

        // 13: PuddleDetour (ride-along carrier + bypass + cross-cell neutral splash recipe)
        VesselM6StructuralBank.IndexEntry(13, "PuddleDetour", P("""
            V 5
            T 5
            M #2
            C 1 F [1#0]
            C 1 F []
            C 1 F []
            C 1 F []
            C 3 0,0 ^1
            C 4 0,2
            P~ 0-1 1
            P 1-3 1
            P 0-2 1
            P 2-3 1
            L in 4 1
            R 5#1 -> 4#1 ?L0:+
            """).Machines, 5)
    ];

    [Fact]
    public void PartB1_StructuralBank_PreM6VsUpgradedM6_MeasuresRealLookupGains()
    {
        var bank = BuildMemoryBank();
        Assert.Equal(14, bank.Count);

        var queries = new (string Name, string ExpectedTarget, VesselLookupMysteryQuery Query)[]
        {
            // Q1: Contracting single-input trade (AtomicTrade) — M6 RecipeContracting + !RecipeMultiInput separates it from PaintMixer/DoughMixer!
            ("Q1_SingleInputContracting", "AtomicTrade", new VesselLookupMysteryQuery(
                RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeContracting,
                ForbiddenFlags: VesselSkeletonFlags.RecipeMultiInput)),

            // Q2: Expanding cross-cell burst (FreezerJar + BurstingPipe) — M6 RecipeExpanding | RecipeCrossCell!
            ("Q2_ExpandingCrossCell", "BurstingPipe", new VesselLookupMysteryQuery(
                RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeExpanding | VesselSkeletonFlags.RecipeCrossCell,
                RequiredMotifs: VesselSkeletonSignature.Motif(VesselSkeletonEvent.Entry, VesselSkeletonEvent.Transformed))),

            // Q3: Recruitable spare multi-input recipe (RecruitableAlloySmelter) — M6 RecruitableRecipe!
            ("Q3_RecruitableRecipe", "RecruitableAlloySmelter", new VesselLookupMysteryQuery(
                RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecruitableRecipe | VesselSkeletonFlags.RecipeContracting | VesselSkeletonFlags.RecipeMultiInput)),

            // Q4: Carried conversion followed by view reveal (CoveredOvenReveal) — M6 RevealedMotifs separates it from SealedChamberOcclude & FreezerJar!
            ("Q4_CarriedTransformThenReveal", "CoveredOvenReveal", new VesselLookupMysteryQuery(
                RequiredFlags: VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.ViewGate | VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeNeutral,
                RequiredMotifs: VesselSkeletonSignature.Motif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed),
                RequiredRevealedMotifs: VesselSkeletonSignature.BeforeRevealedBit(VesselSkeletonEvent.Transformed),
                RequireRevealed: true)),

            // Q5: Carried expanding conversion that occludes and NEVER reveals (SealedChamberOcclude) — M6 RecipeExpanding + ForbidRevealed!
            ("Q5_CarriedExpandOccludeNoReveal", "SealedChamberOcclude", new VesselLookupMysteryQuery(
                RequiredFlags: VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.ViewGate | VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeExpanding,
                RequiredMotifs: VesselSkeletonSignature.Motif(VesselSkeletonEvent.Occluded, VesselSkeletonEvent.Transformed),
                ForbidRevealed: true)),

            // Q6: Non-consumed recipe catalyst enabling neutral conversion (NeutralCatalystRefiner) — M6 CatalystGate on recipes + RecipeNeutral!
            ("Q6_RecipeCatalystNeutral", "NeutralCatalystRefiner", new VesselLookupMysteryQuery(
                RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.CatalystGate | VesselSkeletonFlags.RecipeNeutral))
        };

        var totalPre = 0;
        var totalM6 = 0;
        var m6Top1Hits = 0;
        var preTop1Hits = 0;

        foreach (var (name, target, q) in queries)
        {
            var preHits = VesselM6StructuralBank.Query(bank, q, useUpgradedM6Features: false);
            var m6Hits = VesselM6StructuralBank.Query(bank, q, useUpgradedM6Features: true);
            totalPre += preHits.Count;
            totalM6 += m6Hits.Count;
            if (preHits.Count > 0 && preHits[0].Entry.Label == target) preTop1Hits++;
            if (m6Hits.Count > 0 && m6Hits[0].Entry.Label == target) m6Top1Hits++;

            output.WriteLine($"{name}: PreM6={preHits.Count}/14 [{string.Join(',', preHits.Select(x => x.Entry.Label))}] -> M6={m6Hits.Count}/14 [{string.Join(',', m6Hits.Select(x => x.Entry.Label))}]");

            // Every M6 query must retain 100% recall of the true target AND strictly improve or equal pre-M6 shortlist size.
            Assert.Contains(m6Hits, h => h.Entry.Label == target);
            Assert.True(m6Hits.Count <= preHits.Count);
        }

        output.WriteLine($"Total candidates across 6 queries: Baseline={14 * queries.Length}, PreM6={totalPre}, UpgradedM6={totalM6}; Top-1 PreM6={preTop1Hits}/6, UpgradedM6={m6Top1Hits}/6");
        Assert.True(totalM6 < totalPre);
        Assert.Equal(6, m6Top1Hits); // 6/6 Top-1 on upgraded M6!
    }

    [Fact]
    public void PartB2_StructuralBank_HonestCollisionsAndDecoyOutrankingAudit()
    {
        var bank = BuildMemoryBank();

        // Honest Finding 1: PaintMixer and DoughMixer still collide identically under upgraded M6 flags
        // (both are LocalRecipe | RecipeContracting | RecipeMultiInput, Motifs=0, Revealed=0).
        var qMix = new VesselLookupMysteryQuery(
            RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeContracting | VesselSkeletonFlags.RecipeMultiInput,
            ForbiddenFlags: VesselSkeletonFlags.RecipeCrossCell);
        var mixHits = VesselM6StructuralBank.Query(bank, qMix, useUpgradedM6Features: true);
        Assert.Equal(["PaintMixer", "DoughMixer"], mixHits.Select(h => h.Entry.Label).ToList());
        Assert.Equal(mixHits[0].Score, mixHits[1].Score); // exact tie — replay required to disambiguate!

        // Honest Finding 2: Decoy outranks true target when query only observes partial clues!
        // True mechanism is FreezerJar, but mystery query only observes expanding cross-cell leak (Entry < Transformed).
        // BurstingPipe (simpler, fewer extra static flags) scores HIGHER than FreezerJar (extra carrier + view flags)!
        var partialLeakQuery = new VesselLookupMysteryQuery(
            RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeExpanding | VesselSkeletonFlags.RecipeCrossCell,
            RequiredMotifs: VesselSkeletonSignature.Motif(VesselSkeletonEvent.Entry, VesselSkeletonEvent.Transformed));
        var leakHits = VesselM6StructuralBank.Query(bank, partialLeakQuery, useUpgradedM6Features: true);
        output.WriteLine($"Decoy ranking audit: {string.Join(" > ", leakHits.Select(h => $"{h.Entry.Label}(score={h.Score})"))}");
        Assert.Equal(["BurstingPipe", "FreezerJar"], leakHits.Select(h => h.Entry.Label).ToList());
        Assert.True(leakHits[0].Score > leakHits[1].Score); // decoy BurstingPipe strictly outranks FreezerJar!
    }

    // ============================================================================================
    // PART C: Machine Verification of the 5-Puzzle Blind Mystery Pack (AGY-M1 .. AGY-M5)
    // ============================================================================================

    // ---- AGY-M1: Many-Endings World (>= 5 distinct reachable endings) -> Branch Deduction ------
    // K=4 (0=base/carrier, 1=acid, 2=alkali, 3=neutralized salt).
    // Carrier #1 starts in staging (c0) holding flask interior (c3 ^1, starts 1,0,0,0).
    // Chamber c1 = heated reactor; chamber c2 = quarantine vault.
    // c4 = acid dropper (0,1,0,0), c5 = alkali dropper (0,0,1,0).
    // P~ 0-1 (pipe 0), P~ 0-2 (pipe 1), P~ 4-3 #1 (pipe 2), P~ 5-3 #2 (pipe 3).
    // L0: L in 3 1 (flask in heated reactor).
    // R0: 3#0+3#1 -> 3#3 ?L0:+ (base + acid in reactor -> salt #3).
    // R1: 3#0+3#2 -> 3#2:2 ?L0:+ (base + alkali in reactor -> expanding #2).
    // Secret branch: (M0, @1, "recruit 0") + (M0, @1, "recruit 3") -> flask in c1 with c3#2 == 2!
    private const string BlindAgyM1 = """
        V 5
        T 4
        M #4
        C 1 F [1#0]
        C 1 F []
        C 1 F []
        C 4 1,0,0,0 ^1
        C 2 0,1,0,0
        C 2 0,0,1,0
        P~ 0-1 1
        P~ 0-2 1
        P~ 4-3 1 #1
        P~ 5-3 1 #2
        L in 3 1
        R 3#0+3#1 -> 3#3 ?L0:+
        R 3#0+3#2 -> 3#2:2 ?L0:+
        """;

    [Fact]
    public void BlindPack_AGY_M1_ManyEndingsWorld_UniqueBranchDeductionFromPartialClues()
    {
        var prog = P(BlindAgyM1);
        var endings = VesselM6MysteryExplorer.DiscoverReachableEndings(prog.Machines, prog.Ticks, maxDepth: 2, tickGrid: [1]);
        output.WriteLine($"AGY-M1 distinct reachable endings: {endings.Count}");
        Assert.True(endings.Count >= 6);

        // Partial end clue at t=4: ONLY c3#3 >= 1 (salt/alloy synthesized!).
        // Solver is NOT told which chamber c3 ended in or which dropper (c4 vs c5) was used — yet it uniquely pins down
        // [(M0,@1,"recruit 0"), (M0,@1,"recruit 2")]!
        var clues = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 3, Kind: 3, Min: 1)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, clues,
            bruteMaxDepth: 2, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.SmartMinCost);
        var story = Assert.Single(cmp.BruteForceStories);
        Assert.Contains(story.Actions, a => a.Edit == "recruit 0");
        Assert.Contains(story.Actions, a => a.Edit == "recruit 2");
        Assert.Equal([0, 0, 0, 1], story.Certificate.Pressures[0]!.Snapshots[4].States[0].Vec![3]);
        Assert.Equal([0, 0, 0, 0], story.Certificate.Pressures[0]!.Snapshots[4].States[0].Vec![4]); // c4 drained!
        Assert.Equal([0, 0, 1, 0], story.Certificate.Pressures[0]!.Snapshots[4].States[0].Vec![5]); // c5 untouched!
        output.WriteLine($"AGY-M1 Unique Story: {story.CanonicalActionKey} | Path: {FormatEventPath(story.EventPath)}");
    }

    // ---- AGY-M2: Ambiguous Mystery -> 2 Distinct Minimal Stories + Discriminating Clue ---------
    // Fresh two-workshop supply mystery:
    // M0 #3: Workshop A stock c0 (1,1,0), Workshop B stock c1 (2,0,0), central vault c2 (0,0,0).
    // R0 (R~ 0#0+0#1 -> 2#2): multi-input synthesis from c0 into vault c2.
    // R1 (R~ 1#0:2 -> 2#2): 2-for-1 single-input refinement from c1 into vault c2.
    // L0 = vault contains #2 (+); exported to auditor M1 (K 0.0).
    // Partial End clues at t=3: M0.c2#2 >= 1 and M1.K0 reads +.
    // Story A (recruit R0): drains c0 to [0,0,0], leaves c1 untouched [2,0,0].
    // Story B (recruit R1): drains c1 to [0,0,0], leaves c0 untouched [1,1,0].
    private const string BlindAgyM2 = """
        V 5
        T 3
        M #3
        C 3 1,1,0
        C 3 2,0,0
        C 3 0,0,0
        R~ 0#0+0#1 -> 2#2
        R~ 1#0:2 -> 2#2
        L n2#2 0
        O L0
        M
        K 0.0
        """;

    [Fact]
    public void BlindPack_AGY_M2_AmbiguousMystery_FindsTwoDistinctStoriesAndDiscriminatingClue()
    {
        var prog = P(BlindAgyM2);
        var clues = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 2, Kind: 2, Min: 1)],
            Visibilities: [new VesselVisibilityTarget(1, 0, WantOccluded: false, WantWordMask: Plus)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, clues,
            bruteMaxDepth: 1, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false,
            smartBudget: new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.BruteForceStories.Count);
        Assert.False(cmp.EndStatesObservationallyIdentical);
        var clue = Assert.Single(cmp.DiscriminatingClues);
        Assert.False(clue.RequiresIntermediateTick);
        Assert.Equal(VesselClueKind.EndStock, clue.Kind);
        Assert.Equal((0, 0, 0), (clue.Machine, clue.LocusA, clue.LocusB)); // M0.c0#0 differs (0 vs 1)
        output.WriteLine($"AGY-M2 Stories:");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  {s.CanonicalActionKey} | Path: {FormatEventPath(s.EventPath)}");
        output.WriteLine($"AGY-M2 Discriminating clue: {clue.Kind} t={clue.Tick} M{clue.Machine}.c{clue.LocusA}#{clue.LocusB} ({clue.ValueA} vs {clue.ValueB})");
    }

    // ---- AGY-M3: Hidden-Mechanism Lookup Mystery (Mini-Bank of 5 Anonymized Machines) ----------
    // All 5 bank machines have RideAlongCarrier + ViewGate + LocalRecipe (superficially very similar!).
    // Bank-A: Expanding + Occluded only (NO ViewRestored)
    // Bank-B: Contracting + MultiInput + ViewRestored AFTER Transformed (NO Expanding)
    // Bank-C: Neutral + ViewRestored AFTER Transformed (SECRET TARGET!)
    // Bank-D: Neutral + Occluded only (NO ViewRestored)
    // Bank-E: Expanding + CrossCell + Occluded only (NO ViewRestored)
    private static readonly (string Name, string Text, int Ticks, VesselTimedEdit[] Schedule)[] BlindM3Bank =
    [
        ("Bank-A", """
            V 5
            T 5
            M
            C 1 1
            L n0 0
            O L0
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 1,0 ^1
            P~ 0-1 1
            L in 2 1
            K 0.0 ?L0:-
            R 2#0 -> 2#1:2 ?L0:+
            """, 5, [new(1, 1, "recruit 0")]),

        ("Bank-B", """
            V 5
            T 6
            M #3
            C 1 F [1#0]
            C 1 F []
            C 4 1,1,0 ^1
            P~ 0-1 1
            L in 2 1
            L n2#2 0
            O L1
            R 2#0+2#1 -> 2#2 ?L0:+
            M
            C 1 1
            C 1 0
            P~ 0-1 1
            L n0 0
            K 0.0 ?L0:0
            """, 6, [new(0, 1, "recruit 0"), new(1, 4, "recruit 0")]),

        ("Bank-C", """
            V 5
            T 6
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 2,0 ^1
            P~ 0-1 1
            L in 2 1
            L n2#1 0
            O L1
            R 2#0 -> 2#1 ?L0:+
            M
            C 1 1
            C 1 0
            P~ 0-1 1
            L n0 0
            K 0.0 ?L0:0
            """, 6, [new(0, 1, "recruit 0"), new(1, 4, "recruit 0")]),

        ("Bank-D", """
            V 5
            T 5
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 2,0 ^1
            P~ 0-1 1
            L in 2 1
            L n2#1 0
            O L1
            R 2#0 -> 2#1 ?L0:+
            M
            C 1 1
            L n0 0
            K 0.0 ?L0:0
            """, 5, [new(0, 1, "recruit 0")]),

        ("Bank-E", """
            V 5
            T 5
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 3,0 ^1
            C 6 0,0
            P~ 0-1 1
            L in 2 1
            R 2#0 -> 2#1:2 ?L0:+
            L z0 0
            R 2#0 -> 3#0 ?L1:+
            O L1
            M
            C 1 1
            C 1 0
            P~ 0-1 1
            L n0 0
            K 0.0 ?L0:+
            """, 5, [new(0, 1, "recruit 0"), new(1, 1, "recruit 0")])
    ];

    [Fact]
    public void BlindPack_AGY_M3_HiddenMechanismLookupMystery_NarrowsFiveToOneAndVerifies()
    {
        var entries = BlindM3Bank
            .Select((b, idx) => VesselM6StructuralBank.IndexEntry(idx, b.Name, P(b.Text).Machines, b.Ticks, [b.Schedule]))
            .ToList();

        // Secret target is Bank-C under [(0,@1,"recruit 0"), (1,@4,"recruit 0")].
        var secret = BlindM3Bank[2];
        var secretProg = P(secret.Text);
        var secretGoal = new VesselPhysicalGoal(secret.Ticks, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
        var secretCert = VesselCertify.Path(secretProg.Machines, new VesselPath(secret.Schedule, 2), secretGoal);
        var secretEp = VesselEventPath.FromCertificate(secretCert);
        var secretSig = VesselSkeleton.Extract(secretProg.Machines, secret.Ticks, intervention: VesselIntervention.Of(secret.Schedule));

        output.WriteLine($"AGY-M3 Secret (Bank-C) Sig: Flags={secretSig.Flags}");
        output.WriteLine($"  Motifs: {FormatMotifs(secretSig)}");
        output.WriteLine($"  Revealed: {FormatRevealed(secretSig)}");
        output.WriteLine($"  EventPath: {FormatEventPath(secretEp)}");

        // Mystery query derived strictly from the anonymized observation:
        // RideAlongCarrier + ViewGate + LocalRecipe + RecipeNeutral + Carried<Transformed + Transformed<Revealed!
        var query = new VesselLookupMysteryQuery(
            RequiredFlags: VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.ViewGate | VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeNeutral,
            RequiredMotifs: VesselSkeletonSignature.Motif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed),
            RequiredRevealedMotifs: VesselSkeletonSignature.BeforeRevealedBit(VesselSkeletonEvent.Transformed),
            RequireRevealed: true);

        var preHits = VesselM6StructuralBank.Query(entries, query, useUpgradedM6Features: false);
        var m6Hits = VesselM6StructuralBank.Query(entries, query, useUpgradedM6Features: true);
        output.WriteLine($"AGY-M3 Lookup: PreM6={preHits.Count}/5 [{string.Join(',', preHits.Select(x => x.Entry.Label))}] -> M6={m6Hits.Count}/5 [{string.Join(',', m6Hits.Select(x => x.Entry.Label))}]");

        Assert.Equal(5, preHits.Count); // All 5 share pre-M6 flags + Carried<Transformed!
        var winner = Assert.Single(m6Hits);
        Assert.Equal("Bank-C", winner.Entry.Label); // Upgraded M6 narrows 5 -> 1 uniquely!
    }

    // ---- AGY-M4: Stress / Expected-Failure Probe (Carried Full Vessel + Spare-Recipe RoomShort Relief) ----
    // Carrier #1 holds full pressurized vessel c2 (cap 3, 2,1,0 ^1). Chamber c1 triggers expanding R0 (2#0 -> 2#2:2 ?L0:+),
    // which hits RoomShort! There is NO drain pipe on c2 — ONLY a dormant cross-cell relief recipe R1 (R~ 2#1 -> 3#1)
    // can vent 1 unit of #1 into sump c3! Smart planner recruits P~ 0-1 (moves carrier into c1), hits RoomShort on R0,
    // and stalls with NoLegalAction (EmitRecipeBlocked(RoomShort) only scans pipes, never recipes!).
    // Bounded brute-force immediately certifies [(M0,@1,"recruit 0"), (M0,@1,"recruit R1")]!
    private const string BlindAgyM4 = """
        V 5
        T 5
        M #3
        C 1 F [1#0]
        C 1 F []
        C 3 2,1,0 ^1
        C 3 0,0,0
        P~ 0-1 1
        L in 2 1
        R 2#0 -> 2#2:2 ?L0:+
        R~ 2#1 -> 3#1
        """;

    [Fact]
    public void BlindPack_AGY_M4_StressProbe_SmartPlannerFailsOnRecipeRoomShortReliefWhileBruteForceCertifies()
    {
        var prog = P(BlindAgyM4);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 2, Kind: 2, Min: 2)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 2, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"AGY-M4 Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed})");
        output.WriteLine($"AGY-M4 BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  BF: {s.CanonicalActionKey} | {FormatEventPath(s.EventPath)}");

        Assert.NotEqual(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(VesselPlanCause.NoLegalAction, cmp.SmartResult.Cause);
        Assert.Contains(cmp.SmartResult.Barriers.RecipeBarriers, b => b.Recipe == 0 && b.Kind == VesselRecipePressureKind.RoomShort);
        var story = Assert.Single(cmp.BruteForceStories);
        Assert.Equal(2, story.Actions.Count);
        Assert.Contains(story.Actions, a => a.Edit == "recruit 0");
        Assert.Contains(story.Actions, a => a.Edit == "recruit R1");
        Assert.Equal([1, 0, 2], story.Certificate.Pressures[0]!.Snapshots[5].States[0].Vec![2]);
        Assert.Equal([0, 1, 0], story.Certificate.Pressures[0]!.Snapshots[5].States[0].Vec![3]);
    }

    // ---- AGY-M5: Event-Path-Only Blind Story Reconstruction (NO Wiring Shown in Public Pack!) --
    // Hidden program: Sealed pressurized cargo canister (#5) enters heated vault (c1) at t=1 while
    // inspector M1's shutter is closed (t=0 Occluded). At t=2, expanding reaction R0 (2#0 -> 2#1:2 ?L0:+)
    // hits RoomShort (c2 cap=3, holds 3,0!). At t=3, pressure-relief valve pipe P~ 2-3 (recruited at @3)
    // vents exactly 1 bulk unit (Transferred!) into cap-1 overflow tank c3 (plugging it cleanly!),
    // freeing room so R0 fires at t=3 (Transformed: c2 becomes [1,2]!).
    // At t=5, inspector M1 opens shutter (recruit 0 @5) -> ViewRestored!
    private const string BlindAgyM5HiddenProgram = """
        V 5
        T 6
        M #2
        C 1 F [5#0]
        C 1 F []
        C 3 3,0 ^5
        C 1 0,0
        P~ 0-1 1
        P~ 2-3 1 #0
        L in 2 1
        R 2#0 -> 2#1:2 ?L0:+
        L n2#1 0
        O L1
        M
        C 1 1
        C 1 0
        P~ 0-1 1
        L n0 0
        K 0.0 ?L0:0
        """;

    [Fact]
    public void BlindPack_AGY_M5_EventPathOnlyReconstruction_GeneratesRichVerifiedNarrative()
    {
        var prog = P(BlindAgyM5HiddenProgram);
        var schedule = new VesselTimedEdit[]
        {
            new(0, 1, "recruit 0"), // move pressurized canister into chamber
            new(0, 3, "recruit 1"), // open relief vent to bleed 1 unit after RoomShort
            new(1, 5, "recruit 0")  // open inspector shutter to observe outcome
        };
        var goal = new VesselPhysicalGoal(prog.Ticks, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
        var cert = VesselCertify.Path(prog.Machines, new VesselPath(schedule, 3), goal);
        var ep = VesselEventPath.FromCertificate(cert);
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(schedule));
        var tr = cert.Pressures[0]!;

        output.WriteLine("=== AGY-M5 (Hidden Program Narrative) ===");
        output.WriteLine($"Sig Flags: {sig.Flags}");
        output.WriteLine($"Sig Motifs: {FormatMotifs(sig)}");
        output.WriteLine($"Sig Revealed: {FormatRevealed(sig)}");
        output.WriteLine($"EventPath: {FormatEventPath(ep)}");
        output.WriteLine($"Start totals: M0.total={tr.Snapshots[0].States[0].N.Sum()}, M1.K0.occ={tr.Snapshots[0].States[1].IsSocketOccluded(0)}");
        output.WriteLine($"End totals:   M0.total={tr.Snapshots[6].States[0].N.Sum()}, M1.K0.occ={tr.Snapshots[6].States[1].IsSocketOccluded(0)}, M1.K0.word={tr.Snapshots[6].States[1].K[0]}");

        Assert.Empty(tr.StructuralRefusals);
        Assert.Equal([1, 2], tr.Snapshots[6].States[0].Vec![2]);
        Assert.Equal([1, 0], tr.Snapshots[6].States[0].Vec![3]);
        // At t=3, pipe 1 vents 1 unit and R0 fires in the same tick; canonical step sort orders Transformed(3) before Transferred(7).
        Assert.True(ep.HasSequence(
            VesselEventStepKind.Occluded,
            VesselEventStepKind.Action,
            VesselEventStepKind.Carried,
            VesselEventStepKind.RecipeHeld,
            VesselEventStepKind.Action,
            VesselEventStepKind.Transformed,
            VesselEventStepKind.Transferred,
            VesselEventStepKind.Action,
            VesselEventStepKind.ViewRestored));
        Assert.True(sig.HasRevealed);
        Assert.True(sig.HasBeforeRevealed(VesselSkeletonEvent.Transformed));
        Assert.True(sig.Flags.HasFlag(VesselSkeletonFlags.RecipeExpanding));
        Assert.True(sig.Flags.HasFlag(VesselSkeletonFlags.RideAlongCarrier));
        Assert.True(sig.Flags.HasFlag(VesselSkeletonFlags.ViewGate));
    }
}
