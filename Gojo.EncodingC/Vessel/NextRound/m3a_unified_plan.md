# Milestone 3a Unified Blueprint (`M3a-0` Dual Stitching + `W-typed` Shared-Capacity Kernel)

**Baseline:** `3448ac57` (`899 / 899` tests passing; `36 / 36` blind corpus items / `72 / 72` probes; 18 Core files in `Gojo.Encoding/Core/Vessel/` SHA-256 locked).
**Scope:** Incubate `M3a-0` (Dual-Stitching Conformance on untouched `VESSEL-3`) + `M3a-1` (`W-typed` Shared-Capacity Multi-Kind Kernel + bit-identical `K = 1` differential parity) + `M3a-2` (Unselective Bulk Pipes + Rule A Exact Slurry Collapse + Thin M1/M2 Integration). All 18 files in `Gojo.Encoding/Core/Vessel/` stay **100% untouched** throughout M3a.

---

## 1. Locked Arena Decisions (Phase 2 Ballot Tally)

| Decision | Vote | Locked Specification |
|---|---|---|
| **Runtime & `n<c>#<k>`** | **3–0 (1B)** | Standalone typed settlement + native `Judge`/`Gather` inside `Gojo.EncodingC/Vessel/Typed/`. **Zero ghost cells, zero shadow `VesselWorld`.** Reuse only world-free public Core primitives (`VesselWords`, `VesselMachine.Ends`, `VesselDiff.Lane`, `VesselPipe`, `VesselMark`, `VesselGoal`, `VesselJoin`, `VesselRef`, `VesselEndpoint`). |
| **`_krot` Cursor Rule** | **3–0 (2A)** | Per-cell `_krot[g]` advances **per-offered-unit inside `Offer`** (`kPos = (chosenKind + 1) % K`), **ONLY** when the winning pipe's compiled effective source admissibility set has `popcount(SrcKinds) >= 2`. Single-kind pipes (`popcount == 1`) neither read nor advance `_krot[g]`. Ordered `offerSeq[pipe]` is consumed head-first by `Accept` under one shared destination room budget (`cap - Sum(n0[g])`) and exact Core `_irot`. |
| **Seam Kind-Map Execution** | **3–0 (3aA)** | Cells stay natively in **owner-local kind coordinates** (`0..K-1`, `1 <= K <= 4`). At `Resolve`, each runnable pipe direction precompiles `O(K)` `(SrcKinds, DstKindOf[])` tables. Union-Find runs **strictly for bijection cycle validation** (`Find(m, k1) != Find(m, k2)`). Many-to-one (`K > 1 -> K = 1`) is a **directed coarsening boundary**, never unioned. |
| **One-to-Many / `DoseDeclaration`** | **3–0 (3bB)** | Refuse **all** `K = 1 -> K > 1` material seams in M3a (`OneToManyRefused`). Pure inputs into `K >= 2` machines use `K >= 2` source machines or single-kind exterior `*` supplies. |
| **Exterior `*` Supply** | **3–0** | On `K >= 2`, any pipe whose resolved source (in any reachable direction, including reversible `Use` pipes) is exterior `*` MUST have `popcount(effectiveSrcKinds) == 1`. Multi-kind `*` supplies are refused as data (`AmbiguousExteriorSupply`). At `K = 1`, bare `P ext-dst` defaults to `#0`. Exterior `*` sinks accept any kind. |
| **Incubated Text Reader** | **2–1 (4aA)** | Thin `internal`/incubation-only `Typed/VesselTypedText.cs` (`M #2`, `C 6 3,3`, `P 0-1 1 #0`, `L n0#0 0`), stripping `#` tokens before delegating to Core's `TryParsePipe`/`TryParseLandmark`, guaranteed identical to `VesselParser.Parse` when no typed tokens appear. **Not** a promoted grammar. Full C# API constructors are first-class. |
| **`Cost > 1` when `K >= 2`** | **2–1 (4bB)** | Restrict all `K >= 2` pipes to `Cost == 1` in M3a (refusing `Cost > 1` on `K >= 2` as data `UnsupportedTypedCost`). Preserve full legacy `Cost > 1` debit semantics at `K = 1` for exact parity. |
| **`M3a-0` Dual Stitching** | **3–0 (5A)** | Test **both** (1) same-root Buyer ↔ Seller focus swap via `VesselCertify.Path` asserting exact raw `WorldRevision` equality + exact ordered crossings, AND (2) M2 harness role swap (`VesselDualCheck`) with peer- & edit-remapped `CanonicalRevision` (deterministic text tie-break), Farmer → Grocer → Customer 3-party chain, asymmetric controls, and `Orient` non-duality (`E5`). |
| **Typed M1/M2 Integration** | **3–0 (6B)** | Keep typed clauses (`VesselTypedCountClause`, `VesselTypedFlowTerm`), certifier (`VesselTypedCertify`), planner (`VesselTypedPlanner`), harness (`VesselTypedHarness`), and explicit `VesselTypedBreakKind.Contamination` inside `Typed/`. **Never** subclass `VesselGoalClause` into M1/M2 switches (enforced by hygiene test). Reuse `IVesselReplayMeter` and `VesselPlanBudget`. |

