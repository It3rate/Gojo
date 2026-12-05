using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>Grammar-level edit class (purely by VESSEL-3 verb, never by domain labels).</summary>
public enum VesselEditClass
{
    Actuate,
    Rewire,
    Fiat
}

/// <summary>Operating regime for path calculation.</summary>
public enum VesselRegime
{
    /// <summary>Operate existing structure over time (Actuate only, at ticks >= 1).</summary>
    Live,

    /// <summary>Rewire initial template before execution (Actuate + Rewire at tick 0).</summary>
    Repair,

    /// <summary>Staged execution and rewiring across ticks 0..horizon (Actuate + Rewire at ticks >= 0, e.g. buried-parcel staging).</summary>
    Staged
}

/// <summary>Structural anchor kind extracted from an unmet goal term or pressure witness.</summary>
public enum VesselAnchorKind
{
    CellInflow,
    CellOutflow,
    PipeEnable,
    PipeDisable,
    PipeCondition,
    FlowOrigin,
    FlowAgency,
    OpenSlot,
    TypedRoomBlocked,
    TypedContamination,
    TypedDelivery,
    HeadBlocked,
    BuriedParcel,
    /// <summary>V5: a carrier (or the hold riding on it) is not inside the wanted region.</summary>
    CarrierNotInRegion,
    /// <summary>V5: an observer's socket view is (or is not) screened against the goal.</summary>
    ViewOccluded,
    /// <summary>V5: a local recipe was held (spare, gate, input, or room).</summary>
    RecipeBlocked
}

/// <summary>One concrete structural anchor that constrains candidate skeleton bindings.</summary>
public sealed record VesselAnchor(
    VesselAnchorKind Kind,
    int Machine,
    int? Cell,
    int? Pipe,
    int? FirstFailTick,
    int? WantMask,
    IReadOnlyList<int> CounterpartOwners,
    IReadOnlyList<int> PipeOwners,
    int CaseIndex = 0,
    int? KindIndex = null,
    int? ParcelId = null,
    int? ClauseIndex = null,
    int? Socket = null,
    int? Recipe = null,
    VesselRecipePressureKind? RecipePressure = null);

/// <summary>One concrete lowered proposal emitted by a binding source.
/// <paramref name="Lens"/> is human diagnostic metadata only and is never read by verification or planning logic.
/// <paramref name="Target"/> is an optional machine-readable peer lane targeted by cross-machine bindings (M2).</summary>
public sealed record VesselSkeletonBinding(
    string Lens,
    VesselEditClass EditClass,
    IReadOnlyList<VesselTimedEdit> Edits,
    int StepWeight = 1,
    VesselLaneRef? Target = null);

/// <summary>M2 seam: supplies bounded candidate bindings for an anchor on a candidate fork.
/// M1 ships <see cref="VesselStaticBindingSource"/>; M2 will add an affordance/provenance source
/// implementing this exact interface without changing the planner or certifier.</summary>
public interface IVesselBindingSource
{
    IEnumerable<VesselSkeletonBinding> Candidates(
        VesselAnchor anchor,
        IReadOnlyList<VesselMachine> postZeroMachines,
        VesselPathCertificate currentCert,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        IReadOnlySet<int>? allowedActors);
}

/// <summary>Grammar-level edit classification and TryEdit-safe lowering helpers.</summary>
public static class VesselSkeletons
{
    public static VesselEditClass ClassifyVerb(string edit)
    {
        if (VesselCertify.IsFiatAction(edit))
            return VesselEditClass.Fiat;
        var eff = VesselEdits.ClassifyEdit(edit);
        if (eff == VesselEditEffect.None)
            return VesselEditClass.Fiat;
        return eff == VesselEditEffect.Actuation
            ? VesselEditClass.Actuate
            : VesselEditClass.Rewire;
    }

    public static bool IsIdempotentEdit(string edit)
    {
        var tokens = edit.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return false;
        return tokens[0] is "cut" or "recruit" or "ungate" or "gate" or "mask" or "width";
    }

    public static bool IsAllowedInRegime(VesselEditClass cls, VesselRegime regime) => regime switch
    {
        VesselRegime.Live => cls == VesselEditClass.Actuate,
        VesselRegime.Repair => cls is VesselEditClass.Actuate or VesselEditClass.Rewire,
        VesselRegime.Staged => cls is VesselEditClass.Actuate or VesselEditClass.Rewire,
        _ => false
    };

