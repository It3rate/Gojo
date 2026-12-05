# M6 Blind Mystery Pack — CLAUDE — PRIVATE GROUND-TRUTH KEY (Phase 2 grading only)

**How the answers were verified.** Every answer below was checked live on the frozen Core `VESSEL-5` by `Gojo.EncodingC/Vessel/VesselM6PackTests.cs` (`M1_…` to `M5_…`). The tests use:
- **`VesselM6MysteryExplorer.Audit`** — this runs both methods on the same lowered goal:
  - smart: `VesselStateDiffExplorer.Solve`, which calls `VesselPlanner.Plan` (Live, `MaxSteps 4`, `MaxResults 8`);
  - brute force: every Live `recruit`/`cut` sequence up to depth 2 over ticks `1..T`, each one certified by `VesselCertify.Path`.
- **`VesselM6StructuralLookup`** for the lookup puzzle (M3).

**What "story" means here.** A story is a set of actuations. Tick placements and reorderings of the same actions are counted as variants of one story, not as separate stories.

---

## CLAUDE-M1 — "The crate went through the oven to the shelf"

**English story.** M0 is a bakery back room.
- **The crate:** tracked carrier `#5` (kind 0) stands at the hub (`c0`). Its contents (`c4`) are one unit of raw dough (kind 0), riding on it.
- **Destinations:** the oven (`c1`), the shelf (`c2`) and the bin (`c3`).
- **Levers:**
  - P0: hub → oven
  - P1: hub → shelf
  - P2: oven → shelf
  - P3: hub → bin
- **Baking:** `R0` bakes dough into bread (kind 1). It only works while the contents are inside the oven, because `L0` is the oven-region gate.

**Reachable endings.** There are 6, found by the census over every Live schedule of depth ≤ 2 with ticks 1–3:

| Ending | Crate at | Contents | Story |
|---|---|---|---|
| 1 | hub | raw | nothing happens (baseline; `cut 0` is a no-op) |
| 2 | oven | **baked** | `recruit 0` |
| 3 | shelf | raw | `recruit 1` |
| 4 | bin | raw | `recruit 3` |
| 5 | shelf | **baked** | `recruit 0 + recruit 2` |
| 6 | oven | raw | `recruit 0 + cut R0` (the oven switched off) |

**Secret branch:** ending 5.

**Answer:**
- **Hidden actions (unique minimal story):** `M0 recruit 0` and `M0 recruit 2`, both at tick 1.
- **Agreement:** the planner returns the same single story, and brute force finds only this one (1,351 certifications).
- **Event path:** `Action@1 Action@1 Carried@1(#5 → c1) Carried@2(#5 → c2) Transformed@2(R0)`.

**Why the clues force it.**
- `c4#1 ≥ 1` means the dough was baked. Only the oven can do that, so P0 must have been used.
- `c1 = 0` means the crate is no longer in the oven. The only way out of the oven is P2, to the shelf.

**Subtlety.** The bread bakes at tick 2, *as the crate leaves*. The region gate reads the previous frame, so the carrier's single tick in the oven is enough.

**Grading:**
- **Full marks:** both levers, the order "into the oven, then on to the shelf", and the endings census (at least 4).
- **Partial:** naming only `recruit 0`.

---

## CLAUDE-M2 — "Which way did the runner come?"

**English story.** A single runner (1 unit) starts at `c0` and finishes at the goal `c4`.
- **Short route:** `c1`, one hop.
- **Long route:** `c2 → c3`, two hops.
- Each route's first gate is a dormant lever (`recruit 0` for the short route, `recruit 1` for the long one). The rest of each route is always open.

**All minimal stories (2):**

| Story | Event path | Arrives |
|---|---|---|
| 1. `M0 recruit 0` @1 | `Action@1 Transferred@1(P0) Transferred@2(P2)` | tick 2 |
| 2. `M0 recruit 1` @1 | `Action@1 Transferred@1(P1) Transferred@2(P3) Transferred@3(P4)` | tick 3 |

The planner and brute force agree on both.

**End states.** They are **identical** at t = 5, and identical at every tick from 3 on. No end-state observation can separate the two stories.

