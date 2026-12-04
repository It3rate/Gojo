# Core `V 4` Promotion & Cleanup Architecture Review

**Repo state:** Commit `5ed075b9` (`973 / 973` tests passing: `369` Core + `604` EncodingC; `48 / 48` blind sanity decodings passed).

## Goal
Promote our proven incubated **Milestone 3a (`W-typed`)** and **Milestone 3b (`W-identity`)** layers cleanly into **Core (`Gojo.Encoding/Core/Vessel/`)** as **VESSEL-4 (`V 4`)**, and unify the higher layers (`Gojo.EncodingC/Vessel/Plan/` and `Gojo.EncodingC/Vessel/Nouns/`) onto **one clean engine** — retiring the redundant `Typed/` and `Identity/` side-car stacks — while keeping **100% backwards compatibility** with every existing `V 3` program and all `369` existing Core tests.

We want this base to be **rock-solid, lean, and clean** before we move into the "Little Words" assessment and structural memory/retrieval (`W-mobile` / `W-belief`).

## 5 Specific Design Decisions — Give Concrete, Opinionated Recommendations

1. **Core Model & `V 3` Backwards Compatibility (`VesselModel.cs`, `VesselMachine`, `VesselMachineState`):**
   - Existing `V 3` code and tests directly construct `new VesselMachine()` and mutate `m.Cap.Add(4)`, `m.InitialN.Add(2)`, `m.Pipes.Add(...)`.
   - How should `KindCount`, `InitialVec`, `CellDisciplines`, `InitialParcels`, `Pipe.KindMask`, `ProxyKindMaps`, `TypedMarks`, and `VesselMachineState.{Vec, Parcels}` be stored/normalized so:
     - `V 3` direct mutation never goes out of sync or throws, AND
     - `V 4` typed/ordered models have a single clean source of truth?
2. **Core Text Grammar (`VesselText.cs` — `V 3` + `V 4`):**
   - Should `VesselParser.Parse` accept both `V 3` and `V 4` (and omit-header), supporting `#K`, `C 4 2,1`, `C 4 F [1#0,2#1]`, `C 4 L [1,2]`, `C 1.0 [1,0]`, `P ... #0,2`, `L n0#1 2`?
   - How should `VesselWriter.Write` preserve 100% byte-identical output for existing `V 3` machines (so zero existing Core tests break)?
   - Should `VesselParser.Parse` still throw on malformed `V 3` (if existing Core tests expect `FormatException`) while adding a non-throwing `TryParse` returning structured `VesselParseResult` with enum-coded refusals? (Check `VesselCoreTests.cs`!)
3. **Core Engine (`VesselRuntime.cs`, `VesselStitch.cs`, `VesselEdits.cs`, `VesselPressure.cs`, `VesselCollapse.cs`):**
   - Keep a fast-path scalar loop for pure `V 3` (`K == 1`, all `Bag`, no `ProxyKindMaps`) inside `VesselWorld`, or run one unified loop with a `forceGeneral` flag for differential testing?
   - How should `VesselStitch.Stitch` extend `VesselBinding` (`KindMap`), `VesselStitchResult` (enum refusals alongside existing string reasons for `V 3` tests), and `StitchWithRebase`?
   - How should `VesselPressureRead.Record` extend `VesselPressureTrace` (adding `TypedTransfers`, `UnitTransfers`, `TypedDetails`, `IdentityDetails`, `Snapshots`, `StructuralRefusals`, `QuantumWorkCapped`) without breaking existing `VesselPressureTrace` positional record callers? (Hint: check all callers of `new VesselPressureTrace(...)` and `VesselPressureTrace`!)
4. **Unified Higher Layers (`Plan/` + `Nouns/`) & Retirement of `Typed/` and `Identity/`:**
   - Look closely at `Gojo.EncodingC/Vessel/Plan/` (`VesselGoal.cs`, `VesselCertify.cs`, `VesselPlanner.cs`) and `Gojo.EncodingC/Vessel/Nouns/` (`VesselHarness.cs`, `VesselBodyKey.cs`, `VesselRoleInduction.cs`, `VesselFacetSlice.cs`, `VesselDualCheck.cs`, `VesselNoun.cs`).
   - What is the cleanest way to unify `VesselGoalClause` (adding optional `Kind` on Count/Flow + `VesselParcelAtClause` / `VesselParcelDeliveredClause` / `VesselOrderClause`), `VesselCertify`, `VesselPlanner` (M1 + M3a + M3b anchors in one planner!), `VesselHarness` (M2 + M3a `Contamination` + M3b `IdentitySwap` in one harness!), `VesselBodyKey` (one canonical key with `CellDisciplines`, `_krot` law, `O(N)` parcel alpha-renaming, `ComputeWithBindings`), and `VesselRoleInduction` (M2 + M3a + M3b atoms)?
   - Should `Typed/` and `Identity/` be deleted completely in this pass (with all M3a/M3b tests ported directly to Core `V 4` + unified `Plan/`/`Nouns/`), or should any thin compatibility piece remain?
5. **Pitfalls & Verification Gates:**
   - Check `VesselCoreTests.cs`, `VesselDiffTests.cs`, `VesselTests.cs`, `VesselM2HygieneTests.cs`, `VesselProjection.cs`, `VesselDiff.cs`, `VesselOperators.cs`, `VesselExpectation.cs`, `VesselRefine.cs` for any subtle traps (e.g., `VesselDiff` / `VesselProject` / `VesselMachine.Clone()` / `VesselEdits.TryApply` / `VesselWorldRevision` hashing!).
   - What exact verification gates must hold before we declare Core `V 4` done?

## Output
Write a concise, concrete architectural proposal (≤ 150 lines — focus on exact pitfalls, clean APIs, and migration order) to your assigned output file. Do NOT edit any source files.
