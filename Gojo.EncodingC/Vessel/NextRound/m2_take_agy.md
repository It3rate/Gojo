# Milestone 2 Conceptual Take (Antigravity): Nouns, Verbs, Affordances & Avoidances

### 1. Nouns vs. Verbs: How Far "Quiescent vs. Active" Goes
"Quiescent vs. active" carries us further than expected: a resting bucket is the same conservation topology as an active transfer paused between strokes, and an active noun (a running pump, a burning fuse, a clock) is simply a self-maintaining loop whose interior ticks while its exterior holds steady. Where a genuine noun goes *beyond* a single paused verb is **coupled multi-facet persistence**:
- **Shared interior, multiple ports:** A verb foregrounds one transition through one port; a noun holds *several* ports together (*holds contents*, *bears seat load*, *protects fragile interior*) over shared internal state and shared rupture triggers (`P~`). Pulling one facet can tip another.
- **Persistence and scars across episodes:** An episode ends and becomes history; a noun survives from one episode into the next, carrying irreversible structural changes (recruited rupture spares, depleted reserves, worn seals) that alter what future verbs can do with it.

### 2. Grounding Both Affordances AND Avoidances Structurally
Neither affordances nor avoidances are tags stored on an object—both are **relational witnesses** produced when a live body meets a driver frame through an exposed port:
- **Affordances (what it enables):** A witnessed port-binding that satisfies a goal contract cleanly. *Primary* affordances are backed by the noun's own passive expectations (a bucket is expected to retain); *contextual* affordances (sitting on a sturdy box) are port-compatible interactions that succeed even though no default expectation promised them.
- **Avoidances / Negative Affordances (what to steer away from):** Distinct from mere irrelevance ("didn't help"), structural avoidances come in three concrete `VESSEL-3` witnesses:
  1. **Active resistance / refusal:** `BlockedByRoom`, `GateClosed`, or `SkippedContested` when driven.
  2. **Cross-facet collateral breach:** Driving port A causes a *separate* attached passive expectation on port B to deviate (sitting on the box crushes the eggs even though the outer seat holds).
  3. **Irreversible damage:** A probe recruits a permanent rupture spare (`P~`) or dumps conserved stock to exterior `*`.
- **Avoiding combinatorial bloat:** Never pre-test every noun against every possible verb. Evaluate only the noun's own attached expectations plus a tiny baseline probe budget, and discover contextual affordances/avoidances **lazily on demand**—storing only witnessed hits, deviations, and ruptures, while leaving everything else explicitly **Untested**.

### 3. Provenance / Origin vs. Live Behavior
Live behavior answers *"what happens if I pour water in right now?"* (a cracked bucket and a colander leak identically). **Origin + passive expectations answer *"is this leak a defect to fix or a feature to use?"***:
- The *colander* replays cleanly from its intact derivation and satisfies its *drainage* expectation (`Conforming`).
- The *cracked bucket* deviates from its *retention* expectation (`Deviating`) and carries a compact derivation delta (`intact build + rupture/crack`) pointing directly to what changed.
- **Anti-bloat separation:** Keep three lightweight things distinct by reference—(a) the live body (current state + scars), (b) its passive expectation contracts (normative baseline), and (c) a compact replayable `VesselDerivation` of structural build/damage/repair edits. Never copy full episode traces or world clones into the noun.

### 4. Hooking Into Milestone 1 Under Uncertainty
Milestone 1's `IVesselBindingSource` should consume affordance/avoidance profiles as a **three-valued priority and pruning lens**, never as a substitute for Core certification:
- **Witnessed affordance** → propose first (primary expectations before contextual reuse).
- **Witnessed avoidance** (rupture, refusal, or breach of a goal-protected expectation) → prune early (or strictly demote when no safe option exists and the goal permits sacrifice).
- **Untested / unknown facet** → **never** treat as "safe" or "impossible." Admit it as a budgeted exploratory candidate behind known-safe options; when M1's certifier executes that fork, the observed pass, pressure, or collateral rupture becomes earned structural evidence for future steps.

### 5. Biggest M2 Trap to Avoid
**Building an upfront noun taxonomy / static affordance table (the dictionary trap).** Pre-labeling objects with capability flags (`IsContainer`, `IsFragile`, `IsSittable`) or pre-running an exhaustive noun×verb probe matrix breaks both Gojo's Axiom 1 (meaning migrates out of `VESSEL-3` structure into metadata) and the anti-bloat rule. Keep profiles **sparse, relational, lazily discovered, and always subordinate to live re-certification**—because one crack flips a bucket from affordance to avoidance, and one fragile egg inside changes whether a sturdy box is safe to sit on.
