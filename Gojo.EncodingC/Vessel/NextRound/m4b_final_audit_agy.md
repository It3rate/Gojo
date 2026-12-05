# Milestone 4B (Core `VESSEL-5`) Final Synthesis Audit — Agy

## 1. Verdict

**`FIX FIRST`** — 4 genuine, concrete bugs (1 P0 crash in `VesselBodyKey`, 1 P1 live-state mutation bug in `TickGeneral`, and 2 P1 bugs in the new multi-intervention `VesselReadingClause` certification merge). All 4 have tiny, surgical fixes; everything else in the 10 synthesis patches is solid.

---

## 2. Confirmed Bugs / Regressions

### Bug 1 [P0 — Hard Crash]: `VesselBodyKey.SerializeV4Machine` crashes on `L in` marks
- **Location:** `Nouns/VesselBodyKey.cs:1007-1024` (calls `RemapAtom` at `line 726`).
- **Trigger:** Call `VesselBodyKey.Compute` on any V4/V5 machine containing a `VesselMarkKind.InRegion` landmark (`L in <cell> <region>`).
- **Effect:** The `|L` loop (`lines 995-1026`) handles only `Open` and `Path`, falling into `else` for `InRegion`. Because `mk.Atom` is `null` (and `mk.MarkInt` is `null`), `line 1012` invokes `RemapAtom(mk.Atom!, newCellForOld)` → dereferences `atom.Length` at `line 726` → **throws `NullReferenceException`** (and `line 1020` would throw `InvalidOperationException` on `mk.MarkInt!.Value`), never reaching the new `|IR` block at `line 1095`.
- **Minimal fix:** Add an `else if (mk.Kind == VesselMarkKind.InRegion)` branch at `line 1007` writing `newCellForOld[mk.PathCell!.Value]` and `newCellForOld[mk.RegionCell!.Value]` (note: `SerializeV3Machine` at `line 578` checks `mk.Atom is not null` so it doesn't crash, though using `(r.Active, r.Spare)` → 4 states instead of 3 on `lines 663, 1083` also avoids colliding `R~ ... +` with `R` when `Recruit` is empty).

### Bug 2 [P1 — Live State Corruption]: `TickGeneral` aliases `prev.KOccluded` before `Gather()` mutates it
- **Location:** `Core/VesselRuntimeV4.cs:1505` + `Core/VesselRuntime.cs:844`.
- **Trigger:** Save `var s0 = world.Machines[mi].State!;` on a tick where socket `j` is occluded (`s0.IsSocketOccluded(j) == true`), lower the screen, and call `world.Tick()`.
- **Effect:** `TickGeneral()` constructs the new `VesselMachineState` with `KOccluded = prev.KOccluded` (aliasing the mutable `HashSet<int>` instead of cloning it like `K = [.. prev.K]`), then calls `Gather()` (`line 1512`), which runs `m.State!.KOccluded?.Clear()` (`VesselRuntime.cs:844`) — **retroactively wiping `s0.KOccluded`**.
- **Minimal fix:** Change `Core/VesselRuntimeV4.cs:1505` to `KOccluded = prev.KOccluded is { Count: > 0 } ? [.. prev.KOccluded] : null` (or `null`, since `Gather()` immediately repopulates it).

### Bug 3 [P1 — Kleene / Verdict Regression]: Refused auxiliary `VesselReadingClause` arm poisons `anyHardRefusal`
- **Location:** `Plan/VesselCertify.cs:360-370`, `513-548`, `636`.
- **Trigger:** Certify a `VesselReadingClause` containing `new VesselAnyOf([factualMet, readingWithRefusedCounterfactualEdit])` (or `VesselAllOf([factualUnmet, readingWithRefusedCounterfactualEdit])`).
- **Effect:** Auxiliary arms (`ci >= authoredCaseCount`) run through the same loop as authored cases; when a counterfactual arm fails an edit (`line 362` or `line 515`) or hits `QuantumWorkCapped`/`StructuralRefusals` (`line 535`), it sets `anyHardRefusal = true` (and `topRefusal`). Even though `lines 617-618` evaluate the Kleene reading to `Met` (matching `VesselReadings.Evaluate`), `line 636` (`if (meterExhausted || anyHardRefusal)`) forces the certificate verdict to **`Unresolved`** instead of `Reached` (or `NotReached`).
- **Minimal fix:** Only set `anyHardRefusal = true` and `topRefusal` when `ci < authoredCaseCount` (except when a timed refusal was caused by `te.IsPath` on a path step).

### Bug 4 [P1 — Wrong Edit Order / Missing Inert Cuts]: Multi-intervention arm merge passes `[.. Probe, .. pathEdits]` to `ObservationOf`
- **Location:** `Plan/VesselCertify.cs:601`, `613` (vs actual execution order in `lines 250-359`, `426-442`).
- **Trigger:** A path adds pipe 0 at `@0` (`add 0-1 1`), and a multi-intervention `VesselReadingClause` arm modifies pipe 0 at `@0` (e.g., `reverse 0` or `mask 0 #0`) and evaluates `VesselTendencyBlocked(0, 0, iv)`. (Or an authored case sets `InertMachines`.)
- **Effect:** `VesselCertify.Path` runs `path @0` **before** `Probe @0`, `path @t` **before** `Probe @t` at equal ticks, and cuts `InertMachines` at `@0`. Lines `601`/`613` pass `[.. Probe, .. pathEdits]` (reversed order, and without `InertMachines` cuts) to `ObservationOf` → `BuildCasePipesByTick`, causing `Probe`'s `reverse 0` to fail before `add 0-1 1`, `break`ing out of `ApplyAt(0)` and returning `AbsentRole` for a valid live pipe.
- **Minimal fix:** Retain each case's `(caseMachines, caseEdits)` in parallel lists during the main loop and pass `(savedCaseMachines[idx], savedCaseEdits[idx])` directly to `ObservationOf`.

---

## 3. 10-Patch Checklist

1. **`Core/VesselEdits.cs` (`spare R` guard, `isV4Context`, `SampleSocket` on `gate/ungate K`, `cell ... ^<id>`, `ClassifyEdit`):** **PASS** — `spare R` 0-pipe crash is fixed (`line 243`), `isV4Context` covers `socket ... ?gate`, `landmark in`, and `^<id>`, `pluggedSocket` triggers `SampleSocket` on `gate/ungate K`, `cell <cap> <stock> ^<id>` works cleanly, and `CellEffect` separates `Containment` from `Stock` with full V4 `IsFiatAction` parity.
2. **`Core/VesselModel.cs`, `VesselRuntime.cs`, `VesselRuntimeV4.cs` (`HashSet<int>? KOccluded`, `MaxGatedSockets` removal):** **ISSUE (Bug 2)** — Unbounded `HashSet<int>? KOccluded`, `IsSocketOccluded`, unconditional clear in `Gather()` and top of `SampleSocket()`, and removal of `MaxGatedSockets` are all clean, **except** `VesselRuntimeV4.cs:1505` aliases `KOccluded = prev.KOccluded` so `Gather()` mutates the prior state's set.
3. **`Core/VesselText.cs` & `Core/VesselModel.cs` (`R!`, `R~ ... +`, `^trigger` refusal):** **PASS** — `R!`, `R~ ... +`, distinct `WorldRevision`, and refusal of `^trigger` on non-spare `R`/`R!` (and duplicate `+`) all round-trip cleanly.
4. **`Core/VesselStitch.cs` (two-pass `StitchWithRebase`):** **PASS** — Local map first, unique cross-part second, missing/ambiguous → `0` (`UnknownCarrier`).
5. **`Core/VesselCollapse.cs` (`|| m.UsesV5`):** **PASS** — Cleanly vetoes `CanCollapseToTyped` and `CanCollapseToK1` on all V5 machines (`line 107`).
6. **`Core/VesselPressure.cs` (lazy `PreTickSnapshots`):** **PASS** — Zero allocation via shared `EmptyPreTick` when no timed edits ran at `t >= 1`.
7. **`Core/VesselRuntimeV4.cs` (`RunRecipes` `long cost` & `WorkCapped`):** **PASS** — `long cost` prevents overflow and `blocked[idx] = true; continue;` terminates cleanly while witnessing every remaining capped open recipe.
8. **`Nouns/VesselBodyKey.cs` (V5 `RenumberCells` & canonicalizers):** **ISSUE (Bug 1)** — `RenumberCells` (`lines 207-269`) and `SerializeV3Machine` are clean, **but** `SerializeV4Machine` (`lines 1007-1024`) crashes with `NullReferenceException` on `VesselMarkKind.InRegion`.
9. **`Readings/VesselCaseObservation.cs` & `VesselSkeletonSignature.cs`:** **PASS** — Uses `IsSocketOccluded`, includes V5 carrier-guard pressure kinds in `TendencyBlockedResult`, connects machines via `Holds` in `ComponentOfSnapshot`, makes `FromPredicate(VesselInRegion / RegionCount / RegionEveryParcelHasKind) => Empty`, and preserves `certifyCallCount == 1`.
10. **`Plan/VesselSkeletons.cs`, `VesselCertify.cs`, `VesselBinder.cs`:** **ISSUE (Bugs 3 & 4)** — `ClassifyVerb` delegation (`VesselSkeletons.cs:96-107`), 6-file `Plan/` gate, and `GaugeCells` socket resolution (`VesselBinder.cs:1751-1768`) are clean, **but** multi-intervention `VesselReadingClause` in `VesselCertify.cs` poisons `anyHardRefusal` on refused counterfactual arms (`lines 362, 515, 535, 636`) and passes reversed `[.. Probe, .. pathEdits]` without `InertMachines` cuts to `ObservationOf` (`lines 601, 613`).
