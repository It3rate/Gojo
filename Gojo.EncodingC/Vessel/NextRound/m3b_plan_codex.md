# M3b proposal — W-identity

**Ballot:** parallel incubator; one exposed parcel offer per ordered owner per tick;
destination acceptance order determines arrivals; no runtime ID minting; bounded
witness-driven integration. Preserve Core and the existing Typed executor.

## Baseline audit and scope

- `Typed/VesselTypedRuntime.cs:563–632` recruits before opening, resolves admissible
  directions, snapshots counts, and builds incidence in machine/pipe order. Gated
  and step-zero active pipes retain their places in the rotor ring.
- Its Offer (632–742) reserves stock and advances the source rotor on **offer**,
  not acceptance. Bulk advances the kind rotor only on multi-kind offers.
- Accept (744–786) awards one quantum at a time against **start-of-tick** shared
  room. Move (798 onward) commits only accepted prefixes of each pipe's offers.
  The aggregate transfer records discard cross-pipe unit order. Neither those
  records nor post-tick count vectors can recover parcel identity.
- Direction compilation (337–399) already computes owner-local effective source
  mask and destination kind by source kind. It refuses collapsed reads, ambiguous
  exterior supply and multi-kind nonunit cost. Reuse that contract, not local
  slot numbers. `VesselTypedStitch.cs:74–125` validates maps, cycles and directions.
- `VesselTypedPressure.cs:43–58,481–503` already pairs state with tick-local topology.
  `VesselTypedCertify.cs:162–194,259–306` guards schedules and retains case-level
  refusal. `VesselTypedPlanner.cs:27–30,104–122,125+` gives us the reservation
  pattern and pressure anchors, not an identity search algorithm.
- This milestone adds neither moving topology nor beliefs. Only existing legal
  rewiring verbs are in scope. No names as physics, floats, Math, Core edits,
  or new subclasses of Core/M1 goal clauses.

## Fork 1 — execution boundary and downward parity

- Add `Identity/` and a separate `VesselIdWorld`. Reuse VesselTypedMachine as the
  topology/count representation, clone at replay boundary, and store order only
  on **owned finite cells**, never on proxies. A proxy observes its resolved
  owner's discipline. No shadow world that independently moves material.
- In Gojo terms an ordered cell adds a sequence of parcel occurrences under an
  owner, with a first/last exposed end. A positive token binds an occurrence across
  accepted crossings. The C# records below encode those local relations, not a
  global classifier or a second authoritative inventory.
- An all-bag scene delegates directly to the frozen Typed executor and recorder,
  including existing K=1 cost semantics, caps, revisions and refusals. Its typed
  projection is the original result, not a reconstruction. Bare VESSEL-3 lifts
  through FromVessel3, defaulting every cell to bag.
- In a mixed world reuse the typed compiler, seam validation and admissibility
  helpers available internally. Where a kernel phase is private, port that
  phase into Identity with a source anchor and forced-general differential
  testing. Do not change Typed just to add a runtime hook in this milestone.
- Treat aggregate views of ordered cells as derived counts. No per-unit storage
  for bags. The same committed move list drives vectors, order and evidence.
- Rule A: every bag-only connected component with no identity read collapses
  exactly to Typed. Define independence over material **and signal** dependencies
  and the scheduled edits, not just today's proxy edges. Keep mixed worlds on one
  clock. Do not partition away shared budget behavior: independent-component
  equivalence is of the transition law with adequate work, not a license to merge
  separately capped traces into a global proof. Only whole scenes delegate in 3b.
- A component with an identity read over bag storage doesn't become ordered.
  Typed execution can still supply count evidence, but cannot supply a positive
  identity witness. Promote shared phases only after parity plus ordered mechanics
  pass; promote the general relation/allocator, not wall-breaker scenarios.

## Fork 2 — exposed head only, one offer per ordered owner

