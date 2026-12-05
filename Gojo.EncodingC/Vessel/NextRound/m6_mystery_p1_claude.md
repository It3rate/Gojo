# M6 Phase 1 — Claude: multi-ending narrative explorer, planner blind spots, structural lookup

**Baseline and constraints:**
- **Baseline:** `285d8f73` plus the 4 above-Core tightening upgrades, as delivered in this worktree.
- **Core is frozen:** `git diff -- Gojo.Encoding` is empty.
- **No English in the logic:** nothing in the solver or lookup uses English. Observables, stories, lookup and verification are all integer tuples read from Core snapshots, event paths and signatures.

**Result:** **1,120 / 1,120 green**. That is 402 Core + 718 EncodingC: the 1,106 baseline plus 14 new tests. There are 0 Vessel warnings.

| File | What |
|---|---|
| `Gojo.EncodingC/Vessel/VesselM6MysteryExplorer.cs` | `VesselM6MysteryExplorer` (brute force, stories, observables, discrimination, audit) and `VesselM6StructuralLookup` (fingerprints, similarity, replay verification, ranking) |
| `Gojo.EncodingC/Vessel/VesselM6MysteryTests.cs` | Part A: the smart-vs-brute table over 13 worlds, plus 5 assertion tests, 3 of them stress probes |
| `Gojo.EncodingC/Vessel/VesselM6LookupTests.cs` | Part B: a 15-program bank, a runnability and stability test, and the lookup benchmark in two query modes |
| `Gojo.EncodingC/Vessel/VesselM6PackTests.cs` | Part C: machine verification of CLAUDE-M1 to M5 |
| `NextRound/m6_mystery_blind_pack_claude.md` / `…_key_claude.md` | The public pack and the private key |

---

## Part A — Narrative explorer

**Components:**
1. **Smart:** `VesselStateDiffExplorer.Solve`, which calls `VesselPlanner.Plan` (Live, `MaxSteps 4`, `MaxResults 8`).
2. **Brute force (`BruteForce`):**
   - **Vocabulary:** every declared Live actuation. That is `recruit` for spare pipes and recipes, and `cut` for every pipe and recipe.
   - **Enumeration:** sequences of depth 1..D over ticks 1..T, with non-decreasing ticks and no repeated actuation. Each sequence is certified by `VesselCertify.Path` against **the same lowered goal** the planner used.
   - **Minimality:** stories are grouped by action *set*; tick and order variants are counted, not listed. A set is skipped if it contains an already-reached smaller set, so only minimal stories are new.
3. **Story object (`VesselMysteryStory`):** the actions, the certified `VesselEventPath` (including `Transferred` and `ViewRestored`), and the full pressure trace.
4. **Forensics (`Discriminate`).** Observables are `CellKind`, `ParcelCell`, `SocketWord`, `SocketOccluded` and cumulative `RecipeCount`, read at any tick. The search for a discriminator goes in this order:
   1. end-state **side-effects** (every observable that differs at `T`);
   2. a single end witness that separates **all** stories;
   3. otherwise an end-witness pair;
   4. otherwise the **latest intermediate tick** that has a single separating observable;
   5. otherwise a verdict of `ObservationallyIndistinguishable`. Whether the event paths still differ is reported separately.

### Smart planner vs brute force

This is the exact output of `A0_SmartVsBruteForce_Table`, with brute-force depth ≤ 2.

