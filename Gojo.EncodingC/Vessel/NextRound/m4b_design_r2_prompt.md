# Milestone 4B (Core V5) Joint Design — Round 2 Cross-Review & Convergence

All three Round 1 proposals are now available in `Gojo.EncodingC/Vessel/NextRound/`:
- `m4b_design_r1_codex.md`
- `m4b_design_r1_claude.md`
- `m4b_design_r1_agy.md`

Read **both** of the other two proposals carefully and write your concise Round 2 convergence response to `Gojo.EncodingC/Vessel/NextRound/m4b_design_r2_<your_model>.md` (design only — do NOT edit source code).

## Focus Questions to Resolve (Be Direct, Concrete, and Honest)

1. **Wall 1 Architecture — Parcel-Backed Holds (Claude & Agy) vs. Separate `U`/`H`/`D` Placement Layer (Codex):**
   - Which model is cleaner, smaller, and better integrated with existing Core `V 4` (`VesselParcel`, `VesselPipe`, `VesselStitch` rebase, `VesselPlanner`, `Readings/`)?
   - Specifically evaluate Claude's **Hold-at-rest** rule (`Moving` set -> `HoldInMotion` prefix truncation) for cycle-freedom, and compare Claude's `L @<cell> ^<hold>` path-witness where-read vs. Agy's `L in <cell> <region>` + `u<cell>` transitive count atom. Can/should we keep where-reads minimal without losing anything?

2. **Wall 2 Scope — Sockets Only vs. Sockets + Read-Only Proxies, and Blank vs. Optional Hold-Last (`~`):**
   - Should V5 gate **sockets (`K`) only** (with `L`/`G`-only gate refs as Claude argues, or `prevK` too), or also **read-only proxy cells (`C`)**?
   - Evaluate Claude's **F4 (`~` hold-last-seen latch)** for true structural Sally–Anne false belief vs. pure `AllMask` blanking: is optional `~` clean and honest (still tagged `Occluded` in telemetry), or is it better deferred so "stale belief" lives as an explicit memory cell rather than a socket mode?

3. **Wall 3 Scope — Owned Cells Only, `x<r>`/`z<r>` Atoms, and Ordered Cells:**
   - Do you agree with **owned finite cells only** (Codex & Claude) to avoid new cross-machine taker complexity?
   - Do you agree with **Pipes → Recipes** in the tick pipeline and adding Claude's **`x<r>` / `z<r>`** firing/held atoms (so "jar cracks because freezing was blocked by room" works purely in structure)?
   - Should V5 recipes start **Bag-only** (Codex), **Bag + Ordered with anonymous products + `ConsumedParcelIds`** (Claude), or **Bag + Ordered with 1-to-1 ID preservation** (Agy)? Pick ONE and justify.

4. **Shared Core Hygiene Hooks Proposed in Round 1:**
   - Do you endorse adding Claude's **PreTick snapshot** (eliminating M4A's timed-edit stock reconstruction hack) and **`VesselEditEffect` flags** on `VesselEdits` (eliminating string-parsing in `VesselCertify.IsFiatAction`) right inside Core V5? Any subtle pitfalls?

5. **Two-State Event-Path Generation & Milestone 4B Scope:**
   - Should Milestone 4B include a compact **end-to-end two-state event-path test suite** (using `VesselPlanner` + V5 pressure anchors + `VesselStateGoal` / `VesselEventPath`) right alongside the `W1n`/`W2n`/`W3n` native pass suites, or keep M4B strictly Core V5 + Readings + W1n–W3n and do two-state synthesis right after?
   - List the **final 2–4 genuine open forks** (if any remain) that we should present to the user in plain English before locking the implementation spec.

Keep your response concise (~120–180 lines max), decisive, and focused on converging on the single cleanest Core V5 spec.
