# M3b peer code audit — Codex

**Verdict: hold the certification and discovery gates.** The single-mouth prefix
allocator and incoming award order look sound for valid, uncapped ticks. The
largest defects are wrong-ID certificates after harness rebasing, unsupported
negative evidence, and discovery classifying unrelated anonymous stock as erasure.

Static audit against the unified blueprint. Citations below are relative to
`Gojo.EncodingC/Vessel/`; implementation filenames are under `Identity/`.
No tests were run. The main checkout’s Core/Vessel and Typed directories compared
byte-for-byte equal to the corresponding worktree directories.

## Critical (C)

### C1 — Harness rebasing can certify delivery of the wrong named parcel
- **File & line:** `VesselIdHarness.cs:92–101,117–120,248–289`;
  `VesselIdStitch.cs:76–110`; `VesselIdCertify.cs:55–60,345–350`.
- **Repro:** Give each of two drivers its own seed 7. Put a response on driver 0
  asking for its 7 at its receipt. Route only driver 1’s 7 into that receipt.
  Stitch correctly produces distinct IDs; the flat lookup silently overwrites
  driver 0’s mapping with driver 1’s. A body→driver protection can likewise pick
  the recipient’s 7 rather than the seed’s 7. Separately, a missing old ID that
  happens to equal another parcel’s newly assigned number passes KnownSeedIds.
- **Fix:** Bind every raw positive handle in its **seed part** before composition
  (not the observed owner, which can differ). Transport with that part’s map.
  Reject ambiguous or missing handles, including elements of order clauses.
  Do not pass raw IDs through on lookup failure. Test both wrong-positive
  scenarios, including an unbound old ID numerically equal to a new ID.

## High (H)

### H1 — Missing roles can establish absence or zero flow
- **File & line:** `VesselIdCertify.cs:345–379,398–430,479–504`;
  goal contracts in `VesselIdClauses.cs:27–51`.
- **Repro:** Seed a real parcel elsewhere, then require its nondelivery to c99
  on a one-cell owner. This reaches. An exact empty order on the nonexistent
  cell or a typed max-zero flow with kind 99 does too. Explicit counterpart
  and pipe-owner indices are unchecked. A formal proxy with no incident pipe
  produces no open-skip event, so the nondelivery guard does not save it.
- **Fix:** Validate owner, cell, kind and filter roles from topology across the
  window, before concluding zero. Make flow clauses explicitly owner-only or
  resolve a supported proxy per tick. Invalid/omitted evidence must return
  AbsentRole/Open/Unobserved, not Met. Require a complete observed domain for
  exact order, including empty expectations.

### H2 — Exit order is sorted using another cell’s arrival ordinal
- **File & line:** `VesselIdCertify.cs:406–414`;
  `VesselIdRuntime.cs:801–861`.
- **Repro:** FIFO source offers A then B through one pipe; a second source
  supplies C through another, and an ordered destination accepts A,C,B.
  For a stronger isolation, query machine-wide outgoing order across several
  destinations: independent first arrivals all have ordinal zero, so the sort
  splices separate receiver clocks and can certify a total order that the
  model never defined. Even a single source can have this problem over a bag’s
  multiple doors; ordered single-mouth prefixes themselves are unaffected.
- **Fix:** Retain a source offer/accepted ordinal as well as destination award
  ordinal. Restrict ordered observations to a single resolved owner or define
  relative per-pipe/per-owner order; refuse total order across independent
  clocks. Add an exact outgoing-order negative control with multiple receivers.

### H3 — A path can create an unbounded material source or defeat case cuts
- **File & line:** `VesselIdCertify.cs:41,101–130,146–183`;
  `Typed/VesselTypedCertify.cs:86–103`; `Typed/VesselTypedEdits.cs:125–133`.
- **Repro:** For an empty ordered receiver and a positive count goal, submit
  `cell *` plus `add <new>-0 1`. The inherited Fiat guard checks three-token
  stocked cells but permits the two-token exterior source. Also, a case probe
  that cuts a pipe can be undone by path `recruit` at the same tick; path guard
  only checks the inert actor set. An inert machine’s own later probe can still
  add/recruit after the one-time cuts, and invalid inert indices are ignored.
