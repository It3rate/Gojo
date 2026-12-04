# Milestone 3 Strategy Take (Agy)

## 1. Sequencing: Lead With `W-typed` Alone — Do Not Conflate With `W-identity` or `W-mobile`

- **Recommendation:** Make **M3 = `W-typed` only** (shared-capacity multi-kind stock). Keep **`W-identity`** (individual parcels, FIFO/LIFO order, exact-same-unit return) strictly separate as **M3b or M4**, and defer **`W-mobile`** (relocating filled containers across scenes) to **M4** alongside boundary-governed epistemic scopes (`W-belief`).
- **Why `W-typed` leads decisively:**
  1. **Empirical pressure:** `W-typed` is the *only* physical wall that leaked into `T2` in the 36-item blind benchmark (`B05` conveyor reject diverter, plus `A10` mixed cargo), and 2 of the 3 out-of-scope wall items in the Post-M2 Blind Sanity Check (*gravy fat separator*, *selective coffee filter*) independently hit `W-typed`.
  2. **Clean algebraic closure:** Replacing scalar cell counts `n : int` with a small fixed-arity integer vector `n[0..K-1]` under one shared scalar capacity `Sum(n) <= cap` preserves `VESSEL-3`'s exact integer conservation, 4-state ODV words, and rotor mechanics — with `K = 1` collapsing bit-for-bit to `VESSEL-3`.
- **Why conflating `W-typed` + `W-identity` is a trap:**
  - It is tempting to "unify" both by giving every unit a unique parcel ID inside an ordered cell queue (`[id1, id2, ...]`). **Do not do this.** Parcel queues destroy bulk-state symmetry: a vessel holding 5 units of kind `#0` and 3 of kind `#1` stops being a tiny canonical state `(5, 3)` and becomes an exponentially branching permutation of IDs, breaking `VesselBodyKey` sharing and forcing every pipe to pick an arbitrary queue policy (FIFO vs. LIFO vs. priority).
  - Bulk selectivity (`W-typed`) and individual tracking/ordering (`W-identity`) are **orthogonal** algebraic layers. Solve bulk shared-capacity multi-kind stock cleanly first; add distinguished parcels/queues only when we explicitly target `A06/A07`, `B10`, and FIFO/LIFO in `M3b`/`M4`.
- **Why `W-mobile` waits for M4:** Carrying a filled container dynamically rewires containment seams mid-run, which directly couples to who observes the move (`W-belief`). Incubating `W-mobile` with M4's boundary scopes avoids building throwaway dynamic-seam machinery twice.

---

## 2. Incubation vs. Direct Core Extension: Incubate in `Gojo.EncodingC` First, Promote Only After Conformance

- **Recommendation:** Follow `AGENTS.md`'s *Encoding Reuse And Promotion* rule strictly: **incubate the `W-typed` spike inside `Gojo.EncodingC/Vessel/Typed/` first**, keeping all **18 `Gojo.Encoding/Core/Vessel/` files SHA-256 frozen** during M3.0–M3.2, and promote additively into `Core` only after the spike proves itself on real M1/M2 gates and a blind sanity check.
- **Concrete trade-offs:**
  - *Direct Core edit on Day 1* avoids a temporary shim, **but** forces churn across 18 promoted files while the hardest semantic edge cases are still unsettled: shared-room contention across mixed kinds, unselective pipe kind-splitting order, kind-relabel invariance in `VesselBodyKey`, and per-kind vs. total landmark syntax.
  - *Incubation first* costs one small parallel prototype namespace (`Gojo.EncodingC/Vessel/Typed/`), **and buys:** (a) zero risk to the `899/899` baseline and `36/36` sealed corpus during iteration, (b) a mandatory **`K = 1` differential equivalence gate** verifying the typed runtime matches promoted `VESSEL-3` tick-for-tick on all 36 blind corpus items before promotion, and (c) clean deletion/revision of any grammar choice that fails in M1 planning or M2 discovery.
- **Promotion criterion:** Promote into `Gojo.Encoding/Core/Vessel/` only when `K = 1` is 100% syntax- and trace-identical to `VESSEL-3`, all `899/899` + `36/36` tests stay green unchanged, and the new `W-typed` blind benchmark passes.

---

## 3. Smallest Pure `W-typed` Substrate Design (Zero Floats, Zero English Strings, Anti-Bloat)

