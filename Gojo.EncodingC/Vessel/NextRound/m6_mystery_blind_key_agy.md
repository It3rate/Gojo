# Milestone 6 Phase 1 — Blind Mystery Ground-Truth Key (`AGY`, Private)

All ground-truth stories, paths, discriminating clues, failure modes, and hidden programs below are machine-verified by `BlindPack_AGY_M1` through `BlindPack_AGY_M5` in [VesselM6MysteryTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM6MysteryTests.cs).

---

## Puzzle `AGY-M1` — Alchemical Reactor Workshop (10 Reachable Endings → Unique Branch Deduction)

### Intended English Story
A crucible carrier (`#1`, interior `c3`, `K=4`: `#0=base`, `#1=acid`, `#2=alkali`, `#3=salt/alloy`) starts in staging (`c0`) holding `1` base (`1,0,0,0`). It can be sent to a heated reactor (`c1`, `pipe 0`) or cold quarantine (`c2`, `pipe 1`), and dosed from either an acid dropper (`c4`, `pipe 2`) or an alkali dropper (`c5`, `pipe 3`). Inside the heated reactor (`L0`), base + acid synthesizes salt (`R0: 3#0+3#1 -> 3#3`), while base + alkali expands alkali (`R1: 3#0+3#2 -> 3#2:2`). Under `depth <= 2` at `t = 1`, there are **10 distinct reachable final states**!

### Verified Branch Deduction from Partial Clue (`M0.c3#3 >= 1` at `t = 4`)
- **Smart Planner (`VesselStateDiffExplorer`):** `Certified`, `minCost = 2`.
- **Bounded Brute-Force (`depth <= 2, tick = 1`):** **Unique** minimal story (`1` story out of `11` checked):
  - Actions: `[(M0, @1, "recruit 0"), (M0, @1, "recruit 2")]` (move crucible to heated reactor + dose acid from `c4`).
  - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Carried(M0,1,1) -> t1:Transferred(M0,2,1) -> t2:Transformed(M0,0,1) -> t2:RecipeHeld(M0,1,0) -> t3:RecipeHeld(M0,0,0) -> t3:RecipeHeld(M0,1,0) -> t4:RecipeHeld(M0,0,0) -> t4:RecipeHeld(M0,1,0)`.
- **Forensic End-State Deductions:**
  - `c3` ended inside `c1` (heated reactor) with `[0, 0, 0, 1]`.
  - `c4` (acid dropper) drained to `[0, 0, 0, 0]`.
  - `c5` (alkali dropper) remained untouched at `[0, 0, 1, 0]`.

---

## Puzzle `AGY-M2` — Two-Workshop Supply Audit (Ambiguous Mystery + Discriminating End Clue)

### Intended English Story
Central vault `M0.c2` receives finished product `#2` (monitored by external auditor `M1.K0`), which can be produced by either **Workshop A** (`R0: R~ 0#0+0#1 -> 2#2`, contracting multi-input synthesis from bin `c0`) or **Workshop B** (`R1: R~ 1#0:2 -> 2#2`, 2-for-1 single-input refinement from bin `c1`). The auditor only sees `M0.c2#2 > 0` (`+`), leaving which workshop produced it ambiguous.

### Verified Consistent Minimal Stories (`Live`, Cost = 1)
- **Both Smart Planner and Bounded Brute-Force find both minimal stories:**
  1. **Story A (Workshop A):** `[(M0, @1, "recruit R0")]`
     - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transformed(M0,0,1) -> t2:RecipeHeld(M0,0,0) -> t3:RecipeHeld(M0,0,0)`
     - End state: `c0 = [0, 0, 0]`, `c1 = [2, 0, 0]`, `c2 = [0, 0, 1]`.
  2. **Story B (Workshop B):** `[(M0, @1, "recruit R1")]`
     - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Transformed(M0,1,1) -> t2:RecipeHeld(M0,1,0) -> t3:RecipeHeld(M0,1,0)`
     - End state: `c0 = [1, 1, 0]`, `c1 = [0, 0, 0]`, `c2 = [0, 0, 1]`.
