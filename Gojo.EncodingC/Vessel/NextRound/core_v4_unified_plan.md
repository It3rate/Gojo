# Core VESSEL-4 (`V 4`) Promotion & Cleanup Blueprint

**Baseline:** Commit `5ed075b9` (`973 / 973` tests passing; `48 / 48` blind sanity decodings passed).
**Arena Consensus:** Unanimous **3–0** across [Codex](core_v4_plan_codex.md), [Claude](core_v4_plan_claude.md), and [Agy](core_v4_plan_agy.md).

## 1. Core `V 4` Architecture (`Gojo.Encoding/Core/Vessel/`)
1. **Inline + Sparse Model (Zero Parallel Lists):**
   - `VesselPipe.KindMask` (`int?`, `null` = all local kinds).
   - `VesselMark.AtomKind`, `VesselMark.ThresholdKind` (`int?`).
   - `VesselMachine`: `KindCount = 1`, sparse `Dictionary<int, int[]> InitialVec`, sparse `Dictionary<int, VesselCellDiscipline> CellDisciplines` (absent = `Bag`), sparse `Dictionary<int, List<VesselParcel>> InitialParcels`, sparse `Dictionary<int, int[]> ProxyKindMaps`, `IsPlainV3`, non-throwing `Validate` / `ValidateWorld`.
   - `VesselMachineState`: nullable `int[][]? Vec`, `List<VesselParcel>[]? Parcels`.
   - Direct V3 mutations (`m.Cap.Add(4); m.InitialN.Add(2); m.Pipes.Add(...)`) stay 100% valid with zero parallel list drift.
2. **Unified `V 3` / `V 4` Grammar (`VesselText.cs`, `VesselModel.cs`):**
   - `VesselParser.TryParse(string, out VesselParseResult)` (non-throwing, enum-coded `VesselStructuralRefusal`) + `VesselParser.Parse(string)` throwing facade preserving all V3 Core tests.
   - `VesselText.Write` / `WriteMachine`: **100% byte-identical `V 3`** when `machines.All(m => m.IsPlainV3)` (preserving every V3 test and `WorldRevisionOf` hash!); emits `V 4` with `#K`, vectors, `F`/`L [...]`, `C p.l [map]`, `#mask`, `n<c>#<k>`, `p.Active ? "P " : "P~ "` otherwise.
3. **Unified Core Engine (`VesselRuntime`, `VesselStitch`, `VesselAssembly`, `VesselEdits`, `VesselProjection`, `VesselPressure`, `VesselCollapse`):**
   - `VesselWorld` retains the pure `V 3` scalar fast-path (`!ForceGeneral && IsPlainV3`) alongside one unified V4 general executor (`Bag` `_krot`, `Fifo`/`Lifo` single-mouth prefix, `_irot` `acceptOrder`, `ExitOrdinal`, Rule B erasure, 4 bridge invariants, `o` vs `q`, per-component quantum cap), gated by `ForceGeneral` differential parity tests.
   - `VesselBinding` / `VesselPartBinding` get trailing `KindMap = null`; `VesselStitch` adds `StitchWithRebase`, `SeamKinds`, `StructuredRefusals`, `OldToNewParcelIds`, and `Reopen` kind-map restoration while keeping legacy `Reason` strings intact.
   - `VesselEdits.TryApply` accepts trailing `scope` + `machineIndex` so `@0` edits and `VesselAssemble.TryEdit` run full cross-machine transactional validation & rollback.
   - `VesselPressureTrace` keeps its 10-arg positional constructor untouched and adds `{ get; init; }` V4 properties (`TypedTransfers`, `UnitTransfers`, `TypedDetails`, `IdentityDetails`, `Snapshots`, `StructuralRefusals`, `QuantumWorkCapped`).
   - `VesselLaneRef` adds trailing `int? Kind = null` for native Core per-kind projection and diffing.
   - `VesselCollapse` promotes Rule A static component analysis into Core.
4. **Unified Higher Layers (`Gojo.EncodingC/Vessel/{Plan,Nouns}/`) & Full Retirement of `Typed/` and `Identity/`:**
   - Unify `VesselGoal`, `VesselCertify`, `VesselPlanner` (`Plan/`) and `VesselFacetSlice`, `VesselHarness`, `VesselBodyKey`, `VesselRoleInduction`, `VesselDualCheck` (`Nouns/`, preserving the sole-judge gate behind `VesselCertify.Path`!) directly on Core `V 4`.
   - Port all M3a (`VesselM3a*Tests.cs`) and M3b (`VesselM3b*Tests.cs`) tests onto Core `V 4` + add standalone Core `V 4` tests in `Tests/Gojo.Encoding.Core.Tests/VesselV4CoreTests.cs`.
   - Delete `Gojo.EncodingC/Vessel/Typed/` and `Gojo.EncodingC/Vessel/Identity/` completely once every gate is 100% green, and update `VesselM2HygieneTests` to SHA-lock the promoted Core `V 4` files.
