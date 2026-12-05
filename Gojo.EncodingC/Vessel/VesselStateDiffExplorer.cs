using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;

namespace Gojo.EncodingC.Vessel;

// ---- Goal target specification (unselected components = don't care) ---------------------------

/// <summary>Desired stock count on a cell (total when <paramref name="Kind"/> is null, or one kind).</summary>
public sealed record VesselStockTarget(
    int Machine,
    int Cell,
    int? Kind = null,
    int? Min = null,
    int? Max = null,
    int? AtTick = null);

/// <summary>Desired containment of a carrier/cell/parcel inside <paramref name="Region"/>.</summary>
public sealed record VesselRegionTarget(
    VesselCellAt Subject,
    VesselCellAt Region,
    int? ParcelId = null,
    bool WantInside = true,
    int? AtTick = null);

/// <summary>Desired observer socket visibility (occluded/unoccluded and/or exact ODV word mask).</summary>
public sealed record VesselVisibilityTarget(
    int Machine,
    int Socket,
    bool? WantOccluded = null,
    int? WantWordMask = null,
    int? AtTick = null);

/// <summary>Desired local recipe execution over a tick window.</summary>
public sealed record VesselRecipeTarget(
    int Machine,
    int Recipe,
    bool WantFired = true,
    VesselTickWindow? Window = null);

/// <summary>Desired presence/absence of a tracked parcel in a specific cell.</summary>
public sealed record VesselParcelTarget(
    int Machine,
    int Cell,
    int ParcelId,
    bool Present = true,
    int? AtTick = null);

/// <summary>Partial end-state target. Any empty list is unconstrained ("don't care").</summary>
public sealed record VesselGoalTarget(
    IReadOnlyList<VesselStockTarget>? Stocks = null,
    IReadOnlyList<VesselRegionTarget>? Regions = null,
    IReadOnlyList<VesselVisibilityTarget>? Visibilities = null,
    IReadOnlyList<VesselRecipeTarget>? Recipes = null,
    IReadOnlyList<VesselParcelTarget>? Parcels = null)
{
    public IReadOnlyList<VesselStockTarget> SafeStocks => Stocks ?? [];
    public IReadOnlyList<VesselRegionTarget> SafeRegions => Regions ?? [];
    public IReadOnlyList<VesselVisibilityTarget> SafeVisibilities => Visibilities ?? [];
    public IReadOnlyList<VesselRecipeTarget> SafeRecipes => Recipes ?? [];
    public IReadOnlyList<VesselParcelTarget> SafeParcels => Parcels ?? [];
}

// ---- Structured Start -> Goal state diff ------------------------------------------------------

public sealed record VesselStockDelta(
    int Machine,
    int Cell,
    int? Kind,
    int StartAmount,
    int BaselineEndAmount,
    int? TargetMin,
    int? TargetMax,
    int DeltaFromStart,
    int DeltaFromBaseline,
    bool SatisfiedAtBaseline);

public sealed record VesselKindTransformNeed(
    int Machine,
    int Cell,
    int Kind,
    int MissingAmount,
    IReadOnlyList<int> CandidateRecipes,
    bool HasPipeSupplyForKind);

public sealed record VesselRegionDelta(
    VesselCellAt Subject,
    VesselCellAt Region,
    int? ParcelId,
    bool? StartInside,
    bool? BaselineEndInside,
    bool WantInside,
    bool SatisfiedAtBaseline);

public sealed record VesselVisibilityDelta(
    int Machine,
    int Socket,
    bool StartOccluded,
    bool BaselineEndOccluded,
    int StartWordMask,
    int BaselineEndWordMask,
    bool? WantOccluded,
    int? WantWordMask,
    bool SatisfiedAtBaseline);

public sealed record VesselRecipeDelta(
    int Machine,
    int Recipe,
    bool BaselineFired,
    bool WantFired,
    bool SatisfiedAtBaseline);

public sealed record VesselParcelDelta(
    int Machine,
    int Cell,
    int ParcelId,
    bool StartPresent,
    bool BaselineEndPresent,
    bool WantPresent,
    bool SatisfiedAtBaseline);

