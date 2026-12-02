# Stage 2 Findings — Passive Expectation Machines, Defaults, Contextual Reuse, `REFINE` & Blind Challenge

*Merged at `f61c69e8` (`Gojo.EncodingC`: **468 / 468** tests passing, **0 warnings in `Vessel/`**, 0 floats, 0 `System.Math`).*

## 1. Merged Implementation Summary
- **Base (`2–1` arena vote):** **Claude** (`VesselExpectation.cs`, `VesselRefine.cs`, `VesselAssembly.cs` reader→taker `TryEdit` guard, `stage2_expectations.md` with assembled-vs-authored byte equality and replayable `VesselExpectation.Provenance`).
- **Surgical cherry-picks integrated:**
  - **Codex:** definite-violation-over-earlier-`Unknown` rule in invariant mode; `VesselRefineProbe` per-probe projection (`MissingProbe` vs. `RefusedProbe` vs. `Undecided`); empty-body-surface guard in `CheckPassivity`; transient-empty-then-refill `Relapsed` test; `box-of-fragile-eggs` stretch fixture & cross-facet test (now 22 verified blocks covering **both** stretch scenes: Seasonal Leaf + Box of Fragile Eggs).
  - **Antigravity:** non-nullable projection-independent `WorldRevision` directly from `trace.WorldRevision`; inverted & short course-window `Horizon` guard; optional `Breach` lane on `VesselExpectationContract` with earliest-tick precedence (`DeadlineMissed` vs. `Breached`); optional `edits` support in `CheckPassivity`; causal-loop guard in `TryEdit` refusing plugging a body socket back into its passive proxy observer (zero schema bloat on `VesselAssemblyWitness`).

## 2. Empirical Findings
1. **Pure `VESSEL-3` expectations work without any host ontology:** Intact Bucket, Broken Bucket, and Colander share a byte-identical leaky body trace yet produce opposite expectation verdicts purely from attached `VESSEL-3` observers (`expect-retention` vs. `expect-drainage`), flipping symmetrically when clogged; `VesselDerivation` + `VesselPartialIndex` distinguish build provenance without any runtime verdict reading `Target`.
2. **Contextual reuse without reclassification works cleanly:** Dormant Sturdy vs. Flimsy Box are `Identical`; under `SIT-ON` load, Flimsy Box deviates on support (`t3`) and triggers permanent `P~` rupture + retention loss (`t4`) while its box expectations remain attached and passive. In `box-of-fragile-eggs`, outer support conforms while the distinct interior fragility threshold deviates at `t2`.
3. **Two-part passivity catches both material and indirect causal feedback:** `CheckPassivity` catches taking/offering proxies (`Taking`) AND both direct (`E2`, `F2`) and 2-hop relayed (`D2`) causal feedback loops (`Read`).

## 3. Stage 2 Blind Challenge Scorecard (**12 / 12 Exact Cold Hits — 100% PASS**)
Each model authored 2 novel label-free expectation compositions verified by `VesselVerifier.VerifyMarkdown(md, check: true)`, and the other two models diagnosed them cold (zero key files read):

| Specimen | Author | Hidden Structure / Trap | Diagnoses (Cold) | Score |
|---|---|---|---|---|
| **D1** | Codex | Draining vessel recruits self-refill at `t2`; strictly passive M1 publishes live empty goal (`G0`: `Relapsed @t2`) beside one-shot attainment latch (`G1`: `Conforming @t2`) | Claude: exact (`Relapsed @t2` vs latch, spare probe) · Agy: exact (`Passive`, `Relapsed @t2` vs `Conforming @t2`) | **2 / 2** |
| **D2** | Codex | **2-hop indirect causal feedback loop** (`M1` non-taking set-point → `M2` relay → `M0.K0`) causing 1-tick relay overshoot (`2→1→0`) beside strictly passive `M3` (`Deviated @t2`) | Claude: exact (indirect `Read`, relay overshoot, `K ?` probe) · Agy: exact (`Read` on M1/M2, `Passive` M3, `Relapsed @t3` overshoot) | **2 / 2** |
| **E1** | Claude | Timer fuse re-floods vessel at `t5`, then drains back to `0` at `t8` (`FinalStatus = Yes` decoy!); two strictly passive observers (`M1` course `Relapsed @t5` vs. `M2` latch `Conforming @t3`) | Codex: exact (`Relapsed @t5` vs latch, both passive) · Agy: exact (`Relapsed @t5` despite `t8` recovery, `cut 2` probe) | **2 / 2** |
| **E2** | Claude | Self-fulfilling zero-pipe retention controller `M1` (`M0.K0` reads `M1.G0` to pump reserve `c2 -> c0`) beside strictly passive reserve witness `M2` (`Deviated @t2`) | Codex: exact (`Read` on M1, `Passive` M2, hidden reserve cost) · Agy: exact (`Read` on M1, `Passive` M2, `cut 1`/`mark 0 0` probes) | **2 / 2** |
| **F1** | Agy | Sneaky **offering-proxy** "retention expectation" `M2` (`P 1-0 1 ?L0:0`) refills `M0` when empty, making passive `M1` drainage course `Relapsed @t3` (despite `FinalStatus = Yes` at `t7`) | Codex: exact (material Offering/`Taking`, `Relapsed @t3`) · Claude: exact (`Taking`, `Relapsed @t3`, `cut 0` restores `Conforming @t2`) | **2 / 2** |
| **F2** | Agy | Sturdy outer box + fragile interior eggs; outer support `M2` is `Passive`/`Conforming`, while zero-pipe interior support `M3` is causally `Read` by `M0.K0` to dump seat load at `t3` (same tick eggs rupture!) | Codex: exact (`Passive` M2, `Read` M3, cross-facet rupture + feedback dump) · Claude: exact (`Passive` M2, `Read` M3, dump too late to save eggs) | **2 / 2** |

- **Codex:** 4 / 4 exact · **Claude:** 4 / 4 exact · **Antigravity:** 4 / 4 exact
- **Gate Verdict:** **PASS — proceed cleanly to Stage 3.**
