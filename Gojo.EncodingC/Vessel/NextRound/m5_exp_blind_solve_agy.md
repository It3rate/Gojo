# Milestone 5 Phase 2 — True Blind Evaluation (`AGY`)

Live execution and verification of all **8 unseen peer blind puzzles** (`CODEX-1`..`CODEX-4` from [m5_exp_blind_pack_codex.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_pack_codex.md) and `CLAUDE-1`..`CLAUDE-4` from [m5_exp_blind_pack_claude.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_pack_claude.md)) on untouched Core `VESSEL-5` (`e35e6a26`).

Every diff, certificate, event path, barrier witness, and skeleton signature below is machine-verified by the 8 xUnit tests in [VesselM5BlindEvalTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM5BlindEvalTests.cs) using [VesselStateDiffExplorer.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselStateDiffExplorer.cs), `VesselPlanner.Plan`, `VesselCertify.Path`, `VesselEventPath.FromCertificate`, and `VesselSkeleton.Extract`.

---

## Summary Table (All 8 Unseen Puzzles)

| Puzzle | Type | Verdict (`Live`) | Distinct Minimal Stories | Key Verified Finding / Barrier |
|---|---|---|---|---|
| `CODEX-1` | Start→Goal (1-step) | **Certified** (cost 1, 2 forks) | **1** (`recruit R0 @1`) | 2-to-1 stoichiometric synthesis (`2#0 + 1#1 → 1#2`), `X[0] = 1` |
| `CODEX-2` | Multi-Path Start→Goal | **Certified** (cost 1, 13 forks) | **2** (`recruit 0 @1` vs `recruit 1 @1`) | Two spatial carrier bypass routes (`c0→c1→c3` vs `c0→c2→c3`) |
| `CODEX-3` | Blind Mechanism Decode | **Executed** (`M1 @2 recruit 0`) | Decode | Carrier enters screened chamber (`K0` occludes), then expands (`1#0 → 2#1`) |
| `CODEX-4` | Impossibility Trap | **Unresolved (`NoLegalAction`)** | **0** | `CarrierErasureHeld` (carrier `#75` with hold `c2` blocked from Bag `c1`) |
| `CLAUDE-1` | Start→Goal (1-step) | **Certified** (cost 1, 2 forks) | **1** (`recruit 0 @1..4`, earliest `@1`) | Moving carrier `#4` into `c1` opens chained view gate `K1 ?K0:+` |
| `CLAUDE-2` | Multi-Step + Multi-Path | **Certified** (cost 2, 7 forks) | **2** (`recruit 1+0` vs `recruit 2+0`) | 1-step `recruit 0` stalls (`BlockedByRoom`); must evict `#5` into `c2` or `c3` first |
| `CLAUDE-3` | Blind Mechanism Decode | **Executed** (`(0,@1)` + `(1,@5)`) | Decode | Covered chamber converts cargo (`2#0 → 2#1`) while hidden; observer opens screen at `t=5` |
| `CLAUDE-4` | Impossibility Trap | **Unresolved (`NoLegalAction`)** | **0** | `CarrierErasureHeld` (carrier `#2` with hold `c2` blocked from Bag `c1`) |

---

## 1. `CODEX-1` — Start → Goal (1-Step Local Recipe Actuation)

- **Puzzle Type:** Start → Goal (1-step, `Live`, `T = 1`).
- **Computed Start → Goal Diff (`HasGap = true`):**
  - `StockDeltas`:
    - `M0.c0#0`: `start = 2`, `baseEnd = 2`, target `[0, 0]`, `dBase = -2` (unmet)
    - `M0.c0#1`: `start = 1`, `baseEnd = 1`, target `[0, 0]`, `dBase = -1` (unmet)
    - `M0.c1#2`: `start = 0`, `baseEnd = 0`, target `[1, 1]`, `dBase = +1` (unmet)
    - `M0.c0#2`, `M0.c1#0`, `M0.c1#1`: already `0` (met)
  - `KindTransformsNeeded`: `M0.c1#2` missing `1`, `CandidateRecipes = [0]`, `HasPipeSupplyForKind = false`.
  - `RecipeChanges`: `(M0, R0)` `BaselineFired = false`, `WantFired = true`.
