# M4 Round 1: Little Words, Innate Substrate, Structural Retrieval (Claude)

**Baseline:** `98342eb5`.

**Thesis:** closed-class words are mostly **query operators** over traces that V4 already records. Only one small kernel primitive is actually missing: **location as a seam rather than a coordinate**, which I call a *dock*. Everything else (contact, fracture, occlusion, carrying, nesting) should be library machines built on V4 plus that dock. Retrieval should then index certified mechanism cards by *behavioural signatures* that contain no English.

---

## Q1. Closed-class taxonomy

### Bucket 1: native in V4 (the word compiles to a clause, a window, or a trace read)

| Word(s) | V4 mechanism | Honest caveat |
|---|---|---|
| singular / countable | positive-ID parcel in an `F`/`L` cell, `VesselParcelAtClause` | — |
| mass | `Bag` cell. Rule B erasure *is* the loss of individuation | — |
| plural / quantifiers *none / some / all / one more* | `VesselCountClause` Min/Max, `L n<c> 0`, `VesselWindowQuantifier.All/Any`, `VesselFlowTerm` with an accepted count ≥ 1 | — |
| *in / inside* | `ParcelAt` (residence) | — |
| *into / out of* | `ParcelDelivered` with `After`/`Before` | — |
| *through* | "into X, then out of X", in order, plus `L @c` | — |
| *between* | path witness on a cell with two seams | static only |
| *already / still / continuous* | `ParcelAt` at window start; `All` over a window | — |
| *just* | `VesselDiff.Within(t-1, t)` | — |
| *again* | second crossing (flow count ≥ 2), mark `Edge` | — |
| *before / after* | `VesselOrderClause`, tick comparison | — |
| *until* | goal window plus `DeadlineMissed` | — |
| *while* | two clauses over the same window | — |
| past / present / future | windows relative to a reference tick | "now" is a host parameter, not Core |
| *not / never / without* | Unmet; `Expected=false` with `All`; Count == 0 or an absent proxy | — |
| *must* | protected clause / goal `G` | — |
| *if…then* | in-world: gates and `^recruit`; hypothetical: probe cases | — |
| *can* | the planner finds a certified path within a regime | — |
| *cannot* | **only** "no path within budget". This is honest `Unknown`, never a proof of impossibility | — |
| *from / to* | `CounterpartOwners` plus direction | — |
| *by* (agent or instrument) | `PipeOwners` | — |
| *of* (part–whole) | `VesselAssemblyWitness.Inner` / machine ownership | — |

### Bucket 2: needs a small, deep substrate extension

- **Mobility words:** *with* (co-movement), "carry X in Y", *near / far / approach / apart* when proximity **changes**, and *on / against* (support relocates with the supporter).
  - V4 topology is static. The only things that change it are agent edits (`plug`, `retarget`), and those are actions, not world dynamics.
  - Faking a move by transferring parcels from cell to cell is cheating. The parcels' history then claims they crossed a pipe they never crossed. It breaks "contents ride along", and it makes moving a nested container cost O(contents).
- **Visible / hidden / occluded,** as a *changing* read relation. Sockets bind permanently today.
  - This is the same dock primitive applied to read sockets (see Q2). Occlusion is a gated dock.

### Bucket 3: learned convention or world model (stored memory, never Core)

- **Grammatical agreement** (class or gender), **voice** (active vs passive is a choice of projection focus, not physics), and spatial frames of reference (*left/right*).
- **Stability and gravity** (*toppled*), **expansion on freezing**, **fold**: micro-world mechanisms.
- **Fracture** belongs here too. It is buildable today as a library *latch*: an exterior source fills a one-way, exitless latch cell when a stress mark crosses, and the joint pipe is gated on that latch being empty. Irreversibility comes from the absence of any exit, not from a kernel feature.
- **Social and affective content** (*close*, *broke up*): metaphoric reuse of substrate cards, never Core.

## Q2. The substrate razor: one primitive, a "dock"

**Rule for what goes in Core:** a primitive enters Core V5 only if (a) every library emulation of it violates a bridge or conservation invariant, *and* (b) it is domain-free. Mobility fails every emulation test. Contact, fracture and occlusion do not.

**The primitive: a word-selected dock over a finite, static menu.**
- A proxy or socket declares a fixed list of candidate endpoints, plus a selector word read each tick, in the same way `@ref` selects a pipe's step.
- Sketch: `C ?D <m1>.<l1> | <m2>.<l2> | … @L3`.
- **Moving a container = changing which berth its outward seam is plugged into.**
  - The contents never move. They stay in the container machine's owned cells.
  - So identity, ordering and no-teleportation hold trivially, and a move costs O(1) regardless of how many items are carried or how deeply they are nested.
- **Nesting is just recursion.** The container machine itself exposes berths for smaller containers, so "move the car, and the suitcase and the coat in its pocket come along" needs no special case.
- **Proximity:** two things are co-located when they are docked at the same place or at adjacent places in a *static* place graph. Hop distance gives *near/far* with no metric.
- **Contact:** a pipe or socket gated on co-location.
- **Occlusion:** an observer's read socket is itself a dock. It reads the target lane only while docked, and an occluder's presence word can close the gate.
- **Fracture:** the latch from Q1. Library.

**Semantics to pin down:**
1. Docks resolve at **step 0** of a tick, alongside spare recruitment and before pipes compile. Transfers already accepted in the tick complete against the previous topology.
2. Each berth is an owned port lane with occupancy 1. Two docks selecting the same berth in the same tick produce a structured refusal as data (`BerthContested`) for that tick, never a silent overlap.
3. Because the menu is finite and static, `RelabelCheck` and `ReorientCheck` permute menus like any other proxy. The one-taker law is checked per tick over the *selected* endpoints, and statically over menus as "may contest".

