# Phase 1 blind packet

## CODEX-1

```vessel
V 5
T 1
M #3
C 4 2,1,0
C 3 0,0,0
R~ 0#0:2+0#1 -> 1#2
```

Regime Live. At tick 1, M0.c0 = [0,0,0], M0.c1 = [0,0,1], and X[0] = 1. Find a minimal certified path.

## CODEX-2

```vessel
V 5
T 2
M
C 1 F [63]
C 1 F []
C 1 F []
C 1 F []
C 3 2 ^63
P~ 0-1 1
P~ 0-2 1
P 1-3 1
P 2-3 1
L in 4 3
```

Regime Live. At tick 2, M0.c4 is in M0.c3 and M0.c4 has count 2. Find the minimal certified paths.

## CODEX-3

```vessel
V 5
T 4
M
C 1 1
L n0 0
O L0
M #2
C 1 F [84#0]
C 1 F []
C 3 1,0 ^84
P~ 0-1 1
L in 2 1
K 0.0 ?L0:-
R 2#0 -> 2#1:2 ?L0:+
```

Schedule: M1 @2 `recruit 0`. Extract the fingerprint and event path, and infer a scenario consistent with them.

## CODEX-4

```vessel
V 5
T 2
M
C 1 F [75]
C 3 0
C 2 1 ^75
P~ 0-1 1
L in 2 1
```

Regime Live. At tick 2, M0.c2 is in M0.c1 and M0.c2 has count 1. Find a minimal certified path or provide a physical obstruction.
