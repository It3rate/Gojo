# Core VESSEL-4 (`V 4`) Promotion — Adversarial Peer Code Audit (Agy)

Audit scope: live promoted Core `V 4` (`Gojo.Encoding/Core/Vessel/`), unified `Plan/` (`Gojo.EncodingC/Vessel/Plan/`), and unified `Nouns/` (`Gojo.EncodingC/Vessel/Nouns/`).
Verdict: **HOLD SHA-256 LOCK** — fix the **3 Critical** and **8 High** bugs below (especially the Core `fill` crash on ordered cells, partial-stitch breakage on multi-proxy V4 machines, `TryEdit` kind-map drop, `VesselCollapse` Rule A regression, and `VesselRuntimeV4` `D[k]`/`Validate` gaps) before locking Core `V 4` hashes.

---

## Critical Findings

### C1. `fill` on ordered (`F`/`L`) cells corrupts live `State.Parcels` and crashes `TickGeneral` with `InvalidOperationException`
- **Location:** `Gojo.Encoding/Core/Vessel/VesselEdits.cs:540-606` (specifically `576-605`), triggering `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:995, 1005-1006`
- **Defect:** `case "fill":` updates `m.InitialN[i]`, `m.InitialVec[i]`, `m.State.N[i]`, and `m.State.Vec[i]`, but never checks `m.GetDiscipline(i) != VesselCellDiscipline.Bag` and never updates `m.InitialParcels[i]` or `m.State.Parcels[i]`. At `@t > 0`, `m.Validate()` only checks `InitialParcels[i]` against `InitialN[i]`, so whenever the requested fill count equals `InitialParcels[i].Count`, `TryApply` succeeds with a desynchronized `State.N` / `State.Vec` vs. `State.Parcels`.
- **Reproducer:**
  1. `M` with `C 2 F [1]`, `C 2 F []`, `P 0-1 1`.
  2. Tick 1 moves parcel `1` from `c0` to `c1` (`State.N = [0, 1]`, `State.Parcels = [[], [1]]`; `InitialN = [1, 0]`, `InitialParcels = [[1], []]`).
  3. At tick 2, apply `fill 0 1` (the exact probe used by `VesselHarness.ProbeRecoveryPersistence` at `VesselHarness.cs:369`) or `fill 1 0`.
  4. `TryApply` passes `m.Validate()` (`InitialN[0] == 1 == InitialParcels[0].Count`), leaving `State.N[0] = 1` with `State.Parcels[0] = []` (or `State.N[1] = 0` with `State.Parcels[1] = [1]`).
  5. Tick 2 executes `TickGeneral` → throws unhandled `InvalidOperationException("Bridge (I-a) violated at cell 0: queue count 0 != total 1")` (and on `fill 1 0`, drives `n1Vec` negative).
- **Fix:** Refuse `fill` on non-`Bag` cells with `VesselStructuralRefusalKind.InvalidDiscipline` (or add parcel-list fill syntax that updates and rolls back both `State.Parcels` and `InitialParcels`).

### C2. Partial / multi-stage stitching fails for every `V 4` machine with `> 1` formal proxy port
- **Location:** `Gojo.Encoding/Core/Vessel/VesselStitch.cs:301-320` + `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:499, 513-516`
- **Defect:** `VesselStitch.Stitch` calls `VesselWorld.CompilePipeDirection(composed, mi, pk, ...)` on **every** pipe of `composed` without skipping pipes touching still-formal (`?`) proxies. `CompilePipeDirection`'s `ResolveEnd` returns `false` when `ep.Formal == true`, causing lines `513-516` to emit `VesselStructuralRefusalKind.InvalidKindMap`. (Contrast with `VesselEdits.cs:265-267` and `VesselWorld.Resolve` at `VesselRuntime.cs:729-733`, which both skip formal-proxy pipes.)
- **Reproducer:**
  1. `M0`: `M #2`, `C 2 1,1`, `C ?`, `C ?`, `P 0-1 1 #0`, `P 0-2 1 #1`. `M1`: `M #2`, `C 2 0,0`, `O c0`.
  2. Bind only `c1` in stage 1: `VesselStitch.Stitch([M0, M1], [new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0)])` (or run `VesselAssemble.TryEdit(asm, 0, "plug c1 1.0")`).
  3. Refused with `InvalidKindMap` on `M0` pipe `1` (`P 0-2`) solely because `c2` is still `?`.
