# Milestone 2 Proposal (Antigravity): Richer Nouns — Affordances, Avoidances, Facet Slices, Provenance & Bidirectional Discovery

**Phase:** 1 of 2 (Arena Synthesis — Architecture & Implementation Blueprint)  
**Baseline:** `a5b95703` (`861 / 861` tests passing: `369` Core + `492` EncodingC; `36 / 36` + `72 / 72` sealed blind corpus replay; 16 frozen Core files SHA-256 locked + M1 `VesselDiff.cs` and `VesselPressure.cs`).  
**Non-Negotiables Honored:** Zero Layer-1 grammar/settlement changes, zero edits to all 18 Core files (`Gojo.Encoding/Core/Vessel/` strictly untouched & search-free), zero floats / `System.Math` / refusal-string parsing / English tag dictionaries, sparse lazy 4-valued profiles (`Supports | Resists | Breaks | Untested`), crisp split between Physical Contextual Reuse vs. Abstract Slice Transfer, zero M3 substrate creep.

---

## 1. Audit of Existing M1 + Core Primitives for M2

### 1.1 Directly Reused Verbatim (Implemented at `a5b95703`)

| Layer & File | Exact Symbols Reused Verbatim | Role in M2 |
|---|---|---|
| Core `VesselExpectation.cs` | `Attach`, `AttachAll`, `CheckPassivity`, `Evaluate`, `Provenance`, `VesselExpectationContract`, `VesselExpectationVerdict`, `VesselProvenanceVerdict` | Normative passive baselines on nouns, two-part passivity certification, collateral breach detection, and replayable build/delta provenance verification. |
| Core `VesselPartialIndex.cs` | `VesselDerivation`, `VesselPartialSignature.Of`, `VesselEstablished`, `VesselOwed` | Compact replayable build/damage edit history (no episode bloat) and order-free structural counts for relabel-invariant fingerprinting. |
| Core `VesselRefine.cs` | `VesselRefine.Check`, `VesselRefineProbe`, `VesselRefineVerdict` | Multi-probe behavioral subtyping for facet contracts and held-out validation. |
| Core `VesselCandidates.cs` & `VesselOutcomeTable.cs` | `VesselCandidates.EvaluateCandidates`, `VesselOutcomeTable.Evaluate`, `VesselCandidateOutcomeKind` | Discriminating rival forward-synthesized bodies (*shared store* vs. *separate stores* vs. *shared gate*) while separating structural refusals from behavioral splits. |
| Core `VesselOperators.cs` & `VesselAssembly.cs` | `Drive`, `Observe`, `Nest`, `Range`, `Face`, `VesselAssemble.TryEdit`, `OpenSlots` | Binding slice drivers onto concrete physical bodies (`Drive`) and auditing attached passive expectations (`Observe`) without mutating inputs. |
| Core `VesselDiff.cs` & `VesselPressure.cs` | `VesselDiff.Between`, `Within`, `UnselectedSites`; `VesselPressureRead.Record`, `VesselPressureKind`, `VesselAcceptedTransfer` | Proving live behavioral equivalence (*cracked bucket* == *colander*), classifying `Resists` vs. `Breaks` (`ShortAtSource`, `BlockedByRoom`, `GateClosed`, exterior stock loss), and extracting participating cells/pipes for reverse induction. |
| M1 `Plan/VesselGoal.cs` & `VesselCertify.cs` | `VesselPhysicalGoal`, `VesselGoalCase`, `VesselFlowTerm`, `VesselCountClause`, `VesselWordClause`, `VesselExpectationGoalClause`, `VesselPassivityGoalClause`, `VesselCertify.Path`, `VesselCertify.IsFiatAction` | Single-path certification of every slice evaluation, retrieval candidate, and forward-synthesized body. Note: `VesselCertify.IsFiatAction` (`VesselCertify.cs:48`) already allows `landmark`, `spare`, and `cell *` as legal `Rewire` edits—zero Core or Fiat-rule changes needed for `P~` rupture synthesis! |
| M1 `Plan/VesselSkeletons.cs`, `VesselBinder.cs`, `VesselPlanner.cs` | `IVesselBindingSource`, `VesselStaticBindingSource`, `VesselSkeletons.ToDerivation`, `VesselPlanner.Plan`, `VesselPlanBudget`, `VesselGoalTemplates` | Plug-in seam for `VesselAffordanceBindingSource`, M1 Repair engine for *cracked bucket* repair & forward body synthesis, and Live/state readiness checks in reverse induction. |

### 1.2 Genuinely Missing Today (And One Small `M2.0` M1 Cleanup)

