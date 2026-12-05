# M5 Phase 2 — Codex blind evaluation

I ran all eight public programs as written on frozen Core V5 without opening the private keys. I used the Phase 1 state-diff prototype and the default Live planner for the six target puzzles, projected certificates with `VesselEventPath.FromCertificate`, and extracted signatures from certified schedules. I also checked the finite Live edit menu through the winning edit count (or through two edits for the traps) using `VesselCertify.Path`. That check tried recruit/cut for declared pipes and recipes and plug/unplug on existing sockets against the published ports. It did not supply the targets with action hints. Below, movement amounts for ordinary Bag stock and socket reopenings come from the same certificate's transfer ledger and snapshots, since the event-path projector omits those observations.

## CLAUDE-1 — Start→Goal

- **Diff:** M1.K1 starts occluded (15, flagged), and must read `+` (8) at tick 5. Untouched replay stays occluded. Nothing else is selected.
- **One story, one edit:** the planner certified **M0 @1 `recruit 0`** in two forks. Path: initial K1 occlusion → t1 action and #4 carried c0→c1 → K0 sees membership at t1 → K1 first reads `+` at t2. K1 reads *previous* K0, not the just-gathered value. The actuation at ticks 1–4 works, but tick 5 is too late.
- **Friction:** the visibility-only target found the carrier through the socket→membership dependency. The event path ends before the successful read, so the snapshot is essential to show the payoff. Replugging a bound read is not a legal substitute for changing its evidence. Signature for the t1 representative: flags `0x6C64`, motifs `0x0`.

## CLAUDE-2 — Multi-step and multi-path

- **Diff:** M0.c4 is outside c1 and must be inside it at tick 5. The load stays at count 2 in both winning replays. At the start, c1 is full with #5, not the carrier #7.
- **Two stories, two edits each:** the planner returned **M0 @1 `recruit 1`; M0 @1 `recruit 0`**, or **M0 @1 `recruit 2`; M0 @1 `recruit 0`**. Both have the t1 actions and #5 moving from c1 to c2 or c3, respectively, then t2 #7 carried c0→c1. Stock ends at `[0,1,1,0,2]` or `[0,1,0,1,2]`. Same-tick departure does not lend room to the incoming carrier.
- **Completeness:** 0/30 one-edit schedules reached the target. Each two-edit story works when its discharge is recruited by tick 4 and its incoming route by tick 5. This yields 20 tick pairs per route, or 24 ordered schedules per route if both equal-tick orderings are counted. The planner found both stories but not every timing variant. Both representative fingerprints are `0x2427 / 0x800053C0000029E53CA794F`.

## CLAUDE-3 — Blind mechanism decode

**Hypothesis:** A loaded tray enters a treatment station where its contents convert one batch per tick. A separate observer's shutter is closed until the observer moves it aside to check a binary product-present indicator. The observer does not learn how many batches ran.

| Tick | Certified event or snapshot evidence |
| --- | --- |
| 0 | M0.c2 holds `[2,0]`. M1.K0 is already occluded. |
| 1 | M0 recruits P0. #3 moves c0→c1 with the load untouched. |
| 2, 3 | R0 fires once per tick. The load goes `[1,1]` then `[0,2]`. The published product signal is `+` from tick 2. |
| 4 | R0 emits InputShort. M1.K0 still reads 15 with the occlusion flag. M1 has no witnessed positive or negative product reading through this socket. |
| 5 | M1 recruits P0 and sends shutter stock c0→c1. K0 now reads `+`. |
| 6–8 | InputShort persists; K0 remains visibly `+`. At tick 8 M1 can read that product is present, not the quantity, conversion time, or hidden history. |

Flags **`0xEC64`**, motifs **`0x19E104200010823380084108210420`**. Includes Carried → Transformed and Transformed → FlowAccepted. In the Phase 1 library, the **freezing-pipe / mobile treatment vessel** is nearest by equal-weight flag-plus-motif Hamming distance (19; 14 shared motif bits). The screened mobile vessel matches the flags exactly but is farther in motifs (distance 22).

## CLAUDE-4 — Impossibility trap

- **Diff:** M0.c2 is outside c1 and must become part of c1 at tick 4. The held stock is 2 and stays 2.
- **Barrier:** planner **Unresolved / NoLegalAction** in two forks. Direct **M0 @1 `recruit 0`** certifies **NotReached**, not an invalid edit. Ticks 1–4 emit **CarrierErasureHeld** on pipe 0 for parcel #2. No material or carrier is accepted. The sole transfer route ends at a Bag, so capacity 5 does not help. Cutting, waiting, or changing timing cannot preserve identity on that route. No socket exists to plug. Detaching or changing the destination discipline is outside Live.
- **Friction:** the pressure-bearing attempt, not the root diff, distinguishes identity erasure from lack of a route. The default binder did discover it. Root and attempted signatures both `0x2424 / 0x0`.

## AGY-1 — Start→Goal, two-step

- **Diff:** M0.c3 membership in c2 is false → true. Its kind-1 stock is 0 → **at least** 1. The certified exact delta is `[-1,+1]`, from `[1,0]` to `[0,1]`, with total stock unchanged. The prototype reported the lower-bound truth gap but did not calculate a numeric delta for bounds. I took the exact delta from the certified endpoint vectors.
- **One story, two edits:** **M0 @1 `recruit 0`; M0 @1 `recruit 1`**. The carrier #1 enters c1 at t1, then moves into c2 at t2. R0 also fires at t2, because eligibility was sampled while the hold was still in c1 at tick start. It does **not** depend on residence in c2. This models a loaded carrier passing through a treatment bay on its way to delivery.
- **Completeness:** no zero- or one-edit solution (30 one-edit checks). Any recruitment of P0 by tick 4 and P1 by tick 5 works, with the same path through c1. There are 20 tick pairs, or 24 schedules if both equal-tick orders are counted. The planner gave five schedules from the one story. The count reading alone is not a recipe anchor; the authored membership gap guides this plan. Representative flags **`0xA425`**, motifs **`0x44700111E2380000111E23C47`**.

