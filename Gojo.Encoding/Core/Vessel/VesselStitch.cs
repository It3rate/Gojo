namespace Gojo.Encoding.Core.Vessel;

public enum VesselSlotKind
{
    /// <summary>A word socket <c>K j</c>; binds to a word lane (L/G/K) of a peer's port.</summary>
    Socket,

    /// <summary>A material proxy cell <c>C i</c>; binds to a cell lane of a peer's port.</summary>
    Proxy
}

/// <summary>Bind slot <paramref name="Slot"/> (socket index, or proxy cell index) of
/// machine <paramref name="Machine"/> to lane <paramref name="PeerLane"/> of machine
/// <paramref name="Peer"/>'s port. Set <paramref name="AllowOpposed"/> to false to
/// require matching orientations across this binding.</summary>
public sealed record VesselBinding(
    int Machine,
    VesselSlotKind Kind,
    int Slot,
    int Peer,
    int PeerLane,
    bool AllowOpposed = true,
    IReadOnlyList<int>? KindMap = null);

/// <summary>One bound seam as it was made: the slot, prior endpoint, the lane and
/// publication it reads, the owner's cell and count at stitch time, orientations, and
/// whether a word is read across opposed orientations.</summary>
public sealed record VesselSeam(
    int Binding,
    int Machine,
    VesselSlotKind Kind,
    int Slot,
    int Peer,
    int PeerLane,
    int? OwnerCell,
    int? OwnerInitialCount,
    bool Reoriented)
{
    public VesselEndpoint PriorEndpoint { get; init; } = VesselEndpoint.Unbound;
    public VesselRef? Publication { get; init; }
    public int MachineOrient { get; init; } = 1;
    public int PeerOrient { get; init; } = 1;
    public int[]? PriorKindMap { get; init; }
}

/// <summary>The correspondence a stitch retains so it can be reopened exactly. It is
/// structure about the composed world, kept beside it; it holds no names.</summary>
public sealed record VesselStitchWitness(int Parts, IReadOnlyList<VesselSeam> Seams);

public sealed record VesselStitchRefusal(
    int Binding,
    string Reason,
    VesselStructuralRefusalKind Kind = VesselStructuralRefusalKind.Structural);

public sealed record VesselStitchResult(
    bool Ok,
    IReadOnlyList<VesselMachine> Machines,
    VesselStitchWitness? Witness,
    IReadOnlyList<VesselStitchRefusal> Refusals)
{
    public IReadOnlyList<VesselSeamKind> SeamKinds { get; init; } = [];
    public IReadOnlyList<VesselStructuralRefusal> StructuredRefusals { get; init; } = [];
    public IReadOnlyList<IReadOnlyDictionary<int, int>>? OldToNewParcelIds { get; init; }
}

public sealed record VesselReopenResult(
    IReadOnlyList<VesselMachine> Machines,
    int Restored,
    IReadOnlyList<string> Losses);

/// <summary>Atomic multi-port composition (composition guide §3.4) and witnessed
/// reopening (§3.8), unified for VESSEL-3 and VESSEL-4 (kind maps, bijection cycles,
/// directed CollapseToBulk, parcel ID uniqueness/rebasing, and ordered Cost == 1).</summary>
public static class VesselStitch
{
    /// <summary>Classifies a material seam's local-to-peer kind map.
    /// Legal maps: equal-K identity (default when null), equal-K bijection, or K>=2 -> K=1 CollapseToBulk ([0,...,0]).</summary>
    public static bool TryClassifyKindMap(
        int localK,
        int peerK,
        IReadOnlyList<int>? rawMap,
        out VesselSeamKind seamKind,
        out int[] resolvedMap)
    {
        seamKind = VesselSeamKind.Identity;
        resolvedMap = [];
        if (localK < 1 || localK > VesselLimits.MaxKinds || peerK < 1 || peerK > VesselLimits.MaxKinds)
            return false;

        if (rawMap is null)
        {
            if (localK == peerK)
            {
                resolvedMap = Enumerable.Range(0, localK).ToArray();
                seamKind = VesselSeamKind.Identity;
                return true;
            }
            // Mixed-K CollapseToBulk requires an explicit all-zero map [0,...] (never silent implicit coarsening!)
            return false;
        }

        if (rawMap.Count != localK) return false;
        var map = new int[localK];
        for (var i = 0; i < localK; i++)
        {
            if (rawMap[i] < 0 || rawMap[i] >= peerK) return false;
            map[i] = rawMap[i];
        }

        if (peerK == 1 && localK >= 2)
        {
            seamKind = VesselSeamKind.CollapseToBulk;
            resolvedMap = map;
            return true;
        }
        if (localK != peerK) return false;

        var seen = new bool[peerK];
        var isId = true;
        for (var i = 0; i < localK; i++)
        {
            if (seen[map[i]]) return false;
            seen[map[i]] = true;
            if (map[i] != i) isId = false;
        }
        seamKind = isId ? VesselSeamKind.Identity : VesselSeamKind.Bijection;
        resolvedMap = map;
        return true;
    }

