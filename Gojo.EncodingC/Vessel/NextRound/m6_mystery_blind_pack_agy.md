# Milestone 6 Phase 1 — Blind Mystery Pack (`AGY`)

Five unseen Core `VESSEL-5` mystery puzzles (`AGY-M1` through `AGY-M5`). All programs and observations are strictly anonymized (zero English identifiers, zero comments, zero domain hints). Evaluate every Start→Goal puzzle under `VesselRegime.Live` (declared-mechanism actuations only: `recruit`/`cut`; no fiat edits, no topology rewrites, no direct `gate`/`ungate` on view sockets).

---

## Puzzle `AGY-M1` — Many-Endings World → Branch Deduction from Partial End Clues

**Horizon:** `T = 4`. **Regime:** `Live`.

### Start World

```vessel
V 5
T 4
M #4
C 1 F [1#0]
C 1 F []
C 1 F []
C 4 1,0,0,0 ^1
C 2 0,1,0,0
C 2 0,0,1,0
P~ 0-1 1
P~ 0-2 1
P~ 4-3 1 #1
P~ 5-3 1 #2
L in 3 1
R 3#0+3#1 -> 3#3 ?L0:+
R 3#0+3#2 -> 3#2:2 ?L0:+
```

### Partial End Clues (at `t = 4`)

- `M0.c3#3 >= 1`
- All other cells, regions, and kinds are **unobserved** ("don't care").

### Tasks

1. Verify how many distinct final states are reachable from this Start world under bounded `Live` actuations (`depth <= 2`).
2. Reconstruct the minimal `Live` actuation sequence and chronological `VesselEventPath` consistent with the partial end clue.
3. Deduce the unobserved forensic end-state side-effects (which region `c3` ended in, and which bulk cells drained vs. remained untouched).

---

## Puzzle `AGY-M2` — Ambiguous Mystery → Multi-Story Enumeration + Discriminating Clue

**Horizon:** `T = 3`. **Regime:** `Live`.

### Start World

```vessel
V 5
T 3
M #3
C 3 1,1,0
C 3 2,0,0
C 3 0,0,0
R~ 0#0+0#1 -> 2#2
R~ 1#0:2 -> 2#2
L n2#2 0
O L0
M
K 0.0
```

### Partial End Clues (at `t = 3`)

- `M0.c2#2 >= 1`
- `M1.K0` is unoccluded and reads `+` (`After`, bit `8`).
- All other cells and kinds are **unobserved**.

### Tasks

1. Enumerate **all** genuinely distinct minimal `Live` stories matching the partial end clues and project each `VesselEventPath`.
2. Identify a **minimal discriminating observation** (specific cell/kind at `t = 3`, or confirm whether an intermediate tick is required) that separates the candidate stories.

---

## Puzzle `AGY-M3` — Hidden-Mechanism Lookup Mystery (5-Machine Mini-Bank)

Below is a miniature bank of 5 anonymized Core `V 5` machines (`Bank-A` through `Bank-E`). ONE secret machine in the bank was run under a secret `Live` actuation schedule to produce the mystery observation below.

### Candidate Mini-Bank

#### `Bank-A`
```vessel
V 5
T 5
M
C 1 1
L n0 0
O L0
M #2
C 1 F [1#0]
C 1 F []
C 3 1,0 ^1
P~ 0-1 1
L in 2 1
K 0.0 ?L0:-
R 2#0 -> 2#1:2 ?L0:+
```

#### `Bank-B`
```vessel
V 5
T 6
M #3
C 1 F [1#0]
C 1 F []
C 4 1,1,0 ^1
P~ 0-1 1
L in 2 1
L n2#2 0
O L1
R 2#0+2#1 -> 2#2 ?L0:+
M
C 1 1
C 1 0
P~ 0-1 1
L n0 0
K 0.0 ?L0:0
```

#### `Bank-C`
```vessel
V 5
T 6
M #2
C 1 F [1#0]
C 1 F []
C 3 2,0 ^1
P~ 0-1 1
L in 2 1
L n2#1 0
O L1
R 2#0 -> 2#1 ?L0:+
M
C 1 1
C 1 0
P~ 0-1 1
L n0 0
K 0.0 ?L0:0
```

#### `Bank-D`
```vessel
V 5
T 5
M #2
C 1 F [1#0]
C 1 F []
C 3 2,0 ^1
P~ 0-1 1
L in 2 1
L n2#1 0
O L1
R 2#0 -> 2#1 ?L0:+
M
C 1 1
L n0 0
K 0.0 ?L0:0
```

#### `Bank-E`
```vessel
V 5
T 5
M #2
C 1 F [1#0]
C 1 F []
C 3 3,0 ^1
C 6 0,0
P~ 0-1 1
L in 2 1
R 2#0 -> 2#1:2 ?L0:+
L z0 0
R 2#0 -> 3#0 ?L1:+
O L1
M
C 1 1
C 1 0
P~ 0-1 1
L n0 0
K 0.0 ?L0:+
```

