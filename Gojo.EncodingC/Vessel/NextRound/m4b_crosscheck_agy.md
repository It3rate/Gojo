# Milestone 4B (Core `VESSEL-5`) 3-Model Adversarial Cross-Check — Agy

## 1. Vote for Synthesis Base

**Vote: `claude`**

**Why `claude` is the strongest synthesis base:**
- **Most accurate Core `VESSEL-5` execution semantics:** Claude is the only implementation that gets **every** core W3/W1 runtime law right simultaneously: exact `InputContested` (`n0Vec[g][k] - used[g][k] >= q`), exact payable-only `Z[r]`, unified per-kind conservation (`kindExpect` covering pipes + recipes) plus Bridge `(I-e)`, `MaxRecipeTerms = 4` validation, per-machine `_recipeQuarantine`, strict per-part `StitchWithRebase` carrier scoping (no silent aliasing), and both `RelabelCheck` **and** `ReorientCheck` updated for V5.
- **Zero historical gate weakening:** Preserves all M1–M4A gates untouched, including the M1 6-file `Plan/` gate (`codex` added a 7th file `Plan/VesselEventPath.cs`), zero letter-containing string literals in `Readings/`, and `certifyCallCount == 1` in `Readings/`.
- **Cleanest planner/policy boundary & strongest test suite:** Never proposes `ungate K` in any regime (`agy` leaks `ungate K` in `Repair`/`Staged`), includes a 46-case verbatim `LegacyIsFiat` parity oracle and `socket <ep> ?gate` as `View | Wiring`, and ships 37 focused V5 tests (`397` Core + `670` EncodingC).
- **Every bug in `claude` is surgical and directly resolved by clean cherry-picks from `codex` and `agy`** (whereas `codex` has W3 `InputContested` + missing `MaxRecipeTerms` + broken `ReorientCheck` + `GateHolds` `AllMask` divergence + loosened M1 6-file gate, and `agy` has broken `Z[r]` overcounting + unquarantined recipe crash + broken `RelabelCheck` + `StitchWithRebase` aliasing + `Repair`/`Staged` `ungate K` leak).

---

## 2. Confirmed Bugs & Weaknesses by Model

### A. Shared Critical Crash (All 3 Models)
- **[P0 — Crash on `spare R` with 0 pipes]**
  - `codex/Core/VesselEdits.cs:253-255`
  - `claude/Core/VesselEdits.cs:236-238`
  - `agy/Core/VesselEdits.cs:319-321`
  - **Trigger:** `VesselEdits.TryApply(m, "spare R 0 -> 1 ^L0:+", out _)` on any machine with `m.Pipes.Count == 0`.
  - **Effect:** `Plan` appends to `m.Recipes`, then the post-commit V4 check enters `else if (op is "add" or "spare")` and evaluates `var addedPipe = m.Pipes[^1]`, throwing `ArgumentOutOfRangeException` (and when `m.Pipes.Count > 0`, erroneously checks taker contention on the unrelated last pipe). Must guard with `!(op == "spare" && args.Length > 0 && args[0] == "R")`.

---

### B. `claude` — Confirmed Bugs & Weaknesses

1. **[P1 — Stuck `KOccluded` after live `ungate K` or unplug to `?`]**
   - `claude/Core/VesselRuntime.cs:844-845`, `901-913`; `claude/Core/VesselEdits.cs:178-185`
   - **Trigger:** Run a machine with one gated socket `K 0.0 ?L0:+` (occluded at tick 1, so `KOccluded == 1`), then apply live edit `ungate K0` (now `m.SocketGates.Count == 0`), and advance to tick 2. Or apply `plug K0 ?` on an occluded socket.
   - **Effect:** `VesselEdits` does not set `pluggedSocket` on `gate K`/`ungate K`, so `SampleSocket` is not called. Worse, `Gather()` guards reset with `if (m.SocketGates.Count > 0) m.State!.KOccluded = 0;`, so after removing the last gate, `KOccluded` stays `1` **forever** even though `K[0]` now holds the live peer word—causing `VesselCaseObservation.SocketWord` to report `Unknown(Occluded)` indefinitely. In `SampleSocket`, formal/dangling sockets return on lines `904`/`910` before clearing bit `socketIdx` on line `913`.

2. **[P1 — `VesselCollapse` falsely collapses Bag-only V5 worlds]**
   - `claude/Core/VesselCollapse.cs:107`
   - **Trigger:** `VesselCollapse.CanCollapseWholeWorldToTyped(machines)` or `CanCollapseWholeWorldToK1(machines)` on a Bag-only V5 world (e.g., W3 local recipes or W2 view-gated Bag observers).
   - **Effect:** Checks only `m.HasAnyOrderedCell`, omitting `|| m.UsesV5`, returning `true` for V5 worlds whose semantics cannot collapse to V3/V4 Bag/K=1.

