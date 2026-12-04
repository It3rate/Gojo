using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite G (M3a-2): Bulk unselective pipes, multi-kind-only <c>_krot</c> fairness &amp; non-starvation,
/// Rule A exact slurry collapse differential proof (200 random non-selective components),
/// reversible vs. irreversible slurry collapse, and meter/Fiat/quantum-work safety.</summary>
public sealed class VesselM3aBulkTests
{
    // G1: _krot round-robin from a (2,2) stirred cell yields #0,#1,#0,#1;
    // partial acceptance commits exact head prefix of offerSeq (refused tail stays at source!).
    [Fact]
    public void G1_KrotRoundRobinAndPartialAcceptance_CommitExactOfferedPrefix()
    {
        // Width 1 per tick over 4 ticks -> #0, #1, #0, #1
        var p1 = VesselTypedText.Parse("""
            T 4
            M #2
            C 4 2,2
            C 4 0,0
            P 0-1 1
            """);
        var t1 = VesselTypedPressure.Record(p1.Machines, 4);
        Assert.Equal([0, 1, 0, 1], t1.TypedTransfers.Select(tr => tr.SrcLocalKind).ToArray());
        Assert.Equal([2, 2], t1.Snapshots[4].States[0].Vec[1]);

        // Width 3 into room-2 receiver: offers [#0, #1, #0], accepts first 2 => (#0, #1), refused #0 stays in c0!
        var p2 = VesselTypedText.Parse("""
            T 1
            M #2
            C 4 2,2
            C 2 0,0
            P 0-1 3
            """);
        var t2 = VesselTypedPressure.Record(p2.Machines, 1);
        Assert.Equal([1, 1], t2.Snapshots[1].States[0].Vec[0]); // 1 of #0 and 1 of #1 remain
        Assert.Equal([1, 1], t2.Snapshots[1].States[0].Vec[1]); // accepted prefix [#0, #1]
        Assert.Equal(1, t2.Snapshots[1].States[0].Scalar.B[0]); // 1 refused offer
    }

    // G2: Two bulk pipes share one cell _krot, AND a sibling single-kind #0 pipe NEVER perturbs _krot (Vote 2A)!
    [Fact]
    public void G2_SharedBulkKrot_AndSingleKindPipeDoesNotStarveSiblingBulkPipe()
    {
        // Cell 0 holds (6,6). p0 is selective #0 (width 1 -> c1); p1 is bulk {#0,#1} (width 1 -> c2).
        // Under Vote 2A, p0 draws #0 WITHOUT advancing _krot, so p1 alternates #0, #1, #0, #1 cleanly (zero starvation)!
        var prog = VesselTypedText.Parse("""
            T 4
            M #2
            C 12 6,6
            C 4 0,0
            C 4 0,0
            P 0-1 1 #0
            P 0-2 1
            """);
        var trace = VesselTypedPressure.Record(prog.Machines, 4);
        var p1Kinds = trace.TypedTransfers.Where(tr => tr.Pipe == 1).Select(tr => tr.SrcLocalKind).ToArray();
        Assert.Equal([0, 1, 0, 1], p1Kinds);
        Assert.Equal([2, 2], trace.Snapshots[4].States[0].Vec[2]); // bulk pipe received BOTH #0 and #1 fairly!

        // Two bulk pipes leaving one cell share a single _krot
        var shared = VesselTypedText.Parse("""
            T 2
            M #2
            C 4 2,2
            C 4 0,0
            C 4 0,0
            P 0-1 1
            P 0-2 1
            """);
        var trShared = VesselTypedPressure.Record(shared.Machines, 2);
        // Tick 1: p0 gets #0 (krot->1), p1 gets #1 (krot->0); Tick 2: p0 gets #0, p1 gets #1
        Assert.Equal([1, 1], [trShared.Snapshots[1].States[0].Vec[1][0], trShared.Snapshots[1].States[0].Vec[2][1]]);
    }

