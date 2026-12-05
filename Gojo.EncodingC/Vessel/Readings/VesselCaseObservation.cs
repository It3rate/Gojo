using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>A complete counterfactual case: the full probe edit list applied to the caller's program
/// (fiat probe edits are allowed here, exactly as in <see cref="VesselGoalCase.Probe"/>).
/// Two interventions are the same case iff their canonical <see cref="Key"/> is equal.</summary>
public sealed record VesselIntervention(IReadOnlyList<VesselTimedEdit> Edits)
{
    public static VesselIntervention Factual { get; } = new([]);

    public string Key => string.Join("|", Edits.Select(e => $"{e.MachineIndex}@{e.AtTick}:{e.Edit.Trim()}"));

    public static VesselIntervention Of(params VesselTimedEdit[] edits) => new(edits);

    /// <summary>Concatenates two complete probe lists (used to remove two causes at once).</summary>
    public static VesselIntervention Union(VesselIntervention a, VesselIntervention b) => new([.. a.Edits, .. b.Edits]);
}

/// <summary>Per-tick pipe structural metadata captured via Core <see cref="VesselEdits.TryApply"/>.</summary>
internal readonly record struct VesselPipeMeta(int A, int B, int Cost, bool Neg, VesselRef? Use, int KindMask, bool HasFormalSocketRef);

/// <summary>Read-only view of ONE certified case (one entry of a <see cref="VesselPathCertificate"/>):
/// per-tick snapshots, accepted transfers, unit transfers, and pressure events.
/// Every accessor reports an honest unknown cause instead of guessing.</summary>
public sealed class VesselCaseObservation
{
    private readonly VesselPipeMeta[][][] _pipesByTick;
    private readonly bool[] _editedTicks;
    private HashSet<int>? _knownParcelIds;

    public int Horizon { get; }
    public VesselUnknownCause CaseCause { get; }
    public VesselPressureTrace? Trace { get; }

    internal VesselCaseObservation(
        int horizon,
        VesselUnknownCause caseCause,
        VesselPressureTrace? trace,
        VesselPipeMeta[][][] pipesByTick,
        bool[] editedTicks)
    {
        Horizon = horizon;
        CaseCause = caseCause;
        Trace = trace;
        _pipesByTick = pipesByTick;
        _editedTicks = editedTicks;
    }

    public bool Executed => CaseCause == VesselUnknownCause.None && Trace is not null;

    public IReadOnlyList<VesselAcceptedTransfer> Transfers => Trace?.Transfers ?? [];
    public IReadOnlyList<VesselTypedAcceptedTransfer> TypedTransfers => Trace?.TypedTransfers ?? [];
    public IReadOnlyList<VesselUnitTransfer> UnitTransfers => Trace?.UnitTransfers ?? [];
    public IReadOnlyList<VesselPressure> Events => Trace?.Events ?? [];
    public IReadOnlyList<VesselIdPressureDetail> IdentityDetails => Trace?.IdentityDetails ?? [];
    public IReadOnlyList<VesselRecipeFiring> RecipeFirings => Trace?.RecipeFirings ?? [];
    public IReadOnlyList<VesselRecipeDetail> RecipeDetails => Trace?.RecipeDetails ?? [];
    public IReadOnlyList<VesselViewDetail> ViewDetails => Trace?.ViewDetails ?? [];

    /// <summary>The recorded post-tick frame at <paramref name="t"/>, or null when that tick was not observed.</summary>
    public VesselTickSnapshot? SnapshotAt(int t) => TickCause(t) == VesselUnknownCause.None ? Trace!.Snapshots[t] : null;

