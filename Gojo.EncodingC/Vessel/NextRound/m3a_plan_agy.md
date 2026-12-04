# Milestone 3a (`W-typed` + Dual Stitching) — Technical Design Proposal (Agy)

**Baseline:** `3448ac57` (`899 / 899` tests passing; `36 / 36` items & `72 / 72` probes sealed blind corpus; 18 Core files SHA-256 locked).  
**Scope:** `M3a-0` (Dual-Stitching Conformance on untouched `VESSEL-3`) + `M3a-1`/`M3a-2` (Incubated `W-typed` shared-capacity multi-kind kernel in `Gojo.EncodingC/Vessel/Typed/` + thin M1/M2 integration). All 18 `Gojo.Encoding/Core/Vessel/` files remain 100% untouched throughout M3a.

---

## 1. Audit of Core `VESSEL-3` Settlement & Stitch Laws (`3448ac57`)

Any `K = 1` execution in `Gojo.EncodingC/Vessel/Typed/` MUST reproduce these exact Core mechanics bit-for-bit:

1. **Resolution & One-Taker Rule (`VesselRuntime.cs:639-741`, `VesselStitch.cs:166-202`):**
   - `Cells` enumerates non-proxy cells in `(mi, ci)` ascending order; bound proxies resolve `Gid[(mi, ci)]` to the owner's `Gid`; formal proxies (`?`) and dangling proxies resolve to `null` and put incident pipes into `Skip`.
   - Only **proxy** pipes (`m.Proxy.ContainsKey(c)`) register as foreign takers (`VesselRuntime.cs:699`). The lowest machine index `first = uses[0].Mi` wins; every other foreign machine's pipe touching `g` is added to `Skip` + `Refused`.
   - `Reresolve()` (`VesselRuntime.cs:617-637`) preserves `_orot[g]` and `_irot[g]` keyed by surviving `(Mi, Ci)`.
2. **Initialization (`VesselRuntime.cs:757-775`):**
   - `FreshState()` initializes `N = InitialN`, `F/T/B/D = 0`, `L/K/GWord = AllMask`, `A = 1`.
   - `Init()` runs **double `Judge()`**: `Judge(st, null)` → `Gather()` → zero `G/R/S` → `Judge(st, null)` so socket-dependent landmarks settle at `t = 0`.
3. **Tick Order (`VesselRuntime.cs:832-1054`):**
   - **Step 1 (`Recruit`, `835-847`):** Dormant, non-skipped `P~` spares whose `Recruit` gates all hold on pre-tick `State` flip `p.Active = true` and participate in **same-tick** Step 2.
   - **Step 2 (`Open pipes`, `850-869`):** Active, non-skipped, `Gated(p, st)` pipes with `s = Step(p, st) != 0` enter `moves[(mi, k)] = (SrcGid, DstGid, s)` (with `Ends(p, -1) = (p.B, p.A)`).
   - **Incident list (`inc[g]`, `872-888`):** Crucial parity detail! `inc[g]` contains **all** active, non-skipped pipes touching `g` on *either* endpoint (`p.A` or `p.B`) in `(mi, k)` order — **including gated-closed or reverse-direction pipes** — and `_orot[g]` / `_irot[g]` index modulo `inc[g].Count`!
   - **Step 3 (`Offer`, `893-932`):** Snapshot pre-tick `n0[g]`. Exterior `*` sources offer full `pipe.Width` without touching `_orot`. Finite sources with `outs.Count > 0` start at `pos = _orot[g] % list.Count`, allocate 1 unit per step to the first `outs` pipe with `offer < Width` and `Cost <= left`, decrement `left -= Cost`, advance `pos = (hit + 1) % list.Count`, and write `_orot[g] = pos`.
   - **Step 4 (`Accept`, `935-976`):** Exterior `*` sinks accept full `offer[key]`. Finite destinations with `ins.Count > 0` compute **pre-tick** `room = cap - n0[g]` (room freed this tick is NOT reusable until next tick!), scan from `pos = _irot[g] % list.Count`, grant 1 unit per step while `room > 0`, advance `pos = (hit + 1) % list.Count`, and write `_irot[g] = pos` (even when `room == 0`, normalizing modulo `list.Count`).
   - **Step 5 (`Move & Accounting`, `979-1046`):** `n1[src] -= acc * Cost`, `n1[dst] += acc`; verify `0 <= n1[g] <= cap` and `finSum1 - finSum0 == expect`; record `F = acc * step`, `T += F`, `B = offer - acc`, `D = (Cap(src) != null ? Width - offer : 0)`.
   - **Steps 6–7 (`Judge` & `Gather`, `1049-1053`):** `Judge(nst, prev)` updates landmarks/joins/goals; `Gather()` copies port words into peer sockets for the *next* tick (applying `Reorient` when `peer.Orient != m.Orient`).
