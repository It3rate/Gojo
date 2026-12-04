# Milestone 2 — Phase 2 Cross-Review & Voting Prompt

You are participating in Phase 2 (Cross-Review & Voting) of the 3-model arena design for **Gojo Vessel Milestone 2 (Richer Nouns)**.

## 1. Read All Three Phase 1 Proposals in Full

Before writing your review, read all three independent proposals:
- **Codex:** `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m2_plan_codex.md`
- **Claude:** `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m2_plan_claude.md`
- **Antigravity:** `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m2_plan_agy.md`

Also inspect any relevant files in your worktree (`a5b95703`) to verify concrete claims (for example: whether `VesselOutcomeTable` inspects refusal text by prefix, whether `VesselSkeletonBinding` lacks a machine-readable `Target`, how `VesselCertify.Path` and `VesselBinder.EmitPipeCondition` run recordings, how `VesselCertify.IsFiatAction` treats `fill`/`cell`, and how `VesselExpectation.Provenance` handles single-machine derivations).

## 2. Already Unanimous (3/3 Consensus — Confirm or Challenge Only If Needed)

All three proposals independently agreed on:
1. **100% Frozen Core (`Gojo.Encoding/Core/Vessel/`):** All 18 Core files remain completely untouched in M2 (locked by an 18-file SHA-256 test). All new M2 code lives in `Gojo.EncodingC/Vessel/Nouns/` (`namespace Gojo.EncodingC.Vessel.Nouns`), with only minimal additive plumbing in `Gojo.EncodingC/Vessel/Plan/`.
2. **M2.0 Plumbing:** Honest recording-level accounting (closing M1 backlog item `B1`, including `VesselBinder` sensitivity recordings) + a read-only post-certify observer hook on `VesselPlanner.Plan`, with 100% backwards compatibility on all 861 existing tests.
3. **Sparse, Lazy 4-Valued Profiles:** `Untested | Supports | Resists | Breaks`, zero full episode traces retained on nouns, `Untested` never collapses to `Supports` or `Resists`, missing provenance stays `Unknown`.
4. **Physical Reuse vs. Abstract Transfer vs. Dead Idiom:** Whole-body execution on concrete physical instances (unselected facets stay live), zero source-domain machines on abstract slice transfer, clean non-object rejection for uncompilable dead idioms.
5. **Strict Hygiene:** `VesselCertify.Path` is the sole execution judge; zero floats / `System.Math` / refusal-string parsing / English capability tags.

## 3. Seven Concrete Forks to Critique & Vote On

For **each** of the 7 forks below, give:
- Your **explicit vote** (`Codex` / `Claude` / `Agy` / `Hybrid: exact spec`),
- Your **sharpest technical pushback** against the options you did NOT choose (citing files/lines where relevant),
- Any **hidden bug, loophole, or edge case** you spotted in *any* of the three proposals (including your own!).

### Fork A — Body Identity, Caching Key & Cross-Instance Sharing
- **Agy:** Fast sorted integer multiset `(TopologyHash, StateHash)`.
- **Codex:** Coarse `ShapeBucket` prefilter + interned exact `BoundContext` + verified structural bijection required before transporting/pruning across instances; identical hashes never authorize pruning.
- **Claude:** WL color refinement + capped permutation canonicalizer (`720` cap) yielding exact canonical `(Structure, State)` string key with `Unique` fallback on cap hit (no false sharing, exact sharing across 1,000 relabeled twins), combined with `(SliceKey, FacetMap, Horizon, Scope, SceneRevision)`.
- *Vote:* Which exact key + sharing discipline should M2 ship?

### Fork B — Recording-Level Meter Semantics (M2.0 B1 Fix)
- **Codex:** Pre-recording reservation gate (`IReplayMeter.TryReserve(recordings, horizon)` checked BEFORE every `Record` call, counting `CheckPassivity` as 2 runs, sensitivity recordings, and subsearch; meter exhaustion stays `Untested`/`Unresolved`).
- **Claude:** Additive `VesselPlanBudget.MaxRecordings`, `VesselPlanResult.RecordingsUsed`, `VesselPathCertificate.Recordings` (leaving `ForksUsed`/`TicksExecuted` unchanged).
- **Agy:** `RecordingsExecuted` inside `VesselPlanner.SharedCounters`.
- *Vote:* Should we combine Codex's pre-recording reservation gate (never overshooting, metering `CheckPassivity` and sensitivity) with Claude's additive API surface (`MaxRecordings` / `RecordingsUsed` / `Certificate.Recordings`), or prefer another shape?

### Fork C — Provenance Status & Damage Attribution
- **Agy:** `Unknown | Intact | Modified | UnverifiedDiffers | Refused`.
- **Claude:** `Unknown | Consistent | Inconsistent` (purely structural, decoupled from normative `Conforming/Deviating`) + explicit `DamageReport` attributing deviation to `DiffStep(i)` by replaying without the diff.
- **Codex:** `Unknown | Reproduces | Differs | Refused` (explicitly single-machine lane in M2; `Reproduces` alone does not mean intact; rejects forged suffix, wrong orientation, or live-trace-only proof).
- *Vote:* Exact enum values and attribution rule?

