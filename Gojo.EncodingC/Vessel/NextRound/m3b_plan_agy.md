# Milestone 3b (`W-identity`) Technical Design Proposal — Agy

## 1. Audit of `0b168dcb` `Typed/` Settlement & Hook Points

Inspecting `Gojo.EncodingC/Vessel/Typed/` at `0b168dcb` shows four clean hook points for `W-identity`:
1. **`VesselTypedRuntime.Tick()` (`VesselTypedRuntime.cs:563-860`):** Already uses a per-unit `offerSeq[(mi, k)] : List<int>` in Phase 3 (`Offer`), a unit-by-unit `_irot[g]` loop in Phase 4 (`Accept`), and a prefix commit `seq[0..acc[key]-1]` in Phase 5 (`Move`). Generalizing `offerSeq` from `int` (kind) to `VesselParcel(int Id, int Kind)` and recording the exact `_irot` acceptance sequence `acceptSeq[g]` per destination cell fits the 7-phase settlement loop with zero disruption to `Bag` cells.
2. **`VesselTypedModel.cs` & `VesselTypedStitch.cs`:** `VesselTypedMachine` already cleanly wraps Core `VesselMachine Template` with `KindCount`, `InitialVec`, `PipeMask`, `TypedMarks`, and `ProxyKindMaps`; `VesselTypedStitch` enforces `Bijection` vs. directed `CollapseToBulk`, bijection-only union-find cycles, and all-direction pipe compilation.
3. **`VesselTypedPressure.cs` & `VesselTypedCertify.cs`:** `VesselTypedTickSnapshot` already carries per-tick `States` and `Topology` (`ResolvedProxyOwners`, `Cap`, `Proxy`, `Sockets`), and `VesselTypedClause` is cleanly isolated from Core `VesselGoalClause`.
4. **`VesselTypedPlanner.cs` & `VesselTypedBodyKey.cs`:** `VesselTypedPlanner` runs depth-bounded, meter-wrapped (`PlanRecordingMeter`), pressure-anchored repair (`RoomTakenByOtherKind` / contamination), and `VesselTypedBodyKey` already enforces `_krot`-aware kind symmetry and honest `U:{Guid}` symmetry-cap degradation.

---

## 2. Firm Stands on Forks 1–5

### Fork 1 — Architecture & Incubation Boundary: Parallel Wrapper Under `Gojo.EncodingC/Vessel/Identity/`
- **Stand:** Incubate `W-identity` in a **new parallel namespace `Gojo.EncodingC.Vessel.Identity`** wrapping `VesselTypedMachine` (do **NOT** mutate `Typed/` or the 18 SHA-locked Core files).
- **Rationale:** Keeping `Typed/` untouched preserves `VesselTypedWorld` as an **independent differential oracle** for the mandatory M3b `Bag`-only parity gate (Suite I) and guarantees zero regression on the `941 / 941` baseline. Promotion later collapses cleanly into one lattice: `Core VESSEL-3 ⊂ W-typed ⊂ W-identity`.
- **Core Model:**
```csharp
public enum VesselCellDiscipline { Bag = 0, Fifo = 1, Lifo = 2 }
public readonly record struct VesselParcel(int Id, int Kind); // Id == 0 anonymous; Id > 0 opaque tracked parcel

public sealed class VesselIdMachine
{
    public VesselTypedMachine Typed { get; }
    public List<VesselCellDiscipline> CellDisciplines { get; set; } = []; // proxies & exterior '*' must be Bag
    public List<List<VesselParcel>> InitialParcels { get; set; } = [];    // Fifo: [0]=front..[^1]=back; Lifo: [0]=bottom..[^1]=top; Bag: []
    public VesselIdMachineState? State { get; set; }                      // Scalar + Vec + Parcels[cell]
    public VesselTypedMachine ToTypedBase();                              // Lossless Bag projection (erases IDs/order)
    public static VesselIdMachine FromTyped(VesselTypedMachine tm);       // Lossless all-Bag lift
}
```
- **Local Invariants (validated as data, never throwing):**
  - `CellDisciplines.Count == InitialParcels.Count == Cap.Count`; proxies and exterior `*` cells must be `Bag` with empty `InitialParcels`.
  - For every owned finite `Fifo`/`Lifo` cell `ci`: `InitialParcels[ci].Count == InitialN[ci]`, per-kind histogram equals `InitialVec[ci]`, all `Id >= 0`, `0 <= Kind < KindCount`.
  - Any pipe touching a `Fifo`/`Lifo` cell must have `Cost == 1` (else `UnsupportedIdentityCost`).
  - Across all machines in a world, every positive `ParcelId > 0` occurs at most once (else `DuplicateParcelId`).

