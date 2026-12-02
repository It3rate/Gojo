using System.Text.Json;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

/// <summary>Stage-0 gate (G1–G6): offset-remapping composition, role-aligned
/// non-publishing projection, multi-candidate evaluation and the contract-first phase
/// checker, exercised on the verified DELIVER fixtures in
/// <c>NextRound/stage0_delivery_fixtures.md</c>.</summary>
public sealed class VesselStage0Tests
{
    private const int Ticks = 6;
    private static readonly int Plus = VesselWords.Bit(VesselWords.After);

    private static string VesselDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            foreach (var candidate in new[] { Path.Combine(dir.FullName, "Gojo.EncodingC", "Vessel"), Path.Combine(dir.FullName, "Vessel") })
            {
                if (File.Exists(Path.Combine(candidate, "NextRound", "stage0_delivery_fixtures.md")))
                    return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel/NextRound/stage0_delivery_fixtures.md.");
    }

    private static readonly Lazy<string> Markdown = new(() =>
        File.ReadAllText(Path.Combine(VesselDir(), "NextRound", "stage0_delivery_fixtures.md")));

    /// <summary>Headings are only used here, by the test, to find a block.</summary>
    private static VesselProgram Fixture(string heading) =>
        VesselParser.Parse(VesselParser.ExtractBlocks(Markdown.Value).Single(b => b.Name == heading).Body);

    private static List<VesselMachine> Machines(string text) => VesselParser.Parse(text).Machines;

    private static VesselLaneRef L(int machine, int index) => new(machine, new VesselRef(VesselRefKind.Landmark, index));
    private static VesselLaneRef C(int machine, int index) => new(machine, new VesselRef(VesselRefKind.Cell, index));
    private static VesselLaneRef K(int machine, int index) => new(machine, new VesselRef(VesselRefKind.Socket, index));
    private static VesselProjection P(params VesselLaneRef[] lanes) => new(lanes);

    // Role-aligned projections: [arrival, occurrence, custody].
    private static readonly VesselProjection LocalRoles = P(L(0, 1), L(0, 2), L(0, 3));
    private static readonly VesselProjection SeamedRoles = P(L(1, 1), L(1, 2), L(2, 0));
    private static readonly VesselProjection AcceptRoles = P(L(0, 0), L(0, 1), L(0, 2));

    private static VesselPhaseState S(VesselPhaseStatus o, VesselPhaseStatus c) => new(o, c);
    private const VesselPhaseStatus No = VesselPhaseStatus.No;
    private const VesselPhaseStatus Yes = VesselPhaseStatus.Yes;

    /// <summary>The delivery contract, declared before any run: a crossing must precede
    /// custody; custody may later end without un-happening the crossing.</summary>
    private static VesselPhaseContract Delivery(int occ, int cons) => new(
        new VesselLaneTest(occ, Plus),
        new VesselLaneTest(cons, Plus),
        [S(No, Yes)],
        [new(S(No, No), S(Yes, Yes)), new(S(Yes, Yes), S(Yes, No))]);

    /// <summary>A stricter, absorbing contract: once held, always held.</summary>
    private static VesselPhaseContract Absorbing(int occ, int cons) => new(
        new VesselLaneTest(occ, Plus),
        new VesselLaneTest(cons, Plus),
        [S(No, Yes)],
        [new(S(No, No), S(Yes, Yes))]);

    private static VesselProjectedTrace Run(string heading, VesselProjection p, IReadOnlyList<VesselTimedEdit>? edits = null) =>
        VesselProject.Record(Fixture(heading).Machines, p, Ticks, edits);

    // ---- Fixtures ---------------------------------------------------------------

    [Fact]
    public void Fixtures_AllVerify_WithInvariance()
    {
        var log = new List<string>();
        Assert.True(VesselVerifier.VerifyMarkdown(Markdown.Value, true, log), string.Join("\n", log.TakeLast(20)));
        Assert.Equal(9, VesselParser.ExtractBlocks(Markdown.Value).Count);
        Assert.DoesNotContain(log, l => l.Contains("invariance: False", StringComparison.Ordinal));
    }

