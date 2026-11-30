# Master Verified Primitive Library (`VESSEL-3`)

*Curated on 30 November 2026 from a 3-round adversarial blind-encoding arena across **Claude**, **Codex**, and **Antigravity** (**603** raw candidate encodings, **1,206** cold blind guesses, **~80–82%** direct conceptual hit rate / **~95–98%** physically faithful readings). Contains **210 verified specimens** covering all **196 primitives** (`P001`–`P193` from [`primitives_catalog.md`](primitives_catalog.md) plus newly unlocked signed-flow `P194`–`P196`) and **12 promoted multi-variant degenerate sibling families**.*

> **Paired Blind File:** [`primitives_library_blind.md`](primitives_library_blind.md) holds the exact same blocks shuffled deterministically (`S001`–`S210`) with zero names, hints, or comments. Both files are regression-verified by [`VesselLibraryTests.cs`](VesselLibraryTests.cs) (`RelabelCheck`, `ReorientCheck`, `AgreeOk`, bijection, duplicate guard, and behavioral witness assertions).

## P001 — Discrete Object [Blind: S133]
- **Source:** `claude`
- **Essence:** One indivisible conserved unit that is in exactly one site at a time; moving it never copies it.
- **Composition elements inside:** irreducible (a capacity-1 site plus the conduit that relocates it).
- **Invariant placement:** by construction (conservation and capacity 1).

```vessel
V 3
T 3
M
C 1 1
C 1 0
P 0-1 1
L n0 0
L n1 0
O c0 c1 L0 L1
```

## P002 — Bounded Container (Reservoir) [Blind: S018]
- **Source:** `claude`
- **Essence:** A finite site whose headroom is as real and readable as its contents; it fills until its room reads zero.
- **Composition elements inside:** P003 Outside as a feeder; a room landmark.
- **Invariant placement:** by construction (capacity).

```vessel
V 3
T 5
M
C 4 1
C *
P 1-0 1
L m0 0
O c0 L0
```

## P003 — Outside (Boundless Exterior) [Blind: S183]
- **Source:** `claude`
- **Essence:** The environment supplies and absorbs without a count; its amount reads unread (`?`), never zero.
- **Composition elements inside:** irreducible.
- **Invariant placement:** n/a.

```vessel
V 3
T 4
M
C *
C 2 0
C *
P 0-1 1
P 1-2 1
L n0 0
L n1 1
O L0 L1
```

## P004 — Inlet (Source) [Blind: S140]
- **Source:** `claude`
- **Essence:** A boundless supply steadily feeds a bounded intake until it is full, and the full-buffer signal rises.
- **Composition elements inside:** P003 Outside + P023 Conduit + P127 Margin read.
- **Invariant placement:** by construction (capacity stops it).

```vessel
V 3
T 6
M
C *
C 4 0
P 0-1 1
L m1 0
O c1 L0
```

## P005 — Sink (Drain) [Blind: S101]
- **Source:** `claude`
- **Essence:** A finite store exhausts its stock into the outside until empty, and the empty signal settles.
- **Composition elements inside:** P002 Container + P023 Conduit + P003 Outside.
- **Invariant placement:** by construction.

```vessel
V 3
T 5
M
C 3 3
C *
P 0-1 1
L n0 0
O c0 L0
```

## P006 — Leak (Background Bleed) [Blind: S039]
- **Source:** `claude`
- **Essence:** A slow drain erodes a store continuously; while a feeder replenishes it the level holds, and once the feeder runs dry the level falls.
- **Composition elements inside:** P019 Steady State (while fed) + P005 Sink (after); the leak dominates.
- **Invariant placement:** n/a (a rate, not a guarantee).

```vessel
V 3
T 8
M
C 3 3
C 6 4
C *
P 0-1 1
P 1-2 1
L n1 3
O c1 L0
```

## P007 — Composite Object (Pinned Multi-Aspect Bundle) [Blind: S180]
- **Source:** `claude`
- **Essence:** Distinct facet sites of different sizes are pinned into one whole: each facet stays readable on its own while the whole is read as one total.
- **Composition elements inside:** P008 Two-Faced Site chained (pin group); the whole dominates the facets.
- **Invariant placement:** by construction (the pin group).

```vessel
V 3
T 4
M
C 1 1
C 2 1
C 3 0
C *
J 0 1
J 1 2
P 3-2 1
L p0 3
L n2 1
O L0 L1
```

## P008 — Two-Faced Site (Binding / Pinned Joint) [Blind: S043]
- **Source:** `claude`
- **Essence:** Two faces are bound as one site: what arrives at either face is at the site, while each face keeps its own count.
- **Composition elements inside:** irreducible (one pin).
- **Invariant placement:** by construction.

```vessel
V 3
T 3
M
C 1 1
C 1 0
C 1 0
J 1 2
P 0-1 1
L p2 0
L n2 0
O L0 L1
```

## P009 — Collection (Pinned Aggregate Bag) [Blind: S097]
- **Source:** `claude`
- **Essence:** Several capacity-1 member slots are read as one cardinality, which crosses a size mark as members fill.
- **Composition elements inside:** P008 pins over uniform slots + P033 Fork filling them; the collection's count dominates.
- **Invariant placement:** by construction (one member per slot).

```vessel
V 3
T 8
M
C *
C 1 0
C 1 0
C 1 0
C 1 0
J 2 3
J 3 4
P 0-1 1
P 1-2 1
P 1-3 1
P 1-4 1
L p2 2
O L0
```

## P010 — Conditional Collection (Filtered Accumulator) [Blind: S120]
- **Source:** `codex`
- **Essence:** A shared collecting store admitting only the guarded branch among several independent contribution routes.
- **Composition elements inside:** bounded stock, metered passage, admission gate, word support, ordered publication
- **Invariant placement:** at admission

```vessel
V 3
T 6
M
C 1 1
C 1 1
C 2 0
P 0-2 1
P 1-2 1 ?L0:+
L {-}
O c2
```

## P011 — Slot Binding (Claim-and-Lock Assignment) [Blind: S200]
- **Source:** `claude`
- **Essence:** Two claimants race for a capacity-1 slot; the first in holds it and the other is refused until an unbind signal arrives on an open release port.
- **Composition elements inside:** P065 Contention + P013 Wall + a release valve on a formal socket (`K ?`).
- **Invariant placement:** at admission (capacity 1) with release pending on the open port.

```vessel
V 3
T 4
M
C 1 1
C 1 1
C 1 0
C 9 0
K ?
P 0-2 1
P 1-2 1
P 2-3 1 ?K0:+
L n2 0
L b1 0
O L0 L1
```

## P012 — Capacity Reservation [Blind: S024]
- **Source:** `claude`
- **Essence:** An occupier withholds the only room in a site, so an arriving offer is refused until a fuse lets the occupier leave.
- **Composition elements inside:** P013 Wall + P106 Countdown releasing the occupier.
- **Invariant placement:** at admission (room at tick start).

```vessel
V 3
T 6
M
C 1 1
C 1 1
C 1 0
C 2 2
C *
P 1-0 1
P 0-2 1 ?L0:0
P 3-4 1
L n3 0
L b0 0
O L1 c0
```

## P013 — Wall (Refused Offer) [Blind: S111]
- **Source:** `claude`
- **Essence:** An offer into a full site is refused, and the refusal stays visible as pressure rather than being lost.
- **Composition elements inside:** irreducible.
- **Invariant placement:** at admission.

```vessel
V 3
T 3
M
C 3 3
C 1 1
P 0-1 1
L b0 0
O L0
```

## P014 — Buffer (Staging / Vacancy Buffer) [Blind: S006]
- **Source:** `claude`
- **Essence:** A bounded staging site absorbs the mismatch between faster inflow and slower outflow until it fills.
- **Composition elements inside:** P002 Container between two conduits of different widths.
- **Invariant placement:** by construction (capacity).

```vessel
V 3
T 6
M
C *
C 6 0
C *
P 0-1 2
P 1-2 1
L n1 3
O L0
```

