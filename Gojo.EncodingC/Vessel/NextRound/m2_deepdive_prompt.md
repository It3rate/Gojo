# Milestone 2 Deep-Dive Discussion: Bidirectional Noun ↔ Verb Structural Discovery & `NounAffordances.md`

Please read `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/NounAffordances.md` in full (it is a ~600-line brainstorming transcript from the user exploring how noun affordances, open partner ports, and verb requirements interact).

The user specifically asked everyone to **dig deeply into `NounAffordances.md`**, draw on **relevant sources/literature**, and **push back candidly** wherever the thinking hits, misses, or needs sharpening—with special focus on:
> *"Using affordances of nouns to discover the potential structures of the nouns themselves, and possibly the same in reverse for verbs."*

Please write a thoughtful, rigorous, plain-English analysis (~80–120 lines — clear prose, concrete examples, no C# boilerplate yet) to **`__OUTFILE__`**. Do **NOT** edit code or run git commands. Cover these five parts:

1. **Where `NounAffordances.md` Hits vs. Where to Push Back:**
   - What ideas in the transcript are genuinely strong breakthroughs for Gojo/Vessel?
   - Push back sharply on weak spots, over-extensions, or hidden traps (e.g., affordances *underdetermining* structure; how do you actually know when two verb roles merge onto the *same* internal part vs. two separate parts; "nouns as almost only affordances" vs. structural invariants & origin; metaphorical vs. physical affordances; what `VESSEL-3` can do today vs. what hits `W-typed`/`W-mobile`/geometry walls).
2. **Forward Discovery: Affordances (+ Avoidances) → Potential Noun Structures:**
   - Given a set of verbs/affordances (and negative/avoidance boundaries!) that an unknown noun satisfies or violates, how can Gojo infer or synthesize **potential minimal structures** of the noun?
   - How does the upward-closure discovery loop (*bucket → pour → container → trash storage*) work honestly as **hypothesis generation + runtime verification**, rather than hallucinated property inheritance?
   - How do **avoidances / co-failures** help pin down structure when positive affordances alone underdetermine it?
3. **Reverse Discovery: Nouns → Potential Verb Structures:**
   - Run the user's insight in reverse: given a set of nouns that **succeed** vs. **fail** in a verb's participant slots (e.g., *bucket, cup, open valve on tank* succeed as `pour` sources; *sieve, flat plate, sealed can* fail), how can Gojo infer or sharpen the **minimal structural requirement (skeleton / role contract)** of the verb itself?
   - Notice the symmetry with our 36-item blind benchmark's `SYN` equivalence classes and Milestone 1's `VesselPlanner`: is there a true bidirectional duality here, or where does the symmetry break?
4. **Ports, Routes & Fast-vs.-Deep Reasoning (The Key / Lock / Wireless Phone Thread):**
   - Assess the transcript's split between thin **ports** (*where it can pair*), **affordance routes** (*what state change that pairing achieves*), and **two-stage reasoning** (*fast affordance-first filter* vs. *deep structural zoom-in when disambiguating 5 keys or improvising with a rock*). How does that map cleanly onto `VESSEL-3` + Milestone 1's `IVesselBindingSource` without building an English tag dictionary?
5. **Sources & Concrete M2 Experiments:**
   - Bring in relevant formal/cognitive/linguistic/robotics literature (e.g., Gibson/Chemero affordances, Pustejovsky's Qualia/Generative Lexicon, Formal Concept Analysis / Galois connections, Object-Action Complexes, Fillmore/Goldberg Frame/Construction Grammar, Rosch prototypes, Peirce abduction, etc.—cite only what you know accurately and say concretely what transfers vs. what fails for Gojo).
   - Propose **1–2 concrete, falsifiable, name-stripped `VESSEL-3` experiments** that directly test bidirectional noun↔verb structural discovery within Milestone 2 (without needing M3 `W-typed`/`W-mobile`/3D geometry).

When `__OUTFILE__` is written, reply with a 1-line confirmation.
