using System.Text;
using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Reference to a noun's live body inside a scene assembly (contiguous machine range).</summary>
public readonly record struct VesselNounRef(int FirstMachine, int MachineCount)
{
    public bool Contains(int machineIndex) =>
        machineIndex >= FirstMachine && machineIndex < FirstMachine + MachineCount;

    public static VesselNounRef Single(int machineIndex) => new(machineIndex, 1);
}

/// <summary>Coarse, relabel-invariant structural prefilter (O(V+E)).
/// Advisory lookup hint ONLY — equal buckets NEVER authorize pruning or evidence transport.</summary>
public readonly record struct VesselShapeBucket(
    int MachineCount,
    int CellCount,
    int ExteriorCount,
    int PipeCount,
    int ActivePipeCount,
    int SparePipeCount,
    int MarkCount,
    int GoalCount,
    int JoinCount,
    int PortCount,
    int SocketCount,
    int OrientSum)
{
    public static VesselShapeBucket Of(IReadOnlyList<VesselMachine> sceneMachines, VesselNounRef nounRef)
    {
        var cells = 0;
        var ext = 0;
        var pipes = 0;
        var active = 0;
        var spares = 0;
        var marks = 0;
        var goals = 0;
        var joins = 0;
        var ports = 0;
        var sockets = 0;
        var orientSum = 0;

        for (var i = 0; i < nounRef.MachineCount; i++)
        {
            var m = sceneMachines[nounRef.FirstMachine + i];
            cells += m.Cap.Count;
            foreach (var c in m.Cap)
            {
                if (c is null) ext++;
            }
            pipes += m.Pipes.Count;
            foreach (var p in m.Pipes)
            {
                if (p.Active) active++;
                if (p.Spare) spares++;
            }
            marks += m.Marks.Count;
            goals += m.Goals.Count;
            joins += m.Joins.Count;
            ports += m.Port.Count;
            sockets += m.Sockets.Count;
            orientSum += m.Orient;
        }

        return new VesselShapeBucket(
            nounRef.MachineCount, cells, ext, pipes, active, spares,
            marks, goals, joins, ports, sockets, orientSum);
    }

    public static VesselShapeBucket Of(VesselMachine machine) =>
        Of([machine], VesselNounRef.Single(0));
}

