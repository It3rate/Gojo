using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Regression tests locking the 3-model Core V4 adversarial audit fixes across Plan/ and Nouns/.</summary>
public sealed class VesselCoreV4AuditRegressionTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);
    private static readonly int BitBefore = VesselWords.Bit(VesselWords.Before);

    [Fact]
    public void AuditV4_01_Certify_TabWhitespaceProbeCutGuard_CollapseFlowUnobserved_AndDynamicProxyFlow()
    {
        // (a) Tab-separated `recruit\t0` must not bypass the probe-cut guard!
        var prog = VesselParser.Parse("V 4\nT 2\nM\nC 4 F [1]\nC 4 F []\nP 0-1 1\n");
        var probeCutGoal = new VesselPhysicalGoal(2, [new VesselGoalCase(
            [new VesselTimedEdit(0, 0, "cut\t0")],
            [],
            [new VesselParcelAtClause(0, 1, 1, new VesselTickWindow(2, 2), Present: true)])]);
        var tabDefeat = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 0, "recruit\t0")], 1), probeCutGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, tabDefeat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, tabDefeat.Refusal);

        // (b) EvaluateFlow with ft.Kind != null across a CollapseToBulk proxy returns Unobserved!
        var m0 = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 1,1\nC ?\nP 0-1 1 #0\n").Machines[0];
        var m1 = VesselParser.Parse("V 4\nT 2\nM\nC 4 0\nO c0\n").Machines[0];
        var st = VesselStitch.Stitch([m0, m1], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 0])]);
        Assert.True(st.Ok);
        var bulkFlowGoal = new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
            [new VesselFlowTerm(0, Cell: 1, BitAfter, [], [], new VesselTickWindow(1, 2), MinAccepted: 1, Kind: 0)])]);
        var cBulk = VesselCertify.Path(st.Machines, VesselPath.Empty, bulkFlowGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cBulk.Verdict);
        Assert.Equal(VesselTermStatus.Unobserved, cBulk.Goal.Terms[0].Status);

        // (c) EvaluateFlow resolves proxy per tick (formal at t=0, plugged at t=1)
        var mPlugSrc = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 2,0\nC ?\nP 0-1 1 #0\n").Machines[0];
        var mPlugDst = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 0,0\nO c0\n").Machines[0];
        var dynGoal = new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
            [new VesselFlowTerm(0, Cell: 1, BitAfter, [], [], new VesselTickWindow(1, 2), MinAccepted: 1, Kind: 0)])]);
        var cDyn = VesselCertify.Path(
            [mPlugSrc, mPlugDst],
            new VesselPath([new VesselTimedEdit(0, 1, "plug c1 1.0")], 1),
            dynGoal);
        Assert.Equal(VesselGoalVerdict.Reached, cDyn.Verdict);

        // (d) EvaluateOrder with Cell == null && !ExactSequence returns Unobserved on same-tick multi-cell tie!
        var tieProg = VesselParser.Parse("""
            V 4
            T 1
            M
            C 4 F [1]
            C 4 F [2]
            C 4 F []
            C 4 F []
            P 0-2 1
            P 1-3 1
            """);
        var subseqTieGoal = new VesselPhysicalGoal(1, [new VesselGoalCase([], [],
            [new VesselOrderClause(0, Cell: null, [1, 2], BitBefore, new VesselTickWindow(1, 1), ExactSequence: false)])]);
        var cTie = VesselCertify.Path(tieProg.Machines, VesselPath.Empty, subseqTieGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, cTie.Verdict);
        Assert.Equal(VesselTermStatus.Unobserved, cTie.Goal.Terms[0].Status);
    }

    [Fact]
    public void AuditV4_02_Binder_LiveBuriedParcel_SwitchTickExact_WithoutOverDrainingTarget()
    {
        // Live regime (stageTick = 1) buried depth = 1:
        // Blocker 1 leaves on tick 1 -> switchTick must be 1 + 1 = 2 (NOT 3!), so target 2 goes to c1 (not staging c2)!
        var prog = VesselParser.Parse("""
            V 4
            T 4
            M
            C 4 F [1,2]
            C 4 F []
            C 4 F []
            P~ 0-1 1
            P~ 0-2 1
            """);
        var goal = new VesselPhysicalGoal(4, [new VesselGoalCase([], [],
            [
                new VesselParcelDeliveredClause(0, 1, 2, BitAfter, [], [], new VesselTickWindow(1, 4), Expected: true),
                new VesselParcelAtClause(0, 2, 1, new VesselTickWindow(4, 4), Present: true)
            ])]);

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        Assert.NotEmpty(plan.MinimalClass);
        Assert.Equal(VesselGoalVerdict.Reached, plan.MinimalClass[0].Verdict);
    }

    [Fact]
    public void AuditV4_03_CollateralClassifier_IdentitySwap_IgnoresBackgroundControlArrival()
    {
        // Body c0 holds protected [11], c1 holds [22] and moves 22 into c0 on tick 2 in BOTH control and driven.
        // Driver pulls 11 out of c0 into Bag on tick 1 -> control keeps 11, driven loses 11 while 22 arrives in BOTH runs.
        // Must classify as ProtectedDeviation (NOT IdentitySwap, because 22 arrived identically in control!).
        var body = VesselParser.Parse("""
            V 4
            T 3
            M
            C 4 F [11]
            C 4 F [22]
            P~ 1-0 1 ^L0:+
            L n1 0
            O c0
            """).Machines[0];
        // Make P 1-0 active from tick 1 so 22 moves into c0 in both control and driven
        body.Pipes[0].Spare = false;
        body.Pipes[0].Active = true;
        body.Pipes[0].Recruit = null;

        var driver = VesselParser.Parse("""
            V 4
            T 3
            M
            C ?
            C 4 0
            P 0-1 1
            """).Machines[0];

        var slice = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)],
            [driver],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false)],
            new VesselPhysicalGoal(3, [new VesselGoalCase([], [],
                [new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(1, 3), Min: 1, Quantifier: VesselWindowQuantifier.Exists)])]));

        var noun = new VesselNoun(VesselNounRef.Single(0));
        var binding = new VesselFacetBinding(noun.Body, [0]);
        var prot = new VesselGoalClause[]
        {
            new VesselParcelAtClause(0, 0, 11, new VesselTickWindow(3, 3), Present: true, SeedPart: 0)
        };

        var eval = VesselHarness.Evaluate([body], noun, slice, binding, protectedClauses: prot);
        Assert.Equal(VesselAffordance.Breaks, eval.Classification.Verdict);
        Assert.Contains(eval.Classification.Collateral, c => c.Kind == VesselBreakKind.ProtectedDeviation);
        Assert.DoesNotContain(eval.Classification.Collateral, c => c.Kind == VesselBreakKind.IdentitySwap);
    }

    [Fact]
    public void AuditV4_04_BodyKey_MultiMachineInternalSeam_PinsKindSymmetry()
    {
        // Two 2-machine bodies sharing an internal material seam:
        // Body A routes kind 0 to kind 0; Body B swaps kinds via [1,0] map on M1 while M0's stock is [1,0].
        // Because M0 and M1 share an internal seam, independent per-machine kind permutations MUST NOT alias Body A and Body B!
        var m0 = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 1,0\nO c0\n").Machines[0];
        var m1Id = VesselParser.Parse("V 4\nT 2\nM #2\nC 0.0 [0,1]\nC 4 0,0\nP 0-1 1 #0\n").Machines[0];
        var m1Swap = VesselParser.Parse("V 4\nT 2\nM #2\nC 0.0 [1,0]\nC 4 0,0\nP 0-1 1 #0\n").Machines[0];

        var keyA = VesselBodyKey.Compute([m0.Clone(), m1Id], new VesselNounRef(0, 2));
        var keyB = VesselBodyKey.Compute([m0.Clone(), m1Swap], new VesselNounRef(0, 2));

        Assert.NotEqual(keyA.Structure, keyB.Structure);
    }

    [Fact]
    public void AuditV4_05_RoleInduction_LongChainMarksUnsupported_AndK3TypedAtomsSupported()
    {
        // (a) 22-hop FIFO chain exceeds MaxGoalTicks -> Unsupported = true (NOT silent negative!)
        var sb = new System.Text.StringBuilder("V 4\nT 24\nM\n");
        for (var i = 0; i < 23; i++) sb.Append("C 4 F []\n");
        for (var i = 0; i < 22; i++) sb.Append($"P {i}-{i + 1} 1\n");
        sb.Append("O c0 c22\n");
        var chain = VesselParser.Parse(sb.ToString()).Machines[0];
        var res = VesselRoleInduction.ExtractDisciplineAtomsWithStatus(chain, [0, 1], ticks: 24);
        Assert.True(res.Unsupported);

        // (b) K=3 body extracts ReachKindAtom for kind 2!
        var k3 = VesselParser.Parse("V 4\nT 2\nM #3\nC 4 0,0,0\nC 4 0,0,0\nP 0-1 1 #2\nO c0 c1\n").Machines[0];
        var atoms = VesselRoleInduction.ExtractTypedAtoms(k3, [0, 1]);
        Assert.Contains(new ReachKindAtom(0, 1, 2), atoms);
        Assert.DoesNotContain(new ReachKindAtom(0, 1, 0), atoms);
    }

    [Fact]
    public void AuditV4_06_DualCheck_NonInvolutiveK3KindMapInversion_AndIdentityClauses()
    {
        // Non-involutive K=3 cyclic bijection [1,2,0] (inverse [2,0,1]) with DriverPublishes = true on one view!
        var mA = VesselParser.Parse("V 4\nT 2\nM #3\nC 4 1,0,0\nO c0\n").Machines[0];
        var mB = VesselParser.Parse("V 4\nT 2\nM #3\nC ?\nC 4 0,0,0\nP 0-1 1 #2\n").Machines[0];

        // View A: body = mA, driver = mB (DriverPublishes = false, driver-to-body map = [1,2,0]: driver kind 2 -> body kind 0!)
        var sliceA = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out, KindMap: [1, 2, 0])],
            [mB.Clone()],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
                [new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), Kind: 2), new VesselTickWindow(2, 2), Min: 1)])]));

        // View B: body = mB, driver = mA (DriverPublishes = true, driver-to-body map = [2,0,1]: body-to-driver inverse is [1,2,0]!)
        var sliceB = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In, KindMap: [2, 0, 1])],
            [mA.Clone()],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: true)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [],
                [new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0), new VesselTickWindow(2, 2), Max: 0)])]));

        var report = VesselDualCheck.CheckHarnessDual(
            [mA], new VesselNoun(VesselNounRef.Single(0)), sliceA, new VesselFacetBinding(VesselNounRef.Single(0), [0]),
            [new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0), new VesselTickWindow(2, 2), Max: 0)],
            [mB], new VesselNoun(VesselNounRef.Single(0)), sliceB, new VesselFacetBinding(VesselNounRef.Single(0), [0]),
            [new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), Kind: 2), new VesselTickWindow(2, 2), Min: 1)],
            mapAToB: [1, 0]);

        Assert.True(report.Dual);
        Assert.True(report.CanonicalRevisionEqual);
        Assert.True(report.DrivenTransfersEqual);
    }
}
