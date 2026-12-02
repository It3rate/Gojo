using System.Text.Json;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.Encoding.Core.Tests;

/// <summary>Standalone conformance tests for <c>Gojo.Encoding.Core.Vessel</c> (zero
/// dependency on <c>Gojo.EncodingC</c>): invariance, atomic one-taker refusal, loss-reporting
/// <c>Reopen</c>, guarded <c>TryEdit</c>, two-lane phase contracts, two-part passive
/// expectations, four unknowns, replayable provenance, scoped <c>REFINE</c>, and byte-level
/// JSON Name-Stripping.</summary>
public sealed class VesselCoreTests
{
    private static readonly int Plus = VesselWords.Bit(VesselWords.After);
    private static readonly int AtMark = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

    private static VesselAssembly Parse(string vessel) => VesselAssembly.Of(VesselParser.Parse(vessel));
    private static VesselLaneRef L(int m, int i) => new(m, new VesselRef(VesselRefKind.Landmark, i));
    private static VesselLaneRef C(int m, int i) => new(m, new VesselRef(VesselRefKind.Cell, i));
    private static VesselLaneRef G(int m, int i) => new(m, new VesselRef(VesselRefKind.Goal, i));
    private static VesselProjection P(params VesselLaneRef[] lanes) => new(lanes);

    private static VesselAssembly Ok(VesselAssemblyResult r)
    {
        Assert.True(r.Assembly is not null, string.Join("; ", r.Refusals.Select(x => $"{x.Binding}: {x.Reason}")));
        return r.Assembly!;
    }