    /// <summary>Builds an append-only <c>watch</c> edit preserving every existing port lane index.
    /// Returns <c>(null, existingIndex)</c> if <paramref name="lane"/> is already published on <paramref name="m"/>.</summary>
    public static (string? Edit, int LaneIndex) AppendPortLane(VesselMachine m, VesselRef lane)
    {
        for (var i = 0; i < m.Port.Count; i++)
        {
            if (m.Port[i] == lane)
                return (null, i);
        }
        var tokens = new List<string>(m.Port.Count + 1);
        for (var i = 0; i < m.Port.Count; i++)
            tokens.Add(FormatPortRef(m.Port[i]));
        tokens.Add(FormatPortRef(lane));
        return ("watch " + string.Join(' ', tokens), m.Port.Count);
    }

    public static string FormatPortRef(VesselRef r) => r.Kind switch
    {
        VesselRefKind.Cell => $"c{r.Index}",
        VesselRefKind.Landmark => $"L{r.Index}",
        VesselRefKind.Goal => $"G{r.Index}",
        VesselRefKind.Socket => $"K{r.Index}",
        _ => throw new ArgumentOutOfRangeException(nameof(r))
    };

    /// <summary>Projects a single-machine @0 path onto Core <see cref="VesselDerivation"/> (M2 provenance seam).</summary>
    public static VesselDerivation? ToDerivation(VesselPath path, int machine, string targetLens = "")
    {
        var steps = new List<string>();
        foreach (var st in path.Steps)
        {
            if (st.AtTick != 0 || st.MachineIndex != machine)
                return null;
            steps.Add(st.Edit);
        }
        return new VesselDerivation(targetLens, steps);
    }

    /// <summary>Lowers a TryEdit-safe cross-machine material route into an existing or fresh cell on
    /// <paramref name="ownerMachine"/>: optional fresh cell -> append-only watch -> formal proxy -> retarget/add -> plug.</summary>
    public static VesselSkeletonBinding? BuildCrossMachineRoute(
        IReadOnlyList<VesselMachine> machines,
        int ownerMachine,
        int? ownerCell,
        int actorMachine,
        int? retargetPipe,
        int actorSrcOrDstCell,
        bool pipeTargetsOwnerCell)
    {
        if (ownerMachine == actorMachine)
            return null;
        var owner = machines[ownerMachine];
        var actor = machines[actorMachine];
        var edits = new List<VesselTimedEdit>();

        int targetCell;
        if (ownerCell is int oc)
        {
            targetCell = oc;
        }
        else
        {
            targetCell = owner.Cap.Count;
            edits.Add(new VesselTimedEdit(ownerMachine, 0, "cell 1 0"));
        }

        // Check if actor already proxies (ownerMachine, targetCell) via an existing bound proxy.
        int? existingProxy = null;
        if (ownerCell is not null)
        {
            foreach (var (ci, ep) in actor.Proxy)
            {
                if (!ep.Formal && ep.Peer == ownerMachine && ep.Lane >= 0 && ep.Lane < owner.Port.Count
                    && owner.Port[ep.Lane] == new VesselRef(VesselRefKind.Cell, targetCell))
                {
                    existingProxy = ci;
                    break;
                }
            }
        }

        // Note: an existing bound proxy that has NO pipe touching it is treated by VesselAssemble.TryEdit as a
        // passive reader and cannot be turned into a taker. Reuse existingProxy only if a pipe already touches it.
        var canReuseProxy = existingProxy is int epIdx
            && actor.Pipes.Any(p => p.A == epIdx || p.B == epIdx);

        if (canReuseProxy)
        {
            var pIdx = existingProxy!.Value;
            var a = pipeTargetsOwnerCell ? actorSrcOrDstCell : pIdx;
            var b = pipeTargetsOwnerCell ? pIdx : actorSrcOrDstCell;
            if (a == b)
                return null;
            var edit = retargetPipe is int rp ? $"retarget {rp} {a}-{b}" : $"add {a}-{b} 1";
            edits.Add(new VesselTimedEdit(actorMachine, 0, edit));
            return new VesselSkeletonBinding(
                "S9:route-reuse-proxy", VesselEditClass.Rewire, edits, StepWeight: 1,
                Target: new VesselLaneRef(ownerMachine, new VesselRef(VesselRefKind.Cell, targetCell)));
        }

        // Append-only publication of targetCell on ownerMachine
        var laneRef = new VesselRef(VesselRefKind.Cell, targetCell);
        var (watchEdit, laneIdx) = AppendPortLane(owner, laneRef);
        if (watchEdit is not null)
            edits.Add(new VesselTimedEdit(ownerMachine, 0, watchEdit));

        // TryEdit-safe formal proxy -> wire pipe -> plug seam
        var newProxyCell = actor.Cap.Count;
        var src = pipeTargetsOwnerCell ? actorSrcOrDstCell : newProxyCell;
        var dst = pipeTargetsOwnerCell ? newProxyCell : actorSrcOrDstCell;
        if (src == dst)
            return null;

        edits.Add(new VesselTimedEdit(actorMachine, 0, "cell ?"));
        var wireEdit = retargetPipe is int pipeToRetarget
            ? $"retarget {pipeToRetarget} {src}-{dst}"
            : $"add {src}-{dst} 1";
        edits.Add(new VesselTimedEdit(actorMachine, 0, wireEdit));
        edits.Add(new VesselTimedEdit(actorMachine, 0, $"plug c{newProxyCell} {ownerMachine}.{laneIdx}"));

        return new VesselSkeletonBinding(
            retargetPipe is not null ? "S9+S6:seam-retarget" : "S9+S4:seam-add",
            VesselEditClass.Rewire, edits, StepWeight: 2,
            Target: new VesselLaneRef(ownerMachine, laneRef));
    }

