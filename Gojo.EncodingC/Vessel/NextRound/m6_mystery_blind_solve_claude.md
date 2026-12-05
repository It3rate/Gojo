# M6 Phase 2: blind round-robin evaluation by Claude (CODEX-M1–M5, AGY-M1–M5)

I solved all 10 mysteries blind, with no keys and without opening other worktrees, live on the frozen Core `VESSEL-5`. `git diff -- Gojo.Encoding` is empty.

**How it was run.** Everything runs in `Gojo.EncodingC/Vessel/VesselM6BlindSolveTests.cs`, which has 11 tests: a `Probe_All` printout plus one assertion test per mystery. The tools are the ones from Phase 1:
- **`VesselM6MysteryExplorer.Audit`** runs both methods against **the same lowered goal**:
  - the smart path: `VesselStateDiffExplorer.Solve`, which calls `VesselPlanner.Plan` (Live);
  - bounded brute force: every `recruit` / `cut` sequence on the tick grid the puzzle states, each certified by `VesselCertify.Path`.
- **`Discriminate`** does the forensics.
- **The M3/M5 work** uses `VesselEventPath.FromCertificate` and `VesselSkeleton.Extract`.

**Story identity.** A story is a set of actuations. Tick placements of the same set count as variants of one story.

## Summary

| Mystery | Smart planner | Brute force | Verdict |
|---|---|---|---|
| CODEX-M1 | ✓ | ✓ | 4 endings; hidden set = `{recruit 0, recruit 1}` @1 |
| CODEX-M2 | ✓ (2 stories) | ✓ (2) | identical ends; witness `M0.c1` (or `c2`) at **t1** |
| CODEX-M3 | ✓ on Bank-B | ✓ | **Bank-B** only; `recruit R0` at @1 **or** @2 (evidence-identical); Bank-A is a flag-identical decoy |
| CODEX-M4 (stress) | **✗ NoLegalAction** | ✓ `cut R0 @1` | planner blind spot: *preventing* a recipe |
| CODEX-M5 | — | witness program | decoded; my hypothesis program reproduces **every row and the exact signature hex** |
| AGY-M1 | ✓ | ✓ | 12 endings; hidden set = `{recruit 0, recruit 2}` |
| AGY-M2 | ✓ (2 stories) | ✓ (2) | end witness `M0.c0#0` |
| AGY-M3 | — | snippet replay | **Bank-C** only; `M0@1 recruit 0 + M1@4 recruit 0`; Bank-D is a flag-identical decoy |
| AGY-M4 (stress) | **✗ NoLegalAction** | ✓ `recruit 0 + recruit R1` | planner blind spot: *freeing room* with a spare recipe |
| AGY-M5 | — | witness program | decoded; my hypothesis program reproduces **the full path, flags, listed motifs and totals** |

- **Smart vs brute.** The smart planner solved **6 of the 8** start→goal mysteries. Brute force solved all of them.
- **No contradictions.** The planner never certified a story that brute force rejected.
- **Both M4 stress probes broke the planner,** each for a **different** reason. Neither reason is the carrier-region blind spot I reported in Phase 1.

---

## CODEX-M1: many endings, so deduce the branch

**Endings.** With grid {1} and depth ≤ 2 there are **4 reachable endings**, written as `N` per cell:

| Ending | Actions |
|---|---|
| `[1,0,1,0]` | none |
| `[0,1,1,0]` | `recruit 0` |
| `[1,0,0,1]` | `recruit 1` |
| `[0,1,0,1]` | both |

`cut` is a no-op on the spare pipes.

**Clues:** `c1 = 1` and `c3 = 1` at t1.

**Answer: a unique minimal story, `M0@1 recruit 0 + M0@1 recruit 1`.**
- The planner and brute force agree (11 certifications).
- **Event path:** `Action@1 Action@1 Transferred@1(P0,1) Transferred@1(P1,1)`.
- **Unobserved side-effects:** both source cells `c0` and `c2` are empty.

## CODEX-M2: ambiguous, so enumerate the stories and find a discriminator

