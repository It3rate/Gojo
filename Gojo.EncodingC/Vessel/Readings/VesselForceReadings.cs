using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Readings;

// Force dynamics & causation. Every reading compares certified cases (factual vs counterfactual
// interventions); none of them inspects edit text — agency is read from observed pressure and flow.

/// <summary>"Try" (<paramref name="Sustained"/> = false) / "against" (<paramref name="Sustained"/> = true): the pipe offered
/// material and was held back (a witnessed tendency: room backlog, or a closed gate / idle spare in front of real stock)
/// at least once / at every tick of the window, while carrying ZERO accepted units in the window.</summary>
public sealed record VesselBlockedOffer(VesselPipeAt Pipe, VesselTickWindow Window, bool Sustained = false, VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var flowed = Occurs(new VesselPipeFlow(Pipe.Machine, Pipe.Pipe), obs, Window);
        var pressure = new VesselTendencyBlocked(Pipe.Machine, Pipe.Pipe);
        var tendency = Sustained
            ? VesselKleene.All(Ticks(Window).Select(t => pressure.At(obs, t)))
            : Occurs(pressure, obs, Window);
        return VesselKleene.All([VesselKleene.Not(flowed), tendency]);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}

/// <summary>"Prevent" / "keep from": with the barrier the outcome never occurs in the window AND a real tendency was
/// held back (at <paramref name="HeldAt"/>, or at any pipe when null); without the barrier the outcome occurs.
/// A dry bed (no upstream supply) therefore never certifies Prevent: nothing pressed and nothing flows when opened.</summary>
public sealed record VesselPrevent(
    VesselTickPredicate Outcome,
    VesselTickWindow Window,
    VesselIntervention WithBarrier,
    VesselIntervention WithoutBarrier,
    VesselPipeAt? HeldAt = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var withB = ctx.Case(WithBarrier);
        var without = ctx.Case(WithoutBarrier);
        if (CaseGate(withB) is { } g1) return g1;
        if (CaseGate(without) is { } g2) return g2;
        var heldBack = HeldAt is VesselPipeAt h
            ? Occurs(new VesselTendencyBlocked(h.Machine, h.Pipe), withB, Window)
            : VesselKleene.Any(Ticks(Window).Select(t =>
                withB.TickCause(t) is var tc && tc != VesselUnknownCause.None
                    ? VesselReadingResult.Unknown(tc)
                    : VesselReadingResult.Of(t > 0 && withB.TendencyBlockedPipes(t).Any(), t)));
        var r = VesselKleene.All(
        [
            VesselKleene.Not(Occurs(Outcome, withB, Window)),
            heldBack,
            Occurs(Outcome, without, Window)
        ]);
        return r;
    }
    public override IEnumerable<VesselIntervention> Interventions() => [WithBarrier, WithoutBarrier];
}

public enum VesselAgency
{
    /// <summary>The intervention only removed what held back a tendency that already pressed (the patient's own pressure drives the flow).</summary>
    Let,
    /// <summary>The intervention supplied the push or the material: nothing pressed along the delivering chain before.</summary>
    Make
}

