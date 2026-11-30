# Master Catalog of Atomic Structural Primitives (`VESSEL-3`)

*Synthesized on 30 November 2026 from three independent catalogs generated in parallel by Claude (101 entries), Codex (104 entries), and Antigravity (140 entries) — **345 raw verified entries** deduplicated into **193 canonical atomic primitives** across **13 families**.*

> **Purpose & Scope:** This is the canonical, **encoding-free** specification of fundamental, irreducible physical and epistemic building blocks that are expressible in current `VESSEL-3` (without future trolley perspectives or carrier-free decision-space transitions). Every entry below was backed by at least one `VesselVerifier`-passing (`check: true`) prototype in the source catalogs, stripped of code here so the catalog serves both as a clean conceptual atlas and as a blind specification sheet for head-to-head encoding and composition work.
>
> **Curation & Invariant-Placement Rules (2026-11-30):**
> - **Invariant placement:** When encoding or refining any invariant-bearing primitive (e.g., reservations, turnstiles, conformance gates, mutexes, seams), explicitly state *where its guarantee lives* — **by construction** (invalid tuple excluded structurally), **at admission** (refused at boundary), or **pending** (admitted with visible owed deficit) — along with its inspection premises (initial state, mutation-route coverage, exclusivity).
> - **Structural completeness test:** An entry is minimal when withdrawing any participating relation opens a previously settled conclusion. Keep **unknown value (`?`)** strictly distinct from **missing structural role / still waiting**.
> - **Atomicity boundary:** Multi-part behavioral contrasts (e.g., 3-placement scarce-box, door stale-lock, two-actor shared pivot, *still vs. again*, *blocked vs. unauthorized-but-happened*) live in [`composition_guide.md`](composition_guide.md) (Addendum A.2), not here.

---

## Overview & Family Index

| # | Family | Range | Count | Focus |
|---|---|---|---:|---|
| 1 | Objects, Sites, Boundaries & Conservation | `P001`–`P022` | 22 | Indivisible units, containers, exteriors, bindings, collections, capacity, ratio conversion, cancellation |
| 2 | Paths, Sequence, Loops, Turns & Topology | `P023`–`P046` | 24 | Conduits, ordered routes, prerequisites, corners, junctions, forks, merges, loops, joints, crossings |
| 3 | Direction, Orientation, Reversal & Symmetry | `P047`–`P058` | 12 | Levers, counter-orientation, check valves, mirrors, equalizers, polarizers, ratchets |
| 4 | Switching, Routing, Priority & Arbitration | `P059`–`P071` | 13 | Demux/mux/crossbar switches, priority dispatch, reserve supply, mutex, mutual inhibition, rendezvous, decisions |
| 5 | Gates, Valves, Interlocks & Admission Control | `P072`–`P088` | 17 | Certain vs. permissive gates, inhibitors, AND/OR/window/quorum gates, relief valves, spillways, rupture |
| 6 | Thresholds, Hysteresis, Memory & Triggers | `P089`–`P100` | 12 | Threshold cliffs, hysteresis, approach edges, jumps, latches, tripwires, memory bits, *Last Straw* vs. *Spark* |
| 7 | Time, Clocks, Delays & Rhythm | `P101`–`P113` | 13 | Dwell, wait timers, delay lines, fuses, timeouts, watchdogs, cooldowns, oscillators, leaky integrators |
| 8 | Catalysis, Permits, Growth, Spread & Accounting | `P114`–`P125` | 12 | Reusable vs. spent permits, catalyst cycles, turnstiles, token buckets, snowball, contagion, cascade, depletion |
| 9 | Observation, Measurement, Perspective & Mapping | `P126`–`P143` | 18 | Gauges, margins, pressure/debt witnesses, option sensors, shifted & dual perspectives, overlaps, mappings |
| 10 | Epistemic Supports, Inference & Knowledge Boundaries | `P144`–`P155` | 12 | Open hypotheses, partial constraints, undetermined edges, agreement joins, cascades, contradictions |
| 11 | Goals, Conformance, Non-Conformance & Feedback | `P156`–`P173` | 18 | Passive & banded conformance, gates & diverters, avoidance, servos, conflicts, meta-goals, streak & stress ledgers |
| 12 | Ports, Seams, Ownership & Multi-Structure Coupling | `P174`–`P191` | 18 | Publication, encapsulation, remote observers, one-taker handoffs, contention guards, relays, echoes, handshakes |
| 13 | Degenerate Sibling Seeds | `P192`–`P193` | 2 | Minimal observationally equivalent pairs that split only under finer watch or internal probes |
| **Total** | | **`P001`–`P193`** | **193** | **All 345 raw entries mapped (0 omitted, 0 parameter-padded)** |

### Coverage Map of Core Conceptual Areas

| Core Concept Area | Canonical Primitives |
|---|---|
| **Objects** | `P001` Discrete Object, `P002` Bounded Container, `P003` Outside, `P007` Composite Object |
| **Binding** | `P008` Two-Faced Site (Binding), `P011` Slot Binding, `P151` Repeated Reference Binding, `P184` Word Socket |
| **Sequence** | `P026` Serial Dependency, `P027` Prerequisite Sequence, `P103` Delay Line, `P188` Request–Grant Handshake |
| **Loops** | `P036` Loop (Ring), `P037` Bounded Loop, `P038` Holding Pattern, `P039` Deadlock, `P112` Relaxation Oscillator, `P187` Echo |
| **Paths** | `P023` Conduit, `P024` Ordered Path, `P025` Waypoint Path, `P028` Corner, `P029` Junction, `P031` Dead End, `P035` Diamond, `P040` Bypass |
| **Switching** | `P047` Lever, `P059` Switch (1-to-2), `P060` Multiplexer (2-to-1), `P061` Crossbar Swap (2×2), `P096` Memory Bit |
| **Collections** | `P009` Collection (Pinned Bag), `P010` Conditional Collection, `P079` Quorum Gate |
| **Priority** | `P062` Priority Dispatch, `P063` Reserve Supply, `P064` Priority Arbiter |
| **Perspective** | `P053` Mirror, `P133` Shifted Perspective, `P134` Dual Perspective, `P175` Encapsulation |
| **Mapping** | `P016` Packet Conversion, `P141` Lane-Order Mapping, `P142` Word-to-Route Mapping, `P143` Cross-Seam Shadow Map |
| **Overlap** | `P044` Shared-Site Overlap, `P045` Turn-Taking Crossing, `P135` Overlapping Bands, `P183` Cell Alias Overlap |
| **Joints** | `P008` Two-Faced Site, `P042` Face-Flip Joint, `P043` Articulated Joint |
| **Ports** | `P174`–`P191` Full Ports, Seams & Ownership Suite |
| **Conforming / Not Conforming** | `P154` Contradiction, `P155` Nonconforming Relation Witness, `P156` Passive Conformance, `P157` Tolerance, `P158` Latent Conformance, `P159` Ruled-Out Nonconformance, `P160` Conformance Gate, `P161` Non-Conformance Diverter, `P162` Avoidance Goal |

*Provenance tags in brackets—e.g., `[Claude P1, Codex P3, Agy P121]`—record which source catalogs proposed the concept (3-way tags indicate independent unanimous convergence).*

---

## Family 1 — Objects, Sites, Boundaries & Conservation (`P001`–`P022`)

### P001 — Discrete Object
- **Essence:** One indivisible conserved unit at a bounded site; moving it never clones or splits it, so it occupies at most one place at a time.
- **Ports:** Occupiable sites; per-site presence reads.
- **Sources:** `[Claude P1, Codex P3, Agy P121]`

### P002 — Bounded Container (Reservoir)
- **Essence:** A finite-capacity site holding conserved stock whose remaining headroom is as real and readable as its contents.
- **Ports:** Material site (intake/drain or read-only proxy); level read; fullness/headroom read.
- **Sources:** `[Claude P2, Codex P1, Agy P1]`

### P003 — Outside (Boundless Exterior)
- **Essence:** An unbounded environment that supplies or absorbs without a finite count; its quantity is always unread (`?`), never zero.
- **Ports:** Any exterior pipe endpoint; explicit unavailable-count read.
- **Sources:** `[Claude P3, Codex P2, Codex P58]`

### P004 — Inlet (Source)
- **Essence:** A boundless supply steadily feeding a bounded intake site up to saturation.
- **Ports:** Buffered supply outlet; full-buffer signal.
- **Sources:** `[Claude P46, Agy P3]`

### P005 — Sink (Drain)
- **Essence:** A finite store exhausting its conserved stock into the boundless outside until empty.
- **Ports:** Intake to drain; empty-vessel signal.
- **Sources:** `[Agy P4]`

