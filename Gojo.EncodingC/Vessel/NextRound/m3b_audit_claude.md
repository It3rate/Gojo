# M3b Peer Code Audit (`W-identity`) — Claude

## Scope and method

**Audited:** all 13 `Identity/*.cs` files and the 4 `VesselM3b*Tests.cs` files, read directly, checked against `m3b_unified_plan.md`.

**Cross-checked** against frozen sources in the worktree at `0b168dcb`:
- `Typed/VesselTypedRuntime.cs`
- `Typed/VesselTypedEdits.cs`
- Core `VesselEdits.cs`

Nothing was run or edited.

**Overall assessment:**
- The kernel is sound.
  - With a single mouth, `seq[0..acc-1]` prefix commit means no overtaking for any `Width` (`VesselIdRuntime.cs:644-724`, `:789-799`).
  - The queues are keyed by owner (`State.Parcels[ci]`, `:113-117`).
  - Bridge invariants (I-a)–(I-d) are non-tautological (`:909-976`).
- The serious bugs are at the **edges**: how parcel IDs are rebased in the harness, a delivery clause that can certify a forbidden delivery as absent, edits applied at @0 without a world, and a planner budget that cannot fit its own preferred plan.

**Retraction of my own earlier claim.** In my M3a audit (L5) I said that `p<i>` is a pin-group index. That was wrong: `PinGroup(i)` is indexed by cell (Core `VesselRuntime.cs:57`). So `RemapAtom` remapping `p` as a cell index (`VesselIdBodyKey.cs:366-371`) is correct.

---

## Critical

### C1. Protected-clause IDs are rebased by the clause's *location* machine, not the parcel's *owner* part, so a coat-check swap can certify as Supports
- **Where:** `VesselIdHarness.cs` `RebaseComposedClauseIds`, in `MapForMachine(pa.Machine, id)`. The direct lookup uses `perPartMaps[pa.Machine]`, and the fallback is only consulted on a miss.
- **Reproducer:**
  1. The body (part 0) is a locker, `C 2 F [1#0]`, holding an unrelated parcel 1.
  2. The driver (part 1) seeds the customer's coat, `C 2 F [1#0]`.
  3. The protected clause is `ParcelAt(Machine: 0, Cell: locker, ParcelId: 1)`, meaning "the customer's coat stays in the locker".
  4. `MapForMachine(0, 1)` resolves to the **body's** rebased parcel, which never leaves the locker.
  5. The clause is then Met in both driven and control, and a counterfeit swap of the coat gives **Supports**. That is a false-safe verdict.
- **Fix:** the location of a parcel and its origin are independent, so a parcel reference must name its origin.
  - Add `int OwnerPart` (or a `(Part, Id)` handle) to identity clauses, or require protected clauses to arrive already in composed IDs.
  - Refuse (`AbsentRole`) any raw ID that exists in more than one part map.
  - Test: body and driver both seed ID 1, and the counterfeit swap must give `Breaks(IdentitySwap)`.

## High

### H1. Response clauses rebase driver IDs through one merged dictionary, so the last driver wins
- **Where:** `VesselIdHarness.cs`, the `driverParcelLookup` loop (`foreach di … driverParcelLookup[oldId] = newId`).
- **Reproducer:** two drivers each seed the driver-local ID `1`. Every response clause that names `1` maps to driver 1's parcel, including the clauses about driver 0's parcel. The comment at that line concedes the assumption.
- **Fix:** select the map by `1 + <owning driver>`, using the same `(Part, Id)` handle as C1. If a raw ID is ambiguous, refuse it.

### H2. `ParcelDelivered(Expected: false)` treats an erased crossing as "not delivered"
- **Where:** `VesselIdCertify.cs` `EvalParcelDelivered`. With the default `RequireRetained: true`, an erased crossing goes to `sawErasedAttempt` and `continue`s, so `matchedCount` stays 0 and `satisfied = matchedCount == 0`.
- **Reproducer:** the protected avoidance "my coat never goes to `M2.c0`". The driver dumps the coat into the Bag cell `M2.c0`, where it is erased. The term is **Met**, a false-safe protected clause.
- **Fix:**
  - For `Expected == false`, count *any* physical crossing of `SrcParcelId == ParcelId` and ignore `RequireRetained`.
  - Equivalently, `RequireRetained` should only gate *positive* evidence.
  - Add a regression test for an avoidance clause against an erasing destination.

