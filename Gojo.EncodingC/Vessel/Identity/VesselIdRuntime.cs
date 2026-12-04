using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>One accepted unit-level identity transfer recording exact before/after IDs,
/// source/destination owner-local kinds, destination arrival ordinal, and whether identity was erased.</summary>
public readonly record struct VesselIdTransfer(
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
    int SrcParcelId,
    int DstParcelId,
    int ArrivalOrdinal,
    bool Coarsened,
    bool IdErased,
    int ExitOrdinal = 0);

/// <summary>Identity-specific pressure witness kinds (strictly separate from Core <see cref="VesselPressureKind"/>).</summary>
public enum VesselIdPressureKind
{
    HeadBlocked,
    OrderHeld,
    BlockedByOrder,
    IdentityErased
}

/// <summary>One identity pressure witness emitted by <see cref="VesselIdWorld"/>.</summary>
public readonly record struct VesselIdPressureDetail(
    int Tick,
    int Machine,
    int? Pipe,
    VesselIdPressureKind Kind,
    int? OwnerMachine,
    int? OwnerCell,
    int? BlockingParcelId,
    int? BlockingKind,
    int? WantedKindMask);

/// <summary>Per-tick telemetry retained by <see cref="VesselIdWorld"/> for zero-heuristic pressure sampling.</summary>
internal sealed record IdTickTelemetry(
    IReadOnlyList<VesselIdTransfer> UnitTransfers,
    IReadOnlyList<VesselTypedAcceptedTransfer> AggregatedTypedTransfers,
    IReadOnlyList<VesselIdPressureDetail> IdentityDetails,
    IReadOnlyDictionary<int, int[]> AcceptedIntoCellByKind,
    bool QuantumWorkCapped);

/// <summary>Standalone incubated W-identity world executor (Vote 1B: frozen M3a Typed/ stays untouched as oracle).
/// Ported verbatim from <see cref="VesselTypedWorld"/> for Bag cells, extended with:
/// (1) single winning mouth per ordered owner per tick offering a maximal contiguous admissible head prefix up to Width (Vote 2A),
/// (2) unit-by-unit <c>_irot</c> arrival order into Fifo/Lifo cells (Fork 3),
/// (3) explicit positive root IDs + anonymous <c>Id=0</c> runtime tokens (Vote 3A),
/// (4) owner-keyed parcel queues across <c>Reresolve()</c> (Claude T1),
/// (5) 4 non-tautological bridge conservation invariants verified every tick.</summary>
public sealed class VesselIdWorld
{
    public List<VesselIdMachine> Machines { get; }
    public List<(int Mi, int Ci)> Cells { get; } = [];
    public Dictionary<(int Mi, int Ci), int?> Gid { get; } = [];
    public HashSet<(int Mi, int PipeIdx)> Skip { get; } = [];
    public List<VesselIdRefusal> IdRefusals { get; } = [];
    public List<VesselTypedRefusal> TypedRefusals { get; } = [];
    public int CoreRefusedCount { get; private set; }
    public int CoreUnboundCount { get; private set; }
    public int CurrentTick { get; private set; }
    internal IdTickTelemetry? LastTick { get; private set; }

    private int[] _orot = [];
    private int[] _irot = [];
    private int[] _krot = [];
    private readonly Dictionary<(int Mi, int Pipe, int Step), CompiledPipeDirection> _compiled = [];

    public VesselIdWorld(List<VesselIdMachine> machines)
    {
        Machines = machines;
        Resolve();
    }

    internal int? GlobalCell(int mi, int localCell) =>
        Gid.TryGetValue((mi, localCell), out var g) ? g : null;

