# Core `VESSEL-5` Experimentation & Blind-Test Arena — Phase 1

**Baseline:** Commit `e35e6a26` (Core `VESSEL-5` + Milestone 4B, **1,075 / 1,075 tests green**).  
**Hard Rule:** Core `VESSEL-5` (`Gojo.Encoding/Core/Vessel/`) is **FROZEN** — do **NOT** edit any file in `Gojo.Encoding/Core/Vessel/`. All 22 Core `V 5` SHA-256 locks and all existing 1,075 tests must remain 100% green.

The user wants to put our brand-new Core `VESSEL-5` through rich, varied **experiments and blind tests**, with special focus on:
> *"A diff between a start state and a goal state and a plausible path as one of the experimental concepts, plus many different things we try — arena-style with blind tests."*

---

## Your Four Deliverables in Phase 1

### Deliverable 1 — Start-vs-Goal State-Diff → Plausible Event-Path Prototype (Working Code + Tests)
Build a clean, self-contained experimental prototype in `Gojo.EncodingC/Vessel/VesselM5ExperimentTests.cs` (and optionally a small helper file in `Gojo.EncodingC/Vessel/Readings/` — keeping all M4A hygiene gates intact: zero letters in runtime string literals, **exactly 1** `VesselCertify.Path(` call in `Readings/`, and keeping `Plan/` strictly at 6 files!).

Your **Start→Goal State-Diff** experiment should:
1. Take a **Start world** (authored `V 5` machines, optionally with a baseline run) and a **Goal state target** (desired end-tick counts/kind-vectors, carrier/parcel regions, observer socket visibility/words, and/or recipe outcomes — unselected fields = don't care).
2. Compute a structured **Start → Goal State Diff** (e.g., `StockDelta`, `RegionChange`, `VisibilityChange`, `KindTransformNeeded`) comparing the baseline/start state against the target goal state.
3. Lower the target into a `VesselPhysicalGoal` (using `VesselReadingClause` / V5 clauses), run `VesselPlanner.Plan` + `VesselCertify.Path` (non-fiat actions only, bounded budget), and return:
   - The **Start → Goal diff**,
   - **All minimal certified plausible event paths** (`VesselEventPath.FromCertificate` over `plan.MinimalClass`, showing when **multiple distinct plausible stories** bridge the same Start and Goal!),
   - Or an **honest barrier / impossibility diagnosis** (identifying the exact physical pressure/refusal — e.g. `RoomShort`, `HoldInMotion`, `CarrierErasureHeld`, `ViewOccluded`, `InputShort` — when no legal path exists).
4. Prove it works on **at least 5 diverse experiments**, including:
   - **Multi-path abduction:** Two genuinely distinct plausible event paths bridging the *same* Start and Goal (e.g., two different physical routes or two different ways to achieve visibility/transformation).
   - **20-phrase breakthroughs built as runnable Core `V 5` machines** from `Gojo.EncodingC/Vessel/NextRound/m3b_coverage20_summary.md` — such as *"Mix red and blue paint until it turns purple"* (`#6`), *"Hide the spare key under the doormat so he wouldn't see it"* (`#7`), *"The pipe froze overnight and burst"* (`#8`), *"Recognized his voice even though the room was pitch dark"* (`#17` — visual socket occluded, audio socket open!), or *"Walked around the puddle so his shoes wouldn't get wet"* (`#19`).
   - **Honest impossibility:** A Start→Goal pair blocked by conservation, cycle safety (`HoldInMotion`/self-containment), or `Live` view-gate honesty where no legal path is fabricated.

### Deliverable 2 — Cross-Domain Structural Memory Lookup Experiment (Working Code + Tests)
Using `VesselSkeleton.Extract` and `VesselSkeleton.Project` (and/or diff-to-signature projection):
- Build a mini-library of **10+ diverse runnable Core `V 5` machines** spanning different domains (dam/bypass, freezer jar, paint/dough mixer, curtain observer, Sally–Anne, moving tray, voice-in-the-dark dual channel, puddle detour, atomic trade, reusable key/knife).
- Run structural fingerprint queries (strictly English-free, cell-renumbering-invariant!) and measure:
  - **Cross-domain analogue hits** (e.g., does a paint mixer match a dough mixer? does a hidden key match a curtained counter? does a bursting frozen pipe match a cracking freezer jar?),
  - **Negative rejection / precision** (do unrelated machines stay cleanly separated?),
  - Concrete findings on what `VesselSkeletonSignature` distinguishes well vs. where coarse collisions still happen (informing future structural memory lookup!).

### Deliverable 3 — Blind Challenge Pack (4 Fresh Unseen Core `V 5` Puzzles!)
Author **4 completely fresh, unseen Core `V 5` puzzles** (verified to parse and run cleanly on Core `V 5`!) in TWO separate markdown files:
1. **Public Blind Packet (NO answers, NO hints, NO English identifiers inside the V5 programs!):**
   `Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_pack_<your_model>.md`
   Containing 4 puzzles (`<MODEL>-1` through `<MODEL>-4`):
   - **Puzzle 1 (Start→Goal Plausible Path, 1–2 steps):** Exact anonymized `V 5` start program + explicit horizon `T` + exact target goal state (cell counts/kinds, regions, and/or socket words at tick `T`) + regime (`Live`).
   - **Puzzle 2 (Multi-Step or Multi-Path Start→Goal):** Exact anonymized `V 5` start program + horizon `T` + target goal state where either a naive shortcut stalls on physical pressure (requiring 2+ coordinated steps) OR 2+ distinct plausible paths exist.
   - **Puzzle 3 (Blind Mechanism Decode):** An anonymized `V 5` program combining at least two V5 primitives (zero English comments/labels), plus a timed actuation schedule; the blind decoder must run it, extract its fingerprint & event path, and infer what physical/epistemic scenario it models!
   - **Puzzle 4 (Honest-Impossibility / Physical Trap):** An anonymized `V 5` start program + horizon `T` + target goal state in `Live` regime that *looks* plausible superficially but is **physically impossible** without cheating (e.g., blocked by conservation, `HoldInMotion`, `CarrierErasureHeld`, `RoomShort`, or `ViewOccluded` with no legal screen actuator).
2. **Private Ground-Truth Key (kept separate for Phase 2 grading!):**
   `Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_key_<your_model>.md`
   Containing the intended English story, expected Start→Goal diff, exact verified minimal path(s) or exact impossibility reason (verified by running `VesselPlanner.Plan` / `VesselCertify.Path`!), and expected `VesselSkeletonSignature` flags/motifs for all 4 puzzles.

### Deliverable 4 — Re-Score the Original 20 English Phrases on Core `V 5`
Read `Gojo.EncodingC/Vessel/NextRound/m3b_coverage20_summary.md` and include in your Phase 1 report (`Gojo.EncodingC/Vessel/NextRound/m5_exp_p1_<your_model>.md`):
- A concise table re-scoring all **20 clauses** (`E` / `P` / `O`) on **Core `V 5`** vs. M3b, highlighting every clause that moved up and why, plus what genuine gaps remain after `V 5`.
- Summary of your State-Diff → Event-Path experiments, your Cross-Domain Fingerprint Lookup precision/recall findings, and exact `dotnet test` results.

---

## Verification Before Finishing Phase 1

Run:
```bash
dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal && dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal
```
Ensure **0 failures, 0 skipped, 0 warnings in `Vessel/`, Core `V 5` 100% untouched** (`git diff -- Gojo.Encoding` empty!).
