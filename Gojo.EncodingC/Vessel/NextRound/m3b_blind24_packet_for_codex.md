# Milestone 3b Blind-24 Decoding Packet — Reviewer: codex

You are given **16 strictly blinded Vessel encodings** authored by the other two models (`T`..`OBSERVE`).
They contain a mix of **VALID** everyday M1–M3b encodings, **REFUSAL-ERROR** items (refused by parser/stitch/validator), **SILENT-BUG** items (run cleanly with zero refusals, yet fail the intended physical/identity property!), and **BOUNDARY** traps.

## Your Task (Do NOT run code or read other files — pure blind reading!)
For each item `B01`..`B16`, write:
1. **Verdict:** `VALID` | `REFUSAL-ERROR` | `SILENT-BUG` | `BOUNDARY`
2. **Exact Physical / Engine Behavior (1–2 sentences):** What happens tick-by-tick (or the exact refusal / silent bug mechanism)?
3. **Plain-English Everyday Concept (1 sentence):** What real-world situation/mechanism is this modeling?

Keep each item crisp (3–4 lines max). Write your answers to your assigned output file.

---
## B01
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
BINDINGS:
M0 c1 -> M1.0 [0,0]
OBSERVE:
M1.c0 @t5: Count==5

---
## B02
```vessel
T 4
M
C 3 F [11,12]
C 4 0
C 3 F []
P 0-1 1
P~ 1-2 1
```
EDITS:
M0@3: recruit 1
OBSERVE:
M0.c2 @t3..4: ParcelAt(id=11)

---
## B03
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
OBSERVE:
M0.c2 @t1..6: Order([10,20,30])

---
## B04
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
OBSERVE:
M0.c2 @t6: Count==6

---
## B05
```vessel
T 4
M #2
C 8 4,3
C 8 0,0
C 8 0,0
P 0-1 2 #0
P 0-2 2 #1
```
OBSERVE:
M0.c1 @t1..4: Count(#1)==0 ; M0.c2 @t1..4: Count(#0)==0

---
## B06
```vessel
T 4
M
C 4 F [3,5,3]
C 4 F []
P 0-1 1
```
OBSERVE:
M0.c1 @t3: ParcelAt(id=3)

---
## B07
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
EDITS:
M0@2: cut 0
M0@2: recruit 1
OBSERVE:
M0.c2 @t3: Count==0; M0.L0 @t2: After; M0.L1 @t2: At

---
## B08
```vessel
T 5
M
C 3 F [4,7,2]
C 1 F []
C *
P 0-1 1
P 1-2 1
```
OBSERVE:
M0.c1 @t1..5: Order([4,7,2])

---
## B09
```vessel
T 4
M
C *
C 4 L [21,22]
C 4 F []
P 0-1 1
P 1-2 1
```
OBSERVE:
M0.c2 @t1..4: Order([22,21])

---
## B10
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
OBSERVE:
M0.c1 @t5: Count(#0)==2; M0.c3 @t5: Count(#1)==2; M0.c4 @t5: Count(#2)==2

---
## B11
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
OBSERVE:
M0.c1 @t1..6: Count<=5 ; M0.c2 @t6: Count>=1

---
## B12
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
OBSERVE:
M1.c0 @t3: Count==2

---
## B13
```vessel
T 4
M
C 4 L [10,20]
C 4 F []
C 4 F []
P 0-1 1
```
EDITS:
M0@0: retarget 0 0-2
M0@1: retarget 0 0-1
OBSERVE:
M0.c1 @t4: ParcelAt(id=10); M0.c1 @t0..4: !ParcelAt(id=20)

---
## B14
```vessel
T 5
M #2
C 4 F [11#1,12#0,13#1]
C 4 F []
C 4 F []
P 0-1 1 #0
P~ 0-2 1 #1
```
EDITS:
M0@2: recruit 1
OBSERVE:
M0.c1 @t5: ParcelAt(id=12); M0.c2 @t1..5: Order([11,13])

---
## B15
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
OBSERVE:
M1.c0 @t3: Count(#1)==2; M2.c0 @t3: Count==3

---
## B16
```vessel
T 6
M #2
C 4 F [5#1,6#0,8#0]
C 4 F []
C 4 F []
P 0-1 1 #0
P~ 0-2 1 #1
```
EDITS:
M0@2: recruit 1
OBSERVE:
M0.c0 @t1: HeadBlocked(pipe=0,kind=#1) ; M0.c1 @t1..6: Order([6,8]) ; M0.c2 @t1..6: Order([5])

