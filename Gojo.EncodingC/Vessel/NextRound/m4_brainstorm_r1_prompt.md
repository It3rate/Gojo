# Milestone 4 Systematic Brainstorm — Little Words, Deep Structural Schemas & Real Core Gaps

**Baseline:** Commit `98342eb5` (Core `VESSEL-4` locked, 984/984 tests passing).

## Why We Are Stepping Back (User Feedback)

After reading our Round 1 & 2 synthesis, the user raised an important sanity check:
1. **Avoid anchoring on random examples:** Earlier, the user happened to mention *moving a container*, *breaking up*, and *not seeing anymore*, and our entire Round 1/2 design immediately centered on *carry*, *fracture*, and *occlusion*. Before modifying the Core engine, we should do a **systematic, unbiased brainstorm** across the full landscape of everyday structural concepts to see what is *actually* missing—maybe it really is just 2–3 things, or maybe we missed equally fundamental primitives!
2. **Cross-domain "little words" distill core structural skeletons:** Looking across all usages of a little word like `"in"` (*in a box*, *in an hour*, *in trouble*, *just in time*, *in and out of trouble*) reveals a tiny, wide-ranging **structural skeleton** (an interior, an exterior, and a boundary) that stretches across space, time, and state. Because these core ideas are small and wide-ranging, they also make ideal **top-level structural filter keys** when a runnable machine's own signature serves as its memory lookup key.
3. **Plain language first, lighter on C# implementation names:** Write clearly in **plain, concrete language with vivid everyday examples** (avoid dumping C# class/method names except where strictly needed to check a real Core `V 4` boundary).
4. **Order of work:** We do **not** need to build a full retrieval engine yet—we want to flesh out the **little-word / structural-schema map first**, build what already works on frozen Core `V 4`, and only extend Core for genuinely proven, general walls (while keeping retrieval-friendly structural signatures in mind as a design constraint).

---

## The 7 Closed-Class Families to Survey Systematically

Do not cherry-pick—survey across ALL 7 families:
1. **Reference & Quantity:** `a`, `the`, `some`, `none`, `all`, `every`, `each`, `both`, `same`, `another`, `one more`, `this`, `that`
2. **Space, Containment, Support & Path:** `in`, `into`, `out of`, `inside`, `through`, `around`, `across`, `on`, `under`, `against`, `attached`, `apart`, `near`, `far`, `between`, `behind`
3. **Time, Tense & Aspect:** `was`, `is`, `will be`, `still`, `already`, `not yet`, `just`, `until`, `while`, `since`, `again`, `starts to`, `stops`, `keeps ...-ing`, `finishes`
4. **Force Dynamics & Causation:** `make`, `let`, `prevent`, `keep from`, `help`, `try`, `fail`, `despite`, `because`, `if`, `unless`, `can`, `must`, `without`
5. **Transformation, Combining & Splitting:** `become`, `turn into`, `combine`/`mix into`, `split`/`break into`, `consume`, `produce`, `grow`, `shrink`, `open`, `close`
6. **Degree & Comparison:** `more`, `less`, `most`, `enough`, `too much`, `almost`, `barely`, `half`, `as ... as`
7. **Perspective, Access & Exchange:** `from`, `to`, `by`, `with` (instrument vs. accompaniment), `of`, `give`/`take`, `come`/`go`, `show`/`hide`, `here`/`there`

---

## Questions for the Brainstorm (Target: 900–1400 words, Plain Language!)

### Q1. Distill the Core Structural Skeletons ("Image-Schemas") Across All 7 Families
Using the user's `"in"` insight (*in a box / in an hour / in trouble / just in time / in and out of trouble*), distill the **small set of deep, cross-domain structural skeletons** that underlie these 7 families.
- For each skeleton, explain in plain language what its physical/structural shape is and show **3+ different "little words" or domains** that reuse it.
- Call out **surprising unifications** where words that look different turn out to be variations of the same skeleton (e.g., `on` vs. `in`, `until` vs. `in time`, `let` vs. `prevent` vs. `despite`, `with` as instrument vs. catalyst).

### Q2. Honest Audit of Frozen Core `V 4` — What Already Works vs. What Truly Hits a Wall?
Check EVERY one of the 7 families honestly against what Core `V 4` (commit `98342eb5`) can actually do today:
- **Works cleanly TODAY on Core `V 4`** (purely by composing structured observations, timelines, counterfactuals, and library machines):
  - Pay special attention to **Force Dynamics** (`make`, `let`, `prevent`, `try`, `despite`, `because`), **Catalysts/Instruments** (`with a knife` without consuming the knife), **Time/Aspect**, **Reference (`a`/`the`)**, and **Degree (`enough`/`too much`/`almost`)**. Explain *how* they work in plain language (and be brutally honest about any edge case where `V 4` only fakes it!).
- **Genuinely hits a wall on Core `V 4`:**
  - List **every** distinct structural wall across all 7 families—not just *carry* and *occlusion*!
  - Specifically stress-test:
    1. **Co-movement / attachment** (*in* a moving box AND *on* a moving tray),
    2. **Selective visibility / occlusion** (*behind*, *between*, *show/hide* for one observer without erasing reality for another),
    3. **Local transformation, combining & splitting** (*ice turns into water*, *flour + water become dough*, *one thing splits into two pieces*, *something wears out / changes state*),
    4. **Dynamic group quantification** (*every* box in the room, *each* person gets one),
    5. **Anything else we haven't thought of yet!** (e.g., *copying/broadcasting non-conserved information vs. moving conserved matter*, *relative rates/speeds*, *ongoing incomplete actions* like *"she was crossing the street when..."*, *cycles/rhythms*, *conditional/nested scope*.)

### Q3. The Smallest, Most General Set of Missing Core Primitives
Look at every genuine wall you found in Q2:
- Which ones **truly** need a small, general core engine primitive (because any library workaround cheats or breaks conservation/locality/honesty)?
- Which ones look like walls at first glance, but actually **collapse into an existing V4 capability or into one of the other primitives**?
- Give your crisp, minimal ranked list of missing core primitives (e.g. 2, 3, or 4 total)—explaining in plain language *why each one is irreducible* and *how many little words across multiple families it unlocks at once*.

### Q4. Designing for Future Lookup + Concrete Next-Step Plan (On Frozen Core `V 4` First)
1. **Runnable-machine signatures as keys:** In plain language, explain how the small set of core structural skeletons from Q1 can double as the **coarse top-level signature** of any runnable machine (so later, lookup filters by *"has a boundary-crossing + tendency-blocked + visibility-loss shape"* before running anything—no English tags needed).
2. **Concrete first build step on frozen Core `V 4`:** Before touching Core `V 4`, what exact, tight **Little-Words Compositional Layer & Empirical Wall-Test Suite** should we build first on top of `V 4`? Give 5–6 vivid everyday test scenarios (mixing things `V 4` *should* pass cleanly—like *"held back by a dam"*, *"just in time"*, *"not yet full"*, *"moved despite resistance"*—and things that *prove* the exact boundaries where Core `V 4` hits a wall).

---

## Output Instructions
Write your brainstorm response to:
- **Codex:** `Gojo.EncodingC/Vessel/NextRound/m4_brainstorm_r1_codex.md`
- **Claude:** `Gojo.EncodingC/Vessel/NextRound/m4_brainstorm_r1_claude.md`
- **Agy:** `Gojo.EncodingC/Vessel/NextRound/m4_brainstorm_r1_agy.md`

Keep the writing **clear, direct, plain-language, and example-rich** (minimal C# jargon!). Do **not** modify any C# source files.
