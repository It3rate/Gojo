# Milestone 3a Phase 2 Cross-Review & Ballot (Agy)

Verified all three Phase 1 proposals (`m3a_plan_codex.md`, `m3a_plan_claude.md`, `m3a_plan_agy.md`) directly against `3448ac57` (`VesselRuntime.cs`, `VesselProjection.cs`, `VesselGoal.cs`, `VesselCollateralClassifier.cs`, `VesselFacetSlice.cs`, `VesselHarness.cs`).

## Confirmation on 3–0 Converged Items
All four converged items hold cleanly, with one implementation invariant to lock explicitly:
- **Core freeze (18 SHA-locked files)** and incubation under `Gojo.EncodingC/Vessel/Typed/`.
- **Fork 1 (`*` supply):** Single-kind mask (`popcount == 1`) required when `K >= 2`; unselective `*` supply refused as data; `K = 1` defaults to `#0`; `*` sinks accept any kind.
- **Fork 2 (`_krot` timing):** Per-cell `_krot[g]` advances per-offered-unit inside `Offer`, producing an ordered `offerSeq[pipe]` consumed head-first by `Accept` under one shared destination room budget (`cap - Sum(n0[g])`) and exact Core `_irot` (including unfiltered active non-skipped `inc[g]` per `VesselRuntime.cs:872-888`!).
- **Bijection-only Union-Find:** DSU cycle validation runs strictly across bijective seams; many-to-one (`K > 1 -> K = 1`) slurry collapse is a directed boundary and is never unioned.

---

## Critique & Votes on the 6 Divergences