/// <summary>Structured Start -> Goal diff comparing start (<c>t=0</c>) and uncontrolled baseline (<c>t=T</c>)
/// against the caller's <see cref="VesselGoalTarget"/>.</summary>
public sealed record VesselStateDiff(
    IReadOnlyList<VesselStockDelta> StockDeltas,
    IReadOnlyList<VesselKindTransformNeed> KindTransformsNeeded,
    IReadOnlyList<VesselRegionDelta> RegionChanges,
    IReadOnlyList<VesselVisibilityDelta> VisibilityChanges,
    IReadOnlyList<VesselRecipeDelta> RecipeChanges,
    IReadOnlyList<VesselParcelDelta> ParcelChanges)
{
    public bool HasGap =>
        StockDeltas.Any(x => !x.SatisfiedAtBaseline)
        || RegionChanges.Any(x => !x.SatisfiedAtBaseline)
        || VisibilityChanges.Any(x => !x.SatisfiedAtBaseline)
        || RecipeChanges.Any(x => !x.SatisfiedAtBaseline)
        || ParcelChanges.Any(x => !x.SatisfiedAtBaseline);
}

// ---- Structured impossibility / barrier report ------------------------------------------------

public readonly record struct VesselRecipeBarrier(
    int Machine,
    int Recipe,
    int? Cell,
    int? KindIndex,
    VesselRecipePressureKind Kind);

public readonly record struct VesselCarrierBarrier(
    int Machine,
    int? Pipe,
    int? BlockingParcelId,
    VesselIdPressureKind Kind);

public readonly record struct VesselViewBarrier(
    int ObserverMachine,
    int Socket,
    int GateIndex);

public readonly record struct VesselPipeBarrier(
    int Machine,
    int? Pipe,
    int? Cell,
    VesselPressureKind Kind);

/// <summary>Honest physical barrier diagnosis collected strictly from certified pressure traces.</summary>
public sealed record VesselBarrierReport(
    VesselPlanCause PlanCause,
    IReadOnlyList<VesselRecipeBarrier> RecipeBarriers,
    IReadOnlyList<VesselCarrierBarrier> CarrierBarriers,
    IReadOnlyList<VesselViewBarrier> ViewBarriers,
    IReadOnlyList<VesselPipeBarrier> PipeBarriers,
    int UnmetClauseCount);

// ---- Explorer result --------------------------------------------------------------------------

/// <summary>Result of Start -> Goal state-diff exploration: the structured diff, the lowered goal,
/// all minimal certified plausible event paths, and an honest barrier report when blocked.</summary>
public sealed record VesselStateDiffResult(
    VesselStateDiff Diff,
    VesselPhysicalGoal LoweredGoal,
    VesselPlanOutcome Outcome,
    VesselPlanCause Cause,
    IReadOnlyList<VesselEventPath> PlausiblePaths,
    IReadOnlyList<VesselPathCertificate> Certificates,
    VesselBarrierReport Barriers,
    VesselPlanResult RawPlan,
    bool CallerUntouched)
{
    /// <summary>Distinct plausible stories (actuation sets ignoring cosmetic tick-placement variants).</summary>
    public IReadOnlyList<IReadOnlyList<(int Machine, string Edit)>> DistinctStories
    {
        get
        {
            var seen = new HashSet<string>();
            var stories = new List<IReadOnlyList<(int Machine, string Edit)>>();
            foreach (var cert in Certificates)
            {
                var acts = cert.Path.Steps
                    .Select(s => (s.MachineIndex, s.Edit.Trim()))
                    .OrderBy(a => a.MachineIndex)
                    .ThenBy(a => a.Item2, StringComparer.Ordinal)
                    .ToList();
                var key = string.Join(";", acts.Select(a => $"{a.MachineIndex}:{a.Item2}"));
                if (seen.Add(key))
                    stories.Add(acts);
            }
            return stories;
        }
    }
}

