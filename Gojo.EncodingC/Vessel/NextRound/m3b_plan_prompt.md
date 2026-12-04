# Milestone 3b Arena — Phase 1 Technical Design Proposal Prompt (`W-identity`)

**Baseline:** Commit `0b168dcb` (`941 / 941` tests passing; `18` Core files in `Gojo.Encoding/Core/Vessel/` SHA-256 locked; incubated `W-typed` kernel complete in `Gojo.EncodingC/Vessel/Typed/`).

## Mission & Strict Scope
Design **Milestone 3b (`W-identity`: Per-Unit Parcel Identity & Ordered Cells — FIFO / LIFO)** so that Vessel can natively model, verify, plan over, and distinguish:
1. **Exact Parcel Identity (Defeating Fungible Swap Cheats):** Coat-check / valet parking / borrow-and-return the *exact* same item (not an interchangeable copy of the same kind!).
2. **Ordered Cell Disciplines (`Bag` vs. `Fifo` vs. `Lifo`):**
   - **FIFO queue** (first-in-first-out: ticket line, single-lane tunnel, milk-shelf rotation — parcel `A` enters before `B`, so `A` exits before `B` even when both have kind `#0`).
   - **LIFO stack** (last-in-first-out: plate stack, Pez dispenser, dead-end garage / cargo truck — last parcel in is first out; to reach buried parcel `A` under `B`, you MUST pop `B` to a staging cell first!).
   - **`Bag`** (unordered/fungible — exact M3a `W-typed` semantics!).
3. **Composable with `W-typed`:** Every parcel carries `(ParcelId, LocalKind)` (`1 <= K <= 4`, default `K = 1`), sharing one finite cell capacity (`count <= Cap`) and honoring M3a seam kind maps (`Bijection` / `CollapseToBulk`).
4. **Exact Downward Parity & Collapse Laws:**
   - **Parity:** Every `Bag`-only `W-typed` world (and every `K = 1` `VESSEL-3` world) matches `0b168dcb` bit-for-bit!
   - **Rule A ("Fungible Until a Machine Cares"):** A component with only `Bag` cells and no identity-sensitive clauses collapses identically to M3a `W-typed`.
   - **Rule B (Irreversible Identity Erasure):** Entering a fungible `Bag` cell (or `CollapseToBulk` seam) erases individual parcel identity (and order); you can NEVER reclaim a specific parcel ID after it mixes into a `Bag`.

**Strictly OUT OF SCOPE for M3b (Do NOT Design or Build):**
- `W-mobile` (containers carrying containers / dynamic topology rewiring on motion — deferred to M4).
- `W-belief` (nested epistemic states — deferred to M4).
- Editing any of the **18 frozen Core files** in `Gojo.Encoding/Core/Vessel/` (incubate under `Gojo.EncodingC/Vessel/Identity/`).
- Floats / `System.Math`, English parcel/kind names, or subclassing `VesselGoalClause` into M1/M2 switches.

---

## Take a Firm Stand on These 5 Concrete Low-Level Forks

Inspect `Gojo.EncodingC/Vessel/Typed/VesselTypedRuntime.cs`, `VesselTypedStitch.cs`, `VesselTypedPressure.cs`, `VesselTypedCertify.cs`, and `VesselTypedPlanner.cs` in your worktree (`0b168dcb`) before proposing!

1. **Fork 1 — Architecture & Incubation Boundary (`Gojo.EncodingC/Vessel/Identity/`):**
   - Should `Identity/` wrap/extend `VesselTypedMachine` cleanly as a parallel incubated executor (`VesselIdWorld`) with a mandatory **bit-identical M3a parity gate** (all `Bag`-only M3a worlds match `VesselTypedWorld` tick-for-tick), OR should it mutate/extend `Typed/` in place? Explain the cleanest isolation and promotion path.

