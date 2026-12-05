# M6 Blind Mystery Pack — CLAUDE

Five puzzles. Each one is a different challenge type, and each runs on Core `VESSEL-5`, which is unchanged since the M6 baseline.

## Conventions for all five puzzles

- **Regime:** `Live`. Legal actions are `recruit` and `cut` on the pipes or recipes (`R<r>`) that the program declares, at tick 1 or later. Stock, law, containment and view edits are fiat and are not allowed.
- **Notation:** `M<m>.c<c>` is a cell. `M<m>.c<c>#k` is the units of kind `k` in that cell. `M<m>.K<j>` is a socket.
- **Socket words:**
  - `+` = 8
  - `-` = 2
  - `0` = 5
  - unread or occluded = 15
- **Clues** are partial. Any field that is not listed is unknown to you.
- **Event-path steps** are written `Kind@tick(m<machine>, A, B)`. What A and B mean depends on the kind:

| Kind | A | B |
|---|---|---|
| `Action` | action ordinal | 0 |
| `Transferred` | pipe | amount |
| `Carried` / `Moved` | parcel | destination cell |
| `Transformed` | recipe | batches |
| `RecipeHeld` | recipe | pressure code |
| `Occluded` | socket | gate |
| `ViewRestored` | socket | 0 |

---

## CLAUDE-M1 — Many-endings world: deduce the branch from end clues

**Horizon:** `T = 6`

```
V 5
T 6
M #2
C 1 F [5#0]
C 1 F []
C 1 F []
C 1 F []
C 2 1,0 ^5
P~ 0-1 1
P~ 0-2 1
P~ 1-2 1
P~ 0-3 1
L in 4 1
R 4#0 -> 4#1 ?L0:+
```

This start world can end in several different ways, depending on which actions are taken. One branch was run in secret.

**Clues observed at `t = 6`:**
- `M0.c1` holds 0.
- `M0.c4#1 ≥ 1`.

**Tasks:**
1. List the reachable endings.
2. Reconstruct the hidden actions: the minimal set, with ticks.
3. Give the chronological event path.
4. Argue that no other minimal story fits the clues.

---

## CLAUDE-M2 — Ambiguous mystery: find every story, then a discriminating clue

**Horizon:** `T = 5`

```
V 5
T 5
M
C 1 1
C 1 0
C 1 0
C 1 0
C 1 0
P~ 0-1 1
P~ 0-2 1
P 1-4 1
P 2-3 1
P 3-4 1
```

**Clue observed at `t = 5`:** `M0.c4 ≥ 1`.

**Tasks:**
1. Find **all** minimal stories that fit the clue.
2. Compare their end states at `t = 5`.
3. Name the smallest additional observation that would tell them apart: one cell at one tick. If an end-state observation cannot do it, say so and give an intermediate tick.

---

## CLAUDE-M3 — Hidden-mechanism lookup

**The bank** (all candidates run with horizon `T = 5`):

**Bank-A**
```
V 5
T 5
M #3
C 2 2,0,0
C 2 0,0,0
C 1 1,0,0
C 1 0,0,0
P~ 0-1 1
P~ 2-3 1
L n1#0 0
L n3 0
R 1#0 -> 1#1 ?L0:+ ?L1:0
R 1#0 -> 1#2 ?L1:+
L n1#1 0
O L2 c3
M #3
C 0.1
L n0 0
K 0.0 ?L0:+
```

**Bank-B**
```
V 5
T 5
M #3
C 2 2,0,0
C 2 0,0,0
C 1 1,0,0
C 1 0,0,0
P~ 0-1 1
P~ 2-3 1
L n1#0 0
L n3 0
R 1#0 -> 1#1 ?L0:+
R 1#0 -> 1#2 ?L1:+
L n1#1 0
O L2 c3
M #3
C 0.1
L n0 0
K 0.0 ?L0:+
```

**Bank-C**
```
V 5
T 5
M #2
C 1 F [6#0]
C 1 F []
C 2 1,0 ^6
P~ 0-1 1
L in 2 1
R 2#0 -> 2#1 ?L0:+
```

**Bank-D**
```
V 5
T 5
M
C 2 2
C 2 0
P~ 0-1 1
P~ 0-1 1
```

**Bank-E**
```
V 5
T 5
M
C 1 1
C 1 0
P~ 0-1 1
L n1 0
O L0
M
C 3 3
C 3 0
K 0.0
P 0-1 1 ?K0:+
```

### The mystery observation

One bank machine was run under one secret `Live` schedule, with horizon `T = 5`.

