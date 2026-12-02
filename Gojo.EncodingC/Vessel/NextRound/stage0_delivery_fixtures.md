# Stage 0 — `DELIVER` Fixtures

Every block below passes `VesselVerifier.VerifyMarkdown(md, check: true)`, including the renumbering and reorientation invariance checks. `VesselStage0Tests` loads this file and runs the Stage-0 gates G1–G6 against it.

**How headings are used.** Headings are lenses for people. The tests use them only to find a block. No runtime logic reads them.

## Anchor conventions

| Lane | Landmark | Meaning |
|---|---|---|
| Arrival | `L t<p> 0` on the pipe into the doorstep | A passage odometer: `+` once a unit has crossed. |
| Occurrence | `L t<p> 0` on the decisive handoff pipe | `+` once the accepted crossing happened. It stays `+` after the unit leaves. |
| Consequent (custody) | `L n<c> 0` on the recipient's cell | `+` while the recipient holds the unit. It ends when the unit is withdrawn. |

Each odometer reads `{-0,+0}` before anything crosses, which the contract counts as "no". An occurrence is therefore never inferred from stock.

---

## local-deliver

This is one machine, a fused interlock. The handoff pipe reads the doorstep's own occupancy landmark (`L0`), so the payload moves on the tick after it arrives.

- Arrival: `L1`, at t1.
- Occurrence: `L2`, at t2.
- Custody: `L3`, from t2.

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
O c2
```

## seamed-deliver

This has three machines: Sender (M0) → Carrier (M1) → Recipient (M2), with request and grant across seams (P188 shape).

How it works:
1. The carrier takes from the sender's exported cell (`C 0.0`).
2. The carrier publishes its doorstep occupancy (`L0`).
3. The recipient gathers that word in `K0` and republishes it as its grant (lane 1).
4. The carrier pushes into the recipient's exported inbox (`C 2.0`) only under that grant (`?K0:+`).

The grant is a relay. It reaches the carrier one tick after the arrival word reaches the recipient. That gives:
- arrival at t1;
- occurrence and custody at t3, one tick later than the local interlock.

The projected sequence of observations is identical to the local one; only its timing differs.

```vessel
V 3
T 6
M
C 1 1
O c0
M
C 0.0
C 1 0
C 2.0
K 2.1
P 0-1 1
P 1-2 1 ?K0:+
L n1 0
L t0 0
L t1 0
O L0
M
C 1 0
K 1.0
L n0 0
O c0 K0 L0
```

## seamed-pull-deliver

This is three machines in which the recipient pulls from the carrier's exported doorstep. There is no grant relay. A single material seam plus a local gate adds **no** latency over the fused interlock: a material proxy settles in the owner's tick.

It also carries the transient-anchor witness. The carrier's path read `L0` (`L @1`) reads `?` from the handoff onward, because the carrier no longer holds anything it can place. The recipient's custody `L0` on M2 persists.

```vessel
V 3
T 6
M
C 1 1
O c0
M
C 0.0
C 1 0
C 1 0
P 0-1 1
P 1-2 1
L @1
O c2
M
C 1.0
C 1 0
P 0-1 1
L t0 0
L n1 0
O L0 L1
```

## accept-granted

This is the arrival-versus-acceptance pair, granted side (P188).
- The payload arrives at the doorstep: `L0` = arrival odometer on pipe 0.
- M1 relays the arrival word back as the grant.
- The handoff (`L1` = occurrence odometer on pipe 1) follows.
- Custody is `L2`.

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
L t0 0
L t1 0
L n2 0
O L0 L1 L2
M
K 0.0
O K0
```

## accept-withheld

This is the same delivery body with the grant withheld: M1 publishes a settled `-`.
- The arrival lane is identical to the granted run.
- The acceptance lane never turns.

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
L t0 0
L t1 0
L n2 0
O L0 L1 L2
M
L {-}
O L0
```

## granted-no-transfer

The grant is given (`+`), but the sender holds nothing. Permission without a crossing never satisfies the receipt contract.

```vessel
V 3
T 6
M
C 1 0
C 1 0
C 1 0
K 1.0
P 0-1 1
P 1-2 1 ?K0:+
L t0 0
L t1 0
L n2 0
O L0 L1 L2
M
L {+}
O L0
```

## prefilled-recipient

This is a negative control: the recipient starts holding a unit, and nothing ever crosses.
- Custody `L2` reads `+` from t0.
- Occurrence `L1` never turns.

The state "consequent without occurrence" is forbidden by the delivery contract.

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
L t1 0
L n2 0
O L1 L2
```

## accepted-then-removed

The payload is delivered (t2). A withdrawal outlet, recruited by the occurrence itself (`^L1:+`), then takes it away (t3).
- Occurrence `L1` stays `+`.
- Custody `L2` ends: `+0` is back at the mark.

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
C *
P 0-1 1
P 1-2 1 ?L0:+
P~ 2-3 1 ^L1:+
L n1 0
L t1 0
L n2 0
O L1 L2
```

## second-taker

One owner exports the same cell on two lanes (an alias: `O c0 c0`). Two foreign takers proxy it, one through each lane.
- The world refuses the second as data, and it never runs (P179).
- `VesselStage0Tests` also builds this contest by combining separate worlds with `VesselAssemble.Combine`, and checks that the stitch is refused atomically there.

```vessel
V 3
T 4
M
C 3 3
O c0 c0
M
C 0.0
C 3 0
P 0-1 1
O c1
M
C 0.1
C 3 0
P 0-1 1
O c1
```
