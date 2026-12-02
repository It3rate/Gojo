# Stage 2 Specification — Passive Expectation Machines, Defaults, Contextual Reuse & `REFINE`

*Grounded in [milestone_unified_plan.md](milestone_unified_plan.md) §3 (Stage 2) and [stage1_findings.md](stage1_findings.md).*

## 1. Objective
Represent **intended utility / default expectations**, **failed defaults without reclassification** (*broken bucket* vs. *colander*), **contextual reuse without reclassification** (*sitting on a sturdy vs. flimsy box*), and **behavioral subtyping (`REFINE`)** purely inside `VESSEL-3` — with **zero host ontology enums**, **zero `VesselNounSpec`/`ExpectationKind` god-objects**, **zero floats / `System.Math`**, and **zero runtime reliance on English strings** (enforced by byte-level Name-Stripping).

## 2. Hard Invariants (Carry-Over + Stage 2 Rules)
1. **Pure `VESSEL-3` expectations:** Every expectation is an ordinary, executable `VESSEL-3` observer machine built from existing idioms (`P177` non-taking proxy, `P184` word socket, `P156` passive conformance monitor / judging goal `G`, `P157` banded tolerance, `P109`/`P171` deadline/course watchers, body-relative atom marks `L n<i> n<body>`). Zero new `VESSEL-3` syntax, zero changes to `VesselModel`/`VesselRuntime`/`VesselText`/`VesselStitch`.
2. **Strict two-part passivity (Stage-1 Blind Challenge lesson):** Attaching an expectation machine to a live body MUST verify:
   - **Material non-taking:** attached via `VesselOperators.Observe` (zero pipes in the expectation machine touch any proxy cell — neither taking nor offering), AND
   - **Causal passivity:** zero sockets anywhere in the rest of the assembly (body or sibling machines) read any port lane of the expectation machine. Attaching an expectation machine MUST leave the body's own projected trace tick-for-tick `Identical` (`timing: true`).
3. **No host ontology:** No `ExpectationKind`, `NounSpec`, `DisplayLens`, or `ArtifactRole` enums/classes whose labels drive runtime logic. Provenance lives in existing `VesselDerivation` records (whose `Target` string is strictly human metadata, never read by verdicts).
4. **Honest scope & contracts:** No bare `Sound: bool` certificates. Every expectation read and `REFINE` check returns structured scoped evidence (`Revision`, `WorldRevision`, `Horizon`, first violating/deviating tick & state, explicit refusal/unknown separation).
5. **Code hygiene:** Zero floats/doubles/decimals, zero `System.Math`/`System.MathF`, zero compiler warnings in `Vessel/`.

## 3. Deliverables

### 3.1 Pure `VESSEL-3` Expectation-Machine & Fixture Library
Create `Gojo.EncodingC/Vessel/NextRound/stage2_expectations.md` containing verified (`VesselVerifier.VerifyMarkdown(md, check: true)`, `RelabelCheck` & `ReorientCheck` passing) `VESSEL-3` building blocks and flagship scenes:

1. **Expectation Observer Templates (each standalone verifiable or combinable via `Observe`):**
   - **Retention expectation** (`expect-retention`): non-taking proxy on container cell (and optionally leak/drain observation), passive judging goal (`P156`) reporting conformance while held stock stays at/above mark and deviation (`-` / unmet goal) when stock drops below mark.
   - **Drainage-course expectation** (`expect-drainage`): non-taking proxy on vessel cell + internal deadline/countdown (`P109`/`P171` idiom) reporting **conformance** when stock drains to empty by the course deadline and **deviation** if stock fails to drain (stays trapped / blocked) by the deadline.
   - **Body-relative support expectation** (`expect-support`): uses a body-relative atom-mark (`L n<load> n<strength>` or equivalent comparative reading over proxy cells) + judging goal reporting conformance when load stays within structural capacity and deviation/rupture when load exceeds capacity.
   - **Acceptance expectation** (`expect-acceptance`): passive word-socket observer (`P184` + `P156`) watching occurrence vs. custody lanes (flags custody-without-occurrence or withheld acceptance without touching material).
