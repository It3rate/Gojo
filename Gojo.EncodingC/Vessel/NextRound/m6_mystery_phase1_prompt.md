# Milestone 6 — True Mystery, Multi-Ending Narrative & Structural Lookup Arena (Phase 1)

## Context & Frozen Baseline
You are working on top of commit `285d8f73` PLUS the 4 above-Core tightening upgrades already applied in your worktree:
1. **`VesselBinder.cs`:** `GaugeCells` & `ResolveRefToAnchors` now back-chain `x<r>`/`z<r>` recipe-counter landmarks, and Live gated pipes (`EmitCellInflow`, `EmitCellOutflow`, `EmitPipeEnable`) now actuate their gate cells.
2. **`VesselCertify.cs` (`VesselEventPath.FromCertificate`):** Now emits `Transferred` (non-parcel bulk transfers) and `ViewRestored` (occluded → unoccluded transitions).
3. **`VesselBinder.cs` (`AddReadingAnchors`):** `VesselSocketWordIn` now emits upstream producer anchors alongside `ViewOccluded` (solving dual-cause curtain-closed + lamp-off cases).
4. **`VesselSkeletonSignature.cs`:** Now includes coarse recipe-shape flags (`RecipeExpanding`, `RecipeContracting`, `RecipeNeutral`, `RecipeMultiInput`, `RecipeCrossCell`, `RecruitableRecipe`), recipe `CatalystGate`, and `RevealedMotifs` (with `HasRevealed`, `HasBeforeRevealed`, `HasAfterRevealed`).

**Hard Rules:**
- **Core `VESSEL-5` (`Gojo.Encoding/`) is 100% FROZEN.** Zero diff in `Gojo.Encoding/` (`git diff -- Gojo.Encoding` must be empty).
- **Information over victory:** We are NOT trying to make every test pass easily. We specifically want to discover **where our solver struggles or fails**, **what elements are missing**, and **what small or large lookup gains are real**.
- All code and experiments must run live on Core `VESSEL-5` via xUnit tests (zero fabricated traces, zero English heuristics in solver/lookup logic).

---

## Your Phase 1 Tasks (Independent — Do Not Peek at Other Worktrees)

### Part A — Multi-Ending Narrative Explorer & Smart-Planner vs. Brute-Force Audit
Build a clean, reusable experimental helper (e.g., `Gojo.EncodingC/Vessel/VesselM6MysteryExplorer.cs` + `Gojo.EncodingC/Vessel/VesselM6MysteryTests.cs`) that takes a Start world (with multiple reachable goal states) and a signified Goal / partial End clue set, and:
1. **Smart Path Generation:** Runs our anchor-guided `VesselStateDiffExplorer.Solve` / `VesselPlanner.Plan` in `VesselRegime.Live`.
2. **Bounded Brute-Force Path Explorer:** Enumerates legal non-fiat `Live` actuation sequences (`recruit`/`cut` on declared pipes/recipes, small bounded depth & tick grid) certified through `VesselCertify.Path` — to discover the **true reachable story set** even when anchor-guided search misses something!
3. **Narrative Structure Output:** For each certified path, produces a structured story object containing:
   - The action sequence,
   - The chronological `VesselEventPath` (including `Transferred` & `ViewRestored`),
   - **Forensic side-effects** (which unobserved cells, containers, recipes, or sockets changed differently across candidate stories),
   - **Ambiguity & Discriminating Clue Analysis:** When 2+ distinct stories satisfy the same observed clues, automatically identifies a **minimal discriminating observation** (a specific cell/kind, region, socket, or intermediate tick) that separates them — OR certifies that their end states at `t = T` are observationally identical (requiring an intermediate-tick witness).
4. **Deliberate Failure / Stress Probes (Required — at least 2!):**
   Include at least **2 tests designed to expose honest failures, blind spots, or missing capabilities**, and document *how* they fail:
   - E.g. a **planner blind spot** where bounded brute-force finds a certified Live story that `VesselPlanner` misses (such as a non-monotonic `recruit` then `cut`, a timing-wait gap, a multi-step coordination, or a multi-machine relay),
   - And/or an **expressive / epistemic failure** (e.g., genuine unresolvable ambiguity, missing structural element, or an impossible mystery).

