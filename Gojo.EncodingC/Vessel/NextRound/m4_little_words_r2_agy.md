# Milestone 4 Strategy — Round 2: Cross-Pollination & Convergence (Agy)

Reading Codex's and Claude's Round 1 docs clarified every real fault line. Below I concede where their designs beat mine, critique remaining gaps, and propose a clean engineering convergence across all five forks.

---

## Fork 1 — Mobile Containment: Hybrid Carrier-Token + Co-Location Guard

All three Round 1 designs have a real strength and a concrete flaw:

- **Agy's raw `HostParcelId` (conceding to Codex):** Codex caught a genuine soundness bug—if a carrier's handle is an ordinary `VesselParcel`, entering a `Bag`, exterior `*`, or `CollapseToBulk` seam erases its ID via Rule B while leaving the carrier's interior machine orphaned. Carriers **must** be distinct from fungible parcels.
- **Claude's N-way Dock Menu (`C ?D m1.l1 | m2.l2 | ... @L3`):** Clever O(1) move semantics, but two structural snags appear at depth ≥ 2 and multi-container rooms: (1) occupancy-1 berths force pre-declaring `N` separate berth lanes per room and enumerating every reachable room *and* outer container in every nested object's static menu (`O(containers × rooms)` blowup); (2) a 4-state ODV selector `@L3` only has 4 qualitative states (`-`, `0-`, `0+`, `+`), so it cannot address an arbitrary place graph, and transitive *"is the coat at the airport?"* still requires walking a parent chain.
- **Codex's Carrier + `located-in` Parent Edge:** Cleanest ontology (carriers distinct from parcels, arbitrary multi-container rooms, explicit "no automatic transitive taking" into closed interiors), **but** left unspecified what physical mechanism changes the parent edge inside `Tick()` without inventing a parallel physics engine alongside pipes.

**Converged Hybrid (Best of All Three):**
1. **Non-erasable `VesselCarrier` token traveling on ordinary pipes:** A carrier is an ordinary `VesselMachine` with an owned interior (`Cap`, `F`/`L`/`B`, ports) bound to an immutable, non-erasable `CarrierToken` (distinct from `VesselParcel`; refused cleanly as `CarrierErasureRefused` if routed into `Bag`, `*`, or `CollapseToBulk`). Place cells (garage, airport, car interior, suitcase interior) are ordinary finite ordered cells (`F`/`L`), so a room with `Cap = 4` holds up to 4 carriers with zero berth proliferation.
2. **Pipe-driven motion, zero second physics engine:** Moving `car` from `garage -> airport` is an ordinary directed pipe `P garage-airport 1` carrying `car`'s token. Capacity, gates, contention (`SkippedContested`), fairness (`_orot`/`_irot`), `RelabelCheck`, and `ReorientCheck` come for free. Descendants (`suitcase`, `pocket`, `coat #7`) stay untouched inside their immediate owners (**zero** `VesselUnitTransfer`s for descendants; O(1) move).
3. **Parent chain + 1-bit co-location guard:** `ParentOf(carrier)` is the `(machine, cell)` currently holding its token, updated atomically after pre-commit `ContainmentCycle` and `MaxNestDepth = 4` checks. An authored access seam (proxy or socket) between a carrier and a peer carries an optional co-location guard resolved at step 0—enforcing Codex's *"no automatic transitive taking into closed interiors"* while preserving one-taker checks per tick.

---

## Fork 2 — Fracture & Occlusion: Library Latch + Kernel `K ?<vis-gate>`

