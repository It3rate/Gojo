# VESSEL-3 Primitives and Composition: claude's Take

Sources: `Gojo.EncodingC/Vessel/primitives_library.md` (196 primitives, 210 verified blocks), `composition_guide.md`, the canonical prompt, and what I learned encoding all 196 primitives and blind-guessing 403 peer specimens. Every VESSEL sketch below was run through `VesselVerifier.VerifyMarkdown(md, check: true)` and passes. They are sketches, not library entries.

**Status labels:** the grammar and runtime are **implemented**. Library tiers and noun recipes are **exploratory**: my judgement, not a tested law.

---

## 1. Core vs. complete primitive list

### 1a. The workhorses (about 30 primitives carry most real use)

These carry the load because each is close to a single grammar atom. Almost every other primitive is one of these with a parameter changed, a slot filled, or two of them stitched together. Remove any one and a whole family of the library stops being expressible. Remove a mid-tier primitive and you can rebuild it from these.

| Role | Workhorse | Why it carries load |
|---|---|---|
| **Stock and place** | P001 Discrete Object, P002 Bounded Container, P003 Outside | A count in a capacity, and the boundless exterior. Every material idea starts here. |
| **Movement** | P023 Conduit, P004 Inlet, P005 Sink, P047 Lever | `P a-b w` plus its steered, reversible form. All transport, all reversal. |
| **Topology** | P024 Ordered Path, P028 Corner, P029 Junction, P033 Fork, P034 Merge, P036 Loop, P008 Two-Faced Site | Route shape: order, leaving the order, branching, joining, cycling, and binding two faces into one site. |
| **Resistance** | P013 Wall, P015 Pinch Point, P129 Pressure Witness, P130 Starvation Witness | Capacity and width create *visible* refusal (`b`) and shortfall (`d`). Most control loops close on these. |
| **Reading** | P126 Gauge, P127 Margin, P128 Relative Comparator, P195 Flow Sensor, P196 Flow Integrator | Count vs. mark, room vs. mark, count vs. count, signed flow, and passage total. Every gate needs a read. |
| **Gating** | P072 Valve, P073 Permissive Probe, P094 Set-Latch | A certain gate, a possible gate, and one-shot recruitment. These three are the whole of VESSEL's control vocabulary. |
| **Time** | P103 Delay Line, P054 Balance | A capacity-1 chain is the clock and the delay. Levelling one unit is the oscillator (P105 is a parameter of it). |
| **Wanting** | P156 Passive Conformance Monitor, P165 Bidirectional Servo | A goal and its error word, and a goal hand that steps on that error word. All regulation. |
| **Not knowing** | P144 Open Hypothesis, P148 Exact Agreement Inference | An unread word, and a join that narrows it. All inference and supposition. |
| **Seams** | P177 Read-Only Observer, P178 One-Taker Handoff, P184 Word Socket | Read across a seam, take across a seam, signal across a seam. All multi-structure work. |

A finer cut: about 12 of these are the true basis (cell, outside, pipe, spare pipe, joint, landmark on `n/m/b/d/f/t`, certain gate, possible gate, steering word, goal, join, proxy or socket). This matches the guide's 18 germs (§5.2). The rest of the list is the smallest *named* use of each atom that people actually reach for.

**Blind-test evidence that these are the right core:** they were the most reliably recognized cold. They scored close to 100% exact hits, and the misses clustered in mid-tier idioms built *from* them.

### 1b. The complete list, by tier and role

**Core (35).** The workhorses above.

> P001 Discrete Object · P002 Bounded Container · P003 Outside · P004 Inlet · P005 Sink · P008 Two-Faced Site · P013 Wall · P015 Pinch Point · P023 Conduit · P024 Ordered Path · P028 Corner · P029 Junction · P033 Fork · P034 Merge · P036 Loop · P047 Lever · P054 Balance · P072 Valve · P073 Permissive Probe · P094 Set-Latch · P103 Delay Line · P126 Gauge · P127 Margin · P128 Relative Comparator · P129 Pressure Witness · P130 Starvation Witness · P144 Open Hypothesis · P148 Exact Agreement Inference · P156 Passive Conformance Monitor · P165 Bidirectional Servo · P177 Read-Only Remote Observer · P178 One-Taker Handoff · P184 Word Socket · P195 Flow Sensor · P196 Flow Integrator