    /// <summary>Validates that tracked individual <paramref name="parcelId"/> is a positive ID bound in this case.</summary>
    public VesselUnknownCause ValidateParcelId(int parcelId)
    {
        if (parcelId <= 0)
            return VesselUnknownCause.Refused;
        if (!Executed)
            return CaseCause == VesselUnknownCause.None ? VesselUnknownCause.Refused : CaseCause;
        if (_knownParcelIds is null)
        {
            var ids = new HashSet<int>();
            if (Trace!.Snapshots.Count > 0)
            {
                foreach (var st in Trace.Snapshots[0].States)
                {
                    if (st.Parcels is null)
                        continue;
                    foreach (var cell in st.Parcels)
                        foreach (var p in cell)
                            if (p.Id > 0)
                                ids.Add(p.Id);
                }
            }
            foreach (var u in UnitTransfers)
            {
                if (u.SrcParcelId > 0) ids.Add(u.SrcParcelId);
                if (u.DstParcelId > 0) ids.Add(u.DstParcelId);
            }
            _knownParcelIds = ids;
        }
        return _knownParcelIds.Contains(parcelId) ? VesselUnknownCause.None : VesselUnknownCause.AbsentRole;
    }

    /// <summary>Validates pipe <c>(machine, pipe)</c> at tick <paramref name="t"/>, distinguishing missing pipe
    /// (<see cref="VesselUnknownCause.AbsentRole"/>) and unbound formal endpoint/socket (<see cref="VesselUnknownCause.OpenSlot"/>).</summary>
    public VesselUnknownCause ResolvePipe(int t, int machine, int pipe)
    {
        var tc = TickCause(t);
        if (tc != VesselUnknownCause.None)
            return tc;
        if (t >= _pipesByTick.Length)
            return VesselUnknownCause.Unobserved;
        var byM = _pipesByTick[t];
        if (machine < 0 || machine >= byM.Length || pipe < 0 || pipe >= byM[machine].Length)
            return VesselUnknownCause.AbsentRole;
        var pm = byM[machine][pipe];
        var topo = Snap(t).Topology[machine];
        if (pm.HasFormalSocketRef)
            return VesselUnknownCause.OpenSlot;
        if ((topo.Proxy.TryGetValue(pm.A, out var epA) && (epA.Formal || !topo.ResolvedProxyOwners.TryGetValue(pm.A, out var oA) || oA is null))
            || (topo.Proxy.TryGetValue(pm.B, out var epB) && (epB.Formal || !topo.ResolvedProxyOwners.TryGetValue(pm.B, out var oB) || oB is null)))
            return VesselUnknownCause.OpenSlot;
        if (t > 0)
        {
            foreach (var e in Events)
            {
                if (e.Tick == t && e.Machine == machine && e.Pipe == pipe
                    && e.Kind is VesselPressureKind.UnboundFormalProxy or VesselPressureKind.UnboundFormalSocket)
                    return VesselUnknownCause.OpenSlot;
            }
        }
        return VesselUnknownCause.None;
    }

    /// <summary>Validates that tick <paramref name="t"/> was observed; returns the unknown cause otherwise.</summary>
    public VesselUnknownCause TickCause(int t)
    {
        if (!Executed)
            return CaseCause == VesselUnknownCause.None ? VesselUnknownCause.Refused : CaseCause;
        if (t < 0 || t > Horizon || t >= Trace!.Snapshots.Count)
            return VesselUnknownCause.Unobserved;
        return VesselUnknownCause.None;
    }

    private VesselTickSnapshot Snap(int t) => Trace!.Snapshots[t];

