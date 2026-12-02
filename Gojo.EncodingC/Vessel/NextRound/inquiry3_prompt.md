# Research Round: Meso-Level Frames, Event Schemas & Crystallized Multi-Machine Units

This is **not** a race or an arena. Take your time and research as deeply as you need—this layer is likely to be structurally fundamental for Gojo and `VESSEL-3`.

## Background & Context From the User

Building on Inquiry 1 (`NextRound/inquiry_composition_and_nouns_*.md`) and Inquiry 2 (`NextRound/inquiry2_nouns_verbs_scale_*.md`), the user clarified and pushed the discussion to the next architectural layer:

1. **Nouns as Default Expectation Bundles (Not Rigid Requirements):**
   - The structures behind a noun aren't brittle necessary/sufficient rules—they are **intended utilities** (for artifacts) and **default physical/behavioral expectations** (for natural things like *leaves on trees*, which don't have human utility yet carry strong expectations: attached to branch, turn color in autumn, drop in winter, help the tree breathe/gather energy).
   - A bucket with a hole is still a bucket because buckets are *intended* to hold/carry liquid; the hole is a deviation from the default.
   - Contextual reuse (*"using a box as a chair"* → *"sitting on a box"*, or *"using a chair as a box"*) works because context foregrounds one structural affordance without erasing the noun's core expectation bundle.

2. **Two Core Insights That Jumped Out Immediately:**
   - **Frames as concepts-with-empty-slots (living as standalone small machines):** Language has extensively explored relational/event grammar (*move, send, receive, deliver, swim-in, explosion*). A single word like **`deliver`** encapsulates a whole multi-actor constellation (`sender`, `receiver`, `carrier`, `payload`, `transmission`) and lets us reason about it *before*, *during*, or *after*—just like **`explosion`** encapsulates a whole event sequence in one thought—**without necessarily stepping through ticks**.
   - **Crystallization into a unit:** Understanding these frames should show us how **multiple small `VESSEL-3` machines bind together and crystallize into one larger reusable unit** that stands on its own (and can be zoomed into for ticks only when needed).
   - The user also noticed the recurring **Goal / Narrative Arc** (*Actor + Start State → Goal → Aspirational Path → Obstacles / Helpers / Updates → Satisfied / Missed / Changed Goal*) as a candidate glue structure connecting smaller machines.

3. **Important Guidance:**
   - The user's off-the-cuff examples (*deliver, explosion, goal-arc, box-as-chair, leaves*) are **starting intuitions, NOT a prescribed roadmap**.
   - We want to **learn deeply from people who have already studied this thoroughly**—both classic/modern literature and real systems—and extract what fits Gojo / `VESSEL-3` cleanly (while rejecting bloat or ungrounded symbolic baggage).

---

## Literature & Prior Art to Examine

Please look deeply into **both** the specific leads the user mentioned **and** any other high-signal literature, books, or formalisms you know (or can research via web/docs if available):

