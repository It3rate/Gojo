# Rough Coverage Triage of 20 English Clauses at `2acc8241` — Claude

**Totals:** 7 expressible now, 8 partially expressible, 5 out of scope.

**Ground rule for this estimate.** "Expressible" means the causal core can be *certified*: as a goal or clause, a pressure witness, or a planner or harness verdict. Narrating it in prose does not count. I give partial credit only where a real slice certifies something that a reader would recognise as part of the phrase.

| # | Phrase (short) | Verdict | What fits now / what is missing |
|---|---|---|---|
| 1 | Strainer catches bones | **Expressible** | **Fits:** M3a selective pipe (`#0` passes, `#1` blocked), contamination as a collateral break, the filter-vs-colander contrast. **Missing:** nothing structural. Scraps that are "too big" are a kind, not a geometry. |
| 2 | My coat, not someone else's | **Expressible** | **Fits:** M3b positive Ids, `ParcelAt` / `ParcelDelivered`, `Breaks(IdentitySwap)`. **Caveat:** my M3b audit (C1/H5) found ID rebasing and swap-witness bugs, so it is expressible but not yet trustworthy until those are fixed. |
| 3 | Wait your turn; don't cut ahead | **Expressible** | **Fits:** a Fifo cell, single-mouth no-overtake law, `ExitOrder` clause. **Missing:** an *agent's* choice to cut in is modelled only as an illegal path or edit, with no norm or obligation. |
| 4 | Pull bottom box without toppling stack | **Partial** | **Fits:** a Lifo stack, `HeadBlocked`, and the buried-parcel planner (stage the blockers, then extract). **Missing:** "knocking over" is stability or geometry. Gojo can only say the bottom is unreachable, not that yanking it collapses the stack. |
| 5 | Trade 3 apples for a loaf | **Partial** | **Fits:** two opposite seams, flow clauses with counterpart owners, and a dual check (buyer ↔ seller). **Missing:** atomic conditional settlement ("both legs or neither"). Today the legs are two independent transfers. |
| 6 | Mix red + blue until purple | **Out of scope** | **Fits:** mixing to an indistinguishable state is just `CollapseToBulk`. **Missing:** kind *transformation* (alchemy). A new kind emerging from two inputs is explicitly excluded. |
| 7 | Hid key so he wouldn't see it | **Out of scope** | **Fits:** the key moving under the mat is a transfer. **Missing:** `W-belief` (his knowledge and visibility), intention, deception. |
| 8 | Pipe froze overnight and burst | **Out of scope** | **Fits:** a cap-exceeded break could be faked as a landmark. **Missing:** phase change (water to ice) plus expansion, thermal state over time, and structural failure as a topology change. |
| 9 | Borrow my wrench, bring it back | **Expressible** | **Fits:** M3b borrow-and-return across a seam (K4), with the ID preserved and a `ParcelAt` return window. **Missing:** the promise itself, which is the same norm gap as #11. The physical loop is covered. |
| 10 | Keep cold air out by shutting door | **Partial** | **Fits:** a door as a gated pipe from an exterior `*` source, a cut/gate edit as the planner's action, and a protected count on inside cold. **Missing:** temperature as an intensive quantity; "cold air" is approximated as a stock of cold units. Diffusion is continuous physics. |
| 11 | Promised to repay, no intention | **Out of scope** | **Fits:** the repayment transfer, and its absence by Tuesday as an unmet flow clause. **Missing:** commitments and norms, intention vs utterance (`W-belief` / deception), and calendar time. |
| 12 | Fold letter, slip into envelope | **Partial** | **Fits:** "into the envelope" as a transfer into a cap-1 cell, and the envelope as an ordered slot. **Missing:** folding is a shape change (geometry). The letter then travelling *with* the envelope is containers-in-containers (`W-mobile`). |
| 13 | First come first served until seats run out | **Expressible** | **Fits:** a Fifo queue draining into a finite-cap seat cell, refusal by room (`BlockedByRoom`), and an `ExitOrder` clause. This is the M3b sweet spot. |
| 14 | Bridge investor kept startup alive till Series A | **Partial** | **Fits:** a cash stock with a burn outflow, a bridge inflow seam, a goal of `n ≥ 1` until a timed second inflow, and a counterfactual control with the bridge inert, which gives the "kept alive" contrast. **Missing:** the institutional semantics (equity, a round "closing"), which can only appear as an opaque socket signal. |
| 15 | Soup cooled while we talked | **Partial** | **Fits:** heat as a stock draining to an exterior sink over ticks, and a landmark crossing ("cooled"). **Missing:** continuous rate laws (Newton cooling), temperature as intensive rather than extensive, and "while we talked" as concurrent event alignment. |
| 16 | Tank overflow drain routes extra outside | **Expressible** | **Fits:** the native VESSEL-3 overflow (gated `?L` on a level mark, routed to `*`). This was the M2 bench L1 / X04 pattern. |
| 17 | Recognised voice in the dark | **Out of scope** | **Fits:** nothing beyond a matching signal word. **Missing:** perception and recognition, beliefs, sensory channels, and identity of a *person* (not a parcel). |
| 18 | Pour both pitchers into one bucket; can't tell origin | **Expressible** | **Fits:** M3b Rule B exactly. Entering a Bag erases the positive Ids, and `ParcelAt` gives `IdentityErased`, which discovery reports as `IdentityErasingAtom`. One of the cleanest demos. |
| 19 | Walked around puddle so shoes stay dry | **Partial** | **Fits:** route choice as a planner picking an alternative pipe path, with a protected `Count(shoe wetness) = 0` clause and Contamination as the break. **Missing:** spatial geometry and paths of a *mobile* agent (`W-mobile`). Goal-directed "so that" is approximated by the planner, not attributed to an agent. |
| 20 | Relieved when train arrived | **Partial** (thin) | **Fits:** the arrival as a landmark crossing, and the release of a waiting gate (the "relief" moment as a word transition). **Missing:** affective and social states. Emotion is not modelled; only the triggering event is. |