### Fork 2 — Strict Head-of-Line Semantics & Zero-Overtaking Offer/Accept (CRITICAL)
- **Fork 2a (Strict Physical Head-Blocking — NO Middle Scanning):**
  - On a `Fifo` cell, only the **front** (`Parcels[g][0]`) is physically accessible; on a `Lifo` cell, only the **top** (`Parcels[g][^1]`) is accessible.
  - If an open pipe's `SrcEffectiveMask` does **not** contain `head.Kind`, the pipe **cannot** scan past the head. It offers `0` units and emits Core `ShortAtSource` + `VesselIdPressureKind.HeadBlocked(BlockingParcelId: head.Id, BlockingKind: head.Kind, WantedKindMask: mask)`.
  - A blocked pipe does **not** stall a sibling pipe whose mask *does* match `head.Kind`.
- **Fork 2b (Single-Mouth-Per-Tick Arbitration — Zero Overtaking, Zero Fixpoint):**
  - **Trap if naive:** If two outgoing pipes `p0, p1` both offer from the same `Fifo` `[A, B]` (`p0 -> A`, `p1 -> B`) and `Dst(p0)` is full while `Dst(p1)` accepts `B`, `B` illegally overtakes `A`. Post-accept cancellation of `p1` would corrupt `Dst(p1)`'s `room` and `_irot` unless a non-local graph fixpoint is introduced.
  - **Stand (Single-Chute / Single-Active-Drawer-Per-Tick on `Fifo`/`Lifo`):**
    - On any **`Bag`** cell `g`: run M3a's exact `_orot[g]` + multi-kind-only `_krot[g]` loop unchanged (100% bit-identical parity).
    - On any **`Fifo` or `Lifo`** cell `g`: at most **one** outgoing pipe `p_win` claims the cell's exit mouth per tick:
      ```csharp
      // Scan inc[g] cyclically from _orot[g] % list.Count for the FIRST open outgoing pipe whose mask matches head.Kind:
      // - Open outgoing pipes skipped because head.Kind fails SrcEffectiveMask record HeadBlocked.
      // - Once p_win is found, p_win offers a contiguous head prefix of length r <= p_win.Width,
      //   stopping at cell empty OR the first parcel whose Kind fails p_win.SrcEffectiveMask (or QuantumWorkCap).
      // - Advance _orot[g] = (idx(p_win) + 1) % list.Count.
      // - Every OTHER open outgoing pipe from g that matched head.Kind records BlockedByOrder (lost mouth arbitration).
      ```
  - **Mathematical Guarantees:**
    1. **Overtaking is impossible by construction:** Because only `p_win` removes from `g`, ANY destination acceptance `0 <= acc[p_win] <= r` commits the exact contiguous head prefix `offerSeq[p_win][0..acc-1]`, leaving the rejected suffix undisturbed at the front/top in exact original order.
    2. **Full `Width >= 2` throughput** when a single pipe drains an ordered cell (e.g., `Width = 2` moves `[A, B]` in 1 tick).
    3. **Zero livelock / exact `_orot` fairness:** If `p0`'s destination is full on tick `t`, `_orot[g]` still advances past `p0`, so `p1` claims the mouth on tick `t+1` and pops `A` cleanly.
    4. **Single-pass `Offer -> Accept -> Move` preserved:** Zero retracted acceptances, zero wasted destination room, zero `_irot` corruption.

