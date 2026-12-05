# M5 Phase 1 — Claude

**Baseline:** `e35e6a26`.

**Constraints held:**
- Core `VESSEL-5` is untouched: `git diff -- Gojo.Encoding` is empty, and both 22-file SHA-256 locks are green.
- `Readings/` and `Plan/` are untouched: still exactly 1 `VesselCertify.Path(` call in `Readings/`, and `Plan/` still has 6 files.
- Everything new is experimental code and tests at the `Gojo.EncodingC/Vessel/` root.

**Result:** 1,095 / 1,095 green (402 Core + 693 EncodingC). That is the 1,075 baseline plus 20 new tests, with 0 failures, 0 skipped and 0 warnings in `Vessel/`.

## Files

| File | What |
|---|---|
| `Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs` | The **Start→Goal state-diff prototype** (`VesselStateDiffExperiment`: `Diff` / `Lower` / `Solve` / `Diagnose` / `AllActuators`) and 13 tests: X1, X1b, X2–X6, X7a–d, X8, plus the X9 report. |
| `Gojo.EncodingC/Vessel/VesselM5FingerprintTests.cs` | The **cross-domain fingerprint lookup**: a 17-program library, renumbering invariance, analogue retrieval, and the precision/recall report. 3 tests. |
| `Gojo.EncodingC/Vessel/VesselM5BlindPackTests.cs` | Machine verification of the blind pack. 4 tests. |
| `NextRound/m5_exp_blind_pack_claude.md` | The public blind packet: 4 puzzles, no answers, no English in the programs. |
| `NextRound/m5_exp_blind_key_claude.md` | The private key, verified by the tests above. |

---

## 1. Start→Goal state diff → plausible event paths

**Pipeline.** All of it lives beside the tests and uses only public Core, Readings and Plan surfaces.

1. **Goal state.** A goal is a set of selected facts at a horizon tick `T`; unselected fields are don't-care. The fact types are:
   - `VesselStockTarget(m, c, Min, Max, Kind)`
   - `VesselRegionTarget(m, c, rm, rc, Inside)`
   - `VesselViewTarget(m, socket, WantMask | null = blind)`
   - `VesselRecipeTarget(m, r)`
2. **Diff.** The start's own baseline run (no actions) is compared against the goal at `T`. The comparison produces:
   - `StockDelta`;
   - `KindTransformNeeded` (the target asks for more of a kind than the whole machine holds at tick 0);
   - `RegionChange`;
   - `VisibilityChange` (`AllMask` means unread or occluded);
   - `RecipeOutcome`.
3. **Lower.** Each fact becomes a goal clause:
   - stock becomes a native `VesselCountClause`;
   - region, blind view and recipe facts become V5 `VesselReadingClause`s;
   - a *screenable* socket becomes a reading (so the V5 view anchor can move the screen), while a plain socket becomes a native `VesselWordClause`;
   - a `KindTransformNeeded` item adds one structural subgoal: some recipe whose outputs put that kind into that cell fires. That recipe is found from the program, never from names.
4. **Solve.** `VesselPlanner.Plan(…, Live, MaxSteps 3, MaxResults 8)` runs. It returns every Reached certificate in `MinimalClass`, its `VesselEventPath`, and the **distinct stories** (the sets of actuations, ignoring tick placement).
5. **Diagnose.** When planning fails, barriers come from recorded pressure on three runs: the baseline, the planner's `BestPartial`, and an "every declared actuator on at tick 0" probe. The barriers are:
   - `RoomShort` / `InputShort` / `InputContested`;
   - `HoldInMotion` / `CarrierErasureHeld` / `ContainmentDepth`;
   - `ViewOccluded` (a target view still occluded);
   - static `Conservation` (a closed machine with no exterior, no proxy and no producing recipe);
   - `NoLegalAction`.

**Results.** These are the verified outputs of `X9_Report` and the per-experiment tests. "Minimal" counts certificates, including tick-placement variants.

