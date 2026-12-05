# Milestone 6 Phase 2 — True Blind Round-Robin Mystery Evaluation (`AGY`)

Live execution and verification of all **10 unseen peer mysteries** (`CODEX-M1`..`CODEX-M5` from [m6_mystery_blind_pack_codex.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_pack_codex.md) and `CLAUDE-M1`..`CLAUDE-M5` from [m6_mystery_blind_pack_claude.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_pack_claude.md)) on untouched Core `VESSEL-5`.

All runnable puzzles (`M1`..`M4` × 2 peers) plus programmatic bit-decoding of `CODEX-M5`'s hexadecimal signature are machine-verified in [VesselM6BlindSolveTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM6BlindSolveTests.cs).

---

## Executive Summary Table (All 10 Unseen Mysteries)

| Mystery | Type | Smart Planner | Bounded Brute-Force | Core Verified Result |
|---|---|---|---|---|
| `CODEX-M1` | Many-Endings (4 endings) | **Certified** (cost 2, 5 forks) | **Certified** (cost 2, 1 story, 4 checks) | Unique `[(M0,@1,"recruit 0"), (M0,@1,"recruit 1")]`; `c0` & `c2` drained to `0` |
| `CODEX-M2` | Ambiguous Mystery | **Certified** (2 stories, 13 forks) | **Certified** (2 stories, 5 checks) | End states **identical** (`[0,0,0,1]`); discriminating witness **`t=1`, `M0.c1` (`1` vs `0`)** |
| `CODEX-M3` | 5-Bank Lookup Mystery | Replay narrows `2 → 1` | Replay confirms `Bank-B` | Pre-M6 `4/5` → M6 `2/5` (`Bank-A` decoy + `Bank-B`); replay selects **`Bank-B`** (`recruit R0 @1` or `@2`) |
| `CODEX-M4` | **Stress Probe** | **FAILED (`NoLegalAction`, 1 fork)** | **Certified** (cost 1, 1 story, 3 checks) | Pure `VesselBinder` blind spot: **no `cut R0` anchor** for `VesselNot(RecipeFired)`; BF certifies `[(M0,@1,"cut R0")]` |
| `CODEX-M5` | Event-Path-Only (No Wiring) | N/A (hex + event decode) | N/A | Carried vessel `#28` moves `c0→c1` (`t=1`), expands `1→2` (`t=2`), restoring `M1.K0` (`15→+`), then hits `InputShort` (`t=3`) |
| `CLAUDE-M1` | Many-Endings (5 endings) | **Certified** (cost 2, 31 forks) | **Certified** (cost 2, 30 tick schedules, 241 checks) | Unique minimal action pair **`recruit 0` + `recruit 2`** (earliest both `@1`); carrier `#5` passes through `c1`, converts `4#0→4#1`, exits to `c2` |
| `CLAUDE-M2` | Ambiguous Mystery | **Certified** (2 routes, 39 forks) | **Certified** (7 minimal 1-edit schedules across 2 routes, 11 checks) | End states **identical** (`[0,0,0,0,1]`); 2-hop `0→1→4` (`@1..@4`) vs 3-hop `0→2→3→4` (`@1..@3`); discriminating witness **`t=1`, `M0.c1` (`1` vs `0`)** for `@1` pair |
| `CLAUDE-M3` | 5-Bank Lookup Mystery | Lookup narrows `5 → 2` | Exhaustive replay selects `Bank-A` | `Bank-A` & `Bank-B` tie at `score=130`; replay uniquely selects **`Bank-A`** via `[(M0,@1,"recruit 0"), (M0,@2,"recruit 1")]` (`Bank-B` emits extra `RecipeHeld@3`!) |
| `CLAUDE-M4` | **Stress Probe** | **FAILED (`DepthExceeded`, 16 forks)** | **Certified** (cost 2, 20 schedules, 36 checks) | Dual planner bug: (1) redundant `ViewOccluded` re-emission spins `0@1:recruit 1; 0@2:recruit 1...`; (2) `CellInflow(M0,c2)` ignores local recipe `R0`! BF finds `recruit 0` + `recruit 1` |
| `CLAUDE-M5` | Event-Path-Only (No Wiring) | N/A (event decode) | N/A | Exact `1→2` expanding cross-cell conversion: 3 inputs (`t=1..3`) → 3 firings (`t=2..4`) → 6 outputs vented to `ExteriorSink` (`t=3..8`), occluding `M1.K0` during `t=2..7` and restoring view at `t=8` |

