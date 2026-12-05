using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite M4a-W: three reproducible empirical wall probes on FROZEN Core V4. Each test builds the best-effort V4
/// emulation and pins down exactly which invariant it cannot honour. Passing = the wall is witnessed.</summary>
public sealed class VesselM4aWallProbeTests
{
    private static VesselTimedEdit E(string edit, int tick = 0, int machine = 0) => new(machine, tick, edit);
    private static VesselIntervention I(params VesselTimedEdit[] edits) => new(edits);

    private static VesselCaseObservation Observe(IReadOnlyList<VesselMachine> world, int ticks, VesselIntervention iv)
    {
        var (_, ctx, cert) = VesselReadings.Observe(world, ticks, [iv]);
        Assert.True(cert.CallerUntouched);
        var obs = ctx.Case(iv);
        Assert.True(obs.Executed);
        return obs;
    }

    // ------------------------------------------------------------------ W1 moving tray with nested cups

    private static IReadOnlyList<VesselMachine> TrayAsCells(int cups, int width) => VesselParser.Parse($"""
        T 6
        M
        C 8 F [{string.Join(",", Enumerable.Range(1, cups))}]
        C 8 F []
        C 8 F []
        P~ 0-1 {width}
        """).Machines; // c0 tray-in-hall, c1 tray-in-kitchen, c2 kitchen table; the "move" is spare pipe 0, recruited at @2

    [Fact]
    public void W1a_TransferEmulation_CostsOneCrossingPerCarriedItem_AndCanHalfMove()
    {
        foreach (var cups in new[] { 1, 2, 4 })
        {
            var obs = Observe(TrayAsCells(cups, width: 8), 6, I(E("recruit 0", tick: 2)));
            var descendantCrossings = obs.UnitTransfers.Count(u => u.SrcParcelId > 0);
            // ride-along invariant requires ZERO descendant crossings for a container move; V4 needs O(contents)
            Assert.Equal(cups, descendantCrossings);
            // and every carried cup's history now claims it crossed pipe 0 itself
            Assert.All(Enumerable.Range(1, cups), id => Assert.Contains(obs.UnitTransfers, u => u.SrcParcelId == id && u.Pipe == 0));
        }

        // with a narrow "move" the tray is in two rooms at once: there is no single tray location
        var narrow = Observe(TrayAsCells(2, width: 1), 6, I(E("recruit 0", tick: 2)));
        Assert.Equal(VesselUnknownCause.None, narrow.Count(2, 0, 0, null, out var hall));
        Assert.Equal(VesselUnknownCause.None, narrow.Count(2, 0, 1, null, out var kitchen));
        Assert.True(hall > 0 && kitchen > 0);

        // an EMPTY tray moved leaves no trace at all: its motion is unobservable in V4
        var empty = VesselParser.Parse("""
            T 6
            M
            C 8 F []
            C 8 F []
            P~ 0-1 8
            """).Machines;
        var emptyObs = Observe(empty, 6, I(E("recruit 0", tick: 2)));
        Assert.Empty(emptyObs.Transfers);
    }

