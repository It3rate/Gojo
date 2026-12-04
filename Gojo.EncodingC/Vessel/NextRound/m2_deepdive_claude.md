# M2 Deep-Dive (Claude): Bidirectional Noun ↔ Verb Structural Discovery

*A response to `NounAffordances.md` and `m2_deepdive_prompt.md`. I cite only sources I can state accurately, and I say for each what carries over to Gojo and what does not.*

## 1. Where the transcript gets it right, and where to push back

**The genuinely strong ideas:**

1. **Affordances as evidence about structure, not labels.** The move from "pour from it" and "carry in it" to "both bind the same interior" is the core idea. It turns a list of uses into a *linking map*: many uses tied to a few shared parts. A shared part is then a falsifiable claim, because damaging it should break all the uses that hang on it. That is new and worth building.
2. **Ports as one half of a connection.** A key carries a port: what it contributes, and what the partner must supply. It does not carry a model of the lock. This was the transcript's best correction to itself. A noun holds its *half* of an affordance, and the scene supplies the other half. VESSEL-3 already behaves this way: a formal proxy `C ?` or socket `K ?` is an open slot that is structurally present and not yet bound.
3. **Three verdicts:**
   - wrong structure;
   - right structure but not ready (an empty bucket);
   - not enough evidence.

   These map directly onto Gojo's existing honesty split (Unmet / reachable by Live actuation / Unobserved or Untested). This split is what keeps the whole programme honest.
4. **The test for what defines a concept** is "what must stay the same for it to still be this thing", not complexity. This is the right replacement for both "nouns are only affordances" and "nouns are default specimens": a triangle cannot lose its closure, while a crossing can turn from a bridge into a tunnel.
5. **Concepts are earned through reuse.** The bottomless bucket becomes a "funnel" only once guiding material through it keeps paying off. That gives Gojo a criterion for when a new concept is warranted: a recurring certified solution that compresses future plans.

**Where I push back:**

- **"Nouns are almost only affordances" is wrong for Gojo.** Behaviour identifies a system only *up to behavioural equivalence*. Moore's 1956 *Gedanken-experiments on sequential machines* showed that finite experiments cannot, in general, recover a machine's internal structure. Myhill–Nerode equivalence says the same thing formally.
  - So affordances underdetermine structure. A cracked bucket and a colander are behaviourally identical, which is exactly the SYN result from our blind bench (`28/72`).
  - Affordances can tell us *which equivalence class* a noun belongs to. They cannot by themselves tell us its parts.
  - A noun therefore needs three things kept separate:
    - the invariants of the body;
    - its origin or derivation, which the transcript explicitly set aside, though M2 must not;
    - its expected uses.

  This matches Pustejovsky's qualia: Constitutive (parts), Agentive (how it came to be), Telic (purpose), plus Formal. The transcript has rediscovered Telic and is tempted to let it absorb the other three.
- **"Affordances are self-contained in the noun"** is contradicted by the transcript's own key/lock thread, and by Chemero's 2003 account of affordances as *relations* between an agent's abilities and the features of a situation (Gibson 1979 was already relational).
  - What is self-contained is the noun's *contribution* plus the requirement its port places on a partner.
  - The affordance itself exists only in the pairing. Keep that line sharp, or "lid" ends up containing "pot".
- **When do two roles share a part?** The transcript asserts the merge ("the container is the same thing") but never gives a test. My proposal is a lesion test borrowed from neuropsychology's *double dissociation*:
  - if some single minimal edit breaks both roles, we have evidence for a shared part;
  - if edit A breaks only role 1 and edit B breaks only role 2, we have evidence for separate parts.

  Even this is a hypothesis under a minimal-edit (Occam) assumption, not proof. Without lesions, merging is just guessing that happens to agree with intuition.
- **Metaphorical affordances are not physical evidence.** In the transcript, "pass money under the table" implies elevation. But the idiom means *secretly*, and "sweep under the rug" shows that concealment does not need clearance.
  - Conceptual metaphor (Lakoff & Johnson 1980) inherits physical structure, but inheritance is the wrong direction for discovery.
  - Treat idioms as weak priors that belong to M4's language layer, never as structural evidence in M2.
- **What VESSEL-3 can express today:**
  - Can: containment (a cell with a capacity), retention and release (gated pipes), leaking (an exterior pipe), sealing (cutting the leak when paired through a proxy), rupture under load (a pipe gated on a count threshold), and the difference between material and message routes (cell lanes vs word lanes; see §4).
  - Cannot: elevation, clearance, "won't fit", tilting as orientation in space, and mixed cargo. Those hit the geometry, `W-mobile` and `W-typed` walls.
  - "Which of five keys fits" can only be encoded as a *published code word* that a gate matches. That is a symbol standing in for geometry, and it must be labelled as such.

## 2. Forward: from affordances and avoidances to candidate noun structures

