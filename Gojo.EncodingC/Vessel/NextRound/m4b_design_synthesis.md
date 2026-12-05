# Milestone 4B (Core `VESSEL-5`) Unified Design Synthesis

**Baseline:** Commit `8e7fc892` (Core `VESSEL-4` + Milestone 4A, 1,030/1,030 tests green).  
**Input:** Two-round independent design & cross-review across Codex, Claude, and Agy (`m4b_design_r1_{codex,claude,agy}.md`, `m4b_design_r2_{codex,claude,agy}.md`).

---

## 1. Plain-Language Overview: All Three Walls Solved Together

All three models reached strong **3–0 convergence** on a minimal, unified Core `V 5` extension that keeps every existing `V 3`/`V 4` program running bit-for-bit identically while adding three orthogonal, integer-only primitives:

### 1.1 Moving Containers / Ride-Along Holds (`W1`)
- **Core idea:** A container (tray, box, jar) is simply an existing tracked item (`VesselParcel`), and a cell can be **mounted as a hold** on that carrier (`C <cap> <init> ^<carrierId>`).
- **Zero-copy ride-along:** Moving the carrier parcel across any normal pipe moves the carrier once (1 unit transfer, 0 descendant crossings). Everything inside its mounted holds — including arbitrary nesting like *cup on tray inside box* — automatically moves with it because location is derived cleanly from the carrier's live containment chain.
- **Safety & cycle-freedom ("hold-at-rest" rule):**
  - Before transfers commit, collect the set of all carrier IDs being offered to move this tick.
  - Any carrier trying to enter a hold whose ancestor chain includes a moving carrier waits one tick (preventing both self-containment and simultaneous two-box swaps like *box A into box B while box B moves into box A*, in any order, with zero search).
  - Enforces bounded nesting depth (accounting for the moving carrier's full subtree height) and blocks any mounted carrier from entering an identity-erasing destination (unsorted bin / exterior trash chute / coarsened seam).
- **Location check:** A simple, relabel-invariant membership landmark (`L in <cell> <regionCell>`) reports whether a cell is currently inside a region at any nesting depth — works on arbitrary two-way corridors and room loops (where directional path order would break).

### 1.2 Per-Observer View Gates / Selective Occlusion (`W2`)
- **Core idea:** An observer's signal socket (`K <peer>.<lane> [?gate]...`) can carry ordinary world-driven gates (checked against the observer's own gauges, goals, or previous-tick sockets — e.g., a passive read of a shared screen cell).
- **Honest "unseen ≠ zero":**
  - When a view gate fails — or when the screen's own state is unreadable — that single observer receives **unobserved** (`AllMask`) plus an explicit **Occluded** state bit and structured telemetry witness.
  - The producer and every other observer watching the same port are completely untouched.
  - Readings distinguish **Occluded** ("the curtain hid it") from **Unobserved** ("nobody knew / past horizon") and **OpenSlot** ("wire unplugged").
- **Sally–Anne false belief works structurally without a magic stale channel:** Because Alice's socket goes blank when occluded, if Alice has her own memory cell whose update pipes are gated on her socket, her memory cell naturally freezes on what she last saw while the curtain is up, and her own actions act on that stale belief!
- **Planner honesty:** Direct view-gate edits are setup/rewiring only, never free `Live` actions — a planner must physically raise or lower the screen.

### 1.3 Atomic Local Recipes (`W3`)
- **Core idea:** An owned-cell local transformation rule (`R <inputs> -> <outputs> [width] [?gates]...`, plus recruitable spare `R~`) executes **all-or-nothing** in a single tick with exact integer stoichiometry:
  - *Dough:* `1 flour + 1 water -> 1 dough` (never makes dough out of flour alone if water is missing or a rival steals the flour).
  - *Freezing water expands:* `1 water -> 2 ice` in the same sealed jar (needs only `+1` net room because 1 water is replaced by 2 ice; if the jar is already full, emits a clean room-blocked expansion witness with zero water lost!).
  - *Bulk fracture / conversion:* `1 whole -> 2 pieces` locally without any fake exterior source or sink.
- **Deterministic phase-start budget:** Recipes run in a new phase right after transfers settle (`Pipes -> Recipes`), using a per-machine fair rotor and drawing from phase-start stock and net room (`max(0, out - in)`). One recipe's output cannot feed another recipe or free shared room for another recipe in the same tick (matching Core's no-same-tick-forwarding law).
- **Structure reacts to blocked expansion:** Two read atoms — `x<r>` (firings this tick) and `z<r>` (payable firings held **specifically by room**) — allow downstream rules to react to physical expansion pressure (*"the jar cracks because freezing was blocked by room"*, without a dry jar falsely cracking).
- **Exact conservation accounting:** Every firing is logged with consumed/produced deltas and checked per-kind every tick alongside pipe transfers.

---

## 2. Joint Tick Order & Shared Core Cleanups

