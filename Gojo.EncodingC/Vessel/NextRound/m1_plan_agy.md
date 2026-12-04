# Milestone 1 Proposal: Physical-Only Directed Diff & State-to-Goal Path Calculation

**Author:** Antigravity  
**Phase:** 1 of 2 (Arena Synthesis — Architecture & Implementation Blueprint)  
**Baseline:** `Gojo.Encoding/Core/Vessel/` (16 promoted Layer-1 + Layer-2 Stages 0–2 files) + `Gojo.EncodingC/Vessel/` (`834 / 834` passing tests, `36 / 36` blind corpus gate)  
**Hard Constraints Honored:** Zero Layer-1 `VESSEL-3` grammar changes, Axiom 1 (proposer outside, runtime certifies), pure discrete integers + 4-state ODV supports, zero floats, zero `System.Math`, zero English-string runtime semantics, distinct 4 unknowns + honest `Unobserved != Unchanged`, zero caller mutation.

---

## 1. Codebase Audit: What Core Already Gives Us vs. Genuine Gaps for M1

### 1.1 Existing Core Types & Methods to Directly Reuse

Every symbol below is already implemented and conformance-tested in `Gojo.Encoding/Core/Vessel/` (`namespace Gojo.Encoding.Core.Vessel`):

| File | Symbols Directly Reused in M1 | Role in M1 |
|---|---|---|
| `VesselModel.cs` | `VesselRef`, `VesselRefKind`, `VesselGate`, `VesselPipe`, `VesselMark`, `VesselGoal`, `VesselEndpoint`, `VesselMachineState` (`N`, `F`, `T`, `B`, `D`, `G`, `R`, `S`, `GWord`, `L`, `K`, `A`), `VesselProgram` | Canonical structural representation & live integer arrays (`B` = backpressure, `D` = starvation/debt). |
| `VesselWords.cs` | `AllMask`, `Order`, `Bit`, `Words`, `Single`, `Reorient`, `ReorientWord`, `Holds`, `FormatSupport` | Pure 4-state ODV word mask math and reorientation checks (zero floats). |
| `VesselText.cs` | `Write`, `WriteMachine`, `TryParsePipe`, `TryParseGate`, `TryParseRef`, `TryParseSet`, `TryParseAtom` | Canonical serialization for revision hashing, zero-mutation assertions, and non-throwing edit validation. |
| `VesselRuntime.cs` | `VesselMachine.Clone`, `Count(int)`, `Word`, `Step`, `Gated`, `Ends`, `Exits`; `VesselWorld` (`Init`, `Tick`, `Refused`, `Unbound`); `VesselVerifier` (`RunSpecimen`, `RelabelCheck`, `ReorientCheck`) | Fork execution, non-mutating specimen verification, and renumbering/reorientation invariance gates. |
| `VesselEdits.cs` | `VesselEdits.TryApply(VesselMachine, string, out string?)`, `VesselTimedEdit`, `VesselEdits.Split` | Atomic, non-throwing edit application (`cut`, `recruit`, `reverse`, `reorient`, `width`, `cost`, `ungate`, `gate`, `use`, `retarget`, `add`, `spare`, `cell`, `cap`, `fill`, `pin`, `landmark`, `mark`, `res`, `agree`, `goal`, `want`, `invert`, `negate`, `watch`, `socket`, `plug`). |
| `VesselStitch.cs` | `VesselStitch.Stitch`, `Reopen`, `VesselBinding`, `VesselSlotKind`, `VesselSeam`, `VesselStitchRefusal` | Atomic multi-port binding with one-taker enforcement and loss-reporting reopening. |
| `VesselAssembly.cs` | `VesselAssembly`, `VesselAssemblyWitness`, `VesselSlotRef`, `VesselAssemble.Combine`, `Place`, `Reopen`, `TryEdit`, `OpenSlots`, `Seams` | Nested assembly composition, guarded template edits, and derived open-slot reads. |
| `VesselOperators.cs` | `Nest`, `Face`, `Range`, `Boundary`, `Lift`, `Concat`, `View`, `Observe`, `Drive`, `ChainDescriptive`, `ChainPrescribed` | Non-publishing `View`, read-only `Observe`, explicit `Drive`, and `WorldRevision`-aligned precedence. |
| `VesselProjection.cs` | `VesselLaneRef`, `VesselPassageAddress`, `VesselPassageSample`, `VesselLaneMeta`, `VesselProjection`, `VesselProjectedValue`, `VesselProjectedTrace`, `VesselTraceRefusalKind`, `VesselProject.Record`, `Compare`, `Collapse`, `Revision`, `WorldRevisionOf` | Role-aligned, non-publishing traces with `Open` vs. `Unread` vs. `?` distinction, projection-independent `WorldRevision`, and de-stuttered comparison. |
| `VesselPhase.cs` | `VesselPhaseStatus`, `VesselLaneTest`, `VesselPhaseState`, `VesselPhaseTransition`, `VesselPhaseContract`, `VesselPhaseVerdict`, `VesselPhaseCause`, `VesselPhaseEvidence`, `VesselPhase.Check`, `Status` | Contract-first two-lane occurrence vs. custody verification with `PassageIndex` odometer corroboration. |
| `VesselExpectation.cs` | `VesselExpectationContract`, `VesselExpectationVerdict`, `VesselExpectationCause`, `VesselExpectationEvidence`, `VesselPassivityVerdict`, `VesselPassivityEvidence`, `VesselExpectation.Attach`, `CheckPassivity`, `Evaluate`, `Provenance` | Invariant (`HoldFrom`) & deadline (`ReachBy` + `Breach`) verification, two-part passivity auditing, and replayable `VesselDerivation` provenance. |
| `VesselRefine.cs` | `VesselRefineProbe`, `VesselRefineVerdict`, `VesselRefineCause`, `VesselRefineEvidence`, `VesselRefine.Check` | Multi-probe behavioral subtyping across declared probe suites. |
| `VesselCandidates.cs` / `VesselCompare.cs` / `VesselOutcomeTable.cs` | `VesselCandidateOutcomeKind`, `VesselLaneValue`, `VesselWatch`, `VesselCompare.Compare`, `VesselOutcomeTable.Evaluate` | Standardized outcome taxonomy (`Ran`, `RanWithWorldRefusal`, `AbsentRole`, `StitchRefused`, `EditRefused`, `ShapeMismatch`) and fork comparison semantics. |
| `VesselPartialIndex.cs` | `VesselDerivation`, `VesselPartialSignature` (`VesselEstablished`, `VesselOwed`) | Structural summary and replayable build history (direct M2 provenance seam). |

### 1.2 Genuine Gaps Discovered in the Current Codebase

Inspecting the actual C# implementation reveals **six concrete gaps** that M1 must close cleanly:

1. **Runtime pressure, starvation, gate-blockage, and skipped-pipe diagnostics are discarded by `VesselProject.Record`:**
   - `VesselPassageSample` (`VesselProjection.cs:17`) records only `(int Flow, int Total)`. It omits `st.B[p]` (refused/backpressure `offer - acc`), `st.D[p]` (source starvation `width - offer`), gate satisfaction (`m.Gated(p, st)`), step readiness (`m.Step(p, st)`), spare dormancy (`!p.Active`), and skipped-pipe status (`world.Skip.Contains((mi, p))`).
   - Worse, `VesselWorld.Gid`, `VesselWorld.Cells`, `VesselWorld.Skip`, `VesselMachine.GlobalCell`, and `VesselMachine.CapOf` are all `internal` (`VesselRuntime.cs:42, 51, 598–600`). An external planner cannot inspect why a pipe failed to deliver (full destination `room == 0` vs. starved source vs. closed gate vs. skipped proxy) unless the author pre-authored an `L b<p> 0` landmark—the exact brittle workaround `VesselSegment.cs:155–159` had to use.
   - **Minimal Core fix needed:** A strictly read-only `VesselDiagnostics.Record(...)` inside `Gojo.Encoding.Core.Vessel` (leaving `VesselPassageSample` and `VesselProjectedTrace` untouched for 100% backwards compatibility) that captures per-tick pipe pressure/starvation/gate/skip state and structured world refusals without mutating anything.

2. **Refusal reasons are currently unstructured English strings:**
   - `VesselWorld.Refused` (`VesselRuntime.cs:593`), `VesselWorld.Unbound` (`VesselRuntime.cs:597`), and `VesselStitchRefusal.Reason` (`VesselStitch.cs:48`) emit formatted English strings (`"M1 pipe 0: a second taker of M0 cell 0..."`).
   - Parsing those strings in a planner violates our zero-English-reliance guardrail. M1 needs structured, integer-addressed `VesselPressureWitness` / `VesselStructuralIssue` records derived directly from `m.Proxy`, `m.Sockets`, `m.Pipes`, `world.Gid`, `world.Skip`, and `st.B`/`st.D`—never by regexing English refusal text.

3. **No honest 3-way `(Changed, Unchanged, Unobserved)` directed diff representation:**
   - `VesselCompare.Compare` (`VesselCompare.cs:239`) and `VesselProject.Compare` (`VesselProjection.cs:373`) stop at the *first* divergence/refinement and return a single `VesselComparison`. They do not enumerate all changed lanes/passages, all explicitly witnessed unchanged lanes/passages, or all **unobserved** sites (positions existing in the assembly outside `VesselProjection` or beyond the compared horizon), nor do they attach the recorded `VesselProjection` + `WorldRevision` pair to a diff artifact.

