# Phase 2 Cross-Review & Vote: Milestone 1 Proposals

**Reviewer:** Antigravity  
**Reviewed:** `m1_plan_codex.md` (Codex), `m1_plan_claude.md` (Claude), `m1_plan_agy.md` (Antigravity)  
**Scope:** Architecture synthesis, fork resolution, base-plan vote, and final `M1.0`–`M1.3` execution blueprint.

---

## 1. Plan-by-Plan Critique (Strengths, Weaknesses, & Blind Spots)

### Codex (`m1_plan_codex.md`)
- **Sharpest strengths:**
  - **Runtime mechanics precision:** Correctly caught that `VesselMachine.Clone()` does *not* carry `VesselWorld` rotors (`_orot`/`_irot`), that `VesselProject.Record` always calls `Init()`, that `VesselWorld.Tick()` evaluates gates *before* end-of-tick `Gather()`, and that `B[k] > 0` with `StartRoom > 0` is **allocation contention** (`RoomContested`), not a full destination (`BlockedByRoom`).
  - **Honest `WorldRevisionOf` critique:** Correctly noted that FNV-1a over written text is neither a live-state digest nor collision-proof nor relabel-invariant, so Core must verify against actual replayed/captured runs and visited-state deduplication must not rely blindly on hash equality alone.
  - **Audit discipline & data boundary:** Caught the `VesselOperators.TryEdit` vs. `VesselAssemble.TryEdit` naming slip in the brief, flagged the missing verbatim 36-item sealed corpus in the worktree, and required hand-bound legal oracles in `M1.0` before writing search.
  - **Budget rigor:** Added a total tick-work cap alongside fork/node caps, and required counting diagnostic/failed/duplicate forks against the budget.
- **Concrete weaknesses / risks / over-engineering:**
  - **Mid-run live `VesselFork` + touching 4 existing Core files is premature for M1:** Modifying `VesselRuntime.cs`, `VesselProjection.cs`, and potentially `VesselAssembly.cs`/`VesselStitch.cs` adds regression risk to the hardened 16-file kernel when **all four M1 targets (A, B, C, D)** start from a clean root program and certify cleanly via fresh-clone timed edits (`@0` / `@t`).
  - **Heavyweight diff wrapper stack:** `VesselReadPoint` + `VesselReadSide` + `AlignedSite(Role, Before, After, BeforeBasis, AfterBasis)` + `SideRead(Sample, IReadOnlyList<GapEvidence>)` adds indirection beyond what M1 or M4 needs.
  - **Goals kept outside Core:** Putting `PhysicalGoal` and `VesselGoalDiff` in `EncodingC` prevents Core from exposing a single self-contained `VesselCertify.Path` contract, and leaves Target B (`C03` buyer-pays-self, `B07` agency, `C08` counterfactuals) less concrete than Claude's executable walkthroughs.
- **Adopt vs. leave:** **Adopt** pre-tick room & pre-gather gate capture, `BlockedByRoom` vs. `RoomContested`, total tick-work budget cap, edit-count + step-count reporting, `M1.0` fixture provenance manifest + hand-bound oracle gate, and non-hash-only deduplication. **Leave** mid-run rotor-preserving `VesselFork`, edits to existing Core files, and the deep `AlignedSite`/`SideRead` wrapper hierarchy.

