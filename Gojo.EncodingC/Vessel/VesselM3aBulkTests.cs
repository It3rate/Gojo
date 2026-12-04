using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite G (Core V4): Bulk unselective pipes, multi-kind-only <c>_krot</c> fairness &amp; non-starvation,
/// Rule A exact slurry collapse differential proof (200 random non-selective components),
/// reversible vs. irreversible slurry collapse, and meter/Fiat/quantum-work safety.</summary>
public sealed class VesselM3aBulkTests
{
    private static VesselMachine ToScalarBase(VesselMachine m)
    {
        var c = m.Clone();
        c.KindCount = 1;
        c.InitialVec.Clear();
        c.CellDisciplines.Clear();
        c.InitialParcels.Clear();
        c.ProxyKindMaps.Clear();
        foreach (var p in c.Pipes)
            p.KindMask = null;
        foreach (var mk in c.Marks)
        {
            mk.AtomKind = null;
            mk.ThresholdKind = null;
        }
        return c;
    }

    [Fact]
    public void G1_KrotRoundRobinAndPartialAcceptance_CommitExactOfferedPrefix()
    {
        var p1 = VesselParser.Parse("""
            T 4
            M #2
            C 4 2,2
            C 4 0,0
            P 0-1 1
            """);
        var t1 = VesselPressureRead.Record(p1.Machines, 4);
        Assert.Equal([0, 1, 0, 1], t1.TypedTransfers.Select(tr => tr.SrcLocalKind).ToArray());
        Assert.Equal([2, 2], t1.Snapshots[4].States[0].Vec![1]);

        var p2 = VesselParser.Parse("""
            T 1
            M #2
            C 4 2,2
            C 2 0,0
            P 0-1 3
            """);
        var t2 = VesselPressureRead.Record(p2.Machines, 1);
        Assert.Equal([1, 1], t2.Snapshots[1].States[0].Vec![0]);
        Assert.Equal([1, 1], t2.Snapshots[1].States[0].Vec![1]);
        Assert.Equal(1, t2.Snapshots[1].States[0].B[0]);
    }

    [Fact]
    public void G2_SharedBulkKrot_AndSingleKindPipeDoesNotStarveSiblingBulkPipe()
    {
        var prog = VesselParser.Parse("""
            T 4
            M #2
            C 12 6,6
            C 4 0,0
            C 4 0,0
            P 0-1 1 #0
            P 0-2 1
            """);
        var trace = VesselPressureRead.Record(prog.Machines, 4);
        var p1Kinds = trace.TypedTransfers.Where(tr => tr.Pipe == 1).Select(tr => tr.SrcLocalKind).ToArray();
        Assert.Equal([0, 1, 0, 1], p1Kinds);
        Assert.Equal([2, 2], trace.Snapshots[4].States[0].Vec![2]);

        var shared = VesselParser.Parse("""
            T 2
            M #2
            C 4 2,2
            C 4 0,0
            C 4 0,0
            P 0-1 1
            P 0-2 1
            """);
        var trShared = VesselPressureRead.Record(shared.Machines, 2);
        Assert.Equal([1, 1], [trShared.Snapshots[1].States[0].Vec![1][0], trShared.Snapshots[1].States[0].Vec![2][1]]);
    }