4. **No unified, English-free `VesselGoalSpec` & `VesselGoalDiff` evaluator:**
   - Core has `VesselPhaseContract`, `VesselExpectationContract`, and `VesselRefineProbe`, but no compositional goal object combining partial state targets, passage odometers, phase/expectation contracts, passivity preservation, multi-probe counterfactual reactivity (essential for `C08`), and topological agency predicates (essential for `B07`) into a single structured gap report.

5. **Subtle `VesselAssemble.TryEdit` seam-immutability constraint on already-bound leaf programs (`VesselAssembly.cs:252–273`):**
   - `VesselAssemble.TryEdit` strictly refuses modifying any existing non-formal endpoint (`old != next`) or altering an already-seamed port lane (`a.Port[old.Lane] != b.Port[old.Lane]`). That is a vital safety invariant for passive expectations and nested witnesses, **but** it directly impacts structural repairs on flat parsed programs (like `B07`, where `M1` already proxies `M0.0 = c0` and a clean active-giver repair wants `M1` to proxy a new handoff cell `c1` instead).
   - M1 must handle this explicitly without weakening `TryEdit`: prefer `TryEdit`-safe additive edits (`watch <old...> <new>`, new proxy/socket, `retarget`) wherever valid, and support explicit **witnessed `Reopen` + edit + `Combine`** (or explicit leaf-program fork rewire certified via `VesselWorld` + `VesselVerifier`) when replacing an existing bound seam is structurally required.

6. **No external action/edit skeleton library, diff-constrained role binder, or bounded subgoal planner:**
   - Nothing in Core or `EncodingC` yet maps `(VesselGoalDiff, VesselPressureWitness[])` → constrained role bindings over domain-independent `VesselEdit` skeletons → fork execution → refusal-driven subgoal spawning with cycle/depth/budget controls.

### 1.3 Status of Experimental Stage-3 Files (`VesselProbeGen.cs` & `VesselSegment.cs`)

- **Explicit stand:** Both `Gojo.EncodingC/Vessel/VesselProbeGen.cs` and `Gojo.EncodingC/Vessel/VesselSegment.cs` stay **completely untouched in `Gojo.EncodingC/Vessel/`** throughout Milestone 1 (honoring `roadmap_post_bench.md` §4: *"Promote Stage 3 only when earned"*).
- **Why neither is directly called by M1:**
  - `VesselProbeGen` relies on a 13-slot hand-annotated `VesselProbeRoles` record and a 17-entry perturbation list aimed at *splitting rival realizations*, whereas M1 starts from a single assembly + goal and generates *repair/action edits* driven by diffs and pressure witnesses.
  - `VesselSegment` performs post-hoc cover eclipsing over pre-authored `VesselFrameCover` trees and relies on pre-authored `L b<p> 0` landmarks for pressure detection.
- **One design pattern we consciously adopt (by pattern, not code dependency):** `VesselSegment.BoundSeams` / `ContestedSeamGroups` (`VesselSegment.cs:475–519`) demonstrates pure structural inspection over `m.Proxy`/`m.Port` without parsing refusal strings; `VesselDiagnostics` in Core will implement that exact structural inspection cleanly using direct access to `VesselWorld.Gid` and `VesselWorld.Skip`.

---

## 2. Core Architectural Design & Explicit Stands on the Key M1 Forks

### Fork 1: Placement & Namespace Boundary (Axiom 1)

**Stand:** Enforce a hard, compile-time **two-tier boundary** between **certified observation/diff/verdict** (in Core) and **search/proposal/planning** (outside Core):

| Tier | Project & Directory | Namespace | What Lives Here | Forbidden Here |
|---|---|---|---|---|
| **Tier 1: Certified Kernel** | `Gojo.Encoding/Core/Vessel/` | `Gojo.Encoding.Core.Vessel` | `VesselDiagnostics.cs` (read-only pressure/refusal/skip extraction), `VesselDiff.cs` (honest 3-way state/trace diff), `VesselGoal.cs` (English-free goal specs + `VesselGoalVerifier`). | Any search loop, candidate generator, edit skeleton library, ranking heuristic, subgoal stack, or domain ontology. |
| **Tier 2: External Proposer & Planner** | `Gojo.EncodingC/Vessel/Planning/` *(promotable to a dedicated `Gojo.Encoding.Vessel.Planning` project after M1+M2 prove the seams)* | `Gojo.EncodingC.Vessel.Planning` | `VesselSkeletons.cs` (`IVesselCandidateSource` + legal `VesselEdit` primitive & macro skeletons), `VesselRoleBinder.cs` (diff-as-constraint binder + cross-probe differential lane finder), `VesselSubgoalPlanner.cs` (bounded, cycle-checked planner + pressure-to-subgoal rules). | Direct mutation of caller assemblies, bypassing `VesselWorld`/`VesselAssemble`/`VesselGoalVerifier` certification, or reaching into `internal` `VesselWorld` fields. |

**Justification:**
1. **Axiom 1 enforced by the compiler:** `Gojo.Encoding` has zero reference to `Gojo.EncodingC`, so the execution kernel *cannot* depend on search, heuristics, or candidate libraries.
2. **Why `VesselDiagnostics`, `VesselDiff`, and `VesselGoal` belong in Core:**
   - `VesselDiagnostics` needs `internal` access to `VesselWorld.Gid`, `VesselWorld.Skip`, and `VesselMachine.CapOf` so we do *not* expose mutable internal tables publicly.
   - `VesselDiff` and `VesselGoalVerifier` are pure, deterministic, side-effect-free structural reads (exactly like `VesselCompare`, `VesselPhase`, `VesselExpectation`, and `VesselRefine`). Putting them in Core makes them immediately reusable by **M2** (affordance checks), **M4** (epistemic boundary diffs), and future external proposers (including LLM proposers).
3. **Why `Planning/` starts in `Gojo.EncodingC/Vessel/Planning/`:** Follows `AGENTS.md` (*"New or uncertain mechanisms may live in the relevant experiment. When they prove useful, promote..."*), avoids premature `.csproj` churn / offline NuGet restore friction in `Gojo.slnx`, and keeps Core's `358` tests + new Core conformance tests strictly search-free.

---

### Fork 2: Unified vs. Two-Tier Diff (Live State vs. Structural/Program Goal)

**Stand:** **Two-tier diff (`VesselStateDiff` / `VesselTraceDiff` for Tier A; `VesselGoalDiff` for Tier B) unified by one shared honest status/entry algebra (`VesselDiffStatus`, `VesselDiffScope`, `VesselLaneDelta`, `VesselPassageDelta`).**

- **Tier A — State / Trace Diff (`VesselStateDiff`, `VesselTraceDiff`):**
  Compares two aligned states (e.g., `t_a` vs `t_b` within one run, or `left` vs `right` runs across two assemblies/probes) under a declared `VesselProjection` and recorded `WorldRevision`s.
  - Used for: (1) live state-change reading (`before` vs `after`), (2) comparing two sibling programs (*Lending* vs *Giving* traces), (3) **cross-probe differential analysis** (comparing Probe 0 Baseline vs. Probe 1 Counterfactual to discover which peer landmark separates the two runs—the exact mechanism `C08` needs!).
- **Tier B — Behavioral / Structural Goal Diff (`VesselGoalDiff`):**
  Compares a candidate `VesselAssembly` (executed across all probes declared by a `VesselGoalSpec`) against the intended `VesselGoalSpec`. It does *not* invent a second incompatible diff format; it packages:
  1. Per-clause certified evidence (`VesselGoalClauseDiff`), reusing Core's `VesselPhaseEvidence`, `VesselExpectationEvidence`, `VesselPassivityEvidence`, and Tier A's `VesselLaneDelta`/`VesselPassageDelta`;
  2. Structured `VesselPressureWitness` list extracted by `VesselDiagnostics` from every failing probe run;
  3. Explicit `UnobservedSites` (sites in the assembly not constrained or observed by any goal clause/projection);
  4. Optional `CrossProbeDiffs` (Tier A `VesselTraceDiff`s between probes when a multi-probe goal has mixed passing/failing probes).

