# Milestone 1 Proposal (Claude): Physical-Only Directed Diff & State-to-Goal Path Calculation

**Baseline inspected:** worktree at `2b053548` (`master`), `Gojo.Encoding/Core/Vessel/` (16 files) and
`Gojo.EncodingC/Vessel/` (Stage-3 `VesselProbeGen.cs`, `VesselSegment.cs`, 7 test suites).
**Status labels used below** (canonical prompt §1): *implemented* = in code and tested today;
*proposed* = this plan; *exploratory* = proposed, with an open structural question that M1 itself must settle.

---

## 0. Summary of Stands (one line each, all falsifiable)

1. **Placement:** Certified *reads* (state diff, goal diff, pressure witness, path certificate) go into
   `Gojo.Encoding/Core/Vessel/` as four new **additive** files. The *proposer* (skeleton library, binder,
   bounded planner, subgoal stack) lives in a new experimental namespace `Gojo.EncodingC.Vessel.Plan`
   under `Gojo.EncodingC/Vessel/Plan/`. Zero edits to existing Core files; zero Layer-1 grammar change.
2. **Diff tiers:** One shared lane comparator and one shared status enum. Tier S compares a *value* with a
   *value* (two samples under one projection). Tier G compares a *value* with a *test* (a goal term), lifted
   across time windows and counterfactual probe cases by the **existing** `VesselExpectation` / `VesselPhase`
   evaluators, plus one new structural term family (`VesselFlowTerm`: origin and agency of accepted flow).
3. **Honesty:** `VesselDeltaStatus` has eight members. `Unchanged` is produced **only** when both sides are
   bound, read and equal. Two unread `?` values, or two all-mask words, read `Unobserved`, never `Unchanged`.
   A lane outside the projection is `NotSelected`. It is never a member of the diff.
4. **Goals without strings:** A goal is a list of cases. Each case has probe edits, inert machines, and
   contracts built from existing types (`VesselLaneTest`, `VesselExpectationContract`, `VesselPhaseContract`)
   plus `VesselFlowTerm`. Count thresholds other than "≥ 1" are written as **instrument landmarks**
   (`L n<c> <k>`), whose passivity is certified. The gap is then a native ODV word, not a host integer rule.
5. **Diff as constraint:** An unmet term resolves structurally to an *anchor*: a cell, a pipe or a word
   reference. Its gap word selects which skeleton *effects* qualify (inflow, outflow, enable, condition).
   Only bindings within a bounded locality of the anchor are proposed. Each proposal is executed on a fork and
   certified in Core.
6. **Pressure → subgoal:** Core reads per-tick `B` (refused at the destination), `D` (short at the source),
   gate holds and world skips into a typed `VesselPressure`. The proposer maps each kind to one subgoal key
   `(machine, ref, want)`. Recursion is bounded by depth, fork budget, an ancestor-key cycle check and a
   world-revision visited set.
7. **M2 seam:** a single interface, `IVesselBindingSource`. M1 ships the static library. M2 adds an
   affordance- and provenance-ranked source. M1 adds no M2 fields.
8. **Honest difficulty ranking for Target B:** `C03` is the easiest (2 skeleton steps, 3 edits), then
   `C08` (2–3 steps, with a synonymy class), then `B07`, the hardest (3 steps, 5 edits). `B07`'s defect is
   **invisible to any baseline state diff**. It is detectable only by an agency term or by an inert-receiver
   counterfactual.

---

## 1. Codebase Audit: What Core Gives Us vs. Genuine Gaps

### 1.1 Directly reused (implemented, with exact symbols)

| Need in M1 | Existing symbol (file) | How M1 uses it |
|---|---|---|
| Fork execution with zero caller mutation | `VesselProject.Record` (`VesselProjection.cs`) clones machines (`machines.Select(m => m.Clone())`) and applies `VesselTimedEdit`s at `@0` and `@t` | Every candidate path is certified through `Record`. It is never applied to caller machines. |
| Non-publishing observation | `VesselProjection`, `VesselLaneRef`, `VesselPassageAddress`, `VesselWatch` (`VesselCompare.cs`) | The diff scope *is* a `VesselProjection`. Internal cells are readable without editing `O` lines. |
| Per-tick passage evidence | `VesselPassageSample(Flow, Total)` in `VesselProjectedTrace.PassageSamples` | Passage deltas (crossings counted even when net stock is equal). |
| Run identity | `VesselProject.WorldRevisionOf` (projection-independent FNV), `VesselProject.Revision` | Recorded on both sides of every diff, on every certificate and in the planner's visited set. |
| Typed unknowns | `VesselProjectedValue(Value, Open)`, `VesselLaneValue.Unread`, `VesselTraceRefusalKind {AbsentRole, EditRefused, StitchRefused, OutOfHorizon}`, `VesselProjectedTrace.OpenSlotNotes` vs `.WorldRefusals` | Mapped one-to-one onto `VesselDeltaStatus` / `VesselTermStatus` (§2.3). |
| Value-vs-test reads | `VesselLaneTest`, `VesselPhase.Status`, `VesselPhase.Check` → `VesselPhaseEvidence`; `VesselExpectationContract` (`HoldFrom`, `ReachBy`, `Breach`) and `VesselExpectation.Evaluate(contract, trace)` → `VesselExpectationEvidence` | Goal terms are these contracts, unchanged. |
| Multi-probe contract certification | `VesselRefine.Check(contract, child, probes)` → `Refines / Violated / Unresolved`, `MissingProbe` vs `RefusedProbe` | Shape template for multi-case goals. M1 uses the same "first violating case" discipline. |
| Rival realizations under shared probes | `VesselCandidates.EvaluateCandidates` (`Ran`, `RanWithWorldRefusal`, `AbsentRole`, `StitchRefused`, `EditRefused`, `ShapeMismatch`) | Target A certification: {target sibling, edited source} as rivals. No separation means equivalence under the suite. |
| Outcome reporting for a minimal class | `VesselOutcomeTable.Evaluate` + `VesselSeparation` | Shows where the members of a certified minimal class differ (for example, the two `C08` variants). |
| Edit legality as data | `VesselEdits.TryApply` (plan-then-commit; refusal string; no mutation on refusal); `VesselAssemble.TryEdit` (seam drift, publication change, owner-to-proxy, contested taker) | Repair-regime certifier for assemblies with seams. `TryApply` (through `Record`) for leaf programs. |
| Composition | `VesselOperators.Observe` / `Drive` / `Nest`, `VesselAssemble.OpenSlots`, `VesselPartialSignature` / `VesselOwed` | `OpenSlots` and `VesselOwed` seed `Plug` bindings. Owed formal slots are the cheapest legal binding sites. |
| Invariance harness | `VesselVerifier.RelabelCheck`, `ReorientCheck`, `VerifyMarkdown(check: true)` | All new fixtures must pass them. M1 invariance tests reuse the same permutation and reorientation transport. |
| Raw pressure fields | `VesselMachineState.B[k]` (= offered − accepted), `.D[k]` (= width − offered when the source is finite), `.F`, `.T`; `VesselMachine.Gated`, `Step`, `Word`; `VesselWords.Holds` | Read by the new pressure witness. Already computed every `VesselWorld.Tick()`. |

### 1.2 Genuinely missing today

1. **No 3-way diff object.** `VesselProject.Compare` returns one `VesselComparison` (first divergence plus
   verdict). It does not give per-lane `(Changed, Unchanged, Unobserved)`, and it cannot state "which positions
   were compared". `VesselProjectedValue.TypedKey` makes two unread cells compare equal as strings
   (`"cell:unread"`). A naive diff built on `TypedKey` equality would turn `Unobserved` into `Unchanged`. This is the exact failure the roadmap forbids.
2. **No structured pressure / refusal witness.** `B` and `D` exist in `VesselMachineState`, but only
   `FormatRow` prints them, as text. World refusals reach callers only as English strings
   (`VesselWorld.Refused`). Even `VesselProject.ClassifyRefusals` splits them by **string-prefix match**
   (`"M{mi} pipe {k}:"`). The skip set that causes them (`VesselWorld.Skip`) is `internal`. Gate failure is
   never recorded: an ungated pipe simply produces no move, with `B = D = 0`.
3. **No goal representation for "reach a state".** The contracts exist. What is missing is a container that
   binds contracts to counterfactual cases, *inert machines* (counterfactual withdrawal of a participant,
   lowered on the fork) and instrument landmarks, and that reports a per-term **gap direction**.
4. **No flow origin/agency read.** No current API answers "whose pipe carried the accepted unit into this
   cell" or "whose stock fed it". `B07` and `C03` need exactly these answers (§3.2).
5. **No action-skeleton library, binder or planner.** `VesselProbeGen.Vocabulary` is a *perturbation*
   vocabulary. It is built to separate rivals, not to reach goals, and it contains fiat edits (`FillZero`,
   `FillOne`, ...). These must never be actions (Axiom 5).
