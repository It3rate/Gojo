using System.Numerics;
using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>One accepted typed material crossing resolved to true owner cells and owner-local kind indices.</summary>
public readonly record struct VesselTypedAcceptedTransfer(
    int Tick,
    int PipeMachine,
    int Pipe,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int SrcLocalKind,
    int DstOwnerMachine,
    int DstOwnerCell,
    int DstLocalKind,
    int SignedFlow,
    int Amount,
    bool Coarsened);

/// <summary>Precompiled O(K) per-direction translation table for one pipe (Vote 3aA).</summary>
internal readonly record struct CompiledPipeDirection(
    bool Valid,
    VesselTypedRefusalKind Refusal,
    int SrcGid,
    int DstGid,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int DstOwnerMachine,
    int DstOwnerCell,
    int SrcEffectiveMask,
    int[] DstKindOf,
    bool Coarsened);

/// <summary>Per-tick offer/accept telemetry retained by <see cref="VesselTypedWorld"/> for zero-heuristic typed pressure reads.</summary>
internal sealed record TypedTickTelemetry(
    IReadOnlyList<VesselTypedAcceptedTransfer> Transfers,
    IReadOnlyDictionary<(int Mi, int Pipe), int> OfferedTotal,
    IReadOnlyDictionary<(int Mi, int Pipe), int> AcceptedTotal,
    IReadOnlyDictionary<int, int[]> AcceptedIntoCellByKind,
    bool QuantumWorkCapped);

/// <summary>Standalone incubated W-typed world executor (Vote 1B: zero ghost cells, zero shadow VesselWorld).
/// Reproduces Core VESSEL-3 Resolve/Reresolve/Init/Tick/Judge/Gather/SampleSocket bit-for-bit at K=1,
/// and enforces shared-capacity multi-kind settlement with multi-kind-only <c>_krot</c> (Vote 2A)
/// and precompiled owner-local O(K) seam translation (Vote 3aA) at K=2..4.</summary>
public sealed class VesselTypedWorld
{
    public List<VesselTypedMachine> Machines { get; }
    public List<(int Mi, int Ci)> Cells { get; } = [];
    public Dictionary<(int Mi, int Ci), int?> Gid { get; } = [];
    public HashSet<(int Mi, int PipeIdx)> Skip { get; } = [];
    public List<VesselTypedRefusal> TypedRefusals { get; } = [];
    public int CoreRefusedCount { get; private set; }
    public int CoreUnboundCount { get; private set; }
    public int CurrentTick { get; private set; }
    internal TypedTickTelemetry? LastTick { get; private set; }

    private int[] _orot = [];
    private int[] _irot = [];
    private int[] _krot = [];
    private readonly Dictionary<(int Mi, int Pipe, int Step), CompiledPipeDirection> _compiled = [];

    public VesselTypedWorld(List<VesselTypedMachine> machines)
    {
        Machines = machines;
        Resolve();
    }

    internal int[] GetRotors(int gid) => [_orot[gid], _irot[gid], _krot[gid]];
    internal void SetKindRotor(int gid, int pos) => _krot[gid] = pos;

    internal int? GlobalCell(int mi, int localCell) =>
        Gid.TryGetValue((mi, localCell), out var g) ? g : null;

