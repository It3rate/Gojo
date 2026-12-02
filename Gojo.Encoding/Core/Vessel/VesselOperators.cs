namespace Gojo.Encoding.Core.Vessel;

public enum VesselPrecedenceVerdict
{
    /// <summary>Both occurrences were established on one recorded world run, in the declared order.</summary>
    Confirmed,

    /// <summary>Both were established in one run and the order was reversed/simultaneous,
    /// or the second occurred while the first stayed absent across the same run's horizon.</summary>
    Violated,

    /// <summary>The evidence cannot decide the order: an occurrence was not established
    /// (with refusal/absent role/short horizon), or the two pieces of evidence come from different runs.</summary>
    Unresolved
}

public enum VesselPrecedenceCause
{
    None,
    FirstNotEstablished,
    SecondNotEstablished,
    DifferentRuns,
    Reversed,
    Simultaneous
}

/// <summary>Witnessed precedence read from two pieces of already-recorded phase evidence.
/// It is a read: it never gates, schedules or mutates anything.</summary>
public sealed record VesselPrecedence(
    VesselPrecedenceVerdict Verdict,
    VesselPrecedenceCause Cause,
    int? FirstTick,
    int? SecondTick,
    bool Strict,
    uint WorldRevision);

/// <summary>Stage-1 frame-to-frame operators over flat compiled assemblies. Every
/// structural operator returns a <see cref="VesselAssemblyResult"/> (an assembly, or the
/// refusals as data) and never modifies its inputs; every read returns evidence.
/// Part addressing follows <see cref="VesselPartBinding"/>: machines are local to their part.</summary>
public static class VesselOperators
{
    // ---- NEST and nested-path boundaries -------------------------------------------

    /// <summary>Operadic substitution realized flat: places the parts (each may itself
    /// be a nested assembly) and binds the cross-part seams atomically. Inner witnesses stay
    /// local to their parts, so nesting is associative up to the witness tree.</summary>
    public static VesselAssemblyResult Nest(IReadOnlyList<VesselAssembly> parts, IReadOnlyList<VesselPartBinding> bindings) =>
        VesselAssemble.Combine(parts, bindings);

    public static VesselAssemblyResult Nest(VesselAssembly first, VesselAssembly second, params VesselPartBinding[] bindings) =>
        VesselAssemble.Combine([first, second], bindings);

    /// <summary>Every published lane of an assembly, in flat machine order. A derived read.</summary>
    public static IReadOnlyList<VesselLaneRef> Face(VesselAssembly assembly)
    {
        var face = new List<VesselLaneRef>();
        for (var mi = 0; mi < assembly.Machines.Count; mi++)
        {
            foreach (var r in assembly.Machines[mi].Port)
                face.Add(new VesselLaneRef(mi, r));
        }
        return face;
    }

    /// <summary>The flat machine range of the sub-assembly reached by <paramref name="path"/>
    /// (part index at each nesting level), or null when the path does not exist.</summary>
    public static VesselPartRange? Range(VesselAssembly assembly, IReadOnlyList<int> path)
    {
        var offset = 0;
        var count = assembly.Machines.Count;
        var w = assembly.Witness;
        foreach (var p in path)
        {
            if (p < 0 || p >= w.Parts.Count)
                return null;
            offset += w.Parts[p].Start;
            count = w.Parts[p].Count;
            w = p < w.Inner.Count ? w.Inner[p] : VesselAssemblyWitness.Leaf;
        }
        return new VesselPartRange(offset, count);
    }

    /// <summary>A selected boundary: the published lanes of one nested part, in flat indices.</summary>
    public static IReadOnlyList<VesselLaneRef>? Boundary(VesselAssembly assembly, params int[] path)
    {
        if (Range(assembly, path) is not { } r)
            return null;
        return [.. Face(assembly).Where(l => l.Machine >= r.Start && l.Machine < r.Start + r.Count)];
    }

