# Core VESSEL-4 (`V 4`) Promotion — Adversarial Peer Code Audit

You are performing a rigorous, adversarial code audit of the **Core VESSEL-4 (`V 4`) Promotion & Cleanup Pass** before we lock the new Core `V 4` SHA-256 hashes and commit.

## What Was Done
1. **Promoted M3a (`W-typed`) and M3b (`W-identity`) directly into Core (`Gojo.Encoding/Core/Vessel/`):**
   - New Core files: `VesselV4Types.cs`, `VesselRuntimeV4.cs`, `VesselCollapse.cs`.
   - Extended Core files: `VesselModel.cs`, `VesselText.cs`, `VesselRuntime.cs`, `VesselStitch.cs`, `VesselAssembly.cs`, `VesselEdits.cs`, `VesselProjection.cs`, `VesselPressure.cs`.
   - Zero parallel `List<>` side-tables on `VesselMachine`; sparse dictionaries (`InitialVec`, `CellDisciplines`, `InitialParcels`, `ProxyKindMaps`) + inline `VesselPipe.KindMask` and `VesselMark.{AtomKind,ThresholdKind}`.
   - Pure `V 3` programs stay byte-identical in `VesselText.Write` and `WorldRevisionOf`, and run the fast scalar path bit-identically to `forceGeneral: true`.
   - Added standalone Core tests in `Tests/Gojo.Encoding.Core.Tests/VesselV4CoreTests.cs`.
2. **Unified `Gojo.EncodingC/Vessel/Plan/` onto Core `V 4`:**
   - `VesselGoal.cs`, `VesselSkeletons.cs`, `VesselCertify.cs`, `VesselBinder.cs`, `VesselPlanner.cs` (added `VesselRegime.Staged`, `VesselFlowTerm.Kind`, `VesselParcelAtClause`, `VesselParcelDeliveredClause`, `VesselOrderClause`, `IdentityErased`, typed + identity anchors & buried-parcel staging).
3. **Unified `Gojo.EncodingC/Vessel/Nouns/` onto Core `V 4`:**
   - `VesselProfile.cs` (`Contamination`, `IdentitySwap`), `VesselFacetSlice.cs` (`KindMap`), `VesselCollateralClassifier.cs`, `VesselHarness.cs` (`StitchWithRebase` + strict `MapStrict` parcel rebasing), `VesselBodyKey.cs` (V4 canonicalization + `ComputeWithBindings`), `VesselRoleAtoms.cs`, `VesselRoleInduction.cs` (typed + behavioral discipline S/G induction routed **strictly** through `VesselCertify.Path` to preserve the sole-judge gate!), `VesselDualCheck.cs`.
4. **Ported all M3a & M3b test suites (`VesselM3a*`, `VesselM3b*`) and completely deleted `Gojo.EncodingC/Vessel/Typed/` and `Gojo.EncodingC/Vessel/Identity/`.**
   - Current test status before locking new Core SHA-256 hashes:
     - `Gojo.Encoding.Core.Tests`: `372 / 373` pass (only old V3 SHA lock fails).
     - `Gojo.EncodingC`: `602 / 603` pass (only old V3 SHA lock fails).

## Where To Inspect
Inspect the live code directly in:
- `Gojo.Encoding/Core/Vessel/` (especially `VesselV4Types.cs`, `VesselRuntimeV4.cs`, `VesselCollapse.cs`, `VesselModel.cs`, `VesselText.cs`, `VesselRuntime.cs`, `VesselStitch.cs`, `VesselAssembly.cs`, `VesselEdits.cs`, `VesselProjection.cs`, `VesselPressure.cs`)
- `Gojo.EncodingC/Vessel/Plan/` (`VesselGoal.cs`, `VesselCertify.cs`, `VesselBinder.cs`, `VesselPlanner.cs`, `VesselSkeletons.cs`)
- `Gojo.EncodingC/Vessel/Nouns/` (`VesselFacetSlice.cs`, `VesselCollateralClassifier.cs`, `VesselHarness.cs`, `VesselBodyKey.cs`, `VesselRoleAtoms.cs`, `VesselRoleInduction.cs`, `VesselDualCheck.cs`, `VesselProfile.cs`)

