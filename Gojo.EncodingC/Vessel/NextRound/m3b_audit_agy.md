# Milestone 3b (`W-identity`) Peer Code Audit — Agy

Audited all 13 files under `Gojo.EncodingC/Vessel/Identity/` and all 4 `VesselM3b*Tests.cs` suites against `m3b_unified_plan.md` and Core `Gojo.Encoding/Core/Vessel/`. Static hygiene (`Typed/` untouched, zero floats/`Math.`, zero `.Lens`/`.Assumption`, zero English domain literals, zero `VesselGoalClause`/`VesselTypedClause` subclassing) passes cleanly; below are the concrete bugs and test gaps found.

---

## Critical (C)

### C1. `@0` edits run with `liveWorld = null`, bypassing all cross-machine safety validation
- **File & Line:** `Identity/VesselIdPressure.cs:130`, `Identity/VesselIdEdits.cs:149-231`
- **Concrete Failure Scenario:** `VesselIdPressure.Record` applies `@0` edits via `Apply(0, null)` (`:130`). Inside `VesselIdEdits.TryApply`, `world == null` collapses `allMachines` to `[im]` (`:149`) and skips the entire `if (!newEp.Formal && world is not null)` guard (`:157-180`):
  1. `@0: plug c1 0.0` deletes `ProxyKindMaps[1]` (`:156`), skips `newEp.Peer == myIdx`, skips `CheckLiveTakerContention`, skips `KindCount` mismatch checks, skips cross-machine `CheckBijectionCycles`, and skips cross-machine `CompilePipeDirection`.
  2. `@0: cost 0 2` or `@0: add 0-1 1 2:1` where an endpoint is a bound proxy pointing to another machine's `Fifo`/`Lifo` cell evaluates `IsOrderedEndpoint([im], 0, end) == false`, returning `true` instead of `EditRefused` (shifting the failure into `VesselIdWorld.Resolve()` without setting `RefusedEditIndex` / `RefusedStep`).
- **Recommended Fix:** Pass `IReadOnlyList<VesselIdMachine> allMachines` (the full `copy` list) and `machineIndex` into `VesselIdEdits.TryApply` separately from `VesselIdWorld? liveWorld`, so all cross-machine checks (`plug`, `CheckLiveTakerContention`, `ValidateWorld`, `CheckBijectionCycles`, `CompilePipeDirection`) execute at `@0` as well as `@t > 0` (leaving `liveWorld != null` solely for `Reresolve`/`SampleSocket`/`RefreshMark`).

### C2. `VesselIdHarness` misclassifies `IdentitySwap` across swapped seams/proxies and collides on multi-part parcel ID rebasing
- **File & Line:** `Identity/VesselIdHarness.cs:94-97, 104-108, 211-239, 271-291`
- **Concrete Failure Scenario:**
  1. **Swapped-seam & proxy bugs in `IsWitnessedIdentitySwap` (`:211-239`):**
     - Line `:221` indexes `IdSnapshots[t].States[pa.Machine].Parcels[pa.Cell]` directly without resolving proxies (`ResolvedProxyOwners`) or bounds-checking `pa.Cell`. On a bound proxy cell, `Parcels[pa.Cell]` is always `[]` (false negative); on an out-of-range cell, it throws `IndexOutOfRangeException`.
     - Lines `:108, :217, :222, :227, :236` compare the parcel's destination/cell local `Kind` against `initialKindOfId[id]`, which is stored in the parcel's **origin machine's** local kind coordinate. Across a swapped bijection seam `[1, 0]` (like K4), parcel `1` starts as `#0` on `M0` (`initialKindOfId[1] = 0`) and arrives on `M1` as `#1`; a counterfeit `#1` delivered to `M1` fails `1 == 0`, misclassifying `IdentitySwap` as `ProtectedDeviation`.
     - Lines `:230-236` ignore `pd.CounterpartOwners` and `pd.PipeOwners`, allowing an unrelated counterpart's transfer to trigger a false `IdentitySwap`.
  2. **Multi-driver ID collision (`:94-97`):** Flattening all `idMaps[1 + di]` into one `driverParcelLookup` overwrites collisions whenever two drivers both seed parcel `1`.
  3. **Protected clause ID mis-rebasing (`:273-289`):** `MapForMachine(pa.Machine, pa.ParcelId)` looks up the parcel ID in the **observation** machine's map, not the **seed owner's** map. If Body (`m=0`) and Driver (`m=1`) both seed parcel `1` (rebased to `1` and `2`), a protected clause observing Driver's parcel `1` inside Body's cell `(0, c0)` silently remaps to Body's parcel `1`.
