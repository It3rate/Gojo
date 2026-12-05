# Milestone 4B Findings — Core `VESSEL-5`, Native Wall Passes, and Start-to-End Event-Path Synthesis

**Baseline:** Commit `8e7fc892` (Core `VESSEL-4` + Milestone 4A, 1,030/1,030 tests green).  
**Final Verification:** **1,075 / 1,075 tests passing** (`402 / 402` in `Gojo.Encoding.Core.Tests` + `673 / 673` in `Gojo.EncodingC`, **+45 new Core V5, scenario, start-to-end event-path, and audit-regression tests**, **0 failures**, **0 skipped**, **0 warnings** in Core & `Vessel/`). Both **22-file Core `VESSEL-5` SHA-256 locks** are green, and every historical gate (`VesselM4aWallProbeTests` `W1`–`W3`, M1 6-file `Plan/` gate, M4A `H1`–`H3` zero-letter-literal & single-judge gates) remains completely untouched.

---

## 1. Plain-Language Summary: What Milestone 4B Delivered

Milestone 4B promoted all three empirically proven Core `V 4` walls into **Core `VESSEL-5` (`V 5`)** cleanly in one cohesive, integer-only, backwards-compatible engine — so every existing `V 2` / `V 3` / `V 4` machine still runs byte-for-byte identically while unlocking moving containers, selective occlusion, atomic local recipes, and certified start-to-end event-path discovery:

1. **Moving Containers / Ride-Along Holds (`W1` → `W1n` Native Pass)**
   - Any compartment ("hold") can now ride on a tracked carrier item (`C ... ^<id>`). Moving a tray or box moves the carrier **once** (1 unit transfer, 0 descendant crossings), carrying nested items (*cup on tray inside box*) automatically.
   - Built-in safety: a "hold-at-rest" rule prevents any cycle (including simultaneous two-box swaps), nesting depth is bounded accounting for full subtree height, and occupied containers cannot be dumped into identity-erasing bins or trash chutes.
   - A relabel-invariant membership gauge (`L in <cell> <region>`) checks transitive containment cleanly across two-way corridors and room loops.

2. **Per-Observer View Gates / Selective Occlusion (`W2` → `W2n` Native Pass)**
   - Any observer socket (`K <peer>.<lane> ?gate...`) can be gated by world-driven conditions (such as whether a physical curtain is raised).
   - When the curtain is up — or if the curtain's own state is unknown — that single observer gets **unobserved** (`AllMask`) tagged with an unbounded **Occluded** status and structured telemetry witness, **never** a false zero and **never** affecting the producer or other observers.
   - Readings distinguish **Occluded** ("the curtain hid it") from **Unobserved** ("past horizon / nobody knew") and **OpenSlot** ("wire unplugged").
   - **Sally–Anne false belief works structurally:** while Sally's view is occluded behind the curtain, her own explicit memory cell (updated by pipes gated on what she sees) naturally stays frozen on the old basket while Bob sees the marble move to the box.

3. **Atomic Local Recipes (`W3` → `W3n` Native Pass)**
   - Owned finite Bag cells support atomic, integer-stoichiometry transformations (`R <in> -> <out> [width] [?gates]`, recruitable spares `R~ ... [^triggers]`, and durable cut recipes `R!`) executing right after pipe transport (`Pipes → Recipes`) under a phase-start stock & net-room budget and a fair per-machine rotor.
   - *Dough mixer:* `flour + water -> dough` never half-completes when water is withheld or a rival bird steals the last flour (cleanly witnessing `InputShort` vs. `InputContested`).
   - *Freezing water expands:* `1 water -> 2 ice` checks net expansion room (`+1`) inside a sealed jar; when the jar is full, `Z` witnesses exact payable room-blocked expansion pressure (never firing on a dry jar), letting downstream structure crack the jar *because* freezing was held by room.

4. **Two Shared Core Cleanups + Upgraded Fingerprints**
   - **Sparse `PreTickSnapshots`:** Captured lazily only on ticks where timed edits actually ran, giving `Readings/` exact post-edit pre-tick stock (including reversible `Use` pipes) with zero overhead on normal runs.
   - **Structural `VesselEditEffect` classification:** Computed directly from parsed edit plans inside Core (with a 46-case verbatim parity test against legacy `IsFiatAction`), eliminating verb-string parsing across `VesselCertify` and `VesselSkeletons`.
   - **Upgraded `VesselSkeletonSignature`:** Adds 3 static flags (`RideAlongCarrier`, `ViewGate`, `LocalRecipe`) and 3 event kinds (`Carried`, `Occluded`, `Transformed` → 11 total → native integer `UInt128` motif bitset) with cross-machine hold connectivity.