    /// <summary>Verifies that every cycle of equal-K bijective material seams composes to the identity permutation
    /// (preventing contradictory local kind coordinate systems).</summary>
    public static List<VesselStructuralRefusal> CheckBijectionCycles(IReadOnlyList<VesselMachine> machines)
    {
        var issues = new List<VesselStructuralRefusal>();
        var n = machines.Count;
        var adj = Enumerable.Range(0, n).Select(_ => new List<(int To, int[] Map)>()).ToArray();

        for (var mi = 0; mi < n; mi++)
        {
            var m = machines[mi];
            foreach (var (cell, ep) in m.Proxy)
            {
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= n || ep.Peer == mi) continue;
                var peer = machines[ep.Peer];
                if (m.KindCount != peer.KindCount) continue;
                var rawMap = m.ProxyKindMaps.TryGetValue(cell, out var pm) ? pm : null;
                if (!TryClassifyKindMap(m.KindCount, peer.KindCount, rawMap, out var sk, out var map)) continue;
                if (sk == VesselSeamKind.CollapseToBulk) continue;
                var inv = new int[map.Length];
                for (var k = 0; k < map.Length; k++) inv[map[k]] = k;
                adj[mi].Add((ep.Peer, map));
                adj[ep.Peer].Add((mi, inv));
            }
        }

