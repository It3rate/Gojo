using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.Encoding.Core.Tests;

/// <summary>Standalone Core VESSEL-5 suite: ride-along holds (containment, hold-at-rest, depth, erasure),
/// socket view gates (occlusion as state and witness), and atomic local Bag recipes (phase-start budget,
/// fair rotor, structured pressure, per-kind accounting), plus the shared PreTick and edit-effect hooks.</summary>
public sealed class VesselV5CoreTests
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);

    private static int Word(VesselPressureTrace tr, int tick, int machine, int mark) => tr.Snapshots[tick].States[machine].L[mark];

    private static int Plus => VesselWords.Bit(VesselWords.After);
    private static int Minus => VesselWords.Bit(VesselWords.Before);

    // ---- W1: ride-along holds ------------------------------------------------------

    private const string Tray = """
        V 5
        T 2
        M
        C 2 F [1]
        C 2 F []
        C 3 2 ^1
        P 0-1 1
        L in 2 1
        L in 2 0
        """;

    [Fact]
    public void V5_1_Hold_RoundTrips_AndWritesV5Only_WhenUsed()
    {
        var prog = P(Tray);
        Assert.Equal(1, prog.Machines[0].Holds[2]);
        Assert.False(prog.Machines[0].IsPlainV3);
        var written = VesselText.Write(prog.Machines, prog.Ticks);
        Assert.StartsWith("V 5\n", written);
        Assert.Contains("C 3 2 ^1\n", written);
        Assert.Contains("L in 2 1\n", written);
        var again = P(written);
        Assert.Equal(written, VesselText.Write(again.Machines, again.Ticks));

        var v4 = P("V 4\nT 1\nM #2\nC 4 F [1#0]\nC 4 F []\nP 0-1 1\n");
        Assert.StartsWith("V 4\n", VesselText.Write(v4.Machines, v4.Ticks));
    }

    [Fact]
    public void V5_2_MovingCarrier_MovesItsHold_WithoutAnyContentTransfer()
    {
        var prog = P(Tray);
        var tr = VesselPressureRead.Record(prog.Machines, 2);
        Assert.Empty(tr.StructuralRefusals);
        Assert.Equal(Minus, Word(tr, 0, 0, 0));
        Assert.Equal(Plus, Word(tr, 0, 0, 1));
        Assert.Equal(Plus, Word(tr, 1, 0, 0));
        Assert.Equal(Minus, Word(tr, 1, 0, 1));

        // Carrying is one unit transfer; the two cups in the hold never cross a pipe.
        var t1 = tr.UnitTransfers.Where(u => u.Tick == 1).ToList();
        Assert.Single(t1);
        Assert.Equal(1, t1[0].SrcParcelId);
        Assert.Equal(2, tr.Snapshots[2].States[0].N[2]);

        var snap = tr.Snapshots[1];
        Assert.Equal([(0, 1)], VesselContainment.Chain(snap, 0, 2)!);
        Assert.True(VesselContainment.InRegion(snap, 0, 2, 0, 1));
        Assert.False(VesselContainment.InRegion(snap, 0, 2, 0, 0));
        Assert.Contains((0, 2), VesselContainment.Members(snap, 0, 1));
        Assert.Equal(1, snap.Topology[0].Holds[2]);
    }

    [Fact]
    public void V5_3_HoldAtRest_RefusesPuttingIntoAMovingContainer_AndPreventsCycles()
    {
        // Box #1 (cell 0, interior cell 2) moves 0->1 while tray #2 (cell 3) is offered into the box's interior.
        var prog = P("""
            V 5
            T 3
            M
            C 1 F [1]
            C 1 F []
            C 2 F [] ^1
            C 1 F [2]
            C 2 0 ^2
            P 0-1 1
            P 3-2 1
            """);
        var tr = VesselPressureRead.Record(prog.Machines, 3);
        Assert.Empty(tr.StructuralRefusals);
        Assert.Contains(tr.IdentityDetails, d => d.Tick == 1 && d.Kind == VesselIdPressureKind.HoldInMotion && d.BlockingParcelId == 2);
        Assert.DoesNotContain(tr.UnitTransfers, u => u.Tick == 1 && u.SrcParcelId == 2);
        Assert.Contains(tr.UnitTransfers, u => u.Tick == 2 && u.SrcParcelId == 2);
        Assert.Equal([2], tr.Snapshots[2].States[0].Parcels![2].Select(p => p.Id));

        // A box offered into a tray that rides inside that same box is held (it would close a cycle).
        var cyc = P("""
            V 5
            T 2
            M
            C 1 F [1]
            C 1 F [2] ^1
            C 1 F [] ^2
            P 0-2 1
            """);
        var ctr = VesselPressureRead.Record(cyc.Machines, 2);
        Assert.Empty(ctr.StructuralRefusals);
        Assert.Contains(ctr.IdentityDetails, d => d.Kind == VesselIdPressureKind.HoldInMotion && d.BlockingParcelId == 1);
        Assert.DoesNotContain(ctr.UnitTransfers, u => u.SrcParcelId == 1);
    }

    [Fact]
    public void V5_4_Carriers_NeverEnterIdentityErasingCells()
    {
        var prog = P("""
            V 5
            T 2
            M
            C 1 F [1]
            C 3 0
            C 2 0 ^1
            P 0-1 1
            """);
        var tr = VesselPressureRead.Record(prog.Machines, 2);
        Assert.Contains(tr.IdentityDetails, d => d.Kind == VesselIdPressureKind.CarrierErasureHeld && d.BlockingParcelId == 1);
        Assert.Empty(tr.UnitTransfers);
    }

    [Fact]
    public void V5_5_StructuralHoldRefusals_AreData()
    {
        static VesselStructuralRefusalKind First(string text) => VesselParser.TryParse(text).Refusals[0].Kind;

        Assert.Equal(VesselStructuralRefusalKind.UnknownCarrier, First("V 5\nT 1\nM\nC 1 F []\nC 2 0 ^7\n"));
        Assert.Equal(VesselStructuralRefusalKind.InvalidHold, First("V 5\nT 1\nM\nC 1 F [1]\nC * ^1\n"));
        Assert.Equal(VesselStructuralRefusalKind.CarrierCycle, First("V 5\nT 1\nM\nC 1 F [1] ^2\nC 1 F [2] ^1\n"));

        // Ten nested carriers: cell i holds parcel i+1 and rides on parcel i.
        var lines = new List<string> { "V 5", "T 1", "M", "C 1 F [1]" };
        for (var i = 1; i <= 9; i++)
            lines.Add($"C 1 F [{i + 1}] ^{i}");
        Assert.Equal(VesselStructuralRefusalKind.ContainmentDepth, First(string.Join("\n", lines) + "\n"));
    }

    [Fact]
    public void V5_6_HoldEdits_AreTransactional_AndClassifiedAsContainment()
    {
        var m = P("V 5\nT 1\nM\nC 1 F [1]\nC 2 0\n").Machines[0];
        Assert.False(VesselEdits.TryApply(m, "hold 1 9", out _, out var why, scope: [m], machineIndex: 0));
        Assert.Equal(VesselStructuralRefusalKind.UnknownCarrier, why);
        Assert.Empty(m.Holds);
        Assert.True(VesselEdits.TryApply(m, "hold 1 1", out _, out _, scope: [m], machineIndex: 0));
        Assert.Equal(1, m.Holds[1]);
        Assert.True(VesselEdits.TryApply(m, "hold 1 -", out _, out _, scope: [m], machineIndex: 0));
        Assert.Empty(m.Holds);
        Assert.Equal(VesselEditEffect.Containment, VesselEdits.ClassifyEdit("hold 1 1"));
    }

    [Fact]
    public void V5_7_StitchRebase_RenamesHoldCarriers_WithTheirParcels()
    {
        var a = P("V 5\nT 1\nM\nC 1 F [5]\nC 2 0 ^5\n").Machines[0];
        var b = P("V 5\nT 1\nM\nC 1 F [5]\nC 2 0 ^5\n").Machines[0];
        var res = VesselStitch.StitchWithRebase([a, b], []);
        Assert.True(res.Ok);
        var ms = res.Machines;
        Assert.Equal(res.OldToNewParcelIds![0][5], ms[0].Holds[1]);
        Assert.Equal(res.OldToNewParcelIds![1][5], ms[1].Holds[1]);
        Assert.NotEqual(ms[0].Holds[1], ms[1].Holds[1]);
        Assert.Empty(VesselMachine.ValidateWorld(ms));
    }

    // ---- W2: view gates ----------------------------------------------------------------

    private const string Curtain = """
        V 5
        T 3
        M
        C 4 2
        L n0 1
        O L0
        M
        C 3 3
        C 3 0
        P 0-1 1
        L n0 1
        K 0.0 ?L0:+
        """;

    [Fact]
    public void V5_8_ViewGate_OccludesSocket_AsStateAndWitness()
    {
        var prog = P(Curtain);
        var tr = VesselPressureRead.Record(prog.Machines, 3);
        Assert.Empty(tr.StructuralRefusals);
        Assert.NotEqual(VesselWords.AllMask, tr.Snapshots[0].States[1].K[0]);
        Assert.False(tr.Snapshots[0].States[1].IsSocketOccluded(0));
        Assert.Equal(VesselWords.AllMask, tr.Snapshots[2].States[1].K[0]);
        Assert.True(tr.Snapshots[2].States[1].IsSocketOccluded(0));
        var d = Assert.Single(tr.ViewDetails, v => v.Tick == 2);
        Assert.Equal((1, 0, 0, 0), (d.ObserverMachine, d.Socket, d.PeerMachine, d.PeerLane));
        Assert.False(d.GateUnread);

        var written = VesselText.Write(prog.Machines, prog.Ticks);
        Assert.Contains("K 0.0 ?L0:+\n", written);
    }

    [Fact]
    public void V5_9_UncertainGateOnUnreadOperand_ClosesTheView()
    {
        var prog = P("""
            V 5
            T 1
            M
            C 4 2
            L n0 1
            O L0
            M
            C 3 3
            K 0.0 ?K1~+
            K ?
            """);
        var tr = VesselPressureRead.Record(prog.Machines, 1);
        Assert.True(tr.Snapshots[1].States[1].IsSocketOccluded(0));
        Assert.Contains(tr.ViewDetails, v => v.GateUnread && v.Socket == 0);

        var bad = VesselParser.TryParse("V 5\nT 1\nM\nC 1 0\nK ? ?L4:+\n");
        Assert.Equal(VesselStructuralRefusalKind.InvalidViewGate, bad.Refusals[0].Kind);
    }

    [Fact]
    public void V5_10_ViewEdits_AreClassifiedViewWiring_AndValidated()
    {
        var prog = P(Curtain);
        var m1 = prog.Machines[1];
        Assert.True(VesselEdits.TryApply(m1, "ungate K0", out _, out _, scope: prog.Machines, machineIndex: 1));
        Assert.Empty(m1.SocketGates);
        Assert.False(VesselEdits.TryApply(m1, "gate K0 c0:+", out _, out var why, scope: prog.Machines, machineIndex: 1));
        Assert.Equal(VesselStructuralRefusalKind.InvalidViewGate, why);
        Assert.True(VesselEdits.TryApply(m1, "gate K0 L0:+", out _, out _, scope: prog.Machines, machineIndex: 1));
        Assert.Single(m1.SocketGates[0]);
        Assert.Equal(VesselEditEffect.View | VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("gate K0 L0:+"));
        Assert.Equal(VesselEditEffect.View | VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("ungate K0"));
        Assert.Equal(VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("gate 0 L0:+"));
    }

    // ---- W3: local recipes ---------------------------------------------------------------

    [Fact]
    public void V5_11_Recipe_FiresAtomically_UpToWidth_ThenReportsInputShort()
    {
        var prog = P("""
            V 5
            T 3
            M #2
            C 6 2,2
            C 4 0,0
            R 0#0+0#1 -> 1#0 2
            L x0 1
            """);
        var tr = VesselPressureRead.Record(prog.Machines, 3);
        Assert.Empty(tr.StructuralRefusals);
        var f = Assert.Single(tr.RecipeFirings);
        Assert.Equal((1, 0, 0, 2), (f.Tick, f.Machine, f.Recipe, f.Batches));
        Assert.Equal([0, 0], tr.Snapshots[1].States[0].Vec![0]);
        Assert.Equal([2, 0], tr.Snapshots[1].States[0].Vec![1]);
        Assert.Equal(2, tr.Snapshots[1].States[0].X[0]);
        Assert.Equal(Plus, Word(tr, 1, 0, 0));
        Assert.Contains(tr.RecipeDetails, d => d.Tick == 2 && d.Kind == VesselRecipePressureKind.InputShort && d.Amount == 1);
        Assert.Equal(0, tr.Snapshots[2].States[0].X[0]);

        var written = VesselText.Write(prog.Machines, prog.Ticks);
        Assert.Contains("R 0#0+0#1 -> 1#0 2\n", written);
    }

    [Fact]
    public void V5_12_Recipe_RoomShort_SetsZ_AndExpansionNeedsNetRoomOnly()
    {
        var full = P("V 5\nT 1\nM #2\nC 1 1,0\nR 0#0 -> 0#1:2\n");
        var tr = VesselPressureRead.Record(full.Machines, 1);
        Assert.Empty(tr.RecipeFirings);
        Assert.Contains(tr.RecipeDetails, d => d.Kind == VesselRecipePressureKind.RoomShort && d.Amount == 1 && d.Cell == 0);
        Assert.Equal(1, tr.Snapshots[1].States[0].Z[0]);

        var room = P("V 5\nT 1\nM #2\nC 2 1,0\nR 0#0 -> 0#1:2\n");
        var tr2 = VesselPressureRead.Record(room.Machines, 1);
        Assert.Single(tr2.RecipeFirings);
        Assert.Equal([0, 2], tr2.Snapshots[1].States[0].Vec![0]);
        Assert.Equal(0, tr2.Snapshots[1].States[0].Z[0]);
    }

    [Fact]
    public void V5_13_Recipe_InputContestedByPipe_AndRivalRecipesRotateFairly()
    {
        var contested = P("V 5\nT 1\nM\nC 2 1\nC 2 0\nC 2 0\nP 0-2 1\nR 0 -> 1\n");
        var tr = VesselPressureRead.Record(contested.Machines, 1);
        Assert.Empty(tr.RecipeFirings);
        Assert.Contains(tr.RecipeDetails, d => d.Kind == VesselRecipePressureKind.InputContested);

        // One unit of fresh stock per tick, two rival recipes: the rotor alternates the winner.
        var rivals = P("V 5\nT 4\nM\nC *\nC 9 0\nC 9 0\nC 9 0\nP 0-1 1\nR 1 -> 2\nR 1 -> 3\n");
        var tr2 = VesselPressureRead.Record(rivals.Machines, 4);
        var byTick = tr2.RecipeFirings.GroupBy(f => f.Tick).ToDictionary(g => g.Key, g => g.Single().Recipe);
        Assert.Equal([0, 1, 0, 1], Enumerable.Range(1, 4).Select(t => byTick[t]));
    }

    [Fact]
    public void V5_14_RecipeGates_Spares_AndRefusals()
    {
        var gated = P("V 5\nT 2\nM\nC 4 2\nC 4 0\nR 0 -> 1 ?L0:+\nL n1 0\n");
        var tr = VesselPressureRead.Record(gated.Machines, 2);
        Assert.Contains(tr.RecipeDetails, d => d.Tick == 1 && d.Kind == VesselRecipePressureKind.GateClosed && d.GateIndex == 0);
        Assert.Empty(tr.RecipeFirings);

        var spare = P("V 5\nT 2\nM\nC 4 2\nC 4 0\nR~ 0 -> 1 ^L0:+\nL n0 1\n");
        var ts = VesselPressureRead.Record(spare.Machines, 2);
        Assert.Contains(ts.RecipeFirings, f => f.Tick == 1);

        static VesselStructuralRefusalKind First(string text) => VesselParser.TryParse(text).Refusals[0].Kind;
        Assert.Equal(VesselStructuralRefusalKind.RecipeOnOrdered, First("V 5\nT 1\nM\nC 2 F [1]\nC 2 0\nR 0 -> 1\n"));
        Assert.Equal(VesselStructuralRefusalKind.RecipeExteriorRefused, First("V 5\nT 1\nM\nC *\nC 2 0\nR 0 -> 1\n"));
        Assert.Equal(VesselStructuralRefusalKind.RecipeOnProxy, First("V 5\nT 1\nM\nC ?\nC 2 0\nR 0 -> 1\n"));
        Assert.Equal(VesselStructuralRefusalKind.InvalidRecipe, First("V 5\nT 1\nM #2\nC 2 0,0\nR 0 -> 0#1\n"));
    }

    [Fact]
    public void V5_15_RecipeEdits_ActuationWiringLaw()
    {
        var m = P("V 5\nT 1\nM\nC 4 2\nC 4 0\nR~ 0 -> 1 ^L0:+\nL n0 9\n").Machines[0];
        Assert.False(m.Recipes[0].Active);
        Assert.True(VesselEdits.TryApply(m, "recruit R0", out _));
        Assert.True(m.Recipes[0].Active);
        Assert.True(VesselEdits.TryApply(m, "width R0 3", out _));
        Assert.Equal(3, m.Recipes[0].Width);
        Assert.True(VesselEdits.TryApply(m, "recipe 1 -> 0", out _));
        Assert.Equal(2, m.Recipes.Count);
        Assert.True(VesselEdits.TryApply(m, "cut R1", out _));
        Assert.False(m.Recipes[1].Active);
        Assert.False(VesselEdits.TryApply(m, "width R0 0", out _));
        Assert.Equal(VesselEditEffect.Actuation, VesselEdits.ClassifyEdit("recruit R0"));
        Assert.Equal(VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("width R0 2"));
        Assert.Equal(VesselEditEffect.Law, VesselEdits.ClassifyEdit("recipe 0 -> 1"));
        Assert.Equal(VesselEditEffect.Law, VesselEdits.ClassifyEdit("spare R 0 -> 1 ^L0:+"));
    }

    // ---- shared hooks --------------------------------------------------------------------

    [Fact]
    public void V5_16_PreTickSnapshots_AreSparse_AndShowTheEditedFrame()
    {
        var prog = P("V 4\nT 3\nM\nC 4 0\nC 4 0\nP 0-1 1\n");
        var tr = VesselPressureRead.Record(prog.Machines, 3, [new VesselTimedEdit(0, 2, "fill 0 3")]);
        Assert.Equal([2], tr.PreTickSnapshots.Keys);
        Assert.Equal(3, tr.PreTickSnapshots[2].States[0].N[0]);
        Assert.Equal(0, tr.Snapshots[1].States[0].N[0]);
        Assert.Equal(2, tr.Snapshots[2].States[0].N[0]);
    }

    [Fact]
    public void V5_17_ClassifyEdit_CoversV4Verbs()
    {
        Assert.Equal(VesselEditEffect.Stock, VesselEdits.ClassifyEdit("fill 0 3"));
        Assert.Equal(VesselEditEffect.Law, VesselEdits.ClassifyEdit("cap 0 3"));
        Assert.Equal(VesselEditEffect.Stock | VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("cell *"));
        Assert.Equal(VesselEditEffect.Stock | VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("cell 4 2"));
        Assert.Equal(VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("cell 4 0"));
        Assert.Equal(VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("cell 0.1"));
        Assert.Equal(VesselEditEffect.Actuation, VesselEdits.ClassifyEdit("plug 0 1.0"));
        Assert.Equal(VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("add 0-1 1"));
        Assert.Equal(VesselEditEffect.None, VesselEdits.ClassifyEdit("frobnicate 1"));
        Assert.Equal(VesselEditEffect.None, VesselEdits.ClassifyEdit(""));
    }

    [Fact]
    public void V5_18_RelabelAndReorient_PreserveV5Behavior()
    {
        var prog = P(Tray);
        Assert.True(VesselVerifier.RelabelCheck(prog.Ticks, [.. prog.Machines]));
        var rec = P("V 5\nT 3\nM #2\nC 6 2,2\nC 4 0,0\nR 0#0+0#1 -> 1#0 2\n");
        Assert.True(VesselVerifier.RelabelCheck(rec.Ticks, [.. rec.Machines]));
    }

    [Fact]
    public void V5_19_DepthGuard_HoldsACarrierWhoseSubtreeWouldNestTooDeep()
    {
        // Cells 0..8 form an 8-deep hold chain (cell i rides on parcel i, which sits in cell i-1); cell 8 is empty at depth 8.
        // Carrier #9 (cell 9) has its own hold (cell 10), so it has height 1: arriving in cell 8 would nest at depth 9.
        var lines = new List<string> { "V 5", "T 2", "M", "C 1 F [1]" };
        for (var i = 1; i <= 7; i++)
            lines.Add($"C 1 F [{i + 1}] ^{i}");
        lines.AddRange(["C 1 F [] ^8", "C 1 F [9]", "C 2 0 ^9", "P 9-8 1"]);
        var prog = P(string.Join("\n", lines) + "\n");
        var tr = VesselPressureRead.Record(prog.Machines, 2);
        Assert.Empty(tr.StructuralRefusals);
        Assert.Contains(tr.IdentityDetails, d => d.Tick == 1 && d.Kind == VesselIdPressureKind.ContainmentDepth && d.BlockingParcelId == 9);
        Assert.Empty(tr.UnitTransfers);

        // Without its own hold the same parcel has height 0 and may enter at depth 8.
        var flat = P(string.Join("\n", lines).Replace("C 2 0 ^9", "C 2 0") + "\n");
        var tf = VesselPressureRead.Record(flat.Machines, 2);
        Assert.Contains(tf.UnitTransfers, u => u.SrcParcelId == 9);
    }

    [Fact]
    public void V5_20_PhaseStartBudget_ForbidsSameTickChaining_ButLetsAPipeFeedAnEnabledRecipe()
    {
        // R0 makes dough (cell 1) from flour (cell 0); R1 bakes dough into bread (cell 2). Dough made this tick is not
        // an input to R1 until the next tick, in either declaration order.
        foreach (var text in new[]
        {
            "V 5\nT 2\nM\nC 4 1\nC 4 0\nC 4 0\nR 0 -> 1\nR 1 -> 2\n",
            "V 5\nT 2\nM\nC 4 1\nC 4 0\nC 4 0\nR 1 -> 2\nR 0 -> 1\n"
        })
        {
            var tr = VesselPressureRead.Record(P(text).Machines, 2);
            Assert.Equal([0, 1, 0], tr.Snapshots[1].States[0].N);
            Assert.Equal([0, 0, 1], tr.Snapshots[2].States[0].N);
        }

        // A pipe delivering flour this tick does feed an already-enabled recipe (post-pipe stock).
        var fed = VesselPressureRead.Record(P("V 5\nT 1\nM\nC *\nC 4 0\nC 4 0\nP 0-1 1\nR 1 -> 2\n").Machines, 1);
        Assert.Single(fed.RecipeFirings);
    }

    [Fact]
    public void V5_21_AnObserversScreen_LeavesTheProducerUntouched()
    {
        var gated = P(Curtain);
        var open = P(Curtain.Replace("K 0.0 ?L0:+", "K 0.0"));
        var tg = VesselPressureRead.Record(gated.Machines, 3);
        var to = VesselPressureRead.Record(open.Machines, 3);
        for (var t = 0; t <= 3; t++)
        {
            Assert.Equal(to.Snapshots[t].States[0].N, tg.Snapshots[t].States[0].N);
            Assert.Equal(to.Snapshots[t].States[0].L, tg.Snapshots[t].States[0].L);
            Assert.Equal(to.Snapshots[t].States[1].N, tg.Snapshots[t].States[1].N);
        }
        Assert.Empty(to.ViewDetails);
    }

    [Fact]
    public void V5_22_SocketGatesReadThePreviousFrame_SoSocketOrderDoesNotMatter()
    {
        // The observer's view of the producer (socket A) is gated on a second socket (B) that reads the producer's own
        // gauge. Either declaration order gives the same occlusion story, because a socket gate reads previous-frame K.
        const string producer = "V 5\nT 4\nM\nC 4 2\nC 4 0\nP 0-1 1\nL n0 0\nO L0\n";
        var ab = P(producer + "M\nK 0.0 ?K1:+\nK 0.0\n");
        var ba = P(producer + "M\nK 0.0\nK 0.0 ?K0:+\n");
        var tab = VesselPressureRead.Record(ab.Machines, 4);
        var tba = VesselPressureRead.Record(ba.Machines, 4);
        for (var t = 0; t <= 4; t++)
        {
            Assert.Equal(tab.Snapshots[t].States[1].IsSocketOccluded(0), tba.Snapshots[t].States[1].IsSocketOccluded(1));
            Assert.Equal(tab.Snapshots[t].States[1].K[0], tba.Snapshots[t].States[1].K[1]);
        }
        // The producer's gauge falls at tick 2; the gated socket closes one frame later, at tick 3.
        Assert.False(tab.Snapshots[2].States[1].IsSocketOccluded(0));
        Assert.True(tab.Snapshots[3].States[1].IsSocketOccluded(0));
    }

    // ---- Cross-check regression locks (V5_23 .. V5_29) ----------------------------------------

    [Fact]
    public void V5_23_SpareRecipeEditOnZeroPipeMachine_DoesNotCrash_AndCutRoundTripsWithDistinctRevision()
    {
        var m = P("V 5\nT 2\nM\nC 4 2\nC 4 0\n").Machines[0];
        Assert.True(VesselEdits.TryApply(m, "spare R 0 -> 1", out var why), why);
        Assert.Single(m.Recipes);
        Assert.True(m.Recipes[0].Spare);
        Assert.False(m.Recipes[0].Active);

        // Cut non-spare (R!) vs inactive spare (R~) vs recruited spare (R~ ... +) MUST round-trip and have distinct revisions!
        var baseActive = P("V 5\nT 2\nM\nC 4 2\nC 4 0\nR 0 -> 1\n").Machines;
        var cutCopy = baseActive.Select(x => x.Clone()).ToList();
        Assert.True(VesselEdits.TryApply(cutCopy[0], "cut R0", out _));
        var spareInactive = P("V 5\nT 2\nM\nC 4 2\nC 4 0\nR~ 0 -> 1\n").Machines;
        var spareRecruited = spareInactive.Select(x => x.Clone()).ToList();
        Assert.True(VesselEdits.TryApply(spareRecruited[0], "recruit R0", out _));

        var cutText = VesselText.Write(cutCopy, 2);
        var recText = VesselText.Write(spareRecruited, 2);
        Assert.Contains("R! 0 -> 1\n", cutText);
        Assert.Contains("R~ 0 -> 1 +\n", recText);
        var cutParsed = VesselParser.Parse(cutText).Machines[0].Recipes[0];
        Assert.False(cutParsed.Active);
        Assert.False(cutParsed.Spare);
        var recParsed = VesselParser.Parse(recText).Machines[0].Recipes[0];
        Assert.True(recParsed.Active);
        Assert.True(recParsed.Spare);

        var revCut = VesselProject.WorldRevisionOf(cutCopy, 2, []);
        var revSpare = VesselProject.WorldRevisionOf(spareInactive, 2, []);
        var revRec = VesselProject.WorldRevisionOf(spareRecruited, 2, []);
        Assert.NotEqual(revCut, revSpare);
        Assert.NotEqual(revSpare, revRec);
        Assert.NotEqual(revCut, revRec);

        // Non-spare R with ^trigger MUST be refused!
        var badTrigger = VesselParser.TryParse("V 5\nT 1\nM\nC 2 1\nC 2 0\nL n0 0\nR 0 -> 1 ^L0:+\n");
        Assert.Contains(badTrigger.Refusals, r => r.Kind == VesselStructuralRefusalKind.InvalidRecipe);
    }

    [Fact]
    public void V5_24_LiveUngateK_ClearsKOccluded_AndSocketsAbove31OccludeCleanly()
    {
        // Live ungate K0 removes the last view gate; KOccluded MUST clear immediately and never stick!
        var prog = P("V 5\nT 4\nM\nC 4 2\nL n0 1\nO L0\nM\nC 1 0\nL n0 0\nK 0.0 ?L0:+\n");
        var ungateAt2 = new VesselTimedEdit(1, 2, "ungate K0");
        var tr = VesselPressureRead.Record(prog.Machines, 4, [ungateAt2]);
        Assert.True(tr.Snapshots[1].States[1].IsSocketOccluded(0));
        Assert.False(tr.Snapshots[2].States[1].IsSocketOccluded(0));
        Assert.NotEqual(VesselWords.AllMask, tr.Snapshots[2].States[1].K[0]);

        // Unbounded KOccluded: 40 sockets with view gate on K35 works cleanly (no 31-socket cap or wrap)!
        var sb = new System.Text.StringBuilder("V 5\nT 2\nM\nC 4 2\nL n0 1\nO L0\nM\nC 1 0\nL n0 0\n");
        for (var j = 0; j < 40; j++)
            sb.Append(j == 35 ? "K 0.0 ?L0:+\n" : "K 0.0\n");
        var big = P(sb.ToString());
        var bigTr = VesselPressureRead.Record(big.Machines, 2);
        Assert.Empty(bigTr.StructuralRefusals);
        Assert.True(bigTr.Snapshots[1].States[1].IsSocketOccluded(35));
        Assert.False(bigTr.Snapshots[1].States[1].IsSocketOccluded(3));
        Assert.Equal(VesselWords.AllMask, bigTr.Snapshots[1].States[1].K[35]);
        Assert.NotEqual(VesselWords.AllMask, bigTr.Snapshots[1].States[1].K[3]);
    }

    [Fact]
    public void V5_25_VesselCollapse_VetoesV5Worlds_AndCrossPartStitchResolvesUniqueCarrierOnly()
    {
        // Bag-only V5 recipe machine MUST NOT be marked collapsible to K=1 or Typed!
        var v5Bag = P("V 5\nT 2\nM\nC 4 2\nC 4 0\nR 0 -> 1\n").Machines;
        Assert.False(VesselCollapse.CanCollapseWholeWorldToK1(v5Bag));
        Assert.False(VesselCollapse.CanCollapseWholeWorldToTyped(v5Bag));

        // Two-pass StitchWithRebase: unique cross-part carrier resolves; ambiguous cross-part carrier is refused!
        var m0 = VesselParser.Parse("V 5\nT 2\nM\nC 4 F [42]\n").Machines[0];
        var m1 = new VesselMachine { Cap = [4], InitialN = [1], Holds = { [0] = 42 } };
        var okStitch = VesselStitch.StitchWithRebase([m0, m1], []);
        Assert.True(okStitch.Ok);
        var rebasedCarrier = okStitch.OldToNewParcelIds![0][42];
        Assert.Equal(rebasedCarrier, okStitch.Machines[1].Holds[0]);

        var m0Dup = VesselParser.Parse("V 5\nT 2\nM\nC 4 F [42]\n").Machines[0];
        var m2Dup = VesselParser.Parse("V 5\nT 2\nM\nC 4 F [42]\n").Machines[0];
        var mHold = new VesselMachine { Cap = [4], InitialN = [1], Holds = { [0] = 42 } };
        var ambStitch = VesselStitch.StitchWithRebase([m0Dup, m2Dup, mHold], []);
        Assert.False(ambStitch.Ok);
        Assert.Contains(ambStitch.StructuredRefusals, r => r.Kind == VesselStructuralRefusalKind.UnknownCarrier);
    }

    [Fact]
    public void V5_26_PayableWidthZ_RivalRecipeVsPipeContested_AndDisconnectedScalarUncapped()
    {
        // Width 5 with only 1 unit of water and 0 room -> Z MUST be 1 (payable only), NEVER 5!
        var narrow = P("V 5\nT 2\nM #2\nC 1 1,0\nR 0#0 -> 0#1:2 5\n").Machines;
        var tNarrow = VesselPressureRead.Record(narrow, 2);
        Assert.Equal(1, tNarrow.Snapshots[1].States[0].Z[0]);

        // Rival recipe takes the last stock -> loser gets InputShort (NOT InputContested, which is pipe loss)!
        var twoRecipes = P("V 5\nT 2\nM\nC 2 1\nC 2 0\nC 2 0\nR 0 -> 1\nR 0 -> 2\n").Machines;
        var tTwo = VesselPressureRead.Record(twoRecipes, 2);
        Assert.Single(tTwo.RecipeFirings);
        Assert.Contains(tTwo.RecipeDetails, d => d.Tick == 1 && d.Kind == VesselRecipePressureKind.InputShort);
        Assert.DoesNotContain(tTwo.RecipeDetails, d => d.Tick == 1 && d.Kind == VesselRecipePressureKind.InputContested);

        // Disconnected 5000-wide plain K=1 scalar pipe on M0 stays uncapped even when M1 has a V5 recipe!
        var mixed = P("V 5\nT 1\nM\nC 6000 5000\nC 6000 0\nP 0-1 5000\nM\nC 2 1\nC 2 0\nR 0 -> 1\n").Machines;
        var tMixed = VesselPressureRead.Record(mixed, 1);
        Assert.Equal(5000, tMixed.Snapshots[1].States[0].N[1]);
        Assert.False(tMixed.QuantumWorkCapped);
    }

    [Fact]
    public void V5_27_RecipeLargeTermAggregationDoesNotWrap_AndPreviousStateKOccludedIsNotMutated()
    {
        // Duplicate int.MaxValue output terms MUST NOT wrap negative in Aggregate/net room checks!
        var huge = P("V 5\nT 1\nM\nC 1 1\nR 0 -> 0:2147483647+0:2147483647\n").Machines;
        var trHuge = VesselPressureRead.Record(huge, 1);
        Assert.Empty(trHuge.RecipeFirings);
        Assert.Equal(1, trHuge.Snapshots[1].States[0].N[0]);
        Assert.Contains(trHuge.RecipeDetails, d => d.Kind == VesselRecipePressureKind.RoomShort);

        // Saving m.State across Tick() when screen lowers MUST NOT retroactively clear prior state's KOccluded!
        var prog = P("V 5\nT 3\nM\nC 4 2\nL n0 1\nO L0\nM\nC 1 1\nC 1 0\nP 0-1 1\nL n0 0\nK 0.0 ?L0:0\n");
        var world = new VesselWorld(prog.Machines);
        world.Init();
        var s0 = world.Machines[1].State!;
        Assert.True(s0.IsSocketOccluded(0));
        world.Tick(); // drains screen c0 -> 0, un-occluding K0 on new state
        Assert.False(world.Machines[1].State!.IsSocketOccluded(0));
        Assert.True(s0.IsSocketOccluded(0));
    }
}
