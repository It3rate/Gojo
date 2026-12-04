using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

public enum VesselBodyRoleClass
{
    Ready,
    RightStructureUnready,
    WrongStructure,
    Breaks,
    Undetermined
}

public sealed record VesselBodyRoleClassification(
    int PoolIndex,
    VesselBodyKey Key,
    VesselBodyRoleClass Class,
    bool PartnerRoomUnready,
    bool ReadinessMenuExhausted,
    bool CoReferenceVerified,
    VesselResistCause? AsIsResistCause,
    bool MeterExhausted);

/// <summary>One minimal discriminating role contract with each retained literal justified by a concrete negative index.</summary>
public sealed record VesselRoleContract(
    IReadOnlyList<VesselAtomLiteral> Literals,
    IReadOnlyDictionary<VesselAtomLiteral, int> JustifyingNegatives)
{
    public bool Matches(VesselMachine body, VesselFacetSlice slice, VesselFacetBinding binding)
    {
        foreach (var lit in Literals)
        {
            var actual = VesselRoleAtomExtractor.Evaluate(body, slice, binding, lit.Atom);
            if (actual != lit.Positive)
                return false;
        }
        return true;
    }
}

public sealed record VesselCoarseFailurePair(int PositivePoolIndex, int NegativePoolIndex);

/// <summary>Result of readiness-factored S/G version-space role induction with explicit closure and truncation flags.</summary>
public sealed record VesselRoleInductionResult(
    IReadOnlyList<VesselBodyRoleClassification> Classifications,
    IReadOnlyList<VesselAtomLiteral> SpecificBoundaryS,
    IReadOnlyList<VesselRoleContract> MinimalContractsG,
    bool ClosurePassed,
    IReadOnlyList<VesselCoarseFailurePair> CoarseFailurePairs,
    bool VersionSpaceTruncated,
    bool MeterExhausted);

/// <summary>Result of finite scoped Galois round-trip verification:
/// induces <c>G</c> → checks extent closure <c>A'' == A</c> → verifies held-out bodies &amp; synthesized bodies.</summary>
public sealed record VesselGaloisRoundTripResult(
    VesselRoleInductionResult TrainingInduction,
    bool ExtentClosedAndIdempotent,
    int HeldOutCorrect,
    int HeldOutTotal,
    int HeldOutFalseSafe,
    int HeldOutUndetermined,
    int SynthesizedSound,
    int SynthesizedTotal,
    bool ReInducedRecoversExtent,
    bool MeterExhausted);

/// <summary>Readiness-factored reverse verb-role inducer (Fork G).
/// Separates source stock unreadiness and partner receiver fullness from wrong structure, verifies source/outlet
/// transfer co-reference on <see cref="VesselAcceptedTransfer"/>, keeps all tied minimal S/G contracts up to cap,
/// and reports atom-language coarseness honestly instead of guessing.</summary>
public static class VesselRoleInduction
{
    public const int DefaultMaxContracts = 256;

    public static VesselBodyRoleClassification ClassifyBody(
        int poolIndex,
        VesselMachine body,
        VesselFacetSlice slice,
        VesselFacetBinding binding,
        int? sourcePortIndex = null,
        int sourcePrepDose = 2,
        int? partnerReceiverMachineInDrivers = null,
        int? partnerReceiverCell = null,
        (int HoldPort, int OutPort)? coRefPorts = null,
        IVesselReplayMeter? meter = null)
    {
        var key = VesselBodyKey.Compute(body);
        var noun = new VesselNoun(VesselNounRef.Single(0));

        // 1. Run as-is
        var asIs = VesselHarness.Evaluate([body], noun, slice, binding, useMode: VesselSliceUse.OnInstance, meter: meter);
        if (asIs.Classification.MeterExhausted)
            return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Undetermined, false, false, false, null, MeterExhausted: true);

