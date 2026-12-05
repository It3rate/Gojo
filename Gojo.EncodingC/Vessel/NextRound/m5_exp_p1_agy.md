# Milestone 5 Phase 1 Report (`AGY`) — Start→Goal State-Diff, Cross-Domain Lookup, Blind Pack & 20-Phrase Core `V 5` Re-Score

## 1. Executive Summary & Verification

All four Phase 1 deliverables were built and verified strictly outside frozen Core `VESSEL-5` (`git diff -- Gojo.Encoding` is empty; `Plan/` remains at 6 files; `Readings/` H1/H2 hygiene gates remain 100% intact):

- **Deliverable 1 (Code + Tests):** [VesselStateDiffExplorer.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselStateDiffExplorer.cs) and [VesselM5ExperimentTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs) (`Exp1a`..`Exp7c`: 10 tests covering multi-path abduction, five 20-phrase Core `V 5` breakthroughs, and three honest physical impossibility diagnoses).
- **Deliverable 2 (Code + Tests):** Cross-domain structural fingerprint lookup across **14 runnable Core `V 5` machines** (`Lookup1`..`Lookup3` in [VesselM5ExperimentTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs)).
- **Deliverable 3 (Blind Challenge Pack + Verified Key):** Public anonymized pack [m5_exp_blind_pack_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_pack_agy.md) and private ground-truth key [m5_exp_blind_key_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_key_agy.md) (all 4 unseen puzzles `AGY-1`..`AGY-4` machine-verified by `BlindPack_AGY1`..`BlindPack_AGY4`).
- **Deliverable 4 (20-Phrase Re-Score):** Core `V 5` moves the original 20 English phrases from **`9 E / 4 P / 7 O`** (M3b 3-model consensus at `2acc8241`) to **`13 E / 5 P / 2 O`** (+4 new `E`, +2 upgraded `O → P`, only 2 genuine `O` remaining).

### Exact `dotnet test` Results
```text
Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj:
  Passed! - Failed: 0, Passed: 402, Skipped: 0, Total: 402, Duration: 322 ms

Gojo.EncodingC/Gojo.EncodingC.csproj:
  Passed! - Failed: 0, Passed: 690, Skipped: 0, Total: 690, Duration: 18 s

Combined: 1,092 passed, 0 failed, 0 skipped, 0 warnings in Gojo.EncodingC/Vessel/.
(+17 new tests in VesselM5ExperimentTests over the 1,075-test e35e6a26 baseline.)
```

---

## 2. Deliverable 1 — Start → Goal State-Diff → Plausible Event-Path Prototype

### Architecture ([VesselStateDiffExplorer.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselStateDiffExplorer.cs))
1. **Partial Goal Target (`VesselGoalTarget`):** Accepts optional lists of `VesselStockTarget`, `VesselRegionTarget`, `VesselVisibilityTarget`, `VesselRecipeTarget`, and `VesselParcelTarget` (unselected components are "don't care"). Zero floats, zero English meaning strings.
2. **Structured Start → Goal Diff (`VesselStateDiff`):** Runs a baseline certified replay (`VesselCertify.Path` with `VesselPath.Empty`) and computes exact start-vs-baseline-vs-target deltas (`StockDeltas`, `KindTransformsNeeded`, `RegionChanges`, `VisibilityChanges`, `RecipeChanges`, `ParcelChanges`).
3. **Diff-Driven Goal Lowering (`Lower`):**
   - Lowers stock, region, visibility, recipe, and parcel targets to `VesselPhysicalGoal` (`VesselCountClause`, `VesselReadingClause`, `VesselWordClause`, `VesselParcelAtClause`).
   - **Key V5 Bridge (`KindTransformsNeeded`):** When a stock target requires more of kind `k` in cell `c`, no pipe supplies `k` into `c`, and local recipes `[r0, r1, ...]` produce `(c, k)`, lowering automatically emits `VesselOccursIn(RecipeFired)` (or `VesselAnyOf(...)` when multiple recipes compete). This connects pure end-state stock targets to `VesselBinder`'s `RecipeBlocked` anchors while preserving multi-path abduction!
   - **Unscreened Audio/Signal Bridge:** For unscreened sockets with `WantWordMask`, lowering emits both `VesselSocketWordIn` and `VesselWordClause` so `VesselBinder` follows the socket back to the upstream signal producer's dormant pipe.
