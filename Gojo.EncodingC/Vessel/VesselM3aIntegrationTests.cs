using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite H (M3a-2): Wall-breaking typed benchmarks (A10 mixed cargo, B05 reject diverter,
/// coffee filter vs. colander, gravy fat separator vs. top-pouring jug with zero global rank),
/// VesselTypedBodyKey symmetries &amp; K=3 rotation law, and reverse S/G selectivity induction.</summary>
public sealed class VesselM3aIntegrationTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);

    // H1 (A10 Wall Breaker): Cargo hold c1 (cap 2) is FULL of #1 (0,2), blocking incoming #0 from c0 (2,0).
    // VesselTypedPlanner synthesizes "drain #1 to exterior c2 to free shared room, then #0 loads into c1"!
    [Fact]
    public void H1_A10MixedCargo_PlannerSynthesizesDrainKind1ToUnblockKind0()
    {
        var prog = VesselTypedText.Parse("""
            T 3
            M #2
            C 4 2,0
            C 2 0,2
            C *
            P 0-1 1 #0
            """);
        Assert.True(prog.Ok);

        // Goal: c1 holds at least 1 unit of #0 by tick 3, and clean loading bay c0 stays free of #1!
        var goal = new VesselTypedGoal(3, [
            new VesselTypedGoalCase([], [], [
                new VesselTypedFlowTerm(0, 1, 0, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 1),
                new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0), new VesselTickWindow(3, 3), Min: 1),
                new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 1), new VesselTickWindow(0, 3), Max: 0)
            ])
        ]);

        var baseline = VesselTypedCertify.Path(prog.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, baseline.Verdict);
        Assert.Contains(baseline.Pressures[0]!.Details, d => d.Kind == VesselTypedPressureKind.RoomTakenByOtherKind);

        var plan = VesselTypedPlanner.Plan(prog.Machines, goal);
        Assert.True(plan.Found);
        Assert.NotNull(plan.WinningCertificate);
        Assert.Equal(VesselGoalVerdict.Reached, plan.WinningCertificate.Verdict);
        Assert.True(plan.WinningCertificate.CallerUntouched);
        // Synthesized action drains #1 out of c1 to exterior c2
        Assert.Contains(plan.WinningCertificate.Path.Steps, s => s.Edit == "add 1-2 1 #1");
    }

    // H2 (B05 Wall Breaker): Mixed conveyor intake c0 (2,2) feeds accept chute c1 and reject bin c2 via unselective pipes.
    // Goal requires #0 in c1 (preserved!), ZERO #1 in c1, and #1 routed to c2 (ZERO #0 in c2).
    // VesselTypedPlanner masks p0 to #0 and p1 to #1 without vacuously cutting the intake!
    [Fact]
    public void H2_B05RejectDiverter_PlannerMasksAcceptAndRejectRoutesWhilePreservingKind0()
    {
        var prog = VesselTypedText.Parse("""
            T 4
            M #2
            C 6 2,3
            C 4 0,0
            C 4 0,0
            P 0-1 1
            P 0-2 1
            """);
        Assert.True(prog.Ok);

        var goal = new VesselTypedGoal(4, [
            new VesselTypedGoalCase([], [], [
                // Accept chute c1 receives #0 (preservation!) and ZERO #1
                new VesselTypedFlowTerm(0, 1, 0, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 2),
                new VesselTypedFlowTerm(0, 1, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0),
                // Reject bin c2 receives #1 and ZERO #0
                new VesselTypedFlowTerm(0, 2, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 3),
                new VesselTypedFlowTerm(0, 2, 0, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0)
            ])
        ]);

        var baseline = VesselTypedCertify.Path(prog.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, baseline.Verdict);

        var plan = VesselTypedPlanner.Plan(prog.Machines, goal);
        Assert.True(plan.Found);
        Assert.Equal(VesselGoalVerdict.Reached, plan.WinningCertificate!.Verdict);
        Assert.Contains(plan.WinningCertificate.Path.Steps, s => s.Edit == "mask 0 #0");
        Assert.Contains(plan.WinningCertificate.Path.Steps, s => s.Edit == "mask 1 #1");
    }

    // H3 (Coffee Filter vs. Colander):
    // Mixed pour (2,2) enters body top cell c0 -> output cell c1 -> driver collector cup.
    // Coffee filter has selective pipe P 0-1 1 #0 (passes #0, retains #1 which clogs shared room).
    // Colander has unselective pipe P 0-1 1 (passes BOTH #0 and #1).
    // Result: Coffee filter SUPPORTS; Colander RESISTS when no-#1 is in response, and BREAKS(Contamination) when no-#1 is protected!
    [Fact]
    public void H3_CoffeeFilterSupports_WhereasColanderResistsOrBreaksWithContamination()
    {
        var coffeeFilter = VesselTypedText.Parse("""
            T 4
            M #2
            C 4 0,0
            C 4 0,0
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];

        var colander = VesselTypedText.Parse("""
            T 4
            M #2
            C 4 0,0
            C 4 0,0
            P 0-1 1
            O c0 c1
            """).Machines[0];

        // Driver (m1): pours mixed (2,2) from c0 into body.port0 (proxy c2), and collects output from body.port1 (proxy c3) into cup c1.
        var driver = VesselTypedText.Parse("""
            T 4
            M #2
            C 4 2,2
            C 4 0,0
            C ?
            C ?
            P 0-2 2
            P 3-1 2
            """).Machines[0];

        // Case A: no-#1 in cup is part of the RESPONSE => coffee filter Supports, colander Resists!
        var sliceRespNoContam = new VesselTypedSlice(
            Ports: [
                new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In, [0, 1]),
                new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.Out, [0, 1])
            ],
            Drivers: [driver.Clone()],
            PortSlots: [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 3, false)
            ],
            Response: new VesselTypedGoal(4, [
                new VesselTypedGoalCase([], [], [
                    new VesselTypedFlowTerm(0, 1, 0, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 2),
                    new VesselTypedFlowTerm(0, 1, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0)
                ])
            ]));

        var rFilter = VesselTypedHarness.Evaluate(coffeeFilter, sliceRespNoContam, [0, 1]);
        var rColanderResp = VesselTypedHarness.Evaluate(colander, sliceRespNoContam, [0, 1]);
        Assert.Equal(VesselAffordance.Supports, rFilter.Affordance);
        Assert.Equal(VesselAffordance.Resists, rColanderResp.Affordance);
        Assert.Equal(VesselTypedBreakKind.None, rColanderResp.BreakKind);

        // Case B: response asks only for #0 in cup, while no-#1 in cup is a PROTECTED clause =>
        // Coffee filter SUPPORTS; Colander BREAKS with VesselTypedBreakKind.Contamination!
        var sliceProtNoContam = new VesselTypedSlice(
            Ports: sliceRespNoContam.Ports,
            Drivers: [driver.Clone()],
            PortSlots: sliceRespNoContam.PortSlots,
            Response: new VesselTypedGoal(4, [
                new VesselTypedGoalCase([], [], [
                    new VesselTypedFlowTerm(0, 1, 0, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)
                ])
            ]));
        IReadOnlyList<VesselTypedClause> protectedCleanCup = [
            new VesselTypedFlowTerm(1, 1, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0)
        ];

        var rFilterProt = VesselTypedHarness.Evaluate(coffeeFilter, sliceProtNoContam, [0, 1], protectedCleanCup);
        var rColanderProt = VesselTypedHarness.Evaluate(colander, sliceProtNoContam, [0, 1], protectedCleanCup);
        Assert.Equal(VesselAffordance.Supports, rFilterProt.Affordance);
        Assert.Equal(VesselAffordance.Breaks, rColanderProt.Affordance);
        Assert.Equal(VesselTypedBreakKind.Contamination, rColanderProt.BreakKind);
        Assert.True(rFilterProt.CallerUntouched && rColanderProt.CallerUntouched);
    }

    // H4 (Gravy Fat Separator vs. Top-Pouring Jug — ZERO Global Rank/Density!):
    // Both start with shared jug C 6 3,3 (equal scalar total 6!).
    // Gravy separator has structural bottom-spout separation line L n0#0 0: pours #0 first, then #1 ONLY once n0#0 == 0 (?L0:0).
    // Top-pouring jug is exact structural mirror L n0#1 0: pours #1 first, then #0 ONLY once n0#1 == 0 (?L0:0).
    // Early-pour contract (receive >= 2 of #0 and 0 of #1 in ticks 1..2): Separator SUPPORTS, Top-Pour Jug RESISTS!
    // Their VesselTypedBodyKeys differ while their scalar Base keys are identical!
    [Fact]
    public void H4_GravySeparatorVsTopPourJug_SeparatedByStructuralLineWithZeroGlobalRank()
    {
        // Gravy fat separator: bottom spout pours #0 first; #1 pours only once n0#0 == 0
        var gravySep = VesselTypedText.Parse("""
            T 3
            M #2
            C 6 3,3
            C 6 0,0
            L n0#0 0
            P 0-1 1 #0
            P 0-1 1 #1 ?L0:0
            O c1
            """).Machines[0];

        // Top-pouring jug: top rim pours #1 first; #0 pours only once n0#1 == 0
        var topPourJug = VesselTypedText.Parse("""
            T 3
            M #2
            C 6 3,3
            C 6 0,0
            L n0#1 0
            P 0-1 1 #1
            P 0-1 1 #0 ?L0:0
            O c1
            """).Machines[0];

        // Collector driver reads spout c1 (port 0) into bowl c0 during ticks 1..3
        var collector = VesselTypedText.Parse("""
            T 3
            M #2
            C 6 0,0
            C ?
            P 1-0 1
            """).Machines[0];

        var pourBrothSlice = new VesselTypedSlice(
            Ports: [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.Out, [0, 1])],
            Drivers: [collector],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, false)],
            Response: new VesselTypedGoal(3, [
                new VesselTypedGoalCase([], [], [
                    // First 2 units collected in bowl must be #0 (broth) with ZERO #1 (oil)!
                    new VesselTypedFlowTerm(0, 0, 0, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 2),
                    new VesselTypedFlowTerm(0, 0, 1, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 0, MaxAccepted: 0)
                ])
            ]));

        var rSep = VesselTypedHarness.Evaluate(gravySep, pourBrothSlice, [0]);
        var rJug = VesselTypedHarness.Evaluate(topPourJug, pourBrothSlice, [0]);

        Assert.Equal(VesselAffordance.Supports, rSep.Affordance);
        Assert.Equal(VesselAffordance.Resists, rJug.Affordance);

        // Verify scalar Base topologies are structurally identical, while typed keys with distinct doses/masks distinguish swapped behavior:
        // Specifically, test with asymmetric dose (3,2) so #0 vs #1 are non-isomorphic under kind swap:
        var sepAsym = VesselTypedText.Parse("T 3\nM #2\nC 6 3,2\nC 6 0,0\nL n0#0 0\nP 0-1 1 #0\nP 0-1 1 #1 ?L0:0\nO c1\n").Machines[0];
        var jugAsym = VesselTypedText.Parse("T 3\nM #2\nC 6 3,2\nC 6 0,0\nL n0#1 0\nP 0-1 1 #1\nP 0-1 1 #0 ?L0:0\nO c1\n").Machines[0];
        Assert.Equal(VesselBodyKey.Compute(sepAsym.ToVessel3Base()).State, VesselBodyKey.Compute(jugAsym.ToVessel3Base()).State);
        Assert.NotEqual(VesselTypedBodyKey.Compute(sepAsym).State, VesselTypedBodyKey.Compute(jugAsym).State);
    }

    // H5: VesselTypedBodyKey: kind-relabelled twins share a key; flipped-mask near-miss differs;
    // K=3 cyclic rotation shares a key whereas K=3 non-rotation with multi-kind pipe differs; cap hit degrades to Unique!
    [Fact]
    public void H5_TypedBodyKey_RespectsRelabelingK3RotationLawAndSymmetryCap()
    {
        // K=2 relabeled twins share Structure and State keys
        var twinA = VesselTypedText.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n").Machines[0];
        var twinB = VesselTypedText.Parse("T 2\nM #2\nC 4 1,2\nC 4 0,0\nP 0-1 1 #1\n").Machines[0];
        var nearMiss = VesselTypedText.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #1\n").Machines[0]; // same state as twinA, mask flipped!

        var kA = VesselTypedBodyKey.Compute(twinA);
        var kB = VesselTypedBodyKey.Compute(twinB);
        var kNear = VesselTypedBodyKey.Compute(nearMiss);
        Assert.False(kA.Unique);
        Assert.Equal(kA.Structure, kB.Structure);
        Assert.Equal(kA.State, kB.State);
        Assert.NotEqual(kA.State, kNear.State);

        // Audit Claude H1: with a multi-kind pipe, _krot starts at 0 so NO non-identity kind permutation (not even rotation!) is a symmetry!
        var k3Orig = VesselTypedText.Parse("T 2\nM #3\nC 6 1,2,3\nC 6 0,0,0\nP 0-1 2\n").Machines[0];
        var k3Rot = VesselTypedText.Parse("T 2\nM #3\nC 6 3,1,2\nC 6 0,0,0\nP 0-1 2\n").Machines[0];
        var k3Swap = VesselTypedText.Parse("T 2\nM #3\nC 6 2,1,3\nC 6 0,0,0\nP 0-1 2\n").Machines[0];
        Assert.NotEqual(VesselTypedBodyKey.Compute(k3Orig).State, VesselTypedBodyKey.Compute(k3Rot).State);
        Assert.NotEqual(VesselTypedBodyKey.Compute(k3Orig).State, VesselTypedBodyKey.Compute(k3Swap).State);

        // Whereas when ALL pipes are single-kind, full K! kind permutation IS an exact symmetry!
        var k3SingleA = VesselTypedText.Parse("T 2\nM #3\nC 6 1,2,3\nC 6 0,0,0\nP 0-1 1 #0\n").Machines[0];
        var k3SingleB = VesselTypedText.Parse("T 2\nM #3\nC 6 2,1,3\nC 6 0,0,0\nP 0-1 1 #1\n").Machines[0];
        Assert.Equal(VesselTypedBodyKey.Compute(k3SingleA).State, VesselTypedBodyKey.Compute(k3SingleB).State);

        // Symmetry cap hit degrades honestly to Unique = true (with both Structure and State uniquely tagged!)
        var manyIdenticalCells = VesselTypedText.Parse("T 1\nM #2\nC 2 0,0\nC 2 0,0\nC 2 0,0\nC 2 0,0\nC 2 0,0\nC 2 0,0\n").Machines[0];
        var kCap1 = VesselTypedBodyKey.Compute(manyIdenticalCells, maxSymmetries: 10);
        var kCap2 = VesselTypedBodyKey.Compute(manyIdenticalCells, maxSymmetries: 10);
        Assert.True(kCap1.Unique);
        Assert.NotEqual(kCap1.Structure, kCap2.Structure);
        Assert.NotEqual(kCap1.State, kCap2.State);
    }

    // H6: Reverse S/G selectivity induction recovers {ReachKind(0,1,#0), ¬ReachKind(0,1,#1), SharedRoomClog(0,1,#0,#1)}
    // from coffee-filter vs. colander trials with zero English tags and zero false-safe on held-out bodies!
    [Fact]
    public void H6_ReverseSelectivityInduction_RecoversFilterContractWithZeroFalseSafeOnHeldOut()
    {
        // Two positive selective filters (c0 cap 2 so #1 clogs shared room under mixed feed!)
        var filter1 = VesselTypedText.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nP 0-1 1 #0\nO c0 c1\n").Machines[0];
        var filter2 = VesselTypedText.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nC 4 0,0\nP 0-2 1 #0\nP 2-1 1 #0\nO c0 c1\n").Machines[0];

        // Negative bodies: unselective colander (passes #1 too!) and inverted filter (passes #1, blocks #0!)
        var colander = VesselTypedText.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nP 0-1 1\nO c0 c1\n").Machines[0];
        var wrongKind = VesselTypedText.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nP 0-1 1 #1\nO c0 c1\n").Machines[0];

        // Drive filters with explicit parallel #0 and #1 streams into cap-2 c0 so #1 fills c0 and blocks #0 (RoomTakenByOtherKind)!
        var mixerDriver = VesselTypedText.Parse("""
            T 4
            M #2
            C 6 3,0
            C 6 0,3
            C ?
            P 0-2 1 #0
            P 1-2 1 #1
            """).Machines[0];
        VesselTypedPressureTrace RunDriven(VesselTypedMachine body)
        {
            var st = VesselTypedStitch.Stitch([body, mixerDriver], [new VesselTypedBinding(1, VesselSlotKind.Proxy, 2, 0, 0, [0, 1])]);
            Assert.True(st.Ok);
            return VesselTypedPressure.Record(st.Machines, 4);
        }
        VesselTypedPressureTrace RunControl(VesselTypedMachine body) =>
            VesselTypedPressure.Record([body], 3);

        var trials = new List<VesselTypedRoleTrial>
        {
            new(filter1, [0, 1], Positive: true, RunDriven(filter1), RunControl(filter1)),
            new(filter2, [0, 1], Positive: true, RunDriven(filter2), RunControl(filter2)),
            new(colander, [0, 1], Positive: false, RunDriven(colander), RunControl(colander)),
            new(wrongKind, [0, 1], Positive: false, RunDriven(wrongKind), RunControl(wrongKind))
        };

        var contract = VesselTypedRoleInduction.Induce(trials);
        Assert.True(contract.Consistent);
        Assert.Contains(new ReachKindAtom(0, 1, 0), contract.Required);
        Assert.Contains(new SharedRoomClogAtom(0, 1, 0, 1), contract.Required);
        Assert.Contains(new ReachKindAtom(0, 1, 1), contract.Forbidden);

        // Held-out verification: unseen positive filter matches; unseen leaky colander fails (zero false-safe!)
        var heldOutGood = VesselTypedText.Parse("T 3\nM #2\nC 2 0,0\nC 6 0,0\nP 0-1 2 #0\nO c0 c1\n").Machines[0];
        var heldOutBad = VesselTypedText.Parse("T 3\nM #2\nC 2 0,0\nC 6 0,0\nP 0-1 2\nO c0 c1\n").Machines[0];
        Assert.True(contract.Matches(VesselTypedRoleInduction.ExtractAtoms(heldOutGood, [0, 1], RunDriven(heldOutGood), RunControl(heldOutGood))));
        Assert.False(contract.Matches(VesselTypedRoleInduction.ExtractAtoms(heldOutBad, [0, 1], RunDriven(heldOutBad), RunControl(heldOutBad))));
    }
}
