using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>Shared resolution of V5 roles against a recorded frame (no executor, no text).</summary>
internal static class VesselV5Roles
{
    /// <summary>Resolves a local cell's role at a frame: OpenSlot for an unbound formal proxy, AbsentRole for a missing cell.</summary>
    public static VesselUnknownCause CellRole(VesselTickSnapshot snap, int machine, int cell)
    {
        if (machine < 0 || machine >= snap.Topology.Count)
            return VesselUnknownCause.AbsentRole;
        var topo = snap.Topology[machine];
        if (cell < 0 || cell >= topo.Cap.Count)
            return VesselUnknownCause.AbsentRole;
        if (topo.Proxy.TryGetValue(cell, out var ep) && (ep.Formal || !topo.ResolvedProxyOwners.TryGetValue(cell, out var o) || o is null))
            return VesselUnknownCause.OpenSlot;
        return VesselUnknownCause.None;
    }

    public static VesselUnknownCause RecipeRole(VesselTickSnapshot snap, int machine, int recipe) =>
        machine < 0 || machine >= snap.Topology.Count || recipe < 0 || recipe >= snap.Topology[machine].RecipeCount
            ? VesselUnknownCause.AbsentRole
            : VesselUnknownCause.None;
}

/// <summary>"In / inside" across carriers: the subject cell (or tracked parcel <paramref name="ParcelId"/>) lies, at any
/// containment depth, inside region cell <paramref name="Region"/>. A carrier that is not live is Unknown(Unobserved).</summary>
public sealed record VesselInRegion(VesselCellAt Subject, VesselCellAt Region, int? ParcelId = null) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        if (obs.SnapshotAt(tick) is not { } snap)
            return VesselReadingResult.Unknown(obs.TickCause(tick));
        var rc = VesselV5Roles.CellRole(snap, Region.Machine, Region.Cell);
        if (rc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(rc);
        bool? inside;
        if (ParcelId is int id)
        {
            var pc = obs.ValidateParcelId(id);
            if (pc != VesselUnknownCause.None)
                return VesselReadingResult.Unknown(pc);
            inside = VesselContainment.ParcelInRegion(snap, id, Region.Machine, Region.Cell);
        }
        else
        {
            var sc = VesselV5Roles.CellRole(snap, Subject.Machine, Subject.Cell);
            if (sc != VesselUnknownCause.None)
                return VesselReadingResult.Unknown(sc);
            inside = VesselContainment.InRegion(snap, Subject.Machine, Subject.Cell, Region.Machine, Region.Cell);
        }
        return inside is bool b ? VesselReadingResult.Of(b, tick) : VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
    }
}

/// <summary>Region quantifier without lambdas: the number of tracked parcels inside region <paramref name="Region"/> at any
/// depth (restricted to <paramref name="Kind"/> when given) lies in <c>[Min, Max]</c>. "Every parcel in the region is of
/// kind k" is <c>VesselAllOf</c> of this with <c>Kind=k</c> and the unrestricted count being equal, or more directly
/// <see cref="VesselRegionEveryParcelHasKind"/>.</summary>
public sealed record VesselRegionParcelCount(VesselCellAt Region, int? Min = null, int? Max = null, int? Kind = null) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        if (obs.SnapshotAt(tick) is not { } snap)
            return VesselReadingResult.Unknown(obs.TickCause(tick));
        var rc = VesselV5Roles.CellRole(snap, Region.Machine, Region.Cell);
        if (rc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(rc);
        var n = 0;
        foreach (var (p, _, _) in VesselContainment.MemberParcels(snap, Region.Machine, Region.Cell))
            if (p.Id > 0 && (Kind is not int k || p.Kind == k))
                n++;
        var ok = (Min is not int lo || n >= lo) && (Max is not int hi || n <= hi);
        return VesselReadingResult.Of(ok, tick);
    }
}

/// <summary>Region universal: every tracked parcel inside region <paramref name="Region"/> (at any depth) has kind
/// <paramref name="Kind"/> (vacuously Met when the region holds none).</summary>
public sealed record VesselRegionEveryParcelHasKind(VesselCellAt Region, int Kind) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        if (obs.SnapshotAt(tick) is not { } snap)
            return VesselReadingResult.Unknown(obs.TickCause(tick));
        var rc = VesselV5Roles.CellRole(snap, Region.Machine, Region.Cell);
        if (rc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(rc);
        foreach (var (p, _, _) in VesselContainment.MemberParcels(snap, Region.Machine, Region.Cell))
            if (p.Id > 0 && p.Kind != Kind)
                return VesselReadingResult.Unmet(tick);
        return VesselReadingResult.Met(tick);
    }
}

/// <summary>The observer's socket was screened by its own view gate at this tick (Met), or was not (Unmet).</summary>
public sealed record VesselViewOccluded(int Machine, int Socket) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = obs.SocketWord(tick, Machine, Socket, out _);
        if (cause == VesselUnknownCause.Occluded)
            return VesselReadingResult.Met(tick);
        return cause == VesselUnknownCause.None ? VesselReadingResult.Unmet(tick) : VesselReadingResult.Unknown(cause);
    }
}

/// <summary>Pulse: local recipe <paramref name="Recipe"/> of <paramref name="Machine"/> fired at least once during the tick.</summary>
public sealed record VesselRecipeFired(int Machine, int Recipe) : VesselTickPredicate
{
    public override bool IsPulse => true;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        if (obs.SnapshotAt(tick) is not { } snap)
            return VesselReadingResult.Unknown(obs.TickCause(tick));
        var rc = VesselV5Roles.RecipeRole(snap, Machine, Recipe);
        if (rc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(rc);
        foreach (var f in obs.RecipeFirings)
            if (f.Tick == tick && f.Machine == Machine && f.Recipe == Recipe && f.Batches > 0)
                return VesselReadingResult.Met(tick);
        return VesselReadingResult.Unmet(tick);
    }
}

/// <summary>Pulse: local recipe <paramref name="Recipe"/> wanted to fire but was held this tick, for reason
/// <paramref name="Kind"/> (any structured reason when null).</summary>
public sealed record VesselRecipeBlocked(int Machine, int Recipe, VesselRecipePressureKind? Kind = null) : VesselTickPredicate
{
    public override bool IsPulse => true;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        if (obs.SnapshotAt(tick) is not { } snap)
            return VesselReadingResult.Unknown(obs.TickCause(tick));
        var rc = VesselV5Roles.RecipeRole(snap, Machine, Recipe);
        if (rc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(rc);
        foreach (var d in obs.RecipeDetails)
            if (d.Tick == tick && d.Machine == Machine && d.Recipe == Recipe && (Kind is not { } k || d.Kind == k))
                return VesselReadingResult.Met(tick);
        return VesselReadingResult.Unmet(tick);
    }
}
