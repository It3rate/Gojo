# Milestone 3b (`W-identity`) Findings & Completion Report

**Baseline:** `0b168dcb` (`941 / 941` tests passing; `18` Core files + `13` M3a `Typed/` files frozen).
**Final Verification:** **`973 / 973` tests passing** (`369` Core + `604` EncodingC = `+32` new M3b tests across 5 suites), `0` failures, `0` skipped, `0` compiler warnings in `Vessel/`.

---

## 1. What Was Built (`Gojo.EncodingC/Vessel/Identity/`, 13 Files)

Incubated cleanly under `Gojo.EncodingC/Vessel/Identity/` (`namespace Gojo.EncodingC.Vessel.Identity`) with **zero edits** to the 18 SHA-256-locked Core files and **zero edits** to the 13 SHA-256-locked M3a `Typed/` files:

| Component | File | Summary |
|---|---|---|
| **Data Model & Validation** | `VesselIdModel.cs` | `VesselCellDiscipline` (`Bag`, `Fifo`, `Lifo`), `VesselParcel(Id, Kind)`, structured `VesselIdRefusal`, `VesselIdMachine` wrapping `VesselTypedMachine` with lossless `FromTyped`/`ToTypedBase`, non-throwing shape/histogram/uniqueness/`Cost == 1` validation. |
| **Incubated Text Format** | `VesselIdText.cs` | Inline `C 4 F [1#0,2#1]`, `C 4 L [1#0,2#0]`, empty `C 4 F []`, `K = 1` shorthand `C 4 F [1,2]`, negotiated proxy kind-map suffix `C 1.0 [1,0]`, and Core-compatible `P`/`P~` active serialization. |
| **Stitch & Alpha-Rebase** | `VesselIdStitch.cs` | Atomic composition delegating seam/cycle/direction checks to `VesselTypedStitch`, enforcing unique positive IDs (`DuplicateParcelId`) and ordered `Cost == 1`, plus `StitchWithRebase` returning exact per-part `oldId -> newId` maps. |
| **Static Collapse (Rule A)** | `VesselIdCollapse.cs` | Component-level Rule A analyzer proving Bag-only components with no identity clauses collapse identically to `ToTypedBase()`. |
| **Standalone World Executor** | `VesselIdRuntime.cs` | Owner-keyed live parcel queues across `Reresolve()`, exact Bag-ported M3a phases, Vote 2A single-winning-mouth maximal contiguous admissible head prefix `Offer` (zero overtaking for all `Width >= 1`), unit-by-unit `_irot` `acceptOrder`, per-source `ExitOrdinal`, Rule B irreversible erasure (`Id -> 0` into `Bag`/`*`/`CollapseToBulk`), `o<c>` vs. `q<c>` distinction, and 4 non-tautological bridge conservation assertions `(I-a)`–`(I-d)` every tick. |
| **Transactional Edit Gate** | `VesselIdEdits.cs` | Blocks ordered `fill`, ordered `cost != 1`, `cap < queue.Count`, contested `plug`/`add`/`spare`/`retarget`/`cell`, and rolls back invalid prospective edits across full world scope (including `@0`). |
| **Pressure & Trace Recorder** | `VesselIdPressure.cs` | Emits `HeadBlocked`, `OrderHeld`, `BlockedByOrder`, and `IdentityErased` strictly in `VesselIdPressureDetail` without polluting Core `ShortAtSource`; delegates all-Bag scenes (expanding anonymous `UnitTransfers`) with `forceGeneral: true` parity mode. |
| **Clauses & Metered Certifier** | `VesselIdClauses.cs`, `VesselIdCertify.cs` | Distinct `VesselIdClause` hierarchy (`VesselIdTypedClause`, `VesselIdParcelAtClause`, `VesselIdParcelDeliveredClause`, `VesselIdOrderClause`) with `SeedPart` origin handles, `cell *` Fiat guard, probe-cut protection, avoidance erasure honesty, role/proxy validation, and deep `CallerUntouched` verification. |
| **Paired Harness & Swap Detection** | `VesselIdHarness.cs` | Driven vs. driver-inert control harness with strict unambiguous `SeedPart` rebasing and coordinate-exact, crossing-witnessed `VesselIdBreakKind.IdentitySwap` classification. |
| **Buried-Parcel Planner** | `VesselIdPlanner.cs` | Bounded anchor-driven planner solving distinct-kind `HeadBlocked` and same-kind buried targets (`d <= 4`, both existing-spare and licensed `retarget`/`add` at `@(t0+d+1)`), closing all active extraction doors, supporting cross-machine proxy targets, protecting tracked blockers from erasing `Bag`/`*`, under `PlanRecordingMeter`. |
| **Canonical Body Key** | `VesselIdBodyKey.cs` | Relabel- and alpha-renaming-invariant `Structure`/`State` keys with `O(N)` canonical `(nc, slot)` positive-ID renaming (`0` fixed at `0`), implicit proxy-map soundness, joint goal-handle transport with distinct unseen ranks, and `U:{Guid}` cap fallback. |
| **Reverse Discipline Discovery** | `VesselIdDiscovery.cs` | English-free behavioral S/G induction over `OrderPreservingAtom`, `OrderReversingAtom`, `IdentityErasingAtom`, and `HeadBlockingAtom` (`K = 1..4`) with feed-cut background controls and pass-kind-first branch-correlation controls. |

---

