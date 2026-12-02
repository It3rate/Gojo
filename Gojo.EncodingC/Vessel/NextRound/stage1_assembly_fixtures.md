# Stage 1 Parent-Reuse Fixtures

Every block below passes `VesselVerifier.VerifyMarkdown(md, check: true)`. `VesselStage1Tests` composes these parts with `VesselOperators` (`Nest`, `ChainPrescribed`, `Observe`, `Drive`) and checks the gates A1–A8 against them. Headings are lenses for people; only the test uses them, to find a block.

## deliver-part

This is a closed, reusable delivery: sender c0 → doorstep c1 → recipient c2, with a fused interlock on the handoff.

| Port lane | Contents |
|---|---|
| 0 | the recipient cell `c2`, for a downstream taker |
| 1 | the occurrence odometer `L2`: `t1 0` on the handoff pipe, which is the completion word |
| 2 | custody `L3`: `n2 0` |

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

## store-part

This is a downstream store with two open slots:
- a formal material proxy `C ?`, the source it takes from;
- a formal completion socket `K ?`, its admission.

It pulls into its own store c1 only while `K0` reads `+`.
- `L0` = `t0 0` is the store's own occurrence.
- `L1` = `n1 0` is its custody.

Until both slots are bound, the pipe touching the open proxy is reported as an open-slot note, not as a refusal.

```vessel
V 3
T 6
M
C ?
C 1 0
K ?
P 0-1 1 ?K0:+
L t0 0
L n1 0
O L0 L1
```

## word-relay

This is a single socket republished on its own port. It adds exactly one tick of word latency to any word chained through it.

```vessel
V 3
T 6
M
K ?
O K0
```

## readonly-observer

This proxies a cell and reads it (`L0` = `n0 0`). No pipe touches the proxy, so it takes nothing.

```vessel
V 3
T 6
M
C ?
L n0 0
O L0
```

## taking-observer

This looks like an observer, but a pipe drains its proxy into its own cell. `Observe` refuses it.

```vessel
V 3
T 6
M
C ?
C 1 0
P 0-1 1
L n1 0
O L0
```

## pulse-source

A one-tick pulse. One unit passes through the flash cell c1, so `L0` (`n1 0`) reads `+` at t1 only.

```vessel
V 3
T 6
M
C 1 1
C 1 0
C *
P 0-1 1
P 1-2 1
L n1 0
O L0
```

## pulse-consumer

This consumer is gated on a coincidence: the chained word in `K0` **and** its own local one-tick window `L0` (`n1 0`, `+` at t1 only) must both read `+`.

| Lane | Contents |
|---|---|
| `L1` | `t2 0`: the consumer's occurrence |
| `L2` | `n4 0`: its custody |

With the pulse chained directly, both reads coincide and the goods cross at t2. With one relay hop in between, the word arrives a tick late, the window has closed, and nothing ever crosses.

```vessel
V 3
T 6
M
C 1 1
C 1 0
C *
C 1 1
C 1 0
K ?
P 0-1 1
P 1-2 1
P 3-4 1 ?K0:+ ?L0:+
L n1 0
L t2 0
L n4 0
O L1 L2
```

## constant-grant

A driver that publishes a settled `+`, used with `Drive` as a gate that never waits.

```vessel
V 3
T 6
M
L {+}
O L0
```
