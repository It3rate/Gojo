using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel;

/// <summary>A candidate frame cover over an assembly. <paramref name="Id"/> is a lens for
/// people; nothing reads it. <paramref name="PartPath"/> (optional, via
/// <see cref="VesselOperators.Range"/>) and the machines of <paramref name="CoveredLanes"/>
/// form the cover's footprint. A contract, if given, addresses positions in
/// <paramref name="CoveredLanes"/> (and optional <paramref name="Passages"/> for odometer
/// corroboration). <paramref name="Children"/> are indices of sub-covers that this cover may eclipse.</summary>
public sealed record VesselFrameCover(
    string Id,
    IReadOnlyList<int> PartPath,
    IReadOnlyList<VesselLaneRef> CoveredLanes,
    VesselPhaseContract? Phase = null,
    VesselExpectationContract? Expectation = null,
    IReadOnlyList<int>? Children = null,
    IReadOnlyList<VesselPassageAddress>? Passages = null);

/// <summary>The six honest zoom triggers.</summary>
public enum VesselZoomTrigger
{
    UndecidedCoarseJoin,
    MarginalFit,
    ContentionOrRefusal,
    MidEpisodePerturbation,
    TimingOrQuantityQuery,
    CompetingBindingsDisagree
}

/// <summary>What is being asked. <paramref name="QueriedLanes"/> must not lose evidence to
/// eclipsing. <paramref name="MarginalEdits"/> are an explicit marginal-fit probe (recorded
/// once outside the cover loop); <paramref name="Alternatives"/> are competing bindings of
/// the same scene (same machine order). <paramref name="Edits"/> perturb the one main run.</summary>
public sealed record VesselSegmentQuery(
    IReadOnlyList<VesselLaneRef>? QueriedLanes = null,
    bool RequireTiming = false,
    bool RequireQuantity = false,
    IReadOnlyList<VesselTimedEdit>? Edits = null,
    IReadOnlyList<VesselTimedEdit>? MarginalEdits = null,
    IReadOnlyList<VesselAssembly>? Alternatives = null,
    int Horizon = 8,
    int MaxCovers = 8);

public enum VesselCoverStatus
{
    Established,
    Violated,
    NotEstablished,
    NoContract
}

/// <summary>A cover kept in the segmentation, with its status, evidence, zoom triggers,
/// and exact reopened boundary/contested <paramref name="Seams"/>.</summary>
public sealed record VesselSelectedCover(
    int Cover,
    VesselCoverStatus Status,
    VesselPhaseEvidence? Phase,
    VesselExpectationEvidence? Expectation,
    IReadOnlyList<VesselZoomTrigger> Triggers,
    bool Reopened,
    IReadOnlyList<VesselSlotRef> Seams);

public enum VesselResidualReason
{
    UncoveredActivity,
    UncoveredPassage,
    UnattributedWorldRefusal
}

/// <summary>Activity no cleanly established selected cover accounts for: an owned cell whose
/// count changed, an active pipe with accepted flow outside established covers, or an
/// unattributed world refusal.</summary>
public sealed record VesselResidual(
    int Machine,
    VesselRef? Lane,
    int? Pipe,
    IReadOnlyList<int> ChangingTicks,
    VesselResidualReason Reason,
    string? Detail);

public sealed record VesselSegmentResult(
    IReadOnlyList<VesselSelectedCover> Selected,
    IReadOnlyList<int> EclipsedCovers,
    IReadOnlyList<int> ReopenedCovers,
    IReadOnlyList<VesselZoomTrigger> ZoomTriggers,
    IReadOnlyList<VesselResidual> Residuals,
    int Horizon,
    uint Revision,
    string? Refusal,
    string Scope);

/// <summary>Stage 3: selective segmentation over one recorded run (honest retained recording,
/// never time-traveling), with question-relative eclipsing, the six zoom triggers, exact
/// reopened seams, and explicit unexplained residuals.</summary>
public static class VesselSegment
{
    public const int CoverCap = 8;
    public const int HorizonCap = 24;

