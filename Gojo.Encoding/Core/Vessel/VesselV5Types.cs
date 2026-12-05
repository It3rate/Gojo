namespace Gojo.Encoding.Core.Vessel;

/// <summary>One side term of a V5 local recipe: <paramref name="Count"/> units of local kind <paramref name="Kind"/>
/// in owned finite Bag cell <paramref name="Cell"/> of the recipe's own machine.</summary>
public readonly record struct VesselRecipeTerm(int Cell, int Kind, int Count);

/// <summary>A V5 atomic local recipe (<c>R in -&gt; out [width] [?gate]...</c>, or recruitable <c>R~ ... [^trigger]...</c>).
/// Each firing consumes every input and produces every output in one indivisible step, or does nothing.</summary>
public sealed class VesselRecipe
{
    public List<VesselRecipeTerm> Inputs { get; set; }
    public List<VesselRecipeTerm> Outputs { get; set; }
    public int Width { get; set; }
    public List<VesselGate> Gates { get; set; }
    public bool Spare { get; set; }
    public bool Active { get; set; }
    public List<VesselGate>? Recruit { get; set; }

    public VesselRecipe(
        List<VesselRecipeTerm> inputs,
        List<VesselRecipeTerm> outputs,
        int width,
        List<VesselGate> gates,
        bool spare,
        List<VesselGate>? recruit)
    {
        Inputs = inputs;
        Outputs = outputs;
        Width = width;
        Gates = gates;
        Spare = spare;
        Active = !spare;
        Recruit = recruit;
    }

    public VesselRecipe Clone()
    {
        var copy = new VesselRecipe([.. Inputs], [.. Outputs], Width, [.. Gates], Spare, Recruit is null ? null : [.. Recruit]);
        copy.Active = Active;
        return copy;
    }
}

/// <summary>Structured reason a V5 recipe did not fire (or fired fewer times than its width) this tick.</summary>
public enum VesselRecipePressureKind
{
    /// <summary>An input was short and the tick-start stock was already short: nothing took it.</summary>
    InputShort,
    /// <summary>An input was short, but the tick-start stock (less this tick's own recipe draws) covered it: a pipe took it.</summary>
    InputContested,
    /// <summary>Every input was payable, but a cell had no net room for the firing's expansion.</summary>
    RoomShort,
    /// <summary>A recipe gate failed on tick-start words.</summary>
    GateClosed,
    /// <summary>A recruitable spare recipe is not yet recruited.</summary>
    SpareInactive,
    /// <summary>The per-tick quantum work budget ran out before this firing.</summary>
    WorkCapped
}

/// <summary>All firings of one recipe in one tick: exact consumed and produced unit counts (already multiplied by <paramref name="Batches"/>).</summary>
public sealed record VesselRecipeFiring(
    int Tick,
    int Machine,
    int Recipe,
    int Batches,
    IReadOnlyList<VesselRecipeTerm> Consumed,
    IReadOnlyList<VesselRecipeTerm> Produced);

/// <summary>One structured recipe pressure witness (never parsed from text).
/// <paramref name="Amount"/> is the missing units (inputs), missing room (room), or 0.</summary>
public readonly record struct VesselRecipeDetail(
    int Tick,
    int Machine,
    int Recipe,
    VesselRecipePressureKind Kind,
    int Amount,
    int? Cell,
    int? KindIndex,
    int? GateIndex = null,
    VesselRef? GateRef = null,
    int? GateSupport = null);

/// <summary>One V5 occluded socket read: observer <paramref name="ObserverMachine"/>'s socket <paramref name="Socket"/>
/// read unobserved because gate <paramref name="GateIndex"/> failed (or its operand was itself unread).</summary>
public readonly record struct VesselViewDetail(
    int Tick,
    int ObserverMachine,
    int Socket,
    int GateIndex,
    VesselRef GateRef,
    int GateSupport,
    bool GateUnread,
    int PeerMachine,
    int PeerLane);

/// <summary>Shared V5 containment reads over a recorded <see cref="VesselTickSnapshot"/>, so Readings and planning
/// never re-derive ride-along location. Cells are named by (machine, local cell); proxies resolve to their owner cell.</summary>
public static class VesselContainment
{
    /// <summary>Resolves a local cell to its owner cell, or null when it is an unbound/dangling proxy or out of range.</summary>
    public static (int Machine, int Cell)? Owner(VesselTickSnapshot snapshot, int machine, int cell)
    {
        if (machine < 0 || machine >= snapshot.Topology.Count) return null;
        var topo = snapshot.Topology[machine];
        if (cell < 0 || cell >= topo.Cap.Count) return null;
        if (!topo.Proxy.ContainsKey(cell)) return (machine, cell);
        return topo.ResolvedProxyOwners.TryGetValue(cell, out var o) ? o : null;
    }

