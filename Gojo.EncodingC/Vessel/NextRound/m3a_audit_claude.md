# M3a Peer Code Audit — Claude

**Scope.** I read the following line by line and audited them against `m3a_unified_plan.md`:
- `Typed/*.cs`: Model, Stitch, Runtime (all of it), Edits, Pressure, Certify, Harness, BodyKey, Collapse and RoleInduction;
- `Nouns/VesselDualCheck.cs`;
- `VesselM3aBulkTests.cs` and `VesselM3aParityTests.cs`.

I skimmed the Planner and Text files and did not audit them in depth. Nothing was run, as the prompt required.

**Correction of my own Phase 2 review.** My "must-fix trap 1" said that kind relabelling is a symmetry under cyclic rotations. **That is wrong** (see H1). `_krot` starts at 0 for every cell, so under shared multi-kind draws **no** non-identity relabel is a symmetry. The implementation followed my wrong rule faithfully.

---

## CRITICAL

### C1. `VesselTypedPressure.Record` validates machines and then throws the result away on the success path
- **Where:** `Typed/VesselTypedPressure.cs:89-91`, `:157`, `:454`. Also `Typed/VesselTypedRuntime.cs:116-275`, where `Resolve` never calls `Validate`.
- **What happens:** `initIssues` is returned only on the early exits (`:100,106,127`). On the normal path, both returns pass `world.TypedRefusals` instead of it. So `Certify.Path` reaches `trace.StructuralRefusals.Count > 0` (`Certify.cs:259`) without the validation results.
- **Reproducer:**
  1. Take a hand-built K=2 machine: `c0 cap 2, InitialVec [2,1]`, `c1 cap 2`, one pipe `0-1 #0`. It is never passed through Stitch or Text.
  2. Run `VesselTypedCertify.Path(machines, Empty, goal(ticks=1))`.
  3. `FreshState` sets N=3, which is over the cap of 2. Tick runs `:819`, and `s1 > cap` throws `InvalidOperationException` out of Certify. It does not come back as a refusal.
  4. The same applies to `[-1,3]`: the non-negativity check at `:815` throws.
  5. With an out-of-range `TypedMarks` kind, `ReadLocalKindCount` returns null, which becomes AllMask. The run is then silent rather than refused.
- **Fix:**
  - In `Record`, when `initIssues.Count > 0`, return a refused trace before `new VesselTypedWorld` is built. Or concatenate `initIssues` into `StructuralRefusals` on every return.
  - Also make `VesselTypedWorld.Resolve` call `tm.Validate(mi)` and add the machine to Skip or refuse `Init`, so that a raw world cannot reach Tick.

## HIGH

### H1. The typed body key admits kind relabels that are not behavioural symmetries
- **Where:** `Typed/VesselTypedBodyKey.cs:34` (`rotationsOnly: kCount >= 3 && hasMultiKindPipe`) and `Runtime.cs:575,662`.
- **Why it is wrong:** every cell's `_krot` starts at 0. A multi-kind draw serves the lowest available kind at or after the cursor, then sets `kPos = hit+1`. A relabel σ preserves this sequence only if σ(0)=0 and σ(k+1)=σ(k)+1, and that is the identity.
  - At K=2 the code admits the swap.
  - At K≥3 it admits rotations.
  - Neither is a symmetry once one cell holds two kinds.
- **Reproducer:**
  1. Body A (K=2): `c0 cap 2 [1,1]`, `c1 cap 2 [0,0]`, pipe `0-1 w1 #0,1`, `L n1#0 0`.
  2. Body B is A with the kinds swapped: the mark becomes `n1#1`.
  3. The Structure and State keys are equal, because the swap maps B onto A.
  4. After tick 1, A moves kind 0, so its mark is After. B also moves its kind 0, so `n1#1` = 0 and its mark is At. The words differ.
- **Fix:** if any pipe has popcount ≥ 2 on K ≥ 2, admit only the identity kind symmetry. Alternatively, put `_krot` into the canonical state and relabel it as well. Add the reproducer as a test.

### H2. Live edits that break a typed pipe are accepted, and the pipe is then skipped silently
- **Where:** `Typed/VesselTypedEdits.cs:373` (`default:`, which covers `reverse`, `reorient`, `retarget`, `use` and `width`), `:67` (`cost`), `:308` (`plug c<i>`).
- **What happens:**
  - Only `mask` and `add`/`spare` call `ValidateLivePipeAfterEdit`.
  - Every other pipe or seam edit goes straight to `Sync` → `Reresolve`. `Resolve` then puts the pipe in `Skip` with a typed refusal (`Runtime.cs:247,260`).
  - The plan (§4, all-direction validation) requires the check to happen at edit time.