4. **Multi-Path Abduction & Honest Barrier Diagnosis:**
   - Projects every winner in `plan.MinimalClass` via `VesselEventPath.FromCertificate`.
   - Attaches a read-only `IVesselCertificateObserver` (`ForkCollector`) to `VesselPlanner.Plan` so that when `Outcome != Certified`, `VesselBarrierReport` reports exact structured barriers (`RecipeBarriers`, `CarrierBarriers`, `ViewBarriers`, `PipeBarriers`) witnessed across baseline, `BestPartial`, and explored candidate forks — with zero extra replays.

### Experimental Results (10 Tests, All Passing)

| Test | Scenario / Phrase | Start → Goal Diff Detected | Certified Result / Barrier Witness |
|---|---|---|---|
| `Exp1a` | Multi-path abduction (2 recipes: red+blue vs red+indigo → purple) | `StockDelta(+1 #3)`, `KindTransformsNeeded([R0, R1])` | **Certified, ≥2 distinct paths:** `recruit R0` (`Transformed R0`, indigo left) vs `recruit R1` (`Transformed R1`, blue left) |
| `Exp1b` | Multi-path abduction (2 carrier routes: north bridge vs south ferry) | `RegionChange(c4 in c3: false→true)` | **Certified, ≥2 distinct paths:** `Carried` via `c1` (`recruit 0`) vs via `c2` (`recruit 2`) |
| `Exp2` | Phrase #6 (*Mix red and blue paint → purple*) | `StockDelta(+1 #2)`, `KindTransformsNeeded([R0])` | **Certified (1-step `Live`):** `recruit 0` (pour blue) → `Action → Transformed` |
| `Exp3` | Phrase #7 (*Hide spare key under doormat so he wouldn't see it*) | `VisibilityChange(M1.K0: unoccluded→occluded)`, key `#1` stays present | **Certified (1-step `Live`):** `(M0, recruit 0)` slides doormat over key → `Action → Occluded`; key `#1` retained in `c0` |
| `Exp4` | Phrase #8 (*The pipe froze overnight and burst*) | `StockDelta(+2 ice in c0, +1 water on floor c1)`, `KindTransformsNeeded([R0, R1])` | **Certified (1-step `Live`):** `recruit 0` (cold arrives) → `RecipeHeld(RoomShort)` → `Transformed(R1 burst)` → `Transformed(R0 freeze)` |
| `Exp5` | Phrase #17 (*Recognized voice in pitch-dark room*) | `VisibilityChange`: visual `K0` stays occluded, audio `K1` needs `+` | **Certified (1-step `Live`):** `(M0, recruit 0)` speaks → `K0` stays `Unknown(Occluded)`, `K1` reads `Met(+)` |
| `Exp6` | Phrase #19 (*Walked around puddle so shoes stay dry*) | `RegionChange(shoes c4 in c3)` + `Stock(c4,#1 <= 0)` | **Certified (1-step `Live`):** picks dry detour `recruit 2` (shoes dry); counter-check `recruit 0` wets shoes via `R0` and fails |
| `Exp7a` | Honest impossibility: full jar, no drain | `KindTransformsNeeded([R0])` | **Unresolved (`NoLegalAction`):** `RecipeBarriers` contains `RoomShort` |
| `Exp7b` | Honest impossibility: screened observer, no screen actuator | `VisibilityChange(unoccluded, +)` | **Unresolved (`NoLegalAction`):** `ViewBarriers` witnesses `(M1, K0, Gate 0)`; never fabricates `ungate K0` |
| `Exp7c` | Honest impossibility: cyclic 2-box swap | `RegionChanges` (A in B, B in A) | **Unresolved:** `CarrierBarriers` witnesses `HoldInMotion` for parcels `#1` and `#2` |

### Concrete Planner / Binder Findings Observed During Phase 1
1. **`L z<r>` Burst-Gauge Chaining:** `VesselBinder.GaugeCells` follows `n`/`m` cell-read atoms and `InRegion`, but does not back-chain through `L z0 0` (`z` recipe-pressure atoms) to `R0`'s own gate. In `Exp4`, requiring both ice and leaked water triggers `R0`'s `GateClosed` anchor; supporting `z<r>` in `GaugeCells` is a clean future M5 planner enhancement so asking for *only* leaked water also discovers the upstream freeze cause.
2. **Fork-Level Barrier Visibility:** Because `VesselPlanner.BestPartial` is only populated when `MetCount > 0`, single-clause impossible goals (like `AGY-4` where `recruit 0` hits `CarrierErasureHeld` with `MetCount == 0`) benefit directly from observing explored forks via `IVesselCertificateObserver`.

