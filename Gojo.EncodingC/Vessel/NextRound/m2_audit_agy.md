# Milestone 2 Peer Code Audit (Agy)

Audited all 4 `Plan/` plumbing files, all 15 `Nouns/` runtime files, and all 8 `VesselM2*Tests.cs` / fixture files against `m2_unified_plan.md` and `Gojo.Encoding/Core/Vessel/`. Overall architecture and Core freeze hygiene are solid, but the audit uncovered **7 critical bugs**, **7 important edge-case bugs**, and **3 minor/test gaps**.

---

## Critical / Must-Fix

### C1. Pipe-indexed landmark atoms corrupted as cell indices in `VesselBodyKey` and `IsGoalProtected`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselBodyKey.cs:538-550`, `VesselNounBindingSource.cs:320` (Core reference: `VesselRuntime.cs:141-174`).
- **Scenario:** In VESSEL-3, only `'n'`, `'m'`, `'p'`, `'o'`, `'q'` atoms index cells; `'f'`, `'t'`, `'b'`, `'d'`, `'g'`, `'r'`, `'s'` index **pipes**. `AtomCellIndex` and `RemapAtom` parse `atom[1..]` unconditionally, so any machine with a pipe landmark (e.g., `L t0 0` or `L f1 1`) gets pipe index `0` remapped as cell `oldToNew[0]` during both `RenumberCells` and `CanonicalizeMachine` — corrupting renumbered clones and breaking key soundness. Identically, `VesselNounBindingSource.IsGoalProtected` (`line 320`) matches `L t0` against protected cell `c0`.
- **Fix:** Check `atom[0] is 'n' or 'm' or 'p' or 'o' or 'q'` before treating `atom[1..]` as a cell index in `AtomCellIndex`, `RemapAtom`, and `IsGoalProtected`.

### C2. Multi-step and live-edit misattribution in `VesselNounBindingSource.Observed`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselNounBindingSource.cs:223-279`.
- **Scenario:**
  1. **Live edits on noun (`AtTick > 0`):** Line 230 skips `st.AtTick != 0`. In `Live` mode, if a multi-step path edits the noun at `@1` (e.g., `cut 0` stopping a leak) and binds it, `forkBodyKey` equals the **unmodified** body, writing `Supports` onto the unmodified leaky noun!
  2. **Incomplete multi-step prefix writes `Resists`:** On step 1 of a 2-step plan (plug a valid noun, then actuate the driver on step 2), `cert.Verdict == NotReached` immediately writes `Scene`-scoped `Resists` onto that valid noun (`lines 259-275`), causing later expansions on the same revision to prune it!
- **Fix:** (1) Skip write-back whenever any `AtTick > 0` step touches `ctx.Noun.Body`. (2) Do not write `Scene`-scoped `Resists` on incomplete multi-step paths unless the blocking pressure/unmet term implicates `ctx.Noun.Body` directly (or restrict `NotReached` write-back to single-step bindings whose failure is attributed to the noun).

### C3. Multi-case facet slices silently drop `Cases[1..n]` in `VesselHarness` and `VesselCollateralClassifier`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselHarness.cs:176, 230-231`; `VesselCollateralClassifier.cs:61, 84-85, 96-97, 115-116`.
- **Scenario:** `VesselSliceCompile.Compile` validates all `slice.Response.Cases` (`VesselFacetSlice.cs:136-153`), and `ComputeKey` hashes all of them (`189-198`), yet `VesselHarness.Evaluate` only runs `slice.Response.Cases[0]` and `VesselCollateralClassifier.Classify` hardcodes `CaseIndex == 0` and `Pressures[0]`. A 2-case slice whose Case 1 fails (`Unmet`), ruptures (`P~`), or refuses is silently classified as `Supports`.
- **Fix:** Either run and classify every case `0..Cases.Count-1` (aggregating `Unresolved`, `Unmet`, and collateral across all cases), or explicitly reject `Cases.Count != 1` as `NoContract` in `VesselSliceCompile.Compile`.