    [Fact]
    public void Layer1_ParseVerifyInvariance_And_AtomicOneTakerRefusal()
    {
        const string deliverText = """
            V 3
            T 6
            M
            C 1 1
            C 1 0
            C 1 0
            P 0-1 1
            P 1-2 1 ?L0:+
            L n1 0
            L t1 0
            L n2 0
            O c2 L1 L2
            """;
        var prog = VesselParser.Parse(deliverText);
        var run = VesselVerifier.RunSpecimen(prog.Ticks, prog.Machines, check: true);
        Assert.True(run.Ok, string.Join("\n", run.Output));
        Assert.True(VesselVerifier.RelabelCheck(prog.Ticks, prog.Machines));
        Assert.True(VesselVerifier.ReorientCheck(prog.Ticks, prog.Machines));

        // One-taker law: first taker succeeds; second taker on the same exported cell is refused atomically without mutating inputs.
        var host = VesselAssembly.Of(prog);
        var taker = Parse("M\nC ?\nC 1 0\nP 0-1 1\nL t0 0\nO L0");
        var snapshot = VesselText.Write(host.Machines, 6);
        var first = Ok(VesselAssemble.Combine([host, taker], [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));
        var second = VesselAssemble.Combine([first, taker], [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]);
        Assert.Null(second.Assembly);
        Assert.NotEmpty(second.Refusals);
        Assert.Equal(snapshot, VesselText.Write(host.Machines, 6));
    }

    [Fact]
    public void Assembly_ReopenQuarantinesStrandedPeers_And_TryEditGuardsPassivity()
    {
        var deliver = Parse("M\nC 1 1\nC 1 0\nP 0-1 1\nL t0 0\nO c1 L0");
        var store = Parse("M\nC ?\nC 1 0\nK ?\nP 0-1 1 ?K0:+\nL t0 0\nL n1 0\nO L0 L1");
        var composed = Ok(VesselOperators.ChainPrescribed(
            deliver, 0, 1, store, 0, 0,
            extraBindings: [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));

        // Advance live state across the seam, then Reopen: reports live-state loss and quarantines stranded peer to -1 (not 0).
        var world = new VesselWorld([.. composed.Machines]);
        world.Init();
        world.Tick();
        world.Tick();
        var reopened = VesselAssemble.Reopen(composed);
        Assert.Equal(2, reopened.Parts.Count);
        Assert.NotEmpty(reopened.Losses);
        Assert.Equal(-1, reopened.Parts[1].Machines[0].Proxy[0].Peer);
        Assert.Equal(-1, reopened.Parts[1].Machines[0].Sockets[0].Peer);

        // TryEdit refuses turning a read-only observer into a taker AND refuses plugging a body socket back into its passive observer.
        var body = Parse("M\nC 3 3\nC *\nK ?\nP 0-1 1\nO c0");
        var obs = Parse("M\nC ?\nL n0 2\nG L0 +\nO G0");
        var attached = Ok(VesselExpectation.Attach(body, obs, [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));
        var withCell = Ok(VesselAssemble.TryEdit(attached, 1, "cell 1 1"));
        var turnIntoTaker = VesselAssemble.TryEdit(withCell, 1, "add 1-0 1");
        Assert.Null(turnIntoTaker.Assembly);
        Assert.Contains("reader into a taker", turnIntoTaker.Refusals[0].Reason, StringComparison.Ordinal);

        var causalLoop = VesselAssemble.TryEdit(attached, 0, "plug K0 1.0");
        Assert.Null(causalLoop.Assembly);
        Assert.Contains("passively observes", causalLoop.Refusals[0].Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void PhaseAndOperators_TwoLaneOccurrenceVsCustody_And_WorldRevisionDescriptiveChain()
    {
        var deliver = Parse("M\nC 1 1\nC 1 0\nC 1 0\nP 0-1 1\nP 1-2 1 ?L0:+\nL n1 0\nL t1 0\nL n2 0\nO c2 L1 L2");
        var store = Parse("M\nC ?\nC 1 0\nK ?\nP 0-1 1 ?K0:+\nL t0 0\nL n1 0\nO L0 L1");
        var ds = Ok(VesselOperators.ChainPrescribed(
            deliver, 0, 1, store, 0, 0,
            extraBindings: [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));

        var no = VesselPhaseStatus.No;
        var yes = VesselPhaseStatus.Yes;
        var contract = new VesselPhaseContract(
            new VesselLaneTest(0, Plus),
            new VesselLaneTest(1, Plus),
            [new(no, yes)],
            [new(new(no, no), new(yes, yes)), new(new(yes, yes), new(yes, no))],
            PassageIndex: 0);

        // Separate Views over the same world run share WorldRevision so ChainDescriptive confirms strict order (t2 < t3).
        var delProj = new VesselProjection([L(0, 1), L(0, 2)], [new(0, 1)]);
        var stoProj = new VesselProjection([L(1, 0), L(1, 1)], [new(1, 0)]);
        var delEv = VesselPhase.Check(contract, VesselOperators.View(ds, delProj, 6));
        var stoEv = VesselPhase.Check(contract, VesselOperators.View(ds, stoProj, 6));
        Assert.Equal((VesselPhaseVerdict.Established, 2, yes, no), (delEv.Verdict, delEv.Tick, delEv.Final!.Value.Occurrence, delEv.Final.Value.Consequent));
        Assert.Equal((VesselPhaseVerdict.Established, 3, yes, yes), (stoEv.Verdict, stoEv.Tick, stoEv.Final!.Value.Occurrence, stoEv.Final.Value.Consequent));
        Assert.Equal(delEv.WorldRevision, stoEv.WorldRevision);

        var prec = VesselOperators.ChainDescriptive(delEv, stoEv, strict: true);
        Assert.Equal((VesselPrecedenceVerdict.Confirmed, 2, 3), (prec.Verdict, prec.FirstTick, prec.SecondTick));

        // Prefilled recipient without occurrence triggers ForbiddenState (No, Yes) at tick 0.
        var prefilled = VesselPhase.Check(contract, VesselOperators.View(deliver, delProj, 6, [new(0, 0, "fill 0 0"), new(0, 0, "fill 2 1")]));
        Assert.Equal((VesselPhaseVerdict.Violated, VesselPhaseCause.ForbiddenState, 0), (prefilled.Verdict, prefilled.Cause, prefilled.Tick));
    }

    [Fact]
    public void ExpectationAndRefine_TwoPartPassivity_BrokenVsColander_FourUnknowns_And_NameStripping()
    {
        var leaky = Parse("M\nC 3 3\nC *\nP 0-1 1\nO c0");
        var retain = Parse("M\nC ?\nL n0 2\nG L0 +\nO G0 L0");
        var drain = Parse("M\nC ?\nL n0 0\nG L0 0\nO G0 L0");

        var broken = Ok(VesselExpectation.Attach(leaky, retain, [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));
        var colander = Ok(VesselExpectation.Attach(leaky, drain, [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));

        // Two-part passivity holds on both attached expectations.
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(broken, [1], 6).Verdict);
        Assert.Equal(VesselPassivityVerdict.Passive, VesselExpectation.CheckPassivity(colander, [1], 6).Verdict);

        // Identical leaky body trace -> opposite expectation verdicts (Deviating vs Conforming).
        Assert.Equal(VesselVerdict.Identical, VesselProject.Compare(
            VesselOperators.View(broken, P(C(0, 0)), 6), VesselOperators.View(colander, P(C(0, 0)), 6), timing: true).Verdict);
        var holds = new VesselExpectationContract(new VesselLaneTest(0, AtMark));
        var emptyBy4 = new VesselExpectationContract(new VesselLaneTest(0, AtMark), ReachBy: 4);

        var bEv = VesselExpectation.Evaluate(holds, broken, P(G(1, 0)), 6);
        var cEv = VesselExpectation.Evaluate(emptyBy4, colander, P(G(1, 0)), 6);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Deviated, 1), (bEv.Verdict, bEv.Cause, bEv.FirstDeviationTick));
        Assert.Equal((VesselExpectationVerdict.Conforming, 3), (cEv.Verdict, cEv.FirstConformanceTick));

        // Relapse after reaching empty by deadline.
        var relapsed = VesselExpectation.Evaluate(emptyBy4, colander, P(G(1, 0)), 6, [new(0, 4, "fill 0 2")]);
        Assert.Equal((VesselExpectationVerdict.Deviating, VesselExpectationCause.Relapsed, 4, 3),
            (relapsed.Verdict, relapsed.Cause, relapsed.FirstDeviationTick, relapsed.FirstConformanceTick));

        // Causal feedback loop caught by CheckPassivity as Read; taking proxy caught by Attach/CheckPassivity as Taking.
        var drivenBody = Parse("M\nC 3 3\nC *\nK ?\nP 0-1 1 ?K0:+\nO c0");
        var refusedFeedback = VesselExpectation.Attach(drivenBody, retain,
            [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0), new(0, 0, VesselSlotKind.Socket, 0, 1, 0, 0)]);
        Assert.Null(refusedFeedback.Assembly);
        var manualFeedback = Ok(VesselAssemble.Combine([drivenBody, retain],
            [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0), new(0, 0, VesselSlotKind.Socket, 0, 1, 0, 0)]));
        Assert.Equal(VesselPassivityVerdict.Read, VesselExpectation.CheckPassivity(manualFeedback, [1], 6).Verdict);

        // Four unknowns stay distinct and never pass.
        Assert.Equal(VesselExpectationCause.OpenSlot, VesselExpectation.Evaluate(holds, retain, P(C(0, 0)), 6).Cause);
        Assert.Equal(VesselExpectationCause.Unknown, VesselExpectation.Evaluate(holds, retain, P(G(0, 0)), 6).Cause);
        Assert.Equal(VesselExpectationCause.AbsentRole, VesselExpectation.Evaluate(holds, retain, P(G(0, 9)), 6).Cause);
        Assert.Equal(VesselExpectationCause.Refusal, VesselExpectation.Evaluate(holds, broken, P(G(1, 0)), 6, [new(0, 0, "width 9 1")]).Cause);

        // Scoped REFINE: passes on intact container, fails with tick witness on leak, MissingProbe & RefusedProbe stay Unresolved.
        var intact = Ok(VesselExpectation.Attach(Parse("M\nC 3 3\nC *\nO c0"), retain, [new(1, 0, VesselSlotKind.Proxy, 0, 0, 0, 0)]));
        Assert.Equal(VesselRefineVerdict.Refines, VesselRefine.Check(holds, intact, P(G(1, 0)), [[]], 6).Verdict);
        var leakRef = VesselRefine.Check(holds, broken, P(G(1, 0)), [[]], 6);
        Assert.Equal((VesselRefineVerdict.Violated, VesselRefineCause.Deviated, 0, 1),
            (leakRef.Verdict, leakRef.Cause, leakRef.FirstViolatingProbe, leakRef.FirstViolatingTick));
        Assert.Equal(VesselRefineCause.MissingProbe, VesselRefine.Check(holds, intact, [new VesselRefineProbe(null, 6)]).Cause);
        Assert.Equal(VesselRefineCause.RefusedProbe, VesselRefine.Check(holds, intact, P(G(1, 0)), [[new(0, 0, "width 9 1")]], 6).Cause);

        // Replayable Provenance + UTF-8 JSON Name-Stripping invariance.
        byte[] Snapshot(Func<string, string> label)
        {
            var d = new VesselDerivation(label("broken-bucket"), ["cell 3 3", "cell *", "watch c0", "add 0-1 1"]);
            var prov = VesselExpectation.Provenance(leaky.Machines[0], d);
            var table = VesselCandidates.EvaluateCandidates(
                [new VesselCandidate(label("a"), new VesselProgram(6, [.. broken.Machines]), P(C(0, 0), G(1, 0))),
                 new VesselCandidate(label("b"), new VesselProgram(6, [.. colander.Machines]), P(C(0, 0), G(1, 0)))],
                [new VesselRoleProbe(label("base"), label("as-built"), [[], []])], 6);
            return JsonSerializer.SerializeToUtf8Bytes(new { bEv, cEv, leakRef, prov.Verdict, prov.RefusedStep, table });
        }

        var rng = new Random(20261202);
        Assert.Equal(Snapshot(s => s), Snapshot(_ => $"tok_{rng.Next():x8}"));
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

        // Caller's parsed machines must remain untouched: P~ still dormant, P0 still active, State still null.
        Assert.True(prog.Machines[0].Pipes[0].Active);
        Assert.False(prog.Machines[0].Pipes[1].Active);
        Assert.Null(prog.Machines[0].State);

        // Reusing prog in VesselAssembly.Of + View must recruit P~ at t7, not pre-recruited at t2.
        var assm = VesselAssembly.Of(prog);
        var trace = VesselOperators.View(assm, new VesselProjection(VesselOperators.Face(assm)), prog.Ticks);
        Assert.Null(trace.Refusal);
        Assert.Equal("{-0,+0}", trace.Rows[2][1].Value.ToString());
        Assert.Equal("{-0,+0}", trace.Rows[6][1].Value.ToString());
        Assert.Equal("+", trace.Rows[7][1].Value.ToString());
    }
}
