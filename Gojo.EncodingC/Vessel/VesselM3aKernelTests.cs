using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite F3–F12 (M3a-1): Shared-capacity typed kernel laws, seam kind maps, pressure witnesses,
/// per-kind landmarks, kind relabeling &amp; K=3 non-rotation counterexample, immutability, text parity, and typed diff.</summary>
public sealed class VesselM3aKernelTests
{
    // F3: Shared-room contention: room=1, #0 vs #1 competing offers; exact _irot alternation, loser keeps stock, no same-tick room reuse.
    [Fact]
    public void F3_SharedRoomContention_AlternatesAcrossTicksAndForbidsSameTickRoomReuse()
    {
        var prog = VesselTypedText.Parse("""
            T 3
            M #2
            C 4 3,0
            C 4 0,3
            C 2 0,0
            C 4 0,0
            P 0-2 1 #0
            P 1-2 1 #1
            P 2-3 1
            """);
        Assert.True(prog.Ok);

        var trace = VesselTypedPressure.Record(prog.Machines, 3);
        // t=1: c2 start room = 2 => both p0 (#0) and p1 (#1) enter c2 => c2 becomes (1,1) [full!]; p2 had 0 stock at t0.
        Assert.Equal([1, 1], trace.Snapshots[1].States[0].Vec[2]);
        // t=2: c2 starts FULL (room=0)! Even though p2 drains 1 unit from c2 to c3 during t=2,
        // room freed this tick is NOT reusable until t=3 => BOTH p0 and p1 are BlockedByRoom at t=2!
        Assert.Equal(2, trace.CoreTrace.Events.Count(e => e.Tick == 2 && e.Kind == VesselPressureKind.BlockedByRoom));
        Assert.Equal(1, trace.Snapshots[2].States[0].Scalar.N[2]); // 1 unit left in c2 after p2 drained 1
        // t=3: c2 starts with room=1 => exactly ONE of p0 or p1 wins (loser keeps its stock!), while p2 drains 1 -> c2 stays at total 1
        Assert.Equal(1, trace.Snapshots[3].States[0].Scalar.N[2]);
        Assert.Equal(2, trace.Snapshots[3].States[0].Scalar.N[3]); // c3 received 1 at t=2 and 1 at t=3
        Assert.Single(trace.CoreTrace.Events, e => e.Tick == 3 && e.Kind == VesselPressureKind.RoomContested);
    }

    // F4: Per-kind conservation and capacity invariants hold across multi-machine bijective + coarsening worlds.
    [Fact]
    public void F4_PerKindConservationAndCoarseningLedger_HoldEveryTick()
    {
        // M0 (K=2) pours #0 into M1 (K=2, bijective swap {0->1, 1->0}) and pours #1 into M2 (K=1, CollapseToBulk)
        var m0 = VesselTypedText.Parse("""
            T 3
            M #2
            C 6 3,3
            C ?
            C ?
            P 0-1 1 #0
            P 0-2 1 #1
            """).Machines[0];
        var m1 = VesselTypedText.Parse("""
            T 3
            M #2
            C 6 0,0
            O c0
            """).Machines[0];
        var m2 = VesselTypedText.Parse("""
            T 3
            M
            C 6 0
            O c0
            """).Machines[0];

        var stitched = VesselTypedStitch.Stitch(
            [m0, m1, m2],
            [
                new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [1, 0]), // M0.#0 -> M1.#1
                new VesselTypedBinding(0, VesselSlotKind.Proxy, 2, 2, 0, KindMap: [0, 0])  // M0 -> M2 bulk collapse
            ]);
        Assert.True(stitched.Ok);
        Assert.Equal([VesselTypedSeamKind.Bijection, VesselTypedSeamKind.CollapseToBulk], stitched.SeamKinds);

