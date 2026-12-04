# Core `V 4` Promotion & Cleanup Architecture Proposal — Agy

**Goal:** Promote `W-typed` (M3a) and `W-identity` (M3b) into `Gojo.Encoding/Core/Vessel/` as **VESSEL-4 (`V 4`)**, unify `Gojo.EncodingC/Vessel/{Plan,Nouns}/` onto one engine, and delete `Typed/` and `Identity/` completely — keeping 100% backwards compatibility with all `V 3` programs and all `369` existing Core tests.

---

## 1. Core Model & `V 3` Backwards Compatibility (`VesselModel.cs`, `VesselRuntime.cs`)

Existing `V 3` callers directly mutate `m.Cap.Add(4)`, `m.InitialN.Add(2)`, and `m.Pipes.Add(...)` without knowing about V4 tables. **Never use parallel `List<>` side-tables** that silently go out of sync on direct V3 mutation. Use **inline properties on `VesselPipe`/`VesselMark` + sparse dictionaries on `VesselMachine`**:

- **`VesselPipe`:** Add `public int? KindMask { get; set; } = null;` (`null` = all kinds `AllKindsMask`). `Clone()` copies `KindMask`.
- **`VesselMark`:** Add `public int? AtomKind { get; set; }`, `public int? ThresholdKind { get; set; }` (parsed from `n<c>#<k>`). `Clone()` copies both; `Stratum()` stays unchanged.
- **`VesselMachine`:**
  - `public int KindCount { get; set; } = 1;`
  - `public Dictionary<int, int[]> InitialVec { get; set; } = [];` *(sparse: absent on `K == 1` derives `[InitialN[ci]]`; on `K >= 2` required for owned finite cells with `sum == InitialN[ci]`)*
  - `public Dictionary<int, VesselCellDiscipline> CellDisciplines { get; set; } = [];` *(absent = `Bag`)*
  - `public Dictionary<int, List<VesselParcel>> InitialParcels { get; set; } = [];` *(absent = `[]`; required on `Fifo`/`Lifo` with histogram `== InitialVec[ci]`)*
  - `public Dictionary<int, int[]> ProxyKindMaps { get; set; } = [];` *(absent on equal-K = identity `[0..K-1]`)*
  - `public bool IsPlainV3 => KindCount == 1 && CellDisciplines.Values.All(d => d == VesselCellDiscipline.Bag) && ProxyKindMaps.Count == 0 && Pipes.All(p => p.KindMask is null) && Marks.All(mk => mk.AtomKind is null && mk.ThresholdKind is null);`
  - Add non-throwing `Validate(int? machineIndex = null)` + `ValidateWorld(IReadOnlyList<VesselMachine>)` returning enum-coded `VesselStructuralRefusal`.
- **`VesselMachineState`:** Add nullable `public int[][]? Vec { get; set; }` and `public List<VesselParcel>[]? Parcels { get; set; }` (remain `null` on pure `V 3` fast-path; deep-cloned when non-null).
- **Result:** Every direct V3 `Cap.Add`/`InitialN.Add`/`Pipes.Add` works unchanged with zero allocation overhead and one authoritative representation for V4.

---

## 2. Core Text Grammar (`VesselText.cs`, `VesselModel.cs` — `V 3` + `V 4`)

- **Parsing (`VesselParser.Parse` + new `VesselParser.TryParse`):**
  - Accept `V 3`, `V 4`, and headerless programs. Support `#K` on `M`, vector `C 4 2,1`, inline ordered `C 4 F [1#0,2#1]` / `C 4 L [1,2]` / `C 4 F []`, inline bound proxy kind map `C 1.0 [1,0]`, pipe mask `P ... #0,2`, and typed landmark `L n0#1 2`.
  - Keep `VesselParser.Parse(string)` throwing `FormatException` on malformed text (preserving existing Core tests), and add non-throwing `VesselParser.TryParse(string, out VesselParseResult)` returning structured enum `VesselStructuralRefusal`s (never throwing).
- **Writing (`VesselText.Write` / `WriteMachine`):**
  - Emit `"V 3\n"` when `machines.All(m => m.IsPlainV3)` and emit **100% byte-identical `V 3` lines** (so zero existing Core tests or `V 3` `WorldRevisionOf` hashes change!).
  - Emit `"V 4\n"` when any machine uses a V4 feature, writing `#K`, vectors, `F`/`L [...]`, inline `C peer.lane [map]`, pipe `#mask`, and `n<c>#<k>`, preserving `p.Active ? "P " : "P~ "` and `mk.Edge`.
  - Because `VesselProject.WorldRevisionOf` hashes `VesselText.Write(machines, ticks)`, all V4 features automatically enter `WorldRevision` with zero separate revision code!

---

## 3. Core Engine (`VesselRuntime`, `VesselStitch`, `VesselEdits`, `VesselPressure`, `VesselCollapse`)

