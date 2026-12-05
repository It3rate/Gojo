using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Readings;

// Episode, tense & aspect readings. Every reading is relative to an EXPLICIT reference tick or window:
// "now" is a caller parameter, never something the substrate knows.

/// <summary>"Still" / "keeps": the predicate holds at every tick of the window.</summary>
public sealed record VesselPersists(VesselTickPredicate Predicate, VesselTickWindow Window, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        return CaseGate(obs) ?? VesselKleene.All(Ticks(Window).Select(t => Predicate.At(obs, t)));
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Already": the predicate held (or the pulse happened) at some tick in <c>[0, Reference]</c>.</summary>
public sealed record VesselAlready(VesselTickPredicate Predicate, int Reference, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        return VesselKleene.Any(Ticks(new VesselTickWindow(0, Reference)).Select(t => Predicate.At(obs, t)));
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Not yet": the predicate has been absent at every tick of <c>[0, Reference]</c> (Kleene negation of <see cref="VesselAlready"/>).</summary>
public sealed record VesselNotYet(VesselTickPredicate Predicate, int Reference, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx) =>
        VesselKleene.Not(new VesselAlready(Predicate, Reference, Case).Evaluate(ctx));
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Just": the predicate OCCURS exactly at <paramref name="Reference"/> (a transition on <c>[Reference-1, Reference]</c>).</summary>
public sealed record VesselJustOccurred(VesselTickPredicate Predicate, int Reference, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        return CaseGate(obs) ?? VesselOccurrences.OccursAt(Predicate, obs, Reference);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>Shared scan for <see cref="VesselUntil"/> and <see cref="VesselWhileNot"/>.</summary>
internal static class VesselBoundaryScan
{
    /// <summary>Finds the first tick <c>s &gt;= start</c> where <paramref name="stop"/> occurs.
    /// Returns (boundaryTick or null, firstUnknownTick or null, unknown cause hit before any boundary).</summary>
    public static (int? Boundary, int? FirstUnknownTick, VesselUnknownCause Cause) FirstStop(VesselTickPredicate stop, VesselCaseObservation obs, int start)
    {
        for (var t = start; t <= obs.Horizon; t++)
        {
            var r = VesselOccurrences.OccursAt(stop, obs, t);
            if (r.IsMet)
                return (t, null, VesselUnknownCause.None);
            if (r.IsUnknown)
                return (null, t, r.Cause);
        }
        return (null, null, VesselUnknownCause.None);
    }
}

/// <summary>"Until": <paramref name="State"/> holds at every tick from <paramref name="Start"/> up to (excluding) the first
/// ACTUALLY OBSERVED occurrence of <paramref name="Stop"/>. If the stop hits Unknown at tick <c>u</c>, only ticks strictly
/// before <c>u</c> can falsify <paramref name="State"/> (a real stop at <c>u</c> would have ended the obligation).
/// If the stop never occurs inside the horizon the reading is never Met: Unmet if the state broke anyway, otherwise Unknown(Unobserved).</summary>
public sealed record VesselUntil(VesselTickPredicate State, VesselTickPredicate Stop, int Start, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        if (Start < 0) return VesselReadingResult.Unknown(VesselUnknownCause.Refused);
        if (obs.TickCause(Start) is var sc && sc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(sc);
        var (boundary, unknownTick, cause) = VesselBoundaryScan.FirstStop(Stop, obs, Start);
        if (boundary is int s)
        {
            var held = VesselKleene.All(Ticks(new VesselTickWindow(Start, s - 1)).Select(t => State.At(obs, t)));
            return held.IsMet ? VesselReadingResult.Met(s) : held;
        }
        if (unknownTick is int ut)
        {
            var prefix = VesselKleene.All(Ticks(new VesselTickWindow(Start, ut - 1)).Select(t => State.At(obs, t)));
            return prefix.IsUnmet ? prefix : VesselReadingResult.Unknown(cause);
        }
        var whole = VesselKleene.All(Ticks(new VesselTickWindow(Start, obs.Horizon)).Select(t => State.At(obs, t)));
        if (whole.IsUnmet)
            return whole;
        return VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"While not": <paramref name="State"/> holds at every tick from <paramref name="Start"/> for as long as
/// <paramref name="Stop"/> has not occurred — Met even if the stop never comes (holds through the horizon).
/// If <paramref name="Stop"/> hits Unknown at tick <c>u</c>, ticks at or after <c>u</c> cannot turn Unknown into Unmet.</summary>
public sealed record VesselWhileNot(VesselTickPredicate State, VesselTickPredicate Stop, int Start, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        if (Start < 0) return VesselReadingResult.Unknown(VesselUnknownCause.Refused);
        if (obs.TickCause(Start) is var sc && sc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(sc);
        var (boundary, unknownTick, cause) = VesselBoundaryScan.FirstStop(Stop, obs, Start);
        if (boundary is int s)
            return VesselKleene.All(Ticks(new VesselTickWindow(Start, s - 1)).Select(t => State.At(obs, t)));
        if (unknownTick is int ut)
        {
            var prefix = VesselKleene.All(Ticks(new VesselTickWindow(Start, ut - 1)).Select(t => State.At(obs, t)));
            return prefix.IsUnmet ? prefix : VesselReadingResult.Unknown(cause);
        }
        return VesselKleene.All(Ticks(new VesselTickWindow(Start, obs.Horizon)).Select(t => State.At(obs, t)));
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"In time / just in time" relative to a dynamic <paramref name="ClosingBoundary"/> event observed inside the trace.</summary>
public sealed record VesselInTimeByBoundary(
    VesselTickPredicate Predicate,
    VesselTickPredicate ClosingBoundary,
    int Start = 0,
    bool Just = false,
    VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        if (Start < 0) return VesselReadingResult.Unknown(VesselUnknownCause.Refused);
        if (obs.TickCause(Start) is var sc && sc != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(sc);
        var (boundary, _, cause) = VesselBoundaryScan.FirstStop(ClosingBoundary, obs, Start);
        if (boundary is not int deadline)
            return VesselReadingResult.Unknown(cause != VesselUnknownCause.None ? cause : VesselUnknownCause.Unobserved);
        return new VesselInTime(Predicate, deadline, Just, Case, Start).Evaluate(ctx);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"In time": the predicate first occurs strictly before the closing boundary <paramref name="Deadline"/>
/// (at some tick in <c>[Start, Deadline-1]</c>). "Just in time" (<paramref name="Just"/>): its first occurrence is exactly
/// <c>Deadline-1</c>, the last tick before the boundary closes (evaluated under Strong Kleene).</summary>
public sealed record VesselInTime(
    VesselTickPredicate Predicate,
    int Deadline,
    bool Just = false,
    VesselIntervention? Case = null,
    int Start = 0) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        if (Start < 0) return VesselReadingResult.Unknown(VesselUnknownCause.Refused);
        if (Deadline <= Start)
            return VesselReadingResult.Unmet();
        if (!Just)
            return VesselKleene.Any(Ticks(new VesselTickWindow(Start, Deadline - 1)).Select(t => VesselOccurrences.OccursAt(Predicate, obs, t)));
        var checks = Ticks(new VesselTickWindow(Start, Deadline - 2))
            .Select(t => VesselKleene.Not(VesselOccurrences.OccursAt(Predicate, obs, t)))
            .Append(VesselOccurrences.OccursAt(Predicate, obs, Deadline - 1));
        var res = VesselKleene.All(checks);
        return res.IsMet ? VesselReadingResult.Met(Deadline - 1) : res;
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Was crossing" (imperfective): by <paramref name="Reference"/> the individual has left <paramref name="Start"/>,
/// currently resides in one of the <paramref name="Route"/> cells, and has NOT reached <paramref name="Destination"/>.
/// Completion is never required: a crossing blocked mid-way stays Met.</summary>
public sealed record VesselIncompleteOngoing(
    int ParcelId,
    VesselCellAt Start,
    IReadOnlyList<VesselCellAt> Route,
    VesselCellAt Destination,
    int Reference,
    VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var window = new VesselTickWindow(0, Reference);
        var left = Occurs(new VesselDeparture(Start.Machine, Start.Cell, ParcelId), obs, window);
        var onRoute = VesselKleene.Any(Route.Select(c => new VesselTrackedIn(c.Machine, c.Cell, ParcelId).At(obs, Reference)));
        var arrived = Occurs(new VesselArrival(Destination.Machine, Destination.Cell, ParcelId), obs, window);
        var r = VesselKleene.All([left, onRoute, VesselKleene.Not(arrived)]);
        return r.IsMet ? VesselReadingResult.Met(Reference) : r;
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}
