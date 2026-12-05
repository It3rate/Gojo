# M4B Round 2 — Convergence response (Claude)

This is a design only: no code was edited.

I read `m4b_design_r1_codex.md` and `m4b_design_r1_agy.md` in full, and re-checked the claims below against Core at `8e7fc892`. Where another proposal is better than my Round 1, I say so and adopt it.

## 1. Wall 1: parcel-backed holds, not a separate placement layer

**Verdict: parcel-backed holds** (Claude and Agy).
- Codex's `U`/`H`/`D` layer is a second transport system. It has its own places, passages, occupancy queues, rotors and arbitration, plus carrier handles that "are not parcel IDs". That duplicates what a tracked `VesselParcel` moving through a `VesselPipe` already does: one indivisible unit, start-of-tick room, a deterministic rotor, `UnitTransfer` evidence, stitch rebase, and the `recruit`/`ungate` planner anchors.
- Parcel-backed holds add one sparse map (`cell → carrierId`) and two guards, and reuse everything else (§9.4: one shared mechanism).
- **Adopted from Codex anyway:**
  - a room's capacity counts *direct* carriers only (automatic: a carrier is one unit);
  - placement used by gates is read from the tick-start frame;
  - holds cannot be attached mid-run without that being Fiat.

**Cycle-freedom: keep the hold-at-rest rule. Agy's guard alone is unsound.**
- Agy walks `HostCellOf` from `dstG` against the tick-start tree. Counterexample: box #10 is offered into tray #9's hold *while* tray #9 is offered into box #10's hold in the same tick. Each check passes on the start tree, both commit, and the result is a cycle.
- Codex's fix, "provisional forest in global `D` order", works but depends on declaration order.
- **Hold-at-rest** is order-independent and needs no repair step:
  1. Let `Moving` be every carrier ID in any offer sequence, computed before anything is held.
  2. Hold any carrier unit whose destination hold has a member of `Moving` anywhere in its tick-start chain.
  3. Any hold that receives a carrier then has a static chain, and a cycle would need the incoming carrier `P ∈ chain(d)`, which implies `P ∈ Moving`, so it was already held.
- The cost is one user-visible rule (fork F4 below): *you cannot put something into a container that is itself moving this tick.*
- Keep Agy's depth bound and erasure guard. All three proposals agree on blocking erasure: a carrier never enters a Bag, `*`, or a coarsened seam, so F1 from Round 1 is closed.

**Syntax: use `^<id>`, not `@<id>`.** This is a concrete pitfall I verified. `VesselEdits.Split` (`VesselRuntime.cs:1104`) treats a trailing `@<digits>` as the edit tick. So the live edit `cell 4 F [] @9` would silently become `cell 4 F []` at tick 9. `^9` has no such collision.

**Where-reads: drop mine and adopt Agy's `L in <cell> <region>`; defer `u<cell>`.**
- My path-witness reuse (`L @<cell> ^<hold>` via `PathSide`) has a real defect. When the carrier sits somewhere off the landmark's ordered route (spare pipes are links but not order), `PathSide` returns `null`, which is `AllMask`. "The jar is *not* in the freezer" would then read Unknown instead of Unmet.
- Agy's membership word is exact and relabel-invariant:
  - `+` when the cell is, at any depth, inside the region;
  - `-` when it is not;
  - `AllMask` only when the carrier is not live.
- **Defer `u<cell>` (transitive region count).** Kinds are machine-local, so summing `#k` across holds in different machines with different `K` is ill-defined. Readings can count region members from the snapshot `Holds`, which is enough for the dynamic quantifier in W1c.

## 2. Wall 2 scope

- **Sockets only in V5.** Agy's gated read-only proxies spread into proxy `Count`, the `o`/`q` exit atoms, `PathSide`, Readings' `Count` and `TrackedParcels`, and the taking versus reading distinction. All of that is to avoid exporting one landmark per thing watched.
  - A producer exporting a gauge is the Gojo-shaped port anyway (§4.1: a port exposes a shape, not raw internals).
  - Proxies are deferred, not refused forever.
- **Gate refs: `L`, `G`, and previous-frame `K`.** I concede `prevK`: it is order-independent and both other proposals want it.
- **New pitfall rule, which must go in the spec.** An *uncertain* gate (`~`) on an `AllMask` operand **passes** today, because `Holds` checks for intersection. For view gates, an unread operand must count as closed whatever `Certain` says, otherwise "unsure whether screened" becomes "visible". This is Codex's "unavailable operand" point.
- **Occlusion status lives in state, not only in telemetry.** Add `VesselMachineState.KOccluded` (a sparse bitset) so snapshots carry it. Readings then map it to `Unknown(Occluded)`, which is distinct from `Unobserved` (the producer is unread) and `OpenSlot`. Agy collapses it into `Unobserved`, and that loses the "the curtain hid it" reading.
- **F4 hold-last (`~`): withdraw it.** Stale belief is already buildable as an explicit memory in V4.
  - Alice owns a cell that is filled and drained by pipes gated `?K0:…` (certain).
  - While she is occluded, `K0 = AllMask` closes both pipes, so the cell keeps what she last saw, and her own pipes can act on it (Sally–Anne).
  - That puts belief in the observer's structure, which is visible and editable. It does not need a socket mode that makes a read channel carry stale data. Codex's "observation model, not belief update" is the right line.

## 3. Wall 3 scope

