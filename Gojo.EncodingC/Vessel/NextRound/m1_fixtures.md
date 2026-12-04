# Milestone 1 Executable Fixtures (`m1_fixtures.md`)

All `B06`, `B07`, `C03`, `C06`, `C07`, `C08`, `C09` blocks are **verbatim** from the sealed blind-benchmark corpus (see [m1_fixture_manifest.md](m1_fixture_manifest.md)). Every block passes `VesselVerifier.VerifyMarkdown(md, check: true)`.

## B06

```vessel
V 3
T 14
M
C 3 3
O c0
M
C 0.0
C 2 0
C *
C 14 0
P 0-1 1 ?L0:-
P 2-3 1
P 1-0 1 ?L1:+ ?L2:-
L t0 1
L n3 6
L t2 1
O c1
```

## B07

```vessel
V 3
T 14
M
C 3 3
O c0
M
C 0.0
C 2 0
C *
C 14 0
P 0-1 1 ?L0:- ?L1:+
P 2-3 1
L t0 1
L n3 2
O c1
```

## C03

```vessel
V 3
T 8
M
C 1 1
C 1 0
P 0-1 1
L t0 0
O c1 L0
M
C 0.0
C 1 1
C 1 0
C 1 0
K 0.1
P 1-3 1 ?K0:+
P 0-2 1 ?K0:+ ?L0:+
L t0 0
L t1 0
L n2 0
L n3 0
O L0 L1 L2 L3
M
K 1.1
G K0 +
L r0 4
O L0 G0
```

## C06

```vessel
V 3
T 8
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?L2:0
P 2-0 1
L t0 0
L n0 0
L t1 0
O c1 c2 L0 L1 L2
M
C 0.0
C 1 0
C 0.1
C 4 4
C *
P 0-1 1
P 3-4 1
P 1-2 1 ?L1:0
L n1 0
L n3 0
O L0
```

## C07

```vessel
V 3
T 8
M
C 1 1
C 1 0
P 0-1 1
L t0 0
L n0 0
O c1 L0 L1
M
C 0.0
C 1 0
P 0-1 1
L t0 0
L n1 0
O L0 L1
```

## C08

```vessel
V 3
T 6
M
C 3 3
C 3 0
K 1.0
P 0-1 1 ?K0:0
L t0 0
L b0 0
O c1 L0 L1
M
C 1 1
C 1 0
P 0-1 1
L n1 0
O L0
```

## C09

```vessel
V 3
T 6
M
C 3 3
C 0 0
C 3 0
P 0-1 1
P 1-2 1
L t1 0
L b0 0
O c2 L0 L1
```

## m1-c-spare

```vessel
V 3
T 8
M
C 2 1
C 1.0
P~ 0-1 1
L t0 0
O L0
M
C 1 1
C 1 0
P~ 0-1 1
O c0
```

## m1-c-exterior

```vessel
V 3
T 8
M
C 2 1
C 1.0
P~ 0-1 1
L t0 0
O L0
M
C 1 1
C *
P~ 0-1 1
O c0
```

## m1-c-build

```vessel
V 3
T 8
M
C 2 1
C 1.0
P~ 0-1 1
L t0 0
O L0
M
C 1 1
C 1 0
O c0
```

## m1-c-gate

```vessel
V 3
T 8
M
C 2 1
C 1.0
K 1.1
P 0-1 1 ?K0:0
L t0 0
O L0
M
C 1 1
C 1 0
P~ 0-1 1
L n0 0
O c0 L0
```

## m1-c-contested

```vessel
V 3
T 6
M
C 1 1
C 1.0
P 0-1 1
L t0 0
O L0
M
C 1 0
O c0
M
C 1 1
C 1.0
P 0-1 1
O c0
```

## m1-c-cycle

```vessel
V 3
T 6
M
C 1 1
C 1 1
P 0-1 1
P 1-0 1
L t0 0
O c0 c1 L0
```

## m1-d-room-contested

```vessel
V 3
T 4
M
C 2 2
C 2 2
C 1 0
P 0-2 1
P 1-2 1
L b0 0
L b1 0
O c2 L0 L1
```

## m1-d-roundtrip

```vessel
V 3
T 4
M
C 1 1
C 1 0
P 0-1 1
P 1-0 1
O c0 c1
```

## m1-d-dangling-open

```vessel
V 3
T 4
M
C 1 1
C ?
C 5.0
C 1 0
K ?
P 0-1 1
P 0-2 1
P 0-3 1 ?K0:+
O c0
```
