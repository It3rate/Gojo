# M5 Phase 2: blind evaluation (Claude) of CODEX-1–4 and AGY-1–4

**Scope.** I solved all 8 peer puzzles blind (no keys) on the frozen Core `VESSEL-5` (`e35e6a26`). Core is untouched: `git diff -- Gojo.Encoding` is empty.

**How it was run.** `Gojo.EncodingC/Vessel/VesselM5BlindSolveTests.cs` runs every puzzle live. It has 8 tests:
- `Probe_AllEight` prints every diff, certificate, event path, signature and nearest analogue.
- One assertion test per puzzle or puzzle pair fixes each claimed answer as a checked fact.

**Tools used:**
- The Phase 1 state-diff solver `VesselStateDiffExperiment.Solve`, which wraps `VesselPlanner.Plan` (Live, `MaxSteps 3`, `MaxResults 8`) and `VesselCertify.Path`.
- `VesselEventPath.FromCertificate`, `VesselPressureRead.Record` and `VesselSkeleton.Extract` (lag 3).

**Signature conventions.**
- For solvable puzzles, the signature uses the first minimal certificate as the intervention.
- For decode puzzles, it uses the given schedule.
- "Nearest" is the integer-Jaccard top 3 against my 17-program Phase 1 library (settle-then-act fingerprints).

**"Stories"** are distinct actuation sets. Certificates that differ only in tick placement are grouped into one story.

## Summary

