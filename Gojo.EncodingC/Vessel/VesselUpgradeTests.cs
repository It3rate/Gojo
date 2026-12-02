using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

/// <summary>Conformance for the seven VESSEL-3 upgrades: signed-flow reorientation,
/// incremental edits with refusal as data, formal placeholders, the pairwise
/// comparison read, atomic stitching with witnessed reopening, outcome tables over
/// forks, and the derivation-prefix partial index.</summary>
public sealed class VesselUpgradeTests
{
    private static readonly int Plus = VesselWords.Bit(VesselWords.After);

    private static List<VesselMachine> Machines(string text) => VesselParser.Parse(text).Machines;

    private static VesselMachine Build(params string[] steps)
    {
        var m = new VesselMachine();
        foreach (var s in steps)
            Assert.True(VesselEdits.TryApply(m, s, out var why), $"'{s}' refused: {why}");
        return m;
    }

    private static VesselWorld Run(List<VesselMachine> ms, int ticks)
    {
        var w = new VesselWorld(ms);
        w.Init();
        for (var t = 0; t < ticks; t++)
            w.Tick();
        return w;
    }

    // Corner (exit off the approach order) and straight (exit on it): same first steps.
    private static readonly string[] Shared =
    [
        "cell 1 1", "cell 1 0", "cell 1 0", "add 0-1 1", "landmark @1", "landmark n1 0", "landmark {+}"
    ];

    private static readonly string[] CornerTail = ["spare 1-2 1 @L2 ^L1:+", "watch L0 L1"];
    private static readonly string[] StraightTail = ["add 1-2 1 @L2", "watch L0 L1"];

    // ---- 1. Signed-flow reorientation ---------------------------------------

    [Theory]
    [InlineData("M\nC 1 1\nC 1 0\nC 1 0\nP 0-1 1\nP 1-2 1 @L0\nL f0 0\nO L0 c2\n")]          // momentum
    [InlineData("M\nC 2 2\nC 2 0\nP 0-1 1\nL f0 0\nO L0\n")]                               // flow sensor
    [InlineData("M\nC *\nC 2 0\nC *\nP 0-1 1\nP 1-2 1\nL t0 3\nL n1 1\nO L0 L1\n")]       // flow integrator
    [InlineData("M\nC 2 2\nC 2 0\nP 0-1 1\nL f0 0 +0\nG L0 +\nO L0 G0\n")]                  // goal on a flow, declared edge
    public void SignedFlowLandmarksPassReorientation(string text)
    {
        var ms = Machines(text);
        Assert.True(VesselVerifier.RelabelCheck(6, ms));
        Assert.True(VesselVerifier.ReorientCheck(6, ms));
        Assert.True(VesselVerifier.VerifyMarkdown("## x\n```vessel\nT 6\n" + text + "```\n", check: true));
    }

    [Fact]
    public void MomentumCarriesTheLastFlowsDirection()
    {
        var ms = Machines("M\nC 1 1\nC 1 0\nC 1 0\nP 0-1 1\nP 1-2 1 @L0\nL f0 0\nO L0 c2\n");
        Run(ms, 3);
        Assert.Equal([0, 0, 1], ms[0].State!.N);
    }

    [Fact]
    public void JoinsCarryOrderDependenceToTheirSuppositions()
    {
        // A supposition tied by a join to a path read is stated on that path's order.
        var text = "M\nC 1 1\nC 1 0\nC 1 0\nP 0-1 1\nP 1-2 1\nL @1\nL {}\nL {+}\nA L0 L1 L2\nO L1\n";
        Assert.True(VesselVerifier.ReorientCheck(4, Machines(text)));
    }

    // ---- 2. Incremental edits and refusal as data ---------------------------

