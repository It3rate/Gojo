# Milestone 4B (Core V5) Joint Design Proposal — Round 1 (Agy)

**Baseline:** Commit `8e7fc892` (Core `VESSEL-4` + Milestone 4A compositional readings, skeleton signatures, and empirical wall probes `W1`–`W3`).

**Design Principle:** Add exactly **three orthogonal, integer-only primitives** to Core `VESSEL-5` (`V 5`) — **Carrier-Mounted Cells (`W1`)**, **View-Gated Observers (`W2`)**, and **Atomic Local Recipes (`W3`)** — reusing existing Core mechanisms (`VesselParcel`, `VesselGate`, `VesselWords.AllMask`, deterministic rotors, structured refusals) with **100% backwards compatibility** for all `V 2` / `V 3` / `V 4` programs (`IsPlainV3` scalar fast-path untouched; `V 4` programs with no V5 declarations run bit-for-bit identically).

---

## 1. Minimal Core V5 Design for Each Primitive

### 1.1 Wall 1 — Ride-Along Carriers / Moving Containers (`W1`)

#### Structural Model & Minimal DSL Syntax
Core V4 already has **tracked parcels** (`VesselParcel(Id, Kind)`) that move atomically in 1 hop and **owned finite cells** that hold contents (Bag or FIFO/LIFO). The only missing link is **mounting a cell onto a carrier parcel**:

- **Model additions on `VesselMachine`:**
  - `Dictionary<int, int> CellCarriers` (sparse: local owned finite cell index `c` → positive `CarrierParcelId`). Absent = grounded/fixed cell.
  - `VesselMarkKind.Containment` (`L in <cell> <regionCell>`) + new read atom `u<cell>[#<k>]` (transitive region total count of `<cell>` and all cells currently carried inside it).
  - `VesselLimits`: `MaxCarrierDepth = 16` (or bounded by total cell count; cycle check guarantees finite tree depth).
- **Minimal DSL syntax (`V 5`):**
  - Mounted Bag cell: `C <cap> <init> @<parcelId>` (e.g. `C 3 2,0 @9` — a jar interior carried by parcel `#9`).
  - Mounted Ordered cell: `C <cap> F [1,2] @9` or `C <cap> L [...] @9` (a tray surface carried by parcel `#9`).
  - Region-presence landmark (100% relabel-invariant under cell permutation): `L in <cell> <regionCell>` — emits `After (+)` iff `<cell>` is equal to or transitively carried inside `<regionCell>`, `Before (-)` iff grounded elsewhere, `AllMask (?)` iff either endpoint is an unbound formal proxy or occluded.
  - Region-count atom (100% relabel-invariant): `L u<cell>[#<k>] <mark>` — total count (or per-kind count) across `<cell>` and every finite cell currently carried inside `<cell>`.
- **Live edits (`VesselEdits.TryApply`):**
  - `cell` accepts optional trailing `@<parcelId>` (only when `<parcelId>` is a live positive parcel ID in the world and introduces no cycle).
  - `mount <cell> <parcelId>` / `unmount <cell>` (atomic with cycle validation; classified as **Fiat** in `VesselCertify.IsFiatAction` so planners must move containers via real pipes, never by teleporting a cell onto another carrier).
- **Structured refusals (`VesselStructuralRefusalKind`):**
  - `InvalidCarrierId` (`parcelId <= 0`, or carrier parcel does not exist in initial world / is not in an ordered cell).
  - `CarrierOnNonOwnedCell` (`@<parcelId>` placed on an exterior `*` or proxy cell).
  - `CarrierCycle` (static containment cycle at parse/stitch/edit time, e.g. `#9` inside `c2` where `c2` is mounted on `#9`, or `#9 -> #10 -> #9`).

#### Exact Deterministic Tick Semantics
- **Containment Tree:** Because every positive `ParcelId` exists in at most one owned ordered cell (`Bridge I-b` no-cloning), `VesselWorld` maintains `HostCellOf(globalCell)`:
  - If `CellCarriers` maps `g` to `carrierId`, `HostCellOf(g)` is the current global cell holding parcel `carrierId`. Otherwise `null` (grounded root).
  - Because cycles are impossible, `HostCellOf*` is a strict forest. `InRegion(g, rootG)` is true iff walking `HostCellOf` from `g` reaches `rootG` (`O(depth)`).