- **Fix:** Use an identity-specific parsed edit guard to distinguish append of
  empty finite storage from exterior source creation. Adopt the probe-cut
  restrictions from Core-facing `Plan/VesselCertify.cs:218–225,463–475`.
  Validate inert roles and enforce inertness at settlement, or reject later
  conflicting probes explicitly. Use parsed verbs rather than space-sensitive
  StartsWith for @0 additions.

### H4 — Extra anonymous background stock is classified as identity erasure
- **File & line:** `VesselIdDiscovery.cs:162–216,257–296`.
- **Repro:** Give the output ordered cell two anonymous preloaded units. Keep
  both named probe parcels at a separate input via a gate that is closed during
  replay, but whose pipe is counted by the topology BFS. The first two receiver
  awards are 0,0, so ProbeOrderPair emits IdentityErasing even though neither
  named parcel crossed an erasing boundary. A later paid run can also infer
  atoms from partial data: neither probe rejects all structural/cap failures.
- **Fix:** Pair with a background control, require accepted entry of both
  specific seeds, and attribute erasure to their actual accepted loss records
  on the tested route. If anonymous output cannot be linked to the probe, leave
  the relation unresolved. Check full refusal/cap status before reading either
  driven or control. Exit path length may bound scheduling but cannot prove flow.

### H5 — Head-block discovery attributes an unrelated branch to the output
- **File & line:** `VesselIdDiscovery.cs:236–243,267–296,303–360`.
- **Repro:** Split an input into two reachable branches. A selective exit on
  branch A is blocked and the advertised out-port is on B. The event needs only
  a source reachable by both kinds and a mask check, with no link from the
  blocked pipe to that out-port. The paired control cuts both feed and drain,
  rather than testing admitted flow with the same output intervention.
- **Fix:** Compare against a pass-kind-first control with the same drain.
  Require an accepted control passage through the tested pipe to the output,
  and a seed-correlated HeadBlocked on that pipe in the driven run. Use compiled
  directional masks, resolved owners and actual execution, not reachability as
  evidence. BFS already handles fixed Neg; it does not establish gate state.

### H6 — Prospective edit gate misses contested retarget and invalid idle plug
- **File & line:** `VesselIdEdits.cs:94–138,152–235,239–257`;
  `VesselIdRuntime.cs:169–240`.
- **Repro:** Two machines share an exported owner, but only one’s proxy is used.
  Retarget a pipe of the other machine onto its idle proxy. The edit checks
  contention for plug/add/spare, not retarget. Direction compilation does not
  check taker exclusivity. TryApply returns true and Resolve subsequently
  refuses one taker. Likewise a live plug on an unused proxy can target an
  invalid lane; peer validation passes and no used pipe triggers a compile check.
- **Fix:** Validate **all changed bindings and touched taker incidences** against
  a prospective resolved world before committing; explicitly check used and
  unused endpoint legality. Reuse the same resolver rules for raw worlds,
  stitch and edits. Preserve the original state/reference on refusal by staging
  changes on a candidate, rather than substituting cloned references on rollback.

### H7 — Malformed Identity data can throw before validation reports refusal
- **File & line:** `VesselIdModel.cs:109–117,144–175`;
  `VesselIdCertify.cs:49–60`; `VesselIdText.cs:191–207,224–225`.
- **Repro:** Construct a K=2 ordered cell with one entry in InitialVec[0].
  Typed.Validate reports a malformed vector, then identity validation indexes
  that vector up to K and throws. A shortened InitialParcels table with an
  ordered discipline can throw even earlier in Certify’s pre-validation writer.
  Out-of-range enum values on owned finite cells are also treated as LIFO.
- **Fix:** Stop dependent validation after shape failures; validate discipline
  values and safe index bounds before fingerprinting or executing. Use a deep
  safe snapshot for CallerUntouched (same state object is not proof of unchanged
  contents). Add direct-construction cases through Record, Stitch and Path.

### H8 — Identity text round-trip loses a negotiated kind permutation
- **File & line:** `VesselIdText.cs:97–123,181–186`;
  `Typed/VesselTypedText.cs:191–201`; seam exercise
  `VesselM3bWallBreakerTests.cs:341–380`.
- **Repro:** Round-trip a valid stitched K=2 world with a swap map [1,0].
  Writer emits just peer.lane. Parse reconstructs equal-K identity, silently
  changing the selected kind; a coarsening map is also not represented. This
  writer is used as an untouched fingerprint, so it cannot see map mutation.
