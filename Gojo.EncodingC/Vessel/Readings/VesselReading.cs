using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>An owner-local cell address <c>(Machine, Cell)</c>.</summary>
public readonly record struct VesselCellAt(int Machine, int Cell);

/// <summary>An owner-local pipe address <c>(Machine, Pipe)</c>.</summary>
public readonly record struct VesselPipeAt(int Machine, int Pipe);

/// <summary>Base of the lens-free compositional reading algebra. A reading is a typed structural
/// record evaluated over certified cases only; it never runs a world itself.
/// <see cref="Interventions"/> lists every case the reading needs observed.</summary>
public abstract record VesselReading
{
    public abstract VesselReadingResult Evaluate(VesselReadingContext ctx);

    public abstract IEnumerable<VesselIntervention> Interventions();

    internal static VesselIntervention Or(VesselIntervention? i) => i ?? VesselIntervention.Factual;

    internal static IEnumerable<int> Ticks(VesselTickWindow w)
    {
        for (var t = w.First; t <= w.Last; t++)
            yield return t;
    }

    /// <summary>Counts occurrences of <paramref name="p"/> over <paramref name="w"/>; returns (definite, unknown, firstUnknownCause, firstTick).</summary>
    internal static (int Definite, int Unknown, VesselUnknownCause Cause, int? First) Tally(
        VesselTickPredicate p, VesselCaseObservation obs, VesselTickWindow w)
    {
        var definite = 0;
        var unknown = 0;
        var cause = VesselUnknownCause.None;
        int? first = null;
        foreach (var t in Ticks(w))
        {
            var r = VesselOccurrences.OccursAt(p, obs, t);
            if (r.IsMet)
            {
                definite++;
                first ??= t;
            }
            else if (r.IsUnknown)
            {
                unknown++;
                if (cause == VesselUnknownCause.None)
                    cause = r.Cause;
            }
        }
        return (definite, unknown, cause, first);
    }

    /// <summary>Kleene "occurs at least once in window".</summary>
    internal static VesselReadingResult Occurs(VesselTickPredicate p, VesselCaseObservation obs, VesselTickWindow w)
    {
        var (definite, unknown, cause, first) = Tally(p, obs, w);
        if (definite > 0)
            return VesselReadingResult.Met(first);
        return unknown > 0 ? VesselReadingResult.Unknown(cause) : VesselReadingResult.Unmet();
    }

    /// <summary>Case-level unknown cause (refused / budget / absent role) dominates any per-tick reading.</summary>
    internal static VesselReadingResult? CaseGate(VesselCaseObservation obs) =>
        obs.Executed ? null : VesselReadingResult.Unknown(obs.CaseCause == VesselUnknownCause.None ? VesselUnknownCause.Refused : obs.CaseCause);
}

// ---------------------------------------------------------------------------
// Kleene composition
// ---------------------------------------------------------------------------

public sealed record VesselNot(VesselReading Inner) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx) => VesselKleene.Not(Inner.Evaluate(ctx));
    public override IEnumerable<VesselIntervention> Interventions() => Inner.Interventions();
}

/// <summary>Kleene conjunction; also the finite-set universal quantifier "all of these" over an explicit observed set.</summary>
public sealed record VesselAllOf(IReadOnlyList<VesselReading> Members) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx) => VesselKleene.All(Members.Select(m => m.Evaluate(ctx)));
    public override IEnumerable<VesselIntervention> Interventions() => Members.SelectMany(m => m.Interventions());
}

/// <summary>Kleene disjunction; also "some of these" over an explicit observed set.</summary>
public sealed record VesselAnyOf(IReadOnlyList<VesselReading> Members) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx) => VesselKleene.Any(Members.Select(m => m.Evaluate(ctx)));
    public override IEnumerable<VesselIntervention> Interventions() => Members.SelectMany(m => m.Interventions());
}

// ---------------------------------------------------------------------------
// Reference & quantity
// ---------------------------------------------------------------------------