- **Fix:** In `VesselStitch.cs:306-319`, skip `CompilePipeDirection` for pipes where `cm.Proxy.TryGetValue(p.A, out var epa) && epa.Formal` or `cm.Proxy.TryGetValue(p.B, out var epb) && epb.Formal`.

### C3. `VesselAssemble.TryEdit` drops `ProxyKindMaps` and live `plug`/`cell` cannot bind explicit `KindMap` or `CollapseToBulk`
- **Location:** `Gojo.Encoding/Core/Vessel/VesselAssembly.cs:302-309`; `Gojo.Encoding/Core/Vessel/VesselEdits.cs:168-205, 472-476, 695-720`
- **Defect:**
  1. `VesselAssemble.TryEdit` (`VesselAssembly.cs:306`) constructs `new VesselBinding(machine, VesselSlotKind.Proxy, cell, ep.Peer, ep.Lane)` with `KindMap: null`, never extracting `edited.ProxyKindMaps[cell]` (leaving it stale on `edited` while resetting `edited.Proxy[cell] = VesselEndpoint.Unbound`).
  2. `VesselEdits.ValidateBoundProxyCell` (`VesselEdits.cs:178`) unconditionally passes `rawMap: null` to `VesselStitch.TryClassifyKindMap`, which always refuses `CollapseToBulk` (`K >= 2 -> K = 1`, `VesselStitch.cs:62`) and cannot bind non-identity bijections `[1,0]`; `plug` and `cell` edits do not accept optional `[k0,...]` tokens.
- **Reproducer:** `M0` (`M #2`, `C 2 1,1`, `C ?`, `P 0-1 1`), `M1` (`M`, `C 2 0`, `O c0`). Live `plug c1 1.0` fails with `InvalidKindMap`; `plug c1 1.0 [0,0]` fails syntax; and `VesselAssemble.TryEdit` would strip any `ProxyKindMaps[1]` before calling `VesselStitch.Stitch`.
- **Fix:** Allow optional `[k0,...]` kind-map syntax on `plug c<i> <m>.<lane> [map]` and `cell <m>.<lane> [map]`, validate via `TryClassifyKindMap`, and forward `edited.ProxyKindMaps` into `VesselBinding.KindMap` in `VesselAssembly.cs:306` (removing the entry from `edited.ProxyKindMaps` before `Stitch`).

---

## High Findings

### H1. `VesselCollapse.Analyze` (Rule A) misses proxy exterior `*`, `Cost > 1`, `KindCycleConflict`, and invalid V4 worlds
- **Location:** `Gojo.Encoding/Core/Vessel/VesselCollapse.cs:72-112`
- **Defect:**
  1. Lines `96-98` only check local `m.Cap[p.A] is null || m.Cap[p.B] is null`, missing exterior `*` cells reached through bound proxies.
  2. `Analyze` never checks `VesselMachine.ValidateWorld(machines)`, `VesselStitch.CheckBijectionCycles(machines)`, `p.Cost != 1` on `K >= 2`, or `CompilePipeDirection`.
- **Reproducer:** `M0` (`M #2`, `C 2 0,0`, `C 1.0`, `P 1-0 1`) + `M1` (`M #2`, `C *`, `O c0`). `M0`'s unmasked pipe pulling from `M1`'s exterior `*` is refused as `AmbiguousExteriorSupply` on `K=2` (0 flow), whereas on `K=1` it flows freely. Yet `VesselCollapse.Analyze([M0, M1])` returns `CanCollapseToK1 == true`. Similarly, `M #2`, `P 0-1 1 /2` (`UnsupportedTypedCost`) or a `KindCycleConflict` 3-machine cycle returns `CanCollapseToK1 == true` and `CanCollapseToTyped == true`.
- **Fix:** Resolve proxy targets when checking exterior `*` endpoints, require `ValidateWorld`, `CheckBijectionCycles`, and pipe compilation to be refusal-free (or set `canTyped = canK1 = false` on any component containing structural refusals / non-unit typed cost).

