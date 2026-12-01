# VESSEL-3 primitives and composition

## 1. The workhorses and the complete list

My take is that the 196 entries make a good **library of recognizable structures**, not a flat alphabet of 196 equally fundamental atoms. A valve is a reusable mechanism. A watchdog already builds on a timer and a reset. Cylinder versus Möbius is a diagnostic pair. All three belong in the library, but they carry different kinds of load.

I would reach for these workhorses first. They cover much of discrete transport, admission, control, and observation. This is a design judgement, not a claim about measured frequency across domains.

| Workhorses | Why they carry the load |
|---|---|
| Discrete object, bounded container, outside, inlet, sink (P001–P005) | They establish what persists, where it can sit, what can enter or leave, and what the model intentionally does not count. |
| Pinned joint and buffer (P008, P014) | A joint gives two aspects a real shared site. A buffer lets two stages operate at different times without confusing the handoff with the identity of either stage. |
| Conduit, ordered path, fork, merge, loop (P023, P024, P033, P034, P036) | These cover movement, relative position, alternatives, convergence, and recurrence. A pipe moves stock. A path read tells you where that stock is relative to a landmark. |
| Reversible conduit, selector, valve, set-latch (P047, P059, P072, P094) | They separate four things that look like “a switch” in prose: reverse the same route, select a different route, permit passage, and retain a change after its trigger is gone. |
| Gauge, margin, pressure, signed flow (P126, P127, P129, P195) | They answer different questions. How much is held? How much can still fit? What was refused? What actually crossed, and in which direction? A flat level cannot answer the last three. |
| Open hypothesis, restricted support, passive conformance (P144, P145, P156) | They let the structure say “not decided,” “some alternatives ruled out,” and “currently meets or misses the requirement,” without automatically changing anything. |
| Port publication, material handoff, word socket (P174, P178, P184) | They are the basic vocabulary for boundaries. Expose a selected set of lanes, transfer accounted stock, or let another machine read a control word without consuming the source. |

### Complete categorized list

This is a proposed filing scheme for the [master primitive library](../primitives_library.md), not the library's original order or a ranking of importance. **Core** entries are broadly reusable construction or reading patterns. **Mid-tier** entries capture common combinations and domain-shaped mechanisms. **Long-tail** entries isolate fine distinctions, edge cases, or special behaviors. Each base ID appears once. The 210 blocks include alternative builds, not 210 different names. The source of record is `../primitives_library.md`.

#### Core — sites, material participation, and routes

- P001 — Discrete Object
- P002 — Bounded Container (Reservoir)
- P003 — Outside (Boundless Exterior)
- P004 — Inlet (Source)
- P005 — Sink (Drain)
- P007 — Composite Object (Pinned Multi-Aspect Bundle)
- P008 — Two-Faced Site (Binding / Pinned Joint)
- P009 — Collection (Pinned Aggregate Bag)
- P013 — Wall (Refused Offer)
- P014 — Buffer (Staging / Vacancy Buffer)
- P023 — Conduit (Direct Passage)
- P024 — Ordered Path (Path Horizon)
- P026 — Serial Dependency (Unbypassed Chain)
- P028 — Corner
- P029 — Junction (Multi-Option Pivot / T-Junction)
- P031 — Dead End
- P033 — Fork (Fair Split / Fan-Out)
- P034 — Merge (Funnel / Fan-In)
- P036 — Loop (Ring / Closed Circulation)

#### Core — control, memory, and evidence

- P047 — Lever (Reversible Conduit)
- P051 — Check Valve (One-Way Guard)
- P059 — Switch (1-to-2 Demultiplexer / Selector)
- P060 — Multiplexer Switch (2-to-1 Selector)
- P070 — Open Decision (Unsettled Choice Hold)
- P072 — Valve (Certain Gate)
- P077 — AND-Gate (Conjunctive Interlock / Veto)
- P078 — OR-Gate (Parallel Redundant Admission)
- P089 — Threshold Cliff (Exact Regime Change)
- P094 — Set-Latch (One-Shot Permanent Recruitment)
- P096 — Memory Bit (SR-Latch / Bistable State)
- P101 — Dwell (Settled Stay)
- P106 — Countdown (Fuse / One-Shot Timer)
- P108 — Accumulator (Discrete Pulse Counter)
- P126 — Gauge (Threshold Comparator)
- P127 — Margin (Room Gauge)
- P128 — Relative Comparator (Inventory Ordering)
- P129 — Pressure Witness (Target Refusal Read)
- P130 — Starvation Witness (Shortfall / Debt Meter)
- P139 — Observation Fanout
- P144 — Open Hypothesis (Complete Uncertainty `?`)
- P145 — Restricted Support (Partial Constraint)
- P147 — Absent-Peer Unknown (`?`)
- P156 — Passive Conformance Monitor
- P195 — Flow Sensor