        var coordOf = new int[n][];
        for (var start = 0; start < n; start++)
        {
            if (coordOf[start] is not null) continue;
            var kCount = machines[start].KindCount;
            coordOf[start] = Enumerable.Range(0, kCount).ToArray();
            var q = new Queue<int>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var u = q.Dequeue();
                var cu = coordOf[u];
                foreach (var (v, mapUtoV) in adj[u])
                {
                    // cu[lu] = canonical; mapUtoV[lu] = lv => cv[lv] = cu[lu]
                    var expectedV = new int[kCount];
                    for (var lu = 0; lu < kCount; lu++)
                        expectedV[mapUtoV[lu]] = cu[lu];
                    if (coordOf[v] is null)
                    {
                        coordOf[v] = expectedV;
                        q.Enqueue(v);
                    }
                    else if (!coordOf[v].SequenceEqual(expectedV))
                    {
                        issues.Add(new VesselStructuralRefusal(u, v, VesselStructuralRefusalKind.KindCycleConflict));
                    }
                }
            }
        }
        return issues;
    }

    public static VesselStitchResult Stitch(IReadOnlyList<VesselMachine> parts, IReadOnlyList<VesselBinding> bindings)
    {
        var refusals = new List<VesselStitchRefusal>();
        var structRefusals = new List<VesselStructuralRefusal>();
        var seen = new HashSet<(int, VesselSlotKind, int)>();
        var isV4 = parts.Any(p => !p.IsPlainV3) || bindings.Any(b => b.KindMap is not null);

        if (isV4)
        {
            var preIssues = VesselMachine.ValidateWorld(parts);
            foreach (var pi in preIssues)
            {
                structRefusals.Add(pi);
                refusals.Add(new VesselStitchRefusal(-1, $"M{pi.Machine}: {pi.Kind}", pi.Kind));
            }
        }

        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var why = Check(parts, bindings[bi]);
            if (why is null && !seen.Add((bindings[bi].Machine, bindings[bi].Kind, bindings[bi].Slot)))
                why = "the same slot is bound twice in one stitch";
            if (why is not null)
            {
                refusals.Add(new VesselStitchRefusal(bi, why));
                structRefusals.Add(new VesselStructuralRefusal(bindings[bi].Machine, bi, VesselStructuralRefusalKind.Structural, Message: why));
            }
        }

        if (refusals.Count == 0)
        {
            foreach (var tr in CheckTakers(parts, bindings))
            {
                refusals.Add(tr);
                structRefusals.Add(new VesselStructuralRefusal(null, tr.Binding, VesselStructuralRefusalKind.Structural, Message: tr.Reason));
            }
        }

        var seamKinds = new List<VesselSeamKind>(bindings.Count);
        var resolvedMaps = new Dictionary<int, int[]>();
        if (refusals.Count == 0)
        {
            for (var bi = 0; bi < bindings.Count; bi++)
            {
                var b = bindings[bi];
                if (b.Kind == VesselSlotKind.Socket)
                {
                    seamKinds.Add(VesselSeamKind.Identity);
                    continue;
                }
                var m = parts[b.Machine];
                var peer = parts[b.Peer];
                if (!TryClassifyKindMap(m.KindCount, peer.KindCount, b.KindMap, out var sk, out var rmap))
                {
                    var why = $"invalid kind map on binding {bi} (M{b.Machine} K={m.KindCount} -> M{b.Peer} K={peer.KindCount})";
                    refusals.Add(new VesselStitchRefusal(bi, why, VesselStructuralRefusalKind.InvalidKindMap));
                    structRefusals.Add(new VesselStructuralRefusal(b.Machine, b.Slot, VesselStructuralRefusalKind.InvalidKindMap, m.KindCount, peer.KindCount, why));
                }
                else
                {
                    seamKinds.Add(sk);
                    if (isV4 || sk != VesselSeamKind.Identity || b.KindMap is not null)
                        resolvedMaps[bi] = rmap;
                }
            }
        }

        if (refusals.Count > 0)
            return new VesselStitchResult(false, [], null, refusals) { StructuredRefusals = structRefusals };

        var composed = parts.Select(m => m.Clone()).ToList();
        var seams = new List<VesselSeam>(bindings.Count);
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var b = bindings[bi];
            var ep = new VesselEndpoint(b.Peer, b.PeerLane);
            var prior = b.Kind == VesselSlotKind.Socket
                ? parts[b.Machine].Sockets[b.Slot]
                : parts[b.Machine].Proxy[b.Slot];
            int[]? priorMap = b.Kind == VesselSlotKind.Proxy && parts[b.Machine].ProxyKindMaps.TryGetValue(b.Slot, out var pm)
                ? (int[])pm.Clone() : null;
            var pub = parts[b.Peer].Port[b.PeerLane];
            int? ownerCell = null;
            int? ownerCount = null;
            if (b.Kind == VesselSlotKind.Socket)
            {
                composed[b.Machine].Sockets[b.Slot] = ep;
            }
            else
            {
                composed[b.Machine].Proxy[b.Slot] = ep;
                if (resolvedMaps.TryGetValue(bi, out var rmap))
                    composed[b.Machine].ProxyKindMaps[b.Slot] = rmap;
                ownerCell = pub.Index;
                ownerCount = parts[b.Peer].InitialN[ownerCell.Value];
            }
            seams.Add(new VesselSeam(bi, b.Machine, b.Kind, b.Slot, b.Peer, b.PeerLane, ownerCell, ownerCount,
                Reoriented: b.Kind == VesselSlotKind.Socket && parts[b.Machine].Orient != parts[b.Peer].Orient)
            {
                PriorEndpoint = prior,
                Publication = pub,
                MachineOrient = parts[b.Machine].Orient,
                PeerOrient = parts[b.Peer].Orient,
                PriorKindMap = priorMap
            });
        }

        if (isV4)
        {
            var postIssues = VesselMachine.ValidateWorld(composed);
            postIssues.AddRange(CheckBijectionCycles(composed));
            for (var mi = 0; mi < composed.Count; mi++)
            {
                var cm = composed[mi];
                for (var pk = 0; pk < cm.Pipes.Count; pk++)
                {
                    var p = cm.Pipes[pk];
                    if ((cm.Proxy.TryGetValue(p.A, out var ea) && ea.Formal)
                        || (cm.Proxy.TryGetValue(p.B, out var eb) && eb.Formal))
                        continue;
                    var checkFwd = p.Use is not null || !p.Neg;
                    var checkRev = p.Use is not null || p.Neg;
                    if (checkFwd)
                    {
                        var df = VesselWorld.CompilePipeDirection(composed, mi, pk, p.A, p.B);
                        if (!df.Valid) postIssues.Add(new VesselStructuralRefusal(mi, pk, df.Refusal));
                    }
                    if (checkRev)
                    {
                        var dr = VesselWorld.CompilePipeDirection(composed, mi, pk, p.B, p.A);
                        if (!dr.Valid) postIssues.Add(new VesselStructuralRefusal(mi, pk, dr.Refusal));
                    }
                }
            }
            if (postIssues.Count > 0)
            {
                var postStitchRefs = postIssues
                    .Select(i => new VesselStitchRefusal(-1, $"M{i.Machine}: {i.Kind}", i.Kind))
                    .ToList();
                return new VesselStitchResult(false, [], null, postStitchRefs) { StructuredRefusals = postIssues };
            }
        }

        return new VesselStitchResult(true, composed, new VesselStitchWitness(parts.Count, seams), [])
        {
            SeamKinds = seamKinds
        };
    }

    /// <summary>Alpha-renames every part's positive parcel IDs into disjoint scopes (<c>1, 2, ...</c>)
    /// before stitching so independent parts never collide on raw IDs, returning exact per-part
    /// <c>oldId -&gt; newId</c> maps for clause rebasing.</summary>
    public static VesselStitchResult StitchWithRebase(IReadOnlyList<VesselMachine> parts, IReadOnlyList<VesselBinding> bindings)
    {
        var rebasedParts = new List<VesselMachine>(parts.Count);
        var maps = new List<IReadOnlyDictionary<int, int>>(parts.Count);
        var nextId = 1;

        for (var mi = 0; mi < parts.Count; mi++)
        {
            var clone = parts[mi].Clone();
            var map = new Dictionary<int, int>();
            foreach (var ci in clone.InitialParcels.Keys.OrderBy(k => k))
            {
                var list = clone.InitialParcels[ci];
                for (var pi = 0; pi < list.Count; pi++)
                {
                    var p = list[pi];
                    if (p.Id > 0)
                    {
                        if (!map.TryGetValue(p.Id, out var newId))
                        {
                            newId = nextId++;
                            map[p.Id] = newId;
                        }
                        list[pi] = new VesselParcel(newId, p.Kind);
                    }
                }
            }
            rebasedParts.Add(clone);
            maps.Add(map);
        }

        // Two-pass V5 hold rebasing: prefer the hold machine's own part map; if absent locally, resolve only when
        // uniquely present in exactly one other part; missing or ambiguous cross-part IDs map to 0 (UnknownCarrier).
        for (var mi = 0; mi < rebasedParts.Count; mi++)
        {
            var clone = rebasedParts[mi];
            if (clone.Holds.Count == 0)
                continue;
            var localMap = maps[mi];
            foreach (var hc in clone.Holds.Keys.ToList())
            {
                var oldId = clone.Holds[hc];
                if (localMap.TryGetValue(oldId, out var nh))
                {
                    clone.Holds[hc] = nh;
                    continue;
                }
                int? crossHit = null;
                var ambiguous = false;
                for (var oi = 0; oi < maps.Count; oi++)
                {
                    if (oi == mi || !maps[oi].TryGetValue(oldId, out var cand))
                        continue;
                    if (crossHit is not null)
                    {
                        ambiguous = true;
                        break;
                    }
                    crossHit = cand;
                }
                clone.Holds[hc] = !ambiguous && crossHit is int cid ? cid : 0;
            }
        }

        var res = Stitch(rebasedParts, bindings);
        return res with { OldToNewParcelIds = maps };
    }

    private static string? Check(IReadOnlyList<VesselMachine> parts, VesselBinding b)
    {
        if (b.Machine < 0 || b.Machine >= parts.Count)
            return $"machine {b.Machine} does not exist";
        if (b.Peer < 0 || b.Peer >= parts.Count)
            return $"peer machine {b.Peer} does not exist";
        if (b.Peer == b.Machine)
            return "a machine cannot be stitched to its own port";
        var m = parts[b.Machine];
        var peer = parts[b.Peer];
        if (m.Orient is not (0 or 1) || peer.Orient is not (0 or 1))
            return "orientation must be M or M -";
        if (!b.AllowOpposed && m.Orient != peer.Orient)
            return $"orientation mismatch: M{b.Machine} and M{b.Peer} face opposite ways and AllowOpposed is false";
        if (b.PeerLane < 0 || b.PeerLane >= peer.Port.Count)
            return $"M{b.Peer} has no port lane {b.PeerLane} (its port has {peer.Port.Count} lanes)";
        var lane = peer.Port[b.PeerLane];

        if (b.Kind == VesselSlotKind.Socket)
        {
            if (b.Slot < 0 || b.Slot >= m.Sockets.Count)
                return $"M{b.Machine} has no socket {b.Slot}";
            if (!m.Sockets[b.Slot].Formal)
                return $"M{b.Machine} socket {b.Slot} is already bound to {m.Sockets[b.Slot]}";
            if (lane.Kind == VesselRefKind.Cell)
                return $"lane-kind mismatch: socket K{b.Slot} reads words, but M{b.Peer} lane {b.PeerLane} exports cell {lane.Index}";
            return null;
        }

        if (b.Slot < 0 || b.Slot >= m.Cap.Count || !m.Proxy.TryGetValue(b.Slot, out var ep))
            return $"M{b.Machine} cell {b.Slot} is not a proxy cell";
        if (!ep.Formal)
            return $"M{b.Machine} proxy cell {b.Slot} is already bound to {ep}";
        if (lane.Kind != VesselRefKind.Cell)
            return $"lane-kind mismatch: proxy cell {b.Slot} carries material, but M{b.Peer} lane {b.PeerLane} exports word {lane}";
        if (lane.Index < 0 || lane.Index >= peer.Cap.Count)
            return $"M{b.Peer} lane {b.PeerLane} exports cell {lane.Index}, which does not exist";
        if (peer.Proxy.ContainsKey(lane.Index))
            return $"M{b.Peer} lane {b.PeerLane} exports a proxy of a proxy; only an owned cell can be exported";
        return null;
    }

    /// <summary>One taker per exported cell, counting proxies already bound in the parts
    /// and the new bindings together. A machine takes through a proxy when any of its
    /// pipes touches that proxy cell; a proxy no pipe touches only reads.</summary>
    private static IEnumerable<VesselStitchRefusal> CheckTakers(IReadOnlyList<VesselMachine> parts, IReadOnlyList<VesselBinding> bindings)
    {
        var bound = new List<(int Machine, int Cell, int Peer, int OwnerCell, int Binding)>();
        for (var mi = 0; mi < parts.Count; mi++)
        {
            foreach (var (cell, ep) in parts[mi].Proxy)
            {
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= parts.Count || ep.Lane < 0 || ep.Lane >= parts[ep.Peer].Port.Count)
                    continue;
                var lane = parts[ep.Peer].Port[ep.Lane];
                if (lane.Kind == VesselRefKind.Cell)
                    bound.Add((mi, cell, ep.Peer, lane.Index, -1));
            }
        }
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var b = bindings[bi];
            if (b.Kind == VesselSlotKind.Proxy)
                bound.Add((b.Machine, b.Slot, b.Peer, parts[b.Peer].Port[b.PeerLane].Index, bi));
        }

        bool Takes(int machine, int cell) => parts[machine].Pipes.Any(p => p.A == cell || p.B == cell);

        foreach (var group in bound.Where(x => Takes(x.Machine, x.Cell)).GroupBy(x => (x.Peer, x.OwnerCell)))
        {
            var takers = group.Select(x => x.Machine).Distinct().OrderBy(x => x).ToList();
            if (takers.Count <= 1)
                continue;
            var reason = $"contested taker: M{string.Join(", M", takers)} would all take M{group.Key.Peer} cell {group.Key.OwnerCell}; " +
                         "one exported cell has one taker, so split it with the owner's own law instead";
            var fresh = group.Where(x => x.Binding >= 0).ToList();
            if (fresh.Count == 0)
                yield return new VesselStitchRefusal(-1, reason + " (the contest already exists in the parts)");
            foreach (var x in fresh)
                yield return new VesselStitchRefusal(x.Binding, reason);
        }
    }

    /// <summary>Lifts every witnessed seam back to a formal slot. Components are
    /// returned as templates (no live state). Anything the witness can no longer vouch
    /// for, and any live state that does not survive, is reported as a loss, never
    /// silently repaired: an owner's stock stays with its owner and is never copied.</summary>
    public static VesselReopenResult Reopen(IReadOnlyList<VesselMachine> composed, VesselStitchWitness witness)
    {
        var losses = new List<string>();
        var parts = composed.Select(m => m.Clone()).ToList();
        if (witness.Parts != composed.Count)
            losses.Add($"the witness covers {witness.Parts} machines, but the composite has {composed.Count}");

        var restored = 0;
        foreach (var s in witness.Seams)
        {
            if (s.Machine < 0 || s.Machine >= parts.Count)
            {
                losses.Add($"seam {s.Binding}: machine {s.Machine} no longer exists");
                continue;
            }
            var m = parts[s.Machine];
            var witnessed = new VesselEndpoint(s.Peer, s.PeerLane);
            if (s.Peer < 0 || s.Peer >= parts.Count)
            {
                losses.Add($"seam {s.Binding}: peer M{s.Peer} no longer exists; left as found");
                continue;
            }
            var peer = parts[s.Peer];
            if (m.Orient != s.MachineOrient || peer.Orient != s.PeerOrient)
            {
                losses.Add($"seam {s.Binding}: orientation drifted on M{s.Machine}/M{s.Peer}; left as found");
                continue;
            }
            if (s.Publication is { } pub && (s.PeerLane >= peer.Port.Count || peer.Port[s.PeerLane] != pub))
            {
                losses.Add($"seam {s.Binding}: M{s.Peer} lane {s.PeerLane} publication drifted from {pub}; left as found");
                continue;
            }
            if (s.Kind == VesselSlotKind.Socket)
            {
                if (s.Slot >= m.Sockets.Count || m.Sockets[s.Slot] != witnessed)
                {
                    losses.Add($"seam {s.Binding}: socket K{s.Slot} of M{s.Machine} no longer reads {witnessed}; left as found");
                    continue;
                }
                m.Sockets[s.Slot] = s.PriorEndpoint;
                var live = composed[s.Machine].State;
                if (live is not null && s.Slot < live.K.Length)
                    losses.Add($"seam {s.Binding}: M{s.Machine} K{s.Slot} last gathered {VesselWords.FormatSupport(live.K[s.Slot])}; reopened it reads ? again");
            }
            else
            {
                if (!m.Proxy.TryGetValue(s.Slot, out var ep) || ep != witnessed)
                {
                    losses.Add($"seam {s.Binding}: proxy cell {s.Slot} of M{s.Machine} no longer reads {witnessed}; left as found");
                    continue;
                }
                m.Proxy[s.Slot] = s.PriorEndpoint;
                if (s.PriorKindMap is { } priorKm)
                    m.ProxyKindMaps[s.Slot] = (int[])priorKm.Clone();
                else
                    m.ProxyKindMaps.Remove(s.Slot);
                var owner = composed.Count > s.Peer ? composed[s.Peer].State : null;
                if (owner is not null && s.OwnerCell is { } oc && oc < owner.N.Length && owner.N[oc] != s.OwnerInitialCount)
                    losses.Add($"seam {s.Binding}: M{s.Peer} cell {oc} holds {owner.N[oc]} (it held {s.OwnerInitialCount} when stitched); the stock stays with its owner and is not copied back");
            }
            restored++;
        }
        if (composed.Any(m => m.State is not null))
            losses.Add("live state (counts, rotors, words in flight) is not carried into the reopened templates");
        return new VesselReopenResult(parts, restored, losses);
    }
}