## P015 — Pinch Point (Bottleneck / Choke) [Blind: S079]
- **Source:** `claude`
- **Essence:** A narrow throat after a wide passage limits throughput, so pressure backs up upstream while the throat runs at full width.
- **Composition elements inside:** P014 Buffer at the throat + P013 Wall upstream.
- **Invariant placement:** at admission (the throat's room).

```vessel
V 3
T 6
M
C 9 9
C 2 0
C 9 0
P 0-1 2
P 1-2 1
L b0 0
L n2 2
O L0 L1
```

## P016 — Packet Conversion (Toll / Bundler) [Blind: S026]
- **Source:** `claude`
- **Essence:** A ratio passage takes a fixed bundle from the source for every single unit it delivers.
- **Composition elements inside:** irreducible (`k:1` pipe).
- **Invariant placement:** by construction (the cost).

```vessel
V 3
T 4
M
C 6 6
C 6 0
P 0-1 1 2:1
O c0 c1
```

## P017 — Unspendable Remainder (Residue) [Blind: S146]
- **Source:** `claude`
- **Essence:** Stock below the packet cost stays present but cannot afford any exit, instead of being rounded away.
- **Composition elements inside:** P016 Packet Conversion run to exhaustion.
- **Invariant placement:** by construction.

```vessel
V 3
T 4
M
C 3 3
C 6 0
P 0-1 1 2:1
L n0 0
L q0 0
O L0 L1
```

## P018 — Carry Stage (Radix Rollover Rung) [Blind: S084]
- **Source:** `claude`
- **Essence:** Fine units accumulate in a low-order site until a full bundle rolls into one unit of the next place.
- **Composition elements inside:** P004 Inlet + P016 Packet Conversion; the rollover dominates.
- **Invariant placement:** by construction.

```vessel
V 3
T 8
M
C *
C 3 0
C 9 0
P 0-1 1
P 1-2 1 3:1
L n2 0
O c1 c2 L0
```

## P019 — Steady State (Rate Matching) [Blind: S066]
- **Source:** `claude`
- **Essence:** Matched inflow and outflow hold the level at its steady mark while material passes through.
- **Composition elements inside:** P004 Inlet + P005 Sink sharing one store.
- **Invariant placement:** n/a (a balance of rates).

```vessel
V 3
T 6
M
C *
C 4 2
C *
P 0-1 1
P 1-2 1
L n1 2
O L0
```

## P020 — Bidirectional Exchange [Blind: S135]
- **Source:** `claude`
- **Essence:** Equal opposite transfers run at once, so both counts stay put and the exchange shows only in the flows.
- **Composition elements inside:** two opposed P023 Conduits.
- **Invariant placement:** by construction (start-of-tick room).

```vessel
V 3
T 3
M
C 2 1
C 2 1
P 0-1 1
P 1-0 1
O c0 c1
```

## P021 — Annihilation (Mutual Cancellation) [Blind: S086]
- **Source:** `claude`
- **Essence:** Two kinds cancel one for one, each draining only while the other is present, until one kind runs out.
- **Composition elements inside:** two P005 Sinks cross-gated by presence (P069 Rendezvous logic).
- **Invariant placement:** at admission (cross gates).

```vessel
V 3
T 5
M
C 3 3
C 2 2
C *
P 0-2 1 ?L1:+
P 1-2 1 ?L0:+
L n0 0
L n1 0
O L0 L1
```

## P022 — Vacancy Propagation [Blind: S112]
- **Source:** `claude`
- **Essence:** Each transfer frees room at its source while consuming room at its target, so vacancy moves opposite to the stock.
- **Composition elements inside:** P023 Conduit read through two P127 Margins.
- **Invariant placement:** by construction (conservation).

```vessel
V 3
T 5
M
C 4 4
C 4 0
P 0-1 1
L m0 2
L m1 2
O L0 L1
```

## P023 — Conduit (Direct Passage) [Blind: S019]
- **Source:** `claude`
- **Essence:** A directed, width-limited passage moves units from one site to the next, and arrival shows at its far end.
- **Composition elements inside:** irreducible.
- **Invariant placement:** by construction (width, conservation).

```vessel
V 3
T 4
M
C 2 2
C 2 0
P 0-1 1
L n1 0
O c0 c1 L0
```

## P024 — Ordered Path (Path Horizon) [Blind: S061]
- **Source:** `claude`
- **Essence:** On a linear route a traveler reads before, at, then after a milestone from the order of the route alone.
- **Composition elements inside:** chained P023 Conduits + a path landmark; the route dominates its links.
- **Invariant placement:** by construction (the declared order).

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 2-3 1
L @2
O L0 c0 c3
```

## P025 — Waypoint Path (Multi-Horizon Route) [Blind: S107]
- **Source:** `claude`
- **Essence:** Two ordered milestones split a traversal into before the first, between the two, and past the second.
- **Composition elements inside:** P024 Ordered Path with a second milestone.
- **Invariant placement:** by construction.

```vessel
V 3
T 5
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
L @1
L @3
O L0 L1
```

## P026 — Serial Dependency (Unbypassed Chain) [Blind: S081]
- **Source:** `claude`
- **Essence:** The downstream leg gets nothing until the upstream leg has delivered through the intermediate site; there is no way around it.
- **Composition elements inside:** two P023 Conduits through a P014 staging site.
- **Invariant placement:** by construction (the only route passes the stage).

```vessel
V 3
T 5
M
C 2 2
C 1 0
C 2 0
P 0-1 1
P 1-2 1
O c1 c2
```

## P027 — Prerequisite Sequence [Blind: S070]
- **Source:** `claude`
- **Essence:** A second, separate stage stays locked until the first has delivered enough: order by prerequisite, not by adjacency.
- **Composition elements inside:** two P023 Conduits + P089 Threshold Cliff on stage 1's output gating stage 2.
- **Invariant placement:** at admission (the stage-2 gate).

```vessel
V 3
T 8
M
C 3 3
C 3 0
C 3 3
C 3 0
P 0-1 1
P 2-3 1 ?L0:0,+
L n1 3
O L0 c3
```

## P028a — Corner (Off-Order Turn) [Blind: S030]
- **Source:** `codex`
- **Essence:** Arriving at a pivot recruits a departure off the declared approach order; once turned, the approach order can no longer place the traveler (`?`).
- **Composition elements inside:** bounded stock, metered passage, recruitable outlet, path anchor, landmark read, ordered publication
- **Invariant placement:** at admission
- **Variant note:** Local spare-outlet turn at pivot (path landmark reads ? upon off-order departure).

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P~ 1-2 1 ^L0:0
L n1 1
L @1
O c1 L1
```

## P028b — Corner (Open Template with Formal Admission Socket & Return) [Blind: S095]
- **Source:** `agy`
- **Essence:** A standalone corner template exposing its pivot and arrival while leaving turn/return admission on a formal unbound socket `K ?`, holding safely at the pivot until context or a decision plugs in.
- **Composition elements inside:** Corner (`P028a`) + formal admission socket (`K ?`) + opposed return outlet.
- **Invariant placement:** at admission (unsettled `K ?` recruits neither turn nor return).
- **Variant note:** Standalone open-decision corner template with formal K ? admission socket.

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?K0~+,0
P~ 1-2 1 ^K0:+
P~ 1-0 1 ^K0:- ?K0:-
L @1
O c1 L0
K ?
```

## P028c — Corner (Off-Order Turn) [Blind: S139]
- **Source:** `claude`
- **Essence:** The departure leg belongs to another structure behind the pivot's exported lane, so the turn is literally leaving one frame for another.
- **Composition elements inside:** P024 Ordered Path + P178 One-Taker Handoff.
- **Invariant placement:** by construction (one taker of the pivot).
- **Variant note:** Seamed two-machine corner where M1 takes off-order departure across exported pivot C 0.0.

```vessel
V 3
T 4
M
C 1 1
C 1 0
P 0-1 1
L @1
O c1 L0
M
C 0.0
C 1 0
P 0-1 1
L n1 0
O L0
```

## P029 — Junction (Multi-Option Pivot / T-Junction) [Blind: S085]
- **Source:** `claude`
- **Essence:** A pivot offers more than one live exit with room; its option count, not its shape, makes it a junction, and the count drops as a branch fills.
- **Composition elements inside:** P023 Conduit in + two exits + P132 Option-Point Sensor; the T gestalt dominates its two corners.
- **Invariant placement:** n/a (a read of options).

```vessel
V 3
T 3
M
C 1 1
C 1 0
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 1-3 1
L o1 1
O L0 c1
```

## P030 — Hub (Star Distributor) [Blind: S148]
- **Source:** `claude`
- **Essence:** A central node fed from outside distributes across three radial branches, exposing a branching degree above two.
- **Composition elements inside:** P004 Inlet into a three-way P033 Fork; the star dominates.
- **Invariant placement:** n/a.

```vessel
V 3
T 7
M
C *
C 1 0
C 9 0
C 9 0
C 9 0
P 0-1 1
P 1-2 1
P 1-3 1
P 1-4 1
L o1 2
O L0 c2 c3 c4
```

## P031 — Dead End [Blind: S060]
- **Source:** `claude`
- **Essence:** A terminal site with no way on: arrival leaves zero live exits.
- **Composition elements inside:** P023 Conduit ending in a P132 zero-option read.
- **Invariant placement:** by construction.

```vessel
V 3
T 3
M
C 1 1
C 1 0
P 0-1 1
L o1 0
L n1 0
O L0 L1
```

## P032 — Trap (Point of No Return) [Blind: S182]
- **Source:** `claude`
- **Essence:** An exit exists but is interlocked shut the moment anything is inside, so the door closes behind the first arrival.
- **Composition elements inside:** P023 Conduit in + a return valve gated on the trap's own emptiness (P075 Inhibitor on itself).
- **Invariant placement:** at admission (the interlock).

```vessel
V 3
T 5
M
C 2 2
C 2 0
P 0-1 1
P 1-0 1 ?L0:0
L n1 0
O L0 c1
```

## P033 — Fork (Fair Split / Fan-Out) [Blind: S003]
- **Source:** `claude`
- **Essence:** One stream divides across two exits by fair unit-by-unit alternation, with no clock and no duplication.
- **Composition elements inside:** P004 Inlet into a capacity-1 stem with two exits; the rotor does the alternation.
- **Invariant placement:** by construction (the rotor).

```vessel
V 3
T 8
M
C *
C 1 0
C 9 0
C 9 0
P 0-1 1
P 1-2 1
P 1-3 1
L n2 n3
O c2 c3 L0
```

## P034 — Merge (Funnel / Fan-In) [Blind: S158]
- **Source:** `claude`
- **Essence:** Two streams converge into one collector; once its room runs short the two feeders take turns, each refused while the other is served.
- **Composition elements inside:** two P023 Conduits into a P014 Buffer draining through one outlet.
- **Invariant placement:** at admission (the collector's room).

```vessel
V 3
T 6
M
C 4 4
C 4 4
C 2 0
C *
P 0-2 1
P 1-2 1
P 2-3 1
L b0 0
L b1 0
O c2 L0 L1
```

## P035 — Diamond (Reconverging Choice) [Blind: S074]
- **Source:** `claude`
- **Essence:** A fork into two parallel paths that immediately reconverge on one site: a local choice with no global divergence.
- **Composition elements inside:** P033 Fork + P034 Merge; the reconvergence dominates.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C 4 4
C 1 0
C 1 0
C 9 0
P 0-1 1
P 0-2 1
P 1-3 1
P 2-3 1
O c1 c2 c3
```

## P036 — Loop (Ring / Closed Circulation) [Blind: S051]
- **Source:** `claude`
- **Essence:** A closed cycle returns its occupant to the start again and again, with no supply and no drain.
- **Composition elements inside:** three P023 Conduits closed on themselves.
- **Invariant placement:** by construction.

```vessel
V 3
T 7
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 2-0 1
L n0 0
O L0
```

## P037a — Bounded Loop (Repeat-Until Exit) [Blind: S134]
- **Source:** `claude`
- **Essence:** A unit circulates while the loop's own return count is below its bound, then breaks out to the exit once the bound is reached.
- **Composition elements inside:** P036 Loop + P196 Flow Integrator on the return leg as the iteration counter + P059 Switch.
- **Invariant placement:** by construction (the counter is the loop's own passage).
- **Variant note:** Signed-flow odometer bounded loop counting laps via t<p> with zero extra counter cells.

```vessel
V 3
T 10
M
C 1 1
C 1 0
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 2-0 1 ?L0:-
P 2-3 1 ?L0:0,+
L t2 2
O L0 c3
```

## P037b — Bounded Loop (Repeat-Until Exit) [Blind: S201]
- **Source:** `agy`
- **Essence:** A unit circulates around a loop body while an iteration counter stays below target, then breaks out to a post-loop exit once the bound is reached.
- **Composition elements inside:** Loop (`P036`) + Accumulator (`P108`) + complementary exit Switch (`P059`).
- **Invariant placement:** at admission (loop-back shuts and exit opens once counter reaches target).
- **Variant note:** Material lap-counter bounded loop depositing a conserved token per lap before exiting.

```vessel
V 3
T 8
M
C 1 1
C 1 0
C 3 0
C 1 0
C *
P 0-1 1
P 1-0 1 ?L0:-
P 1-3 1 ?L0:0,+
P 4-2 1 ?L1:+
L n2 2
L n1 0
O c0 c1 c2 c3 L0
```

## P038 — Holding Pattern [Blind: S078]
- **Source:** `claude`
- **Essence:** A unit waits by circling a loop until permission opens the exit, staying in motion while it waits.
- **Composition elements inside:** P036 Loop + P059 Switch on a permission word (a draining store).
- **Invariant placement:** at admission (the permission).

```vessel
V 3
T 8
M
C 1 1
C 1 0
C 1 0
C 1 0
C 4 4
C *
P 0-1 1
P 1-2 1
P 2-0 1 ?L0:+
P 2-3 1 ?L0:0
P 4-5 1
L n4 0
O L0 c3
```

## P039 — Deadlock (Full-Cycle Stall) [Blind: S168]
- **Source:** `claude`
- **Essence:** Every site on a cycle is full, so nothing can move although every passage is open.
- **Composition elements inside:** P036 Loop saturated; each link is a P013 Wall.
- **Invariant placement:** by construction (start-of-tick room).

```vessel
V 3
T 3
M
C 1 1
C 1 1
C 1 1
P 0-1 1
P 1-2 1
P 2-0 1
L b0 0
O L0
```

## P040 — Bypass (Detour Recruitment) [Blind: S029]
- **Source:** `claude`
- **Essence:** Pressure on a blocked primary route recruits a spare route around the blockage, and the detour stays.
- **Composition elements inside:** P013 Wall + P094 Set-Latch triggered by pressure.
- **Invariant placement:** by construction once recruited (irreversible).

```vessel
V 3
T 5
M
C 6 6
C 1 1
C 9 0
P 0-1 1
P~ 0-2 1 ^L0:+
L b0 0
O L0 c2
```

## P041 — Bridge (Narrow Reversible Crossing) [Blind: S206]
- **Source:** `claude`
- **Essence:** A capacity-1 span links two banks and is crossed in whichever direction a steering word sets; when the word swings, traffic reverses.
- **Composition elements inside:** two P047 Levers through a capacity-1 site, steered by a draining store.
- **Invariant placement:** by construction (capacity 1 on the span).

```vessel
V 3
T 10
M
C 3 3
C 1 0
C 3 0
C 4 4
C *
P 0-1 1 @L0
P 1-2 1 @L0
P 3-4 1
L n3 2
L n1 0
O L0 L1 c0 c2
```

## P042 — Face-Flip Joint (Half-Twist Crossing) [Blind: S105]
- **Source:** `claude`
- **Essence:** Two pinned sites are joined so that passing through lands on the other face of the starting site: the same place, reached on its other side.
- **Composition elements inside:** two P008 Two-Faced Sites + a face-crossing conduit; the twist dominates.
- **Invariant placement:** by construction (the pins).

```vessel
V 3
T 3
M
C 1 1
C 1 0
C 1 0
C 1 0
J 0 2
J 1 3
P 0-1 1
P 1-2 1
L p0 1 -0
L n0 0
O L0 L1
```

## P043 — Articulated Joint (Hinged Dual-Chain Coupling) [Blind: S008]
- **Source:** `claude`
- **Essence:** Two chains meet on the two faces of one hinge; neither limb moves on until the hinge carries both loads.
- **Composition elements inside:** two P026 chains + P008 hinge + P069 Rendezvous on the combined hinge load.
- **Invariant placement:** at admission (the combined-load gate).

```vessel
V 3
T 5
M
C 1 1
C 1 0
C 1 0
C 1 0
C 1 1
C 1 0
C 1 0
J 2 5
P 0-1 1
P 1-2 1
P 4-5 1
P 2-3 1 ?L0:0,+
P 5-6 1 ?L0:0,+
L p2 2
O L0 c3 c6
```

## P044 — Shared-Site Overlap (Intersecting Pathways) [Blind: S094]
- **Source:** `agy`
- **Essence:** Two distinct directed routes intersect at one shared site whose occupancy belongs simultaneously to both pathways.
- **Composition elements inside:** Merge (`P034`) + Fork (`P033`) sharing one physical overlap cell.
- **Invariant placement:** n/a (shared cell mixes occupancy across intersecting routes).

```vessel
V 3
T 4
M
C 1 1
C 1 1
C 2 0
C 2 0
C 2 0
P 0-2 1
P 1-2 1
P 2-3 1
P 2-4 1
L n2 0
O c2 c3 c4 L0
```

## P045 — Turn-Taking Crossing (Separated Overlap) [Blind: S113]
- **Source:** `claude`
- **Essence:** Two routes cross one pinned site on separate faces and take turns, so their occupants never mix.
- **Composition elements inside:** P008 Two-Faced Site + P066 Mutual Exclusion by occupancy + a priority gate.
- **Invariant placement:** at admission (empty-site gates).

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
C 1 1
C 1 0
C 1 0
J 1 4
P 0-1 1 ?L0:0
P 1-2 1
P 3-4 1 ?L0:0 ?L1:0
P 4-5 1
L p1 0
L n0 0
O L0 c2 c5
```

## P046a — Rebound (Pressure Bounce) [Blind: S184]
- **Source:** `claude`
- **Essence:** A forward move refused at a blocked site recruits a return toward the origin, and the forward push is then suppressed so it does not keep hitting the wall.
- **Composition elements inside:** P013 Wall + P040 recruitment + P196 Flow Integrator on the return leg suppressing the forward gate.
- **Invariant placement:** at admission (forward suppressed after return).
- **Variant note:** Pressure-recruited one-shot return pipe (P~) locked against re-entry by cumulative return flow.

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 1
P 0-1 1 ?L1:0
P 1-2 1
P~ 1-0 1 ^L0:+
L b1 0
L t2 0
O L0 L1 c0
```

## P046b — Rebound (Reversible-Conduit Flip on Impact) [Blind: S199]
- **Source:** `agy`
- **Essence:** Impact refusal against a blocked bumper flips a persistent heading latch so a single reversible conduit carries the unit back to origin.
- **Composition elements inside:** Wall (`P013`) + Lever (`P047`) + Trip-Wire heading latch (`P095`).
- **Invariant placement:** at admission (heading flips from `+` to `-` strictly upon witnessing `b1 > 0`).
- **Variant note:** Pressure-flipped heading latch reversing a single bidirectional corridor (@L1).

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 1
C 1 1
C 1 0
P 0-1 1 @L1
P 1-2 1 ?L1:+
P 3-4 1 ?L0:+
L b1 0
L n3 n4
O c0 c1 L0 L1
```

## P047 — Lever (Reversible Conduit) [Blind: S038]
- **Source:** `claude`
- **Essence:** One passage follows a three-valued steering word: forward while it reads after, stopped at the mark, and reversed while it reads before.
- **Composition elements inside:** P023 Conduit + a use bound to a word (here a draining store as the hand on the lever).
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C 4 2
C 4 2
C 3 3
C *
P 0-1 1 @L0
P 2-3 1
L n2 1
O L0 c1
```

## P048 — Counter-Oriented Use (Opposed-Definition Lane) [Blind: S033]
- **Source:** `claude`
- **Essence:** A passage defined the other way and used against its definition moves the same way as a forward one, while its signed flow reads negative.
- **Composition elements inside:** irreducible (definition vs use) + P195 Flow Sensor exposing the sign.
- **Invariant placement:** by construction.

```vessel
V 3
T 3
M
C 1 1
C 1 0
P 1-0 1 @!
L f0 0
O L0 c1
```

## P049 — Opposed Follower (Inverted Direction) [Blind: S023]
- **Source:** `claude`
- **Essence:** A passage steps strictly opposite to the direction word it follows: back while the word says forward, forward once it says back.
- **Composition elements inside:** P047 Lever with a reoriented use.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C 4 2
C 4 2
C 3 3
C *
P 0-1 1 @!L0
P 2-3 1
L n2 1
O L0 c1
```

## P050 — Ganged Reversal [Blind: S127]
- **Source:** `claude`
- **Essence:** One shared orientation word reverses two separate paths together.
- **Composition elements inside:** two P047 Levers on one word.
- **Invariant placement:** by construction (one word, many uses).

```vessel
V 3
T 6
M
C 3 3
C 3 0
C 3 3
C 3 0
C 3 3
C *
P 0-1 1 @L0
P 2-3 1 @L0
P 4-5 1
L n4 1
O L0 c1 c3
```

## P051 — Check Valve (One-Way Guard) [Blind: S161]
- **Source:** `claude`
- **Essence:** Levelling is allowed forward only; when downstream rises above upstream, backflow is refused.
- **Composition elements inside:** P054 Balance + a certain gate admitting only the forward word.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C 9 3
C 9 0
C *
P 0-1 1 @L0 ?L0:+
P 2-1 1
L n0 n1
O L0
```

## P052 — Shuttle (Pendulum / Reciprocator) [Blind: S210]
- **Source:** `agy`
- **Essence:** A conserved unit oscillates back and forth between two endpoints with fixed period as arrival at each end flips direction.
- **Composition elements inside:** Discrete Object (`P001`) + two alternating Conduits (`P023`) gated on endpoint arrival.
- **Invariant placement:** by construction (conserved 1-unit bounce between two sites).

```vessel
V 3
T 6
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1 ?L0:+
P 2-1 1 ?L0:-
P 1-0 1 ?L0:-
C 1 1
C 1 0
P 3-4 1 ?L1:+
P 4-3 1 ?L2:+
L n3 n4
L n2 0
L n0 0
O c0 c1 c2 L0
```

## P053 — Mirror (Opposed-Orientation Seam) [Blind: S131]
- **Source:** `codex`
- **Essence:** A receiver declared on the opposed orientation automatically reads a peer's published word with reversed polarity and approach edges.
- **Composition elements inside:** Control publication and an opposed receiver remapping both side and edge
- **Invariant placement:** by construction

```vessel
V 3
T 4
M
L {-0,+}
O L0
M -
K 0.0
O K0
```

## P054 — Balance (Leveller / Differential Equalizer) [Blind: S089]
- **Source:** `claude`
- **Essence:** A passage steps on the comparison of its two ends, carrying stock downhill until they are level, then stops.
- **Composition elements inside:** P047 Lever steered by P128 Relative Comparator of its own ends.
- **Invariant placement:** n/a (a restoring flow).

```vessel
V 3
T 6
M
C 9 7
C 9 1
P 0-1 1 @L0
L n0 n1
O L0
```

## P055 — Deadband Balance (Hysteresis Equalizer) [Blind: S208]
- **Source:** `claude`
- **Essence:** With a tolerance band on the comparison, levelling stops once the imbalance is within one unit, so an odd total settles instead of hunting back and forth.
- **Composition elements inside:** P054 Balance + a resolution band (P157 Tolerance).
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C 9 8
C 9 1
P 0-1 1 @L0
L n0 n1 1
O L0
```

## P056 — Polarizer (Anti-Equalizer / Diverger) [Blind: S103]
- **Source:** `claude`
- **Essence:** A passage steps opposite to the comparison of its ends, draining the smaller side into the larger and amplifying any head start.
- **Composition elements inside:** P054 Balance with a reoriented use (P049).
- **Invariant placement:** n/a (a running-away flow).

```vessel
V 3
T 6
M
C 9 5
C 9 4
P 0-1 1 @!L0
L n0 n1
O L0
```

## P057 — Opposed Tug (Bidirectional Pull) [Blind: S102]
- **Source:** `claude`
- **Essence:** Two drains pull from one pool at unequal widths, and the comparison of what each side collected shows the net bias.
- **Composition elements inside:** P033 Fork with unequal widths + P128 Relative Comparator.
- **Invariant placement:** n/a.

```vessel
V 3
T 4
M
C 9 9
C 9 0
C 9 0
P 0-1 2
P 0-2 1
L n1 n2
O L0 c1 c2
```

## P058 — Ratchet (Pawl-Locked Stepwise Climb) [Blind: S202]
- **Source:** `claude`
- **Essence:** An alternating drive would push the store up on one half-cycle and down on the other, but a pawl admits only the upward step, so it climbs and never slips.
- **Composition elements inside:** P105 Toggle as the drive + P047 Lever + P051 Check Valve as the pawl.
- **Invariant placement:** at admission (the pawl).

```vessel
V 3
T 8
M
C 1 1
C 1 0
C *
C 9 3
P 0-1 1 ?L1:0
P 1-0 1 ?L2:0
P 2-3 1 @L0 ?L0:+
L n0 n1
L n1 0
L n0 0
O L0 c3
```

## P059 — Switch (1-to-2 Demultiplexer / Selector) [Blind: S047]
- **Source:** `claude`
- **Essence:** One control word routes a source exclusively to one of two exits; when the word swings, the route changes.
- **Composition elements inside:** two P072 Valves with complementary sets on one word.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 6 6
C 6 0
C 6 0
C 3 3
C *
P 0-1 1 ?L0:+
P 0-2 1 ?L0:-
P 3-4 1
L n3 1
O L0 c1 c2
```

## P060 — Multiplexer Switch (2-to-1 Selector) [Blind: S152]
- **Source:** `claude`
- **Essence:** One control word selects which of two inputs is admitted into a single shared output.
- **Composition elements inside:** P034 Merge behind two complementary P072 Valves.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 3 3
C 3 3
C 9 0
C 3 3
C *
P 0-2 1 ?L0:+
P 1-2 1 ?L0:-
P 3-4 1
L n3 1
O L0 c0 c1 c2
```

## P061 — Crossbar Swap Switch (2×2 Router) [Blind: S128]
- **Source:** `claude`
- **Essence:** Two inputs go straight to their outputs while the mode word reads after, and cross over once it reads before.
- **Composition elements inside:** two P059 Switches sharing one mode word.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 3 3
C 3 3
C 9 0
C 9 0
C 3 3
C *
P 0-2 1 ?L0:+
P 1-3 1 ?L0:+
P 0-3 1 ?L0:-
P 1-2 1 ?L0:-
P 4-5 1
L n4 1
O L0 c2 c3
```

## P062a — Priority Dispatch (Primary-Before-Secondary Outlet) [Blind: S145]
- **Source:** `claude`
- **Essence:** A source feeds its preferred outlet first and uses the fallback only while the preferred one is refusing.
- **Composition elements inside:** P013 Wall on the primary + a revocable valve on its pressure (P129).
- **Invariant placement:** at admission (revocable preference).
- **Variant note:** Reactive pressure-spill priority dispatch routing to fallback on primary refusal b0.

```vessel
V 3
T 6
M
C 6 6
C 2 0
C 9 0
P 0-1 1
P 0-2 1 ?L0:+
L b0 0
O L0 c1 c2
```

## P062b — Priority Dispatch (Primary-Before-Secondary Outlet) [Blind: S175]
- **Source:** `codex`
- **Essence:** A source feeds a preferred primary outlet exclusively while it accepts or has headroom, dispatching to a secondary fallback only while the primary refuses or is full.
- **Composition elements inside:** bounded stock, metered passage, admission gate, landmark read, ordered publication
- **Invariant placement:** at admission
- **Variant note:** Proactive headroom-spill priority dispatch routing to fallback when primary room m1 hits 0.

```vessel
V 3
T 6
M
C 2 2
C 1 0
C 1 0
P 0-1 1
P 0-2 1 ?L0:0
L m1 0
O c1 c2
```

## P063 — Reserve Supply (Fallback Inlet) [Blind: S092]
- **Source:** `claude`
- **Essence:** A backup supply is drawn only while the main supply is starved.
- **Composition elements inside:** P130 Starvation Witness on the main line gating the reserve's valve.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 2 2
C 5 5
C *
P 0-2 1
P 1-2 1 ?L0:+
L d0 0
O L0 c0 c1
```

## P064 — Priority Arbiter (Preemptive Merge) [Blind: S171]
- **Source:** `claude`
- **Essence:** Two feeders share one outlet, and the secondary may feed only while the primary is empty: strict input priority.
- **Composition elements inside:** P034 Merge + P075 Inhibitor on the secondary.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 2 2
C 3 3
C 9 0
P 0-2 1
P 1-2 1 ?L0:0
L n0 0
O c0 c1 c2
```

## P065 — Contention (Shared-Bottleneck Congestion) [Blind: S050]
- **Source:** `claude`
- **Essence:** Two sources compete every tick for one unit of room; they are served in turn and both lines carry refusal pressure.
- **Composition elements inside:** P034 Merge with no buffering + two P129 Pressure Witnesses.
- **Invariant placement:** at admission (the in-rotor).

```vessel
V 3
T 4
M
C 3 3
C 3 3
C 1 0
C *
P 0-2 1
P 1-2 1
P 2-3 1
L b0 0
L b1 0
O L0 L1
```

## P066 — Mutual Exclusion (Mutex Permit) [Blind: S076]
- **Source:** `claude`
- **Essence:** One token is shared by two stations, and conservation alone guarantees that at most one holds it.
- **Composition elements inside:** P033 Fork + return conduits around one P001 Discrete Object.
- **Invariant placement:** by construction (one token).

```vessel
V 3
T 8
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 0-2 1
P 1-0 1
P 2-0 1
L n1 0
L n2 0
O L0 L1
```

## P067 — Mutual Inhibition (Winner-Take-All) [Blind: S115]
- **Source:** `claude`
- **Essence:** Two stores each block the other's intake once past a mark, so a one-unit head start decides the winner outright.
- **Composition elements inside:** two P004 Inlets cross-gated by P089 Threshold Cliffs.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C *
C 5 1
C 5 0
P 0-1 1 ?L1:-
P 0-2 1 ?L0:-
L n1 1
L n2 1
O L0 L1
```

## P068 — First-Mover Capture (Exclusive Prize Race) [Blind: S100]
- **Source:** `claude`
- **Essence:** Two claimants draw from a single one-unit prize; whoever is ready first takes it and the rival is denied for good.
- **Composition elements inside:** P033 Fork on one P001 Discrete Object + P106 Countdown delaying one claimant.
- **Invariant placement:** by construction (one unit).

```vessel
V 3
T 5
M
C 1 1
C 1 0
C 1 0
C 1 1
C *
P 0-1 1
P 0-2 1 ?L0:0
P 3-4 1
L n3 0
L n1 n2
O L1 c1 c2
```

## P069 — Rendezvous (Synchronization Barrier) [Blind: S058]
- **Source:** `claude`
- **Essence:** Two arrivals wait for each other and advance together only when both are present.
- **Composition elements inside:** two P023 Conduits each gated on both presences (P077 AND-Gate).
- **Invariant placement:** at admission.

```vessel
V 3
T 5
M
C 1 1
C 1 1
C 1 0
C 4 0
P 1-2 1
P 0-3 1 ?L0:+ ?L1:+
P 2-3 1 ?L0:+ ?L1:+
L n0 0
L n2 0
O c3
```

## P070 — Open Decision (Unsettled Choice Hold) [Blind: S121]
- **Source:** `claude`
- **Essence:** An unsettled choice between two ways on holds everything in place, without needing a dummy route to mean "not yet".
- **Composition elements inside:** P059 Switch on an open supposition (P144).
- **Invariant placement:** pending (the choice is owed).

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?L0:+
P 0-2 1 ?L0:-
L {+,-}
O c1 c2
```

## P071 — Decision Commit (Sticky Commitment) [Blind: S141]
- **Source:** `claude`
- **Essence:** A decision token moves from pending into one committed outcome on a leaning, and the commitment persists as material after the leaning is gone.
- **Composition elements inside:** P059 Switch moving one P001 token + P128 Comparator of the two outcome slots.
- **Invariant placement:** by construction (the token holds the commitment).

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?L0:+
P 0-2 1 ?L0:-
L {+}
L n1 n2
O L1
```

## P072 — Valve (Certain Gate) [Blind: S068]
- **Source:** `claude`
- **Essence:** A passage runs only while its control word certainly permits it; on an absent (unplugged) control it stays safely shut.
- **Composition elements inside:** P023 Conduit + a certain gate; the second copy reads a formal socket (`K ?`).
- **Invariant placement:** at admission.

```vessel
V 3
T 4
M
C 4 4
C 4 0
C 4 0
K ?
P 0-1 1 ?L0:+
P 0-2 1 ?K0:+
L {+}
O L0 c1 c2
```

## P073 — Permissive Probe (Optimistic / Default-Open Gate) [Blind: S013]
- **Source:** `claude`
- **Essence:** A possible gate runs whenever permission has not been ruled out, so it flows on an absent control until something explicitly forbids it.
- **Composition elements inside:** P023 Conduit + a possible gate on a formal socket; a second probe on a forbidding word stays shut.
- **Invariant placement:** at admission (permissive policy).

```vessel
V 3
T 4
M
C 4 4
C 4 0
C 4 0
K ?
P 0-1 1 ?K0~+
P 0-2 1 ?L0~+
L {-}
O c1 c2
```

## P074a — Certain-vs-Possible Fork (Benefit of the Doubt) [Blind: S014]
- **Source:** `claude`
- **Essence:** Two exits share one open word: the certain one waits for proof while the possible one acts on the doubt.
- **Composition elements inside:** P072 Valve + P073 Permissive Probe on one P144 Open Hypothesis.
- **Invariant placement:** at admission.
- **Variant note:** Internal open-hypothesis certain-vs-possible fork on L {}.

```vessel
V 3
T 4
M
C 4 4
C 4 0
C 4 0
P 0-1 1 ?L0~+
P 0-2 1 ?L0:+
L {}
O c1 c2
```

## P074b — Certain-vs-Possible Fork (Benefit of the Doubt) [Blind: S162]
- **Source:** `codex`
- **Essence:** Two exits from one store are gated on the *same* open support—one certain, one possible—separating proof-requiring action from speculative action on uncertainty.
- **Composition elements inside:** Shared unbound control, independently certain and possible outlet tests
- **Invariant placement:** at admission
- **Variant note:** Unplugged formal-socket certain-vs-possible fork on K ?.

```vessel
V 3
T 4
M
C 2 2
C 1 0
C 1 0
K ?
P 0-1 1 ?K0:+
P 0-2 1 ?K0~+
O c1 c2 K0
```

## P075 — Inhibitor Gate (Occupancy Suppression) [Blind: S062]
- **Source:** `claude`
- **Essence:** A flow runs only while a separate control site is empty; an arriving inhibitor shuts it without being spent.
- **Composition elements inside:** P004 Inlet + a valve on another site's emptiness.
- **Invariant placement:** at admission.

```vessel
V 3
T 5
M
C *
C 9 0
C 1 1
C 1 0
P 0-1 1 ?L0:0
P 2-3 1
L n3 0
O L0 c1
```

## P076 — Inverter (Absence-to-Presence Complement) [Blind: S126]
- **Source:** `claude`
- **Essence:** The output is present exactly when the input is absent: filled while the input is empty, drained once it arrives.
- **Composition elements inside:** two P075 Inhibitor-style valves with opposite polarity on one input.
- **Invariant placement:** at admission.

```vessel
V 3
T 5
M
C *
C 1 1
C 1 0
C 1 0
P 1-2 1
P 0-3 1 ?L0:0
P 3-0 1 ?L0:+
L n2 0
O L0 c3
```

## P077 — AND-Gate (Conjunctive Interlock / Veto) [Blind: S064]
- **Source:** `claude`
- **Essence:** One passage needs every permission at once, so a single dissent vetoes it.
- **Composition elements inside:** P072 Valve with three certain gates.
- **Invariant placement:** at admission.

```vessel
V 3
T 4
M
C 4 4
C 4 0
P 0-1 1 ?L0:+ ?L1:+ ?L2:+
L {+}
L {+}
L {-}
O c1
```

## P078 — OR-Gate (Parallel Redundant Admission) [Blind: S046]
- **Source:** `claude`
- **Essence:** Two parallel passages between the same ends are gated on different conditions, so flow happens whenever either holds.
- **Composition elements inside:** two P072 Valves in parallel.
- **Invariant placement:** at admission.

```vessel
V 3
T 4
M
C 4 4
C 4 0
P 0-1 1 ?L0:+
P 0-1 1 ?L1:+
L {-}
L {+}
O c1
```

## P079 — Window-Gate (Bandpass Valve) [Blind: S031]
- **Source:** `claude`
- **Essence:** A conduit is open only while a sensed level is inside a band, shutting both below and above it.
- **Composition elements inside:** P072 Valve on a banded word (P157 Tolerance).
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 9 0
C 9 9
C 9 0
P 0-1 1
P 2-3 1 ?L0:0
L n1 3 1
O L0 c3
```

## P080 — Quorum Gate (Threshold-Count Enable) [Blind: S036]
- **Source:** `claude`
- **Essence:** Release waits until enough separate contributors have arrived; it counts voices, not volume.
- **Composition elements inside:** P034 Merge of contributors + P089 Threshold Cliff on the tally + P072 Valve.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 1 1
C 1 1
C 1 0
C 3 0
C 5 5
C 5 0
P 0-3 1
P 1-2 1
P 2-3 1
P 4-5 1 ?L0:0,+
L n3 2
O L0 c5
```

## P081 — Amplifier (Low-Power Wide Gate) [Blind: S075]
- **Source:** `claude`
- **Essence:** A single small control unit gates a wide passage, so a little control moves a lot of material.
- **Composition elements inside:** P072 Valve (wide) + P005 Sink on the control.
- **Invariant placement:** at admission.

```vessel
V 3
T 4
M
C 20 20
C 20 0
C 1 1
C *
P 0-1 5 ?L0:+
P 2-3 1
L n2 0
O L0 c1
```

## P082 — Flush (Commanded Emptying) [Blind: S098]
- **Source:** `claude`
- **Essence:** A brief signal opens a fast drain that empties part of a store on command, and the drain closes again when the signal drops.
- **Composition elements inside:** P072 Valve (wide) on a P104 Monostable Pulse.
- **Invariant placement:** at admission.

```vessel
V 3
T 5
M
C 8 8
C *
C 1 0
C 1 1
P 3-2 1
P 2-1 1
P 0-1 3 ?L0:+
L n2 0
O L0 c0
```

## P083 — Backpressure Stop (Self-Halting Refusal) [Blind: S088]
- **Source:** `claude`
- **Essence:** The first refusal on a blocked passage trips a flag that gates the passage off, so it stops pushing against the wall.
- **Composition elements inside:** P013 Wall + P095 Trip-Wire on its own pressure + P075 Inhibitor.
- **Invariant placement:** at admission (after the first refusal).

```vessel
V 3
T 5
M
C 5 5
C 1 1
C *
C 1 1
C 1 0
P 0-1 1 ?L1:0
P~ 3-4 1 ^L0:+
L b0 0
L n4 0
O L0 L1
```

## P084 — Scarcity Throttle (Proactive Headroom Gate) [Blind: S157]
- **Source:** `claude`
- **Essence:** A feeder gated on downstream headroom pauses before the target fills, so refusal pressure never appears.
- **Composition elements inside:** P004 Inlet + P072 Valve on P127 Margin.
- **Invariant placement:** at admission (before saturation).

```vessel
V 3
T 8
M
C *
C 3 0
C *
P 0-1 2 ?L0:+
P 1-2 1
L m1 1
L b0 0
O L0 L1 c1
```

## P085 — Low-Water Cutoff (Reserve Floor) [Blind: S054]
- **Source:** `claude`
- **Essence:** A drain flows only while the store is above a protected floor, so a standing reserve is always kept.
- **Composition elements inside:** P005 Sink + P072 Valve on P126 Gauge.
- **Invariant placement:** at admission (the floor).

```vessel
V 3
T 6
M
C 6 6
C *
P 0-1 1 ?L0:+
L n0 2
O L0 c0
```

## P086a — Spillway (Revocable Headroom Weir) [Blind: S028]
- **Source:** `agy`
- **Essence:** Once a basin reaches full capacity (`m1 = 0`), a revocable overflow outlet sheds excess while preserving the basin below and closes again if inflow drops.
- **Composition elements inside:** Margin (`P127`) + revocable Valve (`P072`) into overflow sink.
- **Invariant placement:** at admission (overflow runs strictly while headroom is 0).
- **Variant note:** Revocable crest weir discharging excess while above crest and closing again below it.

```vessel
V 3
T 6
M
C *
C 3 0
C 6 0
P 0-1 2
L m1 0
P 1-2 2 ?L0:0
O c1 c2 L0
```

## P086b — Spillway (Overflow Weir) [Blind: S166]
- **Source:** `claude`
- **Essence:** Once a basin has no room left, an overflow route is grown and stays, shedding excess while the basin stays full.
- **Composition elements inside:** P004 Inlet + P094 Set-Latch triggered by P127 Margin at zero.
- **Invariant placement:** by construction once recruited.
- **Variant note:** Permanent crest-recruited spillway (P~) that stays open once recruited at capacity.

```vessel
V 3
T 8
M
C *
C 3 0
C 9 0
P 0-1 1
P~ 1-2 1 ^L0:0
L m1 0
O L0 c2
```

## P087 — Relief Valve (Pressure-Gated Release) [Blind: S192]
- **Source:** `claude`
- **Essence:** A release runs only while inflow is being refused, holding the store at its limit; it is a gate, not a break, so it shuts when refusal stops.
- **Composition elements inside:** P013 Wall on the inflow + P072 Valve on its pressure.
- **Invariant placement:** at admission (revocable).

```vessel
V 3
T 8
M
C *
C 3 0
C *
P 0-1 2
P 1-2 1 ?L0:+
L b0 0
O L0
```

## P088 — Rupture (Weak-Link Fracture) [Blind: S125]
- **Source:** `claude`
- **Essence:** Pressure on a restraint breaks it open for good, and the held load escapes through the fracture.
- **Composition elements inside:** P013 Wall + P094 Set-Latch (wide) triggered by pressure.
- **Invariant placement:** by construction once broken (irreversible).

```vessel
V 3
T 4
M
C 6 6
C 1 1
C *
P 0-1 1
P~ 0-2 6 ^L0:+
L b0 0
O L0 c0
```

## P089 — Threshold Cliff (Exact Regime Change) [Blind: S093]
- **Source:** `codex`
- **Essence:** Nothing happens until a level crosses a sharp zero-band mark, cleanly separating below, at, and above by a single unit.
- **Composition elements inside:** Exact zero-band comparator gates a second action at the first detectable crossing
- **Invariant placement:** at admission

```vessel
V 3
T 6
M
C *
C 4 0
C 1 1
C 1 0
P 0-1 1
P 2-3 1 ?L0:+
L n1 2
O L0 c3
```

## P090 — Hysteresis Band (Schmitt Trigger) [Blind: S009]
- **Source:** `agy`
- **Essence:** Inside a quiet band the read remembers which edge it entered by (`-0` vs `+0`), so switching on and switching off occur at different levels.
- **Composition elements inside:** banded Gauge (`P126`, resolution 1) + edge-gated flush/refill loop.
- **Invariant placement:** by construction (ODV approach-edge memory keeps `-0` and `+0` distinct inside `[2..4]`).

```vessel
V 3
T 10
M
C *
C 6 0
C *
P 0-1 1 ?L0:-,-0
P 1-2 1 ?L0:+,+0
L n1 3 1
O c1 L0
```

## P091 — Approach-Edge Memory (Rising vs. Falling Read) [Blind: S069]
- **Source:** `claude`
- **Essence:** The same level reads `-0` while rising through a band and `+0` while falling back through it.
- **Composition elements inside:** P047 Lever filling then draining a vessel + a banded landmark.
- **Invariant placement:** n/a (a read with memory).

```vessel
V 3
T 12
M
C 6 0
C 6 6
C 8 8
C *
P 1-0 1 @L0
P 2-3 1
L n2 4
L n0 2 1
O L1 c0
```

## P092 — Edge-Selective Gate (Directional-Band Switch) [Blind: S110]
- **Source:** `claude`
- **Essence:** At a mark the gate fires only when the level arrives from below, holding the level there; arriving from above it would not.
- **Composition elements inside:** P004 Inlet + a valve on one approach edge.
- **Invariant placement:** at admission (edge-sensitive).

```vessel
V 3
T 6
M
C *
C 9 0
C 9 0
P 0-1 1
P 1-2 1 ?L0:-0
L n1 3
O L0 c2
```

## P093 — Sampled Jump (Leap) [Blind: S001]
- **Source:** `claude`
- **Essence:** A transfer carries a read from below a mark to above it without ever sampling it at the mark, and the skipped crossing is recorded as evidence.
- **Composition elements inside:** P004 Inlet wider than the mark's resolution.
- **Invariant placement:** n/a (evidence).

```vessel
V 3
T 3
M
C *
C 9 0
P 0-1 2
L n1 3
O L0
```

## P094 — Set-Latch (One-Shot Permanent Recruitment) [Blind: S106]
- **Source:** `claude`
- **Essence:** Once a trigger fires, a spare route is recruited and stays active after the trigger has gone.
- **Composition elements inside:** P004 Inlet + a spare drain recruited by P126 Gauge.
- **Invariant placement:** by construction once recruited.

```vessel
V 3
T 8
M
C *
C 9 0
C *
P 0-1 1
P~ 1-2 2 ^L0:+
L n1 2
O L0
```

## P095 — Trip-Wire (Passage-Triggered Alarm) [Blind: S055]
- **Source:** `claude`
- **Essence:** Passing a milestone irreversibly moves a flag unit, so the passage is remembered as material.
- **Composition elements inside:** P024 Ordered Path + P094 Set-Latch moving a P001 flag.
- **Invariant placement:** by construction (irreversible).

```vessel
V 3
T 5
M
C 1 1
C 1 0
C 1 0
C 1 1
C 1 0
P 0-1 1
P 1-2 1
P~ 3-4 1 ^L0:+
L @1
O L0 c4
```

## P096 — Memory Bit (SR-Latch / Bistable State) [Blind: S193]
- **Source:** `claude`
- **Essence:** A token sits in one of two positions; a set pulse moves it over, a later reset pulse moves it back, and between pulses the state holds.
- **Composition elements inside:** P001 token + two P072 Valves on two P104 pulses (one through a P103 Delay Line).
- **Invariant placement:** by construction (one token, two places).

```vessel
V 3
T 6
M
C 1 1
C 1 0
C *
C 1 1
C 1 1
C 1 0
C 1 0
P 3-2 1
P 0-1 1 ?L0:+
P 1-0 1 ?L1:+
P 4-5 1
P 5-6 1
P 6-2 1
L n3 0
L n6 0
L n1 n0
O L2
```

## P097 — Peak-Hold (High-Water Ratchet) [Blind: S022]
- **Source:** `claude`
- **Essence:** A companion store climbs whenever a fluctuating signal exceeds it and never drains back, keeping the highest level seen.
- **Composition elements inside:** P091's rising-then-falling signal + P004 Inlet gated on P128 Comparator (signal above peak).
- **Invariant placement:** by construction (no drain on the peak).

```vessel
V 3
T 12
M
C 6 0
C 6 6
C 8 8
C *
C 9 0
P 1-0 1 @L0
P 2-3 1
P 3-4 1 ?L1:+
L n2 4
L n0 n4
O c0 c4
```

## P098 — Pulse-Triggered Release (Decoupled Trigger) [Blind: S174]
- **Source:** `claude`
- **Essence:** A transient word from another structure opens a payload passage; no trigger stock enters the payload, only the word crosses the seam.
- **Composition elements inside:** P104 Monostable Pulse published + P184 Word Socket + P072 Valve.
- **Invariant placement:** at admission.

```vessel
V 3
T 5
M
C 1 1
C 1 0
C *
P 0-1 1
P 1-2 1
L n1 0
O L0
M
C 6 6
C 6 0
K 0.0
P 0-1 3 ?K0:+
O c1
```

## P099 — Load-Adding Trigger (*Last Straw* Atom) [Blind: S181]
- **Source:** `claude`
- **Essence:** A one-unit event lands on a store already at its limit, pushes it past the mark, and recruits a catastrophic release.
- **Composition elements inside:** P023 Conduit of the event into the load + P089 Threshold Cliff + P088 Rupture.
- **Invariant placement:** by construction once released.

```vessel
V 3
T 5
M
C 9 5
C 1 1
C *
P 1-0 1
P~ 0-2 9 ^L0:+
L n0 5
O L0 c0
```

## P100 — Restraint-Opening Trigger (*Spark* Atom) [Blind: S151]
- **Source:** `claude`
- **Essence:** A one-unit event drops into a separate latch cell that opens the restraint on a full store, giving the same release without adding load.
- **Composition elements inside:** P023 Conduit of the event into a latch + P072 Valve (wide) on the latch.
- **Invariant placement:** at admission (the restraint).

```vessel
V 3
T 5
M
C 9 5
C 1 1
C 1 0
C *
P 1-2 1
P 0-3 9 ?L0:+
L n2 0
O L0 c0
```

## P101 — Dwell (Settled Stay) [Blind: S048]
- **Source:** `claude`
- **Essence:** A settled stay word keeps an occupant in place quietly: no offer is made, so no refusal pressure appears.
- **Composition elements inside:** P023 Conduit with its use held at a stay word.
- **Invariant placement:** by construction (no offer).

```vessel
V 3
T 4
M
C 1 1
C 1 0
P 0-1 1 @L0
L {-0}
L b0 0
O c0 L1
```

## P102 — Wait Timer (Unmet-Run Meter) [Blind: S042]
- **Source:** `claude`
- **Essence:** While a traveler waits at a gate whose release port is open, the goal "gone through" stays unmet and its run counts the ticks, crossing a duration mark.
- **Composition elements inside:** P072 Valve on a formal socket + P156 goal + a ledger landmark on its run.
- **Invariant placement:** pending (the release is owed).

```vessel
V 3
T 5
M
C 1 1
C 1 0
K ?
P 0-1 1 ?K0:+
L n1 0
G L0 +
L r0 3
O L1
```

## P103 — Delay Line (Shift Register) [Blind: S142]
- **Source:** `claude`
- **Essence:** A chain of capacity-1 cells delays what enters, and when packed it carries at most one unit every two ticks.
- **Composition elements inside:** P026 Serial Dependency repeated; the delay dominates.
- **Invariant placement:** by construction (start-of-tick room).

```vessel
V 3
T 8
M
C *
C 1 0
C 1 0
C 1 0
C 9 0
P 0-1 1
P 1-2 1
P 2-3 1
P 3-4 1
L n4 0
O L0 c4
```

## P104 — Monostable Pulse (Single-Tick Flash) [Blind: S169]
- **Source:** `claude`
- **Essence:** One token passes once through a middle site into a sink, making that site active for exactly one tick.
- **Composition elements inside:** P026 chain ending in P003 Outside.
- **Invariant placement:** by construction (one token).

```vessel
V 3
T 4
M
C 1 1
C 1 0
C *
P 0-1 1
P 1-2 1
L n1 0
O L0
```

## P105 — Toggle (Flip-Flop / 1-Bit Clock) [Blind: S164]
- **Source:** `claude`
- **Essence:** A single unit levelled between two sites can never settle, so it flips every tick and makes a square-wave clock.
- **Composition elements inside:** P054 Balance with an odd total of one (it hunts forever).
- **Invariant placement:** by construction (one unit, one comparison).

```vessel
V 3
T 6
M
C 1 1
C 1 0
P 0-1 1 @L0
L n0 n1
L n0 0
O L1
```

## P106 — Countdown (Fuse / One-Shot Timer) [Blind: S173]
- **Source:** `claude`
- **Essence:** A preloaded stock burns down steadily, and its running out fires a separate one-shot release.
- **Composition elements inside:** P005 Sink (the fuse) + P072 Valve (wide) on its emptiness.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 3 3
C *
C 5 5
C 5 0
P 0-1 1
P 2-3 5 ?L0:0
L n0 0
O L0 c3
```

## P107 — Pulse Divider (Prescaler) [Blind: S044]
- **Source:** `claude`
- **Essence:** A ratio passage turns every three incoming units into one outgoing pulse that flashes and drains.
- **Composition elements inside:** P004 Inlet + P016 Packet Conversion + P104 pulse site.
- **Invariant placement:** by construction (the ratio).

```vessel
V 3
T 9
M
C *
C 3 0
C 1 0
C *
P 0-1 1
P 1-2 1 3:1
P 2-3 1
L n2 0
O L0
```

## P108 — Accumulator (Discrete Pulse Counter) [Blind: S016]
- **Source:** `codex`
- **Essence:** A non-leaking store integrates incoming pulses up to a target count mark.
- **Composition elements inside:** Periodic source gate, nonleaking accumulator and target landmark
- **Invariant placement:** by construction

```vessel
V 3
T 8
M
C 1 1
C 1 0
C *
C 4 0
P 0-1 1
P 1-0 1
P 2-3 1 ?L0:+
L n0 0
L n3 3
O c3 L1
```

## P109 — Timeout (Unmet-Target Escalator) [Blind: S027]
- **Source:** `claude`
- **Essence:** If a wanted state stays unmet for long enough, a fallback runs.
- **Composition elements inside:** P156 goal + run-ledger landmark + P072 Valve (wide) to the fallback.
- **Invariant placement:** pending, escalated at admission.

```vessel
V 3
T 6
M
C *
C 9 0
C 5 5
C 5 0
L n1 3
G L0 +
L r0 3
P 2-3 5 ?L1:0,+
O G0 L1 c3
```

## P110a — Watchdog (Dead-Man's Switch / Heartbeat Timeout) [Blind: S099]
- **Source:** `claude`
- **Essence:** A draining timer is topped up by heartbeats; when the heartbeats stop, the timer empties and an alarm is recruited.
- **Composition elements inside:** P006 Leak (the timer) + P004 heartbeat feed + P094 Set-Latch on emptiness.
- **Invariant placement:** at admission (material timer).
- **Variant note:** Material-reservoir watchdog refilled by heartbeats; draining to empty trips the alarm.

```vessel
V 3
T 9
M
C 2 2
C *
C 3 3
C 1 1
C 1 0
P 0-1 1
P 2-0 1
P~ 3-4 1 ^L0:0
L n0 0
O L0 c4
```

## P110b — Watchdog (Dead-Man's Switch / Heartbeat Timeout) [Blind: S143]
- **Source:** `claude`
- **Essence:** A goal wants a heartbeat present; while beats keep coming its unmet run resets, and once they stop the run grows until an alarm is recruited.
- **Composition elements inside:** P104 pulses + P156 goal + run ledger + P094 Set-Latch.
- **Invariant placement:** pending (knowledge ledger).
- **Variant note:** Goal-run ledger watchdog (L r0 3) where heartbeats reset consecutive misses without clock stock.

```vessel
V 3
T 10
M
C 2 2
C 1 0
C *
C 1 1
C 1 0
P 0-1 1
P 1-2 1
L n1 0
G L0 +
L r0 3
P~ 3-4 1 ^L1:0,+
O G0 c4
```

## P111 — Refractory Period (Cooldown Gate) [Blind: S053]
- **Source:** `claude`
- **Essence:** Each firing sends a token through a recovery loop, and the actuator cannot fire again until the loop has cleared.
- **Composition elements inside:** P103 Delay Line as recovery + P075 Inhibitors on its cells.
- **Invariant placement:** at admission.

```vessel
V 3
T 9
M
C 5 5
C 1 0
C 1 0
C 9 0
P 0-1 1 ?L0:0 ?L1:0
P 1-2 1
P 2-3 1
L n1 0
L n2 0
O c3
```

## P112 — Relaxation Oscillator (Sawtooth Clock) [Blind: S067]
- **Source:** `claude`
- **Essence:** A slow fill and a faster drain gated on the upper band edge make the level climb, crash, and climb again.
- **Composition elements inside:** P004 Inlet + P090 Hysteresis Band driving its own flush; the cycle dominates.
- **Invariant placement:** n/a (self-sustaining).

```vessel
V 3
T 20
M
C *
C 9 0
P 0-1 1
P 1-0 3 ?L0:+,+0
L n1 5 2
O L0
```

## P113 — Leaky Integrator (Subthreshold Bleed & Spike) [Blind: S021]
- **Source:** `claude`
- **Essence:** Charge flows in faster than it bleeds out, climbs to a threshold, and fires a spike that resets it.
- **Composition elements inside:** P004 Inlet + P006 Leak + P089 Threshold Cliff driving a P082 Flush.
- **Invariant placement:** n/a.

```vessel
V 3
T 12
M
C *
C 9 0
C *
C 99 0
P 0-1 2
P 1-2 1
P 1-3 9 ?L0:+
L n1 4
O L0 c3
```

## P114 — Reusable Permit (Static Catalyst) [Blind: S015]
- **Source:** `claude`
- **Essence:** A held enabler lets a conversion run, and is never consumed by it.
- **Composition elements inside:** P023 Conduit + P072 Valve on an untouched presence.
- **Invariant placement:** at admission.

```vessel
V 3
T 5
M
C 4 4
C 4 0
C 1 1
P 0-1 1 ?L0:+
L n2 0
O L0 c1
```

## P115 — Consumed Enable (One-Shot Permit) [Blind: S178]
- **Source:** `claude`
- **Essence:** Spending a single permit enables an action once; the permit lands on its spent side and the action stops.
- **Composition elements inside:** P072 Valve + P023 Conduit moving the permit, both acting in one tick.
- **Invariant placement:** by construction (one permit).

```vessel
V 3
T 4
M
C 4 4
C 4 0
C 1 1
C 1 0
P 0-1 1 ?L0:+
P 2-3 1
L n2 0
O c1 c3
```

## P116 — Catalyst Loop (Turnover Enzyme Cycle) [Blind: S123]
- **Source:** `claude`
- **Essence:** An enabler is taken into a complex and released with each conversion, so it cycles and is never spent.
- **Composition elements inside:** P036 Loop of the enabler + P114 Permit on the complex.
- **Invariant placement:** by construction (one enabler).

```vessel
V 3
T 8
M
C 6 6
C 6 0
C 1 1
C 1 0
P 2-3 1 ?L0:+
P 0-1 1 ?L1:+
P 3-2 1 ?L1:+
L n0 0
L n3 0
O c1 c2
```

## P117a — Fee Turnstile (1-for-1 Spend-to-Pass) [Blind: S052]
- **Source:** `claude`
- **Essence:** Each passage consumes one token from a separate fee supply, and the next passage waits until that token is paid.
- **Composition elements inside:** two P072 Valves keyed on the comparison of passed vs paid (P128).
- **Invariant placement:** at admission (pay-per-pass).
- **Variant note:** Alternating progress-comparator fee turnstile enforcing 1-for-1 passage against paid tokens.

```vessel
V 3
T 8
M
C 4 4
C 4 0
C 3 3
C 3 0
P 0-1 1 ?L0:+ ?L1:0
P 2-3 1 ?L1:+
L n2 0
L n1 n3
O c1 c3
```

## P117b — Fee Turnstile (Single-Machine Paired Gate) [Blind: S011]
- **Source:** `agy`
- **Essence:** Each admitted passage consumes one token from a separate fee supply, locking again until the next token is paid.
- **Composition elements inside:** Rendezvous-style mutual presence gates (`P069`) across fee slot and traveler lane.
- **Invariant placement:** at admission (fee and traveler advance 1-for-1 only when both are present).
- **Variant note:** Lockstep paired-spend fee turnstile requiring simultaneous fee and traveler readiness.

```vessel
V 3
T 6
M
C 2 2
C 3 0
C 3 3
C 3 0
L n0 0
L n2 0
P 0-1 1 ?L0:+ ?L1:+
P 2-3 1 ?L0:+ ?L1:+
O c0 c1 c3 L0
```

## P118 — Token Bucket (Burst-Capped Rate Limiter) [Blind: S186]
- **Source:** `claude`
- **Essence:** A full bucket of permits allows a burst, then permits refill at a steady rate and throughput settles to that rate.
- **Composition elements inside:** P115 Consumed Enable drawing from a P002 bucket refilled by a P103 rate source.
- **Invariant placement:** at admission (a permit per pass).

```vessel
V 3
T 10
M
C 9 9
C 9 0
C 3 3
C *
C 1 0
P 0-1 1 ?L0:+
P 2-3 1 ?L0:+
P 3-4 1
P 4-2 1
L n2 0
O c1 c2
```

## P119 — Empty-Triggered Refill [Blind: S204]
- **Source:** `claude`
- **Essence:** Draining to empty opens a refill feed, which shuts again as soon as stock is held.
- **Composition elements inside:** P005 Sink + P072 Valve on emptiness.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C 3 2
C *
P 0-1 1
P 1-0 2 ?L0:0
L n0 0
O L0 c0
```

## P120 — Snowball (Autocatalysis / Self-Amplifying Growth) [Blind: S150]
- **Source:** `claude`
- **Essence:** Each mark the pool passes opens another inflow, so the more it holds, the faster it grows.
- **Composition elements inside:** three P004 Inlets on staggered P089 Threshold Cliffs.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C *
C 20 1
P 0-1 1 ?L0:+
P 0-1 1 ?L1:+
P 0-1 1 ?L2:+
L n1 0
L n1 2
L n1 4
O L0 c1
```

## P121 — Tipping Point (Unstable Equilibrium) [Blind: S087]
- **Source:** `claude`
- **Essence:** Above a mark the level grows and below it shrinks, so any departure from the mark runs away.
- **Composition elements inside:** P004 Inlet + P005 Sink on complementary sides of one P126 Gauge.
- **Invariant placement:** n/a.

```vessel
V 3
T 8
M
C *
C 9 4
P 0-1 1 ?L0:+
P 1-0 1 ?L0:-
L n1 3
O L0 c1
```

## P122 — Contagion Step (Contact-Gated Conversion) [Blind: S153]
- **Source:** `claude`
- **Essence:** Members of a fixed population convert only by contact with already-converted members; with no seed nothing would happen.
- **Composition elements inside:** P023 Conduit between two pools + P114 Permit on the receiving pool.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C 6 5
C 6 1
P 0-1 1 ?L0:+
L n1 0
O c0 c1
```

## P123 — Consumer-Harvest Step (Metabolic Feeding) [Blind: S034]
- **Source:** `claude`
- **Essence:** A consumer harvests a resource only while it is alive and pays a steady metabolic bleed; when the resource is gone, the consumer wastes away.
- **Composition elements inside:** P122-style gated harvest + P006 Leak.
- **Invariant placement:** at admission.

```vessel
V 3
T 10
M
C 5 5
C 6 2
C *
P 0-1 1 ?L0:+
P 1-2 1
L n1 0
O L0 c0 c1
```

## P124 — Cascade (Departure-Driven Run / Reserve Panic) [Blind: S188]
- **Source:** `claude`
- **Essence:** Each wave of withdrawal is set off by how much has already left, so outflow feeds on its own history.
- **Composition elements inside:** three P005 drains on staggered P089 cliffs over the departed total.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C 12 12
C 12 0
P 0-1 1
P 0-1 1 ?L0:0,+
P 0-1 1 ?L1:0,+
L n1 2
L n1 5
O L0 L1 c0
```

## P125 — Depletion Exhaustion (Finite-Resource Burnout) [Blind: S160]
- **Source:** `claude`
- **Essence:** An unreplenished pool drains to empty and then stays in permanent shortfall.
- **Composition elements inside:** P005 Sink + P130 Starvation Witness.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C 3 3
C *
P 0-1 1
L n0 0
L d0 0
O L0 L1
```

## P126 — Gauge (Threshold Comparator) [Blind: S195]
- **Source:** `claude`
- **Essence:** A count is read against a fixed mark as below, at or above it.
- **Composition elements inside:** irreducible (one landmark).
- **Invariant placement:** n/a.

```vessel
V 3
T 4
M
C *
C 9 0
P 0-1 1
L n1 2
O L0
```

## P127 — Margin (Room Gauge) [Blind: S017]
- **Source:** `claude`
- **Essence:** The room left before a site is full is read against a mark: a near-full warning independent of the contents.
- **Composition elements inside:** irreducible (a landmark on room).
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C *
C 5 0
P 0-1 1
L m1 2
O L0
```

## P128 — Relative Comparator (Inventory Ordering) [Blind: S191]
- **Source:** `claude`
- **Essence:** One count is read against another as below, equal or above, without subtracting.
- **Composition elements inside:** irreducible (a landmark with an atom mark).
- **Invariant placement:** n/a.

```vessel
V 3
T 5
M
C 9 3
C 9 5
C *
P 2-0 1
L n0 n1
O L0
```

## P129 — Pressure Witness (Target Refusal Read) [Blind: S118]
- **Source:** `claude`
- **Essence:** The refused part of an offer shows target resistance, separately from what was accepted.
- **Composition elements inside:** P015 Pinch with an offer wider than the room.
- **Invariant placement:** n/a (a witness).

```vessel
V 3
T 4
M
C 9 9
C 2 1
C *
P 0-1 3
P 1-2 1
L b0 0
O L0 c1
```

## P130 — Starvation Witness (Shortfall / Debt Meter) [Blind: S198]
- **Source:** `claude`
- **Essence:** An open passage whose source cannot fill its width shows the shortfall directly as debt.
- **Composition elements inside:** P005 Sink run dry.
- **Invariant placement:** n/a (a witness).

```vessel
V 3
T 5
M
C 2 2
C *
P 0-1 1
L d0 0
O L0
```

## P131 — Simultaneous Debt and Pressure [Blind: S035]
- **Source:** `claude`
- **Essence:** One passage can have its affordable offer refused at a full target and still owe the rest of its width, so pressure and debt read together without cancelling.
- **Composition elements inside:** P129 + P130 on the same pipe.
- **Invariant placement:** n/a.

```vessel
V 3
T 3
M
C 1 1
C 1 1
P 0-1 3
L b0 0
L d0 0
O L0 L1
```

## P132 — Option-Point Sensor (Opportunity vs. Affordability) [Blind: S109]
- **Source:** `claude`
- **Essence:** One site counts its exits with room and, separately, the exits its stock can actually pay for.
- **Composition elements inside:** P029 Junction + P016 Packet Conversion on one exit.
- **Invariant placement:** n/a.

```vessel
V 3
T 3
M
C 2 2
C 9 0
C 9 0
P 0-1 1
P 0-2 1 3:1
L o0 1
L q0 1
O L0 L1
```

## P133 — Shifted Perspective (Dual Anchor Read) [Blind: S163]
- **Source:** `claude`
- **Essence:** Two landmarks anchored at different marks place the same stock on different sides without changing it.
- **Composition elements inside:** two P126 Gauges on one count.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C *
C 9 0
P 0-1 1
L n1 2
L n1 5
O L0 L1
```

## P134 — Dual Perspective (Two Observers, One Reality) [Blind: S082]
- **Source:** `claude`
- **Essence:** One site and its publication are watched by two separate observers, one reading the count against its own mark and one reading the published word from the opposite orientation.
- **Composition elements inside:** P177 Read-Only Remote Observer + P053 Mirror on one P174 publication.
- **Invariant placement:** by construction (readers never take).

```vessel
V 3
T 5
M
C *
C 9 0
P 0-1 1
L n1 2
O c1 L0
M
C 0.0
L n0 3
O L0
M -
K 0.1
O K0
```

## P135 — Overlapping Bands (Shared-Zone Ambiguity) [Blind: S165]
- **Source:** `claude`
- **Essence:** Two coarse marks whose bands share a stretch both read "at" inside the overlap.
- **Composition elements inside:** two banded P126 Gauges.
- **Invariant placement:** n/a.

```vessel
V 3
T 8
M
C *
C 9 0
P 0-1 1
L n1 3 1
L n1 4 1
O L0 L1
```

## P136 — Scope Exclusion [Blind: S091]
- **Source:** `claude`
- **Essence:** An occupied site that no pipe connects to the path does not take part in the path's read.
- **Composition elements inside:** P024 Ordered Path + an isolated P001.
- **Invariant placement:** by construction (scope is connection).

```vessel
V 3
T 3
M
C 1 1
C 1 0
C 1 0
C 1 1
P 0-1 1
P 1-2 1
L @1
L n3 0
O L0 L1
```

## P137 — Mixed-Side Ambiguity [Blind: S155]
- **Source:** `claude`
- **Essence:** Occupants on both sides of a milestone stop the path read from collapsing to one side until they line up.
- **Composition elements inside:** P024 Ordered Path with two occupants.
- **Invariant placement:** n/a (refuses to invent a side).

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
C 1 1
P 0-1 1
P 1-2 1
P 2-3 1
L @1
O L0
```

## P138 — Cyclic-Order Refusal [Blind: S189]
- **Source:** `claude`
- **Essence:** A circulating occupant stays plainly visible while a linear path read over its cycle refuses to invent an order (`?`).
- **Composition elements inside:** P036 Loop + a path landmark + P126 occupancy read.
- **Invariant placement:** n/a.

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 2-0 1
L @0
L n0 0
O L0 L1
```

## P139 — Observation Fanout [Blind: S179]
- **Source:** `claude`
- **Essence:** One unconsumed sample gates several separate passages at once.
- **Composition elements inside:** one P126 read feeding two P072 Valves.
- **Invariant placement:** at admission.

```vessel
V 3
T 4
M
C 1 1
C 3 3
C 3 0
C 3 3
C 3 0
P 1-2 1 ?L0:+
P 3-4 1 ?L0:+
L n0 0
O c0 c2 c4
```

## P140 — Complementary Readout [Blind: S025]
- **Source:** `claude`
- **Essence:** Two passages act on disjoint readings of the same observation: one while it is below or arriving, the other once it is past.
- **Composition elements inside:** P059-style complementary gates on a P126 read of a rising level.
- **Invariant placement:** at admission.

```vessel
V 3
T 6
M
C *
C 9 0
C 9 9
C 9 0
C 9 0
P 0-1 1
P 2-3 1 ?L0:-,-0
P 2-4 1 ?L0:+,+0
L n1 2
O L0 c3 c4
```

## P141 — Lane-Order Mapping (Permutation Transducer) [Blind: S172]
- **Source:** `claude`
- **Essence:** A middle structure swaps which lane goes where, so a receiver sees a peer's words in its own order.
- **Composition elements inside:** two P186 Snapshot Relays reordered on one port.
- **Invariant placement:** by construction (the correspondence).

```vessel
V 3
T 6
M
C *
C 6 0
P 0-1 1
L n1 1
L n1 4
O L0 L1
M
K 0.0
K 0.1
O K1 K0
M
C 3 0
C *
K 1.0
P 1-0 1 ?K0:+
```

## P142 — Word-to-Route Mapping (3-Way Classifier) [Blind: S071]
- **Source:** `claude`
- **Essence:** The three regions of one read (below, at, above) route a store into three separate bins.
- **Composition elements inside:** three P072 Valves partitioning one banded P126 read.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 9 0
C 9 9
C 9 0
C 9 0
C 9 0
P 0-1 1
P 2-3 1 ?L0:-
P 2-4 1 ?L0:0
P 2-5 1 ?L0:+
L n1 3 1
O L0 c3 c4 c5
```

## P143 — Cross-Seam Shadow Map (Isomorphic State Mirror) [Blind: S056]
- **Source:** `claude`
- **Essence:** A follower reads a leader's exported site without taking it and steers its own site with a goal on the difference, keeping a live shadow copy.
- **Composition elements inside:** P177 Read-Only Remote Observer + P128 Comparator + P165 Servo.
- **Invariant placement:** n/a (a tracking loop).

```vessel
V 3
T 8
M
C *
C 9 0
P 0-1 1
O c1
M
C 0.0
C 9 0
C *
L n1 n0
G L0 0
P 2-1 1 @G0
O c1 G0
```

## P144 — Open Hypothesis (Complete Uncertainty `?`) [Blind: S072]
- **Source:** `claude`
- **Essence:** A word slot with no reading of its own holds every alternative open, and reopens each judgement until something constrains it.
- **Composition elements inside:** irreducible (one open landmark, carrier-free).
- **Invariant placement:** pending.

```vessel
V 3
T 2
M
L {}
O L0
```

## P145 — Restricted Support (Partial Constraint) [Blind: S130]
- **Source:** `claude`
- **Essence:** A word admits a subset of alternatives: enough to rule a case out with certainty, not enough to pick one.
- **Composition elements inside:** P144 narrowed by premise + P072 Valves of different strength on it.
- **Invariant placement:** at admission (only what is certain).

```vessel
V 3
T 3
M
C 3 3
C 3 0
C 3 0
P 0-1 1 ?L0:-,+
P 0-2 1 ?L0:+
L {-,+}
O L0 c1 c2
```

## P146 — Undetermined Edge [Blind: S020]
- **Source:** `claude`
- **Essence:** A reading known to be at a mark, with no evidence of which side it came from, keeps both edges open, so a gate on either edge stays shut.
- **Composition elements inside:** P126 Gauge first read exactly at its mark + an edge-specific valve.
- **Invariant placement:** at admission (refuses to invent an edge).

```vessel
V 3
T 3
M
C 9 3
C 9 0
P 0-1 1 ?L0:-0
L n0 3
O L0
```

## P147a — Absent-Peer Unknown (`?`) [Blind: S203]
- **Source:** `claude`
- **Essence:** An unplugged peer reads as unread, never as zero: a certain gate on it stays shut and a possible gate opens.
- **Composition elements inside:** formal socket (`K ?`) + P074 Certain-vs-Possible Fork.
- **Invariant placement:** at admission.
- **Variant note:** Formal unplugged control socket K ? reading unread (?) rather than zero.

```vessel
V 3
T 4
M
C *
C 6 0
C 6 0
K ?
P 0-1 1 ?K0:-
P 0-2 1 ?K0~-
O c1 c2
```

## P147b — Absent-Peer Unknown (`?`) [Blind: S190]
- **Source:** `codex`
- **Essence:** A formal unbound material input has no stock reading and leaves its attached pipe inactive.
- **Composition elements inside:** Formal unbound material input, skipped pipe and unread count distinguished from exterior
- **Invariant placement:** pending
- **Variant note:** Formal unplugged material proxy C ? contrasted directly against boundless exterior C *.

```vessel
V 3
T 5
M
C ?
C 2 0
C *
P 0-1 1
L n0 0
L n2 0
O L0 L1 c1
```

## P148 — Exact Agreement Inference (Transitive Join) [Blind: S108]
- **Source:** `claude`
- **Essence:** A three-role agreement narrows a role no one has read from two settled premises.
- **Composition elements inside:** P144 + two premise words + one join.
- **Invariant placement:** by construction (the join).

```vessel
V 3
T 2
M
L {-0}
L {}
L {+}
A L0 L1 L2
O L1
```

## P149 — Dynamic Inference Against a Moving Sample [Blind: S136]
- **Source:** `claude`
- **Essence:** A changing physical read narrows an open supposition on ticks when order decides it, and lets it reopen when order no longer does.
- **Composition elements inside:** P004 Inlet + P126 Gauge as the sample + P148 join.
- **Invariant placement:** pending (re-derived each judgement).

```vessel
V 3
T 5
M
C *
C 6 0
P 0-1 1
L n1 2
L {}
L {+}
A L0 L1 L2
O L1
```

## P150 — Landmark-Order Deduction (Relative Calibration) [Blind: S144]
- **Source:** `claude`
- **Essence:** While a moving stock sits strictly between two marks, the join deduces the order of the marks themselves.
- **Composition elements inside:** two P126 Gauges on one count + P148 join over an open mark-order role.
- **Invariant placement:** pending.

```vessel
V 3
T 7
M
C *
C 9 0
P 0-1 1
L n1 2
L n1 5
L {}
A L0 L1 L2
O L2
```

## P151 — Repeated Reference Binding [Blind: S149]
- **Source:** `claude`
- **Essence:** The same word fills two roles of one join, which forces the third role to the mark.
- **Composition elements inside:** P148 join with one word bound twice.
- **Invariant placement:** by construction.

```vessel
V 3
T 4
M
C *
C 9 0
P 0-1 1
L n1 2
L {}
A L0 L0 L1
O L1
```

## P152 — Multi-Join Cascade (Shared-Role Propagation) [Blind: S119]
- **Source:** `claude`
- **Essence:** Two joins share an open role, so a conclusion from the first feeds the second in the same judgement.
- **Composition elements inside:** two P148 joins chained through one shared role.
- **Invariant placement:** by construction.

```vessel
V 3
T 2
M
L {-0}
L {}
L {+}
L {}
L {-0}
A L0 L1 L2
A L4 L3 L1
O L1 L3
```

## P153 — Coarse-Detection Agreement [Blind: S138]
- **Source:** `synthesis`
- **Essence:** Evaluates the same premises ({-0}, {+0}) under exact (threshold 1) and coarse detection (threshold 2) joins side by side, exposing the wider support admitted at detection scale.
- **Composition elements inside:** word support, agreement join, ordered publication
- **Invariant placement:** pending

```vessel
V 3
T 2
M
L {-0}
L {}
L {+0}
L {}
A L0 L1 L2 1
A L0 L3 L2 2
O L1 L3
```

## P154 — Contradiction Detector (Exhausted Support `!`) [Blind: S004]
- **Source:** `codex`
- **Essence:** Incompatible premises or conflicting shared joins empty an open support to `!`, keeping the contradiction visible without crashing.
- **Composition elements inside:** word support, agreement join, ordered publication
- **Invariant placement:** pending

```vessel
V 3
T 6
M
L {+}
L {}
L {-}
L {-}
L {+}
A L0 L1 L2
A L3 L1 L4
O L1
```

## P155 — Nonconforming Relation Witness [Blind: S080]
- **Source:** `codex`
- **Essence:** An incompatible triple of settled physical samples reports failed agreement without overwriting or altering any physical sample.
- **Composition elements inside:** bounded stock, landmark read, agreement join, ordered publication
- **Invariant placement:** n/a

```vessel
V 3
T 6
M
C 2 1
L n0 0
L n0 2
L n0 3
A L0 L1 L2
O L0 L1 L2
```

## P156 — Passive Conformance Monitor [Blind: S205]
- **Source:** `claude`
- **Essence:** A goal that only judges reports whether a reading conforms, how far off it is, and which way it would have to move, without acting.
- **Composition elements inside:** P126 Gauge + a judging goal.
- **Invariant placement:** n/a (witness only).

```vessel
V 3
T 5
M
C *
C 9 0
P 0-1 1
L n1 3
G L0 +
O G0
```

## P157 — Tolerance Acceptance (Banded Conformance) [Blind: S196]
- **Source:** `claude`
- **Essence:** Within a band a deviation conforms and is not corrected; beyond it the same goal is unmet.
- **Composition elements inside:** banded P128 Comparator + judging goal.
- **Invariant placement:** n/a.

```vessel
V 3
T 9
M
C 9 5
C 9 0
C *
P 2-1 1
L n1 n0 1
G L0 0
O G0
```

## P158 — Latent Conformance (Undecided Satisfaction `?`) [Blind: S002]
- **Source:** `claude`
- **Essence:** An open support that straddles the wanted set leaves satisfaction undecided.
- **Composition elements inside:** P145 Restricted Support + judging goal.
- **Invariant placement:** pending.

```vessel
V 3
T 2
M
L {-,+}
G L0 +
O G0
```

## P159 — Ruled-Out Nonconformance Without Heading [Blind: S049]
- **Source:** `claude`
- **Essence:** A wanted set disjoint from a word-only support is certainly unmet, but with no count behind it there is no direction to move.
- **Composition elements inside:** P145 Restricted Support + judging goal.
- **Invariant placement:** n/a.

```vessel
V 3
T 2
M
L {-,-0}
G L0 +
O G0
```

## P160 — Conformance Gate (Norm-Compliant Admission) [Blind: S037]
- **Source:** `claude`
- **Essence:** A passage runs only while a monitored subject conforms to its norm band, and stops as soon as it leaves the band.
- **Composition elements inside:** P157 Tolerance goal + P072 Valve on its met word.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 9 0
C 9 9
C 9 0
P 0-1 1
P 2-3 1 ?G0:0
L n1 3 1
G L0 0
O G0 c3
```

## P161 — Non-Conformance Diverter (Conform vs. Deviate Split) [Blind: S209]
- **Source:** `claude`
- **Essence:** Stock goes to the conforming lane while the subject is within norm and to an exception lane whenever it is not.
- **Composition elements inside:** P160 + a complementary exception valve (P059 Switch on the goal word).
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 9 0
C 9 9
C 9 0
C 9 0
P 0-1 1
P 2-3 1 ?G0:0
P 2-4 1 ?G0:-,+
L n1 3 1
G L0 0
O G0 c3 c4
```

## P162 — Avoidance Goal (Repeller / Safety Boundary) [Blind: S007]
- **Source:** `codex`
- **Essence:** A goal wants a reading strictly outside a hazard region, flagging violation and steering an escape action whenever stock enters the forbidden zone.
- **Composition elements inside:** Hazard band and two-edged escape goal on a reversible actuator
- **Invariant placement:** at admission

```vessel
V 3
T 7
M
C *
C 8 4
P 0-1 1 @G0
L n1 4 1 -0
G L0 +,-
O c1 G0
```

## P163 — One-Sided Refill Correction [Blind: S170]
- **Source:** `claude`
- **Essence:** A deficit opens a feed; meeting the target, or exceeding it, keeps the feed shut.
- **Composition elements inside:** P005 consumer drain + goal + P072 Valve on the deficit word.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 9 4
C *
P 1-2 1
P 0-1 2 ?G0:+
L n1 3
G L0 0,+
O G0 c1
```

## P164 — Surplus Vent (One-Sided Drain / Homeostat) [Blind: S041]
- **Source:** `claude`
- **Essence:** Excess above a setpoint opens a faster drain, which shuts again at or below the setpoint.
- **Composition elements inside:** P004 Inlet + P085-style valve on the upper side.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 9 2
C *
P 0-1 1
P 1-2 2 ?L0:+
L n1 4
O L0 c1
```

## P165a — Bidirectional Servo (Goal Hand / Restoring Equilibrium) [Blind: S040]
- **Source:** `claude`
- **Essence:** One reversible actuator steps on a goal's error word, raising below target, lowering above it, and stopping once met.
- **Composition elements inside:** P047 Lever whose steering word is a goal's error (the goal hand).
- **Invariant placement:** n/a (restoring action).
- **Variant note:** Goal-hand bidirectional servo (@G0) steered directly by goal error.

```vessel
V 3
T 6
M
C 9 2
C 9 7
L n1 4
G L0 0
P 0-1 1 @G0
O G0 c1
```

## P165b — Bidirectional Servo (Goal Hand / Restoring Equilibrium) [Blind: S057]
- **Source:** `claude`
- **Essence:** Below the setpoint the level is raised and above it lowered, by two complementary gates on one gauge, so it returns to the mark.
- **Composition elements inside:** P004 Inlet + P005 Sink on complementary sides of one P126 Gauge.
- **Invariant placement:** n/a.
- **Variant note:** Goal-free restoring equilibrium via complementary inlet and drain gates on one gauge.

```vessel
V 3
T 8
M
C *
C 9 7
P 0-1 1 ?L0:-
P 1-0 1 ?L0:+
L n1 3
O L0 c1
```

## P166 — Route-Seeking Goal (Path-Guided Stepper) [Blind: S187]
- **Source:** `claude`
- **Essence:** A goal over a path milestone steps the traveler along the route until it is past the milestone, then stops.
- **Composition elements inside:** P024 Ordered Path + P165 goal hand on every link.
- **Invariant placement:** n/a.

```vessel
V 3
T 5
M
C 1 1
C 1 0
C 1 0
C 1 0
P 0-1 1 @G0
P 1-2 1 @G0
P 2-3 1 @G0
L @2
G L0 +
O L0 G0
```

## P167 — Regulated Pipeline (Downstream-Goal Coupling) [Blind: S104]
- **Source:** `claude`
- **Essence:** One downstream goal's error both gates intake and steers delivery, so the whole pipeline halts when the target is met.
- **Composition elements inside:** P026 chain + goal + P072 Valve and P165 hand sharing one error word.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C *
C 3 0
C 9 0
P 0-1 1 ?G0:+
P 1-2 1 @G0
L n2 2
G L0 +
O G0 c1 c2
```

## P168 — Option-Preserving Goal (Keep-Exits-Alive) [Blind: S197]
- **Source:** `claude`
- **Essence:** A goal on a site's live-exit count turns unmet the moment the last continuation fills.
- **Composition elements inside:** P132 Option-Point Sensor + judging goal.
- **Invariant placement:** n/a (a witness).

```vessel
V 3
T 4
M
C 9 9
C 1 0
C 1 0
P 0-1 1
P 0-2 1
L o0 0
G L0 +
O L0 G0
```

## P169 — Goal Conflict (Incompatible Objectives) [Blind: S077]
- **Source:** `claude`
- **Essence:** Two goals on the same read want disjoint regions, so at least one is always unmet and the tension stays exposed.
- **Composition elements inside:** two judging goals on one P126 Gauge.
- **Invariant placement:** n/a (permanent tension).

```vessel
V 3
T 6
M
C *
C 9 0
P 0-1 1
L n1 3
G L0 +
G L0 -
O G0 G1
```

## P170 — Gap Threshold (Graded Discrepancy) [Blind: S194]
- **Source:** `claude`
- **Essence:** A landmark on a goal's gap says whether the discrepancy is still severe, before the goal is met.
- **Composition elements inside:** judging goal + a ledger landmark on its gap.
- **Invariant placement:** n/a.

```vessel
V 3
T 7
M
C *
C 9 0
P 0-1 1
L n1 5
G L0 +
L g0 2
O L1 G0
```

## P171 — Meta-Goal (Completion Watcher) [Blind: S063]
- **Source:** `claude`
- **Essence:** A second goal judges whether the first goal's gap has reached zero, so completion is read apart from the raw quantity.
- **Composition elements inside:** judging goal + ledger landmark on its gap + a goal on that landmark.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C *
C 9 0
P 0-1 1
L n1 3
G L0 +
L g0 0
G L1 0
O G1
```

## P172 — Streak Reset [Blind: S167]
- **Source:** `claude`
- **Essence:** A goal's run of consecutive misses resets to zero each time a periodic visit satisfies it, so the streak never grows long.
- **Composition elements inside:** P036 Loop + judging goal on one site + a run landmark.
- **Invariant placement:** n/a.

```vessel
V 3
T 8
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1
P 2-0 1
L n0 0
G L0 +
L r0 2
O L1 G0
```

## P173 — Accumulated Shortfall (Cumulative-Stress Trip) [Blind: S132]
- **Source:** `claude`
- **Essence:** A goal's gaps add up over time; once the summed stress passes a limit, a relief route is recruited.
- **Composition elements inside:** judging goal + sum landmark + P094 Set-Latch relief.
- **Invariant placement:** by construction once recruited.

```vessel
V 3
T 6
M
C *
C 9 0
C 4 4
C *
P 0-1 1
L n1 3
G L0 +
L s0 5
P~ 2-3 4 ^L1:+
O L1 c2
```

## P174 — Ordered Port Publication [Blind: S207]
- **Source:** `synthesis`
- **Essence:** A boundary exports selected cells in a deliberate non-identity lane order (c2 before c0) while keeping c1 private, and a peer reads both lanes strictly by position.
- **Composition elements inside:** Bounded containers + positional port surface + read-only peer observer
- **Invariant placement:** by construction

```vessel
V 3
T 4
M
C 4 1
C 4 2
C 4 3
P 0-1 1
O c2 c0
M
C 0.0
C 0.1
L n0 n1
O L0
```

## P175 — Encapsulation (Port Projection) [Blind: S147]
- **Source:** `agy`
- **Essence:** An internal multi-site mechanism publishes only a coarse qualitative word (`O L0`), hiding raw counts and interior movement behind its port surface.
- **Composition elements inside:** Serial Dependency (`P026`) + Ordered Port Publication (`P174`) projecting to one coarse word.
- **Invariant placement:** by construction (internal cells are unexported).

```vessel
V 3
T 5
M
C 3 3
C 2 0
C 3 0
P 0-1 1
P 1-2 1
L n2 2
O L0
```

## P176 — Mixed Publication [Blind: S083]
- **Source:** `claude`
- **Essence:** One boundary exports an actual material site on one lane and its own interpretation of it on another.
- **Composition elements inside:** P174 with a cell lane and a word lane about the same cell.
- **Invariant placement:** n/a.

```vessel
V 3
T 4
M
C *
C 9 0
P 0-1 1
L n1 2
O c1 L0
```

## P177 — Read-Only Remote Observer (Non-Taking Proxy) [Blind: S096]
- **Source:** `claude`
- **Essence:** A peer reads another structure's exported site, at the same tick, without taking anything.
- **Composition elements inside:** proxy cell with no pipe + P126 Gauge.
- **Invariant placement:** by construction (a reader is not a taker).

```vessel
V 3
T 4
M
C 3 3
C 3 0
P 0-1 1
O c1
M
C 0.0
L n0 2
O L0
```

## P178 — One-Taker Handoff (Conserved Cross-Seam Transfer) [Blind: S117]
- **Source:** `claude`
- **Essence:** A single foreign consumer takes from an exported site, moving stock across the boundary in one shared settlement.
- **Composition elements inside:** proxy cell + P023 Conduit.
- **Invariant placement:** by construction (one taker, conservation).

```vessel
V 3
T 4
M
C 3 3
O c0
M
C 0.0
C 3 0
P 0-1 1
O c1
```

## P179 — Contested-Seam Refusal (Exclusive Claim Guard) [Blind: S045]
- **Source:** `claude`
- **Essence:** Only the first foreign taker of an exported site succeeds; a second is refused as data and never runs.
- **Composition elements inside:** two P178 handoffs on one site.
- **Invariant placement:** by construction (one taker).

```vessel
V 3
T 4
M
C 3 3
O c0
M
C 0.0
C 3 0
P 0-1 1
M
C 0.0
C 3 0
P 0-1 1
```

## P180 — Coexisting Reader & Taker [Blind: S154]
- **Source:** `claude`
- **Essence:** One exported site is drained by its one taker while a third structure watches it, read-only, without conflict.
- **Composition elements inside:** P178 + P177 on the same lane.
- **Invariant placement:** by construction.

```vessel
V 3
T 4
M
C 3 3
O c0
M
C 0.0
C 9 0
P 0-1 1
M
C 0.0
L n0 2
O L0
```

## P181 — Owner-Split Hub (Legal 1-to-2 Material Port) [Blind: S005]
- **Source:** `agy`
- **Essence:** An owner splits internal stock into distinct exported outlet sites (`O c1 c2`) so multiple downstream consumers each hold an uncontested taker claim.
- **Composition elements inside:** Fork (`P033`) + two uncontested One-Taker Handoffs (`P178a`).
- **Invariant placement:** by construction (owner arbitrates split locally and exports disjoint cells).

```vessel
V 3
T 6
M
C 2 2
C 1 0
C 1 0
P 0-1 1
P 0-2 1
O c1 c2
M
C 0.0
C 2 0
P 0-1 1
O c1
M
C 0.1
C 2 0
P 0-1 1
O c1
```

## P182 — Bidirectional Port Seam (Mutual Cross-Seam Exchange) [Blind: S176]
- **Source:** `agy+codex`
- **Essence:** Two peers each export a site and legally take from the other's export, performing conserved two-way exchange across a seam.
- **Composition elements inside:** two symmetric One-Taker Handoffs (`P178a`).
- **Invariant placement:** by construction (each exported cell has exactly one foreign taker; total stock conserved).

```vessel
V 3
T 4
M
C 4 2
C 1.0
P 1-0 1
L f0 0
O c0 L0
M
C 4 2
C 0.0
P 1-0 1
L f0 0
O c0 L0
```

## P183 — Cell Alias Overlap [Blind: S090]
- **Source:** `claude`
- **Essence:** Two published lanes name the same stock, not two copies, so readers on either lane see the same change at the same tick.
- **Composition elements inside:** P174 publishing one cell twice + two P177 observers.
- **Invariant placement:** by construction (one stock).

```vessel
V 3
T 4
M
C 4 4
C *
P 0-1 1
O c0 c0
M
C 0.0
L n0 2
O L0
M
C 0.1
L n0 2
O L0
```

## P184 — Word Socket (Read-Only Control Seam) [Blind: S073]
- **Source:** `claude`
- **Essence:** A consumer binds a socket to a peer's word lane and acts on it; the word crosses, nothing is taken.
- **Composition elements inside:** irreducible (one socket).
- **Invariant placement:** by construction (read-only).

```vessel
V 3
T 5
M
C *
C 5 0
P 0-1 1
L n1 1
O L0
M
C 4 0
C *
K 0.0
P 1-0 1 ?K0:+
O c0
```

## P185 — Signal Broadcast (1-to-Many Read Fan-Out) [Blind: S137]
- **Source:** `claude`
- **Essence:** One published word reaches many receivers, each acting on it in its own way, with no contention.
- **Composition elements inside:** several P184 sockets on one lane.
- **Invariant placement:** by construction.

```vessel
V 3
T 6
M
C *
C 5 0
P 0-1 1
L n1 2
O L0
M
C 3 0
C *
K 0.0
P 1-0 1 ?K0:+
M
C 3 0
C *
K 0.0
P 1-0 1 ?K0:-
```

## P186 — Snapshot Relay (1-Tick Signal Hop) [Blind: S059]
- **Source:** `claude`
- **Essence:** A middle structure gathers a word and republishes it, adding one tick per hop.
- **Composition elements inside:** P184 in + republication out.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C *
C 5 0
P 0-1 1
L n1 2
O L0
M
K 0.0
O K0
M
C 3 0
C *
K 1.0
P 1-0 1 ?K0:+
```

## P187 — Echo (Self-Observation Round Trip) [Blind: S124]
- **Source:** `claude`
- **Essence:** A structure sees its own published word come back from a peer a round trip later and acts on the echo.
- **Composition elements inside:** P186 relay closed back onto the publisher.
- **Invariant placement:** n/a.

```vessel
V 3
T 8
M
C *
C 6 0
C 6 0
K 1.0
P 0-1 1
P 0-2 1 ?K0:+
L n1 2
O L0
M
K 0.0
O K0
```

## P188 — Request–Grant Handshake (Lockstep Control Seam) [Blind: S065]
- **Source:** `claude`
- **Essence:** A request is acted on only after the other side grants it, so the two structures proceed in lockstep.
- **Composition elements inside:** two P184 sockets crossing in opposite directions.
- **Invariant placement:** at admission.

```vessel
V 3
T 8
M
C 1 1
C 1 0
C 4 4
C 4 0
K 1.0
P 0-1 1
P 2-3 1 ?K0:+
L n1 0
O L0
M
C 1 1
C 1 0
K 0.0
P 0-1 1 ?K0:+
L n1 0
O L0
```

## P189 — Seamed Coarse Goal (Metric-to-Word Coarsening) [Blind: S156]
- **Source:** `claude`
- **Essence:** Judging a goal across a word socket turns the sender's count gap into bare met or unmet, with no direction, and one tick late.
- **Composition elements inside:** P184 + a judging goal on the socket word.
- **Invariant placement:** n/a.

```vessel
V 3
T 6
M
C *
C 6 0
P 0-1 1
L n1 2 2
O L0
M
K 0.0
G K0 +
L g0 0
O L0 G0
```

## P190 — Lane-Kind Mismatch [Blind: S177]
- **Source:** `claude`
- **Essence:** A word socket bound to a material lane reads unavailable data, so a certain gate on it stays shut instead of acting on an invented word.
- **Composition elements inside:** P184 misbound to a cell lane.
- **Invariant placement:** at admission (refusal by unread).

```vessel
V 3
T 4
M
C 3 3
O c0
M
C 3 3
C 3 0
K 0.0
P 0-1 1 ?K0:+
O c1
```

## P191 — Dangling Material Reference [Blind: S116]
- **Source:** `claude`
- **Essence:** A proxy bound to a word lane reaches no stock; its passage is refused and inactive, and nothing is corrupted.
- **Composition elements inside:** P178 misbound to a word lane.
- **Invariant placement:** at admission (refused as data).

```vessel
V 3
T 4
M
C 3 3
L n0 0
O L0
M
C 0.0
C 3 0
P 0-1 1
O c1
```

## P192 — Cylinder vs. Möbius Sibling Pair (Topological Degeneracy Seed) [Blind: S185]
- **Source:** `claude`
- **Essence:** An untwisted and a half-twisted dual-face loop publish identical site occupancy, hiding which face the traveler is on.
- **Composition elements inside:** two P036 Loops on pinned P008 sites; the second closes through two P042 face flips.
- **Invariant placement:** by construction (siblings under the site read).

```vessel
V 3
T 12
M
C 1 1
C 1 0
C 1 0
C 1 0
C 1 0
C 1 0
J 0 3
J 1 4
J 2 5
P 0-1 1
P 1-2 1
P 2-0 1
P 4-3 1 @!
P 5-4 1 @!
P 3-5 1 @!
L p0 1 -0
O L0
M
C 1 1
C 1 0
C 1 0
C 1 0
C 1 0
C 1 0
J 0 3
J 1 4
J 2 5
P 0-1 1
P 1-2 1
P 2-3 1
P 4-3 1 @!
P 5-4 1 @!
P 0-5 1 @!
L p0 1 -0
O L0
```

## P193 — Open-Hold vs. Settled-Stay Sibling Pair (Epistemic Degeneracy Seed) [Blind: S010]
- **Source:** `claude`
- **Essence:** Two corners hold the traveler at the pivot with identical published reads, one by an open choice and one by a settled stay; only watching the use word splits them.
- **Composition elements inside:** two P028 Corners, one with a P070 Open Decision and one with a P101 Dwell.
- **Invariant placement:** pending vs by construction (that is the hidden difference).

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P~ 1-2 1 @L2 ^L1:+
L @1
L n1 0
L {+,-0,+0}
O L0 L1
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P~ 1-2 1 @L2 ^L1:+
L @1
L n1 0
L {-0}
O L0 L1
```

## P194a — Momentum [Blind: S012]
- **Source:** `claude`
- **Essence:** The next segment steps in the direction the previous segment last moved, so motion carries through.
- **Composition elements inside:** P023 Conduit + P195 Flow Sensor steering the next link.
- **Invariant placement:** n/a.
- **Variant note:** Forward flow-sustained momentum where a second leg follows the prior leg's signed flow f0.

```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1 @L0
L f0 0
O L0 c2
```

## P194b — Momentum [Blind: S129]
- **Source:** `codex`
- **Essence:** A following passage takes its next step in the direction of the driver’s previous accepted flow.
- **Composition elements inside:** Reversing driver, last-tick signed flow sense and following passage
- **Invariant placement:** by construction
- **Variant note:** Bidirectional antiphase momentum reversing automatically when upstream flow reverses.

```vessel
V 3
T 9
M
C 1 1
C 1 0
C 2 1
C 2 1
P 0-1 1 @L0
P 2-3 1 @L1
L n0 n1
L f0 0
L f1 0
O L1 L2
```

## P195a — Flow Sensor [Blind: S114]
- **Source:** `codex`
- **Essence:** A landmark compares signed passage rate against a mark rather than sampling either reservoir.
- **Composition elements inside:** Opposed synchronized exchanges leave both stocks constant while a signed rate landmark changes
- **Invariant placement:** by construction
- **Variant note:** Level-invariant signed flow sensor: cancelled opposing pipes keep counts flat while f0 flips + / -.

```vessel
V 3
T 7
M
C 4 2
C 4 2
C 1 1
C 1 0
P 0-1 2 @L0
P 1-0 2 @L0
P 2-3 1
P 3-2 1
L n2 n3
L f0 1
O c0 c1 L1
```

## P195b — Flow Sensor [Blind: S122]
- **Source:** `claude`
- **Essence:** The signed flow through a passage is read directly (forward, still, backward), independent of how full anything is.
- **Composition elements inside:** P047 Lever (forward, stop, reverse) + a landmark on its signed flow.
- **Invariant placement:** n/a.
- **Variant note:** Reversing-lever signed flow sensor sweeping forward, stopped, and reverse.

```vessel
V 3
T 6
M
C 4 2
C 4 2
C 3 3
C *
P 0-1 1 @L0
P 2-3 1
L n2 1
L f0 0
O L1 c1
```

## P195c — Flow Sensor (Signed Passage Direction & Rate) [Blind: S159]
- **Source:** `agy`
- **Essence:** Direct qualitative reading of signed passage direction (`L f0 0`) and rate threshold (`L f0 1`) independent of store counts.
- **Composition elements inside:** irreducible (signed-flow read landmarks `f<p>`).
- **Invariant placement:** by construction (`ReorientCheck` negates `f0` and nonzero mark `1 -> -1` covariantly).
- **Variant note:** Multi-mark signed flow magnitude sensor distinguishing fast, slow, and stopped flow.

```vessel
V 3
T 5
M
C 5 5
C 5 0
P 0-1 2
L f0 0
L f0 1
O L0 L1
```

## P196 — Flow Integrator (Passage Odometer) [Blind: S032]
- **Source:** `codex`
- **Essence:** A cumulative signed passage read advances even while the reservoir level holds steady.
- **Composition elements inside:** Simultaneous feed and discharge hold the reservoir constant while signed transfer accumulates
- **Invariant placement:** by construction

```vessel
V 3
T 8
M
C *
C 3 1
C *
P 0-1 1
P 1-2 1
L t1 3
L f1 0
O c1 L0 L1
```