1. **No relabel-invariant body fingerprint separating topology from live state:** `VesselPartialSignature.Of` counts kinds only (cannot distinguish `cap 2` vs `cap 6` or `init 0` vs `init 3`), while `VesselProject.WorldRevisionOf` hashes serialized text (sensitive to cell renumbering!). M2 needs a pure, integer-sorted, relabel-invariant `(TopologyFingerprint, StateFingerprint)` so lazy cache entries survive renumbering yet automatically invalidate when a body cracks or empties.
2. **No `VesselNoun` container separating live body, normative expectations/provenance, and lazy 4-valued cache:** `VesselExpectation.Provenance` replays one `VesselDerivation` against a single `VesselMachine`, but nothing pairs an optional `OriginTemplate` + `DeltaFromOrigin` + `ProvenanceStatus.Unknown` + passive `Norms` + sparse `Supports | Resists | Breaks | Untested` profile.
3. **No `VesselFacetSlice` abstraction or structural Avoidance classifier:** Nothing packages an open port-interface + driver + goal contract that runs in both `PhysicalInstance` mode (checking collateral expectation breach and irreversible `P~` rupture) and `AbstractTransfer` mode (no source-domain instance).
4. **No affordance-guided `IVesselBindingSource` implementation:** Only `VesselStaticBindingSource` exists; nothing performs Stage-1 fast filtering/pruning + Stage-2 budgeted `Untested` exploration + lazy write-back.
5. **No Forward Synthesis skeletons (`landmark`, `spare ^L:+`, `cell *`) or Reverse Role-Contract Inducer:** `VesselStaticBindingSource` does not yet emit `landmark n<c> <k>` or `spare <a-b> <w> ^L<k>:<mask>` (required for Suite C coupled `P~` load→rupture synthesis), and nothing performs readiness-factored reverse contract induction or hypothesis discrimination.
6. **Small `M2.0` M1 Planner Cleanup (`Gojo.EncodingC/Vessel/Plan/` only):**
   - Today `VesselPlanner.SharedCounters.TryCharge` charges `1 * cases` per `VesselCertify.Path` call, while `VesselStaticBindingSource.EmitPipeCondition` (`VesselBinder.cs:482–483`) runs 2 `VesselProject.Record` calls outside the budget and `VesselCertify.Path` runs both `VesselPressureRead.Record` and `VesselProject.Record`.
   - In `M2.0`, add: (a) an explicit `RecordingsExecuted` counter (charging `EmitPipeCondition`'s 2 recordings and per-case recordings honestly against `VesselPlanBudget`), and (b) an optional, backwards-compatible `Action<VesselPathCertificate>? onCertificate = null` parameter on `VesselPlanner.Plan` so M2's `VesselAffordanceBindingSource` can lazily write back earned witnesses from every certified fork without duplicating `VesselPlanner`!

---

## 2. Core Architectural Design & Firm Stands on the Five Key M2 Forks

### Fork 1: Placement & Namespace Boundary (Axiom 1)

**Stand:** **Incubate ALL new M2 code in `Gojo.EncodingC/Vessel/Nouns/` (`namespace Gojo.EncodingC.Vessel.Nouns`), leaving ALL 18 files in `Gojo.Encoding/Core/Vessel/` 100% untouched.**

```text
Gojo.Encoding/Core/Vessel/                  (18 files — 100% UNTOUCHED; 16 frozen SHA-256 locked + Diff/Pressure)
Gojo.EncodingC/Vessel/Plan/                 (M1 planner — 1 minimal backwards-compatible hook in M2.0 only)
Gojo.EncodingC/Vessel/Nouns/                (NEW — namespace Gojo.EncodingC.Vessel.Nouns)
  VesselBodyFingerprint.cs   M2.0  relabel-invariant topology & state fingerprints
  VesselNounProfile.cs       M2.0  VesselNoun, Norms, Provenance, sparse lazy 4-valued cache
  VesselProvenanceEval.cs    M2.0  normative status + replayable origin/delta evaluator
  VesselFacetSlice.cs        M2.1  PhysicalInstance & AbstractTransfer slices + dead-idiom rejection
  VesselSliceEvaluator.cs    M2.1  Supports | Resists | Breaks | Untested + collateral/rupture detector
  VesselAffordanceSource.cs  M2.2  Two-stage IVesselBindingSource + lazy write-back
  VesselForwardDiscovery.cs  M2.3  S12/S13 synthesis source + hypothesis discriminator (0 false-safe)
  VesselReverseDiscovery.cs  M2.3  readiness-factored role-contract induction + Galois round trip
```

**Justification:** Core already exposes every primitive read M2 needs (`VesselExpectation`, `VesselDerivation`, `VesselCandidates`, `VesselDiff`, `VesselPressureRead`). Noun profiles, slice registries, two-stage retrieval, abductive synthesis, and reverse induction are proposer/indexing/learning layers—keeping them in `Gojo.EncodingC/Vessel/Nouns/` enforces Axiom 1 at compile time, follows `AGENTS.md`'s incubate-before-promote discipline, and guarantees zero regressions on the `369` Core tests.

---

### Fork 2: Noun Profile, Provenance & Lazy 4-Valued Evidence Shape

**Stand:** Strictly separate **(1) Live Body**, **(2) Normative Expectations & Optional Provenance**, and **(3) Sparse Lazy 4-Valued Profile** by reference. Never store full episode traces or world clones on a noun, and never default missing provenance to `Intact`.

```csharp
namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Relabel-invariant structural fingerprints (pure integer multisets, zero English, zero raw cell IDs).
/// TopologyHash ignores InitialN (matches structural role/template); StateHash includes InitialN & pipe Active flags
/// so a cracked or emptied body automatically misses stale intact-body cache entries.</summary>
public readonly record struct VesselBodyFingerprint(uint TopologyHash, uint StateHash);

public enum VesselProvenanceStatus
{
    Unknown,             // No origin/derivation supplied — NEVER treated as Intact!
    Intact,              // Origin derivation replays verbatim to current body
    Modified,            // Origin derivation + explicit DeltaFromOrigin replays to current body (e.g. cracked bucket)
    UnverifiedDiffers,   // Derivation replays cleanly but produces a different body
    Refused              // Derivation contains a refused edit
}

/// <summary>One attached passive normative expectation (e.g., retention on bucket, drainage on colander,
/// inner-egg retention on box-of-fragile-eggs). Passivity is certified, never assumed.</summary>
public sealed record VesselNormativeExpectation(
    VesselAssembly Observer,
    IReadOnlyList<VesselPartBinding> Bindings,
    VesselProjection ObserverProjection,
    VesselExpectationContract? Expectation = null,
    VesselPhaseContract? Phase = null,
    int Horizon = 7,
    string Lens = "");

/// <summary>Replayable structural origin kept strictly distinct from runtime episode history.</summary>
public sealed record VesselNounProvenance(
    VesselAssembly? OriginTemplate,
    VesselDerivation? BuildDerivation,
    VesselDerivation? DeltaFromOrigin = null);

public sealed record VesselProvenanceReport(
    VesselProvenanceStatus Status,
    VesselProvenanceVerdict? OriginVerdict,
    VesselProvenanceVerdict? DeltaVerdict,
    int? RefusedStep);

public sealed record VesselNormativeReport(
    int NormIndex,
    VesselPassivityVerdict Passivity,
    VesselExpectationVerdict? ExpectationVerdict,
    VesselPhaseVerdict? PhaseVerdict,
    int? FirstDeviationTick);

/// <summary>A rich noun: live body + normative baseline + optional replayable provenance.
/// Holds NO episode traces and NO English capability tags.</summary>
public sealed record VesselNoun(
    VesselAssembly Body,
    IReadOnlyList<VesselNormativeExpectation> Norms,
    VesselNounProvenance? Provenance = null,
    string Lens = "")
{
    public VesselBodyFingerprint Fingerprint => VesselBodyFingerprint.Of(Body.Machines);
}

// ---- Sparse Lazy 4-Valued Affordance/Avoidance Store -------------------------

public enum VesselAffordanceVerdict
{
    Untested,   // Default when absent from cache or Unresolved — NEVER collapses into Supports or Resists!
    Supports,   // Target slice contract Reached with zero collateral breaches or irreversible damage
    Resists,    // Target slice NotReached / refused without damaging the body
    Breaks      // Collateral breach of attached passive norm, irreversible P~ rupture, or exterior stock loss
}

public enum VesselAvoidanceKind
{
    None,
    PortKindMismatch,
    PressureBlocked,
    GateBlocked,
    SourceUnready,
    CollateralNormBreach,
    IrreversibleRupture,
    ExteriorStockLoss,
    WorldRefusal
}

public enum VesselReadinessKind
{
    Unknown,
    Ready,
    StateUnready,           // Right structure, wrong live state (e.g., empty intact bucket)
    StructurallyIncapable
}

public sealed record VesselAffordanceWitness(
    VesselBodyFingerprint BodyFingerprint,
    uint SliceKey,
    VesselAffordanceVerdict Verdict,
    VesselAvoidanceKind Avoidance,
    VesselReadinessKind Readiness,
    bool TargetSliceMet,                               // True even on Breaks when seat held but eggs broke!
    VesselPressureKind? TriggeringPressure,
    int? BreachedNormIndex,
    IReadOnlyList<(int Machine, int Pipe)> RecruitedSpares,
    int Horizon,
    uint WorldRevision);

/// <summary>Sparse lazy cache: only earned witnesses are stored; missing keys read as Untested.</summary>
public sealed class VesselAffordanceCache
{
    private readonly Dictionary<(uint StateHash, uint SliceKey), VesselAffordanceWitness> _entries = [];

    public VesselAffordanceVerdict LookupVerdict(VesselBodyFingerprint fp, uint sliceKey) =>
        _entries.TryGetValue((fp.StateHash, sliceKey), out var w) ? w.Verdict : VesselAffordanceVerdict.Untested;

    public bool TryGet(VesselBodyFingerprint fp, uint sliceKey, out VesselAffordanceWitness witness) =>
        _entries.TryGetValue((fp.StateHash, sliceKey), out witness!);

    public void Record(VesselAffordanceWitness witness) =>
        _entries[(witness.BodyFingerprint.StateHash, witness.SliceKey)] = witness;
}
```

---

### Fork 3: Facet Slices & Structural Avoidances

**Stand:** A `VesselFacetSlice` is an English-free, compilable open interaction contract with an explicit **`VesselSliceMode`** enforcing the user's distinction between **Physical Contextual Reuse** and **Abstract/Metaphorical Slice Transfer**, and a strict priority hierarchy for **`Breaks` > `Resists` > `Supports` / `Untested`**.

```csharp
namespace Gojo.EncodingC.Vessel.Nouns;

public enum VesselSliceMode
{
    /// <summary>Binds onto a concrete physical VesselNoun body; ALL unselected facets and attached
    /// passive norms remain live inside the body so collateral avoidances are caught.</summary>
    PhysicalInstance,

    /// <summary>Detaches ONLY the open relational/telic contract into a target world with ZERO
    /// source-domain physical instance (e.g., temporal "bridge across feed pause").</summary>
    AbstractTransfer
}

public readonly record struct VesselPortRequirement(VesselSlotKind DriverSlotKind, bool ExpectsMaterialLane);

public sealed record VesselSliceBindingMap(
    IReadOnlyList<(int TargetMachine, int TargetPortLane)> PortBindings,
    int DriverMachineOffset);

/// <summary>Reusable structural/telic facet slice. Must compile to a valid non-empty VesselPhysicalGoal;
/// dead idioms that fail structural compilation are rejected cleanly as data (never English tags).</summary>
public sealed record VesselFacetSlice(
    uint SliceKey,
    VesselSliceMode Mode,
    int Horizon,
    IReadOnlyList<VesselPortRequirement> Ports,
    VesselAssembly? Driver,
    Func<VesselSliceBindingMap, VesselPhysicalGoal?> CompileGoal,
    string Lens = "");
```

**Exact Structural Classification Rules (`VesselSliceEvaluator.Evaluate`):**
1. **Compile & Port-Kind Preflight (Zero Simulation):**
   - Call `slice.CompileGoal(bindingMap)`. If `null` or `goal.Cases.Count == 0` → return `Refused / InvalidSlice` (dead idioms drop out immediately!).
   - In `PhysicalInstance` mode, verify lane-kind compatibility (`Cell` vs. `Word`) before stitching; mismatch → `Resists (PortKindMismatch)` with 0 ticks spent!
2. **Baseline Norm Audit (Cached Once Per `StateFingerprint`):**
   - Evaluate each `noun.Norms[i]` on `noun.Body` alone (without `slice.Driver`), certifying `CheckPassivity == Passive` and recording which norms are `Conforming` at baseline.
3. **Isolated Fork Execution:**
   - Compose `body + norms + slice.Driver` via `VesselExpectation.AttachAll` + `VesselOperators.Drive` (on fresh clones — zero caller mutation!).
   - Run `VesselCertify.Path(..., VesselPath.Empty, goal, composed)` + `VesselPressureRead.Record`.
4. **Honest 4-Valued Verdict Priority (Never Hides Collateral Harm):**
   - **Check `Breaks` FIRST** (even if `goal` itself returned `Reached`!):
     - Any norm `i` that was `Conforming` at baseline is now `Deviating` → **`Breaks (CollateralNormBreach, BreachedNormIndex: i, TargetSliceMet: goalReached)`**!
     - Any pipe `p` on `noun.Body` that was `p.Spare && !p.Active` at `t=0` became active (`p.Active` / accepted transfer on `p` or `SpareInactive` vanished while flow occurred) → **`Breaks (IrreversibleRupture, RecruitedSpares: [...], TargetSliceMet: goalReached)`**!
     - Any accepted transfer enters an exterior cell (`Cap == null`) on `noun.Body` that had `0` exterior outflow at baseline → **`Breaks (ExteriorStockLoss, TargetSliceMet: goalReached)`**!
   - **Check `Untested` / `Unresolved` SECOND:**
     - If `cert.Verdict == Unresolved` due to `OpenSlot`, `Unobserved`, `AbsentRole`, or `OutOfHorizon` (with zero `WorldRefusals`) → **`Untested`** (honest uncertainty!).
   - **Check `Resists` THIRD:**
     - If `cert.Verdict == NotReached` or `WorldRefusalCount > 0` → **`Resists`**, mapping `FirstBlockingPressure` to `PressureBlocked | GateBlocked | SourceUnready | WorldRefusal`. When `TriggeringPressure == ShortAtSource`, an optional budgeted readiness probe (`fill`) sets `Readiness = StateUnready` vs. `StructurallyIncapable`.
   - **Otherwise → `Supports (Readiness: Ready, TargetSliceMet: true)`!**

---

### Fork 4: Two-Stage Retrieval Inside M1 (`IVesselBindingSource`) Under Uncertainty

**Stand:** Implement **`VesselAffordanceBindingSource : IVesselBindingSource`** wrapping `VesselStaticBindingSource`. It reorders and filters bindings using the sparse `VesselAffordanceCache`, **never bypasses `VesselCertify.Path`**, **never silently injects hidden clauses into the caller's goal**, and **lazily writes back** every certified fork outcome.

```csharp
namespace Gojo.EncodingC.Vessel.Nouns;

public sealed record VesselRetrievalPolicy(
    int MaxUntestedPerAnchor = 2,      // Hard exploratory ration for Untested nouns (prevents bloat!)
    bool PruneKnownResists = true,     // Prune StructurallyIncapable Resists on the required role
    bool PruneKnownBreaks = true,      // Prune witnessed Breaks (rupture / collateral norm breach)
    bool AllowSacrificeFallback = false);

public sealed class VesselAffordanceBindingSource : IVesselBindingSource
{
    // Inputs: inner VesselStaticBindingSource, scene machineIndex -> VesselNoun map,
    // shared VesselAffordanceCache, optional active sliceKey resolver, VesselRetrievalPolicy.
    //
    // Stage 1 (Candidates):
    //   1. Call inner.Candidates(...) to get all structurally legal, port-kind-compatible bindings.
    //   2. For each binding targeting a peer machine M in sceneNouns:
    //      - Look up cache.TryGet(noun.Fingerprint, sliceKey):
    //        * Supports  -> Tier 1 (yield first!)
    //        * Untested  -> Tier 2 (yield up to policy.MaxUntestedPerAnchor AFTER Tier 1!)
    //        * Resists (StructurallyIncapable) -> prune if policy.PruneKnownResists
    //        * Resists (StateUnready)          -> keep in Tier 2 (Live subgoal may make it ready!)
    //        * Breaks    -> prune if policy.PruneKnownBreaks (or hold for explicit sacrifice fallback)
    //   3. Bindings not targeting profiled peer nouns pass through in canonical order (improvisation intact).
    //
    // Stage 2 (OnCertificate — wired into M2.0's onCertificate hook on VesselPlanner.Plan):
    //   Whenever VesselCertify.Path finishes a fork that bound a profiled peer noun:
    //   - Inspect cert.Verdict, cert.Pressures, and noun.Norms / spare recruitment on that fork;
    //   - Lazily record the earned Supports | Resists | Breaks witness into VesselAffordanceCache!
}
```

**Why this cleanly solves all three cognitive regimes in `NounAffordances.md`:**
- **Familiar goal + known objects:** Stage 1 picks witnessed `Supports` immediately and prunes known `Breaks`/`Resists` with zero wasted forks.
- **Ambiguity (*5 keys*) or live surprise (*cracked bucket*):** All `Supports` candidates run through `VesselCertify.Path` on forks; a bent key or newly cracked bucket fails live, triggers Stage 2 write-back (updating its `StateFingerprint` entry to `Resists`/`Breaks`), and moves cleanly to the next candidate.
- **Improvisation (*mystery box* / *rock as table*):** When Tier 1 is empty, Tier 2 honestly tests `Untested` compatible objects up to `MaxUntestedPerAnchor`, certifies them on forks, and caches what it learns!

---

### Fork 5: Bidirectional Structural Discovery (Forward & Reverse)

#### A. Forward Discovery (`Affordances + Avoidances → Candidate Bodies`)

1. **`VesselForwardBindingSource : IVesselBindingSource` (Plugs Straight Into M1 `VesselPlanner`!):**
   Extends `VesselStaticBindingSource` in `Repair` mode with three clean, domain-independent synthesis skeletons (all using verbs already legal in `VesselEdits` and non-Fiat in `VesselCertify`):
   - **`S12: AddThresholdLandmark(m, cell, threshold)`** (`landmark n<c> <threshold>`) — constrained strictly to witnessed count boundaries between passing and failing cases (e.g., `Support <= 2` vs. `Load 3` ⇒ threshold `2` only; zero combinatorial threshold sweep!).
   - **`S13: AddExteriorCell(m)`** (`cell *`) + **`AddTriggeredSpare(m, src, dst, triggerL, mask)`** (`spare <src>-<dst> 1 ^L<k>:+`) — proposed specifically when a multi-case goal has an avoidance/co-failure case requiring cell `src` to permanently lose stock once another cell exceeds its threshold!
   - Running `VesselPlanner.Plan(seedBody, multiCaseGoal, VesselRegime.Repair, budget, new VesselForwardBindingSource())` returns the **full `MinimalClass`** of candidate bodies!
2. **`VesselHypothesisDiscriminator` (Shared-Store vs. Separate-Stores vs. Shared-Gate, Zero False-Safe):**
   - Given a class of candidate bodies `H` that all pass an initial set of positive single-outlet tests:
     - Retains **all** surviving members of `H` while unsplit.
     - Runs bounded discriminating probes (`VesselCandidates.EvaluateCandidates`) from a small, fixed structural contrast library:
       1. *Sequential finite-dose drain* (drain Outlet 1 first, then test Outlet 2) — splits *1 shared store* from *2 separate stores* and *2 stores behind 1 shared gate*.
       2. *Shared-gate / upstream-control perturbation* (`cut` / withhold upstream trigger) — splits *2 separate stores behind 1 shared gate* from *2 independent stores*.
     - **Conservative Ensemble Prediction (`PredictAcrossClass`):**
       - Every member predicts `Supports` → `Supports`;
       - Any member predicts `Breaks` → **`Breaks`** (never false-safe!);
       - Mixed `Supports` / `Resists` / `Untested` → **`Untested`** (explicitly flags need for discriminating probe!).
       - Mathematically guarantees **zero false-safe predictions**!

#### B. Reverse Discovery (`Nouns → Verb Role Contract` + Galois Round Trip)

```csharp
namespace Gojo.EncodingC.Vessel.Nouns;

public enum VesselBodyRoleClass
{
    StructurallyValidReady,
    StructurallyValidUnready,   // Failed live (e.g. ShortAtSource) but rescued by bounded state-readiness probe
    StructurallyDisqualified,
    Unresolved
}

/// <summary>Finite, relabel-invariant, English-free structural role features over a body's participating surface.</summary>
[Flags]
public enum VesselRoleFeatureFlags
{
    None                    = 0,
    HasFiniteOwnedCell      = 1 << 0,   // Reachable owned cell with Cap >= 1
    RetainsWhenUnactuated   = 1 << 1,   // No unactuated exterior drain (stock holds when idle)
    HasAdmissibleOutflow    = 1 << 2,   // Active or recruitable/openable outflow path to participating port
    HasControlledRelease    = 1 << 3,   // Outflow is gated or recruitable spare (not uncontrolled leak)
    AcceptsInboundFlow      = 1 << 4,   // Exposed cell lane or proxy accepting inbound material
    ZeroBaselineRefusals    = 1 << 5    // Clean baseline WorldRefusalCount == 0
}

public sealed record VesselBodyClassification(
    int BodyIndex,
    VesselBodyFingerprint Fingerprint,
    VesselBodyRoleClass Class,
    VesselRoleFeatureFlags Features,
    VesselPressureKind? FailurePressure);

public sealed record VesselInducedRoleContract(
    VesselRoleFeatureFlags RequiredFeatures,                     // Minimal discriminating conjuncts (every bit justified!)
    VesselRoleFeatureFlags CommonPositiveFeatures,               // Full S-boundary (most specific)
    IReadOnlyDictionary<VesselRoleFeatureFlags, int> JustifyingNegativeIndex,
    int ReadyPositives,
    int UnreadyPositives,
    int DisqualifiedNegatives,
    int UnresolvedCount);
```

**Algorithm (`VesselReverseInducer.Induce`):**
1. **Factor out readiness first:** Certify each body in the open verb slot. If `NotReached` with `ShortAtSource` (or `BlockedByRoom`), test a bounded readiness probe (`fill` source to `1` / Live `recruit` clear). If that flips to `Reached`, classify `StructurallyValidUnready` (positive for structure!). Otherwise `StructurallyDisqualified`.
2. **Extract relabel-invariant `VesselRoleFeatureFlags`** purely from each body's `VesselMachine` structure + baseline `VesselPressureRead` (zero English, zero raw cell index dependence).
3. **Compute `CommonPositiveFeatures` (`S`):** bitwise AND across all `StructurallyValid*` bodies.
4. **Minimize to `RequiredFeatures`:** greedily drop any bit from `S` whose removal still excludes 100% of `StructurallyDisqualified` bodies (checking single-feature necessity so every retained bit maps to a concrete `JustifyingNegativeIndex`!). Remaining bits outside `RequiredFeatures` stay explicitly open/unconstrained.
5. **Galois Round-Trip Check (`VerifyRoundTrip`):** Feed Forward-synthesized bodies (from Suite C) into `Induce`, verify `RequiredFeatures` matches the training role contract and classifies held-out bodies cleanly with zero false-safe errors!

---

## 3. Concrete Walkthrough of the 4 Milestone 2 Test Suites (All Name-Stripped)

### Suite A — Provenance & Live Behavior (*Intact Bucket* vs. *Cracked Bucket* vs. *Colander* + Unknown History)
- **Fixtures (reusing `stage2_expectations.md` shapes, zero English labels read):**
  - `N0` (*Intact Bucket*): `C 3 3; C *; O c0` + passive `expect-retention` + `Provenance(Origin: N0, Build: ["cell 3 3", "cell *", "watch c0"])`.
  - `N1` (*Cracked Bucket*): `C 3 3; C *; P 0-1 1; O c0` + passive `expect-retention` + `Provenance(Origin: N0, Build: [...], Delta: ["add 0-1 1"])`.
  - `N2` (*Colander*): **byte-identical body to `N1`** + passive `expect-drainage` + `Provenance(Origin: N2, Build: ["cell 3 3", "cell *", "add 0-1 1", "watch c0"])`.
  - `N3` (*Unknown Leaky Vessel*): **byte-identical body to `N1`** + `Provenance: null`.
- **Falsifiable Assertions:**
  1. `VesselDiff.Between(N1_trace, t, N2_trace, t)` reads `Unchanged` for every tick `t = 0..7` (live draining behavior is identical!).
  2. `VesselProvenanceEvaluator.Evaluate` yields: `N0 -> (Intact, Conforming)`, `N1 -> (Modified, Deviating @t1)`, `N2 -> (Intact, Conforming)`, `N3 -> (Unknown, ...)` — proving `Unknown` NEVER collapses into `Intact`!
  3. Passing `N1` + its violated retention expectation into M1 `VesselPlanner.Plan(..., Repair)` discovers the exact 1-edit repair `cut 0` restoring `Conforming`!
  4. `N0.Fingerprint.StateHash != N1.Fingerprint.StateHash`, while `N1.Fingerprint == N2.Fingerprint` (body fingerprint is purely structural, independent of lens strings or norms!).

### Suite B — Multi-Facet Affordances, Avoidances, Two-Stage M1 Retrieval & Abstract Slice Transfer
- **B1 — Physical Contextual Reuse & Avoidances (4-Box Scene + `sitter` Load Driver):**
  - Scene machines: `M0` (`sitter` with formal `C ?`, `C 3 3`, `P 1-0 1`), `M1` (`box-sturdy`, strength 4), `M2` (`box-flimsy`, strength 2, `P~` seat/contents collapse), `M3` (`box-of-fragile-eggs`, outer strength 3 holds sitter, inner egg threshold 1 triggers `P~` egg rupture!), `M4` (`mystery-box`, sturdy cap 6 / strength 5, **absent from cache = `Untested`**).
  - Pre-evaluate `M1`, `M2`, `M3` via `VesselSliceEvaluator` on the `SitLoad` slice (`PhysicalInstance` mode):
    - `M1` → `Supports (TargetSliceMet: true)`
    - `M2` → `Breaks (IrreversibleRupture, RecruitedSpares: [(0,0),(0,1)], TargetSliceMet: false)`
    - `M3` → `Breaks (CollateralNormBreach, BreachedNormIndex: eggRetention, TargetSliceMet: true)` (**crucial: seat held, eggs broke → still `Breaks`!**)
    - `M4` → `Untested` (not pre-probed!).
  - **Retrieval Assertions:**
    1. *All 4 boxes present:* M1 `VesselPlanner` with `VesselAffordanceBindingSource` certifies `plug c0 1.0` (`M1`) in minimal forks, with **0 forks spent on `M2` or `M3`** (pruned by Stage 1!).
    2. *Remove `M1` (only `M2`, `M3`, `M4` remain):* Stage 1 finds 0 `Supports` → Stage 2 tests `Untested` `M4` within `MaxUntestedPerAnchor` → certifies `plug c0 4.0` → **lazily writes back `Supports`** for `M4.Fingerprint` so a repeat query hits Stage 1 directly!
    3. *Only `M2` and `M3` remain:* With `PruneKnownBreaks = true`, planner returns honest `Unresolved` — zero crushed eggs, zero fabricated safe binding!
- **B2 — Abstract / Metaphorical Slice Transfer (`VesselSliceMode.AbstractTransfer`, No Source-Domain Instance):**
  - Target scene: upstream feed `M0` feeds downstream intake `M1` at `t1`, pauses during `t2..t4` (timed `cut 0 @2; recruit 0 @5`), resumes at `t5..t6`. Goal slice: keep `M1` intake `>= 1` across `t1..t6` with **no source-domain stone/bridge body**.
  - Candidate A (timed finite reserve triggered when upstream pauses `t2..t4`) → **`Supports`**!
  - Candidate B (equal-capacity reserve delayed until `t5`) → **`Resists`** (`MissedWindow` at `t2`)!
  - Dead-idiom slice (`CompileGoal` returns `null`) → rejected cleanly (`InvalidSlice`, 0 forks spent).

### Suite C — Forward Abductive Synthesis & Shared-Store vs. Shared-Gate Discrimination
- **C1 — Coupled `P~` Load→Rupture Synthesis:**
  - Seed body: `M0` with `c0 (C 2 2)` contents, `c1 (C 4 0)` seat (`O c0 c1`).
  - Goal 1 (positive-only: retain `c0 == 2` at baseline; accept load 2 into `c1` while keeping `c0 == 2`): `VesselForwardSynthesizer` yields `AlreadyReached` / uncoupled 2-cell body (0 rupture mechanism needed!).
  - Goal 2 (add avoidance/co-failure case: under `Load 3` into `c1`, `c0` permanently drops to `0` while `Load 2` still retains `c0 == 2`): `VesselForwardSynthesizer` (using M1 `VesselPlanner` + `S12`/`S13`) synthesizes a **coupled `P~` rupture body** (`landmark n1 2`, `cell *`, `spare 0-2 2 ^L0:+`) within `<= 64` forks, and certifies `Reached` on all cases!
- **C2 — Shared-Store (`H1`) vs. Separate-Stores (`H2`) vs. Shared-Gate (`H3`) Discrimination:**
  - All 3 bodies pass isolated single-outlet delivery tests → `VesselHypothesisDiscriminator` retains all 3 (`Surviving.Count == 3`).
  - Conservative prediction on sequential dual-drain query before probing: **`Untested` / non-false-safe** (0 false-safe predictions!).
  - Finite-dose drain on Outlet 1 before Outlet 2 splits `{H1}` from `{H2, H3}` via `VesselCandidates.EvaluateCandidates`;
  - Independent gate toggle splits `{H2}` from `{H3}`!

### Suite D — Reverse Verb-Role Induction, Readiness Separation, Galois Round Trip & Hygiene Gates
- **D1 — Reverse Role-Contract Induction (9 Name-Stripped Bodies: 6 Training + 3 Held-Out):**
  - Training pool: (1) intact gated store (`Ready`), (2) stocked store + word relay (`Ready`), (3) **empty intact store** (`StateUnready` — rescued by readiness probe!), (4) leaking colander (`Disqualified: Deviating/ShortAtSource`), (5) sealed store with zero exit (`Disqualified: no outflow`), (6) zero-cap wall (`Disqualified: BlockedByRoom`).
  - Verify `VesselReverseInducer.Induce` produces `RequiredFeatures = HasFiniteOwnedCell | RetainsWhenUnactuated | HasAdmissibleOutflow`, with every bit backed by its exact justifying negative index!
  - Verify 3 held-out bodies (unseen stocked store, unseen empty valid store, unseen leaking cracked store) classify 3/3 accurately with **zero false-safe predictions**, and exact invariance under cell renumbering (`RelabelCheck` permutation) and lens stripping!
- **D2 — Galois Round Trip (`A'' = A`):** Feed Suite C1's synthesized bodies (positive intact vs. ruptured negative) into `VesselReverseInducer` and verify the induced contract recovers the retention/rupture distinction on held-out bodies.
- **D3 — Hygiene, Frozen Core & Regression Gates:**
  - Grep gate across all `Gojo.EncodingC/Vessel/Nouns/*.cs`: zero `double`, `float`, `decimal`, `Math.`, zero refusal-string parsing, zero English capability flags (`IsContainer`, `IsFragile`, `IsBucket`, `IsTable`, `IsBridge`).
  - All 16 frozen Core files pass SHA-256 lock; all 18 Core files untouched; zero caller mutation on every M2 test; `dotnet test Gojo.slnx` passes `861 + new M2 tests` + `36/36` & `72/72` blind corpus replay.

---

## 4. Phased Implementation Plan (`M2.0` – `M2.3`)

Every stage leaves all 18 Core files in `Gojo.Encoding/Core/Vessel/` untouched, adds zero floats / `System.Math` / English tags, and ends with `dotnet test Gojo.slnx` green (`0` regressions, `0` warnings in `Vessel/`).

| Stage | Exact Files to Add / Touch | Falsifiable xUnit Gates | Biggest Risk & Early De-Risking |
|---|---|---|---|
| **`M2.0` — M1 Hooks, Fingerprints, Provenance & Lazy Store** | **Touch (minimal):** `Gojo.EncodingC/Vessel/Plan/VesselPlanner.cs` & `VesselBinder.cs` (add exact `RecordingsExecuted` charge for `EmitPipeCondition` + optional `onCertificate` callback).<br>**Add:** `Nouns/VesselBodyFingerprint.cs`, `Nouns/VesselNounProfile.cs`, `Nouns/VesselProvenanceEval.cs`, `VesselM2ProvenanceTests.cs`. | 1. **Suite A:** *Intact Bucket* (`Intact/Conforming`), *Cracked Bucket* (`Modified/Deviating`), *Colander* (`Intact/Conforming`), *Unknown Leaky* (`Unknown`), byte-identical live `VesselDiff` on cracked vs. colander, M1 Repair restores retention (`cut 0`).<br>2. **Fingerprint gate:** identical under random cell renumbering; distinct when cracked or emptied.<br>3. **Budget parity:** `EmitPipeCondition` recordings charged in `RecordingsExecuted`; all 861 baseline tests still pass. | *Risk:* Fingerprint collisions or accidental index sensitivity.<br>*De-risk in `M2.0`:* Compute canonical sorted integer tuples per cell/pipe degree + port-kind sequence and assert relabel invariance AND zero collisions across all `stage2_expectations.md` + `m1_fixtures.md` bodies! |
| **`M2.1` — Facet Slices, Avoidance Classifier & Abstract Bridge** | **Add:** `Nouns/VesselFacetSlice.cs`, `Nouns/VesselSliceEvaluator.cs`, `VesselM2SliceTests.cs`. | 1. **Physical avoidances:** `box-sturdy -> Supports`, `box-flimsy -> Breaks(IrreversibleRupture)`, `box-of-fragile-eggs -> Breaks(CollateralNormBreach, TargetSliceMet: true)`, `empty-bucket -> Resists(SourceUnready, StateUnready)`, port mismatch -> `Resists(PortKindMismatch)` in 0 ticks.<br>2. **Suite B2 (Abstract slice):** temporal *bridge across feed pause* separates timed reserve (`Supports`) from too-late equal reserve (`Resists`) with no physical bridge instance.<br>3. Dead-idiom slice rejected cleanly as `InvalidSlice`. | *Risk:* False-positive rupture detection when a body already had an active spare at `t=0`.<br>*De-risk in `M2.1`:* Snapshot pre-run dormant spare indices `!(p.Active) && p.Spare` before stepping and flag `IrreversibleRupture` strictly when a pre-run dormant spare transitions to active during the slice run! |
| **`M2.2` — Two-Stage Retrieval Inside M1 (`IVesselBindingSource`)** | **Add:** `Nouns/VesselAffordanceSource.cs`, `VesselM2RetrievalTests.cs`. | 1. **Suite B1 (4-box scene):** Stage 1 selects `box-sturdy` with 0 forks wasted on `box-flimsy`/`box-of-fragile-eggs`; removing `box-sturdy` triggers budgeted Stage-2 test of `Untested` `mystery-box` + lazy write-back to cache; removing `mystery-box` returns honest `Unresolved` (zero crushed eggs!).<br>2. **Surprise invalidation:** cracking a cached `Supports` box changes `StateHash`, invalidating stale cache automatically.<br>3. Lens-stripping invariance & zero caller mutation. | *Risk:* `VesselAffordanceBindingSource` silently injecting goal constraints the caller didn't declare.<br>*De-risk in `M2.2`:* Keep `VesselPhysicalGoal` strictly read-only in `Candidates(...)`; control `Breaks` pruning purely via explicit `VesselRetrievalPolicy` and verify every returned candidate through `VesselCertify.Path`! |
| **`M2.3` — Forward Synthesis, Discrimination, Reverse Induction & Hygiene** | **Add:** `Nouns/VesselForwardDiscovery.cs`, `Nouns/VesselReverseDiscovery.cs`, `VesselM2DiscoveryTests.cs`, `NextRound/m2_findings.md`. | 1. **Suite C1:** Positive-only allows decoupled body; adding `Load 3 -> retention loss` avoidance synthesizes coupled `P~` rupture body in `<= 64` forks.<br>2. **Suite C2:** Preserves `{H1, H2, H3}` equivalence class under isolated tests (0 false-safe predictions); finite-dose drain + gate toggle cleanly separate all 3.<br>3. **Suite D1–D3:** Readiness-factored reverse induction learns minimal relabel-invariant contract, passes 3/3 held-out + Galois round trip + static hygiene grep + 16-file SHA-256 + `861+` tests & `36/36` blind corpus replay. | *Risk:* Forward synthesis fork explosion with `S12` (`landmark`) + `S13` (`spare ^L:+`).<br>*De-risk in `M2.3`:* Constrain `S12` thresholds strictly to observed counts from contrasting cases (never sweeping `0..cap`) and lock a hard test ceiling of `<= 64` forks on Suite C1! |