- **Fracture → Pure V4 Library Latch (stealing Claude's design, dropping `P!`):** Claude's exitless `Cap 1` latch cell fed from `*` on threshold crossing, gating the bond pipe on `?L_latch:0`, has **no fatal flaw**. Its 1-tick latch latency matches `P~`, it is genuinely irreversible, preserves `RelabelCheck`/`ReorientCheck`/`WorldRevision`, and exposes clean `GateClosed` + transfer telemetry. Drop `P!` from Core.
- **Occlusion → Tiny Kernel Addition `K <peer>.<lane> ?<vis-gate>`:** Tested directly against `VesselRuntime.cs:807-835` (`Gather()`), pure V4 **cannot** dynamically turn a bound socket's definite word (`+`) into **`VesselWords.AllMask` (unread)** when an occluder intervenes. Zeroing a relay cell emits a definite absence word (`Before`/`At`), violating Axiom 9 & §9.3 (*zero ≠ unseen*); `VesselJoin` can only narrow, never widen back to `AllMask`.
- **Why `K ?<vis-gate>` beats Claude's socket dock:** It is ~5 lines in `Gather()` reusing existing `VesselGate` parsing, relabeling, and reorientation; when any `?vis-gate` fails (broken latch, barrier occupied, or not co-located), `st.K[j] = VesselWords.AllMask`. It natively handles Codex's per-observer occlusion test (two observers in one region, only the occluded one reads `AllMask`).

---

## Fork 3 — Core Freeze Discipline: Single Isolated `VesselRuntimeV5.cs` Behind `IsPlainV4`, Lock Only After Audit

Codex's M3a/M3b discipline protected Core well, **but** both `K ?<vis-gate>` and `CarrierToken` live inside `Gather()` / `TickGeneral()`. Incubating them outside Core would force duplicating `VesselWorld`, `VesselPressureRead`, and `VesselCertify`—rebuilding the exact 26-file shadow engine we just deleted at `98342eb5`.

**Resolution:** Keep all existing `V 3`/`V 4` code paths byte-identical behind `IsPlainV3` / `IsPlainV4` guards (all 373 Core V3/V4 tests remain an untouched regression wall). Land ONLY the two minimal hooks (`K ?<vis-gate>` + carrier-token/co-location in a single new `VesselRuntimeV5.cs`) directly in Core, keep **all** substrate library cards, reading operators, and retrieval memory strictly outside Core in `Gojo.EncodingC/Vessel/`, and **defer the new Core SHA-256 lock** until M4 wall-breakers and a 3-model adversarial audit pass.

---

## Fork 4 — Retrieval Query Reality Check

Codex's critique of Round 1 was dead-on: driven-vs-control behavioral atoms are **not** available at query time without extra simulations.

1. **Exact O(scene) Zero-Simulation Query Anchors:**
   - *Static-only (0 ticks):* `PortProfile` (material/signal counts & dirs, `KindCount`, `HasOrdered`, `HasCarrier`, `HasGatedSocket`), `VesselShapeBucket`, `VesselPartialSignature` (established + owed `?`), `VesselBodyKey.Structure` (exact dedup/cache only—never analogy!), and **graph-only** `VesselRoleAtom`s (`Reach`, `Leak`, `CoRef`, `Spare`, `ReachKind`, `LeakKind`).
   - *Single-trace observed (1 baseline `VesselPressureRead.Record`):* `VesselPressureKind`/`Typed`/`Id` bitmasks (`BlockedByRoom`, `HeadBlocked`, `CarrierMoved`, `ContainmentCycle`), directed `VesselDiff` flips (`BecameUnread`, `BecameDefinite`, `Increased`, `Decreased`), and stutter-collapsed event motifs.
   - *Unknown-safe filtering + separate budgets (stealing Codex):* Unobserved dynamic atoms never exclude a card and never certify it; enforce separate caps for `MaxPostingVisits`, `MaxBindings`, and `MaxReplays`, abstaining honestly as `Unresolved (WeakAnchor)` when no selective anchor exists.
2. **Skip-Bigrams (`A ≺ B`) Beat Both Strict Tries and Adjacent 2-Grams:** A rigid prefix trie breaks when an unrelated event interleaves between `LatchFires` and `SocketUnread` (or when observation starts mid-episode); adjacent-only 2-grams break on interleaving too. Indexing **order-preserving skip-bigrams** (`(A ≺ B)` within window Δt over stutter-collapsed events) survives arbitrary interleaved noise while still rejecting Claude's W3 reversed-order decoy (`SocketUnread ≺ LatchFires`)!
3. **Port Alignment Without Factorial Blowup:** Partition query and card ports by typed port signature `(PortKind, PortDir, KindCompat, HasOrdered)` plus incident anchor bitmask (which port observed the diff/pressure). Each bucket typically has size 1–2 (`∏ k_i! ≤ 8`), strictly capped by `MaxBindingsPerCard` (flagging `BindingsTruncated` if exceeded).

---

## Fork 5 — Role of "Little Words": Lens-Free Compositional Reading Algebra

Adopt Codex's rule (**"sort readings, not English words"**) AND Claude's **M4c compositional verification testbed**, minus English strings:
- Build a small data-driven **Reading Combinator Algebra** (`VesselReadings` in `Gojo.EncodingC/Vessel/`) where typed structural combinators (`Inside`, `CarriedBy`, `Still`, `Until`, `Again`, `Occluded`, `Absent`, `NotYet`) compile cleanly to `VesselPhysicalGoal` clauses + required substrate anchors.
- English glosses exist **only** in test comments/lenses, never as runtime keys.
- Verify 30–40 compositional expressions against a brute-force reference evaluator (Claude's W4) to prove zero collapse between *zero (`0`), occluded (`AllMask`), unbound (`?`),* and *budget-exhausted (`Unknown`)*, while reusing the same combinators as structured queries into the retrieval pipeline.

---

## Final Vote

| Fork | Decision |
|---|---|
| **Fork 1 (Mobile Containment)** | **Hybrid: Non-erasable `VesselCarrier` tokens on ordinary pipes + `ParentOf` cycle/depth guard + 1-bit co-location seam guard** |
| **Fork 2 (Fracture & Occlusion)** | **Fracture = pure V4 library latch (no `P!`); Occlusion = kernel `K <peer>.<lane> ?<vis-gate>` emitting `AllMask`** |
| **Fork 3 (Core Freeze)** | **Direct single-file `VesselRuntimeV5.cs` behind `IsPlainV4` (zero shadow engine), defer SHA-256 lock until post-M4 audit** |
| **Fork 4 (Retrieval Anchors)** | **Static graph atoms + 1-trace pressure/diff skip-bigrams (`A ≺ B`) + unknown-safe abstention + typed-bucket port alignment + `VesselCertify.Path` sole judge** |
| **Fork 5 (Little Words)** | **Lens-free compositional Reading Algebra (`VesselReadings`) verified against reference evaluator—readings, never English spellings** |