    /// <summary>Moves a part-local projection to the flat indices of the nested part at
    /// <paramref name="path"/>. Validates machine, lane-ref, and passage bounds on the
    /// compiled assembly; returns null when the path or any addressed lane/pipe does not exist.</summary>
    public static VesselProjection? Lift(VesselProjection local, VesselAssembly assembly, params int[] path)
    {
        if (Range(assembly, path) is not { } r)
            return null;
        var liftedLanes = new List<VesselLaneRef>(local.Lanes.Count);
        foreach (var l in local.Lanes)
        {
            if (l.Machine < 0 || l.Machine >= r.Count)
                return null;
            var absM = l.Machine + r.Start;
            var m = assembly.Machines[absM];
            var limit = l.Ref.Kind switch
            {
                VesselRefKind.Landmark => m.Marks.Count,
                VesselRefKind.Goal => m.Goals.Count,
                VesselRefKind.Socket => m.Sockets.Count,
                _ => m.Cap.Count
            };
            if (l.Ref.Index < 0 || l.Ref.Index >= limit)
                return null;
            liftedLanes.Add(l with { Machine = absM });
        }

        List<VesselPassageAddress>? liftedPassages = null;
        if (local.Passages is not null)
        {
            liftedPassages = new List<VesselPassageAddress>(local.Passages.Count);
            foreach (var p in local.Passages)
            {
                if (p.Machine < 0 || p.Machine >= r.Count)
                    return null;
                var absM = p.Machine + r.Start;
                if (p.Pipe < 0 || p.Pipe >= assembly.Machines[absM].Pipes.Count)
                    return null;
                liftedPassages.Add(p with { Machine = absM });
            }
        }
        return new VesselProjection(liftedLanes, liftedPassages);
    }

    /// <summary>Concatenates projections (for example lifted part projections) in order.</summary>
    public static VesselProjection Concat(params VesselProjection[] projections) =>
        new([.. projections.SelectMany(p => p.Lanes)],
            projections.Any(p => p.Passages is { Count: > 0 })
                ? [.. projections.SelectMany(p => p.Passages ?? [])]
                : null);

    // ---- CHAIN ---------------------------------------------------------------------

    /// <summary>Descriptive CHAIN: reads whether the first occurrence preceded the second
    /// (strictly, or at the same tick when not strict) on one recorded world run. Compares
    /// projection-independent <see cref="VesselPhaseEvidence.WorldRevision"/> so two distinct
    /// <see cref="View"/> projections over the same run align cleanly while different runs
    /// return <see cref="VesselPrecedenceCause.DifferentRuns"/>.</summary>
    public static VesselPrecedence ChainDescriptive(VesselPhaseEvidence first, VesselPhaseEvidence second, bool strict = false)
    {
        VesselPrecedence P(VesselPrecedenceVerdict v, VesselPrecedenceCause c) =>
            new(v, c, first.Tick, second.Tick, strict, first.WorldRevision);

        if (first.WorldRevision != second.WorldRevision || first.Horizon != second.Horizon)
            return P(VesselPrecedenceVerdict.Unresolved, VesselPrecedenceCause.DifferentRuns);
        if (first.Verdict != VesselPhaseVerdict.Established || first.Tick is not { } a)
            return P(VesselPrecedenceVerdict.Unresolved, VesselPrecedenceCause.FirstNotEstablished);
        if (second.Verdict != VesselPhaseVerdict.Established || second.Tick is not { } b)
            return P(VesselPrecedenceVerdict.Unresolved, VesselPrecedenceCause.SecondNotEstablished);
        if (a < b || (!strict && a == b))
            return P(VesselPrecedenceVerdict.Confirmed, VesselPrecedenceCause.None);
        return P(VesselPrecedenceVerdict.Violated, a == b ? VesselPrecedenceCause.Simultaneous : VesselPrecedenceCause.Reversed);
    }

    /// <summary>Same-trace convenience overload for descriptive CHAIN over one recorded trace.</summary>
    public static VesselPrecedence ChainDescriptive(
        VesselProjectedTrace trace,
        VesselPhaseContract first,
        VesselPhaseContract second,
        bool strict = false) =>
        ChainDescriptive(VesselPhase.Check(first, trace), VesselPhase.Check(second, trace), strict);