/// <summary>"Let" vs "make": the outcome (arrival into <paramref name="Target"/>) is absent <paramref name="Before"/> and present
/// <paramref name="After"/> the intervention. The delivering chain is every pipe that, in the After case, carried units into
/// the target or (transitively) into the source cells feeding it. <see cref="VesselAgency.Let"/> is Met iff in the Before case a
/// real tendency was held back on that chain; <see cref="VesselAgency.Make"/> is Met iff none was. Exactly one holds when the
/// outcome depends on the intervention; both are Unmet when it does not.</summary>
public sealed record VesselEnablement(
    VesselCellAt Target,
    VesselTickWindow Window,
    VesselIntervention Before,
    VesselIntervention After,
    VesselAgency Agency) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var before = ctx.Case(Before);
        var after = ctx.Case(After);
        if (CaseGate(before) is { } g1) return g1;
        if (CaseGate(after) is { } g2) return g2;
        var arrival = new VesselArrival(Target.Machine, Target.Cell);
        var dependent = VesselKleene.All([VesselKleene.Not(Occurs(arrival, before, Window)), Occurs(arrival, after, Window)]);
        if (!dependent.IsMet)
            return dependent;

        // Resolve Target per tick across Window (supporting mid-window proxy replugs) and build the strictly
        // time-respecting backward causal chain: stock arriving at tick t cannot depart the intermediate cell
        // until tick t + 1 (synchronous start-of-tick draws), so upstream hops require tick <= x.Tick - 1.
        var chainMaxTick = new Dictionary<(int Machine, int Pipe), int>();
        var cellLimit = new Dictionary<(int Machine, int Cell), int>();
        var frontier = new Queue<(int Machine, int Cell)>();
        var firstResolveError = VesselUnknownCause.None;
        foreach (var t in Ticks(Window))
        {
            if (t <= 0)
                continue;
            var rc = after.ResolveCell(t, Target.Machine, Target.Cell, out var tm, out var tc, allowExterior: true);
            if (rc != VesselUnknownCause.None)
            {
                if (firstResolveError == VesselUnknownCause.None)
                    firstResolveError = rc;
                continue;
            }
            if (after.ArrivalsAt(t, tm, tc, null) <= 0)
                continue;
            var dst = (tm, tc);
            if (!cellLimit.TryGetValue(dst, out var prevLim) || t > prevLim)
            {
                cellLimit[dst] = t;
                frontier.Enqueue(dst);
            }
        }
        if (cellLimit.Count == 0 && firstResolveError != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(firstResolveError);

        while (frontier.Count > 0)
        {
            var dst = frontier.Dequeue();
            var limit = cellLimit[dst];
            foreach (var x in after.Transfers)
            {
                if (x.Tick < Window.First || x.Tick > limit)
                    continue;
                if (x.DstOwnerMachine != dst.Machine || x.DstOwnerCell != dst.Cell)
                    continue;
                if (x.SrcOwnerMachine == x.DstOwnerMachine && x.SrcOwnerCell == x.DstOwnerCell)
                    continue;
                var pk = (x.PipeMachine, x.Pipe);
                if (!chainMaxTick.TryGetValue(pk, out var curMax) || x.Tick > curMax)
                    chainMaxTick[pk] = x.Tick;
                var nextLim = x.Tick - 1;
                if (nextLim < Window.First)
                    continue;
                var src = (x.SrcOwnerMachine, x.SrcOwnerCell);
                if (!cellLimit.TryGetValue(src, out var prevLim) || nextLim > prevLim)
                {
                    cellLimit[src] = nextLim;
                    frontier.Enqueue(src);
                }
            }
        }

        var pressed = false;
        foreach (var ((pm, p), maxTick) in chainMaxTick)
        {
            for (var t = Window.First; t <= maxTick; t++)
            {
                if (t > 0 && before.TendencyBlockedAt(t, pm, p))
                {
                    pressed = true;
                    break;
                }
            }
            if (pressed)
                break;
        }
        return VesselReadingResult.Of(Agency == VesselAgency.Let ? pressed : !pressed);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Before, After];
}

/// <summary>"Despite": in the <paramref name="Factual"/> case the outcome occurs while <paramref name="Opposition"/> is Met
/// (active resistance present), AND in the <paramref name="Unopposed"/> case the outcome also occurs, no later.
/// If removing the resistance stops the outcome, the "resistance" was in fact a cause, and Despite is Unmet.</summary>
public sealed record VesselDespite(
    VesselTickPredicate Outcome,
    VesselTickWindow Window,
    VesselReading Opposition,
    VesselIntervention Factual,
    VesselIntervention Unopposed) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var f = ctx.Case(Factual);
        var u = ctx.Case(Unopposed);
        if (CaseGate(f) is { } g1) return g1;
        if (CaseGate(u) is { } g2) return g2;
        var occF = Occurs(Outcome, f, Window);
        var occU = Occurs(Outcome, u, Window);
        var all = VesselKleene.All([occF, Opposition.Evaluate(ctx), occU]);
        if (!all.IsMet)
            return all;
        return VesselReadingResult.Of(occU.WitnessTick!.Value <= occF.WitnessTick!.Value, occF.WitnessTick);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Factual, Unopposed, .. Opposition.Interventions()];
}

/// <summary>One alternative candidate cause for <see cref="VesselBecause"/>: the case with ONLY the alternative removed
/// (the examined cause acting alone) and the case with BOTH removed.</summary>
public sealed record VesselAlternativeCause(VesselIntervention WithoutAlternative, VesselIntervention WithoutBoth);