    [Fact]
    public void Projection_DoesNotTouchPorts()
    {
        var program = Fixture("seamed-deliver");
        var before = VesselText.Write(program.Machines, Ticks);
        var trace = VesselProject.Record(program.Machines, SeamedRoles, Ticks);
        Assert.Null(trace.Refusal);
        Assert.Equal(before, VesselText.Write(program.Machines, Ticks));
        // The recipient's published port runs exactly as without the projection.
        var rec = VesselRecorder.Record(program.Machines, Ticks);
        Assert.Equal("+", rec.Rows[Ticks][2][2].ToString());
        Assert.Equal("+", trace.Rows[Ticks][2].Key);
    }

    // ---- G1: arrival is not acceptance -------------------------------------------

    [Fact]
    public void G1_WithheldGrant_SameArrival_DivergentAcceptance()
    {
        var candidates = new[]
        {
            new VesselCandidate("granted", Fixture("accept-granted"), AcceptRoles),
            new VesselCandidate("withheld", Fixture("accept-withheld"), AcceptRoles)
        };
        var table = VesselCandidates.EvaluateCandidates(candidates, [new VesselRoleProbe("baseline", "as written", [[], []])], Ticks);

        var granted = table[0, 0].Trace!;
        var withheld = table[1, 0].Trace!;
        for (var t = 0; t <= Ticks; t++)
            Assert.Equal(granted.Rows[t][0], withheld.Rows[t][0]);   // arrival lane identical at every tick

        Assert.NotNull(table.Untimed[0]);
        Assert.Equal(1, table.Untimed[0]!.Lane);                     // they first split on the acceptance lane
        Assert.Equal(1, table.Timed[0]!.Lane);

        var ok = VesselPhase.Check(Delivery(1, 2), granted);
        Assert.Equal(VesselPhaseVerdict.Established, ok.Verdict);
        Assert.Equal(3, ok.Tick);

        var held = VesselPhase.Check(Delivery(1, 2), withheld);
        Assert.Equal(VesselPhaseVerdict.NotEstablished, held.Verdict);
        Assert.Equal(VesselPhaseCause.Horizon, held.Cause);
        Assert.Equal(S(No, No), held.Final);
    }

    [Fact]
    public void G1_GrantWithoutTransfer_NeverSatisfiesReceipt()
    {
        var trace = Run("granted-no-transfer", AcceptRoles);
        Assert.All(trace.Rows, r => Assert.NotEqual("+", r[1].Key));
        var e = VesselPhase.Check(Delivery(1, 2), trace);
        Assert.Equal(VesselPhaseVerdict.NotEstablished, e.Verdict);
        Assert.Equal(VesselPhaseCause.Horizon, e.Cause);
        Assert.Contains("this recorded run only", e.Scope, StringComparison.Ordinal);
    }

    // ---- G2: occurrence versus custody -------------------------------------------

    [Fact]
    public void G2_Withdrawal_KeepsOccurrence_EndsCustody()
    {
        var trace = Run("accepted-then-removed", P(L(0, 1), L(0, 2)));
        var e = VesselPhase.Check(Delivery(0, 1), trace);
        Assert.Equal(VesselPhaseVerdict.Established, e.Verdict);
        Assert.Equal(2, e.Tick);
        Assert.Equal(S(Yes, Yes), e.At);
        Assert.Equal(S(Yes, No), e.Final);                           // happened, no longer held

        // An absorbing contract ("once held, always held") is refuted by the same run.
        var strict = VesselPhase.Check(Absorbing(0, 1), trace);
        Assert.Equal(VesselPhaseVerdict.Violated, strict.Verdict);
        Assert.Equal(VesselPhaseCause.ForbiddenTransition, strict.Cause);
        Assert.Equal(3, strict.Tick);
    }