    internal int CountTotal(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].State!.Typed.Scalar.N[ci];
    }

    internal int[] CountVec(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].State!.Typed.Vec[ci];
    }

    internal int? CapOf(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].Typed.Template.Cap[ci];
    }

    internal VesselCellDiscipline DisciplineOf(int g)
    {
        var (mi, ci) = Cells[g];
        var im = Machines[mi];
        return ci < im.CellDisciplines.Count ? im.CellDisciplines[ci] : VesselCellDiscipline.Bag;
    }

    internal List<VesselParcel> ParcelsOf(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].State!.Parcels[ci];
    }

    /// <summary>Re-resolves cells, proxies, takers, and compiled pipe tables after a live structural edit,
    /// preserving surviving owner-cell rotors (<c>_orot</c>, <c>_irot</c>, <c>_krot</c>) by stable <c>(Mi, Ci)</c>.
    /// Live parcel lists live directly on <c>Machines[mi].State.Parcels[ci]</c> (owner-keyed, never gid-keyed!).</summary>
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
        IdRefusals.Clear();
        TypedRefusals.Clear();
        _compiled.Clear();
        CoreRefusedCount = 0;
        CoreUnboundCount = 0;

        var typedMachines = Machines.Select(m => m.Typed).ToList();

        // 1. Owned cells in machine-major, cell-minor order
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (!m.Proxy.ContainsKey(ci))
                {
                    Gid[(mi, ci)] = Cells.Count;
                    Cells.Add((mi, ci));
                }
            }
        }

        // 2. Proxies directly to owned exported cells
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            foreach (var (ci, ep) in m.Proxy)
            {
                if (ep.Formal)
                {
                    Gid[(mi, ci)] = null;
                    CoreUnboundCount++;
                    continue;
                }
                var pm = ep.Peer >= 0 && ep.Peer < Machines.Count ? Machines[ep.Peer].Typed.Template : null;
                var ok = pm is not null
                    && ep.Peer != mi
                    && ep.Lane >= 0 && ep.Lane < pm.Port.Count
                    && pm.Port[ep.Lane].Kind == VesselRefKind.Cell
                    && pm.Port[ep.Lane].Index >= 0
                    && pm.Port[ep.Lane].Index < pm.Cap.Count
                    && !pm.Proxy.ContainsKey(pm.Port[ep.Lane].Index)
                    && Gid.TryGetValue((ep.Peer, pm.Port[ep.Lane].Index), out var rg)
                    && rg is not null;

                if (ok)
                    Gid[(mi, ci)] = Gid[(ep.Peer, pm!.Port[ep.Lane].Index)];
                else
                {
                    Gid[(mi, ci)] = null;
                    CoreRefusedCount++;
                }
            }
        }

        // 3. One-taker pass
        var takers = new Dictionary<int, List<(int Mi, int PipeIdx)>>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                for (var endIdx = 0; endIdx < 2; endIdx++)
                {
                    var c = endIdx == 0 ? p.A : p.B;
                    if (!m.Proxy.ContainsKey(c)) continue;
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
            for (var j = 0; j < Machines[mi].Typed.Template.Sockets.Count; j++)
            {
                if (Machines[mi].Typed.Template.Sockets[j].Formal)
                    CoreUnboundCount++;
            }
        }

        // 4. Local + identity + bijection-cycle validation & quarantine
        var quarantinedMachines = new HashSet<int>();
        var worldIdIssues = VesselIdMachine.ValidateWorld(Machines);
        if (worldIdIssues.Count > 0)
        {
            IdRefusals.AddRange(worldIdIssues);
            var hasWorldWideDuplicate = false;
            foreach (var wi in worldIdIssues)
            {
                if (wi.Kind == VesselIdRefusalKind.TypedRefusal)
                    TypedRefusals.Add(new VesselTypedRefusal(wi.Machine, wi.SlotOrPipe, wi.TypedKind, wi.DetailA, wi.DetailB));
                if (wi.Kind == VesselIdRefusalKind.DuplicateParcelId)
                    hasWorldWideDuplicate = true;
                if (wi.Machine is int wmi)
                    quarantinedMachines.Add(wmi);
            }
            if (hasWorldWideDuplicate)
                for (var mi = 0; mi < Machines.Count; mi++)
                    quarantinedMachines.Add(mi);
        }

        var cycleIssues = VesselTypedStitch.CheckBijectionCycles(typedMachines);
        if (cycleIssues.Count > 0)
        {
            TypedRefusals.AddRange(cycleIssues);
            foreach (var ci in cycleIssues)
            {
                IdRefusals.Add(new VesselIdRefusal(ci.Machine, ci.SlotOrPipe, VesselIdRefusalKind.TypedRefusal, ci.Kind, ci.DetailA, ci.DetailB));
                if (ci.Machine is int cmi) quarantinedMachines.Add(cmi);
            }
            var grew = true;
            while (grew)
            {
                grew = false;
                for (var mi = 0; mi < Machines.Count; mi++)
                {
                    foreach (var (_, ep) in Machines[mi].Typed.Template.Proxy)
                    {
                        if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count) continue;
                        if (Machines[mi].Typed.KindCount == Machines[ep.Peer].Typed.KindCount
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

        // 5. Precompile per-pipe-direction O(K) tables via M3a's internal VesselTypedWorld.CompilePipeDirection
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var tm = Machines[mi].Typed;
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
                    var dir = VesselTypedWorld.CompilePipeDirection(typedMachines, mi, k, p.A, p.B, Gid);
                    if (!dir.Valid)
                    {
                        bad = true;
                        TypedRefusals.Add(new VesselTypedRefusal(mi, k, dir.Refusal, p.A, p.B));
                        IdRefusals.Add(new VesselIdRefusal(mi, k, VesselIdRefusalKind.TypedRefusal, dir.Refusal, p.A, p.B));
                    }
                    else
                        _compiled[(mi, k, 1)] = dir;
                }
                if (checkRev)
                {
                    var dir = VesselTypedWorld.CompilePipeDirection(typedMachines, mi, k, p.B, p.A, Gid);
                    if (!dir.Valid)
                    {
                        bad = true;
                        TypedRefusals.Add(new VesselTypedRefusal(mi, k, dir.Refusal, p.B, p.A));
                        IdRefusals.Add(new VesselIdRefusal(mi, k, VesselIdRefusalKind.TypedRefusal, dir.Refusal, p.B, p.A));
                    }
                    else
                        _compiled[(mi, k, -1)] = dir;
                }
                if (bad)
                    Skip.Add((mi, k));
            }
        }

        _orot = new int[Cells.Count];
        _irot = new int[Cells.Count];
        _krot = new int[Cells.Count];
    }

    private VesselIdMachineState FreshState(int mi)
    {
        var im = Machines[mi];
        var tm = im.Typed;
        var m = tm.Template;
        var scalar = m.FreshState();
        var vec = new int[m.Cap.Count][];
        var parcels = new List<VesselParcel>[m.Cap.Count];

        for (var ci = 0; ci < m.Cap.Count; ci++)
        {
            if (m.Proxy.ContainsKey(ci) || m.Cap[ci] is null)
            {
                vec[ci] = new int[tm.KindCount];
                scalar.N[ci] = 0;
                parcels[ci] = [];
            }
            else
            {
                vec[ci] = (int[])tm.InitialVec[ci].Clone();
                var sum = 0;
                for (var k = 0; k < vec[ci].Length; k++)
                    sum += vec[ci][k];
                scalar.N[ci] = sum;
                parcels[ci] = ci < im.InitialParcels.Count ? [.. im.InitialParcels[ci]] : [];
            }
        }

        return new VesselIdMachineState(new VesselTypedMachineState(scalar, vec), parcels);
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
            Judge(mi, Machines[mi].State!.Typed, null);
        Gather();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var gCount = Machines[mi].Typed.Template.Goals.Count;
            var st = Machines[mi].State!.Typed.Scalar;
            st.G = Enumerable.Repeat<int?>(0, gCount).ToArray();
            st.R = new int[gCount];
            st.S = new int[gCount];
            Judge(mi, Machines[mi].State!.Typed, null);
        }
    }

    public void Gather()
    {
        var snap = new int[Machines.Count][];
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            var st = Machines[mi].State!.Typed.Scalar;
            snap[mi] = new int[m.Port.Count];
            for (var j = 0; j < m.Port.Count; j++)
            {
                var r = m.Port[j];
                snap[mi][j] = r.Kind == VesselRefKind.Cell ? VesselWords.AllMask : m.Word(r, st);
            }
        }

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            var st = Machines[mi].State!.Typed.Scalar;
            for (var j = 0; j < m.Sockets.Count; j++)
            {
                var ep = m.Sockets[j];
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count || ep.Lane < 0 || ep.Lane >= snap[ep.Peer].Length)
                {
                    st.K[j] = VesselWords.AllMask;
                    continue;
                }
                var w = snap[ep.Peer][ep.Lane];
                st.K[j] = Machines[ep.Peer].Typed.Template.Orient == m.Orient ? w : VesselWords.Reorient(w);
            }
        }
    }

    internal void SampleSocket(int mi, int socketIdx)
    {
        if (mi < 0 || mi >= Machines.Count) return;
        var m = Machines[mi].Typed.Template;
        var st = Machines[mi].State?.Typed.Scalar;
        if (st is null || socketIdx < 0 || socketIdx >= m.Sockets.Count || socketIdx >= st.K.Length) return;
        var ep = m.Sockets[socketIdx];
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count)
        {
            st.K[socketIdx] = VesselWords.AllMask;
            return;
        }
        var peer = Machines[ep.Peer].Typed.Template;
        var peerSt = Machines[ep.Peer].State?.Typed.Scalar;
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

        // 1. Recruit spare pipes
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            var st = Machines[mi].State!.Typed.Scalar;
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

        // 2. Open pipes
        var moves = new Dictionary<(int Mi, int K), (CompiledPipeDirection Dir, int Step)>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            var st = Machines[mi].State!.Typed.Scalar;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k)) || !m.Gated(p, st))
                    continue;
                var s = m.Step(p, st);
                if (s != 0 && _compiled.TryGetValue((mi, k, s), out var dir) && dir.Valid && dir.SrcGid >= 0 && dir.DstGid >= 0)
                    moves[(mi, k)] = (dir, s);
            }
        }

        // Snapshot pre-tick state
        var n0Vec = new int[Cells.Count][];
        var n0Tot = new int[Cells.Count];
        var p0Lists = new List<VesselParcel>[Cells.Count];
        var liveBefore = new Dictionary<int, (int Mi, int Ci)>();
        var hasDuplicateInitialIds = false;
        for (var g = 0; g < Cells.Count; g++)
        {
            n0Vec[g] = (int[])CountVec(g).Clone();
            n0Tot[g] = CountTotal(g);
            p0Lists[g] = [.. ParcelsOf(g)];
            if (DisciplineOf(g) != VesselCellDiscipline.Bag)
            {
                foreach (var pr in p0Lists[g])
                    if (pr.Id > 0 && !liveBefore.TryAdd(pr.Id, Cells[g]))
                        hasDuplicateInitialIds = true;
            }
        }

        // Unfiltered incidence list
        var inc = Enumerable.Range(0, Cells.Count).Select(_ => new List<(int Mi, int K)>()).ToArray();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi].Typed.Template;
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k))) continue;
                var ga = GlobalCell(mi, p.A);
                var gb = GlobalCell(mi, p.B);
                if (ga is not null) inc[ga.Value].Add((mi, k));
                if (gb is not null && gb != ga) inc[gb.Value].Add((mi, k));
            }
        }

        VesselPipe GetPipe((int Mi, int K) key) => Machines[key.Mi].Typed.Template.Pipes[key.K];

        // 3. Offer: Bag cells run exact M3a Offer; Fifo/Lifo cells run Single-Winning-Mouth Contiguous Head Prefix (Vote 2A)!
        var offerSeq = moves.Keys.ToDictionary(k => k, _ => new List<VesselParcel>());
        var orderedWinnerForCell = new Dictionary<int, (int Mi, int K)>();
        var idDetails = new List<VesselIdPressureDetail>();
        var totalQuantumWork = 0;
        var quantumWorkCapped = false;

        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var outs = new HashSet<(int Mi, int K)>(list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dir.SrcGid == g));
            if (outs.Count == 0)
                continue;

            var (srcOwnerM, _) = Cells[g];
            var cellEnforcesCap = Machines[srcOwnerM].Typed.KindCount >= 2
                || DisciplineOf(g) != VesselCellDiscipline.Bag
                || outs.Any(k => DisciplineOf(moves[k].Dir.DstGid) != VesselCellDiscipline.Bag || Machines[moves[k].Dir.DstOwnerMachine].Typed.KindCount >= 2);

            if (CapOf(g) is null)
            {
                // Exterior '*' source: anonymous Id = 0 tokens of unique compiled admissible kind
                foreach (var key in outs)
                {
                    var mv = moves[key];
                    var kind = VesselTypedMachine.FirstKind(mv.Dir.SrcEffectiveMask);
                    var w = GetPipe(key).Width;
                    var seq = offerSeq[key];
                    for (var u = 0; u < w; u++)
                    {
                        if (cellEnforcesCap && totalQuantumWork >= VesselTypedLimits.MaxQuantumWorkPerTick)
                        {
                            quantumWorkCapped = true;
                            break;
                        }
                        seq.Add(new VesselParcel(0, kind));
                        if (cellEnforcesCap) totalQuantumWork++;
                    }
                }
                continue;
            }

            var disc = DisciplineOf(g);
            if (disc == VesselCellDiscipline.Bag)
            {
                // Exact M3a Bag offer loop (all offered parcels carry anonymous Id = 0)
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
                        if (!outs.Contains(key)) continue;
                        var pipe = GetPipe(key);
                        if (offerSeq[key].Count >= pipe.Width) continue;

                        var mask = moves[key].Dir.SrcEffectiveMask;
                        if (VesselTypedMachine.PopCount(mask) == 1)
                        {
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
                            if (hitPipe is not null) break;
                        }
                    }

                    if (hitPipe is null) break;
                    if (cellEnforcesCap && totalQuantumWork >= VesselTypedLimits.MaxQuantumWorkPerTick)
                    {
                        quantumWorkCapped = true;
                        break;
                    }

                    var chosen = list[hitPipe.Value];
                    offerSeq[chosen].Add(new VesselParcel(0, hitKind));
                    left[hitKind] -= GetPipe(chosen).Cost;
                    pPos = (hitPipe.Value + 1) % list.Count;
                    if (hitIsMultiKind) kPos = (hitKind + 1) % kindCount;
                    if (cellEnforcesCap) totalQuantumWork++;
                }

                _orot[g] = pPos;
                _krot[g] = kPos;
            }
            else
            {
                // Ordered cell (Fifo or Lifo): Vote 2A Single Winning Mouth + Maximal Contiguous Admissible Head Prefix!
                var q = p0Lists[g];
                if (q.Count == 0)
                    continue;

                var (ownerM, ownerC) = Cells[g];
                var head = disc == VesselCellDiscipline.Fifo ? q[0] : q[^1];
                var pPos = _orot[g] % list.Count;
                int? winIdx = null;
                var matchingPipes = new List<int>();

                for (var d = 0; d < list.Count; d++)
                {
                    var idx = (pPos + d) % list.Count;
                    var key = list[idx];
                    if (!outs.Contains(key)) continue;
                    var pipe = GetPipe(key);
                    if (pipe.Width <= 0) continue;

                    var mask = moves[key].Dir.SrcEffectiveMask;
                    if (((mask >> head.Kind) & 1) != 0)
                    {
                        winIdx ??= idx;
                        matchingPipes.Add(idx);
                    }
                    else
                    {
                        // Audit Codex Vote 2: emit per-pipe HeadBlocked even if a sibling pipe admits head!
                        idDetails.Add(new VesselIdPressureDetail(
                            tick, key.Mi, key.K, VesselIdPressureKind.HeadBlocked,
                            ownerM, ownerC, head.Id, head.Kind, mask));
                    }
                }

                if (winIdx is null)
                {
                    // All open outgoing pipes are HeadBlocked -> leave _orot unchanged!
                    continue;
                }

                var winKey = list[winIdx.Value];
                var winPipe = GetPipe(winKey);
                var winMask = moves[winKey].Dir.SrcEffectiveMask;
                var seq = offerSeq[winKey];

                // Offer maximal contiguous head prefix up to winPipe.Width
                for (var r = 0; r < q.Count && r < winPipe.Width; r++)
                {
                    var unit = disc == VesselCellDiscipline.Fifo ? q[r] : q[q.Count - 1 - r];
                    if (((winMask >> unit.Kind) & 1) == 0)
                    {
                        idDetails.Add(new VesselIdPressureDetail(
                            tick, winKey.Mi, winKey.K, VesselIdPressureKind.OrderHeld,
                            ownerM, ownerC, unit.Id, unit.Kind, winMask));
                        break;
                    }
                    if (cellEnforcesCap && totalQuantumWork >= VesselTypedLimits.MaxQuantumWorkPerTick)
                    {
                        quantumWorkCapped = true;
                        break;
                    }
                    seq.Add(unit);
                    if (cellEnforcesCap) totalQuantumWork++;
                }

                if (seq.Count > 0)
                {
                    orderedWinnerForCell[g] = winKey;
                    _orot[g] = (winIdx.Value + 1) % list.Count;

                    // Other matching pipes lost mouth arbitration this tick -> BlockedByOrder
                    foreach (var midx in matchingPipes)
                    {
                        if (midx == winIdx.Value) continue;
                        var lk = list[midx];
                        idDetails.Add(new VesselIdPressureDetail(
                            tick, lk.Mi, lk.K, VesselIdPressureKind.BlockedByOrder,
                            ownerM, ownerC, head.Id, head.Kind, moves[lk].Dir.SrcEffectiveMask));
                    }
                }
            }
        }

        // 4. Accept: exact Core/M3a _irot loop recording unit-by-unit acceptance order per destination cell!
        var acc = moves.Keys.ToDictionary(k => k, _ => 0);
        var acceptOrder = new Dictionary<int, List<(int Mi, int K)>>();

        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var ins = list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dir.DstGid == g).ToList();
            if (ins.Count == 0) continue;

            var cap = CapOf(g);
            if (cap is null)
            {
                var extOrd = new List<(int Mi, int K)>();
                foreach (var key in ins)
                {
                    var cnt = offerSeq[key].Count;
                    acc[key] = cnt;
                    for (var u = 0; u < cnt; u++) extOrd.Add(key);
                }
                acceptOrder[g] = extOrd;
                continue;
            }

            var room = cap.Value - n0Tot[g];
            var pos = _irot[g] % list.Count;
            var want = ins.ToDictionary(key => key, key => offerSeq[key].Count);
            var ord = new List<(int Mi, int K)>();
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
                if (hit is null) break;
                var chosen = list[hit.Value];
                want[chosen]--;
                acc[chosen]++;
                room--;
                ord.Add(chosen);
                pos = (hit.Value + 1) % list.Count;
            }
            _irot[g] = pos;
            acceptOrder[g] = ord;
        }

        // 5. Move: single committed move list drives Vec, Parcels, transfers, and 4 non-tautological bridge invariants!
        var n1Vec = new int[Cells.Count][];
        var p1Lists = new List<VesselParcel>[Cells.Count];
        for (var g = 0; g < Cells.Count; g++)
        {
            n1Vec[g] = (int[])n0Vec[g].Clone();
            p1Lists[g] = [.. p0Lists[g]];
        }

        // Step 5a: Remove committed head prefixes from every ordered source cell FIRST (before appending arrivals!)
        foreach (var (srcG, winKey) in orderedWinnerForCell)
        {
            var removed = acc[winKey];
            if (removed <= 0) continue;
            var disc = DisciplineOf(srcG);
            if (disc == VesselCellDiscipline.Fifo)
                p1Lists[srcG].RemoveRange(0, removed);
            else
                p1Lists[srcG].RemoveRange(p1Lists[srcG].Count - removed, removed);
        }

        // Step 5b: Walk acceptOrder per destination cell to apply Vec deltas, append arrivals in EXACT award order,
        // and build unit-level + aggregated transfers!
        var expectTotal = 0;
        var unitTransfers = new List<VesselIdTransfer>();
        var acceptedIntoCellByKind = new Dictionary<int, int[]>();
        var pipeCursor = moves.Keys.ToDictionary(k => k, _ => 0);
        var exitOrdBySrc = new Dictionary<(int Mi, int Ci), int>();
        var aggByPipeKind = new Dictionary<(int Mi, int K, int Sk, int Dk), (CompiledPipeDirection Dir, int Step, int Amt)>();

        for (var dstG = 0; dstG < Cells.Count; dstG++)
        {
            if (!acceptOrder.TryGetValue(dstG, out var ord) || ord.Count == 0)
                continue;

            var dstIsFin = CapOf(dstG) is not null;
            var dstDisc = DisciplineOf(dstG);
            var arrivalOrd = 0;

            foreach (var key in ord)
            {
                var mv = moves[key];
                var pipe = GetPipe(key);
                var uIdx = pipeCursor[key]++;
                var srcParcel = offerSeq[key][uIdx];
                var sk = srcParcel.Kind;
                var dk = mv.Dir.DstKindOf[sk];
                var srcIsFin = CapOf(mv.Dir.SrcGid) is not null;

                if (srcIsFin)
                {
                    n1Vec[mv.Dir.SrcGid][sk] -= pipe.Cost;
                    expectTotal -= pipe.Cost;
                }
                if (dstIsFin)
                {
                    n1Vec[dstG][dk] += 1;
                    expectTotal += 1;
                    if (!acceptedIntoCellByKind.TryGetValue(dstG, out var arr))
                        acceptedIntoCellByKind[dstG] = arr = new int[n1Vec[dstG].Length];
                    arr[dk]++;
                }

                // Rule B erasure: entering Bag, exterior '*', or crossing CollapseToBulk erases positive Id to 0!
                var erases = !dstIsFin || dstDisc == VesselCellDiscipline.Bag || mv.Dir.Coarsened;
                var dstId = erases ? 0 : srcParcel.Id;
                var idErased = srcParcel.Id > 0 && erases;

                if (dstIsFin && dstDisc != VesselCellDiscipline.Bag)
                    p1Lists[dstG].Add(new VesselParcel(dstId, dk));

                if (idErased)
                {
                    idDetails.Add(new VesselIdPressureDetail(
                        tick, key.Mi, key.K, VesselIdPressureKind.IdentityErased,
                        mv.Dir.DstOwnerMachine, mv.Dir.DstOwnerCell, srcParcel.Id, sk, null));
                }

                // Source-side exit ordinal: for single-mouth ordered sources uIdx IS exact pop order;
                // for multi-pipe Bag sources assign deterministic per-source ordinal.
                int exitOrd;
                if (DisciplineOf(mv.Dir.SrcGid) != VesselCellDiscipline.Bag)
                {
                    exitOrd = uIdx;
                }
                else
                {
                    var skey = (mv.Dir.SrcOwnerMachine, mv.Dir.SrcOwnerCell);
                    exitOrdBySrc.TryGetValue(skey, out exitOrd);
                    exitOrdBySrc[skey] = exitOrd + 1;
                }

                unitTransfers.Add(new VesselIdTransfer(
                    tick, key.Mi, key.K,
                    mv.Dir.SrcOwnerMachine, mv.Dir.SrcOwnerCell, sk,
                    mv.Dir.DstOwnerMachine, mv.Dir.DstOwnerCell, dk,
                    mv.Step, srcParcel.Id, dstId, arrivalOrd++, mv.Dir.Coarsened, idErased, exitOrd));

                var aggKey = (key.Mi, key.K, sk, dk);
                if (aggByPipeKind.TryGetValue(aggKey, out var cur))
                    aggByPipeKind[aggKey] = (cur.Dir, cur.Step, cur.Amt + 1);
                else
                    aggByPipeKind[aggKey] = (mv.Dir, mv.Step, 1);
            }
        }

        // Build M3a-compatible aggregated typed transfers in pipe-major, (sk, dk) order
        var typedTransfers = new List<VesselTypedAcceptedTransfer>();
        foreach (var (key, mv) in moves)
        {
            if (acc[key] == 0) continue;
            var entries = aggByPipeKind
                .Where(kv => kv.Key.Mi == key.Mi && kv.Key.K == key.K)
                .OrderBy(kv => kv.Key.Sk).ThenBy(kv => kv.Key.Dk);
            foreach (var (ak, av) in entries)
            {
                typedTransfers.Add(new VesselTypedAcceptedTransfer(
                    tick, key.Mi, key.K,
                    av.Dir.SrcOwnerMachine, av.Dir.SrcOwnerCell, ak.Sk,
                    av.Dir.DstOwnerMachine, av.Dir.DstOwnerCell, ak.Dk,
                    av.Amt * av.Step, av.Amt, av.Dir.Coarsened));
            }
        }

        // Verify scalar/vector invariants + 4 non-tautological W-identity bridge conservation invariants!
        // Audit Agy C4: when initial root already had structural IdRefusals (e.g. DuplicateParcelId on direct World),
        // machines were quarantined so zero transfers occurred — skip throwing so refusals remain pure data!
        var finSum0 = 0;
        var finSum1 = 0;
        var n1Tot = new int[Cells.Count];
        var liveAfter = new Dictionary<int, (int Mi, int Ci)>();
        var enforceBridgeAsserts = IdRefusals.Count == 0 && !hasDuplicateInitialIds;

        for (var g = 0; g < Cells.Count; g++)
        {
            var cap = CapOf(g);
            if (cap is null) continue;
            var s1 = 0;
            for (var k = 0; k < n1Vec[g].Length; k++)
            {
                if (enforceBridgeAsserts && n1Vec[g][k] < 0)
                    throw new InvalidOperationException($"Per-kind non-negativity violated at cell {g} kind {k}.");
                s1 += n1Vec[g][k];
            }
            if (enforceBridgeAsserts && s1 > cap.Value)
                throw new InvalidOperationException($"Shared capacity invariant violated at cell {g}: {s1} > {cap.Value}.");

            // Bridge Invariant (I-a) & (I-b): ordered queue count & kind histogram match Vec, and zero duplicate positive IDs!
            if (enforceBridgeAsserts && DisciplineOf(g) != VesselCellDiscipline.Bag)
            {
                var q = p1Lists[g];
                if (q.Count != s1)
                    throw new InvalidOperationException($"Bridge (I-a) violated at cell {g}: queue count {q.Count} != total {s1}.");
                var hist = new int[n1Vec[g].Length];
                foreach (var pr in q)
                {
                    hist[pr.Kind]++;
                    if (pr.Id > 0)
                    {
                        if (!liveAfter.TryAdd(pr.Id, Cells[g]))
                            throw new InvalidOperationException($"Bridge (I-b) no-cloning violated: duplicate live ParcelId {pr.Id}.");
                    }
                }
                for (var k = 0; k < hist.Length; k++)
                {
                    if (hist[k] != n1Vec[g][k])
                        throw new InvalidOperationException($"Bridge (I-a) histogram mismatch at cell {g} kind {k}.");
                }
            }

            n1Tot[g] = s1;
            finSum0 += n0Tot[g];
            finSum1 += s1;
        }

        if (enforceBridgeAsserts && finSum1 - finSum0 != expectTotal)
            throw new InvalidOperationException($"Total accounting invariant violated: delta {finSum1 - finSum0} != expected {expectTotal}.");

        // Bridge Invariants (I-c) & (I-d): no creation, no teleportation, exact erasure/exit accounting, bidirectional ledger check!
        if (enforceBridgeAsserts)
        {
            var movedById = new Dictionary<int, VesselIdTransfer>();
            foreach (var ut in unitTransfers)
            {
                if (ut.SrcParcelId > 0)
                {
                    if (!movedById.TryAdd(ut.SrcParcelId, ut))
                        throw new InvalidOperationException($"Bridge (I-b) violated: ParcelId {ut.SrcParcelId} moved twice in one tick.");
                    if (!liveBefore.TryGetValue(ut.SrcParcelId, out var bLoc) || bLoc != (ut.SrcOwnerMachine, ut.SrcOwnerCell))
                        throw new InvalidOperationException($"Bridge (I-c) source ledger mismatch for ParcelId {ut.SrcParcelId}.");
                    if (ut.IdErased)
                    {
                        if (ut.DstParcelId != 0 || liveAfter.ContainsKey(ut.SrcParcelId))
                            throw new InvalidOperationException($"Bridge (I-d) erased transfer left ParcelId {ut.SrcParcelId} live.");
                    }
                    else
                    {
                        if (ut.DstParcelId != ut.SrcParcelId
                            || !liveAfter.TryGetValue(ut.SrcParcelId, out var aLoc)
                            || aLoc != (ut.DstOwnerMachine, ut.DstOwnerCell))
                            throw new InvalidOperationException($"Bridge (I-c) destination ledger mismatch for ParcelId {ut.SrcParcelId}.");
                    }
                }
            }
            foreach (var (id, afterLoc) in liveAfter)
            {
                if (!liveBefore.TryGetValue(id, out var beforeLoc))
                    throw new InvalidOperationException($"Bridge (I-c) no-creation violated: ParcelId {id} appeared ex nihilo.");
                if (beforeLoc != afterLoc)
                {
                    if (!movedById.TryGetValue(id, out var tr)
                        || (tr.SrcOwnerMachine, tr.SrcOwnerCell) != beforeLoc
                        || (tr.DstOwnerMachine, tr.DstOwnerCell) != afterLoc
                        || tr.DstParcelId != id)
                    {
                        throw new InvalidOperationException($"Bridge (I-c) no-teleportation violated for ParcelId {id}.");
                    }
                }
            }
            foreach (var (id, beforeLoc) in liveBefore)
            {
                if (!liveAfter.ContainsKey(id))
                {
                    if (!movedById.TryGetValue(id, out var tr)
                        || (tr.SrcOwnerMachine, tr.SrcOwnerCell) != beforeLoc
                        || !tr.IdErased)
                    {
                        throw new InvalidOperationException($"Bridge (I-d) erasure accounting violated for vanished ParcelId {id}.");
                    }
                }
            }
        }

        // Build new state per machine
        var prevs = new List<VesselTypedMachineState>(Machines.Count);
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var im = Machines[mi];
            var tm = im.Typed;
            var m = tm.Template;
            var prev = im.State!.Typed;
            var pCount = m.Pipes.Count;
            var nScalar = prev.Scalar.Clone();
            var nVec = new int[m.Cap.Count][];
            var nParcels = new List<VesselParcel>[m.Cap.Count];
            nScalar.N = new int[m.Cap.Count];

            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (!m.Proxy.ContainsKey(ci))
                {
                    var g = GlobalCell(mi, ci)!.Value;
                    nVec[ci] = (int[])n1Vec[g].Clone();
                    nScalar.N[ci] = n1Tot[g];
                    nParcels[ci] = [.. p1Lists[g]];
                }
                else
                {
                    nVec[ci] = new int[tm.KindCount];
                    nScalar.N[ci] = 0;
                    nParcels[ci] = [];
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
            im.State = new VesselIdMachineState(new VesselTypedMachineState(nScalar, nVec), nParcels);
        }

        LastTick = new IdTickTelemetry(unitTransfers, typedTransfers, idDetails, acceptedIntoCellByKind, quantumWorkCapped);

        // 6. Native Judge on settled state
        for (var mi = 0; mi < Machines.Count; mi++)
            Judge(mi, Machines[mi].State!.Typed, prevs[mi]);

        // 7. Gather sockets for next tick
        Gather();
    }

    // ---- Native Judge / Exits (o vs q head payability) / Narrow / Gap ----

    internal void RefreshMark(int mi, int k)
    {
        var im = Machines[mi];
        if (im.State is null || k < 0 || k >= im.Typed.Template.Marks.Count || k >= im.State.Typed.Scalar.L.Length)
            return;
        im.State.Typed.Scalar.L[k] = Side(mi, k, im.Typed.Template.Marks[k], im.State.Typed, null);
    }

    internal void RefreshJoins(int mi)
    {
        var im = Machines[mi];
        if (im.State is null) return;
        Narrow(mi, im.State.Typed.Scalar);
    }

    private int? ReadLocalKindCount(int mi, int localCell, int localKind)
    {
        var tm = Machines[mi].Typed;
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
        var peerTm = Machines[ep.Peer].Typed;
        if (tm.KindCount > 1 && peerTm.KindCount == 1)
            return null;
        var map = tm.ProxyKindMaps.TryGetValue(localCell, out var em) ? em : Enumerable.Range(0, tm.KindCount).ToArray();
        if (localKind >= map.Length) return null;
        var ok = map[localKind];
        var vec = CountVec(g.Value);
        return ok >= 0 && ok < vec.Length ? vec[ok] : null;
    }

    /// <summary>Phase 2 Codex/Agy catch: <c>o&lt;c&gt;</c> (<paramref name="pay"/> == false) remains structural open-with-room;
    /// ONLY <c>q&lt;c&gt;</c> (<paramref name="pay"/> == true) requires an admitted exposed head parcel on ordered cells!</summary>
    private int Exits(int mi, int cellIdx, VesselMachineState st, bool pay)
    {
        var tm = Machines[mi].Typed;
        var m = tm.Template;
        var k = 0;
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            var s = m.Step(p, st);
            if (!p.Active || s == 0 || !m.Gated(p, st) || Skip.Contains((mi, pk)))
                continue;
            var (src, dst) = VesselMachine.Ends(p, s);
            if (src != cellIdx) continue;

            var dstG = GlobalCell(mi, dst);
            var dstCap = dstG is not null ? CapOf(dstG.Value) : null;
            var dstRoomOk = dstG is not null && (dstCap is null || (dstCap.Value - CountTotal(dstG.Value)) >= 1);
            if (!dstRoomOk) continue;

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
            else if (DisciplineOf(srcG.Value) != VesselCellDiscipline.Bag)
            {
                // Ordered owner: payable iff non-empty AND compiled mask admits the EXPOSED head parcel's kind!
                var q = ParcelsOf(srcG.Value);
                if (q.Count == 0 || !_compiled.TryGetValue((mi, pk, s), out var dir) || !dir.Valid)
                    srcCanPay = false;
                else
                {
                    var head = DisciplineOf(srcG.Value) == VesselCellDiscipline.Fifo ? q[0] : q[^1];
                    srcCanPay = ((dir.SrcEffectiveMask >> head.Kind) & 1) != 0;
                }
            }
            else if (tm.KindCount == 1 && Machines[Cells[srcG.Value].Mi].Typed.KindCount == 1)
            {
                srcCanPay = CountTotal(srcG.Value) >= p.Cost;
            }
            else if (_compiled.TryGetValue((mi, pk, s), out var dir) && dir.Valid)
            {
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

            if (srcCanPay) k++;
        }
        return k;
    }

    private int? Atom(int mi, string atom, VesselTypedMachineState st)
    {
        var m = Machines[mi].Typed.Template;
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
                    if (g is null || CapOf(g.Value) is null) return null;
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
        var m = Machines[mi].Typed.Template;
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
                    scope.Add(a); scope.Add(b); grew = true;
                }
            }
        }
        var reach = scope.ToDictionary(c => c, c => new HashSet<int> { c });
        for (var iter = 0; iter < scope.Count; iter++)
            foreach (var (a, b) in order)
                foreach (var c in scope)
                    if (reach[c].Contains(a)) reach[c].Add(b);
        foreach (var a in scope)
            foreach (var b in scope)
                if (a != b && reach[a].Contains(b) && reach[b].Contains(a)) return null;

        var held = new List<int>();
        foreach (var c in scope)
        {
            var g = GlobalCell(mi, c);
            if (g is not null && CapOf(g.Value) is not null && CountTotal(g.Value) > 0) held.Add(c);
        }
        if (held.Count == 0) return null;
        var sides = new HashSet<int?>();
        foreach (var c in held)
        {
            if (c == k) sides.Add(0);
            else if (reach[c].Contains(k)) sides.Add(-1);
            else if (reach[k].Contains(c)) sides.Add(1);
            else sides.Add(null);
        }
        if (sides.Contains(null)) return null;
        if (sides.Contains(0)) return 0;
        return sides.Count == 1 ? sides.First() : null;
    }

    private (int X, int M, int H)? Coarse(int mi, int markIdx, VesselMark mk, VesselTypedMachineState st)
    {
        if (mk.Kind == VesselMarkKind.Open) return null;
        if (mk.Kind == VesselMarkKind.Path)
        {
            var s = PathSide(mi, mk);
            return s is null ? null : (s.Value, 0, 0);
        }
        var hasSpec = Machines[mi].Typed.TypedMarks.TryGetValue(markIdx, out var spec);
        var x = hasSpec && spec.AtomKind is int ak && spec.AtomCell is int ac
            ? ReadLocalKindCount(mi, ac, ak) : Atom(mi, mk.Atom!, st);
        var mv = hasSpec && spec.ThresholdKind is int tk && spec.ThresholdCell is int tc
            ? ReadLocalKindCount(mi, tc, tk) : (mk.MarkAtom is not null ? Atom(mi, mk.MarkAtom, st) : mk.MarkInt);
        return x is null || mv is null ? null : (x.Value, mv.Value, mk.Resolution);
    }

    private int Side(int mi, int markIdx, VesselMark mk, VesselTypedMachineState st, int? prev)
    {
        if (mk.Kind == VesselMarkKind.Open) return mk.Support;
        var c = Coarse(mi, markIdx, mk, st);
        if (c is null) return VesselWords.AllMask;
        var (x, mv, h) = c.Value;
        var pw = prev is null ? null : VesselWords.Single(prev.Value);
        int w;
        if (x < mv - h) w = VesselWords.Before;
        else if (x > mv + h) w = VesselWords.After;
        else if (pw is null)
        {
            if (x != mv) return VesselWords.Bit(x > mv ? VesselWords.AtFromAfter : VesselWords.AtFromBefore);
            return mk.Edge is not null ? VesselWords.Bit(mk.Edge.Value)
                : VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore);
        }
        else w = pw.Value & 2;
        if (pw is not null && (w & 1) != 0 && (pw.Value & 1) != 0 && w != pw.Value) Machines[mi].Jumps++;
        return VesselWords.Bit(w);
    }

    private void Narrow(int mi, VesselMachineState st)
    {
        var m = Machines[mi].Typed.Template;
        var writable = new HashSet<int>();
        for (var k = 0; k < m.Marks.Count; k++)
            if (m.Marks[k].Kind == VesselMarkKind.Open) writable.Add(k);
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
                int m0 = 0, m1 = 0, m2 = 0;
                var any = false;
                foreach (var a in VesselWords.Words(sup0))
                    foreach (var b in VesselWords.Words(sup1))
                        foreach (var c in VesselWords.Words(sup2))
                            if (VesselWords.Agree(a, b, c, join.Threshold))
                            {
                                any = true;
                                m0 |= VesselWords.Bit(a);
                                m1 |= VesselWords.Bit(b);
                                m2 |= VesselWords.Bit(c);
                            }
                st.A[j] = any ? 1 : 0;
                int[] masks = [m0, m1, m2];
                for (var role = 0; role < 3; role++)
                {
                    var r = join[role];
                    if (r.Kind == VesselRefKind.Landmark && writable.Contains(r.Index) && masks[role] != st.L[r.Index])
                    {
                        st.L[r.Index] = masks[role];
                        changed = true;
                    }
                }
            }
        }
    }

    private (int? Dist, int Sign) Gap(int mi, int goalIdx, VesselTypedMachineState st)
    {
        var m = Machines[mi].Typed.Template;
        var goal = m.Goals[goalIdx];
        var sup = m.Word(goal.Ref, st.Scalar);
        var c = goal.Ref.Kind == VesselRefKind.Landmark ? Coarse(mi, goal.Ref.Index, m.Marks[goal.Ref.Index], st) : null;
        var w = VesselWords.Single(sup);
        if (w is null || c is null)
        {
            if (VesselWords.Holds(sup, goal.Want, certain: true)) return (0, 0);
            if (!VesselWords.Holds(sup, goal.Want, certain: false)) return (1, 0);
            return (null, 0);
        }
        if ((VesselWords.Bit(w.Value) & goal.Want) != 0) return (0, 0);

        long x = c.Value.X, mv = c.Value.M, h = c.Value.H;
        (long Dist, int Sign)? best = null;
        foreach (var v in VesselWords.Order)
        {
            if ((VesselWords.Bit(v) & goal.Want) == 0) continue;
            long d; int sg;
            if (v == VesselWords.Before) { d = x - (mv - h - 1); if (d < 0) d = 0; sg = -1; }
            else if (v == VesselWords.After) { d = (mv + h + 1) - x; if (d < 0) d = 0; sg = 1; }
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
            if (best is null || d < best.Value.Dist) best = (d, sg);
        }
        if (best is null) return (null, 0);
        return (best.Value.Dist > int.MaxValue ? int.MaxValue : (int)best.Value.Dist, best.Value.Sign);
    }

    private void Judge(int mi, VesselTypedMachineState st, VesselTypedMachineState? prev)
    {
        var m = Machines[mi].Typed.Template;
        var sc = st.Scalar;
        var old = prev is not null ? prev.Scalar.L.Select(x => (int?)x).ToArray() : new int?[m.Marks.Count];
        sc.L = prev is not null ? [.. prev.Scalar.L] : Enumerable.Repeat(VesselWords.AllMask, m.Marks.Count).ToArray();

        for (var layer = 0; layer <= 1; layer++)
            for (var k = 0; k < m.Marks.Count; k++)
                if (m.Marks[k].Stratum() == layer) sc.L[k] = Side(mi, k, m.Marks[k], st, old[k]);

        Narrow(mi, sc);

        for (var j = 0; j < m.Goals.Count; j++)
        {
            var (d, sg) = Gap(mi, j, st);
            var pe = prev is not null ? VesselWords.Single(prev.Scalar.GWord[j]) : null;
            sc.G[j] = d;
            if (d is null) { sc.GWord[j] = VesselWords.AllMask; continue; }
            sc.S[j] += d.Value;
            sc.R[j] = d.Value > 0 ? sc.R[j] + 1 : 0;
            if (d.Value == 0)
                sc.GWord[j] = pe is not null ? VesselWords.Bit(pe.Value & 2)
                    : VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore);
            else if (sg != 0) sc.GWord[j] = VesselWords.Bit(sg > 0 ? VesselWords.After : VesselWords.Before);
            else sc.GWord[j] = VesselWords.Bit(VesselWords.After) | VesselWords.Bit(VesselWords.Before);
        }

        for (var k = 0; k < m.Marks.Count; k++)
            if (m.Marks[k].Stratum() == 2) sc.L[k] = Side(mi, k, m.Marks[k], st, old[k]);
    }
}
