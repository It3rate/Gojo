# M2 Peer Code Audit (Claude)

*How this audit was done:*
- I read the code in `/home/robin/Work/Gojo/`. Nothing was built or run, so every scenario below comes from reading the code, not from executing it.
- All paths are relative to `Gojo.EncodingC/Vessel/` unless they start with `Gojo.Encoding/`.
- **Line numbers are file-local**, read with `cat -n`.

## What holds up (verified)

- **`VesselCertify.Path` reserves before it records, every time:**
  - pressure + projection ×2 per case (`Plan/VesselCertify.cs:322`);
  - the Focus recording (`:341`);
  - Phase and Expectation clauses (`:512`, `:543`);
  - `CheckPassivity` ×2 (`:583`);
  - Count and Word lanes that are not in the shared trace (`:629`, `:718`).
  - Binder sensitivity is reserved too (`Plan/VesselBinder.cs:493`).
  - When the meter is exhausted, the remaining clauses become `Unobserved` and the verdict becomes `Unresolved` (`:411-447`).
- **The ledger:**
  - It is append-only.
  - `Untested` can never be stored (`Nouns/VesselProfile.cs` `Record` throws).
  - Breaks dominates.
  - Scene witnesses need a matching revision, and a short horizon gives `Untested`.
- **Classifier refusals:** world and stitch refusals give `Untested`, never Resists (`Nouns/VesselCollateralClassifier.cs:48-52`). Meter exhaustion gives `Untested` (`:41-45`).
- **Provenance** works on a single machine only, and a multi-machine noun gives `Unknown` (`Nouns/VesselProvenanceRead.cs:41-45`).
- **`Target`** is set by both route builders (`Plan/VesselSkeletons.cs:201,227,284`).

---

## Critical / must fix

### C1. Scene write-back produces false Resists, which then cause false pruning
**Where:** `Nouns/VesselNounBindingSource.cs:259-279`

**The defect.** `Observed` writes a Scene **Resists** for *every* `NotReached` certificate whose *last* binding targeted a noun, no matter which clause failed.
- The first step of a two-binding solution, or a multi-clause goal that is only partly met, both count.
- The store is shared, so later `Candidates()` calls in the **same** plan (`:153-162`), and the whole of Stage 2 (same `_sceneRevision`), see a Resists that matches the horizon and **prune** that body.

**Failure scenario:** the goal needs route A into box 1, then a gate edit. After the first step alone the certificate is NotReached, box 1 gets a Scene Resists, and the real two-step solution is pruned. The result is `MinimalityConditionalOnEvidence` resting on fabricated evidence.

**Fix:** write Scene witnesses only when:
- (a) the path's noun-targeting binding is its *only* binding, and
- (b) every Unmet term belongs to the clauses the slice oracle projected for that anchor.

Otherwise record nothing, so the body stays Untested.

### C2. Scene Supports is written without any collateral check
**Where:** `Nouns/VesselNounBindingSource.cs:244-258`

**The defect.** A Reached certificate writes a clean `Supports` with `Collateral: []`.
- If the caller did not protect the eggs, sitting on the egg box *reaches* the goal while the eggs are crushed.
- The ledger then holds a Scene Supports for the egg box. In Stage 2 or any later replan of the same scene, it goes to Tier 0 with no annotation.

**Fix:** before writing, run the rupture and exterior-loss checks on `cert.Pressures`, using the same logic as `VesselCollateralClassifier.cs:130-205` restricted to the noun's range. Write Breaks if anything is found. If no control is available, write nothing (it stays Untested), never Supports.

### C3. `VesselBodyKey` can give two behaviourally different machines the same key
**Where:** `Nouns/VesselBodyKey.cs:446-447, 452-453, 460-461, 488, 496-498`

**The defect.**
- Pipe `Use`, gate refs, recruit refs, goal refs and join refs are written with their **raw** index, not remapped through `oldToNew`.
- They are also absent from the WL colour signatures (`:334-390`).
- `VesselText.TryParseRef` accepts `c<n>`, so `use`, `goal`, gates and joins can all reference a cell (`Gojo.Encoding/Core/Vessel/VesselEdits.cs:171-179, 287-292`).

