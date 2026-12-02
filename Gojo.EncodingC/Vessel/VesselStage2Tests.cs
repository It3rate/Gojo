using System.Text.Json;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

/// <summary>Stage 2 (S2.1–S2.7): passive expectation machines, defaults and deviations,
/// contextual reuse, REFINE, and name-stripping, over <c>NextRound/stage2_expectations.md</c>.</summary>
public sealed class VesselStage2Tests
{
    private const int Ticks = 7;
    private static readonly int Plus = VesselWords.Bit(VesselWords.After);
    private static readonly int AtMark = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);
    private static readonly int NotAbove = AtMark | VesselWords.Bit(VesselWords.Before);

    private static string VesselDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            foreach (var candidate in new[] { Path.Combine(dir.FullName, "Gojo.EncodingC", "Vessel"), Path.Combine(dir.FullName, "Vessel") })
            {
                if (File.Exists(Path.Combine(candidate, "NextRound", "stage2_expectations.md")))
                    return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel/NextRound/stage2_expectations.md.");
    }

    private static readonly Lazy<string> Markdown = new(() =>
        File.ReadAllText(Path.Combine(VesselDir(), "NextRound", "stage2_expectations.md")));

    /// <summary>Headings are only used here, by the test, to find a block.</summary>
    private static VesselAssembly Block(string heading) =>
        VesselAssembly.Of(VesselParser.Parse(VesselParser.ExtractBlocks(Markdown.Value).Single(b => b.Name == heading).Body));

    private static VesselAssembly Text(string text) => VesselAssembly.Of(VesselParser.Parse(text));

    private static VesselLaneRef L(int m, int i) => new(m, new VesselRef(VesselRefKind.Landmark, i));
    private static VesselLaneRef C(int m, int i) => new(m, new VesselRef(VesselRefKind.Cell, i));
    private static VesselLaneRef G(int m, int i) => new(m, new VesselRef(VesselRefKind.Goal, i));
    private static VesselProjection P(params VesselLaneRef[] lanes) => new(lanes);
    private static VesselPartBinding Proxy(int part, int machine, int slot, int peerPart, int peerMachine, int lane) =>
        new(part, machine, VesselSlotKind.Proxy, slot, peerPart, peerMachine, lane);
    private static VesselPartBinding Socket(int part, int machine, int slot, int peerPart, int peerMachine, int lane) =>
        new(part, machine, VesselSlotKind.Socket, slot, peerPart, peerMachine, lane);

    private static VesselAssembly Ok(VesselAssemblyResult r)
    {
        Assert.True(r.Assembly is not null, string.Join("; ", r.Refusals.Select(x => $"{x.Binding}: {x.Reason}")));
        return r.Assembly!;
    }

    // Contracts, declared before any run.
    private static readonly VesselExpectationContract Holds = new(new VesselLaneTest(0, AtMark));
    private static readonly VesselExpectationContract WithinStrength = new(new VesselLaneTest(0, NotAbove));
    private static VesselExpectationContract EmptyBy(int tick) => new(new VesselLaneTest(0, AtMark), ReachBy: tick);

    // Attachments.
    private static VesselAssembly WithRetention(VesselAssembly body) =>
        Ok(VesselExpectation.Attach(body, Block("expect-retention"), [Proxy(1, 0, 0, 0, 0, 0)]));
    private static VesselAssembly WithDrainage(VesselAssembly body) =>
        Ok(VesselExpectation.Attach(body, Block("expect-drainage"), [Proxy(1, 0, 0, 0, 0, 0)]));
    private static VesselAssembly BoxWithExpectations(string box) =>
        Ok(VesselExpectation.AttachAll(Block(box),
        [
            (Block("expect-retention"), [Proxy(1, 0, 0, 0, 0, 0)]),
            (Block("expect-support"), [Proxy(1, 0, 0, 0, 0, 1), Proxy(1, 0, 1, 0, 0, 2)])
        ]));
    private static VesselAssembly SitOn(VesselAssembly boxWithExpectations) =>
        Ok(VesselOperators.Nest([boxWithExpectations, Block("sitter")], [Proxy(1, 0, 0, 0, 0, 1)]));
    private static VesselAssembly WithAcceptance(VesselAssembly delivery) =>
        Ok(VesselExpectation.Attach(delivery, Block("expect-acceptance"), [Socket(1, 0, 0, 0, 0, 1), Socket(1, 0, 1, 0, 0, 2)]));
    private static VesselAssembly LeafWithCourse() =>
        Ok(VesselExpectation.Attach(Block("leaf-tree"), Block("expect-natural-course"), [Proxy(1, 0, 0, 0, 0, 0), Socket(1, 0, 0, 0, 0, 1)]));

    private static VesselExpectationEvidence Read(VesselExpectationContract c, VesselAssembly a, VesselLaneRef lane, IReadOnlyList<VesselTimedEdit>? edits = null) =>
        VesselExpectation.Evaluate(c, a, P(lane), Ticks, edits);

    private static readonly VesselTimedEdit[] Clog = [new(0, 0, "cut 0")];

    // ---- S2.1 --------------------------------------------------------------------------

    [Fact]
    public void S2_1_Library_Verifies_AndScenesMatchTheirComposition()
    {
        var log = new List<string>();
        Assert.True(VesselVerifier.VerifyMarkdown(Markdown.Value, true, log), string.Join("\n", log.TakeLast(20)));
        Assert.DoesNotContain(log, l => l.Contains("invariance: False", StringComparison.Ordinal));
        Assert.Equal(22, VesselParser.ExtractBlocks(Markdown.Value).Count);

        static string W(VesselAssembly a) => VesselText.Write(a.Machines, Ticks);
        Assert.Equal(W(Block("scene-intact-bucket")), W(WithRetention(Block("bucket-intact"))));
        Assert.Equal(W(Block("scene-broken-bucket")), W(WithRetention(Block("bucket-leaky"))));
        Assert.Equal(W(Block("scene-colander")), W(WithDrainage(Block("bucket-leaky"))));
        Assert.Equal(W(Block("scene-flimsy-sit")), W(SitOn(BoxWithExpectations("box-flimsy"))));
        Assert.Equal(W(Block("scene-acceptance-decoy")), W(WithAcceptance(Block("deliver-prefilled"))));
        Assert.Equal(W(Block("scene-leaf")), W(LeafWithCourse()));
    }

    // ---- S2.2 --------------------------------------------------------------------------

    [Fact]
    public void S2_2_Attach_IsPassive_AndRefusesTakers_Offerers_AndReaders()
    {
        var body = Block("bucket-leaky");
        var attached = WithRetention(body);
        var passive = VesselExpectation.CheckPassivity(attached, [1], Ticks);
        Assert.Equal(VesselPassivityVerdict.Passive, passive.Verdict);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(
            VesselOperators.View(body, P(C(0, 0)), Ticks), VesselOperators.View(attached, P(C(0, 0)), Ticks), timing: true).Verdict);

        // A taking and an offering "expectation" are refused by the material law.
        var taking = VesselExpectation.Attach(body, Text("M\nC ?\nC 3 0\nP 0-1 1\nL n1 0\nO L0"), [Proxy(1, 0, 0, 0, 0, 0)]);
        var offering = VesselExpectation.Attach(body, Text("M\nC ?\nC 1 1\nP 1-0 1\nO c1"), [Proxy(1, 0, 0, 0, 0, 0)]);
        Assert.Null(taking.Assembly);
        Assert.Null(offering.Assembly);

        // A body that would read the expectation is refused by the causal law.
        var reader = Text("M\nC 1 1\nC 1 0\nK ?\nP 0-1 1 ?K0:+\nO c1");
        var read = VesselExpectation.Attach(reader, Block("expect-retention"), [Proxy(1, 0, 0, 0, 0, 0), Socket(0, 0, 0, 1, 0, 0)]);
        Assert.Null(read.Assembly);
        Assert.Contains("never read back", read.Refusals[0].Reason, StringComparison.Ordinal);

        // Stage-1 B1 regression: a sibling later wired to the expectation's word is caught by the audit.
        var store = Text("M\nC 1 1\nC 1 0\nK ?\nP 0-1 1 ?K0:+\nL t0 0\nO L0");
        var driven = Ok(VesselOperators.Nest([attached, store], [Socket(1, 0, 0, 0, 1, 0)]));
        var audit = VesselExpectation.CheckPassivity(driven, [0, 1], Ticks);
        Assert.Equal((VesselPassivityVerdict.Read, 2), (audit.Verdict, audit.Machine));

        // Stage-1 C2 regression: turning the attached reader into an injector is refused by TryEdit,
        // plugging a body socket back onto its passive observer is also refused by TryEdit,
        // and a hand-built injector is caught as Taking by the audit.
        var withCell = Ok(VesselAssemble.TryEdit(attached, 1, "cell 1 1"));
        var inject = VesselAssemble.TryEdit(withCell, 1, "add 1-0 1");
        Assert.Null(inject.Assembly);
        Assert.Contains("reader into a taker", inject.Refusals[0].Reason, StringComparison.Ordinal);

        var bodyWithOpenSocket = Ok(VesselExpectation.Attach(reader, Block("expect-retention"), [Proxy(1, 0, 0, 0, 0, 0)]));
        var feedbackLoop = VesselAssemble.TryEdit(bodyWithOpenSocket, 0, "plug K0 1.0");
        Assert.Null(feedbackLoop.Assembly);
        Assert.Contains("passively observes", feedbackLoop.Refusals[0].Reason, StringComparison.Ordinal);

        // Passivity audit also works under body probe edits (e.g. Clog).
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(attached, [1], Ticks, Clog).Verdict);
        Assert.Equal(VesselPassivityVerdict.Unresolved, VesselExpectation.CheckPassivity(attached, [1], Ticks, [new(1, 0, "mark 0 1")]).Verdict);

        var injector = Ok(VesselAssemble.Combine([body, Text("M\nC ?\nC 1 1\nP 1-0 1\nL n0 2\nO L0")], [Proxy(1, 0, 0, 0, 0, 0)]));
        var caught = VesselExpectation.CheckPassivity(injector, [1], Ticks);
        Assert.Equal((VesselPassivityVerdict.Taking, 1, 0), (caught.Verdict, caught.Machine, caught.Slot));
    }

    // ---- S2.3 --------------------------------------------------------------------------

    [Fact]
    public void S2_3_BrokenBucket_And_Colander_ShareABody_ButNotAVerdict()
    {
        var intact = WithRetention(Block("bucket-intact"));
        var broken = WithRetention(Block("bucket-leaky"));
        var colander = WithDrainage(Block("bucket-leaky"));

        // Byte-identical body structure and body trace.
        Assert.Equal(VesselText.WriteMachine(broken.Machines[0]), VesselText.WriteMachine(colander.Machines[0]));
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(
            VesselOperators.View(broken, P(C(0, 0)), Ticks), VesselOperators.View(colander, P(C(0, 0)), Ticks), timing: true).Verdict);

        var i = Read(Holds, intact, G(1, 0));
        var b = Read(Holds, broken, G(1, 0));
        var c = Read(Holds, colander, L(1, 2));
        Assert.Equal(VesselExpectationVerdict.Conforming, i.Verdict);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Deviated, 1), (b.Verdict, b.Cause, b.FirstDeviationTick));
        Assert.Equal(VesselExpectationVerdict.Conforming, c.Verdict);
        var course = Read(EmptyBy(4), colander, L(1, 0));
        Assert.Equal((VesselExpectationVerdict.Conforming, 3), (course.Verdict, course.FirstConformanceTick));

        // Projection-independent WorldRevision matches across two distinct Views of the same run.
        var viewA = VesselOperators.View(colander, P(L(1, 0)), Ticks);
        var viewB = VesselOperators.View(colander, P(L(1, 2)), Ticks);
        Assert.Equal(VesselExpectation.Evaluate(EmptyBy(4), viewA).WorldRevision, VesselExpectation.Evaluate(Holds, viewB).WorldRevision);
        Assert.NotEqual(0u, c.WorldRevision);

        // Course with optional Breach lane (single contract checking attainment + missed-deadline latch).
        var courseWithBreach = new VesselExpectationContract(new VesselLaneTest(0, AtMark), ReachBy: 4, Breach: new VesselLaneTest(1, Plus));
        Assert.Equal(VesselExpectationVerdict.Conforming, VesselExpectation.Evaluate(courseWithBreach, colander, P(L(1, 0), L(1, 2)), Ticks).Verdict);
        var missedFirst = VesselExpectation.Evaluate(courseWithBreach, colander, P(L(1, 0), L(1, 2)), Ticks, Clog);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.DeadlineMissed, 4),
            (missedFirst.Verdict, missedFirst.Cause, missedFirst.FirstDeviationTick));
        var breachedFirst = VesselExpectation.Evaluate(
            new VesselExpectationContract(new VesselLaneTest(0, AtMark), ReachBy: 6, Breach: new VesselLaneTest(1, Plus)),
            colander, P(L(1, 0), L(1, 2)), Ticks, Clog);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Breached, 5),
            (breachedFirst.Verdict, breachedFirst.Cause, breachedFirst.FirstDeviationTick));

        // Transient-empty then refill before horizon triggers Relapsed under reach-then-hold.
        var relapsed = Read(EmptyBy(4), colander, L(1, 0), [new(0, 4, "fill 0 2")]);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Relapsed, 4, 3),
            (relapsed.Verdict, relapsed.Cause, relapsed.FirstDeviationTick, relapsed.FirstConformanceTick));

        // Short horizon and inverted course window return Unresolved / Horizon.
        Assert.Equal((VesselExpectationVerdict.Unresolved, VesselExpectationCause.Horizon),
            (VesselExpectation.Evaluate(EmptyBy(4), colander, P(L(1, 0)), 2).Verdict,
             VesselExpectation.Evaluate(EmptyBy(4), colander, P(L(1, 0)), 2).Cause));
        Assert.Equal((VesselExpectationVerdict.Unresolved, VesselExpectationCause.Horizon),
            (VesselExpectation.Evaluate(new VesselExpectationContract(new VesselLaneTest(0, AtMark), HoldFrom: 4, ReachBy: 2), colander, P(L(1, 0)), Ticks).Verdict,
             VesselExpectation.Evaluate(new VesselExpectationContract(new VesselLaneTest(0, AtMark), HoldFrom: 4, ReachBy: 2), colander, P(L(1, 0)), Ticks).Cause));

        // Clog the shared drain: both verdicts flip.
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, broken, G(1, 0), Clog).Verdict);
        var clogged = Read(Holds, colander, L(1, 2), Clog);
        Assert.Equal((VesselExpectationVerdict.Deviating, 5), (clogged.Verdict, clogged.FirstDeviationTick));
        var cloggedCourse = Read(EmptyBy(4), colander, L(1, 0), Clog);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.DeadlineMissed, 4),
            (cloggedCourse.Verdict, cloggedCourse.Cause, cloggedCourse.FirstDeviationTick));

        // Provenance pairs each body with its build history without any verdict reading it.
        var bucket = new VesselDerivation("bucket", ["cell 3 3", "cell *", "watch c0"]);
        var brokenBucket = new VesselDerivation("broken bucket", ["cell 3 3", "cell *", "watch c0", "add 0-1 1"]);
        var colanderBuild = new VesselDerivation("colander", ["cell 3 3", "cell *", "add 0-1 1", "watch c0"]);
        var leaky = Block("bucket-leaky").Machines[0];
        Assert.Equal(VesselProvenanceVerdict.Reproduces, VesselExpectation.Provenance(leaky, brokenBucket).Verdict);
        Assert.Equal(VesselProvenanceVerdict.Reproduces, VesselExpectation.Provenance(leaky, colanderBuild).Verdict);
        Assert.Equal(VesselProvenanceVerdict.Differs, VesselExpectation.Provenance(leaky, bucket).Verdict);
        var index = new VesselPartialIndex().Add(brokenBucket).Add(colanderBuild);
        var asBuilt = index.Query(Block("bucket-intact").Machines[0]);
        var exact = Assert.Single(asBuilt, m => m.Kind == VesselPartialMatchKind.Exact);
        Assert.Equal((brokenBucket.Target, 3), (exact.Entry.Target, exact.Entry.Prefix));   // a broken bucket was a whole bucket first
    }

    // ---- S2.4 --------------------------------------------------------------------------

    [Fact]
    public void S2_4_SturdyAndFlimsyBox_UnderSitOn()
    {
        var sturdy = BoxWithExpectations("box-sturdy");
        var flimsy = BoxWithExpectations("box-flimsy");
        var exterior = P(C(0, 0), C(0, 1), L(0, 0), L(0, 1));
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(
            VesselOperators.View(sturdy, exterior, Ticks), VesselOperators.View(flimsy, exterior, Ticks), timing: true).Verdict);
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, flimsy, G(1, 0)).Verdict);     // dormant: still a box

        var s = SitOn(sturdy);
        var f = SitOn(flimsy);
        Assert.NotEqual(VesselVerdict.Identical, VesselProject.Compare(
            VesselOperators.View(s, exterior, Ticks), VesselOperators.View(f, exterior, Ticks), timing: true).Verdict);

        Assert.Equal(VesselExpectationVerdict.Conforming, Read(WithinStrength, s, L(2, 0)).Verdict);
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, s, L(0, 1)).Verdict);           // no rupture
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, s, G(1, 0)).Verdict);           // contents kept

        var support = Read(WithinStrength, f, L(2, 0));
        var rupture = Read(Holds, f, L(0, 1));
        var retention = Read(Holds, f, G(1, 0));
        Assert.Equal((VesselExpectationVerdict.Deviating, 3), (support.Verdict, support.FirstDeviationTick));
        Assert.Equal((VesselExpectationVerdict.Deviating, 4), (rupture.Verdict, rupture.FirstDeviationTick));
        Assert.Equal((VesselExpectationVerdict.Deviating, 4), (retention.Verdict, retention.FirstDeviationTick));

        // The box's own expectation stays attached and passive under the load; nothing reclassifies it.
        // AttachAll nests each attachment one level deeper: retention at [0,0,1], support at [0,1].
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(f, [0, 0, 1], Ticks).Verdict);
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(f, [0, 1], Ticks).Verdict);
        Assert.Equal(VesselPassivityVerdict.Unresolved, VesselExpectation.CheckPassivity(f, [0, 2], Ticks).Verdict);
        Assert.Equal(VesselText.WriteMachine(Block("expect-retention").Machines[0]).Replace("C ?", "C 0.0", StringComparison.Ordinal),
            VesselText.WriteMachine(f.Machines[1]));
    }

    // ---- S2.5 --------------------------------------------------------------------------

    [Fact]
    public void S2_5_Refine_PassesWithScope_FailsWithWitness_UnresolvedOtherwise()
    {
        var retention = P(G(1, 0));
        var reinforced = WithRetention(Text("M\nC 5 3\nC *\nO c0"));
        var pass = VesselRefine.Check(Holds, reinforced, retention, [[], [new VesselTimedEdit(0, 0, "fill 0 5")]], Ticks);
        Assert.Equal(VesselRefineVerdict.Refines, pass.Verdict);
        Assert.Equal(2, pass.Cases.Count);
        Assert.Contains("2 declared probe(s)", pass.Scope, StringComparison.Ordinal);

        var leak = VesselRefine.Check(Holds, WithRetention(Block("bucket-leaky")), retention, [[]], Ticks);
        Assert.Equal((VesselRefineVerdict.Violated, VesselRefineCause.Deviated, 0, 1), (leak.Verdict, leak.Cause, leak.FirstViolatingProbe, leak.FirstViolatingTick));
        var lateLeak = VesselRefine.Check(Holds, WithRetention(Block("bucket-intact")), retention,
            [[], [new VesselTimedEdit(0, 2, "add 0-1 1")]], Ticks);
        Assert.Equal((VesselRefineVerdict.Violated, 1, 2), (lateLeak.Verdict, lateLeak.FirstViolatingProbe, lateLeak.FirstViolatingTick));

        // Delivery: a relayed delivery refines the parent's occurrence/custody contract; a withheld one does not.
        var no = VesselPhaseStatus.No;
        var yes = VesselPhaseStatus.Yes;
        var delivery = new VesselPhaseContract(new VesselLaneTest(0, Plus), new VesselLaneTest(1, Plus),
            [new(no, yes)], [new(new(no, no), new(yes, yes)), new(new(yes, yes), new(yes, no))]);
        var lanes = P(L(0, 2), L(0, 3));
        Assert.Equal(VesselRefineVerdict.Refines, VesselRefine.Check(delivery, Block("deliver-genuine"), P(L(0, 2), L(0, 3)), [[]], Ticks).Verdict);
        var relayed = VesselRefine.Check(delivery, Block("deliver-relayed"), lanes, [[]], Ticks);
        Assert.Equal(VesselRefineVerdict.Refines, relayed.Verdict);
        Assert.Equal(3, relayed.Cases[0].Phase!.Tick);
        var withheld = VesselRefine.Check(delivery, Block("deliver-withheld"), lanes, [[]], Ticks);
        Assert.Equal((VesselRefineVerdict.Violated, VesselRefineCause.NotDelivered, 0, Ticks),
            (withheld.Verdict, withheld.Cause, withheld.FirstViolatingProbe, withheld.FirstViolatingTick));

        // Refused probes, missing role mappings, and empty suites never refine.
        var refused = VesselRefine.Check(Holds, reinforced, retention, [[], [new VesselTimedEdit(0, 0, "width 9 1")]], Ticks);
        Assert.Equal((VesselRefineVerdict.Unresolved, VesselRefineCause.RefusedProbe), (refused.Verdict, refused.Cause));
        var missing = VesselRefine.Check(Holds, reinforced, [new VesselRefineProbe(retention, Ticks), new VesselRefineProbe(null, Ticks)]);
        Assert.Equal((VesselRefineVerdict.Unresolved, VesselRefineCause.MissingProbe), (missing.Verdict, missing.Cause));
        Assert.Equal(VesselRefineCause.NoProbes, VesselRefine.Check(Holds, reinforced, retention, [], Ticks).Cause);
    }

    // ---- S2.6 --------------------------------------------------------------------------

    [Fact]
    public void S2_6_SeasonalLeaf_And_Acceptance()
    {
        var leaf = LeafWithCourse();
        var winter = Read(Holds, leaf, L(1, 1));
        Assert.Equal(VesselExpectationVerdict.Conforming, winter.Verdict);
        var fell = Read(new VesselExpectationContract(new VesselLaneTest(0, Plus), ReachBy: 5), leaf, L(1, 0));
        Assert.Equal((VesselExpectationVerdict.Conforming, 4), (fell.Verdict, fell.FirstConformanceTick));   // dropped in winter

        var tear = Read(Holds, leaf, L(1, 1), [new VesselTimedEdit(0, 1, "recruit 2")]);
        Assert.Equal((VesselExpectationVerdict.Deviating, 2), (tear.Verdict, tear.FirstDeviationTick));      // torn in summer
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(leaf, [1], Ticks).Verdict);

        var genuine = WithAcceptance(Block("deliver-genuine"));
        var decoy = WithAcceptance(Block("deliver-prefilled"));
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, genuine, L(1, 0)).Verdict);
        var flagged = Read(Holds, decoy, L(1, 0));
        Assert.Equal((VesselExpectationVerdict.Deviating, 1), (flagged.Verdict, flagged.FirstDeviationTick));
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(decoy, [1], Ticks).Verdict);

        // Stretch 2 (Codex cherry-pick): Box of Fragile Eggs — outer support conforms while
        // distinct interior fragility threshold deviates with rupture passage witness.
        var eggs = Block("box-of-fragile-eggs");
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, eggs, G(2, 0)).Verdict);  // outer box retains
        Assert.Equal(VesselExpectationVerdict.Conforming, Read(Holds, eggs, G(3, 0)).Verdict);  // outer support within strength
        var interior = Read(Holds, eggs, G(4, 0));
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Deviated, 2),
            (interior.Verdict, interior.Cause, interior.FirstDeviationTick));                    // eggs break at t2
        var interiorLoss = Read(Holds, eggs, L(0, 3));
        Assert.Equal((VesselExpectationVerdict.Deviating, 2), (interiorLoss.Verdict, interiorLoss.FirstDeviationTick));

        // Early Unknown followed by a definite violation on an invariant: definite violation wins.
        var lateFailSocket = Text("M\nC 2 2\nC *\nP 0-1 1\nL n0 1\nO L0\nM\nK 0.0\nG K0 +\nO G0");
        var definiteAfterUnknown = Read(Holds, lateFailSocket, G(1, 0));
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Deviated, 2),
            (definiteAfterUnknown.Verdict, definiteAfterUnknown.Cause, definiteAfterUnknown.FirstDeviationTick));
    }

    // ---- S2.7 --------------------------------------------------------------------------

    private static string Everything(Func<string, string> name)
    {
        var evidence = new List<object>
        {
            Read(Holds, WithRetention(Block("bucket-leaky")), G(1, 0)),
            Read(Holds, WithDrainage(Block("bucket-leaky")), L(1, 2), Clog),
            Read(WithinStrength, SitOn(BoxWithExpectations("box-flimsy")), L(2, 0)),
            Read(Holds, LeafWithCourse(), L(1, 1), [new VesselTimedEdit(0, 1, "recruit 2")]),
            VesselRefine.Check(Holds, WithRetention(Block("bucket-leaky")), P(G(1, 0)), [[]], Ticks)
        };
        foreach (var d in new[]
                 {
                     new VesselDerivation(name("broken bucket"), ["cell 3 3", "cell *", "watch c0", "add 0-1 1"]),
                     new VesselDerivation(name("colander"), ["cell 3 3", "cell *", "add 0-1 1", "watch c0"])
                 })
        {
            var p = VesselExpectation.Provenance(Block("bucket-leaky").Machines[0], d);
            evidence.Add(new { p.Verdict, p.RefusedStep });
        }
        var table = VesselCandidates.EvaluateCandidates(
            [new VesselCandidate(name("broken"), new VesselProgram(Ticks, [.. WithRetention(Block("bucket-leaky")).Machines]), P(C(0, 0), G(1, 0))),
             new VesselCandidate(name("colander"), new VesselProgram(Ticks, [.. WithDrainage(Block("bucket-leaky")).Machines]), P(C(0, 0), L(1, 2)))],
            [new VesselRoleProbe(name("as built"), name("no change"), [[], []])], Ticks);
        evidence.Add(table);
        return JsonSerializer.Serialize(evidence);
    }

    [Fact]
    public void S2_7_NameStripping_And_FourUnknowns()
    {
        var rng = new Random(20261204);
        Assert.Equal(Everything(n => n), Everything(_ => $"x{rng.Next():x8}"));

        var template = Block("expect-retention");
        var open = VesselExpectation.Evaluate(Holds, template, P(C(0, 0)), Ticks);
        var unknown = VesselExpectation.Evaluate(Holds, template, P(G(0, 0)), Ticks);
        var absent = VesselExpectation.Evaluate(Holds, template, P(G(0, 4)), Ticks);
        var absentLane = VesselExpectation.Evaluate(new VesselExpectationContract(new VesselLaneTest(3, AtMark)), template, P(G(0, 0)), Ticks);
        var refused = Read(Holds, WithRetention(Block("bucket-leaky")), G(1, 0), [new VesselTimedEdit(0, 0, "width 9 1")]);
        var world = VesselExpectation.Evaluate(Holds, Text("M\nC 3 3\nO c0 c0\nM\nC 0.0\nC 3 0\nP 0-1 1\nM\nC 0.1\nC 3 0\nP 0-1 1"), P(C(1, 1)), Ticks);

        Assert.Equal(VesselExpectationCause.OpenSlot, open.Cause);
        Assert.Equal(VesselExpectationCause.Unknown, unknown.Cause);
        Assert.Equal(VesselExpectationCause.AbsentRole, absent.Cause);
        Assert.Equal(VesselExpectationCause.AbsentRole, absentLane.Cause);
        Assert.Equal(VesselExpectationCause.Refusal, refused.Cause);
        Assert.Equal(VesselExpectationCause.Refusal, world.Cause);
        Assert.All(new[] { open, unknown, absent, absentLane, refused, world },
            e => Assert.Equal(VesselExpectationVerdict.Unresolved, e.Verdict));

        foreach (var lane in new[] { C(0, 0), G(0, 0), G(0, 4) })
            Assert.NotEqual(VesselRefineVerdict.Refines, VesselRefine.Check(Holds, template, P(lane), [[]], Ticks).Verdict);
    }
}