#### Core — exposing and crossing boundaries

- P174 — Ordered Port Publication
- P175 — Encapsulation (Port Projection)
- P176 — Mixed Publication
- P177 — Read-Only Remote Observer (Non-Taking Proxy)
- P178 — One-Taker Handoff (Conserved Cross-Seam Transfer)
- P180 — Coexisting Reader & Taker
- P184 — Word Socket (Read-Only Control Seam)
- P185 — Signal Broadcast (1-to-Many Read Fan-Out)

#### Mid-tier — allocation, layout, and routing

- P006 — Leak (Background Bleed)
- P010 — Conditional Collection (Filtered Accumulator)
- P011 — Slot Binding (Claim-and-Lock Assignment)
- P012 — Capacity Reservation
- P015 — Pinch Point (Bottleneck / Choke)
- P016 — Packet Conversion (Toll / Bundler)
- P019 — Steady State (Rate Matching)
- P020 — Bidirectional Exchange
- P022 — Vacancy Propagation
- P025 — Waypoint Path (Multi-Horizon Route)
- P027 — Prerequisite Sequence
- P030 — Hub (Star Distributor)
- P032 — Trap (Point of No Return)
- P035 — Diamond (Reconverging Choice)
- P037 — Bounded Loop (Repeat-Until Exit)
- P038 — Holding Pattern
- P040 — Bypass (Detour Recruitment)
- P041 — Bridge (Narrow Reversible Crossing)
- P043 — Articulated Joint (Hinged Dual-Chain Coupling)
- P044 — Shared-Site Overlap (Intersecting Pathways)
- P045 — Turn-Taking Crossing (Separated Overlap)
- P053 — Mirror (Opposed-Orientation Seam)
- P054 — Balance (Leveller / Differential Equalizer)
- P055 — Deadband Balance (Hysteresis Equalizer)
- P061 — Crossbar Swap Switch (2×2 Router)
- P062 — Priority Dispatch (Primary-Before-Secondary Outlet)
- P063 — Reserve Supply (Fallback Inlet)
- P064 — Priority Arbiter (Preemptive Merge)
- P065 — Contention (Shared-Bottleneck Congestion)
- P066 — Mutual Exclusion (Mutex Permit)
- P067 — Mutual Inhibition (Winner-Take-All)
- P068 — First-Mover Capture (Exclusive Prize Race)
- P069 — Rendezvous (Synchronization Barrier)

#### Mid-tier — admissions, releases, and dynamics