**Counterexample:**
- Machine A: cells `[cap2, cap3]` with `goal c0`, which points at the cap-2 cell.
- Machine B: cells `[cap3, cap2]` with `goal c0`, which points at the cap-3 cell.
- Both canonicalise to `C:2,3,` + `G:0.0=…`, so they get **equal keys for different machines**, and evidence is shared between them. The same happens with `use` on a pipe, which changes behaviour.
- `RenumberCells` (`:178-186`) copies these refs without remapping them, so the relabel tests cannot catch this.

**Fix:**
- Remap every ref of kind `Cell` through `oldToNew` when serialising, and include those incidences in `InitialCellSignature`.
- Remap them in `RenumberCells`.
- Add a test with a cell-ref `use` or `goal`.

### C4. `SliceKey` collisions let different response contracts share evidence
**Where:** `Nouns/VesselFacetSlice.cs:175-215`

**The defect.**
- `SerializeClause` leaves out the Expectation and Phase **projection lanes** (`E(lane:mask:hold:reach)` contains a lane *index* into an unspecified projection), `Breach`, `Certain`, and the Phase anchor and timing fields.
- `ComputeKey` also leaves out each case's `InertMachines` and the slice's `DriveOffTick`.
- An unknown clause kind is written as `"X"`.

**Failure scenario:** two slices whose expectations read *different* driver cells get the same key. One slice's Supports or Resists is then applied to the other: a false-safe answer or a false prune.

**Fix:**
- Serialise the full `Projection.Lanes`, every contract field, `InertMachines` and `DriveOffTick`.
- Make `Compile` return `NoContract` for any clause kind it cannot serialise.

### C5. Multi-case slices are silently cut to case 0
**Where:** `Nouns/VesselHarness.cs:176` (`baseCase = slice.Response.Cases[0]`), `Nouns/VesselCollateralClassifier.cs:61,96,115` (`CaseIndex == 0`)

**The defect.** `Compile` accepts and keys *every* case (`VesselFacetSlice.cs:136-153`), but only case 0 is ever run.

**Failure scenario:** a slice with a counterfactual case ("no feed must give no delivery") reports **Supports** while that case would fail. That is a false-safe answer.

**Fix:** make `Compile` reject `Cases.Count != 1` until multi-case evaluation exists, or run every case in both the driven and control runs.

---

## Important / edge cases

### I1. The control run is not driver-inert
**Where:** `Nouns/VesselHarness.cs:226-231`

**The defect.** The control run only puts drivers in `InertMachines`, which cuts their pipes. Two things still reach the body:
- `DriverPublishes` material slots, where body proxies read driver-published cells, so the **body's own pipes** keep pulling;
- driver **word lanes** read by body sockets.

Collateral that is triggered through these paths shows up in the control run too, so it is subtracted away (classifier `:133-147, :163-176`), and a Breaks is hidden. The forward slices use exactly this mode (`VesselM2ForwardTests.cs:~60`, `DriverPublishes: true`).

**Fix:** in the control run, also withhold driver publications. For example, add control-only probes that empty the driver's published cells and set its published words to their rest value, or swap in an inert twin of each driver. Until that exists, return `Untested` whenever any slot has `DriverPublishes`.

### I2. Normative clauses with a probe are silently dropped
**Where:** `Nouns/VesselHarness.cs:187-190` (`if (nc.Probe is { Count: > 0 }) continue;`)

**The defect.** Every bucket and colander norm in the fixtures has a probe (`VesselM2Fixtures.cs:35,61,84,101`). So `NormativeDeviation` can never fire for them, and only the egg fixture (`:185`, no probe) is monitored.

**Fix:** add body-only probes to *both* the driven and the control probe lists (they are matched, so attribution survives). Otherwise, report `NormsUnmonitored` in the result.

### I3. Extracting the body does not rebase its seams
**Where:** `Nouns/VesselHarness.cs:66-72`

**The defect.** The body machines are cloned with their scene-absolute `Proxy` and `Socket` peers, and then `Combine` places them at index 0.
- **Multi-machine noun:** its internal seams point at stale indices.
- **External seam:** it now points at a driver machine or out of range.

**Fix:**
- Rebase internal peers by `-FirstMachine`.
- Make external seams formal, which matches `VesselBodyKey`'s `EXT:` abstraction, or refuse with `Untested`.
- Add a test with a two-machine noun whose seam is internal.

### I4. The abstract source check compares by reference
**Where:** `Nouns/VesselHarness.cs:69`

**The defect.** `forbiddenSourceMachines.Contains(srcM)` uses reference equality on `VesselMachine`. A clone or relabelled copy of the source noun passes the check. Test B9 only checks the literal instance.