/// <summary>Milestone 5 Phase 1 prototype: computes a structured Start -> Goal state diff from a runnable
/// Core V5 world, lowers the target to <see cref="VesselPhysicalGoal"/>, invokes <see cref="VesselPlanner.Plan"/>
/// (non-fiat actions only, bounded budget), and projects every certified minimal solution to a
/// <see cref="VesselEventPath"/> — or returns an honest physical barrier diagnosis when unreachable.</summary>
public static class VesselStateDiffExplorer
{
    public static VesselStateDiffResult Solve(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        VesselGoalTarget target,
        VesselRegime regime = VesselRegime.Live,
        VesselPlanBudget? budget = null,
        IVesselReplayMeter? meter = null)
    {
        var baseGoal = Lower(machines, ticks, target, kindTransforms: null);
        var baselineCert = VesselCertify.Path(machines, VesselPath.Empty, baseGoal, meter: meter);
        var trace = baselineCert.Pressures.Count > 0 ? baselineCert.Pressures[0] : null;

        var diff = ComputeDiff(machines, ticks, target, trace);
        var goal = Lower(machines, ticks, target, diff.KindTransformsNeeded);

        var exploredCerts = new List<VesselPathCertificate>();
        var observer = new ForkCollector(exploredCerts);
        var plan = VesselPlanner.Plan(machines, goal, regime, budget, observer: observer, meter: meter);

        var certs = plan.Outcome == VesselPlanOutcome.Certified ? plan.MinimalClass : [];
        var paths = certs.Select(c => VesselEventPath.FromCertificate(c)).ToList();

        var barriers = CollectBarriers(plan.Cause, baselineCert, plan.BestPartial, exploredCerts, certs);
        var untouched = baselineCert.CallerUntouched && certs.All(c => c.CallerUntouched);

        return new VesselStateDiffResult(
            diff,
            goal,
            plan.Outcome,
            plan.Cause,
            paths,
            certs,
            barriers,
            plan,
            untouched);
    }

