# Milestone 3a Arena — Peer Code Audit (Agy)

Audited M3a-0 (`Nouns/VesselDualCheck.cs`), M3a-1 (`Typed/VesselTyped{Model,Text,Stitch,Runtime,Edits,Pressure,Diff}.cs`), M3a-2 (`Typed/VesselTyped{Collapse,Certify,Planner,BodyKey,Harness,RoleInduction}.cs`), and `VesselM3a*Tests.cs` against Core `Gojo.Encoding/Core/Vessel/` and `m3a_unified_plan.md`.

---

## CRITICAL Findings

### C1. `M -` orientation parsed as `-1` instead of Core's `0` + broken `Write` round-trip
- **Severity:** `CRITICAL`
- **File & Line:** `Typed/VesselTypedText.cs:54-55, 403, 461, 488` (plus `:24, 39, 150, 431` and fuzzer seeds `VesselM3aParityTests.cs:212`, `VesselM3aBulkTests.cs:93`)
- **Concrete Reproducer / Failure Mode:** Core `VESSEL-3` encodes `M -` as `Orient == 0` (`VesselModel.cs:300`) and `VesselStitch.Check` (`VesselStitch.cs:131`) rejects `Orient is not (0 or 1)`. `VesselTypedText.Parse` sets `orient = -1` for `M -` (`:55`), so **every** `M -` machine parsed by `VesselTypedText` is refused by `VesselTypedStitch.Stitch`. Conversely, `VesselTypedText.Write` checks `Orient < 0 ? "M -" : "M"` (`:403`), silently flipping every Core-lifted `Orient == 0` machine to `"M"`. Furthermore, `FormatGate` (`:488`) writes `$"{g.Ref}:{(g.Certain ? "" : "~")}..."` (`L0:~+` instead of `L0~+`), which Core `VesselText.TryParseGate` refuses (`unknown side word '~+'`); `Write` omits `mk.Edge` (`:461`) and cut-pipe `!Active` state (`:431`); and `Parse` refuses Core's `V 3` header (`:39`), defaults `ticks = 0` instead of `12` (`:24`), and appends `O` instead of replacing `Port` (`:150`).
- **Minimal Clean Fix:** Set `orient = 0` on `tok == "-"` (`:55`), write `m.Template.Orient == 0 ? "M -" : "M"` (`:403`), fix `FormatGate` to `$"{g.Ref}{(g.Certain ? ":" : "~")}{VesselWords.FormatSupport(g.Mask)}"` (`:488`), emit `mk.Edge` and `!p.Active`, accept `case "V": break;`, and fix random seeds in `VesselM3aParityTests.cs:212` and `VesselM3aBulkTests.cs:93` to `0 : 1`.

### C2. `VesselTypedBodyKey` breaks cell-relabeling invariance and collides across omitted fields
- **Severity:** `CRITICAL`
- **File & Line:** `Typed/VesselTypedBodyKey.cs:258-266, 112-217, 60-69`
- **Concrete Reproducer / Failure Mode:**
  1. `EnumerateGroupPermutations` (`:259, 265`) maps group members to `sortedSlots = grp.OrderBy(x => x)` (their **original** indices) rather than canonical sequential offsets. Take twin A (`C 3 0` at `c0`, `C 5 0` at `c1`) and cell-swapped twin B (`C 5 0` at `c0`, `C 3 0` at `c1`): `grp(c3)` gets slot `[0]` on A and `[1]` on B, yielding `C(3)(5)` vs `C(5)(3)` — **not relabel-invariant**.
  2. `SerializeCanonical` (`:112-217`) completely omits `m.Pins`, `m.Goals`, `m.Joins`, `m.Sockets`, `tm.ProxyKindMaps`, and `mk.Edge`: two machines differing in socket bindings, pins, joins, goals, proxy kind swaps (`[0,1]` vs `[1,0]`), or landmark edge produce the **exact same key**.
  3. On symmetry-cap hit (`:68`), `State` is returned raw without the `U:{Guid}` tag (so `kA.State == kB.State` despite `Unique == true`), and the cap loop (`:60`) never runs when every color group has size 1 (even if `kindSyms.Count > maxSymmetries`).