- **FrameNet & Frame Semantics** (Charles Fillmore et al.) — core vs. non-core Frame Elements, frame-to-frame relations (*Inheritance, Using, Subframe, Precedes, Causative_of, Inchoative_of, Perspective_on*), and what makes FrameNet powerful vs. where its ~1,200 English-centric frames bloat.
- **Beth Levin's *English Verb Classes and Alternations*** (and VerbNet / Jackendoff / Dowty) — how verb alternations expose underlying physical/causal event structure (*locative/spray-load, causative/inchoative, transfer/conveyance, creation/transformation, change-of-state, contact/impact*).
- **Broader foundational literature (pick the highest-signal ones—don't just name-drop; extract concrete structural mechanisms!):**
  - **Leonard Talmy — Force Dynamics** (*Agonist vs. Antagonist*, tendency toward rest/motion, causing, letting, hindering, helping—how closely does this map to `VESSEL-3` pipes, gates, walls, and spare outlets?)
  - **James Pustejovsky — *The Generative Lexicon* (Qualia Structure)** (*Formal, Constitutive, Telic, Agentive* roles + type coercion—how cleanly does this handle *box-as-chair*, *broken bucket*, *toy apple*, *leaves*?)
  - **Roger Schank — Conceptual Dependency (CD), Scripts & Plans** (small basis of primitive acts like `PTRANS`, `ATRANS`, `PROPEL`, `INGEST`, `MTRANS`, plus goal/obstacle scripts)
  - **Vendler / Moens & Steedman — Aspect & the Event Nucleus** (*Preparatory Process → Culmination → Consequent State*—how does this explain `Before / During / After`, *stream* vs. *deliver* vs. *explosion*, and temporal compression without tick-counting?)
  - **Lakoff / Johnson / Mandler — Image Schemas** (`CONTAINER`, `SOURCE-PATH-GOAL`, `LINK`, `FORCE`, `BLOCKAGE`, `BALANCE`, `CYCLE`, `SUPPORT`, `SCALE`)
  - **Qualitative Process Theory (Forbus) / Petri-Net Hierarchies / Bond Graphs / Wiring Diagrams & Operads (Spivak/Fong)** — formal models of how small dynamical machines **crystallize** into coarse black-box units with typed interfaces and multi-resolution unfolding!
  - **Anything else you believe is genuinely decisive** (e.g., Wierzbicka's NSM, Fauconnier & Turner's Conceptual Blending, Gibson's Affordances, PropBank/AMR, etc.).

---

## What to Deliver

Please write a thorough, crystal-clear, well-structured research document to **`__OUTFILE__`** (do **NOT** edit repo files or run git commands). Cover these five sections:

### 1. Literature Synthesis: What to Steal & What to Avoid
- Identify the **5–8 highest-leverage works/frameworks** for Gojo.
- For each, name the **exact structural idea** worth adopting into Gojo/`VESSEL-3` AND the **specific trap or bloat** we must leave behind.
- Explicitly address **FrameNet** and **Beth Levin (*English Verb Classes and Alternations*)**.

### 2. Architecture of a Meso-Level Frame ("Concept With Empty Slots") in Gojo / `VESSEL-3`
- How should a **Frame / Event Schema** be represented so it lives as a standalone concept-machine with open slots (and preserves Gojo's commitment to structural/physical grounding rather than arbitrary English tags)?
- **Temporal Compression & Multi-Resolution Unfolding:** How do we reason over `Deliver` or `Explosion` in *Before / During / After* (or Event Nucleus) phases **without counting ticks**, while still allowing a clean **zoom-in** to `VESSEL-3` micro-ticks whenever an obstacle, race, or failure forces detailed simulation?
- **Crystallization Into a Unit:** What is the exact mechanism by which multiple small `VESSEL-3` machines bind together and *crystallize* into one reusable higher-level unit (compare encapsulation/ports, operadic wiring/nesting, Subframe/Precedes composition, and Perspective_on / foregrounding like *box-as-chair*)?
- **Default Expectations vs. Live Deviations:** How do Pustejovsky-style default expectations (telic/constitutive/agentive/ecological) coexist cleanly with live physical instances (*broken bucket*, *rotten apple*, *leaves*, *sitting on a box*)?

### 3. Candidate Starter Basis (~15–30) of Fundamental Layer-2 Frames
- Propose a concrete, literature-grounded starter inventory of fundamental Layer-2 frames/schemas (not 1,200 FrameNet entries—a tight, high-coverage basis!), noting **which traditions converge on each one**.
- Group them cleanly (e.g., Conveyance/Transfer, Containment/Support/Spatial, Force/Causation/Enablement/Blockage, Change-of-State/Rupture/Creation/Consumption, Exchange/Coordination, Perception/Communication, and Agency/Goal-Pursuit).
- Show **which frame-to-frame relations** (e.g., *Subframe, Precedes, Perspective_on, Specializes/Inherits, Causes, Uses*) do the real compositional heavy lifting.

### 4. Three Worked Examples (Compressed Frame ↔ Grounded `VESSEL-3` Expansion)
- Walk through **3 concrete examples** showing BOTH:
  - the **compressed Layer-2 Frame view** (roles, phase landmark, zero tick-counting), AND
  - how it **crystallizes from / unfolds into** our verified `VESSEL-3` primitives (referencing actual `P###` IDs from `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/primitives_library.md`).
- Include **`Deliver`**, **`Explosion`** (or another whole-episode noun), and **contextual slot-filling (`Sitting on a box` or `Swimming in a pool`)**.

### 5. Bridge to the Next Experiments: Idea Segmentation & Degenerate Phrases
- Briefly explain how this Layer-2 frame design sets us up for the user's two upcoming explorations:
  1. **Idea segmentation** (chunking a complex scene/story into frames & knowing when a higher frame eclipses sub-primitives), and
  2. **Degenerate phrases** (multiple distinct frame/primitive wirings expressing the same coarse meaning, and how probes tell them apart).
- Flag the **top 3 open design questions or risks** we should resolve before writing code.

Take all the time you need to make this deep, honest, and structurally crisp. When `__OUTFILE__` is written, reply with a 1-line confirmation.