    [Fact]
    public void AMachineIsBuiltStepByStepFromEmpty()
    {
        // Conduit.
        var conduit = Build("cell 1 1", "cell 1 0", "add 0-1 1");
        Run([conduit], 2);
        Assert.Equal([0, 1], conduit.State!.N);

        // Path: one more cell, one more pipe, a milestone.
        var path = Build("cell 1 1", "cell 1 0", "add 0-1 1", "cell 1 0", "add 1-2 1", "landmark @1", "watch L0");
        Run([path], 3);
        Assert.Equal(Plus, path.State!.L[0]);

        // Corner: the exit is a spare off the approach order.
        var corner = Build([.. Shared, .. CornerTail]);
        Run([corner], 3);
        Assert.Equal([0, 0, 1], corner.State!.N);
        Assert.Equal(VesselWords.AllMask, corner.State.L[0]);

        // Optional corner: rebind the exit's use to an open choice; the unit holds.
        var optional = Build([.. Shared, .. CornerTail, "landmark {+,-0,+0}", "use 1 L3"]);
        Run([optional], 4);
        Assert.Equal([0, 1, 0], optional.State!.N);
        Assert.True(optional.Pipes[1].Active);

        // T-junction: a second exit off the same pivot; the option count reads two.
        var tee = Build([.. Shared, .. CornerTail, "cell 1 0", "spare 1-3 1 @L2 ^L1:+", "landmark o1 1", "watch L0 L3"]);
        var w = new VesselWorld([tee]);
        w.Init();
        w.Tick();
        w.Tick();
        Assert.Equal(1, tee.State!.N[2] + tee.State.N[3]);
        Assert.True(tee.Pipes[1].Active && tee.Pipes[2].Active);
    }

    [Fact]
    public void EditsExtendARunningWorldAndKeepItsState()
    {
        var m = Build("cell 3 3", "cell 3 0", "add 0-1 1");
        var w = new VesselWorld([m]);
        w.Init();
        w.Tick();
        Assert.Equal([2, 1], m.State!.N);

        Assert.True(VesselEdits.TryApply(m, "cell 3 0", out _));
        Assert.True(VesselEdits.TryApply(m, "add 1-2 1", out _));
        Assert.True(VesselEdits.TryApply(m, "landmark n2 0", out _));
        w.Tick();
        w.Tick();
        Assert.Equal(3, m.State.N.Sum());
        Assert.True(m.State.N[2] > 0);
        Assert.Equal(Plus, m.State.L[0]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("frobnicate 1")]
    [InlineData("add 0-9 1")]
    [InlineData("add 0-1")]
    [InlineData("add 0-0 1")]
    [InlineData("add 0-1 1 ?L9:+")]
    [InlineData("add 0-1 1 ?L0:zz")]
    [InlineData("width 7 1")]
    [InlineData("width 0 -1")]
    [InlineData("cell 3 5")]
    [InlineData("cell x")]
    [InlineData("gate 0 L9:+")]
    [InlineData("gate 0 ?L0+")]
    [InlineData("landmark f9 0")]
    [InlineData("landmark n0 q7")]
    [InlineData("landmark @9")]
    [InlineData("goal L9 +")]
    [InlineData("agree L0 L0")]
    [InlineData("plug c0 1.0")]
    [InlineData("plug K4 1.0")]
    [InlineData("socket 1")]
    [InlineData("fill 1 9")]
    [InlineData("cap 0 0")]
    [InlineData("mark 3 5")]
    [InlineData("retarget 0 1-1")]
    public void MalformedEditsAreRefusedAsDataAndChangeNothing(string edit)
    {
        var m = Build("cell 3 2", "cell 3 0", "add 0-1 1", "landmark n1 2");
        var before = VesselText.WriteMachine(m);

        var ok = VesselEdits.TryApply(m, edit, out var why);

        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(why));
        Assert.Equal(before, VesselText.WriteMachine(m));
        Assert.Throws<FormatException>(() => VesselEdits.Apply(m, edit));
        Assert.Equal(before, VesselText.WriteMachine(m));
    }