---

# Part I — CODEX Blind Mystery Pack (`CODEX-M1` .. `CODEX-M5`)

## 1. `CODEX-M1` — Many-Endings Deduction
- **Reachable Endings (grid `{1}`, depth `≤ 2`):** **4 distinct final states**:
  1. `M0: [1, 0, 1, 0]` via `[]` (neither pipe recruited)
  2. `M0: [0, 1, 1, 0]` via `[1:0:recruit 0]`
  3. `M0: [1, 0, 0, 1]` via `[1:0:recruit 1]`
  4. `M0: [0, 1, 0, 1]` via `[1:0:recruit 0; 1:0:recruit 1]`
- **Reconstructed Minimal `Live` Actions (`M0.c1 = 1`, `M0.c3 = 1` at `t = 1`):**
  - Both Smart Planner (`Certified`, cost 2, 5 forks) and Bounded Brute-Force (`1` unique story out of 4 checked) reconstruct:
    **`[(M0, @1, "recruit 0"), (M0, @1, "recruit 1")]`** (order irrelevant at equal tick).
- **Chronological `VesselEventPath`:**
  `t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Transferred(M0,0,1) -> t1:Transferred(M0,1,1)`
- **Deduced Unobserved Forensic Side-Effects:**
  - `M0.c0`: `1 → 0` (drained into `c1`), `M0.c2`: `1 → 0` (drained into `c3`).

## 2. `CODEX-M2` — Ambiguous Mystery (Identical End States)
- **All Minimal Stories (grid `{1, 2}`, depth `≤ 2`, `M0.c3 = 1` at `t = 2`):**
  Both Smart Planner (13 forks) and Bounded Brute-Force (5 checks) find **2 genuinely distinct minimal 1-step stories**:
  1. **Route A (upper branch `0 → 1 → 3`):** `[(M0, @1, "recruit 0")]`
     - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transferred(M0,0,1) -> t2:Transferred(M0,2,1)`
  2. **Route B (lower branch `0 → 2 → 3`):** `[(M0, @1, "recruit 1")]`
     - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transferred(M0,1,1) -> t2:Transferred(M0,3,1)`
  *(Recruiting at `@2` fails because 2 hops require 2 ticks.)*
- **End-State Comparison at `t = 2`:**
  - **`EndStatesObservationallyIdentical = true`**: both end in `M0 = [0, 0, 0, 1]`. No end-state clue at `t = 2` can separate them.
- **Minimal Discriminating Observation:**
  - **`IntermediateStock` at `t = 1`: `M0.c1` (`1` in Route A vs. `0` in Route B)** (equivalently `M0.c2` at `t = 1`: `0` vs. `1`).

## 3. `CODEX-M3` — Hidden-Mechanism Bank Lookup (`Bank-A`..`Bank-E`)
- **Structural Lookup Scores (Query: `LocalRecipe | RecruitableRecipe | RecipeCrossCell | RecipeContracting | RecipeMultiInput`, inferred strictly from `c0:[2,1,0]→[0,0,0], c1:[0,0,0]→[0,0,1]` + 1 recipe batch):**
  - Static flags across the 5 bank machines:
    - `Bank-A`: `LocalRecipe, RecipeContracting, RecipeMultiInput, RecipeCrossCell, RecruitableRecipe` → **M6 Score = 50 (SHORTLISTED — HIGH-RANKING DECOY!)**
    - `Bank-B`: `LocalRecipe, RecipeContracting, RecipeMultiInput, RecipeCrossCell, RecruitableRecipe` → **M6 Score = 50 (SHORTLISTED — TRUE TARGET)**
    - `Bank-C`: `LocalRecipe, RecipeContracting, RecipeCrossCell, RecruitableRecipe` → eliminated by missing `RecipeMultiInput`
    - `Bank-D`: `LocalRecipe, RecipeNeutral, RecipeMultiInput, RecipeCrossCell, RecruitableRecipe` → eliminated by `RecipeNeutral` (`2+1=3 → 3`, not contracting!)
    - `Bank-E`: `OneWayLatch, MultiKindFilter, RecruitableSpare` → eliminated by missing `LocalRecipe`
  - **Before-vs-After Gain:** Pre-M6 lookup (16 flags) returned **4/5** (`Bank-A..D` tied at score 10); Upgraded M6 narrowed **5 → 2** (`Bank-A`, `Bank-B`, tied at score 50).