### H3. Edits applied @0 run with `world: null`, so proxy checks resolve against a one-machine scope
- **Where:**
  - `VesselIdPressure.cs`: `Apply(0, null)`.
  - `VesselIdEdits.cs:84-86` and `:149-150`: `scope = [im]` and `myIdx = 0`.
  - `IsOrderedEndpoint` and `CompilePipeDirection` then read `ep.Peer` as an index into that one-element list.
- **Reproducers (machine M1 with a proxy `c2 → 0.0` onto an ordered owner in M0):**
  - `@0 cost 3 2` on a pipe touching `c2`: `IsOrderedEndpoint([M1], 0, c2)` resolves the peer to **M1 itself**. M1's own lane 0 is checked instead, and the result is a false accept or a false refusal.
  - On a false accept, the world constructor's `ValidateWorld` (`VesselIdRuntime.cs:254-264`) **quarantines all of M1**. The case becomes structurally Refused with `RefusedStep = null`, and the planner loses the offending step.
  - `ValidateWorld([im])` and `CheckBijectionCycles([im])` see the same false world.
- **Fix:** pass the full `copy` list as the validation scope even when no live world exists. That means adding `IReadOnlyList<VesselIdMachine>? scope` to `TryApply`, or building a non-ticking `VesselIdWorld` before applying @0 edits.

### H4. The planner's preferred staging family cannot fit inside its own default `MaxSteps`
- **Where:** `VesselIdPlanner.cs`.
  - The default budget is `MaxSteps: 4`.
  - Family 1 emits: `cut` on each active extraction pipe, `width k 1`, `recruit|ungate`, `cut k`, and `recruit|add` at the switch. That is **5 or more steps**.
  - `AddPath` silently drops any candidate with `steps.Count > maxSteps`.
- **Evidence:** `VesselM3bWallBreakerTests.cs:239` has to pass `MaxSteps: 6` for the spare-family case to work at all.
- **Effect:** with defaults, a buried parcel that has an active extraction pipe and a staging pipe of width ≥ 2 falls through to the retarget family, or to nothing.
- **Fix:** do one of the following:
  1. Raise the default to `MaxSteps: 6`.
  2. Count structural "setup" edits separately.
  3. Choose a staging pipe whose `Width == 1` before emitting `width`.
  
  In every case, report dropped over-length candidates in the result. Never drop them silently.

### H5. `IsWitnessedIdentitySwap` compares kinds in the wrong coordinates, and treats mere residence as a witness
- **Where:** `VesselIdHarness.cs` `IsWitnessedIdentitySwap`.
- **Kind coordinates.** `initialKindOfId` holds the seed **owner's** local kind. The check compares it with `p.Kind` and `DstLocalKind`, which are in the **observing cell's** local kind.
  - Across a K4-style bijection `[1,0]`, a same-physical-kind counterfeit arrives as local `#1` while `wantKind = 0`.
  - The swap is then missed and reported as `ProtectedDeviation`. The reverse mapping can also produce a false swap.
- **Residence.** The `ParcelAt` branch fires if *any* other positive parcel of that kind merely **resides** in the cell during the window.
  - In a multi-slot locker that already holds other customers' coats, erasing the protected coat elsewhere is mislabelled `IdentitySwap`.
- **Proxy cells.** It also reads `States[pa.Machine].Parcels[pa.Cell]` without resolving proxies, so a proxy cell never witnesses anything.
- **Fix:**
  - Require a **witnessed arrival**: a `VesselIdTransfer` into the resolved owner cell within the window, whose `DstParcelId > 0`, `≠ target`, and `DstLocalKind == mapKind(target)`.
  - Compute `mapKind` from the true parcel's own transfer record in the control trace, or by translating through the compiled seam (`DstKindOf`).
  - Resolve proxies as `EvalParcelAt` does.

## Medium