---

## 3. Deliverable 2 — Cross-Domain Structural Memory Lookup Experiment

Extracted `VesselSkeletonSignature` (`VesselSkeleton.Extract`, English-free) over a **14-machine runnable Core `V 5` library** spanning hydrology (`DamBypass`), logistics (`ValveDiverter`, `MovingHouse`), thermodynamics (`FreezerJar`, `BurstingPipe`), chemistry/cooking/economics (`PaintMixer`, `DoughMixer`, `AtomicTrade`), optics/security/cognition/acoustics (`CurtainObserver`, `HiddenKey`, `SallyAnne`, `VoiceInDark`), navigation (`PuddleDetour`), and tool use (`ReusableKnife`).

### Cell-Renumbering Invariance (`Lookup1`)
- Verified **100% bit-exact invariance** (`sig == sig2` for both `Flags` and 128-bit `Motifs`) under reverse and cyclic cell permutations via `VesselBodyKey.RenumberCells` across every single-machine V5 entry in the library (including `BurstingPipe`, `MovingHouse`, `PuddleDetour`, `DamBypass`, `ValveDiverter`, `ReusableKnife`).

### Query Recall / Precision Matrix (`Lookup2`)

| Query (100% English-Free) | Required Flags / Motif | Returned Hits (out of 14) | Recall / Precision Assessment |
|---|---|---|---|
| **A. Screened View** (`Project(HoldsAt(ViewOccluded))`) | `ViewGate` | `CurtainObserver`, `FreezerJar`, `HiddenKey`, `SallyAnne`, `VoiceInDark` (5) | **5/5 recall, 5/5 precision** across 5 distinct domains |
| **B. Blocked-Then-Bypass** (`Project(Then(BlockedOffer, Bypass))`) | `BypassRoute` + `TendencyBlocked ≺ Entry` | `DamBypass`, `PuddleDetour`, `ValveDiverter` (3) | **3/3 recall, 3/3 precision** — unexpectedly and accurately unified hydrology dam overflow, pedestrian puddle detour, and parcel valve diverter! |
| **C. Local Conversion (Static)** (`Project(OccursIn(RecipeFired))`) | `LocalRecipe` (`Motifs = 0`) | `AtomicTrade`, `BurstingPipe`, `DoughMixer`, `FreezerJar`, `PaintMixer`, `PuddleDetour` (6) | **5/5 active-recipe recall, 5/6 precision** — `PuddleDetour` matches statically even though its puddle-splash recipe never fires on the dry detour |
| **D. Entry-Then-Transform** (`Project(Then(Arrival, RecipeFired))`) | `LocalRecipe` + `Entry ≺ Transformed` | `BurstingPipe`, `FreezerJar` (2) | **2/2 recall, 2/2 precision** — cleanly separates triggered expansion/rupture reactions from immediate stationary mixers (`PaintMixer`, `DoughMixer`, `AtomicTrade`) and unfired `PuddleDetour` |
| **E. Carry-Then-Transform** (`RideAlongCarrier \| LocalRecipe` + `Carried ≺ Transformed`) | `RideAlongCarrier \| LocalRecipe` + `Carried ≺ Transformed` | `FreezerJar` (1) | **1/1 recall, 1/1 precision** — separates carried freezing jar from stationary `BurstingPipe` and dry `PuddleDetour` |
| **F. Movable Interior** (`RideAlongCarrier`) | `RideAlongCarrier` | `FreezerJar`, `MovingHouse`, `PuddleDetour` (3) | **3/3 recall, 3/3 precision** |
| **G. Catalyst Tool** (`Project(WithInstrument)`) | `CatalystGate` | Includes `ReusableKnife`, `ValveDiverter`; rejects `PaintMixer`, `DoughMixer`, `AtomicTrade`, `MovingHouse` | Clean negative rejection of pure mixers and carrier transfers |

