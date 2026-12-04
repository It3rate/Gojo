# M3a — Dual stitch conformance and selective flow through one shared room

**Decision.** Freeze the 18 Core sources. Incubate one typed reference executor in
`Gojo.EncodingC.Vessel.Typed`, use machine-local anonymous lane coordinates, and
make literal VESSEL-3 at K=1 the differential oracle. No new public text grammar,
per-unit identity, dynamic ownership, conversion, density, rank or float.
This milestone tests selective transfer, not how real matter acquires its kinds.

## 1. Audit — exact scalar rules to preserve

Locations below refer to `Gojo.Encoding/Core/Vessel/` in the supplied baseline.

- `VesselRuntime.cs:639–740` enumerates owned cells in machine/cell order.
  Proxies resolve directly to an owned exported cell, never another proxy; they
  don't hold additional stock or room. Formal and dangling endpoints differ.
  The taker pass inspects **both written ends of all pipes**, even cut or dormant
  ones. One foreign machine may take via several pipes or alias lanes; a later
  different machine loses its conflicting pipes in raw Resolve. Owner-local
  pipes remain legal. Keep endpoint-level causes even when one pipe is skipped.
- `VesselStitch.cs:67–118,121–160,163–201` checks formal slots, duplicate binds,
  target existence, lane kind, optional opposed orientation, and takes grouped
  by resolved owner cell before cloning and committing. Unlike raw Resolve,
  a contested Stitch refuses the transaction. Preserve that distinction.
  Word sockets publish support without taking; neither orientation nor a new
  kind lane manufactures extra authority to take.
- `VesselRuntime.cs:617–636,757–774` initializes fresh state, judges once,
  gathers, resets goal ledgers and judges again. A live re-resolve preserves
  surviving owner-address cursor positions. Timed @0 edits precede Init;
  @t edits precede Tick in their submitted order (`VesselProjection.cs:112–188`).
  A timed socket edit's targeted sampling semantics must be preserved too
  (`VesselRuntime.cs:807–829`, `VesselEdits.Sync`).
- `VesselRuntime.cs:832–888,89–103`: Recruit promotes a non-skipped dormant
  spare when every recruit gate holds. It may transfer that tick. Open checks
  active, Skip, ordinary gates and Step. Step requires a singleton use word,
  applies Neg, suppresses both at-mark states, and maps sign to endpoints.
  The authored incident list includes active non-skipped pipes even if gated
  shut or directionless, and a same-owner pair is listed only once. Do not
  filter those slots away when reproducing rotor indices.
- `VesselRuntime.cs:892–931`: finite sources scan incident slots from
  `_orot`, reserve Cost from start stock per offered quantum, cap offers
  by Width and advance on **offer**, even if it won't be accepted.
  Exterior sources offer full width without using a finite stock cursor.
- `VesselRuntime.cs:934–975`: finite targets use **start** room, not room
  released during this tick. `_irot` selects one offered quantum per hit
  across incoming pipe slots and advances on acceptance. Exterior targets
  accept all offers. Never run one independent acceptance pass per kind.
- `VesselRuntime.cs:978–1053`: apply accepted moves together; finite sources
  pay Cost per accepted output unit, finite destinations gain one. Rejected
  reservations are not debits. F and cumulative T use Step's sign; B is
  offered minus accepted; D is Width minus offered only on resolved moves
  from finite sources. Judge all settled states, then Gather a snapshot of
  peer words, reorienting when faces differ (777–803). A gathered word can
  affect the *next* tick, not the move already settled.
- `VesselPressure.cs:151–156,242–271,323–369,404+` retains pre-move room/
  gate context, classifies skip and allocation pressure, and reports
  signed crossings with resolved owners. Use typed stage/address evidence,
  not refusal messages. `VesselDiff.cs:66–76,161–264,425–464` preserves
  before/after selection and unread/open/refused distinctions. A revision
  is not collision-proof lineage. Typed reads must also retain the kind map.

