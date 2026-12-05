# Milestone 5 Phase 1 — Blind Challenge Ground-Truth Key (`AGY`, Private)

All ground-truth results below are machine-verified by unit tests (`BlindPack_AGY1` through `BlindPack_AGY4`) in [VesselM5ExperimentTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs) running `VesselStateDiffExplorer.Solve`, `VesselPlanner.Plan`, `VesselCertify.Path`, `VesselPressureRead.Record`, and `VesselSkeleton.Extract` on untouched Core `VESSEL-5`.

---

## Puzzle `AGY-1` — Sterile Surgical Instrument Delivery (2-Step Ordered Carry + Transform)

### Intended English Story
A sealed surgical instrument tray (carrier `#1`, interior cell `c3`, `K=2`: `#0 = unsterilized`, `#1 = sterile`) starts in the prep bay (`c0`) holding 1 unsterilized instrument (`1,0`). To arrive in the operating room (`c2`) sterilized, it must first be wheeled into the autoclave (`c1`) via dormant pipe `P~ 0-1` (`recruit 0`), spend at least one tick-start frame inside the autoclave so the region-gated sterilization recipe `R0: 3#0 -> 3#1 ?L0:+` fires, and then be wheeled into the operating room via dormant pipe `P~ 1-2` (`recruit 1`).

### Expected Start → Goal State Diff
- `RegionChanges`: `Subject=(M0,c3)` in `Region=(M0,c2)` — `StartInside = false`, `BaselineEndInside = false`, `WantInside = true`.
- `StockDeltas`: `(M0,c3,#1)` — `Start = 0`, `BaselineEnd = 0`, `TargetMin = 1`, `DeltaFromBaseline = +1`.
- `KindTransformsNeeded`: `(M0,c3,#1)` missing `1`, `CandidateRecipes = [0]`, `HasPipeSupplyForKind = false`.