4. **Pressure & Diff Laws (`VesselPressure.cs:164-375`, `VesselDiff.cs:161-345`):**
   - `VesselPressureRead` snapshots pre-tick `n0`, `DstStartRoom`, `incomingMoves`, `outgoingMoves`, and `willRecruit` *before* `Tick()` to separate `BlockedByRoom` (`DstStartRoom == 0`), `RoomContested` (`rivals >= 2`), `RoomShort`, `SourceContested`, and `ShortAtSource`, plus `VesselAcceptedTransfer` resolved to true owner `(SrcM, SrcC) -> (DstM, DstC)`.
   - `VesselDiff` enforces three-way honesty (`Changed | Unchanged | Unobserved`): `AllMask`, empty mask `0`, open slots, unread cells, world refusals, and non-nested overlapping word supports **never** collapse into `Unchanged`; omitted sites stay `NotSelected`/`Unobserved`, never `0`.

---

## 2. Firm Stands on the 4 Low-Level Design Forks

### Fork 1 — Exterior `*` Supply Semantics
- **Decision:** When `K > 1`, any pipe whose source is an exterior `*` cell MUST declare a **single** kind (`KindMask` popcount == 1, e.g., `#0`). An unselective or multi-kind pipe drawing from `*` is refused as data (`AmbiguousExteriorSupply`). At `K = 1`, bare `P ext-dst w` defaults to `#0` (100% `VESSEL-3` parity). Draining **into** an exterior `*` sink permits any `KindMask` (recording per-kind exterior outflow).
- **Rationale:** `*` has no finite stock vector; pulling from `*` via `_krot` would fabricate an arbitrary phase-dependent 50/50 stream. Requiring single-kind `#k` on `*` supplies makes pure streams explicit and mixed streams trivially authorable as two parallel supplies (`P ext-0 1 #0` + `P ext-0 1 #1`) pouring into one shared mixer cell.

### Fork 2 — `_krot` Cursor Advance Rule
- **Decision:** Per-cell `_krot[g]` advances **per-offered-unit inside `Offer`** (`kPos = (chosenKind + 1) % K`), storing an ordered unit-kind list `offerSeq[pipe]` (length `<= pipe.Width`) that `Accept` consumes head-first as destination `_irot[g]` grants shared room.
- **Algorithm (inside `Offer` at finite cell `g` with `outs.Count > 0`):**
  ```csharp
  int[] left = (int[])n0[g].Clone(); // length = worldKindCount (or local K)
  int pPos = _orot[g] % list.Count;
  int kPos = _krot[g] % kindCount;
  while (true)
  {
      int? hitPipe = null;
      int hitKind = -1;
      for (var d = 0; d < list.Count; d++)
      {
          var idx = (pPos + d) % list.Count;
          var key = list[idx];
          if (!outs.Contains(key)) continue;
          var pipe = GetPipe(key);
          if (offerSeq[key].Count >= pipe.Width) continue;
          // Scan permitted kinds from kPos for first k with left[k] >= pipe.Cost
          for (var kd = 0; kd < kindCount; kd++)
          {
              var k = (kPos + kd) % kindCount;
              if (((pipe.WorldKindMask >> k) & 1) != 0 && left[k] >= pipe.Cost)
              {
                  hitPipe = idx;
                  hitKind = k;
                  break;
              }
          }
          if (hitPipe is not null) break;
      }
      if (hitPipe is null) break;
      var chosen = list[hitPipe.Value];
      offerSeq[chosen].Add(hitKind);
      left[hitKind] -= GetPipe(chosen).Cost;
      pPos = (hitPipe.Value + 1) % list.Count;
      kPos = (hitKind + 1) % kindCount;
  }
  _orot[g] = pPos;
  _krot[g] = kPos;
  ```
