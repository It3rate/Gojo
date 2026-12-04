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

/// <summary>One labeled body trial for V4 typed/selectivity or behavioral discipline S/G induction.</summary>
public sealed record VesselAtomTrial(
    VesselMachine Body,
    IReadOnlyList<int> BodyPortLanes,
    bool Positive,
    VesselPressureTrace? DrivenTrace = null,
    VesselPressureTrace? ControlTrace = null);

/// <summary>Detailed behavioral discipline atom extraction result with explicit meter-exhaustion and unsupported status.</summary>
public sealed record VesselDisciplineExtractResult(
    HashSet<VesselRoleAtom> Atoms,
    bool MeterExhausted,
    bool Unsupported);

/// <summary>Learned V4 atom-set contract: required positive atoms (<see cref="Required"/>) and
/// forbidden atoms (<see cref="Forbidden"/>). Forces <see cref="Consistent"/> to false if any trial
/// hit meter exhaustion or was unsupported.</summary>
public sealed record VesselAtomContract(
    bool Consistent,
    IReadOnlyList<VesselRoleAtom> Required,
    IReadOnlyList<VesselRoleAtom> Forbidden,
    bool MeterExhausted = false)
{
    public bool Matches(IReadOnlySet<VesselRoleAtom> bodyAtoms)
    {
        foreach (var req in Required)
            if (!bodyAtoms.Contains(req)) return false;
        foreach (var forb in Forbidden)
            if (bodyAtoms.Contains(forb)) return false;
        return true;
    }
}

