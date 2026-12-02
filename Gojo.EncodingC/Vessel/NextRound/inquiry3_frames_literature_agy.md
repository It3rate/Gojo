# Research Report: Meso-Level Frames, Event Schemas & Crystallized Multi-Machine Units for Gojo / `VESSEL-3`

*(Prepared for Gojo / `VESSEL-3` Layer-2 architecture design. Grounded in the canonical Gojo kernel rules in `GojoSystemPrompt.md`, the 196-primitive / 210-block verified library in `primitives_library.md`, `composition_guide.md`, and cross-disciplinary prior art in lexical semantics, cognitive linguistics, qualitative physics, and applied category theory.)*

---

## 1. Literature Synthesis: What to Steal & What to Avoid

Eight foundational traditions have tackled the exact problem Gojo now faces: **how small physical/relational primitives crystallize into reusable meso-level event schemas and default object bundles without collapsing into brittle English tag dictionaries.** Each gives Gojo one sharp mechanism—and one specific trap to leave behind.e

### 1.1 Charles Fillmore — Frame Semantics & FrameNet
- **What to steal:**
  1. **Core vs. Non-Core Frame Elements (FEs):** Core FEs are the *structurally necessary open slots* without which the event cannot close (e.g., `Sender`, `Recipient`, `Theme` for *Transfer*). Non-Core FEs (*Time*, *Place*, *Manner*, *Instrument*) are optional contextual attachments. In `VESSEL-3`, Core FEs map directly to mandatory formal slots (`C ?`, `K ?`, exported `O` sites); Non-Core FEs map to optional observer/modifier seams.
  2. **The 7 Frame-to-Frame Relations—especially `Perspective_on`, `Subframe`, and `Precedes`:**
     - `Perspective_on` (e.g., *Buy* vs. *Sell* over one neutral *Commercial_transaction*) maps almost 1-to-1 to **`VESSEL-3` port projection (`P175`) + orientation reflection (`M -`, `P053`)**: *one* internal machine, multiple public faces.
     - `Subframe` + `Precedes` define how a macro-event decomposes into ordered phase-machines.
     - `Causative_of` and `Inchoative_of` show how plugging an external initiator into an autonomous state-change frame produces a causative action without rewriting the internal physics.
- **What to avoid:**
  - **Lexical bloat (~1,200+ English-specific frames):** FrameNet creates distinct frames for encyclopedic cultural scenarios (*Hitchhiking*, *Being_incarcerated*, *Piracy*) and encodes meaning entirely in English FE strings. In Gojo (Axiom 1), meaning *cannot* live in string labels—if the English names are stripped, the connected structure must still distinguish the frames.

### 1.2 Beth Levin — *English Verb Classes and Alternations* (1993) *(+ VerbNet / Jackendoff / Dowty)*
- **What to steal:**
  - **Diathesis alternations as structural X-rays of underlying physics.** Levin showed across 3,000+ verbs that syntactic alternations reveal a small set of deep causal event templates:
    1. **Locative / *Spray–Load* Alternation** (*"load apples into the cart"* vs. *"load the cart with apples"*): Same physical transfer (`P023`), different **culmination landmark**! Variant A tracks payload depletion (`n_theme = 0`); Variant B carries a *holistic* reading—the container reaches capacity (`m_container = 0`, `P002`/`P127`).
    2. **Causative / Inchoative Alternation** (*"the window broke"* vs. *"the boy broke the window"*): Proves that *change-of-state* (`P088` Rupture) is an autonomous inner machine whose trigger slot (`K ?` / `C ?`) may be left internal/spontaneous or bound to an external `Causer`.
    3. **Conative Alternation** (*"hit the piñata"* vs. *"hit at the piñata"*; *"push the door"* vs. *"push against the door"*): Exposes the exact separation between **attempt/offer** and **culminated transfer**—which `VESSEL-3` already enforces natively (`offered = accepted + refused`, `b > 0` vs. `f > 0`, `P013` Wall)!
- **What to avoid:**
  - **Mistaking English lexical idiosyncrasies for physical law.** Why English bans *"pour the pitcher with water"* while allowing *"fill the pitcher with water"* is a lexical profiling convention, not a difference in fluid dynamics. Steal Levin's *causal event classes and alternation diagnostics*, not English subcategorization tables.