### Verified Minimal Certified Path (`Live`, Cost = 2)
- Outcome: `Certified` (2 non-fiat actuations, e.g., `(M0, @1, "recruit 0")` + `(M0, @2, "recruit 1")` or `@3`; note `recruit 0` must occur strictly before `recruit 1`, or at `@1` with `recruit 1 @2` where tick 2's tick-start frame sees `L0 = +` so `R0` fires in the same tick the tray exits to `c2`).
- Certified `VesselEventPath` sequence: `Action -> Carried (parcel #1 -> c1) -> Transformed (R0, 1 batch)` + `Carried (parcel #1 -> c2)`.
- End state at `t = 5`: carrier `#1` in `c2`, `c3` vector = `[0, 1]` (1 sterile instrument).

### Expected `VesselSkeletonSignature`
- **Exact Static Flags:** `BoundaryEnclosure | OneWayLatch | OrderedIndividuals | RecruitableSpare | RideAlongCarrier | LocalRecipe`
- **Baseline Motifs:** `0` (all pipes dormant)
- **Certified-Run Motifs:** includes `Carried ≺ Transformed` (and `Entry ≺ Transformed`, `FlowAccepted ≺ Transformed`, `Filled ≺ Transformed`).

---

## Puzzle `AGY-2` — Two Ways to Blind the Watchtower (Mechanical Shutter vs. Chemical Smoke Brazier)

### Intended English Story
`M0` is a lit courtyard beacon (`c0 = 1`, `O L0`). `M1` is a watchtower (`K=3`: `#0 = wood/charcoal`, `#1 = oil`, `#2 = smoke`) whose view socket `K 0.0 ?L0:0 ?L1:0` stays clear only while BOTH the wooden shutter is open (`c0 = 0`, `L0 = 0`) AND no smoke is in the brazier (`c2#2 = 0`, `L1 = 0`). There are **two genuinely distinct 1-step `Live` mechanisms** to occlude `M1.K0`:
- **Path A (Mechanical shutter):** `recruit 0` (`P~ 1-0 1`) drops the shutter counterweight into `c0`, immediately closing `L0` and occluding `K0` with zero chemical reaction.
- **Path B (Chemical smoke brazier):** `recruit 1` (`P~ 3-2 1 #1`) pours oil (`#1`) from flask `c3` into the charcoal brazier `c2`; on the next tick, `L2` (`L n2#1 0`) reads `+`, firing `R0: 2#0+2#1 -> 2#2 ?L2:+` to produce smoke (`#2`), which closes `L1` and occludes `K0`.

### Expected Start → Goal State Diff
- `VisibilityChanges`: `(M1, K0)` — `StartOccluded = false`, `BaselineEndOccluded = false`, `WantOccluded = true` (`SatisfiedAtBaseline = false`).

### Verified Minimal Certified Paths (`Live`, Cost = 1, Multi-Path Abduction)
- Outcome: `Certified`, `MinimalClass` contains **both** distinct 1-step physical mechanisms:
  1. **Mechanical path:** `(M1, @t, "recruit 0")` → `VesselEventPath`: `Action -> Occluded` (NO `Transformed` step; `M1.c2` remains `[1, 0, 0]`, `M1.c0` becomes `[1, 0, 0]`).
  2. **Chemical path:** `(M1, @t, "recruit 1")` (`t <= 3`) → `VesselEventPath`: `Action -> Transformed (R0, 1 batch) -> Occluded` (`M1.c0` stays `[0, 0, 0]`, `M1.c2` becomes `[0, 0, 1]` smoke).

### Expected `VesselSkeletonSignature`
- **Exact Static Flags:** `OneWayLatch | MultiKindFilter | ThresholdGauge | RecruitableSpare | SignalSocket | ViewGate | LocalRecipe`
- **Baseline Motifs:** `0`
- **Chemical-Path Motifs (`recruit 1 @1`):** includes `Entry ≺ Transformed` and `Entry ≺ Occluded` (oil enters at tick 1; `R0` fires and smoke occludes `K0` at tick 2).

---

## Puzzle `AGY-3` — Photographic Darkroom (Clean Development Before Door Opens vs. Early Light Fog)

### Intended English Story
`M0` (`K=3`: `#0 = unexposed film`, `#1 = fogged/ruined film`, `#2 = developed photo`) is a photographic darkroom; `M1` (`K=3`) is an outside client watching through the darkroom door (`C 0.2` bound to `M0.c4`).
- `M0.c0`: loading bench holding film canister `#1`.
- `M0.c1`: developer bath tank.
- `M0.c2` (`^1`): film strip interior riding inside canister `#1` (starts `[1, 0, 0]`).
- `M0.c3` / `M0.c4`: door-shut (`1`) / door-open (`0`) states; `L1 = L n4 0` is light entering the room.
- `R0: 2#0 -> 2#1 ?L1:+`: light fogs/ruins unexposed film whenever the door is open.
- `R1: 2#0 -> 2#2 ?L0:+ ?L1:0`: clean development converts unexposed film to a developed photo when inside the bath (`L0:+`) AND dark (`L1:0`).
- `M1.K0` (clean photo gauge `L2`) and `M1.K1` (ruined film gauge `L3`) are both view-gated on `?L0:+` (outsider can only see the result after the door opens!).

### Tick-by-Tick Trajectory for Schedule `[(M0, @1, "recruit 0"), (M0, @3, "recruit 1")]`
- **`t = 0`:** Film `#1` on bench (`c0`), door shut (`c3=1, c4=0`), outsider `M1` occluded on `K0` and `K1`.
- **`t = 1` (`recruit 0`):** Canister `#1` is **carried** (`0 -> 1`) into developer bath. `R1` is `GateClosed` (tick-start `L0 = -`). Door stays shut; `M1` remains occluded.
- **`t = 2`:** Tick-start has `L0 = +` (in bath) and `L1 = 0` (dark) → **`R1` fires** (`1` batch): film develops cleanly (`c2` becomes `[0, 0, 1]`). `M1` still occluded.
- **`t = 3` (`recruit 1`):** Door opens (`c3 -> c4`, `c4 = 1`). Light floods in, too late to fog (`R0` is `InputShort` because `#0` is already `0`). Outsider `M1`'s view gates open: `K0 = +` (clean photo confirmed), `K1 = 0` (not ruined).
- **`t = 4..5`:** Steady state (`c2 = [0, 0, 1]`, `M1` unoccluded with `K0 = +`, `K1 = 0`).

### Timing Counterfactual (Why `@1` vs `@3` Matters)
If `recruit 1` fires early at `@1` alongside `recruit 0`: at `t = 1`, both carrier `#1` moves to `c1` AND door opens (`c4 = 1`). At `t = 2`, `L1 = +` closes `R1`'s dark gate (`?L1:0`) and opens `R0`'s fog gate (`?L1:+`), so **`R0` fires** (`c2` becomes `[0, 1, 0]` fogged/ruined) and outsider sees `K0 = 0`, `K1 = +`!

### Expected `VesselSkeletonSignature` (Scheduled Run)
- **Exact Static Flags (combines ALL THREE V5 primitives):** `OneWayLatch | OrderedIndividuals | ThresholdGauge | RecruitableSpare | SignalSocket | RideAlongCarrier | ViewGate | LocalRecipe`
- **Key Motifs:** `Carried ≺ Transformed` (tick 1 → tick 2) and `Transformed ≺ Entry` (tick 2 development → tick 3 door opening).

---

## Puzzle `AGY-4` — Sealed Cargo Crate vs. Bulk Crusher Bin (`CarrierErasureHeld` Physical Trap)

### Intended English Story
A tracked shipping crate (carrier `#1`, sitting in FIFO loading dock `c0`) carries an interior cargo hold (`c1`, `^1`, holding `1` unit). A dormant conveyor (`P~ 0-2 1`) points directly from the loading dock into a **Bag-typed** bulk crusher bin (`c2`, `C 2 0,0`), where recipe `R0: 2#0 -> 2#1` converts raw material `#0` into salvage `#1`.

### Expected Start → Goal State Diff
- `StockDeltas`: `(M0,c2,#1)` — `Start = 0`, `BaselineEnd = 0`, `TargetMin = 1`, `DeltaFromBaseline = +1`.
- `KindTransformsNeeded`: `(M0,c2,#1)` missing `1`, `CandidateRecipes = [0]`, `HasPipeSupplyForKind = false`.

### Verified Verdict & Impossibility Diagnosis (`Live`)
- **Outcome:** `Unresolved` (physically impossible; `PlausiblePaths = []`).
- **Why the apparent shortcut fails:** Recruiting `P~ 0-2 1` (`recruit 0`) attempts to move live carrier `#1` into bulk `Bag` cell `c2`. Because `#1` owns live interior hold `c1`, entering a `Bag` cell would erase `#1`'s identity and orphan its hold. Core VESSEL-5's carrier-conservation guard blocks the transfer with **`VesselIdPressureKind.CarrierErasureHeld`** (`BlockingParcelId = 1`).
- **Certified Pressure Witnesses:**
  - `RecipeBarriers`: `(M0, R0, Cell=2, Kind=0, InputShort)`
  - `CarrierBarriers`: `(M0, Pipe=0, BlockingParcelId=1, CarrierErasureHeld)`
  - `VesselEventPath` on `(M0, @1, "recruit 0")`: contains `CarrierHeld(A=1, B=CarrierErasureHeld)` and `0` transfers.

### Expected `VesselSkeletonSignature`
- **Exact Static Flags:** `OneWayLatch | OrderedIndividuals | RecruitableSpare | RideAlongCarrier | LocalRecipe`
- **Motifs:** `0` (both at baseline and under `recruit 0 @1`, since `CarrierErasureHeld` blocks all movement).
