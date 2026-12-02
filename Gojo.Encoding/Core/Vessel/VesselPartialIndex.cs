namespace Gojo.Encoding.Core.Vessel;

/// <summary>A recorded step-by-step build of one machine: <paramref name="Steps"/> are
/// <see cref="VesselEdits.TryApply"/> edits applied in order to an empty machine.
/// <paramref name="Target"/> is a lens name for people; nothing reads it.</summary>
public sealed record VesselDerivation(string Target, IReadOnlyList<string> Steps, int Orient = 1);

/// <summary>What a partial has already built.</summary>
public sealed record VesselEstablished(
    int Cells,
    int Exteriors,
    int BoundProxies,
    int Pipes,
    int Pins,
    int ReadMarks,
    int PathMarks,
    int ConstrainedSuppositions,
    int Goals,
    int Joins,
    int BoundSockets,
    int PortLanes);

/// <summary>What a partial still owes: roles that are present but unfilled.</summary>
public sealed record VesselOwed(int FormalSockets, int FormalProxies, int OpenHypotheses, int DormantSpares)
{
    public bool None => FormalSockets == 0 && FormalProxies == 0 && OpenHypotheses == 0 && DormantSpares == 0;
}

/// <summary>A partial's structural signature: established structure plus owed roles.
/// It is order-free (counts), so two different build orders that reach the same
/// shape share a signature; <see cref="VesselPartialMatchKind.Exact"/> additionally
/// compares the written structure.</summary>
public sealed record VesselPartialSignature(VesselEstablished Established, VesselOwed Owed)
{
    public static VesselPartialSignature Of(VesselMachine m)
    {
        var formalProxies = m.Proxy.Values.Count(ep => ep.Formal);
        var est = new VesselEstablished(
            Cells: Enumerable.Range(0, m.Cap.Count).Count(i => m.Cap[i] is not null && !m.Proxy.ContainsKey(i)),
            Exteriors: Enumerable.Range(0, m.Cap.Count).Count(i => m.Cap[i] is null && !m.Proxy.ContainsKey(i)),
            BoundProxies: m.Proxy.Count - formalProxies,
            Pipes: m.Pipes.Count(p => p.Active),
            Pins: m.Pins.Count,
            ReadMarks: m.Marks.Count(mk => mk.Kind == VesselMarkKind.Read),
            PathMarks: m.Marks.Count(mk => mk.Kind == VesselMarkKind.Path),
            ConstrainedSuppositions: m.Marks.Count(mk => mk.Kind == VesselMarkKind.Open && mk.Support != VesselWords.AllMask),
            Goals: m.Goals.Count,
            Joins: m.Joins.Count,
            BoundSockets: m.Sockets.Count(k => !k.Formal),
            PortLanes: m.Port.Count);
        var owed = new VesselOwed(
            FormalSockets: m.Sockets.Count(k => k.Formal),
            FormalProxies: formalProxies,
            OpenHypotheses: m.Marks.Count(mk => mk.Kind == VesselMarkKind.Open && mk.Support == VesselWords.AllMask),
            DormantSpares: m.Pipes.Count(p => p.Spare && !p.Active));
        return new VesselPartialSignature(est, owed);
    }
}

/// <summary>One recorded prefix: the first <paramref name="Prefix"/> steps of a
/// derivation, its written structure, its signature, and the steps that complete it.</summary>
public sealed record VesselPartialEntry(
    string Target,
    int Prefix,
    string Text,
    VesselPartialSignature Signature,
    IReadOnlyList<string> Remaining);

public enum VesselPartialMatchKind
{
    /// <summary>The query's written structure equals the recorded prefix's.</summary>
    Exact,

    /// <summary>Same established structure and owed roles by count; the remaining
    /// steps may still refuse on the query, which the outcome table reports as data.</summary>
    Signature
}

public sealed record VesselPartialMatch(VesselPartialEntry Entry, VesselPartialMatchKind Kind);

/// <summary>An index over recorded derivation prefixes. It is strictly bounded to the
/// prefixes actually recorded: one entry per step of each derivation, never a search
/// over reorderings of the steps.</summary>
public sealed class VesselPartialIndex
{
    private readonly List<VesselPartialEntry> entries = [];
    private readonly List<string> refusals = [];

    public IReadOnlyList<VesselPartialEntry> Entries => entries;

    /// <summary>Derivation steps that were refused while indexing; a derivation with a
    /// refused step is rolled back atomically so no partial prefixes pollute the index.</summary>
    public IReadOnlyList<string> Refusals => refusals;

    public VesselPartialIndex Add(VesselDerivation d)
    {
        var m = new VesselMachine(d.Orient);
        var staged = new List<VesselPartialEntry>(d.Steps.Count + 1)
        {
            BuildEntry(d, m, 0)
        };
        for (var i = 0; i < d.Steps.Count; i++)
        {
            if (!VesselEdits.TryApply(m, d.Steps[i], out var why))
            {
                refusals.Add($"{d.Target} step {i + 1} '{d.Steps[i]}': {why}");
                return this;
            }
            staged.Add(BuildEntry(d, m, i + 1));
        }
        entries.AddRange(staged);
        return this;
    }

    private static VesselPartialEntry BuildEntry(VesselDerivation d, VesselMachine m, int prefix) =>
        new(d.Target, prefix, VesselText.WriteMachine(m), VesselPartialSignature.Of(m), [.. d.Steps.Skip(prefix)]);

    /// <summary>Candidate completions of a partial: recorded prefixes with the same
    /// written structure (exact) or, failing that, the same signature.</summary>
    public IReadOnlyList<VesselPartialMatch> Query(VesselMachine partial)
    {
        var text = VesselText.WriteMachine(partial);
        var sig = VesselPartialSignature.Of(partial);
        var exact = entries.Where(e => e.Text == text).Select(e => new VesselPartialMatch(e, VesselPartialMatchKind.Exact)).ToList();
        var bySig = entries.Where(e => e.Text != text && e.Signature == sig).Select(e => new VesselPartialMatch(e, VesselPartialMatchKind.Signature));
        return [.. exact, .. bySig];
    }

    /// <summary>Completes the partial along each candidate's remaining steps, on
    /// isolated copies, and returns the outcome table, whose separation is the
    /// earliest tick and lane that tells the candidate completions apart.</summary>
    public static VesselOutcomeTable Separate(VesselMachine partial, IReadOnlyList<VesselPartialMatch> candidates, int ticks = 8)
    {
        var baseProgram = new VesselProgram(ticks, [partial.Clone()]);
        var branches = candidates.Select(c => new VesselBranch(
            $"{c.Entry.Target}@{c.Entry.Prefix}",
            $"the partial completes as {c.Entry.Target} ({c.Kind})",
            [.. c.Entry.Remaining.Select(s => new VesselTimedEdit(0, 0, s))])).ToList();
        return VesselOutcomeTable.Evaluate(baseProgram, branches, ticks);
    }
}