- **Invariants guaranteed:**
  1. **Bit-identical `K = 1` parity:** `kindCount == 1` → `k = 0`, `kPos = 0`, `offerSeq[chosen].Count == offer[chosen]`, identical `_orot` and `_irot` trajectories!
  2. **Zero double-offering & zero starvation:** Each unit of `left[k]` is offered at most once; unaccepted tail entries in `offerSeq` simply stay in `src` (never deducted in Step 5).
  3. **Exact Rule A Slurry Collapse:** If all pipes in a component have `KindMask == all` and `Cost == 1`, the condition `exists k: left[k] >= 1` is equivalent to `Sum(left) >= 1`, so `offerSeq[pipe].Count`, `acc[pipe]`, and `Sum(n1[g])` match `K = 1` **identically on every tick**!

### Fork 3 — Seam Union-Find Normalization vs. Runtime Translation
- **Decision:** **Hybrid `Init()` Union-Find for bijective seams + explicit directed coarsening boundaries for many-to-one (`K > 1 -> K = 1`) slurry collapse!**
- **Why pure union-find alone has a fatal bug:** If `Machine A (K=2)` pours into a `K=1` slurry sink `B` (`{0->0, 1->0}`) *and* also connects to a `K=2` coffee filter `C` (`{0->0, 1->1}`), naive union-find transitively equates `A.#0 == A.#1`, corrupting `A` and `C`!
- **Exact algorithm in `VesselTypedStitch` / `VesselTypedWorld.Resolve()`:**
  1. Classify every material seam `(Machine, Slot -> Peer, PeerLane, KindMap)`:
     - **Bijective (`K_m == K_p` and `KindMap` is a permutation):** Union `(m, k)` with `(p, KindMap[k])` in a DSU over all `(mi, k)` pairs.
     - **Coarsening (`K_src > 1, K_dst == 1`, all `KindMap[k] == 0`):** Do **NOT** union in DSU! Validate structurally that **every** pipe touching the seam proxy only moves material `K_src -> K_dst` (never `K_dst -> K_src`, which is refused as `OneToManyRefused` — Rule B!).
     - **Any other non-bijective / one-to-many map:** Refuse cleanly as `InvalidKindMap` / `OneToManyRefused`.
  2. **Cycle conflict check:** For every machine `m` and every distinct pair `0 <= k1 < k2 < m.KindCount`, assert `Find(m, k1) != Find(m, k2)`. If equal → refuse stitch cleanly as `KindCycleConflict`!
  3. Assign each DSU root a compact internal world kind ID `0..W-1`, building `localToWorld[mi][k]` and `worldToLocal[mi][wk]`. Bijective transfers run directly on `WorldKind` with zero runtime overhead; coarsening transfers map any accepted source `wk` to destination's sole kind `localToWorld[dstM][0]` and tag `VesselTypedAcceptedTransfer.Coarsened = true`.

### Fork 4 — Minimal Typed M1/M2 Integration Seam (Anti-Bloat)
- **Clauses:** Add `int? Kind = null` (`null` = aggregate across all local kinds) to `VesselTypedCountClause` and `VesselTypedFlowTerm`.
- **M1 Typed Binder (`O(1)` per anchor — zero `2^K` search):**
  - On `BlockedByRoom` blocking a `#k` pipe into `(dstM, dstC)`: spawn a shared-room subgoal `TotalCount(dstM, dstC) < Cap` — binding to existing drain/recruit/cut actions on *any* occupying kind `j != k` (*"drain `#1` to unblock `#0`"* on `A10`).
  - On `Flow(Kind: badK, MaxAccepted: 0)` exceeded by pipe `p`: emit **at most 3 bindings**: (1) narrow `p`'s mask `mask p ~(1 << badK)`, (2) add a `#badK`-selective reject route if an alternate target cell exists (`B05`), or (3) `cut p`.