### P006 — Leak (Background Bleed)
- **Essence:** A slow passive drain continuously eroding stored stock unless an external feeder replenishes it.
- **Ports:** Leaky store; depletion read; headroom read.
- **Contrast:** Unlike `P005` Sink (full exhaustion), a leak models continuous background loss under ongoing operation.
- **Sources:** `[Claude P45, Codex P46, Agy P8]`

### P007 — Composite Object (Pinned Multi-Aspect Bundle)
- **Essence:** Multiple distinct attribute sites pinned together so individual facets remain separately addressable while acting as one unified whole.
- **Ports:** Individual facet sites; whole-object aggregate read; per-facet occupancy reads.
- **Sources:** `[Agy P122]`

### P008 — Two-Faced Site (Binding / Pinned Joint)
- **Essence:** Two distinct faces bound as one physical site so they share a combined site occupancy read without pooling their per-face stock or room.
- **Ports:** Forward and opposed faces; site-level combined read; per-face reads.
- **Sources:** `[Claude P5, Codex P11, Agy P20]`

### P009 — Collection (Pinned Aggregate Bag)
- **Essence:** Several discrete member sites bound into one aggregate so whole-collection cardinality is read as one total without losing per-slot membership.
- **Ports:** Individual member slots; collection-size threshold word.
- **Sources:** `[Claude P6, Agy P124]`

### P010 — Conditional Collection (Filtered Accumulator)
- **Essence:** A shared collecting store admitting only the guarded branch among several independent contribution routes.
- **Ports:** Multiple candidate inlets; admission guard; accumulated store.
- **Sources:** `[Codex P101]`

### P011 — Slot Binding (Claim-and-Lock Assignment)
- **Essence:** An arriving unit claims a capacity-1 binding slot whose occupancy locks out further claimants until an explicit external release signal unbinds it.
- **Ports:** Bound slot; bound/free status word; unbind/release control input.
- **Sources:** `[Agy P123]`

### P012 — Capacity Reservation
- **Essence:** A finite occupier withholds headroom in a bounded site from another incoming offer until it departs.
- **Ports:** Reserved site; approach backpressure read.
- **Sources:** `[Codex P12]`

### P013 — Wall (Refused Offer)
- **Essence:** A full receiving site refuses an affordable incoming offer, exposing the refusal directly as pressure rather than dropping material.
- **Ports:** Approach site; blocked passage pressure witness.
- **Contrast:** Unlike `P101` Dwell (no offer made), a wall actively refuses an attempted transfer.
- **Sources:** `[Claude P35, Codex P4, Agy P5]`

### P014 — Buffer (Staging / Vacancy Buffer)
- **Essence:** A bounded intermediate site decoupling inflow availability from downstream readiness by holding accepted stock.
- **Ports:** Inlet and outlet ends; staged occupancy/level read.
- **Sources:** `[Claude P34, Codex P7, Agy P7]`

### P015 — Pinch Point (Bottleneck / Choke)
- **Essence:** A narrow passage downstream of a wider one limits throughput, sustaining upstream refusal pressure while downstream remains capacity-starved.
- **Ports:** Upstream and downstream pools; throat width; upstream congestion and downstream shortfall witnesses.
- **Sources:** `[Claude P36, Codex P26, Agy P6]`

### P016 — Packet Conversion (Toll / Bundler)
- **Essence:** A conserved `k:1` ratio passage removes a fixed bundle from the source for every single unit delivered downstream.
- **Ports:** Fine source pool; coarse packet output; conversion ratio `k:1`.
- **Sources:** `[Claude P38, Codex P9, Agy P10]`

### P017 — Unspendable Remainder (Residue)
- **Essence:** Stock remaining below its outgoing packet cost stays physically present yet unable to afford any exit instead of being rounded away.
- **Ports:** Source stock read; affordable-exit count / width-debt read.
- **Sources:** `[Claude P39, Codex P10]`

### P018 — Carry Stage (Radix Rollover Rung)
- **Essence:** Fine units accumulate in a low-order site until a full bundle rolls over into one unit in the next higher-order site.
- **Ports:** Low-order digit site; high-order carry site; carry-occurred signal.
- **Sources:** `[Claude P40, Agy P60]`

### P019 — Steady State (Rate Matching)
- **Essence:** Competing continuous inflow and outflow widths hold a level steady when matched, or determine net accumulation versus drain when mismatched.
- **Ports:** Supply and demand ends; stored level read against steady mark.
- **Sources:** `[Claude P43, Codex P102]`

### P020 — Bidirectional Exchange
- **Essence:** Equal opposite transfers occur simultaneously between two sites so counts remain unchanged and exchange is visible only in flow.
- **Ports:** Two coupled sites; flow trace.
- **Sources:** `[Claude P42]`

### P021 — Annihilation (Mutual Cancellation)
- **Essence:** Two opposing kinds meet and cancel one-for-one until at least one kind is exhausted.
- **Ports:** The two opposing stock sites and their presence reads.
- **Sources:** `[Claude P50]`

### P022 — Vacancy Propagation
- **Essence:** Every transfer frees source headroom while consuming target headroom, propagating open capacity strictly opposite the motion of stock.
- **Ports:** Independent headroom reads on source and target sites.
- **Sources:** `[Codex P100]`

---

## Family 2 — Paths, Sequence, Loops, Turns & Topology (`P023`–`P046`)

### P023 — Conduit (Direct Passage)
- **Essence:** A directed, width-limited passage moving conserved units from one site to the next.
- **Ports:** Source and target endpoints; passage width; arrival witness.
- **Sources:** `[Claude P13, Codex P13, Agy P2]`

### P024 — Ordered Path (Path Horizon)
- **Essence:** A linear route on which an occupant is read as before, at, or after a milestone from order alone rather than a global coordinate.
- **Ports:** Path endpoints; milestone site; path-relative side word.
- **Sources:** `[Claude P14, Codex P53, Agy P40]`

### P025 — Waypoint Path (Multi-Horizon Route)
- **Essence:** A directed path carrying two ordered milestones, cleanly partitioning traversal into *before first*, *between waypoints*, and *past second*.
- **Ports:** First and second waypoint side words; entry and exit ends.
- **Sources:** `[Agy P127]`

### P026 — Serial Dependency (Unbypassed Chain)
- **Essence:** A downstream leg receives no usable stock until the preceding physical leg has delivered it through the intermediate site.
- **Ports:** Entry and exit terminals; intermediate staging site.
- **Sources:** `[Codex P14]`

### P027 — Prerequisite Sequence
- **Essence:** A second independent stage is structurally locked until an earlier stage has delivered enough—enforcing order by prerequisite rather than physical adjacency.
- **Ports:** Stage-1 completion read; stage-2 admission gate and output.
- **Contrast:** Unlike `P026` Serial Dependency, stage 2 moves separate material gated on stage 1's completion.
- **Sources:** `[Claude P15, Agy P125]`

### P028 — Corner (Off-Order Turn)
- **Essence:** Arriving at a pivot recruits a departure off the declared approach order; once turned, the approach order can no longer place the traveler (`?`).
- **Ports:** Pivot site; approach-order observer; pivot-local arrival trigger; departure use slot.
- **Sources:** `[Claude P16, Codex P15, Agy P11]`

### P029 — Junction (Multi-Option Pivot / T-Junction)
- **Essence:** An approach meets a pivot offering more than one live exit with room; its option count defines the junction and drops as branches fill.
- **Ports:** Pivot site; live-exit option count; two or more continuation branches.
- **Contrast:** Unlike `P033` Fork (alternation of a stream), a junction's essence is its observable multi-exit option count.
- **Sources:** `[Claude P17, Codex P16, Agy P14]`

### P030 — Hub (Star Distributor)
- **Essence:** A central bounded node distributing stock across three or more symmetric radial branches, exposing high branching degree (`> 2`).
- **Ports:** Central hub; radial branches; radial openness read.
- **Sources:** `[Agy P19]`

### P031 — Dead End
- **Essence:** A terminal site with no outgoing continuation; arrival leaves zero live exits.
- **Ports:** Terminal site; zero-exit option count read.
- **Contrast:** Unlike `P032` Trap (accumulating capture or interlocked closure), a dead end simply terminates a path.
- **Sources:** `[Claude P18, Codex P5]`

### P032 — Trap (Point of No Return)
- **Essence:** Entry is admitted while leaving is structurally absent or interlocked shut upon arrival, permanently capturing whatever enters.
- **Ports:** Capture site; captured-stock read; zero-exit / interlock witness.
- **Sources:** `[Claude P19, Codex P6, Agy P18]`

