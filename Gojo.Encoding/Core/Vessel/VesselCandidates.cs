namespace Gojo.Encoding.Core.Vessel;

/// <summary>One rival realization: its program, optional stitch bindings applied to an
/// isolated copy, and the projection whose positions stand for the shared roles.
/// <paramref name="Name"/> is a lens for people; nothing reads it.</summary>
public sealed record VesselCandidate(
    string Name,
    VesselProgram Program,
    VesselProjection Projection,
    IReadOnlyList<VesselBinding>? Stitch = null);

/// <summary>A logical probe shared by all candidates. Because candidates have different
/// interiors, its perturbation is written once per candidate: <c>Edits[i]</c> is the
/// edit list for candidate <c>i</c> (empty for "no perturbation", <c>null</c> or omitted
/// when this candidate has no mapping for this probe, reported as <see cref="VesselCandidateOutcomeKind.AbsentRole"/>).
/// <paramref name="Name"/> and <paramref name="Assumption"/> are lenses.</summary>
public sealed record VesselRoleProbe(
    string Name,
    string Assumption,
    IReadOnlyList<IReadOnlyList<VesselTimedEdit>?> Edits);

/// <summary>Structural outcome status for one (candidate, probe) evaluation.</summary>
public enum VesselCandidateOutcomeKind
{
    Ran,
    RanWithWorldRefusal,
    AbsentRole,
    StitchRefused,
    EditRefused,
    ShapeMismatch
}

/// <summary>One (candidate, probe) outcome: a projected trace, its structural outcome
/// kind, and any refusal text. A row whose run carried hard world refusals keeps them in
/// its trace and is marked <see cref="VesselCandidateOutcomeKind.RanWithWorldRefusal"/>.</summary>
public sealed record VesselCandidateRow(
    int Candidate,
    int Probe,
    VesselCandidateOutcomeKind Outcome,
    VesselProjectedTrace? Trace,
    string? Refusal);

public sealed record VesselCandidateGroup(string Value, IReadOnlyList<int> Candidates);

/// <summary>Where the surviving clean candidates of one probe first stop agreeing: a tick
/// (timed) or de-stuttered step (untimed), a projected lane, and the typed groups there.</summary>
public sealed record VesselCandidateSeparation(int Probe, bool Timing, int Index, int Lane, IReadOnlyList<VesselCandidateGroup> Groups);

/// <summary>Partition of all candidates on one probe by structural outcome kind (for example
/// clean runs vs stitch/edit/world refusals), kept strictly separate from behavioral separation.</summary>
public sealed record VesselOutcomePartition(int Probe, IReadOnlyList<VesselCandidateGroup> Groups);

/// <summary>Outcomes of shared probes across rival realizations. Refused rows and rows
/// with hard world refusals never join a behavioral separation as if they had run cleanly;
/// they remain visible in <see cref="Rows"/> and <see cref="OutcomePartitions"/>.</summary>
public sealed record VesselCandidateTable(
    IReadOnlyList<VesselCandidateRow> Rows,
    IReadOnlyList<VesselCandidateSeparation?> Untimed,
    IReadOnlyList<VesselCandidateSeparation?> Timed,
    IReadOnlyList<VesselOutcomePartition?> OutcomePartitions)
{
    public VesselCandidateRow this[int candidate, int probe] => Rows.First(r => r.Candidate == candidate && r.Probe == probe);
}

public static class VesselCandidates
{
    public static VesselCandidateTable EvaluateCandidates(
        IReadOnlyList<VesselCandidate> candidates,
        IReadOnlyList<VesselRoleProbe> probes,
        int ticks)
    {
        var rows = new List<VesselCandidateRow>();
        var arity = candidates.Count > 0 ? candidates[0].Projection.Lanes.Count : 0;
        var passageArity = candidates.Count > 0 ? (candidates[0].Projection.Passages?.Count ?? 0) : 0;
        bool[]? expectedIsCell = null;

        for (var pi = 0; pi < probes.Count; pi++)
        {
            for (var ci = 0; ci < candidates.Count; ci++)
            {
                var c = candidates[ci];
                if (c.Projection.Lanes.Count != arity)
                {
                    rows.Add(new(ci, pi, VesselCandidateOutcomeKind.ShapeMismatch, null,
                        $"projection arity {c.Projection.Lanes.Count} differs from candidate 0's {arity}"));
                    continue;
                }
                if ((c.Projection.Passages?.Count ?? 0) != passageArity)
                {
                    rows.Add(new(ci, pi, VesselCandidateOutcomeKind.ShapeMismatch, null,
                        $"passage arity {c.Projection.Passages?.Count ?? 0} differs from candidate 0's {passageArity}"));
                    continue;
                }
                if (ci >= probes[pi].Edits.Count || probes[pi].Edits[ci] is null)
                {
                    rows.Add(new(ci, pi, VesselCandidateOutcomeKind.AbsentRole, null,
                        "probe has no mapping for this candidate (absent role)"));
                    continue;
                }
                IReadOnlyList<VesselMachine> machines = c.Program.Machines;
                if (c.Stitch is { Count: > 0 })
                {
                    var st = VesselStitch.Stitch(machines, c.Stitch);
                    if (!st.Ok)
                    {
                        rows.Add(new(ci, pi, VesselCandidateOutcomeKind.StitchRefused, null,
                            "stitch refused: " + string.Join("; ", st.Refusals.Select(r => $"binding {r.Binding}: {r.Reason}"))));
                        continue;
                    }
                    machines = st.Machines;
                }
                var trace = VesselProject.Record(machines, c.Projection, ticks, probes[pi].Edits[ci]);
                if (trace.Refusal is not null)
                {
                    var kind = trace.RefusalKind switch
                    {
                        VesselTraceRefusalKind.AbsentRole => VesselCandidateOutcomeKind.AbsentRole,
                        VesselTraceRefusalKind.StitchRefused => VesselCandidateOutcomeKind.StitchRefused,
                        _ => VesselCandidateOutcomeKind.EditRefused
                    };
                    rows.Add(new(ci, pi, kind, null, trace.Refusal));
                    continue;
                }
                expectedIsCell ??= trace.LaneMeta.Select(m => m.IsCell).ToArray();
                var kindMismatch = -1;
                for (var l = 0; l < trace.LaneMeta.Count; l++)
                {
                    if (trace.LaneMeta[l].IsCell != expectedIsCell[l])
                    {
                        kindMismatch = l;
                        break;
                    }
                }
                if (kindMismatch >= 0)
                {
                    rows.Add(new(ci, pi, VesselCandidateOutcomeKind.ShapeMismatch, null,
                        $"projected lane {kindMismatch} kind differs (cell vs word)"));
                    continue;
                }
                var outcome = trace.WorldRefusals.Count > 0
                    ? VesselCandidateOutcomeKind.RanWithWorldRefusal
                    : VesselCandidateOutcomeKind.Ran;
                rows.Add(new(ci, pi, outcome, trace, null));
            }
        }

        var untimed = new List<VesselCandidateSeparation?>(probes.Count);
        var timed = new List<VesselCandidateSeparation?>(probes.Count);
        var partitions = new List<VesselOutcomePartition?>(probes.Count);
        for (var pi = 0; pi < probes.Count; pi++)
        {
            var probeRows = rows.Where(r => r.Probe == pi).ToList();
            var outcomeGroups = probeRows
                .GroupBy(r => r.Outcome.ToString())
                .Select(g => new VesselCandidateGroup(g.Key, [.. g.Select(r => r.Candidate)]))
                .ToList();
            partitions.Add(outcomeGroups.Count > 1 ? new VesselOutcomePartition(pi, outcomeGroups) : null);

            var clean = probeRows.Where(r => r.Outcome == VesselCandidateOutcomeKind.Ran && r.Trace is not null).ToList();
            untimed.Add(Separate(pi, false, clean));
            timed.Add(Separate(pi, true, clean));
        }
        return new VesselCandidateTable(rows, untimed, timed, partitions);
    }