- **M2 Typed Body Key, Collateral & Role Atoms:**
  - `VesselTypedBodyKey(Structure, State, Unique)`: WL color refinement over `(Cap, InitialN[], PipeIncidence + KindMask, MarkIncidence + Kind)` + capped-720 search over **cell permutations × unpinned local kind permutations** (`Unique` fallback on cap hit).
  - `VesselTypedBreakKind`: adds `Contamination` (accepted arrival of a forbidden kind `k` in a protected/collector cell, absent on control run).
  - **3 Parametric Role Atoms** (zero English names; port- & slice-kind-indexed):
    1. `ReachKindAtom(int FromPort, int ToPort, int Kind, VesselAtomGating Gating, int? SignalPort, int MinCap)`
    2. `LeakKindAtom(int StorePort, int Kind, VesselAtomGating Gating)`
    3. `SharedRoomClogAtom(int InPort, int OutPort, int PassKind, int BlockKind)` (shared finite cell on path where `PassKind` exits while `BlockKind` has no active exit).

---

## 3. Concrete Buildable Interfaces & Algorithms (`M3a-0`, `M3a-1`, `M3a-2`)

### `M3a-0`: Dual-Stitching Conformance (Zero Substrate Changes)
- Pure xUnit test suite in `Gojo.EncodingC/Vessel/VesselM3DualStitchTests.cs` using existing Core `VesselStitch`, `VesselAssemble`, `VesselCertify`, `VesselHarness`:
  - **Buyer ↔ Seller perspective flip:** Two symmetric `Trader` machines (untyped 2-port: `port 0 = out`, `port 1 = in`, plus optional opposed `Orient` `M` vs `M -` word handshake). Assert that stitching `(Part 0 = Buyer, Part 1 = Seller)` vs. `(Part 0 = Seller, Part 1 = Buyer)` produces **identical** accepted transfer counts, mirrored owner pairs, matching settled counts, and that Buyer's protected avoidance clause equals Seller's dual response clause.
  - **Farmer → Grocer → Customer 3-party chain:** Multi-hop exchange where `Grocer` mediates both seams without direct `Farmer ↔ Customer` coupling; verify conservation across all 3 machines and `Reopen()` witness fidelity.
  - **Asymmetric agency control:** Active-puller vs. passive-holder (proving perspective flip swaps seam polarity & `Orient`, never silently erasing who owns the active pipe!).