### P033 — Fork (Fair Split / Fan-Out)
- **Essence:** One stream divides across two exits via fair unit-by-unit alternation without duplicating material or needing an external clock.
- **Ports:** Shared stem; two branch exits; branch balance comparison.
- **Sources:** `[Claude P20, Codex P17, Codex P36, Agy P12, Agy P63]`

### P034 — Merge (Funnel / Fan-In)
- **Essence:** Two independent streams converge into one bounded receiver whose scarce room is arbitrated fairly between them.
- **Ports:** Two incoming feeders; shared collector; per-branch backpressure reads.
- **Sources:** `[Claude P21, Codex P18, Codex P37, Agy P13]`

### P035 — Diamond (Reconverging Choice)
- **Essence:** A fork into two parallel intermediate paths that immediately reconverge on one downstream site—local choice without global divergence.
- **Ports:** Entry stem; reconverged exit; intermediate branch availability.
- **Sources:** `[Agy P17]`

### P036 — Loop (Ring / Closed Circulation)
- **Essence:** A closed cycle returning conserved occupants repeatedly to their starting site without external supply or drain.
- **Ports:** Any tap/observe site on the cycle; periodic arrival pulse.
- **Sources:** `[Claude P22, Codex P21, Agy P9]`

### P037 — Bounded Loop (Repeat-Until Exit)
- **Essence:** A unit circulates around a loop body while an iteration counter stays below target, then breaks out to a post-loop exit once the bound is reached.
- **Ports:** Loop body; iteration counter; termination condition; post-loop exit.
- **Sources:** `[Agy P126]`

### P038 — Holding Pattern
- **Essence:** A unit waits by actively circling a closed loop until permission opens an exit from it, staying in motion rather than standing still.
- **Ports:** Permission word; circling loop; exit outlet.
- **Sources:** `[Claude P32]`

### P039 — Deadlock (Full-Cycle Stall)
- **Essence:** Every site on a closed cycle is saturated, so no unit can advance even though every passage is open.
- **Ports:** Cycle pressure witness.
- **Sources:** `[Claude P41]`

### P040 — Bypass (Detour Recruitment)
- **Essence:** Refusal pressure on a blocked primary route permanently recruits an alternate spare route around the obstruction to the downstream outlet.
- **Ports:** Source; obstructed primary leg; blockage pressure trigger; common bypass outlet.
- **Sources:** `[Claude P23, Codex P19, Codex P103, Agy P15]`

### P041 — Bridge (Narrow Reversible Crossing)
- **Essence:** A single capacity-1 shared bottleneck linking two domains, traversed in either direction under a steering word.
- **Ports:** Opposite banks; bridge occupancy witness; external steering word.
- **Sources:** `[Agy P16]`

### P042 — Face-Flip Joint (Half-Twist Crossing)
- **Essence:** Two pinned sites joined so traversal lands on the opposed face of the receiving site, inverting local polarity across the join.
- **Ports:** Entry face; opposed receiving face; combined site read vs. single-face read.
- **Sources:** `[Claude P26, Codex P22, Agy P34]`

### P043 — Articulated Joint (Hinged Dual-Chain Coupling)
- **Essence:** Two separate chains coupled at a pinned hinge whose combined hinge occupancy gates onward travel across both linked limbs simultaneously.
- **Ports:** Hinge faces; downstream limbs; combined hinge-load threshold.
- **Sources:** `[Agy P130]`

### P044 — Shared-Site Overlap (Intersecting Pathways)
- **Essence:** Two distinct directed routes intersect at one shared site whose occupancy belongs simultaneously to both pathways.
- **Ports:** Shared overlap site; post-overlap exits; overlap occupancy witness.
- **Sources:** `[Agy P128]`

### P045 — Turn-Taking Crossing (Separated Overlap)
- **Essence:** Two routes cross one pinned site on separate faces while taking turns, keeping their occupants from mixing.
- **Ports:** Pinned crossing site; combined occupancy read; two independent route ends.
- **Contrast:** Unlike `P044` Shared-Site Overlap (routes share one cell and mix fungible units), separate pinned faces plus turn-taking preserve stream identity.
- **Sources:** `[Claude P27]`

### P046 — Rebound (Pressure Bounce)
- **Essence:** A forward move refused at a blocked site recruits or flips a return route back toward the origin while suppressing repeated forward impact.
- **Ports:** Origin; bumper/blocked site; impact pressure trigger; heading word.
- **Sources:** `[Claude P33, Codex P20, Agy P33]`

---

## Family 3 — Direction, Orientation, Reversal & Symmetry (`P047`–`P058`)

### P047 — Lever (Reversible Conduit)
- **Essence:** One passage whose active direction (forward, stay, reverse) follows a three-valued steering word.
- **Ports:** Opposite passage ends; steering lever word.
- **Sources:** `[Claude P28, Agy P31]`

### P048 — Counter-Oriented Use (Opposed-Definition Lane)
- **Essence:** A passage defined in one orientation and used against it moves identically while recording negative signed flow, keeping definition and use distinct.
- **Ports:** Authored endpoints; signed flow column.
- **Sources:** `[Claude P31, Codex P23]`

### P049 — Opposed Follower (Inverted Direction)
- **Essence:** A passage steps strictly opposite to its supplied direction word.
- **Ports:** Direction publisher; reoriented passage endpoints.
- **Sources:** `[Codex P25]`

### P050 — Ganged Reversal
- **Essence:** One shared orientation word simultaneously reverses the uses of multiple distinct paths together.
- **Ports:** Shared direction control word; multiple coupled paths.
- **Sources:** `[Codex P24]`

### P051 — Check Valve (One-Way Guard)
- **Essence:** A passage permits forward leveling while structurally refusing backflow even when downstream stock exceeds upstream.
- **Ports:** Upstream and downstream sites; head comparison word.
- **Sources:** `[Claude P30, Codex P28, Agy P23]`

### P052 — Shuttle (Pendulum / Reciprocator)
- **Essence:** A conserved unit oscillates back and forth between two endpoints with fixed period as arrival at each end flips direction.
- **Ports:** Two shuttle endpoints; oscillating presence/direction word.
- **Sources:** `[Claude P75, Agy P35]`

### P053 — Mirror (Opposed-Orientation Seam)
- **Essence:** A receiver declared on the opposed orientation automatically reads a peer's published word with reversed polarity and approach edges.
- **Ports:** Forward-oriented publisher; opposed-orientation receiver socket.
- **Sources:** `[Claude P82, Codex P80, Agy P32]`

### P054 — Balance (Leveller / Differential Equalizer)
- **Essence:** A reversible passage stepping on the live comparison of its two ends transfers stock downhill until both equalize.
- **Ports:** Two coupled sites; live imbalance comparison word.
- **Sources:** `[Claude P78, Codex P90, Agy P36]`

### P055 — Deadband Balance (Hysteresis Equalizer)
- **Essence:** A differential equalizer with a resolution band halts adjustment once imbalance enters a tolerated dead zone without hunting.
- **Ports:** Two balanced sites; banded imbalance word.
- **Sources:** `[Agy P37]`

### P056 — Polarizer (Anti-Equalizer / Diverger)
- **Essence:** A passage stepping opposite to the comparison of its two ends amplifies any initial asymmetry by draining the smaller side into the larger.
- **Ports:** Two competing pools; polarity comparison word.
- **Sources:** `[Agy P38]`

### P057 — Opposed Tug (Bidirectional Pull)
- **Essence:** Two opposing drains pull from one shared pool at unequal widths, expressing net directional bias in the comparison of accumulated outcomes.
- **Ports:** Shared pool; competing sinks; net winner comparison word.
- **Sources:** `[Agy P39]`

### P058 — Ratchet (Pawl-Locked Stepwise Climb)
- **Essence:** An alternating drive advances a vessel monotonically upward on positive half-cycles while structurally preventing backward slip on negative half-cycles.
- **Ports:** Drive-phase clock; ratcheted progress store.
- **Sources:** `[Agy P116]`

---

## Family 4 — Switching, Routing, Priority & Arbitration (`P059`–`P071`)

### P059 — Switch (1-to-2 Demultiplexer / Selector)
- **Essence:** One control word routes an available source exclusively to either of two alternate exits while remaining idle on stay or unknown.
- **Ports:** Selector word; shared source; two exclusive output sites.
- **Sources:** `[Claude P29, Codex P34, Agy P62]`

### P060 — Multiplexer Switch (2-to-1 Selector)
- **Essence:** One control word selects which of two independent input sites is admitted into a single shared output channel.
- **Ports:** Selector word; two selectable inputs; one shared output.
- **Sources:** `[Agy P131]`