    public static VesselStateDiff ComputeDiff(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        VesselGoalTarget target,
        VesselPressureTrace? baselineTrace)
    {
        var snapshots = baselineTrace?.Snapshots;
        VesselTickSnapshot? SnapAt(int t) =>
            snapshots is not null && t >= 0 && t < snapshots.Count ? snapshots[t] : null;

        var startSnap = SnapAt(0);
        var stockDeltas = new List<VesselStockDelta>();
        var kindNeeds = new List<VesselKindTransformNeed>();

        foreach (var st in target.SafeStocks)
        {
            var at = st.AtTick ?? ticks;
            var endSnap = SnapAt(at);
            var startAmt = ReadStock(startSnap, st.Machine, st.Cell, st.Kind);
            var endAmt = ReadStock(endSnap, st.Machine, st.Cell, st.Kind);
            var ok = (st.Min is not int lo || endAmt >= lo) && (st.Max is not int hi || endAmt <= hi);

            var dStart = DeltaToRange(startAmt, st.Min, st.Max);
            var dBase = DeltaToRange(endAmt, st.Min, st.Max);

            stockDeltas.Add(new VesselStockDelta(
                st.Machine, st.Cell, st.Kind,
                startAmt, endAmt, st.Min, st.Max,
                dStart, dBase, ok));

            if (!ok && st.Kind is int k && dBase > 0 && st.Machine >= 0 && st.Machine < machines.Count)
            {
                var m = machines[st.Machine];
                var producers = new List<int>();
                for (var ri = 0; ri < m.Recipes.Count; ri++)
                {
                    if (m.Recipes[ri].Outputs.Any(o => o.Cell == st.Cell && o.Kind == k && o.Count > 0))
                        producers.Add(ri);
                }
                if (producers.Count > 0)
                {
                    var hasPipe = HasPipeSupplyingKind(machines, st.Machine, st.Cell, k);
                    kindNeeds.Add(new VesselKindTransformNeed(
                        st.Machine, st.Cell, k, dBase, producers, hasPipe));
                }
            }
        }

        var regionDeltas = new List<VesselRegionDelta>();
        foreach (var rt in target.SafeRegions)
        {
            var at = rt.AtTick ?? ticks;
            var endSnap = SnapAt(at);
            var sIn = ReadInRegion(startSnap, rt);
            var eIn = ReadInRegion(endSnap, rt);
            var ok = eIn is bool b && b == rt.WantInside;
            regionDeltas.Add(new VesselRegionDelta(
                rt.Subject, rt.Region, rt.ParcelId, sIn, eIn, rt.WantInside, ok));
        }

        var visDeltas = new List<VesselVisibilityDelta>();
        foreach (var vt in target.SafeVisibilities)
        {
            var at = vt.AtTick ?? ticks;
            var endSnap = SnapAt(at);
            var (sOcc, sMask) = ReadSocket(startSnap, vt.Machine, vt.Socket);
            var (eOcc, eMask) = ReadSocket(endSnap, vt.Machine, vt.Socket);
            var occOk = vt.WantOccluded is not bool wo || eOcc == wo;
            var wordOk = vt.WantWordMask is not int wm
                || (!eOcc && eMask != 0 && (eMask & ~wm) == 0);
            visDeltas.Add(new VesselVisibilityDelta(
                vt.Machine, vt.Socket, sOcc, eOcc, sMask, eMask,
                vt.WantOccluded, vt.WantWordMask, occOk && wordOk));
        }

        var recipeDeltas = new List<VesselRecipeDelta>();
        foreach (var rct in target.SafeRecipes)
        {
            var win = rct.Window ?? new VesselTickWindow(1, ticks);
            var fired = baselineTrace is not null && baselineTrace.RecipeFirings.Any(f =>
                f.Machine == rct.Machine && f.Recipe == rct.Recipe && f.Batches > 0
                && f.Tick >= win.First && f.Tick <= win.Last);
            recipeDeltas.Add(new VesselRecipeDelta(
                rct.Machine, rct.Recipe, fired, rct.WantFired, fired == rct.WantFired));
        }

        var parcelDeltas = new List<VesselParcelDelta>();
        foreach (var pt in target.SafeParcels)
        {
            var at = pt.AtTick ?? ticks;
            var endSnap = SnapAt(at);
            var sHas = HasParcel(startSnap, pt.Machine, pt.Cell, pt.ParcelId);
            var eHas = HasParcel(endSnap, pt.Machine, pt.Cell, pt.ParcelId);
            parcelDeltas.Add(new VesselParcelDelta(
                pt.Machine, pt.Cell, pt.ParcelId, sHas, eHas, pt.Present, eHas == pt.Present));
        }

        return new VesselStateDiff(
            stockDeltas, kindNeeds, regionDeltas, visDeltas, recipeDeltas, parcelDeltas);
    }