- **Minimal Clean Fix:** Assign sequential slots `offset + i` across `orderedGroups` (remapping cells into `0..cCount-1`), serialize remapped `Pins`, `Goals`, `Joins`, `Sockets`, `ProxyKindMaps`, and `mk.Edge`, check `totalCellPerms * kindSyms.Count > maxSymmetries` outside the `f >= 2` loop, and prefix both `Structure` and `State` with `U:{Guid}` on cap hit.

### C3. Live edits (`plug`, `reverse`, `retarget`, `use`, `reorient`, `cap`) bypass `W-typed` safety invariants
- **Severity:** `CRITICAL`
- **File & Line:** `Typed/VesselTypedEdits.cs:315-343, 354-388`
- **Concrete Reproducer / Failure Mode:**
  1. `default:` (`:373-388`) delegates `retarget`, `reverse`, `use`, `reorient`, and `negate` directly to `VesselEdits.TryApply` without calling `ValidateLivePipeAfterEdit`. Starting from legal `M #2 / C 4 2,0 / C * / P 0-1 1` (sinking to `*`), a live `reverse 0` or `use 0 L0` turns `c1` (`*`) into an unselective exterior supply (`AmbiguousExteriorSupply` bypass); similarly `reverse`/`use`/`retarget` onto a `CollapseToBulk` proxy bypasses `OneToManyRefused`.
  2. `plug c<cell> <peer.lane>` (`:315-343`) never runs `TryClassifyKindMap`, `CheckBijectionCycles` (`KindCycleConflict`), `OneToManyRefused` (`K=1 -> K>1`), or `ValidateLivePipeAfterEdit` on incident pipes.
  3. `cap` (`:354-372`) omits `m.Cap[ci] is null`, allowing a live `cap` to turn an exterior `*` cell into a finite cell (diverging from Core `VesselEdits`).
- **Minimal Clean Fix:** Snapshot the machine (or pipe/proxy) before mutating; in `plug c<cell>`, validate `TryClassifyKindMap`, `CheckBijectionCycles`, and `ValidateLivePipeAfterEdit` for all pipes touching `cell` (rolling back on failure); in `default:`, run `ValidateLivePipeAfterEdit` on any mutated pipe index; in `cap`, reject `m.Cap[ci] is null`.

### C4. False-safe `Reached` loopholes & unhandled crash in `VesselTypedCertify`
- **Severity:** `CRITICAL`
- **File & Line:** `Typed/VesselTypedCertify.cs:215-230, 259-264, 333-334, 438-441, 458-483`
- **Concrete Reproducer / Failure Mode:**
  1. `EvalWord` (`:474-482`): on an **unbound formal socket** (`K ?`), `sup == AllMask` (`15`). With `wc.Certain == false`, `VesselWords.Holds(AllMask, want, false)` is `true` — certifying an unobserved open socket as **`Met` (`Reached`)**! Also `:475` calls `m.Word(wc.Lane.Ref, st)` without validating `wc.Lane.Ref` bounds/kind, throwing `IndexOutOfRangeException` on out-of-range `L99`/`K99`/`G99`.
  2. `EvalFlow` (`:438-441`): lacks an `OpenSlotSkipCount > 0` check when `ft.MaxAccepted is not null` (unlike Core `VesselCertify.cs:887`), letting a world with an unbound formal proxy skip transfers and falsely certify `MaxAccepted == 0` as `Met`.
  3. Line `:259` checks `StructuralRefusals.Count > 0 || QuantumWorkCapped` but omits `trace.CoreTrace.WorldRefusalCount > 0`, letting a contested-taker / dangling-proxy world certify `Reached`.
  4. `EvalCount` (`:333`) marks **all** proxies `Unobserved` (even bound non-formal ones, unlike Core `VesselCertify`), and `InertMachines` (`:215-229`) only cuts pipes at `t == 0`, missing `@t > 0` `add`/`recruit` steps targeting an inert machine.
