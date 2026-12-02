# Future Horizon Notes — Beyond Layer 2 (Clauses, Diffs, Scopes, Prefixes & Learning)

*Distilled from the post-milestone conceptual review discussion (`discuss-layer-overview.md`, 2026-12-02) following [layer2_conceptual_overview.md](layer2_conceptual_overview.md). Retained strictly as **future direction / exploratory design notes** — NOT current runtime claims.*

---

## 1. Core Architectural Insights Worth Keeping

### 1.1 Episode vs. Skeleton vs. Narrower New Concept
Three structurally distinct representations over the same assembly machinery:
- **Skeleton:** open formal slots + required relations/contracts (*"held up by someone"*).
- **Saved Instance:** filled bindings (*Lee, tick 3*) + retained trace slice/witness (inspectable without re-running).
- **New Narrower Concept:** preserves a newly discovered structural relationship the old skeleton did not require (e.g. *"waiting on the single last blocker"*), while **reopening** the variable participants and tick numbers.
- **Anti-bloat discipline:** Store the pattern once, bind episodes by reference, and keep only the witness required for the claim—never let every concept carry its own full world clone, full trace, and all hypotheticals.

### 1.2 Shared Open References Instead of Pronouns
- The encoding does **not** need a literal pronoun object (`"it"`).
- What matters structurally is:
  1. **Co-bound open slots:** two roles pointing to the **same** unfilled reference (*"someone picked up the box and put it down"* — one unknown actor does both, later filled once), and
  2. **Constrained unresolved references:** leaving one role explicitly open across a candidate set (*"Mary held a cup and a box and put one of them down"*) without fabricating a resolution or losing what is already known.

### 1.3 Clause-Level Posture & Scoping
To exchange a complete clause between agents without ambiguity, Layer 2 still lacks:
- **Claim posture:** asserting vs. denying vs. querying vs. handing over as a goal.
- **Explicit negation scope:** distinguishing *"did not happen"* vs. *"tried and failed"* vs. *"unknown"*.
- **Quantification over groups & occasions:** general *"each"* (group membership) and *"usually"* (across multiple episodes, not one run).

### 1.4 Directed State Diffs as a Non-Neural Generative Loop
- Inside one mind's own aligned model (normalizing external reports into its own encoding first), comparing a *before* state and an *after* (or *goal*) state yields a **partially filled action structure** (*"ended hold + new table support on the same cup; actor/manner open"*).
- Core structural loop: **`diff → retrieve candidate action templates → run → inspect failure-reason diff (blocked / slipped / refused) → sub-goal diff`** (*"clear a spot, then place"*).
- **Critical honesty rule:** A diff must record **which positions were actually compared**, because *"unchanged"* and *"unobserved"* must never collapse into *"not in the diff."*

### 1.5 Unifying Boundary-Governed Propagation (Mobile Containment + Theory of Mind)
Two seemingly separate gaps—**mobile containment** (*moving a box with its contents inside*) and **epistemic / Theory-of-Mind scopes** (*"Mary thinks the cup is in the box even after Jo moved it to the table"*)—are two opposite policies on the same underlying primitive: **what propagates across a boundary automatically vs. only via an explicit seam event**:
- **Physical containment boundary:** by default, when the holder moves, interior occupants propagate with it (unless a spill/open-lid seam intervenes).
- **Epistemic / mind boundary:** unlike a normal live supposition workspace (which reads its source live by reference), another agent's belief account **must NOT** auto-update when the world changes—it updates *only* when an observation or utterance crosses its boundary seam.
- **Normative commitments (`promise`):** reuse scoped accounts but add an obligation/expectation contract distinct from belief.

### 1.6 Abstract Relations & Literal Comparator Reuse
- Higher-level relations (*"Mary and Tom are close"*) should not require larger working-memory bandwidth than spatial ones (*"the circle and rectangle are close"*): reuse the **comparator** literally across domains (space, time, social closeness), swap the source domain, and drop domain-specific assumptions like symmetry when they don't hold. Treat an established relation as a cheap boundary that can be reopened on demand when a finer question forces deeper evidence.

### 1.7 Language as Incremental Construction Instructions & Prefix Experiments
- Words act as thin incremental cues guiding edits to a live workspace, not giant lookup tables of finished scenes.
- **Construction history ≠ event history:** *"the cup and the box are..."* leaves spatial relations uncommitted, whereas *"the cup is close to..."* opens a relation waiting for its second referent. Neither claims the cup moved, yet their intermediate partial states and admissible completions differ.
- **Experimental design safeguard:** Avoid naive *"guess the ending"* tests. Instead:
  1. Compare structurally different prefixes for **admissible completions + ruled-out completions**;
  2. Pause differently ordered prefixes at points where both hold the **same settled bindings** to isolate priming vs. structural admissibility;
  3. Test **competing-referent interference** in long intervening middles;
  4. Include **cross-linguistic word order** (e.g. `SOV` Japanese-style case-marked participants arriving before the verb vs. `SVO` English) so no design hard-codes *"the verb always creates the frame first."*

### 1.8 Learning & Persistence (Neural Proposer, Symbolic Executor)
- Partial-structure experiments can record *(expected next, actually settled, had to revise)* and compile compact, inspectable **structural rules + supporting evidence + counterexamples** (tested by cold-restarting on unseen structures).
- An LLM may later help *propose* novel operations or messy-language candidates, while Gojo tests, stores, and runs the verified structure **without keeping a neural network in the runtime loop**.
- **Axiom-1 guardrail:** Learned search/commitment priorities may guide scheduling heuristics, provided the resulting openness/constraints remain explicit in Gojo structure rather than migrating meaning into a hidden side table.

---

## 2. Candidate Future Spikes (Deferred Until Ready)
1. **Epistemic Scope Spike (Sally–Anne / Mary's Cup):** World account + Mary's evidence-gated scope predicting she searches the box until an explicit communication seam updates her account.
2. **Directed Diff → Action Retrieval Spike:** `(changed, unchanged, unobserved)` diff over two aligned states retrieving competing partial frames (*put down* vs. *drop* vs. *hand off*).
3. **Incremental Construction-History & Prefix Spike:** Multi-order prefix comparison (`"cup and box are..."` vs. `"cup is close to..."`, plus `SOV` vs. `SVO`) measuring open slots, ruled-out completions, and focus competition.
