# Core V4 Promotion — Adversarial Audit (Claude)

**Scope:** the live working tree on top of `5ed075b9`:
- `Gojo.Encoding/Core/Vessel/*`
- `Gojo.EncodingC/Vessel/Plan/*`
- `Gojo.EncodingC/Vessel/Nouns/*`

**Method:** I read the code only. Nothing was run, and no source file was edited. Tick semantics used throughout: `VesselPressure.cs:190-192` applies edits at `@t` (`Apply(t)`) before `world.Tick()` for tick `t`, and edits at `@0` are applied before tick 1.

**Verdict:** there is no Critical finding. The kernel is solid.
- `TickGeneral` is robust to `Vec`/`Parcels` being `null` because `CountVec` and `ParcelsOf` fall back safely (`VesselRuntimeV4.cs:336-349`). A live `mask` edit that flips a V3 world onto the general executor therefore does not crash.
- The quantum cap is now scoped per cell (`cellEnforcesCap`, `:648-651`).
- `OrderHeld` suppresses `ShortAtSource` (`VesselPressure.cs:348`).
- `MapStrict` fixes the earlier parcel-ID rebasing collisions (`VesselHarness.cs:533-556`).
- Negative `Delivered` now counts erasing crossings (`VesselCertify.cs:1248-1250`).
- An `AbsentRole` term on a protected clause withholds Supports (`VesselCollateralClassifier.cs:85,153,444`).

The findings below are what remains.

---

## High

### H1. Buried-parcel staging switches one tick late whenever `stageTick ≥ 1` (every Live-regime plan)
- **Where:** `Plan/VesselBinder.cs:1275-1276`.
  ```
  stageTick = Live && AtTick == 0 ? 1 : AtTick
  switchTick = stageTick + depth + 1
  ```
- **Mechanism:**
  - Staging edits applied at `@s`, with `s ≥ 1`, pop the `d` blockers during ticks `s … s+d-1`.
  - The target becomes the head at the start of tick `s+d`.
  - The staging pipe is only cut at `@(s+d+1)`, so tick `s+d` pops the **target into the staging cell**.
  - The `+1` is correct only for `s = 0`. In that case `@0` also lands before tick 1, pops happen during ticks `1…d`, and switching at `@(d+1)` is right.
- **Reproducer:**
  - Use the K3b scene: `C 4 L [1,2]`, target 1 at depth 1, with an existing staging spare.
  - Call `VesselPlanner.Plan(..., VesselRegime.Live)`.
  - The binder sets `stageTick = 1` and emits `recruit stage @1` and `cut stage @3`.
  - Tick 1 moves 2 to staging. Tick 2 moves **1** to staging. Extraction opens at `@3`, after the target has already gone.
  - Certify rejects every candidate, so the result is `Found = false`. The effect is lost completeness rather than a false positive.
  - The same off-by-one hits Staged plans whenever `buried.AtTick ≥ 1`.
- **Coverage gap:** every K3 test runs `VesselRegime.Staged` from `AtTick == 0` (`VesselM3bWallBreakerTests.cs:202-336`), so the bug is invisible.
- **Fix:** `switchTick = (stageTick == 0 ? 1 : stageTick) + depth`. Add Live-regime and late-burial K3 cases.

## Medium

### M1. A redundant all-kinds mask on K=1 makes `IsPlainV3` false, but the writer drops the mask, so round-trip, revision and BodyKey all diverge
- **Where:**
  - `VesselRuntimeV4.cs:14`: `Pipes.All(p => p.KindMask is null)`.
  - `VesselText.cs:112-126`: `TryParseKindMask` stores `#0` as `1`.
  - `VesselText.cs:448`: the writer omits `km == allMask`.