### 1.3 Leonard Talmy — Force Dynamics (1988, 2000)
- **What to steal:**
  - **The single cleanest causal taxonomy for `VESSEL-3`.** Talmy generalizes "causation" into an interaction between an **Agonist** (focal entity with an intrinsic tendency toward *rest* or *motion*) and an **Antagonist** (opposing force), yielding four steady-state patterns plus onset/extended shifts that map almost **bijectively** onto `VESSEL-3`:
    - **Causing** (Agonist tends to rest, stronger Antagonist forces motion) → active pipe `P`, `@L0` lever (`P047`), `P081` Amplifier, **`P099` Last Straw**.
    - **Blocking / Preventing** (Agonist tends to move, stronger Antagonist stops it) → **`P013` Wall (`b > 0`)**, `P072` closed Valve, `P075` Inhibitor Gate.
    - **Hindering / Strong Despite** (Agonist moves despite weaker Antagonist) → inflow beating bleed (`P014`, `P113`) or detouring/breaching past refusal (`P040` Bypass, `P088` Rupture).
    - **Onset Letting (Removal of Restraint)** (stronger Antagonist disengages, releasing Agonist's own tendency) → **`P100` Spark (Restraint-Opening Trigger)**! Talmy proves why Gojo's *Last Straw (`P099`)* vs. *Spark (`P100`)* contrast is not a quirky benchmark—it is a universal cognitive bifurcation between *causing* and *letting*.
    - **Helping** → parallel reinforcing conduit (`P078`, `P120`) or non-consumed catalyst (`P114`).
- **What to avoid:**
  - Treating Talmy's diagrams as complete physics: Force Dynamics abstracts away conservation, capacity limits, ratios (`k:1`), and multi-step staging, which `VESSEL-3` must retain underneath.

### 1.4 James Pustejovsky — *The Generative Lexicon* (1995)
- **What to steal:**
  1. **Qualia Structure as Default Expectation Bundles (not rigid necessary/sufficient rules):** Every noun carries four structured default dimensions:
     - **Constitutive** (parts, internal material/structural relations — e.g., a box's rigid walls and flat top; a leaf's stem attachment),
     - **Formal** (taxonomic/spatial/scale placement),
     - **Telic** (intended purpose/utility for artifacts — e.g., a bucket holds/carries liquid; extended to **Ecological / Natural-Function** defaults for natural kinds like leaves respiring and dropping in autumn),
     - **Agentive** (origin/creation/formation process — distinguishes a real apple grown on a tree from a factory-molded plastic apple).
  2. **Type Coercion & Exploitation (how *"sitting on a box"* works):** When a verb/frame (*Sit_on*) demands a `Support_Surface` slot and receives a `Box`, it does **not** mutate *Box* into *Chair* or require a dictionary entry `box_sense_4 = makeshift seat`. It *exploits* a live **Constitutive** port on *Box* (its load-bearing top surface) while leaving *Box*'s **Telic** containment expectation intact in the background.
  3. **Dot Objects ($\text{Type}_1 \bullet \text{Type}_2$) = `VESSEL-3` Pinned Multi-Face Sites (`P007`/`P008`):** Pustejovsky's classic dot objects (*Door* = $\text{Physical\_Barrier} \bullet \text{Aperture}$, *Book* = $\text{Physical} \bullet \text{Information}$, *Swimming Pool* = $\text{Water\_Basin} \bullet \text{Swimmer\_Space}$) explain **copredication** (*"He walked through [Aperture] the newly painted [Physical] door"*). In `VESSEL-3`, pinning independent facet cells via `J` (`P007`/`P008`) gives exact, label-free Dot Objects!
- **What to avoid:**
  - Purely symbolic type-lambda calculus over static word senses: Pustejovsky's formalism has no executable physics to *test* whether a cardboard box actually collapses (`P088`) when someone sits on it, or whether a leaky bucket fails its Telic goal (`g > 0`). Gojo grounds Qualia in live executable structure.

### 1.5 Marc Moens & Mark Steedman (1988) — Aspect & The Event Nucleus *(+ Vendler 1957)*
- **What to steal:**
  - **The Tripartite Event Nucleus** (`Preparatory Process → Culmination → Consequent State`) is the **exact temporal compression law** Gojo needs to reason in *Before / During / After* without counting ticks!
    - **Preparatory Process** = an active extended regime leading toward a limit (`Before` culmination).
    - **Culmination** = a punctual landmark crossing (zero-duration state transition).
    - **Consequent State** = the durable post-crossing regime (`After` culmination), which enables subsequent chained events (`Precedes`).
  - **Aspectual Coercion explains noun/verb fluidity:**
    - *Steady-state nouns* (*stream*, *flame*) = pure **Process** with no culmination landmark (`P019`).
    - *Punctual nouns/achievements* (*explosion*, *rupture*, *arrival*) = profiled at **Culmination**, with an optional zoomed-in preparatory buildup (`P113`/`P120`).
    - *Accomplishments* (*deliver*, *fill a bucket*) = full tripartite nucleus.
    - *Perfect / Result states* (*"delivered"*, *"broken"*) = stativized **Consequent State**.
- **What to avoid:**
  - Treating the Event Nucleus as a purely linguistic tense/aspect tagger; in Gojo, the three phases must be **grounded directly on a `VESSEL-3` landmark** (`-`, `-0`/`+0`, `+`).

### 1.6 Kenneth Forbus — Qualitative Process Theory (QPT, 1984)
- **What to steal:**
  - **Episodes & Limit Analysis (the formal bridge between micro-ticks and Event Nuclei):** QPT is arguably `VESSEL-3`'s closest historical ancestor in AI. It models physical systems via **Quantity Spaces** demarcated by **Landmarks** (below / at / above), **Direct Influences** ($I^+$, $I^-$ = pipes), and **Episodes**—maximal intervals during which the set of active processes stays qualitatively constant, ending *only* when a quantity hits a landmark (**limit analysis**).
  - **Why this is decisive for Gojo:** Stepping tick-by-tick (`t=1, 2, 3, ..., 47`) inside a steady unbroken episode adds zero qualitative information. QPT shows how a coarse **Episode transition** jumps directly from one landmark crossing to the next, while preserving exact correspondence with the underlying micro-process whenever you need to zoom in!
- **What to avoid:**
  - QPT's notorious **branching-ambiguity explosion** during qualitative simulation (when competing $I^+$ and $I^-$ influences have unknown relative magnitudes, QPT forks exponentially into all possible orderings). `VESSEL-3` avoids this by keeping integer widths/capacities available underneath for zoom-in AND keeping ambiguity local (`?` supports, outcome tables) rather than enumerating global worlds.

### 1.7 David Spivak & Brendan Fong — Operads of Wiring Diagrams & Open Dynamical Systems *(+ Hierarchical Petri Nets)*
- **What to steal:**
  - **The exact mathematical definition of Crystallization.** In Spivak's **Operad of Wiring Diagrams** ($\mathcal{W}$), a complex subsystem is an **outer box with a typed port boundary** whose interior is a wiring diagram connecting smaller boxes—and **operadic substitution** lets you nest diagrams arbitrarily deep while guaranteeing compositionality (*the behavior of the whole equals the composition of its parts' boundary contracts*).
  - Combined with **Hierarchical Petri Nets** (substitution transitions that fold a whole sub-net into one macro-transition and unfold it on demand), this gives Gojo a **rigorous two-resolution mechanism**: a crystallized Frame is a *Coarse Shell* (outer box + phase landmark) paired with a *Verified Interior Wiring Diagram* (the `VESSEL-3` machines wired via `VesselStitch`).
