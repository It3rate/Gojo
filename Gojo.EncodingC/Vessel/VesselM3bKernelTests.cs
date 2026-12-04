using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite J (Core V4): FIFO vs. LIFO mechanics, selective HeadBlocked + o/q distinction,
/// zero-overtaking under rejected offers (plus 200-seed random prefix-removal property test),
/// multi-pipe same-tick _irot arrival order, Rule B irreversible erasure, and refusals-as-data.</summary>
public sealed class VesselM3bKernelTests
{
    [Fact]
    public void J1_FifoPreservesOrder_LifoReversesOrder_AndWidth2StackInversionHolds()
    {
        var fifo1 = VesselParser.TryParse("T 2\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1\n");
        Assert.True(fifo1.Ok);
        var trFifo1 = VesselPressureRead.Record(fifo1.Program!.Machines, 2);
        Assert.Equal([1, 2], trFifo1.Snapshots[2].States[0].Parcels![1].Select(p => p.Id).ToArray());

        var lifo1 = VesselParser.TryParse("T 2\nM\nC 4 L [1,2]\nC 4 F []\nP 0-1 1\n");
        Assert.True(lifo1.Ok);
        var trLifo1 = VesselPressureRead.Record(lifo1.Program!.Machines, 2);
        Assert.Equal([2, 1], trLifo1.Snapshots[2].States[0].Parcels![1].Select(p => p.Id).ToArray());

        var fifoW2 = VesselParser.Parse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 2\n");
        var trFW2 = VesselPressureRead.Record(fifoW2.Machines, 1);
        Assert.Equal([1, 2], trFW2.Snapshots[1].States[0].Parcels![1].Select(p => p.Id).ToArray());

        var lifoW2 = VesselParser.Parse("T 1\nM\nC 4 L [1,2]\nC 4 L []\nP 0-1 2\n");
        var trLW2 = VesselPressureRead.Record(lifoW2.Machines, 1);
        Assert.Equal([2, 1], trLW2.Snapshots[1].States[0].Parcels![1].Select(p => p.Id).ToArray());
    }

    [Fact]
    public void J2_SelectiveHeadBlocked_DoesNotPolluteShortAtSource_AndDistinguishesOvsQ()
    {
        var blocked = VesselParser.TryParse("""
            T 1
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            P 0-1 1 #0
            L o0 0
            L q0 0
            """);
        Assert.True(blocked.Ok);
        var trBlk = VesselPressureRead.Record(blocked.Program!.Machines, 1);
        Assert.Empty(trBlk.UnitTransfers);
        Assert.Contains(trBlk.IdentityDetails, d => d.Kind == VesselIdPressureKind.HeadBlocked && d.BlockingParcelId == 1 && d.BlockingKind == 1);
        Assert.DoesNotContain(trBlk.Events, e => e.Kind == VesselPressureKind.ShortAtSource);
        Assert.Equal(VesselWords.Bit(VesselWords.After), trBlk.Snapshots[0].States[0].L[0]);
        Assert.Equal(VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter), trBlk.Snapshots[0].States[0].L[1]);

