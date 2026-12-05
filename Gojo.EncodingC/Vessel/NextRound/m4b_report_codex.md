# Milestone 4B — Codex

Core VESSEL-5 implements ride-along containment, observer-local socket occlusion, and atomic local Bag recipes. The M4A W1–W3 test file was left untouched.

| Area | Implementation and evidence |
| --- | --- |
| Containment | Sparse holds are keyed by owned cells and refer to positive tracked parcel IDs. Normal pipes move only the carrier. Offer-time guards hold an ordered prefix before accept when movement would erase identity, enter a moving ancestry, or exceed the depth limit. Membership uses resolved owner cells and the live containment chain. Tests include nesting, simultaneous swaps, erasure, depth, relabeling and stitch rebase. |
| View | Gates run against the observer's just-judged local gauges or one shared previous-socket frame. A failed or unread gate writes `AllMask` and a separate occlusion witness. The sparse set of occluded socket indices avoids an artificial machine-word socket limit. Sally–Anne memory is a physical cell gated by the observer's socket. |
| Recipes | An integer rotor allocates atomic batches from independent post-pipe stock and room budgets. Recipes cannot spend another recipe's fresh output or newly freed room in the same tick. Tick-start eligibility delays a newly arrived jar's first freeze until the next tick. `Z` counts payable room refusals and does not increase for dry input. The pipe conservation assertions and post-pipe recipe delta check together cover the complete per-kind tick. |
| Readings and planning | Readings use certified pre-tick snapshots instead of replaying edits to reconstruct stock. Reading-only goals use the existing pressure replay, with distinct intervention arms deduplicated inside the same certificate operation. V5 binder anchors propose local physical actions through ordinary planner budgets and edit guards. Event paths project the winning certificate, including the restored screen observation, without resimulation. |
| Path proofs | P1 recruits the carry pipe and then freezes. P2 recruits a physical screen drain in Live mode. P3 certifies direct carry as blocked by room and finds a two-edit path that drains strictly before carrying and freezing. |

The planner remains a bounded, local proposal engine. These proofs do not imply completeness over arbitrary containment graphs. Scope remains owned finite Bags for recipes and published sockets for view gating. The new durable cut recipe spelling is `R!`, so writing a cut program does not silently re-enable its law on parse.

Touched Core files are `VesselCollapse.cs`, `VesselEdits.cs`, `VesselModel.cs`, `VesselPressure.cs`, `VesselRuntime.cs`, `VesselRuntimeV4.cs`, `VesselStitch.cs`, `VesselText.cs`, `VesselV4Types.cs` and `VesselV5Types.cs`. Integration is in `Readings/{VesselCaseObservation,VesselReadingTruth,VesselReadings,VesselSkeletonSignature,VesselV5Readings}.cs` and `Plan/{VesselBinder,VesselCertify,VesselEventPath,VesselGoal,VesselSkeletons}.cs`. Coverage is in `VesselV5CoreTests.cs`, `VesselM4bScenarioTests.cs` and `VesselM4bEventPathTests.cs`; the existing Plan hygiene scan includes the new Plan file. Both SHA-256 manifests now lock all 22 Core Vessel source files.

## Verification

`dotnet test Gojo.slnx --no-restore -v minimal`

Exit code **0**. **7,994 passed**, 0 failed, 0 skipped across 20 test assemblies. No warnings in Core or Vessel. The build reported 2 warnings outside that scope (CS8714 and CS8621 in `Gojo.EncodingC/Flow/Engine.cs`).

Exact test summary lines

```text
Passed!  - Failed:     0, Passed:     6, Skipped:     0, Total:     6, Duration: 1 s - PrimitiveForager.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   386, Skipped:     0, Total:   386, Duration: 1 s - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    21, Skipped:     0, Total:    21, Duration: 3 s - Gojo.GearShapeLadder.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, Duration: 247 ms - OrnamentPathCampaign.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:  1074, Skipped:     0, Total:  1074, Duration: 6 s - Gojo.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    49, Skipped:     0, Total:    49, Duration: 5 s - Minds.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    67, Skipped:     0, Total:    67, Duration: 15 s - PrimitiveLearning.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   155, Skipped:     0, Total:   155, Duration: 5 s - GojoCAD.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   717, Skipped:     0, Total:   717, Duration: 21 s - PrimitiveMeasure.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69, Duration: 25 s - PrimitiveExplorer.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   725, Skipped:     0, Total:   725, Duration: 11 s - Gojo.Encoding.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   129, Skipped:     0, Total:   129, Duration: 25 s - Phototaxis.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:     4, Skipped:     0, Total:     4, Duration: 269 ms - OrnamentFollowup.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   149, Skipped:     0, Total:   149, Duration: 31 s - ConstructionMachines.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   119, Skipped:     0, Total:   119, Duration: 18 s - UtilityEcology.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   663, Skipped:     0, Total:   663, Duration: 29 s - Gojo.EncodingC.dll (net10.0)
Passed!  - Failed:     0, Passed:    25, Skipped:     0, Total:    25, Duration: 5 s - AdaptiveLifecycle.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    66, Skipped:     0, Total:    66, Duration: 41 s - CompositeEmergence.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    49, Skipped:     0, Total:    49, Duration: 84 ms - OrnamentTension.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:  3509, Skipped:     0, Total:  3509, Duration: 6 m 54 s - QualitativeExecution.Tests.dll (net10.0)
```