    internal int CountTotal(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].State!.Scalar.N[ci];
    }

    internal int[] CountVec(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].State!.Vec[ci];
    }

    internal int? CapOf(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].Template.Cap[ci];
    }

    /// <summary>Re-resolves cells, proxies, takers, and compiled pipe tables after a live structural edit,
    /// preserving surviving owner-cell <c>_orot</c>, <c>_irot</c>, and <c>_krot</c> positions.</summary>
    internal void Reresolve()
    {
        var oldOut = new Dictionary<(int, int), int>();
        var oldIn = new Dictionary<(int, int), int>();
        var oldKind = new Dictionary<(int, int), int>();
        for (var g = 0; g < Cells.Count && g < _orot.Length; g++)
        {
            oldOut[Cells[g]] = _orot[g];
            oldIn[Cells[g]] = _irot[g];
            oldKind[Cells[g]] = _krot[g];
        }
        Resolve();
        for (var g = 0; g < Cells.Count; g++)
        {
            if (oldOut.TryGetValue(Cells[g], out var o)) _orot[g] = o;
            if (oldIn.TryGetValue(Cells[g], out var i)) _irot[g] = i;
            if (oldKind.TryGetValue(Cells[g], out var k)) _krot[g] = k;
        }
    }

    internal void Resolve()
    {
        Gid.Clear();
        Cells.Clear();
        Skip.Clear();
        TypedRefusals.Clear();
        _compiled.Clear();
        CoreRefusedCount = 0;
        CoreUnboundCount = 0;

        // 1. Enumerate owned (non-proxy) cells in machine-major, cell-minor order (VesselRuntime.cs:647-658).
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (!m.Proxy.ContainsKey(ci))
                {
                    Gid[(mi, ci)] = Cells.Count;
                    Cells.Add((mi, ci));
                }
            }
        }

        // 2. Resolve proxies directly to owned exported cells (VesselRuntime.cs:660-688).
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            foreach (var (ci, ep) in m.Proxy)
            {
                if (ep.Formal)
                {
                    Gid[(mi, ci)] = null;
                    CoreUnboundCount++;
                    continue;
                }
                var pm = ep.Peer >= 0 && ep.Peer < Machines.Count ? Machines[ep.Peer].Template : null;
                var ok = pm is not null
                    && ep.Peer != mi
                    && ep.Lane >= 0 && ep.Lane < pm.Port.Count
                    && pm.Port[ep.Lane].Kind == VesselRefKind.Cell
                    && pm.Port[ep.Lane].Index >= 0
                    && pm.Port[ep.Lane].Index < pm.Cap.Count
                    && !pm.Proxy.ContainsKey(pm.Port[ep.Lane].Index)
                    && Gid.TryGetValue((ep.Peer, pm.Port[ep.Lane].Index), out var resolvedGid)
                    && resolvedGid is not null;

                if (ok)
                {
                    Gid[(mi, ci)] = Gid[(ep.Peer, pm!.Port[ep.Lane].Index)];
                }
                else
                {
                    Gid[(mi, ci)] = null;
                    CoreRefusedCount++;
                }
            }
        }

        // 3. One-taker pass inspecting both written ends of all pipes (VesselRuntime.cs:690-728).
        var takers = new Dictionary<int, List<(int Mi, int PipeIdx)>>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                for (var endIdx = 0; endIdx < 2; endIdx++)
                {
                    var c = endIdx == 0 ? p.A : p.B;
                    if (!m.Proxy.ContainsKey(c))
                        continue;
                    var g = Gid[(mi, c)];
                    if (g is null)
                    {
                        if (Skip.Add((mi, k)) && m.Proxy[c].Formal)
                            CoreRefusedCount++;
                    }
                    else
                    {
                        if (!takers.TryGetValue(g.Value, out var list))
                            takers[g.Value] = list = [];
                        list.Add((mi, k));
                    }
                }
            }
        }

        foreach (var (g, uses) in takers)
        {
            var first = uses[0].Mi;
            foreach (var (mi, k) in uses)
            {
                if (mi != first)
                {
                    Skip.Add((mi, k));
                    CoreRefusedCount++;
                }
            }
        }

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            for (var j = 0; j < Machines[mi].Template.Sockets.Count; j++)
            {
                if (Machines[mi].Template.Sockets[j].Formal)
                    CoreUnboundCount++;
            }
        }

        // 4. Local validation + bijection-only cycle check: quarantine any invalid or cycle-conflicting machine
        var quarantinedMachines = new HashSet<int>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var localIssues = Machines[mi].Validate(mi);
            if (localIssues.Count > 0)
            {
                TypedRefusals.AddRange(localIssues);
                quarantinedMachines.Add(mi);
            }
        }
        var cycleIssues = VesselTypedStitch.CheckBijectionCycles(Machines);
        if (cycleIssues.Count > 0)
        {
            TypedRefusals.AddRange(cycleIssues);
            // Quarantine every machine in the world that participates in a bijection cycle conflict
            foreach (var ci in cycleIssues)
                if (ci.Machine is int cmi) quarantinedMachines.Add(cmi);
            // Also quarantine peers connected via bijective proxies to quarantined cycle machines
            var grew = true;
            while (grew)
            {
                grew = false;
                for (var mi = 0; mi < Machines.Count; mi++)
                {
                    foreach (var (_, ep) in Machines[mi].Template.Proxy)
                    {
                        if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count) continue;
                        if (Machines[mi].KindCount == Machines[ep.Peer].KindCount
                            && (quarantinedMachines.Contains(mi) != quarantinedMachines.Contains(ep.Peer)))
                        {
                            quarantinedMachines.Add(mi);
                            quarantinedMachines.Add(ep.Peer);
                            grew = true;
                        }
                    }
                }
            }
        }

        // 5. Precompile per-pipe-direction O(K) tables for every non-skipped pipe.
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var tm = Machines[mi];
            var m = tm.Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                if (Skip.Contains((mi, k)))
                    continue;
                if (quarantinedMachines.Contains(mi))
                {
                    Skip.Add((mi, k));
                    continue;
                }
                var p = m.Pipes[k];
                var checkFwd = p.Use is not null || !p.Neg;
                var checkRev = p.Use is not null || p.Neg;

                var bad = false;
                if (checkFwd)
                {
                    var dir = CompilePipeDirection(Machines, mi, k, p.A, p.B, Gid);
                    if (!dir.Valid)
                    {
                        bad = true;
                        TypedRefusals.Add(new VesselTypedRefusal(mi, k, dir.Refusal, p.A, p.B));
                    }
                    else
                    {
                        _compiled[(mi, k, 1)] = dir;
                    }
                }
                if (checkRev)
                {
                    var dir = CompilePipeDirection(Machines, mi, k, p.B, p.A, Gid);
                    if (!dir.Valid)
                    {
                        bad = true;
                        TypedRefusals.Add(new VesselTypedRefusal(mi, k, dir.Refusal, p.B, p.A));
                    }
                    else
                    {
                        _compiled[(mi, k, -1)] = dir;
                    }
                }
                if (bad)
                    Skip.Add((mi, k));
            }
        }

        _orot = new int[Cells.Count];
        _irot = new int[Cells.Count];
        _krot = new int[Cells.Count];
    }

    internal static CompiledPipeDirection CompilePipeDirection(
        IReadOnlyList<VesselTypedMachine> machines,
        int mi,
        int pk,
        int srcLocal,
        int dstLocal,
        Dictionary<(int Mi, int Ci), int?>? gidMap = null)
    {
        var tm = machines[mi];
        var m = tm.Template;
        var pipe = m.Pipes[pk];
        var localMask = pk < tm.PipeMask.Count ? tm.PipeMask[pk] : tm.AllKindsMask;

        if (localMask <= 0 || (localMask & ~tm.AllKindsMask) != 0)
            return InvalidDir(VesselTypedRefusalKind.InvalidKindMask);

        if (!TryResolveEndpoint(machines, mi, srcLocal, gidMap, out var srcM, out var srcC, out var srcGid, out var phiSrc, out var srcIsCollapsed, out var srcRefusal))
            return InvalidDir(srcRefusal);
        if (!TryResolveEndpoint(machines, mi, dstLocal, gidMap, out var dstM, out var dstC, out var dstGid, out var phiDst, out var dstIsCollapsed, out var dstRefusal))
            return InvalidDir(dstRefusal);

        // If endpoints are unbound/dangling formal proxies, defer cleanly (Core Skip handles it, no typed refusal).
        if (srcM < 0 || dstM < 0)
            return new CompiledPipeDirection(true, VesselTypedRefusalKind.None, -1, -1, -1, -1, -1, -1, 0, [], false);

        var srcOwner = machines[srcM];
        var dstOwner = machines[dstM];

        // Rule B: never draw FROM a CollapseToBulk (K_m > 1 -> K_srcOwner == 1) proxy!
        if (srcIsCollapsed)
            return InvalidDir(VesselTypedRefusalKind.OneToManyRefused);

        // Vote 4bB: K >= 2 requires Cost == 1.
        if ((tm.KindCount >= 2 || srcOwner.KindCount >= 2 || dstOwner.KindCount >= 2) && pipe.Cost != 1)
            return InvalidDir(VesselTypedRefusalKind.UnsupportedTypedCost);

        var dstKindOf = new int[srcOwner.KindCount];
        Array.Fill(dstKindOf, -1);
        var srcEffectiveMask = 0;

        for (var km = 0; km < tm.KindCount; km++)
        {
            if (((localMask >> km) & 1) == 0)
                continue;
            var sk = phiSrc[km];
            var dk = phiDst[km];
            if (sk < 0 || sk >= srcOwner.KindCount || dk < 0 || dk >= dstOwner.KindCount)
                return InvalidDir(VesselTypedRefusalKind.UntranslatableKind);

            srcEffectiveMask |= 1 << sk;
            if (dstKindOf[sk] != -1 && dstKindOf[sk] != dk)
                return InvalidDir(VesselTypedRefusalKind.UntranslatableKind);
            dstKindOf[sk] = dk;
        }

        if (srcEffectiveMask == 0)
            return InvalidDir(VesselTypedRefusalKind.InvalidKindMask);

        // Fork 1 (3-0): Exterior '*' supply on K >= 2 MUST narrow to exactly 1 kind!
        if (srcOwner.Template.Cap[srcC] is null)
        {
            if ((tm.KindCount >= 2 || srcOwner.KindCount >= 2 || dstOwner.KindCount >= 2)
                && VesselTypedMachine.PopCount(srcEffectiveMask) != 1)
            {
                return InvalidDir(VesselTypedRefusalKind.AmbiguousExteriorSupply);
            }
        }

        var coarsened = dstIsCollapsed || (srcOwner.KindCount > 1 && dstOwner.KindCount == 1);
        return new CompiledPipeDirection(
            true, VesselTypedRefusalKind.None,
            srcGid, dstGid, srcM, srcC, dstM, dstC,
            srcEffectiveMask, dstKindOf, coarsened);

        static CompiledPipeDirection InvalidDir(VesselTypedRefusalKind r) =>
            new(false, r, -1, -1, -1, -1, -1, -1, 0, [], false);
    }

    private static bool TryResolveEndpoint(
        IReadOnlyList<VesselTypedMachine> machines,
        int mi,
        int localCell,
        Dictionary<(int Mi, int Ci), int?>? gidMap,
        out int ownerM,
        out int ownerC,
        out int gid,
        out int[] phi,
        out bool isCollapseToBulk,
        out VesselTypedRefusalKind refusal)
    {
        var tm = machines[mi];
        var m = tm.Template;
        ownerM = -1;
        ownerC = -1;
        gid = -1;
        phi = [];
        isCollapseToBulk = false;
        refusal = VesselTypedRefusalKind.None;

        if (!m.Proxy.TryGetValue(localCell, out var ep))
        {
            ownerM = mi;
            ownerC = localCell;
            gid = gidMap is not null && gidMap.TryGetValue((mi, localCell), out var g) && g is int gv ? gv : -1;
            phi = Enumerable.Range(0, tm.KindCount).ToArray();
            return true;
        }

        if (ep.Formal)
            return true; // unbound formal proxy (handled by Core Skip)

        if (ep.Peer < 0 || ep.Peer >= machines.Count || ep.Peer == mi)
            return true; // dangling proxy (handled by Core Skip)

        var peerTm = machines[ep.Peer];
        var peer = peerTm.Template;
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count
            || peer.Port[ep.Lane].Kind != VesselRefKind.Cell
            || peer.Proxy.ContainsKey(peer.Port[ep.Lane].Index))
        {
            return true; // dangling proxy (handled by Core Skip)
        }

        ownerM = ep.Peer;
        ownerC = peer.Port[ep.Lane].Index;
        gid = gidMap is not null && gidMap.TryGetValue((mi, localCell), out var pg) && pg is int pgv ? pgv : -1;

        var rawMap = tm.ProxyKindMaps.TryGetValue(localCell, out var explicitMap) ? explicitMap : null;
        if (!VesselTypedStitch.TryClassifyKindMap(tm.KindCount, peerTm.KindCount, rawMap, out var seamKind, out phi, out refusal))
            return false;

        isCollapseToBulk = seamKind == VesselTypedSeamKind.CollapseToBulk;
        return true;
    }

    private VesselTypedMachineState FreshState(int mi)
    {
        var tm = Machines[mi];
        var m = tm.Template;
        var scalar = m.FreshState();
        var vec = new int[m.Cap.Count][];
        for (var ci = 0; ci < m.Cap.Count; ci++)
        {
            if (m.Proxy.ContainsKey(ci) || m.Cap[ci] is null)
            {
                vec[ci] = new int[tm.KindCount];
                scalar.N[ci] = 0;
            }
            else
            {
                vec[ci] = (int[])tm.InitialVec[ci].Clone();
                var sum = 0;
                for (var k = 0; k < vec[ci].Length; k++)
                    sum += vec[ci][k];
                scalar.N[ci] = sum;
            }
        }
        return new VesselTypedMachineState(scalar, vec);
    }

    public void Init()
    {
        CurrentTick = 0;
        LastTick = null;
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            Machines[mi].State = FreshState(mi);
            Machines[mi].Jumps = 0;
        }
        for (var mi = 0; mi < Machines.Count; mi++)
            Judge(mi, Machines[mi].State!, null);
        Gather();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var gCount = Machines[mi].Template.Goals.Count;
            var st = Machines[mi].State!.Scalar;
            st.G = Enumerable.Repeat<int?>(0, gCount).ToArray();
            st.R = new int[gCount];
            st.S = new int[gCount];
            Judge(mi, Machines[mi].State!, null);
        }
    }

    public void Gather()
    {
        var snap = new int[Machines.Count][];
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            var st = Machines[mi].State!.Scalar;
            snap[mi] = new int[m.Port.Count];
            for (var j = 0; j < m.Port.Count; j++)
            {
                var r = m.Port[j];
                snap[mi][j] = r.Kind == VesselRefKind.Cell ? VesselWords.AllMask : m.Word(r, st);
            }
        }

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            var st = Machines[mi].State!.Scalar;
            for (var j = 0; j < m.Sockets.Count; j++)
            {
                var ep = m.Sockets[j];
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count || ep.Lane < 0 || ep.Lane >= snap[ep.Peer].Length)
                {
                    st.K[j] = VesselWords.AllMask;
                    continue;
                }
                var w = snap[ep.Peer][ep.Lane];
                st.K[j] = Machines[ep.Peer].Template.Orient == m.Orient ? w : VesselWords.Reorient(w);
            }
        }
    }

    internal void SampleSocket(int mi, int socketIdx)
    {
        if (mi < 0 || mi >= Machines.Count)
            return;
        var m = Machines[mi].Template;
        var st = Machines[mi].State?.Scalar;
        if (st is null || socketIdx < 0 || socketIdx >= m.Sockets.Count || socketIdx >= st.K.Length)
            return;
        var ep = m.Sockets[socketIdx];
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count)
        {
            st.K[socketIdx] = VesselWords.AllMask;
            return;
        }
        var peer = Machines[ep.Peer].Template;
        var peerSt = Machines[ep.Peer].State?.Scalar;
        if (peerSt is null || ep.Lane < 0 || ep.Lane >= peer.Port.Count)
        {
            st.K[socketIdx] = VesselWords.AllMask;
            return;
        }
        var r = peer.Port[ep.Lane];
        var w = r.Kind == VesselRefKind.Cell ? VesselWords.AllMask : peer.Word(r, peerSt);
        st.K[socketIdx] = peer.Orient == m.Orient ? w : VesselWords.Reorient(w);
    }

    public void Tick()
    {
        CurrentTick++;
        var tick = CurrentTick;

        // 1. Recruit spare pipes (VesselRuntime.cs:834-847)
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            var st = Machines[mi].State!.Scalar;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (p.Spare && !p.Active && !Skip.Contains((mi, k)) && p.Recruit is { Count: > 0 }
                    && p.Recruit.All(g => VesselWords.Holds(m.Word(g.Ref, st), g.Mask, g.Certain)))
                {
                    p.Active = true;
                }
            }
        }

        // 2. Open pipes (VesselRuntime.cs:849-869)
        var moves = new Dictionary<(int Mi, int K), (CompiledPipeDirection Dir, int Step)>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            var st = Machines[mi].State!.Scalar;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k)) || !m.Gated(p, st))
                    continue;
                var s = m.Step(p, st);
                if (s != 0 && _compiled.TryGetValue((mi, k, s), out var dir) && dir.Valid && dir.SrcGid >= 0 && dir.DstGid >= 0)
                {
                    moves[(mi, k)] = (dir, s);
                }
            }
        }

        var n0Vec = new int[Cells.Count][];
        var n0Tot = new int[Cells.Count];
        for (var g = 0; g < Cells.Count; g++)
        {
            n0Vec[g] = (int[])CountVec(g).Clone();
            n0Tot[g] = CountTotal(g);
        }

        // Unfiltered incidence list including gated-closed and step-0 active non-skipped pipes (VesselRuntime.cs:872-888)
        var inc = Enumerable.Range(0, Cells.Count).Select(_ => new List<(int Mi, int K)>()).ToArray();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k)))
                    continue;
                var ga = GlobalCell(mi, p.A);
                var gb = GlobalCell(mi, p.B);
                if (ga is not null)
                    inc[ga.Value].Add((mi, k));
                if (gb is not null && gb != ga)
                    inc[gb.Value].Add((mi, k));
            }
        }

        VesselPipe GetPipe((int Mi, int K) key) => Machines[key.Mi].Template.Pipes[key.K];

        // 3. Offer (per source cell, out-rotor + multi-kind-only _krot)
        var offerSeq = moves.Keys.ToDictionary(k => k, _ => new List<int>());
        var enforceQuantumCap = Machines.Any(m => m.KindCount >= 2);
        var totalQuantumWork = 0;
        var quantumWorkCapped = false;

        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var outs = new HashSet<(int Mi, int K)>(list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dir.SrcGid == g));
            if (outs.Count == 0)
                continue;

            if (CapOf(g) is null)
            {
                // Exterior '*' source: offer Width units of the unique compiled source kind (no _orot/_krot touch)
                foreach (var key in outs)
                {
                    var mv = moves[key];
                    var kind = VesselTypedMachine.FirstKind(mv.Dir.SrcEffectiveMask);
                    var w = GetPipe(key).Width;
                    var seq = offerSeq[key];
                    for (var u = 0; u < w; u++)
                    {
                        if (enforceQuantumCap && totalQuantumWork >= VesselTypedLimits.MaxQuantumWorkPerTick)
                        {
                            quantumWorkCapped = true;
                            break;
                        }
                        seq.Add(kind);
                        totalQuantumWork++;
                    }
                }
                continue;
            }

            var kindCount = n0Vec[g].Length;
            var left = (int[])n0Vec[g].Clone();
            var pPos = _orot[g] % list.Count;
            var kPos = kindCount > 0 ? _krot[g] % kindCount : 0;

            while (true)
            {
                int? hitPipe = null;
                var hitKind = -1;
                var hitIsMultiKind = false;

                for (var d = 0; d < list.Count; d++)
                {
                    var idx = (pPos + d) % list.Count;
                    var key = list[idx];
                    if (!outs.Contains(key))
                        continue;
                    var pipe = GetPipe(key);
                    if (offerSeq[key].Count >= pipe.Width)
                        continue;

                    var mask = moves[key].Dir.SrcEffectiveMask;
                    if (VesselTypedMachine.PopCount(mask) == 1)
                    {
                        // Vote 2A: single-kind pipe neither reads nor advances _krot!
                        var k = VesselTypedMachine.FirstKind(mask);
                        if (left[k] >= pipe.Cost)
                        {
                            hitPipe = idx;
                            hitKind = k;
                            hitIsMultiKind = false;
                            break;
                        }
                    }
                    else
                    {
                        // Multi-kind pipe scans cyclically from kPos and advances kPos on reservation
                        for (var kd = 0; kd < kindCount; kd++)
                        {
                            var k = (kPos + kd) % kindCount;
                            if (((mask >> k) & 1) != 0 && left[k] >= pipe.Cost)
                            {
                                hitPipe = idx;
                                hitKind = k;
                                hitIsMultiKind = true;
                                break;
                            }
                        }
                        if (hitPipe is not null)
                            break;
                    }
                }

                if (hitPipe is null)
                    break;

                // Check quantum cap ONLY when an actual eligible offer remains (prevents false cap at exact limit!)
                if (enforceQuantumCap && totalQuantumWork >= VesselTypedLimits.MaxQuantumWorkPerTick)
                {
                    quantumWorkCapped = true;
                    break;
                }

                var chosen = list[hitPipe.Value];
                offerSeq[chosen].Add(hitKind);
                left[hitKind] -= GetPipe(chosen).Cost;
                pPos = (hitPipe.Value + 1) % list.Count;
                if (hitIsMultiKind)
                    kPos = (hitKind + 1) % kindCount;
                totalQuantumWork++;
            }

            _orot[g] = pPos;
            _krot[g] = kPos;
        }

        // 4. Accept (per target cell, ONE shared destination room budget + exact Core _irot)
        var acc = moves.Keys.ToDictionary(k => k, _ => 0);
        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var ins = list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dir.DstGid == g).ToList();
            if (ins.Count == 0)
                continue;

            var cap = CapOf(g);
            if (cap is null)
            {
                foreach (var key in ins)
                    acc[key] = offerSeq[key].Count;
                continue;
            }

            var room = cap.Value - n0Tot[g];
            var pos = _irot[g] % list.Count;
            var want = ins.ToDictionary(key => key, key => offerSeq[key].Count);
            while (room > 0)
            {
                int? hit = null;
                for (var d = 0; d < list.Count; d++)
                {
                    var idx = (pos + d) % list.Count;
                    var key = list[idx];
                    if (want.TryGetValue(key, out var w) && w > 0)
                    {
                        hit = idx;
                        break;
                    }
                }
                if (hit is null)
                    break;
                var chosen = list[hit.Value];
                want[chosen]--;
                acc[chosen]++;
                room--;
                pos = (hit.Value + 1) % list.Count;
            }
            _irot[g] = pos;
        }

        // 5. Move, per-kind + total conservation, and typed transfer ledger
        var n1Vec = new int[Cells.Count][];
        for (var g = 0; g < Cells.Count; g++)
            n1Vec[g] = (int[])n0Vec[g].Clone();

        var expectTotal = 0;
        var expectCellKindDelta = new int[Cells.Count][];
        for (var g = 0; g < Cells.Count; g++)
            expectCellKindDelta[g] = new int[n0Vec[g].Length];

        var tickTransfers = new List<VesselTypedAcceptedTransfer>();
        var acceptedIntoCellByKind = new Dictionary<int, int[]>();

        foreach (var (key, mv) in moves)
        {
            var count = acc[key];
            if (count == 0)
                continue;

            var pipe = GetPipe(key);
            var seq = offerSeq[key];
            var srcIsFin = CapOf(mv.Dir.SrcGid) is not null;
            var dstIsFin = CapOf(mv.Dir.DstGid) is not null;

            // Aggregate per (srcLocalKind, dstLocalKind) for clean typed transfer records
            var perKindCounts = new Dictionary<(int Sk, int Dk), int>();

            for (var u = 0; u < count; u++)
            {
                var sk = seq[u];
                var dk = mv.Dir.DstKindOf[sk];
                if (srcIsFin)
                {
                    n1Vec[mv.Dir.SrcGid][sk] -= pipe.Cost;
                    expectCellKindDelta[mv.Dir.SrcGid][sk] -= pipe.Cost;
                    expectTotal -= pipe.Cost;
                }
                if (dstIsFin)
                {
                    n1Vec[mv.Dir.DstGid][dk] += 1;
                    expectCellKindDelta[mv.Dir.DstGid][dk] += 1;
                    expectTotal += 1;

                    if (!acceptedIntoCellByKind.TryGetValue(mv.Dir.DstGid, out var arr))
                        acceptedIntoCellByKind[mv.Dir.DstGid] = arr = new int[n1Vec[mv.Dir.DstGid].Length];
                    arr[dk]++;
                }
                perKindCounts[(sk, dk)] = perKindCounts.GetValueOrDefault((sk, dk)) + 1;
            }

            foreach (var ((sk, dk), amt) in perKindCounts.OrderBy(kv => kv.Key.Sk).ThenBy(kv => kv.Key.Dk))
            {
                tickTransfers.Add(new VesselTypedAcceptedTransfer(
                    tick, key.Mi, key.K,
                    mv.Dir.SrcOwnerMachine, mv.Dir.SrcOwnerCell, sk,
                    mv.Dir.DstOwnerMachine, mv.Dir.DstOwnerCell, dk,
                    amt * mv.Step, amt, mv.Dir.Coarsened));
            }
        }

        // Verify per-kind non-negativity, shared capacity, total conservation, AND non-tautological bijection-class conservation
        var finSum0 = 0;
        var finSum1 = 0;
        var n1Tot = new int[Cells.Count];
        for (var g = 0; g < Cells.Count; g++)
        {
            var cap = CapOf(g);
            if (cap is null)
                continue;
            var s1 = 0;
            for (var k = 0; k < n1Vec[g].Length; k++)
            {
                if (n1Vec[g][k] < 0)
                    throw new InvalidOperationException($"Per-kind non-negativity violated at global cell {g} kind {k}: {n1Vec[g][k]}.");
                s1 += n1Vec[g][k];
            }
            if (s1 > cap.Value)
                throw new InvalidOperationException($"Shared capacity invariant violated at global cell {g}: {s1} > {cap.Value}.");
            n1Tot[g] = s1;
            finSum0 += n0Tot[g];
            finSum1 += s1;
        }
        if (finSum1 - finSum0 != expectTotal)
            throw new InvalidOperationException($"Total accounting invariant violated: delta {finSum1 - finSum0} != expected {expectTotal}.");

        VerifyBijectionClassConservation(n0Vec, n1Vec, tickTransfers);

        foreach (var key in moves.Keys)
        {
            if (acc[key] < 0 || acc[key] > offerSeq[key].Count)
                throw new InvalidOperationException("Offered = accepted + refused invariant violated.");
        }

        // Build new state per machine (VesselRuntime.cs:1015-1046)
        var prevs = new List<VesselTypedMachineState>(Machines.Count);
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var tm = Machines[mi];
            var m = tm.Template;
            var prev = tm.State!;
            var pCount = m.Pipes.Count;
            var nScalar = prev.Scalar.Clone();
            var nVec = new int[m.Cap.Count][];
            nScalar.N = new int[m.Cap.Count];

            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (!m.Proxy.ContainsKey(ci))
                {
                    var g = GlobalCell(mi, ci)!.Value;
                    nVec[ci] = (int[])n1Vec[g].Clone();
                    nScalar.N[ci] = n1Tot[g];
                }
                else
                {
                    nVec[ci] = new int[tm.KindCount];
                    nScalar.N[ci] = 0;
                }
            }

            nScalar.F = new int[pCount];
            nScalar.T = new int[pCount];
            nScalar.B = new int[pCount];
            nScalar.D = new int[pCount];
            for (var k = 0; k < pCount; k++)
            {
                var key = (mi, k);
                var hasMove = moves.TryGetValue(key, out var mv);
                var a = hasMove ? acc[key] : 0;
                var o = hasMove ? offerSeq[key].Count : 0;
                var sg = hasMove ? mv.Step : 0;
                nScalar.F[k] = a * sg;
                nScalar.T[k] = prev.Scalar.T[k] + a * sg;
                nScalar.B[k] = o - a;
                nScalar.D[k] = hasMove && CapOf(mv.Dir.SrcGid) is not null ? m.Pipes[k].Width - o : 0;
            }

            prevs.Add(prev);
            tm.State = new VesselTypedMachineState(nScalar, nVec);
        }

        LastTick = new TypedTickTelemetry(
            tickTransfers,
            offerSeq.ToDictionary(kv => kv.Key, kv => kv.Value.Count),
            acc,
            acceptedIntoCellByKind,
            quantumWorkCapped);

        // 6. Native Judge on settled state
        for (var mi = 0; mi < Machines.Count; mi++)
            Judge(mi, Machines[mi].State!, prevs[mi]);

        // 7. Gather sockets for next tick
        Gather();
    }

    // ---- Native Judge, Atom, Exits, PathSide, Narrow, Gap (exact Core parity + n<c>#<k>) ----

    internal void RefreshMark(int mi, int k)
    {
        var tm = Machines[mi];
        if (tm.State is null || k < 0 || k >= tm.Template.Marks.Count || k >= tm.State.Scalar.L.Length)
            return;
        tm.State.Scalar.L[k] = Side(mi, k, tm.Template.Marks[k], tm.State, null);
    }

    internal void RefreshJoins(int mi)
    {
        var tm = Machines[mi];
        if (tm.State is null)
            return;
        Narrow(mi, tm.State.Scalar);
    }

    internal int? ReadLocalKindCount(int mi, int localCell, int localKind)
    {
        var tm = Machines[mi];
        var m = tm.Template;
        if (localCell < 0 || localCell >= m.Cap.Count || localKind < 0 || localKind >= tm.KindCount)
            return null;
        var g = GlobalCell(mi, localCell);
        if (g is null || CapOf(g.Value) is null)
            return null;

        if (!m.Proxy.TryGetValue(localCell, out var ep))
            return CountVec(g.Value)[localKind];

        if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count)
            return null;

        var peerTm = Machines[ep.Peer];
        // CollapseToBulk proxy cannot read a finer kind from K=1 owner => honest unknown (null -> AllMask)
        if (tm.KindCount > 1 && peerTm.KindCount == 1)
            return null;

        var map = tm.ProxyKindMaps.TryGetValue(localCell, out var explicitMap)
            ? explicitMap
            : Enumerable.Range(0, tm.KindCount).ToArray();
        if (localKind >= map.Length)
            return null;
        var ownerK = map[localKind];
        var vec = CountVec(g.Value);
        return ownerK >= 0 && ownerK < vec.Length ? vec[ownerK] : null;
    }

    private int Exits(int mi, int cellIdx, VesselMachineState st, bool pay)
    {
        var tm = Machines[mi];
        var m = tm.Template;
        var k = 0;
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            var s = m.Step(p, st);
            if (!p.Active || s == 0 || !m.Gated(p, st) || Skip.Contains((mi, pk)))
                continue;
            var (src, dst) = VesselMachine.Ends(p, s);
            if (src != cellIdx)
                continue;

            var dstG = GlobalCell(mi, dst);
            var dstCap = dstG is not null ? CapOf(dstG.Value) : null;
            var dstRoomOk = dstG is not null && (dstCap is null || (dstCap.Value - CountTotal(dstG.Value)) >= 1);
            if (!dstRoomOk)
                continue;

            if (!pay)
            {
                k++;
                continue;
            }

            var srcG = GlobalCell(mi, src);
            var srcCap = srcG is not null ? CapOf(srcG.Value) : null;
            bool srcCanPay;
            if (srcG is null)
            {
                srcCanPay = false;
            }
            else if (srcCap is null)
            {
                srcCanPay = true;
            }
            else if (tm.KindCount == 1 && Machines[Cells[srcG.Value].Mi].KindCount == 1)
            {
                srcCanPay = CountTotal(srcG.Value) >= p.Cost;
            }
            else if (_compiled.TryGetValue((mi, pk, s), out var dir) && dir.Valid)
            {
                // Audit Codex M: selective payability checks admitted kinds against source vector
                var vec = CountVec(srcG.Value);
                srcCanPay = false;
                for (var sk = 0; sk < vec.Length; sk++)
                {
                    if (((dir.SrcEffectiveMask >> sk) & 1) != 0 && vec[sk] >= p.Cost)
                    {
                        srcCanPay = true;
                        break;
                    }
                }
            }
            else
            {
                srcCanPay = false;
            }
            if (srcCanPay)
                k++;
        }
        return k;
    }

    private void VerifyBijectionClassConservation(
        int[][] n0Vec,
        int[][] n1Vec,
        List<VesselTypedAcceptedTransfer> tickTransfers)
    {
        var offsets = new int[Machines.Count];
        var totalNodes = 0;
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            offsets[mi] = totalNodes;
            totalNodes += Machines[mi].KindCount;
        }
        var parent = Enumerable.Range(0, totalNodes).ToArray();
        int Find(int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }
            return x;
        }
        void Union(int a, int b)
        {
            var ra = Find(a);
            var rb = Find(b);
            if (ra != rb) parent[ra] = rb;
        }

        // Union across bijective seams only (never CollapseToBulk)
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var tm = Machines[mi];
            foreach (var (ci, ep) in tm.Template.Proxy)
            {
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count) continue;
                var peer = Machines[ep.Peer];
                if (tm.KindCount != peer.KindCount) continue;
                var rawMap = tm.ProxyKindMaps.TryGetValue(ci, out var em) ? em : null;
                if (!VesselTypedStitch.TryClassifyKindMap(tm.KindCount, peer.KindCount, rawMap, out var sk, out var map, out _)
                    || sk != VesselTypedSeamKind.Bijection)
                    continue;
                for (var k = 0; k < tm.KindCount; k++)
                    Union(offsets[mi] + k, offsets[ep.Peer] + map[k]);
            }
        }

        var actualDelta = new int[totalNodes];
        for (var g = 0; g < Cells.Count; g++)
        {
            if (CapOf(g) is null) continue;
            var (mi, _) = Cells[g];
            for (var k = 0; k < n0Vec[g].Length; k++)
                actualDelta[Find(offsets[mi] + k)] += n1Vec[g][k] - n0Vec[g][k];
        }

        // Independent ledger from transfers: exterior in, exterior out, coarsened boundary exits/entries, and K=1 Cost>1 debit loss
        var ledgerDelta = new int[totalNodes];
        foreach (var tr in tickTransfers)
        {
            var srcG = GlobalCell(tr.SrcOwnerMachine, tr.SrcOwnerCell);
            var dstG = GlobalCell(tr.DstOwnerMachine, tr.DstOwnerCell);
            var srcFin = srcG is not null && CapOf(srcG.Value) is not null;
            var dstFin = dstG is not null && CapOf(dstG.Value) is not null;
            var cost = Machines[tr.PipeMachine].Template.Pipes[tr.Pipe].Cost;
            var srcCls = Find(offsets[tr.SrcOwnerMachine] + tr.SrcLocalKind);
            var dstCls = Find(offsets[tr.DstOwnerMachine] + tr.DstLocalKind);

            if (!srcFin && dstFin)
                ledgerDelta[dstCls] += tr.Amount; // exterior inflow
            else if (srcFin && !dstFin)
                ledgerDelta[srcCls] -= tr.Amount * cost; // exterior outflow
            else if (srcFin && dstFin)
            {
                if (srcCls != dstCls)
                {
                    // Coarsening boundary (CollapseToBulk) or cross-class exit/entry
                    ledgerDelta[srcCls] -= tr.Amount * cost;
                    ledgerDelta[dstCls] += tr.Amount;
                }
                else if (cost > 1)
                {
                    // K=1 non-conserving Cost > 1 debit
                    ledgerDelta[srcCls] -= tr.Amount * (cost - 1);
                }
            }
        }

        for (var node = 0; node < totalNodes; node++)
        {
            if (Find(node) == node && actualDelta[node] != ledgerDelta[node])
                throw new InvalidOperationException($"Bijection-class conservation violated for class {node}: actual {actualDelta[node]} != ledger {ledgerDelta[node]}.");
        }
    }

    private int? Atom(int mi, string atom, VesselTypedMachineState st)
    {
        var m = Machines[mi].Template;
        var kind = atom[0];
        var i = int.Parse(atom[1..]);
        switch (kind)
        {
            case 'n':
            {
                var g = GlobalCell(mi, i);
                return g is null || CapOf(g.Value) is null ? null : CountTotal(g.Value);
            }
            case 'm':
            {
                var g = GlobalCell(mi, i);
                if (g is null) return null;
                var cap = CapOf(g.Value);
                return cap is null ? null : cap.Value - CountTotal(g.Value);
            }
            case 'p':
            {
                var sum = 0;
                foreach (var c in m.PinGroup(i))
                {
                    var g = GlobalCell(mi, c);
                    if (g is null || CapOf(g.Value) is null)
                        return null;
                    sum += CountTotal(g.Value);
                }
                return sum;
            }
            case 'o': return Exits(mi, i, st.Scalar, pay: false);
            case 'q': return Exits(mi, i, st.Scalar, pay: true);
            case 'f': return st.Scalar.F[i];
            case 't': return st.Scalar.T[i];
            case 'b': return st.Scalar.B[i];
            case 'd': return st.Scalar.D[i];
            case 'g': return st.Scalar.G[i];
            case 'r': return st.Scalar.R[i];
            case 's': return st.Scalar.S[i];
            default:
                throw new FormatException($"Unknown atom '{atom}'.");
        }
    }

    private int? PathSide(int mi, VesselMark mk)
    {
        var m = Machines[mi].Template;
        var k = mk.PathCell!.Value;
        var order = m.Pipes.Where(p => p.Active && !p.Spare).Select(p => (p.A, p.B)).ToList();
        var links = m.Pipes.Where(p => p.Active || p.Spare).Select(p => (p.A, p.B)).ToList();

        var scope = new HashSet<int> { k };
        var grew = true;
        while (grew)
        {
            grew = false;
            foreach (var (a, b) in links)
            {
                if (scope.Contains(a) != scope.Contains(b))
                {
                    scope.Add(a);
                    scope.Add(b);
                    grew = true;
                }
            }
        }

        var reach = scope.ToDictionary(c => c, c => new HashSet<int> { c });
        for (var iter = 0; iter < scope.Count; iter++)
        {
            foreach (var (a, b) in order)
            {
                foreach (var c in scope)
                {
                    if (reach[c].Contains(a))
                        reach[c].Add(b);
                }
            }
        }

        foreach (var a in scope)
        {
            foreach (var b in scope)
            {
                if (a != b && reach[a].Contains(b) && reach[b].Contains(a))
                    return null;
            }
        }

        var held = new List<int>();
        foreach (var c in scope)
        {
            var g = GlobalCell(mi, c);
            if (g is not null && CapOf(g.Value) is not null && CountTotal(g.Value) > 0)
                held.Add(c);
        }
        if (held.Count == 0)
            return null;

        var sides = new HashSet<int?>();
        foreach (var c in held)
        {
            if (c == k) sides.Add(0);
            else if (reach[c].Contains(k)) sides.Add(-1);
            else if (reach[k].Contains(c)) sides.Add(1);
            else sides.Add(null);
        }

        if (sides.Contains(null))
            return null;
        if (sides.Contains(0))
            return 0;
        return sides.Count == 1 ? sides.First() : null;
    }

    private (int X, int M, int H)? Coarse(int mi, int markIdx, VesselMark mk, VesselTypedMachineState st)
    {
        if (mk.Kind == VesselMarkKind.Open)
            return null;
        if (mk.Kind == VesselMarkKind.Path)
        {
            var s = PathSide(mi, mk);
            return s is null ? null : (s.Value, 0, 0);
        }

        var hasSpec = Machines[mi].TypedMarks.TryGetValue(markIdx, out var spec);
        var x = hasSpec && spec.AtomKind is int ak && spec.AtomCell is int ac
            ? ReadLocalKindCount(mi, ac, ak)
            : Atom(mi, mk.Atom!, st);
        var mv = hasSpec && spec.ThresholdKind is int tk && spec.ThresholdCell is int tc
            ? ReadLocalKindCount(mi, tc, tk)
            : (mk.MarkAtom is not null ? Atom(mi, mk.MarkAtom, st) : mk.MarkInt);

        return x is null || mv is null ? null : (x.Value, mv.Value, mk.Resolution);
    }

    private int Side(int mi, int markIdx, VesselMark mk, VesselTypedMachineState st, int? prev)
    {
        if (mk.Kind == VesselMarkKind.Open)
            return mk.Support;

        var c = Coarse(mi, markIdx, mk, st);
        if (c is null)
            return VesselWords.AllMask;

        var (x, mv, h) = c.Value;
        var pw = prev is null ? null : VesselWords.Single(prev.Value);
        int w;
        if (x < mv - h)
        {
            w = VesselWords.Before;
        }
        else if (x > mv + h)
        {
            w = VesselWords.After;
        }
        else if (pw is null)
        {
            if (x != mv)
                return VesselWords.Bit(x > mv ? VesselWords.AtFromAfter : VesselWords.AtFromBefore);
            return mk.Edge is not null
                ? VesselWords.Bit(mk.Edge.Value)
                : VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore);
        }
        else
        {
            w = pw.Value & 2;
        }

        if (pw is not null && (w & 1) != 0 && (pw.Value & 1) != 0 && w != pw.Value)
            Machines[mi].Jumps++;

        return VesselWords.Bit(w);
    }

    private void Narrow(int mi, VesselMachineState st)
    {
        var m = Machines[mi].Template;
        var writable = new HashSet<int>();
        for (var k = 0; k < m.Marks.Count; k++)
        {
            if (m.Marks[k].Kind == VesselMarkKind.Open)
                writable.Add(k);
        }

        st.A = Enumerable.Repeat(1, m.Joins.Count).ToArray();
        var changed = true;
        while (changed)
        {
            changed = false;
            for (var j = 0; j < m.Joins.Count; j++)
            {
                var join = m.Joins[j];
                var sup0 = m.Word(join.R0, st);
                var sup1 = m.Word(join.R1, st);
                var sup2 = m.Word(join.R2, st);

                var m0 = 0;
                var m1 = 0;
                var m2 = 0;
                var any = false;

                foreach (var a in VesselWords.Words(sup0))
                {
                    foreach (var b in VesselWords.Words(sup1))
                    {
                        foreach (var c in VesselWords.Words(sup2))
                        {
                            if (!VesselWords.Agree(a, b, c, join.Threshold))
                                continue;
                            any = true;
                            m0 |= VesselWords.Bit(a);
                            m1 |= VesselWords.Bit(b);
                            m2 |= VesselWords.Bit(c);
                        }
                    }
                }

                st.A[j] = any ? 1 : 0;
                int[] masks = [m0, m1, m2];
                for (var role = 0; role < 3; role++)
                {
                    var r = join[role];
                    if (r.Kind == VesselRefKind.Landmark && writable.Contains(r.Index))
                    {
                        if (masks[role] != st.L[r.Index])
                        {
                            st.L[r.Index] = masks[role];
                            changed = true;
                        }
                    }
                }
            }
        }
    }

    private (int? Dist, int Sign) Gap(int mi, int goalIdx, VesselTypedMachineState st)
    {
        var m = Machines[mi].Template;
        var goal = m.Goals[goalIdx];
        var sup = m.Word(goal.Ref, st.Scalar);
        var c = goal.Ref.Kind == VesselRefKind.Landmark
            ? Coarse(mi, goal.Ref.Index, m.Marks[goal.Ref.Index], st)
            : null;
        var w = VesselWords.Single(sup);

        if (w is null || c is null)
        {
            if (VesselWords.Holds(sup, goal.Want, certain: true)) return (0, 0);
            if (!VesselWords.Holds(sup, goal.Want, certain: false)) return (1, 0);
            return (null, 0);
        }

        if ((VesselWords.Bit(w.Value) & goal.Want) != 0)
            return (0, 0);

        long x = c.Value.X, mv = c.Value.M, h = c.Value.H;
        (long Dist, int Sign)? best = null;
        var order = VesselWords.Order;
        foreach (var v in order)
        {
            if ((VesselWords.Bit(v) & goal.Want) == 0)
                continue;

            long d;
            int sg;
            if (v == VesselWords.Before)
            {
                d = x - (mv - h - 1);
                if (d < 0) d = 0;
                sg = -1;
            }
            else if (v == VesselWords.After)
            {
                d = (mv + h + 1) - x;
                if (d < 0) d = 0;
                sg = 1;
            }
            else if (v == VesselWords.AtFromBefore)
            {
                if (x < mv - h) { d = (mv - h) - x; sg = 1; }
                else { d = x - (mv - h - 1) + 1; sg = -1; }
            }
            else
            {
                if (x > mv + h) { d = x - (mv + h); sg = -1; }
                else { d = (mv + h + 1) - x + 1; sg = 1; }
            }

            if (best is null || d < best.Value.Dist)
                best = (d, sg);
        }

        if (best is null)
            return (null, 0);
        var clamped = best.Value.Dist > int.MaxValue ? int.MaxValue : (int)best.Value.Dist;
        return (clamped, best.Value.Sign);
    }

    private void Judge(int mi, VesselTypedMachineState st, VesselTypedMachineState? prev)
    {
        var m = Machines[mi].Template;
        var sc = st.Scalar;
        var old = prev is not null ? prev.Scalar.L.Select(x => (int?)x).ToArray() : new int?[m.Marks.Count];
        sc.L = prev is not null ? [.. prev.Scalar.L] : Enumerable.Repeat(VesselWords.AllMask, m.Marks.Count).ToArray();

        for (var layer = 0; layer <= 1; layer++)
        {
            for (var k = 0; k < m.Marks.Count; k++)
            {
                if (m.Marks[k].Stratum() == layer)
                    sc.L[k] = Side(mi, k, m.Marks[k], st, old[k]);
            }
        }

        Narrow(mi, sc);

        for (var j = 0; j < m.Goals.Count; j++)
        {
            var (d, sg) = Gap(mi, j, st);
            var pe = prev is not null ? VesselWords.Single(prev.Scalar.GWord[j]) : null;
            sc.G[j] = d;
            if (d is null)
            {
                sc.GWord[j] = VesselWords.AllMask;
                continue;
            }

            sc.S[j] += d.Value;
            sc.R[j] = d.Value > 0 ? sc.R[j] + 1 : 0;
            if (d.Value == 0)
            {
                sc.GWord[j] = pe is not null
                    ? VesselWords.Bit(pe.Value & 2)
                    : VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore);
            }
            else if (sg != 0)
            {
                sc.GWord[j] = VesselWords.Bit(sg > 0 ? VesselWords.After : VesselWords.Before);
            }
            else
            {
                sc.GWord[j] = VesselWords.Bit(VesselWords.After) | VesselWords.Bit(VesselWords.Before);
            }
        }

        for (var k = 0; k < m.Marks.Count; k++)
        {
            if (m.Marks[k].Stratum() == 2)
                sc.L[k] = Side(mi, k, m.Marks[k], st, old[k]);
        }
    }
}
