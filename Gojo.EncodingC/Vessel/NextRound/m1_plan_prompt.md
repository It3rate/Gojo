# Milestone 1 Planning Brief: Physical-Only Directed Diff & State-to-Goal Path Calculation

This is **Phase 1 of a 2-phase arena synthesis** across **Codex**, **Claude**, and **Antigravity**. Take your time and be thorough, concrete, and grounded in the actual C# codebase—this proposal will go into peer inspection and a voting round to produce our implementation blueprint for **Milestone 1**.

---

## Required Reading (In Your Current Worktree)

Please read these files in your worktree before writing your proposal:
1. `Gojo.EncodingC/Vessel/NextRound/roadmap_post_bench.md` — Post-benchmark roadmap, Milestone 1 scope, guardrails, and non-negotiables.
2. `Gojo.EncodingC/Vessel/NextRound/future_horizon_notes.md` — Especially §1.1 (Episode vs. Skeleton vs. Narrower Concept), §1.4 (Directed State Diffs), and §1.5 (Boundary-Governed Propagation).
3. `Gojo.Encoding/Core/Vessel/README.md` — Current promoted Layer-1 + Layer-2 Stages 0–2 API and invariants.
4. `Gojo.EncodingC/Vessel/NextRound/blind_bench_results.md` — Specifically the `T3` sibling pairs (`B06/B07`, `C06/C07`, `C08/C09`) and **Catalogue 3 (`A-under`: `B07`, `C03`, `C08`)**.
5. Actual C# source in `Gojo.Encoding/Core/Vessel/` (especially `VesselModel.cs`, `VesselRuntime.cs`, `VesselEdits.cs`, `VesselCompare.cs`, `VesselProjection.cs`, `VesselOperators.cs`, `VesselPhase.cs`, `VesselExpectation.cs`, `VesselCandidates.cs`, `VesselRefine.cs`, `VesselPartialIndex.cs`), plus skim `Gojo.EncodingC/Vessel/VesselProbeGen.cs` and `VesselSegment.cs` to know what experimental Stage-3 code already exists.

---

## Non-Negotiable Guardrails

