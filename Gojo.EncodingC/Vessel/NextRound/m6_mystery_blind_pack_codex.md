# CODEX — Public mystery packet

Live only. Bounds below count primitive edits. Ignore equal-tick order when two schedules produce identical evidence.

## CODEX-M1

```vessel
V 5
T 1
M
C 1 1
C 1 0
C 1 1
C 1 0
P~ 0-1 1
P~ 2-3 1
```

Grid {1}; depth ≤2. At t1, M0.c1 = 1 and M0.c3 = 1. Enumerate reachable endings and infer the hidden actuation set.

## CODEX-M2

```vessel
V 5
T 2
M
C 1 1
C 1 0
C 1 0
C 1 0
P~ 0-1 1
P~ 0-2 1
P 1-3 1
P 2-3 1
```

Grid {1,2}; depth ≤2. At t2, M0.c3 = 1. Find all minimum stories and one distinguishing observation, if any.

## CODEX-M3

### Bank-A

```vessel
V 5
T 2
M #3
C 4 2,1,0
C 3 0,0,0
R~ 0#0+0#1 -> 1#2
```

### Bank-B

```vessel
V 5
T 2
M #3
C 4 2,1,0
C 3 0,0,0
R~ 0#0:2+0#1 -> 1#2
```

### Bank-C

```vessel
V 5
T 2
M #3
C 4 2,1,0
C 3 0,0,0
R~ 0#0:2 -> 1#2
```

### Bank-D

```vessel
V 5
T 2
M #3
C 4 2,1,0
C 3 0,0,0
R~ 0#0:2+0#1 -> 1#2:3
```

### Bank-E

```vessel
V 5
T 2
M #3
C 4 2,1,0
C 3 0,0,0
P~ 0-1 1 #1
```

Grid {1,2}; depth ≤1. At t2, M0.c0 = [0,0,0], M0.c1 = [0,0,1]. One recipe batch was observed in [1,2]. Use lookup then replay to identify the candidates and schedules.

## CODEX-M4

```vessel
V 5
T 2
M
C 1 1
C 1 0
R 0 -> 1
```

Stress probe. Grid {1,2}; depth ≤1. There were no R0 firings in ticks 1–2. Compare smart and bounded exhaustive search.

## CODEX-M5

No wiring supplied. Horizon 3. M0 selected totals, t0 → t3: c0 1→0, c1 0→1, c2 1→2. M1.K0 word: 15 → 8.

Event rows use `tick enum-value machine A B` with the Core V5 event-path API's field meanings. Signature row uses hexadecimal `flags motifs revealedMotifs` at lag 3.

```text
1EC64 2104200010821000000108210420 400367
0 5 1 0 0
1 0 0 0 0
1 1 0 28 1
2 3 0 0 1
2 8 1 0 0
3 4 0 0 0
```

What happened in order? Give a plausible interpretation and identify what the evidence cannot determine.
