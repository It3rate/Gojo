namespace Gojo.Encoding.Core.Vessel;

/// <summary>Structured, integer-addressed physical pressure or structural skip kind
/// read directly from live <see cref="VesselWorld"/> tables without parsing English text.</summary>
public enum VesselPressureKind
{
    BlockedByRoom,
    RoomShort,
    RoomContested,
    ShortAtSource,
    SourceContested,
    GateClosed,
    StepZeroOrAmbiguous,
    SpareInactive,
    UnboundFormalProxy,
    UnboundFormalSocket,
    SkippedContested,
    SkippedDangling,
    JoinContradiction
}

/// <summary>One pre-tick/post-tick physical pressure or structural blockage witness.</summary>
public readonly record struct VesselPressure(
    int Tick,
    int Machine,
    int? Pipe,
    VesselPressureKind Kind,
    int Amount,
    int? OwnerMachine,
    int? OwnerCell,
    int? StartRoom,
    int? GateIndex,
    VesselRef? GateRef,
    int? GateSupport,
    int? GateWant,
    bool? GateCertain,
    int? RivalMachine,
    int? JoinIndex);

/// <summary>One accepted material crossing resolved to its true owner cells (through proxies)
/// and carrying pipe owner, enabling origin and agency verification without English labels.</summary>
public readonly record struct VesselAcceptedTransfer(
    int Tick,
    int PipeMachine,
    int Pipe,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int DstOwnerMachine,
    int DstOwnerCell,
    int SignedFlow,
    int Amount);

/// <summary>Complete structured pressure and transfer trace from a single non-mutating fork run.
/// On a mid-run refused timed edit, the accepted prefix up to <paramref name="RefusedTick"/> is retained.</summary>
public sealed record VesselPressureTrace(
    IReadOnlyList<VesselPressure> Events,
    IReadOnlyList<VesselAcceptedTransfer> Transfers,
    int Horizon,
    uint WorldRevision,
    VesselTraceRefusalKind Refusal,
    int? RefusedEditIndex,
    int? RefusedTick,
    int WorldRefusalCount,
    int OpenSlotSkipCount,
    int DanglingProxyCellCount)
{
    public IReadOnlyList<VesselTypedAcceptedTransfer> TypedTransfers { get; init; } = [];
    public IReadOnlyList<VesselUnitTransfer> UnitTransfers { get; init; } = [];
    public IReadOnlyList<VesselTypedPressureDetail> TypedDetails { get; init; } = [];
    public IReadOnlyList<VesselIdPressureDetail> IdentityDetails { get; init; } = [];
    public IReadOnlyList<VesselTickSnapshot> Snapshots { get; init; } = [];
    public IReadOnlyList<VesselStructuralRefusal> StructuralRefusals { get; init; } = [];
    public bool QuantumWorkCapped { get; init; }
    internal static readonly IReadOnlyDictionary<int, VesselTickSnapshot> EmptyPreTick =
        new System.Collections.ObjectModel.ReadOnlyDictionary<int, VesselTickSnapshot>(new Dictionary<int, VesselTickSnapshot>());

    /// <summary>V5: sparse pre-tick frames, keyed by tick t &gt;= 1, captured after <c>Apply(t)</c> and before
    /// <c>Tick(t)</c>, present only when at least one edit was applied at that tick. Evidence only.</summary>
    public IReadOnlyDictionary<int, VesselTickSnapshot> PreTickSnapshots { get; init; } = EmptyPreTick;
    /// <summary>V5: every recipe firing, in tick then machine then recipe order.</summary>
    public IReadOnlyList<VesselRecipeFiring> RecipeFirings { get; init; } = [];
    /// <summary>V5: structured recipe pressure witnesses.</summary>
    public IReadOnlyList<VesselRecipeDetail> RecipeDetails { get; init; } = [];
    /// <summary>V5: occluded socket reads (tick 0 is the Init gather).</summary>
    public IReadOnlyList<VesselViewDetail> ViewDetails { get; init; } = [];
}