### Empirical Boundaries & Coarse Collisions (`Lookup3`)
1. **Intentional Analogy vs. Stoichiometric Collision:** `PaintMixer` (`1+1→1`), `DoughMixer` (`1+1→1`), and `AtomicTrade` (`3→1`) produce the **exact same** `VesselSkeletonSignature` (`Flags = LocalRecipe`, `Motifs = 0`). This confirms strong cross-domain structural recall while pinpointing the exact coarse boundary: `VesselSkeletonFlags` does not separate single-input vs. multi-input recipes, net-expanding vs. net-contracting stoichiometry, or fired vs. declared-but-unfired recipes (`PuddleDetour` in Query C).
2. **`VesselInRegion` Projection Gap:** `VesselSkeleton.Project(new VesselInRegion(...))` returns `Empty` (intentionally, because `InRegion` can also hold statically without a carrier). Consequently, `Project(VesselThen(InRegion, RecipeFired))` drops `RideAlongCarrier` and `Carried ≺ Transformed` (`MotifHints == 0`), whereas querying the signature directly with `RideAlongCarrier` + `Carried ≺ Transformed` achieves 100% precision. Adding an optional carrier-motion reading predicate (or refining `Project` when `InRegion` transitions from false to true) is a concrete M5 Phase 2 refinement candidate.

---

## 4. Deliverable 3 — Blind Challenge Pack (`AGY-1` .. `AGY-4`)

- **Public anonymized packet (zero answers/hints/English):** [m5_exp_blind_pack_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_pack_agy.md)
- **Private verified ground-truth key:** [m5_exp_blind_key_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_key_agy.md)

All 4 puzzles are fresh, non-recycled Core `V 5` worlds verified by `BlindPack_AGY1`..`BlindPack_AGY4`:
- **`AGY-1`:** 2-step `Live` Start→Goal (`RideAlongCarrier` + `LocalRecipe`, ordered carry-then-transform-then-deliver).
- **`AGY-2`:** Genuine 2-path `Live` multi-path abduction (`ViewGate` + `LocalRecipe` + `MultiKindFilter`: mechanical shutter `Action → Occluded` vs. chemical smoke brazier `Action → Transformed → Occluded`).
- **`AGY-3`:** Blind mechanism decode combining **all 3 V5 primitives** + timed actuation schedule (`@1` vs `@3` with early-opening counterfactual).
- **`AGY-4`:** Honest impossibility trap (`Live`, `CarrierErasureHeld` blocking a superficially obvious `recruit 0` conveyor into a `Bag` cell).

---

## 5. Deliverable 4 — Re-Scoring the Original 20 English Phrases on Core `VESSEL-5`

Baseline comparison against the 3-model M3b synthesis ([m3b_coverage20_summary.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m3b_coverage20_summary.md) at `2acc8241`):

| Snapshot | Expressible (`E`) | Partially Expressible (`P`) | Out of Scope (`O`) |
|---|---|---|---|
| **M3b 3-Model Consensus (`2acc8241`)** | **9** | **4** | **7** |
| **M3b Agy Solo (`2acc8241`)** | 10 | 4 | 6 |
| **Core `VESSEL-5` (`e35e6a26`, Verified)** | **13** *(+4 vs consensus)* | **5** *(+1)* | **2** *(-5)* |

### Clause-by-Clause Re-Score (`E` = Expressible now, `P` = Partially expressible, `O` = Out of scope)

