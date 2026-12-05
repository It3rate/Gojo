# Milestone 4B Arena — Core `VESSEL-5` + Readings/Plan Integration + Start-to-End Event Paths

**Baseline:** Commit `8e7fc892` (Core `VESSEL-4` + Milestone 4A, **1,030 / 1,030 tests passing**).  
**Approved Design Spec:** `Gojo.EncodingC/Vessel/NextRound/m4b_design_synthesis.md` (unanimously converged across Round 1 & Round 2 + all three user scope approvals locked below).

---

## 1. Locked User Scope Approvals (Non-Negotiable)

1. **Recipes are Bag-only in Core `V 5`** (owned finite Bag cells only — ordered cells, proxies, and `*` are refused with structured refusals).
2. **Hold-at-rest cycle guard:** Moving a carrier into a container whose ancestor chain contains any moving carrier waits one tick (`HoldInMotion`).
3. **View gates on published sockets (`K`) only** (blank-only `AllMask` + explicit `KOccluded` state bitset; Sally–Anne false belief works via explicit observer memory cells gated on `?K0:...`).

---

## 2. Deliverable 1 — Core `VESSEL-5` (`Gojo.Encoding/Core/Vessel/`)

Add `VesselV5Types.cs` (records, enums, limits) and additive edits to existing Core Vessel files (`VesselModel.cs`, `VesselText.cs`, `VesselRuntime.cs`, `VesselRuntimeV4.cs`, `VesselEdits.cs`, `VesselPressure.cs`, `VesselStitch.cs`, etc.) while keeping **100% bit-for-bit backwards compatibility** for all `V 2`, `V 3`, and `V 4` programs (existing `IsPlainV3` scalar fast-path and `V 4` text writer output unchanged when no V5 features are present).