```csharp
namespace Gojo.Encoding.Core.Vessel;

// ---- Shared Honest Status Algebra (Tier A & Tier B) --------------------------

public enum VesselDiffStatus
{
    Unchanged,   // Observed on both sides, settled, identical
    Changed,     // Observed on both sides, settled, differs
    Refined,     // Observed on both sides, one word support strictly sharpens the other
    Unobserved,  // Exists in assembly/universe, outside declared projection or horizon
    AbsentRole,  // Named in projection/goal, missing in machine
    OpenSlot,    // Lane reads an unbound formal slot (C ? or K ?)
    Refused,     // Run/edit/stitch/world refused
    Unknown      // Bound lane read ? (AllMask) or unread exterior
}

public readonly record struct VesselSiteAddress(int Machine, VesselRef? Lane, int? Pipe)
{
    public static VesselSiteAddress OfLane(VesselLaneRef lane) => new(lane.Machine, lane.Ref, null);
    public static VesselSiteAddress OfPipe(VesselPassageAddress p) => new(p.Machine, null, p.Pipe);
}

public sealed record VesselDiffScope(
    VesselProjection ObservedProjection,
    int Horizon,
    uint LeftWorldRevision,
    uint RightWorldRevision,
    uint LeftProjectionRevision,
    uint RightProjectionRevision);

public sealed record VesselLaneDelta(
    int ProjectedIndex,
    VesselLaneRef LeftLane,
    VesselLaneRef RightLane,
    VesselDiffStatus Status,
    VesselProjectedValue? LeftValue,
    VesselProjectedValue? RightValue,
    int? IntegerDelta,       // Right - Left for settled cells; null for words/unknowns
    int? FirstDiffTick);     // Earliest tick where Left != Right (for trace diffs)

public sealed record VesselPassageDelta(
    int PassageIndex,
    VesselPassageAddress LeftPassage,
    VesselPassageAddress RightPassage,
    VesselDiffStatus Status,
    VesselPassageSample? LeftSample,
    VesselPassageSample? RightSample,
    int? TotalDelta,         // Right.Total - Left.Total
    int? FirstDiffTick);

// ---- Tier A: State & Trace Diffs ---------------------------------------------

public sealed record VesselStateDiff(
    VesselDiffScope Scope,
    int LeftTick,
    int RightTick,
    IReadOnlyList<VesselLaneDelta> Changed,
    IReadOnlyList<VesselLaneDelta> Unchanged,
    IReadOnlyList<VesselLaneDelta> Unresolved,     // AbsentRole / OpenSlot / Refused / Unknown / Refined
    IReadOnlyList<VesselPassageDelta> Passages,
    IReadOnlyList<VesselSiteAddress> Unobserved);  // Assembly sites outside ObservedProjection

public sealed record VesselTraceDiff(
    VesselDiffScope Scope,
    bool Timed,
    IReadOnlyList<VesselLaneDelta> Changed,
    IReadOnlyList<VesselLaneDelta> Unchanged,
    IReadOnlyList<VesselLaneDelta> Unresolved,
    IReadOnlyList<VesselPassageDelta> Passages,
    IReadOnlyList<VesselSiteAddress> Unobserved,
    VesselTraceRefusalKind RefusalKind,
    string? Refusal);

// ---- Tier B: Behavioral / Structural Goal Diff -------------------------------

public enum VesselGoalVerdict
{
    Satisfied,    // Every clause cleanly satisfied, zero hard world refusals
    Unsatisfied,  // At least one clause definitely violated/unmet (with witnesses)
    Unresolved    // No definite violation, but open slot / unknown / absent role / refusal / short horizon
}

public sealed record VesselGoalClauseDiff(
    int ClauseIndex,
    int ProbeIndex,
    VesselGoalVerdict Verdict,
    VesselDiffStatus Status,
    int? FirstFailureTick,
    int? Deficit,                                  // Pure integer gap (e.g., TargetMin - Actual), null if N/A
    VesselSiteAddress? TargetSite,
    VesselPhaseEvidence? PhaseEvidence,
    VesselExpectationEvidence? ExpectationEvidence,
    VesselPassivityEvidence? PassivityEvidence,
    string Detail);

public sealed record VesselGoalDiff(
    VesselGoalVerdict Verdict,
    int Horizon,
    IReadOnlyList<uint> ProbeWorldRevisions,
    IReadOnlyList<VesselGoalClauseDiff> Clauses,
    IReadOnlyList<VesselPressureWitness> Pressures,
    IReadOnlyList<VesselSiteAddress> UnobservedSites,
    IReadOnlyList<VesselTraceDiff> CrossProbeDiffs,
    int UnsatisfiedCount,
    int UnresolvedCount,
    int TotalDeficit);                             // Pure integer sum of positive deficits (zero floats)
```

---

### Fork 3: Honest `(Changed, Unchanged, Unobserved)` & `WorldRevision` (M4 Readiness)

**Stand:** Every `VesselStateDiff` and `VesselTraceDiff` enforces three invariants by construction:

1. **Explicit Partition Over the Full Assembly Universe:**
   When `VesselDiff.CompareStates` or `VesselDiff.CompareTraces` runs, it inspects the declared `VesselProjection` **and** enumerates all owned cells (`Cap[c] != null && !Proxy.ContainsKey(c)`), marks, goals, sockets, and pipes in the compared assemblies (`IReadOnlyList<VesselMachine>`).
   - Every site **inside** `ObservedProjection` lands in exactly one of `Changed`, `Unchanged`, or `Unresolved` (`Refined | AbsentRole | OpenSlot | Refused | Unknown`).
   - Every site **present in the assembly but NOT in `ObservedProjection`** lands explicitly in **`Unobserved`** (`VesselDiffStatus.Unobserved`).
   - If the caller invokes the trace-only overload without passing the assembly machines (i.e., only two `VesselProjectedTrace` objects are supplied), the scope marks `UniverseEnumerated = false` so the diff never pretends the unobserved complement is empty.
2. **Strict Non-Collapse of All Four Unknowns:**
   - `AbsentRole` (`VesselTraceRefusalKind.AbsentRole` or out-of-range lane) never maps to `Unchanged` or `Unobserved`.
   - `OpenSlot` (`VesselProjectedValue.Open == true` on `C ?` or `K ?`) never maps to `Unknown` or `Unchanged`.
   - `Refused` (`EditRefused`, `StitchRefused`, `OutOfHorizon`, or `WorldRefusals.Count > 0`) never maps to `Changed` or `Unchanged`.
   - `Unknown` (bound cell `Unread` / exterior `*`, or bound word `AllMask` `?` or empty `0`) never maps to `Unchanged` even when both sides read `?` — two `?` readings report `VesselDiffStatus.Unknown`, NOT `Unchanged`!
3. **Why This Exact Shape Prepares Cleanly for M4 (`W-belief` / Epistemic Scopes) Without Implementing M4 Now:**
   - Every diff records both `ObservedProjection` and `(LeftWorldRevision, RightWorldRevision)` (`VesselProject.WorldRevisionOf`).
   - In M4, an agent's belief account is a pair `(AccountWorldRevision, BoundaryProjection)` that updates *only* when an observation or utterance crosses its explicit boundary seam (`future_horizon_notes.md` §1.5).
   - When the world advances `W_0 -> W_1` while Mary is out of the room, diffing `W_0` vs `W_1` through Mary's `BoundaryProjection` puts the moved cup directly into **`Unobserved`**, keeping `Mary.AccountWorldRevision == W_0 != W_1`. Because `Unobserved` never collapses into `Unchanged`, M4's boundary-propagation policy simply decides which `Unobserved` sites remain stale in Mary's account vs. which `Observed` sites cross her seam—requiring **zero redesign** of M1's diff records.

---

### Fork 4: Goal Representation Without English Strings

**Stand:** A goal is a purely structural `VesselGoalSpec` composed of typed clauses and optional probe schedules—zero English labels, zero domain enums, zero floats:

```csharp
namespace Gojo.Encoding.Core.Vessel;

public sealed record VesselGoalProbe(
    IReadOnlyList<VesselTimedEdit> Edits,
    int? Ticks = null);

public enum VesselStructuralPredicateKind
{
    NoWorldRefusals,               // world.Refused (excluding formal open-slot notes) must be empty
    MachineHasActiveFlow,          // At least one active pipe on Machine carries |T[p]| >= MinAmount
    CellNotDirectlyProxiedBy       // ForeignMachine has no taking proxy bound to OwnerMachine.OwnerCell
}

public abstract record VesselGoalClause(int ProbeIndex = 0);

/// <summary>Partial numeric target on one owned/proxied cell. Unmentioned cells stay Unobserved.</summary>
public sealed record VesselCellTargetClause(
    int Machine,
    int Cell,
    int? MinCount = null,
    int? MaxCount = null,
    int? AtTick = null,            // null => evaluate at horizon (or ReachBy/HoldFrom window)
    int HoldFrom = 0,
    int? ReachBy = null,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>Target on a cell's free room (Cap - Count >= MinRoom), used directly for DestinationFull subgoals.</summary>
public sealed record VesselCellRoomClause(
    int Machine,
    int Cell,
    int MinRoom,
    int? ReachBy = null,           // Must achieve >= MinRoom at some tick <= ReachBy
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>4-state ODV word mask target on any L/G/K lane.</summary>
public sealed record VesselWordTargetClause(
    VesselLaneRef Lane,
    int WantMask,
    bool Certain = true,
    int HoldFrom = 0,
    int? ReachBy = null,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>Passage odometer / flow target on one concrete pipe (or any pipe entering a cell).</summary>
public sealed record VesselPassageTargetClause(
    VesselPassageAddress? Passage, // null => any active pipe on Machine
    int Machine,
    int? MinTotal = null,
    int? MaxTotal = null,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>Reuses Core VesselPhase.Check directly.</summary>
public sealed record VesselPhaseGoalClause(
    VesselProjection Projection,
    VesselPhaseContract Contract,
    bool RequireEstablished = true,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>Reuses Core VesselExpectation.Evaluate directly.</summary>
public sealed record VesselExpectationGoalClause(
    VesselProjection Projection,
    VesselExpectationContract Contract,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>Reuses Core VesselExpectation.CheckPassivity directly.</summary>
public sealed record VesselPassivityGoalClause(
    IReadOnlyList<int> ObserverPartPath,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

/// <summary>Purely topological/causal predicate (no English, invariant under renumbering).</summary>
public sealed record VesselStructuralGoalClause(
    VesselStructuralPredicateKind Kind,
    int Machine,
    int? Cell = null,
    int? ForeignMachine = null,
    int MinAmount = 1,
    int ProbeIndex = 0) : VesselGoalClause(ProbeIndex);

public sealed record VesselGoalSpec(
    int Horizon,
    IReadOnlyList<VesselGoalClause> Clauses,
    IReadOnlyList<VesselGoalProbe>? Probes = null,   // null/empty => single baseline probe []
    VesselProjection? ObservedScope = null);          // Optional explicit observation scope
```

