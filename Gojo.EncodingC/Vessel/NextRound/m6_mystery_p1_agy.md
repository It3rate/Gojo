# Milestone 6 Phase 1 Report (`AGY`) — True Mystery, Multi-Ending Narrative & Structural Lookup

## 1. Executive Summary & Verification

Built and live-verified all Milestone 6 Phase 1 deliverables strictly on top of commit `285d8f73` plus the 4 above-Core tightening upgrades, keeping Core `VESSEL-5` (`Gojo.Encoding/`) **100% frozen** (`git diff -- Gojo.Encoding` is empty):

- **Part A & B Engine:** [VesselM6MysteryExplorer.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM6MysteryExplorer.cs) — Multi-ending reachability enumerator (`DiscoverReachableEndings`), smart-planner vs. bounded brute-force live actuation auditor (`Analyze` / `ExploreBruteForce`), forensic side-effect extractor, automatic minimal discriminating-clue finder (end-state + intermediate-tick fallback), and English-free structural memory bank (`VesselM6StructuralBank`) with pre-M6 vs. upgraded M6 feature comparison. Zero floats, zero `System.Math`, zero English heuristics.
- **Live Verification Suite:** [VesselM6MysteryTests.cs](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/VesselM6MysteryTests.cs) (14 new xUnit tests covering Parts A, B, and C).
- **Part C Public Blind Mystery Pack (`AGY-M1`..`AGY-M5`):** [m6_mystery_blind_pack_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_pack_agy.md) (strictly anonymized, zero English hints/answers, zero wiring for `AGY-M5`).
- **Part C Private Ground-Truth Key:** [m6_mystery_blind_key_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_key_agy.md) (all 5 puzzles machine-verified).

### Verified `dotnet test` Counts
- `Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj`: **402 passed, 0 failed, 0 skipped**.
- `Gojo.EncodingC/Gojo.EncodingC.csproj`: **718 passed, 0 failed, 0 skipped** (**1,120 total passed**, +14 new tests over the 1,106-test M6 baseline, **0 warnings in `Vessel/`**).
- `git diff --stat -- Gojo.Encoding`: empty (Core `VESSEL-5` untouched).

---

## 2. Part A — Narrative Explorer: Smart Planner vs. Bounded Brute-Force Audit

Every test below ran both anchor-guided planning (`VesselStateDiffExplorer.Solve` / `VesselPlanner.Plan` in `Live`) and bounded brute-force `Live` actuation search (`VesselM6MysteryExplorer.ExploreBruteForce`, certified strictly via `VesselCertify.Path`) on the exact same Core `V 5` world:

| Probe | Scenario | Smart Planner (`VesselPlanner`) | Bounded Brute-Force | Discriminating Clue / Finding |
|---|---|---|---|---|
| `PartA1` | 10-ending workshop → deduce hidden branch from partial clues (`c3 in c1`, `c3#3>=1`) | **Certified** (cost 2, 7 tick variants) | **Certified** (cost 2, 1 unique story @1, 11 checks) | Reconstructs `recruit 0 + recruit 2`, witnesses `Carried`, `Transferred`, `Transformed`; forensic check confirms `c5` untouched |
| `PartA2` | Ambiguous 2-recipe synthesis (`c1#3>=1`) | **Certified** (cost 1, both stories) | **Certified** (cost 1, 2 stories) | End states differ: minimal discriminating clue **`EndStock t=2 M0.c0#1 (0 vs 1)`** (`RequiresIntermediateTick = false`) |
| `PartA3` *(Stress 1)* | Two-route carrier delivery (`c0→c1→c3` vs `c0→c2→c3`) | **Certified** (cost 1, both stories) | **Certified** (cost 1, 2 stories) | **`EndStatesObservationallyIdentical = true`**: end state cannot disambiguate; explorer pinpoints **`IntermediateStock @t=1 M0.c1 (1 vs 0)`** (`RequiresIntermediateTick = true`) |
| `PartA4` *(Stress 2)* | Non-monotonic exact dosing pulse (`recruit 0 @t` + `cut 0 @(t+1)` to avoid overshoot) | **Certified** (cost 2, 7 forks!) | **Certified** (cost 2, 3 stories: `(@1,@2)`, `(@2,@3)`, `(@3,@4)`, 35 checks) | **Pleasant surprise:** `WitnessedTicks` + `EmitCellOutflow` handles non-monotonic `recruit`→`cut` pulses cleanly! |
| `PartA5` *(Stress 3)* | Strict mid-horizon timing-window darkroom relay (`@1/@2` fog film; `@5` misses 2-socket relay latency; ONLY `@3/@4` succeed!) | **Certified** (cost 1, 11 forks, 1 story!) | **Certified** (cost 1, 2 stories: `@3` and `@4`, 6 checks) | **Pleasant surprise + minor gap:** Smart planner finds `@3` cleanly via `WitnessedTicks`, witnesses `ViewRestored`, though it only returns 1 tick variant while brute-force maps the full valid window `[@3, @4]` |
| `PartA6a` *(Blind Spot 1)* | **Recipe-Amplified Stock** (10-ending workshop: finite pipe `P~ 5-3 #2` supplies 1 unit; `R1` doubles it to `2` in furnace `c1`; clue: `c3#2 >= 2, c3#3 == 0`) | **FAILED — `Unresolved (BudgetExhausted, 128 forks)`** | **Certified** (cost 2, 1 unique story: `recruit 0 + recruit 3`, 11 checks) | **Genuine blind spot #1:** `VesselStateDiffExplorer` skips `RecipeFired` when `HasPipeSupplyForKind == true`, AND `VesselBinder.EmitCellInflow` only inspects pipes (never local recipes outputting `(cell, kind)`!) |
| `PartA6b` *(Blind Spot 2)* | **Spare Recipe Relieving `RoomShort`** (full reactor `3/3`, NO drain pipe, only dormant cross-cell recipe `R~ 0#1 -> 1#1` to free room for expanding `R0`) | **FAILED — `Unresolved (NoLegalAction, 1 fork)`** *(also fails on raw `VesselPlanner.Plan(RecipeFired)`!)* | **Certified** (cost 1, 3 stories: `recruit R1` at `@1/@2/@3`, 5 checks) | **Genuine pure-`VesselBinder` blind spot #2:** `EmitRecipeBlocked(RoomShort)` calls `ActuateTouching` which scans ONLY `m.Pipes`, completely blind to spare recipes `m.Recipes` that consume from a full cell! |

---

## 3. Detailed Analysis of Exposed Planner Blind Spots & Missing Elements

Our stress campaign deliberately tested hypotheses until real failures surfaced — two hypotheses passed (`PartA4` non-monotonic pulse, `PartA5` mid-horizon relay), and **three deep, concrete gaps** were exposed and machine-verified:

1. **Pure `VesselBinder` Blind Spot — Recipe-Mediated Stock & Room Relief (`PartA6b` + `AGY-M4`):**
   - `VesselBinder.EmitRecipeBlocked(RoomShort)` (and `EmitCellOutflow` / `EmitCellInflow`) calls `ActuateTouching`, which enumerates **only `m.Pipes`**.
   - Any world where freeing room in a full cell, supplying a missing reagent kind, or draining an excess stock requires recruiting a **spare recipe (`R~`)** (or cutting an active rival recipe!) fails immediately with **`Unresolved (NoLegalAction)`** in 1–5 forks — even when calling `VesselPlanner.Plan` directly on a `VesselRecipeFired` reading!
   - **Concrete fix for a future milestone:** Extend `EmitCellInflow`, `EmitCellOutflow`, and `EmitRecipeBlocked(RoomShort / InputShort)` to scan `m.Recipes` for spare/active recipes that produce into or consume from the target `(cell, kind)`.
