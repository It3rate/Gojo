# Stage 0 Build Specification: Plumbing + `DELIVER` Proof-of-Concept Gate

Reference unified roadmap: `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/milestone_unified_plan.md`.

## Strict Rules
- Work **ONLY** in your assigned worktree (`__WORKTREE__`). Do **NOT** touch `/home/robin/Work/Gojo` or any peer worktree. Do **NOT** run `git push`.
- Pure C# / `.NET 10` under `Gojo.EncodingC/Vessel/`.
- **Zero floats/doubles, zero `System.Math`/`System.MathF`, zero compiler warnings in `Vessel/`, zero changes to `VESSEL-3` grammar or `Flow/Engine`.**
- Strict Axiom-1 / §9.1 compliance: NO god-objects (`VesselFrame`, `NounSpec`, `ExpectationKind`, `DisplayLens`), NO bare `Sound: bool` certificates, NO English labels read by runtime logic.
- Test command: `/home/robin/.local/share/mise/dotnet-root/dotnet test __WORKTREE__/Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal` (must pass 100%, 0 warnings in `Vessel/`).

## Deliverables

1. **Fixtures (`Gojo.EncodingC/Vessel/NextRound/stage0_delivery_fixtures.md`):**
   All `vessel` blocks must pass `VesselVerifier.VerifyMarkdown(md, check: true)` (including `RelabelCheck` & `ReorientCheck`):
   - Local (single-machine) `DELIVER` and Seamed (3-machine: Sender → Carrier → Recipient) `DELIVER`
   - `P188` Acceptance variant (arrival at staging vs. explicit recipient acceptance grant)
   - Prefilled-recipient-without-transfer negative control (recipient starts with stock, zero crossing)
   - Accepted-then-removed variant (withdrawal after delivery)
   - Second-taker refusal case (including across combined worlds / aliased lanes)

2. **Minimal Stage-0 Runtime Plumbing (clean new files under `Gojo.EncodingC/Vessel/`):**
   - **Offset-remapping composition (`VesselAssembly` / `Place` / `Combine`):** Concatenate already-stitched multi-machine worlds cleanly, remapping all non-formal peer references in proxies (`C m.l`), sockets (`K m.l`), and nested witnesses, then atomically binding cross-world seams via `VesselStitch` (enforcing One-Taker across combined worlds; all-or-none rollback on refusal).
   - **Role-aligned non-publishing projection (`VesselProjection` / `VesselProject`):**
     - Select ordered `(Machine, VesselRef)` lanes and record via non-publishing `VesselWatch` overlays (leaving `O` ports & peer timing untouched).
     - Compare two projected traces across structurally different interiors (`Compare(left, right, bool timing)`):
       - `timing: false`: safe observation de-stuttering (collapses unchanged consecutive observations while keeping `HadJump` & refusal evidence, never merging distinct occurrences or hiding `world:` refusals).
       - `timing: true`: exact tick-by-tick comparison.
   - **Multi-candidate evaluation (`EvaluateCandidates`):** Run shared logical probes across structurally different rival programs via per-candidate role-aligned projections, preserving refusal rows cleanly as separate outcomes and reporting separation.
   - **Minimal contract-first `PhaseContract` checker (`VesselPhase`):**
     - Independently declared expected projection, allowed transitions, explicit **two-lane anchor** (occurrence lane via `t` passage odometer vs. consequent custody lane `n`), and explicit negative/forbidden conditions (non-circular!).
     - Checks recorded runs across all samples; returns scoped evidence (revision/scope/horizon/first violating step or `"not established within this run"` with cause: horizon, absent role, or refusal—never a bare `Sound: bool`).
     - Detects & flags transient carrier-anchored phase (`?` after handoff).

3. **Stage-0 Gate xUnit Suite (`Gojo.EncodingC/Vessel/VesselStage0Tests.cs`) — All 6 Gates Required:**
   - **G1 (Arrival ≠ Acceptance):** Withheld grant gives identical location lane and divergent acceptance lane; granted-but-no-transfer never satisfies receipt contract.
   - **G2 (Occurrence vs. Custody):** Post-receipt withdrawal keeps occurrence lane (`t` passage) satisfied while ending custody (`n`); prefilled-recipient-without-transfer fails the occurrence contract.
   - **G3 (Local vs. Seamed Required Equality & Required Inequality):** Local and seamed `DELIVER` are `Identical` with `timing: false` and **must `Diverge`** with `timing: true`.
   - **G4 (Cross-World One-Taker Refusal):** Combining worlds and attempting a second taker (including via aliased lanes) refuses atomically without mutating inputs.
   - **G5 (Four Unknowns Stay Distinct):** Unbound formal slot, refused stitch/edit, runtime `?`/unread, and settled `0` stay strictly distinct across projection and candidate evaluation.
   - **G6 (Name-Stripping Test):** Randomizing all display/branch/assumption strings produces byte-identical traces, verdicts, contract results, and separations.

## Finish
Run `dotnet test` in `__WORKTREE__`, verify 0 failures and 0 warnings in `Vessel/`, write a brief 15-line summary of your files + test count to `__WORKTREE__/stage0_summary.md`, and reply with a 1-line confirmation.
