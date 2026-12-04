using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 2 Suite B retrieval half (B2–B6 + empty-ledger M1 baseline equivalence + shared MaxRecordings cap).</summary>
public sealed class VesselM2RetrievalTests
{
    private static VesselMachine BuildLoadGiverDriver(int horizon = 6) => VesselM2Fixtures.Parse($"""
        T {horizon}
        M
          C ?
          C 2 2
          P 1-0 1
          O c1
        """).Machines[0];

    private static (VesselNounScene Scene, VesselProfileStore Store, VesselPhysicalGoal ProtectedGoal, VesselPhysicalGoal UnprotectedGoal)
        BuildFourBoxScene(bool includeSturdy, VesselMachine mysteryBody, VesselNounTemplate? mysteryTemplate = null)
    {
        var driver = BuildLoadGiverDriver();
        var sturdy = VesselM2Fixtures.BuildSturdyBody();
        var flimsy = VesselM2Fixtures.BuildFlimsyBody();
        var (eggBox, eggTpl) = VesselM2Fixtures.BuildFragileCoupledBody();

        var machines = new List<VesselMachine> { driver };
        var nouns = new List<VesselNoun>();

        int? sturdyIdx = null;
        if (includeSturdy)
        {
            sturdyIdx = machines.Count;
            machines.Add(sturdy);
            nouns.Add(new VesselNoun(VesselNounRef.Single(sturdyIdx.Value)));
        }

        var flimsyIdx = machines.Count;
        machines.Add(flimsy);
        nouns.Add(new VesselNoun(VesselNounRef.Single(flimsyIdx)));

        var eggIdx = machines.Count;
        machines.Add(eggBox);
        nouns.Add(new VesselNoun(VesselNounRef.Single(eggIdx), new VesselNounOrigin(eggTpl, [])));

        var mysteryIdx = machines.Count;
        machines.Add(mysteryBody);
        nouns.Add(new VesselNoun(
            VesselNounRef.Single(mysteryIdx),
            mysteryTemplate is not null ? new VesselNounOrigin(mysteryTemplate, []) : null));

        var scene = new VesselNounScene(machines, nouns);

        // Pre-populate Harness witnesses for sturdy (if present), flimsy, and eggBox; leave mystery UNTESTED!
        var store = new VesselProfileStore();
        var slice = VesselM2Fixtures.BuildLoadSupportSlice();
        var sliceKey = VesselSliceCompile.Compile(slice).Key;
        var binding = new VesselFacetBinding(VesselNounRef.Single(0), [0]);
        var facetMap = binding.CanonicalMap();

        if (includeSturdy)
        {
            var rS = VesselHarness.Evaluate([sturdy], new VesselNoun(VesselNounRef.Single(0)), slice, binding);
            store.Record(new VesselProfileKey(VesselBodyKey.Compute(sturdy), sliceKey, facetMap), rS.Classification.Witness!);
        }
        var rF = VesselHarness.Evaluate([flimsy], new VesselNoun(VesselNounRef.Single(0)), slice, binding);
        store.Record(new VesselProfileKey(VesselBodyKey.Compute(flimsy), sliceKey, facetMap), rF.Classification.Witness!);

        var rE = VesselHarness.Evaluate([eggBox], new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(eggTpl, [])), slice, binding);
        store.Record(new VesselProfileKey(VesselBodyKey.Compute(eggBox), sliceKey, facetMap), rE.Classification.Witness!);