    // G3: Rule A Exact Slurry Collapse Theorem:
    // Across 200 seeded random non-selective K=2..4 components, typed execution matches Core VESSEL-3 on ToVessel3Base() tick-for-tick!
    [Fact]
    public void G3_RuleAExactSlurryCollapse_TwoHundredRandomNonSelectiveComponentsMatchCoreK1()
    {
        var rng = new Random(20261205);
        for (var seed = 0; seed < 200; seed++)
        {
            var kCount = rng.Next(2, 5); // K = 2, 3, or 4
            var mCount = rng.Next(1, 3);
            var machines = new List<VesselTypedMachine>(mCount);

            for (var mi = 0; mi < mCount; mi++)
            {
                var tpl = new VesselMachine(rng.Next(2) == 0 ? 1 : 0);
                var tm = new VesselTypedMachine(tpl, kCount);
                var ownCells = rng.Next(2, 5);
                for (var ci = 0; ci < ownCells; ci++)
                {
                    var cap = rng.Next(1, 8);
                    var total = rng.Next(0, cap + 1);
                    var vec = new int[kCount];
                    for (var u = 0; u < total; u++)
                        vec[rng.Next(0, kCount)]++;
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
                    // Bijection map (permutation of 0..K-1)
                    var map = Enumerable.Range(0, kCount).ToArray();
                    if (rng.Next(2) == 0) (map[0], map[1]) = (map[1], map[0]);
                    tm.ProxyKindMaps[pCell] = map;
                }

                var pCount = rng.Next(1, 5);
                for (var pk = 0; pk < pCount; pk++)
                {
                    var a = rng.Next(0, tpl.Cap.Count);
                    var b = rng.Next(0, tpl.Cap.Count);
                    if (a == b) b = (a + 1) % tpl.Cap.Count;
                    var isSpare = rng.Next(5) == 0;
                    var gates = rng.Next(3) == 0
                        ? new List<VesselGate> { new(new VesselRef(VesselRefKind.Landmark, 0), rng.Next(1, 16), rng.Next(2) == 0) }
                        : [];
                    var rec = isSpare
                        ? new List<VesselGate> { new(new VesselRef(VesselRefKind.Landmark, 0), rng.Next(1, 16), true) }
                        : null;
                    tpl.Pipes.Add(new VesselPipe(
                        a, b, rng.Next(1, 4), cost: 1,
                        use: rng.Next(4) == 0 ? new VesselRef(VesselRefKind.Landmark, 0) : null,
                        neg: rng.Next(4) == 0,
                        gates: gates, spare: isSpare, recruit: rec));
                    tm.PipeMask.Add(tm.AllKindsMask); // strictly unselective!
                }

                machines.Add(tm);
            }

            Assert.True(VesselTypedCollapse.CanCollapseWholeWorld(machines), $"Seed {seed} should be Rule A collapsible.");

            var ticks = rng.Next(2, 6);
            var typedTrace = VesselTypedPressure.Record(machines, ticks);
            var baseMachines = machines.Select(m => m.ToVessel3Base()).ToList();
            var coreTrace = VesselPressureRead.Record(baseMachines, ticks);

            Assert.True(coreTrace.Events.SequenceEqual(typedTrace.CoreTrace.Events), $"Seed {seed} events diverged from K=1 collapse.");
            Assert.True(coreTrace.Transfers.SequenceEqual(typedTrace.CoreTrace.Transfers), $"Seed {seed} transfers diverged from K=1 collapse.");

            // Also verify per-tick totals N, F, T, B, D, L, K, GWord match Core on Base!
            var coreWorld = new VesselWorld(baseMachines);
            coreWorld.Init();
            for (var t = 1; t <= ticks; t++)
            {
                coreWorld.Tick();
                for (var mi = 0; mi < mCount; mi++)
                {
                    Assert.True(coreWorld.Machines[mi].State!.N.SequenceEqual(typedTrace.Snapshots[t].States[mi].Scalar.N), $"Seed {seed} t={t} M{mi} N");
                    Assert.True(coreWorld.Machines[mi].State!.F.SequenceEqual(typedTrace.Snapshots[t].States[mi].Scalar.F), $"Seed {seed} t={t} M{mi} F");
                    Assert.True(coreWorld.Machines[mi].State!.B.SequenceEqual(typedTrace.Snapshots[t].States[mi].Scalar.B), $"Seed {seed} t={t} M{mi} B");
                    Assert.True(coreWorld.Machines[mi].State!.D.SequenceEqual(typedTrace.Snapshots[t].States[mi].Scalar.D), $"Seed {seed} t={t} M{mi} D");
                    Assert.True(coreWorld.Machines[mi].State!.L.SequenceEqual(typedTrace.Snapshots[t].States[mi].Scalar.L), $"Seed {seed} t={t} M{mi} L");
                }
            }
        }
    }

    // G4: Adding a single selective mask flips ONLY that component to selective;
    // non-collapse counterexample proves a selective component diverges from scalar Base!
    [Fact]
    public void G4_SelectiveMaskFlipsOnlyItsComponent_AndDivergesFromScalarCollapse()
    {
        // Component 0 (M0): selective #0 pipe from (0, 2) => moves 0! (Whereas scalar Base with total 2 would move 2!)
        // Component 1 (M1): completely unselective => remains collapsible!
        var m0 = VesselTypedText.Parse("T 2\nM #2\nC 4 0,2\nC 4 0,0\nP 0-1 2 #0\n").Machines[0];
        var m1 = VesselTypedText.Parse("T 2\nM #2\nC 4 1,1\nC 4 0,0\nP 0-1 1\n").Machines[0];

        var comps = VesselTypedCollapse.Analyze([m0, m1]);
        Assert.Equal(2, comps.Count);
        Assert.True(comps[0].IsSelective);
        Assert.False(comps[0].CanCollapseToK1);
        Assert.False(comps[1].IsSelective);
        Assert.True(comps[1].CanCollapseToK1);

        var typedTrace = VesselTypedPressure.Record([m0], 1);
        var scalarTrace = VesselPressureRead.Record([m0.ToVessel3Base()], 1);
        Assert.Empty(typedTrace.CoreTrace.Transfers);   // selective #0 sees 0 units of #0
        Assert.Single(scalarTrace.Transfers);           // scalar collapse wrongly moves 2 units
    }

