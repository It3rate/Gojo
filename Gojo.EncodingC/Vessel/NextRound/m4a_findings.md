# Milestone 4A Findings — Compositional Little-Word Readings, Skeleton Fingerprints, and Empirical Core V4 Walls

**Baseline:** Frozen Core `VESSEL-4` (`98342eb5`, 0 lines changed in `Gojo.Encoding/`).  
**Final Verification:** **1,030 / 1,030 tests passing** (`375 / 375` in `Gojo.Encoding.Core.Tests` + `655 / 655` in `Gojo.EncodingC`, including **46** dedicated M4A test facts / **52** brute-force oracle checks), **0 failures**, **0 skipped**, **0 warnings in `Vessel/`**.

---

## 1. Plain-Language Summary: What M4A Built

Milestone 4A tested how much of everyday closed-class English ("little words" like *in, out, through, around, between, a/the/another/some, already, still, not yet, just, until, while, in time, just in time, almost, enough, too much, try, keep from, let, make, despite, because, with/without*) already works directly on frozen Core `VESSEL-4` — **without** touching Core and **without** hardcoding English strings or shortcuts.

It delivered three clean pieces strictly above Core `V 4` (`Gojo.EncodingC/Vessel/Readings/`):

1. **Compositional Reading Algebra (Three-Valued: Met / Unmet / Unknown)**
   - Every reading asks a concrete physical question about one or more certified machine runs and returns **Met**, **Unmet**, or **Unknown** with an explicit, honest cause (**OpenSlot** when a plug/wire is left open, **Unobserved** when a horizon ends or an unread gauge hides the answer, **Overdetermined** when two causes both suffice for *"because"*, **BudgetExhausted** when a replay meter runs out, **Refused**, or **AbsentRole**).
   - Readings compose cleanly (*and*, *or*, *not*, *then*) under Strong Kleene three-valued logic, so an unknown piece never silently turns into a false "no" or hides a definite contradiction.
   - Covers all 5 families natively expressible on Core `V 4`:
     - **Reference & Quantity:** *a/some* (any unit), *the* (tracked individual), *same / different / another / one more*.
     - **Static Space & Path:** *in / out / empty / full*, *into / out of / through / across / around / between*.
     - **Tense, Aspect & Episodes:** *was / is / will be*, *still / already / not yet / just happened / again*, *until* vs. *while not*, *in time / just in time* (both fixed deadline and dynamic trace boundary), and *was crossing* (imperfective ongoing action that does not require completion).
     - **Degree & Scale:** *almost / barely / enough / too much*, integer proportions (*half / more than / at least N/D* — zero floats), and *more / less than before*.
     - **Force Dynamics & Causation:** *try / blocked push* (distinguishing real stocked pressure from a dry bed), *prevent / keep from*, *let* vs. *make* (whether the patient's own pressure was already pushing along the delivering chain), *despite* (active opposition that does not stop the result), *because* (counterfactual necessity + explicit overdetermination), and *with / without* a non-consumed catalyst (like a key or knife).

2. **Runnable-Machine Skeleton Fingerprints (Future Lookup Keys)**
   - Extracts an English-free, cell-renumbering-invariant structural fingerprint from any runnable machine:
     - **Static skeleton flags** (enclosure, one-way latch, bypass route, threshold gauge, catalyst gate, feedback cycle, tracked individuals, multi-kind filter, recruitable spare, open slot, etc.).
     - **Ordered bounded-gap event motifs** (*A happened shortly before B*, scoped to connected machine components so unrelated background machines add zero noise).
     - **Reading-to-signature projection**, proving that two completely different domains (for example, a *dam with an overflow channel* vs. a *tracked-parcel valve diverter*) automatically match the same structural signature key without sharing a single word or cell layout.

3. **Empirical Verification & Hard Boundaries**
   - **52-composition independent reference oracle** verifying both exact three-valued truth AND exact unknown causes.
   - **4 end-to-end scenario suites** (`S1` Dam & Bypass, `S2` Train Door / Bucket Deadline, `S3` Reusable Key / Knife Catalyst, `S4` Crossing the Street & Detour).
   - **3 reproducible wall probes (`W1`–`W3`)** empirically pinning down the exact 3 irreducible limits of Core `V 4`.
   - **Strict hygiene locks**: Core `V 4` 100% untouched, exactly **1** `VesselCertify.Path(` call across all of `Readings/` (sole-judge boundary), optional replay meter honored everywhere, zero floats / `System.Math`, zero letters in runtime string literals, zero refusal/edit string parsing, and caller machines strictly untouched.

---

## 2. Three-Model Arena Convergence & Audit Trail

All three arena models (**Codex**, **Claude**, **Agy**) built independent M4A implementations in isolated worktrees on `98342eb5`, then ran two full adversarial audit passes:

| Stage | Outcome | Artifacts |
|---|---|---|
| **Independent Build** | All 3 built green, 0 Vessel warnings, 0 Core diffs (`codex`: 5 files / 62 tests, `claude`: 9 files / 34 tests + 52 oracle cases, `agy`: 3 files / 14 facts) | `m4a_report_{codex,claude,agy}.md` |
| **Round 1 Cross-Check** | **Unanimous 3–0 vote** selecting **Claude's 9-file modular architecture** as synthesis base, plus 8 specific bug fixes & cherry-picks from Codex, Agy, and Claude | `m4a_crosscheck_{codex,claude,agy}.md` |
| **Synthesis + 8 Patches** | Applied all 8 cross-check patches (vacuous anchor, live post-edit pipe replay via `VesselEdits.TryApply`, proxy kind-map & `CollapseToBulk` handling, proxy arrival/departure resolution, `Until`/`WhileNot` unknown-stop prefix guard, dynamic `InTimeByBoundary`, `Ratio` zero-denominator guard, time-respecting `Enablement` chain, connected-component motif scoping, tightened zero-letter literal & single-judge hygiene gates, Agy's gated-relay `W2b` probe, and `CrossCheck01`–`07` tests). Green at **1,025/1,025**. | `VesselM4aAuditRegressionTests.cs` |
| **Round 2 Final Audit** | All 3 peers audited the synthesized codebase and caught **6 subtle, real edge-case bugs**: (1) timed stock edits at `@t` reading stale `Snap(t-1)` in tendency checks (caught independently by all 3 models!), (2) `InTimeByBoundary` ignoring `Start` + `JustInTime` Strong Kleene + `WhileNot` future `Start`, (3) tick-0 open-slot/absent-role & unbound parcel ID collapse, (4) `Onsets` out-of-bounds crash on timed `cell` appends, (5) `Project(OccursIn)` rejecting consecutive-tick pulses like `Bucket`/`Knife` & `Min: 0`, (6) `Enablement` allowing impossible same-tick upstream hops & `Prevent(HeldAt: null)` ignoring beyond-horizon ticks + probed topology component scoping. | `m4a_final_audit_{codex,claude,agy}.md` |
| **Final Fix & Lock** | All 6 final-audit bugs fixed cleanly and permanently locked with `FinalAudit08`–`12`. **1,030 / 1,030 green, 0 Vessel warnings, 0 Core diffs.** | `VesselM4aAuditRegressionTests.cs` |

---

## 3. The Three Proven Core V4 Walls (Contract for Future M4B / Core V5)

The 7-family brainstorm predicted exactly 3 irreducible structural gaps in Core `V 4`. M4A's wall probe suite (`VesselM4aWallProbeTests.cs`) now proves all three as concrete, failing-by-construction empirical witnesses:

1. **Wall 1 — Moving Containers / Ride-Along Carriers (`W1a`–`W1b`: Moving Tray with Cups)**
   - Moving a tray carrying two cups into the kitchen in Core `V 4` either leaves the cups behind (when only the tray moves) or requires explicitly wiring one extra transfer per nested item — scaling linearly (`O(N)`) with contents rather than moving a container and its contents as a single ride-along unit.
   - **What this unlocks next:** Moving *in* and moving *on* (*putting a cup in a box and carrying the box to the kitchen moves the cup automatically*).

2. **Wall 2 — Per-Observer View Gates / Selective Occlusion (`W2a`–`W2b`: Two Readers, One Screen)**
   - When Alice and Bob both watch the same counter and a screen rises only in front of Alice, Core `V 4` has no world-driven way to blind Alice while leaving Bob seeing:
     - Blinding the source gauge blinds **both** Alice and Bob.
     - Copying through a gated relay turns Alice's occlusion into a **definite false zero** ("I see 0 items") rather than **unobserved** ("my view is blocked").
     - The only way to blind Alice alone is an external host edit unplugging her socket, which ignores the screen completely.
   - **What this unlocks next:** *Behind*, *hidden from*, selective sightlines, and later theory-of-mind foundations (*she doesn't see him anymore* without confusing "unseen" with "gone").

3. **Wall 3 — Atomic Local Change of Kind / Recipe (`W3a`–`W3b`: Dough Mixer & Freezing Water Expands)**
   - Emulating `flour + water -> dough` with three separate gated pipes to/from exterior sinks/sources **half-completes** whenever an input is withheld or raced mid-run (producing dough out of flour alone with zero water, or consuming inputs with zero dough).
   - Emulating `1 water -> 2 ice` (freezing water expands and bursts a tight jar) requires an exterior source to fabricate the extra volume, breaking local conservation of the transformation.
   - **What this unlocks next:** Physical phase/material changes (*freezing, melting, mixing, cooking, breaking*) and non-1:1 recipes as clean atomic local rules.

---

## 4. Files Produced in M4A

- **Readings Library (`Gojo.EncodingC/Vessel/Readings/`):**
  - `VesselReadingResult.cs`, `VesselCaseObservation.cs`, `VesselTickPredicate.cs`, `VesselReading.cs`, `VesselEpisodeReadings.cs`, `VesselDegreeReadings.cs`, `VesselForceReadings.cs`, `VesselReadings.cs`, `VesselSkeletonSignature.cs`
- **Test Suites (`Gojo.EncodingC/Vessel/`):**
  - `VesselM4aReadingAlgebraTests.cs` (52-case reference oracle + algebra laws + caller-untouched + replay meter)
  - `VesselM4aScenarioTests.cs` (`S1` Dam & Bypass, `S2` Train Door / Bucket Deadline, `S3` Reusable Key / Knife Catalyst, `S4` Crossing the Street & Detour)
  - `VesselM4aWallProbeTests.cs` (`W1`–`W3` empirical Core V4 wall proofs)
  - `VesselM4aSignatureHygieneTests.cs` (relabel invariance, cross-domain signature matching, zero-letter runtime literal & single-judge static hygiene gates)
  - `VesselM4aAuditRegressionTests.cs` (`CrossCheck01`–`07` + `FinalAudit08`–`12` locking every peer-audit finding)