### P061 — Crossbar Swap Switch (2×2 Router)
- **Essence:** A 2-input, 2-output switch routes straight or swapped according to a mode word.
- **Ports:** Two inputs; two outputs; straight-vs-cross mode word.
- **Sources:** `[Agy P132]`

### P062 — Priority Dispatch (Primary-Before-Secondary Outlet)
- **Essence:** A source feeds a preferred primary outlet exclusively while it accepts or has headroom, dispatching to a secondary fallback only while the primary refuses or is full.
- **Ports:** Source; preferred primary outlet; fallback outlet; primary refusal/headroom read.
- **Sources:** `[Claude P24, Codex P35, Agy P74, Agy P133]`

### P063 — Reserve Supply (Fallback Inlet)
- **Essence:** A backup supply is drawn on only while the main supply is starved.
- **Ports:** Main supply; reserve supply; main shortfall witness.
- **Sources:** `[Claude P25]`

### P064 — Priority Arbiter (Preemptive Merge)
- **Essence:** Two feeders share one outlet where the secondary feeder is gated strictly on the primary feeder being empty, enforcing strict input priority.
- **Ports:** Primary feeder; secondary feeder; shared outlet; primary-busy word.
- **Sources:** `[Agy P65]`

### P065 — Contention (Shared-Bottleneck Congestion)
- **Essence:** Two active sources compete simultaneously for scarce room at one site, interleaving fairly while surfacing refusal pressure on both lines.
- **Ports:** Competing feeders; bottleneck receiver; per-branch refusal witnesses.
- **Sources:** `[Claude P37, Agy P68]`

### P066 — Mutual Exclusion (Mutex Permit)
- **Essence:** One conserved token is shared among competing stations; conservation alone guarantees that at most one holds it at a time.
- **Ports:** Central permit site; competing station occupancy reads.
- **Sources:** `[Claude P44, Agy P64]`

### P067 — Mutual Inhibition (Winner-Take-All)
- **Essence:** Two rival stores whose occupancy each blocks the other's intake lock in whichever side gains a head start.
- **Ports:** Rival stores; cross-inhibition status words.
- **Sources:** `[Claude P65, Codex P32, Agy P66]`

### P068 — First-Mover Capture (Exclusive Prize Race)
- **Essence:** Two competing exits draw from a single 1-unit prize; whichever acts first permanently denies the rival.
- **Ports:** Single-unit prize; rival claimant sites; winner comparison.
- **Sources:** `[Agy P67]`

### P069 — Rendezvous (Synchronization Barrier)
- **Essence:** Two independent arrivals wait for each other and advance together only when both are present.
- **Ports:** Two arrival sites; readiness words; synchronized outputs.
- **Sources:** `[Claude P60, Agy P69]`

### P070 — Open Decision (Unsettled Choice Hold)
- **Essence:** An unsettled open choice bound to a passage holds everything in place until settled, without needing a dummy second route to mean "not yet."
- **Ports:** Open choice word; guarded move endpoints.
- **Sources:** `[Claude P100, Agy P61]`

### P071 — Decision Commit (Sticky Commitment)
- **Essence:** A conserved decision token moves from pending into at most one committed outcome on external leaning, persisting as physical state after the leaning disappears.
- **Ports:** Leaning/bias word; committed outcome slots; committed verdict word.
- **Sources:** `[Claude P101, Codex P33, Agy P50]`

---

## Family 5 — Gates, Valves, Interlocks & Admission Control (`P072`–`P088`)

### P072 — Valve (Certain Gate)
- **Essence:** A passage admits flow strictly when its control word certainly permits it, remaining safely shut on undecided or absent input.
- **Ports:** Control word/socket; gated passage endpoints.
- **Sources:** `[Claude P52, Codex P27, Agy P21]`

### P073 — Permissive Probe (Optimistic / Default-Open Gate)
- **Essence:** A possible gate admits flow whenever permission has not been ruled out, running by default on unsettled input until explicitly forbidden.
- **Ports:** Open or inhibiting control word; gated passage endpoints.
- **Sources:** `[Codex P29, Agy P22]`

### P074 — Certain-vs-Possible Fork (Benefit of the Doubt)
- **Essence:** Two exits from one store are gated on the *same* open support—one certain, one possible—separating proof-requiring action from speculative action on uncertainty.
- **Ports:** Shared open word; cautious output; optimistic output.
- **Sources:** `[Claude P67, Agy P97]`

### P075 — Inhibitor Gate (Occupancy Suppression)
- **Essence:** A passage runs only while a separate control site remains empty, shutting immediately upon occupancy without spending the inhibitor.
- **Ports:** Inhibitor site; inhibitor status word; gated passage.
- **Sources:** `[Claude P62, Codex P31, Agy P24]`

### P076 — Inverter (Absence-to-Presence Complement)
- **Essence:** The output is present exactly when the input is absent.
- **Ports:** Input read; complemented output site.
- **Sources:** `[Claude P59]`

### P077 — AND-Gate (Conjunctive Interlock / Veto)
- **Essence:** A single passage requires multiple independent conditions to hold simultaneously, so any single dissent vetoes flow.
- **Ports:** Independent permission words; interlocked output.
- **Sources:** `[Claude P61, Codex P30, Agy P25]`

### P078 — OR-Gate (Parallel Redundant Admission)
- **Essence:** Two parallel passages between the same endpoints gated on distinct conditions admit flow whenever either condition holds.
- **Ports:** Alternative premise words; shared source and output.
- **Sources:** `[Agy P26]`

### P079 — Window-Gate (Bandpass Valve)
- **Essence:** A conduit stays open strictly while a sensed level lies inside a banded tolerance window, shutting on both underflow and overflow.
- **Ports:** Sensed control site; banded word; gated output.
- **Sources:** `[Agy P27]`

### P080 — Quorum Gate (Threshold-Count Enable)
- **Essence:** Release unlocks only once enough separate contributions have accumulated—counting voices/threshold rather than a single trigger.
- **Ports:** Contributor accumulator; quorum-met word; unlocked output.
- **Sources:** `[Claude P69, Codex P38, Agy P30]`

### P081 — Amplifier (Low-Power Wide Gate)
- **Essence:** A single small control unit gates a wide passage, giving a small control signal a large material effect.
- **Ports:** Small control site; wide gated output.
- **Sources:** `[Claude P66]`

### P082 — Flush (Commanded Emptying)
- **Essence:** An external signal opens a fast drain that empties a store on command and closes again when the signal drops.
- **Ports:** Flush signal; flushed store.
- **Sources:** `[Claude P51]`

### P083 — Backpressure Stop (Self-Halting Refusal)
- **Essence:** Refusal on a blocked passage gates off later attempts on that same passage rather than continuing to push against the wall.
- **Ports:** Passage refusal witness; self-gated passage.
- **Sources:** `[Codex P99]`

### P084 — Scarcity Throttle (Proactive Headroom Gate)
- **Essence:** A feeder gated on downstream remaining headroom pauses *before* saturation so target backpressure stays zero.
- **Ports:** Downstream headroom read; throttled intake.
- **Sources:** `[Agy P78]`

### P085 — Low-Water Cutoff (Reserve Floor)
- **Essence:** A drain flows only while source stock remains strictly above a protected minimum, preserving a standing reserve floor.
- **Ports:** Protected tank; floor-margin word; consumer outlet.
- **Sources:** `[Agy P29]`

### P086 — Spillway (Overflow Weir)
- **Essence:** Once a vessel rises above a crest or reaches full capacity, an overflow outlet activates (or recruits) to shed excess while preserving the basin below.
- **Ports:** Basin headroom/crest word; overflow outlet.
- **Contrast:** Triggered by *level/room*, unlike `P087` Relief Valve (revocable gate on *inflow refusal*) and `P088` Rupture (permanent structural break under *pressure*).
- **Sources:** `[Claude P47, Codex P8, Agy P28]`

### P087 — Relief Valve (Pressure-Gated Release)
- **Essence:** A revocable release runs strictly while inflow is being refused and shuts cleanly as soon as refusal stops, holding a store at its limit without breaking anything.
- **Ports:** Inflow refusal witness; revocable relief outlet.
- **Sources:** `[Claude P49]`

### P088 — Rupture (Weak-Link Fracture)
- **Essence:** Sustained pressure or overload permanently breaks a restraint open (or shuts the working line and recruits a fracture dump), letting the held load escape.
- **Ports:** Stress/pressure witness; working line; permanent fracture outlet.
- **Sources:** `[Claude P48, Agy P80]`

---

## Family 6 — Thresholds, Hysteresis, Memory & Triggers (`P089`–`P100`)