### C4. `ReadinessMenuExhausted` emits `WrongStructure` instead of `Undetermined` (and misses unconfigured blockers)
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleInduction.cs:156-198`.
- **Scenario:**
  1. Line 189 sets `menuExhausted = cause == VesselResistCause.Other`, yet line 192 still returns `VesselBodyRoleClass.WrongStructure` instead of `Undetermined` — contradicting `m2_unified_plan.md:20` and polluting `negIndices` (`line 236`).
  2. When `sawShortAtSource && sourcePortIndex is null`, or `sawRoomBlock && partnerReceiverMachineInDrivers is null`, a readiness blocker occurred without any matching probe, yet `menuExhausted` is `false` and the body becomes `WrongStructure`.
  3. In partner contrast (`lines 171-185`), `contrastRun` returning `Breaks` or `Untested` falls through to `WrongStructure`.
- **Fix:** Return `VesselBodyRoleClass.Undetermined` whenever `ReadinessMenuExhausted` is true (including unconfigured source/receiver readiness probes when those pressures fired), and handle `Breaks`/`Untested` from `contrastRun` explicitly.

### C5. Silent version-space truncation (`maxDepth = 4`) and bogus `VersionSpaceTruncated` in `VesselRoleInduction.Induce`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleInduction.cs:323, 362-370`.
- **Scenario:**
  1. `maxDepth` caps hitting-set size at `4` without setting `truncated = true`. On a closed pool whose minimal hitting set has 5 literals, `Induce` returns `ClosurePassed: true, MinimalContractsG: [], VersionSpaceTruncated: false`.
  2. Conversely, lines 362-363 continue searching `size = minCard + 1 .. 4` after finding minimum-cardinality contracts, filling `minimalSets` to `maxContracts = 256` and tripping `VersionSpaceTruncated = true` on larger sets that line 370 immediately discards!
- **Fix:** Stop after completing the first `size` that yields `minimalSets.Count > 0` (so `maxContracts` only bounds minimum-cardinality ties). If `minimalSets.Count == 0` when `maxDepth < discLits.Count`, set `truncated = true`.

### C6. False-safe forward prediction loophole when `MaxSpareCouplings >= 1`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselMotifEnumerator.cs:211-217`.
- **Scenario:** Under positive-only observations with `MaxSpareCouplings = 1`, both `variant 0` (clean) and `variant 1` (latched `P~` rupture) satisfy every positive observation. Grouping only by `c.Family` and keeping `minElem` prunes `variant 1` solely for having more elements! Querying a subsequent load slice via `PredictAcrossClass` then sees only clean survivors and returns **`Agreed(Supports)`** (false-safe) instead of `PossibleBreak`.
- **Fix:** Retain minimal representatives per `(c.Family, c.HasLatchedRupture, c.HasStatelessLeak)` (or all nondominated variants within the cap) so unobserved rupture hypotheses survive until disproved.

### C7. `VesselSliceKey` omits `DriveOffTick`, `InertMachines`, and `Projection.Lanes`/`Certain`/`Breach`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselFacetSlice.cs:175-215`.
- **Scenario:** `ComputeKey` never serializes `slice.DriveOffTick` or `gc.InertMachines`, and `SerializeClause` (`lines 210-213`) omits `Projection.Lanes`, `Certain`, and `Breach` for `VesselPhaseGoalClause` / `VesselExpectationGoalClause`. Two slices probing different driver lanes (e.g., `M0.c0` vs `M0.c1`) or different `DriveOffTick` produce identical `VesselSliceKey`s, silently aliasing witnesses in `VesselProfileStore`.
- **Fix:** Include `DriveOffTick`, `gc.InertMachines`, full `Projection.Lanes`/`Passages`, `Certain`, and `Breach` in `ComputeKey` / `SerializeClause`.

---

## Important / Edge-Case

