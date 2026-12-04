using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Structural wiring family in the blind forward motif grammar.</summary>
public enum VesselMotifFamily
{
    OneSharedStore,
    TwoSeparateStores,
    TwoStoresSharedGate,
    DecoySingleOutletOnly
}

/// <summary>Bounded, domain-independent motif grammar for forward structural abduction.</summary>
public sealed record VesselMotifGrammar(
    IReadOnlyList<int> Caps,
    bool IncludeLoadPort = true,
    int MaxSpareCouplings = 1,
    int LoadTriggerThreshold = 1,
    int MaxCandidates = 64);

/// <summary>One generated motif candidate with its family, element complexity, store cells (for probe-only stock dosing),
/// and optional rupture coupling metadata.</summary>
public sealed record VesselMotifCandidate(
    VesselMotifFamily Family,
    bool HasLatchedRupture,
    bool HasStatelessLeak,
    int StoreCap,
    int ElementCount,
    VesselMachine Machine,
    VesselBodyKey Key,
    IReadOnlyList<int> StoreCells,
    int Outlet1PortLane,
    int Outlet2PortLane,
    int? LoadPortLane,
    int Req1Socket,
    int Req2Socket,
    int EnableSocket);

/// <summary>One behavioral observation (positive affordance or negative avoidance/co-failure) that forward candidates must explain.</summary>
public sealed record VesselForwardObservation(
    VesselFacetSlice Slice,
    Func<VesselMotifCandidate, VesselFacetBinding> BindCandidate,
    VesselAffordance ExpectedVerdict,
    int DosePerStore = 3,
    bool RequirePersistentDamage = false,
    int PersistenceLoadAmount = 2);

public enum VesselPredictionKind
{
    Agreed,
    PossibleBreak,
    Ambiguous,
    Unresolved
}

public sealed record VesselEnsemblePrediction(
    VesselPredictionKind Kind,
    VesselAffordance? Verdict,
    int SupportingCount,
    int ResistingCount,
    int BreakingCount,
    int UntestedCount);

/// <summary>Result of bounded forward abduction: retains minimal representative(s) of EVERY fitting family
/// rather than collapsing distinct topologies to one lowest element count.</summary>
public sealed record VesselForwardSynthesisResult(
    IReadOnlyList<VesselMotifCandidate> SurvivingClass,
    int CandidatesEvaluated,
    bool Truncated,
    bool MeterExhausted);

/// <summary>Blind, bounded forward motif enumerator and conservative ensemble predictor.
/// Every candidate is judged strictly through <see cref="VesselHarness.Evaluate"/> / <see cref="VesselCertify.Path"/>.</summary>
public static class VesselMotifEnumerator
{
    /// <summary>Enumerates all unique structural motifs in <paramref name="grammar"/> up to <c>MaxCandidates</c>.</summary>
    public static (IReadOnlyList<VesselMotifCandidate> Candidates, bool Truncated) Enumerate(VesselMotifGrammar grammar)
    {
        var list = new List<VesselMotifCandidate>();
        var seenStruct = new HashSet<string>(StringComparer.Ordinal);
        var truncated = false;

        bool TryAdd(VesselMotifCandidate cand)
        {
            if (list.Count >= grammar.MaxCandidates)
            {
                truncated = true;
                return false;
            }
            if (!cand.Key.Unique && !seenStruct.Add(cand.Key.Structure))
                return true;
            list.Add(cand);
            return true;
        }

        VesselMotifFamily[] families =
        [
            VesselMotifFamily.OneSharedStore,
            VesselMotifFamily.TwoSeparateStores,
            VesselMotifFamily.TwoStoresSharedGate,
            VesselMotifFamily.DecoySingleOutletOnly
        ];

        // Variant codes: 0 = clean, 1 = latched P~ rupture (when MaxSpareCouplings >= 1), 2 = stateless gated leak (near-miss)
        var variants = new List<int> { 0 };
        if (grammar.IncludeLoadPort && grammar.MaxSpareCouplings >= 1)
        {
            variants.Add(1);
            variants.Add(2);
        }

        foreach (var cap in grammar.Caps)
        {
            if (cap < 1)
                continue;
            foreach (var variant in variants)
            {
                foreach (var family in families)
                {
                    var cand = BuildMotif(family, cap, grammar.IncludeLoadPort, variant, grammar.LoadTriggerThreshold);
                    if (!TryAdd(cand))
                        return (list, truncated);
                }
            }
        }

        return (list, truncated);
    }

