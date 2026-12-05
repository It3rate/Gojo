namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>Three-valued (Kleene) truth of one structural reading over certified runs.</summary>
public enum VesselTruth
{
    Met,
    Unmet,
    Unknown
}

/// <summary>Why a reading is <see cref="VesselTruth.Unknown"/>. Every cause stays distinct:
/// an unbound formal slot is never an unread value, an exhausted budget is never a refusal,
/// and overdetermined causation is never "no cause".</summary>
public enum VesselUnknownCause
{
    None,
    /// <summary>The reading touches an unbound formal proxy (<c>C ?</c>) or socket (<c>K ?</c>).</summary>
    OpenSlot,
    /// <summary>The value was not observed: unread lane, exterior count, beyond horizon, or a required stopping boundary never arrived.</summary>
    Unobserved,
    /// <summary>Two or more independently sufficient causes: counterfactual necessity cannot single one out.</summary>
    Overdetermined,
    /// <summary>The replay meter refused the recording needed to observe the case.</summary>
    BudgetExhausted,
    /// <summary>The certifier refused the case (edit, stitch, or world refusal).</summary>
    Refused,
    /// <summary>The reading names a machine, cell, pipe, or socket that does not exist.</summary>
    AbsentRole,
    /// <summary>V5: the observer's own view gate closed the socket (a screen hid it); distinct from an unread producer.</summary>
    Occluded
}

/// <summary>Result of one reading: truth, the distinct unknown cause, and an optional witness tick.</summary>
public readonly record struct VesselReadingResult(
    VesselTruth Truth,
    VesselUnknownCause Cause = VesselUnknownCause.None,
    int? WitnessTick = null)
{
    public static VesselReadingResult Met(int? tick = null) => new(VesselTruth.Met, VesselUnknownCause.None, tick);
    public static VesselReadingResult Unmet(int? tick = null) => new(VesselTruth.Unmet, VesselUnknownCause.None, tick);
    public static VesselReadingResult Unknown(VesselUnknownCause cause) => new(VesselTruth.Unknown, cause);
    public static VesselReadingResult Of(bool holds, int? tick = null) => holds ? Met(tick) : Unmet(tick);

    public bool IsMet => Truth == VesselTruth.Met;
    public bool IsUnmet => Truth == VesselTruth.Unmet;
    public bool IsUnknown => Truth == VesselTruth.Unknown;
}

/// <summary>Strong Kleene connectives. <c>Not(Unknown) == Unknown</c> with its cause preserved;
/// an unknown operand never collapses to <see cref="VesselTruth.Met"/>.
/// When several operands are unknown, the leftmost unknown cause is reported.</summary>
public static class VesselKleene
{
    public static VesselReadingResult Not(VesselReadingResult a) => a.Truth switch
    {
        VesselTruth.Met => VesselReadingResult.Unmet(a.WitnessTick),
        VesselTruth.Unmet => VesselReadingResult.Met(a.WitnessTick),
        _ => a
    };

    public static VesselReadingResult And(VesselReadingResult a, VesselReadingResult b) => All([a, b]);

    public static VesselReadingResult Or(VesselReadingResult a, VesselReadingResult b) => Any([a, b]);

    /// <summary>Unmet if any operand is Unmet; otherwise Unknown (leftmost cause) if any is Unknown; otherwise Met.
    /// The empty conjunction is Met.</summary>
    public static VesselReadingResult All(IEnumerable<VesselReadingResult> operands)
    {
        VesselReadingResult? firstUnknown = null;
        int? lastMetTick = null;
        foreach (var r in operands)
        {
            if (r.IsUnmet)
                return r;
            if (r.IsUnknown)
                firstUnknown ??= r;
            else if (r.WitnessTick is int t)
                lastMetTick = lastMetTick is int lt && lt > t ? lt : t;
        }
        return firstUnknown ?? VesselReadingResult.Met(lastMetTick);
    }

    /// <summary>Met if any operand is Met; otherwise Unknown (leftmost cause) if any is Unknown; otherwise Unmet.
    /// The empty disjunction is Unmet.</summary>
    public static VesselReadingResult Any(IEnumerable<VesselReadingResult> operands)
    {
        VesselReadingResult? firstUnknown = null;
        foreach (var r in operands)
        {
            if (r.IsMet)
                return r;
            if (r.IsUnknown)
                firstUnknown ??= r;
        }
        return firstUnknown ?? VesselReadingResult.Unmet();
    }
}
