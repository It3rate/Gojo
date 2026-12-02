# Stage 3 Verified Scene Library

All blocks below are pure `VESSEL-3` scenes verified under `VesselVerifier.VerifyMarkdown(md, check: true)` (renumbering and reorientation invariance included). Level-2 headings (`## <name>`) identify each block for `VesselParser.ExtractBlocks`.

# 1. Release Triad (`P099` Last Straw / `P100` Spark / `P106` Fuse)

All three realizations align to the identical untimed coarse consequent on their exterior store landmark `L1` (`L n<store> 0`): a preloaded store of `5` units releases cleanly to empty (`+` -> `+0`, zero jumps).

## release-last-straw
```vessel
V 3
T 6
M
C 9 5
C 1 1
C *
P 1-0 1
P~ 0-2 9 ^L0:{0,+}
L n0 6
L n0 0
O L1 c0
```

## release-spark
```vessel
V 3
T 6
M
C 9 5
C 1 1
C 1 0
C *
P 1-2 1
P 0-3 9 ?L0:+
L n2 0
L n0 0
O L1 c0
```

## release-fuse
```vessel
V 3
T 6
M
C 3 3
C *
C 9 5
C *
P 0-1 1
P 2-3 9 ?L0:0
L n0 0
L n2 0
O L1 c2
```

# 2. Goal-Pursuit With Obstacle & Revision (Abandonment vs. Failure)

Driver `c0` feeds waypoint `c1` (`P0`) into goal destination `c2` via primary path `P1`, with recruitable spare bypass `P2` (`P~`) activated when driver backpressure `L2` (`L b0 0`) reads `+`. Supports clean completion (`t=4`), mid-horizon `cut 1` + spare revision (`t=6`), blocked failure (`cut 1` + `cut 2` -> persistent `b0 > 0`), and abandonment (`WithdrawDriverMidRun` -> zero pressure `b0 == 0`).

## pursuit-obstacle-revision
```vessel
V 3
T 8
M
C 4 4
C 2 0
C 4 0
P 0-1 1
P 1-2 1
P~ 1-2 1 ^L2:+
L n2 3
L t1 0
L b0 0
L t2 0
G L0 {0,+}
O L0 L2 L3 c2
```

# 3. Composed Multi-Frame Scenes for Selective Segmentation

## seg-deliver-store-clean
```vessel
V 3
T 6
M
C 1 1
C 1 0
P 0-1 1
L t0 0
L b0 0
O c1 L0 L1
M
C 0.0
C 2 0
K 0.1
P 0-1 1 ?K0:+
L t0 0
L n1 0
O L0 L1 c1
```

## seg-deliver-store-blocked
```vessel
V 3
T 6
M
C 2 2
C 1 0
P 0-1 1
L t0 0
L b0 0
O c1 L0 L1
M
C 1 0
L n0 0
O L0
M
C 0.0
C 2 0
K 1.0
P 0-1 1 ?K0:+
L t0 0
L n1 0
O L0 L1 c1
```

## seg-deliver-store-contested
```vessel
V 3
T 6
M
C 1 1
C 1 0
P 0-1 1
L t0 0
L b0 0
O c1 L0 L1
M
C 0.0
C 2 0
K 0.1
P 0-1 1 ?K0:+
L t0 0
L n1 0
O L0 L1 c1
M
C 0.0
C 2 0
P 0-1 1
L t0 0
O L0
```

## seg-deliver-store-with-side-event
```vessel
V 3
T 6
M
C 1 1
C 1 0
P 0-1 1
L t0 0
L b0 0
O c1 L0 L1
M
C 0.0
C 2 0
K 0.1
P 0-1 1 ?K0:+
L t0 0
L n1 0
O L0 L1 c1
M
C 2 2
C 2 0
P 0-1 1
L t0 0
L n1 0
O L0 c1
```

# 4. Deliberately Unresolved Degenerate Pair

Two structurally distinct machines (`degen-pair-a` has 3 cells and 2 pipes; `degen-pair-b` has 4 cells, 3 pipes including an unreachable internal dormant spare, and 2 landmarks) whose aligned exterior projection (`L0`, `c2`) is indistinguishable across the bounded exterior probe vocabulary.

## degen-pair-a
```vessel
V 3
T 6
M
C 4 2
C 4 0
C 4 0
P 0-1 1
P 1-2 1
L n2 0
O L0 c2
```

## degen-pair-b
```vessel
V 3
T 6
M
C 4 2
C 4 0
C 4 0
C 4 0
P 0-1 1
P 1-2 1
P~ 1-3 1 ^L1:+
L n2 0
L n0 9
O L0 c2
```

# 5. Composable Segmentation Parts (Nested Assembly Building Blocks)

Formal-slot building blocks whose `VesselOperators.ChainPrescribed` / `VesselAssemble.Combine` compositions match the multi-machine `seg-deliver-store-*` scenes above while carrying full nested `VesselAssemblyWitness` part paths.

## seg-part-deliver
```vessel
V 3
T 6
M
C 1 1
C 1 0
P 0-1 1
L t0 0
L b0 0
O c1 L0 L1
```

## seg-part-deliver-queued
```vessel
V 3
T 6
M
C 2 2
C 1 0
P 0-1 1
L t0 0
L b0 0
O c1 L0 L1
```

## seg-part-store
```vessel
V 3
T 6
M
C ?
C 2 0
K ?
P 0-1 1 ?K0:+
L t0 0
L n1 0
O L0 L1 c1
```

## seg-part-grant-closed
```vessel
V 3
T 6
M
C 1 0
L n0 0
O L0
```

## seg-part-foreign-taker
```vessel
V 3
T 6
M
C ?
C 2 0
P 0-1 1
L t0 0
O L0
```

## seg-part-side-event
```vessel
V 3
T 6
M
C 2 2
C 2 0
P 0-1 1
L t0 0
L n1 0
O L0 c1
```
