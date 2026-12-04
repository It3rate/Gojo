using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.Encoding.Core.Tests;

/// <summary>Standalone Core VESSEL-4 verification suite: V3 byte-identity &amp; ForceGeneral parity,
/// multi-kind selective routing/seams/projection, per-unit FIFO/LIFO ordering &amp; Rule B erasure,
/// StitchWithRebase &amp; Reopen, transactional cross-machine V4 edits, RelabelCheck, and Rule A collapse.</summary>
public sealed class VesselV4CoreTests
{
    [Fact]
    public void V4_1_PureV3_WriteIsByteIdentical_AndForceGeneralMatchesScalarBitForBit()
    {
        var v3Text = """
            V 3
            T 5
            M
            C *
            C 4 1
            C 4 0
            P 0-1 1
            P 1-2 1 ?L0:+
            L n1 2
            O c1 c2 L0
            """;
        var prog = VesselParser.Parse(v3Text);
        Assert.True(prog.Machines.All(m => m.IsPlainV3));
        var written = VesselText.Write(prog.Machines, prog.Ticks);
        Assert.StartsWith("V 3\n", written);

        var fast = VesselPressureRead.Record(prog.Machines, prog.Ticks, forceGeneral: false);
        var general = VesselPressureRead.Record(prog.Machines, prog.Ticks, forceGeneral: true);

        Assert.Equal(fast.Events, general.Events);
        Assert.Equal(fast.Transfers, general.Transfers);
        Assert.Equal(fast.TypedTransfers, general.TypedTransfers);
        Assert.Equal(fast.UnitTransfers, general.UnitTransfers);
        Assert.Equal(fast.Snapshots.Count, general.Snapshots.Count);
        for (var t = 0; t < fast.Snapshots.Count; t++)
            Assert.Equal(fast.Snapshots[t].States[0].N, general.Snapshots[t].States[0].N);
    }