### `M3a-1`: Shared-Room Typed Kernel + `K = 1` Parity Gate (`Gojo.EncodingC/Vessel/Typed/`)
```csharp
namespace Gojo.EncodingC.Vessel.Typed;

public static class VesselTypedLimits { public const int MaxKinds = 4; }

public sealed record VesselTypedPipe(
    int A, int B, int Width, int Cost, VesselRef? Use, bool Neg,
    List<VesselGate> Gates, bool Spare, List<VesselGate>? Recruit,
    int KindMask = 1) // bitmask over owner machine's local kinds [0..KindCount-1]
{
    public bool Active { get; set; } = !Spare;
}

public sealed class VesselTypedMachine
{
    public int Orient { get; set; } = 1;
    public int KindCount { get; set; } = 1; // 1..4; 1 == exact VESSEL-3
    public List<int?> Cap { get; set; } = [];
    public List<int[]> InitialN { get; set; } = []; // each length == KindCount
    public Dictionary<int, VesselEndpoint> Proxy { get; set; } = [];
    public List<(int A, int B)> Pins { get; set; } = [];
    public List<VesselTypedPipe> Pipes { get; set; } = [];
    public List<VesselMark> Marks { get; set; } = []; // supports "n0" (total), "m0" (shared room), "n0#k" (local kind k)
    public List<VesselGoal> Goals { get; set; } = [];
    public List<VesselJoin> Joins { get; set; } = [];
    public List<VesselRef> Port { get; set; } = [];
    public List<VesselEndpoint> Sockets { get; set; } = [];
    public VesselTypedMachineState? State { get; set; }
    public static VesselTypedMachine FromVessel3(VesselMachine m) { /* K=1 lossless lift */ }
}

public enum VesselTypedStitchRefusalKind
{
    None, Structural, ContestedTaker, InvalidKindMap, KindCycleConflict, OneToManyRefused, AmbiguousExteriorSupply
}

public sealed record VesselTypedBinding(
    int Machine, VesselSlotKind Kind, int Slot, int Peer, int PeerLane,
    IReadOnlyList<int>? KindMap = null, // length == Machine.KindCount; null => identity when KindCounts match
    bool AllowOpposed = true);

public readonly record struct VesselTypedAcceptedTransfer(
    int Tick, int PipeMachine, int Pipe,
    int SrcOwnerMachine, int SrcOwnerCell, int SrcLocalKind,
    int DstOwnerMachine, int DstOwnerCell, int DstLocalKind,
    int SignedFlow, int Amount, bool Coarsened);
```
- **Per-kind landmarks (`VesselTypedRuntime`):** Parse `"n<c>#<k>"` (validating `0 <= k < KindCount` as data refusal if out of range). Bare `"n<c>"` returns `Sum_k N[c][k]`; `"m<c>"` returns `Cap[c] - Sum_k N[c][k]`; `"p<c>"` sums totals across `PinGroup(c)`.
- **Per-kind conservation check (every tick):** For every bijective world kind `wk` (not crossing a coarsening seam), verify `finSum1[wk] - finSum0[wk] == extIn[wk] - extOut[wk]`; across all finite cells verify `Sum_k n1[g][k] <= Cap[g]` and total finite delta equals total exterior delta.
- **`VesselTypedDiff`:** Compares per-kind count vectors `[0..K-1]` on selected cells (returning `Changed` if *any* selected kind differs even when total `Sum` is equal, and `Unobserved` for unselected kinds or gaps — never defaulting omitted kinds to `0`).
- **`K = 1` Differential Parity Harness:** Lifts any `IReadOnlyList<VesselMachine>` via `FromVessel3`, runs both Core `VesselPressureRead`/`VesselProject` and `VesselTypedPressureRead`/`VesselTypedProject`, and asserts **exact equality** on every tick's cell counts, flows, backpressures, deficits, landmark masks, socket words, pressure event sequences, and accepted transfers across all 36/36 blind corpus items (72/72 probes) + 100 seeded random VESSEL-3 worlds!

### `M3a-2`: Unselective Bulk Pipes, Slurry Collapse & Thin M1/M2 Integration
- **Files:**
  - `Typed/VesselTypedCertify.cs`: single-path metered certifier (`IVesselReplayMeter`, `CallerUntouched`, Fiat guard blocking `fill`/`cell` with non-zero stock, `Count`/`Flow`/`Word` clauses with optional `int? Kind`).
  - `Typed/VesselTypedPlanner.cs`: thin bounded M1 planner/repair adapter supporting `A10` (*drain `#1` to unblock `#0`*) and `B05` (*mask pipe / add reject route*), strictly sharing `IVesselReplayMeter` and `VesselPlanBudget`.
  - `Typed/VesselTypedBodyKey.cs`: WL refinement + 720-cap permutation canonicalization over cells × unpinned local kinds (`Unique` fallback).
  - `Typed/VesselTypedHarness.cs`: paired driven vs. driver-inert control runner with `Contamination` collateral classification, typed `VesselTypedFacetSlice`, and reversible-mix vs. `K=1` slurry collapse verification.
  - `Typed/VesselTypedRoleInduction.cs`: S/G version-space induction over `(ReachKindAtom, LeakKindAtom, SharedRoomClogAtom)` learning selectivity (`passes #0`, `blocks #1`) with zero English tags and full kind-permutation + cell-renumbering invariance.

---

## 4. Acceptance Test Matrix (`Suites E–H`) & Staged Plan

