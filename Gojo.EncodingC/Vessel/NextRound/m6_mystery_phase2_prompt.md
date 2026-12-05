# Milestone 6 — True Blind Round-Robin Mystery Evaluation (Phase 2)

## Strict Blind Rules
- You have been given the **two public blind mystery packs** authored by your two peers (**10 unseen mysteries total**).
- Private ground-truth keys have been withheld. **Do NOT peek at other worktrees or main repo.**
- **Core `VESSEL-5` (`Gojo.Encoding/`) remains 100% FROZEN** (zero diff in `Gojo.Encoding/`).
- Evaluate every puzzle **live on Core `VESSEL-5`** using your Phase 1 mystery explorer, `VesselStateDiffExplorer`, `VesselPlanner.Plan`, bounded brute-force Live search, `VesselCertify.Path`, `VesselEventPath.FromCertificate`, and `VesselSkeleton.Extract`.
- **Be ruthlessly honest:** If your smart planner fails on an `M4` stress probe (or any puzzle), report the exact failure mode, compare against bounded brute-force, and diagnose the exact missing capability! On `M5` (no wiring shown), explicitly separate what the event path + signature *proves* from what is *plausible conjecture* and what is *fundamentally unknowable* without the wiring.

## Your Assigned Blind Packs
- **If you are `codex`:** solve `CLAUDE-M1`..`CLAUDE-M5` (`m6_mystery_blind_pack_claude.md`) and `AGY-M1`..`AGY-M5` (`m6_mystery_blind_pack_agy.md`).
- **If you are `claude`:** solve `CODEX-M1`..`CODEX-M5` (`m6_mystery_blind_pack_codex.md`) and `AGY-M1`..`AGY-M5` (`m6_mystery_blind_pack_agy.md`).
- **If you are `agy`:** solve `CODEX-M1`..`CODEX-M5` (`m6_mystery_blind_pack_codex.md`) and `CLAUDE-M1`..`CLAUDE-M5` (`m6_mystery_blind_pack_claude.md`).

## What to Report for Each Mystery (`10` total)
1. **`M1` (Many-Endings Deduction):** Number of distinct reachable endings, exact reconstructed minimal Live action(s) + chronological `VesselEventPath`, and deduced unobserved side-effects.
2. **`M2` (Ambiguous Mystery):** All distinct minimal stories + `VesselEventPath`s, comparison of their end states, and the **minimal discriminating observation** (specific cell/kind/socket or intermediate tick).
3. **`M3` (Hidden-Mechanism Bank Lookup):** Structural lookup scores/ranking across all 5 bank candidates (highlighting any high-ranking decoys!), followed by certified replay identifying the true machine(s) and reconstructed schedule/story.
4. **`M4` (Stress / Expected-Failure Probe):**
   - Smart planner (`VesselStateDiffExplorer` / `VesselPlanner`) verdict & failure/success details,
   - Bounded brute-force Live search verdict & certified path(s) (if any),
   - Exact root-cause diagnosis of why smart planning (or both!) failed or struggled.
5. **`M5` (Event-Path-Only Reconstruction — NO Wiring):**
   - Decoded step-by-step causal sequence from the event rows + signature + summary totals,
   - Concrete real-world physical/epistemic story hypothesis,
   - Explicit list of what is **fundamentally unknowable** without the wiring.

## Required Deliverables in Your Worktree
1. `Gojo.EncodingC/Vessel/NextRound/m6_mystery_blind_solve_<model>.md` — Complete blind evaluation report covering all 10 unseen peer mysteries, plus a concise **"What's Missing / Lookup & Solver Lessons Learned"** section at the end.
2. Live xUnit verification tests (e.g., `Gojo.EncodingC/Vessel/VesselM6BlindSolveTests.cs`) executing all solvable/replayable peer mysteries (`M1`..`M4` × 2 peers) live on Core `VESSEL-5` — all tests passing, zero warnings in `Vessel/`, and `git diff -- Gojo.Encoding` empty.

When finished, ensure all tests pass and leave a concise completion message in your pane.
