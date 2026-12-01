# Honest Conceptual Assessment of `VESSEL-3` Primitives & Higher-Level Composition

*(Grounded in the 196-primitive / 210-block master library in `primitives_library.md`, `primitives_catalog.md`, and `composition_guide.md`.)*

---

## 1. Core vs. Complete Primitive List

### 1.1 The Workhorse Core (36 Primitives That Carry ~80–85% of Real Use)

If you strip away specialized dynamics, epistemic edge cases, and diagnostic witnesses, **36 workhorse primitives** carry almost the entire structural load of `VESSEL-3`. Everything else in the 196-primitive library is either a 2–4 piece composition of these 36, a domain-specific feedback pattern, or an observational/epistemic corner case.

Why these 36 carry the load: they cover the **six orthogonal jobs** any physical or logical structure needs—**holding**, **moving**, **gating**, **timing**, **judging**, and **connecting across seams**.

| Role | Workhorse Primitives (36) | Why They Carry the Load |
| --- | --- | --- |
| **Stock, Sites & Conversion (7)** | `P001` Discrete Object, `P002` Bounded Container, `P003` Outside, `P004` Inlet, `P005` Sink, `P008` Two-Faced Site (Pin `J`), `P016` Packet Conversion (`k:1`) | The entire material ontology: indivisible tokens, finite capacity, open boundaries, aggregate pinning, and scale/stoichiometry conversion. |
| **Topology & Routing (8)** | `P023` Conduit, `P024` Ordered Path (`L @k`), `P028` Corner (`P~`), `P029` Junction, `P033` Fork, `P034` Merge, `P036` Loop, `P047` Lever (`@ref`) | Every spatial/causal graph shape: move, order, turn off-order, branch, fan-out, fan-in, cycle, and reverse direction. |
| **Gating, Switching & State (7)** | `P059` Switch (1-to-2), `P062` Priority Dispatch, `P072` Valve (`?ref:set`), `P073` Permissive Probe (`?ref~set`), `P075` Inhibitor Gate, `P094` Set-Latch (`^`), `P096` Memory Bit (SR-Latch) | All control logic: route selection, priority overflow, certain vs. optimistic admission, suppression, irreversible recruitment, and persistent 1-bit state. |
| **Time & Rhythm (3)** | `P103` Delay Line, `P105` Toggle, `P106` Countdown | The three temporal atoms: transport latency, periodic clock/oscillation, and finite duration/fuse. |
| **Sensing, Goals & Inference (7)** | `P126` Gauge (`n`), `P127` Margin (`m`), `P128` Relative Comparator, `P129` Pressure Witness (`b`), `P130` Starvation Witness (`d`), `P148` Exact Agreement Inference (`A`), `P165` Bidirectional Servo (`G` + `@G0`) | How structure reads itself and corrects itself: level, headroom, comparison, refusal, shortfall, qualitative deduction, and closed-loop target seeking. |
| **Seams & Modularity (4)** | `P174` Ordered Port Publication (`O`), `P177` Read-Only Remote Observer (`C m.l`), `P178` One-Taker Handoff, `P184` Word Socket (`K m.l`) | The entire multi-machine interface: expose lanes, read without taking, transfer with exclusive ownership, and pass control words across boundaries. |

---

### 1.2 Complete Categorized List of All 196 Primitives (`P001`–`P196`)

Every primitive from `P001` to `P196` appears once below, grouped into three practical tiers: **Tier 1 (Core Workhorses — 36)**, **Tier 2 (Mid-Tier / Reusable Domain Idioms — 123)**, and **Tier 3 (Long-Tail, Diagnostic & Spec-Boundary Witnesses — 37)**.

