# Milestone 2 Deep-Dive Analysis (Antigravity): Bidirectional Noun ↔ Verb Discovery & `NounAffordances.md`

---

### 1. Where `NounAffordances.md` Hits vs. Where to Push Back

**Genuine breakthroughs worth locking into Gojo:**
- **Nouns as quiet bodies with open partner ports (the *key/lock* insight):** A key does not embed a copy of the lock; it exposes a thin complementary port anchored to an *unlock* state-change route. That cleanly separates *structural capability* ("has a lock port"), *scene binding* ("bound to the front door"), and *episode verification* ("actually unlocked it")—mapping straight onto `VESSEL-3` formal slots (`C ?`, `K ?`), `VesselStitch`, and `VesselCertify`.
- **Shared-part merging predicts collateral breakage:** Binding *pour from* and *carry in* onto the *same* interior cell turns a bag of capabilities into a causal model: one crack predicts which uses fail together.
- **Utility-driven concept splitting (*bottomless bucket → funnel*):** At the end of the transcript, the user nails how concepts bootstrap without English dictionaries: removing the bottom breaks *"retain"* while preserving *"guide through."* When a structural pattern repeatedly solves a distinct goal class, it earns a stable concept—matching our 36-item blind benchmark's finding that `VESSEL-3` naturally carves tight causal equivalence classes (`SYN`) before words enter.
- **Fast affordance filter + deep structural zoom-in:** Checking known affordances first (*phone* lights up for wireless unlock; *bucket* does not), while treating absence from the profile as *untested* rather than *impossible*, preserves improvisation (*rock as table*, *five keys*) without paying combinatorial search cost up front.

**Sharp pushback on weak spots and hidden traps:**
- **Affordances severely underdetermine structure (the inverse problem):** Our Stage-3 Release Triad (`P099`/`P100`/`P106`) already proved that completely different internal machines realize identical exterior behavior. Reversing from affordances to noun structure yields a **candidate hypothesis class**, never a unique internal blueprint.
- **You cannot merge two verb roles onto one internal part by intuition alone:** Merging *pour* and *carry* onto one shared "container" works only when backed by an **empirical co-failure witness**. Cracking the bottom breaks *both* pouring and holding water (proving shared interior); breaking the handle breaks *carrying* while leaving *holding* intact (proving separation). Without perturbation/co-failure evidence, role-merging is guesswork.
- **Push back on *"nouns as almost only affordances"*:** Even beyond geometric invariants (*triangle*), intended affordances cannot explain **origin, defects, or unintended side effects (avoidances)**. A *rotten apple* and a *toy apple* fail *"eat"* for opposite structural reasons; a *cracked bucket* and a *colander* leak identically today yet one is broken and the other intact; and sitting on a *box of fragile eggs* fails because of an internal coupling invisible to the *sit* affordance alone. A noun needs **body + passive expectations/origin + relational affordances/avoidances**.
- **Metaphors are not physical blueprints:** Idioms like *"pass money under the table"* vs. *"sweep dirt under the carpet"* mix physical geometry with frozen cultural convention. Per Canonical Prompt §8.3, Gojo must keep physical causation primary and treat metaphorical transfer as explicit provenance rebinding—never inferring clearance physics from English idioms.
- **Respect `VESSEL-3`'s current substrate boundary:** *Kotatsu elevation*, *concave surfaces*, *key bitting*, *odors vs. liquid*, and *carrying a filled bucket across rooms* hit our empirically mapped M3 walls (`W-geometry`, `W-typed`, `W-mobile`). M2 must prove bidirectional discovery strictly on what `VESSEL-3` already models cleanly: conservation, capacities, gates, passive observers, and irreversible `P~` ruptures.

---

### 2. Forward Discovery: Affordances (+ Avoidances) → Potential Noun Structures