```csharp
enum Discipline : byte { Bag, Fifo, Lifo } // wire encoding of local end law
readonly record struct Owner(int Machine, int Cell);
readonly record struct PipeKey(int Machine, int Index);
readonly record struct Parcel(int Id, byte Kind);
sealed record OrderedSeed(Owner Cell, Discipline EndLaw,
                          IReadOnlyList<Parcel> BottomOrFrontFirst);
readonly record struct Offer(PipeKey Pipe, Owner Src, Owner Dst,
                             Parcel Unit, byte DstKind, int Cost, bool Coarsened);
```

- Absence of OrderedSeed means bag. FIFO exposes index 0; LIFO exposes last
  index (bottom→top). Reject an ordered exterior, ordered proxy declaration,
  inconsistent initial histogram, overflow, duplicate seed row or duplicate ID.
- Mixed world: run edits then resolve, recruit/open as Typed, freeze vectors,
  end sequences, incidence and open directions. Runtime values affecting gates
  are sampled at the same phase as Typed, not after arrivals.
- Bag sources offer exactly as Typed, with Id=0. For ordered sources look at
  **only** the exposed start parcel. Scan the existing source ring once from
  _orot. First open, outward, positive-width pipe whose compiled mask admits
  that kind gets the sole reservation; advance _orot past it on reservation,
  even if acceptance will fail; if none, retain the cursor. No _krot read or
  advance for ordered sources. Reject nonunit cost in either direction touching
  an ordered owner, in both realizable orientations, including live edits.
- The offer scan is **room-blind**. A full first destination may stall one tick
  and rotate to a viable sibling next tick. Do not retry the same head this tick.
  A selective pipe never finds a later matching parcel. Width still limits
  bags, but cannot buy multi-pop from an ordered source in this milestone.
- Accept each pipe's oldest offer first. Proof: at most one offer globally
  references each ordered owner, so its accepted removals are either empty
  or the single exposed start occurrence. If A is rejected, B has no offer
  anywhere, across pipes or under Width=2. This also applies to LIFO.
- This intentionally trades throughput for a local law. Contiguous-prefix
  multi-pop across competing receivers would require coupled arbitration or
  rollback of room and rotors. Defer it. Never emulate it by post-filtering
  accepted transfers after they have won room.

## Fork 3 — arrival order is the accept loop, not ledger sort

- Per finite owner start with room = Cap − n0, scan the same incidence ring from
  _irot, grant one accepted offer, decrement room, append that offer to the
  owner's arrival sequence, advance the rotor, and repeat. No grant, no cursor
  movement. Exterior accepts all its offers with no material queue.
- Commit against the frozen ends: remove an accepted outbound head first,
  then append arrivals **in exact award order** to the FIFO back or LIFO top.
  FIFO subsequently exposes the earliest arrival; LIFO exposes the last.
- Draining never makes room this tick. Arriving never supplies a same-tick
  offer. A self-loop uses the same two rules; its relocation is not an external
  delivery. Example: accept p1:A, p0:B, p1:C; append A,B,C, independent of how
  the native ledger groups pipes. Ordinal is per destination per tick, not a
  fabricated total chronology across independent cells.
- Tick result includes accepted pipe/owner, source and mapped destination kind,
  arrival ordinal, and ID before/after. Derive the typed aggregate using its
  baseline ordering rules, never infer the unit witness by expanding that aggregate.
- Preserve surviving cursors by stable owner address on re-resolve. Bound mixed
  replay work, including candidate scans, token storage and trace output,
  separately from replay count. On cap abort the tick transaction (including
  cursor/recruit effects), publish an incomplete trace, and stop. Exactly fitting
  work is not a refusal. Delegated all-bag traces keep baseline cap behavior.

## Fork 4 — provenance, seams, text and edits

- Id is positive opaque int or zero anonymous; compare for equality only. IDs
  are replay-root-local. Composition of independent parts alpha-renames their
  positive seeds to disjoint scopes and returns the old→new handle map for goal
  rebasing; aliasing two initial occurrences is never a way to bind a handle.
