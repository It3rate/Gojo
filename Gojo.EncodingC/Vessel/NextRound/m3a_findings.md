# Milestone 3a Findings (`M3a-0` Dual Stitching + `W-typed` Shared-Capacity Multi-Kind Stock)

**Status:** **COMPLETE (Incubated, 18 Core files 100% untouched & SHA-256 locked)**
**Verification:** **`941 / 941` tests passing** (`369` `Gojo.Encoding.Core.Tests` + `572` `Gojo.EncodingC`, including `899` baseline + `42` new M3a & Audit Regression tests), `0` failures, `0` skipped, `0` warnings in `Vessel/`.

---

## 1. Arena Decisions Locked (3-Model Consensus)
- **Standalone Incubated Runtime (`Gojo.EncodingC/Vessel/Typed/`):** Zero edits to the 18 Core files in `Gojo.Encoding/Core/Vessel/` (SHA-256 verified). Zero ghost cells and zero shadow `VesselWorld`.
- **Machine-Local Anonymous Kinds (`1 <= K <= 4`) + Precompiled `O(K)` Seam Tables:** Cells store owner-local vectors `[0..K-1]`. Explicit seam kind maps handle bijections (validated by bijection-only union-find for cycle consistency) and directed many-to-one `CollapseToBulk` (`K > 1 -> K = 1`, explicit all-zero map required, never unioned). All `K = 1 -> K > 1` seams (`OneToManyRefused`), multi-kind exterior `*` supplies (`AmbiguousExteriorSupply`), and `Cost > 1` on `K >= 2` (`UnsupportedTypedCost`) are refused as data.
- **Offer-Time Kind Selection + Single Shared Destination Room:** Per-cell `_krot[g]` advances per offered unit inside `Offer` **only** on multi-kind pipes (`PopCount(SrcEffectiveMask) >= 2`); single-kind pipes never touch `_krot[g]` (preventing sibling bulk-pipe starvation). Destination `Accept` uses one unified start-room budget (`cap - Sum(n0[g])`) and exact Core `_irot`.
- **Structural Separation Lines (Zero Global `rank`/Density):** Stratified separation (*gravy fat separator* vs. *ordinary top-pouring jug*) is expressed purely via selective pipes + per-kind count landmarks (`L n0#0 0` vs. `L n0#1 0`).
- **"Slurry Until a Machine Cares":** Rule A static analyzer (`VesselTypedCollapse`) certifies components with zero kind-selective elements for exact `K = 1` scalar collapse (verified differentially across 200 seeded random `K = 2..4` components); Rule B enforces irreversible many-to-one collapse with refusal on downstream re-typing.
- **Zero Contamination of M1/M2 Switches:** Typed clauses, certifier, planner, body key, harness, and S/G selectivity induction live cleanly in `Typed/` (reflection test enforces zero `Typed/` types deriving from `VesselGoalClause`).

---

## 2. What Milestone 3a Unlocks (Verified Across Suites E–H + Audits)
1. **Suite E (`M3a-0`, `6` tests — `VesselM3aDualStitchTests.cs`):**
   - Buyer ↔ Seller same-root focus swap (`VesselCertify.Path`) proves exact raw `WorldRevision` equality and identical crossings.
   - M2 harness role swap (`VesselDualCheck.CheckHarnessDual`) proves bidirectional protected-vs-response clause duality and peer-/edit-remapped `CanonicalRevision` equality.
   - Farmer → Grocer → Customer 3-party nested chain (`t1`/`t2`, lossless `Reopen`), asymmetric refusal controls, and proof that `Orient` mirrors words without swapping material direction.
2. **Suite F (`M3a-1`, `12` tests — `VesselM3aParityTests.cs`, `VesselM3aKernelTests.cs`):**
   - **Bit-identical `K = 1` independent differential parity** against Core across **all 210 blocks** in `primitives_library.md` (all 196 primitives), timed-edit/socket/cell-append/`Cost > 1`/spare/`Use`/mid-run-refusal canaries, and **300 seeded random VESSEL-3 worlds**.
   - Shared-room contention & no same-tick room reuse, bijection-class conservation with coarsening outflow ledger, `KindAbsentAtSource` & `RoomTakenByOtherKind` pressure witnesses, `n<c>#<k>` landmarks with 1-tick socket latency, and `VesselTypedDiff` three-way honesty (`Changed | Unchanged | Unobserved` across opposite mixes at equal total).
3. **Suite G (`M3a-2`, `6` tests — `VesselM3aBulkTests.cs`):**
   - `_krot` round-robin, partial-acceptance ordered prefix commit, single-kind non-starvation of sibling bulk pipes, **200 seeded random Rule A exact slurry collapse** differential proofs, reversible `K = 2` bucket-to-filter vs. irreversible `K = 2 -> K = 1` collapse, meter exhaustion, Fiat prohibition, and bounded quantum work.
