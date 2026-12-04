using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Base record for parametric, English-free W-identity behavioral discipline atoms.</summary>
public abstract record VesselIdDisciplineAtom;

/// <summary>Feeding finite ordered parcels <c>[1#k, 2#k]</c> into <paramref name="InPort"/> and draining
/// from <paramref name="OutPort"/> returned those exact tracked parcels in preserved order <c>[1, 2]</c>.</summary>
public sealed record OrderPreservingAtom(int InPort, int OutPort) : VesselIdDisciplineAtom;

/// <summary>Feeding finite ordered parcels <c>[1#k, 2#k]</c> into <paramref name="InPort"/> and draining
/// from <paramref name="OutPort"/> returned those exact tracked parcels in reversed order <c>[2, 1]</c>.</summary>
public sealed record OrderReversingAtom(int InPort, int OutPort) : VesselIdDisciplineAtom;

/// <summary>Feeding finite ordered parcels <c>[1#k, 2#k]</c> into <paramref name="InPort"/> caused both
/// tracked parcels to enter the body, undergo witnessed <c>IdErased</c> erasure, and produce excess
/// anonymous <c>0</c> arrivals at <paramref name="OutPort"/> relative to a feed-cut background control.</summary>
public sealed record IdentityErasingAtom(int InPort, int OutPort) : VesselIdDisciplineAtom;

/// <summary>Witnessed ordered head-of-line blocking localized to body machine <c>0</c> on a pipe proven
/// to carry <paramref name="PassKind"/> to <paramref name="OutPort"/> in a pass-first control, blocked
/// by the probe's <paramref name="BlockKind"/> parcel in the block-first driven trace.</summary>
public sealed record HeadBlockingAtom(int InPort, int OutPort, int PassKind, int BlockKind) : VesselIdDisciplineAtom;

/// <summary>One labeled body trial for reverse S/G discipline induction.</summary>
public sealed record VesselIdDisciplineTrial(
    VesselIdMachine Body,
    IReadOnlyList<int> BodyPortLanes,
    bool Positive);

/// <summary>Detailed atom extraction result with explicit meter-exhaustion and unsupported status.</summary>
public sealed record VesselIdExtractResult(
    HashSet<VesselIdDisciplineAtom> Atoms,
    bool MeterExhausted,
    bool Unsupported);

/// <summary>Learned discipline contract: required positive atoms (<see cref="Required"/>) and
/// forbidden atoms (<see cref="Forbidden"/>). Forces <see cref="Consistent"/> to false if any trial
/// hit meter exhaustion or was unsupported.</summary>
public sealed record VesselIdDisciplineContract(
    bool Consistent,
    IReadOnlyList<VesselIdDisciplineAtom> Required,
    IReadOnlyList<VesselIdDisciplineAtom> Forbidden,
    bool MeterExhausted = false)
{
    public bool Matches(IReadOnlySet<VesselIdDisciplineAtom> bodyAtoms)
    {
        foreach (var req in Required)
            if (!bodyAtoms.Contains(req)) return false;
        foreach (var forb in Forbidden)
            if (bodyAtoms.Contains(forb)) return false;
        return true;
    }
}

/// <summary>Reverse S/G behavioral discipline discovery for W-identity bodies (works on K = 1..4!).
/// Uses finite <c>Fifo</c> driver cells seeded with explicit positive parcels (load-then-drain),
/// feed-cut background controls so pre-loaded anonymous stock is never misattributed to erasure,
/// and pass-kind-first controls so disconnected blocked branches are never misattributed to <c>OutPort</c>.</summary>
public static class VesselIdDiscovery
{
    public const int DefaultProbeTicks = 10;

    /// <summary>Convenience wrapper returning the extracted atom set (use <see cref="ExtractAtomsWithStatus"/>
    /// to inspect <c>MeterExhausted</c> / <c>Unsupported</c> explicitly).</summary>
    public static HashSet<VesselIdDisciplineAtom> ExtractAtoms(
        VesselIdMachine body,
        IReadOnlyList<int> bodyPortLanes,
        int ticks = DefaultProbeTicks,
        IVesselReplayMeter? meter = null) =>
        ExtractAtomsWithStatus(body, bodyPortLanes, ticks, meter).Atoms;

