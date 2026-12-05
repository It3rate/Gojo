# Milestone 4 Strategy Synthesis (Rounds 1 & 2)

**Baseline:** Commit `98342eb5` (Core `VESSEL-4` locked, 984/984 tests passing).  
**Participants:** Codex (`m4_little_words_r1_codex.md`, `r2_codex.md`), Claude (`r1_claude.md`, `r2_claude.md`), Agy (`r1_agy.md`, `r2_agy.md`).

---

## Executive Summary

Across two independent rounds, all three models converged **3-0** on a coupled **Milestone 4** architecture that bridges:
1. **A minimal innate physical substrate** (only **two** tiny kernel additions: non-erasable mobile carrier occurrences + fixed-target gated socket availability—NO `P!` fracture primitive, NO dock-selector physics, NO geometry),
2. **A lens-free compositional Reading Algebra** ("little words" sorted by physical readings, not English spellings, verified against a reference oracle), and
3. **An LLM-free Reconstructive Memory & Structural Retrieval Engine** (executable mechanism cards indexed by static + single-trace observable anchors and **ordered bounded-gap skip-bigrams**, always certified at the end by **`VesselCertify.Path`**).

---

## Convergence Across the 5 Architectural Forks

### Fork 1 — Mobile Containment (`W-mobile`): **3-0 Hybrid**
- **Dropped:** Claude dropped his N-way word-selected dock (conceding parallel motion physics and room-berth blowup); Agy conceded that raw `HostParcelId` cannot be a fungible `VesselParcel` (because `Bag` / `*` / `CollapseToBulk` erasure would orphan a carrier's interior).
- **Converged Design:**
  - A mobile carrier is an ordinary `VesselMachine` with its own owned interior, moved by **ordinary pipe/passage arbitration** via a **distinct, non-erasable carrier occurrence** (refused as `CarrierErasure` into `Bag`/`*`/`CollapseToBulk` and `ContainmentCycle` on cycles, capped at depth 4).
  - Moving `car` from `garage -> airport` moves only the car's occurrence in **O(1)** with **zero** `VesselUnitTransfer`s for descendants (`suitcase`, `pocket`, `coat #7`); a room holding `N` containers is just a finite ordered cell with `Cap = N`.
  - Pre-declared access seams carry a **local residence / co-location gate** (`?h<id>@c<k>`), preserving single-owner taking, no automatic transitive opening into closed interiors, and `RelabelCheck`.

### Fork 2 — Fracture & Occlusion: **3-0**
- **Fracture = Pure V4 Library Latch (3-0, `P!` dropped):** Dual-gating a bond pipe on both stress and an exitless `Cap 1` latch cell (`P a-b 1 ?Ls:- ?Llatch:0`) closes on the same tick stress crosses and stays irreversibly closed—zero kernel changes needed.
- **Occlusion = Fixed-Target Gated Observation `K <peer>.<lane> ?<vis-gate>` (3-0):** Verified against `VesselRuntime.Gather()`, pure V4 cannot selectively render one observer's bound socket unavailable while a second observer still reads the producer.
- **Crucial Codex Catch:** Track **explicit read availability** separately from `AllMask` support so gated-off sockets fail closed even on possible-word (`~`) gates and stay distinct from an uncertain producer (`AllMask`).

### Fork 3 — Core Freeze Discipline: **2-1 (Easy Compromise)**
- **Claude & Agy (2):** Avoid rebuilding another 26-file shadow engine; place the two tiny hooks directly behind an opt-in `V 5` / `IsPlainV4` guard in Core (all V3/V4 goldens stay byte-identical; re-lock Core SHA-256 only after a 3-model audit), while keeping all library cards, reading algebra, and retrieval memory in `Gojo.EncodingC`.
- **Codex (1):** Keep Core V4 SHA-locked during incubation; prototype only the delta through a minimal seam without forking `Tick`/`Judge`/`Certify`, then promote behind parity gates.
- **Agreement:** All 3 reject a shadow-engine fork. Either opt-in `V 5` in Core or a thin Core hook seam preserves one arbiter and one certifier.

### Fork 4 — LLM-Free Reconstructive Memory & Structural Retrieval: **3-0**
- **Stored Memory Unit:** Executable **Mechanism Card** (`VesselNoun` template / `VesselFacetSlice` / composition recipe + formal slots + revision-scoped witnesses + precomputed observable projections).
- **Query-Time Reality (3-0):** Driven-vs-control `VesselRoleAtom`s are *not* available at query time without extra runs. Queries extract O(scene) static anchors (`PortProfile`, `VesselShapeBucket`, `VesselPartialSignature`, graph-only atoms) + single-trace observed events (pressures, diffs, transfers, availability flips). Cards index their **observable projections**.
- **Temporal Matching (3-0):** **Ordered bounded-gap skip-bigrams `(A ≺ B within lag w)`** beat both strict prefix tries and adjacent 2-grams—surviving unrelated interleaved events while still rejecting reversed-order decoys (*occlusion before fracture*).
- **Port Alignment & Soundness:** Partition ports by **WL port color** / typed role + incident anchors, intersect rarest postings first, enforce separate budgets (`MaxPostingVisits`, `MaxBindings`, `MaxReplays`), abstain as **`Unresolved`** on weak anchors or large symmetry ties (`> 3!`), and always certify top-k candidates through **`VesselCertify.Path`** (metaphorical cards never inherit source-domain certificates).

### Fork 5 — "Little Words" Role in M4: **3-0**
- **Lens-Free Compositional Reading Algebra (`VesselReadings` in `Gojo.EncodingC`):** Typed three-valued (`Met / Unmet / Unknown`) structural combinators (`Inside`, `CarriedBy`/`LocatedIn*`, `Still`, `NotYet`, `Until` vs `WhileNot`, `Again`, `Occluded`, `Absent`) verified against a brute-force reference oracle—with English glosses strictly in test fixtures, never runtime keys.
- Doubles as the **structured query language** compiling directly into skip-bigram retrieval patterns (e.g., *"the stack fell after the bottom box was pulled"* -> retrieves the toppling-stack library card).

---

## Shared M4 Wall-Breaker Suite & Explicit Out-of-Scope
1. **Nested Mobile Carry + Cycle/Erasure Refusal:** Coat `#7` in pocket in suitcase in car; move car garage -> airport with **zero** descendant transfers, exact ID preservation on unload, atomic `ContainmentCycle` / `CarrierErasure` refusal, and `RelabelCheck` invariance.
2. **Per-Observer Occlusion + Dual-Gated Fracture Latch:** Two observers share a region; occluding/fracturing one observer's view produces fail-closed `Unread` (distinct from `0` and producer `AllMask`) while the other observer still reads cleanly.
3. **LLM-Free Metaphorical Retrieval Under 100–200+ Distractors:** Retrieve contact -> fracture -> occlusion across an unseen renamed domain while simulating `<= 5%` of the library (fixed `IVesselReplayMeter` budget), reject a wrong-order decoy (*occlusion before fracture*) and a surviving-second-route decoy, and abstain (`Unresolved`) on weak-anchor queries.
4. **Compositional Reading Algebra Oracle + Library-Only World Knowledge:** 20–40 composed readings match a brute-force evaluator (keeping `0` vs `occluded` vs `open` vs `budget-unknown` distinct), and *"pull bottom box -> stack topples"* composes purely from library cards with zero physics in Core.

**Explicitly Left Out of M4:** 2D/3D geometry/floats, English NLP parsing/morphology, `W-belief` / theory of mind, kind transformation (freezing), automatic new-card induction beyond existing role induction, and Axiom-12 forgetting.
