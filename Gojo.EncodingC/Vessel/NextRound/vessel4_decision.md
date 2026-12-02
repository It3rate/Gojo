# `VESSEL-4` & Promotion Gate Decision Memo

*Synthesized from empirical results across Stages 0–3 (`Gojo.EncodingC`: **475 / 475** passing tests, **0 warnings in `Vessel/`**, **53 / 54 exact / 100% physically faithful** across 4 blind cross-model rounds) and independent Go/No-Go assessments from **Codex**, **Claude**, and **Antigravity** (2026-12-02).*

---

## 1. Milestone Exit Criterion Audit ([milestone_unified_plan.md](milestone_unified_plan.md) §4)

| # | Exit Criterion | Status | Concrete Witness |
|---|---|---|---|
| 1 | A parent assembly reuses a certified `DELIVER` boundary | **PASS** | `receive_then_store` (Stage 1 `VesselStage1Tests`), composable `seg-part-*` matching `seg-deliver-store-*` byte-for-byte (Stage 3 `S3_1`). |
| 2 | Reads a legitimate coarse result without counting ticks | **PASS** | Stutter-aware `VesselProject.Compare(timing: false)`, two-lane `VesselPhase.Check` with `PassageIndex` odometer corroboration, and question-relative parent eclipsing in `VesselSegment` (`S3_4`). |
| 3 | Drills into the exact acceptance seam when challenged | **PASS** | `VesselSegment` reopens exact `VesselSlotRef` seams (`M1.c0`, `M2.c0`, boundary ports) under timing, single-lane `QueriedLanes`, mid-episode edits, marginal fit, competing bindings, and contested-taker triggers (`S3_4`). |
| 4 | Preserves one live noun's failed default (*broken bucket*) and valid alternative use (*sitting on a box*) without reclassification | **PASS** | Byte-identical leaky body trace gives `Deviating` (Broken Bucket) vs. `Conforming` (Colander) purely from passive `VESSEL-3` expectations + `VesselDerivation` provenance (`S2_3`); dormant Sturdy vs. Flimsy Box split under `SIT-ON` with permanent `P~` rupture while box expectations stay attached and passive (`S2_4`); `box-of-fragile-eggs` cross-facet rupture + Seasonal Leaf cyclic course (`S2_6`). |
| 5 | Paired experiments demonstrate both genuine coarse collapse and its separating probe | **PASS** | Release Triad (`P099`/`P100`/`P106`) split across all 3 pairs by generated probes alone in lexicographic cost order (`S3_2`), plus 6/6 Stage 3 Blind Paired Trials (3 separable + 3 deliberately unresolved, **12/12 cold hits**, 0 fabricated splits). |

**Overall Milestone Verdict: ALL 5 EXIT CRITERIA MET.** Zero floats, zero `System.Math`, zero warnings in `Vessel/`, zero `VESSEL-3` grammar or runtime changes, and byte-level UTF-8 JSON Name-Stripping invariance verified at every stage.

---

## 2. Four Gate Decisions (Evidence-Backed)

### (a) `VESSEL-4` Nested Text Syntax — **NO-GO (Unanimous 3–0)**
- **Evidence:** Every Stage 0–3 composition — multi-level nesting (`AttachAll`, `ChainPrescribed`, `Nest`), passive expectations, contextual reuse, obstacle+revision, and multi-frame segmentation — compiled cleanly into flat `VESSEL-3` with C# `VesselAssemblyWitness` (`Parts`, `Inner`, `Seams`) and unbroken `RelabelCheck` / `ReorientCheck` invariance.
- **What actually hurt:** Only clerical friction (hand-tracking nested paths like `[0,0,1]` and machine offsets in markdown fixtures), never semantic expressibility.
- **Decision:** **Decline `VESSEL-4` grammar changes.** If authoring ergonomics become a bottleneck later, add a thin, strictly optional C#/recipe front-end that compiles down to `VesselAssemble.Combine`/`Nest` and must preserve byte-identical traces and exact `Reopen` round-trips.

