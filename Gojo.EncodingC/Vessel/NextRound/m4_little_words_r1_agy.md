# Milestone 4 Strategy — Round 1 Position (Agy)

**Baseline:** Commit `98342eb5` (Core `VESSEL-4` locked; unified `Plan/` & `Nouns/`; zero floats/English runtime dependencies).

---

## Q1. Closed-Class "Little Words" Taxonomy on Core `V 4`

### 1. Already Natively Expressible in Core `V 4` (+ `Plan`/`Nouns`)

- **Number & individuation:**
  - *Mass vs. countable*: `Bag` (`B`) cells model unindividuated counts (`n<c>`, `n<c>#<k>`); ordered `Fifo`/`Lifo` (`F`/`L`) cells carrying `VesselParcel(Id, Kind)` model individuated countables.
  - *Singular / plural / "one more"*: `Cap = 1` or `n<c> = 1` vs. `n<c> > 1`; *"one more"* is a landmark threshold step (`L n<c> k`, ODV `Before -> At -> After`) or `VesselCountClause(Min: prev + 1)`.
  - *Quantifiers (local/bounded — **partial**)*: *some* (`n<c> > 0` / `VesselWindowQuantifier.Exists`), *none* (`n<c> == 0` on finite owned `Cap != null`, exhaustive over that cell per Axiom 9), *all* (single-cell full/drained `n<c> == Cap` or temporal `VesselWindowQuantifier.All`). **Honest gap:** no dynamic universal quantification over arbitrary sets of bodies (*"every box in the room"*) beyond finite scene-level clause conjunctions.
- **Static containment & attachment (**partial**):**
  - *in / inside / into / out of / through* (fixed topology): `VesselParcelAtClause` / `n<c> > 0`, `VesselFlowTerm` (`Bit(After)` in, `Bit(Before)` out), multi-hop `ReachRoleAtom` / `VesselParcelDeliveredClause`.
  - *attached / broken* (one-shot only): stitched proxy vs. host `cut` or latched `P~` rupture (`VesselBreakKind.Rupture` / `PersistentDamage`).
- **Time, tense & aspect:**
  - *before / after / past / present / future*: `VesselTickWindow`, `VesselPhase.Check` ordered transitions, `VesselExpectation` (`HoldFrom`/`ReachBy`), and ODV approach polarity (`0-` vs. `0+`).
  - *continuous / still / ongoing*: `VesselWindowQuantifier.All`, sustained `f<p> != 0`.
  - *already / just / until / while / again*: *already* = `t<p> > 0` or `Exists` in `[0..now]`; *just* = `VesselDiff.Within` change on `[t-1, t]`; *until* = `VesselPhaseContract` (state holds until boundary transition); *while* = pipe `?gate`; *again* = repeated transition / `VesselFlowTerm(MinAccepted: 2)`.
- **Negation, absence & modality (**partial**):**
  - *not / without / never*: complementary ODV mask (`AllMask & ~mask`), `Max: 0`, `Present: false`, `Expected: false`, `MaxAccepted: 0` (with open-slot honesty: `OpenSlotSkipCount > 0 -> Open`, never false-Met; keeping *zero* strictly distinct from *unselected/unread*).
  - *can / cannot / must / if...then*: *can* = `VesselAffordance.Supports` / `VesselPlanner` `Certified` / local `q<c> > 0`; *cannot* = `Resists`/`Breaks`/`NoLegalAction` or `BlockedByRoom`/`HeadBlocked`; *if...then* = `?gate` / `P~ ^trigger` (causal) and `VesselPhaseContract` (observational); *must* = `VesselExpectationContract` / normative clause. **Honest gap:** epistemic *"might/must"* over hidden causes is only weakly represented via `L {set}` open marks and `VesselOutcomeTable`.
- **Perspective, voice & agreement:**
  - *from / to / by / with / of*: `VesselFlowTerm` (`CounterpartOwners` = *from/to*, `PipeOwners` = *by* agency), `VesselDualCheck` (active vs. passive = invariant `WorldRevision` & crossings under swapped focus), `of` = cell ownership / `VesselAssemblyWitness.Parts`.
  - *Class/kind agreement*: `W-typed` (`K = 1..4`) masks `#k`, `ProxyKindMaps` (`Identity`/`Bijection`), and `CheckBijectionCycles` enforce structural agreement natively without labels.