### H2. `TickGeneral` emits spurious source deficit `D[k]` and `ShortAtSource` on exterior `*` sources when `QuantumWorkCapped`
- **Location:** `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:1119` (compare V3 `Gojo.Encoding/Core/Vessel/VesselRuntime.cs:1077`)
- **Defect:** V3 sets `nst.D[k] = hasMove && CapOf(mv.Src) is not null ? m.Pipes[k].Width - o : 0;`, whereas V4 sets `d[k] = p.Width - o;` unconditionally.
- **Reproducer:** `M #2`, `C *`, `C 5000 0,0`, `P 0-1 5000 #0`. At tick 1, `MaxQuantumWorkPerTick` caps offers at `o = 4096 < 5000`. Line `1119` sets `D[0] = 904` on an infinite `*` exterior source, causing `VesselPressureRead` to emit a false `ShortAtSource` event.
- **Fix:** Change line `1119` to `d[k] = CapOf(mv.Dir.SrcGid) is not null ? p.Width - o : 0;`.

### H3. `QuantumWorkCapped` commits a half-offered partial tick and mutates rotors in direct `VesselWorld.Tick()`
- **Location:** `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:660-663, 724-728, 791-795`
- **Defect:** Hitting `MaxQuantumWorkPerTick` (`4096`) only `break`s out of the current cell's offer loop, leaves subsequent cells with 0 offers, and still runs Accept, Move, Judge, Gather, and rotor updates on a half-offered tick. While `VesselCertify` and `VesselProject.Record` flag `QuantumWorkCapped`, direct Core callers (`VesselWorld.Tick()`) silently observe a mutated, unfair partial-tick state.
- **Reproducer:** Two independent cells `c0` (`P 0-1 5000 #0`) and `c2` (`P 2-3 10 #0`) in one `M #2` machine. `c0` exhausts the 4096 cap; `c2` gets 0 offers and `c0` moves 4096 units with mutated `_orot`/`_krot`/`_irot`.
- **Fix:** Either abort/no-op the tick cleanly before committing moves and rotors when `quantumWorkCapped` trips (setting `LastTick.QuantumWorkCapped = true`), or explicitly document and guard partial-tick semantics at `VesselWorld.Tick()`.

### H4. Read-only observer proxies with invalid `ProxyKindMaps` pass `ValidateWorld`, `CheckBijectionCycles`, and `VesselStitch` silently
- **Location:** `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs:55-222`; `Gojo.Encoding/Core/Vessel/VesselStitch.cs:148, 297-328`
- **Defect:** `VesselMachine.Validate` validates `CellDisciplines`, `InitialParcels`, and `InitialVec`, but **never validates `ProxyKindMaps`** (keys, proxy membership, map length, or `TryClassifyKindMap`). `CheckBijectionCycles` (`VesselStitch.cs:148`) silently executes `continue` when `!TryClassifyKindMap(...)`, and `ResolveV4Additions` only calls `CompilePipeDirection` on pipes.
- **Reproducer:** `M0` (`M #2`, `C 1.0 [0,0]`, `L n0#0 1`, no pipes) + `M1` (`M #2`, `C 2 1,1`, `O c0`), or a machine with stray `ProxyKindMaps[0] = [99, -1]` on a non-proxy or formal proxy cell. `ValidateWorld` returns `[]`, `VesselWorld` records zero `StructuralRefusals`, and `CountKind` silently returns `null`.
- **Fix:** Validate `ProxyKindMaps` keys (must be bound proxy cells) in `Validate`, and validate `TryClassifyKindMap(m.KindCount, peer.KindCount, pm, ...)` for every bound proxy (including read-only observers) in `ValidateWorld` and `VesselStitch.Stitch`.