- **Reproducers:**
  - `reverse 0` on a K=2 pipe that deposits into a `CollapseToBulk` proxy turns it into a draw *from* the collapsed proxy. `TryApply` returns true.
  - `retarget 0 2-1` where c2 is `*` and the mask is `#0,1` gives an ambiguous exterior supply. `TryApply` returns true.
  - In Certify, both become whole-case `Refused` with `RefusedStep = null`, so the planner loses the offending step index. With no world they become `TypedRefusals` noise.
- **Fix:**
  - After the Core fallback, and after `cost` and `plug c`, re-run `ValidateLivePipeAfterEdit` for every pipe whose endpoints or direction changed. For `plug c<i>`, that means every pipe touching `<i>`.
  - On failure, roll back. The Template edit cannot be undone, so clone it beforehand.
  - In `Certify.Record`, also apply @0 edits against a validation world, not `null` (`Pressure.cs:121`).

### H3. `plug c<i>` keeps a stale explicit kind map from the previous peer
- **Where:** `Typed/VesselTypedEdits.cs:336-340`. Identity is written only when the cell has no map (`!ContainsKey(cell)`) **and** the K values match.
- **Reproducer:**
  1. A K=2 proxy has the explicit map `[1,0]` onto a K=2 owner.
  2. `plug c3 4.0` onto a K=1 owner keeps `[1,0]`.
  3. `TryClassifyKindMap(2,1,[1,0])` fails the range check, so every pipe on c3 is skipped. With `[0,0]` it would instead classify as an implicit collapse.
  4. Re-plugging onto a different K=2 peer silently reuses the old permutation.
- **Fix:** on any re-plug, either require an explicit map token (`plug c3 4.0 {1,0}`) or clear the map. Then validate the result with H2.

### H4. Rule A analyzer says `CanCollapseToK1 == true` for components that diverge from `ToVessel3Base`
- **Where:** `Typed/VesselTypedCollapse.cs:83-116`.
- **Divergence (a), reversed draws from `*`:** only `A`, or `B` when `Use != null`, is checked as an exterior source (`:109`). A fixed pipe with `Neg && Use == null` draws from `B`.
  - Reproducer: K=2, `c1 = *`, pipe `0-1 neg`, mask all. Analyze returns true.
  - Typed compile refuses with `AmbiguousExteriorSupply`, so the pipe is skipped. Core on Base runs it.
- **Divergence (b), mixed-K seams:** these are never flagged. A K=2 machine with an all-mask pipe drawing from a proxy onto a K=1 owner is refused as `srcIsCollapsed` (`Runtime.cs:305`). Base runs it.
- **Divergence (c), K=1 machine proxied onto a K≥2 owner:** this is refused entirely (`Stitch.cs:143`) yet counted as collapsible.
- **Test gap:** G3 (`BulkTests.cs:82-175`) cannot find any of these. It uses one shared K per world, no `*` cells, and finite caps only.
- **Fix:**
  - Mark a component selective (or non-collapsible) if any pipe direction fails `CompilePipeDirection`, or if any proxy seam joins machines with different K. Reuse `ValidateAllPipeDirections` instead of re-deriving the direction logic.
  - Extend G3 with `*` cells, `neg`, and mixed-K seams.

### H5. Rule B is classified per seam, not per direction, so legal coarsening is refused
- **Where:** `Typed/VesselTypedStitch.cs:143-147` and `Runtime.cs:391-392`.
- **What the plan says:** plan line 14 makes many-to-one a *directed* coarsening boundary. The implementation instead refuses every proxy where the proxy machine has K=1 and the owner has K>1, whatever the flow direction.
- **Consequence:**
  - A K=1 consumer can never draw from a typed owner's port cell. For example, a cup cannot drink from the separator's outlet. Yet that draw is exactly K>1 → K=1 coarsening.
  - So "slurry until a machine cares" fails downstream: every consumer of a typed machine must itself be K≥2.
  - The mirror case is handled directionally: a K>1 proxy onto a K=1 owner allows deposits and refuses draws. The rule is therefore asymmetric.
