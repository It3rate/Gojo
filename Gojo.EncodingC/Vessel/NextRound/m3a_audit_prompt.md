# Milestone 3a Arena — Parallel Peer Code Audit Prompt

You are conducting a **strict adversarial peer code audit** of the completed Milestone 3a (`M3a-0` Dual Stitching + `M3a-1`/`M3a-2` `W-typed` Shared-Capacity Kernel & Integration) implementation against the unified blueprint (`/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3a_unified_plan.md`).

All files are in `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/`:
- **M3a-0:** `Nouns/VesselDualCheck.cs`, `VesselM3aDualStitchTests.cs`
- **M3a-1:** `Typed/VesselTypedModel.cs`, `Typed/VesselTypedText.cs`, `Typed/VesselTypedStitch.cs`, `Typed/VesselTypedRuntime.cs`, `Typed/VesselTypedEdits.cs`, `Typed/VesselTypedPressure.cs`, `Typed/VesselTypedDiff.cs`, `VesselM3aParityTests.cs`, `VesselM3aKernelTests.cs`
- **M3a-2:** `Typed/VesselTypedCollapse.cs`, `Typed/VesselTypedCertify.cs`, `Typed/VesselTypedPlanner.cs`, `Typed/VesselTypedBodyKey.cs`, `Typed/VesselTypedHarness.cs`, `Typed/VesselTypedRoleInduction.cs`, `VesselM3aBulkTests.cs`, `VesselM3aIntegrationTests.cs`, `VesselM3aHygieneTests.cs`

---

## What to Hunt For (Be Brutally Honest — Real Code Bugs Only!)

Inspect the actual C# code line by line and hunt for **real, reproducible bugs or loopholes**, especially:
1. **Settlement / Parity / Conservation Bugs (`VesselTypedRuntime.cs`, `VesselTypedEdits.cs`):**
   - Any edge case where `K = 1` could diverge from Core `VesselRuntime.cs` / `VesselEdits.cs` / `VesselPressure.cs` (e.g., `plug`, `retarget`, `reverse`, `reorient`, `use`, `cap`, `fill`, `landmark`, `SampleSocket`, `Reresolve`, `inc[g]`, `_orot`/`_irot`/`_krot`, `QuantumWorkCapped`!).
   - Does `retarget`, `reverse`, `reorient`, or `use` via `VesselTypedEdits` properly re-validate typed pipe constraints (e.g. turning a sink into an exterior `*` supply, or making a pipe reversible over a collapsed proxy)?
   - Any edge case in `CompilePipeDirection`, two-proxy pipes on different permutations, or per-kind conservation!
2. **Stitch / Cycle / Rule B Loopholes (`VesselTypedStitch.cs`):**
   - Can a `CollapseToBulk` proxy be bypassed via a live `plug` edit or a `VesselTypedWorld` constructed directly without `Stitch`?
   - Does `CheckBijectionCycles` miss any cycle or falsely reject a valid stitch?
3. **Rule A Slurry Collapse Bugs (`VesselTypedCollapse.cs`):**
   - Can a component classified as `CanCollapseToK1 == true` ever actually diverge from `ToVessel3Base()` (e.g., `K >= 2` pipe drawing from exterior `*` with `p.Neg == true` where `p.B` is exterior, or `CollapseToBulk` seam, or `Cost > 1`, or timed edits)?
4. **M1/M2 Integration & False-Safe Loopholes (`VesselTypedCertify.cs`, `VesselTypedPlanner.cs`, `VesselTypedBodyKey.cs`, `VesselTypedHarness.cs`, `VesselTypedRoleInduction.cs`, `VesselDualCheck.cs`):**
   - Can `VesselTypedCertify` ever return `Reached` when a read was omitted/refused/quantum-capped, or leak caller mutation, or allow Fiat edits?
   - Any bug in `VesselTypedBodyKey` (e.g., `Pins`, `Goals`, `Joins`, `Sockets`, `ProxyKindMaps`, `MarkAtom`, `Edge` missing from serialization, or cell-color refinement missing something)?
   - Any bug in `VesselTypedHarness` (e.g., `ControlCert` when `prot.Count == 0`, multi-case indexing, `RebaseDriverClause` missing `CounterpartOwners` or `PipeOwners`, or `Protected` clauses using wrong machine offsets)?
   - Any bug in `VesselDualCheck` (`CheckHarnessDual` or `CanonicalRevision` with `DriverPublishes` or `Peer` remapping)?
   - Any bug in `VesselTypedRoleInduction` (e.g., `SharedRoomClogAtom` attribution across multiple ports/cells, or `LeakKindAtom` / `ReachKindAtom` ignoring `Skip`/gates/ports)?

---

## Output Format
List each finding with:
- **Severity:** `CRITICAL` | `HIGH` | `MEDIUM` | `LOW`
- **File & Line:** exact file and line range
- **Concrete Reproducer / Failure Mode:** how to trigger it
- **Minimal Clean Fix:** exact code fix

Keep it crisp, concrete, and strictly grounded in the real source lines you inspected (~100–200 lines). Do NOT edit repo code, run git, or run dotnet.
