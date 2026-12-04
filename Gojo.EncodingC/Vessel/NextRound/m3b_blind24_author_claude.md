# M3b Blind-24 Authoring — Claude (L1..L8)

## ITEM L1

### BLIND BLOCK
```vessel
T 6
M
C *
C 5 3
C *
P 0-1 1
P 1-2 1 ?L0:+
L n1 4
```
BINDINGS: (none)
EDITS: (none)
OBSERVE: M0.c1 @t1..6: Count<=5 ; M0.c2 @t6: Count>=1

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** A rain barrel under a downspout has an overflow spout near the brim, so extra rain spills out instead of the barrel bursting.
- **Expected Engine Behavior / Bug Mechanism:**
  - Rain enters from exterior `c0` at 1 unit per tick: the barrel goes 3→4 at t1 and 4→5 at t2.
  - Once `n1 > 4`, landmark `L0` reads `+` and opens the gated spout `P 1-2`, which carries the excess to exterior `c2`.
  - The barrel then plateaus at the brim: inflow is limited by room, so it never exceeds cap 5, and the spill-out count grows. There are no refusals.

## ITEM L2

### BLIND BLOCK
```vessel
T 4
M #2
C 8 4,3
C 8 0,0
C 8 0,0
P 0-1 2 #0
P 0-2 2 #1
```
BINDINGS: (none)
EDITS: (none)
OBSERVE: M0.c1 @t1..4: Count(#1)==0 ; M0.c2 @t1..4: Count(#0)==0

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** A recycling station sorts a mixed bin so that cans go to one hopper and bottles to another, and neither hopper is contaminated.
- **Expected Engine Behavior / Bug Mechanism:**
  - Pipe 0 admits only kind `#0` (cans), and pipe 1 admits only `#1` (bottles). Each moves up to 2 per tick from the Bag source.
  - By t2 `c1 = 4,0` and `c2 = 0,3`, and the source is empty. Each hopper only ever receives its own kind.
  - It runs with zero refusals. The two selective masks are disjoint, so there is no shared-room contention.

## ITEM L3

### BLIND BLOCK
```vessel
T 5
M #2
C 6 3,2
C ?
P 0-1 1
M
C 10 0
O c0
```
BINDINGS: M0 c1 -> M1.0 [0,0]
EDITS: (none)
OBSERVE: M1.c0 @t5: Count==5

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** A household drops off canned and boxed food at a food bank that only tallies "donated items", not what type they are.
- **Expected Engine Behavior / Bug Mechanism:**
  - The kind map `[0,0]` binds the K=2 household onto the K=1 food bank's port. This is a legal `CollapseToBulk` deposit-only seam: both kinds land as the bank's single kind.
  - One unit crosses per tick, alternating kinds by the typed rotor. After 5 ticks the bank holds 5 and the household is `0,0`.
  - There are no refusals, because the pipe only deposits *into* the collapsed proxy and never draws back from it.

## ITEM L4

### BLIND BLOCK
```vessel
T 5
M
C 3 F [4,7,2]
C 1 F []
C *
P 0-1 1
P 1-2 1
```
BINDINGS: (none)
EDITS: (none)
OBSERVE: M0.c1 @t1..5: Order([4,7,2])

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** At a drive-thru, cars pull up to a single pickup window strictly in the order they placed their orders, then drive off.
- **Expected Engine Behavior / Bug Mechanism:**
  - The pickup window `c1` has cap 1, and room is computed from the start-of-tick state, so entry and exit alternate:
    - car 4 enters at t1 and leaves at t2;
    - car 7 enters at t3 and leaves at t4;
    - car 2 enters at t5.
  - Arrivals into `c1` are exactly `[4,7,2]`, with no overtaking.
  - Exits to exterior `c2` are erased to anonymous `0` (Rule B). This is expected, and the observation is placed on `c1` for that reason.

## ITEM L5

### BLIND BLOCK
```vessel
T 6
M #2
C 4 F [5#1,6#0,8#0]
C 4 F []
C 4 F []
P 0-1 1 #0
P~ 0-2 1 #1
```
BINDINGS: (none)
EDITS: M0@2: recruit 1
OBSERVE: M0.c0 @t1: HeadBlocked(pipe=0,kind=#1) ; M0.c1 @t1..6: Order([6,8]) ; M0.c2 @t1..6: Order([5])

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** At a single-lane car wash entrance, an oversized truck at the front blocks every car behind it, until staff open the side bypass lane for trucks.
- **Expected Engine Behavior / Bug Mechanism:**
  - **t1:** the head is truck `5#1`. The car-wash pipe (`#0`) cannot admit it, so this is `HeadBlocked` on pipe 0, as an identity detail. Cars 6 and 8 cannot overtake, and Core `ShortAtSource` is not emitted for this block.
  - **t2:** the bypass spare is recruited before the tick, and truck 5 exits to `c2`.
  - **t3–t4:** cars 6 then 8 enter the wash, in order.
  - Without the edit, the whole queue would stay stuck for all 6 ticks.

## ITEM L6

### BLIND BLOCK
```vessel
T 4
M
C 4 F [3,5,3]
C 4 F []
P 0-1 1
```
BINDINGS: (none)
EDITS: (none)
OBSERVE: M0.c1 @t3: ParcelAt(id=3)

### ANSWER KEY
- **Category:** REFUSAL-ERROR
- **Everyday Concept:** A coat-check desk hands out two claim tickets with the same number, so "return coat #3" is ill-defined.
- **Expected Engine Behavior / Bug Mechanism:**
  - `VesselIdText.Parse` lowers the cell correctly. However, its closing `ValidateWorld` reports `DuplicateParcelId` at `(M0, c0)` with `DetailA = 3`, so the program is not `Ok`.
  - Recording it anyway surfaces the issue as identity refusal data and no ticks run.
  - The engine must not silently pick one of the two "3"s.

## ITEM L7

### BLIND BLOCK
```vessel
T 4
M
C 3 F [11,12]
C 4 0
C 3 F []
P 0-1 1
P~ 1-2 1
```
BINDINGS: (none)
EDITS: M0@3: recruit 1
OBSERVE: M0.c2 @t3..4: ParcelAt(id=11)

### ANSWER KEY
- **Category:** SILENT-BUG
- **Everyday Concept:** A hotel stores guests' luggage and returns each guest's own bag at checkout. The bug is that the storeroom is modelled as an unlabeled pile.
- **Expected Engine Behavior / Bug Mechanism:**
  - Bags 11 and 12 move into the Bag cell `c1` at t1 and t2. Entering a Bag erases identity under Rule B (`IdErased`), and the counts stay correct.
  - At t3 the return pipe is recruited, and an **anonymous** `0` arrives at the pickup `c2`, not bag 11.
  - There are no parse, stitch or edit refusals. The `ParcelAt(id=11)` observation fails as `IdentityErased`. The fix is to make `c1` `C 4 F []`.

## ITEM L8

### BLIND BLOCK
```vessel
T 4
M
C *
C 4 L [21,22]
C 4 F []
P 0-1 1
P 1-2 1
```
BINDINGS: (none)
EDITS: (none)
OBSERVE: M0.c2 @t1..4: Order([22,21])

### ANSWER KEY
- **Category:** BOUNDARY
- **Everyday Concept:** You work memos off the top of your in-tray, but junk mail keeps landing on top every day, so the bottom memo is never reached.
- **Expected Engine Behavior / Bug Mechanism:**
  - **t1:** the top memo 22 pops to `c2`. Exterior `c0` pushes an anonymous `0` onto the top of the Lifo stack in the same tick. Arrivals are appended after removals.
  - **t2 onward:** each tick pops the anonymous junk on top, and a fresh `0` replaces it. Memo 21 stays buried indefinitely.
  - The trace is healthy: one unit out per tick, no refusals, and steady counts. `c2` receives `[22,0,0,0]`, so the Order clause fails. This is LIFO starvation that only identity reveals.
