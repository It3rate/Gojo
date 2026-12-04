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

    public static VesselBodyKey Compute(
        VesselMachine machine,
        int maxPermutations = DefaultPermutationCap) =>
        Compute([machine], VesselNounRef.Single(0), maxPermutations);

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

        for (var offset = 0; offset < nounRef.MachineCount; offset++)
        {
            var m = sceneMachines[nounRef.FirstMachine + offset];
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

        var copy = new VesselMachine(machine.Orient);
        for (var newIdx = 0; newIdx < n; newIdx++)
        {
            var oldIdx = newToOld[newIdx];
            copy.Cap.Add(machine.Cap[oldIdx]);
            copy.InitialN.Add(machine.InitialN[oldIdx]);
            if (machine.Proxy.TryGetValue(oldIdx, out var ep))
                copy.Proxy[newIdx] = ep;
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
            copy.Marks.Add(mc);
        }
        foreach (var g in machine.Goals)
            copy.Goals.Add(g with { Ref = RemapRef(g.Ref, oldToNew) });
        foreach (var j in machine.Joins)
            copy.Joins.Add(new VesselJoin(RemapRef(j.R0, oldToNew), RemapRef(j.R1, oldToNew), RemapRef(j.R2, oldToNew), j.Threshold));
        foreach (var pr in machine.Port)
            copy.Port.Add(RemapRef(pr, oldToNew));
        copy.Sockets.AddRange(machine.Sockets);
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
}
