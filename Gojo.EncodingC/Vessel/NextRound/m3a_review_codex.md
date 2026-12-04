# M3a Phase 2 — Cross-review and ballot

**Recommendation.** Use the standalone Typed spike with owner-local stock and
precompiled maps. Keep one genuinely independent scalar parity gate. Test perspective
as a change of focus first, then test reconstruction under an explicit role swap.
Neither a canonical hash nor a read-only shadow is a substitute for execution evidence.

## Confirmed constraints and one clarification

- Freeze all 18 Core files. Incubate in EncodingC/Vessel/Typed. Promotion is a separate decision.
- A pipe drawing from exterior in a typed region must narrow to exactly one admitted
  source kind. A separate supply operand, if retained, must agree with that singleton
  mask. Check reverse directions too. Exterior sinks accept any admitted kind.
- Offer selects kinds before accepting room. Each accepted quantum consumes the
  next item from that pipe's offer sequence. One receiving rotor and one start-room
  budget cover the whole owner cell. A rejected offer has not left its source.
- Union-find validates bijective correspondences only. Collapse is a directed
  boundary, never an equality edge.
- “World revision equality” applies to two views of an identical ordered root and
  schedule. It is not a general invariance claim under program rewriting.

## 1. Runtime and landmarks — B, standalone without ghosts

Claude is right about where the complexity lives: duplicating Judge, Grow/Sync,
and Gather can break parity long before typed allocation does. Core does expose
`Word`, `Step`, `Judge`, `FreshState` and `Gather` (VesselRuntime.cs:81–103,
450–519,777–803). Reuse public pure helpers where their assumptions fit.
Do not put a second material graph under Judge in the executor.

Ghosts aren't invisible. `VesselEdits.cs:211–223` appends new owned or proxy cells
using Cap.Count. With two real cells and one ghost, a legacy append creates cell 3,
not cell 2; a subsequent `retarget ...-2` can land on the ghost rather than the
new cell. Hiding that index in the typed projection doesn't change Core's ref
resolution. Sync grows State and re-resolves against the expanded machine
(`VesselEdits.cs:413–442`). `VesselProjection.cs:109–110,282–295` derives revision
from the written root and edits and then records a fresh replay, not a view of
the side-table state. Hide ghosts in one writer and you now have two replay
languages. With strictly no ghosts on the K=1 path the append example doesn't
break legacy parity by itself, but it still breaks the proposed typed timed edits.

The ghost sketch also writes `n0[c][k]` when constructing post-move state. That is
one tick stale if n0 means start stock. Even a corrected n1 doesn't fix indexing.
Option C is not safe if implemented by overwriting L after ordinary Judge:
Judge writes marks and consumes them in goal/join passes (Runtime:450–499).
Overwriting before Judge loses the new words, overwriting after leaves ledgers
stale. A pure K=1 shadow *as a diagnostic oracle* is fine, not the typed observer.

Codex/Agy owe more than “copy Judge.” Budget M3a-1 explicitly for legacy Init,
hysteresis, atom reads, path traversal, goal ledgers, agrees/joins, timed socket
sampling and dynamic incidence order. Stage an early timed-cell + plug + landmark
case next to a contested rotor case. No Core fallback on those parity probes.
Agy's proposed conservation formula also needs the legacy Cost debit delta,
plus exterior and collapse ledgers. Cost-one conservation is not the K=1 oracle.

## 2. Kind cursor — A, only multi-kind offer draws advance it

A forced singleton can consume its own lane without steering the policy for
an unselective draw that happens to share the cell. This is a deliberate change
from my Phase 1. If the cyclic order is 0,1 and a #0 selective pipe offers first,
rule B forces the next bulk draw to #1 even when the bulk cursor was at #0.
If the singleton always offers first and stock is replenished every tick, that
pattern can starve #0 *on the bulk route* indefinitely. Rejecting that unrelated
offer downstream doesn't prevent the cursor disturbance.

Implement the choice against the **compiled effective** source admissibility
set, not the size of the authored mask if a seam narrowed it. With a singleton,
reserve directly and leave _krot unchanged; a multi-kind eligible set scans from
the cursor and advances per successful reservation, including rejected offers.
A multi-kind set with only one kind currently stocked is still a multi-kind
draw. Neither rule warrants a universal no-starvation claim under changing
masks, contention or rejection. Prove bounded fairness only for a stated
stable all-kind subsequence. Test restocked mixed/forced traffic, a rejected
prefix, and transported cyclic order as well as labels. K=1 always offers the
only kind, with no change to _orot/_irot.

## 3. Seam execution — 3a A, 3b B

**3a: owner-local counts, precompiled per-direction tables.** Adopt Claude's
precompiled mapping, not because normalization necessarily erases collapse
(my plan keeps it separate), but because no execution operation needs a
world-wide kind identity. Each quantum needs source owner, owner-local kind,
pipe, and destination owner-local kind. Build both direction tables when a pipe
can reverse. A two-proxy pipe on different permutations is the useful canary.
Compiled tables can encode a typed refusal before a transfer without widening
storage with unrelated world's lanes. Agy's `WorldKindMask >> k` is not sound for
arbitrary disconnected components: K ≤ 4 per machine does not bound total W
below 32, and C# shifts on int wrap the count. A dense W vector also hides the
bounded local state discipline. Union-find can still validate global consistency
on declared bijections without making its representative a material address.

**3b: refuse dose seams in M3a.** A flag on a proxy does not authenticate the
purity of a bulk stream, especially after replenishment or prior collapse. It
also risks letting a reverse draw mislabel what the typed owner held. Use a
declared singleton exterior or a genuinely typed source. Report that an
independently established pure dose could be a future measured-input operation,
not an inverse map. Keep admitted collapse explicitly into an owner and validate
all reachable incident directions, not just Tick 1. A formal slot without a
map remains open. Neither missing map nor a many-to-one inverse means zero stock.

