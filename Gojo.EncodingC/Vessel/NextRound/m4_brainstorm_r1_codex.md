# M4 brainstorm — Find the walls before picking the primitives

Start with six tests on frozen V4, not a V5 feature list. Dough and a moving box demand different accounting rules. Make each scripted look-alike fail for the right reason.

## 1. The structural skeletons

- **Membership and binding.** Something belongs to an indicated set, and a reference picks or follows a member. “A wrench” permits a witness, “the wrench” requires resolving which one, and “the same wrench” carries that binding forward. “Both keys” adds a closed two-member domain. A name is not what makes the match true.
- **Boundary and route.** Inside and outside are relative to a boundary. *Into* adds a crossing, *through* adds an exit, and *around* reaches the destination by avoiding a specified crossing. “In an hour” usually locates an event at a future offset, not inside a sixty-minute interval. “In trouble” describes membership in a state; “out of trouble” adds a transition. The common idea is a position relative to a boundary, not one universal meaning of *in*.
- **Dependence and access.** A tray underneath a cup, a lid attached to a box, and a barrier between a reader and a display all constrain interactions. *On* and *in* can both support co-movement, but a cup can slide off a tray without ever crossing an enclosure. *Behind* needs a frame, and *hidden* needs an observer and an obstructed channel.
- **Episodes and landmarks.** *Starts*, *still*, *again*, *until*, and *finishes* select different parts of an episode. “Just in time” compares two event boundaries. “Again” needs two occurrences, not two samples of the same ongoing occurrence.
- **Competing tendencies.** *Let*, *prevent*, and *despite* differ in what happens to an available tendency under an opposing condition. Opening a dam gate permits flow if there is upstream water; opening it on a dry bed does not make flow. *With* a knife can name an enabling instrument that survives the action, not another thing entering the product.
- **Accounting, change and comparison.** *Give* changes custody; *consume* removes from a stated account; *become* changes a property; *split* changes the number of resulting parts. *Enough*, *too much* and *barely* compare amounts against a need or limit. “Half” names a ratio, not a particular quantity. These readings share a ledger but do not share a conservation rule.

## 2. What frozen V4 actually covers

| Family | Clean test today | What would be cheating or missing |
|---|---|---|
| Reference and quantity | Bind an observed parcel once, reuse that identity, and test each member of a supplied finite set. A witnessed singleton can resolve “the.” | A predetermined list is not “every box currently in the room.” Live membership needs enumerated, complete scope. A bag count does not recover distinct identities or resolve an ambiguous “that.” |
| Space, support and path | Track entry, exit and traversal across named cells; check a bypass avoids a designated lane. A fixed graph can stand for neighboring places. | Sending the cup through a pipe when the tray moves invents a cup crossing. Sharing a place does not prove contact, support or visibility. V4 also does not derive a path through the open space left by a moving obstacle. |
| Time and aspect | Use explicit windows and accepted changes. Trace entry to a crossing, remain there while another event happens, then exit. Observe rhythms by repeated events and rates as counts over matched intervals. | A long gap between departure and arrival is not evidence of an ongoing action. Ticks do not supply continuous time, a reference moment for tense, or proof that a rhythm continues forever. |
| Force and cause | Compare a dam with and without its obstruction while holding supply and demand fixed. A resisted offer is evidence of an attempted passage, and an alternate successful route can witness “despite.” A separate read-only gate can model a reusable instrument without consuming it. | A correlation or a scheduled result is not a cause. “Try” as intention, “must” as obligation, and “cannot” under unsearched alternatives remain unproved. A real cut with wear or a product change asks more than tool presence. |
| Transformation | Sinks, sources, aggregation, splitting *a stream*, and latch-driven opening or closing are legitimate. An unchanged parcel can participate in a separate, linked state model. | A mapped kind label is not a new substance. Independent drains and feeds cannot guarantee an atomic recipe, and two copies are not two pieces with one origin. Wear tied to an exact moving item needs a persistent state link, not an unrelated counter. |
| Degree | Read stock against thresholds; compare “one short,” equal totals, or half a stated capacity using integer relationships over observed values. | “Almost ready” needs a declared distance or completion criterion. Comparing apparent speeds from differently sampled runs requires a shared time basis. No continuous metric follows from ordered words. |
| Perspective, access and exchange | Use source, destination and pipe actor for different roles. Compare arrival from two reference places. Read-only sockets already broadcast a word without depleting the source. | A broadcast word does not copy a stored item. One observer losing access must not delete the source or affect the other observer. Two delivered legs witness an exchange, not an all-or-nothing bargain. |

## 3. Ranked candidates, not a shopping list

1. **A stable carrier with changing placement.** One accepted move changes one parent edge and leaves owned contents alone. This covers *in*, *on*, *with*, *come/go* and an important source of live group membership. A common placement relation need not claim all support is containment. Contact and stability laws can remain library assumptions until tested.
2. **Observer-specific read availability.** Keep the target and its word intact; record whether a particular read can reach it. A broad word support and a blocked observation are different facts. First try this as a scoped read above Core. Only promote a gated socket if an executable consumer must respond to the distinction at the next tick.
3. **Atomic local conversion with an explicit ledger.** Test a multi-input/multi-output rule with declared resources, kind/state changes, by-products, and identity continuity or retirement. A complete recipe or none commits against available stock and room. One part leaving capacity-full equipment must not imply ingredients were lost. If V4 can already enforce these outcomes with an honest composition, do not add the primitive.

Keep quantification over complete membership, nested conditions and episodes in the observation algebra. Test latch fracture, non-consuming instruments, broadcast, throughput and rhythm on V4. Atomic exchange can test joint commitment. Defer geometry, perceptual recognition and beliefs.

## 4. First build and future lookup

Build a layer for reference, domain, window, membership, crossing, change, count and paired interventions. Compare it against an independent trace evaluator with explicit unknowns. Store fragments like “crossed boundary → held at second boundary,” including role links and coverage. Separate required ports from witnessed behavior. A blocked crossing plus a missing read suggests occlusion but does not prove it. Test shared fragments before building an index.

1. **Dam and bypass.** Establish a refused offer while the dam is closed, then delivery despite the dam via a bypass. Repeat with no water. The dry control must not be called prevented flow.
2. **Train door.** A passenger crosses just before closing; a second is not yet inside when the door closes. Move the events one tick apart in each direction. Require the closing event for “until closing,” rather than treating a short trace as success.
3. **Reusable key.** A retained key enables exactly one release per cycle. Remove its enabling read in the control. The key must not be consumed, and reading the signal twice must not count as two cycles.
4. **Moving tray with nested cups.** Count every cup currently in the room before and after arrival. Preserve immediate owners and order with no cup crossing. This separates mobile attachment from both a host-scripted copy and a fixed-domain count.
5. **Two readers, one screen.** Obstruct only one read while the source changes. The second reader sees the change. The first is unread, not zero, and recovers when the obstruction is removed.
6. **Dough mixer.** Allow conversion when both inputs and output room exist. Remove one input or fill the receiver. Reject halves of a recipe, and distinguish this test from simply mixing two intact kinds in one bag.

Run clean V4 versions and deliberately misleading versions first. Only a failed invariant that survives that comparison earns a proposal to change Core.