- Only root seeds and trusted test setup can introduce positive IDs. Exterior
  supply produces anonymous tokens of the unique compiled admissible kind,
  including into ordered cells. Anonymous tokens remain physically ordered there.
  An exterior sink terminates the ID. No runtime allocator for positive IDs.
- A bijection transports the same ID and translates kind from owner to owner.
  Committing into bag or across CollapseToBulk sets outgoing stored ID to zero
  even into an ordered K=1 owner. An erasing crossing still has a source-side
  witness and an explicit loss cause. Reject a collapsed source in every live
  direction; plugging never creates or erases stock by itself.
- Preserve all placement occurrences that survive commit. For each positive ID,
  occupancy multiplicity is at most one and LiveAfter = LiveBefore minus exactly
  the IDs erased or exported in accepted moves. Validate against actual states,
  not just the transfer counters. Positive ID never reappears after termination.
  Exterior anonymous inflow and bag cost are audited as in Typed.
- Keep a small Identity text extension lowered before the Typed parser, e.g.
  `O c2 F 17#1 0#0` or `O c4 L 23#0`; ordered stock must match C's vector.
  No English role labels; deterministic writer and numeric diagnostics.
- No live discipline change or ID-bearing fill. Bag fill and empty cell creation
  remain setup-only in identity goals. Refuse fill on an ordered owner, even
  when count-neutral. Cap can change only without dropping parcels; validate
  pipe/plug/reverse/reorient/use changes on the prospective graph and preserve
  sequence state across review. Store refusal as a local failed relation/read,
  not a silently mutated world. Clone caller lists and nested arrays on entry.

## Fork 5 — goals, probes, body key, planner

```csharp
readonly record struct ParcelAt(int Id, Owner Cell, int First, int Last);
readonly record struct ParcelDelivered(int Id, Owner Destination,
                                       int First, int Last, bool Retained);
readonly record struct QueueOrder(Owner Cell, int Ahead, int Behind, int Tick);
readonly record struct HeadBlocked(int Tick, PipeKey Pipe, Owner Source,
                                   Parcel Exposed, int EffectiveMask);
```

- These are local Identity clause records, not subclasses of VesselGoalClause.
  Use a small case combiner over typed terms and identity observations from
  **one** replay. ParcelAt requires live placement at every sampled tick.
  ParcelDelivered measures accepted entry from another owner, optionally
  requiring retained identity. Without Retained, delivery to a named exterior
  boundary or erasure on receipt is legitimate only as a witnessed crossing.
  QueueOrder reads exposure order, so reverse the stored list for LIFO.
- Observed absence of a known seed is Unmet, including monitored erasure;
  unknown seed, unbound reference, invalid window and omitted/capped samples are
  not successful negative evidence. Return structured status and case failure
  independent of term count. Expose HeadBlocked only for an otherwise open
  selective candidate with a mismatching exposed kind; separate RejectedByRoom
  from NoSecondPop. Capture snapshots after commit with their topology.
- Harness controls and driven goals use explicit case, owner and ID rebasing.
  Clone before composition; share replay meter; verify CallerUntouched by
  complete input snapshot. Missing evidence → Untested. Wrong same-kind parcel
  in an exclusive protected receipt → Breaks(IdentitySwap) if protection held in
  control. If only exact delivery is requested and fails, report Resists.
  Never infer swap from equal total stock alone or accept standing deviation.
- BodyKey includes topology (all operational refs, seam maps, marks/edge,
  gates, goals, joins, sockets, capacity, discipline), ordered initial state
  and, for checkpoint keys, rotor state and caller-observable ID bindings.
  For each admissible structural labeling, rename positive IDs by first
  occurrence in canonical owner/list order, rewriting goal bindings jointly.
  Keep zero fixed and preserve repeated references. Compare canonical bytes,
  not just a hash. For kind symmetry use identity-only initially (safe missed
  merges), or admissible Typed rotations with rotor transport. Preserve pipe
  ring order. Use bounded enumeration with Unique on unproved symmetry.