/// <summary>Read-only structured pressure and accepted-transfer sampler over a cloned
/// <see cref="VesselWorld"/> (unified V3 + V4). Leaves all caller machines untouched and never parses refusal text.</summary>
public static class VesselPressureRead
{
    private readonly record struct PrePipeInfo(
        bool EffectiveActive,
        bool Skipped,
        bool Gated,
        int Step,
        int? SrcGid,
        int? DstGid,
        int? DstStartRoom,
        int SrcEffectiveMask,
        int? FailGateIndex,
        VesselGate? FailGate,
        int? FailGateSupport,
        bool FailGateFormalSocket,
        int? FailRecruitIndex,
        VesselGate? FailRecruitGate,
        int? FailRecruitSupport);

    private readonly record struct RefusalKey(int Kind, int Machine, int Index, int OwnerMachine, int OwnerCell);

    public static VesselPressureTrace Record(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        bool forceGeneral = false)
    {
        var all = edits ?? [];
        var worldRevision = VesselProject.WorldRevisionOf(machines, ticks >= 0 ? ticks : 0, all);

        if (ticks < 0)
        {
            return new VesselPressureTrace(
                [], [], ticks, worldRevision,
                VesselTraceRefusalKind.OutOfHorizon, null, null, 0, 0, 0);
        }

        var copy = machines.Select(m => m.Clone()).ToList();
        var useGeneral = forceGeneral || copy.Any(m => !m.IsPlainV3);

        if (useGeneral)
        {
            var initIssues = VesselMachine.ValidateWorld(copy);
            if (initIssues.Count > 0)
            {
                return new VesselPressureTrace(
                    [], [], ticks, worldRevision,
                    VesselTraceRefusalKind.None, null, null, 0, 0, 0)
                {
                    StructuralRefusals = initIssues
                };
            }
        }

        for (var i = 0; i < all.Count; i++)
        {
            var te = all[i];
            if (te.AtTick < 0 || te.AtTick > ticks)
            {
                return new VesselPressureTrace(
                    [], [], ticks, worldRevision,
                    VesselTraceRefusalKind.OutOfHorizon, i, te.AtTick, 0, 0, 0);
            }
            if (te.MachineIndex < 0 || te.MachineIndex >= copy.Count)
            {
                return new VesselPressureTrace(
                    [], [], ticks, worldRevision,
                    VesselTraceRefusalKind.EditRefused, i, te.AtTick, 0, 0, 0);
            }
        }

        var appliedAtTick = 0;
        int? Apply(int tick)
        {
            appliedAtTick = 0;
            for (var i = 0; i < all.Count; i++)
            {
                var te = all[i];
                if (te.AtTick != tick)
                    continue;
                if (!VesselEdits.TryApply(copy[te.MachineIndex], te.Edit, out _, out _, scope: copy, machineIndex: te.MachineIndex))
                    return i;
                appliedAtTick++;
            }
            return null;
        }

        if (Apply(0) is int bad0)
        {
            return new VesselPressureTrace(
                [], [], ticks, worldRevision,
                VesselTraceRefusalKind.EditRefused, bad0, 0, 0, 0, 0);
        }

        var world = new VesselWorld(copy, forceGeneral);
        world.Init();

        var events = new List<VesselPressure>();
        var transfers = new List<VesselAcceptedTransfer>();
        var typedTransfers = new List<VesselTypedAcceptedTransfer>();
        var unitTransfers = new List<VesselUnitTransfer>();
        var typedDetails = new List<VesselTypedPressureDetail>();
        var idDetails = new List<VesselIdPressureDetail>();
        var snapshots = new List<VesselTickSnapshot>(ticks + 1);
        var seenWorldRefusals = new HashSet<RefusalKey>();
        var seenOpenSkips = new HashSet<RefusalKey>();
        var seenDanglingCells = new HashSet<RefusalKey>();
        var seenStructRefusals = new HashSet<VesselStructuralRefusal>();
        var allStructRefusals = new List<VesselStructuralRefusal>();
        var anyQuantumCapped = false;
        Dictionary<int, VesselTickSnapshot>? preTick = null;
        var recipeFirings = new List<VesselRecipeFiring>();
        var recipeDetails = new List<VesselRecipeDetail>();
        var viewDetails = new List<VesselViewDetail>(world.LastViewDetails);

        snapshots.Add(CaptureSnapshot(0, world, copy));
        CollectSkipEvents(world, 0, events, seenWorldRefusals, seenOpenSkips, seenDanglingCells, seenStructRefusals, allStructRefusals);
        CollectJoinContradictions(copy, 0, events);

        for (var t = 1; t <= ticks; t++)
        {
            if (Apply(t) is int badT)
            {
                return new VesselPressureTrace(
                    events, transfers, ticks, worldRevision,
                    VesselTraceRefusalKind.EditRefused, badT, t,
                    seenWorldRefusals.Count, seenOpenSkips.Count, seenDanglingCells.Count)
                {
                    TypedTransfers = typedTransfers,
                    UnitTransfers = unitTransfers,
                    TypedDetails = typedDetails,
                    IdentityDetails = idDetails,
                    Snapshots = snapshots,
                    StructuralRefusals = allStructRefusals,
                    QuantumWorkCapped = anyQuantumCapped,
                    PreTickSnapshots = preTick ?? VesselPressureTrace.EmptyPreTick,
                    RecipeFirings = recipeFirings,
                    RecipeDetails = recipeDetails,
                    ViewDetails = viewDetails
                };
            }
            if (appliedAtTick > 0)
                (preTick ??= [])[t] = CaptureSnapshot(t, world, copy);

            var n0 = new int[world.Cells.Count];
            var n0Vec = new int[world.Cells.Count][];
            var caps = new int?[world.Cells.Count];
            for (var g = 0; g < world.Cells.Count; g++)
            {
                n0[g] = world.Count(g);
                n0Vec[g] = (int[])world.CountVec(g).Clone();
                caps[g] = world.CapOf(g);
            }

            var incomingMoves = new int[world.Cells.Count];
            var outgoingMoves = new int[world.Cells.Count];
            var pre = new PrePipeInfo[copy.Count][];

            for (var mi = 0; mi < copy.Count; mi++)
            {
                var m = copy[mi];
                var st = m.State!;
                pre[mi] = new PrePipeInfo[m.Pipes.Count];
                for (var k = 0; k < m.Pipes.Count; k++)
                {
                    var p = m.Pipes[k];
                    var skipped = world.Skip.Contains((mi, k));
                    int? failRecruitIdx = null;
                    VesselGate? failRecruitGate = null;
                    int? failRecruitSupport = null;
                    var willRecruit = false;

                    if (p.Spare && !p.Active && !skipped && p.Recruit is { Count: > 0 })
                    {
                        var allHold = true;
                        for (var ri = 0; ri < p.Recruit.Count; ri++)
                        {
                            var rg = p.Recruit[ri];
                            var sup = m.Word(rg.Ref, st);
                            if (!VesselWords.Holds(sup, rg.Mask, rg.Certain))
                            {
                                allHold = false;
                                failRecruitIdx = ri;
                                failRecruitGate = rg;
                                failRecruitSupport = sup;
                                break;
                            }
                        }
                        willRecruit = allHold;
                    }

                    var effectiveActive = p.Active || willRecruit;
                    if (!effectiveActive || skipped)
                    {
                        pre[mi][k] = new PrePipeInfo(
                            effectiveActive, skipped, false, 0, null, null, null, 0,
                            null, null, null, false,
                            failRecruitIdx, failRecruitGate, failRecruitSupport);
                        continue;
                    }

                    int? failIdx = null;
                    VesselGate? failGate = null;
                    int? failSupport = null;
                    var failFormalSocket = false;
                    for (var gi = 0; gi < p.Gates.Count; gi++)
                    {
                        var gate = p.Gates[gi];
                        var support = m.Word(gate.Ref, st);
                        if (!VesselWords.Holds(support, gate.Mask, gate.Certain))
                        {
                            failIdx = gi;
                            failGate = gate;
                            failSupport = support;
                            failFormalSocket = gate.Ref.Kind == VesselRefKind.Socket
                                && gate.Ref.Index >= 0 && gate.Ref.Index < m.Sockets.Count
                                && m.Sockets[gate.Ref.Index].Formal;
                            break;
                        }
                    }

                    var gated = failIdx is null;
                    var step = gated ? m.Step(p, st) : 0;
                    int? srcGid = null;
                    int? dstGid = null;
                    int? dstRoom = null;
                    var srcEffMask = m.GetPipeMask(k);
                    if (gated && step != 0)
                    {
                        var (a, b) = VesselMachine.Ends(p, step);
                        if (world.UseGeneralExecutor)
                        {
                            var dir = VesselWorld.CompilePipeDirection(copy, mi, k, a, b, world.Gid);
                            if (dir.Valid && dir.SrcGid >= 0 && dir.DstGid >= 0)
                            {
                                srcGid = dir.SrcGid;
                                dstGid = dir.DstGid;
                                srcEffMask = dir.SrcEffectiveMask;
                            }
                        }
                        else
                        {
                            srcGid = m.GlobalCell(a);
                            dstGid = m.GlobalCell(b);
                        }
                        if (srcGid is int sg)
                            outgoingMoves[sg]++;
                        if (dstGid is int dg)
                        {
                            incomingMoves[dg]++;
                            if (caps[dg] is int c)
                                dstRoom = c - n0[dg];
                        }
                    }

                    pre[mi][k] = new PrePipeInfo(
                        effectiveActive, skipped, gated, step,
                        srcGid, dstGid, dstRoom, srcEffMask,
                        failIdx, failGate, failSupport, failFormalSocket,
                        null, null, null);
                }
            }

            world.Tick();

            if (world.LastTick is { } lt)
            {
                typedTransfers.AddRange(lt.AggregatedTypedTransfers);
                unitTransfers.AddRange(lt.UnitTransfers);
                idDetails.AddRange(lt.IdentityDetails);
                recipeFirings.AddRange(lt.RecipeFirings);
                recipeDetails.AddRange(lt.RecipeDetails);
                if (lt.QuantumWorkCapped)
                {
                    anyQuantumCapped = true;
                    typedDetails.Add(new VesselTypedPressureDetail(t, -1, null, VesselTypedPressureKind.QuantumWorkCapped, 0, null, null, null, null));
                }
            }

            viewDetails.AddRange(world.LastViewDetails);
            CollectSkipEvents(world, t, events, seenWorldRefusals, seenOpenSkips, seenDanglingCells, seenStructRefusals, allStructRefusals);

            var headOrOrderBlockedPipes = new HashSet<(int Mi, int K)>();
            if (world.LastTick is { } lt2)
            {
                foreach (var d in lt2.IdentityDetails)
                    if (d.Kind is VesselIdPressureKind.HeadBlocked or VesselIdPressureKind.OrderHeld or VesselIdPressureKind.BlockedByOrder
                        or VesselIdPressureKind.HoldInMotion or VesselIdPressureKind.ContainmentDepth or VesselIdPressureKind.CarrierErasureHeld
                        && d.Pipe is int dp)
                        headOrOrderBlockedPipes.Add((d.Machine, dp));
            }

            var v3ArrOrd = new Dictionary<(int Dm, int Dc), int>();
            var v3ExtOrd = new Dictionary<(int Sm, int Sc), int>();
            var v3TickUnits = 0;

            for (var mi = 0; mi < copy.Count; mi++)
            {
                var m = copy[mi];
                var st = m.State!;
                for (var k = 0; k < m.Pipes.Count; k++)
                {
                    var p = m.Pipes[k];
                    var info = pre[mi][k];
                    if (info.Skipped)
                        continue;

                    if (!info.EffectiveActive)
                    {
                        if (p.Spare)
                        {
                            events.Add(new VesselPressure(
                                t, mi, k, VesselPressureKind.SpareInactive, 0,
                                null, null, null,
                                info.FailRecruitIndex,
                                info.FailRecruitGate?.Ref,
                                info.FailRecruitSupport,
                                info.FailRecruitGate?.Mask,
                                info.FailRecruitGate?.Certain,
                                null, null));
                        }
                        continue;
                    }

                    if (!info.Gated)
                    {
                        var g = info.FailGate!.Value;
                        var kind = info.FailGateFormalSocket
                            ? VesselPressureKind.UnboundFormalSocket
                            : VesselPressureKind.GateClosed;
                        events.Add(new VesselPressure(
                            t, mi, k, kind, 0,
                            null, null, null,
                            info.FailGateIndex, g.Ref, info.FailGateSupport, g.Mask, g.Certain,
                            null, null));
                        continue;
                    }

                    if (info.Step == 0)
                    {
                        events.Add(new VesselPressure(
                            t, mi, k, VesselPressureKind.StepZeroOrAmbiguous, 0,
                            null, null, null, null, null, null, null, null, null, null));
                        continue;
                    }

                    if (st.B[k] > 0)
                    {
                        int? dstMi = null;
                        int? dstCi = null;
                        var rivals = 0;
                        if (info.DstGid is int dg)
                        {
                            (dstMi, dstCi) = world.Cells[dg];
                            rivals = incomingMoves[dg];
                        }
                        var kind = info.DstStartRoom == 0
                            ? VesselPressureKind.BlockedByRoom
                            : rivals >= 2
                                ? VesselPressureKind.RoomContested
                                : VesselPressureKind.RoomShort;
                        events.Add(new VesselPressure(
                            t, mi, k, kind, st.B[k],
                            dstMi, dstCi, info.DstStartRoom,
                            null, null, null, null, null, null, null));

                        if (world.UseGeneralExecutor && info.DstGid is int dgTyped)
                        {
                            var (dm, dc) = world.Cells[dgTyped];
                            if (copy[dm].KindCount >= 2)
                            {
                                var (a, b) = VesselMachine.Ends(p, info.Step);
                                var dir = VesselWorld.CompilePipeDirection(copy, mi, k, a, b, world.Gid);
                                var myDstMask = 0;
                                if (dir.Valid)
                                    for (var sk = 0; sk < dir.DstKindOf.Length; sk++)
                                        if (((dir.SrcEffectiveMask >> sk) & 1) != 0 && dir.DstKindOf[sk] >= 0)
                                            myDstMask |= 1 << dir.DstKindOf[sk];
                                var otherKindsMask = 0;
                                for (var dk = 0; dk < n0Vec[dgTyped].Length; dk++)
                                    if (((myDstMask >> dk) & 1) == 0 && n0Vec[dgTyped][dk] > 0)
                                        otherKindsMask |= 1 << dk;
                                if (world.LastTick is not null && world.LastTick.AcceptedIntoCellByKind.TryGetValue(dgTyped, out var accByK))
                                    for (var dk = 0; dk < accByK.Length; dk++)
                                        if (((myDstMask >> dk) & 1) == 0 && accByK[dk] > 0)
                                            otherKindsMask |= 1 << dk;
                                if (otherKindsMask != 0)
                                {
                                    typedDetails.Add(new VesselTypedPressureDetail(
                                        t, mi, k, VesselTypedPressureKind.RoomTakenByOtherKind, st.B[k],
                                        dm, dc, myDstMask, otherKindsMask));
                                }
                            }
                        }
                    }

                    if (st.D[k] > 0 && !headOrOrderBlockedPipes.Contains((mi, k)))
                    {
                        int? srcMi = null;
                        int? srcCi = null;
                        var outRivals = 0;
                        if (info.SrcGid is int sg)
                        {
                            (srcMi, srcCi) = world.Cells[sg];
                            outRivals = outgoingMoves[sg];
                        }
                        var kind = outRivals >= 2
                            ? VesselPressureKind.SourceContested
                            : VesselPressureKind.ShortAtSource;
                        events.Add(new VesselPressure(
                            t, mi, k, kind, st.D[k],
                            srcMi, srcCi, null,
                            null, null, null, null, null, null, null));

                        if (world.UseGeneralExecutor && info.SrcGid is int sgTyped && n0Vec[sgTyped].Length >= 2)
                        {
                            var maskedTotal = 0;
                            var otherMask = 0;
                            for (var sk = 0; sk < n0Vec[sgTyped].Length; sk++)
                            {
                                if (((info.SrcEffectiveMask >> sk) & 1) != 0) maskedTotal += n0Vec[sgTyped][sk];
                                else if (n0Vec[sgTyped][sk] > 0) otherMask |= 1 << sk;
                            }
                            if (maskedTotal == 0 && otherMask != 0)
                            {
                                typedDetails.Add(new VesselTypedPressureDetail(
                                    t, mi, k, VesselTypedPressureKind.KindAbsentAtSource, st.D[k],
                                    srcMi, srcCi, info.SrcEffectiveMask, otherMask));
                            }
                        }
                    }

                    if (st.F[k] != 0 && info.SrcGid is int sGid && info.DstGid is int dGid)
                    {
                        var (srcM, srcC) = world.Cells[sGid];
                        var (dstM, dstC) = world.Cells[dGid];
                        var amt = st.F[k] < 0 ? -st.F[k] : st.F[k];
                        transfers.Add(new VesselAcceptedTransfer(
                            t, mi, k, srcM, srcC, dstM, dstC, st.F[k], amt));

                        // Populate matching V4 TypedTransfers + anonymous UnitTransfers on pure V3 fast-path
                        // (capped at MaxQuantumWorkPerTick per tick to bound allocation on large scalar widths).
                        if (!world.UseGeneralExecutor)
                        {
                            typedTransfers.Add(new VesselTypedAcceptedTransfer(
                                t, mi, k, srcM, srcC, 0, dstM, dstC, 0, st.F[k], amt, Coarsened: false));
                            var stepSign = st.F[k] > 0 ? 1 : -1;
                            var remainingBudget = VesselLimits.MaxQuantumWorkPerTick - v3TickUnits;
                            var emitUnits = amt <= remainingBudget ? amt : (remainingBudget > 0 ? remainingBudget : 0);
                            if (emitUnits < amt)
                            {
                                anyQuantumCapped = true;
                                typedDetails.Add(new VesselTypedPressureDetail(t, mi, k, VesselTypedPressureKind.QuantumWorkCapped, amt - emitUnits, null, null, null, null));
                            }
                            for (var u = 0; u < emitUnits; u++)
                            {
                                var aKey = (dstM, dstC);
                                v3ArrOrd.TryGetValue(aKey, out var ao);
                                v3ArrOrd[aKey] = ao + 1;
                                var eKey = (srcM, srcC);
                                v3ExtOrd.TryGetValue(eKey, out var eo);
                                v3ExtOrd[eKey] = eo + 1;
                                unitTransfers.Add(new VesselUnitTransfer(
                                    t, mi, k, srcM, srcC, 0, dstM, dstC, 0, stepSign,
                                    0, 0, ao, Coarsened: false, IdErased: false, ExitOrdinal: eo));
                                v3TickUnits++;
                            }
                        }
                    }
                }
            }

            CollectJoinContradictions(copy, t, events);
            snapshots.Add(CaptureSnapshot(t, world, copy));
        }

        return new VesselPressureTrace(
            events, transfers, ticks, worldRevision,
            VesselTraceRefusalKind.None, null, null,
            seenWorldRefusals.Count, seenOpenSkips.Count, seenDanglingCells.Count)
        {
            TypedTransfers = typedTransfers,
            UnitTransfers = unitTransfers,
            TypedDetails = typedDetails,
            IdentityDetails = idDetails,
            Snapshots = snapshots,
            StructuralRefusals = allStructRefusals,
            QuantumWorkCapped = anyQuantumCapped,
            PreTickSnapshots = preTick ?? VesselPressureTrace.EmptyPreTick,
            RecipeFirings = recipeFirings,
            RecipeDetails = recipeDetails,
            ViewDetails = viewDetails
        };
    }

