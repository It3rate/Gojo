using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Targeted regression tests locking every critical and edge-case fix from the 3-model M2 peer code audits.</summary>
public sealed class VesselM2AuditRegressionTests
{
    [Fact]
    public void Audit1_PipeAtomNotCorruptedAsCellIndex_AndCellRefInGoalDistinguishedInBodyKey()
    {
        // Pipe landmark L t0 0 references PIPE 0, NOT cell 0! Renumbering cells [0->1, 1->0] MUST keep atom "t0"!
        var mPipeMark = VesselM2Fixtures.Parse("""
            T 4
            M
              C 3 2
              C 4 0
              P 0-1 1
              L t0 0
              O c0 c1 L0
            """).Machines[0];

        var ren = VesselBodyKey.RenumberCells(mPipeMark, [1, 0]);
        Assert.Equal("t0", ren.Marks[0].Atom); // Pipe index preserved!
        var kOrig = VesselBodyKey.Compute(mPipeMark);
        var kRen = VesselBodyKey.Compute(ren);
        Assert.Equal(kOrig.Structure, kRen.Structure);
        Assert.Equal(kOrig.State, kRen.State);

        // Two machines with identical cell caps [2, 3] vs [3, 2] where Goal references c0 -> different structure keys!
        var mGoalA = new VesselMachine(1);
        mGoalA.Cap.Add(2); mGoalA.InitialN.Add(0);
        mGoalA.Cap.Add(3); mGoalA.InitialN.Add(0);
        mGoalA.Goals.Add(new VesselGoal(new VesselRef(VesselRefKind.Cell, 0), 1));

        var mGoalB = new VesselMachine(1);
        mGoalB.Cap.Add(3); mGoalB.InitialN.Add(0);
        mGoalB.Cap.Add(2); mGoalB.InitialN.Add(0);
        mGoalB.Goals.Add(new VesselGoal(new VesselRef(VesselRefKind.Cell, 0), 1));

        Assert.NotEqual(VesselBodyKey.Compute(mGoalA).Structure, VesselBodyKey.Compute(mGoalB).Structure);
        // Renumbering mGoalA [0->1, 1->0] preserves its key!
        var mGoalARen = VesselBodyKey.RenumberCells(mGoalA, [1, 0]);
        Assert.Equal(VesselBodyKey.Compute(mGoalA).Structure, VesselBodyKey.Compute(mGoalARen).Structure);
    }