- **Certified Replay Disambiguation:**
  - `Bank-A` (`R~ 0#0+0#1 -> 1#2`): **Fails** (`Smart = Unresolved`, `BruteExact1Batch = 0`) — firing 1 batch leaves `M0.c0 = [1, 0, 0]`, NOT `[0, 0, 0]`!
  - **`Bank-B` (`R~ 0#0:2+0#1 -> 1#2`): UNIQUE MATCH (`Smart = Certified`, `BruteExact1Batch = 2`)** — 2 valid minimal schedules:
    1. `[(M0, @1, "recruit R0")]` → `t1:Action(M0,0,0) -> t1:Transformed(M0,0,1) -> t2:RecipeHeld(M0,0,0)`
    2. `[(M0, @2, "recruit R0")]` → `t2:Action(M0,0,0) -> t2:Transformed(M0,0,1)`
- **Honest Decoy Note:** `Bank-A` tied `Bank-B` at rank #1 because `VesselSkeletonFlags` tracks coarse contraction + multi-input arity (`≥ 2` terms), not exact stoichiometric coefficients (`1+1→1` vs `2+1→1`). Certified replay cleanly eliminated `Bank-A`.

## 4. `CODEX-M4` — Stress / Expected-Failure Probe (`cut R0`)
- **Smart Planner Verdict:** **FAILED — `Outcome = Unresolved`, `Cause = NoLegalAction`, `ForksUsed = 1`.**
- **Bounded Brute-Force Verdict:** **SUCCEEDED — `Certified`, `minCost = 1`, `3` candidates checked, unique solution:**
  - **`[(M0, @1, "cut R0")]`**
  - `VesselEventPath`: `t1:Action(M0,0,0)` (zero recipe firings in `[1, 2]`, `M0` stays `[1, 0]`).
- **Exact Root-Cause Diagnosis:**
  - The goal is a **negative recipe constraint** (`VesselNot(VesselOccursIn(VesselRecipeFired(0, 0), [1, 2]))`).
  - At baseline, active recipe `R 0 -> 1` fires at tick 1 (`RecipeDetails` has no blocking pressure on `R0`!).
  - In `VesselBinder.AddReadingAnchors`, `VesselRecipeFired` ONLY emits `RecipeBlocked` anchors from `pressure.RecipeDetails` — it **never** emits a "disable/cut active recipe" anchor when wrapped in `VesselNot`, and `EmitRecipeBlocked` has **no `cut R<r>` emitter at all**! Consequently, `VesselPlanner` generates zero candidate bindings and immediately exits at fork 1 with `NoLegalAction`.

## 5. `CODEX-M5` — Event-Path-Only Reconstruction (NO Wiring)
- **Programmatically Decoded Signature (verified in `Decode_CODEX_M5_SignatureBits`):**
  - `Flags (0x1EC64)`: `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe, RecipeExpanding`.
  - `Motifs`: `Carried ≺ ThresholdCrossed`, `Carried ≺ Transformed`, `Occluded ≺ ThresholdCrossed`, `Occluded ≺ Transformed`, `Entry/Exit/FlowAccepted/Filled ≺ {ThresholdCrossed, Transformed}`.
  - `RevealedMotifs (0x400367)`: `RevealedObserved`, `Entry/Exit/FlowAccepted/ThresholdCrossed/Filled/Carried/Occluded ≺ Revealed` (note: `Transformed` occurs at the **same tick `t = 2`** as `ViewRestored`, so neither `Transformed ≺ Revealed` nor `Revealed ≺ Transformed` is set!).
- **Decoded Step-by-Step Causal Sequence (`T = 3`):**
  1. `t = 0`: `Occluded(M1, K0, gate 0)` — Observer `M1`'s socket `K0` starts screened (`word = 15 = AllMask`). `M0` totals: `c0 = 1, c1 = 0, c2 = 1`.
  2. `t = 1`: `Action(M0, ord 0)` → `Carried(M0, parcel #28, dst c1)` — A single actuation moves tracked carrier `#28` (carrying hold `c2`) from `c0` (`1→0`) into `c1` (`0→1`).
  3. `t = 2`: `Transformed(M0, R0, 1 batch)` AND `ViewRestored(M1, K0)` — Inside `c1`, an expanding recipe `R0` fires 1 batch, increasing `c2` from `1 → 2` (net `+1` expansion!), and in the same tick `M1`'s view gate opens (`ViewRestored`), reading `M1.K0 = 8 (+)`. (Because `M1` took NO action, `M1`'s view gate opened automatically as a consequence of `M0`'s state change — e.g., `#28` entering `c1` flipped a shared/exported gauge or `M1` observed via proxy/socket!)
  4. `t = 3`: `RecipeHeld(M0, R0, 0 = InputShort)` — Raw reactant inside `c2` is now exhausted (`0` remaining), so `R0` holds on `InputShort`.
