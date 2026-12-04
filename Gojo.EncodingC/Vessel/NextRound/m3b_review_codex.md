# M3b Phase 2 — cross-review and ballot

**Recommendation:** Agy’s single-mouth prefix law and syntax, Claude’s existing-route
repair and acceptance-order witness, Codex’s isolated executor and no-mint provenance.
Treat the forced-general oracle gate and edit transaction as release requirements.

## Convergence, with two qualifications

- Freeze the 18 Core files. Keep identity clauses local, integer-only, and free of
  English role/kind labels or extensions to the M1 goal hierarchy.
- An ordered discipline belongs to a finite **owner**, not an alias. A proxy has
  no storage or discipline of its own, rather than being a bag that erases on
  merely traversing it. Exterior is a boundary, not an arbitrarily large bag.
- Agree on no scanning through a blocked head, one winning door per owner per
  tick, offer-time source rotor, and no ordered-source kind rotor.
- Agree on exact destination acceptance order, removing committed heads then
  appending awards. Old stock bounds offers, old room bounds acceptance. These
  are separate rules: starting room alone does not prevent same-tick forwarding.
- Agree on unit cost in every realizable direction touching ordered storage.
  Rule B retires the old ID on **accepted** moves only. An unaccepted offer
  toward a bag, sink or coarsening seam does not retire it.

## Vote 1 — B, isolated executor with real differential parity

- Claude correctly identifies the unit-prefix and per-destination acceptance
  seam (`Typed/VesselTypedRuntime.cs:632–786,798–840`). Reusing it eventually
  is desirable. The proposed three callbacks are not the entire seam today.
- `Typed/VesselTypedEdits.cs:85–122` directly replaces live counts. Even a
  count-neutral ordered fill has no lawful parcel interpretation. Reject it
  before both setup and live mutations. `:394–410` checks cap against live
  **and** initial totals. Keep that behavior on the delegated route.
- `VesselTypedEdits.cs:415–456` rolls back selected pipe verbs for typed
  legality only. `:563–596` grows arrays and re-resolves. An identity wrapper
  still needs prospective validation for add/cost/reverse/use/retarget and
  both ends of a replug, including pipe authors on other machines.
- `VesselTypedRuntime.cs:96–112` transports rotors by owner address, not gid.
  Key queues by owner too. A locally appended cell can shift later owners'
  gids. An AfterSettle exception cannot undo recruitment or rotor changes.
- `VesselTypedPressure.cs:99,117–151,211–284,478–503` makes its own clones,
  applies the schedules, anticipates moves and captures topology. Installing
  a policy on some other world does not make Record observe it. Use actual
  identity settlement for pressure, including original offer and accept evidence.
- Claude’s policy does not receive the remaining work budget. Typed’s
  `VesselTypedRuntime.cs:634` cap switch is world-wide and only enabled for
  K>=2. Ordered K=1 still needs a bound. An all-bag null hook I0 cannot test it.
- Codex/Agy’s cost is another transition implementation. Minimize that via
  existing internal compiler and local laws. Delegate all-bag public execution,
  but force the general implementation through the same parity corpus too.
  Delegating and comparing two calls to the same executor proves nothing about
  the ported phases. Compare edits, sockets, spare recruitment, ledgers, refusals
  and rotors, not merely counts. Shared budget is part of the comparison domain.
- Specify ordered payable-exit reads, not an optional hook. Typed `Exits`
  distinguishes structural opening-with-room (`Runtime.cs:1008–1017`) from
  ability to pay (`:1020+`). Keep the former meaning for o; for q require
  an admitted exposed parcel. Claude's head-filtered o wrongly makes an
  empty but operable door disappear. Test both on the same selective fixture.

## Vote 2 — A, a contiguous head run from the winning mouth

- I withdraw my max-one proposal. The multi-door prefix problem is real, but
  Claude and Agy remove it by limiting **doors**, not parcels. This gives
  Width meaningful behavior without a second acceptance pass.
- Take the first eligible positive-width door scanning from _orot. Its offer
  is the maximal exposed admissible run within Width. Every accepted ordinal
  for the pipe is its next unaccepted ordinal. Its only removed set is the
  first a elements of that run, so a rejected predecessor cannot be passed.
- Advance _orot once on a nonempty offer, even if a=0. Do not claim Agy’s
  unconditional zero livelock: eligible siblings may change phase or have no
  room. Do not skip a full destination in Offer; Accept witnesses its refusal.
- Report per-pipe HeadBlocked even if an admitting sibling wins, including
  nonadmitting pipes later in the ring. Claude's union-only/no-winner signal
  misses that case. Distinguish matching losers, prefix stopped by kind, and
  offered prefix stopped by room. Avoid predicate claims from no open route.
- Test width 2 / room 1, full winner and viable sibling on next tick, and
  competing arrivals p1:A, p0:B, p1:C. Keep source offer ordinal and destination
  award ordinal. A later pipe-major ledger cannot recover the latter.
- Do not implement FIFO front removal by unbounded List shifts per quantum.
  Use a head offset/deque or batched compaction, budget snapshot copying, and
  abort incomplete mixed ticks without publishing partial state as a proof.

