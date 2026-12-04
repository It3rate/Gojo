using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite H (Core V4): Wall-breaking typed benchmarks (A10 mixed cargo, B05 reject diverter,
/// coffee filter vs. colander, gravy fat separator vs. top-pouring jug with zero global rank),
/// VesselBodyKey V4 symmetries &amp; _krot law, and reverse S/G selectivity induction.</summary>
public sealed class VesselM3aIntegrationTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);

    private static VesselMachine ToScalarBase(VesselMachine m)
    {
        var c = m.Clone();
        c.KindCount = 1;
        c.InitialVec.Clear();
        c.CellDisciplines.Clear();
        c.InitialParcels.Clear();
        c.ProxyKindMaps.Clear();
        foreach (var p in c.Pipes)
            p.KindMask = null;
        foreach (var mk in c.Marks)
        {
            mk.AtomKind = null;
            mk.ThresholdKind = null;
        }
        return c;
    }

    [Fact]
    public void H1_A10MixedCargo_PlannerSynthesizesDrainKind1ToUnblockKind0()
    {
        var prog = VesselParser.Parse("""
            T 3
            M #2
            C 4 2,0
            C 2 0,2
            C *
            P 0-1 1 #0
            """);

        var goal = new VesselPhysicalGoal(3, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 1, Kind: 0),
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0), new VesselTickWindow(3, 3), Min: 1),
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 1), new VesselTickWindow(0, 3), Max: 0)
            ])
        ]);

        var baseline = VesselCertify.Path(prog.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, baseline.Verdict);
        Assert.Contains(baseline.Pressures[0]!.TypedDetails, d => d.Kind == VesselTypedPressureKind.RoomTakenByOtherKind);

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        Assert.NotEmpty(plan.MinimalClass);
        var win = plan.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, win.Verdict);
        Assert.True(win.CallerUntouched);
        Assert.Contains(win.Path.Steps, s => s.Edit == "add 1-2 1 #1");
    }

    [Fact]
    public void H2_B05RejectDiverter_PlannerMasksAcceptAndRejectRoutesWhilePreservingKind0()
    {
        var prog = VesselParser.Parse("""
            T 4
            M #2
            C 6 2,3
            C 4 0,0
            C 4 0,0
            P 0-1 1
            P 0-2 1
            """);

        var goal = new VesselPhysicalGoal(4, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 2, Kind: 0),
                new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0, Kind: 1),
                new VesselFlowTerm(0, 2, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 3, Kind: 1),
                new VesselFlowTerm(0, 2, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0, Kind: 0)
            ])
        ]);

        var baseline = VesselCertify.Path(prog.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, baseline.Verdict);

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        var win = plan.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, win.Verdict);
        Assert.Contains(win.Path.Steps, s => s.Edit == "mask 0 #0");
        Assert.Contains(win.Path.Steps, s => s.Edit == "mask 1 #1");
    }

    [Fact]
    public void H3_CoffeeFilterSupports_WhereasColanderResistsOrBreaksWithContamination()
    {
        var coffeeFilter = VesselParser.Parse("""
            T 4
            M #2
            C 4 0,0
            C 4 0,0
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];

        var colander = VesselParser.Parse("""
            T 4
            M #2
            C 4 0,0
            C 4 0,0
            P 0-1 1
            O c0 c1
            """).Machines[0];

        var driver = VesselParser.Parse("""
            T 4
            M #2
            C 4 2,2
            C 4 0,0
            C ?
            C ?
            P 0-2 2
            P 3-1 2
            """).Machines[0];

        var noun = new VesselNoun(VesselNounRef.Single(0));
        var bind = new VesselFacetBinding(noun.Body, [0, 1]);

        var sliceRespNoContam = new VesselFacetSlice(
            Ports: [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In, [0, 1]),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out, [0, 1])
            ],
            Drivers: [driver.Clone()],
            PortSlots: [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 3, false)
            ],
            Response: new VesselPhysicalGoal(4, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 2, Kind: 0),
                    new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0, Kind: 1)
                ])
            ]));

        var rFilter = VesselHarness.Evaluate([coffeeFilter], noun, sliceRespNoContam, bind);
        var rColanderResp = VesselHarness.Evaluate([colander], noun, sliceRespNoContam, bind);
        Assert.Equal(VesselAffordance.Supports, rFilter.Classification.Verdict);
        Assert.Equal(VesselAffordance.Resists, rColanderResp.Classification.Verdict);
        Assert.Empty(rColanderResp.Classification.Collateral);

        var sliceProtNoContam = new VesselFacetSlice(
            Ports: sliceRespNoContam.Ports,
            Drivers: [driver.Clone()],
            PortSlots: sliceRespNoContam.PortSlots,
            Response: new VesselPhysicalGoal(4, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 1, Kind: 0)
                ])
            ]));
        IReadOnlyList<VesselGoalClause> protectedCleanCup = [
            new VesselFlowTerm(1, 1, BitAfter, [], [], new VesselTickWindow(1, 4), MinAccepted: 0, MaxAccepted: 0, Kind: 1)
        ];

        var rFilterProt = VesselHarness.Evaluate([coffeeFilter], noun, sliceProtNoContam, bind, protectedClauses: protectedCleanCup);
        var rColanderProt = VesselHarness.Evaluate([colander], noun, sliceProtNoContam, bind, protectedClauses: protectedCleanCup);
        Assert.Equal(VesselAffordance.Supports, rFilterProt.Classification.Verdict);
        Assert.Equal(VesselAffordance.Breaks, rColanderProt.Classification.Verdict);
        Assert.Contains(rColanderProt.Classification.Collateral, c => c.Kind == VesselBreakKind.Contamination);
        Assert.True(rFilterProt.CallerUntouched && rColanderProt.CallerUntouched);
    }

    [Fact]
    public void H4_GravySeparatorVsTopPourJug_SeparatedByStructuralLineWithZeroGlobalRank()
    {
        var gravySep = VesselParser.Parse("""
            T 3
            M #2
            C 6 3,3
            C 6 0,0
            L n0#0 0
            P 0-1 1 #0
            P 0-1 1 #1 ?L0:0
            O c1
            """).Machines[0];

        var topPourJug = VesselParser.Parse("""
            T 3
            M #2
            C 6 3,3
            C 6 0,0
            L n0#1 0
            P 0-1 1 #1
            P 0-1 1 #0 ?L0:0
            O c1
            """).Machines[0];

        var collector = VesselParser.Parse("""
            T 3
            M #2
            C 6 0,0
            C ?
            P 1-0 1
            """).Machines[0];

        var noun = new VesselNoun(VesselNounRef.Single(0));
        var bind = new VesselFacetBinding(noun.Body, [0]);
        var pourBrothSlice = new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out, [0, 1])],
            Drivers: [collector],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, false)],
            Response: new VesselPhysicalGoal(3, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 0, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 2, Kind: 0),
                    new VesselFlowTerm(0, 0, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 0, MaxAccepted: 0, Kind: 1)
                ])
            ]));

        var rSep = VesselHarness.Evaluate([gravySep], noun, pourBrothSlice, bind);
        var rJug = VesselHarness.Evaluate([topPourJug], noun, pourBrothSlice, bind);

        Assert.Equal(VesselAffordance.Supports, rSep.Classification.Verdict);
        Assert.Equal(VesselAffordance.Resists, rJug.Classification.Verdict);

        var sepAsym = VesselParser.Parse("T 3\nM #2\nC 6 3,2\nC 6 0,0\nL n0#0 0\nP 0-1 1 #0\nP 0-1 1 #1 ?L0:0\nO c1\n").Machines[0];
        var jugAsym = VesselParser.Parse("T 3\nM #2\nC 6 3,2\nC 6 0,0\nL n0#1 0\nP 0-1 1 #1\nP 0-1 1 #0 ?L0:0\nO c1\n").Machines[0];
        Assert.Equal(VesselBodyKey.Compute(ToScalarBase(sepAsym)).State, VesselBodyKey.Compute(ToScalarBase(jugAsym)).State);
        Assert.NotEqual(VesselBodyKey.Compute(sepAsym).State, VesselBodyKey.Compute(jugAsym).State);
    }

    [Fact]
    public void H5_TypedBodyKey_RespectsRelabelingK3RotationLawAndSymmetryCap()
    {
        var twinA = VesselParser.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n").Machines[0];
        var twinB = VesselParser.Parse("T 2\nM #2\nC 4 1,2\nC 4 0,0\nP 0-1 1 #1\n").Machines[0];
        var nearMiss = VesselParser.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #1\n").Machines[0];

        var kA = VesselBodyKey.Compute(twinA);
        var kB = VesselBodyKey.Compute(twinB);
        var kNear = VesselBodyKey.Compute(nearMiss);
        Assert.False(kA.Unique);
        Assert.Equal(kA.Structure, kB.Structure);
        Assert.Equal(kA.State, kB.State);
        Assert.NotEqual(kA.State, kNear.State);

        var k3Orig = VesselParser.Parse("T 2\nM #3\nC 6 1,2,3\nC 6 0,0,0\nP 0-1 2\n").Machines[0];
        var k3Rot = VesselParser.Parse("T 2\nM #3\nC 6 3,1,2\nC 6 0,0,0\nP 0-1 2\n").Machines[0];
        var k3Swap = VesselParser.Parse("T 2\nM #3\nC 6 2,1,3\nC 6 0,0,0\nP 0-1 2\n").Machines[0];
        Assert.NotEqual(VesselBodyKey.Compute(k3Orig).State, VesselBodyKey.Compute(k3Rot).State);
        Assert.NotEqual(VesselBodyKey.Compute(k3Orig).State, VesselBodyKey.Compute(k3Swap).State);

        var k3SingleA = VesselParser.Parse("T 2\nM #3\nC 6 1,2,3\nC 6 0,0,0\nP 0-1 1 #0\n").Machines[0];
        var k3SingleB = VesselParser.Parse("T 2\nM #3\nC 6 2,1,3\nC 6 0,0,0\nP 0-1 1 #1\n").Machines[0];
        Assert.Equal(VesselBodyKey.Compute(k3SingleA).State, VesselBodyKey.Compute(k3SingleB).State);

        var manyIdenticalCells = VesselParser.Parse("T 1\nM #2\nC 2 0,0\nC 2 0,0\nC 2 0,0\nC 2 0,0\nC 2 0,0\nC 2 0,0\n").Machines[0];
        var kCap1 = VesselBodyKey.Compute(manyIdenticalCells, maxPermutations: 10);
        var kCap2 = VesselBodyKey.Compute(manyIdenticalCells, maxPermutations: 10);
        Assert.True(kCap1.Unique);
        Assert.NotEqual(kCap1.Structure, kCap2.Structure);
        Assert.NotEqual(kCap1.State, kCap2.State);
    }

    [Fact]
    public void H6_ReverseSelectivityInduction_RecoversFilterContractWithZeroFalseSafeOnHeldOut()
    {
        var filter1 = VesselParser.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nP 0-1 1 #0\nO c0 c1\n").Machines[0];
        var filter2 = VesselParser.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nC 4 0,0\nP 0-2 1 #0\nP 2-1 1 #0\nO c0 c1\n").Machines[0];
        var colander = VesselParser.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nP 0-1 1\nO c0 c1\n").Machines[0];
        var wrongKind = VesselParser.Parse("T 3\nM #2\nC 2 0,0\nC 4 0,0\nP 0-1 1 #1\nO c0 c1\n").Machines[0];

        var mixerDriver = VesselParser.Parse("""
            T 4
            M #2
            C 6 3,0
            C 6 0,3
            C ?
            P 0-2 1 #0
            P 1-2 1 #1
            """).Machines[0];
        VesselPressureTrace RunDriven(VesselMachine body)
        {
            var st = VesselStitch.Stitch([body, mixerDriver], [new VesselBinding(1, VesselSlotKind.Proxy, 2, 0, 0, KindMap: [0, 1])]);
            Assert.NotNull(st.Machines);
            return VesselPressureRead.Record(st.Machines!, 4);
        }
        VesselPressureTrace RunControl(VesselMachine body) =>
            VesselPressureRead.Record([body], 3);

        var trials = new List<VesselAtomTrial>
        {
            new(filter1, [0, 1], Positive: true, RunDriven(filter1), RunControl(filter1)),
            new(filter2, [0, 1], Positive: true, RunDriven(filter2), RunControl(filter2)),
            new(colander, [0, 1], Positive: false, RunDriven(colander), RunControl(colander)),
            new(wrongKind, [0, 1], Positive: false, RunDriven(wrongKind), RunControl(wrongKind))
        };

        var contract = VesselRoleInduction.InduceTyped(trials);
        Assert.True(contract.Consistent);
        Assert.Contains(new ReachKindAtom(0, 1, 0), contract.Required);
        Assert.Contains(new SharedRoomClogAtom(0, 1, 0, 1), contract.Required);
        Assert.Contains(new ReachKindAtom(0, 1, 1), contract.Forbidden);

        var heldOutGood = VesselParser.Parse("T 3\nM #2\nC 2 0,0\nC 6 0,0\nP 0-1 2 #0\nO c0 c1\n").Machines[0];
        var heldOutBad = VesselParser.Parse("T 3\nM #2\nC 2 0,0\nC 6 0,0\nP 0-1 2\nO c0 c1\n").Machines[0];
        Assert.True(contract.Matches(VesselRoleInduction.ExtractTypedAtoms(heldOutGood, [0, 1], RunDriven(heldOutGood), RunControl(heldOutGood))));
        Assert.False(contract.Matches(VesselRoleInduction.ExtractTypedAtoms(heldOutBad, [0, 1], RunDriven(heldOutBad), RunControl(heldOutBad))));
    }
}