## 2. M3a-0 — same exchange, two focuses

Use Core `VesselAssemble.Combine` / `VesselStitch.Stitch`, and call M1
`VesselCertify.Path` twice over **the same ordered stitched root**, edits,
and horizon. Swap driver/body **roles in the query**, not machines in the
executor. A raw order-swapped serialization cannot have the required same
WorldRevision: `VesselProjection.cs:280–295` hashes written machine order and
numeric edits. A separately reoriented or reordered run gets a transported
trace comparison, not a raw revision-equality claim.

```csharp
public readonly record struct ExchangeLeg(VesselPassageAddress Passage,
    VesselLaneRef FromOwner, VesselLaneRef ToOwner, int Tick, int Amount);
public sealed record ExchangeView(IReadOnlyList<ExchangeLeg> Incident,
    VesselPhysicalGoal Response, VesselPhysicalGoal Protected);
```

Buyer starts with one unit in its funds cell and an empty goods receipt.
Seller starts with one good and an empty funds receipt. Each has one pipe
from its stock to a formal proxy of the other party's receipt, width and cost
one. Bind both in one Stitch, each to a different owner-cell. At t1 the same
two accepted events should be visible from either focus, joined by occurrence,
pipe and ordered owner endpoints; preserve t0 and t2 as no-transfer samples.
Lower buyer response as exactly one inbound good and buyer protection as
exactly one allowed debit from funds, with no excess. To the seller, those
are the corresponding debit protection and payment response respectively.
Test equal translated **leg constraints**, not that arbitrary avoidance
predicates must be complements of responses. Compare exact event evidence
and WorldRevision, plus unchanged inputs and nested witness preservation.

Three-party control: farmer has one unit, grocer's receipt/store starts empty,
customer's receipt starts empty. Farmer pushes to the grocer at t1; the grocer
pushes from its owned store to the customer at t2, not t1. Compose nested
farmer/grocer first, then the customer using lifted seams. Observe both legs
without a second foreign taker. Verify t1 grocer occupancy and t2 arrival.
Asymmetric control: set goods receipt capacity zero while payment receipt is
open. Payment still settles, opposite leg emits B=1, and neither view can
certify the *two-leg* agreement. Add contested and wrong-lane stitch negatives.
A separate opposing-face socket test must flip support without changing
the material ownership or burning a second copy of an event.

## 3. M3a-1 — smallest typed kernel and explicit stitching

Proposed sketches (frozen copies on admission; constructors below are inputs
for a validator, not permission to mutate or throw on structured input):

```csharp
public sealed record TypedCell(int? Capacity, IReadOnlyList<int> Initial);
public readonly record struct TypedLane(int Machine, int Kind);
public readonly record struct KindPair(int SlotKindIndex, int OwnerKindIndex);
public enum MapLaw { Correspondence, CollapseIntoOwner }
public sealed record TypedSeam(VesselBinding Port, MapLaw Law, IReadOnlyList<KindPair> Map);
public sealed record TypedGauge(int Landmark, int Cell, int Kind, int Threshold);
public sealed record TypedPipe(VesselPipe Shape, int KindMask, int? ExteriorSupplyKind);
public sealed record VesselTypedMachine(VesselMachine Template, int K,
    IReadOnlyList<TypedCell> Cells, IReadOnlyList<TypedPipe> Pipes,
    IReadOnlyList<TypedGauge> Gauges);
public sealed record TypedRefusal(int? SeamOrdinal, VesselReadGap Gap,
    TypedLane? Left, TypedLane? Right);
public sealed record TypedStitchResult(VesselTypedRoot? Root, IReadOnlyList<TypedRefusal> Issues);
public readonly record struct TypedCrossing(int Tick, VesselPassageAddress Passage,
    VesselLaneRef FromOwner, int FromKind, VesselLaneRef ToOwner, int ToKind,
    int SignedFlow, int Debited, int Accepted);
```