    public static VesselSegmentResult Segment(VesselAssembly assembly, IReadOnlyList<VesselFrameCover> covers, VesselSegmentQuery query)
    {
        VesselSegmentResult Refuse(string why) => new([], [], [], [], [], query.Horizon, 0, why, "refused");
        if (query.MaxCovers < 1 || query.MaxCovers > CoverCap)
            return Refuse($"MaxCovers {query.MaxCovers} outside [1, {CoverCap}]");
        if (covers.Count > query.MaxCovers)
            return Refuse($"{covers.Count} covers exceed MaxCovers {query.MaxCovers}");
        if (query.Horizon < 1 || query.Horizon > HorizonCap)
            return Refuse($"horizon {query.Horizon} outside [1, {HorizonCap}]");
        for (var ci = 0; ci < covers.Count; ci++)
        {
            if (covers[ci].PartPath.Count > 0 && VesselOperators.Range(assembly, covers[ci].PartPath) is null)
                return Refuse($"cover {ci}: part path does not exist");
            if ((covers[ci].Children ?? []).Any(k => k < 0 || k >= covers.Count || k == ci))
                return Refuse($"cover {ci}: a child index is out of range");
        }
        if (HasChildCycle(covers))
            return Refuse("cover child hierarchy contains a cycle");

        // Build one master projection: cover lanes + cover passages + every owned cell + every pipe (for residuals & pressure).
        var ms = assembly.Machines;
        var lanes = new List<VesselLaneRef>();
        var passages = new List<VesselPassageAddress>();
        int LaneSlot(VesselLaneRef l)
        {
            var i = lanes.IndexOf(l);
            if (i >= 0) return i;
            lanes.Add(l);
            return lanes.Count - 1;
        }
        int PassageSlot(VesselPassageAddress p)
        {
            var i = passages.IndexOf(p);
            if (i >= 0) return i;
            passages.Add(p);
            return passages.Count - 1;
        }

        var coverLaneSlots = covers.Select(c => c.CoveredLanes.Select(LaneSlot).ToList()).ToList();
        var coverPassageSlots = covers.Select(c => (c.Passages ?? []).Select(PassageSlot).ToList()).ToList();

        var cellSlots = new List<(int Machine, int Cell, int Slot)>();
        var pipeSlots = new List<(int Machine, int Pipe, int Slot)>();
        var pressureSlots = new List<(int Machine, int Slot)>();
        for (var mi = 0; mi < ms.Count; mi++)
        {
            var m = ms[mi];
            for (var c = 0; c < m.Cap.Count; c++)
            {
                if (m.Cap[c] is not null && !m.Proxy.ContainsKey(c))
                    cellSlots.Add((mi, c, LaneSlot(new VesselLaneRef(mi, new VesselRef(VesselRefKind.Cell, c)))));
            }
            for (var p = 0; p < m.Pipes.Count; p++)
                pipeSlots.Add((mi, p, PassageSlot(new VesselPassageAddress(mi, p))));
            for (var li = 0; li < m.Marks.Count; li++)
            {
                if (m.Marks[li].Atom is { Length: > 1 } atom && atom[0] == 'b')
                    pressureSlots.Add((mi, LaneSlot(new VesselLaneRef(mi, new VesselRef(VesselRefKind.Landmark, li)))));
            }
        }

        var masterProj = new VesselProjection(lanes, passages);
        var edits = query.Edits ?? [];
        var trace = VesselProject.Record(ms, masterProj, query.Horizon, edits);
        if (trace.Refusal is not null)
            return Refuse("the run was refused: " + trace.Refusal);

        // Optional single-pass recordings for marginal probe and alternatives (never inside the per-cover loop).
        VesselProjectedTrace? marginalTrace = query.MarginalEdits is { Count: > 0 } marginal
            ? VesselProject.Record(ms, masterProj, query.Horizon, [.. edits, .. marginal])
            : null;
        var altTraces = new List<VesselProjectedTrace?>(query.Alternatives?.Count ?? 0);
        if (query.Alternatives is { Count: > 0 } alts)
        {
            foreach (var alt in alts)
            {
                altTraces.Add(alt.Machines.Count == ms.Count
                    ? VesselProject.Record(alt.Machines, masterProj, query.Horizon, edits)
                    : null);
            }
        }

        // Evaluate every cover on its slice of the one master recording.
        var status = new VesselCoverStatus[covers.Count];
        var phase = new VesselPhaseEvidence?[covers.Count];
        var expect = new VesselExpectationEvidence?[covers.Count];
        for (var ci = 0; ci < covers.Count; ci++)
            (status[ci], phase[ci], expect[ci]) = Evaluate(covers[ci], Slice(trace, coverLaneSlots[ci], coverPassageSlots[ci]));

        // Footprints (machine sets) and exact seam geometry (from bindings, never message text).
        var footprint = covers.Select(c =>
        {
            var set = new HashSet<int>(c.CoveredLanes.Select(l => l.Machine));
            if (c.PartPath.Count > 0 && VesselOperators.Range(assembly, c.PartPath) is { } r)
                for (var mi = r.Start; mi < r.Start + r.Count; mi++) set.Add(mi);
            return set;
        }).ToList();
        for (var pass = 0; pass < covers.Count; pass++)
            for (var ci = 0; ci < covers.Count; ci++)
                foreach (var k in covers[ci].Children ?? [])
                    footprint[ci].UnionWith(footprint[k]);

        var boundSeams = BoundSeams(ms);
        var contestedGroups = ContestedSeamGroups(ms, boundSeams);
        var pressureMachines = DetectPressureMachines(trace, pressureSlots);

        // Detect overlap disagreement between sibling covers sharing a lane (for CompetingBindingsDisagree).
        var overlapDisagrees = new bool[covers.Count];
        var childSet = new HashSet<int>(covers.SelectMany(c => c.Children ?? []));
        for (var a = 0; a < covers.Count; a++)
        {
            for (var b = a + 1; b < covers.Count; b++)
            {
                if ((covers[a].Children ?? []).Contains(b) || (covers[b].Children ?? []).Contains(a))
                    continue;
                if (status[a] == VesselCoverStatus.NoContract || status[b] == VesselCoverStatus.NoContract)
                    continue;
                if (status[a] == status[b])
                    continue;
                if (covers[a].CoveredLanes.Any(l => covers[b].CoveredLanes.Contains(l)))
                {
                    overlapDisagrees[a] = true;
                    overlapDisagrees[b] = true;
                }
            }
        }

        // Zoom triggers & exact reopened seam lists per cover.
        var triggers = new List<VesselZoomTrigger>[covers.Count];
        var coverSeams = new List<VesselSlotRef>[covers.Count];
        var accountedContestGroups = new HashSet<int>();

        for (var ci = 0; ci < covers.Count; ci++)
        {
            var t = new List<VesselZoomTrigger>();
            var fp = footprint[ci];
            var boundarySeams = boundSeams
                .Where(s => fp.Contains(s.Slot.Machine) != fp.Contains(s.Peer))
                .Select(s => s.Slot)
                .Distinct()
                .ToList();

            var touchingContestSeams = new List<VesselSlotRef>();
            if (trace.WorldRefusals.Count > 0)
            {
                for (var gi = 0; gi < contestedGroups.Count; gi++)
                {
                    var grp = contestedGroups[gi];
                    if (grp.OwnerMachine >= 0 && fp.Contains(grp.OwnerMachine) || grp.Takers.Any(s => fp.Contains(s.Machine)))
                    {
                        touchingContestSeams.AddRange(grp.Takers);
                        accountedContestGroups.Add(gi);
                    }
                }
            }
            touchingContestSeams = [.. touchingContestSeams.Distinct()];

            var cause = phase[ci]?.Cause;
            var ecause = expect[ci]?.Cause;

            // 1. UndecidedCoarseJoin
            if (status[ci] == VesselCoverStatus.NotEstablished &&
                (cause is VesselPhaseCause.Unresolved || ecause is VesselExpectationCause.Unknown or VesselExpectationCause.OpenSlot))
                t.Add(VesselZoomTrigger.UndecidedCoarseJoin);

            // 2. MarginalFit (explicit marginal probe OR exact-deadline course fit)
            var isMarginal = false;
            if (marginalTrace is { Refusal: null } mt &&
                Evaluate(covers[ci], Slice(mt, coverLaneSlots[ci], coverPassageSlots[ci])).Status != status[ci])
                isMarginal = true;
            if (covers[ci].Expectation is { ReachBy: { } deadline } &&
                expect[ci] is { Verdict: VesselExpectationVerdict.Conforming, FirstConformanceTick: { } conf } &&
                conf == deadline)
                isMarginal = true;
            if (isMarginal)
                t.Add(VesselZoomTrigger.MarginalFit);

            // 3. ContentionOrRefusal (contested seam, violated contract, explicit refusal, or backpressured Horizon/Deadline block — NOT zero-pressure abandonment)
            var hasBackpressure = fp.Any(pressureMachines.Contains);
            var blockedAtHorizon =
                ((status[ci] == VesselCoverStatus.NotEstablished && cause is VesselPhaseCause.Horizon)
                 || (status[ci] == VesselCoverStatus.Violated && ecause is VesselExpectationCause.DeadlineMissed))
                && hasBackpressure;
            var contractViolation = status[ci] == VesselCoverStatus.Violated && ecause is not VesselExpectationCause.DeadlineMissed;
            if (touchingContestSeams.Count > 0 || contractViolation ||
                (status[ci] == VesselCoverStatus.NotEstablished && (cause is VesselPhaseCause.Refusal || ecause is VesselExpectationCause.Refusal)) ||
                blockedAtHorizon)
                t.Add(VesselZoomTrigger.ContentionOrRefusal);

            // 4. MidEpisodePerturbation
            var occurred = phase[ci]?.Tick ?? expect[ci]?.FirstConformanceTick;
            if (edits.Any(e => e.AtTick > 0 && fp.Contains(e.MachineIndex) &&
                               (status[ci] != VesselCoverStatus.Established || occurred is null || e.AtTick <= occurred)))
                t.Add(VesselZoomTrigger.MidEpisodePerturbation);

            // 5. TimingOrQuantityQuery
            if (query.RequireTiming || query.RequireQuantity)
                t.Add(VesselZoomTrigger.TimingOrQuantityQuery);

            // 6. CompetingBindingsDisagree (alternatives OR disagreeing overlapping covers)
            var competing = overlapDisagrees[ci];
            if (!competing && altTraces.Count > 0)
            {
                foreach (var other in altTraces)
                {
                    if (other is null || other.Refusal is not null ||
                        Evaluate(covers[ci], Slice(other, coverLaneSlots[ci], coverPassageSlots[ci])).Status != status[ci])
                    {
                        competing = true;
                        break;
                    }
                }
            }
            if (competing)
                t.Add(VesselZoomTrigger.CompetingBindingsDisagree);

            triggers[ci] = t;
            coverSeams[ci] = touchingContestSeams.Count > 0 ? touchingContestSeams : boundarySeams;
        }

        // Eclipse or reopen children, question-relatively (a reopening parent always wins over an eclipsing one).
        var eclipsed = new SortedSet<int>();
        var reopened = new SortedSet<int>();
        var queried = query.QueriedLanes ?? [];
        for (var ci = 0; ci < covers.Count; ci++)
        {
            foreach (var k in covers[ci].Children ?? [])
            {
                var clean = status[ci] == VesselCoverStatus.Established && triggers[ci].Count == 0;
                var losesEvidence = queried.Any(l => covers[k].CoveredLanes.Contains(l) && !covers[ci].CoveredLanes.Contains(l));
                if (clean && !losesEvidence)
                    eclipsed.Add(k);
                else
                    reopened.Add(k);
            }
        }
        eclipsed.ExceptWith(reopened);

        var selected = new List<VesselSelectedCover>();
        for (var ci = 0; ci < covers.Count; ci++)
        {
            if (eclipsed.Contains(ci))
                continue;
            var isReopened = reopened.Contains(ci);
            var seams = isReopened || triggers[ci].Contains(VesselZoomTrigger.ContentionOrRefusal) ? coverSeams[ci] : (IReadOnlyList<VesselSlotRef>)[];
            selected.Add(new VesselSelectedCover(ci, status[ci], phase[ci], expect[ci], triggers[ci], isReopened, seams));
        }

        // Residuals: lane-level & passage-level activity outside established (or contractless) selected covers,
        // plus unattributed world refusals. Explicit PartPath ranges credit their whole part; lane-only
        // covers credit only the cells and pipes they actually observe (so same-machine disconnected activity
        // still surfaces as a residual).
        var explainedPartMachines = new HashSet<int>();
        var explainedCells = new HashSet<(int Machine, int Cell)>();
        var explainedPipes = new HashSet<(int Machine, int Pipe)>();
        void CreditCover(int ci)
        {
            var c = covers[ci];
            if (c.PartPath.Count > 0 && VesselOperators.Range(assembly, c.PartPath) is { } rng)
                for (var mi = rng.Start; mi < rng.Start + rng.Count; mi++) explainedPartMachines.Add(mi);
            foreach (var l in c.CoveredLanes)
                CreditLane(ms, l, explainedCells, explainedPipes);
            foreach (var p in c.Passages ?? [])
            {
                explainedPipes.Add((p.Machine, p.Pipe));
                if (p.Machine >= 0 && p.Machine < ms.Count && p.Pipe >= 0 && p.Pipe < ms[p.Machine].Pipes.Count)
                {
                    var pipe = ms[p.Machine].Pipes[p.Pipe];
                    explainedCells.Add((p.Machine, pipe.A));
                    explainedCells.Add((p.Machine, pipe.B));
                }
            }
            foreach (var k in c.Children ?? [])
                if (eclipsed.Contains(k)) CreditCover(k);
        }
        foreach (var s in selected)
        {
            if (s.Status is not (VesselCoverStatus.Established or VesselCoverStatus.NoContract))
                continue;
            CreditCover(s.Cover);
        }

        var residuals = new List<VesselResidual>();
        foreach (var (mi, cell, slot) in cellSlots)
        {
            if (explainedPartMachines.Contains(mi) || explainedCells.Contains((mi, cell)))
                continue;
            var ticks = new List<int>();
            for (var t = 1; t < trace.Rows.Count; t++)
            {
                if (trace.Rows[t][slot] != trace.Rows[t - 1][slot])
                    ticks.Add(t);
            }
            if (ticks.Count > 0)
                residuals.Add(new VesselResidual(mi, new VesselRef(VesselRefKind.Cell, cell), null, ticks, VesselResidualReason.UncoveredActivity, null));
        }
        foreach (var (mi, pipe, pslot) in pipeSlots)
        {
            if (explainedPartMachines.Contains(mi) || explainedPipes.Contains((mi, pipe)))
                continue;
            var p = ms[mi].Pipes[pipe];
            if (explainedCells.Contains((mi, p.A)) && explainedCells.Contains((mi, p.B)))
                continue;
            // Only emit a passage residual when no cell residual already flagged this machine.
            if (residuals.Any(r => r.Machine == mi && r.Reason == VesselResidualReason.UncoveredActivity))
                continue;
            var ticks = new List<int>();
            for (var t = 1; t < trace.PassageSamples.Count; t++)
            {
                if (trace.PassageSamples[t][pslot].Flow != 0)
                    ticks.Add(t);
            }
            if (ticks.Count > 0)
                residuals.Add(new VesselResidual(mi, null, pipe, ticks, VesselResidualReason.UncoveredPassage, null));
        }

        var refusalAccounted = trace.WorldRefusals.Count > 0 &&
            (accountedContestGroups.Count == contestedGroups.Count && contestedGroups.Count > 0
             || selected.Any(s => s.Triggers.Contains(VesselZoomTrigger.ContentionOrRefusal) && contestedGroups.Count == 0));
        if (!refusalAccounted)
        {
            foreach (var w in trace.WorldRefusals)
                residuals.Add(new VesselResidual(-1, null, null, [], VesselResidualReason.UnattributedWorldRefusal, w));
        }

        var all = new SortedSet<VesselZoomTrigger>(selected.SelectMany(s => s.Triggers));
        var extra = (marginalTrace is not null ? ", +1 marginal probe" : "") +
                    (altTraces.Count > 0 ? $", +{altTraces.Count} alternative binding(s)" : "");
        return new VesselSegmentResult(selected, [.. eclipsed], [.. reopened], [.. all], residuals, query.Horizon, trace.Revision, null,
            $"{covers.Count} cover(s), {selected.Count} selected, horizon {query.Horizon}{extra}: this recorded run only");
    }