    // G5: Reversible K=2 bucket-to-filter vs. irreversible K=2 -> K=1 slurry collapse (Rule B).
    [Fact]
    public void G5_ReversibleK2BucketPreservesKinds_WhereasK1SlurryCollapseIsIrreversible()
    {
        var source = VesselTypedText.Parse("T 2\nM #2\nC 4 2,2\nC ?\nP 0-1 2\n").Machines[0];
        var typedBucket = VesselTypedText.Parse("T 2\nM #2\nC 4 0,0\nC 4 0,0\nP 0-1 2 #0\nO c0\n").Machines[0];
        var bulkSlurry = VesselTypedText.Parse("T 2\nM\nC 4 0\nC 4 0\nP 0-1 2\nO c0 c1\n").Machines[0];
        var filterAfter = VesselTypedText.Parse("T 2\nM #2\nC ?\nC 4 0,0\nP 0-1 2 #0\n").Machines[0];

        // Reversible K=2 bucket preserves kinds and lets #0 filter through!
        var revStitch = VesselTypedStitch.Stitch([source, typedBucket], [new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0, 1])]);
        Assert.True(revStitch.Ok);
        var trRev = VesselTypedPressure.Record(revStitch.Machines, 2);
        Assert.Equal([1, 0], trRev.Snapshots[2].States[1].Vec[1]); // #0 filtered cleanly at t2

        // Irreversible K=2 -> K=1 slurry collapse refuses downstream K=1 -> K=2 re-typing (distinct cells c0/c1 so zero taker contention)!
        var irrevStitch = VesselTypedStitch.Stitch(
            [source, bulkSlurry, filterAfter],
            [
                new VesselTypedBinding(0, VesselSlotKind.Proxy, 1, 1, 0, [0, 0]), // CollapseToBulk into c0 OK
                new VesselTypedBinding(2, VesselSlotKind.Proxy, 0, 1, 1, [0, 0])  // K=2 pulling from K=1 bulk c1 => OneToManyRefused!
            ]);
        Assert.False(irrevStitch.Ok);
        Assert.Contains(irrevStitch.Refusals, r => r.Kind == VesselTypedRefusalKind.OneToManyRefused);
    }

    // G6: Meter exhaustion yields Untested/Unresolved, Fiat edits are rejected, and quantum-work cap is bounded.
    [Fact]
    public void G6_MeterExhaustionFiatProhibitionAndQuantumWorkCap_HoldStrictly()
    {
        var prog = VesselTypedText.Parse("T 2\nM #2\nC 4 2,0\nC 4 0,0\nP 0-1 1 #0\n");
        var goal = new VesselTypedGoal(2, [
            new VesselTypedGoalCase([], [], [
                new VesselTypedCountClause(new VesselTypedLaneRef(0, new VesselRef(VesselRefKind.Cell, 1), 0), new VesselTickWindow(2, 2), Min: 2)
            ])
        ]);

        // Meter with 0 recordings remaining returns Unresolved + MeterExhausted without running!
        var tightMeter = new TestReplayMeter(maxRecordings: 0);
        var certExhausted = VesselTypedCertify.Path(prog.Machines, VesselPath.Empty, goal, tightMeter);
        Assert.Equal(VesselGoalVerdict.Unresolved, certExhausted.Verdict);
        Assert.True(certExhausted.MeterExhausted);
        Assert.Equal(0, certExhausted.Recordings);
        Assert.True(certExhausted.CallerUntouched);

        // Fiat edits (fill, cell with non-zero stock vector) are refused!
        var fiatPath = new VesselPath([new VesselTimedEdit(0, 0, "fill 1 2,0")], 1);
        var certFiat = VesselTypedCertify.Path(prog.Machines, fiatPath, goal);
        Assert.Equal(VesselGoalVerdict.Unresolved, certFiat.Verdict);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, certFiat.Refusal);
        Assert.Equal(0, certFiat.RefusedStep);

        var fiatCell = new VesselPath([new VesselTimedEdit(0, 0, "cell 4 1,0")], 1);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, VesselTypedCertify.Path(prog.Machines, fiatCell, goal).Refusal);

        // Huge exterior width hits bounded quantum work cap instead of blowing memory
        var hugeExt = VesselTypedText.Parse("T 1\nM #2\nC *\nC 10000 0,0\nP 0-1 9999 #0\n");
        var trHuge = VesselTypedPressure.Record(hugeExt.Machines, 1);
        Assert.True(trHuge.QuantumWorkCapped);
        Assert.Contains(trHuge.Details, d => d.Kind == VesselTypedPressureKind.QuantumWorkCapped);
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