## 4. Authoring and Cost — 4a B, 4b B

**4a:** API construction in the spike. For blind authoring, show VESSEL-3
topology plus a strict numeric companion table for arities, vectors, seams,
masks and gauge coordinates. This is enough to inspect and exchange fixtures
without committing to a textual superset. `VesselText.TryParsePipe` and
`TryParseLandmark` are public (VesselText.cs:112,189), but line-level parsing
does not validate cross-machine maps, timed address translation or collapse.
The test should exercise admitted meaning, not a prematurely frozen serializer.
Use a single typed writer for diagnostics if needed, never as the only identity check.

**4b:** K≥2 unit cost in M3a. Claude's singleton Cost generalization can be
made coherent with an explicit paid-versus-accepted ledger. It is not needed
for the four wall fixtures, and removing it makes Rule A reviewable.
If a mixed cell holds (1,1), total stock two can pay scalar Cost=2, but no
single kind can pay it. That's an exact non-collapse counterexample.
Keep full Cost behavior at K=1. Explicitly book debited versus accepted counts
on its parity path and prove that refusing typed Cost never falls back to
silent thinning or manufactured spare stock.

## 5. Dual conformance — A, with a stricter canonical check

Run two separate tests. On the same ordered stitched root swap projections
and response/protection roles; assert the same raw WorldRevision and exact
ordered crossings through `VesselCertify.Path`. Prove the asymmetric full
receipt case yields the same actual payment/blocked-goods episode and that
neither side certifies the two-leg contract. Use nonvacuous paired leg bounds,
not “any avoidance is dual to any response.” Also test a composed two-hop
chain, with start stock forcing t1 into the grocer and t2 into the customer.

Then exercise a real body↔driver harness swap with a declared role transport,
comparing the **driven** cases, not necessarily their different controls.
Use a symmetric no-contention fixture and lower all body/driver endpoints,
part paths, probes and clauses. Assert exact equality of a transported
canonical recipe in the original reference address basis, plus accepted
event equality. If exposed as CanonicalRevision, derive it from that
verified recipe only. Claude's sort by VesselBodyKey.Structure doesn't
supply a bijection (ties are easy) or rewrite proxy, socket and probe
operands. Even with rewrites, reordering active contenders can change which
pipe gets one slot (VesselRuntime.cs:871–886,950–975). Keep that as a
counterexample, not a failure of the perspective law. My Phase 1 same-root
test alone is too easy to pass tautologically; the harness reconstruction is
the useful second gate. Flipping Orient on just one side of a gated socket
can change *behavior*, not merely the displayed word. Test basis transport
separately from an unmatched polarity flip.

## 6. Typed integration — B, explicit typed certificates and collateral

`VesselGoalClause` is an open abstract record (Plan/VesselGoal.cs:16).
That does not make its consumers open. Plan/VesselCertify.cs:598–600 refuses
unknown clauses. Nouns/VesselFacetSlice.cs:175–186 rejects them as not
grounded; its key serializer at 237–253 doesn't encode them. Nouns/
VesselHarness.cs:416–448 leaves unrecognized clauses unrebased or returns a
default M0.c0 site. The collateral classifiers inspect known clause types
and untyped accepted evidence (Nouns/VesselCollateralClassifier.cs:319–340).
Subclassing alone can refuse a valid typed slice, attribute the violation
to the wrong site, or lose the source of contamination.

Keep typed Count/Flow, transport, projection and certificate in Typed.
The certificate should carry both local kinds, accepted amount, owner
addresses, passage, case/window, blocked attempts and precise gaps.
Keep the additive meter contract and bounded frontier semantics, not a fork
of every M1 feature. Use M2's paired-control classification discipline over
typed evidence. Contamination is proved by a forbidden-kind arrival or
protected occupancy breach under the selected contract, compared to matched
control; these are different claims. Transient forbidden arrival followed by
drain must fail a zero-arrival constraint even if a terminal Count is zero.
Keep optional rank/order hints out of the substrate.

For A10, derive a room prerequisite from the existing shared owner and bind
only an authorized occupied-lane drain. For B05, repair one nominated
route then verify both outputs plus conserved accounting. Agy's subtract-mask
candidate must refuse an empty mask or use explicit cut; never reinterpret
zero as unrestricted. In S/G induction use reachable *bound* endpoints,
resolved order and a readiness/room contrast. An atom that identifies a
static missing edge does not certify an observed clog or causal blockage.
For keys, preserve lane order where the kind cursor can see it, seam
mapping, state and horizon. On capped canonical search, don't share evidence.

## Must-fix before coding

1. Lock the timed-edit/Judge parity canary and the distinction between raw
   WorldRevision and transported recipe equality before writing the kernel.
2. Specify per-direction collapse validation, offer order, bounded **quantum
   work** and cursor behavior; a meter that caps ticks alone cannot bound a
   single huge exterior Width or its offer sequence.
3. Write the typed locality and collateral contracts before integrating:
   one shared room, no silent inverse, no scalar fallback for unknown clauses
   and no “zero contamination” inferred from an omitted or refused read.

## Ballot

Vote 1: B — standalone typed settlement and native observation; no ghosts.  
Vote 2: A — only multi-kind eligible draws advance the kind cursor on offer.  
Vote 3: 3a A + 3b B — compiled owner-local maps, no dose seam.  
Vote 4: 4a B + 4b B — constructors plus numeric fixture data; K≥2 unit cost.  
Vote 5: A — same-root views and harness reconstruction with exact transported recipe.  
Vote 6: B — distinct typed clauses, certificates, and scoped collateral.