    [Fact]
    public void WrittenMachinesParseBackToTheSameText()
    {
        var text = "V 3\nT 5\nM\nC 4 2\nC *\nC ?\nC 1.0\nJ 0 1\nP 0-1 2 3:1 @!L0 ?L1:+,-0 ?K0~-\nP~ 1-0 1 ^L1:+\nL n0 2 1 -0\nL @0\nL {+,-}\nL {}\nA L2 L3 L0 2\nG L0 -,-0\nO c0 L0\nK ?\nK 1.2\nM -\nC 3 3\nO c0\n";
        var written = VesselText.Write(Machines(text), 5);
        Assert.Equal(written, VesselText.Write(VesselParser.Parse(written).Machines, 5));
    }

    // ---- 3. Formal placeholders ---------------------------------------------

    [Fact]
    public void FormalSlotsReadUnreadAndAreNotRefusals()
    {
        var text = "M\nC ?\nC 3 0\nK ?\nP 0-1 1 ?K0~+\nL n0 0\nO c1 L0\n";
        var ms = Machines(text);
        Assert.True(ms[0].Proxy[0].Formal);
        Assert.True(ms[0].Sockets[0].Formal);

        var w = Run(ms, 3);
        Assert.Equal(2, w.Unbound.Count);
        Assert.Single(w.Refused);
        Assert.Contains("unbound formal proxy", w.Refused[0], StringComparison.Ordinal);

        // Read-only formal slots (no pipe taking from C ?) stay in Unbound with zero refusals.
        var readOnly = Machines("M\nC ?\nK ?\nL n0 0\nO L0\n");
        var wRo = Run(readOnly, 1);
        Assert.Empty(wRo.Refused);
        Assert.Equal(2, wRo.Unbound.Count);
        Assert.Equal(VesselWords.AllMask, ms[0].State!.K[0]);
        Assert.Equal(VesselWords.AllMask, ms[0].State!.L[0]);
        Assert.Equal(0, ms[0].State!.N[1]);
        Assert.True(VesselVerifier.VerifyMarkdown("## t\n```vessel\nT 3\n" + text + "```\n", check: true));

        // A dangling endpoint is different: it names a peer that does not exist.
        var dangling = Machines("M\nC *\nC 3 0\nK 9.0\nP 0-1 1 ?K0~+\n");
        var w2 = Run(dangling, 1);
        Assert.Empty(w2.Unbound);
        Assert.False(dangling[0].Sockets[0].Formal);

        // And a formal proxy is not the exterior: it supplies nothing.
        Assert.NotNull(ms[0].Cap[0]);
    }

    [Fact]
    public void FormalSlotsArePluggedInALiveWorld()
    {
        var ms = Machines("M\nC 4 4\nL n0 2\nO c0 L0\nM\nC ?\nC 4 0\nK ?\nP 0-1 1 ?K0:+\nO c1\n");
        var w = new VesselWorld(ms);
        w.Init();
        w.Tick();
        Assert.Equal(0, ms[1].State!.N[1]);

        Assert.True(VesselEdits.TryApply(ms[1], "plug c0 0.0", out var why), why);
        Assert.True(VesselEdits.TryApply(ms[1], "plug K0 0.1", out why), why);
        Assert.Empty(w.Unbound);
        for (var t = 0; t < 5; t++)
            w.Tick();
        Assert.True(ms[1].State!.N[1] > 0);
        Assert.Equal(4, ms[0].State!.N[0] + ms[1].State!.N[1]);

        Assert.True(VesselEdits.TryApply(ms[1], "plug c0 ?", out _));
        Assert.Single(w.Unbound);
    }

    // ---- 4. Pairwise comparison read ----------------------------------------

    [Fact]
    public void CompareReportsIdentical()
    {
        var a = VesselParser.Parse("T 4\nM\nC 2 2\nC 2 0\nP 0-1 1\nL n1 0\nO L0 c1\n");
        var r = VesselCompare.Compare(a, a);
        Assert.Equal(VesselVerdict.Identical, r.Verdict);
    }