### Anonymized Mystery Observation

- **Observed Static & Recipe-Shape Flags:** `OneWayLatch, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe, RecipeNeutral`
- **Observed Key Motifs:** includes `Carried ≺ Transformed` and `Transformed ≺ Entry`
- **Observed `RevealedMotifs`:** `RevealedObserved`, `Carried ≺ Revealed`, `Occluded ≺ Revealed`, `Transformed ≺ Revealed`
- **Observed Chronological `VesselEventPath` Snippet:**
  `t0:Occluded(M1,0,0) -> t1:Action(M0,0,0) -> t1:Carried(M0,1,1) -> t2:Transformed(M0,0,1) -> t3:Transformed(M0,0,1) -> t4:Action(M1,1,0) -> t4:RecipeHeld(M0,0,0) -> t4:Transferred(M1,0,1) -> t4:ViewRestored(M1,0,0) -> t5:RecipeHeld(M0,0,0) -> t6:RecipeHeld(M0,0,0)`

### Tasks

1. Use English-free structural lookup (`VesselSkeletonSignature`) to filter/rank `Bank-A`..`Bank-E` (noting pre-M6 vs. upgraded M6 shortlist size).
2. Replay and certify which machine(s) in the bank explain the mystery observation, and reconstruct the hidden `Live` actuation schedule and story.

---

## Puzzle `AGY-M4` — Stress / Expected-Failure Probe

> **Note to Blind Solver:** `AGY-M4` is deliberately designed as a **stress / expected-failure probe**. Report honestly: (a) does anchor-guided smart planning (`VesselPlanner.Plan` / `VesselStateDiffExplorer`) solve it, (b) does bounded brute-force `Live` search solve it, and (c) **how/why does it succeed or fail**?

**Horizon:** `T = 5`. **Regime:** `Live`.

### Start World

```vessel
V 5
T 5
M #3
C 1 F [1#0]
C 1 F []
C 3 2,1,0 ^1
C 3 0,0,0
P~ 0-1 1
L in 2 1
R 2#0 -> 2#2:2 ?L0:+
R~ 2#1 -> 3#1
```

### Goal State Target (at `t = 5`)

- `M0.c2#2 >= 2`
- All other cells and kinds are unconstrained.

---

## Puzzle `AGY-M5` — Event-Path-Only Blind Story Reconstruction (NO Wiring Shown)

You are given **ONLY** the anonymized chronological `VesselEventPath`, the extracted `VesselSkeletonSignature`, and minimal Start/End summary counts from a hidden Core `V 5` run over `T = 6` (zero Vessel program text, zero pipe/recipe wiring).

### Observed `VesselEventPath` (`T = 6`)

```text
t0:Occluded(M1,0,0)
t1:Action(M0,0,0)
t1:Carried(M0,5,1)
t2:RecipeHeld(M0,0,2)
t3:Action(M0,1,0)
t3:Transformed(M0,0,1)
t3:Transferred(M0,1,1)
t4:RecipeHeld(M0,0,2)
t5:Action(M1,2,0)
t5:RecipeHeld(M0,0,2)
t5:Transferred(M1,0,1)
t5:ViewRestored(M1,0,0)
t6:RecipeHeld(M0,0,2)
```
*(Reminder: in `RecipeHeld(Machine, Recipe, B)`, `B = 2` is `VesselRecipePressureKind.RoomShort`.)*

### Observed `VesselSkeletonSignature`

- **Flags:** `OneWayLatch, MultiKindFilter, OrderedIndividuals, ThresholdGauge, RecruitableSpare, SignalSocket, RideAlongCarrier, ViewGate, LocalRecipe, RecipeExpanding`
- **Key Motifs:** `Carried ≺ Transformed`, `Occluded ≺ Transformed`, `Entry ≺ Transformed`, `TendencyBlocked ≺ Transformed`, `Transformed ≺ Entry`, `Transformed ≺ FlowAccepted`, `Transformed ≺ Filled`
- **RevealedMotifs:** `RevealedObserved`, `Entry ≺ Revealed`, `Exit ≺ Revealed`, `FlowAccepted ≺ Revealed`, `ThresholdCrossed ≺ Revealed`, `Transformed ≺ Revealed`

### Minimal Start / End Summary Counts

- **Start (`t = 0`):** `M0` total stock across all cells = `4`; `M1.K0` occluded = `true`.
- **End (`t = 6`):** `M0` total stock across all cells = `5`; `M1.K0` occluded = `false`, word = `+` (`After`, bit `8`).

### Tasks

1. From this narrative structure alone (without seeing any wiring), reconstruct the causal sequence and propose a concrete real-world physical/epistemic story matching every step.
2. State explicitly what remains **fundamentally unknowable** from the event path, signature, and summary totals alone without seeing the underlying `V 5` wiring.
