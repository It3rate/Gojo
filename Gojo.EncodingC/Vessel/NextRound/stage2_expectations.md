# Stage 2: Passive Expectation Machines and Flagship Scenes

Every block below is plain VESSEL-3 and passes `VesselVerifier.VerifyMarkdown(md, check: true)`, including the renumbering and reorientation invariance checks.

There are three groups of blocks:
- **Expectation templates.** Each carries open slots (`C ?`, `K ?`). It reads its body only through non-taking proxies and word sockets, and **no pipe of an expectation touches a proxy cell**.
- **Bodies.** Live machines that carry no expectation of their own.
- **Scenes.** A body with its expectations attached, exactly as `VesselExpectation.Attach` composes them: body first, then each expectation, then any load frame. `VesselStage2Tests` checks that its own composition writes the same text as each scene.

Headings are lenses for people; only the test reads them, to find a block. Nothing in the runtime or in any verdict reads a heading.

---

# Expectation templates

## expect-retention

A P177 non-taking proxy plus a P156 judging goal. `L0` is the held stock against mark 2. Goal `G L0 +` wants it above the mark.

`G0` (lane 0) reads as met (`{-0,+0}`) while the stock is held, and as `+` ("would have to rise") from the first tick it drops to the mark.

```vessel
V 3
T 6
M
C ?
L n0 2
G L0 +
O G0 L0
```

## expect-drainage

A non-taking proxy on the vessel, plus its own deadline: a fuse cell (c1, 4 units burning to the outside) and a one-shot "missed" latch (c3 → c4).

The latch fires only when the fuse is spent (`L1` at `+0`) **while** the vessel still holds stock (`L0` at `+`).

| Lane | Contents | Reading |
|---|---|---|
| 0 | the latch (`L2`) | conformance |
| 1 | vessel occupancy (`L0`) | — |

```vessel
V 3
T 7
M
C ?
C 4 4
C *
C 1 1
C 1 0
P 1-2 1
P 3-4 1 ?L1:+0 ?L0:+
L n0 0
L n1 0
L n4 0
O L2 L0
```

## expect-support

A body-relative support read. Two non-taking proxies, the seat load and the box's own strength reference, are compared by an atom mark: `L n0 n1`. The reading is `-` or at the mark while the load is within strength, and `+` once it exceeds it.

```vessel
V 3
T 6
M
C ?
C ?
L n0 n1
O L0
```

## expect-acceptance

Two word sockets: occurrence (`K0`) and custody (`K1`). There is a one-shot flag (c0 → c1) that latches when custody reads `+` while occurrence still reads at the mark, that is, custody without any accepted crossing. It touches no material of the body.

```vessel
V 3
T 6
M
K ?
K ?
C 1 1
C 1 0
P 0-1 1 ?K1:+ ?K0:-0,+0
L n1 0
O L0
```

## expect-natural-course

A non-taking proxy on the ground cell and a word socket on the season.

A "premature" flag (c1 → c2) latches when the leaf reaches the ground **while** the season still reads `+` (summer). A drop after the season turns (winter) never sets it.

| Lane | Contents |
|---|---|
| 0 | the flag (`L1`) |
| 1 | the ground read (`L0`) |

```vessel
V 3
T 7
M
C ?
K ?
C 1 1
C 1 0
P 1-2 1 ?K0:+ ?L0:+
L n0 0
L n2 0
O L1 L0
```

---

# Bodies

## bucket-intact

3 units held, plus an exterior. It exports the held cell.

```vessel
V 3
T 6
M
C 3 3
C *
O c0
```

## bucket-leaky

The same vessel with a one-way drain to the exterior, one unit per tick. The broken bucket and the colander both use **this exact body**.

```vessel
V 3
T 7
M
C 3 3
C *
P 0-1 1
O c0
```

## box-sturdy

| Cell | Contents |
|---|---|
| c0 | contents (3) |
| c1 | seat (load, capacity 6) |
| c2 | the box's constitutive strength reference (4, no pipes, constant) |

`L0` = `n1 n2` compares load with strength. When the load exceeds strength, two rupture spares are recruited: the seat collapses to the exterior, and the contents spill. `L1` = `t0 0` is the rupture witness, the passage odometer on the seat-collapse spare.

It exports contents, seat and strength, plus `L0` and `L1`.

```vessel
V 3
T 6
M
C 3 3
C 6 0
C 4 4
C *
P~ 1-3 6 ^L0:+
P~ 0-3 3 ^L0:+
L n1 n2
L t0 0
O c0 c1 c2 L0 L1
```

## box-flimsy

Identical to the sturdy box except for its strength reference (2).

```vessel
V 3
T 6
M
C 3 3
C 6 0
C 2 2
C *
P~ 1-3 6 ^L0:+
P~ 0-3 3 ^L0:+
L n1 n2
L t0 0
O c0 c1 c2 L0 L1
```

## sitter

The SIT-ON load frame. A body of 3 units pours into a seat it proxies, one unit per tick. It is a deliberate **load driver**, not an expectation, and is attached with `Nest`.

```vessel
V 3
T 6
M
C ?
C 3 3
P 1-0 1
L n1 0
O L0
```