    [Fact]
    public void CompareReportsTheEarliestDivergence()
    {
        var a = VesselParser.Parse("T 4\nM\nC 4 4\nC 4 0\nP 0-1 1\nO c1\n");
        var b = VesselParser.Parse("T 4\nM\nC 4 4\nC 4 0\nP 0-1 2\nO c1\n");
        var r = VesselCompare.Compare(a, b);
        Assert.Equal((VesselVerdict.Diverges, 1, 0, 0, "1", "2"), (r.Verdict, r.Tick, r.Machine, r.Lane, r.Left, r.Right));
    }

    [Fact]
    public void CompareReportsWhichSideRefines()
    {
        // The corner leaves the approach unread (?); going straight reads after (+).
        var corner = new VesselProgram(4, [Build([.. Shared, .. CornerTail])]);
        var straight = new VesselProgram(4, [Build([.. Shared, .. StraightTail])]);
        var r = VesselCompare.Compare(corner, straight);
        Assert.Equal((VesselVerdict.Refines, VesselSide.Right, 2, 0), (r.Verdict, r.Sharper, r.Tick, r.Lane));
        Assert.Equal(("?", "+"), (r.Left, r.Right));

        var back = VesselCompare.Compare(straight, corner);
        Assert.Equal((VesselVerdict.Refines, VesselSide.Left), (back.Verdict, back.Sharper));
    }

    [Fact]
    public void CompareReportsIncomparable()
    {
        var oneLane = VesselParser.Parse("T 2\nM\nC 2 2\nO c0\n");
        var twoLanes = VesselParser.Parse("T 2\nM\nC 2 2\nL n0 0\nO c0 L0\n");
        Assert.Equal(VesselVerdict.Incomparable, VesselCompare.Compare(oneLane, twoLanes).Verdict);

        var low = VesselParser.Parse("T 2\nM\nL {-,+0}\nO L0\n");
        var high = VesselParser.Parse("T 2\nM\nL {+0,+}\nO L0\n");
        var overlap = VesselCompare.Compare(low, high);
        Assert.Equal((VesselVerdict.Incomparable, 0), (overlap.Verdict, overlap.Tick));

        var wordVsCell = VesselParser.Parse("T 2\nM\nC 2 2\nL n0 0\nO L0\n");
        Assert.Equal(VesselVerdict.Incomparable, VesselCompare.Compare(oneLane, wordVsCell).Verdict);

        var refusedProbe = VesselCompare.Compare(oneLane, oneLane, new VesselProbe(2, [new VesselTimedEdit(0, 0, "width 5 1")]));
        Assert.Equal(VesselVerdict.Incomparable, refusedProbe.Verdict);
        Assert.Contains("refused", refusedProbe.Reason);
    }

    [Fact]
    public void CompareAppliesASharedProbe()
    {
        var a = VesselParser.Parse("T 4\nM\nC 4 4\nC 4 0\nC 4 0\nP 0-1 1\nP 0-2 1\nO c1\n");
        var b = VesselParser.Parse("T 4\nM\nC 4 4\nC 4 0\nC 4 0\nP 0-2 1\nP 0-1 1\nO c1\n");
        Assert.Equal(VesselVerdict.Identical, VesselCompare.Compare(a, b).Verdict);
        var probe = new VesselProbe(4, [new VesselTimedEdit(0, 2, "cut 0")]);
        Assert.Equal(VesselVerdict.Diverges, VesselCompare.Compare(a, b, probe).Verdict);
    }

    // ---- 5. Atomic stitch and witnessed reopening ---------------------------

    private const string Owner = "M\nC 4 4\nL n0 2\nO c0 L0\n";
    private const string Taker = "M\nC ?\nC 4 0\nK ?\nP 0-1 1 ?K0:+\nO c1\n";

