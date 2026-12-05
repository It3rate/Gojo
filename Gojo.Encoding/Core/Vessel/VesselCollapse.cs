namespace Gojo.Encoding.Core.Vessel;

/// <summary>Static Rule A component collapse classification for a connected component of machines.</summary>
public sealed record VesselCollapseComponent(
    IReadOnlyList<int> Machines,
    bool CanCollapseToTyped,
    bool CanCollapseToK1);

/// <summary>Static Rule A component analyzer over Core V4 machines.
/// Classifies each connected component (linked by bound proxies or sockets):
/// <list type="bullet">
/// <item><c>CanCollapseToTyped</c>: true when the component has zero ordered (<c>Fifo</c>/<c>Lifo</c>) cells
/// and no identity-specific observation clauses (so it behaves identically as unordered Bag).</item>
/// <item><c>CanCollapseToK1</c>: true when <c>CanCollapseToTyped</c>, no mixed-K/coarsening seam exists,
/// every pipe admits all local kinds, no exterior source is multi-kind, and no kind-specific landmark/clause exists.</item>
/// </list></summary>
public static class VesselCollapse
{
    public static bool CanCollapseWholeWorldToK1(
        IReadOnlyList<VesselMachine> machines,
        IReadOnlySet<int>? machinesWithIdentityClauses = null,
        IReadOnlySet<int>? machinesWithKindClauses = null) =>
        Analyze(machines, machinesWithIdentityClauses, machinesWithKindClauses).All(c => c.CanCollapseToK1);

    public static bool CanCollapseWholeWorldToTyped(
        IReadOnlyList<VesselMachine> machines,
        IReadOnlySet<int>? machinesWithIdentityClauses = null) =>
        Analyze(machines, machinesWithIdentityClauses).All(c => c.CanCollapseToTyped);