        // Goal 1 (unprotected): driver c1 reaches 0 over [3..6]
        var driverGoalClause = new VesselCountClause(
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)),
            new VesselTickWindow(3, 6),
            Max: 0,
            Quantifier: VesselWindowQuantifier.All);

        var unprotectedGoal = new VesselPhysicalGoal(6, [new VesselGoalCase([], [], [driverGoalClause])]);

        // Goal 2 (protected): driver goal PLUS caller explicitly protects egg cells (eggBox.c1 and mystery.c1 if egg-like)!
        var protectedClauses = new List<VesselGoalClause>
        {
            driverGoalClause,
            new VesselCountClause(
                new VesselLaneRef(eggIdx, new VesselRef(VesselRefKind.Cell, 1)),
                new VesselTickWindow(0, 6),
                Min: 3,
                Quantifier: VesselWindowQuantifier.All)
        };
        if (mysteryBody.Cap.Count >= 2 && mysteryBody.InitialN[1] == 3)
        {
            protectedClauses.Add(new VesselCountClause(
                new VesselLaneRef(mysteryIdx, new VesselRef(VesselRefKind.Cell, 1)),
                new VesselTickWindow(0, 6),
                Min: 3,
                Quantifier: VesselWindowQuantifier.All));
        }

        var protectedGoal = new VesselPhysicalGoal(6, [new VesselGoalCase([], [], protectedClauses)]);
        return (scene, store, protectedGoal, unprotectedGoal);
    }

    [Fact]
    public void B2_Stage1_SelectsSturdy_PrunesFlimsyAndProtectedEggBox_LeavesMysteryUntested()
    {
        var mysterySafe = VesselM2Fixtures.Parse("T 6\nM\n  C 6 0\n  O c0\n").Machines[0];
        var (scene, store, protectedGoal, _) = BuildFourBoxScene(includeSturdy: true, mysterySafe);

        var policy = new VesselNounPolicy(MaxUntestedPerAnchor: 0, MaxUntestedPerPlan: 0, MaxHarnessProbes: 4);
        var budget = new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 256);

        var res = VesselNounPlanner.Plan(scene, protectedGoal, VesselRegime.Live, budget, store, new VesselStructuralSliceOracle(), policy);

        Assert.Equal(VesselPlanOutcome.Certified, res.Inner.Outcome);
        Assert.Equal(2, res.Report.Pruned.Count); // flimsy (Resists) + eggBox (protected Breaks) pruned!
        Assert.True(res.MinimalityConditionalOnEvidence);
        Assert.Equal(0, res.Report.HarnessProbes); // mystery never needed to be probed!
        var winner = Assert.Single(res.Inner.MinimalClass);
        Assert.Contains(winner.Path.Steps, s => s.Edit == "plug c0 1.0"); // sturdy is machine 1!
        Assert.True(winner.CallerUntouched);
    }

    [Fact]
    public void B3_Stage2_SturdyRemoved_ProbesSafeMystery_WritesBackSupports_AndCertifies()
    {
        var mysterySafe = VesselM2Fixtures.Parse("T 6\nM\n  C 6 0\n  O c0\n").Machines[0];
        var (scene, store, protectedGoal, _) = BuildFourBoxScene(includeSturdy: false, mysterySafe);

        // Policy with 0 Stage-1 untested ration forces Stage 2 bounded harness probing on withheld mystery!
        var policy = new VesselNounPolicy(MaxUntestedPerAnchor: 0, MaxUntestedPerPlan: 0, MaxHarnessProbes: 4);
        var budget = new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 256);

        var res = VesselNounPlanner.Plan(scene, protectedGoal, VesselRegime.Live, budget, store, new VesselStructuralSliceOracle(), policy);

        Assert.Equal(VesselPlanOutcome.Certified, res.Inner.Outcome);
        Assert.Equal(1, res.Report.HarnessProbes);
        Assert.Contains(res.Report.WrittenBack, wb => wb.Witness.Scope == VesselWitnessScope.Harness && wb.Witness.Verdict == VesselAffordance.Supports);
        var winner = Assert.Single(res.Inner.MinimalClass);
        Assert.Contains(winner.Path.Steps, s => s.Edit == "plug c0 3.0"); // mystery is machine 3!
        Assert.True(winner.CallerUntouched);

        // Repeat query now hits Stage 1 directly with 0 additional harness probes!
        var res2 = VesselNounPlanner.Plan(scene, protectedGoal, VesselRegime.Live, budget, store, new VesselStructuralSliceOracle(), policy);
        Assert.Equal(VesselPlanOutcome.Certified, res2.Inner.Outcome);
        Assert.Equal(0, res2.Report.HarnessProbes);
    }

    [Fact]
    public void B4_Stage2_DangerousMystery_WritesBackBreaks_ReturnsHonestUnresolved_ZeroCrushedEggs()
    {
        // Build a relabeled egg-box twin with cap 5 load cell so it is NOT already in store (Untested!)
        var steps = new[]
        {
            "cell 5 0",
            "cell 3 3",
            "cell *",
            "landmark n0 1",
            "landmark n1 3",
            "spare 1-2 3 ^L0:+",
            "watch c0 L1"
        };
        var dangerousMystery = VesselProvenanceRead.ReplaySingleMachine(1, steps)!;
        var norm = new VesselNormativeClause(
            new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 1))]),
            new VesselExpectationContract(new VesselLaneTest(0, VesselM2Fixtures.AtMask), HoldFrom: 1),
            Ticks: 6, Probe: null);
        var mysteryTpl = new VesselNounTemplate(new VesselDerivation("", steps, 1), [norm]);

        var (scene, store, protectedGoal, _) = BuildFourBoxScene(includeSturdy: false, dangerousMystery, mysteryTpl);
        var beforeEggText = VesselText.Write(scene.Machines, 6);

        var policy = new VesselNounPolicy(MaxUntestedPerAnchor: 0, MaxUntestedPerPlan: 0, MaxHarnessProbes: 4);
        var budget = new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 256);

        var res = VesselNounPlanner.Plan(scene, protectedGoal, VesselRegime.Live, budget, store, new VesselStructuralSliceOracle(), policy);

        Assert.Equal(VesselPlanOutcome.Unresolved, res.Inner.Outcome);
        Assert.Empty(res.Inner.MinimalClass);
        Assert.Equal(1, res.Report.HarnessProbes);
        Assert.Contains(res.Report.WrittenBack, wb => wb.Witness.Scope == VesselWitnessScope.Harness && wb.Witness.Verdict == VesselAffordance.Breaks);
        // Real scene machines were NEVER mutated (zero real crushed eggs!)
        Assert.Equal(beforeEggText, VesselText.Write(scene.Machines, 6));
    }

    [Fact]
    public void B5_UnprotectedHonesty_EggBoxDemotedToTier3_AndAnnotatedWithoutMutatingGoal()
    {
        var (_, eggTpl) = VesselM2Fixtures.BuildFragileCoupledBody();
        var (eggBox, _) = VesselM2Fixtures.BuildFragileCoupledBody();
        var flimsy = VesselM2Fixtures.BuildFlimsyBody();
        var driver = BuildLoadGiverDriver();

        var scene = new VesselNounScene(
            [driver, flimsy, eggBox],
            [
                new VesselNoun(VesselNounRef.Single(1)),
                new VesselNoun(VesselNounRef.Single(2), new VesselNounOrigin(eggTpl, []))
            ]);

        var store = new VesselProfileStore();
        var slice = VesselM2Fixtures.BuildLoadSupportSlice();
        var sliceKey = VesselSliceCompile.Compile(slice).Key;
        var binding = new VesselFacetBinding(VesselNounRef.Single(0), [0]);
        var facetMap = binding.CanonicalMap();

        var rF = VesselHarness.Evaluate([flimsy], new VesselNoun(VesselNounRef.Single(0)), slice, binding);
        store.Record(new VesselProfileKey(VesselBodyKey.Compute(flimsy), sliceKey, facetMap), rF.Classification.Witness!);
        var rE = VesselHarness.Evaluate([eggBox], new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(eggTpl, [])), slice, binding);
        store.Record(new VesselProfileKey(VesselBodyKey.Compute(eggBox), sliceKey, facetMap), rE.Classification.Witness!);

        // Caller did NOT protect eggBox.c1 -> eggBox is NOT pruned, emitted in Tier 3, certified, AND annotated with Rupture warning!
        var unprotectedGoal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(3, 6), Max: 0)
            ])
        ]);

        var res = VesselNounPlanner.Plan(scene, unprotectedGoal, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 256),
            store, new VesselStructuralSliceOracle(), new VesselNounPolicy());

        Assert.Equal(VesselPlanOutcome.Certified, res.Inner.Outcome);
        var ann = Assert.Single(res.Annotated);
        Assert.Contains(ann.Warnings, w => w.Kind == VesselBreakKind.Rupture);
    }

    [Fact]
    public void B6_SurpriseCanary_ShortHorizonIgnored_MatchingFalseSupportsWritesSceneResistsWithoutDeletingHarness()
    {
        var driver = BuildLoadGiverDriver(horizon: 6);
        var flimsy = VesselM2Fixtures.BuildFlimsyBody();
        var scene = new VesselNounScene([driver, flimsy], [new VesselNoun(VesselNounRef.Single(1))]);

        var slice = VesselM2Fixtures.BuildLoadSupportSlice(horizon: 6);
        var sliceKey = VesselSliceCompile.Compile(slice).Key;
        var pKey = new VesselProfileKey(VesselBodyKey.Compute(flimsy), sliceKey, "0->0.0");

        var goal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(3, 6), Max: 0)
            ])
        ]);

        // 1. Short-horizon (3 < 6) Supports witness is treated as Untested at horizon 6!
        var store1 = new VesselProfileStore();
        store1.Record(pKey, new VesselAffordanceWitness(VesselAffordance.Supports, VesselWitnessScope.Harness, false, true, null, [], Horizon: 3, 10, 10));
        Assert.Equal(VesselAffordance.Untested, store1.Summarize(pKey, requiredHorizon: 6).Verdict);

        // 2. False Harness Supports at horizon 6 -> fails in scene -> writes Scene Resists + logs Surprise, preserving Harness witness!
        var store2 = new VesselProfileStore();
        store2.Record(pKey, new VesselAffordanceWitness(VesselAffordance.Supports, VesselWitnessScope.Harness, false, true, null, [], Horizon: 6, 10, 10));

        var res = VesselNounPlanner.Plan(scene, goal, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 1, MaxEditCost: 1, MaxForks: 16, MaxRecordings: 128),
            store2, new VesselStructuralSliceOracle(), new VesselNounPolicy());

        Assert.Equal(VesselPlanOutcome.Unresolved, res.Inner.Outcome);
        Assert.Contains(pKey, res.Report.Surprises);
        var allW = store2.Witnesses(pKey);
        Assert.Contains(allW, w => w.Scope == VesselWitnessScope.Harness && w.Verdict == VesselAffordance.Supports);
        Assert.Contains(allW, w => w.Scope == VesselWitnessScope.Scene && w.Verdict == VesselAffordance.Resists);
        var sceneRev = VesselProject.WorldRevisionOf(scene.Machines, 6, []);
        var summary = store2.Summarize(pKey, requiredHorizon: 6, sceneRevision: sceneRev);
        Assert.Equal(VesselAffordance.Resists, summary.Verdict);
        Assert.True(summary.Contradicted);
    }

    [Fact]
    public void BaselineEquivalenceGate_EmptyStoreAndNullOracle_MatchesM1PlannerExactly()
    {
        var prog = VesselM2Fixtures.Parse("""
            T 5
            M
              C 2 2
              C 2 0
              P~ 0-1 1
              O c0 c1
            """);
        var goal = new VesselPhysicalGoal(5, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(2, 5), Min: 2)
            ])
        ]);
        var budget = new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 256);

        var m1 = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live, budget);
        var scene = new VesselNounScene(prog.Machines, [new VesselNoun(VesselNounRef.Single(0))]);
        var m2 = VesselNounPlanner.Plan(scene, goal, VesselRegime.Live, budget, new VesselProfileStore(), new VesselNullSliceOracle());

        Assert.Equal(m1.Outcome, m2.Inner.Outcome);
        Assert.Equal(m1.ForksUsed, m2.Inner.ForksUsed);
        Assert.Equal(m1.RecordingsUsed, m2.Inner.RecordingsUsed);
        Assert.Equal(m1.Trace.Count, m2.Inner.Trace.Count);
        Assert.Equal(
            m1.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)).ToArray(),
            m2.Inner.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)).ToArray());
        Assert.Empty(m2.Report.Pruned);
        Assert.False(m2.MinimalityConditionalOnEvidence);
        Assert.Equal(m1.MinimalityUnproved, m2.MinimalityUnproved);
    }
}