- **Anonymous integer kinds only (`0 .. K-1`):**
  - Optional program/machine header `K <arity>` (default `1` = exact `VESSEL-3`; hard cap `K <= 4` in M3). Kinds are pure opaque integers `#0, #1, ...` — **never** `"water"`, `"sand"`, `"fat"`, or `"defect"`. Meaning emerges strictly from pipe masks, gates, landmarks, and driver ports.
- **Shared-capacity cells:**
  - Each finite cell `c` keeps one scalar `Cap[c] : int?` (`null` = `*` exterior) and an integer vector `N[c][0..K-1]` satisfying `N[c][k] >= 0` and `Sum_k N[c][k] <= Cap[c]`.
  - Syntax: `C <cap> <n0>[,<n1>,...]` (`C 4 0` defaults to all zeros; `C 4 2,2` = 2 of `#0` + 2 of `#1` sharing cap 4).
  - **Exact per-kind conservation:** For every kind `k`, total finite stock of `k` changes only by accepted transfers across `*` exteriors (zero transmutation/alchemy).
- **Selective vs. unselective pipes + integer kind rotor:**
  - Each pipe gains one integer bitmask `KindMask` (omitted = `(1 << K) - 1`, all kinds = exact `VESSEL-3`). Syntax: `P 0-1 1 #0` (passes `#0` only), `P 0-1 1 #0,1` (passes `#0` or `#1`), `P 0-1 1` (unselective).
  - **Deterministic zero-float contention:** On `Offer`, when a pipe can pull multiple kinds present in source cell `g`, a **per-cell kind rotor** (`_krot[g]`, cycling round-robin over `KindMask`-permitted kinds with available stock, 1 unit per step up to `pipe.Width`) selects exact integer units — matching `VESSEL-3`'s `_orot`/`_irot` philosophy with zero floats and zero kind-0 favoritism. On `Accept`, the existing `_irot[g]` pipe rotor allocates remaining shared room `Cap[g] - Sum(N[g])` 1 unit at a time.
- **Landmarks:**
  - Keep `n<c>` = total count `Sum_k N[c][k]` and `m<c>` = shared remaining room `Cap[c] - Sum_k N[c][k]`.
  - Add per-kind count `n<c>#<k>` (and per-kind pipe transfer `t<p>#<k>` / `f<p>#<k>` only if a concrete fixture needs it). Notice that *clogging* (`m0 == 0` because `#1` filled shared room!) and *layer depletion* (`n0#0 == 0` while `n0#1 > 0` for a gravy separator!) fall out immediately with zero special rules.
- **Pressure, Diff & Body Key:**
  - `VesselAcceptedTransfer` adds `int Kind` (default `0`). `ShortAtSource` fires whenever a pipe has zero source stock matching its `KindMask` (even if non-matching kinds sit in the cell); `BlockedByRoom` fires on shared room exhaustion.
  - `VesselBodyKey` canonicalizes **both** cell permutations and anonymous kind permutations (under the same 720-cap + `Unique` fallback), while `VesselFacetBinding` pins which kind indices a slice's ports refer to.
- **Anti-bloat in M1 & M2:**
  - **Never** branch over all `2^K - 1` masks in `VesselBinder` or `VesselMotifEnumerator`. Extract the exact offending/missing kind `k` directly from failing `VesselFlowTerm(Kind: k)` / `VesselCountClause(Kind: k)` / `VesselAcceptedTransfer.Kind`, so M1 only emits `#k`-targeted or unselective edits (`O(1)` per anchor). Cap M2 discovery at `K = 2` (binary pass/block contrast) so motif/atom spaces stay small and polynomial.

---

## 4. Payoff for M1 (Planning/Repair) & M2 (Nouns/Affordances/Discovery)

- **Benchmark walls & everyday concepts unlocked immediately:**
  - **`B05` (Conveyor Reject Diverter — the lone `T2` wall):** Mixed `#0`/`#1` stream enters one shared port; selective pipes route `#0` to accept and `#1` to reject without cheating via pre-split inputs.
  - **`A10` (Mixed Cargo Hold):** Shared capacity causes cross-kind contention (`#0` filling room blocks `#1`), enabling M1 to spawn subgoals like *"unload `#1` to make room for `#0`"*.
  - **Post-M2 Sanity Check Walls (*Selective Coffee Filter*, *Gravy Fat Separator*, *Water-Filter vs. Sand-Sieve*):** Genuine `#0`-filters pass `#0` and retain `#1` (and clog if `#1` saturates shared capacity), cleanly defeating the count-weir (`A4 body_a`) and quota-counter (`A4 body_b`) hacks that fooled M2!
  - **M2 Contextual Reuse & Collateral:** Using an unselective colander as a coffee filter now visibly fails selectivity (contaminating the collector with `#1`), and reverse S/G induction learns *"passes `#0`, blocks `#1`"* directly from mixed-stream harness trials with zero English tags.
