using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Pre-recording reservation meter shared across M2 harness probes, retrieval stages,
/// M1 planning calls, and forward/reverse discovery loops.
/// Reserves integer recordings and tick-work BEFORE execution so hard caps cannot be overshot.</summary>
public sealed class VesselReplayMeter : IVesselReplayMeter
{
    public int? MaxRecordings { get; }
    public int? MaxTicks { get; }
    public int RecordingsReserved { get; private set; }
    public int TicksReserved { get; private set; }
    public int RefusedRequests { get; private set; }
    public bool Exhausted { get; private set; }

    public VesselReplayMeter(int? maxRecordings = null, int? maxTicks = null)
    {
        if (maxRecordings is int mr && mr < 0)
            throw new ArgumentOutOfRangeException(nameof(maxRecordings));
        if (maxTicks is int mt && mt < 0)
            throw new ArgumentOutOfRangeException(nameof(maxTicks));
        MaxRecordings = maxRecordings;
        MaxTicks = maxTicks;
    }

    public bool TryReserve(int recordings, int ticks)
    {
        if (recordings < 0 || ticks < 0)
        {
            RefusedRequests++;
            Exhausted = true;
            return false;
        }
        if (recordings == 0)
            return !Exhausted;

        var nextRec = (long)RecordingsReserved + recordings;
        var nextTicks = (long)TicksReserved + (long)recordings * (ticks > 0 ? ticks : 1);
        if (nextRec > int.MaxValue || nextTicks > int.MaxValue)
        {
            RefusedRequests++;
            Exhausted = true;
            return false;
        }
        if ((MaxRecordings is int mr && nextRec > mr) || (MaxTicks is int mt && nextTicks > mt))
        {
            RefusedRequests++;
            Exhausted = true;
            return false;
        }

        RecordingsReserved = (int)nextRec;
        TicksReserved = (int)nextTicks;
        return true;
    }
}