### I1. Stage-2 meter exhaustion can discard a Stage-1 certified plan or misreport `Cause`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselNounPlanner.cs:64, 95-114, 128`.
- **Scenario:** If Stage 1 returns `Certified` with `Surprises.Count > 0`, Stage 2 probes withheld candidates and re-plans; if Stage-2 `VesselPlanner.Plan` exhausts `sharedMeter`, line 110 overwrites the `Certified` `stage1Res` with `Unresolved`! Conversely, if Stage 1 returned `Unresolved (NoLegalAction)` and Stage 2 exhausts `sharedMeter` during harness probes, `finalRes.Cause` stays `NoLegalAction` instead of `BudgetExhausted`.
- **Fix:** Preserve `stage1Res` if `stage1Res.Outcome == Certified && stage2Res.Outcome != Certified` (keeping `minUnproved = true`), and report `BudgetExhausted` when `sharedMeter.Exhausted` aborts Stage 2 on an unresolved Stage 1.

### I2. `FindUnprotectedWarningsForCertificate` false positives and signal-port false negatives
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselNounPlanner.cs:134-162`.
- **Scenario:** Checking `touchedMachines.Contains(target.Machine)` over `pr.Transfers` attaches an egg-box's collateral warning to a *sturdy-box* winner whenever the egg-box has any background internal transfer, conflates safe vs breaking ports on one machine, and misses Signal-only (`Socket`) bindings that produce zero material transfers.
- **Fix:** Record the exact `VesselSkeletonBinding.Target`s used along each observed path in `VesselNounBindingSource.Observed` (keyed by `CanonicalPathKey`) and match warnings strictly by those bound targets.

### I3. Non-passive observer and multi-machine baseline mismatch in `VesselProvenanceRead`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselProvenanceRead.cs:85, 92, 109, 145, 195-212`.
- **Scenario:** `Inspect` ignores `res.Passivity`: a `Taking`/`Read`/`Perturbing` observer can induce `Deviating` and falsely set `Owed = true` / blame the diff. Also, when `assembly` is provided (e.g., body + observer), live evaluation runs `assembly.Machines`, while baseline/selective replays at lines 109 and 145 pass `assembly: null` (single machine `[baseline]`), failing any `ObserverPartPath` or multi-machine `clause.Lanes`.
- **Fix:** Do not mark `Owed` or blame steps when `Passivity is not (null or VesselPassivityVerdict.Passive)`. When `assembly is not null`, clone `assembly.Machines` with `noun.Body.FirstMachine` replaced by the replayed machine for baseline/selective checks.

### I4. `VerifyTransferCoReference` ignores causal tick order and accepts missing pressures / zero outflow
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleInduction.cs:525, 534-557`.
- **Scenario:** Line 525 returns `true` when `coRefPorts != null` and `cert` has no pressures; lines 534-548 ignore `tr.Tick`, so a tick-3 transfer `holdCell -> outCell` retroactively validates a tick-1 decoy outflow `outCell -> driver`; line 557 returns `true` when `holdCell == outCell` even if zero transfers crossed from `outCell` to any driver.
- **Fix:** Return `false` if `coRefPorts != null` and `cert?.Pressures[0]` is null; propagate earliest arrival tick monotonically (`tr.Tick >= earliest[src]`) and require an accepted transfer `outCell -> driver` at `tr.Tick >= earliest[outCell]`.

### I5. `VerifyGaloisRoundTrip` corrupts metrics on meter exhaustion; `VesselExperimentChooser` collides drivers & swallows exhaustion
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleInduction.cs:439-468`; `VesselExperimentChooser.cs:62-67, 124-132`.
- **Scenario:** In `VerifyGaloisRoundTrip`, an exhausted `ClassifyBody` yields `Undetermined` (`actualPos == false`), turning exhaustion into bogus `heldOutFalseSafe++` or fake `heldOutCorrect++`. In `VesselExperimentChooser`, `byDstCell` keys only by `tr.DstOwnerCell` (colliding multiple driver machines), treats refused runs (`pr is null`) as a valid `"X"` partition group, and `ChooseBest` silently breaks on `MeterExhausted` without flagging partial menu evaluation.
- **Fix:** Propagate `MeterExhausted` out of both `VerifyGaloisRoundTrip` and `ChooseBest`; key `byDstCell` by `(tr.DstOwnerMachine, tr.DstOwnerCell)` and reject/flag refused runs rather than grouping `"X"`.