- **`VesselWorld` (`VesselRuntime.cs`):**
  - Keep the proven **pure `V 3` scalar fast-path** when `!ForceGeneral && Machines.All(m => m.IsPlainV3)` AND **one unified V4 general path** (`Bag` `_krot` + `Fifo`/`Lifo` single-mouth contiguous prefix + `_irot` `acceptOrder` + Rule B erasure + 4 bridge invariants + `o<c>` vs `q<c>` in `Exits`). Expose `internal bool ForceGeneral` so Core parity tests run the unified path against all 210 `primitives_library.md` blocks + 200 seeded worlds.
- **`VesselStitch.cs`:**
  - Extend `VesselBinding` with trailing default `IReadOnlyList<int>? KindMap = null` (100% source-compatible with positional V3 callers).
  - Add `{ get; init; }` properties on `VesselStitchResult` (`IReadOnlyList<VesselSeamKind> SeamKinds`, `IReadOnlyList<VesselStructuralRefusal> StructuredRefusals`, `IReadOnlyList<IReadOnlyDictionary<int, int>>? OldToNewParcelIds`) while keeping existing `Refusals` strings intact for V3 tests.
  - Add `VesselStitch.StitchWithRebase` and enforce `TryClassifyKindMap`, `CheckBijectionCycles`, `ValidateAllPipeDirections`, `DuplicateParcelId`, and `UnsupportedIdentityCost`.
