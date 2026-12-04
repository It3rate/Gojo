# Milestone 3b Unified Blueprint (`W-identity`: Per-Unit Parcel Identity & Ordered Cells)

**Baseline:** Commit `0b168dcb` (`941 / 941` tests passing; `18` Core files in `Gojo.Encoding/Core/Vessel/` SHA-256 locked; `Gojo.EncodingC/Vessel/Typed/` frozen as M3a differential oracle).
**Scope:** Incubate `W-identity` cleanly under `Gojo.EncodingC/Vessel/Identity/` (`namespace Gojo.EncodingC.Vessel.Identity`) with **zero edits** to the 18 Core files and **zero edits** to `Typed/`.

---

## 1. Locked Arena Decisions (Phase 2 Ballot Tally)

| Decision | Vote | Locked Specification |
|---|---|---|
| **Architecture** | **2–1 (1B)** | Zero-touch `Typed/` as frozen differential oracle. All-Bag scenes delegate whole to `VesselTypedWorld`/`VesselTypedPressure`; mixed/ordered scenes run standalone `VesselIdWorld` in `Identity/`. Mandatory **forced-general parity gate (`I1`)** runs `VesselIdWorld` directly (bypassing delegation) across all 210 `primitives_library.md` blocks + 200 seeded `K = 1..4` Bag worlds against `VesselTypedWorld`. |
| **Ordered Exit Law** | **3–0 (2A)** | **Single winning mouth per ordered owner per tick**, chosen cyclically via `_orot` (never reading/advancing `_krot`). Winning pipe `p_win` offers the **maximal contiguous admissible head prefix** up to `p_win.Width` (stopping at empty, first un-admitted kind, or quantum cap). Advance `_orot` past `p_win` on any non-empty offer (even if `acc == 0`); if all open outgoing pipes are `HeadBlocked`, leave `_orot` unchanged. Prefix commit (`seq[0..acc-1]`) guarantees **zero overtaking** for all `Width >= 1`. |
| **Parcel IDs & Erasure** | **3–0 (3A)** | Explicit positive root IDs (`Id > 0`, unique across world) + anonymous **`Id = 0`** tokens for exterior `*`, `Bag -> Ordered`, and `CollapseToBulk -> Ordered`. **Zero runtime ID minting** (`LiveAfter ⊆ LiveBefore`). `VesselIdStitch.Stitch` refuses colliding positive IDs (`DuplicateParcelId`); `StitchWithRebase` alpha-renames part IDs to disjoint scopes and returns old→new maps. |
| **Incubated Text Syntax** | **2–1 (4A)** | Inline on `C` line (`VesselIdText.cs`): `C 4 F [1#0,2#1]`, `C 4 L [1#0,2#0]`, empty `C 4 F []` / `C 4 L []`, `K=1` shorthand `C 4 F [1,2]`, plain `C 4 2,1` stays `Bag`. One source of truth for cell capacity, discipline, initial vector, and order; falls back verbatim to `VesselTypedText` when no `F`/`L` appears. |
| **Buried-Parcel Planner** | **3–0 (5A)** | Combined existing-pipe/spare staging (preferred: `recruit`/`ungate`/`cut` + optional restore) AND licensed `retarget`/`add` fallback (`retarget <pipe> <a>-<b>`). Switch edit goes at **`@(k+1)`** (since `@t` executes *before* tick `t`!), extraction door is closed during staging, staging width is bounded against same-kind over-popping, protected blockers are never dumped into `Bag`/`*`, bounded (`d <= 4`, `<= 3` staging cells, `<= 18` candidates/anchor) under `PlanRecordingMeter`. |

---

## 2. Must-Keep Correctness Invariants (Phase 2 Catches)

