# Milestone 3a Arena — Phase 2 Cross-Review & Voting Prompt

You are participating in **Phase 2 (Cross-Review & Voting)** of the Milestone 3a (`M3a-0` Dual Stitching + `W-typed` Shared-Capacity Kernel) design arena.

Read all three independent Phase 1 proposals in full:
1. `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3a_plan_codex.md`
2. `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3a_plan_claude.md`
3. `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3a_plan_agy.md`

(Also check `Gojo.Encoding/Core/Vessel/VesselRuntime.cs` and `VesselProjection.cs` as needed to verify any claims about public APIs, `Shadow` world / ghost cells, `Judge`, `Gather`, and `VesselGoalClause`.)

---

## Already Converged 3–0 (Confirm Briefly or Flag Any Hidden Bug)
1. **18 Core files SHA-256 locked throughout M3a**; incubate in `Gojo.EncodingC/Vessel/Typed/`.
2. **Fork 1 (Exterior `*` supply):** On `K >= 2`, a pipe drawing from exterior `*` MUST carry a single-kind mask (`popcount == 1`); unselective/multi-kind `*` supplies are refused as data (`Skip`/refusal). At `K = 1`, bare `P ext-dst` defaults to `#0`. Exterior `*` as a sink accepts any kind.
3. **Fork 2 (`_krot` timing):** Per-cell `_krot[g]` advances **per-offered-unit inside `Offer`** (not on acceptance, not per-destination), recording an ordered `offerSeq[pipe]` that `Accept` consumes head-first against a **single shared destination room budget** (`room = cap - Sum(n0[g])`) via Core's exact `_irot`.
4. **Bijection-only Union-Find:** Cycle consistency (`Find(m, k1) != Find(m, k2)`) runs **only** across bijective seams; many-to-one (`K > 1 -> K = 1`) slurry collapse is a directed boundary and is NEVER unioned.

---

## Vote & Critique on the 6 Concrete Divergences

For each item below, **cast a clear vote**, explain **why**, and call out **any hidden bug** in any proposal (including your own!).