### M1. All-Bag delegation and forced-general mode apply edits through different gates
- **Where:** `VesselIdPressure.cs`, the fast path (`VesselTypedPressure.Record(typedOnly, ticks, all)`) compared with the general path (`VesselIdEdits.TryApply`).
- **The general gate is stricter:**
  - it re-validates every pipe after `reverse`, `reorient`, `retarget`, `use` and `plug`;
  - it refuses any mixed-K `plug c` (`VesselIdEdits.cs:171-179`).
- **Reproducer:** an all-Bag K=2 scene with `@1 reverse 0`, which turns pipe 0 into a draw from a `CollapseToBulk` proxy.
  - Delegated: the edit is accepted and the pipe is skipped with a typed refusal.
  - `forceGeneral`: `EditRefused` at tick 1.
  - I1 never sees this, because its only edit is `cell 3 0` (`VesselM3bParityTests.cs:54-55`).
- **Fix:** do one of the following:
  1. Run `VesselIdEdits` on the delegated path as a pre-validation dry run.
  2. Document that delegation keeps Typed edit semantics, and add an I1 case with `reverse`, `plug` and `retarget` edits that pins the chosen behaviour.

### M2. `plug c` refuses every mixed-K seam, including the legal `CollapseToBulk`
- **Where:** `VesselIdEdits.cs:171-179`.
- **Reproducer:** a live `plug c3 1.0` from a K=2 machine onto a K=1 owner is an M3a-legal deposit-only collapse seam, but it gives `TypedRefusal`.
- **Fix:** classify through `VesselTypedStitch.TryClassifyKindMap` and accept `CollapseToBulk`. The direction check at `:212-231` already rejects reverse draws.

### M3. `watch` and other port-changing edits are not re-validated for other machines' pipes
- **Where:** `VesselIdEdits.cs:212`. The re-compile loop covers only `myIdx` pipes, and `watch` is not in the op list.
- **Effect:** changing a port lane re-points every foreign proxy that reads that lane. A foreign pipe can become an ambiguous-supply or a collapsed-source draw.
  - `Reresolve` then skips it silently. It is reported as a structural refusal with no step index, not as an `EditRefused`.
- **Fix:** after `watch`, `plug` or `cell`, re-compile every pipe in every machine that has a proxy on the edited machine.

### M4. `OrderHeld` winners still emit Core `ShortAtSource`
- **Where:** `VesselIdPressure.cs`. The suppression set holds only `HeadBlocked` and `BlockedByOrder`.
- **What happens:** a winning pipe whose run stops at a non-admitted unit (`VesselIdRuntime.cs:693-698`) has `D[k] = Width − o > 0`, so it emits `ShortAtSource` while admissible-kind stock sits behind the head. This violates invariant 4 of the plan.
- **Effect:** M1 anchors read this as "add supply".
- **Fix:** add `OrderHeld` pipes to `headOrOrderBlockedPipes`. Emit `ShortAtSource` only when the queue is truly exhausted (`r == q.Count`).

### M5. Discovery is fooled by pre-loaded anonymous tokens and by gated or slow paths
- **Where:** `VesselIdDiscovery.cs` `ProbeOrderPair`.
- **Pre-loaded tokens.** A Fifo body pre-loaded with `[0#0, 0#0]` drains its own anonymous tokens first, so `arrived = [0,0]`. That produces a **false `IdentityErasingAtom`**. Pre-loaded positive IDs simply produce no atom.
- **Gated or slow paths.** `ShortestDistance` ignores gates, `Skip`, caps and spares. On a gated or slow internal path the drain opens before parcel 2 arrives, and a Lifo looks `OrderPreserving`.
- **Fix:**
  - Filter `arrived` to units whose source parcel ID is in `{id1, id2}`, or to erased units with a witnessed `SrcParcelId ∈ {id1, id2}`. The latter needs an `IdErased` transfer out of the body.
  - Open the drain only after observing both IDs (or their erasure) inside the body. Use a two-phase probe instead of `hops + 3`.

### M6. The planner cannot extract to a target on another machine
- **Where:** `VesselIdPlanner.cs`.
  - `dstCell = (om == tmIdx ? targetCellOpt : null)`.
  - Family 1 still emits candidates that have no extraction step.
  - Family 2 is skipped.
- **Effect:** the canonical garage case, where the car is delivered to the customer's machine through a proxy, wastes up to 3 certifications and returns `Found = false`.
- **Fix:** resolve the target through the owner's out-pipes that reach the target owner via a proxy. Otherwise, do not emit staging-only candidates.