1. **Owner-Keyed Parcel Storage `(Mi, Ci)` across `Reresolve()`:** Live parcel queues are keyed by stable owner `(Mi, Ci)` — never `gid` — so live `cell` appends on `M0` never shift `M1`'s queues.
2. **Transactional `VesselIdEdits` Gate:** Refuse `fill` on ordered cells (even count-neutral), refuse `cost != 1` on any pipe touching an ordered owner (even at `K = 1`), refuse `cap < queue.Count`, re-validate `retarget`/`reverse`/`reorient`/`use`/`plug` on the prospective graph with rollback, and extend `CellDisciplines`/`InitialParcels` on `cell` append.
3. **`o<c>` vs. `q<c>` (`Exits`):** On ordered cells, `o<c>` (`pay == false`) checks structural open exits with destination room (no head-kind filtering); ONLY `q<c>` (`pay == true`) requires an admitted exposed head parcel!
4. **`HeadBlocked` Isolation:** Emit `HeadBlocked` (per non-admitting open pipe), `OrderHeld`, `BlockedByOrder`, and `IdentityErased` strictly in `VesselIdPressureDetail` — NEVER pollute Core `ShortAtSource`.
5. **Single Committed Move List & Non-Tautological Bridge Invariants (Step 5 every tick):**
   - `Accept` records `acceptOrder[dstGid]` as exact unit-by-unit `_irot` winning pipe keys.
   - `Move` removes `acc[p_win]` units from each ordered source head, appends arrivals in `acceptOrder[dstGid]` order (setting `Id = 0` when destination is `Bag` or `Coarsened`), updates `Vec`/`Scalar.N`, and asserts:
     - **(I-a) Histogram Sync:** `Parcels[g].Count == n1Tot[g]` and per-kind histogram `== n1Vec[g]`.
     - **(I-b) No Cloning:** Every positive `Id > 0` occurs in at most one cell across the world.
     - **(I-c) No Creation / No Teleportation:** Every `Id > 0` at tick `t` existed at `t-1` (either stayed in place or crossed via an accepted `VesselIdTransfer` with exact matching `Id`).
     - **(I-d) Exact Erasure/Exit Balance:** Every `Id > 0` present at `t-1` and absent at `t` has an accepted `VesselIdTransfer` with `IdErased == true` (to `Bag`, `CollapseToBulk`, or exterior `*`).
6. **`K = 1` Ordered Quantum Cap:** Enforce `MaxQuantumWorkPerTick` whenever ANY cell is ordered OR `KindCount >= 2` (exact limit does not falsely cap).
7. **Alpha-Renaming `VesselIdBodyKey`:** `CellDisciplines` (`B`/`F`/`L`) enter `CellColor` and `Structure`. Positive IDs rename in `O(N)` by first occurrence in canonical `(nc, slot)` order (keeping `0` fixed at `0`, with optional joint goal-handle transport). Kind symmetries are identity-only whenever ANY `Bag` cell has a multi-kind outgoing pipe; `U:{Guid}` tags both `Structure` and `State` on cap hit.
8. **Reverse Discipline Discovery (Works on BOTH `K = 1` and `K >= 2`):** Feed explicit positive parcels `[1#0, 2#0]` from a finite `Fifo` driver cell: `[1, 2]` = `OrderPreserving` (FIFO), `[2, 1]` = `OrderReversing` (LIFO), `[0, 0]` = `IdentityErasing` (Bag), plus localized `HeadBlockingAtom(inPort, outPort, passK, blockK)`.

---

## 3. Staged Implementation Plan & Exit Gates

