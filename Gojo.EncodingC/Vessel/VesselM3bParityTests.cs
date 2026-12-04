using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite I (Core V4): Forced-general Bag parity gate (210 primitives_library blocks + 200 seeded K=1..4 Bag worlds),
/// 100 randomized mixed Bag/Fifo/Lifo bridge-invariant stress worlds + live cell-append owner-keying,
/// and Rule A identity collapse differential proof.</summary>
public sealed class VesselM3bParityTests
{
    private static string VesselDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Gojo.EncodingC", "Vessel");
            if (File.Exists(Path.Combine(candidate, "primitives_library.md")))
                return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel/primitives_library.md.");
    }

    private static void AssertBitIdenticalForcedGeneral(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        string label = "")
    {
        var allEdits = edits ?? [];
        var normal = VesselPressureRead.Record(machines, ticks, allEdits, forceGeneral: false);
        var forced = VesselPressureRead.Record(machines, ticks, allEdits, forceGeneral: true);

        Assert.Equal(normal.Horizon, forced.Horizon);
        Assert.Equal(normal.WorldRevision, forced.WorldRevision);
        Assert.Equal(normal.Refusal, forced.Refusal);
        Assert.Equal(normal.RefusedEditIndex, forced.RefusedEditIndex);
        Assert.Equal(normal.RefusedTick, forced.RefusedTick);
        Assert.Equal(normal.WorldRefusalCount, forced.WorldRefusalCount);
        Assert.Equal(normal.OpenSlotSkipCount, forced.OpenSlotSkipCount);
        Assert.True(normal.Events.SequenceEqual(forced.Events), $"[{label}] Core events diverged.");
        Assert.True(normal.Transfers.SequenceEqual(forced.Transfers), $"[{label}] Core transfers diverged.");
        Assert.True(normal.TypedTransfers.SequenceEqual(forced.TypedTransfers), $"[{label}] Typed transfers diverged.");
        Assert.Equal(normal.Snapshots.Count, forced.Snapshots.Count);

        for (var tick = 0; tick < normal.Snapshots.Count; tick++)
        {
            var os = normal.Snapshots[tick];
            var fs = forced.Snapshots[tick];
            for (var mi = 0; mi < os.States.Count; mi++)
            {
                var ctx = $"[{label} t={tick} M{mi}]";
                Assert.Equal(os.Jumps[mi], fs.Jumps[mi]);
                Assert.True(os.States[mi].N.SequenceEqual(fs.States[mi].N), $"{ctx} N");
                Assert.True(os.States[mi].F.SequenceEqual(fs.States[mi].F), $"{ctx} F");
                Assert.True(os.States[mi].T.SequenceEqual(fs.States[mi].T), $"{ctx} T");
                Assert.True(os.States[mi].B.SequenceEqual(fs.States[mi].B), $"{ctx} B");
                Assert.True(os.States[mi].D.SequenceEqual(fs.States[mi].D), $"{ctx} D");
                Assert.True(os.States[mi].L.SequenceEqual(fs.States[mi].L), $"{ctx} L");
                Assert.True(os.States[mi].K.SequenceEqual(fs.States[mi].K), $"{ctx} K");
                Assert.True(os.States[mi].GWord.SequenceEqual(fs.States[mi].GWord), $"{ctx} GWord");
                if (os.States[mi].Vec is { } ov && fs.States[mi].Vec is { } fv)
                {
                    for (var ci = 0; ci < ov.Length; ci++)
                        Assert.True(ov[ci].SequenceEqual(fv[ci]), $"{ctx} Vec[{ci}]");
                }
            }
        }
    }

    [Fact]
    public void I1a_All210PrimitivesLibraryBlocks_MatchCoreUnderForcedGeneral()
    {
        var blocks = VesselParser.ExtractBlocks(File.ReadAllText(Path.Combine(VesselDir(), "primitives_library.md")));
        Assert.Equal(210, blocks.Count);
        foreach (var blk in blocks)
        {
            var prog = VesselParser.Parse(blk.Body);
            AssertBitIdenticalForcedGeneral(prog.Machines, prog.Ticks, [], blk.Name);
        }
    }

    [Fact]
    public void I1b_TwoHundredSeededK1To4BagWorlds_MatchUnderForcedGeneral()
    {
        var rng = new Random(20261206);
        for (var seed = 0; seed < 200; seed++)
        {
            var kCount = rng.Next(1, 5);
            var mCount = rng.Next(1, 3);
            var machines = new List<VesselMachine>(mCount);
            for (var mi = 0; mi < mCount; mi++)
            {
                var m = new VesselMachine(rng.Next(2) == 0 ? 1 : 0) { KindCount = kCount };
                var ownCells = rng.Next(2, 5);
                for (var ci = 0; ci < ownCells; ci++)
                {
                    var cap = rng.Next(1, 7);
                    var total = rng.Next(0, cap + 1);
                    var vec = new int[kCount];
                    for (var u = 0; u < total; u++) vec[rng.Next(0, kCount)]++;
                    m.Cap.Add(cap);
                    m.InitialN.Add(total);
                    if (kCount >= 2)
                        m.InitialVec[ci] = vec;
                }
                m.Port.Add(new VesselRef(VesselRefKind.Cell, 0));
                m.Marks.Add(new VesselMark(VesselMarkKind.Read, atom: "n0", markInt: rng.Next(0, 4)));
                m.Port.Add(new VesselRef(VesselRefKind.Landmark, 0));

                if (mi > 0 && rng.Next(2) == 0)
                {
                    var pCell = m.Cap.Count;
                    m.Proxy[pCell] = new VesselEndpoint(0, 0);
                    m.Cap.Add(0);
                    m.InitialN.Add(0);
                    var map = Enumerable.Range(0, kCount).ToArray();
                    if (kCount >= 2 && rng.Next(2) == 0) (map[0], map[1]) = (map[1], map[0]);
                    if (kCount >= 2)
                        m.ProxyKindMaps[pCell] = map;
                }

                var pCount = rng.Next(1, 5);
                for (var pk = 0; pk < pCount; pk++)
                {
                    var a = rng.Next(0, m.Cap.Count);
                    var b = rng.Next(0, m.Cap.Count);
                    if (a == b) b = (a + 1) % m.Cap.Count;
                    var mask = rng.Next(1, 1 << kCount);
                    m.Pipes.Add(new VesselPipe(a, b, rng.Next(1, 4), cost: 1, use: null, neg: false, gates: [], spare: false, recruit: null,
                        kindMask: kCount >= 2 ? mask : null));
                }
                machines.Add(m);
            }

            var ticks = rng.Next(2, 6);
            var edits = rng.Next(2) == 0
                ? new List<VesselTimedEdit> { new(0, 1, "cell 3 0") }
                : [];
            AssertBitIdenticalForcedGeneral(machines, ticks, edits, $"BagSeed_{seed}");
        }
    }

    [Fact]
    public void I2_MixedOrderedStressWorldsAndLiveCellAppend_PreserveBridgeInvariantsAndOwnerKeyedQueues()
    {
        var rng = new Random(20261207);
        for (var seed = 0; seed < 100; seed++)
        {
            var kCount = rng.Next(1, 4);
            var nextId = 1;
            var m = new VesselMachine(1) { KindCount = kCount };
            var cells = rng.Next(3, 6);

            for (var ci = 0; ci < cells; ci++)
            {
                var cap = rng.Next(2, 6);
                var disc = (VesselCellDiscipline)rng.Next(0, 3);
                var total = rng.Next(0, cap + 1);
                var vec = new int[kCount];
                var parcels = new List<VesselParcel>();
                for (var u = 0; u < total; u++)
                {
                    var k = rng.Next(0, kCount);
                    vec[k]++;
                    if (disc != VesselCellDiscipline.Bag)
                        parcels.Add(new VesselParcel(rng.Next(4) == 0 ? 0 : nextId++, k));
                }
                m.Cap.Add(cap);
                m.InitialN.Add(total);
                if (kCount >= 2) m.InitialVec[ci] = vec;
                if (disc != VesselCellDiscipline.Bag)
                {
                    m.CellDisciplines[ci] = disc;
                    m.InitialParcels[ci] = parcels;
                }
            }

            var pCount = rng.Next(2, 6);
            for (var pk = 0; pk < pCount; pk++)
            {
                var a = rng.Next(0, cells);
                var b = rng.Next(0, cells);
                if (a == b) b = (a + 1) % cells;
                m.Pipes.Add(new VesselPipe(a, b, rng.Next(1, 3), cost: 1, use: null, neg: false, gates: [], spare: false, recruit: null,
                    kindMask: kCount >= 2 ? rng.Next(1, 1 << kCount) : null));
            }

            var tr = VesselPressureRead.Record([m], ticks: 6);
            Assert.Equal(VesselTraceRefusalKind.None, tr.Refusal);
            Assert.Empty(tr.StructuralRefusals);
        }

        // Live "cell 3 0" on M0 shifts M1's gid indices, yet M1's Fifo parcel queue stays intact!
        var m0 = VesselParser.Parse("T 3\nM\nC 3 1\n").Machines[0];
        var m1 = VesselParser.Parse("T 3\nM\nC 4 F [10,20]\nC 4 F []\nP 0-1 1\n").Machines[0];
        var trLive = VesselPressureRead.Record([m0, m1], 3, [new VesselTimedEdit(0, 1, "cell 3 0")]);
        Assert.Equal(VesselTraceRefusalKind.None, trLive.Refusal);
        Assert.Equal([10, 20], trLive.Snapshots[2].States[1].Parcels![1].Select(p => p.Id).ToArray());
    }

    [Fact]
    public void I3_RuleAIdentityCollapse_BagOnlyCollapsesAndSingleOrderedCellFlipsOnlyItsComponent()
    {
        var mBag = VesselParser.Parse("T 3\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n").Machines[0];
        var mFifo = VesselParser.Parse("T 3\nM #2\nC 4 F [1#0,2#1]\nC 4 F []\nP 0-1 1\n").Machines[0];

        var comps = VesselCollapse.Analyze([mBag, mFifo]);
        Assert.Equal(2, comps.Count);
        Assert.True(comps[0].CanCollapseToTyped);
        Assert.False(comps[1].CanCollapseToTyped);

        var trBag = VesselPressureRead.Record([mBag], 3, forceGeneral: true);
        var trNormal = VesselPressureRead.Record([mBag], 3, forceGeneral: false);
        Assert.True(trNormal.TypedTransfers.SequenceEqual(trBag.TypedTransfers));

        var rng = new Random(2026303);
        for (var seed = 0; seed < 100; seed++)
        {
            var kCount = 1 + (seed % 3);
            var c0 = 2 + rng.Next(4);
            var c1 = 2 + rng.Next(4);
            var v0 = Enumerable.Range(0, kCount).Select(_ => rng.Next(2)).ToArray();
            while (v0.Sum() > c0) v0[rng.Next(kCount)]--;
            var header = kCount == 1 ? "M" : $"M #{kCount}";
            var v0Str = kCount == 1 ? v0[0].ToString() : string.Join(",", v0);
            var v1Str = kCount == 1 ? "0" : string.Join(",", new int[kCount]);
            var src = $"T 3\n{header}\nC {c0} {v0Str}\nC {c1} {v1Str}\nP 0-1 1\n";
            var bagM = VesselParser.Parse(src).Machines[0];
            var cs = VesselCollapse.Analyze([bagM, mFifo]);
            Assert.True(cs[0].CanCollapseToTyped);
            Assert.False(cs[1].CanCollapseToTyped);
            var fg = VesselPressureRead.Record([bagM], 3, forceGeneral: true);
            var baseT = VesselPressureRead.Record([bagM], 3, forceGeneral: false);
            Assert.True(baseT.TypedTransfers.SequenceEqual(fg.TypedTransfers));
        }
    }
}
