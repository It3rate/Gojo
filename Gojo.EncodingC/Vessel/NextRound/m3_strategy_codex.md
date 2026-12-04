# M3 strategy — Prove shared-capacity selective transfer first

## 1. Lead with W-typed, and stop at its boundary

Start with W-typed. The strongest evidence is not the high blind category score.
It is that a reject diverter already fell through a T2 gate, and that the later
separator/filter examples need the same missing distinction in ordinary uses.
One scalar count cannot tell whether the right portion reached the right exit.
Collecting more probes against that scalar will not recover the missing fact.

W-identity is a separate question. Two tickets of the same kind can differ in
arrival order. A replacement book can match every kind count and still be the
wrong book. Don't fake either by assigning a unique kind to each unit. That
turns a fixed-size projection into per-unit tracking without giving us a law
for order, mixing or identity-preserving transfer. A later identity spike
should separate FIFO/LIFO before claiming exact-same-unit return.

W-mobile asks what stays attached to a body when its external connections change.
That needs an atomic seam handoff, retained interior state and clear rules about
which connections remain in force at the move tick. A selective feed does not
supply these rules. A proxy retarget alone does not move a loaded body.

Call the lead experiment M3a if useful, but don't make M3b a deliverable yet.
After the typed gate, choose the next wall by the next actual failed contract.
A common pattern is explicit correspondence at boundaries. That's a design
discipline, not one new primitive that magically solves all three.
[Roadmap](roadmap_post_bench.md) · [M2 findings](m2_findings.md)

## 2. Incubate, but don't grow a second Vessel

Put a narrow typed allocation spike under EncodingC first. Leave the 18 frozen
Core sources and VESSEL-3 grammar alone. Construct typed fixtures directly in C#.
This keeps a bad allocation rule cheap to throw away and avoids prematurely
deciding a wire format, old-data migration or what typing means for every seam.
The cost is temporary duplication at the allocation boundary. Keep it visible:
no second parser, world scheduler, stitcher, edit vocabulary or planner.

Use VESSEL-3's single-kind, unit-cost behavior as the reference law on the
overlap, not just as a different set of examples. Compare accepted per-pipe
flow, blockage, source shortfall, settled counts and next-tick winners.
Do not route existing VESSEL-3 users through the spike. If the experiment earns
promotion, first isolate the common settlement boundary and prove trace parity.
An additive versioned entry point would be preferable to changing the meaning
of an existing C, P or O. Passing legacy tests alone does not prove typed correctness.

## 3. Smallest discrete experiment

- A cell has one capacity and a small bounded set of admitted stock lanes.
  Each lane has an integer count. The sum of all lane counts, not each count,
  is bounded by the cell capacity. Start with two kinds and one shared pool.
- A kind is a locally bound coordinate in the stock-lane correspondence,
  neither an English name nor a universal integer category. Two local lane
  zeros are unrelated until bound. A seam is an explicit compatible mapping
  between selected lanes, with the receiving cell's intake constraint visible.
  Rename lane coordinates together with the bindings and require equal results.
- A pipe in the first experiment moves one declared lane, at unit cost,
  with an integer width. Use separate pipes for competing lanes. Keep out
  mixed-lane pipes, conversion, wildcard admission and emergent separation
  until the single-lane rule is proven. A filter gets no privileged verb.
  It is an admitted route for one lane and a retained or diverted other lane.
- Sample stock, gates and room at tick start. Allocate offers against each
  source's available lane count, without double offering the same unit.
  Keep an ordered source cursor over incident eligible pipes, skip unsupplied
  lanes, and use **one** receiving cursor and room budget across all admitted
  incoming offers. Allocate deterministic integer quanta, then settle both
  ends atomically. As in Vessel today, room freed this tick isn't room until
  next tick. Make cursor advance on offers versus acceptances an explicit
  tested choice; match current Vessel on the single-kind overlap.
- Restrict the spike to owned ends and explicitly bound seams, one foreign
  taker per exported owner cell as today. Don't quietly turn each lane into
  an independently claimable owner. Seed externally only at a declared
  boundary (or test input), and account for exterior sinks separately.
  Check per-kind conservation plus total occupancy after every tick.
- Expose aggregate fill and a selected lane count as different reads.
  Landmarks can read either through the existing four-state support idea.
  A full store with none of the requested kind is not full supply. Preserve
  no matching lane, closed gate, source shortfall, insufficient shared room,
  and room lost to an admitted rival as distinct witnesses. Record the
  selected lane, endpoints, pre-tick room and offered/accepted amounts.
- A diff aligns only selected lane coordinates and basis. Equal aggregate
  counts can hide a changed mix; an omitted lane is Unobserved, not zero.
  A known admitted lane with observed zero is a real sample. For profile
  reuse keep lane topology, allocation order, shared capacity, stock and
  seam correspondence in the exact replay context. A coarse body key may
  shortlist, never prove that different selectors or kinds are interchangeable.

## 4. Payoff and gates

First show one room left and two incoming offers of different lanes. Exactly
one wins, neither source loses unaccepted stock, and repeating under a
declared release schedule witnesses the cursor behavior. Also test two
outgoing offers against one same-kind source, opposite signed read bases,
no same-tick reuse of room, and equal totals with opposite compositions.
Relabel both storage and lane coordinates. Preserve refusal vs unobserved
through a capped replay and test a flipped selector as a deliberate near miss.

A10 can now exercise mixed cargo in a shared capacity and selective handling.
B05 should have an admitted good route and a reject route for an *already
distinguished* reject lane. Do not claim that this classifies damage from
geometry. A coffee filter/sieve gets an honest first model as selective
passage and residue under a shared load. A gravy separator gets the same
test only if the phase distinction and accessible outlet lanes are given.
Density, stratification, clogging and geometry don't follow from kind alone.
No exact book return, FIFO/LIFO, or filled-container motion is unlocked.

After substrate parity, give Plan one thin adapter: a typed transfer goal
and binding over an exposed lane map, with the same fork and recording budgets.
A room failure can propose draining an allowed lane that actually frees shared
room. A lane mismatch asks for a different admitted route, not more room.
Do not enumerate all mixed states or all lane permutations. Bind from the
requested endpoints and contrast one alternative at a time. Keep the
existing planner/certifier path untouched for legacy roots.

Give Nouns one typed facet contrast: same total, different mix or requested
lane, measured at the same exposure and horizon. A failure on one admitted
lane isn't failure on all lanes. Reuse M2's sparse evidence and exact-context
rules, preserve protected other-lane stock, and leave untested combinations
open. Bound lane count, admissible mappings, probes and total replay work.
Require an end-to-end case where a planner chooses a route that really
delivers the requested kind, not merely one where the new ground truth runs.

## 5. Explicit veto

Do not implement mixed stock as one independent Vessel cell per kind joined
only by a label or by an after-the-fact total check. Both routes can each see
a free slot and overbook the same room before the checks meet. That misses
the actual substrate question: where do distinct lanes contend for **one**
local physical boundary? Prove the shared allocation law first. If it fails,
keep the wall visible rather than widening grammar or compensating in search.

Implementation exit should preserve the reported 899 baseline tests and the
36-item / 72-probe sealed replay, with archive presence explicit. Those are
regression gates, not proof that selective shared-capacity transfer works.