    /// <summary>Resolves <c>(machine, cell)</c> at tick <paramref name="t"/> to its owner cell (including exterior cells
    /// when <paramref name="allowExterior"/> is true), or an unknown cause.</summary>
    public VesselUnknownCause ResolveCell(int t, int machine, int cell, out int ownerMachine, out int ownerCell, bool allowExterior = false)
    {
        ownerMachine = -1;
        ownerCell = -1;
        var tc = TickCause(t);
        if (tc != VesselUnknownCause.None)
            return tc;
        var snap = Snap(t);
        if (machine < 0 || machine >= snap.Topology.Count)
            return VesselUnknownCause.AbsentRole;
        var topo = snap.Topology[machine];
        if (cell < 0 || cell >= topo.Cap.Count)
            return VesselUnknownCause.AbsentRole;
        if (topo.Proxy.TryGetValue(cell, out var ep))
        {
            if (ep.Formal)
                return VesselUnknownCause.OpenSlot;
            if (!topo.ResolvedProxyOwners.TryGetValue(cell, out var owner) || owner is null)
                return VesselUnknownCause.OpenSlot;
            (ownerMachine, ownerCell) = owner.Value;
        }
        else
        {
            ownerMachine = machine;
            ownerCell = cell;
        }
        if (ownerMachine < 0 || ownerMachine >= snap.Topology.Count || ownerCell >= snap.Topology[ownerMachine].Cap.Count)
            return VesselUnknownCause.AbsentRole;
        if (!allowExterior && snap.Topology[ownerMachine].Cap[ownerCell] is null)
            return VesselUnknownCause.Unobserved; // the exterior holds no observable count
        return VesselUnknownCause.None;
    }

    /// <summary>Owned count (or per-kind count, mapped cleanly through bound proxy kind maps) of a cell at tick <paramref name="t"/>.
    /// Querying a local kind across a <see cref="VesselSeamKind.CollapseToBulk"/> proxy returns <see cref="VesselUnknownCause.Unobserved"/>.</summary>
    public VesselUnknownCause Count(int t, int machine, int cell, int? kind, out int count)
    {
        count = 0;
        var cause = ResolveCell(t, machine, cell, out var om, out var oc);
        if (cause != VesselUnknownCause.None)
            return cause;
        var snap = Snap(t);
        var st = snap.States[om];
        if (kind is int localK)
        {
            var localTopo = snap.Topology[machine];
            var ownerTopo = snap.Topology[om];
            if (localK < 0 || localK >= localTopo.KindCount)
                return VesselUnknownCause.AbsentRole;
            var ownerK = localK;
            if (localTopo.Proxy.TryGetValue(cell, out var ep) && !ep.Formal)
            {
                int[]? explicitMap = localTopo.ProxyKindMaps.TryGetValue(cell, out var pm) ? pm : null;
                if (!VesselStitch.TryClassifyKindMap(localTopo.KindCount, ownerTopo.KindCount, explicitMap, out var seamKind, out var rmap))
                    return VesselUnknownCause.Refused;
                if (seamKind == VesselSeamKind.CollapseToBulk)
                    return VesselUnknownCause.Unobserved;
                ownerK = rmap[localK];
            }
            if (ownerK < 0 || ownerK >= ownerTopo.KindCount)
                return VesselUnknownCause.AbsentRole;
            if (st.Vec is { } vec && oc < vec.Length)
                count = vec[oc][ownerK];
            else
                count = ownerK == 0 ? st.N[oc] : 0;
            return VesselUnknownCause.None;
        }
        count = st.N[oc];
        return VesselUnknownCause.None;
    }

    /// <summary>Finite capacity of a cell (unknown for the exterior).</summary>
    public VesselUnknownCause Capacity(int t, int machine, int cell, out int cap)
    {
        cap = 0;
        var cause = ResolveCell(t, machine, cell, out var om, out var oc);
        if (cause != VesselUnknownCause.None)
            return cause;
        cap = Snap(t).Topology[om].Cap[oc]!.Value;
        return VesselUnknownCause.None;
    }

    /// <summary>Tracked (positive-ID) parcels held in a cell at tick <paramref name="t"/>, head first.
    /// Bag cells hold no tracked identity (Rule B erasure), so their tracked list is empty.</summary>
    public VesselUnknownCause TrackedParcels(int t, int machine, int cell, out IReadOnlyList<VesselParcel> parcels)
    {
        parcels = [];
        var cause = ResolveCell(t, machine, cell, out var om, out var oc);
        if (cause != VesselUnknownCause.None)
            return cause;
        var snap = Snap(t);
        var topo = snap.Topology[om];
        var disc = oc < topo.Disciplines.Count ? topo.Disciplines[oc] : VesselCellDiscipline.Bag;
        if (disc == VesselCellDiscipline.Bag)
            return VesselUnknownCause.None;
        var lists = snap.States[om].Parcels;
        if (lists is null || oc >= lists.Length)
            return VesselUnknownCause.None;
        var list = lists[oc];
        if (disc == VesselCellDiscipline.Lifo)
        {
            var rev = new List<VesselParcel>(list.Count);
            for (var i = list.Count - 1; i >= 0; i--)
                if (list[i].Id > 0) rev.Add(list[i]);
            parcels = rev;
        }
        else
        {
            parcels = list.Where(p => p.Id > 0).ToList();
        }
        return VesselUnknownCause.None;
    }