The legacy template supplies topology, refs, sockets, goals and marks. Treat
its scalar cell capacity and total as derived/validated mirrors, never second
mutable stock. Gauges address an existing declared landmark position and
lower the structural read `n<c>#<k>`; this is notation, not parser syntax.
Read the integer lane with the same ODV threshold/history semantics as
`n<c>`, including transitions through the mark. Other atoms keep total
meanings unless a selected typed witness explicitly exposes finer evidence.
Use fixed bounded arrays in the executor, immutable values at evidence
boundaries. Validate arity 1–4, refs, masks, capacity and checked sums before
admission. A K=1 legacy Cost>1 remains a counted source debit and smaller
accepted output, not equal-count conservation. For K>1 initially admit
unit-cost transfers only. No disguised per-kind conversion. Unknown input
mix belongs to a set of replay hypotheses, not invented zero lanes.

**Fork 1 — Exterior.** A typed source exterior has no finite vector to
sample. Require one declared supply kind on any pipe that can draw from it;
check direction after Step, including reversible pipes. A receiving exterior
accepts admitted offers normally. Single-kind legacy needs no declaration
and supplies kind 0; no manufactured mixed exterior via rotor.

**Fork 3 — Normalize, with a directed collapse boundary.** Validate Core
seam shape via `VesselStitch` on scalar topology, then validate maps on the
same bindings and commit neither half before both pass. Bijections join
`(machine, localKind)` nodes in a union-find on explicitly participating
correspondences. Reject duplicate entries or a component equating two
distinct coordinates of the same machine, including a permuted cycle.
Do not equate copies of cells, capacities or cursors. Compile dense local
lookup arrays from the union classes at Init, preserve source/destination
labels for reads, and avoid dictionary or union-find work in Tick.
Maps cannot drift without a fresh guarded compilation.

A many-to-one seam is **not a union**. It is a directed export into the
owner's K=1 bulk lane, retaining source labels on crossings up to the
boundary and only totals downstream. In M3a admit only maps covering the
declared participating source lanes and an unambiguous write-only proxy path
into that owner. Reject a reversible or source/read use of the collapsed
proxy if it would require reconstructing a finer kind; an explicitly bulk
read can read the owner aggregate without inventing partitions. Validate all
incident pipes and gates before offering, not just the direction of the first
test tick. Inverse map is not a legal transfer; one-to-many refuses with a
typed witness. Bijection cycle validation must not treat a directed lossy
edge as an equality. If a measured dose is supplied elsewhere, it is new
input/evidence, never free inversion of the slab of bulk.

**Tick, first singleton.** Resolve owner and both endpoint coordinates for
each runnable pipe after recruitment. Reserve in `left[owner,kind]` at
offer time using the exact scalar pipe rotor and Cost rules. At the target,
walk the original pipe rotor with one common room; accept offered quanta
and retain the kinds elected at source. Commit precisely accepted quanta.
A no-match attempt or absent map is not zero pressure. Record source-lane
shortage vs contention, start shared room, B/ExcessFlow and accepted amount
as distinct reads; compare B/D pressure classifications to the frozen
sampler on scalar fixtures. A typed diff over explicit aligned cell/lane
and passage projections can reuse the conceptual three-way classification;
same totals at (2,0) vs (0,2) don't settle lane equality. Return typed
gaps for unselected, absent, open, unknown and refused evidence. Include
root recipe and retained occurrence, not just FNV, for same-run activity.