- **Recommended Fix:** Resolve bound proxies and check bounds in `IsWitnessedIdentitySwap`; compare kind in the observation machine's local coordinates (mapping origin kind through the seam or reading the expected parcel's actual local kind in control/transfers) and enforce `CounterpartOwners`/`PipeOwners`. Rebase driver clauses per-driver (`idMaps[1 + driverIdx]`) and carry explicit `(SeedOwnerMachine, RawParcelId)` (or refuse ambiguous raw IDs when Body and Driver collide) for `protectedClauses`.

### C3. False-safe `Met` on invalid cells/kinds and open formal proxies + wrong `EvalOrder` exit ordering
- **File & Line:** `Identity/VesselIdCertify.cs:280-324, 345-387, 389-439, 479-505`
- **Concrete Failure Scenario:**
  1. `EvalParcelDelivered` (`:345-353`) and `EvalTyped` `VesselTypedFlowTerm` (`:479-505`) never validate `Cell` bounds (`Cell >= Cap.Count`) or `ft.Kind >= KindCount`. A clause with `Expected: false` (or `MinAccepted: 0, MaxAccepted: 0`) targeting non-existent `Cell: 99` or invalid `Kind: 9` counts `0` matches and certifies **`Met`** instead of `AbsentRole` / `Unobserved`.
  2. `EvalOrder` (`:389-439`) omits `oc.Cell` bounds validation and omits an `OpenSlotSkipCount > 0` check (letting `ExpectedParcelIds: []` certify `Met` on an open formal proxy). Worse, for `Direction == BitBefore` (exit order), `:412` sorts by `u.ArrivalOrdinal` — which is the **destination** cell's `_irot` counter (`VesselIdRuntime.cs:816, 861`). When exits from `oc.Machine` (`oc.Cell == null`) go to different destinations, `ArrivalOrdinal` is incomparable and can invert exit order!
  3. `EvalParcelAt` (`:280-324`) lacks an `OpenSlotSkipCount > 0` guard when `pa.Present == false`, letting an unbound formal proxy that skipped a delivery certify `Present: false` as `Met`.
- **Recommended Fix:** Validate `Cell` and `Kind` bounds against snapshot topology (`AbsentRole`/`Unobserved`); return `Unobserved` when `trace.TypedTrace.CoreTrace.OpenSlotSkipCount > 0` on `EvalParcelAt(Present: false)` and `EvalOrder`; record a source-side `ExitOrdinal` on `VesselIdTransfer` (from `offerSeq` order) and sort `BitBefore` by `(Tick, ExitOrdinal)`.

### C4. Direct `VesselIdWorld` with `DuplicateParcelId` throws `InvalidOperationException` on `Tick()`
- **File & Line:** `Identity/VesselIdRuntime.cs:253-265, 910-924`, `Identity/VesselIdModel.cs:190-202`
- **Concrete Failure Scenario:** Construct `M0` (`C 4 F [1] / C 4 F [] / P 0-1 1`) and `M1` (`C 4 F [1]`), or a single machine `C 4 F [1, 1]`, and call `var w = new VesselIdWorld(...); w.Init(); w.Tick();`. In `Resolve()`, `ValidateWorld` only flags the second occurrence (`M1`), leaving `M0` unquarantined; worse, even if all pipes are skipped, Step 5 (`:921`) runs `liveAfter.TryAdd(pr.Id, Cells[g])` over unmoved cells and **crashes with `InvalidOperationException`** ("Bridge (I-b) no-cloning violated") instead of returning structured refusals as data.
- **Recommended Fix:** Quarantine all machines when `IdRefusals` contains `DuplicateParcelId` (or skip all pipes in `Resolve()`), and bypass the Step 5 bridge throw (or no-op `Tick()`) whenever `IdRefusals.Count > 0` from `Resolve()`.

---

## High (H)

### H1. Live `retarget` bypasses `CheckLiveTakerContention`; live `cell <peer>.<lane>` skips `ProxyKindMaps`
- **File & Line:** `Identity/VesselIdEdits.cs:153-195`
- **Concrete Failure Scenario:** Machine `M1` has an idle bound proxy `c2 -> M0.0` (no pipe touches `c2`), while `M2` already takes `M0.0`. Applying live edit `retarget 0 0-2` on `M1` bypasses both `op == "plug"` (`:153`) and `op is "add" or "spare"` (`:182`), so `CheckLiveTakerContention` never runs; `TryApply` returns `true` and introduces a contested second taker. Likewise, `cell 1.0` appends a bound proxy without setting `ProxyKindMaps` or checking `KindCount` compatibility.
- **Recommended Fix:** Extend `:182` to check `CheckLiveTakerContention` on `retarget` endpoints (`m.Pipes[pk].A`, `m.Pipes[pk].B`), and run the proxy kind-map / peer checks on `cell <peer>.<lane>` appends.