- **What to avoid:**
  - Continuous ODE algebras (Bond Graphs) or heavy category-theory syntax in the core format: Gojo needs discrete conserved integers, local refusal as data, and simple structural correspondence maps.

### 1.8 Roger Schank (CD / Scripts & Plans) & Lakoff / Johnson / Mandler (Image Schemas)
- **What to steal:**
  - From **Schank (1972–1977):** (a) The discipline of a **small universal act basis** (~11–25 schemas, not 1,200!), especially the sharp three-way split between **`PTRANS`** (physical location transfer, `P023`), **`ATRANS`** (ownership/exclusive-claim transfer, `P178`), and **`MTRANS`** (non-destructive information transfer, `P184`); and (b) the **Goal → Plan → Obstacle → Recovery arc** as the macro-glue when default scripts break.
  - From **Image Schemas (`CONTAINER`, `SOURCE-PATH-GOAL`, `LINK`, `FORCE/BLOCKAGE`, `BALANCE`, `CYCLE`, `SUPPORT`, `PART-WHOLE`, `SCALE`):** Independent cognitive confirmation that `VESSEL-3`'s physical primitives sit right at the pre-linguistic human conceptual bedrock—making them natural seeds for cross-LLM recognition without English tags.
- **What to avoid:**
  - Schank's rigid, hardcoded linear Scripts (which broke whenever reality deviated from the script's sequence) and Image Schemas' lack of executable operational semantics.

---

## 2. Architecture of a Meso-Level Frame ("Concept With Empty Slots") in Gojo / `VESSEL-3`

How do we turn these literature insights into a concrete, Gojo-faithful Layer-2 unit—without sneaking English semantics into side tables (`GojoSystemPrompt.md` §3, Axiom 1)?

### 2.1 Anatomy of a Crystallized Layer-2 Frame

A **Meso-Level Frame** is **not** a symbolic record or dictionary entry above `VESSEL-3`. It is a **crystallized multi-machine unit** defined by four structural parts:

```text
Frame F = (Interface Boundary, Phase Nucleus, Default Qualia / Expectations, Interior Wiring Diagram)
```

1. **Interface Boundary (The Open Slots — `Core` vs. `Optional`):**
   - **Material slots (`C ?`):** Formal unbound proxy cells that bind external participants (`Sender`, `Receiver`, `Payload`, `Container`, `Support_Site`), respecting the One-Taker Law (`P178`/`P179`).
   - **Control/trigger slots (`K ?`):** Formal unbound word sockets (`Authorization`, `Ignition`, `Choice`, `Release`, `Goal_Target`).
   - **Published port (`O`):** The ordered public face exposing the frame's **phase word**, **residue/tension witnesses** (`b`, `d`, `g`, `r`, `!`), and any **exported material handoff sites**.
   - **Unbound honesty:** Exactly as Gojo §2.5 requires, an unbound core slot reads as *open/waiting* (`Formal`), never fabricated zero—allowing the frame to exist standalone as a **"concept with empty slots"** (`Deliver` before you know who is delivering what!).

2. **Phase Nucleus (Temporal Compression via a Single `VESSEL-3` Landmark):**
   - Every event frame exposes a canonical **Phase Landmark `L_phase`** whose 4 `VESSEL-3` side words map **directly** to Moens & Steedman's Event Nucleus + Forbus's Episodes:

| `VESSEL-3` Word on `L_phase` | Event Nucleus Phase | QPT Episode Meaning | Example: `Deliver` | Example: `Explosion` |
| --- | --- | --- | --- | --- |
| **`-`** | **Preparatory Process** *(Before / In-Progress)* | Active episode heading toward limit | Loaded / in transit along path | Energy/pressure building inside containment |
| **`-0`** | **Culmination** *(Punctual Crossing — forward)* | Limit reached from below | Handoff accepted at receiver | Containment weak-link breaches (`P~` fires) |
| **`+`** | **Consequent State** *(After)* | Post-transition durable regime | Receiver holds payload; sender cleared | Containment shattered; load dispersed |
| **`+0`** | **Reversal / Unwinding** *(if reversible)* | Limit re-entered from above | Delivery returned / undone | *(unreachable for irreversible `P~` breach!)* |
| **`?` / `b > 0` / `r > k`** | **Open / Blocked / Stalled** | Unresolved tension in episode | Unbound slot, blocked destination, or overdue | Unarmed / relieved before threshold (`P087`) |

   - **Zero tick-counting at Layer 2:** A coarse-level reasoner (or a parent frame chaining `F_A --Precedes--> F_B`) only needs to read `F_A.L_phase` (`-` vs `-0` vs `+`) and `F_A`'s residue/failure ports (`b`, `d`, `r`, `!`). It does **not** step through whether the courier took 3 ticks or 300 ticks across the city!

3. **Interior Wiring Diagram (Operadic Realization & Zoom-In):**
   - Inside the frame lives a verified **`VesselStitch` wiring diagram** of Layer-1 `VESSEL-3` primitives (e.g., `P024 + P178 + P188 + P109`) plus an explicit **port correspondence $\sigma$** mapping the outer interface slots and `L_phase` to the inner machines' cells, sockets, and landmarks.
   - **When to stay coarse vs. when to zoom in:**
     - **Stay coarse (Episode jump)** when all core slots are cleanly bound, no external competitor shares a cell with the interior, and no `b > 0` / `d > 0` / `g > 0` / `!` tension is flagged.
     - **Zoom in (unfold to `VESSEL-3` ticks)** whenever: (a) a race occurs (e.g., *does the relief valve open before the boiler explodes?*), (b) a perturbation hits mid-episode (*the courier hits a blocked bridge*), (c) two frames couple across a shared site (*sitting on a box of fragile eggs*), or (d) a probe is needed to split two **degenerate siblings** sharing the same coarse `L_phase` trace!

