using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite M4a-S: the four native Core V4 scenarios (glosses live only here, in test names and comments).</summary>
public sealed class VesselM4aScenarioTests
{
    private static VesselTickWindow W(int a, int b) => new(a, b);
    private static VesselTimedEdit E(string edit, int tick = 0, int machine = 0) => new(machine, tick, edit);
    private static VesselIntervention I(params VesselTimedEdit[] edits) => new(edits);

    private static VesselReadingResult Eval(IReadOnlyList<VesselMachine> world, int ticks, VesselReading r)
    {
        var before = VesselText.Write(world, ticks);
        var report = VesselReadings.Evaluate(world, ticks, r);
        Assert.True(report.CallerUntouched);
        Assert.Equal(before, VesselText.Write(world, ticks));
        return report.Result;
    }

    private static void IsMet(VesselReadingResult r) => Assert.Equal(VesselTruth.Met, r.Truth);
    private static void IsUnmet(VesselReadingResult r) => Assert.Equal(VesselTruth.Unmet, r.Truth);
    private static void IsUnknown(VesselReadingResult r, VesselUnknownCause cause) => Assert.Equal((VesselTruth.Unknown, cause), (r.Truth, r.Cause));

    // ------------------------------------------------------------------ S1 Dam & bypass

    // c0 reservoir (4 units), c1 river below the dam. Pipe 0 is the spillway, held shut by a gate that never opens
    // (gauge L0 compares the reservoir to 9). "ungate 0" removes the dam; "fill 0 0" is the dry-bed control.
    private static IReadOnlyList<VesselMachine> Dam() => VesselParser.Parse("""
        T 6
        M
        C 8 4
        C 8 0
        P 0-1 1 ?L0:+
        L n0 9
        """).Machines;

    private static readonly VesselIntervention DamRemoved = I(E("ungate 0"));
    private static readonly VesselIntervention Dry = I(E("fill 0 0"));
    private static readonly VesselIntervention DryRemoved = I(E("fill 0 0"), E("ungate 0"));
    private static readonly VesselIntervention Pump = I(E("add 0-1 1"));
    private static readonly VesselArrival IntoRiver = new(0, 1);

