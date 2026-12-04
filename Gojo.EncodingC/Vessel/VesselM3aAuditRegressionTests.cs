using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Regression suite locking all confirmed 3-model M3a peer-audit findings (Agy, Claude, Codex)
/// directly against unified Core V4 + Plan/ + Nouns/.</summary>
public sealed class VesselM3aAuditRegressionTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);

    [Fact]
    public void Audit1_OrientMinusZeroAndUncertainGate_RoundTripAndStitchCleanly()
    {
        var m0 = VesselParser.Parse("T 2\nM #2\nC 4 2,0\nL n0#0 0\nO c0 L0\n").Machines[0];
        var m1 = VesselParser.Parse("T 2\nM - #2\nC 4 0,0\nC ?\nK ?\nP 1-0 1 ?K0~- #0\n").Machines[0];
        Assert.Equal(0, m1.Orient);

        var st = VesselStitch.Stitch([m0, m1], [
            new VesselBinding(1, VesselSlotKind.Proxy, 1, 0, 0, KindMap: [0, 1]),
            new VesselBinding(1, VesselSlotKind.Socket, 0, 0, 1)
        ]);
        Assert.NotNull(st.Machines);
        Assert.Empty(st.Refusals);

        var text = VesselText.Write(st.Machines!, 2);
        Assert.Contains("M - #2", text);
        Assert.Contains("?K0~-", text);
        var reparsed = VesselParser.TryParse(text);
        Assert.True(reparsed.Ok);
        Assert.Equal(0, reparsed.Program!.Machines[1].Orient);
    }

    [Fact]
    public void Audit2_TypedBodyKey_CellRelabelInvariant_DistinguishesSocketsAndEdges_AndBlocksMultiKindSwap()
    {
        var cellA = VesselParser.Parse("T 2\nM #2\nC 3 1,0\nC 5 0,0\nP 0-1 1 #0\n").Machines[0];
        var cellB = VesselParser.Parse("T 2\nM #2\nC 5 0,0\nC 3 1,0\nP 1-0 1 #0\n").Machines[0];
        Assert.Equal(VesselBodyKey.Compute(cellA).Structure, VesselBodyKey.Compute(cellB).Structure);
        Assert.Equal(VesselBodyKey.Compute(cellA).State, VesselBodyKey.Compute(cellB).State);

        var sockA = VesselParser.Parse("T 2\nM #2\nC 4 1,0\nK 0.0\n").Machines[0];
        var sockB = VesselParser.Parse("T 2\nM #2\nC 4 1,0\nK 0.1\n").Machines[0];
        Assert.NotEqual(VesselBodyKey.Compute(sockA).Structure, VesselBodyKey.Compute(sockB).Structure);

        var multiA = VesselParser.Parse("T 1\nM #2\nC 2 1,1\nC 2 0,0\nP 0-1 1\nL n1#0 0\n").Machines[0];
        var multiB = VesselParser.Parse("T 1\nM #2\nC 2 1,1\nC 2 0,0\nP 0-1 1\nL n1#1 0\n").Machines[0];
        Assert.NotEqual(VesselBodyKey.Compute(multiA).Structure, VesselBodyKey.Compute(multiB).Structure);
    }

    [Fact]
    public void Audit3_LiveEditsRollback_OnReverseExteriorReplugMixedKAndCapExterior()
    {
        var sinkProg = VesselParser.Parse("T 2\nM #2\nC 4 2,0\nC *\nP 0-1 1\n");
        var m = sinkProg.Machines[0].Clone();
        var w = new VesselWorld([m]);
        w.Init();
        Assert.False(VesselEdits.TryApply(m, "reverse 0", out _, out var rRev, [m], 0));
        Assert.Equal(VesselStructuralRefusalKind.AmbiguousExteriorSupply, rRev);
        Assert.False(m.Pipes[0].Neg);

        Assert.False(VesselEdits.TryApply(m, "cap 1 5", out _, out var rCap, [m], 0));
        Assert.Equal(VesselStructuralRefusalKind.Structural, rCap);
        Assert.Null(m.Cap[1]);

        var bulk = VesselParser.Parse("T 2\nM\nC 2 2\nC ?\nP 0-1 1\n").Machines[0];
        var typed = VesselParser.Parse("T 2\nM #2\nC 2 0,0\nO c0\n").Machines[0];
        var scope = new List<VesselMachine> { bulk, typed };
        var w2 = new VesselWorld(scope);
        w2.Init();
        Assert.False(VesselEdits.TryApply(bulk, "plug c1 1.0", out _, out var rPlug, scope, 0));
        Assert.True(rPlug is VesselStructuralRefusalKind.CollapseDrawRefused or VesselStructuralRefusalKind.InvalidKindMap);
        Assert.True(bulk.Proxy[1].Formal);
    }

    [Fact]
    public void Audit4_RawKindCycleConflictQuarantined_AndInvalidHandBuiltMachineNeverThrows()
    {
        var r0 = VesselParser.Parse("T 2\nM #2\nC 2 1,0\nC 1.0\nP 0-1 1 #0\nO c0\n").Machines[0];
        var r1 = VesselParser.Parse("T 2\nM #2\nC 2 0,0\nC 2.0\nP 0-1 1 #0\nO c0\n").Machines[0];
        var r2 = VesselParser.Parse("T 2\nM #2\nC 2 0,0\nC 0.0\nP 0-1 1 #0\nO c0\n").Machines[0];
        r0.ProxyKindMaps[1] = [0, 1];
        r1.ProxyKindMaps[1] = [0, 1];
        r2.ProxyKindMaps[1] = [1, 0];

        var w = new VesselWorld([r0, r1, r2]);
        w.Init();
        w.Tick();
        Assert.Contains(w.StructuralRefusals, r => r.Kind == VesselStructuralRefusalKind.KindCycleConflict);
        Assert.Equal([1, 0], r0.State!.Vec![0]);
        Assert.Equal([0, 0], r1.State!.Vec![0]);

        var bad = VesselParser.Parse("T 1\nM #2\nC 2 1,0\nC 2 0,0\nP 0-1 1 #0\n").Machines[0];
        bad.InitialVec[0] = [2, 1];
        var trBad = VesselPressureRead.Record([bad], 1);
        Assert.Contains(trBad.StructuralRefusals, r => r.Kind == VesselStructuralRefusalKind.InvalidInitialVector);
        var certBad = VesselCertify.Path([bad], VesselPath.Empty, new VesselPhysicalGoal(1, [new VesselGoalCase([], [], [])]));
        Assert.Equal(VesselGoalVerdict.Unresolved, certBad.Verdict);
    }

    [Fact]
    public void Audit5_RuleACollapseRejectsNegatedExteriorAndMixedK_AndNullCollapseMapRefused()
    {
        var negExt = VesselParser.Parse("T 2\nM #2\nC 4 0,0\nC *\nP 0-1 1 @!\n").Machines;
        Assert.False(VesselCollapse.CanCollapseWholeWorldToK1(negExt));

        var src = VesselParser.Parse("T 1\nM #2\nC 2 1,1\nC ?\nP 0-1 1\n").Machines[0];
        var sink = VesselParser.Parse("T 1\nM\nC 2 0\nO c0\n").Machines[0];
        var implicitNull = VesselStitch.Stitch([src, sink], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: null)]);
        Assert.False(implicitNull.Ok);
        Assert.Contains(implicitNull.StructuredRefusals, r => r.Kind == VesselStructuralRefusalKind.InvalidKindMap);
    }

    [Fact]
    public void Audit6_CertifyBlocksOutOfHorizonProbe_InertRevival_OpenSocketWord_AndZeroClauseRefusal()
    {
        var prog = VesselParser.Parse("T 2\nM #2\nC 4 2,0\nC 4 0,0\nK ?\nP 0-1 1 #0\n");

        var badProbeGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([new VesselTimedEdit(0, 3, "width 0 2")], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0), new VesselTickWindow(2, 2), Min: 1)
            ])
        ]);
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(prog.Machines, VesselPath.Empty, badProbeGoal).Verdict);

        var inertGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [0], [
                new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 2), MinAccepted: 1, Kind: 0)
            ])
        ]);
        var cheatPath = new VesselPath([new VesselTimedEdit(0, 1, "add 0-1 1 #0")], 1);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, VesselCertify.Path(prog.Machines, cheatPath, inertGoal).Refusal);

        var openWordGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Socket, 0)), new VesselTickWindow(1, 1), BitAfter, Certain: false)
            ])
        ]);
        var wordCert = VesselCertify.Path(prog.Machines, VesselPath.Empty, openWordGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, wordCert.Verdict);
        Assert.Equal(VesselTermStatus.Open, wordCert.Goal.Terms[0].Status);

        var oobWordGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 99)), new VesselTickWindow(1, 1), BitAfter, Certain: false)
            ])
        ]);
        var oobCert = VesselCertify.Path(prog.Machines, VesselPath.Empty, oobWordGoal);
        Assert.Equal(VesselTermStatus.AbsentRole, oobCert.Goal.Terms[0].Status);
    }

    [Fact]
    public void Audit7_TypedDiffTracksLiveReplugAndAppendedCells_AndMarksCappedRunUnobserved()
    {
        var m0 = VesselParser.Parse("T 2\nM #2\nC 4 1,0\nC 4 3,0\nO c0 c1\n").Machines[0];
        var m1 = VesselParser.Parse("T 2\nM #2\nC 4 0,0\nC 0.0\n").Machines[0];
        var proj = new VesselProjection([new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1), 0)]);

        var trStatic = VesselProject.Record([m0, m1], proj, 2);
        var trReplug = VesselProject.Record([m0, m1], proj, 2, [new VesselTimedEdit(1, 1, "plug c1 0.1")]);
        Assert.Equal(1, trReplug.Rows[0][0].Value.Value);
        Assert.Equal(3, trReplug.Rows[1][0].Value.Value);
        Assert.Equal(VesselDiffDisposition.Changed, VesselDiff.Between(trStatic, 1, trReplug, 1).Lanes[0].Disposition);

        var huge = VesselParser.Parse("T 1\nM #2\nC *\nC 10000 0,0\nP 0-1 9999 #0\n").Machines;
        var pHuge = VesselProject.Record(huge, new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0)]), 1);
        Assert.True(pHuge.QuantumWorkCapped);
        Assert.Equal(VesselDiffDisposition.Unobserved, VesselDiff.Between(pHuge, 1, pHuge, 1).Lanes[0].Disposition);
    }

    [Fact]
    public void Audit8_HarnessWithholdsSupportsOnStandingProtectionFailure_AndPlannerRespectsMaxRecordings()
    {
        var body = VesselParser.Parse("T 2\nM #2\nC 4 1,1\nC 4 0,0\nP 0-1 1 #0\nO c0 c1\n").Machines[0];
        var drv = VesselParser.Parse("T 2\nM #2\nC 4 1,0\nC ?\nP 0-1 1 #0\n").Machines[0];
        var slice = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In, [0, 1])],
            [drv],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, false)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 0), new VesselTickWindow(2, 2), Max: 0)
            ])]));
        IReadOnlyList<VesselGoalClause> standingBroken = [
            new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), 1), new VesselTickWindow(0, 2), Max: 0)
        ];
        var noun = new VesselNoun(VesselNounRef.Single(0));
        var res = VesselHarness.Evaluate([body], noun, slice, new VesselFacetBinding(noun.Body, [0]), protectedClauses: standingBroken);
        Assert.Equal(VesselAffordance.Resists, res.Classification.Verdict);
        Assert.Empty(res.Classification.Collateral);

        var a10 = VesselParser.Parse("T 3\nM #2\nC 4 2,0\nC 2 0,2\nC *\nP 0-1 1 #0\n").Machines;
        var a10Goal = new VesselPhysicalGoal(3, [new VesselGoalCase([], [], [
            new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 3), MinAccepted: 1, Kind: 0)
        ])]);
        var tightPlan = VesselPlanner.Plan(a10, a10Goal, VesselRegime.Repair, new VesselPlanBudget(MaxSteps: 2, MaxForks: 32, MaxRecordings: 1), meter: null);
        Assert.Equal(VesselPlanOutcome.Unresolved, tightPlan.Outcome);
        Assert.Equal(VesselPlanCause.BudgetExhausted, tightPlan.Cause);
    }

    [Fact]
    public void Audit9_RoleInductionLocalizesClogToDrivenPortPath_NotDisjointPath()
    {
        var body = VesselParser.Parse("""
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
        var driver = VesselParser.Parse("T 4\nM #2\nC 6 3,0\nC 6 0,3\nC ?\nP 0-2 1 #0\nP 1-2 1 #1\n").Machines[0];
        var st = VesselStitch.Stitch([body, driver], [new VesselBinding(1, VesselSlotKind.Proxy, 2, 0, 0, KindMap: [0, 1])]);
        Assert.NotNull(st.Machines);

        var driven = VesselPressureRead.Record(st.Machines!, 4);
        var control = VesselPressureRead.Record([body], 4);
        var atoms = VesselRoleInduction.ExtractTypedAtoms(body, [0, 1, 2, 3], driven, control);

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
        var nb = new VesselNoun(new VesselNounRef(0, 1));
        var ns = new VesselNoun(new VesselNounRef(0, 1));
        var rep = VesselDualCheck.CheckHarnessDual(
            [buyer], nb, sliceA, new VesselFacetBinding(nb.Body, [0, 2]), goodProtA,
            [seller], ns, sliceB, new VesselFacetBinding(ns.Body, [0, 2]), [],
            mapAToB: [1, 0]);
        Assert.False(rep.Dual);
    }
}
