# Milestone 2 Findings: Richer Nouns — Affordances, Avoidances, Facet Slices, Provenance & Bidirectional Discovery

**Date:** 2026-12-04  
**Baseline:** `a5b95703` (`861 / 861` tests: `369` Core + `492` EncodingC)  
**Exit Result:** **`898 / 898` tests passing** (`369` Core + `529` EncodingC; `+37` M2 tests, `0` failures, `0` warnings in `Vessel/`), **`36 / 36` items & `72 / 72` probes sealed blind corpus replay passing**, **all 18 files in `Gojo.Encoding/Core/Vessel/` byte-identical and SHA-256 locked**.

---

## 1. Arena Process & Key Architectural Decisions

Milestone 2 ran end-to-end in 3-model Herdr arena style (`m1-codex`, `m1-claude`, `m1-agy`):
1. **Conceptual alignment:** `m2_take_*`, `m2_deepdive_*` (on `NounAffordances.md`), and `m2_metaphor_*` established the split between *physical contextual reuse* (whole concrete body stays live so unselected facets can break) and *abstract/metaphorical slice transfer* (zero source-domain physical instance; bringing a physical object into a metaphor collapses it structurally; dead idioms drop out at structural compilation).
2. **Independent proposals & 3-0 voting convergence:** `m2_plan_*` → `m2_review_*` → `m2_unified_plan.md` reached unanimous 3/3 agreement across all 7 forks:
   - Keep all 18 Core files untouched (`Gojo.EncodingC/Vessel/Nouns/` for all M2 runtime code + strictly additive `Plan/` plumbing).
   - Pre-recording reservation meter (`IVesselReplayMeter`) closing M1 backlog item `B1`.
   - Exact canonical relabel-invariant `(Structure, State, Unique)` body keys via WL refinement + 720-cap permutation search (`Unique` fallback guarantees zero false sharing; `VesselShapeBucket` is prefilter-only).
   - Purely structural single-machine provenance (`Unknown | Reproduces | Differs | Refused`) strictly decoupled from normative health (`Conforming | Deviating | Unresolved`).
   - Data-defined `VesselFacetSlice` + paired driver-inert no-drive control harness + post-load-removal no-load-controlled recovery persistence probe.
   - Two-stage retrieval (`VesselNounPlanner` + `VesselNounBindingSource` reading `VesselSkeletonBinding.Target` directly, zero edit-string parsing, Harness vs. Scene scopes, unprotected `Breaks` demoted to Tier 3 + annotated without silently mutating caller goals).
   - Blind bounded forward motif enumerator retaining nondominated family & rupture-variant representatives (zero false-safe predictions) + `VesselCertify.Path`-only experiment chooser (`VesselOutcomeTable` banned).
   - Readiness-factored reverse verb-role induction (source-local prep + separate receiver-room contrast + time-ordered transfer co-reference) with parametric port-indexed atoms, S/G version space preserving all minimum-cardinality ties, explicit coarseness failure reporting, and non-tautological Galois round trip.
3. **Parallel 3-model peer code audits (`m2_audit_{codex,claude,agy}.md`):** Caught and fixed high-impact defects before sign-off (all locked by `VesselM2AuditRegressionTests.cs`), including:
   - Pipe-indexed vs. cell-indexed landmark atoms (`f,t,b,d,g,r,s` vs. `n,m,p,o,q`) and `VesselRefKind.Cell` remapping in `VesselBodyKey` / `IsGoalProtected`.
   - Multi-case slice lowering & classification across ALL cases + unresolved protection terms never returning `Supports`.
   - Full `SliceKey` serialization (`Projection.Lanes`/`Passages`, `InertMachines`, `DriveOffTick`, `Phase`/`Expectation` contracts).
   - Scene write-back collateral checking (preventing unprotected egg-box from writing clean Scene `Supports`) and single-step guard (preventing incomplete multi-step prefixes from writing false Scene `Resists`).
   - Meter cap intersection (`budget.MaxRecordings` ∩ `policy.MaxRecordings` ∩ external meter) + shared Stage 1/Stage 2 fork/tick budgets + preserving Stage-1 certified winners on Stage-2 exhaustion.
   - Forward synthesis grouping by `(Family, HasLatchedRupture, HasStatelessLeak)` so unobserved rupture hypotheses survive positive-only tests and yield `PossibleBreak` instead of false-safe `Agreed(Supports)`.
   - Time-ordered causal transfer co-reference (`VerifyTransferCoReference`), `ReadinessMenuExhausted -> Undetermined`, no-load-controlled recovery persistence (rejecting pre-leaking colanders), cloned-source rejection in `Abstract` mode, multi-machine internal seam rebasing, and exact per-path bound target warning tracking.

