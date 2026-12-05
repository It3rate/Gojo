namespace Gojo.Encoding.Core.Vessel;

public sealed partial class VesselMachine
{
    public int AllKindsMask => (1 << KindCount) - 1;

    public bool HasAnyOrderedCell => CellDisciplines.Values.Any(d => d != VesselCellDiscipline.Bag);

    /// <summary>True when this machine uses strictly VESSEL-3 scalar Bag semantics with no V4 features.</summary>
    public bool IsPlainV3 =>
        KindCount == 1
        && !HasAnyOrderedCell
        && InitialVec.Count == 0
        && InitialParcels.Count == 0
        && ProxyKindMaps.Count == 0
        && Pipes.All(p => p.KindMask is null || p.KindMask == AllKindsMask)
        && Marks.All(mk => mk.AtomKind is null && mk.ThresholdKind is null)
        && !UsesV5;

    /// <summary>True when this machine declares any VESSEL-5 feature (holds, view gates, recipes,
    /// membership landmarks, or recipe atoms); such machines are written as <c>V 5</c>.</summary>
    public bool UsesV5 =>
        Holds.Count > 0
        || SocketGates.Count > 0
        || Recipes.Count > 0
        || Marks.Any(mk => mk.Kind == VesselMarkKind.InRegion || IsRecipeAtom(mk.Atom) || IsRecipeAtom(mk.MarkAtom));

    internal static bool IsRecipeAtom(string? atom) => atom is { Length: >= 2 } && atom[0] is 'x' or 'z';

    public VesselCellDiscipline GetDiscipline(int cellIdx) =>
        CellDisciplines.TryGetValue(cellIdx, out var d) ? d : VesselCellDiscipline.Bag;

    public int[] GetInitialVec(int cellIdx)
    {
        if (InitialVec.TryGetValue(cellIdx, out var v))
            return (int[])v.Clone();
        var arr = new int[KindCount];
        if (KindCount == 1 && cellIdx >= 0 && cellIdx < InitialN.Count && !Proxy.ContainsKey(cellIdx) && Cap[cellIdx] is not null)
            arr[0] = InitialN[cellIdx];
        return arr;
    }

    public List<VesselParcel> GetInitialParcels(int cellIdx) =>
        InitialParcels.TryGetValue(cellIdx, out var list) ? [.. list] : [];

    public int GetPipeMask(int pipeIdx)
    {
        if (pipeIdx < 0 || pipeIdx >= Pipes.Count) return AllKindsMask;
        return Pipes[pipeIdx].KindMask ?? AllKindsMask;
    }

    public static int PopCount(int mask)
    {
        var c = 0;
        var m = mask;
        while (m != 0) { c += m & 1; m >>= 1; }
        return c;
    }

    public static int FirstKind(int mask)
    {
        for (var k = 0; k < VesselLimits.MaxKinds; k++)
            if (((mask >> k) & 1) != 0) return k;
        return -1;
    }

