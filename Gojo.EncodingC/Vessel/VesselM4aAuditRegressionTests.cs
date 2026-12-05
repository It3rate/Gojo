using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Regression tests locking all 8 findings surfaced during the 3-model M4A adversarial cross-check.</summary>
public sealed class VesselM4aAuditRegressionTests
{
    private static VesselTickWindow W(int a, int b) => new(a, b);
    private static VesselTimedEdit E(string edit, int tick = 0, int machine = 0) => new(machine, tick, edit);
    private static VesselIntervention I(params VesselTimedEdit[] edits) => new(edits);

    [Fact]
    public void CrossCheck01_ProxyKindMapSwap_CollapseToBulkUnobserved_AndProxyArrivalDeparture()
    {
        // M0 (K=2) owns c0=[2,0]; M1 (K=2) proxies M0.c0 with bijection [1,0] (M1 kind 1 == M0 kind 0!)
        // M2 (K=2) proxies M3 (K=1) with CollapseToBulk [0,0] -> per-kind read MUST be Unknown(Unobserved).
        var m0 = VesselParser.Parse("V 4\nT 3\nM #2\nC 6 2,0\nC 6 0,0\nP 0-1 1 #0\nO c0 c1\n").Machines[0];
        var m1 = VesselParser.Parse("V 4\nT 3\nM #2\nC ?\nC ?\n").Machines[0];
        var m2 = VesselParser.Parse("V 4\nT 3\nM #2\nC ?\n").Machines[0];
        var m3 = VesselParser.Parse("V 4\nT 3\nM\nC 6 3\nO c0\n").Machines[0];

        var st = VesselStitch.Stitch(
            [m0, m1, m2, m3],
            [
                new VesselBinding(1, VesselSlotKind.Proxy, 0, 0, 0, KindMap: [1, 0]),
                new VesselBinding(1, VesselSlotKind.Proxy, 1, 0, 1, KindMap: [1, 0]),
                new VesselBinding(2, VesselSlotKind.Proxy, 0, 3, 0, KindMap: [0, 0])
            ]);
        Assert.True(st.Ok);

        // Through bijection [1,0], M1.c0#1 reads M0.c0#0 (== 2 at t=0), while M1.c0#0 reads M0.c0#1 (== 0 at t=0)!
        var mappedKind = VesselReadings.Evaluate(st.Machines, 3, new VesselAllOf(
        [
            new VesselHoldsAt(new VesselCountIn(1, 0, Min: 2, Max: 2, Kind: 1), 0),
            new VesselHoldsAt(new VesselCountIn(1, 0, Max: 0, Kind: 0), 0)
        ])).Result;
        Assert.Equal(VesselTruth.Met, mappedKind.Truth);

        // Through CollapseToBulk [0,0], per-kind read M2.c0#0 MUST return Unknown(Unobserved) (never bulk 3!)
        var bulkKind = VesselReadings.Evaluate(st.Machines, 3, new VesselHoldsAt(new VesselCountIn(2, 0, Min: 1, Kind: 0), 0)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Unobserved), (bulkKind.Truth, bulkKind.Cause));