6. **No subgoal loop**, budget, cycle check or minimal-class collection.
7. **Bench source texts are not in the repository.** `git ls-files` contains no `bench_key_*` or `packet_*`
   files. `B06/B07`, `C03`, `C06/C07` and `C08/C09` exist only as descriptions in `blind_bench_results.md`
   (Catalogue 3). This is an M1.0 blocker for Target B fidelity (§4, risk R0).

### 1.3 Read-only Core accessor: needed?

**No public accessor is added.** The pressure reader needs `VesselWorld.Skip`, `Gid` and `Cells`, which are
`internal`. Placing the reader inside the `Gojo.Encoding.Core.Vessel` assembly (stand 1) gives it access
without widening any public surface.

*Fallback if reviewers reject new Core files:* one line,
`public IReadOnlyCollection<(int Machine, int Pipe)> SkippedPipes => Skip;`, on `VesselWorld`. The proposer
would then recompute owner resolution from the public `Proxy` and `Port` fields. That duplicates
`Resolve()`'s rule, and it needs a parity test against `World.Refused.Count`.

### 1.4 `VesselProbeGen` / `VesselSegment`

**Both stay untouched** in `Gojo.EncodingC/Vessel/` throughout M1 (roadmap guardrail 3).
- No code is imported into the planner. Its *design patterns* are reused: hard caps refused as data
  (`VesselProbeBudget.Problem()`), and keeping structural outcome splits separate from behavioral splits
  (`VesselStructuralOutcomeSplit`).
- **One read-only use:** M1.3 tests *call* `VesselProbeGen.GenerateAndEvaluate` as an independent
  adversarial audit on Target A. It checks that {edited source, target sibling} admit no separating probe
  within its 12-case budget. If ProbeGen finds a split that M1's own suite missed, M1's suite was too weak.
  The test fails loudly, and that result is evidence about M1, not about ProbeGen.
- `VesselSegment` is not used. Segmentation is not a path-calculation need in M1.

---

## 2. Architecture and Stands on the Seven Forks

### 2.1 Fork 1: Placement and namespace boundary (Axiom 1)

```
Gojo.Encoding/Core/Vessel/            namespace Gojo.Encoding.Core.Vessel      (certifier, no search)
  VesselDiff.cs          NEW  state diff (Tier S) + shared lane comparator + selection read
  VesselGoal.cs          NEW  goal cases, instrument lowering, goal diff (Tier G), flow terms
  VesselPressure.cs      NEW  per-tick pressure / refusal witness read from a fork run
  VesselCertify.cs       NEW  VesselCertify.Path: one path, one goal -> scoped certificate
  (all 16 existing files UNCHANGED)

Gojo.EncodingC/Vessel/Plan/           namespace Gojo.EncodingC.Vessel.Plan     (proposer, experimental)
  VesselSkeletons.cs     NEW  edit classes, regimes, skeleton records, static library
  VesselBinder.cs        NEW  anchor resolution, diff -> constraint -> bounded bindings
  VesselPlanner.cs       NEW  iterative deepening, subgoal stack, budget, cycle check, minimal class
```

**Rule that decides the boundary:** a Core function takes **one** candidate (a path) and returns evidence.
It may loop over ticks, lanes and declared cases. It may **never** enumerate alternatives, rank them or
choose among them. Anything that produces a second candidate belongs in `Plan/`. This is testable: a
reflection test asserts that no Core type in the new files exposes a method returning more than one
`VesselPath`, and that no Core file references `Gojo.EncodingC`.

**Justification.** (a) The witness needs `internal` world fields (§1.3). (b) Diff, goal diff and pressure
are the same family as `VesselProject.Record`, `VesselPhase.Check` and `VesselExpectation.Evaluate`: scoped
reads of one run. (c) The planner is exactly the kind of "new or uncertain mechanism" that AGENTS.md says
should prove itself in an experiment before promotion. (d) M4 will consume the diff shape directly, so it
must sit where M4's Core code can reach it.

*Risk accepted:* Core shape churn. Mitigation: the M1.0 Core files carry only records and pure functions.
Each new record gets conformance tests in `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs`, like
`VesselCoreTests.cs`.

### 2.2 Fork 2: Unified vs. two-tier diff

**Stand: two tiers over one comparator.**

- **Tier S, the state/trace diff.** Compares two *samples*, `(trace, tick)` pairs, under one projection.
  The samples may be in the same run (before/after, `SameWorld == true`) or in two runs (fork vs. original,
  sibling vs. sibling, baseline vs. counterfactual case). Uses: explaining what a step did, the Target A
  constraint, the `C08` sensitivity scan, and future M4 belief staleness.
- **Tier G, the goal diff.** Compares an observed run with a **goal**, that is, *tests* rather than values.
  Each term is evaluated by an existing contract evaluator, or by the new flow term. The result is a per-term
  status plus a **gap word** (which way the anchor must move).

**Exact relationship:** a goal case with one `VesselExpectationContract(Test, ReachBy: t)` on lane `ℓ` is
the Tier-G lifting of the Tier-S comparator, with the "after" value replaced by the set of admissible values
`YesMask`. Both tiers share `VesselDiff.Lane` for the honesty classification (open / unread / all-mask /
refused), so the four unknowns are classified once, in one place. A **structural/behavioral program goal**
(Targets A and B) is *not* a third diff kind. It is a Tier-G goal with several **cases**: baseline plus
counterfactual probes plus inert participants, and optionally `VesselFlowTerm`s. A Tier-S diff between cases
or siblings is used only as **constraint evidence** for the binder. It is never the certificate. This
prevents the "match the trace" overfit: a candidate is certified by contracts, never by trace equality with a
reference. Target A, which has a reference sibling, additionally runs `EvaluateCandidates` as a separate
equivalence certificate.

```csharp
namespace Gojo.Encoding.Core.Vessel;

// ---- Shared comparator vocabulary -------------------------------------------------

/// Eight-way status. "Unchanged" only when both sides are bound, read, and equal.
public enum VesselDeltaStatus
{
    Unchanged,   // both bound + read + equal (cell count equal / word mask equal and not AllMask)
    Changed,     // counts differ, or word supports disjoint
    Narrowed,    // word support after ⊂ before (evidence gained, no contradiction; Axiom 9)
    Widened,     // word support after ⊃ before (evidence lost)
    Unobserved,  // either side unread cell, AllMask word, or overlapping-non-nested supports
    Open,        // either side reads an unbound formal slot (K ? / C ?)
    AbsentRole,  // the lane does not exist in that side's world (trace refused AbsentRole)
    Refused      // that side's run was refused (EditRefused/StitchRefused/OutOfHorizon)
}

/// Direction is an ODV support mask, never a host sign:
/// cells: Bit(After) up, Bit(Before) down, at-bits for equal; words: AllMask (no order claim).
public readonly record struct VesselLaneDelta(
    int Lane,
    VesselDeltaStatus Status,
    VesselProjectedValue? Before,
    VesselProjectedValue? After,
    int Direction);

/// Accepted activity on a selected passage between the two samples. Two runs that end with
/// equal stock but different crossings are kept distinct here (canonical prompt §5.3).
public readonly record struct VesselPassageDelta(
    int Passage,
    int TotalBefore,
    int TotalAfter,
    int Crossings,              // Σ|Flow| over (beforeTick, afterTick]; only for SameWorld
    VesselDeltaStatus Status);

public readonly record struct VesselDiffSide(
    uint WorldRevision,          // VesselProject.WorldRevisionOf: program + horizon + edits
    uint Revision,               // + projection
    int Tick,
    VesselTraceRefusalKind Refusal,
    int WorldRefusals);          // count; the text stays on the trace, never parsed

public sealed record VesselDiffScope(
    VesselProjection Projection, // the ONLY positions compared
    VesselDiffSide Before,
    VesselDiffSide After)
{
    public bool SameWorld => Before.WorldRevision == After.WorldRevision;
}

public enum VesselSelection { Selected, NotSelected }

// ---- Tier S --------------------------------------------------------------------------

public sealed record VesselStateDiff(
    VesselDiffScope Scope,
    IReadOnlyList<VesselLaneDelta> Lanes,
    IReadOnlyList<VesselPassageDelta> Passages)
{
    /// A lane outside the projection is not "unchanged": it was not looked at.
    public VesselSelection Covers(VesselLaneRef lane) =>
        Scope.Projection.Lanes.Contains(lane) ? VesselSelection.Selected : VesselSelection.NotSelected;

    public int Count(VesselDeltaStatus s) => Lanes.Count(l => l.Status == s);
}

public static class VesselDiff
{
    public static VesselStateDiff Between(VesselProjectedTrace before, int beforeTick,
                                          VesselProjectedTrace after, int afterTick);
    public static VesselStateDiff Within(VesselProjectedTrace trace, int fromTick, int toTick)
        => Between(trace, fromTick, trace, toTick);
    /// The single honesty classifier shared with Tier G.
    public static VesselLaneDelta Lane(int lane, VesselProjectedValue before, VesselProjectedValue after);
}
```