    /// <summary>Synthesizes the surviving class of candidate bodies explaining every observation in <paramref name="observations"/>.
    /// Keeps the minimal-element representative(s) of EVERY fitting family so rival topologies (e.g., 1 shared store,
    /// 2 separate stores, 2 stores behind 1 shared gate) are preserved until a discriminating experiment splits them.</summary>
    public static VesselForwardSynthesisResult Synthesize(
        VesselMotifGrammar grammar,
        IReadOnlyList<VesselForwardObservation> observations,
        IVesselReplayMeter? meter = null)
    {
        foreach (var obs in observations)
        {
            if (obs.ExpectedVerdict == VesselAffordance.Untested)
                throw new ArgumentException("Forward observation cannot require Untested as a matched target verdict.", nameof(observations));
        }

        var (candidates, enumTruncated) = Enumerate(grammar);
        var evaluated = 0;
        var exhausted = false;
        var anyCandidateUnresolved = false;
        var rawSurvivors = new List<VesselMotifCandidate>();

        foreach (var cand in candidates)
        {
            if (meter is { Exhausted: true })
            {
                exhausted = true;
                break;
            }
            evaluated++;

            var fitsAll = true;
            foreach (var obs in observations)
            {
                var binding = obs.BindCandidate(cand);
                var dose = BuildStoreDose(cand, obs.DosePerStore);
                var noun = new VesselNoun(VesselNounRef.Single(0));
                var run = VesselHarness.Evaluate(
                    [cand.Machine], noun, obs.Slice, binding,
                    useMode: VesselSliceUse.OnInstance,
                    bodyDose: dose,
                    meter: meter);

                if (run.Classification.MeterExhausted)
                {
                    exhausted = true;
                    fitsAll = false;
                    break;
                }

                if (run.Classification.Verdict == VesselAffordance.Untested)
                {
                    anyCandidateUnresolved = true;
                    fitsAll = false;
                    break;
                }

                if (run.Classification.Verdict != obs.ExpectedVerdict)
                {
                    fitsAll = false;
                    break;
                }

                if (obs.RequirePersistentDamage)
                {
                    if (cand.LoadPortLane is null)
                    {
                        fitsAll = false;
                        break;
                    }
                    var loadCell = cand.Machine.Port[cand.LoadPortLane.Value].Index;
                    var monitoredStore = cand.StoreCells[^1];
                    var rec = VesselHarness.ProbeRecoveryPersistence(
                        cand.Machine, loadCell, monitoredStore,
                        loadAmount: obs.PersistenceLoadAmount,
                        driveOffTick: 3, refillTick: 4, horizon: 7, meter: meter);
                    if (rec.MeterExhausted)
                    {
                        exhausted = true;
                        fitsAll = false;
                        break;
                    }
                    if (rec.Unresolved || !rec.PersistsAfterRecovery)
                    {
                        fitsAll = false;
                        break;
                    }
                }
            }

            if (exhausted)
                break;
            if (fitsAll)
                rawSurvivors.Add(cand);
        }

        // Retain minimal-element representative(s) per (Family, HasLatchedRupture, HasStatelessLeak) so unobserved
        // rupture/leak hypotheses are NEVER pruned by element count before a load probe disproves them (zero false-safe!).
        var kept = new List<VesselMotifCandidate>();
        foreach (var group in rawSurvivors.GroupBy(c => (c.Family, c.HasLatchedRupture, c.HasStatelessLeak)))
        {
            var minElem = group.Min(c => c.ElementCount);
            foreach (var c in group.Where(x => x.ElementCount == minElem))
                kept.Add(c);
        }

        return new VesselForwardSynthesisResult(kept, evaluated, enumTruncated || exhausted || anyCandidateUnresolved, exhausted);
    }