- **Minimal Clean Fix:** In `EvalWord`, validate `Ref` bounds (`AbsentRole`) and return `Unobserved` whenever `sup == VesselWords.AllMask || sup == 0`; in `EvalFlow`, return `Unobserved` when `ft.MaxAccepted is not null && trace.CoreTrace.OpenSlotSkipCount > 0`; at `:259`, include `trace.CoreTrace.WorldRefusalCount > 0`; resolve bound proxies in `EvalCount`; and refuse path steps targeting inert machines at any tick `t >= 0`.

### C5. `KindCycleConflict` on a direct `VesselTypedWorld` does not halt or skip cycle pipes
- **Severity:** `CRITICAL`
- **File & Line:** `Typed/VesselTypedRuntime.cs:223-226`
- **Concrete Reproducer / Failure Mode:** Construct a 3-machine twisted bijection ring (`M0->M1 [0,1]`, `M1->M2 [0,1]`, `M2->M0 [1,0]`) directly via `new VesselTypedWorld(machines)` (bypassing `VesselTypedStitch.Stitch`). `Resolve()` appends `KindCycleConflict` to `TypedRefusals` (`:224-225`), then Step 5 (`:228-270`) still compiles and executes every pipe around the ring, silently transmuting `#0` into `#1`.
- **Minimal Clean Fix:** When `cycleIssues.Count > 0`, skip all pipes in the affected machines (or refuse/skip every pipe in Step 5) so a `KindCycleConflict` world can never execute transmuting transfers.

---

## HIGH Findings

### H1. Rule A collapse analyzer misses negated exterior supplies, `Cost > 1`, and invalid seams
- **Severity:** `HIGH`
- **File & Line:** `Typed/VesselTypedCollapse.cs:107-116`
- **Concrete Reproducer / Failure Mode:** Line `:109` checks `IsExteriorEndpoint(p.A) || (p.Use is not null && IsExteriorEndpoint(p.B))`, missing `p.Neg && p.Use is null && IsExteriorEndpoint(p.B)`. On `M #2 / C 4 0,0 / C * / P 0-1 1 @!`, `VesselTypedCollapse.CanCollapseWholeWorld` returns `true`, yet `VesselTypedWorld` skips the pipe as `AmbiguousExteriorSupply` (0 moved) while `ToVessel3Base()` moves 1/tick. Same divergence occurs for `Cost > 1` on `K >= 2` (`UnsupportedTypedCost`), `CollapseToBulk` reverse pulls (`OneToManyRefused`), and `KindCycleConflict`.
- **Minimal Clean Fix:** Change `:109` to `((p.Use is not null || !p.Neg) && IsExteriorEndpoint(machines, mi, p.A)) || ((p.Use is not null || p.Neg) && IsExteriorEndpoint(machines, mi, p.B))`, and return `CanCollapseToK1: false` whenever `p.Cost != 1`, `CheckBijectionCycles` is non-empty, or `ValidateAllPipeDirections` reports any refusal on the component.