### H2. All-Bag delegation drops `UnitTransfers`, diverging from `forceGeneral: true`
- **File & Line:** `Identity/VesselIdPressure.cs:57-73`
- **Concrete Failure Scenario:** On any all-Bag scene (`M / C 4 2 / C 4 0 / P 0-1 1`), `VesselIdPressure.Record(..., forceGeneral: false)` delegates to `VesselTypedPressure.Record` and returns `UnitTransfers = []` (`:71`), whereas `forceGeneral: true` populates `UnitTransfers` with anonymous `(0 -> 0)` unit transfers. A `VesselIdOrderClause(0, 1, [0, 0], BitAfter, ..., ExactSequence: true)` therefore certifies `Met` with `forceGeneral: true` and `Unmet` with `forceGeneral: false`.
- **Recommended Fix:** Expand `tt.TypedTransfers` into unit-level anonymous `(SrcParcelId: 0, DstParcelId: 0)` `VesselIdTransfer` records in the delegation path (preserving per-tick, per-destination arrival ordinals), or bypass delegation when `UnitTransfers` are needed.

### H3. `VesselIdBodyKey` implicit `ProxyKindMaps` breaks kind-symmetry soundness & unseen goal IDs collide
- **File & Line:** `Identity/VesselIdBodyKey.cs:205-215, 353-360`
- **Concrete Failure Scenario:**
  1. If a `K = 2` ordered machine has a bound proxy `P0.0` with no explicit `tm.ProxyKindMaps` entry (implicit identity `[0, 1]`), `:208` omits the map from serialization. Under `kPerm = [1, 0]`, local kinds swap while the implicit proxy map is never serialized as `[1, 0]`, making behaviorally distinct machines share a `Structure` and `State` key.
  2. In `ComputeWithBindings` (`:356`), every unseen positive goal ID maps to `-1`, collapsing `[90, 91]` (two distinct unseen handles) with `[90, 90]` (repeated handle).
- **Recommended Fix:** For any bound non-formal proxy (`!ep.Formal`), default `pmap` to `Enumerable.Range(0, kCount)` when absent from `tm.ProxyKindMaps` and always serialize the remapped map; map unseen positive goal IDs sequentially to distinct negative tokens `-1, -2, ...` via a second map.

### H4. `VesselIdDiscovery` hardcodes `kind: 0`, hides meter exhaustion as `Consistent = true`, and self-competes in same-port `ProbeHeadBlocking`
- **File & Line:** `Identity/VesselIdDiscovery.cs:163, 192, 242, 257`
- **Concrete Failure Scenario:**
  1. `ProbeOrderPair` (`:163`) hardcodes `kind: 0` in `ShortestDistance` and `[1#0, 2#0]`, completely missing any `K = 2` ordered filter whose path admits only `#1`.
  2. When `meter.TryReserve` fails (`:192, :257`), `ExtractAtoms` silently returns a truncated/empty atom set with no `MeterExhausted` flag. In `Induce`, if the meter exhausts before a negative trial, that negative trial yields `{}` and `Induce` returns **`Consistent = true`** with a false-safe contract.
  3. In `ProbeHeadBlocking` (`:242`) with `samePort == true`, both driver pipes `P 0-2 1` and `P 2-1 1` are active from tick 1 on the same proxy `c2`; the driver's own unselective `P 2-1 1` pulls `1#blockK` back out of the body, masking `HeadBlocked`.
- **Recommended Fix:** Probe the first reachable kind `0..kCount-1` in `ProbeOrderPair`; return `MeterExhausted` from `ExtractAtoms`/`Induce` and force `Consistent = false` when exhausted; in same-port `ProbeHeadBlocking`, keep the drain pipe inactive (`P~ 2-1 1`) during the head-block window.

### H5. `VesselIdPlanner` misses post-`t=0` burials, secondary active extract pipes, `OrderClause` protected IDs, and `*` staging spares
- **File & Line:** `Identity/VesselIdPlanner.cs:169, 195, 237-247, 346-354`
- **Concrete Failure Scenario:**
  1. Line `:169` only locates `tid` in `trace.IdSnapshots[0]`, missing any parcel that arrives and gets buried at `t >= 1`.
  2. Family 2a (`:237-246`) only retargets `FirstOrDefault` active `oc -> targetC` pipe, leaving any second active pipe to contaminate `targetC`.
  3. `CollectProtectedParcelIds` (`:346-354`) omits `VesselIdOrderClause.ExpectedParcelIds`, allowing order-tracked blockers to be dumped into erasing `Bag`/`*` cells.
  4. Family 1 (`:195`) calls `HasRoom(im, p.B, depth)` which returns `false` for exterior `*` cells (`Cap[p.B] is null`), preventing spare drains to `*` even when `!blockersProtected`. Also optional blocker restore (`m3b_unified_plan.md:16`) is unimplemented.
