# Milestone 2 — Parallel Peer Code Audit Prompt

The full Milestone 2 implementation (`M2.0` – `M2.3`, 30 new M2 tests currently passing) has been written in `/home/robin/Work/Gojo/` according to `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m2_unified_plan.md`.

Your job is to perform a **ruthless, concrete peer code audit** of the implementation in `/home/robin/Work/Gojo/`. Do NOT modify any code, run git, or run dotnet — inspect the actual files directly and hunt for subtle bugs, loopholes, hygiene leaks, false-safe paths, or unmet blueprint guarantees!

## Files to Audit (All in `/home/robin/Work/Gojo/`)

1. **Additive M1 plumbing (`Gojo.EncodingC/Vessel/Plan/`):**
   - `VesselSkeletons.cs` (`Target` field on `VesselSkeletonBinding`, `BuildCrossMachineRoute`, `BuildCrossMachineWordGate`)
   - `VesselCertify.cs` (`IVesselReplayMeter`, `Recordings`, `MeterExhausted`, pre-recording reservations before every `Record` and `CheckPassivity`×2)
   - `VesselBinder.cs` (`Meter` on `VesselStaticBindingSource`, `EmitPipeCondition` sensitivity reservation, `EmitOpenSlot` `Target`, `ResolveRefToAnchors` `AtMask` fix)
   - `VesselPlanner.cs` (`IVesselCertificateObserver`, `MaxRecordings`, `RecordingsUsed`, `PlanReplayMeter`, observer callback, exhaustion propagation)

2. **New M2 runtime (`Gojo.EncodingC/Vessel/Nouns/`):**
   - `VesselReplayMeter.cs`
   - `VesselBodyKey.cs`
   - `VesselProfile.cs`
   - `VesselNoun.cs`
   - `VesselProvenanceRead.cs`
   - `VesselFacetSlice.cs`
   - `VesselCollateralClassifier.cs`
   - `VesselHarness.cs`
   - `VesselSliceOracle.cs`
   - `VesselNounBindingSource.cs`
   - `VesselNounPlanner.cs`
   - `VesselMotifEnumerator.cs`
   - `VesselExperimentChooser.cs`
   - `VesselRoleAtoms.cs`
   - `VesselRoleInduction.cs`

3. **New M2 test suites (`Gojo.EncodingC/Vessel/`):**
   - `VesselM2HygieneTests.cs`
   - `VesselM2FoundationTests.cs`
   - `VesselM2Fixtures.cs`
   - `VesselM2ProvenanceTests.cs`
   - `VesselM2SliceTests.cs`
   - `VesselM2RetrievalTests.cs`
   - `VesselM2ForwardTests.cs`
   - `VesselM2ReverseTests.cs`

## Specific Things to Attack & Verify

1. **Metering & Truncation Honesty (`B1`):** Is there ANY recording path in `Plan/` or `Nouns/` that can overshoot `MaxRecordings`, execute without reserving first, or turn meter exhaustion into `Resists` / `Supports` / `WrongStructure`?
2. **Body Key & Cache Soundness (Fork A):** Can `VesselBodyKey` ever alias two behaviorally distinct machines (missing fields, proxy/socket seams, multi-machine nouns, orientation, pins, marks, goals, joins), or lose a `Breaks` witness, or leak `Scene` evidence across world revisions/horizons?
3. **Provenance & Collateral Attribution (Forks C & D):** Any bug in `VesselProvenanceRead` (multi-machine, wrong orient, selective blame, passivity), `VesselHarness` (multi-case slices, control-run driver inertness, `DriverPublishes`, `Abstract` source-membership check, `ProbeRecoveryPersistence`), or `VesselCollateralClassifier` (`Rupture`, `ExteriorLoss`, `NormativeDeviation`, `ProtectedDeviation`, `WorldRefusal -> Untested`)?
4. **Two-Stage Retrieval & M1 Seam (Fork E):** Any loophole in `VesselNounBindingSource` (e.g., `Observed` write-back on multi-step paths, repair-fork attribution, `IsGoalProtected`, `Surprises`, Stage 2 `UseTrial` / harness write-back, `MinimalityUnproved` / `MinimalityConditionalOnEvidence`, or `VesselNounPlanner.FindUnprotectedWarningsForCertificate`)?
5. **Forward Synthesis & Experiment Chooser (Fork F):** Any false-safe loophole in `VesselMotifEnumerator` / `PredictAcrossClass`, motif grammar bias, `BuildStoreDose` / `ProbeRecoveryPersistence`, or `VesselExperimentChooser`?
6. **Reverse Induction, Co-Reference & Galois Round Trip (Fork G):** Any bug in `VesselRoleAtomExtractor` (`ReachRoleAtom`, `CoRefRoleAtom`, `LeakRoleAtom`, `SpareRoleAtom`), `VesselRoleInduction` (source-local prep, receiver-room contrast, `VerifyTransferCoReference`, S/G search depth cap `maxDepth = 4` vs truncation flag, `JustifyingNegatives`, `VerifyGaloisRoundTrip`)?
7. **Hygiene & Test Quality:** Are any tests tautological, overly weak, or missing a crucial negative/regression check (e.g., lens-stripped twins, `CallerUntouched`, sealed corpus)?

## Output Format
- Concise, actionable, line-cited findings ordered by severity: **Critical / Must-Fix**, **Important / Edge-Case**, and **Minor / Polish** (aim for 80–180 lines).
- For every finding, cite exact `File:Line`, explain the concrete failure scenario, and give the minimal surgical fix.
- Do NOT edit repo code, run git, or run dotnet.