- **Minimal Discriminating Observation:**
  - `RequiresIntermediateTick = false` (end states differ!).
  - **`EndStock` at `t = 3`, `M0.c0#0` (`0` in Story A vs. `1` in Story B)** (equivalently `M0.c0#1` `0` vs `1`, or `M0.c1#0` `2` vs `0`).

---

## Puzzle `AGY-M3` — Hidden-Mechanism Lookup Mystery (`Bank-C`)

### Ground Truth
- **Secret Machine:** **`Bank-C`** (covered kiln / oven / curing bath with neutral 1-to-1 conversion `R 2#0 -> 2#1 ?L0:+`, 2 units converted over ticks 2–3 while `M1` is occluded, followed by `M1` opening its screen at `t = 4`).
- **Secret Live Schedule:** `[(M0, @1, "recruit 0"), (M1, @4, "recruit 0")]`.
- **Lookup Filtering Gain (Verified):**
  - **Pre-M6 Lookup (16 flags + 128-bit motifs):** returns **5/5** (`Bank-A`, `Bank-B`, `Bank-C`, `Bank-D`, `Bank-E`) — 0% narrowing because all 5 carry `RideAlongCarrier | ViewGate | LocalRecipe` + `Carried ≺ Transformed`!
  - **Upgraded M6 Lookup (`RecipeNeutral` + `RevealedMotifs`: `Transformed ≺ Revealed`):** narrows **5 → 1 (`Bank-C`) uniquely**!
    - `Bank-A` & `Bank-E` eliminated by `RecipeExpanding` (not `RecipeNeutral`) and no `ViewRestored`.
    - `Bank-B` eliminated by `RecipeContracting | RecipeMultiInput` (not `RecipeNeutral`).
    - `Bank-D` eliminated by lacking `RevealedObserved` (`M1` has no screen-lowering pipe).

---

## Puzzle `AGY-M4` — Stress / Expected-Failure Probe (Spare-Recipe `RoomShort` Relief Blind Spot)

### Intended English Story
A sealed pressurized canister (`#1`, interior `c2`, `Cap 3`, holding `2,1,0` = 2 reactant `#0` + 1 inert ballast `#1`) sits in bay `c0`. Moving it into the reaction chamber (`c1`, `pipe 0`) enables expanding reaction `R0: 2#0 -> 2#2:2 ?L0:+` (needs 1 unit of room → hits **`RoomShort`**!). There is **NO drain pipe** on `c2`; the ONLY way to free 1 unit of room is recruiting dormant cross-cell vent/purge recipe **`R1: R~ 2#1 -> 3#1`** into sump `c3`!

### Verified Smart-Planner Failure vs. Brute-Force Success
- **Smart Planner (`VesselStateDiffExplorer` / `VesselPlanner`):** **FAILS** — `Outcome = Unresolved`, `Cause = NoLegalAction`, `ForksUsed = 5`, `RecipeBarriers = [(M0, R0, Cell=2, RoomShort)]`.
  - **Exact Root Cause:** Smart planner recruits `P~ 0-1` (`recruit 0`) to open `R0`'s gate `L in 2 1`, observes `RoomShort` on `R0`, and invokes `VesselBinder.EmitRecipeBlocked(RoomShort)` — which calls `ActuateTouching` and scans **ONLY `m.Pipes`**, completely ignoring **spare recipes (`m.Recipes`)** like `R1: R~ 2#1 -> 3#1` that consume from `c2` to free room!