#### Tier 1 — Core Workhorses (36)
- **Stock & Boundaries:** `P001` Discrete Object, `P002` Bounded Container (Reservoir), `P003` Outside (Boundless Exterior), `P004` Inlet (Source), `P005` Sink (Drain), `P008` Two-Faced Site (Binding / Pinned Joint), `P016` Packet Conversion (Toll / Bundler).
- **Topology & Direction:** `P023` Conduit (Direct Passage), `P024` Ordered Path (Path Horizon), `P028` Corner (Off-Order Turn), `P029` Junction (Multi-Option Pivot / T-Junction), `P033` Fork (Fair Split / Fan-Out), `P034` Merge (Funnel / Fan-In), `P036` Loop (Ring / Closed Circulation), `P047` Lever (Reversible Conduit).
- **Control, Switching & Memory:** `P059` Switch (1-to-2 Demultiplexer / Selector), `P062` Priority Dispatch (Primary-Before-Secondary Outlet), `P072` Valve (Certain Gate), `P073` Permissive Probe (Optimistic / Default-Open Gate), `P075` Inhibitor Gate (Occupancy Suppression), `P094` Set-Latch (One-Shot Permanent Recruitment), `P096` Memory Bit (SR-Latch / Bistable State).
- **Time:** `P103` Delay Line (Shift Register), `P105` Toggle (Flip-Flop / 1-Bit Clock), `P106` Countdown (Fuse / One-Shot Timer).
- **Observation, Inference & Feedback:** `P126` Gauge (Threshold Comparator), `P127` Margin (Room Gauge), `P128` Relative Comparator (Inventory Ordering), `P129` Pressure Witness (Target Refusal Read), `P130` Starvation Witness (Shortfall / Debt Meter), `P148` Exact Agreement Inference (Transitive Join), `P165` Bidirectional Servo (Goal Hand / Restoring Equilibrium).
- **Ports & Seams:** `P174` Ordered Port Publication, `P177` Read-Only Remote Observer (Non-Taking Proxy), `P178` One-Taker Handoff (Conserved Cross-Seam Transfer), `P184` Word Socket (Read-Only Control Seam).

#### Tier 2 — Mid-Tier / Reusable Domain & Behavioral Idioms (123)
*(Patterns you actively reach for when modeling rooms, reservoirs, workflows, economies, controllers, biological/social processes, or multi-actor systems.)*

