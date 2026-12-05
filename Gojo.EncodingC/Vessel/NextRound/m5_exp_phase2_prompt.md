# Core `VESSEL-5` Experimentation & Blind-Test Arena — Phase 2 (True Blind Evaluation)

You have been given the **8 completely unseen Core `V 5` blind puzzles** authored by the OTHER TWO arena peers (no keys, no hints!):
- Located in `Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_pack_<peer1>.md` and `m5_exp_blind_pack_<peer2>.md`.

**Hard Rules:**
- Core `VESSEL-5` (`Gojo.Encoding/Core/Vessel/`) remains **100% FROZEN** (do not touch it).
- Actually **EXECUTE** every puzzle on Core `VESSEL-5` using your Start→Goal State-Diff solver, `VesselPlanner.Plan`, `VesselCertify.Path`, `VesselEventPath.FromCertificate`, and `VesselSkeleton.Extract` (you may add a temporary/test runner in `VesselM5ExperimentTests.cs` or run `dotnet test` to verify every single answer live on the engine!).

## Your Task for All 8 Unseen Puzzles

Write your blind evaluation report to `Gojo.EncodingC/Vessel/NextRound/m5_exp_blind_solve_<your_model>.md` (`codex`, `claude`, or `agy`).

For **each** of the 8 puzzles, report:
1. **Puzzle ID** (e.g., `CLAUDE-1`, `AGY-2`, etc.) and **Puzzle Type** (Start→Goal 1–2 step, Multi-step / Multi-path, Blind Mechanism Decode, or Impossibility Trap).
2. **Computed Start → Goal Diff** (exact stock deltas, carrier region changes, visibility changes, kind transforms needed) — or for Mechanism Decode puzzles, the **observed chronological `VesselEventPath`** + extracted **`VesselSkeletonSignature`** (flags + motifs) + **nearest cross-domain analogue** from your Phase 1 library!
3. **Engine-Verified Solution or Barrier Diagnosis:**
   - If **solvable**: exact minimal certified action sequence(s) found by `VesselPlanner.Plan` (`Live` regime, zero fiat), number of **distinct plausible stories** (grouping tick-placement variants), and the certified `VesselEventPath`!
   - If **impossible / blocked**: exact certified verdict + exact physical barrier(s) witnessed (`RoomShort`, `CarrierErasureHeld`, `HoldInMotion`, `ViewOccluded`, `InputShort`, `Conservation`, etc.) and WHY no legal `Live` path exists.
   - If **mechanism decode**: your plain-English hypothesis of what physical/epistemic real-world mechanism the anonymized `V 5` program models!
4. **Honest Solver Friction / Blind Spots Encountered:**
   - Note explicitly if your Phase 1 State-Diff prototype or `VesselBinder` needed a workaround or missed an anchor on any unseen peer puzzle — those blind-test surprises are the highest-value discoveries of this entire campaign!

Ensure `dotnet test Tests/Gojo.Encoding.Core.Tests/Gojo.Encoding.Core.Tests.csproj --no-restore -v minimal && dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal` stays **100% green** (0 failures, 0 Vessel warnings, Core untouched).