## deliver-genuine

A local delivery: sender → doorstep → recipient, with a fused interlock.

| Port lane | Contents |
|---|---|
| 0 | the recipient cell |
| 1 | the occurrence odometer (`t1 0`) |
| 2 | custody (`n2 0`) |

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1 ?L0:+
L n1 0
L t0 0
L t1 0
L n2 0
O c2 L2 L3
```

## deliver-prefilled

The same delivery shape, but nothing is sent and the recipient already holds a unit: custody without occurrence.

```vessel
V 3
T 6
M
C 1 0
C 1 0
C 1 1
P 0-1 1
P 1-2 1 ?L0:+
L n1 0
L t0 0
L t1 0
L n2 0
O c2 L2 L3
```

## deliver-relayed

A seamed delivery for REFINE.
- The carrier (M0) takes nothing. It owns the sender, doorstep and recipient, and publishes doorstep occupancy.
- A grant desk (M1) relays that word back as an acceptance grant.
- The handoff waits for the grant, so it lands one tick after the local interlock.

The occurrence is on M0 `L2`, and custody is on M0 `L3`.

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
K 1.0
P 0-1 1
P 1-2 1 ?K0:+
L n1 0
L t0 0
L t1 0
L n2 0
O L0
M
K 0.0
O K0
```

## deliver-withheld

The same seamed delivery, but the grant desk publishes a settled `-`. The parcel waits at the doorstep forever.

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
K 1.0
P 0-1 1
P 1-2 1 ?K0:+
L n1 0
L t0 0
L t1 0
L n2 0
O L0
M
L {-}
O L0
```

## leaf-tree

The leaf (c0) hangs on the branch. The ground is c1. The season is a fuse (c2, 3 units), read by `L0` = `n2 0`: `+` while summer burns, `+0` once winter arrives at t3.

There are two spares:
- the natural drop, recruited by winter (`^L0:+0`);
- a tear outlet whose own trigger never holds (`^L0:-`), so only a probe can recruit it.

It exports the ground cell and the season word.

```vessel
V 3
T 7
M
C 1 1
C 1 0
C 3 3
C *
P 2-3 1
P~ 0-1 1 ^L0:+0
P~ 0-1 1 ^L0:-
L n2 0
L n1 0
O c1 L0
```

---

# Scenes

## scene-intact-bucket

```vessel
V 3
T 6
M
C 3 3
C *
O c0
M
C 0.0
L n0 2
G L0 +
O G0 L0
```

## scene-broken-bucket

```vessel
V 3
T 7
M
C 3 3
C *
P 0-1 1
O c0
M
C 0.0
L n0 2
G L0 +
O G0 L0
```

## scene-colander

```vessel
V 3
T 7
M
C 3 3
C *
P 0-1 1
O c0
M
C 0.0
C 4 4
C *
C 1 1
C 1 0
P 1-2 1
P 3-4 1 ?L1:+0 ?L0:+
L n0 0
L n1 0
L n4 0
O L2 L0
```

## scene-flimsy-sit

The flimsy box carries its retention and support expectations, and the sitter loads its seat.

```vessel
V 3
T 6
M
C 3 3
C 6 0
C 2 2
C *
P~ 1-3 6 ^L0:+
P~ 0-3 3 ^L0:+
L n1 n2
L t0 0
O c0 c1 c2 L0 L1
M
C 0.0
L n0 2
G L0 +
O G0 L0
M
C 0.1
C 0.2
L n0 n1
O L0
M
C 0.1
C 3 3
P 1-0 1
L n1 0
O L0
```

## scene-acceptance-decoy

```vessel
V 3
T 6
M
C 1 0
C 1 0
C 1 1
P 0-1 1
P 1-2 1 ?L0:+
L n1 0
L t0 0
L t1 0
L n2 0
O c2 L2 L3
M
K 0.1
K 0.2
C 1 1
C 1 0
P 0-1 1 ?K1:+ ?K0:-0,+0
L n1 0
O L0
```

## scene-leaf

```vessel
V 3
T 7
M
C 1 1
C 1 0
C 3 3
C *
P 2-3 1
P~ 0-1 1 ^L0:+0
P~ 0-1 1 ^L0:-
L n2 0
L n1 0
O c1 L0
M
C 0.0
K 0.1
C 1 1
C 1 0
P 1-2 1 ?K0:+ ?L0:+
L n0 0
L n2 0
O L1 L0
```


## box-of-fragile-eggs

The outer box supports the load, while a distinct interior threshold recruits the egg-loss outlet. Equal outer behavior does not guarantee intact contents.

```vessel
V 3
T 7
M
C 2 2
C 2 0
C 3 3
C *
C 1 1
C 1 1
P~ 0-3 1 ^L0:+
P~ 5-3 1 ^L2:+
L n1 n2
L t0 0
L n1 n4
L t1 0
O c0 c1 c2 L1 c5 L3
M
C 2 2
C 0.1
P 0-1 2
M
C 0.0
L n0 2
G L0 0,+
O G0 L0
M
C 0.1
C 0.2
L n0 n1
G L0 -,0
O G0 L0
M
C 0.4
L n0 1
G L0 0,+
O G0
```