    [Fact]
    public void Audit2_SliceKeyDistinguishesProjectionLanes_InertMachines_AndDriveOffTick()
    {
        var drv = VesselM2Fixtures.Parse("T 4\nM\n  C ?\n  C 2 2\n  C 2 0\n  P 1-0 1\n  O c1 c2\n").Machines[0];
        var exp = new VesselExpectationContract(new VesselLaneTest(0, VesselM2Fixtures.AtMask), HoldFrom: 1);

        var sLane1 = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            [drv], [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0)],
            new VesselPhysicalGoal(4, [new VesselGoalCase([], [], [
                new VesselExpectationGoalClause(new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1))]), exp)
            ])]), DriveOffTick: 0);

        var sLane2 = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            [drv], [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0)],
            new VesselPhysicalGoal(4, [new VesselGoalCase([], [], [
                new VesselExpectationGoalClause(new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 2))]), exp)
            ])]), DriveOffTick: 0);

        var sInert = sLane1 with
        {
            Response = new VesselPhysicalGoal(4, [new VesselGoalCase([], [0], sLane1.Response.Cases[0].Clauses)])
        };
        var sDriveOff = sLane1 with { DriveOffTick = 3 };

        var k1 = VesselSliceCompile.Compile(sLane1).Key;
        var k2 = VesselSliceCompile.Compile(sLane2).Key;
        var kInert = VesselSliceCompile.Compile(sInert).Key;
        var kOff = VesselSliceCompile.Compile(sDriveOff).Key;

        Assert.NotEqual(k1, k2);
        Assert.NotEqual(k1, kInert);
        Assert.NotEqual(k1, kOff);
    }

    [Fact]
    public void Audit3_MultiCaseSliceCertifiesAllCases_AndUnresolvedProtectionNeverBecomesSupports()
    {
        // Multi-case slice: Case 0 passes on sturdy body, Case 1 requires an impossible Min=99 -> MUST be Resists, NEVER Supports!
        var baseSlice = VesselM2Fixtures.BuildLoadSupportSlice();
        var impossibleCase = new VesselGoalCase([], [], [
            new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(3, 6), Min: 99)
        ]);
        var multiCaseSlice = baseSlice with
        {
            Response = new VesselPhysicalGoal(6, [baseSlice.Response.Cases[0], impossibleCase])
        };

        var sturdy = VesselM2Fixtures.BuildSturdyBody();
        var rMulti = VesselHarness.Evaluate(
            [sturdy], new VesselNoun(VesselNounRef.Single(0)),
            multiCaseSlice, new VesselFacetBinding(VesselNounRef.Single(0), [0]));
        Assert.Equal(VesselAffordance.Resists, rMulti.Classification.Verdict);
        Assert.False(rMulti.Classification.ResponseMet);

        // Unresolved protected clause (absent cell c99 on body!) -> MUST return Untested (no witness), NEVER Supports!
        var badProt = new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 99)), new VesselTickWindow(1, 6), Min: 1);
        var rUnres = VesselHarness.Evaluate(
            [sturdy], new VesselNoun(VesselNounRef.Single(0)),
            baseSlice, new VesselFacetBinding(VesselNounRef.Single(0), [0]),
            protectedClauses: [badProt]);
        Assert.Equal(VesselAffordance.Untested, rUnres.Classification.Verdict);
        Assert.Null(rUnres.Classification.Witness);
    }

    [Fact]
    public void Audit4_RecoveryControlRejectsPreLeakingColander_AndAbstractRejectsClonedSource()
    {
        // Colander leaks equally WITH and WITHOUT load -> ProbeRecoveryPersistence MUST return PersistsAfterRecovery == false!
        var (preLeak, _) = VesselM2Fixtures.BuildPreLeakingSeatBody();
        var recColander = VesselHarness.ProbeRecoveryPersistence(
            preLeak, loadCell: 0, monitoredCell: 1, loadAmount: 2, driveOffTick: 3, refillTick: 4, horizon: 7);
        Assert.False(recColander.Unresolved);
        Assert.False(recColander.PersistsAfterRecovery);

        // Abstract mode rejects a CLONED copy of the forbidden physical bridge (not just reference equality!)
        var bridgeSlice = VesselM2Fixtures.BuildAbstractBridgeSlice();
        var literalBridge = VesselM2Fixtures.BuildLiteralPhysicalBridge();
        var clonedBridge = literalBridge.Clone();
        var forbidden = new HashSet<VesselMachine>(ReferenceEqualityComparer.Instance) { literalBridge };

        var rClone = VesselHarness.Evaluate(
            [clonedBridge], new VesselNoun(VesselNounRef.Single(0)),
            bridgeSlice, new VesselFacetBinding(VesselNounRef.Single(0), [1, 0]),
            useMode: VesselSliceUse.Abstract, forbiddenSourceMachines: forbidden);
        Assert.True(rClone.ContainsAnySourceMachine);
        Assert.Equal(VesselAffordance.Untested, rClone.Classification.Verdict);
        Assert.Null(rClone.Classification.Witness);
    }

    [Fact]
    public void Audit5_SceneWriteBackChecksCollateralBeforeSupports_AndMeterCapsIntersect()
    {
        // Unprotected egg-box reached in scene MUST write Scene Breaks (NEVER clean Scene Supports)!
        var driver = VesselM2Fixtures.Parse("T 6\nM\n  C ?\n  C 2 2\n  P 1-0 1\n  O c1\n").Machines[0];
        var (eggBox, eggTpl) = VesselM2Fixtures.BuildFragileCoupledBody();
        var scene = new VesselNounScene([driver, eggBox], [new VesselNoun(VesselNounRef.Single(1), new VesselNounOrigin(eggTpl, []))]);
        var goal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(3, 6), Max: 0)
            ])
        ]);

        var store = new VesselProfileStore();
        var res = VesselNounPlanner.Plan(scene, goal, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 1, MaxEditCost: 1, MaxForks: 16, MaxRecordings: 128),
            store, new VesselStructuralSliceOracle(), new VesselNounPolicy(MaxUntestedPerAnchor: 2, MaxUntestedPerPlan: 2));

        Assert.Equal(VesselPlanOutcome.Certified, res.Inner.Outcome);
        Assert.Contains(res.Report.WrittenBack, wb => wb.Witness.Scope == VesselWitnessScope.Scene && wb.Witness.Verdict == VesselAffordance.Breaks);
        Assert.DoesNotContain(res.Report.WrittenBack, wb => wb.Witness.Scope == VesselWitnessScope.Scene && wb.Witness.Verdict == VesselAffordance.Supports);
        Assert.Single(res.Annotated);

        // External generous meter (1000) + tight budget MaxRecordings (3) MUST enforce the tighter cap (<= 3)!
        var generousMeter = new VesselReplayMeter(maxRecordings: 1000);
        var tightRes = VesselPlanner.Plan(scene.Machines, goal, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 3),
            meter: generousMeter);
        Assert.Equal(VesselPlanOutcome.Unresolved, tightRes.Outcome);
        Assert.Equal(VesselPlanCause.BudgetExhausted, tightRes.Cause);
        Assert.True(generousMeter.RecordingsReserved <= 3);
    }

    [Fact]
    public void Audit6_ForwardPositiveOnlyWithSparesEnabled_PredictsPossibleBreak_NeverFalseSafe()
    {
        var into = VesselWords.Bit(VesselWords.After);
        var drv1 = VesselM2Fixtures.Parse("T 4\nM\n  C ?\n  C ?\n  C *\n  C *\n  C 1 1\n  C 1 0\n  C 1 1\n  P 0-2 1\n  P 1-3 1\n  L n4 0\n  L n5 0\n  L n6 0\n  O L0 L1 L2\n").Machines[0];
        var sliceOut1 = new VesselFacetSlice(
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In)
            ],
            [drv1],
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 0, true),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 1, true),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 2, true)
            ],
            new VesselPhysicalGoal(4, [new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)
            ])]));

        // MaxSpareCouplings = 1 under positive-only out1 observation retains clean AND rupture variants ->
        // Load query MUST predict PossibleBreak, NEVER false-safe Agreed(Supports)!
        var grammar = new VesselMotifGrammar(Caps: [3], IncludeLoadPort: true, MaxSpareCouplings: 1, MaxCandidates: 64);
        var synth = VesselMotifEnumerator.Synthesize(grammar, [
            new VesselForwardObservation(
                sliceOut1,
                c => new VesselFacetBinding(VesselNounRef.Single(0), [c.Outlet1PortLane, c.Outlet2PortLane, c.Req1Socket, c.Req2Socket, c.EnableSocket]),
                VesselAffordance.Supports, DosePerStore: 3)
        ]);
        Assert.Contains(synth.SurvivingClass, c => c.HasLatchedRupture);

        var loadSlice = VesselM2Fixtures.BuildLoadSupportSlice(horizon: 6);
        var predLoad = VesselMotifEnumerator.PredictAcrossClass(
            synth.SurvivingClass, synth.Truncated, loadSlice,
            c => new VesselFacetBinding(VesselNounRef.Single(0), [c.LoadPortLane!.Value]),
            dosePerStore: 3);
        Assert.Equal(VesselPredictionKind.PossibleBreak, predLoad.Kind);
        Assert.True(predLoad.BreakingCount > 0);
    }

    [Fact]
    public void Audit7_UnprobedShortAtSourceReturnsUndetermined_AndMultiMachineInternalSeamRebasesCleanly()
    {
        // Unconfigured sourcePortIndex on an empty store -> ReadinessMenuExhausted == true AND Undetermined (NEVER WrongStructure!)
        var emptySourceSlice = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)],
            [VesselM2Fixtures.Parse("T 4\nM\n  C ?\n  C 4 0\n  P 0-1 1\n").Machines[0]],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, false)],
            new VesselPhysicalGoal(4, [new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, VesselWords.Bit(VesselWords.After), [], [], new VesselTickWindow(1, 4), MinAccepted: 1)
            ])]));
        var emptyStore = VesselM2Fixtures.Parse("T 4\nM\n  C 3 0\n  O c0\n").Machines[0];

        var cls = VesselRoleInduction.ClassifyBody(
            0, emptyStore, emptySourceSlice, new VesselFacetBinding(VesselNounRef.Single(0), [0]),
            sourcePortIndex: null);
        Assert.Equal(VesselBodyRoleClass.Undetermined, cls.Class);
        Assert.True(cls.ReadinessMenuExhausted);

        // Multi-machine noun starting at scene index 1 (shifted range [1, 2]) with internal seam partB(2) -> partA(1).lane1!
        var dummy = VesselM2Fixtures.Parse("T 6\nM\n  C 1 0\n").Machines[0];
        var partA = VesselM2Fixtures.Parse("T 6\nM\n  C 4 0\n  C 4 0\n  P 0-1 1\n  O c0 c1\n").Machines[0];
        var partB = VesselM2Fixtures.Parse("T 6\nM\n  C 1.1\n  C 4 0\n  P 0-1 1\n  O c1\n").Machines[0];
        var sceneMachines = new[] { dummy, partA, partB };
        var multiRef = new VesselNounRef(FirstMachine: 1, MachineCount: 2);
        var slice = VesselM2Fixtures.BuildLoadSupportSlice(horizon: 6);

        var rMulti = VesselHarness.Evaluate(
            sceneMachines, new VesselNoun(multiRef), slice,
            new VesselFacetBinding(multiRef, PortLanes: [0], PortLocalMachines: [0]));
        Assert.Equal(VesselAffordance.Supports, rMulti.Classification.Verdict);
        Assert.True(rMulti.DrivenCert!.CallerUntouched);
    }

    [Fact]
    public void Audit8_ExcessFlowAndPrematureDelivery_ReportExcessFlow_NotUnrelatedBlockingPressure()
    {
        // 1. FlowTerm Max overshoot (e.g. burst smoother dumping 2/tick instead of 1/tick -> later empties with ShortAtSource):
        //    MUST report VesselResistCause.ExcessFlow, NOT ShortAtSource!
        var burstDriver = VesselM2Fixtures.Parse("T 6\nM\n  C ?\n  C 4 4\n  C 9 0\n  P 1-0 4\n  O c2\n").Machines[0];
        var tooWideFiller = VesselM2Fixtures.Parse("T 6\nM\n  C 4 0\n  C ?\n  P 0-1 2\n  O c0\n").Machines[0];
        var into = VesselWords.Bit(VesselWords.After);
        var paceSlice = new VesselFacetSlice(
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)
            ],
            [burstDriver],
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: true)
            ],
            new VesselPhysicalGoal(6, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(2, 2), MinAccepted: 1, MaxAccepted: 1),
                    new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(3, 3), MinAccepted: 1, MaxAccepted: 1)
                ])
            ]));

        var rWide = VesselHarness.Evaluate(
            [tooWideFiller], new VesselNoun(VesselNounRef.Single(0)),
            paceSlice, new VesselFacetBinding(VesselNounRef.Single(0), [0, 1]),
            useMode: VesselSliceUse.Abstract);
        Assert.Equal(VesselAffordance.Resists, rWide.Classification.Verdict);
        Assert.Equal(VesselResistCause.ExcessFlow, rWide.Classification.Resist);

        // 2. CountClause Max overshoot from premature idle leak (leaky ?K0:0,+ valve draining into receiver before signal):
        //    MUST report VesselResistCause.ExcessFlow, NOT ShortAtSource!
        var valveDriver = VesselM2Fixtures.Parse("T 6\nM\n  C 1 0\n  C 9 0\n  L n0 0\n  O L0 c1\n").Machines[0];
        var leakyValve = VesselM2Fixtures.Parse("T 6\nM\n  C 4 4\n  C ?\n  K ?\n  P 0-1 1 ?K0:0,+\n").Machines[0];
        var valveSlice = new VesselFacetSlice(
            [
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)
            ],
            [valveDriver],
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 0, DriverPublishes: true),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: true)
            ],
            new VesselPhysicalGoal(6, [
                new VesselGoalCase([new VesselTimedEdit(0, 4, "fill 0 1")], [], [
                    new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(1, 4), Max: 0)
                ])
            ]));

        var rLeaky = VesselHarness.Evaluate(
            [leakyValve], new VesselNoun(VesselNounRef.Single(0)),
            valveSlice, new VesselFacetBinding(VesselNounRef.Single(0), [0, 1]));
        Assert.Equal(VesselAffordance.Resists, rLeaky.Classification.Verdict);
        Assert.Equal(VesselResistCause.ExcessFlow, rLeaky.Classification.Resist);

        // 3. Contrast: blocked sender (flimsy cap-1 box under load 2 -> driver.c1 stays > 0 because destination is full)
        //    MUST still report BlockedByRoom / RoomShort, NOT ExcessFlow!
        var rFlimsy = VesselHarness.Evaluate(
            [VesselM2Fixtures.BuildFlimsyBody()], new VesselNoun(VesselNounRef.Single(0)),
            VesselM2Fixtures.BuildLoadSupportSlice(), new VesselFacetBinding(VesselNounRef.Single(0), [0]));
        Assert.Equal(VesselAffordance.Resists, rFlimsy.Classification.Verdict);
        Assert.True(rFlimsy.Classification.Resist is VesselResistCause.BlockedByRoom or VesselResistCause.RoomShort);
    }
}