### 2. Requires a Small, Deep Innate Substrate Extension

- **Mobile / nested containment (*in a moving container*, *carry with*):** In `V 4`, `VesselParcel(Id, Kind)` is flat and cannot own cells, while cells/machines cannot traverse pipes. Emulating *"move box -> moves apple"* in `V 4` forces either host-orchestrated shadow teleportation (breaks locality/interception) or combinatorial product kinds (erases inner/outer `Id`s and breaks unloading).
- **Dynamic contact, separation & fracture (*near / far / against / between / apart / detach / break up*):** Pipe topology and proxy seams are static during `Tick()`. `P~` can only *latch on* (`false -> true`), never *fracture off* (`true -> false`) under load/tension without host `VesselTimedEdit`s.
- **Visibility / occlusion (*hidden / occluded / visible / doesn't see*):** Sockets `K <peer>.<lane>` are unconditionally readable once stitched. You can gate material pipes with `?L`, but you cannot gate a socket observation so an intervening barrier or broken bond renders it `AllMask` (unread) without faking a zero.

### 3. Learned World-Model / Convention (Belongs in Memory, NOT Core)

- Domain physics (*water expands on freezing*, *glass shatters at load 3*, *oil floats on water*, *origami creasing*).
- Gravity / stacking / stability laws (*top-heavy tower tips*, *support beneath prevents fall*) — expressible as reusable law machines over contact + load, not kernel equations.
- Lexical/social conventions (*grammatical gender*, *ownership/lending*, *breakup* as a specific composition of contact + fracture + occlusion).

---

## Q2. The Innate Substrate Razor (`W-mobile` + Contact / Fracture / Occlusion)

**The Razor:** Extend Core (`V 5`) **only** when `V 4` cannot express a law locally without violating locality, identity conservation, or the one-taker law. Everything domain-specific stays in reusable library machines.

Two tiny, discrete, integer-only primitives cover the entire gap without any 2D/3D geometry engine:

### Primitive 1: Breakable Bonds (`P!`) + Occludable Sockets (`K ?gate`)
1. **Breakable pipe (`P! <a-b> <w> [?gate]... [v<break-trigger>]... [#mask]`):** Exact dual of `P~ ^trigger`. When all `v<trigger>` conditions hold at step 1 of `TickGeneral`, `p.Active` latches `true -> false` inside the kernel (emitting a structured `BondFractured` pressure event). Pairing `P~` and `P!` gives contact formation and irreversible fracture with zero host intervention.
2. **Gated socket (`K <peer>.<lane> ?<vis-gate>`):** In `Gather()`, if any `?vis-gate` fails (e.g., contact bond fractured, or an intervening barrier cell is occupied), `st.K[j] = VesselWords.AllMask` (**unread**, never false-zero). This gives **occlusion**, **visibility**, and **between-ness** (an intermediate barrier gating observation) while obeying Axiom 8 & §9.3.

### Primitive 2: Host-Token Attachment (`W-mobile`)
Instead of putting machines inside cells (which would explode state representation and break flat `Gid` tables), keep every container as an ordinary `VesselMachine` `M_box` (with its own owned cells, `Cap`, `F`/`L`/`B`, and ports), and attach an optional immutable **`HostParcelId`** linking `M_box` to a normal tracked parcel living in an outer place-graph machine `M_space` (or inside another container `M_crate`'s ordered cell):
- Moving parcel `42` (`M_box`'s host token) from `Room 0 -> Room 1` in `M_space` moves `M_box` **and transitively everything inside `M_box` (including nested `M_small` with `HostParcelId = 43` and apple `id = 7`) in O(1)** with zero parcel copying, zero cloning, and zero violation of single-owner cells!
- **Co-location gating (`@at(host, cell)`):** A proxy or socket attached to a container seam is active only when `HostParcelId` (or its transitive ancestor chain, capped at `MaxNestDepth = 4`) currently resides in the matching place cell; otherwise the pipe is skipped (`NotColocated`) and gated sockets read `AllMask` (unread).

### #1 Architectural Trap to Avoid
**Containment cycles & dynamic one-taker races.** Allowing `M_crate` (`20`) to enter `M_small` (`10`) while `10` is inside `20` creates a self-containment cycle; allowing two co-located carriers to dynamically compete for one room seam without an explicit single-slot binding breaks the one-taker law.
- **Guard:** Enforce strict acyclic ancestry + `MaxNestDepth = 4` inside `TickGeneral` (refusing cyclic insertion as a blocked transfer `ContainmentCycle`, never throwing) and keep every dynamic seam bound through explicit proxy slots so contention surfaces cleanly as `SkippedContested`. `HostParcelId` participates in `StitchWithRebase` and `VesselBodyKey` alpha-renaming so `RelabelCheck` stays 100% intact.

---

## Q3. Reconstructive Memory & LLM-Free Anchor-to-Affordance Retrieval

### 1. The Stored Memory Unit: `VesselMechanismCard`
A stored memory is an **executable mechanism with its structural trigger**, not a passive log:
- **Executable payload:** one of (a) `VesselNounTemplate` (`VesselDerivation` + `VesselNormativeClause`s), (b) `VesselFacetSlice` (drivers + ports + response goal), or (c) a **Composition Recipe** (`VesselPath` / `VesselPartBinding`s coupling a law machine onto a scene).
- **Structural trigger (lens-free):**
  - Coarse shape: `PortProfile` (`(MaterialIn, MaterialOut, SignalIn, SignalOut, KindCount, HasOrdered)`), `VesselShapeBucket`, `VesselPartialSignature`.
  - Role contract: `VesselAtomContract` (`Required` + `Forbidden` `VesselRoleAtom`s, extended with `BreakableBondAtom`, `OccludedSocketAtom`, `MobileCarrierAtom`).
  - Behavioral signature: **Phase-Motif 2-grams** over structural events (`(ActiveSeam, ThresholdCrossed)`, `(ThresholdCrossed, BondFractured)`, `(BondFractured, SocketUnread)`, `(Overflow, Rupture)`, `(HeadBlocked, OrderHeld)`).
- **Witness ledger pointer:** backed by `VesselProfileStore` (`Supports`/`Resists`/`Breaks` witnesses; never `Untested`; never evicting `Breaks`).

### 2. LLM-Free 4-Stage Coarse-to-Fine Retrieval Pipeline
1. **Stage 0 — Anchor Extraction (O(scene)):** Extract from the live scene + `VesselPressureTrace`: active `PortProfile`, `VesselShapeBucket`, `VesselPartialSignature` (established + owed `?`), static `VesselRoleAtom` bitset, and observed `PressureKind` / `PhaseMotif` 2-grams.
2. **Stage 1 — Inverted Posting-List Prefilter (sublinear, zero simulation):**
   - Hash lookup on `VesselBodyKey.Structure` & `VesselPartialSignature` (upgrading `VesselPartialIndex` from O(N) linear scan to O(1) bucketed lookup).
   - Inverted posting lists keyed by `PortProfile`, `PhaseMotif` 2-grams, and `RequiredRoleAtom` bitmasks. Intersect postings and reject any card whose `Required` static atoms are absent or `Forbidden` static atoms are present via 64-bit bitmask AND.
3. **Stage 2 — Port Alignment & Ranking (bounded top-K ≤ 12):**
   - Generate only port-kind- and `KindMap`-compatible `VesselFacetBinding`s.
   - Rank by: (1) `VesselProfileStore` cache hit (`Supports` prioritized; `Breaks` suppressed for safe planning or prioritized for failure prediction), (2) motif + atom specificity, (3) composition edit cost.
4. **Stage 3 — Sole-Judge Certification:**
   - Compose top-K candidates via `VesselHarness.Evaluate` / `VesselAssemble.Combine` and certify strictly through **`VesselCertify.Path`** under a shared `IVesselReplayMeter`. Write newly earned witnesses back to `VesselProfileStore` lazily.

### 3. Metaphorical / Cross-Domain Retrieval Without English or False-Safe Hallucinations
*"Close → broke up → doesn't see anymore"* retrieves physical *contact → fracture → occlusion* with **zero English words** because both compile to the same **Phase-Motif + Role-Atom signature**: `[SeamActive -> Overload -> BondFractured -> SocketUnread]`. Stage 1 retrieves the abstract `VesselFacetSlice` via its motif posting list. Stage 3 runs `VesselHarness.Evaluate(..., useMode: VesselSliceUse.Abstract, forbiddenSourceMachines: physicalMachines)` strictly through `VesselCertify.Path` on the target scene alone. If the target scene actually has a second un-occluded observation path, `VesselCertify.Path` immediately falsifies the prediction (`Resists`, 0 false-safe) and exposes the discrepancy as evidence.

---

## Q4. Recommended Next Milestone (M4)

**Proposal:** A tightly coupled, two-phase **M4 (`M4a`: Core `V 5-lite` Substrate → `M4b`: Reconstructive Memory & LLM-Free Structural Retrieval)**.
- *Why coupled?* Building retrieval without fracture, occlusion, and mobile containment limits the library to static circuits and misses the flagship metaphorical transfer cases; building only a substrate leaves the LLM doing concept lookup. Because `V 5-lite` is only two tiny primitives, pairing `M4a` + `M4b` delivers an end-to-end breakthrough cleanly.

### Concrete Plan
- **M4a (`V 5-lite` Substrate):** Add `P!` (`v<break-trigger>`), gated `K ?<vis-gate>` (`AllMask` occlusion), and `W-mobile` (`HostParcelId` + `@at` co-location gating + `ContainmentCycle` guard + `MaxNestDepth = 4`), plus closed-class "little word" constructive library fixtures (*until/while/again/without/inside-moving/broken/occluded*).
- **M4b (Structural Memory & Retrieval):** Implement `VesselMechanismCard`, hash/inverted-index `VesselMechanismIndex` (extending `VesselPartialIndex`), and `VesselRetrievalBindingSource : IVesselBindingSource` wired into `VesselPlanner` + `VesselHarness` under `IVesselReplayMeter`.

### 4 Falsifiable Wall-Breaker Tests
1. **Nested Mobile Containment & Cycle Refusal (`W-mobile`):** Apple `id=1` inside `M_small` (`Host=10`) inside `M_crate` (`Host=20`). Moving `20` from `Room 0 -> Room 1` blocks access from `Room 0`, enables exact `id=1` extraction in `Room 1` with zero cloning/teleportation, refuses inserting `20` into `M_small` as `ContainmentCycle`, and passes `RelabelCheck`.
2. **LLM-Free Metaphorical Transfer + Decoy Falsification:** Index 100+ diverse mechanisms including a physical *tether + line-of-sight* card (`Contact -> Overload -> P! Fracture -> K Occluded`). On an unseen, renamed target scene with zero English tags, retrieval finds and certifies the abstract transfer in **≤ 8 metered `VesselCertify.Path` probes**; on a decoy scene retaining a second un-occluded socket, `VesselCertify.Path` returns `Resists` (0 false-safe).
3. **Sublinear Retrieval Scaling:** Grow `VesselMechanismIndex` from 20 to 200 distractor cards (varying ports, disciplines, kinds, motifs); verify shortlist stays `<= 12` and `IVesselReplayMeter` recordings stay **O(1)** bounded with 100% recall on held-out queries.
4. **Little-Word Honesty Separation:** Prove zero (`n0 = 0`), occluded (`K = AllMask`), and unbound (`C ?`) never collapse under `VesselCertify.Path`, and verify `VesselDualCheck` active/passive voice invariance across a `P!` fracture event.

### Explicitly Left Out of M4
- No 2D/3D coordinates, geometry engines, physics solvers, or floating-point math.
- No English NLP parser, text-to-Vessel translator, or LLM/neural embeddings.
- No dedicated social/theory-of-mind primitives (social analogies must emerge purely as `Abstract` structural transfers).
- No Axiom-12 forgetting/GC policy or tick-skipping scheduler (keep the memory index append-only and bounded).