- **Engine-Verified Solution:**
  - `Outcome = Certified`, `ForksUsed = 2`, `MinimalityUnproved = false`, `CallerUntouched = true`.
  - **Distinct minimal stories:** **1** — `[(M0, @1, "recruit R0")]` (edit count = 1, non-fiat actuation).
  - Certified end state at `t = 1`: `M0.c0 = [0, 0, 0]`, `M0.c1 = [0, 0, 1]`, `X[0] = 1`.
  - Certified `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transformed(M0,0,1)`.
  - `VesselSkeletonSignature` (certified run): `Flags = LocalRecipe`, `Motifs = (none)` (horizon is 1 tick).
  - *Note:* Also verified with stock-only targets (omitting explicit `VesselRecipeTarget`): `KindTransformsNeeded` lowered automatically to `RecipeFired(0,0)` and found the exact same `(M0, @1, "recruit R0")` path.
- **Solver Friction / Blind Spot:**
  - `VesselGoalTarget`'s `VesselRecipeTarget` currently expresses `WantFired` (`Batches > 0`), not an exact cumulative firing-count equality (`X[0] == 1`). Here reagent stock `[2, 1, 0]` physically bounds `R0` to at most 1 batch so `Batches > 0` guarantees `X[0] = 1`, and we asserted `X[0] == 1` directly on the certified trace; adding an optional `ExactBatches` / `MinBatches`/`MaxBatches` field to `VesselRecipeTarget` is a clean Phase 3 improvement.

---

## 2. `CODEX-2` — Multi-Path Start → Goal (Two Carrier Detours)

- **Puzzle Type:** Multi-Path Start → Goal (`Live`, `T = 2`).
- **Computed Start → Goal Diff (`HasGap = true`):**
  - `RegionChanges`: `M0.c4` inside `M0.c3` — `StartInside = false`, `BaselineEndInside = false`, `WantInside = true` (unmet).
  - `StockDeltas`: `M0.c4#*` — `start = 2`, `baseEnd = 2`, target `[2, 2]` (already met; cargo rides untouched).
- **Engine-Verified Solutions:**
  - `Outcome = Certified`, `ForksUsed = 13`, `MinimalityUnproved = false`, `CallerUntouched = true`.
  - **Distinct minimal stories:** **2** (both edit count = 1, both non-fiat actuations):
    1. **Route A (via `c1`):** `[(M0, @1, "recruit 0")]`
       - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Carried(M0,63,1) -> t2:Carried(M0,63,3)`
    2. **Route B (via `c2`):** `[(M0, @1, "recruit 1")]`
       - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Carried(M0,63,2) -> t2:Carried(M0,63,3)`
  - Neither pipe can be recruited at `@2` (2 hops `0→{1,2}→3` require 2 ticks).
  - `VesselSkeletonSignature` (identical on both certified runs):
    - `Flags = BoundaryEnclosure | BypassRoute | OneWayLatch | OrderedIndividuals | RecruitableSpare | RideAlongCarrier`
    - Key motifs: `Carried ≺ Entry`, `Carried ≺ Exit`, `Carried ≺ FlowAccepted`, `Carried ≺ ThresholdCrossed`, `Carried ≺ Filled`, `TendencyBlocked ≺ Entry` (the unrecruited alternate branch stays `SpareInactive`).
- **Solver Friction / Blind Spot:** None — solved cleanly in 13 forks with both minimal stories enumerated automatically.

---

## 3. `CODEX-3` — Blind Mechanism Decode