**Stories.** With grid {1,2} there are **2 minimal stories**. The planner and brute force agree.
- `M0@1 recruit 0`: `Action@1 Transferred@1(P0) Transferred@2(P2)`.
- `M0@1 recruit 1`: `Action@1 Transferred@1(P1) Transferred@2(P3)`.
- Recruiting at @2 is too late: the unit would arrive at t3, after the horizon.

**End states:** **identical** (`[0,0,0,1]`). No observation at t2 can separate the stories.

**Minimal discriminating observation: `M0.c1` at t1** (1 vs 0); `M0.c2` at t1 works equally. The explorer finds this automatically. The stories also differ in the event path, but only by pipe identity.

## CODEX-M3: hidden-mechanism lookup

**Lookup** (static `VesselSkeletonSignature` flags). The observation is "2·#0 and 1·#1 consumed, 1·#2 produced, one batch, cross-cell". Structurally that means a multi-input, contracting, cross-cell recipe.

| Bank | Flags | Shortlisted? |
|---|---|---|
| A | `LocalRecipe, RecipeContracting, RecipeMultiInput, RecipeCrossCell, RecruitableRecipe` | **yes (decoy)** |
| B | *identical to A* | **yes** |
| C | `…RecipeContracting, RecipeCrossCell…` (no MultiInput) | no |
| D | `…RecipeNeutral, RecipeMultiInput…` (3 out) | no |
| E | `OneWayLatch, MultiKindFilter, RecruitableSpare` (a pipe, not a recipe) | no |

The flags shortlist 2 of 5. **A and B cannot be told apart by flags**, because the stoichiometry is coarsened to "contracting multi-input".

**Replay** (depth ≤ 1, grid {1,2}). Only one bank reproduces the evidence:

| Bank | Result after its recipe or pipe runs |
|---|---|
| A | leaves `c0 = [1,0,0]` (the 1:1 inputs leave one #0) |
| **B** | **only match**: `c0 = [0,0,0]`, `c1 = [0,0,1]`, 1 batch |
| C | leaves #1 in `c0` |
| D | yields 3·#2 |
| E | moves #1, fires no recipe |

**Answer: Bank-B, `recruit R0`.**
- **Schedules:** recruiting at @1 and at @2 *both* reproduce the identical t2 evidence with exactly one batch. A spare recipe fires in the same tick it is recruited.
- **Discriminator:** `M0.c0` at **t1** (`[0,0,0]` vs `[2,1,0]`).
- **Story:** an assembly bench combines two of one part and one of another into a single product in the output tray.

## CODEX-M4: stress probe

**World:** an *active* recipe `R 0 -> 1` moves 1 unit from `c0` to `c1` at t1. **Goal:** no R0 firing in ticks 1–2.

**Results:**
- **Smart planner: `Unresolved / NoLegalAction`.** That holds both when the goal is phrased as `Not(OccursIn(RecipeFired))` and when it is phrased as the equivalent stock goal (`c0 ≥ 1`, `c1 = 0`).
- **Brute force: `M0@1 cut R0`**, unique. Only a cut at **t1** works, because the recipe fires at t1. Event path: `Action@1`; the stock never moves.

**Root cause.** The binder has *cut* anchors for active **pipes**: Phase 1's "keep the tank" world, which cuts an active drain, was planned. It has **no anchor that cuts an active recipe**.
- A negated `RecipeFired` reading produces no actuator.
- For the stock form, the only unmet pressure is the recipe's own consumption, which is not traced back to `cut R0`.
- The barrier report then shows `R0:InputShort`. That is from *after* the firing, so it is misleading as a diagnosis.

**Missing capability:** an anchor for preventing or suppressing a recipe (`RecipeFired` negated → `cut R<r>` before the first payable tick).

## CODEX-M5: event path only

**Decoded rows** (`tick kind machine A B`, read through the `VesselEventStepKind` enum):

| Tick | Event | Meaning |
|---|---|---|
| t0 | `Occluded(M1, K0, gate 0)` | the observer starts blind |
| t1 | `Action(M0)` | one actuation |
| t1 | `Carried(M0, parcel 28 → c1)` | a tracked *carrier* moves into cell 1 |
| t2 | `Transformed(M0, R0, ×1)` | one conversion batch |
| t2 | `ViewRestored(M1, K0)` | the observer's view opens in the same tick |
| t3 | `RecipeHeld(M0, R0, InputShort)` | the recipe has run out of input |

**Signature decode:**
- **Flags** `0x1EC64` = `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe, RecipeExpanding`.
- **Reveal mask** `0x400367` = "a reveal occurred", plus `Entry`, `Exit`, `FlowAccepted`, `ThresholdCrossed`, `Filled`, `Carried` and `Occluded` before the reveal (bits 0, 1, 2, 5, 6, 8 and 9).

**Totals:**
- `c0 1→0` and `c1 0→1`: the carrier moved.
- `c2 1→2`: the carrier's riding contents doubled, which is an expanding 1→2 conversion.
- `K0` goes from `15` (unread) to `8` (`+`).

**What the evidence proves:**
1. One lever moved a carrier holding one unit into a destination.
2. Exactly one conversion happened, one tick after arrival. That timing is consistent with a gate on the carrier's region, read from the previous frame.
3. It expanded 1 unit into 2 (`RecipeExpanding`, and `c2` went 1→2).
4. The recipe stays within one cell (**no** `RecipeCrossCell`). The conversion happened inside the carried contents.
5. The observer's view opened in the same tick as the conversion, and the word read is `+`.

**Conjecture, checked live.** I wrote a witness program and asserted it in `CodexM5_WitnessProgramReproducesRowsAndSignatureExactly`. Under `M0@1 recruit 0` it reproduces **every event row and the exact signature hex `1EC64 2104200010821000000108210420 400367`**:
- carrier `#28` holds 1·#0;
- a pipe goes `c0 → c1`;
- `R 2#0 -> 2#1:2 ?L0:+` with `L0` = "contents inside `c1`";
- the observer mirrors the contents cell and can see the "product exists" lane only once a product exists.

**Story:** a jar with a single seed or kernel is put into a warm box. Inside, it pops or sprouts into a doubled volume. The observer, who could not tell anything before, now sees a positive "it has happened" reading.

**Fundamentally unknowable** without the wiring:
1. **Why the view opened.** Was it the product's existence, the carrier's arrival, or a third cell that changed in the same tick? Gate polarity and the gated cell are invisible. My witness gates on the product; a gate on arrival, read one frame late, would give the same rows.
2. **What the observer actually reads.** The `+` could be "product > 0", "carrier present", and so on.
3. **The kinds:** what #0 and #1 are, and whether the product is a new kind at all.
4. **Capacities, the region identity, and whether other dormant levers existed.**
5. **Whether `c2` is the carrier's interior or a cell that merely moved with it.**

## AGY-M1: many endings

**Endings.** With grid {1..4} and depth ≤ 2 there are **12 distinct reachable final states**.

**Clue:** `c3#3 ≥ 1` at t4.

**Answer: a unique minimal story, `M0 recruit 0 + M0 recruit 2`.**
- There are 12 certified tick variants; the representative is both at @1. The planner and brute force agree (761 certifications).
- **Event path:** `Action@1 Action@1 Carried@1(#1 → c1) Transferred@1(P2, #1 feed) Transformed@2(R0: #0+#1 → #3) RecipeHeld@2..4`.

**Forensic side-effects:**
- The carrier ended in **region `c1`**, not `c2`.
- Feed cell `c4` is **drained** (`0`).
- Feed cell `c5` is **untouched** (one #2).
- `c3 = [0,0,0,1]`.
- `R1` (the #2 route) never ran.

## AGY-M2: ambiguous

**Stories.** There are **2 minimal stories**. The planner and brute force agree, with 3 tick variants each.
- `recruit R0`: `Action@1 Transformed@1(R0) RecipeHeld@2,3`. End: `c0 = [0,0,0]`, `c1 = [2,0,0]`, `c2 = [0,0,1]`.
- `recruit R1`: `Action@1 Transformed@1(R1) RecipeHeld@2,3`. End: `c0 = [1,1,0]`, `c1 = [0,0,0]`, `c2 = [0,0,1]`.
- In both, `M1.K0 = +`, because the observer reads "product exists" in both.

**Minimal discriminating observation: `M0.c0#0` at t3** (0 vs 1). This is a single end-state observation, so no intermediate tick is needed.
- Other side-effects that also separate the stories: `c0#1`, `c1#0`, and the per-recipe firing counts.

## AGY-M3: hidden-mechanism lookup

**Lookup:**
- **Pre-M6 flags** (bits 0–15): **all 5 banks match** the observed flags, so the shortlist is 5 of 5 and useless.
- **M6 recipe-shape flags:** the shortlist is **Bank-C and Bank-D**, both `RecipeNeutral`.
  - A is `RecipeExpanding`.
  - B is `Contracting + MultiInput`.
  - E is `Expanding + Neutral + CrossCell`.
- So the upgrade cut the shortlist from 5 to 2. **Bank-D is a flag-identical decoy.**

**Replay.** I searched every Live schedule up to depth 2 over ticks 1–6, horizon 6, for an *exact* event-path match.
- **Bank-C is the only match**, after 391 replays.
- Every other bank, including the decoy D, has 0 hits:
  - D's observer has no pipe, so it can never produce the `Action(M1)` / `Transferred(M1)` / `ViewRestored` at t4;
  - D's horizon is also 5.

**Schedule: `M0@1 recruit 0`, then `M1@4 recruit 0`.**
- On replay, the listed motifs (`Carried≺Transformed`, `Transformed≺Entry`) and the reveal motifs (`Carried`/`Occluded`/`Transformed ≺ Revealed`) are all present (asserted).

**Story:** a tray of two raw items is carried into the oven at t1, and they bake one per tick (t2, t3). The observer, who was out of the room, comes back at t4 and sees the finished product. Then the recipe idles for lack of input.

## AGY-M4: stress probe

**World:**
- A carrier with full contents (`c2`: cap 3, holding `2·#0 + 1·#1`) can be carried into region `c1`.
- `R0` is an expanding conversion `1·#0 → 2·#2`, gated on the region.
- `R1~` is a spare recipe that moves `#1` out to `c3`.

**Goal:** `c2#2 ≥ 2` at t5.

**Results:**
- **Smart planner: `Unresolved / NoLegalAction`.**
  - Its forks only ever re-recruit the carrier pipe P0 (`@1`, then `@1+@2`), blocked by `ShortAtSource` on P0.
  - It **never tries `recruit R1`** (asserted).
  - Its barrier report correctly names `R0: RoomShort`.
- **Brute force: `M0 recruit 0 + M0 recruit R1`**, unique, with 16 tick variants.
  - Path: `Carried@1 → Transformed@1(R1: #1 out) → Transformed@2(R0: 1·#0 → 2·#2) → RecipeHeld@3..5 (RoomShort)`.
  - End: `c2 = [1,0,2]`.

**Root cause.** The goal recipe is blocked by **room** in a cell. The cure is to *remove* something from that cell, and the only remover is a **spare recipe**.
- The binder anchors `RoomShort` to drain pipes and to the recipe's own gate, but **not to recruiting a recipe whose inputs empty the blocked cell**.
- Recipe-to-recipe causal chains (one recipe makes room for, or feeds, another) are a missing anchor class.
- The `ShortAtSource` fixation on an already-recruited pipe shows up again here. It is the same wasted-fork pattern I reported in Phase 1.

## AGY-M5: event path only

**Proven by the event path, signature and totals:**
1. The observer is blind from t0.
2. **t1:** one lever moves a tracked carrier (`#5`) into cell 1.
3. **t2:** a recipe is **held for room** (`RoomShort`), even though its gate is open. It had inputs, but its expansion had no space.
4. **t3:** a second lever opens a **kind-filtered** pipe (`MultiKindFilter`). It moves 1 unit out, and **in the same tick** the recipe fires once.
5. **t4–t6:** the recipe is held for room again, because the expansion refilled the freed space.
6. **t5:** the *observer's* own lever moves a unit inside M1, and the view reopens, reading `+`.
7. **Totals:** 4 → 5. That is exactly one 1→2 expansion (`RecipeExpanding`, with no other source).

**Conjecture, checked live.** I wrote a witness program and asserted it in `AgyM5_WitnessProgramReproducesPathFlagsAndTotals`. Under `M0@1 recruit 0, M0@3 recruit 1, M1@5 recruit 0` it reproduces **the full 13-step path exactly**, plus the full flag set, all 7 listed motifs, all 5 listed reveal motifs, and the 4 → 5 totals:
- a carrier whose contents are full (`2·#0 + 1·#1`, cap 3);
- an expanding `#0 → 2·#2` recipe gated on the region;
- a `#1`-filtered drain;
- an observer who is away until their own lever brings them back.

**Story:** a lunchbox packed full (two dough balls and a cold pack) goes into the proofing oven. The dough can't rise while the box is full. Someone takes out the cold pack, so one ball rises and fills the box again. The baker, who was away, comes back and sees risen dough.

This witness is structurally *the AGY-M4 world plus an observer*. I expect the author built it that way, but that is a guess.

**Fundamentally unknowable:**
1. **The identities.** The kinds, which unit left (only that it passed a kind filter), and where it went (inside M0? its bulk counts are not given).
2. **Capacities.** The event path proves a room limit exists, but not its size.
3. **Why the view reopened.** The observer's lever moved *something* inside M1. Whether that is "walking back in", "switching on a light" or "opening a hatch" is not determined.
4. **What `+` refers to:** "product exists", "carrier inside", or "count > 0" of anything.
5. **Whether the second lever was chosen to free room** (an agent's intent), or just happened. Event paths carry no intent.

---

## What's missing: lookup and solver lessons learned

1. **Two new planner blind spots,** each found only through brute force on a peer's M4:
   - **Suppression (CODEX-M4).** There is no anchor that *cuts an active recipe* to prevent a firing. Pipe cuts are anchored; recipe cuts are not. A negated `RecipeFired` goal is dead on arrival.
   - **Recipe-to-recipe enabling (AGY-M4).** A `RoomShort` (and, by symmetry, an `InputShort`) on recipe R is never back-chained to *recruiting another recipe* that changes R's cell.
   - Together with my Phase 1 finding (a view goal → recipe → region gate → carrier), the planner's weak area is now clear: **chains that pass through recipes**.
2. **`ShortAtSource` fixation is systematic.** It occurred in AGY-M4 and CODEX-M3 Bank-E, as well as all of Phase 1's stress worlds. The planner re-recruits an idempotent, already-spent pipe at later ticks and burns its subgoal depth. Filtering spent-source pressures on already-recruited pipes is a cheap, high-value fix.
3. **Barrier reports can mislead about timing.** CODEX-M4 reported `R0: InputShort` *after* the unwanted firing. Barriers need a tick and a "before or after the goal window" flag to serve as explanations.
4. **The upgraded recipe-shape flags are a real lookup gain:**
   - AGY-M3's flag shortlist went from **5 to 2** of 5;
   - CODEX-M3's went to **2** of 5.

   Both remaining decoys are *exactly* flag-identical, and differ only in stoichiometry or in having an observer lever. **Replay was always the decider.** The next useful index feature is **exact stoichiometry**: input and output counts per recipe, which would split CODEX-M3's A and B.
5. **Event-path-only reconstruction is surprisingly constrained.** For both M5 puzzles a small hand-built witness reproduces the evidence **exactly**, in CODEX-M5's case including the signature hex.
   - **What a witness proves:** the story is *consistent*.
   - **What it does not prove:** that the story is *unique*. Gate polarity, the observer's watched lane, and kind identities remain underdetermined.
   - A "witness enumeration" tool could quantify that ambiguity: generate small programs and count how many match.
6. **Tick-placement ambiguity is common and harmless** (CODEX-M3 at @1 vs @2, and the variant counts in AGY-M1, M2 and M4). When it matters, the explorer's intermediate-tick witness separates the variants.

## Verification (exact)

```
$ dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal && dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 319 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   729, Skipped:     0, Total:   729, Duration: 21 s - Gojo.EncodingC.dll (net10.0)
```

- **Totals:** 1,131 / 1,131 green. That is the Phase 1 total of 1,120 plus the 11 blind-solve tests.
- **Warnings:** a clean rebuild emits only the 2 pre-existing `Flow/Engine.cs` warnings. There are 0 in `Vessel/`.
- **Core:** `git diff -- Gojo.Encoding` is empty.
