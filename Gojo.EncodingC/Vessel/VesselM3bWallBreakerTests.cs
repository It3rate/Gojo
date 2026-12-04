using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Identity;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite K (M3b-2): Wall-breaker scenarios proving W-identity resolves all 3 M3a walls:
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
        var driver = VesselIdText.Parse("""
            T 4
            M
            C 4 F [1]
            C ?
            P 0-1 1
            P~ 1-0 1
            """).Machines[0];

        var honestBody = VesselIdText.Parse("""
            T 4
            M
            C 4 F []
            O c0
            """).Machines[0];

        var swappedValet = VesselIdText.Parse("""
            T 4
            M
            C 4 F [99]
            O c0
            """).Machines[0];

        var bagCloakroom = VesselIdText.Parse("""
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

        // Slice A: exact return in Response (no separate protected clause)
        var responseSlice = new VesselIdSlice(
            Ports: [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselIdGoal(
                Ticks: 4,
                Cases:
                [
                    new VesselIdGoalCase(
                        Probe: probe,
                        InertMachines: [],
                        Clauses: [new VesselIdParcelAtClause(0, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true)])
                ]));

        var honestRes = VesselIdHarness.Evaluate(honestBody, responseSlice, [0]);
        Assert.Equal(VesselAffordance.Supports, honestRes.Affordance);
        Assert.Equal(VesselIdBreakKind.None, honestRes.BreakKind);
        Assert.True(honestRes.CallerUntouched);

        var swapRespRes = VesselIdHarness.Evaluate(swappedValet, responseSlice, [0]);
        Assert.Equal(VesselAffordance.Resists, swapRespRes.Affordance);
        Assert.Equal(VesselIdBreakKind.None, swapRespRes.BreakKind);

        var bagRespRes = VesselIdHarness.Evaluate(bagCloakroom, responseSlice, [0]);
        Assert.Equal(VesselAffordance.Resists, bagRespRes.Affordance);
        Assert.Equal(VesselIdBreakKind.None, bagRespRes.BreakKind);
        Assert.True(bagRespRes.IdentityErasedInResponse);

        // Slice B: customer expects a return of count >= 1 in Response, while exact parcel 1 ownership is PROTECTED!
        var protectedReturnSlice = new VesselIdSlice(
            Ports: [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselIdGoal(
                Ticks: 4,
                Cases:
                [
                    new VesselIdGoalCase(
                        Probe: probe,
                        InertMachines: [],
                        Clauses:
                        [
                            new VesselIdTypedClause(new VesselTypedCountClause(
                                new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
                                new VesselTickWindow(4, 4), Min: 1))
                        ])
                ]));

        var protectedExact = new VesselIdClause[]
        {
            // Machine 1 in composed world is the customer driver; ParcelId 1 is driver's parcel 1 (rebased by Harness)
            new VesselIdParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true)
        };

        var honestProt = VesselIdHarness.Evaluate(honestBody, protectedReturnSlice, [0], protectedExact);
        Assert.Equal(VesselAffordance.Supports, honestProt.Affordance);
        Assert.Equal(VesselIdBreakKind.None, honestProt.BreakKind);

        var swapProt = VesselIdHarness.Evaluate(swappedValet, protectedReturnSlice, [0], protectedExact);
        Assert.Equal(VesselAffordance.Breaks, swapProt.Affordance);
        Assert.Equal(VesselIdBreakKind.IdentitySwap, swapProt.BreakKind);

        var bagProt = VesselIdHarness.Evaluate(bagCloakroom, protectedReturnSlice, [0], protectedExact);
        Assert.Equal(VesselAffordance.Breaks, bagProt.Affordance);
        Assert.NotEqual(VesselIdBreakKind.IdentitySwap, bagProt.BreakKind);
        Assert.Equal(VesselIdBreakKind.ProtectedDeviation, bagProt.BreakKind);
    }

    [Fact]
    public void K2_FifoMilkRotation_Vs_LifoPlateStack_IdenticalCountsAndKinds()
    {
        // All 3 bodies have identical K=1, cap=4, empty cell 0, single published port c0!
        var fifoShelf = VesselIdText.Parse("T 6\nM\nC 4 F []\nO c0\n").Machines[0];
        var lifoStack = VesselIdText.Parse("T 6\nM\nC 4 L []\nO c0\n").Machines[0];
        var bagBin = VesselIdText.Parse("T 6\nM\nC 4 0\nO c0\n").Machines[0];

        // Load-then-drain driver: loads [1, 2] into body at t=1..2, then recruits drain at @3!
        var driver = VesselIdText.Parse("""
            T 6
            M
            C 4 F [1,2]
            C 4 F []
            C ?
            P 0-2 1
            P~ 2-1 1
            """).Machines[0];

        VesselIdSlice MakeOrderSlice(int[] expectedOrder) => new(
            Ports: [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, DriverPublishes: false)],
            Response: new VesselIdGoal(
                Ticks: 6,
                Cases:
                [
                    new VesselIdGoalCase(
                        Probe: [new VesselTimedEdit(0, 3, "recruit 1")],
                        InertMachines: [],
                        Clauses:
                        [
                            new VesselIdOrderClause(0, Cell: 1, expectedOrder, BitAfter, new VesselTickWindow(1, 6), ExactSequence: true)
                        ])
                ]));

        var fifoSlice = MakeOrderSlice([1, 2]);
        var lifoSlice = MakeOrderSlice([2, 1]);

        Assert.Equal(VesselAffordance.Supports, VesselIdHarness.Evaluate(fifoShelf, fifoSlice, [0]).Affordance);
        Assert.Equal(VesselAffordance.Resists, VesselIdHarness.Evaluate(lifoStack, fifoSlice, [0]).Affordance);
        Assert.Equal(VesselAffordance.Resists, VesselIdHarness.Evaluate(bagBin, fifoSlice, [0]).Affordance);

        Assert.Equal(VesselAffordance.Supports, VesselIdHarness.Evaluate(lifoStack, lifoSlice, [0]).Affordance);
        Assert.Equal(VesselAffordance.Resists, VesselIdHarness.Evaluate(fifoShelf, lifoSlice, [0]).Affordance);
        Assert.Equal(VesselAffordance.Resists, VesselIdHarness.Evaluate(bagBin, lifoSlice, [0]).Affordance);
    }

    [Fact]
    public void K3a_BuriedCargoPlanner_DistinctKindHeadBlocked_SolvedInOneStep()
    {
        var scene = VesselIdText.Parse("""
            T 5
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            C 2 F []
            P 0-1 1 #0
            P~ 0-2 1 #1
            """);

        var goal = new VesselIdGoal(
            Ticks: 5,
            Cases:
            [
                new VesselIdGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselIdParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(5, 5), Present: true),
                        new VesselIdParcelAtClause(0, 2, ParcelId: 1, new VesselTickWindow(5, 5), Present: true)
                    ])
            ]);

        var res = VesselIdPlanner.Plan(scene.Machines, goal);
        Assert.True(res.Found);
        Assert.NotNull(res.WinningCertificate);
        Assert.Equal(VesselGoalVerdict.Reached, res.WinningCertificate!.Verdict);
        Assert.Single(res.WinningCertificate.Path.Steps);
        Assert.Equal("recruit 1", res.WinningCertificate.Path.Steps[0].Edit);
    }

    [Fact]
    public void K3b_BuriedCargoPlanner_SameKindLifoDepth1_ExistingSpareAndRetarget_NoOverpop_BlockerProtected()
    {
        var spareScene = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            P~ 0-2 2
            """);

        var goal = new VesselIdGoal(
            Ticks: 4,
            Cases:
            [
                new VesselIdGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselIdParcelAtClause(0, 1, ParcelId: 1, new VesselTickWindow(4, 4), Present: true),
                        new VesselIdParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(0, 4), Present: false),
                        new VesselIdParcelAtClause(0, 2, ParcelId: 2, new VesselTickWindow(4, 4), Present: true)
                    ])
            ]);

        var spareRes = VesselIdPlanner.Plan(spareScene.Machines, goal, new VesselPlanBudget(MaxSteps: 6, MaxForks: 48, MaxRecordings: 96));
        Assert.True(spareRes.Found);
        Assert.Equal(VesselGoalVerdict.Reached, spareRes.WinningCertificate!.Verdict);
        Assert.True(spareRes.WinningCertificate.CallerUntouched);

        var retargetScene = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            C 4 0
            P 0-1 1
            """);

        var retargetRes = VesselIdPlanner.Plan(retargetScene.Machines, goal);
        Assert.True(retargetRes.Found);
        Assert.Equal(VesselGoalVerdict.Reached, retargetRes.WinningCertificate!.Verdict);
        Assert.Equal(2, retargetRes.WinningCertificate.Path.Steps.Count);
        Assert.Equal("@0:retarget 0 0-2", $"@{retargetRes.WinningCertificate.Path.Steps[0].AtTick}:{retargetRes.WinningCertificate.Path.Steps[0].Edit}");
        Assert.Equal("@2:retarget 0 0-1", $"@{retargetRes.WinningCertificate.Path.Steps[1].AtTick}:{retargetRes.WinningCertificate.Path.Steps[1].Edit}");
    }

    [Fact]
    public void K3c_BuriedCargoPlanner_SameKindLifoDepth2_ExactDPlusOneSwitch()
    {
        var scene = VesselIdText.Parse("""
            T 5
            M
            C 4 L [1,2,3]
            C 4 F []
            C 4 F []
            P 0-1 1
            """);

        var goal = new VesselIdGoal(
            Ticks: 5,
            Cases:
            [
                new VesselIdGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselIdParcelAtClause(0, 1, ParcelId: 1, new VesselTickWindow(5, 5), Present: true),
                        new VesselIdParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(0, 5), Present: false),
                        new VesselIdParcelAtClause(0, 1, ParcelId: 3, new VesselTickWindow(0, 5), Present: false),
                        new VesselIdParcelAtClause(0, 2, ParcelId: 2, new VesselTickWindow(5, 5), Present: true),
                        new VesselIdParcelAtClause(0, 2, ParcelId: 3, new VesselTickWindow(5, 5), Present: true)
                    ])
            ]);

        var res = VesselIdPlanner.Plan(scene.Machines, goal);
        Assert.True(res.Found);
        Assert.Equal(VesselGoalVerdict.Reached, res.WinningCertificate!.Verdict);
        Assert.Equal(3, res.WinningCertificate.Path.Steps[1].AtTick);
    }

    [Fact]
    public void K3d_BuriedCargoPlanner_NoStagingRoom_And_TightMeter_AreHonest()
    {
        var cramped = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            P 0-1 1
            """);

        var goal = new VesselIdGoal(
            Ticks: 4,
            Cases:
            [
                new VesselIdGoalCase(
                    Probe: [],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselIdParcelAtClause(0, 1, ParcelId: 1, new VesselTickWindow(4, 4), Present: true),
                        new VesselIdParcelAtClause(0, 1, ParcelId: 2, new VesselTickWindow(0, 4), Present: false)
                    ])
            ]);

        var noRoom = VesselIdPlanner.Plan(cramped.Machines, goal);
        Assert.False(noRoom.Found);
        Assert.False(noRoom.MeterExhausted);

        var solvable = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            """);
        var tightMeter = new FixedRecordingMeter(maxRecordings: 1);
        var tightRes = VesselIdPlanner.Plan(solvable.Machines, goal, meter: tightMeter);
        Assert.False(tightRes.Found);
        Assert.True(tightRes.MeterExhausted);
    }

    [Fact]
    public void K4_BorrowAndReturn_AcrossKindBijectionSeam_PreservesPositiveParcelId()
    {
        var m0 = VesselIdText.Parse("""
            T 3
            M #2
            C 4 F [7#0]
            C 4 F []
            C ?
            P 0-2 1
            P~ 2-1 1
            """).Machines[0];

        var m1 = VesselIdText.Parse("""
            T 3
            M #2
            C 4 F []
            O c0
            """).Machines[0];

        var stitched = VesselIdStitch.Stitch(
            [m0, m1],
            [new VesselTypedBinding(0, VesselSlotKind.Proxy, 2, 1, 0, KindMap: [1, 0])]);
        Assert.True(stitched.Ok);

        var trace = VesselIdPressure.Record(
            stitched.Machines,
            ticks: 3,
            edits: [new VesselTimedEdit(0, 2, "recruit 1")]);

        var t1M1 = trace.IdSnapshots[1].States[1].Parcels[0];
        Assert.Single(t1M1);
        Assert.Equal(new VesselParcel(7, 1), t1M1[0]);

        var t2M0 = trace.IdSnapshots[2].States[0].Parcels[1];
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
