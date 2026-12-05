using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 4B native wall passes. The three M4A walls (W1 moving containers, W2 screened views, W3 local
/// conversion) are now expressed natively in Core VESSEL-5 and read through the M4A reading algebra; scenes below are
/// integer structure only (names live in comments, never in the machines).</summary>
public sealed class VesselM4bScenarioTests
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);

    private static VesselReadingResult Read(VesselProgram prog, VesselReading reading, int? ticks = null) =>
        VesselReadings.Evaluate(prog.Machines, ticks ?? prog.Ticks, reading).Result;

    private static VesselReadingResult HoldsAt(VesselProgram prog, VesselTickPredicate p, int tick) =>
        Read(prog, new VesselHoldsAt(p, tick));

    private static int Plus => VesselWords.Bit(VesselWords.After);

    // ---- W1n: nested moving house + simultaneous two-box swap --------------------------------

    // Old room (cell 0) holds box #1; the box interior (cell 1) holds tray #2; the tray (cell 2) holds three cups (bulk).
    // The new room is cell 3. One pipe moves the box.
    private const string MovingHouse = """
        V 5
        T 3
        M
        C 2 F [1]
        C 2 F [2] ^1
        C 3 3 ^2
        C 2 F []
        P 0-3 1
        L in 2 3
        """;

    [Fact]
    public void W1n_NestedMovingHouse_MovesEverythingInside_WithOneUnitTransfer()
    {
        var prog = P(MovingHouse);
        var cupsInNewRoom = new VesselInRegion(new VesselCellAt(0, 2), new VesselCellAt(0, 3));
        Assert.Equal(VesselTruth.Unmet, HoldsAt(prog, cupsInNewRoom, 0).Truth);
        Assert.Equal(VesselTruth.Met, HoldsAt(prog, cupsInNewRoom, 1).Truth);
        Assert.Equal(VesselTruth.Met, HoldsAt(prog, new VesselInRegion(new VesselCellAt(0, 0), new VesselCellAt(0, 3), ParcelId: 2), 1).Truth);

        var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks);
        var moved = Assert.Single(tr.UnitTransfers);
        Assert.Equal(1, moved.SrcParcelId);
        Assert.Equal(3, tr.Snapshots[3].States[0].N[2]); // the cups never crossed a pipe
        Assert.Equal(Plus, tr.Snapshots[1].States[0].L[0]);

        // Region quantifiers: two tracked carriers live inside the new room, and all of them are of kind 0.
        Assert.Equal(VesselTruth.Met, HoldsAt(prog, new VesselRegionParcelCount(new VesselCellAt(0, 3), Min: 2, Max: 2), 1).Truth);
        Assert.Equal(VesselTruth.Met, HoldsAt(prog, new VesselRegionParcelCount(new VesselCellAt(0, 3), Max: 0), 0).Truth);
        Assert.Equal(VesselTruth.Met, HoldsAt(prog, new VesselRegionEveryParcelHasKind(new VesselCellAt(0, 3), 0), 1).Truth);
    }

    [Fact]
    public void W1n_SimultaneousTwoBoxSwap_IsHeldInAnyDeclarationOrder_AndNeverCycles()
    {
        // Box A #1 in cell 0 (interior cell 1); box B #2 in cell 2 (interior cell 3). Each is offered into the other.
        foreach (var pipes in new[] { "P 0-3 1\nP 2-1 1\n", "P 2-1 1\nP 0-3 1\n" })
        {
            var prog = P("V 5\nT 3\nM\nC 1 F [1]\nC 1 F [] ^1\nC 1 F [2]\nC 1 F [] ^2\n" + pipes);
            var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks);
            Assert.Empty(tr.StructuralRefusals);
            Assert.Empty(tr.UnitTransfers);
            for (var t = 1; t <= 3; t++)
            {
                var held = tr.IdentityDetails.Where(d => d.Tick == t && d.Kind == VesselIdPressureKind.HoldInMotion).Select(d => d.BlockingParcelId).Order();
                Assert.Equal([1, 2], held.Select(x => x!.Value));
            }
        }
    }

    [Fact]
    public void W1n_MembershipAcrossMachines_ResolvesThroughABoundProxy()
    {
        // M0 owns the freezer (cell 1) and the garage (cell 0) where jar #1 sits; M1 owns the jar interior riding on #1
        // and reads the freezer through a bound proxy.
        var prog = P("""
            V 5
            T 2
            M
            C 1 F [1]
            C 1 F []
            P 0-1 1
            O c1
            M
            C 3 2 ^1
            C 0.0
            L in 0 1
            """);
        var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks);
        Assert.Empty(tr.StructuralRefusals);
        Assert.Equal(VesselWords.Bit(VesselWords.Before), tr.Snapshots[0].States[1].L[0]);
        Assert.Equal(Plus, tr.Snapshots[1].States[1].L[0]);
        Assert.Equal(VesselTruth.Met, HoldsAt(prog, new VesselInRegion(new VesselCellAt(1, 0), new VesselCellAt(1, 1)), 2).Truth);
    }

    // ---- W2n: Sally–Anne with an explicit memory cell ------------------------------------------

    // M0 (world): the marble is in the basket (cell 0); Anne's move (pipe 0, dormant) puts it in the box (cell 1).
    //   L0 = basket gauge: + while the marble is in the basket, At once it is gone. Exported.
    // M1 (Sally): present (cell 0) until she walks out (pipe 0, at once). Her view of the world is gated on her own
    //   presence. Belief cells: 2 = "in the basket", 3 = "in the box"; the belief moves only on a certain At reading.
    // M2 (Bob): the same belief structure, never screened.
    private const string SallyAnne = """
        V 5
        T 6
        M
        C 1 1
        C 1 0
        P~ 0-1 1
        L n0 0
        O L0
        M
        C 1 1
        C 1 0
        C 1 1
        C 1 0
        P 0-1 1
        P 2-3 1 ?K0:0
        L n0 0
        K 0.0 ?L0:+
        M
        C 1 1
        C 1 0
        P 0-1 1 ?K0:0
        K 0.0
        """;

    [Fact]
    public void W2n_SallyAnne_ScreenedObserverKeepsHerBelief_WhileUnscreenedBobUpdates()
    {
        var prog = P(SallyAnne);
        var anneMoves = new VesselTimedEdit(0, 3, "recruit 0");
        var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks, [anneMoves]);
        Assert.Empty(tr.StructuralRefusals);

        // Sally walks out at tick 1, so her socket is screened from then on (state + witness).
        Assert.False(tr.Snapshots[0].States[1].IsSocketOccluded(0));
        for (var t = 1; t <= 6; t++)
            Assert.True(tr.Snapshots[t].States[1].IsSocketOccluded(0));
        Assert.Contains(tr.ViewDetails, v => v.Tick == 1 && v.ObserverMachine == 1 && v.Socket == 0);

        // The marble really is in the box; Bob believes so; Sally still believes basket.
        Assert.Equal(1, tr.Snapshots[6].States[0].N[1]);
        Assert.Equal([0, 1], tr.Snapshots[6].States[2].N);
        Assert.Equal(1, tr.Snapshots[6].States[1].N[2]);
        Assert.Equal(0, tr.Snapshots[6].States[1].N[3]);

        // Readings: Occluded is its own cause, distinct from an unread producer.
        var ctx = VesselReadings.Evaluate(prog.Machines, prog.Ticks, new VesselHoldsAt(new VesselViewOccluded(1, 0), 4, VesselIntervention.Of(anneMoves))).Result;
        Assert.Equal(VesselTruth.Met, ctx.Truth);
        var word = VesselReadings.Evaluate(prog.Machines, prog.Ticks, new VesselHoldsAt(new VesselSocketWordIn(1, 0, Plus), 4, VesselIntervention.Of(anneMoves))).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Occluded), (word.Truth, word.Cause));
        var bob = VesselReadings.Evaluate(prog.Machines, prog.Ticks, new VesselHoldsAt(new VesselViewOccluded(2, 0), 4, VesselIntervention.Of(anneMoves))).Result;
        Assert.Equal(VesselTruth.Unmet, bob.Truth);
    }

    // ---- W3n: the jar cracks in the freezer, behind Alice's curtain ------------------------------

    // M0 (K=2: water, ice): garage (cell 0) holds jar #1; freezer (cell 1); jar interior (cell 2, cap 3) rides on #1.
    //   Pipe 0 carries the jar. L0 = jar interior inside the freezer. Recipe 0 freezes 1 water into 2 ice (expansion),
    //   gated on L0. L1 = crack gauge: + when freezing was payable but held by room (z0 > 0). Exported.
    //   Recipe 1 is the crack: gated on the gauge, the jar leaks one water onto the freezer floor (cell 3).
    // M1 (Alice): her curtain (cell 0) drops at once (pipe 0); her view is gated on the curtain being up.
    // M2 (Bob): reads the crack gauge, unscreened.
    private static string Jar(string fill) => $"""
        V 5
        T 4
        M #2
        C 1 F [1#0]
        C 1 F []
        C 3 {fill} ^1
        C 9 0,0
        P 0-1 1
        L in 2 1
        R 2#0 -> 2#1:2 ?L0:+
        L z0 0
        R 2#0 -> 3#0 ?L1:+
        O L1
        M
        C 1 1
        C 1 0
        P 0-1 1
        L n0 0
        K 0.0 ?L0:+
        M
        K 0.0
        """;

    [Fact]
    public void W3n_FullJar_IsHeldByRoomInTheFreezer_BobSeesTheCrack_AliceIsScreened()
    {
        var prog = P(Jar("3,0"));
        var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks);
        Assert.Empty(tr.StructuralRefusals);
        Assert.DoesNotContain(tr.RecipeFirings, f => f.Tick <= 2);
        // Tick 1: carried in; the gate reads the tick-start frame, so freezing is not even tried until tick 2.
        Assert.Contains(tr.RecipeDetails, d => d.Tick == 1 && d.Kind == VesselRecipePressureKind.GateClosed);
        Assert.Contains(tr.RecipeDetails, d => d.Tick == 2 && d.Kind == VesselRecipePressureKind.RoomShort && d.Cell == 2 && d.Amount == 1);
        Assert.Equal(1, tr.Snapshots[2].States[0].Z[0]);
        Assert.Equal(Plus, tr.Snapshots[2].States[2].K[0]);              // Bob sees the crack gauge
        Assert.Equal(VesselWords.AllMask, tr.Snapshots[2].States[1].K[0]); // Alice does not

        Assert.Equal(VesselTruth.Met, HoldsAt(prog, new VesselRecipeBlocked(0, 0, VesselRecipePressureKind.RoomShort), 2).Truth);
        // Tick 3: the crack (recipe 1) fires on the tick-start gauge and spills one water; the freed room lets freezing
        // proceed at tick 4. Carried (1) precedes Transformed (3) within the motif lag.
        // (At tick 3 the freeze is still held by room, so the gauge stays up and the crack leaks again at tick 4.)
        var crack = tr.RecipeFirings.First(f => f.Recipe == 1);
        Assert.Equal(3, crack.Tick);
        Assert.Equal(1, tr.Snapshots[3].States[0].Vec![3][0]);
        Assert.Contains(tr.RecipeFirings, f => f.Recipe == 0 && f.Tick == 4);
        Assert.Equal(VesselTruth.Unmet, Read(prog, new VesselOccursIn(new VesselRecipeFired(0, 0), new VesselTickWindow(1, 3))).Truth);
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks);
        Assert.True(sig.HasMotif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed));
        var alice = Read(prog, new VesselHoldsAt(new VesselSocketWordIn(1, 0, Plus), 2));
        Assert.Equal(VesselUnknownCause.Occluded, alice.Cause);
    }

    [Fact]
    public void W3n_JarWithRoom_FreezesTheTickAfterArrival()
    {
        var prog = P(Jar("2,0"));
        var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks);
        var f = Assert.Single(tr.RecipeFirings, x => x.Tick == 2);
        Assert.Equal(1, f.Batches);
        Assert.Equal([1, 2], tr.Snapshots[2].States[0].Vec![2]);
        Assert.DoesNotContain(tr.RecipeFirings, x => x.Tick == 1);
        Assert.Equal(VesselTruth.Met, Read(prog, new VesselOccursIn(new VesselRecipeFired(0, 0), new VesselTickWindow(2, 2))).Truth);
    }

    // ---- competing mixers and a bird ---------------------------------------------------------

    [Fact]
    public void W3n_CompetingMixers_ExactlyOneTakesTheLastFlour_AndABirdContestsIt()
    {
        // K=2 (flour, water). Two mixers share one flour; neither may partially consume.
        var mixers = P("V 5\nT 1\nM #2\nC 4 1,2\nC 4 0,0\nC 4 0,0\nR 0#0+0#1 -> 1#0\nR 0#0+0#1 -> 2#0\n");
        var tr = VesselPressureRead.Record(mixers.Machines, 1);
        Assert.Single(tr.RecipeFirings);
        Assert.Equal([0, 1], tr.Snapshots[1].States[0].Vec![0]);
        Assert.Contains(tr.RecipeDetails, d => d.Recipe == 1 && d.Kind == VesselRecipePressureKind.InputShort);

        // A bird (pipe 0 to the outside) takes the flour first: the mixer is contested, not short.
        var bird = P("V 5\nT 2\nM #2\nC 4 1,2\nC 4 0,0\nC *\nP 0-2 1 #0\nR 0#0+0#1 -> 1#0\n");
        var tb = VesselPressureRead.Record(bird.Machines, 2);
        Assert.Contains(tb.RecipeDetails, d => d.Tick == 1 && d.Kind == VesselRecipePressureKind.InputContested && d.Cell == 0);
        Assert.Empty(tb.RecipeFirings);
        var shooed = VesselPressureRead.Record(bird.Machines, 2, [new VesselTimedEdit(0, 1, "cut 0")]);
        Assert.Single(shooed.RecipeFirings);
    }

    // ---- signature: flags, events, 128-bit motifs, relabel ----------------------------------------

    [Fact]
    public void Signature_V5FlagsAndEvents_UseTheUpperMotifBits_AndSurviveRelabel()
    {
        var prog = P(Jar("2,0"));
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks);
        Assert.True(sig.Observed);
        Assert.True(sig.Flags.HasFlag(VesselSkeletonFlags.RideAlongCarrier));
        Assert.True(sig.Flags.HasFlag(VesselSkeletonFlags.ViewGate));
        Assert.True(sig.Flags.HasFlag(VesselSkeletonFlags.LocalRecipe));
        Assert.True(sig.HasMotif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed));
        Assert.True(VesselSkeletonSignature.Bit(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed) >= 64);
        Assert.False(sig.HasMotif(VesselSkeletonEvent.Transformed, VesselSkeletonEvent.Carried));

        var onsets = VesselSkeleton.Onsets(VesselReadings.Observe(prog.Machines, prog.Ticks, [VesselIntervention.Factual]).Context.Case(VesselIntervention.Factual));
        Assert.Contains(onsets, o => o.Kind == VesselSkeletonEvent.Occluded && o.Tick == 1);

        var projection = VesselSkeleton.Project(new VesselThen(
            new VesselOccursIn(new VesselInRegion(new VesselCellAt(0, 2), new VesselCellAt(0, 1)), new VesselTickWindow(1, 4)),
            new VesselOccursIn(new VesselRecipeFired(0, 0), new VesselTickWindow(1, 4))));
        Assert.True(sig.Satisfies(projection));

        Assert.True(VesselVerifier.RelabelCheck(prog.Ticks, [.. prog.Machines]));
        Assert.True(VesselVerifier.RelabelCheck(4, [.. P(MovingHouse).Machines]));
    }

    [Fact]
    public void V5Text_RoundTrips_EveryNewLine()
    {
        var prog = P(Jar("3,0"));
        var written = VesselText.Write(prog.Machines, prog.Ticks);
        Assert.StartsWith("V 5\n", written);
        foreach (var line in new[] { "C 3 3,0 ^1\n", "L in 2 1\n", "R 2#0 -> 2#1:2 ?L0:+\n", "L z0 0\n", "R 2#0 -> 3#0 ?L1:+\n", "K 0.0 ?L0:+\n" })
            Assert.Contains(line, written);
        var again = P(written);
        Assert.Equal(written, VesselText.Write(again.Machines, again.Ticks));
    }
}