| Puzzle | Type | Verdict | Minimal stories | Barrier / key mechanism |
|---|---|---|---|---|
| CODEX-1 | Start→Goal, 1 step | **Solved** | 1: `M0 recruit R0` @1 | Spare atomic recipe `2·#0 + #1 → #2` across cells |
| CODEX-2 | Multi-path | **Solved** | 2: `recruit 0` / `recruit 1` | Carrier takes either of two bypass routes to the joint cell |
| CODEX-3 | Mechanism decode | Decoded | — | Carry into region → view of outside closes → 1 unit expands to 2 of a new kind |
| CODEX-4 | Impossibility trap | **Impossible** | 0 | `CarrierErasureHeld` (the destination is a Bag) |
| AGY-1 | Start→Goal, 2 steps | **Solved** | 1: `recruit 0 + recruit 1` (5 tick variants) | Carrier passes *through* a converting region; the previous-frame gate bakes it on the way |
| AGY-2 | Multi-path | **Solved** | 2: `M1 recruit 0` / `M1 recruit 1` | Two different occluders: a blocker moved in, or a reaction product |
| AGY-3 | Mechanism decode | Decoded | — | Actuation timing selects which product forms; the observer sees only after the switch |
| AGY-4 | Impossibility trap | **Impossible** | 0 | `CarrierErasureHeld` (primary); `InputShort` (the recipe's cell never gets input) |

---

## CODEX-1: Start→Goal (1 step)

**Diff:**
- `M0.c0`: #0 goes 2→0 and #1 goes 1→0.
- `M0.c1`: #2 goes 0→1.
- `KindTransformNeeded M0.c1 #2 0→1`.
- `RecipeOutcome R0` (X[0] = 1 at t=1).

**Solution (certified, unique):** `M0 @1 recruit R0`.
- **Event path:** `Action@1 → Transformed@1 (R0)`.
- **Asserted end state:** `c0 = [0,0,0]`, `c1 = [0,0,1]`, `X[0] = 1`.
- The baseline is not Reached, because the recipe is a spare (`R~`).

**Story:** one atomic, cross-cell conversion. Two units of A plus one unit of B in a workbench become one C in the output bin. It fires the same tick the recipe is enabled.

**Signature:**
- **Flags:** `LocalRecipe`.
- **Motifs:** none.
- **Nearest:** trade 100, wage 100, paint 11.

**Friction:**
- **X is a per-tick count, not a cumulative one.** `X[r]` counts firings in *that* tick. I lowered "X[0] = 1 at T" as `OccursIn(RecipeFired R0, 1..T)`. That is exact here only because T = 1. For T > 1, "fired exactly at T, once" would need a `HoldsAt`-style lowering with a batch count. My solver has no `x<r>` count target, so this is a lowering gap.
- **Fingerprint collision.** The signature is a *perfect* collision with trade/wage. This confirms the Phase 1 finding that recipe-only worlds collapse: there are no motifs (one onset), and no recipe-shape feature such as arity, cross-cell, or 3→1 vs 1→1.

## CODEX-2: Multi-path Start→Goal

**Diff:** only `RegionChange M0.c4 0→1`.
- The "count 2" clause is already true at baseline. It is still enforced as a goal clause, but it is not a diff item.

**Solution — 2 distinct stories, each 1 step:**
1. `M0 @1 recruit 0`. Path: `Action@1 → Carried@1 (#63 → c1) → Carried@2 (#63 → c3)`.
2. `M0 @1 recruit 1`. Path: `Action@1 → Carried@1 (#63 → c2) → Carried@2 (#63 → c3)`.

**Story:** a loaded crate can reach the destination by either of two corridors. Each corridor's second leg is already open (`P 1-3`, `P 2-3` are active), so opening either first leg suffices. The cargo (`c4`, 2 units) rides along and keeps its count.
- There is no 0-step answer: the baseline stays on `c0`.

**Signature:**
- **Flags:** `BoundaryEnclosure, BypassRoute, OneWayLatch, OrderedIndividuals, RecruitableSpare, RideAlongCarrier`.
- **Motifs:** 31, including `Entry<Exit`, `FlowAccepted<ThresholdCrossed` and `Filled<…`.
- **Nearest:** puddle 63, key 48, garage 30. "Puddle" is the right family: a carrier with alternative routes.

**Friction:** none. The `InRegion` anchor found both routes directly.

## CODEX-3: Blind mechanism decode

**Run** (schedule `M1 @2 recruit 0`, T = 4; 0 structural refusals):

| t | M1 cells (c0, c1, c2 = [#0,#1]) | M1 L0 (c2 inside c1) | M1 K0 (reads M0 lane 0) |
|---|---|---|---|
| 0–1 | [1,0,1], c2 = [1,0] | `-` | `+` (visible) |
| 2 | carried: [0,1,1], c2 = [1,0] | `+` | **occluded** |
| 3 | c2 = **[0,2]** (R0 fired ×1: 1 #0 → 2 #1) | `+` | occluded |
| 4 | c2 = [0,2]; R0 held `InputShort` | `+` | occluded |

**Event path:** `Action@2 → Carried@2 (#84 → c1) → Occluded@2 (M1.K0) → Transformed@3 (R0) → RecipeHeld@4 (InputShort)`.

**Signature:**
- **Flags:** `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe`.
- **Key motifs:** `Carried<Transformed`, `Occluded<Transformed`, `TendencyBlocked<Carried`, `ThresholdCrossed<Transformed`.
- **Nearest:** garage 62, knife 62, jarcrack 61.

**Decoded roles:**
- **M0:** an external, constant "on" signal (one unit, published as `+`). For example, daylight or a lamp outside.
- **M1:** a world holding a tracked container `#84` with one unit of material riding in it.
- **Region gate:** moving the container into `c1` does two things at once:
  1. it closes M1's view of the outside (`K0` is gated on `L0 = -`, i.e. "not inside");
  2. it enables an **expanding** conversion `1 #0 → 2 #1`, gated on being inside.
- **Order:** the conversion happens one frame *after* entry and *while* the outside is unseen.

**Hypothesis:** a jar of water carried into the freezer. The door shuts, so the kitchen light is no longer visible from inside. In there, the water freezes and expands (1 volume of water → 2 of ice).
- This matches my nearest analogues: *garage-to-freezer* (a carrier moved into a converting region) and *jar crack* (expansion).
- **Equally consistent:** popcorn in a closed microwave, or a seed buried in dark soil splitting in two. The structure fixes "enclosure that blinds + expansion inside", not the domain.

## CODEX-4: Impossibility trap

**Diff:** `RegionChange M0.c2 0→1` (the count-1 clause already holds).

**Verdict: impossible in Live.**
- `Plan` returns `Unresolved / NoLegalAction`; diagnosed barriers are `[CarrierErasureHeld, NoLegalAction]`.
- The only actuation, `recruit 0`, is certified **NotReached**: `M0.c0` still holds the carrier (`N[0] = 1`) at t = 2 (asserted).

**Why:** `C 3 0` is an unordered Bag cell. That makes it an identity-erasing destination, and Core refuses to move a carrier with ride-along holds into it: the hold would lose its carrier. The only other routes are fiat: changing the cell discipline, or detaching the hold (Law/Containment edits). Live forbids both.

**Story:** "put the toolbox, contents and all, onto the scrap pile". The pile accepts loose stuff but not an identified container with holdings.

**Signature:**
- **Flags:** `OneWayLatch, OrderedIndividuals, RecruitableSpare, RideAlongCarrier`.
- **Motifs:** none.
- **Nearest:** tray 50.

**Blind-test surprise:** this is **structurally the same trap as my own CLAUDE-4**, and the AGY-4 trap rests on the same guard. Three independent authors converged on `CarrierErasureHeld`. The signatures of CODEX-4 and CLAUDE-4 are *identical* (same 4 flags, no motifs), so the fingerprint correctly treats them as the same mechanism.

## AGY-1: Start→Goal (2 steps)

**Diff:**
- `RegionChange M0.c3 → inside c2`;
- `StockDelta M0.c3 #1 0→1`;
- `KindTransformNeeded M0.c3 #1 0→1`.

**Solution: 1 story — `recruit 0` + `recruit 1`** (5 certified tick variants). Canonical path: `Action@1, Action@1 → Carried@1 (#1 → c1) → Carried@2 (#1 → c2) → Transformed@2 (R0)`.
- The other 4 variants: the same pair in the other order at @1, or `recruit 1` delayed to @2, @4 or @5. In the delayed ones, the carrier waits in c1; R0 fires at t = 2 and is then held by `InputShort`.

**The non-obvious part (asserted):** even with both pipes recruited in the **same** tick, the conversion still happens. The carrier must dwell one frame in `c1`. The recipe's gate `L0` ("c3 inside c1") is read from the **previous frame**, so R0 fires at t = 2 while the carrier is already moving on to `c2`. At the end, `c3 = [0,1]` and `c2` holds the carrier.
- With `recruit 0` alone, the result is certified NotReached: the item is converted, but in the wrong place.

**Story:** a tray of dough slides on a conveyor through the oven to the cooling rack. You cannot get it to the rack without passing the oven, and passing the oven bakes it.

**Signature:**
- **Flags:** `BoundaryEnclosure, OneWayLatch, OrderedIndividuals, RecruitableSpare, RideAlongCarrier, LocalRecipe`.
- **Key motifs:** `Entry<Transformed`, `FlowAccepted<Transformed`, `Filled<Transformed`.
- **Nearest:** **puddle 81**, key 45, garage 39. The puddle walker is the exact analogue: a carrier route through a region-gated recipe.

**Friction:** none. The `KindTransformNeeded` subgoal and the `InRegion` anchor composed cleanly into a 2-step plan.

## AGY-2: Multi-path Start→Goal (two occlusion mechanisms)

**Diff:** `VisibilityChange M1.K0: + (8) → occluded (15)`. The target was lowered to `ViewOccluded(M1, K0)`.

**Gates:**
- `K0` reads M0's constant `+`.
- It is open only while M1's `L0` (`c0` empty) **and** `L1` (no `#2` in `c2`) both read 0.

**Solution: 2 genuinely distinct stories, both 1 step at @1:**
1. **`M1 recruit 0`** (move a body into the sightline).
   - **Path:** `Action@1 → Occluded@1`.
   - The unit from `c1` enters `c0`, so `L0 ≠ 0` and the view closes **immediately**.
   - **End state:** materials unchanged (`#0` and `#1` intact).
2. **`M1 recruit 1`** (make something that blocks sight).
   - **Path:** `Action@1 → Transformed@2 (R0) → Occluded@2`.
   - The `#1` unit is piped (kind-filtered `#1` pipe) into `c2`, which holds `#0`.
   - R0 (`#0 + #1 → #2`, gated on `#1` present) fires at t = 2.
   - The product `#2` sets `L1 ≠ 0` and the view closes **one tick later**.
   - **End state:** `#0` and `#1` are consumed and `#2` remains.

The two stories differ in mechanism (displacement vs chemistry), latency (t = 1 vs t = 2) and end-state material. Both are certified at T = 4.

**Hypothesis:**
- **Story 1:** someone steps in front of the window, or a curtain is drawn.
- **Story 2:** pouring a reagent onto a powder produces smoke or fog that hides the lamp, like a smoke bomb or steam from water on hot coals.

**Signature:**
- **Flags:** `OneWayLatch, MultiKindFilter, ThresholdGauge, RecruitableSpare, SignalSocket, ViewGate, LocalRecipe`.
- **Motifs:** none.
- **Nearest:** paint 33, doormat 29, Sally 29. It matches the mixing family through the recipe and the screen family through the view gate, but weakly.

**Friction:**
- **No motifs at all.** This is the same-tick compression found in Phase 1: the act-at-@1 run puts every onset into one or two adjacent ticks, so the signature loses the very ordering (`Transformed<Occluded`) that distinguishes story 2.
- **Only one signature is reported.** `Extract` runs one intervention, so the puzzle's *multi-path* nature is invisible to it. Two stories would need two signatures.
- **The planner found both, unaided.** The `ViewOccluded` anchor traced the gate back through *both* landmarks, including the recipe-produced one. This was the strongest planner result of the blind round.

## AGY-3: Blind mechanism decode (timing selects the product)

**Run with the given schedule** (`M0 @1 recruit 0`, `M0 @3 recruit 1`; T = 5; 0 refusals):

| t | carrier contents c2 [#0,#1,#2] | c3 / c4 | M1 K0 (#2 present?) / K1 (#1 present?) |
|---|---|---|---|
| 0 | [1,0,0] on c0 | 1 / 0 | both **occluded** |
| 1 | carried into c1 | 1 / 0 | occluded |
| 2 | **[0,0,1]** (R1: in region, c4 empty) | 1 / 0 | occluded |
| 3 | [0,0,1]; R1 held `InputShort` | 0 / **1** | **`+` / `0`** (visible: has #2, no #1) |
| 4–5 | [0,0,1]; R0 held `InputShort` | 0 / 1 | `+` / `0` |

**Event path:** `Occluded@0 (K0, K1) → Action@1 → Carried@1 → Transformed@2 (R1) → Action@3 → RecipeHeld (InputShort)`.

**Counterfactual: `recruit 1` at @1** (asserted):
- `c4` fills at t = 1, which closes R1's gate (`?L1:0`) and opens R0's (`?L1:+`).
- R0 fires at t = 2, so the contents become **[0,1,0]** (`#1`, not `#2`).
- M1 then reads `K0 = 0` / `K1 = +`.

**Roles:**

| Element | Role |
|---|---|
| `#1` (tracked carrier on `c0`) | a container holding one unit of raw material `#0` (in `c2`) |
| `c1` | the processing region (gate `L0` = contents inside `c1`) |
| `c3 → c4` (P1) | a one-shot **switch**: a token moves from "off" (`c3`) to "on" (`c4`); `L1 = c4` count |
| R0 `#0 → #1 ?L1:+` | the "spoiled" product: happens **anywhere** once the switch is on |
| R1 `#0 → #2 ?L0:+ ?L1:0` | the "good" product: needs to be **inside** `c1` **and** the switch still off |
| `L2`, `L3` | publish "has `#2`" and "has `#1`"; `O L2 L3 c4` also exports the switch cell |
| M1 | an observer whose `C 0.2` mirrors the exported switch cell. Both sockets are gated on it (`?L0:+`), so **M1 sees nothing until the switch is on** |

**Why the @1 → @3 gap matters.** The raw material must spend at least one frame inside `c1` with the switch **off** for R1 to win. Switching on at @1 (same tick as the carry) closes that window, and the material is spoiled into `#1` instead. Either way the observer only learns the outcome after the switch, and cannot see the process itself.

**Hypothesis: developing photographic film in a darkroom.**

| Program element | Darkroom |
|---|---|
| `#1` | the film canister |
| `c1` | the darkroom |
| `c3 → c4` | the light switch |
| R1 | film developed in the dark becomes a negative (`#2`) |
| R0 | film exposed to light anywhere is fogged and ruined (`#1`) |
| M1 | the photographer, who can see what they have only once the light is on |

- **The puzzle's rule:** turn the light on *after* development (@3), not with the film just brought in (@1).

**Signature:**
- **Flags:** `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe`.
- **Key motifs:** `Carried<Transformed`, `Entry<Transformed`, `Transformed<…` (the later switch).
- **Nearest:** puddle 64, key 41, jarcrack 39.
- **Counterfactual signature:** **same flags**, motifs reduced. Nearest becomes jarcrack 62.

**Friction:** the **flags cannot distinguish the two branches**. Which recipe fired, and therefore *which product*, is invisible to the signature: `Transformed` is a single event with no recipe identity or product kind. The good and the spoiled outcome differ only in motif density, which is an artefact of timing. A product-kind or which-recipe channel is the missing feature.

## AGY-4: Impossibility trap

**Diff:** `StockDelta M0.c2 #1 0→1`, `KindTransformNeeded M0.c2 #1 0→1`.

**Verdict: impossible in Live.**
- `Plan` returns `Unresolved / NoLegalAction`.
- Diagnosed barriers: **`CarrierErasureHeld`** (primary), **`InputShort`**, `NoLegalAction`.
- The apparent shortcut `recruit 0` is certified **NotReached**: the carrier stays on `c0` (asserted).

**Why:**
- R0 (`#0 → #1`) is local to `c2`, and is *ungated* there. The `#0` it needs rides in the carrier's interior `c1`, which is a different cell.
- The only way to get the `#0` into `c2` is to move the carrier into `c2`. But `C 2 0,0` is a Bag (multi-kind, unordered), so the move is held by `CarrierErasureHeld`.
- The recipe therefore never has input, which is the `InputShort` seen on the all-actuators probe.
- Unpacking the carrier would need a `hold` edit: Containment, i.e. fiat.

**Story:** "drop the sealed lunchbox into the blender to make a smoothie". The blender processes loose fruit, not a box. The contents would have to be taken out first, and nothing in the world does that.

**Signature:**
- **Flags:** `OneWayLatch, OrderedIndividuals, RecruitableSpare, RideAlongCarrier, LocalRecipe`.
- **Motifs:** none.
- **Nearest:** tray 44.

**Friction:** the diagnosis lists *both* barriers without ranking them. The decisive one is `CarrierErasureHeld`, and `InputShort` is its consequence. A causal ordering of barriers (blocked move → starved recipe) would make the diagnosis self-explaining.

---

## Solver friction and blind spots (the high-value findings)

1. **No workaround was needed for any of the 8 puzzles.** The Phase 1 state-diff solver handled every target by lowering it to the clause types the planner already supports: native count clauses, `InRegion`, `ViewOccluded`, and `RecipeFired`. The planner found every minimal story without hints, including AGY-2's recipe-driven occlusion two hops away from the actuator.
2. **Lowering gap: `x<r>` targets.** CODEX-1's "X[0] = 1" is a per-tick firing count. I lowered it as "fired somewhere in 1..T", which is exact only because T = 1. A `RecipeCountAt(r, t, n)` target is missing.
3. **All three authors (including me) chose the same impossibility trap.** CODEX-4, AGY-4 and CLAUDE-4 all rest on `CarrierErasureHeld`. That shows V5's carrier guard is the most "visible" impossibility. The next pack should vary it: `HoldInMotion` cycles, `ContainmentDepth`, `Conservation`, and room traps.
4. **Barrier diagnosis is a set, not a causal chain** (AGY-4). Barriers should be ordered by dependency.
5. **Fingerprint blind spots confirmed on unseen programs:**
   - **Recipe-only worlds collide** (CODEX-1 ≡ trade ≡ wage, 100).
   - **Same-tick compression** removes all motifs (AGY-2), hiding the ordering that separates its two stories.
   - **`Transformed` carries no recipe or product identity**, so AGY-3's good vs spoiled branches have identical flags.
   - **One signature per run** cannot express a multi-path puzzle.
   - **Exact matches show the signature is right about mechanisms:** CODEX-4 ≡ CLAUDE-4.
6. **Previous-frame gates are a physics fact that solvers must know** (AGY-1, CODEX-3, AGY-3). A conversion fires on the frame *after* entering a region. So "passing through" still triggers it, and "switch at the same tick" is too late. The planner got this right automatically; a human reader easily misses it.
7. **Analogue retrieval worked for carrier puzzles:**
   - AGY-1 → puddle 81 and CODEX-2 → puddle 63: both route a carrier.
   - CODEX-3 → garage/jarcrack (≈ 62).

   It was weak for screen and recipe mixes: AGY-2's best match is only 33.

## Verification (exact)

```
$ dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal && dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 302 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   701, Skipped:     0, Total:   701, Duration: 18 s - Gojo.EncodingC.dll (net10.0)
```

- **Totals:** 1,103 / 1,103 green: the Phase 1 total of 1,095 plus the 8 blind-solve tests.
- **Warnings:** a clean rebuild of `Gojo.EncodingC` emits only the 2 pre-existing `Flow/Engine.cs` warnings (CS8714, CS8621). There are 0 in `Vessel/`.
- **Core:** `git diff -- Gojo.Encoding` is empty.