### (b) Axiom-12 Crystallization (Forgetting Construction & Owning a New Tick) — **NO-GO for Automatic Crystallization; Bounded Experiment Only (2 No-Go + 1 Targeted)**
- **Evidence:** Stages 1–3 repeatedly proved that contracts and passivity are properties of the **composite and its probe scope**, not blind properties of isolated parts:
  - Stage 1 (`A7`, `B2`): a read-only 1-tick `word-relay` breaks a narrow-pulse consumer yet is *required* by a late-window consumer;
  - Stage 2 (`D2`, `E2`, `F2`): zero-pipe "expectations" became indirect or direct feedback controllers when read back across 1–2 hops;
  - Stage 3 (`R1`): a dormant backpressure-gated taker looked tick-for-tick identical to a passive observer until challenged by `FillOverThreshold` or `SecondForeignTaker`.
- **Decision:** **Do not forget construction witnesses or auto-inherit certificates.** Keep `VesselAssemblyWitness` and explicit re-certification mandatory. Only revisit Axiom-12 crystallization as a **single bounded experiment** on an already passage-corroborated receipt with a pinned probe suite and verified `Reopen` round-trips.

### (c) Substrate Extensions (Mobile Containment, Typed Stock, 3D Geometry) — **NO-GO as a Package (Unanimous 3–0)**
- **Evidence:** Scalar counts, static pipes, recruitable spares (`P~`), body-relative atom marks (`L n<i> n<body>`), and one-taker proxies expressed every milestone contrast — broken bucket vs. colander, sturdy vs. flimsy box, box of fragile eggs, seasonal leaf, release triad, obstacle+revision, abandonment vs. failure, and contested seams — without hitting a blocking wall.
- **Honest limits still deferred:** Moving a container *with* its contents (mobile containment), heterogeneous typed stock sharing one capacity, spatial contact/gravity (`SUPPORT` remains a declared load-vs-strength stand-in), individual parcel identity, and social legitimacy.
- **Decision:** **Keep `VESSEL-3` substrate minimal.** Open a single, isolated substrate spike *only* when a concrete blind benchmark fails specifically because of a substrate gap (first candidate if needed: mobile holder carrying conserved contents).

### (d) Promotion to `Gojo.Encoding/Core` — **CONDITIONAL GO (Staged, Conformance-Gated — Unanimous 3–0)**
- **Ready for a scoped conformance-tested promotion spike:**
  - **Layer-1 kernel:** `VesselModel`, `VesselRuntime`, `VesselText`, `VesselStitch`, `VesselEdits`, `VesselWords` (already hardened across 475 tests and 4 blind rounds).
  - **Domain-independent Layer-2 primitives:** `VesselAssembly` (with loss-reporting `Reopen` & witnessed `TryEdit`), `VesselProjection` (`VesselProject.Record`/`Compare`), `VesselPhase` (contract-first two-lane occurrence/custody), `VesselCandidates` (`EvaluateCandidates`), `VesselOperators` (`Nest`/`Lift`/`View`/`Observe`/`Drive`/`ChainDescriptive`/`ChainPrescribed`), `VesselExpectation` (two-part passivity + `Evaluate` + replayable `Provenance`), and `VesselRefine`.
- **Keep in `Gojo.EncodingC/Vessel` (experimental layer) for now:**
  - `VesselProbeGen` (fixed perturbation vocabulary & heuristics), `VesselSegment` (now patched for `Q1` backpressure-grounded `ContentionOrRefusal` and `Q2` lane-level residuals, but still best seasoned as an experimental diagnostic layer before freezing a Core contract), and all markdown fixture/scene libraries + blind harnesses.
- **Promotion gate:** Promote only with full conformance tests, JSON byte-level Name-Stripping checks, zero floats / `System.Math`, and explicit provenance per repository rules.
