# M1.1 Audit (Antigravity) — Verdict: FIX BEFORE M1.2

### 1. `InertMachines` & Timed-Edit Ordering
- **I1 — Unstable sort on same-tick edits (`VesselCertify.cs:198`):** `List<T>.Sort` (IntroSort) can reorder multiple edits sharing an `AtTick` (e.g., same-tick `add` + `gate`). Use stable ordering (`OrderBy(e => e.AtTick)`).
- **I2 — Case misalignment & inert edge cases (`VesselCertify.cs:151–164, 179–188`):** `inertActionStep` skips pushing into `pressures`/`caseTraces` (breaking `Pressures[ci]` alignment); out-of-range `inertMi` continues evaluating the case instead of failing it `AbsentRole`; `@0` probe-added pipes on `inertMi` escape the cut loop (pipe count is read before probe `@0` edits).

### 2. `VesselFlowTerm` Semantics
- **F1 — Unresolved proxy & invalid bounds (`VesselCertify.cs:598–655`):** `EvaluateFlow` compares `(ft.Machine, ft.Cell)` directly against owner-resolved `tr.SrcOwner*/DstOwner*`, silently returning `Unmet (total=0)` if `ft` names a proxy cell (or formal `C ?` instead of `Open`). `MaxAccepted < MinAccepted` or `MinAccepted < 0` returns `Unmet` instead of `Refused`. Supporting `int? Cell` (`null` = any owned cell of `Machine`) also eliminates the `C03` `AbsentRole` issue below.

### 3. `VesselCertify` Guarding, Refusals & Honesty
- **G1 — `goal.Focus` `AbsentRole` silently certifies `Reached` (`VesselCertify.cs:231–282, 436–451`):** Line 238 checks `pressure.Refusal` but never checks `trace.RefusalKind`; a nonexistent lane in `goal.Focus` causes `EvaluateCount`/`EvaluateWord` to re-record single lanes and return `Reached`!
- **G2 — Dead `RequireEstablished: false` branch & straddling word mismatch (`VesselCertify.cs:348, 553–557`):** `VesselPhase.Check` returns `(NotEstablished, Cause.Horizon)` (never `Cause.None`), so `RequireEstablished: false` can never return `Met`. In `EvaluateWord`, a straddling support (`mask & want != 0` and `mask & ~want != 0` with `Certain: true`) returns `Unmet` instead of `Unobserved`, contradicting `VesselExpectation.Evaluate`. Also `topRefusal` stays `None` when `WorldRefusals > 0` (`264–273`).
- **G3 — Passivity & `TryEdit` gaps (`VesselCertify.cs:97–124, 401`):** `CheckPassivity` omits `caseEdits` (ignoring case probes/timed edits). Passing `assembly: null` bypasses `VesselAssemble.TryEdit` seam guards (default to `VesselAssembly.Of(machines)` so leaf-program bound seams stay protected).

### 4. Oracle Goal Cheats (`VesselM1GoalTests.cs`)
- **X1 — `B07` `inertGoal` admits a 2-edit cheat (`VesselM1GoalTests.cs:126–134`):** `M0: cell 1 0; add 0-1 1` (dumping 1 of 3 units into an unwired dead-end cell while `M1` still passively pulls from `M0.c0`) satisfies BOTH Case 0 (`M1.c1 == 1`) and Case 1 (`M0.c0 == 2 <= 2`)! Fix: pair `inertGoal` with zero `M1`-owned outflow from `M0.c0` (or verify `M1` cannot draw from `M0.c0`).
- **X2 — `C03` `escrowGoal` smuggles fresh `c2` & omits passivity (`VesselM1GoalTests.cs:73–83`):** Hardcoding nonexistent `M0.c2` makes defective `C03` return `AbsentRole`/`Unresolved` (which would abort M1.2 on `GoalUnobservable`!) instead of `NotReached`. Use `Cell: null` (`M0` receives `>= 1` from `M1` into any `M0`-owned cell) and add `VesselPassivityGoalClause` on auditor `M2`. Also add a delayed-intruder case to `C08` and a `C06`/`C07` Target-A oracle.