2. **Flagship Live Body + Expectation Scenes:**
   - **Scene A — Intact Bucket vs. Broken Bucket vs. Colander:**
     - **Intact Bucket:** container body (no leak) + `expect-retention` + `VesselDerivation` provenance -> **Conforming**.
     - **Broken Bucket:** leaky container body (1-way drain pipe) + `expect-retention` + bucket-derived `VesselDerivation` (intact build + leak fault) -> **Deviating** (with exact first deviating tick).
     - **Colander:** **the exact same leaky container body** (byte-identical body trace!) + `expect-drainage` + colander `VesselDerivation` -> **Conforming**!
     - *(Control: Clogged Colander)* — plugging/cutting the drain on the colander flips `expect-drainage` to **Deviating** at deadline while `expect-retention` on the same clogged body reports **Conforming**.
   - **Scene B — Sturdy Box vs. Flimsy Box under Contextual Reuse (`SIT-ON`):**
     - Dormant (no load applied): Sturdy Box and Flimsy Box have **identical** unprobed exterior behavior, and both carry the **same** box containment/retention expectation (`expect-retention`).
     - Under a shared **`SIT-ON` load probe** (an external load/support frame applied without mutating or removing the box's retention expectation):
       - **Sturdy Box:** load stays within structural limit (`L n<load> n<strength>`) -> `SIT-ON` support succeeds (**Conforming**), box does **not** rupture, and box's `expect-retention` remains intact (still a box!).
       - **Flimsy Box:** load exceeds structural limit -> **rupture witness fires** (`SIT-ON` support **Deviating** / ruptured), while the box's own `expect-retention` observer stays attached and explicitly witnesses whether/when containment itself is lost (never silently reclassified as "chair").
   - **Scene C *(Stretch — include if clean & verified)*:**
     - **Seasonal Leaf** (cyclic natural course: drop during winter window = **Conforming**; premature tear during summer window = **Deviating**), and/or
     - **Box of Fragile Eggs** (explicit cross-facet coupling: load that a sturdy box survives still ruptures the fragile interior expectation unless protected).

### 3.2 C# Runtime Modules (`Gojo.EncodingC/Vessel/`)
Keep the surface small, clean, and composable over existing Stage 0/1 types (`VesselAssembly`, `VesselOperators`, `VesselProjection`, `VesselPhase`, `VesselDerivation`):

1. **`VesselExpectation.cs`:**
   - **Attach passive expectation:** `Attach(VesselAssembly body, VesselAssembly expectation, IReadOnlyList<VesselPartBinding> bindings)` (and optional multi-expectation helper) that:
     - Delegates material non-taking validation to `VesselOperators.Observe`,
     - Additionally verifies **causal passivity** (no machine in `body` — or any sibling — binds a socket to any port of `expectation`), refusing violations as structured data (`VesselAssemblyResult`) without mutating inputs.
   - **Passive audit (`CheckPassivity`):** Structural + behavioral verification helper confirming an attached expectation part (by nested path) is non-taking, causally unread, and leaves a body-only `View` tick-for-tick `Identical` (`timing: true`) compared to the body alone.
   - **Expectation verdict read (`Evaluate`):** Reads a declared expectation contract (`VesselExpectationContract` — pure lane/goal/window specification, zero kind enums!) over a `VesselProjectedTrace` (recorded via `VesselOperators.View`) and returns scoped evidence (`VesselExpectationEvidence`: `Conforming | Deviating | Unresolved`, `Cause`, `FirstDeviationTick`, `FirstConformanceTick`, `FinalStatus`, `Horizon`, `Revision`, `WorldRevision`, `Scope`).
     - Must support both **invariant/retention** expectations (*must conform throughout / after setup, deviating on first violation*) and **course/deadline** expectations (*must achieve conformance by/within deadline window, deviating if missed or violated*).
     - Must handle all 4 unknowns honestly (refusal, absent role, open slot, runtime `?`/unread -> `Unresolved`, never masquerading as `Conforming`).
   - **Provenance pairing (non-semantic):** Lightweight optional read/record pairing an assembly with its `VesselDerivation` build history strictly as inspectable provenance (never read by `Evaluate` or `Refine`).

2. **`VesselRefine.cs`:**
   - **`REFINE` behavioral subtyping check:** Given a parent `VesselPhaseContract` (or `VesselExpectationContract`) and a child `VesselAssembly` + lane mapping (`VesselProjection` + optional probe/edit list), evaluates whether the child satisfies the parent contract across the declared test suite / runs!
   - Returns scoped `VesselRefineEvidence` (`Refines | Violated | Unresolved`, `Cause`, `FirstViolatingProbe`, `FirstViolatingTick`, per-case `VesselPhaseEvidence`/`VesselExpectationEvidence`, `Scope` — never a bare `bool`!).
   - Must cleanly demonstrate:
     - **Pass:** e.g. hardened / reinforced container or seamed/wrapped `DELIVER` refines parent contract over mapped lanes (both untimed and where specified timed).
     - **Fail with witness:** adding a leak to an intact bucket **fails** `REFINE` against retention with the **exact first violating tick**; sabotaging/withholding grant on a child delivery **fails** `REFINE` against `DELIVER`'s occurrence/custody contract.

3. **Optional small hygiene fix from Stage 1 (if clean):**
   - In `VesselAssemble.TryEdit`: ensure an edit that tries to add a pipe touching an `Observe`-attached observer's proxy cell is refused even if the target cell has 0 other takers yet (or clearly verified via `CheckPassivity`).

### 3.3 Comprehensive Stage 2 Test Suite (`VesselStage2Tests.cs`)
Must include explicit tests for:
- **S2.1 Library verification:** All blocks in `NextRound/stage2_expectations.md` pass `VesselVerifier.VerifyMarkdown(md, check: true)` (including renumbering & reorientation invariance).
- **S2.2 Passivity enforcement:**
  - `Attach` accepts true passive expectations and proves body trace is tick-for-tick `Identical` (`timing: true`) with vs. without the expectation attached.
  - `Attach` refuses taking/offering proxies AND refuses any sneaky driver/custody-relay pattern where the body/sibling reads the expectation's port (Stage-1 `B1`/`C2` regression guard!).
- **S2.3 Intact Bucket / Broken Bucket / Colander / Clogged Colander:**
  - Broken Bucket and Colander share a **byte-identical body trace** (`Compare(..., timing: true) == Identical`), yet produce **opposite expectation verdicts** (`Deviating` vs. `Conforming`) purely from their attached `VESSEL-3` expectation machines + `VesselDerivation` provenance.
  - Clogging the drain flips both verdicts symmetrically (`Broken Bucket -> Conforming`, `Colander -> Deviating` at deadline).
- **S2.4 Sturdy vs. Flimsy Box under `SIT-ON`:**
  - Unprobed (dormant) Sturdy Box and Flimsy Box are `Identical` (`timing: true`) on exterior lanes.
  - Under the shared `SIT-ON` load probe, they diverge: Sturdy Box conforms with no rupture and intact retention; Flimsy Box triggers rupture witness (`Deviating`) while preserving its box expectation attachment (not reclassified).
- **S2.5 `REFINE` behavioral subtyping:**
  - Valid refinement passes with scoped evidence; adding a leak fails retention `REFINE` with exact first violating tick; missing/refused probe yields `Unresolved` (never `Refines`).
- **S2.6 Stretch scene (Seasonal Leaf and/or Box of Fragile Eggs):**
  - Verifies cyclic natural course (winter drop = `Conforming`, summer tear = `Deviating`) and/or cross-facet rupture coupling.
- **S2.7 Name-Stripping & Four-Unknowns Invariance:**
  - Randomize every `VesselDerivation.Target` and any human label/assumption string; serialize every verdict, tick, cause, and state to JSON -> **byte-identical**!
  - Verify `Open`, `Unknown`, `AbsentRole`, and `Refusal` never collapse into `Conforming` or `Refines`.

## 4. Verification Gate
Before finishing your Stage 2 build:
1. Run `dotnet test Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal` -> **0 failures, 0 warnings in `Vessel/`**.
2. Verify **zero floats/doubles/decimals** and **zero `System.Math`** in all new/modified files under `Gojo.EncodingC/Vessel/`.
3. Keep all edits strictly inside your own arena worktree.