- **Puzzle Type:** Blind Mechanism Decode (`T = 4`, schedule `[(M1, @2, "recruit 0")]`).
- **Observed Chronological `VesselEventPath` & State Trace:**
  - `VesselEventPath`: `t2:Action(M1,0,0) -> t2:Carried(M1,84,1) -> t2:Occluded(M1,0,0) -> t3:Transformed(M1,0,1) -> t4:RecipeHeld(M1,0,0)` (`RecipeHeld` reason `0 = InputShort`, raw `#0` exhausted).
  - Tick-by-tick state:
    - `t = 0, 1`: Carrier `#84` sits outside in `M1.c0` (`c2 = [1, 0] ^84`); `L0 = -` (word `2`). Because `M1.K0` is gated on `?L0:-`, `M1.K0` is **unoccluded** and reads `M0.L0 = +` (`8`). `R0` is `GateClosed`.
    - `t = 2` (`M1 @2 recruit 0`): Carrier `#84` is **carried** into `M1.c1` (`L0` flips to `+`, word `8`). That same flip immediately **occludes** `M1.K0` (`K0 = 15 = AllMask`, `IsSocketOccluded(0) = true`). `R0` reads tick-start `L0 = -`, so it waits until `t = 3`.
    - `t = 3`: Tick-start `L0 = +` enables expanding recipe `R0: 2#0 -> 2#1:2 ?L0:+`, converting `1` unit of `#0` into `2` units of `#1` (`c2` becomes `[0, 2]`, `X[0] = 1`). `M1.K0` stays occluded.
    - `t = 4`: Steady state (`c2 = [0, 2]`, `R0` held by `InputShort`, `M1.K0` remains occluded).
- **Extracted `VesselSkeletonSignature`:**
  - `Flags = OneWayLatch | OrderedIndividuals | ThresholdGauge | RecruitableSpare | SignalSocket | RideAlongCarrier | ViewGate | LocalRecipe`
  - Key Motifs: `Carried ≺ Transformed`, `Occluded ≺ Transformed`, `Entry ≺ Transformed`, `TendencyBlocked ≺ Carried`, `TendencyBlocked ≺ Occluded`, `TendencyBlocked ≺ Transformed`.
- **Nearest Cross-Domain Analogue (Phase 1 Library):** **`FreezerJar`** — the sole entry in our 14-machine Phase 1 library combining all three V5 flags (`RideAlongCarrier | ViewGate | LocalRecipe`) with `Carried ≺ Transformed` (and expanding `1#0 → 2#1` stoichiometry inside a carried hold!). Unlike `FreezerJar` (where capacity `3` vs `3,0` water causes `RoomShort` and cracks the jar), `CODEX-3`'s hold starts at `1,0` inside capacity `3`, so expansion to `0,2` succeeds cleanly without rupturing.
- **Plain-English Mechanism Hypothesis:**
  - **Putting a sealed vessel / cargo carrier into a shielded, transformative chamber that cuts off outside contact (e.g., placing a water bottle with headspace into a closed freezer / moving a dough pan into an opaque oven / driving a delivery van or probe into a Faraday-shielded cold chamber or underground tunnel):**
    - While outside (`M1.c0`), the carrier/operator maintains line-of-sight / radio reception to the external beacon (`M0.L0` via `K0 ?L0:-`).
    - Moving carrier `#84` into the enclosed chamber (`M1.c1`) simultaneously **severs external visibility/reception** (`K0` becomes occluded as `L0` flips `- → +`) and **triggers an irreversible expanding physical transformation** inside its carried interior (`1` unit of liquid/unexpanded stock expands into `2` units of ice/risen stock in `c2`, with room to spare in capacity `3`).
- **Solver Friction / Blind Spot:** None.

---

## 4. `CODEX-4` — Impossibility Trap (`CarrierErasureHeld`)

- **Puzzle Type:** Honest Impossibility / Physical Trap (`Live`, `T = 2`).
- **Computed Start → Goal Diff (`HasGap = true`):**
  - `RegionChanges`: `M0.c2` inside `M0.c1` — `StartInside = false`, `BaselineEndInside = false`, `WantInside = true` (unmet).
  - `StockDeltas`: `M0.c2#*` — `start = 1`, `baseEnd = 1`, target `[1, 1]` (met).
- **Engine-Verified Verdict & Physical Obstruction:**
  - `Outcome = Unresolved`, `Cause = NoLegalAction`, `ForksUsed = 2`, `MinimalityUnproved = false`, `CallerUntouched = true`, `PlausiblePaths = []`.
  - **Exact Certified Barriers:**
    - `CarrierBarriers`: `(M0, Pipe = 0, BlockingParcelId = 75, Kind = CarrierErasureHeld)`
    - `PipeBarriers`: `(M0, Pipe = 0, Kind = SpareInactive)` (at baseline)
  - **Why no legal `Live` path exists:** Parcel `#75` in FIFO cell `M0.c0` is a **live carrier** owning interior hold `M0.c2` (`^75`). The only mechanism toward `M0.c1` is `P~ 0-1 1`, but `M0.c1` (`C 3 0`) is an **unordered `Bag` cell**. Moving a hold-bearing carrier into a `Bag` cell would erase `#75`'s identity and orphan its hold `M0.c2`, which Core VESSEL-5 unconditionally blocks via `CarrierErasureHeld`. Even recruiting `P~ 0-1 1` produces zero transfers.
  - `VesselSkeletonSignature` (baseline): `Flags = OneWayLatch | OrderedIndividuals | RecruitableSpare | RideAlongCarrier`, `Motifs = (none)`.