    /// <summary>Socket word of <paramref name="machine"/> at tick <paramref name="t"/>.</summary>
    public VesselUnknownCause SocketWord(int t, int machine, int socket, out int word)
    {
        word = VesselWords.AllMask;
        var tc = TickCause(t);
        if (tc != VesselUnknownCause.None)
            return tc;
        var snap = Snap(t);
        if (machine < 0 || machine >= snap.Topology.Count)
            return VesselUnknownCause.AbsentRole;
        var sockets = snap.Topology[machine].Sockets;
        if (socket < 0 || socket >= sockets.Count)
            return VesselUnknownCause.AbsentRole;
        if (sockets[socket].Formal)
            return VesselUnknownCause.OpenSlot;
        if (snap.States[machine].IsSocketOccluded(socket))
            return VesselUnknownCause.Occluded;
        var k = snap.States[machine].K;
        word = socket < k.Length ? k[socket] : VesselWords.AllMask;
        return VesselUnknownCause.None;
    }

    /// <summary>Accepted units crossing INTO owner cell <c>(machine, cell)</c> from a different cell during tick <paramref name="t"/>.</summary>
    public int ArrivalsAt(int t, int machine, int cell, int? parcelId)
    {
        if (parcelId is int id)
        {
            var n = 0;
            foreach (var u in UnitTransfers)
                if (u.Tick == t && u.DstOwnerMachine == machine && u.DstOwnerCell == cell && u.DstParcelId == id && !u.IdErased
                    && (u.SrcOwnerMachine != machine || u.SrcOwnerCell != cell))
                    n++;
            return n;
        }
        var total = 0;
        foreach (var x in Transfers)
            if (x.Tick == t && x.DstOwnerMachine == machine && x.DstOwnerCell == cell
                && (x.SrcOwnerMachine != machine || x.SrcOwnerCell != cell))
                total += x.Amount;
        return total;
    }

    /// <summary>Accepted units crossing OUT of owner cell <c>(machine, cell)</c> to a different cell during tick <paramref name="t"/>.</summary>
    public int DeparturesAt(int t, int machine, int cell, int? parcelId)
    {
        if (parcelId is int id)
        {
            var n = 0;
            foreach (var u in UnitTransfers)
                if (u.Tick == t && u.SrcOwnerMachine == machine && u.SrcOwnerCell == cell && u.SrcParcelId == id
                    && (u.DstOwnerMachine != machine || u.DstOwnerCell != cell))
                    n++;
            return n;
        }
        var total = 0;
        foreach (var x in Transfers)
            if (x.Tick == t && x.SrcOwnerMachine == machine && x.SrcOwnerCell == cell
                && (x.DstOwnerMachine != machine || x.DstOwnerCell != cell))
                total += x.Amount;
        return total;
    }

    /// <summary>Accepted units carried by pipe <c>(machine, pipe)</c> during tick <paramref name="t"/>.</summary>
    public int PipeFlowAt(int t, int machine, int pipe)
    {
        var total = 0;
        foreach (var x in Transfers)
            if (x.Tick == t && x.PipeMachine == machine && x.Pipe == pipe)
                total += x.Amount;
        return total;
    }

    /// <summary>True iff pipe <c>(machine, pipe)</c> offered material during tick <paramref name="t"/> and was held back.</summary>
    public bool TendencyBlockedAt(int t, int machine, int pipe) =>
        TendencyBlockedResult(t, machine, pipe).IsMet;

