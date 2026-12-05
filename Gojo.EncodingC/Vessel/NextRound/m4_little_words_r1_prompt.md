# Milestone 4 Strategy Discussion — Round 1: Little Words, Innate Substrate, and Structural Retrieval

**Baseline:** Commit `98342eb5` — **Core `VESSEL-4` (`V 4`)** is promoted, 3-model audited, and SHA-256 locked (`Gojo.Encoding/Core/Vessel/`, 21 files; unified `Plan/` & `Nouns/`; shadow `Typed/` and `Identity/` retired; 984/984 tests green).

## User Framing & Motivation

After reviewing our 20-clause expressiveness audit and promoting Core `V 4`, the user highlighted three connected directions for the next stage of Gojo:

1. **World knowledge vs. encoding machinery:** Many things we couldn't express in the 20-clause test (e.g. water expanding when freezing, origami folding, stacked boxes becoming unstable under gravity) are *learned world knowledge* rather than missing low-level encoding syntax—as long as Gojo can encode, store, retrieve, and simulate expectations as executable machinery.
2. **The "almost-innate" physical/logical substrate:** Between raw Core `V 4` and domain-specific world knowledge sits a small, deep layer of expectations so fundamental that they later serve as the literal structure of social/abstract metaphors (e.g., *"Two people were close, they broke up, and now she doesn't see him anymore"* = proximity, contact, fracture, and occlusion). A flagship example is **mobile/nested containment**: putting an object into a container and moving the container moves the object with it.
3. **"Little words" (closed-class grammar) + LLM-free structural memory & retrieval:**
   - Closed-class language elements—prefixes, suffixes, prepositions, number, tense/aspect, modality, negation, containment/proximity, agreement—sit right on the seam between innate primitives and learned world facts.
   - Memories aren't passive records; they are **mechanisms to reconstruct / predict**. In Gojo, stored information and executable mechanisms are the same kind of object.
   - Right now, an LLM is doing most of the concept-to-structure lookup. We want Gojo itself to see a situation with certain structural anchors and **efficiently retrieve and compose** the relevant stored mechanisms or affordances—without an LLM in the loop and without brute-forcing the entire library.

---

## Questions for Round 1 (Independent Positions)

Please read `Gojo.Encoding/Core/Vessel/README.md` (and skim `Nouns/` & `Plan/` as needed at `98342eb5`), then answer the four questions below concisely and concretely (target **800–1300 words**). Be direct, take real engineering positions, and avoid vague hand-waving.

### Q1. Closed-Class "Little Words" Taxonomy on Core `V 4`
Take a representative set of closed-class grammatical / functional concepts:
- **Number & individuation:** singular, plural, mass vs. countable, quantifier (*all / some / none / one more*)
- **Spatial containment & contact:** *in / into / out of / inside / through*, *on / against / near / far / between / apart / attached / broken*, *hidden / occluded / visible*
- **Time, tense & aspect:** *past / present / future*, *continuous / still / ongoing*, *already / just / until / while / again / before / after*
- **Negation, absence & modality:** *not / without / never*, *can / cannot / must / if...then*
- **Perspective, voice & agreement:** *from / to / by / with / of*, active vs. passive, grammatical class/gender agreement

Partition them cleanly into three buckets:
1. **Already natively expressible in Core `V 4`** (name the exact Core `V 4` / `Plan` / `Nouns` mechanism—be honest if it's only partial!).
2. **Requires a small, deep innate substrate extension** (name the exact missing primitive and why `V 4` cannot faithfully emulate it without cheating).
3. **Learned world-model / convention** (belongs in stored reconstructive memory, NOT in Core).

### Q2. The Innate Substrate Razor (`W-mobile` + Proximity / Contact / Fracture / Occlusion)
- Where should we draw the line between **Core `V 5` kernel extensions** vs. **reusable library machines**?
- Specifically: what is the **smallest, cleanest, non-geometric physical primitive** (staying discrete, integer-only, zero floats, zero 3D engine!) that gives us:
  - **Mobile/nested containment** (*move container => moves contents* without copying/destroying parcel identities or breaking the one-taker law), AND
  - **Proximity / contact / fracture / occlusion** (or can some/all of those already be built from V4 + one tiny primitive like dynamic seam gating / mobile cells / visibility occlusion)?
- Call out the #1 architectural trap or invariant break we must avoid (e.g., breaking `RelabelCheck`, one-taker law, parcel conservation, or exploding state space).

### Q3. Memories as Reconstructive Mechanisms & LLM-Free Anchor-to-Affordance Retrieval
Suppose Gojo accumulates hundreds or thousands of learned mechanisms (noun bodies, verb/facet slices, causal laws, micro-worlds like "stacking under gravity", "freezing expands", "container carries contents").
- **What is the stored memory unit?** (Be concrete in terms of Gojo types: templates, facet slices, certified contracts/witnesses, composition recipes?)
- **How does LLM-free lookup work from observed anchors to candidate mechanisms?** Given an active scene or query with observed anchors (pressures, diffs, port shapes, kind/order atoms, phase/expectation signatures—building on `VesselShapeBucket`, `VesselBodyKey`, `VesselRoleAtom`, `VesselPartialIndex`), design a concrete **coarse-to-fine index & retrieval pipeline** that finds relevant mechanisms efficiently (sublinear / inverted-index / trie / lattice) without scanning and simulating everything.
- **How does metaphorical / cross-domain retrieval work** (e.g., *close -> broke up -> doesn't see* matching contact -> fracture -> occlusion) **without** English tags or false-safe hallucinations? How does `VesselCertify.Path` remain the sole judge at the end of retrieval?

### Q4. Recommended Next Milestone (M4)
Propose the sharpest, highest-leverage **Milestone 4** design:
- What should M4 build first—**Little Words + Retrieval**, **`W-mobile` + Substrate**, or a tightly scoped **coupled slice of both**?
- Give **3–5 concrete falsifiable wall-breaker tests** that would prove M4 actually solved something non-trivial (not just overfitting toy examples).
- State explicitly what M4 must **leave out** to stay tight and clean.

---

## Output Instructions
Write your Round 1 response to:
- **Codex:** `Gojo.EncodingC/Vessel/NextRound/m4_little_words_r1_codex.md` (in your worktree — also echo the path when done)
- **Claude:** `Gojo.EncodingC/Vessel/NextRound/m4_little_words_r1_claude.md`
- **Agy:** `Gojo.EncodingC/Vessel/NextRound/m4_little_words_r1_agy.md`

Do **not** modify any C# source files in this round—this is a pure design & strategy round. After all three finish, Round 2 will share everyone's Round 1 docs so you can critique, steal the best ideas, and converge.
