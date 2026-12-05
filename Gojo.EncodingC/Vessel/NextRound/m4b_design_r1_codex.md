# M4B Round 1 — Core V5 joint design

**Recommendation:** add three separate relations to one replay: placement, read
availability, and atomic local conversion. Do not model placement as material
ownership, an unread value as a word, or a conversion as several pipes.

V4's useful boundary is already visible in the code. `VesselRuntimeV4.cs:575–1165`
separates opening, offers against old stock, acceptance against old room, then
commit, Judge and Gather. `VesselRuntime.cs:807–858` snapshots publications
before copying any sockets. Keep both boundaries. Add V5-specific stages and
evidence rather than forking the recorder or giving Readings a second executor.

## Three minimal primitives

Syntax below is proposed, not existing V4 grammar. Integers are addresses or
counts. All stable references are transported by assembly, rename, and snapshot.

### W1 — a carrier owns an interior, but only its placement moves

- New records after machine declarations: `U <place> <capacity> [<hostCarrier>]`
  declares a finite place, optionally mounted on a carrier. `H <carrier> <place>`
  seeds one placement; H declaration order seeds each occupancy queue.
  `D <controllerMachine> <fromPlace>-<toPlace> [<gates>...]` is a width-one
  carrier passage. Its controller gives ordinary word gates a scope. `?at(<carrier>,<place>)` tests transitive location and is
  usable on passages, material pipes, recipes and socket visibility. The mount
  of a place is immutable, as is the ownership of material cells. For a mounted
  material interior, use `U` with an owned-cell reference
  `[<hostCarrier> <machine>.<cell> ...]`. A cell can have at most one such
  mount; contents already in that cell stay there.
- Capacity counts **direct carriers**, not descendants. Store one parent place
  per carrier. A mounted place leads to its host, whose parent may lead onward.
  A cup as a parcel reads location through its unchanged owner cell's mount.
  Boards, boxes and trays use the same mobility law; support and geometry are
  not inferred from a mount. Carrier handles are not parcel IDs and never enter
  a Bag, exterior, a kind map, or a recipe. Mounting a machine does not expose
  any new material taking rights. Material access still needs an explicit
  binding that passes the existing one-taker check.
- Use the passage pattern for movement: each source place offers at most one
  resident, picked by an occupancy queue rather than ID. Scan eligible outgoing
  routes cyclically in declaration order. Each target grants room from the
  **start** of tick. Append in award order. Initially accept conflicting parent
  proposals in the declared global `D` order, stable under relabeling, checking
  against the provisional parent forest. A proposal that creates a cycle or
  exceeds nesting depth is refused before reserving room. Later conflicting
  proposals do not revoke earlier awards. No same-tick forwarding or reuse of
  vacated room. Bounded depth and cached subtree height make moving independent
  of the number of carried parcels.
- Text validation refuses duplicate placement, missing place/host/cell, overfull
  places and initial cycles. Live edits may disable/recruit a declared passage
  (`dcut <route>`, `drecruit <route>`), not teleport, mint, unmount or reset its
  rotor. Record accepted `CarrierCrossing` with old/new parent and route, and
  typed blocked events for room, gate and ancestry. Snapshots carry direct
  placement, allowing a read to derive location without emitting descendant
  transfers. W1 passes by moving an empty or full tray once and finding its
  nested cups at the destination with unchanged owners, IDs and queue order.

### W2 — one socket can be occluded without changing its producer

- Extend `K <peer>.<lane>` with optional `?vis <gate> [<gate>...]` or an
  `at(...)` test. Gate operands reference local landmarks, goals or previously
  gathered sockets, or the placement relation. No target substitution.
  Existing socket plug retains its visibility declaration. `view <socket>
  <gate> [...]` and `unview <socket>` are validated structural edits,
  not actions the default planner may use to make an observation test pass.
- At Gather freeze all producer words and all visibility operands before
  publishing anything. Evaluate local landmarks/goals and placement from
  the newly committed state; any socket operand reads the old socket frame.
  Open copies and reorients exactly as V4. Closed stores AllMask as the
  legacy word payload **and** Occluded status. Invalid/open endpoint,
  indeterminate gate, genuine observed AllMask and actual zero contradiction
  remain distinct. A V5 gate depending on an unavailable socket gets an
  unavailable operand, not an AllMask wildcard that a possible test can pass.
  Use/step likewise cannot interpret it as a direction.
- `SampleSocket` after plug uses the same sampler and availability rules;
  avoid a same-tick read loop on edits or Init. Reject malformed gate references
  and invalid bound signal exports as structured refusals. Record per-frame
  availability plus visibility transitions with observer, target and blocking
  guard. W2 passes when Alice becomes unread and Bob continues passing the
  same tick-local producer update. A shared unread producer is a separate
  control. This is an observation model, not a belief update.

### W3 — one machine-local firing with a signed resource ledger

- `R <cell>#<kind>:<n>[,...] -> <cell>#<kind>:<n>[,...] [<gates>...]`.
  K=1 can omit the kind. Each declaration attempts at most one firing per
  tick. Operands must be finite **owned** cells, initially Bags only; no proxy
  recipes, exterior operands or mutable recipe coefficients. Wide integer
  arithmetic checks positive coefficients, kinds, aggregate sums and final
  capacity. A recipe may consume and produce in the same cell.
- From the recipe-phase start stock, reserve the entire input vector or
  nothing. Reserve the entire output against shared room after subtracting
  this firing's own inputs, but do not count output of another recipe as
  available input or its net drain as fresh shared room. Concretely track
  remaining initial stock and a room budget; charge each cell
  `max(0, outputTotal - inputTotal)` for this firing. Thus 1→2 in the same
  cell needs exactly one additional slot. Recipes on the same machine are
  visited in cyclic declaration order, advancing the cursor after the first
  grant to avoid permanent preference. Machine traversal order cannot choose
  a winner because recipe resources are locally owned. Commit accepted net
  deltas once; no unit-by-unit partial firing.
