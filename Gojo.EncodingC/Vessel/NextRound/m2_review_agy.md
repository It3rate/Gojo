# Milestone 2 Phase 2 Cross-Review & Votes (Agy)

## Vote Summary

| Fork | Vote | Core Choice |
|---|---|---|
| **A. Body Key & Profile Scope** | **Hybrid (Claude + Codex)** | Claude's WL + capped-720 exact canonical `(Structure, State, Unique)` key, gated by Codex's exact `BoundContext`/horizon/scope match. Reject Agy's hash-only pruning. |
| **B. M1 Backlog B1 (Recordings)** | **Hybrid (Codex + Claude)** | Codex's pre-recording `IReplayMeter.TryReserve` gate metering every `Record` + `CheckPassivity`×2 + sensitivity + subsearch, surfaced via Claude's additive `MaxRecordings` / `RecordingsUsed` / `Certificate.Recordings`. |
| **C. Provenance & Deviation** | **Hybrid (Codex + Claude)** | Codex's `Unknown \| Reproduces \| Differs \| Refused` explicitly single-machine in M2 + Claude's replay-without-diff `DamageReport`; strictly decoupled from normative `Conforming`/`Deviating`. |
| **D. Facet Slices, Collateral & Breaks** | **Hybrid (Claude + Codex)** | Claude's `SliceCompile` + `VesselCollateralClassifier` + `Annotated`/Tier-3 rule + Codex's refill-persistence & no-drive control checks. Never silently extend caller goals on unprotected `Breaks`. |
| **E. Two-Stage Retrieval & M1 Seam** | **Hybrid (Claude + Codex)** | Claude's additive `VesselLaneRef? Target` on `VesselSkeletonBinding` + `IVesselCertificateObserver` + `VesselNounBindingSource : IVesselBindingSource` + `Harness`/`Scene` scopes + `MinimalityConditionalOnEvidence`, plus Codex's `UseTrial` body-selection wrapper and dedicated exploration ration. |
| **F. Forward Discovery & Experiment Choice** | **Hybrid (Codex + Claude)** | Dedicated tiny blind motif enumerator judged solely by `VesselCertify.Path` (rejecting Agy's M1-Repair synthesis), using Codex's nondominated/family-representative retention (fixing Claude's C1 bug) and `VesselCandidates.EvaluateCandidates` (banning `VesselOutcomeTable`). |
| **G. Reverse Induction & Readiness** | **Hybrid (Claude + Codex)** | Claude's port-indexed `ReachAtom`/`LeakAtom`/`SpareAtom` + S/G version space + explicit `ReadinessMenuExhausted` / non-closure reporting, strengthened with Codex's full-receiver-room contrast and decoy-cell co-reference check. |

---

## Fork-by-Fork Critique

### Fork A: Body Key & Profile Scope
- **Vote:** `Hybrid (Claude + Codex)` — Claude's `(StructureKey, StateKey, IsUnique)` exact canonicalizer (WL refinement + capped-720 permutation search, falling back to `Unique` on cap hit) combined with Codex's explicit `BoundContext` / horizon / `Harness` vs `Scene` witness scoping.
- **Pushback on Agy:** Agy's `(TopologyHash, StateHash)` multiset key (`m2_plan_agy.md:45–50`) is unsafe for authorizing pruning across instances: hash collisions or cospectral non-isomorphic graphs could cause false sharing and silently prune a valid candidate. Never prune on an unverified hash.
- **Pushback on Claude & Codex:** Claude's WL + 720-cap canonicalizer (`m2_plan_claude.md:107–128`) is clean and honest (`Unique` disables cross-body sharing rather than guessing), while Codex's `BoundContext` (exact peer/port signature) guards against silent transfer across mismatched neighbour topologies.
- **Edge cases:**
  - `VesselMachine` contains `Orient`, `Rotors`, `Proxy` formal vs stitched slots, and port `Kind` (`Cell` vs `Word`). Ensure canonicalization hashes *all* of these — including pipe `P~` vs `P`, negative weights/capacities, and rotor phase/period — and canonicalizes port indices only by port *role*, never by numeric ID.
  - A `Scene` witness on revision `R1` must never suppress a candidate after a `WorldRevision` change or under a longer horizon (`Witness.Horizon < Goal.Ticks` ⇒ `Untested`, matching Claude `m2_plan_claude.md:139`).

### Fork B: M1 Backlog B1 (Recording Metering)
- **Vote:** `Hybrid (Codex + Claude)` — Codex's pre-recording reservation gate (`IReplayMeter.TryReserve(int count)`) threaded into `VesselCertify.Path`, `VesselBinder.EmitPipeCondition`, and M2 harness/discovery loops, surfaced through Claude's additive `VesselPlanBudget.MaxRecordings`, `VesselPlanResult.RecordingsUsed`, and `VesselPathCertificate.Recordings`.
- **Code verification:**
  - `Gojo.EncodingC/Vessel/Plan/VesselBinder.cs:482–483` executes 2 unmetered `VesselProject.Record` calls (`posTrace`, `negTrace`) inside `EmitPipeCondition` completely outside `SharedCounters.TryCharge`.
  - `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:294–295, 304, 517, 560` executes `VesselPressureRead.Record`, `VesselProject.Record`, fallback per-clause `VesselProject.Record`, and `VesselExpectation.CheckPassivity` (which itself performs 2 recordings: with and without observer).
- **Pushback:** Claude's post-hoc counting (`m2_plan_claude.md:83–91`) lets a single `Certify.Path` call overshoot `MaxRecordings` before the planner notices, whereas Codex's pre-recording reservation (`m2_plan_codex.md:17–21`) enforces a hard cap before launching `Record` or `CheckPassivity`×2. Keeping `MaxRecordings = null` by default preserves all 861 existing tests and `ForksUsed`/`TicksExecuted` bit-for-bit.
- **Edge case:** In `VesselCertify.cs:294–295`, `VesselPressureRead.Record` + `VesselProject.Record` run back-to-back per case. Count both (2 recordings per case, +1 if fallback clause/focus recording fires, +2 per `CheckPassivity` clause) so `RecordingsUsed` matches an independent wrapper counter 1:1.

### Fork C: Provenance & Deviation
- **Vote:** `Hybrid (Codex + Claude)` — Codex's explicit single-machine boundary (`Unknown | Reproduces | Differs | Refused`, multi-machine assemblies stay `Unknown` in M2) paired with Claude's `DamageReport` that attributes damage by replaying `RootBuild` without `DiffSteps` and contrasting against the actual machine.
- **Code verification:** `Gojo.Encoding/Core/Vessel/VesselExpectation.cs:399–410` confirms `VesselExpectation.Provenance` replays a single `VesselDerivation` from `new VesselMachine(derivation.Orient)` and compares `VesselText.WriteMachine`. Furthermore, `ToDerivation` emits `@0` edits only (suffix, not full build unless appended to `RootBuild`).
- **Pushback:** Agy's plan glossed over the single-machine limit of `VesselExpectation.Provenance`; Codex (`m2_plan_codex.md:27–31`) caught it cleanly. Claude's attribution of `DiffStep(i)` by replaying `RootBuild` alone (`m2_plan_claude.md:173–183`) is strictly sharper than only checking `RootBuild + DiffSteps`, because it proves *which* diff step introduced the behavioral break while keeping provenance completely decoupled from normative `VesselExpectation.Evaluate`.
- **Edge case:** If `VesselMachine` is modified by timed edits (`@t > 0`) during a run, `Provenance` on the initial machine still returns `Reproduces`; ensure `VesselNoun` records `Origin` as initial-structure provenance only, never claiming post-tick structure matches `RootBuild`.

### Fork D: Facet Slices, Collateral & Breaks
- **Vote:** `Hybrid (Claude + Codex)` — Claude's `VesselFacetSlice` + `SliceCompile` + total `VesselCollateralClassifier` + Tier-3/`Annotated` policy, reinforced with Codex's no-drive control baseline and refill-after-load-removal persistence probe.
- **Pushback:**
  - Agy's "auto-add collateral guards to caller goals" would silently mutate the caller's contract — rejected. Claude's split (`m2_plan_claude.md:260–271`) is right: caller-protected sites in the goal/request trigger hard pruning; *unprotected* `Breaks` witnesses only demote to Tier 3 and attach `Annotated` warnings, never silently rewriting the caller's goal.
  - Claude's control run (`m2_plan_claude.md:204`, cutting driver feed pipes at `@0`) has a subtle loophole: if the driver holds pre-filled stock on a pipe directly wired into the body, cutting *all* driver-owned pipes (via `InertMachines` on the driver, mirroring `VesselCertify.cs:248–252`) gives a cleaner zero-drive control than selectively cutting "feed pipes."
  - Claude's `Irreversible` detector (`m2_plan_claude.md:217`, `VesselDiff(control@T, driven@T)` after `DriveOffTick`) can fire falsely on a reversible cell that merely retained legitimate transferred stock! Netting port-crossing transfers helps, and pairing it with Codex's post-load refill persistence probe (`m2_plan_codex.md:45`) cleanly distinguishes latched `P~` rupture from retained load.
- **Edge case:** Check `Pressure.Transfers` on `P~` indices directly for `Rupture` (an accepted transfer across a rupturable pipe is an exact core witness, zero heuristic netting required), and degrade `Irreversible` to `Reported` (not `Breaks`) whenever port-netting is ambiguous (as Claude's M2.1 spike rightly specifies).

### Fork E: Two-Stage Retrieval & M1 Seam
- **Vote:** `Hybrid (Claude + Codex)` — Claude's additive `VesselLaneRef? Target = null` on `VesselSkeletonBinding` (`Gojo.EncodingC/Vessel/Plan/VesselSkeletons.cs:50–54`), `IVesselCertificateObserver`, `VesselNounBindingSource : IVesselBindingSource`, `Harness`/`Scene` scopes, and `MinimalityConditionalOnEvidence`, combined with Codex's `UseTrial` body-selection wrapper and dedicated exploration ration.
- **Code verification:** `VesselSkeletons.cs:50–54` has only `(Lens, EditClass, Edits, StepWeight)` — zero machine-readable target. Without Claude's additive `Target` field (populated in `BuildCrossMachineRoute` and `BuildCrossMachineWordGate`), any `IVesselBindingSource` would be forced to parse `Lens` or split `Edits` text — violating hygiene!
- **Pushback:** Codex's standalone `UseTrial` wrapper (`m2_plan_codex.md:50–54`) bypasses M1's `IVesselBindingSource` seam for multi-object scenes (like B1/B6 where M1's planner picks among peer machines in one scene), whereas Claude's `VesselNounBindingSource` exercises the real seam. Keeping *both* — `VesselNounBindingSource` inside `VesselPlanner` for scene-level peer binding AND `UseTrial` inside `VesselNounPlanner` for library-level harness screening with a separate probe ration — covers Suites A–D cleanly.
- **Edge case:** When `VesselNounBindingSource` prunes a `Breaks`/`Resists` peer, `VesselPlanner` must mark `MinimalityConditionalOnEvidence = true` on the `VesselNounPlanResult` so M1's unqualified minimal-class claim is never silently weakened.

### Fork F: Forward Discovery & Experiment Choice
- **Vote:** `Hybrid (Codex + Claude)` — Dedicated tiny blind motif enumerator judged solely by `VesselCertify.Path` (using `fill` only inside probe doses), retaining **all nondominated / family-representative survivors** per cost cap (Codex), and ranking separating experiments strictly via `VesselCandidates.EvaluateCandidates` (banning `VesselOutcomeTable`).
- **CRITICAL BUG IN AGY (`m2_plan_agy.md` Fork 5):** Agy proposed synthesizing stocked bodies via M1 Repair (`VesselPlanner.Plan(..., Repair)`). Verified against `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:48–52`: `IsFiatAction` **forbids** `cell <cap> <init>` whenever `init > 0` (stock creation by fiat!), M1 Repair only emits unit-capacity `cell 1 0`, and M1 `MinimalClass` keeps only the single cheapest `EditCount`. Agy's M1-Repair approach cannot even synthesize a stocked body or preserve multi-topology ambiguity in C1. **Reject Agy's Fork 5.**
- **CRITICAL BUG IN CLAUDE (`m2_plan_claude.md:334, 489`):** Claude defines the surviving class as *"all survivors at the lowest element count that has any"* (`line 334`), then asserts in C1 (`line 489`) that this lowest-element-count class holds **all three** topologies `{1 store + 2 outlets, 2 stores + 2 outlets, 2 stores + 1 shared gate}`. **Contradiction!** Those three topologies have strictly different element counts (1 cell vs 2 cells vs 2 cells + gate); keeping only the lowest element count prunes the other two immediately before C2's experiment chooser ever runs! Codex's rule (`m2_plan_codex.md:57–61`: enumerate within a declared budget cap and retain all fitting family representatives / structural nondominated variants) avoids this bug.
- **CRITICAL HYGIENE BUG IN CLAUDE (`m2_plan_claude.md:45`):** Claude cites `VesselOutcomeTable.Separate` in §1.1. Verified at `Gojo.Encoding/Core/Vessel/VesselOutcomeTable.cs:70, 103`: `VesselOutcomeTable.Evaluate` filters `rec.Refusals.Where(r => !r.StartsWith("world:", ...))` and groups branches via `.ToString()`. Codex (`m2_plan_codex.md:10`) is right: **ban `VesselOutcomeTable` from M2's semantic path** and use `VesselCandidates.EvaluateCandidates` exclusively.

### Fork G: Reverse Induction & Readiness
- **Vote:** `Hybrid (Claude + Codex)` — Claude's parametric port-indexed relation atoms (`ReachAtom`, `LeakAtom`, `SpareAtom` extracted by pure graph reads) + S/G version space (`m2_plan_claude.md:347–385`) + explicit `ReadinessMenuExhausted` & non-closure reporting (D4), upgraded with Codex's full-receiver-room contrast and decoy-cell co-reference check (`m2_plan_codex.md:65–68`).
- **Pushback:** Claude's readiness menu (`m2_plan_claude.md:344`: `{all owned cells filled to cap, all owned cells emptied}`) has two blind spots:
  1. **Full-receiver false negative:** If the harness receiver is already full, a valid source looks like `WrongStructure` unless the readiness menu also probes receiver-room contrast.
  2. **Decoy-cell false positive:** On a body with two cells (one stocked decoy, one wired to the port), filling all cells can pass a transfer test even when the stocked cell is disconnected from the port — Codex's co-reference / per-cell attribution check catches this via `Pressure.Transfers` (`SrcOwnerCell`/`DstOwnerCell`).
- **Edge case:** Enforce Claude's 256-subset cap on `G` with an explicit `VersionSpaceTruncated` flag (never silent truncation), and test D6's Galois round trip on an *independent* held-out pool with near-miss bodies so closure isn't trivially true on the training set alone.

---

## Top 5 Concrete Bugs / Loopholes Caught Across All 3 Plans

1. **Claude C1 Lowest-Element-Count Contradiction (`m2_plan_claude.md:334, 489`):** Keeping only the strictly lowest element count prunes 2-store and shared-gate topologies in C1, making C1–C2 impossible. **Fix:** Retain all fitting nondominated / family-representative candidates up to the motif grammar's declared element cap.
2. **Agy M1-Repair Synthesis Impossibility (`m2_plan_agy.md` Fork 5):** `VesselCertify.IsFiatAction` (`VesselCertify.cs:48–52`) rejects `cell <cap> n>0`, M1 Repair only emits `cell 1 0`, and M1 `MinimalClass` collapses multi-topology ambiguity to one cheapest `EditCount`. **Fix:** Dedicated tiny blind motif enumerator judged by `VesselCertify.Path` (doses only via probes).
3. **Claude `VesselOutcomeTable` Hygiene Leak (`m2_plan_claude.md:45`):** `VesselOutcomeTable.cs:70, 103` parses `"world:"` prefixes on refusal strings and groups outcomes via `.ToString()`. **Fix:** Ban `VesselOutcomeTable` from M2; use `VesselCandidates.EvaluateCandidates` only.
4. **Agy Unsafe Hash-Only Pruning (`m2_plan_agy.md:45–50`):** Pruning candidates via `(TopologyHash, StateHash)` without bijection/canonicalization risks silent false pruning on collisions or cospectral graphs. **Fix:** Claude's WL + capped-720 exact canonicalizer with `Unique` fallback + Codex's `BoundContext` match.
5. **Claude Control-Run & Readiness Blind Spots (`m2_plan_claude.md:204, 217, 344`):** Selectively cutting "feed pipes" misses pre-filled driver stock; `Irreversible` via raw `VesselDiff` can misclassify legitimately retained load; all-cells-filled readiness misses full-receiver and decoy-cell traps. **Fix:** Driver-inert control + `P~` transfer witness + refill persistence + receiver-room & decoy co-reference checks.

---

## Recommended Unified M2.0–M2.3 Stage Order

### M2.0 — Core-Untouched Plumbing, Metering & Exact Keys (~18 tests)
- **Files:**
  - `Plan/VesselSkeletons.cs`: add optional `VesselLaneRef? Target = null`.
  - `Plan/VesselBinder.cs`: populate `Target` in `BuildCrossMachineRoute` and `BuildCrossMachineWordGate`; reserve the 2 `EmitPipeCondition` sensitivity recordings (`VesselBinder.cs:482–483`) through `IReplayMeter`.
  - `Plan/VesselCertify.cs`: add `Recordings` to `VesselPathCertificate`; gate every `Record` and `CheckPassivity`×2 via optional `IReplayMeter`.
  - `Plan/VesselPlanner.cs`: add `IVesselCertificateObserver`, optional `MaxRecordings`, and `RecordingsUsed`.
  - `Nouns/VesselBodyKey.cs`, `Nouns/VesselProfile.cs`, `Nouns/VesselNoun.cs`: WL + 720-cap exact canonical key with `Unique` fallback, `BoundContext` / horizon / `Harness`-vs-`Scene` scoping, and `Summarize` truth table.
  - `VesselM2FoundationTests.cs`, `VesselM2HygieneTests.cs`: scaffold + 18-Core-file SHA-256 + reflection/source bans (including `VesselOutcomeTable` ban).
- **Gate:** All 861 existing tests + 36/36 + 72/72 replay unchanged (`ForksUsed`/`TicksExecuted` identical); `RecordingsUsed` matches an independent wrapper counter 1:1 across `CheckPassivity`×2 and `EmitPipeCondition`; 20 random renumberings produce equal keys, 10 near-misses produce distinct keys, and a forced cap hit returns `Unique` with zero sharing.
- **Primary risk:** Canonicalization hitting exponential symmetry blowup or missing a machine field (`Orient`, `Rotors`, `Proxy` formal/stitched, `P~` vs `P`). Mitigate with the 720 permutation cap (`Unique` fallback) and corpus hit-rate measurement before M2.1.

### M2.1 — Provenance, Facet Slices, Harness & Collateral Classifier (Suite A + B1, B7–B11; ~20 tests)
- **Files:**
  - `Nouns/VesselProvenanceRead.cs`: single-machine provenance (`Unknown | Reproduces | Differs | Refused`; multi-machine stays `Unknown`) plus replay-without-diff `DamageReport`, strictly decoupled from `VesselExpectation.Evaluate`.
  - `Nouns/VesselFacetSlice.cs`: `SliceCompile`, port roles, facet bindings.
  - `Nouns/VesselHarness.cs`: driver-inert no-drive control (`InertMachines`), refill-after-load-removal persistence probe, receiver-room contrast, and decoy-cell co-reference check.
  - `Nouns/VesselCollateralClassifier.cs`, `VesselM2Fixtures.cs`.
- **Gate:** Run a spike first on the egg-box (`P~` rupture via `Pressure.Transfers`) and colander-as-seat (`Drain` equal in driven & control runs); verify total classification `{Supports, Resists(cause), Breaks(collateral), NoWitness}` and zero coupling between provenance and normative expectation verdicts.
- **Primary risk:** False `Irreversible` flags from retained stock vs genuine irreversible damage. Mitigate by grounding `Rupture` directly in `P~` transfer events and degrading ambiguous netting to `Reported` (never `Breaks`).

### M2.2 — Two-Stage Retrieval Inside M1 (Suite B B2–B6; ~12 tests)
- **Files:**
  - `Nouns/VesselNounBindingSource.cs` (`: IVesselBindingSource`, reading `Target` directly, zero string parsing).
  - `Nouns/VesselSliceOracle.cs` (pure structural anchor → slice mapping; returns `null` outside scope).
  - `Nouns/VesselNounPlanner.cs` (Stage-1 harness/library `UseTrial` screening with dedicated probe ration + Stage-2 `VesselPlanner` + `MinimalityConditionalOnEvidence` + Tier-3 `Annotated` warnings).
- **Gate:** Baseline equivalence (empty store + null oracle ≡ `VesselPlanner.Plan` bit-for-bit on M1 fixtures); unified `MaxRecordings` hard cap never exceeded; B6 context-surprise write-back canary written first (scene surprise appends a scoped `Scene` witness without overwriting `Harness` witnesses).
- **Primary risk:** Harness evidence over-pruning a valid scene binding when neighbour contention differs. Mitigate via `MinimalityConditionalOnEvidence` and exact `BoundContext` scoping.

### M2.3 — Bidirectional Discovery (Suites C & D; ~18 tests)
- **Files:**
  - `Nouns/VesselMotifEnumerator.cs`: bounded blind motif grammar, judged solely by `VesselCertify.Path`, retaining all nondominated / family-representative survivors up to declared element cap.
  - `Nouns/VesselExperimentChooser.cs`: separating experiment ranker using `VesselCandidates.EvaluateCandidates` exclusively.
  - `Nouns/VesselRoleAtoms.cs`: pure graph-read port-indexed atoms (`ReachAtom`, `LeakAtom`, `SpareAtom`).
  - `Nouns/VesselRoleInduction.cs`: readiness classes (`Ready | NeedsPrep | WrongStructure | ReadinessMenuExhausted`), S/G version space with 256-subset cap + `VersionSpaceTruncated`, and held-out Galois round trip.
- **Gate:** C1 retains all 3 topologies (1 shared store, 2 separate stores, 2 stores behind shared gate) and C2 splits them in ≤2 experiments; D4 reports coarseness honestly instead of guessing; D6 closes on an independent held-out pool with near-misses; D7 hygiene + 18-Core-file SHA + `CallerUntouched` on every certificate + all 861 + ~68 M2 tests green.
- **Primary risk:** Motif grammar or atom language too weak (fails C1/D2) or too wide (combinatorial blowup). Mitigate by freezing the grammar before fixtures, hard-capping candidates (64) and `G` subsets (256), and surfacing truncation flags honestly.