**Mid-tier / domain idioms (126).** These are named compositions you reach for in a particular domain. Each is two to four workhorses with a parameter fixed.

- **Material economics and flow** — buffering, rates, conversion, metabolism, growth:
  P006 Leak · P014 Buffer · P016 Packet Conversion · P017 Unspendable Remainder · P018 Carry Stage · P019 Steady State · P020 Bidirectional Exchange · P021 Annihilation · P022 Vacancy Propagation · P114 Reusable Permit · P115 Consumed Enable · P116 Catalyst Loop · P117 Fee Turnstile · P118 Token Bucket · P119 Empty-Triggered Refill · P120 Snowball · P121 Tipping Point · P122 Contagion Step · P123 Consumer-Harvest Step · P124 Cascade · P125 Depletion Exhaustion
- **Routing and topology** — route shapes:
  P025 Waypoint Path · P026 Serial Dependency · P027 Prerequisite Sequence · P030 Hub · P031 Dead End · P032 Trap · P035 Diamond · P037 Bounded Loop · P038 Holding Pattern · P039 Deadlock · P040 Bypass · P041 Bridge · P042 Face-Flip Joint · P043 Articulated Joint · P044 Shared-Site Overlap · P045 Turn-Taking Crossing · P046 Rebound
- **Direction and orientation**:
  P048 Counter-Oriented Use · P049 Opposed Follower · P050 Ganged Reversal · P051 Check Valve · P052 Shuttle · P053 Mirror · P055 Deadband Balance · P056 Polarizer · P057 Opposed Tug · P058 Ratchet
- **Switching, priority and arbitration**:
  P059 Switch · P060 Multiplexer Switch · P061 Crossbar Swap Switch · P062 Priority Dispatch · P063 Reserve Supply · P064 Priority Arbiter · P065 Contention · P066 Mutual Exclusion · P067 Mutual Inhibition · P068 First-Mover Capture · P069 Rendezvous
- **Gate logic and admission control**:
  P075 Inhibitor Gate · P076 Inverter · P077 AND-Gate · P078 OR-Gate · P079 Window-Gate · P080 Quorum Gate · P081 Amplifier · P082 Flush · P083 Backpressure Stop · P084 Scarcity Throttle · P085 Low-Water Cutoff · P086 Spillway · P087 Relief Valve · P088 Rupture
- **Thresholds, memory and triggers**:
  P089 Threshold Cliff · P090 Hysteresis Band · P092 Edge-Selective Gate · P095 Trip-Wire · P096 Memory Bit · P097 Peak-Hold · P098 Pulse-Triggered Release · P099 Load-Adding Trigger · P100 Restraint-Opening Trigger
- **Time and rhythm**:
  P104 Monostable Pulse · P105 Toggle · P106 Countdown · P107 Pulse Divider · P108 Accumulator · P109 Timeout · P110 Watchdog · P111 Refractory Period · P112 Relaxation Oscillator · P113 Leaky Integrator
- **Measurement and mapping**:
  P133 Shifted Perspective · P134 Dual Perspective · P139 Observation Fanout · P140 Complementary Readout · P141 Lane-Order Mapping · P142 Word-to-Route Mapping · P143 Cross-Seam Shadow Map
- **Goals and feedback**:
  P157 Tolerance Acceptance · P160 Conformance Gate · P161 Non-Conformance Diverter · P162 Avoidance Goal · P163 One-Sided Refill Correction · P164 Surplus Vent · P166 Route-Seeking Goal · P167 Regulated Pipeline · P168 Option-Preserving Goal · P169 Goal Conflict · P170 Gap Threshold · P171 Meta-Goal · P172 Streak Reset · P173 Accumulated Shortfall
