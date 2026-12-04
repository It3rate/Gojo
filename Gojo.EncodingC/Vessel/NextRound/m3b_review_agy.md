# Milestone 3b (`W-identity`) — Phase 2 Cross-Review & Ballot (Agy)

Verified all three Phase 1 proposals against `Gojo.EncodingC/Vessel/Typed/` at `0b168dcb` (`VesselTypedRuntime.cs`, `VesselTypedEdits.cs`, `VesselTypedBodyKey.cs`).

## 1. Converged 3–0 Items (Confirmed + 1 Edge Note)
All six 3–0 items are sound and confirmed: 18 Core files SHA-locked; `Bag`/`Fifo`/`Lifo` disciplines on owned finite cells only; strict head-of-line (`HeadBlocked`, no middle scanning); single-door-per-tick `_orot` arbitration (zero overtaking, `_krot` untouched); `_irot` unit-by-unit arrival order with drain-first/append-after and start-of-tick room; `Cost == 1` on ordered cells and Rule B erasure into `Bag` or across `CollapseToBulk`.
- **Edge note on Item 4 (`_orot` when all outgoing pipes are `HeadBlocked`):** Confirm Claude's & Codex's rule explicitly — if **no** open outgoing pipe admits `head.Kind`, emit `HeadBlocked` and **do NOT advance `_orot[g]`**; advance `_orot[g] = (idx(p_win) + 1) % list.Count` ONLY when a winning pipe `p_win` actually reserves an offer.

---

## 2. Votes & Adversarial Critique on the 5 Divergences

### Vote 1 — Architecture: **Option A (Claude — Thin Inert Hooks in `Typed/` + `Identity/` Wrapper)** *(reversing my Phase 1 stand)*
- **Why:** Inspecting `VesselTypedRuntime.cs` (`1,507` lines) confirms Claude's point: `Typed/` is **incubated (not SHA-locked)** and has already survived a 3-model audit plus `941` tests. Copying `Resolve`/`Reresolve`/`Init`/`Judge`/`Gather`/`Edits` a third time into `Identity/` invites silent drift (Codex's own M3b-1 #1 risk). Three null-inert `internal` hooks (`OfferPolicy`, `AcceptOrder`, `AfterSettle`, plus a 1-line `Exits` payability check) gated by Claude's mandatory `I0` byte-identical trace-hash test give us 100% M3a reuse AND zero Bag regression risk.
- **Stress-test catches on Claude's Option A (must be built into the hook):**
  1. `VesselTypedEdits.TryApply` (`VesselTypedEdits.cs:76, 85`) allows `Cost > 1` on `K == 1` and permits `fill` on any finite cell. `VesselIdEdits` MUST wrap `VesselTypedEdits` to reject `Cost != 1` on any pipe touching an ordered owner (including via live `plug`/`retarget`/`reverse`/`use`), refuse `fill` on ordered cells, extend `CellDisciplines`/`InitialParcels` on `cell` append, and re-key `ParcelLedger` by stable `(Machine, Cell)` across `Reresolve()` (since `cell` append shifts `gid` indices!).
  2. `VesselTypedRuntime.cs:634` sets `enforceQuantumCap = Machines.Any(m => m.KindCount >= 2)`. With `OfferPolicy != null`, `K == 1` ordered worlds MUST also enforce `MaxQuantumWorkPerTick` (pass `ref totalQuantumWork, ref quantumWorkCapped` into `OfferPolicy.Offer`), and abort cleanly on cap hit (Codex `:119-120`).
  3. **Bug in Claude's `Exits` (`:153`):** In `VesselTypedRuntime.cs:993-1040`, `o<c>` (`pay == false`) deliberately ignores source stock; ONLY `q<c>` (`pay == true`) checks source payability (`srcCanPay`). Checking head-kind on `pay == false` would break Core semantics — hook ONLY the `pay == true` branch!

### Vote 2 — Ordered Exit Throughput: **Option A (Claude & Agy — Contiguous Head Run up to `Width`)**
- **Why:** Single-door-per-tick already proves **zero overtaking** for ANY `Width >= 1` because `Move` commits `seq[0..acc[p_win]-1]`, an exact contiguous head prefix. Codex's objection (`:95-98`) conflates *multi-door* overtaking with *single-door* `Width >= 2`. Capping ordered exits at 1/tick breaks `Width` throughput, skews `D[k] = Width - o` deficit telemetry, and kills `Width = 2` FIFO order-preservation / LIFO stack-inversion tests.
- **Refinement:** When `p_win` stops early at an un-admitted kind (`0 < r < Width` and `r < Q.Count`), emit `OrderHeld` (Claude `:128`) and keep `D[k] = Width - r` consistent with Core.