    [Fact]
    public void G3_RuleAExactSlurryCollapse_TwoHundredRandomNonSelectiveComponentsMatchCoreK1()
    {
        var rng = new Random(20261205);
        for (var seed = 0; seed < 200; seed++)
        {
            var kCount = rng.Next(2, 5);
            var mCount = rng.Next(1, 3);
            var machines = new List<VesselMachine>(mCount);

            for (var mi = 0; mi < mCount; mi++)
            {
                var m = new VesselMachine(rng.Next(2) == 0 ? 1 : 0) { KindCount = kCount };
                var ownCells = rng.Next(2, 5);
                for (var ci = 0; ci < ownCells; ci++)
                {
                    var cap = rng.Next(1, 8);
                    var total = rng.Next(0, cap + 1);
                    var vec = new int[kCount];
                    for (var u = 0; u < total; u++)
                        vec[rng.Next(0, kCount)]++;
                    m.Cap.Add(cap);
                    m.InitialN.Add(total);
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
                    if (rng.Next(2) == 0) (map[0], map[1]) = (map[1], map[0]);
                    m.ProxyKindMaps[pCell] = map;
                }

                var pCount = rng.Next(1, 5);
                for (var pk = 0; pk < pCount; pk++)
                {
                    var a = rng.Next(0, m.Cap.Count);
                    var b = rng.Next(0, m.Cap.Count);
                    if (a == b) b = (a + 1) % m.Cap.Count;
                    var isSpare = rng.Next(5) == 0;
                    var gates = rng.Next(3) == 0
                        ? new List<VesselGate> { new(new VesselRef(VesselRefKind.Landmark, 0), rng.Next(1, 16), rng.Next(2) == 0) }
                        : [];
                    var rec = isSpare
                        ? new List<VesselGate> { new(new VesselRef(VesselRefKind.Landmark, 0), rng.Next(1, 16), true) }
                        : null;
                    m.Pipes.Add(new VesselPipe(
                        a, b, rng.Next(1, 4), cost: 1,
                        use: rng.Next(4) == 0 ? new VesselRef(VesselRefKind.Landmark, 0) : null,
                        neg: rng.Next(4) == 0,
                        gates: gates, spare: isSpare, recruit: rec,
                        kindMask: m.AllKindsMask));
                }

                machines.Add(m);
            }

            Assert.True(VesselCollapse.CanCollapseWholeWorldToK1(machines), $"Seed {seed} should be Rule A collapsible.");

            var ticks = rng.Next(2, 6);
            var typedTrace = VesselPressureRead.Record(machines, ticks);
            var baseMachines = machines.Select(ToScalarBase).ToList();
            var coreTrace = VesselPressureRead.Record(baseMachines, ticks);

            Assert.True(coreTrace.Events.SequenceEqual(typedTrace.Events), $"Seed {seed} events diverged from K=1 collapse.");
            Assert.True(coreTrace.Transfers.SequenceEqual(typedTrace.Transfers), $"Seed {seed} transfers diverged from K=1 collapse.");

            var coreWorld = new VesselWorld(baseMachines);
            coreWorld.Init();
            for (var t = 1; t <= ticks; t++)
            {
                coreWorld.Tick();
                for (var mi = 0; mi < mCount; mi++)
                {
                    Assert.True(coreWorld.Machines[mi].State!.N.SequenceEqual(typedTrace.Snapshots[t].States[mi].N), $"Seed {seed} t={t} M{mi} N");
                    Assert.True(coreWorld.Machines[mi].State!.F.SequenceEqual(typedTrace.Snapshots[t].States[mi].F), $"Seed {seed} t={t} M{mi} F");
                    Assert.True(coreWorld.Machines[mi].State!.B.SequenceEqual(typedTrace.Snapshots[t].States[mi].B), $"Seed {seed} t={t} M{mi} B");
                    Assert.True(coreWorld.Machines[mi].State!.D.SequenceEqual(typedTrace.Snapshots[t].States[mi].D), $"Seed {seed} t={t} M{mi} D");
                    Assert.True(coreWorld.Machines[mi].State!.L.SequenceEqual(typedTrace.Snapshots[t].States[mi].L), $"Seed {seed} t={t} M{mi} L");
                }
            }
        }
    }

    [Fact]
    public void G4_SelectiveMaskFlipsOnlyItsComponent_AndDivergesFromScalarCollapse()
    {
        var m0 = VesselParser.Parse("T 2\nM #2\nC 4 0,2\nC 4 0,0\nP 0-1 2 #0\n").Machines[0];
        var m1 = VesselParser.Parse("T 2\nM #2\nC 4 1,1\nC 4 0,0\nP 0-1 1\n").Machines[0];

        var comps = VesselCollapse.Analyze([m0, m1]);
        Assert.Equal(2, comps.Count);
        Assert.False(comps[0].CanCollapseToK1);
        Assert.True(comps[1].CanCollapseToK1);

        var typedTrace = VesselPressureRead.Record([m0], 1);
        var scalarTrace = VesselPressureRead.Record([ToScalarBase(m0)], 1);
        Assert.Empty(typedTrace.Transfers);
        Assert.Single(scalarTrace.Transfers);
    }