    /// <summary>Non-throwing local V4 validation returning structured enum-coded refusals.</summary>
    public List<VesselStructuralRefusal> Validate(int? machineIndex = null)
    {
        var issues = new List<VesselStructuralRefusal>();
        if (KindCount < 1 || KindCount > VesselLimits.MaxKinds)
        {
            issues.Add(new VesselStructuralRefusal(machineIndex, null, VesselStructuralRefusalKind.InvalidKindCount, KindCount, VesselLimits.MaxKinds));
            return issues;
        }
        var allMask = AllKindsMask;
        var seenPositive = new HashSet<int>();

        // Validate sparse dictionary keys are in range
        foreach (var ci in CellDisciplines.Keys)
            if (ci < 0 || ci >= Cap.Count)
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidDiscipline));
        foreach (var ci in InitialParcels.Keys)
            if (ci < 0 || ci >= Cap.Count)
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidParcelList));
        foreach (var ci in InitialVec.Keys)
            if (ci < 0 || ci >= Cap.Count)
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidInitialVector));
        foreach (var (ci, pmap) in ProxyKindMaps)
        {
            if (ci < 0 || ci >= Cap.Count || !Proxy.TryGetValue(ci, out var ep) || ep.Formal
                || pmap.Length != KindCount || pmap.Any(v => v < 0 || v >= VesselLimits.MaxKinds))
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidKindMap));
        }

        for (var ci = 0; ci < Cap.Count; ci++)
        {
            var isProxy = Proxy.ContainsKey(ci);
            var isExt = Cap[ci] is null;
            var disc = GetDiscipline(ci);
            if (disc is not (VesselCellDiscipline.Bag or VesselCellDiscipline.Fifo or VesselCellDiscipline.Lifo))
            {
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidDiscipline, (int)disc));
                continue;
            }
            var hasParcels = InitialParcels.TryGetValue(ci, out var parcels) && parcels.Count > 0;

            if (isProxy || isExt)
            {
                if (disc != VesselCellDiscipline.Bag || hasParcels)
                    issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidDiscipline));
                continue;
            }

            // Finite owned cell: check vector if K >= 2 or explicitly present
            int[] vec;
            if (InitialVec.TryGetValue(ci, out var rawVec))
            {
                if (rawVec.Length != KindCount)
                {
                    issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidInitialVector, rawVec.Length, KindCount));
                    continue;
                }
                long sum = 0;
                var neg = false;
                for (var k = 0; k < KindCount; k++)
                {
                    if (rawVec[k] < 0) { neg = true; break; }
                    sum += rawVec[k];
                }
                if (neg || ci >= InitialN.Count || sum != InitialN[ci] || sum > Cap[ci]!.Value)
                {
                    var detail = sum > int.MaxValue ? int.MaxValue : (int)sum;
                    issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidInitialVector, detail, Cap[ci]!.Value));
                    continue;
                }
                vec = rawVec;
            }
            else if (KindCount >= 2 && ci < InitialN.Count && InitialN[ci] != 0)
            {
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidInitialVector, InitialN[ci], KindCount));
                continue;
            }
            else
            {
                vec = new int[KindCount];
                if (KindCount == 1 && ci < InitialN.Count) vec[0] = InitialN[ci];
            }

            if (disc == VesselCellDiscipline.Bag)
            {
                if (hasParcels)
                    issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidParcelList, parcels!.Count, 0));
                continue;
            }

            // Ordered finite cell (Fifo or Lifo): parcel count and kind histogram must match vec & InitialN!
            var pList = InitialParcels.TryGetValue(ci, out var pl) ? pl : [];
            if (ci >= InitialN.Count || pList.Count != InitialN[ci] || pList.Count > Cap[ci]!.Value)
            {
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidParcelList, pList.Count, ci < InitialN.Count ? InitialN[ci] : -1));
                continue;
            }
            var hist = new int[KindCount];
            var bad = false;
            foreach (var pr in pList)
            {
                if (pr.Id < 0 || pr.Kind < 0 || pr.Kind >= KindCount) { bad = true; break; }
                if (pr.Id > 0 && !seenPositive.Add(pr.Id))
                    issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.DuplicateParcelId, pr.Id));
                hist[pr.Kind]++;
            }
            if (bad)
            {
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidParcelList));
                continue;
            }
            for (var k = 0; k < KindCount; k++)
            {
                if (hist[k] != vec[k])
                {
                    issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidParcelList, k));
                    break;
                }
            }
        }

        for (var pk = 0; pk < Pipes.Count; pk++)
        {
            var p = Pipes[pk];
            if (p.KindMask is int km && (km <= 0 || (km & ~allMask) != 0))
                issues.Add(new VesselStructuralRefusal(machineIndex, pk, VesselStructuralRefusalKind.InvalidKindMask, km, allMask));
            if (KindCount >= 2 && p.Cost != 1)
                issues.Add(new VesselStructuralRefusal(machineIndex, pk, VesselStructuralRefusalKind.UnsupportedTypedCost, p.Cost, 1));
        }

        ValidateV5(machineIndex, issues);

        for (var mkIdx = 0; mkIdx < Marks.Count; mkIdx++)
        {
            var mk = Marks[mkIdx];
            if (mk.AtomKind is int ak && (ak < 0 || ak >= KindCount))
                issues.Add(new VesselStructuralRefusal(machineIndex, mkIdx, VesselStructuralRefusalKind.InvalidTypedMark, ak, KindCount));
            if (mk.ThresholdKind is int tk && (mk.MarkAtom is null || tk < 0 || tk >= KindCount))
                issues.Add(new VesselStructuralRefusal(machineIndex, mkIdx, VesselStructuralRefusalKind.InvalidTypedMark, tk, KindCount));
        }

        return issues;
    }

    private bool RefInRange(VesselRef r) => r.Kind switch
    {
        VesselRefKind.Landmark => r.Index >= 0 && r.Index < Marks.Count,
        VesselRefKind.Goal => r.Index >= 0 && r.Index < Goals.Count,
        VesselRefKind.Socket => r.Index >= 0 && r.Index < Sockets.Count,
        _ => false
    };

    /// <summary>Machine-local V5 structure checks: hold cells, view-gate references, recipe terms, membership landmarks.</summary>
    private void ValidateV5(int? machineIndex, List<VesselStructuralRefusal> issues)
    {
        foreach (var (ci, id) in Holds)
        {
            if (ci < 0 || ci >= Cap.Count || Proxy.ContainsKey(ci) || Cap[ci] is null)
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.InvalidHold, id));
            else if (id <= 0)
                issues.Add(new VesselStructuralRefusal(machineIndex, ci, VesselStructuralRefusalKind.UnknownCarrier, id));
        }

        foreach (var (sj, gates) in SocketGates)
        {
            if (sj < 0 || sj >= Sockets.Count || gates.Count == 0)
            {
                issues.Add(new VesselStructuralRefusal(machineIndex, sj, VesselStructuralRefusalKind.InvalidViewGate));
                continue;
            }
            for (var gi = 0; gi < gates.Count; gi++)
                if (!RefInRange(gates[gi].Ref))
                    issues.Add(new VesselStructuralRefusal(machineIndex, sj, VesselStructuralRefusalKind.InvalidViewGate, gi));
        }

        for (var ri = 0; ri < Recipes.Count; ri++)
        {
            var r = Recipes[ri];
            if (r.Inputs.Count == 0 || r.Inputs.Count > VesselLimits.MaxRecipeTerms || r.Outputs.Count > VesselLimits.MaxRecipeTerms || r.Width < 1)
            {
                issues.Add(new VesselStructuralRefusal(machineIndex, ri, VesselStructuralRefusalKind.InvalidRecipe, r.Inputs.Count, r.Outputs.Count));
                continue;
            }
            VesselStructuralRefusalKind? bad = null;
            foreach (var term in r.Inputs.Concat(r.Outputs))
            {
                if (term.Cell < 0 || term.Cell >= Cap.Count || term.Count < 1 || term.Kind < 0 || term.Kind >= KindCount)
                    bad ??= VesselStructuralRefusalKind.InvalidRecipe;
                else if (Proxy.ContainsKey(term.Cell))
                    bad ??= VesselStructuralRefusalKind.RecipeOnProxy;
                else if (Cap[term.Cell] is null)
                    bad ??= VesselStructuralRefusalKind.RecipeExteriorRefused;
                else if (GetDiscipline(term.Cell) != VesselCellDiscipline.Bag)
                    bad ??= VesselStructuralRefusalKind.RecipeOnOrdered;
            }
            if (bad is null && r.Gates.Concat(r.Recruit ?? []).Any(g => !RefInRange(g.Ref)))
                bad = VesselStructuralRefusalKind.InvalidRecipe;
            if (bad is { } b)
                issues.Add(new VesselStructuralRefusal(machineIndex, ri, b));
        }

        for (var k = 0; k < Marks.Count; k++)
        {
            var mk = Marks[k];
            if (mk.Kind == VesselMarkKind.InRegion
                && (mk.PathCell is not int a || a < 0 || a >= Cap.Count || mk.RegionCell is not int b || b < 0 || b >= Cap.Count))
                issues.Add(new VesselStructuralRefusal(machineIndex, k, VesselStructuralRefusalKind.Structural));
            foreach (var atom in new[] { mk.Atom, mk.MarkAtom })
            {
                if (IsRecipeAtom(atom) && (!VesselText.TryParseNonNegative(atom![1..], out var ri) || ri >= Recipes.Count))
                    issues.Add(new VesselStructuralRefusal(machineIndex, k, VesselStructuralRefusalKind.InvalidRecipe));
            }
        }
    }

    /// <summary>Where every live positive parcel sits: live state when running, initial lists otherwise.</summary>
    internal static Dictionary<int, (int Mi, int Ci)> ParcelPositions(IReadOnlyList<VesselMachine> machines)
    {
        var pos = new Dictionary<int, (int, int)>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            if (m.State?.Parcels is { } live)
            {
                for (var ci = 0; ci < live.Length; ci++)
                    foreach (var p in live[ci])
                        if (p.Id > 0) pos.TryAdd(p.Id, (mi, ci));
            }
            else
            {
                foreach (var (ci, list) in m.InitialParcels)
                    foreach (var p in list)
                        if (p.Id > 0) pos.TryAdd(p.Id, (mi, ci));
            }
        }
        return pos;
    }

    /// <summary>World-wide V5 containment checks: every carrier is a live tracked parcel, the hold forest is acyclic,
    /// and no hold is nested deeper than <see cref="VesselLimits.MaxCarrierDepth"/>.</summary>
    internal static void ValidateContainment(IReadOnlyList<VesselMachine> machines, List<VesselStructuralRefusal> issues)
    {
        if (machines.All(m => m.Holds.Count == 0))
            return;
        var pos = ParcelPositions(machines);
        for (var mi = 0; mi < machines.Count; mi++)
        {
            foreach (var (ci, id) in machines[mi].Holds)
            {
                if (id <= 0) continue;
                if (!pos.ContainsKey(id))
                {
                    issues.Add(new VesselStructuralRefusal(mi, ci, VesselStructuralRefusalKind.UnknownCarrier, id));
                    continue;
                }
                var seen = new HashSet<(int, int)> { (mi, ci) };
                var cur = (Mi: mi, Ci: ci);
                var depth = 0;
                while (cur.Mi >= 0 && cur.Mi < machines.Count && machines[cur.Mi].Holds.TryGetValue(cur.Ci, out var carrier))
                {
                    depth++;
                    if (!pos.TryGetValue(carrier, out var host))
                        break;
                    if (!seen.Add(host))
                    {
                        issues.Add(new VesselStructuralRefusal(mi, ci, VesselStructuralRefusalKind.CarrierCycle, id));
                        depth = -1;
                        break;
                    }
                    cur = host;
                }
                if (depth > VesselLimits.MaxCarrierDepth)
                    issues.Add(new VesselStructuralRefusal(mi, ci, VesselStructuralRefusalKind.ContainmentDepth, depth, VesselLimits.MaxCarrierDepth));
            }
        }
    }

    /// <summary>Validates world-wide positive ParcelId uniqueness, proxy kind-map compatibility, and ordered-cell Cost==1 across all machines.</summary>
    public static List<VesselStructuralRefusal> ValidateWorld(IReadOnlyList<VesselMachine> machines)
    {
        var issues = new List<VesselStructuralRefusal>();
        var seenPositive = new HashSet<int>();

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            issues.AddRange(m.Validate(mi));
            foreach (var (ci, list) in m.InitialParcels)
            {
                foreach (var p in list)
                {
                    if (p.Id > 0 && !seenPositive.Add(p.Id))
                        issues.Add(new VesselStructuralRefusal(mi, ci, VesselStructuralRefusalKind.DuplicateParcelId, p.Id));
                }
            }
            foreach (var (ci, ep) in m.Proxy)
            {
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count || ep.Peer == mi)
                    continue;
                var peer = machines[ep.Peer];
                if (ep.Lane < 0 || ep.Lane >= peer.Port.Count || peer.Port[ep.Lane].Kind != VesselRefKind.Cell)
                    continue;
                int[]? explicitMap = m.ProxyKindMaps.TryGetValue(ci, out var pm) ? pm : null;
                if (!VesselStitch.TryClassifyKindMap(m.KindCount, peer.KindCount, explicitMap, out _, out _))
                    issues.Add(new VesselStructuralRefusal(mi, ci, VesselStructuralRefusalKind.InvalidKindMap, m.KindCount, peer.KindCount));
            }
        }

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                if (p.Cost == 1) continue;
                if (IsOrderedEndpoint(machines, mi, p.A) || IsOrderedEndpoint(machines, mi, p.B))
                    issues.Add(new VesselStructuralRefusal(mi, pk, VesselStructuralRefusalKind.UnsupportedIdentityCost, p.Cost, 1));
            }
        }

        ValidateContainment(machines, issues);
        return issues;
    }

    internal static bool IsOrderedEndpoint(IReadOnlyList<VesselMachine> machines, int mi, int localCell)
    {
        if (mi < 0 || mi >= machines.Count) return false;
        var m = machines[mi];
        if (localCell < 0 || localCell >= m.Cap.Count) return false;
        if (!m.Proxy.TryGetValue(localCell, out var ep))
            return m.GetDiscipline(localCell) != VesselCellDiscipline.Bag;
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count) return false;
        var peer = machines[ep.Peer];
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count) return false;
        var pub = peer.Port[ep.Lane];
        if (pub.Kind != VesselRefKind.Cell || pub.Index < 0 || pub.Index >= peer.Cap.Count) return false;
        return peer.GetDiscipline(pub.Index) != VesselCellDiscipline.Bag;
    }

    internal int ExitsV4(int cellIdx, VesselMachineState st, bool pay)
    {
        var k = 0;
        var w = World!;
        for (var pk = 0; pk < Pipes.Count; pk++)
        {
            var p = Pipes[pk];
            var s = Step(p, st);
            if (!p.Active || s == 0 || !Gated(p, st) || w.Skip.Contains((MachineIndex, pk)))
                continue;
            var (src, dst) = Ends(p, s);
            if (src != cellIdx) continue;

            var dir = VesselWorld.CompilePipeDirection(w.Machines, MachineIndex, pk, src, dst, w.Gid);
            if (!dir.Valid) continue;

            var dstCap = w.CapOf(dir.DstGid);
            var dstRoomOk = dstCap is null || (dstCap.Value - w.Count(dir.DstGid)) >= 1;
            if (!dstRoomOk) continue;

            if (!pay)
            {
                // o<c>: structural open exits with room — NO head-kind filtering!
                k++;
                continue;
            }

            // q<c>: payable exits — on ordered source checks exposed head parcel kind!
            var srcCap = w.CapOf(dir.SrcGid);
            if (srcCap is null)
            {
                k++;
                continue;
            }
            var srcDisc = w.DisciplineOf(dir.SrcGid);
            if (srcDisc != VesselCellDiscipline.Bag)
            {
                var q = w.ParcelsOf(dir.SrcGid);
                if (q.Count == 0) continue;
                var head = srcDisc == VesselCellDiscipline.Fifo ? q[0] : q[^1];
                if (((dir.SrcEffectiveMask >> head.Kind) & 1) != 0)
                    k++;
            }
            else
            {
                var vec = w.CountVec(dir.SrcGid);
                var canPay = false;
                for (var sk = 0; sk < vec.Length; sk++)
                {
                    if (((dir.SrcEffectiveMask >> sk) & 1) != 0 && vec[sk] >= p.Cost)
                    {
                        canPay = true;
                        break;
                    }
                }
                if (canPay) k++;
            }
        }
        return k;
    }
}