- **O(1) Ride-Along Motion:** Moving carrier parcel `#9` across pipe `P 0-1 1` transfers **only `#9`** (1 `VesselUnitTransfer`). Every cell `c` with `CarrierId == 9` (and transitively every nested tray/cup inside `c`) automatically inherits `c1` as its new ancestor with **zero descendant pipe crossings**.
- **Runtime Carrier Guards (during Pipe Movement):**
  1. **Cycle guard:** Before accepting a move of parcel `#p` into destination `dstG`, walk `HostCellOf` from `dstG`; if `#p` appears as the carrier of `dstG` or any ancestor of `dstG`, **refuse/block that unit** and emit `CarrierCycleBlocked` (refusal as data; never creates a cycle).
  2. **Erasure guard:** If `#p` currently carries any mounted cell and destination `dstG` would erase identity (Bag, `*`, or `CollapseToBulk`), **block that unit** and emit `CarrierErasureBlocked` (see Fork 1).
- **Arbitrary Nesting:** Box `#10` in `c0` holds tray `#9` in `c3 (@10)`, which holds cups `#1, #2` in `c2 (@9)`. Moving `#10` from `c0 -> c1` moves `#10` once; `InRegion(c2, c1)` and `InRegion(cup#1, c1)` immediately become true at the end of that tick.

#### Conservation, Ledger & Pressure Telemetry
- **Snapshot additions (`VesselTickSnapshot` / `VesselMachineTopology`):**
  - `CellCarriers` map + resolved `CellParentOwner[(mi, ci)] -> (parentMi, parentCi)?` per tick so `Readings/` can evaluate `VesselInRegion`, `VesselRegionCountIn`, and `VesselRegionAllOf` purely from snapshots without duplicating tree-walk logic.
- **New structured trace records on `VesselPressureTrace`:**
  - `VesselCarrierMove(Tick, PipeMachine, Pipe, CarrierParcelId, FromOwnerMachine, FromOwnerCell, ToOwnerMachine, ToOwnerCell, CarriedCells)` — O(1) per moved carrier (not O(contents)).
  - New `VesselIdPressureKind` entries: `CarrierCycleBlocked`, `CarrierErasureBlocked`.
- **Conservation:** Unchanged! Carried cells keep their own `Vec`/`Parcels` untouched during a ride-along, so `finSum1 - finSum0` and per-parcel Bridge invariants (`I-a..I-d`) hold identically.

#### How `W1` Turns From Proven Wall to Native Pass
- `W1a`: Moving tray `#9` (`C 4 F [1,2,3,4] @9`) from hall `c0` to kitchen `c1` incurs **1** unit transfer (`#9`) and **0** cup crossings regardless of cup count (`1, 2, 4`), cannot half-move (parcel `#9` is indivisible), and an empty tray (`C 4 F [] @9`) still records a transfer of `#9`.
- `W1b`: Moving `#9` updates `InRegion(c2, c1)` and `VesselInRegion(parcel: 1, region: c1)` from `Unmet` to `Met` automatically.
- `W1c`: `VesselRegionParcels(t, c1)` dynamically aggregates `c1` plus every cell carried inside `c1`, automatically noticing both carried cups on the tray AND cup `#7` later placed on a kitchen table mounted/nested in `c1` (or fixed sub-cell).

---

### 1.2 Wall 2 — Per-Observer View Gates / Selective Occlusion (`W2`)

#### Structural Model & Minimal DSL Syntax
Reuse Core's existing `VesselGate` (`?Ref:Set` / `?Ref~Set`) directly on observer ports:

- **Model additions on `VesselMachine`:**
  - `Dictionary<int, List<VesselGate>> SocketViewGates` (sparse: socket index `j` → list of `VesselGate`s). Absent/empty = ungated (100% V3/V4 compatible).
  - *(Recommended per Fork 2)* `Dictionary<int, List<VesselGate>> ProxyViewGates` (sparse: read-only proxy cell index `c` → list of `VesselGate`s).
