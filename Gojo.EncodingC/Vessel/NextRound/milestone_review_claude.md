# Phase 2 Cross-Review: Choosing the Layer-2 Milestone Path

**Author:** Claude.

**Inputs:**
- `milestone_plan_review_prompt.md`
- All three Phase 1 plans: `milestone_plan_codex.md`, `milestone_plan_claude.md`, `milestone_plan_agy.md`
- The runtime facts established in Phase 1, rechecked against `VesselStitch.cs`, `VesselCompare.cs`, `VesselOutcomeTable.cs` and `VesselPartialIndex.cs`

**The verdict in one paragraph.** The three plans agree on more than they disagree:
- flat compiled VESSEL-3 with no grammar change;
- `DELIVER` with arrival versus acceptance as the first proof;
- broken bucket versus colander for defaults;
- re-certify composites rather than inherit certificates;
- the same five zoom triggers.

They differ in three places: **what kind of C# object a "frame" is**, **how a certificate gets its allowed transitions**, and **how big the milestone is**. Each plan wins one of these:

| Plan | What it wins | What it adds |
|---|---|---|
| **Codex** | the certificate question: declare the contract first, then check it | the leanest honest scope |
| **Antigravity** | the plumbing question | the cleanest Stage 0: multi-candidate evaluation, observation-collapsing comparison, index-remapping composition |
| **Claude** (mine) | the representation question | expectations as VESSEL machines, VIEW as watches, and the name-stripping test; the most complete Axiom-1-faithful architecture and test matrix |

I recommend Claude's plan as the **structural backbone**. Codex's epistemic contract **overrides it where they conflict**, and its scope sets the size. Antigravity's Stage-0 plumbing goes first.

---

## 1. Plan-by-plan critique

### 1.1 Codex: "a frame that can be reused without pretending it has run"

**Strongest ideas:**
1. **Declare the expected projection first.** Codex writes: *"Do not infer both the law and its validation from the same traces."*
   - This is the most important correction in the whole round, and it lands on **my** plan.
   - My `VesselPhase.Certify` collected observed transitions over a probe suite and then used them to judge runs. That is circular: a run cannot violate a law that was learned from runs like it.
   - The fix is that the allowed transitions are authored as a contract on a declared projection. Observed transitions are only a *discovery report*.
