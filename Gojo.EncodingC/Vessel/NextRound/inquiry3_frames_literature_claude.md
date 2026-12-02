# Inquiry 3: Meso-Level Frames, Event Schemas, and Crystallized Multi-Machine Units

**Claude's response (research round, not an arena).**

**Sources used:**
- `NextRound/inquiry3_prompt.md`
- The previous two inquiry rounds
- `primitives_library.md` (all 196 primitives, 210 verified blocks)
- `format_spec.md`
- The new runtime surfaces:
  - `VesselStitch`, `Reopen` and `VesselStitchWitness`
  - `VesselOutcomeTable` and its `Separation`
  - `VesselPartialIndex` and `VesselDerivation`
  - `VesselCompare` and `VesselRecorder`
  - `VesselEdits`

Every `VESSEL-3` block in §4 was run through `VesselVerifier.VerifyMarkdown(…, check: true)`. All passed, including the renumbering- and reorientation-invariance checks. The traces quoted below come from those runs.

**On citations.** Literature claims are given from the primary works as I know them. Where I checked a detail against a live source, the link is in the source list at the end.

---

## 0. The thesis in one paragraph

The literature agrees on a point that fits Gojo closely: **an event concept is a small runnable model with open roles plus a coarse phase structure. Words profile parts of that model.** Each tradition names a different part:

| Tradition | The part it names |
|---|---|
| Barsalou | the runnable model (the *simulator*) |
| Fillmore | the roles |
| Moens & Steedman | the phase structure |
| Langacker, and FrameNet's `Perspective_on` | the profiling of parts by words |
| Talmy | what drives the change |
| Pustejovsky | the defaults that come with a noun |
| Wiring-diagram operads | the composition law |

`VESSEL-3` already has the bottom half of this: runnable machines, typed seams, atomic stitching with a witness, and outcome tables.

The missing layer is not a big inventory of frames. It is a small **frame record** around a crystallized machine group. The record would hold:
- **slots**: formal sockets and proxies, accepted by probes rather than by English types;
- **a phase port**: before/at/after, which `L @k` already publishes;
- **a probe suite**: what counts as this having happened;
- **defaults**: recorded as assumptions, not as rules;
- **a certificate** that the coarse phase behaviour is a sound abstraction of the ticks.

About six frame-to-frame operators and about 25 basis frames should cover most of what FrameNet's ~1,200 frames do.

---

## 1. Literature synthesis: what to take and what to leave

I ranked works by how much *structure* they would give Gojo, not by fame. There are eight entries. Some bundle a family of closely related works.

### 1.1 Fillmore's Frame Semantics and FrameNet

**What to take:**

1. **A word evokes a scene, not a predicate.**
   - *buy, sell, pay, cost, charge, price* all evoke one commercial-transfer scene.
   - Each word profiles different participants and a different viewpoint.
   - For Gojo this means one crystallized machine with many lexical "lenses", not one machine per word.

2. **Core and non-core frame elements.**
   - Core elements are needed for the scene to be this scene: Buyer, Seller, Goods, Money.
   - Peripheral and extra-thematic elements (Time, Place, Manner, Purpose) only modulate it.
   - This can be made *operational* in Gojo (§2.2). A slot is core if leaving it unbound stops the phase from ever reaching culmination. In outcome-table terms, the culmination word stays `?` or is never reached.

3. **The frame-to-frame relations.** This is FrameNet's most transferable contribution:
   - `Inheritance`: is-a.
   - `Subframe`: a complex scene is made of sub-scenes.
   - `Precedes`: temporal order between subframes. It may be *cyclic*, which FrameNet uses for recurring events such as the life cycle. That fits the user's *leaves* example exactly.
   - `Perspective_on`: a neutral frame seen from one participant. `Commerce_goods-transfer` becomes `Commerce_buy` or `Commerce_sell`.
   - `Using`: involves another frame without sharing all of its roles.
   - `Causative_of` and `Inchoative_of`.
   - FrameNet's consistency rules are useful as well. Inheritance, Using, Causative_of and Inchoative_of must be acyclic. Precedes may cycle. Perspective_on works as a symmetric pairing.

**What to leave:**

- **The inventory.** FrameNet 1.5 had about 1,230 frames and about 11,800 lexical units. Most frames are lexicographic conveniences carved around English vocabulary: `Commerce_buy`, `Cause_to_fragment`, `Rotting` and so on.
- **Frame-specific role names** (Buyer, Goods, Deliverer). These multiply without bound. The same structural role gets a new name in every frame.
- **Relations that cannot be run.** In FrameNet the relations are annotations. Nothing checks that the subframes of a complex frame actually make up its behaviour.
- Coverage of frame relations is uneven and annotator-dependent.

**Rule for Gojo:** *take the relation types and the core/non-core test; leave the inventory and the role names.*

### 1.2 Beth Levin, *English Verb Classes and Alternations* (1993), with VerbNet, Rappaport Hovav & Levin, and Dowty

**What to take:**

1. **Alternations work as probes, and the method fits Gojo's own.**
   - Levin groups about 3,000 verbs into classes by which argument alternations they allow.
   - Her point is that shared alternation behaviour reveals shared hidden meaning components: contact, motion, change of state, causation.
   - That is exactly Gojo's degeneracy philosophy. You do not define a class by a gloss. You define it by the set of perturbations under which its members behave alike.
   - The canonical diagnostics map onto structure that can be tested:

     | Diagnostic | Example | What it reveals | Gojo reading |
     |---|---|---|---|
     | Causative/inchoative | *John broke the vase / the vase broke*; but *\*the bread cut* | Whether the change can happen with the external driver removed. *cut* builds in instrument contact. | Remove the driver slot and see whether the result landmark still flips. |
     | Locative ("spray/load") | *load hay onto the truck / load the truck with hay* | Which participant is *holistically* affected. *with* means the truck ends up full. | Which cell's landmark is profiled, and whether it is fill-to-mark (`n ≥ cap`) or merely "some arrived". |
     | Conative | *hit at the wall*, but *\*break at the vase* | Whether the verb's meaning requires the result or only the attempt. | An attempt frame whose culmination is optional (§3, frame 27). |
     | Dative | *give him the book* | Whether the verb involves transfer of possession. | A seam handoff to a recipient that keeps what it receives (P178). |

2. **Event-structure templates** (Rappaport Hovav & Levin 1998): `[x ACT<MANNER>]`, `[x CAUSE [BECOME [y <STATE>]]]`.
   - Their **manner/result complementarity** (2010) says a verb root lexicalizes *either* how something is driven (*wipe, run, pour*) *or* the result state (*clean, arrive, fill*), rarely both.
   - That gives two independent slots in every change frame:
     - **the driver**: how the pipe is driven. That is pipe use, rate, a goal hand, or a trigger.
     - **the result landmark**: which mark gets crossed.
   - A verb lens chooses which of the two it names. The machine always has both.