### Vote 1 — Runtime Architecture & Typed Landmarks (`n<c>#<k>`)
- **Option A (Claude's Shadow `VesselWorld` + Ghost Cells):** Delegate `Judge`/`Gather`/`Word`/`Gated`/`Step`/`Ends` to a shadow Core `VesselWorld` over `Base` (total projection), and implement `n<c>#<k>` landmarks by appending hidden ghost cells to `Base`.
  - *Stress-test before voting:* Check `VesselRuntime.cs` carefully! What happens if a timed `cell` edit appends a new cell to a machine with appended ghost cells? What happens to `WorldRevisionOf`, `VesselProject`, `VesselMachine.Cap.Count`, and `m.Judge(nst, prev)`? Can `Shadow` + ghost cells actually pass `K = 1` parity + timed `cell` edits cleanly, or does it break?
- **Option B (Standalone Typed Settlement + Native `Judge`/`Gather` — Codex / Agy):** Re-implement `Resolve`/`Init`/`Tick`/`Judge`/`Gather` cleanly inside `Typed/` (sharing Core's public `VesselWords`, `VesselMachine.Ends`, etc.), with native `n<c>#<k>` evaluation and zero ghost cells.
- **Option C (Hybrid — Shadow `Base` without Ghost Cells):** Use a shadow Core `VesselWorld` ONLY for untyped `Base` / `Word` / `Gated` / `Step` / `Gather` on `Base` cells, while evaluating `n<c>#<k>` typed landmarks natively (zero ghost cells). *Check whether `m.Judge` would overwrite typed landmark words if mixed.*

### Vote 2 — Should Single-Kind Selective Pipes Touch `_krot`?
- **Option A (Claude):** Only multi-kind (`popcount(mask) >= 2`) pipes read & advance `_krot[g]`. Single-kind pipes (`#k`) neither read nor advance `_krot[g]`.
- **Option B (Codex / Agy):** Every finite-source offer (including single-kind pipes) scans from `_krot[g]` and sets `_krot[g] = (chosenKind + 1) % K`.
- *Stress-test:* Think about a cell with one selective `#0` pipe and one bulk `{#0,#1}` pipe leaving it, or kind-relabeling invariance. Which rule is cleaner and more predictable?

### Vote 3 — Seam Kind-Map Execution & `DoseDeclaration`
- **3a — Translation Mechanism:**
  - **Option A (Claude):** Keep every cell in owner-local kind space; precompile `O(K)` per-pipe `(SrcKinds, DstKindOf[])` tables at `Resolve`; use union-find strictly for cycle validation on bijective seams.
  - **Option B (Codex / Agy):** Normalize bijective equivalence classes into compact world kind IDs `0..W-1` at `Init()` + directed coarsening boundary for `K > 1 -> K = 1`.
- **3b — `DoseDeclaration` (`K = 1 -> K > 1` explicit witnessed assertion):**
  - **Option A (Claude):** Allow `DoseDeclaration = true` on `VesselTypedBinding` (a `K = 1` proxy feeding one declared kind `j` of a `K > 1` owner, tagging evidence `ConditionalOnDose`), while refusing unannotated one-to-many.
  - **Option B (Codex / Agy):** Refuse all `K = 1 -> K > 1` material seams in M3a (pure streams into a `K > 1` machine use either a `K > 1` source machine or a single-kind `*` supply).

### Vote 4 — Typed Superset Text Reader & `Cost > 1` on `K >= 2`
- **4a — Superset Text Reader (`VesselTypedText.cs`):**
  - **Option A (Claude):** Include a thin internal/incubated superset reader in `Typed/VesselTypedText.cs` (`M #2`, `C 6 3,3`, `P 0-1 1 #0`, `L n0#0 0`) delegating to Core's `TryParsePipe`/`TryParseLandmark`, so fixtures (A10, B05, coffee filter, gravy separator) and a blind sanity check are crisp and human-auditable.
  - **Option B (Codex):** C# API constructors only in M3a; zero new text syntax until Core promotion.
- **4b — `Cost > 1` when `K >= 2`:**
  - **Option A (Claude):** Allow `Cost > 1` on single-kind pipes (`popcount == 1`); refuse `Cost > 1` on multi-kind/unselective pipes when `K >= 2` (preserving Rule A exact slurry collapse).
  - **Option B (Codex):** Restrict all `K >= 2` pipes to `Cost == 1` in M3a (preserving `Cost > 1` at `K = 1` for parity).

### Vote 5 — `M3a-0` Dual Stitching (`WorldRevision` vs. `CanonicalRevision`)
- **Option A (Combine Codex + Claude):** Test **both** (1) same-root Buyer ↔ Seller query-focus swap over `VesselCertify.Path` asserting exact `WorldRevision` equality, AND (2) M2 `VesselHarness` body-at-0 role swap (`VesselDualCheck`) asserting `CanonicalRevision` equality + protected-vs-response clause duality + Farmer → Grocer → Customer chain + asymmetric controls + `Orient`-is-not-perspective-flip.
- **Option B (Codex only):** Same-root query-focus swap only.
- **Option C (Claude only):** M2 harness `VesselDualCheck` only.

### Vote 6 — M1/M2 Typed Clauses & Collateral Classification
- **Option A (Claude):** Subclass `VesselGoalClause` (`VesselKindCountClause`, `VesselKindFlowTerm`) inside `Typed/`, return standard `VesselPathCertificate`, and reuse M2's `VesselCollateralClassifier` unchanged (`Contamination` = `ProtectedDeviation` on a protected `VesselKindCountClause`).
  - *Check first:* Is `VesselGoalClause` in `Gojo.EncodingC/Vessel/Plan/` open (`abstract record`) for subclassing, and does `VesselCollateralClassifier` handle unknown/typed `VesselGoalClause` subclasses safely without crashing or misclassifying?
- **Option B (Codex / Agy):** Keep typed clauses/certificates in `Typed/` (`TypedCount`/`TypedFlow`) with an explicit typed collateral check (`Contamination` / `ProtectedDeviation`) so existing M1/M2 switch expressions over `VesselGoalClause` are never touched or tripped.

---

## Output Format
Be concise (~150–250 lines max), direct, and brutally honest about bugs or risks you spot in any of the three proposals. End with a **6-line summary ballot** (`Vote 1: ...` through `Vote 6: ...`) plus up to 3 "must-fix before coding" traps.
