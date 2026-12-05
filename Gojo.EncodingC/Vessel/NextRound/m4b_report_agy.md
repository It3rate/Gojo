# Milestone 4B (Core `VESSEL-5`) Arena Implementation Report — Agy

## 1. Summary

Implemented Core **`VESSEL-5` (`V 5`)** along with `Readings/`, `VesselSkeletonSignature`, `Plan/` Start-to-End Event-Path integration, both 22-file Core `V 5` SHA-256 locks, and all three required test suites (`VesselV5CoreTests`, `VesselM4bScenarioTests`, `VesselM4bEventPathTests`).

- **Test results:** **1,045 / 1,045 passing** (`380 / 380` `Gojo.Encoding.Core.Tests` + `665 / 665` `Gojo.EncodingC`, **0 failures, 0 skipped**).
- **Warnings:** **0 compiler warnings** in `Gojo.Encoding/` and `Gojo.EncodingC/Vessel/`.
- **Backwards compatibility & hygiene:** All 1,030 pre-existing tests (including untouched `VesselM4aWallProbeTests.cs` `W1`–`W3` regressions, `H1`–`H3` zero-letter-literal & single-`VesselCertify.Path` gates, M1 6-file `Plan/` gate, and both 22-file Core V5 SHA-256 locks) pass cleanly.

---

## 2. Files Touched

### Core `VESSEL-5` (`Gojo.Encoding/Core/Vessel/` — 22 files SHA-256 locked)
- **Added:** `Gojo.Encoding/Core/Vessel/VesselV5Types.cs` — `VesselEditEffect` flags, `VesselRecipeTerm`, `VesselRecipe`, `VesselViewDetail`, `VesselRecipeDelta`, `VesselRecipeFiring`, `VesselRecipePressureKind`, `VesselRecipeDetail`, `VesselCarrierMove`, and shared `VesselContainment` (`ResolveOwner`, `ParcelLocation`, `Chain`, `InRegion`, `Members`).
- **Modified:**
  - `Gojo.Encoding/Core/Vessel/VesselV4Types.cs` — added `MaxCarrierDepth = 8`, `MaxRecipeTerms = 4`, V5 `VesselStructuralRefusalKind` & `VesselIdPressureKind` entries, `VesselMachineTopology.Holds`/`RecipeCount`, and V5 lists on `VesselTickTelemetry`.
  - `Gojo.Encoding/Core/Vessel/VesselModel.cs` — added `VesselMarkKind.InRegion` (`SubjectCell`/`RegionCell`), `VesselMachineState.KOccluded`/`X`/`Z`, and `V 5` parser support for `C ... ^<id>`, `K <ep> [?gate]...`, and `R`/`R~`.
  - `Gojo.Encoding/Core/Vessel/VesselText.cs` — added `x<r>`/`z<r>` atoms, `L in <cell> <region>` parser/writer, `TryParseRecipeTerm`/`TryParseRecipe`, and `V 3`/`V 4`/`V 5` tiered writer (100% byte-identical for V3/V4).
  - `Gojo.Encoding/Core/Vessel/VesselRuntime.cs` — added `Holds`, `SocketGates`, `Recipes`, `x`/`z` atoms, `InRegionSide` mark evaluation, `_rrot`, and view-gated `Gather()`/`SampleSocket()` (setting `AllMask` + `KOccluded` + `VesselViewDetail` on any failing or unread gate operand, regardless of `Certain`).
  - `Gojo.Encoding/Core/Vessel/VesselRuntimeV4.cs` — added `IsPlainV4`, full V5 validation (`Validate`/`ValidateWorld`), Phase 1–7 V5 `TickGeneral`: spare recipe recruitment, Phase 3b carrier guards (`CarrierErasureHeld`, Hold-at-rest `HoldInMotion`, `ContainmentDepth`), Phase 4b atomic Bag-only local recipes (phase-start `remStock`/`remRoom`, per-machine `_rrot`, `X`/`Z` with `Z` strictly on `RoomShort`), per-kind conservation, and Bridge `I-e` acyclicity assertion.
  - `Gojo.Encoding/Core/Vessel/VesselEdits.cs` — added stateless `VesselEdits.ClassifyEdit(string)` returning `VesselEditEffect`, plus V5 live edits (`hold`, `gate K`/`ungate K`, `socket ... ?gate`, `recipe`, `spare R`, `recruit R`/`cut R`/`gate R`/`ungate R`/`width R`, `cell ... ^<id>`).
  - `Gojo.Encoding/Core/Vessel/VesselPressure.cs` — added sparse `PreTickSnapshots` (captured only on ticks `t >= 1` where `Apply(t)` succeeded on ≥ 1 edit), plus `ViewDetails`, `RecipeFirings`, `RecipeDetails`, and `CarrierMoves` on `VesselPressureTrace`.
  - `Gojo.Encoding/Core/Vessel/VesselStitch.cs` — alpha-renames `Holds` carrier IDs in `StitchWithRebase`.