- **Recommended Fix:** Locate `tid` in the last complete snapshot if unburied at `t = 0`; cut/close all other active `oc -> targetC` pipes in Family 2a; include `VesselIdOrderClause.ExpectedParcelIds` in `CollectProtectedParcelIds`; accept `Cap[p.B] is null` in Family 1 when `!blockersProtected`; emit optional `@(switchTick+1)` restore when a blocker is protected at `oc`.

### H6. `VesselIdText.Write` serializes `p.Spare` instead of `p.Active`, breaking round-trip & weakening `CallerUntouched`
- **File & Line:** `Identity/VesselIdText.cs:217`, `Identity/VesselIdHarness.cs:50, 208`
- **Concrete Failure Scenario:** `VesselIdText.Write` (`:217`) emits `p.Spare ? "P~ " : "P "` instead of Core's `p.Active ? "P " : "P~ "` (`VesselText.cs:277-279`). A cut pipe (`Spare = false, Active = false`) writes as active `"P "`, and a recruited spare (`Spare = true, Active = true`) writes as inactive `"P~ "`. Consequently, `CallerUntouched` checks based on `VesselIdText.Write` cannot detect `p.Active` mutations on caller machines; `VesselIdHarness` also omits `body.State` and `slice.Drivers` immutability checks.
- **Recommended Fix:** Match `VesselText.cs:277-290` (`var runs = p.Active; sb.Append(runs ? "P " : "P~ ")`, writing `^Recruit` only when `!runs && p.Spare`), and check `body.State` + `slice.Drivers` in `VesselIdHarness`.

---

## Medium (M)

### M1. `QuantumWorkCapped` commits partial offers and emits spurious `BlockedByOrder` when `winKey` caps at `r = 0`
- **File & Line:** `Identity/VesselIdRuntime.cs:560-564, 625-629, 700-723`
- **Concrete Failure Scenario:** Hitting `MaxQuantumWorkPerTick` breaks only the current cell's inner loop, leaving subsequent phases (`Accept`, `Move`, rotor advances) to execute on half-offered state. If an ordered cell's `winKey` caps at `r = 0` (`seq.Count == 0`), `:716-723` still emits `BlockedByOrder` for all other `matchingPipes` despite zero units being offered.
- **Recommended Fix:** Guard `:716` with `if (seq.Count > 0)` (and ideally abort the tick transaction atomically on `quantumWorkCapped`, restoring rotors/recruits per `m3b_unified_plan.md`).

### M2. `VesselIdText.TryParseParcelList` silently accepts empty comma items (`[1,,2]`, `[1,]`)
- **File & Line:** `Identity/VesselIdText.cs:140-144`
- **Concrete Failure Scenario:** `inner.Split(',', StringSplitOptions.RemoveEmptyEntries)` strips empty tokens before `:144` can reject them, silently accepting malformed `[1,,2]` or `[,1,]`.
- **Recommended Fix:** Change `:140` to `inner.Split(',')` so empty items fail cleanly with `InvalidParcelList`.

### M3. `OrderHeld` pipes still emit Core `ShortAtSource`
- **File & Line:** `Identity/VesselIdPressure.cs:309, 395`
- **Concrete Failure Scenario:** When a `Width = 2` selective `#0` pipe pops `1#0` from `Fifo [1#0, 2#1]` and stops at `2#1`, `VesselIdRuntime` emits `OrderHeld` with `D[k] = 1`. Because `:309` only filters `HeadBlocked` and `BlockedByOrder`, `:395` still emits Core `ShortAtSource`, violating `HeadBlocked`/order-pressure isolation.
- **Recommended Fix:** Include `VesselIdPressureKind.OrderHeld` in `:309`.

---

## Low / Test Coverage Gaps (L)

- **L1 (`VesselM3bDiscoveryHygieneTests.cs:198-214`):** `L3a` SHA-locks all 13 `Typed/` files, but omits asserting the 18 frozen Core SHA-256 hashes (`m3b_unified_plan.md:74`). Add the 18 Core SHA-256 assertions (or delegate to the Core lock helper).
- **L2 (`VesselM3bParityTests.cs:213-230`):** `I3` comment claims *"100 random Bag-only components"*, but only tests 1 hardcoded 2-machine pair. Add the 100-seed randomized loop.
- **L3 (`VesselM3bKernelTests.cs:230-241`):** `J5` comment claims exterior `0#1` *"physically head-blocks tracked parcel 5#0"*, but appends `0#1` to the back of `Fifo [5#0]` with no outgoing pipe — never triggering `HeadBlocked`. Use `C 4 L [5#0]` + `P 1-2 1 #0` and assert `HeadBlocked` with `BlockingParcelId == 0`.
