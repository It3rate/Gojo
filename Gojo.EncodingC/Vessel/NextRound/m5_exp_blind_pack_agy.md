# Milestone 5 Phase 1 — Blind Challenge Pack (`AGY`)

Four unseen Core `VESSEL-5` programs (`AGY-1` through `AGY-4`). All programs are strictly anonymized (no English identifiers, no comments, no domain hints). Evaluate every puzzle under `VesselRegime.Live` (declared-mechanism actuations only; no fiat edits, no topology rewrites, no direct `gate`/`ungate` on view sockets).

---

## Puzzle `AGY-1` — Start → Goal Plausible Path (`Live`)

### Start Program

```vessel
V 5
T 5
M #2
C 1 F [1#0]
C 1 F []
C 1 F []
C 2 1,0 ^1
P~ 0-1 1
P~ 1-2 1
L in 3 1
R 3#0 -> 3#1 ?L0:+
```

### Goal State Target (at `t = 5`)

- Region containment: cell `(M0, c3)` inside region `(M0, c2)` (`WantInside = true`).
- Stock count: cell `(M0, c3)`, kind `#1` `>= 1`.
- All other cells/kinds: unconstrained.

### Task

1. Compute the Start → Goal state diff.
2. Find a minimal certified `Live` actuation path (or prove impossibility) and project its certified `VesselEventPath`.
3. Extract `VesselSkeletonSignature` (flags and motifs) on the certified run.
4. State the plausible physical story connecting Start to Goal.

---

## Puzzle `AGY-2` — Multi-Path Start → Goal (`Live`)

### Start Program

```vessel
V 5
T 4
M
C 1 1
L n0 0
O L0
M #3
C 1 0,0,0
C 1 1,0,0
C 3 1,0,0
C 2 0,1,0
P~ 1-0 1
P~ 3-2 1 #1
L n0 0
L n2#2 0
L n2#1 0
R 2#0+2#1 -> 2#2 ?L2:+
K 0.0 ?L0:0 ?L1:0
```

### Goal State Target (at `t = 4`)

- Observer visibility: `(M1, K0)` occluded (`WantOccluded = true`).
- All other cells/kinds: unconstrained.

### Task

1. Compute the Start → Goal state diff.
2. Enumerate **all** genuinely distinct minimal certified `Live` plausible event paths bridging Start and Goal, contrasting their event trajectories and end states.
3. Extract `VesselSkeletonSignature` (flags and motifs) on the certified runs.
4. Explain the distinct physical mechanisms represented by the minimal paths.

---

## Puzzle `AGY-3` — Blind Mechanism Decode

### Program

```vessel
V 5
T 5
M #3
C 1 F [1#0]
C 1 F []
C 2 1,0,0 ^1
C 1 1,0,0
C 1 0,0,0
P~ 0-1 1
P~ 3-4 1
L in 2 1
L n4 0
R 2#0 -> 2#1 ?L1:+
R 2#0 -> 2#2 ?L0:+ ?L1:0
L n2#2 0
L n2#1 0
O L2 L3 c4
M #3
C 0.2
L n0 0
K 0.0 ?L0:+
K 0.1 ?L0:+
```

### Timed Actuation Schedule (`T = 5`)

- `(M0, @1, "recruit 0")`
- `(M0, @3, "recruit 1")`

### Task

1. Trace the exact tick-by-tick physical and epistemic trajectory (`t = 0..5`) without any hints.
2. Identify the role of every cell, kind (`#0`, `#1`, `#2`), recipe (`R0`, `R1`), view gate (`M1.K0`, `M1.K1`), and why the timing gap between `@1` and `@3` matters (what happens if `recruit 1` occurs at `@1` instead?).
3. Extract `VesselSkeletonSignature` (flags and key motifs) on the scheduled run.
4. Describe a concrete real-world mechanism matching this exact V5 structure.

---

## Puzzle `AGY-4` — Start → Goal Feasibility Check (`Live`)

### Start Program

```vessel
V 5
T 5
M #2
C 2 F [1#0]
C 2 1,0 ^1
C 2 0,0
P~ 0-2 1
R 2#0 -> 2#1
```

### Goal State Target (at `t = 5`)

- Stock count: cell `(M0, c2)`, kind `#1` `>= 1`.
- All other cells/kinds: unconstrained.

### Task

1. Compute the Start → Goal state diff.
2. Determine whether a certified `Live` path exists (`VesselPlanner.Plan` / `VesselCertify.Path`).
3. If certified, report the minimal path; if impossible, diagnose the exact Core V5 physical barrier(s) and explain why the apparent shortcut (`recruit 0`) fails.
4. Extract `VesselSkeletonSignature` (flags and motifs).