        if (asIs.Classification.Verdict == VesselAffordance.Breaks)
            return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Breaks, false, false, false, asIs.Classification.Resist, false);

        if (asIs.Classification.Verdict == VesselAffordance.Untested)
            return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Undetermined, false, false, false, null, false);

        if (asIs.Classification.Verdict == VesselAffordance.Supports)
        {
            var coRefOk = VerifyTransferCoReference(body, slice, binding, asIs.DrivenCert, coRefPorts);
            return new VesselBodyRoleClassification(
                poolIndex, key,
                coRefOk ? VesselBodyRoleClass.Ready : VesselBodyRoleClass.WrongStructure,
                PartnerRoomUnready: false,
                ReadinessMenuExhausted: false,
                CoReferenceVerified: coRefOk,
                AsIsResistCause: null,
                MeterExhausted: false);
        }

        // 2. As-is Resists -> factor out (A) source-local stock readiness and (B) full-receiver partner contrast!
        var cause = asIs.Classification.Resist;
        var events = asIs.DrivenCert?.Pressures.Count > 0 ? asIs.DrivenCert.Pressures[0]?.Events : null;
        var sawShortAtSource = cause == VesselResistCause.ShortAtSource
            || (events is not null && events.Any(e => e.Kind == VesselPressureKind.ShortAtSource));
        var sawRoomBlock = cause is VesselResistCause.BlockedByRoom or VesselResistCause.RoomShort
            || (events is not null && events.Any(e => e.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomShort));

        var triedSourcePrep = false;
        var triedReceiverContrast = false;

        // (A) Source-local stock preparation (NEVER blanket fill-all-cells which activates decoys!)
        if (sawShortAtSource && sourcePortIndex is int srcPort)
        {
            var srcCell = ResolveBoundOwnedCell(body, slice, binding, srcPort);
            if (srcCell is int sc && body.Cap[sc] is int cap && cap >= 1)
            {
                triedSourcePrep = true;
                var doseAmt = sourcePrepDose <= cap ? sourcePrepDose : cap;
                var prep = new[] { new VesselTimedEdit(0, 0, $"fill {sc} {doseAmt}") };
                var readiedRun = VesselHarness.Evaluate(
                    [body], noun, slice, binding,
                    useMode: VesselSliceUse.OnInstance,
                    bodyDose: prep,
                    readied: true,
                    meter: meter);

                if (readiedRun.Classification.MeterExhausted)
                    return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Undetermined, false, false, false, cause, MeterExhausted: true);
                if (readiedRun.Classification.Verdict == VesselAffordance.Untested)
                    return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Undetermined, false, true, false, cause, false);
                if (readiedRun.Classification.Verdict == VesselAffordance.Breaks)
                    return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Breaks, false, false, false, cause, false);
                if (readiedRun.Classification.Verdict == VesselAffordance.Supports)
                {
                    var coRefOk = VerifyTransferCoReference(body, slice, binding, readiedRun.DrivenCert, coRefPorts);
                    return new VesselBodyRoleClassification(
                        poolIndex, key,
                        coRefOk ? VesselBodyRoleClass.RightStructureUnready : VesselBodyRoleClass.WrongStructure,
                        PartnerRoomUnready: false,
                        ReadinessMenuExhausted: false,
                        CoReferenceVerified: coRefOk,
                        AsIsResistCause: cause,
                        MeterExhausted: false);
                }
            }
        }

        // (B) Separate receiver-room contrast: full destination must NOT disqualify a valid source body!
        if (sawRoomBlock
            && partnerReceiverMachineInDrivers is int recvDrvM
            && partnerReceiverCell is int recvCell
            && recvDrvM >= 0 && recvDrvM < slice.Drivers.Count)
        {
            var contrastDrivers = slice.Drivers.Select(d => d.Clone()).ToList();
            if (recvCell >= 0 && recvCell < contrastDrivers[recvDrvM].InitialN.Count)
            {
                triedReceiverContrast = true;
                contrastDrivers[recvDrvM].InitialN[recvCell] = 0;
                var contrastSlice = slice with { Drivers = contrastDrivers };
                var contrastRun = VesselHarness.Evaluate(
                    [body], noun, contrastSlice, binding,
                    useMode: VesselSliceUse.OnInstance,
                    meter: meter);
                if (contrastRun.Classification.MeterExhausted)
                    return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Undetermined, false, false, false, cause, MeterExhausted: true);
                if (contrastRun.Classification.Verdict == VesselAffordance.Untested)
                    return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Undetermined, false, true, false, cause, false);
                if (contrastRun.Classification.Verdict == VesselAffordance.Breaks)
                    return new VesselBodyRoleClassification(poolIndex, key, VesselBodyRoleClass.Breaks, false, false, false, cause, false);
                if (contrastRun.Classification.Verdict == VesselAffordance.Supports)
                {
                    var coRefOk = VerifyTransferCoReference(body, contrastSlice, binding, contrastRun.DrivenCert, coRefPorts);
                    return new VesselBodyRoleClassification(
                        poolIndex, key,
                        coRefOk ? VesselBodyRoleClass.Ready : VesselBodyRoleClass.WrongStructure,
                        PartnerRoomUnready: true,
                        ReadinessMenuExhausted: false,
                        CoReferenceVerified: coRefOk,
                        AsIsResistCause: cause,
                        MeterExhausted: false);
                }
            }
        }

        // If a readiness blocker fired with NO applicable probe configured (or ambiguous Other), report Undetermined
        // with ReadinessMenuExhausted = true — NEVER silently misclassify as WrongStructure!
        // Note: on a slice that HAS a Material In port actively supplying stock (e.g., store-then-release),
        // ShortAtSource after receiving input means failure to retain stock (genuine WrongStructure, not empty start!).
        var sliceHasMaterialIn = slice.Ports.Any(p => p.Kind == VesselPortKind.Material && p.Dir == VesselPortDir.In);
        var unprobedShort = sawShortAtSource && !triedSourcePrep && sourcePortIndex is null && !sliceHasMaterialIn;
        var unprobedRoom = sawRoomBlock && !triedReceiverContrast && partnerReceiverMachineInDrivers is null;
        var menuExhausted = cause == VesselResistCause.Other
            || (unprobedShort && cause == VesselResistCause.ShortAtSource)
            || (unprobedRoom && cause is VesselResistCause.BlockedByRoom or VesselResistCause.RoomShort);
        if (menuExhausted)
        {
            return new VesselBodyRoleClassification(
                poolIndex, key,
                VesselBodyRoleClass.Undetermined,
                PartnerRoomUnready: false,
                ReadinessMenuExhausted: true,
                CoReferenceVerified: false,
                AsIsResistCause: cause,
                MeterExhausted: false);
        }

        return new VesselBodyRoleClassification(
            poolIndex, key,
            VesselBodyRoleClass.WrongStructure,
            PartnerRoomUnready: false,
            ReadinessMenuExhausted: false,
            CoReferenceVerified: false,
            AsIsResistCause: cause,
            MeterExhausted: false);
    }

    public static VesselRoleInductionResult Induce(
        IReadOnlyList<(VesselMachine Body, VesselFacetBinding Binding)> pool,
        VesselFacetSlice slice,
        IReadOnlyList<VesselRoleAtom> atomUniverse,
        int? sourcePortIndex = null,
        int sourcePrepDose = 2,
        int? partnerReceiverMachineInDrivers = null,
        int? partnerReceiverCell = null,
        (int HoldPort, int OutPort)? coRefPorts = null,
        int maxContracts = DefaultMaxContracts,
        IVesselReplayMeter? meter = null)
    {
        var classifications = new List<VesselBodyRoleClassification>(pool.Count);
        var exhausted = false;

        for (var i = 0; i < pool.Count; i++)
        {
            var cls = ClassifyBody(
                i, pool[i].Body, slice, pool[i].Binding,
                sourcePortIndex, sourcePrepDose,
                partnerReceiverMachineInDrivers, partnerReceiverCell,
                coRefPorts, meter);
            classifications.Add(cls);
            if (cls.MeterExhausted)
            {
                exhausted = true;
                break;
            }
        }

        var posIndices = new List<int>();
        var negIndices = new List<int>();
        foreach (var c in classifications)
        {
            if (c.Class is VesselBodyRoleClass.Ready or VesselBodyRoleClass.RightStructureUnready)
                posIndices.Add(c.PoolIndex);
            else if (c.Class is VesselBodyRoleClass.WrongStructure or VesselBodyRoleClass.Breaks)
                negIndices.Add(c.PoolIndex);
        }

        if (posIndices.Count == 0 || exhausted)
        {
            return new VesselRoleInductionResult(
                classifications, [], [], ClosurePassed: false, [], VersionSpaceTruncated: false, exhausted);
        }

        // Compute atom table [poolIdx, atomIdx]
        var vals = new bool[pool.Count, atomUniverse.Count];
        for (var i = 0; i < classifications.Count; i++)
        {
            for (var a = 0; a < atomUniverse.Count; a++)
                vals[i, a] = VesselRoleAtomExtractor.Evaluate(pool[i].Body, slice, pool[i].Binding, atomUniverse[a]);
        }

        // Specific boundary S (FCA intent A'): all signed literals true on EVERY positive!
        var sLiterals = new List<VesselAtomLiteral>();
        var sAtomIdx = new List<int>();
        for (var a = 0; a < atomUniverse.Count; a++)
        {
            var allTrue = posIndices.All(pi => vals[pi, a]);
            var allFalse = posIndices.All(pi => !vals[pi, a]);
            if (allTrue)
            {
                sLiterals.Add(new VesselAtomLiteral(atomUniverse[a], Positive: true));
                sAtomIdx.Add(a);
            }
            else if (allFalse)
            {
                sLiterals.Add(new VesselAtomLiteral(atomUniverse[a], Positive: false));
                sAtomIdx.Add(a);
            }
        }

        // Check FCA closure A'' == A over the classified pool: does any negative satisfy all of S?
        var coarsePairs = new List<VesselCoarseFailurePair>();
        foreach (var ni in negIndices)
        {
            var negMatchesS = true;
            for (var li = 0; li < sLiterals.Count; li++)
            {
                if (vals[ni, sAtomIdx[li]] != sLiterals[li].Positive)
                {
                    negMatchesS = false;
                    break;
                }
            }
            if (negMatchesS)
                coarsePairs.Add(new VesselCoarseFailurePair(posIndices[0], ni));
        }

        if (coarsePairs.Count > 0)
        {
            return new VesselRoleInductionResult(
                classifications, sLiterals, [], ClosurePassed: false, coarsePairs, VersionSpaceTruncated: false, exhausted);
        }

        if (negIndices.Count == 0)
        {
            return new VesselRoleInductionResult(
                classifications, sLiterals, [new VesselRoleContract([], new Dictionary<VesselAtomLiteral, int>())],
                ClosurePassed: true, [], VersionSpaceTruncated: false, exhausted);
        }

        // Keep only discriminating literals from S (those that reject >= 1 negative)
        var discLits = new List<(VesselAtomLiteral Lit, int AtomIdx, HashSet<int> RejectedNegs)>();
        for (var li = 0; li < sLiterals.Count; li++)
        {
            var aIdx = sAtomIdx[li];
            var pos = sLiterals[li].Positive;
            var rej = new HashSet<int>();
            foreach (var ni in negIndices)
            {
                if (vals[ni, aIdx] != pos)
                    rej.Add(ni);
            }
            if (rej.Count > 0)
                discLits.Add((sLiterals[li], aIdx, rej));
        }

        // Deduplicate literals with identical rejection sets? No — keep all distinct literals so tied minimal contracts are preserved!
        // Enumerate inclusion-minimal hitting sets of negIndices in increasing cardinality up to maxContracts.
        var minimalSets = new List<List<int>>();
        var truncated = false;
        var maxDepth = discLits.Count < 4 ? discLits.Count : 4;

        void SearchSubsets(int start, int targetSize, List<int> current, HashSet<int> covered)
        {
            if (truncated)
                return;
            if (current.Count == targetSize)
            {
                if (covered.Count != negIndices.Count)
                    return;
                // Check strict inclusion minimality against already-found smaller minimal sets
                foreach (var prev in minimalSets)
                {
                    if (prev.All(x => current.Contains(x)))
                        return;
                }
                if (minimalSets.Count >= maxContracts)
                {
                    truncated = true;
                    return;
                }
                minimalSets.Add([.. current]);
                return;
            }

            for (var i = start; i <= discLits.Count - (targetSize - current.Count); i++)
            {
                var nextCovered = new HashSet<int>(covered);
                nextCovered.UnionWith(discLits[i].RejectedNegs);
                if (nextCovered.Count == covered.Count)
                    continue; // Literal adds zero new excluded negatives -> cannot be part of a minimal hitting set!
                current.Add(i);
                SearchSubsets(i + 1, targetSize, current, nextCovered);
                current.RemoveAt(current.Count - 1);
                if (truncated)
                    return;
            }
        }

        for (var size = 1; size <= maxDepth && !truncated; size++)
        {
            SearchSubsets(0, size, [], []);
            // Stop immediately once we finish the first minimum-cardinality layer with valid contracts
            // so maxContracts only bounds true minimum-cardinality ties!
            if (minimalSets.Count > 0)
                break;
        }
        // If no hitting set was found within maxDepth while more literals remain, flag VersionSpaceTruncated honestly!
        if (minimalSets.Count == 0 && maxDepth < discLits.Count)
            truncated = true;

        // Keep globally smallest cardinality ties (plus any inclusion-minimal sets? Wait: keep smallest cardinality ties as G!)
        var contracts = new List<VesselRoleContract>();
        if (minimalSets.Count > 0)
        {
            var minCard = minimalSets.Min(s => s.Count);
            foreach (var set in minimalSets.Where(s => s.Count == minCard))
            {
                var lits = set.Select(i => discLits[i].Lit).ToList();
                var justifying = new Dictionary<VesselAtomLiteral, int>();
                foreach (var idx in set)
                {
                    // Find a negative excluded ONLY by discLits[idx] among the literals in set!
                    var othersCovered = new HashSet<int>();
                    foreach (var other in set)
                    {
                        if (other != idx)
                            othersCovered.UnionWith(discLits[other].RejectedNegs);
                    }
                    var uniqueNeg = discLits[idx].RejectedNegs.First(n => !othersCovered.Contains(n));
                    justifying[discLits[idx].Lit] = uniqueNeg;
                }
                contracts.Add(new VesselRoleContract(lits, justifying));
            }
        }

        return new VesselRoleInductionResult(
            classifications, sLiterals, contracts, ClosurePassed: true, [], truncated, exhausted);
    }

    /// <summary>Executes the finite scoped Galois round trip:
    /// (1) induces contract <c>G</c> on training pool, (2) verifies closure idempotence <c>A'' == A</c>,
    /// (3) evaluates held-out bodies against <c>G</c> vs. ground-truth harness (asserting 0 false-safe),
    /// (4) verifies synthesized candidates matching <c>G</c> are harness-sound and re-induction recovers the same extent.</summary>
    public static VesselGaloisRoundTripResult VerifyGaloisRoundTrip(
        IReadOnlyList<(VesselMachine Body, VesselFacetBinding Binding)> trainingPool,
        IReadOnlyList<(VesselMachine Body, VesselFacetBinding Binding)> heldOutPool,
        IReadOnlyList<(VesselMachine Body, VesselFacetBinding Binding)> candidateSynthPool,
        VesselFacetSlice slice,
        IReadOnlyList<VesselRoleAtom> atomUniverse,
        int? sourcePortIndex = null,
        int sourcePrepDose = 2,
        int? partnerReceiverMachineInDrivers = null,
        int? partnerReceiverCell = null,
        (int HoldPort, int OutPort)? coRefPorts = null,
        IVesselReplayMeter? meter = null)
    {
        var train = Induce(
            trainingPool, slice, atomUniverse,
            sourcePortIndex, sourcePrepDose,
            partnerReceiverMachineInDrivers, partnerReceiverCell,
            coRefPorts, meter: meter);

        if (!train.ClosurePassed || train.MinimalContractsG.Count == 0 || train.MeterExhausted)
        {
            return new VesselGaloisRoundTripResult(train, false, 0, heldOutPool.Count, 0, 0, 0, 0, false, train.MeterExhausted);
        }

        // Check FCA closure & idempotence on training pool: A'' == A and A''' == A'!
        var trainPosSet = train.Classifications
            .Where(c => c.Class is VesselBodyRoleClass.Ready or VesselBodyRoleClass.RightStructureUnready)
            .Select(c => c.PoolIndex)
            .ToHashSet();
        var sContract = new VesselRoleContract(train.SpecificBoundaryS, new Dictionary<VesselAtomLiteral, int>());
        var extentOfS = new HashSet<int>();
        for (var i = 0; i < trainingPool.Count; i++)
        {
            if (sContract.Matches(trainingPool[i].Body, slice, trainingPool[i].Binding))
                extentOfS.Add(i);
        }
        var closedAndIdempotent = extentOfS.SetEquals(trainPosSet);
        if (closedAndIdempotent)
        {
            // Verify A''' == A': intent of extentOfS equals SpecificBoundaryS!
            var intentOfExtent = new HashSet<VesselAtomLiteral>();
            foreach (var atom in atomUniverse)
            {
                var allT = extentOfS.All(idx => VesselRoleAtomExtractor.Evaluate(trainingPool[idx].Body, slice, trainingPool[idx].Binding, atom));
                var allF = extentOfS.All(idx => !VesselRoleAtomExtractor.Evaluate(trainingPool[idx].Body, slice, trainingPool[idx].Binding, atom));
                if (allT) intentOfExtent.Add(new VesselAtomLiteral(atom, true));
                else if (allF) intentOfExtent.Add(new VesselAtomLiteral(atom, false));
            }
            closedAndIdempotent = intentOfExtent.SetEquals(train.SpecificBoundaryS);
        }

        // Conservative held-out prediction: predict positive ONLY if ALL minimal contracts in G match!
        // Never count Undetermined or MeterExhausted bodies as correct or false-safe!
        var heldOutCorrect = 0;
        var heldOutFalseSafe = 0;
        var heldOutUndetermined = 0;
        var anyExhausted = train.MeterExhausted;
        for (var i = 0; i < heldOutPool.Count; i++)
        {
            var predictedPos = train.MinimalContractsG.All(g => g.Matches(heldOutPool[i].Body, slice, heldOutPool[i].Binding));
            var actual = ClassifyBody(
                i, heldOutPool[i].Body, slice, heldOutPool[i].Binding,
                sourcePortIndex, sourcePrepDose,
                partnerReceiverMachineInDrivers, partnerReceiverCell,
                coRefPorts, meter);
            if (actual.MeterExhausted)
            {
                anyExhausted = true;
                heldOutUndetermined++;
                continue;
            }
            if (actual.Class == VesselBodyRoleClass.Undetermined)
            {
                heldOutUndetermined++;
                continue;
            }
            var actualPos = actual.Class is VesselBodyRoleClass.Ready or VesselBodyRoleClass.RightStructureUnready;
            if (predictedPos == actualPos)
                heldOutCorrect++;
            else if (predictedPos && !actualPos)
                heldOutFalseSafe++;
        }

        // Forward-from-G soundness & re-induction on B* ∪ original training negatives!
        var synthMatching = candidateSynthPool
            .Where(c => train.MinimalContractsG.All(g => g.Matches(c.Body, slice, c.Binding)))
            .ToList();
        var synthSound = 0;
        foreach (var sc in synthMatching)
        {
            var cls = ClassifyBody(
                0, sc.Body, slice, sc.Binding,
                sourcePortIndex, sourcePrepDose,
                partnerReceiverMachineInDrivers, partnerReceiverCell,
                coRefPorts, meter);
            if (cls.MeterExhausted)
            {
                anyExhausted = true;
                break;
            }
            if (cls.Class is VesselBodyRoleClass.Ready or VesselBodyRoleClass.RightStructureUnready)
                synthSound++;
        }

        var reInducePool = new List<(VesselMachine, VesselFacetBinding)>(synthMatching);
        foreach (var c in train.Classifications)
        {
            if (c.Class is VesselBodyRoleClass.WrongStructure or VesselBodyRoleClass.Breaks)
                reInducePool.Add(trainingPool[c.PoolIndex]);
        }

        var reInd = Induce(
            reInducePool, slice, atomUniverse,
            sourcePortIndex, sourcePrepDose,
            partnerReceiverMachineInDrivers, partnerReceiverCell,
            coRefPorts, meter: meter);
        if (reInd.MeterExhausted)
            anyExhausted = true;

        var reInducedOk = !anyExhausted && !reInd.VersionSpaceTruncated
            && synthMatching.Count > 0 && synthSound == synthMatching.Count
            && reInd.ClosurePassed && reInd.MinimalContractsG.Count > 0;
        if (reInducedOk)
        {
            for (var i = 0; i < trainingPool.Count; i++)
            {
                var pred = reInd.MinimalContractsG.All(g => g.Matches(trainingPool[i].Body, slice, trainingPool[i].Binding));
                if (pred != trainPosSet.Contains(i))
                {
                    reInducedOk = false;
                    break;
                }
            }
        }

        return new VesselGaloisRoundTripResult(
            train, closedAndIdempotent, heldOutCorrect, heldOutPool.Count, heldOutFalseSafe, heldOutUndetermined,
            synthSound, synthMatching.Count, reInducedOk, anyExhausted);
    }

    private static int? ResolveBoundOwnedCell(
        VesselMachine body,
        VesselFacetSlice slice,
        VesselFacetBinding binding,
        int portIdx)
    {
        if (portIdx < 0 || portIdx >= slice.Ports.Count || slice.Ports[portIdx].Kind != VesselPortKind.Material)
            return null;
        var lane = binding.PortLanes[portIdx];
        if (lane < 0 || lane >= body.Port.Count || body.Port[lane].Kind != VesselRefKind.Cell)
            return null;
        var cell = body.Port[lane].Index;
        return cell >= 0 && cell < body.Cap.Count && !body.Proxy.ContainsKey(cell) ? cell : null;
    }

    private static bool VerifyTransferCoReference(
        VesselMachine body,
        VesselFacetSlice slice,
        VesselFacetBinding binding,
        VesselPathCertificate? cert,
        (int HoldPort, int OutPort)? coRefPorts)
    {
        if (coRefPorts is null)
            return true;
        // Fail CLOSED when required transfer evidence is missing!
        if (cert is null || cert.Pressures.Count == 0 || cert.Pressures[0] is not { } pr)
            return false;

        var holdCell = ResolveBoundOwnedCell(body, slice, binding, coRefPorts.Value.HoldPort);
        var outCell = ResolveBoundOwnedCell(body, slice, binding, coRefPorts.Value.OutPort);
        if (holdCell is null || outCell is null)
            return false;

        // Time-ordered causal lineage: earliest tick at which holdCell's stock can reach each body cell.
        var earliestReach = new Dictionary<int, int> { [holdCell.Value] = 0 };
        var bodyTransfers = pr.Transfers
            .Where(tr => tr.SrcOwnerMachine == 0 && tr.DstOwnerMachine == 0)
            .OrderBy(tr => tr.Tick)
            .ToList();

        foreach (var tr in bodyTransfers)
        {
            if (earliestReach.TryGetValue(tr.SrcOwnerCell, out var srcTick) && tr.Tick >= srcTick)
            {
                if (!earliestReach.TryGetValue(tr.DstOwnerCell, out var dstTick) || tr.Tick < dstTick)
                    earliestReach[tr.DstOwnerCell] = tr.Tick;
            }
        }

        if (!earliestReach.TryGetValue(outCell.Value, out var outReadyTick))
            return false;

        // Require an ACTUAL accepted outbound transfer from outCell into a driver machine AT OR AFTER outReadyTick!
        foreach (var tr in pr.Transfers)
        {
            if (tr.SrcOwnerMachine == 0 && tr.DstOwnerMachine >= 1
                && tr.SrcOwnerCell == outCell.Value
                && tr.Tick >= outReadyTick)
            {
                return true;
            }
        }

        return false;
    }
}