    private static void CreditLane(
        IReadOnlyList<VesselMachine> ms,
        VesselLaneRef lane,
        HashSet<(int Machine, int Cell)> cells,
        HashSet<(int Machine, int Pipe)> pipes)
    {
        if (lane.Machine < 0 || lane.Machine >= ms.Count)
            return;
        var m = ms[lane.Machine];
        void CreditAtom(string? atom)
        {
            if (atom is null || !VesselText.TryParseAtom(atom, out var kind, out var idx))
                return;
            if (kind == 'n' && idx < m.Cap.Count)
                cells.Add((lane.Machine, idx));
            else if (kind is 't' or 'f' or 'b' or 'd' && idx < m.Pipes.Count)
            {
                pipes.Add((lane.Machine, idx));
                cells.Add((lane.Machine, m.Pipes[idx].A));
                cells.Add((lane.Machine, m.Pipes[idx].B));
            }
        }
        switch (lane.Ref.Kind)
        {
            case VesselRefKind.Cell:
                cells.Add((lane.Machine, lane.Ref.Index));
                break;
            case VesselRefKind.Landmark when lane.Ref.Index >= 0 && lane.Ref.Index < m.Marks.Count:
                var mk = m.Marks[lane.Ref.Index];
                CreditAtom(mk.Atom);
                CreditAtom(mk.MarkAtom);
                if (mk.PathCell is { } pc) cells.Add((lane.Machine, pc));
                break;
            case VesselRefKind.Goal when lane.Ref.Index >= 0 && lane.Ref.Index < m.Goals.Count:
                CreditLane(ms, new VesselLaneRef(lane.Machine, m.Goals[lane.Ref.Index].Ref), cells, pipes);
                break;
        }
    }