---

## 2. Must-Keep Correctness Invariants (Phase 2 Catches)

1. **`K >= 3` Cyclic Rotation Law (Claude catch):** Once a cell has `K >= 3` and any multi-kind pipe leaves it, `_krot` draw order is invariant only under **cyclic rotations** (with `_krot` transported), NOT arbitrary `K!` permutations. `VesselTypedBodyKey` canonicalizes over **rotations** when multi-kind pipes exist (and full `K!` only when all pipes are single-kind or `K <= 2`), with a `K = 3` non-rotation counterexample test.
2. **Bounded Quantum Work (Codex catch):** Cap per-pipe/per-tick quantum work (`VesselTypedLimits.MaxQuantumWorkPerTick`) alongside `IVesselReplayMeter` tick reservation so huge exterior `Width` cannot blow up `offerSeq`.
3. **Coarsening Outflow Ledger (Claude catch):** Per-kind conservation tracks each machine/bijection-class net delta = exterior in − exterior out − coarsened outflow (booking coarsening seams as ledger exits so legal slurry pours never trip conservation). Total finite-cell delta equals total exterior delta (minus `Cost > 1` debit delta at `K = 1`).
4. **All-Direction Validation at Stitch/Resolve (Codex catch):** Validate single-kind `*` supply, `Cost == 1` on `K >= 2`, and no reverse flow out of a collapsed `K = 1` proxy across **both** directions for reversible (`Use != null`) pipes (and the static direction for fixed pipes) at `Stitch`/`Resolve` time — never waiting for Tick 1.
5. **B05 Preservation & Non-Empty Masks (Claude/Codex catch):** Never synthesize an empty mask `0`; B05 repair tests must include the `#0` delivery preservation clause so cutting the intake cannot vacuously pass.
6. **Exact `VESSEL-3` Parity Details:**
   - Unfiltered active non-skipped `inc[g]` list (including gated-closed and `Step == 0` pipes, de-duplicated when `ga == gb`).
   - `_orot[g]` does not advance when `outs.Count == 0`; `_irot[g]` normalizes modulo `inc[g].Count` whenever `ins.Count > 0` (even when `room == 0`).
   - `Init()` runs double `Judge` (`Judge -> Gather -> reset G/R/S -> Judge`).
   - Timed `@0` edits precede `Init()`; `@t` edits precede `Tick()` in submitted order; `Reresolve()` preserves surviving `(Mi, Ci)` rotors; timed `socket` edit samples only that socket (`SampleSocket`) without re-gathering unrelated relays.
   - `K = 1` differential parity runs the typed executor **independently** (never dispatching to Core!).

---

## 3. Staged Implementation Plan & Exit Gates

### Stage 1: `M3a-0` — Dual-Stitching Conformance (Untouched `VESSEL-3`)
- **Files:**
  - `Gojo.EncodingC/Vessel/Nouns/VesselDualCheck.cs`
  - `Gojo.EncodingC/Vessel/VesselM3aDualStitchTests.cs`
- **Tests (Suite E — E1–E6):**
  - **E1:** Same-root Buyer ↔ Seller focus swap via `VesselCertify.Path` asserts identical raw `WorldRevision`, identical two accepted crossings at `t1` (and zero at `t0`, `t2`), and matched protected-vs-response leg bounds.
  - **E2:** M2 harness Buyer ↔ Seller role swap via `VesselDualCheck` asserts `Dual == true`, `DrivenTransfersEqual == true`, `CanonicalRevisionEqual == true` (with peer/socket/edit remapping & text tie-break), and every protected clause on Body re-indexed to an equal response clause on DualBody with matching `Met` status.
  - **E3:** Farmer → Grocer → Customer 3-party nested chain (`t1` Farmer→Grocer, `t2` Grocer→Customer; zero second-taker conflicts; `Reopen()` witness fidelity; adjacent swap invariance).
  - **E4:** Asymmetric controls fail honestly: (a) goods receipt capacity `0` → payment settles, goods leg gets `B = 1`, neither view certifies the 2-leg contract; (b) gift with no return leg & receipt-copy asymmetry → `Dual == false` with exact `UnmatchedProtected` / `UnmatchedResponse` indices.
  - **E5:** `Orient` flip alone mirrors socket words and does **not** swap material direction or constitute a perspective flip.
  - **E6:** Caller machines untouched after every check.