    [Fact]
    public void W1b_TokenEmulation_MovesTheTrayButLeavesTheCupsBehind()
    {
        // c0 hall floor holds tray token #9; c1 kitchen floor; c2 tray surface holding cups #1 #2 (no relation to rooms)
        var world = VesselParser.Parse("""
            T 6
            M
            C 4 F [9]
            C 4 F []
            C 4 F [1,2]
            P~ 0-1 1
            """).Machines;
        var move = I(E("recruit 0", tick: 2));
        var obs = Observe(world, 6, move);
        Assert.Contains(obs.UnitTransfers, u => u.SrcParcelId == 9);
        Assert.DoesNotContain(obs.UnitTransfers, u => u.SrcParcelId is 1 or 2); // zero cup crossings ...

        // ... but nothing ties the cups to the tray's place: "cup 1 is in the kitchen" is not even expressible as a
        // location — the cups' cell never changes, so any fixed reading answers the same before and after the move
        var cupOnTrayBefore = VesselReadings.Evaluate(world, 6, new VesselHoldsAt(new VesselTrackedIn(0, 2, 1), 1, move)).Result;
        var cupOnTrayAfter = VesselReadings.Evaluate(world, 6, new VesselHoldsAt(new VesselTrackedIn(0, 2, 1), 6, move)).Result;
        var trayInKitchen = VesselReadings.Evaluate(world, 6, new VesselHoldsAt(new VesselTrackedIn(0, 1, 9), 6, move)).Result;
        Assert.Equal(VesselTruth.Met, cupOnTrayBefore.Truth);
        Assert.Equal(VesselTruth.Met, cupOnTrayAfter.Truth);
        Assert.Equal(VesselTruth.Met, trayInKitchen.Truth);
        var cupInKitchen = VesselReadings.Evaluate(world, 6, new VesselHoldsAt(new VesselTrackedIn(0, 1, 1), 6, move)).Result;
        Assert.Equal(VesselTruth.Unmet, cupInKitchen.Truth); // the cup did not come along
    }

    [Fact]
    public void W1c_EveryCupCurrentlyInTheRoom_OnlyExistsAsAFixedAuthoredList()
    {
        // kitchen = {c1 tray-in-kitchen}; cup #7 is later put on the kitchen table c2 by a probe-added pipe from c3
        var world = VesselParser.Parse("""
            T 6
            M
            C 8 F [1,2]
            C 8 F []
            C 8 F []
            C 8 F [7]
            P~ 0-1 8
            P~ 3-2 1
            """).Machines;
        var trayMoved = I(E("recruit 0", tick: 1));
        var trayMovedPlusNewCup = I(E("recruit 0", tick: 1), E("recruit 1", tick: 3));
        VesselReading EveryCupInKitchenOnTray(VesselIntervention iv) => new VesselAllOf(
        [
            new VesselHoldsAt(new VesselTrackedIn(0, 1, 1), 6, iv),
            new VesselHoldsAt(new VesselTrackedIn(0, 1, 2), 6, iv)
        ]);
        var a = VesselReadings.Evaluate(world, 6, EveryCupInKitchenOnTray(trayMoved)).Result;
        var b = VesselReadings.Evaluate(world, 6, EveryCupInKitchenOnTray(trayMovedPlusNewCup)).Result;
        // The membership of "the kitchen" changed (cup #7 arrived) but the quantifier cannot notice: its domain is the
        // author's fixed list. A dynamic "every X currently in region R" needs region membership the kernel lacks.
        Assert.Equal(VesselTruth.Met, a.Truth);
        Assert.Equal(VesselTruth.Met, b.Truth);
        var obsB = Observe(world, 6, trayMovedPlusNewCup);
        Assert.Equal(VesselUnknownCause.None, obsB.TrackedParcels(6, 0, 2, out var tableCups));
        Assert.Contains(tableCups, p => p.Id == 7);
    }

    // ------------------------------------------------------------------ W2 two readers, one screen

    // m0 target: c0 fills from c1; gauge L0 (n0 vs 2) is exported on lane 0. m1 Alice and m2 Bob both read it.
    // m3 is the screen (a full cell standing "between" Alice and the target). m4 is a relay that re-exports its socket.
    private const string Readers = """
        T 6
        M
        C 5 0
        C 9 9
        P 1-0 1
        L n0 2
        O L0
        M
        K 0.0
        M
        K 0.0
        M
        C 1 1
        M
        K 0.0
        O K0
        """;

    private static int Word(VesselCaseObservation obs, int t, int m)
    {
        Assert.Equal(VesselUnknownCause.None, obs.SocketWord(t, m, 0, out var w));
        return w;
    }