    /// <summary>Probes every ordered port pair <c>(inPort, outPort)</c> of <paramref name="body"/>
    /// (including <c>(0, 0)</c> when a single port lane is declared) to extract witnessed discipline atoms.</summary>
    public static VesselIdExtractResult ExtractAtomsWithStatus(
        VesselIdMachine body,
        IReadOnlyList<int> bodyPortLanes,
        int ticks = DefaultProbeTicks,
        IVesselReplayMeter? meter = null)
    {
        var atoms = new HashSet<VesselIdDisciplineAtom>();
        var m = body.Typed.Template;
        var kCount = body.Typed.KindCount;
        if (kCount < 1 || kCount > VesselTypedLimits.MaxKinds || bodyPortLanes.Count == 0)
            return new VesselIdExtractResult(atoms, false, Unsupported: true);

        var portCells = new int[bodyPortLanes.Count];
        for (var pi = 0; pi < bodyPortLanes.Count; pi++)
        {
            var lane = bodyPortLanes[pi];
            if (lane >= 0 && lane < m.Port.Count && m.Port[lane].Kind == VesselRefKind.Cell)
                portCells[pi] = m.Port[lane].Index;
            else
                portCells[pi] = -1;
        }

        var pairs = new List<(int InIdx, int OutIdx)>();
        if (bodyPortLanes.Count == 1)
        {
            if (portCells[0] >= 0) pairs.Add((0, 0));
        }
        else
        {
            for (var fp = 0; fp < portCells.Length; fp++)
            {
                if (portCells[fp] < 0) continue;
                for (var tp = 0; tp < portCells.Length; tp++)
                {
                    if (tp == fp || portCells[tp] < 0) continue;
                    pairs.Add((fp, tp));
                }
            }
        }

        var meterExhausted = false;
        foreach (var (fp, tp) in pairs)
        {
            if (!ProbeOrderPair(body, bodyPortLanes[fp], bodyPortLanes[tp], fp, tp, portCells[fp], portCells[tp], ticks, meter, atoms))
            {
                meterExhausted = true;
                break;
            }
            if (kCount >= 2)
            {
                for (var pk = 0; pk < kCount && !meterExhausted; pk++)
                {
                    for (var bk = 0; bk < kCount && !meterExhausted; bk++)
                    {
                        if (bk == pk) continue;
                        if (!ProbeHeadBlocking(body, bodyPortLanes[fp], bodyPortLanes[tp], fp, tp, portCells[fp], portCells[tp], pk, bk, ticks, meter, atoms))
                            meterExhausted = true;
                    }
                }
            }
        }

        return new VesselIdExtractResult(atoms, meterExhausted, Unsupported: false);
    }

    /// <summary>Induces a consistent conjunction of required positive atoms and forbidden negative atoms
    /// separating all positive trials from all negative trials. Returns <c>Consistent = false</c> if any
    /// trial hits meter exhaustion or is unsupported (Audit Agy H4 / Codex M4).</summary>
    public static VesselIdDisciplineContract Induce(
        IReadOnlyList<VesselIdDisciplineTrial> trials,
        int ticks = DefaultProbeTicks,
        IVesselReplayMeter? meter = null)
    {
        var posSets = new List<HashSet<VesselIdDisciplineAtom>>();
        var negSets = new List<HashSet<VesselIdDisciplineAtom>>();
        var universe = new HashSet<VesselIdDisciplineAtom>();

        foreach (var tr in trials)
        {
            var res = ExtractAtomsWithStatus(tr.Body, tr.BodyPortLanes, ticks, meter);
            if (res.MeterExhausted || res.Unsupported)
                return new VesselIdDisciplineContract(false, [], [], MeterExhausted: res.MeterExhausted);
            foreach (var a in res.Atoms) universe.Add(a);
            if (tr.Positive) posSets.Add(res.Atoms);
            else negSets.Add(res.Atoms);
        }

        if (posSets.Count == 0)
            return new VesselIdDisciplineContract(false, [], []);

        var required = new List<VesselIdDisciplineAtom>();
        foreach (var atom in universe)
            if (posSets.All(s => s.Contains(atom)))
                required.Add(atom);

        var forbidden = new List<VesselIdDisciplineAtom>();
        foreach (var atom in universe)
            if (posSets.All(s => !s.Contains(atom)) && negSets.Any(s => s.Contains(atom)))
                forbidden.Add(atom);

        var contract = new VesselIdDisciplineContract(true, required, forbidden);
        var consistent = posSets.All(contract.Matches) && negSets.All(s => !contract.Matches(s));
        return contract with { Consistent = consistent };
    }

