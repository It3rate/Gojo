# M3b Phase 2 Cross-Review and Ballot — Claude

**Verified against `Gojo.EncodingC/Vessel/Typed/` at `0b168dcb`.** I changed two of my own Phase 1 positions:
- **Vote 1:** I now vote for zero-touch, and withdraw my hooks proposal.
- **Vote 3:** I now vote for anonymous `Id = 0`, and withdraw my minting proposal.

Both reversals rest on code facts, given below.

## Converged items: confirmed, with three hidden traps

Items 1–6 are confirmed. Three traps come with them.

**T1 (items 2 and 5): key the ledger by owner `(Machine, Cell)`, never by gid.**
- `Resolve()` rebuilds `Gid` and `Cells` machine-major on every `Reresolve()` (`VesselTypedRuntime.cs:96-124`).
- A live `cell` edit on machine 0 therefore shifts every later machine's gids. Rotors survive only because `Reresolve` remaps them by `Cells[g]` (`:100-113`).
- A parcel ledger indexed by gid would silently attach the queues to the wrong cells after the first structural edit.
- The test needs `@t: cell 3 0` on M0 while M1 holds a Fifo, and must check that M1's order is unchanged.

**T2 (item 6): identity needs its own edit gate. `VesselTypedEdits` is not order-aware.**
- `fill` writes `tm.State.Vec[ci]` directly (`VesselTypedEdits.cs:119`). On an ordered cell this desynchronizes the queue from the counts.
- `cost` refuses non-unit cost only when `KindCount >= 2` (`:67-82`). A K=1 ordered cell would accept `cost 0 2`.
- Fix: `VesselIdEdits` must pre-check before delegating:
  - refuse `fill`, `cap` below the queue length, and `cost ≠ 1` on any pipe touching an ordered owner;
  - re-validate `retarget`, `reverse`, `reorient`, `use` and `plug` against the prospective graph (this is my M3a audit's H2, still relevant).

**T3 (item 3): `HeadBlocked` must not reuse Core `ShortAtSource` (Agy §Fork 2a).**
- `ShortAtSource` means *no stock*. Here stock exists and the order hides it.
- Emitting it pollutes the Core event stream that the Bag-only parity check compares against. If any ordered cell exists there is no parity claim, but downstream M1 anchors key on `ShortAtSource` and would propose "add supply".
- Fix: `HeadBlocked` is an Identity-only detail.

## Vote 1 — architecture: **B (zero-touch `Typed/`)**

I withdraw Option A. Checking the code shows the hooks buy much less than I claimed:
- **The recorder builds its own world.** `VesselTypedPressure.Record` constructs `new VesselTypedWorld(copy)` internally (`VesselTypedPressure.cs:149`). A `VesselIdWorld` cannot install hooks into the world that Certify, Planner and Harness actually replay, so Identity needs its own recorder anyway. The same holds for Certify (it calls `Record`) and Edits (T2).
- **The word and phase logic is private.** `Exits` (`:993`), `Narrow` (`:1330`) and `Judge` (`:1454`) are `private`. The head-aware `o`/`q` words would need a fourth hook, or a visibility change, on code that is still awaiting promotion.
- **The gid-keyed hook breaks under T1** unless it is also given a post-`Resolve` callback. That is five hooks, not "15 lines".
- **Typed would stop being an oracle.** Codex's point is decisive: an untouched `VesselTypedWorld` is the *independent* oracle. A hook-bearing one would be a component under test that is judging itself.

**Adopt Codex's exact shape:**
1. An all-Bag scene **delegates whole** to `VesselTypedWorld` and `VesselTypedPressure`, so parity holds by construction.
2. Mixed scenes run `VesselIdWorld`, whose Bag phases are ported verbatim with source-line anchors.
3. A **forced-general** mode runs the ported executor on Bag fixtures and diffs it against Typed: N, Vec, F/T/B/D, L, words, rotors, transfers, event order and refusal ticks. This mode is mandatory in CI.

**Promotion:** Core takes the one general executor. The Typed copy is deleted in the same commit.

## Vote 2 — throughput from an ordered source: **A (contiguous head run up to `Width`)**

- **Codex's reason for limiting to 1 is a conflation.** "Multi-pop across competing receivers needs coupled arbitration" would be true only if several pipes drew from one source.
- Under converged item 4, exactly one pipe `p_win` draws from a source per tick. Its destination accepts `acc ≤ r` units via `_irot`. Move commits `seq[0..acc-1]`: `Runtime.cs` Move loops `u < count` over `offerSeq[key]`. That is a head prefix whatever the other receivers do.
- **No rollback is ever needed.** The competition at the *destination* is between different sources, and per-source prefix commit is already the M3a law.
- **Width-1 per tick has a cost.** It silently changes the meaning of `Width` on every ordered cell. A `Width = 3` conveyor feeding a ticket line would move at a third of its speed, a semantic trap that authors would hit before planners do.
- **Required documentation and test (`J1`):** with unit-by-unit semantics, `Lifo → Lifo` at `Width = 2` inverts the order, `[A,B]` → `[B,A]`, while `Fifo → Fifo` preserves it. This is physical (plates moved one at a time), but it needs a named test so nobody "fixes" it.
- **Run termination:** the run ends at the first unit `p_win`'s mask does not admit, at the end of the queue, or at the quantum cap. In the cap case the run is truncated, never split across pipes.

## Vote 3 — parcel IDs: **A (explicit positive seeds plus anonymous `Id = 0`)**

I withdraw my minting and handles proposal. The stress tests settle it:
- **Coat check with a Bag cloakroom.**
  - Under minting, the coat comes back through `Bag → Fifo` with a *fresh* positive Id q ≠ p. That is indistinguishable from a counterfeit swap, so the harness would report `IdentitySwap` where the truth is `IdentityErased`.
  - Under Option A it returns as `0#k`. The erasure is visible in the token itself, and `IdentitySwap` stays reserved for "a *different positive* Id of the same kind arrived". That is exactly Agy's taxonomy.
- **Reverse discipline discovery.** The driver's seeds `[1#0, 2#1]` come out as:
  - `[1,2]` from a Fifo body: Preserves;
  - `[2,1]` from a Lifo body: Reverses;
  - `[0,0]` from a Bag body: Erases.
  
  Minting would produce `[7,8]`, and "Erases" would have to be inferred from "Ids not in the entry set", which is a negative inference over the whole ledger. Option A makes it a local read.
- **Invariant simplicity.** "No positive Id is ever created after the seeds" is a one-line check per tick, and so is "at most one occurrence". Minting needs a mint table and handle resolution in every clause.
- **Keep from my proposal:** composition must alpha-rename the parts' seeds to disjoint scopes and return the old→new map for goal rebasing (Codex states this too). Without it, stitching two bodies that both seed `1` raises `DuplicateParcelId`.

## Vote 4 — text: **C (separate `Q` line), using Agy's `id#kind` tokens**

- **Collision check.** I checked the tags in `VesselTypedText.cs:41-173`: V, T, M, C, P, L, G, A, O, K and J. **`O` is taken** (ports, `:140`), so Codex's `O c2 F …` is a hard collision. **`Q` is free.**
- **Why C over A:**
  - A `Q` line leaves every `C` line byte-identical to Typed text. Lowering means dropping the `Q` lines, and `WorldRevisionOf` for all-Bag scenes is unchanged by construction.
  - Option A puts `F`/`L` inside the `C` grammar, so the Typed parser must be changed or pre-lowered for every cell. It also reuses `L`, the landmark tag letter, which makes grepping ambiguous.
- **Format:** `Q <cell> F 1#0 2#1` (front first) and `Q <cell> L 1#0 2#0` (bottom first). `0#k` is an anonymous token. An empty `Q <cell> F` is allowed.
- **Validation:** the queue length must equal `InitialN`, and the kind histogram must equal the `C` vector. A `Q` on a proxy or `*` cell is refused.
- My own `>0,1` syntax carried no Ids, so it is dead under Vote 3A.

## Vote 5 — buried-parcel planner: **A (both families), with an off-by-one fix**

**Hidden bug in Agy's K3 (and the same risk in mine).**
- An edit `@t` is applied **before** tick `t` runs (`VesselTypedPressure.cs:168-170`: `Apply(t, world)` and then `Tick`). `@0` is applied before `Init`.
- Agy's `@0: retarget → stage` and `@1: retarget → dst` therefore both take effect before *any* tick. With d=1, tick 1 pops the blocker B **into the target cell**. That is a wrong delivery, plus contamination.
- **Correct rule:** with `w = width(stage pipe)` and `k = ceil(d / w)`, the switch edit goes at **`@k+1`**. My own candidate set (`j ∈ {k, k+1, k+2}`) contained the bad `j = k`. It should be `{k+1, k+2, k+3}`.
- Agy's retarget syntax is also wrong. Core requires `retarget <pipe> <a>-<b>` (`VesselEdits.cs:225-231`), not `retarget pk oc s`.

**Second trap: close the extraction door while staging.**
- With converged item 4, if the exit pipe to the target is open while the staging pipe is open, `_orot` alternates between them. Blocker B then goes to the target on alternate ticks.
- Every staging candidate must therefore cut or gate the extraction pipe at `@0` (Codex states this), or use a mask that excludes the blocker's kind. Same-kind blockers cannot be masked, so cutting is mandatory there.

**Combined family (bounded):**
1. Recruit, ungate or cut existing pipes (mine). These are preferred, because they are fewer structural edits.
2. `retarget` or `add` to a staging cell (Agy's). Needed when there is no staging pipe.
3. Optional restore when blockers are protected (Codex: "no collateral erasure of a protected B").

**Acceptance per candidate** follows Codex's witnesses: a witnessed B crossing into staging, A exposed, then A delivered with the Id kept.

**Bounds:** `d ≤ 4`, ≤ 3 staging cells, ≤ 2 families, and 3 timings, so ≤ 18 candidates per anchor. All of them go under `PlanRecordingMeter` (`VesselTypedPlanner.cs:28,102`), and an exhausted budget returns `Unresolved`.

## Other bugs spotted

**Agy, Fork 3 code.** `dstId = (Bag || Coarsened) ? 0 : Id` is right for the destination, but it is computed *inside the Accept loop*. That ties the ledger to Accept and duplicates Move's prefix logic.
- Build `acceptSeq` as pipe keys only, as Codex does.
- Resolve parcels in Move from `offerSeq[key][0..acc-1]`. A single commit list then drives Vec, the queue and the evidence (Codex's "one committed move list").

**Agy, BodyKey.** The first-occurrence renaming must rewrite **goal and clause bindings jointly** (Codex). Otherwise two keys that are equal under renaming pair with clauses that name different parcels.

**Codex, Fork 2.** "Width still limits bags, but cannot buy multi-pop" contradicts its own overtaking proof, which already holds for a run committed as a prefix (see Vote 2).

**Codex, quantum cap.** Codex says that on cap, the tick should be aborted "including cursor/recruit effects". That is a transaction that Typed does not implement: Typed truncates and flags the tick, it does not abort it.
- Keep the Typed semantics: truncate, flag `QuantumWorkCapped`, and let Certify return Refused, then Unresolved.
- Delegated scenes then match the forced-general ones.

**Mine.** Option A's `AfterSettle` ran *before* Judge but *after* the Typed invariants. The ledger's histogram check was then coupled to the internal order of Typed. This is moot under Vote 1B.

---

## Ballot
- **Vote 1: B.** `Typed/` stays a zero-touch oracle. All-Bag scenes delegate whole. Mixed scenes run a ported executor with a mandatory forced-general differential (my hooks are withdrawn: `Record` builds its own world at `:149`, and the phases are private).
- **Vote 2: A.** One door per tick, offering a contiguous head run up to `Width`. Prefix commit already proves there is no overtaking. Lifo→Lifo inversion is a documented test.
- **Vote 3: A.** Positive Ids come only from seeds, and `*` and `Bag → ordered` give `Id = 0`. Composition alpha-renames to disjoint scopes with a rebase map (my minting is withdrawn).
- **Vote 4: C.** A separate `Q <cell> F|L id#kind …` line, because `O` collides with ports and `C` lines stay byte-identical to Typed.
- **Vote 5: A.** Both families. The switch edit goes at `@ceil(d/w)+1`. The extraction door is closed during staging. ≤ 18 candidates, metered.

**Must-fix before coding:**
1. **Ledger keyed by owner `(m, c)`, not gid** (T1). Add a live `cell` edit test on an earlier machine.
2. **`VesselIdEdits` gate** that refuses `fill`, `cost ≠ 1` and `cap < queue length` on ordered owners, and re-validates every pipe or seam edit on the prospective graph (T2).
3. **Planner edit timing.** Switch at `@k+1`, never `@k` (edits apply before tick t). Close the extraction door while staging. Add a `d = 1` same-kind regression where tick 1 must not deliver B.