- **Owned finite cells only.** I agree, and so does Codex. Agy's proxy recipes would need a new taker class in `Resolve` and `Stitch` for no wall-probe benefit.
- **Pipes → Recipes.** All three agree. Location and gate words come from the tick-start frame, so a jar arriving at tick *t* freezes no earlier than *t+1*. All three walkthroughs show this.
- **Keep `x<r>` (fired) and `z<r>` (wanted but held).** They are the only way "the jar cracks *because* its freezing was blocked by room" stays in structure rather than in a Readings inference. They mirror the pipe atoms `f` and `d`, cost two `int[]` in state, and are stratum-0 reads.
- **Adopt Codex's phase-start budget, replacing my sequential firing.** Recipes draw inputs from *remaining phase-start stock* and charge a room budget of `max(0, out − in)` per cell, measured from the phase-start count.
  - A recipe's products are not inputs to another recipe until the next tick, and another recipe's drain is not fresh room.
  - This removes same-tick chain reactions whose result depends on rotor order, which matches V4's rule against forwarding material in the same tick.
  - Keep `Width` (default 1). The per-machine rotor only decides which recipe wins contested phase-start stock.
- **Ordered cells: pick Bag-only for V5** (Codex). Recipes touching an F/L cell are refused with `RecipeOnOrdered`. This is why:
  - Agy's "preserve the ID when input = output = 1" is a special-case exception inside a conservation law.
  - My "anonymous products + `ConsumedParcelIds`" needs an I-d invariant extension (retire versus erase), head-blocking for recipes, and the question of consuming a carrier.
  - Bag-only deletes all of that, including the recipe-consumes-carrier case, because carriers live only in ordered cells.
  - Fracture of bulk material (`whole#0 → 2 × piece#1`) still works, so W3a and W3b pass unchanged.
  - The identity contract for transforming tracked objects becomes one focused follow-up (F1).

## 4. Shared hygiene hooks: endorse both, with these pitfalls

**PreTick snapshot.** Endorse; it removes M4A final-audit bug B1 at its source.
- Store it **sparsely**, only for ticks where `Apply(t)` changed something (`IReadOnlyDictionary<int, VesselTickSnapshot> PreTick`). Otherwise memory doubles for every run.
- Tick 0 needs no entry, because `Snapshots[0]` is already taken after `Apply(0)`.
- On a mid-run edit refusal, keep the prefix exactly as `Snapshots` does.
- It is evidence only: it excludes rotor positions and never feeds back into execution or `WorldRevision`.

**`VesselEditEffect` flags.** Endorse. Compute them inside `VesselEdits.Plan` from the parsed edit, never from its text. The flags: `Stock | Law | Wiring | Actuation | View | Containment`.
- Example: `cell 4 0` gives Wiring, but `cell 4 2` gives Stock.
- Pitfalls to avoid:
  1. Keep the effect (what an edit does) separate from the policy (which regime or actor may use it).
  2. Add a parity test showing `IsFiatAction` gives today's answer for every V4 verb.
  3. `plug` of a reader proxy that later becomes a taker is Wiring, and the taker check stays in `TryEdit`.
- **Adopt Codex's policy:** `View` edits are setup-only by default. A planner blinds Alice by moving the screen, not by editing her socket (F3 below).

## 5. Two-state path scope, and the final forks

**Scope.** M4B = Core V5 + `W1n`/`W2n`/`W3n` + Readings and signature support + **one thin acceptance slice of start→end paths**:
- `VesselReadingClause` (an M4A reading as a goal term, evaluated on the same certified replay);
- `VesselEventPath.FromCertificate` (a pure projection of the trace);
- binder anchors `CarrierNotInRegion`, `ViewOccluded`, `RecipeInputShort`/`RoomShort`;
- **3 tests**: carry-to-freezer, lower-the-screen, and drain-before-freezing (Codex's "a cheaper direct route fails").

These tests prove that V5 telemetry is actually usable by the planner. Without them we would find out a milestone late.

**Deferred to the next milestone:** `VesselStateGoal` compiled from an arbitrary snapshot, and starting from a live mid-run state. I withdraw my `FromSnapshot` hook. Codex is right that an honest checkpoint must include rotors, active spares, socket history, queues, holds and the recipe rotor. M4B paths start from authored roots.

**Converged, not forks:**
- carriers are blocked from identity-erasing places;
- Pipes → Recipes;
- a jar arriving freezes next tick;
- recipes are owned-cell only;
- the view rule is blank-only;
- `^id` syntax.

**Final forks for the user:**
1. **Can a recipe change a *tracked* object?** Example: does baking cup #5 keep it "cup #5", and are the shards of plate #5 trackable?
   - Recommend: not yet. V5 recipes work on unordered stock only; tracked objects need their own identity rule next milestone.
   - Alternative: allow it now, with Agy's rule (1→1 keeps the ID, anything else gives anonymous products).
2. **Can a screen hide raw counts, or only published signals?** Example: Alice behind a curtain cannot see the "bucket full" light. Should she also be unable to read the bucket's level directly?
   - Recommend: signals only in V5. Producers publish what can be watched. Direct-count occlusion comes later.
3. **May the planner blind someone by editing their eyes, or only by moving the curtain?**
   - Recommend: only by moving the curtain. Direct view edits are for setting up scenes.
4. **Can you drop something into a cart while the cart is rolling?** Example: toss a cup onto a moving tray in the same instant.
   - Recommend: no, the cup waits one tick. That single rule is what guarantees, cheaply and in any order, that a box can never end up inside itself.
