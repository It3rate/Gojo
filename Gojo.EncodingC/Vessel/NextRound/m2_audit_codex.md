# M2 peer audit — FIX before trusting profile pruning or discovery claims

Inspected the main checkout read-only. The reported 30 green tests do not cover the paths below.
Paths are relative to Gojo.EncodingC/Vessel unless prefixed with Core.

## Critical / Must-Fix

1. **A slice can certify while ignoring a required counterfactual.** `Nouns/VesselFacetSlice.cs:134–158`
   accepts every validated case, but `Nouns/VesselHarness.cs:175–179,223–231` lowers only case 0
   and replaces Focus; the classifier likewise reads case 0. A nominally successful self-timer
   passes even if a withheld/delayed case fails. Rebase and certify all required cases and their
   paired controls, or refuse multi-case/Focus slices until implemented.
2. **Unknown or failed protection can become Supports.** `Nouns/VesselCollateralClassifier.cs:48–81,92–128,231–237`
   checks unresolved response terms but skips unresolved collateral terms. A missing/opaque protected
   lane, or an invariant already violated in both runs, can coexist with Supports. Separate
   “caused a new break” from “protection satisfied.” Require every selected protection to be
   observed and Met for Supports; keep known pre-existing deviation and unknown distinct.
3. **Scene write-back confuses whole-plan success with a witnessed local affordance.**
   `Nouns/VesselNounBindingSource.cs:213–278` uses only the last binding, maps global Reached
   to Supports with empty collateral and any NotReached to Resists from the first pressure,
   and stamps both revisions with the unedited scene's hash. An unrelated deadline failure
   poisons a successful noun binding and can prune it from the next fork (lines 150–161).
   A successful unprotected spill can be recorded as ordinary Supports. Timed edits to the
   body aren't reflected in the @0-only rebuilt key. Observe actual case + full path bindings
   and certify the local paired response before write-back. Otherwise retain diagnostics only.
4. **Harness outcomes prune different composed scenes.** `Nouns/VesselProfile.cs:137–149,184–203`
   merges harness with scene evidence, accepts later-horizon negatives against a shorter window,
   and makes contradictory evidence authoritative. `Nouns/VesselNounBindingSource.cs:94,150–171`
   then hard-prunes. A late leak can veto an earlier completed task; a harness failure can veto
   a scene where another actor acts before the deadline. Require exact contract, scheduled scene,
   bindings and window for hard exclusions. Treat harness evidence as ranking and contradictions as
   a reason to retest. A raw 32-bit scene revision is not exact identity.
5. **Cache keys omit behavior-changing structure outside the selected noun and inside the slice.**
   `Nouns/VesselBodyKey.cs:104–127,509–535` erases external peer/lane as EXT:W or EXT:C.
   Bodies reading an always-closed vs always-open external control can share keys. State serializes
   InitialN, not an admitted current replay prefix (lines 406–416). `Nouns/VesselFacetSlice.cs:175–214`
   omits InertMachines, phase transitions/forbidden states/PassageIndex and projection details,
   and expectation Breach. Thus a switched-off driver or a different breach monitor can share a key
   with a successful test. Use complete replay-and-contract equality for sharing, including partner
   seams and ordered schedules; use current keys for coarse retrieval only.
6. **Co-reference can pass without a causal delivery.** `Nouns/VesselRoleInduction.cs:525–557`
   treats missing required evidence as true and computes a fixed point over transfers at all times,
   ignoring the order, direction of the selected response and quantity. A preloaded decoy can
   deliver at t1, then receive from the nominated store at t3, and be declared co-referent.
   The last return also passes with no boundary crossing at all. Require an observed nominated
   crossing in the contract window and a prior time-ordered, dose-controlled relation to the
   held store. Mixed independent stock remains unresolved, not proof of parcel identity.
7. **MaxRecordings is bypassable with normal public inputs.** `Plan/VesselPlanner.cs:195–209`
   uses the supplied meter instead of enforcing the plan limit and only sets a supplied static
   source's meter if null. Reuse a source on a second plan and its sensitivity can keep charging
   the first meter; wrapped sources needn't use the active meter at all. `Nouns/VesselNounPlanner.cs:34–37`
   likewise replaces both caps with any supplied meter. Scope the active meter per invocation
   and enforce the intersection of caps at every reservation, including binder execution; don't
   mutate a reusable source to install a stale meter. Reservation inside Path covers the inspected
   recording sites, including the two-run passivity reservation.

## Important / Edge-Case

8. **Control removes more than the intervention.** `Nouns/VesselHarness.cs:215–243` drops all drive
   probes and inerts every driver. A response harness may include a receiver drain, stock preparation
   or a clock that must stay unchanged. This compares two different operating conditions and can
   create or hide a break. Specify one drive intervention and keep independent probes/drivers shared.
   Port direction is also not validated against realized flow at the DriverPublishes/consumes branches
   (lines 74–139). Check direction on selected transfers, not just Cell vs Word.
9. **Whole/abstract root boundaries are not enforced.** `Nouns/VesselHarness.cs:51–72,143–146`
   extracts clones with original scene endpoint numbers, then Combine interprets them as part-local.
   A later-range internal seam can be misbound/refused or a genuine external contact can vanish.
   The optional forbidden-source set merely flips a flag for selected body references, not driver
   references, and does not stop execution. Check noun vs binding range, explicitly lift or reopen
   the body with remapped seams, and reject source membership before cloning/composition in Abstract.