- **Fix:** Serialize the negotiated map in an Identity-only suffix lowered into
  validated metadata, or explicitly refuse unsupported serialization. Check
  resolved maps and replay outcome after Write→Parse. If writing live templates
  is supported, also cover recruited/cut Active state (`:214–226`).

## Medium (M)

### M1 — Body key loses invalid-handle distinctions
- **File & line:** `VesselIdBodyKey.cs:121–136,348–359`.
- **Repro:** Bind [99,99] versus [99,100] on a body containing neither handle.
  Both return [-1,-1] and identical keys, erasing whether two obligations refer
  to the same handle. Negative handles alias anonymous 0 too.
- **Fix:** Require bindings to name live root seeds (or explicitly named external
  scopes) and return unresolved/Unique on invalid input. Keep the existing
  lexicographic full-state tie-break, which already incorporates mapped goals
  for valid bindings. For composed-scene keys either transport remote owner
  kind coordinates jointly or conservatively leave external maps fixed.

### M2 — Swap classification ignores the actual comparison domain
- **File & line:** `VesselIdHarness.cs:103–108,177–191,211–236`.
- **Repro:** For ParcelDelivered constrained to peer X, provide a same-kind
  unrelated delivery from Y in the same machine/window. It can label the breach
  IdentitySwap because counterpart/pipe filters are ignored. ParcelAt can label
  an already present unrelated same-kind resident a swap without any crossing,
  or miss a real swap behind a resolved proxy. Comparing original seed kind
  to destination-local kind across [1,0] also misclassifies.
- **Fix:** Share the observation-owner resolver and filters with the certifier.
  Require a different positive parcel’s witnessed comparable crossing. Compare
  against the expected kind in the same owner coordinates, e.g. from the
  matched control witness, not the original seed kind.

### M3 — Planner cannot isolate staging against active or auto-recruiting siblings
- **File & line:** `VesselIdPlanner.cs:169–187,190–255,297–335`.
- **Repro:** Have two active extraction pipes and a same-kind target under
  one blocker. Retargeting the first leaves the second open; set _orot/pipe
  order or pre-stage pressure so the second wins while staging is intended.
  The existing-route branch also skips cutting auto-recruiting spares. A
  timed protected exact receipt can pass later after early blocker contamination
  unless the user happened to submit a separate guard. Cross-machine extraction
  through an existing proxy can be missed outright by the om==target restriction.
- **Fix:** Resolve and isolate all competing extraction doors before staging,
  or require the phase trace to prove the chosen blocker actually entered
  staging and no early target receipt occurred. Use accepted pops to justify
  the cutover, not depth alone (d+1 itself is correct when d unit pops occurred).
  Enumerate existing pipes by resolved direction and owner. Use baseline
  tick-local topology/room rather than root indices for pipes added by probes.
  Preserve bounded search, with no claim of global impossibility.

### M4 — Discovery meters and unsupported cases collapse to empty observations
- **File & line:** `VesselIdDiscovery.cs:65–110,124–147,190–195`.
- **Repro:** K=3 body returns no probes despite the K>=2 blueprint. An exhausted
  meter also returns a plain empty atom set. A contract with only forbidden
  atoms accepts an empty hold-out observation; a denied negative training probe
  can also count as negative evidence. Short requested horizons are silently
  extended for order probes.
- **Fix:** Return completeness per probe and tri-state contract checks. Never
  treat denied reservation as observed absence. Support K=3/4 using explicit
  typed stimuli or report unsupported. Honor the supplied horizon or expose
  the recorded extended horizon as part of the trial contract.

### M5 — OrderHeld leaks into scalar shortage; cap still commits a partial tick
- **File & line:** `VesselIdRuntime.cs:689–707,1016–1037`;
  `VesselIdPressure.cs:288–310,394–420`.
- **Repro:** Width-2 selective winner offers one admitted head then finds a
  non-admitted next parcel. It emits OrderHeld, but D=1 also produces Core
  ShortAtSource when no sibling exists. For the cap case, a K=1 ordered source
  with limit+1 admissible units commits the bounded prefix and continues the
  recording. Certify refuses the trace, but raw/discovery clients can still
  consume the partial tick and later state as complete evidence.
