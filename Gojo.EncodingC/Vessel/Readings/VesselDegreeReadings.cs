using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Readings;

// Degree & scale readings: pure integer comparisons, no ratios as fractions.

public enum VesselCountRelation
{
    More,
    Less,
    Equal
}

public enum VesselDegree
{
    /// <summary><c>n &gt;= mark</c>.</summary>
    Enough,
    /// <summary><c>n &gt; mark</c>, OR an overflow was witnessed: material offered into the cell was held back for lack of room at or before the tick.</summary>
    TooMuch,
    /// <summary><c>mark - margin &lt;= n &lt; mark</c>: close below the mark, not there yet.</summary>
    Almost,
    /// <summary><c>mark &lt;= n &lt;= mark + margin</c>: just at or over the mark.</summary>
    Barely
}

/// <summary>"More / less / as … as": compares two counts at one tick.</summary>
public sealed record VesselCompareCounts(VesselCellAt A, VesselCellAt B, int Tick, VesselCountRelation Relation, int? Kind = null, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var ca = obs.Count(Tick, A.Machine, A.Cell, Kind, out var na);
        if (ca != VesselUnknownCause.None) return VesselReadingResult.Unknown(ca);
        var cb = obs.Count(Tick, B.Machine, B.Cell, Kind, out var nb);
        if (cb != VesselUnknownCause.None) return VesselReadingResult.Unknown(cb);
        var holds = Relation switch
        {
            VesselCountRelation.More => na > nb,
            VesselCountRelation.Less => na < nb,
            _ => na == nb
        };
        return VesselReadingResult.Of(holds, Tick);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Enough / too much / almost / barely" against an integer mark with an integer margin.</summary>
public sealed record VesselThreshold(VesselCellAt Cell, int Tick, int Mark, VesselDegree Degree, int Margin = 0, int? Kind = null, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var c = obs.Count(Tick, Cell.Machine, Cell.Cell, Kind, out var n);
        if (c != VesselUnknownCause.None) return VesselReadingResult.Unknown(c);
        var holds = Degree switch
        {
            VesselDegree.Enough => n >= Mark,
            VesselDegree.TooMuch => n > Mark || OverflowWitnessed(obs),
            VesselDegree.Almost => n < Mark && n >= Mark - Margin,
            _ => n >= Mark && n <= Mark + Margin
        };
        return VesselReadingResult.Of(holds, Tick);
    }

    private bool OverflowWitnessed(VesselCaseObservation obs)
    {
        if (obs.ResolveCell(Tick, Cell.Machine, Cell.Cell, out var om, out var oc) != VesselUnknownCause.None)
            return false;
        foreach (var e in obs.Events)
        {
            if (e.Tick > Tick || e.Amount <= 0)
                continue;
            if (e.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomShort or VesselPressureKind.RoomContested
                && e.OwnerMachine == om && e.OwnerCell == oc)
                return true;
        }
        return false;
    }

    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>Exact integer ratio: <c>Denominator * n == Numerator * base</c>, where base is the cell's capacity
/// (when <paramref name="Of"/> is null) or another cell's count. "Half full" is <c>(1, 2)</c>: <c>2 * n == cap</c>.</summary>
public sealed record VesselRatio(VesselCellAt Cell, int Tick, int Numerator, int Denominator, VesselCellAt? Of = null, int? Kind = null, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        if (Denominator <= 0)
            return VesselReadingResult.Unknown(VesselUnknownCause.Refused);
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var c = obs.Count(Tick, Cell.Machine, Cell.Cell, Kind, out var n);
        if (c != VesselUnknownCause.None) return VesselReadingResult.Unknown(c);
        int baseValue;
        if (Of is VesselCellAt other)
        {
            var cb = obs.Count(Tick, other.Machine, other.Cell, Kind, out baseValue);
            if (cb != VesselUnknownCause.None) return VesselReadingResult.Unknown(cb);
        }
        else
        {
            var cc = obs.Capacity(Tick, Cell.Machine, Cell.Cell, out baseValue);
            if (cc != VesselUnknownCause.None) return VesselReadingResult.Unknown(cc);
        }
        return VesselReadingResult.Of((long)Denominator * n == (long)Numerator * baseValue, Tick);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}