### Stage 1 (`M3b-1`): Core `W-identity` Kernel, Stitch, Edits, Pressure, Collapse & Parity
- **Files under `Gojo.EncodingC/Vessel/Identity/`:**
  - `VesselIdModel.cs` (`VesselCellDiscipline`, `VesselParcel`, `VesselIdRefusalKind`, `VesselIdMachineState`, `VesselIdMachine`, `FromTyped`, `ToTypedBase`, `Validate`)
  - `VesselIdText.cs` (incubation-only inline superset reader/writer: `C 4 F [1#0,2#1]`, `C 4 L []`, `K=1` shorthand `C 4 F [1,2]`)
  - `VesselIdStitch.cs` (`Stitch`, `StitchWithRebase` returning `OldToNewParcelIds`, `DuplicateParcelId`, `UnsupportedIdentityCost`)
  - `VesselIdRuntime.cs` (`VesselIdWorld`: owner-keyed queues, Bag exact-ported + ordered single-mouth prefix Offer, `_irot` `acceptOrder`, single committed move list, 4 bridge conservation asserts, native `Judge`/`Exits(o vs q)`/`Gather`/`SampleSocket`)
  - `VesselIdEdits.cs` (transactional ordered edit gate: blocks `fill`, `cost != 1`, `cap < len`, prospective rollback on `reverse`/`reorient`/`retarget`/`use`/`plug`, syncs `CellDisciplines`/`Parcels` on `cell`)
  - `VesselIdPressure.cs` (`VesselIdTransfer`, `VesselIdPressureDetail`, `VesselIdTickSnapshot` with tick-local topology + queues, `VesselIdPressure.Record` delegating all-Bag scenes with `forceGeneral` flag for parity testing)
  - `VesselIdCollapse.cs` (Rule A static component analyzer: Bag-only components with no identity clauses collapse identically to `ToTypedBase()`)
- **Tests (`VesselM3bParityTests.cs` & `VesselM3bKernelTests.cs` — Suites I & J):**
  - **I1:** Forced-general differential parity across all **210** `primitives_library.md` blocks + **200** seeded random `K = 1..4` Bag-only worlds against `VesselTypedPressure` (bit-identical `N`, `Vec`, `F`, `T`, `B`, `D`, `L`, `K`, `GWord`, `Events`, `Transfers`, `Jumps`).
  - **I2:** Bridge invariants `(I-a)`–`(I-d)` across 100 randomized mixed `Bag`/`Fifo`/`Lifo` multi-machine worlds + live `cell` append on `M0` preserving `M1`'s `Fifo` order (Claude T1).
  - **I3:** Rule A collapse differential proof across 100 random Bag-only components; adding one `Fifo`/`Lifo` cell flips only its component.
  - **J1:** Same-kind `[1, 2]` FIFO (`[1, 2]`) vs. LIFO (`[2, 1]`), plus `Width = 2` `Fifo->Fifo` preservation vs. `Lifo->Lifo` stack inversion.
  - **J2:** Selective `HeadBlocked` witness (strictly in `VesselIdPressureDetail`, NOT Core `ShortAtSource`), sibling admitting pipe clears blocker, and `o<c>` vs `q<c>` distinction!
  - **J3:** Rejected-offer **no-overtaking** proof (two pipes `p0 -> full`, `p1 -> open` from `Fifo [1, 2]` + `Width = 2` into `room = 1` + 200-seed random prefix property test).
  - **J4:** Multi-pipe same-tick `_irot` arrival order (`p1:A, p0:B, p1:C`) + simultaneous drain & receive without same-tick passthrough.
  - **J5:** Rule B irreversible `Bag` & `CollapseToBulk` erasure (`Id -> 0`, `IdentityErased`), exterior `*` anonymous `Id = 0` physical head-blocking, `DuplicateParcelId` / `UnsupportedIdentityCost` / ordered `fill` / live `reverse` rollback refusals, and `CallerUntouched`.