    [Fact]
    public void AMultiPortStitchBindsEverySeamAtOnce()
    {
        var parts = Machines(Owner + Taker);
        var before = VesselText.Write(parts);
        VesselBinding[] bindings =
        [
            new(1, VesselSlotKind.Proxy, 0, 0, 0),
            new(1, VesselSlotKind.Socket, 0, 0, 1)
        ];

        var r = VesselStitch.Stitch(parts, bindings);

        Assert.True(r.Ok);
        Assert.Equal(before, VesselText.Write(parts));
        Assert.Equal(2, r.Witness!.Seams.Count);
        Assert.Equal((0, 4), (r.Witness.Seams[0].OwnerCell, r.Witness.Seams[0].OwnerInitialCount));

        var composed = r.Machines.ToList();
        var w = Run(composed, 6);
        Assert.Empty(w.Refused);
        Assert.Empty(w.Unbound);
        Assert.True(composed[1].State!.N[1] > 0);
        Assert.Equal(4, composed[0].State!.N[0] + composed[1].State!.N[1]);
    }

    [Fact]
    public void AContestedTakerRefusesTheWholeStitch()
    {
        var parts = Machines(Owner + Taker + Taker);
        var before = VesselText.Write(parts);
        var r = VesselStitch.Stitch(parts,
        [
            new(1, VesselSlotKind.Proxy, 0, 0, 0),
            new(2, VesselSlotKind.Proxy, 0, 0, 0)
        ]);
        Assert.False(r.Ok);
        Assert.Empty(r.Machines);
        Assert.Contains(r.Refusals, x => x.Reason.Contains("contested taker"));
        Assert.Equal(before, VesselText.Write(parts));
    }

    [Fact]
    public void ALaneKindMismatchRefusesOnlyItselfButBlocksEverything()
    {
        var parts = Machines(Owner + Taker);
        var r = VesselStitch.Stitch(parts,
        [
            new(1, VesselSlotKind.Proxy, 0, 0, 0),
            new(1, VesselSlotKind.Socket, 0, 0, 0)
        ]);
        Assert.False(r.Ok);
        Assert.Equal([1], r.Refusals.Select(x => x.Binding));
        Assert.Contains("lane-kind mismatch", r.Refusals[0].Reason);
        Assert.True(parts[1].Proxy[0].Formal);
        Assert.True(parts[1].Sockets[0].Formal);

        var bad = VesselStitch.Stitch(parts, [new(1, VesselSlotKind.Socket, 0, 0, 9), new(5, VesselSlotKind.Proxy, 0, 0, 0)]);
        Assert.Equal(2, bad.Refusals.Count);
    }

    [Fact]
    public void ReopeningRestoresThePartsAndReportsLosses()
    {
        var parts = Machines(Owner + Taker);
        var r = VesselStitch.Stitch(parts, [new(1, VesselSlotKind.Proxy, 0, 0, 0), new(1, VesselSlotKind.Socket, 0, 0, 1)]);

        var clean = VesselStitch.Reopen(r.Machines, r.Witness!);
        Assert.Equal(2, clean.Restored);
        Assert.Empty(clean.Losses);
        Assert.Equal(VesselText.Write(parts), VesselText.Write(clean.Machines));

        var live = r.Machines.ToList();
        Run(live, 6);
        var after = VesselStitch.Reopen(live, r.Witness!);
        Assert.Equal(VesselText.Write(parts), VesselText.Write(after.Machines));
        Assert.Contains(after.Losses, l => l.Contains("stays with its owner"));
        Assert.Contains(after.Losses, l => l.Contains("live state"));

        var tampered = r.Machines.Select(m => m.Clone()).ToList();
        tampered[1].Sockets[0] = new VesselEndpoint(0, 0);
        var partial = VesselStitch.Reopen(tampered, r.Witness!);
        Assert.Equal(1, partial.Restored);
        Assert.Contains(partial.Losses, l => l.Contains("no longer reads"));
    }

    // ---- 6. Outcome tables over forks ---------------------------------------