/// <summary>Readiness-factored reverse verb-role inducer (Fork G) plus unified V4 typed selectivity and
/// behavioral discipline S/G induction. All dynamic probes route strictly through <see cref="VesselCertify.Path"/>.</summary>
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

    // ─── Unified V4 Typed Selectivity Induction (ReachKind, LeakKind, SharedRoomClog) ───

    /// <summary>Extracts observed parametric typed role atoms from a V4 body's bound ports and optional
    /// driven/control pressure witnesses (supports K = 1..MaxKinds).</summary>
    public static HashSet<VesselRoleAtom> ExtractTypedAtoms(
        VesselMachine body,
        IReadOnlyList<int> bodyPortLanes,
        VesselPressureTrace? drivenTrace = null,
        VesselPressureTrace? controlTrace = null)
    {
        var atoms = new HashSet<VesselRoleAtom>();
        var kCount = body.KindCount;
        if (kCount < 1 || kCount > VesselLimits.MaxKinds)
            return atoms;

        var portCells = new int[bodyPortLanes.Count];
        for (var pi = 0; pi < bodyPortLanes.Count; pi++)
        {
            var lane = bodyPortLanes[pi];
            if (lane >= 0 && lane < body.Port.Count && body.Port[lane].Kind == VesselRefKind.Cell)
                portCells[pi] = body.Port[lane].Index;
            else
                portCells[pi] = -1;
        }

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

                foreach (var rc in reachable)
                {
                    if (rc != portCells[fp] && body.Cap[rc] is null && !portCells.Contains(rc))
                        atoms.Add(new LeakKindAtom(fp, k));
                }
            }
        }

        if (drivenTrace is not null)
        {
            var controlClogs = new HashSet<(int Om, int Oc, int Bk)>();
            if (controlTrace is not null)
            {
                foreach (var cd in controlTrace.TypedDetails)
                {
                    if (cd.Kind == VesselTypedPressureKind.RoomTakenByOtherKind
                        && cd.OwnerMachine is int com && cd.OwnerCell is int coc && cd.CompetingKindsMask is int ccm)
                    {
                        for (var k = 0; k < kCount; k++)
                            if (((ccm >> k) & 1) != 0) controlClogs.Add((com, coc, k));
                    }
                }
            }

            foreach (var d in drivenTrace.TypedDetails)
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

    /// <summary>Induces a consistent S+/S- conjunction over typed selectivity atoms.</summary>
    public static VesselAtomContract InduceTyped(IReadOnlyList<VesselAtomTrial> trials)
    {
        var posSets = new List<HashSet<VesselRoleAtom>>();
        var negSets = new List<HashSet<VesselRoleAtom>>();
        var universe = new HashSet<VesselRoleAtom>();

        foreach (var tr in trials)
        {
            var set = ExtractTypedAtoms(tr.Body, tr.BodyPortLanes, tr.DrivenTrace, tr.ControlTrace);
            foreach (var a in set) universe.Add(a);
            if (tr.Positive) posSets.Add(set);
            else negSets.Add(set);
        }

        return BuildAtomContract(posSets, negSets, universe, meterExhausted: false);
    }

    // ─── Unified V4 Behavioral Discipline Discovery (OrderPreserving/Reversing, IdentityErasing, HeadBlocking) ───

    public const int DefaultDisciplineProbeTicks = 10;

    /// <summary>Convenience wrapper returning extracted behavioral discipline atoms via <see cref="VesselCertify.Path"/>.</summary>
    public static HashSet<VesselRoleAtom> ExtractDisciplineAtoms(
        VesselMachine body,
        IReadOnlyList<int> bodyPortLanes,
        int ticks = DefaultDisciplineProbeTicks,
        IVesselReplayMeter? meter = null) =>
        ExtractDisciplineAtomsWithStatus(body, bodyPortLanes, ticks, meter).Atoms;

    /// <summary>Probes every ordered port pair <c>(inPort, outPort)</c> of <paramref name="body"/> strictly through
    /// <see cref="VesselCertify.Path"/> to extract witnessed discipline atoms.</summary>
    public static VesselDisciplineExtractResult ExtractDisciplineAtomsWithStatus(
        VesselMachine body,
        IReadOnlyList<int> bodyPortLanes,
        int ticks = DefaultDisciplineProbeTicks,
        IVesselReplayMeter? meter = null)
    {
        var atoms = new HashSet<VesselRoleAtom>();
        var kCount = body.KindCount;
        if (kCount < 1 || kCount > VesselLimits.MaxKinds || bodyPortLanes.Count == 0 || ticks < 1 || ticks > VesselCertify.MaxGoalTicks)
            return new VesselDisciplineExtractResult(atoms, false, Unsupported: true);

        var portCells = new int[bodyPortLanes.Count];
        for (var pi = 0; pi < bodyPortLanes.Count; pi++)
        {
            var lane = bodyPortLanes[pi];
            if (lane >= 0 && lane < body.Port.Count && body.Port[lane].Kind == VesselRefKind.Cell)
                portCells[pi] = body.Port[lane].Index;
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
        var anyUnsupported = false;
        foreach (var (fp, tp) in pairs)
        {
            var orderOut = ProbeOrderPair(body, bodyPortLanes[fp], bodyPortLanes[tp], fp, tp, portCells[fp], portCells[tp], ticks, meter, atoms);
            if (orderOut == ProbeOutcome.MeterExhausted)
            {
                meterExhausted = true;
                break;
            }
            if (orderOut == ProbeOutcome.Unsupported)
                anyUnsupported = true;

            if (kCount >= 2)
            {
                for (var pk = 0; pk < kCount && !meterExhausted; pk++)
                {
                    for (var bk = 0; bk < kCount && !meterExhausted; bk++)
                    {
                        if (bk == pk) continue;
                        var hbOut = ProbeHeadBlocking(body, bodyPortLanes[fp], bodyPortLanes[tp], fp, tp, portCells[fp], portCells[tp], pk, bk, ticks, meter, atoms);
                        if (hbOut == ProbeOutcome.MeterExhausted)
                            meterExhausted = true;
                        else if (hbOut == ProbeOutcome.Unsupported)
                            anyUnsupported = true;
                    }
                }
            }
        }

        return new VesselDisciplineExtractResult(atoms, meterExhausted, Unsupported: anyUnsupported);
    }

    /// <summary>Induces a consistent S+/S- conjunction over behavioral discipline atoms.
    /// Forces <c>Consistent = false</c> if any trial hits meter exhaustion or is unsupported.</summary>
    public static VesselAtomContract InduceDiscipline(
        IReadOnlyList<VesselAtomTrial> trials,
        int ticks = DefaultDisciplineProbeTicks,
        IVesselReplayMeter? meter = null)
    {
        var posSets = new List<HashSet<VesselRoleAtom>>();
        var negSets = new List<HashSet<VesselRoleAtom>>();
        var universe = new HashSet<VesselRoleAtom>();

        foreach (var tr in trials)
        {
            var res = ExtractDisciplineAtomsWithStatus(tr.Body, tr.BodyPortLanes, ticks, meter);
            if (res.MeterExhausted || res.Unsupported)
                return new VesselAtomContract(false, [], [], MeterExhausted: res.MeterExhausted);
            foreach (var a in res.Atoms) universe.Add(a);
            if (tr.Positive) posSets.Add(res.Atoms);
            else negSets.Add(res.Atoms);
        }

        return BuildAtomContract(posSets, negSets, universe, meterExhausted: false);
    }

    private static VesselAtomContract BuildAtomContract(
        List<HashSet<VesselRoleAtom>> posSets,
        List<HashSet<VesselRoleAtom>> negSets,
        HashSet<VesselRoleAtom> universe,
        bool meterExhausted)
    {
        if (posSets.Count == 0)
            return new VesselAtomContract(false, [], [], meterExhausted);

        var required = new List<VesselRoleAtom>();
        foreach (var atom in universe)
            if (posSets.All(s => s.Contains(atom)))
                required.Add(atom);

        var forbidden = new List<VesselRoleAtom>();
        foreach (var atom in universe)
            if (posSets.All(s => !s.Contains(atom)) && negSets.Any(s => s.Contains(atom)))
                forbidden.Add(atom);

        var contract = new VesselAtomContract(true, required, forbidden, meterExhausted);
        var consistent = posSets.All(contract.Matches) && negSets.All(s => !contract.Matches(s));
        return contract with { Consistent = consistent };
    }

    private static bool IsCleanPressureTrace(VesselPressureTrace trace) =>
        trace.StructuralRefusals.Count == 0
        && trace.Refusal == VesselTraceRefusalKind.None
        && trace.WorldRefusalCount == 0
        && !trace.QuantumWorkCapped;

    private static (VesselPressureTrace? Trace, bool MeterExhausted) RunCertifiedProbe(
        IReadOnlyList<VesselMachine> machines,
        int ticks,
        IReadOnlyList<VesselTimedEdit> probeEdits,
        IVesselReplayMeter? meter)
    {
        var safeTicks = ticks > VesselCertify.MaxGoalTicks ? VesselCertify.MaxGoalTicks : ticks;
        var dummyClause = new VesselCountClause(
            new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1)),
            new VesselTickWindow(0, safeTicks));
        var goal = new VesselPhysicalGoal(safeTicks, [new VesselGoalCase(probeEdits, [], [dummyClause])]);
        var cert = VesselCertify.Path(machines, VesselPath.Empty, goal, meter: meter);
        if (cert.MeterExhausted)
            return (null, true);
        if (cert.Refusal != VesselTraceRefusalKind.None || cert.Pressures.Count == 0 || cert.Pressures[0] is not { } tr)
            return (null, false);
        return (IsCleanPressureTrace(tr) ? tr : null, false);
    }

    private enum ProbeOutcome
    {
        Ok,
        MeterExhausted,
        Unsupported
    }

    private static bool CoResideInBody(VesselPressureTrace tr, int tick, int p1, int p2)
    {
        if (tick < 0 || tick >= tr.Snapshots.Count) return false;
        var parcels = tr.Snapshots[tick].States[0].Parcels;
        if (parcels is null) return false;
        bool has1 = false, has2 = false;
        for (var c = 0; c < parcels.Length; c++)
        {
            foreach (var pr in parcels[c])
            {
                if (pr.Id == p1) has1 = true;
                if (pr.Id == p2) has2 = true;
            }
        }
        return has1 && has2;
    }

    private static ProbeOutcome ProbeOrderPair(
        VesselMachine body,
        int inLane,
        int outLane,
        int inPortIdx,
        int outPortIdx,
        int inCell,
        int outCell,
        int ticks,
        IVesselReplayMeter? meter,
        HashSet<VesselRoleAtom> atoms)
    {
        var kCount = body.KindCount;
        var probeKind = -1;
        var hops = -1;
        for (var k = 0; k < kCount; k++)
        {
            var d = ShortestDistanceForKind(body, inCell, outCell, k);
            if (d >= 0) { probeKind = k; hops = d; break; }
        }
        if (probeKind < 0) return ProbeOutcome.Ok;

        var openTick = hops + 3;
        if (openTick + 2 > VesselCertify.MaxGoalTicks)
            return ProbeOutcome.Unsupported;

        var mHeader = kCount >= 2 ? $"M #{kCount}" : "M";
        var samePort = inLane == outLane;
        var seedStr = kCount >= 2 ? $"[1#{probeKind},2#{probeKind}]" : "[1,2]";
        var driverSrc = samePort
            ? $"V 4\nT {ticks}\n{mHeader}\nC 4 F {seedStr}\nC 4 F []\nC ?\nP 0-2 1\nP~ 2-1 1\n"
            : $"V 4\nT {ticks}\n{mHeader}\nC 4 F {seedStr}\nC 4 F []\nC ?\nC ?\nP 0-2 1\nP~ 3-1 1\n";

        var driver = VesselParser.Parse(driverSrc).Machines[0];
        var bindings = samePort
            ? new List<VesselBinding> { new(1, VesselSlotKind.Proxy, 2, 0, inLane) }
            : new List<VesselBinding>
            {
                new(1, VesselSlotKind.Proxy, 2, 0, inLane),
                new(1, VesselSlotKind.Proxy, 3, 0, outLane)
            };

        var stitched = VesselStitch.StitchWithRebase([body.Clone(), driver], bindings);
        if (stitched.Machines is null || stitched.Refusals.Count > 0 || stitched.OldToNewParcelIds is null)
            return ProbeOutcome.Unsupported;

        var driverMap = stitched.OldToNewParcelIds[1];
        if (!driverMap.TryGetValue(1, out var id1) || !driverMap.TryGetValue(2, out var id2))
            return ProbeOutcome.Unsupported;

        var safeTicks = ticks > openTick + 4 ? ticks : openTick + 4;
        if (safeTicks > VesselCertify.MaxGoalTicks) safeTicks = VesselCertify.MaxGoalTicks;

        var edits = new List<VesselTimedEdit> { new(1, openTick, "recruit 1") };
        var (trace, exhausted) = RunCertifiedProbe(stitched.Machines, safeTicks, edits, meter);
        if (exhausted) return ProbeOutcome.MeterExhausted;
        if (trace is null) return ProbeOutcome.Unsupported;

        var entered1 = trace.UnitTransfers.Any(u => u.SrcParcelId == id1 && u.SrcOwnerMachine == 1 && u.DstOwnerMachine == 0);
        var entered2 = trace.UnitTransfers.Any(u => u.SrcParcelId == id2 && u.SrcOwnerMachine == 1 && u.DstOwnerMachine == 0);
        if (!entered1 || !entered2) return ProbeOutcome.Ok;

        var arrivedAll = trace.UnitTransfers
            .Where(u => u.DstOwnerMachine == 1 && u.DstOwnerCell == 1)
            .OrderBy(u => u.Tick)
            .ThenBy(u => u.ArrivalOrdinal)
            .Select(u => u.DstParcelId)
            .ToList();

        var trackedArrived = arrivedAll.Where(id => id == id1 || id == id2).ToList();
        if (trackedArrived.Count >= 2 && CoResideInBody(trace, openTick - 1, id1, id2))
        {
            if (trackedArrived[0] == id1 && trackedArrived[1] == id2)
                atoms.Add(new OrderPreservingAtom(inPortIdx, outPortIdx));
            else if (trackedArrived[0] == id2 && trackedArrived[1] == id1)
                atoms.Add(new OrderReversingAtom(inPortIdx, outPortIdx));
            return ProbeOutcome.Ok;
        }

        var erased1 = trace.UnitTransfers.Any(u => u.SrcParcelId == id1 && u.IdErased);
        var erased2 = trace.UnitTransfers.Any(u => u.SrcParcelId == id2 && u.IdErased);
        var drivenAnonCount = arrivedAll.Count(id => id == 0);
        if (erased1 && erased2 && drivenAnonCount >= 2)
        {
            var bgEdits = new List<VesselTimedEdit>
            {
                new(1, 0, "cut 0"),
                new(1, openTick, "recruit 1")
            };
            var (bgTrace, bgExhausted) = RunCertifiedProbe(stitched.Machines, safeTicks, bgEdits, meter);
            if (bgExhausted) return ProbeOutcome.MeterExhausted;
            if (bgTrace is null) return ProbeOutcome.Unsupported;
            var bgAnonCount = bgTrace.UnitTransfers.Count(u => u.DstOwnerMachine == 1 && u.DstOwnerCell == 1 && u.DstParcelId == 0);
            if (drivenAnonCount - bgAnonCount >= 2)
                atoms.Add(new IdentityErasingAtom(inPortIdx, outPortIdx));
        }

        return ProbeOutcome.Ok;
    }

    private static ProbeOutcome ProbeHeadBlocking(
        VesselMachine body,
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
        HashSet<VesselRoleAtom> atoms)
    {
        var kCount = body.KindCount;
        if (kCount < 2) return ProbeOutcome.Ok;

        var reachPass = ReachableCellsForKind(body, inCell, passK);
        if (!reachPass.Contains(outCell)) return ProbeOutcome.Ok;

        var samePort = inLane == outLane;
        string BuildDriverSrc(int firstKind, int secondKind) => samePort
            ? $"V 4\nT {ticks}\nM #{kCount}\nC 4 F [1#{firstKind},2#{secondKind}]\nC 4 F []\nC ?\nP 0-2 1\nP~ 2-1 1\n"
            : $"V 4\nT {ticks}\nM #{kCount}\nC 4 F [1#{firstKind},2#{secondKind}]\nC 4 F []\nC ?\nC ?\nP 0-2 1\nP 3-1 1\n";

        var bindings = samePort
            ? new List<VesselBinding> { new(1, VesselSlotKind.Proxy, 2, 0, inLane) }
            : new List<VesselBinding>
            {
                new(1, VesselSlotKind.Proxy, 2, 0, inLane),
                new(1, VesselSlotKind.Proxy, 3, 0, outLane)
            };

        var drivenDriver = VesselParser.Parse(BuildDriverSrc(blockK, passK)).Machines[0];
        var passFirstDriver = VesselParser.Parse(BuildDriverSrc(passK, blockK)).Machines[0];

        var stitchedDriven = VesselStitch.StitchWithRebase([body.Clone(), drivenDriver], bindings);
        var stitchedCtrl = VesselStitch.StitchWithRebase([body.Clone(), passFirstDriver], bindings);
        if (stitchedDriven.Machines is null || stitchedDriven.Refusals.Count > 0 || stitchedDriven.OldToNewParcelIds is null
            || stitchedCtrl.Machines is null || stitchedCtrl.Refusals.Count > 0 || stitchedCtrl.OldToNewParcelIds is null)
            return ProbeOutcome.Unsupported;

        if (!stitchedDriven.OldToNewParcelIds[1].TryGetValue(1, out var drivenBlockId)) return ProbeOutcome.Unsupported;
        if (!stitchedCtrl.OldToNewParcelIds[1].TryGetValue(1, out var ctrlPassId)) return ProbeOutcome.Unsupported;

        var (drivenTrace, ex1) = RunCertifiedProbe(stitchedDriven.Machines, ticks, [], meter);
        if (ex1) return ProbeOutcome.MeterExhausted;
        var (ctrlTrace, ex2) = RunCertifiedProbe(stitchedCtrl.Machines, ticks, [], meter);
        if (ex2) return ProbeOutcome.MeterExhausted;
        if (drivenTrace is null || ctrlTrace is null) return ProbeOutcome.Unsupported;

        if (!samePort)
        {
            var ctrlReachedOut = ctrlTrace.UnitTransfers.Any(u =>
                u.DstOwnerMachine == 1 && u.DstOwnerCell == 1 && u.DstParcelId == ctrlPassId);
            if (!ctrlReachedOut) return ProbeOutcome.Ok;
        }

        var ctrlTraversedBodyPipes = new HashSet<int>();
        foreach (var u in ctrlTrace.UnitTransfers)
        {
            if (u.PipeMachine == 0 && u.SrcParcelId == ctrlPassId)
                ctrlTraversedBodyPipes.Add(u.Pipe);
        }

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

            if (pk >= 0 && pk < body.Pipes.Count)
            {
                var pmask = body.GetPipeMask(pk);
                if (((pmask >> passK) & 1) != 0 && ((pmask >> blockK) & 1) == 0)
                {
                    atoms.Add(new HeadBlockingAtom(inPortIdx, outPortIdx, passK, blockK));
                    return ProbeOutcome.Ok;
                }
            }
        }

        return ProbeOutcome.Ok;
    }

    private static HashSet<int> ReachableCellsForKind(VesselMachine body, int startCell, int kind)
    {
        var visited = new HashSet<int> { startCell };
        var queue = new Queue<int>();
        queue.Enqueue(startCell);

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            for (var pk = 0; pk < body.Pipes.Count; pk++)
            {
                var p = body.Pipes[pk];
                if (!p.Active) continue;
                var permanentlyShut = false;
                foreach (var g in p.Gates)
                {
                    if (g.Ref.Kind == VesselRefKind.Landmark && g.Ref.Index >= 0 && g.Ref.Index < body.Marks.Count
                        && body.Marks[g.Ref.Index].Kind == VesselMarkKind.Open
                        && !VesselWords.Holds(body.Marks[g.Ref.Index].Support, g.Mask, g.Certain))
                    {
                        permanentlyShut = true;
                        break;
                    }
                }
                if (permanentlyShut) continue;
                var mask = body.GetPipeMask(pk);
                if (((mask >> kind) & 1) == 0) continue;

                if ((p.Use is not null || !p.Neg) && p.A == cur && visited.Add(p.B))
                    queue.Enqueue(p.B);
                if ((p.Use is not null || p.Neg) && p.B == cur && visited.Add(p.A))
                    queue.Enqueue(p.A);
            }
        }
        return visited;
    }

    private static int ShortestDistanceForKind(VesselMachine body, int startCell, int targetCell, int kind)
    {
        if (startCell == targetCell) return 0;
        var dist = new Dictionary<int, int> { [startCell] = 0 };
        var q = new Queue<int>();
        q.Enqueue(startCell);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            var d = dist[cur];
            for (var pk = 0; pk < body.Pipes.Count; pk++)
            {
                var p = body.Pipes[pk];
                if (!p.Active) continue;
                var mask = body.GetPipeMask(pk);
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
}
