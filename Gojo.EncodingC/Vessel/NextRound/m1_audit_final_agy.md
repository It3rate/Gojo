# Final M1.2 + M1.3 Audit (Antigravity) — Verdict: CONDITIONAL PASS (Fix 4 Concrete Bugs)

**Overall:** Clean Axiom-1 boundary, zero refusal-string parsing, zero floats/`System.Math`, zero hardcoded `B07`/`C03`/`C08`, genuine `TryEdit`-safe repairs (4-edit `B07`, `Cell: null` `C03`, sensitivity-driven `C08`), and 36/36 + 72/72 blind replay passing. Concrete fixes before closing M1:

### 1. Budget, Minimality, Cycle & Partial-Progress Bugs
- **B1 — Unbudgeted forks in sensitivity scan (`VesselBinder.cs:482–483`):** `EmitPipeCondition` runs 2 `VesselProject.Record` calls outside `SharedCounters.TryCharge` (and `EmitPipeDisable:435` calls it too), bypassing `MaxForks`/`MaxExecutedTicks`. Charge them via the budget counter (or reuse `currentCert.CaseTraces`).
- **B2 — Minimal-class layer bug & dropped `MinimalityUnproved` (`VesselPlanner.cs:289–381, 336–344`):** When `winningCost == k` is found from layer `< k`, the loop still expands all of `buckets[k]` (which can only yield `cost > k`), wasting forks and risking false `BudgetHit` → false `MinimalityUnproved = true` (`break` once `cost >= winningCost`). Conversely, `subRes.MinimalityUnproved` is never OR'd into parent's `truncatedByCap`. Also `BestPartial` stays `null` if baseline `c0` met `> 0` terms and no child improved `MetCount` (`221–222, 271`).
- **B3 — Subgoal root-state drift & `MergePaths` `@0` order (`VesselPlanner.cs:336, 539–548`):** Line 336 passes root `machines` instead of `postZero` into subgoal `PlanCore`, so Repair-mode subgoals evaluate against pre-`@0` topology; `MergePaths` prepends `sub` `@0` edits before `parent` `@0` edits, which can invalidate cell/pipe indices created by `parent`. Also `RoomContested` is omitted from `BlockingPressuresOf` (`454`) and `BuildSubgoalFromPressure` (`476`).

### 2. Binding Soundness & Scope Notes
- **S1 — Hardcoded `:+` gate polarity (`VesselBinder.cs:637, 830`):** `S4:add-gated` / `S4:add-return-gated` emit only `?L{li}:+` (never `:0` or `:-`), missing countdown-zero triggers (`C06`'s `L1:0`) and breaking reorientation invariance on path-derived landmarks.
- **S2 — Unit-sized handoff/pipe defaults (`VesselSkeletons.cs:157, 208`):** `cell 1 0` and width `1` are clean for M1; note explicitly in `m1_findings.md` as a scope limit for multi-unit (`MinAccepted > 1`) transfers.

### 3. Test Blind Spots (`VesselM1PlanTests.cs`, `VesselM1RepairTests.cs`)
- **T1 — Unasserted test claims:** `TargetB_C08_..._AndRejectsStaticWall` (`VesselM1RepairTests.cs:153`) never loads or tests `C09`; `TargetD_Negatives` (`185–198`) mentions `BestPartial` in its comment but never asserts `budRes.BestPartial is not null`.
- **T2 — Missing invariance & audit gates:** Add (a) reorientation invariance on `VesselPlanner`, (b) relabel invariance on Target A/B (not only Target C `m1-c-spare`), and (c) the planned read-only `VesselProbeGen` zero-split audit on Target A.
- **T3 — Hardcoded archive path (`VesselM1RepairTests.cs:330`):** `/home/robin/.gemini/.../scratch` silently `return`s (passing vacuously) if absent; support an env-var override or explicit diagnostic notice.