    [Fact]
    public void AnOutcomeTableKeepsEveryBranchAndFindsTheSplit()
    {
        // A traveler at a door whose lock is a cell: empty = open, occupied = locked.
        var door = VesselParser.Parse("T 4\nM\nC 1 1\nC 1 0\nC 1 0\nP 0-1 1 ?L0:0\nL n2 0\nO c1 L0\n");
        var before = VesselText.Write(door.Machines);

        var table = VesselOutcomeTable.Evaluate(door,
        [
            new VesselBranch("open", "the lock is empty"),
            new VesselBranch("locked", "the lock holds a unit", [new VesselTimedEdit(0, 0, "fill 2 1")]),
            new VesselBranch("impossible", "a lock on a cell that does not exist", [new VesselTimedEdit(0, 0, "fill 9 1")])
        ]);

        Assert.Equal(before, VesselText.Write(door.Machines));
        Assert.Equal(3, table.Rows.Count);
        Assert.NotNull(table["impossible"].Refusal);
        Assert.Equal(["1", "{-0,+0}"], table["open"].FinalWords[0]);
        Assert.Equal(["0", "+"], table["locked"].FinalWords[0]);

        var sep = table.Separation!;
        Assert.Equal((0, 0, 1), (sep.Tick, sep.Machine, sep.Lane));
        Assert.Equal(2, sep.Groups.Count);
        Assert.DoesNotContain(sep.Groups, g => g.Value == "?");
    }

    [Fact]
    public void AnOutcomeTableSeparatesASharedFromASeparateBridge()
    {
        // Two routes need a bridge. Shared: both draw from one bridge cell; separate:
        // each has its own. The open coreference is two branches, never one union.
        var routes = VesselParser.Parse("T 4\nM\nC 2 0\nC 1 1\nC 1 1\nC 2 0\nP 1-0 1\nP 2-3 1\nO c0 c3\n");
        var table = VesselOutcomeTable.Evaluate(routes,
        [
            new VesselBranch("separate", "the two bridges are two sites"),
            new VesselBranch("shared", "the two bridges are one site", [new VesselTimedEdit(0, 0, "retarget 1 1-3")])
        ]);
        Assert.Equal(2, table.Rows.Count(r => r.Refusal is null));
        Assert.Equal(1, table.Separation!.Tick);
        Assert.Contains("earliest split", table.Summary);
    }

    [Fact]
    public void AnOutcomeTableBranchCanBeAStitch()
    {
        var parts = new VesselProgram(5, Machines(Owner + Taker));
        var table = VesselOutcomeTable.Evaluate(parts,
        [
            new VesselBranch("unplugged", "no completion yet"),
            new VesselBranch("stitched", "the taker reads the owner", Stitch: [new(1, VesselSlotKind.Proxy, 0, 0, 0), new(1, VesselSlotKind.Socket, 0, 0, 1)]),
            new VesselBranch("mismatched", "a socket on a cell lane", Stitch: [new(1, VesselSlotKind.Socket, 0, 0, 0)])
        ]);
        Assert.NotNull(table["mismatched"].Refusal);
        Assert.NotNull(table.Separation);
    }

    // ---- 7. Derivation-prefix partial index ---------------------------------