### P089 — Threshold Cliff (Exact Regime Change)
- **Essence:** Nothing happens until a level crosses a sharp zero-band mark, cleanly separating below, at, and above by a single unit.
- **Ports:** Monitored count; sharp threshold word.
- **Sources:** `[Claude P53, Agy P41]`

### P090 — Hysteresis Band (Schmitt Trigger)
- **Essence:** Inside a quiet band the read remembers which edge it entered by, so switching on and switching off occur at different levels.
- **Ports:** Monitored cycling store; banded hysteresis word.
- **Sources:** `[Claude P54, Codex P43, Agy P42]`

### P091 — Approach-Edge Memory (Rising vs. Falling Read)
- **Essence:** A banded landmark over a rising-then-falling level distinguishes the exact same numeric value during ascent (`-0`) versus descent (`+0`).
- **Ports:** Sweeping vessel; edge-tagged band word.
- **Sources:** `[Agy P45]`

### P092 — Edge-Selective Gate (Directional-Band Switch)
- **Essence:** At a mark, admission fires only when arriving from one edge (e.g., rising `-0`) and locks out when arriving from the opposite edge (`+0`).
- **Ports:** Edge-carrying band word; edge-gated output.
- **Sources:** `[Claude P55, Codex P44, Agy P48]`

### P093 — Sampled Jump (Leap)
- **Essence:** A transfer skips directly from below a mark to above it without being sampled at the mark, leaving skipped-crossing continuity evidence.
- **Ports:** Jumping word; verifier continuity-jump witness.
- **Sources:** `[Claude P76, Codex P45]`

### P094 — Set-Latch (One-Shot Permanent Recruitment)
- **Essence:** Once triggered by a transient pulse, a spare route is recruited permanently and remains active after the trigger disappears.
- **Ports:** Transient trigger word; permanently latched route.
- **Sources:** `[Claude P56, Codex P42, Agy P43]`

### P095 — Trip-Wire (Passage-Triggered Alarm)
- **Essence:** Passing a monitored milestone irreversibly moves a flag unit, recording the transient passage permanently as material.
- **Ports:** Monitored milestone/checkpoint; latched flag cell.
- **Sources:** `[Claude P57, Agy P49]`

### P096 — Memory Bit (SR-Latch / Bistable State)
- **Essence:** A conserved token held in two positions is switched by distinct set and reset signals and retains its state indefinitely after pulses vanish.
- **Ports:** Set and reset inputs; two state positions; stored polarity word.
- **Sources:** `[Claude P58, Codex P97, Agy P44]`

### P097 — Peak-Hold (High-Water Ratchet)
- **Essence:** A companion store ratchets upward whenever a fluctuating signal exceeds it, retaining the historical maximum without draining back.
- **Ports:** Live signal store; retained peak store; live-vs-peak comparison.
- **Sources:** `[Agy P47]`

### P098 — Pulse-Triggered Release (Decoupled Trigger)
- **Essence:** A transient signal opens a separate material passage without feeding trigger stock into the payload stream.
- **Ports:** Signal pulse word; decoupled payload passage.
- **Sources:** `[Codex P49]`

### P099 — Load-Adding Trigger (*Last Straw* Atom)
- **Essence:** A 1-unit event feeds directly into a near-limit load, pushing it past threshold to recruit a catastrophic release.
- **Ports:** Small load event; load-limit crossing; released stock.
- **Contrast:** Structurally distinct from `P100` *Spark* despite producing the exact same release event.
- **Sources:** `[Agy P111]`

### P100 — Restraint-Opening Trigger (*Spark* Atom)
- **Essence:** A 1-unit event flips a separate latch that opens a restraining valve on a full store—matching `P099`'s release without adding load.
- **Ports:** Small spark event; valve-open latch; released stock.
- **Sources:** `[Agy P112]`

---

## Family 7 — Time, Clocks, Delays & Rhythm (`P101`–`P113`)

### P101 — Dwell (Settled Stay)
- **Essence:** A settled stay word retains an occupant quietly in place without generating any refused offer or pressure.
- **Ports:** Stay-control word; held site.
- **Sources:** `[Codex P40]`

### P102 — Wait Timer (Unmet-Run Meter)
- **Essence:** Consecutive ticks spent waiting accumulate in a goal's run ledger, turning wait duration into a readable threshold word.
- **Ports:** Release control; unmet-wait goal; wait-exceeded word.
- **Sources:** `[Agy P51]`

### P103 — Delay Line (Shift Register)
- **Essence:** A serial capacity-1 chain introduces deterministic multi-tick transit delay between entry and exit (at most one unit every two ticks when packed).
- **Ports:** Entry and exit sites; arrival witness.
- **Sources:** `[Claude P70, Agy P59]`

### P104 — Monostable Pulse (Single-Tick Flash)
- **Essence:** A single token passing once through an active middle site into a sink produces an exact 1-tick active pulse.
- **Ports:** Pulse site; 1-tick pulse word.
- **Sources:** `[Agy P58]`

### P105 — Toggle (Flip-Flop / 1-Bit Clock)
- **Essence:** A single conserved unit alternates every tick between two sites, generating a steady 2-tick square-wave clock.
- **Ports:** Alternating clock parity word.
- **Sources:** `[Agy P46]`

### P106 — Countdown (Fuse / One-Shot Timer)
- **Essence:** A preloaded stock burns down steadily until empty, firing or recruiting a separate one-shot action upon depletion.
- **Ports:** Fuse charge (duration); zero-crossing word; fired payload.
- **Sources:** `[Claude P71, Codex P41, Agy P52]`

### P107 — Pulse Divider (Prescaler)
- **Essence:** A `k:1` packet pipe emits one downstream pulse every `k` incoming ticks before resetting.
- **Ports:** Input pulse stream; prescaled pulse output.
- **Sources:** `[Agy P55]`

### P108 — Accumulator (Discrete Pulse Counter)
- **Essence:** A non-leaking store integrates incoming pulses up to a target count mark.
- **Ports:** Accumulated total; target-reached word.
- **Sources:** `[Agy P53]`

### P109 — Timeout (Unmet-Target Escalator)
- **Essence:** If a wanted state remains unmet for `k` consecutive ticks, a fallback or escalation route runs.
- **Ports:** Primary wanted goal; consecutive-miss run word; fallback output.
- **Contrast:** Watches for a *missing target*, unlike `P110` Watchdog (watches for *absence of activity*).
- **Sources:** `[Claude P72, Codex P47, Agy P83]`

### P110 — Watchdog (Dead-Man's Switch / Heartbeat Timeout)
- **Essence:** A draining timer is periodically reset by activity/heartbeats; if activity stops for too long, emptying raises an alarm or fallback.
- **Ports:** Heartbeat input; countdown reserve; fault alarm output.
- **Sources:** `[Claude P73, Agy P56]`

### P111 — Refractory Period (Cooldown Gate)
- **Essence:** Each firing spends a ready token into a multi-step recovery loop so the actuator cannot fire again until the cooldown cycle finishes.
- **Ports:** Rate-paced output; ready-vs-refractory word.
- **Sources:** `[Claude P74, Agy P57]`

### P112 — Relaxation Oscillator (Sawtooth Clock)
- **Essence:** A slow continuous fill paired with a faster hysteresis-gated flush generates a self-sustaining periodic sawtooth wave.
- **Ports:** Oscillating store; phase word.
- **Sources:** `[Agy P54]`

### P113 — Leaky Integrator (Subthreshold Bleed & Spike)
- **Essence:** A store combining steady inflow, slower continuous bleed, and threshold-gated spike reset—the atomic integrate-and-fire core.
- **Ports:** Charge store; firing-threshold word.
- **Sources:** `[Agy P115]`

---

## Family 8 — Catalysis, Permits, Growth, Spread & Accounting (`P114`–`P125`)

### P114 — Reusable Permit (Static Catalyst)
- **Essence:** A held enabler token permits a separate conversion to run without being consumed by it.
- **Ports:** Enabler presence word; enabled product output.
- **Sources:** `[Claude P63, Codex P95]`

### P115 — Consumed Enable (One-Shot Permit)
- **Essence:** Spending a single control token enables an action once, disables itself, and leaves evidence on its spent side.
- **Ports:** Available permit word; spent destination.
- **Sources:** `[Codex P96]`

### P116 — Catalyst Loop (Turnover Enzyme Cycle)
- **Essence:** A conserved enabler cycles into an intermediate state and returns free with each conversion, intermittently enabling payload without ever being spent.
- **Ports:** Free enabler pool; active-complex witness; product output.
- **Sources:** `[Claude P64, Codex P48, Agy P71]`

