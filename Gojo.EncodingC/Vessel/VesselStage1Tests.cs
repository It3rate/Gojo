using System.Text.Json;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

/// <summary>Stage-1 gate (A1–A8): composable assemblies, NEST / CHAIN (descriptive and
/// prescribed) / VIEW / OBSERVE / DRIVE, the edit-consistency guard, and empirical
/// certificate-preservation tests, on <c>NextRound/stage1_assembly_fixtures.md</c>.</summary>
public sealed class VesselStage1Tests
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
                if (File.Exists(Path.Combine(candidate, "NextRound", "stage1_assembly_fixtures.md")))
                    return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel/NextRound/stage1_assembly_fixtures.md.");
    }

    private static readonly Lazy<string> Markdown = new(() =>
        File.ReadAllText(Path.Combine(VesselDir(), "NextRound", "stage1_assembly_fixtures.md")));

    /// <summary>Headings are only used here, by the test, to find a block.</summary>
    private static VesselAssembly Part(string heading) =>
        VesselAssembly.Of(VesselParser.Parse(VesselParser.ExtractBlocks(Markdown.Value).Single(b => b.Name == heading).Body));

    private static VesselLaneRef L(int machine, int index) => new(machine, new VesselRef(VesselRefKind.Landmark, index));
    private static VesselLaneRef C(int machine, int index) => new(machine, new VesselRef(VesselRefKind.Cell, index));
    private static VesselProjection P(params VesselLaneRef[] lanes) => new(lanes);
    private static VesselPartBinding Proxy(int part, int machine, int slot, int peerPart, int peerMachine, int lane) =>
        new(part, machine, VesselSlotKind.Proxy, slot, peerPart, peerMachine, lane);
    private static VesselPartBinding Socket(int part, int machine, int slot, int peerPart, int peerMachine, int lane) =>
        new(part, machine, VesselSlotKind.Socket, slot, peerPart, peerMachine, lane);

    private const VesselPhaseStatus No = VesselPhaseStatus.No;
    private const VesselPhaseStatus Yes = VesselPhaseStatus.Yes;
    private static VesselPhaseState S(VesselPhaseStatus o, VesselPhaseStatus c) => new(o, c);

    /// <summary>Declared before any run: a crossing precedes custody; custody may end later.</summary>
    private static VesselPhaseContract Delivery(int occ, int cons) => new(
        new VesselLaneTest(occ, Plus), new VesselLaneTest(cons, Plus),
        [S(No, Yes)],
        [new(S(No, No), S(Yes, Yes)), new(S(Yes, Yes), S(Yes, No))]);

    // Part-local role projections: deliver [occurrence, custody], store [occurrence, custody].
    private static readonly VesselProjection DeliverRoles = P(L(0, 2), L(0, 3));
    private static readonly VesselProjection StoreRoles = P(L(0, 0), L(0, 1));

    private static VesselAssembly Ok(VesselAssemblyResult r)
    {
        Assert.True(r.Assembly is not null, string.Join("; ", r.Refusals.Select(x => $"{x.Binding}: {x.Reason}")));
        return r.Assembly!;
    }

    /// <summary>deliver → store, chained directly: store takes deliver's recipient cell
    /// and is admitted by deliver's completion word.</summary>
    private static VesselAssembly DeliverStore() => Ok(VesselOperators.Nest(
        [Part("deliver-part"), Part("store-part")],
        [Proxy(1, 0, 0, 0, 0, 0), Socket(1, 0, 0, 0, 0, 1)]));

    /// <summary>deliver → relay → store: the completion word takes one extra hop.</summary>
    private static VesselAssembly DeliverRelayStore() => Ok(VesselOperators.Nest(
        [Part("deliver-part"), Part("word-relay"), Part("store-part")],
        [Socket(1, 0, 0, 0, 0, 1), Socket(2, 0, 0, 1, 0, 0), Proxy(2, 0, 0, 0, 0, 0)]));

    private static VesselProjection Roles(VesselAssembly a, int deliverPart, int storePart) =>
        VesselOperators.Concat(VesselOperators.Lift(DeliverRoles, a, deliverPart)!, VesselOperators.Lift(StoreRoles, a, storePart)!);

    private static void Invariant(VesselAssembly a)
    {
        Assert.True(VesselVerifier.RelabelCheck(Ticks, [.. a.Machines]), "relabel invariance");
        Assert.True(VesselVerifier.ReorientCheck(Ticks, [.. a.Machines]), "reorientation invariance");
    }

    [Fact]
    public void Fixtures_AllVerify()
    {
        var log = new List<string>();
        Assert.True(VesselVerifier.VerifyMarkdown(Markdown.Value, true, log), string.Join("\n", log.TakeLast(20)));
        Assert.Equal(8, VesselParser.ExtractBlocks(Markdown.Value).Count);
        Assert.DoesNotContain(log, l => l.Contains("invariance: False", StringComparison.Ordinal));
    }

    // ---- A1: operadic associativity ---------------------------------------------------

    [Fact]
    public void A1_Nest_IsAssociative()
    {
        var a = Part("deliver-part");
        var b = Part("word-relay");
        var c = Part("store-part");

        var ab = Ok(VesselOperators.Nest([a, b], [Socket(1, 0, 0, 0, 0, 1)]));
        var left = Ok(VesselOperators.Nest([ab, c], [Socket(1, 0, 0, 0, 1, 0), Proxy(1, 0, 0, 0, 0, 0)]));

        var bc = Ok(VesselOperators.Nest([b, c], [Socket(1, 0, 0, 0, 0, 0)]));
        var right = Ok(VesselOperators.Nest([a, bc], [Socket(1, 0, 0, 0, 0, 1), Proxy(1, 1, 0, 0, 0, 0)]));

        Assert.Equal(VesselText.Write(left.Machines, Ticks), VesselText.Write(right.Machines, Ticks));
        static IEnumerable<string> Flat(VesselAssembly x) => VesselAssemble.Seams(x.Witness)
            .Select(s => $"{s.Machine}:{s.Kind}{s.Slot}<-{s.Peer}.{s.PeerLane}").Order(StringComparer.Ordinal);
        Assert.Equal(Flat(left), Flat(right));
        Assert.Equal(3, Flat(left).Count());

        // The same roles, lifted along each nesting path, land on the same flat lanes.
        var lp = VesselOperators.Concat(VesselOperators.Lift(DeliverRoles, left, 0, 0)!, VesselOperators.Lift(StoreRoles, left, 1)!);
        var rp = VesselOperators.Concat(VesselOperators.Lift(DeliverRoles, right, 0)!, VesselOperators.Lift(StoreRoles, right, 1, 1)!);
        Assert.Equal(lp.Lanes, rp.Lanes);
        var lt = VesselOperators.View(left, lp, Ticks);
        var rt = VesselOperators.View(right, rp, Ticks);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(lt, rt, timing: true).Verdict);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(lt, rt, timing: false).Verdict);

        Assert.Equal(new VesselPartRange(1, 1), VesselOperators.Range(left, [0, 1]));
        Assert.Equal(new VesselPartRange(2, 1), VesselOperators.Range(right, [1, 1]));
        Assert.Null(VesselOperators.Range(left, [2]));
        Invariant(left);
    }

    // ---- A2: parent reuse with two independent instances ---------------------------------

    [Fact]
    public void A2_ReceiveThenStore_TwoInstances_StayIsolated()
    {
        var single = DeliverStore();
        var roles = Roles(single, 0, 1);
        var run = VesselOperators.View(single, roles, Ticks);
        var deliver = VesselPhase.Check(Delivery(0, 1), run);
        var store = VesselPhase.Check(Delivery(2, 3), run);
        Assert.Equal((VesselPhaseVerdict.Established, 2), (deliver.Verdict, deliver.Tick));
        Assert.Equal((VesselPhaseVerdict.Established, 3), (store.Verdict, store.Tick));
        Assert.Equal(S(Yes, No), deliver.Final);                     // handed on: occurred, no longer held

        // Two instances of the same templates in one parent.
        var template = Part("deliver-part");
        var templateText = VesselText.Write(template.Machines, Ticks);
        var twin = Ok(VesselOperators.Nest(
            [template, template, Part("store-part"), Part("store-part")],
            [Proxy(2, 0, 0, 0, 0, 0), Socket(2, 0, 0, 0, 0, 1), Proxy(3, 0, 0, 1, 0, 0), Socket(3, 0, 0, 1, 0, 1)]));
        Assert.Equal(templateText, VesselText.Write(template.Machines, Ticks));
        Invariant(twin);

        var inst0 = Roles(twin, 0, 2);
        var inst1 = Roles(twin, 1, 3);
        var both = VesselOperators.Concat(inst0, inst1);
        var clean = VesselOperators.View(twin, both, Ticks);
        var blocked = VesselOperators.View(twin, both, Ticks, [new VesselTimedEdit(0, 0, "cut 1")]);   // block instance 0's handoff

        Assert.Equal(VesselPhaseCause.Horizon, VesselPhase.Check(Delivery(0, 1), blocked).Cause);
        Assert.Equal(VesselPhaseCause.Horizon, VesselPhase.Check(Delivery(2, 3), blocked).Cause);
        Assert.Equal(VesselPhaseVerdict.Established, VesselPhase.Check(Delivery(4, 5), blocked).Verdict);
        Assert.Equal(VesselPhaseVerdict.Established, VesselPhase.Check(Delivery(6, 7), blocked).Verdict);

        // Instance 1 is tick-for-tick unaffected by blocking instance 0.
        var i1Clean = VesselOperators.View(twin, inst1, Ticks);
        var i1Blocked = VesselOperators.View(twin, inst1, Ticks, [new VesselTimedEdit(0, 0, "cut 1")]);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(i1Clean, i1Blocked, timing: true).Verdict);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(
            VesselOperators.View(twin, inst0, Ticks), i1Clean, timing: true).Verdict);
        Assert.NotEqual(VesselVerdict.Identical, VesselProject.Compare(clean, blocked, timing: true).Verdict);
    }

    // ---- A3: an extra word hop ----------------------------------------------------------

    [Fact]
    public void A3_ExtraWordHop_IdenticalUntimed_DivergesTimed()
    {
        var direct = DeliverStore();
        var relayed = DeliverRelayStore();
        var d = VesselOperators.View(direct, Roles(direct, 0, 1), Ticks);
        var r = VesselOperators.View(relayed, Roles(relayed, 0, 2), Ticks);

        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(d, r, timing: false).Verdict);
        var timed = VesselProject.Compare(d, r, timing: true);
        Assert.Equal(VesselVerdict.Diverges, timed.Verdict);
        Assert.Equal(3, timed.Tick);
        Assert.Equal(4, VesselPhase.Check(Delivery(2, 3), r).Tick);  // store admitted one tick later
        Invariant(relayed);
    }

    // ---- A4: edit consistency and honest reopening -----------------------------------------

    [Fact]
    public void A4_TryEdit_RefusesSeamDrift_AndReopenReportsLosses()
    {
        var a = DeliverStore();
        var before = VesselText.Write(a.Machines, Ticks);

        // Rewriting deliver's publication (read by store's proxy and socket) is refused.
        var watch = VesselAssemble.TryEdit(a, 0, "watch L2");
        Assert.Null(watch.Assembly);
        Assert.Contains("publication", watch.Refusals[0].Reason, StringComparison.Ordinal);

        // Plugging a slot outside a stitch is refused, bound or open.
        Assert.Null(VesselAssemble.TryEdit(a, 1, "plug K0 0.2").Assembly);

        // A harmless interior edit is accepted, on a clone.
        var widened = Ok(VesselAssemble.TryEdit(a, 0, "width 0 1"));
        Assert.Same(a.Witness, widened.Witness);

        // An observer that would start taking is refused once it gains a pipe on its proxy.
        var observed = Ok(VesselOperators.Observe(a, Part("readonly-observer"), [Proxy(1, 0, 0, 0, 0, 0)]));
        var withCell = Ok(VesselAssemble.TryEdit(observed, 2, "cell 1 0"));
        var taking = VesselAssemble.TryEdit(withCell, 2, "add 0-1 1");
        Assert.Null(taking.Assembly);
        Assert.Contains("contested taker", taking.Refusals[0].Reason, StringComparison.Ordinal);

        Assert.Equal(before, VesselText.Write(a.Machines, Ticks));   // inputs never modified

        // Reopen a pristine assembly: every seam restored, no losses.
        var clean = VesselAssemble.Reopen(DeliverStore());
        Assert.Empty(clean.Losses);
        Assert.True(clean.Parts[1].Machines[0].Proxy[0].Formal);
        Assert.True(clean.Parts[1].Machines[0].Sockets[0].Formal);

        // Reopen after running the assembly in place: live state and moved stock are reported.
        var ran = DeliverStore();
        var world = new VesselWorld([.. ran.Machines]);
        world.Init();
        for (var t = 0; t < 2; t++)                                   // stop while the recipient still holds the unit
            world.Tick();
        var afterRun = VesselAssemble.Reopen(ran);
        Assert.Contains(afterRun.Losses, l => l.Contains("live state", StringComparison.Ordinal));
        Assert.Contains(afterRun.Losses, l => l.Contains("stays with its owner", StringComparison.Ordinal));

        // Reopen after a seam was rewired behind the witness's back: reported, quarantined to Peer = -1.
        var drifted = DeliverStore();
        drifted.Machines[1].Sockets[0] = new VesselEndpoint(0, 2);
        var afterDrift = VesselAssemble.Reopen(drifted);
        Assert.Contains(afterDrift.Losses, l => l.Contains("no longer reads", StringComparison.Ordinal));
        Assert.False(afterDrift.Parts[1].Machines[0].Sockets[0].Formal);
        Assert.Equal(-1, afterDrift.Parts[1].Machines[0].Sockets[0].Peer);
    }

    // ---- A5: OBSERVE is reader-only ------------------------------------------------------

    [Fact]
    public void A5_Observe_ReaderOnly_TakerRefused()
    {
        var target = Part("deliver-part");
        var lanes = P(L(0, 1), L(0, 2), L(0, 3), C(0, 2));
        var alone = VesselOperators.View(target, lanes, Ticks);

        var observed = Ok(VesselOperators.Observe(target, Part("readonly-observer"), [Proxy(1, 0, 0, 0, 0, 0)]));
        var withObserver = VesselOperators.View(observed, VesselOperators.Concat(lanes, P(L(1, 0))), Ticks);
        var targetOnly = VesselOperators.View(observed, lanes, Ticks);
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(alone, targetOnly, timing: true).Verdict);
        Assert.Equal("+", withObserver.Rows[Ticks][4].Key);           // the observer sees the delivered unit
        Assert.Equal("1", withObserver.Rows[Ticks][3].Key);           // and the target still holds it
        Invariant(observed);

        var refused = VesselOperators.Observe(target, Part("taking-observer"), [Proxy(1, 0, 0, 0, 0, 0)]);
        Assert.Null(refused.Assembly);
        Assert.Contains("would take", refused.Refusals[0].Reason, StringComparison.Ordinal);

        // The stitch alone would accept it (one taker is legal): OBSERVE is the stricter read-only law.
        Assert.NotNull(VesselAssemble.Combine([target, Part("taking-observer")], [Proxy(1, 0, 0, 0, 0, 0)]).Assembly);
        Assert.Null(VesselOperators.Observe(target, Part("readonly-observer"), [Proxy(0, 0, 0, 1, 0, 0)]).Assembly);
    }

    // ---- A6: descriptive versus prescribed CHAIN ----------------------------------------

    [Fact]
    public void A6_DescriptiveReads_PrescribedGates()
    {
        // Prescribed: ChainPrescribed builds the same world as the direct nest.
        var chained = Ok(VesselOperators.ChainPrescribed(Part("deliver-part"), 0, 1, Part("store-part"), 0, 0));
        var prescribed = Ok(VesselOperators.Nest([chained], [Proxy(0, 1, 0, 0, 0, 0)]));
        Assert.Equal(VesselText.Write(DeliverStore().Machines, Ticks), VesselText.Write(prescribed.Machines, Ticks));

        var roles = Roles(DeliverStore(), 0, 1);
        var run = VesselOperators.View(prescribed, roles, Ticks);
        var d = VesselPhase.Check(Delivery(0, 1), run);
        var s = VesselPhase.Check(Delivery(2, 3), run);
        var order = VesselOperators.ChainDescriptive(d, s, strict: true);
        Assert.Equal(VesselPrecedenceVerdict.Confirmed, order.Verdict);
        Assert.Equal(VesselPrecedenceVerdict.Violated, VesselOperators.ChainDescriptive(s, d).Verdict);
        Assert.Equal(VesselPrecedenceVerdict.Violated, VesselOperators.ChainDescriptive(d, d, strict: true).Verdict);

        // Suppress only the completion word (the odometer must now exceed 5); the parcel still arrives.
        var wordOnly = new[] { new VesselTimedEdit(0, 0, "mark 2 5") };
        var gated = VesselOperators.View(prescribed, roles, Ticks, wordOnly);
        Assert.Equal("1", VesselOperators.View(prescribed, P(C(0, 2)), Ticks, wordOnly).Rows[Ticks][0].Key);  // parcel waits at the recipient
        Assert.Equal(VesselPhaseCause.Horizon, VesselPhase.Check(Delivery(2, 3), gated).Cause);               // store never admitted

        // DRIVE with a constant grant instead of the completion word: the store runs anyway.
        var store = Ok(VesselOperators.Drive(Part("constant-grant"), Part("store-part"), [Socket(1, 0, 0, 0, 0, 0)]));
        var driven = Ok(VesselOperators.Nest([Part("deliver-part"), store], [Proxy(1, 1, 0, 0, 0, 0)]));
        var drivenRoles = VesselOperators.Concat(VesselOperators.Lift(DeliverRoles, driven, 0)!, VesselOperators.Lift(StoreRoles, driven, 1, 1)!);
        var drivenRun = VesselOperators.View(driven, drivenRoles, Ticks, wordOnly);
        var dd = VesselPhase.Check(Delivery(0, 1), drivenRun);
        var ds = VesselPhase.Check(Delivery(2, 3), drivenRun);
        Assert.Equal(VesselPhaseVerdict.Established, ds.Verdict);    // taken at t3, word or no word
        // With its completion word suppressed, deliver's own contract sees custody without
        // a declared occurrence: the forbidden state, at t2.
        Assert.Equal((VesselPhaseVerdict.Violated, VesselPhaseCause.ForbiddenState, 2), (dd.Verdict, dd.Cause, dd.Tick));

        // The descriptive read only reports; it cannot hold anything back.
        Assert.Equal(VesselPrecedenceCause.FirstNotEstablished, VesselOperators.ChainDescriptive(dd, ds).Cause);
        Assert.Equal(VesselPrecedenceCause.DifferentRuns, VesselOperators.ChainDescriptive(d, ds).Cause);
        Assert.Null(VesselOperators.Drive(Part("constant-grant"), Part("store-part"), [Socket(0, 0, 0, 1, 0, 0)]).Assembly);
    }

    // ---- A7: certificate preservation, tested ---------------------------------------------

    [Fact]
    public void A7_View_And_Observe_Preserve_ReadOnlyChain_CanBreak()
    {
        static (VesselPhaseVerdict, VesselPhaseCause, int?, VesselPhaseState?, VesselPhaseState?) Key(VesselPhaseEvidence e) =>
            (e.Verdict, e.Cause, e.Tick, e.At, e.Final);

        // VIEW: send / deliver / receive projections of one body certify the same delivery.
        var body = DeliverStore();
        var before = VesselText.Write(body.Machines, Ticks);
        var send = VesselOperators.View(body, P(L(0, 1), L(0, 2), L(0, 3)), Ticks);
        var deliver = VesselOperators.View(body, P(L(0, 2), L(0, 3)), Ticks);
        var receive = VesselOperators.View(body, P(L(0, 3), L(1, 1), L(0, 2)), Ticks);
        var k = Key(VesselPhase.Check(Delivery(1, 2), send));
        Assert.Equal(k, Key(VesselPhase.Check(Delivery(0, 1), deliver)));
        Assert.Equal(k, Key(VesselPhase.Check(Delivery(2, 0), receive)));
        Assert.Equal(VesselPhaseVerdict.Established, k.Item1);
        Assert.Equal(before, VesselText.Write(body.Machines, Ticks));

        // OBSERVE: attaching a reader leaves the target's evidence unchanged.
        var target = Part("deliver-part");
        var observed = Ok(VesselOperators.Observe(target, Part("readonly-observer"), [Proxy(1, 0, 0, 0, 0, 0)]));
        Assert.Equal(Key(VesselPhase.Check(Delivery(0, 1), VesselOperators.View(target, DeliverRoles, Ticks))),
            Key(VesselPhase.Check(Delivery(0, 1), VesselOperators.View(observed, DeliverRoles, Ticks))));

        // Read-only CHAIN: the consumer's contract holds when the pulse is chained directly
        // (a single word seam adds no latency), and breaks through one read-only relay hop:
        // the word arrives after the consumer's own one-tick window has closed.
        var consumerRoles = P(L(0, 1), L(0, 2));
        var direct = Ok(VesselOperators.ChainPrescribed(Part("pulse-source"), 0, 0, Part("pulse-consumer"), 0, 0));
        var viaRelay = Ok(VesselOperators.ChainPrescribed(
            Ok(VesselOperators.ChainPrescribed(Part("pulse-source"), 0, 0, Part("word-relay"), 0, 0)), 1, 0,
            Part("pulse-consumer"), 0, 0));
        var held = VesselPhase.Check(Delivery(0, 1), VesselOperators.View(direct, VesselOperators.Lift(consumerRoles, direct, 1)!, Ticks));
        var broken = VesselPhase.Check(Delivery(0, 1), VesselOperators.View(viaRelay, VesselOperators.Lift(consumerRoles, viaRelay, 1)!, Ticks));
        Assert.Equal((VesselPhaseVerdict.Established, 2), (held.Verdict, held.Tick));
        Assert.Equal((VesselPhaseVerdict.NotEstablished, VesselPhaseCause.Horizon), (broken.Verdict, broken.Cause));
        Invariant(direct);
        Invariant(viaRelay);

        // The same relay leaves the deliver → store certificate intact (A3): preservation is
        // a property of the composite, not of the operator, so composites are re-certified.
        var relayed = DeliverRelayStore();
        Assert.Equal(VesselPhaseVerdict.Established,
            VesselPhase.Check(Delivery(2, 3), VesselOperators.View(relayed, Roles(relayed, 0, 2), Ticks)).Verdict);
    }

    // ---- A8: name-stripping and invariance -------------------------------------------------

    private static (VesselCandidateTable, IReadOnlyList<VesselPhaseEvidence>, IReadOnlyList<VesselPrecedence>) Evaluate(Func<string, string> name)
    {
        var direct = DeliverStore();
        var relayed = DeliverRelayStore();
        var candidates = new[]
        {
            new VesselCandidate(name("direct"), new VesselProgram(Ticks, [.. direct.Machines]), Roles(direct, 0, 1)),
            new VesselCandidate(name("relayed"), new VesselProgram(Ticks, [.. relayed.Machines]), Roles(relayed, 0, 2))
        };
        var probes = new[]
        {
            new VesselRoleProbe(name("baseline"), name("as built"), [[], []]),
            new VesselRoleProbe(name("blocked"), name("handoff cut"), [[new VesselTimedEdit(0, 0, "cut 1")], [new VesselTimedEdit(0, 0, "cut 1")]])
        };
        var table = VesselCandidates.EvaluateCandidates(candidates, probes, Ticks);
        var evidence = table.Rows.Where(r => r.Trace is not null)
            .SelectMany(r => new[] { VesselPhase.Check(Delivery(0, 1), r.Trace!), VesselPhase.Check(Delivery(2, 3), r.Trace!) })
            .ToList();
        var order = Enumerable.Range(0, evidence.Count / 2)
            .Select(i => VesselOperators.ChainDescriptive(evidence[2 * i], evidence[2 * i + 1], strict: true)).ToList();
        return (table, evidence, order);
    }

    [Fact]
    public void A8_NameStripping_ByteIdentical_AndInvariant()
    {
        var (t1, e1, o1) = Evaluate(n => n);
        var rng = new Random(20261203);
        var (t2, e2, o2) = Evaluate(_ => $"x{rng.Next():x8}");
        Assert.Equal(JsonSerializer.Serialize(t1), JsonSerializer.Serialize(t2));
        Assert.Equal(JsonSerializer.Serialize(e1), JsonSerializer.Serialize(e2));
        Assert.Equal(JsonSerializer.Serialize(o1), JsonSerializer.Serialize(o2));
        Assert.NotNull(t1.Timed[0]);                                  // the relay hop is visible with timing
        Assert.Null(t1.Untimed[0]);                                   // and invisible without it
        Assert.All(o1.Take(2), o => Assert.Equal(VesselPrecedenceVerdict.Confirmed, o.Verdict));
        Assert.All(o1.Skip(2), o => Assert.Equal(VesselPrecedenceVerdict.Unresolved, o.Verdict));

        foreach (var a in new[] { DeliverStore(), DeliverRelayStore(),
                     Ok(VesselOperators.Observe(Part("deliver-part"), Part("readonly-observer"), [Proxy(1, 0, 0, 0, 0, 0)])),
                     Ok(VesselOperators.Drive(Part("constant-grant"), Part("store-part"), [Socket(1, 0, 0, 0, 0, 0)])) })
            Invariant(a);

        // Two independent builds of one composite serialize to the same witness.
        Assert.Equal(JsonSerializer.Serialize(VesselAssemble.Seams(DeliverRelayStore().Witness)),
            JsonSerializer.Serialize(VesselAssemble.Seams(DeliverRelayStore().Witness)));
    }

    // ---- Stage 1 surgical cherry-pick regressions -----------------------------------------

    [Fact]
    public void Stage1_WitnessedPlug_OfferingObserver_SeparateViewChain_AndLiftedPassages()
    {
        // 1. Newly plugged formal slot via TryEdit is witnessed and lifted cleanly by Reopen.
        var placed = Ok(VesselAssemble.Place(Part("deliver-part"), Part("store-part")));
        var pluggedWord = Ok(VesselAssemble.TryEdit(placed, 1, "plug K0 0.1"));
        var pluggedBoth = Ok(VesselAssemble.TryEdit(pluggedWord, 1, "plug c0 0.0"));
        Assert.Equal(2, VesselAssemble.Seams(pluggedBoth.Witness).Count);
        var reopened = VesselAssemble.Reopen(pluggedBoth);
        Assert.Empty(reopened.Losses);
        Assert.True(reopened.Parts[1].Machines[0].Proxy[0].Formal);
        Assert.True(reopened.Parts[1].Machines[0].Sockets[0].Formal);

        // 2. Observe refuses an offering observer (P 1-0 1, touching proxy cell 0 on B).
        var offerObs = VesselAssembly.Of(VesselParser.Parse("V 3\nT 4\nM\nC ?\nC 1 1\nP 1-0 1\nO c1\n"));
        var offerRefused = VesselOperators.Observe(Part("deliver-part"), offerObs, [Proxy(1, 0, 0, 0, 0, 0)]);
        Assert.Null(offerRefused.Assembly);
        Assert.NotEmpty(offerRefused.Refusals);

        // 3. ChainDescriptive works across two distinct View projections of the same run (via WorldRevision)
        //    and still returns DifferentRuns across differently edited runs.
        var ds = DeliverStore();
        var delProj = VesselOperators.Lift(new VesselProjection([L(0, 2), L(0, 3)], [new VesselPassageAddress(0, 1)]), ds, 0)!;
        var stProj = VesselOperators.Lift(new VesselProjection([L(0, 0), L(0, 1)], [new VesselPassageAddress(0, 0)]), ds, 1)!;
        var vDel = VesselOperators.View(ds, delProj, Ticks);
        var vSt = VesselOperators.View(ds, stProj, Ticks);
        var eDel = VesselPhase.Check(Delivery(0, 1) with { PassageIndex = 0 }, vDel);
        var eSt = VesselPhase.Check(Delivery(0, 1) with { PassageIndex = 0 }, vSt);
        Assert.Equal(VesselPhaseVerdict.Established, eDel.Verdict);
        Assert.Equal(VesselPhaseVerdict.Established, eSt.Verdict);
        Assert.NotEqual(eDel.Revision, eSt.Revision);                 // different projections
        Assert.Equal(eDel.WorldRevision, eSt.WorldRevision);          // same underlying world run
        var sepViewChain = VesselOperators.ChainDescriptive(eDel, eSt, strict: true);
        Assert.Equal(VesselPrecedenceVerdict.Confirmed, sepViewChain.Verdict);

        var editedSt = VesselOperators.View(ds, stProj, Ticks, [new VesselTimedEdit(0, 0, "fill 0 0")]);
        var diffRun = VesselOperators.ChainDescriptive(eDel, VesselPhase.Check(Delivery(0, 1) with { PassageIndex = 0 }, editedSt));
        Assert.Equal(VesselPrecedenceVerdict.Unresolved, diffRun.Verdict);
        Assert.Equal(VesselPrecedenceCause.DifferentRuns, diffRun.Cause);

        // 4. ChainPrescribed with paired extraBindings commits word + material seam atomically.
        var atomic = Ok(VesselOperators.ChainPrescribed(
            Part("deliver-part"), 0, 1,
            Part("store-part"), 0, 0,
            extraBindings: [Proxy(1, 0, 0, 0, 0, 0)]));
        Assert.Equal(VesselText.Write(ds.Machines, Ticks), VesselText.Write(atomic.Machines, Ticks));
    }
}
