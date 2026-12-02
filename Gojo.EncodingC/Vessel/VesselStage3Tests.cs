using System.Text.Json;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

/// <summary>Stage 3 (S3.1–S3.6): bounded structural probe generation, Release Triad
/// (P099/P100/P106), Goal-Pursuit with obstacle/revision &amp; abandonment vs. failure,
/// selective segmentation with question-relative eclipsing, zoom triggers, reopened seams,
/// unexplained residuals, deliberately unresolved degenerate pair, and name-stripping.</summary>
public sealed class VesselStage3Tests
{
    private static readonly int Plus = VesselWords.Bit(VesselWords.After);
    private static readonly int AtMark = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

    private static string VesselDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            foreach (var candidate in new[] { Path.Combine(dir.FullName, "Gojo.EncodingC", "Vessel"), Path.Combine(dir.FullName, "Vessel") })
            {
                if (File.Exists(Path.Combine(candidate, "NextRound", "stage3_scenes.md")))
                    return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel/NextRound/stage3_scenes.md.");
    }

    private static readonly Lazy<string> Markdown = new(() =>
        File.ReadAllText(Path.Combine(VesselDir(), "NextRound", "stage3_scenes.md")));

    private static VesselAssembly Block(string heading) =>
        VesselAssembly.Of(VesselParser.Parse(VesselParser.ExtractBlocks(Markdown.Value).Single(b => b.Name == heading).Body));

    private static VesselAssembly Text(string text) => VesselAssembly.Of(VesselParser.Parse(text));

    private static VesselLaneRef L(int m, int i) => new(m, new VesselRef(VesselRefKind.Landmark, i));
    private static VesselLaneRef C(int m, int i) => new(m, new VesselRef(VesselRefKind.Cell, i));
    private static VesselLaneRef G(int m, int i) => new(m, new VesselRef(VesselRefKind.Goal, i));
    private static VesselProjection P(params VesselLaneRef[] lanes) => new(lanes);

    private static VesselAssembly Ok(VesselAssemblyResult r)
    {
        Assert.True(r.Assembly is not null, string.Join("; ", r.Refusals.Select(x => $"{x.Binding}: {x.Reason}")));
        return r.Assembly!;
    }