### Vote 3 — Parcel IDs & Exterior / `Bag -> Ordered`: **Option A (Codex & Agy — Explicit Positive IDs + `Id = 0` Anonymous Tokens)**
- **Why Option A beats Claude's Option B (`_nextId` minting + handles) on all three stress tests:**
  1. **Rule B Honesty (Coat Check):** Minting a fresh positive ID whenever a unit leaves a `Bag`, `*`, or `CollapseToBulk` seam (Claude `:106, 108`) invents tracked identity from undifferentiated bulk and introduces a global `_nextId` counter whose values depend on global `(dstGid, AcceptOrder)` enumeration order. With `Id = 0` anonymous tokens, the live positive ID set is **strictly monotonically non-increasing** (`LiveAfter ⊆ LiveBefore`), a `Bag` coat-check literally returns `0#0` (`IdentityErased`), and `*` tokens still physically occupy FIFO/LIFO slots and head-block without fabricating identities.
  2. **Reverse Discipline Discovery (`K = 1` AND `K >= 2`):** Claude's discovery probe (`:200`) injects `#0` then `#1`, which **fails on `K = 1` bodies** (e.g., identical-kind `K = 1` FIFO milk shelf vs. LIFO plate stack vs. `Bag` bin!). With explicit positive IDs `[1#0, 2#0]` from a finite `Fifo` driver feed cell, `K = 1` and `K >= 2` work identically: `[1, 2]` = `Preserves` (FIFO), `[2, 1]` = `Reverses` (LIFO), `[0, 0]` = `Erases` (Bag)!
  3. **Composition Safety (adopt Codex `:126-128`):** `VesselIdStitch.Stitch` refuses colliding positive IDs as `DuplicateParcelId`; provide `StitchWithRebase` (used by `VesselIdHarness`) to alpha-rename part IDs into disjoint scopes and return the `old -> new` map for clause rebasing.
  - **Self-critique on my Phase 1 `VesselIdBodyKey`:** Make sure `0` always stays `0` while distinct positive IDs rename sequentially `1, 2, ...` in canonical `(nc, slot)` order — and adopt Codex's note (`:186-188`) that goal-paired keys rewrite goal parcel references jointly under the same alpha map.

### Vote 4 — Incubated `VesselIdText` Syntax: **Option A (Agy — Inline `C 4 F [1#0,2#1]` / `C 4 L [1#0,2#0]`)**
- **Why:** Codex's `O c2 F ...` collides with Core's `O` (`Port`) line. Claude's `C 4 >0,1` cannot express explicit positive vs. anonymous `0` IDs needed by Vote 3A. Option C (`Q` companion line) duplicates the cell's stock across two lines, inviting sync mismatches on manual fixtures. Option A keeps capacity, discipline, and parcel list on **one atomic `C` line**, supports empty ordered cells (`C 4 F []`, `C 4 L []`), supports `K = 1` shorthand (`C 4 F [1,2]`), derives `InitialVec`/`InitialN` automatically from the list, and collapses verbatim to `VesselTypedText` when `F`/`L` is absent.

### Vote 5 — Buried-Parcel LIFO Planner Strategy: **Option A (Combine Agy + Claude)**
- **Why:** Both families of LIFO dead-end garage bodies occur naturally:
  1. **Existing-pipe / spare staging (Claude):** `@0: recruit|ungate s->t`, `@j: cut s->t` + `@j: open s->dst` (with `j ∈ {k, k+1, k+2}` where `k = ceil(d / w)`), plus optional `@j+1: reverse s->t` restore if blockers are protected.
  2. **Dynamic staging / head-block clearing (Agy):** 1-step `@0: add oc-stage 1 #bk` on distinct-kind `HeadBlocked`, and 2-step `@0: retarget pk oc stage` + `@d: retarget pk oc dst` (or `add`/`cut`/`add`) for same-kind buried targets when no staging pipe exists yet.
- **Guards to enforce:** Keep Claude's tight bound (`d <= 4`, `<= 3` staging cells, `<= 9` candidates/anchor) + `PlanRecordingMeter`; **never** route a protected blocker into a `Bag` or `*` cell (Codex `:199` — prevents collateral `IdentityErased`); and fix Claude `:266` — when no staging room exists and the finite candidate set is exhausted *without* hitting the meter/budget, report `Found = false` with `BestPartial.Verdict = NotReached` (reserve `Unresolved` strictly for missing proof, refusals, or meter/budget exhaustion).

---

## 3. Summary Ballot

- **Vote 1:** **Option A** (Thin inert hooks in `Typed/` + `Identity/` wrapper, gated by `I0` trace hash + `VesselIdEdits`/`Reresolve` guards)
- **Vote 2:** **Option A** (Single winning pipe offers maximal contiguous admissible head prefix up to `Width`)
- **Vote 3:** **Option A** (Explicit positive IDs `> 0` + `Id = 0` anonymous tokens for `*` and `Bag`, zero runtime minting + `StitchWithRebase`)
- **Vote 4:** **Option A** (Inline `C 4 F [1#0,2#1]` / `C 4 L [1#0,2#0]`, empty `C 4 F []`, `K = 1` shorthand `C 4 F [1,2]`)
- **Vote 5:** **Option A** (Combined Claude existing-pipe/spare + Agy `retarget`/`add` buried-parcel anchors, bounded `<= 9` candidates/anchor)

## 4. Top 3 "Must-Fix Before Coding" Traps
1. **`Exits` `pay == false` & `K == 1` Quantum-Cap Gap in the `Typed/` Hook:** Apply the ordered head-kind payability check ONLY when `pay == true` (`q<c>`, never `o<c>`), and enable `MaxQuantumWorkPerTick` whenever `OfferPolicy != null` (even at `K == 1`), aborting the tick atomically on cap hit.
2. **Live Edit & `Reresolve()` Safety Wrapper (`VesselIdEdits`):** Wrap `VesselTypedEdits` to reject `Cost != 1` on pipes touching ordered owners (even at `K == 1`, across `add`/`cost`/`plug`/`retarget`/`reverse`/`use`), refuse `fill` on ordered cells, sync `CellDisciplines`/`InitialParcels` on `cell` append, and re-key `ParcelLedger` by `(Machine, Cell)` across `Reresolve()`.
3. **Kind-Symmetry Soundness in `VesselIdBodyKey`:** Follow `VesselTypedBodyKey.cs:34` — only admit full `K!` kind symmetries when NO `Bag` cell has a multi-kind outgoing pipe (since `Bag` `_krot` starts at `0`, while ordered cells ignore `_krot`); keep `0` fixed during `O(N)` positive-ID alpha-renaming so anonymous and tracked parcels never collide.
