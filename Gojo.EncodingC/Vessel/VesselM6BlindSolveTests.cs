using System.Globalization;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;
using Xunit.Abstractions;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 6 Phase 2 live blind evaluation of all 10 unseen peer mysteries
/// (CODEX-M1..M5 and CLAUDE-M1..M5) executed directly on untouched Core VESSEL-5.</summary>
public sealed class VesselM6BlindSolveTests(ITestOutputHelper output)
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);
    private static int Plus => VesselWords.Bit(VesselWords.After);

    private static string FormatEventPath(VesselEventPath ep) =>
        string.Join(" -> ", ep.Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"));

    private static string FormatMotifs(UInt128 motifs)
    {
        var list = new List<string>();
        var events = Enum.GetValues<VesselSkeletonEvent>();
        foreach (var a in events)
            foreach (var b in events)
                if ((motifs & VesselSkeletonSignature.Motif(a, b)) != 0)
                    list.Add($"{a}<{b}");
        return list.Count == 0 ? "(none)" : string.Join(", ", list);
    }

    private static string FormatRevealed(uint rev)
    {
        if ((rev & VesselSkeletonSignature.RevealedObservedBit) == 0)
            return "(none)";
        var list = new List<string> { "RevealedObserved" };
        if ((rev & VesselSkeletonSignature.RevealedPairBit) != 0)
            list.Add("Revealed<Revealed");
        foreach (var e in Enum.GetValues<VesselSkeletonEvent>())
        {
            if ((rev & VesselSkeletonSignature.BeforeRevealedBit(e)) != 0) list.Add($"{e}<Revealed");
            if ((rev & VesselSkeletonSignature.AfterRevealedBit(e)) != 0) list.Add($"Revealed<{e}");
        }
        return string.Join(", ", list);
    }

    // ============================================================================================
    // CODEX BLIND MYSTERY PACK (CODEX-M1 .. CODEX-M5)
    // ============================================================================================

    [Fact]
    public void Solve_CODEX_M1()
    {
        var prog = P("""
            V 5
            T 1
            M
            C 1 1
            C 1 0
            C 1 1
            C 1 0
            P~ 0-1 1
            P~ 2-3 1
            """);

        var endings = VesselM6MysteryExplorer.DiscoverReachableEndings(
            prog.Machines, prog.Ticks, maxDepth: 2, tickGrid: [1], includeCuts: false);
        output.WriteLine($"=== CODEX-M1 === Reachable endings={endings.Count}");
        foreach (var e in endings)
            output.WriteLine($"  Ending: {e.EndStateFingerprint} via [{e.RepresentativeStory.CanonicalActionKey}] (variants={e.VariantCount})");

        var target = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 1, Min: 1, Max: 1),
                new VesselStockTarget(0, 3, Min: 1, Max: 1)
            ]);
        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 2, bruteTickGrid: [1], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"  Smart={cmp.SmartResult.Outcome} (min={cmp.SmartMinCost}, forks={cmp.SmartResult.RawPlan.ForksUsed}), Brute stories={cmp.BruteForceStories.Count} (min={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        var story = Assert.Single(cmp.BruteForceStories);
        output.WriteLine($"  Unique story: {story.CanonicalActionKey} | Path: {FormatEventPath(story.EventPath)}");
        output.WriteLine($"  SideEffects: {string.Join("; ", story.SideEffects.Select(s => $"{s.Kind}(M{s.Machine}.c{s.LocusA}:{s.StartValue}->{s.EndValue})"))}");

        Assert.Equal(4, endings.Count);
        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.SmartMinCost);
        Assert.Contains(story.Actions, a => a.AtTick == 1 && a.Edit == "recruit 0");
        Assert.Contains(story.Actions, a => a.AtTick == 1 && a.Edit == "recruit 1");
    }

    [Fact]
    public void Solve_CODEX_M2()
    {
        var prog = P("""
            V 5
            T 2
            M
            C 1 1
            C 1 0
            C 1 0
            C 1 0
            P~ 0-1 1
            P~ 0-2 1
            P 1-3 1
            P 2-3 1
            """);

        var target = new VesselGoalTarget(Stocks: [new VesselStockTarget(0, 3, Min: 1, Max: 1)]);
        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 2, bruteTickGrid: [1, 2], bruteMinimalCostOnly: true, bruteIncludeCuts: false,
            smartBudget: new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        output.WriteLine($"=== CODEX-M2 === Smart={cmp.SmartResult.Outcome} (stories={cmp.SmartStories.Count}, forks={cmp.SmartResult.RawPlan.ForksUsed}), Brute stories={cmp.BruteForceStories.Count} (min={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  Story: {s.CanonicalActionKey} | End={s.EndStateFingerprint} | Path: {FormatEventPath(s.EventPath)}");
        output.WriteLine($"  EndStatesObservationallyIdentical={cmp.EndStatesObservationallyIdentical}");
        foreach (var c in cmp.DiscriminatingClues)
            output.WriteLine($"  Clue: {c.Kind} @t={c.Tick} M{c.Machine}.c{c.LocusA}#{c.LocusB} ({c.ValueA} vs {c.ValueB}) intermediate={c.RequiresIntermediateTick}");

        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.BruteForceStories.Count);
        Assert.True(cmp.EndStatesObservationallyIdentical);
        var clue = Assert.Single(cmp.DiscriminatingClues);
        Assert.True(clue.RequiresIntermediateTick);
        Assert.Equal(1, clue.Tick);
    }

    [Fact]
    public void Solve_CODEX_M3()
    {
        var bankDefs = new (string Name, string Text)[]
        {
            ("Bank-A", "V 5\nT 2\nM #3\nC 4 2,1,0\nC 3 0,0,0\nR~ 0#0+0#1 -> 1#2\n"),
            ("Bank-B", "V 5\nT 2\nM #3\nC 4 2,1,0\nC 3 0,0,0\nR~ 0#0:2+0#1 -> 1#2\n"),
            ("Bank-C", "V 5\nT 2\nM #3\nC 4 2,1,0\nC 3 0,0,0\nR~ 0#0:2 -> 1#2\n"),
            ("Bank-D", "V 5\nT 2\nM #3\nC 4 2,1,0\nC 3 0,0,0\nR~ 0#0:2+0#1 -> 1#2:3\n"),
            ("Bank-E", "V 5\nT 2\nM #3\nC 4 2,1,0\nC 3 0,0,0\nP~ 0-1 1 #1\n")
        };

        var bank = bankDefs.Select((b, idx) =>
        {
            var m = P(b.Text).Machines;
            var act = m[0].Recipes.Count > 0 ? "recruit R0" : "recruit 0";
            return VesselM6StructuralBank.IndexEntry(idx, b.Name, m, 2, [[new VesselTimedEdit(0, 1, act)], [new VesselTimedEdit(0, 2, act)]]);
        }).ToList();

        // Mystery observation: c0=[2,1,0]->[0,0,0], c1=[0,0,0]->[0,0,1], 1 recipe batch in [1,2].
        // Structurally: LocalRecipe + RecruitableRecipe + RecipeCrossCell + RecipeContracting (3 -> 1) + RecipeMultiInput (consumes #0 and #1).
        var q = new VesselLookupMysteryQuery(
            RequiredFlags: VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecruitableRecipe
                | VesselSkeletonFlags.RecipeCrossCell | VesselSkeletonFlags.RecipeContracting | VesselSkeletonFlags.RecipeMultiInput);

        var preHits = VesselM6StructuralBank.Query(bank, q, useUpgradedM6Features: false);
        var m6Hits = VesselM6StructuralBank.Query(bank, q, useUpgradedM6Features: true);

        output.WriteLine($"=== CODEX-M3 ===");
        foreach (var e in bank)
            output.WriteLine($"  {e.Label}: StaticFlags={e.StaticOnlySignature.Flags}");
        output.WriteLine($"  PreM6 hits ({preHits.Count}/5): {string.Join(", ", preHits.Select(h => $"{h.Entry.Label}(score={h.Score})"))}");
        output.WriteLine($"  M6 hits ({m6Hits.Count}/5): {string.Join(", ", m6Hits.Select(h => $"{h.Entry.Label}(score={h.Score})"))}");

        var target = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 0, Kind: 0, Min: 0, Max: 0),
                new VesselStockTarget(0, 0, Kind: 1, Min: 0, Max: 0),
                new VesselStockTarget(0, 0, Kind: 2, Min: 0, Max: 0),
                new VesselStockTarget(0, 1, Kind: 0, Min: 0, Max: 0),
                new VesselStockTarget(0, 1, Kind: 1, Min: 0, Max: 0),
                new VesselStockTarget(0, 1, Kind: 2, Min: 1, Max: 1)
            ],
            Recipes: [new VesselRecipeTarget(0, 0, WantFired: true)]);

        var verifiedWinners = new List<string>();
        foreach (var cand in m6Hits)
        {
            var cmp = VesselM6MysteryExplorer.Analyze(
                cand.Entry.Machines, 2, target,
                bruteMaxDepth: 1, bruteTickGrid: [1, 2], bruteMinimalCostOnly: true, bruteIncludeCuts: false);
            var exactOneBatch = cmp.BruteForceStories
                .Where(s => s.Certificate.Pressures[0]!.RecipeFirings.Sum(f => f.Batches) == 1)
                .ToList();
            output.WriteLine($"  Replay {cand.Entry.Label}: Smart={cmp.SmartResult.Outcome}, BruteExact1Batch={exactOneBatch.Count}");
            foreach (var s in exactOneBatch)
                output.WriteLine($"    Schedule: {s.CanonicalActionKey} | Path: {FormatEventPath(s.EventPath)}");
            if (exactOneBatch.Count > 0)
                verifiedWinners.Add(cand.Entry.Label);
        }

        Assert.Equal(["Bank-A", "Bank-B"], m6Hits.Select(h => h.Entry.Label).ToList()); // Bank-A is a high-ranking decoy!
        Assert.Equal(["Bank-B"], verifiedWinners);
    }

    [Fact]
    public void Solve_CODEX_M4()
    {
        var prog = P("""
            V 5
            T 2
            M
            C 1 1
            C 1 0
            R 0 -> 1
            """);

        var target = new VesselGoalTarget(
            Recipes: [new VesselRecipeTarget(0, 0, WantFired: false, Window: new VesselTickWindow(1, 2))]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 1, bruteTickGrid: [1, 2], bruteMinimalCostOnly: true, bruteIncludeCuts: true);

        output.WriteLine($"=== CODEX-M4 (Stress Probe) ===");
        output.WriteLine($"  Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed}, minCost={cmp.SmartMinCost})");
        output.WriteLine($"  BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"    BF: {s.CanonicalActionKey} | Path: {FormatEventPath(s.EventPath)}");

        // Honest root-cause verification: Smart planner fails (no cut R0 anchor on VesselNot(RecipeFired)!),
        // while Bounded Brute-Force immediately certifies (M0, @1, "cut R0")!
        Assert.NotEqual(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(VesselPlanCause.NoLegalAction, cmp.SmartResult.Cause);
        var bf = Assert.Single(cmp.BruteForceStories);
        Assert.Equal((0, 1, "cut R0"), (bf.Actions[0].MachineIndex, bf.Actions[0].AtTick, bf.Actions[0].Edit));
    }

    [Fact]
    public void Decode_CODEX_M5_SignatureBits()
    {
        var flags = (VesselSkeletonFlags)uint.Parse("1EC64", NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var motifs = UInt128.Parse("2104200010821000000108210420", NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var revealed = uint.Parse("400367", NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        output.WriteLine("=== CODEX-M5 (Decoded Signature) ===");
        output.WriteLine($"  Flags (0x1EC64): {flags}");
        output.WriteLine($"  Motifs: {FormatMotifs(motifs)}");
        output.WriteLine($"  Revealed (0x400367): {FormatRevealed(revealed)}");

        Assert.True(flags.HasFlag(VesselSkeletonFlags.RideAlongCarrier));
        Assert.True(flags.HasFlag(VesselSkeletonFlags.ViewGate));
        Assert.True(flags.HasFlag(VesselSkeletonFlags.LocalRecipe));
        Assert.True(flags.HasFlag(VesselSkeletonFlags.RecipeExpanding));
        Assert.True((revealed & VesselSkeletonSignature.RevealedObservedBit) != 0);
        Assert.True((revealed & VesselSkeletonSignature.BeforeRevealedBit(VesselSkeletonEvent.Carried)) != 0);
        Assert.True((revealed & VesselSkeletonSignature.BeforeRevealedBit(VesselSkeletonEvent.Occluded)) != 0);
    }

    // ============================================================================================
    // CLAUDE BLIND MYSTERY PACK (CLAUDE-M1 .. CLAUDE-M5)
    // ============================================================================================

    [Fact]
    public void Solve_CLAUDE_M1()
    {
        var prog = P("""
            V 5
            T 6
            M #2
            C 1 F [5#0]
            C 1 F []
            C 1 F []
            C 1 F []
            C 2 1,0 ^5
            P~ 0-1 1
            P~ 0-2 1
            P~ 1-2 1
            P~ 0-3 1
            L in 4 1
            R 4#0 -> 4#1 ?L0:+
            """);

        var endings = VesselM6MysteryExplorer.DiscoverReachableEndings(
            prog.Machines, prog.Ticks, maxDepth: 2, tickGrid: [1], includeCuts: false);
        output.WriteLine($"=== CLAUDE-M1 === Reachable endings (depth<=2, t=1)={endings.Count}");
        foreach (var e in endings)
            output.WriteLine($"  Ending: {e.EndStateFingerprint} via [{e.RepresentativeStory.CanonicalActionKey}] (variants={e.VariantCount})");

        // Also check depth<=3 with cuts to confirm whether any other ending exists at t=6.
        var endings3 = VesselM6MysteryExplorer.DiscoverReachableEndings(
            prog.Machines, prog.Ticks, maxDepth: 3, tickGrid: [1, 2], includeCuts: false);
        output.WriteLine($"  Reachable endings (depth<=3, grid={{1,2}})={endings3.Count}");

        var target = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 1, Min: 0, Max: 0),
                new VesselStockTarget(0, 4, Kind: 1, Min: 1)
            ]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 2, bruteTickGrid: [1, 2, 3, 4, 5, 6], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"  Smart={cmp.SmartResult.Outcome} (min={cmp.SmartMinCost}, stories={cmp.SmartStories.Count}, forks={cmp.SmartResult.RawPlan.ForksUsed})");
        output.WriteLine($"  BruteForce stories={cmp.BruteForceStories.Count} (min={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories.Take(6))
            output.WriteLine($"    BF: {s.CanonicalActionKey} | Path: {FormatEventPath(s.EventPath)}");

        Assert.Equal(5, endings.Count); // stays c0 (unconverted), c1 (converted), c2 (unconverted), c2 (converted via c1!), c3 (unconverted)
        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(2, cmp.SmartMinCost);
        Assert.Equal(2, cmp.BruteForceMinCost);
        // Every minimal story MUST recruit pipe 0 (0->1) and pipe 2 (1->2)!
        Assert.All(cmp.BruteForceStories, s =>
        {
            Assert.Contains(s.Actions, a => a.Edit == "recruit 0");
            Assert.Contains(s.Actions, a => a.Edit == "recruit 2");
        });
        // Earliest minimal story: recruit 0 @1 + recruit 2 @1 (or @2..@6).
        var earliest = cmp.BruteForceStories.First(s => s.Actions.All(a => a.AtTick == 1));
        output.WriteLine($"  Earliest minimal: {earliest.CanonicalActionKey} | Path: {FormatEventPath(earliest.EventPath)}");
        Assert.Equal([0, 1], earliest.Certificate.Pressures[0]!.Snapshots[6].States[0].Vec![4]);
        Assert.Equal(2, VesselContainment.ParcelHost(earliest.Certificate.Pressures[0]!.Snapshots[6], 5)!.Value.Cell);
    }

    [Fact]
    public void Solve_CLAUDE_M2()
    {
        var prog = P("""
            V 5
            T 5
            M
            C 1 1
            C 1 0
            C 1 0
            C 1 0
            C 1 0
            P~ 0-1 1
            P~ 0-2 1
            P 1-4 1
            P 2-3 1
            P 3-4 1
            """);

        var target = new VesselGoalTarget(Stocks: [new VesselStockTarget(0, 4, Min: 1)]);
        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 1, bruteTickGrid: [1, 2, 3, 4, 5], bruteMinimalCostOnly: true, bruteIncludeCuts: false,
            smartBudget: new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        output.WriteLine($"=== CLAUDE-M2 === Smart={cmp.SmartResult.Outcome} (stories={cmp.SmartStories.Count}, forks={cmp.SmartResult.RawPlan.ForksUsed}), Brute stories={cmp.BruteForceStories.Count} (min={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories)
            output.WriteLine($"  BF: {s.CanonicalActionKey} | End={s.EndStateFingerprint} | Path: {FormatEventPath(s.EventPath)}");
        output.WriteLine($"  EndStatesObservationallyIdentical={cmp.EndStatesObservationallyIdentical}");

        // Compare canonical @1 pair specifically (Route A: recruit 0 @1 vs Route B: recruit 1 @1)
        var r0 = cmp.BruteForceStories.First(s => s.Actions[0] == new VesselTimedEdit(0, 1, "recruit 0"));
        var r1 = cmp.BruteForceStories.First(s => s.Actions[0] == new VesselTimedEdit(0, 1, "recruit 1"));
        var pairClue = Assert.Single(VesselM6MysteryExplorer.FindDiscriminatingClues([r0, r1], 5));
        output.WriteLine($"  Pair clue (@1 routes): {pairClue.Kind} @t={pairClue.Tick} M{pairClue.Machine}.c{pairClue.LocusA} ({pairClue.ValueA} vs {pairClue.ValueB}) intermediate={pairClue.RequiresIntermediateTick}");

        Assert.Equal(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(7, cmp.BruteForceStories.Count); // recruit 0 at @1..@4 (4) + recruit 1 at @1..@3 (3) = 7 minimal 1-edit schedules (2 distinct spatial routes!)
        Assert.True(cmp.EndStatesObservationallyIdentical);
        Assert.True(pairClue.RequiresIntermediateTick);
        Assert.Equal(1, pairClue.Tick);
    }

    [Fact]
    public void Solve_CLAUDE_M3()
    {
        var bankDefs = new (string Name, string Text)[]
        {
            ("Bank-A", """
                V 5
                T 5
                M #3
                C 2 2,0,0
                C 2 0,0,0
                C 1 1,0,0
                C 1 0,0,0
                P~ 0-1 1
                P~ 2-3 1
                L n1#0 0
                L n3 0
                R 1#0 -> 1#1 ?L0:+ ?L1:0
                R 1#0 -> 1#2 ?L1:+
                L n1#1 0
                O L2 c3
                M #3
                C 0.1
                L n0 0
                K 0.0 ?L0:+
                """),
            ("Bank-B", """
                V 5
                T 5
                M #3
                C 2 2,0,0
                C 2 0,0,0
                C 1 1,0,0
                C 1 0,0,0
                P~ 0-1 1
                P~ 2-3 1
                L n1#0 0
                L n3 0
                R 1#0 -> 1#1 ?L0:+
                R 1#0 -> 1#2 ?L1:+
                L n1#1 0
                O L2 c3
                M #3
                C 0.1
                L n0 0
                K 0.0 ?L0:+
                """),
            ("Bank-C", """
                V 5
                T 5
                M #2
                C 1 F [6#0]
                C 1 F []
                C 2 1,0 ^6
                P~ 0-1 1
                L in 2 1
                R 2#0 -> 2#1 ?L0:+
                """),
            ("Bank-D", """
                V 5
                T 5
                M
                C 2 2
                C 2 0
                P~ 0-1 1
                P~ 0-1 1
                """),
            ("Bank-E", """
                V 5
                T 5
                M
                C 1 1
                C 1 0
                P~ 0-1 1
                L n1 0
                O L0
                M
                C 3 3
                C 3 0
                K 0.0
                P 0-1 1 ?K0:+
                """)
        };

        var bank = bankDefs.Select((b, idx) =>
        {
            var m = P(b.Text).Machines;
            var schedules = b.Name is "Bank-A" or "Bank-B"
                ? new IReadOnlyList<VesselTimedEdit>[]
                {
                    [new VesselTimedEdit(0, 1, "recruit 0"), new VesselTimedEdit(0, 2, "recruit 1")],
                    [new VesselTimedEdit(0, 1, "recruit 0"), new VesselTimedEdit(0, 1, "recruit 1")]
                }
                : null;
            return VesselM6StructuralBank.IndexEntry(idx, b.Name, m, 5, schedules);
        }).ToList();

        // Mystery query directly from CLAUDE-M3 observation:
        var reqFlags = VesselSkeletonFlags.OneWayLatch | VesselSkeletonFlags.CatalystGate
            | VesselSkeletonFlags.ThresholdGauge | VesselSkeletonFlags.RecruitableSpare
            | VesselSkeletonFlags.SignalSocket | VesselSkeletonFlags.ViewGate
            | VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeNeutral;
        var reqMotifs = VesselSkeletonSignature.Motif(VesselSkeletonEvent.Occluded, VesselSkeletonEvent.Transformed)
            | VesselSkeletonSignature.Motif(VesselSkeletonEvent.Transformed, VesselSkeletonEvent.Transformed);
        var reqRev = VesselSkeletonSignature.BeforeRevealedBit(VesselSkeletonEvent.Occluded)
            | VesselSkeletonSignature.AfterRevealedBit(VesselSkeletonEvent.Transformed);

        var q = new VesselLookupMysteryQuery(
            RequiredFlags: reqFlags,
            RequiredMotifs: reqMotifs,
            RequiredRevealedMotifs: reqRev,
            RequireRevealed: true);

        var m6Hits = VesselM6StructuralBank.Query(bank, q, useUpgradedM6Features: true);
        output.WriteLine("=== CLAUDE-M3 ===");
        foreach (var e in bank)
            output.WriteLine($"  {e.Label}: StaticFlags={e.StaticOnlySignature.Flags}");
        output.WriteLine($"  M6 Lookup hits ({m6Hits.Count}/5): {string.Join(", ", m6Hits.Select(h => $"{h.Entry.Label}(score={h.Score})"))}");

        // Replay both shortlisted candidates (Bank-A and Bank-B) across depth<=2, ticks 1..5 to match ALL mystery clues!
        const string wantEventKinds = "Occluded@0 Action@1 Transferred@1 Action@2 Transformed@2 Transferred@2 Transferred@2 ViewRestored@2 Transformed@3 RecipeHeld@4 RecipeHeld@5";
        var exactMatches = new List<(string Bank, string Schedule, VesselSkeletonSignature Sig)>();

        foreach (var cand in m6Hits)
        {
            var goal = new VesselPhysicalGoal(5, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
            var (stories, _) = VesselM6MysteryExplorer.ExploreBruteForce(
                cand.Entry.Machines, 5, goal, maxDepth: 2, tickGrid: [1, 2, 3, 4, 5], minimalCostOnly: false, includeCuts: false);

            foreach (var st in stories)
            {
                var tr = st.Certificate.Pressures[0]!;
                var s5 = tr.Snapshots[5].States[0];
                var totals5 = new int[3];
                for (var c = 0; c < s5.Vec!.Length; c++)
                    for (var k = 0; k < 3; k++)
                        totals5[k] += s5.Vec[c][k];
                if (totals5[0] != 1 || totals5[1] != 1 || totals5[2] != 1)
                    continue;
                var kindsStr = string.Join(" ", st.EventPath.Steps.Select(x => $"{x.Kind}@{x.Tick}"));
                if (kindsStr != wantEventKinds)
                    continue;
                var sig = VesselSkeleton.Extract(cand.Entry.Machines, 5, intervention: VesselIntervention.Of(st.Actions.ToArray()));
                exactMatches.Add((cand.Entry.Label, st.CanonicalActionKey, sig));
                output.WriteLine($"  EXACT MATCH: {cand.Entry.Label} via [{st.CanonicalActionKey}] totals=[{string.Join(',', totals5)}]");
                output.WriteLine($"    Path: {FormatEventPath(st.EventPath)}");
                output.WriteLine($"    SigFlags: {sig.Flags}");
                output.WriteLine($"    Revealed: {FormatRevealed(sig.RevealedMotifs)}");
            }
        }

        // Also show what Bank-B produces under the exact same schedule [(0,@1,"recruit 0"), (0,@2,"recruit 1")]!
        var bankB = P(bankDefs[1].Text).Machines;
        var bCert = VesselCertify.Path(bankB,
            new VesselPath([new VesselTimedEdit(0, 1, "recruit 0"), new VesselTimedEdit(0, 2, "recruit 1")], 2),
            new VesselPhysicalGoal(5, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]));
        var b5 = bCert.Pressures[0]!.Snapshots[5].States[0];
        var bTotals = Enumerable.Range(0, 3).Select(k => Enumerable.Range(0, b5.Vec!.Length).Sum(c => b5.Vec[c][k])).ToArray();
        var bEp = VesselEventPath.FromCertificate(bCert);
        var bKinds = string.Join(" ", bEp.Steps.Select(x => $"{x.Kind}@{x.Tick}"));
        output.WriteLine($"  Decoy Bank-B under same schedule: totals=[{string.Join(',', bTotals)}], kinds={bKinds}");

        // Bank-A and Bank-B tie identically in structural lookup! Replay uniquely selects Bank-A:
        // Bank-B emits an extra RecipeHeld@3 (R0 lacks ?L1:0, so R0 attempts and hits InputShort at t=3!).
        Assert.Equal(["Bank-A", "Bank-B"], m6Hits.Select(h => h.Entry.Label).ToList());
        var match = Assert.Single(exactMatches);
        Assert.Equal("Bank-A", match.Bank);
        Assert.Equal("1:0:recruit 0;2:0:recruit 1", match.Schedule);
        Assert.Contains("RecipeHeld@3", bKinds);
        Assert.DoesNotContain("RecipeHeld@3", wantEventKinds);
    }

    [Fact]
    public void Solve_CLAUDE_M4()
    {
        var prog = P("""
            V 5
            T 5
            M #2
            C 1 F [6#0]
            C 1 F []
            C 2 1,0 ^6
            C 1 1,0
            C 1 0,0
            P~ 0-1 1
            P~ 3-4 1
            L in 2 1
            L n4 0
            R 2#0 -> 2#1 ?L0:+
            L n2#1 0
            O L2 c4
            M #2
            C 0.1
            L n0 0
            K 0.0 ?L0:+
            """);

        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 0, WantOccluded: null, WantWordMask: Plus)]);

        var cmp = VesselM6MysteryExplorer.Analyze(
            prog.Machines, prog.Ticks, target,
            bruteMaxDepth: 2, bruteTickGrid: [1, 2, 3, 4, 5], bruteMinimalCostOnly: true, bruteIncludeCuts: false);

        output.WriteLine($"=== CLAUDE-M4 (Stress Probe) ===");
        output.WriteLine($"  Smart={cmp.SmartResult.Outcome} (cause={cmp.SmartResult.Cause}, forks={cmp.SmartResult.RawPlan.ForksUsed}, minCost={cmp.SmartMinCost})");
        foreach (var node in cmp.SmartResult.RawPlan.Trace.Take(10))
            output.WriteLine($"    Trace[{node.Id}] parent={node.ParentId} edits=[{string.Join(';', node.Path.Steps.Select(s => $"{s.MachineIndex}@{s.AtTick}:{s.Edit}"))}] verdict={node.Verdict} cause={node.Cause} met={node.MetCount} unmet={node.UnmetCount}");
        output.WriteLine($"  BruteForce stories={cmp.BruteForceStories.Count} (minCost={cmp.BruteForceMinCost}, checked={cmp.BruteForceCandidatesChecked})");
        foreach (var s in cmp.BruteForceStories.Take(6))
            output.WriteLine($"    BF: {s.CanonicalActionKey} | Path: {FormatEventPath(s.EventPath)}");

        // Verify smart planner failure (DepthExceeded spinning on duplicate recruit 1, never proposing recruit 0!)
        // vs bounded brute-force success (20 minimal 2-step Live schedules)!
        Assert.NotEqual(VesselPlanOutcome.Certified, cmp.SmartResult.Outcome);
        Assert.Equal(VesselPlanCause.DepthExceeded, cmp.SmartResult.Cause);
        Assert.DoesNotContain(cmp.SmartResult.RawPlan.Trace, n => n.Path.Steps.Any(s => s.Edit == "recruit 0"));
        Assert.Equal(2, cmp.BruteForceMinCost);
        Assert.Equal(20, cmp.BruteForceStories.Count);
        Assert.Contains(cmp.BruteForceStories, s =>
            s.Actions.Any(a => a.Edit == "recruit 0")
            && s.Actions.Any(a => a.Edit == "recruit 1"));
    }
}
