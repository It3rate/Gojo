# Milestone 4A Final Synthesis Adversarial Audit

The synthesized Milestone 4A implementation (based on Claude's modular 9-file architecture + all 8 cross-check fixes & cherry-picks from Codex, Agy, and Claude) is now green in `/home/robin/Work/Gojo` (**375/375** Core tests + **650/650** `Gojo.EncodingC` tests = **1,025/1,025** total, 0 Vessel warnings, Core `V 4` 100% untouched).

A full copy of the synthesized M4A files (`Readings/*.cs` + `VesselM4a*.cs`) has been placed in `.m4a_final_audit/` inside your worktree.

## Your Task (Read-Only, Fast & Sharp)

Do **NOT** modify repository source files. Audit `.m4a_final_audit/` specifically for **real soundness bugs, regressions introduced by the synthesis patches, edge-case mismatches against Core `V 4`, or anti-cheat/hygiene slips**.

Check these 8 patched areas closely:
1. `VesselReadings.cs`: vacuous `VesselOrderClause` anchor (including `ticks == 0`) & `BuildCasePipesByTick` replaying timed probe edits via `VesselEdits.TryApply` without string parsing.
2. `VesselCaseObservation.cs`: `ResolveCell(..., allowExterior)`, `Count` mapping proxy `ProxyKindMaps` via `VesselStitch.TryClassifyKindMap` + `CollapseToBulk -> Unknown(Unobserved)`, `IdentityDetails`, and `SourceHeldStock` / `EndpointCanPay` / `ReadUseStep` (exterior `*`, `Cost`, per-kind `Vec` & proxy kind-map projection, ordered head-parcel kind, reversible `Use` step, live post-edit pipes).
3. `VesselTickPredicate.cs`: `VesselArrival.PulseTick` resolving proxy cells to `(ownerMachine, ownerCell)` before calling `ArrivalsAt`/`DeparturesAt`.
4. `VesselEpisodeReadings.cs`: `VesselBoundaryScan.FirstStop` short-circuiting on `FirstUnknownTick` in `VesselUntil`/`VesselWhileNot`, and dynamic `VesselInTimeByBoundary`.
5. `VesselDegreeReadings.cs`: `VesselRatio` `Denominator <= 0` guard.
6. `VesselForceReadings.cs`: time-respecting `VesselEnablement` delivering chain (`x.Tick <= limit`, checking `before.TendencyBlockedAt` at `t <= maxTick`), and `VesselBecause` budget-exhausted `Alone` arm.
7. `VesselSkeletonSignature.cs`: connected-component scoping (`ComponentOf`) in `MotifsOf`, ignoring unread `AllMask` mark transitions in `ThresholdCrossed`, and `Project` coverage.
8. `VesselM4a*.cs`: tightened `H1` zero-letter runtime string literal check + exact `certifyCallCount == 1`, `W2b` gated-relay false-zero probe, and `VesselM4aAuditRegressionTests.cs`.

## Output Format

Write your audit report to `Gojo.EncodingC/Vessel/NextRound/m4a_final_audit_<your_model>.md` (replace `<your_model>` with `codex`, `claude`, or `agy`):
1. **Verdict**: `SHIP` or `FIX FIRST` (only `FIX FIRST` for genuine concrete bugs with file/line + failure scenario).
2. **Confirmed Bugs / Regressions** (if any): exact file, line, concrete trigger, and exact minimal fix.
3. **Verification of the 8 Synthesis Patches**: 1-line PASS/ISSUE status for each of the 8 items above.

Be ruthless on genuine bugs and silent on style nits.