- **`VesselEdits.cs`:**
  - Extend `TryApply` with optional trailing parameters `IReadOnlyList<VesselMachine>? allMachines = null, int machineIndex = -1` (defaulting to `m.World?.Machines` when attached) so **`@0` edits and `VesselAssemble.TryEdit`** execute full cross-machine transactional rollback (fixing M3b's `@0` gap!). Support `mask`, vector `fill`/`cell`, ordered `fill`/`cap`/`cost` guards, and taker checks on `retarget`/`add`/`spare`/`plug`/`cell`.
- **`VesselPressure.cs`:**
  - **Do NOT change `VesselPressureTrace`'s 10-arg positional constructor!** Add `{ get; init; }` properties with empty defaults (`TypedTransfers`, `UnitTransfers`, `TypedDetails`, `IdentityDetails`, `Snapshots`, `StructuralRefusals`, `QuantumWorkCapped`), populated natively by `VesselPressureRead.Record`. All existing positional callers compile unchanged.
- **`VesselCollapse.cs`:** Promote Rule A static component analyzer (`Analyze`: `CanCollapseToTyped` and `CanCollapseToK1`) directly into `Gojo.Encoding/Core/Vessel/`.
- **`VesselProjection.cs` / `VesselDiff.cs`:** Add trailing default `int? Kind = null` to `VesselLaneRef` (`ToString()` emits `M0.c1` when null, `M0.c1#0` when set). `VesselProject.Read` reads `Vec[ci][k]` (or `Unread` on coarsened/out-of-range kind) so Core `VesselDiff` natively diffs per-kind lanes without a separate `VesselTypedDiff`!

---

## 4. Unified Higher Layers (`Plan/` + `Nouns/`) & Full Retirement of `Typed/` and `Identity/`

- **Delete `Gojo.EncodingC/Vessel/Typed/` and `Gojo.EncodingC/Vessel/Identity/` completely** in this pass — leaving zero shadow engines or compatibility shims. Port all M3a (`VesselM3a*Tests.cs`) and M3b (`VesselM3b*Tests.cs`) suites directly onto Core `V 4` + unified `Plan/`/`Nouns/`.
- **Unified `Gojo.EncodingC/Vessel/Plan/`:**
  - **`VesselGoal.cs`:** Add trailing `int? Kind = null` to `VesselFlowTerm` (count clauses already gain `Kind` via `VesselLaneRef`); add `VesselParcelAtClause`, `VesselParcelDeliveredClause`, and `VesselOrderClause` as `VesselGoalClause` subtypes; add `{ get; init; } bool IdentityErased` on `VesselGoalTermDiff`.
  - **`VesselCertify.cs`:** One metered `VesselCertify.Path` handling all clauses (`Count`/`Flow`/`Word`/`Phase`/`Expectation`/`Passivity`/`ParcelAt`/`ParcelDelivered`/`Order`) over `VesselPressureRead.Record`, enforcing Fiat, inert-actor, open-slot, erasure, `WorldRefusalCount`, `StructuralRefusals`, and `QuantumWorkCapped`.
  - **`VesselPlanner.cs`:** One bounded `PlanRecordingMeter` planner combining M1 scalar anchors + M3a `RoomTakenByOtherKind`/contamination anchors + M3b `HeadBlocked`/buried-LIFO (`@(d+1)` spare + `retarget`/`add`) anchors.
- **Unified `Gojo.EncodingC/Vessel/Nouns/`:**
  - **`VesselFacetSlice.cs`:** Add trailing `IReadOnlyList<int>? KindMap = null` to `VesselSlicePort`; `VesselFacetSlice.Drivers` stays `IReadOnlyList<VesselMachine>` (now V4-native!).
  - **`VesselHarness.cs`:** One harness using `VesselStitch.StitchWithRebase`, classifying `IdentitySwap` (kind mapped in target coordinates!) + `Contamination` + `Rupture` + `ExteriorLoss` + `ProtectedDeviation` with stripped control probes and full `CallerUntouched`.
  - **`VesselBodyKey.cs`:** One canonical key incorporating `KindCount`, `CellDisciplines`, `ProxyKindMaps` (including implicit identity on bound proxies), `Pipe.KindMask`, `Mark.{AtomKind,ThresholdKind,Edge}`, `_krot` kind-symmetry law, `O(N)` positive-ID alpha-renaming (`0` fixed), `ComputeWithBindings`, and `U:{Guid}` cap fallback on both `Structure` and `State`.
  - **`VesselRoleInduction.cs`:** One S+/S- induction engine unifying M2 + M3a (`ReachKind`, `LeakKind`, `SharedRoomClog`) + M3b (`OrderPreserving`, `OrderReversing`, `IdentityErasing`, `HeadBlocking`) atoms — **executing probes strictly via `VesselCertify.Path`** (never calling `VesselPressureRead.Record` directly from `Nouns/`, honoring `VesselM2HygieneTests`'s sole-judge gate!).

---

## 5. Pitfalls, Migration Order & Verification Gates

### Concrete Pitfalls to Guard
1. **`VesselM2HygieneTests.cs` (`:12-32, 81-83`):** Hardcodes the 18 V3 Core SHA-256 hashes (update to lock V4 Core files after promotion) AND forbids `VesselWorld`/`VesselPressureRead.Record` in `Nouns/` (keep `Nouns/` strictly behind `VesselCertify.Path`!).
2. **`VesselAssembly.cs` (`Reopen` & `TryEdit`):** `Reopen` must clear/restore `ProxyKindMaps` alongside `Proxy` when reopening seams; `TryEdit` must pass `assembly.Machines` + `machineIndex` into `VesselEdits.TryApply` so cross-machine V4 invariants hold.
3. **`VesselMachine.Clone()` & `VesselVerifier.{RelabelCheck,ReorientCheck}`:** Must preserve all V4 dictionaries/masks/parcels; `RelabelCheck` must remap `InitialVec`/`CellDisciplines`/`InitialParcels`/`ProxyKindMaps`/`Mark.{AtomCell,ThresholdCell}` keys when permuting cells!
4. **`VesselPressureTrace` & `VesselStitchResult` ABI:** Add new V4 fields strictly as `{ get; init; }` properties (or trailing defaults) so zero existing positional constructors/deconstructions break.
5. **`VesselDualCheck.cs`:** Re-verify `CanonicalRevision` and `CheckHarnessDual` against V4 `VesselText.Write` and `StitchWithRebase`.
6. **Core Independence (`Gojo.Encoding/Core/README.md`):** Zero experiment dependencies (`Plan/`/`Nouns/` stay in `Gojo.EncodingC`); Core `V 4` gets its own standalone tests in `Tests/Gojo.Encoding.Core.Tests/` (`VesselV4CoreTests.cs`).

### Clean 4-Step Migration Order
1. **Step 1 — Core `V 4` (`Gojo.Encoding/Core/Vessel/`):** Extend `VesselModel`, `VesselText`, `VesselStitch`, `VesselAssembly`, `VesselRuntime`, `VesselEdits`, `VesselProjection`/`VesselDiff`, `VesselPressure`, and add `VesselCollapse` + `Tests/Gojo.Encoding.Core.Tests/VesselV4CoreTests.cs`. Gate: all `369` existing Core tests pass unmodified + new Core V4 + `ForceGeneral` parity tests pass.
2. **Step 2 — Unified `Plan/` (`Gojo.EncodingC/Vessel/Plan/`):** Extend `VesselGoal`, `VesselCertify`, `VesselPlanner` to handle V4 natively.
3. **Step 3 — Unified `Nouns/` (`Gojo.EncodingC/Vessel/Nouns/`):** Unify `VesselFacetSlice`, `VesselHarness`, `VesselBodyKey`, `VesselRoleInduction`, `VesselDualCheck`.
4. **Step 4 — Port M3a/M3b Tests, Retire `Typed/` & `Identity/`, Update Hygiene Lock:** Port `VesselM3a*Tests.cs` and `VesselM3b*Tests.cs` to Core `V 4` + unified `Plan/`/`Nouns/`, delete `Typed/` and `Identity/`, update `VesselM2HygieneTests` Core SHA-256 lock + `Gojo.Encoding/Core/Vessel/README.md`.

### Hard Exit Gates Before Declaring Core `V 4` Done
- `dotnet test Gojo.slnx`: **100% green** (all `369` original Core tests unmodified + new Core `V 4` tests + all M1/M2/M3a/M3b tests ported, `0` warnings in `Vessel/`).
- **Forced-General Parity:** `VesselWorld { ForceGeneral = true }` matches pure `V 3` scalar fast-path bit-for-bit across all `210` `primitives_library.md` blocks + `200` seeded `K = 1..4` worlds.
- **Hygiene & Freeze:** Zero `Typed/` or `Identity/` files remaining; Core `V 4` SHA-256 locked; `Gojo.Encoding` has zero dependency on `Gojo.EncodingC`; zero floats/`Math.`, zero English domain tags, zero refusal-string parsing, and `Nouns/` sole-judge gate intact.