10. **Norms and passive origin evidence don't compose safely.** `Nouns/VesselHarness.cs:182–198`
    silently drops multi-machine and probe-scoped norms, ignores ObserverPartPath and reports lane 0,
    not Contract.Test.Lane. `Nouns/VesselProvenanceRead.cs:85,96–124,179–212` allows a deviating
    expectation from a failed passivity check into Owed and compares a live assembly with a bare
    single-machine counterfactual. Rebase the selected projection/observer through the same assembly
    and insist on clean passivity before attributing. In selective replay (lines 127–159), a deleted
    cell creator can shift later valid numeric addresses without causing an edit refusal; hold
    bindings fixed or report that attribution unavailable. An unwitnessed attribution isn't “not owed.”
11. **Collateral rules confuse transfer direction with permission.**
    `Nouns/VesselCollateralClassifier.cs:130–155` marks any newly used dormant spare as rupture,
    even a requested release. Lines 159–203 exempt all outflow from a bound source cell, hiding
    unauthorized spill from that very load/storage site, and miss exits to driver-owned exterior.
    Whitelist the specific admitted path, not an entire cell, and distinguish scheduled release from
    collateral transfer. Lines 207–224 accept *any* recovery transfer, including pre-refill or
    unrelated loss. Require a clean paired no-load recovery, nominated path/window and dose.
12. **Stage 2 replays the wrong context and can discard a winner.**
    `Nouns/VesselNounPlanner.cs:78–112` takes candidate keys captured on post-zero forks, probes
    original scene roots with no corresponding prefix/protections, then writes to those keys.
    It replaces Stage 1's certified result if Stage 2 returns Unresolved after a surprise.
    Retain the exact trial context and retain certified alternatives across passes; tie reports
    to that union and record any meter stop during harness probing as truncated.
    At lines 142–159, warnings are matched by touched machine, not used facet, and miss signal-only
    uses. Carry exact binding evidence. At `Nouns/VesselNounBindingSource.cs:306–323` a mark reading
    t0 is treated as a mark on c0; use a typed count-atom read and explicit protected correspondence.
13. **Forward coverage and doses aren't honest enough for “zero false-safe.”**
    `Nouns/VesselMotifEnumerator.cs:171–175,196–219` drops Untested/refused hypotheses as mismatches
    without a coverage gap; higher-cost fitting variants are also discarded before prediction.
    Agreed(Supports) can then ignore the only body that would break. Separate presentation minima
    from viable prediction membership, retaining unresolved variants/coverage. Lines 279–287 fill
    every private store (and clip amounts), giving a two-store rival twice the nominal dose.
    Use a common exposed dose schedule or explicitly report different preparations as different probes.
14. **Experiment ranking can reward a refusal.** `Nouns/VesselExperimentChooser.cs:52–71,79–103`
    treats refused/missing signatures as a behavioral group or partial transfer series and merges
    receiver c0 on distinct driver machines. Also counts driver-to-driver traffic. Group only clean,
    role-aligned selected observations with owner/port identity; report unread/refused coverage
    separately and exclude it from the discrimination score.
15. **Readiness failures become negative examples.** `Nouns/VesselRoleInduction.cs:115–197` reads
    pressure anywhere, tries source and receiver separately and falls through to WrongStructure even
    after an Untested preparation or a too-small dose. Scope pressure to the nominated crossing,
    report Undetermined when setup failed, and test a bounded combined contrast if both premises
    are needed. Partner-room success is not Ready in the original scene (lines 173–183).
16. **Induction overstates closure and completeness.** `Nouns/VesselRoleAtoms.cs:168–225,243–258`
    follows written A→B regardless of actual direction; leak gating inspects only the final
    edge, and spare tests ignore trigger mask/conjunction. These may be potential topology atoms,
    not witnessed action atoms. `Nouns/VesselRoleInduction.cs:323–363,390–391` has a silent depth-four
    cutoff and an output cap, not a search-work cap. Stop after the first complete minimum-cardinality
    layer or report truncation, and meter subset expansions. At lines 436–483, Undetermined/meter-stop
    can be counted as a correct negative and the round-trip flag can ignore truncated contracts or
    unsound synthesized items. Propagate unknown/exhaustion and require nonempty, clean coverage
    before the round trip passes.

## Minor / Polish and test gates

17. **Coverage tests follow the happy path.** `VesselM2ForwardTests.cs:207–228` checks predictions
    against the enumerator's own family members; add independent hidden near-misses and a refused
    candidate. `VesselM2ReverseTests.cs:337–350` passes a supplied synthesis pool into a filter, not
    a demonstrated synthesis invocation. Add an end-to-end run from learned constraints and an
    intentionally exhausted held-out evaluation. Add multi-case, shifted-range seam, equal-key/different
    schedule and veto-vs-warning tests at the implementation boundaries above.
18. **Bound evidence growth and strengthen hygiene where behavior matters.**
    `Nouns/VesselProfile.cs:108–118` appends duplicates without a per-key or global retention limit;
    stable repeated runs grow the ledger indefinitely. Dedup exact observations and cap retaining
    with an explicit coverage policy. `VesselM2HygieneTests.cs:87–100` scans token spellings, not
    dataflow or behavior. Add lens-stripped/relabelled twins across retrieval and induction, paired
    caller-state and witness checks, and require the sealed corpus tests to distinguish missing
    external assets from an actual passing replay.

No files other than this audit were written. No build, test, or git command was run.