### P117 — Fee Turnstile (1-for-1 Spend-to-Pass)
- **Essence:** Each admitted passage consumes one token from a separate fee supply, locking again until the next token is paid.
- **Ports:** Fee slot; collected vault; admitted traveler output.
- **Sources:** `[Claude P68, Agy P72]`

### P118 — Token Bucket (Burst-Capped Rate Limiter)
- **Essence:** A bounded permit bucket refilling at steady rate allows an initial burst up to cap followed by sustained steady-rate throughput.
- **Ports:** Permit bucket; single-vs-burst permit reads; rate-limited output.
- **Sources:** `[Agy P79]`

### P119 — Empty-Triggered Refill
- **Essence:** Depletion to zero opens a refill feed that shuts again as soon as stock is held.
- **Ports:** Demand site; empty-refill gate.
- **Sources:** `[Codex P98]`

### P120 — Snowball (Autocatalysis / Self-Amplifying Growth)
- **Essence:** Crossing an ignition mark opens or recruits wider parallel inflow, so the more stock remains, the faster it grows.
- **Ports:** Amplifying pool; ignition threshold word.
- **Contrast:** Gates on what *remains*, unlike `P124` Cascade (gates on what has *left*).
- **Sources:** `[Claude P84, Agy P75]`

### P121 — Tipping Point (Unstable Equilibrium)
- **Essence:** Above a mark the level grows and below it the level shrinks, so any departure runs away from the mark.
- **Ports:** Level against tipping mark.
- **Sources:** `[Claude P80]`

### P122 — Contagion Step (Contact-Gated Conversion)
- **Essence:** An active pool gates conversion of an adjacent susceptible pool within a fixed population, remaining completely inert when no active seed is present.
- **Ports:** Susceptible pool; active pool; active-seed presence word.
- **Sources:** `[Claude P85, Agy P113]`

### P123 — Consumer-Harvest Step (Metabolic Feeding)
- **Essence:** A consumer pool's presence gates harvest from a resource pool while simultaneously paying continuous metabolic bleed to the outside.
- **Ports:** Resource pool; consumer pool; consumer-alive witness.
- **Sources:** `[Agy P114]`

### P124 — Cascade (Departure-Driven Run / Reserve Panic)
- **Essence:** Outflow or falling reserves past a confidence mark triggers accelerated parallel withdrawal—feeding on its own departure history.
- **Ports:** Reserve/departed level; confidence-threshold word; accelerated drain.
- **Sources:** `[Claude P86, Agy P119]`

### P125 — Depletion Exhaustion (Finite-Resource Burnout)
- **Essence:** An unreplenished finite pool drains steadily to empty and transitions permanently into supply shortfall.
- **Ports:** Depleting stock; empty witness; post-depletion debt read.
- **Sources:** `[Agy P77]`

---

## Family 9 — Observation, Measurement, Perspective & Mapping (`P126`–`P143`)

### P126 — Gauge (Threshold Comparator)
- **Essence:** A count is read against a fixed mark as below, at, or above it.
- **Ports:** Published comparison word.
- **Sources:** `[Claude P87, Codex P50]`

### P127 — Margin (Room Gauge)
- **Essence:** Remaining headroom (`capacity - occupancy`) is read against a mark, giving a near-full warning independent of absolute level.
- **Ports:** Monitored site; headroom word.
- **Sources:** `[Claude P88, Codex P51]`

### P128 — Relative Comparator (Inventory Ordering)
- **Essence:** Two live site counts are ordered against each other as below, equal, or above without subtracting or fixing a constant.
- **Ports:** Two compared sites (local or proxy); relative comparison word.
- **Sources:** `[Claude P77, Codex P52]`

### P129 — Pressure Witness (Target Refusal Read)
- **Essence:** The refused fraction of an offered transfer exposes target resistance separately from source shortfall.
- **Ports:** Observed passage; backpressure word.
- **Sources:** `[Codex P59]`

### P130 — Starvation Witness (Shortfall / Debt Meter)
- **Essence:** Unused running width caused by an under-stocked finite source exposes supply shortfall directly as debt.
- **Ports:** Starved source; shortfall debt word.
- **Sources:** `[Claude P89, Codex P60, Agy P73]`

### P131 — Simultaneous Debt and Pressure
- **Essence:** An undersupplied passage can simultaneously have its affordable offer refused at a full target and still owe the remainder of its width—reading debt and pressure independently without canceling them.
- **Ports:** Independent pressure and debt reads on the same passage.
- **Sources:** `[Codex P104]`

### P132 — Option-Point Sensor (Opportunity vs. Affordability)
- **Essence:** One site independently publishes exits with physical room (`o`) and exits the current stock can actually pay (`q`), separating topological openness from cost feasibility.
- **Ports:** Decision site; topological option count; affordable option count.
- **Sources:** `[Codex P39, Agy P70]`

### P133 — Shifted Perspective (Dual Anchor Read)
- **Essence:** Two landmarks anchored at different origins place the exact same participation on different sides without changing the underlying stock.
- **Ports:** Shared stock; two differently anchored perspective words.
- **Sources:** `[Codex P54]`

### P134 — Dual Perspective (Two Observers, One Reality)
- **Essence:** One shared physical site and publication are observed concurrently by two separate observer structures from distinct orientations and reference marks.
- **Ports:** Shared physical site; two lawful observer vantage outputs.
- **Sources:** `[Agy P134]`

### P135 — Overlapping Bands (Shared-Zone Ambiguity)
- **Essence:** Two coarse landmarks whose indifference bands share a stretch register simultaneous `at` on both categories inside the overlap.
- **Ports:** Measured stock; two overlapping band words.
- **Sources:** `[Claude P81, Agy P129]`

### P136 — Scope Exclusion
- **Essence:** An occupied but topologically disconnected site does not contribute to a path-relative read.
- **Ports:** Scoped path landmark; excluded disconnected site.
- **Sources:** `[Codex P55]`

### P137 — Mixed-Side Ambiguity
- **Essence:** Simultaneous occupancy on both sides of a path landmark prevents collapsing placement to a single side.
- **Ports:** Path landmark; placements on opposite sides.
- **Sources:** `[Codex P56]`

### P138 — Cyclic-Order Refusal
- **Essence:** A circulating occupant remains physically observable even while any linear path-side read over its cycle refuses to fabricate order (`?`).
- **Ports:** Occupancy read alongside cyclic path-side read.
- **Sources:** `[Codex P57]`

### P139 — Observation Fanout
- **Essence:** One non-consumed sample gates several distinct physical passages independently.
- **Ports:** Shared observation word; multiple gated outlets.
- **Sources:** `[Codex P70]`

### P140 — Complementary Readout
- **Essence:** Two independent material passages act on disjoint readings of the exact same observation word.
- **Ports:** Shared observation word; two mutually disjointly gated passages.
- **Sources:** `[Codex P71]`

### P141 — Lane-Order Mapping (Permutation Transducer)
- **Essence:** A correspondence rearranges which published lane goes where, so a receiver sees a peer's words in its own positional order.
- **Ports:** Input lanes; permuted output lanes.
- **Sources:** `[Claude P83]`

### P142 — Word-to-Route Mapping (3-Way Classifier)
- **Essence:** A structural transducer maps the three side regions (`-`, `0`, `+`) of an input landmark onto three disjoint physical output bins.
- **Ports:** Classified input word; three disjoint output bins.
- **Sources:** `[Agy P135]`

### P143 — Cross-Seam Shadow Map (Isomorphic State Mirror)
- **Essence:** A follower reads a leader's exported site across a seam and steers its own local site via a differential goal to maintain a live shadow copy.
- **Ports:** Source domain site; mapped codomain site; tracking discrepancy word.
- **Sources:** `[Agy P136]`

---

## Family 10 — Epistemic Supports, Inference & Knowledge Boundaries (`P144`–`P155`)

### P144 — Open Hypothesis (Complete Uncertainty `?`)
- **Essence:** An unbound word slot holds all alternatives possible without fabricating a reading, reopening each judgement until constrained.
- **Ports:** Open word slot available to joins or possible gates.
- **Sources:** `[Claude P91, Codex P61, Agy P91]`

### P145 — Restricted Support (Partial Constraint)
- **Essence:** A word role admits only a non-singleton subset of alternatives, ruling out impossible cases without prematurely picking one.
- **Ports:** Partially constrained premise word.
- **Sources:** `[Codex P62, Agy P92]`

### P146 — Undetermined Edge
- **Essence:** A reading known to be at a mark with no evidence of which side it arrived from keeps both approach edges open rather than inventing one.
- **Ports:** Edge-undetermined at-mark word (gates on either specific edge stay shut).
- **Sources:** `[Claude P95]`