    /// <summary>The owner cell currently holding tracked parcel <paramref name="parcelId"/>, or null when it is not live.</summary>
    public static (int Machine, int Cell)? ParcelHost(VesselTickSnapshot snapshot, int parcelId)
    {
        if (parcelId <= 0) return null;
        for (var mi = 0; mi < snapshot.States.Count; mi++)
        {
            var parcels = snapshot.States[mi].Parcels;
            if (parcels is null) continue;
            for (var ci = 0; ci < parcels.Length; ci++)
                foreach (var p in parcels[ci])
                    if (p.Id == parcelId)
                        return (mi, ci);
        }
        return null;
    }

    /// <summary>True when the owner cell is a hold; <paramref name="carrierId"/> is the parcel it rides on.</summary>
    public static bool IsHold(VesselTickSnapshot snapshot, int ownerMachine, int ownerCell, out int carrierId)
    {
        carrierId = 0;
        return ownerMachine >= 0 && ownerMachine < snapshot.Topology.Count
            && snapshot.Topology[ownerMachine].Holds.TryGetValue(ownerCell, out carrierId);
    }

    /// <summary>Ordered ancestor owner cells of (machine, cell), from the cell holding its carrier upward.
    /// Returns null when the cell does not resolve or some carrier on the way is not live.</summary>
    public static IReadOnlyList<(int Machine, int Cell)>? Chain(VesselTickSnapshot snapshot, int machine, int cell)
    {
        if (Owner(snapshot, machine, cell) is not { } cur) return null;
        var chain = new List<(int Machine, int Cell)>();
        var guard = 0;
        while (IsHold(snapshot, cur.Machine, cur.Cell, out var carrier))
        {
            if (++guard > VesselLimits.MaxCarrierDepth + 1) return null;
            if (ParcelHost(snapshot, carrier) is not { } host) return null;
            chain.Add(host);
            cur = host;
        }
        return chain;
    }

    /// <summary>True iff (machine, cell) is (regionMachine, regionCell) or lies inside it at any depth; null when unresolvable.</summary>
    public static bool? InRegion(VesselTickSnapshot snapshot, int machine, int cell, int regionMachine, int regionCell)
    {
        if (Owner(snapshot, machine, cell) is not { } self) return null;
        if (Owner(snapshot, regionMachine, regionCell) is not { } region) return null;
        if (self == region) return true;
        var chain = Chain(snapshot, machine, cell);
        if (chain is null) return null;
        foreach (var c in chain)
            if (c == region) return true;
        return false;
    }

    /// <summary>True iff tracked parcel <paramref name="parcelId"/> sits in the region at any depth; null when it is not live.</summary>
    public static bool? ParcelInRegion(VesselTickSnapshot snapshot, int parcelId, int regionMachine, int regionCell)
    {
        if (ParcelHost(snapshot, parcelId) is not { } host) return null;
        return InRegion(snapshot, host.Machine, host.Cell, regionMachine, regionCell);
    }

    /// <summary>Every owner cell equal to or carried inside the region at any depth (ascending machine, cell order).</summary>
    public static IReadOnlyList<(int Machine, int Cell)> Members(VesselTickSnapshot snapshot, int regionMachine, int regionCell)
    {
        var members = new List<(int Machine, int Cell)>();
        for (var mi = 0; mi < snapshot.Topology.Count; mi++)
        {
            var topo = snapshot.Topology[mi];
            for (var ci = 0; ci < topo.Cap.Count; ci++)
            {
                if (topo.Proxy.ContainsKey(ci)) continue;
                if (InRegion(snapshot, mi, ci, regionMachine, regionCell) == true)
                    members.Add((mi, ci));
            }
        }
        return members;
    }

    /// <summary>Every tracked parcel currently inside the region at any depth, with its owner cell.</summary>
    public static IReadOnlyList<(VesselParcel Parcel, int Machine, int Cell)> MemberParcels(VesselTickSnapshot snapshot, int regionMachine, int regionCell)
    {
        var list = new List<(VesselParcel, int, int)>();
        foreach (var (mi, ci) in Members(snapshot, regionMachine, regionCell))
        {
            var parcels = snapshot.States[mi].Parcels;
            if (parcels is null || ci >= parcels.Length) continue;
            foreach (var p in parcels[ci])
                list.Add((p, mi, ci));
        }
        return list;
    }
}