    [Fact]
    public void APartialRetrievesItsCompletionsAndTheProbeThatSplitsThem()
    {
        var index = new VesselPartialIndex()
            .Add(new VesselDerivation("corner", [.. Shared, .. CornerTail]))
            .Add(new VesselDerivation("straight", [.. Shared, .. StraightTail]));
        Assert.Equal(2 * (Shared.Length + 3), index.Entries.Count);
        Assert.Empty(index.Refusals);

        var partial = Build(Shared);
        var sig = VesselPartialSignature.Of(partial);
        Assert.Equal((3, 1, 0), (sig.Established.Cells, sig.Established.Pipes, sig.Owed.OpenHypotheses));

        var matches = index.Query(partial);
        Assert.Equal(["corner", "straight"], matches.Select(x => x.Entry.Target).Order(StringComparer.Ordinal));
        Assert.All(matches, x => Assert.Equal(VesselPartialMatchKind.Exact, x.Kind));

        var table = VesselPartialIndex.Separate(partial, matches, ticks: 4);
        Assert.All(table.Rows, r => Assert.Null(r.Refusal));
        Assert.Equal((2, 0), (table.Separation!.Tick, table.Separation.Lane));
        Assert.Equal(["+", "?"], table.Separation.Groups.Select(g => g.Value).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void OwedRolesAndSignatureMatchesAreReported()
    {
        var template = Build("cell ?", "cell 3 0", "socket ?", "add 0-1 1 ?K0:+", "landmark {}", "spare 1-0 1 ^L0:+");
        var owed = VesselPartialSignature.Of(template).Owed;
        Assert.Equal((1, 1, 1, 1), (owed.FormalSockets, owed.FormalProxies, owed.OpenHypotheses, owed.DormantSpares));

        var index = new VesselPartialIndex().Add(new VesselDerivation("corner", [.. Shared, .. CornerTail]));
        // Same parts, different build order: the text differs, the signature does not.
        var reordered = Build("cell 1 1", "cell 1 0", "cell 1 0", "add 0-1 1", "landmark n1 0", "landmark @1", "landmark {+}");
        var matches = index.Query(reordered);
        Assert.Contains(matches, x => x.Kind == VesselPartialMatchKind.Signature && x.Entry.Prefix == Shared.Length);

        var refusing = new VesselPartialIndex().Add(new VesselDerivation("broken", ["cell 1 1", "add 0-5 1", "cell 1 0"]));
        Assert.Empty(refusing.Entries);
        Assert.Single(refusing.Refusals);
    }

    // ---- Cross-inspection cherry-pick regressions -------------------------

    [Fact]
    public void FlowGoalEquidistantTieBreakPassesReorientCheck()
    {
        // A flow landmark at 0 with a goal wanting {-,+} ties equidistantly on both sides;
        // Reflected mirrors the tie-break scan order under ReorientCheck.
        var prog = VesselParser.Parse("""
            V 3
            T 4
            M
            C 2 0
            C 2 0
            P 0-1 1
            L f0 0
            G L0 -,+
            O L0 G0
            """);
        Assert.True(VesselVerifier.RelabelCheck(prog.Ticks, prog.Machines));
        Assert.True(VesselVerifier.ReorientCheck(prog.Ticks, prog.Machines));
    }

    [Fact]
    public void SplitPreservesPathLandmarkArgument()
    {
        var edits = VesselEdits.Split("landmark @1; width 0 2 @3");
        Assert.Equal(2, edits.Count);
        Assert.Equal((0, "landmark @1"), edits[0]);
        Assert.Equal((3, "width 0 2"), edits[1]);
    }

    [Fact]
    public void NonPublishingWatchDoesNotBreakCoupledWorld()
    {
        var prog = VesselParser.Parse("""
            V 3
            T 3
            M
            C 2 2
            L n0 0
            O c0 L0
            M
            C 0.0
            C 2 0
            P 0-1 1
            O c1
            """);
        // Observing only L0 on M0 via a non-publishing VesselWatch must NOT overwrite M0.Port,
        // so M1's proxy C 0.0 still transfers stock from M0.c0 to M1.c1.
        Assert.True(VesselWatch.TryParse(0, "L0", out var w0, out _));
        var rec = VesselRecorder.Record(prog.Machines, prog.Ticks, watches: [w0!]);
        Assert.False(rec.EditsRefused);
        Assert.Equal("2", rec.Rows[^1][1][0].ToString());
        Assert.Equal("0", rec.Machines[0].Count(0)?.ToString());
    }

    [Fact]
    public void RunSpecimenLogsRefusedEditsWithoutThrowing()
    {
        var prog = VesselParser.Parse("""
            V 3
            T 2
            M
            C 2 1
            C 2 0
            P 0-1 1
            O c1
            """);
        var res = VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, [new VesselTimedEdit(0, 1, "bogus 99")], check: false);
        Assert.False(res.Ok);
        Assert.Contains(res.Output, line => line.Contains("refused:", StringComparison.Ordinal));
    }

    [Fact]
    public void RunSpecimenDoesNotMutateCallerMachines()
    {
        var prog = VesselParser.Parse("""
            V 3
            T 10
            M
            C 6 6
            C 8 0
            C 8 0
            P 0-1 1
            P~ 1-2 8 ^L0:+
            L n1 5
            L n2 0
            O L0 L1
            """);

        var baseRun = VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, check: true);
        Assert.True(baseRun.Ok);

        var cutRun = VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, [new VesselTimedEdit(0, 0, "cut 0")], check: false);
        Assert.True(cutRun.Ok);

