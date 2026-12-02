# Unified Next-Milestone Plan: Layer-2 Certified Assemblies & Expectations Over `VESSEL-3`

*Synthesized from 2-phase planning & cross-review across **Codex**, **Claude**, and **Antigravity** (2026-12-02).*

- **Phase 1 Plans:** [`milestone_plan_codex.md`](milestone_plan_codex.md) · [`milestone_plan_claude.md`](milestone_plan_claude.md) · [`milestone_plan_agy.md`](milestone_plan_agy.md)
- **Phase 2 Cross-Reviews:** [`milestone_review_codex.md`](milestone_review_codex.md) · [`milestone_review_claude.md`](milestone_review_claude.md) · [`milestone_review_agy.md`](milestone_review_agy.md)

---

## 1. Three-Way Consensus Architecture

Every model converged on the same clean division of labor—**zero new `VESSEL-3` grammar, zero floats / `System.Math`, zero English-tag magic inside the runtime**:

1. **Authoritative Structure = Flat Compiled `VESSEL-3` + Nested Witness (Claude's Backbone, Axiom-1 Compliant):**
   - **No god-objects:** No `VesselFrame`, `VesselNounSpec`, `VesselInstance`, `DisplayLens`, or `ExpectationKind` enums holding canonical meaning.
   - The **only authoritative structures** are:
     - **`VesselAssembly`** = flat compiled `VESSEL-3` machines + nested `VesselAssemblyWitness` (`Parts` offset ranges, inner witnesses, and `VesselStitchWitness` seams), and
     - **Expectation Machines** = ordinary non-taking `VESSEL-3` observer machines (`P177`/`P184` + `P156`/`P157` + `P109`/`P171` for courses).
   - Everything else (`VesselProjection`, `PhaseContract` check results, `VesselPhaseCertificate`, `VesselRoleSignature`, `VesselProbeSuite`, segmentation covers) is a **computed, reconstructible read** over structure.
   - **CI Enforcement — The Name-Stripping Test:** Random-token every human display/assumption string; every verdict, trace, and separation must remain byte-identical apart from those tokens.
2. **Epistemic Discipline, Phase Anchoring & Scope (Codex's Overrides — Unanimous 3–0):**
   - **Contract-first certificates (non-circular):** Declare the expected projection, allowed transitions, and explicit negative conditions *before* checking recorded traces (`initial recipient stock ≠ crossing`, `gate-open with f = 0 ≠ acceptance`). Never learn a law from traces and call passing it "sound." No bare `Sound: bool`—always bind certificates to recipe/binding/probe revision and explicit scope (*"not split within budget"*).
   - **Two-lane phase anchoring:** Separate **occurrence** (accepted crossing via `t` passage odometer `P196` on the handoff pipe) from **continuing consequence** (recipient custody `n`), plus optional outcome/tension lanes. *Delivered-then-removed* preserves historical occurrence while ending custody. Never anchor phase on a transient conduit (carrier's `L @1` drops to `?` after handoff). Use full ODV sign algebra (`{-0,+0}` for at-mark, never fixed glyphs).
   - **Safe de-stuttering & refusal hygiene:** Collapse unchanged *observations* on untimed reads only—never merge distinct event occurrences, never erase timing on deadline contracts, and never let a `world:` refusal masquerade as a clean branch. Keep the **four unknowns** strictly distinct (unmentioned, unselected/formal slot, refused stitch/edit, and runtime `?`/unread).
   - **`VIEW` = Non-publishing `VesselWatch` projections** over one unchanged body (never mutate `O` lanes or apply `M -` reflection just to switch viewpoint).
   - **Descriptive vs. Prescribed `CHAIN`:** Keep witnessed chronological precedence separate from executable word-gated sequencing (`?K:+`).
   - **Re-certify every composite:** Never inherit certificates across `NEST` or `CHAIN` without checking (treat read-only preservation rules as tested hypotheses, not axioms).
   - **Honest Zoom & `Reopen`:** `Reopen` is strictly structural (and reports losses); zoom inspects retained recordings or replays captured inputs—never pretends to time-travel. Six zoom triggers: undecided coarse join, marginal fit (`mark ±1`), contention/one-taker refusal, mid-episode perturbation, explicit timing/quantity query, or competing candidate bindings disagree.
   - **Certified Assembly ≠ Axiom-12 Crystallization:** This milestone builds *certified assemblies* with retained witnesses; true standalone crystallization (forgetting construction and owning a new tick) stays explicitly deferred.
3. **Cross-Topology Plumbing & Contrasts (Antigravity's Additions — Unanimous 3–0):**
   - **Role-aligned multi-candidate evaluation (`EvaluateCandidates`):** Lower shared logical probes onto structurally different rival realizations (e.g., local vs. seamed `DELIVER`, `P099` vs. `P100` vs. `P106` release triad) and project both recordings onto aligned typed lanes before comparing.
   - **Stutter-aware projected comparison** preserving `HadJump` and refusal evidence.
   - **Two additional probe perturbations** (*withdraw driver mid-run* and *second foreign taker*) + **cyclic / atelic / aborted** phase support.
   - **Contrasts:** *Broken bucket vs. Colander* (identical leaky body, opposite passive expectation machine), *Sturdy vs. Flimsy box* (plus *Box of Fragile Eggs* stretch), and the final **`vessel4_decision.md`** Go/No-Go memo.

---

## 2. What Is NOT Expressible Today vs. What This Milestone Unlocks

| Gap Today (`Gojo.EncodingC/Vessel/`) | Unlocked by This Milestone |
|---|---|
| `VesselStitch` uses flat absolute indices; nesting composites requires manual renumbering; no outer boundary exposure. | `Place` / `Nest` offset-remapping assemblies with nested `VesselAssemblyWitness` and explicit boundary projections. |
| `VesselCompare` returns `Incomparable` whenever machine count or port arity differ; `VesselOutcomeTable` forces one shared `baseProgram`. | Role-aligned `VesselProjection` + `EvaluateCandidates` + `Compare(timing)` comparing local vs. seamed deliveries and rival release mechanisms cleanly. |
| No phase reading, occurrence vs. custody separation, or non-circular contract checking. | Two-lane occurrence/consequent phase projection, safe de-stuttering, and contract-first `PhaseContract` certificates with explicit negative checks. |
| Live physics only—no repeatable convention separating *defective bucket* from *intentional colander* or *contextual reuse (`sitting on a box`)* from reclassification. | Passive non-taking **Expectation Machines** (`P177`/`P184` + `P156` + `P109`/`P171` course deadlines) + body-relative atom-mark support (`L n<i> n<body>`) + probe-based slot acceptance. |
| Probes are hand-written with raw positional indices; separation picks earliest index rather than cheapest causal test. | Hard-capped (≤ 12 cases, ≤ 24 ticks) structural probe suite with **lexicographic ranking** (interventions → observations → horizon), keeping hand probes counted separately. |
| No executable eclipsing/segmentation covers or systematic degeneracy classification. | Multi-frame authored scenes with overlapping covers, question-relative eclipsing, and paired blind trials scored on concrete recovered distinctions. |

**Explicitly Out of Scope (Still Deferred Honestly After This Milestone):**
- `VESSEL-4` nested text grammar, markdown `assembly` recipe syntax (C# builders first unless authoring friction proves it needed), automatic `Fuse`, tick-skipping coarse execution engine, Axiom-12 forgetting crystallization, and promotion to `Gojo.Encoding/Core`.
- Physical/social substrate gaps: mobile/nested containment (*moving a bucket with its contents*), heterogeneous typed stock sharing one capacity, 3D geometry/gravity/contact (`SUPPORT` remains an explicitly labeled load/strength stand-in), multi-parcel unit identity, persistent cross-frame agents, and social legitimacy (*theft*, *promises*).
- Arbitrary 15–20 frame library quotas, arbitrary ≥ 80% blind merge gates, and re-implementing the already-landed `A`-join `{1, 2}` parser guard.

---

## 3. Unified 4-Stage Execution Plan

Every stage ends with: `dotnet test Gojo.slnx` green (zero floats, zero `System.Math`, zero warnings in `Vessel/`), `VesselVerifier` invariance checks (`RelabelCheck`, `ReorientCheck`), **Name-Stripping Test** green, and a short findings note in `NextRound/`.

### Stage 0 — Proof-of-Concept & Bottleneck Falsification Gate *(DELIVER First)*
- **Build:**
  - Verified fixtures: local & seamed `DELIVER`, `P188` acceptance variant, arrival-without-acceptance, prefilled-recipient-without-transfer, received-then-removed, second-taker refusal.
  - Minimal plumbing: `Combine`/`Place` (offset-remapping composition), `VesselProjection` (non-publishing `VesselWatch` overlay) + stutter-aware `Compare(timing)`, `EvaluateCandidates` across rival layouts, and a minimal contract-first `PhaseContract` checker.
- **Pass/Stop Gate (`G1–G6`):**
  1. Arrival-only never counts as acceptance (withheld grant = identical location lane, divergent acceptance lane).
  2. Occurrence lane (`t` passage) survives post-receipt withdrawal; consequent custody lane (`n`) does not.
  3. Local vs. seamed `DELIVER` are identical untimed and **must diverge** when `timing: true`.
  4. Second taker (including across aliases/combined worlds) is refused without mutating inputs.
  5. All four kinds of unknown remain strictly distinct; `world:` refusals never masquerade as success.
  6. Name-stripping test passes byte-for-byte.
  *(If any fails, fix the fixture or narrow the claim before adding higher APIs.)*

### Stage 1 — Composable Assemblies & Core Operators
- **Build:**
  - `VesselAssembly` + nested `VesselAssemblyWitness` (`Place`, `Nest`, `Reopen`, `OpenSlots`, selected boundary exposure).
  - Core operators: `NEST` (re-certify), descriptive vs. prescribed `CHAIN`, `VIEW` (non-publishing watches), `OBSERVE` (reader-only proven by taker check), `DRIVE` (ordinary bound gate).
  - Parent reuse fixture: `receive_then_store` (reusing `DELIVER` inside a parent assembly).
- **Pass/Stop Gate:**
  - Associativity of `Nest` under aligned watches; deliberate extra word hop diverges under timing; `Reopen` reports structural/live-state losses honestly; edits that mutate a seamed publication refuse or invalidate dependent contracts (never silently drift).
  - Test certificate-preservation hypotheses (`VIEW`, `OBSERVE`, read-only `CHAIN`) empirically—adopt only what passes.

### Stage 2 — Passive Expectation Machines, Defaults, Contextual Reuse & `REFINE`
- **Build:**
  - Executable expectation-machine library (pure `VESSEL-3` observers): retention, drainage course (`P109`/`P171` deadline), body-relative support (`L n<i> n<body>`), acceptance.
  - `REFINE` contract check (child passes parent contract over mapped lanes; adding a leak fails retention with first violating step).
  - Flagship fixtures:
    1. **Intact Bucket / Broken Bucket / Colander** (identical leaky body trace, opposite expectation verdict, provenance via derivation).
    2. **Sturdy vs. Flimsy Box under `SIT-ON`** (dormant identical, split under load probe with rupture witness, box's containment expectation untouched).
    3. *(Stretch)* **Seasonal Leaf** (cyclic natural course: winter drop = on course, summer tear = deviation) and **Box of Fragile Eggs** (explicit cross-facet rupture coupling).
- **Pass/Stop Gate:** All expectations run purely inside `VESSEL-3` with zero host ontology; name-stripping leaves every verdict untouched.

### Stage 3 — Bounded Probe Generator, Degeneracy, Selective Segmentation & `VESSEL-4` Gate Memo
- **Build:**
  - Structural probe generator (fixed perturbation vocabulary + *withdraw driver mid-run* + *second foreign taker*, hard-capped ≤ 12 kept cases / ≤ 24 ticks, **lexicographic ranking**: interventions → observations → horizon; hand contrast probes counted separately).
  - **Release Triad (`P099` Last Straw / `P100` Spark / `P106` Fuse):** identical coarse consequent; test whether generated probes separate every pair without hand-patching (recording any missing perturbation kind honestly).
  - **Goal-Pursuit With Obstacle & Revision:** mid-horizon `cut` exposes the obstacle sub-episode; abandonment vs. failure stay distinct.
  - **Selective Segmentation & Blind Paired Trials:** 3–5 composed scenes returning bounded overlapping covers with unexplained residuals; completion eclipses transit when no queried evidence is lost, while timing/blocked queries reopen the right seam; ≥ 4 blind paired trials (names hidden, keeping ≥ 1 deliberately unresolved pair) scored on recovered concrete distinctions & residuals (reported empirically, no arbitrary percentage gate).
  - **Final Deliverable:** `NextRound/vessel4_decision.md` — evidence-backed Go/No-Go decision on `VESSEL-4` syntax, Axiom-12 crystallization, substrate extensions, and `Gojo.Encoding/Core` promotion.

---

## 4. Milestone Exit Criterion
The milestone succeeds iff:
1. A parent assembly reuses a certified `DELIVER` boundary,
2. Reads a legitimate coarse result without counting ticks,
3. Drills into the exact acceptance seam when challenged,
4. The same machinery preserves one live noun's failed default (*broken bucket*) and valid alternative use (*sitting on a box*) without reclassification, and
5. Paired experiments demonstrate both genuine coarse collapse and its separating probe.

If any of these fails, retain the verified witness fixtures and **decline** to add `VESSEL-4` syntax, a broader ontology, or a coarse scheduler.