**The #1 trap:** treating location as edits or teleporting transfers, i.e. an unbounded dynamic graph.
- That breaks the static one-taker check, `RelabelCheck` and `WorldRevision` scoping. Every move becomes a plan step instead of world dynamics, and the planner's state space explodes.
- A finite menu keeps the reachable topology set enumerable: ∏ menu sizes.

## Q3. Memory as reconstructive mechanism, with retrieval that needs no LLM

**Memory unit: a *mechanism card*.** It holds:
- a `VesselNoun` template with formal slots (proxies and sockets);
- one or more facet slices (driver plus response contract);
- revision-scoped witnesses (`VesselAffordanceWitness` / path certificates);
- a composition recipe (bindings plus kind maps);
- precomputed **signature keys**.

The card is executable. Remembering means re-running it on bound slots, not reading it back.

**The index runs coarse to fine and never simulates until the last step:**
1. **Port shape** (counts of material and signal ports, K, presence of ordered cells): a hash bucket, extending `VesselShapeBucket`. O(1).
2. **Behavioural atoms** (`VesselRoleAtom` literals: Reach, Leak, Spare, Order, HeadBlocking, Clog, Erasing, plus new Dock/Latch/Occlude atoms): an inverted posting list from atom to cards.
   - A query uses atoms extracted from the scene's pressure and diff telemetry.
   - Intersect postings **rarest first** (IDF ordering), keeping cards where `Required ⊆ observed` and `Forbidden ∩ observed = ∅`.
   - This is sublinear. Precompute a formal-concept lattice over atom sets so supersets are reached by walking up the lattice.
3. **Phase word:** the stutter-collapsed sequence of qualitative events on the focus lanes (`VesselProject.Collapse` over pressure kinds and mark crossings).
   - Example: `seam-open → latch-fires → read-gate-closed`.
   - Stored in a trie, matched by prefix or subsequence. This is where *time-shape* is matched.
4. **`VesselBodyKey` equality** for exact reuse and deduplication.
5. **Certification:** take the top-k (k ≤ 8, metered), bind them into the scene's formal slots with `StitchWithRebase`, and run `VesselCertify.Path`. Retrieval only *proposes*; the certifier is the only judge.
   - Ranking is by atom specificity, then smallest body first (minimum description length).

**Metaphor without English.**
- Atoms and phase words are indexed by **port and kind position**, never by names. A "close → broke up → doesn't see" scene, encoded as relation lanes, produces the same signature as "rope tied → rope snapped → far bank hidden". So the rope card is retrieved by structure alone.
- **False-safe guard:** a cross-domain card only earns `Analogous(projection, revision)` when the mapped mechanism's projected trace `Compare`s equal under the role map.
- It earns `Supports` only after the usual driven-vs-control certification inside the *target* scene. An analogy never inherits its source domain's certificates.

## Q4. Recommended M4: a tightly coupled slice

Build in this order:
1. **M4a:** the dock primitive in Core V5, with conformance tests and bridge invariants extended to "no unit transfer on a move".
2. **M4b:** a substrate library of about 10 cards: carry, nest, place-graph adjacency, contact, latch-fracture, occlusion, approach/recede, support-stack.
3. **M4c:** a **little-word lexicon as data**. Each word is a parameterized clause or window template plus the substrate atoms it requires. No parser, no English at runtime.
4. **M4d:** the atom and phase-word index with metered certification.

**Wall-breaker tests (each falsifiable):**
1. **W1, nested carry.**
   - Setup: coat `#7` is in a pocket, in a suitcase, in a car. The car docks at the garage and then at the airport over 6 ticks.
   - Pass: `ParcelAt(7, pocket)` holds for every tick, there are **zero** `VesselUnitTransfer` records for 7, and the bridge invariants hold. At the airport, "take the coat out" delivers 7 with its ID preserved.
   - Fail: a transfer-based emulation shows transfers or `IdentityErased`.
2. **W2, berth contention.** Two containers select one berth in the same tick. Pass: a deterministic `BerthContested` refusal that is stable under `RelabelCheck` and `ReorientCheck`, with no overlap and no throw.
3. **W3, held-out metaphor retrieval.**
   - Setup: a library of ≥ 200 cards from ≥ 10 domains. The query is a trace from an *unseen* domain with the signature contact → fracture → occlusion.
   - Pass:
     - the fracture/occlusion family is in the top 5;
     - ≤ 5% of the library is simulated;
     - a decoy with the same atoms in the wrong order (occlusion before fracture) is **not** certified.
4. **W4, compositional little words.** 40 compositions such as "not yet inside", "still out of", "again into", "until full", "never without", compiled from the lexicon. Pass: they agree with a brute-force reference evaluator on 500 seeded traces. "cannot" must come back `Unknown` when the budget runs out, never `Supports`.
5. **W5, knowledge stays out of the kernel.** "Pull the bottom box and the stack topples" is composed *only* from library cards (Lifo stack, support-dock, latch) with zero Core changes beyond the dock, and certified with driven-vs-control.

**M4 must leave out:**
- geometry, floats and continuous rates;
- `W-belief` and theory of mind ("doesn't see" stays perceptual-occlusion only, with no belief update);
- English parsing or morphology, and agreement rules;
- kind transformation and phase change (freezing);
- automatic induction of new cards (beyond the existing role induction);
- Axiom-12 forgetting;
- any dynamic, unbounded rewiring of topology.