| Stage | Files Added (`Gojo.EncodingC/Vessel/`) | Falsifiable Exit Gates | #1 Risk & Mitigation |
|---|---|---|---|
| **M3a-0** (~6 tests) | `VesselM3DualStitchTests.cs` | **Suite E:** Buyer ↔ Seller perspective flip yields identical transfers & dual avoidance/response equivalence; Farmer → Grocer → Customer 3-party chain conserves stock & reopens cleanly; asymmetric taker agency stays distinct; `899/899` + 18-Core-file SHA green. | **Risk:** Mistaking agency asymmetry for pure perspective symmetry. **Mitigation:** Explicit asymmetric taker control test proving pipe ownership does not silently flip. |
| **M3a-1** (~16 tests) | `Typed/VesselTypedModel.cs`, `Typed/VesselTypedStitch.cs`, `Typed/VesselTypedRuntime.cs`, `Typed/VesselTypedPressure.cs`, `Typed/VesselTypedDiff.cs`, `VesselM3TypedKernelTests.cs` | **Suite F:** (F1) `K = 1` bit-identical parity on all **36/36** blind corpus items (72/72 probes) + 100 random VESSEL-3 worlds; (F2) shared-room contention (`room = 1`, `#0` vs `#1` competing offers, exact rotor fairness, no same-tick room reuse); (F3) per-kind conservation & `n<c>#<k>` landmarks; (F4) seam kind-map bijections (`Trader ↔ Trader`), 3-party chain, `KindCycleConflict` refusal, `OneToManyRefused`, `AmbiguousExteriorSupply` refusal; (F5) `VesselTypedDiff` detects equal-total opposite-mix change & keeps omitted kinds `Unobserved`. | **Risk:** Subtle `_orot`/`_irot` cursor drift on `K = 1` (e.g., `inc[g]` filtering or `room == 0` modulo step). **Mitigation:** Mandatory 36-item + 100-random differential parity gate against Core before writing M3a-2. |
| **M3a-2** (~16 tests) | `Typed/VesselTypedCertify.cs`, `Typed/VesselTypedPlanner.cs`, `Typed/VesselTypedBodyKey.cs`, `Typed/VesselTypedHarness.cs`, `Typed/VesselTypedRoleInduction.cs`, `VesselM3WallBreakerTests.cs`, `VesselM3DiscoveryTests.cs`, `VesselM3HygieneTests.cs` | **Suite G (Wall Breakers):** (G1) Rule A exact slurry collapse (unselective component matches `K = 1` totals tick-for-tick) + Rule B `K = 2 -> K = 1` irreversible collapse vs. reversible `K = 2` bucket-to-filter chain; (G2) `A10` mixed cargo + M1 planner solves *"drain `#1` to unblock `#0`"* subgoal; (G3) `B05` reject diverter + M1 repair synthesizes `#0`-mask / `#1`-reject route; (G4) *coffee filter* (`#0` passes, `#1` trapped & clogs shared room) vs. unselective *colander* (`Breaks(Contamination)`), defeating M2's count-weir/quota hacks; (G5) *gravy fat separator* (`L n0#0 0`, `#0` then `#1`) vs. *top-pouring jug* (`L n0#1 0`, `#1` then `#0`) with **zero global rank**. **Suite H (M2 & Hygiene):** (H1) `VesselTypedBodyKey` invariant across cell + kind permutations & cap-hit `Unique`; (H2) reverse S/G induction learns selectivity (`passes #0`, `blocks #1`) with zero false-safe on held-out bodies; (H3) static hygiene scan (18 Core SHA unchanged, zero floats/`Math`, zero English kind strings, strict `IVesselReplayMeter` cap, `CallerUntouched`). | **Risk:** Combinatorial explosion in `VesselTypedBodyKey` (`n! * K!`) or `VesselTypedPlanner` (`2^K` masks). **Mitigation:** Hard `K <= 4` cap, `720` combined permutation cap with `Unique` fallback, and anchor-driven `O(1)` kind bindings only. |

**Promotion Gate (Post-M3a, NOT inside M3a):** Only after Suites E–H pass (`~38` new tests + `899` baseline green, `0` warnings) AND a fresh blind cross-model sanity check verifies unseen `W-typed` concepts (and confirms FIFO/LIFO & `W-mobile` still honestly fail/refuse), promote `Typed/` into `Gojo.Encoding/Core/Vessel/` in one reviewed commit behind `V 4` and delete the spike executor.