- **Solver Friction / Blind Spot:** None — our Phase 1 `ForkCollector` (`IVesselCertificateObserver`) captured `CarrierErasureHeld` directly from the explored `recruit 0` fork even though `BestPartial` was null.

---

## 5. `CLAUDE-1` — Start → Goal (Chained Carrier → Socket → View Gate)

- **Puzzle Type:** Start → Goal (1-step, `Live`, `T = 5`).
- **Computed Start → Goal Diff (`HasGap = true`):**
  - `VisibilityChanges`: `M1.K1` — `StartOccluded = true`, `BaselineEndOccluded = true`, `StartWordMask = 15 (AllMask)`, `BaselineEndWordMask = 15`, `WantWordMask = 8 (+)` (unmet).
- **Engine-Verified Solution:**
  - `Outcome = Certified`, `ForksUsed = 2`, `MinimalityUnproved = false`, `CallerUntouched = true`.
  - **Distinct minimal stories:** **1** — `(M0, recruit 0)` (edit count = 1, non-fiat actuation; `VesselPlanner` returns `[(M0, @1, "recruit 0")]`; live verification across `@1..@5` shows ticks **`@1`, `@2`, `@3`, `@4`** all certify, while **`@5` fails** because `M0.L0 → M1.K0 → M1.K1 ?K0:+` needs 1 tick for `K0 = +` to open `K1`'s view gate!).
  - Certified `VesselEventPath` (for `@1`): `t0:Occluded(M1,1,0) -> t1:Action(M0,0,0) -> t1:Carried(M0,4,1)` (with `M1.K1` unoccluded and reading `+` by tick 2 through tick 5).
  - Plain-English story: Moving carrier `#4` (carrying hold `c2`, e.g., an access badge / keycard / courier) into sensor zone `M0.c1` flips `M0.L0` (`L in 2 1`) to `+`, which propagates to `M1.K0`, opening `M1.K1`'s view gate (`?K0:+`) so `M1` can read `M0.L1` (`+`, stock in `c3`).
  - `VesselSkeletonSignature` (certified run `@1`): `Flags = OneWayLatch | OrderedIndividuals | ThresholdGauge | RecruitableSpare | SignalSocket | RideAlongCarrier | ViewGate`, `Motifs = (none)` (all events occur at tick 1).
- **Solver Friction / Blind Spot (2 Genuine Findings):**
  1. **Cross-Machine Socket-Relay Back-Chaining Worked Out of the Box:** `VesselBinder.GaugeCells` followed `M1.K1 ?K0:+` → `M1.K0` → `M0.Port[0]` → `M0.L0 (L in 2 1)` → carrier `#4` host `M0.c0` → `M0` `recruit 0` in just 2 forks — both when `WantOccluded = false` AND when `WantOccluded = null` (pure `WantWordMask = Plus`).
  2. **Latent Dual-Cause Blind Spot Identified:** In `VesselStateDiffExplorer.Lower`, `VesselWordClause` is currently emitted only when `!isScreened`. On `CLAUDE-1`, `M0.c3` starts at `2` (`L1 = +` already), so un-occluding `K1` suffices. However, if a screened socket's upstream producer were *also* initially silent (`M0.c3 = 0`), omitting `VesselWordClause` would leave `VesselSocketWordIn` emitting only `ViewOccluded` anchors without recruiting the upstream producer after un-occlusion! Emitting `VesselWordClause` unconditionally (or adding producer-side anchors when a screened socket becomes unoccluded with the wrong word) is a high-value M5 refinement.
  3. **Tick-Range Summarization:** `VesselPlanner` returns only the earliest valid tick `@1` (not `@2..@4`) because `VesselBinder` picks canonical `liveTicks`, avoiding combinatorial tick bloat while finding the unique minimal story.

---

## 6. `CLAUDE-2` — Multi-Step + Multi-Path Start → Goal (Evict Blocker Before Moving Carrier)

- **Puzzle Type:** Multi-Step + Multi-Path Start → Goal (`Live`, `T = 5`).
- **Computed Start → Goal Diff (`HasGap = true`):**
  - `RegionChanges`: `M0.c4` inside `M0.c1` — `StartInside = false`, `BaselineEndInside = false`, `WantInside = true` (unmet).
- **Why No Shorter (1-Step) Path Exists:**
  - `M0.c1` (`Cap 1`) is occupied by blocking parcel `#5`!
  - Recruiting only pipe 0 (`recruit 0 @1`) stalls at every tick `t = 1..5` with **`BlockedByRoom`** on pipe 0 (`P0:BlockedByRoom`).
  - Exhaustive live certification of every single 1-step edit `recruit {0,1,2}` at `@1..@5` confirms **0** 1-step solutions exist.
- **Engine-Verified Minimal Solutions (Cost = 2, Both Stories Found Automatically!):**
  - `Outcome = Certified`, `ForksUsed = 7`, `MinimalityUnproved = false`, `CallerUntouched = true`.
  - **Distinct minimal stories:** **2** (both edit count = 2, non-fiat actuations):
    1. **Evict `#5` to Bay `c2`, then park carrier `#7` in `c1`:**
       - `[(M0, @1, "recruit 1"), (M0, @1, "recruit 0")]`
       - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Moved(M0,5,2) -> t2:Carried(M0,7,1)`
    2. **Evict `#5` to Bay `c3`, then park carrier `#7` in `c1`:**
       - `[(M0, @1, "recruit 2"), (M0, @1, "recruit 0")]`
       - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Moved(M0,5,3) -> t2:Carried(M0,7,1)`
  - **Crucial Physical Mechanism:** Why doesn't the still-active exit pipe (`P1: 1-2` or `P2: 1-3`) flush carrier `#7` right out of `c1` at tick 3? Because destination bays `c2` and `c3` have **`Cap 1`**! Once evicted parcel `#5` occupies `c2` (or `c3`), that bay is **full (`1/1`)**, plugging the exit pipe via `BlockedByRoom` (`Carried ≺ TendencyBlocked`) so carrier `#7` stays safely parked inside `c1` through `t = 5`!
  - `VesselSkeletonSignature` (for story 1):
    - `Flags = BoundaryEnclosure | BypassRoute | OneWayLatch | OrderedIndividuals | RecruitableSpare | RideAlongCarrier`
    - Key motifs: `Entry ≺ Carried`, `Exit ≺ Carried`, `TendencyBlocked ≺ Carried`, and `Carried ≺ TendencyBlocked` (`#5` leaves `c1` at tick 1 while `P0` is blocked → `#7` enters `c1` at tick 2 → `P1` is blocked by full `c2` at tick 3!).
- **Solver Friction / Blind Spot:** None! `VesselPlanner` + `VesselBinder` automatically diagnosed `BlockedByRoom` on `c1` after trying `recruit 0`, recruited both vacating pipes `P1` and `P2`, and certified both minimal 2-step stories in just **7 forks**.

---

## 7. `CLAUDE-3` — Blind Mechanism Decode

- **Puzzle Type:** Blind Mechanism Decode (`T = 8`, schedule `[(M0, @1, "recruit 0"), (M1, @5, "recruit 0")]`).
- **Observed Chronological `VesselEventPath` & State Trace:**
  - `VesselEventPath`: `t0:Occluded(M1,0,0) -> t1:Action(M0,0,0) -> t1:Carried(M0,3,1) -> t2:Transformed(M0,0,1) -> t3:Transformed(M0,0,1) -> t4:RecipeHeld(M0,0,0) -> t5:Action(M1,1,0) -> t5:RecipeHeld(M0,0,0) -> t6:RecipeHeld(M0,0,0) -> t7:RecipeHeld(M0,0,0) -> t8:RecipeHeld(M0,0,0)` (`RecipeHeld` reason `0 = InputShort`, raw `#0` exhausted).
  - Tick-by-tick state:
    - `t = 0`: Carrier `#3` in `M0.c0`, interior `c2 = [2, 0] ^3`, `L0 = -` (`2`), `L1 = 0` (`5`, no `#1` yet). `M1.c0 = 1` (screen closed), so `M1.K0 = 15 (AllMask)`, **`occ = true`**.
    - `t = 1` (`M0 @1 recruit 0`): Carrier `#3` is **carried** into `M0.c1` (`L0` flips to `+`). `R0` reads tick-start `L0 = -`, so does not fire yet. `M1` remains occluded.
    - `t = 2`: `R0` (`2#0 -> 2#1 ?L0:+`, width 1) fires 1 batch → `c2 = [1, 1]`, `M0.L1` (`L n2#1 0`) flips to `+` (`8`). `M1` is STILL occluded (`K0 = 15`).
    - `t = 3`: `R0` fires its 2nd batch → `c2 = [0, 2]`, conversion complete (`M0.L1 = +`). `M1` is STILL occluded (`K0 = 15`).
    - **`t = 4` (What `M1` knows at tick 4):** `c2 = [0, 2]` (both units converted), `M0.L1 = +`, **but `M1.K0` is still `Unknown(Occluded)` (`K0 = 15`, `M1.c0 = 1`) — `M1` knows NOTHING yet about whether conversion has occurred!**
    - `t = 5` (`M1 @5 recruit 0`): `M1` drops its screen (`M1.c0: 1 → 0`, `M1.c1: 0 → 1`) → `M1.L0` flips to `0`, opening `M1.K0` (`occ = false`), which now reads **`+` (`8`)**.
    - **`t = 8` (What `M1` knows at tick 8):** `M1.K0` is **unoccluded and reads `+` (`8`)**, so `M1` knows that **`M0.L1 = +`, i.e., `c2` contains at least 1 unit (`> 0`) of transformed kind `#1`** (note the exact epistemic granularity: `L1 = L n2#1 0` is a `> 0` threshold gauge, so `M1` knows transformation happened (`n2#1 >= 1`), not whether 1 or all 2 units converted!).
- **Extracted `VesselSkeletonSignature`:**
  - `Flags = OneWayLatch | OrderedIndividuals | ThresholdGauge | RecruitableSpare | SignalSocket | RideAlongCarrier | ViewGate | LocalRecipe`
  - Key Motifs: `Carried ≺ Transformed`, `Occluded ≺ Transformed`, `Entry ≺ Transformed`, `ThresholdCrossed ≺ Entry`, `Transformed ≺ Entry`, `Transformed ≺ FlowAccepted`, `Transformed ≺ ThresholdCrossed` (notice `Transformed ≺ Entry` cleanly distinguishes `CLAUDE-3` from `CODEX-3`, because `M1` physically lowers its screen *after* transformation completes!).
- **Nearest Cross-Domain Analogue (Phase 1 Library):** **`FreezerJar`** (same 3 V5 flags `RideAlongCarrier | ViewGate | LocalRecipe` + `Carried ≺ Transformed`), and among our own Phase 1 unseen puzzles, structurally isomorphic in key motifs (`Carried ≺ Transformed` + `Transformed ≺ Entry`) to **`AGY-3` (Photographic Darkroom)**!
- **Plain-English Mechanism Hypothesis:**
  - **Cooking / baking / developing / curing a carried batch behind a closed door or lid, then peeking inside later (e.g., putting a tray of two raw pastries into a closed oven — or a pot with a lid onto a burner — baking them one step per tick while the opaque oven door/lid screens the cook, and opening the oven door / lifting the lid at `t = 5` to inspect that baked goods are ready):**
    - `M0` carries container `#3` (holding 2 units of raw `#0`) into the heating/processing chamber `c1` at `t = 1`.
    - Over ticks 2 and 3, `R0` converts 1 unit per tick (`2,0 → 1,1 → 0,2`) while `M1`'s screen/lid (`M1.c0 = 1`) stays shut.
    - At `t = 4`, the batch is already finished, yet `M1` is completely blind (`Unknown(Occluded)`).
    - At `t = 5`, `M1` opens the door/lid (`M1.c0 → c1`), unoccluding `K0`, so by `t = 8` `M1` observes `+` (confirming transformed `#1` is present).
- **Solver Friction / Blind Spot:** None.

---

## 8. `CLAUDE-4` — Impossibility Trap (`CarrierErasureHeld`)

- **Puzzle Type:** Honest Impossibility / Physical Trap (`Live`, `T = 4`).
- **Computed Start → Goal Diff (`HasGap = true`):**
  - `RegionChanges`: `M0.c2` inside `M0.c1` — `StartInside = false`, `BaselineEndInside = false`, `WantInside = true` (unmet).
- **Engine-Verified Verdict & Physical Obstruction:**
  - `Outcome = Unresolved`, `Cause = NoLegalAction`, `ForksUsed = 2`, `MinimalityUnproved = false`, `CallerUntouched = true`, `PlausiblePaths = []`.
  - **Exact Certified Barriers:**
    - `CarrierBarriers`: `(M0, Pipe = 0, BlockingParcelId = 2, Kind = CarrierErasureHeld)`
    - `PipeBarriers`: `(M0, Pipe = 0, Kind = SpareInactive)` (at baseline)
  - **Why no legal `Live` path exists:** Parcel `#2` in FIFO cell `M0.c0` is a **live carrier** owning hold `M0.c2` (`^2`, holding 2 units). Target region `M0.c1` (`C 5 0`) is an **unordered `Bag` cell**. Moving carrier `#2` into `M0.c1` via `P~ 0-1 1` would erase `#2`'s identity and orphan `M0.c2`; Core VESSEL-5's carrier-conservation guard unconditionally holds the transfer with `CarrierErasureHeld`.
  - `VesselSkeletonSignature` (baseline): `Flags = OneWayLatch | OrderedIndividuals | RecruitableSpare | RideAlongCarrier`, `Motifs = (none)`.
- **Solver Friction / Blind Spot:** None — diagnosed cleanly in 2 forks via `ForkCollector`.

---

## 9. Cross-Puzzle Synthesis & High-Value Blind-Test Discoveries

1. **8/8 Clean Live Execution on Untouched Core `V 5`:** Our Phase 1 `VesselStateDiffExplorer` + Core `V 5` planner solved **all 6 Start→Goal / Impossibility puzzles on the very first run** (`CODEX-1` in 2 forks, `CODEX-2` in 13 forks, `CODEX-4` in 2 forks, `CLAUDE-1` in 2 forks, `CLAUDE-2` in 7 forks, `CLAUDE-4` in 2 forks) and decoded both unseen mechanism puzzles (`CODEX-3`, `CLAUDE-3`) with full motif/signature separation.
2. **Remarkable 3-Way Independent Convergence on the `CarrierErasureHeld` Trap:** Independently and blindly, all three models (`CODEX-4`, `CLAUDE-4`, and `AGY-4`) chose Core `V 5`'s **`CarrierErasureHeld`** law (carrier with live hold blocked from entering a `Bag` cell) as their impossibility trap — confirming how clean, subtle, and physically iconic that conservation invariant is.
3. **Motif Discrimination Between `CODEX-3` and `CLAUDE-3`:** Even though `CODEX-3` and `CLAUDE-3` share the **exact same 8 static `VesselSkeletonFlags`**, their 128-bit ordered motif masks cleanly distinguish them: `CODEX-3` has `Occluded ≺ Transformed` with **no** `Transformed ≺ Entry` (sealed-off transformation), whereas `CLAUDE-3` has **`Transformed ≺ Entry`** (post-transformation inspection after opening the screen).
4. **Two Actionable Prototype Improvements Discovered Under Blind Fire:**
   - **Screened-Socket Dual-Cause Lowering (`CLAUDE-1` analysis):** `VesselStateDiffExplorer.Lower` should emit upstream producer anchors even when a socket has `SocketGates`, in case both un-occlusion AND upstream signal activation are required in the same world.
   - **Exact Recipe Batch-Count Targets (`CODEX-1` analysis):** Extend `VesselRecipeTarget` with optional `MinBatches`/`MaxBatches` (reading `X[r]`) alongside `WantFired` so exact cumulative batch counts (`X[0] = 1`) are enforced directly inside the lowered `VesselPhysicalGoal`.
