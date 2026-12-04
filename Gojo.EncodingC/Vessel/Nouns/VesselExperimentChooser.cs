using System.Text;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>One candidate discriminating experiment evaluated strictly through <see cref="VesselCertify.Path"/>
/// (zero <c>VesselOutcomeTable</c> string parsing).</summary>
public sealed record VesselDiscriminatingExperiment(
    int ExperimentId,
    int DoseCost,
    VesselFacetSlice Slice,
    Func<VesselMotifCandidate, VesselFacetBinding> BindCandidate,
    int InitialStoreDose = 3);

/// <summary>Partition produced by one experiment across clean (non-refused) candidate topologies.
/// Refused or <see cref="VesselAffordance.Untested"/> runs are excluded from behavioral groups so refusals NEVER inflate <see cref="Groups"/>.</summary>
public sealed record VesselExperimentPartition(
    VesselDiscriminatingExperiment Experiment,
    IReadOnlyList<IReadOnlyList<int>> Groups,
    IReadOnlyList<int> RefusedOrUntestedIndices,
    int? EarliestSeparatingTick,
    bool MeterExhausted);

public sealed record VesselExperimentChoiceResult(
    VesselExperimentPartition? Best,
    bool MenuTruncated,
    bool MeterExhausted);

/// <summary>Ranks discriminating experiments (e.g., finite-dose sequential drain and orthogonal control withdrawal)
/// strictly from typed <see cref="VesselCertify.Path"/> accepted-transfer observations keyed by <c>(DstOwnerMachine, DstOwnerCell)</c>.</summary>
public static class VesselExperimentChooser
{
    public static VesselExperimentPartition EvaluateExperiment(
        IReadOnlyList<VesselMotifCandidate> candidates,
        VesselDiscriminatingExperiment experiment,
        IVesselReplayMeter? meter = null)
    {
        var cleanIndices = new List<int>(candidates.Count);
        var cleanSeries = new List<string[]>(candidates.Count);
        var refusedOrUntested = new List<int>();
        var horizon = experiment.Slice.Response.Ticks;
        var exhausted = false;

        for (var ci = 0; ci < candidates.Count; ci++)
        {
            var cand = candidates[ci];
            var dose = VesselMotifEnumerator.BuildStoreDose(cand, experiment.InitialStoreDose);
            var run = VesselHarness.Evaluate(
                [cand.Machine], new VesselNoun(VesselNounRef.Single(0)),
                experiment.Slice, experiment.BindCandidate(cand),
                useMode: VesselSliceUse.OnInstance,
                bodyDose: dose,
                meter: meter);

            if (run.Classification.MeterExhausted)
            {
                exhausted = true;
                break;
            }

            // Exclude refused / Untested candidates from behavioral groups so refusals NEVER count as splits!
            var pr = run.DrivenCert?.Pressures.Count > 0 ? run.DrivenCert.Pressures[0] : null;
            if (run.Classification.Verdict == VesselAffordance.Untested
                || run.DrivenCert is null
                || run.DrivenCert.Refusal != VesselTraceRefusalKind.None
                || pr is null)
            {
                refusedOrUntested.Add(ci);
                continue;
            }

            // Per-tick typed observation of accepted arrivals from body (machine 0) into driver machines (>= 1)
            // keyed by (DstOwnerMachine, DstOwnerCell) so multi-driver receivers never collide!
            var series = new string[horizon + 1];
            for (var t = 0; t <= horizon; t++)
            {
                var byDst = new SortedDictionary<(int Machine, int Cell), int>();
                foreach (var tr in pr.Transfers)
                {
                    if (tr.Tick == t && tr.SrcOwnerMachine == 0 && tr.DstOwnerMachine >= 1)
                    {
                        var k = (tr.DstOwnerMachine, tr.DstOwnerCell);
                        byDst[k] = byDst.GetValueOrDefault(k) + tr.Amount;
                    }
                }
                var sb = new StringBuilder();
                foreach (var ((dm, dc), amt) in byDst)
                    sb.Append(dm).Append('.').Append(dc).Append(':').Append(amt).Append(';');
                series[t] = sb.ToString();
            }

            cleanIndices.Add(ci);
            cleanSeries.Add(series);
        }

        if (exhausted)
            return new VesselExperimentPartition(experiment, [], refusedOrUntested, null, MeterExhausted: true);

        var groupsBySig = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var i = 0; i < cleanIndices.Count; i++)
        {
            var fullSig = string.Join("|", cleanSeries[i]);
            if (!groupsBySig.TryGetValue(fullSig, out var g))
            {
                g = [];
                groupsBySig[fullSig] = g;
            }
            g.Add(cleanIndices[i]);
        }

        int? earliestSep = null;
        if (groupsBySig.Count > 1)
        {
            for (var t = 0; t <= horizon; t++)
            {
                var distinctAtT = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < cleanSeries.Count; i++)
                    distinctAtT.Add(cleanSeries[i][t]);
                if (distinctAtT.Count > 1)
                {
                    earliestSep = t;
                    break;
                }
            }
        }

        var groups = groupsBySig.Values
            .Select(g => (IReadOnlyList<int>)g)
            .OrderBy(g => g[0])
            .ToList();

        return new VesselExperimentPartition(experiment, groups, refusedOrUntested, earliestSep, MeterExhausted: false);
    }

    public static VesselExperimentChoiceResult ChooseBestWithStatus(
        IReadOnlyList<VesselMotifCandidate> candidates,
        IReadOnlyList<VesselDiscriminatingExperiment> menu,
        IVesselReplayMeter? meter = null)
    {
        VesselExperimentPartition? best = null;
        var truncated = false;
        var exhausted = false;

        foreach (var exp in menu)
        {
            var part = EvaluateExperiment(candidates, exp, meter);
            if (part.MeterExhausted)
            {
                truncated = true;
                exhausted = true;
                break;
            }
            if (best is null || IsBetter(part, best))
                best = part;
        }

        return new VesselExperimentChoiceResult(best, truncated, exhausted);
    }

    public static VesselExperimentPartition? ChooseBest(
        IReadOnlyList<VesselMotifCandidate> candidates,
        IReadOnlyList<VesselDiscriminatingExperiment> menu,
        IVesselReplayMeter? meter = null) =>
        ChooseBestWithStatus(candidates, menu, meter).Best;

    private static bool IsBetter(VesselExperimentPartition a, VesselExperimentPartition b)
    {
        if (a.Groups.Count != b.Groups.Count)
            return a.Groups.Count > b.Groups.Count;
        if (a.RefusedOrUntestedIndices.Count != b.RefusedOrUntestedIndices.Count)
            return a.RefusedOrUntestedIndices.Count < b.RefusedOrUntestedIndices.Count;
        if (a.Experiment.DoseCost != b.Experiment.DoseCost)
            return a.Experiment.DoseCost < b.Experiment.DoseCost;
        var ta = a.EarliestSeparatingTick ?? int.MaxValue;
        var tb = b.EarliestSeparatingTick ?? int.MaxValue;
        if (ta != tb)
            return ta < tb;
        return a.Experiment.ExperimentId < b.Experiment.ExperimentId;
    }
}
