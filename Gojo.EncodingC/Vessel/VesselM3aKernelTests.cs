using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite F3–F12 (Core V4): Shared-capacity typed kernel laws, seam kind maps, pressure witnesses,
/// per-kind landmarks, kind relabeling &amp; K=3 non-rotation counterexample, immutability, text parity, and typed diff.</summary>
public sealed class VesselM3aKernelTests
{
    [Fact]
    public void F3_SharedRoomContention_AlternatesAcrossTicksAndForbidsSameTickRoomReuse()
    {
        var prog = VesselParser.TryParse("""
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

        var trace = VesselPressureRead.Record(prog.Program!.Machines, 3);
        Assert.Equal([1, 1], trace.Snapshots[1].States[0].Vec![2]);
        Assert.Equal(2, trace.Events.Count(e => e.Tick == 2 && e.Kind == VesselPressureKind.BlockedByRoom));
        Assert.Equal(1, trace.Snapshots[2].States[0].N[2]);
        Assert.Equal(1, trace.Snapshots[3].States[0].N[2]);
        Assert.Equal(2, trace.Snapshots[3].States[0].N[3]);
        Assert.Single(trace.Events, e => e.Tick == 3 && e.Kind == VesselPressureKind.RoomContested);
    }

    [Fact]
    public void F4_PerKindConservationAndCoarseningLedger_HoldEveryTick()
    {
        var m0 = VesselParser.Parse("""
            T 3
            M #2
            C 6 3,3
            C ?
            C ?
            P 0-1 1 #0
            P 0-2 1 #1
            """).Machines[0];
        var m1 = VesselParser.Parse("""
            T 3
            M #2
            C 6 0,0
            O c0
            """).Machines[0];
        var m2 = VesselParser.Parse("""
            T 3
            M
            C 6 0
            O c0
            """).Machines[0];

        var stitched = VesselStitch.Stitch(
            [m0, m1, m2],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [1, 0]),
                new VesselBinding(0, VesselSlotKind.Proxy, 2, 2, 0, KindMap: [0, 0])
            ]);
        Assert.NotNull(stitched.Machines);
        Assert.Empty(stitched.Refusals);
        Assert.Equal([VesselSeamKind.Bijection, VesselSeamKind.CollapseToBulk], stitched.SeamKinds);

        var trace = VesselPressureRead.Record(stitched.Machines!, 3);
        Assert.Equal(VesselTraceRefusalKind.None, trace.Refusal);
        Assert.Equal([0, 0], trace.Snapshots[3].States[0].Vec![0]);
        Assert.Equal([0, 3], trace.Snapshots[3].States[1].Vec![0]);
        Assert.Equal([3], trace.Snapshots[3].States[2].Vec![0]);
        Assert.Contains(trace.TypedTransfers, t => t.DstOwnerMachine == 1 && t.SrcLocalKind == 0 && t.DstLocalKind == 1 && !t.Coarsened);
        Assert.Contains(trace.TypedTransfers, t => t.DstOwnerMachine == 2 && t.SrcLocalKind == 1 && t.DstLocalKind == 0 && t.Coarsened);
    }

    [Fact]
    public void F5_F6_TypedPressureDistinguishesKindAbsentAtSourceAndRoomTakenByOtherKind()
    {
        var pAbsent = VesselParser.Parse("""
            T 1
            M #2
            C 4 3,0
            C 4 0,0
            P 0-1 1 #1
            """);
        var tAbsent = VesselPressureRead.Record(pAbsent.Machines, 1);
        Assert.Contains(tAbsent.Events, e => e.Kind == VesselPressureKind.ShortAtSource && e.Pipe == 0);
        Assert.Contains(tAbsent.TypedDetails, d => d.Kind == VesselTypedPressureKind.KindAbsentAtSource && d.Pipe == 0);

        var pBlocked = VesselParser.Parse("""
            T 1
            M #2
            C 4 2,0
            C 2 0,2
            P 0-1 1 #0
            """);
        var tBlocked = VesselPressureRead.Record(pBlocked.Machines, 1);
        Assert.Contains(tBlocked.Events, e => e.Kind == VesselPressureKind.BlockedByRoom && e.Pipe == 0);
        Assert.Contains(tBlocked.TypedDetails, d => d.Kind == VesselTypedPressureKind.RoomTakenByOtherKind && d.Pipe == 0 && d.CompetingKindsMask == (1 << 1));
    }

    [Fact]
    public void F7_SeamLawsAndRefusals_EnforceBijectionCyclesCollapseAndExteriorRules()
    {
        var buyer = VesselParser.Parse("""
            T 2
            M #2
            C 4 2,0
            C ?
            P 0-1 1 #0
            O c0
            """).Machines[0];
        var seller = VesselParser.Parse("""
            T 2
            M #2
            C 4 2,0
            C ?
            P 0-1 1 #0
            O c0
            """).Machines[0];
        var trade = VesselStitch.Stitch(
            [buyer, seller],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [1, 0]),
                new VesselBinding(1, VesselSlotKind.Proxy, 1, 0, 0, KindMap: [1, 0])
            ]);
        Assert.NotNull(trade.Machines);
        var trTrade = VesselPressureRead.Record(trade.Machines!, 1);
        Assert.Equal([1, 1], trTrade.Snapshots[1].States[0].Vec![0]);
        Assert.Equal([1, 1], trTrade.Snapshots[1].States[1].Vec![0]);

        var ring0 = VesselParser.Parse("T 1\nM #2\nC 2 1,0\nC ?\nP 0-1 1 #0\nO c0\n").Machines[0];
        var ring1 = VesselParser.Parse("T 1\nM #2\nC 2 0,0\nC ?\nP 0-1 1 #0\nO c0\n").Machines[0];
        var ring2 = VesselParser.Parse("T 1\nM #2\nC 2 0,0\nC ?\nP 0-1 1 #0\nO c0\n").Machines[0];
        var twisted = VesselStitch.Stitch(
            [ring0, ring1, ring2],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 1]),
                new VesselBinding(1, VesselSlotKind.Proxy, 1, 2, 0, KindMap: [0, 1]),
                new VesselBinding(2, VesselSlotKind.Proxy, 1, 0, 0, KindMap: [1, 0])
            ]);
        Assert.False(twisted.Ok);
        Assert.Contains(twisted.StructuredRefusals, r => r.Kind == VesselStructuralRefusalKind.KindCycleConflict);

        var bulkSrc = VesselParser.Parse("T 1\nM\nC 2 2\nC ?\nP 0-1 1\n").Machines[0];
        var typedDst = VesselParser.Parse("T 1\nM #2\nC 2 0,0\nO c0\n").Machines[0];
        var oneToMany = VesselStitch.Stitch([bulkSrc, typedDst], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0])]);
        Assert.False(oneToMany.Ok);
        Assert.Contains(oneToMany.StructuredRefusals, r => r.Kind is VesselStructuralRefusalKind.CollapseDrawRefused or VesselStructuralRefusalKind.InvalidKindMap);

        var revTyped = VesselParser.Parse("T 1\nM #2\nC 2 1,1\nC ?\nL n0 0\nP 0-1 1 @L0\n").Machines[0];
        var bulkSink = VesselParser.Parse("T 1\nM\nC 2 0\nO c0\n").Machines[0];
        var revCollapse = VesselStitch.Stitch([revTyped, bulkSink], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 0])]);
        Assert.False(revCollapse.Ok);
        Assert.Contains(revCollapse.StructuredRefusals, r => r.Kind == VesselStructuralRefusalKind.CollapseDrawRefused);

        var ambExt = VesselParser.Parse("T 1\nM #2\nC *\nC 4 0,0\nP 0-1 1\n");
        var trAmbExt = VesselPressureRead.Record(ambExt.Machines, 1);
        Assert.Contains(trAmbExt.StructuralRefusals, r => r.Kind == VesselStructuralRefusalKind.AmbiguousExteriorSupply);

        var revExt = VesselParser.Parse("T 1\nM #2\nC 4 2,2\nC *\nL n0 0\nP 0-1 1 @L0\n");
        var trRevExt = VesselPressureRead.Record(revExt.Machines, 1);
        Assert.Contains(trRevExt.StructuralRefusals, r => r.Kind == VesselStructuralRefusalKind.AmbiguousExteriorSupply);

        var badCost = VesselParser.TryParse("T 1\nM #2\nC 4 2,0\nC 4 0,0\nP 0-1 1 2:1 #0\n");
        Assert.False(badCost.Ok);
        Assert.Contains(badCost.Refusals, r => r.Kind == VesselStructuralRefusalKind.UnsupportedTypedCost);
    }

    [Fact]
    public void F8_PerKindLandmarkGatesPipes_WithExactOneTickSocketLatency()
    {
        var m0 = VesselParser.Parse("""
            T 3
            M #2
            C 4 1,2
            C 4 0,0
            P 0-1 1 #0
            L n0#0 0
            O L0
            """).Machines[0];
        var m1 = VesselParser.Parse("""
            T 3
            M #2
            C 4 0,1
            C 4 0,0
            K ?
            P 0-1 1 ?K0:0 #1
            """).Machines[0];

        var stitched = VesselStitch.Stitch([m0, m1], [new VesselBinding(1, VesselSlotKind.Socket, 0, 0, 0)]);
        Assert.NotNull(stitched.Machines);

        var trace = VesselPressureRead.Record(stitched.Machines!, 3);
        Assert.Equal([0, 1], trace.Snapshots[1].States[1].Vec![0]);
        Assert.Equal([0, 0], trace.Snapshots[1].States[1].Vec![1]);
        Assert.Equal([0, 0], trace.Snapshots[2].States[1].Vec![0]);
        Assert.Equal([0, 1], trace.Snapshots[2].States[1].Vec![1]);
    }

    [Fact]
    public void F9_KindRelabelInvariance_AndK3NonRotationCounterexample()
    {
        var a2 = VesselParser.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n").Machines;
        var b2 = VesselParser.Parse("T 2\nM #2\nC 4 1,2\nC 4 0,0\nP 0-1 1 #1\n").Machines;
        var ta2 = VesselPressureRead.Record(a2, 2);
        var tb2 = VesselPressureRead.Record(b2, 2);
        Assert.Equal(ta2.Snapshots[2].States[0].Vec![1][0], tb2.Snapshots[2].States[0].Vec![1][1]);
        Assert.Equal(ta2.Snapshots[2].States[0].Vec![1][1], tb2.Snapshots[2].States[0].Vec![1][0]);

        var orig3 = VesselParser.Parse("T 1\nM #3\nC 4 1,1,1\nC 2 0,0,0\nP 0-1 2\n").Machines;
        var wOrig = new VesselWorld(orig3.Select(m => m.Clone()).ToList());
        wOrig.Init();
        wOrig.Tick();
        Assert.Equal([1, 1, 0], wOrig.Machines[0].State!.Vec![1]);

        var swap3 = VesselParser.Parse("T 1\nM #3\nC 4 1,1,1\nC 2 0,0,0\nP 0-1 2\n").Machines;
        var wSwap = new VesselWorld(swap3.Select(m => m.Clone()).ToList());
        wSwap.Init();
        wSwap.SetKindRotor(0, 1);
        wSwap.Tick();
        Assert.Equal([0, 1, 1], wSwap.Machines[0].State!.Vec![1]);

        var rot3 = VesselParser.Parse("T 1\nM #3\nC 4 1,1,1\nC 2 0,0,0\nP 0-1 2\n").Machines;
        var wRot = new VesselWorld(rot3.Select(m => m.Clone()).ToList());
        wRot.Init();
        wRot.SetKindRotor(0, 1);
        wRot.Tick();
        Assert.Equal([0, 1, 1], wRot.Machines[0].State!.Vec![1]);
    }

    [Fact]
    public void F10_CallerUntouchedAndMalformedInputsReturnRefusalsAsData()
    {
        var prog = VesselParser.Parse("T 2\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n");
        var before = VesselText.Write(prog.Machines, 2);
        var trace = VesselPressureRead.Record(prog.Machines, 2);
        Assert.Equal(VesselTraceRefusalKind.None, trace.Refusal);
        Assert.Equal(before, VesselText.Write(prog.Machines, 2));
        Assert.Null(prog.Machines[0].State);

        var badK = VesselParser.TryParse("T 1\nM #5\nC 2 1,0,0,0,0\n");
        Assert.False(badK.Ok);
        Assert.Contains(badK.Refusals, r => r.Kind == VesselStructuralRefusalKind.InvalidKindCount);

        var badVec = VesselParser.TryParse("T 1\nM #2\nC 2 2,2\n");
        Assert.False(badVec.Ok);
        Assert.Contains(badVec.Refusals, r => r.Kind == VesselStructuralRefusalKind.InvalidInitialVector);

        var badMask = VesselParser.TryParse("T 1\nM #2\nC 2 1,0\nC 2 0,0\nP 0-1 1 #9\n");
        Assert.False(badMask.Ok);
        Assert.Contains(badMask.Refusals, r => r.Kind == VesselStructuralRefusalKind.InvalidKindMask);

        var m = prog.Machines[0].Clone();
        Assert.False(VesselEdits.TryApply(m, "fill 0 2", out _, out var fillRef));
        Assert.Equal(VesselStructuralRefusalKind.InvalidInitialVector, fillRef);
        Assert.False(VesselEdits.TryApply(m, "mask 0 #9", out _, out var maskRef));
        Assert.Equal(VesselStructuralRefusalKind.InvalidKindMask, maskRef);
    }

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
        var tryProg = VesselParser.TryParse(sample);
        Assert.True(tryProg.Ok);
        Assert.Equal(coreProg.Ticks, tryProg.Program!.Ticks);
        Assert.Equal(VesselText.Write(coreProg.Machines, coreProg.Ticks),
            VesselText.Write(tryProg.Program!.Machines, tryProg.Program!.Ticks));
    }

    [Fact]
    public void F12_TypedDiffDetectsOppositeMixAtEqualTotal_AndKeepsOmittedKindsUnobserved()
    {
        var mixA = VesselParser.Parse("T 1\nM #2\nC 4 2,0\n").Machines;
        var mixB = VesselParser.Parse("T 1\nM #2\nC 4 0,2\n").Machines;

        var proj = new VesselProjection([
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: null),
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 0),
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 1)
        ]);

        var traceA = VesselProject.Record(mixA, proj, 1);
        var traceB = VesselProject.Record(mixB, proj, 1);
        var diff = VesselDiff.Between(traceA, 1, traceB, 1);

        Assert.Equal(VesselDiffDisposition.Unchanged, diff.Lanes[0].Disposition);
        Assert.Equal(VesselDiffDisposition.Changed, diff.Lanes[1].Disposition);
        Assert.Equal(VesselDiffDisposition.Changed, diff.Lanes[2].Disposition);

        var oobProj = new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0), Kind: 3)]);
        var oobA = VesselProject.Record(mixA, oobProj, 1);
        var oobB = VesselProject.Record(mixB, oobProj, 1);
        Assert.Equal(VesselTraceRefusalKind.AbsentRole, oobA.RefusalKind);
        Assert.Equal(VesselDiffDisposition.Unobserved, VesselDiff.Between(oobA, 1, oobB, 1).Lanes[0].Disposition);
    }
}
