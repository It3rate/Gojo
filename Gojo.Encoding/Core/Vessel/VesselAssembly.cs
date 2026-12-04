namespace Gojo.Encoding.Core.Vessel;

/// <summary>Where one placed sub-assembly's machines sit in the flat list.</summary>
public sealed record VesselPartRange(int Start, int Count);

/// <summary>An unbound formal slot (`K ?` or `C ?`) on a machine.</summary>
public readonly record struct VesselSlotRef(int Machine, VesselSlotKind Kind, int Slot);

/// <summary>Nested correspondence of an assembly. <paramref name="Parts"/> are the
/// ranges of the sub-assemblies placed at this level, in placement order;
/// <paramref name="Inner"/> holds each part's own witness, in that part's local
/// indices; <paramref name="Seams"/> are the seams made at this level, in this level's
/// absolute indices. A leaf (a plain machine list) has no parts and no seams. It holds
/// no names: it is structure about the composed world, kept beside it.</summary>
public sealed record VesselAssemblyWitness(
    IReadOnlyList<VesselPartRange> Parts,
    IReadOnlyList<VesselAssemblyWitness> Inner,
    VesselStitchWitness? Seams)
{
    public static VesselAssemblyWitness Leaf { get; } = new([], [], null);
}

/// <summary>A flat VESSEL-3 world plus the nested witness of how it was composed.
/// The machines are the only authoritative structure; the witness is correspondence.</summary>
public sealed record VesselAssembly(IReadOnlyList<VesselMachine> Machines, VesselAssemblyWitness Witness)
{
    /// <summary>An already-written world (one or more machines, possibly already
    /// stitched in its own text) as a leaf assembly. The machines are cloned as templates.</summary>
    public static VesselAssembly Of(IEnumerable<VesselMachine> machines) =>
        new([.. machines.Select(m => m.Clone())], VesselAssemblyWitness.Leaf);

    public static VesselAssembly Of(VesselProgram program) => Of(program.Machines);
}

/// <summary>Bind slot <paramref name="Slot"/> of machine <paramref name="Machine"/> of
/// part <paramref name="Part"/> to lane <paramref name="PeerLane"/> of machine
/// <paramref name="PeerMachine"/> of part <paramref name="PeerPart"/>. Machines are
/// addressed locally inside their part, so a part never needs to know its offset.</summary>
public sealed record VesselPartBinding(
    int Part,
    int Machine,
    VesselSlotKind Kind,
    int Slot,
    int PeerPart,
    int PeerMachine,
    int PeerLane,
    bool AllowOpposed = true,
    IReadOnlyList<int>? KindMap = null);

/// <summary>An assembly, or the refusals that stopped it (as data). Inputs are never modified.</summary>
public sealed record VesselAssemblyResult(VesselAssembly? Assembly, IReadOnlyList<VesselStitchRefusal> Refusals);

/// <summary>Result of reopening one level of an assembly: the sliced child assemblies
/// with local-coordinate inner witnesses, plus any structural or live-state losses.</summary>
public sealed record VesselAssemblyReopenResult(
    IReadOnlyList<VesselAssembly> Parts,
    IReadOnlyList<string> Losses);

/// <summary>Offset-remapping composition, loss-safe reopening, and edit-consistent mutation
/// over flat compiled VESSEL-3 assemblies (Stages 0–1).</summary>
public static class VesselAssemble
{
    public static VesselAssemblyResult Place(params VesselAssembly[] parts) =>
        Place((IReadOnlyList<VesselAssembly>)parts);

