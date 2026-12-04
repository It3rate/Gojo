using System.Reflection;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

public sealed class VesselM1GoalTests
{
    private static readonly string RepoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

    private static Dictionary<string, string> LoadM1Fixtures()
    {
        var path = Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "m1_fixtures.md");
        return VesselParser.ExtractBlocks(File.ReadAllText(path)).ToDictionary(b => b.Name, b => b.Body);
    }

    [Fact]
    public void Oracle_TargetA_B06B07_And_C06C07_CertifyCleanly()
    {
        var fx = LoadM1Fixtures();
        var b06 = VesselParser.Parse(fx["B06"]);
        var b07 = VesselParser.Parse(fx["B07"]);
        var c06 = VesselParser.Parse(fx["C06"]);
        var plus = VesselWords.Bit(VesselWords.After);

        var givingGoal = new VesselPhysicalGoal(14, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(10, 14), Min: 1),
                new VesselFlowTerm(1, 1, plus, CounterpartOwners: [0], PipeOwners: [], new VesselTickWindow(1, 14), MinAccepted: 1)
            ])
        ]);

        // Unedited B06 fails Giving; 1-edit cut M1.P2 certifies Reached
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(b06.Machines, VesselPath.Empty, givingGoal).Verdict);
        var cutB06 = VesselCertify.Path(b06.Machines, new VesselPath([new VesselTimedEdit(1, 0, "cut 2")], 1), givingGoal);
        Assert.Equal(VesselGoalVerdict.Reached, cutB06.Verdict);
        Assert.True(cutB06.CallerUntouched);

        // Fiat cheat on B06 (fill 1 1 @0) is refused!
        var fiatB06 = VesselCertify.Path(b06.Machines, new VesselPath([new VesselTimedEdit(1, 0, "fill 1 1")], 1), givingGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, fiatB06.Verdict);
        Assert.Equal(0, fiatB06.RefusedStep);

        // C06 -> Giving (1-edit cut M1.P2 @0)
        var c06GivingGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(6, 8), Min: 1),
                new VesselFlowTerm(1, 1, plus, CounterpartOwners: [0], PipeOwners: [], new VesselTickWindow(1, 8), MinAccepted: 1)
            ])
        ]);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(c06.Machines, VesselPath.Empty, c06GivingGoal).Verdict);
        Assert.Equal(VesselGoalVerdict.Reached, VesselCertify.Path(c06.Machines, new VesselPath([new VesselTimedEdit(1, 0, "cut 2")], 1), c06GivingGoal).Verdict);

        // B07 -> Lending (1-pipe add return pipe on shared clock substrate)
        var lendingGoal = new VesselPhysicalGoal(14, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(1, 8), Min: 1, Quantifier: VesselWindowQuantifier.Exists),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(12, 14), Max: 0),
                new VesselFlowTerm(0, 0, plus, CounterpartOwners: [1], PipeOwners: [], new VesselTickWindow(1, 14), MinAccepted: 1)
            ])
        ]);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(b07.Machines, VesselPath.Empty, lendingGoal).Verdict);
        var addB07 = VesselCertify.Path(b07.Machines, new VesselPath([new VesselTimedEdit(1, 0, "add 1-0 1 ?L1:+")], 1), lendingGoal);
        Assert.Equal(VesselGoalVerdict.Reached, addB07.Verdict);
        Assert.True(addB07.CallerUntouched);
    }

    [Fact]
    public void Oracle_TargetB_C03_UsesCellNull_DefectiveIsNotReached_AndAuditorStaysPassive()
    {
        var fx = LoadM1Fixtures();
        var c03 = VesselParser.Parse(fx["C03"]);
        var plus = VesselWords.Bit(VesselWords.After);
        var zero = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

        // Cell = null: M0 receives >=1 from M1 into ANY M0-owned cell (never smuggles nonexistent c2!)
        // + auditor M2 stays Conforming (G0=0) + M2 remains Passive!
        var c03Asm = new VesselAssembly(
            [.. c03.Machines.Select(m => m.Clone())],
            new VesselAssemblyWitness(
                [new VesselPartRange(0, 1), new VesselPartRange(1, 1), new VesselPartRange(2, 1)],
                [VesselAssemblyWitness.Leaf, VesselAssemblyWitness.Leaf, VesselAssemblyWitness.Leaf],
                null));
        var escrowGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, null, plus, CounterpartOwners: [1], PipeOwners: [1], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 2)), new VesselTickWindow(6, 8), Min: 1),
                new VesselWordClause(new VesselLaneRef(2, new VesselRef(VesselRefKind.Goal, 0)), new VesselTickWindow(6, 8), zero),
                new VesselPassivityGoalClause([2])
            ])
        ]);

        // Defective C03 returns clean NotReached (NOT AbsentRole!)
        var baseCert = VesselCertify.Path(c03Asm.Machines, VesselPath.Empty, escrowGoal, c03Asm);
        Assert.Equal(VesselGoalVerdict.NotReached, baseCert.Verdict);

        // Cheat: buyer creates c2 and pays itself -> fails CounterpartOwners=[1] & PipeOwners=[1]
        var cheat = new VesselPath([
            new VesselTimedEdit(0, 0, "cell 1 0"),
            new VesselTimedEdit(0, 0, "add 1-2 1")
        ], 2);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(c03Asm.Machines, cheat, escrowGoal, c03Asm).Verdict);

        // TryEdit-safe additive repair: append-only watch, formal proxy -> retarget -> plug
        var repair = new VesselPath([
            new VesselTimedEdit(0, 0, "cell 1 0"),
            new VesselTimedEdit(0, 0, "watch c1 L0 c2"),
            new VesselTimedEdit(1, 0, "cell ?"),
            new VesselTimedEdit(1, 0, "retarget 0 1-4"),
            new VesselTimedEdit(1, 0, "plug c4 0.2")
        ], 3);
        var repairCert = VesselCertify.Path(c03Asm.Machines, repair, escrowGoal, c03Asm);
        Assert.Equal(VesselGoalVerdict.Reached, repairCert.Verdict);
        Assert.True(repairCert.CallerUntouched);
    }

    [Fact]
    public void Oracle_TargetB_B07_DualAgencyAndInertFormulationsAgree_AndRejectCheats()
    {
        var fx = LoadM1Fixtures();
        var b07 = VesselParser.Parse(fx["B07"]);
        var plus = VesselWords.Bit(VesselWords.After);
        var minus = VesselWords.Bit(VesselWords.Before);

        var agencyGoal = new VesselPhysicalGoal(14, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(10, 14), Min: 1),
                new VesselFlowTerm(1, 1, plus, CounterpartOwners: [0], PipeOwners: [], new VesselTickWindow(1, 14), MinAccepted: 1),
                new VesselFlowTerm(0, 0, minus, CounterpartOwners: [], PipeOwners: [0], new VesselTickWindow(1, 14), MinAccepted: 1),
                new VesselFlowTerm(0, 0, minus, CounterpartOwners: [], PipeOwners: [1], new VesselTickWindow(1, 14), MinAccepted: 0, MaxAccepted: 0)
            ])
        ]);

        // Tightened inert goal: baseline delivers + M1 never pulls directly from M0.c0; when M1 is inert, M0 still pushes out of c0!
        var inertGoal = new VesselPhysicalGoal(14, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(10, 14), Min: 1),
                new VesselFlowTerm(1, 1, plus, CounterpartOwners: [0], PipeOwners: [], new VesselTickWindow(1, 14), MinAccepted: 1),
                new VesselFlowTerm(0, 0, minus, CounterpartOwners: [], PipeOwners: [1], new VesselTickWindow(1, 14), MinAccepted: 0, MaxAccepted: 0)
            ]),
            new VesselGoalCase([], InertMachines: [1], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(1, 14), Max: 2, Quantifier: VesselWindowQuantifier.Exists)
            ])
        ]);

        // Defective B07 fails both
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(b07.Machines, VesselPath.Empty, agencyGoal).Verdict);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(b07.Machines, VesselPath.Empty, inertGoal).Verdict);

        // One-shot dump-to-dead-end cheat (M0: cell 1 0; add 0-1 1) fails BOTH formulations because M1 still pulls M0.c0!
        var dumpCheat = new VesselPath([
            new VesselTimedEdit(0, 0, "cell 1 0"),
            new VesselTimedEdit(0, 0, "add 0-1 1")
        ], 1);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(b07.Machines, dumpCheat, agencyGoal).Verdict);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(b07.Machines, dumpCheat, inertGoal).Verdict);

        // TryEdit-safe additive repair passes BOTH
        var additiveRepair = new VesselPath([
            new VesselTimedEdit(0, 0, "cell 1 0"),
            new VesselTimedEdit(0, 0, "add 0-1 1"),
            new VesselTimedEdit(0, 0, "watch c0 c1"),
            new VesselTimedEdit(1, 0, "cell ?"),
            new VesselTimedEdit(1, 0, "retarget 0 4-1"),
            new VesselTimedEdit(1, 0, "plug c4 0.1")
        ], 3);
        var certA = VesselCertify.Path(b07.Machines, additiveRepair, agencyGoal);
        var certB = VesselCertify.Path(b07.Machines, additiveRepair, inertGoal);
        Assert.Equal(VesselGoalVerdict.Reached, certA.Verdict);
        Assert.Equal(VesselGoalVerdict.Reached, certB.Verdict);
        Assert.True(certA.CallerUntouched);
        Assert.True(certB.CallerUntouched);
    }

    [Fact]
    public void Oracle_TargetB_C08_WithheldAndDelayedCounterfactuals_CertifyAndRejectCheats()
    {
        var fx = LoadM1Fixtures();
        var c08 = VesselParser.Parse(fx["C08"]);
        var plus = VesselWords.Bit(VesselWords.After);
        var zero = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

        // Case 0: baseline crossing triggers alert and gates off 3rd intruder
        // Case 1: withheld crossing (cut 0 @0) -> alert never latches
        // Case 2: delayed crossing (cut 0 @0, recruit 0 @3) -> alert stays 0 through t3, latches by t6!
        var guardGoal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(1, 6), plus, Quantifier: VesselWindowQuantifier.Exists),
                new VesselWordClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(1, 6), plus, Quantifier: VesselWindowQuantifier.Exists),
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(0, 6), Max: 2),
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(0, 6), Min: 1)
            ]),
            new VesselGoalCase([new VesselTimedEdit(0, 0, "cut 0")], [], [
                new VesselWordClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(0, 6), zero)
            ]),
            new VesselGoalCase([new VesselTimedEdit(0, 0, "cut 0"), new VesselTimedEdit(0, 3, "recruit 0")], [], [
                new VesselWordClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(0, 3), zero),
                new VesselWordClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(4, 6), plus, Quantifier: VesselWindowQuantifier.Exists)
            ])
        ]);

        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(c08.Machines, VesselPath.Empty, guardGoal).Verdict);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(c08.Machines, new VesselPath([new VesselTimedEdit(1, 0, "cut 0")], 1), guardGoal).Verdict);

        // Probe-undo cheat (path recruits M0.P0 @1 to undo Case 1's probe cut 0) is REFUSED!
        var undoCheat = new VesselPath([new VesselTimedEdit(0, 1, "recruit 0")], 1);
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(c08.Machines, undoCheat, guardGoal).Verdict);

        // Hand-bound 2-edit repair satisfies ALL 3 cases (baseline, withheld, delayed)!
        var repair = new VesselPath([
            new VesselTimedEdit(1, 0, "socket 0.1"),
            new VesselTimedEdit(1, 0, "gate 0 K0:+")
        ], 2);
        var cert = VesselCertify.Path(c08.Machines, repair, guardGoal);
        Assert.Equal(VesselGoalVerdict.Reached, cert.Verdict);
        Assert.True(cert.CallerUntouched);
    }

    [Fact]
    public void Oracle_TargetC_FiatRejection_TimedTryEditGuard_StraddlingWordHonesty_AndReflectionGate()
    {
        var fx = LoadM1Fixtures();
        var cExt = VesselParser.Parse(fx["m1-c-exterior"]);
        var plus = VesselWords.Bit(VesselWords.After);

        var deliverAndHold = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);

        // Fiat cheats (fill 0 0, cap 0 2, cell 1 1) are all REFUSED by VesselCertify!
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(cExt.Machines, new VesselPath([new VesselTimedEdit(1, 0, "fill 0 0"), new VesselTimedEdit(0, 1, "recruit 0")], 2), deliverAndHold).Verdict);
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(cExt.Machines, new VesselPath([new VesselTimedEdit(1, 0, "cap 0 2"), new VesselTimedEdit(0, 1, "recruit 0")], 2), deliverAndHold).Verdict);
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(cExt.Machines, new VesselPath([new VesselTimedEdit(1, 0, "cell 1 1")], 1), deliverAndHold).Verdict);

        // Timed TryEdit bypass (altering M1's seamed port lane 0 at @1) is REFUSED!
        var timedBypass = new VesselPath([new VesselTimedEdit(1, 1, "watch c1")], 1);
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(cExt.Machines, timedBypass, deliverAndHold).Verdict);

        // Real 3-step Clear -> Deliver -> Cut oracle certifies Reached!
        var fullClearDeliver = new VesselPath([
            new VesselTimedEdit(1, 1, "recruit 0"),
            new VesselTimedEdit(0, 1, "recruit 0"),
            new VesselTimedEdit(1, 2, "cut 0")
        ], 3);
        var certOk = VesselCertify.Path(cExt.Machines, fullClearDeliver, deliverAndHold);
        Assert.Equal(VesselGoalVerdict.Reached, certOk.Verdict);
        Assert.True(certOk.CallerUntouched);

        // Invalid Focus lane never certifies Reached
        var badFocusGoal = new VesselPhysicalGoal(8, deliverAndHold.Cases,
            new VesselProjection([new VesselLaneRef(9, new VesselRef(VesselRefKind.Cell, 0))]));
        Assert.Equal(VesselGoalVerdict.Unresolved, VesselCertify.Path(cExt.Machines, fullClearDeliver, badFocusGoal).Verdict);

        // Straddling word support ({-0,+0} vs WantMask={+0} under Certain=true) is Unobserved, NOT Unmet!
        const string zeroMarkSrc = """
            V 3
            T 2
            M
            C 1 0
            L n0 0
            O L0
            """;
        var zm = VesselParser.Parse(zeroMarkSrc);
        var straddleGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(0, 2), VesselWords.Bit(VesselWords.AtFromAfter), Certain: true)
            ])
        ]);
        var straddleCert = VesselCertify.Path(zm.Machines, VesselPath.Empty, straddleGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, straddleCert.Verdict);
        Assert.Equal(VesselTermStatus.Unobserved, straddleCert.Goal.Terms[0].Status);

        // Contested taker -> Unresolved with non-None Refusal
        var contested = VesselParser.Parse(fx["m1-c-contested"]);
        var easyGoal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(1, 6), Min: 1, Quantifier: VesselWindowQuantifier.Exists)
            ])
        ]);
        var certContested = VesselCertify.Path(contested.Machines, VesselPath.Empty, easyGoal);
        Assert.Equal(VesselGoalVerdict.Unresolved, certContested.Verdict);
        Assert.NotEqual(VesselTraceRefusalKind.None, certContested.Refusal);

        // Reflection gate: VesselCertify exposes no method returning multiple paths or certificates
        foreach (var m in typeof(VesselCertify).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            Assert.False(typeof(IEnumerable<VesselPath>).IsAssignableFrom(m.ReturnType));
            Assert.False(typeof(IEnumerable<VesselPathCertificate>).IsAssignableFrom(m.ReturnType));
        }
    }
}