### P147 — Absent-Peer Unknown (`?`)
- **Essence:** An unplugged or missing peer reads explicitly as unread uncertainty (`?`), never as zero: certain gates stay shut while possible gates open.
- **Ports:** Unplugged formal socket; cautious vs. permissive behavior.
- **Sources:** `[Claude P94, Codex P79, Agy P105]`

### P148 — Exact Agreement Inference (Transitive Join)
- **Essence:** A three-role agreement constraint narrows an unobserved open role from two settled premises whenever order decides it.
- **Ports:** Two premise roles; deduced open role.
- **Sources:** `[Claude P92, Codex P63, Agy P93]`

### P149 — Dynamic Inference Against a Moving Sample
- **Essence:** A changing physical premise narrows an open supposition on ticks where order decides and reopens it on ticks where order no longer decides.
- **Ports:** Moving physical sample; frame premise; dynamically narrowed role.
- **Sources:** `[Codex P64]`

### P150 — Landmark-Order Deduction (Relative Calibration)
- **Essence:** Watching one moving stock pass strictly between two landmarks deductively settles the relative order of the two marks themselves.
- **Ports:** Two probe landmarks; deduced mark-order role.
- **Sources:** `[Agy P100]`

### P151 — Repeated Reference Binding
- **Essence:** The exact same word participates in two positions of one agreement constraint simultaneously.
- **Ports:** Repeated role; constrained third role.
- **Sources:** `[Codex P69]`

### P152 — Multi-Join Cascade (Shared-Role Propagation)
- **Essence:** Chained agreement joins propagate constraints across shared open roles in one judgement pass without copying words.
- **Ports:** Shared intermediate role; multi-hop deduced output.
- **Sources:** `[Codex P65, Agy P96]`

### P153 — Coarse-Detection Agreement
- **Essence:** An agreement join evaluated under coarse detection resolution admits wider undetectable combinations than exact-zero arithmetic.
- **Ports:** Input roles; detection-contract widened output.
- **Sources:** `[Codex P67, Agy P95]`

### P154 — Contradiction Detector (Exhausted Support `!`)
- **Essence:** Incompatible premises or conflicting shared joins empty an open support to `!`, keeping the contradiction visible without crashing.
- **Ports:** Shared constrained role; emptied contradiction witness `!`.
- **Sources:** `[Claude P93, Codex P66, Agy P94]`

### P155 — Nonconforming Relation Witness
- **Essence:** An incompatible triple of settled physical samples reports failed agreement without overwriting or altering any physical sample.
- **Ports:** Three settled measurement roles; agreement ledger witness.
- **Sources:** `[Codex P68]`

---

## Family 11 — Goals, Conformance, Non-Conformance & Feedback (`P156`–`P173`)

### P156 — Passive Conformance Monitor
- **Essence:** A read-only goal witnesses whether a settled reading conforms to a wanted set—exposing status, gap, run, and cumulative error without actuating anything.
- **Ports:** Observed landmark; wanted set; non-acting error word.
- **Sources:** `[Claude P96, Codex P84, Agy P81]`

### P157 — Tolerance Acceptance (Banded Conformance)
- **Essence:** Within a tolerance band a deviation counts as conforming and is not corrected; beyond the band the same goal is unmet.
- **Ports:** Banded landmark; goal error word; optional banded actuator.
- **Sources:** `[Claude P97, Codex P91, Agy P85]`

### P158 — Latent Conformance (Undecided Satisfaction `?`)
- **Essence:** An open support straddling the wanted set leaves satisfaction unsettled (`?`) until further evidence narrows it.
- **Ports:** Open input support; latent goal error `?`.
- **Sources:** `[Codex P85, Agy P98]`

### P159 — Ruled-Out Nonconformance Without Heading
- **Essence:** A wanted set disjoint from a word-only open support reports binary refutation (`g = 1`) without prescribing which direction to move.
- **Ports:** Word-only support; undirected unmet error.
- **Sources:** `[Codex P86, Agy P99]`

### P160 — Conformance Gate (Norm-Compliant Admission)
- **Essence:** A passage admits flow strictly while a monitored subject conforms to its norm band and blocks immediately upon non-conformance.
- **Ports:** Monitored subject; norm goal verdict; conforming output.
- **Sources:** `[Agy P139]`

### P161 — Non-Conformance Diverter (Conform vs. Deviate Split)
- **Essence:** A compliance sorter routes stock to the conforming lane while within norm and diverts flow to an exception lane whenever the norm is violated.
- **Ports:** Monitored subject; norm verdict; conforming lane; exception lane.
- **Sources:** `[Agy P140]`

### P162 — Avoidance Goal (Repeller / Safety Boundary)
- **Essence:** A goal wants a reading strictly outside a hazard region, flagging violation and steering an escape action whenever stock enters the forbidden zone.
- **Ports:** Monitored store; hazard mark; avoidance error word.
- **Sources:** `[Claude P99, Agy P86]`

### P163 — One-Sided Refill Correction
- **Essence:** A deficit goal error admits feed while satisfaction or excess keeps the feed shut.
- **Ports:** Deficit error word; regulated store.
- **Sources:** `[Codex P87]`

### P164 — Surplus Vent (One-Sided Drain / Homeostat)
- **Essence:** Excess above a setpoint opens a faster drain to restore equilibrium while shutting at or below target.
- **Ports:** Regulated store; over-target error/comparison word; drain outlet.
- **Sources:** `[Codex P88, Agy P76]`

### P165 — Bidirectional Servo (Goal Hand / Restoring Equilibrium)
- **Essence:** A single reversible actuator steps directly on a goal's error word, raising below target, lowering above target, and halting cleanly once met.
- **Ports:** Controlled store; target/wanted set; steering error word.
- **Sources:** `[Claude P79, Claude P98, Codex P89, Agy P82]`

### P166 — Route-Seeking Goal (Path-Guided Stepper)
- **Essence:** A goal over a path landmark steers traversal until an occupant crosses to the desired side of the milestone.
- **Ports:** Path milestone word; path-seeking error word.
- **Sources:** `[Agy P87]`

### P167 — Regulated Pipeline (Downstream-Goal Coupling)
- **Essence:** A downstream goal error simultaneously gates upstream intake and steers downstream delivery, halting the entire pipeline once satisfied.
- **Ports:** Intermediate buffer; regulated target; shared error word.
- **Sources:** `[Agy P120]`

### P168 — Option-Preserving Goal (Keep-Exits-Alive)
- **Essence:** A goal targeting a site's exit count flags unmet error the moment the site loses its last live continuation.
- **Ports:** Exit-availability read; lost-option error word.
- **Sources:** `[Agy P89]`

### P169 — Goal Conflict (Incompatible Objectives)
- **Essence:** Two goals over the same landmark wanting disjoint regions keep unresolved tension permanently exposed across their error words.
- **Ports:** Shared landmark; two conflicting goal error words.
- **Sources:** `[Agy P88]`

### P170 — Gap Threshold (Graded Discrepancy)
- **Essence:** A higher-order landmark monitors whether a goal's metric discrepancy has crossed a severity threshold before the goal is met.
- **Ports:** Metric goal gap ledger; severity threshold word.
- **Sources:** `[Codex P94]`

### P171 — Meta-Goal (Completion Watcher)
- **Essence:** A secondary goal judges whether a primary goal's gap has dropped to zero, decoupling completion status from raw domain quantities.
- **Ports:** Primary goal gap; secondary completion-status error.
- **Sources:** `[Agy P90]`

### P172 — Streak Reset
- **Essence:** A goal's consecutive-failure run resets cleanly to zero whenever a periodic visit satisfies the goal.
- **Ports:** Consecutive-miss run word; periodic goal.
- **Sources:** `[Codex P92]`

### P173 — Accumulated Shortfall (Cumulative-Stress Trip)
- **Essence:** Persistent unmet goal gaps sum across time even across intervening successes, triggering relief or escalation once cumulative fatigue passes a limit.
- **Ports:** Primary goal; cumulative-gap word; fatigue-triggered relief route.
- **Sources:** `[Claude P90, Codex P93, Agy P84]`

---

## Family 12 — Ports, Seams, Ownership & Multi-Structure Coupling (`P174`–`P191`)

### P174 — Ordered Port Publication
- **Essence:** A boundary exposes a chosen ordered list of live lanes while keeping unlisted internal sites private.
- **Ports:** Positional exported lanes.
- **Sources:** `[Claude P4, Codex P72]`

### P175 — Encapsulation (Port Projection)
- **Essence:** An internal multi-site mechanism publishes only a coarse qualitative word, hiding raw counts and interior movement behind its port surface.
- **Ports:** Sole exported qualitative word lane.
- **Sources:** `[Claude P7, Agy P137]`

