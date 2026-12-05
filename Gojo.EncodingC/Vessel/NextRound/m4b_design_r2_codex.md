# M4B Round 2 — Convergence recommendation

**Use ordinary parcel transport for protected carriers, gated sockets for views,
and a local atomic recipe stage after pipes.** Keep V4 behavior and writer bytes
unchanged for scenes without V5 features. Add one small authored-root planning
fixture after the three native wall suites, not a second planner.

## 1. Ride-along holds — adopt the parcel-backed design

Claude and Agy reuse the right thing: the accepted movement of one tracked
parcel. My separate placement lanes duplicate room arbitration, movement policy
and planner vocabulary before we have a case that requires them. Adopt a sparse
hold-cell → carrier relation, such as Claude's `C 8 F [1,2] ^9`. The carrier
has one actual ordered owner cell; the hold's owner, stock and order never move.
Multiple carriers can occupy one room cell up to capacity. Ordered access is an
explicit limitation, not a hidden promise that any object in the room can be
picked. Non-taking location reads confer no material rights.

- **Hold-at-rest wins for V5.0.** Freeze all *offered* carrier IDs before any
  filtering. For an incoming carrier whose destination chain contains one of
  those IDs, truncate its source offer at that unit, before Accept. Also
  truncate for erasure or depth refusal. Keep offer-time rotor advancement
  defined from the original nonempty proposal, including a held head, so
  another door can get a turn. Identify the held reason separately from room
  rejection and genuine source shortage.
- Why it works: every admitted carrier is placed below a wholly stationary
  ancestry. Any new cycle would require a moving carrier on one of those
  ancestries. Agy's old-forest self-chain test alone misses the simultaneous
  two-box swap, A into B's hold and B into A's hold. Test both, and also a
  carrier whose offer is blocked by room: it still counts as moving for the
  conservative guard. Do not shrink the set and accidentally create an
  order-dependent second arbitration pass.
- Depth must include the **deepest descendant of the moving carrier**, not
  just the depth of its new destination. Use the old subtree height
  conservatively. Assert that every hold, **including an empty one**, has a
  live carrier. Block erasing destinations for mounted carriers. No detach
  or spill behavior this round. Rebase mount IDs with seed-part provenance in
  Stitch and ensure Reopen cannot orphan a mount. A clone of a partial assembly
  with an unresolved mount must refuse or represent an explicit formal link.

**Take Agy's explicit membership read, not a new interpretation of PathSide.**
`L in <cell> <regionCell>` is direct and independent of pipe ordering. Give it
known-inside, known-outside and unobserved results; preserve open/unresolved
status in evidence. Claude's path witness is useful later for approach along
a route, but off-route is not the same as unknown membership. Initially ship a
snapshot membership query and a bounded reader of region occupants. Defer
`u<cell>#<k>` until mixed-kind frames, duplicate alias elimination and
membership completeness are specified. This loses no freezer gate or wall test.

## 2. Views — sockets only, blank now

Use an observer-local gate on an existing fixed-target K. Start with L/G gate
operands sampled from the frozen settled publication frame. Agy's prevK rule
could be deterministic, but adds a dependency delay and startup law that neither
wall needs. Read-only proxies already let Alice sense the screen stock; they
need not themselves become occludable. Gating their reads would impose a new
visibility/mark evaluation order and create bypasses through another gauge.

Closed view means AllMask **plus** Occluded availability. An uncertain guard
means unavailable with an indeterminate reason, not proven physical occlusion.
An open formal socket, a producer's broad support, and an observed zero are
different. A possible gate must not treat a blank socket as a wildcard. Init
and explicit plug sampling must use the same availability semantics as Gather.

Defer Claude's hold-last suffix. A stale word can enact the useful Sally–Anne
contrast only if some actor consumes it *as remembered evidence*. A socket
that silently presents it as usable current input erases that distinction for
ordinary downstream gates, even if the trace records Occluded. First test
Alice unread, Bob current; then model an explicit remembered value with its
last-seen tick outside this primitive. That is a credible path to false belief,
not a claim that blanking already constitutes belief.