`Between` returns `Refused`/`AbsentRole` lanes, not an exception, when the arities or lane kinds differ
(`LaneMeta[i].IsCell`). This mirrors `VesselProject.Compare`'s `Incomparable`, but per lane, so the caller
still sees which positions *were* comparable.

### 2.3 Fork 3: Honest `(Changed, Unchanged, Unobserved)` and `WorldRevision`

**`VesselDiff.Lane` classification (exact order, first match wins):**

| # | Condition | Status |
|---|---|---|
| 1 | either side's trace has `Refusal != null` | `AbsentRole` if `RefusalKind == AbsentRole`, else `Refused` |
| 2 | `before.Open \|\| after.Open` | `Open` |
| 3 | cell lane and (`before.Value.Unread \|\| after.Value.Unread`) | `Unobserved` (**even if both are `?`**) |
| 4 | cell lane, counts equal | `Unchanged`, direction = at-bits |
| 5 | cell lane, counts differ | `Changed`, direction = `Bit(After)` or `Bit(Before)` |
| 6 | word lane and either mask `== AllMask` | `Unobserved` (**even if both are AllMask**) |
| 7 | masks equal | `Unchanged` |
| 8 | masks disjoint (`(a & b) == 0`) | `Changed` |
| 9 | `after ⊂ before` / `before ⊂ after` | `Narrowed` / `Widened` |
| 10 | overlapping, non-nested | `Unobserved` |

A mask of `0` ("nothing possible", canonical prompt §9.7) is a read value, not an unknown. It falls through
to rules 7–8.

**How the four Core unknowns stay distinct:**

| Core unknown (README) | Where it comes from today | Diff status | Goal term status |
|---|---|---|---|
| `AbsentRole` | `VesselTraceRefusalKind.AbsentRole` (lane or passage does not exist) | `AbsentRole` | `AbsentRole` |
| `OpenSlot` | `VesselProjectedValue.Open` / `OpenSlotNotes` | `Open` | `Open` |
| `Refusal` / `EditRefused` / `StitchRefused` / `RanWithWorldRefusal` | `RefusalKind`, `WorldRefusals.Count > 0` | `Refused` (or values kept and `Side.WorldRefusals > 0`; see below) | `Refused` |
| `Unknown` (`Unobserved`) | `VesselLaneValue.Unread`, AllMask, straddling support | `Unobserved` | `Unobserved` |

*World refusals:* a run with a contested taker still produced real values, and the pressure analysis needs
them. Tier S therefore classifies those values normally and records `WorldRefusals > 0` on the side. Tier G,
following `VesselPhase.Check` and `VesselProject.Compare`, never returns `Met` from such a run. Any term
evaluated on it is `Refused`, and the case verdict is `Unresolved`.

**Why this shape prepares M4 without implementing it:**
- An agent's belief account in M4 is a **retained `VesselDiffSide` plus its sampled values**, captured at the
  last observation seam. Its staleness relative to the world is a Tier-S `Between(account, world)` with
  `SameWorld == false`.
- Positions that the agent never selected are `NotSelected`. Positions it selected but could not read are
  `Unobserved`. M4's boundary policy only has to decide **when a seam event refreshes a side**, and every
  status it needs already exists.
- M1 adds **no** observer or agent field and **no** propagation policy. The only M4-facing commitment is that
  `VesselDiffScope` names both revisions and ticks, so "compared against what, when" is always explicit.

### 2.4 Fork 4: Goal representation without English strings

```csharp
namespace Gojo.Encoding.Core.Vessel;

/// Whose material, and whose pipe, an accepted crossing at (Machine, Cell) involved.
/// Direction: Bit(After) = into the cell, Bit(Before) = out of it.
/// CounterpartOwners: the machines that OWN the cell at the other end (origin). Empty = don't care.
/// PipeOwners: the machines whose Pipes list holds the carrying pipe (agency). Empty = don't care.
/// Read from per-tick F[k] with global-cell owner resolution (VesselWorld.Gid/Cells): structure, not names.
public sealed record VesselFlowTerm(
    int Machine, int Cell, int Direction,
    IReadOnlyList<int> CounterpartOwners,
    IReadOnlyList<int> PipeOwners,
    int ReachBy);

/// A passive instrument: one read landmark appended to one machine (edit "landmark <atom> <mark>").
/// Appended, so no existing index moves; never referenced by a gate, so it cannot steer.
public sealed record VesselInstrument(int Machine, string Atom, int Mark);

/// One counterfactual case of a goal. Probe edits use the BASE program's indices (M1 skeletons only
/// append or modify in place, never delete, so base indices stay valid on every fork).
/// InertMachines: every pipe of these machines is cut @0 on the fork AFTER the path's @0 edits
/// (so pipes a repair added to an inert participant are also withheld).
public sealed record VesselGoalCase(
    IReadOnlyList<VesselTimedEdit> Probe,
    IReadOnlyList<int> InertMachines,
    IReadOnlyList<VesselExpectationContract> Expect,
    IReadOnlyList<VesselPhaseContract> Phases,
    IReadOnlyList<VesselFlowTerm> Flows);

public sealed record VesselGoal(
    VesselProjection Projection,             // lanes the contracts index into (instruments included)
    IReadOnlyList<VesselInstrument> Instruments,
    int Ticks,                               // ≤ 24, refused as data otherwise
    IReadOnlyList<VesselGoalCase> Cases);

public enum VesselGoalVerdict { Reached, NotReached, Unresolved }
public enum VesselTermStatus { Met, Unmet, Unobserved, Open, AbsentRole, Refused }

/// Gap: ODV mask of the direction the anchor must move (Bit(After) up / Bit(Before) down /
/// AllMask undetermined), computed by placing the final support against YesMask in VesselWords.Order.
public sealed record VesselGoalTermDiff(
    int Case, int Term, VesselTermStatus Status, int? Lane, int Gap, int? FirstTick,
    VesselExpectationEvidence? Expectation, VesselPhaseEvidence? Phase);

public sealed record VesselGoalDiff(
    VesselGoalVerdict Verdict,            // Reached iff every term in every case is Met
    IReadOnlyList<VesselGoalTermDiff> Terms,
    IReadOnlyList<uint> CaseWorldRevisions,
    uint InstrumentedBaseRevision,
    string Scope);                        // human lens; nothing reads it
```

**Why instruments, not host integer thresholds.** `VesselLaneTest` already distinguishes only `count ≥ 1`
for cells, and set membership for words. A target such as "inbox below 1" or "clock past 2" becomes the
landmark `L n<c> <k>`, so the runtime itself computes the ordered word (`-`, `-0`, `+0`, `+`). The goal is
then a word test, and the **gap is the landmark's own word**. That is the same ODV semantics the machine's
native `G` ledger already uses (`VesselMachine.Judge`: `GWord` is `Bit(After)` / `Bit(Before)` by gap sign).
The meaning of "how far from goal" therefore lives in VESSEL structure (canonical prompt §5.4: encode
unsettled state where structures can read it), not in a C# `if`.

**Instrument passivity is certified, not assumed.** `VesselCertify` records the base program with and
without instruments over the base projection and requires `VesselProject.Compare(..., timing: true)` to
return `Identical`. Otherwise the goal is `Unresolved`, with cause `InstrumentPerturbs`.

### 2.5 Fork 5: Diff as constraint, skeleton library and role binding

**Edit classes and regimes** (`Plan/VesselSkeletons.cs`). The proposer decides which class an edit belongs
to, by its grammar verb. That verb is a VESSEL token, not a domain label.

| Class | `VesselEdits` verbs | Live regime (state→goal, `@t ≥ 1`) | Repair regime (program → contract, `@0`) |
|---|---|---|---|
| **Actuate** | `recruit`, `cut`, `plug` (formal slot only) | ✔ | ✔ |
| **Rewire** | `add`, `spare`, `retarget`, `gate`, `ungate`, `use`, `reverse`, `reorient`, `width`, `cell`, `socket`, `watch` (append-only), `pin`, `agree` | ✘ (refused as `OutsideRegime`) | ✔ |
| **Instrument** | `landmark` (appended, never gated on) | goal-side only | goal-side only |
| **Fiat** | `fill`, `cap`, `mark`, `res`, `goal`, `want`, `invert`, `negate` | ✘ **never an action** | ✘ **never an action** |

Fiat edits remain legal **probe** edits inside `VesselGoalCase.Probe`, for example "lender starts with 2".
They are never path steps: `fill` writes `InitialN` and live `N` directly, bypassing tension (Axiom 5).

**Skeletons.** A skeleton is a role-typed edit template with a **predicted effect**. The prediction is only
used to choose candidates. It is never trusted.