**Parity boundary.** A legacy adapter lifts text-parsed machines, bindings
and schedules to K=1 (all masks singleton, no typed landmarks, identity maps).
Compare independently executed ticks, not a K=1 dispatch back to Core.
Share public value/word primitives where possible. The spike owns its local
settlement and any necessary observer/typed read adapter, not a new parser
or heuristic. If legacy observer/edit semantics can't be reproduced using
public operations on cloned templates plus a local replay state, that is a
parity blocker, not permission to omit the affected probes. Test t0/after
every tick, edit ordinal/refusal prefix, complete traces, F/T/B/D, landmarks,
goal ledgers, socket support, spare life, resolved crossings and next wins
after contention and re-resolution. On the overlap use Core's exact original
projection-independent revision and observation serialization for byte
comparisons. Compare semantic normalized addresses after transport separately.

## 4. M3a-2 — bulk, collapse, and a single certifying seam to M1/M2

**Fork 2 — Advance _krot on each successful offer reservation.** Use one
finite-source cursor in a declared local cyclic basis, not per destination
and not on acceptance. After the pipe rotor chooses an eligible pipe,
scan from _krot for a permitted available kind; reserve and advance to the
next kind immediately. Preserve a bounded ordered offered prefix **per
pipe** so partial acceptance commits exactly its first accepted units
(run-length compress if useful, cap work regardless). Check Width across
kinds and charge one rotor advance per quantum, not per tick or batch.
Rejected reservations consume no material but do advance selection, just
as rejected offers can advance _orot. Fixed all-kind eligibility with
continual offers visits available lanes; do not promise fairness under
arbitrary masks, rejections and arrival schedules. Test mixed and singleton
competition with rejected prefixes. Transport the cyclic order and cursor
under relabeling; sorting new indices is a change of policy. At K=1 the
cursor never chooses another lane; _orot and _irot remain unchanged.

**Exact collapse law.** For any connected execution component with *no*
kind-sensitive ports/admission, masks, reads, edits, goals or supplied
conditions affecting eligibility, replace each vector with its sum and
erase the kind cursor. Include material aliasing and causal word dependencies
in scope. The scalar eligibility test depends only on remaining aggregate
stock and common Cost; the same ordered pipes reserve the same number of
quanta. The receiving rotor sees identical offered counts and start room.
Commit yields the same aggregate recurrence; total-only Judge/Gather then
preserve eligibility for the next tick. Require an equivalent aggregate
exterior supply and a valid schedule on both sides. A declared exterior kind
only selects breakdown when amounts don't depend on it. Show induction with
a test suite over finite/exterior, reversible and competing pipes. Equal
totals in a selective component are not a collapse witness. Don't erase
previously certified fine observations or apply the theorem to a goal that
would ask for them after the fact.

**Fork 4 — Narrow typed requests, not a planner rewrite.**

```csharp
public sealed record TypedCount(VesselLaneRef Cell, int? Kind,
    VesselTickWindow Window, int? Min, int? Max);
public sealed record TypedFlow(VesselLaneRef Anchor, bool Into, int? Kind,
    VesselPassageAddress? Passage, VesselTickWindow Window, int Min, int? Max);
public sealed record TypedPath(IReadOnlyList<TypedActuation> Steps);
public interface ITypedCandidateSource
{
    IEnumerable<TypedPath> Propose(TypedGoalGap gap, TypedTrialScope scope);
}
```

TypedFlow uses the anchor owner's local coordinate, on the destination for
Into and source otherwise, with optional bound passage; null means aggregate.
A fixed typed certificate includes both sides' typed crossing, so no credit
for a decoy same-kind pipe with wrong endpoints. `VesselTypedCertify.Path`
alone executes one typed recipe/candidate. It reserves replay count and full
worst-case tick-work before execution through the shared IVesselReplayMeter;
share that budget with negatives, fallback observations and noun probes.
Clone the whole admitted root; retain scoped partial witnesses, not accepted
path status, on refusal or exhaustion.