### Fork 3 — Multi-Pipe Same-Tick Arrival Order into `Fifo` / `Lifo` Cells
- **Stand:** Enqueue/push parcels in **exact unit-by-unit `_irot[g]` acceptance order** recorded during Phase 4 (`Accept`).
- **Exact Settlement Algorithm (Phases 4–5):**
  ```csharp
  // Phase 4 (Accept) on finite destination cell g with room = cap - n0Tot[g]:
  var acceptSeq = new List<VesselParcel>(); // per finite destination cell g
  while (room > 0) {
      // Exact Core/M3a _irot[g] scan over inc[g] from pos -> chosen pipe key
      var srcParcel = offerSeq[chosen][acc[chosen]];
      var dstKind = moves[chosen].Dir.DstKindOf[srcParcel.Kind];
      var dstId = (CellDisciplineOf(g) == Bag || moves[chosen].Dir.Coarsened) ? 0 : srcParcel.Id;
      acceptSeq[g].Add(new VesselParcel(dstId, dstKind));
      want[chosen]--; acc[chosen]++; room--;
      pos = (hit + 1) % list.Count;
  }
  _irot[g] = pos;

  // Phase 5 (Move) on every finite Fifo/Lifo cell g:
  // 1. Pop acc[p_win] parcels from front (Fifo: RemoveRange(0, a)) or top (Lifo: RemoveRange(Count - a, a)).
  // 2. Append acceptSeq[g] in exact acceptance order:
  //    - Fifo: list.AddRange(acceptSeq[g])  (new arrivals enter back; cannot exit same tick).
  //    - Lifo: list.AddRange(acceptSeq[g])  (last accepted ends on top for next tick).
  ```
- **Properties:**
  - `Fifo -> Fifo` (`Width = 2`, `[A, B]`): offers `[A, B]`, arrives `[A, B]` (**order-preserving**).
  - `Lifo -> Lifo` (`Width = 2`, `[bottom: A, top: B]`): pops `[B, A]`, pushes `B` then `A` -> `[bottom: B, top: A]` (**physical stack inversion**).
  - Simultaneous drain + receive respects start-of-tick `room = cap - n0Tot[g]`, so `remaining + acceptSeq[g].Count <= cap` always holds and no parcel enters and exits in the same tick.

### Fork 4 — Parcel IDs, Exterior `*` Supply, Rule B Erasure & Conservation
- **Parcel IDs:** `int Id`: `0` = anonymous/fungible; `> 0` = opaque distinct parcel handle (no English tags, no semantic ordering).
- **Exterior `*` Supply:** Always emits **anonymous `VesselParcel(Id: 0, Kind)`** tokens (never mints positive IDs ex nihilo!). Still obeys M3a's `AmbiguousExteriorSupply` rule for `K >= 2` and still occupies physical FIFO/LIFO slots (can head-block tracked parcels behind it!). Tracked positive IDs live only in finite conserved `Fifo`/`Lifo` cells.
- **Rule B (Irreversible Identity Erasure):**
  - Entering a **`Bag` cell** or crossing a **`CollapseToBulk` seam** sets `Id = 0` (`IdErased = true`) and emits `VesselIdPressureKind.IdentityErased`.
  - Drawing from a `Bag` cell always offers `VesselParcel(Id: 0, Kind)`. A parcel's positive `Id` can **never** be recovered once mixed into a `Bag`.
  - Crossing a **`Bijection` seam** between `Fifo`/`Lifo` cells preserves `Id` and maps `Kind` via `DstKindOf[sk]`.