### Claude (`m1_plan_claude.md`)
- **Sharpest strengths:**
  - **Zero edits to all 16 existing Core files:** Proved that 4 purely additive Core files (`VesselDiff.cs`, `VesselGoal.cs`, `VesselPressure.cs`, `VesselCertify.cs`) get `internal` access to `VesselWorld.Skip`, `Gid`, and `Cells` while leaving every Layer-1 and Stage 0–2 file byte-identical (verified by hash check!).
  - **Deepest faithfulness to `VESSEL-3` & Canonical Prompt:**
    - Lowers numeric thresholds into passive `VesselInstrument` landmarks (`L n<c> <k>`) with **certified** passivity, so gap direction lives in native ODV word semantics (`Bit(After)` / `Bit(Before)`) rather than host integer `if`s (Canonical Prompt §5.4).
    - **`VesselFlowTerm(Machine, Cell, Direction, CounterpartOwners, PipeOwners, ReachBy)`** + **`InertMachines`** is the cleanest, most domain-independent way to defeat *both* the `C03` buyer-pays-self cheat *and* the `B07` passive-pull indistinguishability—and proves both formulations of `B07` agree!
  - **Structural regime & anti-cheat discipline:** Explicit 4-class edit partition (`Actuate`, `Rewire`, `Instrument`, and **`Fiat` strictly forbidden as an action**), 11 tiny grammar-forced skeletons (`S1–S11`) with explicit `Missing` preconditions, **full minimal-class collection** (guaranteeing relabel/binding-order invariance and surfacing `SYN` classes & under-specified goals via rules `R1–R4`), and an adversarial read-only `VesselProbeGen` audit on Target A.
  - **Pressure parity gate:** Enforcing `Sum(BlockedByRoom + RoomContested) == Sum(State.B)`, `Sum(ShortAtSource) == Sum(State.D)`, and `Skipped* == World.Refused.Count` across `stage0`, `stage1`, and `m1_fixtures.md` mathematically locks down any risk of drift between `VesselPressureRead` and `VesselRuntime`.
- **Concrete weaknesses / real blind spots caught on inspection:**
  - **Index-collision bug between `VesselInstrument` and `S11 ExportPassageWord`:** Both `VesselInstrument` and `S11` append landmarks to `m.Marks`! If `VesselGoal.Projection` hardcodes the instrument's landmark index (e.g., `L3`) on the base machine, and a `@0` repair path runs `S11` (`landmark t<k> 0`), `S11` will claim `L3` if instruments are attached after `@0` edits (breaking `Goal.Projection`), or `S11`'s `watch ... L<new>` will collide if attached before! **Fix:** reference instruments symbolically via a dedicated `VesselInstrumentRef` resolved *after* `@0` edits (or mount instruments on an appended passive observer machine) so body `Marks` indices can never collide.
  - **`VesselDeltaStatus.Unobserved` conflates overlapping non-nested supports with unread `?`:** Rule 10 maps overlapping non-nested word supports (e.g. `{-,-0}` vs `{-0,+0}`) into `Unobserved`, blurring partial-but-incompatible observation with genuinely unread `?` / `AllMask`. Separating `Overlapping` (or `Incomparable`) is cleaner.
  - **No explicit universe-enumeration helper for `NotSelected`:** `Covers(lane)` is great for avoiding bloated `Lanes` lists, but adding a pure derived `VesselDiff.UnselectedSites(machines, projection)` helper makes Target D and M4 auditing much stronger.
  - **No total tick-work cap:** `MaxForks = 256` on a 3-case, 24-tick goal could execute up to `18,432` ticks without a secondary tick cap.
- **Adopt vs. leave:** **Adopt** as the **base plan**, fixing the instrument-index collision bug and folding in Codex's and Antigravity's targeted improvements.

### Antigravity (`m1_plan_agy.md`) — Brutally Honest Self-Critique
- **Sharpest strengths:**
  - Caught the exact `VesselAssemble.TryEdit` seam-immutability behavior (`VesselAssembly.cs:252–273`) and the `Giving → Lending` ungated-return oscillation trap.
  - Explicitly enumerated out-of-projection `UnobservedSites` over the assembly universe (useful as a derived helper for M4/Target D) and sketched the clean single-machine `ToDerivation` provenance bridge to M2 (`VesselExpectation.Provenance`).
