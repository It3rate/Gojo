using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite F1–F2 (M3a-1): Mandatory K=1 independent differential parity gate.
/// Executes the standalone <see cref="VesselTypedWorld"/> independently against frozen Core <see cref="VesselWorld"/>
/// and <see cref="VesselPressureRead.Record"/> across all 210 blocks in <c>primitives_library.md</c>,
/// all timed-edit/socket/cell-append/spare/Use/Cost&gt;1 canaries, and 300 seeded random multi-machine VESSEL-3 worlds.</summary>
public sealed class VesselM3aParityTests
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

    private static void AssertBitIdenticalK1(
        IReadOnlyList<VesselMachine> coreMachines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        string label = "")
    {
        var allEdits = edits ?? [];
        var corePressure = VesselPressureRead.Record(coreMachines, ticks, allEdits);

        var typedMachines = coreMachines.Select(VesselTypedMachine.FromVessel3).ToList();
        var typedPressure = VesselTypedPressure.Record(typedMachines, ticks, allEdits);

        // 1. Exact Core VesselPressureTrace parity (events, transfers, horizon, revision, refusal, counts)
        Assert.Equal(corePressure.Horizon, typedPressure.CoreTrace.Horizon);
        Assert.Equal(corePressure.WorldRevision, typedPressure.CoreTrace.WorldRevision);
        Assert.Equal(corePressure.Refusal, typedPressure.CoreTrace.Refusal);
        Assert.Equal(corePressure.RefusedEditIndex, typedPressure.CoreTrace.RefusedEditIndex);
        Assert.Equal(corePressure.RefusedTick, typedPressure.CoreTrace.RefusedTick);
        Assert.Equal(corePressure.WorldRefusalCount, typedPressure.CoreTrace.WorldRefusalCount);
        Assert.Equal(corePressure.OpenSlotSkipCount, typedPressure.CoreTrace.OpenSlotSkipCount);
        Assert.Equal(corePressure.DanglingProxyCellCount, typedPressure.CoreTrace.DanglingProxyCellCount);
        Assert.True(corePressure.Events.SequenceEqual(typedPressure.CoreTrace.Events),
            $"[{label}] Pressure events diverged (core={corePressure.Events.Count}, typed={typedPressure.CoreTrace.Events.Count}).");
        Assert.True(corePressure.Transfers.SequenceEqual(typedPressure.CoreTrace.Transfers),
            $"[{label}] Accepted transfers diverged (core={corePressure.Transfers.Count}, typed={typedPressure.CoreTrace.Transfers.Count}).");

        // 2. Exact per-tick state parity (N, F, T, B, D, L, K, G, R, S, GWord, A, Jumps) when no early refusal
        if (corePressure.Refusal == VesselTraceRefusalKind.None)
        {
            var copy = coreMachines.Select(m => m.Clone()).ToList();
            foreach (var te in allEdits.Where(e => e.AtTick == 0))
                Assert.True(VesselEdits.TryApply(copy[te.MachineIndex], te.Edit, out _));

            var world = new VesselWorld(copy);
            world.Init();

            Assert.Equal(ticks + 1, typedPressure.Snapshots.Count);

            AssertStatesEqual(copy, typedPressure.Snapshots[0], label, 0);
            for (var t = 1; t <= ticks; t++)
            {
                foreach (var te in allEdits.Where(e => e.AtTick == t))
                    Assert.True(VesselEdits.TryApply(copy[te.MachineIndex], te.Edit, out _));
                world.Tick();
                AssertStatesEqual(copy, typedPressure.Snapshots[t], label, t);
            }

            Assert.Equal(world.Refused.Count, typedPressure.CoreRefusedCount);
            Assert.Equal(world.Unbound.Count, typedPressure.CoreUnboundCount);
        }
    }

    private static void AssertStatesEqual(
        List<VesselMachine> coreMachines,
        VesselTypedTickSnapshot snap,
        string label,
        int tick)
    {
        Assert.Equal(coreMachines.Count, snap.States.Count);
        for (var mi = 0; mi < coreMachines.Count; mi++)
        {
            var cs = coreMachines[mi].State!;
            var ts = snap.States[mi].Scalar;
            var ctx = $"[{label} t={tick} M{mi}]";

            Assert.Equal(coreMachines[mi].Jumps, snap.Jumps[mi]);
            Assert.True(cs.N.SequenceEqual(ts.N), $"{ctx} N mismatch");
            Assert.True(cs.F.SequenceEqual(ts.F), $"{ctx} F mismatch");
            Assert.True(cs.T.SequenceEqual(ts.T), $"{ctx} T mismatch");
            Assert.True(cs.B.SequenceEqual(ts.B), $"{ctx} B mismatch");
            Assert.True(cs.D.SequenceEqual(ts.D), $"{ctx} D mismatch");
            Assert.True(cs.L.SequenceEqual(ts.L), $"{ctx} L mismatch");
            Assert.True(cs.K.SequenceEqual(ts.K), $"{ctx} K mismatch");
            Assert.True(cs.G.SequenceEqual(ts.G), $"{ctx} G mismatch");
            Assert.True(cs.R.SequenceEqual(ts.R), $"{ctx} R mismatch");
            Assert.True(cs.S.SequenceEqual(ts.S), $"{ctx} S mismatch");
            Assert.True(cs.GWord.SequenceEqual(ts.GWord), $"{ctx} GWord mismatch");
            Assert.True(cs.A.SequenceEqual(ts.A), $"{ctx} A mismatch");
        }
    }

    // F1a: Bit-identical K=1 parity across ALL 210 blocks in primitives_library.md (196 primitives) + blind twin!
    [Fact]
    public void F1a_All210PrimitivesLibraryBlocks_MatchCoreBitForBitAtK1()
    {
        var dir = VesselDir();
        var keyBlocks = VesselParser.ExtractBlocks(File.ReadAllText(Path.Combine(dir, "primitives_library.md")));
        Assert.Equal(210, keyBlocks.Count);

        foreach (var blk in keyBlocks)
        {
            var prog = VesselParser.Parse(blk.Body);
            AssertBitIdenticalK1(prog.Machines, prog.Ticks, [], blk.Name);
        }
    }

    // F1b: Timed-edit, cell-append, socket plug, spare recruit, Use reversible, Cost > 1, and mid-run refusal canaries.
    [Fact]
    public void F1b_TimedEditsCellAppendSocketPlugCostAndRefusalCanaries_MatchCoreBitForBit()
    {
        // Canary 1: Live cell append + plug + landmark + socket sampling + retarget + Cost > 1
        var prog1 = VesselParser.Parse("""
            T 6
            M
            C 10 8
            C 5 0
            P 0-1 2 2:1
            L n0 4
            O c1 L0
            M -
            C 6 0
            C ?
            K ?
            P 1-0 1 ?K0:-
            """);
        var edits1 = new List<VesselTimedEdit>
        {
            new(1, 0, "plug c1 0.0"),
            new(1, 1, "plug K0 0.1"),
            new(0, 2, "cell 4 1"),
            new(0, 2, "add 2-1 1"),
            new(0, 3, "landmark n2 0"),
            new(1, 4, "cut 0")
        };
        AssertBitIdenticalK1(prog1.Machines, prog1.Ticks, edits1, "Canary1_TimedEditsAndCost");

        // Canary 2: Contested rotor + unfiltered gated-closed pipe in inc[g] + room == 0 modulo wrap
        var prog2 = VesselParser.Parse("""
            T 6
            M
            C 5 5
            C 5 5
            C 1 0
            P 0-2 2
            P 1-2 2
            L n2 0
            P 0-1 1 ?L0:-
            """);
        AssertBitIdenticalK1(prog2.Machines, prog2.Ticks, [], "Canary2_ContestedRotorUnfilteredInc");

        // Canary 3: Mid-run refused timed edit retains exact accepted prefix
        var prog3 = VesselParser.Parse("""
            T 5
            M
            C 4 4
            C 4 0
            P 0-1 1
            """);
        var edits3 = new List<VesselTimedEdit>
        {
            new(0, 1, "width 0 2"),
            new(0, 3, "fill 0 999") // refused at tick 3!
        };
        AssertBitIdenticalK1(prog3.Machines, prog3.Ticks, edits3, "Canary3_MidRunRefusedEdit");

        // Canary 4: Reversible Use pipe + Spare recruitment + Pin group + Path landmark + Join
        var prog4 = VesselParser.Parse("""
            T 6
            M
            C 5 3
            C 5 2
            C 5 0
            J 0 1
            L n0 2
            L n1 2
            L @1
            L {-,+}
            A L0 L1 L3 1
            P 0-1 1 @L0
            P~ 1-2 1 ^L0:-
            G L0 0
            """);
        AssertBitIdenticalK1(prog4.Machines, prog4.Ticks, [], "Canary4_ReversibleSparePinPathJoin");
    }

    // F2: 300 seeded random VESSEL-3 worlds (1-3 machines, proxies, sockets, spares, Use, Cost, timed edits).
    [Fact]
    public void F2_ThreeHundredSeededRandomVessel3Worlds_MatchCoreBitForBit()
    {
        var rng = new Random(20261204);
        for (var seed = 0; seed < 300; seed++)
        {
            var mCount = rng.Next(1, 4);
            var machines = new List<VesselMachine>(mCount);
            for (var mi = 0; mi < mCount; mi++)
            {
                var m = new VesselMachine(rng.Next(2) == 0 ? 1 : 0);
                var ownCells = rng.Next(2, 5);
                for (var ci = 0; ci < ownCells; ci++)
                {
                    if (ci == 0 && rng.Next(4) == 0)
                    {
                        m.Cap.Add(null);
                        m.InitialN.Add(0);
                    }
                    else
                    {
                        var cap = rng.Next(1, 7);
                        var init = rng.Next(0, cap + 1);
                        m.Cap.Add(cap);
                        m.InitialN.Add(init);
                    }
                }
                // Export cell 1 (or 0 if finite) so peers can bind
                var exportCell = m.Cap[0] is not null ? 0 : 1;
                m.Port.Add(new VesselRef(VesselRefKind.Cell, exportCell));

                // Optional landmark + export
                m.Marks.Add(new VesselMark(
                    VesselMarkKind.Read,
                    atom: $"n{exportCell}",
                    markInt: rng.Next(0, 4),
                    resolution: rng.Next(0, 2)));
                m.Port.Add(new VesselRef(VesselRefKind.Landmark, 0));

                // Optional goal
                if (rng.Next(2) == 0)
                    m.Goals.Add(new VesselGoal(new VesselRef(VesselRefKind.Landmark, 0), VesselWords.Bit(VesselWords.After)));

                // Optional proxy/socket to earlier machine
                if (mi > 0 && rng.Next(2) == 0)
                {
                    var peer = rng.Next(0, mi);
                    var pCell = m.Cap.Count;
                    m.Proxy[pCell] = rng.Next(5) == 0 ? VesselEndpoint.Unbound : new VesselEndpoint(peer, 0);
                    m.Cap.Add(0);
                    m.InitialN.Add(0);
                }
                if (mi > 0 && rng.Next(2) == 0)
                {
                    var peer = rng.Next(0, mi);
                    m.Sockets.Add(rng.Next(5) == 0 ? VesselEndpoint.Unbound : new VesselEndpoint(peer, 1));
                }

                // 1-4 pipes with varied width, cost, gates, Use, spares
                var pCount = rng.Next(1, 5);
                for (var pk = 0; pk < pCount; pk++)
                {
                    var a = rng.Next(0, m.Cap.Count);
                    var b = rng.Next(0, m.Cap.Count);
                    if (a == b) b = (a + 1) % m.Cap.Count;
                    var isSpare = rng.Next(5) == 0;
                    var gates = new List<VesselGate>();
                    if (rng.Next(3) == 0)
                    {
                        var gateRef = m.Sockets.Count > 0 && rng.Next(2) == 0
                            ? new VesselRef(VesselRefKind.Socket, 0)
                            : new VesselRef(VesselRefKind.Landmark, 0);
                        gates.Add(new VesselGate(gateRef, rng.Next(1, 16), rng.Next(2) == 0));
                    }
                    var recruit = isSpare
                        ? new List<VesselGate> { new(new VesselRef(VesselRefKind.Landmark, 0), rng.Next(1, 16), true) }
                        : null;
                    var pipe = new VesselPipe(
                        a, b,
                        width: rng.Next(1, 4),
                        cost: rng.Next(4) == 0 ? 2 : 1,
                        use: rng.Next(4) == 0 ? new VesselRef(VesselRefKind.Landmark, 0) : null,
                        neg: rng.Next(4) == 0,
                        gates: gates,
                        spare: isSpare,
                        recruit: recruit);
                    m.Pipes.Add(pipe);
                }
                machines.Add(m);
            }

            var ticks = rng.Next(2, 7);
            var edits = new List<VesselTimedEdit>();
            if (rng.Next(2) == 0)
            {
                var tm = rng.Next(0, mCount);
                var at = rng.Next(0, ticks + 1);
                var kind = rng.Next(4);
                var editStr = kind switch
                {
                    0 => "width 0 2",
                    1 => "cut 0",
                    2 => "cell 3 1",
                    _ => "reverse 0"
                };
                edits.Add(new VesselTimedEdit(tm, at, editStr));
            }

            AssertBitIdenticalK1(machines, ticks, edits, $"RandomSeed_{seed}");
        }
    }
}