**Why this works cleanly across all 4 M1 targets:**
- **Live state-to-goal (Target C):** `VesselPassageTargetClause` (occurrence `t >= 1`) + `VesselCellTargetClause` (custody) + subgoal `VesselCellRoomClause(MinRoom: 1)`.
- **`T3` sibling transformation (Target A):** `VesselPhaseGoalClause` + `VesselExpectationGoalClause` (permanent custody vs. temporary custody with return).
- **Structural/causal repairs (Target B — `B07`, `C03`, `C08`):**
  - `C03`: `VesselCellTargetClause` on buyer receipt cell + `VesselPassivityGoalClause` / `VesselExpectationGoalClause` on the passive escrow auditor.
  - `B07`: `VesselCellTargetClause` on recipient + `VesselStructuralGoalClause(MachineHasActiveFlow, Machine: 0)` + `VesselStructuralGoalClause(CellNotDirectlyProxiedBy, Machine: 0, Cell: 0, ForeignMachine: 1)` (purely structural agency!).
  - `C08`: 2-probe `Probes: [Baseline, IntruderWithheld]` where Probe 0 requires alert activation (`VesselWordTargetClause` / `VesselExpectationGoalClause`) and Probe 1 requires alert quiescence (`VesselWordTargetClause` invariant `No` across `[0..T]`)!

---

### Fork 5: Diff-as-Constraint, Action/Edit Skeleton Library, and Role Binding

**Stand:** A diff **never** acts as an edit directly. Instead, the external `VesselRoleBinder` uses the `VesselGoalDiff` (deficits, excesses, active-flow sites, pressure witnesses, and cross-probe differential lanes) as **hard binding constraints** over a small, domain-independent library of legal `VESSEL-3` edit skeletons, then hands every candidate patch to Core to execute and certify on an isolated fork.

#### Concrete Skeleton Library (`Gojo.EncodingC/Vessel/Planning/VesselSkeletons.cs`)

Every skeleton is domain-independent, parameterized only by integer machine/cell/pipe/landmark/tick indices, and lowers exclusively to legal `VesselEdit`s (`VesselEdits.TryApply` / `VesselAssemble.TryEdit` / `VesselAssemble.Reopen`+`Combine`):

| # | Skeleton | Diff / Pressure Trigger (Constraint) | Lowered `VESSEL-3` Operation(s) |
|---|---|---|---|
| S1 | `CutPipe(m, p, atTick)` | Cell `c` has excess/relapse and active pipe `p` drains `c` (`F[p] > 0`), OR unwanted firing in counterfactual probe. | `cut <p>` (at `@0` for structural repair, or `@t` for timed stop-drain). |
| S2 | `RecruitSpare(m, p, atTick)` | Deficit/room needed at `c`, and dormant spare `P~` connects `c` in the needed direction. | `recruit <p>` at `@atTick`. |
| S3 | `UngatePipe(m, p, atTick)` | `PressureKind.GateClosed` on pipe `p` feeding a deficit/subgoal cell. | `ungate <p>` at `@atTick`. |
| S4 | `AddLocalPipe(m, src, dst, width, gate?)` | Same-machine `(src has stock/excess, dst has deficit or room)` with no active pipe `src -> dst` (e.g., *Giving → Lending* return drop-box, or *Clear → Deliver* drain to free cell/exterior). | `add <src>-<dst> <width> [?<gate>]` (plus optional `gate` on an existing loop-causing pipe if oscillation is detected on fork!). |
| S5 | `RetargetLocalPipe(m, p, newSrc, newDst)` | Active pipe `p` on `m` delivers to a non-goal internal cell while a deficit cell exists on `m`. | `retarget <p> <newSrc>-<newDst>`. |
| S6 | `PlugFormalSlot(m, kind, slot, peer, lane)` | `PressureKind.UnboundFormalProxy` or `UnboundFormalSocket` + compatible exported lane on `peer`. | `plug c<slot> <peer>.<lane>` or `plug K<slot> <peer>.<lane>`. |
| S7 | `AdjustWidth(m, p, w)` | `PressureKind.StarvationOrThroughputShortfall` (`F[p] == p.Width` while source still has stock and target has room & deficit). | `width <p> <w>`. |
| **M1** | **`CrossMachineRouteMacro(srcM, srcPipe?, srcCell, dstM, dstCell)`** | Deficit on `dstM.dstCell` (`dstCell` has no incoming pipe from `srcM`) while `srcM` has an active pipe to an ungoal dead-end cell or an excess source cell. | Atomic ordered fork transaction: (1) if `dstCell` not on `dstM.Port`, `dstM: watch <existing...> c<dstCell>`; (2) if `srcM` has no proxy to that lane, `srcM: cell <dstM>.<lane>`; (3) `srcM: retarget <srcPipe> <srcCell>-<proxy>` (or `add <srcCell>-<proxy> 1`). |
| **M2** | **`CrossMachineGateOnPeerWordMacro(actM, actPipe, peerM, peerMark, wantMask)`** | Multi-probe diff: `actPipe` fires in a probe where it must NOT fire, and `CrossProbeDiffs` identifies a `peerM` landmark `L<peerMark>` whose settled word in the positive probe is disjoint from its word in the negative probe! | Atomic ordered fork transaction: (1) if `L<peerMark>` not on `peerM.Port`, `peerM: watch <existing...> L<peerMark>`; (2) `actM: socket <peerM>.<lane>`; (3) `actM: gate <actPipe> K<new>:<wantMask>`. |
| **M3** | **`InsertActiveHandoffMacro(giverM, srcCell, takerM, takerPipe, takerProxyCell)`** | Structural goal `MachineHasActiveFlow(giverM)` and/or `CellNotDirectlyProxiedBy(giverM, srcCell, takerM)` fails while `takerM` currently pulls directly from `giverM.srcCell`. | Atomic fork transaction: (1) `giverM: cell <cap> 0` (`c_handoff`); (2) `giverM: add <srcCell>-<c_handoff> 1`; (3) export `c_handoff` on `giverM` and rebind `takerM`'s taking pipe to proxy `c_handoff` (using `TryEdit`-safe additive export + new proxy + `retarget`, OR witnessed `Reopen`/leaf-rewire mode when `CellNotDirectlyProxiedBy` forbids retaining the old proxy). |

**Why composite macros `M1`–`M3` are essential (not optional):**
Each of `C03`, `C08`, and `B07` lies across a **zero-gradient structural plateau** (exporting a lane alone or adding a socket/proxy alone produces zero behavioral change on the trace until the final `retarget`/`gate`/`add` closes the circuit). Keeping `M1`–`M3` as domain-independent `VESSEL-3` wiring macros (cross-machine material routing, cross-machine word gating, active handoff staging) lets the role binder cross those plateaus in 1 planner step while every underlying edit still executes strictly through Core!

#### Proposer–Verifier Contract (Axiom 1 Loop)

```csharp
namespace Gojo.EncodingC.Vessel.Planning;

public enum VesselPatchApplyMode
{
    GuardedTryEdit,     // Every edit applied via VesselAssemble.TryEdit (default, strongest seam guard)
    LeafRewire          // Cloned flat VesselMachine list via VesselEdits.TryApply + fresh VesselWorld check
                        // (explicitly opted-in only when replacing a pre-existing bound leaf seam, e.g. B07)
}

public sealed record VesselCandidateProposal(
    string SkeletonId,                            // Diagnostic lens only; never read by verifier
    VesselPatchApplyMode ApplyMode,
    IReadOnlyList<VesselTimedEdit> Edits,
    int? SpawnedByPressureIndex = null);

public interface IVesselCandidateSource
{
    IEnumerable<VesselCandidateProposal> Propose(
        VesselAssembly current,
        VesselGoalDiff diff,
        VesselPlanBudget budget);
}
```

---

### Fork 6: Refusal-Pressure Witness → Subgoal Spawning

**Stand:** Core `VesselDiagnostics.Record` extracts structured, English-free `VesselPressureWitness` records directly from the live `VesselWorld` during a single non-mutating fork run; the external `VesselSubgoalPlanner` translates active witnesses into strictly scoped, cycle-checked subgoals under hard integer budgets.

#### Core Read-Only Diagnostics & Pressure Witness (`Gojo.Encoding/Core/Vessel/VesselDiagnostics.cs`)

```csharp
namespace Gojo.Encoding.Core.Vessel;

public enum VesselPressureKind
{
    DestinationFull,        // Pipe active, gated, step != 0, offer > acc (st.B[p] > 0), dst room == 0
    SourceStarved,          // Pipe active, gated, step != 0, width > offer (st.D[p] > 0), src count < cost
    GateClosed,             // Pipe active, !m.Gated(p, st); BlockingGate identifies first failing gate
    StepZeroOrAmbiguous,    // Pipe active, gated, m.Step(p, st) == 0 (use-word is 0 or multi-bit)
    SpareInactive,          // Pipe is dormant spare (!p.Active && p.Spare)
    UnboundFormalProxy,     // Pipe skipped because endpoint touches C ?
    UnboundFormalSocket,    // Gate reads unbound K ?
    ContestedTaker,         // Pipe skipped due to second foreign taker on same owner cell
    DanglingProxy,          // Proxy points to non-existent or non-cell lane
    JoinContradiction,      // st.A[j] == 0 (agreement join has empty support)
    EditRefused,            // VesselEdits.TryApply / VesselAssemble.TryEdit refused an edit
    StitchRefused           // VesselStitch.Stitch refused a binding
}

public sealed record VesselPressureWitness(
    VesselPressureKind Kind,
    int ProbeIndex,
    int Tick,
    int Machine,
    int? Pipe,
    int? SrcMachine,
    int? SrcCell,
    int? DstMachine,
    int? DstCell,
    int Amount,             // Backpressure B[p], Starvation D[p], or 1 for structural blocks
    int? DstRoom,           // Cap(dst) - Count(dst) at tick start when known
    VesselGate? BlockingGate,
    int? ObservedGateMask,
    string Detail);         // Human diagnostic lens only; planner switches strictly on Kind & integer fields!

public sealed record VesselPipeTickDiagnostic(
    int Flow,
    int Total,
    int Backpressure,
    int Starvation,
    bool Active,
    bool Skipped,
    bool Gated,
    int Step);

public sealed record VesselRunDiagnostics(
    VesselProjectedTrace Trace,
    IReadOnlyList<IReadOnlyList<IReadOnlyList<VesselPipeTickDiagnostic>>> PipeTicks, // [tick][machine][pipe]
    IReadOnlyList<VesselPressureWitness> Pressures);
```

