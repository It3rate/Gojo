using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Identity;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Dedicated regression suite locking every confirmed finding from the 3-model M3b peer code audit
/// (Codex C1/H1-H8/M1-M7, Claude C1/H1-H5/M1-M7, Agy C1-C4/H1-H6/M1-M3).</summary>
public sealed class VesselM3bAuditRegressionTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);
    private static readonly int BitBefore = VesselWords.Bit(VesselWords.Before);

    [Fact]
    public void Audit01_Harness_BodyAndDriverDuplicateRawIds_AndMultiDriverCollision_NeverCertifyFalseSafe()
    {
        // Claude C1: Body seeds ID 1 (decoy coat) AND Driver seeds ID 1 (customer's coat)!
        // Body returns its own decoy coat 1 to driver cell 0 while customer's coat stays trapped in body.
        var driver = VesselIdText.Parse("""
            T 4
            M
            C 4 F [1]
            C ?
            P 0-1 1
            P~ 1-0 1
            """).Machines[0];

        var swappedBodyWithSameRawId = VesselIdText.Parse("""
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

        var slice = new VesselIdSlice(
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

        // 1a. Ambiguous protected clause (omitting SeedPart when BOTH body and driver seed raw ID 1) -> MUST refuse as Untested!
        var ambiguousProt = new VesselIdClause[]
        {
            new VesselIdParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true)
        };
        var ambRes = VesselIdHarness.Evaluate(swappedBodyWithSameRawId, slice, [0], ambiguousProt);
        Assert.Equal(VesselAffordance.Untested, ambRes.Affordance);

        // 1b. Disambiguated with SeedPart: 1 (driver's coat!) -> MUST catch the swap as Breaks(IdentitySwap)!
        var exactProt = new VesselIdClause[]
        {
            new VesselIdParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true, SeedPart: 1)
        };
        var exactRes = VesselIdHarness.Evaluate(swappedBodyWithSameRawId, slice, [0], exactProt);
        Assert.Equal(VesselAffordance.Breaks, exactRes.Affordance);
        Assert.Equal(VesselIdBreakKind.IdentitySwap, exactRes.BreakKind);

        // 1c. Codex C1 / Claude H1: Two drivers both seed raw ID 7; d1 routes its 7 through relayBody into d0.c1!
        var d0 = VesselIdText.Parse("T 3\nM\nC 4 F [7]\nC 4 F []\nC ?\nP 2-1 1\n").Machines[0];
        var d1 = VesselIdText.Parse("T 3\nM\nC 4 F [7]\nC ?\nP 0-1 1\n").Machines[0];
        var relayBody = VesselIdText.Parse("T 3\nM\nC 4 F []\nC 4 F []\nP 0-1 1\nO c0 c1\n").Machines[0];

        var twoDriverAmbSlice = new VesselIdSlice(
            Ports:
            [
                new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In)
            ],
            Drivers: [d0, d1],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, DriverPublishes: false),
                new VesselSliceDriverEndpoint(1, VesselSlotKind.Proxy, 1, DriverPublishes: false)
            ],
            Response: new VesselIdGoal(
                Ticks: 3,
                Cases:
                [
                    new VesselIdGoalCase([], [],
                        [new VesselIdParcelAtClause(0, 1, ParcelId: 7, new VesselTickWindow(3, 3), Present: true)])
                ]));
        Assert.Equal(VesselAffordance.Untested, VesselIdHarness.Evaluate(relayBody, twoDriverAmbSlice, [1, 0]).Affordance);

        // Specifying SeedPart: 0 (driver 0's parcel 7, which never moved to d0.c1!) MUST return Resists (NOT Supports from d1's 7!)
        var twoDriverSeed0Slice = twoDriverAmbSlice with
        {
            Response = new VesselIdGoal(
                Ticks: 3,
                Cases:
                [
                    new VesselIdGoalCase([], [],
                        [new VesselIdParcelAtClause(0, 1, ParcelId: 7, new VesselTickWindow(3, 3), Present: true, SeedPart: 0)])
                ])
        };
        Assert.Equal(VesselAffordance.Resists, VesselIdHarness.Evaluate(relayBody, twoDriverSeed0Slice, [1, 0]).Affordance);

        // Specifying SeedPart: 1 (driver 1's parcel 7, which DID route into d0.c1!) returns Supports!
        var twoDriverSeed1Slice = twoDriverAmbSlice with
        {
            Response = new VesselIdGoal(
                Ticks: 3,
                Cases:
                [
                    new VesselIdGoalCase([], [],
                        [new VesselIdParcelAtClause(0, 1, ParcelId: 7, new VesselTickWindow(3, 3), Present: true, SeedPart: 1)])
                ])
        };
        Assert.Equal(VesselAffordance.Supports, VesselIdHarness.Evaluate(relayBody, twoDriverSeed1Slice, [1, 0]).Affordance);
    }

    [Fact]
    public void Audit02_Harness_IdentitySwap_AcrossSwappedBijectionSeam_AndUnrelatedResidentIsolation()
    {
        // Claude H5 / Agy C2: Swapped seam [1, 0]: driver's parcel 1#0 crosses to body as 1#1;
        // body pre-holds decoy 99#1 (same physical kind after swap!), returning 99#0 to driver cell 0!
        var driver = VesselIdText.Parse("""
            T 4
            M #2
            C 4 F [1#0]
            C ?
            P 0-1 1
            P~ 1-0 1
            """).Machines[0];

        var swappedSeamValet = VesselIdText.Parse("""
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

        var slice = new VesselIdSlice(
            Ports: [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In, KindMap: [1, 0])],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselIdGoal(
                Ticks: 4,
                Cases:
                [
                    new VesselIdGoalCase(probe, [],
                        [new VesselIdTypedClause(new VesselTypedCountClause(
                            new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
                            new VesselTickWindow(4, 4), Min: 1))])
                ]));

        var prot = new VesselIdClause[]
        {
            new VesselIdParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(4, 4), Present: true, SeedPart: 1)
        };
        var res = VesselIdHarness.Evaluate(swappedSeamValet, slice, [0], prot);
        Assert.Equal(VesselAffordance.Breaks, res.Affordance);
        Assert.Equal(VesselIdBreakKind.IdentitySwap, res.BreakKind);

        // Claude H5: Pre-existing unrelated resident in multi-slot cell MUST NOT cause false IdentitySwap when protected parcel is erased!
        var multiSlotDriver = VesselIdText.Parse("""
            T 4
            M
            C 4 F [1,50]
            C ?
            P 0-1 1
            """).Machines[0];
        var erasingBag = VesselIdText.Parse("T 4\nM\nC 4 0\nO c0\n").Machines[0];
        var multiSlice = new VesselIdSlice(
            Ports: [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [multiSlotDriver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false)],
            Response: new VesselIdGoal(
                Ticks: 2,
                Cases:
                [
                    new VesselIdGoalCase([new VesselTimedEdit(0, 2, "cut 0")], [],
                        [new VesselIdTypedClause(new VesselTypedCountClause(
                            new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
                            new VesselTickWindow(2, 2), Min: 1))])
                ]));
        var prot1 = new VesselIdClause[]
        {
            new VesselIdParcelAtClause(1, 0, ParcelId: 1, new VesselTickWindow(2, 2), Present: true, SeedPart: 1)
        };
        var eraseRes = VesselIdHarness.Evaluate(erasingBag, multiSlice, [0], prot1);
        Assert.Equal(VesselAffordance.Breaks, eraseRes.Affordance);
        Assert.Equal(VesselIdBreakKind.ProtectedDeviation, eraseRes.BreakKind); // NOT IdentitySwap from pre-existing 50!
    }

    [Fact]
    public void Audit03_Certify_AvoidanceDeliveryIntoErasingBag_IsUnmet_NeverFalseSafeMet()
    {
        // Claude H2: "My parcel 1 MUST NEVER be delivered to Bag cell 1" -> parcel 1 flows into Bag cell 1 and is erased!
        var scene = VesselIdText.Parse("""
            T 2
            M
            C 4 F [1]
            C 4 0
            P 0-1 1
            """);
        var goal = new VesselIdGoal(
            Ticks: 2,
            Cases:
            [
                new VesselIdGoalCase([], [],
                    [new VesselIdParcelDeliveredClause(0, Cell: 1, ParcelId: 1, BitAfter, [], [], new VesselTickWindow(1, 2), Expected: false, RequireRetained: true)])
            ]);
        var cert = VesselIdCertify.Path(scene.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, cert.Verdict);
        Assert.Equal(VesselTermStatus.Unmet, cert.Terms[0].Status);
    }

    [Fact]
    public void Audit04_Certify_InvalidRoles_CellStarFiat_AndProbeCutDefeat_AreBlocked()
    {
        var scene = VesselIdText.Parse("T 2\nM\nC 4 F [1]\nC 4 F []\nP 0-1 1\n");

        // Codex H1 / Agy C3: non-existent Cell: 99 with Expected: false MUST be AbsentRole (NOT Met!)
        var badCellGoal = new VesselIdGoal(2, [new VesselIdGoalCase([], [],
            [new VesselIdParcelDeliveredClause(0, Cell: 99, ParcelId: 1, BitAfter, [], [], new VesselTickWindow(1, 2), Expected: false)])]);
        var cBadCell = VesselIdCertify.Path(scene.Machines, VesselPath.Empty, badCellGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cBadCell.Verdict);
        Assert.Equal(VesselTermStatus.AbsentRole, cBadCell.Terms[0].Status);

        // Invalid Kind: 9 in VesselTypedFlowTerm with MaxAccepted: 0 MUST be AbsentRole!
        var badKindGoal = new VesselIdGoal(2, [new VesselIdGoalCase([], [],
            [new VesselIdTypedClause(new VesselTypedFlowTerm(0, 1, Kind: 9, BitAfter, [], [], new VesselTickWindow(1, 2), MinAccepted: 0, MaxAccepted: 0))])]);
        var cBadKind = VesselIdCertify.Path(scene.Machines, VesselPath.Empty, badKindGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cBadKind.Verdict);
        Assert.Equal(VesselTermStatus.AbsentRole, cBadKind.Terms[0].Status);

        // Codex H3: `cell *` is forbidden as Fiat action!
        Assert.True(VesselIdCertify.IsFiatAction("cell *"));
        var emptyScene = VesselIdText.Parse("T 2\nM\nC 4 F []\n");
        var countGoal = new VesselIdGoal(2, [new VesselIdGoalCase([], [],
            [new VesselIdTypedClause(new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 0), new VesselTickWindow(2, 2), Min: 1))])]);
        var fiatPath = new VesselPath([new VesselTimedEdit(0, 0, "cell *"), new VesselTimedEdit(0, 0, "add 1-0 1")], 2);
        var cFiat = VesselIdCertify.Path(emptyScene.Machines, fiatPath, countGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cFiat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, cFiat.Refusal);

        // Codex H3: path step cannot recruit a pipe cut by a case probe at the same tick!
        var probeCutGoal = new VesselIdGoal(2, [new VesselIdGoalCase([new VesselTimedEdit(0, 0, "cut 0")], [],
            [new VesselIdParcelAtClause(0, 1, 1, new VesselTickWindow(2, 2), Present: true)])]);
        var defeatPath = new VesselPath([new VesselTimedEdit(0, 0, "recruit 0")], 1);
        var cDefeat = VesselIdCertify.Path(scene.Machines, defeatPath, probeCutGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cDefeat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, cDefeat.Refusal);
    }

    [Fact]
    public void Audit05_Certify_EvalOrder_ExitOrdinal_AndAmbiguousMultiCellExitRefused()
    {
        // Two independent sources in M0 (c0 and c1) both exit in tick 1 -> Cell: null ExactSequence: true MUST return Unobserved!
        var multiSrc = VesselIdText.Parse("""
            T 1
            M
            C 4 F [1]
            C 4 F [2]
            C 4 F []
            C 4 F []
            P 0-2 1
            P 1-3 1
            """);
        var ambGoal = new VesselIdGoal(1, [new VesselIdGoalCase([], [],
            [new VesselIdOrderClause(0, Cell: null, [1, 2], BitBefore, new VesselTickWindow(1, 1), ExactSequence: true)])]);
        var cAmb = VesselIdCertify.Path(multiSrc.Machines, VesselPath.Empty, ambGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cAmb.Verdict);
        Assert.Equal(VesselTermStatus.Unobserved, cAmb.Terms[0].Status);

        // Single source exiting [1, 2] with Width=2 into destination alongside another source -> ExitOrdinal [0, 1] certifies Met!
        var singleSrc = VesselIdText.Parse("""
            T 1
            M
            C 4 F [1,2]
            C 4 F [3]
            C 4 F []
            P 0-2 2
            P 1-2 1
            """);
        var exactExitGoal = new VesselIdGoal(1, [new VesselIdGoalCase([], [],
            [new VesselIdOrderClause(0, Cell: 0, [1, 2], BitBefore, new VesselTickWindow(1, 1), ExactSequence: true)])]);
        var cExact = VesselIdCertify.Path(singleSrc.Machines, VesselPath.Empty, exactExitGoal);
        Assert.Equal(VesselGoalVerdict.Reached, cExact.Verdict);
    }

    [Fact]
    public void Audit06_Edits_AtTick0CrossMachineValidation_ContestedRetarget_AndLiveReverseRollback()
    {
        // Agy C1 / Claude H3: @0 cost 0 2 on M1 pipe touching bound proxy to M0's Fifo cell MUST return EditRefused (step 0)!
        var m0 = VesselIdText.Parse("T 2\nM\nC 4 F [1,2]\nO c0\n").Machines[0];
        var m1 = VesselIdText.Parse("T 2\nM\nC ?\nC 4 F []\nP 0-1 1\n").Machines[0];
        var st = VesselIdStitch.Stitch([m0, m1], [new VesselTypedBinding(1, VesselSlotKind.Proxy, 0, 0, 0)]);
        Assert.True(st.Ok);

        var trAt0 = VesselIdPressure.Record(st.Machines, 2, [new VesselTimedEdit(1, 0, "cost 0 2")]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, trAt0.TypedTrace.CoreTrace.Refusal);
        Assert.Equal(0, trAt0.TypedTrace.CoreTrace.RefusedEditIndex);

        // Agy H1 / Codex H6: Contested live retarget onto idle proxy of already-taken owner MUST be refused!
        var owner = VesselIdText.Parse("T 2\nM\nC 4 F [1,2]\nO c0\n").Machines[0];
        var taker1 = VesselIdText.Parse("T 2\nM\nC ?\nC 4 F []\nP 0-1 1\n").Machines[0];
        var idlePeer = VesselIdText.Parse("T 2\nM\nC ?\nC 4 F []\nC 4 F []\nP 1-2 1\n").Machines[0];
        var stCont = VesselIdStitch.Stitch([owner, taker1, idlePeer],
        [
            new VesselTypedBinding(1, VesselSlotKind.Proxy, 0, 0, 0),
            new VesselTypedBinding(2, VesselSlotKind.Proxy, 0, 0, 0)
        ]);
        Assert.True(stCont.Ok);
        var trRetarget = VesselIdPressure.Record(stCont.Machines, 2, [new VesselTimedEdit(2, 1, "retarget 0 0-2")]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, trRetarget.TypedTrace.CoreTrace.Refusal);

        // Codex L / J5: Live reverse on CollapseToBulk seam rolls back cleanly!
        var k2 = VesselIdText.Parse("T 2\nM #2\nC 4 F [1#0]\nC ?\nP 0-1 1 #0\n").Machines[0];
        var k1 = VesselIdText.Parse("T 2\nM\nC 4 0\nO c0\n").Machines[0];
        var stCol = VesselIdStitch.Stitch([k2, k1], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0, 0])]);
        Assert.True(stCol.Ok);
        var beforeSnap = VesselIdText.Write(stCol.Machines, 2);
        var world = new VesselIdWorld(stCol.Machines.Select(x => x.Clone()).ToList());
        world.Init();
        Assert.False(VesselIdEdits.TryApply(world.Machines[0], "reverse 0", out _, world, 0));
        Assert.False(world.Machines[0].Typed.Template.Pipes[0].Neg); // rolled back!
        Assert.Equal(beforeSnap, VesselIdText.Write(stCol.Machines, 2));
    }

    [Fact]
    public void Audit07_DirectDuplicateParcelId_NoThrow_And_OrderHeld_DoesNotLeakIntoShortAtSource()
    {
        // Agy C4: Direct VesselIdWorld with DuplicateParcelId MUST NOT throw on Init()+Tick()!
        var m0 = VesselIdText.Parse("T 1\nM\nC 4 F [1]\nC 4 F []\nP 0-1 1\n").Machines[0];
        var m1 = VesselIdText.Parse("T 1\nM\nC 4 F [1]\n").Machines[0];
        var world = new VesselIdWorld([m0, m1]);
        world.Init();
        Assert.Contains(world.IdRefusals, r => r.Kind == VesselIdRefusalKind.DuplicateParcelId);
        world.Tick(); // Must NOT throw!

        // Agy M3 / Claude M4 / Codex M5: Width=2 selective #0 pipe hitting OrderHeld on [1#0, 2#1] MUST NOT emit Core ShortAtSource!
        var orderHeldScene = VesselIdText.Parse("""
            T 1
            M #2
            C 4 F [1#0,2#1]
            C 4 F []
            P 0-1 2 #0
            """);
        var tr = VesselIdPressure.Record(orderHeldScene.Machines, 1);
        Assert.Contains(tr.IdentityDetails, d => d.Kind == VesselIdPressureKind.OrderHeld && d.BlockingParcelId == 2);
        Assert.DoesNotContain(tr.TypedTrace.CoreTrace.Events, e => e.Kind == VesselPressureKind.ShortAtSource);
    }

    [Fact]
    public void Audit08_DelegatedAllBag_PopulatesAnonymousUnitTransfersMatchingForceGeneral()
    {
        // Agy H2: Delegated all-Bag trace MUST emit anonymous (0 -> 0) UnitTransfers matching forceGeneral: true!
        var bagScene = VesselIdText.Parse("T 2\nM\nC 4 2\nC 4 0\nP 0-1 1\n");
        var deleg = VesselIdPressure.Record(bagScene.Machines, 2, forceGeneral: false);
        var gen = VesselIdPressure.Record(bagScene.Machines, 2, forceGeneral: true);
        Assert.True(deleg.DelegatedToTyped);
        Assert.Equal(gen.UnitTransfers.Count, deleg.UnitTransfers.Count);
        Assert.Equal(2, deleg.UnitTransfers.Count);
        Assert.All(deleg.UnitTransfers, u => Assert.Equal((0, 0), (u.SrcParcelId, u.DstParcelId)));
    }

    [Fact]
    public void Audit09_MalformedShapes_EmptyCommaList_And_ProxyKindMapActiveRoundTrip()
    {
        // Codex L / Agy M2: empty comma item [1,,2] and trailing comma [1,] MUST fail!
        Assert.False(VesselIdText.Parse("T 1\nM\nC 4 F [1,,2]\n").Ok);
        Assert.False(VesselIdText.Parse("T 1\nM\nC 4 F [1,]\n").Ok);

        // Codex H7: malformed direct-constructed InitialVec length mismatch returns refusal without throwing!
        var broken = VesselIdText.Parse("T 1\nM #2\nC 4 F [1#0]\n").Machines[0];
        broken.Typed.InitialVec[0] = [1]; // wrong length for K=2!
        var issues = broken.Validate(0);
        Assert.NotEmpty(issues);

        // Codex H8 / Agy H6: ProxyKindMap [1,0] AND cut/recruited Active state round-trip through Write -> Parse!
        var m0 = VesselIdText.Parse("T 2\nM #2\nC 4 F [7#0]\nC ?\nP 0-1 1\n").Machines[0];
        var m1 = VesselIdText.Parse("T 2\nM #2\nC 4 F []\nO c0\n").Machines[0];
        var st = VesselIdStitch.Stitch([m0, m1], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [1, 0])]);
        Assert.True(st.Ok);
        var text = VesselIdText.Write(st.Machines, 2);
        Assert.Contains("[1,0]", text);
        var reparsed = VesselIdText.Parse(text);
        Assert.True(reparsed.Ok);
        var tr = VesselIdPressure.Record(reparsed.Machines, 1);
        Assert.Equal(new VesselParcel(7, 1), tr.IdSnapshots[1].States[1].Parcels[0][0]); // swapped kind preserved!
    }

    [Fact]
    public void Audit10_Planner_DefaultBudgetFitsPreferredSpare_TwoActiveExtractPipes_AndCrossMachineTarget()
    {
        // Claude H4: Default budget (no explicit MaxSteps!) MUST solve Family 1 preferred width-2 spare scene!
        var spareScene = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            P~ 0-2 2
            """);
        var goal = new VesselIdGoal(4, [new VesselIdGoalCase([], [],
        [
            new VesselIdParcelAtClause(0, 1, 1, new VesselTickWindow(4, 4), Present: true),
            new VesselIdParcelAtClause(0, 1, 2, new VesselTickWindow(0, 4), Present: false),
            new VesselIdParcelAtClause(0, 2, 2, new VesselTickWindow(4, 4), Present: true)
        ])]);
        var defRes = VesselIdPlanner.Plan(spareScene.Machines, goal);
        Assert.True(defRes.Found);

        // Codex M3 / Agy H5: TWO active extraction pipes 0-1 -> planner MUST close BOTH during staging!
        var twoExtractScene = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C 4 F []
            P 0-1 1
            P 0-1 1
            """);
        var twoRes = VesselIdPlanner.Plan(twoExtractScene.Machines, goal);
        Assert.True(twoRes.Found);

        // Claude M6: Cross-machine buried parcel (garage M0 -> customer M1 via proxy!)
        var garage = VesselIdText.Parse("""
            T 4
            M
            C 4 L [1,2]
            C 4 F []
            C ?
            P 0-2 1
            """).Machines[0];
        var customer = VesselIdText.Parse("T 4\nM\nC 4 F []\nO c0\n").Machines[0];
        var stCross = VesselIdStitch.Stitch([garage, customer], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 2, 1, 0)]);
        Assert.True(stCross.Ok);
        var crossGoal = new VesselIdGoal(4, [new VesselIdGoalCase([], [],
        [
            new VesselIdParcelAtClause(1, 0, 1, new VesselTickWindow(4, 4), Present: true),
            new VesselIdParcelAtClause(1, 0, 2, new VesselTickWindow(0, 4), Present: false),
            new VesselIdParcelAtClause(0, 1, 2, new VesselTickWindow(4, 4), Present: true)
        ])]);
        var crossRes = VesselIdPlanner.Plan(stCross.Machines, crossGoal);
        Assert.True(crossRes.Found);
    }

    [Fact]
    public void Audit11_BodyKey_ImplicitProxyMapSoundness_AndDistinctUnseenGoalRanks()
    {
        // Agy H3 / Codex M1: unseen goal handles [99, 99] vs [99, 100] MUST NOT collapse!
        var m = VesselIdText.Parse("T 2\nM\nC 4 F [1,2]\n").Machines[0];
        var rSame = VesselIdBodyKey.ComputeWithBindings(m, [99, 99]);
        var rDiff = VesselIdBodyKey.ComputeWithBindings(m, [99, 100]);
        Assert.Equal([-1, -1], rSame.CanonicalGoalParcelIds);
        Assert.Equal([-1, -2], rDiff.CanonicalGoalParcelIds);
        Assert.NotEqual(rSame.Key.State, rDiff.Key.State);

        // Negative invalid handle MUST NOT alias anonymous 0!
        var rZero = VesselIdBodyKey.ComputeWithBindings(m, [0]);
        var rNeg = VesselIdBodyKey.ComputeWithBindings(m, [-5]);
        Assert.NotEqual(rZero.Key.State, rNeg.Key.State);
    }

    [Fact]
    public void Audit12_Discovery_PreloadedAnon_DisconnectedBranch_Kind1Path_AndMeterExhaustion()
    {
        // Codex H4 / Claude M5: Pre-loaded anonymous [0, 0] in output cell behind a closed gate MUST NOT emit IdentityErasing!
        var preloadedAnonBody = VesselIdText.Parse("""
            T 6
            M
            C 4 F []
            C 4 F [0,0]
            L {-}
            P 0-1 1 ?L0:+
            O c0 c1
            """).Machines[0];
        var preAtoms = VesselIdDiscovery.ExtractAtoms(preloadedAnonBody, [0, 1]);
        Assert.DoesNotContain(new IdentityErasingAtom(0, 1), preAtoms);

        // Codex H5: Disconnected selective blocked branch A while out-port is on branch B MUST NOT emit HeadBlockingAtom!
        var splitBranchBody = VesselIdText.Parse("""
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
        var splitAtoms = VesselIdDiscovery.ExtractAtoms(splitBranchBody, [0, 1]);
        Assert.DoesNotContain(new HeadBlockingAtom(0, 1, 0, 1), splitAtoms);

        // Agy H4: Kind-1-only ordered body MUST still be discovered (not hardcoded to kind 0!)
        var kind1OnlyFifo = VesselIdText.Parse("""
            T 6
            M #2
            C 4 F []
            C 4 F []
            P 0-1 1 #1
            O c0 c1
            """).Machines[0];
        var k1Atoms = VesselIdDiscovery.ExtractAtoms(kind1OnlyFifo, [0, 1]);
        Assert.Contains(new OrderPreservingAtom(0, 1), k1Atoms);

        // Agy H4 / Codex M4: Exhausted meter MUST yield Consistent = false and MeterExhausted = true!
        var fifo = VesselIdText.Parse("T 4\nM\nC 4 F []\nO c0\n").Machines[0];
        var lifo = VesselIdText.Parse("T 4\nM\nC 4 L []\nO c0\n").Machines[0];
        var tinyMeter = new TinyMeter(maxRecordings: 1);
        var exhaustedContract = VesselIdDiscovery.Induce(
        [
            new VesselIdDisciplineTrial(fifo, [0], Positive: true),
            new VesselIdDisciplineTrial(lifo, [0], Positive: false)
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