### M7. Fixed index for a pipe added @0 in Family 2b
- **Where:** `VesselIdPlanner.cs`: `newStageIdx = m.Pipes.Count`, followed by `cut {newStageIdx}`.
- **What happens:** `Certify` inserts **probe** edits at @0 *before* path edits (`AddEditsAtTick`). If a probe also adds a pipe on `om`, the path cuts the probe's pipe instead of the staging pipe.
- **Fix:** add `Probe.Count(add|spare on om @0)` to the index, mirroring the inert-cut logic, or refuse when the probe adds pipes on `om`.

## Low and nits

- **L1. Global quantum cap.** `enforceQuantumCap` is global (`VesselIdRuntime.cs:538`). One ordered cell anywhere caps K=1 Bag components at 4096, so Rule A's "component collapses identically" fails under the cap. Document this, or scope the cap to ordered and K≥2 components.
- **L2. I1 coverage gaps.** I1 does not compare `QuantumWorkCapped`, `StructuralRefusals`, typed details or `Jumps`. The seeded worlds (`VesselM3bParityTests.cs:46`) have no gates, `neg`, `use`, spares, `*` cells or proxies. Extend the generator so that forced-general covers the Bag paths the library does not.
- **L3. Extraction pipes not closed.** In Family 1 only `Active && !Spare` extraction pipes are cut. An already-recruited spare extraction pipe stays open, and `_orot` can send the blocker into the target. Cut every active extraction pipe.
- **L4. `ExitOrder` ordering.** `EvalOrder` with `Cell == null` and Direction Before orders by `ArrivalOrdinal`, which is per *destination*. Exits from different sources in the same tick interleave in dst-gid order, not exit order. Restrict `Cell == null` to K=1 single-source use, or record a source-side exit ordinal.
- **L5. Unseen goal IDs.** In `ComputeWithBindings`, every unseen goal ID maps to `-1`, so two distinct unseen IDs collide. It is harmless, since they are AbsentRole, but emit distinct negative ranks.
- **L6. Stale world state.** `ValidateWorld` in edits (`VesselIdEdits.cs:198`) re-validates *all* machines, so once a world holds any stale issue, every later live edit is refused. Diff it against the issues present before the edit.
- **L7. Text writer.** `VesselIdText.Write` (and the Typed writer) omit `ProxyKindMaps`, so `CheckUntouched` cannot detect mutation of a caller's map. This was already true before M3b.

## Verified clean

- **Single mouth:** one per ordered owner, scanned from `_orot`. `_orot` is unchanged when everything is `HeadBlocked`, and advances on a non-empty offer even when `acc == 0`. `_krot` is untouched for ordered cells.
- **Arrival order:** arrivals are appended in exact `_irot` `acceptOrder`, after removals, and room is taken from the start-of-tick `n0`.
- **Erasure:** Rule B erasure into Bag, `*` and coarsened seams is correct. A bijection keeps the ID and maps the kind through `DstKindOf`. Exterior supply gives `Id = 0`.
- **Exits:** `o<c>` vs `q<c>` (`VesselIdRuntime.cs:1080-1135`) matches plan invariant 3.
- **Cost:** `Cost == 1` is enforced on ordered endpoints, including foreign pipes through a proxy (`VesselIdModel.cs:204-216`).
- **Body key:** disciplines appear in `CellColor` and Structure. Renaming is by first occurrence in `(nc, slot)` order, keeping `0`. Goal handles enter the full key, so ties are broken jointly. Kind symmetry is identity-only when a Bag cell sends a multi-kind pipe.
- **Hygiene:** there is no `Math.`, no float types, no `.Lens`/`.Assumption` and no refusal-text parsing in `Identity/`. `VesselIdClause` derives from neither `VesselGoalClause` nor `VesselTypedClause`.

## Priority fixes

**C1, H1 and H2 can produce false-safe certificates**, so add these regression tests first:
1. Body and driver ID collision in a coat check.
2. Two drivers that both seed the same ID.
3. A forbidden delivery into a Bag cell.

Then fix **H3** (scope for @0 edits) and **H4** (the planner step budget) before any K3-style claims are made.