3. **Dowty's proto-roles** (1991). Roles are clusters of entailments, not atoms:
   - *Proto-Agent*: volition, causes the change, moves, exists independently.
   - *Proto-Patient*: changes state, is incrementally affected, is causally affected, stationary.
   - Gojo can make these *structural properties of a slot* (§2.2) rather than names.
   - The "incremental theme" (*eat an apple*: the event's progress is measured out by the apple) is precisely a frame whose phase landmark sits on the theme's own count.

**What to leave:**

- The alternations are facts about **English syntax**. Several classes differ only syntactically. Do not import the syntactic frames themselves.
- The classification cross-cuts and has over 190 subclasses.
- VerbNet's thematic-role labels are notoriously vague: Theme, Patient, Topic. Do not carry them over.
- Take the *method* (classes as behavioural equivalence under perturbation) and the two-slot event template. That is where the value lies.

### 1.3 Talmy, force dynamics ("Force Dynamics in Language and Cognition", 1988)

**What to take:** this is the closest one-to-one fit with VESSEL in the whole literature. Talmy's scene has:
- an **Agonist**, the focal entity, with an *intrinsic tendency* toward motion or toward rest;
- an **Antagonist** that opposes it;
- **relative strength**, which decides the **resultant**: action or rest.

Two orthogonal axes come from it:
- *Steady-state* versus **onset or removal** of the Antagonist.
- *Tendency toward motion* versus *tendency toward rest*.

Together they generate causing, letting, hindering and helping. They also generate the extended forms *keep* and *hold back*.

| Talmy pattern | Example | VESSEL-3 realization |
|---|---|---|
| Agonist's tendency to move | water in a full tank | stored stock with a default-use pipe out: P002 + P023; pressure is read by P129 |
| Antagonist blocks (extended) | the dam holds the water | P013 Wall, P072 Valve shut, P075 Inhibitor Gate |
| **Onset causing** (an Antagonist arrives and is stronger) | the last straw broke it | **P099** Load-Adding Trigger, which leads to P088 Rupture |
| **Letting** (a blocking Antagonist is removed) | the spark let it go, *let the water out* | **P100** Restraint-Opening Trigger; P072 opened; P094 Set-Latch |
| Hindering | the narrow pipe slowed it | P015 Pinch Point, P083 Backpressure Stop |
| Helping | the second pump helped | P078 OR-Gate, P081 Amplifier, P040 Bypass |
| Extended causing, *keep* | the thermostat keeps it at 20° | P165 Servo, P163/P164 one-sided correction |
| Balance of strength | tug-of-war | P057 Opposed Tug, P054 Balance, P121 Tipping Point |

The onset-versus-extended axis is the same as VESSEL's **`^` trigger** (one-shot recruitment) versus **`?` gate** (continuous admission). Spark (P100) and last straw (P099) were already encoded as a contrasting pair. They are Talmy's "letting" and "onset causing" respectively. Same consequent state, different force dynamics.

**What to leave:**
- Talmy extends force dynamics to psychological and social pressure (*urge, refrain, should*) by metaphor. Gojo should not import "desire" or "obligation" as forces until there is a grounded agent and ledger model (risk 3, §5.3).
- Talmy's scenes have two participants. Longer chains need **Croft's causal chains**: the causal order of participants explains which one becomes subject and which object.

### 1.4 Pustejovsky, *The Generative Lexicon* (1995): qualia, coercion, dot objects

**What to take:** the four qualia, read as *machines*, not predicates. Each also matches a runtime surface Gojo already has.

| Quale | GL gloss | Gojo grounding | Existing surface |
|---|---|---|---|
| **Formal** | what it is: shape, orientation, kind | port signature and shell: which lanes, which kinds, the capacity ratios | `O` port, P174 Ordered Port Publication |
| **Constitutive** | what it is made of, its parts | a pinned multi-part bundle; part strengths and marks | P007 Composite Object, P008 `J`, marks such as the rupture threshold |
| **Telic** | what it is for | the **designed run**: the probe the artifact was made to pass, under typical bindings | probe in `VesselCompare` / `VesselOutcomeTable` |
| **Agentive** | how it came to be | the **recorded derivation**: build steps, or growth for natural kinds | `VesselDerivation` (its `Target` is already documented as "a lens name for people; nothing reads it") |

GL's mechanisms that matter:

- **Type coercion and co-composition.** In *begin the book*, the verb coerces its object to an event (reading it or writing it) by pulling from its telic or agentive quale.
  - In Gojo, **a slot accepts a filler by probe, not by type**. *Sit on the box* works because the box passes the support probe (§4.3), not because "box" is listed under seats.
- **Selective binding.** *a fast car* versus *a fast typist*: the adjective modifies the *telic run*, so the car drives fast and the typist types fast.
  - In Gojo, adjectives of this kind read a lane of the noun's designed run, not of its shell.
- **Dot objects.** *book* is physical•information: you can *drop* it and *disagree with* it in one sentence. Other examples are *lunch* (food•event) and *bank*.
  - This is a **two-faced site**: P008 `J`, two aspects pinned to one identity. VESSEL already has the right primitive.

**What to leave:**
- GL writes qualia as *symbolic predicates*, for example `TELIC = read(e, w, x)`. That is ungrounded symbolic baggage. In Gojo the telic quale must be a runnable machine with a probe, or it should not exist.
- The four qualia are not a closed set. GL has trouble with **natural kinds**. A leaf has no human purpose but a strong *expected course*: attached, then coloured, then falling.
  - I would add a fifth default: **natural course**. It is the unperturbed run, often a cyclic `Precedes` chain (P036 Loop, P112 Relaxation Oscillator, P125 Depletion).
  - For artifacts the telic run is the expectation. For natural kinds the natural course is.

### 1.5 Vendler aspect and the Moens & Steedman event nucleus (1988)

**What to take:** the **nucleus** is *preparatory process → culmination → consequent state*.

Moens & Steedman's further insight is that the nucleus is a **structure of contingency**, not of time. The consequent state is the state *caused by* the culmination, and that is why the perfect (*has arrived*) means "consequent state holds now".

They also give an **aspectual coercion network**, a set of rules for how a description changes type:
- a point *iterates* into a process (*sneeze for an hour*);
- a culmination is *stripped* to its preparatory process (*was arriving*);
- and so on.

Vendler's classes then fall out as which parts of the nucleus a machine has, and on what landmark:

| Vendler / M&S class | Nucleus parts | Machine shape | Example primitive |
|---|---|---|---|
| State | none, just a reading | quiet or steady machine read by a landmark | P101 Dwell, P002 at rest |
| Activity / process | preparatory process only, no culmination | steady flow with no profiled mark | P019 Steady State, P023 Conduit (*stream*) |
| Accomplishment (culminated process) | all three | flow toward a landmark that is crossed | P024 Ordered Path + P166 Route-Seeking Goal (*deliver, fill*) |
| Achievement / culmination | culmination and consequent | a single-tick crossing at this resolution | P094 Set-Latch, P088 Rupture (*explode, arrive*) |
| Point (semelfactive) | culmination with no consequent | a one-tick pulse | P104 Monostable Pulse (*flash, knock*) |

**The decisive fact for Gojo:** `L @k`, the path read, already *publishes the nucleus as a sign word*. It reads `-` before the milestone, `-0`/`+0` at it, and `+` after it. It reads `?` when nothing can be placed. I checked this in §4.1. **The phase port is not new machinery.** It is the sign algebra applied to a profiled landmark.

**What to leave:**
- Aspect is a property of the *description*, not of the world. The same run reads as an activity (*walk*) or an accomplishment (*walk to the shop*) depending on which landmark is profiled.
- Gojo should therefore attach aspect to the **choice of profiled landmark**, never to the machine.
- The tense and auxiliary detail in the paper is English-specific.

### 1.6 Schank: Conceptual Dependency, scripts and MOPs; with Lehnert's plot units

**What to take:**

1. **A small basis of acts with a "field" parameter.**
   - CD's eleven acts (PTRANS, ATRANS, MTRANS, PROPEL, MOVE, GRASP, INGEST, EXPEL, SPEAK, ATTEND, MBUILD) are crude.
   - The decisive idea inside them is that **"transfer" is one act parameterized by what is transferred**:
     - physical location (PTRANS);
     - an abstract relation such as ownership (ATRANS);
     - information (MTRANS).
   - Jackendoff makes the same move with *semantic fields*: one GO/BE/STAY function in the spatial, possessional and identificational fields.
   - **Gojo can ground the field distinction structurally rather than symbolically:**
     - PTRANS is a *conserved* material handoff: the one-taker law, P178.
     - MTRANS is a *non-conserving* read: P177 Read-Only Remote Observer, P185 Broadcast, P186 Relay. If I tell you, I still know it. That is a structural difference, not a label.
     - ATRANS is the transfer of an *exclusive right to take*: a permit token, P066 Mutual Exclusion / P114 Reusable Permit, handed across a seam.
2. **Scripts** are `Precedes` chains with *entry conditions*, *results*, *roles* and *props*. The restaurant script's scenes are entering, ordering, eating and exiting.
3. **MOPs** (Schank 1982, *Dynamic Memory*) fixed the brittleness of scripts. They factor *shared scenes* out of scripts so that one "pay" scene is reused by restaurants, shops and taxis. **This is crystallization with reuse.**
4. **Lehnert's plot units** (1981) are probably the most direct formal source for the user's **goal arc**.
   - Characters have affect states: `M` (mental state or goal), `+` (positive event) and `-` (negative event).
   - The states are linked by four links: motivation, actualization, termination and equivalence.
   - Small configurations of these are named plot units: *success*, *failure*, *problem resolution*, *loss*, *perseverance*, *change of mind*, *trade-off*, and so on. They summarize stories.
   - In VESSEL a goal `G` already publishes a met/unmet word. P171 Meta-Goal reads goal completion. P109 Timeout escalates an unmet target. P169 Goal Conflict handles incompatible goals. P172/P173 read streaks and shortfall.
   - Lehnert's four links become the four ways a goal's word can be wired:
     - motivation: a goal word *creates* a goal;
     - actualization: an event *meets* it;
     - termination: an event *retires* it;
     - equivalence: one event *re-describes* another.

**What to leave:**
- Hand-authored script libraries are unbounded.
- MBUILD and similar "mental" acts are black boxes.
- Ownership (ATRANS) is a social fact. A token model grounds its mechanics, but it does not ground its *legitimacy*. Violable permissions are a known gap (see `summarize_composition_guide_assessment.md`).

### 1.7 Image schemas: Johnson (1987), Lakoff (1987), Mandler (2004, 2012)

**What to take:**
- Image schemas are pre-linguistic gestalts **with their own internal logic**. CONTAINER has an interior, a boundary and an exterior. It entails in/out exclusivity and transitivity: if A is in B and B is in C, then A is in C.
- Mandler's developmental work matters most here. Infants appear to form a small set of *spatial primitives* before language: PATH, START-PATH, END-PATH, CONTAINER, IN/OUT, LINK, CONTACT, SUPPORT, and animate versus caused motion. They then build meaning from these.
- That is independent evidence for a small, physical, compositional Layer 1/Layer 2 boundary. It is exactly what VESSEL bets on.

Mapping: CONTAINER is `C cap`; SOURCE-PATH-GOAL is P024 / P025; LINK is `J` / `A`; FORCE and BLOCKAGE are Talmy (above); BALANCE is P054; CYCLE is P036 / P112; SCALE is marks and `L n`; CENTER–PERIPHERY is P030 Hub; PART–WHOLE is P007.

**The important gap:** **SUPPORT** and **CONTACT** have no clean VESSEL realization. There is no gravity and no geometry. My §4.3 sketch has to fake support as a load cell with a strength mark.

**What to leave:**
- Image-schema lists are open-ended, and in the metaphor literature they are often invoked after the fact with no operational test.
- Take a schema only when there is a VESSEL machine whose *internal logic* reproduces its entailments.

### 1.8 Formal composition: QPT, wiring-diagram operads, open Petri nets, bond graphs

**Qualitative Process Theory (Forbus 1984).** This is the closest existing formalism to "frames as machines that run without counting ticks".
- **The sole-mechanism assumption.** All change is caused by *processes*. A process is active when its preconditions and *quantity conditions* hold. That is VESSEL's gates on marks.
- **Quantity spaces.** Values are ordered relative to *limit points*. These are VESSEL marks, and the `-` / `0` / `+` word is exactly QPT's sign-of-difference.
- **Influences.** Direct influences (I+ and I−) and qualitative proportionalities.
- **Individual views.** "Contained liquid" is an *individual* that exists only while a condition holds. This is a direct precedent for *nouns as stable reads*.
- **Compositional modelling** (Falkenhainer & Forbus 1991). Select only the *model fragments relevant to the question*. This is the zoom policy that §2.3 needs.
- Kuipers' QSIM shows the price: qualitative simulation branches. Gojo's outcome tables, which keep each branch with its assumption, are the honest way to carry that branching.

**Wiring-diagram operads** (Spivak 2013; Fong & Spivak 2019; Libkind, Baas, Patterson & Fairbanks 2021/22, implemented in AlgebraicJulia).
- Composition means **substituting a box into a hole** of an outer diagram. It is associative, so nesting order does not matter. Behaviour comes from an *algebra*: a functor from diagrams to dynamical systems.
- The key structural lesson is in Libkind et al. There are **two composition syntaxes**:
  - **directed** wiring diagrams ("machines"): outputs feed inputs;
  - **undirected** wiring diagrams ("resource sharers"): subsystems share state variables at junctions.
- **VESSEL already has both:**
  - word sockets `K` / `O L` are directed (P184 Word Socket, P188 Request–Grant);
  - proxy cells `C m.lane` and pins `J` are undirected resource sharing (P178, P183 Cell Alias Overlap).
- The difference from the operad papers is that **VESSEL's resource sharing is not freely compositional.** The one-taker law (P179) refuses some junctions, and shared cells create contention. `VesselStitch` already handles this correctly. Composition is *partial*: refusal is returned as data and binding is atomic, all or none. The operad algebra must be a **partial** one.

**Hierarchical coloured Petri nets** (Jensen). These have *substitution transitions*: a transition in a page *stands for* a subnet. This is the cleanest precedent for "a crystallized frame stands in for its machines, and can be unfolded". **Open Petri nets** (Baez & Master) add boundaries for composition.

**Bond graphs.** They give one lesson: a *power port* is an effort × flow pair. VESSEL ports expose flow (`f`, `t`) and pressure (P129) separately. A typed *pressure × flow* port pair may be the right physical interface for force-dynamic frames.

**What to leave:**
- The category-theory machinery does not need to be implemented. The *laws* need to hold: associativity of nesting, and that reopening inverts stitching.
- Continuous-time ODE semantics are not Gojo's.
- Bond graphs' energy bookkeeping is not needed until there is an energy concept.

### 1.9 Other works that are decisive on one point

- **Barsalou: perceptual symbol systems (1999) and "Frames, concepts and conceptual fields" (1992).**
  - A concept is a **simulator**: a mechanism that can produce simulations of instances.
  - Frames are recursive attribute–value sets with *structural invariants* and *constraints*.
  - This is the cognitive-science licence for "a noun is a runnable VESSEL machine". It also says frames are *recursive*: a value is itself a frame. That supports nesting.
- **Langacker: profile versus base.** A word profiles a substructure of a larger base.
  - *hypotenuse* profiles one side of a right triangle.
  - *send* profiles the onset of transfer; *deliver* profiles its culmination.
  - This is the general mechanism behind `Perspective_on`.
- **Zacks and colleagues: Event Segmentation Theory (2007).** People segment ongoing activity where **prediction error spikes**. That is the right theory for §5.1.
- **Minsky's frames (1974)** and **McCarthy's frame problem.** Minsky gives terminals with *default assignments*, displaced by evidence. McCarthy reminds us that defaults need inertia: things stay as they are unless something acts. In VESSEL, inertia is free: nothing changes without a pipe.
- **Gibson: affordances.** The slot-filling test is an affordance test. The previous inquiry argued this needs an agent model.
- **PropBank and AMR.** Numbered arguments (`ARG0`, `ARG1`) per predicate are more honest than named roles. They are a good *evaluation* target notation, not a design source.
- **Rejected or deferred:**
  - **Wierzbicka's NSM** (about 65 semantic primes, such as SOMEONE, DO, HAPPEN, BEFORE, BECAUSE). It is a valuable cross-linguistic check, but its primes are word-meanings, not physical structure. Using them would put English-like tags back into Gojo.
  - **Fauconnier & Turner's blending.** It describes box-as-chair loosely, but it has no operational constraint on what may blend. Probe-based coercion (§2.5) does the same job with a test.

---

## 2. Architecture of a meso-level frame in Gojo / VESSEL-3

### 2.1 The frame record

A **frame** is a *crystallized machine group plus a thin record*. Nothing in the record is an English tag that the runtime reads. Every field is either VESSEL structure, or data the existing runtime already produces or consumes.

```
Frame = ⟨ Body, Slots, Phase, Probes, Defaults, Certificate, Lenses ⟩
```

| Field | Content | Existing surface |
|---|---|---|
| **Body** | one or more `M` machines, already stitched | `VesselStitch.Stitch(parts, bindings)` returns the composed world plus a `VesselStitchWitness` |
| **Slots** | the unbound roles: formal word sockets `K ?` and formal proxy cells `C ?`, each with an *acceptance probe* | the `VesselOwed` counts in `VesselPartialSignature` (FormalSockets, FormalProxies, OpenHypotheses, DormantSpares) |
| **Phase** | a published **nucleus lane** (sign word over a profiled landmark) and an **outcome lane** (met / missed / aborted) | `L @k` / `L n…` / `L t…` / `G` / P171, published through `O` |
| **Probes** | a list of *(perturbation, watched lanes, expected words)*: what counts as this having happened, at this resolution | `VesselEdits` (timed edits), `VesselWatch`, `VesselCompare`, `VesselOutcomeTable` |
| **Defaults** | default fillers for slots, plus telic and natural-course runs, each *recorded as a branch assumption* | `VesselBranch.Assumption` (a lens for people, never read by the runtime) |
| **Certificate** | evidence that the coarse phase behaviour soundly abstracts the tick behaviour under the probe suite (§2.3) | built from outcome tables |
| **Lenses** | English words with their *profile*: which lanes they name and which orientation | metadata only, like `VesselDerivation.Target` |

The key commitment is the **probe suite**. It is what makes the frame grounded rather than symbolic. Two frames are "the same frame" exactly when no probe in the union of their suites separates them. That is `VesselCompare` / `OutcomeTable.Separation`.

### 2.2 Roles without role names

A slot's "role" is a **structural signature**, the Dowty-style cluster made concrete:

| Property | Values | Read from |
|---|---|---|
| lane kind | material (`C ?`) / word (`K ?`) | the slot kind |
| conservation | **taker** (the one-taker law applies) / **reader** (copying, non-taking) | P178 versus P177 |
| causal position | source-side / conduit / goal-side / driver / observer | upstream or downstream of the profiled landmark in pipe order |
| persistence | does the filler still exist in the consequent state? | its cell after culmination: held, emptied, or `?` |
| affectedness | is the filler's *own* landmark the profiled one? (incremental theme) | whether the phase landmark sits on that filler's cell |
| **core / non-core** | core means that leaving it unbound stops culmination | outcome table with that slot left open: the nucleus never reaches `+` or stays `?` |

So *Recipient* is not a name. It is "goal-side, taker, persists, and its own count carries the phase". *Instrument* is "conduit or driver, persists, not affected, non-core". *Payload* is "material, conserved, carried, affected".

Frames that share a signature share a role. That is how Gojo avoids FrameNet's role-name explosion. It is close to PropBank's numbered arguments, but the numbering is *derived* from structure instead of assigned per verb.

### 2.3 Temporal compression and multi-resolution unfolding

**The coarse level: phase words, not ticks.** Every crystallized frame publishes its nucleus as a sign word:

| Phase | Word |
|---|---|
| preparatory | `-` |
| culminating (at the mark) | `-0` / `+0` |
| consequent | `+` |
| unknown | `?` |
| any partial support, e.g. "not yet done" | `{-,-0}` |

Reasoning about *before / during / after* is then reasoning over phase words of several frames, with the machinery VESSEL already has:

- **`Precedes`** is a *word seam*. Frame B's preparatory gate is plugged into frame A's consequent word, `?K:+` on A's nucleus (P184 / P188).
  - "B cannot start until A is done" becomes a gate, not a timeline.
- **Order deduction without durations** uses joins over landmarks: P148 Exact Agreement, P150 Landmark-Order Deduction, P152 Multi-Join Cascade.
  - Example: if A's nucleus is `+`, B is gated on A, and B is still `-`, then the scene is "after A, before B".
  - The derivable relations are Allen-style (*before, meets, overlaps, during*), read from co-occurring phase words. No tick count is needed.
- **The perfect, the progressive and aspectual coercion** become *which phase word is asserted*:
  - *has delivered* means the nucleus is `+`;
  - *is delivering* means the nucleus is `-`, with the frame active;
  - *was about to explode* means the preparatory phase is at the mark, `-0`.

**The zoom contract.** A crystallized frame keeps its `VesselStitchWitness`, so `VesselStitch.Reopen` gives back its parts exactly. Gojo should zoom in, and only then, when one of five triggers fires:

1. **Undecided coarse join.** A join over phase words returns `?` or a wide support on a lane the question depends on (P144, P153).
2. **Marginal slot binding.** The filler passes its acceptance probe only near a mark. The box nearly holds the weight.
3. **Contention.** Two frames claim the same taker seam (P179 refuses; P065 / P068 race). Order now depends on ticks.
4. **Perturbation during preparatory.** An event lands on a role while the frame is in `-`. This is the "obstacle" of the goal arc.
5. **A quantity or timing question.** "How long?", "who first?", "how much is left?"

Zooming means: reopen, record only the relevant part with a non-publishing `VesselWatch`, then **re-coarsen** the result to phase words (P189 Seamed Coarse Goal is the primitive for metric-to-word coarsening). The rest of the scene stays crystallized. This is Falkenhainer & Forbus's "only the relevant model fragments" policy, made operational.

**The soundness condition.** This is what makes compression honest and not just hopeful. A frame's coarse *phase automaton* is a small transition relation over its port words. It is **sound** if, for every run in its probe suite, the tick-level port trace has three properties:
- With repeated identical rows removed (stuttering), it is a path of the automaton.
- Its jumps are recorded as evidence. VESSEL already counts marks passed between samples.
- It never shows a phase word the automaton forbids.

This is a stutter-insensitive simulation check. It can be computed today: generate an outcome table over the probe suite, then project each branch's port trace onto the phase lanes. A frame without a passing certificate is not crystallized. It is just a wiring.

### 2.4 Crystallization: the exact mechanism

I propose that **crystallization** is the following five-step pipeline. Each step uses an existing surface.

1. **Wire.** `VesselStitch.Stitch(parts, bindings)` performs the operadic composition:
   - nesting boxes into an outer diagram;
   - directed word seams;
   - undirected material seams.

   It is atomic: either all bindings apply, or the stitch is refused with reasons as data (one-taker conflicts, kind mismatches such as P190 / P191). The witness records every seam.
2. **Profile.** Choose the published lanes (P174 Ordered Port Publication, P175 Encapsulation, P176 Mixed Publication). Coarsen where appropriate (P189).
   - This is Langacker's profiling. **The same body with a different profile is a different lens, not a different frame.**
3. **Abstract.** Run the probe suite as a `VesselOutcomeTable`. Read off:
   - the phase automaton;
   - which slots are core (§2.2);
   - which distinctions inside the body are *invisible at the port* under every probe.
4. **Certify.** Check soundness (§2.3). Check **interior insensitivity**: alternative interiors that pass the same probes give identical port traces. This is the P192 / P193 degeneracy pattern, used here as a feature: they are interchangeable realizations of the unit.
5. **Register.** Store the frame record. Index it with `VesselPartialIndex` over its *recorded derivation*, so that an incomplete scene can retrieve it by *(established, owed)* signature, and `Separate(...)` can produce the smallest probe that tells candidate completions apart.

**When does a wiring deserve crystallizing?** I propose four conditions. All four should hold:
- **Closure.** Few open slots remain, and each has an acceptance probe.
- **A decided phase.** The nucleus lane is decided at the port: not permanently `?`.
- **Soundness.** A passing certificate.
- **Reuse.** It appears as a sub-assembly of at least two other frames or scenes. This is the MOP lesson: crystallize *shared scenes*.

**The frame-to-frame relations as operators on these records:**

| FrameNet relation | Gojo operator | Mechanism |
|---|---|---|
| `Subframe` | **NEST** | operadic substitution: a crystallized frame fills a box of an outer frame; the outer nucleus is computed from the inner nuclei |
| `Precedes` (cycles allowed) | **CHAIN** | a word seam from A's consequent word to B's preparatory gate; a cycle gives recurring events (*leaves*) |
| `Perspective_on` | **VIEW** | the *same Body*, a different port profile and/or orientation (`M -`, P053 Mirror; P133 / P134 dual perspective); *buy/sell*, *send/receive* |
| `Causative_of` / `Inchoative_of` | **DRIVE** / **UNDRIVE** | add or remove a driver slot that pushes the frame's flow: P099 / P100 as drivers, or the flow's own tendency. This is Levin's causative/inchoative test made structural |
| `Inheritance` | **REFINE** | pre-fill a slot, tighten a mark, or specialize a sub-box. The child **must pass every parent probe**: behavioural subtyping, checked rather than asserted |
| `Using` | **OBSERVE** | a read-only proxy into another frame's port (P177, P180); no shared taker |

The heavy lifting is done by **NEST, CHAIN and VIEW**. DRIVE produces the large causative/inchoative families. REFINE matters most for building a *lexicon*. At the meso layer it matters least, and its value is that it forces each specialization to pass its parent's probes. OBSERVE is how perception and communication frames attach to physical ones without disturbing them.

### 2.5 Default expectations versus live deviations

The clean split is **two questions answered by two different parts of the record**:

- **"What is it?"** is answered by the *type side*: the agentive derivation, the constitutive parts and the formal port signature, matched through `VesselPartialIndex`.
- **"What will it do?"** is answered by the *instance side*: template plus `VesselEdits` diff plus live state, actually run.

An **instance** is therefore `(frame or noun template, edit list, live state)`. A **deviation** is an edit that makes a *default probe* fail. The deviation's name is a lens on that diff.

| Case | Type side (what it is) | Instance side (what it does) | Reading |
|---|---|---|---|
| **Broken bucket** | bucket derivation; formal and constitutive match | template plus a P006 Leak edit; the telic *carry* probe fails | still a bucket (agentive and formal match); "broken" names the failed telic probe |
| **Rotten apple** | apple growth derivation (agentive and natural kind) | the natural-course run has advanced to its late phase (P125 Depletion-like) | "rotten" is *not* a deviation from apple; it is the **expected consequent phase of the apple's natural course**; only the *edibility* default fails |
| **Toy apple** | formal shell matches; **agentive differs** (manufactured) and **constitutive differs** | the eat probe fails; its telic run is *play* | not an apple: two of the four qualia disagree, including origin |
| **Leaves** | the natural-course frame of a tree part | attached, coloured, fall: a cyclic `Precedes` chain (P036 / P112) with the season word as the driver | a leaf on the ground in winter is *on course*, not deviant |
| **Sitting on a box** | still classified as a box | the *sit-on* frame's support slot accepted the box by probe (§4.3) | box-as-chair is a **slot binding**, not a reclassification; the box's telic run (contain) is untouched and simply not profiled |
| **Chair-as-box** | still a chair | a *store-in* frame's container slot accepted the chair by probe (it has a bounded region) | the same mechanism in mirror image |

**Defaults need no non-monotonic logic.** A default filler or default run is a **branch with an assumption** in an outcome table. It is preferred until a probe separates it from the alternatives, and then it is replaced. `VesselOutcomeTable` already refuses to union distinct outcomes into `?`. That is exactly the discipline that stops defaults being silently "averaged away".

---

## 3. A starter basis of about 27 Layer-2 frames

Design rule: a frame earns a place only if:
- (a) at least three independent traditions converge on it, **and**
- (b) it has a VESSEL body from existing primitives, **and**
- (c) it has a distinguishing probe against its nearest neighbour.

FrameNet names are illustrative neighbours: some have slightly different official spellings. Levin numbers refer to her section numbers.

### A. Place, containment and support

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 1 | **CONTAIN / HOLD** | P002, P013, P127 Margin | CONTAINER schema; FN `Containing`; Levin 15 (hold/keep); GL formal/telic of containers |
| 2 | **SUPPORT / BEAR** | load cell + strength mark + P088 Rupture (gap: gravity) | SUPPORT schema (Mandler); FN `Supporting`; Talmy (the resisting Antagonist) |
| 3 | **BE-AT / LOCATE** | `L @k` on P024 | FN `Being_located`; Jackendoff BE; Schank state |
| 4 | **ATTACH / SEPARATE** | P008 `J` pin, P043 joint, P088 (detach) | LINK schema; Levin 22 (combining/attaching) and 23 (separating); FN `Attaching` |

### B. Conveyance

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 5 | **MOVE-ALONG** (source→path→goal) | P023, P024, P025 | SOURCE-PATH-GOAL; Levin 51 (motion); FN `Motion`; Schank PTRANS/MOVE; Jackendoff GO |
| 6 | **PUT / PLACE** (caused motion into a goal) | driver + P024 into P002 | Levin 9 (putting, incl. 9.7 spray/load); FN `Placing`; PTRANS |
| 7 | **TAKE / REMOVE** | P005-style extraction from a source | Levin 10 (removing); FN `Removing` |
| 8 | **CARRY / CONVEY** (payload co-moves with a carrier) | P007/P008 pinned payload on a carrier on P024 | Levin 11 (sending and carrying); FN `Bringing` / `Sending`; PTRANS |
| 9 | **HAND OVER** (conserved transfer across a boundary) | P178 One-Taker Handoff (+ P188) | Levin 13 (change of possession); FN `Giving` / `Transfer`; ATRANS; Jackendoff possessional GO |
| 10 | **FILL / EMPTY** | P002 + P004/P005 with a fill-to-mark landmark; P082 Flush | Levin 9.7/10 locative alternations; FN `Filling` / `Emptying`; QPT liquid flow |

### C. Force, causation, enablement and blockage (Talmy's grid)

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 11 | **CAUSE (onset)** | P099 Load-Adding Trigger, `^` recruitment | Talmy onset causing; FN `Causation`; Levin causatives; Croft |
| 12 | **LET / ENABLE** (remove a blocker) | P100 Restraint-Opening, P072 opened, P094 | Talmy letting; FN `Preventing_or_letting`; Schank enablement |
| 13 | **BLOCK / PREVENT / HINDER** | P013, P075, P015, P083 | Talmy hindering; BLOCKAGE schema; FN `Hindering`; goal-arc obstacle |
| 14 | **HELP / ASSIST** | P078 OR-Gate, P081 Amplifier, P040 Bypass | Talmy helping; FN `Assistance`; goal-arc helper |
| 15 | **OPPOSE / BALANCE** | P054, P057, P121 | BALANCE schema; Talmy balance of strength; FN `Competition`-adjacent |
| 16 | **KEEP / MAINTAIN** (extended causation) | P165 Servo, P163/P164, P019 | Talmy extended causing; QPT equilibrium; homeostasis |

### D. Change of state

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 17 | **BECOME** (cross a threshold) | P089 Threshold Cliff, P090 Hysteresis, `L n` crossing | inchoative (Levin 45.4); FN `Becoming` / `Change_position_on_a_scale`; Jackendoff INCH; M&S culmination; QPT limit points |
| 18 | **BREAK / RUPTURE** (irreversible) | P088 (+ P094) | Levin 45.1 (break); FN `Cause_to_fragment`; Talmy |
| 19 | **MAKE / COMBINE** (create) | P016 Packet Conversion, P069 Rendezvous, P007 | Levin 26 (creation/transformation); FN `Creating` / `Building`; GL agentive |
| 20 | **CONSUME / DESTROY** | P123 Consumer-Harvest, P021 Annihilation, P125 | Levin 39 (ingesting) and 44 (destroy); FN `Ingestion` / `Destroying`; Schank INGEST; incremental theme |
| 21 | **CYCLE / RENEW** (natural course) | P036, P112, P119 Empty-Triggered Refill | CYCLE schema; FN cyclic `Precedes`; GL gap (§1.4) |

### E. Exchange and coordination

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 22 | **EXCHANGE** (two coupled handoffs) | P117 Fee Turnstile, P020, P188 | FN `Commerce_*` / `Exchange`; Schank (two ATRANSes); Levin 13.5–13.6 |
| 23 | **MEET / SYNCHRONIZE** | P069 Rendezvous, P188 | FN `Come_together`-adjacent; scripts; Petri synchronization |
| 24 | **COMPETE / CLAIM** | P065, P068, P179, P011 | FN `Competition`; Talmy opposition; goal conflict |

### F. Perception and communication (the non-conserving field)

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 25 | **SENSE / NOTICE** | P177 read-only observer, P126 Gauge, P095 Trip-Wire | Levin 30 (perception); FN `Perception_experience`; Schank ATTEND |
| 26 | **TELL / SIGNAL** | P184, P186 Relay, P185 Broadcast | Levin 37 (communication); FN `Communication` / `Statement`; Schank MTRANS / SPEAK |

### G. Agency and goal pursuit

| # | Frame | VESSEL core | Converging traditions |
|---|---|---|---|
| 27 | **PURSUE → SUCCEED / FAIL** (the goal arc) | `G` + P166 + P171 + P109 + P169 | Lehnert plot units; Schank plans/goals; FN `Attempt` / `Success_or_failure` / `Purpose`; Levin conative |
| 28 | **WAIT / DWELL** | P101, P102 Wait Timer, P110 Watchdog | FN `Waiting`; M&S state; scripts (waiting scenes) |

**How the long tail is produced.** Most FrameNet frames are *basis frame + field + VIEW + REFINE*:

| Everyday concept | Generated as |
|---|---|
| Commerce | EXCHANGE(HAND OVER goods, HAND OVER money), with VIEW buyer/seller |
| Teaching | TELL, CHAINed until the learner's gauge crosses a mark: BECOME on an *information* stock that the teacher keeps (reader field) |
| Theft | TAKE + HAND OVER without the owner's LET; it needs violable permission, which is a gap |
| Rescue | PURSUE (helper) + BLOCK removed (LET) on the victim's path to harm (an avoidance goal, P162) |
| Explosion | BREAK + MOVE-ALONG (dispersal); its preparatory phase is CAUSE or LET (§4.2) |

---

## 4. Three worked examples: the compressed frame and its VESSEL-3 expansion

### 4.1 `DELIVER`

**Compressed Layer-2 view (no ticks).**

| Role (structural signature) | Sender | Payload | Carrier | Recipient |
|---|---|---|---|---|
| kind | material source | material | conduit (path) | material sink, goal-side |
| conservation | gives up (taker side) | conserved, one unit | holds transiently | **taker**, the one-taker law |
| persists after? | yes, but empty | yes, *at recipient* | yes, but **no longer holds the payload** | yes, and holds it |
| core? | yes | yes | no: *bring* / *hand* skip it | yes: without it there is no culmination |
| affected (phase landmark)? | no | its position (`@k`) | no | **yes**: the count crosses 0 → `+` |

| Phase | Nucleus word | What holds |
|---|---|---|
| preparatory | `-` | payload at the sender or on the carrier, before the milestone |
| culmination | `-0` / `+0` | handoff at the recipient's seam |
| consequent | `+` | recipient holds the payload; the carrier is free |

**Structure:** `DELIVER = NEST[ HAND-OVER(sender→carrier) ; CHAIN ; CARRY(path) ; CHAIN ; HAND-OVER(carrier→recipient) ]`

**Lenses (VIEW) on the same body:**
- **send** profiles the *onset*. It entails only that the preparatory phase started, which is why *"I sent it but it never arrived"* is consistent.
- **deliver** profiles the *culmination* and requires the recipient's consequent `+`.
- **receive** is the recipient-side view of the culmination.
- **bring** / **take** fold sender and carrier into one participant.
- **fetch** is a CHAIN of two CARRYs with orientation reversed (`M -`).

**Fused expansion (verified).** A single machine, read through P024's path landmark:

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 2-3 1
P 3-4 1
L @2
L n4 0
O L0 L1 c4
```

The trace, with `L0` = path phase at the midpoint and `L1` = recipient consequent:

| Tick | t0 | t1 | t2 | t3 | t4 | t5 |
|---|---|---|---|---|---|---|
| `L0` | `-` | `-` | `-0` | `+` | `+` | `+` |
| `L1` | `{-0,+0}` | `{-0,+0}` | `{-0,+0}` | `{-0,+0}` | `+` | `+` |

`L0` reads before, at, then after, the nucleus as a sign word with no tick counting needed. `L1` stays at its unresolved first reading `{-0,+0}` and then becomes the consequent `+`.

**Seamed expansion (verified): three crystallizable parts.** The parts are sender, carrier and recipient. They are joined by two P178 one-taker seams (proxies `C 0.0` and `C 1.0`):

```vessel
V 3
T 7
M
C 1 1
O c0
M
C 0.0
C 1 0
C 1 0
P 0-1 1
P 1-2 1
L @1
O c2 L0
M
C 1.0
C 1 0
P 0-1 1
L n1 0
O L0 c1
```

The trace:

| Tick | Carrier `L0` (path phase) | Recipient `L0` |
|---|---|---|
| t0 | `-` | `{-0,+0}` |
| t1 | `-0` | `{-0,+0}` |
| t2 | `+` | `{-0,+0}` |
| t3 onward | **`?`** | **`+`** |

**A finding with design consequences.** After the handoff, the carrier's own path read becomes `?`. The carrier holds nothing, so there is nothing to place, as `format_spec` §4.2 specifies. The carrier *cannot tell* that delivery succeeded.

**Rule: anchor a frame's nucleus on a role that persists through the consequent state, which is normally the affected goal-side role. Never anchor it on a transient conduit.** This is Dowty's incremental-theme / affectedness criterion, rediscovered by the runtime. It also explains why *deliver* (recipient-anchored) entails arrival and *send* (sender-anchored) does not.

**Zoom triggers in practice:**

| Obstacle | What happens | Primitives |
|---|---|---|
| road blocked | trigger 4; the coarse nucleus stalls at `-` | P013 / P031 Dead End, P040 Bypass |
| recipient absent | the *return-to-sender* subframe is a CHAIN from a failed outcome lane | P109 Timeout, P046 Rebound |
| two recipients claim the parcel | trigger 3: the stitch is refused or the claim is contested | P179 |
| signature required | the recipient's seam becomes a request–grant handshake | P188 |

All of these are local reopenings. The rest of a larger scene (the shop, the payment) stays crystallized.

### 4.2 `EXPLOSION`: a whole-episode noun

**Compressed view.**

| Phase | Nucleus | What holds |
|---|---|---|
| preparatory | `-` | stored charge restrained; the *cause* is running (fuse burning, load accumulating) |
| culmination | a **point** at this resolution | the restraint fails and the charge disperses in one tick |
| consequent | `+` | the store is empty and fragments occupy the surroundings; irreversible |

Roles:
- **charge**: material, affected; its count carries the phase.
- **restraint**: constitutive strength, a mark.
- **trigger**: driver, core *for the causative lens only*.
- **surroundings**: goal-side, plural.

**Structure:** `EXPLOSION = CHAIN[ (CAUSE | LET | countdown) ; BREAK ; MOVE-ALONG(fan-out) ]`

The noun is a **whole-episode read**, as discussed in inquiry 2. From outside, the whole nucleus collapses to one thing.

**Verified expansion: fuse-driven (P106 Countdown + P088 Rupture + P033 Fork fan-out).**

```vessel
V 3
T 7
M
C 3 3
C *
C 8 8
C 4 0
C 4 0
P 0-1 1
P~ 2-3 4 ^L0:0
P~ 2-4 4 ^L0:0
L n0 0
L n2 8
O L0 L1 c3 c4
```

The trace:

| Tick | t0–t2 | t3 | t4 |
|---|---|---|---|
| fuse `L0` | `+` | `+0` (empty) | `+0` |
| charge `L1` | `{-0,+0}` | `{-0,+0}` | `-` |
| fragment cells | `0, 0` | `0, 0` | **`4, 4` in one tick** (`f[0 +4 +4]`) |

From t4 onward, nothing changes.

**What this shows:**

1. **The culmination is a Vendler achievement at this resolution.** The whole charge moves in a single tick. VESSEL *cannot zoom below a tick*. "The during of the blast" exists only if the frame is re-authored with a staged fan-out: a chain of forks with an `L t` odometer. That is a resolution choice made at authoring time, not a zoom. It is an honest limit, and it matches M&S's point that "point" and "culmination" are relative to the granularity of description.
2. **Degenerate causes.** The same consequent can be reached by three wirings:

   | Wiring | Primitives | Talmy pattern |
   |---|---|---|
   | fuse | P106 | timed letting |
   | spark | **P100** | letting: the restraint is removed |
   | last straw | **P099** | onset causing: the load passes the strength |

   At the coarse level they are **degenerate**: identical consequent words. The probes that separate them are minimal Levin-style diagnostics:
   - *remove the trigger*: the spark version never fires; the last-straw version fires anyway if loading continues;
   - *add one unit of load*: only last straw is sensitive to it;
   - *inspect the restraint after*: rupture means broken; opening means intact.

   `VesselOutcomeTable.Separation` returns the earliest tick and lane at which these branches diverge. **This is the degenerate-phrases experiment in miniature** (§5.2).
3. **The inchoative lens.** In *the boiler exploded* there is no driver slot. UNDRIVE gives a self-loading charge, so the restraint fails from its own build-up. In *they exploded the boiler*, DRIVE adds the trigger slot. That is Levin's causative/inchoative alternation as a structural operation.

### 4.3 Contextual slot-filling: *sitting on a box*

**Compressed view: the `SIT-ON` frame = MOVE-ALONG (onto) ; CHAIN ; SUPPORT ; WAIT/DWELL.**

| Role | Signature | Acceptance probe |
|---|---|---|
| sitter | material load (body mass), affected (position), persists | — |
| **support** | goal-side container of the load; **strength mark** (constitutive); persists | *bears the sitter's load without rupture, at a reachable height* |

| Phase | Nucleus |
|---|---|
| preparatory | approaching (`-`) |
| culmination | seated (`-0`, at the support) |
| consequent | the dwell holds (sitting); on failure, the outcome lane becomes *collapsed* |

**Coercion by probe.** Nothing in the `SIT-ON` frame mentions chairs. The support slot accepts **any filler whose constitutive strength passes the load probe**. A chair passes by design: that is its telic run. A box passes *incidentally*: its constitutive strength happens to suffice. The box keeps its own noun record untouched (telic = contain). The episode is "sitting", and the box is "being sat on". That is why we say *sitting on a box* and not *a box-chair*.

Pustejovsky's co-composition is the general form: the verb supplies the run, and the noun supplies the parts that make the run possible.

**Verified expansion: a sturdy box and a flimsy box.** The only difference is the strength mark. A body of 3 units moves onto the support. The support's rupture spare (P088) is recruited if the load passes the strength.

```vessel
V 3
T 6
M
C 3 3
C 6 0
C *
P 0-1 1
P~ 1-2 6 ^L0:+
L n1 4
L @1
O L0 L1 c1
```

(The flimsy box is identical except for `L n1 2`.)

| Tick | Sturdy: strength `L0` | Sturdy: seat `L1` | Flimsy: strength `L0` | Flimsy: seat `L1` |
|---|---|---|---|---|
| t1 | `-` | `-0` (at) | `-` | `-0` |
| t2 | `-` | `-0` | **`-0`** (at the mark) | `-0` |
| t3 | `-` | `-0` (seated; dwell holds) | **`+`** (load exceeds strength) | `-0` |
| t4 onward | `-` | `-0` | `-` | **`?`**: the load left through the rupture outlet and cannot be placed on the path |

At t4 the flimsy box moves the whole load out in one tick (`f[0 +3]`), and the runtime logs one *mark passed between samples* as `Sides.Continuous` evidence.

The two boxes are **identical while empty**. Their port traces agree until the probe "put a load of 3 on it" is applied, which is exactly the P192 / P193 dormant-degeneracy point from inquiry 2. The acceptance probe *is* the affordance test. *Swimming in a pool* works the same way: the container slot of `IMMERSE-IN` accepts a filler whose capacity exceeds the agent's body (the ratio rule from inquiry 2).

**Honest limits of this sketch:**
- The "body" is a stock of units and the "support" is a container. There is no gravity, no height and no geometry. SUPPORT is the image schema VESSEL realizes worst (§1.7).
- The sitter ends up dumped into `C *`. It does not fall to the floor.
- The structure of the frame, the coercion-by-probe mechanism and the degeneracy-until-probed result are all sound. The physics stand-in is crude.

---

## 5. Bridge to the next experiments

### 5.1 Idea segmentation

Event Segmentation Theory says boundaries fall where *prediction error* spikes. In this design a **segment boundary is a phase transition of some crystallized frame**: a culmination, or a predicted word that fails to appear. Segmenting a scene means *covering its port trace with certified frames*. Each frame's sound phase automaton must explain its stretch.

**A higher frame eclipses its sub-primitives when two conditions hold:**
1. Its certificate is sound for the lanes the scene actually observes.
2. No observed lane needs an interior distinction: interior insensitivity (§2.4).

When both hold, its parts stop being separately reportable. This is *L → U → rectangle*: once closed, the corners are no longer events, just constitutive parts.

Eclipse is **question-relative**. A question about timing or quantity (zoom trigger 5) re-exposes the parts through `Reopen`. So segmentation needs to be scored against the question being asked, not as one fixed parse.

### 5.2 Degenerate phrases

Degeneracy comes in three structurally different kinds, and each needs a different test:

| Kind | Example | Test |
|---|---|---|
| **Same body, different VIEW** | *buy / sell*, *send / receive* | equality of `Reopen` witnesses (same body); differences only in port profile and orientation. Degenerate by construction, with no probe needed |
| **Different bodies, same coarse consequent** | spark / last straw / fuse; fused / seamed delivery; *the vase broke* versus *X broke the vase* | `VesselOutcomeTable.Separation` under a probe suite; the separating probe *is* the meaning difference |
| **Different build order, same finished structure** | *door then lock* versus *locked door then route* | `VesselPartialIndex`: same signature, different recorded prefix; finished entries must *not* be split by hidden recipe |

The fused and seamed deliveries also show that **seams are not free**. Seam hops add latency and change race outcomes. Two crystallizations of "the same" frame are degenerate only *under probes that ignore timing*. The probe suite has to say whether timing is part of the meaning.

### 5.3 The top three open questions and risks before writing code

1. **Where do probe suites come from, and how do we keep them from becoming the new bloat?**
   - Everything above rests on probes: role signatures, coercion, frame identity, certificates.
   - Hand-authored suites for 28 frames are manageable. Hand-authored suites for every lexical refinement are FrameNet again.
   - Needed: a principled *generator* of probes from structure. For example: perturb each slot (empty, overload, remove the driver, delay), and keep only the probes that change a phase word. Also a cost bound, because outcome tables over many fillers grow combinatorially.
   - Decide this before any frame record is coded.
2. **Is the phase abstraction sound under composition?**
   - A certificate for A and one for B do not guarantee one for NEST(A, B) or CHAIN(A, B). Contention, one-taker refusals and seam latency are exactly the non-compositional effects that operad algebras assume away.
   - Needed: either a theorem-shaped rule (for example, CHAIN through word seams preserves soundness when the seam is read-only) or a policy that **every composite is re-certified**.
   - The fused versus seamed difference shows it is not automatic.
3. **Non-physical fields: possession, information, obligation, intention.**
   - The basis leans on three field distinctions: conserved versus copied, exclusive right-to-take, and goal words.
   - Ownership as a permit token grounds the *mechanics* but not *legitimacy* (theft, debt, promise). The agent model flagged in inquiry 2 is still missing. Goals are currently attached to machines, not to agents with bodies.
   - Without these, frames 9, 22, 24 and 27 are only half grounded. This is also where symbolic baggage is most tempting to smuggle in, so it needs an explicit design decision, not incremental drift.

*Also open, less urgent:*
- SUPPORT and CONTACT need geometry or gravity.
- Sub-tick culminations can only be refined by re-authoring.
- Lens metadata (English words → profile) must stay strictly outside the runtime, which is already the convention for `Target` and `Assumption`.

**A suggested first experiment, small and using only existing surfaces:**
1. Crystallize `DELIVER` from the seamed sketch.
2. Write its probe suite: recipient absent, path blocked, a second claimant, payload of 2.
3. Generate its outcome table and check the phase-automaton certificate.
4. Show that *send / deliver / receive* are three VIEWs with equal `Reopen` witnesses.
5. Show that the fused and seamed realizations separate *only* under a timing probe.

That would test the frame record, the certificate, VIEW and degeneracy together before any new grammar is proposed.

---

## Sources

**Checked during this round:**
- FrameNet frame relations, definitions and examples: [FrameNet (Wikipedia)](https://en.wikipedia.org/wiki/FrameNet).
- FrameNet relation acyclicity and cyclic `Precedes`: [FrameNet 1.3 consistency checks](https://research.cs.wisc.edu/zhu/s/FrameNet1.3/docs/frameDbConsistencyChecking.html) and [the rule report](https://research.cs.wisc.edu/zhu/s/FrameNet1.3/docs/reports/all_rules.html).
- FrameNet 1.5 size (about 1,230 frames): [Virk et al.](https://hal.archives-ouvertes.fr/hal-01709130/file/virk_18831.pdf).
- Libkind, Baas, Patterson & Fairbanks, *Operadic Modeling of Dynamical Systems: Mathematics and Computation* (ACT 2021 / EPTCS 372): [arXiv:2105.12282](https://arxiv.org/abs/2105.12282).

**Classic works, cited from memory:**
- Fillmore, "Frame semantics" (1982).
- Levin, *English Verb Classes and Alternations* (1993).
- Rappaport Hovav & Levin, "Building verb meanings" (1998) and "Reflections on manner/result complementarity" (2010).
- Dowty, "Thematic proto-roles and argument selection" (1991).
- Talmy, "Force dynamics in language and cognition" (*Cognitive Science* 12, 1988).
- Croft, *Verbs: Aspect and Causal Structure* (2012).
- Pustejovsky, *The Generative Lexicon* (1995).
- Vendler, "Verbs and times" (1957).
- Moens & Steedman, "Temporal ontology and temporal reference" (*Computational Linguistics* 14, 1988).
- Schank, *Conceptual Information Processing* (1975).
- Schank & Abelson, *Scripts, Plans, Goals and Understanding* (1977).
- Schank, *Dynamic Memory* (1982).
- Lehnert, "Plot units and narrative summarization" (*Cognitive Science* 5, 1981).
- Johnson, *The Body in the Mind* (1987).
- Lakoff, *Women, Fire, and Dangerous Things* (1987).
- Mandler, *The Foundations of Mind* (2004).
- Mandler & Pagán Cánovas, "On defining image schemas" (2014).
- Forbus, "Qualitative process theory" (*AI* 24, 1984).
- Falkenhainer & Forbus, "Compositional modeling" (1991).
- Kuipers, "Qualitative simulation" (1986).
- Spivak, "The operad of wiring diagrams" (2013).
- Fong & Spivak, *Seven Sketches in Compositionality* (2019).
- Baez & Master, "Open Petri nets" (2020).
- Jensen, *Coloured Petri Nets* (hierarchical nets with substitution transitions).
- Barsalou, "Frames, concepts, and conceptual fields" (1992) and "Perceptual symbol systems" (1999).
- Langacker, *Foundations of Cognitive Grammar* (1987).
- Zacks et al., "Event perception: a mind–brain perspective" (2007).
- Minsky, "A framework for representing knowledge" (1974).
- Jackendoff, *Semantic Structures* (1990).
- Gibson, *The Ecological Approach to Visual Perception* (1979).
- Wierzbicka, *Semantics: Primes and Universals* (1996).
- Fauconnier & Turner, *The Way We Think* (2002).