    private static VesselAssembly ComposeCleanDeliverStore() =>
        Ok(VesselOperators.ChainPrescribed(
            Block("seg-part-deliver"), 0, 1,
            Block("seg-part-store"), 0, 0,
            extraBindings: [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));

    private static VesselAssembly ComposeBlockedDeliverStore() =>
        Ok(VesselAssemble.Combine(
            [Block("seg-part-deliver-queued"), Block("seg-part-grant-closed"), Block("seg-part-store")],
            [
                new(2, 0, VesselSlotKind.Proxy, 0, 0, 0, 0),
                new(2, 0, VesselSlotKind.Socket, 0, 1, 0, 0)
            ]));

    private static VesselAssembly ComposeCleanWithSideEvent() =>
        Ok(VesselAssemble.Combine([ComposeCleanDeliverStore(), Block("seg-part-side-event")], []));

    private static IReadOnlyList<VesselCandidateSpec> ReleaseTriad(Func<string, string>? name = null)
    {
        name ??= s => s;
        return
        [
            new(name("last-straw"), Block("release-last-straw"), P(L(0, 1)),
                new VesselProbeRoles(Machine: 0, StoreCell: 0, TriggerCell: 1, TriggerPipe: 0, ReleasePipe: 1, ThresholdMark: 0, SparePipe: 1, ExportedCellLane: 1)),
            new(name("spark"), Block("release-spark"), P(L(0, 1)),
                new VesselProbeRoles(Machine: 0, StoreCell: 0, TriggerCell: 1, TriggerPipe: 0, ReleasePipe: 1, ThresholdMark: 0, ExportedCellLane: 1)),
            new(name("fuse"), Block("release-fuse"), P(L(0, 1)),
                new VesselProbeRoles(Machine: 0, StoreCell: 2, TriggerCell: 0, TriggerPipe: 0, ReleasePipe: 1, ThresholdMark: 0, ExportedCellLane: 1))
        ];
    }

    private static VesselPhaseContract StandardPhase(int? passageIndex = null)
    {
        var no = VesselPhaseStatus.No;
        var yes = VesselPhaseStatus.Yes;
        return new VesselPhaseContract(
            new VesselLaneTest(0, Plus),
            new VesselLaneTest(1, Plus),
            [new(no, yes)],
            [new(new(no, no), new(yes, yes)), new(new(yes, yes), new(yes, no))],
            PassageIndex: passageIndex);
    }

    // ---- S3.1 --------------------------------------------------------------------------

    [Fact]
    public void S3_1_SceneLibrary_Verifies_AndPartCompositionsMatchScenes()
    {
        var log = new List<string>();
        Assert.True(VesselVerifier.VerifyMarkdown(Markdown.Value, true, log), string.Join("\n", log.TakeLast(20)));
        Assert.DoesNotContain(log, l => l.Contains("invariance: False", StringComparison.Ordinal));
        Assert.Equal(16, VesselParser.ExtractBlocks(Markdown.Value).Count);

        static string W(VesselAssembly a) => VesselText.Write(a.Machines, 6);
        Assert.Equal(W(Block("seg-deliver-store-clean")), W(ComposeCleanDeliverStore()));
        Assert.Equal(W(Block("seg-deliver-store-blocked")), W(ComposeBlockedDeliverStore()));
        Assert.Equal(W(Block("seg-deliver-store-with-side-event")), W(ComposeCleanWithSideEvent()));
    }

    // ---- S3.2 --------------------------------------------------------------------------

    [Fact]
    public void S3_2_ReleaseTriad_AlignedBaseline_And_GeneratedLexicographicSeparation()
    {
        var triad = ReleaseTriad();
        const int ticks = 6;

        // Baseline coarse consequent (L1) is Identical untimed across all three realizations.
        var t0 = VesselOperators.View(triad[0].Assembly, triad[0].Projection, ticks);
        var t1 = VesselOperators.View(triad[1].Assembly, triad[1].Projection, ticks);
        var t2 = VesselOperators.View(triad[2].Assembly, triad[2].Projection, ticks);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(t0, t1, timing: false).Verdict);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(t1, t2, timing: false).Verdict);
        // Last Straw and Spark even match on baseline timing (both empty at t2)!
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(t0, t1, timing: true).Verdict);

        // Generated probes alone (zero hand contrast probes) separate all 3 pairs within budget.
        var res = VesselProbeGen.GenerateAndEvaluate(triad, ticks, new VesselProbeBudget(12, 24));
        Assert.Null(res.Refusal);
        Assert.Equal(0, res.HandContrastCount);
        Assert.InRange(res.GeneratedCount, 1, 12);
        Assert.Equal(3, res.Pairs.Count);
        Assert.All(res.Pairs, p =>
        {
            Assert.Equal(VesselPairVerdict.Separated, p.Verdict);
            Assert.Equal(VesselProbeSource.Generated, p.Source);
            Assert.NotNull(p.Cost);
        });

        // Pair (0, 1) Last Straw vs Spark cannot split at 0 interventions (identical timed baseline):
        // requires a 1-intervention store perturbation (FillZero/FillOne on StoreCell), untimed!
        var strawVsSpark = res.Pairs.Single(p => p.Left == 0 && p.Right == 1);
        Assert.Equal(1, strawVsSpark.Cost!.Value.Interventions);
        Assert.False(strawVsSpark.Cost.Value.RequiresTiming);
        Assert.Equal(VesselProbeRole.StoreCell, strawVsSpark.Role);

        // Fuse pairs split cheapest at 0 interventions (timing) while ALSO having 1-intervention untimed splits.
        var sparkVsFuse = res.Pairs.Single(p => p.Left == 1 && p.Right == 2);
        Assert.Equal(0, sparkVsFuse.Cost!.Value.Interventions);
        Assert.True(sparkVsFuse.Cost.Value.RequiresTiming);
        Assert.Contains(res.Ranked, r => r.Left == 1 && r.Right == 2 && !r.Cost.RequiresTiming && r.Cost.Interventions == 1);

        // Ranked list is strictly ordered lexicographically by VesselProbeCost.
        for (var i = 1; i < res.Ranked.Count; i++)
            Assert.True(res.Ranked[i - 1].Cost.CompareTo(res.Ranked[i].Cost) <= 0);
    }

    [Fact]
    public void S3_2b_JointTwoLaneOrder_OpenUnreadHygiene_ForeignTaker_And_PlugVocabulary()
    {
        // 1. Joint two-lane untimed ordering requires ObservedLanes == 2 (individual lanes match untimed).
        var ab = Text("M\nC 2 2\nC 1 0\nC 1 0\nP 0-1 1\nP 0-2 1 ?L0:+\nL n1 0\nL n2 0\nO L0 L1");
        var ba = Text("M\nC 2 2\nC 1 0\nC 1 0\nP 0-2 1\nP 0-1 1 ?L1:+\nL n1 0\nL n2 0\nO L0 L1");
        var jointRes = VesselProbeGen.GenerateAndEvaluate(
            [new("ab", ab, P(L(0, 0), L(0, 1)), new()), new("ba", ba, P(L(0, 0), L(0, 1)), new())],
            4, new VesselProbeBudget(AllowTiming: false));
        Assert.Null(jointRes.Refusal);
        var jointSplit = Assert.Single(jointRes.Ranked, r => r.JointLanes is { Count: 2 } && !r.Cost.RequiresTiming);
        Assert.Equal(2, jointSplit.Cost.ObservedLanes);
        Assert.Equal([0, 1], jointSplit.JointLanes);

        // 2. Open formal slots and unread/unknown values are NEVER behavioral splits; world refusals stay typed.
        var openSock = Text("M\nK ?\nO K0");
        var closedSock = Text("M\nC 1 1\nL n0 0\nO L0\nM\nK 0.0\nO K0");
        var openRes = VesselProbeGen.GenerateAndEvaluate(
            [new("open", openSock, P(new VesselLaneRef(0, new(VesselRefKind.Socket, 0))), new()),
             new("bound", closedSock, P(new VesselLaneRef(1, new(VesselRefKind.Socket, 0))), new())], 3);
        Assert.Equal(VesselPairVerdict.Unresolved, openRes.Pairs[0].Verdict);

        // 3. SecondForeignTaker: clean single-owner store vs already-taken store -> stitch refusal is structural, not behavioral!
        var freeStore = Block("seg-part-deliver");
        var takenStore = ComposeCleanDeliverStore();
        var takerRes = VesselProbeGen.GenerateAndEvaluate(
            [new("free", freeStore, P(L(0, 0)), new(Machine: 0, ExportedCellLane: 0)),
             new("taken", takenStore, P(L(0, 0)), new(Machine: 0, ExportedCellLane: 0))], 6);
        Assert.Null(takerRes.Refusal);
        var ftCase = Assert.Single(takerRes.Cases, c => c.Kind == VesselPerturbationKind.SecondForeignTaker);
        var ftSplit = Assert.Single(takerRes.StructuralOutcomeSplits, s => s.Case == ftCase.Index);
        Assert.Equal(VesselProbeOutcome.Ran, ftSplit.Rows[0].Outcome);
        Assert.Equal(VesselProbeOutcome.StitchRefused, ftSplit.Rows[1].Outcome);
        Assert.DoesNotContain(takerRes.Ranked, r => r.Case == ftCase.Index);

        // 4. Plug / Unplug / PlugDelayed vocabulary works end-to-end on socket-bearing rivals.
        var gated = Text("M\nC 1 1\nL n0 0\nO L0\nM\nC 1 1\nC 1 0\nK ?\nP 0-1 1 ?K0:+\nL n1 0\nO L0");
        var always = Text("M\nC 1 1\nL n0 0\nO L0\nM\nC 1 1\nC 1 0\nK ?\nP 0-1 1\nL n1 0\nO L0");
        var plugRes = VesselProbeGen.GenerateAndEvaluate(
            [new("gated", gated, P(L(1, 0)), new(Machine: 1, SocketSlot: 0, PlugPeerMachine: 0, PlugPeerLane: 0)),
             new("always", always, P(L(1, 0)), new(Machine: 1, SocketSlot: 0, PlugPeerMachine: 0, PlugPeerLane: 0))],
            6, new VesselProbeBudget(12, 24, MidTick: 3));
        Assert.Contains(plugRes.Cases, c => c.Kind == VesselPerturbationKind.Plug);
        Assert.Contains(plugRes.Cases, c => c.Kind == VesselPerturbationKind.PlugDelayed);
        Assert.Equal(VesselPairVerdict.Separated, plugRes.Pairs[0].Verdict);
    }

    // ---- S3.3 --------------------------------------------------------------------------

    [Fact]
    public void S3_3_GoalPursuit_ObstacleRevision_And_AbandonmentVsFailure()
    {
        var pursuit = Block("pursuit-obstacle-revision");
        var goalContract = new VesselExpectationContract(new VesselLaneTest(0, AtMark), ReachBy: 7);
        var bypassContract = new VesselExpectationContract(new VesselLaneTest(0, Plus), ReachBy: 7);
        var covers = new VesselFrameCover[]
        {
            new("goal", [], [G(0, 0)], Expectation: goalContract, Children: [1]),
            new("obstacle-bypass", [], [L(0, 3)], Expectation: bypassContract)
        };

        // 1. Clean completion: reaches goal at t4; parent eclipses unused obstacle sub-episode.
        var clean = VesselSegment.Segment(pursuit, covers, new VesselSegmentQuery(Horizon: 8));
        Assert.Null(clean.Refusal);
        Assert.Equal(VesselCoverStatus.Established, clean.Selected.Single(s => s.Cover == 0).Status);
        Assert.Equal(4, clean.Selected.Single(s => s.Cover == 0).Expectation!.FirstConformanceTick);
        Assert.Equal([1], clean.EclipsedCovers);
        Assert.Empty(clean.ZoomTriggers);

        // 2. Obstacle + Revision: mid-horizon cut 1 blocks primary path, backpressure recruits spare bypass P2 ->
        // reaches goal later at t6, and MidEpisodePerturbation reopens the obstacle-bypass sub-episode!
        var revised = VesselSegment.Segment(pursuit, covers, new VesselSegmentQuery(
            Edits: [new VesselTimedEdit(0, 2, "cut 1")], Horizon: 8));
        Assert.Equal(VesselCoverStatus.Established, revised.Selected.Single(s => s.Cover == 0).Status);
        Assert.Equal(6, revised.Selected.Single(s => s.Cover == 0).Expectation!.FirstConformanceTick);
        Assert.Contains(VesselZoomTrigger.MidEpisodePerturbation, revised.ZoomTriggers);
        Assert.Contains(1, revised.ReopenedCovers);
        Assert.Equal(VesselCoverStatus.Established, revised.Selected.Single(s => s.Cover == 1).Status);

        // 3. Blocked failure vs Abandonment: both miss the goal deadline, yet blocked failure has
        // persistent backpressure (b0 > 0 -> ContentionOrRefusal) whereas abandonment (driver
        // withdrawn mid-run) has zero backpressure (NO ContentionOrRefusal) — directly on the
        // expectation cover itself as well as on the pressure lane!
        var blockedEdits = new[] { new VesselTimedEdit(0, 2, "cut 1"), new VesselTimedEdit(0, 2, "cut 2") };
        var abandonEdits = new[] { new VesselTimedEdit(0, 2, "cut 0") };
        var blocked = VesselSegment.Segment(pursuit, covers, new VesselSegmentQuery(Edits: blockedEdits, Horizon: 8));
        var abandoned = VesselSegment.Segment(pursuit, covers, new VesselSegmentQuery(Edits: abandonEdits, Horizon: 8));
        Assert.Equal(VesselCoverStatus.Violated, blocked.Selected.Single(s => s.Cover == 0).Status);
        Assert.Equal(VesselCoverStatus.Violated, abandoned.Selected.Single(s => s.Cover == 0).Status);
        Assert.Contains(VesselZoomTrigger.ContentionOrRefusal, blocked.ZoomTriggers);
        Assert.DoesNotContain(VesselZoomTrigger.ContentionOrRefusal, abandoned.ZoomTriggers);
        // Check raw pressure lane L2 (b0): blocked has '+', abandoned stays at-mark '0' throughout!
        var blockedTrace = VesselOperators.View(pursuit, P(L(0, 2)), 8, blockedEdits);
        var abandonTrace = VesselOperators.View(pursuit, P(L(0, 2)), 8, abandonEdits);
        Assert.Equal(VesselVerdict.Diverges, VesselProject.Compare(blockedTrace, abandonTrace, timing: false).Verdict);

        // Blind-trial Q2 regression: a lane-only cover on M0's drain (c0 -> c1) still surfaces
        // disconnected same-machine activity (c2 <-> c3 oscillator) as UncoveredActivity residuals!
        var sameMachineHidden = Text("M\nC 3 3\nC 3 0\nC 1 1\nC 1 0\nP 0-1 1\nP 2-3 1\nP 3-2 1\nL n0 0\nL n1 0\nL n2 0\nO L0 L1");
        var drainCover = new VesselFrameCover[] { new("drain", [], [L(0, 0), L(0, 1)], Expectation: new VesselExpectationContract(new VesselLaneTest(1, Plus), ReachBy: 3)) };
        var hiddenRes = VesselSegment.Segment(sameMachineHidden, drainCover, new VesselSegmentQuery(Horizon: 6));
        Assert.Contains(hiddenRes.Residuals, r => r.Machine == 0 && r.Lane == new VesselRef(VesselRefKind.Cell, 2) && r.Reason == VesselResidualReason.UncoveredActivity);
        Assert.Contains(hiddenRes.Residuals, r => r.Machine == 0 && r.Lane == new VesselRef(VesselRefKind.Cell, 3) && r.Reason == VesselResidualReason.UncoveredActivity);
        Assert.DoesNotContain(hiddenRes.Residuals, r => r.Machine == 0 && r.Lane == new VesselRef(VesselRefKind.Cell, 0));
    }

    // ---- S3.4 --------------------------------------------------------------------------

    [Fact]
    public void S3_4_SelectiveSegmentation_Eclipsing_ZoomTriggers_Seams_And_Residuals()
    {
        var cleanScene = ComposeCleanDeliverStore();
        // Parent cover uses PassageIndex: 0 odometer corroboration (proving Slice preserves PassageSamples!).
        var cleanCovers = new VesselFrameCover[]
        {
            new("deliver-and-store", [], [L(1, 0), L(1, 1)], Phase: StandardPhase(passageIndex: 0), Children: [1, 2], Passages: [new(1, 0)]),
            new("deliver-transit", [0], [L(0, 0), C(0, 1)], Phase: StandardPhase()),
            new("store-receipt", [1], [L(1, 0), L(1, 1)], Phase: StandardPhase())
        };

        // 1. Clean coarse completion query: parent eclipses both inner covers, 0 zoom triggers, 0 residuals.
        var coarse = VesselSegment.Segment(cleanScene, cleanCovers, new VesselSegmentQuery(Horizon: 6));
        Assert.Null(coarse.Refusal);
        Assert.Equal(VesselCoverStatus.Established, coarse.Selected.Single(s => s.Cover == 0).Status);
        Assert.Equal([1, 2], coarse.EclipsedCovers);
        Assert.Empty(coarse.ReopenedCovers);
        Assert.Empty(coarse.ZoomTriggers);
        Assert.Empty(coarse.Residuals);

        // 2. Timing query reopens both children AND populates exact boundary Seams!
        var timed = VesselSegment.Segment(cleanScene, cleanCovers, new VesselSegmentQuery(RequireTiming: true, Horizon: 6));
        Assert.Contains(VesselZoomTrigger.TimingOrQuantityQuery, timed.ZoomTriggers);
        Assert.Equal([1, 2], timed.ReopenedCovers);
        Assert.Empty(timed.EclipsedCovers);
        Assert.NotEmpty(timed.Selected.Single(s => s.Cover == 2).Seams);

        // 3. Single-lane QueriedLanes reopens ONLY the child holding that lane, keeping sibling eclipsed!
        var transitQuery = VesselSegment.Segment(cleanScene, cleanCovers, new VesselSegmentQuery(QueriedLanes: [L(0, 0)], Horizon: 6));
        Assert.Equal([1], transitQuery.ReopenedCovers);
        Assert.Equal([2], transitQuery.EclipsedCovers);

        // 4. Blocked handoff scene: ContentionOrRefusal fires via backpressure and reopens children.
        var blockedScene = ComposeBlockedDeliverStore();
        var blockedCovers = new VesselFrameCover[]
        {
            new("outer", [], [L(2, 0), L(2, 1)], Phase: StandardPhase(), Children: [1]),
            new("deliver", [0], [L(0, 0), C(0, 1)], Phase: StandardPhase())
        };
        var blocked = VesselSegment.Segment(blockedScene, blockedCovers, new VesselSegmentQuery(Horizon: 6));
        Assert.Contains(VesselZoomTrigger.ContentionOrRefusal, blocked.ZoomTriggers);
        Assert.Contains(1, blocked.ReopenedCovers);

        // 5. Contested taker scene: reopens exact contested proxy Seams from binding structure, single refusal accounting!
        var contestedScene = Block("seg-deliver-store-contested");
        var contestedCovers = new VesselFrameCover[]
        {
            new("outer", [], [L(1, 0), L(1, 1)], Phase: StandardPhase(), Children: [1]),
            new("store", [], [L(1, 0), L(1, 1)], Phase: StandardPhase())
        };
        var contested = VesselSegment.Segment(contestedScene, contestedCovers, new VesselSegmentQuery(Horizon: 6));
        Assert.Contains(VesselZoomTrigger.ContentionOrRefusal, contested.ZoomTriggers);
        var reopenedOuter = contested.Selected.Single(s => s.Cover == 0);
        // Contested proxies on M1.c0 and M2.c0 are both reported structurally.
        Assert.Contains(new VesselSlotRef(1, VesselSlotKind.Proxy, 0), reopenedOuter.Seams);
        Assert.Contains(new VesselSlotRef(2, VesselSlotKind.Proxy, 0), reopenedOuter.Seams);
        Assert.DoesNotContain(contested.Residuals, r => r.Reason == VesselResidualReason.UnattributedWorldRefusal);

        // 6. Unattributed side-event scene: emits explicit UncoveredActivity residuals on M2 (ticks 1 and 2)!
        var sideScene = ComposeCleanWithSideEvent();
        var sideCovers = new VesselFrameCover[]
        {
            new("deliver-and-store", [0], [L(1, 0), L(1, 1)], Phase: StandardPhase(), Children: [1]),
            new("deliver-transit", [0, 0], [L(0, 0), C(0, 1)], Phase: StandardPhase())
        };
        var side = VesselSegment.Segment(sideScene, sideCovers, new VesselSegmentQuery(Horizon: 6));
        Assert.Contains(side.Residuals, r => r.Machine == 2 && r.Reason == VesselResidualReason.UncoveredActivity && r.ChangingTicks.SequenceEqual([1, 2]));

        // 7. Uncovered passage-only residual (flow between two C * exterior cells).
        var extFlow = Text("M\nC *\nC *\nP 0-1 1\nL t0 0\nO L0");
        var emptyCover = new VesselFrameCover[] { new("none", [], []) };
        var extRes = VesselSegment.Segment(extFlow, emptyCover, new VesselSegmentQuery(Horizon: 4));
        Assert.Contains(extRes.Residuals, r => r.Machine == 0 && r.Reason == VesselResidualReason.UncoveredPassage && r.Pipe == 0);

        // 8. MarginalFit, CompetingBindingsDisagree (alternatives + overlap), and UndecidedCoarseJoin.
        var marginal = VesselSegment.Segment(cleanScene, cleanCovers, new VesselSegmentQuery(
            MarginalEdits: [new VesselTimedEdit(0, 0, "cut 0")], Horizon: 6));
        Assert.Contains(VesselZoomTrigger.MarginalFit, marginal.ZoomTriggers);

        var altBroken = Text("M\nC 1 0\nC 1 0\nP 0-1 1\nL t0 0\nL b0 0\nO c1 L0 L1\nM\nC 0.0\nC 2 0\nK 0.1\nP 0-1 1 ?K0:+\nL t0 0\nL n1 0\nO L0 L1 c1");
        var competing = VesselSegment.Segment(cleanScene, cleanCovers, new VesselSegmentQuery(
            Alternatives: [altBroken], Horizon: 6));
        Assert.Contains(VesselZoomTrigger.CompetingBindingsDisagree, competing.ZoomTriggers);

        var undecidedAssm = Text("M\nK ?\nO K0");
        var undecidedCovers = new VesselFrameCover[]
        {
            new("open", [], [new(0, new(VesselRefKind.Socket, 0))], Expectation: new VesselExpectationContract(new VesselLaneTest(0, Plus)))
        };
        var undecided = VesselSegment.Segment(undecidedAssm, undecidedCovers, new VesselSegmentQuery(Horizon: 4));
        Assert.Contains(VesselZoomTrigger.UndecidedCoarseJoin, undecided.ZoomTriggers);
    }

    // ---- S3.5 --------------------------------------------------------------------------

    [Fact]
    public void S3_5_BudgetCaps_HandVsGeneratedSeparation_And_DeliberatelyUnresolvedPair()
    {
        var pairA = Block("degen-pair-a");
        var pairB = Block("degen-pair-b");
        var specs = new VesselCandidateSpec[]
        {
            new("a", pairA, P(L(0, 0), C(0, 2)), new(Machine: 0, StoreCell: 0, ReleasePipe: 1, ExportedCellLane: 1)),
            new("b", pairB, P(L(0, 0), C(0, 2)), new(Machine: 0, StoreCell: 0, ReleasePipe: 1, ExportedCellLane: 1))
        };

        // 1. Over-cap budgets are refused cleanly as data (never silently widened).
        Assert.NotNull(VesselProbeGen.GenerateAndEvaluate(specs, 6, new VesselProbeBudget(MaxCases: 13)).Refusal);
        Assert.NotNull(VesselProbeGen.GenerateAndEvaluate(specs, 25, new VesselProbeBudget(12, 24)).Refusal);
        Assert.NotNull(VesselProbeGen.GenerateAndEvaluate(specs, 6, new VesselProbeBudget(12, 25)).Refusal);
        Assert.NotNull(VesselSegment.Segment(pairA, [], new VesselSegmentQuery(Horizon: 25)).Refusal);
        Assert.NotNull(VesselSegment.Segment(pairA, [], new VesselSegmentQuery(MaxCovers: 9)).Refusal);

        // 2. Deliberately unresolved degenerate pair stays Unresolved ("not split within budget") under generated probes!
        var unsplit = VesselProbeGen.GenerateAndEvaluate(specs, 6, new VesselProbeBudget(12, 24));
        Assert.Null(unsplit.Refusal);
        Assert.Equal(0, unsplit.HandContrastCount);
        Assert.InRange(unsplit.GeneratedCount, 1, 12);
        var pair = Assert.Single(unsplit.Pairs);
        Assert.Equal(VesselPairVerdict.Unresolved, pair.Verdict);
        Assert.Contains("not split within budget", pair.Scope, StringComparison.Ordinal);

        // 3. A separately counted HandContrast probe (waking B's hidden spare) splits them cleanly with Kind == null!
        var hand = new[]
        {
            new VesselHandProbe("wake-hidden-spare",
            [
                [],
                [new VesselTimedEdit(0, 0, "recruit 2")]
            ])
        };
        var withHand = VesselProbeGen.GenerateAndEvaluate(specs, 6, new VesselProbeBudget(12, 24), hand);
        Assert.Null(withHand.Refusal);
        Assert.Equal(unsplit.GeneratedCount, withHand.GeneratedCount);
        Assert.Equal(1, withHand.HandContrastCount);
        var splitPair = Assert.Single(withHand.Pairs);
        Assert.Equal(VesselPairVerdict.Separated, splitPair.Verdict);
        Assert.Equal(VesselProbeSource.HandContrast, splitPair.Source);
        Assert.Null(splitPair.Kind);
    }

    // ---- S3.6 --------------------------------------------------------------------------

    [Fact]
    public void S3_6_ByteLevelJsonNameStrippingInvariance()
    {
        byte[] Snapshot(Func<string, string> name)
        {
            var triad = ReleaseTriad(name);
            var hand = new[] { new VesselHandProbe(name("hand-check"), [[new VesselTimedEdit(0, 0, "fill 0 0")], [new VesselTimedEdit(0, 0, "fill 0 0")], [new VesselTimedEdit(0, 0, "fill 2 0")]]) };
            var probeResult = VesselProbeGen.GenerateAndEvaluate(triad, 6, new VesselProbeBudget(12, 24), hand);

            var cleanScene = ComposeCleanDeliverStore();
            var covers = new VesselFrameCover[]
            {
                new(name("outer"), [], [L(1, 0), L(1, 1)], Phase: StandardPhase(passageIndex: 0), Children: [1, 2], Passages: [new(1, 0)]),
                new(name("transit"), [0], [L(0, 0), C(0, 1)], Phase: StandardPhase()),
                new(name("store"), [1], [L(1, 0), L(1, 1)], Phase: StandardPhase())
            };
            var segCoarse = VesselSegment.Segment(cleanScene, covers, new VesselSegmentQuery(Horizon: 6));
            var segTimed = VesselSegment.Segment(cleanScene, covers, new VesselSegmentQuery(RequireTiming: true, Horizon: 6));
            var side = VesselSegment.Segment(ComposeCleanWithSideEvent(), [new(name("outer"), [0], [L(1, 0), L(1, 1)], Phase: StandardPhase())], new VesselSegmentQuery(Horizon: 6));
            var prov = VesselExpectation.Provenance(Block("seg-part-deliver").Machines[0], new VesselDerivation(name("deliver-origin"), ["cell 1 1", "cell 1 0", "add 0-1 1"]));

            return JsonSerializer.SerializeToUtf8Bytes(new { probeResult, segCoarse, segTimed, side, prov.Verdict, prov.RefusedStep });
        }

        var rng = new Random(20261202);
        var baseline = Snapshot(s => s);
        var stripped = Snapshot(_ => $"tok_{rng.Next():x8}");
        Assert.Equal(baseline, stripped);
    }
}
