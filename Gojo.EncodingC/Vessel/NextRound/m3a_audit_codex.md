# M3a peer code audit

Verdict: **fix before treating M3a as a conformance oracle.** The most serious failures are positive certificates from skipped evidence, projection against the wrong topology, and structural claims from unrelated pressure.
Citations are relative to `Gojo.EncodingC/Vessel/` in the main checkout, unless explicitly marked Core. Static inspection only. The cases below are regression specifications, not claims of executed tests.

## HIGH — timed probes and live refusals can disappear from a certificate

- **Code:** `Typed/VesselTypedCertify.cs:162–175,192–234,243–284`; `Typed/VesselTypedPressure.cs:143–155,271–283,448–454`.
- **Repro A:** A valid owned-cell count clause plus a mandatory probe at T+1 (or −1) can give Reached. The stitching loop only collects probes whose tick equals one of 0…T, so the pressure recorder never receives the invalid edit.
- **Repro B:** On an otherwise valid world, bind a used proxy to an out-of-range peer at tick 1. When recorded as Core world refusal rather than a typed structural issue, an unrelated satisfied count clause still reaches. The trace-wide refused count is never tested.
- **Repro C:** A case with zero clauses plus an ambiguous multi-kind exterior source can reach: structural refusal contributes zero unresolved terms. A structural refusal that is repaired by a later edit can also disappear from the final world’s refusal list.
- **Fix:** Validate every case probe before lowering. Track failed replay independently of term cardinality. Check historical Core and typed refusals and cap status rather than just final world state. Preserve first failing tick and edit provenance.
- **Regression:** Run the same cases with an empty clause list and with an unrelated met clause, and repair a refused topology one tick after it first becomes invalid.

## HIGH — typed replay can undo its own counterfactual

- **Code:** `Typed/VesselTypedCertify.cs:165–175,203–228`; contrast `Plan/VesselCertify.cs:218–225,463–475`.
- **Repro:** Give a goal a case whose machine is inert, and require positive accepted flow from that machine. Supply a path with a tick-1 `open` of the initially cut route, or a tick-1 `add` of a replacement route. The generated cuts only run at tick zero. The path can manufacture evidence in the supposedly inert case.
- **Fix:** Apply the Core counterfactual path restrictions before replay, including inert actors and undoing probe cuts. Share the guard or define the same semantics over parsed edits. Specify and test what later *probe* edits are allowed to reopen.
- **Regression:** Test both revival and late pipe creation; pair with a path editing a separate non-inert actor.

## HIGH — typed word goals mistake missing evidence for a word

- **Code:** `Typed/VesselTypedCertify.cs:450–491`; `Typed/VesselTypedDiff.cs:169–183`.
- **Repro:** Query a formal socket with a possible (not certain) singleton word clause. Its unconstrained AllMask word can satisfy the clause. EvalWord checks neither formal/unobserved state nor whether the requested ref or kind attachment is meaningful. Diff also reports an invented closed AllMask for a kind-qualified non-cell lane.
- **Fix:** Sample a validated reference with explicit observation state. Do not call Holds on a missing/formal/unsupported observation. Keep a *closed, observed* AllMask and a genuine zero contradiction distinct from no read.
- **Regression:** Formal socket, same socket after plug, out-of-range reference, invalid kind qualifier, and actual observed AllMask/zero.

## HIGH — typed diff reads the original graph after a timed edit

- **Code:** `Typed/VesselTypedDiff.cs:44–67,120–183`; `Typed/VesselTypedPressure.cs:457–466`.
- **Repro:** Project a proxy originally plugged into lane A, then plug it into lane B at tick 1; give the two owners different counts. Projection still uses the original cloned world to pick the owner. A formal-to-bound socket can similarly remain Open in rows after binding. A newly appended cell is rejected against the original Cap list.
- **Second failure:** A quantum-capped trace still yields rows with no cap marker in the projected trace. Identical cropped runs can be compared as if both observations were complete.
- **Fix:** Read topology and state from the same tick, preferably by sampling requested lanes while the live recorder still owns that topology. Carry cap/refusal information into diff status. Apply the same time-local ref resolution to certifier count/word evaluation (`Typed/VesselTypedCertify.cs:329–350,464–475`).
- **Regression:** Different counts across a live replug, appended-cell read, formal-to-bound socket, and a capped self-comparison. F12 currently tests opposite mixes, not these changes (`VesselM3aKernelTests.cs:328`).