    /// <summary>Three-valued tendency-blocked reading for pipe <c>(machine, pipe)</c> at tick <paramref name="t"/>:
    /// validates pipe existence and open slots, witnesses room/order backlogs directly, and checks whether a closed gate
    /// or inactive spare's compiled source could pay the pipe's cost and kind mask at the start of tick <paramref name="t"/>
    /// (reconstructing exact post-edit stock via conservation when timed edits ran at <paramref name="t"/>).</summary>
    public VesselReadingResult TendencyBlockedResult(int t, int machine, int pipe)
    {
        var pc = ResolvePipe(t, machine, pipe);
        if (pc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(pc);
        if (t == 0)
            return VesselReadingResult.Unmet(0);
        foreach (var d in IdentityDetails)
        {
            if (d.Tick == t && d.Machine == machine && d.Pipe == pipe
                && d.Kind is VesselIdPressureKind.HeadBlocked or VesselIdPressureKind.OrderHeld or VesselIdPressureKind.BlockedByOrder
                    or VesselIdPressureKind.HoldInMotion or VesselIdPressureKind.CarrierErasureHeld or VesselIdPressureKind.ContainmentDepth)
                return VesselReadingResult.Met(t);
        }
        var unknownCause = VesselUnknownCause.None;
        foreach (var e in Events)
        {
            if (e.Tick != t || e.Machine != machine || e.Pipe != pipe)
                continue;
            switch (e.Kind)
            {
                case VesselPressureKind.BlockedByRoom:
                case VesselPressureKind.RoomShort:
                case VesselPressureKind.RoomContested:
                    if (e.Amount > 0)
                        return VesselReadingResult.Met(t);
                    break;
                case VesselPressureKind.GateClosed:
                case VesselPressureKind.SpareInactive:
                    var held = SourceHeldStockResult(t, machine, pipe);
                    if (held.IsMet)
                        return VesselReadingResult.Met(t);
                    if (held.IsUnknown && unknownCause == VesselUnknownCause.None)
                        unknownCause = held.Cause;
                    break;
            }
        }
        return unknownCause != VesselUnknownCause.None
            ? VesselReadingResult.Unknown(unknownCause)
            : VesselReadingResult.Unmet(t);
    }

    /// <summary>All pipes (as <c>(machine, pipe)</c>) holding back a real tendency during tick <paramref name="t"/>.</summary>
    public IEnumerable<(int Machine, int Pipe)> TendencyBlockedPipes(int t)
    {
        var seen = new HashSet<(int, int)>();
        foreach (var d in IdentityDetails)
        {
            if (d.Tick != t || d.Pipe is not int p)
                continue;
            if (seen.Add((d.Machine, p)) && TendencyBlockedAt(t, d.Machine, p))
                yield return (d.Machine, p);
        }
        foreach (var e in Events)
        {
            if (e.Tick != t || e.Pipe is not int p)
                continue;
            if (seen.Add((e.Machine, p)) && TendencyBlockedAt(t, e.Machine, p))
                yield return (e.Machine, p);
        }
    }

    private VesselReadingResult SourceHeldStockResult(int t, int machine, int pipe)
    {
        if (t <= 0 || t >= _pipesByTick.Length)
            return VesselReadingResult.Unmet(t);
        var byM = _pipesByTick[t];
        if (machine < 0 || machine >= byM.Length || pipe < 0 || pipe >= byM[machine].Length)
            return VesselReadingResult.Unmet(t);
        var pm = byM[machine][pipe];
        var edited = t < _editedTicks.Length && _editedTicks[t];
        var pre = PreTick(t);
        if (pm.Use is VesselRef useRef)
        {
            if (edited && pre is null)
                return VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
            var step = ReadUseStep(pre?.States[machine] ?? (TickCause(t - 1) == VesselUnknownCause.None ? Snap(t - 1).States[machine] : null), useRef, pm.Neg);
            if (step > 0) return VesselReadingResult.Of(EndpointCanPay(t, machine, pm.A, pm.KindMask, pm.Cost, edited: pre is not null), t);
            if (step < 0) return VesselReadingResult.Of(EndpointCanPay(t, machine, pm.B, pm.KindMask, pm.Cost, edited: pre is not null), t);
            return VesselReadingResult.Unmet(t);
        }
        var src = pm.Neg ? pm.B : pm.A;
        return VesselReadingResult.Of(EndpointCanPay(t, machine, src, pm.KindMask, pm.Cost, edited), t);
    }

    /// <summary>The exact recorded start-of-tick frame of an edited tick (after <c>Apply(t)</c>), when Core captured one.</summary>
    private VesselTickSnapshot? PreTick(int t) =>
        Executed && Trace!.PreTickSnapshots.TryGetValue(t, out var pre) ? pre : null;

    private static int ReadUseStep(VesselMachineState? st, VesselRef useRef, bool neg)
    {
        if (st is null)
            return 0;
        var word = useRef.Kind switch
        {
            VesselRefKind.Landmark when useRef.Index >= 0 && useRef.Index < st.L.Length => st.L[useRef.Index],
            VesselRefKind.Goal when useRef.Index >= 0 && useRef.Index < st.GWord.Length => st.GWord[useRef.Index],
            VesselRefKind.Socket when useRef.Index >= 0 && useRef.Index < st.K.Length => st.K[useRef.Index],
            _ => VesselWords.AllMask
        };
        var single = VesselWords.Single(word);
        if (single is null)
            return 0;
        var w = neg ? VesselWords.ReorientWord(single.Value) : single.Value;
        return (w & 1) == 0 ? 0 : ((w & 2) != 0 ? 1 : -1);
    }

    private bool EndpointCanPay(int tick, int machine, int localCell, int pipeMask, int cost, bool edited)
    {
        // An edited tick with a recorded pre-tick frame reads that exact frame (topology after the edit, stock before the tick).
        var pre = edited ? PreTick(tick) : null;
        var topoTick = edited ? tick : tick - 1;
        if (ResolveCell(topoTick, machine, localCell, out var om, out var oc, allowExterior: true) != VesselUnknownCause.None)
            return false;
        var snap = pre ?? Snap(topoTick);
        if (pre is not null)
            edited = false;
        var localTopo = snap.Topology[machine];
        var ownerTopo = snap.Topology[om];
        if (ownerTopo.Cap[oc] is null)
            return true; // exterior '*' is an infinite source

        // Map pipe's local kind mask to owner-local source mask across any bound proxy kind map
        var ownerMask = pipeMask;
        if (localTopo.Proxy.TryGetValue(localCell, out var ep) && !ep.Formal)
        {
            int[]? explicitMap = localTopo.ProxyKindMaps.TryGetValue(localCell, out var map) ? map : null;
            if (!VesselStitch.TryClassifyKindMap(localTopo.KindCount, ownerTopo.KindCount, explicitMap, out var seamKind, out var rmap))
                return false;
            if (seamKind == VesselSeamKind.CollapseToBulk)
                return false; // drawing from a CollapseToBulk proxy is refused in Core V4
            ownerMask = 0;
            for (var lk = 0; lk < rmap.Length; lk++)
                if (((pipeMask >> lk) & 1) != 0)
                    ownerMask |= 1 << rmap[lk];
        }
        if (ownerMask == 0)
            return false;

        var disc = oc < ownerTopo.Disciplines.Count ? ownerTopo.Disciplines[oc] : VesselCellDiscipline.Bag;
        var st = snap.States[om];
        if (!edited)
        {
            if (disc != VesselCellDiscipline.Bag)
            {
                if (cost != 1 || st.Parcels is null || oc >= st.Parcels.Length)
                    return false;
                var q = st.Parcels[oc];
                if (q.Count == 0)
                    return false;
                var head = disc == VesselCellDiscipline.Fifo ? q[0] : q[^1];
                return ((ownerMask >> head.Kind) & 1) != 0;
            }
            if (st.Vec is { } vec && oc < vec.Length)
            {
                for (var ok = 0; ok < vec[oc].Length; ok++)
                    if (((ownerMask >> ok) & 1) != 0 && vec[oc][ok] >= cost)
                        return true;
                return false;
            }
            return (ownerMask & 1) != 0 && st.N[oc] >= cost;
        }

        // Timed edit ran before tick `tick`: reconstruct exact start-of-tick stock by undoing tick `tick`'s transfers on Snap(tick).
        if (disc != VesselCellDiscipline.Bag)
        {
            if (cost != 1 || st.Parcels is null || oc >= st.Parcels.Length)
                return false;
            var bestExitOrd = int.MaxValue;
            int? departedHeadKind = null;
            var arrivals = 0;
            foreach (var u in UnitTransfers)
            {
                if (u.Tick != tick) continue;
                if (u.SrcOwnerMachine == om && u.SrcOwnerCell == oc && u.ExitOrdinal < bestExitOrd)
                {
                    bestExitOrd = u.ExitOrdinal;
                    departedHeadKind = u.SrcLocalKind;
                }
                if (u.DstOwnerMachine == om && u.DstOwnerCell == oc)
                    arrivals++;
            }
            if (departedHeadKind is int hk)
                return ((ownerMask >> hk) & 1) != 0;
            var q = st.Parcels[oc];
            if (q.Count <= arrivals)
                return false;
            var head = disc == VesselCellDiscipline.Fifo ? q[0] : q[q.Count - 1 - arrivals];
            return ((ownerMask >> head.Kind) & 1) != 0;
        }
        if (st.Vec is { } eVec && oc < eVec.Length)
        {
            var startVec = (int[])eVec[oc].Clone();
            foreach (var tx in TypedTransfers)
            {
                if (tx.Tick != tick) continue;
                if (tx.DstOwnerMachine == om && tx.DstOwnerCell == oc && tx.DstLocalKind >= 0 && tx.DstLocalKind < startVec.Length)
                    startVec[tx.DstLocalKind] -= tx.Amount;
                if (tx.SrcOwnerMachine == om && tx.SrcOwnerCell == oc && tx.SrcLocalKind >= 0 && tx.SrcLocalKind < startVec.Length)
                    startVec[tx.SrcLocalKind] += tx.Amount;
            }
            for (var ok = 0; ok < startVec.Length; ok++)
                if (((ownerMask >> ok) & 1) != 0 && startVec[ok] >= cost)
                    return true;
            return false;
        }
        var startN = st.N[oc];
        var pipesAtTick = _pipesByTick[tick];
        foreach (var x in Transfers)
        {
            if (x.Tick != tick) continue;
            if (x.DstOwnerMachine == om && x.DstOwnerCell == oc)
                startN -= x.Amount;
            if (x.SrcOwnerMachine == om && x.SrcOwnerCell == oc)
            {
                var pCost = x.PipeMachine >= 0 && x.PipeMachine < pipesAtTick.Length && x.Pipe >= 0 && x.Pipe < pipesAtTick[x.PipeMachine].Length
                    ? pipesAtTick[x.PipeMachine][x.Pipe].Cost
                    : 1;
                startN += x.Amount * pCost;
            }
        }
        return (ownerMask & 1) != 0 && startN >= cost;
    }
}

/// <summary>All observed cases of one evaluation, keyed by intervention.</summary>
public sealed class VesselReadingContext
{
    private readonly Dictionary<string, VesselCaseObservation> _cases;

    internal VesselReadingContext(Dictionary<string, VesselCaseObservation> cases) => _cases = cases;

    public VesselCaseObservation Case(VesselIntervention intervention) =>
        _cases.TryGetValue(intervention.Key, out var obs)
            ? obs
            : throw new KeyNotFoundException(nameof(intervention));

    public IReadOnlyCollection<VesselCaseObservation> Cases => _cases.Values;
}