**Discriminating observation.** Only an intermediate tick works:
- at **t = 1**, either `M0.c1` (1 vs 0) or `M0.c2` (0 vs 1);
- or at **t = 2**, `M0.c3` (0 vs 1). This is the latest tick that still works, and it is the one the explorer picks automatically.
- The *event path* also separates the stories, by pipe identity and by arrival tick.

**Grading:**
- **Full marks:** both stories, plus "end states identical", plus an intermediate witness at t = 1 or t = 2.
- **Zero** for proposing an end-state discriminator.

---

## CLAUDE-M3 — "Develop in the dark, then switch the light on"

**Secret:** **Bank-A**, under the schedule `M0@1 recruit 0`, then `M0@2 recruit 1`.

**English story (Bank-A).** A darkroom tray.
- Two sheets of film (kind 0) sit in the stock box (`c0`). P0 feeds one sheet per tick into the developer tray (`c1`).
- The light switch is a token that moves from `c2` to `c3` (P1). `L1` = light on.
- **`R0`:** film becomes a negative (kind 1), but only while film is in the tray **and** the light is off.
- **`R1`:** film becomes fogged (kind 2), whenever the light is on.
- **The observer (M1):** can see the "negative exists" lane (`L2`) only once the light is on, because their mirror of `c3` is gated `?L0:+`.

**What happened under the secret schedule:**
1. **t1:** sheet 1 is fed into the tray.
2. **t2:** sheet 1 develops into a negative, the light is switched on, and sheet 2 is fed in.
3. **t2:** the view reopens (`ViewRestored@2`).
4. **t3:** sheet 2 fogs.
5. **End totals:** `[1,1,1]` = 1 unused, 1 negative, 1 fogged.

**Verified lookup** (`M3_HiddenMechanismLookup`):

| Bank | Score | Static flags equal | Replay verified |
|---|---|---|---|
| **A** | **44** | yes | **yes** (found after 26 replays: `M0@1 recruit 0 + M0@2 recruit 1`) |
| B (decoy) | 42 | **yes, identical flags** | no (154 replays) |
| E | 36 | no | no |
| C | 15 | no | no |
| D | 3 | no | no |

**Decoy analysis.**
- Bank-B differs from A only by one gate term: its `R0` lacks `?L1:0`, so its film develops even with the light on.
- The static flags cannot tell them apart. Motifs separate them only weakly (44 vs 42). **Replay is what rejects B.**
- **With the flags hidden** (motifs and event kinds only), the scores are A 35, **E 35 (a tie)**, B 33. Bank-A comes first only because ties are broken by bank order. That is a lookup collision with an unrelated relay machine. Replay still verifies only A.

**Grading:**
- **Full marks:** Bank-A, the exact schedule (feed at 1, light at 2), the story "develop, then expose", **and** naming B as a flag-identical decoy.
- **Partial:** Bank-A without the schedule.

---

## CLAUDE-M4 — Stress probe: the planner fails, brute force succeeds

**English story.** A seed tray on a cart.
- **The cart:** carrier `#6`, carrying one seed (kind 0). It is wheeled from the porch (`c0`) into the greenhouse (`c1`) by P0.
- **Germination:** `R0` turns the seed into a sprout (kind 1), but only while it is inside the greenhouse (`L0` = region gate).
- **The blind:** P1 raises it, moving a token from `c3` to `c4`.
- **The observer (M1):** reads "a sprout exists" (`L2`), but only while their mirror of `c4` shows the blind raised.

**Goal:** `M1.K0` reads `+` at t = 5.

**Verified results** (`M4_Stress_SmartFails_BruteForceSucceeds`):
- **Smart planner:** `Unresolved / DepthExceeded`, 16 forks.
- **Brute force:** **1 story, depth 2:** `M0 recruit 0` + `M0 recruit 1`.
  - 20 tick and order variants, all certified.
  - Found with 276 certifications.
  - Example path, both at @1: `Occluded@0 Action@1 Action@1 Carried@1(#6 → c1) Transferred@1(P1) ViewRestored@1 Transformed@2(R0) RecipeHeld@3..5`.
- **Each lever alone:**
  - `recruit 0` alone gives `Unresolved`: the sprout exists, but the view stays occluded.
  - `recruit 1` alone gives `NotReached`: the view is open, but there is no sprout.