- **Plausible Real-World Story Hypothesis:**
  - *Moving a sealed sample vial (`#28`, holding 1 unit of liquid/unexpanded sample in `c2`) into an illuminated freezer / microwave / incubator chamber (`c1`):* while outside the chamber (`c0`), the chamber's sensor/camera (`M1.K0`) is gated off (occluded/standby). Sliding vial `#28` into `c1` at `t = 1` activates both the expanding phase-change/reaction (`1 → 2` units in `c2` at `t = 2`, e.g., water freezing to ice or popcorn/yeast expanding) and un-screens the chamber sensor (`ViewRestored` at `t = 2`), which reports `+` (`8`) once the sample is inside/converted; by `t = 3`, all raw reactant is spent (`InputShort`).
- **Fundamentally Unknowable Without the Wiring:**
  - Exact capacity of `c2` (must be `≥ 2`, since `c2` reaches `2` without `RoomShort`, and `c0`/`c1` caps `≥ 1`).
  - Exact number of kinds `K` (`≥ 2`) and exact stoichiometric species consumed vs. produced (only net `+1` from `1 → 2` in 1 batch is forced).
  - What exact condition `M1.K0`'s view gate reads (e.g., proxy to `M0.c1`, exported `L in 2 1`, or a threshold on `c2`) and which specific landmark `M1.K0` observes (`L in 2 1` vs. `n2#1 > 0` vs. a constant beacon).
  - Whether `M0` or `M1` has other unrecruited spare pipes/recipes that were never triggered.

---

# Part II — CLAUDE Blind Mystery Pack (`CLAUDE-M1` .. `CLAUDE-M5`)

## 6. `CLAUDE-M1` — Many-Endings World (5 Reachable Endings → Branch Deduction)
- **All 5 Distinct Reachable Endings at `t = 6`** (verified for both `depth ≤ 2, tick=1` AND `depth ≤ 3, grid={1,2}` — no 6th ending exists):
  1. **Stay in `c0` (unconverted):** `#5 @ c0`, `c4 = [1, 0]` (e.g., `[]`)
  2. **Move to `c3` (unconverted):** `#5 @ c3`, `c4 = [1, 0]` (e.g., `[1:0:recruit 3]`)
  3. **Direct to `c2` (unconverted):** `#5 @ c2`, `c4 = [1, 0]` (e.g., `[1:0:recruit 1]`)
  4. **Stay in `c1` (converted):** `#5 @ c1`, `c4 = [0, 1]` (e.g., `[1:0:recruit 0]`)
  5. **Via `c1` to `c2` (converted AND `c1` empty!):** `#5 @ c2`, `c4 = [0, 1]` (via `recruit 0` + `recruit 2`)
- **Reconstructed Minimal `Live` Actions (`M0.c1 = 0` and `M0.c4#1 ≥ 1` at `t = 6`):**
  - Both Smart Planner (`Certified`, cost 2, 31 forks) and Bounded Brute-Force (`minCost = 2`, 30 tick-placement variants out of 241 checked) prove **every minimal solution MUST recruit pipe 0 (`0-1`) and pipe 2 (`1-2`)**!
  - Earliest minimal schedule: **`[(M0, @1, "recruit 0"), (M0, @1, "recruit 2")]`** (valid for any `t0 ∈ [1..5]` and `t2 ∈ [1..6]` with `t2` allowing `#5` to be in `c1` at the start of at least one tick before `t = 6` — specifically `t0 ≤ 5` and `t2 ≤ 6`, where even `t0 = t2 = 1` works because `P2` sees empty `c1` at `t = 1`, `#5` arrives in `c1` at end of `t = 1`, and at `t = 2` tick-start `L0 = +` lets `R0` fire in the same tick `P2` carries `#5` out to `c2`!).
- **Chronological `VesselEventPath` (earliest `@1, @1`):**
  `t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Carried(M0,5,1) -> t2:Carried(M0,5,2) -> t2:Transformed(M0,0,1)`