| Exp | Start→Goal | Diff | Outcome |
|---|---|---|---|
| **X1** multi-path | Observer behind a curtain that can fall into either of two stows | `VisibilityChange M1.K0 15→8` | **2 distinct stories:** `M1 recruit 0` or `M1 recruit 1`. Path: `Occluded@0 → Action@1` |
| **X1b** multi-path | Basin fillable from either of two sources | `StockDelta 0→2` | **2 distinct stories:** `recruit 0` or `recruit 1` |
| **X2** (#6) paint | K=3. Red can + blue can → bucket; `R 2#0+2#1 -> 2#2:2 2` | `StockDelta 0→4`, `KindTransformNeeded purple 0→4` | **1 story, 2 steps:** `recruit 0` + `recruit 1` (8 tick variants). `Action, Action, Transformed@1`; bucket ends at `[0,0,4]` |
| **X3** (#7) doormat key | Key to under-mat; his under-mat view gated on the previous-frame "mat lifted" socket | `StockDelta M0.c1 0→1`, `VisibilityChange M1.K0 8→5`. The blindness on K2 already holds at the start, so it is not in the diff | **1 story:** `M0 recruit 0`. He sees an empty table, his under-mat socket is occluded, and the key is present |
| **X4** (#8) frozen pipe | Full pipe; night is a dormant exterior cold supply; freeze `1 water → 2 ice`; burst recipe gated on the pipe's own room-held counter `z0` | `RecipeOutcome`, `StockDelta floor 0→1` | **1 story:** `recruit 0`. Path: `Action@1 → RecipeHeld(RoomShort)@2 → Transformed(burst)@3 → Transformed(freeze)@4`. Held ≺ burst ≤ freeze is asserted |
| **X5** (#17) voice in the dark | Sight gated on her room's light (dark); hearing ungated; his voice is dormant | Only `VisibilityChange M2.K1 5→8` (the dark is already true) | **1 story:** `M1 recruit 0` (he speaks). Sight stays occluded and hearing reads `+` |
| **X6** (#19) puddle | Walker `#1` with shoes riding on him; route through the puddle vs over the grass; soak recipe while the shoes are in the puddle | `RegionChange shoes→far side` | **1 story:** `recruit 2` + `recruit 3` (5 tick variants). The shortcut `recruit 0+1` is certified NotReached, and its path contains `Transformed` (the shoes got wet) |
| **X7a** conservation | 2 units in total; target 3 | `StockDelta` | **No path.** Barrier: `Conservation` |
| **X7b** self-containment | Two boxes: "A inside B **and** B inside A" | 2 × `RegionChange` | **No path.** Barrier: `HoldInMotion`. Each half alone *is* solvable (asserted) |
| **X7c** view honesty | Blindfold with no actuator | `VisibilityChange` | **No path.** Barrier: `ViewOccluded`. `ungate K0` would reach the goal under `Certify`, but it is a View edit, which `Live` excludes |
| **X7d** full jar | Jar full; no drain | `RecipeOutcome` | **No path.** Barrier: `RoomShort` |
| **X8** | Goal already true | empty | `AlreadyReached`; the planner is not run |

**Findings:**
- **Multi-path abduction works out of the box** whenever the alternatives are *different declared mechanisms*. A minimal class with two distinct actuation sets is two plausible stories for the same Start/Goal.
- **Tick-placement variants inflate `MinimalClass`.** X2 has 8 certificates for 1 story, and X6 has 5. Grouping by actuation set is necessary before calling results "different stories".
- **The kind-transform subgoal is the key lowering step.** Without it, a stock target of a kind that only a recipe produces has no anchor, because native count anchors only look at pipes.
- **Planner reach comes only from what the binder can anchor.** Inside reading clauses that is `InRegion`, `ViewOccluded`, `SocketWordIn` / `SocketUnread` on screenable sockets, and `RecipeFired` / `Blocked`. A reading on a plain, unscreened socket must go through the native word clause (X5).
- **One honest limit.** A recipe whose only block is `GateClosed` on a `z<r>` or `x<r>` counter has no actuator. `GaugeCells` cannot trace counters to cells. So in X4, "it burst" alone would not plan; "it froze" (gated on a cell) plans, and the burst follows physically.

---

## 2. Cross-domain structural memory lookup

**Setup:**
- **Library:** 17 runnable `V 5` programs in 7 families:
  - Mixer: paint, dough
  - Screen: curtain, doormat, Sally–Anne, voice in the dark
  - Burst: frozen pipe, jar crack
  - Carrier: tray, garage-to-freezer, puddle walker
  - Route: dam bypass, two-source basin
  - Catalyst: door key, bread knife
  - Trade: apples-for-bread, wage
- **No names:** the programs carry no English identifiers.
- **Fingerprint:** `VesselSkeleton.Extract` with every declared dormant actuator recruited.
- **Similarity:** integer Jaccard (percent) over flag bits ∪ motif bits.

**Invariance (asserted for all 17).** The signature is identical after reversing every machine's cell order with `VesselBodyKey.RenumberCells`. It is also deterministic.

**Two probe modes.** The first run exposed an important effect:

| Mode | Top-1 same-family | τ=50 precision / recall | τ=60 | τ=70 |
|---|---|---|---|---|
| Act at tick 0 | **8/17** | 72% / 57% | 100% / 50% | 100% / 50% |
| **Settle, then act** (actuate at tick 2) | **10/17** | 56% / 64% | **88% / 57%** | 100% / 50% |

**Why the settle mode is better:**
- **Same-tick compression.** With actuation at tick 0, everything in paint, curtain and the screen family happens inside tick 1. Motifs need a strictly positive gap, so these programs had **0 motifs**.
- **Tick-0 blind spot.** `Onsets` starts at tick 1, so a view that is *already* closed at the start never produces an `Occluded` onset.
- Letting the start "settle" for 2 ticks before acting gives the standing state its own onsets, so its order relative to the action becomes a motif. Paint↔dough rose from 50 to **69** and became mutual nearest neighbours.

**Analogue hits (settle mode):**
- **paint ↔ dough: 69, mutual top-1.**
- **Screens:**
  - curtain → {doormat, Sally, voice}: 93;
  - doormat / Sally / voice are mutually 100.
- **frozen pipe → jar crack: 48, top-1.** The shared expansion-then-burst mechanism is found across a fixed pipe and a carried jar.
- **puddle → garage: 54, top-1.** Both are carriers with a region-gated recipe.
- **trade ↔ wage: 100.**

**Misses and collisions** (what the signature cannot yet tell apart):
1. **The screen family collapses completely.** doormat = Sally = voice are *exactly equal* signatures. Hiding an object, a false belief, and a dual-channel percept all reduce to `ViewGate + SignalSocket + ThresholdGauge` plus the same occlusion motifs.
   - **Missing:** an event for a view *re-opening* (there is only `Occluded`), and any notion of *which channel stays open*.
2. **trade = wage (exact).** Both are recipe-only. The recipe fires on every tick from tick 1, so there is one onset and no motifs.
   - **Missing:** recipe *shape* (cross-cell exchange vs in-place conversion, count-neutral vs expanding).
3. **Catalysts don't meet.**
   - key → puddle (52) and knife → paint (56): `CatalystGate` is computed for gated **pipes** only, so a recipe gated on an undrained tool cell (knife) carries no catalyst flag.
   - Extending `CatalystGate` to recipe gates is a one-line static-flag fix for a future round.
4. **Routes are isolated.** dam's nearest neighbour is 21 (key). basin → paint (66) is a false hit: both are "two spares into one cell", and the flag set is dominated by `OneWayLatch` + `RecruitableSpare`.
   - **Lesson:** generic flags (`OneWayLatch`, `RecruitableSpare`) should be down-weighted or dropped from the similarity.
5. **Carriers split by recipe presence.** tray → basin (55) is a miss, while garage / jar crack / puddle cluster through `LocalRecipe`. The `RideAlongCarrier` flag alone is outweighed.

**Net precision.** At τ=70 the signature is perfectly precise (0 false positives) but recalls only 50% of same-family pairs. At τ=60 it is the best balance: 88% / 57%. The signature is a good *pre-filter* but not yet a discriminating index.

---

## 3. Blind challenge pack

There are four fresh puzzles, `CLAUDE-1` … `CLAUDE-4`. Each one is verified by `VesselM5BlindPackTests`:

1. **Start→Goal, 1 step.** It combines a ride-along carrier with a previous-frame socket gate.
2. **Multi-step and multi-path.** The 1-step shortcut stalls on room; there are 2 distinct 2-step paths.
3. **Mechanism decode.** It combines carrier, region-gated recipe and view gate, with a two-edit schedule.
4. **Honest impossibility.** A carrier cannot enter an identity-erasing Bag; the barrier is `CarrierErasureHeld`.

The answers, diffs, paths and signatures are only in the private key.

---

## 4. The 20 clauses re-scored on Core `VESSEL-5`

**Scoring rule.** `E` = the clause's causal or epistemic core is runnable with native constructs, and Live planning finds the stated outcome without fiat. Caveats are noted. Columns: **M3b** = my M3b score; **Cons.** = the M3b 3-model consensus.

| # | Clause | M3b | Cons. | **V5** | Why it moved / what V5 adds |
|---|---|---|---|---|---|
| 1 | Pour soup through a strainer | E | E | **E** | — |
| 2 | Hand me my coat | E | E | **E** | — |
| 3 | Wait your turn in line | E | E | **E** | — |
| 13 | First come, first served | E | E | **E** | — |
| 16 | Overflow drain | E | E | **E** | — |
| 18 | Two pitchers into one bucket | E | E | **E** | — |
| 5 | Trade three apples for a loaf | P | E | **E ↑** | A cross-cell recipe `0#0:3+1#1 -> 0#1+1#0:3` is a **same-tick atomic exchange**: both legs or neither, which is the escrow M3b lacked. Ownership semantics are still not modelled |
| 9 | Borrow my wrench and bring it back | E | E | **E** | — (the obligation is still social) |
| 10 | Keep the cold air out by shutting the door | P | E | **E ↑ (re-grade)** | Not a V5 gain: discrete ingress gating (a door that cuts a cold inflow pipe) was already native. I now agree with the consensus. Conduction is still discrete |
| 4 | Pull the bottom box out without knocking the stack | P | P | **P** | LIFO and holds can stack boxes; there is still no gravity or stability |
| 14 | Bridge investor kept the startup alive | P | P | **P** | — |
| 19 | Walked around the puddle so his shoes wouldn't get wet | P | P | **E ↑** | **X6.** Shoes ride on the walker (W-mobile), a region-gated soak recipe wets them, and Live planning picks the detour while the shortcut is certified wet. There is no 2-D geometry; the route is a graph |
| 12 | Fold the letter and slip it into the envelope | P | P | **P (↑ within P)** | The envelope as a carrier with an interior is now native, so the letter rides along when the envelope moves. Folding and shape still have no model |
| 6 | Mix red and blue paint until it turns purple | O | O | **E ↑↑** | **X2.** A native atomic recipe `#0+#1 → #2`; the diff detects `KindTransformNeeded`, and the planner pours both before the mix |
| 7 | Hid the spare key under the doormat so he wouldn't see it | O | O | **E ↑↑** | **X3.** A per-observer view gate (here on a previous-frame socket) gives "present but unseen". The purpose clause is the goal the planner meets. "Under" is a cell, not geometry |
| 8 | The pipe froze overnight and burst | O | O | **E ↑↑** (caveat) | **X4.** Freezing is an expanding recipe; the room hold is native pressure (`RoomShort`, counted by `z0`); the burst is a recipe gated on that counter. The *rupture law* is still authored, but it is triggered by physics, not by fiat |
| 15 | The soup cooled while we talked | O | P | **P ↑** | A cooling recipe (hot → cool units) is possible. Intensive, continuous temperature toward ambient is not |
| 11 | Promised to pay her back, no intention of doing so | O | O | **O** | View gates give *private information*, not *intent* or *obligation*. There is still no commitment, deception or calendar model |
| 17 | Recognized his voice in the pitch dark | O | O | **E ↑↑** (caveat) | **X5.** Two sensory channels as two sockets: sight is gated on light and occluded; hearing is open. Identity recognition here is "the word came from *his* lane"; perceptual identity matching beyond that is not modelled |
| 20 | Felt relieved when the train pulled in | P | O | **P** | The train as a carrier with a passenger riding along, plus station-region arrival, is native. Relief (affect, expectation appraisal) is not |

**Totals:**

| Scoring | E | P | O |
|---|---|---|---|
| **V5 (mine)** | **14** | 5 | 1 |
| M3b (mine) | 7 | 8 | 5 |
| M3b consensus | 9 | 4 | 7 |

- **Moved up (8 clauses):**
  - one structural upgrade, #5 (atomic exchange);
  - one re-grade with no V5 gain, #10 (I now agree with the consensus);
  - six wall-breakers: **#6** (recipes), **#7** and **#17** (view gates), **#8** (expansion + room pressure), **#19** (ride-along + region-gated recipe), and #15 (O→P).
  - #12 strengthened within P.
- **Contested E's to re-grade blind in Phase 2:**
  - #8: the rupture law is authored;
  - #17: recognition is by lane, not by percept;
  - #7: "under" is a label.

**Genuine gaps after V5:**
1. **Affect and appraisal** (#20).
2. **Intent, commitment and deception** (#11): private information exists, but goals and obligations of agents do not.
3. **Continuous intensive quantities** (#15: temperature toward ambient).
4. **Rigid-body, gravity and shape** (#4, #12).
5. **Legal title vs custody** (#5, #9).
6. **Calendar time** (#11).

**Signature and memory gaps found in §2:**
- no "view re-opened" event;
- `CatalystGate` is not computed for recipes;
- recipe shape is not fingerprinted;
- same-tick compression;
- the tick-0 onset blind spot.

---

## Verification (exact)

```
$ dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal && dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 323 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   693, Skipped:     0, Total:   693, Duration: 18 s - Gojo.EncodingC.dll (net10.0)
```

- **Warnings:** a clean rebuild (`--no-incremental`) of `Gojo.EncodingC` emits only the 2 pre-existing warnings in `Gojo.EncodingC/Flow/Engine.cs` (CS8714, CS8621). There are none in `Vessel/` and none in `Gojo.Encoding/`.
- **Core:** `git diff -- Gojo.Encoding` is empty.