3. **[P1 — `VesselBodyKey.RenumberCells` silently drops V5 structure]**
   - `claude/Nouns/VesselBodyKey.cs:190-245`
   - **Trigger:** Renumbering any V5 machine via `VesselBodyKey.RenumberCells`.
   - **Effect:** `Holds`, `Recipes`, `SocketGates`, and `InRegion` (`PathCell`/`RegionCell`) are neither copied nor remapped.

4. **[P2 — Artificial 31-socket cap & bypass on plain-V3 live `socket` edit]**
   - `claude/Core/VesselV4Types.cs:13`; `claude/Core/VesselEdits.cs:77-80`, `741-764`; `claude/Core/VesselRuntime.cs:857`, `917`
   - **Trigger:** Start from a plain-V3 machine with 31 sockets and apply `socket 0.0 ?L0:+`.
   - **Effect:** `isV4Context` omits `op == "socket" && args.Length > 1`, so `ValidateWorld` post-check is skipped and `m.SocketGates[31]` is committed; `1 << 31` wraps into `int.MinValue` (and socket 32 wraps to bit 0). Using a sparse `HashSet<int>` (as in `codex`) eliminates the machine-word cap completely (System Prompt §9.6).

5. **[P2 — Cut non-spare recipes flip `Spare` on round-trip; `^trigger` on `R` silently dropped]**
   - `claude/Core/VesselText.cs:389`, `681`; `claude/Core/VesselModel.cs:557-565`
   - **Trigger:** Apply `cut R0` to an `R` recipe, then `VesselText.Write` + `VesselParser.Parse`; or parse `R 0 -> 1 ^L0:+`.
   - **Effect:** Cut recipes emit `R~` (re-parsing as `Spare = true`), and non-spare `R` with `^trigger` silently discards `rec` instead of refusing `InvalidRecipe`.

6. **[P2 — Signature `ComponentOfTopology` misses `Holds`; `FromPredicate(VesselInRegion)` false negative]**
   - `claude/Readings/VesselSkeletonSignature.cs:125-143`, `481`
   - **Trigger:** (a) Machine 0 moves carrier `#1` while Machine 1 owns a hold `^1` with a recipe (no proxy/socket between M0 and M1); (b) `VesselThen(VesselHoldsAt(VesselInRegion(a, b), 1), VesselHoldsAt(VesselRecipeFired(0, 0), 2))` where `a` already started inside `b` at `t=0` (or `a == b`).
   - **Effect:** (a) Cross-machine `Carried ≺ Transformed` motif is lost because `ComponentOfTopology` only connects `Proxy` and `Sockets`. (b) `Project(reading)` requires `RideAlongCarrier` and motif `(Carried ≺ Transformed)`, producing a false negative on `sig.Satisfies(Project(reading))` even though the reading is `Met`.

7. **[P2 — Minor hygiene & edge gaps]**
   - `claude/Core/VesselEdits.cs:944`, `952-983`: `ClassifyEdit("cell 4 0 ^1")` does not recognize `^1` as `Containment` (misclassifies as `Stock` via fallback `!int.TryParse`) and `PlanCell` does not accept `^<id>`.
   - `claude/Plan/VesselSkeletons.cs:95-107`: `ClassifyVerb` keeps a hardcoded `"recruit"|"cut"|"plug"` switch instead of delegating to `VesselEdits.ClassifyEdit`.
   - `claude/Readings/VesselCaseObservation.cs:345`, `497-555`: omits V5 carrier-guard kinds (`HoldInMotion`, `CarrierErasureHeld`, `ContainmentDepth`) from `TendencyBlockedResult`, and keeps ~60 lines of dead transfer-undo fallback code plus `BuildCasePipesByTick`.
   - `claude/Core/VesselRuntimeV4.cs:1694-1696`: sums recipe quantum work cost in `int` rather than `long`.

---

### C. `codex` — Confirmed Bugs & Weaknesses

1. **[P1 — `InputContested` misclassifies single-recipe self-depletion & rival-recipe depletion]**
   - `codex/Core/VesselV5Types.cs:351-354`
   - **Trigger:** Single recipe `R 0 -> 1 2` (`Width = 2`) with `n0[0] = 1` and zero pipes/rivals. Batch 1 fires (`stock[0] = 0`); batch 2 checks `prior >= missing.Value || start[c][k] >= missing.Value` (`1 >= 1`).
   - **Effect:** Emits `InputContested` instead of `InputShort` whenever a multi-width recipe runs out of its own stock (or when a rival recipe consumes stock without any pipe involvement).