Inferring a noun's structure from its affordances is **abductive synthesis under constraints**, not logical deduction—and Milestone 1's `VesselPlanner` (Repair regime) already gives us the engine to run it:
- **Positive affordances synthesize minimal parts:** Starting from an empty/seed body, requiring *retain stock* forces at least one finite owned cell (`C k 0`) with an intake port; adding *release on demand* forces a gated or recruitable outflow pipe (`P~` or `?K`) from that cell.
- **Avoidances and co-failures are what pin down internal coupling:** Positive affordances alone can always be cheated by a "Swiss Army knife" of disconnected independent cells (one cell holds stock, an unrelated cell bears load). **Co-failure witnesses break that degeneracy:** observing that overloading the seat permanently destroys retention forces a shared trigger (`P~` drain `^L_load:+`) coupling the two facets inside one body (the exact anatomy of `box-flimsy` and `box-of-fragile-eggs`).
- **Keeping upward closure (*bucket → pour → container → trash storage*) honest:** Treat upward generalization strictly as **hypothesis generation**, never silent property inheritance:
  1. *Upward:* Extract the minimal role contract *bucket* satisfies in *pour* ("finite cell + outflow").
  2. *Lateral:* Find other verb/goal templates whose role contract is a subset (*store-trash* needs only "finite cell").
  3. *Downward (mandatory verification):* Test the actual *bucket* body against *store-trash* (including any extra constraint like *contain odor / no leak*) on an isolated fork. If it certifies, cache a witnessed contextual affordance; if it fails (e.g., *cracked bucket* leaks), the `VesselPressure`/deviation witness exposes the exact missing structure (needs a seal/repair).

---

### 3. Reverse Discovery: Nouns → Potential Verb Structures

Running the user's insight in reverse—inferring a verb's structural requirement from nouns that **succeed** vs. **fail** in one of its slots—is genuinely powerful when powered by `VesselPressure` witnesses:
- **Contrastive role-contract induction:** Suppose *bucket*, *cup*, and *open tank valve* succeed as `pour`-source, while *sealed can*, *colander*, *empty cup*, and *zero-capacity wall* fail:
  - *Sealed can* fails with no active/admissible outflow (`GateClosed` / zero exit pipes) → verb requires an **outflow path**, not merely held stock.
  - *Colander* fails a *retain-then-pour* test with `ShortAtSource` (`D > 0`) because stock drained before actuation → sharpens the requirement to **retention until release** (splitting *pour-from-store* from *funnel/channel*).
  - *Empty cup* fails with `ShortAtSource` (`D > 0`) despite having the right topology → running a state counterfactual (`fill`) flips it to `Reached`, cleanly separating **right structure, unready scene state** from **wrong structure** (*zero-cap wall* failing `BlockedByRoom` / capacity).
- **Is there a true bidirectional duality? Mostly yes—with three real symmetry breaks:**
  - *Where duality holds:* Nouns (bodies) and Verb-Roles (contracts) form a **Galois connection** whose fixed-point closures are literally our blind-bench **`SYN` equivalence classes** paired with minimal role contracts!
  - *Where symmetry breaks:* (1) A **noun** is a *conjunction* of coupled parts sharing one body (so cross-facet avoidances bind its roles together), whereas a **verb** is an *open multi-participant pattern* whose slots bind independent bodies per scene. (2) Verbs carry intrinsic **temporal order and agency** (`VesselPhaseContract` occurrence→consequent, `VesselFlowTerm.PipeOwners`), whereas quiescent nouns are ready at their ports until driven. (3) Scene state (*empty cup*) masks structural fit on nouns, so reverse discovery *must* use state counterfactuals to avoid misclassifying unready nouns as structurally invalid.

---

### 4. Ports, Routes & Fast-vs.-Deep Reasoning (Key / Lock / Wireless Phone)

The transcript's separation of **thin ports** (*where it can pair*) from **affordance routes** (*why that pairing matters*) aligns directly with Canonical Prompt §4.6 ("a port exposes only its shape, never what its lanes stand for"):
- **Thin port (`O` lanes in `VESSEL-3`):** Purely structural lane kind (`Cell` vs. `Word`). A wireless socket (`K ?`) literally cannot plug into a material cell lane (`c0`); `VesselStitch` refuses the kind mismatch statically with zero simulation—no need to ask whether a phone fits a keyhole.
- **Affordance route (lightweight relational witness):** Connects `(ObjectPort, GoalTemplate/DriverSignature) → {Affords | Avoids(reason) | Untested}` keyed to *which target state changes*. Both the mechanical port and the wireless port have routes into the lock's `locked` state, while the battery-status port routes elsewhere and the keychain hole has no route to `locked`.
- **Two-stage reasoning inside M1's `IVesselBindingSource` (zero English tag dictionary):**
  - *Stage 1 (Fast Coarse Filter):* Given an M1 `VesselAnchor` + goal pattern, an `AffordanceBindingSource` prioritizes **witnessed affordance routes** matching port kind and goal effect, **prunes witnessed avoidances** (rupture, refusal, or collateral expectation breach), and queues **untested** port-compatible objects behind them.
  - *Stage 2 (Deep Structural Zoom-In):* Triggered only on (a) **ambiguity** (*5 keys* share the same coarse route → run `VesselCertify` / `VesselCandidates` forks to find which key opens *this* lock), (b) **improvisation** (no cached affordance exists → fall back to raw structural port matching on the rock/box), or (c) **surprise** (a cached affordance fails live on a bent key/cracked bucket → record the new avoidance and inspect provenance!).

