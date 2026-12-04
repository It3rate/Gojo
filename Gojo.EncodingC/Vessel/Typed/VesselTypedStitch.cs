using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Seam classification assigned to each validated binding in a typed stitch.</summary>
public enum VesselTypedSeamKind
{
    Signal,
    Bijection,
    CollapseToBulk
}

/// <summary>One seam binding between typed machines.
/// For material proxies, <paramref name="KindMap"/> maps each local kind <c>0..Machine.KindCount-1</c>
/// of <paramref name="Machine"/> to an owner-local kind of <paramref name="Peer"/>.
/// Null defaults to identity when both machines have equal <c>KindCount</c>.</summary>
public sealed record VesselTypedBinding(
    int Machine,
    VesselSlotKind Kind,
    int Slot,
    int Peer,
    int PeerLane,
    IReadOnlyList<int>? KindMap = null,
    bool AllowOpposed = true)
{
    public VesselBinding ToCore() => new(Machine, Kind, Slot, Peer, PeerLane, AllowOpposed);
}

/// <summary>Atomic typed stitch result. Parts are never mutated; on any refusal <see cref="Ok"/> is false.</summary>
public sealed record VesselTypedStitchResult(
    bool Ok,
    IReadOnlyList<VesselTypedMachine> Machines,
    IReadOnlyList<VesselTypedSeamKind> SeamKinds,
    IReadOnlyList<VesselTypedRefusal> Refusals);

/// <summary>Atomic multi-port typed stitcher enforcing:
/// (1) all Core <see cref="VesselStitch"/> topology/taker/orientation laws,
/// (2) explicit seam kind maps (<see cref="VesselTypedSeamKind.Bijection"/> or directed <see cref="VesselTypedSeamKind.CollapseToBulk"/>),
/// (3) refusal of all <c>K=1 -&gt; K&gt;1</c> / one-to-many material seams (Vote 3bB),
/// (4) bijection-only union-find cycle consistency (never unioning collapse edges),
/// (5) all-direction validation of composed pipes (no reverse pull out of collapsed bulk, no multi-kind exterior supply).</summary>
public static class VesselTypedStitch
{
    public static VesselTypedStitchResult Stitch(
        IReadOnlyList<VesselTypedMachine> parts,
        IReadOnlyList<VesselTypedBinding> bindings)
    {
        var refusals = new List<VesselTypedRefusal>();

        // 0. Validate every part locally first.
        for (var mi = 0; mi < parts.Count; mi++)
            refusals.AddRange(parts[mi].Validate(mi));

        // 1. Validate Core structural/taker/orientation laws via Core VesselStitch on cloned templates.
        var coreParts = parts.Select(p => p.ToVessel3Base()).ToList();
        var coreBindings = bindings.Select(b => b.ToCore()).ToList();
        var coreRes = VesselStitch.Stitch(coreParts, coreBindings);
        if (!coreRes.Ok)
        {
            foreach (var cr in coreRes.Refusals)
            {
                var b = cr.Binding >= 0 && cr.Binding < bindings.Count ? bindings[cr.Binding] : null;
                var kind = IsContestedBinding(coreParts, coreBindings, cr.Binding)
                    ? VesselTypedRefusalKind.ContestedTaker
                    : VesselTypedRefusalKind.Structural;
                refusals.Add(new VesselTypedRefusal(b?.Machine, cr.Binding, kind));
            }
            return new VesselTypedStitchResult(false, [], [], refusals);
        }

        if (refusals.Count > 0)
            return new VesselTypedStitchResult(false, [], [], refusals);

        // 2. Classify & validate every binding's KindMap.
        var seamKinds = new VesselTypedSeamKind[bindings.Count];
        var resolvedMaps = new int[]?[bindings.Count];
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var b = bindings[bi];
            if (b.Kind == VesselSlotKind.Socket)
            {
                seamKinds[bi] = VesselTypedSeamKind.Signal;
                continue;
            }

            var kProxy = parts[b.Machine].KindCount;
            var kOwner = parts[b.Peer].KindCount;
            if (!TryClassifyKindMap(kProxy, kOwner, b.KindMap, out var seamKind, out var map, out var refKind))
            {
                refusals.Add(new VesselTypedRefusal(b.Machine, bi, refKind, kProxy, kOwner));
                continue;
            }
            seamKinds[bi] = seamKind;
            resolvedMaps[bi] = map;
        }

