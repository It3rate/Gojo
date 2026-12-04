using System.Text.Json;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

public sealed class VesselM1RepairTests
{
    private static readonly string RepoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

    private static Dictionary<string, string> LoadM1Fixtures()
    {
        var path = Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "m1_fixtures.md");
        return VesselParser.ExtractBlocks(File.ReadAllText(path)).ToDictionary(b => b.Name, b => b.Body);
    }

    private sealed class LensStrippedBindingSource(IVesselBindingSource inner) : IVesselBindingSource
    {
        public IEnumerable<VesselSkeletonBinding> Candidates(
            VesselAnchor anchor,
            IReadOnlyList<VesselMachine> postZeroMachines,
            VesselPathCertificate currentCert,
            VesselPhysicalGoal goal,
            VesselRegime regime,
            IReadOnlySet<int>? allowedActors)
        {
            foreach (var b in inner.Candidates(anchor, postZeroMachines, currentCert, goal, regime, allowedActors))
                yield return b with { Lens = "" };
        }
    }

    [Fact]
    public void TargetA_LendingToGiving_And_GivingToLending_DiscoverOneEditTransforms_AndEquivalence()
    {
        var fx = LoadM1Fixtures();
        var b06 = VesselParser.Parse(fx["B06"]);
        var b07 = VesselParser.Parse(fx["B07"]);
        var c06 = VesselParser.Parse(fx["C06"]);
        var c07 = VesselParser.Parse(fx["C07"]);

        // 1. B06 (Lending) -> Giving: discovers 1-edit cut M1.P2
        var b06ToGiving = VesselGoalTemplates.PermanentCustody(14, supplierMachine: 0, recipientMachine: 1, recipientCell: 1, holdFrom: 10);
        var resB06 = VesselPlanner.Plan(b06.Machines, b06ToGiving, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, resB06.Outcome);
        Assert.Contains(resB06.MinimalClass, c => c.Path.EditCount == 1 && c.Path.Steps[0] == new VesselTimedEdit(1, 0, "cut 2"));

        // M2 Provenance bridge: single-machine @0 edit projects cleanly onto VesselDerivation and reproduces edited M1!
        var winB06 = resB06.MinimalClass.First(c => c.Path.Steps[0] == new VesselTimedEdit(1, 0, "cut 2"));
        var deriv = VesselSkeletons.ToDerivation(winB06.Path, machine: 1);
        Assert.NotNull(deriv);
        Assert.Equal(["cut 2"], deriv.Steps);

        // Behavioral equivalence check via Core VesselCandidates.EvaluateCandidates: {edited B06, B07} on shared custody projection
        var editedB06 = b06.Machines.Select(m => m.Clone()).ToList();
        Assert.True(VesselEdits.TryApply(editedB06[1], "cut 2", out _));
        var sharedProj = new VesselProjection([
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)),
            new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1))
        ]);
        var candA = new VesselCandidate("edited-lending", new VesselProgram(14, editedB06), sharedProj);
        var candB = new VesselCandidate("giving", b07, sharedProj);
        var eval = VesselCandidates.EvaluateCandidates(
            [candA, candB],
            [
                new VesselRoleProbe("baseline", "", [[], []]),
                new VesselRoleProbe("empty-lender", "", [[new VesselTimedEdit(0, 0, "fill 0 0")], [new VesselTimedEdit(0, 0, "fill 0 0")]])
            ],
            14);
        Assert.All(eval.Rows, r => Assert.Equal(VesselCandidateOutcomeKind.Ran, r.Outcome));
        // Untimed behavior matches (B07 has 2-tick start delay vs B06's immediate pull, so untimed step trajectories are identical!)
        Assert.Null(eval.Untimed[0]);
        Assert.Null(eval.Untimed[1]);

        // 2. C06 (Lending with return drop-box) -> Giving: discovers 1-edit cut M1.P2
        var c06ToGiving = VesselGoalTemplates.PermanentCustody(8, supplierMachine: 0, recipientMachine: 1, recipientCell: 1, holdFrom: 6);
        var resC06 = VesselPlanner.Plan(c06.Machines, c06ToGiving, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, resC06.Outcome);
        Assert.Contains(resC06.MinimalClass, c => c.Path.EditCount == 1 && c.Path.Steps[0] == new VesselTimedEdit(1, 0, "cut 2"));

        // 3. B07 (Giving with shared clock substrate) -> Lending: discovers 1-edit gated return pipe add 1-0 1 ?L1:+
        var b07ToLending = VesselGoalTemplates.TemporaryCustodyWithReturn(14, supplierMachine: 0, supplierCell: 0, recipientMachine: 1, recipientCell: 1, acquireBy: 8, returnedFrom: 12);
        var resB07 = VesselPlanner.Plan(b07.Machines, b07ToLending, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, resB07.Outcome);
        Assert.Contains(resB07.MinimalClass, c => c.Path.EditCount == 1 && c.Path.Steps[0].MachineIndex == 1 && c.Path.Steps[0].Edit.StartsWith("add 1-0 1 ?L1:", StringComparison.Ordinal));

        // 4. Honest asymmetry on natural clockless C07 -> Lending (1-edit cap cannot fabricate a clock!)
        var c07ToLending = VesselGoalTemplates.TemporaryCustodyWithReturn(8, supplierMachine: 0, supplierCell: 0, recipientMachine: 1, recipientCell: 1, acquireBy: 4, returnedFrom: 6);
        var resC07 = VesselPlanner.Plan(c07.Machines, c07ToLending, VesselRegime.Repair,
            new VesselPlanBudget(MaxSteps: 1, MaxEditCost: 1, MaxSubgoalDepth: 0, MaxForks: 32, MaxExecutedTicks: 512));
        Assert.Equal(VesselPlanOutcome.Unresolved, resC07.Outcome);
    }

    [Fact]
    public void TargetB_C03_DiscoversTryEditSafeEscrowRepair_WithPassiveAuditorSurviving_AndControls()
    {
        var fx = LoadM1Fixtures();
        var c03 = VesselParser.Parse(fx["C03"]);
        var zero = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

        var c03Asm = new VesselAssembly(
            [.. c03.Machines.Select(m => m.Clone())],
            new VesselAssemblyWitness(
                [new VesselPartRange(0, 1), new VesselPartRange(1, 1), new VesselPartRange(2, 1)],
                [VesselAssemblyWitness.Leaf, VesselAssemblyWitness.Leaf, VesselAssemblyWitness.Leaf],
                null));

        // Reusable Delivery template (Cell: null — never names nonexistent c2!)
        // PLUS C03's no-shipment escrow counterfactual (if seller has no stock M1 fill 1 0, seller must NOT get paid!)
        // which rules out the 2-edit "Unconditional Prepayment" shortcut (ungate P1)!
        var baseDelivery = VesselGoalTemplates.Delivery(
            ticks: 8,
            recipientMachine: 0,
            recipientCell: null,
            supplierMachine: 1,
            pipeOwners: [1],
            extraClauses: [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(2, 8), Max: 0),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 2)), new VesselTickWindow(6, 8), Min: 1),
                new VesselWordClause(new VesselLaneRef(2, new VesselRef(VesselRefKind.Goal, 0)), new VesselTickWindow(6, 8), zero),
                new VesselPassivityGoalClause([2])
            ]);
        var noShipmentCase = new VesselGoalCase(
            [new VesselTimedEdit(1, 0, "fill 1 0")],
            [],
            [new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 2)), new VesselTickWindow(0, 8), Max: 0)]);
        var goal = new VesselPhysicalGoal(8, [baseDelivery.Cases[0], noShipmentCase]);

        var res = VesselPlanner.Plan(c03Asm.Machines, goal, VesselRegime.Repair, assembly: c03Asm);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.NotEmpty(res.MinimalClass);
        var summary = string.Join(" || ", res.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)));
        // Must contain a genuine TryEdit-safe cross-machine escrow route (append-only watch preserving M0.L0 at lane 1 + formal proxy plug!)
        Assert.True(
            res.MinimalClass.Any(c =>
                c.Path.Steps.Any(s => s.MachineIndex == 0 && s.Edit.StartsWith("watch c1 L0 ", StringComparison.Ordinal))
                && c.Path.Steps.Any(s => s.MachineIndex == 1 && s.Edit.StartsWith("plug c4 0.2", StringComparison.Ordinal))),
            $"MinimalClass ({res.MinimalClass.Count}): {summary}");
        Assert.All(res.MinimalClass, c => Assert.True(c.CallerUntouched));

        // Positive control: C07 already satisfies Delivery(recipient=1, supplier=0) -> AlreadyReached in 0 edits!
        var c07 = VesselParser.Parse(fx["C07"]);
        var already = VesselPlanner.Plan(c07.Machines, VesselGoalTemplates.Delivery(8, recipientMachine: 1, recipientCell: null, supplierMachine: 0), VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, already.Outcome);
        Assert.Equal(VesselPlanCause.AlreadyReached, already.Cause);

        // Impossible control: Delivery in Live regime when no cross-machine pipe exists -> Unresolved!
        var imp = VesselPlanner.Plan(c03Asm.Machines, goal, VesselRegime.Live, assembly: c03Asm);
        Assert.Equal(VesselPlanOutcome.Unresolved, imp.Outcome);
    }

    [Fact]
    public void TargetB_C08_DiscoversIntruderGatedAlertViaSensitivityDiff_AndRejectsStaticWall()
    {
        var fx = LoadM1Fixtures();
        var c08 = VesselParser.Parse(fx["C08"]);

        var goal = VesselGoalTemplates.CausalTrigger(
            ticks: 6,
            causeMachine: 0,
            causePipe: 0,
            causeOdometer: new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0)),
            effectLane: new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0)),
            delayedRecruitTick: 3,
            extraBaselineClauses: [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(0, 6), Max: 2),
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(0, 6), Min: 1)
            ]);

        var res = VesselPlanner.Plan(c08.Machines, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.NotEmpty(res.MinimalClass);
        Assert.All(res.MinimalClass, c => Assert.Equal(2, c.Path.EditCount));
        Assert.Contains(res.MinimalClass, c =>
            c.Path.Steps.Contains(new VesselTimedEdit(1, 0, "socket 0.1"))
            && c.Path.Steps.Contains(new VesselTimedEdit(1, 0, "gate 0 K0:+")));
        Assert.All(res.MinimalClass, c => Assert.True(c.CallerUntouched));

        // Positive control: applying the repair produces AlreadyReached in 1 fork!
        var repairedC08 = c08.Machines.Select(m => m.Clone()).ToList();
        Assert.True(VesselEdits.TryApply(repairedC08[1], "socket 0.1", out _));
        Assert.True(VesselEdits.TryApply(repairedC08[1], "gate 0 K0:+", out _));
        var already = VesselPlanner.Plan(repairedC08, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, already.Outcome);
        Assert.Equal(VesselPlanCause.AlreadyReached, already.Cause);

        // Static wall C09 fails CausalTrigger (zero passage ever occurs!)
        var c09 = VesselParser.Parse(fx["C09"]);
        var c09Goal = new VesselPhysicalGoal(6, [
            new VesselGoalCase([], [], [
                new VesselWordClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0)), new VesselTickWindow(1, 6), VesselWords.Bit(VesselWords.After), Quantifier: VesselWindowQuantifier.Exists)
            ])
        ]);
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(c09.Machines, VesselPath.Empty, c09Goal).Verdict);

        // Cross-orientation invariance: M0 (M = 1) <-> M1 (M - = 0) forces orientation transport of M0.L0 (+) to M1 K0:-!
        var flippedC08 = c08.Machines.Select(m => m.Clone()).ToList();
        flippedC08[1].Orient = 0;
        var flippedRes = VesselPlanner.Plan(flippedC08, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, flippedRes.Outcome);
        Assert.Contains(flippedRes.MinimalClass, c =>
            c.Path.EditCount == 2
            && c.Path.Steps.Contains(new VesselTimedEdit(1, 0, "socket 0.1"))
            && c.Path.Steps.Contains(new VesselTimedEdit(1, 0, "gate 0 K0:-")));

        // Decoy test: add an unrelated un-triggered landmark on M0 -> planner still finds the exact same 2-edit repair!
        var decoyC08 = c08.Machines.Select(m => m.Clone()).ToList();
        Assert.True(VesselEdits.TryApply(decoyC08[0], "landmark n1 9", out _));
        Assert.True(VesselEdits.TryApply(decoyC08[0], "watch c1 L0 L1 L2", out _));
        var decoyRes = VesselPlanner.Plan(decoyC08, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, decoyRes.Outcome);
        Assert.Contains(decoyRes.MinimalClass, c =>
            c.Path.EditCount == 2
            && c.Path.Steps.Contains(new VesselTimedEdit(1, 0, "socket 0.1"))
            && c.Path.Steps.Contains(new VesselTimedEdit(1, 0, "gate 0 K0:+")));
    }

    [Fact]
    public void TargetB_B07_DiscoversTryEditSafeAdditiveActiveGiverRepair_AndBothFormulationsAgree()
    {
        var fx = LoadM1Fixtures();
        var b07 = VesselParser.Parse(fx["B07"]);

        var goal = VesselGoalTemplates.GiverOriginatedTransfer(
            ticks: 14,
            giverMachine: 0,
            giverStockCell: 0,
            giverInitialStock: 3,
            recipientMachine: 1,
            recipientCell: 1,
            holdFrom: 10,
            includeInertCheck: true);

        var res = VesselPlanner.Plan(b07.Machines, goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.NotEmpty(res.MinimalClass);
        // Planner discovers a strictly cheaper (4-edit!) TryEdit-safe active-giver push directly into M1's exported c1:
        // M1: cut 0; M0: cell ?; add 0-1 1; plug c1 1.0!
        Assert.All(res.MinimalClass, c => Assert.Equal(4, c.Path.EditCount));
        Assert.Contains(res.MinimalClass, c =>
            c.Path.Steps.Any(s => s.MachineIndex == 0 && s.Edit == "add 0-1 1")
            && c.Path.Steps.Any(s => s.MachineIndex == 0 && s.Edit == "plug c1 1.0")
            && c.Path.Steps.Any(s => s.MachineIndex == 1 && s.Edit == "cut 0"));
        Assert.All(res.MinimalClass, c => Assert.True(c.CallerUntouched));

        // Agency-only formulation also certifies every member of MinimalClass!
        var agencyOnly = VesselGoalTemplates.GiverOriginatedTransfer(
            14, giverMachine: 0, giverStockCell: 0, giverInitialStock: 3,
            recipientMachine: 1, recipientCell: 1, holdFrom: 10, includeInertCheck: false);
        foreach (var cert in res.MinimalClass)
        {
            Assert.Equal(VesselGoalVerdict.Reached, VesselCertify.Path(b07.Machines, cert.Path, agencyOnly).Verdict);
        }

        // Positive control: C07 (where giver M0 already pushes c0->c1 and M1 takes c1) is AlreadyReached!
        var c07 = VesselParser.Parse(fx["C07"]);
        var c07Goal = VesselGoalTemplates.GiverOriginatedTransfer(
            8, giverMachine: 0, giverStockCell: 0, giverInitialStock: 1,
            recipientMachine: 1, recipientCell: 1, holdFrom: 4, includeInertCheck: true);
        var c07Already = VesselPlanner.Plan(c07.Machines, c07Goal, VesselRegime.Repair);
        Assert.Equal(VesselPlanOutcome.Certified, c07Already.Outcome);
        Assert.Equal(VesselPlanCause.AlreadyReached, c07Already.Cause);
    }

    [Fact]
    public void TargetD_RelabelInvariance_LensStrippingInvariance_AndStaticHygieneGates()
    {
        var fx = LoadM1Fixtures();
        var plus = VesselWords.Bit(VesselWords.After);

        // 1. Lens-stripping invariance on Target B (C08) and Target C (m1-c-exterior)
        var c08 = VesselParser.Parse(fx["C08"]);
        var c08Goal = VesselGoalTemplates.CausalTrigger(
            6, 0, 0,
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0)),
            new VesselLaneRef(1, new VesselRef(VesselRefKind.Landmark, 0)),
            3,
            [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(0, 6), Max: 2),
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(0, 6), Min: 1)
            ]);
        var normal = VesselPlanner.Plan(c08.Machines, c08Goal, VesselRegime.Repair);
        var stripped = VesselPlanner.Plan(c08.Machines, c08Goal, VesselRegime.Repair,
            bindingSource: new LensStrippedBindingSource(new VesselStaticBindingSource()));
        Assert.Equal(
            normal.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)).ToHashSet(),
            stripped.MinimalClass.Select(c => VesselPlanner.CanonicalPathKey(c.Path)).ToHashSet());

        // 2. Relabel invariance on Target C (m1-c-spare with M1 cells 0 and 1 swapped!)
        const string spareSwapped = """
            V 3
            T 8
            M
            C 2 1
            C 1.0
            P~ 0-1 1
            L t0 0
            O L0
            M
            C 1 0
            C 1 1
            P~ 1-0 1
            O c1
            """;
        var origSpare = VesselParser.Parse(fx["m1-c-spare"]);
        var swapSpare = VesselParser.Parse(spareSwapped);
        var origGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);
        var swapGoal = new VesselPhysicalGoal(8, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 1, plus, CounterpartOwners: [0], PipeOwners: [0], new VesselTickWindow(1, 8), MinAccepted: 1),
                new VesselCountClause(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)), new VesselTickWindow(3, 8), Min: 1)
            ])
        ]);
        var rOrig = VesselPlanner.Plan(origSpare.Machines, origGoal, VesselRegime.Live);
        var rSwap = VesselPlanner.Plan(swapSpare.Machines, swapGoal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, rOrig.Outcome);
        Assert.Equal(VesselPlanOutcome.Certified, rSwap.Outcome);
        Assert.Equal(rOrig.MinimalClass.Count, rSwap.MinimalClass.Count);
        Assert.Equal(rOrig.MinimalClass[0].Path.EditCount, rSwap.MinimalClass[0].Path.EditCount);

        // 3. Static hygiene grep gate across ALL new M1 files in Plan/ and Core/
        var planDir = Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "Plan");
        var planFiles = Directory.GetFiles(planDir, "*.cs");
        Assert.Equal(6, planFiles.Length);
        foreach (var file in planFiles)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("double", text);
            Assert.DoesNotContain("float", text);
            Assert.DoesNotContain("decimal", text);
            Assert.DoesNotContain("Math.", text);
            // Zero refusal-string parsing & zero hardcoded bench IDs in Plan/
            Assert.DoesNotContain("B07", text);
            Assert.DoesNotContain("C03", text);
            Assert.DoesNotContain("C08", text);
            Assert.DoesNotContain("WorldRefusals[", text);
            Assert.DoesNotContain(".StartsWith(\"M", text);
        }
    }

    [Fact]
    public void Sealed36ItemBlindBenchCorpus_72Probes_ReplayWithZeroMutation()
    {
        const string archiveDir = "/home/robin/.gemini/antigravity-cli/brain/ba89b3dd-5f44-4fbe-9b65-5aff035b23bb/scratch";
        if (!Directory.Exists(archiveDir))
            return; // Pending if external archive is absent in another environment

        var pairs = new[]
        {
            ("bench_raw_codex.md", "bench_key_codex.json"),
            ("bench_raw_claude.md", "bench_key_claude.json"),
            ("bench_raw_agy.md", "bench_key_agy.json")
        };

        var itemsChecked = 0;
        var probesChecked = 0;

        foreach (var (rawName, keyName) in pairs)
        {
            var rawMd = File.ReadAllText(Path.Combine(archiveDir, rawName));
            var blocks = VesselParser.ExtractBlocks(rawMd).ToDictionary(b => b.Name, b => b.Body);
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(archiveDir, keyName)));

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var slot = item.GetProperty("slot").GetString()!;
                var prog = VesselParser.Parse(blocks[slot]);
                var before = VesselText.Write(prog.Machines, prog.Ticks);

                var baseRun = VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, [], check: true);
                Assert.True(baseRun.Ok, $"Base replay failed on {slot}");
                Assert.Equal(before, VesselText.Write(prog.Machines, prog.Ticks));

                var pressure = VesselPressureRead.Record(prog.Machines, prog.Ticks);
                Assert.Equal(VesselTraceRefusalKind.None, pressure.Refusal);
                Assert.Equal(before, VesselText.Write(prog.Machines, prog.Ticks));

                foreach (var probe in item.GetProperty("probes").EnumerateArray())
                {
                    var edits = new List<VesselTimedEdit>();
                    foreach (var ed in probe.GetProperty("edits").EnumerateArray())
                    {
                        edits.Add(new VesselTimedEdit(
                            ed.GetProperty("machineIndex").GetInt32(),
                            ed.GetProperty("atTick").GetInt32(),
                            ed.GetProperty("edit").GetString()!));
                    }
                    var probeRun = VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, edits, check: false);
                    Assert.True(probeRun.Ok, $"Probe replay failed on {slot}");
                    Assert.Equal(before, VesselText.Write(prog.Machines, prog.Ticks));
                    probesChecked++;
                }
                itemsChecked++;
            }
        }

        Assert.Equal(36, itemsChecked);
        Assert.Equal(72, probesChecked);
    }
}