2. **[P1 — `VesselLimits.MaxRecipeTerms` completely missing / unenforced]**
   - `codex/Core/VesselV4Types.cs:4-9`; `codex/Core/VesselV5Types.cs:139-155`; `codex/Core/VesselText.cs:470-508`
   - **Trigger:** Parse or edit a recipe with `>= 5` input or output terms (e.g., `R 0+0+0+0+0 -> 1`).
   - **Effect:** Accepted silently with no `InvalidRecipe` refusal.

3. **[P1 — M1 6-file `Plan/` layout gate loosened]**
   - `codex/Plan/VesselEventPath.cs` (7th file in `Gojo.EncodingC/Vessel/Plan/`).
   - **Effect:** Breaks the untouched M1 `VesselM1RepairTests.TargetD` 6-file gate unless the test itself is weakened.

4. **[P1 — `ReorientCheck` broken for V5 recipes and socket view gates]**
   - `codex/Core/VesselRuntime.cs:1247-1331`
   - **Trigger:** `VesselChecks.ReorientCheck` on any V5 machine whose `Recipes` (`Gates`/`Recruit`) or `SocketGates` reference a path-derived landmark (e.g., `L @c` or `L f0 0`).
   - **Effect:** Returns `false` because `m.Recipes` and `m.SocketGates` gate masks are never reoriented.

5. **[P1 — `VesselBodyKey.RenumberCells` silently drops V5 structure]**
   - `codex/Nouns/VesselBodyKey.cs:190-245`
   - **Effect:** Same as `claude`: drops `Holds`, `Recipes`, `SocketGates`, and fails to remap `InRegion` cells.

6. **[P1 — `GateHolds` breaks blank-only `AllMask` equivalence on fuzzy pipe/recipe gates]**
   - `codex/Core/VesselV5Types.cs:177-179`
   - **Trigger:** A pipe or recipe with fuzzy gate `?K0~+` reading an occluded socket `K0`.
   - **Effect:** `GateHolds` explicitly short-circuits `!(g.Ref.Kind == Socket && state.KOccluded.Contains(g.Ref.Index))`, returning `false` on an occluded socket while returning `true` on an unbound formal socket (`K ?`), violating the blank-only `AllMask` contract (unread-always-fails belongs strictly to **view gates** on `K`, not to ordinary `~` pipe/recipe gates).

7. **[P1 — `isV4Context` misses V5 edits on plain-V3 machines; no Bridge `(I-e)` assertion]**
   - `codex/Core/VesselEdits.cs:95-99`; `codex/Core/VesselV5Types.cs:280-285`
   - **Trigger:** Apply `cell 4 0 ^999` or `gate K0 L0:+` or `socket 0.0 ?L0:+` to a plain-V3 machine.
   - **Effect:** `isV4Context` is `false`, bypassing `ValidateWorld` rollback; also `CompleteCarrierMoves` appends to `StructuralRefusals` instead of enforcing a Bridge `(I-e)` invariant assertion.

8. **[P2 — Secondary bugs across Core & Readings]**
   - `codex/Core/VesselEdits.cs:53-56`: `ClassifyEdit("socket 0.0 ?L0:+")` returns `Wiring` (misses `View`); `VesselEdits.cs:195-201` does not call `SampleSocket` immediately on live `gate K`/`ungate K`; `VesselEdits.cs:941` skips `RefreshCarrierLocations()` when `hold <c> -` removes the last hold.
   - `codex/Core/VesselV5Types.cs:303`: emits `SpareInactive` for permanently cut (`Active == false, Spare == false`) recipes.
   - `codex/Core/VesselStitch.cs:379-384`: cross-part carrier fallback can silently bind an invalid/unowned hold ID in Part B to a coinciding parcel ID in Part A if unique across parts.
   - `codex/Readings/VesselTickPredicate.cs:90-96`: `VesselSocketUnread` returns `Unknown(Occluded)` instead of `Met` on an occluded socket.
   - `codex/Readings/VesselV5Readings.cs:13`, `30-44`: `VesselInRegion` with `ParcelId` unnecessarily validates `Subject` cell (failing if `Subject` is exterior/dummy); `VesselRegionParcelCount` has no `Kind` filter and `VesselRegionEveryParcelHasKind` is missing.

---

### D. `agy` — Confirmed Bugs & Weaknesses

