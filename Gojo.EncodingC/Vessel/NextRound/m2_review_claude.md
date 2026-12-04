# M2 Phase 2 Cross-Review and Votes (Claude)

I read all three proposals in full and checked the claims against the worktree at `a5b95703`. I did not build or run anything. Where my own proposal turned out wrong, I say so below.

## Vote summary

| Fork | Vote | One line |
|---|---|---|
| A: Body key and sharing | **Hybrid: Claude key + Codex discipline** | An exact canonical string (not a hash) with a `Unique` fallback, which also serves as Codex's verified bijection. Codex's `ShapeBucket` stays a prefilter only. Pruning only on an exact key match *and* the same bound context; evidence from another context only reorders. |
| B: Recording meter | **Hybrid: Codex reservation + Claude API** | `TryReserve` *before* every recording, including the bulk ones inside Core, behind an additive surface: `MaxRecordings`, `RecordingsUsed`, `Certificate.Recordings`. |
| C: Provenance | **Hybrid: Codex enum + Claude attribution** | `Unknown \| Reproduces \| Differs \| Refused`, single machine only. A separate `DamageReport` blames `DiffStep(i)` by replaying without the diff. No `Intact` value anywhere. |
| D: Avoidances | **Hybrid: Claude/Codex control run + Codex recovery window + Claude unprotected policy** | Control run without the drive; persistence shown through a declared recovery episode; prune `Breaks` only on facets the caller protects; Tier 3 plus annotation otherwise. |
| E: Retrieval | **Hybrid: Codex `UseTrial` outer loop + Claude `Target`/scopes inside** | Pick the body outside M1. Inside a trial, keep only bindings whose `Target` is that body. Harness and Scene scopes, plus `MinimalityConditionalOnEvidence`. |
| F: Forward discovery | **Codex** (with Agy's S12/S13 as library members) | Outer loop over wiring families, keeping every non-dominated family that fits. M1's cheapest-only `MinimalClass` cannot produce the three-family class. Keep `VesselOutcomeTable` off the semantic path (verified). |
| G: Reverse induction | **Hybrid: Claude atoms + S/G, with Codex readiness, receiver-room and decoy rules** | Atoms indexed by port. Keep ties; never minimise greedily. Stock-only preparation on the *source*, a receiver-room contrast on the *partner*, and source co-reference shown through transfers. A scoped Galois closure tested on held-out bodies. |

## The unanimous points

I confirm all five, with two corrections.

1. **"`VesselCertify.Path` is the only thing that executes" is false in all three plans as written, mine included.**
   - Every plan also calls `VesselCandidates.EvaluateCandidates` and `CheckPassivity`, which record runs inside Core.
   - Fix: `Certify.Path` stays the only source of *verdicts*. `EvaluateCandidates` is a metered, diagnostic discriminator. Any elimination or prediction it suggests must be re-confirmed by a per-candidate `Certify.Path` call before it is recorded.
   - The reflection test should forbid `VesselRecorder`, `VesselProject.Record` and `VesselPressureRead.Record` in `Nouns/`, and allow those two Core calls only through the meter.
2. **Put the 18-file SHA lock in a *new* test file.** Codex plans to extend `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs`. That works, but it touches a test that guards M1's own frozen claim.

---

## Fork A: body key, cache key and sharing

**Vote: Hybrid.**
- Claude's canonical form: colour refinement, then a capped search over tie-breaking permutations, then the lexicographically smallest serialisation, giving `(Structure, State)`. If the cap is hit, the key is `Unique`.
- The serialised string is kept, so equal keys imply an isomorphism we can produce. **That isomorphism is Codex's "explicit structural bijection"**, so Codex's verification step costs nothing extra.
- Codex's `ShapeBucket` is the cheap prefilter.
- The cache key is `(BodyKey, SliceKey/harness, PortMap, Horizon, Scope[, SceneRevision])`.
- The protected-claim set is **not** in the key. Collateral sites are stored, and protection is checked when the query is made. So one witness serves callers with different protected sets, and a Breaks is never lost.

**Pushback against Agy:**
- `VesselAffordanceCache` is keyed by `(StateHash, SliceKey)` only (agy §Fork 2). Topology is not part of the key, the hash is 32 bits, and `Record` *overwrites* the entry (`_entries[...] = witness`).
- So a later Supports silently erases a known Breaks. A collision between two bodies can prune a safe body or approve an unsafe one.
- A sorted multiset of degrees is not invariant-complete. One shared store and two stores behind one gate can have equal degree multisets, and those are exactly the cases Suite C is about.

**Pushback against Codex:**
- "No unrestricted canonical graph enumeration" is right. But a "verified bijection on lookup" *is* that same search under another name, and the plan gives it no cost bound.
- Fix: share the bounded canonicaliser, and treat a cap hit as "no transport", the same as my `Unique`.

**Bug in my own plan:** my `VesselNounRef(FirstMachine, MachineCount)` lets a noun span several machines, but nothing in the plan says how the canonicaliser handles seams to machines outside the noun. Fix: proxies and sockets that leave the noun are serialised as **open port slots** (their kind plus the slice port index), never as the peer's machine number.

## Fork B: recording-level meter (closing B1)

**Vote: Hybrid.**
- Codex's `IReplayMeter.TryReserve(recordings, horizon)` is checked **before** each `Record`. Reservation counts:
  - pressure plus projection per case, as today (`VesselCertify.cs:294-295`);
  - the Focus fallback (`:304`);
  - each clause recording (`:450, :479, :560, :646`);
  - binder sensitivity, 2 per anchor (`VesselBinder.cs:482-483`);
  - `CheckPassivity` as 2;
  - `EvaluateCandidates` as candidates × probes, reserved in bulk because Core cannot be intercepted mid-call.
- My additive surface goes on top of that: `VesselPlanBudget.MaxRecordings = null` keeps the legacy behaviour; `VesselPlanResult.RecordingsUsed` and `VesselPathCertificate.Recordings` are always reported. `ForksUsed` and `TicksExecuted` keep their old values, so all 861 tests stand.

**Pushback:**
- Mine was **post-hoc**. It counts after the work, so it can overshoot a cap by up to one certificate's worth.
- Agy's `RecordingsExecuted` has the same overshoot and leaves out passivity and the Focus fallback.

**Rule:** if a reservation is refused, the result is `Unresolved` or `Untested`, and it never writes `Resists`. This is Codex's `TruncationCannotWriteResists`, and it should be a named M2.0 test.

## Fork C: provenance status and damage attribution

**Vote: Hybrid.**
- The enum is `Unknown | Reproduces | Differs | Refused` (Codex). These are the Core verdicts, plus `Unknown` for "no recipe".
- Attribution is mine: when the noun's own normative clause deviates, replay `Build` without the diff. If the clause then conforms, the result is `DamageReport(DiffStep(i))`. The step is found by bisecting the diff, which costs at most |diff| replays and is metered.
- What `Reproduces` means is "this recipe writes this structure". It does not mean intact.

**Verified:**
- `VesselExpectation.Provenance(VesselMachine, VesselDerivation)` replays on **one** fresh machine.
- `VesselText.WriteMachine` compares written structure, not runtime state (`VesselExpectation.cs`, the Provenance section).

**Pushback against Agy:**
- `Intact` and `Modified` turn a structural replay into a normative judgement. Under Agy's own rule, a colander built as a bucket plus `add 0-1 1` would be `Modified`, and a bucket recipe that already contains a leak would be `Intact`.
- `OriginTemplate: VesselAssembly` claims multi-machine lineage that Core cannot verify.

**Pushback against my own plan:** my `VesselNounRef` range together with `Origin` implicitly claimed multi-machine provenance. Restrict it as Codex does: verified history is single-machine in M2, and multi-machine origin is `Unknown`.

**Edge case for everyone:** an origin recipe with the wrong `Orient` must give `Differs`, not `Reproduces` with the orientation silently fixed. Codex lists this case; add it to Suite A.

## Fork D: classifying avoidances, irreversibility and unprotected Breaks

**Vote: Hybrid.**
1. **Classification uses a paired control run.** Same composed world and horizon, with the drive withheld at `@0`. A clause that already deviates in the control run is a pre-existing deviation, never a Breaks. This covers the cracked bucket and the colander used as a seat.
2. **Irreversibility uses Codex's recovery episode, not my netting rule.** Remove the load, refill once through an admitted driver, and observe continued loss on the next tick. A latched `P~` keeps losing, because recruitment only ever sets `Active = true` (`VesselRuntime.cs:841-844`). A stateless gate stops. My "beyond net stock across ports" rule was the vaguest part of my plan, and I withdraw it.
3. **Rupture evidence comes from accepted transfers on a spare that was dormant at t0**, read from the certificate's `Pressures`.
   - Agy's "p.Active on noun.Body" reads the caller's machine. `Certify.Path` runs on clones and leaves the caller untouched, so that flag never changes, and the check would always miss.
4. **Unprotected Breaks follow my policy.**
   - Prune only when a collateral site is referenced by a clause the caller wrote (Codex's `UseRequest.Protected` is the same rule).
   - Otherwise put it in Tier 3 and annotate the certificate with its collateral.
   - Keep both the response witness and the collateral witnesses (Codex; Agy's `TargetSliceMet` carries the same information).

**Pushback against Agy:**
- `PruneKnownBreaks = true` *by default* is a hidden goal clause. It vetoes bodies for harm the caller never ruled out. Make it explicit and off by default.
- Agy maps `WorldRefusalCount > 0` to **Resists** (agy Fork 3, rule 4). A world refusal means the run did not decide, so it must be `Untested` with a typed reason.
- Agy's flimsy box `Breaks(IrreversibleRupture, TargetSliceMet:false)` mixes two verdicts. If the response fails *and* there is collateral, the verdict is Breaks, but the Resists cause must also be kept.

## Fork E: two-stage retrieval architecture

**Vote: Hybrid.**
- **Outer loop (Codex `UseTrial`):**
  - Stage 1 orders candidate *bodies* by summary: Supports, then Untested (rationed), then Breaks (unprotected).
  - It prunes on exact-context Resists and on protected Breaks.
  - Each trial runs the M1 planner once.
- **Inside a trial:** a thin `IVesselBindingSource` wrapper drops any binding whose `Target` is not the trial body. That is my additive `VesselSkeletonBinding.Target`, set by `BuildCrossMachineRoute` and `BuildCrossMachineWordGate`.
- **Why both:**
  - With all four boxes present, the planner's `AllowedActors` restricts *edit sites*, not targets. The route edit `plug c0 1.0` sits on the giver machine, so it cannot stop routes into other boxes. Without `Target`, Agy's source has to work out which machine a binding targets by **parsing edit strings**, which is the kind of refusal-style parsing we banned.
  - The outer loop gives linear cost and clean attribution of each certificate to one body.
- **Write-back** goes through the M2.0 observer, one witness per certified case, in the **Scene** scope unless it came from a harness. A repair winner's Supports belongs to the *repaired* fork, not the untreated body (Codex, rightly).

**Pushback:**
- Agy's "surprise invalidation … changes StateHash" only works if the surprise is a structural change. A surprise *in context*, such as a new neighbour contesting a port, changes no hash. That is why the Harness and Scene scopes exist.
- My single-`IVesselBindingSource` design had no clean way to pin one body per trial. Codex's outer loop is better.

## Fork F: forward discovery, and the `VesselOutcomeTable` question

**Vote: Codex.** A bounded outer loop over wiring families, keeping all fitting family representatives and their non-dominated variants under a declared cost. Agy's S12/S13 (`landmark`, `spare ^L:+`, `cell *`) become members of the M2 motif library.

**Verified:**
- `IsFiatAction` lets `landmark`, `spare` and `cell *` through. Only `cell <cap> <init>` with init > 0 is fiat (`VesselCertify.cs:42-55`). Agy is right here, and my claim that "M1 cannot add stock" is beside the point when the seed body already holds the stock.
- The real blocker is the cost: M1 keeps only the cheapest layer (`winningCost`, `VesselPlanner.cs:285-299`). One shared store, two stores, and two stores behind a gate cost different numbers of edits, so `Plan(..., Repair)` returns one family, not three. Agy's C2 "retains all 3" therefore cannot come out of `MinimalClass`.

**Bug in my own plan, and it is serious:** I defined the class as "every survivor at the lowest element count". One shared store has *fewer* elements than two stores, so my C1 would return {S1} alone. That contradicts my own C1 assertion. Replace the rule with Codex's non-dominated family representatives.

**`VesselOutcomeTable`, verified:**
- `Evaluate` filters refusal text with `r.StartsWith("world:")` (`VesselOutcomeTable.cs:70`).
- `Separate` is **private** (`:89`).
- My reuse table cited "`VesselOutcomeTable` and `Separate`", which is wrong on both counts. I withdraw it.
- M2 uses `VesselCandidates.EvaluateCandidates` (it contains no string predicate) as a metered diagnostic, with confirmation through `Certify.Path`, per the unanimous-point correction above. `VesselPartialIndex.Separate` also goes through `OutcomeTable.Evaluate`, so it stays off the semantic path as well.

**Prediction rule:** the Agy and Claude rules are equivalent: Supports only if all members agree; any Breaks gives Breaks or Ambiguous; otherwise Untested. Add Codex's scope condition: *within the declared family library and coverage*, nothing more.

## Fork G: reverse induction, readiness and the Galois round trip

**Vote: Hybrid.**
- **Atom language (mine):** parametric atoms indexed by port: `Reach`, `Leak`, `Spare`, with gating and a capacity bound.
  - Agy's six fixed bits (`RetainsWhenUnactuated`, `HasControlledRelease`, …) are a capability dictionary with English names in disguise.
  - Fixed bits cannot express *which port*, so they cannot catch Codex's decoy case.
- **Induction:** S is the intersection over positives. G is enumerated in full up to a cap, and **ties are kept** (Codex).
  - Agy's greedy bit dropping depends on the order bits are tried, can stop at a non-minimal set, and hides ties.
- **Readiness (Codex):**
  - Stock-only preparation is applied to the *source* role only: one test dose, with topology and the requested actuation unchanged.
  - A **separate receiver-room contrast** handles a full partner.
  - Agy treats `BlockedByRoom` as the body's unreadiness, but it is the partner's state.
  - My blanket "fill all owned cells to cap" is unsafe: it can fill a decoy cell and make a body look ready through the wrong source.
- **Co-reference:** the transfer that satisfies "release" must leave the *same* cell that satisfied "hold". Check this on `VesselAcceptedTransfer` owner and cell (Codex's decoy body; add it as pool #10).
- **Galois:**
  - Codex's finite scoped check: A′ → A″ unchanged and idempotent, under relabelling.
  - Run on synthesised bodies plus *independent* near misses and held-out bodies.
  - Add my forward-from-G round trip, and my deliberate too-coarse twin, which must fail closure with the offending pair named.
  - **Pushback against Agy:** D2 feeds Suite C1's load→rupture bodies into the store-then-release induction. That changes the role, so it is not a closure test of anything.

---

## Top bugs and loopholes across the three plans

1. **Agy: the cache can lose a known Breaks.** `Record` overwrites; the key is `(StateHash, SliceKey)` with a 32-bit hash; no horizon is checked when reading. Hash collisions authorise pruning. **Fix:** append-only witnesses; exact key; horizon-scoped summary; Breaks dominates.
2. **Claude (mine): the forward class criterion contradicts its own Suite C1.** The lowest element count keeps only the shared store. **Fix:** non-dominated family representatives (Codex).
3. **All three: hidden execution and string-based semantics.**
   - `EvaluateCandidates` and `CheckPassivity` run outside `Certify.Path`.
   - `VesselOutcomeTable.Evaluate` uses `StartsWith("world:")`; Claude cited it, and Agy lists it as reused.
   - Without a `Target` field, a binding's target can only be recovered by parsing edit strings, which Agy's source would need to do.
4. **Agy: rupture detection reads `p.Active` on caller-side machines.** `Certify.Path` clones them, so the flag never changes and the check always misses. **Fix:** spare-pipe transfers in `cert.Pressures`.
5. **Classification leaks:**
   - Agy maps world refusals to Resists.
   - My readiness menu fills decoys.
   - Agy treats receiver `BlockedByRoom` as the body being unready.
   - Each one either turns "undecided" into a negative, or credits a body with readiness it did not earn. One named test per leak.
6. **Smaller items:**
   - Codex introduces `VesselSiteAddress`, which does not exist in Core today (only `VesselSlotRef` and `VesselSlotKind`). Its shape needs a spec in M2.0.
   - Codex's bijection check has no stated cost bound.
   - Agy's `CompileGoal: Func<…>` makes slices opaque, so they cannot be keyed or serialised. A `SliceKey` must come from data, not from a delegate.

## Recommended unified stage order

- **M2.0: meter, keys, ledger.**
  - Additive plan plumbing: `TryReserve` before every recording; `MaxRecordings`, `RecordingsUsed` and `Certificate.Recordings`; the certificate observer; `VesselSkeletonBinding.Target` set by the binder.
  - A new 18-file SHA test.
  - The canonical body key with `Unique` fallback, plus the `ShapeBucket` prefilter.
  - An append-only witness ledger with horizon and scope summaries.
  - **Gates:** 861 tests unchanged; `EveryRecordingReservedBeforeExecution`; `TruncationCannotWriteResists`; `EqualPrefilterCannotAliasDifferentContext`; renumbering invariance; `NoHistoryIsUnknown`.
- **M2.1: provenance, slices, classifier.**
  - Data-defined slices and harness; whole-body `OnInstance` and source-free `Abstract` uses; the paired control run; the recovery episode; the `DamageReport`.
  - **Suites:** Suite A in full; Suite B's harness half (egg box: response met and still Breaks; flimsy; sturdy); the bridge across a feed pause, timed vs late vs endless; the literal source collapsing; the dead idiom.
  - **Spike first:** the egg box and the colander-as-seat control runs, plus the recovery episode for latched vs transient.
- **M2.2: retrieval.**
  - `UseTrial` outer loop, a `Target` filter inside each trial, rations, Scene write-back, the surprise canary (my B6).
  - **Equivalence gate:** with an empty ledger, the result equals M1's `Plan` exactly.
- **M2.3: forward, then reverse.**
  - Motif library (including S12/S13); family outer loop; non-dominated class; dose and orthogonal-control discriminators confirmed through `Certify.Path`; zero false-safe within scope.
  - Then port atoms; S/G with ties; source preparation, receiver room and decoy co-reference; scoped Galois with held-out bodies and the too-coarse twin.
  - Findings doc.
  - Final gates: 861 plus the new tests; 36/36 + 72/72 sealed replay; the 18-file SHA check.
