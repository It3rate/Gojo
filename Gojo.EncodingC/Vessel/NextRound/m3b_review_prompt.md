# Milestone 3b Arena — Phase 2 Cross-Review & Voting Prompt (`W-identity`)

You are participating in **Phase 2 (Cross-Review & Voting)** of the Milestone 3b (`W-identity`: Per-Unit Parcel Identity & Ordered Cells — FIFO / LIFO) design arena.

Read all three independent Phase 1 proposals in full:
1. `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3b_plan_codex.md`
2. `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3b_plan_claude.md`
3. `/home/robin/Work/Gojo/Gojo.EncodingC/Vessel/NextRound/m3b_plan_agy.md`

---

## Already Converged 3–0 (Confirm Briefly or Flag Any Hidden Bug)
1. **18 Core files stay SHA-256 locked**; zero floats/`Math`; zero English parcel/kind tags; zero `VesselGoalClause` subclassing.
2. **Cell Disciplines:** `Bag` (default), `Fifo` (front = index `0`, back = end), `Lifo` (bottom = index `0`, top = end). Proxies & exterior `*` cells are always `Bag` (proxies inherit their resolved owner's discipline).
3. **Strict Head-of-Line (Fork 2a):** No scanning past the exposed head (`Fifo[0]` / `Lifo[^1]`). Selective pipes whose mask does not admit the head emit `HeadBlocked` and offer `0`.
4. **Single-Door-Per-Tick Arbitration (Fork 2b):** At most **one** outgoing pipe per ordered owner cell claims offers each tick (selected cyclically via `_orot`, advancing `_orot` on offer, never touching `_krot`), guaranteeing **zero overtaking** without post-accept rollback.
5. **Arrival Order (Fork 3):** Multi-pipe same-tick arrivals into `Fifo`/`Lifo` append in exact unit-by-unit `_irot` acceptance order; drains remove first, arrivals append after; start-of-tick `room = cap - n0` forbids same-tick passthrough.
6. **`Cost == 1` on ordered cells** (both directions validated including live edits) and **Rule B irreversible erasure** into `Bag` or across `CollapseToBulk`.

---

## Vote & Critique on the 5 Concrete Divergences

For each item, **cast a clear vote**, explain **why**, and call out **any hidden bug** in any proposal (including your own!).

### Vote 1 — Architecture: Thin Inert Hooks in `Typed/` vs. Zero-Touch Copy in `Identity/`
- **Option A (Claude):** Add ~15 lines of inert-when-null `internal` hooks (`ITypedCellOfferPolicy`, `AcceptOrder`, `AfterSettle`, plus optional head-kind `Exits` hook) to `Typed/VesselTypedRuntime.cs` (which is incubated, NOT SHA-locked), gated by a mandatory `I0` byte-identical trace hash across all 941 existing tests. `VesselIdWorld` in `Gojo.EncodingC/Vessel/Identity/` wraps `VesselTypedWorld` + `ParcelLedger`, reusing 100% of M3a's audited `Resolve`/`Recruit`/`Open`/`Accept`/`Move`/`Judge`/`Gather`/`Edits`.
  - *Stress-test:* Check `VesselTypedRuntime.cs`! Can `VesselTypedEdits` (`add`, `plug`, `reverse`, `retarget`, `cap`, `fill`, `cell`) and `VesselTypedPressure` cleanly cooperate with `VesselIdWorld` hooks without breaking `Reresolve()` or ordered cell invariants?
- **Option B (Codex / Agy):** Leave `Typed/` 100% untouched as a frozen oracle and implement `VesselIdWorld` cleanly in `Gojo.EncodingC/Vessel/Identity/` (delegating all-Bag worlds or running forced-general differential parity against `VesselTypedWorld`).

### Vote 2 — Ordered Cell Exit Throughput: Contiguous Head Run up to `Width` vs. Max 1 Parcel/Tick
- **Option A (Claude & Agy):** The single winning pipe `p_win` offers a **maximal contiguous admissible head prefix** up to `p_win.Width` (stopping at empty or first non-admitted kind). Preserves `Width >= 2` semantics (e.g., `Width = 2` `Fifo->Fifo` preserves `[A,B]`, `Lifo->Lifo` inverts `[A,B] -> [B,A]`) while preserving zero-overtaking via `seq[0..acc-1]`.
- **Option B (Codex):** Strictly **max 1 parcel per ordered owner per tick**, regardless of `p_win.Width`.

### Vote 3 — Parcel IDs & Exterior / `Bag -> Ordered` Tokens
- **Option A (Codex & Agy — Explicit Positive IDs + `Id = 0` Anonymous Tokens):** Root seeds give explicit opaque positive IDs (`> 0`, unique across the world); exterior `*` and `Bag -> Ordered` always emit anonymous `Id = 0` tokens (occupying physical FIFO/LIFO slots without inventing positive IDs ex nihilo). `VesselIdBodyKey` alpha-renames positive IDs in `O(N)` by first occurrence.
- **Option B (Claude — Handles + Fresh Monotonic `_nextId` Minting):** `0` is never stored in ordered cells; `Init` assigns `1..`, and `Bag`/`*`/`CollapseToBulk -> Ordered` mint fresh monotonic `_nextId`s; clauses reference `InitialParcel(m, c, pos)` / `ArrivedParcel(t, m, c, idx)` handles.
- *Stress-test:* Consider a **Coat Check** (`Bag` cloakroom vs. `Fifo` locker) or **Reverse Discipline Discovery** (injecting `#0` then `#1` from a `K=2` driver into an unknown body to detect `Preserves` vs. `Reverses` vs. `Erases`). Which representation is cleaner, less error-prone, and most honest about Rule B erasure?

### Vote 4 — Incubated `VesselIdText` Syntax (Note: Codex's `O` Collides with VESSEL-3 `Port`!)
- **Option A (Agy):** Inline on `C` line: `C 4 F [1#0,2#1]` / `C 4 L [1#0,2#0]` (empty: `C 4 F []`; `K=1` shorthand `C 4 F [1,2]`; plain `C 4 2,1` stays `Bag`).
- **Option B (Claude):** Inline prefix glyph on `C` line (`C 4 >0,1` / `C 4 ^0,1`).
- **Option C (Separate line, non-colliding tag e.g. `Q`):** Keep `C 4 1,1` unchanged and put `Q 0 F 1#0 2#1` on a companion line.

### Vote 5 — Buried-Parcel LIFO Planner Strategy
- **Option A (Combine Agy + Claude):** Support **both** (1) recruiting/ungating/cutting an existing staging/spare pipe (`@0: recruit/ungate`, `@d: cut + open exit`, optional restore if blockers are protected), AND (2) timed `retarget` / `add` to an available staging cell (`@0: retarget/add -> stage`, `@d: retarget/add -> dst`), tightly bounded (`d <= 4`, `<= 3` staging cells, `<= 9` candidates/anchor, strict `PlanRecordingMeter`).
- **Option B (Claude only — existing pipes only, no `add`/`retarget`).**
- **Option C (Agy only — `retarget`/`add` only, no spare recruit/restore).**

---

## Output Format
Be concise (~130–200 lines max), direct, and brutally honest about bugs or traps you spot in any proposal. End with a **5-line summary ballot** (`Vote 1: ...` through `Vote 5: ...`) plus up to 3 "must-fix before coding" traps.