### H2. `VesselTypedHarness` leaks driver probes into inert control & omits Rupture/ExteriorLoss
- **Severity:** `HIGH`
- **File & Line:** `Typed/VesselTypedHarness.cs:106, 151-179, 185-190`
- **Concrete Reproducer / Failure Mode:**
  1. Line `:106` constructs `controlCases` with `rebasedProbe` (the **driver's** probes!), so a driver `fill` or `landmark` probe feeding a body socket (`DriverPublishes: true`) still executes during the "driver-inert control" (compare M2 `VesselHarness.cs:215-231` which strips driver probes).
  2. `Evaluate` only checks `protectedClauses` for `Breaks` — never detecting dormant `P~` recruitment (`Rupture`) or unauthorized exterior transfers (`ExteriorLoss`).
  3. `IsZeroOrMaxContaminationClause` (`:185-190`) only matches `MaxAccepted == 0` / `Max == 0`, missing bounded-contamination clauses (`MaxAccepted: 1`), and `:177-178` sets `BreakKind = ExcessFlow` when `Affordance == Resists` (overloading `BreakKind` on a non-`Breaks` verdict).
- **Minimal Clean Fix:** Pass `[]` (no driver probes) into `controlCases` (`:106`), check `ft.MaxAccepted is not null && td.Observed > ft.MaxAccepted` (likewise `cc.Max`), add `Rupture` / `ExteriorLoss` checks comparing driven vs. control traces, and keep `BreakKind == None` unless `Affordance == Breaks`.

### H3. `VesselDualCheck.CheckHarnessDual` misindexes protected clauses, checks only one direction, and drops probes
- **Severity:** `HIGH`
- **File & Line:** `Nouns/VesselDualCheck.cs:154-158, 204-239`
- **Concrete Reproducer / Failure Mode:**
  1. In M2 `VesselHarness.Evaluate`, Case 0 clauses are `[response..., originNormative..., protected...]`. Line `:205, 212` indexes `respACount + pi`, reading **normative** clauses instead of protected clauses whenever `nounA.Origin` has probe-free normative expectations (`normCount > 0`).
  2. Lines `:209-238` only verify `protectedOnBodyA ↔ sliceB.Response` and **completely ignore `protectedOnBodyB`** — passing a contradictory `protectedOnBodyB` still returns `Dual == true`!
  3. Lines `:154-158` compute `CanonicalRevision` with `edits = []`, dropping `sliceA`/`sliceB` driver probes.
- **Minimal Clean Fix:** Compute the protected clause offset as `drivenCase0.Count - protectedOnBodyA.Count` (or include `normCount`), perform the symmetric `protectedOnBodyB ↔ sliceA.Response` check (using inverse `mapBToA`), and pass rebased `Case[0].Probe` edits into `CanonicalRevision`.

### H4. `VesselTypedPlanner` uses destination kind indices on foreign `PipeMachine` masks
- **Severity:** `HIGH`
- **File & Line:** `Typed/VesselTypedPlanner.cs:204-239, 243-264, 52-60`
- **Concrete Reproducer / Failure Mode:** `ProposeContaminationFixes` (`:217-238`) uses `badKind` (`tr.DstLocalKind`, in `targetMachine`'s local coordinates) directly as a bit index on `tm = machines[tr.PipeMachine]`. Across a swapped bijection seam (`[1, 0]`, e.g., Buyer↔Seller), `tr.DstLocalKind == 1` corresponds to `PipeMachine`'s local kind `0` (`tr.SrcLocalKind` if pipe is owned by `SrcOwnerMachine`, or inverse-mapped through `ProxyKindMaps`), so `curMask & ~(1 << badKind)` masks out the **good** kind instead of the contaminant. Similarly, `ProposeDeliveryFixes` (`:254-263`) ignores foreign pipes pushing into `targetCell` via proxies, and `Plan` (`:52-60`) ignores `b.MaxRecordings` whenever `meter == null`.
- **Minimal Clean Fix:** Carry `PipeLocalKind` on `VesselTypedTransfer` (or invert `ProxyKindMaps` from `DstOwnerMachine` back to `PipeMachine`) before mutating `PipeMask[pk]`; in `ProposeDeliveryFixes`, also scan pipes on other machines whose resolved proxy targets `(targetMachine, targetCell)`; and enforce `b.MaxRecordings` against `evalCount` even when `meter == null`.

### H5. `VesselTypedDiff` ignores timed edits when projecting and ignores `WorldRefusalCount`
- **Severity:** `HIGH`
- **File & Line:** `Typed/VesselTypedDiff.cs:53-62, 81-86`
- **Concrete Reproducer / Failure Mode:** `Project` constructs its proxy-resolution `world` from un-edited `machines` (`:53-54`), never applying `@0` or `@t` `plug`/`cell` edits — so a proxy plugged at `@0` stays `Formal` (`Unobserved`) for the entire projection. `Compare` (`:81-86`) checks `TypedRefusalCount > 0` but never `before.WorldRefusalCount > 0 || after.WorldRefusalCount > 0`, letting a contested-taker world refusal compare as `Unchanged`.
- **Minimal Clean Fix:** Capture resolved proxy targets (or snapshot-time proxy resolution) during `VesselTypedPressure.Record` (or replay edits while sampling), and add `before.WorldRefusalCount > 0 || after.WorldRefusalCount > 0` to `anyUnobserved` at `:85-86`.

### H6. `VesselTypedPressure.Record` silently discards `Validate()` `initIssues` on normal completion
- **Severity:** `HIGH`
- **File & Line:** `Typed/VesselTypedPressure.cs:89-91, 454`
- **Concrete Reproducer / Failure Mode:** Construct an invalid `VesselTypedMachine` directly (e.g., `InitialVec = [3, 3]` on `Cap = 4`, or `InvalidKindCount`, or `InvalidTypedMark`) and pass it to `VesselTypedPressure.Record(machines, 2)`. Lines `:89-91` populate `initIssues`, never abort, and line `:454` returns `world.TypedRefusals.ToList()` — dropping `initIssues` completely, so `StructuralRefusals` is empty and `VesselTypedCertify` can certify `Reached` on an invalid machine!
- **Minimal Clean Fix:** Merge `initIssues` into the returned `StructuralRefusals` at `:454` (and on early refusal returns), or refuse immediately before running `world.Init()` when `initIssues.Count > 0`.

---

## MEDIUM Findings

### M1. `SharedRoomClogAtom` ignores `d.Machine` and `d.Cell` (false cross-machine/port attribution)
- **Severity:** `MEDIUM`
- **File & Line:** `Typed/VesselTypedRoleInduction.cs:100-129`
- **Concrete Reproducer / Failure Mode:** `ExtractAtoms` never checks whether a `RoomTakenByOtherKind` detail `d` occurred on the body machine (`d.Machine == 0`) or on a cell reachable from `portCells[fp]`. A clog inside the **driver** machine (or an unrelated side cell) attaches `SharedRoomClogAtom(fp, tp, pk, bk)` to **every** selective `(fp, tp)` pair on the body; conversely, an unrelated clog in `controlTrace` (`:102`) suppresses all `SharedRoomClogAtom` extraction.
- **Minimal Clean Fix:** Filter `d.Machine == bodyMachineIndex` (default `0`), verify `d.Cell` lies on a cell reachable from `portCells[fp]` for both `pk` and `bk`, and compare against `controlTrace` matched on `(d.Machine, d.Cell, bk)`.

### M2. `QuantumWorkCapped` aborts mid-cell + Step 5 per-kind conservation check is tautological
- **Severity:** `MEDIUM`
- **File & Line:** `Typed/VesselTypedRuntime.cs:609-634, 775-816`
- **Concrete Reproducer / Failure Mode:**
  1. When `quantumWork >= MaxQuantumWorkPerTick` (`4096`) triggers mid-`Offer` (`:610-628`), the loop breaks mid-cell `g`, yet Step 5 still runs `Accept` and `Move` on half-offered state; moreover, on `K == 1`, a valid Core `VESSEL-3` pipe with `Width > 4096` triggers `QuantumWorkCapped` and diverges from Core `VesselWorld` (violating `K=1` parity).
  2. Lines `:811-820` assert `n1Vec[g][k] - n0Vec[g][k] == expectCellKindDelta[g][k]`, but both `n1Vec` and `expectCellKindDelta` were incremented inside the exact same loop (`:775-782`) — making the check a tautology that cannot catch a cross-cell kind-conservation bug.
- **Minimal Clean Fix:** On `K == 1` (single kind), compute `Offer` in `O(1)` without unit-by-unit quantum iteration; on `K >= 2` cap hit, halt/refuse the tick cleanly instead of committing partial offers; and verify conservation independently by summing `n0Vec` vs `n1Vec` per bijective kind equivalence class (minus exterior & coarsening deltas).

### M3. `VesselTypedStitch.IsContestedBinding` ignores pre-existing proxies on `parts`
- **Severity:** `MEDIUM`
- **File & Line:** `Typed/VesselTypedStitch.cs:313-345`
- **Concrete Reproducer / Failure Mode:** If `parts[0]` already has a bound proxy to `parts[1]`'s exported cell `c0`, and `bindings` adds a second taker from `parts[2]` to `parts[1].0`, Core `VesselStitch.CheckTakers` refuses it, but `IsContestedBinding` only scans `bindings` (`:332-343`) and ignores `parts[mi].Template.Proxy` — misclassifying the refusal as `Structural` instead of `ContestedTaker`.
- **Minimal Clean Fix:** Scan existing bound taking proxies on `parts` alongside `bindings` (mirroring Core `VesselStitch.CheckTakers`).