    [Fact]
    public void W2a_AScreenCellCannotBlindOnlyAlice_SocketsHaveNoMaterialPath()
    {
        var world = VesselParser.Parse(Readers).Machines;
        var screened = Observe(world, 6, VesselIntervention.Factual);
        var unscreened = Observe(world, 6, I(E("fill 0 0", machine: 3)));
        var bobWords = new HashSet<int>();
        for (var t = 1; t <= 6; t++)
        {
            Assert.Equal(Word(screened, t, 2), Word(screened, t, 1));       // Alice reads exactly what Bob reads
            Assert.Equal(Word(unscreened, t, 1), Word(screened, t, 1));     // the screen changes nothing for Alice
            Assert.NotEqual(VesselWords.AllMask, Word(screened, t, 1));     // Alice is never unread while Bob reads
            bobWords.Add(Word(screened, t, 2));
        }
        Assert.True(bobWords.Count >= 2); // Bob sees live updates
    }

    [Fact]
    public void W2b_RelayOrProducerUnreadness_BlindsBothOrNeither_OnlyAHostEditBlindsOne()
    {
        // (1) relaying through m4 just delays Alice by one tick; still never unread
        var world = VesselParser.Parse(Readers).Machines;
        var relayed = Observe(world, 6, I(E("plug K0 4.0", machine: 1)));
        for (var t = 2; t <= 6; t++)
        {
            Assert.Equal(Word(relayed, t - 1, 2), Word(relayed, t, 1));
            Assert.NotEqual(VesselWords.AllMask, Word(relayed, t, 1));
        }

        // (2) an unread producer (gauge on an exterior count) blinds Bob too
        var blindProducer = VesselParser.Parse(Readers.Replace("L n0 2", "L n2 2").Replace("C 9 9\n", "C 9 9\nC *\n")).Machines;
        var both = Observe(blindProducer, 6, VesselIntervention.Factual);
        for (var t = 1; t <= 6; t++)
        {
            Assert.Equal(VesselWords.AllMask, Word(both, t, 1));
            Assert.Equal(VesselWords.AllMask, Word(both, t, 2));
        }

        // (3) the only way to blind Alice alone is a HOST edit unplugging her socket — not world dynamics, and it
        // ignores the screen entirely (it fires whether or not the screen cell holds anything)
        var unplugged = Observe(world, 6, I(E("plug K0 ?", tick: 3, machine: 1), E("fill 0 0", machine: 3)));
        Assert.Equal(VesselUnknownCause.OpenSlot, unplugged.SocketWord(4, 1, 0, out _));
        Assert.NotEqual(VesselWords.AllMask, Word(unplugged, 4, 2));

        // (4) Agy's gated-relay wall: gating a material copy into Alice's gauge cell by screen==0 degrades
        //     Alice's occlusion into a DEFINITE FALSE ZERO (Unmet / At), NEVER Unread (AllMask / Unknown)!
        var gatedRelayWorld = VesselParser.Parse("""
            T 5
            M
            C 5 0
            C 5 5
            P 1-0 1
            L n0 0
            O c0 L0
            M
            C 1 1
            C 5 0
            C 0.0
            P 2-1 1 ?L0:0
            L n0 0
            L n1 0
            """).Machines;
        // M1.c0 is the screen (1 = raised), blocking M1's copy pipe into M1.c1; M0.c0 has stock > 0 at t=3,
        // yet M1's local reading of M1.c1 reports DEFINITE ZERO (Met for max:0), violating unseen != zero!
        var falseZero = VesselReadings.Evaluate(gatedRelayWorld, 5, new VesselAllOf(
        [
            new VesselHoldsAt(new VesselCountIn(0, 0, Min: 1), 3),
            new VesselHoldsAt(new VesselCountIn(1, 1, Max: 0), 3)
        ])).Result;
        Assert.Equal(VesselTruth.Met, falseZero.Truth);
    }

    // ------------------------------------------------------------------ W3 dough mixer / freezing water expands

