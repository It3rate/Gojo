# Milestone 3a (`W-typed` + Dual Stitching) — Phase 1 Independent Design Prompt

Based on the unanimous 3–0 convergence from Rounds 1 & 2 (`m3_strategy_*.md` and `m3_consult_*.md`) and user approval, we are launching **Milestone 3a** in arena style.

## Locked Consensus Constraints (Do Not Re-Litigate)
1. **Scope:** **`M3a = M3a-0 (Dual-Stitching Conformance) + W-typed (Shared-Capacity Multi-Kind Stock)` ONLY.** No `W-identity` (FIFO/LIFO queues, per-unit parcel IDs), no `W-mobile`, no alchemy/transmutation, no floats/`System.Math`, no English kind names or global physical-property tables (`rank`/`density`).
2. **Incubation First (18 Core Files Stay Frozen):** Build `W-typed` inside **`Gojo.EncodingC/Vessel/Typed/`** (`namespace Gojo.EncodingC.Vessel.Typed`), keeping ALL 18 files in `Gojo.Encoding/Core/Vessel/` 100% untouched (SHA-256 locked) throughout M3a. Promotion into Core happens only *after* M3a passes its `K = 1` differential parity gate, wall-breaking suites, and a fresh blind sanity check.
3. **Machine-Local Kinds + Explicit Seam Kind Maps:** Kinds are machine-local anonymous integers `0..K-1` (`1 <= K <= 4`, default `K = 1`). Typed seams carry explicit local kind correspondences (bijections for dual stitching, many-to-one `{#0,#1} -> #0` for explicit slurry collapse into `K = 1`, refusal on one-to-many or union-find cycle conflicts).
4. **Structural Separation Lines (No Global Rank):** Stratified separation (e.g., *gravy fat separator* vs. *ordinary top-pouring jug*) is modeled structurally inside the separating machine using selective pipes + per-kind count landmarks (`L n0#0 0`).
5. **"Slurry Until a Machine Cares":**
   - **Rule A (Exact Collapse):** Any connected component with zero kind-selective elements collapses to `K = 1` with provably identical aggregate totals/transfers.
   - **Rule B (No Free Separation):** Many-to-one seams collapse into bulk `K = 1` *"contents"*; one-to-many seams refuse (`Untested` / explicit dose hypothesis required).
6. **Hard Gates:** Zero regressions on `899 / 899` tests + `36 / 36` (`72 / 72` probes) sealed blind corpus; mandatory `K = 1` bit-identical differential gate between `Typed/` and promoted `VESSEL-3`; strict `IVesselReplayMeter` accounting; zero floats, zero English strings, zero caller mutation.

## What Your Proposal Must Cover

1. **Audit of Core Settlement & Stitch Laws (`VesselRuntime.cs`, `VesselStitch.cs`, `VesselPressure.cs`, `VesselDiff.cs`):**
   - Inspect your worktree (`3448ac57`) and state the exact `VESSEL-3` settlement details (`_orot`, `_irot`, `Recruit`, `Offer`, `Accept`, `Move`, `Judge`, `Gather`, `Skip`, `Cost`, `Width`, `Step`) that the `Typed/` kernel MUST match bit-for-bit at `K = 1`.
2. **Concrete Buildable C# Interfaces & Algorithms for `M3a-0`, `M3a-1`, `M3a-2`:**
   - **`M3a-0` (Zero substrate changes):** Dual-stitching conformance tests for **Buyer ↔ Seller** (swapping Driver ↔ Body certifies identical transfers & `WorldRevision`, and protected avoidance clauses equal dual response clauses) + **Farmer → Grocer → Customer** 3-party chain + asymmetric seam control.
   - **`M3a-1` (Shared-Room Typed Kernel + `K = 1` Parity Gate):** Exact types for `VesselTypedMachine`, shared-capacity vector cells (`Sum(n_k) <= Cap`), selective pipes (`KindMask`), explicit seam kind maps + union-find conflict refusal + many-to-one slurry collapse, offer-time per-kind reservation, unified destination room budget & acceptance rotor, `n<c>#<k>` landmarks, typed `Pressure`/`Diff`, and the `K = 1` differential parity harness.
   - **`M3a-2` (Unselective Bulk Pipes, Exact Slurry Collapse, and Thin M1/M2 Integration):** Per-cell `_krot` on unselective bulk pipes, Rule A collapse theorem test, typed `VesselTypedCertify` + thin M1 planning adapter (*"drain `#1` to unblock `#0`"* on `A10`, selective routing on `B05`), typed `VesselTypedBodyKey` (cell + local kind canonicalization), typed facet slices + collateral contamination (*coffee filter* vs. *colander*, *gravy separator* vs. *top-pouring jug*), and reverse S/G induction learning selectivity (`passes #0`, `blocks #1`) with zero English tags.
3. **Firm Stands on the 4 Low-Level Design Forks:**
   - **Fork 1 (Exterior `*` supply semantics):** Single declared kind `#k` on pipes drawing from `*`, or allow `_krot` on unselective `*` supply pipes?
   - **Fork 2 (`_krot` cursor advance rule):** Does a cell's `_krot` advance on **offer**, on **acceptance**, or per-unit inside offer? Explain how it preserves exact `K = 1` parity with `VESSEL-3`'s `_orot`/`_irot` and avoids starvation!
   - **Fork 3 (Seam union-find normalization vs. runtime map translation):** After `VesselTypedStitch` validates local seam kind maps (checking bijections, many-to-one into `K=1`, and cycle consistency), should `VesselTypedWorld` normalize connected components into unified internal kind IDs during `Init()` (translating back to machine-local kind indices on read/pressure/diff), or translate kind indices dynamically on every transfer?
   - **Fork 4 (M1/M2 typed integration seam):** Exact minimal typed clauses (`Kind` on `Count`/`Flow`), minimal typed edit bindings (avoiding `2^K` blowup), and minimal typed role atoms (`ReachKindAtom`, `LeakKindAtom`, `SharedRoomClogAtom`) needed for `A10`, `B05`, *coffee filter vs. colander*, and *gravy separator*.
4. **Concrete Acceptance Test Matrix (`Suites E–H`) & Staged Plan (`M3a-0` – `M3a-2`):**
   - Exact files to add, falsifiable xUnit gates per stage, and the #1 risk + mitigation per stage.

## Output Rules
- Concise, buildable, grounded in exact source lines from `3448ac57` (aim for **150–300 lines**).
- **Do NOT edit any repo code, run git commands, or run `dotnet`.** Only write your proposal markdown file.
