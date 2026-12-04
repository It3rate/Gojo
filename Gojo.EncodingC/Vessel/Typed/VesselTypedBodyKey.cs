using System.Text;
using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Exact relabel-invariant typed body key: separates topology/masks/typed-marks/wiring
/// (<see cref="Structure"/>) from initial per-kind stock (<see cref="State"/>), with honest
/// <see cref="Unique"/> fallback when cell × kind symmetry search exceeds <see cref="DefaultSymmetryCap"/>.</summary>
public readonly record struct VesselTypedBodyKey(string Structure, string State, bool Unique)
{
    public const int DefaultSymmetryCap = 720;

    /// <summary>Computes a canonical typed body key for one typed machine.
    /// Enforces Claude's audit H1 law: because every cell's <c>_krot</c> starts at <c>0</c>,
    /// if <c>KindCount &gt;= 2</c> and any multi-kind pipe (<c>PopCount(PipeMask) &gt;= 2</c>) exists,
    /// ONLY the identity kind symmetry is admitted; when every pipe is single-kind (<c>PopCount == 1</c>),
    /// all <c>K!</c> kind permutations are exact behavioral symmetries.</summary>
    public static VesselTypedBodyKey Compute(VesselTypedMachine machine, int maxSymmetries = DefaultSymmetryCap)
    {
        var m = machine.Template;
        var kCount = machine.KindCount;
        var cCount = m.Cap.Count;

        // 1. Determine legal kind symmetries (identity-only when multi-kind pipes exist; full K! when all pipes are single-kind)
        var hasMultiKindPipe = false;
        for (var pk = 0; pk < m.Pipes.Count && pk < machine.PipeMask.Count; pk++)
        {
            if (VesselTypedMachine.PopCount(machine.PipeMask[pk]) >= 2)
            {
                hasMultiKindPipe = true;
                break;
            }
        }
        var kindSyms = BuildKindSymmetries(kCount, identityOnly: kCount >= 2 && hasMultiKindPipe);

        // 2. Partition cells by pinned port role & structural invariants
        var portIndexOfCell = new Dictionary<int, int>();
        for (var pi = 0; pi < m.Port.Count; pi++)
        {
            if (m.Port[pi].Kind == VesselRefKind.Cell && !portIndexOfCell.ContainsKey(m.Port[pi].Index))
                portIndexOfCell[m.Port[pi].Index] = pi;
        }

        var groups = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var ci = 0; ci < cCount; ci++)
        {
            var color = CellColor(machine, ci, portIndexOfCell);
            if (!groups.TryGetValue(color, out var list))
                groups[color] = list = [];
            list.Add(ci);
        }

        // Check symmetry budget BEFORE enumerating (including when every group has size 1!)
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
            var tag = $"U:{Guid.NewGuid():N}:";
            var idCells = Enumerable.Range(0, cCount).ToArray();
            var idKinds = Enumerable.Range(0, kCount).ToArray();
            var rawStruct = SerializeCanonical(machine, idCells, idKinds, includeState: false);
            var rawState = SerializeCanonical(machine, idCells, idKinds, includeState: true);
            return new VesselTypedBodyKey(tag + rawStruct, tag + rawState, Unique: true);
        }

        string? bestStruct = null;
        string? bestFull = null;

        var cellPerms = EnumerateGroupPermutations(orderedGroups, cCount);
        foreach (var cPerm in cellPerms)
        {
            foreach (var kPerm in kindSyms)
            {
                var sKey = SerializeCanonical(machine, cPerm, kPerm, includeState: false);
                var fKey = SerializeCanonical(machine, cPerm, kPerm, includeState: true);
                if (bestStruct is null
                    || string.CompareOrdinal(sKey, bestStruct) < 0
                    || (string.CompareOrdinal(sKey, bestStruct) == 0 && string.CompareOrdinal(fKey, bestFull) < 0))
                {
                    bestStruct = sKey;
                    bestFull = fKey;
                }
            }
        }

        return new VesselTypedBodyKey(bestStruct ?? "", bestFull ?? "", Unique: false);
    }

    private static string CellColor(VesselTypedMachine tm, int ci, Dictionary<int, int> portIndex)
    {
        var m = tm.Template;
        var isProxy = m.Proxy.ContainsKey(ci) ? 1 : 0;
        var cap = m.Cap[ci]?.ToString() ?? "*";
        var pIdx = portIndex.TryGetValue(ci, out var pi) ? pi : -1;
        var outDeg = 0;
        var inDeg = 0;
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            if (m.Pipes[pk].A == ci) outDeg++;
            if (m.Pipes[pk].B == ci) inDeg++;
        }
        return $"p{pIdx}|x{isProxy}|c{cap}|o{outDeg}|i{inDeg}";
    }

    private static string SerializeCanonical(VesselTypedMachine tm, int[] newCellForOld, int[] newKindForOld, bool includeState)
    {
        var m = tm.Template;
        var cCount = m.Cap.Count;
        var kCount = tm.KindCount;
        var oldCellForNew = new int[cCount];
        for (var oldC = 0; oldC < cCount; oldC++)
            oldCellForNew[newCellForOld[oldC]] = oldC;

        var sb = new StringBuilder();
        sb.Append("O").Append(m.Orient).Append("|K").Append(kCount).Append("|C");
        for (var nc = 0; nc < cCount; nc++)
        {
            var oc = oldCellForNew[nc];
            sb.Append('(');
            if (m.Proxy.TryGetValue(oc, out var ep))
            {
                sb.Append(ep.Formal ? "?" : $"P{ep.Peer}.{ep.Lane}");
                if (tm.ProxyKindMaps.TryGetValue(oc, out var pmap))
                {
                    // Re-order proxy map by remapped local kind coordinate
                    var remappedMap = new int[kCount];
                    for (var ok = 0; ok < kCount && ok < pmap.Length; ok++)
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
                sb.Append(m.Cap[oc]!.Value);
                if (includeState)
                {
                    var remappedVec = new int[kCount];
                    for (var ok = 0; ok < kCount; ok++)
                        remappedVec[newKindForOld[ok]] = tm.InitialVec[oc][ok];
                    sb.Append(':').Append(string.Join(",", remappedVec));
                }
            }
            sb.Append(')');
        }

        // Pins (canonicalized as sorted undirected pairs of remapped cell indices)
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

        // Preserve pipe order (since _orot/_irot depend on authored pipe index order!)
        sb.Append("|P");
        for (var pk = 0; pk < m.Pipes.Count; pk++)
        {
            var p = m.Pipes[pk];
            var remappedMask = 0;
            var rawMask = pk < tm.PipeMask.Count ? tm.PipeMask[pk] : tm.AllKindsMask;
            for (var ok = 0; ok < kCount; ok++)
            {
                if (((rawMask >> ok) & 1) != 0)
                    remappedMask |= 1 << newKindForOld[ok];
            }
            sb.Append('(').Append(newCellForOld[p.A]).Append('-').Append(newCellForOld[p.B])
              .Append('w').Append(p.Width).Append('c').Append(p.Cost)
              .Append('s').Append(p.Spare ? 1 : 0).Append('a').Append(p.Active ? 1 : 0)
              .Append('n').Append(p.Neg ? 1 : 0)
              .Append('u').Append(p.Use?.ToString() ?? "")
              .Append('g').Append(string.Join(",", p.Gates.Select(g => $"{g.Ref}:{(g.Certain ? 1 : 0)}:{g.Mask}")))
              .Append('r').Append(p.Recruit is null ? "" : string.Join(",", p.Recruit.Select(g => $"{g.Ref}:{(g.Certain ? 1 : 0)}:{g.Mask}")))
              .Append('#').Append(remappedMask).Append(')');
        }

        // Landmarks (preserving landmark index order + remapping cell/kind indices + Edge!)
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
            else
            {
                var hasSpec = tm.TypedMarks.TryGetValue(mkIdx, out var spec);
                if (hasSpec && spec.AtomCell is int ac && spec.AtomKind is int ak)
                    sb.Append('n').Append(newCellForOld[ac]).Append('#').Append(newKindForOld[ak]);
                else
                    sb.Append(RemapAtom(mk.Atom!, newCellForOld));

                sb.Append('=');
                if (hasSpec && spec.ThresholdCell is int tc && spec.ThresholdKind is int tk)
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
            sb.Append('(').Append(g.Ref).Append(':').Append(g.Want).Append(')');

        // Joins
        sb.Append("|A");
        foreach (var j in m.Joins)
            sb.Append('(').Append(j.R0).Append(',').Append(j.R1).Append(',').Append(j.R2).Append(':').Append(j.Threshold).Append(')');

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
            sb.Append('(').Append(s.Formal ? "?" : $"{s.Peer}.{s.Lane}").Append(')');

        return sb.ToString();
    }

    private static string RemapAtom(string atom, int[] newCellForOld)
    {
        if (atom.Length >= 2 && "nmpoq".Contains(atom[0]) && int.TryParse(atom[1..], out var ci) && ci < newCellForOld.Length)
            return $"{atom[0]}{newCellForOld[ci]}";
        return atom;
    }

    private static List<int[]> BuildKindSymmetries(int kCount, bool identityOnly)
    {
        var list = new List<int[]>();
        if (identityOnly)
        {
            list.Add(Enumerable.Range(0, kCount).ToArray());
            return list;
        }

        var arr = Enumerable.Range(0, kCount).ToArray();
        Permute(arr, 0, list);
        return list;
    }

    /// <summary>Audit Agy C2 fix: assigns sequential canonical slots <c>0..cCount-1</c> across color-ordered groups
    /// (NOT original indices!), guaranteeing true cell-relabeling invariance across swapped cells.</summary>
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
            Permute(grp.ToArray(), 0, perms);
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

    private static void Permute(int[] arr, int start, List<int[]> output)
    {
        if (start == arr.Length - 1)
        {
            output.Add((int[])arr.Clone());
            return;
        }
        for (var i = start; i < arr.Length; i++)
        {
            (arr[start], arr[i]) = (arr[i], arr[start]);
            Permute(arr, start + 1, output);
            (arr[start], arr[i]) = (arr[i], arr[start]);
        }
    }
}