### H5. `VesselBinder` disables all M1/M2 rewire emitters under `VesselRegime.Staged` AND miscomputes `newStageIdx` in `EmitBuriedParcel`
- **Location:** `Gojo.EncodingC/Vessel/Plan/VesselBinder.cs:478, 515, 543, 660, 691, 775, 803, 866, 948` and `1296-1302, 1367`
- **Defect:**
  1. `VesselSkeletons.IsAllowedInRegime` (`VesselSkeletons.cs:112`) and `VesselRegime.Staged` (`VesselSkeletons.cs:22`) define `Staged` as allowing `Actuate + Rewire` at ticks `>= 0`. Yet every rewire emitter (`EmitPipeEnable` ungate, `EmitPipeDisable` retarget/condition, `EmitPipeCondition`, `EmitCellInflow`, `EmitCellOutflow`, `EmitFlowOrigin`, `EmitFlowAgency`) checks `regime == VesselRegime.Repair` / `regime != VesselRegime.Repair`, silently skipping all rewires under `Staged`.
  2. In `EmitBuriedParcel` (`:1367`), `newStageIdx = m.Pipes.Count + probeAddedBeforeStage` uses `m` from `ApplyZeroSteps` (`VesselPlanner.cs:451`), which only applies `@0` path steps and omits any `@t > 0` `add`/`spare` steps already accumulated in `entry.Path` (`0 < t <= stageTick`). On multi-step `Staged` plans (e.g., chaining two `S12:stage-add` bindings), `cut {newStageIdx}` cuts an earlier pipe instead of the newly added staging pipe.
- **Reproducer:**
  1. Any `VesselRegime.Staged` goal requiring both buried-parcel staging and a gate removal (`ungate`) or cross-machine route returns `NoLegalAction`.
  2. A 2-step `Staged` plan where step 1 adds a pipe at `@1` on machine `0` and step 2 runs `EmitBuriedParcel` at `stageTick = 2` on machine `0` emits `cut {m.Pipes.Count}` (index off by the `@1` pipe added in step 1).
- **Fix:** Replace `regime == VesselRegime.Repair` / `regime != VesselRegime.Repair` with `regime != VesselRegime.Live` in those emitters, and add `entry.Path.Steps.Count(e => e.MachineIndex == om && e.AtTick > 0 && e.AtTick <= stageTick && isAddOrSpare(e.Edit))` into `newStageIdx`.

### H6. `VesselCertify.EvaluateFlow` violates `CollapseToBulk` non-invertibility on proxy cells with `Kind != null`
- **Location:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:979-993`
- **Defect:** When `VesselFlowTerm` queries a `CollapseToBulk` proxy cell (`K >= 2 -> K = 1`, `ProxyKindMaps[ci] = [0, 0]`) with `ft.Kind = 0`, lines `981-986` map `targetKind = kmap[0] = 0` and match `pressure.TypedTransfers` on the `K=1` peer (`DstLocalKind == 0`), counting kind-`#1` transfers as kind-`#0` transfers! (Contrast with `VesselWorld.CountKind` at `VesselRuntimeV4.cs:376-377`, which refuses to invert `CollapseToBulk`.)
- **Reproducer:** `M0` (`M #2`, `C 2 0,1`, `C 1.0 [0,0]`, `P 0-1 1 #1`), `M1` (`M`, `C 2 0`, `O c0`). Only kind `#1` moves into `M0.c1` (`M1.c0`), yet `VesselFlowTerm(Machine: 0, Cell: 1, Direction: Bit(After), ..., MinAccepted: 1, Kind: 0)` certifies **`Met` (`ObservedAmount = 1`)**.
- **Fix:** Classify the proxy seam via `VesselStitch.TryClassifyKindMap`; if `seamKind == VesselSeamKind.CollapseToBulk` and `ft.Kind is not null`, return `VesselTermStatus.Unobserved` (or `Refused`).