---

## 2. Artifacts Added & Modified

- **Additive M1 plumbing (`Gojo.EncodingC/Vessel/Plan/`):**
  - `VesselSkeletons.cs` (`VesselLaneRef? Target = null` on `VesselSkeletonBinding`, populated on cross-machine routes and word gates)
  - `VesselCertify.cs` (`IVesselReplayMeter`, `Recordings`, `MeterExhausted`, pre-recording reservations before every `Record` and `CheckPassivity`×2)
  - `VesselBinder.cs` (`Meter` on `VesselStaticBindingSource`, sensitivity reservation in `EmitPipeCondition`, `Target` on `EmitOpenSlot`, `AtMask` bidirectional landmark anchor fix)
  - `VesselPlanner.cs` (`IVesselCertificateObserver`, `MaxRecordings`, `RecordingsUsed`, cap-intersecting `PlanReplayMeter`, non-mutating meter scoping)
- **New M2 runtime (`Gojo.EncodingC/Vessel/Nouns/`, 15 files):**
  - `M2.0`: `VesselReplayMeter.cs`, `VesselBodyKey.cs`, `VesselProfile.cs`, `VesselNoun.cs`
  - `M2.1`: `VesselProvenanceRead.cs`, `VesselFacetSlice.cs`, `VesselCollateralClassifier.cs`, `VesselHarness.cs`
  - `M2.2`: `VesselSliceOracle.cs`, `VesselNounBindingSource.cs`, `VesselNounPlanner.cs`
  - `M2.3`: `VesselMotifEnumerator.cs`, `VesselExperimentChooser.cs`, `VesselRoleAtoms.cs`, `VesselRoleInduction.cs`
- **New M2 test suites (`Gojo.EncodingC/Vessel/`, 9 files, 37 tests):**
  - `VesselM2HygieneTests.cs` (18-Core-file SHA-256 lock + static source scans)
  - `VesselM2FoundationTests.cs` (metering parity, truncation honesty, 20×5 renumberings, 10 near-misses, cap-hit `Unique`, profile truth table, `Target`)
  - `VesselM2Fixtures.cs` (name-stripped fixtures for Suites A–D)
  - `VesselM2ProvenanceTests.cs` (Suite A: A1–A7)
  - `VesselM2SliceTests.cs` (Suite B harness: B1, B1b, B7, B8–B11)
  - `VesselM2RetrievalTests.cs` (Suite B retrieval: B2–B6, M1 baseline equivalence)
  - `VesselM2ForwardTests.cs` (Suite C: C1–C5)
  - `VesselM2ReverseTests.cs` (Suite D: D1–D6)
  - `VesselM2AuditRegressionTests.cs` (7 targeted audit regression tests locking every critical peer-audit catch)

---

## 3. Empirical Findings & Honest Limits (Where M3 Begins)

1. **Exact causal socket latency matters:** VESSEL-3 `Gather()` delivers peer word updates on the *next* tick. In Suite B's Abstract Bridge, a 1-tick causal lead on the pause signal separates an on-time finite reserve (`Supports`) from an equal-capacity 1-hop delayed reserve (`Resists` at `t2`), an ungated endless reserve (`Resists` on temporary `MaxAccepted=1`), and a literal empty physical bridge (`Resists: ShortAtSource`).
2. **Uncertainty stays explicit, never folded into false confidence:**
   - `Untested` (absent key, short horizon, world refusal, unresolved protection, or meter exhaustion) never collapses into `Resists` or `Supports`.
   - `ReadinessMenuExhausted` on unprobed readiness blockers stays `Undetermined`, never `WrongStructure`.
   - `CoarseFailurePairs` in Suite D4 explicitly reports the indistinguishable `(positive, negative)` pair when timing-dependent behavior exceeds the graph-level atom language, rather than guessing a contract.
   - `Truncated`, `VersionSpaceTruncated`, `MinimalityUnproved`, and `MinimalityConditionalOnEvidence` are always surfaced as data.
3. **Explicit M3 walls respected (zero creep):**
   - **W-typed:** Every cell holds one undifferentiated integer count; port kinds (`Material` vs. `Signal`) are the only typing.
   - **W-mobile:** Bodies do not relocate across scenes during a run.
   - **W-identity:** Profile sharing is structural+state canonical key equality (not persistent individual object tracking across unseen mutations).
   - **Multi-machine provenance:** Verified provenance replay in M2 is single-machine only; multi-machine assemblies explicitly return `Unknown`.