- **Rule A ("Fungible Until a Machine Cares"):** Connected component with all `Bag` cells and no identity clauses (`ParcelAt`/`ParcelDelivered`/`ArrivalOrder`) collapses identically to M3a `W-typed` (`VesselIdCollapse.Analyze`).
- **Per-Parcel Conservation Assert (Step 5 every tick):**
  1. **No Cloning:** Every `Id > 0` exists in **at most one** cell across the world.
  2. **No Creation / No Teleportation:** Every `Id > 0` present at tick `t` was present at `t-1`; if its `(Machine, Cell)` changed, an accepted `VesselIdTransfer` at tick `t` carries that exact `Id` from old cell to new cell.
  3. **Exact Erasure Accounting:** Every `Id > 0` present at `t-1` and absent at `t` has an accepted `VesselIdTransfer` at tick `t` with `IdErased == true` (destination `*`, `Bag`, or `CollapseToBulk`).
  4. **Histogram Sync:** Every `Fifo`/`Lifo` cell satisfies `Parcels.Count == Scalar.N` and kind-histogram `== Vec`.

### Fork 5 — Minimal Clauses, `VesselIdBodyKey`, LIFO Planner Subgoal & Suites I–L
1. **Minimal Clauses (`public abstract record VesselIdClause;` — never deriving from `VesselGoalClause`):**
   - `VesselIdTypedClause(VesselTypedClause Inner)` (reuses M3a count/flow/word clauses cleanly).
   - `VesselIdParcelAtClause(int Machine, int Cell, int ParcelId, VesselTickWindow Window, bool Present = true, int? DepthFromHead = null, VesselWindowQuantifier Quantifier = VesselWindowQuantifier.All)` (`DepthFromHead == 0` is front of FIFO / top of LIFO; `Present == true` on a `Bag` is `Unmet`, on formal proxy is `Unobserved`).
   - `VesselIdParcelDeliveredClause(int Machine, int? Cell, int ParcelId, int Direction, IReadOnlyList<int> CounterpartOwners, IReadOnlyList<int> PipeOwners, VesselTickWindow Window, bool Expected = true)`.
   - `VesselIdArrivalOrderClause(int Machine, int? Cell, IReadOnlyList<int> ExpectedParcelIds, int Direction, VesselTickWindow Window)` (checks exact ordered sequence of positive IDs crossing in `Direction`).
2. **Harness Break Taxonomy (`VesselIdBreakKind`):** Extends M3a with `IdentitySwap` (a protected `ParcelAt`/`ParcelDelivered` for `ParcelId = p` fails in driven while holding in control AND a *different* parcel `q != p` of the same kind arrived at that cell/port — cleanly separating fungible-swap cheats from wrong-kind `Contamination`!).
3. **Alpha-Renaming `VesselIdBodyKey`:**
   - Includes `CellDisciplines` (`B`/`F`/`L`) in `CellColor` and `Structure`.
   - For each `(cPerm, kPerm)`, canonicalizes `InitialParcels` in **O(N) without `P!` blowup**: scan cells `nc = 0..cCount-1` and slots `0..len-1`, assigning each newly seen positive `ParcelId` the next sequential rank `1, 2, ...` (`0` stays `0`). Since every positive ID occurs at most once, this yields an exact alpha-renaming normal form! Retains `U:{Guid}` cap-hit tagging on both `Structure` and `State`.
