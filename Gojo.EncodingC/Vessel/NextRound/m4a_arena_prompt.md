# Milestone 4A Arena Implementation Brief — Compositional Reading Algebra, Skeleton Signatures & 7-Scenario Empirical Suite (on Frozen Core `V 4`)

**Baseline:** Commit `98342eb5` (Core `VESSEL-4` 21-file SHA-256 locked, unified `Plan/` & `Nouns/`, 984/984 tests passing).

> **CRITICAL WORKTREE ISOLATION RULE:**
> Work **STRICTLY inside your own arena worktree directory** (`pwd`). Do **NOT** read or modify `/home/robin/Work/Gojo/...` directly! Every file you create or edit must be inside your own worktree.

---

## Mission

Build **Milestone 4A** strictly **above frozen Core `VESSEL-4`**:
1. A clean, extensible, lens-free **Compositional Reading Algebra** (`Gojo.EncodingC/Vessel/Readings/`) covering all closed-class "little word" structural readings natively expressible on Core `V 4`—with honest three-valued logic (`Met / Unmet / Unknown`) and strict separation of unknowns.
2. A **Runnable-Machine Skeleton Fingerprint** extractor & reading-to-signature projector (English-free, relabel-invariant) that stamps any machine + baseline trace with its coarse structural skeleton bits and bounded-gap ordered event motifs, preparing the exact key layer for future structural memory lookup.
3. An **independent brute-force reference oracle**, **≥ 30 compositional tests**, and the **7 Empirical Scenarios** (4 native `V 4` pass suites + 3 reproducible empirical wall probes pinning down the exact `V 4` boundaries for future Core `V 5`).

---

## Hard Constraints & Anti-Cheat Gates

1. **Core `VESSEL-4` is 100% FROZEN:** Do **NOT** touch any file in `Gojo.Encoding/Core/Vessel/`. All 21 Core `V 4` SHA-256 locks must pass unchanged.
2. **Sole-Judge Boundary:** Every simulation/evaluation in `Gojo.EncodingC/Vessel/Readings/` MUST route strictly through **`VesselCertify.Path`** (or `VesselHarness.Evaluate` / `VesselPlanner.Plan`, which route through `VesselCertify.Path`) under an optional **`IVesselReplayMeter`**.
   - **FORBIDDEN inside `Readings/`:** direct calls to `VesselWorld`, `VesselProject.Record`, `VesselPressureRead.Record`, `VesselRecorder`, `VesselOutcomeTable`, `VesselExpectation.CheckPassivity`.
3. **Zero Floats / Math:** Zero `float`, `double`, `decimal`, or `System.Math` anywhere in `Readings/`. (Even `Half` / ratios use exact integer multiplication like `2 * n == cap`!)
4. **Zero English Runtime Logic:** Zero English domain literals or English spelling lookup tables inside `Readings/` runtime source files. Readings are typed structural records; English glosses belong strictly in test files and comments.
5. **Zero Refusal-String Parsing / Zero `.Lens` or `.Assumption` Reads.**
6. **Caller Untouched:** No reading evaluation or signature extraction may mutate caller `VesselMachine` instances or live states.
7. **Zero Compiler Warnings in `Vessel/`** and **100% passing `dotnet test Gojo.slnx --no-restore`**.

---

## Deliverable 1 — Compositional Reading Algebra (`Gojo.EncodingC/Vessel/Readings/`)

Design cleanly (bring your best independent abstractions!). At minimum, support:

### Three-Valued Verdict & Honest Unknown Separation
- Verdict: `Met`, `Unmet`, `Unknown`
- Explicit unknown cause enum keeping all unknowns strictly distinct:
  - `None`, `OpenSlot` (`C ?` / `K ?`), `Unobserved` (unread / out-of-horizon / missing required stopping boundary), `Overdetermined` (e.g. two independent sufficient causes on `Because`), `BudgetExhausted` (meter limit hit), `Refused`, `AbsentRole`.
- **Kleene 3-valued boolean combinators:** `And`, `Or`, `Not` (`Not(Unknown) == Unknown` — NEVER collapses `Unknown` to `Met`!).

