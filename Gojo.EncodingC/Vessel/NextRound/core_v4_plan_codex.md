# Core VESSEL-4 promotion

**Recommendation:** one Core model, resolver, tick pipeline and replay, with a count-only
allocator for the scalar case. Preserve V3 as a compatibility surface, not a second
engine. Promote physical relations and evidence; keep goal, search and noun policies
in EncodingC. Do not fold mobility or belief into this migration.

## 1. Model — one authoritative stock representation per owner

- Keep the current V3 constructors and mutable `Cap`, `InitialN`, and `Pipes`
  lists (`VesselRuntime.cs:5–35`). Absence of a rich cell stock declaration is
  meaningful: a K=1 bag reads `InitialN[c]` directly. Appending or overwriting a
  V3 cell must not require appending to a vector, parcel or discipline list.
- Store rich initial stock by local cell address as **bag vector** or **ordered
  sequence plus exposed end**, not as three parallel arrays. An ordered seed's
  vector and total are derived. A K>1 bag's vector is authoritative; any legacy
  total retained for compatibility is a checked projection, never an alternative
  write path. Reject inconsistent rich declarations at the compile boundary.
  Exterior and proxy cells store no stock or local order.
- Normalize/validate once on assembly, Init and prospective edit, without mutating
  caller inputs during recording. Scope normalized state to the current topology;
  do not cache normalization across arbitrary pre-Init mutation of legacy lists.
  K=1 legacy state continues to use N directly. For rich live owners, N and
  histograms are read projections over the authoritative vector or sequence.
- Put nullable KindMask on each pipe (unset means all admissible local kinds) and
  kind selectors on the landmark operands themselves. Keep seam maps attached
  to the corresponding material relation as immutable values. Three sparse
  inspectable relations beat lists indexed by coincidentally equal lengths.
- Keep topology `Clone()` a fresh replay root, and add/use a distinct deep
  checkpoint snapshot for state, active pipes and cursors. Deep-copy sequence,
  vector, maps, gates and edits where needed. Do not import the incubators'
  wrapper-state synchronization into Core.

## 2. Grammar and compatibility

- Keep `VesselParser.Parse` and current `VesselText.Write` entry points. Parse
  explicit V4 and headerless V4-only constructs; infer legacy V3 for headerless
  legacy input. Explicit V3 takes the legacy grammar. Today Parse skips every V
  line (`VesselModel.cs:279–304`); pin actual legacy corpus behavior before
  tightening headers. A version claim is not a substitute for feature validation.
- V4 grammar includes machine #K, bag vectors, inline F/L with IDs and local
  kinds, explicit material seam maps, pipe masks and kind-qualified landmarks.
  Parse operands into the same stock/relation structures used by construction
  and edits. No text lowering that can shift ordered metadata after bad lines.
- Preserve the V3 writer's exact header, ordering, bytes and newline behavior
  (`VesselText.cs:325+`). Write canonical V4 for rich models or on explicit
  request, preserving sequence, masks, kind operands and all seam maps.
  Explicit V3 output of a rich scene must refuse rather than silently flatten.
- Add `TryParse(text) → VesselParseResult` with code, source span and structural
  address. Existing Parse remains a throwing facade with legacy exceptions where
  observable. `VesselCoreTests.cs` is largely constructive; don't infer that
  lack of a dedicated malformed-input test makes the current FormatException
  paths removable. Add malformed V3 and V4 canaries.

## 3. Core engine and evidence

- One pipeline: apply edits → resolve → recruit/open → Offer → Accept → commit →
  Judge → Gather. Keep scalar allocation as an internal strategy, chosen only
  for an entirely scalar-compatible execution. A test-only force-general route
  runs the same phases with general allocation. No duplicated resolver, tick,
  pressure or scheduling loop. Preserve uncapped V3 behavior including scalar
  non-unit cost; determine caps from semantic features, not header spelling.
- Compile seams and both possible directions before settlement. Bag preserves
  source rotor and multi-kind-only kind rotor. Ordered offers one contiguous
  exposed prefix down one source-rotor-selected door. Commit accepted prefixes,
  append in destination award order using old room, and retain source ordinal
  separately from destination ordinal. Ordered payable exits read the head;
  structural exits do not. Keep identity-order pressure distinct from shortage.
- Stitch adds init-only KindMap to `VesselBinding`, preserving positional
  construction/deconstruction. Add codes and structural locations to refusal
  records without removing legacy Reason. Resolve bijective cycles, one-way
  coarsening and contested ownership with the same validator as TryApply.
  Use candidate edits and commit on success, preserving stable owner cursors and
  queues. No stale maps after replug, or injected stock via unsupported edits.