### H7. `VesselDualCheck` omits `KindMap` inversion when `DriverPublishes`, drops multi-machine scene rebasing, and rejects all V4 identity clauses
- **Location:** `Gojo.EncodingC/Vessel/Nouns/VesselDualCheck.cs:339-340, 354-358, 423-466`
- **Defect:**
  1. `VesselHarness.Evaluate` (`VesselHarness.cs:162-163`) inverts `kmap` via `InvertIfBijection` when `slot.DriverPublishes == true`, whereas `VesselDualCheck.BuildComposedForRevision` (`:355`) passes `KindMap: kmap` uninverted. For any non-involutive bijection (`K >= 3`, e.g., 3-cycle `[1,2,0]` whose inverse is `[2,0,1]`), `BuildComposedForRevision` constructs a different `ProxyKindMaps` than the harness ran, falsely failing `CanonicalRevisionEqual`.
  2. Lines `339-340` clone scene body machines without rebasing internal seams or unbinding external seams (unlike `VesselHarness.CloneAndRebaseBodyMachine`), causing `Combine` to fail on sub-ranges of multi-machine scenes.
  3. `RebaseDriverClause`, `MapClause`, and `ClausesEquivalent` (`:423-466`) omit `VesselParcelAtClause`, `VesselParcelDeliveredClause`, and `VesselOrderClause`, causing every V4 identity `CheckHarnessDual` call to report `Dual == false`.
- **Reproducer:** Run `CheckHarnessDual` on a `K=3` dual pair with `DriverPublishes = true` and `KindMap = [1, 2, 0]`, or on any identity slice with a `VesselParcelDeliveredClause` — `Dual` is falsely `false`.
- **Fix:** Invert `kmap` via `InvertIfBijection` when `slot.DriverPublishes == true`, reuse `CloneAndRebaseBodyMachine`, and add `VesselParcelAtClause` / `VesselParcelDeliveredClause` / `VesselOrderClause` handling (with parcel-ID rebasing) to `RebaseDriverClause`, `MapClause`, and `ClausesEquivalent`.

### H8. `VesselRoleInduction` silently drops atoms on `hops >= 22`, unstitched probes, and `K > 2` typed induction
- **Location:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleInduction.cs:688-689, 778-793, 985, 990-997, 1081`
- **Defect:**
  1. In `ProbeOrderPair` (`:990-995`), `openTick = hops + 3` while `safeTicks` is clamped to `VesselCertify.MaxGoalTicks` (`24`). If `hops >= 22`, `openTick >= 25 > safeTicks`, so `VesselCertify.Path` refuses with `OutOfHorizon`; `RunCertifiedProbe` returns `(null, false)` and `ExtractDisciplineAtomsWithStatus` returns `Unsupported = false` with an empty atom set instead of flagging `Unsupported = true`. Same silent empty return when `StitchWithRebase` fails (`:985, :1081`).
  2. `ExtractTypedAtoms` (`:688-689`) returns `{}` for `KindCount > 2` (even though Core V4 supports `MaxKinds = 4`), and `InduceTyped` (`:778-793`) has no `Unsupported` flag — on positive-only `K=3` trials it returns `Consistent = true` with a vacuous empty contract!
- **Reproducer:** Pass a 22-hop FIFO chain to `ExtractDisciplineAtomsWithStatus` (`Unsupported == false`, `Atoms == {}`), or pass `K=3` positive trials to `InduceTyped` (`Consistent == true`, `Required == []`, `Forbidden == []`).
- **Fix:** Propagate `Unsupported = true` whenever `openTick + 2 > VesselCertify.MaxGoalTicks` or probe stitching/certification refuses; remove the `kCount > 2` cap in `ExtractTypedAtoms` (or surface `Unsupported` on `InduceTyped`).

---

## Medium Findings

### M1. `VesselBodyKey.Compute` breaks kind-relabel invariance on multi-machine V4 `nounRef`
- **Location:** `Gojo.EncodingC/Vessel/Nouns/VesselBodyKey.cs:118-129, 807-821`
- **Defect:** For `nounRef.MachineCount >= 2`, `Compute` canonicalizes each V4 machine independently (`:123`), and `SerializeV4Canonical` (`:818`) serializes `remappedMap[newKindForOld[ok]] = pmap[ok]` using the peer machine's **un-permuted** kind index `pmap[ok]`. Relabeling kinds on internal peer `M1` (with matching update to `M0`'s `ProxyKindMaps`) preserves exact noun semantics but changes `M0`'s `Structure` key.
- **Reproducer:** 2-machine noun `[M0, M1]` with `M0` (`M #2`, `C 1.0 [0,1]`) and `M1` (`M #2`, `C 2 1,0`, `O c0`). Swapping kinds `0 <-> 1` on `M1` and updating `M0` to `C 1.0 [1,0]` changes `VesselBodyKey.Compute([M0, M1], new(0, 2)).Structure`.
- **Fix:** Either search joint kind symmetries across internal connected components of `nounRef` (within the symmetry cap, falling back to `Unique`) or fix `kPerm` consistently along internal `INT:` proxy edges.