- **Ports and seams**:
  P174 Ordered Port Publication · P175 Encapsulation · P176 Mixed Publication · P179 Contested-Seam Refusal · P180 Coexisting Reader & Taker · P181 Owner-Split Hub · P182 Bidirectional Port Seam · P183 Cell Alias Overlap · P185 Signal Broadcast · P186 Snapshot Relay · P187 Echo · P188 Request–Grant Handshake · P189 Seamed Coarse Goal

**Long tail (35).** Edge cases, witnesses, epistemic subtleties and degeneracy seeds. They are important for *honesty*: they say what the system refuses to invent. They are rarely composed into anything larger.

- **Object binding and grouping forms:**
  P007 Composite Object · P009 Collection · P010 Conditional Collection · P011 Slot Binding · P012 Capacity Reservation
- **Choices held open:**
  P070 Open Decision · P071 Decision Commit · P074 Certain-vs-Possible Fork · P101 Dwell · P102 Wait Timer
- **Sampling and read subtleties:**
  P091 Approach-Edge Memory · P093 Sampled Jump · P131 Simultaneous Debt and Pressure · P132 Option-Point Sensor · P135 Overlapping Bands · P136 Scope Exclusion · P137 Mixed-Side Ambiguity · P138 Cyclic-Order Refusal
- **Epistemic supports and inference:**
  P145 Restricted Support · P146 Undetermined Edge · P147 Absent-Peer Unknown · P149 Dynamic Inference Against a Moving Sample · P150 Landmark-Order Deduction · P151 Repeated Reference Binding · P152 Multi-Join Cascade · P153 Coarse-Detection Agreement · P154 Contradiction Detector · P155 Nonconforming Relation Witness · P158 Latent Conformance · P159 Ruled-Out Nonconformance Without Heading
- **Error witnesses** (refusal as data):
  P190 Lane-Kind Mismatch · P191 Dangling Material Reference
- **Degeneracy seeds:**
  P192 Cylinder vs. Möbius · P193 Open-Hold vs. Settled-Stay
- **Signed-flow extension:**
  P194 Momentum

Count: 35 + 126 + 35 = **196**.

An honest note on tiering: tier is *use frequency*, not importance. P070 Open Decision and P147 Absent-Peer Unknown are long-tail as *building blocks*, but they encode one of Gojo's central commitments: an open slot is not a zero. That commitment shows up in every composition through `?` reads.

---

## 2. Composition and slot-filling

**Short answer:** some composition is a genuinely tight mechanical fit, some is loose assembly, and most real structures are a mix. The dividing line is clear and predictable: **words snap together; stock has to be negotiated.**

### 2a. Where the fit is tight: real slots, real fillers

VESSEL has a small number of genuine **typed slots**. Anything that produces the right kind of thing fills them with no glue:

| Slot (consumer side) | Accepts (producer side) | Example |
|---|---|---|
| Gate condition `?Lx:S` / `?Lx~S` | **Any word:** gauge, margin, comparator, `b`/`d`/`f`/`t` read, path read, goal error `G`, socket `K`, open support `{}` | A Valve (P072) becomes a Low-Water Cutoff (P085) by filling its slot with a Gauge, a Conformance Gate (P160) with a goal, a Pulse-Triggered Release (P098) with a socket, and a Permissive Probe (P073) with an open support. **The valve's lines do not change.** |
| Steering `@Lx` / `@Gx` | Any signed word | A Lever (P047) steered by a comparator is a Balance (P054). Steered by a goal error, it is a Servo (P165). Steered by `f` of the previous link, it is Momentum (P194). |
| Trigger `^Lx:S` | Any word | A spare pipe recruited by pressure is a Bypass, Rupture or Backpressure Stop. Recruited by a gauge, a Set-Latch. By a goal's sum, Accumulated Shortfall. |
| Material proxy `C m.lane` | Any exported cell | Handoff, observer, owner-split. The one-taker law is enforced for you (P179 is the refusal). |
| Word socket `K m.lane` | Any exported word | Relay, broadcast, echo, handshake. |
| Join roles `A r0 r1 r2` | Any three words | Inference over physical reads and suppositions alike (P149, P150). |