- `StitchWithRebase` explicitly returns per-seed-part ID transport, never
  infers the seed owner from the observer. Reopen preserves witness/loss
  semantics and does not resurrect an erased ID. Extend Assembly part lifting
  to carry maps, and remap endpoint-bearing edits as well as edit actors.
- Keep the existing ten-field `VesselPressureTrace` primary constructor and
  deconstructor (Core and both incubator recorders instantiate it). Add a
  non-positional evidence member with typed/unit transfers, typed/identity
  details, optional snapshots, structural refusals and completion/cap status.
  Distinguish not captured from captured-empty. Preserve legacy event order and
  provide a legacy view for consumers relying on old record equality.
- Pressure, projection and runner consume one scheduled replay and frame
  sampler. Instrument decisions where they occur, not by reimplementing
  recruitment or parsing refusal strings. Budget snapshots and emitted units;
  scalar/default replay need not allocate parcel logs. Incomplete rich ticks
  cannot certify absence or completion.
- Rule A is a qualified projection, not another executor. Verify initial
  topology plus scheduled dependencies and observation domain, including
  signal links and work caps. Bag projection and typed→scalar collapse are
  different laws. Rule B erases ID only on committed erasing crossings.

## 4. Unified EncodingC and retirement

- Extend the local `VesselGoalClause` union in Plan, not the Core physics model.
  Add optional Kind to Count/Flow preserving legacy constructors; add parcel
  placement, witnessed delivery and precisely scoped order. One case replay
  evaluates typed/count/word/order alongside Phase, Expectation and Passivity.
  Resolve roles per frame; never treat invalid roles, open endpoints or a
  capped trace as negative evidence. Preserve Fiat and counterfactual guards.
- Keep the M1 planner's cost-layered search, binder, budgets, BestPartial and
  MinimalityUnproved. Feed room/kind contention and buried-parcel anchors into
  it as local evidence. A staging candidate must witness accepted pops,
  preserve protected blockers and isolate extraction before explaining success.
  Do not import the two smaller planners or use a global role score.
- Extend `VesselFacetSlice` and `VesselHarness` with negotiated maps and
  explicit ID/owner rebasing. Keep paired driven/control cases, withholding
  Supports on standing protection failure. Contamination and IdentitySwap
  require scoped witnessed effects, with swap kinds compared in one coordinate
  system. `VesselDualCheck` compares actual composed driven schedules, both
  clause directions and all cases; missing evidence is not duality.
- One body key serializes operational topology, discipline and ordered stock.
  First-occurrence parcel alpha-renaming transports goal bindings jointly.
  Preserve incidence/pipe order and freeze bag multi-kind labels unless a
  symmetry proof transports kind rotors. Unbound handles and unproved external
  symmetries yield no reusable key. Keep body key separate from replay identity.
- Extend role induction with witnessed typed and order relations on ports;
  propagate unknown trial coverage, rather than treating a blank or capped
  trial as a negative. Keep noun origin and slice selection in Nouns.
- Retain Typed/Identity only as migration oracles while gates are running.
  Final tree has no alternate production tick, certify or harness entry points.
  Port tests by responsibility, physical laws to Core and wall breakers to
  EncodingC. Keep frozen baseline fixtures rather than forwarding executors.

## 5. Migration gates in order

1. Capture baseline writer bytes, revisions, traces and known refusal behavior.
   Add direct V3 mutation, timed edits and clone-isolation probes before changes.
2. Land model/text/seam and settlement with forced-general differential parity.
   Gate all 369 baseline Core tests, 210 scalar blocks, randomized typed/ordered
   worlds, seam/cursor changes and exact quantum boundaries. Compare full
   histories, not merely counts; keep an allocation/time guard for scalar.
3. Gate Projection/Diff/Operators/Expectation/Refine before migrating Plan.
   Existing WorldRevision hashes writer text + ordered edits
   (`VesselProjection.cs:282–297`); preserve V3 bytes/hash, and use full V4
   semantics rather than scalar projection for the new identity. Do not use a
   short hash alone to prove SameWorld for rich traces. Preserve asymmetric
   gaps, unloaded lanes, contradictions vs AllMask, and raw versus canonical
   revisions. Refuse destructive legacy transformations not yet V4-aware.
4. Port higher-layer suites, sealed replays and blind fixtures. Require negative
   controls for ID collision, unknown read, invalid live edits, staging, cap
   and dual cross-case comparisons. Run `dotnet test Gojo.slnx` with the old
   behavior assertions intact and no new warnings. The M2 18-file hash lock
   and M3b Typed hash lock cannot survive an intentional promotion: preserve
   their manifests as baseline provenance, replace active freeze checks with
   compatibility fixtures and dependency/hygiene gates. Delete the incubators
   only after the ported gates pass and no production call sites remain.