4. **Suite H (`M3a-2`, `8` tests — `VesselM3aIntegrationTests.cs`, `VesselM3aHygieneTests.cs`):**
   - **`A10` Mixed Cargo:** `VesselTypedPlanner` synthesizes *"drain `#1` to exterior to free shared room, then load `#0`"* while keeping clean loading bay free of `#1`.
   - **`B05` Reject Diverter:** `VesselTypedPlanner` masks accept route `#0` and reject route `#1` while preserving `#0` delivery.
   - **Coffee Filter vs. Colander:** Coffee filter `Supports`; colander `Resists` (when clean cup is response) or `Breaks(Contamination)` (when clean cup is protected).
   - **Gravy Fat Separator vs. Top-Pouring Jug:** Separated cleanly (`Supports` vs. `Resists`, distinct `VesselTypedBodyKey` at equal scalar total) using structural oil-line landmark `L n0#0 0` with **zero global rank**.
   - **Reverse S/G Selectivity Induction:** Learns `{ReachKind(0, 1, #0), ¬ReachKind(0, 1, #1), SharedRoomClog(0, 1, #0, #1)}` with zero English tags and zero false-safe on held-out bodies.
   - **Hygiene:** All 18 Core SHA-256 hashes unchanged, zero floats/`Math.`, zero English domain kind strings, zero `.Lens`/`.Assumption` reads, zero refusal-string parsing, zero `VesselGoalClause` subclasses in `Typed/`.

---

## 3. Peer Code Audit Catches Fixed (`10` Regression Tests — `VesselM3aAuditRegressionTests.cs`)
The 3-model parallel audit (`m3a_audit_{codex,claude,agy}.md`) caught and we fixed:
1. **`M -` orientation (`0` vs `-1`) & uncertain gate formatting (`?K0~-`)** in `VesselTypedText` (Agy C1).
2. **`VesselTypedBodyKey` sequential canonical cell slots, full operative wiring (`Pins`/`Goals`/`Joins`/`Sockets`/`ProxyKindMaps`/`Edge`), and Claude's `_krot`-starts-at-0 identity symmetry law** for multi-kind pipes (Agy C2, Codex H, Claude H1 & L5).
3. **Atomic rollback on live edits** (`reverse`, `reorient`, `retarget`, `use`, `plug c<i>`, `cap` on `*`) + clearing stale `ProxyKindMaps` on re-plug (Agy C3, Claude H2 & H3).
4. **Quarantine of `KindCycleConflict` on direct `VesselTypedWorld`**, non-tautological **bijection-class per-kind conservation**, `q` selective payability, and `K = 1` exemption + exact-limit guard on `QuantumWorkCapped` (Codex, Agy C5 & M2, Claude M1 & L1).
5. **Surfacing `Validate()` `initIssues` before `Init()`** so malformed hand-built machines never throw and always return structured refusals, plus historical deduplicated `TypedRefusals` across `Reresolve()` (Agy H6, Claude C1 & L3).
6. **Tick-local snapshot topology (`VesselTypedMachineTopology`)** in `VesselTypedPressure`, `VesselTypedDiff`, and `VesselTypedCertify` so live `plug` and `cell` edits are accurately sampled per tick, plus `WorldRefusalCount` and `QuantumWorkCapped` propagating as `Unobserved`/`Refused` (Codex H, Agy H5).
7. **Rule A collapse analyzer** now rejects negated fixed exterior supplies, `Cost > 1`, mixed-K seams, and compile failures, and `VesselTypedStitch` requires an explicit all-zero map for `CollapseToBulk` (Codex H, Agy H1, Claude H4 & M6).
8. **`VesselTypedCertify` strictness:** validates all case probes before lowering, blocks path steps targeting `InertMachines` at any tick `t >= 0`, blocks `MaxAccepted` when `OpenSlotSkipCount > 0`, guards `EvalWord` bounds/open sockets/`AllMask`, and rejects zero-clause failed replays (Codex H, Agy C4, Claude M2).
9. **Harness & Planner polish:** strips driver probes from driver-inert control, withholds `Supports` on standing protection failure, inverts `SlicePort.KindMap` cleanly when `DriverPublishes`, enforces `MaxRecordings` via local composed meter, and maps contaminant kinds back into `PipeMachine`'s local coordinate across swapped seams (Agy H2 & H4, Codex M, Claude M3).
10. **Localized `SharedRoomClogAtom`** (strictly body machine `0`, reachable owner cell, per-cell control matching, all `bk != pk`) and **bidirectional multi-case `VesselDualCheck`** with endpoint-remapped `plug`/`socket` edits (Codex H/M, Agy H3 & M1, Claude M4 & M5).

---

## 4. Recommended Next Steps
1. **Optional `W-typed` Blind Sanity Check:** Run a quick 9–12 item blind cross-model test on unseen typed concepts (including intentional errors and explicit `W-identity` FIFO/LIFO & `W-mobile` out-of-scope walls) to verify generalization before promoting into Core.
2. **Commit Incubated M3a** (keeping 18 Core files untouched) OR **Promote `W-typed` into Core (`V 4`)** after the blind check passes.
3. **Milestone 3b (`W-identity`):** Per-unit parcel identity / FIFO / LIFO queues (deferred cleanly out of M3a).