        var trace = VesselTypedPressure.Record(stitched.Machines, 3);
        Assert.Equal(VesselTraceRefusalKind.None, trace.CoreTrace.Refusal);
        // After 3 ticks: M0.c0 = (0,0), M1.c0 = (0,3) [local #1!], M2.c0 = (3) [bulk!]
        Assert.Equal([0, 0], trace.Snapshots[3].States[0].Vec[0]);
        Assert.Equal([0, 3], trace.Snapshots[3].States[1].Vec[0]);
        Assert.Equal([3], trace.Snapshots[3].States[2].Vec[0]);
        Assert.Contains(trace.TypedTransfers, t => t.DstOwnerMachine == 1 && t.SrcLocalKind == 0 && t.DstLocalKind == 1 && !t.Coarsened);
        Assert.Contains(trace.TypedTransfers, t => t.DstOwnerMachine == 2 && t.SrcLocalKind == 1 && t.DstLocalKind == 0 && t.Coarsened);
    }

    // F5-F6: Typed pressure witnesses: KindAbsentAtSource & RoomTakenByOtherKind.
    [Fact]
    public void F5_F6_TypedPressureDistinguishesKindAbsentAtSourceAndRoomTakenByOtherKind()
    {
        // F5: #1 pipe leaving a cell holding only (3, 0) emits ShortAtSource + KindAbsentAtSource
        var pAbsent = VesselTypedText.Parse("""
            T 1
            M #2
            C 4 3,0
            C 4 0,0
            P 0-1 1 #1
            """);
        var tAbsent = VesselTypedPressure.Record(pAbsent.Machines, 1);
        Assert.Contains(tAbsent.CoreTrace.Events, e => e.Kind == VesselPressureKind.ShortAtSource && e.Pipe == 0);
        Assert.Contains(tAbsent.Details, d => d.Kind == VesselTypedPressureKind.KindAbsentAtSource && d.Pipe == 0);

        // F6: Destination hold full of #1 blocks incoming #0 => BlockedByRoom + RoomTakenByOtherKind
        var pBlocked = VesselTypedText.Parse("""
            T 1
            M #2
            C 4 2,0
            C 2 0,2
            P 0-1 1 #0
            """);
        var tBlocked = VesselTypedPressure.Record(pBlocked.Machines, 1);
        Assert.Contains(tBlocked.CoreTrace.Events, e => e.Kind == VesselPressureKind.BlockedByRoom && e.Pipe == 0);
        Assert.Contains(tBlocked.Details, d => d.Kind == VesselTypedPressureKind.RoomTakenByOtherKind && d.Pipe == 0 && d.CompetingKindsMask == (1 << 1));
    }

    // F7: Seam laws: Buyer<->Seller bijection swap {0<->1}, 3-machine KindCycleConflict, OneToManyRefused (including reversible Use!),
    // AmbiguousExteriorSupply (including reversible Use!), and UnsupportedTypedCost.
    [Fact]
    public void F7_SeamLawsAndRefusals_EnforceBijectionCyclesCollapseAndExteriorRules()
    {
        // (a) Shared-counter Buyer <-> Seller swap {0<->1}: Buyer's #0 (funds) lands as Seller's #1; Seller's #0 (goods) lands as Buyer's #1!
        var buyer = VesselTypedText.Parse("""
            T 2
            M #2
            C 4 2,0
            C ?
            P 0-1 1 #0
            O c0
            """).Machines[0];
        var seller = VesselTypedText.Parse("""
            T 2
            M #2
            C 4 2,0
            C ?
            P 0-1 1 #0
            O c0
            """).Machines[0];
        var trade = VesselTypedStitch.Stitch(
            [buyer, seller],
            [
                new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [1, 0]),
                new VesselTypedBinding(1, VesselSlotKind.Proxy, 1, 0, 0, KindMap: [1, 0])
            ]);
        Assert.True(trade.Ok);
        var trTrade = VesselTypedPressure.Record(trade.Machines, 1);
        Assert.Equal([1, 1], trTrade.Snapshots[1].States[0].Vec[0]); // Buyer: 1 fund left + 1 good received
        Assert.Equal([1, 1], trTrade.Snapshots[1].States[1].Vec[0]); // Seller: 1 good left + 1 fund received

        // (b) 3-machine twisted bijection cycle: M0->M1 (id), M1->M2 (id), M2->M0 (swap 0<->1) => KindCycleConflict!
        var ring0 = VesselTypedText.Parse("T 1\nM #2\nC 2 1,0\nC ?\nP 0-1 1 #0\nO c0\n").Machines[0];
        var ring1 = VesselTypedText.Parse("T 1\nM #2\nC 2 0,0\nC ?\nP 0-1 1 #0\nO c0\n").Machines[0];
        var ring2 = VesselTypedText.Parse("T 1\nM #2\nC 2 0,0\nC ?\nP 0-1 1 #0\nO c0\n").Machines[0];
        var twisted = VesselTypedStitch.Stitch(
            [ring0, ring1, ring2],
            [
                new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0, 1]),
                new VesselTypedBinding(1, VesselSlotKind.Proxy, 1, 2, 0, [0, 1]),
                new VesselTypedBinding(2, VesselSlotKind.Proxy, 1, 0, 0, [1, 0])
            ]);
        Assert.False(twisted.Ok);
        Assert.Contains(twisted.Refusals, r => r.Kind == VesselTypedRefusalKind.KindCycleConflict);

        // (c) One-to-many K=1 -> K=2 seam refused (Vote 3bB: no DoseDeclaration)
        var bulkSrc = VesselTypedText.Parse("T 1\nM\nC 2 2\nC ?\nP 0-1 1\n").Machines[0];
        var typedDst = VesselTypedText.Parse("T 1\nM #2\nC 2 0,0\nO c0\n").Machines[0];
        var oneToMany = VesselTypedStitch.Stitch([bulkSrc, typedDst], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0])]);
        Assert.False(oneToMany.Ok);
        Assert.Contains(oneToMany.Refusals, r => r.Kind == VesselTypedRefusalKind.OneToManyRefused);

        // (d) Reversible Use pipe touching a CollapseToBulk proxy refuses at stitch time (cannot pull back from bulk!)
        var revTyped = VesselTypedText.Parse("T 1\nM #2\nC 2 1,1\nC ?\nL n0 0\nP 0-1 1 @L0\n").Machines[0];
        var bulkSink = VesselTypedText.Parse("T 1\nM\nC 2 0\nO c0\n").Machines[0];
        var revCollapse = VesselTypedStitch.Stitch([revTyped, bulkSink], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0, 0])]);
        Assert.False(revCollapse.Ok);
        Assert.Contains(revCollapse.Refusals, r => r.Kind == VesselTypedRefusalKind.OneToManyRefused);

        // (e) Multi-kind exterior '*' supply refused (including via reversible Use pipe!)
        var ambExt = VesselTypedText.Parse("T 1\nM #2\nC *\nC 4 0,0\nP 0-1 1\n");
        var trAmbExt = VesselTypedPressure.Record(ambExt.Machines, 1);
        Assert.Contains(trAmbExt.StructuralRefusals, r => r.Kind == VesselTypedRefusalKind.AmbiguousExteriorSupply);

        var revExt = VesselTypedText.Parse("T 1\nM #2\nC 4 2,2\nC *\nL n0 0\nP 0-1 1 @L0\n");
        var trRevExt = VesselTypedPressure.Record(revExt.Machines, 1);
        Assert.Contains(trRevExt.StructuralRefusals, r => r.Kind == VesselTypedRefusalKind.AmbiguousExteriorSupply);

        // (f) Cost > 1 on K >= 2 refused (Vote 4bB)
        var badCost = VesselTypedText.Parse("T 1\nM #2\nC 4 2,0\nC 4 0,0\nP 0-1 1 2:1 #0\n");
        Assert.False(badCost.Ok);
        Assert.Contains(badCost.Refusals, r => r.Kind == VesselTypedRefusalKind.UnsupportedTypedCost);
    }

    // F8: Per-kind landmark n0#0 / n0#1 gates pipes with exact 1-tick socket latency and hysteresis.
    [Fact]
    public void F8_PerKindLandmarkGatesPipes_WithExactOneTickSocketLatency()
    {
        // M0 holds (1, 2). L0 = n0#0 0 (starts After because n0#0=1 > 0). Exported on O L0.
        // At t=1, p0 drains #0 -> n0#0 becomes 0 => L0 becomes AtFromAfter (0), gathered to M1.K0 at end of t=1.
        // At t=2, M1's pipe gated ?K0:0 opens and moves M1's stock!
        var m0 = VesselTypedText.Parse("""
            T 3
            M #2
            C 4 1,2
            C 4 0,0
            P 0-1 1 #0
            L n0#0 0
            O L0
            """).Machines[0];
        var m1 = VesselTypedText.Parse("""
            T 3
            M #2
            C 4 0,1
            C 4 0,0
            K ?
            P 0-1 1 ?K0:0 #1
            """).Machines[0];

        var stitched = VesselTypedStitch.Stitch([m0, m1], [new VesselTypedBinding(1, VesselSlotKind.Socket, 0, 0, 0)]);
        Assert.True(stitched.Ok);

        var trace = VesselTypedPressure.Record(stitched.Machines, 3);
        // t=1: M1's K0 was After (from t=0), so M1.p0 is GateClosed at t=1!
        Assert.Equal([0, 1], trace.Snapshots[1].States[1].Vec[0]);
        Assert.Equal([0, 0], trace.Snapshots[1].States[1].Vec[1]);
        // t=2: M1's K0 is now AtFromAfter (gathered after t=1), so M1.p0 fires at t=2!
        Assert.Equal([0, 0], trace.Snapshots[2].States[1].Vec[0]);
        Assert.Equal([0, 1], trace.Snapshots[2].States[1].Vec[1]);
    }

    // F9: Kind relabeling invariance (K=2 swap & K=3 cyclic rotation with transported _krot)
    // AND Claude's K=3 non-rotation counterexample proving draw-order sensitivity!
    [Fact]
    public void F9_KindRelabelInvariance_AndK3NonRotationCounterexample()
    {
        // K=2 swap invariance
        var a2 = VesselTypedText.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n").Machines;
        var b2 = VesselTypedText.Parse("T 2\nM #2\nC 4 1,2\nC 4 0,0\nP 0-1 1 #1\n").Machines;
        var ta2 = VesselTypedPressure.Record(a2, 2);
        var tb2 = VesselTypedPressure.Record(b2, 2);
        Assert.Equal(ta2.Snapshots[2].States[0].Vec[1][0], tb2.Snapshots[2].States[0].Vec[1][1]);
        Assert.Equal(ta2.Snapshots[2].States[0].Vec[1][1], tb2.Snapshots[2].States[0].Vec[1][0]);

        // K=3 non-rotation counterexample (Claude Phase 2 catch!):
        // Cell holds (1,1,1), bulk pipe width 2 into cap-2 receiver.
        // Cyclic order (0,1,2) starting at krot=0 draws #0 then #1 (leaving #2).
        // Non-rotation swap (0<->1, 2 fixed): if initial stock is (1,1,1) and we start at swapped index 1,
        // cyclic order from 1 is 1 -> 2 -> 0 (draws #1 then #2, NOT #1 then #0!).
        var orig3 = VesselTypedText.Parse("T 1\nM #3\nC 4 1,1,1\nC 2 0,0,0\nP 0-1 2\n").Machines;
        var wOrig = new VesselTypedWorld(orig3.Select(m => m.Clone()).ToList());
        wOrig.Init();
        wOrig.Tick();
        // Draws #0, #1 => dst = (1, 1, 0), src = (0, 0, 1)
        Assert.Equal([1, 1, 0], wOrig.Machines[0].State!.Vec[1]);

        // Swap 0<->1 and transport cursor 0 -> 1: cyclic scan from 1 visits 1, 2 (so #2 moves instead of #0!)
        var swap3 = VesselTypedText.Parse("T 1\nM #3\nC 4 1,1,1\nC 2 0,0,0\nP 0-1 2\n").Machines;
        var wSwap = new VesselTypedWorld(swap3.Select(m => m.Clone()).ToList());
        wSwap.Init();
        wSwap.SetKindRotor(0, 1); // transported start cursor 0 -> 1
        wSwap.Tick();
        // Draws #1, #2 => dst = (0, 1, 1) — genuinely different under non-rotation!
        Assert.Equal([0, 1, 1], wSwap.Machines[0].State!.Vec[1]);

        // Cyclic rotation (0->1, 1->2, 2->0) with cursor transported 0 -> 1: draws #1, #2 => exact image of {#0, #1}!
        var rot3 = VesselTypedText.Parse("T 1\nM #3\nC 4 1,1,1\nC 2 0,0,0\nP 0-1 2\n").Machines;
        var wRot = new VesselTypedWorld(rot3.Select(m => m.Clone()).ToList());
        wRot.Init();
        wRot.SetKindRotor(0, 1);
        wRot.Tick();
        // Image of original (1,1,0) under rotation +1 is (0,1,1) — exact match!
        Assert.Equal([0, 1, 1], wRot.Machines[0].State!.Vec[1]);
    }

    // F10: Caller immutability and zero exceptions on malformed inputs (refusals as data).
    [Fact]
    public void F10_CallerUntouchedAndMalformedInputsReturnRefusalsAsData()
    {
        var prog = VesselTypedText.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n");
        var before = VesselTypedText.Write(prog.Machines, 2);
        var trace = VesselTypedPressure.Record(prog.Machines, 2);
        Assert.Equal(VesselTraceRefusalKind.None, trace.CoreTrace.Refusal);
        Assert.Equal(before, VesselTypedText.Write(prog.Machines, 2));
        Assert.Null(prog.Machines[0].State);

        // Malformed inputs return structured refusals, never throwing
        var badK = VesselTypedText.Parse("T 1\nM #5\nC 2 1,0,0,0,0\n");
        Assert.False(badK.Ok);
        Assert.Contains(badK.Refusals, r => r.Kind == VesselTypedRefusalKind.InvalidKindCount);

        var badVec = VesselTypedText.Parse("T 1\nM #2\nC 2 2,2\n");
        Assert.False(badVec.Ok);
        Assert.Contains(badVec.Refusals, r => r.Kind == VesselTypedRefusalKind.InvalidInitialVector);

        var badMask = VesselTypedText.Parse("T 1\nM #2\nC 2 1,0\nC 2 0,0\nP 0-1 1 #9\n");
        Assert.False(badMask.Ok);
        Assert.Contains(badMask.Refusals, r => r.Kind == VesselTypedRefusalKind.InvalidKindMask);

        var m = prog.Machines[0].Clone();
        Assert.False(VesselTypedEdits.TryApply(m, "fill 0 2", out var fillRef)); // scalar fill refused on K=2
        Assert.Equal(VesselTypedRefusalKind.InvalidInitialVector, fillRef);
        Assert.False(VesselTypedEdits.TryApply(m, "mask 0 #9", out var maskRef));
        Assert.Equal(VesselTypedRefusalKind.InvalidKindMask, maskRef);
    }

    // F11: VesselTypedText with no typed tokens produces identical machines to VesselParser.Parse.
    [Fact]
    public void F11_UntypedTextReader_MatchesVesselParserParseExactly()
    {
        const string sample = """
            T 4
            M
            C 5 3
            C 5 0
            P 0-1 2
            L n0 1
            G L0 0
            O c1 L0
            """;
        var coreProg = VesselParser.Parse(sample);
        var typedProg = VesselTypedText.Parse(sample);
        Assert.True(typedProg.Ok);
        Assert.Equal(coreProg.Ticks, typedProg.Ticks);
        Assert.Equal(VesselText.Write(coreProg.Machines, coreProg.Ticks),
            VesselText.Write(typedProg.Machines.Select(m => m.ToVessel3Base()).ToList(), typedProg.Ticks));
    }

    // F12: VesselTypedDiff distinguishes equal-total opposite mixes (2,0) vs (0,2) and keeps omitted/invalid kinds Unobserved.
    [Fact]
    public void F12_TypedDiffDetectsOppositeMixAtEqualTotal_AndKeepsOmittedKindsUnobserved()
    {
        var mixA = VesselTypedText.Parse("T 1\nM #2\nC 4 2,0\n").Machines;
        var mixB = VesselTypedText.Parse("T 1\nM #2\nC 4 0,2\n").Machines;

        var proj = new VesselTypedProjection([
            new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: null), // total
            new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),    // #0
            new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 1),    // #1
            new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 3)     // out-of-range => Unobserved (NOT 0!)
        ]);

        var traceA = VesselTypedDiff.Project(mixA, proj, 1);
        var traceB = VesselTypedDiff.Project(mixB, proj, 1);
        var diff = VesselTypedDiff.Compare(traceA, traceB);

        Assert.Equal(VesselDiffDisposition.Changed, diff.Overall);
        Assert.Equal(VesselDiffDisposition.Unchanged, diff.Lanes[0].Status);  // total 2 == 2
        Assert.Equal(VesselDiffDisposition.Changed, diff.Lanes[1].Status);    // #0: 2 -> 0
        Assert.Equal(VesselDiffDisposition.Changed, diff.Lanes[2].Status);    // #1: 0 -> 2
        Assert.Equal(VesselDiffDisposition.Unobserved, diff.Lanes[3].Status); // omitted kind stays Unobserved!
    }
}
