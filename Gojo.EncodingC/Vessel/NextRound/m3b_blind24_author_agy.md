# Milestone 3b Blind 24 Authoring Packet — Agy (`A1`..`A8`)

## ITEM A1

### BLIND BLOCK
```vessel
T 6
M
C 4 3
C 4 4
C 10 0
L n0 0
P 0-2 1
P~ 1-2 1 ^L0:0
```
BINDINGS: none
EDITS: none
OBSERVE: M0.c2 @t6: Count==6

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** Automatic reserve backup tank (or backup generator) that switches on seamlessly to sustain a steady load as soon as the primary tank runs dry.
- **Expected Engine Behavior / Bug Mechanism:** On ticks 1–3, active pipe `p0` drains `c0` into `c2` (`n0: 3 -> 0`, `n2: 0 -> 3`), causing `L0 (n0 0)` to transition from `After (+)` to `AtFromAfter (>)` at end of tick 3. At the start of tick 4, spare `p1 (^L0:0)` automatically recruits and supplies `c2` from reserve `c1` on ticks 4–6 (`n1: 4 -> 1`, `n2: 3 -> 6`), sustaining uninterrupted 1/tick delivery with zero refusals.

---

## ITEM A2

### BLIND BLOCK
```vessel
T 5
M #3
C 6 2,2,2
C 4 0,0,0
C 4 0,0,0
C 4 0,0,0
C 4 0,0,0
P 0-1 1 #0
P 0-2 2 #1,2
P 2-3 1 #1
P 2-4 1 #2
```
BINDINGS: none
EDITS: none
OBSERVE: M0.c1 @t5: Count(#0)==2; M0.c3 @t5: Count(#1)==2; M0.c4 @t5: Count(#2)==2

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** Two-stage three-way sorter (such as a coin or recycling cascade) separating a mixed 3-kind hopper into three pure output bins with zero cross-contamination.
- **Expected Engine Behavior / Bug Mechanism:** On ticks 1–2, selective `#0` pipe `p0` draws `#0` into `c1` (without perturbing `_krot`) while multi-kind `#1,2` pipe `p1` (`Width = 2`) draws one `#1` and one `#2` per tick into intermediate separator `c2`. On ticks 2–3, `p2 (#1)` and `p3 (#2)` split `c2` cleanly into pure bins `c3=(0,2,0)` and `c4=(0,0,2)`, settling at `c1=(2,0,0)`, `c3=(0,2,0)`, `c4=(0,0,2)` by tick 3.

---

## ITEM A3

### BLIND BLOCK
```vessel
T 3
M #2
C 6 2,3
C ?
C ?
P 0-1 1 #0
P 0-2 1 #1
M #2
C 4 0,0
O c0
M
C 6 0
O c0
```
BINDINGS:
M0 c1 -> M1.0 [1,0]
M0 c2 -> M2.0 [0,0]
EDITS: none
OBSERVE: M1.c0 @t3: Count(#1)==2; M2.c0 @t3: Count==3

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** A sorting station routing reusable items to a mirror-labeled partner warehouse (bijective kind swap) while dumping scrap into a bulk compactor/smelter (`CollapseToBulk`).
- **Expected Engine Behavior / Bug Mechanism:** `VesselIdStitch.Stitch` accepts both bindings (`M0->M1` as `Bijection [1,0]`, `M0->M2` as directed `CollapseToBulk [0,0]` with forward-only push pipe `p1`). Over ticks 1–3, `p0` transfers 2 units of `M0.#0` into `M1.c0` remapped as `M1.#1` (`(0,2)`), while `p1` transfers 3 units of `M0.#1` into bulk `M2.c0` (`(3)`, `Coarsened = true`), emptying `M0.c0` cleanly.

---

## ITEM A4

### BLIND BLOCK
```vessel
T 6
M
C 4 L [10,20,30]
C 4 L []
C 4 L []
L n0 0
P 0-1 1
P~ 1-2 1 ^L0:0
```
BINDINGS: none
EDITS: none
OBSERVE: M0.c2 @t1..6: Order([10,20,30])

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** Double-stack restacking (moving a stack of numbered plates or files onto a temporary stack until empty, then transferring to a destination stack to restore the original bottom-to-top order).
- **Expected Engine Behavior / Bug Mechanism:** On ticks 1–3, `p0` pops `c0 = L[10,20,30]` top-first into `c1`, inverting it to `c1 = L[30,20,10]` and triggering `L0 (n0 0) -> AtFromAfter (>)` at end of tick 3. At tick 4, spare `p1 (^L0:0)` recruits and pops `c1` top-first (`10`, `20`, `30`) across ticks 4–6, delivering arrivals in exact order `[10, 20, 30]` and restoring `c2 = L[10,20,30]`.

---

## ITEM A5

### BLIND BLOCK
```vessel
T 5
M #2
C 4 F [11#1,12#0,13#1]
C 4 F []
C 4 F []
P 0-1 1 #0
P~ 0-2 1 #1
```
BINDINGS: none
EDITS:
M0@2: recruit 1
OBSERVE: M0.c1 @t5: ParcelAt(id=12); M0.c2 @t1..5: Order([11,13])

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** A single-lane drive-thru express window head-blocked by a slow order at the front of the queue until a pull-ahead waiting bay opens to clear it and restore FIFO flow.
- **Expected Engine Behavior / Bug Mechanism:** At tick 1, express pipe `p0 (#0)` cannot scan past front parcel `11#1` and emits `HeadBlocked(BlockingParcelId=11, BlockingKind=1)` with zero movement. At `@2`, `recruit 1` activates pull-ahead lane `p1 (#1 -> c2)`: tick 2 clears `11#1` into `c2`, tick 3 delivers newly unblocked `12#0` into `c1`, and tick 4 routes `13#1` into `c2`, ending with `c1 = F[12#0]` and `c2 = F[11#1, 13#1]`.

---

## ITEM A6

### BLIND BLOCK
```vessel
T 3
M
C 4 4
C ?
P 0-1 1 2:1
M
C 4 F []
O c0
```
BINDINGS:
M0 c1 -> M1.0
EDITS: none
OBSERVE: M1.c0 @t3: Count==2

### ANSWER KEY
- **Category:** REFUSAL-ERROR
- **Everyday Concept:** Attempting to connect a 2-to-1 batch compressor pipe (`2:1` cost) across a proxy seam directly into a discrete FIFO parcel queue.
- **Expected Engine Behavior / Bug Mechanism:** Both `M0` (K=1 Bag-only with `2:1` cost) and `M1` (K=1 empty `Fifo`) parse cleanly on their own via `VesselIdText.Parse`, because `M0.c1` is still formal `?`. When `VesselIdStitch.Stitch` binds `M0 c1 -> M1.0`, `ValidateWorld` resolves `p0.B` to ordered owner `M1.c0` and atomically refuses the stitch with `VesselIdRefusalKind.UnsupportedIdentityCost` (`Cost == 2 != 1` on a pipe touching an ordered owner cell).

---

## ITEM A7

### BLIND BLOCK
```vessel
T 4
M
C 4 L [10,20]
C 4 F []
C 4 F []
P 0-1 1
```
BINDINGS: none
EDITS:
M0@0: retarget 0 0-2
M0@1: retarget 0 0-1
OBSERVE: M0.c1 @t4: ParcelAt(id=10); M0.c1 @t0..4: !ParcelAt(id=20)

### ANSWER KEY
- **Category:** SILENT-BUG
- **Everyday Concept:** Intended to retrieve buried parcel `10` from under blocker `20` in a LIFO truck by diverting `20` to staging bay `c2` for one tick before switching back to delivery bay `c1`, but broken by an off-by-one switch tick (`@1` instead of `@2`).
- **Expected Engine Behavior / Bug Mechanism:** Parses and executes with zero refusals, yet fails the intended isolation silently: `@0: retarget 0 0-2` points `p0` to staging `c2`, and `@1: retarget 0 0-1` executes *before* tick 1, overwriting it right back to `0-1` before a single tick fires. On tick 1, `p0` pops blocker `20` directly into delivery bay `c1` (contaminating `c1`), and on tick 2 pops `10` behind it (`c1 = F[20,10]`, `c2 = F[]`); the restore edit must be at `@2` (`@(depth+1)`).

---

## ITEM A8

### BLIND BLOCK
```vessel
T 3
M #2
C *
C 4 L [50#0]
C 4 F []
P 0-1 1 #1
P~ 1-2 1 #0
L o1 0
L q1 0
```
BINDINGS: none
EDITS:
M0@2: cut 0
M0@2: recruit 1
OBSERVE: M0.c2 @t3: Count==0; M0.L0 @t2: After; M0.L1 @t2: At

### ANSWER KEY
- **Category:** BOUNDARY
- **Everyday Concept:** Anonymous exterior debris (`0#1`) falling onto the top of a vertical chimney/hopper (`Lifo`) physically caps and head-blocks a tracked item (`50#0`) beneath it from exiting a selective chute (`#0`), even though the chute is structurally open with empty room downstream.
- **Expected Engine Behavior / Bug Mechanism:** Valid boundary case with zero refusals: at tick 1, exterior `*` pipe `p0 (#1)` pushes anonymous `VesselParcel(Id: 0, Kind: 1)` onto the top of `Lifo c1` (`L[50#0, 0#1]`). At `@2`, `cut 0` stops inflow and `recruit 1` activates selective `#0` exit `p1 (1-2)`: ticks 2–3 emit `HeadBlocked(BlockingParcelId=0, BlockingKind=1)` with `c2` staying empty (`0` moved), while `L0 (o1 0)` reads `After (+)` (structural exit with room = 1) and `L1 (q1 0)` stays `At ({<,>})` (head-payable exits = 0).