```csharp
namespace Gojo.EncodingC.Vessel.Plan;

public enum VesselEditClass { Actuate, Rewire, Instrument, Fiat }
public enum VesselRegime { Live, Repair }
public enum VesselRoleKind { Cell, Pipe, WordRef, PortWordLane, PortCellLane, Machine }

/// Predicted effect on the bound anchor (slot 0): which direction it pushes a cell, or what it does
/// to a passage. Used only to filter candidates; the fork run is the judge.
public sealed record VesselEffect(int CellPush /*ODV mask*/, bool CreatesPassage, bool RemovesPassage, bool ConditionsPassage);

/// Lens: for people only. Lower: role binding -> concrete (machine, edit) list, or null if inapplicable.
/// Missing: structural precondition still absent (e.g. "socket index needed on machine m"),
/// computed from public fields, NEVER by parsing a refusal string.
public sealed record VesselSkeleton(
    string Lens,
    VesselEditClass Class,
    IReadOnlyList<VesselRoleKind> Slots,
    VesselEffect Effect,
    Func<VesselRoleBinding, IReadOnlyList<VesselMachine>, IReadOnlyList<(int Machine, string Edit)>?> Lower,
    Func<VesselRoleBinding, IReadOnlyList<VesselMachine>, VesselPrecondition?> Missing);

public sealed record VesselRoleBinding(IReadOnlyList<VesselRoleTarget> Targets);
public readonly record struct VesselRoleTarget(VesselRoleKind Kind, int Machine, int Index);
public sealed record VesselPrecondition(VesselRoleKind Kind, int Machine, VesselRef? Needs, VesselRoleTarget? Source);
```

**The static library (11 skeletons, domain-independent).** A *step* is one skeleton application. Edits
are counted separately. Multi-edit skeletons are **grammar-forced bundles only**: a pipe needs an existing
target cell, and a cross-machine pipe needs an exported lane and a proxy. They are not domain idioms.

| # | Skeleton (lens) | Class | Lowers to | Effect |
|---|---|---|---|---|
| S1 | Recruit(pipe) | Actuate | `recruit k` | creates passage |
| S2 | Cut(pipe) | Actuate | `cut k` | removes passage |
| S3 | PlugOwed(slot, peer lane) | Actuate | `plug c<i>\|K<j> m.lane` on a slot from `VesselAssemble.OpenSlots` | creates/conditions |
| S4 | AddPipe(src, dst[, gate]) | Rewire | `add a-b w [?ref:set]` | inflow to dst / outflow from src |
| S5 | AddPipeToFreshCell(src) | Rewire | `cell <cap> 0` ; `add src-new 1` (2 edits) | outflow from src |
| S6 | Retarget(pipe, newEnd) | Rewire | `retarget k a-b` | moves a passage end |
| S7 | GateOnWord(pipe, wordRef, set) | Rewire | `gate k ref:set` | conditions passage |
| S8 | Ungate(pipe) | Rewire | `ungate k` | unconditions passage |
| S9 | SeamCell(owner cell → taker machine) | Rewire | owner: `watch <existing lanes…> c<i>` (append) ; taker: `cell m.<newLane>` (2 edits) | makes a cross-machine passage possible |
| S10 | SeamWord(owner word → reader machine) | Rewire | owner: `watch … <ref>` (append) ; reader: `socket m.<newLane>` (1–2 edits) | makes a word readable |
| S11 | ExportPassageWord(pipe) | Rewire | `landmark t<k> 0` ; `watch … L<new>` (2 edits) | makes an occurrence readable |

`watch` is always lowered **append-only**: existing lanes keep their positions. `VesselAssemble.TryEdit`
refuses any change to a seamed publication, and append-only lowering makes such refusals structurally
impossible rather than merely caught.

**Anchor resolution (binder step 1).** Every unmet term or pressure event becomes an anchor, using only
public structure:
- cell lane `M_m.c_i` → `Cell(m, owner(i))`, following `Proxy[i]` → `Port[lane]` to the owner cell;
- landmark lane on atom `n<i>` → `Cell(m, i)`; on `t<k>`/`f<k>`/`b<k>`/`d<k>` → `Pipe(m, k)`; on a path
  landmark `@i` → `Cell(m, i)`;
- socket lane `K_j` → `Sockets[j]` → peer `Port[lane]` → recurse, with depth ≤ 3;
- flow term → `Cell(m, c)` plus the required owner sets.

**Constraint (binder step 2).** The gap word picks admissible effects:

| Anchor | Gap | Admissible skeletons |
|---|---|---|
| Cell | `+` (needs more) | S4 / S6 / S9 with dst = anchor; S1 / S8 on existing pipes into the anchor |
| Cell | `-` (needs less) | S4 / S5 / S6 with src = anchor; S1 / S8 on pipes out of it |
| Pipe (occurrence must happen) | `+` | S1 / S8 on the pipe; else subgoal from its pressure (§2.6) |
| Pipe or word (occurrence must not happen in a case) | `-` | S2 / S7 on the pipe, with wordRef drawn from the **sensitivity set** below |
| Flow term (origin/agency unmet) | — | S4 / S5 / S6 / S9 where the carrying pipe's owner, or the counterpart cell's owner, is in the required set |

**Sensitivity set (diff-as-constraint for conditioning).** For a goal with ≥ 2 cases, the binder runs
`VesselDiff.Between(caseA_trace, t, caseB_trace, t)` over the **published word lanes of all machines** for
every `t` before the first unmet tick. Word lanes that read `Changed` between the cases are causally
downstream of the case's intervention. They, and only they, are candidate `wordRef`s for S7, made readable
through S10/S11 if not already socket-readable. Because this set is computed by running, not authored, it
cannot smuggle an answer. It can only say what the world shows to be sensitive.

**Locality bound.** Candidate src/dst cells are limited to the anchor's machine, the machines seamed to it
(through `Proxy` or `Sockets`), and one fresh cell (S5). Widening to two hops is a separate, budgeted retry
that is recorded in the plan trace. Bindings are enumerated in a **canonical role order**: (machine index,
then structural role signature `VesselPartialSignature`, then index). The planner collects **all** certified
paths of minimal step count, so index-order effects cannot change *which class* is found. This is checked
by the relabel test (§3.4).

**Execution and certification (inside Core).**

```csharp
namespace Gojo.Encoding.Core.Vessel;

public sealed record VesselPath(IReadOnlyList<VesselTimedEdit> Steps);

public sealed record VesselPathCertificate(
    VesselGoalVerdict Verdict,
    VesselPath Path,
    VesselGoalDiff Goal,
    IReadOnlyList<VesselPressureTrace> Pressure,  // one per case
    int? RefusedStep,                              // index into Path.Steps; structural, not text
    VesselTraceRefusalKind Refusal,
    uint BaseWorldRevision,
    IReadOnlyList<uint> PathWorldRevisions,        // per case
    bool CallerUntouched);                         // VesselText.Write + State refs identical before/after

public static class VesselCertify
{
    /// Exactly one path. Never enumerates, ranks, or repairs. Clones via VesselProject.Record.
    public static VesselPathCertificate Path(IReadOnlyList<VesselMachine> machines, VesselPath path, VesselGoal goal);
}
```

For assemblies whose witness carries seams, `Plan/` first checks every `@0` step with
`VesselAssemble.TryEdit` (seam drift, contested takers), and uses `TryEdit`'s refusal as the structural
reason. Leaf programs go straight to `Record`. Its `@0` `TryApply` refusal becomes
`Refusal = EditRefused` with `RefusedStep` set. Contested takers then appear as `WorldRefusals`, and the
certificate verdict is `Unresolved`, never `Reached`.

### 2.6 Fork 6: Refusal-pressure witness → subgoal spawning

```csharp
namespace Gojo.Encoding.Core.Vessel;

public enum VesselPressureKind
{
    BlockedByRoom,        // B[k] > 0 and destination room at tick start == 0      ("full destination")
    RoomContested,        // B[k] > 0 and room > 0 (in-rotor gave it to another pipe)
    ShortAtSource,        // D[k] > 0 (source count < cost)
    GateUnmet,            // active pipe whose Gated(...) was false at tick start; first failing gate recorded
    SkippedContested,     // (mi,k) ∈ Skip because another machine already takes the owner cell
    SkippedDangling,      // proxy endpoint reads nowhere (Gid null, not formal)
    SkippedOpenSlot       // touches an unbound formal proxy: an Open slot, NOT a refusal
}

public readonly record struct VesselPressure(
    int Tick, int Machine, int Pipe, VesselPressureKind Kind,
    int Amount,                       // B, D, or 0
    int? OwnerMachine, int? OwnerCell,// the resolved owner of the cell under pressure (dst or src)
    int? Room,                        // cap − n at tick start (dst), when finite
    int? GateIndex, VesselRef? GateRef, int? GateSupport, int? GateWant, bool? GateCertain,
    int? RivalMachine);               // existing taker for SkippedContested

public sealed record VesselPressureTrace(
    IReadOnlyList<VesselPressure> Events,
    int Horizon, uint WorldRevision,
    VesselTraceRefusalKind Refusal);

public static class VesselPressureRead
{
    /// Steps its own clone of the world (like VesselProject.Record) and samples gate holds on the
    /// pre-tick state, B/D/F on the post-tick state, and Skip/Gid once after Resolve (re-sampled after
    /// any timed edit, since TryApply calls Reresolve). Never reads VesselWorld.Refused strings.
    public static VesselPressureTrace Record(IReadOnlyList<VesselMachine> machines, int ticks,
                                             IReadOnlyList<VesselTimedEdit>? edits = null);
}
```