- **Minimal DSL syntax (`V 5`):**
  - Gated socket: `K <ep> [?gate]...` — e.g. `K 0.0 ?L0:0` or `K 0.0 ?K1:0` (Alice reads target `0.0` iff her screen gauge `L0` reads `0`).
  - *(With Fork 2A)* Gated read-only proxy: `C <ep> [[kmap]] [?gate]...` — e.g. `C 0.0 ?L0:0` (Alice directly observes `0.0`'s count/parcels iff `L0:0` holds).
- **Live edits (`VesselEdits.TryApply`):**
  - `socket <ep> [?gate]...` accepts optional `?gate` tokens.
  - `gate K<j> <gate>` / `ungate K<j>` (and `gate c<c> <gate>` / `ungate c<c>` for read-only proxies) — extends existing `gate`/`ungate` verbs cleanly. Classified as **Rewire** (non-Fiat, legal in `Repair`/`Staged`).
- **Structured refusals (`VesselStructuralRefusalKind`):**
  - `ViewGateOnTakingProxy` (any pipe or recipe touches a proxy cell that carries `ProxyViewGates` — material access is already governed by pipe/recipe gates; view gates are strictly passive observation).
  - `InvalidViewGateRef` (gate references an out-of-range `L`/`G`/`K`, or a `ProxyViewGate` references a landmark that depends on a view-gated proxy, preventing circular visibility).

#### Exact Deterministic Tick Semantics
- **During `Init()` and Phase 6 (`Gather()`):**
  - Snapshot all machines' settled port words (`L`, `G`, `K`) from Phase 5 (`Judge()`), plus each observer's pre-gather `K` (`prevK`).
  - For each machine `m`, each socket `K j`:
    1. If `ep.Formal` → `K[j] = VesselWords.AllMask` (status remains `OpenSlot`, unchanged).
    2. Else evaluate every gate `g` in `SocketViewGates[j]` using `m`'s settled `L`/`G` (zero lag for local/proxied screen gauges!) or `prevK` if `g.Ref.Kind == Socket` (order-independent across socket indices!).
    3. If **any gate fails** (`!VesselWords.Holds(support, g.Mask, g.Certain)`):
       - Set `m.State!.K[j] = VesselWords.AllMask` (**Unobserved**, NEVER `0` / `Before`!).
       - Record `VesselViewEvent(Tick, Machine, SlotKind: Socket, SlotIndex: j, Kind: ViewOccluded, FailGateIndex, FailGateRef, Support, Want, Certain)`.
    4. Else copy `snap[ep.Peer][ep.Lane]` (reoriented if `Orient` differs), identical to Core V4.
  - *(With Fork 2A)* Read-only `ProxyViewGates` are evaluated in the same visibility pass (using settled stratum-0/non-gated `L`/`G` or `prevK`) and stored in `m.State!.ProxyVisible[c]`:
    - When `false`: local marks reading that proxy receive `null` → emit `AllMask`, and `VesselCaseObservation.Count` / `TrackedParcels` returns `Unknown(Unobserved)` (distinct from `OpenSlot` and distinct from `0`).
    - When `true`: normal read-only proxy behavior.
- **Passivity & Isolation:** View gates never touch the peer's state, never blind the peer, and never affect another observer's socket/proxy bound to the same peer lane.

#### Conservation, Ledger & Pressure Telemetry
- **New structured trace record on `VesselPressureTrace`:**
  - `VesselViewEvent(int Tick, int Machine, VesselSlotKind SlotKind, int Slot, VesselViewEventKind Kind, int? FailGateIndex, VesselRef? FailGateRef, int? Support, int? Want, bool? Certain)` where `VesselViewEventKind` is `{ ViewOccluded, ViewFormalSocket }`.
- **Snapshot addition:** `bool[]? ProxyVisible` on `VesselMachineState` (null when no view-gated proxies exist).
- **Zero confusion of epistemic states:**
  - Formal `K ?` → `Unknown(OpenSlot)`
  - Bound `K 0.0 ?L0:0` with screen raised → `AllMask` + `ViewOccluded` → `Unknown(Unobserved)` (and `VesselSocketUnread` is `Met`)
  - Bound `K 0.0 ?L0:0` with screen lowered and target count 0 → `AtFromBefore`/`AtFromAfter` → definite zero (`Met` for `0`).

#### How `W2` Turns From Proven Wall to Native Pass
- `W2a` & `W2b`: `M3` (screen cell `C 1 1`, `O c0`) is read passively by Alice (`M1`) via read-only proxy `C 3.0` + `L n0 0` + gated view `K 0.0 ?L0:0`.
  - While `M3.c0 == 1` (screen raised): Alice's `K0 == AllMask` (`Unknown(Unobserved)`, witnessed by `ViewOccluded`) while Bob's `K0` tracks live target updates — zero host edits, zero false zero.
  - When a world pipe drains `M3.c0` to `0` (screen lowered): at that exact tick `L0` flips to `0`, Alice's view opens immediately, and Alice reads live target words!

---

### 1.3 Wall 3 — Atomic Local Change of Kind / Recipe (`W3`)

#### Structural Model & Minimal DSL Syntax
- **Model types (`VesselV5Types.cs`):**
  - `VesselRecipeTerm(int Cell, int Kind, int Qty)` (`Qty >= 1`, `Kind` in `[0, KindCount)`).
  - `VesselRecipe`:
    - `List<VesselRecipeTerm> Inputs` (non-empty)
    - `List<VesselRecipeTerm> Outputs` (non-empty)
    - `int Width` (`>= 1`, max batches per tick, default `1`)
    - `List<VesselGate> Gates`
    - `bool Spare`, `bool Active`
    - `List<VesselGate>? Recruit`
  - Added to `VesselMachine`: `List<VesselRecipe> Recipes` (empty in V3/V4).
- **Minimal DSL syntax (`V 5`):**
  ```
  R  <in1>[+<in2>...] -> <out1>[+<out2>...] [<width>] [?gate]...
  R~ <in1>[+<in2>...] -> <out1>[+<out2>...] [<width>] [?gate]... [^trigger]...
  ```
  where each term is `<cell>[#<kind>][*<qty>]` (omitting `#<kind>` is allowed only when `K == 1` and means `#0`; omitting `*<qty>` means `*1`).
  - Dough mixer (`M #3`): `R 0#0+1#1 -> 2#2 1` (or in one bowl: `R 0#0+0#1 -> 0#2 1`).
  - Expanding freezer (`M #2`): `R 0#0 -> 0#1*2 1 ?L0:+` (1 water → 2 ice inside jar `c0` when `L0` holds).
  - Fracture (`M #2`): `R 0#0 -> 0#1*2 1 ?L0:+` (1 whole → 2 pieces).
- **Live edits (`VesselEdits.TryApply`):**
  - `recruit R<k>` / `cut R<k>` — **Actuate** (legal in `Live`, `Repair`, `Staged`).
  - `gate R<k> <gate>` / `ungate R<k>` — **Rewire** (legal in `Repair`, `Staged`).
  - `add R <spec>` / `spare R <spec>` — **Fiat** (forbidden in planner paths because inventing a multiplying recipe `1 -> 10` would fabricate stock; allowed in counterfactual probes and initial programs!).
- **Structured refusals (`VesselStructuralRefusalKind`):**
  - `RecipeExteriorRefused` (any input or output resolves to an exterior `*` cell — no fake exterior sinks/sources).
  - `InvalidRecipeTerm` (empty inputs/outputs, `Qty <= 0`, `Width <= 0`, out-of-range cell/kind, or bare untyped term on `K >= 2`).
  - `CollapseDrawRefused` (input touches a `CollapseToBulk` proxy; outputs into `CollapseToBulk` coarsen to owner kind `0`, matching pipes).
  - Single-taker rule (`CheckTakers` in `VesselStitch` & `Resolve` in `VesselWorld`): a recipe touching a bound proxy counts as a taker of that exported cell, keeping single-taker semantics uniform with pipes.

#### Exact Deterministic Tick Semantics
- **Compilation:** At resolve time, every active/spare recipe compiles each input/output term through any bound proxy + `ProxyKindMaps` into owner-local `(GlobalCell g, OwnerKind ok, Qty q)`, aggregating duplicate `(g, ok)` entries on the same side and precomputing per-cell net volume delta `netDelta[g] = sumOut[g] - sumIn[g]`.
  - If any term touches an unbound formal proxy `C ?`, the recipe is skipped (`SkipRecipe.Add((mi, ri))`, emits `UnboundFormalProxy`).
- **Execution (Phase 3 of `Tick`, after Phase 2 Pipe Transport):**
  1. Recipes with `!EffectiveActive` emit `RecipeSpareInactive`; recipes failing `?Gates` (read from `t - 1` words) emit `RecipeGateClosed` (or `UnboundFormalSocket` if failing gate is a formal socket).
  2. Eligible recipes run **1 batch at a time** in deterministic round-robin order starting from a per-world recipe rotor `_rrot` (mirroring `_orot`/`_irot`), up to each recipe's `Width` and capped by `VesselLimits.MaxQuantumWorkPerTick`.
  3. **Atomic batch check (all-or-nothing):**
     - *Inputs:* For every aggregated input `(g, ok, need)`, check `curVec[g][ok] >= need` (and if `g` is FIFO/LIFO, check that the exposed head parcel(s) match the required kind — if not, `RecipeHeadBlocked`, and never pull a buried parcel).
     - *Room:* For every affected finite cell `g` with `netDelta[g] > 0`, check `curTot[g] + netDelta[g] <= Cap[g]`.
     - **If both pass:** Atomically deduct all inputs and add all outputs; advance `_rrot`; increment `batchesFired[mi, ri]`.
       - *Ordered cells (Fork 3A):* Consumed positive `ParcelId`s are removed from head and logged in `ConsumedParcelIds`. If a recipe has total input qty `== 1` and total output qty `== 1` and both endpoints are ordered (1-to-1 state transform, e.g., *bake cup `#5`*), preserve `ParcelId` with the new output `Kind` (checking carrier guards if `#5` is a carrier!). Otherwise (fusion `N -> 1` or fracture `1 -> M`), output parcels on ordered cells are emitted with `Id = 0` (anonymous) while preserving exact `ConsumedParcelIds` lineage (and blocking if a consumed parcel is currently a mounted carrier!).
     - **If inputs fail** (and `batchesFired < Width`): stop trying this recipe; emit `RecipeInputContested` if start-of-tick `n0Vec` had enough inputs (lost to Phase 2 pipes or an earlier recipe) else `RecipeInputShort` (or `RecipeHeadBlocked`).
     - **If inputs pass but room fails:** stop trying this recipe; emit `RecipeRoomContested` if start-of-tick `n0` had enough room else `RecipeBlockedByRoom`.

#### Conservation, Ledger & Pressure Telemetry
- **New structured trace records on `VesselPressureTrace`:**
  - `VesselRecipeExecution(int Tick, int Machine, int Recipe, int Batches, IReadOnlyList<VesselRecipeDelta> Consumed, IReadOnlyList<VesselRecipeDelta> Produced, IReadOnlyList<int> ConsumedParcelIds)`
  - `VesselRecipePressure(int Tick, int Machine, int Recipe, VesselRecipePressureKind Kind, int? OwnerMachine, int? OwnerCell, int? KindIndex, int Need, int Have, int? FailGateIndex, VesselRef? FailGateRef, int? FailGateSupport)` where `VesselRecipePressureKind` is `{ RecipeInputShort, RecipeInputContested, RecipeBlockedByRoom, RecipeRoomContested, RecipeGateClosed, RecipeSpareInactive, RecipeHeadBlocked, RecipeCarrierBlocked }`.
- **Exact Accounting Invariant (asserted every tick):**
  - Per cell, per kind: `n1Vec[g][k] - n0Vec[g][k] == pipeIn[g,k] - pipeOut[g,k] + recipeOut[g,k] - recipeIn[g,k]`.
  - Global total: `finSum1 - finSum0 == expectPipeTotal + expectRecipeNetTotal`.
  - Zero hidden creation; every stoichiometric change (`1 -> 2` ice or `2 -> 1` dough) is audited by `RecipeExecutions`.

#### How `W3` Turns From Proven Wall to Native Pass
- `W3a` (Dough mixer): `R 0#0+1#1 -> 2#2 1` in `M #3`.
  - Undisturbed: `(2 flour, 2 water -> 2 dough)` with zero exterior `*` cells.
  - Water withheld (`fill 1 0 @2`): `R0` emits `RecipeInputShort` on `c1#1`; **zero** flour wasted, **zero** dough fabricated (`(1, 1, 1)` total!).
  - Bird races for last flour (`recruit 0 @2`): bird steals flour in Phase 2; `R0` sees `0` flour in Phase 3 and emits `RecipeInputContested`; **zero** water wasted, **zero** half-completed dough (`(1, 1, 1)` mixer ledger!).
- `W3b` (Freezing water expands): `R 0#0 -> 0#1*2 1` on jar `c0` (`Cap 3`, starts `2,0` or `3,0`):
  - From `2 water, 0 ice` (`Cap 3`): tick 1 fires atomically (`1 water, 2 ice`, exact 1:2); tick 2 emits `RecipeBlockedByRoom` (`netNeed: +1, room: 0`) — zero water lost!
  - From `0 water` (`fill 0 0`): `RecipeInputShort`, zero ice produced.

---

## 2. Joint Tick Ordering & Cross-Primitive Interactions

### 2.1 Exact Phase Pipeline Inside `world.Tick()`

| Phase | Action | Reads From | Why This Exact Position |
|---|---|---|---|
| **0** | Timed edits `Apply(t)` | Live state | Matches Core V3/V4 contract (`VesselPressureRead.cs:192`). |
| **1** | Spare recruitment (`P~`, `R~`) | `t - 1` words (`L, G, K`) | Uniform start-of-tick gating for both pipes and recipes. |
| **2** | **Pipe transport** (+ carrier cycle & erasure guards) | `n0` (`Vec`/`Parcels`), `t - 1` words | Moves parcels & carriers atomically; updates containment tree (`HostCellOf`) immediately. |
| **3** | **Atomic local recipes (`R`)** | Post-Phase-2 `nMid`, `t - 1` words | Transport feeds local transformation; races against Phase-2 pipes never half-complete and witness `RecipeInputContested` / `RecipeRoomContested`. |
| **4** | **Conservation & invariant checks** | `n0`, `n1`, transfers, recipes, containment tree | Verifies per-kind accounting (`pipe + recipe`), Bridge `I-a..I-d`, and containment acyclicity every tick. |
| **5** | **`Judge()`** | Settled tick-`t` `N/Vec/Parcels` + containment tree | Updates `L` (including `L in` and `u<c>`), `A`, `G` once on the settled world — preserves Core's 1-tick causal delay for all gates. |
| **6** | **`Gather()` + View Gates** | Settled Phase-5 ports + `L/G` (and `prevK` for socket-on-socket gates) | Computes per-observer visibility with zero extra lag for local/proxied screen gauges, emitting `ViewOccluded` + `AllMask` on blocked views without touching the peer or other observers. |

### 2.2 Concrete Cross-Primitive Edge Cases

1. **Jar of water carried into a freezer where it freezes and tries to expand (`W1 + W3`):**
   - `c0` (kitchen, `F [9]`), `c1` (freezer, `F []`), `c2` (jar interior, `C 3 2,0 @9` — `2 water, 0 ice`), `P~ 0-1 1`, `L in 2 1` (`L0`), `R 2#0 -> 2#1*2 1 ?L0:+`.
   - Before moving (`t = 0..1`): `L0 == -`, so `R0` emits `RecipeGateClosed` (tendency held back? No, gate closed because jar isn't in freezer yet; jar stays `2 water`).
   - At `t = 2` (`recruit 0 @2`): Phase 2 moves `#9` from `c0 -> c1` (`CarrierMove`). Phase 3 checks `t - 1` `L0` (`-`) → still `RecipeGateClosed`. Phase 5 (`Judge`) updates `L0` to `+`!
   - At `t = 3`: Phase 3 sees `L0 == +`, room `3 - 2 = 1 >= +1` → `R0` fires atomically (`1 water, 2 ice`, total `3/3`).
   - At `t = 4`: Phase 3 sees `L0 == +`, `1 water` available, room `0 < +1` → `R0` emits **`RecipeBlockedByRoom`** (witnessed expansion pressure against the full jar — `VesselBlockedOffer` / `TooMuch` style reading fires cleanly!).

2. **Screen hiding a moving container or a recipe (`W1 + W2` & `W2 + W3`):**
   - Alice (`M1`) watches `M0`'s port (`L0 = L in 2 1` or `L1 = L n2#2 0`, plus optional read-only proxy `C 0.2 ?L0:0`) through a view gate controlled by screen `M3`. Bob (`M2`) watches ungated.
   - When the tray arrives in the kitchen or dough forms in the bowl at tick `t`, Phase 5 updates `M0`'s marks, then Phase 6 checks Alice's view gate: because `M3` is raised, Alice receives `AllMask` (`Unknown(Unobserved)` + `ViewOccluded`) while Bob receives `+` (`Met`).
   - Alice's reading `VesselHoldsAt(new VesselSocketWordIn(1, 0, After), t)` returns **`Unknown(Unobserved)`** (never false zero!), and `VesselNot` preserves `Unknown(Unobserved)`.

3. **Recipes touching tracked parcels or mounted carriers, and nested carriers (`W1 + W3`):**
   - **Nested containers:** Box `#10` carries `c3 (@10)` holding tray `#9`, which carries `c2 (@9)` holding cup `#1`. Attempting to move `#10` into `c2` walks `c2 -> #9 -> c3 -> #10` → hits `#10` → blocked with `CarrierCycleBlocked`!
   - **Recipe consuming a mounted carrier parcel:** If a recipe tries to consume a parcel `#9` that currently carries a mounted cell `c2` (unless it is a 1-to-1 identity-preserving transform), block with `RecipeCarrierBlocked` — preventing orphaned compartments!

4. **Interaction with `VesselCertify.IsFiatAction` & `VesselSkeletons`:**
   - **Actuate** (allowed in `Live`, `Repair`, `Staged`): `recruit`/`cut` on pipes AND `recruit R<k>`/`cut R<k>` on authored recipes; `plug` on sockets/proxies.
   - **Rewire** (allowed in `Repair`, `Staged`): `gate`/`ungate` on pipes, recipes (`R<k>`), and view-gated sockets (`K<j>`).
   - **Fiat** (forbidden in planner paths; allowed in counterfactual probes): `add R` / `spare R` (prevents planners from inventing stock-multiplying alchemy!), `mount` / `unmount` (prevents carrier teleportation), plus all existing V4 Fiat verbs (`fill`, `cap`, `cell *`, etc.).

5. **Interaction with `VesselSkeletonSignature` (`Readings/`):**
   - **3 new `VesselSkeletonFlags`:** `RideAlongCarrier = 1u << 13`, `ViewGate = 1u << 14`, `LocalRecipe = 1u << 15`.
   - **3 new `VesselSkeletonEvent` kinds:** `CarrierMoved = 8`, `ViewOccluded = 9`, `RecipeFired = 10` (11 total → `11 × 11 = 121` ordered pair bits, upgrading `Motifs` from `ulong` to native integer `UInt128`!).
   - This enables relabel-invariant cross-primitive motifs such as `CarrierMoved ≺ RecipeFired` (*moved into freezer, then froze*) and `ViewOccluded ≺ CarrierMoved` (*screen raised before tray moved*).

---

## 3. New Experiments Unlocked (Including Two-State Event-Path Generation)

### 3.1 Five Concrete New Experiments Unlocked by Core V5

1. **E1 — Nested Ride-Along & Dynamic Region Quantification (`W1`):**
   - *Setup:* Cup `#1` on tray `c2 (@9)` inside box `c3 (@10)` in hall `c0`; cup `#7` later added to kitchen table `c4` (mounted/part of kitchen region).
   - *Tests:* 1-crossing box move updates `VesselInRegion(1, kitchen)` with 0 crossings for `#1` and `#9`; cycle move (`box -> tray`) emits `CarrierCycleBlocked`; dynamic `VesselRegionAllOf` notices `#7` arriving.
2. **E2 — Selective Occlusion / Sally-Anne False-Belief Asymmetry (`W1 + W2`):**
   - *Setup:* Marble `#1` sits on tray `c2 (@9)`; screen `M3` rises (via world pipe), tray moves from basket `c0` to box `c1` while Alice (`M1`) is occluded (`K 0.0 ?L0:0`) and Bob (`M2`) watches clearly; later screen lowers.
   - *Tests:* During occlusion Alice's reading is `Unknown(Unobserved)` (`ViewOccluded`), never false zero; Bob's reading is `Met`; counterfactual `VesselPrevent` on the screen certifies the screen *prevented* Alice from observing the move without affecting Bob!
3. **E3 — Carried Vessel Enters Freezer & Expands Against Lid (`W1 + W3`):**
   - *Setup:* Sealed jar `#9` (`C 3 2,0 @9`) carried from room `c0` into freezer `c1` (`L0 = L in 2 1`, `R 2#0 -> 2#1*2 1 ?L0:+`).
   - *Tests:* `CarrierMoved ≺ RecipeFired ≺ RecipeBlockedByRoom` motif; exact 1:2 stoichiometry; expansion pressure witnessed at `t = 4` (`TooMuch` / `BlockedOffer` on recipe!).
4. **E4 — Atomic Recipe Contention & Fracture (`W3`):**
   - *Setup:* (a) Dough mixer `R 0#0+1#1 -> 2#2 1` raced by bird pipe `P~ 0-3 1` and water withholding; (b) fragile plate `#5` dropped to floor triggers `R 1#0 -> 1#1*2 1` (1 whole → 2 pieces).
   - *Tests:* Zero half-completed dough under every intervention; `RecipeInputContested` witnessed when bird wins; exact `ConsumedParcelIds = [5]` lineage on fracture with zero exterior sinks/sources.
5. **E5 — Two-State Event-Path Generation Across All 3 Primitives (`Start → End` Synthesis):**
   - *Setup:* Give the planner a Start world (jar `#9` with water in kitchen, freezer door pipe `P~`, screen `M3` raised with drain pipe `P~`, Alice watching freezer via gated socket) and a Target End state (*"jar has 2 ice AND Alice observes `L0:+`"*).
   - *Expected generated path:* Planner discovers a minimal certified 2-step `Live` event sequence — e.g. `[recruit <carry-to-freezer> @1, recruit <lower-screen> @1]` (or staged order if needed!) — certified 100% by `VesselCertify.Path` with zero Fiat actions!

### 3.2 Two-State Event-Path Generation: Architecture & Minimal Hooks

**What ALREADY works out of the box once V5 lands:**
- `VesselPlanner.Plan` (`Gojo.EncodingC/Vessel/Plan/VesselPlanner.cs`) already performs bounded, cost-layered, pressure-guided search over `VesselRegime.Live` / `Repair` / `Staged`, enforces `IsFiatAction`, meters every replay via `IVesselReplayMeter`, and certifies every candidate path exclusively via `VesselCertify.Path`.

**Four small, clean hooks (all in `Gojo.EncodingC/Vessel/Plan/` & `Readings/` — zero Core bloat) to make Start → End Event-Path Generation work immediately:**
1. **End-State Diff Compiler (`VesselGoalFromState.Compile` in `Plan/`):**
   - Accepts `(startMachines, targetEndStateSpec, ticks)` — where `targetEndStateSpec` specifies desired end-tick counts/kind-vectors, parcel/carrier regions, and/or observer socket words — and lowers it into standard `VesselPhysicalGoal` clauses (`VesselCountClause`, `VesselParcelAtClause`, `VesselWordClause`, plus two thin V5 clauses: `VesselInRegionClause` and `VesselRecipeClause`).
2. **Reading-to-Goal Certification Seam:**
   - Allow `VesselCertify` / a thin `VesselReadingPlanner` wrapper to certify a target `VesselReading` directly over `cert.Pressures[0]` (zero duplicate replays!), so any M4A/M4B reading (*"jar froze AND Alice saw it"*) can serve as the End condition.
3. **4 New Pressure Anchors in `VesselStaticBindingSource`:**
   - `CarrierNotInRegion` → propose recruiting/ungating pipes moving the carrier parcel toward the target region.
   - `ViewOccluded` → inspect `FailGateRef` on `VesselViewEvent` and propose actuating pipes that change the occluding screen cell!
   - `RecipeBlocked` (`RecipeSpareInactive` / `RecipeGateClosed` / `RecipeInputShort` / `RecipeBlockedByRoom`) → propose `recruit R<k>`, satisfying `FailGateRef`, routing missing input kind into the recipe's input cell, or draining room from the expanding cell!
   - `CarrierCycleBlocked` → propose moving the inner carrier out first.
4. **Certified Event-Path Extractor (`VesselEventPath.FromCertificate`):**
   - Reads the winning `VesselPathCertificate` chronologically (`cert.Path.Steps` interleaved with `CarrierMoves`, `Transfers`, `RecipeExecutions`, and `ViewEvents` from `cert.Pressures[0]`) to return a complete, causally ordered, replay-verified event trajectory from Start to End.

---

## 4. Genuine Open Design Forks (For User Approval)

1. **Fork 1 — Mounted Carrier Entering an Erasing Cell (Bag or Exterior `*`):**
   - *Everyday example:* Pushing a tray that carries cups into an unsorted bin (Bag) or trash chute (`*`) where individual identities are erased.
   - **Option A (Recommended):** **Block it (`CarrierErasureBlocked`)** — a parcel with a mounted cell cannot enter an erasing destination, so compartments can never become orphaned ghosts.
   - **Option B:** **Allow & detach** — erase the carrier's ID and leave its mounted cell ungrounded (`Host = null`).

2. **Fork 2 — View Gates on Sockets Only (`K`) vs. Sockets + Read-Only Proxy Cells (`K` + `C`):**
   - *Everyday example:* Alice behind a curtain: should she only be blinded to *published gauges/signals* (`K 0.0 ?L0:0`, e.g. "is the bucket full?"), or also directly to *cell counts and parcel lists* (`C 0.0 ?L0:0`, e.g. "how many cups are in the kitchen?")?
   - **Option A (Recommended):** **Both gated sockets (`K`) and read-only gated proxies (`C`)** (using the exact same `VesselGate` check; taking proxies refuse view gates). Makes direct count/parcel occlusion natural without forcing peers to export a landmark for every threshold.
   - **Option B:** **Gated sockets (`K`) only** — slightly smaller Core surface; direct cell reads remain ungated and observers read peer state via exported landmarks.

3. **Fork 3 — Recipes Touching Ordered Cells (FIFO/LIFO) & Parcel Identity:**
   - *Everyday example:* Baking clay cup `#5` into a ceramic cup (`1 -> 1`), vs. smashing plate `#5` into 2 shards (`1 -> 2`), vs. mixing bulk flour + water into dough (Bag cells).
   - **Option A (Recommended):** **Bag + Ordered support with 1-to-1 ID preservation and `Id = 0` for N-to-M (with `ConsumedParcelIds` lineage).** Keeps Bridge `I-c` ("no parcel IDs created out of thin air") intact while supporting 1-to-1 state changes of tracked objects natively.
   - **Option B:** **Bag cells only in V5.0** — smallest kernel; tracked items must enter a Bag before reacting.
   - **Option C:** **Mint fresh unique positive ParcelIds** for fracture/fusion products on ordered cells (so individual shards can be tracked individually after fracture, with `ParentParcelIds` lineage).

4. **Fork 4 — Same-Tick Priority Between Pipes and Recipes (`Pipes → Recipes` vs. `Recipes → Pipes`):**
   - *Everyday example:* One scoop of flour sits in a bowl; on the same tick, a bird tries to peck it (`P`) while the mixer tries to turn flour + water into dough (`R`).
   - **Option A (Recommended):** **Pipes → Recipes.** Transport moves ingredients in (and drains room out) first, then local recipes run atomically on the settled local stocks; if a pipe takes a needed ingredient first, `RecipeInputContested` witnesses the race cleanly with zero half-completion.
   - **Option B:** **Recipes → Pipes.** Local mixing runs before outgoing pipes can draw away ingredients, and freshly formed products can move out on an outgoing pipe in the same tick.