- **Real weaknesses exposed by Codex & Claude:**
  - **Over-coarse macros (`M1–M3`) risked looking benchmark-shaped:** Bundling `CrossMachineRouteMacro`, `CrossMachineGateOnPeerWordMacro`, and `InsertActiveHandoffMacro` as 3-step macros was far less general than Claude's 11 small grammar-forced skeletons (`S1–S11`) driven by `Missing` preconditions.
  - **Missed the `C03` *buyer-pays-self* cheat:** Specifying `M0.c2 >= 1` without a `VesselFlowTerm` (`CounterpartOwners = [M1]`) allows a planner to route `M0`'s own payment cell into `M0.c2`!
  - **Collapsed `BlockedByRoom` and `RoomContested` into one `DestinationFull` enum value** and omitted an explicit `Live`/`Repair`/`Fiat` edit-class guard.
  - **Stopped at a single best-scored winner instead of collecting the full minimal class:** Breaks tie/relabel invariance and hides `SYN` equivalence classes.
  - **Unnecessary `LeafRewire` bypass for `B07`:** Both Claude and Codex showed `B07` repairs cleanly within strict `TryEdit` via additive export + new proxy + `retarget` (`S5 + S9 + S6`).
  - **Host-side integer goal clauses** (`VesselCellTargetClause`, `VesselCellRoomClause`, `VesselStructuralGoalClause`) drifted away from `VESSEL-3`'s native ODV structure compared to Claude's certified `VesselInstrument` + `VesselFlowTerm`.
  - **Missed flagging the missing verbatim 36-item blind corpus files in the worktree.**

---

## 2. Resolving the Six Concrete Milestone 1 Forks