4. **Perspective Profiling (`Perspective_on` Without Duplicating Physics):**
   - Multiple linguistic concepts (*Send* vs. *Receive*, *Buy* vs. *Sell*, *Fill* vs. *Empty*, *Enter* vs. *Exit*) are **not separate interior machines**. They are **views (port projections `O` + optional `M -` orientation flip)** over the *exact same* crystallized frame!
   - Changing perspective simply swaps which lanes appear first on `O` and which side of the seam faces `+`.

### 2.2 How Crystallization Actually Works (Four Mechanisms Working Together)

Multiple small `VESSEL-3` machines crystallize into one reusable unit through a **four-step operadic discipline**:
1. **Stitch (`VesselStitch`):** Wire component machines via verified cell/word seams (inserting an `Owner-Split Hub` `P181` or fusing locally whenever two parts contend for one site).
2. **Encapsulate (`P175` Port Projection):** Hide internal staging cells, rotors, and intermediate flags; expose *only* the Frame's Core Slots (`C ?`, `K ?`), Phase Word (`L_phase`), and Residue/Tension witnesses (`b`, `d`, `r`, `!`).
3. **Verify Coarse-to-Fine Correspondence (`composition_guide.md` §2.5):** Check that the crystallized shell's coarse phase transitions (`- → -0 → +`) agree with the unfolded micro-trace under normal bindings, and declare what perturbations can split them.
4. **Reuse by Instantiation (Operadic Nesting):** Once crystallized, the Frame becomes a single callable black box whose outer boundary can be stitched into larger frames (`Subframe` / `Precedes`)—for instance, `Deliver` uses `Convey` and `Transfer_Control` as subframes without exposing their internal cells unless zoomed in.

### 2.3 Default Expectations (Qualia) vs. Live Deviations (*Broken Bucket, Leaves, Box-as-Chair*)

This solves one of the oldest headaches in AI (the Qualification / Default Reasoning problem) cleanly inside Gojo's native physics—**no brittle non-monotonic logic required**:

- **A Noun is a Layered Structural Bundle:**
  1. **Live Physical Machine (Constitutive Reality):** What pipes, capacities, pins, and thresholds the concrete instance *actually* has right now (e.g., a bucket that currently has an uninvited `P006` Leak pipe representing a hole).
  2. **Default Expectation Overlay (Telic / Ecological Goals + Expected Relations):** A set of **read-only `G` goals and `A` agreements (`P156`/`P157`)** attached to the noun's ports representing what the noun is *expected* to do—*without* forbidding reality from violating them!
     - **Artifacts (*Bucket*):** Telic expectation = `G_hold` (when no flush command `K_tip` is active, outflow `f_out = 0` and level holds). When a hole (`P006` Leak) is present in the live machine, the bucket does **not** cease to be a bucket or crash with `!`; instead, the Telic goal passively exposes persistent **deviation tension (`g > 0`, `r > 0`)**: *"this IS a bucket, and it is leaking / defective!"*
     - **Natural Kinds (*Leaves on a Tree*):** No human Telic intent, so the default overlay is an **Ecological Expectation Cycle (`F18`):** pinned to branch (`P008`), absorbs resource (`P004`), shifts phase on seasonal trigger (`P089`), detaches (`P088`/`P094`). An evergreen leaf or a leaf torn off early simply registers a clean structural deviation from the seasonal default.
     - **Contextual Coercion (*"Sitting on a box"*):** A noun's **Constitutive** structure exposes *latent secondary affordance ports* beyond its primary Telic port (e.g., `Box` is a **Dot Object** `Interior_Container • Rigid_Top_Surface`, pinned via `P007`/`P008`). When the `Sit_on` frame looks for a `Support_Surface` slot, it binds directly to `Box`'s constitutive top-surface port without touching or erasing `Box`'s Telic containment expectations!

---

## 3. Candidate Starter Basis (24 Fundamental Layer-2 Frames)

Rather than FrameNet's ~1,200 English-centric frames, cross-checking **FrameNet, Beth Levin, Talmy, Pustejovsky, Schank, Moens–Steedman, Image Schemas, and QPT** yields a tight, high-coverage **24-frame starter basis across 7 families**. Almost every everyday event, artifact behavior, or narrative episode is either one of these 24 frames, a `Perspective_on` projection of one, or a `Subframe`/`Precedes` composition of 2–4 of them.

### 3.1 The 24-Frame Basis