### I6. `VesselRoleAtomExtractor` misses `Orient == 0` / gate-mask checks and upstream-store leaks/spares
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselRoleAtoms.cs:187, 211, 218, 225`.
- **Scenario:** `SpareRoleAtom` (`line 225`) checks `mk.MarkInt <= sa.MaxThreshold` without checking `g.Mask` or `body.Orient`, so a low-level trigger (`^L0:-`) or flipped `Orient == 0` machine falsely matches an overload rupture atom (and line 218 omits `!body.Proxy.ContainsKey(p.B)`). Also, `LeakRoleAtom` and `SpareRoleAtom` only walk `forward: true` from `StorePort`, missing upstream stores feeding an `Out` port (like `store2 -> c1` + `store2 -P~-> ext`).
- **Fix:** Verify `(g.Mask & (body.Orient == 1 ? AfterBit : BeforeBit)) != 0` and `!body.Proxy.ContainsKey(p.B)` in `SpareRoleAtom`; walk backward as well when `slice.Ports[StorePort].Dir == VesselPortDir.Out`.

### I7. `ProbeRecoveryPersistence` lacks no-load baseline & refusal check; `VesselCollateralClassifier` ignores `recoveryCert.MeterExhausted`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselHarness.cs:295-315`; `VesselCollateralClassifier.cs:41, 208-226`.
- **Scenario:** `ProbeRecoveryPersistence` ignores `cert.Refusal` (returning `PersistsAfterRecovery: false`) and checks raw post-refill exterior flow without a no-load control (so a pre-leaking colander falsely reports `PersistsAfterRecovery: true`). In `VesselCollateralClassifier.Classify`, `recoveryCert.MeterExhausted == true` is not checked at line 41, silently omitting `PersistentDamage` instead of returning `Untested`/`MeterExhausted`.
- **Fix:** Check `cert.Refusal` and compare post-refill exterior flow against a no-load refill control in `ProbeRecoveryPersistence`; check `recoveryCert?.MeterExhausted == true` alongside `drivenCert`/`controlCert` at `VesselCollateralClassifier.cs:41`.

---

## Minor / Polish

### M1. Wrapped `IVesselBindingSource` meter wiring gap in `VesselPlanner.Plan`
- **Where:** `Gojo.EncodingC/Vessel/Plan/VesselPlanner.cs:205-206`.
- **Scenario:** `bindingSource is VesselStaticBindingSource` misses wrapper sources constructed outside `VesselNounPlanner` (e.g., `new VesselNounBindingSource(new VesselStaticBindingSource(), ...)`), leaving `EmitPipeCondition`'s 2 sensitivity recordings unmetered.
- **Fix:** Add an internal/public `IVesselMeterAwareBindingSource` (or pass `activeMeter` when wrapping) so `VesselNounBindingSource` propagates `activeMeter` to `_inner`.

### M2. Probed normative clauses skipped in `VesselHarness.Evaluate`; `PortMismatchResult` uses `WorldRevision = 0`
- **Where:** `Gojo.EncodingC/Vessel/Nouns/VesselHarness.cs:189-190, 322`.
- **Scenario:** Line 189 skips any `VesselNormativeClause` with a non-empty `Probe` (and ignores `nc.Ticks`); line 322 stamps `WorldRevision = 0` on `PortMismatchResult`, which won't match a non-zero `sceneRevision` if stored with `Scope = Scene`.
- **Fix:** Document or run probed norms in their own matched post-run check; compute `WorldRevisionOf` on `PortMismatchResult` when `scope == Scene`.

### M3. Hygiene & test coverage gaps
- **Where:** `VesselM2HygieneTests.cs:87`, `VesselM2RetrievalTests.cs:271-302`, `VesselM2ForwardTests.cs`, `VesselM2ReverseTests.cs:241-304`.
- **Gaps:** (1) `VesselM2HygieneTests.cs:87` omits `.Name` and `VesselDerivation.Target` checks; (2) `BaselineEquivalenceGate` only tests a 1-machine `Live` fixture (add a multi-machine `Repair` fixture exercising `EmitPipeCondition`); (3) Suites C & D never assert `CallerUntouched`; (4) `VesselM2ReverseTests.cs:241-304` leaves 5 unused locals (`stocked`, `empty`, `emptyDirect`, `relSlice`, `relSliceDirect`).
