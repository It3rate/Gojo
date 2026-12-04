using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite K (Core V4): Wall-breaker scenarios proving W-identity resolves all 3 M3a walls:
/// K1 Coat-Check / Valet exact return vs IdentitySwap vs Bag IdentityErased,
/// K2 FIFO Milk-Rotation vs LIFO Plate-Stack (same K=1 counts/caps),
/// K3 LIFO Dead-End Garage / Buried-Cargo Planner (HeadBlocked, d=1, d=2, negative, tight meter),
/// K4 Borrow-and-Return exact positive ID preservation across a local kind-bijection seam.</summary>
public sealed class VesselM3bWallBreakerTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);

    [Fact]
    public void K1_CoatCheckValet_ExactReturn_Vs_IdentitySwap_Vs_BagErasure()
    {
        var driver = VesselParser.Parse("""
            T 4
            M
            C 4 F [1]
            C ?
            P 0-1 1
            P~ 1-0 1
            """).Machines[0];

        var honestBody = VesselParser.Parse("""
            T 4
            M
            C 4 F []
            O c0
            """).Machines[0];

        var swappedValet = VesselParser.Parse("""
            T 4
            M
            C 4 F [99]
            O c0
            """).Machines[0];

        var bagCloakroom = VesselParser.Parse("""
            T 4
            M
            C 4 0
            O c0
            """).Machines[0];

        var probe = new VesselTimedEdit[]
        {
            new(0, 2, "cut 0"),
            new(0, 2, "recruit 1"),
            new(0, 3, "cut 1")
        };

        var noun = new VesselNoun(VesselNounRef.Single(0));
        var bind = new VesselFacetBinding(noun.Body, [0]);

        var responseSlice = new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselPhysicalGoal(
                Ticks: 4,
                Cases:
                [
                    new VesselGoalCase(
                        Probe: probe,
                        InertMachines: [],
                        Clauses: [new VesselParcelAtClause(0, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true)])
                ]));

        var honestRes = VesselHarness.Evaluate([honestBody], noun, responseSlice, bind);
        Assert.Equal(VesselAffordance.Supports, honestRes.Classification.Verdict);
        Assert.Empty(honestRes.Classification.Collateral);
        Assert.True(honestRes.CallerUntouched);

        var swapRespRes = VesselHarness.Evaluate([swappedValet], noun, responseSlice, bind);
        Assert.Equal(VesselAffordance.Resists, swapRespRes.Classification.Verdict);
        Assert.Empty(swapRespRes.Classification.Collateral);

        var bagRespRes = VesselHarness.Evaluate([bagCloakroom], noun, responseSlice, bind);
        Assert.Equal(VesselAffordance.Resists, bagRespRes.Classification.Verdict);
        Assert.Empty(bagRespRes.Classification.Collateral);
        Assert.True(bagRespRes.Classification.IdentityErasedInResponse);

        var protectedReturnSlice = new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselPhysicalGoal(
                Ticks: 4,
                Cases:
                [
                    new VesselGoalCase(
                        Probe: probe,
                        InertMachines: [],
                        Clauses:
                        [
                            new VesselCountClause(
                                new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
                                new VesselTickWindow(4, 4), Min: 1)
                        ])
                ]));

        var protectedExact = new VesselGoalClause[]
        {
            new VesselParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true)
        };

        var honestProt = VesselHarness.Evaluate([honestBody], noun, protectedReturnSlice, bind, protectedClauses: protectedExact);
        Assert.Equal(VesselAffordance.Supports, honestProt.Classification.Verdict);
        Assert.Empty(honestProt.Classification.Collateral);

        var swapProt = VesselHarness.Evaluate([swappedValet], noun, protectedReturnSlice, bind, protectedClauses: protectedExact);
        Assert.Equal(VesselAffordance.Breaks, swapProt.Classification.Verdict);
        Assert.Contains(swapProt.Classification.Collateral, c => c.Kind == VesselBreakKind.IdentitySwap);

        var bagProt = VesselHarness.Evaluate([bagCloakroom], noun, protectedReturnSlice, bind, protectedClauses: protectedExact);
        Assert.Equal(VesselAffordance.Breaks, bagProt.Classification.Verdict);
        Assert.DoesNotContain(bagProt.Classification.Collateral, c => c.Kind == VesselBreakKind.IdentitySwap);
        Assert.Contains(bagProt.Classification.Collateral, c => c.Kind == VesselBreakKind.ProtectedDeviation);
    }

    [Fact]
    public void K2_FifoMilkRotation_Vs_LifoPlateStack_IdenticalCountsAndKinds()
    {
        var fifoShelf = VesselParser.Parse("T 6\nM\nC 4 F []\nO c0\n").Machines[0];
        var lifoStack = VesselParser.Parse("T 6\nM\nC 4 L []\nO c0\n").Machines[0];
        var bagBin = VesselParser.Parse("T 6\nM\nC 4 0\nO c0\n").Machines[0];

        var driver = VesselParser.Parse("""
            T 6
            M
            C 4 F [1,2]
            C 4 F []
            C ?
            P 0-2 1
            P~ 2-1 1
            """).Machines[0];

        var noun = new VesselNoun(VesselNounRef.Single(0));
        var bind = new VesselFacetBinding(noun.Body, [0]);

        VesselFacetSlice MakeOrderSlice(int[] expectedOrder) => new(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, DriverPublishes: false)],
            Response: new VesselPhysicalGoal(
                Ticks: 6,
                Cases:
                [
                    new VesselGoalCase(
                        Probe: [new VesselTimedEdit(0, 3, "recruit 1")],
                        InertMachines: [],
                        Clauses:
                        [
                            new VesselOrderClause(0, Cell: 1, expectedOrder, BitAfter, new VesselTickWindow(1, 6), ExactSequence: true)
                        ])
                ]));

        var fifoSlice = MakeOrderSlice([1, 2]);
        var lifoSlice = MakeOrderSlice([2, 1]);

        Assert.Equal(VesselAffordance.Supports, VesselHarness.Evaluate([fifoShelf], noun, fifoSlice, bind).Classification.Verdict);
        Assert.Equal(VesselAffordance.Resists, VesselHarness.Evaluate([lifoStack], noun, fifoSlice, bind).Classification.Verdict);
        Assert.Equal(VesselAffordance.Resists, VesselHarness.Evaluate([bagBin], noun, fifoSlice, bind).Classification.Verdict);

        Assert.Equal(VesselAffordance.Supports, VesselHarness.Evaluate([lifoStack], noun, lifoSlice, bind).Classification.Verdict);
        Assert.Equal(VesselAffordance.Resists, VesselHarness.Evaluate([fifoShelf], noun, lifoSlice, bind).Classification.Verdict);
        Assert.Equal(VesselAffordance.Resists, VesselHarness.Evaluate([bagBin], noun, lifoSlice, bind).Classification.Verdict);
    }

    [Fact]
    public void K3a_BuriedCargoPlanner_DistinctKindHeadBlocked_SolvedInOneStep()
    {
        var scene = VesselParser.Parse("""
            T 5
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            C 2 F []
            P 0-1 1 #0
            P~ 0-2 1 #1
            """);

        var goal = new VesselPhysicalGoal(
            Ticks: 5,
            Cases:
            [
                new VesselGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(5, 5), Present: true),
                        new VesselParcelAtClause(0, 2, ParcelId: 1, new VesselTickWindow(5, 5), Present: true)
                    ])
            ]);

        var res = VesselPlanner.Plan(scene.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var win = res.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, win.Verdict);
        Assert.Single(win.Path.Steps);
        Assert.Equal("recruit 1", win.Path.Steps[0].Edit);
    }

    [Fact]
    public void K3b_BuriedCargoPlanner_SameKindLifoDepth1_ExistingSpareAndRetarget_NoOverpop_BlockerProtected()
    {
        var spareScene = VesselParser.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            P~ 0-2 2
            """);

        var goal = new VesselPhysicalGoal(
            Ticks: 4,
            Cases:
            [
                new VesselGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselParcelAtClause(0, 1, ParcelId: 1, new VesselTickWindow(4, 4), Present: true),
                        new VesselParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(0, 4), Present: false),
                        new VesselParcelAtClause(0, 2, ParcelId: 2, new VesselTickWindow(4, 4), Present: true)
                    ])
            ]);

        var spareRes = VesselPlanner.Plan(spareScene.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, spareRes.Outcome);
        Assert.Equal(VesselGoalVerdict.Reached, spareRes.MinimalClass[0].Verdict);
        Assert.True(spareRes.MinimalClass[0].CallerUntouched);

        var retargetScene = VesselParser.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            C 4 0
            P 0-1 1
            """);

        var retargetRes = VesselPlanner.Plan(retargetScene.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, retargetRes.Outcome);
        var win = retargetRes.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, win.Verdict);
        Assert.Equal(2, win.Path.Steps.Count);
        Assert.Equal("@0:retarget 0 0-2", $"@{win.Path.Steps[0].AtTick}:{win.Path.Steps[0].Edit}");
        Assert.Equal("@2:retarget 0 0-1", $"@{win.Path.Steps[1].AtTick}:{win.Path.Steps[1].Edit}");
    }

    [Fact]
    public void K3c_BuriedCargoPlanner_SameKindLifoDepth2_ExactDPlusOneSwitch()
    {
        var scene = VesselParser.Parse("""
            T 5
            M
            C 4 L [1,2,3]
            C 4 F []
            C 4 F []
            P 0-1 1
            """);

        var goal = new VesselPhysicalGoal(
            Ticks: 5,
            Cases:
            [
                new VesselGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselParcelAtClause(0, 1, ParcelId: 1, new VesselTickWindow(5, 5), Present: true),
                        new VesselParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(0, 5), Present: false),
                        new VesselParcelAtClause(0, 1, ParcelId: 3, new VesselTickWindow(0, 5), Present: false),
                        new VesselParcelAtClause(0, 2, ParcelId: 2, new VesselTickWindow(5, 5), Present: true),
                        new VesselParcelAtClause(0, 2, ParcelId: 3, new VesselTickWindow(5, 5), Present: true)
                    ])
            ]);

        var res = VesselPlanner.Plan(scene.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var win = res.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, win.Verdict);
        Assert.Equal(3, win.Path.Steps[1].AtTick);
    }

    [Fact]
    public void K3d_BuriedCargoPlanner_NoStagingRoom_And_TightMeter_AreHonest()
    {
        var cramped = VesselParser.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            P 0-1 1
            """);

        var goal = new VesselPhysicalGoal(
            Ticks: 4,
            Cases:
            [
                new VesselGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselParcelAtClause(0, 1, ParcelId: 1, new VesselTickWindow(4, 4), Present: true),
                        new VesselParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(0, 4), Present: false)
                    ])
            ]);

        var noRoom = VesselPlanner.Plan(cramped.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Unresolved, noRoom.Outcome);
        Assert.NotEqual(VesselPlanCause.BudgetExhausted, noRoom.Cause);

        var solvable = VesselParser.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            """);
        var tightMeter = new FixedRecordingMeter(maxRecordings: 2);
        var tightRes = VesselPlanner.Plan(solvable.Machines, goal, VesselRegime.Staged, meter: tightMeter);
        Assert.Equal(VesselPlanOutcome.Unresolved, tightRes.Outcome);
        Assert.Equal(VesselPlanCause.BudgetExhausted, tightRes.Cause);
        Assert.True(tightMeter.Exhausted);
    }

    [Fact]
    public void K4_BorrowAndReturn_AcrossKindBijectionSeam_PreservesPositiveParcelId()
    {
        var m0 = VesselParser.Parse("""
            T 3
            M #2
            C 4 F [7#0]
            C 4 F []
            C ?
            P 0-2 1
            P~ 2-1 1
            """).Machines[0];

        var m1 = VesselParser.Parse("""
            T 3
            M #2
            C 4 F []
            O c0
            """).Machines[0];

        var stitched = VesselStitch.Stitch(
            [m0, m1],
            [new VesselBinding(0, VesselSlotKind.Proxy, 2, 1, 0, KindMap: [1, 0])]);
        Assert.NotNull(stitched.Machines);

        var trace = VesselPressureRead.Record(
            stitched.Machines!,
            ticks: 3,
            edits: [new VesselTimedEdit(0, 2, "recruit 1")]);

        var t1M1 = trace.Snapshots[1].States[1].Parcels![0];
        Assert.Single(t1M1);
        Assert.Equal(new VesselParcel(7, 1), t1M1[0]);

        var t2M0 = trace.Snapshots[2].States[0].Parcels![1];
        Assert.Single(t2M0);
        Assert.Equal(new VesselParcel(7, 0), t2M0[0]);

        Assert.Equal(2, trace.UnitTransfers.Count);
        Assert.Equal((7, 7, 0, 1, false), (trace.UnitTransfers[0].SrcParcelId, trace.UnitTransfers[0].DstParcelId, trace.UnitTransfers[0].SrcLocalKind, trace.UnitTransfers[0].DstLocalKind, trace.UnitTransfers[0].IdErased));
        Assert.Equal((7, 7, 1, 0, false), (trace.UnitTransfers[1].SrcParcelId, trace.UnitTransfers[1].DstParcelId, trace.UnitTransfers[1].SrcLocalKind, trace.UnitTransfers[1].DstLocalKind, trace.UnitTransfers[1].IdErased));
    }

    private sealed class FixedRecordingMeter(int maxRecordings) : IVesselReplayMeter
    {
        public int RecordingsReserved { get; private set; }
        public int TicksReserved { get; private set; }
        public bool Exhausted { get; private set; }
        public bool TryReserve(int recordings, int ticks)
        {
            if (RecordingsReserved + recordings > maxRecordings) { Exhausted = true; return false; }
            RecordingsReserved += recordings;
            TicksReserved += ticks;
            return true;
        }
    }
}