### Stage 2: `M3a-1` — Shared-Room Typed Kernel + `K = 1` Parity Gate
- **Files (all under `Gojo.EncodingC/Vessel/Typed/` except tests):**
  - `Typed/VesselTypedModel.cs` (`VesselTypedLimits`, `VesselTypedMachine`, `VesselTypedPipe`, `VesselTypedMark`, `VesselTypedState`, `VesselTypedBinding`, `VesselTypedRefusal`, `VesselTypedMachine.FromVessel3`)
  - `Typed/VesselTypedText.cs` (internal/incubation-only superset reader + deterministic formatter)
  - `Typed/VesselTypedStitch.cs` (Core-aligned atomic stitch + bijection union-find cycle check + directed `CollapseToBulk` validation + all-direction `OneToManyRefused` / `AmbiguousExteriorSupply` / `UnsupportedTypedCost` checks)
  - `Typed/VesselTypedRuntime.cs` (`VesselTypedWorld`: `Resolve`, `Reresolve`, `Init`, `Tick`, `SampleSocket`, native `Judge`/`Side`/`Narrow`/`Gap`/`Exits`/`PathSide`/`Gather`, precompiled `O(K)` `(SrcKinds, DstKindOf[])` tables, per-cell `_krot[g]` advancing only on compiled multi-kind offers, single shared destination room budget + exact `_irot`, per-kind + total conservation)
  - `Typed/VesselTypedEdits.cs` (`VesselTypedEdits`: all Core verbs + `fill c v0,v1`, `cell cap v0,v1`, `add/spare ... #mask`, `mask p #mask`, `landmark n<c>#<k> m`, timed schedule runner)
  - `Typed/VesselTypedPressure.cs` (`VesselTypedPressure`: produces exact Core `VesselPressureTrace` + `VesselTypedAcceptedTransfer` + `VesselTypedPressureDetail` (`KindAbsentAtSource`, `RoomTakenByOtherKind`, `UntranslatableKind`))
  - `Typed/VesselTypedDiff.cs` (`VesselTypedProjection` + `VesselTypedDiff` reusing `VesselDiff.Lane`, three-way honesty `Changed | Unchanged | Unobserved`)
  - `Gojo.EncodingC/Vessel/VesselM3aParityTests.cs` & `Gojo.EncodingC/Vessel/VesselM3aKernelTests.cs`
- **Tests (Suite F — F1–F13):**
  - **F1:** Bit-identical `K = 1` independent differential parity against Core across **all 36/36 sealed blind corpus items (72/72 probes)** and timed-edit / socket / cell-append / spare / `Use` / `Cost > 1` fixtures (every tick: `N`, `F`, `T`, `B`, `D`, `L`, `K`, `G`, `R`, `S`, `GWord`, `A`, `Jumps`, `VesselPressureTrace` events & transfers, `Refused`/`Unbound` counts).
  - **F2:** Bit-identical `K = 1` differential parity on **300 seeded random VESSEL-3 worlds** (1–3 machines, proxies, sockets, spares, `Use`, `Cost`, timed edits).
  - **F3:** Shared-room contention (`room = 1`, `#0` vs `#1` competing offers, exact `_irot` alternation, no same-tick room reuse).
  - **F4:** Per-kind conservation & capacity invariants (`n >= 0`, `Sum <= cap`, per-kind + coarsening-exit ledger).
  - **F5–F6:** Typed pressure witnesses (`KindAbsentAtSource` on `#1` pipe from `#0`-only cell; `RoomTakenByOtherKind` when rival kind wins shared room).
  - **F7:** Seam laws: bijection swap round-trip (Buyer ↔ Seller shared counter `{0<->1}`), 3-party typed chain, `CollapseToBulk` many-to-one, `OneToManyRefused` (including reversible `Use` pipe!), `KindCycleConflict` (3-machine twisted cycle), `AmbiguousExteriorSupply` (including reversible `Use` pipe!), `UnsupportedTypedCost`.
  - **F8:** Per-kind landmark `n0#0` / `n0#1` gating with exact 1-tick socket latency and hysteresis.
  - **F9:** Kind-relabeling invariance (bijective relabel on single-kind / `K <= 2`; cyclic rotation with transported `_krot` on `K >= 3` multi-kind; plus explicit `K = 3` non-rotation counterexample proving draw-order sensitivity).
  - **F10:** Caller immutability & zero exceptions on malformed inputs (refusals as data).
  - **F11:** `VesselTypedText` untyped parity with `VesselParser.Parse` + typed round-trip.
  - **F12:** `VesselTypedDiff` detects equal-total opposite-mix `(2,0)` vs `(0,2)` (`Total = Unchanged`, `Kind lanes = Changed`) and keeps omitted kinds `Unobserved`.