## AGY-2 — Multi-path

- **Diff:** M1.K0 starts visible at 8 and must be occluded at tick 4. Both finish at 15 **with** the occlusion flag. No other fields are selected.
- **Story A, direct screen:** **M1 @1 `recruit 0`**. At t1 stock goes c1→c0, L0 becomes `+`, and gate 0 occludes K0. End stock changes only c0 `[0,0,0]→[1,0,0]` and c1 `[1,0,0]→[0,0,0]`. Any actuation tick 1–4 works. Flags/motifs **`0xCC54 / 0x0`** for t1.
- **Story B, reaction-operated screen:** **M1 @1 `recruit 1`**. At t1 c3 supplies #1 to c2. At t2 R0 consumes one #0 and one #1, produces one #2, and L1 causes gate 1 to occlude K0. End c2 changes `[1,0,0]→[0,0,1]` and c3 `[0,1,0]→[0,0,0]`; c0 remains empty. Any actuation tick 1–3 works. Flags/motifs **`0xCC54 / 0x310000C4188310620`** for t1.
- **Friction:** the default binder found both mechanisms; the separate one-edit pass found all seven timed variants. The event projector misses the non-parcel feed, so reporting only projected steps makes the second mechanism look uncaused. The transfer ledger shows the feed.

## AGY-3 — Blind mechanism decode

**Hypothesis:** A sample cassette enters a treatment booth. A separately operated interlock both opens observation and switches which treatment can act on the single raw sample. Operating it early irreversibly changes the result, not just when it can be seen.

| Tick | Carrier, sample and interlock | M1.K0/K1 |
| --- | --- | --- |
| 0 | #1 in c0, c1 empty. Mounted c2 holds `[1,0,0]`. c3 has the interlock token; c4 empty. | 15 / 15, both occluded |
| 1 | Recruit P0, carry #1 to c1. L0 becomes `+`, L1 remains at-zero. No conversion yet. | 15 / 15 |
| 2 | R1 consumes raw #0 and produces #2 in c2, now `[0,0,1]`. L2 reports #2 present. | 15 / 15 |
| 3 | Recruit P1, send c3 token to c4. R1 still has tick-start eligibility but is InputShort. M1's proxy now sees c4 occupied and both views open. | 8 / 5 |
| 4 | R0 now has eligibility, but raw #0 is gone, so InputShort. No new material. | 8 / 5 |
| 5 | Same R0 InputShort and unchanged state. | 8 / 5 |

M0.c0/c1 are the parking and treatment regions. c2 rides with #1. c3 is the interlock-token store, c4 the interlock position, and M1.c0 its read-only proxy. #0 is raw sample in c2 and infrastructural stock in c3/c4; #1 and #2 are competing products. R0 selects #1 when c4 was occupied at tick start. R1 selects #2 when the cassette was in c1 and c4 was empty. L2 and L3 publish #2 and #1 respectively. The two K gates expose those indicators when M1's proxy gauge is positive. Word 5 here means an observed at-zero indicator, not occlusion.

**Early interlock, verified:** recruit both pipes at @1. The carrier and interlock token move at t1. K0/K1 open at t1 to 5/5. At t2 R0 makes #1 instead of R1 making #2, yielding `[0,1,0]` and K0/K1 = 5/8 through tick 5. Exactly one raw unit is available, so the target choice cannot be undone by later opening another gate.

Scheduled flags **`0xEC64`**, motifs **`0x19E33C6700119E338008CF19E33C67`**. Key motifs Carried → Transformed, Occluded → Transformed, and Transformed → FlowAccepted. Early schedule keeps flags but changes motifs to **`0x4200010821000000108210420`**. The Phase 1 **moving tray** is nearest by equal-weight bit distance (29, 30 shared motif bits), while the **screened mobile vessel** matches the flags and is the better mechanism analogue. This is a useful blind collision: many transport onsets outrank selectivity and view semantics in the raw bit metric.

## AGY-4 — Impossibility trap

- **Diff:** M0.c2 kind #1 starts at 0 and must be ≥1. Its recipe first needs one #0 in c2. Start and terminal vectors remain `[0,0]` in the explicit failed attempt.
- **Barrier:** planner **Unresolved / NoLegalAction** after only the root fork. Independently certifying **M0 @1 `recruit 0`** gives **NotReached** with **CarrierErasureHeld** on #1 and **InputShort** for R0 in c2 at every tick 1–5. The only possible feed would erase the mounted carrier by entering a Bag. The #0 stock in its attached c1 cannot feed c2 because there is no connected pipe or recipe term for that stock. Recruit/cut on the existing recipe cannot create its input. No legal schedule changes these constraints. Root and attempted flags/motifs **`0xA424 / 0x0`**.
- **Friction:** unlike CLAUDE-4, the terminal count target did not anchor backward from recipe output to the required input route. The explicit Live menu check found the failed feed and distinguished an anchor miss from the actual impossibility. A general fix above Core would follow wanted output → existing recipe terms → input pressure → incident routes.

## Verification

The temporary live runner passed all eight evaluations and the early-timing comparison, then was removed. The two requested suites exited 0 with **1,083 passed, 0 failed, 0 skipped, and 0 Vessel warnings**. The two existing warnings in `Flow/Engine.cs` are outside Vessel. Core had no diff against HEAD and both hash-lock tests passed.

```text
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 296 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   681, Skipped:     0, Total:   681, Duration: 18 s - Gojo.EncodingC.dll (net10.0)
```
