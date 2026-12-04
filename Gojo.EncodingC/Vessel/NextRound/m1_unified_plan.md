# Milestone 1 Unified Blueprint: Physical-Only Directed Diff & State-to-Goal Path Calculation

*Synthesized from the 2-phase 3-model arena (`m1-codex`, `m1-claude`, `m1-agy`) over baseline commit `2b053548`.*

- **Phase 1 Proposals:** [m1_plan_codex.md](m1_plan_codex.md), [m1_plan_claude.md](m1_plan_claude.md), [m1_plan_agy.md](m1_plan_agy.md)
- **Phase 2 Reviews & Votes:** [m1_review_codex.md](m1_review_codex.md), [m1_review_claude.md](m1_review_claude.md), [m1_review_agy.md](m1_review_agy.md)

---

## 1. Official Arena Vote Tally

- **Base Plan Winner:** **Claude (`2–1`)**
  - `m1-claude`: **Claude** (folding in Codex's diff shape, `CountIn`/`WordIn`, search accounting, and Antigravity's extra pressure kinds, Target C trio, and witnessed-tick rule; moving `VesselGoal`/`VesselCertify` to `EncodingC`)
  - `m1-agy`: **Claude** (folding in Codex's pre-tick capture, non-hash visited keys, tick cap, dual step/edit cost, fixture provenance manifest, and `UnselectedSites` helper)
  - `m1-codex`: **Codex** (dropping its own `VesselFork` in favor of replay-anchored paths, folding in Claude's regimes/`VesselFlowTerm`/`InertMachines`/`Missing` preconditions/relapse and Antigravity's shared recording seam & drop-box/latency fixtures)

Despite the `2–1` base-plan split, all three models achieved **near-unanimous convergence** across the six architectural forks:

| # | Architectural Fork | Vote | Unified Decision |
|---|---|---|---|
| 1 | **Core vs. `EncodingC` Placement & Existing Core Files** | **2–1** (`Codex`+`Claude`) on placement; **2–1** (`Claude`+`Agy`) on zero-edit default | Core (`Gojo.Encoding/Core/Vessel/`) gets **only** `VesselDiff.cs` + `VesselPressure.cs`. Goals, single-path certifier, skeletons, binder, planner, and templates live in `Gojo.EncodingC/Vessel/Plan/`. Keep all 16 existing Core files untouched by default; permit a minimal `internal`-only tick-capture seam in `VesselProjection.cs`/`VesselRuntime.cs` **only** if `M1.0` pressure parity (e.g., same-tick recruitment + pre-Gather gate capture) requires it, locked by an on/off trace-equality test. |
| 2 | **Mid-Run `VesselFork` vs. Fresh-Clone Replay** | **3–0 Unanimous** | **Defer `VesselFork`.** Execute replay-anchored timed paths (`@0` Repair, `@t >= 1` Live) via deterministic fresh-clone replay (`VesselProject.Record` + `VesselTimedEdit`). Label certificates explicitly as replay-from-root, never claiming live mid-run continuation. |
| 3 | **Goal Representation** | **2–1** (`Codex`+`Claude`) on integer clauses; **3–0** on flow + inert + contracts | **Case-structured goals** `{Probe edits, InertMachines, Clauses}` combining `CountIn(lane, window, min, max)` (covers room via `max = cap - width`), `WordIn(lane, window, mask)`, existing `VesselPhaseContract` / `VesselExpectationContract` / `CheckPassivity`, and Claude's **`VesselFlowTerm(Machine, Cell, Direction, CounterpartOwners, PipeOwners, Window, MinAccepted, MaxAccepted)`**. Drop passive `VesselInstrument` landmarks (also eliminates `S11` index collision) and drop Agy's `VesselStructuralPredicateKind` enum. |
| 4 | **Honest `Unobserved` / `NotSelected` & Four Unknowns** | **Convergent 3–0** | Codex's **`DiffDisposition { Changed, Unchanged, Unobserved }`** + **per-side `VesselReadGap?`** (`AbsentRole`, `OpenSlot`, `Unknown`, `Refused`, `RanWithWorldRefusal`, `OutOfHorizon`) + optional word-refinement tag (`Narrowed | Widened | Overlapping`). Both mask `0` and `AllMask` and unread cells read `Unknown` → `Unobserved` (never `Unchanged` on `? vs ?`). Keep Claude's `Covers(lane) -> Selected | NotSelected` (plus optional derived `VesselDiff.UnselectedSites(machines, projection)` helper for Target D/M4 audits — no mandatory universe dump on every diff). Record `Projection` + both sides' `(WorldRevision, Revision, Tick, Refusal, WorldRefusals)` for M4 readiness. |
| 5 | **Skeletons, Regimes, `B07`, Minimal Class & Pressures** | **3–0 Unanimous** across all 5 sub-points | (a) Explicit `Live` (`Actuate` `@t >= 1`) vs. `Repair` (`Actuate + Rewire` `@0`); `Fiat` (`fill`, `cap`, `mark`, `res`, `goal`, `want`, `invert`, `negate`) is strictly probe-only.<br>(b) 11 small grammar-forced skeletons (`S1–S11`) with computed `Missing` preconditions (no `M3` macro); count **per-primitive-edit cost** AND report step count; restrict live ticks to **witnessed event ticks**.<br>(c) Strict `VesselAssemble.TryEdit`-safe additive lowering for `B07` (`S5 + S9 + S6`, append-only `watch`, new proxy + `retarget`, 5 edits); drop `LeafRewire`.<br>(d) Collect **full minimal class** at first exhausted cost layer with `MinimalityUnproved` truncation flag, pre-charged `MaxForks` + `MaxExecutedTicks` + `MaxSteps` + `MaxSubgoalDepth` + `MaxBindingsPerAnchor`, and visited keys by **canonical `(edit prefix + binding + objective)`** (never `WorldRevisionOf` hash alone).<br>(e) Split `BlockedByRoom` (`B > 0 && startRoom == 0`) from `RoomContested` (`B > 0 && startRoom > 0`), include `ShortAtSource`, `GateClosed`, `StepZeroOrAmbiguous`, `SpareInactive`, `UnboundFormalProxy`, `UnboundFormalSocket`, `SkippedContested`, `SkippedDangling`, `JoinContradiction`. Note Codex's runtime catch: `cut` does not remove a foreign taker in `VesselWorld.Resolve`, so `SkippedContested` does not spawn a naive "cut rival" subgoal in Live mode. |
| 6 | **Sealed Blind-Bench Fixtures (Data Boundary)** | **3–0 Unanimous** | Request verbatim `bench_key_*` / `packet_*` bodies for `B06/B07`, `C03`, `C06/C07`, `C08/C09` (and the 36-item corpus) from the coordinator/user in `M1.0`. Freeze `m1_fixture_manifest.md` + `m1_fixtures.md` tagging each block `verbatim (sha256)` or `reconstruction`; run `VerifyMarkdown(check: true)` + blind check of defective misreadings + hand-bound oracle certification in `M1.1` before building search. Any gate missing verbatim assets is reported honestly as `pending`. |

---

## 2. Architecture Summary

```text
Gojo.Encoding/Core/Vessel/              namespace Gojo.Encoding.Core.Vessel      (Pure Certified Reads, Zero Search)
  VesselDiff.cs           [NEW]          DiffDisposition, per-side VesselReadGap, WordRefinement,
                                         VesselDiffScope/Side, VesselLaneDelta, VesselPassageDelta,
                                         VesselStateDiff, Covers(), derived UnselectedSites()
  VesselPressure.cs       [NEW]          VesselPressureKind (11 typed kinds, zero string parsing),
                                         VesselPressure, VesselPressureTrace, VesselPressureRead.Record
  (16 existing files untouched unless M1.0 parity requires a minimal internal-only capture hook)

Gojo.EncodingC/Vessel/Plan/             namespace Gojo.EncodingC.Vessel.Plan     (External Proposer & Certifier)
  VesselGoal.cs           [NEW]          VesselGoal, VesselGoalCase (Probe, InertMachines, Clauses),
                                         CountIn, WordIn, VesselFlowTerm, Phase/Expect/Passivity wrappers,
                                         VesselGoalDiff
  VesselCertify.cs        [NEW]          VesselPath, VesselPathCertificate (single-path, zero enumeration),
                                         VesselCertify.Path (delegates exclusively to Core execution)
  VesselSkeletons.cs      [NEW]          EditClass (Actuate/Rewire/Fiat), VesselRegime (Live/Repair),
                                         11 grammar-forced skeletons S1–S11 + computed Missing preconditions,
                                         IVesselBindingSource (M2 seam)
  VesselBinder.cs         [NEW]          Anchor resolution, diff-as-constraint binding, cross-case sensitivity
                                         set (for C08), witnessed-event-tick selection, canonical ordering
  VesselPlanner.cs        [NEW]          Uniform-cost/iterative-deepening minimal-class search, bounded
                                         subgoal stack + ancestor cycle guard, canonical visited keys,
                                         pre-charged fork + tick-work budgets, truncation honesty
  VesselGoalTemplates.cs  [NEW]          Reusable English-free templates: Delivery, GiverOriginatedTransfer,
                                         CausalTrigger (with positive + impossible controls)
```

### Non-Negotiable Invariants Enforced by Tests
- **Zero Layer-1 grammar or settlement changes.**
- **Zero floats (`double`/`float`/`decimal`), zero `System.Math`, zero refusal-string parsing** (enforced by static source/grep gate).
- **Zero English/lens reliance:** stripping all diagnostic lens strings changes zero verdicts, bindings, or classes.
- **Axiom-1 boundary:** Core has zero reference to `EncodingC`; `VesselCertify.Path` takes and certifies exactly one path (enforced by reflection gate).
- **Zero caller mutation:** original machines, live state arrays, and assembly witnesses are unchanged on success, failure, refusal, and budget exhaustion.
- **Stage-3 untouched:** `VesselProbeGen.cs` and `VesselSegment.cs` stay in `Gojo.EncodingC/Vessel/` untouched (only read-only adversarial use of `VesselProbeGen` in Target A tests).

---

## 3. Unified 4-Stage Execution Order (`M1.0` – `M1.3`)

Every stage ends with `dotnet test Gojo.slnx` (**0 regressions** on the baseline `358` Core + `476` EncodingC = `834` tests, `0` warnings in `Vessel/`), the static hygiene grep gates, and the 36-item blind replay check (or explicit `pending` notice if sealed texts are outside the repo).

| Stage | Files to Add / Touch | Falsifiable Pass / Fail Gates |
|---|---|---|
| **`M1.0` — Fixtures, Honest Diff & Pressure Read** | **Add:** `Gojo.EncodingC/Vessel/NextRound/m1_fixture_manifest.md`, `m1_fixtures.md`; `Gojo.Encoding/Core/Vessel/VesselDiff.cs`, `VesselPressure.cs`; `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs`. *(Only touch `VesselProjection.cs`/`VesselRuntime.cs` with an `internal` capture hook if parity demands it.)* | 1. Every block in `m1_fixtures.md` carries `verbatim (sha256)` or `reconstruction` provenance and passes `VesselVerifier.VerifyMarkdown(check: true)` (blind-checked if reconstructed).<br>2. **Pressure parity:** across `stage0`, `stage1`, and `m1_fixtures.md`, `Sum(BlockedByRoom + RoomContested) == Sum(State.B)`, `Sum(ShortAtSource) == Sum(State.D)`, `Skipped* == World.Refused.Count`, pre-tick room & pre-Gather gate hold (including same-tick spare recruitment), and diagnostic on/off produces byte-identical traces.<br>3. **Honesty (D1a–D1e):** `NotSelected` (`Covers` + `UnselectedSites`), `? vs ?` and mask `0` and `AllMask` → `Unobserved(Unknown)`, asymmetric per-side gaps preserved, `Narrowed`/`Widened`/`Overlapping` distinct, `PassageDelta.Crossings` distinguishes equal-stock activity; relabel/reorient invariance holds. |
| **`M1.1` — Goals & Single-Path Certifier (Proven on Oracles)** | **Add:** `Gojo.EncodingC/Vessel/Plan/VesselGoal.cs`, `VesselCertify.cs`; `Gojo.EncodingC/Vessel/VesselM1GoalTests.cs`. | 1. **Hand-bound oracle paths** certify `Reached` for Target A (`L↔G`), Target B (`C03`, `C08`, additive 5-edit `B07`), and Target C *before* any search code exists.<br>2. **Cheat rejection:** buyer-pays-self (`C03`), unrelated giver motion / push-to-exterior (`B07`), and cut-alert / static-wall (`C08`) certify `NotReached`.<br>3. **Dual `B07` agreement:** `VesselFlowTerm` agency formulation agrees with `InertMachines` counterfactual on every defective, repaired, and cheat variant.<br>4. **Safety & hygiene:** contested taker → `Unresolved` (never `Reached`), action on inert participant → `Refused`, `CallerUntouched == true` across all outcomes, and reflection gate confirms single-path certification. |
| **`M1.2` — Live-Regime Proposer, Binder & Subgoal Loop** | **Add:** `Gojo.EncodingC/Vessel/Plan/VesselSkeletons.cs`, `VesselBinder.cs`, `VesselPlanner.cs`; `Gojo.EncodingC/Vessel/VesselM1PlanTests.cs`. | 1. **Target C trio (row-by-row witness verification):**<br>   - *C-Spare:* `BlockedByRoom(B=1, Room=0)` → subgoal `(M1, c0, max=0)` → `recruit` drain at `t1` (cannot grant same-tick start room) → delivery at `t2`.<br>   - *C-Exterior (relapse):* relapse at `t3` spawns timed `cut` → certifies full minimal class `{cut @2, cut @3}`.<br>   - *C-Finite-Sink:* clearing cell fills up, preventing relapse.<br>   - *C-Build (no drain):* `Unresolved(NoLegalAction)` in Live regime; `add` found in Repair regime.<br>2. **Extra pressure paths:** C4 (3-hop `GateUnmet` chain through socket) and C5 (`SkippedContested` → honest `Unresolved(OutsideActorScope)` without bogus rival `cut`).<br>3. **Target D negatives:** impossible/over-constrained goals, pre-charged `MaxForks` & `MaxExecutedTicks` exhaustion (`MinimalityUnproved` if truncated), mutual-blocker `Cycle`, `AlreadyReached` (0 edits), shuffled `IVesselBindingSource` returning the identical minimal class, and zero unpredicted `EditRefused` nodes. |
| **`M1.3` — Repair Regime, Targets A & B, Invariance & Regressions** | **Add:** `Gojo.EncodingC/Vessel/Plan/VesselGoalTemplates.cs`, `Gojo.EncodingC/Vessel/VesselM1RepairTests.cs`, `Gojo.EncodingC/Vessel/NextRound/m1_findings.md`. **Update:** `Gojo.Encoding/Core/Vessel/README.md` (document `VesselDiff` and `VesselPressure`). | 1. **Target A (`L↔G`):** `L→G` minimal class contains 1-edit `cut`; `G→L` is 1 edit on minimal pair (with drop-box anti-oscillation check) and honest asymmetry (`>= 4` edits or `Unresolved`) on natural clockless Giving; `EvaluateCandidates` equivalence + read-only `VesselProbeGen` zero-split audit pass.<br>2. **Target B (`C03`, `C08`, `B07`):** driven strictly by reusable templates (`R1–R4`, with decoys + positive/impossible controls). `C03` class contains `{S9, S6}` under `TryEdit` with auditor surviving delivery & no-delivery; `C08` class contains `{S8, S10, S7}` discovered via bounded cross-case sensitivity set respecting 1-tick relay latency + `VesselOutcomeTable` separation; `B07` class contains additive 5-edit `{S5, S9, S6}` under `TryEdit` with agency & inert formulations agreeing.<br>3. **Invariance & full regression:** relabel, reorientation, and lens-stripping invariance across all suites; zero caller mutation; zero floats / `System.Math` / refusal-string parsing; full `dotnet test Gojo.slnx` green; sealed 36/36 + 72/72 replay gate recorded green or explicitly `pending`. |

---

## 4. Open Question for User Before Starting `M1.0`

- **Sealed 36-item blind-bench texts (`B06/B07`, `C03`, `C06/C07`, `C08/C09`):** All three models noticed that the verbatim `bench_key_*` / `packet_*` markdown files are not checked into git in this repo (only `blind_bench_results.md` is). If you want `M1.0` to use the exact verbatim sealed texts, please point us to where they are archived on disk; otherwise we will freeze labeled `reconstruction` fixtures in `m1_fixtures.md`, blind-check their defective misreadings across the arena, and record the verbatim 36-item replay gate explicitly as `pending` until supplied.