### Stage 2 (`M3b-2`): Certifier, Harness, Planner, BodyKey, Discovery & Hygiene
- **Files under `Gojo.EncodingC/Vessel/Identity/`:**
  - `VesselIdCertify.cs` (`VesselIdClause`: `VesselIdTypedClause`, `VesselIdParcelAtClause`, `VesselIdParcelDeliveredClause`, `VesselIdOrderClause`; `VesselIdCertify.Path` with `IVesselReplayMeter`, Fiat guard, inert-actor guard, open-slot/refusal/cap guards, `CallerUntouched`)
  - `VesselIdHarness.cs` (`VesselIdSlice`, `VesselIdBreakKind.IdentitySwap` requiring witnessed different positive same-kind parcel delivery while protected `ParcelAt`/`ParcelDelivered` held in control, stripped driver probes in control, standing-protection withholding, `StitchWithRebase`)
  - `VesselIdPlanner.cs` (`VesselIdPlanner.Plan`: Anchor A distinct-kind `HeadBlocked` + Anchor B same-kind buried parcel depth `d <= 4` supporting both existing-pipe/spare staging and licensed `retarget`/`add` at `@(k+1)`, closing extraction door during staging, bounding staging width against over-popping, protecting blockers from erasing `Bag`/`*`, `PlanRecordingMeter`)
  - `VesselIdBodyKey.cs` (cell/kind symmetries + `O(N)` sequential positive-ID alpha-renaming keeping `0` fixed + optional joint goal-binding transport + `U:{Guid}` cap fallback)
  - `VesselIdDiscovery.cs` (reverse S/G induction over `OrderPreservingAtom`, `OrderReversingAtom`, `IdentityErasingAtom`, `HeadBlockingAtom` using explicit finite `Fifo` driver seeds `[1#0, 2#0]` working on both `K = 1` and `K >= 2`)
- **Tests (`VesselM3bWallBreakerTests.cs` & `VesselM3bDiscoveryHygieneTests.cs` — Suites K & L):**
  - **K1 (Coat-Check / Valet Exact Return):** Honest `Fifo`/`Lifo` locker returns exact `1#0` (`Supports`); swapped valet returning `2#0` of the same kind triggers `Breaks(IdentitySwap)` when protected (`Resists` when response); `Bag` cloakroom returns `0#0` (`Resists` / `IdentityErased`, NEVER `IdentitySwap`!).
  - **K2 (FIFO Milk-Rotation / Ticket-Line vs. LIFO Plate-Stack):** Identical capacities, counts, and kinds (`#0`); `VesselIdOrderClause` cleanly separates FIFO (`Supports`) from LIFO (`Resists`) and `Bag` (`Resists`).
  - **K3 (LIFO Dead-End Garage / Buried-Cargo Planner):** (a) Distinct-kind `HeadBlocked` solved in 1 step; (b) Same-kind buried target `A` under `B` (`d = 1`) and under `B, C` (`d = 2`) solved via `@0` staging + `@(d+1)` extraction (both existing-spare and `retarget` families, zero over-pop of `A`, zero contamination of target by `B`, blocker `B` preserved in ordered staging!); (c) No-staging-room negative returns honest `Found = false`; tight meter returns `MeterExhausted = true`.
  - **K4 (Borrow-and-Return Across Bijection Seam):** Positive ID preserved while local kind swaps `[1, 0]` across two-machine seam.
  - **L1 (`VesselIdBodyKey`):** Alpha-renaming invariance (`[10#0, 20#1]` == `[7#0, 3#1]`), `0` vs positive distinct, `Fifo != Lifo != Bag`, order-sensitive, joint goal-binding transport, `U:{Guid}` cap hit.
  - **L2 (`VesselIdDiscovery`):** Induces `OrderPreserving` / `OrderReversing` / `IdentityErasing` on `K = 1` AND `K = 2` held-out bodies with zero English tags and zero false-safe generalization.
  - **L3 (Hygiene & Regression):** All 18 Core SHA-256 hashes unchanged; `Typed/` untouched; zero floats/`Math.`, zero English domain strings, zero `.Lens`/`.Assumption`, zero refusal-string parsing, zero `Identity/` types deriving from `VesselGoalClause` or `VesselTypedClause`; all 941 baseline + new M3b tests green with `0` warnings in `Vessel/`.

---

## 4. Peer Code Audit & Final Verification
After Stages 1–2 pass locally, launch a **3-model parallel peer code audit** (`m3b_audit_{codex,claude,agy}.md`) over all new `Identity/` files, fix every confirmed bug with dedicated regression tests (`VesselM3bAuditRegressionTests.cs`), write `m3b_findings.md`, and run the full `Gojo.slnx` suite.