**Why the planner fails.** This was reproduced in the trace.
1. The goal is a `SocketWordIn` on a screenable socket. The binder anchors the **view gate**, so the planner recruits P1 (the blind).
2. The remaining unmet pressure it reads is `ShortAtSource` on P1 itself: the token is already spent.
3. The planner keeps re-recruiting P1 at later ticks (@2, @4, @5) until the subgoal depth runs out.
4. **It never anchors P0.** The producer of the watched lane (`L2`, which counts `c2#1`) is a recipe gated on a **carrier region** landmark (`L in 2 1`). The upgraded upstream-producer anchors back-chain *count* gates (bulk pipes) and `x`/`z` recipe counters, but not a region gate whose cure is moving a carrier.

**Controls** (in `VesselM6MysteryTests.A3_…`):
- The *same* reveal goal with a **bulk**, count-gated producer is solved by the planner.
- The *same* carrier recipe with a **stock** goal is also solved, through the kind-transform → `RecipeFired` anchor.
- So the blind spot is specifically the **view-goal → recipe → region-gate → carrier** chain.

**Grading:**
- **Full marks:** "smart fails (DepthExceeded), brute force finds `recruit 0 + recruit 1`", plus a mechanism explanation: the fixation on the reveal lever and the missing region-gate back-chain.

---

## CLAUDE-M5 — The kettle that fogged the window

**Hidden program:**
```
V 5
T 9
M #2
C 3 3,0
C 3 0,0
C 4 0,0
C *
P~ 0-1 1
P 2-3 1
L n1#0 0
R 1#0 -> 2#1:2 ?L0:+
L n0 0
O L1 c2
M #2
C 0.1
L n0 0
K 0.0 ?L0:0
```

**Secret action:** `M0@1 recruit 0`.

**English story.** A kitchen with a window.
- **Water:** a jug (`c0`) holds 3 units of water (kind 0). The one action opens the tap: P0 pours 1 unit per tick into a hot pot (`c1`).
- **Boiling:** while there is water in the pot, `R0` boils 1 water into **2** units of steam (kind 1). The steam goes into the room air (`c2`), so this is an expanding, cross-cell recipe.
- **Venting:** the air vents steam outside (the exterior `C *`) at 1 per tick, through an always-open window gap (P1).
- **The observer (M1):** looks out of the window at the jug's level (lane `L1`). The window fogs while any steam is in the air (`?L0:0` on M1's mirror of `c2`).

**Causal sequence:**
1. **t1:** pour.
2. **t2–t4:** 3 boils, producing 6 steam in total; the air peaks at 4.
3. **t2:** the window fogs (`Occluded@2`).
4. **t3–t8:** steam vents out, 1 per tick.
5. **t8:** the air is clear and the view returns (`ViewRestored@8`).
6. **End:** all water is gone, every unit of steam has left the bounded world, and M0's bounded totals are `[0,0]`.

**What a solver should be able to infer from the event path alone:**
- One actuation opened a flow.
- Pipe 0 delivers 3 units, one per tick, at t1–t3.
- A recipe fires 3 times, each one tick after a delivery.
- A second, always-open pipe 1 drains for 6 ticks (t3–t8). That is 6 units, which matches an expanding 1→2 recipe across 3 firings. `RecipeExpanding` and `RecipeCrossCell` confirm this.
- The observer's view closes in the same tick as the first conversion (`Transformed@2`, `Occluded@2`), and reopens at t8, the tick the last vented unit leaves.
- `ExteriorSink` explains why the bounded totals drop to 0.

**Fundamentally unknowable without the wiring:**
1. **What the observer was looking at.** The watched lane is the jug level, but any lane would produce the same `Occluded` / `ViewRestored` pair.
2. **Why the view closed.** It could be because a product *exists* somewhere (the gate polarity `?L0:0` on a mirror cell), or because some count crossed a threshold. Even *which cell* gates the view is unrecoverable.
3. **Which cells the recipe reads from and writes to.** That it is the drained cell is inferred from timing, not seen.
4. **Capacities.** Was the pot or the air ever full?
5. **Units versus kinds.** The vented units cannot be distinguished as steam rather than something else.
6. **Domain identity.** Kettle and window, a smoke-filling room, or a fog machine all have the same structure.

**Grading:** accept any "a poured supply is converted into an expanding, observation-blocking product that later drains away" story. Full marks require the 3 → 6 stoichiometry inference and at least 3 genuine unknowables.
