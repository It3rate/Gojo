using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Base record for the 3 parametric, English-free typed role atoms (Vote 6B).</summary>
public abstract record VesselTypedRoleAtom;

/// <summary>Port-to-port selective reachability witness for local kind <paramref name="Kind"/>.</summary>
public sealed record ReachKindAtom(int FromPort, int ToPort, int Kind) : VesselTypedRoleAtom;

/// <summary>Unwanted leakage of local kind <paramref name="Kind"/> out of <paramref name="FromPort"/> into an unintended sink/exterior.</summary>
public sealed record LeakKindAtom(int FromPort, int Kind) : VesselTypedRoleAtom;

/// <summary>Witnessed shared-room clogging: <paramref name="PassKind"/> exits <paramref name="InPort"/>-&gt;<paramref name="OutPort"/>
/// while <paramref name="BlockKind"/> accumulates in the shared room and triggers a witnessed
/// <see cref="VesselTypedPressureKind.RoomTakenByOtherKind"/> contrast against control (never a static missing edge alone!).</summary>
public sealed record SharedRoomClogAtom(int InPort, int OutPort, int PassKind, int BlockKind) : VesselTypedRoleAtom;

/// <summary>One labeled body trial for reverse selectivity S/G induction.</summary>
public sealed record VesselTypedRoleTrial(
    VesselTypedMachine Body,
    IReadOnlyList<int> BodyPortLanes,
    bool Positive,
    VesselTypedPressureTrace? DrivenTrace = null,
    VesselTypedPressureTrace? ControlTrace = null);

/// <summary>Learned selectivity contract: required positive atoms (<see cref="Required"/>) and forbidden atoms (<see cref="Forbidden"/>).</summary>
public sealed record VesselTypedRoleContract(
    bool Consistent,
    IReadOnlyList<VesselTypedRoleAtom> Required,
    IReadOnlyList<VesselTypedRoleAtom> Forbidden)
{
    public bool Matches(IReadOnlySet<VesselTypedRoleAtom> bodyAtoms)
    {
        foreach (var req in Required)
            if (!bodyAtoms.Contains(req)) return false;
        foreach (var forb in Forbidden)
            if (bodyAtoms.Contains(forb)) return false;
        return true;
    }
}

/// <summary>Reverse S/G selectivity induction over the 3 parametric typed role atoms.
/// Discovers e.g. <c>{ReachKind(in, out, #0), ¬ReachKind(in, out, #1), SharedRoomClog(in, out, #0, #1)}</c>
/// with zero English tags and zero false-safe generalization on held-out bodies.</summary>
public static class VesselTypedRoleInduction
{
    /// <summary>Extracts observed parametric role atoms from a typed body's bound ports and optional
    /// driven/control pressure witnesses (Capped at K &lt;= 2 for discovery).</summary>
    public static HashSet<VesselTypedRoleAtom> ExtractAtoms(
        VesselTypedMachine body,
        IReadOnlyList<int> bodyPortLanes,
        VesselTypedPressureTrace? drivenTrace = null,
        VesselTypedPressureTrace? controlTrace = null)
    {
        var atoms = new HashSet<VesselTypedRoleAtom>();
        var m = body.Template;
        var kCount = body.KindCount;
        if (kCount > 2)
            return atoms;

        // Resolve each declared port lane to its local cell index on body
        var portCells = new int[bodyPortLanes.Count];
        for (var pi = 0; pi < bodyPortLanes.Count; pi++)
        {
            var lane = bodyPortLanes[pi];
            if (lane >= 0 && lane < m.Port.Count && m.Port[lane].Kind == VesselRefKind.Cell)
                portCells[pi] = m.Port[lane].Index;
            else
                portCells[pi] = -1;
        }

        // 1. ReachKindAtom(fromPort, toPort, k): directed active pipe reachability permitting kind k
        for (var fp = 0; fp < portCells.Length; fp++)
        {
            if (portCells[fp] < 0) continue;
            for (var k = 0; k < kCount; k++)
            {
                var reachable = ReachableCellsForKind(body, portCells[fp], k);
                for (var tp = 0; tp < portCells.Length; tp++)
                {
                    if (tp == fp || portCells[tp] < 0) continue;
                    if (reachable.Contains(portCells[tp]))
                        atoms.Add(new ReachKindAtom(fp, tp, k));
                }

                // 2. LeakKindAtom(fromPort, k): kind k can reach an exterior '*' cell not mapped to any declared out port
                foreach (var rc in reachable)
                {
                    if (rc != portCells[fp] && m.Cap[rc] is null && !portCells.Contains(rc))
                        atoms.Add(new LeakKindAtom(fp, k));
                }
            }
        }

        // 3. SharedRoomClogAtom(inPort, outPort, passK, blockK): localized strictly to bodyMachineIndex (0),
        // owner cell reachable from portCells[fp], matched per (OwnerMachine, OwnerCell, bk) against controlTrace!
        if (drivenTrace is not null)
        {
            var controlClogs = new HashSet<(int Om, int Oc, int Bk)>();
            if (controlTrace is not null)
            {
                foreach (var cd in controlTrace.Details)
                {
                    if (cd.Kind == VesselTypedPressureKind.RoomTakenByOtherKind
                        && cd.OwnerMachine is int com && cd.OwnerCell is int coc && cd.CompetingKindsMask is int ccm)
                    {
                        for (var k = 0; k < kCount; k++)
                            if (((ccm >> k) & 1) != 0) controlClogs.Add((com, coc, k));
                    }
                }
            }

            foreach (var d in drivenTrace.Details)
            {
                if (d.Kind != VesselTypedPressureKind.RoomTakenByOtherKind
                    || d.OwnerMachine != 0
                    || d.OwnerCell is not int oc
                    || d.CompetingKindsMask is not int compMask)
                {
                    continue;
                }
                for (var fp = 0; fp < portCells.Length; fp++)
                {
                    if (portCells[fp] < 0) continue;
                    for (var tp = 0; tp < portCells.Length; tp++)
                    {
                        if (tp == fp || portCells[tp] < 0) continue;
                        for (var pk = 0; pk < kCount; pk++)
                        {
                            var reachPk = ReachableCellsForKind(body, portCells[fp], pk);
                            if (!reachPk.Contains(oc) || !reachPk.Contains(portCells[tp]))
                                continue;
                            for (var bk = 0; bk < kCount; bk++)
                            {
                                if (bk == pk || ((compMask >> bk) & 1) == 0)
                                    continue;
                                if (controlClogs.Contains((0, oc, bk)))
                                    continue;
                                var reachBk = ReachableCellsForKind(body, portCells[fp], bk);
                                if (reachBk.Contains(oc) && !reachBk.Contains(portCells[tp]))
                                    atoms.Add(new SharedRoomClogAtom(fp, tp, pk, bk));
                            }
                        }
                    }
                }
            }
        }

        return atoms;
    }

