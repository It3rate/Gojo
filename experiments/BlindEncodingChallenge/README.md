# Blind Encoding Challenge: GBM-Text v1 decoding

Status: **exploratory**. This holds one reader's answers to a blind challenge.
The challenge has two documents. Document 1 is a specification for physical
conceptual machines. Document 3 sets out the GBM-Text v1 grammar and eight
unlabeled specimens, A to H. The documents themselves are not in this folder.

> Blind-evaluation note: this folder contains decoded answers. Keep it off
> `master` while other readers are being evaluated blind against this
> repository.

## Files

| File | What it does |
| --- | --- |
| `gbm.py` | A minimal GBM-Text v1 interpreter written only from Document 3 Part 1. It covers stores, `Flip`, `Life`/`PLife`, overlay, gap, `Sel`, ports and sockets, T and R laws, `att`, row life and the seven `rec` evidence planes. |
| `specimens.py` | Specimens A–H hand-encoded, with traces and perturbations. Run `python3 -I specimens.py 'D()' 'F(noise_only_t1=True)'`. |
| `edits.py` | Specimen A's structural edits: cutting the loop and splicing in the spare site. |
| `sync.py` | Specimen D's host run with every row reading the state from before the tick, in both schedule orders. |
| `seq_order.py` | Specimen D's host under v1's sequential rules with the schedule run upstream first. |

Assumptions the interpreter makes where Part 1 is silent:

- `Sel(V)` is live wherever the source store is live.
- An `Unread` plain role in an R law sets `r1` and skips the row.
- Rows run sequentially in row order. This is equivalent to the wave rule.

## Decoding keys

- `U(k)` is an amount and `B(n)` is a choice.
- The recurring 2-bit direction word has bit 0 = drive and bit 1 = forward face:
  3 is forward, 1 is reverse, 0 or 2 is stopped.
- A role that a table changes and a `sum` invariant covers is moved; a `const`
  role is only read.
- `open` means what is still possible. Two planes over one bit give active,
  ruled out, latent and contradiction.
- An overlay is a supposition, either an expectation or a goal, and its gap is
  the error against it.
- `rec` records what happened, as planes other laws can read. `~` is room to grow.

## Specimens

| | Machine | Doc 1 primitives and requirements |
| --- | --- | --- |
| A | A returning chain of three sites with a spare fourth. A token moves through an arrival plane, and the direction word picks the forward ring or its reverse. | P1, P3, P4, P6; R3 (realization #1), R9 Gear 3 |
| B | A self-loop that returns to one seam: phase wraps at k and carries a winding. There are k+1 equal quarters, and the windings saturate at 3. | P4, P6, P8 (a two-rung ladder); R3 (realization #2), R12 |
| C | Two independent bounded axes. An attention-gated equality holds their extents equal, and an open interior is bounded by the extent. | P0, P4, P5, P7; R3 (realization #3) |
| D | Supply, queue, left chamber, a neck that holds one unit, and a closed right chamber: the filling flask, one-way here, so a trap. A detector module plugged in through ports compares coarse scales and gives a three-state choke witness. | P0, P1, P4, P6, P8; R4, R5, R6, R7, R12 |
| E | A hole in a bucket read under two goals: a containment gap (a leak) and a metering gap (a water clock). | P6, P0; R4 closed/open, R11 |
| F | Two siblings behind one shared interface. Sibling 0's contradiction builds a streak; at the threshold, attention latches to sibling 1 and the deduced value reopens. | P0, P1, P6; R8, R9 Gears 1–2, R12 |
| G | A blocked transfer builds a streak that activates two dormant planes, a new orthogonal axis, which then drains the source. | P5, P6; R9 Gear 3, R12 |
| H | A frozen expectation at a selected site. A background transfer from an unselected site opens a gap, and the gap pulls that site into focus. | P0, P6; R10, R12 |

Across specimens:

- A, B and C are the three degenerate realizations of closure. As encoded, A is
  a triangle; it matches B after the splice, or B matches A with k = 2.
- B and E are degenerate timers: B keeps time by repeating, E by emptying.
- D and E are the topological near-twins, the same chamber, neck and chamber
  under opposite closure. D halts full (saturation) and E halts empty (exhaustion).
- D's detector module M1 is the one that can be detached and plugged into
  another domain.

## Edge cases found (each reproduced by the scripts)

1. **Supports only narrow.** D's detector latches: once the queue empties with
   an open right side, the witness becomes a contradiction instead of "ruled
   out". One noisy tick defeats F's noise filter, because the emptied support
   stays unadmitted.
2. **Physics depends on schedule order.** Run upstream first, a unit in D
   crosses from left to right in one tick and the neck never reads full. When
   every row reads the state from before the tick, D is the same in both
   orders and the neck becomes a real bottleneck. No specimen ever produces
   `r6` (Contested).
3. **Sealing D's neck reads as "ruled out".** The witness reads occupancy, not
   flow. Ports exist only on stores, so no module outside a wiring can read
   its `rec` planes.
4. **A count's gap is a suffix pattern** (`001`, `011`) that does not decode as
   a count.
5. **Scale classes in D are stored, not derived** from the chamber's count or
   capacity.
6. **Reversal is duplicated by hand** (A's L1/W1 and D's W4/W5). There are three
   ways to gate. Move laws are listed in full where they could be derived from
   their invariant.

## Proposed changes (not implemented)

- Every row reads the state from before the tick, and two writers of one bit
  are recorded as Contested.
- Supports are re-derived each tick from their reasons. Learning that should
  persist goes in its own explicit plane.
- Add a Reverse view for rows and a plane-order reversal view for counts.
- Allow ports on `rec` stores, and make sockets only as wide as what they read.
- Use `att` as the only gate, and derive move tables from their shapes and
  `sum` invariant.

## Open axiom questions

- When does a ruled-out possibility come back?
- Does schedule order carry meaning?
- Must a coarse class be read from, or constrain, the fine quantity it describes?

## Not done

- A complete competing encoding format with all eight specimens re-encoded.
- Tests. These are throwaway Python checks, not part of `Gojo.slnx`.