    [Fact]
    public void G2_PrefilledRecipient_FailsOccurrenceContract()
    {
        var trace = Run("prefilled-recipient", P(L(0, 1), L(0, 2)));
        var e = VesselPhase.Check(Delivery(0, 1), trace);
        Assert.Equal(VesselPhaseVerdict.Violated, e.Verdict);
        Assert.Equal(VesselPhaseCause.ForbiddenState, e.Cause);
        Assert.Equal(0, e.Tick);
        Assert.Equal(S(No, Yes), e.At);
    }

    [Fact]
    public void G2_TransientCarrierAnchor_IsFlagged()
    {
        // Carrier path read (M1 L0) versus the recipient's persisting custody (M2 L1).
        var trace = Run("seamed-pull-deliver", P(L(2, 0), L(1, 0), L(2, 1)));
        Assert.Equal(3, VesselPhase.LostRead(trace, 1));
        Assert.Null(VesselPhase.LostRead(trace, 2));

        // Read as custody, the carrier's path read fails even earlier: at t2 it reads
        // "after" (+) while no accepted crossing has happened yet.
        var carrierAnchored = VesselPhase.Check(Delivery(0, 1), trace);
        Assert.Equal(VesselPhaseVerdict.Violated, carrierAnchored.Verdict);
        Assert.Equal(VesselPhaseCause.ForbiddenState, carrierAnchored.Cause);
        Assert.Equal(2, carrierAnchored.Tick);

        // With the forbidden-state clause removed, the same anchor is caught by its lost read.
        var lax = Delivery(0, 1) with { Forbidden = [], Allowed = [new(S(No, No), S(No, Yes)), new(S(No, Yes), S(Yes, Yes))] };
        var lost = VesselPhase.Check(lax, trace);
        Assert.Equal(VesselPhaseCause.LostRead, lost.Cause);
        Assert.Equal(3, lost.Tick);

        var recipientAnchored = VesselPhase.Check(Delivery(0, 2), trace);
        Assert.Equal(VesselPhaseVerdict.Established, recipientAnchored.Verdict);
    }

    // ---- G3: required equality and required inequality --------------------------

    [Fact]
    public void G3_LocalAndSeamed_IdenticalUntimed_DivergeTimed()
    {
        var local = Run("local-deliver", LocalRoles);
        var seamed = Run("seamed-deliver", SeamedRoles);

        var untimed = VesselProject.Compare(local, seamed, timing: false);
        Assert.Equal(VesselVerdict.Identical, untimed.Verdict);

        var timed = VesselProject.Compare(local, seamed, timing: true);
        Assert.Equal(VesselVerdict.Diverges, timed.Verdict);
        Assert.Equal(2, timed.Tick);                                 // the grant relay costs one tick

        Assert.Equal(3, VesselProject.Collapse(local).Count);
        Assert.Equal(3, VesselProject.Collapse(seamed).Count);

        // The unprojected comparison is positional: it pits M0's port against M0's port
        // although M0 is the whole delivery on one side and only the sender on the other,
        // and reports a divergence that says nothing about the roles.
        var positional = VesselCompare.Compare(Fixture("local-deliver"), Fixture("seamed-deliver"), new VesselProbe(Ticks));
        Assert.NotEqual(VesselVerdict.Identical, positional.Verdict);
        Assert.Equal(0, positional.Machine);

        Assert.Equal(VesselPhaseVerdict.Established, VesselPhase.Check(Delivery(1, 2), local).Verdict);
        Assert.Equal(2, VesselPhase.Check(Delivery(1, 2), local).Tick);
        Assert.Equal(3, VesselPhase.Check(Delivery(1, 2), seamed).Tick);
    }