    /// <summary>Units carried by each mixer pipe over the run: (flour consumed, water consumed, dough produced).</summary>
    private static (int Flour, int Water, int Dough) Ledger(VesselCaseObservation obs) =>
        (obs.Transfers.Where(x => x.Pipe == 1).Sum(x => x.Amount),
         obs.Transfers.Where(x => x.Pipe == 2).Sum(x => x.Amount),
         obs.Transfers.Where(x => x.Pipe == 3).Sum(x => x.Amount));

    // c0 flour (2), c1 water (3), c2 dough (cap 2), c3 exterior sink, c4 exterior source.
    // Pipe 0 is a rival consumer (a bird pecking flour) recruited by probe. Pipes 1/2/3 are the mixer: flour out, water out,
    // dough in — best effort coupling: every mixer pipe is gated on flour present (L0), water present (L1), dough room left (L2).
    private const string Mixer = """
        T 6
        M
        C 3 2
        C 3 3
        C 2 0
        C *
        C *
        P~ 0-3 1
        P 0-3 1 ?L0:+ ?L1:+ ?L2:+
        P 1-3 1 ?L0:+ ?L1:+ ?L2:+
        P 4-2 1 ?L0:+ ?L1:+ ?L2:+
        L n0 0
        L n1 0
        L m2 0
        """;

    [Fact]
    public void W3a_DoughRecipe_HalfCompletes_WhenAnInputIsWithheldOrRaced()
    {
        var mixer = VesselParser.Parse(Mixer).Machines;

        // undisturbed, the gated emulation happens to balance: 2 flour + 2 water -> 2 dough
        Assert.Equal((2, 2, 2), Ledger(Observe(mixer, 6, VesselIntervention.Factual)));

        // withhold the water mid-run: gates read LAST tick's gauges, so in tick 2 flour is consumed and dough is
        // produced while no water is consumed -> dough made from flour alone (half-completed conversion)
        var withheld = Ledger(Observe(mixer, 6, I(E("fill 1 0", tick: 2))));
        Assert.Equal((2, 1, 2), withheld);

        // a rival consumer races the mixer for the last flour and wins the arbitration: the mixer's flour pipe is
        // starved (SourceContested) while its water and dough pipes still fire -> dough made from water alone
        var raced = Observe(mixer, 6, I(E("recruit 0", tick: 2)));
        Assert.Equal((1, 2, 2), Ledger(raced));
        Assert.Contains(raced.Events, e => e.Tick == 2 && e.Pipe == 1 && e.Kind == VesselPressureKind.SourceContested);
    }

    [Fact]
    public void W3b_FreezingExpands_OneWaterToTwoIce_BreaksRatioWhenIceRoomRunsShort()
    {
        // c0 water (3), c1 ice (cap 3), c2 sink, c3 source. Recipe: 1 water -> 2 ice.
        var freezer = VesselParser.Parse("""
            T 4
            M
            C 3 3
            C 3 0
            C *
            C *
            P 0-2 1
            P 3-1 2
            """).Machines;
        var obs = Observe(freezer, 4, VesselIntervention.Factual);
        var waterGone = obs.Transfers.Where(x => x.SrcOwnerCell == 0).Sum(x => x.Amount);
        var iceMade = obs.Transfers.Where(x => x.DstOwnerCell == 1).Sum(x => x.Amount);
        Assert.NotEqual(2 * waterGone, iceMade); // the 1:2 ratio cannot be held atomically

        // withholding the water entirely still "produces ice": the two halves are not coupled at all
        var dry = Observe(freezer, 4, I(E("fill 0 0")));
        Assert.Equal(0, dry.Transfers.Where(x => x.SrcOwnerCell == 0).Sum(x => x.Amount));
        Assert.True(dry.Transfers.Where(x => x.DstOwnerCell == 1).Sum(x => x.Amount) > 0);
    }
}