    [Fact]
    public void G5_ReversibleK2BucketPreservesKinds_WhereasK1SlurryCollapseIsIrreversible()
    {
        var source = VesselParser.Parse("T 2\nM #2\nC 4 2,2\nC ?\nP 0-1 2\n").Machines[0];
        var typedBucket = VesselParser.Parse("T 2\nM #2\nC 4 0,0\nC 4 0,0\nP 0-1 2 #0\nO c0\n").Machines[0];
        var bulkSlurry = VesselParser.Parse("T 2\nM\nC 4 0\nC 4 0\nP 0-1 2\nO c0 c1\n").Machines[0];
        var filterAfter = VesselParser.Parse("T 2\nM #2\nC ?\nC 4 0,0\nP 0-1 2 #0\n").Machines[0];

        var revStitch = VesselStitch.Stitch([source, typedBucket], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 1])]);
        Assert.NotNull(revStitch.Machines);
        var trRev = VesselPressureRead.Record(revStitch.Machines!, 2);
        Assert.Equal([1, 0], trRev.Snapshots[2].States[1].Vec![1]);

        var irrevStitch = VesselStitch.Stitch(
            [source, bulkSlurry, filterAfter],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0, KindMap: [0, 0]),
                new VesselBinding(2, VesselSlotKind.Proxy, 0, 1, 1, KindMap: [0, 0])
            ]);
        Assert.False(irrevStitch.Ok);
        Assert.Contains(irrevStitch.StructuredRefusals, r => r.Kind is VesselStructuralRefusalKind.CollapseDrawRefused or VesselStructuralRefusalKind.InvalidKindMap);
    }

    [Fact]
    public void G6_MeterExhaustionFiatProhibitionAndQuantumWorkCap_HoldStrictly()
    {
        var prog = VesselParser.Parse("T 2\nM #2\nC 4 2,0\nC 4 0,0\nP 0-1 1 #0\n");
        var goal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0), new VesselTickWindow(2, 2), Min: 2)
            ])
        ]);

        var tightMeter = new TestReplayMeter(maxRecordings: 0);
        var certExhausted = VesselCertify.Path(prog.Machines, VesselPath.Empty, goal, meter: tightMeter);
        Assert.Equal(VesselGoalVerdict.Unresolved, certExhausted.Verdict);
        Assert.True(certExhausted.MeterExhausted);
        Assert.Equal(0, certExhausted.Recordings);
        Assert.True(certExhausted.CallerUntouched);

        var fiatPath = new VesselPath([new VesselTimedEdit(0, 0, "fill 1 2,0")], 1);
        var certFiat = VesselCertify.Path(prog.Machines, fiatPath, goal);
        Assert.Equal(VesselGoalVerdict.Unresolved, certFiat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, certFiat.Refusal);
        Assert.Equal(0, certFiat.RefusedStep);

        var fiatCell = new VesselPath([new VesselTimedEdit(0, 0, "cell 4 1,0")], 1);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, VesselCertify.Path(prog.Machines, fiatCell, goal).Refusal);

        var hugeExt = VesselParser.Parse("T 1\nM #2\nC *\nC 10000 0,0\nP 0-1 9999 #0\n");
        var trHuge = VesselPressureRead.Record(hugeExt.Machines, 1);
        Assert.True(trHuge.QuantumWorkCapped);
        Assert.Contains(trHuge.TypedDetails, d => d.Kind == VesselTypedPressureKind.QuantumWorkCapped);
    }

    private sealed class TestReplayMeter(int maxRecordings) : IVesselReplayMeter
    {
        public int RecordingsReserved { get; private set; }
        public int TicksReserved { get; private set; }
        public bool Exhausted => RecordingsReserved >= maxRecordings;

        public bool TryReserve(int recordings, int ticks)
        {
            if (RecordingsReserved + recordings > maxRecordings)
                return false;
            RecordingsReserved += recordings;
            TicksReserved += ticks;
            return true;
        }
    }
}
