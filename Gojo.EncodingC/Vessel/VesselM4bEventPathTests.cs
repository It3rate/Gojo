using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 4B start-to-end event paths. From an authored start, a goal stated as an M4A reading
/// (<see cref="VesselReadingClause"/>) is reached by the existing bounded planner using only declared-mechanism
/// actuations proposed by the V5 anchors, certified on one replay, and projected to an integer event path.</summary>
public sealed class VesselM4bEventPathTests
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);

    private static VesselPhysicalGoal Goal(int ticks, params VesselReading[] readings) =>
        new(ticks, [new VesselGoalCase([], [], [.. readings.Select(r => new VesselReadingClause(r))])]);

    private static void AssertOnlyActuations(VesselPathCertificate cert)
    {
        foreach (var s in cert.Path.Steps)
        {
            Assert.Equal(VesselEditClass.Actuate, VesselSkeletons.ClassifyVerb(s.Edit));
            Assert.False(VesselCertify.IsFiatAction(s.Edit));
            Assert.Equal(VesselEditEffect.Actuation, VesselEdits.ClassifyEdit(s.Edit));
        }
    }

    // ---- P1: carry the jar to the freezer ----------------------------------------------------------

    // K=2 (water, ice). Garage (cell 0) holds jar #1; freezer (cell 1); the jar interior (cell 2, 2/3 water) rides on #1.
    // The cart (pipe 0) is dormant. Freezing (1 water -> 2 ice) is gated on the jar being in the freezer.
    private const string Garage = """
        V 5
        T 6
        M #2
        C 1 F [1#0]
        C 1 F []
        C 3 2,0 ^1
        P~ 0-1 1
        L in 2 1
        R 2#0 -> 2#1:2 ?L0:+
        """;

    [Fact]
    public void P1_CarryToFreezer_IsPlannedInLive_AsOneActuation_AndProjectsToCarriedThenTransformed()
    {
        var prog = P(Garage);
        var inFreezer = new VesselHoldsAt(new VesselInRegion(new VesselCellAt(0, 2), new VesselCellAt(0, 1)), 6);
        var iceMade = new VesselOccursIn(new VesselRecipeFired(0, 0), new VesselTickWindow(1, 6));
        var goal = Goal(6, inFreezer, iceMade);

        var baseline = VesselCertify.Path(prog.Machines, VesselPath.Empty, goal);
        Assert.Equal(VesselGoalVerdict.NotReached, baseline.Verdict);

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        var cert = plan.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, cert.Verdict);
        Assert.Equal(1, cert.Path.EditCount);
        AssertOnlyActuations(cert);

        var path = VesselEventPath.FromCertificate(cert);
        Assert.True(path.HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Carried, VesselEventStepKind.Transformed));
        // One freeze turned 1 water into 2 ice; the jar is then full (1 + 2 = 3), so the second freeze is held by room.
        Assert.Equal([1, 2], cert.Pressures[0]!.Snapshots[6].States[0].Vec![2]);
        Assert.Contains(cert.Pressures[0]!.RecipeDetails, d => d.Kind == VesselRecipePressureKind.RoomShort);
        var carried = Assert.Single(path.Steps, s => s.Kind == VesselEventStepKind.Carried);
        Assert.Equal((1, 1), (carried.A, carried.B)); // parcel #1 arrived in cell 1
        Assert.DoesNotContain(path.Steps, s => s.Kind == VesselEventStepKind.Moved); // nothing inside crossed a pipe
        Assert.Equal(path.Steps, VesselEventPath.FromCertificate(VesselCertify.Path(prog.Machines, cert.Path, goal)).Steps); // a pure projection
    }

    // ---- P2: lower the screen in Live ----------------------------------------------------------------

    // M0 exports a signal. M1 (Alice) sees it only while her curtain cell (0) is empty. The curtain is raised (1 unit),
    // so she starts blind; a dormant pipe can drop the curtain into its stow (cell 1). M2 (Bob) reads it, unscreened.
    private const string Curtain = """
        V 5
        T 6
        M
        C 2 1
        L n0 0
        O L0
        M
        C 1 1
        C 1 0
        P~ 0-1 1
        L n0 0
        K 0.0 ?L0:0
        M
        K 0.0
        """;

    [Fact]
    public void P2_LowerTheCurtain_LetsAliceSeeTheSignal_ByMovingTheCurtainNotHerEyes()
    {
        var prog = P(Curtain);
        var plus = VesselWords.Bit(VesselWords.After);
        var aliceSees = new VesselHoldsAt(new VesselSocketWordIn(1, 0, plus), 6);
        var goal = Goal(6, aliceSees);

        var baseline = VesselCertify.Path(prog.Machines, VesselPath.Empty, goal);
        Assert.NotEqual(VesselGoalVerdict.Reached, baseline.Verdict);
        var blind = VesselReadings.Evaluate(prog.Machines, 6, aliceSees).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Occluded), (blind.Truth, blind.Cause));

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        var cert = plan.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, cert.Verdict);
        Assert.Equal(1, cert.Path.EditCount);
        AssertOnlyActuations(cert);
        Assert.Equal((1, "recruit 0"), (cert.Path.Steps[0].MachineIndex, cert.Path.Steps[0].Edit));

        var path = VesselEventPath.FromCertificate(cert);
        Assert.Contains(path.Steps, s => s.Kind == VesselEventStepKind.Occluded && s.Machine == 1 && s.Tick == 0);
        Assert.DoesNotContain(path.Steps, s => s.Kind == VesselEventStepKind.Occluded && s.Machine == 2);
        Assert.False(cert.Pressures[0]!.Snapshots[6].States[1].IsSocketOccluded(0));

        // Editing Alice's socket directly is a View edit: never proposed, and outside Live's actuation class.
        Assert.Equal(VesselEditEffect.View | VesselEditEffect.Wiring, VesselEdits.ClassifyEdit("ungate K0"));
        Assert.False(VesselSkeletons.IsAllowedInRegime(VesselSkeletons.ClassifyVerb("ungate K0"), VesselRegime.Live));
    }

    // The converse: Alice sees at the start, and the goal is to screen her while Bob keeps reading.
    private const string Screen = """
        V 5
        T 6
        M
        C 2 1
        L n0 0
        O L0
        M
        C 1 0
        C 1 1
        P~ 1-0 1
        L n0 0
        K 0.0 ?L0:0
        M
        K 0.0
        """;

    [Fact]
    public void P2b_RaiseTheScreen_BlindsAliceWhileBobKeepsReading()
    {
        var prog = P(Screen);
        var plus = VesselWords.Bit(VesselWords.After);
        var goal = Goal(6,
            new VesselHoldsAt(new VesselViewOccluded(1, 0), 6),
            new VesselHoldsAt(new VesselSocketWordIn(2, 0, plus), 6));
        Assert.Equal(VesselGoalVerdict.NotReached, VesselCertify.Path(prog.Machines, VesselPath.Empty, goal).Verdict);

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        var cert = plan.MinimalClass[0];
        AssertOnlyActuations(cert);
        var path = VesselEventPath.FromCertificate(cert);
        Assert.True(path.HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Occluded));
        Assert.DoesNotContain(path.Steps, s => s.Kind == VesselEventStepKind.Occluded && s.Machine == 2);
    }

    // ---- P3: drain before freezing (the cheaper direct route fails) ------------------------------------

    // K=2 (water, ice). Garage (0) holds jar #1; freezer (1); the jar interior (2, cap 3) is full of water and rides
    // on #1; a drain (pipe 1) can pour water into a basin (3). Freezing turns 1 water into 2 ice, gated on the jar
    // being in the freezer, and needs one unit of room.
    private const string FullJar = """
        V 5
        T 8
        M #2
        C 1 F [1#0]
        C 1 F []
        C 3 3,0 ^1
        C 3 0,0
        P~ 0-1 1
        P~ 2-3 1 #0
        L in 2 1
        R 2#0 -> 2#1:2 ?L0:+
        """;

    [Fact]
    public void P3_DrainBeforeFreezing_CarryAloneFails_AndThePlannerFindsTheTwoStepPath()
    {
        var prog = P(FullJar);
        var frozen = new VesselOccursIn(new VesselRecipeFired(0, 0), new VesselTickWindow(1, 8));
        var goal = Goal(8, frozen);

        // The cheaper direct route: carry only. The jar arrives, freezing is payable, but there is no room.
        var carryOnly = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 1, "recruit 0")], 1), goal);
        Assert.Equal(VesselGoalVerdict.NotReached, carryOnly.Verdict);
        Assert.Contains(carryOnly.Pressures[0]!.RecipeDetails, d => d.Kind == VesselRecipePressureKind.RoomShort && d.Cell == 2);
        var cheap = VesselEventPath.FromCertificate(carryOnly);
        Assert.True(cheap.HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Carried, VesselEventStepKind.RecipeHeld));
        Assert.DoesNotContain(cheap.Steps, s => s.Kind == VesselEventStepKind.Transformed);

        var plan = VesselPlanner.Plan(prog.Machines, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        var cert = plan.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, cert.Verdict);
        Assert.Equal(2, cert.Path.EditCount);
        AssertOnlyActuations(cert);
        Assert.Contains(cert.Path.Steps, s => s.Edit == "recruit 0");
        Assert.Contains(cert.Path.Steps, s => s.Edit == "recruit 1");

        var path = VesselEventPath.FromCertificate(cert);
        Assert.True(path.HasSequence(VesselEventStepKind.Action, VesselEventStepKind.Carried, VesselEventStepKind.Transformed));
        var firstFreeze = path.Steps.First(s => s.Kind == VesselEventStepKind.Transformed);
        var carriedAt = path.Steps.First(s => s.Kind == VesselEventStepKind.Carried).Tick;
        Assert.True(firstFreeze.Tick > carriedAt); // a jar arriving freezes no earlier than the next tick
    }

    // ---- shared hooks: fiat parity and the B1 pre-tick fix ----------------------------------------------

    /// <summary>The V4 text classifier IsFiatAction used before M4B, kept verbatim as the parity oracle.</summary>
    private static bool LegacyIsFiat(string edit)
    {
        var tokens = (edit ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return true;
        var verb = tokens[0];
        if (verb is "fill" or "cap" or "mark" or "res" or "goal" or "want" or "invert" or "negate")
            return true;
        if (verb == "cell")
        {
            if (tokens.Length >= 2 && tokens[1] == "*")
                return true;
            if (tokens.Length >= 2 && tokens[1].Contains('.'))
                return false;
            for (var ti = 2; ti < tokens.Length; ti++)
            {
                var tok = tokens[ti];
                if (tok is "bag" or "fifo" or "lifo" or "B" or "F" or "L")
                    continue;
                if (tok.StartsWith('['))
                {
                    if (tok != "[]")
                        return true;
                    continue;
                }
                if (tok.Contains(',') || tok.Contains('#'))
                {
                    foreach (var part in tok.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var numStr = part.Contains(':') ? part[(part.IndexOf(':') + 1)..] : part;
                        if (!int.TryParse(numStr, out var v) || v != 0)
                            return true;
                    }
                    continue;
                }
                if (!int.TryParse(tok, out var init) || init != 0)
                    return true;
            }
        }
        return false;
    }

    [Fact]
    public void Hooks_IsFiatAction_HasFullParityWithV4_AndAddsV5LawAndContainment()
    {
        string[] v4 =
        [
            "", "   ", "fill 0 3", "fill\t0\t0", "cap 1 4", "mark 0 3", "res 0 2", "goal L0 +", "want 0 -", "invert 0", "negate 0",
            "cell *", "cell 4", "cell 4 0", "cell 4 2", "cell 4 F []", "cell 4 F [1]", "cell 4 0,0", "cell 4 1,0", "cell 4 #0:0",
            "cell 4 #1:2", "cell 0.1", "cell 0.1 [0,1]", "cell 4 bag", "cell 4 x", "cut 0", "recruit 1", "plug 0 1.0", "plug c2 ?",
            "reverse 0", "reorient 0", "width 0 2", "cost 0 2", "ungate 0", "gate 0 L0:+", "use 0 !L1", "retarget 0 1-2",
            "add 0-1 1", "spare 0-1 1 ^L0:+", "pin 0 1", "landmark n0 3", "agree L0 L1 G0", "watch c0 L0", "socket 1.0",
            "mask 0 #0", "frobnicate 3"
        ];
        foreach (var e in v4)
            Assert.True(LegacyIsFiat(e.Replace("\\t", "\t")) == VesselCertify.IsFiatAction(e.Replace("\\t", "\t")), e);

        Assert.True(VesselCertify.IsFiatAction("recipe 0 -> 1"));
        Assert.True(VesselCertify.IsFiatAction("spare R 0 -> 1 ^L0:+"));
        Assert.True(VesselCertify.IsFiatAction("hold 2 1"));
        Assert.False(VesselCertify.IsFiatAction("recruit R0"));
        Assert.False(VesselCertify.IsFiatAction("gate K0 L0:+"));
        Assert.Equal(VesselEditClass.Actuate, VesselSkeletons.ClassifyVerb("cut R0"));
    }

    [Fact]
    public void Hooks_B1_HeldStockOnAnEditedTick_ReadsTheRecordedPreTickFrame()
    {
        // A use-steered pipe whose gate stays shut; at @2 the source is refilled. Before M4B an edited tick could not
        // read the use word or the stock and answered Unknown; the recorded pre-tick frame now gives the exact answer.
        var dam = VesselParser.Parse("""
            T 4
            M
            C 8 4
            C 8 0
            P 0-1 1 ?L0:+
            L n1 9
            L n0 0
            """).Machines;
        var refill = VesselIntervention.Of(new VesselTimedEdit(0, 0, "use 0 L1"), new VesselTimedEdit(0, 2, "fill 0 5"));
        var drain = VesselIntervention.Of(new VesselTimedEdit(0, 0, "use 0 L1"), new VesselTimedEdit(0, 2, "fill 0 0"));
        var met = VesselReadings.Evaluate(dam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 2, refill)).Result;
        var unmet = VesselReadings.Evaluate(dam, 4, new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 2, drain)).Result;
        Assert.Equal(VesselTruth.Met, met.Truth);
        Assert.Equal(VesselTruth.Unmet, unmet.Truth);

        var trace = VesselPressureRead.Record(dam, 4, refill.Edits);
        Assert.Equal([2], trace.PreTickSnapshots.Keys); // tick 0 needs none: Snapshots[0] is taken after Apply(0)
        Assert.Equal(5, trace.PreTickSnapshots[2].States[0].N[0]);
    }

    [Fact]
    public void CrossCheck_BodyKeyRenumberAndCanonicalDistinctness_OnV5Laws()
    {
        var jarA = VesselParser.Parse("""
            V 5
            T 5
            M #2
            C 2 F [9#0]
            C 2 F []
            C 3 2,0 ^9
            P 0-1 1
            L in 2 1
            R 2#0 -> 2#1:2 ?L0:+
            """).Machines[0];
        var renumbered = Nouns.VesselBodyKey.RenumberCells(jarA, [2, 0, 1]);
        Assert.Equal(9, renumbered.Holds[1]);
        Assert.Equal((1, 0), (renumbered.Marks[0].PathCell, renumbered.Marks[0].RegionCell));
        Assert.Single(renumbered.Recipes);
        Assert.Equal(1, renumbered.Recipes[0].Inputs[0].Cell);
        Assert.Equal(1, renumbered.Recipes[0].Outputs[0].Cell);

        // Two Bag recipe machines differing ONLY in stoichiometry MUST produce distinct canonical body keys!
        var r1 = VesselParser.Parse("V 5\nT 2\nM #2\nC 4 2,0\nR 0#0 -> 0#1:1\n").Machines;
        var r2 = VesselParser.Parse("V 5\nT 2\nM #2\nC 4 2,0\nR 0#0 -> 0#1:2\n").Machines;
        var k1 = Nouns.VesselBodyKey.Compute(r1, Nouns.VesselNounRef.Single(0));
        var k2 = Nouns.VesselBodyKey.Compute(r2, Nouns.VesselNounRef.Single(0));
        Assert.NotEqual(k1.Structure, k2.Structure);
        Assert.NotEqual(k1.State, k2.State);
    }

    [Fact]
    public void CrossCheck_P2CrossMachineScreenProxy_AndMultiInterventionReadingClause()
    {
        // P2 across a bound proxy: M0 publishes signal, M1 (Alice) reads M2's screen via proxy C 2.0, M2 owns the physical screen & drain pipe!
        var crossScreen = VesselParser.Parse("""
            V 5
            T 6
            M
            C 4 3
            L n0 1
            O L0
            M
            C 2.0
            L n0 0
            K 0.0 ?L0:0
            M
            C 1 1
            C 2 0
            P~ 0-1 1
            O c0
            """).Machines;
        var seeSignal = new VesselHoldsAt(new VesselSocketWordIn(1, 0, VesselWords.Bit(VesselWords.After)), 6);
        var goal = new VesselPhysicalGoal(6, [new VesselGoalCase([], [], [new VesselReadingClause(seeSignal)])]);
        var plan = VesselPlanner.Plan(crossScreen, goal, VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, plan.Outcome);
        var best = plan.MinimalClass[0];
        Assert.Equal(VesselGoalVerdict.Reached, best.Verdict);
        Assert.Single(best.Path.Steps);
        Assert.Equal((2, "recruit 0"), (best.Path.Steps[0].MachineIndex, best.Path.Steps[0].Edit));

        // Multi-intervention VesselReadingClause (VesselPrevent) certified cleanly inside a SINGLE VesselCertify.Path call!
        var dam = VesselParser.Parse("""
            T 5
            M
            C 6 4
            C 6 0
            P 0-1 1 ?L0:+
            L n1 9
            """).Machines;
        var prevent = new VesselPrevent(
            new VesselArrival(0, 1),
            new VesselTickWindow(1, 5),
            VesselIntervention.Factual,
            VesselIntervention.Of(new VesselTimedEdit(0, 0, "ungate 0")));
        var preventGoal = new VesselPhysicalGoal(5, [new VesselGoalCase([], [], [new VesselReadingClause(prevent)])]);
        var cert = VesselCertify.Path(dam, VesselPath.Empty, preventGoal);
        Assert.Equal(VesselGoalVerdict.Reached, cert.Verdict);
        Assert.Single(cert.Pressures); // temporary counterfactual arm stripped cleanly from certificate!
    }

    [Fact]
    public void FinalAudit_InRegionBodyKey_RefusedCounterfactualArm_AndSameTickEditOrder()
    {
        // 1. VesselBodyKey.Compute on a V5 machine with L in MUST NOT crash, and active plain R != recruited spare R~ +!
        var jarIn = VesselParser.Parse("V 5\nT 2\nM #2\nC 2 F [9#0]\nC 2 F []\nC 3 2,0 ^9\nL in 2 1\nR 2#0 -> 2#1\n").Machines;
        var kJar = Nouns.VesselBodyKey.Compute(jarIn, Nouns.VesselNounRef.Single(0));
        Assert.NotEmpty(kJar.Structure);

        var plainR = VesselParser.Parse("V 5\nT 2\nM #2\nC 4 2,0\nR 0#0 -> 0#1\n").Machines;
        var recruitedR = VesselParser.Parse("V 5\nT 2\nM #2\nC 4 2,0\nR~ 0#0 -> 0#1 +\n").Machines;
        Assert.NotEqual(
            Nouns.VesselBodyKey.Compute(plainR, Nouns.VesselNounRef.Single(0)).Structure,
            Nouns.VesselBodyKey.Compute(recruitedR, Nouns.VesselNounRef.Single(0)).Structure);

        // 2. Refused counterfactual reading arm inside AnyOf MUST NOT poison the authored certificate's verdict!
        var simple = VesselParser.Parse("T 3\nM\nC 4 2\n").Machines;
        var badArm = VesselIntervention.Of(new VesselTimedEdit(0, 0, "fill 99 1"));
        var disj = new VesselAnyOf(
        [
            new VesselHoldsAt(new VesselCountIn(0, 0, Min: 2), 1),
            new VesselHoldsAt(new VesselCountIn(0, 0, Min: 2), 1, badArm)
        ]);
        var disjCert = VesselCertify.Path(simple, VesselPath.Empty, new VesselPhysicalGoal(3, [new VesselGoalCase([], [], [new VesselReadingClause(disj)])]));
        Assert.Equal(VesselGoalVerdict.Reached, disjCert.Verdict);

        // 3. Same-tick path edit precedes probe edit: path @1 cost 0 2, arm @1 cost 0 1 -> final cost is 1 (payable by stock 1 -> Met)!
        var gated = VesselParser.Parse("T 2\nM\nC 4 1\nC 4 0\nP 0-1 1 ?L0:+\nL n1 9\n").Machines;
        var armCost1 = VesselIntervention.Of(new VesselTimedEdit(0, 1, "cost 0 1"));
        var tend = new VesselHoldsAt(new VesselTendencyBlocked(0, 0), 1, armCost1);
        var pathCost2 = new VesselPath([new VesselTimedEdit(0, 1, "cost 0 2")], 1);
        var ordCert = VesselCertify.Path(gated, pathCost2, new VesselPhysicalGoal(2, [new VesselGoalCase([], [], [new VesselReadingClause(tend)])]));
        Assert.Equal(VesselGoalVerdict.Reached, ordCert.Verdict);
    }
}