        if (refusals.Count > 0)
            return new VesselTypedStitchResult(false, [], [], refusals);

        // 3. Build cloned candidate composite and apply bindings + kind maps.
        var composed = parts.Select(p => p.Clone()).ToList();
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var b = bindings[bi];
            var ep = new VesselEndpoint(b.Peer, b.PeerLane);
            if (b.Kind == VesselSlotKind.Socket)
            {
                composed[b.Machine].Template.Sockets[b.Slot] = ep;
            }
            else
            {
                composed[b.Machine].Template.Proxy[b.Slot] = ep;
                composed[b.Machine].ProxyKindMaps[b.Slot] = resolvedMaps[bi]!;
            }
        }

        // 4. Validate bijection-only union-find cycle consistency across ALL bound material proxies.
        var cycleRefusals = CheckBijectionCycles(composed);
        if (cycleRefusals.Count > 0)
            return new VesselTypedStitchResult(false, [], [], cycleRefusals);

        // 5. All-direction compile check on all pipes (catches reverse pull from collapsed K=1 proxy & multi-kind * supply).
        var compileRefusals = ValidateAllPipeDirections(composed);
        if (compileRefusals.Count > 0)
            return new VesselTypedStitchResult(false, [], [], compileRefusals);

        return new VesselTypedStitchResult(true, composed, seamKinds, []);
    }

    internal static bool TryClassifyKindMap(
        int kProxy,
        int kOwner,
        IReadOnlyList<int>? map,
        out VesselTypedSeamKind seamKind,
        out int[] resolvedMap,
        out VesselTypedRefusalKind refusal)
    {
        seamKind = VesselTypedSeamKind.Bijection;
        resolvedMap = [];
        refusal = VesselTypedRefusalKind.None;

        // Rule B (Vote 3bB): refuse ALL K=1 -> K>1 material seams in M3a.
        if (kProxy == 1 && kOwner > 1)
        {
            refusal = VesselTypedRefusalKind.OneToManyRefused;
            return false;
        }

        if (map is null)
        {
            if (kProxy == kOwner)
            {
                resolvedMap = Enumerable.Range(0, kProxy).ToArray();
                seamKind = VesselTypedSeamKind.Bijection;
                return true;
            }
            // Audit Claude M6: explicit all-zero map is required for CollapseToBulk (never silently drop kinds on null!)
            refusal = VesselTypedRefusalKind.InvalidKindMap;
            return false;
        }

        if (map.Count != kProxy)
        {
            refusal = VesselTypedRefusalKind.InvalidKindMap;
            return false;
        }

        for (var i = 0; i < kProxy; i++)
        {
            if (map[i] < 0 || map[i] >= kOwner)
            {
                refusal = VesselTypedRefusalKind.InvalidKindMap;
                return false;
            }
        }

        if (kProxy == kOwner)
        {
            var seen = new bool[kOwner];
            for (var i = 0; i < kProxy; i++)
            {
                if (seen[map[i]])
                {
                    refusal = VesselTypedRefusalKind.InvalidKindMap;
                    return false;
                }
                seen[map[i]] = true;
            }
            resolvedMap = map.ToArray();
            seamKind = VesselTypedSeamKind.Bijection;
            return true;
        }

        if (kProxy > 1 && kOwner == 1)
        {
            // All entries are already validated in [0, 1) => all 0
            resolvedMap = map.ToArray();
            seamKind = VesselTypedSeamKind.CollapseToBulk;
            return true;
        }

        // e.g., K=3 -> K=2 or K=2 -> K=3 (neither bijection nor CollapseToBulk into K=1)
        refusal = kProxy < kOwner ? VesselTypedRefusalKind.OneToManyRefused : VesselTypedRefusalKind.InvalidKindMap;
        return false;
    }

    internal static List<VesselTypedRefusal> CheckBijectionCycles(IReadOnlyList<VesselTypedMachine> machines)
    {
        var offsets = new int[machines.Count];
        var total = 0;
        for (var mi = 0; mi < machines.Count; mi++)
        {
            offsets[mi] = total;
            total += machines[mi].KindCount;
        }

        var parent = Enumerable.Range(0, total).ToArray();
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

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            foreach (var (ci, ep) in m.Template.Proxy)
            {
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count)
                    continue;
                var peer = machines[ep.Peer];
                // ONLY union bijective seams (equal KindCount and valid permutation map).
                // NEVER union CollapseToBulk (K_proxy > 1 -> K_owner == 1)!
                if (m.KindCount != peer.KindCount)
                    continue;
                var rawMap = m.ProxyKindMaps.TryGetValue(ci, out var explicitMap) ? explicitMap : null;
                if (!TryClassifyKindMap(m.KindCount, peer.KindCount, rawMap, out var seamKind, out var map, out _)
                    || seamKind != VesselTypedSeamKind.Bijection)
                    continue;
                for (var k = 0; k < m.KindCount; k++)
                {
                    var pk = map[k];
                    if (pk >= 0 && pk < peer.KindCount)
                        Union(offsets[mi] + k, offsets[ep.Peer] + pk);
                }
            }
        }

        var refusals = new List<VesselTypedRefusal>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var kCount = machines[mi].KindCount;
            for (var k1 = 0; k1 < kCount; k1++)
            {
                for (var k2 = k1 + 1; k2 < kCount; k2++)
                {
                    if (Find(offsets[mi] + k1) == Find(offsets[mi] + k2))
                        refusals.Add(new VesselTypedRefusal(mi, null, VesselTypedRefusalKind.KindCycleConflict, k1, k2));
                }
            }
        }
        return refusals;
    }

    internal static List<VesselTypedRefusal> ValidateAllPipeDirections(IReadOnlyList<VesselTypedMachine> machines)
    {
        var refusals = new List<VesselTypedRefusal>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            for (var pk = 0; pk < m.Template.Pipes.Count; pk++)
            {
                var p = m.Template.Pipes[pk];
                // Determine reachable directions:
                // - If p.Use == null: fixed direction (+1 when !p.Neg, -1 when p.Neg).
                // - If p.Use != null: reversible (both +1 and -1 are reachable!).
                var checkForward = p.Use is not null || !p.Neg;
                var checkReverse = p.Use is not null || p.Neg;

                if (checkForward)
                {
                    var dir = VesselTypedWorld.CompilePipeDirection(machines, mi, pk, p.A, p.B);
                    if (!dir.Valid && dir.Refusal != VesselTypedRefusalKind.None)
                        refusals.Add(new VesselTypedRefusal(mi, pk, dir.Refusal, p.A, p.B));
                }
                if (checkReverse)
                {
                    var dir = VesselTypedWorld.CompilePipeDirection(machines, mi, pk, p.B, p.A);
                    if (!dir.Valid && dir.Refusal != VesselTypedRefusalKind.None)
                        refusals.Add(new VesselTypedRefusal(mi, pk, dir.Refusal, p.B, p.A));
                }
            }
        }
        return refusals;
    }

    private static bool IsContestedBinding(
        IReadOnlyList<VesselMachine> parts,
        IReadOnlyList<VesselBinding> bindings,
        int bindingIndex)
    {
        if (bindingIndex < 0 || bindingIndex >= bindings.Count)
            return false;
        var b = bindings[bindingIndex];
        if (b.Kind != VesselSlotKind.Proxy || b.Peer < 0 || b.Peer >= parts.Count)
            return false;
        var peer = parts[b.Peer];
        if (b.PeerLane < 0 || b.PeerLane >= peer.Port.Count)
            return false;
        var pub = peer.Port[b.PeerLane];
        if (pub.Kind != VesselRefKind.Cell)
            return false;
        var targetOwnerCell = pub.Index;

        // Check if another machine also takes (b.Peer, targetOwnerCell) via earlier/other bindings OR pre-existing proxies on parts
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            if (bi == bindingIndex) continue;
            var ob = bindings[bi];
            if (ob.Kind == VesselSlotKind.Proxy && ob.Machine != b.Machine && ob.Peer == b.Peer
                && ob.PeerLane >= 0 && ob.PeerLane < peer.Port.Count
                && peer.Port[ob.PeerLane].Kind == VesselRefKind.Cell
                && peer.Port[ob.PeerLane].Index == targetOwnerCell)
            {
                return true;
            }
        }
        for (var mi = 0; mi < parts.Count; mi++)
        {
            if (mi == b.Machine) continue;
            var om = parts[mi];
            foreach (var (oc, oep) in om.Proxy)
            {
                if (oep.Formal || oep.Peer != b.Peer || oep.Lane < 0 || oep.Lane >= peer.Port.Count)
                    continue;
                var olane = peer.Port[oep.Lane];
                if (olane.Kind == VesselRefKind.Cell && olane.Index == targetOwnerCell
                    && om.Pipes.Any(p => p.A == oc || p.B == oc))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
