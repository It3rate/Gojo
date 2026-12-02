namespace Gojo.EncodingC.Vessel;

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
    bool AllowOpposed = true);

/// <summary>An assembly, or the refusals that stopped it (as data). Inputs are never modified.</summary>
public sealed record VesselAssemblyResult(VesselAssembly? Assembly, IReadOnlyList<VesselStitchRefusal> Refusals);

/// <summary>Result of reopening one level of an assembly: the sliced child assemblies
/// with local-coordinate inner witnesses, plus any structural or live-state losses.</summary>
public sealed record VesselAssemblyReopenResult(
    IReadOnlyList<VesselAssembly> Parts,
    IReadOnlyList<string> Losses);

/// <summary>Offset-remapping composition of already-composed worlds (Stage 0).
/// <see cref="Place(IReadOnlyList{VesselAssembly})"/> concatenates parts, moving every bound
/// proxy and socket endpoint by its part's offset; <see cref="Combine"/> then binds cross-part
/// seams atomically through <see cref="VesselStitch.Stitch"/>, so the one-taker law and
/// lane-kind checks see the whole combined world, including seams the parts already carried.</summary>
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
                ranges[b.PeerPart].Start + b.PeerMachine, b.PeerLane, b.AllowOpposed));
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
    /// <see cref="VesselStitch.Reopen"/>, slices the parts back to local indices using
    /// local-coordinate <see cref="VesselAssemblyWitness.Inner"/> witnesses, and records any
    /// stray cross-part endpoint or live-state drift in <see cref="VesselAssemblyReopenResult.Losses"/>
    /// rather than silently shifting to a negative or foreign peer.</summary>
    public static VesselAssemblyReopenResult Reopen(VesselAssembly assembly)
    {
        var losses = new List<string>();
        IReadOnlyList<VesselMachine> reopened = assembly.Machines.Select(m => m.Clone()).ToList();
        if (assembly.Witness.Seams is { } seamWitness)
        {
            var r = VesselStitch.Reopen(reopened, seamWitness);
            reopened = r.Machines;
            losses.AddRange(r.Losses);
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
                        losses.Add($"part {pi} M{local} proxy cell {cell}: drifted cross-part peer M{ep.Peer} outside [{range.Start}, {range.Start + range.Count})");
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
                        losses.Add($"part {pi} M{local} socket K{j}: drifted cross-part peer M{ep.Peer} outside [{range.Start}, {range.Start + range.Count})");
                    else
                        m.Sockets[j] = new VesselEndpoint(localPeer, ep.Lane);
                }
                slice.Add(m);
            }
            parts.Add(new VesselAssembly(slice, inner));
        }
        return new VesselAssemblyReopenResult(parts, losses);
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