- **Uniqueness Proof & Deduced Side-Effects:**
  - `c4#1 ≥ 1` requires `R0` to fire, which requires `L0 = L in 4 1` (`+`) at some tick-start `≤ 6` → `#5` **must** enter `c1` via `P0` (`recruit 0`) at `t ≤ 5`.
  - Once in `c1`, the ONLY outgoing pipe from `c1` is `P2: 1-2` (`recruit 2`), which is strictly required to make `M0.c1 = 0` by `t = 6`.
  - Therefore **no other minimal action set** can satisfy both clues, and `#5` necessarily ends in **`M0.c2`** with `c4 = [0, 1]`.

## 7. `CLAUDE-M2` — Ambiguous Mystery (2-Hop vs. 3-Hop Identical End States)
- **All Minimal Stories (`M0.c4 ≥ 1` at `t = 5`, cost = 1):**
  Both Smart Planner (`Certified`, 39 forks, returning both routes) and Bounded Brute-Force (11 checks) find **2 genuinely distinct spatial routes** (7 total minimal 1-edit schedules across `t = 1..5`):
  1. **Short Route A (`0 → 1 → 4`, 2 hops):** `[(M0, @t, "recruit 0")]` for `t ∈ {1, 2, 3, 4}`
     - Earliest `@1` `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transferred(M0,0,1) -> t2:Transferred(M0,2,1)`
  2. **Long Route B (`0 → 2 → 3 → 4`, 3 hops):** `[(M0, @t, "recruit 1")]` for `t ∈ {1, 2, 3}`
     - Earliest `@1` `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transferred(M0,1,1) -> t2:Transferred(M0,3,1) -> t3:Transferred(M0,4,1)`
- **End-State Comparison at `t = 5`:**
  - **`EndStatesObservationallyIdentical = true`**: every single one of the 7 schedules ends at `M0 = [0, 0, 0, 0, 1]`. No end-state observation at `t = 5` can distinguish them!
- **Minimal Discriminating Observation:**
  - Between the canonical `@1` pair (`recruit 0 @1` vs `recruit 1 @1`): **`M0.c1` at `t = 1`** (`1` on Route A vs `0` on Route B) — or `M0.c4` at `t = 2` (`1` on Route A vs `0` on Route B, since Route A arrives in 2 ticks while Route B takes 3!).
  - Across arbitrary start ticks `t ∈ [1..4]`, observing `c1` (only ever visited by Route A) or `c2`/`c3` (only ever visited by Route B) at the active transit tick separates them — note that if the start tick itself is unknown, a single cell at a single tick (e.g., `M0.c1` at `t = 1`) only distinguishes `recruit 0 @1` from all other schedules, whereas `M0.c4` at `t = 2` uniquely confirms `recruit 0 @1`!