| ID | Layer-2 Frame | Core Open Slots (`C ?` / `K ?` / `O`) | Event Nucleus (`L_phase`) | Grounded `VESSEL-3` Primitives | Convergent Literature |
| --- | --- | --- | --- | --- | --- |
| **I. Motion, Conveyance & Transfer** | | | | | |
| **`F01`** | **Traverse / Self-Motion** | `Mover`, `Source`, `Path`, `Goal_Site` | `-` before → `-0` at milestone → `+` past | `P001, P023, P024, P025, P166` | Image Schema (`SOURCE-PATH-GOAL`), Schank `PTRANS`, Levin motion, FrameNet *Motion* |
| **`F02`** | **Convey / Carry** | `Carrier`, `Payload`, `Source`, `Destination` | `-` loaded/moving → `-0` arrived → `+` unloaded | `P002, P007, P024, P028, P082` | FrameNet *Bringing*, Levin *carry* verbs, Pustejovsky Telic |
| **`F03`** | **Transfer_Control** *(Give / Take)* | `Donor`, `Recipient`, `Asset` | `-` Donor holds → `-0` handoff → `+` Recipient holds | `P178, P011, P066, P179` | Schank `ATRANS`, FrameNet *Transfer*, Levin *give* verbs |
| **`F04`** | **Deliver** *(macro)* | `Sender`, `Carrier`, `Recipient`, `Payload`, `Receipt` | `-` dispatched/in-transit → `-0` handed off → `+` confirmed | `P024, P026, P027, P178, P188, P109` | FrameNet *Delivery* (`Subframe`: `F02`+`F03`+`F22`), Levin *send/bring* |
| **II. Containment, Support, Attachment & Boundaries** | | | | | |
| **`F05`** | **Contain / Fill_Empty** | `Container`, `Contents`, `Inlet`, `Outlet` | `-` filling/draining → `-0` full/empty mark → `+` saturated/dry | `P002, P004, P005, P086, P127` | Image Schema (`CONTAINER`), Levin *spray/load*, QPT fluid flow |
| **`F06`** | **Support / Bear_Load** | `Supporter`, `Supported_Load`, `Limit` | `-` unloaded → `-0` load held (`b > 0`, intact) → `+` overloaded/failed | `P013, P088, P129` | Image Schema (`SUPPORT`), Talmy strong-rest Agonist, Pustejovsky Constitutive |
| **`F07`** | **Attach / Detach** | `Anchor`, `Attached_Part`, `Bond_State` | `-` separate → `-0` pinned/claimed → `+` bound *(or reversed)* | `P008, P011, P043, P094` | Image Schema (`LINK`), FrameNet *Attaching*, Levin *tape/separate* |
| **`F08`** | **Cross_Boundary** *(Enter / Exit)* | `Actor`, `Interior`, `Exterior`, `Threshold_Gate` | `-` outside → `-0` at threshold → `+` inside *(flipped on `M -`)* | `P024, P028, P041, P072, P096` | Image Schema (`CONTAINER`+`PATH`), FrameNet *Entering/Departing*, Pustejovsky Dot Object (*Door*) |
| **III. Force Dynamics, Causation, Enablement & Blockage** | | | | | |
| **`F09`** | **Cause_Action / Propel** | `Causer`, `Patient`, `Drive_Word` | `-` at rest → `-0` driven (`f != 0`) → `+` displaced | `P047, P081, P099, P194` | Talmy Causing, Schank `PROPEL`, Levin causative, FrameNet *Causation* |
| **`F10`** | **Enable / Release_Restraint** | `Enabler`, `Restrained_Store`, `Gate` | `-` held back → `-0` latch opened (`^`) → `+` released | `P072, P100, P114, P115` | Talmy Onset Letting, Gojo *Spark*, FrameNet *Allowing* |
| **`F11`** | **Block / Hinder / Prevent** | `Attempt_Flow`, `Obstacle`, `Pressure_Out` | `-` approaching → `-0` refused (`b > 0`) → `+` halted | `P013, P075, P083, P084, P129` | Talmy Blocking, Image Schema (`BLOCKAGE`), Levin conative (*push at*) |
| **`F12`** | **Overcome / Bypass** | `Blocked_Flow`, `Obstacle`, `Alternate_Path` | `-` pressured (`b > 0`) → `-0` detour/breach recruited → `+` resumed | `P040, P046, P087, P088` | Talmy Strong-Despite, Schank Obstacle-Recovery |
| **IV. State Change, Transformation, Consumption & Rupture** | | | | | |
| **`F13`** | **Change_State / Regime_Shift** | `Subject`, `Driver`, `Threshold_Band` | `-` old regime → `-0` cliff crossed → `+` new regime | `P089, P090, P092, P121` | Levin causative/inchoative, QPT landmark crossing, FrameNet *Cause_change* |
| **`F14`** | **Transform / Assemble_Convert** | `Inputs`, `Outputs`, `Ratio / Catalyst` | `-` gathering inputs → `-0` bundle converts (`k:1`) → `+` product exists | `P016, P017, P018, P021, P116` | Levin creation/transformation, Pustejovsky Agentive, Petri nets |
| **`F15`** | **Consume / Deplete_Replenish** | `Consumer`, `Resource`, `Bleed` | `-` stocked/feeding → `-0` exhausted (`n=0`) → `+` starved (`d>0`) | `P005, P006, P119, P123, P125, P130` | Schank `INGEST`, FrameNet *Ingestion/Expend_resource*, QPT depletion |
| **`F16`** | **Rupture / Explosion / Collapse** | `Confined_Load`, `Trigger`, `Containment`, `Dispersal` | `-` latent/pressurizing → `-0` breach (`P~`) → `+` irreversibly dispersed | `P088, P099, P100, P113, P120, P124` | Levin *break* verbs, Moens–Steedman punctual culmination, QPT runaway |
| **V. Equilibrium, Steady States & Cycles** | | | | | |
| **`F17`** | **Sustain_Steady_State / Regulate** | `Vessel`, `Setpoint`, `Supply`, `Drain` | `0` maintained invariant *(deviation `-`/`+` drives `@G0` correction)* | `P019, P020, P054, P055, P163, P164, P165` | Image Schema (`BALANCE`), QPT equilibrium, steady-state nouns (*stream, flame*) |
| **`F18`** | **Cycle / Rhythm / Season** | `Phase_Token`, `Stages`, `Reset_Count` | periodic `- → 0 → + → -` *(atelic)* or bounded exit `t >= N` | `P036, P037, P052, P105, P112, P172` | Image Schema (`CYCLE`), QPT periodic oscillation, ecological defaults (*leaves*) |
| **VI. Exchange, Competition & Coordination** | | | | | |
| **`F19`** | **Exchange / Trade** | `Party_A`, `Party_B`, `Good_A`, `Good_B` | `-` proposed/ready → `-0` lockstep swap → `+` both settled | `P069, P117, P182, P188` | FrameNet *Commercial_transaction* (*Buy/Sell*), Schank mutual `ATRANS` |
| **`F20`** | **Compete / Arbitrate / Share** | `Claimants`, `Scarce_Site`, `Policy_Word` | `-` contending (`b > 0`) → `-0` winner/turn granted → `+` allocated | `P045, P062, P064, P065, P066, P067, P068, P181` | FrameNet *Competition/Choosing*, Gojo One-Taker Law |
| **VII. Observation, Communication, Inference & Goal Pursuit** | | | | | |
| **`F21`** | **Observe / Sense / Track** | `Observer`, `Observed_Site`, `Mark / Frame` | non-destructive live read (`O L_obs`, no taking) | `P126, P127, P128, P134, P177, P195, P196` | FrameNet *Perception*, Pustejovsky Formal, Gojo non-destructive read |
| **`F22`** | **Communicate / Signal** | `Speaker`, `Listener(s)`, `Word_Lane` | `-` emitted → `-0` gathered across seam → `+` received | `P184, P185, P186, P187` | Schank `MTRANS`, FrameNet *Communication*, conduit metaphor |
| **`F23`** | **Infer / Judge_Conformance** | `Premises / Subject`, `Norm_Goal`, `Verdict` | settled (`0`), undecided (`?`), non-conforming (`g>0`), or `!` | `P148, P154, P156, P157, P160, P161` | Gojo epistemic closure, FrameNet *Assessing/Compliance* |
| **`F24`** | **Pursue_Goal / Deliberate_Adapt** | `Actor`, `Start`, `Goal`, `Path`, `Obstacle`, `Fallback` | `-` pursuing (`g>0`) → `-0` achieved (`g=0`) / escalated (`r>k`) → `+` closed | `P038, P070, P071, P102, P109, P110, P162, P166, P167, P168, P169, P173` | Schank Plans/Goals, user's **Narrative Arc**, FrameNet *Attempt/Achieve* |