### `Readings/`, `Nouns/`, and `Plan/` (`Gojo.EncodingC/Vessel/`)
- **Modified:**
  - `Gojo.EncodingC/Vessel/Nouns/VesselBodyKey.cs` — updated `RenumberCells` for `Holds`, `Recipes`, `SocketGates`, and `InRegion` marks.
  - `Gojo.EncodingC/Vessel/Readings/VesselReadingTruth.cs` — added `VesselUnknownCause.Occluded`.
  - `Gojo.EncodingC/Vessel/Readings/VesselCaseObservation.cs` — simplified `SourceHeldStockResult` to read Core V5 `PreTickSnapshots` directly (deleting ~90 lines of transfer-undo reconstruction), added `Occluded` reporting on `SocketWord`, `SocketOccluded`, `InRegion`, `RegionTrackedParcels`, `ResolveRecipe`, `RecipeFiredAt`, and `RecipeBlockedAt`.
  - `Gojo.EncodingC/Vessel/Readings/VesselTickPredicate.cs` — updated `VesselSocketUnread` for `Occluded`, added `VesselInRegion`, `VesselRegionEveryParcelHasKind`, `VesselRegionParcelCount`, `VesselViewOccluded`, `VesselRecipeFired`, and `VesselRecipeBlocked`.
  - `Gojo.EncodingC/Vessel/Readings/VesselReadings.cs` — added internal `EvaluateOnCertifiedTrace` for zero-extra-replay `VesselReadingClause` certification (preserving `certifyCallCount == 1` in `Readings/`).
  - `Gojo.EncodingC/Vessel/Readings/VesselSkeletonSignature.cs` — added `RideAlongCarrier`, `ViewGate`, `LocalRecipe` flags, `Carried`, `Occluded`, `Transformed` events (11 total → 121 pair bits), upgraded `Motifs`/`MotifHints` to native `UInt128`, and added V5 predicate projections.
  - `Gojo.EncodingC/Vessel/Plan/VesselGoal.cs` — added `VesselReadingClause`, `VesselEventKind`, `VesselEventStep`, and `VesselEventPath.FromCertificate` (kept inside `VesselGoal.cs` to preserve the M1 6-file `Plan/` layout gate).
  - `Gojo.EncodingC/Vessel/Plan/VesselCertify.cs` — delegated `IsFiatAction` to `VesselEdits.ClassifyEdit` and wired `VesselReadingClause` evaluation on the single certified replay.
  - `Gojo.EncodingC/Vessel/Plan/VesselSkeletons.cs` — delegated `ClassifyVerb` to `VesselEdits.ClassifyEdit` (ensuring `gate K`/`ungate K` is `Rewire`, never `Actuate`) and added `CarrierNotInRegion`, `ViewOccluded`, and `RecipeBlocked` anchor kinds.
  - `Gojo.EncodingC/Vessel/Plan/VesselBinder.cs` — wired V5 pressure-to-anchor extraction (`ViewDetails`, `RecipeDetails`, `VesselMarkKind.InRegion`, `VesselReadingClause`) and binding emitters for `CarrierNotInRegion`, `ViewOccluded`, and `RecipeBlocked`.

