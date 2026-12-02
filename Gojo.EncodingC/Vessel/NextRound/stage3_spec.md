# Stage 3 Specification — Bounded Probe Generator, Degeneracy, Selective Segmentation & `VESSEL-4` Readiness

*Grounded in [milestone_unified_plan.md](milestone_unified_plan.md) §3 (Stage 3) and [stage2_findings.md](stage2_findings.md).*

## 1. Objective
Close the Layer-2 Milestone by building:
1. A **bounded structural probe generator** (`VesselProbeGen.cs`) with a fixed perturbation vocabulary, hard budgets (**≤ 12 kept cases**, **≤ 24 ticks**), **lexicographic cost ranking** (`Interventions → ObservedLanes → Horizon`), separate accounting for generated vs. hand contrast probes, and honest reporting of unresolved pairs (*"not split within budget"*);
2. **Selective segmentation & question-relative eclipsing** (`VesselSegment.cs`) returning bounded overlapping covers with explicit **unexplained residuals**, eclipsing transit sub-episodes on clean completion queries while reopening the exact seam under the 6 zoom triggers;
3. Verified Stage-3 scenes (`NextRound/stage3_scenes.md`): the **Release Triad (`P099` Last Straw / `P100` Spark / `P106` Fuse)**, **Goal-Pursuit With Obstacle & Revision (abandonment vs. failure)**, **3–5 composed multi-frame scenes** (including an unattributed side-event producing an explicit residual), and a **deliberately unresolved degenerate pair**.

*(Note: After Stage 3 merges to `master`, we will run the 3-model Blind Paired Trials and synthesize `NextRound/vessel4_decision.md`.)*

## 2. Hard Invariants (Carry-Over + Stage 3 Rules)
1. **Zero new `VESSEL-3` grammar or runtime changes** (`VesselModel`/`VesselRuntime`/`VesselText`/`VesselStitch` stay untouched).
2. **Zero floats/doubles/decimals, zero `System.Math`/`System.MathF`, zero compiler warnings in `Vessel/`.**
3. **Zero runtime reliance on English strings:** Candidate names, probe descriptions, cover labels, and assumptions are strictly human lenses; enforced by byte-level JSON Name-Stripping tests.
4. **Hard budget caps & honest accounting:**
   - Default/max probe budget: **≤ 12 kept probe cases**, **≤ 24 ticks** (values above cap are clamped or refused cleanly — never silently unbounded).
   - **Lexicographic cost ordering:** rank separating probes strictly by `(InterventionCount, ObservedLaneCount, FirstSeparatingTickOrStep, TimingFlag)` — cheapest causal test first, NOT arbitrary earliest index!
   - **Generated vs. Hand Contrast Separation:** `VesselProbeSource.Generated` vs. `VesselProbeSource.HandContrast` tracked explicitly in every report and count (`GeneratedCount`, `HandContrastCount`). Never smuggle a hand-written probe into the generated count.
5. **Four unknowns & refusal hygiene:** `AbsentRole`, `StitchRefused`, `EditRefused`, `RanWithWorldRefusal`, `OpenSlot`, and `Unknown` remain strictly distinct from behavioral divergence and never count as silent agreement.

## 3. Deliverables

### 3.1 Verified Stage-3 Scene Library (`Gojo.EncodingC/Vessel/NextRound/stage3_scenes.md`)
All blocks must pass `VesselVerifier.VerifyMarkdown(md, check: true)` (`RelabelCheck` and `ReorientCheck` passing):