### Tally by verdict

| Verdict | Count | Items |
|---|---|---|
| Expressible | 7 | #1, #2, #3, #9, #13, #16, #18 *(see note)* |
| Partial | 8 | #4, #5, #10, #12, #14, #15, #19, #20 |
| Out of scope | 5 | #6, #7, #8, #11, #17 |

*Note:* if #2 is treated as partial until the M3b C1/H5 harness fixes land, the split becomes **6 / 9 / 5**.

## Missing-Capabilities Tally (top gaps across the 20)

1. **Beliefs, perception and intention (`W-belief`)**: #7, #11, #17, plus the "so that" in #19 and #20 when attributed to an agent. This is the largest single gap.
2. **Continuous or intensive physics and phase change**: temperature, rates, freezing and expansion. Covers #8, #10, #15.
3. **Spatial geometry and mobile containers (`W-mobile`)**: stacking stability, folding, walking around, the letter travelling with the envelope. Covers #4, #12, #19.
4. **Kind transformation (alchemy or reactions)**: #6, and partly #8 (water to ice).
5. **Norms, commitments and atomic exchange**: promises, debts, "both legs or neither", calendar deadlines. Covers #5, #9 (the promise), #11, #14.
6. **Affective and social state**: #20, and the "investor" and "promise" roles in #14 and #11.

**Bottom line.** M3a and M3b cover the *material-logistics* core of everyday English well: filtering, queues, stacks, exact return, mixing and erasure, overflow. Roughly a third of the phrases are fully certifiable, and half of the rest have a genuine structural slice. The remaining wall is not more substrate *stuff*. It is **minds**, **continuous fields** and **space**, which lines up with M4 (`W-mobile`, `W-belief`) and a later physics milestone.