### 3.2 The Seven Frame-to-Frame Relations Doing the Compositional Work

Only **7 structural relations** are needed to generate virtually the entire upper space from these 24 frames—and every one of them compiles to an actual `VESSEL-3` structural operation (not an arbitrary metadata edge):

| Relation | Meaning | Concrete `VESSEL-3` Structural Mechanism | Example |
| --- | --- | --- | --- |
| **`Subframe`** | Macro-frame contains inner frames | Operadic wiring diagram (`VesselStitch` over inner boxes + outer `O`) | `F04 Deliver` has subframes `F02 Convey`, `F03 Transfer_Control`, `F22 Communicate` |
| **`Precedes`** | Ordered phase dependency | `F_A.L_phase:+` gates `F_B`'s entry/trigger (`P027`) | `F02 Convey` precedes `F03 Transfer_Control` inside `F04 Deliver` |
| **`Perspective_on`** | Same physics, different focus/polarity | Different `O` port projection (`P175`) and/or `M -` mirror (`P053`) | *Buy* vs. *Sell* on `F19 Exchange`; *Send* vs. *Receive* on `F04 Deliver` |
| **`Specializes`** | Narrower subtype / constraint tightening | Bind an open slot, tighten tolerance band, or add a guard (Refinement §2.5) | `Bucket` and `Swimming Pool` both specialize `F05 Contain` |
| **`Causes` / `Enables`** | One frame triggers another | Wire `F_A` output to `F_B` load (`P099` Last Straw) vs. restraint (`P100` Spark) | Heating causes `F16 Explosion` (`P099`); pulling a pin enables `F16 Explosion` (`P100`) |
| **`Uses`** | Background non-taking dependency | Read-only proxy `C m.l` or word socket `K m.l` (`P177`/`P184`) | `Swimming_in_Pool` *uses* `F05/F17 Water_Basin` (`?L_water:+`) without consuming water |
| **`Deviates_from`** | Live reality disagrees with default Qualia | Passive `G` goal on live machine reports `g > 0`, `r > 0` without crashing (`P156`) | *Bucket with a hole* deviates from `F05 Contain`'s Telic hold goal |

---

## 4. Three Worked Examples (Compressed Frame ↔ Grounded `VESSEL-3` Expansion)

### 4.1 Example 1 — `F04 Deliver` (Multi-Actor Episode With Perspective Projections)

#### Compressed Layer-2 View (Zero Tick-Counting)
- **Open Slots:** `Sender (C ?)`, `Recipient (C ?)`, `Payload (1 unit)`, `Dispatch_Auth (K ?)`
- **Published Port (`O`):** `[L_phase, L_blocked, L_overdue, c_receipt]`
  - `L_phase = -`: *Before / During* (payload dispatched or in transit).
  - `L_phase = -0`: *Culmination* (payload accepted by Recipient; receipt rises).
  - `L_phase = +`: *After* (Recipient owns payload; delivery complete).
- **Zero-cost `Perspective_on` views:** Projecting `(Sender, Dispatch_Auth, L_phase)` yields **`Send`**; projecting `(Recipient, L_phase, c_receipt)` yields **`Receive`**; projecting `(Carrier, Path, L_blocked)` yields **`Transport`**. All three share *one* underlying machine.

#### Grounded `VESSEL-3` Expansion (Zoom-In via Verified Primitives)
Unfolding `F04 Deliver` stitches four Layer-1 primitives:
1. **Dispatch & Exclusive Pickup (`P178` One-Taker Handoff + `P072` Valve):** `Sender` (`M0`) exports `c_out`; `Carrier` (`M1`) claims it via `C 0.0` gated on `?K_auth:+`. (One-taker physics guarantees `Payload` is never cloned between Sender and Carrier.)
2. **Transit Leg (`P024` Ordered Path / `P103` Delay Line):** Inside `M1`, the payload traverses transit stations `c0 → c1 → c2` tracked by path landmark `L @2` (`-` en route, `-0` arrived at destination doorstep).
3. **Final Handoff & Confirmation (`P178` + `P188` Request–Grant Handshake):** `M1` exports `c2` and arrival word `L @2` to `Recipient` (`M2`). `M2` accepts `c2` into its own store (`C 1.0`) and returns a confirmation word (`O L_received`) back to `M0`/`M1` (`K 2.0`).
4. **Failure / Escalation Witness (`P013` Wall + `P109` Timeout + optional `P046` Rebound):** If `Recipient` is full/locked, `M1` immediately surfaces `b > 0` (`L_blocked = +`); meanwhile a delivery goal `G L_received +` counts consecutive unmet ticks `r0` (`P109`), raising `L_overdue` if transit stalls—and optionally recruiting a `P046` Rebound (*return-to-sender*).