    /// <summary>Induces a consistent conjunction of required positive atoms and forbidden negative atoms
    /// separating all positive trials from all negative trials.</summary>
    public static VesselTypedRoleContract Induce(IReadOnlyList<VesselTypedRoleTrial> trials)
    {
        var posSets = new List<HashSet<VesselTypedRoleAtom>>();
        var negSets = new List<HashSet<VesselTypedRoleAtom>>();
        var universe = new HashSet<VesselTypedRoleAtom>();

        foreach (var tr in trials)
        {
            var set = ExtractAtoms(tr.Body, tr.BodyPortLanes, tr.DrivenTrace, tr.ControlTrace);
            foreach (var a in set) universe.Add(a);
            if (tr.Positive) posSets.Add(set);
            else negSets.Add(set);
        }

        if (posSets.Count == 0)
            return new VesselTypedRoleContract(false, [], []);

        // Specific boundary S+: atoms present in EVERY positive trial
        var required = new List<VesselTypedRoleAtom>();
        foreach (var atom in universe)
        {
            if (posSets.All(s => s.Contains(atom)))
                required.Add(atom);
        }

        // Forbidden boundary S-: atoms absent in EVERY positive trial AND present in at least one negative trial
        var forbidden = new List<VesselTypedRoleAtom>();
        foreach (var atom in universe)
        {
            if (posSets.All(s => !s.Contains(atom)) && negSets.Any(s => s.Contains(atom)))
                forbidden.Add(atom);
        }

        var contract = new VesselTypedRoleContract(true, required, forbidden);
        // Verify exact separation (zero false positives on negative trials, zero false negatives on positive trials)
        var consistent = posSets.All(contract.Matches) && negSets.All(s => !contract.Matches(s));
        return contract with { Consistent = consistent };
    }

    private static HashSet<int> ReachableCellsForKind(VesselTypedMachine body, int startCell, int kind)
    {
        var m = body.Template;
        var visited = new HashSet<int> { startCell };
        var queue = new Queue<int>();
        queue.Enqueue(startCell);

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                if (!p.Active) continue;
                // Skip pipes permanently blocked by an Open landmark with contradicting static Support
                var permanentlyShut = false;
                foreach (var g in p.Gates)
                {
                    if (g.Ref.Kind == VesselRefKind.Landmark && g.Ref.Index >= 0 && g.Ref.Index < m.Marks.Count
                        && m.Marks[g.Ref.Index].Kind == VesselMarkKind.Open
                        && !VesselWords.Holds(m.Marks[g.Ref.Index].Support, g.Mask, g.Certain))
                    {
                        permanentlyShut = true;
                        break;
                    }
                }
                if (permanentlyShut) continue;
                var mask = pk < body.PipeMask.Count ? body.PipeMask[pk] : body.AllKindsMask;
                if (((mask >> kind) & 1) == 0) continue;

                // Forward edge A -> B (unless Neg with Use == null)
                if ((p.Use is not null || !p.Neg) && p.A == cur && visited.Add(p.B))
                    queue.Enqueue(p.B);
                // Reverse edge B -> A (when Use != null or Neg)
                if ((p.Use is not null || p.Neg) && p.B == cur && visited.Add(p.A))
                    queue.Enqueue(p.A);
            }
        }
        return visited;
    }
}
