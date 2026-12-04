# M3 Consultation — Claude's Response to the Dual-Stitching and Slurry Points

**Summary.** The user's framing changed two of my earlier positions:
- I now favour **machine-local kinds mapped at seams** (Codex's direction) over global kinds.
- I now drop the **world-level rank**. Stratification moves into the separating cell itself.

I also push back on one thing: Buyer ↔ Seller is a seam-duality and conditional-exchange problem. It is **not** a `W-typed` problem. It is still a very good base case, and it can be tested *before* any typed substrate exists.

---

## 1. Buyer ↔ Seller: what flipping the perspective really shows

**Under separate untyped ports (works today).**
- The buyer has a wallet cell and a bag cell.
- The seller has a till and a stockroom.
- Two seams run in opposite directions: wallet → till and stockroom → bag.
- Currency and goods never share a cell, so they never need a kind. Farmer → Grocer → Customer is the same pattern repeated along a chain.
- **Nothing in a plain transaction needs `W-typed`.**

**What does reveal a law: flipping the perspective is a change of role, not an `Orient` flip.**
- `Orient` mirrors the *words* (more/less, before/after). It does not reverse which way material moves.
- "The seller is contacted and gives goods for value" is the same certified world as "the buyer contacts the seller and pays". The only difference is **which machine is the body and which is the driver** in the facet slice.
- M2 already has the duality in miniature. Every seam is a pair of half-edges: an `Out` port on one side is an `In` slot on the other (`DriverPublishes` true vs false).

**The dual-stitching law I would actually state and test:**
> A slice *S* (driver *D*, body *B*) and its role-swapped dual *S\** (driver *B*, body *D*) must certify **the same transfers and the same `WorldRevision`**. Only the owner of the verdict and the direction of each port change.

This is a cheap conformance test, and the substrate needs no new code for it. It is the right **M3a-zero** item.

The user's sharper observation, that "one side holds avoidances and the other affords the matching structure", becomes:
- The buyer's avoidance ("never lose money without receiving goods") is a protected clause on the buyer.
- In the dual slice, that same clause is exactly the response contract that the seller's affordance must meet.

That is testable today too. Assert that the protected clauses of *S* equal the response clauses of *S\** after re-indexing.

I would **not** promote this to "the general law for composing arbitrary machines" until it survives three-party chains and asymmetric seams. A good asymmetric case is a seller who keeps a receipt copy, which is a seam with no dual transfer.

**What actually breaks with global kinds** (once kinds exist):
- With global kinds, two machines authored independently must agree that `#0` means the same stuff. That is a hidden world vocabulary indexed by integer. In effect it is an English tag with the letters removed.
- In Farmer → Grocer → Customer, the grocer's shelf kinds would have to be pre-coordinated with both neighbours.

**With local kinds:**
- A seam carries an explicit kind correspondence (`Buyer.#0 ↔ Seller.#1`).
- A world-level "kind" is *computed* as the union-find closure of the seam maps. It is never declared.
- An inconsistent closure, where a cycle maps `#0` to `#1` and back to something else, is a **stitch refusal**, reported as data.
- Body keys get *better*: each machine canonicalises only its own kinds, so there is no global permutation group.

**Where perspective meets kinds:** the flip maps the seam's kind correspondence to its inverse. With local kinds that is free. With global kinds there is nothing to invert, and that is exactly why global kinds hide the duality.

## 2. "Slurry until a machine cares": adopt it, and make it exact

I agree with the user, and the principle can be made **exact, not approximate**.

**The fact that makes it exact:** if nothing in a connected component is kind-selective, its totals evolve identically whatever the mix. "Kind-selective" here means a kind-masked pipe, a kind-count landmark, a kind-restricted clause, or a stratified cell. Unselective allocation only sees totals and shared room.

**Rule A, collapse.**
- Compute connected components over the seam maps.
- Any component with no selective element runs at K=1, as plain VESSEL-3 "contents".
- This is a theorem we can test (by running the typed and the collapsed forms in parallel), not an approximation.
- Pouring a sand+water bucket onto the ground is K=1. No micro-accounting happens.

**Rule B, information never appears at a seam.**
- A seam map may be **many-to-one**: two kinds upstream become one "contents" kind downstream. This is mixing, or forgetting.
- **One-to-many is refused.** A separator fed from an untyped (K=1) upstream cannot invent the split.
- At that point the mix becomes an **explicit dose hypothesis**, such as "assume 2 of `#0` and 2 of `#1`", supplied by the slice, the driver or the planner.
- Until it is probed, the result stays `Untested`. M2's experiment chooser already knows how to pick the probe that separates competing hypotheses.
- This is the user's "inspect it and label accordingly", but done *structurally*. The label is a local kind index created by the separator's own declaration, never a word.

**"Reversibly mixed" vs "undifferentiated bulk", without floats:**

| Case | How it is represented | What makes it so |
|---|---|---|
| Coffee and grounds entering a filter | A typed cell (K≥2) inside a component that contains a selective element (the filter's mask) | The separation is reversible only because something downstream can still tell the kinds apart. |
| Pouring a mixed bucket onto the ground | The component collapses | Nothing will ever care, so nothing is tracked. |
| Irreversible mixing (salt dissolved in water) | A many-to-one seam map, or a component with no separator | No extra state and no "mixedness" counter is needed. Irreversibility is just the absence of any selective path. |

**What this does to Fork 1:**
- **Drop the world-level rank. I was wrong to put it there.**
- A gravy separation line is a property of *the separator*, not of fat. So rank becomes an optional **cell-local stratification order** (`S` on that one cell), plus a per-endpoint **draw side** (top or bottom) for pipes leaving a stratified cell.
- A normal stirred cell (the default) draws mixed stock with a per-cell kind rotor (Agy's `_krot`), which is deterministic and uses integers only.
- The jug vs separator difference from my L4 item now lives exactly where a person would point: one jug has a bottom spout on a stratified cell, and the other has a top spout.

**One caveat to push back on: the collapse cannot be retroactive.**
- If a separator downstream cares, its upstream component is typed **from t0** of that run, so its mix needs a dose or a declaration at the start.
- That is correct physics, not bloat. But the planner must see "the mix is unknown" as an open precondition, not as a silent zero.

## 3. The crisp line: many ports vs one shared container

**`W-typed` is needed exactly when (a) or (b) holds:**
- **(a)** two distinguishable kinds draw on **one shared capacity**: a truck hold (A10), a filter chamber, or a mixed bucket;
- **(b)** **one unselective path** carries both, and something downstream separates or judges them: a conveyor feeding a reject diverter (B05), or a spout emptying the mixed bucket into a filter.

**Otherwise, use separate ports and cells, which already work:**
- buyer currency vs goods;
- hot tap vs cold tap;
- a till vs a stockroom.

A useful smell test: if you can draw every kind its own cell from end to end without two of them contending for room or riding one pipe, you do not need `W-typed`. A10 and B05 fail that test. Buyer ↔ Seller passes it.

## 4. The M3a architecture I would now advocate (smallest version)

**M3a-0: no substrate change, test-only.**
- The dual-slice conformance test from §1: Buyer ↔ Seller and a three-party chain.
- The "protected clauses of *S* equal the response clauses of *S\**" check.
- This settles the dual-stitching question honestly before any typed code exists.

**M3a-1: shared-room allocation law** (agreeing with Codex's ordering).
- Use single-kind (lane) pipes only, with one receiving cursor and one room budget per cell, both read at tick start.
- Keep conservation per kind, with the total bounded by capacity.
- No mixed pipes yet. Prove that A10's cross-kind contention cannot overbook.
- This is the part that cannot be faked with separate cells (Codex's veto).

**M3a-2: unselective draws and slurry.**
- Add a stirred-cell kind rotor as the default, then optional cell-local stratification with draw side.
- Add Rule A (exact collapse to K=1 for components with no selective element), with a differential test.
- Add Rule B (many-to-one seams only; a missing composition becomes a dose hypothesis, reported as `Untested`).

**Kinds**
- Machine-local opt-in: `K ≤ 4` per machine, default 1.
- Seam maps are declared on the stitch. When omitted, they default to identity if both sides have K=1, and refuse otherwise.

**Reads**
- `n<c>` stays the total.
- Add a kind count `n<c>#<k>`.
- Transfers carry a local kind.
- Diff treats an omitted kind as *Unobserved, not zero* (Codex's point, which I adopt).

**Body keys**
- Canonicalise cells × local kinds per machine.
- Seam maps go into the assembly key, not the body key.

**Process: unchanged from my strategy.**
- Spike in `EncodingC/Vessel/Typed/`, with K=1 bit-parity against Core.
- Then promote **once**, delete the spike, and re-baseline the SHA lock in a single reviewed commit.

**M1 and M2 hooks stay demand-driven.**
- Kind edits are emitted only when a clause names a kind. In a collapsed component they are never emitted.
- Discovery varies masks only on pipes that touch a kind-restricted port.

## 5. Revised forks and remaining disagreements

1. **Kind scope.** I move to **local kinds with seam maps** (Codex). Global kinds hide the duality and smuggle in vocabulary.
2. **Rank.** I move to **cell-local stratification plus draw side** (the user's "separation line inside the machine"). There is no world rank and no density.
3. **Unselective draw.** I adopt Agy's **per-cell rotor** for stirred cells.
   - I disagree with a per-pipe rotor. Two pipes leaving one stirred cell should see one mix, not two private ones.
4. **Collapse.** This is new: an **exact** slurry rule, tested as a theorem. I would make it a gate condition, so typed machinery can never slow down kind-blind worlds.
5. **Where I still differ from Codex:** I would not keep the typed allocation as a permanent separate settlement in `EncodingC`.
   - Once the law is proven, it must become the Core tick, or Axiom 1 gains a second judge.
6. **Do not** model currency, ownership or "exchange" as kinds or substrate features.
   - An exchange is two coupled transfers plus mutual conditions: gates and protected clauses that already exist.
   - If Buyer ↔ Seller ever *needs* the substrate, the missing piece is **atomic conditional settlement** ("both legs or neither"). That is a different wall from `W-typed`, and it deserves its own name before anyone builds it.
