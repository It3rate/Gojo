using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Per-component classification emitted by the Rule A exact slurry-collapse analyzer.</summary>
public sealed record VesselTypedComponentCollapse(
    int ComponentId,
    IReadOnlyList<int> Machines,
    bool IsSelective,
    bool CanCollapseToK1);

/// <summary>Rule A static analyzer: partitions a typed world into connected components across both
/// material proxy seams and signal socket seams. A component with zero kind-selective pipes,
/// zero typed landmarks, zero K&gt;=2 exterior supplies, and zero kind-specific goal clauses
/// collapses exactly to K=1 (<see cref="VesselTypedMachine.ToVessel3Base"/>) with identical totals,
/// flows, backpressures, deficits, words, and pressure traces on every tick.</summary>
public static class VesselTypedCollapse
{
    public static IReadOnlyList<VesselTypedComponentCollapse> Analyze(
        IReadOnlyList<VesselTypedMachine> machines,
        IReadOnlyList<VesselTypedClause>? clauses = null)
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
            var m = machines[mi].Template;
            foreach (var (_, ep) in m.Proxy)
            {
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n)
                    Union(mi, ep.Peer);
            }
            foreach (var ep in m.Sockets)
            {
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n)
                    Union(mi, ep.Peer);
            }
        }

        // Collect machines referenced by kind-specific clauses
        var clauseSelectiveMachines = new HashSet<int>();
        if (clauses is not null)
        {
            foreach (var cl in clauses)
            {
                if (cl is VesselTypedCountClause cc && cc.Lane.Kind is not null)
                    clauseSelectiveMachines.Add(cc.Lane.Machine);
                else if (cl is VesselTypedFlowTerm ft && ft.Kind is not null)
                    clauseSelectiveMachines.Add(ft.Machine);
            }
        }

        var groups = new Dictionary<int, List<int>>();
        for (var mi = 0; mi < n; mi++)
        {
            var r = Find(mi);
            if (!groups.TryGetValue(r, out var list))
                groups[r] = list = [];
            list.Add(mi);
        }

        var cycleMachines = new HashSet<int>();
        foreach (var cr in VesselTypedStitch.CheckBijectionCycles(machines))
            if (cr.Machine is int cmi) cycleMachines.Add(cmi);
        var compileBadMachines = new HashSet<int>();
        foreach (var pr in VesselTypedStitch.ValidateAllPipeDirections(machines))
            if (pr.Machine is int pmi) compileBadMachines.Add(pmi);

        var result = new List<VesselTypedComponentCollapse>(groups.Count);
        var compId = 0;
        foreach (var (_, members) in groups.OrderBy(kv => kv.Value[0]))
        {
            var selective = false;
            var hasIllegalTyped = false;
            foreach (var mi in members)
            {
                var tm = machines[mi];
                if (tm.Validate(mi).Count > 0 || cycleMachines.Contains(mi) || compileBadMachines.Contains(mi))
                {
                    hasIllegalTyped = true;
                    break;
                }
                // Mixed-K material seams cannot be collapsed uniformly without changing seam legality
                foreach (var (_, ep) in tm.Template.Proxy)
                {
                    if (!ep.Formal && ep.Peer >= 0 && ep.Peer < machines.Count
                        && machines[ep.Peer].KindCount != tm.KindCount)
                    {
                        hasIllegalTyped = true;
                        break;
                    }
                }
                if (hasIllegalTyped) break;

                if (clauseSelectiveMachines.Contains(mi))
                {
                    selective = true;
                    break;
                }
                if (tm.TypedMarks.Count > 0)
                {
                    selective = true;
                    break;
                }
                if (tm.KindCount >= 2)
                {
                    var allMask = tm.AllKindsMask;
                    for (var pk = 0; pk < tm.Template.Pipes.Count; pk++)
                    {
                        var mask = pk < tm.PipeMask.Count ? tm.PipeMask[pk] : allMask;
                        if (mask != allMask)
                        {
                            selective = true;
                            break;
                        }
                        var p = tm.Template.Pipes[pk];
                        if (p.Cost != 1)
                        {
                            hasIllegalTyped = true;
                            break;
                        }
                        // Check ALL reachable source directions (including fixed Neg pipes where p.B is source!)
                        var fwdSource = (p.Use is not null || !p.Neg) && IsExteriorEndpoint(machines, mi, p.A);
                        var revSource = (p.Use is not null || p.Neg) && IsExteriorEndpoint(machines, mi, p.B);
                        if (fwdSource || revSource)
                        {
                            selective = true;
                            break;
                        }
                    }
                    if (selective || hasIllegalTyped) break;
                }
            }

            result.Add(new VesselTypedComponentCollapse(
                compId++, members, selective, CanCollapseToK1: !selective && !hasIllegalTyped));
        }

        return result;
    }

    public static bool CanCollapseWholeWorld(
        IReadOnlyList<VesselTypedMachine> machines,
        IReadOnlyList<VesselTypedClause>? clauses = null) =>
        Analyze(machines, clauses).All(c => c.CanCollapseToK1);

    private static bool IsExteriorEndpoint(IReadOnlyList<VesselTypedMachine> machines, int mi, int cell)
    {
        var m = machines[mi].Template;
        if (cell < 0 || cell >= m.Cap.Count) return false;
        if (!m.Proxy.TryGetValue(cell, out var ep))
            return m.Cap[cell] is null;
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count) return false;
        var peer = machines[ep.Peer].Template;
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count) return false;
        var pub = peer.Port[ep.Lane];
        return pub.Kind == VesselRefKind.Cell && pub.Index < peer.Cap.Count && peer.Cap[pub.Index] is null;
    }
}