2. **Fork 2 — Strict Head-of-Line Semantics & Partial/Rejected Offers on `Fifo` / `Lifo` Cells (CRITICAL!):**
   - Suppose a `Fifo` queue holds `[front: A(#1), back: B(#0)]` (or a `Lifo` stack holds `[bottom: B(#0), top: A(#1)]`):
     - **(2a) Selective Head-Blocking:** If a selective pipe `#0` tries to draw from this cell, does it **block** (`HeadBlocked` / `BlockedByOrder`) because `#1` is physically blocking the front/top, or can it scan past `#1`?
     - **(2b) Rejected Offer Head-of-Line Trap:** Suppose `Fifo` holds `[A, B]` and two outgoing pipes `p0` and `p1` (or one pipe with `Width = 2`) offer `A` then `B` in the same tick. If `p0`'s destination is FULL (so `A` is rejected!) while `p1`'s destination accepts `B`, naive per-pipe acceptance would let `B` **jump over `A`**! How should Offer/Accept prevent illegal overtaking in `Fifo`/`Lifo` (e.g., max 1 head offer per tick, contiguous prefix acceptance, or per-pipe strict head pop)? Be mathematically precise and check interaction with `_orot` and `_irot`!

3. **Fork 3 — Multi-Pipe Same-Tick Arrival Order into `Fifo` / `Lifo` Cells:**
   - When multiple incoming pipes are accepted into the same `Fifo` or `Lifo` cell on the same tick, what exact deterministic order are their parcels enqueued/pushed in? (e.g., exact `_irot` unit-by-unit acceptance order, pipe order, etc. — and what happens if a cell BOTH drains and receives on the same tick: remember `VESSEL-3` uses start-of-tick room `cap - n0`, so removals and additions settle together in Step 5!).

4. **Fork 4 — Parcel ID Representation, Exterior `*` Supply, and Identity Erasure (Rule B):**
   - How are parcel IDs represented (`int ParcelId`: `0` = anonymous/fungible, `> 0` = distinct opaque parcel)?
   - Can an exterior `*` cell supply into a `Fifo`/`Lifo` cell (e.g., minting fresh monotonic IDs vs. anonymous `Id = 0` tokens), and what happens to a parcel's ID when it enters a `Bag` cell (erased to `0`!) or crosses a `CollapseToBulk` seam?
   - What happens to per-parcel conservation invariants (every positive `ParcelId` exists in at most one cell at any tick — **no cloning, no teleportation**!)?

5. **Fork 5 — Minimal M1/M2 Integration, BodyKey, Planner Subgoal & Acceptance Matrix (Suites I–L):**
   - Minimal new clauses (`ParcelAt`, `ParcelDelivered`, `ArrivalOrder` / `QueueOrder`), pressure witness (`HeadBlocked` / `BlockedByOrder`), and `VesselIdBodyKey` (canonical alpha-renaming of opaque positive parcel IDs!).
   - Concrete bounded planner subgoal for **LIFO unblocking** (*"buried target `A` is under blocker `B` in a `Lifo` garage/stack → pop `B` to a staging cell, extract `A`"*).
   - Concrete **Suites I–L** covering:
     - **Suite I (Parity & Conservation):** Bit-identical M3a `Bag`-only parity + no-cloning / uniqueness conservation invariant + Rule A collapse.
     - **Suite J (FIFO / LIFO Mechanics & Refusals):** FIFO tunnel/line vs. LIFO stack, selective head-blocking (`HeadBlocked`), rejected-offer no-overtaking proof, Rule B irreversible `Bag` identity erasure, exterior supply rules, `CallerUntouched`.
     - **Suite K (Wall Breakers & Planner):** Coat-check / valet *return-exact-parcel* (defeating fungible same-kind swap as `Breaks(IdentitySwap)` or `Resists`), FIFO milk-rotation / ticket-line vs. LIFO plate-stack discrimination, and LIFO dead-end garage / buried-cargo planner (*"pop blocker `B` to staging cell, retrieve `A`"*).
     - **Suite L (BodyKey, Discovery & Hygiene):** Alpha-renaming invariant `VesselIdBodyKey`, reverse discipline discovery (`Fifo` vs. `Lifo` vs. `Bag` from arrival-order probes with zero English tags!), 18-Core-file SHA lock, zero floats/`Math`, zero `VesselGoalClause` subclassing.

---

## Output Format
Write a crisp, concrete, buildable engineering proposal (~180–260 lines max) covering:
1. Brief audit of how `0b168dcb` `Typed/` settlement connects to `W-identity`.
2. Firm stands on **Forks 1–5** with exact C# record/algorithm sketches.
3. Exact staged plan (`M3b-1` kernel + parity, `M3b-2` planner/harness/discovery + hygiene), files to add, acceptance tests (`Suites I–L`), and #1 risk + mitigation per stage.
Do NOT edit repo code, run git, or run dotnet.