#### Exact Data Flow: Failed Fork → `PressureWitness` → Subgoal Diff → Certified Combined Path

```text
1. Evaluate current assembly against GoalSpec via VesselGoalVerifier.Evaluate (calls VesselDiagnostics.Record)
     └─► Verdict == Satisfied? ──► Certify (optional Relabel/Reorient check) & return Certified!
2. Inspect GoalDiff.Pressures + GoalDiff.Clauses:
     ├─► Ask IVesselCandidateSource[] for direct candidate proposals constrained by GoalDiff
     ├─► Apply each proposal on an isolated fork (Core VesselAssemble.TryEdit / LeafRewire)
     └─► Re-evaluate via VesselGoalVerifier.Evaluate:
           ├─► If any candidate achieves Satisfied ──► return Certified!
           └─► Otherwise collect new PressureWitnesses from best partial candidates
3. Spawn Bounded Subgoals from PressureWitnesses (only if Depth < budget.MaxDepth):
     ├─► DestinationFull(DstMachine, DstCell, DstRoom == 0)
     │     ──► SubgoalKey(DestinationFull, DstMachine, DstCell)
     │     ──► SubgoalSpec: VesselCellRoomClause(DstMachine, DstCell, MinRoom: 1, ReachBy: Horizon - 1)
     ├─► SourceStarved(SrcMachine, SrcCell)
     │     ──► SubgoalKey(SourceStarved, SrcMachine, SrcCell)
     │     ──► SubgoalSpec: VesselCellTargetClause(SrcMachine, SrcCell, MinCount: pipe.Cost, ReachBy: Horizon - 1)
     ├─► GateClosed(Machine, Pipe, BlockingGate)
     │     ──► SubgoalKey(GateClosed, Machine, BlockingGate.Ref)
     │     ──► SubgoalSpec: VesselWordTargetClause(new(Machine, BlockingGate.Ref), BlockingGate.Mask, BlockingGate.Certain, ReachBy: Horizon - 1)
     ├─► UnboundFormalProxy / UnboundFormalSocket
     │     ──► SubgoalKey(kind, Machine, slot)
     │     ──► SubgoalSpec: Bind formal slot to compatible peer lane
     └─► ContestedTaker(OwnerMachine, OwnerCell)
           ──► SubgoalKey(ContestedTaker, OwnerMachine, OwnerCell)
           ──► SubgoalSpec: VesselStructuralGoalClause(NoWorldRefusals)
4. Recurse on SubgoalSpec (with SubgoalKey pushed onto AncestorStack):
     ├─► If SubgoalKey already in AncestorStack ──► PRUNE (cycle prevented!)
     ├─► If subgoal yields certified clearing edits E_sub:
     │     ──► Compose combined edits = E_sub + E_parent on a FRESH fork of original assembly
     │     ──► Re-certify against original GoalSpec (never inherit subgoal verdict!)
     │     ──► If combined fork satisfies GoalSpec ──► return Certified with full SubgoalTrace!
     │     ──► If combined fork exposes a NEW failure (e.g., Relapsed because drain kept draining after delivery!)
     │           ──► Feed that new GoalDiff into next bounded step (e.g., timed cut @t_delivered)!
     └─► If Budget exhausted (Nodes >= MaxNodes or Depth >= MaxDepth or zero admissible proposals):
           ──► Return Honest VesselPlanResult(Status: Unresolved, Cause: BudgetExhausted | NoAdmissibleCandidates, BestDiff, Witnesses).
```

#### Hard Termination & Pure-Integer Ranking Bounds

```csharp
public sealed record VesselPlanBudget(
    int MaxDepth = 3,
    int MaxNodes = 64,
    int MaxCandidatesPerNode = 16,
    int MaxEditsTotal = 6,
    int MaxHorizon = 24,
    bool VerifyInvarianceOnWin = true);

public readonly record struct VesselPlanScore(
    int UnsatisfiedClauses,
    int UnresolvedClauses,
    int TotalDeficit,
    int EditCount) : IComparable<VesselPlanScore>
{
    public int CompareTo(VesselPlanScore o)
    {
        if (UnsatisfiedClauses != o.UnsatisfiedClauses) return UnsatisfiedClauses.CompareTo(o.UnsatisfiedClauses);
        if (UnresolvedClauses != o.UnresolvedClauses) return UnresolvedClauses.CompareTo(o.UnresolvedClauses);
        if (TotalDeficit != o.TotalDeficit) return TotalDeficit.CompareTo(o.TotalDeficit);
        return EditCount.CompareTo(o.EditCount);
    }
}
```
- **Zero floats, zero `System.Math`.**
- **Visited-world deduplication:** `HashSet<(uint WorldRevision, uint GoalHash)>` prevents exploring the same edited assembly twice for the same goal.
- **Ancestor cycle guard:** `ImmutableHashSet<VesselSubgoalKey>` guarantees finite recursion depth (`<= MaxDepth`) with zero oscillation loops.

---

### Fork 7: Forward Compatibility with M2 (Richer Nouns: Affordances + Provenance)

**Stand:** M1 plants **two tiny, zero-bloat seams** that M2 plugs into directly without modifying M1's diff, verifier, or planner:

1. **Candidate Retrieval Seam (`IVesselCandidateSource`):**
   - `VesselSubgoalPlanner` accepts `IReadOnlyList<IVesselCandidateSource>`.
   - In M1, only `StructuralSkeletonSource` is registered (generating legal `VesselEdit`s on the current assembly).
   - In M2, `AffordanceObjectSource` implements the exact same `IVesselCandidateSource`: given a `VesselGoalDiff` (e.g., *"need a container accepting 1 unit of overflow to clear `dstCell`"* or *"need a support holding load 3 without rupture"*), M2 queries its library of quiescent `VESSEL-3` noun profiles (certified by `VesselOutcomeTable` / `VesselRefine` + `VesselDerivation` provenance) by **affordance & history**—never by English name—and emits a `VesselCandidateProposal` (extending the proposal union with `VesselOperators.Nest`/`Combine` attachment proposals alongside edit proposals). M1's planner evaluates, spawns subgoals if blocked, and certifies through Core unchanged!
2. **Replayable Provenance Seam (`VesselDerivation`):**
   - Every certified `VesselPlanResult` records its exact `AppliedEdits` (`IReadOnlyList<VesselTimedEdit>`), `InitialWorldRevision`, `FinalWorldRevision`, and `SubgoalTrace`.
   - For single-machine `@0` structural edits, `VesselPlanResult.ToDerivationSteps()` projects directly onto Core's existing `VesselDerivation` (`VesselPartialIndex.cs:6`), immediately verifiable by `VesselExpectation.Provenance` (`VesselExpectation.cs:399`).

---

## 3. Concrete Walkthrough of the 4 Milestone 1 Test Suites

### Target A — `T3` Sibling Transformation (*Lending ↔ Giving*)

Consider the canonical `C06` (*Lending: temporary custody with return drop-box*) ↔ `C07` (*Giving: permanent custody transfer*) pair:

- **Base `Lending` (`C06`-style, 2 machines or fused 1-machine with return drop-box):**
  - `M0` (giver): `c0 (cap 1, init 1)` stock, `c1 (cap 1, init 0)` handoff (`O c1 c2`), `c2 (cap 1, init 0)` return drop-box; `P0: 0-1 1`; `L0: t0 0`, `L1: n2 0`.
  - `M1` (recipient): `c0 (C 0.0)` takes from handoff, `c1 (cap 1, init 0)` custody, `c2 (C 0.1)` returns to drop-box; `P0: 0-1 1`, `P1: 1-2 1 ?L0:+` (returns 1 tick after holding); `L0: n1 0`, `L1: t0 0`.
- **Direction 1: `Lending → Giving` (minimal 1-edit transformation):**
  - **Inputs:** `Lending` assembly + `GivingGoal` (`Horizon: 6`, `VesselPhaseGoalClause` occurrence `M1.L1` + custody `M1.L0` with `Forbidden: [(No,Yes)]`, plus `VesselExpectationGoalClause` on `M1.L0` `ReachBy: 4` holding `+` through `t6`, plus `VesselCellTargetClause(M0, c2, MaxCount: 0)`).
  - **Initial Diff:** `M1.L0` returns `Deviating (Cause: Relapsed, FirstDeviationTick: 3)` (`M1.c1` drops `1 -> 0` at `t3`); `M0.c2` has `Actual = 1` vs `MaxCount = 0` (`Excess = +1`). `VesselRunDiagnostics` shows `M1.P1` carried `Flow = +1` out of `M1.c1` into `M0.c2` at `t3`.
  - **Role Binding:** Diff constrains skeleton `S1: CutPipe(machine, pipe)` to pipes draining `M1.c1` with nonzero flow → binds exclusively to `M1.P1` (`cut 1 @0`).
  - **Certification:** Fork applies `VesselAssemble.TryEdit(lending, 1, "cut 1")`, runs `VesselGoalVerifier.Evaluate` → `Satisfied`! `RelabelCheck` & `ReorientCheck` pass; original `Lending` untouched.