**Fix:** compare `VesselBodyKey.Compute(...).Structure` against the source keys, as the blueprint specified.

### I5. Stage 1 is bypassed whenever the target lane is not yet published
**Where:** `Nouns/VesselNounBindingSource.cs:143-148`

**The defect.** `FindPortLane(postZero…, target.Ref)` returns −1 in two cases, and either way the binding goes to **tier 1**, which skips pruning, ration and annotation:
- the usual route case, where the box's cell is published by the binding's own `watch` (`Plan/VesselSkeletons.cs:205-207`);
- a route that creates a new cell (`:160-167`, Target = `Cap.Count`).

So a protected Breaks box can still be emitted, as long as its load cell starts out unpublished.

**Fix:** key the facet by `(localMachine, VesselRef)` instead of the port lane. The harness binding can then publish the lane itself.

### I6. Stage 2 probes the root body but files the result under the post-edit key
**Where:** `Nouns/VesselNounBindingSource.cs:150` and `Nouns/VesselNounPlanner.cs:82-91`

**The defect.**
- `cand.Key` and `cand.PortLane` are computed on `postZeroMachines`.
- Stage 2 runs the harness on `scene.Machines`, the root, and records under `cand.Key`.
- If a parent path edited the body, the evidence is filed under the wrong body.
- If the lane only exists after the edit, the harness gives `PortMismatch` and writes a durable **Resists** under that key (see M5), which prunes the body in the Stage 2 replan.

**Fix:** keep the post-edit machines in `VesselWithheldCandidate` and run the harness on them, or recompute both the key and the lane on the root.

### I7. The budget is not shared across stages
**Where:** `Nouns/VesselNounPlanner.cs:47-52, 99-104`

**The defect.**
- Each `VesselPlanner.Plan` call creates fresh `SharedCounters`, so the two stages can spend up to **2× `MaxForks` and `MaxExecutedTicks`**. Only recordings are shared.
- `VesselPlanner.Plan` also ignores `budget.MaxRecordings` whenever a caller passes a meter (`Plan/VesselPlanner.cs:203`). `VesselNounPlanner` ignores both of its caps when a meter is passed in (`:34-37`).

**Fix:** pass the stage-2 budget minus what stage 1 used, and wrap any external meter in a cap set to the minimum of the limits.

### I8. The version-space depth cap is silent
**Where:** `Nouns/VesselRoleInduction.cs:323, 362-391`

**The defect.** `maxDepth = min(discLits, 4)`. If every hitting set needs more than 4 literals, `minimalSets` stays empty and `truncated` stays false. The result is `ClosurePassed: true`, G empty, `VersionSpaceTruncated: false`: an "induced nothing, nothing truncated" verdict that is a lie.

**Fix:** after the loop, set `truncated = true` when `minimalSets.Count == 0 && discLits.Count > maxDepth`. Also add a test that needs five literals.

### I9. Readiness silently becomes WrongStructure
**Where:** `Nouns/VesselRoleInduction.cs:122-153, 188-197`

**The defect.** With `ShortAtSource` but `sourcePortIndex == null`, or a source cell that cannot be resolved (such as a proxy), no preparation runs. The body still falls through to `WrongStructure` with `ReadinessMenuExhausted = false`. An empty intact store is then classified as wrong structure without any flag.

**Fix:** whenever a readiness cause was seen but no probe ran, return `Undetermined` with `ReadinessMenuExhausted = true`.

### I10. The co-reference check fails open and ignores time order
**Where:** `Nouns/VesselRoleInduction.cs:525-526, 534-557`

**The defect.**
- It returns `true` when there is no certificate or no pressure.
- The lineage is computed over all transfers in any order, so stock that reaches out-cell from the hold cell *after* the outbound transfer still "verifies" it.
- A decoy that is refilled from the hold cell later passes too.

**Fix:**
- Return `false` (or Undetermined) when evidence is missing.
- Build the lineage in tick order and require some hold→…→out chain with every tick ≤ the outbound transfer's tick.

### I11. The experiment chooser counts refusals as behavioural splits
**Where:** `Nouns/VesselExperimentChooser.cs:57-60, 65-66`

**The defect.**
- A candidate with no pressure (refused or Untested) becomes an `"X…"` series and forms its own *group*, which inflates `Groups.Count`. This is the refusal-as-split leak that the blueprint banned.
- Arrival keys use `DstOwnerCell` alone, so cells on two driver machines merge.

