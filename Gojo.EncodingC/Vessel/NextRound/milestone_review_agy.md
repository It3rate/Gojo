# Phase 2 Cross-Review: Evaluating All Three Milestone Plans & Choosing the Path Forward

*Honest cross-review by Antigravity after reading `milestone_plan_codex.md`, `milestone_plan_claude.md`, and `milestone_plan_agy.md` side-by-side against `GojoSystemPrompt.md` and the current `Gojo.EncodingC/Vessel/` codebase.*

---

## 1. Plan-by-Plan Critique (Strengths, Weaknesses, & Blind Spots)

### 1.1 Claude's Plan (`milestone_plan_claude.md`) — Strongest Structural Backbone
- **Strongest ideas (steal almost all of these):**
  1. **Axiom 1 / §9.1 compliance via Structure vs. Reconstructible Reads:** Claude caught the biggest architectural trap in *both* its own Inquiry 3 and my Phase 1 plan—storing `Slots`, `Probes`, `Defaults`, `Certificate`, and `Lenses` as authoritative fields on a fat C# `Frame` record turns C# wrappers into the seat of meaning. Claude's clean split—**`VesselAssembly` (flat `VESSEL-3` machines + nested `VesselAssemblyWitness`) as the only authoritative structure**, with `VesselProjection`, `VesselPhaseCertificate`, `VesselRoleSignature`, and `VesselProbeSuite` as **purely reconstructible reads**, guarded by an automated **Name-Stripping Test (`A7`)**—is a major breakthrough.
  2. **Expectations as ordinary `VESSEL-3` machines (live-verified today!):** Claude actually verified `Broken Bucket` vs. `Colander` in `VESSEL-3` using a `P177` non-taking observer + `P156` goal, and caught a crucial subtlety: a colander's expectation is a *course* (unmet at `t0`, met by `t4`), requiring a `P109`/`P171` deadline read rather than an instantaneous `G`.
  3. **`VIEW` = non-publishing `VesselProjection` (`VesselWatch` overlay):** Reuses `VesselWatch` over an unchanged body without mutating `O` lanes or distorting peer timing.
  4. **Crisp, falsifiable Stage 0 gate + realistic scope:** Pins bottlenecks `B1–B6` with real tests *before* writing new APIs, trims the starter library from ~25 to **8 certified basis frames** (testing `DELIVER` and `EXPLOSION` as true composites), and separates **certified assemblies** (this milestone) from **strong Axiom-12 crystallization** (deferred).
  5. **Concrete, immediately buildable C# API sketch:** `VesselAssemble`, `VesselProject`, `VesselPhase`, `VesselProbeGen`, `VesselRefine`, `VesselSegment`, plus a ~100-line markdown `assembly` recipe reader requiring zero grammar changes.