### M2. `VesselCollateralClassifier.IsWitnessedIdentitySwap` misclassifies background-coincident removal/blocking as `IdentitySwap`
- **Location:** `Gojo.EncodingC/Vessel/Nouns/VesselCollateralClassifier.cs:368-388, 428-437`
- **Defect:** For both `VesselParcelAtClause` (`:380-385`) and `VesselParcelDeliveredClause` (`:428-436`), `IsWitnessedIdentitySwap` checks whether another same-kind parcel `p.Id != expected` arrived/crossed in `drivenTrace`, without verifying that this parcel was **absent** from the same cell/delivery in `controlTrace`.
- **Reproducer:** FIFO cell `c0` holds `[1#0]`; a background supplier delivers `2#0` into `c0` at tick 1 in both control and driven runs. The driver merely drains `1#0` out of `c0` (pure removal, no swap). Control has `[1#0, 2#0]` (`Met`); driven has `[2#0]` (`Unmet`) with a `UnitTransfer` of `2#0` into `c0` → falsely classified as `VesselBreakKind.IdentitySwap` instead of `ProtectedDeviation`.
- **Fix:** Exclude any parcel `p.Id` that already arrived at / crossed `(om, oc)` in `controlTrace` within the same window.

### M3. `VesselCertify` per-case `TryEdit` guard falsely refuses `@t > 0` path steps depending on `@t > 0` probe topology, and `EvaluateParcelAt` short-circuits `Open` under `Exists`
- **Location:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:380-393, 603, 614, 1130-1133`
- **Defect:**
  1. When `anyProbeAddsTopology` is true, `caseGuardAsm` (`:382`) only includes `@0` probe edits, not `@t > 0` probe edits; a `@3` path step targeting a pipe added by a `@2` probe is falsely refused at `:386`.
  2. `EvaluateParcelAt` (`:1130-1133`) returns `Open`/`Unobserved` immediately inside the tick loop even when `Quantifier == VesselWindowQuantifier.Exists`, preventing a later plugged tick in the window from certifying `Met` (inconsistent with `EvaluateCount` at `:817-837`).
  3. `CollectProbeCutPipes` / `UndoesProbeCut` (`:603, :614`) use `.Split(' ', ...)` instead of `.Split((char[]?)null, ...)`, so `"recruit\t0"` bypasses probe-cut protection.
- **Fix:** Replay `@t > 0` probe edits in tick order alongside the per-case guard (or guard against the live tick snapshot), defer `sawOpen`/`sawUnobserved` until after the loop for `Exists` in `EvaluateParcelAt`, and split on `(char[]?)null` in `CollectProbeCutPipes`/`UndoesProbeCut`.

### M4. `VesselProject.Record` only harvests `world.StructuralRefusals` after the tick loop
- **Location:** `Gojo.Encoding/Core/Vessel/VesselProjection.cs:186-207`
- **Defect:** Unlike `VesselPressureRead.Record` (`VesselPressure.cs:611-613`), which collects `world.StructuralRefusals` at `t = 0` and every tick, `VesselProject.Record` inspects `world.StructuralRefusals` only once after the loop (`:199`). A `t = 0` structural refusal (e.g., `AmbiguousExteriorSupply`) later cleared by a live `@1` edit (`mask 0 #0`) disappears from `trace.WorldRefusals`.
- **Fix:** Harvest `world.StructuralRefusals` before tick 1 and after each tick inside the loop.