4. **Bounded LIFO Unblocking Planner (`VesselIdPlanner`):**
   - Strictly metered (`PlanRecordingMeter`, `VesselPlanBudget(MaxSteps: 3, MaxForks: 48, MaxRecordings: 96)`, Fiat-forbidden).
   - **Anchor A (Distinct-kind `HeadBlocked`):** On `HeadBlocked(OwnerMachine: om, OwnerCell: oc, BlockingKind: bk)`, propose recruiting a spare or `@0: add oc-stage 1 #bk` to any non-target finite staging cell with room (or `*`) — 1-step unblocking!
   - **Anchor B (Same-kind Buried Parcel `DepthFromHead = d > 0`):** Locate failing `ParcelAt`/`ParcelDelivered` target `id` at depth `d > 0` in `Lifo` (or `Fifo`) cell `(om, oc)`. For each candidate staging cell `s != oc, s != targetCell` with room `>= d`:
     - If an active pipe `pk` already leaves `oc` toward `targetCell`: propose 2-step timed diversion **`@0: retarget pk oc s`** + **`@d: retarget pk oc targetCell`** (ticks `1..d` pop the `d` blockers into staging `s`; tick `d+1` extracts newly uncovered `id` straight to `targetCell` without contaminating `targetCell`!).
     - If no pipe leaves `oc` yet: propose **`@0: add oc-s 1`** + **`@d: cut <newPipe>`** + **`@d: add oc-targetCell 1`** (or recruiting an existing staging spare!).
5. **Reverse Discipline Discovery (`VesselIdDiscovery`):**
   - Parametric English-free atoms: `OrderPreservingAtom(inPort, outPort)` (`[1,2] -> [1,2]`), `OrderReversingAtom(inPort, outPort)` (`[1,2] -> [2,1]`), `IdentityErasingAtom(inPort, outPort)` (`[1,2] -> [0,0]`), `HeadBlockingAtom(inPort, outPort, passK, blockK)` (driven `HeadBlocked` absent from control).
   - Exact S+/S- conjunction induction separates `Fifo` vs. `Lifo` vs. `Bag` on held-out bodies with zero English tags.

---

## 3. Staged Build Plan, File Map, Acceptance Suites & Risks

### Stage `M3b-1`: Core `W-identity` Kernel, Stitch, Pressure, Collapse & Parity
- **Files to add under `Gojo.EncodingC/Vessel/Identity/`:**
  - `VesselIdModel.cs`, `VesselIdText.cs` (superset of `VesselTypedText`: `C 4 F [1#0,2#1]`, `C 4 L [1,2]`), `VesselIdStitch.cs` (delegates to `VesselTypedStitch` + checks `DuplicateParcelId` & `UnsupportedIdentityCost`), `VesselIdRuntime.cs` (`VesselIdWorld`), `VesselIdEdits.cs` (preserves `CellDisciplines`/`Parcels`, blocks duplicate positive IDs & illegal live edits), `VesselIdPressure.cs`, `VesselIdCollapse.cs` (Rule A analyzer).
- **Acceptance Tests (`VesselM3bParityTests.cs` & `VesselM3bKernelTests.cs`):**
  - **Suite I (Parity & Conservation):**
    - `I1`: All `210` `primitives_library.md` blocks + 200 seeded random `Bag`-only `W-typed` worlds match `VesselTypedWorld` / `VesselTypedPressure` **bit-for-bit**.
    - `I2`: Per-parcel uniqueness (no cloning, no creation, no teleportation, exact erasure ledger) holds across multi-machine bijective + coarsening + `Bag`/`Fifo`/`Lifo` stress worlds.
    - `I3`: Rule A collapse differential proof: 100 random `Bag`-only components match `ToTypedBase()` tick-for-tick; adding one `Fifo`/`Lifo` cell flips only its component.
  - **Suite J (FIFO/LIFO Mechanics & Refusals):**
    - `J1`: FIFO tunnel (`[1,2] -> [1,2]`) vs. LIFO stack (`[1,2] -> [2,1]`), `Width = 2` FIFO-to-FIFO preservation vs. LIFO-to-LIFO stack inversion.
    - `J2`: Strict selective head-blocking (`HeadBlocked` witness when `#1` sits ahead of `#0`; sibling `#1` pipe clears blocker cleanly).
    - `J3`: Rejected-offer no-overtaking proof (two outgoing pipes `p0 -> full`, `p1 -> open` from `Fifo [1, 2]`: tick 1 rejects `1`, `2` does NOT jump over `1`; tick 2 `_orot` gives mouth to `p1` which takes `1`).
    - `J4`: Multi-pipe same-tick `_irot` arrival order into `Fifo` and `Lifo` + simultaneous drain/receive without same-tick passthrough.
    - `J5`: Rule B irreversible `Bag` & `CollapseToBulk` erasure (`Id -> 0`, `IdentityErased`), exterior `*` anonymous `Id = 0` supply, `DuplicateParcelId` / `UnsupportedIdentityCost` refusals as data, `CallerUntouched`.