    /// <summary>Prescribed CHAIN: an executable word seam from the first assembly's
    /// published lane into the second assembly's formal admission socket, optionally paired
    /// with additional cross-part bindings (such as a conserved material proxy) committed in
    /// one atomic stitch. Placement order is [first, second].</summary>
    public static VesselAssemblyResult ChainPrescribed(
        VesselAssembly first, int firstMachine, int firstExportLane,
        VesselAssembly second, int secondMachine, int secondSocketSlot,
        bool allowOpposed = true,
        IReadOnlyList<VesselPartBinding>? extraBindings = null)
    {
        var all = new List<VesselPartBinding>(1 + (extraBindings?.Count ?? 0))
        {
            new(1, secondMachine, VesselSlotKind.Socket, secondSocketSlot, 0, firstMachine, firstExportLane, allowOpposed)
        };
        if (extraBindings is not null)
            all.AddRange(extraBindings);
        return VesselAssemble.Combine([first, second], all);
    }

    // ---- VIEW, OBSERVE, DRIVE --------------------------------------------------------

    /// <summary>VIEW: records one unchanged assembly through a projection. Nothing is
    /// published, no <c>O</c> line changes, and no orientation is reflected.</summary>
    public static VesselProjectedTrace View(
        VesselAssembly assembly,
        VesselProjection projection,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null) =>
        VesselProject.Record(assembly.Machines, projection, ticks, edits);

    /// <summary>OBSERVE: attaches an observer (part 1) to a target (part 0) through
    /// read-only bindings only. Every binding must run from an observer slot to a target
    /// lane; every proxy binding must name an observer proxy cell that no observer pipe
    /// touches (neither taking nor offering). Anything else is refused as data before stitching.</summary>
    public static VesselAssemblyResult Observe(VesselAssembly target, VesselAssembly observer, IReadOnlyList<VesselPartBinding> bindings)
    {
        var refusals = new List<VesselStitchRefusal>();
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            var b = bindings[bi];
            if (b.Part != 1 || b.PeerPart != 0 || b.Kind is not (VesselSlotKind.Proxy or VesselSlotKind.Socket))
            {
                refusals.Add(new VesselStitchRefusal(bi, "an observation runs from an observer slot (part 1) to a target lane (part 0)"));
                continue;
            }
            if (b.Kind != VesselSlotKind.Proxy)
                continue;
            if (b.Machine < 0 || b.Machine >= observer.Machines.Count)
            {
                refusals.Add(new VesselStitchRefusal(bi, $"observer has no machine {b.Machine}"));
                continue;
            }
            var m = observer.Machines[b.Machine];
            var touching = m.Pipes.Count(p => p.A == b.Slot || p.B == b.Slot);
            if (touching > 0)
                refusals.Add(new VesselStitchRefusal(bi,
                    $"observer M{b.Machine} proxy cell {b.Slot} is touched by {touching} pipe(s): it would take or offer material, not observe"));
        }
        return refusals.Count > 0
            ? new VesselAssemblyResult(null, refusals)
            : VesselAssemble.Combine([target, observer], bindings);
    }

    /// <summary>DRIVE: binds a driver (part 0) into a target's (part 1) formal socket or
    /// proxy slot, atomically. A binding in the other direction is refused as data.</summary>
    public static VesselAssemblyResult Drive(VesselAssembly driver, VesselAssembly target, IReadOnlyList<VesselPartBinding> bindings)
    {
        var refusals = new List<VesselStitchRefusal>();
        for (var bi = 0; bi < bindings.Count; bi++)
        {
            if (bindings[bi].Part != 1 || bindings[bi].PeerPart != 0
                || bindings[bi].Kind is not (VesselSlotKind.Proxy or VesselSlotKind.Socket))
                refusals.Add(new VesselStitchRefusal(bi, "a drive binds a target slot (part 1) to a driver lane (part 0)"));
        }
        return refusals.Count > 0
            ? new VesselAssemblyResult(null, refusals)
            : VesselAssemble.Combine([driver, target], bindings);
    }
}
