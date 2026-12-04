using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Identity;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite J (M3b-1): FIFO vs. LIFO mechanics, selective HeadBlocked + o/q distinction,
/// zero-overtaking under rejected offers (plus 200-seed random prefix-removal property test),
/// multi-pipe same-tick _irot arrival order, Rule B irreversible erasure, and refusals-as-data.</summary>
public sealed class VesselM3bKernelTests
{
    // J1: Same-kind [1,2] FIFO preserves [1,2], LIFO reverses [2,1];
    // Width=2 Fifo->Fifo preserves [1,2], whereas Width=2 Lifo->Lifo inverts [1,2] -> [2,1] (physical stack inversion).
    [Fact]
    public void J1_FifoPreservesOrder_LifoReversesOrder_AndWidth2StackInversionHolds()
    {
        var fifo1 = VesselIdText.Parse("T 2\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1\n");
        Assert.True(fifo1.Ok);
        var trFifo1 = VesselIdPressure.Record(fifo1.Machines, 2);
        Assert.Equal([1, 2], trFifo1.IdSnapshots[2].States[0].Parcels[1].Select(p => p.Id).ToArray());

        var lifo1 = VesselIdText.Parse("T 2\nM\nC 4 L [1,2]\nC 4 F []\nP 0-1 1\n");
        Assert.True(lifo1.Ok);
        var trLifo1 = VesselIdPressure.Record(lifo1.Machines, 2);
        // Bottom=1, Top=2 -> pops 2 at t1, 1 at t2 => arrives in Fifo c1 as [2, 1]!
        Assert.Equal([2, 1], trLifo1.IdSnapshots[2].States[0].Parcels[1].Select(p => p.Id).ToArray());

        // Width=2 Fifo->Fifo moves [1,2] in 1 tick preserving [1,2]
        var fifoW2 = VesselIdText.Parse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 2\n");
        var trFW2 = VesselIdPressure.Record(fifoW2.Machines, 1);
        Assert.Equal([1, 2], trFW2.IdSnapshots[1].States[0].Parcels[1].Select(p => p.Id).ToArray());

        // Width=2 Lifo->Lifo pops top 2 then 1, pushing 2 (bottom) then 1 (top) => [bottom: 2, top: 1]!
        var lifoW2 = VesselIdText.Parse("T 1\nM\nC 4 L [1,2]\nC 4 L []\nP 0-1 2\n");
        var trLW2 = VesselIdPressure.Record(lifoW2.Machines, 1);
        Assert.Equal([2, 1], trLW2.IdSnapshots[1].States[0].Parcels[1].Select(p => p.Id).ToArray());
    }

    // J2: Selective HeadBlocked (strictly in IdentityDetails, NOT Core ShortAtSource!),
    // sibling admitting pipe clears head blocker, AND o<c> vs q<c> distinction!
    [Fact]
    public void J2_SelectiveHeadBlocked_DoesNotPolluteShortAtSource_AndDistinguishesOvsQ()
    {
        // Fifo c0 holds [front: 1#1, back: 2#0]. Only a #0 pipe leaves c0 -> HeadBlocked!
        // L0 = o0 0 (structural exits with room = 1 => After), L1 = q0 0 (payable exits = 0 because head is #1 => At!)
        var blocked = VesselIdText.Parse("""
            T 1
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            P 0-1 1 #0
            L o0 0
            L q0 0
            """);
        Assert.True(blocked.Ok);
        var trBlk = VesselIdPressure.Record(blocked.Machines, 1);
        Assert.Empty(trBlk.UnitTransfers);
        Assert.Contains(trBlk.IdentityDetails, d => d.Kind == VesselIdPressureKind.HeadBlocked && d.BlockingParcelId == 1 && d.BlockingKind == 1);
        // Claude T3: Core ShortAtSource MUST NOT be emitted on HeadBlocked!
        Assert.DoesNotContain(trBlk.TypedTrace.CoreTrace.Events, e => e.Kind == VesselPressureKind.ShortAtSource);
        // Codex Vote 1: o0 = 1 (After), q0 = 0 (At)!
        Assert.Equal(VesselWords.Bit(VesselWords.After), trBlk.IdSnapshots[0].States[0].Typed.Scalar.L[0]);
        Assert.Equal(VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter), trBlk.IdSnapshots[0].States[0].Typed.Scalar.L[1]);

