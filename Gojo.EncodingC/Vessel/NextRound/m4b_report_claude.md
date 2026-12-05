# M4B report — Core VESSEL-5 + Readings/Plan + native wall passes + start→end event paths (Claude)

**Result:**
- `dotnet test Gojo.slnx --no-restore -v minimal` exits 0.
- 20 test assemblies, **8,012 tests, 0 failed, 0 skipped**.
- 0 compiler warnings in `Gojo.Encoding/` or `Gojo.EncodingC/Vessel/`.
- Both Core V5 SHA-256 locks now cover the 22-file set.
- The 1,030 pre-existing Core and EncodingC tests all pass unchanged, except the two hash-lock tests, which were updated as required.
- `VesselM4aWallProbeTests.cs` is untouched.
- Nothing is committed.

## 1. What was built

| Area | Delivered |
|---|---|
| **W1 holds** | `Holds` (cell → carrier ID). DSL suffix `^id`. Edits `hold <c> <id>` / `hold <c> -`. Refusals: InvalidHold, UnknownCarrier, CarrierCycle, ContainmentDepth. Guards after Offer: HoldInMotion, ContainmentDepth (destination depth + subtree height > 8), CarrierErasureHeld (Bag, `*` or coarsened seam). Carrying is one `VesselUnitTransfer`. Bridge invariant I-e. `L in <cell> <region>`. `VesselContainment.Chain/InRegion/Members/MemberParcels`. Holds are recorded in the topology. Clone, relabel and stitch-rebase all handle holds. |
| **W2 view gates** | `SocketGates`. DSL `K <peer>.<lane> ?gate...`. Gate refs are own L, own G, or previous-frame K. Edits `gate K<j>` / `ungate K<j>` / `socket … ?gate`. If any gate fails, or its operand is `AllMask` (whatever its certainty), the socket reads `AllMask`, its `KOccluded` bit is set, and a `VesselViewDetail` is logged. Applied in both Gather and SampleSocket. |
| **W3 recipes** | `R in -> out [width] [?gate]` and `R~ … ^trigger`, over owned finite Bag cells only. Refusals: RecipeOnOrdered, RecipeOnProxy, RecipeExteriorRefused, InvalidRecipe. Phase 4 runs after Move: phase-start stock and room budget, per-machine rotor, Width, quantum cap, atomic firing. Products are never inputs in the same tick. `VesselRecipeFiring` and `VesselRecipeDetail` record the kinds InputShort, InputContested, RoomShort, GateClosed, SpareInactive and WorkCapped. New atoms `x<r>` and `z<r>`. A per-kind conservation assert covers pipes plus recipes. Edits `recruit/cut/gate/ungate/width R<r>`, `recipe …`, `spare R …`. |
| **Hooks** | Sparse `PreTickSnapshots` (only for t ≥ 1 when an edit was applied). `[Flags] VesselEditEffect` and `VesselEdits.ClassifyEdit`. `IsFiatAction` is now `ClassifyEdit & (Stock\|Law\|Containment)`, and is still fiat for the empty edit. A parity test checks 46 V4 edits against the old implementation, kept verbatim. Writer emits `V 5` only when a V5 feature is used. |
| **Readings** | `VesselUnknownCause.Occluded`. B1 fixed: on an edited tick, held stock reads the recorded pre-tick frame, including use-steered pipes, which used to return Unknown. New predicates: `VesselInRegion`, `VesselRegionParcelCount`, `VesselRegionEveryParcelHasKind`, `VesselViewOccluded`, `VesselRecipeFired`, `VesselRecipeBlocked`. Signature: flags RideAlongCarrier/ViewGate/LocalRecipe, events Carried/Occluded/Transformed (11 events), `UInt128` motifs with bit `11·A+B`. H1 gates kept: no string literals in the new Readings code, and still exactly one `VesselCertify.Path(` call in Readings/. |
| **Plan** | `VesselReadingClause` is evaluated on the case's own certified replay through `VesselReadings.ContextOf`, so there is no second replay. New anchors: CarrierNotInRegion, ViewOccluded and RecipeBlocked (recruit R, open the gate by moving what it reads, supply input or cut a rival, drain room or stop filling). These anchors propose only `recruit`/`cut` of declared pipes and recipes; they never touch an observer's sockets. `VesselEventPath.FromCertificate` (+ `HasSequence`). |

## 2. Files touched

**Core (22-file locked set):**
- Modified: `VesselV4Types.cs`, `VesselModel.cs`, `VesselRuntime.cs`, `VesselRuntimeV4.cs`, `VesselText.cs`, `VesselEdits.cs`, `VesselPressure.cs`, `VesselStitch.cs`.
- New: `VesselV5Types.cs`.

**EncodingC:**
- Readings: `VesselCaseObservation.cs`, `VesselReadingTruth.cs`, `VesselReadings.cs`, `VesselSkeletonSignature.cs`, `VesselTickPredicate.cs`, and the new `VesselV5Readings.cs`.
- Plan: `VesselBinder.cs`, `VesselCertify.cs` (now also holds `VesselEventPath`), `VesselGoal.cs`, `VesselSkeletons.cs`.

**Tests:**
- New: `Tests/Gojo.Encoding.Core.Tests/VesselV5CoreTests.cs` (22), `Gojo.EncodingC/Vessel/VesselM4bScenarioTests.cs` (9), `Gojo.EncodingC/Vessel/VesselM4bEventPathTests.cs` (6).
- Hash locks: `VesselDiffTests.CoreV5All22Files_AreSha256Locked_AndContainNoFloatsOrMath` (`VesselV5Types.cs` added to the no-float strict list) and `VesselM2HygieneTests.All22CoreV5VesselFiles_AreUntouched_AndSha256Locked`.