/// <summary>Predicate holds at one tick (in / inside / the / none / some / full).</summary>
public sealed record VesselHoldsAt(VesselTickPredicate Predicate, int Tick, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        return CaseGate(obs) ?? Predicate.At(obs, Tick);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"One more": the pooled count at <paramref name="Tick"/> is exactly one above the count at <paramref name="BaseTick"/>.</summary>
public sealed record VesselOneMore(VesselCellAt Cell, int BaseTick, int Tick, int? Kind = null, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var c0 = obs.Count(BaseTick, Cell.Machine, Cell.Cell, Kind, out var n0);
        if (c0 != VesselUnknownCause.None) return VesselReadingResult.Unknown(c0);
        var c1 = obs.Count(Tick, Cell.Machine, Cell.Cell, Kind, out var n1);
        if (c1 != VesselUnknownCause.None) return VesselReadingResult.Unknown(c1);
        return VesselReadingResult.Of(n1 == n0 + 1, Tick);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"The same one": the unique tracked individual in cell A at tick A is the unique tracked individual in cell B at tick B.
/// "Another one" (<paramref name="Distinct"/>): both are unique tracked individuals of the SAME kind with DIFFERENT ids.
/// A cell holding no (or several) tracked individuals cannot ground "the", so the reading is Unknown(Unobserved).</summary>
public sealed record VesselIndividualMatch(VesselCellAt A, int TickA, VesselCellAt B, int TickB, bool Distinct, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var ca = obs.TrackedParcels(TickA, A.Machine, A.Cell, out var pa);
        if (ca != VesselUnknownCause.None) return VesselReadingResult.Unknown(ca);
        var cb = obs.TrackedParcels(TickB, B.Machine, B.Cell, out var pb);
        if (cb != VesselUnknownCause.None) return VesselReadingResult.Unknown(cb);
        if (pa.Count != 1 || pb.Count != 1)
            return VesselReadingResult.Unknown(VesselUnknownCause.Unobserved);
        var same = pa[0].Id == pb[0].Id;
        return Distinct
            ? VesselReadingResult.Of(!same && pa[0].Kind == pb[0].Kind, TickB)
            : VesselReadingResult.Of(same, TickB);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

// ---------------------------------------------------------------------------
// Boundary, path & static space
// ---------------------------------------------------------------------------

/// <summary>Occurrence count of a predicate in a window lies in <c>[Min, Max]</c> (enter / exit / again / N uses).</summary>
public sealed record VesselOccursIn(VesselTickPredicate Predicate, VesselTickWindow Window, int Min = 1, int? Max = null, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var (definite, unknown, cause, first) = Tally(Predicate, obs, Window);
        if (Max is int hi && definite > hi)
            return VesselReadingResult.Unmet(first);
        if (definite + unknown < Min)
            return VesselReadingResult.Unmet(first);
        if (definite >= Min && (Max is not int hi2 || definite + unknown <= hi2))
            return VesselReadingResult.Met(first);
        return VesselReadingResult.Unknown(cause);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Through": the individual (or some stuff) entered the cell, and LATER (strictly after) exited it, inside the window.</summary>
public sealed record VesselTraverse(VesselCellAt Cell, int? ParcelId, VesselTickWindow Window, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var enter = new VesselArrival(Cell.Machine, Cell.Cell, ParcelId);
        var exit = new VesselDeparture(Cell.Machine, Cell.Cell, ParcelId);
        var sawUnknown = VesselUnknownCause.None;
        int? entered = null;
        foreach (var t in Ticks(Window))
        {
            if (entered is int te && t > te)
            {
                var x = exit.At(obs, t);
                if (x.IsMet) return VesselReadingResult.Met(t);
                if (x.IsUnknown && sawUnknown == VesselUnknownCause.None) sawUnknown = x.Cause;
            }
            if (entered is null)
            {
                var e = enter.At(obs, t);
                if (e.IsMet) entered = t;
                else if (e.IsUnknown && sawUnknown == VesselUnknownCause.None) sawUnknown = e.Cause;
            }
        }
        return sawUnknown != VesselUnknownCause.None ? VesselReadingResult.Unknown(sawUnknown) : VesselReadingResult.Unmet();
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Around": the individual (or some stuff, when <paramref name="ParcelId"/> is null) arrived at
/// <paramref name="Destination"/> inside the window while never entering or residing in <paramref name="Avoided"/>.</summary>
public sealed record VesselBypass(VesselCellAt Destination, VesselCellAt Avoided, int? ParcelId, VesselTickWindow Window, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var reached = Occurs(new VesselArrival(Destination.Machine, Destination.Cell, ParcelId), obs, Window);
        var touched = Occurs(new VesselArrival(Avoided.Machine, Avoided.Cell, ParcelId), obs, Window);
        var resided = ParcelId is int id
            ? VesselKleene.Any(Ticks(Window).Select(t => new VesselTrackedIn(Avoided.Machine, Avoided.Cell, id).At(obs, t)))
            : VesselReadingResult.Unmet();
        var r = VesselKleene.All([reached, VesselKleene.Not(touched), VesselKleene.Not(resided)]);
        return r.IsMet ? VesselReadingResult.Met(reached.WitnessTick) : r;
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Between": the individual left <paramref name="From"/>, then entered <paramref name="Middle"/>, then entered
/// <paramref name="To"/>, in that order (middle arrival not before the departure; final arrival strictly later).</summary>
public sealed record VesselBetween(VesselCellAt From, VesselCellAt Middle, VesselCellAt To, int ParcelId, VesselTickWindow Window, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var stage = 0;
        int? stageTick = null;
        var cause = VesselUnknownCause.None;
        VesselTickPredicate[] steps =
        [
            new VesselDeparture(From.Machine, From.Cell, ParcelId),
            new VesselArrival(Middle.Machine, Middle.Cell, ParcelId),
            new VesselArrival(To.Machine, To.Cell, ParcelId)
        ];
        foreach (var t in Ticks(Window))
        {
            while (stage < steps.Length)
            {
                if (stage == 2 && stageTick is int st && t <= st)
                    break;
                var r = steps[stage].At(obs, t);
                if (r.IsUnknown && cause == VesselUnknownCause.None) cause = r.Cause;
                if (!r.IsMet) break;
                stage++;
                stageTick = t;
            }
            if (stage == steps.Length)
                return VesselReadingResult.Met(stageTick);
        }
        return cause != VesselUnknownCause.None ? VesselReadingResult.Unknown(cause) : VesselReadingResult.Unmet();
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}