1. **[P0 — `Z[r]` overcounts non-payable firings on `RoomShort`]**
   - `agy/Core/VesselRuntimeV4.cs:1471-1472`
   - **Trigger:** Recipe `R 0#0 -> 0#1:2 5` (`Width = 5`), cell 0 has `1` water and `0` room.
   - **Effect:** Sets `Z[0] = r.Width - xArrByMachine[mi][ri] = 5` instead of capping by payable stock `min(5, 1/1) = 1`, directly violating the `Z` spec.

2. **[P1 — `RelabelCheck` and `ReorientCheck` broken for V5]**
   - `agy/Core/VesselRuntime.cs:1338-1505`
   - **Trigger:** `VesselChecks.RelabelCheck` on any V5 machine with `Holds`, `Recipes`, or `L in`; or `ReorientCheck` with path-derived recipe/view gates.
   - **Effect:** Neither `Holds`, `Recipes`, nor `InRegion` (`SubjectCell`/`RegionCell`) are remapped in `RelabelCheck`, and `Recipes`/`SocketGates` are not reoriented in `ReorientCheck`.

3. **[P1 — Unquarantined invalid recipes crash `TickGeneral()`]**
   - `agy/Core/VesselRuntimeV4.cs:1355-1517`
   - **Trigger:** Construct a `VesselWorld` containing an invalid recipe (e.g., `RecipeOnProxy` or out-of-range cell) and call `Tick()`.
   - **Effect:** `TickGeneral` does not quarantine recipes when `StructuralRefusals.Count > 0`; line `1448`/`1483` evaluates `Gid[(mi, si.Cell)]!.Value` and throws `KeyNotFoundException`/`InvalidOperationException`.

4. **[P1 — `StitchWithRebase` silently aliases unowned hold carrier IDs]**
   - `agy/Core/VesselStitch.cs:370-377`
   - **Trigger:** Stitch Part 0 (parcel `id=1` -> `newId=1`) with Part 1 (no parcel `1`, hold `^1`).
   - **Effect:** Miss in Part 1's `map` leaves `clone.Holds[key] = 1`, silently aliasing Part 0's rebased parcel `1` instead of refusing `UnknownCarrier`.

5. **[P1 — `EmitViewOccluded` leaks `ungate K` in `Repair`/`Staged` regimes]**
   - `agy/Plan/VesselBinder.cs:634-647`
   - **Trigger:** Run `VesselPlanner.Plan` in `VesselRegime.Repair` or `VesselRegime.Staged` on an occluded-view goal.
   - **Effect:** Emits `ungate K{sj}`, violating the synthesis rule that planners never edit observer view gates.

6. **[P1 — Missing per-kind conservation assert; wrong `WorkCapped` check order; rival-recipe `InputContested` bug; `VesselCollapse` gap]**
   - `agy/Core/VesselRuntimeV4.cs:1428`, `1450`, `1526-1566`; `agy/Core/VesselCollapse.cs:107`
   - **Effect:** (a) Checks only total cell sum (`finSum1 - finSum0`), not per-kind conservation across pipes + recipes; (b) checks `WorkCapped` *before* `InputShort`/`RoomShort` (falsely capping dry recipes); (c) `n0Vec[g][si.Kind] >= si.Need * (x + 1)` misclassifies rival-recipe depletion as `InputContested`; (d) `VesselCollapse.cs:107` omits `!m.IsPlainV4`.

7. **[P2 — Secondary bugs across Core & Readings]**
   - `agy/Core/VesselRuntime.cs:926, 951, 975` & `agy/Readings/VesselCaseObservation.cs:267, 289`: `if (j < 32)` silently drops `KOccluded` for sockets `>= 32` without refusing them in validation.
   - `agy/Core/VesselRuntime.cs:202-203`: out-of-range `x`/`z` atoms return `0` instead of `null` (`AllMask`).
   - `agy/Core/VesselV5Types.cs:194`: `VesselContainment.InRegion` returns `bool` instead of `bool?`, collapsing missing carriers to `false` instead of `Unknown`.
   - `agy/Core/VesselEdits.cs:113, 116`: `ClassifyEdit("socket 0.0 ?L0:+")` misses `View`, and unknown verbs return `Law` (Fiat), breaking V4 `IsFiatAction` parity on unknown verbs.
   - `agy/Core/VesselText.cs:691`: cut non-spare recipes serialize as `R~`; `TryParseRecipe` accepts `^trigger` on non-spare `R`.
   - `agy/Readings/VesselReadings.cs:45`: `EvaluateOnCertifiedTrace` hardcodes `VesselUnknownCause.None` without checking `trace` for `StructuralRefusals` / `QuantumWorkCapped`.
   - `agy/Readings/VesselSkeletonSignature.cs:122-140`, `470`: same `ComponentOfTopology` missing `Holds` edge & `FromPredicate(VesselInRegion)` false-negative bug as `claude`.
   - `agy/Readings/VesselCaseObservation.cs:445`: omits V5 carrier-guard kinds from `TendencyBlockedResult`.