2. **Occurrence is separate from continuing consequence.** Codex defines the occurrence witness as *an accepted crossing on a designated pipe* plus corroborating balance. "Delivered" stays true after the parcel is removed; custody does not.
   - This is better than my phase anchor. I anchored the nucleus on the recipient's count `n`, which is a *custody* read and stops being true on removal.
   - The right design uses **two lanes**: an occurrence lane (a `t` passage odometer, P196, on the handoff pipe) and a consequent lane (the recipient's `n`).
3. **CHAIN has two readings.** A *descriptive* chain records witnessed order. A *prescribed* chain wires a completion word to a downstream gate. Neither implies the other. All three of us blurred this; Codex is right.
4. **Probe discipline.**
   - Each promised result gets one positive and one adjacent negative.
   - Hard cap: ≤ 12 cases and ≤ 24 ticks per fixture.
   - Ranking is lexicographic: interventions, then observations, then horizon.
   - "Earliest differing tick is not the cheapest probe" is a real fault in `VesselOutcomeTable.Separate`, which returns the first lane in index order.
5. **"`Reopen` is never time travel."** Zoom means *replay the compiled recipe from known inputs*, or say it cannot. That is honest.
6. **The exit criterion is crisp**, and failure means "keep the fixtures, decline new syntax".

**Sharpest gaps:**
- **Too many host types, and expectations live in the host.** The plan proposes `FrameSite`, `FrameTemplate`, `FrameAssembly`, `PhaseNucleus`, `PhaseCertificate`, `CrystallizedFrame`, `ExpectationProbe`, `NounRecord` and `FrameProbe`.
  - `ExpectationProbe` holds an "expected structural relation" that host code compares against actual behaviour.
  - That collides with canonical prompt §5.4: *"A result only reported to a caller cannot steer anything."*
  - An expectation that is a VESSEL observer machine with a goal can be read *and wired to* by other structure. A host-side expected/actual pair cannot.
- **`NounRecord` carries "origin or intended role if known".** That field is a side table unless the origin is itself a recorded derivation.
- **No probe generator worth the name.** Mechanical generation is mentioned, but Codex does not commit to it as a milestone deliverable. The FrameNet-bloat risk is managed only by keeping the milestone small.
- **Little runnable evidence.** It has no verified specimens, so its claims about what is expressible today rest on reading the source, not on runs.

**Take:** items 1–6 above. **Leave:** the type zoo, host-side expectations, and the "origin or intended role" field.

### 1.2 Claude (my own plan)

**Strongest ideas:**
1. **An Axiom-1 / §9.1 audit of the frame record itself.** Defaults and lenses cannot be record fields. The plan says only the assembly plus its witness is authoritative, and everything else is a read that can be recomputed.
2. **Expectation machines, verified on today's runtime with no new code.** The broken bucket and the colander have **identical** body traces. The bucket's expectation goal goes unmet (`G0 = +`, the unmet count `r0` grows 1 to 5). The colander's is met from t4.
   - The same run also exposed the "course, not instant" subtlety: the colander is unmet at t0, so expectations about a course need a P109/P171 deadline.
3. **VIEW is a set of non-publishing `VesselWatch` overlays, not `M -` and not edited `O` lines.** Codex agrees independently. Antigravity's `OrientDelta` is wrong for the reason Codex gives: reflection changes how the body operates.
4. **Required-inequality tests.**
   - Seamed versus fused delivery *must* diverge with timing.
   - A received-then-removed run *must* violate an absorbing-consequent claim.
   - The four kinds of unknown *must* stay distinct.
5. **The name-stripping test.** Random-token every lens string and expect byte-identical results. This makes Axiom 1 checkable in CI.
6. **Stage 0 as a falsification gate** that can delete planned work.

**Sharpest gaps, stated candidly:**
- **Certificate circularity.** Covered above; Codex is right and I was wrong.
- **The phase anchor is a custody read.** Fixed by Codex's occurrence and consequent split.
- **I under-specified the single-base limit of `VesselOutcomeTable`.**
  - I diagnosed that `VesselCompare` is *Incomparable* across machine counts (B3), and proposed projection comparison.
  - I did not name the cleaner fix Antigravity found: `Evaluate` takes **one** `baseProgram`, so rival topologies cannot share a probe suite at all.
  - `EvaluateCandidates` over role-aligned projections is the right primitive.
- **Too large.** Five stages, about 6–7 weeks, an 8-frame certified library, and a segmentation engine. That is about twice what is needed to prove the layer.
- **The probe budget formula** (`4·slots + 2·pipes + marks + spares`) is principled but loose. Codex's flat cap is easier to hold people to.
- **The markdown `assembly` recipe block.** It is a second authoring format before any authoring friction has been measured. Defer it.

**Take:** the representation, decisions 1, 4 and 5, the test matrix, and name-stripping. **Fix:** certificates, anchor, and scope.

### 1.3 Antigravity

**Strongest ideas:**
1. **The best Stage 0. Fix the plumbing before writing any Layer-2 type:**
   - `EvaluateCandidates`: rival topologies under one probe suite;
   - stutter-collapsed comparison that keeps jump and refusal evidence;
   - `Combine`: index-remapping composition of already-stitched worlds.

   Each maps to a real code ceiling.
2. **A concrete probe vocabulary per slot:** leave open, empty, blocked target, overload, *withdraw driver mid-run*, *second foreign taker*.
   - The last two are missing from mine and are the right probes for revocable versus irreversible (P087 versus P088/P094) and for the one-taker law.
3. **"Box of eggs" cross-facet coupling** is a real copredication test. It is the right *stretch* goal.
4. **The `VESSEL-4` go/no-go memo** as the milestone's final deliverable: syntax is decided by evidence.
5. **A candid self-correction:** the nucleus must allow cyclic, atelic and aborted transitions, not a hard-coded `- → -0 → +`.

**Sharpest gaps:**
- **The heaviest host object graph of the three:** `VesselFrame` (Body, Slots, Exports, Subparts, Certificate, `DisplayLens`), `VesselNounSpec`, `VesselInstance`, and `VesselExpectationKind {Telic, NaturalCourse, Norm}`.
  - That enum is a taxonomy as canonical meaning, which §9.1 forbids.
  - `VesselPhaseCertificate.Sound: bool` collapses scoped evidence into a flag.
- **Certificates inherited without testing.** "VIEW and OBSERVE preserve certificates automatically; CHAIN across a read-only seam preserves soundness."
  - These are plausible, but they are asserted, not tested.
  - A read-only word seam still adds a tick of latency, so any timing-sensitive contract changes.
  - Each should be a *tested hypothesis*.
- **Factual slip.** It says fused versus seamed `DELIVER` "Diverges" and is "1-tick versus 3-tick".
  - With different machine counts, `VesselCompare` returns **Incomparable**, not Diverges.
  - The real latencies differ by seam hops, not by 1 versus 3.
  - This is minor, but it shows a lack of runs behind the claim.
- **Over-scoped and over-claimed.**
  - A 15–20 frame library plus a segmentation engine plus a blind check with **≥ 80%** recovery. That threshold has no stated basis and is set as pass/fail.
  - "Zero special-case rules" and "copredication for free" persist from Inquiry 3.
- **The A-join threshold bug fix.** It may be real, but it is unrelated to this milestone. It should land separately if confirmed, not in Stage 0.

**Take:** Stage-0 plumbing, the two missing probe kinds, the box-of-eggs stretch, the go/no-go memo, and cyclic/aborted phases. **Leave:** `VesselFrame` / `NounSpec` / `Instance` / `ExpectationKind`, automatic certificate preservation, `M -` views, 15–20 frames, and the 80% gate.

---

## 2. Resolving the architectural forks

| # | Fork | Positions | **Resolution** |
|---|---|---|---|
| F1 | Flat VESSEL-3 + correspondence versus new syntax | all three: flat, no grammar change | **Flat + nested witness.** Composition helpers remap indices (`Combine` / `Place`), keep the `VesselStitchWitness` per level, and add no text grammar. A recipe format is authored in C# builders first (Codex). A markdown recipe block only if Stage 1 measures authoring friction. `Fuse` (merging machines, which changes timing) is a separate, explicitly timing-changing operation tested against the seamed form, not a convenience. |
| F2 | C# shape of Frame / Noun / Expectation | Codex: many reference types; Claude: assembly + reads only; Agy: `VesselFrame` / `NounSpec` / `Instance` record graph | **Claude's rule with Codex's vocabulary.** Authoritative: `Assembly` (flat machines + nested witness). Declared by an author: `Projection` (lane refs) and `PhaseContract` (allowed transitions + occurrence/consequent lanes). Evidence: `Certificate`, bound to the recipe revision and scope (Codex), never a bare `Sound` bool. **Expectations are VESSEL observer machines** (P177/P184 + P156/P157 + P109/P171 for courses), stitched by OBSERVE. A *noun* is an assembly recipe: body derivation + expectation machines. An *instance* is the assembly + timed edits. No `ExpectationKind` enum, no `DisplayLens` field, no `NounSpec` object. Lens strings live only where they already live (`VesselBranch.Assumption`, `VesselDerivation.Target`). |
| F3 | Generated versus curated probes | Codex: curated ± small mechanical, capped; Claude: generator with formula budget; Agy: generator ≤ 8 + 20% hand | **Generated from a fixed vocabulary, hard-capped, ranked; hand probes only for named contrasts and counted separately.** Vocabulary = Claude's (bind 0/1/k/k+1, plug ± / delayed, cut at 0 / mid, width 1, mark ±1, recruit spare) **+ Agy's** (withdraw driver mid-run, second foreign taker). Cap = **Codex's** (≤ 12 kept cases, ≤ 24 ticks). Ranking = **Codex's** lexicographic order, replacing earliest-tick-first. Probes are evidence, not meaning. |
| F4 | Soundness | Claude: learned transitions (circular); Codex: contract first, check all samples; Agy: automaton + automatic preservation | **Codex's contract-first checker.** Declare allowed transitions on a declared projection. Check every sample. Collapse stutter only for *observations* on timing-insensitive reads, never merge equal-valued *events*. Unknown never satisfies a positive claim. A horizon ending without the witness means "not established within this run". **Re-certify every NEST and every prescribed CHAIN.** Agy's preservation rules (VIEW, OBSERVE, read-only CHAIN) become **tests** in Stage 1; adopt a rule only if its test passes. Phases may be cyclic, atelic or aborted. |
| F5 | Zoom | all: the five triggers | **The five triggers + Codex's sixth** (two candidate bindings disagree). Zoom = replay the compiled recipe with known inputs, or report that it cannot. `Reopen` answers structural questions only. |
| F6 | VIEW | Claude/Codex: watches; Agy: export list + `M -` | **Non-publishing `VesselWatch` projections over the unchanged body.** `M -` only when the body itself is mirrored. |
| F7 | Phase anchor | Claude: affected persisting role (custody); Codex: occurrence witness; Agy: single phase lane | **Two lanes:** an *occurrence* lane (an accepted crossing, e.g. a `t` passage on the handoff pipe) and a *consequent* lane (the recipient's custody `n`). Plus the outcome and tension lanes Agy listed. Delivered-then-removed: occurrence stays, consequent ends. |
| F8 | Scope | Codex: 4 fixture families; Claude: 8 certified frames; Agy: 15–20 frames | **Codex's size.** Five fixture families: delivery, retention/drainage, support, release triad, pursuit-with-obstacle. Leaves and box-of-eggs are stretch goals. No frame library this milestone; the *fixtures are* the library seed. |
| F9 | Deferred substrate | all defer mobile containment, typed stock, geometry and legitimacy | **Agree.** Also defer: an Agent class, unit identity (single-unit payloads only), Axiom-12 crystallization into forgetting units, VESSEL-4, and promotion to `Gojo.Encoding/Core`. **In scope:** body-relative comparison through atom marks (`L n<i> n<body>`) where the fixture supplies the body cell (Codex and Claude agree). |
| F10 | Blind evaluation | Agy: ≥ 80% gate; Codex: scored against a fixed key, with denominators and confusions | **Codex's.** Report results; do not gate the architecture on an unjustified threshold. |

---

## 3. Vote for the unified path

### Recommended base plan

**Claude's plan as the structural backbone**: the representation, the decisions, the test matrix and name-stripping. The base is then changed in two ways:
- **Codex's plan governs epistemics and scope.** Where Claude and Codex conflict on certificates, phase anchors, CHAIN semantics, probe budget or milestone size, Codex wins.
- **Antigravity's Stage 0 replaces Claude's Stage 0** as the first build step.

I am aware of the self-selection risk in picking my own plan. The reason is narrow: it is the only plan that keeps defaults and views inside VESSEL structure *and* backs that with a run on the current runtime (the bucket/colander traces). Its two real defects (a circular certificate and a custody anchor) are exactly the ones Codex fixes cleanly.

### Exact cherry-picks to fold in

From **Codex**:
1. A contract-first `PhaseContract`: declared projection and allowed transitions, checked across all samples. Learned transitions become a discovery report only.
2. Occurrence versus continuing consequence as two lanes, plus the *received-then-removed* fixture.
3. Descriptive versus prescribed CHAIN as two operations.
4. Probe cap (≤ 12 cases, ≤ 24 ticks) and lexicographic probe ranking (interventions → observations → horizon).
5. One positive and one adjacent negative per promised result.
6. "Not established within this run", with the cause: horizon, absent role, or missing probe.
7. Certificates bound to recipe/binding/probe revision and scope, never to names.
8. `Reopen` is structural only; zoom replays from known inputs or declines.
9. A sixth zoom trigger: candidate bindings disagree.
10. The exit criterion, and "failure means keep fixtures, decline syntax".
11. Blind paired trials scored against a fixed key, with denominators and confusions.

From **Antigravity**:
12. `VesselOutcomeTable.EvaluateCandidates`: rival topologies under one probe suite via role-aligned projections.
13. Stutter-collapsed projected comparison that preserves jump and refusal evidence.
14. `Combine`: index-remapping composition of already-stitched worlds.
15. Two probe kinds: *withdraw driver mid-run* and *second foreign taker*.
16. Cyclic, atelic and aborted phase transitions allowed in contracts.
17. Certificate preservation rules (VIEW, OBSERVE, read-only CHAIN), as **tested hypotheses**.
18. Box-of-eggs cross-facet coupling as a stretch fixture.
19. The `VESSEL-4` go/no-go memo as the final deliverable.

### Cut or defer

- **Cut:**
  - any `VesselFrame`, `VesselNounSpec` or `VesselInstance` god-record;
  - `VesselExpectationKind` and any frame-kind enum;
  - `DisplayLens` fields;
  - `Sound: bool` certificates;
  - VIEW via `M -` or edited `O` lines;
  - learned-transition certificates;
  - the `4·slots…` budget formula;
  - the ≥ 80% blind gate;
  - the A-join fix inside this milestone (separate ticket if confirmed).
- **Defer to the next milestone:**
  - any 8- or 15–20-frame certified library;
  - a general segmentation engine (keep only the covers experiment);
  - the markdown `assembly` recipe format;
  - `Fuse` beyond one tested timing-difference case;
  - leaves / natural course (stretch);
  - the multi-machine `VesselPartialIndex` lift;
  - agents, mobile containment, typed stock, geometry, legitimacy, unit identity;
  - Axiom-12 crystallization, VESSEL-4, and Core promotion.

---

## 4. Proposed final execution order

Every stage must pass:
- `dotnet test Gojo.slnx`;
- `VesselVerifier` on all new specimens (including relabel and reorient invariance);
- the **name-stripping test** (random-token every lens string, expect identical results).

Throughout: no floats, no `System.Math`, refusal as data, and new code under `Gojo.EncodingC/Vessel/`.

### Stage 0: Plumbing + `DELIVER` proof-of-concept gate (about 1–1.5 weeks)

**Build:**
- `Combine` (index-remapping composition of stitched worlds);
- `VesselProjection` (lane refs) with a projected, stutter-aware `Compare(timing)`;
- `EvaluateCandidates` over aligned projections;
- a minimal contract-first `PhaseContract` checker.

**Fixtures:**
- local and seamed delivery;
- the P188 acceptance variant;
- arrival-without-acceptance;
- received-then-removed;
- second-taker.

**Gate (all must hold, or stop and fix the construction before any further API):**

| # | Condition |
|---|---|
| G1 | Arrival never counts as acceptance. A withheld grant gives an identical location lane and a divergent acceptance lane. |
| G2 | The occurrence lane survives removal; the consequent lane does not. |
| G3 | Local and seamed are equal untimed and **must** diverge when timed. |
| G4 | A second taker across combined worlds is refused. |
| G5 | The four kinds of unknown stay distinct. |
| G6 | Name-stripping passes. |

### Stage 1: Assemblies and operators (about 1 week)

**Build:**
- the nested witness;
- NEST (= `Combine` + `Stitch`, re-certify);
- descriptive and prescribed CHAIN;
- VIEW (watches);
- OBSERVE (reader-only, proven by the stitch taker check);
- DRIVE (bound gate).

**Fixture:** `receive_then_store`, which reuses `DELIVER` inside a parent.

**Tests:**
- associativity of NEST;
- an extra word hop must diverge under timing;
- `Reopen` reports losses;
- edits that change a seamed publication are refused;
- **Agy's preservation rules tested**: adopt each only if it passes.

### Stage 2: Expectations, defaults and contextual binding (about 1 week)

**Build:**
- the expectation-machine library: retention, drainage course (P109 deadline), support with a body-relative atom mark, acceptance;
- REFINE as a contract check on a child assembly.

**Fixtures:**
- bucket / broken bucket / colander: identical bodies, divergent expectation faces, origin through derivation;
- sturdy versus flimsy box under `SIT-ON`: support refusal with a rupture witness, and the box's containment expectation unchanged.

*Stretch:* leaves; box of eggs.

### Stage 3: Probes, degeneracy and segmentation experiments, then the go/no-go memo (about 1–1.5 weeks)

**Build:**
- a probe generator (fixed vocabulary + Agy's two kinds, ≤ 12 cases / ≤ 24 ticks, Codex ranking, hand probes counted).

**Experiments:**
- **Release triad (P099 / P100 / P106):** the consequent is degenerate; the generator must find separating probes without hand help, or report the missing perturbation kind.
- **Pursuit with obstacle and revision:** a mid-horizon cut is exposed as its own segment. Abandoning and failing stay distinct.
- **Segmentation covers** on 3–5 composed scenes: every cover is reported with what it leaves unexplained.
- **At least 4 blind paired trials** scored against a fixed key.

**Deliverable:** `vessel4_syntax_decision.md`, recording which reads have earned becoming structure (VESSEL-4, Axiom-12 crystallization, Core promotion), with evidence from Stages 0–3.

**Milestone exit criterion** (Codex's, adopted):
- A parent reuses a certified delivery boundary.
- It reads a legitimate coarse result without counting ticks.
- It drills into the correct acceptance seam when challenged.
- The same machinery preserves one noun's failed default and a valid alternative use.
- One paired experiment shows both a genuine coarse collapse and its separating probe.

If any of these fails, keep the fixtures and decline new syntax, a broader ontology, or a coarse scheduler.