- **Reproducer:** take `V 3 / T 4 / M / C 4 2 / C 4 0 / P 0-1 1 #0`.
  - `Write` emits `V 4` with no `#0`.
  - `Parse(Write(m))` is now `IsPlainV3`, so writing it again emits a `V 3` header instead of `V 4`.
  - As a result:
    1. `WorldRevisionOf(m) ≠ WorldRevisionOf(Parse(Write(m)))`, which aliases or splits evidence scopes.
    2. The run takes the general executor on one side and the scalar one on the other.
    3. `VesselBodyKey.Compute` goes through `CanonicalizeV4Machine` for `m` but through the V3 path for its round-trip (`Nouns/VesselBodyKey.cs:121-139`). Two semantically identical bodies therefore get different keys, a missed invariance.
- **Fix:** normalize `KindMask == AllKindsMask` to `null` in `TryParsePipe`, in the `mask` edit (`VesselEdits.cs:383`) and in the `VesselPipe` setter, or make `IsPlainV3` treat `KindMask == AllKindsMask` as null.

### M2. The identity-swap witness accepts arrivals that the control run also has, so it is not drive-caused
- **Where:** `Nouns/VesselCollateralClassifier.cs:380-386` for `ParcelAt`, and `:430-435` for `Delivered`.
- **Mechanism:** the witness only needs *some* other positive, same-kind parcel to arrive in the driven trace. It never checks that this arrival is absent from the control trace.
- **Reproducer:**
  - The body is a multi-slot `C 4 F [11]` locker. Internal body traffic moves coat `22#0` into it at t2 in both runs.
  - The protected clause is `ParcelAt(11, t1..4)`.
  - The driver pulls 11 out and dumps it into a Bag.
  - Control is Met and driven is Unmet, and the witness finds 22's arrival, so the classifier reports `IdentitySwap`. The correct break is `ProtectedDeviation`, with identity erasure.
- **Fix:** require a driven arrival `(tick, ownerCell, DstParcelId)` that does **not** occur in `controlTrace.UnitTransfers`. Alternatively, require the arriving parcel to come from a driver-owned seed (`SrcOwnerMachine ≥ bodyCount` at seed time).

### M3. `ParcelDelivered` and `Order` with `Cell == null` match by owner machine
- **Where:** `Plan/VesselCertify.cs:1241` and `:1330`. The same rule appears in the classifier at `:419`.
- **What goes wrong:**
  - **(a) Moves inside the machine count as deliveries.** A transfer `M1.c0 → M1.c1` satisfies "delivered into M1". With `Expected=false`, a purely internal shuffle falsely **breaks** an avoidance clause.
  - **(b) Proxy-mediated deliveries never match.** A delivery into M1's proxy cell records `DstOwnerMachine` as the *owner* machine, so "into M1" is never seen. With `Expected=false` this makes a forbidden delivery look clean, a **false-safe** result.
- **Fix:** for `Cell == null`, require that the crossing actually crosses machine M's boundary:
  - for "into", `SrcOwnerMachine ≠ M`;
  - for "out of", `DstOwnerMachine ≠ M`.
  
  Also resolve M's proxy cells to their owners for each tick, as the `Cell` branch already does. Otherwise refuse `Cell == null` (AbsentRole) when M has bound proxies.

### M4. Family-1 staging leaves other active exits from the buried cell open, and misses reversed extraction pipes
- **Where:** `Plan/VesselBinder.cs:1289-1292`, where `extractPipes` only counts `A == oc && B == dstC`, and `:1304-1336`.
- **What goes wrong:**
  - Any other active pipe `oc → c3` stays open. During staging, the single mouth (`_orot`) alternates winners, so blockers or the target can leave through `c3`.
  - An extraction written as `P dstC-oc … @!` (`Neg`) is never cut.
- **Reproducer:** add `P 0-3 1` beside the K3c scene. Some candidates now send the target to `c3` at the switch tick, and Certify fails them. That is wasted forks and possible `Found = false`.
- **Fix:**
  - At `stageTick`, cut (or restore at the switch) every active pipe whose *compiled* source is `oc`, except the staging pipe.
  - Classify extraction pipes by compiled direction, not by raw `A`/`B`.