### Part B — Structural Memory Bank & Lookup-Assisted Mystery Solving
Build a structural memory bank (at least **10–14 diverse runnable Core `V 5` machines**, strictly English-free lookup) indexed by the upgraded `VesselSkeletonSignature` (and optionally any small, pure, index-free structural feature you want to test!).
Run an experiment testing **lookup-assisted mystery solving**:
- Given a mystery query (e.g., an observed event-path motif / clue signature / Start→End transition without being told which machine in the bank produced it), use structural lookup to **filter/rank candidate machines** from the memory bank before replay, then verify which shortlisted machine(s) actually explain the mystery.
- Report concrete **before-vs-after / baseline-vs-lookup numbers** (candidate search reduction, top-1 / top-3 recall, precision, and **honest collisions or misses** where lookup ranked a decoy ahead of the true mechanism!).

### Part C — Author a 5-Puzzle Blind Mystery Pack for Your Two Peers
Create a **5-puzzle true blind mystery pack** covering **5 genuinely different challenge types** (NOT 5 copies of the same structure!):

- **`<MODEL>-M1` — Many-Endings World → Branch Deduction from End Clues:**
  A single Start world that supports **at least 4 distinct reachable endings** (via different lever choices or orders). Secretly run ONE branch, and give the solver ONLY the Start world + a **partial End state** (forensic clues). Solver must reconstruct the exact narrative path & hidden actions.
- **`<MODEL>-M2` — Ambiguous Mystery → Multi-Story Enumeration + Discriminating Clue:**
  A Start world + partial End clues where **at least 2 genuinely distinct stories** match the clues. Solver must find ALL consistent minimal stories and identify what single extra observation (or intermediate tick) distinguishes them.
- **`<MODEL>-M3` — Hidden-Mechanism Lookup Mystery:**
  Provide a miniature bank of **4–5 anonymized candidate machines** (`Bank-A`..`Bank-E`, zero English) + a **mystery observation** (e.g., an anonymized behavioral fingerprint / event-path snippet / Start→End delta produced by ONE secret machine in the bank under a secret Live schedule). Solver must use structural lookup + replay to identify which machine(s) in the bank explain it and reconstruct the story!
- **`<MODEL>-M4` — Stress / Expected-Failure Probe:**
  Deliberately designed to test a **hard edge or blind spot** (e.g., non-monotonic actuation, strict timing gap, multi-step coordination where anchor-guided planning fails and only brute-force succeeds, OR an honest physical/epistemic impossibility). Tell the blind solver that `M4` is a stress probe and ask them to report: does smart planning solve it, does brute-force solve it, and **how/why does it fail or succeed**?
- **`<MODEL>-M5` — Event-Path-Only Blind Story Reconstruction (NO Wiring Shown!):**
  Give the blind solver **ONLY** the anonymized chronological `VesselEventPath`, `VesselSkeletonSignature`, and minimal Start/End summary counts (NO Vessel program text / NO pipe or recipe wiring!). Ask: *"From this generated narrative structure alone, what kind of real-world story/mechanism happened, what causal sequence occurred, and what remains fundamentally unknowable without the wiring?"*

**Strict Blind-Pack Hygiene:**
- Put ZERO English domain names, comments, or hints in your public pack!
- Every puzzle (`M1`–`M5`) must be **machine-verified** by your xUnit tests in your worktree.
- Put all intended English stories, ground-truth actions, verified outputs, and `M5`'s hidden Vessel program in your **PRIVATE key file**.

---

## Required Deliverables (Exact Paths in Your Worktree)
Replace `<model>` with your lowercase name (`codex`, `claude`, or `agy`):
1. `Gojo.EncodingC/Vessel/NextRound/m6_mystery_p1_<model>.md` — Your Phase 1 report:
   - Summary of your Narrative Explorer (smart planner vs. brute-force comparison table),
   - Detailed analysis of your **expected failures / planner blind spots / missing elements**,
   - Concrete **structural lookup benchmark & lookup-assisted mystery gains** (including misses/collisions),
   - Test pass summary (`dotnet test` counts + `git diff -- Gojo.Encoding` empty).
2. `Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_pack_<model>.md` — **PUBLIC** 5-puzzle blind mystery pack (`<MODEL>-M1`..`M5`, zero answers/hints).
3. `Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_key_<model>.md` — **PRIVATE** ground-truth key (intended stories, verified paths, discriminating clues, `M4` expected failure analysis, and `M5`'s hidden Vessel program).
4. Executable xUnit tests in `Gojo.EncodingC/Vessel/` passing 100% alongside the existing 1,106 tests (zero warnings in `Vessel/`, zero diff in `Gojo.Encoding/`).

When finished, ensure all tests pass and leave a concise completion message in your pane.