### Vote 1 — Runtime Architecture & Typed Landmarks (`n<c>#<k>`)
- **Vote:** **Option B (Standalone Typed Settlement + Native `Judge`/`Gather` — Codex / Agy)**
- **Why Option A (Claude's Shadow `VesselWorld` + Ghost Cells) breaks:**
  1. **Timed `cell` edits corrupt cell indices:** `VesselEdits` appends new cells at `m.Cap.Count`. With ghost cells occupying `[realCount .. realCount + ghostCount - 1]` (`m3a_plan_claude.md:248`), any timed `cell` edit appends *after* the ghosts, colliding with or shifting past ghost indices.
  2. **`WorldRevisionOf` & `VesselText.Write` pollution (`VesselProjection.cs:282-295`):** `Base` contains synthetic ghost cells and rewritten `L n<ghost>` marks, so `WorldRevisionOf(Base)` diverges from the true machine unless ghosts are stripped on every hash/projection/key boundary.
  3. **Throwaway scaffolding:** Claude explicitly notes (`m3a_plan_claude.md:467`) that ghost cells must be deleted and replaced with real typed atoms at Core promotion anyway.
- **Why Option C (Shadow `Base` without ghosts) also breaks:** `VesselMachine.Judge` (`VesselRuntime.cs:450-465`) is monolithic: it evaluates all stratum-0/1 marks, runs `Narrow(st)` (joins), computes `Gap(j, st)` (goals), and evaluates stratum-2 marks in one pass. Putting typed marks as `Open` in `Base` breaks `Gap` (`Coarse(Open) == null`, `VesselRuntime.cs:374`) and runs `Narrow` before typed marks are evaluated.
- **Why Option B wins:** Re-implementing `Resolve`/`Init`/`Tick`/`Judge`/`Gather` cleanly inside `Typed/` (reusing Core's public `VesselWords`, `VesselMachine.Ends`, `VesselDiff.Lane`) avoids every ghost-cell hazard, makes promotion a clean move into Core, and is rigorously locked by `F1`+`F2` (bit-identical `K = 1` parity on all 36/36 blind corpus items + 500 random VESSEL-3 worlds).

### Vote 2 — Should Single-Kind Selective Pipes Touch `_krot`?
- **Vote:** **Option A (Claude — only multi-kind `popcount(SrcKinds) >= 2` pipes read & advance `_krot[g]`)**
- **Bug caught in Codex & Agy (Option B):** Suppose cell `c0` holds `(2, 2)` and feeds two pipes: `p0: P 0-1 1 #0` (selective `#0`) and `p1: P 0-2 1` (unselective `{#0, #1}`). Under Option B (`m3a_plan_agy.md:75`, `m3a_plan_codex.md:203`), `p0` fires `#0` first and sets `_krot[0] = 1` **every tick**, pinning `_krot` so `p1` draws `#1` every tick and **starves `#0` on `p1`**!
- **Why Option A wins:** Single-kind pipes have no kind choice to make; leaving `_krot[g]` untouched by single-kind pipes eliminates cross-pipe starvation while preserving exact `K = 1` parity and exact Rule A slurry collapse. (Keep Codex's caveat at `m3a_plan_codex.md:212`: transport `_krot`'s cyclic order under kind-relabeling invariance tests.)

### Vote 3 — Seam Kind-Map Execution & `DoseDeclaration`
- **3a Vote:** **Option A (Claude — owner-local cells + precompiled `O(K)` per-pipe `(SrcKinds, DstKindOf[])` tables at `Resolve`, union-find for bijection cycle validation only)**
  - **Why:** Strictly cleaner than world-kind normalization (Codex/Agy Option B). Cells stay natively in owner-local coordinates (zero `worldToLocal` reverse translation on reads, diffs, or pressure events), and bijective + many-to-one collapse seams execute through one uniform `O(K)` array lookup (`DstKindOf[k]`).
  - **Edge-case guard (from Codex `m3a_plan_codex.md:161-165`):** Validate *all* pipes (including cut/dormant and bidirectional `Use` pipes) touching a collapsed `K=1` proxy at `Stitch`/`Resolve` time so no pipe can later reverse from `K=1` into `K>1` (`OneToManyRefused`).
- **3b Vote:** **Option B (Codex / Agy — refuse all `K = 1 -> K > 1` material seams in M3a)**
  - **Hidden loophole caught in Claude's `DoseDeclaration` (`m3a_plan_claude.md:178-180`):** Chaining `CollapseToBulk` (`A(K=2) -> B(K=1)`) into `DoseDeclaration` (`B(K=1) -> C(K=2)`, `0 -> #0`) launders mixed slurry `(2, 2)` inside `B` into "pure `#0`" inside `C` — violating Rule B (*No Free Separation*)! Refusing all `K = 1 -> K > 1` material seams in M3a closes this loophole completely; pure supplies into `K >= 2` machines already work cleanly via single-kind `*` pipes (`P ext-0 1 #0`) or `K >= 2` source machines.

### Vote 4 — Typed Superset Text Reader & `Cost > 1` on `K >= 2`
- **4a Vote:** **Option A (Claude — thin incubated `Typed/VesselTypedText.cs` delegating to Core's `TryParsePipe`/`TryParseLandmark`)**
  - **Why:** M3a's exit gate explicitly requires a **fresh blind cross-model sanity check** on unseen `W-typed` concepts *before* Core promotion. A tiny incubated superset reader (`M #2`, `C 6 3,3`, `P 0-1 1 #0`, `L n0#0 0`) makes `A10`, `B05`, *coffee filter*, *gravy separator*, and blind packet replay clean and human-auditable without touching Core `VesselText.cs` or `VesselParser.cs`.
- **4b Vote:** **Option A (Claude — allow `Cost > 1` on single-kind pipes `popcount == 1`; refuse `Cost > 1` on multi-kind pipes when `K >= 2`)**
  - **Why:** Prohibiting `Cost > 1` on multi-kind pipes protects Rule A (avoiding `Sum >= Cost` vs. `no single kind >= Cost` mismatch), while single-kind `Cost > 1` is well-defined and costs one `PopCount > 1` guard.

### Vote 5 — `M3a-0` Dual Stitching (`WorldRevision` vs. `CanonicalRevision`)
- **Vote:** **Option A (Combine Codex + Claude)**
- **Bug caught in Agy (`m3a_plan_agy.md:115`):** Verified `VesselProjection.cs:282-295`: `WorldRevisionOf` hashes `VesselText.Write(machines, ticks)` in machine-index order, so swapping `Part 0 ↔ Part 1` cannot preserve raw `WorldRevision`! Combining Codex's same-root query-focus swap (exact raw `WorldRevision` equality) with Claude's M2 harness `VesselDualCheck` (protected-vs-response duality + Farmer → Grocer → Customer + asymmetric controls + `Orient` non-duality `E5`) covers both surfaces honestly.
- **Bug caught in Claude's `CanonicalRevision` (`m3a_plan_claude.md:111`):** Sorting raw machines by `VesselBodyKey.Structure` before calling `WorldRevisionOf` breaks numeric `Peer.Lane` references inside proxies/sockets (and has ties when Buyer/Seller share identical `Structure`!). **Fix:** Apply the swap permutation `π` to machine order, all `Proxy`/`Socket` `Peer` indices, and all `TimedEdit.MachineIndex` values, then take the canonical minimum `WorldRevisionOf` over the swapped views.

### Vote 6 — M1/M2 Typed Clauses & Collateral Classification
- **Vote:** **Option B (Codex / Agy — keep typed clauses/certificates/collateral cleanly in `Typed/`)**
- **Verified hazards in Option A (Claude's subclassing of `VesselGoalClause`):** Although `VesselGoalClause` (`VesselGoal.cs:16`) is `public abstract record`, passing `VesselKindCountClause` / `VesselKindFlowTerm` anywhere near M1/M2 breaks four existing switches silently:
  1. `VesselCollateralClassifier.cs:96` (`IsExcessFlowViolation`) only matches `VesselCountClause`/`VesselFlowTerm`, so a `VesselKindFlowTerm` contamination/excess violation drops `VesselResistCause.ExcessFlow` and degrades to `Other`.
  2. `VesselFacetSlice.cs:161-173, 202-215` (`ClauseReferencesDriverOnly`, `SerializeClause`) rejects unknown subclasses as `NoContract` and hashes them as `"X"`.
  3. `VesselHarness.cs:329-362` (`RebaseClause`, `ExtractClauseSite`) falls through `_ => cl` without rebasing machine indices!
  4. `VesselCertify.cs:598-602` returns `Refused`.
- Keeping typed clauses (`VesselTypedCountClause`, `VesselTypedFlowTerm`) and typed collateral (`Contamination` + `ProtectedDeviation` + `ExcessFlow`) inside `Typed/` reuses `IVesselReplayMeter`, `VesselPlanBudget`, and S/G induction without risking silent corruption in M1/M2.

---

## Summary Ballot

- **Vote 1:** `Option B` (Standalone typed settlement + native `Judge`/`Gather` in `Typed/`, zero ghost cells; locked by `F1`+`F2` parity)
- **Vote 2:** `Option A` (Only multi-kind `popcount >= 2` offers read & advance `_krot[g]`; single-kind pipes do not touch `_krot`)
- **Vote 3:** `3a: Option A` (Owner-local cells + precompiled `O(K)` per-pipe tables; union-find for bijection cycle validation only) · `3b: Option B` (Refuse all `K = 1 -> K > 1` material seams in M3a; no `DoseDeclaration`)
- **Vote 4:** `4a: Option A` (Incubated `Typed/VesselTypedText.cs` superset reader) · `4b: Option A` (Allow `Cost > 1` on single-kind pipes; refuse on multi-kind pipes when `K >= 2`)
- **Vote 5:** `Option A` (Combine Codex's same-root raw `WorldRevision` check + Claude's `VesselDualCheck` with `Peer`-remapped `CanonicalRevision`, 3-party chain, asymmetric controls, and `Orient` non-duality)
- **Vote 6:** `Option B` (Keep typed clauses, certifier, and collateral inside `Typed/`; do not subclass `VesselGoalClause` into M1/M2 switches)

## Top 3 Must-Fix-Before-Coding Traps
1. **Ghost-cell index corruption (`m3a_plan_claude.md:247-252`):** Appending ghost cells breaks timed `cell` edits and `WorldRevisionOf`; use native `n<c>#<k>` evaluation in `VesselTypedRuntime` instead (Vote 1B).
2. **`DoseDeclaration` slurry laundering (`m3a_plan_claude.md:178-180`):** `CollapseToBulk` → `DoseDeclaration` turns mixed slurry back into pure `#0`, breaking Rule B; refuse all `K = 1 -> K > 1` seams in M3a and validate all pipes (including reversible `Use` pipes) touching a collapsed proxy at stitch time (Vote 3bB).
3. **Single-kind `_krot` pinning + unremapped `CanonicalRevision` (`m3a_plan_agy.md:75,115`, `m3a_plan_codex.md:203`, `m3a_plan_claude.md:111`):** Never let single-kind pipes advance `_krot` (prevents sibling bulk-pipe starvation, Vote 2A), and remap `Peer` + `MachineIndex` when computing `CanonicalRevision` across role swaps (Vote 5A).
