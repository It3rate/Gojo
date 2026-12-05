# M5 Blind Challenge Pack — CLAUDE

There are four puzzles. Every program parses and runs on Core `VESSEL-5` at commit `e35e6a26`.

**Conventions for all four puzzles:**
- **Machines and cells** are written `M<m>.c<c>`.
- **Socket words** use the four-state word alphabet:
  - `+` = `After` (bit 8)
  - `-` = `Before` (bit 2)
  - `0` = `AtFromBefore | AtFromAfter` (bits 1 and 4)
  - unread or occluded = `AllMask` (15)
- **"Inside region `M.r`"** means the cell is `r` itself, or rides (at any depth) on a carrier that sits in `r`.
- **Timed edits** `(m, t, edit)` are applied to machine `m` at tick `t`, before that tick's step.
- **Regime:** `Live` for every Start→Goal puzzle. Only actuations of declared mechanisms are allowed (`recruit` / `cut` / `plug`). Stock, law, containment and view edits are not allowed.
- **What to submit for each puzzle:**
  - **Puzzle 1 and Puzzle 2:** the minimal edit set (machine, tick, edit), plus the event path.
  - **Puzzle 3:** your decoded scenario.
  - **Puzzle 4:** a path, or an impossibility verdict naming the exact physical reason.

---

## CLAUDE-1 — Start→Goal

**Horizon:** `T = 5`. **Regime:** `Live`.

```
V 5
T 5
M
C 1 F [4]
C 1 F []
C 2 1 ^4
C 3 2
P~ 0-1 1
L in 2 1
L n3 0
O L0 L1
M
K 0.0
K 0.1 ?K0:+
```

**Target at tick 5:** socket `M1.K1` reads a word in `{+}`. All other fields are don't-care.

---

## CLAUDE-2 — Start→Goal (multi-step and/or multi-path)

**Horizon:** `T = 5`. **Regime:** `Live`.

```
V 5
T 5
M
C 1 F [7]
C 1 F [5]
C 1 F []
C 1 F []
C 2 2 ^7
P~ 0-1 1
P~ 1-2 1
P~ 1-3 1
```

**Target at tick 5:** cell `M0.c4` is inside region `M0.c1`. All other fields are don't-care.

**What to report:**
- every minimal plausible path;
- whether any shorter path exists, and if not, why.

---

## CLAUDE-3 — Blind mechanism decode

**Horizon:** `T = 8`.

```
V 5
T 8
M #2
C 1 F [3#0]
C 1 F []
C 4 2,0 ^3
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

**Actuation schedule (timed edits):** `(0, 1, "recruit 0")`, `(1, 5, "recruit 0")`.

**Tasks:**
- Run the program with this schedule.
- Extract its `VesselSkeletonSignature` (flags and motifs) and its event path.
- State what everyday physical or epistemic scenario it models, and what `M1` knows at ticks 4 and 8.

---

## CLAUDE-4 — Start→Goal

**Horizon:** `T = 4`. **Regime:** `Live`.

```
V 5
T 4
M
C 1 F [2]
C 5 0
C 2 2 ^2
P~ 0-1 1
```

**Target at tick 4:** cell `M0.c2` is inside region `M0.c1`. All other fields are don't-care.
