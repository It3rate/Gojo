using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Dedicated regression suite locking every confirmed finding from the 3-model M3b peer code audit
/// directly against unified Core V4 + Plan/ + Nouns/.</summary>
public sealed class VesselM3bAuditRegressionTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);
    private static readonly int BitBefore = VesselWords.Bit(VesselWords.Before);

    [Fact]
    public void Audit01_Harness_BodyAndDriverDuplicateRawIds_AndMultiDriverCollision_NeverCertifyFalseSafe()
    {
        var driver = VesselParser.Parse("""
            T 4
            M
            C 4 F [1]
            C ?
            P 0-1 1
            P~ 1-0 1
            """).Machines[0];

        var swappedBodyWithSameRawId = VesselParser.Parse("""
            T 4
            M
            C 4 F [1]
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

        var slice = new VesselFacetSlice(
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

        var ambiguousProt = new VesselGoalClause[]
        {
            new VesselParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true)
        };
        var ambRes = VesselHarness.Evaluate([swappedBodyWithSameRawId], noun, slice, bind, protectedClauses: ambiguousProt);
        Assert.Equal(VesselAffordance.Untested, ambRes.Classification.Verdict);

        var exactProt = new VesselGoalClause[]
        {
            new VesselParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true, SeedPart: 1)
        };
        var exactRes = VesselHarness.Evaluate([swappedBodyWithSameRawId], noun, slice, bind, protectedClauses: exactProt);
        Assert.Equal(VesselAffordance.Breaks, exactRes.Classification.Verdict);
        Assert.Contains(exactRes.Classification.Collateral, c => c.Kind == VesselBreakKind.IdentitySwap);

        var d0 = VesselParser.Parse("T 3\nM\nC 4 F [7]\nC 4 F []\nC ?\nP 2-1 1\n").Machines[0];
        var d1 = VesselParser.Parse("T 3\nM\nC 4 F [7]\nC ?\nP 0-1 1\n").Machines[0];
        var relayBody = VesselParser.Parse("T 3\nM\nC 4 F []\nC 4 F []\nP 0-1 1\nO c0 c1\n").Machines[0];
        var relayBind = new VesselFacetBinding(noun.Body, [1, 0]);

        var twoDriverAmbSlice = new VesselFacetSlice(
            Ports:
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)
            ],
            Drivers: [d0, d1],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, DriverPublishes: false),
                new VesselSliceDriverEndpoint(1, VesselSlotKind.Proxy, 1, DriverPublishes: false)
            ],
            Response: new VesselPhysicalGoal(
                Ticks: 3,
                Cases:
                [
                    new VesselGoalCase([], [],
                        [new VesselParcelAtClause(0, 1, ParcelId: 7, new VesselTickWindow(3, 3), Present: true)])
                ]));
        Assert.Equal(VesselAffordance.Untested, VesselHarness.Evaluate([relayBody], noun, twoDriverAmbSlice, relayBind).Classification.Verdict);

        var twoDriverSeed0Slice = twoDriverAmbSlice with
        {
            Response = new VesselPhysicalGoal(
                Ticks: 3,
                Cases:
                [
                    new VesselGoalCase([], [],
                        [new VesselParcelAtClause(0, 1, ParcelId: 7, new VesselTickWindow(3, 3), Present: true, SeedPart: 0)])
                ])
        };
        Assert.Equal(VesselAffordance.Resists, VesselHarness.Evaluate([relayBody], noun, twoDriverSeed0Slice, relayBind).Classification.Verdict);

        var twoDriverSeed1Slice = twoDriverAmbSlice with
        {
            Response = new VesselPhysicalGoal(
                Ticks: 3,
                Cases:
                [
                    new VesselGoalCase([], [],
                        [new VesselParcelAtClause(0, 1, ParcelId: 7, new VesselTickWindow(3, 3), Present: true, SeedPart: 1)])
                ])
        };
        Assert.Equal(VesselAffordance.Supports, VesselHarness.Evaluate([relayBody], noun, twoDriverSeed1Slice, relayBind).Classification.Verdict);
    }

    [Fact]
    public void Audit02_Harness_IdentitySwap_AcrossSwappedBijectionSeam_AndUnrelatedResidentIsolation()
    {
        var driver = VesselParser.Parse("""
            T 4
            M #2
            C 4 F [1#0]
            C ?
            P 0-1 1
            P~ 1-0 1
            """).Machines[0];

        var swappedSeamValet = VesselParser.Parse("""
            T 4
            M #2
            C 4 F [99#1]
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

        var slice = new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In, KindMap: [1, 0])],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselPhysicalGoal(
                Ticks: 4,
                Cases:
                [
                    new VesselGoalCase(probe, [],
                        [new VesselCountClause(
                            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
                            new VesselTickWindow(4, 4), Min: 1)])
                ]));

        var prot = new VesselGoalClause[]
        {
            new VesselParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true, SeedPart: 1)
        };
        var res = VesselHarness.Evaluate([swappedSeamValet], noun, slice, bind, protectedClauses: prot);
        Assert.Equal(VesselAffordance.Breaks, res.Classification.Verdict);
        Assert.Contains(res.Classification.Collateral, c => c.Kind == VesselBreakKind.IdentitySwap);

        var multiSlotDriver = VesselParser.Parse("""
            T 4
            M
            C 4 F [1,50]
            C ?
            P 0-1 1
            """).Machines[0];
        var erasingBag = VesselParser.Parse("T 4\nM\nC 4 0\nO c0\n").Machines[0];
        var multiSlice = new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [multiSlotDriver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselPhysicalGoal(
                Ticks: 2,
                Cases:
                [
                    new VesselGoalCase([new VesselTimedEdit(0, 2, "cut 0")], [],
                        [new VesselCountClause(
                            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
                            new VesselTickWindow(2, 2), Min: 1)])
                ]));
        var prot1 = new VesselGoalClause[]
        {
            new VesselParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(2, 2), Present: true, SeedPart: 1)
        };
        var eraseRes = VesselHarness.Evaluate([erasingBag], noun, multiSlice, bind, protectedClauses: prot1);
        Assert.Equal(VesselAffordance.Breaks, eraseRes.Classification.Verdict);
        Assert.DoesNotContain(eraseRes.Classification.Collateral, c => c.Kind == VesselBreakKind.IdentitySwap);
        Assert.Contains(eraseRes.Classification.Collateral, c => c.Kind == VesselBreakKind.ProtectedDeviation);
    }

    [Fact]
    public void Audit03_Certify_AvoidanceDeliveryIntoErasingBag_IsUnmet_NeverFalseSafeMet()
    {
        var scene = VesselParser.Parse("""
            T 2
            M
            C 4 F [1]
            C 4 0
            P 0-1 1
            """);
        var goal = new VesselPhysicalGoal(
            Ticks: 2,
            Cases:
            [
                new VesselGoalCase([], [],
                    [new VesselParcelDeliveredClause(0, Cell: 1, ParcelId: 1, BitAfter, [], [], new VesselTickWindow(1, 2), Expected: false, RequireRetained: true)])
            ]);
        var cert = VesselCertify.Path(scene.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, cert.Verdict);
        Assert.Equal(VesselTermStatus.Unmet, cert.Goal.Terms[0].Status);
    }

    [Fact]
    public void Audit04_Certify_InvalidRoles_CellStarFiat_AndProbeCutDefeat_AreBlocked()
    {
        var scene = VesselParser.Parse("T 2\nM\nC 4 F [1]\nC 4 F []\nP 0-1 1\n");

        var badCellGoal = new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
            [new VesselParcelDeliveredClause(0, Cell: 99, ParcelId: 1, BitAfter, [], [], new VesselTickWindow(1, 2), Expected: false)])]);
        var cBadCell = VesselCertify.Path(scene.Machines, VesselPath.Empty, badCellGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cBadCell.Verdict);
        Assert.Equal(VesselTermStatus.AbsentRole, cBadCell.Goal.Terms[0].Status);

        var badKindGoal = new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
            [new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 2), MinAccepted: 0, MaxAccepted: 0, Kind: 9)])]);
        var cBadKind = VesselCertify.Path(scene.Machines, VesselPath.Empty, badKindGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cBadKind.Verdict);
        Assert.Equal(VesselTermStatus.AbsentRole, cBadKind.Goal.Terms[0].Status);

        Assert.True(VesselCertify.IsFiatAction("cell *"));
        var emptyScene = VesselParser.Parse("T 2\nM\nC 4 F []\n");
        var countGoal = new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
            [new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 0), new VesselTickWindow(2, 2), Min: 1)])]);
        var fiatPath = new VesselPath([new VesselTimedEdit(0, 0, "cell *"), new VesselTimedEdit(0, 0, "add 1-0 1")], 2);
        var cFiat = VesselCertify.Path(emptyScene.Machines, fiatPath, countGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cFiat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, cFiat.Refusal);

        var probeCutGoal = new VesselPhysicalGoal(2, [new VesselGoalCase([new VesselTimedEdit(0, 0, "cut 0")], [],
            [new VesselParcelAtClause(0, 1, 1, new VesselTickWindow(2, 2), Present: true)])]);
        var defeatPath = new VesselPath([new VesselTimedEdit(0, 0, "recruit 0")], 1);
        var cDefeat = VesselCertify.Path(scene.Machines, defeatPath, probeCutGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cDefeat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, cDefeat.Refusal);
    }

    [Fact]
    public void Audit05_Certify_EvalOrder_ExitOrdinal_AndAmbiguousMultiCellExitRefused()
    {
        var multiSrc = VesselParser.Parse("""
            T 1
            M
            C 4 F [1]
            C 4 F [2]
            C 4 F []
            C 4 F []
            P 0-2 1
            P 1-3 1
            """);
        var ambGoal = new VesselPhysicalGoal(1, [new VesselGoalCase([], [],
            [new VesselOrderClause(0, Cell: null, [1, 2], BitBefore, new VesselTickWindow(1, 1), ExactSequence: true)])]);
        var cAmb = VesselCertify.Path(multiSrc.Machines, VesselPath.Empty, ambGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cAmb.Verdict);
        Assert.Equal(VesselTermStatus.Unobserved, cAmb.Goal.Terms[0].Status);

        var singleSrc = VesselParser.Parse("""
            T 1
            M
            C 4 F [1,2]
            C 4 F [3]
            C 4 F []
            P 0-2 2
            P 1-2 1
            """);
        var exactExitGoal = new VesselPhysicalGoal(1, [new VesselGoalCase([], [],
            [new VesselOrderClause(0, Cell: 0, [1, 2], BitBefore, new VesselTickWindow(1, 1), ExactSequence: true)])]);
        var cExact = VesselCertify.Path(singleSrc.Machines, VesselPath.Empty, exactExitGoal);
        Assert.Equal(VesselGoalVerdict.Reached, cExact.Verdict);
    }

    [Fact]
    public void Audit06_Edits_AtTick0CrossMachineValidation_ContestedRetarget_AndLiveReverseRollback()
    {
        var m0 = VesselParser.Parse("T 2\nM\nC 4 F [1,2]\nO c0\n").Machines[0];
        var m1 = VesselParser.Parse("T 2\nM\nC ?\nC 4 F []\nP 0-1 1\n").Machines[0];
        var st = VesselStitch.Stitch([m0, m1], [new VesselBinding(1, VesselSlotKind.Proxy, 0, 0, 0)]);
        Assert.NotNull(st.Machines);

        var trAt0 = VesselPressureRead.Record(st.Machines!, 2, [new VesselTimedEdit(1, 0, "cost 0 2")]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, trAt0.Refusal);
        Assert.Equal(0, trAt0.RefusedEditIndex);

        var owner = VesselParser.Parse("T 2\nM\nC 4 F [1,2]\nO c0\n").Machines[0];
        var taker1 = VesselParser.Parse("T 2\nM\nC ?\nC 4 F []\nP 0-1 1\n").Machines[0];
        var idlePeer = VesselParser.Parse("T 2\nM\nC ?\nC 4 F []\nC 4 F []\nP 1-2 1\n").Machines[0];
        var stCont = VesselStitch.Stitch([owner, taker1, idlePeer],
        [
            new VesselBinding(1, VesselSlotKind.Proxy, 0, 0, 0),
            new VesselBinding(2, VesselSlotKind.Proxy, 0, 0, 0)
        ]);
        Assert.NotNull(stCont.Machines);
        var trRetarget = VesselPressureRead.Record(stCont.Machines!, 2, [new VesselTimedEdit(2, 1, "retarget 0 0-2")]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, trRetarget.Refusal);

        var k2 = VesselParser.Parse("T 2\nM #2\nC 4 F [1#0]\nC ?\nP 0-1 1 #0\n").Machines[0];
        var k1 = VesselParser.Parse("T 2\nM\nC 4 0\nO c0\n").Machines[0];
        var stCol = VesselStitch.Stitch([k2, k1], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 0])]);
        Assert.NotNull(stCol.Machines);
        var beforeSnap = VesselText.Write(stCol.Machines!, 2);
        var clones = stCol.Machines!.Select(x => x.Clone()).ToList();
        var world = new VesselWorld(clones);
        world.Init();
        Assert.False(VesselEdits.TryApply(world.Machines[0], "reverse 0", out _, out _, world.Machines, 0));
        Assert.False(world.Machines[0].Pipes[0].Neg);
        Assert.Equal(beforeSnap, VesselText.Write(stCol.Machines!, 2));
    }

    [Fact]
    public void Audit07_DirectDuplicateParcelId_NoThrow_And_OrderHeld_DoesNotLeakIntoShortAtSource()
    {
        var m0 = VesselParser.Parse("T 1\nM\nC 4 F [1]\nC 4 F []\nP 0-1 1\n").Machines[0];
        var m1 = VesselParser.Parse("T 1\nM\nC 4 F [1]\n").Machines[0];
        var world = new VesselWorld([m0, m1]);
        world.Init();
        Assert.Contains(world.StructuralRefusals, r => r.Kind == VesselStructuralRefusalKind.DuplicateParcelId);
        world.Tick(); // Must NOT throw!

        var orderHeldScene = VesselParser.Parse("""
            T 1
            M #2
            C 4 F [1#0,2#1]
            C 4 F []
            P 0-1 2 #0
            """);
        var tr = VesselPressureRead.Record(orderHeldScene.Machines, 1);
        Assert.Contains(tr.IdentityDetails, d => d.Kind == VesselIdPressureKind.OrderHeld && d.BlockingParcelId == 2);
        Assert.DoesNotContain(tr.Events, e => e.Kind == VesselPressureKind.ShortAtSource);
    }

    [Fact]
    public void Audit08_FastPathAllBag_PopulatesAnonymousUnitTransfersMatchingForceGeneral()
    {
        var bagScene = VesselParser.Parse("T 2\nM\nC 4 2\nC 4 0\nP 0-1 1\n");
        var fast = VesselPressureRead.Record(bagScene.Machines, 2, forceGeneral: false);
        var gen = VesselPressureRead.Record(bagScene.Machines, 2, forceGeneral: true);
        Assert.Equal(gen.UnitTransfers.Count, fast.UnitTransfers.Count);
        Assert.Equal(2, fast.UnitTransfers.Count);
        Assert.All(fast.UnitTransfers, u => Assert.Equal((0, 0), (u.SrcParcelId, u.DstParcelId)));
    }

    [Fact]
    public void Audit09_MalformedShapes_EmptyCommaList_And_ProxyKindMapActiveRoundTrip()
    {
        Assert.False(VesselParser.TryParse("T 1\nM\nC 4 F [1,,2]\n").Ok);
        Assert.False(VesselParser.TryParse("T 1\nM\nC 4 F [1,]\n").Ok);

        var broken = VesselParser.Parse("T 1\nM #2\nC 4 F [1#0]\n").Machines[0];
        broken.InitialVec[0] = [1];
        var issues = broken.Validate(0);
        Assert.NotEmpty(issues);

        var m0 = VesselParser.Parse("T 2\nM #2\nC 4 F [7#0]\nC ?\nP 0-1 1\n").Machines[0];
        var m1 = VesselParser.Parse("T 2\nM #2\nC 4 F []\nO c0\n").Machines[0];
        var st = VesselStitch.Stitch([m0, m1], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [1, 0])]);
        Assert.NotNull(st.Machines);
        var text = VesselText.Write(st.Machines!, 2);
        Assert.Contains("[1,0]", text);
        var reparsed = VesselParser.TryParse(text);
        Assert.True(reparsed.Ok);
        var tr = VesselPressureRead.Record(reparsed.Program!.Machines, 1);
        Assert.Equal(new VesselParcel(7, 1), tr.Snapshots[1].States[1].Parcels![0][0]);
    }

    [Fact]
    public void Audit10_Planner_DefaultBudgetFitsPreferredSpare_TwoActiveExtractPipes_AndCrossMachineTarget()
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
        var goal = new VesselPhysicalGoal(4, [new VesselGoalCase([], [],
        [
            new VesselParcelAtClause(0, 1, 1, new VesselTickWindow(4, 4), Present: true),
            new VesselParcelAtClause(0, 1, 2, new VesselTickWindow(0, 4), Present: false),
            new VesselParcelAtClause(0, 2, 2, new VesselTickWindow(4, 4), Present: true)
        ])]);
        var defRes = VesselPlanner.Plan(spareScene.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, defRes.Outcome);

        var twoExtractScene = VesselParser.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            P 0-1 1
            """);
        var twoRes = VesselPlanner.Plan(twoExtractScene.Machines, goal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, twoRes.Outcome);

        var garage = VesselParser.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C ?
            P 0-2 1
            """).Machines[0];
        var customer = VesselParser.Parse("T 4\nM\nC 4 F []\nO c0\n").Machines[0];
        var stCross = VesselStitch.Stitch([garage, customer], [new VesselBinding(0, VesselSlotKind.Proxy, 2, 1, 0)]);
        Assert.NotNull(stCross.Machines);
        var crossGoal = new VesselPhysicalGoal(4, [new VesselGoalCase([], [],
        [
            new VesselParcelAtClause(1, 0, 1, new VesselTickWindow(4, 4), Present: true),
            new VesselParcelAtClause(1, 0, 2, new VesselTickWindow(0, 4), Present: false),
            new VesselParcelAtClause(0, 1, 2, new VesselTickWindow(4, 4), Present: true)
        ])]);
        var crossRes = VesselPlanner.Plan(stCross.Machines!, crossGoal, VesselRegime.Staged);
        Assert.Equal(VesselPlanOutcome.Certified, crossRes.Outcome);
    }

    [Fact]
    public void Audit11_BodyKey_ImplicitProxyMapSoundness_AndDistinctUnseenGoalRanks()
    {
        var m = VesselParser.Parse("T 2\nM\nC 4 F [1,2]\n").Machines[0];
        var rSame = VesselBodyKey.ComputeWithBindings(m, [99, 99]);
        var rDiff = VesselBodyKey.ComputeWithBindings(m, [99, 100]);
        Assert.Equal([-1, -1], rSame.CanonicalGoalParcelIds);
        Assert.Equal([-1, -2], rDiff.CanonicalGoalParcelIds);
        Assert.NotEqual(rSame.Key.State, rDiff.Key.State);

        var rZero = VesselBodyKey.ComputeWithBindings(m, [0]);
        var rNeg = VesselBodyKey.ComputeWithBindings(m, [-5]);
        Assert.NotEqual(rZero.Key.State, rNeg.Key.State);
    }

    [Fact]
    public void Audit12_Discovery_PreloadedAnon_DisconnectedBranch_Kind1Path_AndMeterExhaustion()
    {
        var preloadedAnonBody = VesselParser.Parse("""
            T 6
            M
            C 4 F []
            C 4 F [0,0]
            L {-}
            P 0-1 1 ?L0:+
            O c0 c1
            """).Machines[0];
        var preAtoms = VesselRoleInduction.ExtractDisciplineAtoms(preloadedAnonBody, [0, 1]);
        Assert.DoesNotContain(new IdentityErasingAtom(0, 1), preAtoms);

        var splitBranchBody = VesselParser.Parse("""
            T 6
            M #2
            C 4 F []
            C 4 F []
            C 4 F []
            C 4 F []
            P 0-1 1
            P 0-2 1
            P 1-3 1 #0
            O c0 c2
            """).Machines[0];
        var splitAtoms = VesselRoleInduction.ExtractDisciplineAtoms(splitBranchBody, [0, 1]);
        Assert.DoesNotContain(new HeadBlockingAtom(0, 1, 0, 1), splitAtoms);

        var kind1OnlyFifo = VesselParser.Parse("""
            T 6
            M #2
            C 4 F []
            C 4 F []
            P 0-1 1 #1
            O c0 c1
            """).Machines[0];
        var k1Atoms = VesselRoleInduction.ExtractDisciplineAtoms(kind1OnlyFifo, [0, 1]);
        Assert.Contains(new OrderPreservingAtom(0, 1), k1Atoms);

        var fifo = VesselParser.Parse("T 4\nM\nC 4 F []\nO c0\n").Machines[0];
        var lifo = VesselParser.Parse("T 4\nM\nC 4 L []\nO c0\n").Machines[0];
        var tinyMeter = new TinyMeter(maxRecordings: 2);
        var exhaustedContract = VesselRoleInduction.InduceDiscipline(
        [
            new VesselAtomTrial(fifo, [0], Positive: true),
            new VesselAtomTrial(lifo, [0], Positive: false)
        ], meter: tinyMeter);
        Assert.False(exhaustedContract.Consistent);
        Assert.True(exhaustedContract.MeterExhausted);
    }

    private sealed class TinyMeter(int maxRecordings) : IVesselReplayMeter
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