## 8. `CLAUDE-M3` — Hidden-Mechanism Bank Lookup (`Bank-A`..`Bank-E`)
- **Structural Lookup Ranking (Upgraded M6 `VesselSkeletonSignature`):**
  - `Bank-A`: **Score = 130 (Rank #1 — EXACT MATCH)** — `OneWayLatch, CatalystGate, ThresholdGauge, RecruitableSpare, SignalSocket, ViewGate, LocalRecipe, RecipeNeutral` + `Occluded ≺ Transformed` + `Transformed ≺ Transformed` + `Revealed ≺ Transformed` + `Occluded ≺ Revealed`.
  - `Bank-B`: **Score = 130 (Tied Rank #1 — HIGH-RANKING DECOY!)** — **identical** static flags, motifs, and reveal motifs!
  - `Bank-C`: Eliminated (missing `ViewGate`, `SignalSocket`, `CatalystGate`; has extra `RideAlongCarrier`, `OrderedIndividuals`).
  - `Bank-D`: Eliminated (only `OneWayLatch, RecruitableSpare`).
  - `Bank-E`: Eliminated (missing `LocalRecipe`, `ViewGate`, `RecipeNeutral`).
- **Certified Exhaustive Replay (`depth ≤ 2`, grid `{1..5}` across shortlisted `Bank-A` and `Bank-B`):**
  - **UNIQUE EXACT MATCH: `Bank-A`** under secret schedule **`[(M0, @1, "recruit 0"), (M0, @2, "recruit 1")]`**:
    - `t = 0`: `M0` totals `[3, 0, 0]`, `M1.K0` `Occluded@0` (because `c3 = 0`).
    - `t = 1` (`recruit 0`): `P0` moves 1 unit `#0` from `c0 → c1` (`Transferred@1`).
    - `t = 2` (`recruit 1`): `R0` (`1#0 → 1#1 ?L0:+ ?L1:0`) converts the first unit in `c1` to `#1` (`Transformed@2`), `P0` moves the 2nd unit `#0` into `c1` (`Transferred@2`), AND `P1` moves `c2 → c3` (`Transferred@2`), flipping `L1` to `+` and opening `M1.K0` (`ViewRestored@2`, reading `L2 = +`)!
    - `t = 3`: Because `L1` is now `+`, `Bank-A`'s `?L1:0` gate **cleanly closes `R0`** (`GateClosed` — emits NO `RecipeHeld`), while `R1` (`1#0 → 1#2 ?L1:+`) converts the 2nd unit to `#2` (`Transformed@3`)!
    - `t = 4..5`: `R1` holds on `InputShort` (`RecipeHeld@4`, `RecipeHeld@5`). Final `M0` per-kind totals = **`[1, 1, 1]`** (`c3 = [1,0,0]`, `c1 = [0,1,1]`), matching every single flag, motif, reveal motif, and event row!
  - **Why High-Ranking Decoy `Bank-B` Fails Replay:** Under the exact same schedule, `Bank-B` ALSO reaches totals `[1, 1, 1]`, **BUT** because `Bank-B`'s `R0` lacks the `?L1:0` mutual-exclusion gate, `R0` remains open at `t = 3`, contests the single `#0` with `R1`, and emits an extra **`RecipeHeld@3(M0, R0, InputShort)`** (`... Transformed@3 RecipeHeld@3 RecipeHeld@4 RecipeHeld@5`), contradicting the observed event sequence!
- **Reconstructed Story:** *Two-stage darkroom / chemical processing with a mid-batch door opening:* raw batch item 1 enters the dark chamber at `t = 1` and processes cleanly into `#1` at `t = 2`; at `t = 2`, item 2 enters just as the door/light opens (`c2 → c3`, restoring the observer's view `ViewRestored@2`), which shuts off the dark-only process (`?L1:0`) and diverts item 2 into the light-exposed product `#2` at `t = 3`, leaving 1 unconsumed latch unit `#0` + 1 clean `#1` + 1 exposed `#2` (`[1, 1, 1]`).

## 9. `CLAUDE-M4` — Stress / Expected-Failure Probe (Dual-Cause Screened View + Gated Recipe)
- **Smart Planner Verdict:** **FAILED — `Outcome = Unresolved`, `Cause = DepthExceeded`, `ForksUsed = 16`.**
- **Bounded Brute-Force Verdict:** **SUCCEEDED — `Certified`, `minCost = 2`, `20` minimal schedules** out of 36 checked:
  - Every minimal story pairs **`recruit 0`** (move carrier `#6` into `c1` so `R0: 2#0 → 2#1 ?L0:+` fires) at `t0 ∈ {1..4}` with **`recruit 1`** (move `c3 → c4` to unocclude `M1.K0`) at `t1 ∈ {1..5}`!
  - Earliest minimal story: **`[(M0, @1, "recruit 0"), (M0, @1, "recruit 1")]`**
    - `VesselEventPath`: `t0:Occluded(M1,0,0) -> t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Carried(M0,6,1) -> t1:Transferred(M0,1,1) -> t1:ViewRestored(M1,0,0) -> t2:Transformed(M0,0,1) -> t3:RecipeHeld(M0,0,0) -> t4:RecipeHeld(M0,0,0) -> t5:RecipeHeld(M0,0,0)`.
- **Exact Root-Cause Diagnosis from the Planner Trace:**
  ```text
  Trace[0] edits=[]                              verdict=Unresolved (M1.K0 occluded)
  Trace[1] edits=[0@1:recruit 1]                 verdict=NotReached (unoccluded, reads 0 != +)
  Trace[3] edits=[0@1:recruit 1;0@2:recruit 1]   verdict=NotReached
  Trace[4] edits=[0@1:recruit 1;0@4:recruit 1]   verdict=NotReached
  Trace[7] edits=[0@1:recruit 1;0@2:recruit 1;0@4:recruit 1] verdict=NotReached -> DepthExceeded!
  ```
  Two compounding bugs in `VesselBinder` cause this exact failure:
  1. **Recipe-blind `CellInflow`:** After `0@1:recruit 1` opens `M1.K0`, `VesselBinder` (via M6 Upgrade #3) follows `M1.K0` → `M0.Port[0]` → `M0.L2 (L n2#1 0)` → `CellInflow(M0, c2)`. Because `EmitCellInflow` scans **only `m.Pipes`** and never inspects local recipes (`R 2#0 → 2#1 ?L0:+`), it **never** proposes `recruit 0` (verified: `recruit 0` appears in 0 trace nodes!).
  2. **Redundant `ViewOccluded` re-emission:** Even after `0@1:recruit 1` has already unoccluded `M1.K0` (`verdict = NotReached`, not `Unresolved`), `AddReadingAnchors` still emits `ViewOccluded` unconditionally on `VesselSocketWordIn`, and `ActuatePipe` checks `postZeroMachines` (where `pipe 1` was inactive at `@0`) rather than the live path's timed edits — causing `VesselPlanner` to spin on duplicate `recruit 1` edits at ticks 2, 4, 5 until hitting **`DepthExceeded`**!

## 10. `CLAUDE-M5` — Event-Path-Only Reconstruction (NO Wiring)
- **Exact Conservation & Causal Deduction from the Evidence:**
  - `M0` bounded totals drop from `[3, 0]` (`t = 0`) to `[0, 0]` (`t = 9`), with `ExteriorSink` in `Flags` and **only 1 actuation** (`Action@1(m0,0,0)`).
  - **Step 1 — Feed (`t = 1..3`):** `Action@1` recruits feed pipe `P0`, transferring `1` unit/tick of kind `#0` at `t = 1, 2, 3` (`Transferred@1(m0,0,1)`, `Transferred@2(m0,0,1)`, `Transferred@3(m0,0,1)` = **3 units total**, exhausting all 3 units of `#0`!).
  - **Step 2 — Expanding Cross-Cell Conversion (`t = 2..4`):** Starting 1 tick after the first unit arrives, expanding cross-cell recipe `R0` fires **3 batches** (`Transformed@2`, `Transformed@3`, `Transformed@4`, 1 batch/tick), converting each `#0` into **exactly `2` units of `#1`** in another cell!
    - *Proof of exact `1 → 2` ratio:* All 3 units of `#0` are consumed, `M0` ends at `[0, 0]`, and drain pipe `P1` emits **6 single-unit transfers** to the exterior sink (`Transferred(m0,1,1)` at `t = 3, 4, 5, 6, 7, 8`)! `6 outputs / 3 firings = 2` units per batch!
  - **Step 3 — Temporary Epistemic Occlusion & Clearing (`t = 2..8`):**
    - At `t = 2` (the exact tick `R0` first produces `#1` into the output cell!), **`Occluded@2(m1,0,0)`** triggers: the accumulating output (`#1`) screens observer `M1.K0` (note `M1` owns no stock of its own, so `M1`'s view gate reads `M0`'s state via proxy or socket!).
    - From `t = 3..7`, `P1` vents 1 unit/tick to the exterior sink `*`, while the output cell still holds `≥ 1` unit of `#1` (keeping `M1.K0` occluded!).
    - At `t = 8`, `P1` vents the **6th and final unit** of `#1` out to `*` (`M0` reaches `[0, 0]`), and in that exact tick **`ViewRestored@8(m1,0,0)`** fires — visibility returns as soon as the chamber clears!
    - *(Why `Reveal motifs` shows "a reveal occurred" only: the last `Transformed` onset was at `t = 4`, `Occluded` onset at `t = 2`, and `ViewRestored` occurs at `t = 8` — a gap of `4 > lag 3`, so no earlier onset falls within the lag-3 window before `t = 8`, and no event occurs after `t = 8`!)*
- **Concrete Real-World Story Hypothesis:**
  - *Venting smoke/steam/foam from an automated boiler or chemical reaction chamber obscuring a camera/window:* Opening one feed valve (`P0` at `t = 1`) feeds 3 doses of fuel/water into a hot burner/reaction chamber over `t = 1..3`. Each dose flashes into 2 units of dense steam/smoke (`R0: 1 → 2`, `t = 2..4`), immediately fogging/blinding an exterior observation camera (`M1.K0`, `Occluded@2`). An always-open exhaust stack (`P1` to `ExteriorSink`) vents 1 unit of steam/smoke per tick over `t = 3..8`; once the 6th and final unit clears at `t = 8`, the camera's view is restored (`ViewRestored@8`).
- **Fundamentally Unknowable Without the Wiring:**
  - Exact capacity of the intermediate reaction cell (`≥ 1`) and the smoke/output cell (must be `≥ 4`, since peak occupancy at `t = 4` is `2 + 2 - 1 + 2 - 1 = 4`, though could be `4`, `6`, `9`, etc.).
  - Exact signal `M1.K0` is watching when unoccluded (and its final word at `t = 9`), since `M1`'s socket word is not included in the summary.
  - How `M1`'s view gate is wired to `M0` (via a cell proxy `C 0.x` vs. an exported landmark socket `K 0.y`), and whether `R0` is gated on a landmark (`ThresholdGauge`) or ungated (though `Transformed@2` 1 tick after `Transferred@1` strongly suggests a tick-start landmark gate on the feed destination!).
  - Whether `M0` has additional unused kinds or dormant mechanisms that never actuated.

---

# Part III — What's Missing / Lookup & Solver Lessons Learned

Across all 10 unseen peer mysteries plus our own Phase 1 stress probes, **four crisp, actionable architectural lessons** emerged with 100% empirical clarity:

1. **Three Missing `VesselBinder` Anchor Families (Exposed by `CODEX-M4`, `CLAUDE-M4`, and `AGY-M4`):**
   - **Negative Recipe Anchors (`CODEX-M4`):** `VesselNot(VesselOccursIn(VesselRecipeFired))` needs a `cut R<r>` anchor (currently `VesselBinder` has zero `cut R` emission → fails at fork 1 with `NoLegalAction`).
   - **Recipe-Mediated Stock / Room Anchors (`CLAUDE-M4`, `AGY-M4`, `PartA6a/b`):** `EmitCellInflow`, `EmitCellOutflow`, and `EmitRecipeBlocked(RoomShort / InputShort)` currently scan **only `m.Pipes`** and completely ignore `m.Recipes`! Extending them to inspect local recipes producing/consuming `(cell, kind)` (and back-chaining into their gates, like `L in` carrier moves!) fixes `CLAUDE-M4`, `AGY-M4`, and `PartA6a/b` in one unified upgrade!
   - **Stale `ViewOccluded` Suppression (`CLAUDE-M4`):** `AddReadingAnchors` should only emit `ViewOccluded` for `VesselSocketWordIn` when the socket is **actually occluded** on the current certificate's trace, and `ActuatePipe` should check live active state after timed edits (preventing duplicate `0@1:recruit 1; 0@2:recruit 1...` `DepthExceeded` loops).
2. **Upgraded M6 Lookup Is a Huge Real Filter — Yet Decoy Ties Confirm Replay Must Remain Sole Judge:**
   - On `CODEX-M3`, upgraded M6 recipe-shape flags cut 4/5 → 2/5, leaving `Bank-A` (`1+1→1`) tied with `Bank-B` (`2+1→1`).
   - On `CLAUDE-M3`, upgraded M6 flags + `RevealedMotifs` cut 5/5 → 2/5 (`Bank-A` & `Bank-B` tied at score 130), and **only certified replay** separated `Bank-A` from `Bank-B` via the absent `RecipeHeld@3` pressure event!
   - *Takeaway:* Lookup shines at pruning 60–90% of a structural bank without English, while exact gate mutual-exclusion and exact stoichiometric coefficients belong in replay, not flag bloat.
3. **Observational Indistinguishability & Lag Horizon Limits (`CODEX-M2`, `CLAUDE-M2`, `CLAUDE-M5`):**
   - Both `CODEX-M2` and `CLAUDE-M2` confirm that pure end-state forensic clues hit a hard ceiling whenever distinct transit paths drain their intermediate buffers before `t = T` — discriminating clues must natively support intermediate-tick witnesses.
   - `CLAUDE-M5` exposes a subtle `RevealedMotifs` lag edge: when a slow drain takes `4` ticks (`t = 4 → t = 8`) to clear smoke, `Transformed ≺ Revealed` falls outside `DefaultLag = 3`, dropping to "a reveal occurred only". Supporting multi-scale lag or an unbounded "ever-before-revealed" summary bit could enrich long-drain narrative decoding.
4. **Event-Path Expressiveness (`CODEX-M5`, `CLAUDE-M5`):**
   - The upgraded `Transferred` and `ViewRestored` steps made **both** wiring-free `M5` decodes dramatically more solvable — on `CLAUDE-M5`, counting `Transferred(m0,0,1)` × 3 vs `Transferred(m0,1,1)` × 6 proved the exact `1 → 2` expansion ratio mathematically without ever seeing a line of Vessel code!