---

## 3. Must-Have Cherry-Picks for Synthesis (on top of `claude`)

1. **Fix the shared `spare R` crash (`VesselEdits.cs:236-238`):** Guard `else if (op is "add" or "spare")` with `!(op == "spare" && args.Length > 0 && args[0] == "R")` (and add a regression test calling `spare R ...` on a 0-pipe machine).
2. **Replace `int KOccluded` with `codex`'s `HashSet<int> KOccluded` + `agy`'s live `SampleSocket` trigger:**
   - Removes the artificial 31-socket limit (`MaxGatedSockets`) completely.
   - Unconditionally clears `m.State.KOccluded` in `Gather()`, clears `KOccluded.Remove(socketIdx)` at the top of `SampleSocket()` (before formal/dangling early returns), and sets `pluggedSocket` on `gate K`/`ungate K` (`agy/Core/VesselEdits.cs:263-267`) so live `ungate K` updates immediately and never sticks.
3. **Cherry-pick `codex/Core/VesselCollapse.cs:107`:** Add `|| m.UsesV5` to `VesselCollapse.Analyze`.
4. **Cherry-pick `agy/Nouns/VesselBodyKey.cs:204-269`:** Remap `Holds`, `Recipes`, `SocketGates`, and `InRegion` cells in `RenumberCells`.
5. **Cherry-pick `codex`'s `R!` / `+` cut-recipe round-trip + refuse `^trigger` on non-spare `R`** (`codex/Core/VesselModel.cs:608-610`, `codex/Core/VesselText.cs:500-505, 626-632`), while keeping `claude`'s `MaxRecipeTerms = 4` enforcement.
6. **Cherry-pick `codex`'s `VesselMachineTopology.Pipes` (`VesselPipeFrame`) + `PreTickSnapshots` zero-alloc `ImmutableDictionary.Empty` + `TendencyBlockedResult` V5 carrier-guard kinds:**
   - Deletes `BuildCasePipesByTick` and ~60 lines of dead transfer-undo fallback from `claude/Readings/VesselCaseObservation.cs` & `VesselReadings.cs`.
   - Adds `HoldInMotion | CarrierErasureHeld | ContainmentDepth` to `TendencyBlockedResult` (`codex/Readings/VesselCaseObservation.cs:333`).
7. **Cherry-pick `codex`'s multi-intervention `VesselReadingClause` arm expansion** (`codex/Plan/VesselCertify.cs:104-139, 470, 586-612`) into `claude/Plan/VesselCertify.cs` (while keeping `Plan/` at 6 files).
8. **Cherry-pick `codex/Readings/VesselSkeletonSignature.cs` fixes:**
   - Connect machines across `Holds` in `ComponentOfTopology` (`codex` lines `126-130`).
   - Make `FromPredicate(VesselInRegion / VesselRegionParcelCount / VesselRegionEveryParcelHasKind)` sound (do not require `RideAlongCarrier`/`Carried` when a subject can start in-region or equal the region).
9. **Cherry-pick `agy/Core/VesselEdits.cs` live-edit polish + `ClassifyVerb` delegation:**
   - Support `cell ... ^<id>` live edit (`agy` lines `677-686`), classify `cell ... ^<id>` with `VesselEditEffect.Containment` (`agy` lines `66-70`), include `op == "socket" && args.Length > 1`, `landmark in`, and `a.StartsWith('^')` in `isV4Context` (`agy` lines `153-158`), and delegate `VesselSkeletons.ClassifyVerb` directly to `VesselEdits.ClassifyEdit` (`codex`/`agy`).
   - Use `long` for recipe quantum work summation in `RunRecipes` (`codex/Core/VesselV5Types.cs:363-364`).
10. **Merge best tests from all 3 suites:** Keep `claude`'s 37 tests, plus `codex`'s strict-ordering P3 & multi-intervention `VesselReadingClause` tests (`codex/Tests/VesselM4bEventPathTests.cs:48-106`), `agy`'s cross-machine proxy-screen P2 test (`agy/Tests/VesselM4bEventPathTests.cs:52-93`), and new regression tests for `spare R` on 0 pipes, live `ungate K` clearing `KOccluded`, `VesselCollapse` on V5, and `VesselBodyKey.RenumberCells` on V5.