**Pressure → subgoal mapping** (`Plan/VesselPlanner.cs`; every row produces a `VesselSubgoalKey`, never text):

| Pressure | Subgoal (key `(machine, ref, want)`) | Goal lowered as |
|---|---|---|
| `BlockedByRoom` on pipe `k`, owner `(m, c)`, width `w` | `(m, n<c>, Before)`: count below `cap − w + 1` | instrument `L n<c> (cap−w+1)` on `m`, `Expect(YesMask = {-}, ReachBy = t_retry − 1)` |
| `RoomContested` | same key as above, and the rival inflow pipe is a candidate for S2/S7 | same |
| `ShortAtSource` on pipe `k`, owner `(m, c)`, cost `q` | `(m, n<c>, After)`: count ≥ q | instrument `L n<c> (q−1)`, `YesMask = {+}` |
| `GateUnmet` gate `(ref, want)` on machine `m` | `(m, ref, want)` | word test on `ref`; if `ref` is a socket, the anchor recurses to the peer's published word (≤ 3 hops) |
| `SkippedContested` (rival `r`) | `(r, pipes-on-owner-cell, cut)` **only if `r` ∈ actor set** | else terminal `OutsideActorScope` (the hook for M4/W-social) |
| `SkippedDangling` | none: terminal `Refused` (structurally broken, no subgoal) | — |
| `SkippedOpenSlot` | `(m, slot, bound)` → S3 PlugOwed candidates only | — |
| `EditRefused` at step `i` (certifier) | none: the binder's `Missing` precondition should have caught it. Recorded as an `EditRefused` node; a refusal that `Missing` did not predict is itself a test failure in M1.2 | — |

**Bounded loop:**

```
Plan(world, goal, regime, actors, budget):
  c0 = Certify(world, [], goal)
  if c0.Reached → Certified(AlreadyReached, path = [])            // zero edits; never "improve" a met goal
  if any term Unobserved/Open/AbsentRole in every case → Unresolved(GoalUnobservable)
  for d in 1..budget.MaxSteps:                                     // iterative deepening on skeleton steps
    for P in frontier[d-1] (canonical order):
      anchors = Anchors(Certify(P).Goal, Certify(P).Pressure)
      for b in Bind(anchors, regime, actors, budget.MaxBindingsPerAnchor):
        P' = P ⊕ Lower(b)
        if Revision(P') ∈ visited → skip (VesselProject.WorldRevisionOf of fork + edits)
        cert = Certify(P'); forks++; if forks > MaxForks → Unresolved(BudgetExhausted, frontier sizes)
        if cert.Reached → class[d].Add(cert)
        else if cert has blocking pressure p and subDepth < MaxSubgoalDepth:
          key = Key(p); if key ∈ ancestors(P') → node.Cause = Cycle; continue
          sub = Plan(fork(P'), SubGoal(key), regime, actors, budget with remaining forks, subDepth+1)
          for s in sub.MinimalClass: Q = Interleave(P', s.Path); cert = Certify(Q); forks++ ...
    if class[d] non-empty → Certified(class[d])                   // the FULL minimal class, not a winner
  → Unresolved(DepthExceeded | NoLegalAction)
```

`VesselPlanBudget(MaxSteps: 4 live / 5 repair, MaxSubgoalDepth: 3, MaxForks: 256, MaxBindingsPerAnchor: 16,
MaxTicks: 24)`. Any argument outside these caps is **refused as data** (`Problem()`, as in
`VesselProbeBudget`) and never silently widened. Interleaving rule for the live regime: subgoal steps take
ticks strictly before the parent's retry tick. For the repair regime all steps are `@0` and order is
preserved. An action that undoes an earlier step on the same path, such as `cut k` after `recruit k`, is
allowed only when a later pressure event in the **certified** run justifies it (the relapse case, §3.3 C2).
It is recorded in the node.

```csharp
namespace Gojo.EncodingC.Vessel.Plan;

public readonly record struct VesselSubgoalKey(int Machine, VesselRef Ref, int Want);
public enum VesselPlanOutcome { Certified, Unresolved, Refused }
public enum VesselPlanCause { None, AlreadyReached, BudgetExhausted, DepthExceeded, NoLegalAction,
                              Cycle, OutsideActorScope, OutsideRegime, GoalUnobservable, GoalRefused, InstrumentPerturbs }

public sealed record VesselPlanNode(int Id, int? Parent, VesselPath Path, VesselGoalVerdict Verdict,
                                    VesselPressure? Blocking, VesselSubgoalKey? Spawned, VesselPlanCause Cause);

public sealed record VesselPlanResult(
    VesselPlanOutcome Outcome, VesselPlanCause Cause,
    IReadOnlyList<VesselPathCertificate> MinimalClass,
    IReadOnlyList<VesselPlanNode> Trace,       // every fork tried, including failures
    int ForksUsed, VesselPlanBudget Budget);
```

### 2.7 Fork 7: Forward compatibility with M2 (richer nouns)

```csharp
namespace Gojo.EncodingC.Vessel.Plan;

/// Where the binder gets candidate role targets for an anchor. M1: VesselStaticBindingSource
/// (structural locality + canonical order). M2: an affordance-profile source that ranks the
/// same targets by recorded VesselOutcomeTable / VesselRefine probe profiles and
/// VesselDerivation provenance; it may only REORDER or FILTER, never invent a target.
public interface IVesselBindingSource
{
    IEnumerable<VesselRoleBinding> Candidates(VesselSkeleton skeleton, VesselAnchor anchor,
                                              IReadOnlyList<VesselMachine> fork, VesselRegime regime);
}
```

That is the whole seam: no `Affordance` or `Provenance` fields, and no "object" type in M1. M2 retrieves
*sub-assembly ranges* (`VesselPartRange`) as nouns. In M1, a binding target is a raw role handle
(`VesselRoleTarget`). M2 will wrap ranges into targets through the same interface. M1 has to hold one
invariant for M2's sake: **no planner decision may depend on anything other than the binding order this
interface yields and the certificates Core returns.** A test swaps in a shuffled source and asserts that the
same minimal class comes back (§3.4 D3b).

---

## 3. Concrete Walkthroughs of the Four M1 Test Suites

> **Fidelity note.** The bench texts for `B06/B07/C03/C06/C07/C08` are not in the repository (§1.2 item 7).
> The programs below are **illustrative reconstructions** written from Catalogue 3 and Phase-B readings.
> They are written so that their logic is checkable by hand. In M1.0 each one is either replaced by the
> verbatim sealed text or labelled `reconstruction` in `m1_fixtures.md`. Either way it must pass
> `VerifyMarkdown(check: true)` before any planner test reads it. Exact landmark words are re-verified there.

### 3.1 Target A: `T3` sibling transformation (Lending ↔ Giving)

**Fixtures (minimal pair).** In `Giving`, delete the `P 1-0 …` return line and the `L t2 0` line from `Lending`.

```vessel
V 3
T 10
M
C 1 1
L n0 0
O c0 L0
M
C 0.0
C 1 0
C *
C 4 0
P 0-1 1 ?L1:-,-0,+0
P 2-3 1
P 1-0 1 ?L0:+
L n3 2
L t0 0
L n1 0
L t2 0
```

Roles: M0 = lender/giver (`c0` stock). M1 = borrower/receiver: `c0` is the proxy of the lender's stock,
`c1` is custody, `c2`/`c3` is a hold clock, `P0` is a one-shot take (closed once its odometer `L1` reads `+`),
and `P2` is the return, gated on the clock passing 2. **Shared projection** `π = [M0.L0 (lender holds),
M1.L1 (take odometer), M1.L2 (custody)]` plus passage `M1.P0`. Both siblings define these indices. The
return odometer `L3` exists only in Lending and is **not** in `π`.

