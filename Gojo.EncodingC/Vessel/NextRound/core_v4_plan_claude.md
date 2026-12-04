# Core `V 4` Promotion Proposal — Claude

**Baseline:** `5ed075b9`. **Thesis:** typed and identity data is optional and stored right next to the object it belongs to (the pipe, mark or cell). A pure `V 3` machine then has *no V4 state at all*, so it cannot fall out of sync. The existing scalar `VesselWorld` stays as the `V 3` oracle, and the promoted M3b loop becomes the one general engine.

## 0. Traps found in the code (they shape everything below)

- **T1 — Core files are SHA-locked.**
  - `VesselM2HygieneTests.All18CoreVesselFiles_AreUntouched_AndSha256Locked` (`VesselM2HygieneTests.cs:12,54`) fails on the first Core edit.
  - `VesselM3bDiscoveryHygieneTests.L3a` (`:17,198`) locks `Typed/`.
  - Both must be retired *deliberately in the same commit* that touches each area. Replace them with a new lock: a golden-hash gate over the V3 corpus (§5).
- **T2 — `WorldRevisionOf` and `Revision` are FNV-1a over `VesselText.Write`** (`VesselProjection.cs:282-322`).
  - Any V4 field the writer omits makes two different worlds share a revision, which aliases their evidence.
  - Today's Typed/Id writers already omit `ProxyKindMaps`.
  - Rule: **every** V4 field must round-trip through `Write`, and V3 output must stay byte-identical.
- **T3 — `VesselMachine.Clone()` drops `Jumps`** (`VesselRuntime.cs:25-37`). Any new field is likely to be dropped the same way. Add a reflection test: every public settable property survives `Clone()` and `Parse(Write(m))`.
- **T4 — Core tests assert English stitch reasons** (`VesselCoreTests.cs:90,94`, e.g. `"reader into a taker"`). Keep `Reason` unchanged, and add the enum *beside* it.
- **T5 — `VesselPressureTrace` is a 10-field positional record.** It is constructed in Core (6 sites) and in `Typed/`/`Identity/` (≈14 sites, all retired). Do not insert fields in the middle.
- **T6 — `VesselEdits` verbs mutate list positions** (`add`, `spare`, `cell`, `retarget`, `plug`).
  - A parallel `PipeMask` list (the current Typed design) goes out of sync on `add`.
  - Per-cell side lists go out of sync when V3 code does `m.Cap.Add(4)`.
- **T7 — The `VesselDiff` and `VesselProject` lanes are scalar counts.**
  - A Lifo reorder with unchanged counts produces an **empty diff**, so M1 planners think nothing happened.
- **T8 — `VesselVerifier.RelabelCheck` / `ReorientCheck` permute cells and flip orientation.**
  - Any map keyed by cell (disciplines, vectors, parcels, kind maps) must be permuted too, or V4 programs fail the checks spuriously.
- **T9 — Open defects from my M3b audit must not be ported as-is:**
  - **C1/H1:** parcel references need their owning part.
  - **H2:** negative `Delivered` with erasure.
  - **H3:** @0 edit scope.
  - **H4:** planner `MaxSteps` budget.
  - **H5:** swap witness.
  - **M4:** `OrderHeld` emits `ShortAtSource`.

## 1. Core model and V3 compatibility

**Placement: put each piece of data on the object it describes, and make every piece optional.**

```csharp
// VesselMachine
public int KindCount { get; set; } = 1;
public Dictionary<int, VesselCellSpec> CellSpecs { get; set; } = [];        // sparse, keyed by cell like Proxy
public Dictionary<int, int[]> ProxyKindMaps { get; set; } = [];             // keyed like Proxy; 'plug' clears it

public sealed record VesselCellSpec(VesselCellDiscipline Discipline, int[]? Vec, IReadOnlyList<VesselParcel>? Parcels);

// VesselPipe
public int? KindMask { get; set; }     // null = all kinds

// VesselMark
public int? AtomKind { get; set; }     // L n0#1 2
public int? ThresholdKind { get; set; }

// VesselMachineState
public int[][]? Vec { get; set; }
public List<VesselParcel>[]? Parcels { get; set; }   // null on the V3 path
```

**How this stays consistent:**
- **Source of truth.**
  - `InitialN[c]` is always the cell's total.
  - `CellSpecs[c]` is present only when cell `c` has a kind vector or is ordered.
  - A missing spec means Bag with `vec = [InitialN[c], 0, …]`.
  - So `m.Cap.Add(4); m.InitialN.Add(2)` cannot go out of sync. There is nothing parallel to grow.