### Fork D — Avoidance Attribution, Control Run, Irreversibility & Unprotected `Breaks`
- **Claude & Codex:** Paired **no-drive control run** on the same body + horizon to separate pre-existing deviations (*cracked bucket*, *colander-as-seat*) from drive-caused `Breaks`, plus a post-load-removal **recovery/persistence window** (`DriveOffTick` / refill check separating latched `P~` from a transient stateless gate).
- **Agy:** Cached single-body baseline norm audit + pre-run dormant-spare recruitment check (`!(p.Active) && p.Spare` becomes active) + exterior loss check.
- **Unprotected `Breaks` policy:**
  - *Claude:* Never silently add clauses to caller goal; prune `Breaks` ONLY when a collateral site is referenced by a caller goal clause, otherwise emit in Tier 3 (last) and attach collateral warnings in `Annotated`.
  - *Codex:* Prune `Breaks` on caller-protected facets in `UseRequest`; keep both response and collateral witnesses even when `Breaks` dominates.
  - *Agy:* Explicit `VesselRetrievalPolicy.PruneKnownBreaks = true` (opt-in `AllowSacrificeFallback`).
- *Vote:* Exact avoidance classification rules, irreversibility check, and unprotected-`Breaks` handling?

### Fork E — Two-Stage Retrieval Architecture Inside M1 & Scope Separation
- **Claude:** Add additive `VesselLaneRef? Target = null` to `VesselSkeletonBinding` (populated by `VesselBinder` — avoiding string parsing!) + `IVesselCertificateObserver` on `VesselPlanner.Plan`; `VesselNounBindingSource` inside `VesselNounPlanner` with explicit `Harness` vs. `Scene` witness scopes, `MinimalityConditionalOnEvidence`, and Stage-2 harness probing on surprise/exhaustion.
- **Codex:** Small noun-selection wrapper (`UseTrial`) over M1 rather than routing object choice solely through `IVesselBindingSource`; exact `BoundContext` for pruning vs. cross-context reordering only; separate exploration ration even when familiar candidates exist.
- **Agy:** `VesselAffordanceBindingSource : IVesselBindingSource` + `Action<VesselPathCertificate>? onCertificate` + `VesselRetrievalPolicy`.
- *Vote:* Exact retrieval architecture, witness scoping (`Harness` vs. `Scene`), and whether to add `Target` to `VesselSkeletonBinding`?

### Fork F — Forward Structural Discovery & `VesselOutcomeTable` Check
- **Claude & Codex:** Dedicated tiny blind **motif/wiring-family enumerator** judged exclusively by `VesselCertify.Path` (arguing M1 Repair's fiat ban on pre-filled cells, unit-cap cells, and cheapest-cost-only `MinimalClass` prevent M1 Repair from discovering stocked 3-family classes like *1 shared store* vs. *2 separate stores* vs. *2 stores behind 1 shared gate*).
- **Agy:** `S12` (`landmark`) + `S13` (`cell *` + `spare ^L:+`) skeletons plugged into M1 `VesselPlanner.Plan(..., Repair)` + `VesselHypothesisDiscriminator`.
- **Critical hygiene check raised by Codex:** Codex reports `VesselOutcomeTable.Evaluate` internally distinguishes refusal text by prefix and should NOT be on M2's semantic path (use `VesselCandidates.EvaluateCandidates` directly instead), whereas Claude proposed calling `VesselOutcomeTable.Separate`. Verify in source and vote!
- *Vote:* Forward engine design, class minimality criterion (cheapest element count vs. all fitting family representatives / nondominated variants), and `VesselOutcomeTable` verdict?

### Fork G — Reverse Verb-Role Induction, Readiness Menu & Galois Round Trip
- **Claude:** Parametric port-indexed relation atoms (`ReachAtom`, `LeakAtom`, `SpareAtom`) + S/G version space + explicit closure failure reporting when atoms are too coarse + readiness counterfactual (`fill` all to cap / empty all, with `ReadinessMenuExhausted`) + forward-from-`G` round trip.
- **Codex:** Declared local connected predicates + **both** empty-source preparation AND full-receiver-room contrast + decoy-cell co-reference check + finite scoped Galois closure (`A'' == A`) tested on synthesized + independent near-miss + held-out bodies.
- **Agy:** 6-bit `[Flags] VesselRoleFeatureFlags` + greedy minimization with justifying negative index.
- *Vote:* Exact feature/atom language, readiness + receiver-room contrast rules, and Galois round-trip contract?

## 4. Output Format & Rules
- **Concise, direct, technical:** Aim for 100–220 lines.
- Include a compact **Vote Summary Table** at the top (`Fork A`..`Fork G`), followed by sharp per-fork critiques, **top 3–5 bugs/loopholes caught across all 3 plans**, and a **recommended unified M2.0–M2.3 stage order**.
- **Do NOT edit any repo code, run git commands, or run `dotnet build`/`dotnet test`.** Only write your review markdown file.