    private static bool IsCleanTrace(VesselIdPressureTrace trace) =>
        trace.IdentityRefusals.Count == 0
        && trace.TypedTrace.StructuralRefusals.Count == 0
        && trace.TypedTrace.CoreTrace.Refusal == VesselTraceRefusalKind.None
        && trace.TypedTrace.CoreTrace.WorldRefusalCount == 0
        && !trace.TypedTrace.QuantumWorkCapped;

    /// <summary>Returns false ONLY when meter reservation failed.</summary>
    private static bool ProbeOrderPair(
        VesselIdMachine body,
        int inLane,
        int outLane,
        int inPortIdx,
        int outPortIdx,
        int inCell,
        int outCell,
        int ticks,
        IVesselReplayMeter? meter,
        HashSet<VesselIdDisciplineAtom> atoms)
    {
        var kCount = body.Typed.KindCount;

        // Audit Agy H4: find the FIRST reachable kind 0..kCount-1 (not hardcoded kind 0!)
        var probeKind = -1;
        var hops = -1;
        for (var k = 0; k < kCount; k++)
        {
            var d = ShortestDistance(body, inCell, outCell, k);
            if (d >= 0) { probeKind = k; hops = d; break; }
        }
        if (probeKind < 0) return true;

        var mHeader = kCount >= 2 ? $"M #{kCount}" : "M";
        var samePort = inLane == outLane;
        var seedStr = kCount >= 2 ? $"[1#{probeKind},2#{probeKind}]" : "[1,2]";
        var driverSrc = samePort
            ? $"T {ticks}\n{mHeader}\nC 4 F {seedStr}\nC 4 F []\nC ?\nP 0-2 1\nP~ 2-1 1\n"
            : $"T {ticks}\n{mHeader}\nC 4 F {seedStr}\nC 4 F []\nC ?\nC ?\nP 0-2 1\nP~ 3-1 1\n";

        var driver = VesselIdText.Parse(driverSrc).Machines[0];
        var bindings = samePort
            ? new List<VesselTypedBinding> { new(1, VesselSlotKind.Proxy, 2, 0, inLane) }
            : new List<VesselTypedBinding>
            {
                new(1, VesselSlotKind.Proxy, 2, 0, inLane),
                new(1, VesselSlotKind.Proxy, 3, 0, outLane)
            };

        var stitched = VesselIdStitch.StitchWithRebase([body.Clone(), driver], bindings);
        if (!stitched.Ok || stitched.OldToNewParcelIds is null) return true;

        var driverMap = stitched.OldToNewParcelIds[1];
        if (!driverMap.TryGetValue(1, out var id1) || !driverMap.TryGetValue(2, out var id2)) return true;

        var openTick = hops + 3;
        var safeTicks = ticks > openTick + 4 ? ticks : openTick + 4;
        if (meter is not null && !meter.TryReserve(1, safeTicks)) return false;

        var edits = new List<VesselTimedEdit> { new(1, openTick, "recruit 1") };
        var trace = VesselIdPressure.Record(stitched.Machines, safeTicks, edits);
        if (!IsCleanTrace(trace)) return true;

        // Audit Codex H4 / Claude M5: require BOTH specific probe seeds to actually enter the body!
        var entered1 = trace.UnitTransfers.Any(u => u.SrcParcelId == id1 && u.SrcOwnerMachine == 1 && u.DstOwnerMachine == 0);
        var entered2 = trace.UnitTransfers.Any(u => u.SrcParcelId == id2 && u.SrcOwnerMachine == 1 && u.DstOwnerMachine == 0);
        if (!entered1 || !entered2) return true;

        // Observe ordered arrival sequence of tracked probe parcels into driver receiver cell 1 (machine 1)
        var arrivedAll = trace.UnitTransfers
            .Where(u => u.DstOwnerMachine == 1 && u.DstOwnerCell == 1)
            .OrderBy(u => u.Tick)
            .ThenBy(u => u.ArrivalOrdinal)
            .Select(u => u.DstParcelId)
            .ToList();

        var trackedArrived = arrivedAll.Where(id => id == id1 || id == id2).ToList();
        if (trackedArrived.Count >= 2)
        {
            if (trackedArrived[0] == id1 && trackedArrived[1] == id2)
                atoms.Add(new OrderPreservingAtom(inPortIdx, outPortIdx));
            else if (trackedArrived[0] == id2 && trackedArrived[1] == id1)
                atoms.Add(new OrderReversingAtom(inPortIdx, outPortIdx));
            return true;
        }

        // Audit Codex H4 / Claude M5: attribute IdentityErasing ONLY when BOTH seeds underwent witnessed IdErased
        // on/into the body AND receiver observed >= 2 anonymous 0 arrivals IN EXCESS of a feed-cut background control!
        var erased1 = trace.UnitTransfers.Any(u => u.SrcParcelId == id1 && u.IdErased);
        var erased2 = trace.UnitTransfers.Any(u => u.SrcParcelId == id2 && u.IdErased);
        var drivenAnonCount = arrivedAll.Count(id => id == 0);
        if (erased1 && erased2 && drivenAnonCount >= 2)
        {
            if (meter is not null && !meter.TryReserve(1, safeTicks)) return false;
            var bgEdits = new List<VesselTimedEdit>
            {
                new(1, 0, "cut 0"),
                new(1, openTick, "recruit 1")
            };
            var bgTrace = VesselIdPressure.Record(stitched.Machines, safeTicks, bgEdits);
            if (!IsCleanTrace(bgTrace)) return true;
            var bgAnonCount = bgTrace.UnitTransfers.Count(u => u.DstOwnerMachine == 1 && u.DstOwnerCell == 1 && u.DstParcelId == 0);
            if (drivenAnonCount - bgAnonCount >= 2)
                atoms.Add(new IdentityErasingAtom(inPortIdx, outPortIdx));
        }

        return true;
    }