- **Weaknesses & blind spots (fix via Codex & Agy cherry-picks):**
  1. **Circularity risk in `VesselPhase.Certify`:** Collecting whatever transitions occurred over a probe suite and treating them as the certificate risks validating a contract from the very traces that generated it. Needs Codex's **declare-before-validate negative assertions** (e.g., initial recipient stock ≠ crossing, gate-open with `f = 0` ≠ acceptance).
  2. **No `Fuse` helper:** Handles seamed `Nest`, but fused rivals (like Fused vs. Seamed `DELIVER`) still require manual cell/landmark renumbering.
  3. **Probe ranking & de-stuttering precision:** Uses raw earliest tick for separation rather than Codex's lexicographic causal-cost ranking, and needs Codex's guard against collapsing two distinct equal-valued occurrences or masking `world:` refusals.
  4. **Segmentation correspondence risk (`VesselSegment.cs`):** Returning "all covers of phase transitions by 8 frames" can falsely lump unrelated events unless constrained by explicit participant/payload correspondence (Codex's §5 point).
  5. **Missed minor cleanup:** Doesn't include fixing the Round-3 `VesselModel.cs` `A`-join `th = 0` validation loophole.

### 1.2 Codex's Plan (`milestone_plan_codex.md`) — Sharpest Epistemic & Verification Conscience
- **Strongest ideas (steal as non-negotiable guardrails):**
  1. **Declare-before-validate certificate discipline:** Explicitly state what *cannot* count as culmination (initial stock, permission without flow, doorstep arrival without acceptance) *before* checking recorded traces, and test `delivered-then-removed` so historical occurrence stays distinct from continuing custody.
  2. **Safe de-stuttering & refusal hygiene:** Collapse unchanged *observations* only—never merge distinct event occurrences, never drop refusal/jump evidence, and never let a `VesselOutcomeTable` row with a `world:` refusal masquerade as a clean run.
  3. **Descriptive `CHAIN` vs. Prescribed `CHAIN`:** Keeps recorded chronological order strictly separate from executable word-gated sequencing (`?K:+`).
  4. **Honest `Reopen` semantics:** `Reopen` is strictly structural (and reports losses); zoom-in inspects retained recordings or replays captured inputs—never pretends to time-travel or regenerate discarded history from a coarse endpoint.
  5. **Lexicographic probe-cost ranking** (interventions → observed lanes → horizon) and **blind evaluation scored on concrete recovered distinctions & residuals** (including one deliberately unresolved pair!) rather than English word-guessing.
- **Weaknesses & blind spots (why NOT to pick Codex as the primary coding backbone):**
  1. **Too underspecified at the C# API level:** Its §3 type table (`FrameSite`, `FrameTemplate`, `FrameAssembly`, `PhaseNucleus`) is conceptual prose rather than concrete signatures, making implementation ambiguity much higher than Claude's ready-to-code API.
  2. **Over-minimal fixture set for Stage 3/4 segmentation:** Stopping at 4 narrow fixtures (`delivery`, `retention`, `support`, `episode_pairs`) is great for a proof of concept, but too small to truly stress-test multi-frame eclipsing, overlapping covers, and all 3 degeneracy classes at scale.

### 1.3 Antigravity's Plan (`milestone_plan_agy.md`) — Candid Self-Critique
- **Strongest ideas (keep these 3):**
  1. **`Broken Bucket` vs. `Colander`** — unanimously validated by both peers as the cleanest test of default expectations vs. live deviations.
  2. **Explicit `Fuse(machineA, machineB, portMap)` utility** (removing manual renumbering for fused vs. seamed comparisons) + **Round-3 `VesselModel.cs` `A`-join `th = 0` fix**.
  3. **Cross-facet Dot Object copredication test (`Box of Fragile Eggs`)** alongside uncoupled `Sitting on a Box`—explicitly verifying that interior containment stays unaffected unless a cross-facet rupture coupling is authored.
- **Real weaknesses & mistakes caught by peers (cut/correct honestly):**
  1. **Axiom 1 / §9.1 violation in my C# records:** My monolithic `VesselFrame` record (holding `Slots`, `Exports`, `Phase`, `Certificate`, `Subparts`, `DisplayLens`) and `VesselNounSpec`/`VesselInstance` wrappers drifted right into the "wrapper objects holding canonical meaning" anti-pattern. Claude's `VesselAssembly` + expectation-machine + reconstructible-read split is strictly superior.
  2. **Wrong `VESSEL-3` phase-glyph table:** Hardcoding `-0` = forward culmination and `+0` = reversal was **factually wrong** for `VESSEL-3`—Claude's verified countdown fuse hits `0` from above and reads `+0` at forward culmination! At-mark must be `{-0,+0}` over the full sign algebra.
  3. **Flawed `VIEW` mechanism:** Putting `Exports` + `OrientDelta` (`M -` reflection) on `VesselFrame` risked changing operational semantics (Codex) and peer timing (Claude). Non-publishing `VesselWatch`/`VesselProjection` overlays are strictly cleaner.
  4. **Over-ambitious frame count (`15–20` frames):** Trying to certify 15–20 frames in one milestone invites boilerplate; Claude's **8 certified basis frames + composite benchmarks** is far sharper.
  5. **Conflated certified assemblies with strong Axiom-12 crystallization:** Adopting Codex & Claude's separation keeps our claims honest.

---

## 2. Resolving the Key Architectural Forks

| Architectural Fork | Firm Recommendation | Rationale |
| --- | --- | --- |
| **1. Flat `VESSEL-3` + witness vs. `VESSEL-4` syntax** | **Flat compiled `VESSEL-3` + nested `VesselAssemblyWitness` + lightweight markdown `assembly` recipe block (`place` / `bind`). Zero `VESSEL-3` grammar changes.** | Preserves 100% of `RelabelCheck`, `ReorientCheck`, and the 210-block library. Only revisit `VESSEL-4` syntax if Stage 1 test `A4` proves edit-consistency over flat witnesses breaks down. |
| **2. C# record shape for Frame / Noun / Expectation** | **Adopt Claude's Structure-vs-Read split + Name-Stripping Test (`A7`).** Authoritative structure = `VesselAssembly` + ordinary `VESSEL-3` **Expectation Machines** (`P177` reader + `P156`/`P109`/`P171` goals). Everything else (`VesselProjection`, `VesselPhaseCertificate`, `VesselRoleSignature`, `VesselProbeSuite`) is a reconstructible read. | Strictly obeys `GojoSystemPrompt.md` Axiom 1 & §9.1. No parallel semantic object graph, no English role enums, no boolean `IsBroken` flags. |
| **3. `VIEW` (`Perspective_on`) mechanism** | **Non-publishing `VesselProjection` (`VesselWatch` overlays) over one unchanged body.** Never mutate `O` lanes or apply `M -` reflection merely to switch viewpoint. | Preserves exact execution and peer timing; `Send / Deliver / Receive` become zero-perturbation projections over one shared run. |
| **4. Probe generation vs. curated probes** | **Claude's deterministic linear-budget `VesselProbeGen` (with relevance pruning) + Codex's lexicographic cost ranking (interventions → lanes → horizon) + separately counted hand-authored contrast probes.** | Prevents FrameNet-style probe bloat while allowing explicit user-chosen contrasts (like arrival vs. acceptance) to stay visible and auditable. |
| **5. Soundness checking, de-stuttering & zoom** | **Declare-before-validate negative contracts (Codex) + whole-sign-algebra `{-0,+0}` phase reads anchored on persistent affected roles (Claude) + safe de-stuttering (Codex) + mandatory re-certification on `NEST`/`CHAIN` + 5 zoom triggers using retained recordings/replay (never time-travel `Reopen`).** | Makes temporal compression genuinely honest: never validates a law solely from the traces that generated it, never masks races or `world:` refusals, and never pretends a coarse shortcut runs the future. |
| **6. Scope boundary for THIS milestone** | **IN:** `VesselAssembly` (`Place`, `Nest`, `Reopen`, `Fuse`), `VesselProject` (`Compare(timing)`), `VesselPhase` (certificates + zoom triggers), `VesselProbeGen`, `VesselRoles`, `VesselRefine`, multi-machine `VesselPartialIndex`, Expectation Machines (`Broken Bucket/Colander`, `Leaves`, `Box`), body-relative atom marks (`L n<i> n<body>`), reader/taker field split, **8 certified basis frames** + composites (`DELIVER`, `EXPLOSION`, `SIT-ON`), `VesselSegment` (competing covers + eclipsing), Degeneracy suite, and `A`-join `{1,2}` threshold fix.<br>**DEFERRED:** `VESSEL-4` grammar, Axiom-12 strong crystallization, tick-free coarse execution engine, mobile containment, typed shared-capacity stock, spatial geometry/gravity, unit identity, social legitimacy/obligations, and `Gojo.Encoding/Core` promotion. | High-leverage, honest, and fully achievable without faking missing physics or bloating the substrate. |

---

## 3. Recommended Unified Path Forward

### Recommended Base Plan
**Adopt `Claude's Plan` as the engineering & structural backbone**, hardened with **Codex's epistemic/validation discipline** and **three surgical additions from Antigravity**.

Claude's plan is the only one that (a) strictly respects Gojo Axiom 1 & §9.1 through the Structure-vs-Read split and Name-Stripping Test, (b) already live-verified the trickiest specimens (`DELIVER` carrier `?` drop, `Broken Bucket` vs. `Colander` expectation machine, `EXPLOSION`, `Sturdy vs. Flimsy Box`), and (c) provides concrete, zero-float C# APIs and falsifiable test IDs right out of the box.

### Exact Cherry-Picks to Fold In
1. **(From Codex) Declare-before-validate certificate rules:** Every certificate test declares explicit negative/forbidden conditions up front (initial recipient stock ≠ crossing; gate-open without flow ≠ acceptance; historical occurrence survives post-receipt removal).
2. **(From Codex) Safe de-stuttering & refusal hygiene:** De-stutter unchanged observations only; never merge two distinct event occurrences, never hide `world:` refusals inside passing `VesselOutcomeTable` rows, and keep edit/stitch refusals distinct from physical `b > 0` refusals.
3. **(From Codex) Descriptive vs. Prescribed `CHAIN`:** Keep observed chronological order strictly separate from executable word-gated sequencing (`?K:+`).
4. **(From Codex) Lexicographic probe-cost ranking:** Rank separating probes by *(interventions → observed lanes → horizon)* rather than raw earliest differing tick.
5. **(From Codex) Honest zoom/replay semantics:** Use `Reopen` strictly for structural correspondence & loss reporting; zoom-in inspects retained recordings or replays captured inputs, never claiming live time-travel.
6. **(From Codex) Distinction-based blind evaluation:** In Stage 4's blind check, score peers on recovered concrete distinctions and residuals (including one deliberately unresolved pair), not English vocabulary matching.
7. **(From Antigravity) `VesselAssemble.Fuse(...)` helper:** Automate cell/pipe/landmark/goal/join renumbering when building fused rivals (e.g., Fused vs. Seamed `DELIVER`) so manual reindexing never creeps back in.
8. **(From Antigravity) `VesselModel.cs` `A`-join threshold fix:** Reject invalid `A` join thresholds outside `{1, 2}` as data refusals in Stage 0.
9. **(From Antigravity) Coupled vs. uncoupled Dot Object test (`Box of Fragile Eggs`):** Keep Claude's uncoupled box containment invariance test AND add one explicitly coupled facet-rupture test showing copredication works only when physically wired.

### Exact Things to Cut or Defer
- **Cut:** Monolithic `VesselFrame` / `VesselNounSpec` / `VesselInstance` wrapper records as canonical state (from Agy); fixed `-0`/`+0` phase glyphs (from Agy); `M -` reflection inside `VIEW` (from Agy); `15–20` frame target (from Agy); typicality weights (from Claude Inquiry 2); non-runnable standing frames (from Codex Inquiry 3).
- **Defer (next milestone):** `VESSEL-4` syntax, strong Axiom-12 crystallization, tick-free coarse execution shortcut, mobile containment, multi-kind shared-capacity stock, spatial geometry/gravity, unit identity, social legitimacy/agent ontology, and promotion to `Gojo.Encoding/Core`.

---

## 4. Proposed Final Stage-by-Stage Execution Order

Every stage ends with `dotnet test Gojo.slnx` green (zero floats, zero `System.Math`, zero warnings), full `VesselVerifier` invariance checks (`RelabelCheck`, `ReorientCheck`), and a short findings note in `NextRound/`.

### **Stage 0 — Proof-of-Concept & Bottleneck Falsification Gate *(No Layer-2 APIs Yet)***
- **Build:** `NextRound/layer2_specimens_stage0.md` (verified Fused & Seamed `DELIVER`, Arrival vs. Acceptance with `P188`, post-receipt withdrawal, `EXPLOSION` ×3, `Sturdy/Flimsy Box`, `Intact/Broken Bucket + Colander` expectation machines, `Seasonal Leaf`) + `VesselLayer2BaselineTests.cs` + `VesselModel.cs` `A`-join `{1, 2}` threshold guard.
- **Gate (Go/No-Go):** Pin every claimed bottleneck (`B1–B6`) with a real failing/limited test today (e.g., `VesselCompare` returning `Incomparable` on Fused vs. Seamed `DELIVER`, carrier `L @1 → ?` after handoff, identical body / diverging expectation traces on Broken Bucket vs. Colander). Any bottleneck that turns out not to be real is **struck from Stages 1–4 immediately**.

### **Stage 1 — Composable Assemblies (`Place`, `Nest`, `Fuse`, `Reopen`) & Name-Stripping Discipline**
- **Build:** `VesselAssembly.cs` (`VesselAssembly`, `VesselAssemblyWitness`, `Place`, `Nest`, `Fuse`, `Reopen`, `OpenSlots`, `Face`) + lightweight markdown `assembly` block reader (`place` / `bind`) + `VesselAssemblyTests.cs`.
- **Gate:** Passes `A1–A8` — operadic associativity (`Nest(Nest(a,b),c)` == `Nest(a,Nest(b,c))`), required timing *inequality* between Seamed and Fused `DELIVER`, cross-level one-taker refusal, edit-consistency (`A4`), exact `Reopen` loss reporting, and **Name-Stripping Test (`A7`: randomizing every lens string changes zero results)**. *(If `A4` cannot be kept sound via refusal, stop and open the `VESSEL-4` syntax question with evidence.)*

### **Stage 2 — Role-Lane Projections, Declared-Contract Phase Certificates & `DELIVER` End-to-End**
- **Build:** `VesselProject.cs` (`VesselProjection` via non-publishing `VesselWatch`, cross-topology `Compare(timing)`), `VesselPhase.cs` (safe de-stuttering, declared negative-contract `Certify` & `Check`, 5 zoom triggers), `VesselPhaseTests.cs`.
- **Gate (`DELIVER` Suite `D1–D7`):** Fused ≡ Seamed with `timing: false` and splits at culmination with `timing: true`; `Send / Deliver / Receive` as 3 non-publishing `VIEW` projections over one body; Arrival vs. Acceptance identical on location lane and split on receipt lane; carrier-anchored phase rejected (`?` after handoff); `delivered-then-removed` preserves historical occurrence while ending custody; `CHAIN(DELIVER, STORE)` re-certified (both descriptive & prescribed forms); all 4 unknowns stay strictly distinct; `world:` refusals never masked.

### **Stage 3 — Structural Probe Generator, Role Signatures, Expectation Machines & `REFINE`**
- **Build:** `VesselProbeGen.cs` (linear budget + relevance filter + Codex lexicographic cost ranking), `VesselRoles.cs` (`VesselRoleSignature` + leave-open `IsCore` test), `VesselRefine.cs`, multi-machine `VesselPartialIndex` lift, and `NextRound/layer2_expectations.md` (retention, drainage course with `P109`/`P171` deadline, body-relative support `L n<i> n<body>`, natural seasonal cycle, acceptance).
- **Gate (`P1–P3`, `E1–E3`, `R1–R2`):** Generated probes alone separate `EXPLOSION` (*spark / last straw / fuse*) without hand-patching (or honestly document the missing perturbation kind); `Broken Bucket` vs. `Colander` separates by expectation & derivation under name-stripping; `Sturdy/Flimsy Box` + coupled `Box of Fragile Eggs` validates probe-based coercion & copredication without reclassifying `Box`; `Leaves` passes cyclic `NaturalCourse` (on-course / early-torn / evergreen); `DELIVER` role signatures and `REFINE` behavioral subtyping pass mechanically.

### **Stage 4 — 8 Certified Basis Frames, Idea Segmentation, Degenerate Phrases & `VESSEL-4` Gate**
- **Build:** `NextRound/layer2_frames.md` (**8 certified basis frames**: `MOVE-ALONG`, `HAND-OVER`, `CONTAIN`, `SUPPORT [stand-in]`, `BREAK`, `CAUSE/LET`, `PURSUE`, `TELL` — with `DELIVER`, `EXPLOSION`, and `SIT-ON` as composites), `VesselSegment.cs` (returning **all valid overlapping covers** constrained by payload/role correspondence, question-relative eclipsing, and zoom-on-obstacle), `VesselDegeneracyTests.cs`, and a short **`vessel4_decision.md`** gate memo.
- **Gate (`S1–S2`, `G1`, Blind `B1`):** Five 3–6 frame authored scenes covered cleanly with eclipsing (e.g., `PURSUE` eclipses its route when unblocked and exposes the obstacle sub-episode on mid-horizon `cut`); all 4 degeneracy classes (`VIEW`, `mechanistic`, `timing`, `build-order`) classified accurately with cheapest separating probe; **blind paired trials** scored on concrete recovered distinctions & residuals (keeping ≥ 1 deliberately unresolved pair) with all display names stripped; explicit Go/No-Go decision on whether `VESSEL-4` syntax or substrate extensions (mobile containment, typed stock) are warranted next.