**Signature** (`VesselSkeleton.Extract`, lag 3):
- **Flags:** `OneWayLatch, CatalystGate, ThresholdGauge, RecruitableSpare, SignalSocket, ViewGate, LocalRecipe, RecipeNeutral`.
- **Motifs:** `Entry<Entry Entry<Exit Entry<FlowAccepted Entry<ThresholdCrossed Entry<Filled Entry<Transformed Exit<Entry Exit<Exit Exit<FlowAccepted Exit<ThresholdCrossed Exit<Filled Exit<Transformed FlowAccepted<Entry FlowAccepted<Exit FlowAccepted<FlowAccepted FlowAccepted<ThresholdCrossed FlowAccepted<Filled FlowAccepted<Transformed TendencyBlocked<Entry TendencyBlocked<Exit TendencyBlocked<FlowAccepted TendencyBlocked<ThresholdCrossed TendencyBlocked<Filled TendencyBlocked<Transformed ThresholdCrossed<Entry ThresholdCrossed<Exit ThresholdCrossed<FlowAccepted ThresholdCrossed<ThresholdCrossed ThresholdCrossed<Filled ThresholdCrossed<Transformed Filled<ThresholdCrossed Filled<Transformed Occluded<Entry Occluded<Exit Occluded<FlowAccepted Occluded<ThresholdCrossed Occluded<Filled Occluded<Transformed Transformed<ThresholdCrossed Transformed<Transformed`.
- **Reveal motifs:** `Entry<Revealed Exit<Revealed FlowAccepted<Revealed TendencyBlocked<Revealed ThresholdCrossed<Revealed Revealed<ThresholdCrossed Occluded<Revealed Revealed<Transformed`, plus "a reveal occurred".

**Anonymized event kinds:** `Occluded@0 Action@1 Transferred@1 Action@2 Transformed@2 Transferred@2 Transferred@2 ViewRestored@2 Transformed@3 RecipeHeld@4 RecipeHeld@5`

**Per-kind totals of the secret machine's first world:** `[3,0,0]` at `t = 0`, and `[1,1,1]` at `t = 5`.

**Tasks:**
1. Rank the bank using structure alone. Show your lookup scores.
2. Verify the shortlisted machines by replay.
3. Say which machine or machines explain the observation.
4. Reconstruct the secret schedule and the story.
5. Report any decoy that your lookup ranked high.

---

## CLAUDE-M4 — Stress probe (expected-failure test)

This puzzle is a deliberate **stress probe**.

**Horizon:** `T = 5`

```
V 5
T 5
M #2
C 1 F [6#0]
C 1 F []
C 2 1,0 ^6
C 1 1,0
C 1 0,0
P~ 0-1 1
P~ 3-4 1
L in 2 1
L n4 0
R 2#0 -> 2#1 ?L0:+
L n2#1 0
O L2 c4
M #2
C 0.1
L n0 0
K 0.0 ?L0:+
```

**Goal at `t = 5`:** socket `M1.K0` reads `+`.

**Tasks — report all of these:**
1. Does anchor-guided smart planning (`VesselStateDiffExplorer.Solve` / `VesselPlanner.Plan`, Live, default budget) solve it?
2. Does bounded brute-force enumeration of Live actions solve it?
3. Give the minimal certified story or stories.
4. Explain *how and why* the failing method fails. Point to the planner's trace if you can.

---

## CLAUDE-M5 — Story reconstruction from the event path alone

No program is given. This is everything a witness recorded of one run.

- **Horizon:** `T = 9`.
- **Actions:** exactly one actuation was taken.

**Chronological event path:**
```
Action@1(m0,0,0) Transferred@1(m0,0,1) Transformed@2(m0,0,1) Occluded@2(m1,0,0) Transferred@2(m0,0,1)
Transformed@3(m0,0,1) Transferred@3(m0,0,1) Transferred@3(m0,1,1) Transformed@4(m0,0,1) Transferred@4(m0,1,1)
Transferred@5(m0,1,1) Transferred@6(m0,1,1) Transferred@7(m0,1,1) Transferred@8(m0,1,1) ViewRestored@8(m1,0,0)
```

**Signature:**
- **Flags:** `OneWayLatch, ThresholdGauge, ExteriorSink, RecruitableSpare, SignalSocket, ViewGate, LocalRecipe, RecipeExpanding, RecipeCrossCell`.
- **Motifs:** `Entry<Exit Entry<FlowAccepted Entry<ThresholdCrossed Entry<Filled Entry<Occluded Entry<Transformed Exit<Exit Exit<FlowAccepted Exit<ThresholdCrossed Exit<Filled Exit<Occluded Exit<Transformed FlowAccepted<Exit FlowAccepted<FlowAccepted FlowAccepted<ThresholdCrossed FlowAccepted<Filled FlowAccepted<Occluded FlowAccepted<Transformed ThresholdCrossed<Exit ThresholdCrossed<FlowAccepted ThresholdCrossed<ThresholdCrossed ThresholdCrossed<Filled ThresholdCrossed<Occluded ThresholdCrossed<Transformed Occluded<Exit Occluded<FlowAccepted Occluded<ThresholdCrossed Occluded<Filled Transformed<Exit Transformed<FlowAccepted Transformed<ThresholdCrossed Transformed<Filled`.
- **Reveal motifs:** "a reveal occurred" only.

**Start and end summary:**
- **M0's bounded cells, total per kind:** `[3,0]` at `t = 0`, and `[0,0]` at `t = 9`.
- **M1:** owns no stock of its own.

**Questions:**
1. From this generated narrative structure alone, what kind of real-world story or mechanism happened?
2. What causal sequence occurred?
3. What is fundamentally **unknowable** without the wiring?