## HIGH — Rule A certifies a counterexample to scalar collapse

- **Code:** `Typed/VesselTypedCollapse.cs:96–120,126–141`; `Typed/VesselTypedRuntime.cs:237–258,293–311`.
- **Repro:** K=2, cell A finite with room, cell B exterior, fixed negative full-mask pipe from B to A. The analyzer tests A as the source for a fixed pipe. It returns CanCollapseToK1 while typed compilation refuses the ambiguous supply and the scalarized pipe draws into A.
- **Repro:** An all-mask K>1 pipe configured programmatically with unsupported cost also passes the analyzer's mask/source tests. The API is static, so its answer also cannot justify scalar replay through a later selective mask edit.
- **Fix:** Resolve the same oriented directions and legal seam maps as runtime, reject compile failures, and treat the answer as valid only for the analyzed topology. An exact replay API must validate all scheduled topology/selection changes or decline schedules.
- **Regression:** Add negative and reversible exterior supply, invalid cost/map, and a timed mask edit to the internal-network differential cases in `VesselM3aBulkTests.cs:82–149`.

## HIGH — raw worlds can settle across a contradictory kind cycle

- **Code:** `Typed/VesselTypedRuntime.cs:222–268`; `Typed/VesselTypedEdits.cs:308–342`.
- **Repro:** Construct the same inconsistent identity/swap cycle that typed Stitch refuses, but through the public typed world, or close the cycle via a live proxy plug that retains its kind map. Resolve records KindCycleConflict and proceeds into per-pipe compilation; locally valid directions still become executable. Pressure/certification is not a guard for direct Tick clients.
- **Fix:** Quarantine the affected component, or refuse settlement for the world, before compiling executable directions. Live edits should validate the resulting typed seam graph before commit or explicitly leave a non-executable tension. Route Stitch, raw Resolve and live changes through the same rule.
- **Regression:** Verify vectors and transfer ledger do not advance on the conflicting seam; verify a coherent inverse cycle still runs. Separately test reverse/use/retarget over a collapse source.

## HIGH — body key aliases physically distinct bodies

- **Code:** `Typed/VesselTypedBodyKey.cs:149–216`.
- **Repro:** Compare identical typed bodies with an identical socket gate but a socket attached to different peer lanes. Alternatively change only the landmark edge sense. The canonical serializer does not encode the socket binding or edge. Local state equivalence under kind relabeling does not justify these aliases.
- **Fix:** Encode all operative wiring, including socket and proxy map, mark edge, pins, goals and joins; transport cell and kind coordinates through the candidate relabeling. If an external seam cannot be canonicalized locally, return Unique rather than erase it.
- **Regression:** Add one-field near misses and positive relabeling twins for each encoded relation. H5's mask and rotation fixtures do not exercise these omitted fields (`VesselM3aIntegrationTests.cs:247–273`).

## HIGH — harness duality compares only half the contract, and accepts absent evidence

- **Code:** `Nouns/VesselDualCheck.cs:153–162,192–245,265–293`; compare `Nouns/VesselHarness.cs:127–160,250–262`.
- **Repro:** Keep Run A protected vs Run B response equal in case zero, then make Run B protected disagree with Run A response or change only a later case. The dual flag cannot see either discrepancy. Equal Unobserved statuses and two absent crossing lists also pass their comparisons, and the final gate only requires non-null untouched certificates.
- **Revision mismatch:** Revision reconstructs a separate assembly, uses slot.Kind for DriverPublishes where the harness derives the consumer kind from the port, and fingerprints no case probes. This is not necessarily the driven graph/schedule that produced the witness.
- **Fix:** Obtain the actual composed driven cases from the harness. Compare both protected/response directions, every case’s witnessed schedule, revision and complete crossing ledger. Require observed term evidence and reject incomplete replays. Validate the claimed index map as a bijection before applying it.
- **Regression:** Swap the role order of the existing E2 fixture, then add a failing reciprocal clause, a different second case, and meter exhaustion after the first case (`VesselM3aDualStitchTests.cs:94`).

## MEDIUM — canonical revision fallback is not permutation invariant

- **Code:** `Nouns/VesselDualCheck.cs:93–118,296–329`; Core `VesselEdits.cs:320–334`.
- **Repro:** On seven machines, use two intrinsically different peers and two equivalent socket consumers. Swap peer numbering so the raw peer-index text in the consumers reverses their sort order. Sorting before remapping can assign different canonical consumer order for the same assembly. Separately, a permuted scheduled `plug 0 1.0` changes the edit actor but leaves the literal peer untouched.
- **Fix:** Use an index-invariant canonicalizer or report that canonicalization was not proved above the cap; never substitute raw-index sorting for canonical equality. Remap parsed endpoint-bearing edits (including socket creation) and preserve formal endpoints.