### M5. Pure-V3 `@0` `add`/`spare`/`retarget` edits skip `CheckLiveTakerContention` when `m.World == null`
- **Location:** `Gojo.Encoding/Core/Vessel/VesselEdits.cs:439, 455` (compare `710`)
- **Defect:** `PlanPlug` (`:710`) checks `if (m.World is not null || allMachines.Count > 1)`, whereas `retarget` (`:439`) and `add`/`spare` (`:455`) only check `if (m.World is not null)`. When pure-V3 machines (`isV4Context == false`) run `@0` edits through `VesselPressureRead.Record` or `VesselProject.Record` (`m.World == null`, `allMachines = copy`), `add`/`spare`/`retarget` onto a contested proxy is not rejected by `TryApply` (instead silently deferred to runtime `Skip`).
- **Fix:** Use `if (m.World is not null || allMachines.Count > 1)` at lines `439` and `455` as well.

---

## Low / Hygiene Findings

### L1. Core parser classifies refusal kinds by substring-matching English error text
- **Location:** `Gojo.Encoding/Core/Vessel/VesselModel.cs:526, 542`
- **Defect:** `VesselParser.TryParse` inspects `why.Contains("kind mask")` and `why.Contains("kind")` on English strings returned by `VesselText.TryParsePipe` / `TryParseLandmark` to choose `InvalidKindMask` / `InvalidTypedMark`.
- **Fix:** Return `out VesselStructuralRefusalKind refusalKind` directly from `VesselText.TryParsePipe` and `VesselText.TryParseLandmark`.

### L2. `VesselText.TryParsePipe` silently overwrites duplicate `#mask` tokens
- **Location:** `Gojo.Encoding/Core/Vessel/VesselText.cs:250-258`
- **Reproducer:** `P 0-1 1 #0 #1` silently parses with `KindMask = 1 << 1` instead of refusing.
- **Fix:** Refuse if `kindMask is not null` when a second `#` token is encountered.

### L3. `VesselCertify.IsFiatAction` rejects `cell <cap> F []` / `L []` discipline tokens (and accepts negative integer init)
- **Location:** `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs:72, 90`
- **Defect:** Line `72` checks lowercase `"bag" or "fifo" or "lifo"` rather than V4's canonical `"B" or "F" or "L"`, and line `90` checks `init > 0` instead of `init != 0` (leaving negative ints to downstream refusal).
- **Fix:** Accept `"B" or "F" or "L"` (if/when `VesselEdits` supports ordered `cell` creation) and change `init > 0` to `init != 0`.

---

## Hygiene & Architecture Checks (Passed)
- **Numeric purity:** No `float`, `double`, `decimal`, or `System.Math` introduced in `Core/Vessel/`, `Plan/`, or `Nouns/`.
- **V3 backward compatibility:** `IsPlainV3`, `VesselText.Write`, `WorldRevisionOf`, `VesselMachine.Clone`, `Reresolve` (`_orot`/`_irot`/`_krot` preservation), and `FreshState` preserve V3 fast-path parity cleanly.
- **Sole-judge & cleanup gate:** `Gojo.EncodingC/Vessel/Typed/` and `Identity/` are removed; `VesselRoleInduction.RunCertifiedProbe` routes all behavioral probes through `VesselCertify.Path`; no `.Lens`/`.Assumption` reads in logic.