- **Single runtime:** `Gojo.Encoding/Core/Vessel/` remains the single hardened `VESSEL-3` + Layer-2 Core runtime. Zero Layer-1 grammar changes for Milestone 1.
- **Axiom 1 (Proposer outside, runtime certifies):** Search, candidate generation, heuristic ranking, and subgoal planning MUST stay outside the execution kernel. `Gojo.Encoding.Core.Vessel` executes forks and issues scoped verdicts; it never embeds search or domain ontologies.
- **Hard runtime invariants:** Pure discrete integers, 4-state ODV word supports (`-`, `-0`, `+0`, `+`), zero floating-point math, zero `System.Math`, zero runtime reliance on English strings (name-stripping & renumbering invariance).
- **Honest unknowns:** Preserve distinct `AbsentRole`, `OpenSlot`, `Refusal` / `EditRefused` / `StitchRefused` / `RanWithWorldRefusal`, and `Unknown` (`Unobserved`). **`Unobserved` must NEVER collapse into `Unchanged`.**
- **No English-hit chasing & no hardcoded benchmark cheats:** Never hardcode `B07`, `C03`, `C08`, or domain labels into the solver/diff engine.
- **Zero regressions:** Must preserve all `834 / 834` existing tests (`358` Core + `476` EncodingC) and the `36 / 36` blind corpus gate. (Note: no Python unless asked; C# / `.NET 10` only.)

---

## Required Sections in Your Proposal

Write your full proposal to **`__OUTFILE__`**. Do **NOT** edit any existing repository source files, do **NOT** run `git commit`, and do **NOT** run `dotnet build`/`dotnet test` yet—this phase is pure architecture & implementation design.

### 1. Codebase Audit: What Core Already Gives Us vs. Genuine Gaps for M1
- Grounded in real symbol names and file paths in `Gojo.Encoding/Core/Vessel/` and `Gojo.EncodingC/Vessel/`, list:
  - Which existing types/methods M1 should **directly reuse** (e.g., `VesselWatch`, `VesselProject`, `WorldRevision`, `VesselEdits.TryApply`, `VesselOperators.TryEdit` / `Drive` / `Observe`, `VesselOutcomeTable`, `VesselCandidates`, `VesselExpectation`, `VesselPhase`, `VesselRuntime` pressure/blockage/refusal trace fields).
  - What is **genuinely missing** today (e.g., honest 3-way `(Changed, Unchanged, Unobserved)` diff object, refusal/pressure witness extraction, action-skeleton / edit-template binding, subgoal spawning loop, and any minimal read-only Core accessor if truly needed).
  - Explicitly state whether `VesselProbeGen` / `VesselSegment` stay untouched in `Gojo.EncodingC/Vessel/` during M1 or if any specific small piece should be reused.

### 2. Core Architectural Design & Explicit Stands on the Key M1 Forks
Take a clear, falsifiable stand on **every one** of these architectural forks:
1. **Placement & Namespace Boundary (Axiom 1):** Where do the new M1 types live? (e.g., should pure certified diff + witness types live in `Gojo.Encoding/Core/Vessel/` while the proposer/planner/search loop lives in a separate project/namespace or in `Gojo.EncodingC/Vessel/` initially? Or split cleanly across two namespaces? Justify your boundary.)
2. **Unified vs. Two-Tier Diff (Live State vs. Structural/Program Goal):** Notice M1 has *both* live-state-to-goal execution paths (*clear blocked slot → deliver*) AND structural/behavioral repair/transformation goals (*Lending ↔ Giving* 1-pipe transformation; recovering `B07`, `C03`, `C08` repairs). Define the exact relationship between:
   - **State/Trace Diff** (comparing two aligned states or trace snapshots under a declared projection & `WorldRevision`), and
   - **Behavioral/Structural Goal Diff** (comparing what a candidate program/assembly achieves against an intended contract/goal).
   Show concrete C# record/struct sketches!
3. **Honest `(Changed, Unchanged, Unobserved)` & `WorldRevision`:** Show the exact C# representation of the diff record, how the compared projection/scope is recorded, how the four unknowns stay distinct, and why this exact shape prepares cleanly for **M4 epistemic/boundary scopes** without implementing M4 now.
4. **Goal Representation Without English Strings:** How is a goal specified structurally (e.g., partial cell/mark/word target, `VesselPhase` / `VesselExpectation` contract, `VesselWatch` predicate, structural role constraint)? Show exact C# types.
5. **Diff-as-Constraint, Action/Edit Skeleton Library, and Role Binding:** Show how a diff constrains role binding against a small, domain-independent library of legal `VesselEdit`s / `VESSEL-3` action skeletons / `VesselOperators` (rather than treating a diff as an action itself), how candidates are proposed *outside* the runtime, and how forks are executed & certified inside `Gojo.Encoding.Core.Vessel`.
6. **Refusal-Pressure Witness → Subgoal Spawning:** Show the exact data flow from a failed/blocked fork (e.g., full destination `b > 0`, unmet gate `?`, contested taker `StitchRefused`, `EditRefused`) to a structured `PressureWitness` / `FailureDiff` to a bounded, cycle-checked subgoal diff (preventing infinite loops or search explosion, with explicit budget/depth bounds).
7. **Forward Compatibility with M2 (Richer Nouns):** Show the clean seam where M2's affordance profile + replayable provenance will plug into M1's candidate retrieval later, without adding M2 bloat today.

### 3. Concrete Walkthrough of the 4 Milestone 1 Test Suites
Walk through the exact mechanics (inputs, diff output, candidate binding, refusal/subgoal trace if applicable, certified result) for all four concrete targets:
1. **Target A — `T3` Sibling Transformation (*Lending ↔ Giving*):** Computing the minimal legal transformation (e.g., 1-pipe/return-loop edit) between `Lending` and `Giving` (such as `C06 ↔ C07` or `B06 ↔ B07`).
2. **Target B — Recovering the 3 `A-under` Blind-Bench Repairs (`B07`, `C03`, `C08`):** Show concretely how the defective program + structural/behavioral goal (expressed *without* naming `B07`/`C03`/`C08` or smuggling the answer) yields a diff that constrains the proposer to discover and certify each legal `VESSEL-3` repair. Be brutally honest if any of the 3 is harder than the others or exposes a gap in your skeleton library!
3. **Target C — Blocked-Destination Multi-Step Subgoal (*Clear → Deliver*):** Show the step-by-step witness trace: initial delivery attempt hits full destination (`b > 0` pressure witness) → spawns subgoal to clear/drain destination → finds legal clearing action/edit → retries delivery → certifies combined path on a fork with zero caller mutation.
4. **Target D — Honesty & Negative Gates:**
   - Partial projection (`Unobserved` cell ≠ `Unchanged` cell);
   - Impossible / over-constrained goal or exhausted search budget returns honest `Unresolved` / `Refused` (never confabulates);
   - Renumbering / reorientation invariance of diff + path verification;
   - Zero caller mutation on original machines/assemblies.

### 4. Phased Implementation Plan & Falsifiable Acceptance Gates
Break Milestone 1 into **3–4 crisp, verifiable stages** (`M1.0` through `M1.3`), each specifying:
- Exact C# files to add/touch (and confirming zero Layer-1 grammar changes),
- Concrete falsifiable xUnit tests and acceptance criteria,
- Biggest technical risk in that stage and how to de-risk it early (especially in `M1.0`).

---

Take all the time you need to make this sharp, honest, and directly buildable. When `__OUTFILE__` is written, reply with a 1-line confirmation.
