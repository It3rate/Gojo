# Milestone 4A Implementation Report (Agy)

**Baseline:** Commit `98342eb5` (Core `VESSEL-4` 100% untouched; all 21 Core `V 4` SHA-256 locks intact).

---

## 1. Architecture & Key Design Choices (`Gojo.EncodingC/Vessel/Readings/`)

Three lens-free, integer-only, sole-judge source files were added strictly above frozen Core `VESSEL-4`:

1. **[`VesselReadingTypes.cs`](../Readings/VesselReadingTypes.cs)** — Complete Compositional Reading Algebra:
   - **Honest 3-valued verdict & distinct unknown causes:** `VesselReadingVerdict` (`Met | Unmet | Unknown`) paired with `VesselReadingUnknownCause` (`None | OpenSlot | Unobserved | Overdetermined | BudgetExhausted | Refused | AbsentRole`).
   - **Kleene strong 3-valued combinators & strict universal quantification:** `NotReading` (`Not(Unknown(c)) == Unknown(c)`), `AndReading`, `OrReading`, and `AllOfReading` (strictly requires domain completeness—returns `Unknown` if any member is open/unobserved/absent/refused or if the domain is empty).
   - **Point-in-time predicates (`VesselPointCondition`):** `CellCountCondition`, `WordCondition`, `ParcelAtCondition`, `CrossingCondition`, `PipeBlockedCondition`, `PipeFlowCondition`, plus Kleene `NotCondition`/`AndCondition`/`OrCondition`.
   - **All V4-expressible closed-class families:**
     - *Reference & Quantity:* `CountReading`, `OneMoreReading`, `WordReading`, `ParcelAtReading`, `SameIndividualReading`, `AnotherIndividualReading`.
     - *Boundary, Path & Static Space:* `InsideReading`, `EnterReading`, `ExitReading`, `TraverseReading`, `BetweenReading`, `BypassReading`.
     - *Episode, Tense & Aspect:* `PersistsReading`, `AlreadyReading`, `NotYetReading`, `JustOccurredReading`, `UntilReading` vs. `WhileNotReading`, `InTimeReading` (`ExactLastTickOnly` for *just in time*), `AgainReading`, `IncompleteOngoingReading`.
     - *Degree & Scale (exact integer arithmetic):* `CompareCountsReading`, `ThresholdReading` (`Enough | TooMuch | Almost | Barely`), `RatioReading` (`(long)Denominator * n <rel> (long)Numerator * cap`).
     - *Force Dynamics & Causation:* `TryReading`, `PreventReading`, `LetReading`, `MakeReading`, `DespiteReading`, `BecauseReading`, `WithInstrumentReading`, `WithoutInstrumentReading`.

2. **[`VesselReadingEvaluator.cs`](../Readings/VesselReadingEvaluator.cs)** — Sole-Judge Evaluator:
   - Every baseline and counterfactual run routes strictly through **`VesselCertify.Path`** under an optional shared **`IVesselReplayMeter`**, with session-level caching per `(overrideWorld, probeEdits, inertMachines)` so compound reading trees share one baseline replay and never mutate caller machines (`CallerUntouched` verified on every result).
   - Invalid/out-of-range lanes are filtered out of the shared `goal.Focus` projection and resolved per-reading as `Unknown(AbsentRole)` so a missing role in one branch of an `OrReading` never poisons sibling branches.

3. **[`VesselSkeletonSignature.cs`](../Readings/VesselSkeletonSignature.cs)** — Relabel-Invariant Runnable-Machine Fingerprint & Reading Projector:
   - **Static skeleton flags (`VesselSkeletonFlags`):** 12 pure graph-isomorphism flags (`BoundaryEnclosure`, `GatedBoundary`, `BypassRoute`, `OneWayLatch`, `CatalystGate`, `MultiKindFilter`, `OrderedIndividuals`, `ThresholdGauge`, `FeedbackCycle`, `OpenFormalSlot`, `WearCounter`, `CoupledSeam`), 100% invariant under `VesselBodyKey.RenumberCells`.
   - **Dynamic bounded-gap event motifs (`VesselEventMotif(Before, After)`):** Rising-edge stutter-collapsed onsets over `VesselEventKind` extracted from a single `VesselCertify.Path` trace, emitting order-preserving skip-bigrams (`1 <= lag <= maxGap`) that survive arbitrary interleaved noise while rejecting reversed-order decoys.
   - **Shared query/memory space (`VesselSkeletonFingerprint.Project` & `Matches`):** Projects any composed `VesselReading` into its required skeleton flags, expected events, and ordered motifs—matching cross-domain equivalents (e.g., dam-bypass vs. 6-cell valve-diverter) with zero English strings.

---

## 2. Verification & Test Counts

Ran `dotnet test Gojo.slnx --no-restore -v minimal` inside the worktree:

| Suite | Passed | Failed | Skipped | Notes |
|---|---:|---:|---:|---|
| `Gojo.Encoding.Core.Tests` | **375** | 0 | 0 | All 21 Core `V 4` SHA-256 locks pass unchanged |
| `Gojo.EncodingC` | **623** | 0 | 0 | Includes all 14 new M4A test facts (36 oracle compositions + 7 empirical scenarios/walls + 5 signature/hygiene gates) |
| **Total (`Gojo.slnx`)** | **998** | **0** | **0** | **0 warnings in `Vessel/`** |

New test files:
- [`VesselM4aOracleAndCompositionTests.cs`](../VesselM4aOracleAndCompositionTests.cs) (`O1` 36-case independent brute-force oracle agreement + `O2` 5-way unknown separation)
- [`VesselM4aEmpiricalScenarioTests.cs`](../VesselM4aEmpiricalScenarioTests.cs) (`S1`–`S4` native V4 pass suites + `W1`–`W3` empirical wall probes)
- [`VesselM4aSignatureAndHygieneTests.cs`](../VesselM4aSignatureAndHygieneTests.cs) (`M4aSig1`–`M4aSig4` relabel invariance, interleaved-noise/reversed-order motifs, cross-domain projection, meter/immutability + `M4aHygiene` static sole-judge/numeric/English-free gate)

---

## 3. Subtle Edge Cases Caught During Implementation

1. **Dry-bed `GateClosed` false positive in `TryReading`:** Core `VesselPressure` emits `GateClosed` before checking source stock, so a closed sluice on an empty dry canal would naively look like a blocked tendency. `FirstResistancePressureTick` now verifies pre-tick source tendency (`Cap == null || N >= pipe.Cost`) on `GateClosed`, ensuring dry-bed controls cleanly return `Unmet` for both `Try` and `Prevent`.
2. **Strict `Until` vs. weak `WhileNot`:** When `Hold` holds across the entire window but `Stop` never occurs, `UntilReading` returns `Unknown(Unobserved)` (missing required stopping boundary), whereas `WhileNotReading` returns `Met`; if `Hold` fails before `Stop`, both return `Unmet`.
3. **Overdetermination vs. irrelevant bystander in `BecauseReading`:** If removing cause `C1` leaves `Outcome == Met`, evaluating `C1` alone (with alternatives removed) and neither (`C1` + alternatives removed) cleanly separates true two-pusher overdetermination (`Unknown(Overdetermined)`) from an inert bystander (`Unmet`).
4. **Rising-edge episode counting in `AgainReading` & `Entry ≺ Exit` onset separation:** Distinguishing discrete event conditions (`CrossingCondition`) from continuous state conditions (`WordCondition`/`CellCountCondition`) prevents a steady signal held over 6 ticks from falsely counting as 2 cycles. Similarly, distinguishing traversal `Exit` (from a cell previously entered at `tIn < t`) from initial-stock departure ensures 3-hop chains emit `(Entry ≺ Exit)` cleanly instead of colliding at tick 1.
5. **Ordered-cell detour timing (`S4`):** On an ordered `F` cell with `P 0-1` (full target) listed before detour `P 0-2`, tick 1 genuinely attempts `P 0-1` (`BlockedByRoom`) and advances `_orot`, so the detour parcel departs on tick 2 and arrives on tick 3.
6. **Ordered-cell instrument withholding (`WithInstrumentReading`):** Because Core V4 refuses `fill` on ordered `F`/`L` cells (`OrderedFillRefused`), withholding an ordered catalyst constructs a cloned counterfactual with `InitialParcels`/`InitialN`/`InitialVec` cleared cleanly before certifying via `VesselCertify.Path`.

---

## 4. What the 3 Empirical Wall Probes Pin Down for Future Core `V 5`

- **W1 (Moving Tray with Nested Cups):** Proves V4 shadow-pipe carry emulations force `O(contents)` spurious descendant `VesselUnitTransfer`s and rip nested contents apart whenever destination cup room is tighter than tray room; dynamic *"every item currently in region"* also requires live occupant discovery above static `AllOfReading` lists. **V5 spec takeaway:** non-erasable mobile carrier tokens moving on ordinary pipes with atomic `ParentOf` cycle/depth checks and zero descendant unit transfers.
- **W2 (Two Readers, One Screen):** Proves bound V4 sockets unconditionally copy live updates to all readers (`Gather()` has no per-socket visibility gate), while a gated relay cell degrades an occluded observer into a **definite false zero (`Unmet`)** rather than **`AllMask` (`Unknown/Unobserved`)**. **V5 spec takeaway:** gated observation sockets `K <peer>.<lane> ?<vis-gate>` emitting `AllMask` when occluded.
- **W3 (Dough Mixer & Freezing Water Expansion):** Proves `*`-mediated emulations of `A + B -> C` and `1 -> 2` expansion cannot couple consumption and production atomically—when the output bin is full (`BlockedByRoom`) or partially tight (`RoomShort`), inputs are destroyed into `*` while zero or partial output is produced, breaking conservation. **V5 spec takeaway:** atomic local transformation / stoichiometry (`A [+ B] -> C [+ D]`) checked for joint input availability and output room before committing.