2. **State-Diff + Binder Interaction Blind Spot — Finite Pipe + Amplifying Recipe (`PartA6a`):**
   - `VesselStateDiffExplorer.ComputeDiff` flags `HasPipeSupplyForKind = true` whenever *any* pipe into `(cell, kind)` exists, without checking whether upstream pipe stock can actually satisfy `DeltaFromBaseline`. When a pipe supplies `1` unit and an expanding recipe (`R1: 3#0+3#2 -> 3#2:2 ?L0:+`) is needed to reach `2`, smart planning exhausts 128 forks (`BudgetExhausted`) without ever trying `recruit 0` to move the carrier into the furnace!
   - **Concrete fix:** Either emit `VesselAnyOf` / recipe anchors whenever an expanding recipe outputs `(cell, kind)` regardless of pipe presence, or let `VesselBinder.EmitCellInflow` treat local recipes as first-class inflows alongside pipes (fixing both Blind Spot #1 and #2 at once!).
3. **End-State Observational Indistinguishability (`PartA3`):**
   - When multiple distinct causal paths converge to bit-identical snapshots at `t = T` (e.g., two bypass routes leaving both intermediate cells empty at `t = 2`), **no end-state clue set can ever separate them** — narrative reconstruction inherently needs an intermediate-tick witness (`t = 1`) or a trace-level clue (`Carried` locus). `VesselM6MysteryExplorer` now detects this explicitly (`EndStatesObservationallyIdentical == true`) and reports the earliest separating intermediate tick.
4. **Missing Narrative / Structural Elements Highlighted by `AGY-M5` (Event-Path-Only Decoding):**
   - Even with upgraded `Transferred` and `ViewRestored` steps, `VesselEventPath` still drops: (a) **which cell** a `Transferred` pipe connected (`A = pipe, B = amount`, no source/dest cell indices), (b) **which exact word** an observer read upon `ViewRestored`, and (c) **recipe stoichiometry delta** per firing (`B = batches`, not net `+1`/`-1`). That makes exact capacities, exact stoichiometry ratios, and unactuated dormant mechanisms fundamentally unknowable from an event path alone.

---

## 4. Part B — Structural Memory Bank & Lookup-Assisted Mystery Solving

Indexed a **14-machine runnable Core `V 5` Structural Memory Bank** (`DamBypass`, `FreezerJar`, `BurstingPipe`, `PaintMixer`, `DoughMixer`, `AtomicTrade`, `NeutralCatalystRefiner`, `RecruitableAlloySmelter`, `CoveredOvenReveal`, `SealedChamberOcclude`, `CurtainRevealOnly`, `HiddenKeyConceal`, `MovingHouse`, `PuddleDetour`) and benchmarked **6 English-free mystery queries** comparing Baseline (no lookup) vs. Pre-M6 (16 flags + 128-bit motifs) vs. Upgraded M6 (22 flags + 128-bit motifs + 24-bit `RevealedMotifs`):

### Before-vs-After Lookup Benchmark (`PartB1`)

| Mystery Query (English-Free) | True Target | Baseline | Pre-M6 Candidates | Upgraded M6 Candidates | M6 Gain & Why |
|---|---|---|---|---|---|
| `Q1_SingleInputContracting` | `AtomicTrade` | 14 | 10/14 | **1/14** (`AtomicTrade`) | `RecipeContracting` + `!RecipeMultiInput` cleanly separates `3→1` trade from `1+1→1` mixers! |
| `Q2_ExpandingCrossCell` | `BurstingPipe` | 14 | 4/14 | **2/14** (`BurstingPipe`, `FreezerJar`) | `RecipeExpanding \| RecipeCrossCell` eliminates non-expanding / single-cell reactions |
| `Q3_RecruitableRecipe` | `RecruitableAlloySmelter` | 14 | 10/14 | **1/14** (`RecruitableAlloySmelter`) | `RecruitableRecipe` uniquely isolates dormant `R~` mechanisms |
| `Q4_CarriedTransformThenReveal` | `CoveredOvenReveal` | 14 | 3/14 | **1/14** (`CoveredOvenReveal`) | **`RevealedMotifs` (`Transformed ≺ Revealed`) + `RecipeNeutral`** separates post-transform inspection from `FreezerJar` & `SealedChamberOcclude`! |
| `Q5_CarriedExpandOccludeNoReveal` | `SealedChamberOcclude` | 14 | 3/14 | **2/14** (`SealedChamberOcclude`, `FreezerJar`) | `RecipeExpanding` + `ForbidRevealed` eliminates `CoveredOvenReveal`; `SealedChamberOcclude` ranks #1 |
| `Q6_RecipeCatalystNeutral` | `NeutralCatalystRefiner` | 14 | 2/14 | **2/14** (`NeutralCatalystRefiner`, `BurstingPipe`) | Recipe `CatalystGate` works natively; `NeutralCatalystRefiner` ranks #1 via specificity |
| **Totals (6 queries)** | — | **84** | **32** *(61.9% cut)* | **9** ***(89.3% cut vs baseline; 71.9% further cut vs Pre-M6)*** | **Recall: 6/6 (100%); Top-1: Pre-M6 `2/6` → Upgraded M6 `6/6` (100%)** |

On our blind mini-bank **`AGY-M3`** (5 superficially similar machines all carrying `RideAlongCarrier | ViewGate | LocalRecipe` + `Carried ≺ Transformed`), Pre-M6 lookup returned **5/5 (0% reduction)** while Upgraded M6 narrowed **5 → 1 (`Bank-C`)** immediately!

### Honest Collisions & Decoy-Outranking Audit (`PartB2`)
1. **Structural Collision (`PaintMixer` vs. `DoughMixer`):** Both remain **bit-identical** under all 22 upgraded M6 flags, 128-bit motifs, and `RevealedMotifs` (`LocalRecipe | RecipeContracting | RecipeMultiInput`, exact tie score). Lookup reduces 14 → 2; replay against observed stock counts is still required to separate them.
2. **Partial-Clue Decoy Outranking (`BurstingPipe` beats `FreezerJar`):** When a mystery query observes only partial clues (`RecipeExpanding | RecipeCrossCell` + `Entry ≺ Transformed`, omitting `RideAlongCarrier` and `ViewGate`), specificity scoring penalizes extra unmentioned static flags — ranking the simpler decoy **`BurstingPipe` (score 33)** strictly **ahead** of the richer true mechanism **`FreezerJar` (score 24)**. This confirms empirically that structural lookup is a high-value **candidate filter**, never a substitute for certified replay (`VesselCertify.Path`).

---

## 5. Part C — Blind Mystery Pack Summary (`AGY-M1` .. `AGY-M5`)

All 5 unseen blind puzzles in [m6_mystery_blind_pack_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_pack_agy.md) (verified in [m6_mystery_blind_key_agy.md](file:///home/robin/.cache/herdr-arena/runs/20261130-101713-comp-e991/worktrees/agy/Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_key_agy.md)) cover 5 distinct mystery genres:
- **`AGY-M1`:** 10-ending multi-branch reactor world → unique 2-step branch deduction from a single partial end clue (`M0.c3#3 >= 1`).
- **`AGY-M2`:** Ambiguous 2-workshop supply mystery → 2 minimal stories + end-state discriminating forensic clue (`M0.c0#0`: `0` vs `1`).
- **`AGY-M3`:** 5-machine anonymized mini-bank (`Bank-A`..`Bank-E`) lookup mystery where Pre-M6 gets 5/5 and Upgraded M6 narrows 5 → 1 (`Bank-C`).
- **`AGY-M4`:** Stress / expected-failure probe exposing `VesselBinder`'s pure **`RoomShort` spare-recipe blindness** (`Smart = Unresolved (NoLegalAction, 5 forks)` vs. `BruteForce = Certified (2 steps, 4 checks)`).
- **`AGY-M5`:** Event-path-only blind reconstruction (ZERO wiring shown) combining `Occluded`, `Carried`, `RecipeHeld(RoomShort)`, `Transformed`, `Transferred`, `ViewRestored`, and `RevealedMotifs`.
