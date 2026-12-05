using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Readings;

/// <summary>Outcome of evaluating one reading: the Kleene result, the single certificate every case came from,
/// the ordered cases that were observed, and whether the caller's machines stayed untouched.</summary>
public sealed record VesselReadingReport(
    VesselReadingResult Result,
    VesselPathCertificate Certificate,
    IReadOnlyList<VesselIntervention> Cases,
    VesselReadingContext Context)
{
    public bool CallerUntouched => Certificate.CallerUntouched;
}

/// <summary>Sole entry point of the reading algebra. Collects every case a reading needs, observes ALL of them through ONE
/// <see cref="VesselCertify.Path"/> call (the sole judge, metered by an optional <see cref="IVesselReplayMeter"/>), and
/// evaluates the reading over the certified traces. Never runs a world directly; never mutates caller machines.</summary>
public static class VesselReadings
{
    public static VesselReadingReport Evaluate(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        VesselReading reading,
        IVesselReplayMeter? meter = null)
    {
        var (cases, ctx, cert) = Observe(machines, ticks, reading.Interventions(), meter);
        return new VesselReadingReport(reading.Evaluate(ctx), cert, cases, ctx);
    }

    /// <summary>Observes the given interventions (deduplicated by key, first-seen order) through one certified replay.</summary>
    public static (IReadOnlyList<VesselIntervention> Cases, VesselReadingContext Context, VesselPathCertificate Certificate) Observe(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IEnumerable<VesselIntervention> interventions,
        IVesselReplayMeter? meter = null)
    {
        var cases = new List<VesselIntervention>();
        var seen = new HashSet<string>();
        foreach (var iv in interventions)
            if (seen.Add(iv.Key))
                cases.Add(iv);
        if (cases.Count == 0)
            cases.Add(VesselIntervention.Factual);

        // One inert, always-evaluable anchor per case (vacuous order clause when ticks >= 1, safe cell fallback at ticks == 0).
        VesselGoalClause anchor;
        if (ticks >= 1 && machines.Count > 0)
        {
            anchor = new VesselOrderClause(
                0,
                Cell: null,
                ExpectedParcelIds: [],
                Direction: VesselWords.Bit(VesselWords.After),
                Window: new VesselTickWindow(1, ticks),
                ExactSequence: false);
        }
        else
        {
            var anchorMi = 0;
            for (var mi = 0; mi < machines.Count; mi++)
            {
                if (machines[mi].Cap.Count > 0) { anchorMi = mi; break; }
            }
            anchor = new VesselCountClause(
                new VesselLaneRef(anchorMi, new VesselRef(VesselRefKind.Cell, 0)),
                new VesselTickWindow(0, 0));
        }
        var goal = new VesselPhysicalGoal(
            ticks,
            cases.Select(c => new VesselGoalCase(c.Edits, [], [anchor])).ToList());

        var cert = VesselCertify.Path(machines, VesselPath.Empty, goal, null, meter);

        var dict = new Dictionary<string, VesselCaseObservation>();
        for (var ci = 0; ci < cases.Count; ci++)
        {
            var trace = ci < cert.Pressures.Count ? cert.Pressures[ci] : null;
            var cause = CaseCause(cert, trace);
            var (pipesByTick, editedTicks) = cause == VesselUnknownCause.None
                ? BuildCasePipesByTick(machines, ticks, cases[ci].Edits)
                : ([], []);
            dict[cases[ci].Key] = new VesselCaseObservation(ticks, cause, cause == VesselUnknownCause.None ? trace : null, pipesByTick, editedTicks);
        }
        return (cases, new VesselReadingContext(dict), cert);
    }

    /// <summary>Builds one <see cref="VesselCaseObservation"/> over an already certified case trace (no second run).</summary>
    internal static VesselCaseObservation ObservationOf(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit> edits,
        VesselPressureTrace? trace,
        bool meterExhausted = false)
    {
        var cause = trace is null
            ? (meterExhausted ? VesselUnknownCause.BudgetExhausted : VesselUnknownCause.Refused)
            : trace.Refusal == VesselTraceRefusalKind.AbsentRole
                ? VesselUnknownCause.AbsentRole
                : trace.Refusal != VesselTraceRefusalKind.None || trace.WorldRefusalCount > 0
                    || trace.StructuralRefusals.Count > 0 || trace.QuantumWorkCapped
                    ? VesselUnknownCause.Refused
                    : VesselUnknownCause.None;
        var (pipesByTick, editedTicks) = cause == VesselUnknownCause.None
            ? BuildCasePipesByTick(machines, ticks, edits)
            : ([], []);
        return new VesselCaseObservation(ticks, cause, cause == VesselUnknownCause.None ? trace : null, pipesByTick, editedTicks);
    }

