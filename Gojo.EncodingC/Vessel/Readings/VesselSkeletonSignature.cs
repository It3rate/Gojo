using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>Coarse, index-free structural skeleton bits of a runnable machine set.</summary>
[Flags]
public enum VesselSkeletonFlags : uint
{
    None = 0,
    /// <summary>A finite owned cell with at least one inflow and one outflow pipe (an inside with a crossable boundary).</summary>
    BoundaryEnclosure = 1u << 0,
    /// <summary>A cell with two or more outgoing pipes (active or spare) to distinct cells: an alternative route exists.</summary>
    BypassRoute = 1u << 1,
    /// <summary>A finite owned cell with inflow and no outflow at all: whatever enters stays (irreversible latch).</summary>
    OneWayLatch = 1u << 2,
    /// <summary>A pipe gated on a gauge of a finite cell that is neither of its endpoints and is never drained by any pipe (a non-consumed enabler).</summary>
    CatalystGate = 1u << 3,
    /// <summary>More than one local kind and at least one kind-masked pipe.</summary>
    MultiKindFilter = 1u << 4,
    /// <summary>At least one FIFO/LIFO cell carrying tracked individuals.</summary>
    OrderedIndividuals = 1u << 5,
    /// <summary>At least one integer threshold gauge (read landmark).</summary>
    ThresholdGauge = 1u << 6,
    /// <summary>A directed pipe cycle, or a pipe gated on a gauge of one of its own endpoints.</summary>
    FeedbackCycle = 1u << 7,
    /// <summary>An exterior cell feeds a pipe.</summary>
    ExteriorSource = 1u << 8,
    /// <summary>A pipe drains into an exterior cell.</summary>
    ExteriorSink = 1u << 9,
    /// <summary>A recruitable spare pipe.</summary>
    RecruitableSpare = 1u << 10,
    /// <summary>A bound read-only word socket.</summary>
    SignalSocket = 1u << 11,
    /// <summary>An unbound formal proxy or socket.</summary>
    OpenSlot = 1u << 12,
    /// <summary>V5: a finite cell rides on a tracked carrier (a movable interior).</summary>
    RideAlongCarrier = 1u << 13,
    /// <summary>V5: a socket whose view is gated by the observer's own words (it can be screened).</summary>
    ViewGate = 1u << 14,
    /// <summary>V5: an atomic local recipe (a conversion, not a transfer).</summary>
    LocalRecipe = 1u << 15,
    /// <summary>V5: a local recipe whose total output stoichiometry exceeds its total input stoichiometry (expansion).</summary>
    RecipeExpanding = 1u << 16,
    /// <summary>V5: a local recipe whose total output stoichiometry is strictly less than its total input stoichiometry (synthesis/contraction).</summary>
    RecipeContracting = 1u << 17,
    /// <summary>V5: a local recipe whose total output stoichiometry equals its total input stoichiometry (neutral swap/conversion).</summary>
    RecipeNeutral = 1u << 18,
    /// <summary>V5: a local recipe consuming two or more input terms.</summary>
    RecipeMultiInput = 1u << 19,
    /// <summary>V5: a local recipe spanning more than one distinct cell across its inputs and outputs.</summary>
    RecipeCrossCell = 1u << 20,
    /// <summary>V5: a recruitable spare local recipe (<c>R~</c>).</summary>
    RecruitableRecipe = 1u << 21
}

/// <summary>Index-free observable event kinds used for ordered motifs (11 kinds, so ordered pairs fit one 128-bit mask).</summary>
public enum VesselSkeletonEvent : byte
{
    Entry = 0,
    Exit = 1,
    FlowAccepted = 2,
    TendencyBlocked = 3,
    GateClosed = 4,
    ThresholdCrossed = 5,
    Filled = 6,
    IdentityErased = 7,
    /// <summary>V5: a carrier crossed a pipe, carrying its holds along.</summary>
    Carried = 8,
    /// <summary>V5: a socket's view closed (onset of occlusion).</summary>
    Occluded = 9,
    /// <summary>V5: a local recipe fired.</summary>
    Transformed = 10
}

/// <summary>One observed onset: event kind at a tick at an index-bearing locus (the locus is used only to stutter-collapse
/// and is dropped from the motif, which keeps motifs relabel-invariant).</summary>
public readonly record struct VesselSkeletonOnset(int Tick, VesselSkeletonEvent Kind, int LocusA, int LocusB);