    [Fact]
    public void G3_EvaluateCandidates_RivalLayouts_SeparateOnlyWithTiming()
    {
        var candidates = new[]
        {
            new VesselCandidate("local", Fixture("local-deliver"), LocalRoles),
            new VesselCandidate("seamed", Fixture("seamed-deliver"), SeamedRoles)
        };
        // One logical probe, "no source stock", mapped onto each layout's own sender cell.
        var probes = new[]
        {
            new VesselRoleProbe("baseline", "as written", [[], []]),
            new VesselRoleProbe("empty sender", "nothing to send", [[new VesselTimedEdit(0, 0, "fill 0 0")], [new VesselTimedEdit(0, 0, "fill 0 0")]])
        };
        var table = VesselCandidates.EvaluateCandidates(candidates, probes, Ticks);
        Assert.All(table.Rows, r => Assert.Null(r.Refusal));

        Assert.Null(table.Untimed[0]);
        Assert.NotNull(table.Timed[0]);
        Assert.Equal(2, table.Timed[0]!.Index);

        // With nothing to send, both layouts agree exactly, timed or not.
        Assert.Null(table.Untimed[1]);
        Assert.Null(table.Timed[1]);
        Assert.Equal(VesselPhaseCause.Horizon, VesselPhase.Check(Delivery(1, 2), table[1, 1].Trace!).Cause);
    }

    // ---- G4: one taker across combined worlds ------------------------------------

    private const string OwnerWithTaker = "V 3\nT 4\nM\nC 3 3\nO c0 c0\nM\nC 0.0\nC 3 0\nP 0-1 1\nO c1\n";
    private const string OwnerOnly = "V 3\nT 4\nM\nC 3 3\nO c0 c0\n";
    private const string TakerWithReader = "V 3\nT 4\nM\nC ?\nC 3 0\nP 0-1 1\nO c1\nM\nC 0.0\nL n0 1\nO L0\n";

    [Fact]
    public void G4_SecondTaker_AcrossCombinedWorlds_RefusedAtomically()
    {
        var a = VesselAssembly.Of(Machines(OwnerWithTaker));
        var b = VesselAssembly.Of(Machines(TakerWithReader));
        var aText = VesselText.Write(a.Machines);
        var bText = VesselText.Write(b.Machines);

        foreach (var lane in new[] { 0, 1 })                          // direct lane, and the aliased lane
        {
            var r = VesselAssemble.Combine([a, b], [new VesselPartBinding(1, 0, VesselSlotKind.Proxy, 0, 0, 0, lane)]);
            Assert.Null(r.Assembly);
            Assert.Contains(r.Refusals, x => x.Reason.Contains("contested taker", StringComparison.Ordinal));
        }
        Assert.Equal(aText, VesselText.Write(a.Machines));
        Assert.Equal(bText, VesselText.Write(b.Machines));
        Assert.True(b.Machines[0].Proxy[0].Formal);

        // The written fixture shows the same law as a world refusal, never as success.
        var fixture = Run("second-taker", P(C(1, 1), C(2, 1)));
        Assert.NotEmpty(fixture.WorldRefusals);
        Assert.Equal("0", fixture.Rows[^1][1].Key);
    }

    [Fact]
    public void G4_Combine_RemapsOffsets_AndRecordsNestedWitness()
    {
        var a = VesselAssembly.Of(Machines(OwnerOnly));
        var b = VesselAssembly.Of(Machines(TakerWithReader));

        // Placement alone is a pure relabel: a closed two-machine world placed after part 0
        // sees exactly what it saw alone. (A template with an open slot carries a world
        // refusal "skipped until plugged", which projection keeps and never compares as clean.)
        var closed = VesselAssembly.Of(Machines("V 3\nT 4\nM\nC 3 3\nC 3 0\nP 0-1 1\nO c1\nM\nC 0.0\nL n0 1\nO L0\n"));
        var placed = VesselAssemble.Place([a, closed]).Assembly!;
        Assert.Equal(1, placed.Machines[2].Proxy[0].Peer);          // local M0 of part 1 sits at offset 1
        var alone = VesselProject.Record(closed.Machines, P(L(1, 0), C(0, 1)), 4);
        var shifted = VesselProject.Record(placed.Machines, P(L(2, 0), C(1, 1)), 4);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(alone, shifted, timing: true).Verdict);
        // A template with an open formal proxy records its skipped pipe structurally in
        // OpenSlotNotes rather than hard WorldRefusals, so open templates stay inspectable.
        var openTrace = VesselProject.Record(b.Machines, P(C(0, 1)), 4);
        Assert.Empty(openTrace.WorldRefusals);
        Assert.NotEmpty(openTrace.OpenSlotNotes);