- P071 — Decision Commit (Sticky Commitment)
- P073 — Permissive Probe (Optimistic / Default-Open Gate)
- P074 — Certain-vs-Possible Fork
- P075 — Inhibitor Gate (Occupancy Suppression)
- P076 — Inverter (Absence-to-Presence Complement)
- P079 — Window-Gate (Bandpass Valve)
- P080 — Quorum Gate (Threshold-Count Enable)
- P081 — Amplifier (Low-Power Wide Gate)
- P082 — Flush (Commanded Emptying)
- P083 — Backpressure Stop (Self-Halting Refusal)
- P084 — Scarcity Throttle (Proactive Headroom Gate)
- P085 — Low-Water Cutoff (Reserve Floor)
- P086 — Spillway
- P087 — Relief Valve (Pressure-Gated Release)
- P088 — Rupture (Weak-Link Fracture)
- P090 — Hysteresis Band (Schmitt Trigger)
- P095 — Trip-Wire (Passage-Triggered Alarm)
- P097 — Peak-Hold (High-Water Ratchet)
- P098 — Pulse-Triggered Release (Decoupled Trigger)
- P099 — Load-Adding Trigger (*Last Straw* Atom)
- P100 — Restraint-Opening Trigger (*Spark* Atom)
- P102 — Wait Timer (Unmet-Run Meter)
- P103 — Delay Line (Shift Register)
- P104 — Monostable Pulse (Single-Tick Flash)
- P105 — Toggle (Flip-Flop / 1-Bit Clock)
- P109 — Timeout (Unmet-Target Escalator)
- P110 — Watchdog (Dead-Man's Switch / Heartbeat Timeout)
- P111 — Refractory Period (Cooldown Gate)
- P112 — Relaxation Oscillator (Sawtooth Clock)
- P114 — Reusable Permit (Static Catalyst)
- P115 — Consumed Enable (One-Shot Permit)
- P116 — Catalyst Loop (Turnover Enzyme Cycle)
- P117 — Fee Turnstile (1-for-1 Spend-to-Pass)
- P118 — Token Bucket (Burst-Capped Rate Limiter)
- P119 — Empty-Triggered Refill

#### Mid-tier — goals, mapping, and coordination

- P132 — Option-Point Sensor (Opportunity vs. Affordability)
- P133 — Shifted Perspective (Dual Anchor Read)
- P134 — Dual Perspective (Two Observers, One Reality)
- P140 — Complementary Readout
- P141 — Lane-Order Mapping (Permutation Transducer)
- P142 — Word-to-Route Mapping (3-Way Classifier)
- P148 — Exact Agreement Inference (Transitive Join)
- P154 — Contradiction Detector (Exhausted Support `!`)
- P155 — Nonconforming Relation Witness
- P157 — Tolerance Acceptance (Banded Conformance)
- P160 — Conformance Gate (Norm-Compliant Admission)
- P161 — Non-Conformance Diverter (Conform vs. Deviate Split)
- P162 — Avoidance Goal (Repeller / Safety Boundary)
- P163 — One-Sided Refill Correction
- P164 — Surplus Vent (One-Sided Drain / Homeostat)
- P165 — Bidirectional Servo (Goal Hand / Restoring Equilibrium)
- P166 — Route-Seeking Goal (Path-Guided Stepper)
- P167 — Regulated Pipeline (Downstream-Goal Coupling)
- P168 — Option-Preserving Goal (Keep-Exits-Alive)
- P169 — Goal Conflict (Incompatible Objectives)
- P170 — Gap Threshold (Graded Discrepancy)
- P173 — Accumulated Shortfall (Cumulative-Stress Trip)
- P179 — Contested-Seam Refusal (Exclusive Claim Guard)
- P181 — Owner-Split Hub (Legal 1-to-2 Material Port)
- P182 — Bidirectional Port Seam (Mutual Cross-Seam Exchange)
- P186 — Snapshot Relay (1-Tick Signal Hop)
- P187 — Echo (Self-Observation Round Trip)
- P188 — Request–Grant Handshake (Lockstep Control Seam)
- P196 — Flow Integrator (Passage Odometer)

#### Long-tail — specialized physical regimes

- P017 — Unspendable Remainder (Residue)
- P018 — Carry Stage (Radix Rollover Rung)
- P021 — Annihilation (Mutual Cancellation)
- P039 — Deadlock (Full-Cycle Stall)
- P042 — Face-Flip Joint (Half-Twist Crossing)
- P046 — Rebound
- P048 — Counter-Oriented Use (Opposed-Definition Lane)
- P049 — Opposed Follower (Inverted Direction)
- P050 — Ganged Reversal
- P052 — Shuttle (Pendulum / Reciprocator)
- P056 — Polarizer (Anti-Equalizer / Diverger)
- P057 — Opposed Tug (Bidirectional Pull)
- P058 — Ratchet (Pawl-Locked Stepwise Climb)
- P091 — Approach-Edge Memory (Rising vs. Falling Read)
- P092 — Edge-Selective Gate (Directional-Band Switch)
- P093 — Sampled Jump (Leap)
- P107 — Pulse Divider (Prescaler)
- P113 — Leaky Integrator (Subthreshold Bleed & Spike)
- P120 — Snowball (Autocatalysis / Self-Amplifying Growth)
- P121 — Tipping Point (Unstable Equilibrium)
- P122 — Contagion Step (Contact-Gated Conversion)
- P123 — Consumer-Harvest Step (Metabolic Feeding)
- P124 — Cascade (Departure-Driven Run / Reserve Panic)
- P125 — Depletion Exhaustion (Finite-Resource Burnout)
- P194 — Momentum

#### Long-tail — observational distinctions and seam diagnostics

- P131 — Simultaneous Debt and Pressure
- P135 — Overlapping Bands (Shared-Zone Ambiguity)
- P136 — Scope Exclusion
- P137 — Mixed-Side Ambiguity
- P138 — Cyclic-Order Refusal
- P143 — Cross-Seam Shadow Map (Isomorphic State Mirror)
- P146 — Undetermined Edge
- P149 — Dynamic Inference Against a Moving Sample
- P150 — Landmark-Order Deduction (Relative Calibration)
- P151 — Repeated Reference Binding
- P152 — Multi-Join Cascade (Shared-Role Propagation)
- P153 — Coarse-Detection Agreement
- P158 — Latent Conformance (Undecided Satisfaction `?`)
- P159 — Ruled-Out Nonconformance Without Heading
- P171 — Meta-Goal (Completion Watcher)
- P172 — Streak Reset
- P183 — Cell Alias Overlap
- P189 — Seamed Coarse Goal (Metric-to-Word Coarsening)
- P190 — Lane-Kind Mismatch
- P191 — Dangling Material Reference
- P192 — Cylinder vs. Möbius Sibling Pair (Topological Degeneracy Seed)
- P193 — Open-Hold vs. Settled-Stay Sibling Pair (Epistemic Degeneracy Seed)

## 2. How tightly do the parts slot together?

**The mechanical fit is often tight. Choosing what the fit should mean takes thought.** A slot is an unfinished job in a structure, not simply a place to put another named object.

- **Tight word fit.** A tank publishes a settled threshold word. A valve has an unbound control socket (`K ?`). Bind the two and the valve can interpret the word as admission without being given the tank, its stock, or its threshold calculation. The two modules remain independently understandable. If one publishes *room remaining* while the other expects *stock above mark*, the lane may still be the right kind but the wiring does the wrong thing. Check orientation, what each side means by the sign, what happens at the edge, and whether unread means hold or permits speculative passage.
- **Tight material fit.** A receiver's formal material proxy (`C ?`) binds to an exported owner cell. A downstream pipe can now take from the actual stock, rather than from a number representing it. A second observer is fine. A second foreign taker of the same owner cell is not an automatic fork, even if it arrives via another alias. Put the fork in the owner and export its two outlet cells, or build local arbitration around a shared pivot. That rewiring changes the physical model and is sometimes exactly what the concept demands.
- **Tight multi-slot fit, explicitly authored.** A pump module might need both a material source and a separate permission word. The current `VesselStitch` can validate and bind both slots together, or refuse the group. It does not infer which of five available lanes is the intended source, whether the permission is fresh enough, or whether an empty source and a denied source should be treated alike. Witnessed reopening lifts explicit seams back to templates and can report losses. It is not automatic decomposition into intuitively named parts. See the current `VesselStitch.cs` alongside the [composition guide](../composition_guide.md), whose gap inventory predates some of the implementation.
- **Genuine slot-filling of a concept.** Give a corner an arrival landmark, a held pivot, and an outlet gated by a word socket. Insert a decision structure by sending it the arrival observation and wiring its answer to the outlet's permission. The decision owns the rule for when permission settles. Positive permission admits the turn. Unsettled permission leaves the traveler at the pivot under a certain gate. No alternate forward leg is needed. A return is a separate connected route if wanted. A negative word on a reversible pipe is not inherently “turn back along the approach.” Also, an already obligatory corner must first be opened at the right joint. Plugging a decider into an observation-only lane cannot make the turn optional.
- **Loose composition is useful too.** A reservoir, its gauge, and an unused neighboring route can be grouped and published as one assembly. That's a decent starting object, but the route has not become an emergency bypass unless its admission and destination actually connect it to the failure it is meant to handle. Adjacency and grouping do not establish control or material continuity.

My rule of thumb is to wire directly when a producer already offers the exact evidence the receiver wants at the right tick. Otherwise add the smallest piece of real structure that makes the fit honest. A threshold turns stock into permission, a buffer bridges timing, and a fork accounts for allocation. A word seam can add a snapshot tick, so a fast interlock may need both halves inside the same local machine. Those are three different reasons for glue, not a reason to invent a general adapter bag.

## 3. Does information travel, or do the parts become an object?

Both, and the same assembly can be read both ways. **Composition describes what is connected. Runtime describes what crosses those connections.**

| Mode | Concrete example | What actually changes |
|---|---|---|
| Material participation | One-taker handoff (P178) | The owner loses a unit and the receiver gains it through a pipe. An observer reading the owner does not cause a second loss. |
| Active informational coupling | Gauge → word socket → valve, or request–grant (P188) | The published word is gathered and can change a later gate decision. No material is taken from the gauge. A goal or landmark on its own is a read, not a message that necessarily changes another part. |
| Collected object / shared identity | Pinned multi-aspect bundle (P007), or one boundary publishing stock and gauge together (P176) | A reader can treat the whole as one object with several aspects. A pin establishes a common site for a read, and a publication puts lanes behind one interface. Neither fact alone sends units or orders a neighboring part to act. |

Take a tank assembly. The liner, fill port, drain port, and gauge can be treated as one object when asking “what can I connect this to?” During execution the drains and fill lines carry stock. Only if an actual connection consumes the gauge's word does that read control something, for example by opening a refill valve. Looking at the assembly as one object does not turn off its internals. Conversely, putting two live machines in one file does not make them communicate.

## 4. How nouns emerge from combinations

Yes, **if the aim is to make roughly the same idea emerge at a declared resolution**. I would not start with a noun and try to bolt on enough descriptors to guarantee its name. I would start from the questions the other reader should be able to answer and add the first physical contrast that rules out the near neighbors. Two builds may evoke the same noun if they preserve that contrast. One build may legitimately evoke multiple nouns if the distinguishing properties were not modeled.

“Container” is the shared skeleton here. It supplies an inside that can hold something, a limit, and a meaningful outside. The following assemblies are sketches in terms of library parts, not existing verified domain specimens.

| Candidate | Stack the distinguishing elements | What should click, and what remains open |
|---|---|---|
| **Room** | Bounded interior (P002) → several interior sites linked as an ordered path (P024) → exterior access through a selectively open, traversable doorway (P047/P072) → an occupant can enter, circulate, and leave; the rest of the perimeter admits no crossing. | This is a *place occupants use*, rather than a pot filled by a supply pipe. An interior with a door could still be a cabin, cell, or closet. An adjoining corridor and evidence of ordinary occupancy help if that distinction matters. An absent crossing is not automatically a measured wall. |
| **Bucket** | Finite reservoir → one principal mouth used reversibly for fill/pour (P047) → retains stock while its mouth is not in a discharge posture (P072/P101) → the loaded container can itself be carried and tipped as a unit, without detaching the stock from its owner. | This feels like a portable open vessel rather than a fixed tank. Carrying by a handle or dipping the mouth into a source distinguishes it further from a bottle or small tank. Today a control word can *stand in* for tilt. The library does not itself supply the rigid motion, handle geometry or gravity that would establish literal tipping. |
| **Swimming pool** | Fixed reservoir with retained liquid → distinct fill/drain and target waterline (P004/P005/P126) → a separate swimmer route across the occupied region, with an edge for entry and exit → traversal is available when the water is sufficiently deep (P160). | This is a *basin someone can enter and traverse*, not just water storage. Distinguish the swimmer from the stored water by separate lanes and couple them with a read; don't consume water just because a swimmer moves. An intended swimming route and controlled waterline separate it from a random pond at a coarse resolution. Shape, actual depth distribution, surface behavior and buoyancy are not inferred from a scalar count. |

Notice that “large bucket,” “small pool,” and “room full of water” do not sort reliably by capacity. The useful differences are whether the boundary travels, what crosses it, and what participants can do inside. A cheap blind test would encode each in two independent ways, show a reader the structures and their decisive traces without the nouns, and ask what each affords before asking what to call it. If readers say “tank” for pool, add a swimmer/edge witness before adding decorative detail. If readers say “washbasin” for bucket, show carriage with retained contents. Those probes help an LLM converge on the intended idea without demanding exact names or identical encodings.

Two more examples:

- **Airlock.** Start with a staging chamber (P014) between two guarded passages (P072). Enforce mutual exclusion (P066), then make the exit wait for a chamber pressure reading to conform to the destination reference (P126/P160). Show enter → close → equalize → exit, plus a refused premature exit. Two doors and a buffer alone could be a vestibule. The pressure-conditioned permission is what makes *airlock* click. Actual gas dynamics would require a richer pressure model; pipe-refusal pressure is not an interchangeable substitute.
- **Drawbridge.** Start with a narrow crossing (P041) and a second route that passes beneath the same site, kept separate rather than sharing stock (P045). Use a shared control to admit one route at a time, with delayed changeover if the crossing is occupied (P066/P027). Show which traveler can pass in each position and refusal to change position mid-crossing. Without the over/under relation, the same interlock could be a railway crossing. Without a movable span, it only behaves like a drawbridge under a traffic-control read.

The biggest missing ingredients for literal physical nouns are **spatial enclosure and shape, object-relative geometry and motion, and calibrated distinctions between kinds of participation**. The existing parts are strongest when the intended noun is recognizable from topology, containment, admission, and use. Keep the rest as explicit assumptions or add measurable structure when a question actually needs it. The goal is for independent readers to recover the same important affordances and contrasts, not for one unlabeled graph to force one universal name.
