# Milestone 2 Planning Brief: Richer Nouns (Affordances, Avoidances, Facet Slices, Provenance & Bidirectional Discovery)

This is **Phase 1 of a 2-phase arena synthesis** across **Codex**, **Claude**, and **Antigravity** over baseline commit **`a5b95703`** (`861 / 861` tests passing: `369` Core + `492` EncodingC). Take your time and make this sharp, lean, honest, and directly buildable.

---

## Required Reading (In Your Worktree at `a5b95703`)

1. `Gojo.Encoding/Core/Vessel/README.md` — Current promoted Core surface (`16` frozen Layer-1/Stage 0–2 files + M1's `VesselDiff.cs` and `VesselPressure.cs`).
2. `Gojo.Encoding/Core/Vessel/VesselExpectation.cs`, `VesselPartialIndex.cs`, `VesselRefine.cs`, `VesselOutcomeTable.cs`, `VesselCandidates.cs`.
3. `Gojo.EncodingC/Vessel/Plan/` (`VesselGoal.cs`, `VesselCertify.cs`, `VesselSkeletons.cs`, `VesselBinder.cs`, `VesselPlanner.cs`, `VesselGoalTemplates.cs`).
4. `Gojo.EncodingC/Vessel/NextRound/m1_findings.md`, plus the M2 conceptual discussions (`m2_deepdive_{codex,claude,agy}.md`, `m2_metaphor_{codex,claude,agy}.md`).

---

## Non-Negotiable Guardrails & User Direction

- **Zero Layer-1 grammar or settlement changes.** Keep the **16 frozen Core files** byte-identical (SHA-256 locked in `VesselDiffTests.cs`). `Gojo.Encoding/Core/Vessel/` remains strictly search-free (Axiom 1).
- **Zero floats, zero `System.Math`, zero refusal-string parsing, zero English tag dictionaries.** Never store capability flags like `IsContainer` or `IsFragile`. Strip every human `Lens` string and every verdict, ranking, and discovered structure must stay identical.
- **Comfort with uncertainty & anti-bloat:** Profiles MUST be **sparse, lazy, open-world, and 4-valued** (`Supports | Resists | Breaks | Untested`). **`Untested` must NEVER collapse into `Supports` or `Resists`**, and we must never pre-run an exhaustive `noun × verb` matrix. Keep hard integer budgets, honest `Unresolved` / `MinimalityUnproved`, and partial-answer retention.
- **Crucial user distinction — Physical Reuse vs. Abstract/Metaphorical Slice:**
  - *Physical contextual reuse* (*sitting on a box of fragile eggs*, *rock as table*) binds a **facet slice** onto a **concrete physical instance**, so the instance's unselected facets remain live inside the body and can trigger real physical avoidances.
  - *Abstract / metaphorical slice transfer* (*bridge reserve across an upstream feed pause*) detaches **only** the open relational/telic slice with **no source-domain physical instance** (bringing a literal physical table or physical chest into a metaphor collapses it!). Dead idioms (*kick the bucket*) fail to compile to a live structural contract and drop out cleanly.
- **No M3 substrate creep:** `W-typed`, `W-mobile`, `W-identity`, and 3D geometry stay deferred to M3. State honestly where they cut without faking them.
- **Zero regressions:** Preserve all `861 / 861` baseline tests and the `36 / 36` + `72 / 72` sealed blind corpus replay gate. (C# / `.NET 10` only; no Python.)

---

## Required Sections in Your Proposal

Write your complete proposal to **`__OUTFILE__`**. Do **NOT** edit repository source files, run `git commit`, or run `dotnet build`/`dotnet test` yet.

### 1. Audit of Existing M1 + Core Primitives for M2
- Inspect `VesselExpectation` (`CheckPassivity`, `Evaluate`, `Provenance`), `VesselPartialIndex` (`VesselDerivation`, `VesselPartialSignature`), `VesselRefine`, `VesselCandidates`, `VesselOutcomeTable`, and M1's `Gojo.EncodingC/Vessel/Plan/` (`IVesselBindingSource`, `VesselSkeletons.ToDerivation`, `VesselPlanner`, `VesselCertify`, `VesselDiff`, `VesselPressure`).
- List exactly what M2 reuses verbatim vs. what is genuinely missing (including whether any small M1 planner cleanup like exact recording-level budget accounting should land in `M2.0`).

### 2. Core Architectural Design & Firm Stands on the Five Key M2 Forks
Take a crisp, falsifiable stand with concrete C# record/interface sketches on **each** of these five forks:

1. **Placement & Namespace Boundary (Axiom 1):**
   - Should ALL new M2 code incubate in `Gojo.EncodingC/Vessel/Nouns/` (`namespace Gojo.EncodingC.Vessel.Nouns`) while leaving `Gojo.Encoding/Core/Vessel/` untouched (all 18 Core files frozen), OR does any pure, search-free read belong in Core? Justify clearly.
2. **Noun Profile, Provenance & Lazy 4-Valued Evidence Shape:**
   - Exact C# shapes keeping three things cleanly separated by reference (zero episode-trace bloat):
     1. **Live Body** (`VesselAssembly` / `VesselMachine` + current state/scars),
     2. **Normative Expectations & Optional Provenance** (attached passive `VesselExpectationContract`/`VesselPhaseContract` baseline + optional template reference + compact `VesselDerivation` edit diff; missing history = `ProvenanceStatus.Unknown`, never "intact"!),
     3. **Sparse Lazy 4-Valued Profile** (`Supports | Resists | Breaks | Untested`) keyed by structural **Facet Slice** + relabel-invariant body fingerprint (never English labels), recording horizon & world revision of every earned witness.
3. **Facet Slices & Structural Avoidances:**
   - Exact C# shape of a **Facet Slice** (open port kinds/roles + driver/interaction + response contract) that cleanly serves:
     - primary noun affordances,
     - physical contextual reuse (unselected facets stay live on the body), and
     - abstract cross-domain slice transfer (no source-domain physical instance).
   - Exact classification of **Avoidances** separating:
     - `Resists` (fails to achieve target response via `BlockedByRoom`/`GateClosed`/`ShortAtSource`/structural mismatch) vs.
     - `Breaks` (collateral breach of a separate attached passive expectation, invariant violation, or irreversible `P~` rupture / exterior stock loss).
4. **Two-Stage Retrieval Inside M1 (`IVesselBindingSource`) Under Uncertainty:**
   - Show how M2 plugs into M1's existing `IVesselBindingSource` (or a clean noun-selection wrapper over M1's `VesselPlanner` + `VesselCertify`) with:
     - *Stage 1 (Fast Coarse Filter):* prioritize witnessed `Supports`, prune witnessed `Resists` on the required role or `Breaks` on a goal-protected facet (never silently inventing goal clauses the caller didn't ask for!), keep `Untested` bodies behind a bounded exploratory ration;
     - *Stage 2 (Deep Zoom / Surprise):* fall back to structural binding on improvisation, ambiguity, or live surprise—and **lazily write back** earned `Supports`/`Resists`/`Breaks` from every `VesselCertify.Path` run!
     - Never bypass `VesselCertify.Path` (Axiom 1).
5. **Bidirectional Structural Discovery (Forward & Reverse):**
   - **Forward (`Affordances + Avoidances → Candidate Bodies`):** Show how M1's Repair planner + avoidance/co-failure cases + discriminating finite-dose interventions separate *1 shared store*, *2 separate stores*, and *2 separate stores behind a shared gate*, and synthesize coupled `P~` load→rupture bodies—reporting the full candidate class with **zero false-safe predictions**.
   - **Reverse (`Nouns → Verb Role Contract`):** Show how a name-stripped pool of bodies (positives + near-miss negatives) induces a minimal role contract (readiness factored out first via Live/state counterfactuals so an empty intact bucket is classified *right structure, unready*, NOT wrong structure!), plus the **Galois round-trip check** (feeding forward-synthesized bodies into reverse induction).

### 3. Concrete Walkthrough of the 4 Milestone 2 Test Suites (All Name-Stripped)
Walk through exact inputs, expected verdicts, and falsifiable pass/fail assertions for:
- **Suite A — Provenance & Live Behavior (*Intact Bucket* vs. *Cracked Bucket* vs. *Colander* + Unknown History):** Identical live draining behavior on *cracked bucket* and *colander*, cleanly separated by normative expectation + replayable derivation; M1 repair restores retention on *cracked bucket*; missing history stays `Unknown`.
- **Suite B — Multi-Facet Affordances, Avoidances, Two-Stage M1 Retrieval & Abstract Slice Transfer:**
  - *Physical reuse & avoidances:* Scene with *sturdy box*, *flimsy box*, *box of fragile eggs* (cross-facet load→rupture), and *untested mystery box*. Fast Stage-1 picks safe box and prunes avoidances; removing safe box triggers budgeted Stage-2 test of `Untested` box with lazy write-back; zero crushed eggs!
  - *Abstract / metaphorical slice transfer (no source-domain instance):* Extract a pure *"bridge across temporary feed pause"* facet slice (keeps downstream intake alive during upstream cutoff until feed resumes) and certify it discriminates a properly timed finite reserve from a too-late equal reserve.
- **Suite C — Forward Abductive Synthesis & Shared-Store vs. Shared-Gate Discrimination:**
  - Positive-only uses leave multi-member equivalence class (*1 shared store* vs. *2 separate stores* vs. *2 stores behind 1 shared gate*);
  - Adding avoidance/co-failure forces coupled `P~` load→rupture synthesis;
  - Finite-dose drain on outlet 1 separates *shared store* from *shared upstream gate* with **zero false-safe predictions**.
- **Suite D — Reverse Verb-Role Induction, Readiness Separation, Galois Round Trip & Hygiene Gates:**
  - 6–12 name-stripped bodies (intact store+release, empty intact store, leaking drain, sealed store, zero-cap wall, coupled relay) → separates *ready*, *structurally valid but unready*, and *wrong structure*;
  - Induces minimal role contract (invariant under cell renumbering & lens stripping), generalizes to held-out bodies, and passes the Galois round-trip check;
  - Static hygiene gates: zero floats / `System.Math` / refusal-string parsing / English tags, 16 frozen Core files SHA-256 unchanged, zero caller mutation, `861+` tests green.

### 4. Phased Implementation Plan (`M2.0` – `M2.3`)
Break Milestone 2 into **4 crisp, verifiable stages** (`M2.0` through `M2.3`), each with exact files to add, falsifiable xUnit gates, and biggest technical risk + early de-risking plan.

---

Take all the time you need to make this sharp, lean, and directly buildable. When `__OUTFILE__` is written, reply with a 1-line confirmation.
