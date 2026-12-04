using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Identity;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite I (M3b-1): Forced-general M3a Bag parity gate (210 primitives_library blocks + 200 seeded K=1..4 Bag worlds),
/// 100 randomized mixed Bag/Fifo/Lifo bridge-invariant stress worlds + live cell-append owner-keying (Claude T1),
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
        IReadOnlyList<VesselTypedMachine> typedMachines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        string label = "")
    {
        var allEdits = edits ?? [];
        var oracle = VesselTypedPressure.Record(typedMachines, ticks, allEdits);

        var idMachines = typedMachines.Select(VesselIdMachine.FromTyped).ToList();
        var forced = VesselIdPressure.Record(idMachines, ticks, allEdits, forceGeneral: true);
        Assert.False(forced.DelegatedToTyped);

        var t = forced.TypedTrace;
        Assert.Equal(oracle.CoreTrace.Horizon, t.CoreTrace.Horizon);
        Assert.Equal(oracle.CoreTrace.WorldRevision, t.CoreTrace.WorldRevision);
        Assert.Equal(oracle.CoreTrace.Refusal, t.CoreTrace.Refusal);
        Assert.Equal(oracle.CoreTrace.RefusedEditIndex, t.CoreTrace.RefusedEditIndex);
        Assert.Equal(oracle.CoreTrace.RefusedTick, t.CoreTrace.RefusedTick);
        Assert.Equal(oracle.CoreTrace.WorldRefusalCount, t.CoreTrace.WorldRefusalCount);
        Assert.Equal(oracle.CoreTrace.OpenSlotSkipCount, t.CoreTrace.OpenSlotSkipCount);
        Assert.Equal(oracle.CoreRefusedCount, t.CoreRefusedCount);
        Assert.Equal(oracle.CoreUnboundCount, t.CoreUnboundCount);
        Assert.True(oracle.CoreTrace.Events.SequenceEqual(t.CoreTrace.Events), $"[{label}] Core events diverged.");
        Assert.True(oracle.CoreTrace.Transfers.SequenceEqual(t.CoreTrace.Transfers), $"[{label}] Core transfers diverged.");
        Assert.True(oracle.TypedTransfers.SequenceEqual(t.TypedTransfers), $"[{label}] Typed transfers diverged.");
        Assert.Equal(oracle.Snapshots.Count, t.Snapshots.Count);

        for (var tick = 0; tick < oracle.Snapshots.Count; tick++)
        {
            var os = oracle.Snapshots[tick];
            var fs = t.Snapshots[tick];
            for (var mi = 0; mi < os.States.Count; mi++)
            {
                var ctx = $"[{label} t={tick} M{mi}]";
                Assert.Equal(os.Jumps[mi], fs.Jumps[mi]);
                Assert.True(os.States[mi].Scalar.N.SequenceEqual(fs.States[mi].Scalar.N), $"{ctx} N");
                Assert.True(os.States[mi].Scalar.F.SequenceEqual(fs.States[mi].Scalar.F), $"{ctx} F");
                Assert.True(os.States[mi].Scalar.T.SequenceEqual(fs.States[mi].Scalar.T), $"{ctx} T");
                Assert.True(os.States[mi].Scalar.B.SequenceEqual(fs.States[mi].Scalar.B), $"{ctx} B");
                Assert.True(os.States[mi].Scalar.D.SequenceEqual(fs.States[mi].Scalar.D), $"{ctx} D");
                Assert.True(os.States[mi].Scalar.L.SequenceEqual(fs.States[mi].Scalar.L), $"{ctx} L");
                Assert.True(os.States[mi].Scalar.K.SequenceEqual(fs.States[mi].Scalar.K), $"{ctx} K");
                Assert.True(os.States[mi].Scalar.GWord.SequenceEqual(fs.States[mi].Scalar.GWord), $"{ctx} GWord");
                for (var ci = 0; ci < os.States[mi].Vec.Length; ci++)
                    Assert.True(os.States[mi].Vec[ci].SequenceEqual(fs.States[mi].Vec[ci]), $"{ctx} Vec[{ci}]");
            }
        }
    }

    // I1a: Forced-general VesselIdWorld matches VesselTypedWorld bit-for-bit across all 210 primitives_library.md blocks!
    [Fact]
    public void I1a_All210PrimitivesLibraryBlocks_MatchTypedOracleUnderForcedGeneral()
    {
        var blocks = VesselParser.ExtractBlocks(File.ReadAllText(Path.Combine(VesselDir(), "primitives_library.md")));
        Assert.Equal(210, blocks.Count);
        foreach (var blk in blocks)
        {
            var prog = VesselParser.Parse(blk.Body);
            var typed = prog.Machines.Select(VesselTypedMachine.FromVessel3).ToList();
            AssertBitIdenticalForcedGeneral(typed, prog.Ticks, [], blk.Name);
        }
    }

    // I1b: 200 seeded random K=1..4 Bag-only typed worlds match VesselTypedWorld bit-for-bit under forcedGeneral!
    [Fact]
    public void I1b_TwoHundredSeededK1To4BagWorlds_MatchTypedOracleUnderForcedGeneral()
    {
        var rng = new Random(20261206);
        for (var seed = 0; seed < 200; seed++)
        {
            var kCount = rng.Next(1, 5);
            var mCount = rng.Next(1, 3);
            var machines = new List<VesselTypedMachine>(mCount);
            for (var mi = 0; mi < mCount; mi++)
            {
                var tpl = new VesselMachine(rng.Next(2) == 0 ? 1 : 0);
                var tm = new VesselTypedMachine(tpl, kCount);
                var ownCells = rng.Next(2, 5);
                for (var ci = 0; ci < ownCells; ci++)
                {
                    var cap = rng.Next(1, 7);
                    var total = rng.Next(0, cap + 1);
                    var vec = new int[kCount];
                    for (var u = 0; u < total; u++) vec[rng.Next(0, kCount)]++;
                    tpl.Cap.Add(cap);
                    tpl.InitialN.Add(total);
                    tm.InitialVec.Add(vec);
                }
                tpl.Port.Add(new VesselRef(VesselRefKind.Cell, 0));
                tpl.Marks.Add(new VesselMark(VesselMarkKind.Read, atom: "n0", markInt: rng.Next(0, 4)));
                tpl.Port.Add(new VesselRef(VesselRefKind.Landmark, 0));

                if (mi > 0 && rng.Next(2) == 0)
                {
                    var pCell = tpl.Cap.Count;
                    tpl.Proxy[pCell] = new VesselEndpoint(0, 0);
                    tpl.Cap.Add(0);
                    tpl.InitialN.Add(0);
                    tm.InitialVec.Add(new int[kCount]);
                    var map = Enumerable.Range(0, kCount).ToArray();
                    if (kCount >= 2 && rng.Next(2) == 0) (map[0], map[1]) = (map[1], map[0]);
                    tm.ProxyKindMaps[pCell] = map;
                }

                var pCount = rng.Next(1, 5);
                for (var pk = 0; pk < pCount; pk++)
                {
                    var a = rng.Next(0, tpl.Cap.Count);
                    var b = rng.Next(0, tpl.Cap.Count);
                    if (a == b) b = (a + 1) % tpl.Cap.Count;
                    tpl.Pipes.Add(new VesselPipe(a, b, rng.Next(1, 4), cost: 1, use: null, neg: false, gates: [], spare: false, recruit: null));
                    var mask = rng.Next(1, (1 << kCount));
                    tm.PipeMask.Add(mask);
                }
                machines.Add(tm);
            }

            var ticks = rng.Next(2, 6);
            var edits = rng.Next(2) == 0
                ? new List<VesselTimedEdit> { new(0, 1, "cell 3 0") }
                : [];
            AssertBitIdenticalForcedGeneral(machines, ticks, edits, $"BagSeed_{seed}");
        }
    }

    // I2: 100 randomized mixed Bag/Fifo/Lifo stress worlds satisfy all 4 bridge invariants (I-a)-(I-d) every tick,
    // AND live cell append on M0 preserves M1's Fifo parcel queue intact (owner-keyed, Claude T1)!
    [Fact]
    public void I2_MixedOrderedStressWorldsAndLiveCellAppend_PreserveBridgeInvariantsAndOwnerKeyedQueues()
    {
        var rng = new Random(20261207);
        for (var seed = 0; seed < 100; seed++)
        {
            var kCount = rng.Next(1, 4);
            var nextId = 1;
            var tpl = new VesselMachine(1);
            var tm = new VesselTypedMachine(tpl, kCount);
            var im = new VesselIdMachine(tm);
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
                tpl.Cap.Add(cap);
                tpl.InitialN.Add(total);
                tm.InitialVec.Add(vec);
                im.CellDisciplines.Add(disc);
                im.InitialParcels.Add(parcels);
            }

            var pCount = rng.Next(2, 6);
            for (var pk = 0; pk < pCount; pk++)
            {
                var a = rng.Next(0, cells);
                var b = rng.Next(0, cells);
                if (a == b) b = (a + 1) % cells;
                tpl.Pipes.Add(new VesselPipe(a, b, rng.Next(1, 3), cost: 1, use: null, neg: false, gates: [], spare: false, recruit: null));
                tm.PipeMask.Add(rng.Next(1, 1 << kCount));
            }

            // Running Record executes Tick() which enforces all 4 bridge invariants (I-a)-(I-d) on every single tick!
            var tr = VesselIdPressure.Record([im], ticks: 6);
            Assert.Equal(VesselTraceRefusalKind.None, tr.TypedTrace.CoreTrace.Refusal);
            Assert.Empty(tr.IdentityRefusals);
        }

        // Claude T1: live "cell 3 0" on M0 shifts M1's gid indices, yet M1's Fifo parcel queue stays intact!
        var m0 = VesselIdText.Parse("T 3\nM\nC 3 1\n").Machines[0];
        var m1 = VesselIdText.Parse("T 3\nM\nC 4 F [10,20]\nC 4 F []\nP 0-1 1\n").Machines[0];
        var trLive = VesselIdPressure.Record([m0, m1], 3, [new VesselTimedEdit(0, 1, "cell 3 0")]);
        Assert.Equal(VesselTraceRefusalKind.None, trLive.TypedTrace.CoreTrace.Refusal);
        // M1.c1 receives [10] at t=1 and [10, 20] at t=2 untouched by M0's appended cell!
        Assert.Equal([10, 20], trLive.IdSnapshots[2].States[1].Parcels[1].Select(p => p.Id).ToArray());
    }

    // I3: Rule A Identity Collapse: 100 random Bag-only components collapse identically to ToTypedBase();
    // adding one Fifo cell flips ONLY its component to non-collapsible!
    [Fact]
    public void I3_RuleAIdentityCollapse_BagOnlyCollapsesAndSingleOrderedCellFlipsOnlyItsComponent()
    {
        var mBag = VesselIdText.Parse("T 3\nM #2\nC 4 2,1\nC 4 0,0\nP 0-1 1 #0\n").Machines[0];
        var mFifo = VesselIdText.Parse("T 3\nM #2\nC 4 F [1#0,2#1]\nC 4 F []\nP 0-1 1\n").Machines[0];

        var comps = VesselIdCollapse.Analyze([mBag, mFifo]);
        Assert.Equal(2, comps.Count);
        Assert.True(comps[0].CanCollapseToTyped);
        Assert.False(comps[1].CanCollapseToTyped);

        var trBag = VesselIdPressure.Record([mBag], 3, forceGeneral: true);
        Assert.False(trBag.DelegatedToTyped);
        var trTyped = VesselTypedPressure.Record([mBag.ToTypedBase()], 3);
        Assert.True(trTyped.TypedTransfers.SequenceEqual(trBag.TypedTrace.TypedTransfers));

        // 100 random Bag-only components: Rule A classifies collapsible AND forced-general matches ToTypedBase()!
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
            var bagM = VesselIdText.Parse(src).Machines[0];
            var cs = VesselIdCollapse.Analyze([bagM, mFifo]);
            Assert.True(cs[0].CanCollapseToTyped);
            Assert.False(cs[1].CanCollapseToTyped);
            var fg = VesselIdPressure.Record([bagM], 3, forceGeneral: true);
            var baseT = VesselTypedPressure.Record([bagM.ToTypedBase()], 3);
            Assert.True(baseT.TypedTransfers.SequenceEqual(fg.TypedTrace.TypedTransfers));
        }
    }
}