## 3. Recipes — owned finite Bags, pipes first, explicit outcomes

Choose **Bag-only**. Claude's anonymous ordered products and Agy's one-to-one
retention are both plausible future laws, but neither follows from
stoichiometry. Same quantity does not decide “same individual,” and consuming
ordered tails needs a prefix law and lineage contract. An ordered recipe or
carrier operand is refused, not silently lowered or retired.

- One firing attempt per declaration per tick initially. Aggregate duplicate
  terms and reserve all inputs and net expansion room against the post-pipe
  frame. Count room freed by a recipe's **own** inputs. No same-phase
  inter-recipe feeding or borrowing another recipe's released room yet.
  Use a per-machine cursor over declaration order, with explicit work bounds
  and checked wide sums. Local ownership makes machine iteration irrelevant
  and avoids Agy's cross-machine taker and globally ordered rotor problem.
- Freeze recipe eligibility with pipe gates. Then settle pipes and
  carrier placements, arbitrate recipes, check both ledgers, Judge, and
  Gather. A pipe can take the last flour before the mixer fires. Previously
  enabled mixing can use pipe-delivered stock, but a jar's new location
  enables freezing only on the following tick. No pipe carries this tick's
  newly produced ice. An observation can see the actual recipe result before
  the next decision tick, without blinding the producer.
- Adopt `x<r>` for actual firings and `z<r>` for a fully payable recipe held
  **by room**. Keep other failure causes in typed detail, not hidden in z.
  Otherwise a dry jar can crack because its recipe was missing water.
  Ledger records exact consumed/produced owner and kind terms. A full jar's
  room refusal may enable a separate crack response next tick. A one-step
  fracture that manufactures identifiable shards is intentionally deferred.

## 4. Shared hooks — yes, taken from the actual commit path

**PreTick** should be the frame actually used for gating and settlement, after
scheduled edits and immediate edit sync, with effective recruitment and pipe
direction recorded where decided. Include state/topology/availability plus
structured direction evidence, not merely stock arrays. Use optional selective
capture so normal V4 reads do not pay for a full duplicate snapshot. M4A's
detached metadata replay cannot be trusted for post-edit fills or replugs.

**VesselEditEffect** should come from the validated, parsed edit plan that
TryApply will execute. Obtain it without committing anything; use the same
operation for the certifier and binder. Flag effects by what they can do,
not just their verb. Adding an exterior source, changing recipe coefficients,
mounting a stock-bearing hold, and rewriting a goal/readout to satisfy its own
test are different from actuating authored hardware. Capability flags inform
regime checks; they are not themselves an authorization to edit. Keep the
closed-gate, same-tick fill/replug, and witness-scope regressions.

## 5. M4B exit gate and user decisions

Keep W1–W3 as V4 regressions. Add W1n–W3n and one combined **two-state** test:
from an authored root choose authorized routes to bring a jar to the freezer
and lower Alice's screen so both ice and a readable view are witnessed.
Use a small end-state-to-goal lowering, local planner anchors and an event-path
projection from the original winning certificate. No replay from a projection
and no new Core search. Distinguish edits from world events, preserve simultaneous
events as such, and label minimality only within the searched regime and
objective. An equally good alternative is another possible history.
Defer arbitrary live continuation, checkpoint restoration, and a generalized
abduction API.

**Only two decisions I would put to the user:**

1. **May a cup-bearing tray be inserted into a box that is trying to move in
   the same tick?** Recommend wait and witness the hold. If simultaneous
   loading is essential, that needs transactional ancestry arbitration before
   freezing the movement law.
2. **Must the first recipe release follow the very same clay cup through
   baking, or is bulk dough/ice enough?** Recommend bulk first. Exact
   one-to-one retention is the next narrow law; shard/fusion lineage and
   fresh identities should not be implied by that choice.