- **Minimal additive `Plan/` & `Nouns/` extensions:**
  - Add optional `int? Kind = null` to `VesselCountClause` and `VesselFlowTerm` (`null` = total across all kinds).
  - Add kind-aware anchor extraction + `#k`-mask / reject-route edit skeletons in `VesselBinder` (e.g., `filter <pipe> #<mask>` or `add <a>-<b> <w> #<k>`).
  - Parameterize `ReachRoleAtom` and `LeakRoleAtom` in `VesselRoleAtoms` by `int? Kind` (plus an optional `SharedRoomClog` check) so reverse induction separates selective filters from unselective chutes cleanly.

---

## 5. Biggest Trap / What NOT to Do in M3

**#1 Architectural Mistake to Forbid Upfront: Turning M3 into an omnibus `VESSEL-4` ("typed + queued parcel IDs + reactions + continuous ratios").**

Specifically forbid these 5 shortcuts before writing a line of M3 code:
1. **No parcel queues / unique item IDs inside `W-typed`.** That conflates `W-identity` with `W-typed`, blows up canonical state keys, and forces arbitrary queue disciplines onto bulk flows.
2. **No English kind tags or property tables** (`"water"`, `"oil"`, `density`, `viscosity`). Kinds remain anonymous integers `0..K-1` whose behavioral distinctions live strictly in pipe masks, gates, and landmarks.
3. **No alchemy / kind transmutation (`#0 + #1 -> #2`).** Preserve exact per-kind conservation; chemical/manufacturing transformation is a separate future concern.
4. **No floats or proportional fractional splitting** for mixed outflows. Use exact integer kind-rotors (`_krot`).
5. **No premature Core mutation.** Do not touch the 18 SHA-locked Core files until the `Gojo.EncodingC` incubation spike passes `K = 1` bit-for-bit parity on all 36 blind corpus items plus `A10`, `B05`, and fresh `W-typed` blind tests.

---

## 6. Recommended M3 Staging & Concrete Forks to Settle Next

- **M3.0 — Incubated `W-typed` Kernel (`Gojo.EncodingC/Vessel/Typed/`):** Shared-capacity vector cells, `KindMask` pipes, `_krot` contention, `n<c>#<k>` landmarks, typed `Pressure`/`Diff`, and a **mandatory `K = 1` differential gate** proving bit-for-bit tick equivalence against promoted `VESSEL-3` on all 36 blind corpus items (`72/72` probes).
- **M3.1 — Wall-Breaking Suites + M1/M2 Integration:** `B05` reject diverter, `A10` mixed cargo hold (including M1 *"unload `#1` to unblock `#0`"* subgoal planning), selective *coffee filter* vs. unselective *colander* vs. *gravy fat separator* (defeating M2's count-weir/quota hacks), kind-aware `VesselBodyKey`, and reverse S/G induction of selectivity (`passes #0`, `blocks #1`).
- **M3.2 — Blind Sanity Check & Core Promotion Gate:** Run a fresh stripped blind test on unseen `W-typed` concepts; only once grammar, rotors, and M1/M2 adapters stabilize with zero regressions (`899/899` + `36/36`), promote additively into `Gojo.Encoding/Core/Vessel/` and update the Core SHA lock.

**Three crisp design forks for Phase 1 (`m3_plan`):**
1. **Exterior `*` supply semantics:** Does a pipe from `*` with `KindMask = #0,1` draw via `_krot`, or must `*` sources declare a single kind (`#k`) to stay unambiguous? (Leaning: allow `#k` for pure supplies and `_krot` for mixed supplies so both pure and mixed streams are trivial to drive.)
2. **Kind-rotor scope:** Per-cell `_krot[g]` vs. per-pipe `_krot[mi, p]` (per-pipe avoids hidden cross-pipe coupling when two selective pipes share a cell, while per-cell keeps fairness across parallel unselective pipes).
3. **Cross-machine `Kind` alignment:** Require explicit program-wide kind arity `K` with anonymous indices `0..K-1` aligned across stitched machines (like `Orient`), or allow per-port kind remapping at stitch seams? (Leaning: program-wide anonymous indices `0..K-1` first, matching `VESSEL-3`'s simplicity, with `VesselBodyKey` canonicalizing kind permutations on isolated bodies.)
