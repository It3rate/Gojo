# Stage 1 Build Specification: Composable Assemblies, Core Operators & Parent Reuse

Reference unified roadmap: `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/milestone_unified_plan.md`.
Current `master` HEAD: `18e2c62a` (Stage 0 merged & green, 451 tests).

## Strict Rules
- Work **ONLY** in your assigned worktree (`__WORKTREE__`). Do **NOT** touch `/home/robin/Work/Gojo` or any peer worktree. Do **NOT** run `git push`.
- Pure C# / `.NET 10` under `Gojo.EncodingC/Vessel/`.
- **Zero floats/doubles, zero `System.Math`/`System.MathF`, zero compiler warnings in `Vessel/`, zero changes to `VESSEL-3` grammar or `Flow/Engine`, zero edits to Stage-0 Layer-1 core (`VesselRuntime.cs`, `VesselCompare.cs`, `VesselOutcomeTable.cs`, `VesselStitch.cs`).**
- Strict Axiom-1 / §9.1 compliance: NO god-objects, NO runtime English-label reads, NO `Contains("...")` classification of runtime messages.
- Test command: `/home/robin/.local/share/mise/dotnet-root/dotnet test __WORKTREE__/Gojo.EncodingC/Gojo.EncodingC.csproj --no-restore -v minimal` (must pass 100%, 0 warnings in `Vessel/`).

## Deliverables

1. **Composable Assemblies & Core Operators (clean new file `Gojo.EncodingC/Vessel/VesselOperators.cs` + minimal non-breaking additions to `VesselAssembly.cs` if needed):**
   - **`Nest`** (alias/extension over `VesselAssemble.Combine` supporting arbitrary multi-level nesting, selected boundary projections, and `Face(assembly)` reading all published lanes as `VesselLaneRef`).
   - **`ChainDescriptive(VesselPhaseEvidence first, VesselPhaseEvidence second, bool strict = false)`:** Reads witnessed chronological precedence from already-recorded phase evidence (strict `<` or non-strict `<=`), returning structured precedence evidence (`Confirmed` / `Violated` / `Unresolved`) without mutating or gating execution.
   - **`ChainPrescribed(VesselAssembly first, int firstMachine, int firstExportLane, VesselAssembly second, int secondMachine, int secondSocketSlot, bool allowOpposed = true)`:** Executable word-seam chaining wiring `first`'s completion/phase port lane into `second`'s preparatory admission socket (`K ?`), preserving seam timing and returning `VesselAssemblyResult`.
   - **`View(VesselAssembly assembly, VesselProjection projection, int ticks, IReadOnlyList<VesselTimedEdit>? edits = null)`:** Non-publishing `VesselWatch`-style viewpoint projection over one unchanged assembly (never mutating `O` lines or applying `M -` reflection!).
   - **`Observe(VesselAssembly target, VesselAssembly observer, IReadOnlyList<VesselPartBinding> bindings)`:** Strictly non-taking read-only attachment — validates structurally that EVERY `Proxy` binding in `bindings` points to an observer proxy cell that has **zero pipes touching it** (neither `A` nor `B` of any pipe in that observer machine), returning refusal-as-data if the observer attempts to take! Word `Socket` bindings are naturally read-only.
   - **`Drive(VesselAssembly driver, VesselAssembly target, IReadOnlyList<VesselPartBinding> bindings)`:** Explicit causal/gate binding of a driver into a target's formal socket or proxy slot (returning `VesselAssemblyResult` atomically).
   - **Edit-consistency / stale-witness guard (`VesselAssemble.TryEdit(VesselAssembly, int machine, string edit)`):** Applies `VesselEdits.TryApply` to a cloned assembly while refusing (as data!) any edit that mutates a seamed publication (`watch` on a machine whose published lanes are referenced by an existing seam), changes a seamed slot (`plug`), or introduces a new cross-seam second taker — preventing silent witness drift!

2. **Parent-Reuse Fixtures (`Gojo.EncodingC/Vessel/NextRound/stage1_assembly_fixtures.md`):**
   All `vessel` blocks must pass `VesselVerifier.VerifyMarkdown(md, check: true)`:
   - Reusable `deliver-part` (open formal slot(s) or clean boundary for parent reuse)
   - Reusable `store-part` (downstream receiver/storage gated by a formal completion socket `K ?` and taking via a formal proxy `C ?`)
   - Relay-hop part (`word-relay` adding a 1-tick word hop)
   - Non-taking observer part (`readonly-observer`) vs. sneaky taking observer (`taking-observer`, refused by `Observe`)
   - Pulse-window edge case (a 1-tick pulse upstream + gated consumer downstream) to empirically test whether read-only `ChainPrescribed` preserves phase contracts when timing shifts!

3. **Stage-1 Gate xUnit Suite (`Gojo.EncodingC/Vessel/VesselStage1Tests.cs`) — All 8 Tests Required (`A1–A8`):**
   - **A1 (Operadic Associativity of `Nest`):** `Nest(Nest(a, b), c)` vs `Nest(a, Nest(b, c))` produce `Identical` aligned projections (timed & untimed) and matching flattened seams.
   - **A2 (Parent Reuse + Two Independent Instances):** `receive_then_store` reuses `DELIVER` inside a parent via `Nest`/`ChainPrescribed`; placing & running **two independent instances** of the same template in one parent keeps their states/odometers completely isolated (mutating/blocking instance 0 leaves instance 1 established!).
   - **A3 (Required Timing Inequality on Extra Word Hop):** Adding a relay hop between `DELIVER` and `STORE` is `Identical` with `timing: false` and **must `Diverge`** with `timing: true`.
   - **A4 (Stale Publication / Edit Consistency & Honest `Reopen` Losses):** `TryEdit` refuses edits that alter a seamed publication or introduce a contested taker without mutating inputs; `Reopen` on an assembly that was run/mutated reports structural & live-state losses honestly as data.
   - **A5 (`Observe` Reader-Only Proof):** `Observe` accepts `readonly-observer` and leaves target's projected trace tick-for-tick `Identical`; `Observe` **refuses** `taking-observer` as data!
   - **A6 (Descriptive vs. Prescribed `CHAIN`):** Witnessed order (`ChainDescriptive`) does NOT gate execution; `ChainPrescribed` genuinely holds `STORE` until `DELIVER`'s completion word arrives, and blocks `STORE` when `DELIVER` is blocked.
   - **A7 (Empirical Certificate-Preservation Tests):** Explicitly test all 3 hypotheses:
     - `VIEW` preserves a declared `VesselPhaseContract` across projections over the same body (`send` / `deliver` / `receive` views);
     - `OBSERVE` preserves the target's `VesselPhaseContract` unchanged;
     - **Read-only `CHAIN` counterexample:** Demonstrate empirically a case where a read-only word-seam `ChainPrescribed` **breaks** a timing-sensitive or narrow-pulse contract due to seam/gate alignment — proving why composites must be re-certified rather than inheriting certificates blindly!
   - **A8 (Name-Stripping & Invariance):** Full `JsonSerializer.Serialize` byte-level Name-Stripping check across Stage-1 assemblies/operators + `RelabelCheck`/`ReorientCheck` on every composed assembly!

## Finish
Run `dotnet test` in `__WORKTREE__`, verify 0 failures and 0 warnings in `Vessel/`, write a brief 15-line summary of your files + test count + findings to `__WORKTREE__/stage1_summary.md`, and reply with a 1-line confirmation.
