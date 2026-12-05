# Milestone 6 Phase 2 — Codex blind evaluation

Only the public peer packets were read. I compared default Live state-diff planning with breadth-first certification of recruit/cut on all declared pipes and recipes, all ticks 1–T, through depth two (depth one for the one-edit M2s). Equal-tick orders count separately in schedule totals. An **ending** is the persistent snapshot evidence in scope, not latent actuator state or a recipe pulse. For M5 I independently constructed witnesses from the public observations. They are not recoveries of hidden wiring.

## CLAUDE-M1 — Many endings

**Six endings**, from 2,161 certifications. In (host of #5, c4 vector) notation: `(c0,[1,0]), (c1,[1,0]), (c1,[0,1]), (c2,[1,0]), (c2,[0,1]), (c3,[1,0])`. The clue pair selects only `(c2,[0,1])`. A direct diversion into c2 cannot enable conversion, and the c3 route never visits the catalyst region.

The only minimal **edit set** is M0 recruit P0 and P2. An exact representative is **both @1**: two actions at t1, `Carried(#5→c1)@1 → Carried(#5→c2)@2 + Transformed(R0×1)@2`. Tick-start membership enables conversion even as the carrier leaves the bay. The hold moves intact and changes kind without changing quantity. c0–c3 end at `[0,0,1,0]`. Smart certified five timings in 31 forks. The two required actuations cannot be replaced by one.

The secret clock times are **not identifiable**. P0 @1–5 and P2 @1–6 give 30 tick pairs plus five alternate equal-tick orders. In the 35 certified schedules, conversion either shares the departure tick or precedes it. E.g. @1 P0, @3 P2 gives carriage @1, transformation @2, carriage and an InputShort attempt @3.

## CLAUDE-M2 — Ambiguous routes

Smart found both minimum mechanisms in 39 forks. The 51-certificate grid found seven one-edit schedules, falling into two families:

- **M0 @1 recruit P0:** action, `Transferred(P0,1)@1 → Transferred(P2,1)@2`. Recruit @1–4 works.
- **M0 @1 recruit P1:** action, `Transferred(P1,1)@1 → Transferred(P3,1)@2 → Transferred(P4,1)@3`. Recruit @1–3 works.

All complete stock vectors at t5 are `[0,0,0,0,1]`. For the two @1 representatives, **c1 at t1** separates them, 1 versus 0. Over **all seven** timings, no single *fixed-tick* cell read distinguishes both families. A single c1 read at the end of the first actuation tick does. Without knowing that tick, watch c1 across t1–4 or witness the first transferred pipe.

## CLAUDE-M3 — Signature bank

Distances are symmetric-difference flag popcounts (lower is better). Legacy excludes recipe-shape bits. Ranking uses flags only as an index. Event rows, motifs, reveal bits and totals are checked on replay.

| Rank | Candidate | Legacy / upgraded distance | Replay |
| ---: | --- | --- | --- |
| 1 | A | 0 / 0 | Exact match |
| 2 | B | 0 / 0 | Static tie. The competing conversions are gated differently. No matching trace and totals. |
| 3 | E | 3 / 4 | No match |
| 4 | D | 5 / 6 | No match |
| 5 | C | 6 / 6 | No match |

Exact-flag shortlist **2→2**. I checked all five banks with 176 two-action certificates at the observed actuation ticks. Only **A: M0 @1 recruit P0; M0 @2 recruit P1** matched. P0 feeds the conversion cell at t1. At t2 R0 processes the first unit, P0 feeds the second, and P1 transfers the separate screen-control stock, opening the view. At t3 R1 processes the remaining input while the control is active. InputShort follows t4–5. M0 totals go `[3,0,0]→[1,1,1]`. All eleven public kind/tick rows match, as do motifs `0x108233800001082338008CF19E33C67` and reveal `0x61022F`.

## CLAUDE-M4 — Two necessary actuators, one missing planner branch

**Smart Unresolved / DepthExceeded**, 16 forks. **Grid 24 minimum two-edit schedules** from 571 certificates. Both edits are on **M0**. Recruit P0 to carry #6 into the recipe region and P1 to move the control unit c3→c4, which M1 reads through its proxy. Both @1 gives `Occluded@0 → two actions@1 → Carried(#6→c1)@1 + Transferred(P1,1)@1 + ViewRestored@1 → Transformed(R0×1)@2`, then InputShort at t3–5. Opening the view alone cannot produce a positive signal.

P0 @1–4 and P1 @1–5 work, giving 20 tick pairs plus four alternate equal-tick orders. Screen-first, simultaneous actuations, and carriage-first all certify. One edit cannot change both branches.

The first nonempty planner fork recruits P1, and every later nonempty fork just recruits P1 again. The upstream typed product landmark yields a cell-inflow anchor, but the producer is a gated recipe, not a feed pipe. There is no back-chain from this selected word's product kind through R0 to the membership actuator. Empty-path Reached nodes in the trace are subgoals, not root solutions. More depth on those same proposals does not recover P0.

## CLAUDE-M5 — Witness-only narrative

**Observed:** One actuation at t1. P0 carries one unit at each of t1–3. R0 fires once each at t2–4. M1.K0 closes at t2 and reopens at t8. P1 transfers one at each of t3–8. M0 has no bounded stock left at t9. Within a tick, display order is canonical sorting, not causal proof.

**Plausible witness, verified:** A three-unit feed meters into a cross-cell converter. Each raw unit becomes two output units in a buffer, which drains one per tick. The observer is screened while the buffer contains material. My witness uses a two-capacity inlet, a four-capacity output buffer, a width-one exterior drain, a tick-start inlet gauge, and an observer proxy of the buffer. **M0 @1 recruit P0** matches every row, both bounded totals, exact flags, motifs `0x198330000000033300000199B33666` and reveal-only `0x400000`. The output first screens the observer after t2 conversion, and the last t8 drain precedes reopening in gather.

**Unknowable without wiring:** the action verb, which pipe goes to the exterior, actual endpoints, stoichiometry, capacities, screen predicate, and the word available after reopening. The observed timing does not by itself distinguish product-caused occlusion from a common cause. No reveal pair does not exclude same-tick or older causes.

## AGY-M1 — Many endings

**Twelve endings** at depth two in 1,489 certifications. The c3 vector, grouped by tracked #1's terminal host:

| Host | c3 ending vectors |
| --- | --- |
| c0 | `[1,0,0,0], [1,1,0,0], [1,0,1,0], [1,1,1,0]` |
| c1 | `[1,0,0,0], [1,1,0,0], [1,0,1,0], [0,0,0,1], [0,0,2,0]` |
| c2 | `[1,0,0,0], [1,1,0,0], [1,0,1,0]` |

An admitted ingredient in c3, or its corresponding conversion product, accounts for an emptied feeder. The clue requires **P0 + P2**. At **M0 @1 recruit P0 and P2**, the actions, carriage into c1, and #1 feed occur at t1. At t2 R0 fires and R1 lacks input. Both recipes emit input pressure thereafter. The hold remains in c1 and ends `[0,0,0,1]`; c4 drains and c5 stays `[0,0,1,0]`.

Carrier recruitment @1–3 and reagent recruitment @1–4 work, for 15 schedules including equal-tick order variants. The relative order of reagent feed and carriage is not inferable. Smart found six timings in 51 forks and recovered the same edit set.

## AGY-M2 — Different recipes, different terminal evidence

**Two one-edit minimum stories**. Smart found both in three forks; grid found six schedules in 13 certificates (either recipe @1–3).

- **M0 @1 recruit R0**: `Action@1 → Transformed(R0×1)@1 → RecipeHeld(R0,InputShort)@2,3`. c0 drains, c1 remains `[2,0,0]`.
- **M0 @1 recruit R1**: `Action@1 → Transformed(R1×1)@1 → RecipeHeld(R1,InputShort)@2,3`. c1 drains, c0 remains `[1,1,0]`.

Both leave c2 `[0,0,1]` and M1.K0 visible at 8. Total c0 stock at t3, **0 versus 2**, is a single terminal discriminator regardless of timing. Its kind-1 count, 0 versus 1, also suffices.

## AGY-M3 — Recipe shape narrows the bank

| Rank | Candidate | Legacy / upgraded distance | Replay |
| ---: | --- | --- | --- |
| 1 | C | 0 / 0 | Exact public event snippet and all named motifs |
| 2 | D | 0 / 0 | Static decoy. Its screen stock has no clearing actuator. |
| 3 | A | 0 / 2 | Expanding instead of neutral |
| 4 | E | 0 / 2 | Expanding plus neutral cross-cell laws |
| 5 | B | 0 / 3 | Contracting multi-input law, not two neutral firings |

Exact-flag shortlist **5→2**. Of 168 certificates across all banks at the observed action ticks, only **C: M0 @1 recruit P0; M1 @4 recruit P0** matches every addressed row. The carrier arrives at t1, R0 converts at t2 and t3, and at t4 the observer lowers the separate screen while R0 first runs dry. Product is visible thereafter. InputShort repeats at t5–6. Replayed masks `0x19E33C6700119E338008CF19E33C67` and `0x40076F` include every listed key pair.

## AGY-M4 — A recipe is the missing room actuator

**Smart Unresolved / NoLegalAction**, five forks. **Grid 20 minimal two-edit schedules** from 571 certificates. The edit set is **M0 recruit P0 + recruit R1**. With both @1, the two actions, carrier arrival and R1 moving #1 into c3 by local transformation occur at t1. At t2 R0 converts #0 into two #2. The hold fills again and R0 reports RoomShort from t3 onward. Terminal c2 is `[1,0,2]` and c3 `[0,1,0]`. R1-first and late R1 schedules also work as long as both are recruited by t4. Stock removal by R1 cannot lend phase-start room to R0 **in the same tick**. Carry alone certifies NotReached with payable RoomShort.

The planner tries P0 and then proposes P0 again. RoomShort anchoring inspects an outgoing pipe or a cut to an inbound pipe. It does not inspect an available net-negative recipe on the constrained owner. R1 is the missing proposal, not missing physics.

## AGY-M5 — Witness-only narrative

**Observed:** At t1 tracked #5 crosses into c1 after an action. R0 is held by RoomShort at t2. At t3 M0 acts, P1 accepts one transfer and R0 fires once. Core settles pipes before recipes, although the sorted event rows list transformation first. RoomShort returns at t4–6. M1 is screened initially, takes a separate action at t5, transfers one on its P0, and restores K0 to a visible `+` by the end. M0 stock rises 4→5.

**Plausible witness, verified:** A full freezable load rides into a cold bay. It cannot expand until a drain sends one raw unit from the hold to a local catch cell. One raw unit then becomes two product units and fills the hold again. The observer independently lowers a screen to see a product indicator. My witness uses a capacity-three hold, a width-one filtered route into a capacity-one catch cell and a separate observer screen. M0 @1 recruit P0, M0 @3 recruit P1, M1 @5 recruit P0 reproduces every event row, both totals and the final word. It matches the flags and contains all published motifs and reveal bits (computed masks `0x1BE37C6F0011BE378008DF1BE37C6F`, `0x40046F`).

**Unknowable without wiring:** actual materials, capacities, reaction terms, transfer endpoints, the edit verbs, whether P1 caused relief or only coincided with it, and whether `+` signals product or something else. Exact replay establishes sufficiency of the example, not uniqueness or private belief.

## What's missing / lookup & solver lessons learned

- **Follow the remaining physical cause.** CLAUDE-M4 needs kind-producer → recipe eligibility → carrier actuation after opening a view. AGY-M4 needs room deficit → net-negative recipes as well as outgoing pipes. The analogous repeated recruits disguise different missing anchor edges.
- **Rank for replay.** Recipe-shape bits reduced AGY's exact-flag shortlist from five to two, but cannot tell if a screen has an actuator. They did not reduce CLAUDE's two-candidate tie. Gate-sensitive replay resolves both.
- **Quantify discrimination over schedules.** State equality can survive different routes. A discriminator comparing only earliest representatives can be wrong once the time origin is unknown. Report values over every qualifying timing or align the observation to a witnessed event.
- **Event order is not causal identification.** Replay can demonstrate a sufficient wiring for a public witness, but within-tick sort and structural onset masks do not prove unique links between effects.

## Verification

All ten blind xUnit cases pass, including two reconstructed M5 witnesses. The two Vessel-bearing assemblies passed **1,124 tests**, no failures, skips or Vessel warnings. Core was unchanged against HEAD.

```text
Passed!  - Failed:     0, Passed:   402, Skipped:     0, Total:   402, Duration: 989 ms - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   722, Skipped:     0, Total:   722, Duration: 28 s - Gojo.EncodingC.dll (net10.0)
```

Full `dotnet test Gojo.slnx --no-restore -v minimal` exited **0** with **8,069 passing tests** across 20 assemblies, zero failed, zero skipped and zero Vessel warnings. Both Core hash locks passed.