public sealed partial class VesselWorld
{
    public bool ForceGeneral { get; }
    public List<VesselStructuralRefusal> StructuralRefusals { get; } = [];
    internal VesselTickTelemetry? LastTick { get; private set; }
    internal bool UseGeneralExecutor => ForceGeneral || Machines.Any(m => !m.IsPlainV3);

    private int[] _krot = [];

    /// <summary>Sets the kind round-robin cursor for owned global cell <paramref name="globalCell"/> (used for kind-rotation invariance verification).</summary>
    public void SetKindRotor(int globalCell, int pos)
    {
        if (globalCell >= 0 && globalCell < _krot.Length)
            _krot[globalCell] = pos;
    }
    private int _tickCounter;

    public VesselWorld(List<VesselMachine> machines, bool forceGeneral)
    {
        ForceGeneral = forceGeneral;
        Machines = machines;
        for (var mi = 0; mi < machines.Count; mi++)
        {
            machines[mi].World = this;
            machines[mi].MachineIndex = mi;
        }
        Resolve();
    }

    internal VesselCellDiscipline DisciplineOf(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].GetDiscipline(ci);
    }

    internal int[] CountVec(int g)
    {
        var (mi, ci) = Cells[g];
        var st = Machines[mi].State!;
        if (st.Vec is not null) return st.Vec[ci];
        return [st.N[ci]];
    }

    internal List<VesselParcel> ParcelsOf(int g)
    {
        var (mi, ci) = Cells[g];
        var st = Machines[mi].State!;
        return st.Parcels is not null ? st.Parcels[ci] : [];
    }

    /// <summary>Reads the local kind-<paramref name="localKind"/> count at cell <paramref name="localCell"/>
    /// of machine <paramref name="mi"/>, resolving through bound bijective proxies and returning <c>null</c>
    /// on formal/dangling/exterior/coarsened/out-of-range reads.</summary>
    internal int? CountKind(int mi, int localCell, int localKind)
    {
        if (mi < 0 || mi >= Machines.Count) return null;
        var m = Machines[mi];
        if (localCell < 0 || localCell >= m.Cap.Count || localKind < 0 || localKind >= m.KindCount)
            return null;
        if (!Gid.TryGetValue((mi, localCell), out var gid) || gid is null)
            return null;
        if (CapOf(gid.Value) is null)
            return null;

        var (om, oc) = Cells[gid.Value];
        var owner = Machines[om];
        var ownerVec = CountVec(gid.Value);

        if (!m.Proxy.TryGetValue(localCell, out var ep))
            return localKind < ownerVec.Length ? ownerVec[localKind] : null;
        if (ep.Formal) return null;

        var rawMap = m.ProxyKindMaps.TryGetValue(localCell, out var pm) ? pm : null;
        if (!VesselStitch.TryClassifyKindMap(m.KindCount, owner.KindCount, rawMap, out var seamKind, out var map))
            return null;
        if (seamKind == VesselSeamKind.CollapseToBulk)
            return null; // Coarsened seam cannot be inverted to read individual local kinds!
        var ok = map[localKind];
        return ok >= 0 && ok < ownerVec.Length ? ownerVec[ok] : null;
    }

    // ---- V5 ride-along holds, recipes ------------------------------------------

    /// <summary>Hold owner cell (global) -> carrier parcel ID it rides on.</summary>
    private readonly Dictionary<int, int> _holdCarrier = [];
    /// <summary>Carrier parcel ID -> its hold owner cells (global).</summary>
    private readonly Dictionary<int, List<int>> _carrierHolds = [];
    /// <summary>Per-machine recipe rotor (V5).</summary>
    private int[] _rrot = [];
    /// <summary>Machines whose recipes never run (quarantined by a structural refusal).</summary>
    private readonly HashSet<int> _recipeQuarantine = [];

    private void ResolveHolds()
    {
        _holdCarrier.Clear();
        _carrierHolds.Clear();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            foreach (var (ci, id) in Machines[mi].Holds)
            {
                if (!Gid.TryGetValue((mi, ci), out var g) || g is null || Machines[mi].Proxy.ContainsKey(ci) || CapOf(g.Value) is null)
                    continue;
                _holdCarrier[g.Value] = id;
                if (!_carrierHolds.TryGetValue(id, out var list))
                    _carrierHolds[id] = list = [];
                list.Add(g.Value);
            }
        }
        if (_rrot.Length != Machines.Count)
        {
            var next = new int[Machines.Count];
            Array.Copy(_rrot, next, _rrot.Length < next.Length ? _rrot.Length : next.Length);
            _rrot = next;
        }
    }

    /// <summary>Live index: tracked parcel ID -> global owner cell holding it.</summary>
    internal Dictionary<int, int> ParcelHostIndex()
    {
        var index = new Dictionary<int, int>();
        for (var g = 0; g < Cells.Count; g++)
        {
            if (DisciplineOf(g) == VesselCellDiscipline.Bag) continue;
            foreach (var p in ParcelsOf(g))
                if (p.Id > 0) index.TryAdd(p.Id, g);
        }
        return index;
    }

    /// <summary>Global ancestor cells of global cell <paramref name="g"/> (cell holding its carrier, upward); null if a carrier is not live.</summary>
    private List<int>? ChainOf(int g, Dictionary<int, int> hostIndex)
    {
        var chain = new List<int>();
        var cur = g;
        while (_holdCarrier.TryGetValue(cur, out var id))
        {
            if (chain.Count > VesselLimits.MaxCarrierDepth + 1) return null;
            if (!hostIndex.TryGetValue(id, out var host)) return null;
            chain.Add(host);
            cur = host;
        }
        return chain;
    }

    /// <summary>Nesting height of carrier <paramref name="id"/>: 1 + the deepest carrier riding in any of its holds.</summary>
    private int HeightOf(int id, Dictionary<int, int> hostIndex, int guard = 0)
    {
        if (!_carrierHolds.TryGetValue(id, out var holds) || guard > VesselLimits.MaxCarrierDepth + 1)
            return 0;
        var best = 0;
        foreach (var h in holds)
        {
            foreach (var p in ParcelsOf(h))
            {
                if (p.Id > 0 && _carrierHolds.ContainsKey(p.Id))
                {
                    var sub = HeightOf(p.Id, hostIndex, guard + 1);
                    if (sub > best) best = sub;
                }
            }
        }
        return best + 1;
    }

    /// <summary>Membership read for <c>L in &lt;cell&gt; &lt;region&gt;</c> on machine <paramref name="mi"/>'s local cells.</summary>
    internal bool? LocalInRegion(int mi, int cell, int region)
    {
        if (!Gid.TryGetValue((mi, cell), out var gs) || gs is null) return null;
        if (!Gid.TryGetValue((mi, region), out var gr) || gr is null) return null;
        if (gs.Value == gr.Value) return true;
        if (!_holdCarrier.ContainsKey(gs.Value)) return false;
        var chain = ChainOf(gs.Value, ParcelHostIndex());
        if (chain is null) return null;
        return chain.Contains(gr.Value);
    }

    private void ResolveV4Additions()
    {
        StructuralRefusals.Clear();
        _krot = new int[Cells.Count];
        _recipeQuarantine.Clear();
        ResolveHolds();
        if (!UseGeneralExecutor)
            return;

        var quarantinedMachines = new HashSet<int>();
        var worldIssues = VesselMachine.ValidateWorld(Machines);
        if (worldIssues.Count > 0)
        {
            StructuralRefusals.AddRange(worldIssues);
            var hasWorldWideDuplicate = false;
            foreach (var wi in worldIssues)
            {
                if (wi.Kind == VesselStructuralRefusalKind.DuplicateParcelId)
                    hasWorldWideDuplicate = true;
                if (wi.Machine is int wmi)
                    quarantinedMachines.Add(wmi);
            }
            if (hasWorldWideDuplicate)
                for (var mi = 0; mi < Machines.Count; mi++)
                    quarantinedMachines.Add(mi);
        }

        var cycleIssues = VesselStitch.CheckBijectionCycles(Machines);
        if (cycleIssues.Count > 0)
        {
            StructuralRefusals.AddRange(cycleIssues);
            foreach (var ci in cycleIssues)
                if (ci.Machine is int cmi) quarantinedMachines.Add(cmi);
            var grew = true;
            while (grew)
            {
                grew = false;
                for (var mi = 0; mi < Machines.Count; mi++)
                {
                    if (quarantinedMachines.Contains(mi)) continue;
                    foreach (var (_, ep) in Machines[mi].Proxy)
                    {
                        if (!ep.Formal && quarantinedMachines.Contains(ep.Peer))
                        {
                            quarantinedMachines.Add(mi);
                            grew = true;
                            break;
                        }
                    }
                }
            }
        }

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            if (quarantinedMachines.Contains(mi))
            {
                for (var pk = 0; pk < m.Pipes.Count; pk++)
                    Skip.Add((mi, pk));
                _recipeQuarantine.Add(mi);
                continue;
            }
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                if (Skip.Contains((mi, pk))) continue;
                var p = m.Pipes[pk];
                var checkFwd = p.Use is not null || !p.Neg;
                var checkRev = p.Use is not null || p.Neg;
                if (checkFwd)
                {
                    var dFwd = CompilePipeDirection(Machines, mi, pk, p.A, p.B, Gid);
                    if (!dFwd.Valid)
                    {
                        Skip.Add((mi, pk));
                        StructuralRefusals.Add(new VesselStructuralRefusal(mi, pk, dFwd.Refusal));
                        continue;
                    }
                }
                if (checkRev)
                {
                    var dRev = CompilePipeDirection(Machines, mi, pk, p.B, p.A, Gid);
                    if (!dRev.Valid)
                    {
                        Skip.Add((mi, pk));
                        StructuralRefusals.Add(new VesselStructuralRefusal(mi, pk, dRev.Refusal));
                    }
                }
            }
        }
    }

    internal static VesselCompiledPipeDirection CompilePipeDirection(
        IReadOnlyList<VesselMachine> machines,
        int mi,
        int pipeIdx,
        int srcLocal,
        int dstLocal,
        IReadOnlyDictionary<(int Mi, int Ci), int?>? gidMap = null)
    {
        static VesselCompiledPipeDirection Bad(VesselStructuralRefusalKind k) =>
            new(false, k, -1, -1, -1, -1, -1, -1, 0, [], false);

        if (mi < 0 || mi >= machines.Count) return Bad(VesselStructuralRefusalKind.Structural);
        var m = machines[mi];
        if (pipeIdx < 0 || pipeIdx >= m.Pipes.Count) return Bad(VesselStructuralRefusalKind.Structural);
        if (srcLocal < 0 || srcLocal >= m.Cap.Count || dstLocal < 0 || dstLocal >= m.Cap.Count)
            return Bad(VesselStructuralRefusalKind.Structural);

        var pipeMask = m.GetPipeMask(pipeIdx);
        if (pipeMask <= 0 || (pipeMask & ~m.AllKindsMask) != 0)
            return Bad(VesselStructuralRefusalKind.InvalidKindMask);

        bool ResolveEnd(int localCell, out int ownerMi, out int ownerCi, out VesselSeamKind seamKind, out int[] localToOwner)
        {
            ownerMi = mi;
            ownerCi = localCell;
            seamKind = VesselSeamKind.Identity;
            localToOwner = Enumerable.Range(0, m.KindCount).ToArray();
            if (!m.Proxy.TryGetValue(localCell, out var ep)) return true;
            if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count || ep.Peer == mi) return false;
            var peer = machines[ep.Peer];
            if (ep.Lane < 0 || ep.Lane >= peer.Port.Count) return false;
            var pub = peer.Port[ep.Lane];
            if (pub.Kind != VesselRefKind.Cell || pub.Index < 0 || pub.Index >= peer.Cap.Count || peer.Proxy.ContainsKey(pub.Index))
                return false;
            var rawMap = m.ProxyKindMaps.TryGetValue(localCell, out var pm) ? pm : null;
            if (!VesselStitch.TryClassifyKindMap(m.KindCount, peer.KindCount, rawMap, out seamKind, out localToOwner))
                return false;
            ownerMi = ep.Peer;
            ownerCi = pub.Index;
            return true;
        }

        if (!ResolveEnd(srcLocal, out var srcOm, out var srcOc, out var srcSeam, out var srcMap))
            return Bad(VesselStructuralRefusalKind.InvalidKindMap);
        if (!ResolveEnd(dstLocal, out var dstOm, out var dstOc, out var dstSeam, out var dstMap))
            return Bad(VesselStructuralRefusalKind.InvalidKindMap);

        // Drawing from a CollapseToBulk proxy is strictly refused!
        if (srcSeam == VesselSeamKind.CollapseToBulk)
            return Bad(VesselStructuralRefusalKind.CollapseDrawRefused);

        var srcOwner = machines[srcOm];
        var dstOwner = machines[dstOm];
        var srcK = srcOwner.KindCount;
        var srcEffectiveMask = 0;
        var dstKindOf = new int[srcK];
        Array.Fill(dstKindOf, -1);

        for (var lk = 0; lk < m.KindCount; lk++)
        {
            if (((pipeMask >> lk) & 1) == 0) continue;
            var sk = srcMap[lk];
            var dk = dstMap[lk];
            srcEffectiveMask |= 1 << sk;
            dstKindOf[sk] = dk;
        }

        if (srcEffectiveMask == 0)
            return Bad(VesselStructuralRefusalKind.InvalidKindMask);

        // Exterior '*' source on K >= 2 must have PopCount(srcEffectiveMask) == 1 (no ambiguous exterior supply!)
        if (srcOwner.Cap[srcOc] is null && srcOwner.KindCount >= 2 && VesselMachine.PopCount(srcEffectiveMask) != 1)
            return Bad(VesselStructuralRefusalKind.AmbiguousExteriorSupply);

        var srcGid = gidMap is not null && gidMap.TryGetValue((mi, srcLocal), out var sg) && sg is not null ? sg.Value : -1;
        var dstGid = gidMap is not null && gidMap.TryGetValue((mi, dstLocal), out var dg) && dg is not null ? dg.Value : -1;
        var coarsened = dstSeam == VesselSeamKind.CollapseToBulk;

        return new VesselCompiledPipeDirection(
            true, VesselStructuralRefusalKind.None,
            srcGid, dstGid, srcOm, srcOc, dstOm, dstOc,
            srcEffectiveMask, dstKindOf, coarsened);
    }

    private void TickGeneral()
    {
        var tick = ++_tickCounter;

        // 1. Recruit spare pipes (never recruit a skipped pipe)
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (p.Spare && !p.Active && !Skip.Contains((mi, k)) && p.Recruit is { Count: > 0 }
                    && p.Recruit.All(g => VesselWords.Holds(m.Word(g.Ref, m.State!), g.Mask, g.Certain)))
                {
                    p.Active = true;
                }
            }
            foreach (var r in m.Recipes)
            {
                if (r.Spare && !r.Active && !_recipeQuarantine.Contains(mi) && r.Recruit is { Count: > 0 }
                    && r.Recruit.All(g => VesselWords.Holds(m.Word(g.Ref, m.State!), g.Mask, g.Certain)))
                {
                    r.Active = true;
                }
            }
        }

        // 2. Open pipes + compile active direction
        var moves = new Dictionary<(int Mi, int K), (VesselCompiledPipeDirection Dir, int Step)>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k)) || !m.Gated(p, m.State!))
                    continue;
                var s = m.Step(p, m.State!);
                if (s != 0)
                {
                    var (a, b) = VesselMachine.Ends(p, s);
                    var dir = CompilePipeDirection(Machines, mi, k, a, b, Gid);
                    if (dir.Valid && dir.SrcGid >= 0 && dir.DstGid >= 0)
                        moves[(mi, k)] = (dir, s);
                }
            }
        }

        // Snapshot start-of-tick Vec, Total, and ordered Parcel queues + liveBefore for bridge invariants!
        var n0Vec = new int[Cells.Count][];
        var n0Tot = new int[Cells.Count];
        var p0Lists = new List<VesselParcel>[Cells.Count];
        var liveBefore = new Dictionary<int, (int Mi, int Ci)>();
        var hasDuplicateInitialIds = false;
        for (var g = 0; g < Cells.Count; g++)
        {
            n0Vec[g] = (int[])CountVec(g).Clone();
            n0Tot[g] = Count(g);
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
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k))) continue;
                var ga = m.GlobalCell(p.A);
                var gb = m.GlobalCell(p.B);
                if (ga is not null) inc[ga.Value].Add((mi, k));
                if (gb is not null && gb != ga) inc[gb.Value].Add((mi, k));
            }
        }

        VesselPipe GetPipe((int Mi, int K) key) => Machines[key.Mi].Pipes[key.K];

        // 2b. V5 recipes open on tick-start words (same frame as pipe gates)
        var recipeDetails = new List<VesselRecipeDetail>();
        var recipeOpen = new bool[Machines.Count][];
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            recipeOpen[mi] = new bool[m.Recipes.Count];
            if (_recipeQuarantine.Contains(mi)) continue;
            for (var ri = 0; ri < m.Recipes.Count; ri++)
            {
                var r = m.Recipes[ri];
                if (!r.Active)
                {
                    if (r.Spare)
                    {
                        int? fi = null;
                        VesselGate? fg = null;
                        int? fs = null;
                        for (var gi = 0; r.Recruit is not null && gi < r.Recruit.Count; gi++)
                        {
                            var sup = m.Word(r.Recruit[gi].Ref, m.State!);
                            if (!VesselWords.Holds(sup, r.Recruit[gi].Mask, r.Recruit[gi].Certain))
                            {
                                fi = gi; fg = r.Recruit[gi]; fs = sup;
                                break;
                            }
                        }
                        recipeDetails.Add(new VesselRecipeDetail(tick, mi, ri, VesselRecipePressureKind.SpareInactive, 0, null, null, fi, fg?.Ref, fs));
                    }
                    continue;
                }
                var open = true;
                for (var gi = 0; gi < r.Gates.Count; gi++)
                {
                    var sup = m.Word(r.Gates[gi].Ref, m.State!);
                    if (!VesselWords.Holds(sup, r.Gates[gi].Mask, r.Gates[gi].Certain))
                    {
                        recipeDetails.Add(new VesselRecipeDetail(tick, mi, ri, VesselRecipePressureKind.GateClosed, 0, null, null, gi, r.Gates[gi].Ref, sup));
                        open = false;
                        break;
                    }
                }
                recipeOpen[mi][ri] = open;
            }
        }

        // 3. Offer: Bag cells run multi-kind _krot offer; Fifo/Lifo run single-winning-mouth contiguous head prefix!
        var offerSeq = moves.Keys.ToDictionary(k => k, _ => new List<VesselParcel>());
        var orderedWinnerForCell = new Dictionary<int, (int Mi, int K)>();
        var idDetails = new List<VesselIdPressureDetail>();
        var totalQuantumWork = 0;
        var quantumWorkCapped = false;

        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var outs = new HashSet<(int Mi, int K)>(list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dir.SrcGid == g));
            if (outs.Count == 0) continue;

            var (srcOwnerM, _) = Cells[g];
            var cellEnforcesCap = Machines[srcOwnerM].KindCount >= 2
                || DisciplineOf(g) != VesselCellDiscipline.Bag
                || outs.Any(k => DisciplineOf(moves[k].Dir.DstGid) != VesselCellDiscipline.Bag || Machines[moves[k].Dir.DstOwnerMachine].KindCount >= 2);

            if (CapOf(g) is null)
            {
                foreach (var key in outs)
                {
                    var mv = moves[key];
                    var kind = VesselMachine.FirstKind(mv.Dir.SrcEffectiveMask);
                    var w = GetPipe(key).Width;
                    var seq = offerSeq[key];
                    for (var u = 0; u < w; u++)
                    {
                        if (cellEnforcesCap && totalQuantumWork >= VesselLimits.MaxQuantumWorkPerTick)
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
                        if (VesselMachine.PopCount(mask) == 1)
                        {
                            var k = VesselMachine.FirstKind(mask);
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
                    if (cellEnforcesCap && totalQuantumWork >= VesselLimits.MaxQuantumWorkPerTick)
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
                var q = p0Lists[g];
                if (q.Count == 0) continue;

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
                        idDetails.Add(new VesselIdPressureDetail(
                            tick, key.Mi, key.K, VesselIdPressureKind.HeadBlocked,
                            ownerM, ownerC, head.Id, head.Kind, mask));
                    }
                }

                if (winIdx is null) continue;

                var winKey = list[winIdx.Value];
                var winPipe = GetPipe(winKey);
                var winMask = moves[winKey].Dir.SrcEffectiveMask;
                var seq = offerSeq[winKey];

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
                    if (cellEnforcesCap && totalQuantumWork >= VesselLimits.MaxQuantumWorkPerTick)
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

        // 3b. V5 carrier guards on raw offers: hold-at-rest, depth, erasure (truncate the ordered prefix)
        if (_carrierHolds.Count > 0)
            GuardCarriers(tick, moves, offerSeq, idDetails);

        // 4. Accept: exact Core _irot loop recording unit-by-unit acceptance order per destination cell
        var acc = moves.Keys.ToDictionary(k => k, _ => 0);
        var acceptOrder = new Dictionary<int, List<(int Mi, int K)>>();

        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var ins = list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dir.DstGid == g).ToList();
            if (ins.Count == 0) continue;

            var ord = new List<(int Mi, int K)>();
            acceptOrder[g] = ord;

            var cap = CapOf(g);
            if (cap is null)
            {
                foreach (var key in ins)
                {
                    var cnt = offerSeq[key].Count;
                    acc[key] = cnt;
                    for (var u = 0; u < cnt; u++) ord.Add(key);
                }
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
                if (hit is null) break;
                var chosen = list[hit.Value];
                acc[chosen]++;
                want[chosen]--;
                room--;
                ord.Add(chosen);
                pos = (hit.Value + 1) % list.Count;
            }
            _irot[g] = pos;
        }

        // 5. Move: remove accepted prefixes from ordered sources, append arrivals in exact acceptOrder!
        var n1Vec = n0Vec.Select(v => (int[])v.Clone()).ToArray();
        var p1Lists = p0Lists.Select(l => new List<VesselParcel>(l)).ToArray();

        foreach (var (g, winKey) in orderedWinnerForCell)
        {
            var taken = acc[winKey];
            if (taken <= 0) continue;
            var disc = DisciplineOf(g);
            var q = p1Lists[g];
            if (disc == VesselCellDiscipline.Fifo)
                q.RemoveRange(0, taken);
            else
                q.RemoveRange(q.Count - taken, taken);
        }

        var expectTotal = 0;
        var unitTransfers = new List<VesselUnitTransfer>();
        var acceptedIntoCellByKind = new Dictionary<int, int[]>();
        var pipeCursor = moves.Keys.ToDictionary(k => k, _ => 0);
        var exitOrdBySrc = new Dictionary<(int Mi, int Ci), int>();
        var aggByPipeKind = new Dictionary<(int Mi, int K, int Sk, int Dk), (VesselCompiledPipeDirection Dir, int Step, int Amt)>();
        var kindExpect = n0Vec.Select(v => new long[v.Length]).ToArray();

        for (var dstG = 0; dstG < Cells.Count; dstG++)
        {
            if (!acceptOrder.TryGetValue(dstG, out var ord) || ord.Count == 0) continue;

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
                    kindExpect[mv.Dir.SrcGid][sk] -= pipe.Cost;
                }
                if (dstIsFin)
                {
                    n1Vec[dstG][dk] += 1;
                    expectTotal += 1;
                    kindExpect[dstG][dk] += 1;
                    if (!acceptedIntoCellByKind.TryGetValue(dstG, out var arr))
                        acceptedIntoCellByKind[dstG] = arr = new int[n1Vec[dstG].Length];
                    arr[dk]++;
                }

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

                unitTransfers.Add(new VesselUnitTransfer(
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

        // 4'. V5 atomic local recipes on post-pipe stock (phase-start budget, per-machine rotor)
        var recipeFirings = new List<VesselRecipeFiring>();
        var firedBy = new int[Machines.Count][];
        var heldByRoom = new int[Machines.Count][];
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            firedBy[mi] = new int[Machines[mi].Recipes.Count];
            heldByRoom[mi] = new int[Machines[mi].Recipes.Count];
        }
        RunRecipes(tick, recipeOpen, n0Vec, n1Vec, kindExpect, ref expectTotal, ref totalQuantumWork, ref quantumWorkCapped,
            firedBy, heldByRoom, recipeFirings, recipeDetails);

        // 4 non-tautological bridge conservation assertions (bypassed only when initial root had StructuralRefusals)
        long finSum0 = 0;
        long finSum1 = 0;
        var n1Tot = new int[Cells.Count];
        var liveAfter = new Dictionary<int, (int Mi, int Ci)>();
        var enforceBridgeAsserts = StructuralRefusals.Count == 0 && !hasDuplicateInitialIds;

        for (var g = 0; g < Cells.Count; g++)
        {
            var cap = CapOf(g);
            if (cap is null) continue;
            long s1 = 0;
            for (var k = 0; k < n1Vec[g].Length; k++)
            {
                if (enforceBridgeAsserts && n1Vec[g][k] < 0)
                    throw new InvalidOperationException($"Per-kind non-negativity violated at cell {g} kind {k}.");
                s1 += n1Vec[g][k];
            }
            if (enforceBridgeAsserts && s1 > cap.Value)
                throw new InvalidOperationException($"Shared capacity invariant violated at cell {g}: {s1} > {cap.Value}.");
            if (enforceBridgeAsserts)
            {
                for (var k = 0; k < n1Vec[g].Length && k < kindExpect[g].Length; k++)
                    if (n1Vec[g][k] - n0Vec[g][k] != kindExpect[g][k])
                        throw new InvalidOperationException($"Per-kind accounting violated at cell {g} kind {k}.");
            }

            if (enforceBridgeAsserts && DisciplineOf(g) != VesselCellDiscipline.Bag)
            {
                var q = p1Lists[g];
                if (q.Count != s1)
                    throw new InvalidOperationException($"Bridge (I-a) violated at cell {g}: queue count {q.Count} != total {s1}.");
                var hist = new int[n1Vec[g].Length];
                foreach (var pr in q)
                {
                    hist[pr.Kind]++;
                    if (pr.Id > 0 && !liveAfter.TryAdd(pr.Id, Cells[g]))
                        throw new InvalidOperationException($"Bridge (I-b) no-cloning violated: duplicate live ParcelId {pr.Id}.");
                }
                for (var k = 0; k < hist.Length; k++)
                {
                    if (hist[k] != n1Vec[g][k])
                        throw new InvalidOperationException($"Bridge (I-a) histogram mismatch at cell {g} kind {k}.");
                }
            }

            n1Tot[g] = s1 > int.MaxValue ? int.MaxValue : (int)s1;
            finSum0 += n0Tot[g];
            finSum1 += s1;
        }

        if (enforceBridgeAsserts && finSum1 - finSum0 != expectTotal)
            throw new InvalidOperationException($"Total accounting invariant violated: delta {finSum1 - finSum0} != expected {expectTotal}.");

        if (enforceBridgeAsserts)
        {
            var movedById = new Dictionary<int, VesselUnitTransfer>();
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
                        throw new InvalidOperationException($"Bridge (I-c) no-teleportation violated for ParcelId {id}.");
                }
            }
            foreach (var (id, beforeLoc) in liveBefore)
            {
                if (!liveAfter.ContainsKey(id))
                {
                    if (!movedById.TryGetValue(id, out var tr)
                        || (tr.SrcOwnerMachine, tr.SrcOwnerCell) != beforeLoc
                        || !tr.IdErased)
                        throw new InvalidOperationException($"Bridge (I-d) erasure accounting violated for vanished ParcelId {id}.");
                }
            }
        }

        // Bridge (I-e): every hold's carrier is live after Move and Recipes, and the hold forest stays acyclic
        if (enforceBridgeAsserts && _holdCarrier.Count > 0)
        {
            foreach (var (holdG, carrier) in _holdCarrier)
            {
                if (!liveAfter.TryGetValue(carrier, out _))
                    throw new InvalidOperationException($"Bridge (I-e) violated: carrier {carrier} of hold cell {holdG} is not live.");
                var seen = new HashSet<int> { holdG };
                var cur = holdG;
                while (_holdCarrier.TryGetValue(cur, out var c) && liveAfter.TryGetValue(c, out var loc))
                {
                    if (!Gid.TryGetValue(loc, out var lg) || lg is null) break;
                    if (!seen.Add(lg.Value))
                        throw new InvalidOperationException($"Bridge (I-e) violated: containment cycle through cell {holdG}.");
                    cur = lg.Value;
                }
            }
        }

        // Build new state per machine
        var prevs = new List<VesselMachineState>(Machines.Count);
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            var prev = m.State!;
            prevs.Add(prev);
            var nArr = new int[m.Cap.Count];
            var vecArr = new int[m.Cap.Count][];
            var parcelArr = new List<VesselParcel>[m.Cap.Count];
            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (!m.Proxy.ContainsKey(ci))
                {
                    var g = Gid[(mi, ci)]!.Value;
                    nArr[ci] = n1Tot[g];
                    vecArr[ci] = n1Vec[g];
                    parcelArr[ci] = p1Lists[g];
                }
                else
                {
                    vecArr[ci] = new int[m.KindCount];
                    parcelArr[ci] = [];
                }
            }

            var f = new int[m.Pipes.Count];
            var t = new int[m.Pipes.Count];
            var b = new int[m.Pipes.Count];
            var d = new int[m.Pipes.Count];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                var key = (mi, k);
                if (moves.TryGetValue(key, out var mv))
                {
                    var o = offerSeq[key].Count;
                    var a = acc[key];
                    f[k] = mv.Step * a;
                    b[k] = o - a;
                    d[k] = CapOf(mv.Dir.SrcGid) is not null ? p.Width - o : 0;
                }
                t[k] = prev.T[k] + f[k];
            }

            m.State = new VesselMachineState
            {
                N = nArr,
                Vec = vecArr,
                Parcels = parcelArr,
                F = f,
                T = t,
                B = b,
                D = d,
                G = Enumerable.Repeat<int?>(0, m.Goals.Count).ToArray(),
                R = [.. prev.R],
                S = [.. prev.S],
                GWord = [.. prev.GWord],
                L = [.. prev.L],
                K = [.. prev.K],
                A = Enumerable.Repeat(1, m.Joins.Count).ToArray(),
                X = firedBy[mi],
                Z = heldByRoom[mi],
                KOccluded = null
            };
        }

        // 6. Judge + 7. Gather
        for (var mi = 0; mi < Machines.Count; mi++)
            Machines[mi].Judge(Machines[mi].State!, prevs[mi]);
        Gather();

        LastTick = new VesselTickTelemetry(unitTransfers, typedTransfers, idDetails, acceptedIntoCellByKind, quantumWorkCapped)
        {
            RecipeFirings = recipeFirings,
            RecipeDetails = recipeDetails
        };
    }
    /// <summary>V5 carrier guards over the raw offers of this tick. Every carrier offered anywhere is "moving";
    /// a carrier unit waits (its ordered prefix is truncated before Accept) when its destination would erase its
    /// identity, when the destination hold rides (at any depth) on a moving carrier (hold-at-rest: this alone makes a
    /// runtime containment cycle impossible, in any arbitration order), or when arriving would nest too deep.</summary>
    private void GuardCarriers(
        int tick,
        Dictionary<(int Mi, int K), (VesselCompiledPipeDirection Dir, int Step)> moves,
        Dictionary<(int Mi, int K), List<VesselParcel>> offerSeq,
        List<VesselIdPressureDetail> idDetails)
    {
        var moving = new HashSet<int>();
        foreach (var seq in offerSeq.Values)
            foreach (var u in seq)
                if (u.Id > 0 && _carrierHolds.ContainsKey(u.Id))
                    moving.Add(u.Id);
        if (moving.Count == 0)
            return;

        var hostIndex = ParcelHostIndex();
        foreach (var (key, mv) in moves)
        {
            if (!offerSeq.TryGetValue(key, out var seq))
                continue;
            for (var r = 0; r < seq.Count; r++)
            {
                var u = seq[r];
                if (u.Id <= 0 || !_carrierHolds.ContainsKey(u.Id))
                    continue;
                var dst = mv.Dir.DstGid;
                VesselIdPressureKind? held = null;
                if (CapOf(dst) is null || DisciplineOf(dst) == VesselCellDiscipline.Bag || mv.Dir.Coarsened)
                {
                    held = VesselIdPressureKind.CarrierErasureHeld;
                }
                else
                {
                    var depth = 0;
                    var cur = dst;
                    var guard = 0;
                    while (_holdCarrier.TryGetValue(cur, out var c) && guard++ <= VesselLimits.MaxCarrierDepth + 1)
                    {
                        depth++;
                        if (moving.Contains(c))
                        {
                            held = VesselIdPressureKind.HoldInMotion;
                            break;
                        }
                        if (!hostIndex.TryGetValue(c, out var host))
                            break;
                        cur = host;
                    }
                    if (held is null && depth + HeightOf(u.Id, hostIndex) > VesselLimits.MaxCarrierDepth)
                        held = VesselIdPressureKind.ContainmentDepth;
                }
                if (held is { } kind)
                {
                    idDetails.Add(new VesselIdPressureDetail(
                        tick, key.Mi, key.K, kind,
                        mv.Dir.SrcOwnerMachine, mv.Dir.SrcOwnerCell, u.Id, u.Kind, null));
                    seq.RemoveRange(r, seq.Count - r);
                    break;
                }
            }
        }
    }

    /// <summary>V5 phase 4: atomic local recipes. Each machine's open recipes are visited by a fair rotor, one firing
    /// at a time. A firing is admitted only if every aggregated input is covered by the remaining phase-start stock and
    /// every cell's net expansion <c>max(0, out - in)</c> fits the remaining phase-start room; it then applies all
    /// deltas at once. Products and freed room are not available to other firings until the next tick.</summary>
    private void RunRecipes(
        int tick,
        bool[][] recipeOpen,
        int[][] n0Vec,
        int[][] n1Vec,
        long[][] kindExpect,
        ref int expectTotal,
        ref int totalQuantumWork,
        ref bool quantumWorkCapped,
        int[][] firedBy,
        int[][] heldByRoom,
        List<VesselRecipeFiring> firings,
        List<VesselRecipeDetail> details)
    {
        if (Machines.All(m => m.Recipes.Count == 0))
            return;

        var remStock = n1Vec.Select(v => (int[])v.Clone()).ToArray();
        var remRoom = new int[Cells.Count];
        var used = n1Vec.Select(v => new int[v.Length]).ToArray();
        for (var g = 0; g < Cells.Count; g++)
        {
            if (CapOf(g) is not int cap) continue;
            long sum = 0;
            foreach (var x in n1Vec[g]) sum += x;
            remRoom[g] = cap - (int)sum;
        }

        List<(int G, int Cell, int K, long Q)> Aggregate(VesselMachine m, List<VesselRecipeTerm> terms)
        {
            var list = new List<(int G, int Cell, int K, long Q)>();
            foreach (var t in terms)
            {
                var g = m.GlobalCell(t.Cell)!.Value;
                var at = list.FindIndex(e => e.G == g && e.K == t.Kind);
                if (at >= 0) list[at] = (g, t.Cell, t.Kind, list[at].Q + t.Count);
                else list.Add((g, t.Cell, t.Kind, t.Count));
            }
            return list;
        }

        static int ClampInt(long v) => v > int.MaxValue ? int.MaxValue : (v < 0 ? 0 : (int)v);

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            var count = m.Recipes.Count;
            if (count == 0 || _recipeQuarantine.Contains(mi))
                continue;
            var blocked = new bool[count];
            var pos = _rrot[mi] % count;
            while (true)
            {
                var progressed = false;
                for (var d = 0; d < count; d++)
                {
                    var idx = (pos + d) % count;
                    var r = m.Recipes[idx];
                    if (!recipeOpen[mi][idx] || blocked[idx] || firedBy[mi][idx] >= r.Width)
                        continue;

                    var need = Aggregate(m, r.Inputs);
                    var outs = Aggregate(m, r.Outputs);

                    VesselRecipeDetail? fail = null;
                    foreach (var (g, cell, k, q) in need)
                    {
                        var have = remStock[g][k];
                        if (have >= q) continue;
                        var contested = (long)n0Vec[g][k] - used[g][k] >= q;
                        fail = new VesselRecipeDetail(tick, mi, idx,
                            contested ? VesselRecipePressureKind.InputContested : VesselRecipePressureKind.InputShort,
                            ClampInt(q - have), cell, k);
                        break;
                    }

                    var net = new Dictionary<int, (int Cell, long Net)>();
                    if (fail is null)
                    {
                        foreach (var (g, cell, _, q) in outs)
                            net[g] = net.TryGetValue(g, out var e) ? (e.Cell, e.Net + q) : (cell, q);
                        foreach (var (g, cell, _, q) in need)
                            net[g] = net.TryGetValue(g, out var e) ? (e.Cell, e.Net - q) : (cell, -q);
                        foreach (var (g, (cell, n)) in net)
                        {
                            if (n <= 0 || remRoom[g] >= n) continue;
                            fail = new VesselRecipeDetail(tick, mi, idx, VesselRecipePressureKind.RoomShort, ClampInt(n - remRoom[g]), cell, null);
                            var payable = r.Width - firedBy[mi][idx];
                            foreach (var (ig, _, ik, iq) in need)
                            {
                                var b = remStock[ig][ik] / iq;
                                if (b < payable) payable = (int)b;
                            }
                            heldByRoom[mi][idx] = payable;
                            break;
                        }
                    }

                    if (fail is { } f)
                    {
                        details.Add(f);
                        blocked[idx] = true;
                        continue;
                    }

                    long cost = 0;
                    foreach (var e in need) cost += e.Q;
                    foreach (var e in outs) cost += e.Q;
                    if (totalQuantumWork + cost > VesselLimits.MaxQuantumWorkPerTick)
                    {
                        quantumWorkCapped = true;
                        details.Add(new VesselRecipeDetail(tick, mi, idx, VesselRecipePressureKind.WorkCapped, ClampInt(cost), null, null));
                        blocked[idx] = true;
                        continue;
                    }

                    foreach (var (g, _, k, q) in need)
                    {
                        var qi = (int)q;
                        remStock[g][k] -= qi;
                        used[g][k] += qi;
                        n1Vec[g][k] -= qi;
                        kindExpect[g][k] -= qi;
                        expectTotal -= qi;
                    }
                    foreach (var (g, _, k, q) in outs)
                    {
                        var qi = (int)q;
                        n1Vec[g][k] += qi;
                        kindExpect[g][k] += qi;
                        expectTotal += qi;
                    }
                    foreach (var (g, (_, n)) in net)
                        if (n > 0) remRoom[g] -= (int)n;
                    totalQuantumWork += (int)cost;
                    firedBy[mi][idx]++;
                    pos = (idx + 1) % count;
                    progressed = true;
                    break;
                }
                if (!progressed)
                    break;
            }
            _rrot[mi] = pos;

            for (var idx = 0; idx < count; idx++)
            {
                var b = firedBy[mi][idx];
                if (b == 0) continue;
                var r = m.Recipes[idx];
                firings.Add(new VesselRecipeFiring(tick, mi, idx, b,
                    [.. r.Inputs.Select(t => t with { Count = t.Count * b })],
                    [.. r.Outputs.Select(t => t with { Count = t.Count * b })]));
            }
        }
    }
}
