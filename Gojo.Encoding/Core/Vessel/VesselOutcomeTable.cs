namespace Gojo.Encoding.Core.Vessel;

/// <summary>One hypothetical completion of a base program: optional stitch bindings
/// and timed edits (tick 0 edits build or perturb before the run), applied to an
/// isolated copy. <paramref name="Assumption"/> is the premise the branch stands for;
/// it is a lens for people and never read by the runtime.</summary>
public sealed record VesselBranch(
    string Name,
    string Assumption,
    IReadOnlyList<VesselTimedEdit>? Edits = null,
    IReadOnlyList<VesselBinding>? Stitch = null);

/// <summary>One branch's outcome, kept whole: its port trace (<c>[tick][machine][lane]</c>),
/// its final published words per machine, or the refusal that stopped it.</summary>
public sealed record VesselOutcomeRow(
    string Name,
    string Assumption,
    IReadOnlyList<IReadOnlyList<IReadOnlyList<VesselLaneValue>>> PortTrace,
    IReadOnlyList<IReadOnlyList<string>> FinalWords,
    string? Refusal);

public sealed record VesselSeparationGroup(string Value, IReadOnlyList<string> Branches);

/// <summary>The earliest tick, machine and lane at which the surviving branches stop
/// agreeing, and how they group there: the smallest observed probe that tells the
/// candidate completions apart.</summary>
public sealed record VesselSeparation(int Tick, int Machine, int Lane, IReadOnlyList<VesselSeparationGroup> Groups);

/// <summary>An outcome table over forks (composition guide §2.4). Distinct outcomes
/// are never unioned into one support: a union of "turned" (<c>?</c>) and "held"
/// (<c>-0</c>) would be <c>?</c> and erase the very difference the forks were run to
/// find. Every row stays paired with its assumption.</summary>
public sealed record VesselOutcomeTable(
    IReadOnlyList<VesselOutcomeRow> Rows,
    VesselSeparation? Separation,
    string Summary)
{
    public VesselOutcomeRow this[string name] => Rows.First(r => r.Name == name);

    /// <summary>Runs every branch on isolated copies of <paramref name="baseProgram"/>;
    /// the base program is never modified. Optional non-publishing <paramref name="watches"/>
    /// observe extra roles without mutating ports.</summary>
    public static VesselOutcomeTable Evaluate(
        VesselProgram baseProgram,
        IReadOnlyList<VesselBranch> branches,
        int? ticks = null,
        IReadOnlyList<VesselWatch>? watches = null)
    {
        var horizon = ticks ?? baseProgram.Ticks;
        var rows = new List<VesselOutcomeRow>(branches.Count);
        foreach (var br in branches)
        {
            IReadOnlyList<VesselMachine> machines = baseProgram.Machines;
            if (br.Stitch is { Count: > 0 })
            {
                var st = VesselStitch.Stitch(machines, br.Stitch);
                if (!st.Ok)
                {
                    rows.Add(new VesselOutcomeRow(br.Name, br.Assumption, [], [],
                        "stitch refused: " + string.Join("; ", st.Refusals.Select(r => $"binding {r.Binding}: {r.Reason}"))));
                    continue;
                }
                machines = st.Machines;
            }

            var rec = VesselRecorder.Record(machines, horizon, br.Edits, watches);
            if (rec.EditsRefused)
            {
                rows.Add(new VesselOutcomeRow(br.Name, br.Assumption, [], [],
                    "edit refused: " + string.Join("; ", rec.Refusals.Where(r => !r.StartsWith("world:", StringComparison.Ordinal)))));
                continue;
            }
            var last = rec.Rows[^1];
            rows.Add(new VesselOutcomeRow(br.Name, br.Assumption, rec.Rows,
                last.Select(m => (IReadOnlyList<string>)m.Select(v => v.ToString()).ToList()).ToList(), null));
        }

        var live = rows.Where(r => r.Refusal is null).ToList();
        var sep = Separate(live);
        var summary = sep is null
            ? live.Count < 2
                ? $"{live.Count} branch(es) ran; nothing to separate"
                : $"not split within budget: all {live.Count} branches agree on every published lane for {horizon} ticks"
            : $"earliest split at t{sep.Tick} M{sep.Machine} lane {sep.Lane}: " +
              string.Join(" | ", sep.Groups.Select(g => $"{g.Value} <- {string.Join(", ", g.Branches)}"));
        return new VesselOutcomeTable(rows, sep, summary);
    }

    private static VesselSeparation? Separate(IReadOnlyList<VesselOutcomeRow> live)
    {
        if (live.Count < 2)
            return null;
        var ticks = live.Min(r => r.PortTrace.Count);
        for (var t = 0; t < ticks; t++)
        {
            var machines = live.Max(r => r.PortTrace[t].Count);
            for (var mi = 0; mi < machines; mi++)
            {
                var lanes = live.Max(r => mi < r.PortTrace[t].Count ? r.PortTrace[t][mi].Count : 0);
                for (var l = 0; l < lanes; l++)
                {
                    string ValueOf(VesselOutcomeRow r) =>
                        mi < r.PortTrace[t].Count && l < r.PortTrace[t][mi].Count ? r.PortTrace[t][mi][l].ToString() : "absent";
                    var groups = live.GroupBy(ValueOf)
                        .Select(g => new VesselSeparationGroup(g.Key, g.Select(r => r.Name).ToList()))
                        .ToList();
                    if (groups.Count > 1)
                        return new VesselSeparation(t, mi, l, groups);
                }
            }
        }
        return null;
    }
}
