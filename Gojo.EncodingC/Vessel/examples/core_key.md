# Answer key: VESSEL-2 blind specimens (withhold during blind rating)

Every trace and T+1 claim below was produced by
`python3 vessel_verify.py blind_specimens.md [--edit "S:M:EDIT"]`. The claims
are pinned in `test_vessel.py`. `--check` passes on all five machines: cell
renumbering, whole-machine reorientation, `Sides.Agree`, and accounting. In
each section below, the label `M0` names the first machine of the specimen and
`M1` the second, as the verifier prints them.

## Specimen 1: a Möbius band and a cylinder (one-sided vs two-sided closure)

**Structure.** Both machines have three sites, each a forward face (cells 0–2)
and an opposed face (cells 3–5) pinned by `J`. Opposed-face lanes are written
the way Gojo writes the other orientation: defined on the reversed order and
used `@!`, so `P 4-3 1 @!` moves 3→4, the same physical way as `0-1`.

- **M0, the cylinder.** Each face is its own closed loop: `0→1→2→0` and
  `3→4→5→3`. The traveler never leaves the forward face.
- **M1, the Möbius band.** One loop passes through both faces. The pipe
  `2-3` joins the forward face of site 2 to the opposed face of site 0, and
  `0-5 @!` joins the opposed face of site 2 back to the forward face of site
  0. These are the two face-flipping joins. The traveler needs two laps to
  return to its own face.

**Shared port.** `L p0 1 -0` reads the **site** (both faces), so the word is
`-0` ("arrived at the site") at t0, 3, 6, 9, 12 and `-` otherwise in both
machines: `port traces identical across machines: True`. The difference shows
in the signed flows. M1's flows go `-1` on the opposed lanes, because there the
step runs Against the lane's definition. The orientation reversal is visible
in the trace but not on the port.

**T+1**

