# Milestone 4B (Core `VESSEL-5`) 3-Model Adversarial Cross-Check

All three arena peers (`codex`, `claude`, `agy`) built complete, green Core `VESSEL-5` + `Readings/` + `Plan/` + native wall passes + Start-to-End event-path proofs on commit `8e7fc892`:
- **Codex:** `386` Core + `663` EncodingC (`7,994` full solution, 0 Vessel warnings)
- **Claude:** `397` Core + `670` EncodingC (`8,012` full solution, 0 Vessel warnings)
- **Agy:** `380` Core + `665` EncodingC (`1,045` Core+EncodingC, 0 Vessel warnings)

Snapshots of all changed/added files (`Gojo.Encoding/Core/Vessel/`, `Gojo.EncodingC/Vessel/Readings/`, `Gojo.EncodingC/Vessel/Plan/`, `Gojo.EncodingC/Vessel/Nouns/`, `VesselV5CoreTests.cs`, `VesselM4b*.cs`, plus `m4b_report_*.md`) from all three models have been placed under `.m4b_crosscheck/{codex,claude,agy}/` inside your worktree.

## Your Task (Read-Only, Ruthless & Concrete)

Do **NOT** edit repository source files. Compare all three implementations head-to-head on **Core soundness, edge cases, backwards compatibility, hygiene, and synthesis cleanliness**, and write your cross-check report to `Gojo.EncodingC/Vessel/NextRound/m4b_crosscheck_<your_model>.md` (replace `<your_model>` with `codex`, `claude`, or `agy`).

Specifically audit EVERY implementation for real bugs or structural weaknesses across these 8 critical checks:
1. **W1 Ride-Along Holds & Cycle/Depth/Erasure Safety:**
   - Does Hold-at-rest freeze `Moving` globally before filtering? Does it prevent simultaneous 2-box swaps AND track full moving subtree height in the depth check?
   - Does `VesselStitch` / `StitchWithRebase`, `VesselBodyKey.RenumberCells`, `VesselCollapse`, `VesselText.Write` round-tripping, and `WorldRevision` hashing handle `Holds` cleanly?
   - Does `L in <cell> <region>` work across proxies, two-way corridors, nested carriers, and unbound formal proxies?
2. **W2 Per-Observer View Gates:**
   - Does an unread (`AllMask`) gate operand ALWAYS close the view regardless of `Certain`?
   - Is `KOccluded` cleanly preserved across `Init`, `SampleSocket`, and `Gather` — and does it handle `> 31` sockets cleanly (or silently wrap on `1 << j`)?
   - Does `gate K` / `ungate K` stay blocked from `Live` planners and never leak into `IsFiatAction` / `ClassifyVerb` loopholes?
   - Does `VesselReadingTruth` distinguish `Occluded` vs `Unobserved` vs `OpenSlot` cleanly?
3. **W3 Atomic Local Recipes:**
   - Does Phase 4 strictly enforce **phase-start budget** (`remStock` + `remRoom` charging `max(0, out - in)`) so one recipe's output NEVER feeds another recipe or frees room for another recipe in the same tick?
   - Does `Z[r]` count ONLY payable firings blocked **specifically by room** (never dry `InputShort`)?
   - Does `R!` / cut recipe round-trip cleanly through `VesselText.Write` + `VesselParser.Parse`?
   - Does per-kind conservation check cover `pipe + recipe` accurately, and are `RecipeOnOrdered` / `RecipeOnProxy` / `RecipeExteriorRefused` / `InvalidRecipe` all refused structurally?
4. **Shared Hygiene Hooks (`PreTickSnapshots` & `VesselEditEffect`):**
   - Is `PreTickSnapshots` truly sparse (zero allocation when no timed edits ran) and used cleanly in `VesselCaseObservation` (eliminating transfer-undo guessing)?
   - Does `VesselEditEffect` / `ClassifyEdit` have 100% parity with `V 4` `IsFiatAction` (including empty string, `cell *`, pre-filled `cell`, `hold`, `recipe`, `spare R`, `gate K`)?
   - Check whether the M1 6-file `Plan/` gate was preserved untouched or loosened!
5. **`Readings/`, `VesselSkeletonSignature`, and `Plan/` Start-to-End Event Paths:**
   - Are ALL M4A hygiene gates intact (zero letters in runtime string literals, **exactly 1** `VesselCertify.Path(` call in `Readings/`, `UInt128` motifs, zero floats)?
   - Does `VesselReadingClause` work cleanly on the single certified replay (including multi-intervention readings or honestly refusing/handling them)?
   - Are `P1` (carry-to-freezer), `P2` (lower-the-screen), and `P3` (drain-before-freezing) genuine planner discoveries (no hardcoded action hints or test-specific shortcuts)?

## Output Format

1. **Vote for Synthesis Base:** Pick **ONE** model (`codex`, `claude`, or `agy`) as the synthesis base, with concrete justification.
2. **Confirmed Bugs / Weaknesses by Model** (`codex`, `claude`, `agy`): file + line + exact trigger + severity.
3. **Must-Have Cherry-Picks for Synthesis:** Exact list of features/fixes from the other two models to merge into the winning base (e.g., `R!` cut-recipe serialization, unbounded `KOccluded`, `VesselCollapse` / `VesselBodyKey`, stronger tests, etc.).

Be ruthless on real bugs and concise on style.
