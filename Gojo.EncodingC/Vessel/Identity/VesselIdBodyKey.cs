using System.Text;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Exact relabel- and alpha-renaming-invariant W-identity body key:
/// separates topology/disciplines/masks/wiring (<see cref="Structure"/>) from initial stock and
/// alpha-normalized positive parcel sequences (<see cref="State"/>), with honest <see cref="Unique"/>
/// fallback when symmetry search exceeds <see cref="DefaultSymmetryCap"/>.</summary>
public readonly record struct VesselIdBodyKey(string Structure, string State, bool Unique)
{
    public const int DefaultSymmetryCap = 720;

    /// <summary>Result of joint body + external parcel-handle canonicalization.</summary>
    public sealed record CanonicalBindingResult(
        VesselIdBodyKey Key,
        IReadOnlyDictionary<int, int> ParcelIdMap,
        IReadOnlyList<int> CanonicalGoalParcelIds);

    /// <summary>Computes a canonical W-identity body key for one machine.
    /// Disciplines (<c>B</c>/<c>F</c>/<c>L</c>) enter <c>CellColor</c> and <see cref="Structure"/>;
    /// positive parcel IDs are alpha-renamed sequentially (<c>1, 2, ...</c>) in <c>O(N)</c> by first
    /// occurrence in canonical <c>(nc, slot)</c> order while anonymous <c>0</c> remains fixed at <c>0</c>.
    /// Kind symmetry is restricted to identity whenever any <c>Bag</c> cell has a multi-kind pipe
    /// (<c>PopCount(PipeMask) &gt;= 2</c>) because <c>_krot</c> starts at <c>0</c>.</summary>
    public static VesselIdBodyKey Compute(VesselIdMachine machine, int maxSymmetries = DefaultSymmetryCap) =>
        ComputeWithBindings(machine, [], maxSymmetries).Key;

    /// <summary>Computes a canonical W-identity body key jointly with caller-provided goal/binding parcel IDs,
    /// transporting each positive handle through the exact winning alpha-renaming map.</summary>
    public static CanonicalBindingResult ComputeWithBindings(
        VesselIdMachine machine,
        IReadOnlyList<int> goalParcelIds,
        int maxSymmetries = DefaultSymmetryCap)
    {
        var tm = machine.Typed;
        var m = tm.Template;
        var kCount = tm.KindCount;
        var cCount = m.Cap.Count;

        // 1. Determine legal kind symmetries: identity-only if any Bag cell has a multi-kind outgoing/reversible pipe
        var bagHasMultiKindPipe = false;
        for (var pk = 0; pk < m.Pipes.Count && pk < tm.PipeMask.Count; pk++)
        {
            if (VesselTypedMachine.PopCount(tm.PipeMask[pk]) < 2) continue;
            var p = m.Pipes[pk];
            var aCanSend = !p.Neg || p.Use is not null;
            var bCanSend = p.Neg || p.Use is not null;
            var aIsBag = p.A >= 0 && p.A < machine.CellDisciplines.Count && machine.CellDisciplines[p.A] == VesselCellDiscipline.Bag;
            var bIsBag = p.B >= 0 && p.B < machine.CellDisciplines.Count && machine.CellDisciplines[p.B] == VesselCellDiscipline.Bag;
            if ((aCanSend && aIsBag) || (bCanSend && bIsBag))
            {
                bagHasMultiKindPipe = true;
                break;
            }
        }
        var kindSyms = BuildKindSymmetries(kCount, identityOnly: kCount >= 2 && bagHasMultiKindPipe);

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
            var color = CellColor(machine, ci, portIndexOfCell);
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
            var tag = $"U:{Guid.NewGuid():N}:";
            var idCells = Enumerable.Range(0, cCount).ToArray();
            var idKinds = Enumerable.Range(0, kCount).ToArray();
            var (rawStruct, _, _) = SerializeCanonical(machine, idCells, idKinds, includeState: false, goalParcelIds);
            var (rawState, rawMap, rawGoals) = SerializeCanonical(machine, idCells, idKinds, includeState: true, goalParcelIds);
            return new CanonicalBindingResult(
                new VesselIdBodyKey(tag + rawStruct, tag + rawState, Unique: true),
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
                var (sKey, _, _) = SerializeCanonical(machine, cPerm, kPerm, includeState: false, goalParcelIds);
                var (fKey, idMap, mappedGoals) = SerializeCanonical(machine, cPerm, kPerm, includeState: true, goalParcelIds);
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
            new VesselIdBodyKey(bestStruct ?? "", bestFull ?? "", Unique: false),
            bestMap ?? new Dictionary<int, int>(),
            bestGoals ?? []);
    }

    private static string CellColor(VesselIdMachine im, int ci, Dictionary<int, int> portIndex)
    {
        var m = im.Typed.Template;
        var isProxy = m.Proxy.ContainsKey(ci) ? 1 : 0;
        var cap = m.Cap[ci]?.ToString() ?? "*";
        var disc = im.CellDisciplines[ci] switch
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
        return $"p{pIdx}|x{isProxy}|d{disc}|c{cap}|o{outDeg}|i{inDeg}";
    }

    private static (string Serialized, Dictionary<int, int> IdMap, int[] MappedGoals) SerializeCanonical(
        VesselIdMachine im,
        int[] newCellForOld,
        int[] newKindForOld,
        bool includeState,
        IReadOnlyList<int> goalParcelIds)
    {
        var tm = im.Typed;
        var m = tm.Template;
        var cCount = m.Cap.Count;
        var kCount = tm.KindCount;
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
            var disc = im.CellDisciplines[oc];
            var dChar = disc switch
            {
                VesselCellDiscipline.Fifo => 'F',
                VesselCellDiscipline.Lifo => 'L',
                _ => 'B'
            };

            sb.Append('(');
            if (m.Proxy.TryGetValue(oc, out var ep))
            {
                sb.Append(ep.Formal ? "?" : $"P{ep.Peer}.{ep.Lane}");
                if (!ep.Formal)
                {
                    // Audit Agy H3: default implicit bound proxy map to identity [0..kCount-1] so kPerm never aliases!
                    var pmap = tm.ProxyKindMaps.TryGetValue(oc, out var explicitMap) && explicitMap.Length >= kCount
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
                        var remappedVec = new int[kCount];
                        for (var ok = 0; ok < kCount; ok++)
                            remappedVec[newKindForOld[ok]] = tm.InitialVec[oc][ok];
                        sb.Append(':').Append(string.Join(",", remappedVec));
                    }
                    else
                    {
                        sb.Append(":[");
                        var list = im.InitialParcels[oc];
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

        // Landmarks (preserving index order + Edge + TypedMarks)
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

        // Joint goal-parcel handle transport (only in State when caller provided handles)
        // Audit Agy H3 / Codex M1 / Claude L5: assign distinct sequential negative ranks (-1, -2, ...) to unseen
        // positive handles so [99, 99] != [99, 100], and keep negative invalid handles distinct from anonymous 0!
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