These are true slot-and-filler fits, in the sense the guide describes ("a Decision is inserted by binding the admission; the corner's lines do not change"). The fit is tight because **a word carries no meaning beyond its side** (canonical prompt §4.6). The consumer never needs to know *what* produced `+`. Any producer of the right word kind is a legal filler.

Polarity is the only adapter: `:+` vs `:-`, `@` vs `@!`, and `M -`. It is a one-token change, not rewiring.

**Effortless compositions** (in practice these took me zero design thought):
- **Series:** the output cell of A is the input cell of B (Inlet → Buffer → Sink).
- **Conjunction:** stack gates on one pipe (AND).
- **Disjunction:** add a parallel pipe (OR).
- **Observation:** add any number of landmarks or observers. Reads never consume, so they never perturb.
- **Regulation:** add a goal and point a gate or steering slot at its error word.
- **Seams:** export a cell or word and bind a proxy or socket on the other side.

### 2b. Where it is loose: assembly that needs deliberate consideration

Material composition is **not** slot-filling. It is closer to plumbing. When two primitives share a cell, they change each other's behaviour. That is the physics working, but it means the parts are not independent:

1. **Shared-cell interference.** Put a Leak and a Gate on the same store and the gate's threshold is now reached on a different schedule. Any two pipes into one cell compete for its start-of-tick room (P065 Contention appears whether you wanted it or not).
2. **Calibration of numbers between parts.** A gauge's mark has to sit inside the capacity of the cell it reads. Widths have to be smaller or larger than rooms *on purpose*: a pinch, a leap and a wall are all the same pipe with different width/room ratios. Nothing checks that the marks you chose make sense together. Most of my verification failures were here (a mark never reached, a branch whose source started empty).
3. **Timing.** Start-of-tick room means a capacity-1 hop costs one tick, and a full chain carries one unit every two ticks. Seams add a tick per relay or judged read (the guide's seam rule). Composing two timed primitives often shifts a trigger by a tick and breaks a race, as in P068 First-Mover.
4. **Fused vs. seamed is a real decision.** Fusing copies lines and renumbers references. It gives same-tick, full resolution, and shared rotors. Seaming keeps two settlements, one taker per cell, and only words crossing. They behave differently (guide §3.1), so it is a modelling choice, not a formality.
5. **Renumbering is manual glue.** VESSEL refers to cells and landmarks by position. Fusing two blocks means re-indexing every `n3`, `L2`, `P 1-4`. That is the most purely clerical cost in composition today. Stitch (`VesselStitch`) helps but does not remove it.
6. **One-taker law forces new structure.** Two consumers cannot both drain one exported cell. You must add an owner split (P181) or an arbiter. The guide's point that "T = corner ⊕ corner ⊕ arbiter" is real: composing two corners *creates* a third thing.

### 2c. Verdict

Composition is **natural for control and observation, and deliberate for material**. The tight fits are genuine mechanical fits, not loose collections: the word slots are typed, polarity-adaptable, and side-effect free. Material assembly is a looser collection whose parts interact through shared capacity and time. That needs numeric calibration and a tick budget, and it sometimes *creates* new structure (arbiters, splits) that neither part contained.

That is not a defect. It is the honest cost of conservation. The glue needed most is:
- (a) symbolic local names or relative references, to remove renumbering;
- (b) a calibration check that marks are reachable and branches are exercised;
- (c) a tick-budget read for seams.

---

## 3. Information flow vs. collected object

**Both, and VESSEL keeps them distinct.** Which one you see depends on the resolution of your read. Within one tick and inside one machine, the parts form a single settled object. Across ticks, and always across seams, information travels with a measurable delay.

### Mode A: information actively travels

- **Through pipes over ticks (material carrying information).** In the Delay Line (P103), a unit takes one tick per capacity-1 hop. A Monostable Pulse (P104) is a one-tick event that *propagates* to whatever reads that site.
- **Through words within a machine.** A gate reads a landmark at *start of tick*. A change in one part reaches its readers on the next tick, never retroactively. In my P099 Last Straw, the event lands at t1, the store reads `+` at t1, and the release fires at t2. That is a causal chain with a visible lag.
- **Across seams.** In P186 Snapshot Relay, each hop adds one tick. In P187 Echo, a word returns a round trip later (I saw `K[?]` at t0, before the first gather). In P188 Request–Grant, the request crosses, the grant returns, and only then does the payload move. P189 Seamed Coarse Goal shows that information also *degrades* as it travels: a count gap becomes an undirected, met/unmet word one tick late.
- **Through feedback loops.** In a Servo (P165), the error word travels to the actuator and the actuator's effect travels back through the gauge, so information circulates. In P037 Bounded Loop, `t` accumulates the history of what passed.

### Mode B: collected into one object

- **Joints and pinned sites.** P008, P007 Composite Object and P009 Collection use `J a b` to make two cells *one site with two faces*. Nothing travels between them; they are one thing. P183 Cell Alias Overlap is the same at a port: two lanes, one stock.
- **Joins.** `A r0 r1 r2` constrains three words *simultaneously in one judgement*. P152 Multi-Join Cascade propagates a conclusion through a shared role with no tick cost, so it is constraint, not travel.
- **Fused composition.** Copy a decision into a corner and the decision and the turn settle in the same tick, as one local structure (§4.7: "elements connect freely and settle together").
- **Encapsulation and the port view.** Once composed, a structure publishes a port (P174, P175). From outside it is an object with a surface, such as one coarse word. Its internal flow is hidden *by design*. This is the canonical prompt's "concepts are stable reads at a resolution" (§8.3): the composite *becomes* a noun when you read it only through its port.

### Distinguishing the two

| Question | Travel | Object |
|---|---|---|
| Does a change in part X reach part Y later? | Yes: one tick per hop or seam read | No: same judgement |
| Can X be observed without Y? | Yes: separate cells, separate words | No: shared site, alias, or join |
| What does the trace show? | A wavefront moving across `n[...]` / `K[...]` | Simultaneous constraint (`A[1]`, `!`), or one stock on two lanes |

**A concrete contrast in one machine.** In the Pulse-Triggered Release (P098), the payload machine reads the trigger's word *across a seam*. Travel: one tick, a word crosses, nothing else does. Fuse the same two parts and the read becomes same-tick. Collapse the trigger into a joint with the payload cell and it stops being a trigger at all, because it *is* the payload.

So the answer is: **information travels inside and between composed structures, and the composition is an object only at the resolution of its ports.** That is the right behaviour for Gojo. A composed structure that froze into a pure object would have "nothing left to change" (canonical prompt §5.4).

---

## 4. Combining primitives into new concepts and nouns

**Yes**, and it works best as **coarse-to-fine stacking of distinguishing hints**: start from a generic primitive and add the *one* element that rules out the nearest alternative, until the concept clicks at the resolution you want. This is the Gojo ladder idea: each rung is a complete, valid, lower-resolution read. The blind test showed exactly how this behaves. A bare cell + inlet + gauge was read as Inlet, Container, Gauge or Threshold *depending on which port was watched*. Nouns emerge when enough contrasting elements are present that only one reading survives.

### 4a. From "container" to bucket, swimming pool and room

**Rung 0, shared by all three:** P002 Bounded Container (`C cap n`). It means "holds a count up to a limit". At this resolution bucket, pool and room are the same thing, and that is correct.

**Rung 1, what is held and how it gets in:**
- **Bucket / pool:** stock is a fluid-like medium: an anonymous count, filled and emptied through passages.
- **Room:** the stock is *occupants that route themselves*. Entry is a gated passage (a door), and leaving is an **open decision** (P070), not a drain.

**Rung 2, the distinguishing hints:**

| Hint (primitive) | Bucket | Swimming pool | Room |
|---|---|---|---|
| Capacity relative to the user | small: **fill to the brim, then empty completely** (batch) | large and **held in a band**, never emptied in normal use | occupancy limit with door **pressure** when full |
| Mouth / passages | **one mouth used both ways** (fill, then pour) | separate fill, overflow (skimmer), drain | **doors** = valves whose state is a token (P096 Memory Bit) |
| Characteristic dynamic | **P090 hysteresis edge memory:** fill while approaching from below, pour while falling | **P163/P164 level regulation + P036 circulation loop** (filter pump) | **P101 Dwell / P070 Open Decision:** occupants stay until they choose to leave |
| Relation to other things | *carried*: it is the moving intermediary between a source and a target | *fixed*: other things (swimmers) enter **it** | *a node on paths*: a junction (P029/P030) between corridors |
| What co-occupies it | nothing | **water and swimmers in one place** (P008 two-faced site) | people; furniture would be a second kind |

**Bucket at a click-able resolution.** Fill from a well to the brim, then pour into a target until empty, and repeat. One container, one band, two gated passages, and edge memory decides which way the mouth works. Verified trace: `c1` goes 0→4 (fill), then 4→0 while the target goes 0→4 (pour), then it refills.

```vessel
V 3
T 12
M
C *
C 4 0
C 20 0
P 0-1 1 ?L0:-,-0
P 1-2 1 ?L0:+,+0
L n1 2 1
O L0 c1 c2
```

Why this clicks as "bucket" rather than "pipe": a pipe is continuous (P019 Steady State). A bucket is **batch transport by a small container that alternates between filling and emptying fully**. The edge memory (`-0` rising vs. `+0` falling) is exactly the "I'm filling / I'm pouring" mode. Add P007 Composite Object (container pinned to a carried token) and you get the *portable* reading.

**Swimming pool.**
- A large basin held in a level band by a refill and a drain (P163/P164).
- A filter loop circulating 2 units each way (P036 Loop).
- A swimmer cell joined to the basin site (`J 1 4`, P008 Two-Faced Site), with swimmers admitted only once the water is deep enough (P072 Valve on a P126 Gauge).

Verified: the level stays at 8–9, circulation runs every tick, and 4 swimmers enter.

```vessel
V 3
T 10
M
C *
C 12 9
C 3 0
C *
C 6 0
C 4 4
J 1 4
P 0-1 1 ?L0:-
P 1-0 1 ?L0:+
P 1-2 2
P 2-1 2
P 5-4 1 ?L1:+
L n1 9 1
L n1 6
L n4 0
O L0 L2 c1 c4
```

What makes it click as "pool" and not "tank": **things enter the contents** (a co-occupying second kind of stock on the same site), the level is **maintained**, not used up, and the water **circulates**.

**Room.** A door token opens a gate (P115-style enable). Occupants enter until the room is full and then queue as pressure at the door (P013/P129). The exit is held by an **open decision**, so nobody leaves until they choose (P070).

Verified: 3 enter, the door shows refusal `b` once the room is full, and nobody leaves while the exit word stays open.

```vessel
V 3
T 8
M
C *
C 3 0
C *
C 1 1
C 1 0
P 3-4 1
P 0-1 1 ?L0:+
P 1-2 1 ?L1:+
L n4 0
L {+,-0}
L m1 0
O c1 L0 L2
```

What makes it click as "room": **the contents are agents with their own pending choices**, the passages are **stateful doors**, and the container is **a place on a route** (between corridors), not a vessel you move or fill.

**Resolution principle.** Each table row is one rung. Read only Rung 0 and all three are "container", which is valid. Add the passage pattern and the bucket separates (one mouth, batch). Add co-occupancy and maintenance and the pool separates. Add agents, doors and an open decision and the room separates. An LLM reading these blocks should land on the right noun *at the resolution of the hints given*, and it should be allowed to land on "container" if only Rung 0 is present.

### 4b. Additional emergent concepts

**Canal lock** (a noun built from five primitives):
- Upper pool, chamber and lower pool.
- The chamber levels with one side (P055 Deadband Balance).
- The boat moves only when the two levels are within the band (P072 Valve on a comparator).
- Once the boat is in, the chamber levels with the *other* side (gated on the boat's presence, P075/P072).
- The boat exits when equal.

Verified: the chamber goes 1→4 levelling with the upper pool, the boat enters at t4, the chamber drains to 3 against the lower pool's 2, and the boat exits at t6.

```vessel
V 3
T 16
M
C 9 8
C 9 1
C 9 1
C 1 1
C 1 0
C 1 0
L n0 n1 1
L n1 n2 1
L n4 0
P 0-1 1 @L0 ?L2:0 ?L0:-,+
P 1-2 1 @L1 ?L2:+ ?L1:-,+
P 3-4 1 ?L0:0
P 4-5 1 ?L1:0 ?L2:+
O c0 c1 c2 c3 c4 c5
```

"Lock" clicks from the **conjunction** of: two balances alternating under the control of a traveller's position, plus a traveller that can cross only at equality. No single primitive has that; the noun lives in the coupling.

**Thermostat / heater** (a device noun):
- P090 Hysteresis Band on a room-temperature store.
- P113 Leaky Integrator for heat loss.
- An inlet gated on the band's lower edge (on below, off above, with memory inside the band).

Swap the inlet for a drain gated on the upper edge and it becomes an air conditioner. Same skeleton, one polarity token. This is a clean example of a noun pair that differs by one hint.

**Bank run (a process concept):**
- P063 Reserve Supply (the bank's reserve).
- P124 Cascade: withdrawals gated on how much has already left.
- P125 Depletion Exhaustion.
- Optionally P186 Snapshot Relay, so depositors observe others' withdrawals one tick late (rumour).

The concept clicks at the cascade: departure feeds departure. Without it, the same parts read as "account withdrawals".

### 4c. Missing ingredients

These are things I could not express cleanly and had to fake or omit:

1. **Kinds of stock (typed material).**
   - *Gap:* a cell holds one anonymous count. The pool needed "water and swimmers in one place", which I faked with a joint between two cells. A room with people *and* furniture, or a bucket of water vs. sand, needs a second kind sharing one capacity.
   - *Fix:* multi-lane cells whose lanes share one capacity, which is the canonical prompt's lane basis (§4.3).
2. **Containers that are themselves stock.**
   - *Gap:* a bucket is *carried*: the container moves with its contents. VESSEL cells cannot move, so I can only show a bucket's *alternation*, not its *portability*. P007 Composite Object pins tokens but cannot move a cell's whole contents with it.
   - *Fix:* nesting, a cell that is an occupant of another cell. This is the single biggest gap for everyday nouns (cup, box, car, cart).
3. **Relative scale between bodies.**
   - *Gap:* "pool" vs. "bucket" is partly *size relative to a person*. I can compare counts (P128), but there is no calibrated reference body. Capacity 4 vs. 12 is arbitrary until a "person-sized" unit exists.
   - *Fix:* a calibration hint, a reference structure that marks are expressed against (a connected `ResolutionOf` / calibration, canonical prompt §4.6 and Axiom 9).
4. **Geometry and shape.**
   - *Gap:* open-top, inside vs. outside of walls, depth vs. width. VESSEL has capacity and order but no area or shell (the prompt's fill and anti-fill grades, §8.2). "Room" leans on walls and enclosure that I could only show as refusal.
5. **Purpose / affordance of an external agent.**
   - *Gap:* "bucket" is strongly "a thing *someone* uses to carry water". VESSEL has goals (`G`), but the user of the noun sits outside the structure. A goal whose hand acts on a *different* structure's port (a seamed goal hand) would let affordance be expressed.
6. **Persistent individual identity.**
   - *Gap:* units are anonymous counts. "The same swimmer" or "my bucket" needs identity-bearing tokens (`C 1 1` per individual works, but does not scale).
7. **Relative naming in composition.**
   - *Gap:* a practical, not conceptual, gap. Positional references make stacking hints error-prone, as every sketch above shows.
   - *Fix:* local, relative or slot-named references, removable before encoding so the structure still carries the meaning.

**Bottom line for part 4.** About 200 verified primitives are enough to build *process* and *device* nouns (lock, thermostat, bank run, turnstile, metronome, heart-like pump) today, by stacking two to five hints. *Everyday object* nouns (bucket, pool, room) can be reached at a coarse but recognizable resolution. Making them click unambiguously needs typed stock, nesting, and a scale calibration, in that order of priority.
