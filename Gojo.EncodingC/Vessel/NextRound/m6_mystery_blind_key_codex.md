# Private ground-truth key — CODEX

## CODEX-M5 — Hidden source

```vessel
V 5
T 3
M #2
C 1 F [28#0]
C 1 F []
C 3 1,0 ^28
P~ 0-1 1
L in 2 1
L n2#1 0
O L1 c2
R 2#0 -> 2#1:2 ?L0:+
M #2
C 0.1
L n0 1
K 0.0 ?L0:+
```

**Ground truth:** M0 @1 `recruit 0`. A loaded cartridge is carried to a treatment station. Its load does not cross a pipe independently. An expanding local process then creates two units of a new material and raises the proxy gauge past threshold, opening the separate observer's view. The published word shows product present. The later recipe attempt is held by InputShort because the starting ingredient is gone, not because the screen reopened.

Verified path (lag 3 for the signature): `t0 Occluded(M1,K0)` → `t1 Action` and `Carried(#28,M0.c1)` → `t2 Transformed(M0,R0,1)` and `ViewRestored(M1,K0)` → `t3 RecipeHeld(M0,R0,InputShort)`. Flags `0x1EC64`, motifs `0x2104200010821000000108210420`, revealed motifs `0x400367`. The public rows do not establish the gate dependency, stoichiometric terms, actuator verb, initial carrier cell identity independently of the summary, or domain. Same-tick transform and reveal do not alone prove causation.

## CODEX-M1 — Two independent drawers

Each switch can transfer one unit from a private source to its receiving drawer. The four reachable endings at tick 1, in the order of the published two observations, are `(0,0), (1,0), (0,1), (1,1)`. The secret branch opens both. The published pair identifies both hidden edits: **M0 @1 `recruit 0` and M0 @1 `recruit 1`**. Both within-tick orders certify and lead to the same path shape, two actions followed by one unit on each pipe at t1. Full end totals are `[0,1,0,1]`. The unreported source cells c0 and c2 each lose one. No ordering claim is warranted for the equal-tick edits.

## CODEX-M2 — Same freight, two transfer stations

One unit reaches the same receiving bay from either intermediate station. Both one-edit stories are **M0 @1 `recruit 0`** (t1 P0 sends to c1, t2 P2 sends to c3) and **M0 @1 `recruit 1`** (t1 P1 sends to c2, t2 P3 sends to c3). Both produce the complete count vector `[0,0,0,1]` at t2. The automatic one-read discriminator is **M0.c1 at t1**, which is 1 on the first route and 0 on the second. There is no terminal stock discriminator. No recruitment at t2 alone can reach the receiving bay by t2.

## CODEX-M3 — Batch composition, not just a recipe-shaped index hit

**Bank-B only.** Either **M0 @1 `recruit R0`** or **M0 @2 `recruit R0`** fires exactly once on that tick. The two schedules share the same transformation mechanism. If fired at t1, a later input shortage is visible at t2. Bank-A consumes the one unit of #1 but leaves one #0 behind, Bank-C leaves #1 behind, Bank-D makes three output units, and Bank-E transfers #1 without transforming it. The lookup shortlist is A, B, C. A and B have identical complete fingerprints on the index runs. Exact stock vectors and total batch count, not ranking or names, identify B.

## CODEX-M4 — Suppress an already enabled batch

An initialized process must not run. Indeed there is **one** solution in the grid and depth: **M0 @1 `cut R0`**. Its path is the cut action with no later transformation. Start and end totals both `[1,0]`. Cutting at t2 is too late. Brute force tested five schedules including the empty path and certified the single winner. Smart planner returned **Unresolved / NoLegalAction**, one fork. It looks for recipe pressure when meeting a recipe-related target and does not propose disabling an already firing recipe to meet a negative firing clue.
