using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Four-valued open-world affordance verdict.
/// <see cref="Untested"/> represents absence of applicable evidence and is NEVER stored as a witness.</summary>
public enum VesselAffordance
{
    Untested,
    Supports,
    Resists,
    Breaks
}

/// <summary>Scope of an earned witness: isolated harness probe vs. in-scene certification.</summary>
public enum VesselWitnessScope
{
    Harness,
    Scene
}

/// <summary>Typed structural cause for a <see cref="VesselAffordance.Resists"/> witness (zero English parsing).</summary>
public enum VesselResistCause
{
    BlockedByRoom,
    RoomShort,
    ShortAtSource,
    GateClosed,
    DeadlineMissed,
    ExcessFlow,
    PortMismatch,
    Other
}

/// <summary>Typed structural kind of collateral harm observed on a driven run relative to its matched no-drive control.</summary>
public enum VesselBreakKind
{
    NormativeDeviation,
    ProtectedDeviation,
    Rupture,
    ExteriorLoss,
    PersistentDamage,
    Contamination,
    IdentitySwap
}

/// <summary>One concrete collateral event witnessed on a body site during a driven run.</summary>
public sealed record VesselCollateral(
    VesselBreakKind Kind,
    int Machine,
    VesselRef Site,
    int FirstTick,
    int? PipeIndex = null);

/// <summary>Compact, scoped witness earned through <see cref="Plan.VesselCertify.Path"/>.
/// Holds NO full episode trace and NEVER stores <see cref="VesselAffordance.Untested"/>.</summary>
public sealed record VesselAffordanceWitness(
    VesselAffordance Verdict,
    VesselWitnessScope Scope,
    bool Readied,
    bool ResponseMet,
    VesselResistCause? Resist,
    IReadOnlyList<VesselCollateral> Collateral,
    int Horizon,
    uint WorldRevision,
    uint ControlWorldRevision);

/// <summary>Exact lens-free canonical key of a compiled facet slice.</summary>
public readonly record struct VesselSliceKey(string Value);

/// <summary>Exact bound-context lookup key for the sparse profile ledger.
/// Protected claims are intentionally NOT in the key so one witness serves callers with different protection policies.</summary>
public readonly record struct VesselProfileKey(
    VesselBodyKey Body,
    VesselSliceKey Slice,
    string FacetMap);

/// <summary>Summary of applicable witnesses at a requested horizon and optional scene revision.</summary>
public sealed record VesselAffordanceSummary(
    VesselAffordance Verdict,
    bool Readied,
    int WitnessCount,
    bool Contradicted,
    IReadOnlyList<VesselCollateral> Collateral,
    VesselResistCause? Resist);

/// <summary>Sparse, lazy, append-only witness ledger.
/// Missing keys or insufficient horizons always summarize to <see cref="VesselAffordance.Untested"/>.
/// Never overwrites a witnessed <see cref="VesselAffordance.Breaks"/> with a later pass;
/// keys with <see cref="VesselBodyKey.Unique"/> never share across distinct instances.</summary>
public sealed class VesselProfileStore
{
    public const int DefaultMaxWitnessesPerKey = 64;
    private readonly int _maxWitnessesPerKey;
    private readonly Dictionary<VesselProfileKey, List<VesselAffordanceWitness>> _entries = [];

    public VesselProfileStore(int maxWitnessesPerKey = DefaultMaxWitnessesPerKey) =>
        _maxWitnessesPerKey = maxWitnessesPerKey > 0 ? maxWitnessesPerKey : DefaultMaxWitnessesPerKey;

    public int KeyCount => _entries.Count;

    public int TotalWitnessCount
    {
        get
        {
            var sum = 0;
            foreach (var list in _entries.Values)
                sum += list.Count;
            return sum;
        }
    }

    public IReadOnlyList<VesselAffordanceWitness> Witnesses(VesselProfileKey key) =>
        _entries.TryGetValue(key, out var list) ? list : [];