    public static VesselPhysicalGoal Lower(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        VesselGoalTarget target,
        IReadOnlyList<VesselKindTransformNeed>? kindTransforms)
    {
        var clauses = new List<VesselGoalClause>();

        foreach (var st in target.SafeStocks)
        {
            var at = st.AtTick ?? ticks;
            clauses.Add(new VesselCountClause(
                new VesselLaneRef(st.Machine, new VesselRef(VesselRefKind.Cell, st.Cell), st.Kind),
                new VesselTickWindow(at, at),
                st.Min,
                st.Max));
        }

        // Bridge recipe-only stock needs to VesselBinder's RecipeBlocked anchors while preserving multi-path disjunctions.
        if (kindTransforms is not null)
        {
            var explicitRecipes = new HashSet<(int, int)>(
                target.SafeRecipes.Where(r => r.WantFired).Select(r => (r.Machine, r.Recipe)));
            foreach (var need in kindTransforms)
            {
                if (need.HasPipeSupplyForKind || need.CandidateRecipes.Count == 0)
                    continue;
                if (need.CandidateRecipes.Any(r => explicitRecipes.Contains((need.Machine, r))))
                    continue;
                var win = new VesselTickWindow(1, ticks);
                if (need.CandidateRecipes.Count == 1)
                {
                    clauses.Add(new VesselReadingClause(
                        new VesselOccursIn(new VesselRecipeFired(need.Machine, need.CandidateRecipes[0]), win)));
                }
                else
                {
                    var options = need.CandidateRecipes
                        .Select(r => (VesselReading)new VesselOccursIn(new VesselRecipeFired(need.Machine, r), win))
                        .ToList();
                    clauses.Add(new VesselReadingClause(new VesselAnyOf(options)));
                }
            }
        }

        foreach (var rt in target.SafeRegions)
        {
            var at = rt.AtTick ?? ticks;
            VesselReading r = new VesselHoldsAt(new VesselInRegion(rt.Subject, rt.Region, rt.ParcelId), at);
            if (!rt.WantInside)
                r = new VesselNot(r);
            clauses.Add(new VesselReadingClause(r));
        }

        foreach (var vt in target.SafeVisibilities)
        {
            var at = vt.AtTick ?? ticks;
            if (vt.WantOccluded == true)
            {
                clauses.Add(new VesselReadingClause(
                    new VesselHoldsAt(new VesselViewOccluded(vt.Machine, vt.Socket), at)));
            }
            else if (vt.WantWordMask is int mask)
            {
                clauses.Add(new VesselReadingClause(
                    new VesselHoldsAt(new VesselSocketWordIn(vt.Machine, vt.Socket, mask), at)));
                var isScreened = vt.Machine >= 0 && vt.Machine < machines.Count
                    && machines[vt.Machine].SocketGates.ContainsKey(vt.Socket);
                if (!isScreened)
                {
                    clauses.Add(new VesselWordClause(
                        new VesselLaneRef(vt.Machine, new VesselRef(VesselRefKind.Socket, vt.Socket)),
                        new VesselTickWindow(at, at),
                        mask,
                        Certain: true));
                }
            }
            else if (vt.WantOccluded == false)
            {
                clauses.Add(new VesselReadingClause(
                    new VesselNot(new VesselHoldsAt(new VesselViewOccluded(vt.Machine, vt.Socket), at))));
            }
        }

        foreach (var rct in target.SafeRecipes)
        {
            var win = rct.Window ?? new VesselTickWindow(1, ticks);
            VesselReading r = new VesselOccursIn(new VesselRecipeFired(rct.Machine, rct.Recipe), win);
            if (!rct.WantFired)
                r = new VesselNot(r);
            clauses.Add(new VesselReadingClause(r));
        }

        foreach (var pt in target.SafeParcels)
        {
            var at = pt.AtTick ?? ticks;
            clauses.Add(new VesselParcelAtClause(
                pt.Machine, pt.Cell, pt.ParcelId,
                new VesselTickWindow(at, at),
                Present: pt.Present));
        }

        return new VesselPhysicalGoal(ticks, [new VesselGoalCase([], [], clauses)]);
    }

    private sealed class ForkCollector(List<VesselPathCertificate> certs) : IVesselCertificateObserver
    {
        public void Observed(VesselPathCertificate cert, VesselSkeletonBinding? lastBinding) => certs.Add(cert);
    }