1. **Release Triad (Aligned Coarse Consequent — `P099` Last Straw / `P100` Spark / `P106` Fuse):**
   - Three distinct realizations aligned to the **identical untimed coarse consequent** (a preloaded store releases to empty; baseline exterior projection is `Identical` untimed!):
     - `release-last-straw` (`P099`-style load-adding trigger: 1-unit drop pushes store past threshold and recruits `P~` catastrophic release),
     - `release-spark` (`P100`-style restraint-opening trigger: 1-unit drop enters separate latch cell opening gated wide release without adding load to store),
     - `release-fuse` (`P106`-style countdown timer: preloaded fuse burns down to `0` and opens wide release with no external drop needed).
   - Optional role-aligned wrapper/hooks so shared logical probes lower cleanly onto all three (or honestly report `AbsentRole` when a role doesn't exist in one member!).
2. **Goal-Pursuit With Obstacle & Revision (Abandonment vs. Failure):**
   - `pursuit-obstacle-revision`: an agent/driver pursuing a goal through a primary path with a recruitable spare bypass (`P~`) activated when blocked (or when mid-horizon `cut` hits the primary path), plus:
     - **Clean completion** (no obstacle),
     - **Obstacle + revision** (mid-horizon `cut` on primary path → spare route recruited → completes later, exposing the obstacle sub-episode),
     - **Blocked failure** (obstacle cut with spare blocked/unavailable → driver still pushing / pressure `b > 0`, never completes),
     - **Abandonment** (driver withdrawn mid-run via mid-horizon cut/empty of driver stock → zero pressure, distinct from blocked failure!).
3. **Composed Multi-Frame Scenes for Selective Segmentation (≥ 4 scenes):**
   - `seg-deliver-store-clean`: composed `DELIVER -> STORE` (clean completion: completion cover eclipses inner transit when queried for coarse outcome; timing query reopens the seam).
   - `seg-deliver-store-blocked`: blocked handoff / withheld grant (blocked query reopens the exact blocked seam).
   - `seg-deliver-store-contested`: second foreign taker / contested seam (contention trigger reopens seam).
   - `seg-deliver-store-with-side-event`: `DELIVER -> STORE` plus an **independent unattributed side machine** (active flow on lanes not covered by the `DELIVER` or `STORE` covers) so segmentation MUST emit a non-empty **unexplained residual**!
4. **Deliberately Unresolved Degenerate Pair:**
   - `degen-pair-a` and `degen-pair-b`: two structurally distinct machines whose aligned exterior projection is **indistinguishable across the entire bounded generated probe vocabulary** (e.g., an internal hidden spare/re-routing or twin-cell buffer that stays unobservable and unsplit under the capped exterior probes), proving `VesselProbeGen` honestly returns `Unresolved` (*"not split within budget"*) instead of fabricating a difference!

### 3.2 C# Runtime Modules (`Gojo.EncodingC/Vessel/`)

1. **`VesselProbeGen.cs`:**
   - **Fixed Perturbation Vocabulary (`VesselPerturbationKind`):**
     - `Baseline` (0 interventions),
     - `FillZero`, `FillOne`, `FillThreshold`, `FillOverThreshold` (0 / 1 / k / k+1 stock binds),
     - `CutStart` (`cut` at t0), `CutMid` (`cut` mid-horizon),
     - `Plug` / `Unplug` / `PlugDelayed` (seam/socket/proxy plug variations where formal or bound),
     - `WidthOne` (`width <p> 1`),
     - `MarkMinusOne`, `MarkPlusOne` (`mark <l> k±1`),
     - `RecruitSpare` (`recruit <p>` on dormant `P~`),
     - `WithdrawDriverMidRun` (mid-horizon driver withdrawal: cutting/draining a designated driver pipe/cell mid-run),
     - `SecondForeignTaker` (attaching a foreign taking machine onto a candidate's exported material cell to test one-taker / contention refusal!).
   - **Role-Anchored Probe Lowering (`VesselCandidateSpec` / `VesselProbeRoles`):**
     - Purely structural index mappings (no English-name parsing!): each candidate declares its structural handles (e.g., `StoreCell`, `TriggerCell`, `TriggerPipe`, `ReleasePipe`, `ThresholdMark`, `SparePipe`, `DriverPipe`, `ExportedCellLane`, `SocketSlot` — all optional `int?` + machine index). When a role is `null` for a candidate, probes targeting that role honestly produce `AbsentRole` (or skip if inapplicable to all).
   - **Budget & Lexicographic Ranking (`VesselProbeBudget`, `VesselProbeCost`, `VesselProbeSuiteResult`):**
     - `VesselProbeBudget(int MaxCases = 12, int MaxTicks = 24)` — strictly enforced (`MaxCases` clamped/validated `<= 12`, `MaxTicks <= 24`).
     - `VesselProbeCost(int Interventions, int ObservedLanes, int FirstStep, bool RequiresTiming)` implementing `IComparable<VesselProbeCost>` for strict lexicographic ranking!
     - `GenerateAndEvaluate(...)`: generates candidate probes from the fixed vocabulary (up to `MaxCases`), evaluates all candidates via `VesselCandidates.EvaluateCandidates` (plus foreign-taker stitch checks for `SecondForeignTaker`), filters/ranks separating probes lexicographically, optionally evaluates separately-tagged `HandContrast` probes (`VesselProbeSource.HandContrast`), and computes pairwise separation matrix (`PairwiseSeparations`: for every `(i, j)` pair, either `Separated` with the cheapest separating probe + cost + source, or `Unresolved` with explicit `"not split within budget"` scope!).

2. **`VesselSegment.cs`:**
   - **Candidate Frame Covers (`VesselFrameCover`):**
     - Declarative structural cover over an assembly: `Id` (human lens only, never read by logic), `PartPath` (`int[]` nested path via `VesselOperators.Range`), `CoveredLanes` (`IReadOnlyList<VesselLaneRef>`), optional `VesselPhaseContract` or `VesselExpectationContract`, optional `ChildPaths` (nested sub-covers that may be eclipsed when parent establishes cleanly!).
   - **Segmentation Query & Zoom Triggers (`VesselSegmentQuery`, `VesselZoomTrigger`):**
     - `VesselSegmentQuery`: specifies the queried lanes, whether timing matters (`RequireTiming`), whether blocked/refusal/marginal-fit/contention/mid-episode/competing-binding checks are requested, and optional `Edits` / `Horizon`.
     - Explicit `VesselZoomTrigger` enum covering the 6 honest zoom triggers from the unified plan:
       1. `UndecidedCoarseJoin`
       2. `MarginalFit`
       3. `ContentionOrRefusal`
       4. `MidEpisodePerturbation`
       5. `TimingOrQuantityQuery`
       6. `CompetingBindingsDisagree`
   - **Segmentation Result (`VesselSegmentResult`, `VesselSelectedCover`, `VesselResidual`):**
     - Runs the assembly once (honest inspection of retained recording — never time-traveling!).
     - Evaluates parent and child covers; supports **overlapping covers** (bounded by explicit `MaxCovers`), **question-relative eclipsing** (a cleanly established parent cover eclipses its child transit covers *iff* zero zoom triggers fire and no queried evidence is lost; when any zoom trigger fires, the exact child cover/seam is reopened and the firing `VesselZoomTrigger`s are recorded!).
     - Computes **explicit unexplained residuals** (`VesselResidual`: any active/changing lane or world refusal in the recording not accounted for by any selected cover — listing machine, lane ref, changing ticks, and reason!).

### 3.3 Comprehensive Stage 3 Test Suite (`VesselStage3Tests.cs`)
Must include explicit tests for:
- **S3.1 Scene library verification:** All blocks in `NextRound/stage3_scenes.md` pass `VesselVerifier.VerifyMarkdown(md, check: true)` (including renumbering & reorientation invariance).
- **S3.2 Release Triad (`P099` / `P100` / `P106`) & Lexicographic Probe Ranking:**
  - Verify all three share an `Identical` untimed baseline coarse consequent.
  - Run `VesselProbeGen.GenerateAndEvaluate` with **0 hand contrast probes** (`HandContrastCount == 0`, `GeneratedCount <= 12`, `Ticks <= 24`): verify pairwise separation across all 3 pairs (`Last Straw vs Spark`, `Last Straw vs Fuse`, `Spark vs Fuse`) — or honestly report any pair requiring a specific perturbation — and assert returned separating probes are strictly ordered by lexicographic `VesselProbeCost` (`Interventions → ObservedLanes → FirstStep`).
- **S3.3 Goal-Pursuit With Obstacle & Revision (Abandonment vs. Failure):**
  - Clean completion vs. mid-horizon `cut` obstacle + spare-route revision (exposing the obstacle sub-episode with `MidEpisodePerturbation` zoom trigger) vs. blocked failure (`b > 0` refusal pressure) vs. abandonment (`WithdrawDriverMidRun`: zero pressure, distinct from blocked failure!).
- **S3.4 Selective Segmentation, Eclipsing, Zoom Triggers & Unexplained Residuals:**
  - Clean `deliver -> store` under coarse completion query: parent cover **eclipses** inner transit sub-covers (`EclipsedCovers` non-empty, `ZoomTriggers` empty, `Residuals` empty).
  - Same run under `RequireTiming: true`: `TimingOrQuantityQuery` fires and **reopens** inner seam/sub-covers!
  - Blocked handoff & contested taker scenes: `ContentionOrRefusal` fires and reopens the exact failing seam.
  - Scene with unattributed side activity: produces non-empty `Residuals` naming the exact uncovered active lane(s) and tick(s)!
  - Overlapping covers stay bounded and honest.
- **S3.5 Budget Caps, Hand vs. Generated Separation & Deliberately Unresolved Pair:**
  - Budget caps (`MaxCases > 12` or `MaxTicks > 24`) are refused or strictly capped; never unbounded.
  - Hand contrast probes are counted strictly separately (`HandContrastCount`) from `GeneratedCount`.
  - Deliberately unresolved pair (`degen-pair-a` vs. `degen-pair-b`) returns `Unresolved` (*"not split within budget"*) honestly!
- **S3.6 Byte-Level JSON Name-Stripping Invariance:**
  - Randomize every candidate name, probe name/assumption, cover `Id`, and derivation `Target` across both `VesselProbeGen` and `VesselSegment` outputs -> strip/exclude only those display tokens or pass them through a canonicalizer and verify every verdict, cost, separation, zoom trigger, eclipsed path, and residual serializes **byte-identically**!

## 4. Verification Gate
Before finishing your Stage 3 build:
1. Run `dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal` -> **0 failures, 0 warnings in `Vessel/`**.
2. Verify **zero floats/doubles/decimals** and **zero `System.Math`** in all new/modified files under `Gojo.EncodingC/Vessel/`.
3. Keep all edits strictly inside your own arena worktree.