### Stage 3: `M3a-2` — Bulk Pipes, Rule A Slurry Collapse, and Thin M1/M2 Integration
- **Files:**
  - `Typed/VesselTypedCollapse.cs` (Rule A static component analyzer + exact collapse checker)
  - `Typed/VesselTypedCertify.cs` (`VesselTypedCountClause`, `VesselTypedFlowTerm`, `VesselTypedWordClause`, `VesselTypedCertify.Path` with `IVesselReplayMeter` pre-reservation + bounded quantum work + `CallerUntouched`)
  - `Typed/VesselTypedPlanner.cs` (thin O(K)-per-anchor bounded planner/repair for `A10` shared-room drain-to-unblock and `B05` mask/reject routing, sharing `VesselPlanBudget` & `IVesselReplayMeter`)
  - `Typed/VesselTypedBodyKey.cs` (WL refinement + capped permutation/rotation canonicalization with `Unique` fallback)
  - `Typed/VesselTypedHarness.cs` (`VesselTypedSlice`, paired driven vs. control evaluation, explicit `VesselTypedBreakKind.Contamination` + `ProtectedDeviation` + `ExcessFlow`)
  - `Typed/VesselTypedRoleInduction.cs` (S/G version-space induction over `ReachKindAtom`, `LeakKindAtom`, `SharedRoomClogAtom`)
  - `Gojo.EncodingC/Vessel/VesselM3aBulkTests.cs`, `VesselM3aIntegrationTests.cs`, `VesselM3aHygieneTests.cs`
- **Tests (Suites G & H):**
  - **G1–G2:** `_krot` round-robin (`#0,#1,#0,#1`), shared cell `_krot` across two bulk pipes, AND selective `#0` pipe leaving `_krot` untouched (no sibling bulk-pipe starvation!), plus partial-acceptance ordered-prefix commit.
  - **G3–G4:** **Rule A Exact Slurry Collapse:** 200 seeded random non-selective `K = 2..4` components match Core `K = 1` on `Base` tick-for-tick; adding one selective mask flips only that component to selective; non-collapse counterexample.
  - **G5–G6:** Reversible `K = 2` bucket-to-filter vs. irreversible `K = 2 -> K = 1` slurry collapse (`OneToManyRefused` downstream); refused `*` multi-kind supply and `Cost > 1` on `K >= 2`.
  - **H1 (`A10`):** Mixed cargo hold full of `#1` blocks `#0` intake → `VesselTypedPlanner` synthesizes *"drain `#1` to free shared room, then load `#0`"* within budget.
  - **H2 (`B05`):** Mixed conveyor intake → `VesselTypedPlanner` masks accept `#0` / reject `#1` while preserving `#0` delivery (never vacuously cutting intake).
  - **H3 (Coffee filter vs. colander):** Coffee filter (`#0` passes, `#1` retained & clogs shared room) **Supports**; colander **Resists** when no-`#1` is in response, and **Breaks (`Contamination`)** when no-`#1` is protected.
  - **H4 (Gravy separator vs. top-pour jug):** Shared jug `C 6 3,3` with structural oil-line landmark `L n0#0 0` (`#0` bottom pipe, `#1` gated `?L0:0`) vs. top-pouring jug (`L n0#1 0`, `#1` then `#0`) — **Supports vs. Resists** with **zero global rank** and distinct `VesselTypedBodyKey` despite equal scalar totals.
  - **H5 (`VesselTypedBodyKey`):** Kind-relabelled twins share a key; flipped-mask near-miss differs; `K = 3` non-rotation differs when multi-kind pipes exist; cap hit degrades honestly to `Unique`.
  - **H6 (Reverse S/G selectivity induction):** Learns `{ReachKind(out, #0), ¬ReachKind(out, #1)}` + `SharedRoomClog` from mixed harness trials with zero English tags and zero false-safe on held-out bodies.
  - **H7–H8 (Hygiene & Regression):** 18 Core files SHA-256 locked; zero floats/`System.Math`; zero English kind strings; zero `.Lens`/`.Assumption` reads; zero refusal-string parsing; **zero `Typed/` types deriving from `VesselGoalClause`**; meter exhaustion returns `Untested` honestly; full `899` baseline + all M3a tests green with `0` warnings in `Vessel/`.

---

## 4. Peer Code Audit & Verification Gate
After implementing Stages 1–3 and confirming all tests pass locally, launch a **3-model parallel peer code audit** (`m3a_audit_{codex,claude,agy}.md`) inspecting all new files under `Gojo.EncodingC/Vessel/`, fix every confirmed bug with targeted regression tests, write `Gojo.EncodingC/Vessel/NextRound/m3a_findings.md`, and run a full `dotnet test /home/robin/Work/Gojo/Gojo.slnx --no-restore -v minimal`.