    [Fact]
    public void S1a_Dam_Prevents_ButDryBedControlNeverCertifiesPrevent()
    {
        var dam = Dam();
        IsMet(Eval(dam, 6, new VesselPrevent(IntoRiver, W(1, 6), VesselIntervention.Factual, DamRemoved, new VesselPipeAt(0, 0))));
        IsMet(Eval(dam, 6, new VesselPrevent(IntoRiver, W(1, 6), VesselIntervention.Factual, DamRemoved)));
        // keep from: held back over the WHOLE window, not just once
        IsMet(Eval(dam, 6, new VesselAllOf(
        [
            new VesselPrevent(IntoRiver, W(1, 6), VesselIntervention.Factual, DamRemoved),
            new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 6), Sustained: true)
        ])));
        // dry bed: a closed gate in front of nothing is not prevention
        IsUnmet(Eval(dam, 6, new VesselPrevent(IntoRiver, W(1, 6), Dry, DryRemoved, new VesselPipeAt(0, 0))));
        IsUnmet(Eval(dam, 6, new VesselPrevent(IntoRiver, W(1, 6), Dry, DryRemoved)));
    }

    [Fact]
    public void S1b_Let_Vs_Make_AreDistinguishedByWhatPressedBefore()
    {
        var dam = Dam();
        // removing the dam LETS the reservoir's own pressure through
        IsMet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), VesselIntervention.Factual, DamRemoved, VesselAgency.Let)));
        IsUnmet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), VesselIntervention.Factual, DamRemoved, VesselAgency.Make)));
        // a pump over the dam MAKES water reach the river: nothing pressed along the new delivering chain
        IsMet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), VesselIntervention.Factual, Pump, VesselAgency.Make)));
        IsUnmet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), VesselIntervention.Factual, Pump, VesselAgency.Let)));
        // supplying water to a dry, open channel MAKES it flow
        IsMet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), DryRemoved, DamRemoved, VesselAgency.Make)));
        IsUnmet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), DryRemoved, DamRemoved, VesselAgency.Let)));
        // no dependence (river already receives in both) -> neither let nor make
        IsUnmet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), DamRemoved, DamRemoved, VesselAgency.Let)));
        IsUnmet(Eval(dam, 6, new VesselEnablement(new(0, 1), W(1, 6), DamRemoved, DamRemoved, VesselAgency.Make)));
    }

    [Fact]
    public void S1c_TryAndAgainst_RequireARealHeldBackOffer()
    {
        var dam = Dam();
        IsMet(Eval(dam, 6, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 6))));
        IsMet(Eval(dam, 6, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 6), Sustained: true)));
        IsUnmet(Eval(dam, 6, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 6), Case: Dry)));
        IsUnmet(Eval(dam, 6, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 6), Case: DamRemoved)));
        // pressing against a full room is also "against": the reservoir pushes into a full river
        IsMet(Eval(dam, 6, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 6), Sustained: true,
            Case: I(E("ungate 0"), E("fill 1 8")))));
    }

    // Cart world: c0 pile (8) pushes 2 per tick into c1 (the cart's goal); pipe 1 leaks 1 per tick back out to c2 (resistance).
    private static IReadOnlyList<VesselMachine> Cart() => VesselParser.Parse("""
        T 8
        M
        C 8 8
        C 8 0
        C 8 0
        P 0-1 2
        P 1-2 1
        """).Machines;

    [Fact]
    public void S1d_Despite_ResistancePresent_AndRemovingItIsNoLater()
    {
        var cart = Cart();
        var reached = new VesselCountIn(0, 1, Min: 4);
        var resisted = new VesselOccursIn(new VesselPipeFlow(0, 1), W(1, 8));
        var unopposed = I(E("cut 1"));
        IsMet(Eval(cart, 8, new VesselDespite(reached, W(1, 8), resisted, VesselIntervention.Factual, unopposed)));
        // a "resistance" whose removal stops the outcome was really a cause: not "despite"
        IsUnmet(Eval(cart, 8, new VesselDespite(new VesselArrival(0, 2), W(1, 8), resisted, VesselIntervention.Factual, unopposed)));
        // with no resistance active, "despite" is not licensed
        IsUnmet(Eval(cart, 8, new VesselDespite(reached, W(1, 8),
            new VesselOccursIn(new VesselPipeFlow(0, 1), W(1, 8), Case: unopposed), unopposed, unopposed)));
    }

    // Two pushers: c0 and c1 each push 1 per tick into the cart c2.
    private static IReadOnlyList<VesselMachine> TwoPushers() => VesselParser.Parse("""
        T 6
        M
        C 4 4
        C 4 4
        C 9 0
        P 0-2 1
        P 1-2 1
        """).Machines;

    [Fact]
    public void S1e_Because_TwoSufficientPushers_IsOverdetermined_NotNo()
    {
        var w = TwoPushers();
        var moved = new VesselArrival(0, 2);
        var withoutA = I(E("cut 0"));
        var withoutB = I(E("cut 1"));
        var withoutBoth = I(E("cut 0"), E("cut 1"));
        IsUnknown(Eval(w, 6, new VesselBecause(moved, W(1, 6), VesselIntervention.Factual, withoutA,
            [new VesselAlternativeCause(withoutB, withoutBoth)])), VesselUnknownCause.Overdetermined);

        // only A pushes (B's pile is empty): moved BECAUSE of A ...
        var onlyA = I(E("fill 1 0"));
        IsMet(Eval(w, 6, new VesselBecause(moved, W(1, 6), onlyA, I(E("fill 1 0"), E("cut 0")),
            [new VesselAlternativeCause(I(E("fill 1 0"), E("cut 1")), I(E("fill 1 0"), E("cut 0"), E("cut 1")))])));
        // ... and NOT because of B: B is neither necessary nor sufficient alone (no false overdetermination)
        IsUnmet(Eval(w, 6, new VesselBecause(moved, W(1, 6), onlyA, I(E("fill 1 0"), E("cut 1")),
            [new VesselAlternativeCause(I(E("fill 1 0"), E("cut 0")), I(E("fill 1 0"), E("cut 0"), E("cut 1")))])));
    }

    // ------------------------------------------------------------------ S2 Bucket deadline / train door

    // c0 bucket (cap 5) fills 1 per tick from tap c1 (9). Full at t5; offered-but-refused overflow from t6.
    // The "door" closes at deadline tick D: the event must land in [0, D-1].
    private static IReadOnlyList<VesselMachine> Bucket() => VesselParser.Parse("""
        T 9
        M
        C 5 0
        C 9 9
        P 1-0 1
        """).Machines;

    [Fact]
    public void S2a_NotYet_Almost_Barely_Enough_TooMuch_WithPlusMinusOneShifts()
    {
        var b = Bucket();
        var full = new VesselFull(0, 0);
        IsMet(Eval(b, 9, new VesselNotYet(full, 4)));
        IsUnmet(Eval(b, 9, new VesselNotYet(full, 5)));
        IsMet(Eval(b, 9, new VesselThreshold(new(0, 0), 4, 5, VesselDegree.Almost, 1)));
        IsUnmet(Eval(b, 9, new VesselThreshold(new(0, 0), 3, 5, VesselDegree.Almost, 1)));
        IsUnmet(Eval(b, 9, new VesselThreshold(new(0, 0), 5, 5, VesselDegree.Almost, 1)));
        IsMet(Eval(b, 9, new VesselThreshold(new(0, 0), 5, 5, VesselDegree.Barely)));
        IsUnmet(Eval(b, 9, new VesselThreshold(new(0, 0), 4, 5, VesselDegree.Barely)));
        IsMet(Eval(b, 9, new VesselThreshold(new(0, 0), 3, 3, VesselDegree.Enough)));
        IsUnmet(Eval(b, 9, new VesselThreshold(new(0, 0), 2, 3, VesselDegree.Enough)));
        // too much: the mark is the brim; refusal of further pouring is the overflow witness
        IsUnmet(Eval(b, 9, new VesselThreshold(new(0, 0), 5, 5, VesselDegree.TooMuch)));
        IsMet(Eval(b, 9, new VesselThreshold(new(0, 0), 6, 5, VesselDegree.TooMuch)));
        IsMet(Eval(b, 9, new VesselThreshold(new(0, 0), 4, 3, VesselDegree.TooMuch)));
    }

    [Fact]
    public void S2b_JustInTime_InTime_WithPlusMinusOneShifts()
    {
        var b = Bucket();
        var full = new VesselFull(0, 0);
        IsMet(Eval(b, 9, new VesselInTime(full, 6)));
        IsUnmet(Eval(b, 9, new VesselInTime(full, 5)));
        IsMet(Eval(b, 9, new VesselInTime(full, 6, Just: true)));
        IsUnmet(Eval(b, 9, new VesselInTime(full, 7, Just: true))); // early, not "just"
        IsUnmet(Eval(b, 9, new VesselInTime(full, 5, Just: true))); // late
        // a deadline beyond what was observed cannot be judged as missed
        IsUnknown(Eval(b, 9, new VesselInTime(new VesselFull(0, 1), 12)), VesselUnknownCause.Unobserved);
    }

    [Fact]
    public void S2c_Until_RequiresTheStopToHappen_WhileNotDoesNot()
    {
        var b = Bucket();
        var notFull = new VesselCountIn(0, 0, Max: 4);
        var full = new VesselFull(0, 0);
        var tapWet = new VesselCountIn(0, 1, Min: 1);
        var tapFull = new VesselFull(0, 1); // never happens: the tap only drains
        IsMet(Eval(b, 9, new VesselUntil(notFull, full, 0)));
        IsMet(Eval(b, 9, new VesselWhileNot(notFull, full, 0)));
        IsUnknown(Eval(b, 9, new VesselUntil(tapWet, tapFull, 0)), VesselUnknownCause.Unobserved);
        IsMet(Eval(b, 9, new VesselWhileNot(tapWet, tapFull, 0)));
        // the state broke before any stop: Until is plainly Unmet, not Unknown
        IsUnmet(Eval(b, 9, new VesselUntil(new VesselCountIn(0, 0, Max: 0), tapFull, 0)));
        // until-boundary shifted by one: "bucket below 4 until full" breaks at t4
        IsUnmet(Eval(b, 9, new VesselUntil(new VesselCountIn(0, 0, Max: 3), full, 0)));
    }

    [Fact]
    public void S2d_Still_And_Again()
    {
        var b = Bucket();
        IsMet(Eval(b, 9, new VesselPersists(new VesselCountIn(0, 0, Min: 1), W(1, 9))));      // still has water
        IsUnmet(Eval(b, 9, new VesselPersists(new VesselCountIn(0, 0, Min: 1), W(0, 9))));    // not at t0
        IsMet(Eval(b, 9, new VesselOccursIn(new VesselArrival(0, 0), W(1, 9), Min: 2)));      // poured again
        IsUnmet(Eval(b, 9, new VesselOccursIn(new VesselFull(0, 0), W(0, 9), Min: 2)));       // one ongoing "full" is not twice
        IsMet(Eval(b, 9, new VesselJustOccurred(new VesselFull(0, 0), 5)));
        IsUnmet(Eval(b, 9, new VesselJustOccurred(new VesselFull(0, 0), 6)));
    }

    // ------------------------------------------------------------------ S3 Knife catalyst & wear-out

    // M0: c0 knife (1), c1 bread (6), c2 slices, c3 wear tally, c4 wear supply. Cutting (pipe 0) is gated on the knife
    // being present (L0: n0 vs 0) and on the tally being below 3 (L1: n3 vs 3); every cut adds one tally unit (pipe 1).
    // M1 reads M0's wear gauge L1 through a socket.
    private static IReadOnlyList<VesselMachine> Knife() => VesselParser.Parse("""
        T 9
        M
        C 1 1
        C 6 6
        C 6 0
        C 5 0
        C 9 9
        P 1-2 1 ?L0:+ ?L1:-
        P 4-3 1 ?L0:+ ?L1:-
        L n0 0
        L n3 3
        O L1
        M
        K 0.0
        """).Machines;

    private static readonly VesselArrival Sliced = new(0, 2);
    private static readonly VesselIntervention NoKnife = I(E("fill 0 0"));

    [Fact]
    public void S3a_WithInstrument_ToolStockConserved_WithoutInstrumentHalts()
    {
        var k = Knife();
        IsMet(Eval(k, 9, new VesselWithInstrument(Sliced, W(1, 9), new(0, 0), VesselIntervention.Factual, NoKnife)));
        IsMet(Eval(k, 9, new VesselPersists(new VesselCountIn(0, 0, Min: 1, Max: 1), W(0, 9))));
        // "cut without a knife" never happens
        IsUnmet(Eval(k, 9, new VesselWithoutInstrument(Sliced, W(1, 9), new(0, 0), NoKnife)));
        IsUnmet(Eval(k, 9, new VesselWithoutInstrument(Sliced, W(1, 9), new(0, 0))));
        // the bread is consumed, so the bread is NOT an instrument
        IsUnmet(Eval(k, 9, new VesselWithInstrument(Sliced, W(1, 9), new(0, 1), VesselIntervention.Factual, I(E("fill 1 0")))));
    }

    [Fact]
    public void S3b_WearOut_StopsAfterExactlyThreeUses()
    {
        var k = Knife();
        IsMet(Eval(k, 9, new VesselOccursIn(Sliced, W(1, 9), Min: 3, Max: 3)));
        IsUnmet(Eval(k, 9, new VesselOccursIn(Sliced, W(1, 9), Min: 4)));
        IsUnmet(Eval(k, 9, new VesselOccursIn(Sliced, W(4, 9))));                  // nothing after wear-out
        IsMet(Eval(k, 9, new VesselBlockedOffer(new VesselPipeAt(0, 0), W(4, 9), Sustained: true))); // still tries: bread presses on a closed gate
    }

    [Fact]
    public void S3c_ReadingASignalTwice_IsNotTwoCycles()
    {
        var k = Knife();
        // M1's socket keeps reading "at the wear mark" for many ticks: that is ONE onset, not many cycles
        var wornWord = new VesselSocketWordIn(1, 0, VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter));
        IsMet(Eval(k, 9, new VesselPersists(wornWord, W(5, 9))));
        IsMet(Eval(k, 9, new VesselOccursIn(wornWord, W(0, 9), Min: 1, Max: 1)));
        IsUnmet(Eval(k, 9, new VesselOccursIn(wornWord, W(0, 9), Min: 2)));
        // whereas three separate cuts are three cycles
        IsMet(Eval(k, 9, new VesselOccursIn(Sliced, W(1, 9), Min: 2)));
        // the knife present at every tick never "re-occurs"
        IsUnmet(Eval(k, 9, new VesselOccursIn(new VesselCountIn(0, 0, Min: 1), W(0, 9))));
    }

    // ------------------------------------------------------------------ S4 Crossing the street & detour

    // Person #3 crosses FIFO cells c0 (curb) -> c1 -> c2 (middle) -> c3 -> c4 (far curb). Spares 4/5 form a detour c1 -> c5 -> c3.
    private static IReadOnlyList<VesselMachine> Street() => VesselParser.Parse("""
        T 8
        M
        C 1 F [3]
        C 1 F []
        C 1 F []
        C 1 F []
        C 1 F []
        C 1 F []
        P 0-1 1
        P 1-2 1
        P 2-3 1
        P 3-4 1
        P~ 1-5 1
        P~ 5-3 1
        """).Machines;

    private static readonly VesselCellAt[] Route = [new(0, 1), new(0, 2), new(0, 3)];
    private static readonly VesselIntervention CarBlocksMiddle = I(E("cut 2", tick: 2));
    private static readonly VesselIntervention Detour = I(E("cut 1"), E("recruit 4"), E("recruit 5"));

    [Fact]
    public void S4a_WasCrossing_StaysMet_EvenWhenBlockedAndNeverFinishing()
    {
        var s = Street();
        IsMet(Eval(s, 8, new VesselIncompleteOngoing(3, new(0, 0), Route, new(0, 4), 2)));
        IsUnmet(Eval(s, 8, new VesselIncompleteOngoing(3, new(0, 0), Route, new(0, 4), 5))); // she had arrived
        IsUnmet(Eval(s, 8, new VesselIncompleteOngoing(3, new(0, 0), Route, new(0, 4), 0))); // not started
        foreach (var t in new[] { 2, 4, 8 })
            IsMet(Eval(s, 8, new VesselIncompleteOngoing(3, new(0, 0), Route, new(0, 4), t, CarBlocksMiddle)));
        // she never finishes, and never traverses the middle, in the blocked world
        IsUnmet(Eval(s, 8, new VesselOccursIn(new VesselArrival(0, 4, 3), W(1, 8), Case: CarBlocksMiddle)));
        IsUnmet(Eval(s, 8, new VesselTraverse(new(0, 2), 3, W(0, 8), CarBlocksMiddle)));
        IsMet(Eval(s, 8, new VesselTraverse(new(0, 2), 3, W(0, 8))));
    }

    [Fact]
    public void S4b_Around_TheBlockedMiddle_PreservesTheExactIndividual()
    {
        var s = Street();
        IsMet(Eval(s, 8, new VesselBypass(new(0, 4), new(0, 2), 3, W(0, 8), Detour)));
        IsUnmet(Eval(s, 8, new VesselBypass(new(0, 4), new(0, 2), 3, W(0, 8))));
        IsMet(Eval(s, 8, new VesselBetween(new(0, 1), new(0, 2), new(0, 3), 3, W(0, 8))));
        IsUnmet(Eval(s, 8, new VesselBetween(new(0, 1), new(0, 2), new(0, 3), 3, W(0, 8), Detour)));
        IsMet(Eval(s, 8, new VesselBetween(new(0, 1), new(0, 5), new(0, 3), 3, W(0, 8), Detour)));
        // the one who arrives is THE same individual who left
        IsMet(Eval(s, 8, new VesselIndividualMatch(new(0, 0), 0, new(0, 4), 8, Distinct: false, Detour)));
        IsMet(Eval(s, 8, new VesselHoldsAt(new VesselTrackedIn(0, 4, 3), 8, Detour)));
        IsUnmet(Eval(s, 8, new VesselHoldsAt(new VesselTrackedIn(0, 4, 3), 3, Detour)));
    }
}