        // Add sibling #1 pipe to c2: tick 1 clears 1#1 to c2 (while p0 still emits HeadBlocked at t=1), tick 2 delivers 2#0 to c1!
        var cleared = VesselIdText.Parse("""
            T 2
            M #2
            C 4 F [1#1,2#0]
            C 4 F []
            C 4 F []
            P 0-1 1 #0
            P 0-2 1 #1
            """);
        var trClr = VesselIdPressure.Record(cleared.Machines, 2);
        Assert.Contains(trClr.IdentityDetails, d => d.Tick == 1 && d.Pipe == 0 && d.Kind == VesselIdPressureKind.HeadBlocked);
        Assert.Equal([1], trClr.IdSnapshots[2].States[0].Parcels[2].Select(p => p.Id).ToArray());
        Assert.Equal([2], trClr.IdSnapshots[2].States[0].Parcels[1].Select(p => p.Id).ToArray());
    }

    // J3: Rejected-offer NO-OVERTAKING proof:
    // (a) Fifo [1,2] with p0 -> FULL c1 (cap 0) and p1 -> OPEN c2: at t1 p0 wins mouth & gets rejected, 2 NEVER jumps over 1;
    //     at t2 _orot rotates to p1 which pops 1 cleanly!
    // (b) Width=2 pipe into room=1 accepts [1] only and leaves [2] intact.
    // (c) 200-seed random ordered prefix-removal property check.
    [Fact]
    public void J3_RejectedOfferNoOvertaking_AndTwoHundredSeedPrefixProperty()
    {
        var trap = VesselIdText.Parse("""
            T 3
            M
            C 4 F [1,2]
            C 0 F []
            C 4 F []
            P 0-1 1
            P 0-2 1
            """);
        Assert.True(trap.Ok);
        var trTrap = VesselIdPressure.Record(trap.Machines, 3);
        // Tick 1: p0 offers 1 to full c1 -> rejected (B=1); p1 is BlockedByOrder -> 2 NEVER jumps over 1!
        Assert.DoesNotContain(trTrap.UnitTransfers, u => u.Tick == 1);
        Assert.Equal([1, 2], trTrap.IdSnapshots[1].States[0].Parcels[0].Select(p => p.Id).ToArray());
        // Tick 2: _orot rotated past p0 to p1 -> p1 pops 1 cleanly into c2!
        Assert.Equal([1], trTrap.IdSnapshots[2].States[0].Parcels[2].Select(p => p.Id).ToArray());
        Assert.Equal([2], trTrap.IdSnapshots[2].States[0].Parcels[0].Select(p => p.Id).ToArray());

        // Width=2 offering [1,2] into room=1 accepts 1 only and leaves 2
        var w2r1 = VesselIdText.Parse("T 1\nM\nC 4 F [1,2]\nC 1 F []\nP 0-1 2\n");
        var trW2 = VesselIdPressure.Record(w2r1.Machines, 1);
        Assert.Equal([1], trW2.IdSnapshots[1].States[0].Parcels[1].Select(p => p.Id).ToArray());
        Assert.Equal([2], trW2.IdSnapshots[1].States[0].Parcels[0].Select(p => p.Id).ToArray());

        // 200-seed property: on every tick, the parcels removed from every Fifo/Lifo cell form an EXACT head prefix!
        var rng = new Random(20261208);
        for (var seed = 0; seed < 200; seed++)
        {
            var tpl = new VesselMachine(1);
            var tm = new VesselTypedMachine(tpl, 2);
            var im = new VesselIdMachine(tm);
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
                tpl.Cap.Add(cap); tpl.InitialN.Add(cnt); tm.InitialVec.Add(vec);
                im.CellDisciplines.Add(disc); im.InitialParcels.Add(list);
            }
            for (var pk = 0; pk < 5; pk++)
            {
                var a = rng.Next(0, 4);
                var b = rng.Next(0, 4);
                if (a == b) b = (a + 1) % 4;
                tpl.Pipes.Add(new VesselPipe(a, b, rng.Next(1, 3), 1, null, false, [], false, null));
                tm.PipeMask.Add(rng.Next(1, 4));
            }
            var tr = VesselIdPressure.Record([im], 5);
            for (var t = 1; t <= 5; t++)
            {
                for (var ci = 0; ci < 4; ci++)
                {
                    var before = tr.IdSnapshots[t - 1].States[0].Parcels[ci];
                    var outs = tr.UnitTransfers.Where(u => u.Tick == t && u.SrcOwnerCell == ci).Select(u => u.SrcParcelId).ToList();
                    if (outs.Count == 0) continue;
                    var disc = im.CellDisciplines[ci];
                    var expectedPrefix = disc == VesselCellDiscipline.Fifo
                        ? before.Take(outs.Count).Select(p => p.Id).ToList()
                        : before.AsEnumerable().Reverse().Take(outs.Count).Select(p => p.Id).ToList();
                    Assert.Equal(expectedPrefix, outs);
                }
            }
        }
    }

    // J4: Multi-pipe same-tick _irot arrival order into Fifo/Lifo + simultaneous drain/receive without same-tick passthrough.
    [Fact]
    public void J4_MultiPipeSameTickIrotArrivalOrder_AndSimultaneousDrainWithoutPassthrough()
    {
        // c0=[1,2] (p0 w=2 -> c2), c1=[3,4] (p1 w=2 -> c2). c2 is Fifo cap 4 empty.
        // _irot starts at 0 => accepts p0:1, p1:3, p0:2, p1:4 => c2 receives [1, 3, 2, 4]!
        var merge = VesselIdText.Parse("""
            T 1
            M
            C 4 F [1,2]
            C 4 F [3,4]
            C 4 F []
            P 0-2 2
            P 1-2 2
            """);
        var trMerge = VesselIdPressure.Record(merge.Machines, 1);
        Assert.Equal([1, 3, 2, 4], trMerge.IdSnapshots[1].States[0].Parcels[2].Select(p => p.Id).ToArray());

        // Simultaneous drain + receive: c0=[1] -> c1=[2] (cap 2) -> c2=[].
        // At t=1: c1 drains 2 to c2 AND receives 1 from c0; 1 does NOT pass through to c2 until t=2!
        var sim = VesselIdText.Parse("""
            T 2
            M
            C 2 F [1]
            C 2 F [2]
            C 4 F []
            P 0-1 1
            P 1-2 1
            """);
        var trSim = VesselIdPressure.Record(sim.Machines, 2);
        Assert.Equal([1], trSim.IdSnapshots[1].States[0].Parcels[1].Select(p => p.Id).ToArray());
        Assert.Equal([2], trSim.IdSnapshots[1].States[0].Parcels[2].Select(p => p.Id).ToArray());
        Assert.Equal([2, 1], trSim.IdSnapshots[2].States[0].Parcels[2].Select(p => p.Id).ToArray());
    }

    // J5: Rule B irreversible Bag & CollapseToBulk erasure (Id -> 0, IdentityErased), exterior '*' anonymous Id=0 head-blocking,
    // DuplicateParcelId / UnsupportedIdentityCost / ordered fill / live reverse rollback, and CallerUntouched!
    [Fact]
    public void J5_RuleBIrreversibleErasure_ExteriorAnonymousTokens_AndRefusalsAsData()
    {
        // Ordered [1] -> Bag c1 -> Ordered c2: Id 1 is erased to 0 upon entering Bag c1 and NEVER reclaimed!
        var bagErase = VesselIdText.Parse("""
            T 2
            M
            C 2 F [1]
            C 2 0
            C 2 F []
            P 0-1 1
            P 1-2 1
            """);
        var beforeText = VesselIdText.Write(bagErase.Machines, 2);
        var trErase = VesselIdPressure.Record(bagErase.Machines, 2);
        Assert.Contains(trErase.IdentityDetails, d => d.Tick == 1 && d.Kind == VesselIdPressureKind.IdentityErased && d.BlockingParcelId == 1);
        Assert.Equal([0], trErase.IdSnapshots[2].States[0].Parcels[2].Select(p => p.Id).ToArray()); // anonymous 0!
        Assert.Equal(beforeText, VesselIdText.Write(bagErase.Machines, 2)); // CallerUntouched!
        Assert.Null(bagErase.Machines[0].State);

        // CollapseToBulk erasure even into an ordered K=1 owner!
        var mSrc = VesselIdText.Parse("T 1\nM #2\nC 2 F [7#0]\nC ?\nP 0-1 1 #0\n").Machines[0];
        var mBulkOrd = VesselIdText.Parse("T 1\nM\nC 2 F []\nO c0\n").Machines[0];
        var stCol = VesselIdStitch.Stitch([mSrc, mBulkOrd], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0, 0])]);
        Assert.True(stCol.Ok);
        var trCol = VesselIdPressure.Record(stCol.Machines, 1);
        Assert.Equal([0], trCol.IdSnapshots[1].States[1].Parcels[0].Select(p => p.Id).ToArray()); // erased!
        Assert.Contains(trCol.UnitTransfers, u => u.SrcParcelId == 7 && u.DstParcelId == 0 && u.IdErased && u.Coarsened);

        // Exterior '*' feeds anonymous 0#1 token onto top of Lifo [5#0], physically head-blocking tracked parcel 5#0!
        var extAnon = VesselIdText.Parse("""
            T 2
            M #2
            C *
            C 4 L [5#0]
            C 4 F []
            P 0-1 1 #1
            P~ 1-2 1 #0
            """);
        var trExt = VesselIdPressure.Record(extAnon.Machines, 2, [new VesselTimedEdit(0, 2, "recruit 1")]);
        Assert.Equal([new VesselParcel(5, 0), new VesselParcel(0, 1)], trExt.IdSnapshots[1].States[0].Parcels[1]);
        Assert.Contains(trExt.IdentityDetails, d => d.Tick == 2 && d.Kind == VesselIdPressureKind.HeadBlocked && d.BlockingParcelId == 0 && d.BlockingKind == 1);

        // Refusals as data: DuplicateParcelId, UnsupportedIdentityCost (even at K=1!), ordered fill, live cost edit
        var dup = VesselIdText.Parse("T 1\nM\nC 4 F [5,5]\n");
        Assert.False(dup.Ok);
        Assert.Contains(dup.Refusals, r => r.Kind == VesselIdRefusalKind.DuplicateParcelId);

        var badCost = VesselIdText.Parse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1 2:1\n");
        Assert.False(badCost.Ok);
        Assert.Contains(badCost.Refusals, r => r.Kind == VesselIdRefusalKind.UnsupportedIdentityCost);

        var ordM = VesselIdText.Parse("T 1\nM\nC 4 F [1,2]\nC 4 F []\nP 0-1 1\n").Machines[0];
        Assert.False(VesselIdEdits.TryApply(ordM, "fill 0 1", out var rFill));
        Assert.Equal(VesselIdRefusalKind.OrderedFillRefused, rFill);
        Assert.False(VesselIdEdits.TryApply(ordM, "cost 0 2", out var rCost));
        Assert.Equal(VesselIdRefusalKind.UnsupportedIdentityCost, rCost);
    }
}