- Planner: baseline missing ParcelDelivered(A) locates A in last complete
  snapshot. If A is buried under B in LIFO, make Expose(A) an inspectable
  subgoal linked to that owner, exposed blocker, staging outlet and room.
  Enumerate only licensed existing editable pipes and legal spare bindings.
- Replay stage action (close extraction, open staging if needed); require a
  witnessed B crossing and A exposed. Then close staging and open extraction
  on the next valid tick, and certify the full path and protection clauses.
  Empty staging alone is not enough: no collateral erasure of a protected B.
- Bound actors, editable pipes, steps, forks, trace recordings and executed
  ticks, charging before every case replay and keeping BestPartial. Dedup
  paths and states only with full continuation context (rotors, time, scheduled
  probes, order and live identities); otherwise dedup exact paths only.
  No fills, ID changes, rewrites of probes or parsing refusal text. Report
  truncation; no global minimality or completeness claim.

## Staging and acceptance gates

**M3b-1 — kernel, parity, mechanics.** Add Identity/VesselIdModel.cs, Text.cs,
Stitch.cs, Runtime.cs, Edits.cs and Pressure.cs (VesselId prefix), plus
VesselM3bParityTests.cs and VesselM3bKernelTests.cs.

- **I:** Golden compare delegated worlds against 0b168dcb and force the general
  executor on bag fixtures to compare counts, marks/joins/words, active spares,
  rotors, signed flows, event ordering, refs, revisions and refusal ticks.
  Include all K=1 library examples, seeded K=2..4, timed plug/reverse, and cap
  edges. Test independent bag subnet beside ordered subnet without a shared
  work cutoff. Randomized mixed tests verify capacity, per-kind transport under
  maps, and external/erasure-aware positive-ID balances directly from snapshots.
- **J:** Same-kind A,B FIFO vs LIFO; masked head hides matching tail; full p0
  and free p1 cannot let B pass; Width=2 and rotated next-tick progress; two
  incoming pipes with alternating rotor and simultaneous drain; full cell
  cannot reuse room; alias/self-loop; exterior anonymous feed; bijective then
  collapsed route; bag→ordered cannot recover ID; duplicate seeds, refused live
  cost/reverse/replug, malformed keys and touched-input canaries.
- **Primary risk:** quiet parity drift due to a second phase implementation.
  Mitigation: native fast-path plus forced-general phase differential checks
  and retained pre/post arbitration transcripts; block Stage 2 on parity.

**M3b-2 — certification, search and discovery.** Add Identity/VesselIdCertify.cs,
VesselIdPlanner.cs, VesselIdHarness.cs, VesselIdBodyKey.cs and
VesselIdRoleInduction.cs, plus VesselM3bIntegrationTests.cs and
VesselM3bHygieneTests.cs.

- **K:** Exact coat/valet return against same-kind counterfeit, with paired
  protected and unprotected cases; FIFO milk/ticket vs LIFO plates using
  identical stock totals; garage with two legitimate two-hop choices and
  one destructive shortcut. Require staged B and exact A, and run tight budget,
  occupied staging, reversed head and meter-exhausted counterexamples.
- **L:** Alpha-renamed keys equal including paired requests; swap layout,
  discipline, seam or targeted binding and keys differ; cap gives Unique.
  Discover by replaying two ordered, separately witnessed arrivals and draining.
  Check a third permutation and a selective head-block probe on held-out bodies.
  FIFO/LIFO require consistent endpoint order for named seeds. Bag needs witnessed
  erasure (or a discriminating typed draw), not merely missing identity. If all
  observations are anonymous and indistinguishable, leave discipline unresolved.
  No English tags or global score in discovery. Verify all 18 Core hashes, no
  float/Math usage and no new VesselGoalClause subclasses.
- **Primary risk:** an attractive positive certificate from erased IDs, stale
  topology, or omitted cases. Mitigation: one provenance ledger, tick-local
  topology, paired adversarial controls, and explicit Unresolved on missing proof.
