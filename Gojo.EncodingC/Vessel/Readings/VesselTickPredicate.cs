using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>A tick-indexed structural predicate. A <b>state</b> predicate describes a condition that
/// persists (an occurrence is its onset: false/unknown-free at <c>t-1</c>, true at <c>t</c>); a <b>pulse</b>
/// predicate describes a crossing that happens during a tick (every true tick is a distinct occurrence).</summary>
public abstract record VesselTickPredicate
{
    public abstract bool IsPulse { get; }

    public abstract VesselReadingResult At(VesselCaseObservation obs, int tick);
}

/// <summary>Pooled (or per-kind) count of a cell lies in <c>[Min, Max]</c>.</summary>
public sealed record VesselCountIn(int Machine, int Cell, int? Min = null, int? Max = null, int? Kind = null) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = obs.Count(tick, Machine, Cell, Kind, out var n);
        if (cause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(cause);
        var ok = (Min is not int lo || n >= lo) && (Max is not int hi || n <= hi);
        return VesselReadingResult.Of(ok, tick);
    }
}

/// <summary>Cell is filled to its finite capacity (<c>n == cap</c>).</summary>
public sealed record VesselFull(int Machine, int Cell) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var c1 = obs.Count(tick, Machine, Cell, null, out var n);
        if (c1 != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(c1);
        var c2 = obs.Capacity(tick, Machine, Cell, out var cap);
        if (c2 != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(c2);
        return VesselReadingResult.Of(n == cap, tick);
    }
}

/// <summary>Tracked individual <paramref name="ParcelId"/> resides in the cell ("the" parcel is in it).</summary>
public sealed record VesselTrackedIn(int Machine, int Cell, int ParcelId) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = obs.TrackedParcels(tick, Machine, Cell, out var ps);
        if (cause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(cause);
        var pidCause = obs.ValidateParcelId(ParcelId);
        if (pidCause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(pidCause);
        return VesselReadingResult.Of(ps.Any(p => p.Id == ParcelId), tick);
    }
}

/// <summary>Socket word is fully read and lies inside <paramref name="WantMask"/>. An unread (<c>AllMask</c>)
/// word is Unknown(Unobserved) unless <paramref name="WantMask"/> itself is <c>AllMask</c>.</summary>
public sealed record VesselSocketWordIn(int Machine, int Socket, int WantMask) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = obs.SocketWord(tick, Machine, Socket, out var w);
        if (cause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(cause);
        if ((w & ~WantMask) == 0)
            return VesselReadingResult.Met(tick);
        if (w == VesselWords.AllMask)
            return VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
        if ((w & WantMask) == 0)
            return VesselReadingResult.Unmet(tick);
        return VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
    }
}

/// <summary>Socket is unread at this tick (word is <c>AllMask</c>): an observation fact, distinct from a zero count.</summary>
public sealed record VesselSocketUnread(int Machine, int Socket) : VesselTickPredicate
{
    public override bool IsPulse => false;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = obs.SocketWord(tick, Machine, Socket, out var w);
        if (cause == VesselUnknownCause.Occluded)
            return VesselReadingResult.Met(tick); // a screened socket is definitely unread
        if (cause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(cause);
        return VesselReadingResult.Of(w == VesselWords.AllMask, tick);
    }
}

/// <summary>Pulse: at least <paramref name="MinUnits"/> units (or tracked individual <paramref name="ParcelId"/>)
/// crossed INTO the owner cell during the tick.</summary>
public sealed record VesselArrival(int Machine, int Cell, int? ParcelId = null, int MinUnits = 1) : VesselTickPredicate
{
    public override bool IsPulse => true;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = PulseTick(obs, tick, Machine, Cell, ParcelId, out var om, out var oc);
        if (cause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(cause);
        if (tick == 0)
            return VesselReadingResult.Unmet(0);
        return VesselReadingResult.Of(obs.ArrivalsAt(tick, om, oc, ParcelId) >= MinUnits, tick);
    }

    internal static VesselUnknownCause PulseTick(
        VesselCaseObservation obs, int tick, int machine, int cell, int? parcelId, out int ownerMachine, out int ownerCell)
    {
        var cause = obs.ResolveCell(tick, machine, cell, out ownerMachine, out ownerCell, allowExterior: true);
        if (cause != VesselUnknownCause.None)
            return cause;
        if (parcelId is int id)
            return obs.ValidateParcelId(id);
        return VesselUnknownCause.None;
    }
}

/// <summary>Pulse: at least <paramref name="MinUnits"/> units (or tracked individual <paramref name="ParcelId"/>)
/// crossed OUT of the owner cell during the tick.</summary>
public sealed record VesselDeparture(int Machine, int Cell, int? ParcelId = null, int MinUnits = 1) : VesselTickPredicate
{
    public override bool IsPulse => true;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var cause = VesselArrival.PulseTick(obs, tick, Machine, Cell, ParcelId, out var om, out var oc);
        if (cause != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(cause);
        if (tick == 0)
            return VesselReadingResult.Unmet(0);
        return VesselReadingResult.Of(obs.DeparturesAt(tick, om, oc, ParcelId) >= MinUnits, tick);
    }
}

/// <summary>Pulse: pipe <c>(Machine, Pipe)</c> carried at least one accepted unit during the tick.</summary>
public sealed record VesselPipeFlow(int Machine, int Pipe) : VesselTickPredicate
{
    public override bool IsPulse => true;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick)
    {
        var pc = obs.ResolvePipe(tick, Machine, Pipe);
        if (pc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(pc);
        if (tick == 0)
            return VesselReadingResult.Unmet(0);
        return VesselReadingResult.Of(obs.PipeFlowAt(tick, Machine, Pipe) > 0, tick);
    }
}

/// <summary>Pulse: pipe <c>(Machine, Pipe)</c> offered material during the tick and was held back (a witnessed tendency).</summary>
public sealed record VesselTendencyBlocked(int Machine, int Pipe) : VesselTickPredicate
{
    public override bool IsPulse => true;

    public override VesselReadingResult At(VesselCaseObservation obs, int tick) =>
        obs.TendencyBlockedResult(tick, Machine, Pipe);
}

/// <summary>Occurrence semantics shared by every episode reading.</summary>
public static class VesselOccurrences
{
    /// <summary>Truth that predicate <paramref name="p"/> OCCURS at tick <paramref name="t"/>: a pulse is true at <c>t</c>;
    /// a state has its onset at <c>t</c> (true at <c>t</c>, false at <c>t-1</c>). A state already true at tick 0
    /// has no observed onset (it was already holding when observation began).</summary>
    public static VesselReadingResult OccursAt(VesselTickPredicate p, VesselCaseObservation obs, int t)
    {
        var now = p.At(obs, t);
        if (p.IsPulse || now.IsUnmet)
            return now;
        if (t == 0)
            return now.IsUnknown ? now : VesselReadingResult.Unmet(0);
        var prev = p.At(obs, t - 1);
        return VesselKleene.And(now, VesselKleene.Not(prev)) is var r && r.IsMet ? VesselReadingResult.Met(t) : r;
    }
}