**Fix:**
- Skip any candidate whose `Classification.Verdict == Untested` or whose certificate is refused, and report it in its own partition.
- Key arrivals by `(machine, cell)`.

### I12. Persistence is never part of the harness classification
**Where:** `Nouns/VesselHarness.cs:244-249`, `Nouns/VesselMotifEnumerator.cs:184-189`

**The defect.**
- `Evaluate` never passes a `recoveryCert`, and `DriveOffTick` is unused, so `PersistentDamage` cannot come out of a harness run.
- `Synthesize` hard-codes ticks 3/4/7 and `StoreCells[^1]`, which assumes the coupling sits on the last store.

**Fix:** drive the recovery probe from `slice.DriveOffTick` inside `Evaluate`, and pass the coupled store explicitly.

### I13. Warnings are attached by "the machine was touched"
**Where:** `Nouns/VesselNounPlanner.cs:143-160`

**The defect.**
- A box selected through a word gate, with no transfer, is never annotated.
- Any transfer through the box, even a harmless one, *does* get annotated.
- Stage 1 warnings are dropped when Stage 2 runs (`finalSource` only).

**Fix:** record the `Target`s of the winning path from the observer, which sees each certificate together with its binding, and merge the warning maps from both stages.

---

## Minor / polish

### M1. The motif grammar makes C1 close to tautological
`Nouns/VesselMotifEnumerator.cs:97-125` generates **exactly** the three expected families. With `Caps:[3]` and variant 0, C1 asserts "3 of the 3 generated" (`VesselM2ForwardTests.cs:~95`).

**Fix:** add decoy families (cross-wired outlets, an orphan store, a cap of 1) so the test shows real elimination.

### M2. `Synthesize` accepts `ExpectedVerdict == Untested`
A candidate that fails to compile or bind then "fits". Reject that observation.

### M3. Atom bugs
In `Nouns/VesselRoleAtoms.cs`:
- `LeakRoleAtom(Any)` counts a gated *release* to an exterior as a leak (`:188-201`).
- `SpareRoleAtom` compares the string `"n{c}"` and ignores the recruit mask (`:222-226`).
- `GatedBySignalPort` can only be satisfied through driver-published sockets (`:139-147`).

### M4. Two small reporting bugs
- `CoarseFailurePair` always names `posIndices[0]` (`Nouns/VesselRoleInduction.cs:287`), not a positive that actually matches.
- `ExtentClosedAndIdempotent` (`:422-434`) never computes A‴, so the name claims more than the check does.

### M5. `PortMismatch` becomes a durable Resists
`Nouns/VesselHarness.cs:320-322` stores a Harness **Resists** with world revision 0. A binding mistake by the caller, or index drift (I6), becomes durable evidence that later prunes.

**Fix:** treat it as a compile-time rejection with no witness.

### M6. "Protected" is too wide
`IsGoalProtected` treats **every** goal-clause site as protected, including the response's own target lanes (`Nouns/VesselNounBindingSource.cs:331-361`). It also parses mark atoms with `int.TryParse` (`:320`). That is structural, but it is still string parsing that the hygiene scan does not see.

### M7. `Inspect(assembly: …)` mixes indices
`Nouns/VesselProvenanceRead.cs:186` evaluates body-local lanes against `assembly.Machines`, which is wrong when the noun is not at index 0.

### M8. Test-quality gaps
- No lens-stripped twin test exists anywhere in `VesselM2*Tests.cs`, although the blueprint requires one.
- `CallerUntouched` is asserted only 6 times in total.
- None of these has a test:
  - a multi-machine noun;
  - a cell-ref body-key case;
  - a harness-path meter-exhaustion test showing it never writes Resists (only certify is covered, `VesselM2FoundationTests.cs:128`);
  - a multi-case slice;
  - a `DriverPublishes` control-leak case.
- The hygiene scan (`VesselM2HygieneTests.cs:75`) covers `Nouns/` only, not the M2 edits in `Plan/`.

## Fix order

1. **Soundness of the evidence (C1–C5):** key collisions, false write-back, truncated cases.
2. **Attribution (I1–I3, I5, I6):** fix these before anyone trusts B2–B5.
3. **Honesty flags (I7–I10).**
4. **The rest.**

Add one targeted regression test per item. C3, C4, C5, I1 and I8 can each be reproduced with a fixture under 15 lines.
