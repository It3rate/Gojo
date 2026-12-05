using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 5 Phase 1 experiments:
/// (1) Start->Goal state-diff to certified plausible event paths (multi-path abduction, 20-phrase V5 breakthroughs,
///     and honest physical impossibility diagnoses);
/// (2) Cross-domain structural fingerprint lookup across 14 runnable Core V5 machines (recall, precision,
///     cell-renumbering invariance, and coarse-collision audit).</summary>
public sealed class VesselM5ExperimentTests
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);
    private static int Plus => VesselWords.Bit(VesselWords.After);
    private static VesselTickWindow W(int a, int b) => new(a, b);

    private static void AssertOnlyNonFiatActuations(VesselPathCertificate cert)
    {
        foreach (var step in cert.Path.Steps)
        {
            Assert.False(VesselCertify.IsFiatAction(step.Edit));
            Assert.Equal(VesselEditClass.Actuate, VesselSkeletons.ClassifyVerb(step.Edit));
            Assert.Equal(VesselEditEffect.Actuation, VesselEdits.ClassifyEdit(step.Edit));
        }
    }

    // ============================================================================================
    // DELIVERABLE 1: Start -> Goal State-Diff -> Plausible Event-Path Prototype
    // ============================================================================================

    // ---- Exp 1a: Multi-path abduction (two distinct chemical synthesis recipes) ----------------
    // K=4 (0=red, 1=blue, 2=indigo, 3=purple). Cell 0 holds 1 red, 1 blue, 1 indigo; cell 1 is the empty bowl.
    // Two dormant recipes can synthesize purple in cell 1: R0 (red+blue -> purple) or R1 (red+indigo -> purple).
    private const string TwoRecipeDye = """
        V 5
        T 2
        M #4
        C 4 1,1,1,0
        C 4 0,0,0,0
        R~ 0#0+0#1 -> 1#3
        R~ 0#0+0#2 -> 1#3
        """;

    [Fact]
    public void Exp1a_MultiPathAbduction_TwoDistinctRecipesBridgeSameStartAndGoal()
    {
        var prog = P(TwoRecipeDye);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 1, Kind: 3, Min: 1)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        Assert.True(res.CallerUntouched);
        Assert.True(res.Diff.HasGap);
        var sd = Assert.Single(res.Diff.StockDeltas);
        Assert.Equal((0, 0, 1), (sd.StartAmount, sd.BaselineEndAmount, sd.DeltaFromBaseline));
        var need = Assert.Single(res.Diff.KindTransformsNeeded);
        Assert.Equal([0, 1], need.CandidateRecipes);
        Assert.False(need.HasPipeSupplyForKind);

        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.True(res.PlausiblePaths.Count >= 2);
        Assert.All(res.Certificates, AssertOnlyNonFiatActuations);

        // Two genuinely distinct plausible stories: one fires R0 (red+blue), the other fires R1 (red+indigo).
        var distinctRecipesFired = res.PlausiblePaths
            .SelectMany(p => p.Steps)
            .Where(s => s.Kind == VesselEventStepKind.Transformed)
            .Select(s => s.A)
            .Distinct()
            .Order()
            .ToList();
        Assert.Equal([0, 1], distinctRecipesFired);

        // Distinct end reagent residues witness genuinely different histories.
        var certR0 = res.Certificates.First(c => c.Path.Steps.Any(s => s.Edit == "recruit R0"));
        var certR1 = res.Certificates.First(c => c.Path.Steps.Any(s => s.Edit == "recruit R1"));
        Assert.Equal([0, 0, 1, 0], certR0.Pressures[0]!.Snapshots[2].States[0].Vec![0]); // indigo left over
        Assert.Equal([0, 1, 0, 0], certR1.Pressures[0]!.Snapshots[2].States[0].Vec![0]); // blue left over
    }

    // ---- Exp 1b: Multi-path abduction (two distinct spatial carrier routes) --------------------
    // Courier carrier #1 sits at start (0) carrying satchel interior (4). Two dormant entries lead to
    // destination (3): north bridge (0->1->3) via pipe 0, or south ferry (0->2->3) via pipe 2.
    private const string TwoRouteCourier = """
        V 5
        T 3
        M
        C 1 F [1]
        C 1 F []
        C 1 F []
        C 1 F []
        C 2 1 ^1
        P~ 0-1 1
        P 1-3 1
        P~ 0-2 1
        P 2-3 1
        """;

    [Fact]
    public void Exp1b_MultiPathAbduction_TwoDistinctCarrierRoutesBridgeSameStartAndGoal()
    {
        var prog = P(TwoRouteCourier);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 4), new VesselCellAt(0, 3), WantInside: true)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        Assert.True(res.CallerUntouched);
        Assert.True(res.Diff.HasGap);
        var rd = Assert.Single(res.Diff.RegionChanges);
        Assert.Equal((false, false, true), (rd.StartInside, rd.BaselineEndInside, rd.WantInside));

        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.All(res.Certificates, AssertOnlyNonFiatActuations);

        var distinctIntermediateCells = res.PlausiblePaths
            .Select(p => p.Steps.Where(s => s.Kind == VesselEventStepKind.Carried).Select(s => s.B).ToArray())
            .Where(seq => seq.Length == 2 && seq[1] == 3)
            .Select(seq => seq[0])
            .Distinct()
            .Order()
            .ToList();
        Assert.Equal([1, 2], distinctIntermediateCells); // north cell 1 vs south cell 2
    }

    // ---- Exp 2: Phrase #6 — "Mix red and blue paint until it turns purple" ---------------------
    // K=3 (0=red, 1=blue, 2=purple). Bowl (0) has red; blue tube (1) holds blue; dormant squeeze pipe (0)
    // pours blue into bowl; active mixing recipe R0 turns 1 red + 1 blue -> 1 purple.
    private const string MixPaintWorld = """
        V 5
        T 4
        M #3
        C 4 1,0,0
        C 4 0,2,0
        P~ 1-0 1 #1
        R 0#0+0#1 -> 0#2
        """;

    [Fact]
    public void Exp2_Phrase06_MixRedAndBluePaint_TurnsPurple()
    {
        var prog = P(MixPaintWorld);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 0, Kind: 2, Min: 1)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.True(res.Diff.HasGap);
        var need = Assert.Single(res.Diff.KindTransformsNeeded);
        Assert.Equal([0], need.CandidateRecipes);

        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(1, cert.Path.EditCount);
        Assert.Equal("recruit 0", cert.Path.Steps[0].Edit);
        Assert.True(cert.Pressures[0]!.Snapshots[4].States[0].Vec![0][2] >= 1); // purple produced
        Assert.True(res.PlausiblePaths[0].HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Transformed));
    }

    // ---- Exp 3: Phrase #7 — "Hide the spare key under the doormat so he wouldn't see it" -------
    // M0 (Porch): cell 0 holds spare key #1; cell 1 = mat-over-key (0); cell 2 = mat-aside (1);
    //   P~ 2-1 1 slides mat over key; L0 = key present on porch (+); exports L0 and cell 1 (mat cover).
    // M1 (Visitor): proxy cell 0 bound to M0's mat-cover cell 1; L0 = mat cover empty (0);
    //   socket K0 reads M0's key presence gated on L0:0 (visitor sees key only while mat is NOT over it).
    private const string HideKeyUnderDoormat = """
        V 5
        T 5
        M
        C 1 F [1]
        C 1 0
        C 1 1
        P~ 2-1 1
        L n0 0
        O L0 c1
        M
        C 0.1
        L n0 0
        K 0.0 ?L0:0
        """;

    [Fact]
    public void Exp3_Phrase07_HideKeyUnderDoormat_ScreensObserverWhileKeyStaysPresent()
    {
        var prog = P(HideKeyUnderDoormat);
        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 0, WantOccluded: true)],
            Parcels: [new VesselParcelTarget(0, 0, ParcelId: 1, Present: true)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.True(res.Diff.HasGap);
        var vd = Assert.Single(res.Diff.VisibilityChanges);
        Assert.Equal((false, false, true), (vd.StartOccluded, vd.BaselineEndOccluded, vd.WantOccluded));
        var pd = Assert.Single(res.Diff.ParcelChanges);
        Assert.True(pd.StartPresent && pd.BaselineEndPresent && pd.SatisfiedAtBaseline);

        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(1, cert.Path.EditCount);
        Assert.Equal((0, "recruit 0"), (cert.Path.Steps[0].MachineIndex, cert.Path.Steps[0].Edit));
        Assert.True(cert.Pressures[0]!.Snapshots[5].States[1].IsSocketOccluded(0));
        Assert.Contains(cert.Pressures[0]!.Snapshots[5].States[0].Parcels![0], p => p.Id == 1);
        Assert.True(res.PlausiblePaths[0].HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Occluded));
    }

    // ---- Exp 4: Phrase #8 — "The pipe froze overnight and burst" -------------------------------
    // K=2 (0=water, 1=ice). Pipe interior (cell 0, cap 3) is full of water (3,0); floor (cell 1, cap 6) is dry;
    // ambient cold cell (2) starts warm (0); overnight cold mass (3) can enter via dormant pipe 0.
    // Once cold arrives (L0:+), R0 (1 water -> 2 ice) hits RoomShort (z0 > 0 -> L1:+), triggering burst R1
    // (leaks water onto floor), which frees room so R0 freezes water into ice!
    private const string FrozenBurstingPipe = """
        V 5
        T 6
        M #2
        C 3 3,0
        C 6 0,0
        C 2 0,0
        C 2 1,0
        P~ 3-2 1
        L n2 0
        R 0#0 -> 0#1:2 ?L0:+
        L z0 0
        R 0#0 -> 1#0 ?L1:+
        """;

    [Fact]
    public void Exp4_Phrase08_PipeFrozeOvernightAndBurst_ColdCausesRoomShortThenBurstThenFreeze()
    {
        var prog = P(FrozenBurstingPipe);
        var target = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 0, Kind: 1, Min: 2), // ice inside pipe
                new VesselStockTarget(0, 1, Kind: 0, Min: 1)  // burst water on floor
            ]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.True(res.Diff.HasGap);
        Assert.Equal(2, res.Diff.KindTransformsNeeded.Count);

        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(1, cert.Path.EditCount);
        Assert.Equal("recruit 0", cert.Path.Steps[0].Edit);

        var tr = cert.Pressures[0]!;
        Assert.Contains(tr.RecipeDetails, d => d.Recipe == 0 && d.Kind == VesselRecipePressureKind.RoomShort);
        var burstTick = tr.RecipeFirings.First(f => f.Recipe == 1).Tick;
        var freezeTick = tr.RecipeFirings.First(f => f.Recipe == 0).Tick;
        Assert.True(burstTick < freezeTick); // burst releases pressure before expansion freeze completes
        Assert.True(res.PlausiblePaths[0].HasSequence(
            VesselEventStepKind.Action,
            VesselEventStepKind.RecipeHeld,
            VesselEventStepKind.Transformed));
    }

    // ---- Exp 5: Phrase #17 — "Recognized his voice even though the room was pitch dark" --------
    // M0 (Speaker): cell 0 = visible face (1), L0 = face present (+); cell 1 = audible voice (0),
    //   cell 2 = voice ready (1), P~ 2-1 1 = speak; L1 = voice signal. Exports L0 (visual) and L1 (audio).
    // M1 (Listener in pitch-dark room): cell 0 = darkness (1, no light switch!). L0 = dark (+).
    //   K0 reads face gated on ?L0:0 (occluded in darkness). K1 reads voice unoccluded (sound penetrates dark!).
    private const string VoiceInPitchDark = """
        V 5
        T 5
        M
        C 1 1
        C 1 0
        C 1 1
        P~ 2-1 1
        L n0 0
        L n1 0
        O L0 L1
        M
        C 1 1
        L n0 0
        K 0.0 ?L0:0
        K 0.1
        """;

    [Fact]
    public void Exp5_Phrase17_VoiceInPitchDark_VisualStaysOccludedWhileAudioRecognizes()
    {
        var prog = P(VoiceInPitchDark);
        var target = new VesselGoalTarget(
            Visibilities:
            [
                new VesselVisibilityTarget(1, 0, WantOccluded: true),
                new VesselVisibilityTarget(1, 1, WantOccluded: false, WantWordMask: Plus)
            ]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.True(res.Diff.HasGap);
        Assert.True(res.Diff.VisibilityChanges[0].SatisfiedAtBaseline);  // visual already occluded
        Assert.False(res.Diff.VisibilityChanges[1].SatisfiedAtBaseline); // audio silent at baseline

        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal((0, "recruit 0"), (cert.Path.Steps[0].MachineIndex, cert.Path.Steps[0].Edit));

        // Visual channel remains strictly Unknown(Occluded), while audio channel reads Met(+).
        var endState = cert.Pressures[0]!.Snapshots[5].States[1];
        Assert.True(endState.IsSocketOccluded(0));
        Assert.False(endState.IsSocketOccluded(1));
        Assert.Equal(Plus, endState.K[1]);
    }

    // ---- Exp 6: Phrase #19 — "Walked around the puddle so his shoes wouldn't get wet" ----------
    // K=2 (0=walker/dry, 1=wet). Cell 0 holds walker #1; cell 1 = puddle; cell 2 = dry curb detour;
    // cell 3 = destination. Cell 4 (^1) = walker's shoes interior (starts dry: 0,0). Cell 5 = puddle water (0,2).
    // P~ 0-1 1 (pipe 0: step into puddle) -> P 1-3 1; P~ 0-2 1 (pipe 2: dry detour) -> P 2-3 1.
    // L in 4 1 (shoes in puddle); R 5#1 -> 4#1 ?L0:+ (puddle splashes wet onto shoes!).
    private const string WalkAroundPuddle = """
        V 5
        T 5
        M #2
        C 1 F [1#0]
        C 1 F []
        C 1 F []
        C 1 F []
        C 3 0,0 ^1
        C 4 0,2
        P~ 0-1 1
        P 1-3 1
        P~ 0-2 1
        P 2-3 1
        L in 4 1
        R 5#1 -> 4#1 ?L0:+
        """;

    [Fact]
    public void Exp6_Phrase19_WalkAroundPuddle_PicksDryDetourAndRejectsPuddleSplash()
    {
        var prog = P(WalkAroundPuddle);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 4), new VesselCellAt(0, 3), WantInside: true)],
            Stocks: [new VesselStockTarget(0, 4, Kind: 1, Max: 0)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(1, cert.Path.EditCount);
        Assert.Equal("recruit 2", cert.Path.Steps[0].Edit); // took dry detour (pipe 2), NOT puddle (pipe 0)
        Assert.Equal(0, cert.Pressures[0]!.Snapshots[5].States[0].Vec![4][1]); // shoes stayed dry
        Assert.DoesNotContain(res.PlausiblePaths[0].Steps, s => s.Kind == VesselEventStepKind.Transformed);

        // Counter-check: stepping through the puddle reaches cell 3, but R0 wets the shoes -> NotReached.
        var wetCheck = VesselCertify.Path(
            prog.Machines,
            new VesselPath([new VesselTimedEdit(0, 1, "recruit 0")], 1),
            res.LoweredGoal);
        Assert.Equal(VesselGoalVerdict.NotReached, wetCheck.Verdict);
        Assert.Equal(1, wetCheck.Pressures[0]!.Snapshots[5].States[0].Vec![4][1]); // shoes got wet!
        Assert.Contains(wetCheck.Pressures[0]!.RecipeFirings, f => f.Recipe == 0);
    }

    // ---- Exp 7: Honest Impossibility Diagnoses (3 distinct physical barriers) ------------------

    [Fact]
    public void Exp7a_HonestImpossibility_RoomShortWithoutDrain_DiagnosesRecipeBarrier()
    {
        // Full jar already in freezer, no drain pipe: expansion freeze is physically blocked by RoomShort.
        var prog = P("""
            V 5
            T 4
            M #2
            C 1 F [1#0]
            C 3 3,0 ^1
            L in 1 0
            R 1#0 -> 1#1:2 ?L0:+
            """);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 1, Kind: 1, Min: 1)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.NotEqual(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Empty(res.PlausiblePaths);
        Assert.Equal(VesselPlanCause.NoLegalAction, res.Barriers.PlanCause);
        Assert.Contains(res.Barriers.RecipeBarriers, b => b.Recipe == 0 && b.Kind == VesselRecipePressureKind.RoomShort);
    }

    [Fact]
    public void Exp7b_HonestImpossibility_LiveViewGateWithoutScreenActuator_RefusesToCheat()
    {
        // Screened observer with permanent opaque wall (no pipe to move the wall). Live must never propose ungate K0.
        var prog = P("""
            V 5
            T 4
            M
            C 2 1
            L n0 0
            O L0
            M
            C 1 1
            L n0 0
            K 0.0 ?L0:0
            """);
        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 0, WantOccluded: false, WantWordMask: Plus)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.NotEqual(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Empty(res.PlausiblePaths);
        Assert.Equal(VesselPlanCause.NoLegalAction, res.Barriers.PlanCause);
        Assert.Contains(res.Barriers.ViewBarriers, v => v.ObserverMachine == 1 && v.Socket == 0);
    }

    [Fact]
    public void Exp7c_HonestImpossibility_CyclicTwoBoxSwap_DiagnosesHoldInMotionBarrier()
    {
        var prog = P("""
            V 5
            T 3
            M
            C 1 F [1]
            C 1 F [] ^1
            C 1 F [2]
            C 1 F [] ^2
            P 0-3 1
            P 2-1 1
            """);
        var target = new VesselGoalTarget(
            Regions:
            [
                new VesselRegionTarget(new VesselCellAt(0, 1), new VesselCellAt(0, 3), WantInside: true),
                new VesselRegionTarget(new VesselCellAt(0, 3), new VesselCellAt(0, 1), WantInside: true)
            ]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.NotEqual(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Empty(res.PlausiblePaths);
        Assert.Contains(res.Barriers.CarrierBarriers, b => b.Kind == VesselIdPressureKind.HoldInMotion && b.BlockingParcelId == 1);
        Assert.Contains(res.Barriers.CarrierBarriers, b => b.Kind == VesselIdPressureKind.HoldInMotion && b.BlockingParcelId == 2);
    }

    // ============================================================================================
    // DELIVERABLE 2: Cross-Domain Structural Memory Lookup (14 Runnable Core V5 Machines)
    // ============================================================================================

    private sealed record DomainMachine(string Id, string Program, int Ticks, bool SingleMachineRenumberable);

    private static readonly DomainMachine[] Library =
    [
        // 1. Dam / bypass (hydrology)
        new("DamBypass", """
            V 5
            T 8
            M
            C *
            C 9 2
            C 9 0
            C 9 0
            P 0-1 1
            P 1-2 1 ?L0:+
            P 1-3 1 ?L1:+
            L n1 9
            L n1 4
            """, 8, true),

        // 2. Valve diverter (logistics / parcels)
        new("ValveDiverter", """
            V 5
            T 8
            M
            C 6 F [1,2,3]
            C 6 F []
            C 6 F []
            C 9 0
            C 9 9
            P 0-1 1 ?L0:+
            P 0-2 1 ?L1:+
            P 4-3 1
            L n1 9
            L n3 2
            """, 8, true),

        // 3. Cracking freezer jar behind curtain (thermodynamics + carrier + view gate)
        new("FreezerJar", """
            V 5
            T 4
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 3,0 ^1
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
            """, 4, false),

        // 4. Bursting frozen water pipe (plumbing thermodynamics, stationary)
        new("BurstingPipe", """
            V 5
            T 6
            M #2
            C 3 3,0
            C 6 0,0
            C 2 0,0
            C 2 1,0
            P 3-2 1
            L n2 0
            R 0#0 -> 0#1:2 ?L0:+
            L z0 0
            R 0#0 -> 1#0 ?L1:+
            """, 6, true),

        // 5. Paint mixer (art studio: red + blue -> purple)
        new("PaintMixer", """
            V 5
            T 4
            M #3
            C 4 1,1,0
            R 0#0+0#1 -> 0#2
            """, 4, true),

        // 6. Dough mixer (bakery: flour + water -> dough)
        new("DoughMixer", """
            V 5
            T 4
            M #3
            C 4 2,2,0
            R 0#0+0#1 -> 0#2
            """, 4, true),

        // 7. Atomic market trade (economics: 3 apples -> 1 loaf)
        new("AtomicTrade", """
            V 5
            T 4
            M #2
            C 6 3,0
            R 0#0:3 -> 0#1
            """, 4, true),

        // 8. Stage curtain observer (optics)
        new("CurtainObserver", """
            V 5
            T 4
            M
            C 2 1
            L n0 0
            O L0
            M
            C 1 1
            C 1 0
            P 0-1 1
            L n0 0
            K 0.0 ?L0:0
            M
            K 0.0
            """, 4, false),

        // 9. Hidden key under doormat (security: active cover slides over key)
        new("HiddenKey", """
            V 5
            T 4
            M
            C 1 F [1]
            C 1 0
            C 1 1
            P 2-1 1
            L n0 0
            O L0 c1
            M
            C 0.1
            L n0 0
            K 0.0 ?L0:0
            """, 4, false),

        // 10. Sally-Anne false belief (cognitive psychology)
        new("SallyAnne", """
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
            """, 6, false),

        // 11. Voice in pitch dark (dual-channel vision/acoustics)
        new("VoiceInDark", """
            V 5
            T 4
            M
            C 1 1
            C 1 0
            C 1 1
            P 2-1 1
            L n0 0
            L n1 0
            O L0 L1
            M
            C 1 1
            L n0 0
            K 0.0 ?L0:0
            K 0.1
            """, 4, false),

        // 12. Moving nested house (logistics: box -> tray -> cups)
        new("MovingHouse", """
            V 5
            T 4
            M
            C 2 F [1]
            C 2 F [2] ^1
            C 3 3 ^2
            C 2 F []
            P 0-3 1
            L in 2 3
            """, 4, true),

        // 13. Walk around puddle (navigation: carrier takes dry detour, recipe stays unactivated)
        new("PuddleDetour", """
            V 5
            T 5
            M #2
            C 1 F [1#0]
            C 1 F []
            C 1 F []
            C 1 F []
            C 3 0,0 ^1
            C 4 0,2
            P~ 0-1 1
            P 1-3 1
            P 0-2 1
            P 2-3 1
            L in 4 1
            R 5#1 -> 4#1 ?L0:+
            """, 5, true),

        // 14. Reusable knife (catalyst tool enabling slicing into latch)
        new("ReusableKnife", """
            V 5
            T 4
            M
            C 1 1
            C 6 6
            C 6 0
            P 1-2 1 ?L0:+
            L n0 0
            """, 4, true)
    ];

    private static Dictionary<string, VesselSkeletonSignature> ExtractLibrary()
    {
        var map = new Dictionary<string, VesselSkeletonSignature>(StringComparer.Ordinal);
        foreach (var item in Library)
        {
            var prog = P(item.Program);
            var sig = VesselSkeleton.Extract(prog.Machines, item.Ticks);
            Assert.True(sig.Observed, $"{item.Id} failed to observe");
            map[item.Id] = sig;
        }
        return map;
    }

    [Fact]
    public void Lookup1_CellRenumberingInvariance_HoldsAcrossAllSingleMachineV5LibraryEntries()
    {
        foreach (var item in Library.Where(x => x.SingleMachineRenumberable))
        {
            var prog = P(item.Program);
            var sig = VesselSkeleton.Extract(prog.Machines, item.Ticks);
            var n = prog.Machines[0].Cap.Count;
            if (n < 2)
                continue;
            var reverse = Enumerable.Range(0, n).Reverse().ToArray();
            var rotate = Enumerable.Range(0, n).Select(i => (i + 1) % n).ToArray();
            foreach (var perm in new[] { reverse, rotate })
            {
                var renumbered = new[] { VesselBodyKey.RenumberCells(prog.Machines[0], perm) };
                var sig2 = VesselSkeleton.Extract(renumbered, item.Ticks);
                Assert.Equal(sig, sig2);
            }
        }
    }

    [Fact]
    public void Lookup2_CrossDomainQueries_RecallAnaloguesAndRejectNonAnalogues()
    {
        var sigs = ExtractLibrary();
        List<string> Hits(VesselReadingProjection q) =>
            sigs.Where(kv => kv.Value.Satisfies(q)).Select(kv => kv.Key).Order().ToList();

        // Query A: Screened view (ViewGate) via VesselSkeleton.Project(VesselViewOccluded)
        var qViewGate = VesselSkeleton.Project(new VesselHoldsAt(new VesselViewOccluded(1, 0), 4));
        Assert.Equal(
            ["CurtainObserver", "FreezerJar", "HiddenKey", "SallyAnne", "VoiceInDark"],
            Hits(qViewGate)); // 5/5 recall, 5/5 precision across 5 distinct domains

        // Query B: Blocked-then-bypass via VesselSkeleton.Project(VesselThen(BlockedOffer, Bypass))
        // Matches all 3 cross-domain bypasses: DamBypass (hydrology), PuddleDetour (navigation), ValveDiverter (logistics)!
        var qBypass = VesselSkeleton.Project(new VesselThen(
            new VesselBlockedOffer(new VesselPipeAt(0, 1), W(1, 8)),
            new VesselBypass(new VesselCellAt(0, 3), new VesselCellAt(0, 2), null, W(1, 8))));
        Assert.Equal(["DamBypass", "PuddleDetour", "ValveDiverter"], Hits(qBypass)); // 3/3 recall, 3/3 precision

        // Query C: Local conversion static flag via VesselSkeleton.Project(VesselRecipeFired)
        // Note: Project(OccursIn(RecipeFired)) requires LocalRecipe flag only (MotifHints=0),
        // so PuddleDetour (which declares an unfired puddle-splash recipe) also matches statically!
        var qLocalRecipe = VesselSkeleton.Project(new VesselOccursIn(new VesselRecipeFired(0, 0), W(1, 6)));
        Assert.Equal(
            ["AtomicTrade", "BurstingPipe", "DoughMixer", "FreezerJar", "PaintMixer", "PuddleDetour"],
            Hits(qLocalRecipe));

        // Query D: Entry-precedes-Transformed via VesselSkeleton.Project(VesselThen(Arrival, RecipeFired))
        // Separates triggered/arriving-condition reactions (FreezerJar, BurstingPipe) from immediate stationary mixers!
        var qEntryThenTransform = VesselSkeleton.Project(new VesselThen(
            new VesselOccursIn(new VesselArrival(0, 1), W(1, 6)),
            new VesselOccursIn(new VesselRecipeFired(0, 0), W(1, 6))));
        Assert.Equal(["BurstingPipe", "FreezerJar"], Hits(qEntryThenTransform)); // 2/2 recall, 2/2 precision!

        // Query E: Carried-precedes-Transformed (V5 structural motif: RideAlongCarrier + LocalRecipe + Carried < Transformed)
        var qCarryThenTransform = new VesselReadingProjection(
            VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.LocalRecipe,
            VesselSkeletonSignature.Motif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed),
            VesselSkeletonEvent.Carried,
            VesselSkeletonEvent.Transformed);
        Assert.Equal(["FreezerJar"], Hits(qCarryThenTransform)); // separates carried freeze from stationary BurstingPipe & dry PuddleDetour!

        // Query F: RideAlongCarrier (movable interiors)
        var qCarrier = new VesselReadingProjection(VesselSkeletonFlags.RideAlongCarrier, 0, null, null);
        Assert.Equal(["FreezerJar", "MovingHouse", "PuddleDetour"], Hits(qCarrier)); // 3/3 recall, 3/3 precision

        // Query G: Catalyst tool via VesselSkeleton.Project(VesselWithInstrument)
        var qCatalyst = VesselSkeleton.Project(new VesselWithInstrument(
            new VesselPipeFlow(0, 0), W(1, 4), new VesselCellAt(0, 0), VesselIntervention.Factual, VesselIntervention.Factual));
        var catHits = Hits(qCatalyst);
        Assert.Contains("ReusableKnife", catHits);
        Assert.Contains("ValveDiverter", catHits);
        Assert.DoesNotContain("PaintMixer", catHits);
        Assert.DoesNotContain("DoughMixer", catHits);
        Assert.DoesNotContain("AtomicTrade", catHits);
        Assert.DoesNotContain("MovingHouse", catHits);
    }

    [Fact]
    public void Lookup3_CoarseCollisionAndProjectionGapAudit_DocumentsExactBoundaries()
    {
        var sigs = ExtractLibrary();

        // Empirical finding 1 (recipe shape upgrade): PaintMixer (1+1->1) and DoughMixer (1+1->1) still match
        // identically (cross-domain analogy), while unary AtomicTrade (3->1) is now cleanly separated via RecipeMultiInput!
        Assert.Equal(sigs["PaintMixer"], sigs["DoughMixer"]);
        Assert.NotEqual(sigs["PaintMixer"], sigs["AtomicTrade"]);
        Assert.Equal(
            VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeContracting | VesselSkeletonFlags.RecipeMultiInput,
            sigs["PaintMixer"].Flags);
        Assert.Equal(
            VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeContracting,
            sigs["AtomicTrade"].Flags);

        // Empirical finding 2 (projection gap): VesselSkeleton.Project(VesselInRegion) currently returns Empty
        // (because InRegion can also hold statically without RideAlongCarrier), so VesselThen(InRegion, RecipeFired)
        // does not emit Carried < Transformed motif hints automatically.
        var projInRegionThenRecipe = VesselSkeleton.Project(new VesselThen(
            new VesselHoldsAt(new VesselInRegion(new VesselCellAt(0, 2), new VesselCellAt(0, 1)), 1),
            new VesselOccursIn(new VesselRecipeFired(0, 0), W(1, 4))));
        Assert.Equal(VesselSkeletonFlags.LocalRecipe, projInRegionThenRecipe.RequiredFlags);
        Assert.Equal(UInt128.Zero, projInRegionThenRecipe.MotifHints);
    }

    // ============================================================================================
    // DELIVERABLE 3: Ground-Truth Verification of the 4 Blind Challenge Puzzles (AGY-1 .. AGY-4)
    // ============================================================================================

    private const string BlindAgy1 = """
        V 5
        T 5
        M #2
        C 1 F [1#0]
        C 1 F []
        C 1 F []
        C 2 1,0 ^1
        P~ 0-1 1
        P~ 1-2 1
        L in 3 1
        R 3#0 -> 3#1 ?L0:+
        """;

    private const string BlindAgy2 = """
        V 5
        T 4
        M
        C 1 1
        L n0 0
        O L0
        M #3
        C 1 0,0,0
        C 1 1,0,0
        C 3 1,0,0
        C 2 0,1,0
        P~ 1-0 1
        P~ 3-2 1 #1
        L n0 0
        L n2#2 0
        L n2#1 0
        R 2#0+2#1 -> 2#2 ?L2:+
        K 0.0 ?L0:0 ?L1:0
        """;

    private const string BlindAgy3 = """
        V 5
        T 5
        M #3
        C 1 F [1#0]
        C 1 F []
        C 2 1,0,0 ^1
        C 1 1,0,0
        C 1 0,0,0
        P~ 0-1 1
        P~ 3-4 1
        L in 2 1
        L n4 0
        R 2#0 -> 2#1 ?L1:+
        R 2#0 -> 2#2 ?L0:+ ?L1:0
        L n2#2 0
        L n2#1 0
        O L2 L3 c4
        M #3
        C 0.2
        L n0 0
        K 0.0 ?L0:+
        K 0.1 ?L0:+
        """;

    private const string BlindAgy4 = """
        V 5
        T 5
        M #2
        C 2 F [1#0]
        C 2 1,0 ^1
        C 2 0,0
        P~ 0-2 1
        R 2#0 -> 2#1
        """;

    [Fact]
    public void BlindPack_AGY1_TwoStepCarrySterilizeDeliver_IsCertifiedInLive()
    {
        var prog = P(BlindAgy1);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 3), new VesselCellAt(0, 2), WantInside: true)],
            Stocks: [new VesselStockTarget(0, 3, Kind: 1, Min: 1)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 3, MaxEditCost: 4, MaxResults: 16));

        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(2, cert.Path.EditCount);
        Assert.Contains(cert.Path.Steps, s => s.Edit == "recruit 0");
        Assert.Contains(cert.Path.Steps, s => s.Edit == "recruit 1");
        Assert.Equal([0, 1], cert.Pressures[0]!.Snapshots[5].States[0].Vec![3]);

        var path = res.PlausiblePaths[0];
        Assert.True(path.HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Carried, VesselEventStepKind.Transformed));

        // Signature on certified intervention carries exact static flags + Carried < Transformed.
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(cert.Path.Steps.ToArray()));
        Assert.Equal(
            VesselSkeletonFlags.BoundaryEnclosure | VesselSkeletonFlags.OneWayLatch | VesselSkeletonFlags.OrderedIndividuals
            | VesselSkeletonFlags.RecruitableSpare | VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.LocalRecipe
            | VesselSkeletonFlags.RecipeNeutral,
            sig.Flags);
        Assert.True(sig.HasMotif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed));
    }

    [Fact]
    public void BlindPack_AGY2_TwoDistinctScreeningMechanisms_MechanicalVsChemical_BothCertified()
    {
        var prog = P(BlindAgy2);
        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 0, WantOccluded: true)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));

        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.All(res.Certificates, AssertOnlyNonFiatActuations);
        Assert.All(res.Certificates, c => Assert.Equal(1, c.Path.EditCount));

        // Path A: mechanical shutter (recruit 0 -> Action -> Occluded, no Transformed)
        var mechIdx = res.Certificates.ToList().FindIndex(c => c.Path.Steps[0].Edit == "recruit 0");
        Assert.True(mechIdx >= 0);
        Assert.True(res.PlausiblePaths[mechIdx].HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Occluded));
        Assert.DoesNotContain(res.PlausiblePaths[mechIdx].Steps, s => s.Kind == VesselEventStepKind.Transformed);
        Assert.Equal([1, 0, 0], res.Certificates[mechIdx].Pressures[0]!.Snapshots[4].States[1].Vec![2]);

        // Path B: oil+charcoal smoke brazier (recruit 1 -> Action -> Transformed -> Occluded)
        var chemIdx = res.Certificates.ToList().FindIndex(c => c.Path.Steps[0].Edit == "recruit 1");
        Assert.True(chemIdx >= 0);
        Assert.True(res.PlausiblePaths[chemIdx].HasSequence(
            VesselEventStepKind.Action, VesselEventStepKind.Transformed, VesselEventStepKind.Occluded));
        Assert.Equal([0, 0, 1], res.Certificates[chemIdx].Pressures[0]!.Snapshots[4].States[1].Vec![2]);

        // Skeleton signature on chemical path carries exact static flags + Entry < Transformed & Entry < Occluded.
        var sigChem = VesselSkeleton.Extract(prog.Machines, prog.Ticks,
            intervention: VesselIntervention.Of(res.Certificates[chemIdx].Path.Steps.ToArray()));
        Assert.Equal(
            VesselSkeletonFlags.OneWayLatch | VesselSkeletonFlags.MultiKindFilter | VesselSkeletonFlags.ThresholdGauge
            | VesselSkeletonFlags.RecruitableSpare | VesselSkeletonFlags.SignalSocket | VesselSkeletonFlags.ViewGate
            | VesselSkeletonFlags.LocalRecipe | VesselSkeletonFlags.RecipeContracting | VesselSkeletonFlags.RecipeMultiInput,
            sigChem.Flags);
        Assert.True(sigChem.HasMotif(VesselSkeletonEvent.Entry, VesselSkeletonEvent.Transformed));
        Assert.True(sigChem.HasMotif(VesselSkeletonEvent.Entry, VesselSkeletonEvent.Occluded));
    }

    [Fact]
    public void BlindPack_AGY3_DarkroomTimedSchedule_DevelopsCleanlyAndRevealsAfterDoorOpens()
    {
        var prog = P(BlindAgy3);
        var schedule = new VesselTimedEdit[]
        {
            new(0, 1, "recruit 0"),
            new(0, 3, "recruit 1")
        };
        var tr = VesselPressureRead.Record(prog.Machines, prog.Ticks, schedule);
        Assert.Empty(tr.StructuralRefusals);

        // Ticks 0..2: outsider M1 is occluded on both sockets.
        for (var t = 0; t <= 2; t++)
        {
            Assert.True(tr.Snapshots[t].States[1].IsSocketOccluded(0));
            Assert.True(tr.Snapshots[t].States[1].IsSocketOccluded(1));
        }

        // Tick 1: carrier #1 enters cell 1; R1 gate-closed at tick 1; Tick 2: R1 develops #0 -> #2 cleanly.
        Assert.Contains(tr.UnitTransfers, u => u.Tick == 1 && u.SrcParcelId == 1 && u.DstOwnerCell == 1);
        var dev = Assert.Single(tr.RecipeFirings);
        Assert.Equal((2, 1), (dev.Tick, dev.Recipe));
        Assert.Equal([0, 0, 1], tr.Snapshots[2].States[0].Vec![2]);

        // Tick 3: door opens (cell 4 becomes 1); outsider sees K0=+ (developed), K1=0 (not ruined).
        Assert.False(tr.Snapshots[3].States[1].IsSocketOccluded(0));
        Assert.False(tr.Snapshots[3].States[1].IsSocketOccluded(1));
        Assert.Equal(Plus, tr.Snapshots[3].States[1].K[0]);
        Assert.Equal(VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter), tr.Snapshots[3].States[1].K[1]);

        // Counterfactual: opening the door early at @1 ruins the film (R0 fires at tick 2 -> K1=+).
        var earlyDoor = new VesselTimedEdit[] { new(0, 1, "recruit 0"), new(0, 1, "recruit 1") };
        var trBad = VesselPressureRead.Record(prog.Machines, prog.Ticks, earlyDoor);
        var fog = Assert.Single(trBad.RecipeFirings);
        Assert.Equal((2, 0), (fog.Tick, fog.Recipe));
        Assert.Equal([0, 1, 0], trBad.Snapshots[5].States[0].Vec![2]);
        Assert.Equal(Plus, trBad.Snapshots[5].States[1].K[1]);

        // Skeleton signature on the scheduled run carries exact static flags (ALL THREE V5 flags) + Carried < Transformed!
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(schedule));
        Assert.Equal(
            VesselSkeletonFlags.OneWayLatch | VesselSkeletonFlags.CatalystGate | VesselSkeletonFlags.OrderedIndividuals
            | VesselSkeletonFlags.ThresholdGauge | VesselSkeletonFlags.RecruitableSpare | VesselSkeletonFlags.SignalSocket
            | VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.ViewGate | VesselSkeletonFlags.LocalRecipe
            | VesselSkeletonFlags.RecipeNeutral,
            sig.Flags);
        Assert.True(sig.HasRevealed);
        Assert.True(sig.HasBeforeRevealed(VesselSkeletonEvent.Transformed));
        Assert.True(sig.HasMotif(VesselSkeletonEvent.Carried, VesselSkeletonEvent.Transformed));
        Assert.True(sig.HasMotif(VesselSkeletonEvent.Transformed, VesselSkeletonEvent.Entry));
    }

    [Fact]
    public void BlindPack_AGY4_CarrierIntoBagCrusherTrap_IsPhysicallyImpossibleViaCarrierErasureHeld()
    {
        var prog = P(BlindAgy4);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 2, Kind: 1, Min: 1)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.NotEqual(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Empty(res.PlausiblePaths);
        Assert.Contains(res.Barriers.RecipeBarriers, b => b.Recipe == 0 && b.Kind == VesselRecipePressureKind.InputShort);
        Assert.Contains(res.Barriers.CarrierBarriers, b => b.Kind == VesselIdPressureKind.CarrierErasureHeld && b.BlockingParcelId == 1);

        // Even explicitly recruiting pipe 0 triggers CarrierErasureHeld and produces 0 salvage.
        var recruitCheck = VesselCertify.Path(
            prog.Machines,
            new VesselPath([new VesselTimedEdit(0, 1, "recruit 0")], 1),
            res.LoweredGoal);
        Assert.Equal(VesselGoalVerdict.NotReached, recruitCheck.Verdict);
        Assert.Empty(recruitCheck.Pressures[0]!.UnitTransfers);
        Assert.Contains(recruitCheck.Pressures[0]!.IdentityDetails,
            d => d.Kind == VesselIdPressureKind.CarrierErasureHeld && d.BlockingParcelId == 1);
        Assert.Contains(VesselEventPath.FromCertificate(recruitCheck).Steps,
            s => s.Kind == VesselEventStepKind.CarrierHeld && s.A == 1 && s.B == (int)VesselIdPressureKind.CarrierErasureHeld);

        // Skeleton signature carries exact static flags and empty motifs.
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks);
        Assert.Equal(
            VesselSkeletonFlags.OneWayLatch | VesselSkeletonFlags.OrderedIndividuals
            | VesselSkeletonFlags.RecruitableSpare | VesselSkeletonFlags.RideAlongCarrier | VesselSkeletonFlags.LocalRecipe
            | VesselSkeletonFlags.RecipeNeutral,
            sig.Flags);
        Assert.Equal(UInt128.Zero, sig.Motifs);
    }

    // ============================================================================================
    // DELIVERABLE 4: Verification of the Four M5 Above-Core Tightening Upgrades
    // ============================================================================================

    [Fact]
    public void Upgrade1_BurstOnlyGoal_BackChainsThroughZ0RecipeCounterToColdPipe()
    {
        // Ask ONLY for "water leaked onto the floor" (c1#0 >= 1), never mentioning ice or freezing!
        var prog = P(FrozenBurstingPipe);
        var target = new VesselGoalTarget(
            Stocks: [new VesselStockTarget(0, 1, Kind: 0, Min: 1)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);

        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(1, cert.Path.EditCount);
        Assert.Equal("recruit 0", cert.Path.Steps[0].Edit);
        // Upgrade 2 check: bulk transfer (cold arriving via pipe 0) is now present in the event path!
        Assert.True(res.PlausiblePaths[0].HasSequence(
            VesselEventStepKind.Action,
            VesselEventStepKind.Transferred,
            VesselEventStepKind.RecipeHeld,
            VesselEventStepKind.Transformed));
    }

    [Fact]
    public void Upgrade2And4_DarkroomAndCurtain_EmitViewRestoredAndRevealedMotifs_WithRelabelInvariance()
    {
        var prog = P(BlindAgy3);
        var schedule = new VesselTimedEdit[] { new(0, 1, "recruit 0"), new(0, 3, "recruit 1") };
        var goal = new VesselPhysicalGoal(prog.Ticks, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
        var cert = VesselCertify.Path(prog.Machines, new VesselPath(schedule, 2), goal);
        var ep = VesselEventPath.FromCertificate(cert);

        // Full causal story now includes Carried -> Transformed -> Transferred (door) -> ViewRestored!
        Assert.True(ep.HasSequence(
            VesselEventStepKind.Occluded,
            VesselEventStepKind.Action,
            VesselEventStepKind.Carried,
            VesselEventStepKind.Transformed,
            VesselEventStepKind.Action,
            VesselEventStepKind.Transferred,
            VesselEventStepKind.ViewRestored));

        // Relabel invariance of RevealedMotifs + new recipe shape flags
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(schedule));
        Assert.True(sig.HasRevealed);
        Assert.True(sig.HasBeforeRevealed(VesselSkeletonEvent.Transformed));
        Assert.True(sig.HasBeforeRevealed(VesselSkeletonEvent.Carried));
        var m0Rev = VesselBodyKey.RenumberCells(prog.Machines[0], [4, 3, 2, 1, 0]);
        var sigRev = VesselSkeleton.Extract([m0Rev, prog.Machines[1]], prog.Ticks, intervention: VesselIntervention.Of(schedule));
        Assert.Equal(sig, sigRev);
    }

    [Fact]
    public void Upgrade3_DualCauseScreenedSocket_CurtainClosedAndLampOff_SolvesBothInLive()
    {
        // M0: lamp starts OFF (c0=0), switch P~ 1-0 1 turns lamp ON; exports L0.
        // M1: curtain starts CLOSED (c0=1), cord P~ 0-1 1 opens curtain; K0 reads M0.L0 gated on ?L0:0.
        const string DualCauseCurtainLamp = """
            V 5
            T 5
            M
            C 1 0
            C 1 1
            P~ 1-0 1
            L n0 0
            O L0
            M
            C 1 1
            C 1 0
            P~ 0-1 1
            L n0 0
            K 0.0 ?L0:0
            """;
        var prog = P(DualCauseCurtainLamp);
        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 0, WantOccluded: false, WantWordMask: Plus)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 3, MaxEditCost: 4, MaxResults: 8));

        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = res.Certificates[0];
        AssertOnlyNonFiatActuations(cert);
        Assert.Equal(2, cert.Path.EditCount);
        Assert.Contains(cert.Path.Steps, s => s.MachineIndex == 0 && s.Edit == "recruit 0");
        Assert.Contains(cert.Path.Steps, s => s.MachineIndex == 1 && s.Edit == "recruit 0");
        Assert.Contains(res.PlausiblePaths[0].Steps, s => s.Kind == VesselEventStepKind.ViewRestored && s.Machine == 1 && s.A == 0);
    }
}