### 2.1 Wall 1 — Parcel-Backed Ride-Along Holds (`W1`)
- **Model:** Sparse `Dictionary<int, int> Holds` on `VesselMachine` (`localOwnedFiniteCell -> positiveCarrierParcelId`).
- **DSL (`V 5`):** Optional trailing `^<carrierId>` suffix on owned finite cell lines: e.g. `C 8 F [1,2] ^9` or `C 3 2,0 ^9`. (Never `@<id>`, which collides with `VesselEdits.Split`'s `@<tick>`.)
- **Rebase & Clone:** `VesselMachine.Clone()` clones `Holds`; `VesselStitch` / `StitchWithRebase` alpha-renames `Holds` carrier IDs together with parcel IDs; `VesselText.Write` emits `V 5` and `^<id>` only when V5 features are used.
- **Live edits:** `hold <cell> <id>` and `hold <cell> -` (detach), validated for scope/cycles and classified as `Containment` (Fiat — forbidden in planner paths, allowed in probes/setup).
- **Structural refusals (`VesselStructuralRefusalKind`):**
  - `InvalidHold` (proxy, exterior `*`, or out-of-range cell),
  - `UnknownCarrier` (`id <= 0`, or carrier parcel is not live in an ordered cell in scope),
  - `CarrierCycle` (static cycle at parse/stitch/edit time),
  - `ContainmentDepth` (`> VesselLimits.MaxCarrierDepth = 8`, accounting for full subtree height).
- **Shared Core Containment Helpers (`VesselContainment`):**
  - `Chain(snapshot, machine, cell)` — ordered ancestor cells from immediate host upward,
  - `InRegion(snapshot, machine, cell, regionMachine, regionCell)` — true iff equal or ancestor at any depth,
  - `Members(snapshot, machine, regionCell)` — all cells currently equal to or carried inside `(machine, regionCell)` at any depth.
- **Membership landmark (`VesselMarkKind.InRegion`):**
  - Syntax: `L in <cell> <regionCell>` (works on local or bound proxy cells, relabel-invariant under cell permutation, works on arbitrary bidirectional corridors & spare graphs!).
  - Word semantics: `After (+)` iff `<cell>` is in `<regionCell>` at any depth; `Before (-)` iff grounded elsewhere; `AllMask (?)` iff either endpoint is an unbound formal proxy or carrier isn't live.
- **Tick semantics (Phase 3 Offer/Accept/Move):**
  - **Hold-at-rest:** After computing raw offers, let `Moving` be the set of all carrier IDs (IDs appearing in any `Holds` value) present in any offer sequence. Hold (truncate ordered offer prefix before `Accept`) any carrier unit whose destination is a hold whose start-of-tick `Chain` contains any member of `Moving` → emit `VesselIdPressureKind.HoldInMotion`.
  - **Depth guard:** Hold any carrier unit where `destDepth + movingCarrierSubtreeHeight > MaxCarrierDepth` → emit `VesselIdPressureKind.ContainmentDepth`.
  - **Erasure guard:** Block any carrier unit whose transfer would erase its identity (into Bag, `*`, or coarsened seam) → emit `VesselIdPressureKind.CarrierErasureHeld`.
  - **O(1) ride-along:** Moving carrier `#9` transfers ONLY `#9` (1 `VesselUnitTransfer`, 0 descendant crossings). Contents stay untouched in their holds.
  - **Bridge invariant `I-e`:** After Move and Recipes, every hold's carrier is live and the containment graph is acyclic.
  - `VesselMachineTopology` records `Holds` per tick.

### 2.2 Wall 2 — Per-Observer View Gates (`W2`, Sockets Only)
- **Model:** Sparse `Dictionary<int, List<VesselGate>> SocketGates` on `VesselMachine` (`socketIndex -> gates`).
- **DSL (`V 5`):** `K <peer>.<lane> [?<ref>:<set>]...` (e.g. `K 0.0 ?L0:0`). Gate refs may name only the observer's own `L`, `G`, or previous-tick `K` (`InvalidViewGate` structural refusal on out-of-range ref).
- **Live edits:** `gate K<j> <gate>` and `ungate K<j>` (classified as `View | Wiring`, NOT `Actuation` — setup/rewiring only, never free in `Live` planner!).
- **Tick semantics (`Init`, `SampleSocket`, and Phase 7 `Gather`):**
  - Snapshot peer port words and observer's pre-gather `prevK`.
  - Evaluate each view gate on the observer's just-judged `L`/`G` or `prevK`.
  - **Critical rule:** If ANY gate operand is unread (`AllMask`, **regardless of `Certain`**!) OR fails `VesselWords.Holds(support, g.Mask, g.Certain)`:
    - Set `K[j] = VesselWords.AllMask` (**never** false zero!),
    - Set bit `j` in `VesselMachineState.KOccluded` (sparse `int` bitset, `0` when none occluded),
    - Record `VesselViewDetail(Tick, ObserverMachine, Socket, GateIndex, GateRef, GateSupport, GateUnread, PeerMachine, PeerLane)` on `VesselPressureTrace`.
  - Producer and all other observers are completely untouched.

### 2.3 Wall 3 — Atomic Local Recipes (`W3`, Owned Finite Bags Only)
- **Model:** `VesselRecipeTerm(int Cell, int Kind, int Count)` (`Count >= 1`), `VesselRecipe(Inputs, Outputs, Width = 1, Gates, Spare, Active, Recruit)`, `List<VesselRecipe> Recipes` on `VesselMachine`.
- **DSL (`V 5`):**
  ```text
  R  <in1>[+<in2>...] -> <out1>[+<out2>...] [<width>] [?gate]...
  R~ <in1>[+<in2>...] -> <out1>[+<out2>...] [<width>] [?gate]... [^trigger]...
  ```
  where each term is `<cell>[#<kind>][:<count>]` (omitting `#<kind>` is allowed only when `K == 1` and means `#0`; omitting `:<count>` means `:1`). Empty output side (`-> -`) may be supported or refused cleanly — inputs MUST be non-empty.
- **Structural refusals:** `RecipeOnProxy`, `RecipeExteriorRefused`, `RecipeOnOrdered`, `InvalidRecipe` (empty inputs, `Count <= 0`, `Width <= 0`, out-of-range cell/kind, bare untyped term on `K >= 2`).
- **Live edits:**
  - `recruit R<r>` / `cut R<r>` (`Actuation`),
  - `gate R<r> <gate>` / `ungate R<r>` / `width R<r> <w>` (`Wiring`),
  - `recipe <spec>` / `spare R <spec>` (`Law` / Fiat — forbidden in planner paths!).
- **Tick semantics (Phase 4, right after Move, before Judge):**
  - Gate eligibility (`Active` / `Spare` recruitment + `?Gates`) is evaluated on **tick-start** words (same frame as pipes; a jar arriving in the freezer at tick `t` freezes starting at tick `t + 1`).
  - Per-machine fair rotor `_rrot[mi]` round-robins over open recipes, 1 firing at a time up to `Width` and `MaxQuantumWorkPerTick`.
  - **Phase-start budget (no same-tick inter-recipe chaining):** Track remaining post-pipe/phase-start stock `remStock[c][k]` and remaining phase-start room `remRoom[c]`. For a candidate firing (aggregating duplicate terms):
    - Every input `(c, k, need)` requires `remStock[c][k] >= need`.
    - Every touched cell `c` with `netOut = sumOut[c] - sumIn[c] > 0` requires `remRoom[c] >= netOut` (so `1 water -> 2 ice` inside a single cell needs only `+1` room, and another recipe's drain does NOT grant fresh room this tick, nor does another recipe's output supply inputs this tick!).
    - On admission: deduct inputs from `remStock`, deduct `max(0, sumOut - sumIn)` from `remRoom`, apply net deltas atomically to `n1Vec`/`n1`, increment `X[r]`, log `VesselRecipeFiring(Tick, Machine, Recipe, Batches, Consumed, Produced)`.
    - On failure: emit `VesselRecipeDetail` with exact `VesselRecipePressureKind` (`InputShort`, `InputContested` [if tick-start `n0Vec` had enough before Phase 3 pipes took it], `RoomShort` [payable inputs, held specifically by room!], `GateClosed`, `SpareInactive`, `WorkCapped`).
  - **State & Read Atoms:** `VesselMachineState.X[r]` (firings this tick) and `Z[r]` (payable wanted firings held **specifically by room** — never incremented on `InputShort`, so a dry jar never falsely cracks!), readable via marks `x<r>` and `z<r>`.
  - **Exact per-kind conservation check** every tick: `n1Vec[g][k] - n0Vec[g][k] == pipeIn - pipeOut + recipeOut - recipeIn`.

### 2.4 Two Shared Core Hygiene Hooks
1. **Sparse `PreTickSnapshots`:** Add `IReadOnlyDictionary<int, VesselTickSnapshot> PreTickSnapshots` on `VesselPressureTrace`, populated ONLY on ticks `t >= 1` where `Apply(t)` applied ≥ 1 edit (captured right after `Apply(t)` succeeds). Zero extra allocation on unedited runs!
2. **Structural `VesselEditEffect` flags:** Add `[Flags] public enum VesselEditEffect { None = 0, Actuation = 1, Wiring = 2, Stock = 4, Law = 8, View = 16, Containment = 32 }` in `VesselEdits.cs`, computed from the parsed edit plan, with a stateless `VesselEdits.ClassifyEdit(string edit)` entry point. Update `VesselCertify.IsFiatAction` to use `(VesselEdits.ClassifyEdit(edit) & (Stock | Law | Containment)) != 0` with **100% parity** on every existing V4 verb!

### 2.5 Core SHA-256 Hash Lock & Hygiene
- Update BOTH Core hash-lock tests (`Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs` and `Gojo.EncodingC/Vessel/VesselM2HygieneTests.cs`) to lock the final Core `V 5` file set (zero floats, zero `System.Math`).

---

## 3. Deliverable 2 — `Readings/`, `VesselSkeletonSignature`, and Start-to-End Event Paths (`Gojo.EncodingC/Vessel/`)

1. **`Readings/` V5 Upgrades:**
   - Add `VesselUnknownCause.Occluded` (returned when `KOccluded` bit is set on a socket read, distinct from `Unobserved` and `OpenSlot`).
   - Simplify `VesselCaseObservation.SourceHeldStockResult` to read directly from `Trace.PreTickSnapshots[t]` when present!
   - Add V5 readings:
     - `VesselInRegion(VesselCellAt Subject, VesselCellAt Region, int? ParcelId = null)` (tick predicate, transitive via `VesselContainment`),
     - `VesselRegionAllOf(VesselCellAt Region, Func<VesselParcel, bool> ...)` OR structured kind/predicate quantifier over dynamic region members (zero lambdas in record keys/equality if avoidable — e.g. `VesselRegionEveryParcelHasKind(VesselCellAt Region, int KindMask)` or `VesselRegionParcelCount`),
     - `VesselViewOccluded(int Machine, int Socket)` (tick predicate),
     - `VesselRecipeFired(int Machine, int Recipe)` and `VesselRecipeBlocked(int Machine, int Recipe, VesselRecipePressureKind? Kind = null)` (tick predicates).
   - Upgrade `VesselSkeletonSignature`:
     - Add 3 static flags: `RideAlongCarrier`, `ViewGate`, `LocalRecipe`.
     - Add 3 event kinds: `Carried`, `Occluded`, `Transformed` (11 total → `11² = 121` pair bits → upgrade `Motifs` to native integer `UInt128`, keeping zero floats!).
     - Keep ALL existing M4A hygiene gates (`H1`: zero letters in runtime string literals, **exactly 1** `VesselCertify.Path(` call in `Readings/`, caller untouched, meter honored).
2. **Start-to-End Event-Path Generation Slice (`Gojo.EncodingC/Vessel/Plan/`):**
   - `VesselReadingClause` (or thin integration letting a target `VesselReading` act as a goal clause certified on the **same single** `VesselCertify.Path` replay — zero duplicate replays!).
   - V5 pressure anchors in `VesselStaticBindingSource`:
     - `CarrierNotInRegion` (propose actuating/ungating pipes along carrier route),
     - `ViewOccluded` (follow `FailGateRef` on `VesselViewDetail` to actuate the physical screen pipe — NEVER editing `K` directly in `Live` regime!),
     - `RecipeBlocked` (`RecipeSpareInactive` → `recruit R<r>`, `RecipeGateClosed` → satisfy gate, `RecipeInputShort`/`InputContested` → supply input / cut rival, `RecipeRoomShort` → drain room from expanding cell!).
   - `VesselEventPath.FromCertificate(VesselPathCertificate cert)`: pure chronological projection of the winning certified trace (`Path.Steps` + `Transfers` + carrier moves + `ViewDetails` + `RecipeFirings`) into a structured start-to-end event sequence.

---

## 4. Deliverable 3 — Test Suites & Verification Gates

Keep ALL **1,030 existing tests** passing (including keeping `VesselM4aWallProbeTests.cs` `W1`–`W3` untouched as Core `V 4` regressions!), and add:
1. **Core `V 5` Tests (`Tests/Gojo.Encoding.Core.Tests/VesselV5CoreTests.cs`):**
   - `W1` holds: parse/write/relabel/stitch-rebase, O(1) ride-along, arbitrary nesting, Hold-at-rest simultaneous 2-box swap guard, depth guard, erasure guard, `L in` across bidirectional corridors.
   - `W2` view gates: Alice occluded (`AllMask` + `KOccluded` + `ViewDetail`) while Bob reads live, uncertain gate on unread screen stays closed, producer untouched, `prevK` order independence.
   - `W3` recipes: dough mixer undisturbed/withheld/raced, expanding ice `1 -> 2` with `RoomShort` & `z<r>`, phase-start budget preventing same-tick inter-recipe chaining, per-kind conservation & refusals (`RecipeOnOrdered`, `RecipeOnProxy`, `RecipeExteriorRefused`).
   - Hygiene: sparse `PreTickSnapshots`, `VesselEditEffect` / `IsFiatAction` parity on all V4 & V5 verbs, and updated Core V5 SHA-256 locks.
2. **Native Wall Passes & Cross-Primitive Scenarios (`Gojo.EncodingC/Vessel/VesselM4bScenarioTests.cs`):**
   - `W1n`, `W2n`, `W3n` native passes proving all 3 walls are solved.
   - **Nested Moving House + Simultaneous 2-Box Swap** (`W1`).
   - **Sally–Anne Explicit Memory Cell Under Occlusion** (`W1 + W2`: marble moves while Alice's curtain is up; Bob sees move; Alice's view is `Occluded` and her explicit memory cell stays at the old basket).
   - **Carried Jar Enters Freezer, Expands, and Cracks Under a Curtain** (`W1 + W2 + W3`: `Carried ≺ Transformed` / `z<r>` triggers crack recipe while Alice is occluded and Bob sees it).
   - **Competing Mixers & Rival Bird Race** (`W3`).
   - Relabel invariance & `UInt128` cross-primitive motifs in `VesselSkeletonSignature`.
3. **Start-to-End Two-State Event-Path Synthesis (`Gojo.EncodingC/Vessel/VesselM4bEventPathTests.cs`):**
   - **P1 — Carry-to-freezer:** From authored start (water jar outside freezer, spare carry pipe), planner discovers `recruit` path to produce ice and `VesselEventPath.FromCertificate` yields the certified start→end story.
   - **P2 — Lower-the-screen:** From authored start (raised curtain blinding Alice, drain pipe on curtain), planner in `Live` regime discovers lowering the physical curtain (never cheating with `ungate K`) so Alice observes the target signal.
   - **P3 — Drain-before-freezing:** Full jar (`3/3` water) outside freezer with a spare drain pipe and a spare carry pipe; direct carry hits `RoomShort` (`1 water -> 2 ice` cannot expand), so the planner rejects the cheaper 1-step carry and synthesizes the valid **2-step `drain → carry → freeze`** event path!

---

## 5. Verification Command & Report

Before finishing, run:
```bash
dotnet test Gojo.slnx --no-restore -v minimal
```
Ensure:
- **0 failures, 0 skipped** across BOTH `Gojo.Encoding.Core.Tests` and `Gojo.EncodingC`.
- **0 compiler warnings** in `Gojo.Encoding/` and `Gojo.EncodingC/Vessel/`.
- Write your concise completion report to `Gojo.EncodingC/Vessel/NextRound/m4b_report_<your_model>.md` (replace `<your_model>` with `codex`, `claude`, or `agy`) listing files touched, test counts, any design tradeoffs made, and exact `dotnet test` output.