- This deliberately changes per-kind and unit totals only through declared
  integer coefficients. Check physical deltas against the transaction ledger
  in addition to the V4 pipe balance. Record per-firing input/output owner,
  kind and amount, and distinct MissingInput, OutputRoom, GateClosed and
  ResourceContested events. No fake accepted crossings or exterior units.
  W3 passes with both flour and water present, rejects unchanged when either
  is missing or output is full, and supports expansion in a sealed cell.
- First release refuses recipes touching ordered cells. For a later explicit
  unary re-kind rule, preserve the exact accepted head ID in one output;
  for splitting, declare retirement and lineage separately rather than
  duplicating the original ID or granting a planner-chosen ID. No recipes may
  consume or produce carriers in this milestone. Live `rcut`/`rrecruit`
  toggle declared mechanisms; no `radd` or coefficient rewrite in a plan.

## One tick, including all three

1. Apply scheduled edits through the existing transactional gate. Freeze
   stock, parent forest, prior judgments and socket samples. Recruit, compile,
   and gate ordinary pipes and carrier passages from that frame.
2. Settle V4 material offers exactly as before. Commit carrier placements from
   their independent occupancy arbitration in the same commit phase. A pipe
   uses the place relation from the start; it cannot take through a dock that
   only arrived during the tick.
3. Arbitrate recipes against post-pipe **material** stock and room. Gate recipes
   from the frozen frame, including location, not newly committed placement.
   Thus ingredients delivered this tick can be used by an already enabled
   mixer; a jar arriving in the freezer cannot newly enable freezing until
   next tick. Nothing produced by a recipe can depart by pipe this tick.
4. Judge on committed stock and placement, then Gather from one immutable
   publication frame. Alice's guard may see the newly placed screen. Bob sees
   the completed dough/arrival mark without Alice's access changing either
   physical result. Reactions to these newly gathered signals occur next tick.

Keep V4 parsing/writer/revision bytes, API constructors and execution path
unchanged for V4 scenes. Default new fields to absent, preserve positional
record constructors, and include all new relations and their edit schedules
in V5 revision, clone/checkpoint and relabel tests. Add V5 evidence as optional
trace/snapshot members (`VesselPressure.cs:55–74,551–587`), preferably reading
the actual arbitration frame rather than replaying detached edit metadata.
Budget V5 work and refuse an incomplete tick before publishing partial V5
proof. Preserve V4 legacy cap behavior. Extend structured edit policy in
`VesselCertify.IsFiatAction`: manipulation of declared routes/actuators is
eligible subject to regime and actors; seeding placement, rewriting visibility
to force a claimed reading, changing recipe constants and fabricating stock
are setup-only. Prefer planner actions moving the screen to direct socket
edits. Add flags CarrierPlacement/GatedRead/LocalRecipe and witnessed
CarrierMoved/ViewOccluded/RecipeCommitted (plus structured blocked reasons).
Coarse signatures never substitute for scoped observations.

## Experiments and two-state path generation

1. **Nested carry with contention:** a tray with cups inside a box moves, a
   second box contests one free vehicle slot, and a move into a descendant
   is refused. No cup crossing, no duplicate taker, same result after rename.
2. **Two viewers through a moving screen:** mask Alice's socket for two ticks,
   then recover it. Bob sees both transitions. Deliberately keep a second
   path for Alice and check the claim “no access” does not certify.
3. **Competing recipes:** two declarations share the last flour. Exactly one
   fires, neither partially consumes. Repeat with a full product bin and
   with a material outlet that makes room earlier that tick.
4. **Freezer transport:** move a nearly full jar to a cold place. At arrival
   no recipe fires. One tick later expansion is blocked unless room was made.
   Bob can witness that distinction while Alice is occluded.
5. **Start→end abduction:** from water in the garage and an empty freezer
   berth, reach a frozen jar at the freezer with Alice unread and Bob reading.
   Compare a cheaper direct route that fails because the jar is too full
   and a legal plan that first drains it. Include two distinct paths with
   the same visible end and different intermediate witnesses.

Existing `VesselCertify.Path` already replays a proposed schedule from an
authored root, and `VesselPlanner.Plan` already budgets forks, ticks and
recordings, searches by edit cost and can say MinimalityUnproved. Most work is
above Core: add placement/availability/firing clauses and binder anchors for
the structured V5 refusals. Compile a target end into scoped constraints,
leave unspecified fields unspecified, and preserve any requested histories
or identities. World firings are evidence, not fabricated planner edits.
Return a certified possible path or a bounded unresolved result, not the
unique historical explanation. For an arbitrary *live* start, a later
checkpoint API must include rotors, active spares, socket history, queues,
placement and recipe cursor. V4 topology Clone is not that API. M4B starts
from authored roots rather than promising exact replay from two snapshots.

## Decisions for approval

1. **Does arrival freeze the jar immediately?** Recommend next-tick location
   enabling and same-tick post-pipe stock for already enabled recipes. This
   removes retroactive docking/access while allowing a mixer to use fresh input.
2. **What happens to the original ID when a biscuit breaks?** Recommend
   Bag-only recipes now. Extend with explicit one-to-one retention or
   retirement/lineage only after the exact-identity contract is agreed.
3. **Can a planner close someone's view directly?** Recommend no by default.
   Let it move an authorized screen and prove the resulting unread sample.
   Keep direct gate editing for authoring/debugging only.