### Native Structural Readings Across All V4-Expressible Families
1. **Reference & Quantity:**
   - Pooled count bounds (`none`, `some`, `all`-full/drained, `one more` relative to baseline)
   - Tracked individual residence (`the` parcel `id` at cell), `SameIndividual`, `AnotherIndividual` (distinct positive ID of same kind)
   - Finite-set universal quantifier `AllOf` over an explicit observed set (must return `Unknown` if any member is open/unobserved!)
2. **Boundary, Path & Static Space:**
   - `Inside`, `Enter` (`into`), `Exit` (`out of`), `Traverse` (`through`: entered then exited in order)
   - `Bypass` (`around`: tracked individual reached destination while avoiding a designated avoided middle cell)
   - `Between` (intermediate cell on route)
3. **Episode, Tense & Aspect (relative to an explicit reference tick/window):**
   - `Persists` (`still` / `keeps`), `Already` (occurred before reference tick), `NotYet` (absent through reference tick), `JustOccurred` (transition on `[ref - 1, ref]`)
   - `Until` (state holds up to an **actually observed** stopping event — must NOT return `Met` if the stopping event never occurs!) vs. `WhileNot` (holds while stopping event hasn't happened, even if it never happens)
   - `InTime` (crossed before closing boundary) & `JustInTime` (crossed on the exact last tick before closing boundary)
   - `Again` (≥ 2 **distinct** crossing/transition occurrences, NOT 2 ticks of one ongoing state!)
   - `IncompleteOngoing` (`was crossing`: entered intermediate stage from start without yet reaching destination — remains `Met` even if blocked before finishing!)
4. **Degree & Scale (pure integer!):**
   - `CompareCounts` (`more`, `less`, `equal`/`as...as`), `Threshold` (`enough`, `too much` with overflow/break check, `almost` within integer margin `m` below mark, `barely` within integer margin `m` at/above mark), `Ratio` (e.g. `half`: `2 * n == cap`)
5. **Force Dynamics & Causation (via metered counterfactual evaluations through `VesselCertify.Path`):**
   - `Try` / `Against` (witnessed blocked pressure offer with zero accepted flow on the blocked pipe)
   - `Prevent` (with barrier: tendency blocked; removing barrier: flow occurs; **AND** dry-bed control with zero upstream supply must NOT certify `Prevent`!)
   - `Let` vs. `Make` (`Let`: intervention opens/removes a barrier and patient's own upstream pressure drives flow; `Make`: intervention actively supplies or pumps material; must cleanly distinguish the two!)
   - `Despite` (outcome achieved while active resistance/opposition is present, AND removing resistance yields equal-or-earlier/greater progress!)
   - `Because` (counterfactual necessity/sufficiency: removing cause prevents outcome; when two independent causes are both sufficient [overdetermination], MUST return `Unknown (Overdetermined)`!)
   - `WithInstrument` / `WithoutInstrument` (non-consumed catalyst cell enables transfer while its own stock stays strictly conserved; removing catalyst halts transfer; supports wear-out gating after *N* uses)

---

## Deliverable 2 — Runnable-Machine Skeleton Fingerprint (`VesselSkeletonSignature`)

Extract a compact, deterministic, **English-free, relabel-invariant** structural signature from any runnable machine (and optional baseline trace through `VesselCertify.Path`):
- **Static skeleton flags** (bitmask / enum set): e.g. `BoundaryEnclosure`, `BypassRoute`, `OneWayLatch`, `CatalystGate`, `MultiKindFilter`, `OrderedIndividuals`, `ThresholdGauge`, `FeedbackCycle`.
- **Single-trace ordered bounded-gap event motifs `(A ≺ B within lag w)`** over stutter-collapsed observable events (e.g., `TendencyBlocked ≺ FlowAccepted`, `ThresholdCrossed ≺ GateClosed`, `Entry ≺ Exit`, `OfferRejected ≺ BypassDelivered`) — must survive unrelated interleaved noise while distinguishing reversed order (`B ≺ A`).
- **Reading-to-Signature projection:** Every composed reading can project its required coarse skeleton flags + motif hints (demonstrating how a reading query and a runnable machine share one signature space for future retrieval).
- **Relabel invariance:** Renumbering cells via `VesselBodyKey.RenumberCells` must yield the **exact same** `VesselSkeletonSignature`!

---

## Deliverable 3 — Independent Reference Oracle, ≥ 30 Compositions & 7 Empirical Scenarios

Write clean xUnit test suites (`Gojo.EncodingC/Vessel/VesselM4a*Tests.cs`) covering:

1. **Independent Reference Oracle & Compositional Suite (≥ 30 compositions):**
   - Implement a simple, independent brute-force trace oracle in tests (reading raw certificate snapshots/transfers directly, sharing ZERO evaluator logic with `Readings/`).
   - Verify ≥ 30 compositions agree 100% between the Reading Algebra and the brute-force oracle across `Met`, `Unmet`, and `Unknown` (including 3-valued `Not`/`And`/`Or`, open-slot honesty, zero vs. open vs. budget-exhausted separation).
2. **4 Native V4 Pass Scenarios:**
   - **S1 — Dam & Bypass:** *prevent*, *let* vs. *make*, *try/against*, *despite*, dry-bed negative control (must NOT certify `Prevent`), and two-pushers overdetermination (must return `Unknown (Overdetermined)` for `Because`).
   - **S2 — Train Door / Bucket Deadline:** *not yet*, *almost*, *barely*, *enough*, *too much*, *just in time*, *until* (fails/unknown when closing event is missing!) vs. *while not*, *still*, *again* — with ±1 tick boundary shift tests!
   - **S3 — Reusable Key / Knife Catalyst:** instrumental *with* / *without* (tool stock conserved!), reading a signal twice ≠ 2 cycles, plus wear-out stopping action after 3 uses.
   - **S4 — Crossing the Street & Detour:** *was crossing* (incomplete ongoing action stays `Met` even when blocked mid-street and never finishes!) + bypassing *around* a blocked *between* cell with exact parcel ID preserved.
3. **3 Empirical Wall Probes (Reproducible Witness Tests on Frozen Core `V 4`):**
   - **W1 — Moving Tray with Nested Cups:** Construct the best-effort V4 emulation of moving a tray holding cups and prove it violates the ride-along invariant (spurious descendant `VesselUnitTransfer`s / O(contents) crossings) and cannot evaluate dynamic *"every cup currently in the room"* without a fixed list.
   - **W2 — Two Readers, One Screen:** Construct two observers bound to the same target lane with an intervening barrier cell and prove V4 cannot selectively blind only Alice (`Unread`, distinct from `0` and producer `AllMask`) while Bob continues reading live updates.
   - **W3 — Dough Mixer / Freezing Water Expands:** Construct best-effort V4 emulations of `flour + water -> dough` and `1 water -> 2 ice` via exterior `*` and prove that filling the output or withholding one input causes half-completed conversion / conservation loss.
4. **Skeleton Signature & Hygiene Suite:**
   - Relabel invariance of `VesselSkeletonSignature` under cell permutation.
   - Interleaved noise tolerance + reversed-order discrimination on bounded-gap event motifs.
   - Reading-to-signature match across two differently wired domains sharing the same structural skeleton (e.g., dam-bypass vs. valve-diverter) with zero English strings!
   - Static hygiene test locking `Readings/` (sole-judge gate, zero floats/Math, zero English domain literals, zero refusal-string parsing, zero `.Lens`/`.Assumption`, caller-untouched, `IVesselReplayMeter` enforcement).

---

## Report & Verification

When finished:
1. Run `dotnet test Gojo.slnx --no-restore -v minimal` inside your worktree and verify **0 failures, 0 skipped, 0 warnings in `Vessel/`**.
2. Write a concise summary report to `Gojo.EncodingC/Vessel/NextRound/m4a_report_<yourname>.md` (inside your worktree) documenting:
   - Your architecture & key design choices in `Readings/`
   - Exact test counts and verification output
   - Subtle edge cases you caught (especially in force dynamics, `Until` vs `WhileNot`, 3-valued negation, or wall probes)
   - What the 3 empirical wall probes specifically teach us for future V5.