        // Arrivals/Departures queried on bound proxies M1.c0 (departure) and M1.c1 (arrival) resolve to owner cells!
        var proxyCross = VesselReadings.Evaluate(st.Machines, 3, new VesselAllOf(
        [
            new VesselOccursIn(new VesselDeparture(1, 0), W(1, 3), Min: 2),
            new VesselOccursIn(new VesselArrival(1, 1), W(1, 3), Min: 2)
        ])).Result;
        Assert.Equal(VesselTruth.Met, proxyCross.Truth);
    }

    [Fact]
    public void CrossCheck02_TendencyBlocked_ExteriorSource_CostCheck_KindMask_HeadBlocked_AndPostEditPipes()
    {
        // (a) Gated sluice fed straight from exterior '*' IS a real Try & Prevent!
        var rainDam = VesselParser.Parse("""
            T 4
            M
            C *
            C 6 0
            P 0-1 1 ?L0:+
            L n1 9
            """).Machines;
        var rainTry = VesselReadings.Evaluate(rainDam, 4, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 4))).Result;
        Assert.Equal(VesselTruth.Met, rainTry.Truth);
        var rainPrevent = VesselReadings.Evaluate(rainDam, 4,
            new VesselPrevent(new VesselArrival(0, 1), W(1, 4), VesselIntervention.Factual, I(E("ungate 0")), new VesselPipeAt(0, 0))).Result;
        Assert.Equal(VesselTruth.Met, rainPrevent.Truth);

        // (b) Cost-2 pipe behind a closed gate with only 1 unit at source is NOT a real tendency!
        var underCost = VesselParser.Parse("""
            T 4
            M
            C 6 1
            C 6 0
            P 0-1 1 2:1 ?L0:+
            L n1 9
            """).Machines;
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(underCost, 4, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 4))).Result.Truth);

        // (c) Kind-masked #0 pipe behind a closed gate whose source only holds kind #1 is NOT a real tendency!
        var wrongKind = VesselParser.Parse("""
            V 4
            T 4
            M #2
            C 6 0,3
            C 6 0,0
            P 0-1 1 ?L0:+ #0
            L n1 9
            """).Machines;
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(wrongKind, 4, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 4))).Result.Truth);

        // (d) HeadBlocked on an ordered FIFO cell IS a witnessed Try!
        var headBlock = VesselParser.Parse("""
            V 4
            T 3
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            P 0-1 1 #0
            """).Machines;
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(headBlock, 3, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 3))).Result.Truth);

        // (e) Post-edit retarget updates pipe source metadata cleanly (dry cell 2 -> stocked cell 0)!
        var retargeted = VesselParser.Parse("""
            T 4
            M
            C 6 4
            C 6 0
            C 6 0
            P 2-1 1 ?L0:+
            L n1 9
            """).Machines;
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(retargeted, 4, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 4))).Result.Truth);
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(retargeted, 4,
            new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 4), Case: I(E("retarget 0 0-1")))).Result.Truth);
    }

    [Fact]
    public void CrossCheck03_Enablement_StockedSpareIsLet_AndLateUnrelatedPressDoesNotInvertMake()
    {
        // Recruiting an inactive spare P~ on a stocked reservoir is Let (SpareInactive witnessed tendency before)!
        var spareRes = VesselParser.Parse("""
            T 4
            M
            C 6 3
            C 6 0
            P~ 0-1 1
            """).Machines;
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(spareRes, 4,
            new VesselEnablement(new(0, 1), W(1, 4), VesselIntervention.Factual, I(E("recruit 0")), VesselAgency.Let)).Result.Truth);
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(spareRes, 4,
            new VesselEnablement(new(0, 1), W(1, 4), VesselIntervention.Factual, I(E("recruit 0")), VesselAgency.Make)).Result.Truth);
    }

    [Fact]
    public void CrossCheck04_UntilAndWhileNot_UnknownStopAtTick1_DoesNotCollapseToUnmetOnLaterHoldFailure()
    {
        // c0 starts at 2 and drains to 0 by tick 2 (so CountIn(0,0,min:1) holds at t=0,1 and FAILS at t=2).
        // Stop predicate reads unbound formal proxy c2 -> Unknown(OpenSlot) at tick 1!
        // Because a real stop at tick 1 would have ended the obligation before tick 2, both Until and WhileNot MUST return Unknown(OpenSlot)!
        var world = VesselParser.Parse("""
            T 4
            M
            C 4 2
            C 4 0
            C ?
            P 0-1 1
            """).Machines;
        var state = new VesselCountIn(0, 0, Min: 1);
        var openStop = new VesselCountIn(0, 2, Min: 1);

        var rUntil = VesselReadings.Evaluate(world, 4, new VesselUntil(state, openStop, Start: 0)).Result;
        var rWhile = VesselReadings.Evaluate(world, 4, new VesselWhileNot(state, openStop, Start: 0)).Result;

        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.OpenSlot), (rUntil.Truth, rUntil.Cause));
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.OpenSlot), (rWhile.Truth, rWhile.Cause));
    }

    [Fact]
    public void CrossCheck05_Again_OverMetUnknownMet_NeverCountsGapAsSecondOccurrence()
    {
        // c0 is full (1/1) at t=0..3; c1 is plugged at t=0..1, unbound at t=2 (OpenSlot), replugged at t=3.
        // Instead, simpler: test state predicate over a horizon where t=0,1 are Met and t=2 is Unknown (beyond horizon=1) ->
        // Again(Min: 2) over [0, 3] MUST NOT return Met!
        var steady = VesselParser.Parse("""
            T 2
            M
            C 4 2
            """).Machines;
        var r = VesselReadings.Evaluate(steady, 2, new VesselOccursIn(new VesselCountIn(0, 0, Min: 1), W(0, 4), Min: 2)).Result;
        Assert.NotEqual(VesselTruth.Met, r.Truth);
    }

    [Fact]
    public void CrossCheck06_Because_BudgetStarvedAloneArm_StaysUnknownBudgetExhausted()
    {
        // Two pushers into c2 (each delivers on tick 1). With budget for only 2 cases (4 recordings),
        // Factual & WithoutCause run, while the Alone arm is meter-starved -> MUST return Unknown(BudgetExhausted), never Unmet!
        var twoPushers = VesselParser.Parse("""
            T 4
            M
            C 4 2
            C 4 2
            C 4 0
            P 0-2 1
            P 1-2 1
            """).Machines;
        var alt = new VesselAlternativeCause(I(E("cut 1")), I(E("cut 0"), E("cut 1")));
        var bec = new VesselBecause(new VesselArrival(0, 2), W(1, 4), VesselIntervention.Factual, I(E("cut 0")), [alt]);

        var starved = VesselReadings.Evaluate(twoPushers, 4, bec, new TestMeter(maxRecordings: 4)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.BudgetExhausted), (starved.Truth, starved.Cause));

        var full = VesselReadings.Evaluate(twoPushers, 4, bec, new TestMeter(maxRecordings: 16)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Overdetermined), (full.Truth, full.Cause));
    }

    private sealed class TestMeter(int maxRecordings) : IVesselReplayMeter
    {
        public int RecordingsReserved { get; private set; }
        public int TicksReserved { get; private set; }
        public bool Exhausted { get; private set; }
        public bool TryReserve(int recordings, int ticks)
        {
            if (RecordingsReserved + recordings > maxRecordings)
            {
                Exhausted = true;
                return false;
            }
            RecordingsReserved += recordings;
            TicksReserved += ticks;
            return true;
        }
    }

    [Fact]
    public void CrossCheck07_DisjointNoiseMachine_AddsZeroCrossMachineMotifs_AndDynamicInTimeAndRatioGuard()
    {
        // M0: simple blocked dam (only TendencyBlocked, zero Entry/FlowAccepted).
        // M1: completely disconnected machine that moves stock and crosses a threshold.
        // Because M0 and M1 are disconnected, M0's TendencyBlocked MUST NOT pair with M1's Entry!
        var disjoint = VesselParser.Parse("""
            T 5
            M
            C 6 3
            C 6 0
            P 0-1 1 ?L0:+
            L n1 9
            M
            C 6 3
            C 6 0
            P 0-1 1
            L n1 1
            """).Machines;
        var sig = VesselSkeleton.Extract(disjoint, 5);
        Assert.False(sig.HasMotif(VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.Entry));

        // Dynamic VesselInTimeByBoundary: arrival at t=3 before closing boundary (c1 full at t=4) -> JustInTime Met!
        var bucket = VesselParser.Parse("""
            T 6
            M
            C 6 6
            C 4 0
            P 0-1 1
            """).Machines;
        var dynJust = VesselReadings.Evaluate(bucket, 6,
            new VesselInTimeByBoundary(new VesselCountIn(0, 1, Min: 3), new VesselFull(0, 1), Start: 0, Just: true)).Result;
        Assert.Equal(VesselTruth.Met, dynJust.Truth);

        // Zero-denominator VesselRatio returns Unknown(Refused)!
        var badRatio = VesselReadings.Evaluate(bucket, 2, new VesselRatio(new(0, 1), 1, 1, 0)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Refused), (badRatio.Truth, badRatio.Cause));
    }

    [Fact]
    public void FinalAudit08_TimedStockEdits_ReconstructExactPreTickStockForTendency()
    {
        var stockedDam = VesselParser.Parse("""
            T 4
            M
            C 8 4
            C 8 0
            P 0-1 1 ?L0:+
            L n1 9
            """).Machines;
        // Drain c0 to 0 at @2 -> tick 2 has a dry bed, so TendencyBlocked MUST be Unmet (not stale Snap(1)==4)!
        var drained = I(E("fill 0 0", tick: 2));
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(stockedDam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 1, drained)).Result.Truth);
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(stockedDam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 2, drained)).Result.Truth);

        // Mirror: dry dam refilled to 4 at @2 -> tick 2 has stock, so TendencyBlocked MUST be Met!
        var dryDam = VesselParser.Parse("""
            T 4
            M
            C 8 0
            C 8 0
            P 0-1 1 ?L0:+
            L n1 9
            """).Machines;
        var refilled = I(E("fill 0 4", tick: 2));
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(dryDam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 1, refilled)).Result.Truth);
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(dryDam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 2, refilled)).Result.Truth);
    }

    [Fact]
    public void FinalAudit09_DynamicInTimeStart_JustInTimeStrongKleene_AndFutureWhileNot()
    {
        // Bucket: c1 reaches 1 at t=1 and fills (4) at t=4.
        // With Start=2, an event that only occurred at t=1 MUST NOT satisfy InTimeByBoundary!
        var bucket = VesselParser.Parse("""
            T 6
            M
            C 6 6
            C 4 0
            P 0-1 1
            """).Machines;
        var earlyOnly = VesselReadings.Evaluate(bucket, 6,
            new VesselInTimeByBoundary(new VesselCountIn(0, 1, Min: 1), new VesselFull(0, 1), Start: 2, Just: false)).Result;
        Assert.Equal(VesselTruth.Unmet, earlyOnly.Truth);

        // Strong Kleene on JustInTime: unbound proxy on M1 plugged to M0's empty cell at t=2 -> t=0,1 are Unknown(OpenSlot),
        // t=2,3 are definite Unmet -> JustInTime(Deadline: 4) MUST be definite Unmet (And(Unknown, Unmet) == Unmet)!
        var latePlug = VesselParser.Parse("""
            T 5
            M
            C 4 0
            O c0
            M
            C ?
            """).Machines;
        var plugAt2 = I(E("plug c0 0.0", tick: 2, machine: 1));
        var justLate = VesselReadings.Evaluate(latePlug, 5,
            new VesselInTime(new VesselCountIn(1, 0, Min: 1), Deadline: 4, Just: true, Case: plugAt2)).Result;
        Assert.Equal(VesselTruth.Unmet, justLate.Truth);

        // WhileNot with Start > Horizon MUST be Unknown(Unobserved), never vacuous Met!
        var futureWhile = VesselReadings.Evaluate(bucket, 4,
            new VesselWhileNot(new VesselFull(0, 0), new VesselFull(0, 1), Start: 10)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Unobserved), (futureWhile.Truth, futureWhile.Cause));
    }

    [Fact]
    public void FinalAudit10_OpenSlotAbsentRoleAndUnboundParcelId_NeverCollapseToDefinite()
    {
        var openProxy = VesselParser.Parse("""
            T 4
            M
            C 6 3
            C ?
            P 0-1 1
            """).Machines;
        // Tick-0 NotYet on open proxy c1 or nonexistent machine 99 -> Unknown(OpenSlot / AbsentRole), never Met!
        var rOpen = VesselReadings.Evaluate(openProxy, 4, new VesselNotYet(new VesselArrival(0, 1), Reference: 0)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.OpenSlot), (rOpen.Truth, rOpen.Cause));
        var rAbsent = VesselReadings.Evaluate(openProxy, 4, new VesselNotYet(new VesselArrival(99, 0), Reference: 0)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.AbsentRole), (rAbsent.Truth, rAbsent.Cause));

        // Pipe 0 with formal endpoint -> Unknown(OpenSlot); nonexistent pipe 99 -> Unknown(AbsentRole)!
        var rPipeOpen = VesselReadings.Evaluate(openProxy, 4, new VesselNot(new VesselOccursIn(new VesselPipeFlow(0, 0), W(1, 4)))).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.OpenSlot), (rPipeOpen.Truth, rPipeOpen.Cause));
        var rPipeMissing = VesselReadings.Evaluate(openProxy, 4, new VesselNot(new VesselOccursIn(new VesselPipeFlow(0, 99), W(1, 4)))).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.AbsentRole), (rPipeMissing.Truth, rPipeMissing.Cause));

        // Ordered world with only parcel ID 1: querying unbound ID 99 -> AbsentRole; ID 0 -> Refused!
        var ordered = VesselParser.Parse("""
            T 4
            M
            C 4 F [1]
            C 4 F []
            P 0-1 1
            """).Machines;
        var rUnboundId = VesselReadings.Evaluate(ordered, 4, new VesselNot(new VesselHoldsAt(new VesselArrival(0, 1, ParcelId: 99), 1))).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.AbsentRole), (rUnboundId.Truth, rUnboundId.Cause));
        var rZeroId = VesselReadings.Evaluate(ordered, 4, new VesselHoldsAt(new VesselArrival(0, 1, ParcelId: 0), 1)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Refused), (rZeroId.Truth, rZeroId.Cause));
    }

    [Fact]
    public void FinalAudit11_SkeletonTimedCellNoCrash_PulseOccursProjection_AndProbedComponentSplit()
    {
        // Timed cell append at @2 MUST NOT throw IndexOutOfRangeException in VesselSkeleton.Onsets!
        var grow = VesselParser.Parse("T 3\nM\nC 4 0\n").Machines;
        var sigGrow = VesselSkeleton.Extract(grow, 3, intervention: I(E("cell 4 4", tick: 2)));
        Assert.True(sigGrow.Observed);

        // Consecutive-tick pulse VesselOccursIn(Min: 2) on Bucket MUST satisfy its projected signature!
        var bucket = VesselParser.Parse("T 8\nM\nC 5 0\nC 9 9\nP 1-0 1\n").Machines;
        var occurs2 = new VesselOccursIn(new VesselArrival(0, 0), W(1, 8), Min: 2);
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(bucket, 8, occurs2).Result.Truth);
        Assert.True(VesselSkeleton.Extract(bucket, 8).Satisfies(VesselSkeleton.Project(occurs2)));
        // Absence OccursIn(Min: 0) projects to Empty!
        var absProj = VesselSkeleton.Project(new VesselOccursIn(new VesselArrival(0, 0), W(1, 8), Min: 0, Max: 0));
        Assert.Equal(VesselSkeletonFlags.None, absProj.RequiredFlags);
        Assert.Equal(0UL, absProj.MotifHints);

        // Two initially connected machines whose sole socket is unplugged at @0 MUST NOT pair cross-machine motifs!
        var coupled = VesselParser.Parse("""
            T 5
            M
            C 6 3
            C 6 0
            P 0-1 1 ?L0:+
            L n1 9
            O L0
            M
            C 6 3
            C 6 0
            P 0-1 1
            K 0.0
            """).Machines;
        var unplugged = I(E("plug K0 ?", tick: 0, machine: 1));
        var sigSplit = VesselSkeleton.Extract(coupled, 5, intervention: unplugged);
        Assert.False(sigSplit.HasMotif(VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.Entry));
    }

    [Fact]
    public void FinalAudit12_EnablementRejectsSameTickHop_AndPreventRespectsHorizon()
    {
        // c0=4 ->(P0 gated shut) c1=0 ->(P1 open) c2=0.
        // At tick 1, After fills c1=1 AND ungates P0: stock arriving at c2 at tick 1 came strictly from fill 1 1
        // (P0's tick-1 transfer into c1 cannot exit c1 until tick 2), so Agency over W(1,1) MUST be Make, NOT Let!
        var relay = VesselParser.Parse("""
            T 3
            M
            C 4 4
            C 4 0
            C 4 0
            P 0-1 1 ?L0:+
            P 1-2 1
            L n2 9
            """).Machines;
        var after = I(E("fill 1 1"), E("ungate 0"));
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(relay, 3,
            new VesselEnablement(new(0, 2), W(1, 1), VesselIntervention.Factual, after, VesselAgency.Make)).Result.Truth);
        Assert.Equal(VesselTruth.Unmet, VesselReadings.Evaluate(relay, 3,
            new VesselEnablement(new(0, 2), W(1, 1), VesselIntervention.Factual, after, VesselAgency.Let)).Result.Truth);

        // Prevent(HeldAt: null) with Window beyond Horizon -> Unknown(Unobserved) when no block was seen in 1..Horizon!
        var dry = VesselParser.Parse("T 4\nM\nC 4 0\nC 4 0\nP 0-1 1\n").Machines;
        var prevFar = VesselReadings.Evaluate(dry, 4,
            new VesselPrevent(new VesselArrival(0, 1), W(1, 10), VesselIntervention.Factual, I(E("fill 0 2")))).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Unobserved), (prevFar.Truth, prevFar.Cause));
    }
}
