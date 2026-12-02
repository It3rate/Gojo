# Stage 1 Findings — Composable Assemblies, Core Operators & Blind Challenge

*Merged at `6fb3b3f4` (`Gojo.EncodingC`: **461 / 461** tests passing, **0 warnings in `Vessel/`**, 0 floats, 0 `System.Math`).*

## 1. Merged Implementation Summary
- **Base (`2–1` arena vote):** **Codex** (`VesselAssembly.cs` with live-state-preserving, stranded-peer-quarantining `Reopen` (`Peer = -1`) and structurally witnessed `TryEdit`).
- **Surgical cherry-picks integrated:**
  - **Claude:** `VesselOperators.Range`, `Boundary`, `Lift`, `Concat`; typed `VesselPrecedence` (`Confirmed | Violated | Unresolved` + `VesselPrecedenceCause`); `A6` word-suppression control separating genuine `ChainPrescribed` from descriptive coincidence; `A7` narrow-pulse relay contrast; JSON byte-level Name-Stripping check (`A8`).
  - **Antigravity:** projection-independent `WorldRevision` on `VesselProjectedTrace` and `VesselPhaseEvidence` so `ChainDescriptive` aligns two distinct `View` projections over one world run while still flagging `DifferentRuns` across distinct runs; optional `extraBindings` on `ChainPrescribed` for atomic word + material chaining; before/after contested-taker diff in `TryEdit`.
- **Stage-0 live-state bug fixed:** `VesselAssemble.Reopen` now passes live `assembly.Machines` directly to `VesselStitch.Reopen` rather than cloning fresh copies, reporting live-state/moved-stock losses honestly.

## 2. Empirical Operator Findings
1. **Certificate preservation across `VIEW` & `OBSERVE`:** Confirmed — non-publishing `View` projections and strictly read-only, unread `Observe` attachments leave the host trace tick-for-tick `Identical`.
2. **Certificate preservation across read-only `CHAIN` (FALSIFIED in general):** Confirmed empirically (`A7`) that even a strictly read-only 1-tick `word-relay` breaks a narrow-window consumer contract (while `deliver -> store` survives, and `B2` below shows a late-window consumer *requires* the relay). Composites must always be re-certified.
3. **Material non-taking ≠ Causal passivity (surfaced by Blind Challenge `B1`, `A2`, `C1`):** `VesselOperators.Observe(host, observer, proxyBindings)` guarantees zero pipes touch the observer's material proxy (no taking/pushing), and when attached to a closed `host` nothing inside `host` reads the observer. However, if a *subsequent* machine binds a socket `K` to that non-taking reader's published port (e.g. `B1`'s custody relay), the non-taking reader becomes a **causal driver**. Stage 2 passive **Expectation Machines** must therefore enforce **both** structural checks: (a) materially non-taking via `Observe`, AND (b) causally unread by the body and siblings.

## 3. Stage 1 Blind Challenge Scorecard (**12 / 12 Exact Cold Hits — 100% PASS**)
Each model authored 2 label-free multi-machine `VESSEL-3` compositions verified by `VesselVerifier.VerifyMarkdown(md, check: true)`, and the other two models diagnosed them cold (no answer keys read):

| Specimen | Author | Hidden Structure / Trap | Diagnoses (Cold) | Score |
|---|---|---|---|---|
| **A1** | Codex | Same 1-tick pulse & `+0` falling-edge window; M2 direct accepts at t2, M3 via `M -` reflected relay misses at t2 (double reorientation restores `+`, pure 1-tick latency miss) | Claude: exact (`M -` red herring + relay lag) · Agy: exact (`M -` double-reorientation + relay lag) | **2 / 2** |
| **A2** | Codex | M0 slow completion (`t0 2`, `+` at t3) wired to M2's **unused** `K1`; M1 has non-taking `C 0.0` proxy + independent internal pipe driving M2 `K0` at t2 (reversed order!) | Claude: exact (`K1` decoy, M1 sneaky driver, reversed) · Agy: exact (`K1` decoy, `Reversed`, `cut 0` / `mark 0 10`) | **2 / 2** |
| **B1** | Claude | M1 proxies M0.c2 with **no pipes** (passes `Observe` material check), reads custody `n0 0`, and **drives** M2 `K0` — identical t3 timing to prescribed chain on M0.L2 | Codex: exact (custody-mediated drive, `mark 0 1`) · Agy: exact (custody side-channel drive, prefill/`mark 2 5`) | **2 / 2** |
| **B2** | Claude | Reverse of A7: M2 direct hits its t1 window AND M3 behind 1-tick relay hits its compensating t2 window — both establish; bypassing relay breaks M3 | Codex: exact (both establish, `plug K0 0.0` breaks M3) · Agy: exact (both establish, direct bypass breaks M3) | **2 / 2** |
| **C1** | Agy | M1 is a lookalike relay (`K 0.1`, `O L0 K0`), but lane 0 is M1's own independent 2-tick timer driving M2 (degenerate t3 timing!); M3 is strictly passive `Observe` | Codex: exact (M1 independent timer + relay decoy, M3 passive) · Claude: exact (M1 sneaky timer, M3 passive, `mark 2 5`/`cut 0`) | **2 / 2** |
| **C2** | Agy | Dual narrow-pulse consumers: M2 misses via relay M1; M3 direct is sabotaged at t1 by sneaky offering proxy M4 (`P 1-0 1` injects into M3.c4 -> forbidden custody + backpressure) | Codex: exact (M2 lag vs M3 full-destination injector M4) · Claude: exact (M2 lag vs M3 forbidden custody/backpressure from M4) | **2 / 2** |

- **Codex:** 4 / 4 exact · **Claude:** 4 / 4 exact · **Antigravity:** 4 / 4 exact
- **Gate Verdict:** **PASS — proceed cleanly to Stage 2.**
