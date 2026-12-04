# Milestone 3 — Strategy Discussion Prompt (Pre-Design Exploration)

Milestone 1 (`a5b95703`), Milestone 2 (`c6d17982`), and the `ExcessFlow` diagnostic polish (`3448ac57`, **899 / 899** tests passing, all 18 Core files untouched) are committed and synced to your worktree.

We also just ran a **12-item Post-M2 Blind Sanity Check** (`12/12` parsed & compiled, `18/18` engine verdicts exact, `23/24` blind category accuracy, `12/12` expressible/abstract meanings recovered, `6/6` intentional errors & fixes nailed). Notably, across the 3 out-of-scope wall items, all three authors independently hit **`W-typed`** (*gravy fat separator vs. ordinary jug*, *selective mixed-material coffee filter*) or **`W-identity`** (*FIFO vs. LIFO ticket queue*) as the sharpest immediate wall right outside M2—echoing the original 36-item blind benchmark where `W-typed` was the only physical wall that leaked into `T2` (`B05` conveyor reject diverter, plus `A10` mixed cargo), alongside `W-identity` (`A06/A07` Recall vs. Replenishment, `B10` returning the exact same book) and `W-mobile` (`C10` filled suitcase).

Before we commit to a Milestone 3 design, the user wants **everyone's candid strategic input** on how to approach Milestone 3. Please read `Gojo.EncodingC/Vessel/NextRound/roadmap_post_bench.md` (§3 Milestone 3) and `Gojo.EncodingC/Vessel/NextRound/m2_findings.md`, then give a sharp, direct strategic position covering these 5 questions (push back wherever warranted!):

## 5 Strategic Questions for Milestone 3

1. **Sequencing — Which single physical wall should lead M3 (and why)?**
   - Compare **`W-typed`** (shared-capacity multi-kind stock), **`W-identity`** (distinguishing individual parcels / order / exact-same-unit return), and **`W-mobile`** (relocating a filled container / dynamic boundary rewiring).
   - Should M3 tackle **one** wall cleanly (e.g., `W-typed` only, leaving `W-identity` as M3b or M4), or a staged two-part sequence (`M3a` then `M3b`)? Could one minimal primitive cleanly unlock more than one wall, or is conflating them a trap?

2. **Incubation vs. Direct Core Extension (Grammar & Backwards Compatibility):**
   - M1 and M2 left `VESSEL-3` and all 18 Core files completely frozen. M3 is the first milestone that genuinely touches the physical substrate.
   - Should M3 **incubate an isolated spike in `Gojo.EncodingC/Vessel/` first** before promoting into `Gojo.Encoding/Core/Vessel/`, or extend `Core` additively behind strict 100% `VESSEL-3` backwards compatibility (`899/899` + `36/36` blind corpus unchanged)? What are the concrete trade-offs?

3. **Smallest Pure Substrate Design (Zero Floats, Zero English Strings, Anti-Bloat):**
   - For your recommended lead wall, sketch the **minimal** discrete-integer representation and operational semantics (cells, capacities, pipes, landmarks, contention/allocation, pressure reads, diff, body keys).
   - Specifically address:
     - How to avoid smuggling English domain tags (`"water"`, `"sand"`, `"fat"`) into the substrate!
     - How to avoid exponential state/search bloat in M1 planning and M2 discovery under uncertainty!

4. **Payoff for M1 (Planning/Repair) & M2 (Nouns/Affordances/Discovery):**
   - Which concrete real-world concepts and benchmark walls fall immediately once your lead M3 spike lands (e.g., `A10` mixed cargo, `B05` reject diverter, *gravy separator*, *coffee filter/sieve*, *returning the exact same book*, *carrying a filled bucket*)?
   - What changes (if any) are needed in `Plan/` and `Nouns/` to actually exploit the new substrate cleanly?

5. **Biggest Trap / What NOT to Do in M3:**
   - What is the #1 architectural mistake, over-generalization, or tempting shortcut we should explicitly forbid before writing a line of M3 code?

## Format & Rules
- Concise, direct, candid: aim for **80–150 lines** of crisp technical prose (no filler, no full code dump yet — this is strategy before design).
- **Do NOT edit any repo code, run git commands, or run `dotnet`.** Only write your strategy markdown file.