    /// <summary>Lowers a TryEdit-safe cross-machine word gate: optional append-only watch -> socket -> (optional ungate) -> gate.</summary>
    public static VesselSkeletonBinding? BuildCrossMachineWordGate(
        IReadOnlyList<VesselMachine> machines,
        int peerMachine,
        VesselRef peerRef,
        int actorMachine,
        int actorPipe,
        int wantMask,
        bool replaceExisting)
    {
        if (peerMachine == actorMachine || wantMask == 0 || wantMask == VesselWords.AllMask)
            return null;
        var peer = machines[peerMachine];
        var actor = machines[actorMachine];
        var edits = new List<VesselTimedEdit>();

        var (watchEdit, laneIdx) = AppendPortLane(peer, peerRef);
        if (watchEdit is not null)
            edits.Add(new VesselTimedEdit(peerMachine, 0, watchEdit));

        // Reuse existing socket if actor already reads (peerMachine, laneIdx)
        int? existingSock = null;
        for (var j = 0; j < actor.Sockets.Count; j++)
        {
            var s = actor.Sockets[j];
            if (!s.Formal && s.Peer == peerMachine && s.Lane == laneIdx)
            {
                existingSock = j;
                break;
            }
        }

        int sockIdx;
        if (existingSock is int es)
        {
            sockIdx = es;
        }
        else
        {
            sockIdx = actor.Sockets.Count;
            edits.Add(new VesselTimedEdit(actorMachine, 0, $"socket {peerMachine}.{laneIdx}"));
        }

        if (replaceExisting && actor.Pipes[actorPipe].Gates.Count > 0)
            edits.Add(new VesselTimedEdit(actorMachine, 0, $"ungate {actorPipe}"));

        // Transport peer word mask into actor's orientation when peer and actor are opposed.
        var localWant = peer.Orient == actor.Orient ? wantMask : VesselWords.Reorient(wantMask);
        var setText = FormatGateSet(localWant);
        edits.Add(new VesselTimedEdit(actorMachine, 0, $"gate {actorPipe} K{sockIdx}:{setText}"));

        return new VesselSkeletonBinding(
            replaceExisting ? "S10+S8+S7:seam-replace-gate" : "S10+S7:seam-add-gate",
            VesselEditClass.Rewire, edits, StepWeight: replaceExisting ? 3 : 2,
            Target: new VesselLaneRef(peerMachine, peerRef));
    }

    public static string FormatGateSet(int mask)
    {
        var atMask = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);
        if (mask == atMask)
            return "0";
        var ws = VesselWords.Words(mask);
        return string.Join(",", ws.Select(VesselWords.Glyph));
    }
}