| # | English Clause | M3b Consensus | V5 Score | Moved? | Core `V 5` Mechanism / Honest Remaining Gap |
|---|---|---|---|---|---|
| 1 | *"Pour the soup through a strainer to catch the bones."* | **E** | **E** | — | Native M3a kind-masked pipe + clogging (`RoomTakenByOtherKind`). |
| 2 | *"Hand me my coat, not someone else's."* | **E** | **E** | — | Native M3b positive `ParcelId` + identity swap guards. |
| 3 | *"Wait your turn in line; don't cut ahead."* | **E** | **E** | — | Native M3b `Fifo` zero-overtaking exit law + `OrderClause`. |
| 4 | *"Pull the bottom box out without knocking over the stack."* | **P** | **P** | — | LIFO burial/unstacking fits, but still lacks **rigid-body gravity / stability**. |
| 5 | *"Trade three apples for a loaf of bread."* | **E** *(2–1)* | **E** | **Strengthened** | **V5 `R 0#0:3 -> 0#1`** provides **single-tick atomic all-or-nothing stoichiometry** (`AtomicTrade`), closing the M3b non-atomic escrow gap (within a shared counter/machine). |
| 6 | *"Mix the red and blue paint until it turns purple."* | **O** | **E** | **`O → E`** | **V5 Local Recipe (`R 0#0+0#1 -> 0#2`)** natively performs multi-kind conversion + `KindTransformNeeded` planning (`Exp2`). |
| 7 | *"She hid the spare key under the doormat so he wouldn't see it."* | **O** | **E** | **`O → E`** | **V5 View Gate (`K 0.0 ?L0:0`)** screens observer socket while tracked key `#1` stays physically present (`Exp3`, `Live` screen actuation). |
| 8 | *"The pipe froze overnight and burst."* | **O** | **E** | **`O → E`** | **V5 Expanding Recipe (`R 0#0 -> 0#1:2 ?L0:+`) + `z0` `RoomShort` gauge + burst leak `R 0#0 -> 1#0 ?L1:+`** models freeze expansion → overpressure → rupture (`Exp4`). *(Requires authored burst law, not continuum fracture.)* |
| 9 | *"Borrow my wrench and bring it back when you're done."* | **E** *(2–1)* | **E** | — | Physical custody loop + M4A `VesselThen`; still lacks legal title / social obligation. |
| 10 | *"Keep the cold air out by shutting the door."* | **E** *(2–1)* | **E** | — | Discrete ingress gating + M4A `VesselPrevent`; still lacks continuous conduction. |
| 11 | *"He promised to pay her back next Tuesday, though he had no intention of doing so."* | **O** | **O** | — | **Genuine remaining gap:** social speech acts (promises/obligations), nested Theory-of-Mind deception, and calendar time. |
| 12 | *"Fold the letter in half and slip it into the envelope."* | **P** | **P** | **Strengthened** | V5 adds **moving envelope container (`^1`)** + discrete fold-size recipe (`R` 2→1), but true deformable 2D paper geometry remains out of scope. |
| 13 | *"First come, first served — until the seats run out."* | **E** | **E** | — | Native M3b `Fifo` + finite-cap `BlockedByRoom`. |
| 14 | *"That bridge investor kept the startup alive until the Series A closed."* | **P** | **P** | **Strengthened** | M4A `VesselUntil` / `VesselEnablement` makes the counterfactual runway exact; still lacks legal equity/corporate semantics. |
| 15 | *"The soup cooled down while we talked."* | **O** | **O** | — | **Genuine remaining gap:** continuous intensive thermodynamics (equilibration toward ambient temperature) and conversational activity. |
| 16 | *"If the tank overflows, the overflow drain routes the extra water outside."* | **E** | **E** | — | Native VESSEL-3 threshold landmark gating overflow to `*`. |
| 17 | *"She recognized his voice even though the room was pitch dark."* | **O** | **P** | **`O → P`** | **V5 Dual-Channel View Gate (`K0` occluded by dark, `K1` audio unoccluded)** + M4A `VesselDespite` (`Exp5`). Still `P` because acoustic voiceprint/biometric identity recognition is abstracted to a discrete signal word. |
| 18 | *"Pour both pitchers into the same bucket; now you can't tell which drop came from which."* | **E** | **E** | — | Native M3b irreversible `Bag` identity erasure (`IdentityErased`). |
| 19 | *"He walked around the puddle so his shoes wouldn't get wet."* | **P** | **E** | **`P → E`** | **V5 Ride-Along Carrier (`^1` shoes on walker) + `L in` puddle-splash recipe (`R`)** lets the planner reject the puddle and pick the dry detour (`Exp6`). *(2D metric path abstracted to discrete routes.)* |
| 20 | *"She felt relieved when the train finally pulled into the station."* | **O** | **P** | **`O → P`** | **V5 Ride-Along Carrier (train carrying passengers)** + M4A `VesselAlready`/`VesselNotYet`/`VesselExpectation` models delayed arrival resolving an expectation; still `P` because emotional/affective valence ("felt relieved") is outside physical state. |

### Honest Remaining Gaps After Core `V 5`
1. **Social Norms, Commitments & Nested Deception (`#11`, `#9`, `#14`):** View gates + belief cells handle *epistemic observation and stale belief* (Sally–Anne, hidden key), but not illocutionary commitments (promises, contracts, equity) or intentional deception.
2. **Continuous / Intensive Physics & Rigid/Deformable Geometry (`#15`, `#4`, `#12`):** Discrete finite-capacity cells and integer stoichiometry handle phase-change expansion (`#8`), but not continuous heat transfer (`#15`), rigid-body center-of-mass/gravity (`#4`), or continuous folding geometry (`#12`).
3. **Perceptual Pattern Recognition & Affect (`#17`, `#20`):** Multi-modal channel occlusion is native (`#17`), and expectation resolution is native (`#20`), while sensory biometrics (recognizing a specific voice waveform) and subjective emotions remain outside the symbolic core.