Use an adapter that reuses M1's bounded cost-layer/frontier discipline and
regime separation with typed gaps; don't run the typed world through scalar
VesselCertify or duplicate its full library. Start with recruit/cut of legal
typed routes and a guarded singleton mask binding in Repair. For A10, a
blocked #0 intake at a full hold with #1 identifies the *same owner room*
as the subgoal. Recruit a sanctioned #1 drain, wait for room, retry #0,
check preservation and both trajectories. For B05, use one mixed intake
and propose a singleton mask at the nominated reject branch, leaving the
other witnessed route. No powerset search: propose the kind requested, a
single competing witnessed kind or an already authorized bulk route.
Count attempted bindings, replay and result truncation, retain BestPartial
and mark MinimalityUnproved if the declared lattice was not exhausted.

M2 extends facet ports with a selected lane correspondence and a total-only
option, plus protected per-kind retention/contamination clauses. Record
typed witnesses only for their actual mapped context. `VesselTypedBodyKey`
uses canonical local cell/kind permutations preserving ordered ports,
incident/cursor orders, state/replay, masks, gauges, exterior kinds and
seam maps. Cap canonicalization and fall back to nonsharing; hash-only
matches cannot prune. Add role-indexed ReachKindAtom, LeakKindAtom and
SharedRoomClogAtom with an exact witnessed same-room contrast for the last.
Induce finite S/G contracts from ready/prepared positives and near misses;
never equate no sample with blocks. Test coffee (pass one, retain the other)
against a colander with both passing, then compare composed local separation
line vs top-pour jug under swapped doses at equal total. No rank/density
inference. A fresh unseen motif must finish with a usable typed contract
or scoped unknown, not a lexical score alone.

## 5. Stages and falsifiable gates

All added C# files below are under `Gojo.EncodingC/Vessel/Typed/` unless named
otherwise. No edits to frozen Core, no second shipped runtime after promotion.

| Stage | Files to add | Suite / gate | Main risk and mitigation |
|---|---|---|---|
| M3a-0 | `Gojo.EncodingC/Vessel/VesselM3aDualStitchTests.cs`, `Gojo.EncodingC/Vessel/NextRound/m3a_fixture_manifest.md` | **E** Same-root buyer/seller swap yields same two transfers and WorldRevision; nested chain t1/t2; one-sided refusal, opposed socket, atomic stitch negatives. | Confusing view swap with execution reorder. Assert original root identity and lift maps. |
| M3a-1 | `VesselTypedModel.cs`, `VesselTypedStitch.cs`, `VesselTypedWorld.cs`, `VesselTypedReplay.cs`, `VesselTypedPressure.cs`, `VesselTypedDiff.cs`, `Gojo.EncodingC/Vessel/VesselM3aParityTests.cs`, `Gojo.EncodingC/Vessel/VesselM3aAllocationTests.cs` | **F** K=1 independent differential on 36 originals + 72 probes plus generated timing, Cost, rotor and refusal cases. **G** shared room, bijection transport, inconsistent cycle, noninvertible collapse and missing-kind pressure. | Drift in tick ordering and map validation. Run focused differential canaries first; retain exact first failing occurrence, never silently skip unsupported legacy probes. |
| M3a-2 | `VesselTypedCertify.cs`, `VesselTypedPlanAdapter.cs`, `VesselTypedBodyKey.cs`, `VesselTypedFacet.cs`, `VesselTypedRoleAtoms.cs`, `Gojo.EncodingC/Vessel/VesselM3aIntegrationTests.cs`, `Gojo.EncodingC/Vessel/NextRound/m3a_findings.md` | **G extension** bulk rejected-offer cursor, exact scalar collapse and non-collapse counterexample. **H** A10 drain→deliver and B05 typed reject, held-out reverse-selectivity contrast, timed separator/colander negatives, meter stops and nonmutation. | Universalizing a local mask or trusting a partial class. Freeze probes/limits before search, corrupt one lane mapping and require witnessed failure. |

Exit only after baseline 899 tests, all 18 hashes, sealed legacy replay with
assets present, and a fresh blinded typed sanity check including a deliberate
out-of-scope case. These are later implementation gates. No build, tests, or
repository integration were performed for this proposal.