/// <summary>"Because" (counterfactual necessity with an overdetermination guard): the outcome occurs in
/// <paramref name="Factual"/>; removing the cause (<paramref name="WithoutCause"/>) stops it → Met. If it still occurs,
/// and for some alternative the examined cause is SUFFICIENT alone (outcome occurs with only the alternative removed)
/// while removing both stops it, two independently sufficient causes were present → Unknown(Overdetermined).
/// Otherwise (the examined cause is not necessary and never sufficient alone) → Unmet.</summary>
public sealed record VesselBecause(
    VesselTickPredicate Outcome,
    VesselTickWindow Window,
    VesselIntervention Factual,
    VesselIntervention WithoutCause,
    IReadOnlyList<VesselAlternativeCause> Alternatives) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var f = ctx.Case(Factual);
        var w = ctx.Case(WithoutCause);
        if (CaseGate(f) is { } g1) return g1;
        if (CaseGate(w) is { } g2) return g2;
        var occF = Occurs(Outcome, f, Window);
        if (!occF.IsMet)
            return occF;
        var occW = Occurs(Outcome, w, Window);
        if (occW.IsUnmet)
            return VesselReadingResult.Met(occF.WitnessTick);
        if (occW.IsUnknown)
            return occW;
        var cause = VesselUnknownCause.None;
        foreach (var alt in Alternatives)
        {
            var alone = ctx.Case(alt.WithoutAlternative);
            var neither = ctx.Case(alt.WithoutBoth);
            var gate = CaseGate(alone) ?? CaseGate(neither);
            if (gate is { } ga)
            {
                if (cause == VesselUnknownCause.None) cause = ga.Cause;
                continue;
            }
            var sufficientAlone = Occurs(Outcome, alone, Window);
            var stoppedByBoth = VesselKleene.Not(Occurs(Outcome, neither, Window));
            var over = VesselKleene.And(sufficientAlone, stoppedByBoth);
            if (over.IsMet)
                return VesselReadingResult.Unknown(VesselUnknownCause.Overdetermined);
            if (over.IsUnknown && cause == VesselUnknownCause.None)
                cause = over.Cause;
        }
        return cause != VesselUnknownCause.None ? VesselReadingResult.Unknown(cause) : VesselReadingResult.Unmet();
    }
    public override IEnumerable<VesselIntervention> Interventions() =>
        [Factual, WithoutCause, .. Alternatives.SelectMany(a => new[] { a.WithoutAlternative, a.WithoutBoth })];
}

/// <summary>Instrumental "with": in <paramref name="Factual"/> the outcome occurs while the catalyst cell holds at least one unit
/// whose count stays EXACTLY constant over the window (never consumed, never departs); in <paramref name="WithoutCatalyst"/>
/// the outcome does not occur.</summary>
public sealed record VesselWithInstrument(
    VesselTickPredicate Outcome,
    VesselTickWindow Window,
    VesselCellAt Catalyst,
    VesselIntervention Factual,
    VesselIntervention WithoutCatalyst) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var f = ctx.Case(Factual);
        var w = ctx.Case(WithoutCatalyst);
        if (CaseGate(f) is { } g1) return g1;
        if (CaseGate(w) is { } g2) return g2;
        var c0 = f.Count(Window.First, Catalyst.Machine, Catalyst.Cell, null, out var n0);
        if (c0 != VesselUnknownCause.None)
            return VesselReadingResult.Unknown(c0);
        var conserved = VesselKleene.All(
            Ticks(Window).Select(t => new VesselCountIn(Catalyst.Machine, Catalyst.Cell, n0, n0).At(f, t))
                .Prepend(VesselReadingResult.Of(n0 >= 1)));
        var departed = Occurs(new VesselDeparture(Catalyst.Machine, Catalyst.Cell), f, Window);
        return VesselKleene.All(
        [
            Occurs(Outcome, f, Window),
            conserved,
            VesselKleene.Not(departed),
            VesselKleene.Not(Occurs(Outcome, w, Window))
        ]);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Factual, WithoutCatalyst];
}

/// <summary>"Without" (accompanying absence): the outcome occurs in the case while the instrument cell is empty throughout the window.</summary>
public sealed record VesselWithoutInstrument(
    VesselTickPredicate Outcome,
    VesselTickWindow Window,
    VesselCellAt Instrument,
    VesselIntervention? Case = null) : VesselReading
{
    public override VesselReadingResult Evaluate(VesselReadingContext ctx)
    {
        var obs = ctx.Case(Or(Case));
        if (CaseGate(obs) is { } g) return g;
        var absent = VesselKleene.All(Ticks(Window).Select(t => new VesselCountIn(Instrument.Machine, Instrument.Cell, null, 0).At(obs, t)));
        return VesselKleene.All([absent, Occurs(Outcome, obs, Window)]);
    }
    public override IEnumerable<VesselIntervention> Interventions() => [Or(Case)];
}