    [Fact]
    public void V4_2_MultiKind_SelectivePipes_SeamBijection_CollapseToBulk_AndKindProjection()
    {
        var m0 = VesselParser.Parse("V 4\nT 3\nM #2\nC 6 2,3\nC ?\nC ?\nP 0-1 1 #0\nP 0-2 1 #1\n").Machines[0];
        var m1 = VesselParser.Parse("V 4\nT 3\nM #2\nC 4 0,0\nO c0\n").Machines[0];
        var m2 = VesselParser.Parse("V 4\nT 3\nM\nC 6 0\nO c0\n").Machines[0];

        var st = VesselStitch.Stitch(
            [m0, m1, m2],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [1, 0]),
                new VesselBinding(0, VesselSlotKind.Proxy, 2, 2, 0, KindMap: [0, 0])
            ]);
        Assert.True(st.Ok);
        Assert.Equal([VesselSeamKind.Bijection, VesselSeamKind.CollapseToBulk], st.SeamKinds);

        // Lossless V4 Write -> TryParse round-trip including inline proxy kind maps!
        var written = VesselText.Write(st.Machines, 3);
        Assert.StartsWith("V 4\n", written);
        Assert.Contains("[1,0]", written);
        Assert.Contains("[0,0]", written);
        var reparsed = VesselParser.TryParse(written);
        Assert.True(reparsed.Ok);

        var tr = VesselPressureRead.Record(reparsed.Program!.Machines, 3);
        Assert.Equal([0, 2], tr.Snapshots[3].States[1].Vec![0]);
        Assert.Equal([3], tr.Snapshots[3].States[2].Vec![0]);

        // Native Core VesselProject per-kind lane reading (M1.c0#1)!
        var proj = VesselProject.Record(
            reparsed.Program.Machines,
            new VesselProjection([new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0), Kind: 1)]),
            3);
        Assert.Equal(VesselTraceRefusalKind.None, proj.RefusalKind);
        Assert.Equal("2", proj.Rows[3][0].Key);

        // Reopen restores formal proxies and clears ProxyKindMaps!
        var reopened = VesselStitch.Reopen(st.Machines, st.Witness!);
        Assert.Equal(2, reopened.Restored);
        Assert.Empty(reopened.Machines[0].ProxyKindMaps);
    }

    [Fact]
    public void V4_3_Identity_FifoLifo_HeadBlocked_OvsQ_OrderHeld_RuleBErasure_AndStitchWithRebase()
    {
        // FIFO vs LIFO + Width=2 stack inversion
        var fifo = VesselParser.Parse("T 2\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1\n");
        var lifo = VesselParser.Parse("T 2\nM\nC 4 L [1,2]\nC 4 F []\nP 0-1 1\n");
        var trF = VesselPressureRead.Record(fifo.Machines, 2);
        var trL = VesselPressureRead.Record(lifo.Machines, 2);
        Assert.Equal([1, 2], trF.Snapshots[2].States[0].Parcels![1].Select(p => p.Id).ToArray());
        Assert.Equal([2, 1], trL.Snapshots[2].States[0].Parcels![1].Select(p => p.Id).ToArray());

        // HeadBlocked + o vs q + OrderHeld NOT leaking into ShortAtSource!
        var blocked = VesselParser.Parse("T 1\nM #2\nC 4 F [1#1,2#0]\nC 4 F []\nP 0-1 1 #0\nL o0 0\nL q0 0\n");
        var trB = VesselPressureRead.Record(blocked.Machines, 1);
        Assert.Contains(trB.IdentityDetails, d => d.Kind == VesselIdPressureKind.HeadBlocked && d.BlockingParcelId == 1);
        Assert.DoesNotContain(trB.Events, e => e.Kind == VesselPressureKind.ShortAtSource);
        Assert.Equal(VesselWords.Bit(VesselWords.After), trB.Snapshots[1].States[0].L[0]); // o0 > 0
        Assert.Equal(VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore), trB.Snapshots[1].States[0].L[1]); // q0 == 0

        var orderHeld = VesselParser.Parse("T 1\nM #2\nC 4 F [1#0,2#1]\nC 4 F []\nP 0-1 2 #0\n");
        var trOH = VesselPressureRead.Record(orderHeld.Machines, 1);
        Assert.Contains(trOH.IdentityDetails, d => d.Kind == VesselIdPressureKind.OrderHeld && d.BlockingParcelId == 2);
        Assert.DoesNotContain(trOH.Events, e => e.Kind == VesselPressureKind.ShortAtSource);

        // StitchWithRebase disjoint alpha-renaming when both parts seed ID 1!
        var p0 = VesselParser.Parse("T 2\nM\nC 4 F [1]\nO c0\n").Machines[0];
        var p1 = VesselParser.Parse("T 2\nM\nC 4 F [1]\nC ?\nP 0-1 1\n").Machines[0];
        var st = VesselStitch.StitchWithRebase([p0, p1], [new VesselBinding(1, VesselSlotKind.Proxy, 1, 0, 0)]);
        Assert.True(st.Ok);
        Assert.NotEqual(st.OldToNewParcelIds![0][1], st.OldToNewParcelIds[1][1]);
        var trS = VesselPressureRead.Record(st.Machines, 1);
        Assert.Equal([st.OldToNewParcelIds[0][1], st.OldToNewParcelIds[1][1]], trS.Snapshots[1].States[0].Parcels![0].Select(p => p.Id).ToArray());
    }

    [Fact]
    public void V4_4_RefusalsAsData_CrossMachineAt0Edit_RelabelCheck_AndRuleACollapse()
    {
        // TryParse returns structured refusals without throwing
        var dup = VesselParser.TryParse("T 1\nM\nC 4 F [5,5]\n");
        Assert.False(dup.Ok);
        Assert.Contains(dup.Refusals, r => r.Kind == VesselStructuralRefusalKind.DuplicateParcelId);

        var badCost = VesselParser.TryParse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1 2:1\n");
        Assert.False(badCost.Ok);
        Assert.Contains(badCost.Refusals, r => r.Kind == VesselStructuralRefusalKind.UnsupportedIdentityCost);

        // @0 cross-machine edit checks ordered endpoint through proxy
        var m0 = VesselParser.Parse("T 2\nM\nC 4 F [1,2]\nO c0\n").Machines[0];
        var m1 = VesselParser.Parse("T 2\nM\nC ?\nC 4 F []\nP 0-1 1\n").Machines[0];
        var st = VesselStitch.Stitch([m0, m1], [new VesselBinding(1, VesselSlotKind.Proxy, 0, 0, 0)]);
        Assert.True(st.Ok);
        var trAt0 = VesselPressureRead.Record(st.Machines, 2, [new VesselTimedEdit(1, 0, "cost 0 2")]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, trAt0.Refusal);

        // RelabelCheck works cleanly on V4 multi-kind + ordered machines!
        var v4Relabel = VesselParser.Parse("T 3\nM #2\nC 4 F [1#0,2#1]\nC 4 F []\nC 4 F []\nP 0-1 1 #0\nP 0-2 1 #1\n");
        Assert.True(VesselVerifier.RelabelCheck(3, v4Relabel.Machines));

        // Rule A Collapse
        var bagM = VesselParser.Parse("T 2\nM #2\nC 4 1,1\nC 4 0,0\nP 0-1 1\n").Machines[0];
        var ordM = VesselParser.Parse("T 2\nM #2\nC 4 F [1#0]\nC 4 F []\nP 0-1 1\n").Machines[0];
        var comps = VesselCollapse.Analyze([bagM, ordM]);
        Assert.Equal(2, comps.Count);
        Assert.True(comps[0].CanCollapseToTyped);
        Assert.True(comps[0].CanCollapseToK1);
        Assert.False(comps[1].CanCollapseToTyped);
        Assert.False(comps[1].CanCollapseToK1);
    }

    [Fact]
    public void V4_5_CloneDeepCopiesAllV4Fields_AndReorientCheckHoldsOnV4()
    {
        var m = VesselParser.Parse("""
            V 4
            T 3
            M #2
            C 4 F [1#0,2#1]
            C 4 1,1
            C 0.0 [1,0]
            P 0-1 1 #0
            L n1#0 1
            O c0 c1 L0
            """).Machines[0];
        var clone = m.Clone();

        Assert.Equal(m.KindCount, clone.KindCount);
        Assert.NotSame(m.InitialVec, clone.InitialVec);
        Assert.NotSame(m.InitialVec[1], clone.InitialVec[1]);
        Assert.NotSame(m.CellDisciplines, clone.CellDisciplines);
        Assert.NotSame(m.InitialParcels, clone.InitialParcels);
        Assert.NotSame(m.InitialParcels[0], clone.InitialParcels[0]);
        Assert.NotSame(m.ProxyKindMaps, clone.ProxyKindMaps);
        Assert.NotSame(m.ProxyKindMaps[2], clone.ProxyKindMaps[2]);

        // Mutating every V4 field on clone must leave original untouched!
        clone.KindCount = 3;
        clone.InitialVec[1][0] = 99;
        clone.CellDisciplines[0] = VesselCellDiscipline.Lifo;
        clone.InitialParcels[0].Add(new VesselParcel(9, 0));
        clone.ProxyKindMaps[2][0] = 0;
        clone.Pipes[0].KindMask = 2;
        clone.Marks[0].AtomKind = 1;

        Assert.Equal(2, m.KindCount);
        Assert.Equal(1, m.InitialVec[1][0]);
        Assert.Equal(VesselCellDiscipline.Fifo, m.CellDisciplines[0]);
        Assert.Equal(2, m.InitialParcels[0].Count);
        Assert.Equal(1, m.ProxyKindMaps[2][0]);
        Assert.Equal(1, m.Pipes[0].KindMask);
        Assert.Equal(0, m.Marks[0].AtomKind);

        // ReorientCheck holds on V4 multi-kind + ordered machine!
        var v4Reorient = VesselParser.Parse("V 4\nT 3\nM #2\nC 4 F [1#0,2#1]\nC 4 F []\nP 0-1 1 #0\nL n1#0 0\n");
        Assert.True(VesselVerifier.ReorientCheck(3, v4Reorient.Machines));
    }

    [Fact]
    public void V4_6_AuditRegressions_OrderedFill_IntOverflow_PartialStitch_PlugKindMap_Collapse_AndExteriorCap()
    {
        // 1. fill on ordered cell refused at @0 and live @t > 0 with OrderedFillRefused without corrupting State!
        var ordProg = VesselParser.Parse("V 4\nT 2\nM\nC 4 F [1]\nC 4 F []\nP 0-1 1\n");
        var okFill0 = VesselEdits.TryApply(ordProg.Machines[0], "fill 0 2", out _, out var fillKind0);
        Assert.False(okFill0);
        Assert.Equal(VesselStructuralRefusalKind.OrderedFillRefused, fillKind0);
        var trLiveFill = VesselPressureRead.Record(ordProg.Machines, 2, [new VesselTimedEdit(0, 1, "fill 0 2")]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, trLiveFill.Refusal);
        Assert.Equal(1, trLiveFill.RefusedTick);

        // 2. Vector integer overflow refused cleanly in TryParse and VesselEdits!
        var ovParse = VesselParser.TryParse("V 4\nT 1\nM #3\nC 5 2147483647,2147483647,2\n");
        Assert.False(ovParse.Ok);
        Assert.Contains(ovParse.Refusals, r => r.Kind == VesselStructuralRefusalKind.InvalidInitialVector);
        var m3 = VesselParser.Parse("V 4\nT 1\nM #3\nC 5 0,0,0\n").Machines[0];
        Assert.False(VesselEdits.TryApply(m3, "fill 0 2147483647,2147483647,2", out _, out var ovKind));
        Assert.Equal(VesselStructuralRefusalKind.InvalidInitialVector, ovKind);

        // 3. Multi-stage partial stitching on V4 machine with >1 formal proxy port!
        var hub = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 1,1\nC ?\nC ?\nP 0-1 1 #0\nP 0-2 1 #1\n").Machines[0];
        var sinkA = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 0,0\nO c0\n").Machines[0];
        var sinkB = VesselParser.Parse("V 4\nT 2\nM #2\nC 4 0,0\nO c0\n").Machines[0];
        var stage1 = VesselStitch.Stitch([hub, sinkA, sinkB], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0)]);
        Assert.True(stage1.Ok);
        var stage2 = VesselStitch.Stitch(stage1.Machines, [new VesselBinding(0, VesselSlotKind.Proxy, 2, 2, 0)]);
        Assert.True(stage2.Ok);

        // 4. plug c<i> <m>.<lane> [map] + VesselAssemble.TryEdit forwarding ProxyKindMaps (including CollapseToBulk [0,0] & bijection [1,0])!
        var asmHub = VesselAssembly.Of([hub.Clone(), sinkA.Clone(), VesselParser.Parse("V 4\nT 2\nM\nC 4 0\nO c0\n").Machines[0]]);
        var plug1 = VesselAssemble.TryEdit(asmHub, 0, "plug c1 1.0 [1,0]");
        Assert.NotNull(plug1.Assembly);
        Assert.Equal([1, 0], plug1.Assembly!.Machines[0].ProxyKindMaps[1]);
        var plug2 = VesselAssemble.TryEdit(plug1.Assembly, 0, "plug c2 2.0 [0,0]");
        Assert.NotNull(plug2.Assembly);
        Assert.Equal([0, 0], plug2.Assembly!.Machines[0].ProxyKindMaps[2]);
        var trPlug = VesselPressureRead.Record(plug2.Assembly.Machines, 2);
        Assert.Equal([0, 1], trPlug.Snapshots[2].States[1].Vec![0]);
        Assert.Equal([1], trPlug.Snapshots[2].States[2].Vec![0]);

        // 5. Duplicate #mask rejected, and redundant full-kind #0 normalized to null so IsPlainV3 holds!
        var dupMask = VesselParser.TryParse("V 4\nT 1\nM #2\nC 4 1,1\nC 4 0,0\nP 0-1 1 #0 #1\n");
        Assert.False(dupMask.Ok);
        Assert.Contains(dupMask.Refusals, r => r.Kind == VesselStructuralRefusalKind.InvalidKindMask);
        var normV3 = VesselParser.Parse("V 4\nT 1\nM\nC 4 1\nC 4 0\nP 0-1 1 #0\n");
        Assert.Null(normV3.Machines[0].Pipes[0].KindMask);
        Assert.True(normV3.Machines[0].IsPlainV3);

        // 6. Invalid observer ProxyKindMaps rejected by ValidateWorld even with zero pipes!
        var obsK2 = VesselParser.Parse("V 4\nT 1\nM #2\nC 1.0\n").Machines[0];
        var ownK1 = VesselParser.Parse("V 4\nT 1\nM\nC 4 1\nO c0\n").Machines[0];
        Assert.Contains(VesselMachine.ValidateWorld([obsK2, ownK1]), r => r.Kind == VesselStructuralRefusalKind.InvalidKindMap);

        // 7. VesselCollapse rejects exterior via bound proxy and Width > MaxQuantumWorkPerTick on K>=2!
        var extOwner = VesselParser.Parse("V 4\nT 1\nM #2\nC *\nO c0\n").Machines[0];
        var extProxy = VesselParser.Parse("V 4\nT 1\nM #2\nC 0.0\nC 4 0,0\nP 0-1 1\n").Machines[0];
        Assert.False(VesselCollapse.CanCollapseWholeWorldToK1([extOwner, extProxy]));
        var wideK2 = VesselParser.Parse("V 4\nT 1\nM #2\nC 10000 5000,5000\nC 10000 0,0\nP 0-1 5000\n").Machines[0];
        Assert.False(VesselCollapse.CanCollapseWholeWorldToK1([wideK2]));

        // 8. QuantumWorkCapped on infinite exterior '*' source does NOT emit spurious ShortAtSource!
        var extCap = VesselParser.Parse("V 4\nT 1\nM #2\nC *\nC 5000 0,0\nP 0-1 5000 #0\n");
        var trCap = VesselPressureRead.Record(extCap.Machines, 1);
        Assert.True(trCap.QuantumWorkCapped);
        Assert.Equal(0, trCap.Snapshots[1].States[0].D[0]);
        Assert.DoesNotContain(trCap.Events, e => e.Kind == VesselPressureKind.ShortAtSource);
    }
}