The key point is that **M1 already contains a structure synthesiser.**
- Express an affordance set as a multi-case goal, one case per use: "retains when filled", "releases when actuated", "holds under load".
- Run M1's Repair planner from a nearly blank body.
- The resulting `MinimalClass` is the set of *minimal candidate structures* for those affordances.
- This is Peirce's abduction made bounded: the proposer forms hypotheses, and VesselCertify does the deduction and testing (Axiom 1 unchanged).

Three honest consequences follow:
- **Positive affordances alone give a class, not a structure.** Expect several minimal bodies. Report them all, exactly as M1 already does.
- **Avoidances and co-failures shrink the class.** This is Winston's 1970 arch-learning result: *near misses* (a negative example that differs in one relation) are what teach "must not" and "must" links.
  - "Loading it must eventually spill" rules out bodies where the load facet and the hold facet are separate.
  - "Removing the drain must not affect carrying" rules out a shared part.
  - Avoidances are therefore not decoration on the profile. They do the work of pinning down structure.
- **Upward closure is a hypothesis followed by a test, never inheritance.** In Formal Concept Analysis (Wille 1982; Ganter & Wille 1999), objects and attributes form a Galois connection, and the closure of {bucket} gives the intent shared by everything that pours: the "container" concept.
  - Going back down to "store trash" is a *candidate* that must be re-certified on the actual body. A smelly-trash goal also adds a seal requirement that "container" never had.
  - Two cautions apply. The full concept lattice can be exponential in size, so compute closures only for roles a goal actually asks about. And plain FCA is two-valued, while ours must be four-valued (Supports / Resists / Breaks / Untested). FCA has extensions for incomplete contexts, and we need that variant.

## 3. Reverse: from nouns to a verb's structural requirement

This is concept learning from labelled examples. The right tool is **version spaces** (Mitchell 1977/1982), where the hypothesis is pinned between two boundaries:
- the most specific generalisation of the positives (S);
- the most general hypothesis that still excludes every negative (G).

For structures, S comes from Plotkin's 1970 **least general generalisation** (anti-unification).

Concretely, for the source role of `pour`:
- **Positives:** bucket, cup, open valve on a tank. Each certified run's transfer records already show *which* cells and pipes took part in the role.
- **Taking the least general generalisation** of those participating substructures gives "a bounded cell plus a controllable exit".
- **Negatives:** each removes one alternative from G. The sieve fails retention; the flat plate has no bounded cell; the sealed can has no exit.
- The contract that survives is "retain AND controllable release", which is what we want: the verb learned from the nouns.

Two conditions are needed for this to be sound:
- **Separate readiness before using a failure as a negative.** An empty bucket fails `pour` because of *state*, not structure. If it is treated as a negative, the verb learns "must be full", which is wrong. The test: if M1's Live planner can make the role succeed by actuation alone, the body counts as a **positive for structure** and a negative only for readiness.
- **The negative examples define the boundary.** With positives alone, S over-fits incidental features: every positive bucket has a handle, so the verb "requires" one. Every M2 verb-contract experiment needs curated near-miss negatives.

**Is this really a duality?** Mostly yes, and it is the FCA Galois connection.
- Nouns form the extent and verb contracts form the intent.
- Forward discovery computes the intent of a set of nouns; reverse discovery computes the extent of a contract.
- Both closures are stable when applied twice (A'' = A).
- Our SYN classes are the same object seen from the scene side: equivalence classes of whole scenes under the projection.
- The M1 planner is the "intent → candidate extent" half.

**Where the symmetry breaks:**
- **(a) The kind of underdetermination differs.** Noun structure is underdetermined by *behaviour* (Moore). Verb contracts are underdetermined by *sample* (Mitchell): we never see every noun.
- **(b) The available tests differ.**
  - Nouns are finite bodies, so lesion tests can probe them directly.
  - Verbs quantify over open sets of participants, so a verb contract is always provisional and must carry its evidence count, as Object-Action Complexes (Krüger et al. 2011) do with their learned reliability measures.
- **(c) Construction meaning complicates verbs.** Goldberg's construction grammar (1995) shows that the role contract can come from the construction rather than the verb: "sneeze the napkin off the table" gets its caused-motion meaning from the pattern. Fillmore's frames similarly separate core from non-core roles.
  - So learned verb contracts should be stored *per argument pattern*, not per word.
  - Levin's 1993 verb classes, which group verbs by the argument alternations they allow, are the linguistic counterpart of grouping verbs by role contract.

## 4. Ports, routes, and fast vs deep reasoning (key / lock / phone)

The transcript's final split is right:
- the **port** answers "where can it pair?";
- the **route** answers "what state change does that pairing take part in?";
- reasoning runs **affordance-first and fast**, then goes **structurally deep** when it has to tell options apart or improvise.