/// <summary>Deterministic, English-free, relabel-invariant structural signature: static skeleton flags, ordered
/// bounded-gap motifs <c>(A ≺ B within lag)</c> as a 128-bit mask (bit <c>EventCount*A + B</c>), and view-reveal
/// motifs <c>RevealedMotifs</c> (bits 0..10: <c>e ≺ Revealed</c>, bits 11..21: <c>Revealed ≺ e</c>, bit 22: any
/// <c>Revealed</c> onset observed, bit 23: <c>Revealed ≺ Revealed</c>).</summary>
public readonly record struct VesselSkeletonSignature(
    VesselSkeletonFlags Flags,
    UInt128 Motifs,
    int Lag,
    bool Observed,
    uint RevealedMotifs = 0)
{
    public const int EventCount = 11;
    public const uint RevealedObservedBit = 1u << 22;
    public const uint RevealedPairBit = 1u << 23;

    public static int Bit(VesselSkeletonEvent a, VesselSkeletonEvent b) => (int)a * EventCount + (int)b;

    public static UInt128 Motif(VesselSkeletonEvent a, VesselSkeletonEvent b) => UInt128.One << Bit(a, b);

    public static uint BeforeRevealedBit(VesselSkeletonEvent a) => 1u << (int)a;

    public static uint AfterRevealedBit(VesselSkeletonEvent b) => 1u << (EventCount + (int)b);

    public bool HasMotif(VesselSkeletonEvent a, VesselSkeletonEvent b) => (Motifs & Motif(a, b)) != 0;

    public bool HasRevealed => (RevealedMotifs & RevealedObservedBit) != 0;

    public bool HasBeforeRevealed(VesselSkeletonEvent a) => (RevealedMotifs & BeforeRevealedBit(a)) != 0;

    public bool HasAfterRevealed(VesselSkeletonEvent b) => (RevealedMotifs & AfterRevealedBit(b)) != 0;

    /// <summary>True iff this machine signature carries every flag and motif a reading projection requires.</summary>
    public bool Satisfies(VesselReadingProjection projection) =>
        (Flags & projection.RequiredFlags) == projection.RequiredFlags
        && (Motifs & projection.MotifHints) == projection.MotifHints;
}

/// <summary>Coarse key a reading projects into the machine signature space: required skeleton flags, ordered motif hints,
/// and the characteristic first/last observable events used to chain sequential compositions.</summary>
public readonly record struct VesselReadingProjection(
    VesselSkeletonFlags RequiredFlags,
    UInt128 MotifHints,
    VesselSkeletonEvent? FirstEvent,
    VesselSkeletonEvent? LastEvent);

/// <summary>Skeleton fingerprint extraction. The trace part is observed strictly through
/// <see cref="VesselReadings.Observe"/> (one <see cref="VesselCertify.Path"/> replay under an optional meter).</summary>
public static class VesselSkeleton
{
    public const int DefaultLag = 3;

    public static VesselSkeletonSignature Extract(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        int lag = DefaultLag,
        VesselIntervention? intervention = null,
        IVesselReplayMeter? meter = null)
    {
        var flags = StaticFlags(machines);
        var iv = intervention ?? VesselIntervention.Factual;
        var (_, ctx, _) = VesselReadings.Observe(machines, ticks, [iv], meter);
        var obs = ctx.Case(iv);
        if (!obs.Executed)
            return new VesselSkeletonSignature(flags, 0, lag, Observed: false);
        var compByTick = ComponentsByTick(obs.Trace!.Snapshots);
        var onsets = Onsets(obs);
        var revealed = RevealedOnsets(obs);
        return new VesselSkeletonSignature(
            flags,
            MotifsOfByTick(onsets, lag, compByTick),
            lag,
            Observed: true,
            RevealedMotifs: RevealedMotifsOfByTick(onsets, revealed, lag, compByTick));
    }

    private static int[][] ComponentsByTick(IReadOnlyList<VesselTickSnapshot> snapshots)
    {
        var result = new int[snapshots.Count][];
        for (var t = 0; t < snapshots.Count; t++)
            result[t] = ComponentOfSnapshot(snapshots[t]);
        return result;
    }

