# M3 consultation — The seam declares what must survive the crossing

I still vote for an isolated W-typed spike. The slurry point changes what I
would build: **bulk is the default read, and partition is an explicit claim.**
The buyer/seller example gives us the right test for correspondence, but it
does not by itself justify typing, and flipping a view does not reverse a trade.

## 1. Buyer ↔ seller: what is actually dual?

Draw the transaction once. One crossing is buyer funds → seller receipt. The
other is seller goods → buyer receipt. The buyer reads a debit and a receipt.
The seller reads the complementary receipt and debit of those **same events**.
Turn the viewpoint around and keep both event identities and their order.
Don't reverse the pipes, exchange the contents, or replay the event backwards.

Two separate untyped material seams already suffice for that test. The fact
that the streams are different is carried by their distinct endpoints. No
shared store is in question, so a kind vector buys nothing. A completed pair
also isn't automatically an atomic trade: a full goods inbox can block one leg
while the payment leg settles. If all-or-nothing is required, that is a separate
contract and mechanism, not a consequence of duality or matching ports.

`Orient` reexpresses a word or direction in the opposite basis. It doesn't
swap ownership or turn an input into an output on its own. The generalizable
law is smaller: **expose complementary halves, bind the correspondence once,
then read the same accepted crossing from either end.** Both endpoints should
agree on the amount and scope, with any refusal left attached to the crossing.
Test that lifting a view through a nested assembly preserves the result and
that reading the correspondence in reverse restores the original view.

World-wide anonymous kinds are fine **inside a declared common basis**.
But matching numbers alone doesn't establish that basis. Suppose a buyer's
local 0 means the payment lane and a seller's local 0 means the goods lane.
Directly stitching by index crosses the roles. A global renumbering won't cure
independently authored conventions. You can normalize all parts into one basis
before running, but that normalization is exactly the mapping I'd record at
the seam. Use machine-local coordinates and small, explicit one-to-one maps
at **typed** seams. The implementation may assign shared internal indices
after validation. No map is needed on a plain scalar stream.

Farmer → grocer → customer works by composing the *declared* correspondences
along the actual goods route. A warehouse may use a different index, and a
retailer may have distinct legs for its two trades. Don't infer a single
through-transaction or a common currency from adjacency. If two routes
disagree about a seam's correspondence, leave a mismatch rather than choosing
one by traversal order.

The same half-pattern helps noun–verb binding. A slice leaves a receiving or
supplying role open, a body exposes a contribution, and the sewn episode
certifies whether the pairing achieves the effect. An avoidance isn't the
logical opposite of an affordance. A body can admit the required load and
lose its contents in the same run. Keep both witnesses. Dual stitching gives
us correspondence, not automatic compatibility, safety or intention.

## 2. Slurry: don't pay for distinctions nobody reads

Three operations that look like “join” need different evidence.

- **Join without observing the partition.** Sand and water enter one shared
  space, and the total moves through one spout. If a later filter must still
  tell them apart, the partition survives even when the caller just reads
  the total. Keep only the bounded per-lane counts, not particle identities,
  order, or a fresh split calculation on every tick.
- **Join as genuinely undifferentiated bulk.** When the contract only promises
  total, a scalar cell is enough. If a boundary explicitly forgets a known
  split, account for what was transferred at the boundary and stop promising
  per-kind conservation on the far side. A later look at the scalar cannot
  reconstruct the old ratio. An independent measurement can supply new
  evidence, but Vessel should not invent it.
- **Partition or separate.** An exposed filter route admits a selected lane
  while the other is retained or sent elsewhere. That's enough for coffee
  grounds occupying common room and reducing acceptance of more liquid.
  It doesn't model microscopic clogging, extraction or chemical change.

By “reversibly mixed” I'd mean recoverable *amounts in the chosen basis*, not
that the original distribution or origin of each grain can be reconstructed.
Projection is reversible only if the finer source or sufficient residue is
still there. Untyped stock never needs phantom kind counts “just in case.”

I would not put Claude's rank on every kind. A draw side and an ordering can
be useful, but they belong to a separator's local geometry or operating
assumption. An inverted draw, an emulsion and a different boundary can change
which portion a gravy outlet contacts. Model an explicit separation stage:
a mixed intake feeds two retained regions or lanes by a declared admission
rule, and a spout contacts one of those regions. The amount delivered is
bounded by what that region actually received. A boundary calibrated to draw
half is a local testable condition, not a default kind law or an inferred
density. M3a demonstrates an ideal selective separator, not the settling that
makes real oil rise or guarantees a half-volume layer.

## 3. Multiple ports vs. a single shared boundary

The test is counterfactual: **does stock on one route take intake room away
from the other through the same boundary?** The two separate taps don't need
typed storage just because their flows have different uses. Two collector
cells with distinct capacities can remain separate and untyped. Two lane
endpoints backed by *one* truck hold are different: filling the hold with
one kind must block the other, even if the routes are separately exposed.
Counting ports or matching machine IDs doesn't answer that question.

A reject diverter needs both facts: good and rejected items share conveyor
room before branching, and only the admitted lane enters each output.
Do not pre-split into independent conveyors and declare the wall solved.
Likewise, a filter's retained grounds must compete for the chamber's room.
An unselective spout alone is not a typed case if nothing downstream asks
which portions crossed. It becomes one when that question must stay answerable.

## 4. Smallest M3a I would authorize

1. Keep scalar cells and pipes unchanged. Add one bounded two-lane store with
   **one** capacity in a C# spike, typed singleton routes, local seam maps,
   distinct lane/total reads and accepted transfer evidence. A typed exterior
   supply declares one lane. No new text grammar, rank, density or rotor per kind.
2. Reserve the source lane before allocating receiver room. Retain one
   destination cursor across all eligible offers and compute room from total
   start occupancy. Verify no duplicated offers and no same-tick use of freed
   room. Claude's “split accepted amount afterwards” is too late for selective
   source contention: two routes could both rely on the last unit of one lane.
   Agy's explicit kind selection at offer time is the better phase boundary.
3. If a fixture needs an unselective move that preserves composition, first
   test an explicit whole-dose transfer with sufficient width and destination
   room. Move the vector together or report that the whole dose couldn't fit.
   Do not make an ordinary width-limited pipe atomic by default. A partial
   mixed draw needs a declared sampling/allocation law. Agy's rotor could be
   one such policy, but it is not physical mixing, and its order and cursor
   must be transported under kind renumbering. Defer it until a case needs it.
4. Prove the overlap with VESSEL-3 at one kind, then prove shared-room
   contention and the selective conveyor/filter contrasts at equal total
   stock. Use the trade as a separate seam/view control, with both views'
   event witnesses and a one-sided refusal. Include two independently
   renumbered endpoints and a deliberately swapped map. A failed map should
   be explainable without reading names. Only then put one typed transfer
   goal and one protected-other-lane facet through M1/M2 on bounded forks.

I would stop there. No global kind ontology, no per-parcel tracer sold as
identity, and no mobile boundary promotion. Preserve the reported 899 tests
and sealed replay. The new proof is whether one shared boundary can preserve
or intentionally forget exactly the distinctions its connected routes need.