        var r = VesselAssemble.Combine([a, b], [new VesselPartBinding(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 1)]);
        Assert.NotNull(r.Assembly);
        var w = r.Assembly!.Witness;
        Assert.Equal([new VesselPartRange(0, 1), new VesselPartRange(1, 2)], w.Parts);
        var seam = Assert.Single(VesselAssemble.Seams(w));
        Assert.Equal((1, 0), (seam.Machine, seam.Peer));

        var run = VesselProject.Record(r.Assembly.Machines, P(C(0, 0), C(1, 1), L(2, 0)), 4);
        Assert.Empty(run.WorldRefusals);
        Assert.Equal(["0", "3", "+"], run.Rows[^1].Select(v => v.Key));

        // Nesting the combined world again keeps the inner witness local and moves it by offset.
        var outer = VesselAssemble.Place([a, r.Assembly]).Assembly!;
        var seams = VesselAssemble.Seams(outer.Witness);
        Assert.Equal((2, 1), (seams.Single().Machine, seams.Single().Peer));
        Assert.Equal(new VesselEndpoint(1, 1), outer.Machines[2].Proxy[0]);
    }

    // ---- G5: four kinds of unknown stay distinct ----------------------------------

    [Fact]
    public void G5_FourUnknowns_StayDistinct()
    {
        // (a) unbound formal slot: the seamed carrier with its grant socket left open.
        var openCarrier = "V 3\nT 6\nM\nC 1 1\nC 1 0\nC 1 0\nK ?\nP 0-1 1\nP 1-2 1 ?K0:+\nL t1 0\nL n2 0\n";
        var open = VesselProject.Record(Machines(openCarrier), P(K(0, 0), L(0, 0), L(0, 1)), Ticks);
        Assert.True(open.Rows[^1][0].Open);
        Assert.Equal("open", open.Rows[^1][0].Key);

        // (c) runtime unresolved: the carrier's path read after handoff, on a bound lane.
        var pull = Run("seamed-pull-deliver", P(L(1, 0), C(1, 1)));
        var unresolved = pull.Rows[^1][0];
        Assert.False(unresolved.Open);
        Assert.Equal("?", unresolved.Key);

        // (d) settled zero: the carrier's emptied cell.
        Assert.Equal("0", pull.Rows[^1][1].Key);

        // (b) refused: a stitch of a word socket onto a cell lane, and a refused edit.
        var refusedStitch = VesselCandidates.EvaluateCandidates(
            [new VesselCandidate("bad", new VesselProgram(Ticks, Machines(openCarrier + "M\nC 1 1\nO c0\n")), P(L(0, 0), L(0, 1)),
                [new VesselBinding(0, VesselSlotKind.Socket, 0, 1, 0)])],
            [new VesselRoleProbe("baseline", "as written", [[]])], Ticks);
        Assert.Null(refusedStitch[0, 0].Trace);
        Assert.Contains("lane-kind mismatch", refusedStitch[0, 0].Refusal!, StringComparison.Ordinal);
        var refusedEdit = Run("local-deliver", LocalRoles, [new VesselTimedEdit(0, 0, "width 9 1")]);
        Assert.NotNull(refusedEdit.Refusal);
        Assert.Empty(refusedEdit.Rows);

        Assert.Equal(3, new[] { open.Rows[^1][0].Key, unresolved.Key, pull.Rows[^1][1].Key }.Distinct().Count());

        // The contract tells them apart too.
        var c = Delivery(0, 1);
        Assert.Equal(VesselPhaseCause.AbsentRole, VesselPhase.Check(Delivery(0, 1), open).Cause);
        Assert.Equal(VesselPhaseCause.Refusal, VesselPhase.Check(c, refusedEdit).Cause);
        Assert.Equal(VesselPhaseCause.AbsentRole, VesselPhase.Check(c, Run("local-deliver", P(L(0, 9), L(0, 2))) ).Cause);
        Assert.Equal(VesselPhaseCause.Horizon, VesselPhase.Check(c, Run("granted-no-transfer", P(L(0, 1), L(0, 2)))).Cause);

        // An open slot never compares as a bound lane that merely reads "?".
        var seamed = Run("seamed-deliver", P(K(1, 0)));
        var openK = VesselProject.Record(Machines(openCarrier), P(K(0, 0)), Ticks);
        Assert.Equal("?", seamed.Rows[0][0].Key);
        Assert.Equal(VesselVerdict.Diverges, VesselProject.Compare(openK, seamed, timing: true).Verdict);

        // A world refusal never masquerades as success, even where stock moved.
        // Occurrence and consequent both read the first taker's stock, which does rise:
        // without the world refusal this contract would be established.
        var contested = Run("second-taker", P(C(1, 1), C(1, 1)));
        Assert.NotEmpty(contested.WorldRefusals);
        Assert.Equal("3", contested.Rows[^1][0].Key);
        var e = VesselPhase.Check(new VesselPhaseContract(new VesselLaneTest(0, Plus), new VesselLaneTest(1, Plus), [],
            [new(S(No, No), S(Yes, Yes))]), contested);
        Assert.Equal(VesselPhaseVerdict.NotEstablished, e.Verdict);
        Assert.Equal(VesselPhaseCause.Refusal, e.Cause);
        var table = VesselCandidates.EvaluateCandidates(
            [new VesselCandidate("contested", Fixture("second-taker"), P(C(1, 1))), new VesselCandidate("clean", Fixture("local-deliver"), P(C(0, 2)))],
            [new VesselRoleProbe("baseline", "as written", [[], []])], Ticks);
        Assert.NotEmpty(table[0, 0].Trace!.WorldRefusals);
        Assert.Null(table.Untimed[0]);                                // only one clean row: nothing to separate
    }

    // ---- G6: name-stripping -------------------------------------------------------

    private static string Fingerprint(VesselCandidateTable t, IReadOnlyList<VesselPhaseEvidence> evidence)
    {
        var rows = t.Rows.Select(r =>
            $"{r.Candidate}/{r.Probe}:{r.Refusal}|{r.Trace?.Revision}|{(r.Trace is null ? "" : string.Join(";", r.Trace.Rows.Select(row => string.Join(",", row.Select(v => v.Key)))))}|{(r.Trace is null ? "" : string.Join(";", r.Trace.WorldRefusals))}");
        static string Sep(VesselCandidateSeparation? s) =>
            s is null ? "none" : $"{s.Probe}/{s.Timing}/{s.Index}/{s.Lane}/{string.Join("|", s.Groups.Select(g => g.Value + ":" + string.Join(",", g.Candidates)))}";
        return string.Join("\n", rows) + "\n" + string.Join(" ", t.Untimed.Select(Sep)) + "\n" + string.Join(" ", t.Timed.Select(Sep))
               + "\n" + string.Join("\n", evidence);
    }

    private static (VesselCandidateTable, IReadOnlyList<VesselPhaseEvidence>) Evaluate(Func<string, string> name)
    {
        var candidates = new[]
        {
            new VesselCandidate(name("local"), Fixture("local-deliver"), LocalRoles),
            new VesselCandidate(name("seamed"), Fixture("seamed-deliver"), SeamedRoles),
            new VesselCandidate(name("granted"), Fixture("accept-granted"), AcceptRoles),
            new VesselCandidate(name("withheld"), Fixture("accept-withheld"), AcceptRoles),
            new VesselCandidate(name("contested"), Fixture("second-taker"), P(C(1, 1), C(2, 1), C(0, 0)))
        };
        var probes = new[]
        {
            new VesselRoleProbe(name("baseline"), name("as written"), [[], [], [], [], []]),
            new VesselRoleProbe(name("cut handoff"), name("the last leg is blocked"),
                [[new VesselTimedEdit(0, 1, "cut 1")], [new VesselTimedEdit(1, 1, "cut 1")], [new VesselTimedEdit(0, 1, "cut 1")], [new VesselTimedEdit(0, 1, "cut 1")]])
        };
        var table = VesselCandidates.EvaluateCandidates(candidates, probes, Ticks);
        var evidence = table.Rows.Where(r => r.Trace is not null && r.Candidate < 4)
            .Select(r => VesselPhase.Check(Delivery(1, 2), r.Trace!)).ToList();
        return (table, evidence);
    }

    [Fact]
    public void G6_NameStripping_ByteIdentical()
    {
        var (t1, e1) = Evaluate(n => n);
        var rng = new Random(20261202);
        var (t2, e2) = Evaluate(_ => $"x{rng.Next():x8}");
        Assert.Equal(Fingerprint(t1, e1), Fingerprint(t2, e2));
        Assert.Equal(JsonSerializer.Serialize(t1), JsonSerializer.Serialize(t2));
        Assert.Equal(JsonSerializer.Serialize(e1), JsonSerializer.Serialize(e2));
        Assert.Equal(e1, e2);

        // Sanity: the probe that blocks the handoff really changed something, and the
        // candidate without a mapping for it was reported, not silently run.
        Assert.Contains(t1.Rows, r => r is { Probe: 1, Candidate: 4, Outcome: VesselCandidateOutcomeKind.AbsentRole });
        Assert.Equal(VesselPhaseCause.Horizon, VesselPhase.Check(Delivery(1, 2), t1[0, 1].Trace!).Cause);
    }

    // ---- Stage 0 surgical cherry-pick regressions --------------------------------

    [Fact]
    public void UntimedProjection_KeepsPassageCrossingsAndJumps_NoPadding()
    {
        // Repeated crossings on a saturated qualitative odometer (L t0 0 stays '+') must stay distinct steps.
        var prog = VesselParser.Parse("V 3\nT 4\nM\nC *\nC *\nP 0-1 1\nL t0 0\nO L0\n");
        var proj = new VesselProjection([L(0, 0)], [new VesselPassageAddress(0, 0)]);
        var trace = VesselProject.Record(prog.Machines, proj, 4);
        var steps = VesselProject.Collapse(trace);
        Assert.Equal(4, steps.Count(s => s.Passages[0].Flow == 1));

        // No Pad(): a 2-step smooth run vs a 3-step run carrying a jump must diverge untimed.
        var smooth = VesselParser.Parse("V 3\nT 3\nM\nC 3 0\nC *\nP 1-0 1\nL n0 2\nO L0\n");
        var jumpy = VesselParser.Parse("V 3\nT 3\nM\nC 3 0\nC *\nP 1-0 3\nL n0 1\nO L0\n");
        var ts = VesselProject.Record(smooth.Machines, P(L(0, 0)), 3);
        var tj = VesselProject.Record(jumpy.Machines, P(L(0, 0)), 3);
        Assert.Equal(VesselVerdict.Diverges, VesselProject.Compare(ts, tj, timing: false).Verdict);
    }

    [Fact]
    public void Phase_PassageOdometerCorroboration_RejectsNonOdometerAnchor()
    {
        var proj = new VesselProjection([L(0, 1), L(0, 2), L(0, 3)], [new VesselPassageAddress(0, 1)]);
        var trace = VesselProject.Record(Fixture("local-deliver").Machines, proj, Ticks);

        // L(0,2) is `L t1 0` on pipe 1 -> Established with passage corroboration.
        var valid = VesselPhase.Check(Delivery(1, 2) with { PassageIndex = 0 }, trace);
        Assert.Equal(VesselPhaseVerdict.Established, valid.Verdict);

        // L(0,3) is `L n2 0` (not `t1`) -> rejected as InvalidAnchor even though it turns '+'.
        var wrongAtom = VesselPhase.Check(Delivery(2, 2) with { PassageIndex = 0 }, trace);
        Assert.Equal(VesselPhaseVerdict.Violated, wrongAtom.Verdict);
        Assert.Equal(VesselPhaseCause.InvalidAnchor, wrongAtom.Cause);
    }

    [Fact]
    public void Assembly_OpenSlots_And_Reopen_PreservesLocalWitnessAndRefusesOutOfPartPeer()
    {
        var a = VesselAssembly.Of(Machines(OwnerOnly));
        var b = VesselAssembly.Of(Machines(TakerWithReader));
        Assert.Equal([new VesselSlotRef(0, VesselSlotKind.Proxy, 0)], VesselAssemble.OpenSlots(b));

        var combined = VesselAssemble.Combine([a, b], [new VesselPartBinding(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 1)]).Assembly!;
        Assert.Empty(VesselAssemble.OpenSlots(combined));

        var reopened = VesselAssemble.Reopen(combined);
        Assert.Empty(reopened.Losses);
        Assert.Equal(2, reopened.Parts.Count);
        Assert.Equal([new VesselSlotRef(0, VesselSlotKind.Proxy, 0)], VesselAssemble.OpenSlots(reopened.Parts[1]));
        Assert.Equal(new VesselEndpoint(0, 0), reopened.Parts[1].Machines[1].Proxy[0]); // restored to part-local M0

        // Out-of-part dangling peer inside a 1-machine part must be refused rather than silently attaching to next part.
        var dangling = VesselAssembly.Of(Machines("V 3\nT 2\nM\nC 1.0\nC 1 0\nP 0-1 1\n"));
        var badPlace = VesselAssemble.Place(dangling, a);
        Assert.Null(badPlace.Assembly);
        Assert.NotEmpty(badPlace.Refusals);
    }

    [Fact]
    public void Candidates_TypedKeysAndNullableProbeEdits_KeepCellZeroDistinctFromWordZero()
    {
        var cellZero = VesselParser.Parse("V 3\nT 2\nM\nC 2 0\nO c0\n");
        var wordZero = VesselParser.Parse("V 3\nT 2\nM\nC 2 1\nL n0 1 -0\nO L0\n");
        var cmp = VesselProject.Compare(
            VesselProject.Record(cellZero.Machines, P(C(0, 0)), 2),
            VesselProject.Record(wordZero.Machines, P(L(0, 0)), 2),
            timing: false);
        Assert.Equal(VesselVerdict.Incomparable, cmp.Verdict);

        // Nullable Edits[0] lets candidate 0 be AbsentRole while candidate 1 runs cleanly.
        var table = VesselCandidates.EvaluateCandidates(
            [new VesselCandidate("local", Fixture("local-deliver"), LocalRoles), new VesselCandidate("seamed", Fixture("seamed-deliver"), SeamedRoles)],
            [new VesselRoleProbe("seamed-only", "skip cand 0", [null, []])],
            Ticks);
        Assert.Equal(VesselCandidateOutcomeKind.AbsentRole, table[0, 0].Outcome);
        Assert.Equal(VesselCandidateOutcomeKind.Ran, table[1, 0].Outcome);
        Assert.NotNull(table.OutcomePartitions[0]);
    }
}