## HIGH — role induction fabricates port-specific clog witnesses

- **Code:** `Typed/VesselTypedRoleInduction.cs:98–127,175–198`.
- **Repro:** Put two disconnected selective input/output paths on one body. Drive only the first into room contention with the blocking kind. The same event generates SharedRoomClog atoms for both paths if both have the selective topology. Any unrelated contention event in control suppresses all driven candidates. K=3 blockers are also lost by the hard-coded `1 - pk`.
- **Second failure:** An active but permanently gated or skipped pipe can produce a ReachKind claim and an inferred leak without any accepted passage. This can be useful as *potential topology*, not as a witnessed affordance.
- **Fix:** Match driven/control evidence on the resolved owner cell, competing kinds and actual port-linked route; enumerate all eligible distinct kinds. Separate graph candidates from demonstrated reach/leak, and require accepted transfers for the latter.
- **Regression:** Two disjoint paths, unrelated control contention, a kind-2 blocker, and a permanently closed gate (`VesselM3aIntegrationTests.cs:278` currently centers a two-kind fixture).

## MEDIUM — harness Supports can conceal a standing protection failure

- **Code:** `Typed/VesselTypedHarness.cs:129–175`.
- **Repro:** A good response plus a protected count violated in both driven and control produces Supports, even though DrivenCert is NotReached. It is correct not to call this a driver-caused Breaks; it is not protected support.
- **Fix:** Carry baseline protection failure separately and withhold Supports when driven protection is unmet. Keep the causal Breaks classification for held-in-control → breached-in-driven.

## MEDIUM — planner ignores the recording budget; cap trips on exact work

- **Planner code:** `Typed/VesselTypedPlanner.cs:27–38,47–63,74–98`; compare `Plan/VesselPlanner.cs:212–215`.
- **Repro:** Plan with MaxRecordings=1, no supplied meter and a goal with two cases. The baseline already records twice. With an external meter looser than the plan, the same bypass occurs.
- **Fix:** Use a shared local plan meter composed with the caller meter, charging before each case replay and retaining BestPartial on exhaustion.
- **Kernel code:** `Typed/VesselTypedRuntime.cs:628–687`.
- **Repro:** One finite source offers exactly MaxQuantumWorkPerTick units with no further eligible offers. The next loop marks capped before checking that the source/pipe is exhausted.
- **Fix:** Find the next eligible offer first, then mark capped only if there is actual work that cannot be admitted. Test limit−1, limit, and limit+1 from finite stock, not just the oversized exterior fixture (`VesselM3aBulkTests.cs:228–265`).

## MEDIUM — payable exit sampling ignores kind admission

- **Code:** `Typed/VesselTypedRuntime.cs:947–979`.
- **Repro:** Source holds only kind 0, destination has room, and the only active exit permits kind 1. Payable q reports one from total stock even though the allocator cannot fund a single quantum on the exit. A gate reading that mark can take the wrong branch.
- **Fix:** Use the compiled direction and source owner’s current vector; require at least one admitted kind that can individually pay cost. Leave room as the same shared scalar quantity. Add a selective test as well as unchanged K=1 coverage.

## MEDIUM — malformed exported index throws under raw construction

- **Code:** `Typed/VesselTypedRuntime.cs:140–166`.
- **Repro:** Directly construct a peer whose public Cell ref points at Cap.Count and bind to it. Resolve accepts the ref kind then indexes a missing Gid, rather than reporting a refused seam.
- **Fix:** Resolve with validated bounds or TryGetValue and retain the existing unresolved seam evidence. Exercise direct construction independently of the text reader and Stitch sanitizers.

## Blueprint disposition

- Explicit mask compilation and shared aggregate destination room are the right boundary for the 2A settlement rule. No change to offered-kind prefix or Core rotor order is proposed.
- Rule B needs a single executable legality boundary. Rule A needs an actual proof domain covering direction, maps and schedule rather than the current syntactic proxy.
- The parity, bulk, kernel, integration, dual and hygiene suites cover useful positive examples. Add the negative controls above before promoting their green result into a claim that omitted evidence, contested topology and incompatible cases cannot certify.