**Test counts:**
- Core tests: 375 → **397** (+22).
- EncodingC: 655 → **670** (+15).
- Total: 1,030 → 1,067.

## 3. Event-path proofs (planner, Live regime, actuations only)

- **P1, carry to the freezer:** one `recruit 0`. The event path is Action ≺ Carried ≺ Transformed. The jar ends at 1 water + 2 ice: it is now full, so the second freeze is held by room.
- **P2, lower the curtain:** Alice starts blind (`Unknown(Occluded)`). The planner finds one `recruit 0` on her curtain pipe, and she then reads the signal. No `gate`/`ungate K` is ever proposed, and those are not Live-eligible anyway. **P2b** proves the converse: raise the screen so Alice is blinded while Bob keeps reading.
- **P3, drain before freezing:** a full jar (3/3).
  - Carry-only is certified **NotReached**: RoomShort, and the event path ends in RecipeHeld.
  - The planner returns the **2-edit** path (`recruit 0` carry + `recruit 1` drain).
  - The event path is Action ≺ Carried ≺ Transformed, and freezing happens strictly after arrival.

## 4. Design tradeoffs and deviations, stated plainly

1. **Hold-at-rest applies to carrier units only**, as the arena text says ("any carrier unit"). A plain tracked cup *can* enter a moving tray in the same tick. Cycle-freedom only needs the carrier rule. This differs from the Round 2 fork-4 example ("the cup waits"); a one-line change would extend it to every tracked unit if that rule is preferred.
2. **InputContested vs InputShort** follow the specified formula: contested iff `n0Vec − recipeUsed ≥ need`. Losing the last flour to a *pipe* (the bird) is InputContested. Losing it to a *rival recipe* is InputShort.
3. **A view gate on an unread operand is closed** whatever its certainty. `VesselSocketUnread` is **Met** on an occluded socket (a screened socket is definitely unread). `VesselSocketWordIn` gives `Unknown(Occluded)`.
4. **SampleSocket after a plug or new socket** evaluates socket-ref gates against the current K vector, because there is no previous frame mid-edit.
5. **Stitch rebase:** a hold whose carrier is not in the same part becomes `^0` and is refused as UnknownCarrier, rather than silently aliasing another part's ID.
6. **Plan file-count gate (6 files) kept:** the V5 anchors live in `VesselBinder.cs` and `VesselEventPath` in `VesselCertify.cs`, so the existing gate did not need loosening.
7. **Policy vs effect:** `gate/ungate K` are `View|Wiring` and not fiat. Planners never use them because no anchor proposes them and Live excludes Rewire. In Repair/Staged a *custom* binding source could still propose them; a hard refusal would need a regime rule (not added).
8. **Recipe GateClosed/SpareInactive details are emitted every tick** while the condition holds. This is complete but verbose; `VesselEventPath` filters them out.
9. **The ViewOccluded anchor reads the socket's declared gates** (and the cells they gauge) rather than `VesselViewDetail.GateIndex`. The result is equivalent, but it may propose actuations for every gate of a multi-gate socket.
10. **The jar crack is a recipe gated on `L z0 0`.** It keeps leaking while freezing stays room-held (ticks 3 and 4), which then frees room so freezing fires at tick 4.

## 5. Exact `dotnet test Gojo.slnx --no-restore -v minimal` output (summary lines)

```
Passed!  - Failed:     0, Passed:     6, Skipped:     0, Total:     6, Duration: 138 ms - PrimitiveForager.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   397, Skipped:     0, Total:   397, Duration: 1 s - Gojo.Encoding.Core.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    21, Skipped:     0, Total:    21, Duration: 2 s - Gojo.GearShapeLadder.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:  1074, Skipped:     0, Total:  1074, Duration: 4 s - Gojo.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    49, Skipped:     0, Total:    49, Duration: 5 s - Minds.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, Duration: 193 ms - OrnamentPathCampaign.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   155, Skipped:     0, Total:   155, Duration: 5 s - GojoCAD.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    67, Skipped:     0, Total:    67, Duration: 11 s - PrimitiveLearning.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   717, Skipped:     0, Total:   717, Duration: 17 s - PrimitiveMeasure.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:     4, Skipped:     0, Total:     4, Duration: 331 ms - OrnamentFollowup.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    69, Skipped:     0, Total:    69, Duration: 20 s - PrimitiveExplorer.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   670, Skipped:     0, Total:   670, Duration: 29 s - Gojo.EncodingC.dll (net10.0)
Passed!  - Failed:     0, Passed:   149, Skipped:     0, Total:   149, Duration: 28 s - ConstructionMachines.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   119, Skipped:     0, Total:   119, Duration: 22 s - UtilityEcology.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   129, Skipped:     0, Total:   129, Duration: 19 s - Phototaxis.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    25, Skipped:     0, Total:    25, Duration: 6 s - AdaptiveLifecycle.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:   725, Skipped:     0, Total:   725, Duration: 9 s - Gojo.Encoding.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    66, Skipped:     0, Total:    66, Duration: 40 s - CompositeEmergence.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:  3509, Skipped:     0, Total:  3509, Duration: 6 m 49 s - QualitativeExecution.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    49, Skipped:     0, Total:    49, Duration: 58 ms - OrnamentTension.Tests.dll (net10.0)
exit=0
```

**Warnings:**
- This final run printed no warnings, because its build was incremental.
- The previous clean-build full run (same Core sources) printed warnings only in `Tests/QualitativeExecution.Tests/*` (xUnit2012), none in `Gojo.Encoding/` or `Gojo.EncodingC/Vessel/`.
- Rebuilding EncodingC alone shows two pre-existing CS8714/CS8621 warnings in `Gojo.EncodingC/Flow/Engine.cs`. That file is outside Vessel/ and untouched.