## Audit Checklist — Hunt Hard for Bugs!
Look specifically for **concrete, reproducible bugs** (with exact file + line numbers + concrete reproducer):
1. **Core V4 Kernel & V3 Parity:**
   - Any V3 backward-compatibility break (`IsPlainV3`, `VesselText.Write`, `RelabelCheck`, `ReorientCheck`, `Clone`, `WorldRevisionOf`, `VesselEdits`, `VesselAssembly.TryEdit` / `Reopen`)?
   - Any V4 execution bug in `TickGeneral`, `CompilePipeDirection`, `ExitsV4`, `CountKind`, `ResolveV4Additions`, `VesselStitch.StitchWithRebase`, `VesselEdits` transactional rollback / live cross-machine taker/collapse/ordered checks, or `VesselProjection.Record`?
   - Any place where direct V3 mutation (`m.Cap.Add(...)`, `m.InitialN.Add(...)`) or mixed V3/V4 state breaks `Validate`, `FreshState`, `Sync`, or `TickGeneral`?
2. **Certifier (`VesselCertify.cs`) & Planner (`VesselPlanner.cs` / `VesselBinder.cs`):**
   - Any Fiat bypass (e.g., `cell`, `fill`, `cap`, `mask`), probe-cut defeat, inert-actor bypass, `originalTakingProxies` abuse (could a passive reader be turned into a taker, or could a timed path bypass `TryEdit`?), open-slot honesty leak, `Order`/`ParcelDelivered`/`ParcelAt` evaluation bug, or meter overshoot?
   - Any bug in `VesselRegime.Live` / `Repair` / `Staged` separation, `TypedContamination`/`TypedDelivery`/`TypedRoomBlocked`/`HeadBlocked`/`BuriedParcel` anchors, `probeAddedBeforeStage` pipe indexing, or `ApplyZeroSteps`?
3. **Harness, Collateral, BodyKey, DualCheck, RoleInduction (`Nouns/`):**
   - Any parcel-ID rebasing ambiguity/collision bug in `VesselHarness.Evaluate` (`StitchWithRebase` + `MapStrict` + `controlCases` + `normClauses`), `IsWitnessedIdentitySwap`, `IsContaminationViolation`, or `CallerUntouched`?
   - Any false-aliasing or missed-invariance bug in `VesselBodyKey` (multi-machine `nounRef`, `ProxyKindMaps`, `_krot` law, alpha-renaming, `Unique` cap, `RenumberCells`)?
   - Any bug in `VesselRoleInduction` (`ExtractTypedAtoms`, `ExtractDisciplineAtomsWithStatus`, `RunCertifiedProbe` via `VesselCertify.Path`, `ProbeOrderPair`, `ProbeHeadBlocking`, meter exhaustion, `MaxGoalTicks` clamping)?
   - Any bug in `VesselDualCheck` (`KindMap` inversion when `DriverPublishes`, V4 clause mapping/equivalence)?
4. **Hygiene & Architecture:**
   - Any hidden `float`/`double`/`decimal`/`System.Math`, English domain literals, `.Lens`/`.Assumption` reads, refusal-string parsing, or sole-judge violation?

## Output Format
Write your concise, severity-ranked findings (**Critical / High / Medium / Low**, or **Clean** if none) with exact `file:line` citations and concrete reproducers to your assigned report path:
- Codex: `Gojo.EncodingC/Vessel/NextRound/core_v4_audit_codex.md`
- Claude: `Gojo.EncodingC/Vessel/NextRound/core_v4_audit_claude.md`
- Agy: `Gojo.EncodingC/Vessel/NextRound/core_v4_audit_agy.md`