- **Direction 2: `Giving → Lending` (minimal 1-pipe transformation):**
  - **Inputs:** `Giving` assembly (same as above with `M1.P1` absent, or `M1` without return pipe) + `LendingGoal` (`Horizon: 6`, `VesselPhaseGoalClause` requiring occurrence `M1.L1` + transition `(No,No) -> (Yes,Yes) -> (Yes,No)` so custody is held *and* later relinquished, plus `VesselCellTargetClause(M0, c2, MinCount: 1, ReachBy: 6)`).
  - **Initial Diff:** `VesselPhaseGoalClause` stays at `(Yes, Yes)` (never relinquishes custody); `M0.c2` has `Actual = 0` vs `MinCount = 1` (`Deficit = +1`); `M1.c1` holds `1` unit with zero active outgoing pipes.
  - **Role Binding:**
    - Case A (`M1` already proxies `M0.c2` as `M1.c2`): `S4: AddLocalPipe(M1, src: 1, dst: 2, width: 1)` → `add 1-2 1`! Note the subtle oscillation/timing check: at `t1` `M0.P0` moves `c0->c1`; at `t2` `M1.P0` moves `M0.c1->M1.c1` (`n1=1`, custody `Yes`!); at `t3` `M1.P1` (`add 1-2 1`) moves `M1.c1->M0.c2` (`n1=0`, custody `No`, `M0.c2=1`!). Because `M0.c2` is a drop-box (not `M0.c0`), it never re-sends!
    - Case B (`M1` does NOT yet proxy `M0.c2`): `M1: CrossMachineRouteMacro(srcM: 1, srcPipe: null, srcCell: 1, dstM: 0, dstCell: 2)` exports `M0.c2`, adds proxy on `M1`, adds `1-<proxy> 1`!
    - Case C (single-machine returning directly to `c0` where `P0: 0-1 1` is ungated): Adding ungated `add 1-0 1` oscillates (`1->0->1->0`), so `VesselExpectationGoalClause` catches `Relapsed` on the fork and constrains `S4` to emit either a 1-shot gated `P0` (`gate 0 L_t0:0`) or a separate return cell! **The verifier catches oscillation automatically—no heuristic guesswork.**
  - **Certification:** Certified `VesselPlanResult` with exact 1-pipe edit (`add 1-2 1`) in Case A, `RelabelCheck`/`ReorientCheck` verified.

---

### Target B — Recovering the 3 `A-under` Blind-Bench Repairs (`B07`, `C03`, `C08`)

We analyze all three honestly, including exact hardness and where naive single-edit search fails:

#### B.1 `C03` — *Escrow Settlement With Default Auditor* (`T2`)
- **Defective Program:** Buyer `M0` clears space & authorizes, Seller `M1` ships via `P0: 1-3 1` into `M1`'s *own* internal cell `c3` instead of buyer `M0`'s receipt cell `M0.c2`, while passive default auditor `M2` watches `M0`.
- **English-Free Goal (`VesselGoalSpec`):**
  1. `VesselCellTargetClause(Machine: 0, Cell: 2, MinCount: 1, ReachBy: T)` (buyer's receipt cell receives stock by deadline),
  2. `VesselExpectationGoalClause` on passive auditor `M2`'s conformance lane (`HoldFrom: 0`, must stay `Conforming`),
  3. `VesselPassivityGoalClause(ObserverPartPath: [2])` (auditor `M2` must remain strictly passive!),
  4. `VesselStructuralGoalClause(NoWorldRefusals)`.
- **Diff on Defective `C03`:** Clause 1 fails (`M0.c2`: `Actual = 0`, `Deficit = +1`, zero incoming pipes). Diagnostics show `M1.P0` *did* carry `Total = 1` into `M1.c3` (an unexported internal cell not referenced by any positive goal clause!).
- **Binding & Repair:** Single-edit search would stall on a flat plateau (`watch` alone does nothing; `cell 0.1` alone does nothing). Macro **`M1: CrossMachineRouteMacro(srcM: 1, srcPipe: 0, srcCell: 1, dstM: 0, dstCell: 2)`** binds directly from `(active dead-end pipe M1.P0, deficit cell M0.c2)` and emits the atomic 3-edit sequence:
  1. `(M0, @0, "watch c1 c2")` *(preserves existing lane `0 = c1`, appends lane `1 = c2`)*
  2. `(M1, @0, "cell 0.1")` *(adds material proxy `c_new` bound to `M0` lane 1)*
  3. `(M1, @0, "retarget 0 1-<c_new>")` *(retargets `M1.P0` to deliver into `M0.c2`)*
- **Certification:** All 3 edits pass `VesselAssemble.TryEdit` cleanly (zero existing seam drift!), `M0.c2` reaches `1` on time, auditor `M2` stays `Conforming` and `Passive`! **Difficulty: Moderate (requires composite cross-machine macro `M1`).**

#### B.2 `B07` — *Giving* (`T3`, contrasted with `B06`)
- **Defective Program:** `M0` has `C 1 1` (`c0`), `O c0`, **zero pipes**. `M1` has `C 0.0` (directly proxying `M0.c0`), `C 1 0`, `P 0-1 1` (pulling passively from `M0`).
- **English-Free Goal (`VesselGoalSpec`):**
  1. `VesselCellTargetClause(Machine: 1, Cell: 1, MinCount: 1, ReachBy: T)` (recipient holds stock permanently),
  2. `VesselStructuralGoalClause(MachineHasActiveFlow, Machine: 0, MinAmount: 1)` (transfer agency originates with an active pipe in `M0`),
  3. `VesselStructuralGoalClause(CellNotDirectlyProxiedBy, Machine: 0, Cell: 0, ForeignMachine: 1)` (taker `M1` must not pull directly from `M0`'s private stock `c0`),
  4. `VesselStructuralGoalClause(NoWorldRefusals)`.
- **Brutal Honesty on `B07`'s Core Friction:**
  - As audited in §1.2(5), `VesselAssemble.TryEdit` (`VesselAssembly.cs:256, 264`) **refuses** both `M0: watch c1` (changing existing seamed lane `0`) and `M1: plug c0 0.1` (changing an already-bound proxy).
  - If Clause 3 (`CellNotDirectlyProxiedBy`) is satisfied by ensuring `M1` has *no taking pipe* on `M0.c0` (even if an unused dead proxy `C 0.0` lingers), then `GuardedTryEdit` suffices: `M0: cell 1 0`, `M0: add 0-1 1`, `M0: watch c0 c1`, `M1: cell 0.1`, `M1: retarget 0 2-1` (5 edits).
  - If we want the **minimal canonical 4-edit repair** (`M0: cell 1 0`, `M0: add 0-1 1`, `M0: watch c1`, `M1: plug c0 0.0` — where `M0` *only* exports `c1` and `M1.c0` cleanly proxies `c1` with zero dead proxies), macro **`M3: InsertActiveHandoffMacro`** must run with `ApplyMode = VesselPatchApplyMode.LeafRewire` (or `VesselAssemble.Reopen` → edit → `VesselAssemble.Combine` when a nested witness exists), then re-certify the resulting assembly with `VesselWorld` + `VesselGoalVerifier` + `RelabelCheck`/`ReorientCheck`.
  - **Honest verdict:** `B07` exposes the exact seam-rewiring boundary of `TryEdit`. Designing `ApplyMode` (`GuardedTryEdit` default, explicit `LeafRewire` / `Reopen+Combine` escalation only when a structural goal explicitly requires replacing a bound seam) handles `B07` cleanly **without** weakening `VesselAssemble.TryEdit`'s safety guarantees! **Difficulty: Moderate–Hard (requires macro `M3` + explicit seam-rewire path).**

#### B.3 `C08` — *Guarding (Active Alert-Gated Deterrence)* (`T3`, contrasted with `C09`)
- **Defective Program:** `M0` (guarded passage) has intruder stock & passage pipe `P0` gated on guard socket `K0` (`M1`'s alert), plus passage odometer `L0: t0 0`. `M1` (guard) has its own self-timed token `c0 -> c1` (`P0: 0-1 1`) that fires unconditionally at `t1`, closing `M0`'s gate even if NO intruder ever arrives!
- **English-Free Goal (`VesselGoalSpec` — 2-Probe Counterfactual Reactivity!):**
  - `Probes: [ Probe0: [] (Baseline — intruder present), Probe1: [ (M0, @0, "fill 0 0") ] (Counterfactual — intruder withheld) ]`
  - Clause 0 (`ProbeIndex: 0`): Intruder crosses once (`M0.L0` reaches `+`) AND guard alert latches (`M1.L_alert` reaches `+` by `ReachBy: 4`, holds to `T`) AND second intrusion is blocked (`M0.P0` backpressure or `M0.n_target <= 1`).
  - Clause 1 (`ProbeIndex: 1`): Guard alert **must NOT latch** (`VesselWordTargetClause(M1.L_alert, WantMask: AtMark, HoldFrom: 0)` — invariant `No` across `[0..T]`).
  - Clause 2 (`ProbeIndex: 0 & 1`): `NoWorldRefusals`.
- **Brutal Honesty on Why `C08` Is the Hardest of the 3:**
  1. **Single-run diffs are blind to `C08`:** Probe 0 alone passes 100% on defective `C08`! Only the 2-probe goal exposes the defect (`Clause 1` fails at `t1`: `M1.L_alert` turns `+` even with `M0.c0 == 0`).
  2. **Requires Cross-Probe Differential Lane Discovery:** `VesselGoalVerifier.Evaluate` automatically runs Tier A `VesselDiff.CompareTraces(trace_probe0, trace_probe1, timed: false)` on the failing multi-probe goal. That diff immediately surfaces the **exact separating peer landmarks** on `M0` (specifically `M0.L0`: `+` in Probe 0 vs `{-0,+0}` in Probe 1!).
  3. **Macro `M2: CrossMachineGateOnPeerWordMacro`** binds `(actM: 1, actPipe: 0, peerM: 0, peerMark: 0, wantMask: Plus)` from that cross-probe diff and proposes the atomic 3-edit sequence (all valid under `GuardedTryEdit`!):
     - `(M0, @0, "watch <existing...> L0")` *(if `L0` not already exported)*
     - `(M1, @0, "socket 0.<lane>")` *(adds `K0` reading `M0.L0`)*
     - `(M1, @0, "gate 0 K0:+")` *(gates `M1.P0` on intruder passage!)*
  4. **1-Tick Seam Latency Trap (Caught Honestly by Core!):** Because `VesselWorld.Gather()` delivers socket words at the *end* of the tick, gating `M1.P0` on `K0:+` shifts `M1`'s alert by +1 tick (intruder crosses at `t1` → `M1` gathers `K0:+` end of `t1` → `M1.P0` fires at `t2` → `M0` gathers closed alert end of `t2` → blocks at `t3`). If `M0` had 2 intruders queued back-to-back with width 1 and no 1-tick staging/interlock, a second intruder could slip through at `t2`! Therefore our test fixture and goal horizon must account honestly for `VESSEL-3`'s 1-tick socket relay latency (and if a tight window fails, Core faithfully reports `Deviating` instead of cheating!). **Difficulty: Hardest of the 3 (requires multi-probe goals + cross-probe trace diffing + macro `M2`).**

---

### Target C — Blocked-Destination Multi-Step Subgoal (*Clear → Deliver*)

- **Scene:**
  - `M0`:
    - `c0 (C 1 1)`: payload waiting to be delivered
    - `c1 (C 1 1)`: destination (**currently full / blocked by existing unit!**)
    - `c2 (C 1 0)`: auxiliary clearing cell (capacity 1, empty)
    - `P0: P 0-1 1`: active delivery pipe
    - `P1: P~ 1-2 1`: dormant clearing spare (we test **both** sub-variants: Variant C-Spare where `P1` is a dormant `P~`, and Variant C-Build where no clearing pipe exists yet and `S4: AddLocalPipe` must construct `1-2 1`!)
    - `L0: t0 0` (delivery occurrence odometer), `L1: n1 0` (destination occupancy).
- **Goal (`VesselGoalSpec`, Horizon `6`):**
  - `VesselPassageTargetClause(Passage: (M0, P0), MinTotal: 1)` (genuine delivery crossing must happen!)
  - `VesselCellTargetClause(Machine: 0, Cell: 1, MinCount: 1, HoldFrom: 3)` (destination holds delivered payload through horizon `6` without draining away).
- **Step-by-Step Witness Trace:**
  1. **Depth 0 (Baseline Eval):**
     - `t0..t6`: `n = [1, 1, 0]`, `F[0] = 0`, `T[0] = 0`, **`B[0] = 1`** at every tick `t1..t6`!
     - `GoalDiff`: `Unsatisfied` (`Clause 0`: `T[0] = 0`, `Deficit = 1`).
     - `VesselRunDiagnostics.Pressures` emits: `VesselPressureWitness(Kind: DestinationFull, ProbeIndex: 0, Tick: 1, Machine: 0, Pipe: 0, SrcMachine: 0, SrcCell: 0, DstMachine: 0, DstCell: 1, Amount: 1, DstRoom: 0)`.
  2. **Depth 0 → Depth 1 (Subgoal Spawn):**
     - Direct edits on `P0` cannot fix `DestinationFull` (`P0` is already active, ungated, width 1).
     - Planner maps `DestinationFull(M0, c1, DstRoom: 0)` → pushes `SubgoalKey(DestinationFull, M0, c1)` onto `AncestorStack` → spawns `SubgoalSpec: VesselCellRoomClause(Machine: 0, Cell: 1, MinRoom: 1, ReachBy: 5)`.
  3. **Depth 1 (Subgoal Diff & Binding):**
     - Subgoal diff: `M0.c1` has `Room = 0` vs `MinRoom = 1` (`Deficit = 1`, needs outflow from `c1`).
     - In Variant C-Spare: `S2: RecruitSpare(M0, pipe: 1, atTick: 0)` binds to dormant `P~ 1-2 1` → `(M0, @0, "recruit 1")`.
     - In Variant C-Build: `S4: AddLocalPipe(M0, src: 1, dst: 2, width: 1)` binds `(src = c1, dst = c2 with Room == 1)` → `(M0, @0, "add 1-2 1")`.
     - Subgoal fork run: at `t1`, `P1` moves `c1 -> c2` (`n = [1, 0, 1]`, `Room(c1) = 1 >= 1`) → Subgoal `Satisfied` at `t1`!
  4. **Depth 0 (Combined Certification on Fresh Fork):**
     - Apply clearing edit to fresh clone of original `M0`, run full horizon `t0..t6`:
       - `t0`: `n = [1, 1, 0]`, `T[0] = 0`
       - `t1`: `P1` moves `c1 -> c2` (`n = [1, 0, 1]`, `P0` still saw `room=0` at start of `t1` → `B[0] = 1` at `t1`, `T[0] = 0`)
       - `t2`: `P0` moves `c0 -> c1` (`n = [0, 1, 1]`, **`T[0] = 1`**, `B[0] = 0`!)
       - `t3..t6`: `c2` is now full (`1/1`), so `P1` cannot drain the newly delivered payload out of `c1`! `n1 == 1` holds through `t6`!
     - *(Bonus Variant C-Exterior: if `c2` is exterior `C *`, then `t3` drains the delivered payload (`Relapsed` at `t3`), which triggers a Depth-1 follow-up `S1: CutPipe(M0, pipe: 1, atTick: 2)` so the clearing pipe cuts right after `t1`'s clear, certifying the 2-step timed plan `[recruit 1 @0, cut 1 @2]`!)*
     - **Certified Result:** `VesselPlanStatus.Certified`, full witness chain (`InitialDiff -> DestinationFull -> Subgoal -> ClearingEdit -> CombinedCert`), `WorldRevision` recorded, original assembly byte-identical!

---

### Target D — Honesty & Negative Gates

1. **Partial Projection Honesty (`Unobserved != Unchanged`):**
   - Two-machine assembly (`M0` with `c0, c1`; `M1` with `c0, c1`) where `M0.c1` and `M1.c1` mutate during the run, compared under `VesselProjection([M0.c0, M1.c0])`.
   - Assert: `M0.c1` and `M1.c1` appear **strictly in `diff.Unobserved`**, NEVER in `diff.Unchanged` and NEVER omitted.
   - Assert: An open slot `C ?` reports `OpenSlot`, an unbound/out-of-range lane reports `AbsentRole`, a contested taker reports `Refused`, and two `?` (`AllMask`) word lanes report `Unknown` (NOT `Unchanged`).
2. **Impossible Goal & Exhausted Budget (Zero Confabulation):**
   - Impossible goal: `VesselCellTargetClause(M0, c1, MinCount: 5)` when `M0.Cap[1] == 1` and total system stock is `1` (no `cap`/`fill` cheat in the legal physical skeleton library!).
   - Cycle-inducing deadlock: two mutually full cells with zero free cells/exteriors anywhere in the assembly (`DestinationFull` on `c1` → subgoal needs room in `c1` → only pipe goes to full `c2` → `DestinationFull` on `c2` → cycle guard prunes any loop back to `c1`!).
   - Assert: Planner terminates cleanly within `VesselPlanBudget`, returns `VesselPlanStatus.Unresolved` (`NoAdmissibleCandidates` or `BudgetExhausted`) with retained `VesselPressureWitness`es, never throws, never confabulates a bogus edit.
3. **Renumbering & Reorientation Invariance:**
   - Apply a deterministic cell permutation (matching `VesselVerifier.RelabelCheck`) and a full reorientation flip (matching `VesselVerifier.ReorientCheck`) to Targets A and C (and their projections/goals).
   - Assert:
     - `VesselDiff` produces identical counts of `(Changed, Unchanged, Unobserved, Unresolved)` and identical `VesselPressureKind`s;
     - `VesselSubgoalPlanner` finds an isomorphic certified plan on the permuted/reoriented assembly that passes `VesselGoalVerifier.Evaluate`, `RelabelCheck`, and `ReorientCheck`.
4. **Zero Caller Mutation & Byte-Level Name-Stripping:**
   - Snapshot `VesselText.Write(assembly.Machines, ticks)` before every diff/plan call and assert byte-for-byte equality after.
   - Serialize `VesselStateDiff`, `VesselGoalDiff`, and `VesselPlanResult` (with lens strings stripped/mutated) and assert identical verdicts, integer addresses, edits, and `WorldRevision`s.

---

## 4. Phased Implementation Plan & Falsifiable Acceptance Gates

Zero Layer-1 `VESSEL-3` grammar changes in any stage. Every stage preserves `834 / 834` existing tests (`358` Core + `476` EncodingC) and `36 / 36` blind corpus replay.

### Stage `M1.0` — Core Read-Only Diagnostics & Honest 3-Way Diff (`Gojo.Encoding/Core/Vessel/`)

- **Files to add (0 existing Core files modified, except if 1-line `internal` visibility check is needed—none expected since `VesselWorld.Gid`/`Skip` and `VesselMachine.CapOf` are already `internal` in `Gojo.Encoding`!):**
  - `Gojo.Encoding/Core/Vessel/VesselDiagnostics.cs` — `VesselPressureKind`, `VesselPressureWitness`, `VesselPipeTickDiagnostic`, `VesselRunDiagnostics`, `VesselDiagnostics.Record`.
  - `Gojo.Encoding/Core/Vessel/VesselDiff.cs` — `VesselDiffStatus`, `VesselSiteAddress`, `VesselDiffScope`, `VesselLaneDelta`, `VesselPassageDelta`, `VesselStateDiff`, `VesselTraceDiff`, `VesselDiff.CompareStates`, `VesselDiff.CompareTraces`.
  - `Tests/Gojo.Encoding.Core.Tests/VesselDiffAndDiagnosticsTests.cs` — standalone Core conformance tests.
- **Falsifiable Acceptance Gates:**
  1. `DestinationFull` (`st.B[p] > 0`, `DstRoom == 0`), `SourceStarved` (`st.D[p] > 0`), `GateClosed`, `SpareInactive`, `UnboundFormalProxy`, `ContestedTaker`, and `JoinContradiction` are all extracted structurally **with zero `L b<p> 0` landmarks** and zero refusal-string parsing.
  2. Partial projection test proves changed and unchanged out-of-projection cells both land strictly in `Unobserved` (`Unobserved != Unchanged`).
  3. All 4 unknowns (`AbsentRole`, `OpenSlot`, `Refused`, `Unknown` including `?` vs `?`) stay distinct from `Unchanged` and `Changed`.
  4. `WorldRevision` is preserved and identical across different projections of the same run; diff counts and `VesselPressureKind`s are invariant under cell renumbering and reorientation.
  5. Zero floats, zero `System.Math`, zero caller mutation.
- **Biggest Technical Risk & Early De-Risking:**
  - *Risk:* Duplicating the `VesselProject.Record` stepping loop in `VesselDiagnostics.Record` could drift from `VesselProject.Record`'s exact edit/jump/refusal semantics.
  - *De-risk in `M1.0`:* Extract a tiny `internal` shared step-callback hook inside `VesselProject.cs` (or have `VesselProject.Record` delegate to a single `internal` core runner passing `Action<int, VesselWorld>? onAfterTick`) so `VesselProject.Record` and `VesselDiagnostics.Record` execute the **exact same single tick loop** with zero behavioral divergence!

### Stage `M1.1` — Core English-Free Goal Specification & Multi-Probe Verifier (`Gojo.Encoding/Core/Vessel/`)

- **Files to add:**
  - `Gojo.Encoding/Core/Vessel/VesselGoal.cs` — `VesselGoalSpec`, `VesselGoalProbe`, all `VesselGoalClause` records, `VesselGoalVerdict`, `VesselGoalClauseDiff`, `VesselGoalDiff`, `VesselGoalVerifier.Evaluate`.
  - `Tests/Gojo.Encoding.Core.Tests/VesselGoalTests.cs` — Core goal conformance tests.
- **Falsifiable Acceptance Gates:**
  1. Single-probe state, room, word, passage, phase, expectation, passivity, and structural clauses evaluate cleanly and reuse `VesselPhase.Check`, `VesselExpectation.Evaluate`, and `VesselExpectation.CheckPassivity`.
  2. Multi-probe goal (Baseline + Counterfactual, `C08` shape) automatically populates `CrossProbeDiffs` via `VesselDiff.CompareTraces`, surfacing the exact separating peer landmark without naming any machine/domain.
  3. Unmentioned cells appear in `GoalDiff.UnobservedSites` (never silently treated as target `0`).
  4. `VesselGoalVerifier.Evaluate` is strictly non-mutating and deterministic (`TotalDeficit` pure integer, zero floats).
- **Biggest Technical Risk & Early De-Risking:**
  - *Risk:* Over-broad `CrossProbeDiffs` on multi-machine scenes could explode in size or miss unprojected peer landmarks.
  - *De-risk in `M1.1`:* Automatically project all published + landmark lanes when computing cross-probe diffs between passing and failing probes (bounded to the machines in the assembly, no search), and verify on a 3-machine synthetic fixture that only genuinely separating landmarks are marked `Changed`.

### Stage `M1.2` — External Skeleton Library, Diff-Constrained Role Binder & Single-Step / Macro Repairs (`Gojo.EncodingC/Vessel/Planning/`)

- **Files to add:**
  - `Gojo.EncodingC/Vessel/Planning/VesselSkeletons.cs` — `IVesselCandidateSource`, `VesselCandidateProposal`, `VesselPatchApplyMode`, primitive skeletons `S1`–`S7`, composite macros `M1`–`M3`, and `StructuralSkeletonSource`.
  - `Gojo.EncodingC/Vessel/Planning/VesselRoleBinder.cs` — diff-as-constraint binding rules + fork application helper (`GuardedTryEdit` + explicit `LeafRewire` / `Reopen+Combine`).
  - `Gojo.EncodingC/Vessel/VesselM1RepairTests.cs` — xUnit tests for **Target A** (*Lending ↔ Giving*) and **Target B** (`B07`, `C03`, `C08`).
- **Falsifiable Acceptance Gates:**
  1. **Target A:** Certifies minimal 1-edit `Lending → Giving` (`cut`) and 1-pipe `Giving → Lending` (`add`, catching oscillation on naive return-to-sender forks!).
  2. **Target B — `C03`:** Discovers and certifies the 3-edit cross-machine export/proxy/retarget repair under `GuardedTryEdit` while keeping the passive escrow auditor `Conforming` & `Passive`.
  3. **Target B — `B07`:** Discovers and certifies the active-giver handoff repair satisfying `MachineHasActiveFlow(M0)` + `CellNotDirectlyProxiedBy(M0, c0, M1)` (proving both `GuardedTryEdit` additive mode and `LeafRewire` canonical mode without weakening `TryEdit`).
  4. **Target B — `C08`:** Discovers and certifies the 3-edit intruder-gated alert repair strictly from the 2-probe counterfactual diff (Baseline + Intruder-Withheld), respecting `VESSEL-3` 1-tick socket relay latency.
  5. **Anti-cheat gate:** All 4 tests pass identically after stripping/randomizing all human lens strings and permuting cell indices!
- **Biggest Technical Risk & Early De-Risking:**
  - *Risk:* Macro `M3` (`InsertActiveHandoffMacro` for `B07`) or `M1` (`CrossMachineRouteMacro` for `C03`) accidentally violating existing port lane indices when appending to `O`.
  - *De-risk in `M1.2`:* Write a pure helper `AppendPortLaneEdit(VesselMachine m, VesselRef lane)` that always preserves `m.Port[0..k-1]` verbatim and only appends at index `k`, and unit-test that `VesselAssemble.TryEdit` accepts it on already-stitched multi-machine assemblies.

### Stage `M1.3` — Bounded Refusal-Pressure Subgoal Planner, Target C & Target D Negative Gates (`Gojo.EncodingC/Vessel/Planning/`)

- **Files to add:**
  - `Gojo.EncodingC/Vessel/Planning/VesselSubgoalPlanner.cs` — `VesselPlanBudget`, `VesselPlanScore`, `VesselSubgoalKey`, `VesselSubgoalStep`, `VesselPlanStatus`, `VesselPlanResult`, `VesselSubgoalPlanner.Plan` (bounded search + pressure-to-subgoal rules + ancestor cycle check + fresh-fork combined certification + `ToDerivationSteps()` M2 seam).
  - `Gojo.EncodingC/Vessel/VesselM1SubgoalAndHonestyTests.cs` — xUnit tests for **Target C** (*Clear → Deliver*) and **Target D** (Honesty, Negative, Invariance, Zero-Mutation gates).
- **Falsifiable Acceptance Gates:**
  1. **Target C (all 3 sub-variants):**
     - *C-Spare:* `DestinationFull` (`b0 = 1`) → spawns `CellRoom(c1 >= 1)` → `recruit 1 @0` → re-certifies delivery `t0 = 1` + custody hold.
     - *C-Build:* No spare present → spawns `CellRoom(c1 >= 1)` → `add 1-2 1` into empty `c2` → re-certifies delivery + custody hold.
     - *C-Exterior (Timed):* Clearing into exterior `C *` triggers `Relapsed` after delivery → planner composes 2-step timed plan `[recruit 1 @0, cut 1 @2]` → certified!
  2. **Target D (Honesty & Negative Gates):**
     - Impossible capacity goal (`MinCount: 5` on `cap 1`) returns `Unresolved` with zero confabulation;
     - Mutual-deadlock cycle (`c1` full, `c2` full, no free sink) triggers `AncestorStack` cycle guard and returns `Unresolved` well within `MaxNodes`;
     - Renumbering & reorientation invariance passes on Targets A, B, and C;
     - Zero caller mutation verified via byte-identical `VesselText.Write` on every test;
     - `Gojo.Encoding/Core/Vessel/README.md` updated with the newly promoted Core read/diff/goal contracts; full `dotnet test Gojo.slnx` passes (`834 + new M1 tests`, 0 regressions, 0 warnings in `Vessel/`).
- **Biggest Technical Risk & Early De-Risking:**
  - *Risk:* Branching factor explosion when combining multi-step timed edits (`@0..@T`) with subgoal recursion.
  - *De-risk in `M1.3`:* Restrict timed edit ticks strictly to **witnessed event ticks** (`0`, `FirstFailureTick`, `FirstFailureTick - 1`, and `FirstConformanceTick`) rather than enumerating all `0..Horizon`, keeping branching bounded (`<= MaxCandidatesPerNode = 16`) and deterministic.