    private static VesselCandidateSeparation? Separate(int probe, bool timing, IReadOnlyList<VesselCandidateRow> clean)
    {
        if (clean.Count < 2)
            return null;

        if (timing)
        {
            var seqs = clean.Select(r => r.Trace!.Rows).ToList();
            var passages = clean.Select(r => r.Trace!.PassageSamples).ToList();
            var hasPassages = (clean[0].Trace!.Projection.Passages?.Count ?? 0) > 0;
            var length = seqs.Max(s => s.Count);
            var lanes = clean[0].Trace!.Projection.Lanes.Count;
            for (var i = 0; i < length; i++)
            {
                for (var l = 0; l < lanes; l++)
                {
                    string KeyOf(int k) => i < seqs[k].Count ? seqs[k][i][l].TypedKey : "absent";
                    var groups = Group(clean, KeyOf);
                    if (groups.Count > 1)
                        return new VesselCandidateSeparation(probe, true, i, l, groups);
                }
                if (hasPassages)
                {
                    string PKey(int k) => i < passages[k].Count ? string.Join(";", passages[k][i]) : "absent";
                    var pGroups = Group(clean, PKey);
                    if (pGroups.Count > 1)
                        return new VesselCandidateSeparation(probe, true, i, 0, pGroups);
                }
            }
            return null;
        }

        var steps = clean.Select(r => VesselProject.Collapse(r.Trace!)).ToList();
        var maxSteps = steps.Max(s => s.Count);
        var laneCount = clean[0].Trace!.Projection.Lanes.Count;
        var hasStepPassages = (clean[0].Trace!.Projection.Passages?.Count ?? 0) > 0;
        for (var i = 0; i < maxSteps; i++)
        {
            for (var l = 0; l < laneCount; l++)
            {
                string KeyOf(int k) => i < steps[k].Count
                    ? steps[k][i].Values[l].TypedKey
                    : steps[k].Count > 0 ? steps[k][^1].Values[l].TypedKey : "ended";
                var groups = Group(clean, KeyOf);
                if (groups.Count > 1)
                    return new VesselCandidateSeparation(probe, false, i, l, groups);
            }
            string JumpKey(int k) => i < steps[k].Count ? (steps[k][i].HadJump ? "jump" : "continuous") : "ended";
            var jumpGroups = Group(clean, JumpKey);
            if (jumpGroups.Count > 1)
                return new VesselCandidateSeparation(probe, false, i, 0, jumpGroups);
            if (hasStepPassages)
            {
                string PKey(int k) => i < steps[k].Count ? string.Join(";", steps[k][i].Passages) : "ended";
                var pGroups = Group(clean, PKey);
                if (pGroups.Count > 1)
                    return new VesselCandidateSeparation(probe, false, i, 0, pGroups);
            }
            string LenKey(int k) => i < steps[k].Count ? "active" : "ended";
            var lenGroups = Group(clean, LenKey);
            if (lenGroups.Count > 1)
                return new VesselCandidateSeparation(probe, false, i, 0, lenGroups);
        }
        return null;
    }

    private static List<VesselCandidateGroup> Group(IReadOnlyList<VesselCandidateRow> clean, Func<int, string> keyOf) =>
        Enumerable.Range(0, clean.Count)
            .GroupBy(keyOf)
            .Select(g => new VesselCandidateGroup(g.Key, [.. g.Select(k => clean[k].Candidate)]))
            .ToList();
}
