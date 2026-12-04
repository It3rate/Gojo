using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Per-component classification emitted by the Rule A ("Fungible Until a Machine Cares") identity collapse analyzer.</summary>
public sealed record VesselIdComponentCollapse(
    int ComponentId,
    IReadOnlyList<int> Machines,
    bool HasOrderedOrIdentity,
    bool CanCollapseToTyped);

/// <summary>Rule A static analyzer for W-identity: partitions a world into connected components across
/// material proxies and signal sockets. Any valid component with only <see cref="VesselCellDiscipline.Bag"/>
/// cells and zero identity-sensitive clauses collapses identically to M3a <see cref="VesselTypedWorld"/>.</summary>
public static class VesselIdCollapse
{
    public static IReadOnlyList<VesselIdComponentCollapse> Analyze(
        IReadOnlyList<VesselIdMachine> machines,
        IReadOnlyList<VesselIdClause>? clauses = null)
    {
        var n = machines.Count;
        var parent = Enumerable.Range(0, n).ToArray();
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

        for (var mi = 0; mi < n; mi++)
        {
            var m = machines[mi].Typed.Template;
            foreach (var (_, ep) in m.Proxy)
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n) Union(mi, ep.Peer);
            foreach (var ep in m.Sockets)
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n) Union(mi, ep.Peer);
        }

        var idClauseMachines = new HashSet<int>();
        if (clauses is not null)
        {
            foreach (var cl in clauses)
            {
                switch (cl)
                {
                    case VesselIdParcelAtClause pa:
                        idClauseMachines.Add(pa.Machine);
                        break;
                    case VesselIdParcelDeliveredClause pd:
                        idClauseMachines.Add(pd.Machine);
                        break;
                    case VesselIdOrderClause oc:
                        idClauseMachines.Add(oc.Machine);
                        break;
                }
            }
        }

        var worldBadMachines = new HashSet<int>();
        foreach (var r in VesselIdMachine.ValidateWorld(machines))
            if (r.Machine is int rmi) worldBadMachines.Add(rmi);

        var groups = new Dictionary<int, List<int>>();
        for (var mi = 0; mi < n; mi++)
        {
            var r = Find(mi);
            if (!groups.TryGetValue(r, out var list))
                groups[r] = list = [];
            list.Add(mi);
        }

        var result = new List<VesselIdComponentCollapse>(groups.Count);
        var compId = 0;
        foreach (var (_, members) in groups.OrderBy(kv => kv.Value[0]))
        {
            var hasOrderedOrId = false;
            var hasIllegal = false;
            foreach (var mi in members)
            {
                if (worldBadMachines.Contains(mi))
                {
                    hasIllegal = true;
                    break;
                }
                if (machines[mi].HasAnyOrderedCell || idClauseMachines.Contains(mi))
                {
                    hasOrderedOrId = true;
                    break;
                }
            }
            result.Add(new VesselIdComponentCollapse(
                compId++, members, hasOrderedOrId, CanCollapseToTyped: !hasOrderedOrId && !hasIllegal));
        }
        return result;
    }

    public static bool CanCollapseWholeWorldToTyped(
        IReadOnlyList<VesselIdMachine> machines,
        IReadOnlyList<VesselIdClause>? clauses = null) =>
        Analyze(machines, clauses).All(c => c.CanCollapseToTyped);
}