    public static VesselAssemblyResult Place(IReadOnlyList<VesselAssembly> parts)
    {
        var refusals = new List<VesselStitchRefusal>();
        var machines = new List<VesselMachine>();
        var ranges = new List<VesselPartRange>(parts.Count);
        for (var pi = 0; pi < parts.Count; pi++)
        {
            var part = parts[pi];
            var offset = machines.Count;
            var count = part.Machines.Count;
            for (var mi = 0; mi < count; mi++)
            {
                var src = part.Machines[mi];
                var m = src.Clone();
                foreach (var (cell, ep) in src.Proxy)
                {
                    if (ep.Formal)
                        continue;
                    if (ep.Peer < 0 || ep.Peer >= count)
                        refusals.Add(new VesselStitchRefusal(-1,
                            $"part {pi} M{mi} proxy cell {cell} reads M{ep.Peer}, outside its own part of {count} machines"));
                    else
                        m.Proxy[cell] = new VesselEndpoint(ep.Peer + offset, ep.Lane);
                }
                for (var j = 0; j < src.Sockets.Count; j++)
                {
                    var ep = src.Sockets[j];
                    if (ep.Formal)
                        continue;
                    if (ep.Peer < 0 || ep.Peer >= count)
                        refusals.Add(new VesselStitchRefusal(-1,
                            $"part {pi} M{mi} socket K{j} reads M{ep.Peer}, outside its own part of {count} machines"));
                    else
                        m.Sockets[j] = new VesselEndpoint(ep.Peer + offset, ep.Lane);
                }
                machines.Add(m);
            }
            ranges.Add(new VesselPartRange(offset, count));
        }
        if (refusals.Count > 0)
            return new VesselAssemblyResult(null, refusals);
        return new VesselAssemblyResult(
            new VesselAssembly(machines, new VesselAssemblyWitness(ranges, [.. parts.Select(p => p.Witness)], null)),
            []);
    }

    public static VesselAssemblyResult Combine(IReadOnlyList<VesselAssembly> parts, IReadOnlyList<VesselPartBinding> bindings)
    {
        var placed = Place(parts);
        if (placed.Assembly is not { } flat)
            return placed;

        var ranges = flat.Witness.Parts;
        var refusals = new List<VesselStitchRefusal>();
        var abs = new List<VesselBinding>(bindings.Count);
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var b = bindings[bi];
            var why = Locate(ranges, b.Part, b.Machine, "slot") ?? Locate(ranges, b.PeerPart, b.PeerMachine, "peer");
            if (why is not null)
            {
                refusals.Add(new VesselStitchRefusal(bi, why));
                continue;
            }
            abs.Add(new VesselBinding(
                ranges[b.Part].Start + b.Machine, b.Kind, b.Slot,
                ranges[b.PeerPart].Start + b.PeerMachine, b.PeerLane, b.AllowOpposed, b.KindMap));
        }
        if (refusals.Count > 0)
            return new VesselAssemblyResult(null, refusals);

