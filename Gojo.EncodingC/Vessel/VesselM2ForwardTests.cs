using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 2 Suite C: Forward structural abduction, avoidance-driven P~ synthesis,
/// finite-dose + orthogonal-control discrimination, zero false-safe ensemble predictions, and budget caps.</summary>
public sealed class VesselM2ForwardTests
{
    /// <summary>Builds a 5-port test slice for the dual-outlet motif shell:
    /// Port 0: Material Out (body O[0] out1 -> driver recv1)
    /// Port 1: Material Out (body O[1] out2 -> driver recv2)
    /// Port 2: Signal In (driver L0 req1 -> body K0)
    /// Port 3: Signal In (driver L1 req2 -> body K1)
    /// Port 4: Signal In (driver L2 enable -> body K2)</summary>
    private static VesselFacetSlice BuildDualOutletSlice(
        int horizon,
        int initReq1,
        int initReq2,
        int initEnable,
        IReadOnlyList<VesselTimedEdit> driverProbes,
        IReadOnlyList<VesselGoalClause> responseClauses)
    {
        var driver = VesselM2Fixtures.Parse($"""
            T {horizon}
            M
              C ?
              C ?
              C *
              C *
              C 1 {initReq1}
              C 1 {initReq2}
              C 1 {initEnable}
              P 0-2 1
              P 1-3 1
              L n4 0
              L n5 0
              L n6 0
              O L0 L1 L2
            """).Machines[0];

        return new VesselFacetSlice(
            Ports:
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In)
            ],
            Drivers: [driver],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 0, DriverPublishes: true),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 1, DriverPublishes: true),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 2, DriverPublishes: true)
            ],
            Response: new VesselPhysicalGoal(horizon, [
                new VesselGoalCase(driverProbes, [], responseClauses)
            ]));
    }

    private static VesselFacetBinding BindDualOutlet(VesselMotifCandidate c) =>
        new(VesselNounRef.Single(0), [c.Outlet1PortLane, c.Outlet2PortLane, c.Req1Socket, c.Req2Socket, c.EnableSocket]);

    [Fact]
    public void C1_PositivesOnly_RetainsAllThreeRivalFamilies_WithoutCollapsingByElementCount()
    {
        var into = VesselWords.Bit(VesselWords.After);

        // Obs 1: enable=1, req1=1, req2=0 -> >= 1 accepted arrival into driver sink c2 (out1) by t3
        var sliceOut1 = BuildDualOutletSlice(
            horizon: 4, initReq1: 1, initReq2: 0, initEnable: 1, driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);

        // Obs 2: enable=1, req1=0, req2=1 -> >= 1 accepted arrival into driver sink c3 (out2) by t3
        var sliceOut2 = BuildDualOutletSlice(
            horizon: 4, initReq1: 0, initReq2: 1, initEnable: 1, driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 3, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);

        var grammar = new VesselMotifGrammar(Caps: [3], IncludeLoadPort: true, MaxSpareCouplings: 0, MaxCandidates: 32);
        var obs = new[]
        {
            new VesselForwardObservation(sliceOut1, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3),
            new VesselForwardObservation(sliceOut2, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3)
        };

        var meter = new VesselReplayMeter(maxRecordings: 512);
        var res = VesselMotifEnumerator.Synthesize(grammar, obs, meter);

        Assert.False(res.Truncated);
        Assert.False(res.MeterExhausted);
        Assert.Equal(3, res.SurvivingClass.Count);
        Assert.Contains(res.SurvivingClass, c => c.Family == VesselMotifFamily.OneSharedStore);
        Assert.Contains(res.SurvivingClass, c => c.Family == VesselMotifFamily.TwoSeparateStores);
        Assert.Contains(res.SurvivingClass, c => c.Family == VesselMotifFamily.TwoStoresSharedGate);
        // All 3 have distinct canonical structure keys
        Assert.Equal(3, res.SurvivingClass.Select(c => c.Key.Structure).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void C2_AvoidancePlusPersistence_ForcesLatchedRupture_AndZeroSparesReturnsEmptyUnresolved()
    {
        var into = VesselWords.Bit(VesselWords.After);
        var sliceOut1 = BuildDualOutletSlice(
            horizon: 4, initReq1: 1, initReq2: 0, initEnable: 1, driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);
        var sliceOut2 = BuildDualOutletSlice(
            horizon: 4, initReq1: 0, initReq2: 1, initEnable: 1, driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 3, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);
        var loadSlice = VesselM2Fixtures.BuildLoadSupportSlice(horizon: 6);

        var obs = new[]
        {
            new VesselForwardObservation(sliceOut1, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3),
            new VesselForwardObservation(sliceOut2, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3),
            new VesselForwardObservation(
                loadSlice,
                c => new VesselFacetBinding(VesselNounRef.Single(0), [c.LoadPortLane!.Value]),
                VesselAffordance.Breaks,
                DosePerStore: 3,
                RequirePersistentDamage: true,
                PersistenceLoadAmount: 2)
        };

        var meter = new VesselReplayMeter(maxRecordings: 1024);

        // With MaxSpareCouplings = 1: ONLY latched P~ rupture bodies survive (clean AND stateless-leak variants eliminated!)
        var grammarWithSpare = new VesselMotifGrammar(Caps: [3], IncludeLoadPort: true, MaxSpareCouplings: 1, MaxCandidates: 64);
        var resWith = VesselMotifEnumerator.Synthesize(grammarWithSpare, obs, meter);
        Assert.False(resWith.Truncated);
        Assert.Equal(3, resWith.SurvivingClass.Count);
        Assert.All(resWith.SurvivingClass, c =>
        {
            Assert.True(c.HasLatchedRupture);
            Assert.False(c.HasStatelessLeak);
        });

        // With MaxSpareCouplings = 0: empty surviving class (honest Unresolved — never fabricates a body!)
        var grammarNoSpare = new VesselMotifGrammar(Caps: [3], IncludeLoadPort: true, MaxSpareCouplings: 0, MaxCandidates: 64);
        var resNone = VesselMotifEnumerator.Synthesize(grammarNoSpare, obs, meter);
        Assert.Empty(resNone.SurvivingClass);
        var pred = VesselMotifEnumerator.PredictAcrossClass(resNone.SurvivingClass, resNone.Truncated, sliceOut1, BindDualOutlet);
        Assert.Equal(VesselPredictionKind.Unresolved, pred.Kind);
    }

    [Fact]
    public void C3_C4_C5_FiniteDoseAndSharedGateSplitAllThree_ZeroFalseSafePredictions_AndTruncationHonesty()
    {
        var into = VesselWords.Bit(VesselWords.After);
        var sliceOut1 = BuildDualOutletSlice(
            horizon: 4, initReq1: 1, initReq2: 0, initEnable: 1, driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);
        var sliceOut2 = BuildDualOutletSlice(
            horizon: 4, initReq1: 0, initReq2: 1, initEnable: 1, driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 3, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);

        var grammar = new VesselMotifGrammar(Caps: [3], IncludeLoadPort: true, MaxSpareCouplings: 0, MaxCandidates: 32);
        var synth = VesselMotifEnumerator.Synthesize(grammar, [
            new VesselForwardObservation(sliceOut1, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3),
            new VesselForwardObservation(sliceOut2, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3)
        ]);
        Assert.Equal(3, synth.SurvivingClass.Count);

        // Experiment A: Sequential finite-dose drain (withdraw 3 on out1 over t1..t3, close req1 @3, open req2 @3 -> check out2 t4..t7!)
        // On S1 (1 shared store of 3), store empties during t1..t3 -> out2 gets 0! On S2 & S3, store2 still has 3 -> out2 delivers!
        var seqDrainSlice = BuildDualOutletSlice(
            horizon: 7, initReq1: 1, initReq2: 0, initEnable: 1,
            driverProbes: [new VesselTimedEdit(0, 3, "fill 4 0"), new VesselTimedEdit(0, 3, "fill 5 1")],
            responseClauses: [new VesselFlowTerm(0, 3, into, [], [], new VesselTickWindow(4, 7), MinAccepted: 1)]);

        // Experiment B: Orthogonal control withdrawal (enable=0, req1=1 -> S3 GateClosed gets 0; S1 & S2 still deliver!)
        var withholdEnableSlice = BuildDualOutletSlice(
            horizon: 4, initReq1: 1, initReq2: 0, initEnable: 0,
            driverProbes: [],
            responseClauses: [new VesselFlowTerm(0, 2, into, [], [], new VesselTickWindow(1, 4), MinAccepted: 1)]);

        var menu = new[]
        {
            new VesselDiscriminatingExperiment(1, DoseCost: 3, seqDrainSlice, BindDualOutlet, InitialStoreDose: 3),
            new VesselDiscriminatingExperiment(2, DoseCost: 1, withholdEnableSlice, BindDualOutlet, InitialStoreDose: 3)
        };

        var meter = new VesselReplayMeter(maxRecordings: 512);
        var pDrain = VesselExperimentChooser.EvaluateExperiment(synth.SurvivingClass, menu[0], meter);
        var pGate = VesselExperimentChooser.EvaluateExperiment(synth.SurvivingClass, menu[1], meter);

        // Sequential drain splits {S1} from {S2, S3}!
        Assert.Equal(2, pDrain.Groups.Count);
        Assert.NotNull(pDrain.EarliestSeparatingTick);

        // Orthogonal control withdrawal splits {S3} from {S1, S2}!
        Assert.Equal(2, pGate.Groups.Count);
        Assert.NotNull(pGate.EarliestSeparatingTick);

        // Applying Experiment B to the {S2, S3} subgroup splits them cleanly into 2 singletons!
        var subGroup = pDrain.Groups.First(g => g.Count == 2).Select(idx => synth.SurvivingClass[idx]).ToList();
        var subSplit = VesselExperimentChooser.EvaluateExperiment(subGroup, menu[1], meter);
        Assert.Equal(2, subSplit.Groups.Count);

        // C4: Zero false-safe predictions on ambiguous queries!
        // On seqDrainSlice: S1 Resists, S2/S3 Support -> MUST predict Ambiguous (NEVER Agreed(Supports)!)
        var predDrain = VesselMotifEnumerator.PredictAcrossClass(synth.SurvivingClass, synth.Truncated, seqDrainSlice, BindDualOutlet, 3, meter);
        Assert.Equal(VesselPredictionKind.Ambiguous, predDrain.Kind);
        Assert.Equal(2, predDrain.SupportingCount);
        Assert.Equal(1, predDrain.ResistingCount);

        // On withholdEnableSlice: S3 Resists, S1/S2 Support -> MUST predict Ambiguous!
        var predGate = VesselMotifEnumerator.PredictAcrossClass(synth.SurvivingClass, synth.Truncated, withholdEnableSlice, BindDualOutlet, 3, meter);
        Assert.Equal(VesselPredictionKind.Ambiguous, predGate.Kind);

        // On sliceOut1 (all 3 agree): predicts Agreed(Supports)!
        var predAgree = VesselMotifEnumerator.PredictAcrossClass(synth.SurvivingClass, synth.Truncated, sliceOut1, BindDualOutlet, 3, meter);
        Assert.Equal(VesselPredictionKind.Agreed, predAgree.Kind);
        Assert.Equal(VesselAffordance.Supports, predAgree.Verdict);

        // C5: Cap truncation (MaxCandidates = 2) -> Truncated == true, NEVER predicts Agreed(Supports)!
        var truncGrammar = new VesselMotifGrammar(Caps: [3], IncludeLoadPort: true, MaxSpareCouplings: 0, MaxCandidates: 2);
        var truncRes = VesselMotifEnumerator.Synthesize(truncGrammar, [
            new VesselForwardObservation(sliceOut1, BindDualOutlet, VesselAffordance.Supports, DosePerStore: 3)
        ], meter);
        Assert.True(truncRes.Truncated);
        var predTrunc = VesselMotifEnumerator.PredictAcrossClass(truncRes.SurvivingClass, truncRes.Truncated, sliceOut1, BindDualOutlet, 3, meter);
        Assert.Equal(VesselPredictionKind.Unresolved, predTrunc.Kind);
    }
}