    private sealed record BoundSeam(VesselSlotRef Slot, int Peer, int Lane);
    private sealed record ContestedGroup(int OwnerMachine, int OwnerCell, IReadOnlyList<VesselSlotRef> Takers);

    private static List<BoundSeam> BoundSeams(IReadOnlyList<VesselMachine> ms)
    {
        var list = new List<BoundSeam>();
        for (var mi = 0; mi < ms.Count; mi++)
        {
            var m = ms[mi];
            foreach (var (cell, ep) in m.Proxy)
            {
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < ms.Count)
                    list.Add(new BoundSeam(new VesselSlotRef(mi, VesselSlotKind.Proxy, cell), ep.Peer, ep.Lane));
            }
            for (var j = 0; j < m.Sockets.Count; j++)
            {
                var ep = m.Sockets[j];
                if (!ep.Formal && ep.Peer >= 0 && ep.Peer < ms.Count)
                    list.Add(new BoundSeam(new VesselSlotRef(mi, VesselSlotKind.Socket, j), ep.Peer, ep.Lane));
            }
        }
        return list;
    }

    private static List<ContestedGroup> ContestedSeamGroups(IReadOnlyList<VesselMachine> ms, IReadOnlyList<BoundSeam> seams)
    {
        var byOwner = new Dictionary<(int Machine, int Cell), List<VesselSlotRef>>();
        foreach (var s in seams)
        {
            if (s.Slot.Kind != VesselSlotKind.Proxy || s.Peer == s.Slot.Machine)
                continue;
            var peer = ms[s.Peer];
            if (s.Lane < 0 || s.Lane >= peer.Port.Count || peer.Port[s.Lane].Kind != VesselRefKind.Cell)
                continue;
            var ownerCell = peer.Port[s.Lane].Index;
            if (peer.Proxy.ContainsKey(ownerCell))
                continue;
            if (!ms[s.Slot.Machine].Pipes.Any(p => p.A == s.Slot.Slot || p.B == s.Slot.Slot))
                continue;
            var key = (s.Peer, ownerCell);
            if (!byOwner.TryGetValue(key, out var list))
                byOwner[key] = list = [];
            list.Add(s.Slot);
        }
        return [.. byOwner
            .Where(kv => kv.Value.Select(v => v.Machine).Distinct().Skip(1).Any())
            .Select(kv => new ContestedGroup(kv.Key.Machine, kv.Key.Cell, kv.Value))];
    }

    private static HashSet<int> DetectPressureMachines(VesselProjectedTrace trace, IReadOnlyList<(int Machine, int Slot)> pressureSlots)
    {
        var plus = VesselWords.Bit(VesselWords.After);
        var set = new HashSet<int>();
        foreach (var (mi, slot) in pressureSlots)
        {
            for (var t = 0; t < trace.Rows.Count; t++)
            {
                var v = trace.Rows[t][slot];
                if (!v.Open && !v.Value.IsCell && v.Value.Value != 0 && (v.Value.Value & ~plus) == 0)
                {
                    set.Add(mi);
                    break;
                }
            }
        }
        return set;
    }

    private static bool HasChildCycle(IReadOnlyList<VesselFrameCover> covers)
    {
        var state = new int[covers.Count]; // 0 = unvisited, 1 = visiting, 2 = done
        bool Dfs(int u)
        {
            state[u] = 1;
            foreach (var v in covers[u].Children ?? [])
            {
                if (state[v] == 1 || (state[v] == 0 && Dfs(v)))
                    return true;
            }
            state[u] = 2;
            return false;
        }
        for (var i = 0; i < covers.Count; i++)
        {
            if (state[i] == 0 && Dfs(i))
                return true;
        }
        return false;
    }

    private static (VesselCoverStatus Status, VesselPhaseEvidence? Phase, VesselExpectationEvidence? Expectation) Evaluate(VesselFrameCover c, VesselProjectedTrace slice)
    {
        if (c.Phase is { } pc)
        {
            var e = VesselPhase.Check(pc, slice);
            return (e.Verdict switch
            {
                VesselPhaseVerdict.Established => VesselCoverStatus.Established,
                VesselPhaseVerdict.Violated => VesselCoverStatus.Violated,
                _ => VesselCoverStatus.NotEstablished
            }, e, null);
        }
        if (c.Expectation is { } ec)
        {
            var e = VesselExpectation.Evaluate(ec, slice);
            return (e.Verdict switch
            {
                VesselExpectationVerdict.Conforming => VesselCoverStatus.Established,
                VesselExpectationVerdict.Deviating => VesselCoverStatus.Violated,
                _ => VesselCoverStatus.NotEstablished
            }, null, e);
        }
        return (VesselCoverStatus.NoContract, null, null);
    }

    /// <summary>The columns (and optional passage samples) of one recording selected for one
    /// cover, as a trace of its own (same run, same revision).</summary>
    private static VesselProjectedTrace Slice(VesselProjectedTrace t, IReadOnlyList<int> laneSlots, IReadOnlyList<int> passageSlots) =>
        t with
        {
            Projection = new VesselProjection(
                [.. laneSlots.Select(s => t.Projection.Lanes[s])],
                passageSlots.Count > 0 ? [.. passageSlots.Select(p => t.Projection.Passages![p])] : null),
            LaneMeta = [.. laneSlots.Select(s => t.LaneMeta[s])],
            Rows = [.. t.Rows.Select(r => (IReadOnlyList<VesselProjectedValue>)[.. laneSlots.Select(s => r[s])])],
            Jumped = [.. t.Jumped.Select(r => (IReadOnlyList<bool>)[.. laneSlots.Select(s => r[s])])],
            PassageSamples = passageSlots.Count > 0
                ? [.. t.PassageSamples.Select(r => (IReadOnlyList<VesselPassageSample>)[.. passageSlots.Select(p => r[p])])]
                : []
        };
}