| World | Smart | Brute minimal stories (depth) | Certs | Missed by smart | Discrimination |
|---|---|---|---|---|---|
| dose (recruit, then cut) | Certified | `cut 0 ; recruit 0` (2) | 36 | — | unique |
| keep (cut an active drain) | Certified | `cut 0` (1) | 5 | — | unique |
| relay (lever in M0 gates M1's pipe) | Certified | `M0 recruit 0` (1) | 41 | — | unique |
| corridors (2 routes, same end) | Certified, 2 stories | `recruit 0` \| `recruit 1` (1) | 121 | — | end states identical; witness `M0.c1@t1` |
| twin pipes (2 identical levers) | Certified, 2 stories | `recruit 0` \| `recruit 1` (1) | 13 | — | **INDISTINGUISHABLE**; only the lever index in the event path differs |
| bag trap (carrier into a Bag) | Unresolved / NoLegalAction | none (depth ≤ 2) | 16 | — | — |
| many endings (CLAUDE-M1) | Certified | `recruit 0 ; recruit 2` (2) | 1,351 | — | unique |
| ambiguous routes (CLAUDE-M2) | Certified, 2 stories | `recruit 0` \| `recruit 1` (1) | 286 | — | end states identical; witness `M0.c3@t2` |
| reveal, **bulk** producer (control) | Certified | `recruit 0 ; recruit 1` (2) | 406 | — | unique |
| carrier recipe, **stock** goal (control) | Certified | `recruit 0` (1) | 41 | — | unique |
| **STRESS:** reveal, **carrier** producer (CLAUDE-M4) | **Unresolved / DepthExceeded** | `recruit 0 ; recruit 1` (2) | 276 | **yes** | unique |
| **STRESS:** reveal, carrier plus spoil recipe | **Unresolved / DepthExceeded** | `recruit 0 ; recruit 1` (2) | 406 | **yes** | unique |
| **STRESS:** darkroom (peer AGY-3 world, goal `K0 = +`) | **Unresolved / DepthExceeded** | `recruit 0 ; recruit 1` (2) | 406 | **yes** | unique |

**Summary:**
- **The two methods agree on 10 of 13 worlds.** In every world, the planner never certified a story that brute force could not reproduce. That is asserted: `SmartOnly` is empty for all 13.
- **Positive surprises.** The planner handles all of these:
  - non-monotonic *recruit-then-cut* (dose, which needs the amount to be exactly 2 at t3 **and** at t5);
  - *cutting an active drain*;
  - a *cross-machine relay*, where M0's lever changes a word that gates M1's pipe;
  - the timing-gap *bulk* reveal (feed at 1, switch at 2).

  In M5 I had expected these to be blind spots. The upgraded binder covers them.
- **Cost.** Brute force is cheap at depth ≤ 2 for 1–9 actuations, at 5–1,351 certifications. It grows as `(V·T)^D`, so it is a verifier and an auditor, not a replacement for the planner.

### Deliberate failures and stress probes (the high-value results)

**S1 — Planner blind spot: a reveal goal whose producer is a carrier region-gated recipe.** Tests: `A3_…` and `M4_…`.

1. **Shape.** The goal is "the observer reads `+` on a screenable socket". The watched lane counts a product that a recipe makes **only while a carrier's contents are inside a region** (`L in`). A separate lever opens the observer's view.
2. **Result.** The planner returns **`Unresolved / DepthExceeded`** on all 3 variants: no spoil recipe, with a spoil recipe, and the peer AGY-3 darkroom. Brute force finds the 2-lever story every time. For M4 there are 20 certified tick and order variants.
3. **What the trace shows:**
   - Every planner fork actuates only the reveal lever P1: `@1`, then `@1+@2`, `@1+@4`, `@1+@5`, and so on.
   - Each fork's "blocking" pressure is `ShortAtSource` on P1 itself, because the token has already been spent.
   - **No fork ever actuates the carrier's route (P0).** This is asserted for all 3 worlds.
4. **Controls isolate the cause.** Both of these are solved:
   - the same reveal goal with a **bulk, count-gated** producer;
   - the same carrier recipe with a **stock** goal (through the kind-transform → `RecipeFired` anchor).

   So the gap is the chain **SocketWordIn → upstream producer recipe → region-gate landmark → carrier-route pipe**. Upgrade 3 emits upstream producer anchors, but they do not back-chain a region (`L in`) gate into the pipe that moves the carrier.
5. **Second defect.** The planner treats the spent-token pressure `ShortAtSource` on an already-recruited pipe as actionable, and re-recruits an idempotent lever at later ticks. That is wasted forks, and the reason the cause is `DepthExceeded` rather than `NoLegalAction`.
6. **Suggested fixes** (above Core):
   - In `AddReadingAnchors`, when the producer recipe has an `InRegion` gate, emit the same carrier-move anchors that `VesselInRegion` already gets.
   - Drop `ShortAtSource` anchors on pipes that the current path has already recruited.

**S2 — Epistemic failure: stories that cannot be told apart.** Test: `A4_…`.
- Two identical dormant pipes between the same cells give 2 certified stories.
- No cell, parcel, socket or recipe observable separates them at **any** tick.
- Only the pipe index inside `Transferred` differs. That is an *internal name*, not an observation.
- This is genuine underdetermination. "Which lever was pulled" is unknowable from the world state, and a solver should say so rather than pick one. The explorer reports `ObservationallyIndistinguishable` together with `EventPathsDiffer`.

**S3 — Ambiguity that needs an intermediate witness.** Tests: `A2_…` and `M2_…`.
- Two routes to the same goal leave **identical end states**, so no end-state clue can ever discriminate.
- The explorer certifies the end states identical and returns the latest separating intermediate tick: `c1@t1` for corridors, `c3@t2` for M2.
- **What is missing:** clue sets in the current `VesselGoalTarget` can carry an `AtTick`, but nothing *recommends* which intermediate observation to buy. The explorer's `Discriminate` is a first version of that.

**S4 — Impossible mystery.** Test: `A5_…`.
- A carrier cannot enter a Bag cell.
- The planner returns `Unresolved / NoLegalAction`, with a `CarrierErasureHeld` barrier, and brute force finds no story up to depth 2. They agree.
- This is an **honest bounded** impossibility, not a proof: brute force only covers its depth and tick grid. The barrier is what makes it explanatory.

**Other missing elements found while building this:**
- **Story identity is a modelling choice.** Grouping by action set merges "recruit then cut" with "cut then recruit". In practice the second ordering never certifies here, but a timing-sensitive story key would be more honest for non-monotonic plots.
- **Certification can refuse a schedule.** Some brute-force schedules return a refused certificate with no trace. `Replay` now returns null and skips them, so a refused schedule is not counted as a story or as a failure.
- **Occluded views produce `Unresolved`, not `NotReached`.** A view goal on an occluded socket comes back `Unresolved` (for example M4 with `recruit 0` alone). Solvers must not read that as "impossible".

---

## Part B — Structural memory bank and lookup-assisted mystery solving

**The bank:** 15 runnable `V 5` programs, numbered only. The stories below are for this report and are never seen by the logic:

| # | Story | # | Story |
|---|---|---|---|
| 00 | tap → basin | 08 | darkroom (develop vs fog) |
| 01 | wide tap (width 2) | 09 | curtain or smoke occluders |
| 02 | two corridors | 10 | cross-machine relay |
| 03 | crate via a corridor | 11 | cut a running drain |
| 04 | toolbox → scrap-heap trap | 12 | measured dose (recruit, then cut) |
| 05 | cross-cell synthesis | 13 | kettle steam fogs a window |
| 06 | in-place ripening | 14 | conveyor bakes on the way |
| 07 | jar into a freezer | | |

- **Stability:** every entry runs with 0 structural refusals, and its signature is identical on re-parse.

**Protocol (per bank entry, 15 mysteries):**
1. Run the entry under a secret Live schedule. The witness sees the **query**: horizon, `VesselSkeletonSignature`, and the anonymized event kinds (`Kind@tick`, with all indices dropped).
2. **Lookup.** Rank all 15 machines. First by exact static-flag match, then by integer Jaccard over flag, motif and reveal bits, against each machine's canonical fingerprint (every spare actuator recruited at tick 1).
3. **Verify by replay.** Search Live schedules up to depth 2 over ticks 1–3 for a run that reproduces *exactly* the query's event kinds and signature.
4. **Baseline (no lookup):** verify the machines in bank order.

**Results** (`LookupAssistedMysterySolving_Benchmark`):

| Metric | Full signature | Flags hidden (motifs and event kinds only) |
|---|---|---|
| Top-1 recall (the true machine ranked 1st) | **14 / 15** | **9 / 15** |
| Top-3 recall | **15 / 15** | **12 / 15** |
| Top-1 replay-verified (precision@1) | 14 / 15 | 9 / 15 |
| Exact-flag shortlist size | 21 of 225 pairs (mean 1.4 of 15) | n/a |
| Replays to the first verified explanation | **107** (baseline 5,743, i.e. **54× fewer**) | **773** (7.4× fewer) |
| Replays to verify the top 3 | 2,557 | 2,480 |
| Exhaustive verification of all 15 | 12,895 | 12,895 |
| Mysteries with more than one verifying machine | 1 | 1 |

**Honest misses and collisions:**
1. **Static flags do most of the work.** With the full signature, the flags alone cut the 15 candidates to a mean of 1.4. That is real structural lookup, but it is "reading the blueprint". Once the flags are hidden, recall drops sharply (top-1 goes from 14 to 9).
2. **A decoy ranked ahead of the true machine (#01).** The wide tap ranks behind the plain tap #00: the flags are identical and #00's motifs are closer. Replay rejects #00, because width 2 empties the tank in fewer ticks and so the event kinds differ.
3. **A genuine collision (#12).** The measured-dose mystery (5-unit tank, recruit then cut) is **also explained by bank #00** (3-unit tank, same recruit-then-cut schedule). Neither the event kinds nor the signature carry amounts or capacities, so this ambiguity is *in the observation*, not in the lookup.
4. **Flags-hidden failures:**
   - **No motifs means a 100% match.** #04 (held carrier), #05 and #06 (single-tick recipes) have *empty* motif sets. Any query with no motifs scores 100 against all of them. Mysteries #05, #06, #11 and #12 rank behind these "empty" decoys (ranks 2–5).
   - **The darkroom (#08) falls to rank 6.** Its dense motif set overlaps with every carrier and route machine. Motifs record order but not *which* recipe or product.
   - **Suggested fix:** give motif-empty signatures a separate "no evidence" score rather than Jaccard 100.
5. **In the CLAUDE-M3 mini-bank,** a flag-identical decoy (Bank-B, one gate term different) scores 42 against the truth's 44. With the flags hidden, an unrelated relay machine *ties* the truth at 35. In both cases **replay alone** separates them.

**Net.** Structural lookup is a strong **pre-filter**: 54× fewer replays to the first explanation, and top-3 recall of 100% with the full signature. It is not an identifier:
- equal-flag twins and amount-only differences need replay;
- motif-only lookup is weak for single-tick and recipe-only mechanisms.

---

## Part C — CLAUDE blind mystery pack

All 5 puzzles are machine-verified by `VesselM6PackTests`:

| ID | Type | Verified ground truth (private) |
|---|---|---|
| M1 | Many endings (6 reachable) → deduce the branch | a unique story, `recruit 0 + recruit 2`; the planner and brute force agree |
| M2 | Ambiguous → enumerate stories + discriminating clue | 2 stories with identical ends; intermediate witness `c1/c2@t1` or `c3@t2` |
| M3 | Hidden-mechanism lookup (Bank-A–E) | Bank-A, `@1 recruit 0, @2 recruit 1`; Bank-B is a flag-identical decoy |
| M4 | Stress probe | the planner gives `DepthExceeded`; brute force finds `recruit 0 + recruit 1` (blind spot S1) |
| M5 | Story from the event path only | an expanding, cross-cell boil fogs a view until it vents; the hidden program is in the key |

---

## Verification

```
$ dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal && dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 311 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   718, Skipped:     0, Total:   718, Duration: 20 s - Gojo.EncodingC.dll (net10.0)
```

- **Warnings:** a clean rebuild (`--no-incremental`) emits only the 2 pre-existing `Flow/Engine.cs` warnings (CS8714, CS8621). There are 0 in `Vessel/`.
- **Core:** `git diff -- Gojo.Encoding` is empty.
- **My changes are additive only:** 4 new `.cs` files and 3 markdown files. The 5 modified tracked files are the pre-applied upgrades, which I did not touch.