```text
Record loop:  Apply(t) timed edits  ->  Sparse PreTick snapshot (only on ticks where edits ran)
world.Tick(): 1. Recruit spares (P~, R~) on tick-start words
              2. Open pipes & recipes on tick-start words
              3. Pipe Offer -> Carrier guards (Hold-at-rest, depth, erasure) -> Accept -> Move
              4. Atomic Local Recipes on post-pipe stock (phase-start budget, per-machine rotor)
              5. Conservation, Bridge invariants & containment acyclicity checks
              6. Judge (marks including `L in`, `x<r>`, `z<r>`, goals)
              7. Gather (per-observer view gates -> AllMask + Occluded bitset + ViewDetail)
```

Two small Core hygiene hooks (unanimously endorsed 3–0) land cleanly at the same time:
1. **Sparse `PreTick` snapshot:** Recorded only on ticks `t >= 1` where timed edits ran, permanently fixing M4A's timed-edit stock reconstruction at the source with zero overhead on normal runs.
2. **Structural `VesselEditEffect` flags on `VesselEdits`:** Computed directly from the parsed edit plan (with a stateless classifier for `VesselCertify.IsFiatAction`), permanently eliminating verb-string parsing.

And above Core in `Readings/` + `Plan/`:
- New readings for carrier containment/region quantification (`VesselInRegion`, `VesselRegionAllOf`), occlusion (`VesselUnknownCause.Occluded`, `VesselViewOccluded`), and recipe firing/pressure (`VesselRecipeFired`, `VesselRecipeBlocked`).
- `VesselSkeletonSignature` gains 3 static flags (`RideAlongCarrier`, `ViewGate`, `LocalRecipe`) and 3 event kinds (`Carried`, `Occluded`, `Transformed` → 11 total, fitting cleanly in native integer `UInt128` motif bitset).

---

## 3. New Experiments & Start-to-End Event-Path Generation

Milestone 4B keeps existing `W1`–`W3` untouched as Core `V 4` regressions and adds:
1. **`W1n`, `W2n`, `W3n` Native Pass Suites** proving all three walls are now natively solved.
2. **Cross-Primitive Scenarios:**
   - *Nested Moving House + Simultaneous Two-Box Swap Guard* (`W1`),
   - *Sally–Anne Occlusion with Explicit Memory Cell* (`W1 + W2`),
   - *Carried Jar Enters Freezer, Expands Against Lid, and Cracks Under a Screen* (`W1 + W2 + W3`),
   - *Competing Dough Mixers & Rival Bird Race* (`W3`).
3. **Start-to-End Two-State Event-Path Generation Slice (Above Core in `Plan/` + `Readings/`):**
   - Uses existing `VesselPlanner.Plan` + `VesselCertify.Path` (zero new Core search!) plus three thin hooks:
     - `VesselReadingClause` (any M4A/M4B reading can serve as the target end condition, certified on the same single replay),
     - V5 pressure anchors in the binder (`CarrierNotInRegion`, `ViewOccluded`, `RecipeInputShort` / `RecipeRoomShort`),
     - `VesselEventPath.FromCertificate` (projects the certified trace into a chronological sequence of edits + physical events).
   - **3 End-to-End Start → End Proofs** (from authored roots):
     1. *Carry-to-freezer* (find the route that moves a water jar into the freezer so ice forms),
     2. *Lower-the-screen* (move the physical curtain so Alice sees the outcome),
     3. *Drain-before-freezing* (automatically reject the cheaper direct carry that stalls on expansion pressure, and synthesize `drain → carry → freeze`).

---

## 4. Open Design Forks for User Approval (Only 3 Small Choices)

All core architecture is converged 3–0. Only three scope choices need your OK before we build:

1. **Recipes on Bulk Stock Only vs. Tracked Objects Too?**
   - *Example:* Bulk dough (`flour + water -> dough`), freezing water (`1 water -> 2 ice`), and bulk fracture (`1 whole -> 2 pieces`) vs. baking tracked cup `#5` or smashing tracked plate `#5` into shards.
   - **Recommendation (Codex + Claude):** **Bulk (Bag) cells only in Core `V 5`** — cleanest kernel with zero carrier-consumption or shard-ID ambiguity; tracked-object transformation gets its own clean identity law later if needed. *(Alternative: also allow recipes on ordered cells with anonymous products + consumed-ID lineage, as Claude/Agy sketched in R1.)*

2. **Putting Something Into a Container While That Container Is Moving in the Same Tick?**
   - *Example:* Tossing a cup onto a tray during the exact same tick the tray is being carried into the kitchen.
   - **Recommendation (3–0 unanimous):** **Wait one tick** ("hold-at-rest" rule). That single rule guarantees, cheaply and regardless of order, that no box can ever end up inside itself (even in a simultaneous two-box swap).

3. **View Gates on Published Signals Only vs. Also Directly Hiding Raw Cell Counts?**
   - *Example:* Alice behind a curtain cannot see the "bucket full" or "tray in kitchen" signal light. Should she also be blocked from directly peering at raw cell counts without a published signal?
   - **Recommendation (3–0 unanimous):** **Published signals (sockets) only in Core `V 5`** — matches Gojo's port boundary cleanly and keeps Core minimal.

*(Note: All three models also converged on **blank-only** occlusion with explicit memory cells for Sally–Anne false belief, **blocking** occupied containers from entering identity-erasing bins/trash chutes, and **Pipes → Recipes** ordering in a tick.)*