    private static VesselBarrierReport CollectBarriers(
        VesselPlanCause cause,
        VesselPathCertificate baseline,
        VesselPathCertificate? bestPartial,
        IReadOnlyList<VesselPathCertificate> explored,
        IReadOnlyList<VesselPathCertificate> certified)
    {
        var recipes = new HashSet<VesselRecipeBarrier>();
        var carriers = new HashSet<VesselCarrierBarrier>();
        var views = new HashSet<VesselViewBarrier>();
        var pipes = new HashSet<VesselPipeBarrier>();

        void Harvest(VesselPathCertificate? cert)
        {
            if (cert is null || cert.Pressures.Count == 0 || cert.Pressures[0] is not { } tr)
                return;
            foreach (var rd in tr.RecipeDetails)
            {
                if (rd.Kind != VesselRecipePressureKind.WorkCapped)
                    recipes.Add(new VesselRecipeBarrier(rd.Machine, rd.Recipe, rd.Cell, rd.KindIndex, rd.Kind));
            }
            foreach (var id in tr.IdentityDetails)
            {
                carriers.Add(new VesselCarrierBarrier(id.Machine, id.Pipe, id.BlockingParcelId, id.Kind));
            }
            foreach (var vd in tr.ViewDetails)
            {
                views.Add(new VesselViewBarrier(vd.ObserverMachine, vd.Socket, vd.GateIndex));
            }
            foreach (var ev in tr.Events)
            {
                if (ev.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomShort
                    or VesselPressureKind.RoomContested or VesselPressureKind.ShortAtSource
                    or VesselPressureKind.SourceContested or VesselPressureKind.GateClosed
                    or VesselPressureKind.SpareInactive)
                {
                    pipes.Add(new VesselPipeBarrier(ev.Machine, ev.Pipe, ev.OwnerCell, ev.Kind));
                }
            }
        }

        if (certified.Count == 0)
        {
            Harvest(baseline);
            Harvest(bestPartial);
            foreach (var ex in explored)
                Harvest(ex);
        }

        var unmet = certified.Count > 0
            ? 0
            : (bestPartial?.Goal.UnmetCount ?? baseline.Goal.UnmetCount);

        return new VesselBarrierReport(
            cause,
            recipes.OrderBy(x => x.Machine).ThenBy(x => x.Recipe).ThenBy(x => (int)x.Kind).ToList(),
            carriers.OrderBy(x => x.Machine).ThenBy(x => (int)x.Kind).ThenBy(x => x.BlockingParcelId ?? -1).ToList(),
            views.OrderBy(x => x.ObserverMachine).ThenBy(x => x.Socket).ThenBy(x => x.GateIndex).ToList(),
            pipes.OrderBy(x => x.Machine).ThenBy(x => (int)x.Kind).ThenBy(x => x.Pipe ?? -1).ToList(),
            unmet);
    }

    private static int DeltaToRange(int value, int? min, int? max)
    {
        if (min is int lo && value < lo) return lo - value;
        if (max is int hi && value > hi) return hi - value;
        return 0;
    }

    private static int ReadStock(VesselTickSnapshot? snap, int machine, int cell, int? kind)
    {
        if (snap is null || machine < 0 || machine >= snap.States.Count)
            return 0;
        var st = snap.States[machine];
        if (kind is int k)
        {
            if (st.Vec is not null && cell >= 0 && cell < st.Vec.Length && k >= 0 && k < st.Vec[cell].Length)
                return st.Vec[cell][k];
            return k == 0 && cell >= 0 && cell < st.N.Length ? st.N[cell] : 0;
        }
        return cell >= 0 && cell < st.N.Length ? st.N[cell] : 0;
    }

    private static bool? ReadInRegion(VesselTickSnapshot? snap, VesselRegionTarget rt)
    {
        if (snap is null) return null;
        return rt.ParcelId is int pid
            ? VesselContainment.ParcelInRegion(snap, pid, rt.Region.Machine, rt.Region.Cell)
            : VesselContainment.InRegion(snap, rt.Subject.Machine, rt.Subject.Cell, rt.Region.Machine, rt.Region.Cell);
    }

    private static (bool Occluded, int Mask) ReadSocket(VesselTickSnapshot? snap, int machine, int socket)
    {
        if (snap is null || machine < 0 || machine >= snap.States.Count)
            return (false, VesselWords.AllMask);
        var st = snap.States[machine];
        var occ = st.IsSocketOccluded(socket);
        var mask = socket >= 0 && socket < st.K.Length ? st.K[socket] : VesselWords.AllMask;
        return (occ, mask);
    }

    private static bool HasParcel(VesselTickSnapshot? snap, int machine, int cell, int parcelId)
    {
        if (snap is null || machine < 0 || machine >= snap.States.Count)
            return false;
        var parcels = snap.States[machine].Parcels;
        if (parcels is null || cell < 0 || cell >= parcels.Length)
            return false;
        return parcels[cell].Any(p => p.Id == parcelId);
    }

    private static bool HasPipeSupplyingKind(IReadOnlyList<VesselMachine> machines, int machine, int cell, int kind)
    {
        var m = machines[machine];
        foreach (var p in m.Pipes)
        {
            if (!p.Active && !p.Spare)
                continue;
            var dst = p.Neg ? p.A : p.B;
            if (dst != cell)
                continue;
            if (p.KindMask is not int mask || (mask & (1 << kind)) != 0)
                return true;
        }
        return false;
    }
}