- **Fix:**
  - Classify per compiled direction. Refuse `srcOwner.K == 1 && dstOwner.K > 1` (invention). Allow `srcOwner.K > 1 && dstOwner.K == 1` (coarsened, all to kind 0).
  - Let `TryClassifyKindMap(1, K>1)` return a `CoarsenFromOwner` seam kind instead of refusing.
  - If the team instead reads plan line 15 literally, document it and add a test that shows a K=1 consumer *cannot* drink, so the limitation is deliberate.

## MEDIUM

### M1. The per-kind conservation check is a tautology, and the plan's coarsening ledger is missing
- **Where:** `Runtime.cs:766-821`.
- **What happens:** `n1Vec` and `expectCellKindDelta` are built from the *same* per-unit deltas, so `:816` can never fire. A wrong `DstKindOf`, for example a bijection that is not applied, would conserve "per kind" by construction.
- **What the plan asked for:** plan §3, a ledger per bijection class: exterior in − exterior out − coarsened outflow.
- **Fix:**
  1. Compute each class delta independently. Group by union-find class: start from the sum of `n0` over the cells in the class, then add the accepted exterior inflow and subtract the exterior outflow and the coarsened outflow, taken from `tickTransfers`.
  2. Compare the result with the sum of `n1`.

### M2. Certify can return Met for a word read that does not exist
- **Where:** `Certify.cs:458-476`.
- **What happens:** `EvalWord` never range-checks `wc.Lane.Ref.Index`. Core `Word` returns AllMask for an out-of-range index (`VesselRuntime.cs:83-85`). For `Certain == false`, `Holds(AllMask, want, false)` is true.
- **Reproducer:** clause `Word(M0.L9, Any, want=After, Certain=false)` on a machine with 2 landmarks gives Met, and the goal is Reached.
- **Fix:** return `AbsentRole` when the index is at or above `Marks`, `Goals` or `Sockets` of the template *after* the path's edits at that tick. Do the same for `Cell`-kind refs.

### M3. The harness passes one `KindMap` in both seam orientations
- **Where:** `Harness.cs:74-78`.
- **What happens:**
  - `VesselTypedBinding.KindMap` is always proxy→owner.
  - When `DriverPublishes`, the proxy is in the body, so the map reads body→driver.
  - Otherwise the proxy is in the driver, so the map reads driver→body.
  - `VesselTypedSlicePort.KindMap` has no documented orientation, so a non-involutive map (a K=3 cycle `[1,2,0]`) is silently inverted for one orientation. That breaks the harness-swap dual check in exactly the K≥3 case it exists to test.
- **Fix:** define `SlicePort.KindMap` as driver-kind → body-kind, and invert it when the body is the proxy (`DriverPublishes`). Add a K=3 cyclic dual test.

### M4. DualCheck compares only the first case and does not re-index edit text
- **Where:** `Nouns/VesselDualCheck.cs`.
  - `:62-63` and `:161-162` read only `Pressures[0]`.
  - `:195` and `:205` read only `Cases[0]`.
  - `:325`: `RemapEdits` remaps `MachineIndex` but not peer indices inside the edit text, such as `plug c3 2.0` or `socket 1.0`. My Vote 5 asked for exactly that.
- **Reproducers:**
  - A two-case response whose case 1 differs between the views still reports `Dual == true`.
  - Two isomorphic edited assemblies with `plug` edits get different `CanonicalRevision`s.
- **Fix:**
  - Iterate over every case.
  - Parse `plug` and `socket` endpoints in the edit text and remap `Peer`. Refuse (return null) on any edit verb that carries a machine index the code cannot parse.
- **Lower-severity note:** the n>6 fallback (`:101-105`) sorts by `WriteMachine` with un-remapped peer indices, so it is not canonical. Document it as "revision only" or refuse.

### M5. RoleInduction's Reach and Leak ignore gates, spares and direction words, and Clog is not localized
- **Reach and Leak:** `RoleInduction.cs:188` traverses every `Active` pipe.
  - A pipe that is permanently gated shut (`?L0:+` on a mark that can never be After) still yields `ReachKind`. A shut overflow to `*` yields `LeakKind`, so a safe body gets a Forbidden atom.
  - Spare pipes with recruit are ignored.