    /// <summary>Builds a single-case (factual) reading context over an already certified case trace, so a goal clause can
    /// evaluate a reading on the replay that produced it (no second run).</summary>
    internal static VesselReadingContext ContextOf(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit> edits,
        VesselPressureTrace? trace) =>
        new(new Dictionary<string, VesselCaseObservation>
        {
            [VesselIntervention.Factual.Key] = ObservationOf(machines, ticks, edits, trace)
        });

    /// <summary>Captures per-tick pipe metadata and edited-tick flags for one case by replaying its probe edits via Core
    /// <see cref="VesselEdits.TryApply"/> on fresh clones (zero edit-string parsing, caller untouched).</summary>
    private static (VesselPipeMeta[][][] Pipes, bool[] EditedTicks) BuildCasePipesByTick(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit> edits)
    {
        var copy = machines.Select(m => m.Clone()).ToList();
        var byTick = new VesselPipeMeta[ticks + 1][][];
        var editedTicks = new bool[ticks + 1];

        bool ApplyAt(int tick)
        {
            var any = false;
            foreach (var e in edits)
            {
                if (e.AtTick == tick && e.MachineIndex >= 0 && e.MachineIndex < copy.Count)
                {
                    if (!VesselEdits.TryApply(copy[e.MachineIndex], e.Edit, out _, out _, scope: copy, machineIndex: e.MachineIndex))
                        break;
                    any = true;
                }
            }
            return any;
        }

        static bool IsFormalSocket(VesselMachine m, VesselRef r) =>
            r.Kind == VesselRefKind.Socket && r.Index >= 0 && r.Index < m.Sockets.Count && m.Sockets[r.Index].Formal;

        VesselPipeMeta[][] Snapshot()
        {
            var snap = new VesselPipeMeta[copy.Count][];
            for (var mi = 0; mi < copy.Count; mi++)
            {
                var m = copy[mi];
                var arr = new VesselPipeMeta[m.Pipes.Count];
                for (var k = 0; k < m.Pipes.Count; k++)
                {
                    var p = m.Pipes[k];
                    var hasFormalSock = (p.Use is { } u && IsFormalSocket(m, u))
                        || p.Gates.Any(g => IsFormalSocket(m, g.Ref))
                        || (p.Recruit is not null && p.Recruit.Any(g => IsFormalSocket(m, g.Ref)));
                    arr[k] = new VesselPipeMeta(p.A, p.B, p.Cost, p.Neg, p.Use, m.GetPipeMask(k), hasFormalSock);
                }
                snap[mi] = arr;
            }
            return snap;
        }

        editedTicks[0] = ApplyAt(0);
        byTick[0] = Snapshot();
        for (var t = 1; t <= ticks; t++)
        {
            editedTicks[t] = ApplyAt(t);
            byTick[t] = Snapshot();
        }
        return (byTick, editedTicks);
    }

    private static VesselUnknownCause CaseCause(VesselPathCertificate cert, VesselPressureTrace? trace)
    {
        if (trace is null)
        {
            if (cert.MeterExhausted)
                return VesselUnknownCause.BudgetExhausted;
            return cert.Refusal switch
            {
                VesselTraceRefusalKind.AbsentRole => VesselUnknownCause.AbsentRole,
                VesselTraceRefusalKind.OutOfHorizon => VesselUnknownCause.Unobserved,
                _ => VesselUnknownCause.Refused
            };
        }
        if (trace.Refusal == VesselTraceRefusalKind.AbsentRole)
            return VesselUnknownCause.AbsentRole;
        if (trace.Refusal != VesselTraceRefusalKind.None || trace.WorldRefusalCount > 0
            || trace.StructuralRefusals.Count > 0 || trace.QuantumWorkCapped)
            return VesselUnknownCause.Refused;
        return VesselUnknownCause.None;
    }
}