    private static VesselTickSnapshot CaptureSnapshot(int tick, VesselWorld world, IReadOnlyList<VesselMachine> copy)
    {
        var states = new List<VesselMachineState>(copy.Count);
        var jumps = new List<int>(copy.Count);
        var topos = new List<VesselMachineTopology>(copy.Count);

        for (var mi = 0; mi < copy.Count; mi++)
        {
            var m = copy[mi];
            states.Add(m.State!.Clone());
            jumps.Add(m.Jumps);

            var resolved = new Dictionary<int, (int OwnerMachine, int OwnerCell)?>();
            foreach (var (ci, ep) in m.Proxy)
            {
                if (!ep.Formal && world.Gid.TryGetValue((mi, ci), out var gid) && gid is int g)
                    resolved[ci] = world.Cells[g];
                else
                    resolved[ci] = null;
            }
            var discs = new VesselCellDiscipline[m.Cap.Count];
            for (var ci = 0; ci < m.Cap.Count; ci++)
                discs[ci] = m.GetDiscipline(ci);

            topos.Add(new VesselMachineTopology(
                m.KindCount,
                [.. m.Cap],
                new Dictionary<int, VesselEndpoint>(m.Proxy),
                resolved,
                m.ProxyKindMaps.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone()),
                discs,
                m.Marks.Count,
                m.Goals.Count,
                [.. m.Sockets])
            {
                Holds = new Dictionary<int, int>(m.Holds),
                RecipeCount = m.Recipes.Count
            });
        }