### Test Suites & Hash Locks
- **Added:**
  - `Tests/Gojo.Encoding.Core.Tests/VesselV5CoreTests.cs` (**5** comprehensive Core V5 tests covering W1, W2, W3, sparse `PreTickSnapshots`, and `VesselEditEffect` parity).
  - `Gojo.EncodingC/Vessel/VesselM4bScenarioTests.cs` (**7** tests: `W1n`, `W2n`, `W3n`, Nested Moving House + 2-Box Swap, Sally–Anne explicit memory cell under occlusion, Carried Jar freezes/expands/cracks under curtain + `UInt128` motifs + relabel invariance, and Competing Mixers).
  - `Gojo.EncodingC/Vessel/VesselM4bEventPathTests.cs` (**3** Start-to-End certified event-path synthesis tests: `P1` Carry-to-freezer, `P2` Lower-the-screen in `Live` regime without cheating via `ungate K`, and `P3` Drain-before-freezing 2-step synthesis rejecting the stalled 1-step carry).
- **Modified:**
  - `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs` — locked all 22 Core V5 files (`CoreV5All22Files_AreSha256Locked_AndContainNoFloatsOrMath`) and added `VesselV5Types.cs` to the strict no-float/no-refusal-read gate.
  - `Gojo.EncodingC/Vessel/VesselM2HygieneTests.cs` — locked all 22 Core V5 files (`All22CoreV5VesselFiles_AreUntouched_AndSha256Locked`).
  - `Gojo.EncodingC/Vessel/VesselM4aSignatureHygieneTests.cs` — updated `0UL` assertions to `UInt128.Zero` for the `UInt128` motif upgrade.

---

## 3. Design Notes & Tradeoffs

- **Preserved M1 6-file `Plan/` gate:** Placed `VesselEventPath` and `VesselReadingClause` in `Gojo.EncodingC/Vessel/Plan/VesselGoal.cs` so `VesselM1RepairTests.TargetD` (`Assert.Equal(6, planFiles.Length)`) passes without weakening any historical gate.
- **Zero-copy `PreTickSnapshots`:** Populated sparsely only on ticks `t >= 1` where timed edits actually ran, giving `VesselCaseObservation.SourceHeldStockResult` exact post-`Apply(t)` stock/topology (including reversible `Use` pipes on edited ticks) with zero allocation overhead on normal traces.
- **Zero-extra-replay `VesselReadingClause`:** Evaluates factual `VesselReading` targets directly over `VesselCertify.Path`'s already-recorded `VesselPressureTrace`, preserving `certifyCallCount == 1` in `Readings/`.

---

## 4. Exact Verification Output

Command:
```bash
dotnet test Gojo.slnx --no-restore -v minimal
```

Output:
```text
  Gojo -> .../Gojo/bin/Debug/net10.0/Gojo.dll
  Gojo.Encoding -> .../Gojo.Encoding/bin/Debug/net10.0/Gojo.Encoding.dll
  Gojo.Encoding.Core.Tests -> .../Tests/Gojo.Encoding.Core.Tests/bin/Debug/net10.0/Gojo.Encoding.Core.Tests.dll
Test run for .../Tests/Gojo.Encoding.Core.Tests/bin/Debug/net10.0/Gojo.Encoding.Core.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
  Gojo.EncodingC -> .../Gojo.EncodingC/bin/Debug/net10.0/Gojo.EncodingC.dll
Test run for .../Gojo.EncodingC/bin/Debug/net10.0/Gojo.EncodingC.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:   380, Skipped:     0, Total:   380, Duration: 476 ms - Gojo.Encoding.Core.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:   665, Skipped:     0, Total:   665, Duration: 20 s - Gojo.EncodingC.dll (net10.0)
```
*(The only 2 warnings emitted in the build are pre-existing nullability warnings in unrelated `Gojo.EncodingC/Flow/Engine.cs`; `Gojo.Encoding/` and `Gojo.EncodingC/Vessel/` have 0 warnings.)*