        var st = VesselStitch.Stitch(flat.Machines, abs);
        if (!st.Ok)
            return new VesselAssemblyResult(null, st.Refusals);
        return new VesselAssemblyResult(
            new VesselAssembly(st.Machines, flat.Witness with { Seams = st.Witness }),
            []);
    }

    /// <summary>Reopens one level of a composed assembly: lifts top-level seams via
    /// <see cref="VesselStitch.Reopen"/> (preserving live-state &amp; moved-stock loss reports),
    /// slices the parts back to local indices using local-coordinate
    /// <see cref="VesselAssemblyWitness.Inner"/> witnesses, and quarantines any stranded
    /// cross-part endpoint to <c>Peer = -1</c> while recording the original peer in
    /// <see cref="VesselAssemblyReopenResult.Losses"/> so it can never silently alias a local machine.</summary>
    public static VesselAssemblyReopenResult Reopen(VesselAssembly assembly)
    {
        var losses = new List<string>();
        IReadOnlyList<VesselMachine> reopened;
        if (assembly.Witness.Seams is { } seamWitness)
        {
            var r = VesselStitch.Reopen(assembly.Machines, seamWitness);
            reopened = r.Machines;
            losses.AddRange(r.Losses);
        }
        else
        {
            if (assembly.Machines.Any(m => m.State is not null))
                losses.Add("live state is not carried into the reopened templates");
            reopened = assembly.Machines.Select(m => m.Clone()).ToList();
        }

        if (assembly.Witness.Parts.Count == 0)
            return new VesselAssemblyReopenResult([new VesselAssembly(reopened, VesselAssemblyWitness.Leaf)], losses);

        var parts = new List<VesselAssembly>(assembly.Witness.Parts.Count);
        for (var pi = 0; pi < assembly.Witness.Parts.Count; pi++)
        {
            var range = assembly.Witness.Parts[pi];
            var inner = pi < assembly.Witness.Inner.Count ? assembly.Witness.Inner[pi] : VesselAssemblyWitness.Leaf;
            var slice = new List<VesselMachine>(range.Count);
            for (var local = 0; local < range.Count; local++)
            {
                var idx = range.Start + local;
                if (idx < 0 || idx >= reopened.Count)
                {
                    losses.Add($"part {pi} M{local}: missing machine at flat index {idx}");
                    continue;
                }
                var m = reopened[idx].Clone();
                foreach (var cell in m.Proxy.Keys.ToList())
                {
                    var ep = m.Proxy[cell];
                    if (ep.Formal)
                        continue;
                    var localPeer = ep.Peer - range.Start;
                    if (localPeer < 0 || localPeer >= range.Count)
                    {
                        losses.Add($"part {pi} M{local} proxy cell {cell}: drifted cross-part peer M{ep.Peer} outside [{range.Start}, {range.Start + range.Count})");
                        m.Proxy[cell] = ep with { Peer = -1 };
                    }
                    else
                        m.Proxy[cell] = new VesselEndpoint(localPeer, ep.Lane);
                }
                for (var j = 0; j < m.Sockets.Count; j++)
                {
                    var ep = m.Sockets[j];
                    if (ep.Formal)
                        continue;
                    var localPeer = ep.Peer - range.Start;
                    if (localPeer < 0 || localPeer >= range.Count)
                    {
                        losses.Add($"part {pi} M{local} socket K{j}: drifted cross-part peer M{ep.Peer} outside [{range.Start}, {range.Start + range.Count})");
                        m.Sockets[j] = ep with { Peer = -1 };
                    }
                    else
                        m.Sockets[j] = new VesselEndpoint(localPeer, ep.Lane);
                }
                slice.Add(m);
            }
            parts.Add(new VesselAssembly(slice, inner));
        }
        return new VesselAssemblyReopenResult(parts, losses);
    }

    /// <summary>Edits a cloned template while guarding every witnessed seam and implicit leaf
    /// endpoint structurally: refuses drift, publication/orientation changes on referenced lanes,
    /// turning an exported owner cell into a proxy, or introducing a new contested taker.
    /// Newly plugged formal slots are validated through <see cref="VesselStitch.Stitch"/> and
    /// appended to the top-level witness so <see cref="Reopen"/> lifts them cleanly.</summary>
    public static VesselAssemblyResult TryEdit(
        VesselAssembly assembly,
        int machine,
        string edit,
        IReadOnlySet<(int Machine, int Cell)>? originalTakingProxies = null)
    {
        static VesselAssemblyResult Refuse(string why) => new(null, [new(-1, why)]);
        if (machine < 0 || machine >= assembly.Machines.Count)
            return Refuse($"machine {machine} does not exist");

        var before = assembly.Machines;
        var copy = before.Select(m => m.Clone()).ToList();
        if (!VesselEdits.TryApply(copy[machine], edit, out var refusal, out _, scope: copy, machineIndex: machine))
            return Refuse(refusal ?? "edit refused");

        // Pre-check that every witnessed seam still matches its incoming boundary.
        foreach (var seam in Seams(assembly.Witness))
        {
            if (seam.Machine < 0 || seam.Machine >= before.Count ||
                seam.Peer < 0 || seam.Peer >= before.Count)
                return Refuse("witness references a missing machine");
            var own = before[seam.Machine];
            var peer = before[seam.Peer];
            var expected = new VesselEndpoint(seam.Peer, seam.PeerLane);
            if (!TryEndpoint(own, seam.Kind, seam.Slot, out var found) || found != expected ||
                peer.Orient != seam.PeerOrient || own.Orient != seam.MachineOrient ||
                seam.PeerLane < 0 || seam.PeerLane >= peer.Port.Count ||
                (seam.Publication is { } published && peer.Port[seam.PeerLane] != published))
                return Refuse($"witnessed seam M{seam.Machine} slot {seam.Slot} no longer matches its boundary");
        }

        string? EndpointProblem(int own, VesselSlotKind kind, int slot, VesselEndpoint old, VesselEndpoint next)
        {
            if (old.Formal)
                return null;
            if (old != next)
                return $"M{own} {kind} slot {slot}: edit changed a bound seam";
            if (old.Peer < 0 || old.Peer >= before.Count)
                return null;
            var a = before[old.Peer];
            var b = copy[old.Peer];
            if (old.Lane >= 0 && old.Lane < a.Port.Count)
            {
                if (old.Lane >= b.Port.Count || a.Port[old.Lane] != b.Port[old.Lane])
                    return $"M{old.Peer} lane {old.Lane}: edit changed a seamed publication";
                var pub = a.Port[old.Lane];
                if (pub.Kind == VesselRefKind.Cell && !a.Proxy.ContainsKey(pub.Index) && b.Proxy.ContainsKey(pub.Index))
                    return $"M{old.Peer} cell {pub.Index}: edit turned an exported owner cell into a proxy";
            }
            if (a.Orient != b.Orient || before[own].Orient != copy[own].Orient)
                return $"M{own} {kind} slot {slot}: edit changed seam orientation";
            return null;
        }

        for (var mi = 0; mi < before.Count; mi++)
        {
            for (var j = 0; j < before[mi].Sockets.Count; j++)
                if (EndpointProblem(mi, VesselSlotKind.Socket, j, before[mi].Sockets[j], copy[mi].Sockets[j]) is { } why)
                    return Refuse(why);
            foreach (var (cell, ep) in before[mi].Proxy)
                if (EndpointProblem(mi, VesselSlotKind.Proxy, cell, ep, copy[mi].Proxy[cell]) is { } why)
                    return Refuse(why);
        }

        // Convert any newly bound non-formal endpoint into a witnessed VesselStitch binding.
        var bindings = new List<VesselBinding>();
        var edited = copy[machine];
        for (var j = 0; j < edited.Sockets.Count; j++)
        {
            var ep = edited.Sockets[j];
            if (!ep.Formal && (j >= before[machine].Sockets.Count || before[machine].Sockets[j].Formal))
            {
                bindings.Add(new(machine, VesselSlotKind.Socket, j, ep.Peer, ep.Lane));
                edited.Sockets[j] = VesselEndpoint.Unbound;
            }
        }
        foreach (var (cell, ep) in edited.Proxy.ToArray())
        {
            if (!ep.Formal && (!before[machine].Proxy.TryGetValue(cell, out var prior) || prior.Formal))
            {
                int[]? kmap = edited.ProxyKindMaps.TryGetValue(cell, out var pm) ? (int[])pm.Clone() : null;
                edited.ProxyKindMaps.Remove(cell);
                bindings.Add(new(machine, VesselSlotKind.Proxy, cell, ep.Peer, ep.Lane, KindMap: kmap));
                edited.Proxy[cell] = VesselEndpoint.Unbound;
            }
        }

        if (bindings.Count > 0)
        {
            // Refuse plugging a socket onto a passive proxy reader that already observes this machine
            // (prevents turning a passive expectation into a causal feedback loop via TryEdit).
            foreach (var b in bindings)
            {
                if (b.Kind != VesselSlotKind.Socket || b.Peer < 0 || b.Peer >= before.Count)
                    continue;
                var peer = before[b.Peer];
                var readsBack = peer.Proxy.Any(kv =>
                    !kv.Value.Formal && kv.Value.Peer == b.Machine
                    && !peer.Pipes.Any(p => p.A == kv.Key || p.B == kv.Key));
                if (readsBack)
                    return Refuse($"M{b.Machine} socket K{b.Slot} may not read M{b.Peer}, which passively observes M{b.Machine}");
            }

            var stitched = VesselStitch.Stitch(copy, bindings);
            if (!stitched.Ok)
                return new(null, stitched.Refusals);
            var witness = assembly.Witness;
            if (stitched.Witness is { Seams.Count: > 0 } added)
                witness = witness with
                {
                    Seams = new(copy.Count, [.. (witness.Seams?.Seams ?? []).Concat(added.Seams)
                        .Select((s, i) => s with { Binding = i })])
                };
            return new(new(stitched.Machines, witness), []);
        }

        // Compare contested takers before vs after so pre-existing contests don't block unrelated edits,
        // while any NEW or grown contest is refused atomically.
        var beforeContested = ContestedOwners(before);
        var afterContested = ContestedOwners(copy);
        foreach (var (owner, count) in afterContested)
        {
            if (!beforeContested.TryGetValue(owner, out var prev) || count > prev)
                return Refuse($"M{owner.Machine} cell {owner.Cell}: edit created a contested taker ({count} takers)");
        }
        // A bound proxy that no pipe touched is a reader (an Observe-attached observer or a
        // passive expectation). An edit may not turn it into a taker or offerer, even when
        // the owner cell has no other taker yet: that would change what the seam is.
        foreach (var (cell, ep) in before[machine].Proxy)
        {
            if (ep.Formal)
                continue;
            var touchedBefore = before[machine].Pipes.Any(p => p.A == cell || p.B == cell)
                || (originalTakingProxies is not null && originalTakingProxies.Contains((machine, cell)));
            var touchedAfter = copy[machine].Pipes.Any(p => p.A == cell || p.B == cell);
            if (!touchedBefore && touchedAfter)
                return Refuse($"M{machine} proxy cell {cell} reads M{ep.Peer} without taking; an edit may not turn a reader into a taker");
        }

        return new(new(copy, assembly.Witness), []);
    }

    private static Dictionary<(int Machine, int Cell), int> ContestedOwners(IReadOnlyList<VesselMachine> machines)
    {
        var takers = new Dictionary<(int Machine, int Cell), int>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            foreach (var (cell, ep) in m.Proxy)
            {
                if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count)
                    continue;
                if (!m.Pipes.Any(p => p.A == cell || p.B == cell))
                    continue;
                var peer = machines[ep.Peer];
                if (ep.Lane < 0 || ep.Lane >= peer.Port.Count)
                    continue;
                var pub = peer.Port[ep.Lane];
                if (pub.Kind != VesselRefKind.Cell || peer.Proxy.ContainsKey(pub.Index))
                    continue;
                var key = (ep.Peer, pub.Index);
                takers[key] = takers.TryGetValue(key, out var c) ? c + 1 : 1;
            }
        }
        return takers.Where(kv => kv.Value > 1).ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    private static bool TryEndpoint(VesselMachine m, VesselSlotKind kind, int slot, out VesselEndpoint endpoint)
    {
        if (kind == VesselSlotKind.Proxy)
            return m.Proxy.TryGetValue(slot, out endpoint);
        if (slot >= 0 && slot < m.Sockets.Count)
        {
            endpoint = m.Sockets[slot];
            return true;
        }
        endpoint = default;
        return false;
    }

    /// <summary>Derived read: every remaining unbound formal slot (<c>K ?</c> or <c>C ?</c>)
    /// in machine/slot order. Nothing is stored.</summary>
    public static IReadOnlyList<VesselSlotRef> OpenSlots(IReadOnlyList<VesselMachine> machines)
    {
        var open = new List<VesselSlotRef>();
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            foreach (var cell in m.Proxy.Keys.OrderBy(k => k))
            {
                if (m.Proxy[cell].Formal)
                    open.Add(new VesselSlotRef(mi, VesselSlotKind.Proxy, cell));
            }
            for (var j = 0; j < m.Sockets.Count; j++)
            {
                if (m.Sockets[j].Formal)
                    open.Add(new VesselSlotRef(mi, VesselSlotKind.Socket, j));
            }
        }
        return open;
    }

    public static IReadOnlyList<VesselSlotRef> OpenSlots(VesselAssembly assembly) => OpenSlots(assembly.Machines);

    private static string? Locate(IReadOnlyList<VesselPartRange> ranges, int part, int machine, string role)
    {
        if (part < 0 || part >= ranges.Count)
            return $"{role} part {part} does not exist ({ranges.Count} parts)";
        if (machine < 0 || machine >= ranges[part].Count)
            return $"{role} part {part} has no machine {machine} (it has {ranges[part].Count})";
        return null;
    }

    /// <summary>Every seam of a nested witness in absolute indices of the flat world:
    /// inner witnesses are kept in their parts' local indices and moved here by the
    /// parts' offsets, including non-formal <see cref="VesselSeam.PriorEndpoint"/>.</summary>
    public static IReadOnlyList<VesselSeam> Seams(VesselAssemblyWitness witness, int offset = 0)
    {
        var all = new List<VesselSeam>();
        for (var pi = 0; pi < witness.Parts.Count && pi < witness.Inner.Count; pi++)
            all.AddRange(Seams(witness.Inner[pi], offset + witness.Parts[pi].Start));
        if (witness.Seams is { } s)
        {
            foreach (var x in s.Seams)
            {
                var prior = x.PriorEndpoint.Formal
                    ? x.PriorEndpoint
                    : new VesselEndpoint(x.PriorEndpoint.Peer + offset, x.PriorEndpoint.Lane);
                all.Add(x with { Machine = x.Machine + offset, Peer = x.Peer + offset, PriorEndpoint = prior });
            }
        }
        return all;
    }
}