        return new VesselTickSnapshot(tick, states, jumps, topos);
    }

    private static void CollectJoinContradictions(
        IReadOnlyList<VesselMachine> machines,
        int tick,
        List<VesselPressure> events)
    {
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            var st = m.State!;
            for (var j = 0; j < m.Joins.Count; j++)
            {
                if (st.A[j] == 0)
                {
                    events.Add(new VesselPressure(
                        tick, mi, null, VesselPressureKind.JoinContradiction, 0,
                        null, null, null, null, null, null, null, null, null, j));
                }
            }
        }
    }

    private static void CollectSkipEvents(
        VesselWorld world,
        int tick,
        List<VesselPressure> events,
        HashSet<RefusalKey> seenWorldRefusals,
        HashSet<RefusalKey> seenOpenSkips,
        HashSet<RefusalKey> seenDanglingCells,
        HashSet<VesselStructuralRefusal> seenStructRefusals,
        List<VesselStructuralRefusal> allStructRefusals)
    {
        foreach (var sr in world.StructuralRefusals)
            if (seenStructRefusals.Add(sr))
                allStructRefusals.Add(sr);
        for (var mi = 0; mi < world.Machines.Count; mi++)
        {
            var m = world.Machines[mi];
            foreach (var (ci, ep) in m.Proxy)
            {
                if (!ep.Formal && world.Gid.TryGetValue((mi, ci), out var gid) && gid is null)
                {
                    var key = new RefusalKey(1, mi, ci, ep.Peer, ep.Lane);
                    seenDanglingCells.Add(key);
                    seenWorldRefusals.Add(key);
                }
            }
        }

        // Mirror VesselWorld.Resolve() pass-for-pass (VesselRuntime.cs:690-728) without string parsing.
        var skippedHere = new HashSet<(int Mi, int K)>();
        var takers = new Dictionary<int, List<(int Mi, int K)>>();

        for (var mi = 0; mi < world.Machines.Count; mi++)
        {
            var m = world.Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                for (var endIdx = 0; endIdx < 2; endIdx++)
                {
                    var c = endIdx == 0 ? p.A : p.B;
                    if (!m.Proxy.TryGetValue(c, out var ep))
                        continue;
                    var gid = world.Gid.TryGetValue((mi, c), out var g) ? g : null;
                    if (gid is null)
                    {
                        var added = skippedHere.Add((mi, k));
                        if (ep.Formal)
                        {
                            if (added)
                            {
                                seenOpenSkips.Add(new RefusalKey(2, mi, k, mi, c));
                                events.Add(new VesselPressure(
                                    tick, mi, k, VesselPressureKind.UnboundFormalProxy, 0,
                                    mi, c, null, null, null, null, null, null, null, null));
                            }
                        }
                        else if (added)
                        {
                            events.Add(new VesselPressure(
                                tick, mi, k, VesselPressureKind.SkippedDangling, 0,
                                mi, c, null, null, null, null, null, null, null, null));
                        }
                    }
                    else
                    {
                        if (!takers.TryGetValue(gid.Value, out var list))
                            takers[gid.Value] = list = [];
                        list.Add((mi, k));
                    }
                }
            }
        }

        foreach (var (g, uses) in takers)
        {
            var first = uses[0].Mi;
            var (ownerM, ownerC) = world.Cells[g];
            foreach (var (mi, k) in uses)
            {
                if (mi != first)
                {
                    skippedHere.Add((mi, k));
                    seenWorldRefusals.Add(new RefusalKey(3, mi, k, ownerM, ownerC));
                    events.Add(new VesselPressure(
                        tick, mi, k, VesselPressureKind.SkippedContested, 0,
                        ownerM, ownerC, null, null, null, null, null, null, first, null));
                }
            }
        }
    }
}