- **Masks.** `KindMask` lives on the pipe, so it moves with `add`, `retarget` and `Clone`, which fixes T6.
- **Normalization.** It happens once, in `VesselMachine.Normalize(out refusals)`, called at world construction. It checks:
  - `sum(Vec) == InitialN`;
  - the parcel histogram equals `Vec`;
  - parcel count ≤ cap;
  - proxy and `*` cells are Bag;
  - `Cost == 1` on any ordered endpoint, resolved through the full world scope.
  
  Problems become enum refusals (`VesselModelRefusalKind`) and never exceptions.
- **`IsVessel3`** ⇔ `KindCount == 1`, no `CellSpecs`, no `KindMask`, no `ProxyKindMaps`, and no kinded marks. It gates the writer and the fast path.
- **Naming.** Drop the `Typed`/`Id` prefixes in Core: `VesselParcel`, `VesselCellDiscipline`, `VesselUnitTransfer`, `VesselKindTransfer`.

## 2. Text grammar

- **One grammar, one parser.**
  - `VesselParser.TryParse(string) → VesselParseResult(VesselProgram? Program, IReadOnlyList<VesselParseRefusal> Refusals)`, with an enum `VesselParseRefusalKind`.
  - `Parse` = `TryParse` that throws `FormatException(first.Message)` when refusals exist. This keeps every existing throw-path test.
  - The header `V 3`, `V 4` or nothing is accepted. The header is advisory: content decides.
  - `V 3` with V4 tokens is a refusal (`VersionTokenMismatch`), so mixed corpora fail loudly.
- **Tokens:**
  - `M #K`
  - `C cap v0,v1`
  - `C cap F|L [id#k,…]`
  - `C p.l [map]`
  - `P … #k,k`
  - `L n<c>#k mark`
  
  The parcel-list and kind-map parsers come from `VesselIdText`. They are absorbed so that no second lowering pass remains.
- **Writer.**
  - If every machine `IsVessel3`, call the *untouched* existing `WriteMachine` and emit `V 3`. That is byte-identical by construction.
  - Otherwise emit `V 4` and write every V4 field, including `ProxyKindMaps`, which fixes T2.
  - Golden gate: `Write(Parse(x)) == WritePre(x)` for the entire V3 library and the test corpus.

## 3. Engine

- **Two loops, one entry point.**
  - `VesselWorld` keeps today's scalar loop for `IsVessel3` worlds. It is the oracle behind the 369 tests, so do not rewrite it.
  - The general loop is the promoted `VesselIdRuntime`: Bag offer equals the M3a typed offer, plus a single mouth and the head prefix for ordered cells.
  - `VesselWorld.Create(machines, options: new VesselRunOptions(ForceGeneral: bool))`. `ForceGeneral` exists only for differential gates.
- **Fix the audit's M1 lesson.** Both loops must apply edits through **one** gate, `VesselEdits.TryApply(m, edit, scope, out VesselEditRefusal)`.
  - `scope` is the full machine list, including @0 edits, which fixes H3.
  - Ordered-cell checks (`fill`, `cap`, `cost`, `plug` re-validation) are no-ops when `IsVessel3`.
  - The `string refusal` overload stays as is.
- **Stitch.**
  - `VesselBinding(..., bool AllowOpposed = true, IReadOnlyList<int>? KindMap = null)`. Appending an optional parameter is source compatible; no call site deconstructs `VesselBinding`.
  - `VesselStitchRefusal(int Binding, string Reason, VesselStitchRefusalKind Kind = VesselStitchRefusalKind.Structural)`.
  - `VesselStitchResult(..., IReadOnlyList<IReadOnlyDictionary<int,int>>? ParcelRebase = null)`. There is one `Stitch`, which always rebases when it sees positive IDs; this replaces a separate `StitchWithRebase`.
  - `Reopen` must restore `CellSpecs`, `ProxyKindMaps` and parcel IDs, via the inverse rebase kept in `VesselStitchWitness`.