- **Objects, Capacity & Flow Accounting (13):** `P006` Leak (Background Bleed), `P007` Composite Object (Pinned Multi-Aspect Bundle), `P009` Collection (Pinned Aggregate Bag), `P010` Conditional Collection (Filtered Accumulator), `P011` Slot Binding (Claim-and-Lock Assignment), `P012` Capacity Reservation, `P013` Wall (Refused Offer), `P014` Buffer (Staging / Vacancy Buffer), `P015` Pinch Point (Bottleneck / Choke), `P018` Carry Stage (Radix Rollover Rung), `P019` Steady State (Rate Matching), `P020` Bidirectional Exchange, `P021` Annihilation (Mutual Cancellation).
- **Paths, Cycles, Crossings & Joints (16):** `P025` Waypoint Path (Multi-Horizon Route), `P026` Serial Dependency (Unbypassed Chain), `P027` Prerequisite Sequence, `P030` Hub (Star Distributor), `P031` Dead End, `P032` Trap (Point of No Return), `P035` Diamond (Reconverging Choice), `P037` Bounded Loop (Repeat-Until Exit), `P038` Holding Pattern, `P039` Deadlock (Full-Cycle Stall), `P040` Bypass (Detour Recruitment), `P041` Bridge (Narrow Reversible Crossing), `P043` Articulated Joint (Hinged Dual-Chain Coupling), `P044` Shared-Site Overlap (Intersecting Pathways), `P045` Turn-Taking Crossing (Separated Overlap), `P046` Rebound (Pressure Bounce).
- **Direction, Equilibration & Asymmetry (7):** `P051` Check Valve (One-Way Guard), `P052` Shuttle (Pendulum / Reciprocator), `P053` Mirror (Opposed-Orientation Seam), `P054` Balance (Leveller / Differential Equalizer), `P055` Deadband Balance (Hysteresis Equalizer), `P056` Polarizer (Anti-Equalizer / Diverger), `P058` Ratchet (Pawl-Locked Stepwise Climb).
- **Routing, Arbitration & Commitment (11):** `P060` Multiplexer Switch (2-to-1 Selector), `P061` Crossbar Swap Switch (2×2 Router), `P063` Reserve Supply (Fallback Inlet), `P064` Priority Arbiter (Preemptive Merge), `P065` Contention (Shared-Bottleneck Congestion), `P066` Mutual Exclusion (Mutex Permit), `P067` Mutual Inhibition (Winner-Take-All), `P068` First-Mover Capture (Exclusive Prize Race), `P069` Rendezvous (Synchronization Barrier), `P070` Open Decision (Unsettled Choice Hold), `P071` Decision Commit (Sticky Commitment).
- **Logic, Admission & Pressure Protection (14):** `P074` Certain-vs-Possible Fork (Benefit of the Doubt), `P076` Inverter (Absence-to-Presence Complement), `P077` AND-Gate (Conjunctive Interlock / Veto), `P078` OR-Gate (Parallel Redundant Admission), `P079` Window-Gate (Bandpass Valve), `P080` Quorum Gate (Threshold-Count Enable), `P081` Amplifier (Low-Power Wide Gate), `P082` Flush (Commanded Emptying), `P083` Backpressure Stop (Self-Halting Refusal), `P084` Scarcity Throttle (Proactive Headroom Gate), `P085` Low-Water Cutoff (Reserve Floor), `P086` Spillway (Overflow Weir), `P087` Relief Valve (Pressure-Gated Release), `P088` Rupture (Weak-Link Fracture).
- **Thresholds, Hysteresis & Triggers (8):** `P089` Threshold Cliff (Exact Regime Change), `P090` Hysteresis Band (Schmitt Trigger), `P092` Edge-Selective Gate (Directional-Band Switch), `P095` Trip-Wire (Passage-Triggered Alarm), `P097` Peak-Hold (High-Water Ratchet), `P098` Pulse-Triggered Release (Decoupled Trigger), `P099` Load-Adding Trigger (*Last Straw* Atom), `P100` Restraint-Opening Trigger (*Spark* Atom).
- **Timers, Clocks & Pulse Dynamics (10):** `P101` Dwell (Settled Stay), `P102` Wait Timer (Unmet-Run Meter), `P104` Monostable Pulse (Single-Tick Flash), `P107` Pulse Divider (Prescaler), `P108` Accumulator (Discrete Pulse Counter), `P109` Timeout (Unmet-Target Escalator), `P110` Watchdog (Dead-Man's Switch / Heartbeat Timeout), `P111` Refractory Period (Cooldown Gate), `P112` Relaxation Oscillator (Sawtooth Clock), `P113` Leaky Integrator (Subthreshold Bleed & Spike).
- **Permits, Catalysis, Growth & Resource Dynamics (12):** `P114` Reusable Permit (Static Catalyst), `P115` Consumed Enable (One-Shot Permit), `P116` Catalyst Loop (Turnover Enzyme Cycle), `P117` Fee Turnstile (1-for-1 Spend-to-Pass), `P118` Token Bucket (Burst-Capped Rate Limiter), `P119` Empty-Triggered Refill, `P120` Snowball (Autocatalysis / Self-Amplifying Growth), `P121` Tipping Point (Unstable Equilibrium), `P122` Contagion Step (Contact-Gated Conversion), `P123` Consumer-Harvest Step (Metabolic Feeding), `P124` Cascade (Departure-Driven Run / Reserve Panic), `P125` Depletion Exhaustion (Finite-Resource Burnout).
- **Perspective, Mapping, Uncertainty & Signed Flow (10):** `P132` Option-Point Sensor (Opportunity vs. Affordability), `P134` Dual Perspective (Two Observers, One Reality), `P142` Word-to-Route Mapping (3-Way Classifier), `P143` Cross-Seam Shadow Map (Isomorphic State Mirror), `P144` Open Hypothesis (Complete Uncertainty `?`), `P147` Absent-Peer Unknown (`?`), `P154` Contradiction Detector (Exhausted Support `!`), `P194` Momentum, `P195` Flow Sensor, `P196` Flow Integrator (Passage Odometer).
- **Goals, Conformance & Regulation (12):** `P156` Passive Conformance Monitor, `P157` Tolerance Acceptance (Banded Conformance), `P160` Conformance Gate (Norm-Compliant Admission), `P161` Non-Conformance Diverter (Conform vs. Deviate Split), `P162` Avoidance Goal (Repeller / Safety Boundary), `P163` One-Sided Refill Correction, `P164` Surplus Vent (One-Sided Drain / Homeostat), `P166` Route-Seeking Goal (Path-Guided Stepper), `P167` Regulated Pipeline (Downstream-Goal Coupling), `P168` Option-Preserving Goal (Keep-Exits-Alive), `P169` Goal Conflict (Incompatible Objectives), `P173` Accumulated Shortfall (Cumulative-Stress Trip).
- **Multi-Machine Seams & Protocols (10):** `P175` Encapsulation (Port Projection), `P176` Mixed Publication, `P179` Contested-Seam Refusal (Exclusive Claim Guard), `P180` Coexisting Reader & Taker, `P181` Owner-Split Hub (Legal 1-to-2 Material Port), `P182` Bidirectional Port Seam (Mutual Cross-Seam Exchange), `P185` Signal Broadcast (1-to-Many Read Fan-Out), `P186` Snapshot Relay (1-Tick Signal Hop), `P187` Echo (Self-Observation Round Trip), `P188` Request–Grant Handshake (Lockstep Control Seam).

*(Note: 13 + 16 + 7 + 11 + 14 + 8 + 10 + 12 + 10 + 12 + 10 = 123 entries in Tier 2.)*

#### Tier 3 — Long-Tail, Diagnostic, Edge-Case & Spec-Boundary Witnesses (37)
*(Rarely used as everyday building blocks; valuable as semantic unit tests, edge-case proofs, epistemic calibration tools, or degenerate-equivalence seeds.)*

- **Accounting & Orientation Subtleties (7):** `P017` Unspendable Remainder (Residue), `P022` Vacancy Propagation, `P042` Face-Flip Joint (Half-Twist Crossing), `P048` Counter-Oriented Use (Opposed-Definition Lane), `P049` Opposed Follower (Inverted Direction), `P050` Ganged Reversal, `P057` Opposed Tug (Bidirectional Pull).
- **Continuity & Approach-Edge Subtleties (2):** `P091` Approach-Edge Memory (Rising vs. Falling Read), `P093` Sampled Jump (Leap).
- **Observational & Path-Read Edge Cases (9):** `P131` Simultaneous Debt and Pressure, `P133` Shifted Perspective (Dual Anchor Read), `P135` Overlapping Bands (Shared-Zone Ambiguity), `P136` Scope Exclusion, `P137` Mixed-Side Ambiguity, `P138` Cyclic-Order Refusal, `P139` Observation Fanout, `P140` Complementary Readout, `P141` Lane-Order Mapping (Permutation Transducer).
- **Epistemic Support & Join Mechanics (8):** `P145` Restricted Support (Partial Constraint), `P146` Undetermined Edge, `P149` Dynamic Inference Against a Moving Sample, `P150` Landmark-Order Deduction (Relative Calibration), `P151` Repeated Reference Binding, `P152` Multi-Join Cascade (Shared-Role Propagation), `P153` Coarse-Detection Agreement, `P155` Nonconforming Relation Witness.
- **Goal-Ledger Edge Cases (5):** `P158` Latent Conformance (Undecided Satisfaction `?`), `P159` Ruled-Out Nonconformance Without Heading, `P170` Gap Threshold (Graded Discrepancy), `P171` Meta-Goal (Completion Watcher), `P172` Streak Reset.
- **Seam Refusals & Degeneracy Seeds (6):** `P183` Cell Alias Overlap, `P189` Seamed Coarse Goal (Metric-to-Word Coarsening), `P190` Lane-Kind Mismatch, `P191` Dangling Material Reference, `P192` Cylinder vs. Möbius Sibling Pair (Topological Degeneracy Seed), `P193` Open-Hold vs. Settled-Stay Sibling Pair (Epistemic Degeneracy Seed).

*(Count check: 7 + 2 + 9 + 8 + 5 + 6 = 37 entries in Tier 3. Total across all three tiers: `36 + 123 + 37 = 196`.)*

---

## 2. Composition & Slot-and-Slot-Filling: Honest Mechanical Reality

The honest answer is: **`VESSEL-3` composition is half genuine mechanical slot-and-plug, half deliberate architectural engineering.** It is *not* effortless LEGO where arbitrary pieces snap together blindly, nor is it forced hand-waving. It has real mechanical joints where the physics allows them—and real friction precisely where conservation and ownership forbid naive gluing.

### 2.1 Where Slot-and-Slot-Filling Is Genuine & Effortless

1. **Control-word sockets (`O L_i` / `O G_i` → `K ?`):**
   This is the cleanest mechanical fit in `VESSEL-3`. Any structure exposing a qualitative word (`Gauge`, `Margin`, `Pressure Witness`, `Watchdog`, `Decision`, `Conformance Monitor`) plugs straight into any formal `K ?` admission or steering socket (`Valve`, `Switch`, `Lever`, `Corner`, `Flush`) via `VesselStitch`. Fan-out is free (`P185`), orientation flips automatically across `M -` (`P053`), and nothing inside the receiver needs rewriting.
2. **1-to-1 material handoffs (`O c_i` → `C ?`):**
   Linear chains (`Inlet → Buffer → Packet Conversion → Carry Stage → Sink`) snap cleanly through single-taker proxy cells (`P178`), settling on the **same tick** with strict conservation.
3. **Read-only observers (`O c_i` → non-taking `C m.lane`):**
   Attaching any number of `Gauge`, `Margin`, `Shadow Map`, or `Passive Conformance` machines onto an exported cell is completely frictionless and zero-interference (`P177`, `P180`).
4. **Co-located facet bundles (`J a b` inside one machine):**
   Pinning independent cells together into a `Composite Object` (`P007`) or `Collection` (`P009`) immediately adds a whole-object occupancy read (`p`) without modifying any cell's pipes.

### 2.2 Where Composition Needs Deliberate Glue, Rewiring, or Fusing

1. **Multi-consumer material junctions break naive snapping (the One-Taker Law):**
   As `composition_guide.md` §3.3 proves, you **cannot** snap two `Corner`s onto one `Stem`—the second taker of `M0.c1` is structurally refused (`P179`). Building a T-junction out of two corners *forces* you to either insert an owner-side **arbiter (`P181` Owner-Split Hub)** that creates two staging cells, or **fuse** both corners into one machine sharing a single local pivot and rotor. Physics itself creates a new component that wasn't in either input part.
2. **Shape fit does not guarantee semantic fit (the polarity trap):**
   `VesselStitch` checks cell-vs-word lane kinds, not what `-` means. A `Gauge` (`P126`) emits `-` for *"below mark"*, while a `Corner` (`P028`) or `Lever` (`P047`) reads `-` as *"reverse / turn around"*. Plugging a gauge raw into a corner's steering socket produces unintended reversal unless you interpose a gate (`?K0:+`) or invert polarity (`@!K0`).
3. **Seam timing and goal coarsening force boundary choices:**
   A word crossing a socket to a *pipe* costs zero extra ticks, but a word crossing a socket to a *Goal* (`P189`) loses its integer gap magnitude (`g` coarsens to binary `0`/`1`) and adds 1 tick per relay hop (`P186`). If a downstream servo needs exact numeric tracking (`P143`), you *must* export the cell (`O c1`) via proxy rather than a word.
4. **Tight interlocks and shared sites require fusing, not seaming:**
   You cannot pin (`J`) a cell in `M0` to a cell in `M1`, and `VESSEL-3` has no general cross-machine multi-pipe atomic transaction. Paired spend-to-pass mechanisms (`P021` Annihilation, `P069` Rendezvous, `P117` Fee Turnstile, `P118` Token Bucket) work cleanly *inside* one fused machine, or require an explicit multi-tick `Request–Grant Handshake` (`P188`) across a seam.
5. **Demo blocks vs. composable templates:**
   Most of the 210 blocks in `primitives_library.md` include built-in test drivers (`C *` inlets or finite countdowns) so they run standalone and read clearly blind. When actually composing them into larger structures, you strip those test drivers and expose `K ?` / `C ?` slots (or fuse the core lines directly into one `M`).

**Bottom line on slot-filling:** Control signals and linear material pipelines genuinely **snap together**; shared-site multi-way junctions, cross-unit interlocks, and composite artifacts are **deliberately assembled**—closer to mechanical engineering (where shafts, gears, and clutches need matching ratios and housings) than loose bags of parts or frictionless software function calls.

---

## 3. Information Flow vs. Collected Object

**Both modes exist—and `VESSEL-3` draws a crisp physical distinction between them.** Even better, it reveals how the two are two phases of the exact same thing.

### Mode A — Active Information & Material Flow (Running Process)
Primitives stay coupled as a live causal loop where material (`C m.lane`) and qualitative signs (`K m.lane`, `L`, `G`) continuously move tick-by-tick to sustain behavior.
- **Concrete examples:**
  - **`P167` Regulated Pipeline:** Stock flows forward `0 → 1 → 2` while goal error `G0` flows *backward* to throttle intake (`?G0:+`) and steer delivery (`@G0`). Freeze the information flow and regulation dies.
  - **`P188` Request–Grant Handshake / Canal Lock:** Machine 0 publishes a request cue (`O L0`), Machine 1 gathers it (`K 0.0`), verifies clearance, and sends back a grant word (`K 1.0`) that physically opens Machine 0's gate. Information actively travels in a round trip.
  - **`P110` Watchdog & `P143` Shadow Map:** Heartbeats or live leader levels stream continuously across a seam; the moment the stream stops, the downstream state changes (alarm trips or follower stops tracking).

### Mode B — Collected Object (Bound Gestalt / Quiescent Structure)
Primitives are bound into one identifiable entity (via pins `J`, shared cells, or a single published port `O`) where the meaning lives in **co-present constraints and latent affordances**, with *zero* active flow required at rest.
- **Concrete examples:**
  - **`P007` Composite Object & `P009` Collection:** Three cells pinned via `J 0 1`, `J 1 2` have **no pipes between them**. Nothing flows from facet 0 to facet 1. They are simply collected into one unified site whose whole-object total `p0` and separate facets `n0, n1, n2` coexist as one object.
  - **`P148`–`P155` Agreement Networks:** Open landmarks linked by `A` joins settle via timeless local arc consistency inside one judgement pass—a coherent relational structure, not a temporal pipeline.
  - **An artifact at rest (a closed room, an empty bucket, a locked safe):** Once assembled, nothing is moving inside it. Its identity is a collected bundle of quiescent capacities, gates, locks, and open ports.

### The Deep Unification: An Object Is Frozen Potential Flow
What makes `VESSEL-3` conceptually clean is that Mode A and Mode B are **not** separate ontologies. A collected object (Mode B) is literally a **quiescent machine with exposed affordance ports (`O`, `K ?`, `C ?`)**—i.e., *potential flows waiting for an interaction*. The moment an external world pours into the bucket, knocks on the room's door, or drains the pool, the collected object wakes up into Mode A active flow. Objects and processes live in the exact same grammar.

---

## 4. Combining Primitives Into New Concepts & Nouns

**Yes—we can combine 3–6 primitives to spark distinct higher-level concepts and concrete nouns** in another LLM (or human reader) at a given resolution, *provided* we target what `VESSEL-3` actually encodes: **functional affordances, conservation laws, boundaries, and interaction dynamics**.

The mechanism works like progressive structural disambiguation: start with a broad root primitive, then stack the minimal distinguishing mechanisms until rival nouns are ruled out.

### 4.1 Specializing `Bounded Container` (`P002`) → `Bucket`, `Room`, and `Swimming Pool`

Start with bare **`P002` Bounded Container** (`C N n`, readable occupancy `n` and headroom `m`). At that coarsest resolution, it is any finite holder—cup, box, bucket, room, warehouse, or pool. Now stack distinguishing primitives:

#### A. `Container` → **`Bucket`** *(small, portable, open-topped, rim-overflowing, tip-to-dump carrier)*
1. **Root:** `P002` Bounded Container (small/medium finite capacity, e.g., `C 6 0`, holding fungible contents).
2. **+ Open-top intake & Spillway (`P004` + `P086`):** Accepts inflow freely from outside, and once full (`m = 0`), excess immediately overflows over the rim (`P086` Spillway) rather than building pressurized backflow.
3. **+ No passive bottom drain, but Commanded Flush (`P082`):** Holds contents indefinitely at rest (no `P005`/`P006` bottom drain), *except* a single external tip/pour signal (`K ?`) opens a wide fast dump (`P082` Flush) emptying the vessel in 1–2 ticks.
4. **+ Portable location facet (`P007` Composite Object + `P001`/`P023`):** Pinned alongside a discrete carrier-position token so the container's *contents* are coupled to a movable location (carried from A to B).
- **Why it clicks at medium resolution:** *Finite hold + open rim spill + no bottom leak + sudden commanded dump + portable* sharply rules out rooms, pools, pipes, and sealed tanks—it sparks **bucket / pail / pitcher**.

#### B. `Container` → **`Room`** *(fixed enclosure, discrete occupants, narrow reversible doorway, stateful open/locked door)*
1. **Root:** `P002` Bounded Container (moderate finite capacity, e.g., `C 6 0`, holding discrete units).
2. **+ Narrow Reversible Doorway (`P041` Bridge + `P024` Path Horizon):** Instead of a wide open top, entry and exit share a **width-1 reversible threshold** (`P041`) between outside/corridor and interior—occupants can both enter *and* leave across the same narrow boundary (`L @door`).
3. **+ Persistent Door / Lock State (`P096` Memory Bit + `P072` Valve):** A conserved open/closed latch gates the doorway. When shut/locked, arriving offers hit a `P013` Wall (`b > 0`) rather than overflowing.
4. **+ Fixed topological site (embedded on `P029` Junction / corridor):** Immobile—does not relocate; connects adjacent spaces.
5. *(Optional refinement for "Private Room / Bathroom": `P075` Inhibitor / `P011` Slot Binding where an occupant inside flips the door latch shut while present.)*
- **Why it clicks at medium resolution:** *Fixed bounded interior + narrow width-1 reversible threshold + stateful latch/lock + refusal when shut or full* unmistakably sparks **room / cabin / chamber**.

#### C. `Container` → **`Swimming Pool`** *(large fixed open basin with self-maintained water level + separate discrete swimmers gated on water presence)*
1. **Root (`P007` Composite Object — two co-located, pinned facets at one fixed site):**
   - **Facet 1 — Water Basin (`P002` large cap, e.g., `C 20 18`):**
     - `P006` Leak (continuous slow evaporation/splash loss),
     - `P163` One-Sided Refill Correction (makeup supply restoring water to target level `18`),
     - `P086` Spillway (skimmer/overflow drain capping excess at `20`),
     - `P082` Flush (rare maintenance drain on external command `K ?`),
     - *(optional)* `P019`/`P195` Steady-State circulation loop with `f > 0` while water level stays constant (filter pump!).
   - **Facet 2 — Swimmer Space (`P002` cap `6`, reversible `P041` entry/exit):**
     - Discrete occupants enter and leave *independently* of the water stock,
     - **Gated on water readiness (`P072` Valve / `P114` Reusable Permit on `L_water:+`):** swimmers only enter while the basin is filled; draining the water shuts/clears swimmer access.
- **Why it clicks at medium resolution:** *Large fixed open water-holding basin with evaporation + level regulation + skimmer overflow + steady filtration + separate discrete visitors who enter/exit only while water is present* snaps straight to **swimming pool**! (Even better, small surgical tweaks move smoothly to neighboring nouns: drop circulation and shrink swimmer cap to `1` → **bathtub**; drop artificial refill/filter and couple water to intermittent exterior supply → **pond**.)

---

### 4.2 Two Additional Higher-Level Concepts / Nouns Emerging From Combinations

#### Example 1: **`Bank Account`** (and its one-primitive mutations to **`Credit Line`** and **`Escrow`**)
- `P002` Bounded Container (balance) + `P085` Low-Water Cutoff (zero-overdraft floor) + `P188` Request–Grant Handshake (authorization/PIN before withdrawal) + `P117` Fee Turnstile (per-withdrawal fee) + `P196` Flow Integrator (cumulative transaction ledger independent of current balance).
- **Mutate 1 primitive:** Replace `P085` floor with `P130` Starvation/Debt Witness + `P173` Accumulated Shortfall → **Credit Line / Overdraft Account**.
- **Mutate 1 primitive:** Place a `P069` Rendezvous barrier between two parties' `P178` One-Taker Handoffs → **Escrow**.

#### Example 2: **`Elevator`** (or **`Traffic Intersection`**)
- **`Elevator`:** `P025` Waypoint Path (vertical shaft of floors `0–1–2–3` with `L @k` floor milestones) + `P002` Cabin Container (finite passenger capacity) + `P166` Route-Seeking Goal (`@G0` stepping the cabin toward a requested floor) + `P075`/`P077` Safety Interlock (passengers enter/exit *only* when cabin flow `P195` `f = 0` at a floor; cabin moves *only* when door valve `P072` is closed).
- **`Traffic Intersection`:** `P045` Turn-Taking Crossing (two orthogonal streams pinned at one shared square without mixing) + `P105`/`P111` Toggle + Refractory clearance interval (red/green/all-red phase) + `P014` Buffers (approach queues) + `P129` Pressure Witnesses (congestion sensors feeding `P062` adaptive priority).

---

### 4.3 Honest Audit: Missing Ingredients for Higher-Level Nouns

Combining `VESSEL-3` primitives gets surprisingly far for **functional and systemic nouns**, but five genuine gaps show up the moment you try to encode everyday physical objects at higher resolution:

1. **No native dynamic containment (moving a container *with* its contents):**
   In `VESSEL-3`, cells sit at fixed indices with fixed pipes (`P a-b`). You can simulate "carrying a full bucket from A to B" via pinned location tokens or gated transfer pipes, or by mutating topology via `VesselEdits`, but there is no native *"container cell itself moves as a unit carrying whatever is inside it."*
2. **No sensory / material qualia (substance, temperature, shape, texture):**
   `VESSEL-3` captures *what a thing does*, not *what it looks or feels like*. A swimming pool and a heated dipping vat have nearly identical fluid mechanics; they only separate when you add their characteristic *interaction partner* (swimmers vs. parts being dipped). Material strength/fragility can only be hinted indirectly via `P088` Rupture thresholds.
3. **Weak absolute scale anchoring:**
   Small integer capacities (`C 4`, `C 8`, `C 20`) do not automatically scream *teaspoon vs. bucket vs. swimming pool*. Scale becomes unmistakable mainly through **relative ratio couplings** (`P016` `k:1` — e.g., many bucketloads per pool) or **discrete vs. continuous rate separation**.
4. **No hierarchical instantiation / nested sub-machines:**
   `VESSEL-3` is currently a flat list of `M` blocks (`composition_guide.md` Table 1.1). Composing a "House" out of 4 "Rooms", 1 "Swimming Pool", and 2 "Buckets" requires flattening and renumbering cells by hand rather than instantiating reusable sub-machines with formal ports.
5. **Fungible stock inside any single cell:**
   All units inside one `C` cell are identical integers. Modeling a room that holds *people, chairs, and a bucket simultaneously* requires parallel pinned cells (`J`)—one cell per kind. That works cleanly for a fixed set of roles (like water + swimmers in a swimming pool), but breaks down for open-ended heterogeneous containment ("a drawer holding arbitrary objects").

**Overall take:** If your goal is to **spark the same functional concept in another LLM at a chosen resolution**, the ~36 core primitives plus ~120 mid-tier idioms are already remarkably expressive—often 3 to 5 stacked affordances are enough to snap an abstract `Container` cleanly into `Bucket`, `Room`, `Swimming Pool`, `Bank Account`, or `Elevator`. The two upgrades that would unlock the biggest leap in noun-level composition next are **(1) reusable/nested sub-machine instantiation** (so a composed `Door` or `Room` becomes a single callable brick) and **(2) a clean pattern/convention for mobile containment** (carrying a bounded store across a path).