- **Bounded Brute-Force (`depth <= 2, tick = 1`):** **SUCCEEDS** in **4 checks**!
  - Unique minimal story (cost = 2): `[(M0, @1, "recruit 0"), (M0, @1, "recruit R1")]`.
  - `VesselEventPath`: `t1:Action(M0,0,0) -> t1:Action(M0,1,0) -> t1:Carried(M0,1,1) -> t1:Transformed(M0,1,1) -> t2:Transformed(M0,0,1) -> t2:RecipeHeld(M0,1,0) -> t3:RecipeHeld(M0,0,2) -> ...`
  - End state (`t = 5`): `M0.c2 = [1, 0, 2]` (target `c2#2 >= 2` reached!), `M0.c3 = [0, 1, 0]` (1 ballast purged).

---

## Puzzle `AGY-M5` — Event-Path-Only Blind Story Reconstruction (Hidden Program & Ground Truth)

### Hidden Core `V 5` Program (Withheld from Public Pack)

```vessel
V 5
T 6
M #2
C 1 F [5#0]
C 1 F []
C 3 3,0 ^5
C 1 0,0
P~ 0-1 1
P~ 2-3 1 #0
L in 2 1
R 2#0 -> 2#1:2 ?L0:+
L n2#1 0
O L1
M
C 1 1
C 1 0
P~ 0-1 1
L n0 0
K 0.0 ?L0:0
```

### Secret Schedule (`T = 6`)
- `(M0, @1, "recruit 0")` — move full pressurized vessel `#5` (interior `c2 = [3,0]`, `Cap 3`) into freezing/heating chamber `c1`.
- `(M0, @3, "recruit 1")` — open pressure-relief drain pipe `P~ 2-3 1 #0` into cap-1 catch basin `c3` after hitting `RoomShort` at `t = 2`.
- `(M1, @5, "recruit 0")` — open inspector `M1`'s shutter (`M1.c0 -> c1`), restoring view `K0`.

### Intended English Story & Causal Sequence
*Freezing / Expanding a Full Sealed Container Behind a Closed Inspection Window, Relieving Overpressure, Then Inspecting the Result:*
1. **`t = 0` (`Occluded`):** Inspector `M1` starts screened (`M1.K0` occluded). Total stock in `M0` is `4` (`1` carrier + `3` bulk inside its hold).
2. **`t = 1` (`Action` → `Carried`):** Carrier `#5` is carried into chamber `c1`.
3. **`t = 2` (`RecipeHeld(RoomShort)`):** Expanding reaction `R0` tries to fire inside the full hold (`3/3`), blocking on `RoomShort` (`B = 2`).
4. **`t = 3` (`Action` → `Transformed` + `Transferred`):** An operator opens a kind-filtered relief pipe (`MultiKindFilter`), bleeding `1` bulk unit (`Transferred`) into a cap-1 catch cell; the freed room lets expanding `R0` fire `1` batch (`Transformed`, net `+1` stock: total `M0` stock rises `4 → 5`, refilling the hold to `3/3`!).
5. **`t = 4..6` (`RecipeHeld(RoomShort)`):** With both the hold (`[1, 2]`, `3/3`) and catch basin (`[1, 0]`, `1/1`) full, further expansion stays held by `RoomShort`.
6. **`t = 5` (`Action` → `Transferred` → `ViewRestored`):** Inspector `M1` actuates its own screen transfer (`Transferred(M1,0,1)`), restoring `K0` (`ViewRestored`) and reading `+` (confirming product was formed).

### What Is Fundamentally Unknowable Without the Wiring
- Exact cell capacities (e.g., whether the hold is cap `3` vs cap `5`, or catch basin is cap `1` vs drained/cut).
- Exact stoichiometric coefficients of `R0` beyond "net-expanding by `+1` over 1 firing" (could be `1 → 2` or `2 → 3`).
- Exact kind count `K` (`>= 2`) and which specific kind was filtered by the `MultiKindFilter` pipe.
- Which cell holds the observer's threshold gauge (`L1`) and its exact numeric threshold (`> 0` vs `> 1`).
- Whether any dormant unused pipes/recipes exist elsewhere in `M0` or `M1` that were never actuated.