In VESSEL-3 terms:
- **Ports already have a type at the lane level.** A cell lane carries *material* and a word lane carries a *signal*. "The phone supplies a message, the keyhole needs a physical part" is exactly cell vs socket. That rejection is grammatical, so it needs no English and no probe.
- **A route is the gated pipe (or join) that the port can influence.**
  - The lock has one "locked" state with two routes into it: a gate fed by the mechanical code, OR (through a join) a gate fed by the wireless socket.
  - Asking the phone for its battery status is a successful *binding* that changes nothing on the locked route. M1's pressure and flow terms can already tell those two outcomes apart.
- **Fast filtering means a cache of certified verdicts plus lane-kind compatibility.**
  - It is not a definition. A miss is Untested, never "impossible".
  - The deep path is M1's binder working over parts, which is exactly what the transcript describes for "improvising with a rock".
  - This is the `IVesselBindingSource` seam: first the profile source, then the structural binder as fallback, both budgeted.
- **Why this is not an English tag dictionary:** the cache key is a *structural* response (a goal template, its role slot and the lane kinds involved) under a relabel-invariant body fingerprint. "Key" never appears; "contributes a code word to a gate on a pipe that changes this landmark" does.
- **The honest wall:** telling five physical keys apart by shape is geometry. In M2 it can only be a code-word match, labelled as a stand-in.

## 5. Sources: what carries over and what fails

| Source | What carries over to Gojo | What fails or needs care |
|---|---|---|
| Gibson (1979), Chemero (2003) | Affordances are relational, so keep the partner in the scene | The ecological view resists internal representations; we need them for planning |
| Norman (1988) | Perceived affordance vs actual affordance = profile vs certified run | — |
| Pustejovsky (1995), qualia | Constitutive / Agentive / Telic / Formal = body / derivation / profile / class. Type coercion ("use a rock as a table") = binding by role | The lexicon is hand-written, so its qualia must become certified evidence |
| Wille (1982); Ganter & Wille (1999), FCA | The Galois connection *is* the noun ↔ verb duality, and closure is upward discovery | Lattices can blow up; plain FCA is two-valued |
| Mitchell (1977/1982), version spaces; Plotkin (1970), least general generalisation; Winston (1970), near misses | Reverse discovery and the central role of negatives | Version spaces are brittle under noisy labels, so readiness must be factored out first |
| Peirce, abduction | Propose → certify (Axiom 1) | — |
| Krüger et al. (2011), Object-Action Complexes | Object + action + predicted change + learned reliability | — |
| Rosch (1975) | Prototypes = expectations, not membership tests | Must not become feature tallies |
| Barsalou (1983), ad hoc categories | Goal-derived categories ("things to carry water in") are exactly what M1 goals produce | — |
| Moore (1956) | The limit on inferring structure from behaviour | — |

## 6. Two falsifiable, name-stripped M2 experiments (no geometry or typed stock needed)

**E1: Forward synthesis with lesion checks.**
- **Setup:**
  - Generate about 20 hidden small bodies from a grammar: a bounded cell, plus optional gated exit, optional exterior leak, an optional rupture gate driven by load, and an optional proxy port for a lid.
  - Give Gojo only the *verdict vectors* for 4 training uses, positives and avoidances.
  - Synthesise candidate structures as the Repair `MinimalClass` from a blank body.
- **Predictions (each one can fail):**
  - (i) With positives only, the class has more than one member for at least half of the bodies (underdetermination shows up).
  - (ii) Adding avoidance cases strictly shrinks it.
  - (iii) For every candidate, predictions on 2 **held-out uses** and on **single-lesion co-failure** (does deleting the inferred shared part break both uses in the *hidden* body?) agree with the hidden body.
  - (iv) **There are zero false-safe predictions:** no candidate ever predicts Supports where the hidden body gives Breaks. Untested is allowed.
- **Failure condition:** if avoidances do not shrink the class, or if lesion predictions are no better than chance, then "affordances discover structure" is false as stated.

**E2: Reverse contract learning plus the round trip.**
- **Setup:**
  - Take a pool of about 12 name-stripped bodies.
  - Take a verb = a delivery goal template with the source role left open.
  - Certify each body in that role, *after* a Live readiness attempt (so "not ready" is separated from "wrong structure").
  - Learn S by least general generalisation over the participating substructures from the transfer records, and G from the near-miss negatives.
- **Predictions:**
  - (i) The learned contract classifies held-out bodies correctly, with nothing silently counted as safe.
  - (ii) It is unchanged when cells, pipes and machines are renumbered.
  - (iii) It is minimal: dropping any conjunct admits a known negative.
  - (iv) **Round trip:** feed E1's synthesised bodies into E2, and the contract E2 learns should recover the training goal's role (A'' = A).
- **Failure condition:** if the contract depends on numbering or misclassifies more than 1 in 6 held-out bodies, the reverse direction is not yet structural.

**Bottom line:**
- The transcript's instinct is sound: uses are strong evidence about structure, and verbs and nouns constrain each other.
- But behaviour pins down *classes*, not parts. Lesions and near-miss avoidances pin down parts, and origin pins down intent.
- Build M2 around those three sources of evidence, all four-valued, all certified, and compute only on demand.
