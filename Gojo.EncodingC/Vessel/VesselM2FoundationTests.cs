using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Stage M2.0 foundation gates: pre-recording metering, truncation honesty,
/// exact relabel-invariant canonical body keys, coarse prefilter non-aliasing,
/// sparse 4-valued profile ledger truth table, Unknown provenance, and Target field population.</summary>
public sealed class VesselM2FoundationTests
{
    private static VesselProgram Parse(string src) => VesselParser.Parse(src);

    [Fact]
    public void EveryRecordingReservedBeforeExecution_MatchesIndependentCount_IncludingPassivityAndSensitivity()
    {
        // 1. Single-case count clause: 2 recordings (PressureRead + Project)
        var p1 = Parse("""
            T 4
            M
              C 2 2
              C 2 0
              P 0-1 1
              O c0 c1
            """);
        var goal1 = new VesselPhysicalGoal(4, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(2, 4), Min: 2)
            ])
        ]);
        var m1 = new VesselReplayMeter(maxRecordings: 10);
        var cert1 = VesselCertify.Path(p1.Machines, VesselPath.Empty, goal1, meter: m1);
        Assert.Equal(VesselGoalVerdict.Reached, cert1.Verdict);
        Assert.Equal(2, cert1.Recordings);
        Assert.Equal(2, m1.RecordingsReserved);
        Assert.False(cert1.MeterExhausted);

        // 2. Expectation + Passivity clause: 2 (base) + 1 (expectation) + 2 (CheckPassivity) = 5 recordings
        var body = Parse("""
            T 4
            M
              C 3 3
              C *
              O c0
            """).Machines[0];
        var observer = Parse("""
            T 4
            M
              C ?
              L n0 3
              O L0
            """).Machines[0];
        var attached = VesselExpectation.Attach(
            VesselAssembly.Of([body]),
            VesselAssembly.Of([observer]),
            [new VesselPartBinding(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]);
        Assert.NotNull(attached.Assembly);
        var asm = attached.Assembly!;
        var expProj = new VesselProjection([new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0))]);
        var expContract = new VesselExpectationContract(
            new VesselLaneTest(0, VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter)),
            HoldFrom: 1);
        var goal2 = new VesselPhysicalGoal(4, [
            new VesselGoalCase([], [], [
                new VesselExpectationGoalClause(expProj, expContract),
                new VesselPassivityGoalClause([1])
            ])
        ]);
        var m2 = new VesselReplayMeter(maxRecordings: 10);
        var cert2 = VesselCertify.Path(asm.Machines, VesselPath.Empty, goal2, asm, m2);
        Assert.Equal(VesselGoalVerdict.Reached, cert2.Verdict);
        Assert.Equal(5, cert2.Recordings);
        Assert.Equal(5, m2.RecordingsReserved);

        // 3. Multi-case Repair with binder sensitivity scan (EmitPipeCondition adds 2 recordings per scan)
        var p3 = Parse("""
            T 4
            M
              C 2 2
              C 2 0
              P 0-1 1
              L n0 1
              O c0 c1 L0
            M
              C 0.1
              C 2 0
              P 0-1 1
              O c1
            """);
        var goal3 = new VesselPhysicalGoal(4, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(2, 4), Min: 1)
            ]),
            new VesselGoalCase([new VesselTimedEdit(0, 0, "cut 0")], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(1, 4), Max: 0)
            ])
        ]);
        var m3 = new VesselReplayMeter(maxRecordings: 100);
        var res3 = VesselPlanner.Plan(p3.Machines, goal3, VesselRegime.Repair,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 3, MaxForks: 16, MaxRecordings: 100),
            meter: m3);
        Assert.Equal(m3.RecordingsReserved, res3.RecordingsUsed);
        Assert.True(res3.RecordingsUsed >= 4);
    }

    [Fact]
    public void TruncationCannotWriteResists_MeterExhaustionStopsCleanlyAsUnresolved()
    {
        var p = Parse("""
            T 5
            M
              C 2 2
              C 2 0
              P~ 0-1 1
              O c0 c1
            """);
        var goal = new VesselPhysicalGoal(5, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(2, 5), Min: 1)
            ])
        ]);

        // Cap at 1 recording (less than the 2 needed for PressureRead + Project) -> stops BEFORE running any recording!
        var tightMeter = new VesselReplayMeter(maxRecordings: 1);
        var cert = VesselCertify.Path(p.Machines, VesselPath.Empty, goal, meter: tightMeter);
        Assert.Equal(VesselGoalVerdict.Unresolved, cert.Verdict);
        Assert.True(cert.MeterExhausted);
        Assert.Equal(0, cert.Recordings);
        Assert.Equal(0, tightMeter.RecordingsReserved);
        Assert.True(tightMeter.Exhausted);

        // Planner with MaxRecordings = 3 allows baseline (2) but stops before first candidate (needs 2 more -> 4 > 3)
        var planRes = VesselPlanner.Plan(p.Machines, goal, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 3));
        Assert.Equal(VesselPlanOutcome.Unresolved, planRes.Outcome);
        Assert.Equal(VesselPlanCause.BudgetExhausted, planRes.Cause);
        Assert.True(planRes.MinimalityUnproved);
        Assert.True(planRes.RecordingsUsed <= 3);
    }

    [Fact]
    public void BodyKey_RelabelInvariant_Across20RandomRenumberings_Of5Fixtures()
    {
        string[] fixtures =
        [
            """
            T 4
            M
              C 4 3
              C 2 0
              C *
              P 0-1 1
              P~ 1-2 1
              L n0 2
              O c0 c1 L0
            """,
            """
            T 4
            M
              C 3 2
              C 3 1
              C *
              P 0-2 1 ?L0:+
              P 1-2 1 ?L0:+
              L n0 1
              O c0 c1
            """,
            """
            T 4
            M -
              C 5 0
              C 2 2
              C 4 1
              P 1-0 1
              P 0-2 1
              L n0 2
              O c2 c0
            """,
            """
            T 4
            M
              C 3 3
              C 3 0
              C 3 0
              C *
              P 0-1 1
              P 1-2 1
              P~ 2-3 1 ^L0:+
              L n1 2
              O c0 c2
            """,
            """
            T 4
            M
              C 4 1
              C 4 2
              C 4 0
              P 0-2 1
              P 1-2 1
              O c0 c1 c2
            """
        ];

        var rng = new Random(20261204);
        foreach (var src in fixtures)
        {
            var m = Parse(src).Machines[0];
            var baseKey = VesselBodyKey.Compute(m);
            Assert.False(baseKey.Unique);

            var n = m.Cap.Count;
            for (var trial = 0; trial < 20; trial++)
            {
                var perm = Enumerable.Range(0, n).ToArray();
                for (var i = n - 1; i > 0; i--)
                {
                    var j = rng.Next(i + 1);
                    (perm[i], perm[j]) = (perm[j], perm[i]);
                }
                var renumbered = VesselBodyKey.RenumberCells(m, perm);
                var renKey = VesselBodyKey.Compute(renumbered);
                Assert.Equal(baseKey.Structure, renKey.Structure);
                Assert.Equal(baseKey.State, renKey.State);
                Assert.Equal(VesselShapeBucket.Of(m), VesselShapeBucket.Of(renumbered));
            }
        }
    }

    [Fact]
    public void BodyKey_Distinguishes10NearMissPairs_AndSeparatesStructureFromState()
    {
        (string A, string B, bool SameStructure)[] pairs =
        [
            // 1. Same structure, different InitialN (full vs empty bucket)
            ("T 4\nM\n  C 3 3\n  C *\n  O c0\n", "T 4\nM\n  C 3 0\n  C *\n  O c0\n", true),
            // 2. Different capacity (cap 3 vs cap 4)
            ("T 4\nM\n  C 3 0\n  C *\n  O c0\n", "T 4\nM\n  C 4 0\n  C *\n  O c0\n", false),
            // 3. Active pipe vs dormant spare
            ("T 4\nM\n  C 3 3\n  C *\n  P 0-1 1\n  O c0\n", "T 4\nM\n  C 3 3\n  C *\n  P~ 0-1 1\n  O c0\n", false),
            // 4. Opposite pipe direction
            ("T 4\nM\n  C 3 0\n  C 3 0\n  P 0-1 1\n  O c0 c1\n", "T 4\nM\n  C 3 0\n  C 3 0\n  P 1-0 1\n  O c0 c1\n", false),
            // 5. Different pipe width
            ("T 4\nM\n  C 3 3\n  C 3 0\n  P 0-1 1\n  O c0\n", "T 4\nM\n  C 3 3\n  C 3 0\n  P 0-1 2\n  O c0\n", false),
            // 6. Different orientation (M vs M -)
            ("T 4\nM\n  C 3 0\n  L n0 1\n  O c0 L0\n", "T 4\nM -\n  C 3 0\n  L n0 1\n  O c0 L0\n", false),
            // 7. Different landmark threshold
            ("T 4\nM\n  C 4 0\n  L n0 1\n  O c0 L0\n", "T 4\nM\n  C 4 0\n  L n0 2\n  O c0 L0\n", false),
            // 8. Different port order (O c0 c1 vs O c1 c0)
            ("T 4\nM\n  C 3 0\n  C 2 0\n  O c0 c1\n", "T 4\nM\n  C 3 0\n  C 2 0\n  O c1 c0\n", false),
            // 9. Different pipe execution order (priority matters on contention!)
            ("T 4\nM\n  C 1 1\n  C 2 0\n  C 2 0\n  P 0-1 1\n  P 0-2 1\n  O c1 c2\n",
             "T 4\nM\n  C 1 1\n  C 2 0\n  C 2 0\n  P 0-2 1\n  P 0-1 1\n  O c1 c2\n", false),
            // 10. Equal ShapeBucket but different wiring (shared store vs separate stores with same cell/pipe counts!)
            ("T 4\nM\n  C 3 0\n  C 3 0\n  C 3 0\n  C 3 0\n  P 0-2 1\n  P 0-3 1\n  O c2 c3\n",
             "T 4\nM\n  C 3 0\n  C 3 0\n  C 3 0\n  C 3 0\n  P 0-2 1\n  P 1-3 1\n  O c2 c3\n", false)
        ];

        for (var i = 0; i < pairs.Length; i++)
        {
            var mA = Parse(pairs[i].A).Machines[0];
            var mB = Parse(pairs[i].B).Machines[0];
            var kA = VesselBodyKey.Compute(mA);
            var kB = VesselBodyKey.Compute(mB);

            if (pairs[i].SameStructure)
            {
                Assert.Equal(kA.Structure, kB.Structure);
                Assert.NotEqual(kA.State, kB.State);
            }
            else
            {
                Assert.NotEqual(kA.Structure, kB.Structure);
                Assert.NotEqual(kA.State, kB.State);
            }
        }

        // Pair 10 specifically proves EqualPrefilterCannotAliasDifferentContext: same ShapeBucket, different BodyKey!
        var mShared = Parse(pairs[9].A).Machines[0];
        var mSplit = Parse(pairs[9].B).Machines[0];
        Assert.Equal(VesselShapeBucket.Of(mShared), VesselShapeBucket.Of(mSplit));
        Assert.NotEqual(VesselBodyKey.Compute(mShared), VesselBodyKey.Compute(mSplit));
    }

    [Fact]
    public void BodyKey_CapHit_ReturnsUnique_WithZeroSharing()
    {
        // 7 identical disconnected cells -> 7! = 5040 > 720 -> triggers Unique fallback
        var m = Parse("""
            T 2
            M
              C 1 0
              C 1 0
              C 1 0
              C 1 0
              C 1 0
              C 1 0
              C 1 0
            """).Machines[0];
        var k1 = VesselBodyKey.Compute(m, maxPermutations: 720);
        var k2 = VesselBodyKey.Compute(m, maxPermutations: 720);
        Assert.True(k1.Unique);
        Assert.True(k2.Unique);
        Assert.NotEqual(k1, k2);
    }

    [Fact]
    public void ProfileStore_SummarizeTruthTable_AndNoHistoryIsUnknown()
    {
        var m = Parse("T 4\nM\n  C 3 3\n  O c0\n").Machines[0];
        var noun = new VesselNoun(VesselNounRef.Single(0), Origin: null);
        Assert.Null(noun.Origin); // Missing history is Unknown, never Intact!

        var store = new VesselProfileStore();
        var key = new VesselProfileKey(noun.BodyKeyOf([m]), new VesselSliceKey("S0"), "0->0");

        // 1. Empty -> Untested
        Assert.Equal(VesselAffordance.Untested, store.Summarize(key, requiredHorizon: 4).Verdict);

        // 2. Reject storing Untested directly
        Assert.Throws<ArgumentException>(() =>
            store.Record(key, new VesselAffordanceWitness(VesselAffordance.Untested, VesselWitnessScope.Harness, false, false, null, [], 4, 1, 1)));

        // 3. Supports at horizon 4 -> Supports at 4, Untested at 8!
        store.Record(key, new VesselAffordanceWitness(VesselAffordance.Supports, VesselWitnessScope.Harness, false, true, null, [], 4, 100, 100));
        var s4 = store.Summarize(key, requiredHorizon: 4);
        Assert.Equal(VesselAffordance.Supports, s4.Verdict);
        Assert.False(s4.Contradicted);
        Assert.Equal(VesselAffordance.Untested, store.Summarize(key, requiredHorizon: 8).Verdict);

        // 4. Scene witness with revision 200 applies only when sceneRevision == 200
        store.Record(key, new VesselAffordanceWitness(VesselAffordance.Resists, VesselWitnessScope.Scene, false, false, VesselResistCause.GateClosed, [], 6, 200, 200));
        Assert.Equal(VesselAffordance.Supports, store.Summarize(key, requiredHorizon: 4, sceneRevision: 999).Verdict);
        var sScene = store.Summarize(key, requiredHorizon: 4, sceneRevision: 200);
        Assert.Equal(VesselAffordance.Resists, sScene.Verdict);
        Assert.True(sScene.Contradicted);
        Assert.Equal(VesselResistCause.GateClosed, sScene.Resist);

        // 5. Breaks dominates Supports and preserves collateral + Contradicted flag
        var col = new VesselCollateral(VesselBreakKind.Rupture, 0, new VesselRef(VesselRefKind.Cell, 0), 2, PipeIndex: 1);
        store.Record(key, new VesselAffordanceWitness(VesselAffordance.Breaks, VesselWitnessScope.Harness, false, true, null, [col], 6, 100, 100));
        var sBreak = store.Summarize(key, requiredHorizon: 4);
        Assert.Equal(VesselAffordance.Breaks, sBreak.Verdict);
        Assert.True(sBreak.Contradicted);
        Assert.Single(sBreak.Collateral);
        Assert.Equal(VesselBreakKind.Rupture, sBreak.Collateral[0].Kind);
    }

    [Fact]
    public void TargetField_PopulatedOnCrossMachineBindings_WithoutStringParsing()
    {
        var p = Parse("""
            T 4
            M
              C ?
              C 2 2
              P 1-0 1
              O c1
            M
              C 4 0
              O c0
            """);
        var goal = new VesselPhysicalGoal(4, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(3, 4), Max: 0)
            ])
        ]);
        var c0 = VesselCertify.Path(p.Machines, VesselPath.Empty, goal);
        var anchors = VesselStaticBindingSource.ExtractAnchors(p.Machines, c0, goal);
        var openAnchor = anchors.First(a => a.Kind == VesselAnchorKind.OpenSlot);
        var bindings = new VesselStaticBindingSource()
            .Candidates(openAnchor, p.Machines, c0, goal, VesselRegime.Live, null)
            .ToList();
        var plugBinding = Assert.Single(bindings);
        Assert.Equal(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), plugBinding.Target);

        // BuildCrossMachineRoute also populates Target
        var route = VesselSkeletons.BuildCrossMachineRoute(p.Machines, 1, 0, 0, null, 1, pipeTargetsOwnerCell: true);
        Assert.NotNull(route);
        Assert.Equal(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), route!.Target);
    }
}