        Assert.True(prog.Machines[0].Pipes[0].Active);
        Assert.False(prog.Machines[0].Pipes[1].Active);
        Assert.Null(prog.Machines[0].State);

        var assm = VesselAssembly.Of(prog);
        var trace = VesselOperators.View(assm, new VesselProjection(VesselOperators.Face(assm)), prog.Ticks);
        Assert.Null(trace.Refusal);
        Assert.Equal("{-0,+0}", trace.Rows[2][1].Value.ToString());
        Assert.Equal("{-0,+0}", trace.Rows[6][1].Value.ToString());
        Assert.Equal("+", trace.Rows[7][1].Value.ToString());
    }

    [Fact]
    public void LiveAddedLandmarkEvaluatesImmediatelyForNextTickRecruitment()
    {
        var prog = VesselParser.Parse("""
            V 3
            T 3
            M
            C 1 1
            C 1 0
            C 1 0
            P 0-1 1
            O c2
            """);
        var world = new VesselWorld(prog.Machines);
        world.Init();
        world.Tick(); // stock is now at c1
        Assert.Equal(1, prog.Machines[0].State!.N[1]);

        Assert.True(VesselEdits.TryApply(prog.Machines[0], "landmark n1 0", out _));
        Assert.True(VesselEdits.TryApply(prog.Machines[0], "spare 1-2 1 ^L0:+", out _));
        // L0 must already read '+' immediately after live addition, so next Tick recruits and moves.
        Assert.Equal(VesselWords.Bit(VesselWords.After), prog.Machines[0].State!.L[0]);
        world.Tick();
        Assert.Equal(1, prog.Machines[0].State!.N[2]);
    }

    [Fact]
    public void AliasedExportedLanesRefuseSecondTakerInStitchAndLivePlug()
    {
        var prog = VesselParser.Parse("""
            V 3
            T 3
            M
            C 2 2
            O c0 c0
            M
            C ?
            C 2 0
            P 0-1 1
            O c1
            M
            C ?
            C 2 0
            P 0-1 1
            O c1
            """);
        // M1 binds lane 0 (c0) and M2 binds aliased lane 1 (also c0): must refuse atomically.
        var st = VesselStitch.Stitch(prog.Machines, [
            new VesselBinding(1, VesselSlotKind.Proxy, 0, 0, 0),
            new VesselBinding(2, VesselSlotKind.Proxy, 0, 0, 1)
        ]);
        Assert.False(st.Ok);
        Assert.Contains(st.Refusals, r => r.Reason.Contains("contested taker", StringComparison.Ordinal));

        // Same contention check must also refuse live plug on an active world.
        var ok = VesselStitch.Stitch(prog.Machines, [new VesselBinding(1, VesselSlotKind.Proxy, 0, 0, 0)]);
        Assert.True(ok.Ok);
        var world = new VesselWorld([.. ok.Machines]);
        world.Init();
        Assert.False(VesselEdits.TryApply(world.Machines[2], "plug c0 0.1", out var why));
        Assert.Contains("contested taker", why, StringComparison.Ordinal);
    }

    [Fact]
    public void FormalProxySparePipeSkipsWithRefusalAndDoesNotRecruit()
    {
        var prog = VesselParser.Parse("""
            V 3
            T 3
            M
            C ?
            C 2 1
            L n1 0
            P~ 0-1 1 ^L0:+
            O c1 L0
            """);
        var world = new VesselWorld(prog.Machines);
        Assert.NotEmpty(world.Unbound);
        Assert.Contains(world.Refused, r => r.Contains("unbound formal proxy", StringComparison.Ordinal));
        world.Init();
        world.Tick();
        Assert.False(prog.Machines[0].Pipes[0].Active);
    }
}