    /// <summary>Audit Codex H5 / Agy H4: compares block-first driven trace against a pass-kind-first control
    /// with the SAME drain; requires passK to actually traverse the tested pipe to OutPort in control AND
    /// that exact same pipe to emit HeadBlocked by our probe's blockK parcel in driven!</summary>
    private static bool ProbeHeadBlocking(
        VesselIdMachine body,
        int inLane,
        int outLane,
        int inPortIdx,
        int outPortIdx,
        int inCell,
        int outCell,
        int passK,
        int blockK,
        int ticks,
        IVesselReplayMeter? meter,
        HashSet<VesselIdDisciplineAtom> atoms)
    {
        var kCount = body.Typed.KindCount;
        if (kCount < 2) return true;

        var reachPass = ReachableCells(body, inCell, passK);
        if (!reachPass.Contains(outCell)) return true;

        var samePort = inLane == outLane;
        // Audit Agy H4: on samePort, keep drain pipe inactive (P~) so driver doesn't self-pull blockK before body sees it!
        string BuildDriverSrc(int firstKind, int secondKind) => samePort
            ? $"T {ticks}\nM #{kCount}\nC 4 F [1#{firstKind},2#{secondKind}]\nC 4 F []\nC ?\nP 0-2 1\nP~ 2-1 1\n"
            : $"T {ticks}\nM #{kCount}\nC 4 F [1#{firstKind},2#{secondKind}]\nC 4 F []\nC ?\nC ?\nP 0-2 1\nP 3-1 1\n";

        var bindings = samePort
            ? new List<VesselTypedBinding> { new(1, VesselSlotKind.Proxy, 2, 0, inLane) }
            : new List<VesselTypedBinding>
            {
                new(1, VesselSlotKind.Proxy, 2, 0, inLane),
                new(1, VesselSlotKind.Proxy, 3, 0, outLane)
            };

        var drivenDriver = VesselIdText.Parse(BuildDriverSrc(blockK, passK)).Machines[0];
        var passFirstDriver = VesselIdText.Parse(BuildDriverSrc(passK, blockK)).Machines[0];

        var stitchedDriven = VesselIdStitch.StitchWithRebase([body.Clone(), drivenDriver], bindings);
        var stitchedCtrl = VesselIdStitch.StitchWithRebase([body.Clone(), passFirstDriver], bindings);
        if (!stitchedDriven.Ok || !stitchedCtrl.Ok || stitchedDriven.OldToNewParcelIds is null || stitchedCtrl.OldToNewParcelIds is null)
            return true;

        if (!stitchedDriven.OldToNewParcelIds[1].TryGetValue(1, out var drivenBlockId)) return true;
        if (!stitchedCtrl.OldToNewParcelIds[1].TryGetValue(1, out var ctrlPassId)) return true;

        if (meter is not null && !meter.TryReserve(2, ticks * 2)) return false;

        var drivenTrace = VesselIdPressure.Record(stitchedDriven.Machines, ticks, []);
        var ctrlTrace = VesselIdPressure.Record(stitchedCtrl.Machines, ticks, []);
        if (!IsCleanTrace(drivenTrace) || !IsCleanTrace(ctrlTrace)) return true;

        // Audit Codex H5: verify in pass-first control that ctrlPassId actually reached the receiver (when !samePort)
        // AND collect the exact body pipes that ctrlPassId traversed on its way!
        if (!samePort)
        {
            var ctrlReachedOut = ctrlTrace.UnitTransfers.Any(u =>
                u.DstOwnerMachine == 1 && u.DstOwnerCell == 1 && u.DstParcelId == ctrlPassId);
            if (!ctrlReachedOut) return true;
        }

        var ctrlTraversedBodyPipes = new HashSet<int>();
        foreach (var u in ctrlTrace.UnitTransfers)
        {
            if (u.PipeMachine == 0 && u.SrcParcelId == ctrlPassId)
                ctrlTraversedBodyPipes.Add(u.Pipe);
        }

        // Now confirm the EXACT pipe traversed by passK in control emitted HeadBlocked by drivenBlockId in driven!
        foreach (var dd in drivenTrace.IdentityDetails)
        {
            if (dd.Kind != VesselIdPressureKind.HeadBlocked
                || dd.OwnerMachine != 0
                || dd.Machine != 0
                || dd.Pipe is not int pk
                || dd.BlockingParcelId != drivenBlockId
                || dd.BlockingKind != blockK)
            {
                continue;
            }
            if (!ctrlTraversedBodyPipes.Contains(pk)) continue;

            if (pk >= 0 && pk < body.Typed.PipeMask.Count)
            {
                var pmask = body.Typed.PipeMask[pk];
                if (((pmask >> passK) & 1) != 0 && ((pmask >> blockK) & 1) == 0)
                {
                    atoms.Add(new HeadBlockingAtom(inPortIdx, outPortIdx, passK, blockK));
                    return true;
                }
            }
        }

        return true;
    }

