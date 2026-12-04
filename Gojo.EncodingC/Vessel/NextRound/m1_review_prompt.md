# Phase 2: Cross-Review & Voting Round on Milestone 1 Proposals

All three independent Milestone 1 proposals are now in `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/`:
- **Codex's plan:** `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m1_plan_codex.md`
- **Claude's plan:** `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m1_plan_claude.md`
- **Antigravity's plan:** `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m1_plan_agy.md`

Please read **all three plans** carefully (including re-inspecting your own critically against your peers!) and write a concise, decisive, candid cross-review & vote to **`__OUTFILE__`**. Do **NOT** edit any existing repository source files, do **NOT** run `git commit`, and do **NOT** run `dotnet build`/`dotnet test`.

---

## Required Sections in Your Cross-Review & Vote

### 1. Plan-by-Plan Critique (Strengths, Weaknesses, & Blind Spots)
- **Codex's plan** — sharpest strengths, concrete risks/over-engineering or gaps, what to adopt vs. leave.
- **Claude's plan** — sharpest strengths, concrete risks/over-engineering or gaps, what to adopt vs. leave.
- **Antigravity's plan** — sharpest strengths, concrete risks/over-engineering or gaps, what to adopt vs. leave.
*(Be brutally honest about your own plan too — if a peer caught a real codebase detail, edge case, or cleaner abstraction that beats yours, say so explicitly!)*

### 2. Resolving the Six Concrete Milestone 1 Forks (Firm Recommendation on Each)
Give a clear, decisive vote + 2–3 line rationale on each of the six key disagreements across the three plans:
1. **Core vs. `EncodingC` Placement & Existing-File Touch Policy:**
   - What goes into `Gojo.Encoding/Core/Vessel/` vs. `Gojo.EncodingC/Vessel/Plan[ning]/`?
   - Should Core contain `VesselGoal` + `VesselCertify` (Claude/Agy) or only `VesselDiff` + `VesselPressure`/`FailureEvidence` (Codex)?
   - Should we keep all 16 existing Core files strictly untouched (Claude), add a tiny `internal` step callback in `VesselProject.Record` (Agy), or add mid-run live continuation hooks (Codex)?
2. **Mid-Run Live Fork Continuation (`VesselFork` with Rotors) vs. Fresh-Replay Timed Edits (`@0`/`@t`):**
   - Do we need Codex's exact mid-run `VesselFork` (cloning live state + rotors without calling `Init`) in M1, OR is fresh-clone replay via `VesselProject.Record` + `VesselTimedEdit` (`@0`/`@t`) sufficient and cleaner for M1 (with live continuation deferred until needed)?
3. **Goal Representation (Passive Instrument Landmarks + `VesselFlowTerm` + `InertMachines` vs. Typed Integer Clauses):**
   - Compare Claude's passive `VesselInstrument` (`L n<c> <k>`) + `VesselFlowTerm` + `InertMachines` + existing `VesselExpectationContract`/`VesselPhaseContract` vs. Antigravity's explicit typed clause records (`VesselCellTargetClause`, `VesselCellRoomClause`, `VesselStructuralGoalClause`) vs. Codex's `PhysicalGoal` (`CountIn`, `WordIn`, `Transfer`). Which representation is cleanest, most faithful to `VESSEL-3`, and best avoids cheat repairs (like buyer-pays-self in `C03` or pull-vs-push in `B07`)?
4. **Honest `Unobserved` / `NotSelected` Representation & Four Unknowns:**
   - Compare Claude's 8-way `VesselDeltaStatus` + `Covers(lane) -> Selected | NotSelected` vs. Antigravity's explicit assembly-universe `Unobserved` list vs. Codex's `DiffDisposition { Changed, Unchanged, Unobserved }` + per-side `IReadOnlyList<GapEvidence>` with orientation basis. What exact minimal diff shape is most honest and cleanest for M4?
5. **Skeleton Granularity, Regimes (`Live` vs. `Repair`), Seam-Rewiring (`B07`), and Minimal-Class Reporting:**
   - Explicit `Live` vs. `Repair` regimes + `Fiat` prohibition (Claude)?
   - Small grammar-forced skeletons with `Missing` preconditions (Claude) vs. 3 composite cross-machine macros `M1–M3` (Agy) vs. uniform-cost per-edit bundles (Codex)?
   - Strict `TryEdit`-safe additive lowering for `B07` (Claude/Codex) vs. optional `LeafRewire` mode (Agy)?
   - Full minimal-class collection (Claude/Codex) vs. single best-scored winner (Agy)?
   - Separating `BlockedByRoom` (`Room == 0`) from `RoomContested` (`Room > 0`) (Codex & Claude)?
6. **Sealed 36-Item Blind-Bench Fixtures (Data Boundary):**
   - Both Codex and Claude flagged that the verbatim sealed blind-bench corpus (`B06/B07`, `C03`, `C06/C07`, `C08/C09`) is not checked into the worktree. How should `M1.0` handle fixture provenance (verbatim vs. labeled reconstructions + `VerifyMarkdown(check: true)` + blind check)?

### 3. Your Official Vote for the Unified Milestone 1 Blueprint
- **Vote — Recommended Base Plan (Pick ONE):** `Codex` | `Claude` | `Antigravity` (you may vote for a peer or yourself; justify cleanly).
- **Exact Cherry-Picks to Fold In (Numbered List, Max 6):** Specific concrete mechanisms, types, or test gates from the other two plans to fold into the base plan.
- **Exact Things to Cut or Defer (Numbered List, Max 5):** Specific over-engineering, duplication, or scope creep to cut so Milestone 1 stays lean, verifiable, and buildable right now.

### 4. Proposed Final Stage-by-Stage Execution Order (`M1.0` – `M1.3`)
Give a crisp 4-stage execution order (`M1.0`, `M1.1`, `M1.2`, `M1.3`) with exact files and falsifiable pass/fail gates we can hand straight to the user to approve and build.

---

When `__OUTFILE__` is written, reply with a 1-line confirmation including the exact path written and your base-plan vote.