5. **Start-to-End Two-State Event-Path Synthesis (`VesselM4bEventPathTests.cs`)**
   - Reusing the existing bounded planner + sole-judge certifier (`VesselPlanner.Plan` + `VesselCertify.Path`) with three thin hooks — `VesselReadingClause` (supporting both factual and deduplicated multi-intervention readings inside one certificate), V5 pressure anchors (`CarrierNotInRegion`, `ViewOccluded`, `RecipeBlocked`), and `VesselEventPath.FromCertificate` — Gojo now automatically discovers certified non-fiat event paths from authored starts to target end readings:
     - **P1 (Carry-to-freezer):** Discovers `recruit` on the carry pipe → `Action ≺ Carried ≺ Transformed` (water freezes into ice after arrival).
     - **P2 (Lower-the-screen & Raise-the-screen, including across a bound proxy):** In `Live` regime, physically moves the curtain so Alice sees (or stops seeing) the signal — never cheating by editing Alice's socket directly.
     - **P3 (Drain-before-freezing):** On a full 3/3 jar outside the freezer, certifies that the cheaper 1-step direct carry stalls on `RoomShort` expansion pressure, and discovers the valid **2-step `drain → carry → freeze`** event path!

---

## 2. Three-Model Arena Competition & Two-Round Adversarial Audit Trail

| Stage | Outcome | Artifacts |
|---|---|---|
| **2-Round Joint Design** | Strong 3–0 convergence on parcel-backed holds (`^id`), hold-at-rest cycle guard, `L in` membership, blank-only gated sockets (`K`), owned-Bag atomic recipes (`Pipes → Recipes`), sparse `PreTickSnapshots`, `VesselEditEffect`, and Start→End event-path proofs. User approved all 3 scope defaults. | `m4b_design_r1_*.md`, `m4b_design_r2_*.md`, `m4b_design_synthesis.md` |
| **Independent Arena Build** | All 3 models built green with 0 Vessel warnings and updated 22-file Core V5 locks (`claude`: 397 Core + 670 EncodingC = 8,012 full solution; `codex`: 386 + 663 = 7,994 full solution; `agy`: 380 + 665). | `m4b_report_{codex,claude,agy}.md` |
| **Round 1 Cross-Check** | **2–1 vote for `claude`** as synthesis base (most accurate Core pressure/conservation semantics, strongest 37-test suite, untouched 6-file `Plan/` gate) + caught a shared P0 crash (`spare R` on 0-pipe machines in all 3 models!) and 11 concrete cherry-picks from `codex` and `agy` (unbounded `HashSet<int> KOccluded`, `R!` / `R~ ... +` round-tripping, `VesselCollapse` V5 veto, two-pass cross-part `StitchWithRebase`, `VesselBodyKey` V5 renumbering & canonicalization, lazy `PreTickSnapshots`, multi-intervention `VesselReadingClause`, `WorkCapped` continuation, `Holds` motif edges). | `m4b_crosscheck_{codex,claude,agy}.md` |
| **Round 2 Final Audit** | All 3 peers audited the synthesized build and caught **6 final subtle bugs**: (1) `int` overflow in duplicate recipe-term aggregation before the `long` work-cap check, (2) `prev.KOccluded` reference aliasing across `TickGeneral` → `Gather`, (3) `VesselBodyKey.SerializeV4Machine` `NullReferenceException` on `L in` marks + 4-state recipe lifecycle token, (4) refused counterfactual reading arms poisoning `anyHardRefusal` in `VesselCertify`, (5) reversed edit order / missing `InertMachines` cuts in multi-intervention arm merge, and (6) `G`/`K` relay traversal in `VesselBinder.GaugeCells` + truly immutable `EmptyPreTick`. | `m4b_final_audit_{codex,claude,agy}.md` |
| **Final Fix & Lock** | All 6 final-audit bugs fixed, locked with dedicated regression tests (`V5_23`–`V5_27`, `CrossCheck_*`, `FinalAudit_*`), and both 22-file Core `V 5` SHA-256 locks regenerated. **1,075 / 1,075 green, 0 Vessel warnings.** | `VesselV5CoreTests.cs`, `VesselM4bScenarioTests.cs`, `VesselM4bEventPathTests.cs` |

---

## 3. Core `VESSEL-5` Files & New Test Suites

- **Core `VESSEL-5` (`Gojo.Encoding/Core/Vessel/` — 22 files SHA-256 locked):**
  - New: `VesselV5Types.cs`
  - Updated: `VesselV4Types.cs`, `VesselModel.cs`, `VesselText.cs`, `VesselRuntime.cs`, `VesselRuntimeV4.cs`, `VesselEdits.cs`, `VesselPressure.cs`, `VesselStitch.cs`, `VesselCollapse.cs`
- **Readings, Nouns & Plan (`Gojo.EncodingC/Vessel/`):**
  - `Readings/VesselV5Readings.cs` (new) + `VesselReadingTruth.cs`, `VesselCaseObservation.cs`, `VesselTickPredicate.cs`, `VesselReadings.cs`, `VesselSkeletonSignature.cs`
  - `Nouns/VesselBodyKey.cs`
  - `Plan/VesselGoal.cs`, `VesselCertify.cs`, `VesselSkeletons.cs`, `VesselBinder.cs` (6-file `Plan/` layout preserved)
- **New Test Suites:**
  - `Tests/Gojo.Encoding.Core.Tests/VesselV5CoreTests.cs` (**27** Core V5 facts)
  - `Gojo.EncodingC/Vessel/VesselM4bScenarioTests.cs` (**9** native wall-pass & cross-primitive scenario facts)
  - `Gojo.EncodingC/Vessel/VesselM4bEventPathTests.cs` (**9** start-to-end event-path synthesis, fiat parity, pre-tick, body-key, and audit-regression facts)