### M5. Discovery's order probe still opens the drain on a fixed `hops + 3` schedule
- **Where:** `Nouns/VesselRoleInduction.cs:990-1012`.
- **Mechanism:** `ShortestDistanceForKind` ignores gates, spares and room. On a slow or gated path, the drain opens before both probe parcels are buffered inside the body. Each parcel is then drained as it arrives, so a Lifo body yields `[id1, id2]`, a **false `OrderPreservingAtom`**. The `entered1`/`entered2` checks only prove entry, not co-residence before the drain opened.
- **Reproducer:** the body is `C 4 * / C 4 L []` with internal pipe `P 0-1 1 ?L0:+`, gated on a counter mark that opens at t5. Port lanes are `c0` (in) and `c1` (out).
- **Fix:** run the probe in two phases:
  1. Record with no drain until both IDs sit inside a body cell, or `t` reaches the cap.
  2. Open the drain at that observed tick.
  
  If co-residence never happens, emit no atom and mark the result inconclusive.

## Low

- **L1. A Core parser derives a refusal kind from English text.** `VesselModel.cs:526` uses `why.Contains("kind mask")` and `:542` uses `why.Contains("kind")`. This is refusal-string parsing in Core, a hygiene violation, and it is fragile when messages are reworded. **Fix:** have `TryParsePipe` and `TryParseLandmark` return a structured `VesselStructuralRefusalKind`.
- **L2. `VesselMachine.Clone()` still drops `Jumps`.** `VesselRuntime.cs:35-52`, a pre-existing gap. Any snapshot or rollback path that clones a running machine loses its jump counter. `VesselEdits.Rollback` (`VesselEdits.cs:107-128`) restores from such a clone, but it doesn't assign `Jumps`, so that path happens to be safe.
- **L3. The writer drops some V4 data, so `WorldRevisionOf` can alias.**
  - A `ProxyKindMaps` entry on a *formal* proxy is dropped (`VesselText.cs:399`).
  - `ThresholdKind` on an integer-threshold mark is dropped (`:464`). `Validate` (`VesselRuntimeV4.cs:180-186`) does not reject that combination.
  - **Fix:** refuse both in `Validate`, or write them.
- **L4. A V4 key that hits the BodyKey cap is non-deterministic.** `Nouns/VesselBodyKey.cs:704` uses `Guid.NewGuid()`, while the V3 path uses a process counter (`:143`). The keys never collide, but they are not reproducible across runs. Use the same `Interlocked` counter.
- **L5. Role-induction probes are silently truncated.** `VesselRoleInduction.cs:991-992` clamps to `MaxGoalTicks`. A drain that cannot finish returns "no atom", indistinguishable from a real negative. Return inconclusive instead, as the meter path does.
- **L6. A pre-existing world issue blocks every later edit.** The edit gate runs `ValidateWorld` over **all** machines (`VesselEdits.cs:242-249`). One standing issue in any machine refuses every later live edit. Diff against the issues present before the edit.
- **L7. Minor V3 parser behaviour changes.**
  - `//` comments are now stripped, and `V 2` is accepted (`VesselModel.cs:316-330`).
  - `M <junk>` is now refused, where the old parser silently ignored it.
  
  This is harmless for the current corpus. Record it in the README as an intentional tightening.

## Verified clean (spot checks)
- **Snapshot and rollback:** `Clone`, `MachineState.Clone` and `RelabelCheck` copy or permute all sparse V4 dictionaries (`VesselRuntime.cs:41-44,1309-1312`). `Rollback` restores every V4 field.
- **@0 edit scope:** edits at @0 now pass full `scope` in Pressure, Projection, Assembly, Certify, Planner and Binder (`VesselPressure.cs:156`, `VesselProjection.cs:129`, …). The fix for my earlier H3 has landed.
- **Bridge invariants:** I-a through I-d and per-kind conservation are present and not tautological (`VesselRuntimeV4.cs:982-1077`).
- **Index ordering:** the order "path @0, then probe @0, then inert cuts" (`VesselCertify.cs:346`) is consistent with the binder's `probeAddedBeforeStage` indexing (`VesselBinder.cs:1294-1302`).
- **Hygiene:** there is no `Math`, `double`, `float`, `decimal`, `.Lens` or `.Assumption` in the V4 files or in `Plan/` and `Nouns/`.