- **Fix:** Track reason-specific unoffered amounts; keep the order-held portion
  out of Core shortage. Preserve the exact-limit check. Give mixed cap failure
  a terminal incomplete status and make every consumer respect it; if atomic
  failure is chosen, stage recruitment/rotors and do not commit the prefix.
  Do not change delegated M3a cap behavior.

### M6 — Rule A classification is static but overstates independent replay
- **File & line:** `VesselIdCollapse.cs:40–65,69–110`;
  `VesselIdRuntime.cs:538–563`.
- **Repro:** Put a K=1 bag-only exterior producer with width >4096 beside an
  unrelated ordered machine. The analyzer calls the bag component collapsible.
  Standalone Typed K=1 is uncapped; the mixed world is capped. A future timed
  plug can also connect components classified as separate, since Analyze takes
  no schedule. This is not a K=1 slurry check: all-Bag mixed-kind seam legality
  remains Typed’s, rather than requiring a K=1 transformation.
- **Fix:** Document result as static structural eligibility conditional on
  fixed bindings and identical work domain, or accept a schedule and work
  policy; gate whole-scene delegation separately. Test independently projected
  component histories, including a capped counterexample.

### M7 — Force-general audit does not exercise invalid/live parity contract
- **File & line:** `VesselM3bParityTests.cs:26–73,131–148,216–229`;
  `VesselIdEdits.cs:197–230`; `Typed/VesselTypedEdits.cs:368–379,429–455`.
- **Repro:** Start an all-bag typed scene with an unrelated typed-invalid pipe
  already skipped by Resolve, then replug a different valid proxy. Identity’s
  live plug recompiles all local pipes, while Typed checks only the touched
  proxy’s pipes. Forced-general can return an edit refusal instead of retaining
  the preexisting skipped-pipe refusal. Current random suite only uses unit-cost
  fixed-forward pipes and an optional cell append; I3 just compares delegation
  to its callee.
- **Fix:** Define parity including refused states by sharing matching validation
  scope or documenting the narrower domain; test scheduled negative/reversible,
  gated/spare, sockets, replug and cap cases. Compare Typed details, structural
  refusals, quantum flag and all copied state arrays/topology in I1. Make I3
  a forced-general component comparison, not a delegation self-comparison.

## Low (L)

- **Malformed parcel lists:** `VesselIdText.cs:129–160` drops empty comma
  fields, so `[1,,2,]` parses as `[1,2]`. Keep empty fields and reject unless
  the entire interior is empty. Include malformed-list and bound-map round trips.
- **Bridge assertions do not check every ledger entry in both directions:**
  `VesselIdRuntime.cs:503–512,941–975`. A corrupted same-owner move record
  is not checked if the parcel’s owner did not change, and start duplicates
  overwrite each other. TryAdd at the start and validate each positive
  transfer against before and after inventories, including erasing moves.
  Retain M3a’s independent per-bijection-class check rather than only aggregate
  balance if extending mutation-based tests (`Typed/VesselTypedRuntime.cs:873`).
- **Harness invalid slot throws:** `VesselIdHarness.cs:50–81`. DriverPublishes
  with an out-of-range DriverMachine indexes Drivers before Stitch can refuse.
  Validate part, direction and material/signal slot shape first.
- **Hygiene:** `VesselM3bDiscoveryHygieneTests.cs:198–251` correctly pins Typed
  hashes and scans the requested forbidden categories, but allows any 12+
  Identity files, not the complete manifest. Assert named files and keep the
  existing Core 18 hash gate (`VesselM2HygieneTests.cs:12+`) in the release suite.
  No prohibited inheritance or forbidden numeric/diagnostic API use found.
- **Test priority:** J1–J5 exercise prefix, shared room, order and erasure well
  (`VesselM3bKernelTests.cs:16–255`), but J5 does not actually attempt a live
  reverse rollback. K1–K4 use mostly local, unambiguous handles and clean routes
  (`VesselM3bWallBreakerTests.cs:20–380`); add cross-part collision, negative
  scope, contested retarget and competing-door cases. L1/L2
  (`VesselM3bDiscoveryHygieneTests.cs:53–195`) need invalid-handle, preloaded
  anonymous-output, partial-meter and disconnected-branch controls.