- **Clog:** `:102-120` attributes *any* `RoomTakenByOtherKind` detail anywhere in the driven trace to *every* port pair. That includes details from driver machines. The detail's machine and cell are never checked against the fp→tp path.
  - Reproducer: a driver-side clog adds `SharedRoomClog(0,1,0,1)` to a body that has no shared room.
- **Fix:**
  - Filter details to `d.Machine == 0` (the body) and to a cell on a reach path from fp to tp.
  - For Reach, require a witnessed transfer in `drivenTrace` or a gate-satisfiable pipe. At minimum, skip pipes whose gates reference only Open marks with a contradicting `Support`, and include spares only when `Recruit` is present.

### M6. A null kind map defaults silently to `CollapseToBulk`
- **Where:** `Stitch.cs:157-161`, also reachable through `TryResolveEndpoint` on raw or edited worlds.
- **Why it matters:** plan line 8 says "explicit many-to-one". A forgotten map on a K=3 → K=1 seam silently forgets the kinds.
- **Fix:** require an explicit all-zero map for collapse. Make the null default identity-only (equal K) and refuse otherwise, as my consult proposed.

## LOW

### L1. The quantum-work cap applies at K=1
- **Where:** `Runtime.cs:611,630`.
- **What happens:** Core has no per-tick unit cap. A K=1 world with an exterior pipe of `width 5000` moves 5000 in Core but 4096 in typed. Certify then reports the case as Refused.
- **Fix:** count only units on K≥2 cells, or document the cap as a K=1 parity exemption and test it.

### L2. A typed-refused pipe still claims the owner cell's taker
- **Where:** `Runtime.cs:207` versus `:268`.
- **What happens:** the taker pass runs before the compile skip. A typed-refused pipe can win "first taker" and then be skipped. That starves the cell and marks the honest second machine as `SkippedContested`.
- **Fix:** compile before the taker pass, or recompute takers after the compile skips.

### L3. Typed refusals are emitted every tick and dropped by `Reresolve`
- **Duplicates:** `Pressure.cs:576` re-emits every `world.TypedRefusals` entry whenever `CollectSkipEvents` runs, with no `seen` set, so the details are duplicated per tick.
- **Dropped:** `Resolve` clears `TypedRefusals` at `Runtime.cs:121`, which drops refusals from earlier resolves.
- **Fix:** dedupe with the existing `RefusalKey` sets.

### L4. `CheckBijectionCycles` misreports non-permutation maps
- **Where:** `Stitch.cs:212-279`.
- **What happens:** it unions explicit equal-K maps without checking that they are permutations. On a raw world, the map `[0,0]` reports `KindCycleConflict` instead of `InvalidKindMap`.
- **Fix:** call `TryClassifyKindMap` first and skip (or report) the maps it rejects.

### L5. The typed body key omits several fields
- **Where:** `BodyKey.cs:122-216`.
- **Omitted:** `Pins`, `Goals`, `Joins`, `Sockets`, `ProxyKindMaps` and `mark.Edge`.
- **Wrong:** `RemapAtom` (`:220`) remaps `p<i>` as a *cell* index. It is a pin-group index.
- **Consequence:** two bodies that differ only in a goal used by a gate `?G0`, a join, a proxy map or an edge get equal Structure keys.
- **Severity:** LOW only because M2's untyped key has a similar scope. It becomes HIGH if the typed key is used for dedup in RoleInduction or discovery.
- **Fix:** serialize all six fields, remap pins as cell pairs, and leave the `p` index alone.

---

## Verified clean (no finding)

- **Exact K=1 tick mirrors:**
  - Offer, accept and move use the K=1 `_orot`/`_irot` unit round robin.
  - At K=1 every pipe is single-kind, so `_krot` is untouched, as Vote 2A required.
  - `Exits` uses room ≥ 1 and pays `Cost`.
  - `Judge` stratum order, `Gap` and `Gather` all mirror Core.
- **Certify:**
  - The meter is reserved before each recording.
  - The Fiat list covers vector `cell` stock.
  - The caller is checked by text plus state reference.
  - `QuantumWorkCapped` gives Refused, then Unresolved.
- **Harness:** with `prot.Count == 0`, `controlCert` stays null and is never dereferenced. `RebaseDriverClause` rebases `CounterpartOwners` and `PipeOwners`.
- **Edits:** typed `fill` and `cell` refuse an ambiguous bare scalar on K≥2.
- **Stitch:** refuses a collapse source draw in both directions for `Use` pipes.