## Vote 3 — A, root-bound IDs and anonymous physical slots

- Bag and exterior make anonymous occurrences that still occupy order slots.
  Preserve a positive ID only along accepted nonerasing moves. Fresh minted
  IDs would not literally resurrect a retired ID, but Claude’s ArrivedParcel
  can name the *replacement*, an attractive mistake in an exact-return goal.
  An arrival ordinal is a witness locator, not a positive identity factory.
- Agy’s “exact ordered sequence of positive IDs” must not filter p,0,q to p,q
  for a no-extra-deliveries contract. Specify full vs relative order explicitly.
  Retain before/after IDs and distinguish exterior exit from erasure on receipt.
  A monitored known erasure is Unmet for exact return. An unbound handle or
  missing read is Unresolved, including under expected-absence clauses.
- Claude’s kind-only key aliases anonymous and tracked slots, and can alias
  different request bindings. Agy’s first occurrence works per structural
  labeling only if the binding is transported jointly. Unbound same-kind ID
  swaps may be alpha-equivalent as *bodies*, but not with a fixed request.
  Test both. Codex’s conservative key is the right fallback on unproved symmetry.
- Discovery should infer a port-to-port witnessed contract, not diagnose a hidden
  cell discipline by fiat. Seed named tokens in a trusted finite ordered driver;
  use held-out input orders and local seam evidence. Anonymous exterior #0/#1
  tests order of kinds, not identity. Missing links may mean no flow, blocked
  gates or an incomplete trace, not erasure. A coarsening seam can erase on a
  path through ordered owners; Preserves/Reverses likewise need not imply one
  particular internal cell. Keep observationally equivalent bodies unresolved.
- For IdentitySwap prefer Agy’s witnessed different same-kind delivery, paired
  with a protection that held in control. Claude’s count-only check cannot tell
  substitution from unrelated stock already there. No evidence of a replacement
  means Resists or ordinary deviation, not IdentitySwap.

## Vote 4 — A, inline C with an explicit numeric list

- Agy’s `C 4 F [1#0,2#1]` and `C 4 L []` are canonical, distinguish empty
  ordered from bag, and have one source of truth for initial stock. Lower
  to a Typed C vector and an owner order row in one parse; reject duplicate
  positive IDs, nonfinite owners, kind errors and capacity overflow.
- My Phase 1 O tag collides with Typed ports (`VesselTypedText.cs:140–151`).
  Q would fix the collision, but the dual stock declaration adds a consistency
  problem without paying for itself. Claude’s glyph examples denote kinds only,
  not the explicit provenance selected in Vote 3. Keep plain Typed text valid.

## Vote 5 — A, existing routes first with licensed construction fallback

- Start from the witnessed exposed blockers and local staging candidates.
  Try gated/spare routes first; allow add/retarget only when the edit alphabet
  and actors license it. Use real edit operands: `VesselTypedEdits.cs:415–422`
  delegates retarget syntax to Core. “Open” is a plan intent, not a universal verb.
- Under Vote 2, Claude’s ceil(d/w) is a lower bound, not a safe switch time.
  If d=1, w=2 and the same-kind target follows B, it sends A to staging as
  well. Cap staging route Width or bound its accepted room during a candidate,
  and require observed stage moves and target retention, not inferred timing.
- Agy’s unit-width retarget example must set/verify Width=1, direction, gate and
  actor; `@d` executes **before** settlement d (pressure timed Apply), so d
  clearing ticks requires extraction switch at d+1, not d. Count accepted pops,
  not attempts. Gate delays or competing mouths may require another candidate.
- Stage tracked/protected blockers only in identity-preserving storage and
  across non-erasing seams. Restoring with a reverse verb alone cannot guarantee
  original arrangement. Certify exact blocker IDs and any required order, or
  decline that branch. Don’t make exterior disposal the default for a head blocker.
- Bound d<=4, staging<=3, candidates<=9 per anchor including both strategy
  families, and enforce shared ticks/recordings/forks before replay. Full
  replay certifies every case. Exhaustion keeps BestPartial and reports
  Unresolved, not a proof of no plan. Test over-pop, early switch, blocked
  staging, protected restoration and max-budget truncation.

## Must fix before coding

1. Specify transactional ordered legality on every live edit and stable owner
   indexing across re-resolve. Freeze the oracle and require forced-general parity.
2. Specify strict per-pipe prefix settlement, with real award order, separate old
   stock/room, and a K=1 ordered work bound that cannot publish a partial proof.
3. Make provenance loss explicit. No identity minting from bag/air, no key
   without transported request bindings, and no planner switch based on width alone.

Vote 1: B — isolated executor, frozen oracle and forced-general differential gate.  
Vote 2: A — one winning mouth, contiguous admitted prefix up to Width.  
Vote 3: A — explicit positive root IDs and anonymous runtime tokens.  
Vote 4: A — inline C discipline and numeric parcel list.  
Vote 5: A — existing routes first, bounded and licensed add/retarget fallback.