    public static IReadOnlyList<VesselCollapseComponent> Analyze(
        IReadOnlyList<VesselMachine> machines,
        IReadOnlySet<int>? machinesWithIdentityClauses = null,
        IReadOnlySet<int>? machinesWithKindClauses = null)
    {
        var n = machines.Count;
        if (n == 0) return [];

        var adj = Enumerable.Range(0, n).Select(_ => new HashSet<int>()).ToArray();
        for (var mi = 0; mi < n; mi++)
        {
            var m = machines[mi];
            foreach (var (_, ep) in m.Proxy)
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n && ep.Peer != mi)
                { adj[mi].Add(ep.Peer); adj[ep.Peer].Add(mi); }
            foreach (var ep in m.Sockets)
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < n && ep.Peer != mi)
                { adj[mi].Add(ep.Peer); adj[ep.Peer].Add(mi); }
        }

        var worldIssues = VesselMachine.ValidateWorld(machines);
        var cycleIssues = VesselStitch.CheckBijectionCycles(machines);
        var badMachines = new HashSet<int>();
        var worldHasGlobalIssue = false;
        foreach (var iss in worldIssues.Concat(cycleIssues))
        {
            if (iss.Machine is int bm && bm >= 0 && bm < n) badMachines.Add(bm);
            else worldHasGlobalIssue = true;
        }

        static bool IsExteriorEndpoint(IReadOnlyList<VesselMachine> all, int mi, int localCell)
        {
            var m = all[mi];
            if (localCell < 0 || localCell >= m.Cap.Count) return false;
            if (!m.Proxy.TryGetValue(localCell, out var ep))
                return m.Cap[localCell] is null;
            if (ep.Formal || ep.Peer < 0 || ep.Peer >= all.Count) return false;
            var peer = all[ep.Peer];
            if (ep.Lane < 0 || ep.Lane >= peer.Port.Count) return false;
            var pub = peer.Port[ep.Lane];
            if (pub.Kind != VesselRefKind.Cell || pub.Index < 0 || pub.Index >= peer.Cap.Count) return false;
            return peer.Cap[pub.Index] is null;
        }

        var visited = new bool[n];
        var result = new List<VesselCollapseComponent>();

        for (var start = 0; start < n; start++)
        {
            if (visited[start]) continue;
            var comp = new List<int>();
            var q = new Queue<int>();
            visited[start] = true;
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                comp.Add(cur);
                foreach (var nb in adj[cur])
                    if (!visited[nb]) { visited[nb] = true; q.Enqueue(nb); }
            }
            comp.Sort();

            var canTyped = !worldHasGlobalIssue;
            var canK1 = !worldHasGlobalIssue;
            var hasMultiKind = false;
            long compWidthSum = 0;

            foreach (var mi in comp)
            {
                if (badMachines.Contains(mi))
                {
                    canTyped = false;
                    canK1 = false;
                }
                var m = machines[mi];
                if (m.KindCount > 1) hasMultiKind = true;
                if (m.HasAnyOrderedCell || m.UsesV5)
                {
                    canTyped = false;
                    canK1 = false;
                }
                if (machinesWithIdentityClauses is not null && machinesWithIdentityClauses.Contains(mi))
                {
                    canTyped = false;
                    canK1 = false;
                }
                if (machinesWithKindClauses is not null && machinesWithKindClauses.Contains(mi))
                    canK1 = false;

                if (canK1 && m.KindCount > 1)
                {
                    // Multi-kind component collapses to K=1 ONLY if every pipe is unmasked, cost==1,
                    // within quantum cap, compiles cleanly, no kinded marks exist, no exterior cell
                    // (direct or via bound proxy) feeds a pipe, and all connected machines share the
                    // same K with valid identity/bijection maps.
                    var allMask = m.AllKindsMask;
                    for (var pk = 0; pk < m.Pipes.Count; pk++)
                    {
                        var p = m.Pipes[pk];
                        compWidthSum += p.Width;
                        if (p.Cost != 1 || p.Width > VesselLimits.MaxQuantumWorkPerTick)
                        {
                            canK1 = false;
                            break;
                        }
                        if (p.KindMask is int km && km != allMask) { canK1 = false; break; }
                        if (IsExteriorEndpoint(machines, mi, p.A) || IsExteriorEndpoint(machines, mi, p.B))
                        {
                            canK1 = false;
                            break;
                        }
                        if ((m.Proxy.TryGetValue(p.A, out var ea) && ea.Formal)
                            || (m.Proxy.TryGetValue(p.B, out var eb) && eb.Formal))
                            continue;
                        var checkFwd = p.Use is not null || !p.Neg;
                        var checkRev = p.Use is not null || p.Neg;
                        if ((checkFwd && !VesselWorld.CompilePipeDirection(machines, mi, pk, p.A, p.B).Valid)
                            || (checkRev && !VesselWorld.CompilePipeDirection(machines, mi, pk, p.B, p.A).Valid))
                        {
                            canK1 = false;
                            break;
                        }
                    }
                    if (canK1 && m.Marks.Any(mk => mk.AtomKind is not null || mk.ThresholdKind is not null))
                        canK1 = false;
                    if (canK1)
                    {
                        foreach (var (ci, ep) in m.Proxy)
                        {
                            if (ep.Formal || ep.Peer < 0 || ep.Peer >= n) continue;
                            if (machines[ep.Peer].KindCount != m.KindCount)
                            { canK1 = false; break; }
                            int[]? explicitMap = m.ProxyKindMaps.TryGetValue(ci, out var pm) ? pm : null;
                            if (!VesselStitch.TryClassifyKindMap(m.KindCount, machines[ep.Peer].KindCount, explicitMap, out var sk, out _)
                                || (sk != VesselSeamKind.Identity && sk != VesselSeamKind.Bijection))
                            { canK1 = false; break; }
                        }
                    }
                }
            }

            if (canK1 && hasMultiKind && compWidthSum > VesselLimits.MaxQuantumWorkPerTick)
                canK1 = false;

            result.Add(new VesselCollapseComponent(comp, canTyped, canK1));
        }

        return result;
    }
}