    private static int ShortestDistance(VesselIdMachine body, int startCell, int targetCell, int kind)
    {
        if (startCell == targetCell) return 0;
        var m = body.Typed.Template;
        var dist = new Dictionary<int, int> { [startCell] = 0 };
        var q = new Queue<int>();
        q.Enqueue(startCell);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            var d = dist[cur];
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                if (!p.Active) continue;
                var mask = pk < body.Typed.PipeMask.Count ? body.Typed.PipeMask[pk] : body.Typed.AllKindsMask;
                if (((mask >> kind) & 1) == 0) continue;

                if ((p.Use is not null || !p.Neg) && p.A == cur && !dist.ContainsKey(p.B))
                {
                    if (p.B == targetCell) return d + 1;
                    dist[p.B] = d + 1;
                    q.Enqueue(p.B);
                }
                if ((p.Use is not null || p.Neg) && p.B == cur && !dist.ContainsKey(p.A))
                {
                    if (p.A == targetCell) return d + 1;
                    dist[p.A] = d + 1;
                    q.Enqueue(p.A);
                }
            }
        }
        return -1;
    }

    private static HashSet<int> ReachableCells(VesselIdMachine body, int startCell, int kind)
    {
        var m = body.Typed.Template;
        var visited = new HashSet<int> { startCell };
        var q = new Queue<int>();
        q.Enqueue(startCell);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                if (!p.Active) continue;
                var mask = pk < body.Typed.PipeMask.Count ? body.Typed.PipeMask[pk] : body.Typed.AllKindsMask;
                if (((mask >> kind) & 1) == 0) continue;

                if ((p.Use is not null || !p.Neg) && p.A == cur && visited.Add(p.B))
                    q.Enqueue(p.B);
                if ((p.Use is not null || p.Neg) && p.B == cur && visited.Add(p.A))
                    q.Enqueue(p.A);
            }
        }
        return visited;
    }
}
