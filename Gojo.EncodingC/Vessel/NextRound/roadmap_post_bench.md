# Post-Benchmark Vessel Roadmap & Fresh-Session Handoff

**Baseline commit:** `2a42f9fc` (`master` — Step 0 Core Consolidation complete)  
**Purpose:** Single entry-point orientation for fresh coordinator and arena sessions starting **Milestone 1+**.

---

## 1. Where the Codebase Stands Today

- **Single hardened runtime (`Gojo.Encoding/Core/Vessel/`):**
  - Contains all **16** domain-independent files covering **Layer-1 `VESSEL-3`** + **Layer-2 Stages 0–2 Core** (`VesselModel`, `VesselWords`, `VesselText`, `VesselRuntime`, `VesselStitch`, `VesselEdits`, `VesselCompare`, `VesselOutcomeTable`, `VesselPartialIndex`, `VesselAssembly`, `VesselProjection`, `VesselCandidates`, `VesselPhase`, `VesselOperators`, `VesselExpectation`, `VesselRefine`).
  - **Hard invariants:** Pure discrete integers, 4-state ODV word supports (`-`, `-0`, `+0`, `+`), zero floating-point math, zero `System.Math`, zero runtime reliance on English strings (name-stripping invariant).
  - **Recent fixes included:** `VesselVerifier.RunSpecimen` clones `machines` before stepping (zero caller mutation on `P~` spares or `@0` edits), and `VesselMachine.Count(int)` is a public read-only accessor.
- **`Gojo.EncodingC/Vessel/` is now consolidated onto Core:**
  - `Gojo.EncodingC.csproj` references `Gojo.Encoding.csproj` directly (all 16 duplicate files removed).
  - Retains only experimental **Stage-3 diagnostics** (`VesselProbeGen.cs`, `VesselSegment.cs`), all **7 xUnit test suites**, specs, primitive libraries, and `NextRound/` research docs.
- **Verification status:**
  - `dotnet test Gojo.slnx --no-restore -v minimal`: **834 / 834 passing** (**358** in `Gojo.Encoding.Core.Tests` + **476** in `Gojo.EncodingC`), `0` warnings in `Vessel/`.
  - **36-item sealed blind corpus replay gate:** **36 / 36** items and **72 / 72** probes pass cleanly with zero mutation.
- **Current gap:** Nothing in `Gojo/` or `Gojo.Encoding/` consumes `Gojo.Encoding.Core.Vessel` yet — it is a clean, verified library ready for its first real upward consumer.

---

## 2. What the 36-Item Blind Benchmark Proved

Full data in [blind_bench_results.md](blind_bench_results.md) (`36` unannounced items, `72` blind readings, `18` unlabeled pairwise contrasts, `72` neutral 3rd-model adjudications):

- **Near-ceiling structural & counterfactual fidelity (even strictly cold):**
  - Exact mechanics (`M = 2`): **68 / 72** (`64 / 66` across `T1–T4`).
  - Exact active vs. passive machine roles (`R = 2`): **69 / 72** (`65 / 66` across `T1–T4`).
  - Both sealed counterfactual probes predicted accurately (`X = 2`): **70 / 72** (`71 / 72` got at least one).
  - Unlabeled Phase C pairwise discrimination: **18 / 18 structurally faithful** (`10 / 10` distinct `T3` siblings split, `6 / 6` unrelated controls split, `2 / 2` byte-identical `Known-Collapse` `A06/A07` unified with zero confabulation).
- **Exact conceptual hits vs. structural synonymy:**
  - Exact conceptual partition (`C_B = 3`): **25 / 66** across `T1–T4`; same-family/isomorphic (`C_B >= 2`): **59 / 66**.
  - **`SYN` (`28 / 72`)** was the #1 outcome, with **11+ items** where both independent readers converged on the *same* non-author structural concept (`Reader 1 == Reader 2 != Author`). `VESSEL-3` defines tight causal equivalence classes, not domain skins.
- **Empirically mapped substrate walls (`13 / 72` = `12 / 12` `T4` + `1 / 18` `T2`):**
  - **Physical walls:** `W-typed` (`3 / 72`: `A10` mixed cargo ×2, plus `B05` conveyor reject diverter in `T2`), `W-mobile` (`2 / 72`: `C10` filled suitcase), `W-identity` (`2 / 72`: `B10` returning the exact same book; also `A06/A07` Recall vs. Replenishment).
  - **Higher-layer walls:** `W-social` (`4 / 72`: `A11` revocation of authority, `B11` theft) and `W-belief` (`2 / 72`: `C11` false belief / bluffing).
- **Null-control lesson (`A12` vs. `C12`):** Sterile closed loops triggered clean abstention (`A12`: `2 / 2` `NONE`), whereas an asymmetric coupled comparator triggered `2 / 2` confabulation (`C12`) because any clean cross-machine motif looks like an abstract gadget.

---

## 3. Unanimous Multi-Milestone Scope of Future Work

Synthesized across Codex, Claude, Antigravity, and the Coordinator, keeping the user's two long-horizon north stars in view — **(a) richer nouns (affordances + origin/provenance)** and **(b) calculations with Vessel (diffing to create a path from state to goal)** — without rushing into an omnibus `VESSEL-4`:

### Milestone 1 — Physical-Only Directed Diff & State-to-Goal Path Calculation *(Next Up)*
- **First real operational consumer over `Gojo.Encoding.Core.Vessel`** — zero Layer-1 grammar changes required.
- Compute `diff(state, goal)` returning strictly honest **`(changed, unchanged, unobserved)`**, recording the projection and `WorldRevision` from day one (so `unobserved` never collapses into `unchanged`, preparing the ground for M4 belief scopes).
- Treat the diff as a **constraint, not an action**: bind roles in a small library of legal edits / `VESSEL-3` action skeletons, propose candidate paths *outside* the runtime (**Axiom 1:** proposer proposes, runtime verifies), and execute candidates on forks.
- **Subgoal spawning from refusal pressure:** When a candidate step fails (e.g., full destination `b > 0`, unmet gate, refusal), turn the refusal/pressure witness into a subgoal diff (e.g., *clear a slot → then deliver*).
- **Concrete test targets:**
  - Compute the 1-pipe transformation between `T3` siblings (e.g., *Lending ↔ Giving*).
  - Recover the 3 `A-under` blind-bench repairs (`B07`, `C03`, `C08`) from defective encoding + intended goal.
  - Solve a blocked-destination multi-step subgoal (*clear → deliver*) via refusal-pressure witnesses.

### Milestone 2 — Richer Nouns (Affordance Profiles + Replayable Origin/Provenance)
- Turn *"nouns and verbs are the same structure, quiescent vs. active"* into an executable object profile:
  1. **Affordance profile:** Live quiescent body paired with passive expectations (`VesselOutcomeTable`, `VesselRefine` probe suites) characterizing what edits/probes it accepts, default expectations vs. contextual reuse (*sitting on a box*), and cross-facet failure.
  2. **Origin / provenance:** Replayable build/damage/repair history (`VesselDerivation` / `Provenance`) kept distinct from a particular runtime episode — explaining expectations (*intact bucket* vs. *cracked bucket* vs. *intentional drain*) without smuggling the noun in as a string.
- **Feeds directly back into Milestone 1:** State-to-goal path calculation retrieves objects by **affordance profile and history**, never by English name.

### Milestone 3 — Isolated Physical Substrate Spikes (One Wall at a Time, Need-Driven)
- Do **not** bundle `W-typed`, `W-identity`, and `W-mobile` into an upfront rewrite.
- **Lead spike:** **`W-typed`** (shared-capacity multi-kind stock, gated on `A10` mixed cargo and `B05` conveyor reject diverter — the only wall that leaked into `T2`), OR pivot to `W-mobile` first if Milestone 2's noun work stalls on moving a filled container.
- **Followed separately by `W-identity`:** Resolves `A06/A07` (*Recall* vs. *Replenishment*) and `B10` (*Returning the exact same book*), and unlocks **individual-unit origin** (tracking one specific parcel across mixing; before M3, origin means *body derivation*).

### Milestone 4 — Boundary-Governed Scopes (`W-mobile` + `W-belief` → `W-social`) & Language Construction
- **Epistemic scopes (Sally–Anne / `W-belief`):** Reuse M1's recorded-scope `(changed, unchanged, unobserved)` diff + `WorldRevision` with a boundary-propagation policy (an agent's `unobserved` account updates only across explicit observation/communication seams).
- **Later:** Normative obligations/consent (`W-social`) and incremental language/prefix construction (SOV/SVO).

---

## 4. Guardrails & Essential Reading

### Non-Negotiables
1. **No English-hit chasing (`27/72`):** Do not add domain strings or hints to `VESSEL-3` to inflate lexical hits; `SYN` equivalence classes are a feature.
2. **Search stays outside the runtime (Axiom 1):** Planners/proposers propose; `Gojo.Encoding.Core.Vessel` executes and certifies.
3. **Promote Stage 3 only when earned:** `VesselProbeGen` and `VesselSegment` stay in `Gojo.EncodingC/Vessel` until Milestone 1 or 2 proves which abstractions pay rent.
4. **Regression gate:** Zero regressions across `834 / 834` existing tests and the 36-item blind corpus.

### Key Reference Docs (Read First in Fresh Sessions)
1. [Gojo.Encoding/Core/Vessel/README.md](../../../Gojo.Encoding/Core/Vessel/README.md) — Current promoted API & invariants.
2. [blind_bench_results.md](blind_bench_results.md) — Full 36-item empirical baseline & catalogues.
3. [future_horizon_notes.md](future_horizon_notes.md) — Distilled design notes on directed diffs, boundary scopes, and prefix construction.
4. [vessel4_decision.md](vessel4_decision.md) — Stage 0–3 gate ledger & Go/No-Go record.

### Offline `.NET 10` Sandbox Tip
If `dotnet restore` is ever needed after `.csproj` changes inside a network-restricted sandbox, NuGet packages are cached at `/home/robin/.nuget/packages` (use `HOME=/tmp/nuget-home NUGET_PACKAGES=/home/robin/.nuget/packages dotnet restore ... --configfile /tmp/offline.nuget.config --no-cache`).