**L → G (remove the return).**
1. Goal = Giving's *contract*, not its trace. Case 0 (baseline): `Expect(M1.L2 custody, YesMask={+,+0}, HoldFrom = t_take+1)`
   (custody is kept). Case 1 (probe `fill 0 0 @0` on M0's base index: nothing to lend): custody never
   `Yes`. Lending fails case 0 with `Relapsed` at the return tick `t_r`. Gap on `M1.L2` = `Bit(After)`;
   anchor = `Cell(M1, c1)`, "must not lose stock".
2. Constraint: the anchor's outflow pipes are `{M1.P2}`. The Tier-S diff Lending-vs-Giving at `t_r` shows
   `M0.L0` and `M1.L2` both `Changed`, and the passage evidence shows flow on `M1.P2` only in Lending.
   Admissible: S2 `Cut(M1.P2)`, S7 `GateOnWord(M1.P2, …)` and `width 2 0`. The last is Rewire, and it is
   *also* certified.
3. Certificates: `[cut 2 @0]` → Reached (1 step, 1 edit). `[width 2 0]` → Reached. The minimal class has 2
   members.
4. Equivalence certificate: `VesselCandidates.EvaluateCandidates({Giving, Lending+cut}, probes={baseline,
   fill lender 0, receiver inert}, ticks)`. Every `Untimed[p]` and `Timed[p]` separation is `null`, and every
   row is `Ran`.
5. **Structural residue, reported and not hidden:** `VesselPartialSignature` differs. The edited Lending has
   `DormantSpares + 1` (a cut pipe is written as a trigger-less spare by `WriteMachine`) and keeps landmark
   `L3`. The certificate says "behaviourally equivalent under this suite". It never says "identical program".

**G → L (add the return).** Gap on `M0.L0` = `Bit(After)` after `t_r`. Anchor = `Cell(M0, c0)` inflow, and
also `M1.c0` (the proxy of the same owner cell). Inflow skeletons into the owner cell: S4
`AddPipe(M1.c1 → M1.c0[proxy])`. The source is drawn from the diff: `M1.L2` custody reads `Changed`, `-`.
The gate is drawn from the **sensitivity set**: word lanes of Giving whose value first changes at
`t_r − 1`, which here is `M1.L0` (the clock passes 2). Candidate: `add 1-0 1 ?L0:+` → Reached. **1 step,
1 edit.** One-taker check: `M1` already takes `M1.c0`, so a second pipe *of the same machine* is legal.
`VesselWorld.Resolve` only refuses takers from a different machine.

**Asymmetry test (falsifiable).** Use a second, *natural* Giving that has no clock (no `c2`, `c3`, `P1` or
`L0`). G → L then needs `cell * ; cell 4 0` (S5-like) plus `add` clock plus `landmark n<new> 2` plus a gated
`add`. That is ≥ 4 steps, which hits `MaxSteps = 5` in the repair regime. **Prediction:** L → G is always
1 step. G → L is 1 step on the minimal pair, and either 4–5 steps or `Unresolved(DepthExceeded)` on the
natural pair. "The 1-pipe transformation" is true only when the siblings share their timing substrate. That
finding is recorded, not hidden.

**ProbeGen audit:** `VesselProbeGen.GenerateAndEvaluate` on {Giving, Lending+cut} with hand-written
`VesselProbeRoles` → every pair `Unresolved` ("not split within budget"). On {Giving, Lending} → split.

### 3.2 Target B: Recovering the three `A-under` repairs (`B07`, `C03`, `C08`)

**Anti-smuggling rules (enforced by test, M1.3):**
- (R1) A goal names only role lanes that **exist in the defective program**, plus instruments.
- (R2) Goals are produced by **three reusable templates**: *Delivery*, *GiverOriginatedTransfer* and
  *CausalTrigger*. Each template takes role handles. Each template is also run on (a) a non-bench control
  where it is already `Reached` with zero edits (for example, `seamed-deliver` from `stage0_delivery_fixtures.md`
  for *Delivery*), and (b) a control where it is unsatisfiable within the regime (it must return
  `Unresolved`, never a fabricated path).
- (R3) The planner returns the **whole minimal class**. The test asserts that the catalogue repair is a member
  and that every member is certified. It does not assert that the catalogue repair is the only member.
  Extra members are logged as a `SYN` class, or as evidence that the goal is under-specified.
- (R4) Bench IDs and domain words appear only in test names and fixture headings. Neither is read by any code.

#### `C03`: Escrow delivery landed in the seller's own cell (expected easiest)

Reconstruction: `M0` (buyer) has a payment cell and a receipt cell `c_r` that is not exported. `M1` (seller)
has stock `c_s` and `P 1-3` moving it into its **own** `c3`. A passive auditor may read `M0` lanes.

*Delivery* template (roles: recipient cell `(M0, c_r)`, supplier `M1`, deadline `t_d`):
- Case 0 (baseline): `Expect(M0.c_r, YesMask: count ≥ 1, ReachBy: t_d)`, plus
  `VesselFlowTerm(M0, c_r, into, CounterpartOwners=[M1], PipeOwners=[], ReachBy: t_d)` ("the unit came
  from the supplier's stock"), plus any passive auditor `G` lanes that were `Conforming` on the defective
  program, kept as `HoldFrom 0` (pre-existing promises are not broken).
- Defective: `c_r` is never ≥ 1 → `Unmet`, gap `+`. The flow term is `Unmet`.

Why the flow term is required, honestly: without it, `AddPipe(M0.payment → M0.c_r)` satisfies "receipt ≥ 1"
with the buyer's own money. That is exactly the cheat R3 would expose. With it, origin must be `M1`.

Binding: anchor `Cell(M0, c_r)` inflow, with counterpart owner `M1`. A cross-machine inflow needs a seam
(`c_r` is not exported), so the `Missing` precondition is `PortCellLane(M0, c_r)` plus a proxy on `M1`.
That gives S9 `SeamCell(M0.c_r → M1)`, lowered as `M0: watch <old lanes> c_r` and `M1: cell 0.<new>`. Then
S6 `Retarget(M1.P0: 1-3 → 1-<proxy>)`. **2 steps, 3 edits, `@0`**. This matches the catalogue repair
("`O c1 c2`, `C 0.1`, `P 1-<proxy>`"). An expected second class member is S4 `AddPipe(M1.c_s → proxy)` with
the old `P 1-3` left in place. Whether it certifies depends on whether `c_s` still has stock for both pipes.
Either way the outcome is logged.

Risk specific to `C03`: if the auditor is stitched to `M0`'s port by index, a non-append `watch` would be
refused by `TryEdit` ("edit changed a seamed publication"). Append-only lowering avoids this by
construction. A test asserts that `TryEdit` accepts the S9 lowering on the stitched assembly.

#### `C08`: Guard self-timed instead of intruder-triggered (middle)

Reconstruction: `M0` (intruder) has a passage pipe and exports its passage word on lane 1 (`L0`, an `L t<k> 0`
odometer). `M1` (guard) has an alert pipe `P0` gated on its own token/timer. The alert fires whether or not
the intruder passes.

*CausalTrigger* template (roles: cause passage `(M0, P_k)`, effect lane `M1.L_alert`, window `w`):
- Case 0 (baseline): `VesselPhaseContract(Occurrence = M0 passage odometer, Consequent = alert)` must be
  `Established`, and `Expect(alert, ReachBy: t_pass + w)`.
- Case 1 (probe `cut k @0` on M0, so the cause is withheld): `Expect(alert NOT yes, HoldFrom 0)`.
- Case 2 (probe `cut k @0 ; recruit k @t_late`, so the cause is delayed): the alert holds No before
  `t_late`, and reaches Yes by `t_late + w`.
- Defective: case 1 is `Unmet` (the alert fires anyway), gap `Bit(Before)` on the alert lane. Anchor =
  `Pipe(M1, P0)`, which "must not run in this case".

Binding: S2 `Cut` fails case 0 (certified `NotReached`, logged). S7 `GateOnWord(M1.P0, ref)` draws `ref` from
the **sensitivity set**: `VesselDiff.Between(case0, case1)` over all published word lanes before the
defective alert tick. Only `M0` port lane 1 (the passage word) reads `Changed`. `M1` cannot read it yet, so
the `Missing` precondition is `Socket on M1 reading 0.1`. That gives S10 `SeamWord`, lowered as
`socket 0.1` (M0 already exports it). Path: `[M1 socket 0.1 @0, M1 gate 0 K0:+ @0]`.

**Honest expectation:** the result is a **2-member synonymy class** over a 2–3 step search:
- (i) `socket + gate` (2 steps). Gates conjoin (`VesselEdits` `gate` *adds* to `Gates`), so the alert needs
  **timer AND intruder**. It certifies only if the self-timer has opened by `t_pass`. In case 2 with
  `t_late` after the timer's window closes, it fails, `NotReached` with `GateUnmet` on the timer gate.
- (ii) `ungate 0 ; socket 0.1 ; gate 0 K0:+` (3 steps). This is the catalogue repair (replacement).

Case 2 is what separates them. If (i) survives case 2, the class has two members, and `VesselOutcomeTable`
shows where they would separate. If the passage word were **not** exported, S11 `ExportPassageWord` adds one
step (→ 3–4).

#### `B07`: Giving read as passive withdrawal (expected hardest)

Reconstruction: `M0` (giver) has **zero pipes** and stock `c0`, exported. `M1` (receiver) has proxy `C 0.0`
and a delayed pull `P 0-1 1 ?L…`.

**Why it is hardest, stated plainly:** on the baseline run, the defective and the intended program reach
**the same end state**: the giver's stock goes 1 → 0 and the receiver's custody 0 → 1. Every Tier-S
baseline diff and every baseline-only goal reads `Reached` on the defective program. The defect is *who
acts*, which a state diff cannot see. Two independent formulations are required, and a test checks that they
agree (falsifiable):
- **(a) Agency term:** `VesselFlowTerm(M0, c0, out-of, CounterpartOwners=[], PipeOwners=[M0], ReachBy: H)`.
  The pipe that drains the giver's stock must belong to the giver. Defective: the only out-flow pipe is
  `M1.P0` → `Unmet`.
- **(b) Inert-receiver counterfactual:** case 1 with `InertMachines=[M1]`: `Expect(instrument L n0 1 on M0,
  YesMask={-}, ReachBy: H)`. The giver's stock must still leave the giver's stock cell while the receiver
  does nothing. Defective: stock stays → `Unmet`, gap `Bit(Before)`.
- Case 0 (baseline) keeps `Expect(M1 custody, count ≥ 1, ReachBy: H)` and the origin flow term
  (`CounterpartOwners=[M0]` on `M1.c1` into).

Search (repair regime, `TryEdit`-compatible lowering):
1. Anchor `Cell(M0, c0)` outflow, with agency `M0`. M0 has no second cell → S5
   `AddPipeToFreshCell(M0.c0)` = `cell 1 0 ; add 0-1 1`. Case 1 is now `Met` (the unit moves into M0's new
   `c1`).
2. Re-certify: case 0 is now `Unmet`. The giver pushes at tick 1, and the receiver's delayed pull meets an
   empty `c0`. Pressure: `ShortAtSource` on `M1.P0` (`D > 0`) at the pull tick. Subgoal `(M1-proxy owner
   M0.c0, After)` conflicts with step 1, which is a **cycle** (the ancestor key is `M0.c0` outflow).
   It is rejected as `Cycle`, and the binder falls back to the anchor `Cell(M1, c1)` inflow with
   `CounterpartOwners=[M0]`. The new candidate source is `M0.c1`, which is not exported. So:
3. S9 `SeamCell(M0.c1 → M1)` = `M0: watch c0 c1 ; M1: cell 0.1`, then S6 `Retarget(M1.P0: 0-1 → <newProxy>-1)`.
   (Rebinding the existing proxy with `plug c0 0.1` is refused by `TryEdit` as "edit changed a bound seam".
   Adding a new proxy is accepted. This is why the lowering is longer than the catalogue's one-liner.)
4. **Certified: 3 steps, 5 edits.** This is under the repair cap of 5 steps, but it is the deepest of the
   three. If the sealed `B07` text already has an exported handoff cell, it drops to 1 step (`add 0-1 1`),
   matching the catalogue's literal wording. The verbatim-fixture check in M1.0 decides which case applies.

Rejected class members, logged: `cell * ; add 0-<ext> 1` satisfies case 1 but fails case 0 (the unit is
lost). `fill` anything is not an action.

### 3.3 Target C: Blocked-destination multi-step subgoal (Clear → Deliver)

```vessel
V 3
T 8
M
C 2 1
C 1.0
P~ 0-1 1
L t0 0
O L0
M
C 1 1
C *
P~ 0-1 1
O c0
```

`M0` (sender): stock `c0 = 1`, proxy `c1` → `M1` lane 0 (inbox), dormant delivery `P0`, odometer `L0`.
`M1` (receiver): inbox `c0`, **capacity 1, already full**; exterior sink `c1`; dormant drain `P0`. Both `P~`
have no trigger, so they move only if actuated. Regime: **Live**. Actors: {M0, M1}. Goal (*Delivery*,
custody variant): `Expect(M0.L0 odometer, YesMask={+}, ReachBy 6)` and `Expect(instrument L n0 0 on M1,
YesMask={+}, HoldFrom: first delivery tick)` (the inbox holds the delivered unit). Projection
`[M0.L0, M1.L_inst, M0.c0, M1.c0]`, passages `[M0.P0, M1.P0]`.

| # | Planner action | Fork run (edits applied before the tick) | Certificate / witness |
|---|---|---|---|
| 0 | `Certify([])` | nothing moves | `NotReached`: odometer `Unmet` (gap `+`), anchor `Pipe(M0,P0)` |
| 1 | S1 `Recruit(M0.P0) @1` | t1: offer 1 (source 1 ≥ cost 1), room at start = 1 − 1 = 0 → acc 0 | `NotReached`; **pressure** `BlockedByRoom{Tick 1, M0, P0, Amount B=1, Owner (M1,c0), Room 0}`, repeated every tick |
| 2 | spawn subgoal | key `(M1, n0, Before)` → instrument `L n0 1` on M1, `Expect({-}, ReachBy ≤ 1)` | subDepth 1; ancestors {odometer} so there is no cycle |
| 3 | sub-binder: anchor `Cell(M1,c0)` outflow; live regime → Actuate only → S1 `Recruit(M1.P0) @1` | t1: drain moves 1 to the exterior → `c0 = 0` | subgoal `Reached` at t1 |
| 4 | interleave: `[M1 recruit 0 @1, M0 recruit 0 @1]` | t1: drain empties the inbox, delivery is still blocked (room is read at tick start) → `B = 1`; t2: room 1 → delivery accepted, `t0 = 1` (`L0 = +`); **t3: the drain takes the unit out again** | odometer `Met` at t2; custody term `Unmet`: `Relapsed`, first deviation t3 |
| 5 | relapse witness: the flow trace shows `F[M1.P0] = +1` out of `(M1,c0)` at t3 → outflow anchor, gap "must not lose" → S2 `Cut(M1.P0) @2` (an undo that the certified relapse justifies; §2.6) | `[M1 recruit 0 @1, M0 recruit 0 @1, M1 cut 0 @2]`: t2: drain cut (and `c0` empty anyway), delivery accepted; t3+: held | **`Reached`**. Minimal class: `{cut @2}`, plus `{cut @3}`, which also certifies (the cut lands before t3's move). Both are reported |
| 6 | zero mutation | — | `CallerUntouched == true`: `VesselText.Write(original)` is byte-identical and every `State` is still `null` |

**Variants (part of the suite):**
- **C1, odometer-only goal:** stops at row 4 with a 2-step path. This shows that the plan depends on the
  goal's strength, and that stronger goals do not get the shorter path smuggled in.
- **C3, no drain pipe at all:** live regime → `Unresolved(NoLegalAction)`, with a trace that ends at the
  subgoal node and lists the skeletons rejected as `OutsideRegime`. The same fixture in the repair regime
  finds `cell * ; add 0-<ext> 1` (S5). The regime boundary is falsifiable both ways.
- **C4, gate pressure:** the delivery is `P 0-1 1 ?K0:+` with `K0` reading a receiver "ready" word that is
  driven by the receiver's inbox landmark. Pressure `GateUnmet{GateRef K0, Support {-0,+0}, Want {+}}` →
  subgoal recurses through the socket to the peer's word, then to the peer's inbox cell. This exercises
  the ≤ 3-hop anchor chain.
- **C5, contested taker:** a second machine `M2` already takes `M1.c0` → `SkippedContested{Rival M2}`. With
  actors {M0, M1}, the result is `Unresolved(OutsideActorScope)`. With M2 an actor, the plan cuts M2's pipe.
  This is M1's honest placeholder for W-social. No ownership semantics are invented.

### 3.4 Target D: Honesty and negative gates

| ID | Gate | Concrete test |
|---|---|---|
| D1a | Partial projection | `π = [M1.c0]` only. `diff.Covers(M0.c0) == NotSelected`, and `Lanes` has length 1. No API returns `Unchanged` for an unselected lane. |
| D1b | Unread ≠ Unchanged | A dangling proxy (`C 5.0`, machine 5 does not exist) is read at t0 and t3: both `?` → `Unobserved` (not `Unchanged`, despite equal `TypedKey`s). |
| D1c | AllMask ≠ Unchanged | An unplugged-but-bound socket reading `AllMask` at both ticks → `Unobserved`. A formal `K ?` → `Open`. |
| D1d | Narrowed is not Changed | Word `{-0,+0}` → `{+0}` is `Narrowed`; `{-}` → `{+}` is `Changed`. |
| D1e | Equal stock, real activity | A unit enters and leaves between two samples: the cell is `Unchanged`, the passage delta has `Crossings = 2`. |
| D2a | Impossible goal | Target C3 (no drain, live regime) → `Unresolved(NoLegalAction)`, `MinimalClass` empty. |
| D2b | Over-constrained goal | Case 0 requires custody ≥ 1, and case 0′ with the same probe requires custody = 0 → every fork `NotReached` → `Unresolved(DepthExceeded)` after the budget. No path is returned. |
| D2c | Budget exhaustion | `MaxForks = 3` on Target C → `Unresolved(BudgetExhausted)` with `ForksUsed == 3` and the frontier recorded. |
| D2d | Unobservable goal | The goal names `M9.c0` → `AbsentRole` → `Unresolved(GoalUnobservable)` before any fork is spent. |
| D2e | Non-passive instrument | An instrument that a gate references (forced by a test hook) → `Unresolved(InstrumentPerturbs)`. |
| D2f | Cycle | Mutually blocking pressures (A's drain needs B empty, and B's drain needs A empty) → `Cycle` nodes, terminating ≤ budget. |
| D2g | Already reached | `seamed-deliver` + *Delivery* → `Certified(AlreadyReached)`, empty path, 1 fork. |
| D3a | Renumbering invariance | Permute the cells of every fixture with the `RelabelCheck` permutation (seed 7), and transport the goal's lane refs and the found path's cell indices. The minimal class maps one-to-one, verdicts are equal, and diff statuses are equal per role lane. |
| D3b | Binding-order invariance (M2 seam) | Shuffled `IVesselBindingSource` → the same minimal class as a set. |
| D3c | Reorientation invariance | Apply the `ReorientCheck` transform. Transport `add a-b w` → `add b-a w @!`, and reorient gate masks on path-derived refs. Statuses are equal, and directions on path-derived lanes are reoriented (`VesselWords.Reorient`). |
| D4 | Zero caller mutation | For every certified path and every planner run: `VesselText.Write(input)` is byte-identical before and after, every `State` is still `null`, and the `Assembly.Witness` is reference-equal. |
| D5 | No strings | A reflection/grep test: no new file calls `IndexOf`, `StartsWith`, `Contains` or `Split` on any `Refused`, `Refusal`, `OpenSlotNotes`, `WorldRefusals` or `Reason` value. Removing all `Lens` strings (setting them to `""`) changes no result. |
| D6 | No floats, no `System.Math` | Grep gate on the new files: no `double`, `float`, `decimal` or `Math.`. |

---

## 4. Phased Implementation Plan and Falsifiable Acceptance Gates

Every stage ends with `dotnet test Gojo.slnx`: **all existing tests pass** (currently 834 = 358 + 476 per the
roadmap; re-read the count from the run, not from this document) plus the 36-item blind corpus replay
(36/36 items, 72/72 probes, zero mutation). No stage edits any existing `.cs` file in
`Gojo.Encoding/Core/Vessel/`, or `VesselProbeGen.cs` / `VesselSegment.cs`. **Layer-1 grammar is unchanged
in every stage:** `VesselParser`, `VesselText`, the `VesselEdits.Plan` verb set and `VesselWorld.Tick`
are byte-identical, which a test checks by hashing those files against `2b053548`.

### M1.0: Fixtures plus the honest diff and pressure reads (Core)

- **Add:** `Gojo.Encoding/Core/Vessel/VesselDiff.cs`, `VesselPressure.cs`;
  `Tests/Gojo.Encoding.Core.Tests/VesselDiffTests.cs`; `Gojo.EncodingC/Vessel/NextRound/m1_fixtures.md`
  (Lending/Giving minimal pair, natural Giving, the `B07`/`C03`/`C08` defective texts, Target C and its
  C1–C5 variants, the D-gate fixtures), each block marked `verbatim (sha256 …)` or `reconstruction`.
- **Tests (falsifiable):** D1a–D1e; every `m1_fixtures.md` block passes `VerifyMarkdown(check: true)`;
  pressure **parity**: on every block in `stage0_delivery_fixtures.md`, `stage1_assembly_fixtures.md` and
  `m1_fixtures.md`, the summed `Amount` of `BlockedByRoom` + `RoomContested` events equals the summed
  `State.B`, the `ShortAtSource` sum equals the summed `State.D`, and the `Skipped*` count equals
  `World.Refused.Count` at resolve. Target C row 1 must produce exactly `BlockedByRoom{t1, M0, P0, B=1,
  Owner (1,0), Room 0}`. Relabel invariance of `VesselDiff` statuses on all fixtures.
- **Biggest risk, R0 (fixture fidelity):** the sealed bench texts may be unrecoverable. *De-risk first, on
  day 1:* ask the coordinator for the `bench_key_*.md` archive. If it is unavailable, freeze reconstructions
  **before** writing any planner code, and get a second model to confirm (blind) that each reconstruction
  still reads as its `A-under` misreading. Target-B results then explicitly speak only for reconstructions.
- **Secondary risk:** gate-hold sampling must use the **pre-tick** state (gating is decided at tick start in
  `VesselWorld.Tick` step 2). The parity test above, plus a hand-computed gated fixture, pins this.

### M1.1: Goals and the single-path certifier (Core)

- **Add:** `Gojo.Encoding/Core/Vessel/VesselGoal.cs` (`VesselGoal`, `VesselGoalCase`, `VesselInstrument`,
  `VesselFlowTerm`, `VesselGoalDiff`, gap computation, inert lowering on the fork) and `VesselCertify.cs`
  (`VesselPath`, `VesselPathCertificate`, `VesselCertify.Path`). Tests are added to `VesselDiffTests.cs` or a
  new `VesselCertifyTests.cs` in `Tests/Gojo.Encoding.Core.Tests/`.
- **Tests:** D2d, D2e, D2g, D4; certificate refusal mapping (an out-of-range timed edit → `Refused` with
  `RefusedStep` set; a contested taker → `Unresolved`, never `Reached`); gap words (inbox full vs. `L n0 1` →
  `Bit(Before)`); `VesselFlowTerm` agency/origin on `seamed-deliver` (carrier `M1` is the pipe owner,
  sender `M0` is the counterpart owner); `B07` defective with the agency term → `Unmet`, and with the
  inert-receiver case → `Unmet`; **hand-written** repaired paths for `B07`, `C03`, `C08` and Target C →
  `Reached`. The certifier is proven against known answers before any search exists. Reflection test:
  no new Core method returns more than one `VesselPath`.
- **Biggest risk:** inert lowering versus timed path steps. A path step that adds a pipe to an inert machine
  at `t > 0` would escape the `@0` cut. *Rule:* such a step makes that case `Refused` (cause:
  `ActionOnInertParticipant`), which a test pins.

### M1.2: Proposer, live regime: skeletons, binder, planner, subgoals (EncodingC)

- **Add:** `Gojo.EncodingC/Vessel/Plan/VesselSkeletons.cs`, `VesselBinder.cs`, `VesselPlanner.cs`;
  tests `Gojo.EncodingC/Vessel/VesselM1PlanTests.cs`.
- **Tests:** the whole Target C walkthrough, **row by row**: node sequence, pressure kinds, subgoal keys,
  the final minimal class `{[…cut @2], […cut @3]}`, C1 (2-step path), C3 (`NoLegalAction` in live,
  S5 found in repair), C4 (3-hop gate chain), C5 (`OutsideActorScope`); D2a–D2c, D2f; D3b; every
  `EditRefused` node that the binder's `Missing` did not predict fails the test; `MaxForks` never exceeded.
- **Biggest risk: search explosion vs. honesty.** *De-risk:* print `ForksUsed` per test, and set a
  hard test ceiling that is **lower** than the budget (Target C ≤ 24 forks). If a ceiling fails, the binder's
  constraint is too weak; raising the budget is not the fix.

### M1.3: Repair regime, Targets A and B, invariance, regression

- **Add:** `Gojo.EncodingC/Vessel/VesselM1RepairTests.cs` (Targets A and B, R1–R4, D3a, D3c, D5, D6); the
  goal templates *Delivery*, *GiverOriginatedTransfer* and *CausalTrigger* in `Plan/VesselGoalTemplates.cs`;
  `NextRound/m1_findings.md`.
- **Tests:** L→G minimal class ∋ `cut 2` (1 step). G→L on the minimal pair ∋ gated `add` (1 step). On the
  natural pair: ≥ 4 steps or `Unresolved(DepthExceeded)` (the asymmetry claim). `EvaluateCandidates`
  equivalence, plus the ProbeGen audit (no split within budget). `C03` class ∋ {S9, S6} (2 steps). `C08`
  class ∋ {ungate, socket, gate}, with the class size and its `VesselOutcomeTable` separation logged. `B07`
  class ∋ {S5, S9, S6} (3 steps, 5 edits). Formulations (a) and (b) agree on the defective, the repaired and
  every rejected member. Each template is `AlreadyReached` on its control and `Unresolved` on its
  impossible control. Full solution test, and the blind corpus replay.
- **Biggest risk: under-specified goals admit cheat repairs** (for example, buyer's own payment → receipt
  in `C03`). *De-risk:* R3 makes cheats visible instead of hiding them. Any class member that a reviewer
  judges illegitimate is a **finding** about the template. It is fixed by strengthening the template with a
  general term (origin/agency/hold), never by naming the fixture.

### Explicitly out of scope for M1

Promotion of `Plan/` into Core; affordance profiles or provenance ranking (M2); typed, mobile or identity
stock (M3); belief/observer scopes or seam-propagation policies (M4); any `VESSEL-4` syntax; any learned or
heuristic ranking beyond the canonical binding order.