/// <summary>Exact relabel-invariant canonical key separating <paramref name="Structure"/> from <paramref name="State"/>.
/// Computed via WL color refinement + capped permutation search preserving pipe execution order and port lane order.
/// When the symmetry cap is exceeded, <paramref name="Unique"/> is true and a unique serial is emitted so zero false sharing occurs.</summary>
public readonly record struct VesselBodyKey(string Structure, string State, bool Unique)
{
    public const int DefaultPermutationCap = 720;
    private static long _uniqueCounter;

    /// <summary>Result of joint body + external parcel-handle canonicalization.</summary>
    public sealed record CanonicalBindingResult(
        VesselBodyKey Key,
        IReadOnlyDictionary<int, int> ParcelIdMap,
        IReadOnlyList<int> CanonicalGoalParcelIds);

    public static VesselBodyKey Compute(
        VesselMachine machine,
        int maxPermutations = DefaultPermutationCap) =>
        Compute([machine], VesselNounRef.Single(0), maxPermutations);

    /// <summary>Computes a canonical V4 body key jointly with caller-provided goal/binding parcel IDs,
    /// transporting each positive handle through the exact winning alpha-renaming map.</summary>
    public static CanonicalBindingResult ComputeWithBindings(
        VesselMachine machine,
        IReadOnlyList<int> goalParcelIds,
        int maxPermutations = DefaultPermutationCap) =>
        CanonicalizeV4Machine(machine, VesselNounRef.Single(0), goalParcelIds, maxPermutations);

    public static VesselBodyKey Compute(
        IReadOnlyList<VesselMachine> sceneMachines,
        VesselNounRef nounRef,
        int maxPermutations = DefaultPermutationCap)
    {
        if (nounRef.FirstMachine < 0 || nounRef.MachineCount <= 0
            || nounRef.FirstMachine + nounRef.MachineCount > sceneMachines.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(nounRef));
        }

        var structParts = new string[nounRef.MachineCount];
        var stateParts = new string[nounRef.MachineCount];
        var unique = false;

        // For multi-machine bodies, pin kind symmetry to identity on any machine participating in an internal
        // cross-machine material seam so sibling machines cannot independently permute shared kinds into a collision!
        var pinKindOnOffset = new bool[nounRef.MachineCount];
        if (nounRef.MachineCount >= 2)
        {
            for (var off = 0; off < nounRef.MachineCount; off++)
            {
                var sm = sceneMachines[nounRef.FirstMachine + off];
                foreach (var (_, ep) in sm.Proxy)
                {
                    if (!ep.Formal && nounRef.Contains(ep.Peer))
                    {
                        pinKindOnOffset[off] = true;
                        pinKindOnOffset[ep.Peer - nounRef.FirstMachine] = true;
                    }
                }
            }
        }

        for (var offset = 0; offset < nounRef.MachineCount; offset++)
        {
            var m = sceneMachines[nounRef.FirstMachine + offset];
            if (!m.IsPlainV3)
            {
                var v4 = CanonicalizeV4Machine(m, nounRef, [], maxPermutations, pinKindOnOffset[offset]);
                if (v4.Key.Unique)
                    return v4.Key;
                structParts[offset] = v4.Key.Structure;
                stateParts[offset] = v4.Key.State;
                continue;
            }
            var (sKey, sUnique) = CanonicalizeMachine(m, nounRef, includeState: false, maxPermutations);
            var (stKey, stUnique) = CanonicalizeMachine(m, nounRef, includeState: true, maxPermutations);
            if (sUnique || stUnique)
            {
                unique = true;
                break;
            }
            structParts[offset] = sKey;
            stateParts[offset] = stKey;
        }

        if (unique)
        {
            var id = Interlocked.Increment(ref _uniqueCounter);
            var u = $"UNIQUE#{id}";
            return new VesselBodyKey(u, u, Unique: true);
        }

        return new VesselBodyKey(
            string.Join("||", structParts),
            string.Join("||", stateParts),
            Unique: false);
    }

    /// <summary>Returns a cell-renumbered clone of <paramref name="machine"/> using bijection <paramref name="oldToNew"/>
    /// (for relabel-invariance tests and transport verification). Preserves pipe, mark, goal, join, socket, and port order.</summary>
    public static VesselMachine RenumberCells(VesselMachine machine, IReadOnlyList<int> oldToNew)
    {
        var n = machine.Cap.Count;
        if (oldToNew.Count != n)
            throw new ArgumentException("Permutation length must match cell count.", nameof(oldToNew));
        var newToOld = new int[n];
        var seen = new bool[n];
        for (var oldIdx = 0; oldIdx < n; oldIdx++)
        {
            var ni = oldToNew[oldIdx];
            if (ni < 0 || ni >= n || seen[ni])
                throw new ArgumentException("Not a valid bijection over cell indices.", nameof(oldToNew));
            seen[ni] = true;
            newToOld[ni] = oldIdx;
        }

        var copy = new VesselMachine(machine.Orient) { KindCount = machine.KindCount };
        for (var newIdx = 0; newIdx < n; newIdx++)
        {
            var oldIdx = newToOld[newIdx];
            copy.Cap.Add(machine.Cap[oldIdx]);
            copy.InitialN.Add(machine.InitialN[oldIdx]);
            if (machine.Proxy.TryGetValue(oldIdx, out var ep))
                copy.Proxy[newIdx] = ep;
            if (machine.InitialVec.TryGetValue(oldIdx, out var vec))
                copy.InitialVec[newIdx] = (int[])vec.Clone();
            if (machine.CellDisciplines.TryGetValue(oldIdx, out var disc))
                copy.CellDisciplines[newIdx] = disc;
            if (machine.InitialParcels.TryGetValue(oldIdx, out var plist))
                copy.InitialParcels[newIdx] = new List<VesselParcel>(plist);
            if (machine.ProxyKindMaps.TryGetValue(oldIdx, out var kmap))
                copy.ProxyKindMaps[newIdx] = (int[])kmap.Clone();
            if (machine.Holds.TryGetValue(oldIdx, out var holdCarrier))
                copy.Holds[newIdx] = holdCarrier;
        }
        foreach (var (a, b) in machine.Pins)
            copy.Pins.Add((oldToNew[a], oldToNew[b]));
        foreach (var p in machine.Pipes)
        {
            var pc = p.Clone();
            pc.A = oldToNew[p.A];
            pc.B = oldToNew[p.B];
            if (pc.Use is VesselRef u)
                pc.Use = RemapRef(u, oldToNew);
            for (var gi = 0; gi < pc.Gates.Count; gi++)
                pc.Gates[gi] = pc.Gates[gi] with { Ref = RemapRef(pc.Gates[gi].Ref, oldToNew) };
            if (pc.Recruit is not null)
            {
                for (var ri = 0; ri < pc.Recruit.Count; ri++)
                    pc.Recruit[ri] = pc.Recruit[ri] with { Ref = RemapRef(pc.Recruit[ri].Ref, oldToNew) };
            }
            copy.Pipes.Add(pc);
        }
        foreach (var mk in machine.Marks)
        {
            var mc = mk.Clone();
            if (mc.Atom is not null)
                mc.Atom = RemapAtom(mc.Atom, oldToNew);
            if (mc.MarkAtom is not null)
                mc.MarkAtom = RemapAtom(mc.MarkAtom, oldToNew);
            if (mc.PathCell is int pc)
                mc.PathCell = oldToNew[pc];
            if (mc.RegionCell is int rc)
                mc.RegionCell = oldToNew[rc];
            copy.Marks.Add(mc);
        }
        foreach (var g in machine.Goals)
            copy.Goals.Add(g with { Ref = RemapRef(g.Ref, oldToNew) });
        foreach (var j in machine.Joins)
            copy.Joins.Add(new VesselJoin(RemapRef(j.R0, oldToNew), RemapRef(j.R1, oldToNew), RemapRef(j.R2, oldToNew), j.Threshold));
        foreach (var pr in machine.Port)
            copy.Port.Add(RemapRef(pr, oldToNew));
        copy.Sockets.AddRange(machine.Sockets);
        foreach (var (sj, vgates) in machine.SocketGates)
            copy.SocketGates[sj] = vgates.Select(g => g with { Ref = RemapRef(g.Ref, oldToNew) }).ToList();
        foreach (var r in machine.Recipes)
        {
            var rc = new VesselRecipe(
                r.Inputs.Select(t => t with { Cell = oldToNew[t.Cell] }).ToList(),
                r.Outputs.Select(t => t with { Cell = oldToNew[t.Cell] }).ToList(),
                r.Width,
                r.Gates.Select(g => g with { Ref = RemapRef(g.Ref, oldToNew) }).ToList(),
                r.Spare,
                r.Recruit?.Select(g => g with { Ref = RemapRef(g.Ref, oldToNew) }).ToList())
            {
                Active = r.Active
            };
            copy.Recipes.Add(rc);
        }
        return copy;
    }

    private static (string Key, bool Unique) CanonicalizeMachine(
        VesselMachine m,
        VesselNounRef nounRef,
        bool includeState,
        int maxPermutations)
    {
        var n = m.Cap.Count;
        if (n == 0)
            return (SerializeWithPermutation(m, nounRef, [], includeState), false);

        // 1. Initial cell colors (purely local, cell-index-free)
        var colors = new int[n];
        var sigMap = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var c = 0; c < n; c++)
        {
            var sig = InitialCellSignature(m, nounRef, c, includeState);
            if (!sigMap.TryGetValue(sig, out var cid))
            {
                cid = sigMap.Count;
                sigMap[sig] = cid;
            }
            colors[c] = cid;
        }

        // Normalize initial color IDs lexicographically by signature so color ordering is relabel-invariant!
        colors = CanonicalizeColorIds(colors, sigMap);

        // 2. WL-1 color refinement rounds until stable
        var maxRounds = n + 2;
        for (var round = 0; round < maxRounds; round++)
        {
            var nextSigs = new string[n];
            for (var c = 0; c < n; c++)
                nextSigs[c] = RefinedCellSignature(m, c, colors);

            var uniqueSigs = nextSigs.Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal).ToList();
            var rank = new Dictionary<string, int>(uniqueSigs.Count, StringComparer.Ordinal);
            for (var i = 0; i < uniqueSigs.Count; i++)
                rank[uniqueSigs[i]] = i;

            var nextColors = new int[n];
            var changed = false;
            for (var c = 0; c < n; c++)
            {
                nextColors[c] = rank[nextSigs[c]];
                if (nextColors[c] != colors[c])
                    changed = true;
            }
            colors = nextColors;
            if (!changed)
                break;
        }

        // 3. Group cells by refined color (ordered by color ID)
        var groups = new SortedDictionary<int, List<int>>();
        for (var c = 0; c < n; c++)
        {
            if (!groups.TryGetValue(colors[c], out var list))
            {
                list = [];
                groups[colors[c]] = list;
            }
            list.Add(c);
        }

        // Check total permutation count BEFORE enumerating
        long totalPerms = 1;
        foreach (var grp in groups.Values)
        {
            for (var k = 2; k <= grp.Count; k++)
            {
                totalPerms *= k;
                if (totalPerms > maxPermutations)
                    return ("", true);
            }
        }

        // 4. Enumerate all color-preserving permutations (<= maxPermutations) and take lexicographic minimum
        var groupLists = groups.Values.Select(g => g.ToArray()).ToArray();
        var perm = new int[n];
        string? best = null;
        var visited = 0;

        void SearchGroup(int gIdx, int nextCanonIdx)
        {
            if (visited > maxPermutations)
                return;
            if (gIdx == groupLists.Length)
            {
                visited++;
                if (visited > maxPermutations)
                    return;
                var candidate = SerializeWithPermutation(m, nounRef, perm, includeState);
                if (best is null || string.CompareOrdinal(candidate, best) < 0)
                    best = candidate;
                return;
            }

            var arr = groupLists[gIdx];
            PermuteArray(arr, 0, () =>
            {
                for (var i = 0; i < arr.Length; i++)
                    perm[arr[i]] = nextCanonIdx + i;
                SearchGroup(gIdx + 1, nextCanonIdx + arr.Length);
            });
        }

        void PermuteArray(int[] arr, int start, Action onReady)
        {
            if (visited > maxPermutations)
                return;
            if (start == arr.Length)
            {
                onReady();
                return;
            }
            for (var i = start; i < arr.Length; i++)
            {
                (arr[start], arr[i]) = (arr[i], arr[start]);
                PermuteArray(arr, start + 1, onReady);
                (arr[start], arr[i]) = (arr[i], arr[start]);
                if (visited > maxPermutations)
                    return;
            }
        }

        SearchGroup(0, 0);
        if (visited > maxPermutations || best is null)
            return ("", true);
        return (best, false);
    }

    private static int[] CanonicalizeColorIds(int[] colors, Dictionary<string, int> sigMap)
    {
        var ordered = sigMap.OrderBy(kv => kv.Key, StringComparer.Ordinal).ToList();
        var remap = new int[ordered.Count];
        for (var rank = 0; rank < ordered.Count; rank++)
            remap[ordered[rank].Value] = rank;
        var result = new int[colors.Length];
        for (var i = 0; i < colors.Length; i++)
            result[i] = remap[colors[i]];
        return result;
    }

    private static string InitialCellSignature(VesselMachine m, VesselNounRef nounRef, int c, bool includeState)
    {
        var sb = new StringBuilder();
        sb.Append(m.Cap[c] is int cap ? cap.ToString() : "*");
        sb.Append('|');
        if (includeState)
            sb.Append(c < m.InitialN.Count ? m.InitialN[c] : 0);
        sb.Append('|');
        sb.Append(FormatProxy(m, nounRef, c));
        sb.Append("|P:");
        for (var l = 0; l < m.Port.Count; l++)
        {
            if (m.Port[l].Kind == VesselRefKind.Cell && m.Port[l].Index == c)
                sb.Append(l).Append(',');
        }
        // Pipe incidence preserving exact pipe index k (because execution order matters!)
        sb.Append("|E:");
        for (var k = 0; k < m.Pipes.Count; k++)
        {
            var p = m.Pipes[k];
            if (p.A == c) sb.Append('A').Append(k).Append(',');
            if (p.B == c) sb.Append('B').Append(k).Append(',');
            if (p.Use is { Kind: VesselRefKind.Cell } u && u.Index == c) sb.Append('U').Append(k).Append(',');
            for (var gi = 0; gi < p.Gates.Count; gi++)
                if (p.Gates[gi].Ref.Kind == VesselRefKind.Cell && p.Gates[gi].Ref.Index == c)
                    sb.Append('g').Append(k).Append('.').Append(gi).Append(',');
            if (p.Recruit is not null)
                for (var ri = 0; ri < p.Recruit.Count; ri++)
                    if (p.Recruit[ri].Ref.Kind == VesselRefKind.Cell && p.Recruit[ri].Ref.Index == c)
                        sb.Append('r').Append(k).Append('.').Append(ri).Append(',');
        }
        // Goal and Join cell-ref incidence
        for (var i = 0; i < m.Goals.Count; i++)
            if (m.Goals[i].Ref.Kind == VesselRefKind.Cell && m.Goals[i].Ref.Index == c)
                sb.Append("|G").Append(i);
        for (var i = 0; i < m.Joins.Count; i++)
        {
            var j = m.Joins[i];
            if (j.R0.Kind == VesselRefKind.Cell && j.R0.Index == c) sb.Append("|J0.").Append(i);
            if (j.R1.Kind == VesselRefKind.Cell && j.R1.Index == c) sb.Append("|J1.").Append(i);
            if (j.R2.Kind == VesselRefKind.Cell && j.R2.Index == c) sb.Append("|J2.").Append(i);
        }
        // Mark incidence preserving exact mark index
        sb.Append("|M:");
        for (var i = 0; i < m.Marks.Count; i++)
        {
            var mk = m.Marks[i];
            if (AtomCellIndex(mk.Atom) == c) sb.Append('a').Append(i).Append(mk.Atom![0]).Append(',');
            if (AtomCellIndex(mk.MarkAtom) == c) sb.Append('m').Append(i).Append(mk.MarkAtom![0]).Append(',');
            if (mk.PathCell == c) sb.Append('p').Append(i).Append(',');
        }
        return sb.ToString();
    }

    private static string RefinedCellSignature(VesselMachine m, int c, int[] colors)
    {
        var sb = new StringBuilder();
        sb.Append(colors[c]).Append('|');
        for (var k = 0; k < m.Pipes.Count; k++)
        {
            var p = m.Pipes[k];
            if (p.A == c) sb.Append("o").Append(k).Append(':').Append(colors[p.B]).Append(',');
            if (p.B == c) sb.Append("i").Append(k).Append(':').Append(colors[p.A]).Append(',');
        }
        var pinColors = new List<int>();
        foreach (var (a, b) in m.Pins)
        {
            if (a == c) pinColors.Add(colors[b]);
            else if (b == c) pinColors.Add(colors[a]);
        }
        pinColors.Sort();
        sb.Append("|pin:");
        foreach (var pc in pinColors)
            sb.Append(pc).Append(',');
        return sb.ToString();
    }

    private static string SerializeWithPermutation(
        VesselMachine m,
        VesselNounRef nounRef,
        int[] oldToNew,
        bool includeState)
    {
        var n = m.Cap.Count;
        var newToOld = new int[n];
        for (var oldIdx = 0; oldIdx < n; oldIdx++)
            newToOld[oldToNew[oldIdx]] = oldIdx;

        var sb = new StringBuilder();
        sb.Append("O:").Append(m.Orient);

        // Cells in canonical index order
        sb.Append("|C:");
        for (var ni = 0; ni < n; ni++)
        {
            var oi = newToOld[ni];
            sb.Append(m.Cap[oi] is int cap ? cap.ToString() : "*");
            if (includeState)
                sb.Append('=').Append(oi < m.InitialN.Count ? m.InitialN[oi] : 0);
            var px = FormatProxy(m, nounRef, oi);
            if (px.Length > 0)
                sb.Append('{').Append(px).Append('}');
            sb.Append(',');
        }

        // Pins (canonical sorted pairs)
        if (m.Pins.Count > 0)
        {
            sb.Append("|PIN:");
            var pairs = new List<(int A, int B)>(m.Pins.Count);
            foreach (var (a, b) in m.Pins)
            {
                var na = oldToNew[a];
                var nb = oldToNew[b];
                pairs.Add(na <= nb ? (na, nb) : (nb, na));
            }
            pairs.Sort();
            foreach (var (a, b) in pairs)
                sb.Append(a).Append('-').Append(b).Append(',');
        }

        // Pipes in exact authored execution order (preserves contention / tie-breaking fidelity!)
        sb.Append("|P:");
        foreach (var p in m.Pipes)
        {
            sb.Append(oldToNew[p.A]).Append('>').Append(oldToNew[p.B])
              .Append('w').Append(p.Width)
              .Append('k').Append(p.Cost)
              .Append(p.Spare ? 'S' : 'P')
              .Append(p.Active ? '1' : '0')
              .Append(p.Neg ? 'N' : 'n');
            if (p.Use is VesselRef u)
            {
                var ur = RemapRef(u, oldToNew);
                sb.Append('u').Append((int)ur.Kind).Append('.').Append(ur.Index);
            }
            if (p.Gates.Count > 0)
            {
                sb.Append('[');
                foreach (var g in p.Gates)
                {
                    var gr = RemapRef(g.Ref, oldToNew);
                    sb.Append((int)gr.Kind).Append('.').Append(gr.Index)
                      .Append(g.Certain ? ':' : '~').Append(g.Mask).Append(';');
                }
                sb.Append(']');
            }
            if (p.Recruit is { Count: > 0 })
            {
                sb.Append('^');
                foreach (var g in p.Recruit)
                {
                    var gr = RemapRef(g.Ref, oldToNew);
                    sb.Append((int)gr.Kind).Append('.').Append(gr.Index)
                      .Append(g.Certain ? ':' : '~').Append(g.Mask).Append(';');
                }
            }
            sb.Append(',');
        }

        // Marks in exact landmark index order
        if (m.Marks.Count > 0)
        {
            sb.Append("|L:");
            foreach (var mk in m.Marks)
            {
                sb.Append((int)mk.Kind).Append(':')
                  .Append(mk.Atom is not null ? RemapAtom(mk.Atom, oldToNew) : "").Append(':')
                  .Append(mk.MarkInt?.ToString() ?? "").Append(':')
                  .Append(mk.MarkAtom is not null ? RemapAtom(mk.MarkAtom, oldToNew) : "").Append(':')
                  .Append(mk.Resolution).Append(':')
                  .Append(mk.Edge?.ToString() ?? "").Append(':')
                  .Append(mk.PathCell is int pc ? oldToNew[pc].ToString() : "").Append(':')
                  .Append(mk.Support).Append(',');
            }
        }

        // Goals
        if (m.Goals.Count > 0)
        {
            sb.Append("|G:");
            foreach (var g in m.Goals)
            {
                var gr = RemapRef(g.Ref, oldToNew);
                sb.Append((int)gr.Kind).Append('.').Append(gr.Index).Append('=').Append(g.Want).Append(',');
            }
        }

        // Joins
        if (m.Joins.Count > 0)
        {
            sb.Append("|J:");
            foreach (var j in m.Joins)
            {
                var r0 = RemapRef(j.R0, oldToNew);
                var r1 = RemapRef(j.R1, oldToNew);
                var r2 = RemapRef(j.R2, oldToNew);
                sb.Append((int)r0.Kind).Append('.').Append(r0.Index).Append('+')
                  .Append((int)r1.Kind).Append('.').Append(r1.Index).Append('+')
                  .Append((int)r2.Kind).Append('.').Append(r2.Index).Append('@').Append(j.Threshold).Append(',');
            }
        }

        // Port lanes in exact lane order
        sb.Append("|O:");
        foreach (var pr in m.Port)
        {
            var idx = pr.Kind == VesselRefKind.Cell ? oldToNew[pr.Index] : pr.Index;
            sb.Append((int)pr.Kind).Append('.').Append(idx).Append(',');
        }

        // Sockets in exact index order (external cross-noun seams serialized as open slots, never peer machine index!)
        if (m.Sockets.Count > 0)
        {
            sb.Append("|K:");
            foreach (var s in m.Sockets)
            {
                if (s.Formal)
                    sb.Append("?,");
                else if (nounRef.Contains(s.Peer))
                    sb.Append("INT:").Append(s.Peer - nounRef.FirstMachine).Append('.').Append(s.Lane).Append(',');
                else
                    sb.Append("EXT:W,");
            }
        }

        // V5 Holds, SocketGates, Recipes, InRegion marks
        if (m.Holds.Count > 0)
        {
            sb.Append("|HD:");
            foreach (var (hc, cid) in m.Holds.OrderBy(kv => oldToNew[kv.Key]))
                sb.Append(oldToNew[hc]).Append('^').Append(cid).Append(',');
        }
        if (m.SocketGates.Count > 0)
        {
            sb.Append("|KG:");
            foreach (var (sj, vgates) in m.SocketGates.OrderBy(kv => kv.Key))
            {
                sb.Append(sj).Append(':');
                foreach (var g in vgates)
                {
                    var gr = RemapRef(g.Ref, oldToNew);
                    sb.Append((int)gr.Kind).Append('.').Append(gr.Index).Append(g.Certain ? '=' : '~').Append(g.Mask).Append(';');
                }
                sb.Append(',');
            }
        }
        if (m.Recipes.Count > 0)
        {
            sb.Append("|R:");
            foreach (var r in m.Recipes)
            {
                sb.Append(r.Spare ? (r.Active ? 'R' : 'S') : (r.Active ? 'A' : 'C')).Append(r.Width).Append('[');
                foreach (var t in r.Inputs) sb.Append(oldToNew[t.Cell]).Append('#').Append(t.Kind).Append(':').Append(t.Count).Append('+');
                sb.Append("->");
                foreach (var t in r.Outputs) sb.Append(oldToNew[t.Cell]).Append('#').Append(t.Kind).Append(':').Append(t.Count).Append('+');
                foreach (var g in r.Gates)
                {
                    var gr = RemapRef(g.Ref, oldToNew);
                    sb.Append('?').Append((int)gr.Kind).Append('.').Append(gr.Index).Append(g.Certain ? '=' : '~').Append(g.Mask);
                }
                if (r.Recruit is not null)
                {
                    foreach (var g in r.Recruit)
                    {
                        var gr = RemapRef(g.Ref, oldToNew);
                        sb.Append('^').Append((int)gr.Kind).Append('.').Append(gr.Index).Append(g.Certain ? '=' : '~').Append(g.Mask);
                    }
                }
                sb.Append("],");
            }
        }
        if (m.Marks.Any(mk => mk.Kind == VesselMarkKind.InRegion))
        {
            sb.Append("|IR:");
            for (var mi = 0; mi < m.Marks.Count; mi++)
            {
                var mk = m.Marks[mi];
                if (mk.Kind == VesselMarkKind.InRegion && mk.PathCell is int sc && mk.RegionCell is int rc)
                    sb.Append(mi).Append(':').Append(oldToNew[sc]).Append('>').Append(oldToNew[rc]).Append(',');
            }
        }

        return sb.ToString();
    }

    private static string FormatProxy(VesselMachine m, VesselNounRef nounRef, int cellIndex)
    {
        if (!m.Proxy.TryGetValue(cellIndex, out var ep))
            return "";
        if (ep.Formal)
            return "?";
        if (nounRef.Contains(ep.Peer))
            return $"INT:{ep.Peer - nounRef.FirstMachine}.{ep.Lane}";
        return "EXT:C";
    }

    /// <summary>True ONLY for cell-indexed VESSEL-3 atom letters (n, m, p, o, q).
    /// Pipe-indexed letters (f, t, b, d, g, r, s) MUST NOT be remapped as cell indices!</summary>
    public static bool IsCellAtomLetter(char c) => c is 'n' or 'm' or 'p' or 'o' or 'q';

    private static VesselRef RemapRef(VesselRef r, IReadOnlyList<int> oldToNew) =>
        r.Kind == VesselRefKind.Cell && r.Index >= 0 && r.Index < oldToNew.Count
            ? new VesselRef(VesselRefKind.Cell, oldToNew[r.Index])
            : r;

    private static int? AtomCellIndex(string? atom)
    {
        if (atom is { Length: >= 2 } && IsCellAtomLetter(atom[0]) && int.TryParse(atom.AsSpan(1), out var idx))
            return idx;
        return null;
    }

    private static string RemapAtom(string atom, IReadOnlyList<int> oldToNew)
    {
        if (atom.Length >= 2 && IsCellAtomLetter(atom[0]) && int.TryParse(atom.AsSpan(1), out var idx) && idx >= 0 && idx < oldToNew.Count)
            return $"{atom[0]}{oldToNew[idx]}";
        return atom;
    }

    // ─── Core V4 typed + identity canonicalization ─────────────────────────

    private static CanonicalBindingResult CanonicalizeV4Machine(
        VesselMachine m,
        VesselNounRef nounRef,
        IReadOnlyList<int> goalParcelIds,
        int maxSymmetries,
        bool pinKindSymmetry = false)
    {
        var kCount = m.KindCount;
        var cCount = m.Cap.Count;

        // 1. Determine legal kind symmetries: identity-only if pinned by an internal cross-machine material seam,
        //    or if any Bag cell has a multi-kind outgoing/reversible pipe
        var bagHasMultiKindPipe = false;
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            if (VesselMachine.PopCount(m.GetPipeMask(pk)) < 2) continue;
            var p = m.Pipes[pk];
            var aCanSend = !p.Neg || p.Use is not null;
            var bCanSend = p.Neg || p.Use is not null;
            var aIsBag = p.A >= 0 && p.A < cCount && m.GetDiscipline(p.A) == VesselCellDiscipline.Bag;
            var bIsBag = p.B >= 0 && p.B < cCount && m.GetDiscipline(p.B) == VesselCellDiscipline.Bag;
            if ((aCanSend && aIsBag) || (bCanSend && bIsBag))
            {
                bagHasMultiKindPipe = true;
                break;
            }
        }
        var kindSyms = BuildKindSymmetries(kCount, identityOnly: pinKindSymmetry || (kCount >= 2 && bagHasMultiKindPipe));

        // 2. Partition cells by pinned port role, discipline, proxy, cap, and degree
        var portIndexOfCell = new Dictionary<int, int>();
        for (var pi = 0; pi < m.Port.Count; pi++)
        {
            if (m.Port[pi].Kind == VesselRefKind.Cell && !portIndexOfCell.ContainsKey(m.Port[pi].Index))
                portIndexOfCell[m.Port[pi].Index] = pi;
        }

        var groups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var ci = 0; ci < cCount; ci++)
        {
            var color = V4CellColor(m, nounRef, ci, portIndexOfCell);
            if (!groups.TryGetValue(color, out var list))
                groups[color] = list = [];
            list.Add(ci);
        }

        // 3. Check symmetry budget BEFORE enumerating
        long totalCellPerms = 1;
        var orderedGroups = groups.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Value).ToList();
        var exceeded = kindSyms.Count > maxSymmetries;
        if (!exceeded)
        {
            foreach (var grp in orderedGroups)
            {
                for (var f = 2; f <= grp.Count; f++)
                {
                    totalCellPerms *= f;
                    if (totalCellPerms * kindSyms.Count > maxSymmetries)
                    {
                        exceeded = true;
                        break;
                    }
                }
                if (exceeded) break;
            }
        }

        if (exceeded)
        {
            var uid = Interlocked.Increment(ref _uniqueCounter);
            var tag = $"U:{uid}:";
            var idCells = Enumerable.Range(0, cCount).ToArray();
            var idKinds = Enumerable.Range(0, kCount).ToArray();
            var (rawStruct, _, _) = SerializeV4Canonical(m, nounRef, idCells, idKinds, includeState: false, goalParcelIds);
            var (rawState, rawMap, rawGoals) = SerializeV4Canonical(m, nounRef, idCells, idKinds, includeState: true, goalParcelIds);
            return new CanonicalBindingResult(
                new VesselBodyKey(tag + rawStruct, tag + rawState, Unique: true),
                rawMap,
                rawGoals);
        }

        string? bestStruct = null;
        string? bestFull = null;
        Dictionary<int, int>? bestMap = null;
        int[]? bestGoals = null;

        var cellPerms = EnumerateGroupPermutations(orderedGroups, cCount);
        foreach (var cPerm in cellPerms)
        {
            foreach (var kPerm in kindSyms)
            {
                var (sKey, _, _) = SerializeV4Canonical(m, nounRef, cPerm, kPerm, includeState: false, goalParcelIds);
                var (fKey, idMap, mappedGoals) = SerializeV4Canonical(m, nounRef, cPerm, kPerm, includeState: true, goalParcelIds);
                var cmpS = bestStruct is null ? -1 : string.CompareOrdinal(sKey, bestStruct);
                if (cmpS < 0 || (cmpS == 0 && string.CompareOrdinal(fKey, bestFull) < 0))
                {
                    bestStruct = sKey;
                    bestFull = fKey;
                    bestMap = idMap;
                    bestGoals = mappedGoals;
                }
            }
        }

        return new CanonicalBindingResult(
            new VesselBodyKey(bestStruct ?? "", bestFull ?? "", Unique: false),
            bestMap ?? new Dictionary<int, int>(),
            bestGoals ?? []);
    }

    private static string V4CellColor(VesselMachine m, VesselNounRef nounRef, int ci, Dictionary<int, int> portIndex)
    {
        var px = FormatProxy(m, nounRef, ci);
        var cap = m.Cap[ci]?.ToString() ?? "*";
        var disc = m.GetDiscipline(ci) switch
        {
            VesselCellDiscipline.Fifo => 'F',
            VesselCellDiscipline.Lifo => 'L',
            _ => 'B'
        };
        var pIdx = portIndex.TryGetValue(ci, out var pi) ? pi : -1;
        var outDeg = 0;
        var inDeg = 0;
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            if (m.Pipes[pk].A == ci) outDeg++;
            if (m.Pipes[pk].B == ci) inDeg++;
        }
        return $"p{pIdx}|x{px}|d{disc}|c{cap}|o{outDeg}|i{inDeg}";
    }

    private static (string Serialized, Dictionary<int, int> IdMap, int[] MappedGoals) SerializeV4Canonical(
        VesselMachine m,
        VesselNounRef nounRef,
        int[] newCellForOld,
        int[] newKindForOld,
        bool includeState,
        IReadOnlyList<int> goalParcelIds)
    {
        var cCount = m.Cap.Count;
        var kCount = m.KindCount;
        var oldCellForNew = new int[cCount];
        for (var oldC = 0; oldC < cCount; oldC++)
            oldCellForNew[newCellForOld[oldC]] = oldC;

        var idMap = new Dictionary<int, int>();
        var nextCanonId = 1;

        int AlphaRename(int rawId)
        {
            if (rawId <= 0) return 0; // Anonymous 0 ALWAYS stays fixed at 0!
            if (!idMap.TryGetValue(rawId, out var cid))
            {
                cid = nextCanonId++;
                idMap[rawId] = cid;
            }
            return cid;
        }

        var sb = new StringBuilder();
        sb.Append("O").Append(m.Orient).Append("|K").Append(kCount).Append("|C");
        for (var nc = 0; nc < cCount; nc++)
        {
            var oc = oldCellForNew[nc];
            var disc = m.GetDiscipline(oc);
            var dChar = disc switch
            {
                VesselCellDiscipline.Fifo => 'F',
                VesselCellDiscipline.Lifo => 'L',
                _ => 'B'
            };

            sb.Append('(');
            if (m.Proxy.TryGetValue(oc, out var ep))
            {
                sb.Append(FormatProxy(m, nounRef, oc));
                if (!ep.Formal)
                {
                    // Default implicit bound proxy map to identity [0..kCount-1] so kPerm never aliases!
                    var pmap = m.ProxyKindMaps.TryGetValue(oc, out var explicitMap) && explicitMap.Length >= kCount
                        ? explicitMap
                        : Enumerable.Range(0, kCount).ToArray();
                    var remappedMap = new int[kCount];
                    for (var ok = 0; ok < kCount; ok++)
                        remappedMap[newKindForOld[ok]] = pmap[ok];
                    sb.Append('[').Append(string.Join(",", remappedMap)).Append(']');
                }
            }
            else if (m.Cap[oc] is null)
            {
                sb.Append('*');
            }
            else
            {
                sb.Append(m.Cap[oc]!.Value).Append(dChar);
                if (includeState)
                {
                    if (disc == VesselCellDiscipline.Bag)
                    {
                        var rawVec = m.GetInitialVec(oc);
                        var remappedVec = new int[kCount];
                        for (var ok = 0; ok < kCount; ok++)
                            remappedVec[newKindForOld[ok]] = rawVec[ok];
                        sb.Append(':').Append(string.Join(",", remappedVec));
                    }
                    else
                    {
                        sb.Append(":[");
                        var list = m.GetInitialParcels(oc);
                        for (var slot = 0; slot < list.Count; slot++)
                        {
                            if (slot > 0) sb.Append(',');
                            var p = list[slot];
                            var cid = AlphaRename(p.Id);
                            var ck = newKindForOld[p.Kind];
                            sb.Append(cid).Append('#').Append(ck);
                        }
                        sb.Append(']');
                    }
                }
            }
            sb.Append(')');
        }

        // Pins (sorted undirected pairs)
        sb.Append("|J");
        var remappedPins = m.Pins
            .Select(pin =>
            {
                var a = newCellForOld[pin.A];
                var b = newCellForOld[pin.B];
                return a <= b ? (a, b) : (b, a);
            })
            .OrderBy(p => p.Item1)
            .ThenBy(p => p.Item2);
        foreach (var (a, b) in remappedPins)
            sb.Append('(').Append(a).Append('-').Append(b).Append(')');

        // Pipes (preserve pipe index order since _orot/_irot depend on it!)
        sb.Append("|P");
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            var remappedMask = 0;
            var rawMask = m.GetPipeMask(pk);
            for (var ok = 0; ok < kCount; ok++)
            {
                if (((rawMask >> ok) & 1) != 0)
                    remappedMask |= 1 << newKindForOld[ok];
            }
            sb.Append('(').Append(newCellForOld[p.A]).Append('-').Append(newCellForOld[p.B])
              .Append('w').Append(p.Width).Append('c').Append(p.Cost)
              .Append('s').Append(p.Spare ? 1 : 0).Append('a').Append(p.Active ? 1 : 0)
              .Append('n').Append(p.Neg ? 1 : 0)
              .Append('u').Append(p.Use is VesselRef u ? RemapRef(u, newCellForOld).ToString() : "")
              .Append('g').Append(string.Join(",", p.Gates.Select(g => $"{RemapRef(g.Ref, newCellForOld)}:{(g.Certain ? 1 : 0)}:{g.Mask}")))
              .Append('r').Append(p.Recruit is null ? "" : string.Join(",", p.Recruit.Select(g => $"{RemapRef(g.Ref, newCellForOld)}:{(g.Certain ? 1 : 0)}:{g.Mask}")))
              .Append('#').Append(remappedMask).Append(')');
        }

        // Landmarks (preserving index order + Edge + AtomKind/ThresholdKind)
        sb.Append("|L");
        for (var mkIdx = 0; mkIdx < m.Marks.Count; mkIdx++)
        {
            var mk = m.Marks[mkIdx];
            sb.Append('(').Append((int)mk.Kind).Append(':');
            if (mk.Kind == VesselMarkKind.Open)
            {
                sb.Append(mk.Support);
            }
            else if (mk.Kind == VesselMarkKind.Path)
            {
                sb.Append(newCellForOld[mk.PathCell!.Value]);
            }
            else if (mk.Kind == VesselMarkKind.InRegion)
            {
                sb.Append(newCellForOld[mk.PathCell!.Value]).Append('>').Append(newCellForOld[mk.RegionCell!.Value]);
            }
            else
            {
                if (mk.AtomKind is int ak && AtomCellIndex(mk.Atom) is int ac)
                    sb.Append('n').Append(newCellForOld[ac]).Append('#').Append(newKindForOld[ak]);
                else
                    sb.Append(RemapAtom(mk.Atom!, newCellForOld));

                sb.Append('=');
                if (mk.ThresholdKind is int tk && AtomCellIndex(mk.MarkAtom) is int tc)
                    sb.Append('n').Append(newCellForOld[tc]).Append('#').Append(newKindForOld[tk]);
                else if (mk.MarkAtom is not null)
                    sb.Append(RemapAtom(mk.MarkAtom, newCellForOld));
                else
                    sb.Append(mk.MarkInt!.Value);

                sb.Append('h').Append(mk.Resolution);
                sb.Append('e').Append(mk.Edge is int ed ? ed.ToString() : "_");
            }
            sb.Append(')');
        }

        // Goals
        sb.Append("|G");
        foreach (var g in m.Goals)
            sb.Append('(').Append(RemapRef(g.Ref, newCellForOld)).Append(':').Append(g.Want).Append(')');

        // Joins
        sb.Append("|A");
        foreach (var j in m.Joins)
            sb.Append('(').Append(RemapRef(j.R0, newCellForOld)).Append(',').Append(RemapRef(j.R1, newCellForOld)).Append(',').Append(RemapRef(j.R2, newCellForOld)).Append(':').Append(j.Threshold).Append(')');

        // Ports
        sb.Append("|O");
        foreach (var r in m.Port)
        {
            if (r.Kind == VesselRefKind.Cell)
                sb.Append('c').Append(newCellForOld[r.Index]).Append(',');
            else
                sb.Append(r).Append(',');
        }

        // Sockets
        sb.Append("|K");
        foreach (var s in m.Sockets)
        {
            if (s.Formal) sb.Append("(?)");
            else if (nounRef.Contains(s.Peer)) sb.Append("(INT:").Append(s.Peer - nounRef.FirstMachine).Append('.').Append(s.Lane).Append(')');
            else sb.Append("(EXT:W)");
        }

        // V5 Holds (canonical alpha-renamed carrier IDs), SocketGates, Recipes, InRegion marks
        if (m.Holds.Count > 0)
        {
            sb.Append("|HD");
            foreach (var (hc, cid) in m.Holds.OrderBy(kv => newCellForOld[kv.Key]))
            {
                var mappedCid = idMap.TryGetValue(cid, out var cRank) ? cRank : -cid;
                sb.Append('(').Append(newCellForOld[hc]).Append('^').Append(mappedCid).Append(')');
            }
        }
        if (m.SocketGates.Count > 0)
        {
            sb.Append("|KG");
            foreach (var (sj, vgates) in m.SocketGates.OrderBy(kv => kv.Key))
            {
                sb.Append('(').Append(sj).Append(':');
                foreach (var g in vgates)
                    sb.Append(RemapRef(g.Ref, newCellForOld)).Append(g.Certain ? '=' : '~').Append(g.Mask).Append(';');
                sb.Append(')');
            }
        }
        if (m.Recipes.Count > 0)
        {
            sb.Append("|R");
            foreach (var r in m.Recipes)
            {
                sb.Append('(').Append(r.Spare ? (r.Active ? 'R' : 'S') : (r.Active ? 'A' : 'C')).Append(r.Width).Append(':');
                foreach (var t in r.Inputs) sb.Append(newCellForOld[t.Cell]).Append('#').Append(newKindForOld[t.Kind]).Append(':').Append(t.Count).Append('+');
                sb.Append("->");
                foreach (var t in r.Outputs) sb.Append(newCellForOld[t.Cell]).Append('#').Append(newKindForOld[t.Kind]).Append(':').Append(t.Count).Append('+');
                foreach (var g in r.Gates)
                    sb.Append('?').Append(RemapRef(g.Ref, newCellForOld)).Append(g.Certain ? '=' : '~').Append(g.Mask);
                if (r.Recruit is not null)
                    foreach (var g in r.Recruit)
                        sb.Append('^').Append(RemapRef(g.Ref, newCellForOld)).Append(g.Certain ? '=' : '~').Append(g.Mask);
                sb.Append(')');
            }
        }
        if (m.Marks.Any(mk => mk.Kind == VesselMarkKind.InRegion))
        {
            sb.Append("|IR");
            for (var mi = 0; mi < m.Marks.Count; mi++)
            {
                var mk = m.Marks[mi];
                if (mk.Kind == VesselMarkKind.InRegion && mk.PathCell is int sc && mk.RegionCell is int rc)
                    sb.Append('(').Append(mi).Append(':').Append(newCellForOld[sc]).Append('>').Append(newCellForOld[rc]).Append(')');
            }
        }

        // Joint goal-parcel handle transport (only in State when caller provided handles)
        var mappedGoals = new int[goalParcelIds.Count];
        if (includeState && goalParcelIds.Count > 0)
        {
            var unseenPosMap = new Dictionary<int, int>();
            var nextUnseen = -1;
            sb.Append("|H");
            for (var gi = 0; gi < goalParcelIds.Count; gi++)
            {
                var raw = goalParcelIds[gi];
                if (gi > 0) sb.Append(',');
                if (raw == 0)
                {
                    mappedGoals[gi] = 0;
                    sb.Append('0');
                }
                else if (raw < 0)
                {
                    mappedGoals[gi] = int.MinValue;
                    sb.Append("INV");
                }
                else if (idMap.TryGetValue(raw, out var found))
                {
                    mappedGoals[gi] = found;
                    sb.Append(found);
                }
                else
                {
                    if (!unseenPosMap.TryGetValue(raw, out var uRank))
                    {
                        uRank = nextUnseen--;
                        unseenPosMap[raw] = uRank;
                    }
                    mappedGoals[gi] = uRank;
                    sb.Append(uRank);
                }
            }
        }

        return (sb.ToString(), idMap, mappedGoals);
    }

    private static List<int[]> BuildKindSymmetries(int kCount, bool identityOnly)
    {
        var list = new List<int[]>();
        if (identityOnly || kCount <= 1)
        {
            list.Add(Enumerable.Range(0, kCount).ToArray());
            return list;
        }
        var arr = Enumerable.Range(0, kCount).ToArray();
        PermuteList(arr, 0, list);
        return list;
    }

    private static List<int[]> EnumerateGroupPermutations(List<List<int>> groups, int cCount)
    {
        var result = new List<int[]>();
        var current = new int[cCount];

        void Recurse(int gi, int slotOffset)
        {
            if (gi == groups.Count)
            {
                result.Add((int[])current.Clone());
                return;
            }
            var grp = groups[gi];
            var perms = new List<int[]>();
            PermuteList(grp.ToArray(), 0, perms);
            foreach (var p in perms)
            {
                for (var i = 0; i < p.Length; i++)
                    current[p[i]] = slotOffset + i;
                Recurse(gi + 1, slotOffset + grp.Count);
            }
        }

        Recurse(0, 0);
        return result;
    }

    private static void PermuteList(int[] arr, int start, List<int[]> output)
    {
        if (start == arr.Length - 1)
        {
            output.Add((int[])arr.Clone());
            return;
        }
        for (var i = start; i < arr.Length; i++)
        {
            (arr[start], arr[i]) = (arr[i], arr[start]);
            PermuteList(arr, start + 1, output);
            (arr[start], arr[i]) = (arr[i], arr[start]);
        }
    }
}