| Edit | M0 cylinder | M1 Möbius |
| --- | --- | --- |
| refine the read to one face: `landmark n0 1; watch L1` | `-0` every 3 ticks | `-0` every 6; at t3 the occupant is on the other face (`-`); siblings split |
| `reorient 2` (rewrite the seam's definition) | — | identical trace: the same sites move the same way |
| `reverse 2` (reverse the seam's use) | the loop's closing pipe now points back; the traveler stops at cell 2 from t3 | the seam points back; the traveler stops at cell 2 |
| `fill 3 1` (a second traveler on the opposed face of site 0) | still identical ports: two travelers, one per face | still identical: two travelers half a band apart |

The last row matters: the double cover hides the twist from any face-blind
read, however much material is added. Only a face-resolving read separates the
two. Specimen 1 is a degenerate realization of "closed path" where
orientation, not topology of the occupied sites, is the hidden difference.

## Specimen 2: an hourglass (sand timer), with the flip as a lever

**Structure.** Cell 0 is the upper bulb (6 grains, capacity 6). Cell 1 is the
neck (capacity 1). Cell 2 is the lower bulb (capacity 6). Cell 3 is a
three-position lever (capacity 2, at 2), read by `L0 = L n3 1`. Both pipes are
defined top to bottom and **use** the lever's word (`@L0`): lever at 2 means
`+`, With; at 1 it means at the mark, a stay; at 0 it means `-`, Against. The
lever is the glass's attitude: upright, on its side, or flipped. Port lanes:
`L1 = L n0 0` (upper bulb against empty) and `L2 = L n2 n0` (lower bulb
against upper bulb).

**Trace.**

- The neck lets one grain through every two ticks. `b` on the upper pipe
  alternates `1 0 1 …`: sand backs up above the throat.
- At t6 the bulbs hold 3 and 3. `L2` reads `-0`, at level having come up from
  below: half the time has run.
- At t11 `L1` reads `+0`. The upper bulb reached empty from above: the time
  is up. At t12 the last grain lands, and from then on nothing moves.

**T+1**

| Edit | Result |
| --- | --- |
| `fill 3 0@6` (flip the glass halfway) | flow reverses one tick later (`f -1`); the upper bulb is back to 6 at t12 |
| `fill 3 1` (lay it on its side) | the lever sits at its mark, so both pipes stay: frozen at 6/0/0 |
| `cap 1 2` (a wider neck) | one grain a tick; empty at t6 and done at t7 instead of t12 |
| `reorient 0; reorient 1` (define both pipes bottom to top) | identical counts; flows read `-1`: the same motion, written on the other orientation |

## Specimen 3: a canal lock, with an invertible goal

**Structure.** Cell 0 is the upper water and cell 2 the lower water (both
exterior). Cell 1 is the lock chamber (capacity 8, level 2). Cells 3, 4 and 5
are the boat's places: below the lock, in the chamber, above it.

- `L0 = L n1 8`: chamber against the upper level. `L1 = L n1 2`: chamber
  against the lower level. These two exact landmarks share a read, so
  `Sides.Agree` is checked every tick.
- `L2 = L @4`: the boat's side of the chamber along the route
  `3 → 4 → 5`. Its approach edge says which way the boat came in.
- `L3 = L o4 1`: the boat's option point, an exit opening from the chamber.
- The valves are levelling pipes. Fill `1-0 @L0` runs Against (water in)
  while the chamber is below 8. Drain `1-2 @L1` runs With (water out) while
  the chamber is above 2. Both stay when level. Each valve comes as a parallel
  pair, which is how OR is written:
  - fill opens while the boat is `-0` (in the chamber, came from below), or
    while it is `+` and the goal says "go down" (`G0:-`);
  - drain opens while the boat is `+0` (came from above), or while it is `-`
    and the goal says "go up" (`G0:+`).
- The gates are `P 3-4 @G0 ?L1:0` (lower gate, opens only when the chamber
  is level with the lower water) and `P 4-5 @G0 ?L0:0` (upper gate). The boat
  steps on the **goal's error word**: the goal's hand.
- `G L2 +`: the boat wants to be above the lock.

**Trace.**

1. t1: the chamber is already level with the lower water, so the boat enters.
2. The boat reads `-0`, so fill runs 2 a tick: levels 4, 6, 8.
3. t4: the chamber is level with the upper water (`L0 -0`) and the option
   point opens (`L3 -0`).
4. t5: the boat leaves upward. `g0 = 0` and the error word becomes `+0`, met
   with heading kept.
5. Nothing moves afterwards. The run was 5 when the goal was met, and the sum
   stays at 6.

**T+1**

| Edit | Result |
| --- | --- |
| `invert 0` (goal becomes "below", `-`) | already met at t0: the same machine stays idle |
| `fill 3 0; fill 5 1; invert 0` (boat starts above, wants down) | fill to 8, enter at t4 (`+0`, came from above), drain 8→2, leave at t8; goal met |
| previous plus `ungate 0; gate 0 L2:0` (fill valve ignores the approach edge) | fill and drain both open while the boat is in the chamber: level stuck at 6, the boat stranded, run growing (11 at t10) |
| `invert 0@2` (change your mind inside the chamber) | the boat now steps down, but the valves still read its approach edge (`-0`): the chamber fills to 8, the lower gate stays shut and the boat waits at the upper level with its run growing. Approach memory is the chamber's heading memory, and it does not follow a changed goal |

The third row is the point of the specimen. The **same level** has to mean
"keep filling" for a boat that came from below and "keep draining" for one
that came from above. Only the 4-state word tells them apart.

## Specimen 4: a flushing cistern (siphon relaxation oscillator)

**Structure.** One cistern (capacity 9) is fed one unit a tick from the
exterior. A drain of width 3 is gated on `+,+0` of a **banded landmark**
`L n1 5 2`: it opens above 7, stays open on the way down through 3–7, and
shuts below 3.

**Trace.** 0 → 8 one a tick, reading `-0` inside the band on the way up, so
the drain stays shut. At 8 it reads `+` and the drain opens: 6, 4 (`+0` on the
way down, still open), then 2 (`-`), shut. It refills 3 … 8 and the cycle
repeats with period 9: a sawtooth with a fast flush. The same level, 6,
reads `-0` (shut) at t6 and `+0` (open) at t9. That is hysteresis as approach
memory, from one landmark and one gate.

**T+1**

| Edit | Result |
| --- | --- |
| `res 0 0` (no band, exact mark) | chatter: 4, 5, 6, 4, 5, 6 … tiny frequent flushes |
| `ungate 1; gate 1 L0:+` (forget the way-down edge) | it closes as soon as it re-enters the band: oscillates 6–8 |
| `width 1 1` (drain no faster than the fill) | once open it never closes: holds at 8 for good |
| `mark 0 3` (band reaches down to 1) | the level can never leave below the band, so the flush never ends: a running cistern stuck at 1 |
| `ungate 1` | always draining: holds at 1 |

## Notes for graders

- No specimen line names anything. Delete every landmark and goal from
  Specimen 1 and the physics is unchanged; in Specimens 2–4 the landmarks
  are wired into pipes, so deleting one is a visible structural edit.
- The 4-state word is load-bearing in Specimens 3 (approach edge as heading
  memory) and 4 (band edge as hysteresis), and observational in 1 and 2
  (arrival, half time, empty).
- Orientation is load-bearing in Specimen 1 (face-flipping joins, `@!` on the
  opposed face) and Specimen 2 (one lever word steers both pipes).
