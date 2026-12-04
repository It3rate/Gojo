## ITEM C1

### BLIND BLOCK
```vessel
T 4
M
C *
C 4 2
C 4 0
P 0-1 1
P 1-2 1 ?L0:+
L n1 2
```
OBSERVE: M0.c2 @t4: Count()==3

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** An air conditioner's condensate tray redirects excess into a catch bottle after the water rises above the side outlet.
- **Expected Engine Behavior / Bug Mechanism:** At tick 1 the tray rises from two to three and the bottle receives nothing. At ticks 2–4 one unit enters the tray and one leaves it each tick, so the tray stays at three and the bottle ends at three.

## ITEM C2

### BLIND BLOCK
```vessel
T 3
M #2
C 6 0,4
C 2 0,0
C 4 4,0
C 4 0,0
P 0-1 2 #1
P 2-1 1 #0
P 1-3 1 #0
```
EDITS:
M0@1: cut 1
M0@2: recruit 1
OBSERVE: M0.c3 @t3: Count(#0)==0

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** Shredded paper fills a recycling feed chamber and blocks bottles even though the chamber's outlet would pass bottles.
- **Expected Engine Behavior / Bug Mechanism:** At tick 1 the bottle feed is cut and two paper units fill the shared chamber. The bottle feed is active at ticks 2 and 3, but the chamber has no room and its outlet cannot remove paper, so the bottle collector remains empty.

## ITEM C3

### BLIND BLOCK
```vessel
T 3
M #2
C 4 2,0
C 4 0,2
O c0 c1
M #2
C ?
C ?
C 4 0,0
C 4 0,0
P 0-2 1 #1
P 1-3 1 #0
O c2 c3
```
BINDINGS:
M1 c0 -> M0.0 [1,0]
M1 c1 -> M0.1 [1,0]
OBSERVE: M1.c2 @t3: Count(#1)==2

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** Two grades of clean laundry pass from a sorting station to a folding station that numbers the same grades in opposite order.
- **Expected Engine Behavior / Bug Mechanism:** At ticks 1 and 2 the first route draws grade 0 in the supplying machine's coordinates and delivers it as grade 1 in the receiving machine; the second route does the converse. At tick 3 both supply cells are empty and the two receiving bins each hold two units of their locally selected grade.

## ITEM C4

### BLIND BLOCK
```vessel
T 4
M
C 3 F [17,8,29]
C 3 F []
C 3 F []
P 0-1 1
P 1-2 1
```
OBSERVE: M0.c2 @t1..4: Order([17,8,29])

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** Numbered rolls advance through a food pickup lane in the order in which they were loaded, not in ticket-number order.
- **Expected Engine Behavior / Bug Mechanism:** At tick 1 roll 17 reaches the middle lane, but cannot pass through it in that tick. The final lane receives 17, 8 and 29 at ticks 2, 3 and 4, respectively, with their identities intact.

## ITEM C5

### BLIND BLOCK
```vessel
T 4
M #2
C 4 L [19#0,27#1,31#1]
C 2 F []
C 3 F []
P 0-1 1 #0
P~ 0-2 1 #1
```
EDITS:
M0@2: recruit 1
M0@4: cut 1
OBSERVE: M0.c1 @t4: ParcelAt(id=19)

### ANSWER KEY
- **Category:** VALID
- **Everyday Concept:** A baggage compartment cannot release the case at the back until the two other cases in front of it have been moved to a holding lane.
- **Expected Engine Behavior / Bug Mechanism:** At tick 1 the extraction route is head-blocked by 31. At ticks 2 and 3 the newly recruited staging route takes 31 then 27, exposing 19; tick 4 takes 19 and leaves both blockers in staging.

## ITEM C6

### BLIND BLOCK
```vessel
T 1
M
C 3 F [63,70]
C 2 0
P 0-1 1 2:1
```

### ANSWER KEY
- **Category:** REFUSAL-ERROR
- **Everyday Concept:** A ticket dispenser purports to consume two individually tracked tickets whenever it hands out one.
- **Expected Engine Behavior / Bug Mechanism:** The cost syntax is valid scalar syntax, but the pipe touches an ordered owner and therefore must have unit cost. Identity validation returns UnsupportedIdentityCost as data, rather than picking which ticket survives.

## ITEM C7

### BLIND BLOCK
```vessel
T 3
M
C 3 F [44,56,61]
C 3 0
C 3 F []
P 0-1 1
P 1-2 1
```
OBSERVE: M0.c2 @t3: ParcelAt(id=44)

### ANSWER KEY
- **Category:** SILENT-BUG
- **Everyday Concept:** A repair counter is supposed to return the customer's exact numbered watch after putting it through an intake bin.
- **Expected Engine Behavior / Bug Mechanism:** The world runs without refusals, but the middle bag erases watch 44's ID at tick 1 and the two other IDs on subsequent arrivals. The output has anonymous units at ticks 2 and 3, so the expected exact receipt of 44 fails despite positive throughput.

## ITEM C8

### BLIND BLOCK
```vessel
T 3
M
C 2 F [81,92]
C 1 F [73]
C 4 F []
P 0-1 1
P 1-2 1
```
OBSERVE: M0.c2 @t1..3: Order([73,81])

### ANSWER KEY
- **Category:** BOUNDARY
- **Everyday Concept:** An automated mail transfer hatch must be empty at the beginning of a cycle to take the next tray, even if it ejects its current tray during that cycle.
- **Expected Engine Behavior / Bug Mechanism:** Tick 1 ejects 73 but rejects the offered 81 because the hatch had no room at the start. Tick 2 admits 81 without relaying it; tick 3 ejects 81 but again admits nothing, leaving 92 in the upstream queue.