**Why temporal compression works:** In *"Before the package was delivered, Alice worried; after it was delivered, she opened it,"* Layer-2 only reads `L_phase` (`-` then `+`) and chains `F04 Deliver --Precedes--> F08 Open` via `?L_phase:+`. It never simulates `c0 → c1 → c2`. You zoom into micro-ticks *only* if a story introduces an obstacle (*"the recipient's mailbox was full"*, waking `b > 0` and `P046` return-to-sender).

---

### 4.2 Example 2 — `F16 Explosion` (Whole-Episode Noun With Two Degenerate Triggers)

#### Compressed Layer-2 View (Zero Tick-Counting)
- **Open Slots:** `Confined_Energy (C ?)`, `Ignition_or_Overload (K ? / C ?)`, `Surroundings (C *)`
- **Published Port (`O`):** `[L_phase, L_breached, L_blast_flow]`
  - `L_phase = -`: *Before* (volatile load held inside intact containment).
  - `L_phase = -0`: *Culmination* (containment fails; irreversible breach fires).
  - `L_phase = +`: *After* (containment permanently broken; energy violently dispersed into surroundings).
- Because the breach uses an irreversible spare pipe `P~` (`life[~ → 1]`), `+0` (un-exploding) is **structurally unreachable**. The whole catastrophic event stands as a single noun (*"an explosion"*).

#### Grounded `VESSEL-3` Expansion (Zoom-In — Showing Two Degenerate Sibling Realizations!)
Unfolding `F16 Explosion` reveals two genuinely distinct Layer-1 wirings that emit the **exact same coarse `L_phase` (`- → -0 → +`)**:
- **Realization A — Overpressure Explosion (`P120` Snowball + `P099` Last Straw + `P088` Rupture + `P124` Cascade):**
  - Steady inflow (`P004`) plus self-amplifying feedback (`P120`) loads confined tank `c1` (`P002`) against containment ceiling (`P013` Wall).
  - One final unit (`P099` Last Straw) pushes pressure `b0 > 0` (or `n1 > limit`), permanently recruiting wide breach outlet `P~ 1-2 9 ^L0:+` (`P088` Rupture), dumping the entire stored energy in 1–2 ticks (`P195` Flow Sensor spikes `f >> 1`) into exterior `*` (`P003`).
- **Realization B — Detonator / Spark Explosion (`P100` Spark + `P088` Rupture + `P082` Flush):**
  - Confined volatile tank `c0` sits completely quiet at capacity (zero buildup, zero pressure!).
  - A tiny 1-unit external spark (`P100`) flips a separate restraint latch (`^L_latch:+`), instantly recruiting the wide `P~` breach and dumping `c0` into `*`.

**When zoom-in becomes essential:** Suppose someone asks *"Could opening an emergency pressure-relief valve (`P087`) prevent the explosion?"* At the coarse `F16` shell you can't tell—so you **zoom in**: in Realization A, `P087` drains pressure before `b0` trips `P~` (preventing the blast!), whereas in Realization B, `c0` never relied on overpressure, so a relief valve doesn't stop a detonator spark!

---

### 4.3 Example 3 — Contextual Slot-Filling: `"Sitting on a Box"` (Pustejovsky Coercion + Dot Object)

#### Why This Tests Everything at Once
A `Box` is NOT a `Chair`, yet *"sitting on a box"* makes instant physical sense—and *"sitting on a cardboard box full of eggs"* immediately predicts a possible crush!

