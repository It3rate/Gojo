# Milestone 4B (Core `VESSEL-5`) Final Synthesis Adversarial Audit

The synthesized Core `VESSEL-5` + `Readings/` + `Plan/` + `Nouns/` implementation (based on Claude's build + all 11 cross-check fixes & cherry-picks from Codex, Claude, and Agy) is now green in `/home/robin/Work/Gojo` (**401 / 401** Core + **672 / 672** `Gojo.EncodingC` = **1,073 / 1,073**, 0 warnings in Core/`Vessel/`, both 22-file Core `V 5` SHA-256 locks green, M1 6-file `Plan/` gate untouched).

A full copy of the synthesized files (`Core/`, `Readings/`, `Plan/`, `Nouns/`, `Tests/`) has been placed under `.m4b_final_audit/` inside your worktree.

## Your Task (Read-Only, Fast & Ruthless)

Do **NOT** edit repository source files. Audit `.m4b_final_audit/` specifically for **real soundness bugs, regressions introduced by the 11 synthesis patches, or Core/hygiene edge cases**.

Check these 10 synthesized areas closely:
1. `Core/VesselEdits.cs`: `spare R` 0-pipe crash guard, `isV4Context` coverage (`socket ... ?gate`, `landmark in`, `cell ... ^<id>`), immediate `SampleSocket` on live `gate K`/`ungate K`, `cell ... ^<id>` append, and `ClassifyEdit` `Containment` + `IsFiatAction` parity.
2. `Core/VesselModel.cs`, `Core/VesselRuntime.cs`, `Core/VesselRuntimeV4.cs`: unbounded `HashSet<int>? KOccluded` + `IsSocketOccluded`, unconditional clear in `Gather()` and top of `SampleSocket()`, and removal of `MaxGatedSockets`.
3. `Core/VesselText.cs` & `Core/VesselModel.cs`: `R!` cut recipe & `R~ ... +` recruited-spare round-trip + distinct `WorldRevision`, and refusal of `^trigger` on non-spare `R`/`R!`.
4. `Core/VesselStitch.cs`: two-pass `StitchWithRebase` cross-part carrier resolution (local map first, unique cross-part second, else `0` -> `UnknownCarrier`).
5. `Core/VesselCollapse.cs`: `|| m.UsesV5` veto.
6. `Core/VesselPressure.cs`: lazy `PreTickSnapshots` (`EmptyPreTick` when no edits ran).
7. `Core/VesselRuntimeV4.cs`: `RunRecipes` `long cost` summation + continuing on `WorkCapped` so all remaining open recipes emit `WorkCapped` details.
8. `Nouns/VesselBodyKey.cs`: `RenumberCells` V5 remapping (`Holds`, `Recipes`, `SocketGates`, `InRegion`) + canonical serialization in BOTH V3/V5 and V4 serializers.
9. `Readings/VesselCaseObservation.cs` & `Readings/VesselSkeletonSignature.cs`: `IsSocketOccluded`, V5 carrier-guard tendencies (`HoldInMotion | CarrierErasureHeld | ContainmentDepth`), `Holds` cross-machine edges in `ComponentOfSnapshot`, and `FromPredicate(VesselInRegion / RegionCount / RegionEveryParcelHasKind) => Empty`.
10. `Plan/VesselSkeletons.cs`, `Plan/VesselCertify.cs`, `Plan/VesselBinder.cs`: `ClassifyVerb` delegation to `VesselEdits.ClassifyEdit`, multi-intervention `VesselReadingClause` deduplicated arm execution inside `VesselCertify.Path` (6-file `Plan/` gate intact), and `GaugeCells` socket/proxy resolution.

## Output Format

Write your concise audit report to `Gojo.EncodingC/Vessel/NextRound/m4b_final_audit_<your_model>.md` (`codex`, `claude`, or `agy`):
1. **Verdict:** `SHIP` or `FIX FIRST` (only `FIX FIRST` for genuine concrete bugs with file/line + concrete trigger + minimal fix).
2. **Confirmed Bugs / Regressions** (if any).
3. **10-Patch Checklist:** 1-line PASS/ISSUE for items 1–10 above.

Be ruthless on real bugs and silent on style nits.