    /// <summary>Conservative ensemble prediction over a surviving class.
    /// Guarantees ZERO false-safe (<c>Agreed(Supports)</c>) predictions: returns <c>Agreed(Supports)</c> ONLY when
    /// coverage is complete (<paramref name="classTruncated"/> is false) and EVERY surviving member gives <c>Supports</c>.</summary>
    public static VesselEnsemblePrediction PredictAcrossClass(
        IReadOnlyList<VesselMotifCandidate> survivingClass,
        bool classTruncated,
        VesselFacetSlice querySlice,
        Func<VesselMotifCandidate, VesselFacetBinding> bindCandidate,
        int dosePerStore = 3,
        IVesselReplayMeter? meter = null)
    {
        if (survivingClass.Count == 0)
            return new VesselEnsemblePrediction(VesselPredictionKind.Unresolved, null, 0, 0, 0, 0);

        var sup = 0;
        var res = 0;
        var brk = 0;
        var unt = 0;

        foreach (var cand in survivingClass)
        {
            var dose = BuildStoreDose(cand, dosePerStore);
            var run = VesselHarness.Evaluate(
                [cand.Machine], new VesselNoun(VesselNounRef.Single(0)),
                querySlice, bindCandidate(cand),
                useMode: VesselSliceUse.OnInstance,
                bodyDose: dose,
                meter: meter);

            switch (run.Classification.Verdict)
            {
                case VesselAffordance.Supports: sup++; break;
                case VesselAffordance.Resists: res++; break;
                case VesselAffordance.Breaks: brk++; break;
                default: unt++; break;
            }
        }

        // Any Breaks member -> never safe!
        if (brk > 0)
        {
            return brk == survivingClass.Count && !classTruncated
                ? new VesselEnsemblePrediction(VesselPredictionKind.Agreed, VesselAffordance.Breaks, sup, res, brk, unt)
                : new VesselEnsemblePrediction(VesselPredictionKind.PossibleBreak, VesselAffordance.Breaks, sup, res, brk, unt);
        }

        if (classTruncated || unt > 0)
            return new VesselEnsemblePrediction(VesselPredictionKind.Unresolved, null, sup, res, brk, unt);

        if (sup == survivingClass.Count)
            return new VesselEnsemblePrediction(VesselPredictionKind.Agreed, VesselAffordance.Supports, sup, res, brk, unt);
        if (res == survivingClass.Count)
            return new VesselEnsemblePrediction(VesselPredictionKind.Agreed, VesselAffordance.Resists, sup, res, brk, unt);

        return new VesselEnsemblePrediction(VesselPredictionKind.Ambiguous, null, sup, res, brk, unt);
    }

    public static IReadOnlyList<VesselTimedEdit> BuildStoreDose(VesselMotifCandidate cand, int dosePerStore)
    {
        if (dosePerStore <= 0)
            return [];
        var edits = new List<VesselTimedEdit>(cand.StoreCells.Count);
        foreach (var sc in cand.StoreCells)
        {
            var amt = dosePerStore <= cand.StoreCap ? dosePerStore : cand.StoreCap;
            edits.Add(new VesselTimedEdit(0, 0, $"fill {sc} {amt}"));
        }
        return edits;
    }