- **Pressure.**
  - Keep `VesselPressureTrace`'s 10 positional fields and add **one** trailing optional field, `VesselPressureExtras? Extras = null`. It holds:
    - `TypedTransfers`, `UnitTransfers`, `TypedDetails` and `IdentityDetails`;
    - `Snapshots`, `StructuralRefusals` and `QuantumWorkCapped`.
  - V3 traces carry `Extras = null`, so existing record equality and callers are unchanged.
  - Add `OrderHeld` to the set of reasons that suppress `ShortAtSource` (fixes M4).
  - Scope the quantum cap per component, not globally (the audit's L1).
- **Collapse.** There is one `VesselCollapse`. The Rule A component flag treats a component as non-collapsible when it has an ordered cell, an identity clause, or a normalization issue.

## 4. Higher layers: unify, then delete `Typed/` and `Identity/` completely

- **Goals** (`Plan/VesselGoal.cs`):
  - `VesselCountClause(..., int? Kind = null)` and the flow clause gain `int? Kind = null`.
  - New `VesselParcelAtClause`, `VesselParcelDeliveredClause` and `VesselOrderClause` derive from `VesselGoalClause`.
  - Parcels are referenced through `VesselParcelRef(int Part, int Id)`, never a bare `int`, which fixes C1/H1 structurally.
  - Negative `Delivered` counts erasing crossings (H2).
- **Certify.**
  - One evaluator switch over clause types.
  - Refusal guards are unified: `WorldRefusalCount`, `StructuralRefusals`, `QuantumWorkCapped` and inert actors.
- **Planner.**
  - One `VesselPlanner` with ordered **anchor families** selected by the pressure kinds present:
    - M1 scalar: room, source, gate, spare;
    - M3a: `KindAbsentAtSource` and `RoomTakenByOtherKind`;
    - M3b: `HeadBlocked` and buried-parcel staging.
  - The budget counts setup edits separately, and default `MaxSteps` is 6 (H4).
  - Over-budget candidates are reported, never silently dropped.
- **Harness.**
  - One `VesselBreakKind` enum: existing kinds plus `Contamination`, `IdentitySwap` and `IdentityErased`.
  - The swap witness requires a *witnessed arrival* in resolved owner coordinates, with kinds mapped through the seam (H5).
- **BodyKey.**
  - One key. For an `IsVessel3` body it emits **exactly today's string**, guarded by a golden test, so stored keys and equivalence classes are unchanged.
  - Otherwise it appends disciplines, the `_krot` law, O(N) first-occurrence parcel alpha-renaming, and `ComputeWithBindings`.
  - Ties also break on mapped goal handles (the audit's M-BodyKey finding).
- **RoleInduction and Discovery.** Union the atom sets: M2, plus M3a kind atoms, plus M3b order and erasure atoms. The K≤2 cap stays explicit. Discovery filters to the probe's own IDs (the audit's M5).
- **Deletion policy.** Delete `Typed/` and `Identity/` **completely**, with no shim types. Before deleting, capture their behaviour as a **golden corpus**: canonical trace text plus FNV hashes for the library, 200 seeded worlds, all M3a/M3b fixtures and the 48 blind encodings. Commit it under `Tests/…/Golden/`. The corpus, not the code, is the retained oracle.

## 5. Migration order: each step is a green commit

0. **Capture goldens.** Use the pre-V4 `Write` and revisions for the V3 corpus, and the Typed/Id traces for the V4 corpus. Add the Clone/Write reflection test, which fails today on `Jumps` (T3); fix it first.
1. **Model** fields, `Normalize` and `IsVessel3`. Retire the T1 SHA-lock and replace it with the V3 golden-hash gate.
2. **Text:** `TryParse` and the V4 writer; run the round-trip gates.
3. **Edits** with scope, and **Stitch** with `KindMap` and rebase; then `Reopen`.
4. **General loop** and `Extras`. Run the differential gate: `ForceGeneral` must be bit-identical to the scalar loop.
5. **Projection and Diff.** Add kinded lanes `n<c>#k` and an ordered-sequence lane, so a reorder produces a delta (T7). Extend `RelabelCheck` and `ReorientCheck` (T8).
6. **Plan and Nouns** unification, with the regression tests for audit items C1, H1–H5 and M4.
7. Port the M3a/M3b tests to Core. Delete `Typed/` and `Identity/`. Check that the golden corpus reproduces.
8. Update `Core/Vessel/README.md` (grammar, limits, provenance), the canonical prompt and the design notes together (per AGENTS.md).

## 6. Done gates (all must hold)

1. **Core tests.** All 369 pass **without editing any Core test file**.
2. **EncodingC tests.** Every EncodingC test passes. Merged or removed tests are listed with the golden case that replaces each one.
3. **V3 byte identity.** `Write` and `WorldRevisionOf` are byte- and hash-identical to the step-0 goldens for every V3 program.
4. **Differential.** `ForceGeneral` is bit-identical to the scalar loop: events, transfers, snapshots, refusals and `Extras`-free fields. This covers the library plus ≥200 seeded Bag worlds *including* gates, `neg`, `use`, spares, `*`, proxies, and the edits `reverse`/`plug`/`retarget`/`cell`/`add`.
5. **V4 golden reproduction.** Every Typed/Id golden trace is reproduced exactly, or an explained diff is attached for each item that the audit fixes intentionally changed.
6. **Round trip.** `Parse(Write(m))` gives a structurally equal model for every V4 fixture, and `Clone()` completeness holds by reflection.
7. **Hygiene.** No `Math`, floats or refusal-string parsing in Core V4 code. No remaining `Typed`/`Identity` namespaces. Every new limit is a named constant, such as `MaxKinds` and `MaxQuantumWorkPerTick`.
8. **Blind 48.** All 48 encodings re-parse through Core `TryParse` with the same verdicts and traces.