### P176 — Mixed Publication
- **Essence:** One boundary independently exports an actual material site on one lane and an interpreted qualitative word about it on another.
- **Ports:** Material site lane; parallel word lane.
- **Sources:** `[Codex P73]`

### P177 — Read-Only Remote Observer (Non-Taking Proxy)
- **Essence:** A peer reads another structure's exported site at same-tick judgement without draining any stock.
- **Ports:** Exported owner site; observer's proxy and published interpretation.
- **Sources:** `[Codex P74, Agy P101]`

### P178 — One-Taker Handoff (Conserved Cross-Seam Transfer)
- **Essence:** A single foreign consumer legally claims an exported material site to move conserved stock across a boundary in one shared settlement pass.
- **Ports:** Owner's exported supply site; consumer's proxy and reservoir.
- **Sources:** `[Codex P75, Agy P102]`

### P179 — Contested-Seam Refusal (Exclusive Claim Guard)
- **Essence:** Only the first foreign taker claiming an exported site succeeds; any second taker attempting the same site is refused structurally as data.
- **Ports:** Contested exported site; winning taker; refused second taker.
- **Sources:** `[Claude P8, Codex P77, Agy P103]`

### P180 — Coexisting Reader & Taker
- **Essence:** One exported site is simultaneously drained by one legal taker and monitored read-only by a third observer without conflict.
- **Ports:** Shared exported site; material taker; passive observer.
- **Sources:** `[Agy P110]`

### P181 — Owner-Split Hub (Legal 1-to-2 Material Port)
- **Essence:** An owner splits internal stock into distinct exported outlet sites so multiple downstream consumers each hold an uncontested taker claim.
- **Ports:** Dedicated exported outlet sites; independent downstream takers.
- **Sources:** `[Agy P107]`

### P182 — Bidirectional Port Seam (Mutual Cross-Seam Exchange)
- **Essence:** Two peers each export a site and legally take from the other's export, performing conserved two-way exchange across a seam.
- **Ports:** Paired mutual exported material sites.
- **Sources:** `[Agy P138]`

### P183 — Cell Alias Overlap
- **Essence:** Two published lanes denote the exact same underlying stock rather than two equal copies, so a change witnessed on one is simultaneously witnessed on the other.
- **Ports:** Two aliased lanes; independent observers witnessing shared change.
- **Sources:** `[Codex P76]`

### P184 — Word Socket (Read-Only Control Seam)
- **Essence:** A read-only seam binds a consumer to a peer's positional word publication lane.
- **Ports:** Publisher's word lane; consumer's bound socket.
- **Sources:** `[Codex P78]`

### P185 — Signal Broadcast (1-to-Many Read Fan-Out)
- **Essence:** One published word reaches any number of independent receiver structures simultaneously with zero stock depletion or taker contention.
- **Ports:** Publisher's word lane; arbitrary parallel receiver sockets.
- **Sources:** `[Claude P9, Agy P106]`

### P186 — Snapshot Relay (1-Tick Signal Hop)
- **Essence:** An intermediate structure gathers a sender's word and republishes it, forwarding the snapshot with an explicit 1-tick hop delay.
- **Ports:** Input socket; 1-tick delayed republished word lane.
- **Sources:** `[Claude P10, Codex P81, Agy P104]`

### P187 — Echo (Self-Observation Round Trip)
- **Essence:** A structure sees its own published word return from a peer a round trip later, enabling self-observation through another structure.
- **Ports:** Outgoing published word; returning socket.
- **Sources:** `[Claude P11]`

### P188 — Request–Grant Handshake (Lockstep Control Seam)
- **Essence:** One structure exports a request cue and acts only after a peer acknowledges it via a grant word, coordinating two structures in lockstep.
- **Ports:** Request cue export; peer grant word; admission socket.
- **Sources:** `[Claude P12, Agy P108]`

### P189 — Seamed Coarse Goal (Metric-to-Word Coarsening)
- **Essence:** Judging a goal across a word-only socket intentionally coarsens the sender's integer count gap into binary membership with undirected error.
- **Ports:** Coarse word publication; receiver's coarsened goal error.
- **Sources:** `[Agy P109]`

### P190 — Lane-Kind Mismatch
- **Essence:** Binding a word socket to a material site lane yields unavailable data rather than fabricating a qualitative sample.
- **Ports:** Misbound word socket against a cell lane.
- **Sources:** `[Codex P82]`

### P191 — Dangling Material Reference
- **Essence:** Binding a material proxy to a non-cell lane leaves its attached passage unreadable and inactive rather than corrupting stock.
- **Ports:** Misbound material proxy against a word lane.
- **Sources:** `[Codex P83]`

---

## Family 13 — Degenerate Sibling Seeds (`P192`–`P193`)

### P192 — Cylinder vs. Möbius Sibling Pair (Topological Degeneracy Seed)
- **Essence:** Two uncoupled 2-site dual-face loops—untwisted versus half-twisted—emit identical site-occupancy port traces while differing in hidden face orientation.
- **Ports:** Degenerate site-occupancy ports (split only by watching single-face occupancy).
- **Sources:** `[Agy P117]`

### P193 — Open-Hold vs. Settled-Stay Sibling Pair (Epistemic Degeneracy Seed)
- **Essence:** Two uncoupled corners emit identical stock traces at the pivot—one held by an open support, one by a settled stay—splitting only when the internal use word is watched.
- **Ports:** Matching arrival/stock ports (split only by exposing the use word).
- **Sources:** `[Agy P118]`

---

## Appendix A — Deferred Primitives & Current Runtime Boundaries

All three source agents independently surfaced the same structural boundaries in the current `VESSEL-3` runtime (`VesselRuntime.cs`). None of these block the 193 primitives above, and they are recorded here for future runtime iterations:

### Deferred Pending `ReorientCheck` Signed-Flow Fix
`VesselVerifier.ReorientCheck` currently transforms `L @k` (path) landmarks under reorientation but omits signed-flow landmarks (`L f<p>`, `L t<p>`). Fixing that unlocks three additional flow-native atoms:
1. **Momentum:** Next step follows the sign of the previous tick's signed flow.
2. **Flow Sensor:** Direct qualitative reading of signed passage direction/rate independent of store counts.
3. **Flow Integrator (Passage Odometer):** Cumulative signed passage total separate from reservoir level.

### Notable Current Substrate Boundaries
- **Fungible units vs. persistent identity:** Multi-unit cells hold anonymous counts; persistent object identity relies on capacity-1 sites (`P001`) or pinned tuples (`P007`), and separated crossings require pinned faces plus turn-taking (`P045`).
- **No atomic multi-pipe (2-to-2) coupled transfer:** Synchronized multi-resource actions (`P069` Rendezvous, `P117` Fee Turnstile, `P118` Token Bucket) compose via mutually gated parallel pipes rather than one hyperedge transaction.
- **Pin groups form equivalence classes:** Because `J` pins merge transitively, overlapping collections cannot share one pinned member without fusing; overlapping structure uses intersecting pathways (`P044`) or overlapping landmark bands (`P135`).
- **Unbound formal port placeholders:** Standalone templates currently represent unplugged control sockets via an out-of-bounds peer coordinate (`P147`), and have no parallel unbound placeholder for material proxies.
- **Occupancy-blind option counts & cyclic paths:** Exit option counts (`o`) track branch room regardless of whether a traveler is present at the pivot (deferring per-traveler option reads to the future trolley perspective), and linear path-side reads (`@k`) return `?` on cycles (`P138`).

---

## Appendix B — Compound Machine Decomposition Recipes

Larger domain systems from earlier `VESSEL-3` rounds factor cleanly into combinations of atoms from this catalog:

- **Canal lock** → `P014` Buffer + `P072` Valves + `P066` Mutex + `P054` Balance.
- **Bank run** → `P085` Low-Water Cutoff + `P124` Cascade / Reserve Panic + `P130` Starvation Witness.
- **SIR epidemic** → `P122` Contagion Step + `P120` Snowball + `P006` Leak (recovery drain) + `P125` Depletion Exhaustion.
- **Predator–prey** → `P123` Consumer-Harvest Step + `P004` Inlet + `P112` Relaxation Oscillator.
- **Dutch auction** → `P106` Countdown + `P068` First-Mover Capture + `P094` Set-Latch.
- **Spiking neuron** → `P113` Leaky Integrator + `P111` Refractory Period + `P104` Monostable Pulse.
- **Multi-digit odometer** → chained `P018` Carry Stages + `P178` One-Taker Handoffs.
- **Escrow** → `P069` Rendezvous + `P011` Slot Binding + `P188` Request–Grant Handshake.
