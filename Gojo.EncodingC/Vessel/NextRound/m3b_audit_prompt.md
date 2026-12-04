# Milestone 3b Peer Code Audit (`W-identity`: Per-Unit Parcel Identity & Ordered Cells)

You are one of 3 independent peer reviewers (`codex`, `claude`, `agy`) performing an adversarial code audit of the newly implemented **Milestone 3b (`W-identity`)** incubation layer in `/home/robin/Work/Gojo/`.

## Files to Audit (Read directly from `/home/robin/Work/Gojo/`)
1. Unified Blueprint:
   - `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3b_unified_plan.md`
2. All 13 `W-identity` implementation files in `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/Identity/`:
   - `VesselIdModel.cs`
   - `VesselIdText.cs`
   - `VesselIdStitch.cs`
   - `VesselIdCollapse.cs`
   - `VesselIdClauses.cs`
   - `VesselIdRuntime.cs`
   - `VesselIdEdits.cs`
   - `VesselIdPressure.cs`
   - `VesselIdCertify.cs`
   - `VesselIdHarness.cs`
   - `VesselIdPlanner.cs`
   - `VesselIdBodyKey.cs`
   - `VesselIdDiscovery.cs`
3. All 4 M3b test suites in `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/`:
   - `VesselM3bParityTests.cs`
   - `VesselM3bKernelTests.cs`
   - `VesselM3bWallBreakerTests.cs`
   - `VesselM3bDiscoveryHygieneTests.cs`

## What to Hunt For (Be Brutally Specific — Cite Exact File + Line Numbers!)
1. **Kernel & Runtime (`VesselIdRuntime.cs`, `VesselIdPressure.cs`):**
   - Any edge case where ordered exit (`Offer`), `_orot` / `_irot` advancement, `Accept`, `Move`, or `acceptOrder` can overtake, drop, clone, mis-order, mis-map kinds across seams, or diverge from `VesselTypedWorld` on Bag cells (including `forceGeneral`, negative/reversible/gated/cost>1/exterior pipes, `o<c>` vs `q<c>`, `HeadBlocked` vs `ShortAtSource`, `QuantumWorkCap` at `K=1` ordered).
   - Any edge case in `Reresolve()`, live `cell` append, `OrderHeld`/`BlockedByOrder`/`IdentityErased` emission, or bridge invariants `(I-a)`–`(I-d)`.
2. **Text, Stitch, Collapse, Edits (`VesselIdText.cs`, `VesselIdStitch.cs`, `VesselIdCollapse.cs`, `VesselIdEdits.cs`):**
   - Parsing/writing round-trip bugs (`C 4 F [1#0,2#1]`, `K=1`, empty `[]`, `0` anonymous parcels, duplicate IDs, malformed lines).
   - Transactional rollback leaks or missed invariant checks on live edits (`fill`, `cap`, `cost`, `add`, `spare`, `retarget`, `reverse`, `reorient`, `use`, `plug`, `cell`, `mask`).
   - Rule A collapse soundness bugs (e.g., proxy/mixed-K/negated exterior/coarsening edge cases).
3. **Certify, Harness, Planner (`VesselIdCertify.cs`, `VesselIdHarness.cs`, `VesselIdPlanner.cs`):**
   - `EvalParcelAt` / `EvalParcelDelivered` / `EvalOrder` / `EvalTyped` bugs (proxy resolution, open-slot skipping, `Window`, `KnownSeedIds` vs rebased IDs, `IdentityErased` detection, Fiat guard, inert-actor guard, `CallerUntouched`, meter accounting).
   - `VesselIdHarness.Evaluate` bugs (`StitchWithRebase` ID mapping with multiple drivers or body+driver colliding IDs, `IsWitnessedIdentitySwap` across kind-swapping seams or `ParcelAt`/`ParcelDelivered` with `Cell == null` or direction `Before`, standing-protection withholding, control probe stripping).
   - `VesselIdPlanner.Plan` bugs (`@(d+1)` timing, `Width > 1` over-popping, `MaxSteps` vs step count, protected blockers entering erasing `Bag`/`*`, cross-machine targets, gated/spare staging pipes, `PlanRecordingMeter` accounting).
4. **BodyKey & Discovery (`VesselIdBodyKey.cs`, `VesselIdDiscovery.cs`):**
   - Canonicalization / alpha-renaming / kind-symmetry / joint goal-binding bugs (e.g., `_krot` vs multi-kind pipes, ordered cells with multi-kind pipes, `ComputeWithBindings` tie-breaking when two `(cPerm, kPerm)` give same `Structure` or unseen goal IDs, `U:{Guid}` fallback).
   - Discovery probe bugs (`ProbeOrderPair`, `ProbeHeadBlocking`, `ShortestDistance` ignoring `Neg`/gated pipes, pre-loaded bodies, `K=1` vs `K=2`, meter accounting, false positives/negatives).
5. **Hygiene & Freeze Compliance:**
   - Any violation of zero Core edits, zero `Typed/` edits, zero floats/`Math.`, zero English domain literals, zero `.Lens`/`.Assumption` reads, zero refusal-string parsing, zero `Identity/` types deriving from `VesselGoalClause`/`VesselTypedClause`.

## Output Format
Write a concise, actionable audit report to your assigned output path:
- Group findings by severity: **Critical (C)**, **High (H)**, **Medium (M)**, **Low / Nit (L)**.
- For every finding, give: **File & Line**, **Concrete failure scenario / reproduction**, and **Exact recommended fix**.
- Do NOT edit any source files in `/home/robin/Work/Gojo/` — this is a read-only code audit.