    private static int[] ComponentOfSnapshot(VesselTickSnapshot snap)
    {
        var topos = snap.Topology;
        var n = topos.Count;
        var adj = new List<int>[n];
        for (var i = 0; i < n; i++) adj[i] = [];
        for (var mi = 0; mi < n; mi++)
        {
            var topo = topos[mi];
            foreach (var ep in topo.Proxy.Values)
            {
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n && ep.Peer != mi)
                { adj[mi].Add(ep.Peer); adj[ep.Peer].Add(mi); }
            }
            foreach (var ep in topo.Sockets)
            {
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n && ep.Peer != mi)
                { adj[mi].Add(ep.Peer); adj[ep.Peer].Add(mi); }
            }
            foreach (var carrierId in topo.Holds.Values)
            {
                if (VesselContainment.ParcelHost(snap, carrierId) is { } host && host.Machine >= 0 && host.Machine < n && host.Machine != mi)
                { adj[mi].Add(host.Machine); adj[host.Machine].Add(mi); }
            }
        }
        var comp = new int[n];
        Array.Fill(comp, -1);
        var cid = 0;
        var q = new Queue<int>();
        for (var i = 0; i < n; i++)
        {
            if (comp[i] != -1) continue;
            comp[i] = cid;
            q.Enqueue(i);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                foreach (var nb in adj[cur])
                {
                    if (comp[nb] == -1) { comp[nb] = cid; q.Enqueue(nb); }
                }
            }
            cid++;
        }
        return comp;
    }

    // ---- static skeleton -------------------------------------------------

    public static VesselSkeletonFlags StaticFlags(IReadOnlyList<VesselMachine> machines)
    {
        var f = VesselSkeletonFlags.None;
        foreach (var m in machines)
            f |= MachineFlags(m);
        return f;
    }

    private static bool IsOwnedFinite(VesselMachine m, int c) =>
        c >= 0 && c < m.Cap.Count && m.Cap[c] is not null && !m.Proxy.ContainsKey(c);

    private static bool IsExterior(VesselMachine m, int c) =>
        c >= 0 && c < m.Cap.Count && m.Cap[c] is null && !m.Proxy.ContainsKey(c);

    private static (int Src, int Dst) Ends(VesselPipe p) => p.Neg ? (p.B, p.A) : (p.A, p.B);

    private static int? AtomCell(string? atom)
    {
        if (atom is null || atom.Length < 2 || atom[0] is not ('n' or 'm'))
            return null;
        var digits = atom.AsSpan(1);
        var hash = digits.IndexOf('#');
        if (hash >= 0)
            digits = digits[..hash];
        return int.TryParse(digits, out var c) ? c : null;
    }

    private static VesselSkeletonFlags MachineFlags(VesselMachine m)
    {
        var f = VesselSkeletonFlags.None;
        var live = m.Pipes.Where(p => p.Active || p.Spare).ToList();
        var outDeg = new Dictionary<int, HashSet<int>>();
        var hasIn = new HashSet<int>();
        var hasOut = new HashSet<int>();
        foreach (var p in live)
        {
            var (s, d) = Ends(p);
            if (!outDeg.TryGetValue(s, out var set))
                outDeg[s] = set = [];
            set.Add(d);
            hasOut.Add(s);
            hasIn.Add(d);
            if (IsExterior(m, s)) f |= VesselSkeletonFlags.ExteriorSource;
            if (IsExterior(m, d)) f |= VesselSkeletonFlags.ExteriorSink;
            if (p.Spare) f |= VesselSkeletonFlags.RecruitableSpare;
            if (p.KindMask is not null && m.KindCount > 1) f |= VesselSkeletonFlags.MultiKindFilter;
        }
        for (var c = 0; c < m.Cap.Count; c++)
        {
            if (!IsOwnedFinite(m, c))
                continue;
            if (hasIn.Contains(c) && hasOut.Contains(c)) f |= VesselSkeletonFlags.BoundaryEnclosure;
            if (hasIn.Contains(c) && !hasOut.Contains(c)) f |= VesselSkeletonFlags.OneWayLatch;
            if (m.GetDiscipline(c) != VesselCellDiscipline.Bag) f |= VesselSkeletonFlags.OrderedIndividuals;
        }
        if (outDeg.Values.Any(s => s.Count >= 2))
            f |= VesselSkeletonFlags.BypassRoute;
        if (m.Marks.Any(mk => mk.Kind == VesselMarkKind.Read))
            f |= VesselSkeletonFlags.ThresholdGauge;
        if (m.Sockets.Any(s => !s.Formal)) f |= VesselSkeletonFlags.SignalSocket;
        if (m.Sockets.Any(s => s.Formal) || m.Proxy.Values.Any(e => e.Formal)) f |= VesselSkeletonFlags.OpenSlot;
        if (m.Holds.Count > 0) f |= VesselSkeletonFlags.RideAlongCarrier;
        if (m.SocketGates.Count > 0) f |= VesselSkeletonFlags.ViewGate;
        if (m.Recipes.Count > 0)
        {
            f |= VesselSkeletonFlags.LocalRecipe;
            var recipeConsumed = new HashSet<int>();
            foreach (var r in m.Recipes)
            {
                if (r.Spare)
                    f |= VesselSkeletonFlags.RecruitableRecipe;
                var inSum = 0;
                var outSum = 0;
                var cells = new HashSet<int>();
                foreach (var inp in r.Inputs)
                {
                    inSum += inp.Count;
                    cells.Add(inp.Cell);
                    recipeConsumed.Add(inp.Cell);
                }
                foreach (var outp in r.Outputs)
                {
                    outSum += outp.Count;
                    cells.Add(outp.Cell);
                }
                if (r.Inputs.Count >= 2)
                    f |= VesselSkeletonFlags.RecipeMultiInput;
                if (cells.Count >= 2)
                    f |= VesselSkeletonFlags.RecipeCrossCell;
                if (outSum > inSum)
                    f |= VesselSkeletonFlags.RecipeExpanding;
                else if (outSum < inSum)
                    f |= VesselSkeletonFlags.RecipeContracting;
                else
                    f |= VesselSkeletonFlags.RecipeNeutral;
            }
            foreach (var r in m.Recipes)
            {
                var ioCells = new HashSet<int>();
                foreach (var inp in r.Inputs) ioCells.Add(inp.Cell);
                foreach (var outp in r.Outputs) ioCells.Add(outp.Cell);
                foreach (var g in r.Gates)
                {
                    if (g.Ref.Kind != VesselRefKind.Landmark || g.Ref.Index < 0 || g.Ref.Index >= m.Marks.Count)
                        continue;
                    if (AtomCell(m.Marks[g.Ref.Index].Atom) is not int gc)
                        continue;
                    if (!ioCells.Contains(gc) && IsOwnedFinite(m, gc) && !hasOut.Contains(gc) && !recipeConsumed.Contains(gc))
                        f |= VesselSkeletonFlags.CatalystGate;
                }
            }
        }

        foreach (var p in live)
        {
            var (s, d) = Ends(p);
            foreach (var g in p.Gates.Concat(p.Recruit ?? []))
            {
                if (g.Ref.Kind != VesselRefKind.Landmark || g.Ref.Index < 0 || g.Ref.Index >= m.Marks.Count)
                    continue;
                if (AtomCell(m.Marks[g.Ref.Index].Atom) is not int gc)
                    continue;
                if (gc == s || gc == d)
                    f |= VesselSkeletonFlags.FeedbackCycle;
                else if (IsOwnedFinite(m, gc) && !hasOut.Contains(gc))
                    f |= VesselSkeletonFlags.CatalystGate;
            }
        }
        if (HasDirectedCycle(outDeg))
            f |= VesselSkeletonFlags.FeedbackCycle;
        return f;
    }

    private static bool HasDirectedCycle(Dictionary<int, HashSet<int>> adj)
    {
        var state = new Dictionary<int, int>();
        bool Visit(int u)
        {
            state[u] = 1;
            if (adj.TryGetValue(u, out var next))
            {
                foreach (var v in next)
                {
                    var sv = state.GetValueOrDefault(v);
                    if (sv == 1 || (sv == 0 && Visit(v)))
                        return true;
                }
            }
            state[u] = 2;
            return false;
        }
        foreach (var u in adj.Keys.OrderBy(k => k))
            if (state.GetValueOrDefault(u) == 0 && Visit(u))
                return true;
        return false;
    }

    // ---- observed motifs -------------------------------------------------

    /// <summary>Stutter-collapsed onsets of every observable event kind in one certified case: an event at a locus that was
    /// already active at the previous tick is not a new onset.</summary>
    public static IReadOnlyList<VesselSkeletonOnset> Onsets(VesselCaseObservation obs)
    {
        var onsets = new List<VesselSkeletonOnset>();
        if (!obs.Executed)
            return onsets;
        var prev = new HashSet<(VesselSkeletonEvent, int, int)>();
        var snaps = obs.Trace!.Snapshots;
        for (var t = 1; t <= obs.Horizon && t < snaps.Count; t++)
        {
            var now = new HashSet<(VesselSkeletonEvent, int, int)>();
            foreach (var x in obs.Transfers)
            {
                if (x.Tick != t)
                    continue;
                now.Add((VesselSkeletonEvent.FlowAccepted, x.PipeMachine, x.Pipe));
                if (x.SrcOwnerMachine == x.DstOwnerMachine && x.SrcOwnerCell == x.DstOwnerCell)
                    continue;
                if (IsFiniteOwner(snaps[t], x.DstOwnerMachine, x.DstOwnerCell))
                    now.Add((VesselSkeletonEvent.Entry, x.DstOwnerMachine, x.DstOwnerCell));
                if (IsFiniteOwner(snaps[t], x.SrcOwnerMachine, x.SrcOwnerCell))
                    now.Add((VesselSkeletonEvent.Exit, x.SrcOwnerMachine, x.SrcOwnerCell));
            }
            foreach (var u in obs.UnitTransfers)
                if (u.Tick == t && u.IdErased)
                    now.Add((VesselSkeletonEvent.IdentityErased, u.DstOwnerMachine, u.DstOwnerCell));
            foreach (var (pm, p) in obs.TendencyBlockedPipes(t))
                now.Add((VesselSkeletonEvent.TendencyBlocked, pm, p));
            foreach (var e in obs.Events)
                if (e.Tick == t && e.Kind == VesselPressureKind.GateClosed && e.Pipe is int gp)
                    now.Add((VesselSkeletonEvent.GateClosed, e.Machine, gp));
            foreach (var u in obs.UnitTransfers)
                if (u.Tick == t && u.SrcParcelId > 0 && IsCarrier(snaps[t - 1], u.SrcParcelId))
                    now.Add((VesselSkeletonEvent.Carried, u.DstOwnerMachine, u.SrcParcelId));
            foreach (var v in obs.ViewDetails)
                if (v.Tick == t)
                    now.Add((VesselSkeletonEvent.Occluded, v.ObserverMachine, v.Socket));
            foreach (var f in obs.RecipeFirings)
                if (f.Tick == t)
                    now.Add((VesselSkeletonEvent.Transformed, f.Machine, f.Recipe));
            for (var mi = 0; mi < snaps[t].States.Count; mi++)
            {
                var lNow = snaps[t].States[mi].L;
                var lPrev = snaps[t - 1].States[mi].L;
                for (var k = 0; k < lNow.Length && k < lPrev.Length; k++)
                    if (lNow[k] != lPrev[k] && lNow[k] != VesselWords.AllMask && lPrev[k] != VesselWords.AllMask)
                        now.Add((VesselSkeletonEvent.ThresholdCrossed, mi, k));
                var topo = snaps[t].Topology[mi];
                for (var c = 0; c < topo.Cap.Count; c++)
                {
                    if (topo.Cap[c] is not int cap || topo.Proxy.ContainsKey(c))
                        continue;
                    if (c < snaps[t].States[mi].N.Length && snaps[t].States[mi].N[c] == cap
                        && (c >= snaps[t - 1].States[mi].N.Length || snaps[t - 1].States[mi].N[c] != cap))
                        now.Add((VesselSkeletonEvent.Filled, mi, c));
                }
            }
            foreach (var key in now.OrderBy(k => (int)k.Item1).ThenBy(k => k.Item2).ThenBy(k => k.Item3))
                if (!prev.Contains(key))
                    onsets.Add(new VesselSkeletonOnset(t, key.Item1, key.Item2, key.Item3));
            prev = now;
        }
        return onsets;
    }

    /// <summary>Stutter-collapsed view-reopen onsets: <c>(tick, observerMachine, socket)</c> whenever a socket that was
    /// occluded at <c>t - 1</c> is no longer occluded at <c>t</c>.</summary>
    public static IReadOnlyList<(int Tick, int Machine, int Socket)> RevealedOnsets(VesselCaseObservation obs)
    {
        var result = new List<(int Tick, int Machine, int Socket)>();
        if (!obs.Executed)
            return result;
        var byTick = new Dictionary<int, HashSet<(int Machine, int Socket)>>();
        foreach (var v in obs.ViewDetails)
        {
            if (!byTick.TryGetValue(v.Tick, out var set))
                byTick[v.Tick] = set = [];
            set.Add((v.ObserverMachine, v.Socket));
        }
        var prev = byTick.GetValueOrDefault(0) ?? [];
        var lastSnap = obs.Trace!.Snapshots.Count - 1;
        var maxTick = obs.Horizon < lastSnap ? obs.Horizon : lastSnap;
        for (var t = 1; t <= maxTick; t++)
        {
            var now = byTick.GetValueOrDefault(t) ?? [];
            foreach (var old in prev.OrderBy(k => k.Machine).ThenBy(k => k.Socket))
            {
                if (!now.Contains(old))
                    result.Add((t, old.Machine, old.Socket));
            }
            prev = now;
        }
        return result;
    }

    private static uint RevealedMotifsOfByTick(
        IReadOnlyList<VesselSkeletonOnset> onsets,
        IReadOnlyList<(int Tick, int Machine, int Socket)> revealed,
        int lag,
        int[][] compByTick)
    {
        if (revealed.Count == 0)
            return 0;
        bool SameComp(int tick, int ma, int mb)
        {
            if (ma == mb) return true;
            if (tick < 0 || tick >= compByTick.Length) return false;
            var c = compByTick[tick];
            return ma >= 0 && ma < c.Length && mb >= 0 && mb < c.Length && c[ma] == c[mb];
        }
        var mask = VesselSkeletonSignature.RevealedObservedBit;
        foreach (var r in revealed)
        {
            foreach (var o in onsets)
            {
                var dt = r.Tick - o.Tick;
                if (dt > 0 && dt <= lag && SameComp(o.Tick, o.LocusA, r.Machine) && SameComp(r.Tick, o.LocusA, r.Machine))
                    mask |= VesselSkeletonSignature.BeforeRevealedBit(o.Kind);
                else if (dt < 0 && -dt <= lag && SameComp(r.Tick, r.Machine, o.LocusA) && SameComp(o.Tick, r.Machine, o.LocusA))
                    mask |= VesselSkeletonSignature.AfterRevealedBit(o.Kind);
            }
        }
        for (var i = 0; i < revealed.Count; i++)
        {
            for (var j = i + 1; j < revealed.Count; j++)
            {
                var gap = revealed[j].Tick - revealed[i].Tick;
                if (gap > 0 && gap <= lag
                    && SameComp(revealed[i].Tick, revealed[i].Machine, revealed[j].Machine)
                    && SameComp(revealed[j].Tick, revealed[i].Machine, revealed[j].Machine))
                    mask |= VesselSkeletonSignature.RevealedPairBit;
            }
        }
        return mask;
    }

    private static bool IsCarrier(VesselTickSnapshot snap, int parcelId)
    {
        foreach (var topo in snap.Topology)
            foreach (var id in topo.Holds.Values)
                if (id == parcelId)
                    return true;
        return false;
    }

    private static bool IsFiniteOwner(VesselTickSnapshot snap, int m, int c) =>
        m >= 0 && m < snap.Topology.Count && c >= 0 && c < snap.Topology[m].Cap.Count && snap.Topology[m].Cap[c] is not null;

    /// <summary>Ordered bounded-gap motifs scoped to the same connected machine component (or same machine when
    /// <paramref name="componentOfMachine"/> is null): <c>A ≺ B</c> iff some onset of A at <c>ta</c> and some onset
    /// of B at <c>tb</c> in the same component satisfy <c>ta &lt; tb &lt;= ta + lag</c>. Unrelated disconnected
    /// machines never generate false cross-machine motifs.</summary>
    public static UInt128 MotifsOf(IEnumerable<VesselSkeletonOnset> onsets, int lag, IReadOnlyList<int>? componentOfMachine = null)
    {
        int GroupOf(int machine) => componentOfMachine is not null && machine >= 0 && machine < componentOfMachine.Count
            ? componentOfMachine[machine]
            : machine;
        var list = onsets.OrderBy(o => o.Tick).ToList();
        UInt128 mask = 0;
        for (var i = 0; i < list.Count; i++)
        {
            var gi = GroupOf(list[i].LocusA);
            for (var j = i + 1; j < list.Count; j++)
            {
                var gap = list[j].Tick - list[i].Tick;
                if (gap <= 0)
                    continue;
                if (gap > lag)
                    break;
                if (GroupOf(list[j].LocusA) != gi)
                    continue;
                mask |= VesselSkeletonSignature.Motif(list[i].Kind, list[j].Kind);
            }
        }
        return mask;
    }

    private static UInt128 MotifsOfByTick(IEnumerable<VesselSkeletonOnset> onsets, int lag, int[][] compByTick)
    {
        bool SameComp(int tick, int ma, int mb)
        {
            if (ma == mb) return true;
            if (tick < 0 || tick >= compByTick.Length) return false;
            var c = compByTick[tick];
            return ma >= 0 && ma < c.Length && mb >= 0 && mb < c.Length && c[ma] == c[mb];
        }
        var list = onsets.OrderBy(o => o.Tick).ToList();
        UInt128 mask = 0;
        for (var i = 0; i < list.Count; i++)
        {
            for (var j = i + 1; j < list.Count; j++)
            {
                var gap = list[j].Tick - list[i].Tick;
                if (gap <= 0)
                    continue;
                if (gap > lag)
                    break;
                if (!SameComp(list[i].Tick, list[i].LocusA, list[j].LocusA)
                    || !SameComp(list[j].Tick, list[i].LocusA, list[j].LocusA))
                    continue;
                mask |= VesselSkeletonSignature.Motif(list[i].Kind, list[j].Kind);
            }
        }
        return mask;
    }

    // ---- reading -> signature projection -----------------------------------

    /// <summary>Projects a reading into the machine signature space (required static flags + ordered motif hints).</summary>
    public static VesselReadingProjection Project(VesselReading reading) => reading switch
    {
        VesselThen then => Sequence(Project(then.First), Project(then.Second)),
        VesselAllOf all => all.Members.Select(Project).Aggregate(Empty, Union),
        VesselAnyOf => Empty, // a disjunction guarantees no particular member's skeleton
        VesselNot => Empty,   // absence carries no positive skeleton
        VesselHoldsAt h => FromPredicate(h.Predicate),
        VesselOccursIn o when o.Min <= 0 => Empty,
        VesselOccursIn o => FromPredicate(o.Predicate) is var p && o.Min >= 2 && !o.Predicate.IsPulse && p.FirstEvent is VesselSkeletonEvent e
            ? p with { MotifHints = p.MotifHints | VesselSkeletonSignature.Motif(e, e) }
            : FromPredicate(o.Predicate),
        VesselTraverse => Chain(VesselSkeletonFlags.BoundaryEnclosure, VesselSkeletonEvent.Entry, VesselSkeletonEvent.Exit),
        VesselBetween => Chain(VesselSkeletonFlags.OrderedIndividuals, VesselSkeletonEvent.Exit, VesselSkeletonEvent.Entry),
        VesselBypass => new(VesselSkeletonFlags.BypassRoute, 0, VesselSkeletonEvent.Entry, VesselSkeletonEvent.Entry),
        VesselIncompleteOngoing => Chain(VesselSkeletonFlags.OrderedIndividuals | VesselSkeletonFlags.BoundaryEnclosure, VesselSkeletonEvent.Exit, VesselSkeletonEvent.Entry),
        VesselPersists p => FromPredicate(p.Predicate),
        VesselAlready a => FromPredicate(a.Predicate),
        VesselNotYet => Empty,
        VesselJustOccurred j => FromPredicate(j.Predicate),
        VesselUntil u => Sequence(FromPredicate(u.State), FromPredicate(u.Stop)),
        VesselWhileNot w => FromPredicate(w.State),
        VesselInTime i => FromPredicate(i.Predicate),
        VesselInTimeByBoundary ib => Sequence(FromPredicate(ib.Predicate), FromPredicate(ib.ClosingBoundary)),
        VesselThreshold => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.Entry, VesselSkeletonEvent.Entry),
        VesselBlockedOffer => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.TendencyBlocked),
        VesselPrevent => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.TendencyBlocked),
        VesselEnablement => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.FlowAccepted, VesselSkeletonEvent.Entry),
        VesselWithInstrument => new(VesselSkeletonFlags.CatalystGate, 0, VesselSkeletonEvent.FlowAccepted, VesselSkeletonEvent.FlowAccepted),
        VesselDespite d => FromPredicate(d.Outcome),
        VesselWithoutInstrument wi => FromPredicate(wi.Outcome),
        VesselIndividualMatch => new(VesselSkeletonFlags.OrderedIndividuals, 0, null, null),
        VesselOneMore => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.Entry, VesselSkeletonEvent.Entry),
        VesselCompareCounts or VesselRatio => Empty, // pure state comparisons carry no ordered skeleton
        VesselBecause b => FromPredicate(b.Outcome),
        _ => Empty
    };

    private static readonly VesselReadingProjection Empty = new(VesselSkeletonFlags.None, 0, null, null);

    private static VesselReadingProjection Chain(VesselSkeletonFlags flags, VesselSkeletonEvent first, VesselSkeletonEvent last) =>
        new(flags, VesselSkeletonSignature.Motif(first, last), first, last);

    private static VesselReadingProjection Union(VesselReadingProjection a, VesselReadingProjection b) =>
        new(a.RequiredFlags | b.RequiredFlags, a.MotifHints | b.MotifHints, a.FirstEvent ?? b.FirstEvent, b.LastEvent ?? a.LastEvent);

    private static VesselReadingProjection Sequence(VesselReadingProjection a, VesselReadingProjection b)
    {
        var u = Union(a, b);
        var hint = a.LastEvent is VesselSkeletonEvent x && b.FirstEvent is VesselSkeletonEvent y
            ? VesselSkeletonSignature.Motif(x, y)
            : UInt128.Zero;
        return u with { MotifHints = u.MotifHints | hint, FirstEvent = a.FirstEvent ?? b.FirstEvent, LastEvent = b.LastEvent ?? a.LastEvent };
    }

    private static VesselReadingProjection FromPredicate(VesselTickPredicate p) => p switch
    {
        VesselArrival => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.Entry, VesselSkeletonEvent.Entry),
        VesselDeparture => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.Exit, VesselSkeletonEvent.Exit),
        VesselPipeFlow => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.FlowAccepted, VesselSkeletonEvent.FlowAccepted),
        VesselTendencyBlocked => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.TendencyBlocked),
        VesselFull => new(VesselSkeletonFlags.None, 0, VesselSkeletonEvent.Filled, VesselSkeletonEvent.Filled),
        VesselTrackedIn => new(VesselSkeletonFlags.OrderedIndividuals, 0, VesselSkeletonEvent.Entry, VesselSkeletonEvent.Entry),
        VesselSocketWordIn or VesselSocketUnread => new(VesselSkeletonFlags.SignalSocket, 0, null, null),
        VesselInRegion or VesselRegionParcelCount or VesselRegionEveryParcelHasKind => Empty,
        VesselViewOccluded => new(VesselSkeletonFlags.ViewGate, 0, VesselSkeletonEvent.Occluded, VesselSkeletonEvent.Occluded),
        VesselRecipeFired => new(VesselSkeletonFlags.LocalRecipe, 0, VesselSkeletonEvent.Transformed, VesselSkeletonEvent.Transformed),
        VesselRecipeBlocked => new(VesselSkeletonFlags.LocalRecipe, 0, null, null),
        _ => Empty
    };
}

/// <summary>"A, then B": both readings are Met and A's witness tick is strictly before B's.</summary>
public sealed record VesselThen(VesselReading First, VesselReading Second) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var a = First.Evaluate(ctx);
        var b = Second.Evaluate(ctx);
        var both = VesselKleene.And(a, b);
        if (!both.IsMet)
            return both;
        if (a.WitnessTick is not int ta || b.WitnessTick is not int tb)
            return VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
        return VesselReadingResult.Of(ta < tb, tb);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [.. First.Interventions(), .. Second.Interventions()];
}
