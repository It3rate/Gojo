# Next-Milestone Planning Brief: Layer-2 Frame Architecture & Composing Beyond Mechanical Patterns

This is **Phase 1 of a 2-phase planning synthesis** across Codex, Claude, and Antigravity. Take your time and be thorough—this plan will guide our next real engineering & experimental milestone.

## Required Reading (All Archived in `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/`)
Please read **all three models' outputs** across the last three inquiries, plus the current C# runtime files if helpful:
- `NextRound/README.md`
- Inquiry 1 (Workhorse Core, Slot-Filling, Flow vs. Object, Nouns): `inquiry_composition_and_nouns_{codex,claude,agy}.md`
- Inquiry 2 (Nouns as Potential Flow, Steady States, Verbs, Scale): `inquiry2_nouns_verbs_scale_{codex,claude,agy}.md`
- Inquiry 3 (Literature Deep Dive & Layer-2 Frame Architecture): `inquiry3_frames_literature_{codex,claude,agy}.md`
- Current `VESSEL-3` runtime & library: `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/` (`VesselModel.cs`, `VesselRuntime.cs`, `VesselEdits.cs`, `VesselCompare.cs`, `VesselStitch.cs`, `VesselOutcomeTable.cs`, `VesselPartialIndex.cs`, `primitives_library.md`, `composition_guide.md`).

## The User's Goal for This Milestone
- Stitch together small `VESSEL-3` machines and **define things beyond purely mechanical patterns** (higher-level concepts, crystallized multi-machine units, nouns carrying both physical structure and defeasible intended utility / default expectations, relational/event frames).
- Nail down how we structure these larger concepts into a **clean, grounded Layer-2 Frame architecture** (still not full natural language, of course—but a much wider, honest capability of expression).
- Set up clean, executable foundations for **idea segmentation** and **degenerate phrases**.
- Stay strictly faithful to Gojo's discipline: zero floats/`System.Math`, zero hidden English-tag magic inside the runtime, verifiable behavior, and honest refusal/openness where evidence is missing.

---

## Required Sections in Your Plan (Write to `__OUTFILE__`, Do NOT edit repo files or run git commands)

### 1. Cross-Reading Audit: What to Take & What to Leave From All Three Peers
- Explicitly evaluate the best ideas and sharpest warnings from **Codex**, **Claude**, and **Antigravity** across Inquiries 1–3.
- State clearly **what you adopt**, **what you modify**, and **what you reject or defer** (with crisp reasons—don't rubber-stamp everything!).

### 2. Current-State Audit: What Is Expressible Today vs. What Is NOT Expressible Today
- Grounded in the actual C# code in `Gojo.EncodingC/Vessel/` today (`VesselStitch`, `Reopen`, `VesselCompare`, `VesselOutcomeTable`, `VesselPartialIndex`, `VesselEdits`, `primitives_library.md`), give an honest inventory of:
  - What already works cleanly (and should be reused rather than rebuilt), and
  - **What is genuinely NOT expressible or doable today** (concrete structural bottlenecks, missing abstractions, and places where we currently have to fake things or hit a ceiling).

### 3. Proposed Layer-2 Architecture: What Now Becomes Expressible & Doable (With Concrete Examples)
- Lay out your concrete, cohesive Layer-2 architecture:
  - **Representation:** What exact C# types / data structures / optional minimal text format (or zero-grammar-change layer over `VESSEL-3`?) define a **Crystallized Frame**, **Default Expectation / Noun Record**, **Role Signature**, **Phase Nucleus & Certificate**, and **Frame-to-Frame Operators** (`NEST`, `CHAIN`, `VIEW`, `DRIVE`, `REFINE`, `OBSERVE`, `Deviates_from`)?
  - **Key architectural decisions:** Take a firm, defensible stand on the big open forks from Inquiry 3:
    1. Flat compiled `VESSEL-3` + correspondence witness vs. first-class nested `VESSEL-4` syntax?
    2. How are **probe suites** authored/generated so they don't become the new FrameNet bloat?
    3. How is **coarse phase soundness** checked (and enforced under composition / zoom triggers)?
    4. How do **default expectations vs. live deviations** (*broken bucket vs. colander*, *leaves*, *sitting on a box*) work structurally without hardcoded ontologies?
    5. How much of **agent/body scale, mobile containment, typed stock, or non-physical fields** belongs in *this* milestone vs. explicitly deferred?
  - **Before-and-After Concrete Examples (4–6 examples):** Show specifically what was **not expressible** (or had to be faked/brittle) in Layer 1 alone and what **now becomes cleanly expressible and testable** under your Layer-2 design—covering a mix of event frames, nouns with defaults/deviations, contextual reuse, idea segmentation, and degenerate phrases (e.g., *Deliver [arrival vs. acceptance + send/receive views]*, *Broken bucket vs. Colander*, *Sitting on a sturdy vs. flimsy box*, *Explosion [spark vs. last straw]*, *Goal-pursuit with obstacle & revision*, *Leaves / seasonal natural course*). Be equally honest about **what is STILL out of scope** after this milestone.

### 4. Concrete Phased Roadmap for This Milestone
- Break the milestone into **3–5 concrete, verifiable stages** (Stage 0 / 1 / 2 / 3...), each with:
  - Exact deliverables (C# files/APIs, specimen/frame libraries, probe suites, tests),
  - Concrete **definition of done / falsifiable acceptance tests** (including blind or probe-separation experiments),
  - Key risks and how each stage de-risks the next before committing to heavier syntax or abstractions.

Take all the time you need to make this your strongest, sharpest, most buildable plan. When `__OUTFILE__` is written, reply with a 1-line confirmation.