    public void Record(VesselProfileKey key, VesselAffordanceWitness witness)
    {
        if (witness.Verdict == VesselAffordance.Untested)
            throw new ArgumentException("Untested represents absence of evidence and must never be stored.", nameof(witness));

        if (!_entries.TryGetValue(key, out var list))
        {
            list = [];
            _entries[key] = list;
        }

        // Deduplicate exact identical witnesses so repeated queries never bloat the ledger!
        foreach (var existing in list)
        {
            if (WitnessEquals(existing, witness))
                return;
        }

        // Enforce per-key cap without ever evicting a Breaks witness!
        if (list.Count >= _maxWitnessesPerKey)
        {
            var evictIdx = list.FindIndex(w => w.Verdict != VesselAffordance.Breaks);
            if (evictIdx < 0)
            {
                if (witness.Verdict != VesselAffordance.Breaks)
                    return;
                list.RemoveAt(0);
            }
            else
            {
                list.RemoveAt(evictIdx);
            }
        }
        list.Add(witness);
    }

    private static bool WitnessEquals(VesselAffordanceWitness a, VesselAffordanceWitness b) =>
        a.Verdict == b.Verdict
        && a.Scope == b.Scope
        && a.Readied == b.Readied
        && a.ResponseMet == b.ResponseMet
        && a.Resist == b.Resist
        && a.Horizon == b.Horizon
        && a.WorldRevision == b.WorldRevision
        && a.ControlWorldRevision == b.ControlWorldRevision
        && a.Collateral.Count == b.Collateral.Count
        && a.Collateral.SequenceEqual(b.Collateral);

    /// <summary>Summarizes applicable witnesses for <paramref name="key"/> at <paramref name="requiredHorizon"/>.
    /// <list type="bullet">
    /// <item>Witnesses with <c>Horizon &lt; requiredHorizon</c> do NOT vouch for longer horizons.</item>
    /// <item><see cref="VesselWitnessScope.Scene"/> witnesses apply ONLY when <paramref name="sceneRevision"/> matches.</item>
    /// <item><see cref="VesselAffordance.Breaks"/> dominates (marking <c>Contradicted</c> if <c>Supports</c> also exists).</item>
    /// <item><see cref="VesselAffordance.Resists"/> dominates <see cref="VesselAffordance.Supports"/> (marking <c>Contradicted</c> if both exist).</item>
    /// </list></summary>
    public VesselAffordanceSummary Summarize(
        VesselProfileKey key,
        int requiredHorizon,
        uint? sceneRevision = null,
        VesselWitnessScope? restrictScope = null)
    {
        if (!_entries.TryGetValue(key, out var list) || list.Count == 0)
            return new VesselAffordanceSummary(VesselAffordance.Untested, false, 0, false, [], null);

        var applicable = new List<VesselAffordanceWitness>();
        foreach (var w in list)
        {
            if (restrictScope is VesselWitnessScope rs && w.Scope != rs)
                continue;
            if (w.Scope == VesselWitnessScope.Scene)
            {
                if (sceneRevision is null || w.WorldRevision != sceneRevision.Value)
                    continue;
            }
            if (w.Horizon < requiredHorizon)
                continue;
            applicable.Add(w);
        }

        if (applicable.Count == 0)
            return new VesselAffordanceSummary(VesselAffordance.Untested, false, 0, false, [], null);

        var hasBreaks = false;
        var hasResists = false;
        var hasSupports = false;
        var anyUnreadySupports = false;
        var anyReadySupports = false;
        VesselResistCause? firstResist = null;
        var collateral = new List<VesselCollateral>();

        foreach (var w in applicable)
        {
            switch (w.Verdict)
            {
                case VesselAffordance.Breaks:
                    hasBreaks = true;
                    collateral.AddRange(w.Collateral);
                    firstResist ??= w.Resist;
                    break;
                case VesselAffordance.Resists:
                    hasResists = true;
                    firstResist ??= w.Resist;
                    break;
                case VesselAffordance.Supports:
                    hasSupports = true;
                    if (w.Readied) anyUnreadySupports = true;
                    else anyReadySupports = true;
                    break;
            }
        }

        if (hasBreaks)
        {
            return new VesselAffordanceSummary(
                VesselAffordance.Breaks,
                Readied: false,
                WitnessCount: applicable.Count,
                Contradicted: hasSupports,
                Collateral: collateral,
                Resist: firstResist);
        }

        if (hasResists)
        {
            return new VesselAffordanceSummary(
                VesselAffordance.Resists,
                Readied: false,
                WitnessCount: applicable.Count,
                Contradicted: hasSupports,
                Collateral: [],
                Resist: firstResist);
        }

        return new VesselAffordanceSummary(
            VesselAffordance.Supports,
            Readied: !anyReadySupports && anyUnreadySupports,
            WitnessCount: applicable.Count,
            Contradicted: false,
            Collateral: [],
            Resist: null);
    }
}
