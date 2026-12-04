using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 2 Suite A: Provenance vs. Live Behavior (A1–A7).
/// Intact hold-template vs. cracked hold-template vs. built drain-template vs. unknown leaky twin.</summary>
public sealed class VesselM2ProvenanceTests
{
    [Fact]
    public void A1_A2_A3_IdenticalLiveLeak_DifferentProvenanceAndNormativeAttribution()
    {
        var (holdTemplate, drainTemplate, intactHold, crackedHold, builtDrain, _) =
            VesselM2Fixtures.CreateSuiteAFixtures();

        // A1: Live bodies of cracked hold-vessel and built drain-vessel are 100% byte-identical and behaviorally identical!
        Assert.Equal(VesselText.WriteMachine(crackedHold), VesselText.WriteMachine(builtDrain));
        var proj = new VesselProjection([
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)),
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0)),
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 1))
        ]);
        var fillProbe = new[] { new VesselTimedEdit(0, 0, "fill 0 4") };
        var tCracked = VesselProject.Record([crackedHold], proj, 5, fillProbe);
        var tDrain = VesselProject.Record([builtDrain], proj, 5, fillProbe);
        for (var t = 0; t <= 5; t++)
        {
            var diff = VesselDiff.Between(tCracked, t, tDrain, t);
            Assert.All(diff.Lanes, l => Assert.Equal(VesselDiffDisposition.Unchanged, l.Disposition));
        }

        // A2: Structural provenance reproduces for intact, cracked (Build ++ Diff), and builtDrain;
        // forged diff and wrong orientation return Differs; illegal edit returns Refused!
        var intactNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(holdTemplate, []));
        var crackedNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(holdTemplate, ["add 0-1 1"]));
        var drainNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(drainTemplate, []));
        var forgedDiffNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(holdTemplate, ["add 0-1 2"]));
        var wrongOrientTemplate = new VesselNounTemplate(
            new VesselDerivation("", holdTemplate.Build.Steps, Orient: 0), holdTemplate.Expectations);
        var wrongOrientNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(wrongOrientTemplate, []));
        var refusedDiffNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(holdTemplate, ["cut 99"]));

        Assert.Equal(VesselProvenanceStatus.Reproduces, VesselProvenanceRead.CheckProvenance([intactHold], intactNoun).Status);
        Assert.Equal(VesselProvenanceStatus.Reproduces, VesselProvenanceRead.CheckProvenance([crackedHold], crackedNoun).Status);
        Assert.Equal(VesselProvenanceStatus.Reproduces, VesselProvenanceRead.CheckProvenance([builtDrain], drainNoun).Status);
        Assert.Equal(VesselProvenanceStatus.Differs, VesselProvenanceRead.CheckProvenance([crackedHold], forgedDiffNoun).Status);
        Assert.Equal(VesselProvenanceStatus.Differs, VesselProvenanceRead.CheckProvenance([intactHold], wrongOrientNoun).Status);
        var refReport = VesselProvenanceRead.CheckProvenance([crackedHold], refusedDiffNoun);
        Assert.Equal(VesselProvenanceStatus.Refused, refReport.Status);
        Assert.Equal(holdTemplate.Build.Steps.Count, refReport.RefusedOrdinal);

        // Multi-machine noun provenance stays explicitly Unknown in M2
        var multiNoun = new VesselNoun(new VesselNounRef(0, 2), new VesselNounOrigin(holdTemplate, []));
        Assert.Equal(VesselProvenanceStatus.Unknown, VesselProvenanceRead.CheckProvenance([intactHold, builtDrain], multiNoun).Status);

        // A3: Normative split + selective diff-step attribution!
        var meter = new VesselReplayMeter(maxRecordings: 100);
        var intactReport = VesselProvenanceRead.Inspect([intactHold], intactNoun, meter: meter);
        var crackedReport = VesselProvenanceRead.Inspect([crackedHold], crackedNoun, meter: meter);
        var drainReport = VesselProvenanceRead.Inspect([builtDrain], drainNoun, meter: meter);

        Assert.False(intactReport.Owed);
        Assert.Equal(VesselExpectationVerdict.Conforming, intactReport.NormativeResults[0].Verdict);

        Assert.True(crackedReport.Owed);
        Assert.Equal(VesselExpectationVerdict.Deviating, crackedReport.NormativeResults[0].Verdict);
        Assert.Equal(VesselExpectationCause.Deviated, crackedReport.NormativeResults[0].Cause);
        Assert.True(crackedReport.SuffixCausesDeviation);
        Assert.Equal([0], crackedReport.BlamedDiffSteps);

        // A5: Colander conforms to its own drain expectation -> Owed == false!
        Assert.False(drainReport.Owed);
        Assert.Equal(VesselExpectationVerdict.Conforming, drainReport.NormativeResults[0].Verdict);
    }

    [Fact]
    public void A4_M1RepairRestoresHoldOnCrackedBody_AndDerivationConcatenationReproduces()
    {
        var (holdTemplate, _, intactHold, crackedHold, _, _) = VesselM2Fixtures.CreateSuiteAFixtures();
        var holdClause = holdTemplate.Expectations[0];

        var repairGoal = new VesselPhysicalGoal(holdClause.Ticks, [
            new VesselGoalCase(holdClause.Probe ?? [], [], [
                new VesselExpectationGoalClause(holdClause.Lanes, holdClause.Contract)
            ])
        ]);

        var meter = new VesselReplayMeter(maxRecordings: 256);
        var plan = VesselPlanner.Plan([crackedHold], repairGoal, VesselRegime.Repair,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 2, MaxForks: 32, MaxRecordings: 256),
            meter: meter);

        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        Assert.False(plan.MinimalityUnproved);
        var winner = Assert.Single(plan.MinimalClass);
        Assert.Equal(1, winner.Path.EditCount);
        Assert.Equal("cut 0", winner.Path.Steps[0].Edit);
        Assert.True(winner.CallerUntouched);

        // Append ToDerivation(winner) onto Build ++ Diff and verify provenance reproduces the repaired body!
        var repairSuffix = VesselSkeletons.ToDerivation(winner.Path, 0);
        Assert.NotNull(repairSuffix);
        var repairedMachine = VesselProvenanceRead.ReplaySingleMachine(
            holdTemplate.Build.Orient,
            [.. holdTemplate.Build.Steps, "add 0-1 1", .. repairSuffix!.Steps])!;

        var repairedNoun = new VesselNoun(
            VesselNounRef.Single(0),
            new VesselNounOrigin(holdTemplate, ["add 0-1 1", .. repairSuffix.Steps]));
        var repReport = VesselProvenanceRead.Inspect([repairedMachine], repairedNoun, meter: meter);
        Assert.Equal(VesselProvenanceStatus.Reproduces, repReport.Provenance.Status);
        Assert.False(repReport.Owed);
        Assert.Equal(VesselExpectationVerdict.Conforming, repReport.NormativeResults[0].Verdict);

        // Repaired body matches intactHold behavior tick-for-tick!
        var proj = new VesselProjection([
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)),
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0))
        ]);
        var tIntact = VesselProject.Record([intactHold], proj, 5, holdClause.Probe);
        var tRepaired = VesselProject.Record([repairedMachine], proj, 5, holdClause.Probe);
        for (var t = 0; t <= 5; t++)
        {
            var diff = VesselDiff.Between(tIntact, t, tRepaired, t);
            Assert.All(diff.Lanes, l => Assert.Equal(VesselDiffDisposition.Unchanged, l.Disposition));
        }
    }

    [Fact]
    public void A6_UnknownHistoryStaysUnknown_NeverIntactOrDamaged()
    {
        var (_, _, _, _, _, unknownLeaky) = VesselM2Fixtures.CreateSuiteAFixtures();
        var unknownNoun = new VesselNoun(VesselNounRef.Single(0), Origin: null);

        var report = VesselProvenanceRead.Inspect([unknownLeaky], unknownNoun);
        Assert.Equal(VesselProvenanceStatus.Unknown, report.Provenance.Status);
        Assert.False(report.Owed);
        Assert.Empty(report.NormativeResults);
    }

    [Fact]
    public void A7_ThousandInstancesShareOneTemplateAndOneProfileWitness()
    {
        var (holdTemplate, _, _, crackedHold, _, _) = VesselM2Fixtures.CreateSuiteAFixtures();
        var origin = new VesselNounOrigin(holdTemplate, ["add 0-1 1"]);
        var nouns = Enumerable.Range(0, 1000)
            .Select(_ => new VesselNoun(VesselNounRef.Single(0), origin))
            .ToArray();

        for (var i = 1; i < nouns.Length; i++)
            Assert.Same(nouns[0].Origin!.Template, nouns[i].Origin!.Template);

        var slice = VesselM2Fixtures.BuildLoadSupportSlice();
        var compiled = VesselSliceCompile.Compile(slice);
        Assert.Equal(VesselSliceCompileStatus.Valid, compiled.Status);

        var store = new VesselProfileStore();
        var meter = new VesselReplayMeter(maxRecordings: 100);
        var binding = new VesselFacetBinding(VesselNounRef.Single(0), [0]);
        var bodyKey = VesselBodyKey.Compute(crackedHold);

        var singleProbeRecordings = 0;
        for (var i = 0; i < nouns.Length; i++)
        {
            var pKey = new VesselProfileKey(bodyKey, compiled.Key, binding.CanonicalMap());
            if (store.Summarize(pKey, slice.Response.Ticks).Verdict == VesselAffordance.Untested)
            {
                var before = meter.RecordingsReserved;
                var run = VesselHarness.Evaluate([crackedHold], nouns[i], slice, binding, meter: meter);
                singleProbeRecordings = meter.RecordingsReserved - before;
                Assert.NotNull(run.Classification.Witness);
                store.Record(pKey, run.Classification.Witness!);
            }
        }

        Assert.Equal(1, store.KeyCount);
        Assert.Equal(1, store.TotalWitnessCount);
        Assert.Equal(singleProbeRecordings, meter.RecordingsReserved);
    }
}
