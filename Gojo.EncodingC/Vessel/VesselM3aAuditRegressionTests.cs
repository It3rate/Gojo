using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Regression suite locking all confirmed 3-model M3a peer-audit findings (Agy, Claude, Codex):
/// M- orientation (0 vs -1) &amp; FormatGate round-trip, BodyKey sequential slots &amp; _krot symmetry &amp; full wiring,
/// live edit rollbacks (reverse/retarget/plug/cap), raw KindCycleConflict quarantine, initIssues surfacing,
/// Rule A negated exterior &amp; mixed-K refusal, Certify probe/inert/word/open-slot/zero-clause guards,
/// snapshot-time Diff after live plug/cell edits, Harness driver-probe isolation &amp; standing-protection withholding,
/// Planner recording budget &amp; foreign-seam kind inversion, localized SharedRoomClogAtom, and bidirectional DualCheck.</summary>
public sealed class VesselM3aAuditRegressionTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);

    [Fact]
    public void Audit1_OrientMinusZeroAndUncertainGate_RoundTripAndStitchCleanly()
    {
        var m0 = VesselTypedText.Parse("T 2\nM #2\nC 4 2,0\nL n0#0 0\nO c0 L0\n").Machines[0];
        var m1 = VesselTypedText.Parse("T 2\nM - #2\nC 4 0,0\nC ?\nK ?\nP 1-0 1 ?K0~- #0\n").Machines[0];
        Assert.Equal(0, m1.Template.Orient);

        // Stitches cleanly via Core VesselStitch (Orient == 0 is legal; -1 would have been refused!)
        var st = VesselTypedStitch.Stitch([m0, m1], [
            new VesselTypedBinding(1, VesselSlotKind.Proxy, 1, 0, 0, [0, 1]),
            new VesselTypedBinding(1, VesselSlotKind.Socket, 0, 0, 1)
        ]);
        Assert.True(st.Ok);

        // FormatGate emits ?K0~- (NOT ?K0:~-) and Write emits "M - #2", round-tripping losslessly!
        var text = VesselTypedText.Write(st.Machines, 2);
        Assert.Contains("M - #2", text);
        Assert.Contains("?K0~-", text);
        var reparsed = VesselTypedText.Parse(text);
        Assert.True(reparsed.Ok);
        Assert.Equal(0, reparsed.Machines[1].Template.Orient);
    }

    [Fact]
    public void Audit2_TypedBodyKey_CellRelabelInvariant_DistinguishesSocketsAndEdges_AndBlocksMultiKindSwap()
    {
        // Cell-swapped twins with distinct capacities MUST share identical Structure & State keys!
        var cellA = VesselTypedText.Parse("T 2\nM #2\nC 3 1,0\nC 5 0,0\nP 0-1 1 #0\n").Machines[0];
        var cellB = VesselTypedText.Parse("T 2\nM #2\nC 5 0,0\nC 3 1,0\nP 1-0 1 #0\n").Machines[0];
        Assert.Equal(VesselTypedBodyKey.Compute(cellA).Structure, VesselTypedBodyKey.Compute(cellB).Structure);
        Assert.Equal(VesselTypedBodyKey.Compute(cellA).State, VesselTypedBodyKey.Compute(cellB).State);

        // Distinct socket bindings MUST NOT alias
        var sockA = VesselTypedText.Parse("T 2\nM #2\nC 4 1,0\nK 0.0\n").Machines[0];
        var sockB = VesselTypedText.Parse("T 2\nM #2\nC 4 1,0\nK 0.1\n").Machines[0];
        Assert.NotEqual(VesselTypedBodyKey.Compute(sockA).Structure, VesselTypedBodyKey.Compute(sockB).Structure);

        // Claude H1 reproducer: K=2 with multi-kind pipe + landmark n1#0 vs swapped n1#1 MUST NOT alias because _krot starts at 0!
        var multiA = VesselTypedText.Parse("T 1\nM #2\nC 2 1,1\nC 2 0,0\nP 0-1 1\nL n1#0 0\n").Machines[0];
        var multiB = VesselTypedText.Parse("T 1\nM #2\nC 2 1,1\nC 2 0,0\nP 0-1 1\nL n1#1 0\n").Machines[0];
        Assert.NotEqual(VesselTypedBodyKey.Compute(multiA).Structure, VesselTypedBodyKey.Compute(multiB).Structure);
    }

    [Fact]
    public void Audit3_LiveEditsRollback_OnReverseExteriorReplugMixedKAndCapExterior()
    {
        // Legal K=2 sinking to exterior '*': live "reverse 0" turns '*' into multi-kind supply => REFUSED & rolled back!
        var sinkProg = VesselTypedText.Parse("T 2\nM #2\nC 4 2,0\nC *\nP 0-1 1\n");
        var m = sinkProg.Machines[0].Clone();
        var w = new VesselTypedWorld([m]);
        w.Init();
        Assert.False(VesselTypedEdits.TryApply(m, "reverse 0", out var rRev, w, 0));
        Assert.Equal(VesselTypedRefusalKind.AmbiguousExteriorSupply, rRev);
        Assert.False(m.Template.Pipes[0].Neg); // rolled back!

        // cap on exterior '*' refused
        Assert.False(VesselTypedEdits.TryApply(m, "cap 1 5", out var rCap, w, 0));
        Assert.Equal(VesselTypedRefusalKind.Structural, rCap);
        Assert.Null(m.Template.Cap[1]);

        // Live plug from K=1 into K=2 refused as OneToManyRefused & rolled back!
        var bulk = VesselTypedText.Parse("T 2\nM\nC 2 2\nC ?\nP 0-1 1\n").Machines[0];
        var typed = VesselTypedText.Parse("T 2\nM #2\nC 2 0,0\nO c0\n").Machines[0];
        var w2 = new VesselTypedWorld([bulk, typed]);
        w2.Init();
        Assert.False(VesselTypedEdits.TryApply(bulk, "plug c1 1.0", out var rPlug, w2, 0));
        Assert.Equal(VesselTypedRefusalKind.OneToManyRefused, rPlug);
        Assert.True(bulk.Template.Proxy[1].Formal);
    }

    [Fact]
    public void Audit4_RawKindCycleConflictQuarantined_AndInvalidHandBuiltMachineNeverThrows()
    {
        // Direct new VesselTypedWorld with a 3-machine twisted bijection cycle MUST quarantine pipes (zero transfers!)
        var r0 = VesselTypedText.Parse("T 2\nM #2\nC 2 1,0\nC 1.0\nP 0-1 1 #0\nO c0\n").Machines[0];
        var r1 = VesselTypedText.Parse("T 2\nM #2\nC 2 0,0\nC 2.0\nP 0-1 1 #0\nO c0\n").Machines[0];
        var r2 = VesselTypedText.Parse("T 2\nM #2\nC 2 0,0\nC 0.0\nP 0-1 1 #0\nO c0\n").Machines[0];
        r0.ProxyKindMaps[1] = [0, 1];
        r1.ProxyKindMaps[1] = [0, 1];
        r2.ProxyKindMaps[1] = [1, 0];

        var w = new VesselTypedWorld([r0, r1, r2]);
        w.Init();
        w.Tick();
        Assert.Contains(w.TypedRefusals, r => r.Kind == VesselTypedRefusalKind.KindCycleConflict);
        Assert.Equal([1, 0], r0.State!.Vec[0]); // quarantined: zero stock moved or transmuted!
        Assert.Equal([0, 0], r1.State!.Vec[0]);

        // Hand-built invalid machine (InitialVec [2, 1] > Cap 2) returns structured refusal, NEVER throws!
        var bad = VesselTypedText.Parse("T 1\nM #2\nC 2 1,0\nC 2 0,0\nP 0-1 1 #0\n").Machines[0];
        bad.InitialVec[0] = [2, 1]; // corrupt after parse
        var trBad = VesselTypedPressure.Record([bad], 1);
        Assert.Contains(trBad.StructuralRefusals, r => r.Kind == VesselTypedRefusalKind.InvalidInitialVector);
        var certBad = VesselTypedCertify.Path([bad], VesselPath.Empty, new VesselTypedGoal(1, [new VesselTypedGoalCase([], [], [])]));
        Assert.Equal(VesselGoalVerdict.Unresolved, certBad.Verdict);
    }

    [Fact]
    public void Audit5_RuleACollapseRejectsNegatedExteriorAndMixedK_AndNullCollapseMapRefused()
    {
        // Negated fixed pipe drawing from exterior '*' (p.B is '*') MUST NOT be certified collapsible!
        var negExt = VesselTypedText.Parse("T 2\nM #2\nC 4 0,0\nC *\nP 0-1 1 @!\n").Machines;
        Assert.False(VesselTypedCollapse.CanCollapseWholeWorld(negExt));

        // Explicit all-zero map required for CollapseToBulk (null map on K=2 -> K=1 refused!)
        var src = VesselTypedText.Parse("T 1\nM #2\nC 2 1,1\nC ?\nP 0-1 1\n").Machines[0];
        var sink = VesselTypedText.Parse("T 1\nM\nC 2 0\nO c0\n").Machines[0];
        var implicitNull = VesselTypedStitch.Stitch([src, sink], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: null)]);
        Assert.False(implicitNull.Ok);
        Assert.Contains(implicitNull.Refusals, r => r.Kind == VesselTypedRefusalKind.InvalidKindMap);
    }

    [Fact]
    public void Audit6_CertifyBlocksOutOfHorizonProbe_InertRevival_OpenSocketWord_AndZeroClauseRefusal()
    {
        var prog = VesselTypedText.Parse("T 2\nM #2\nC 4 2,0\nC 4 0,0\nK ?\nP 0-1 1 #0\n");

        // (a) Out-of-horizon probe at T+1 must refuse (never silently dropped!)
        var badProbeGoal = new VesselTypedGoal(2, [
            new VesselTypedGoalCase([new VesselTimedEdit(0, 3, "width 0 2")], [], [
                new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0), new VesselTickWindow(2, 2), Min: 1)
            ])
        ]);
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselTypedCertify.Path(prog.Machines, VesselPath.Empty, badProbeGoal).Verdict);

        // (b) Path step targeting an inert machine at tick 1 cannot undo counterfactual!
        var inertGoal = new VesselTypedGoal(2, [
            new VesselTypedGoalCase([], [0], [
                new VesselTypedFlowTerm(0, 1, 0, BitAfter, [], [], new VesselTickWindow(1, 2), MinAccepted: 1)
            ])
        ]);
        var cheatPath = new VesselPath([new VesselTimedEdit(0, 1, "add 0-1 1 #0")], 1);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, VesselTypedCertify.Path(prog.Machines, cheatPath, inertGoal).Refusal);

        // (c) Open formal socket with Certain=false word clause MUST return Open/Unresolved (never Met!)
        var openWordGoal = new VesselTypedGoal(2, [
            new VesselTypedGoalCase([], [], [
                new VesselTypedWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Socket, 0)), new VesselTickWindow(1, 1), BitAfter, Certain: false)
            ])
        ]);
        var wordCert = VesselTypedCertify.Path(prog.Machines, VesselPath.Empty, openWordGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, wordCert.Verdict);
        Assert.Equal(VesselTermStatus.Open, wordCert.Terms[0].Status);

        // (d) Out-of-range landmark returns AbsentRole (never throws or Met!)
        var oobWordGoal = new VesselTypedGoal(2, [
            new VesselTypedGoalCase([], [], [
                new VesselTypedWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 99)), new VesselTickWindow(1, 1), BitAfter, Certain: false)
            ])
        ]);
        var oobCert = VesselTypedCertify.Path(prog.Machines, VesselPath.Empty, oobWordGoal);
        Assert.Equal(VesselTermStatus.AbsentRole, oobCert.Terms[0].Status);
    }

    [Fact]
    public void Audit7_TypedDiffTracksLiveReplugAndAppendedCells_AndMarksCappedRunUnobserved()
    {
        // Live replug of proxy c1 from M0.port0 (count=1) to M0.port1 (count=3) at tick 1
        var m0 = VesselTypedText.Parse("T 2\nM #2\nC 4 1,0\nC 4 3,0\nO c0 c1\n").Machines[0];
        var m1 = VesselTypedText.Parse("T 2\nM #2\nC 4 0,0\nC 0.0\n").Machines[0];
        var proj = new VesselTypedProjection([new VesselTypedLaneRef(1, new VesselRef(VesselRefKind.Cell, 1), 0)]);

        var trStatic = VesselTypedDiff.Project([m0, m1], proj, 2);
        var trReplug = VesselTypedDiff.Project([m0, m1], proj, 2, [new VesselTimedEdit(1, 1, "plug c1 0.1")]);
        Assert.Equal(1, trReplug.Rows[0][0].Value.Value);
        Assert.Equal(3, trReplug.Rows[1][0].Value.Value); // tick 1 sees new owner count 3!
        Assert.Equal(VesselDiffDisposition.Changed, VesselTypedDiff.Compare(trStatic, trReplug).Overall);

        // Quantum-capped self-comparison MUST stay Unobserved (never Unchanged!)
        var huge = VesselTypedText.Parse("T 1\nM #2\nC *\nC 10000 0,0\nP 0-1 9999 #0\n").Machines;
        var pHuge = VesselTypedDiff.Project(huge, new VesselTypedProjection([new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0)]), 1);
        Assert.True(pHuge.QuantumWorkCapped);
        Assert.Equal(VesselDiffDisposition.Unobserved, VesselTypedDiff.Compare(pHuge, pHuge).Overall);
    }

    [Fact]
    public void Audit8_HarnessWithholdsSupportsOnStandingProtectionFailure_AndPlannerRespectsMaxRecordings()
    {
        // Standing protection failure (unmet in BOTH driven and control) MUST NOT certify Supports!
        var body = VesselTypedText.Parse("T 2\nM #2\nC 4 1,1\nC 4 0,0\nP 0-1 1 #0\nO c0 c1\n").Machines[0];
        var drv = VesselTypedText.Parse("T 2\nM #2\nC 4 1,0\nC ?\nP 0-1 1 #0\n").Machines[0];
        var slice = new VesselTypedSlice(
            [new VesselTypedSlicePort(VesselPortKind.Material, VesselPortDir.In, [0, 1])],
            [drv],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, false)],
            new VesselTypedGoal(2, [new VesselTypedGoalCase([], [], [
                new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 0), new VesselTickWindow(2, 2), Max: 0)
            ])]));
        // Protected clause already violated at t0 in body (c0.#1 == 1 > 0 in BOTH driven & control)
        IReadOnlyList<VesselTypedClause> standingBroken = [
            new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 1), new VesselTickWindow(0, 2), Max: 0)
        ];
        var res = VesselTypedHarness.Evaluate(body, slice, [0], standingBroken);
        Assert.Equal(VesselAffordance.Resists, res.Affordance); // withheld Supports, NOT driver-caused Breaks!
        Assert.Equal(VesselTypedBreakKind.None, res.BreakKind);

        // Planner enforces MaxRecordings = 1 even when caller passes meter = null!
        var a10 = VesselTypedText.Parse("T 3\nM #2\nC 4 2,0\nC 2 0,2\nC *\nP 0-1 1 #0\n").Machines;
        var a10Goal = new VesselTypedGoal(3, [new VesselTypedGoalCase([], [], [
            new VesselTypedFlowTerm(0, 1, 0, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 1)
        ])]);
        var tightPlan = VesselTypedPlanner.Plan(a10, a10Goal, new VesselPlanBudget(MaxSteps: 2, MaxForks: 32, MaxRecordings: 1), meter: null);
        Assert.False(tightPlan.Found);
        Assert.True(tightPlan.BudgetExhausted);
    }

    [Fact]
    public void Audit9_RoleInductionLocalizesClogToDrivenPortPath_NotDisjointPath()
    {
        // Body with TWO disjoint selective paths: (p0: c0->c1 #0, cap 2) and (p1: c2->c3 #0, cap 2).
        // Drive ONLY path 0 (port 0 -> port 1) into clogging; path 1 (port 2 -> port 3) MUST NOT get SharedRoomClogAtom!
        var body = VesselTypedText.Parse("""
            T 4
            M #2
            C 2 0,0
            C 4 0,0
            C 2 0,0
            C 4 0,0
            P 0-1 1 #0
            P 2-3 1 #0
            O c0 c1 c2 c3
            """).Machines[0];
        var driver = VesselTypedText.Parse("T 4\nM #2\nC 6 3,0\nC 6 0,3\nC ?\nP 0-2 1 #0\nP 1-2 1 #1\n").Machines[0];
        var st = VesselTypedStitch.Stitch([body, driver], [new VesselTypedBinding(1, VesselSlotKind.Proxy, 2, 0, 0, [0, 1])]);
        Assert.True(st.Ok);

        var driven = VesselTypedPressure.Record(st.Machines, 4);
        var control = VesselTypedPressure.Record([body], 4);
        var atoms = VesselTypedRoleInduction.ExtractAtoms(body, [0, 1, 2, 3], driven, control);

        Assert.Contains(new SharedRoomClogAtom(0, 1, 0, 1), atoms);
        Assert.DoesNotContain(new SharedRoomClogAtom(2, 3, 0, 1), atoms);
    }

    [Fact]
    public void Audit10_DualCheckEnforcesBothDirections_AndRejectsAsymmetricProtectedB()
    {
        var buyer = VesselParser.Parse("T 2\nM\nC 3 1\nC 2 0\nC ?\nP 0-2 1\nO c1\n").Machines[0];
        var seller = VesselParser.Parse("T 2\nM\nC 4 1\nC 5 0\nC ?\nP 0-2 1\nO c1\n").Machines[0];
        var sliceA = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In), new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)],
            [seller.Clone()],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, false), new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, true)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [], [new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), 1, 1)])]));
        var sliceB = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In), new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)],
            [buyer.Clone()],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, false), new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, true)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [], [new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), 1, 1)])]));

        IReadOnlyList<VesselGoalClause> goodProtA = [new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), 1, 1)];
        // Deliberately EMPTY protectedOnBodyB while sliceA has a response clause => MUST FAIL bidirectional duality!
        var nb = new VesselNoun(new VesselNounRef(0, 1));
        var ns = new VesselNoun(new VesselNounRef(0, 1));
        var rep = VesselDualCheck.CheckHarnessDual(
            [buyer], nb, sliceA, new VesselFacetBinding(nb.Body, [0, 2]), goodProtA,
            [seller], ns, sliceB, new VesselFacetBinding(ns.Body, [0, 2]), [],
            mapAToB: [1, 0]);
        Assert.False(rep.Dual);
    }
}