- **#1 Risk & Mitigation (`M3b-1`):** Subtly altering `Bag` `_orot`/`_irot` or `inc[g]` behavior when adding ordered-cell branches. *Mitigation:* Keep the `Bag` offer/accept code path verbatim from `VesselTypedRuntime` and gate `M3b-1` on `I1` bit-identical differential parity.

### Stage `M3b-2`: Certifier, Planner, Harness, BodyKey, Discovery & Hygiene
- **Files to add under `Gojo.EncodingC/Vessel/Identity/`:**
  - `VesselIdCertify.cs`, `VesselIdPlanner.cs`, `VesselIdHarness.cs`, `VesselIdBodyKey.cs`, `VesselIdDiscovery.cs`.
- **Acceptance Tests (`VesselM3bWallBreakerTests.cs` & `VesselM3bDiscoveryHygieneTests.cs`):**
  - **Suite K (Wall Breakers & Planner):**
    - `K1` (**Coat-Check / Valet Exact-Return**): Honest `Fifo`/`Lifo` locker returns customer's exact parcel `1#0` (`Supports`); fungible `Bag` coat-check or swapped valet returning `2#0` of the same kind fails (`Breaks(IdentitySwap)` when protected, `Resists` when in response).
    - `K2` (**FIFO Milk-Rotation / Ticket-Line vs. LIFO Plate-Stack**): Identical capacities, counts, and kinds (`#0`); `ArrivalOrder([1,2])` cleanly separates FIFO (`Supports`) from LIFO (`Resists`) and `Bag` (`Breaks`/`Resists`).
    - `K3` (**LIFO Dead-End Garage / Buried-Cargo Planner**): Both (a) distinct-kind `HeadBlocked` (`[bottom: 1#0, top: 2#1]`) solved in 1 step (`@0: add 0-2 1 #1`) and (b) same-kind buried target (`[bottom: 1#0, top: 2#0]`) solved in 2 timed steps (`@0: retarget 0 0 2`, `@1: retarget 0 0 1`), delivering `1` to `c1` with zero contamination of `c1` by `2`, strictly within meter/budget and `CallerUntouched`.
  - **Suite L (BodyKey, Discovery & Hygiene):**
    - `L1`: `VesselIdBodyKey` alpha-renaming invariance (`[10#0, 20#1]` == `[7#0, 3#1]`), slot-order sensitivity (`[10#0, 20#1]` != `[20#1, 10#0]`), `Fifo != Lifo != Bag`, and `U:{Guid}` cap-hit honesty on both `Structure` and `State`.
    - `L2`: `VesselIdDiscovery` reverse-induces `Fifo` vs. `Lifo` vs. `Bag` contracts from arrival-order probes with zero English tags and zero false-safe generalization on held-out bodies.
    - `L3`: Static & reflection hygiene gate: 18 Core files SHA-256 unchanged, zero `float`/`double`/`decimal`/`Math.`, zero `.Lens`/`.Assumption`, zero English domain literals, zero refusal-string parsing, and zero types in `Identity/` deriving from `VesselGoalClause` or `VesselTypedClause`.
- **#1 Risk & Mitigation (`M3b-2`):** Planner combinatorial explosion on multi-step timed `retarget` edits (`ticks × pipes × cells`). *Mitigation:* Anchor strictly on exact buried parcel depth `d` (`@0` divert, `@d` restore) and `HeadBlocked` `BlockingKind`, keeping branching `O(stagingCells)` and wrapping every call in `PlanRecordingMeter`.