1. **Core vs. `EncodingC` Placement & Existing-File Touch Policy:**
   - **Vote:** Put **4 purely additive files** in `Gojo.Encoding/Core/Vessel/` (`VesselDiff.cs`, `VesselPressure.cs`, `VesselGoal.cs`, `VesselCertify.cs`) and all proposer/search code in `Gojo.EncodingC/Vessel/Plan/` (`VesselSkeletons.cs`, `VesselBinder.cs`, `VesselPlanner.cs`, `VesselGoalTemplates.cs`). Keep **all 16 existing Core files strictly untouched** (zero byte changes to Layer-1 or Stage 0–2).
   - **Rationale:** Core gets `internal` access to `VesselWorld.Skip`/`Gid`/`Cells` without widening public mutable state, exposes a single search-free `VesselCertify.Path` contract reusable by M2/M4/future proposers, and eliminates regression risk on the 16 hardened files (with Claude's `M1.0` pressure parity test preventing any drift against `VesselWorld.Tick`).

2. **Mid-Run Live Fork Continuation (`VesselFork` with Rotors) vs. Fresh-Replay Timed Edits (`@0`/`@t`):**
   - **Vote:** **Fresh-clone replay via `VesselProject.Record` + `VesselTimedEdit` (`@0`/`@t`) for M1**; defer rotor-preserving mid-run `VesselFork` until a post-M1 milestone actually requires resuming an already-ticked stateful world.
   - **Rationale:** All four M1 targets (including Target C *Clear → Deliver* and its C1–C5 variants) run cleanly from an immutable root using timed edits (`@0` Repair, `@t >= 1` Live) without modifying `VesselRuntime.cs`. Per Codex's epistemic discipline, explicitly document in Core README that M1 certifies fresh-root timed replays, never claiming `Clone()` preserves rotors.

3. **Goal Representation (Passive Instruments + `VesselFlowTerm` + `InertMachines` vs. Typed Integer Clauses):**
   - **Vote:** **Claude's passive `VesselInstrument` + `VesselFlowTerm` + `InertMachines` + existing `VesselExpectationContract` / `VesselPhaseContract`**, patched with **dynamic post-`@0` instrument index resolution** (`VesselInstrumentRef`, never hardcoded landmark indices in `Goal.Projection`).
   - **Rationale:** Keeps gap meaning inside native `VESSEL-3` ODV words (Canonical Prompt §5.4), certifies instrument passivity automatically, reuses Stage 0–2 contracts verbatim, and blocks both `C03` buyer-pays-self (`CounterpartOwners`) and `B07` passive-pull (`PipeOwners` + `InertMachines`) cheats without adding a host-side integer DSL.

4. **Honest `Unobserved` / `NotSelected` Representation & Four Unknowns:**
   - **Vote:** **Claude's `VesselStateDiff` + `Covers(lane) -> Selected | NotSelected`**, refined by **(a) splitting `Overlapping` (non-nested word supports) out of `Unobserved` (making a clean 9-way `VesselDeltaStatus`)**, **(b) adding a derived `VesselDiff.UnselectedSites(machines, projection)` helper**, and **(c) keeping `WorldRevision`, `Revision`, `Tick`, and raw values on both sides**.
   - **Rationale:** Keeps `Lanes` compact, preserves all four unknowns (`AbsentRole`, `Open`, `Refused`, `Unobserved`) plus `Overlapping` cleanly apart from `Unchanged`, allows explicit universe audits in Target D, and gives M4 epistemic accounts an exact drop-in diff without adding M4 policies now.

5. **Skeleton Granularity, Regimes (`Live` vs. `Repair`), Seam-Rewiring (`B07`), and Minimal-Class Reporting:**
   - **Vote:**
     - **Regimes + `Fiat` ban:** **YES (Claude)** — explicit `Actuate` / `Rewire` / `Instrument` / `Fiat` classes; `Fiat` is strictly probe-only.
     - **Skeleton granularity:** **Small grammar-forced `S1–S11` with `Missing` preconditions (Claude)**, dropping Agy's `M1–M3` macros, while reporting **both** skeleton-step count and constituent edit count (Codex).
     - **`B07` seam rewiring:** **Strict `TryEdit`-safe additive lowering (`S5 + S9 + S6`) (Claude & Codex)**; drop Agy's `LeafRewire` bypass.
     - **Minimal-class collection:** **Full minimal class at minimal step depth `d` (Claude & Codex)**, never single-winner pruning.
     - **Pressure distinction:** **Separate `BlockedByRoom` (`Room == 0`) from `RoomContested` (`Room > 0`) (Codex & Claude)**, sampled pre-tick for room/gates and post-tick for `B`/`D`/`F`.
   - **Rationale:** Every one of these five choices maximizes generality, structural honesty, and relabel/binding-order invariance while eliminating benchmark-shaped shortcuts and seam-guard bypasses.

6. **Sealed 36-Item Blind-Bench Fixtures (Data Boundary):**
   - **Vote:** **Explicit provenance manifest in `Gojo.EncodingC/Vessel/NextRound/m1_fixtures.md` during `M1.0`** (Codex + Claude).
   - **Rationale:** Query coordinator first for verbatim `bench_key_*` / `packet_*` bodies of `B06/B07`, `C03`, `C06/C07`, `C08/C09` (tagged `verbatim (sha256 …)`). If unavailable in the repo, freeze labeled `reconstruction` blocks in `M1.0` *before* writing planner code, require `VerifyMarkdown(check: true)` on every block plus a blind second-model check that each reconstruction exhibits the exact `A-under` misreading, and prove hand-bound legal repairs pass `VesselCertify.Path` in `M1.1` before writing search.

---

## 3. Official Vote for the Unified Milestone 1 Blueprint

### Vote — Recommended Base Plan: **`Claude`**

Claude's plan is the clearest, leanest, most `VESSEL-3`-native architecture: zero edits to the 16 hardened Core files, native ODV instruments + `VesselFlowTerm` + `InertMachines`, explicit `Live`/`Repair`/`Fiat` regimes, 11 small grammar-forced skeletons with `Missing` preconditions, full minimal-class collection, and a rock-solid Target C + Target D specification.

### Exact Cherry-Picks to Fold In (6)
1. **Collision-free `VesselInstrumentRef` resolution (review catch on Claude):** Reference passive instruments symbolically and bind their landmark indices *after* `@0` edits (or on an appended passive observer machine) so `S11 ExportPassageWord` appending landmarks to `m.Marks` never shifts or collides with instrument indices.
2. **Pre-tick room & pre-gather gate sampling + non-hash-only visited keys (from Codex):** Lock pre-tick room and pre-gather gate capture in `VesselPressureRead.Record`, and key visited states by canonical `(program write + normalized edit schedule + goal)` rather than trusting FNV hash equality alone.
3. **Separate `Overlapping` from `Unobserved` + derived `VesselDiff.UnselectedSites(machines, projection)` helper (from Codex & Antigravity):** Keep non-nested overlapping supports distinct from unread `?`/`AllMask`, and expose an explicit derived helper for enumerating unselected assembly sites in Target D and M4.
4. **Total executed-tick budget cap + dual step/edit cost reporting (from Codex):** Add `MaxExecutedTicks` (e.g., `4096`) to `VesselPlanBudget` (counting failed/diagnostic forks) and report both skeleton-step count and constituent primitive edit count on `VesselPathCertificate`.
5. **Explicit `M1.0` fixture provenance manifest + `M1.1` hand-bound oracle gate (from Codex & Claude):** Freeze `m1_fixtures.md` with `verbatim (sha256 …)` vs. `reconstruction` tags in `M1.0` and certify hand-bound repairs for `B07`/`C03`/`C08`/Target C in `M1.1` *before* implementing `Plan/`.
6. **`ToDerivation(int machine)` provenance export helper (from Antigravity):** Project single-machine `@0` certified `VesselPath`s cleanly onto Core's existing `VesselDerivation` (`VesselExpectation.Provenance`) as a zero-bloat M2 provenance seam alongside Claude's `IVesselBindingSource`.

### Exact Things to Cut or Defer (5)
1. **Defer Codex's mid-run rotor-preserving `VesselFork`** and any edits to existing Core files (`VesselRuntime.cs`, `VesselProjection.cs`, `VesselAssembly.cs`, `VesselStitch.cs`).
2. **Cut Antigravity's 3 composite cross-machine macros (`M1–M3`) and `LeafRewire` escape hatch** in favor of Claude's `S1–S11` + strict `TryEdit`-safe additive lowering.
3. **Cut Antigravity's host-integer clause hierarchy** (`VesselCellTargetClause`, `VesselCellRoomClause`, `VesselStructuralGoalClause`) and single-winner `VesselPlanScore` pruning.
4. **Cut Codex's multi-layer `AlignedSite` / `SideRead` / `VesselReadPoint` diff wrappers** in favor of Claude's flatter `VesselDiffScope` + `VesselDiffSide` + `VesselLaneDelta`.
5. **Defer all M2 affordance objects, M3 substrate spikes, M4 epistemic propagation policies, and Stage-3 promotion** (`VesselProbeGen.cs` & `VesselSegment.cs` remain untouched in `Gojo.EncodingC/Vessel/`).

---

## 4. Proposed Final Stage-by-Stage Execution Order (`M1.0` – `M1.3`)

Every stage leaves all 16 existing Core files and `VesselProbeGen.cs`/`VesselSegment.cs` byte-identical, introduces zero floats / zero `System.Math` / zero Layer-1 grammar changes, and ends with `dotnet test Gojo.slnx` passing (`834 + new M1 tests`, 0 regressions, 0 warnings in `Vessel/`).

| Stage | Exact Files to Add / Update | Falsifiable Pass / Fail Gates |
|---|---|---|
| **`M1.0` — Fixtures, Honest Diff & Pressure Read (Core)** | **Add:** `Gojo.Encoding/Core/Vessel/VesselDiff.cs`, `Gojo.Encoding/Core/Vessel/VesselPressure.cs`, `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs`, `Gojo.EncodingC/Vessel/NextRound/m1_fixtures.md`. | 1. Every block in `m1_fixtures.md` carries `verbatim (sha256)` or `reconstruction` provenance and passes `VesselVerifier.VerifyMarkdown(check: true)` (blind-checked if reconstructed).<br>2. **Pressure parity:** across `stage0`, `stage1`, and `m1_fixtures.md`, `Sum(BlockedByRoom + RoomContested) == Sum(State.B)`, `Sum(ShortAtSource) == Sum(State.D)`, `Skipped* == World.Refused.Count`, and `GateUnmet` matches pre-tick `Gated()` before `Gather()`.<br>3. **Honesty (D1a–D1e):** `NotSelected` (`Covers` + `UnselectedSites`), `Unobserved` (`?` vs `?`, `AllMask` vs `AllMask`), `Overlapping`, `Open`, `AbsentRole`, `Refused`, `Narrowed`/`Widened`, and `PassageDelta.Crossings` all stay distinct; relabel invariance holds. |
| **`M1.1` — Goals & Single-Path Certifier (Core)** | **Add:** `Gojo.Encoding/Core/Vessel/VesselGoal.cs`, `Gojo.Encoding/Core/Vessel/VesselCertify.cs`, `Tests/Gojo.Encoding.Core.Tests/VesselCertifyTests.cs`. | 1. **Collision-free instruments:** `VesselInstrumentRef` resolves cleanly even when `@0` edits append landmarks (`S11`), and `InstrumentPerturbs` fires on a non-passive instrument.<br>2. **`VesselFlowTerm` & `InertMachines`:** `seamed-deliver` reports exact `PipeOwners`/`CounterpartOwners`; `B07` defective fails both agency term and inert-receiver case; `C03` buyer-pays-self cheat fails `CounterpartOwners`.<br>3. **Hand-bound oracles pass *before* search exists:** hand-written legal paths for `L↔G`, `C03`, `C08`, `B07`, and Target C certify `Reached` with `CallerUntouched == true`.<br>4. **Axiom-1 reflection gate:** no new Core method returns multiple `VesselPath`s; no Core reference to `EncodingC`. |
| **`M1.2` — Live-Regime Proposer, Binder & Subgoal Loop (`EncodingC`)** | **Add:** `Gojo.EncodingC/Vessel/Plan/VesselSkeletons.cs`, `Gojo.EncodingC/Vessel/Plan/VesselBinder.cs`, `Gojo.EncodingC/Vessel/Plan/VesselPlanner.cs`, `Gojo.EncodingC/Vessel/VesselM1PlanTests.cs`. | 1. **Target C row-by-row:** `BlockedByRoom(B=1, Room=0)` → subgoal `(M1, n0, Before)` → `Recruit` drain → relapse witness → certified full minimal class `{cut @2, cut @3}` within strict fork ceiling (`<= 24` forks) and `MaxExecutedTicks`.<br>2. **Target C variants:** C1 (2-step odometer-only), C3 (`NoLegalAction` in Live; S5 in Repair), C4 (3-hop `GateUnmet` chain), C5 (`SkippedContested` → `OutsideActorScope` when rival excluded).<br>3. **Target D negatives:** impossible/over-constrained goals, `BudgetExhausted` (exact fork & tick-cap accounting), mutual-blocker `Cycle` termination, `AlreadyReached` (0 edits), shuffled `IVesselBindingSource` invariance (D3b), and zero unpredicted `EditRefused` nodes. |
| **`M1.3` — Repair Regime, Targets A & B, Invariance & Docs (`EncodingC` + Core README)** | **Add:** `Gojo.EncodingC/Vessel/Plan/VesselGoalTemplates.cs`, `Gojo.EncodingC/Vessel/VesselM1RepairTests.cs`, `Gojo.EncodingC/Vessel/NextRound/m1_findings.md`. **Update:** `Gojo.Encoding/Core/Vessel/README.md` (document new Core read/certify contracts). | 1. **Target A (`L↔G`):** `L→G` 1-step class `∋ cut` + `EvaluateCandidates` equivalence + read-only `VesselProbeGen` zero-split audit; `G→L` 1-step on minimal pair, honest asymmetry logged on natural clockless Giving.<br>2. **Target B (`C03`, `C08`, `B07`):** generated strictly via the 3 reusable templates (`R1–R4`); `C03` class `∋ {S9, S6}` under `TryEdit`; `C08` class `∋ {S8, S10, S7}` via cross-case sensitivity set + `VesselOutcomeTable` separation; `B07` class `∋ {S5, S9, S6}` with agency & inert-receiver formulations agreeing; `ToDerivation` replays via `VesselExpectation.Provenance`.<br>3. **Invariance & hygiene (D3a, D3c, D4–D6):** relabel & reorientation transport invariance on all suites, zero caller mutation, grep gates for zero floats / `System.Math` / refusal-string parsing, 16-file hash lock, and full `dotnet test Gojo.slnx` + 36-item blind corpus replay gate green. |