## 2. Three-Model Peer Code Audit Summary (`codex`, `claude`, `agy`)

All three reviewers audited all 13 `Identity/` files and all 4 initial test suites independently (`m3b_audit_{codex,claude,agy}.md`). All three confirmed the core single-mouth prefix kernel, `_orot`/`_irot` ordering, owner-keyed queues, `o`/`q` distinction, Rule B erasure, and bridge conservation invariants were sound, and caught **12 concrete edge-case bugs** that were fixed and locked in `VesselM3bAuditRegressionTests.cs`:

1. **Harness parcel-ID rebasing collisions (Codex C1, Claude C1/H1, Agy C2):** Replaced flat driver map and observation-machine fallback with strict unambiguous `SeedPart` rebasing (`-1` → `AbsentRole` on missing or colliding IDs).
2. **`IsWitnessedIdentitySwap` coordinates, proxies & resident isolation (Claude H5, Agy C2, Codex M2):** Resolved proxies, read observation-local expected kind directly from the matched control witness (exact across `[1, 0]` bijection swaps), enforced `CounterpartOwners`/`PipeOwners`, and required a witnessed arrival crossing.
3. **`ParcelDelivered(Expected: false)` erasure false-safe (Claude H2):** Avoidance clauses now count any physical crossing of `SrcParcelId` regardless of `RequireRetained`, so dumping a protected parcel into an erasing `Bag`/`*` never certifies `Met`.
4. **Missing roles, `cell *` Fiat bypass & probe-cut defeat (Codex H1/H3, Agy C3):** Added cell/kind/counterpart/pipe-owner bounds checks, `OpenSlotSkipCount` guards on `ParcelAt(Present: false)` and `Order`, banned `cell *` as Fiat, validated `InertMachines`, and blocked path `recruit` from defeating probe `cut`.
5. **Exit-order clock ambiguity (Codex H2, Agy C3, Claude L4):** Added source-side `ExitOrdinal` to `VesselIdTransfer` and refused ambiguous same-tick multi-cell `Cell == null` exact orders as `Unobserved`.
6. **`@0` cross-machine edits, contested `retarget`, legal `CollapseToBulk` `plug`, and foreign `watch` recompile (Agy C1/H1, Claude H3/M2/M3, Codex H6):** Passed full `scope: copy` into `VesselIdEdits.TryApply` at `@0`, added taker contention checks on `retarget` and `cell`, allowed mixed-K `CollapseToBulk` `plug`, and recompiled foreign pipes after `watch`/`plug`/`cell`.
7. **Direct `DuplicateParcelId` crash & `OrderHeld` leaking into `ShortAtSource` (Agy C4/M1/M3, Codex M5, Claude M4):** Quarantined all machines without throwing on direct `DuplicateParcelId`, guarded `BlockedByOrder` when `seq.Count == 0`, scoped quantum cap per cell/component, and suppressed Core `ShortAtSource` for `OrderHeld` pipes.
8. **All-Bag delegation missing `UnitTransfers` (Agy H2):** Expanded delegated `TypedTransfers` into unit-level anonymous `(0 -> 0)` `VesselIdTransfer` records matching `forceGeneral: true`.
9. **Malformed shapes, empty comma items, and `Write` round-trip fidelity (Codex H7/H8/L, Agy H6/M2):** Hardened `Validate`/`Write` against malformed shapes, rejected `[1,,2]`/`[1,]`, serialized `p.Active` (`P`/`P~`), and round-tripped negotiated `ProxyKindMaps` (`C 1.0 [1,0]`).
10. **Planner default budget, secondary active pipes, cross-machine targets & `OrderClause` blocker protection (Claude H4/M6/M7/L3, Agy H5, Codex M3):** Raised default `MaxSteps` to `6` (plus `DroppedByMaxSteps` reporting), closed all active extraction pipes, resolved cross-machine proxy targets, included `OrderClause` IDs in `CollectProtectedParcelIds`, offset probe `@0` pipe counts, and located post-`t=0` burials.
11. **`VesselIdBodyKey` implicit proxy map & distinct unseen goal ranks (Agy H3, Codex M1, Claude L5):** Always serialized remapped bound proxy maps (defaulting absent maps to identity) and assigned distinct sequential negative ranks (`-1, -2, ...`) to unseen positive handles.
12. **`VesselIdDiscovery` background anonymous stock, disconnected branches, kind-1 paths & meter exhaustion (Codex H4/H5/M4, Agy H4, Claude M5):** Added feed-cut background control + witnessed entry/erasure checks, pass-kind-first branch-correlation control, first-reachable-kind probing (`K = 1..4`), and explicit `MeterExhausted` forcing `Consistent = false`.

---

## 3. Remaining Scope Walls (By Design, Deferred Past M3b)
- **Physical geometry / continuous motion (`W-mobile`):** Spatial layout, attachment, and locomotion remain out of scope.
- **Agent beliefs / epistemic state (`W-belief`):** Information hiding and asymmetric agent models remain out of scope.
- **Core grammar promotion (`V 4`):** Both `Typed/` (M3a) and `Identity/` (M3b) remain incubated in `Gojo.EncodingC`; Core remains frozen at `V 3`.
- **Unbounded rearrangement planning:** `VesselIdPlanner` is intentionally bounded (`d <= 4`, `<= 3` staging cells, `<= 18` candidates/anchor) — general multi-step Sokoban/Towers-of-Hanoi synthesis is outside M3b scope.