---

### 5. Literature Grounding & Concrete Name-Stripped M2 Experiments

**What transfers from prior work (and where Gojo goes further):**
- **Gibson (1979) & Chemero (2003, *Relational Affordances*):** Chemero's shift from "affordances as object properties" to *relations between actor abilities and object features* transfers directly to Gojo's port+driver forks; Gojo adds formal collateral-breakage and refusal witnesses.
- **Pustejovsky (1995, *Generative Lexicon — Qualia Structure*):** *Constitutive* (parts), *Formal* (boundary), *Telic* (purpose/expectation), and *Agentive* (origin) map directly onto Gojo's `Body + Passive Expectations + VesselDerivation` and cleanly separate *cracked bucket* (Telic violated, Agentive damaged) from *colander* (Telic intact) and *rock as table* (coercion without Telic). Unlike Pustejovsky's static symbolic predicates, Gojo executes them dynamically.
- **Ganter & Wille (*Formal Concept Analysis / Galois Connections*):** Supplies the exact algebra of bidirectional Noun ↔ Verb closure (`SYN` classes ↔ minimal role contracts). Gojo must generalize standard 2-valued FCA `(0/1)` into a **sparse, lazy, 4-valued context** (`Affords | Avoids | StateBlocked | Untested`) so `Untested` never collapses into `0`.
- **Krüger et al. (2011, *Object-Action Complexes*) & Peirce (*Abduction*):** Robotics OACs ground noun–verb symmetry in executable `(object, action, effect)` tuples learned through interaction; Peircean abduction frames forward structure synthesis as *hypothesize minimal coupled structure → falsify via counterfactual probe*.
- **Rosch (1975, *Prototypes*) & Fillmore/Goldberg (*Frame/Construction Grammar*):** Explain why nouns tolerate broken defaults (*kotatsu*, *cracked bucket*) without collapsing, and why verb frames (`VesselGoalTemplates`) coerce atypical fillers (*rock as table*).

**Two concrete, falsifiable, name-stripped `VESSEL-3` experiments for M2 (zero M3 substrate required):**
1. **Experiment A — Forward Abductive Synthesis with Co-Failure Coupling (`Affordances + Avoidances → Body`):**
   - Provide only behavioral contracts (no labels): (i) accepts & retains 1 unit (`Hold`), (ii) bears load up to 2 (`Support`), and (iii) **co-failure avoidance:** under load 3, retention fails permanently.
   - *Falsifiable check:* With (i)+(ii) alone, M1's Repair planner can synthesize a decoupled 2-cell body; adding avoidance (iii) forces synthesis of a **coupled `P~` rupture body** (isomorphic to `box-flimsy` / `box-of-fragile-eggs`), verified by counterfactual separation via `VesselCandidates`.
2. **Experiment B — Reverse Role-Contract Induction + Two-Stage M1 Retrieval (`Nouns ↔ Verb + Fast/Deep Loop`):**
   - Build a name-stripped pool of **6 `VESSEL-3` bodies** (intact store+release, cracked leaking store, sealed store with no release, empty intact store, sturdy-outer/fragile-inner box, zero-capacity wall).
   - *Reverse check:* Run one transfer goal + `fill` counterfactual across all 6; verify Gojo classifies them strictly from `VesselCertify` + `VesselPressure` into *structurally ready*, *structurally valid but state-blocked* (`ShortAtSource` on empty store), and *structurally disqualified* (sealed / leaking / zero-cap)—isolating the verb's minimal requirement with zero English strings.
   - *Two-Stage M1 check:* Wire `AffordanceBindingSource` into M1's `IVesselBindingSource` over a scene with a *sturdy box*, *flimsy box*, *box of fragile eggs*, and an *untested mystery box*. Verify Stage 1 selects the witnessed safe box in minimal forks while **pruning** both avoidances (no crushed eggs!), and when the safe box is removed, Stage 2 honestly tests the **Untested** box on a fork and caches its earned affordance/avoidance with zero caller mutation.