        var cleared = VesselParser.Parse("""
            T 2
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            C 4 F []
            P 0-1 1 #0
            P 0-2 1 #1
            """);
        var trClr = VesselPressureRead.Record(cleared.Machines, 2);
        Assert.Contains(trClr.IdentityDetails, d => d.Tick == 1 && d.Pipe == 0 && d.Kind == VesselIdPressureKind.HeadBlocked);
        Assert.Equal([1], trClr.Snapshots[2].States[0].Parcels![2].Select(p => p.Id).ToArray());
        Assert.Equal([2], trClr.Snapshots[2].States[0].Parcels![1].Select(p => p.Id).ToArray());
    }

    [Fact]
    public void J3_RejectedOfferNoOvertaking_AndTwoHundredSeedPrefixProperty()
    {
        var trap = VesselParser.TryParse("""
            T 3
            M
            C 4 F [1,2]
            C 0 F []
            C 4 F []
            P 0-1 1
            P 0-2 1
            """);
        Assert.True(trap.Ok);
        var trTrap = VesselPressureRead.Record(trap.Program!.Machines, 3);
        Assert.DoesNotContain(trTrap.UnitTransfers, u => u.Tick == 1);
        Assert.Equal([1, 2], trTrap.Snapshots[1].States[0].Parcels![0].Select(p => p.Id).ToArray());
        Assert.Equal([1], trTrap.Snapshots[2].States[0].Parcels![2].Select(p => p.Id).ToArray());
        Assert.Equal([2], trTrap.Snapshots[2].States[0].Parcels![0].Select(p => p.Id).ToArray());

        var w2r1 = VesselParser.Parse("T 1\nM\nC 4 F [1,2]\nC 1 F []\nP 0-1 2\n");
        var trW2 = VesselPressureRead.Record(w2r1.Machines, 1);
        Assert.Equal([1], trW2.Snapshots[1].States[0].Parcels![1].Select(p => p.Id).ToArray());
        Assert.Equal([2], trW2.Snapshots[1].States[0].Parcels![0].Select(p => p.Id).ToArray());

        var rng = new Random(20261208);
        for (var seed = 0; seed < 200; seed++)
        {
            var m = new VesselMachine(1) { KindCount = 2 };
            var nextId = 1;
            for (var ci = 0; ci < 4; ci++)
            {
                var cap = rng.Next(1, 5);
                var disc = ci < 2 ? VesselCellDiscipline.Fifo : VesselCellDiscipline.Lifo;
                var cnt = rng.Next(0, cap + 1);
                var vec = new int[2];
                var list = new List<VesselParcel>();
                for (var u = 0; u < cnt; u++)
                {
                    var k = rng.Next(0, 2);
                    vec[k]++;
                    list.Add(new VesselParcel(nextId++, k));
                }
                m.Cap.Add(cap); m.InitialN.Add(cnt); m.InitialVec[ci] = vec;
                m.CellDisciplines[ci] = disc; m.InitialParcels[ci] = list;
            }
            for (var pk = 0; pk < 5; pk++)
            {
                var a = rng.Next(0, 4);
                var b = rng.Next(0, 4);
                if (a == b) b = (a + 1) % 4;
                m.Pipes.Add(new VesselPipe(a, b, rng.Next(1, 3), 1, null, false, [], false, null, kindMask: rng.Next(1, 4)));
            }
            var tr = VesselPressureRead.Record([m], 5);
            for (var t = 1; t <= 5; t++)
            {
                for (var ci = 0; ci < 4; ci++)
                {
                    var before = tr.Snapshots[t - 1].States[0].Parcels![ci];
                    var outs = tr.UnitTransfers.Where(u => u.Tick == t && u.SrcOwnerCell == ci).Select(u => u.SrcParcelId).ToList();
                    if (outs.Count == 0) continue;
                    var disc = m.GetDiscipline(ci);
                    var expectedPrefix = disc == VesselCellDiscipline.Fifo
                        ? before.Take(outs.Count).Select(p => p.Id).ToList()
                        : before.AsEnumerable().Reverse().Take(outs.Count).Select(p => p.Id).ToList();
                    Assert.Equal(expectedPrefix, outs);
                }
            }
        }
    }

    [Fact]
    public void J4_MultiPipeSameTickIrotArrivalOrder_AndSimultaneousDrainWithoutPassthrough()
    {
        var merge = VesselParser.Parse("""
            T 1
            M
            C 4 F [1,2]
            C 4 F [3,4]
            C 4 F []
            P 0-2 2
            P 1-2 2
            """);
        var trMerge = VesselPressureRead.Record(merge.Machines, 1);
        Assert.Equal([1, 3, 2, 4], trMerge.Snapshots[1].States[0].Parcels![2].Select(p => p.Id).ToArray());

        var sim = VesselParser.Parse("""
            T 2
            M
            C 2 F [1]
            C 2 F [2]
            C 4 F []
            P 0-1 1
            P 1-2 1
            """);
        var trSim = VesselPressureRead.Record(sim.Machines, 2);
        Assert.Equal([1], trSim.Snapshots[1].States[0].Parcels![1].Select(p => p.Id).ToArray());
        Assert.Equal([2], trSim.Snapshots[1].States[0].Parcels![2].Select(p => p.Id).ToArray());
        Assert.Equal([2, 1], trSim.Snapshots[2].States[0].Parcels![2].Select(p => p.Id).ToArray());
    }

    [Fact]
    public void J5_RuleBIrreversibleErasure_ExteriorAnonymousTokens_AndRefusalsAsData()
    {
        var bagErase = VesselParser.Parse("""
            T 2
            M
            C 2 F [1]
            C 2 0
            C 2 F []
            P 0-1 1
            P 1-2 1
            """);
        var beforeText = VesselText.Write(bagErase.Machines, 2);
        var trErase = VesselPressureRead.Record(bagErase.Machines, 2);
        Assert.Contains(trErase.IdentityDetails, d => d.Tick == 1 && d.Kind == VesselIdPressureKind.IdentityErased && d.BlockingParcelId == 1);
        Assert.Equal([0], trErase.Snapshots[2].States[0].Parcels![2].Select(p => p.Id).ToArray());
        Assert.Equal(beforeText, VesselText.Write(bagErase.Machines, 2));
        Assert.Null(bagErase.Machines[0].State);

        var mSrc = VesselParser.Parse("T 1\nM #2\nC 2 F [7#0]\nC ?\nP 0-1 1 #0\n").Machines[0];
        var mBulkOrd = VesselParser.Parse("T 1\nM\nC 2 F []\nO c0\n").Machines[0];
        var stCol = VesselStitch.Stitch([mSrc, mBulkOrd], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 0])]);
        Assert.NotNull(stCol.Machines);
        var trCol = VesselPressureRead.Record(stCol.Machines!, 1);
        Assert.Equal([0], trCol.Snapshots[1].States[1].Parcels![0].Select(p => p.Id).ToArray());
        Assert.Contains(trCol.UnitTransfers, u => u.SrcParcelId == 7 && u.DstParcelId == 0 && u.IdErased && u.Coarsened);

        var extAnon = VesselParser.Parse("""
            T 2
            M #2
            C *
            C 4 L [5#0]
            C 4 F []
            P 0-1 1 #1
            P~ 1-2 1 #0
            """);
        var trExt = VesselPressureRead.Record(extAnon.Machines, 2, [new VesselTimedEdit(0, 2, "recruit 1")]);
        Assert.Equal([new VesselParcel(5, 0), new VesselParcel(0, 1)], trExt.Snapshots[1].States[0].Parcels![1]);
        Assert.Contains(trExt.IdentityDetails, d => d.Tick == 2 && d.Kind == VesselIdPressureKind.HeadBlocked && d.BlockingParcelId == 0 && d.BlockingKind == 1);

        var dup = VesselParser.TryParse("T 1\nM\nC 4 F [5,5]\n");
        Assert.False(dup.Ok);
        Assert.Contains(dup.Refusals, r => r.Kind == VesselStructuralRefusalKind.DuplicateParcelId);

        var badCost = VesselParser.TryParse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1 2:1\n");
        Assert.False(badCost.Ok);
        Assert.Contains(badCost.Refusals, r => r.Kind == VesselStructuralRefusalKind.UnsupportedIdentityCost);

        var ordM = VesselParser.Parse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1\n").Machines[0];
        Assert.False(VesselEdits.TryApply(ordM, "fill 0 1", out _, out var rFill));
        Assert.Equal(VesselStructuralRefusalKind.OrderedFillRefused, rFill);
        Assert.False(VesselEdits.TryApply(ordM, "cost 0 2", out _, out var rCost));
        Assert.Equal(VesselStructuralRefusalKind.UnsupportedIdentityCost, rCost);
    }
}