    private static VesselMotifCandidate BuildMotif(
        VesselMotifFamily family,
        int cap,
        bool includeLoadPort,
        int variant,
        int loadThreshold)
    {
        var m = new VesselMachine(orient: 1);
        var storeCells = new List<int>();

        // c0: outlet 1 handoff cell (cap = cap, init 0)
        // c1: outlet 2 handoff cell (cap = cap, init 0)
        m.Cap.Add(cap); m.InitialN.Add(0);
        m.Cap.Add(cap); m.InitialN.Add(0);

        // Optional c2: load cell (cap = cap + 1, init 0)
        int? loadCell = null;
        if (includeLoadPort)
        {
            loadCell = m.Cap.Count;
            m.Cap.Add(cap + 1);
            m.InitialN.Add(0);
        }

        // Store cell(s)
        int store1, store2;
        if (family is VesselMotifFamily.OneSharedStore or VesselMotifFamily.DecoySingleOutletOnly)
        {
            store1 = m.Cap.Count;
            m.Cap.Add(cap);
            m.InitialN.Add(0);
            store2 = store1;
            storeCells.Add(store1);
        }
        else
        {
            store1 = m.Cap.Count;
            m.Cap.Add(cap);
            m.InitialN.Add(0);
            store2 = m.Cap.Count;
            m.Cap.Add(cap);
            m.InitialN.Add(0);
            storeCells.Add(store1);
            storeCells.Add(store2);
        }

        // Formal signal sockets: K0 = req1, K1 = req2, K2 = shared enable
        m.Sockets.Add(VesselEndpoint.Unbound); // K0
        m.Sockets.Add(VesselEndpoint.Unbound); // K1
        m.Sockets.Add(VesselEndpoint.Unbound); // K2

        var posMask = VesselWords.Bit(VesselWords.After);
        var gates1 = new List<VesselGate> { new(new VesselRef(VesselRefKind.Socket, 0), posMask, Certain: true) };
        var gates2 = new List<VesselGate> { new(new VesselRef(VesselRefKind.Socket, 1), posMask, Certain: true) };
        if (family == VesselMotifFamily.TwoStoresSharedGate)
        {
            gates1.Add(new VesselGate(new VesselRef(VesselRefKind.Socket, 2), posMask, Certain: true));
            gates2.Add(new VesselGate(new VesselRef(VesselRefKind.Socket, 2), posMask, Certain: true));
        }

        m.Pipes.Add(new VesselPipe(store1, 0, width: 1, cost: 1, use: null, neg: false, gates: gates1, spare: false, recruit: null));
        if (family != VesselMotifFamily.DecoySingleOutletOnly)
            m.Pipes.Add(new VesselPipe(store2, 1, width: 1, cost: 1, use: null, neg: false, gates: gates2, spare: false, recruit: null));

        var hasLatched = false;
        var hasStateless = false;
        if (variant != 0 && loadCell is int lc)
        {
            var extCell = m.Cap.Count;
            m.Cap.Add(null);
            m.InitialN.Add(0);
            var markIdx = m.Marks.Count;
            m.Marks.Add(new VesselMark(VesselMarkKind.Read, atom: $"n{lc}", markInt: loadThreshold));
            var trig = new VesselGate(new VesselRef(VesselRefKind.Landmark, markIdx), posMask, Certain: true);

            if (variant == 1)
            {
                // Latched P~ rupture draining store2 to exterior when load exceeds loadThreshold!
                m.Pipes.Add(new VesselPipe(store2, extCell, width: cap, cost: 1, use: null, neg: false, gates: [], spare: true, recruit: [trig]));
                hasLatched = true;
            }
            else if (variant == 2)
            {
                // Stateless gated leak (near-miss: stops once load is removed!)
                m.Pipes.Add(new VesselPipe(store2, extCell, width: cap, cost: 1, use: null, neg: false, gates: [trig], spare: false, recruit: null));
                hasStateless = true;
            }
        }

        // Publish ports: O[0] = c0 (out1), O[1] = c1 (out2), optional O[2] = loadCell
        m.Port.Add(new VesselRef(VesselRefKind.Cell, 0));
        m.Port.Add(new VesselRef(VesselRefKind.Cell, 1));
        int? loadPortLane = null;
        if (loadCell is int lCell)
        {
            loadPortLane = m.Port.Count;
            m.Port.Add(new VesselRef(VesselRefKind.Cell, lCell));
        }

        var elemCount = m.Cap.Count + m.Pipes.Count + m.Marks.Count + m.Pipes.Sum(p => p.Gates.Count + (p.Recruit?.Count ?? 0));
        var key = VesselBodyKey.Compute(m);

        return new VesselMotifCandidate(
            family, hasLatched, hasStateless, cap, elemCount, m, key, storeCells,
            Outlet1PortLane: 0, Outlet2PortLane: 1, LoadPortLane: loadPortLane,
            Req1Socket: 0, Req2Socket: 1, EnableSocket: 2);
    }
}
