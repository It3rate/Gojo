# Milestone 3 Second Consultation Response (Agy)

The user's three points expose two real flaws in the Round-1 strategy takes — including one in my own (`m3_strategy_agy.md`) and one in Claude's (`m3_strategy_claude.md`). Below is my candid reassessment, with concrete examples and a tightened M3a proposal.

---

## 1. Buyer ↔ Seller Dual Stitching: Why Local Kinds + Seam Maps Beat Global Kinds

Take **Buyer ↔ Seller** exchanging currency for goods, and extend it to a chain **Farmer → Grocer → Customer**:

- **Separate untyped ports (already in `VESSEL-3`):** When currency and goods never share one container, two untyped ports (`port 0 = out`, `port 1 = in`) already express Buyer ↔ Seller and Farmer → Grocer → Customer cleanly. Perspective flip is simply port polarity reversal (`In ↔ Out`) plus `Orient` reflection on signed words — **except** note that pipe ownership (who actively pulls vs. passively holds, like M1's *Giving* vs. *Taking*) is a real causal asymmetry, not a mere perspective bit.
- **Global anonymous kinds (`0..K-1`, Claude's & my Round-1 take) — BROKEN FOR COMPOSITION:** Suppose a reusable `Trader` template defines local `#0 = what I give` and `#1 = what I receive`. Under global kind IDs, you **cannot stitch two `Trader` instances face-to-face** without rewriting one machine's internal kind numbers! Worse, in *Farmer → Grocer → Customer*, Grocer's incoming produce and outgoing produce would force every independent library template in the repository to agree on a hidden global kind enum — recreating global English tags in numeric disguise.
- **Machine-local kinds mapped at stitch seams (Codex's take + User's dual-stitching insight) — THE RIGHT LAW:**
  - `VESSEL-3` already makes cell indices, port lanes, and `Orient` **strictly machine-local**, translating them at `VesselPartBinding` seams. Making kinds machine-local (`0..K-1`) with an explicit integer **seam kind map** preserves that exact locality law!
  - **Buyer ↔ Seller perspective flip becomes a clean algebraic dual:** Stitch two copies of one `Trader` archetype with swapped seam correspondence `(A.#0 ↔ B.#1, A.#1 ↔ B.#0)` and opposing port polarity. Flipping Buyer ↔ Seller swaps `Part 0 ↔ Part 1` and inverts the seam map — **zero edits to either machine**.
  - **Noun ↔ Verb dual stitching fits the same pattern:** In M2, `VesselFacetBinding` already pairs a Verb slice's driven ports (`In/Out`) onto a Noun's exposed lanes while keeping the Noun's internal avoidances (`P~`, norms) intact. Adding a seam kind map lets a single typed verb slice (e.g., *"separate `#0` from `#1`"*) bind onto bodies whose internal kind indices are swapped, with zero relabeling drift.

**Revision to my Round-1 position:** I drop global anonymous kinds and adopt **machine-local kinds with explicit seam kind maps** (defaulting to identity `0→0` when `K=1` or omitted).

### Concrete Dual-Stitching Law (Perspective Flip & Chains)
- **Single-port typed exchange (Buyer ↔ Seller sharing one counter/tray):**
  - One archetype `Trader` owns a counter cell `c0` with local `#0` ("what I put down") and `#1` ("what I take up").
  - Stitching `Buyer (Part 0)` ↔ `Seller (Part 1)` attaches a seam map `{0↔1, 1↔0}` on the shared tray plus opposing `In/Out` polarity. Flipping Buyer ↔ Seller swaps `Part 0 ↔ Part 1` and inverts the map — identical physics, inverted perspective, zero edits inside either machine.
- **3-party chain (`Farmer → Grocer → Customer`):**
  - `Farmer` exposes local `#0` (produce) and `#1` (cash); `Grocer` keeps one shared stall cell holding local `#0` (inventory) and `#1` (till) or two separate cells; `Customer` exposes local `#0` (cash) and `#1` (produce).
  - Seam 1 (`Farmer ↔ Grocer`): `Farmer.#0 ↔ Grocer.#0`, `Farmer.#1 ↔ Grocer.#1`.
  - Seam 2 (`Grocer ↔ Customer`): `Grocer.#0 ↔ Customer.#1`, `Grocer.#1 ↔ Customer.#0`.
  - Neither `Farmer` nor `Customer` needs to know the other's local kind numbering — local seam maps compose associatively!
- **One subtle rule to watch in M3a:** On a **many-to-one** seam (`{#0, #1} → #0`, pouring mixed sand+water into a `K=1` slurry bucket), the seam is valid ONLY in the **Into-K1** direction (coarsening); attempting to read `#0` vs. `#1` *back out* of a `K=1` receiver is a **refusal / `PortMismatch`**, because a `K=1` machine cannot invent a distinction it never stored!

---

## 2. "Slurry / Bulk Contents" Until a Machine Cares — And Why to Drop World-Level `rank`

The user's sand+water and gravy examples cut right to the heart of **Fork 1**:

### A. Drop world-level `rank` (pushback on Claude §3)
- Claude proposed a world-level integer `rank` per kind (`rank(broth) > rank(fat)`) plus `<` / `>` draw-side tokens on pipes. **Reject this.**
- A world-level `rank` is a hidden global physical-property table ("density") in disguise. The *exact same* two substances can separate by **density** in a gravy separator (`#0` bottom, `#1` top), by **size** in a mesh sieve (opposite order), or by **defect status** on a conveyor (`B05`). One global scalar order cannot express multiple separation mechanisms, and it forces every ordinary unselective world to carry stratification metadata nobody uses.
- **Model the oil separation line structurally inside the separating machine instead:**
  - **Gravy separator (bottom spout draws broth `#0` first, fat `#1` only after the oil line reaches the spout):**
    - `C 6 3,3` (shared jug holding 3 broth `#0` + 3 fat `#1`)
    - `L n0#0 0` (**the structural oil separation line**: `+` while broth remains below the fat, `0` when the oil line hits the spout!)
    - `P 0-1 1 #0` (draws `#0` whenever present)
    - `P 0-1 1 #1 ?L0:0` (draws `#1` *only* after `#0` is depleted!)
  - **Ordinary top-pouring jug (fat `#1` pours off the top first, broth `#0` after):**
    - `L n0#1 0`, `P 0-1 1 #1`, `P 0-1 1 #0 ?L0:0`.
  - **Coffee filter (passes liquid `#0`, retains grounds `#1`):**
    - `P 0-1 1 #0` only! If `#1` fills shared capacity `c0`, shared room `m0 == 0` **clogs the filter** automatically.
  - **Conveyor reject diverter (`B05`):**
    - `P 0-1 1 #0` (to accept bin) + `P 0-2 1 #1` (to reject bin), gated on `L n0#1 0` if actuation is required.
  - **Zero global `rank`, zero physical-property tables, zero English labels** — every separation law lives strictly in machine topology + landmarks!

### B. Slurry vs. Reversible Mix (Alignment + One Sharp Physical Boundary)
- **Where we align completely:** Ordinary unselective machines (plain buckets, tables, chutes) should stay **kind-blind** — reading/writing aggregate `n<c>` (total contents) and `m<c>` (shared room), and running pure `K=1` (`VESSEL-3`) whenever no machine or goal in the scene distinguishes kinds.
- **Where we must draw a crisp boundary:** If sand (`#1`) and water (`#0`) are poured into a **plain bucket** first and *later* poured into a **coffee filter**, literally collapsing `(n0, n1)` into one scalar `n0 + n1` inside the bucket would destroy the water/sand composition before it ever reaches the filter!
- **Clean two-case resolution:**
  1. **Reversible mix (sand+water entering a plain bucket on its way to a filter):** Keep the tiny integer vector `(n0, n1)` inside shared-capacity cells while letting **unselective bulk pipes (`P 0-1 1`, no `#k` selector)** transfer contents via a deterministic integer **kind rotor** (`_krot`, 1 unit at a time across present kinds — zero floats). The bucket never inspects `#0` vs. `#1`, yet downstream filters still see exact composition — and an unselective *colander-as-coffee-filter* naturally contaminates the collector with `#1`! (Note: this pushes back on Codex's "single-lane pipes only" rule — without an unselective bulk pipe, you cannot naturally model an ordinary bucket dumping slurry or a colander failing selectivity!)
  2. **Irreversible slurry collapse (explicit loss of distinguishability):** When a `K=2` port stitches into a **`K=1` machine** via a **many-to-one seam map** (`{#0, #1} → #0`), both kinds genuinely merge into one undifferentiated bulk `"contents"` lane inside that receiver — making loss of separation an explicit, honest boundary operation!

---

## 3. Multiple Ports vs. Multiple Kinds Sharing One Port — And the Cleanest M3a Architecture

### The Crisp Structural Boundary
- **Use separate untyped ports (already `VESSEL-3`)** whenever streams travel on physically distinct channels that never compete for the same volume or pass through the same opening: *Buyer ↔ Seller* (cash port vs. goods port), *hot tap + cold tap*, *dual-outlet dispenser*, *two-key quorum*.
- **Use `W-typed` (M3a)** strictly when distinct kinds **share one finite container or one physical opening**, so that:
  1. Kind `#1` can **steal shared room** and block/clog Kind `#0` (*mixed cargo hold `A10`*, *clogged coffee filter*), **or**
  2. An unselective opening lets Kind `#1` **contaminate** Kind `#0` unless filtered or diverted (*coffee filter vs. colander*, *conveyor reject diverter `B05`*, *gravy separator vs. ordinary jug*).
- **Diagnostic test:** *Can Kind A exhaust Kind B's room in one cell, or pass through the same port unless blocked?* If **no**, keep it multi-port untyped. If **yes**, it genuinely needs `W-typed`.

### Cleanest, Smallest M3a Architecture (Unified Synthesis)
1. **Incubate, Prove Parity, Promote Once (Delete Spike):** Build `W-typed` in `Gojo.EncodingC/Vessel/Typed/` first (18 Core files SHA-locked during iteration). Gate promotion on bit-for-bit `K=1` parity across all `899` tests, all `36/36` blind corpus items (`72/72` probes), and randomized VESSEL-3 differential runs; then promote into Core behind a `V 4` header and delete the spike so `VesselCertify.Path` remains the sole judge.
2. **Machine-Local Kinds (`0..K-1`, cap `K <= 4`, default `K=1`) + Seam Kind Maps:**
   - Cells: one shared `Cap[c]` with `Sum_k N[c][k] <= Cap[c]` and exact per-kind conservation (zero alchemy/transmutation).
   - Seams: explicit local kind correspondence (bijection for dual stitching like `Buyer ↔ Seller`; many-to-one `{#0,#1} → #0` for explicit slurry collapse into a `K=1` machine).
   - Pipes: support **both** selective single-kind/masked pipes (`P 0-1 1 #0`) and unselective bulk pipes (`P 0-1 1` using exact integer `_krot`), sharing **one** unified destination room budget + `_irot` acceptance rotor (no separate-cell-per-kind cheats!).
   - Landmarks: bare `n<c>` (total), `m<c>` (shared room), and `n<c>#<k>` (local kind count) — **zero world-level `rank`**.
3. **Minimal M1/M2 Integration:** Optional `int? Kind` on `Count`/`Flow` clauses and `VesselAcceptedTransfer`; anchor-driven `#k` bindings in `VesselBinder` (zero `2^K` blind enumeration); `VesselBodyKey` canonicalizing cell + unpinned local kind permutations (720-cap + `Unique`); and `ReachRoleAtom`/`LeakRoleAtom` parameterized by kind for reverse selectivity induction.
4. **Core M3a Gate Suite:**
   - `K=1` bit-for-bit degeneracy parity (`899` + `36/36`).
   - Dual-stitching perspective flip (`Trader ↔ Trader` seam kind-swap + 3-party chain) + reversible mix vs. `K=1` slurry collapse.
   - `A10` mixed cargo (with M1 *"drain `#1` to unblock `#0`"* subgoal), `B05` reject diverter, *coffee filter* (with `#1` clogging) vs. *colander* (contamination), and *gravy separator* vs. *top-pouring jug* using structural separation lines (`L n0#0 0`), zero global `rank`.
   - Honest refusal/out-of-scope boundaries retained for FIFO/LIFO (`M3b`) and `W-mobile` (`M4`).

---

## Summary of Revised Fork Positions

| Fork | Round-1 Agy | Round-2 Agy (Revised) | Why |
|---|---|---|---|
| **Pipe draw / stratification** | `KindMask` + `_krot` | **Keep `KindMask` + `_krot` for unselective bulk; reject world-level `rank`** | Gravy separation line (`L n0#0 0` + `P ... #0` + `P ... #1 ?L0:0`) lives inside the separating machine; `_krot` enables plain slurry buckets & leaky colanders without floats. |
| **Kind coordinate scope** | Global `0..K-1` | **Machine-local `0..K-1` + explicit seam kind map** | Buyer ↔ Seller perspective flip & Farmer → Grocer → Customer chains prove global kinds break compositionality; many-to-one `{#0,#1}→#0` models irreversible slurry collapse cleanly. |
| **Core vs. Incubation** | Incubate then promote | **Incubate in `EncodingC/Vessel/Typed/`, prove `K=1` parity, promote once & delete spike** | Zero Core churn while proving shared-room allocation; no permanent second judge. |
| **Multi-port vs. `W-typed`** | `W-typed` for mixed stock | **Strict boundary: shared-room blocking or single-port contamination only** | Never bloat multi-port untyped designs (`Buyer ↔ Seller` cash/goods ports) with unnecessary kinds. |