#### Grounded `VESSEL-3` Crystallization
1. **`Box` as a Crystallized Dot Object (`P007` Composite Object = `Interior_Containment • Rigid_Shell`):**
   - **Facet A — Telic Containment (`F05 Contain`):** Bounded cell `c_in` (`P002`) + lid valve (`P072`) + default Telic goal `G_hold` (`P156`: contents stay intact inside when lid is closed).
   - **Facet B — Constitutive Top Surface (`F06 Support`):** A load-bearing site `c_top` pinned (`J`, `P008`) to the box's structure, providing standing upward refusal (`P013` Wall) against downward load up to structural threshold `cap_load`, paired with a weak-link fracture (`P088` Rupture: if applied load `> cap_load`, `P~` breaches!).
   - **Cross-Facet Structural Coupling:** If `c_top` ruptures (`P088`), its breach flag `L_crushed` gates a destructive load transfer into `c_in` (crushing what's inside!).
2. **Contextual Slot-Filling (`Sit_on` = `F06 Support` + `F01 Traverse` to top):**
   - The `Sit_on` frame exposes a formal slot `Support_Site (C ?)` expecting *load refusal without rupture* (`b > 0`, `rupture = 0`).
   - Instead of touching `Box`'s Telic interior (`c_in`), `Sit_on` stitches onto `Box`'s **Constitutive** `c_top` port!
   - **Three real consequences emerge automatically with zero special-case rules:**
     - **Context foregrounds affordance without erasing identity:** `Box` still carries its `F05 Contain` Telic overlay; it hasn't been reclassified as a `Chair`.
     - **Material/structural failure works naturally:** For a *wooden crate* (`cap_load = 10`) vs. a *cardboard box* (`cap_load = 2`), a person of load `5` sits safely on the crate (`F06` holds at `-0`) and collapses the cardboard box (`P088` Rupture fires → `F16 Collapse`!).
     - **Copredication works for free:** *"He sat on the box of eggs and crushed them"* needs no extra symbolic rule—the `c_top → c_in` rupture coupling propagates the crush directly across the pinned Dot Object!

---

## 5. Bridge to Upcoming Experiments: Idea Segmentation & Degenerate Phrases

### 5.1 Idea Segmentation (Chunking & Eclipsing Rules)
With Layer-2 crystallized frames in place, **idea segmentation**—turning a messy scene or multi-step trace into a clean sequence of concepts—becomes a concrete structural algorithm rather than heuristic NLP chunking:
1. **Eclipsing (When a Higher Frame Replaces Sub-Primitives):** A candidate Layer-2 Frame $F$ **eclipses** a cluster of active primitives when:
   - All of $F$'s Core Slots match actual participants in the scene (or remain honestly open `?`),
   - Every internal pipe and staging cell inside $F$ has **zero unexplained side-leaks** to outside actors, and
   - $F$'s coarse phase trajectory (`L_phase`: `- → -0 → +`) accounts for the cluster's port behavior with zero leftover tension (`b`, `d`, `!`).
   - *Example:* When `P024 + P178 + P188` execute cleanly end-to-end with no blockage, `F04 Deliver` eclipses all three—the system reports *"Deliver completed"* (1 chunk, not 14 micro-ticks!).
2. **Episode Boundaries = Natural Segment Cuts:** By Forbus's QPT rule, segment boundaries fall exactly at **culminations (`-0`)** and **unexpected tension spikes (`b > 0`, `d > 0`, `g > 0`, `!`)**. A quiet steady state (`F17`) stays one chunk until a landmark flips.
3. **Adaptive Zoom-In on Deviation:** The moment a live deviation hits inside a chunk (a blocked doorway, a leaking bucket, a collapsing box), the eclipsing shell **opens** its operadic interior so attention focuses *only* on the broken sub-machine while surrounding frames stay compressed!

### 5.2 Degenerate Phrases (Equivalence Classes & Separating Probes)
Our Layer-2 architecture predicts **three crisp, testable families of degenerate phrases**—where distinct linguistic descriptions or wirings project to the same coarse observation:
1. **Perspective Degeneracy (`Perspective_on`):** *"Alice sold X to Bob"* vs. *"Bob bought X from Alice"*; *"water filled the bucket"* vs. *"the bucket took in water"*. Identical interior `VESSEL-3` machine, different `O` lane ordering / `M -` orientation. *Splitting probe:* inspect port lane order and orientation sign, not internal physics!
2. **Mechanistic Degeneracy (Different Interior Wirings, Same Coarse Frame Shell):**
   - *"The tank exploded"* = `P099` Last Straw (overpressure) vs. `P100` Spark (detonator).
   - *"Flow stopped"* = `P072` closed Valve (`b = 0`) vs. `P013` Wall (`b > 0`) vs. `P125` Depletion (`d > 0`).
   - *"She got the package"* = `F04 Deliver` (via carrier) vs. `F03 Direct Transfer` (handed directly).
   - *Splitting probe:* Run `VesselCompare` under the **cheapest separating watch or perturbation** (`watch b d` splits Valve/Wall/Depletion immediately; inserting a `P087` relief valve splits Last Straw from Spark!).
3. **Consequent-State Degeneracy (Moens–Steedman Perfect Collapse):** *"The bucket is empty"* could be the consequent state of `F05` never filled, `P006` leaked out, or `P082` intentionally dumped. *Splitting probe:* inspect provenance/cumulative passage `t<p>` (`P196`) or breach state `life` (`P088`).

### 5.3 Top 3 Open Design Questions / Risks to Resolve Before Writing Code

1. **Flat Macro-Expansion vs. First-Class Nested `M` Blocks (Operadic Nesting Without Side Tables):**
   - Right now `VESSEL-3` is a flat list of `M` blocks. If we introduce crystallized Layer-2 Frames, should a Frame live as **(a) a first-class nested machine construct in `VESSEL-4`** (with explicit outer/inner port forwarding, like Spivak wiring diagrams), or **(b) a flat compiled `VESSEL-3` world paired with an explicit structural correspondence map**?
   - *Risk:* If we bolt Frames on as C# wrapper classes outside `VESSEL`, we violate Gojo Axiom 1 (meaning trapped in host objects). If we add full recursive nesting prematurely, we complicate `RelabelCheck`, `ReorientCheck`, and `VesselEdits` rollback. We should pick the smallest representation that keeps correspondence **inside** the verifiable structure.

2. **Soundness of Coarse Episode Skipping (Preventing Hallucinated Compression):**
   - Skipping micro-ticks (`- → -0 → +`) is huge for reasoning speed and readability, **but it is only sound when the interior has no hidden races, deadlocks (`P039`), or external contention.**
   - *Risk:* If a coarse reasoner assumes `F04 Deliver` completes cleanly without checking whether two concurrent deliveries contend for the same capacity-1 `Bridge` (`P041`) or `Slot` (`P011`), coarse compression will *lie*. We need an explicit **Compression Soundness Contract**: a Frame can execute as a 1-step Episode jump *only* when its interior cells are privately owned (no external takers) and its external `K ?` sockets stay constant across the episode; any shared-site coupling automatically forces micro-tick zoom-in.

3. **Representing Defeasible Default Expectations (Qualia) Without Hardcoded Ontologies:**
   - Modeling *"buckets are expected to hold water"* or *"leaves drop in autumn"* as read-only `G` goals attached to a noun is clean, **but how are default overlays stored, inherited (`Specializes`), and selectively overridden when an instance is known to be broken or reused?**
   - *Risk:* If defaults are hard-wired into every instance, *"a colander"* (which is *intended* to leak!) looks identical to *"a broken bucket"* (which *deviates* by leaking!). Notice the crisp structural difference: a **colander** has `P006`/drain inside its *Telic* expectation (`G` wants drainage!), whereas a **broken bucket** has `P006` in its *live physics* contradicting its *Telic* expectation (`G` wants retention, so `g > 0`)! Designing a clean, minimal syntax for **live machine + expected-goal overlay** without inventing a bloated ontology language is the sharpest conceptual hurdle ahead.
