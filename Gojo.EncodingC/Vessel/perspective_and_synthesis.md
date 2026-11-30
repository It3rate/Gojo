# Perspective, Focus, and Phased Synthesis Notes (`Gojo.EncodingC/Vessel`)

Distilled design notes for upcoming `VESSEL-3` and `Gojo.EncodingC` synthesis work. The central shift is from *"what is the one canonical encoding of an object?"* to **encoding from a perspective**: representing only what a focus commits to, keeping unresolved detail below resolution rather than denying it, and distinguishing structures by **what they let you do or ask next**.

---

## 1. Core Thesis: Equivalence Under a Focus, Divergence at $T+1$

In biology (*biceps vs. brachialis*), geometry (*L / T / Cross*), mechanics (*Last Straw vs. Spark*, *Bottleneck vs. Weak Link*), and language (*Crossroads vs. Turning Point vs. Point of No Return*), degeneracy means:
- **Shared present:** Different internal structures answer the same immediate question alike under one focus.
- **Divergent futures:** Adding a new constraint, probing a next move, or shifting focus splits the group because each structure exposes different $T+1$ potentials.
- **Resolution of focus:** Detail outside the current focus is **unselected / below resolution**, never zeroed or erased — matching Gojo's treatment of coarse resolution in `Odv.cs` and `Sides.cs`.

---

## 2. Six Architectural Principles

### P1. Focus (`attends to`) Is a Non-Mutating View, Not a Copy or Diff
- **Focus says what to read; a fork/diff says what changed.** Switching from *Last Straw* to *Spark* on the exact same machine (buildup + weak support/valve + small event) should move a lightweight view rather than duplicating or rewriting the machine.
- **Grounded in packed `EncodingC` (`Closure.Of`):** Selective focus expansion stopping at published ports already lives in `Closure.Of(engine, seeds, reach, open)` and `Question.Cone` (with different questions—e.g., *"what next?"* vs. *"how did I get here?"*—using different seed surfaces rather than a new cursor container). Keep `Closure.Attend()` strictly for **execution gating** (which rows run), not non-mutating observation, and note that `open > 0` is an analysis view rather than a runtime peer right to read inside another owner.
- **Minimal focus shape:** a 3-field binding `(selection_id, anchor_id, read_rule)` that can anchor on a **relation/pipe**, not just a cell/object (e.g., *"anchor on the pipe adding load to support"* vs. *"anchor on the valve restraining release"*).
- When asking *"what if this valve opens?"*, create a caller-local hypothetical fork (`Fork` / `--edit` overlay) and use focus to bound what you compare.

### P2. Static One-Shot Qualities & Honest Openness (`?`)
- Concepts should often be recognizable **directly from static structure without simulating forward**, using four independent qualitative states:
  1. **Trend** (increasing / decreasing / steady),
  2. **Margin** (near capacity / headroom left),
  3. **Sensitivity / Leverage** (where a small disturbance tips the regime),
  4. **Unknown (`?`)** — orthogonal to the other three (knowing load is rising does not assume it is near capacity).
- When a decisive relation is `?`, **keep all consistent candidates alive** (*mouse + squirrel* stay open while only *"climbing"* is observed; *L + T + Cross* stay open while only *"two strokes meet"* is observed).

### P3. Composition vs. Abstraction via the Swap Test
- **Composition** asks what becomes possible when parts connect (joining two corners along a shared stem creates choice/blockage neither corner has alone).
- **Abstraction** asks which internals can be ignored for the current question.
- **The Swap Test:** If replacing a sub-assembly with another assembly having the same outward behavior cannot change the answer to the active question, treat it as one collapsed whole (*T as junction*). The instant a failed move or finer question depends on internals (*corner collision*, *fabrication seam*), open it back up.
- **Avoid double-counting across layers:** Start at the layer the focus cares about; naming two corners + shared stem must not outvote naming the whole `T`.

### P4. The Trolley Split: World Physics vs. Selector Roles & Traversal
- Keep the **observer/selector ("trolley")** separate from the static graph without inventing a privileged `"I"` or `Actor` class:
  - **Four distinct roles:** keep *occupied position*, *attended relation (focus)*, *intended move*, and *actual move* separate—they may coincide, or refusal can shift attention without moving position.
  - **No full private world copies:** multiple selectors share one world structure and carry only per-selector focus, goals, and sparse private beliefs/memory.
  - **Existing packed precedent & exit criterion:** packed `EncodingC` already proves single-watcher endogenous attention retargeting via laws writing `ReferencePlanes` (`Tests/SelfRunningTests.cs:130`). The concrete multi-actor exit test is a **two-actor shared-pivot fixture** where one actor revises its question on refusal while the second actor and the shared source stay bit-identical.
- **Separate decisive side from urgency:** Encode `ahead` vs. `behind` (ODV side word) independently from `how soon` (distance). Two trolleys millimeters apart straddling a T-stem are close in position yet on opposite sides of *"can I take the stem without reversing?"*
- **First-class traversal step:** Represent a step as `(before_state, attempted_move, after_result)` pointing into the same graph. That makes `"requested left, went right"` non-contradictory — cleanly separating **"I changed my mind"** (reversal lives in the intention) from **"the rail forced me"** (reversal lives in the world).

### P5. Carrier-Optional Minimal Commitment & Order vs. Revision
- **Start small — leave the carrier below resolution when unstated:** A decision/commitment pattern (*"intended to leave → decided to stay"*) can stand without fabricating a road or rail underneath it. Bind it to a concrete carrier machine via ports/sockets only when you need to ask world-physics questions (*"how did they get there?"* / *"what blocked them?"*).
- **Separate temporal order from revision:**
  - *Order (`when`)* is carried by sequence position or explicit partial-order `Before`/`After` links (`Sides.Agree`).
  - *Revision (`what changed`)* explicitly retires or replaces an earlier commitment — distinct from mere sequence (*"ate breakfast, then walked to work"* replaces nothing).

### P6. Perspective-Indexed Retrieval & Unified Search/Concept Substrate
- **Multiple signatures per structure:** Do not hash a whole graph into one raw-byte fingerprint (renumbering scrambles bytes; one flipped direction bit breaks a route). Instead, extract **small focus-anchored relational fragments** as inverted lookup keys — one signature per reading (*corners*, *boundary*, *next-move blockage*).
- **Hard decisive checks beat soft scores:** Use fragments to pull nearby analogies quickly, then verify decisive relations (`adds` vs. `opens`, `ahead` vs. `behind`) with consistent role bindings. Never let a similarity score outvote a violated decisive relation.
- **Search *is* coarse simulation, and leaves reusable structures:** Navigating permitted-move links jumps event-to-event without simulating every tick. Keep *"what happened in the world"* distinct from *"the order I checked things"*, but encode both in the **same substrate** so a trace (*"committed left → withdrew → went right"*) becomes a reusable concept that future searches can index and compare as a **path** (not just an endpoint).

---

## 3. Phased Roadmap: From Current `VESSEL-3` to Perspective-Aware Synthesis

### Stage 1 — Contrast Benchmarks in Current `VESSEL-3` *(No Substrate Changes)*
Test how far `VESSEL-3` already goes by encoding sharp degenerate contrast pairs under `examples/` and running blind LLM deciphering:
1. **Last Straw vs. Spark** — Identical buildup + weak point + small trigger; differs strictly by whether the trigger connects to *"adds load"* vs. *"opens release"*.
2. **Changed My Mind vs. Rail Forced Me** — Identical observable `0 → 1 → 0` reversal; differs by whether reversal lives in a goal/intention flip (`@G`) vs. a dead-end/back-pressure clamp.
3. **Crossroads vs. Turning Point vs. Point of No Return** — Separate *branching* (`o > 1`), *irreversibility* (one-way pipe), *reconvergence* (downstream merge), and *lost prior option*.
4. **Carrier-Free Order vs. Revision** — Standalone `L {}` + `A` (`Sides.Agree`) partial-order and goal-revision specimens with zero dummy cells, plus an optional socket link onto a concrete route machine.

### Stage 2 — Minimal `VESSEL` Extensions *(Focus Cursor + Attempted/Actual Step)*
Add only the two smallest primitives that Stage 1 proves genuinely awkward without:
1. **Non-mutating Focus View:** A 3-field view `(selection, anchor [cell or pipe], read_rule)` that changes what a machine foregrounds without copying or mutating state, plus a test confirming switching focus alters the reading while leaving machine state untouched.
2. **Trolley / Traversal Trace Record:** A lightweight `(before, attempted, actual)` view over a `VesselWorld` run so paths can be compared directly (*straight to stem* vs. *overshot & reversed*; *intended* vs. *forced*) without inventing a second encoding language.

### Stage 3 — Fragment-Indexed Retrieval & Swap-Test Prototype *(C# in `Gojo.EncodingC/Vessel`)*
Build a small, testable retrieval layer in C# over the `Vessel` library:
1. Extract small focus-anchored relational fragments from `VesselMachine` + `Focus` as inverted index keys.
2. Rank candidate patterns by shared fragments, then run **exact role-bound verification** on decisive relations (preserving `?` ambiguity rather than forcing premature classification).
3. Implement a **Swap Test** helper that checks whether collapsing a sub-assembly preserves the active focus/goal verdict, opening sub-parts only when a move fails or a finer question demands it.

### Stage 4 — Unified Trace-to-Concept Loop & `EncodingC` Integration
1. **Search leaves structure:** Serialize coarse event-to-event traversal traces back into compact `VESSEL` patterns so discovered decision/revision motifs enter the same library.
2. **Many-to-many Lens index:** Connect `Gojo.EncodingC/Lens` bidirectionally between natural-language framings (*expression → runnable pattern + focus* and *pattern + desired future questions → expression*), keeping the underlying substrate strictly label-free.
3. **Native `EncodingC` lowering:** Once `VESSEL` + Focus stabilize, lower the core subset onto `Gojo.EncodingC`'s native `Store`, `Wiring`, `Sides`, `Port`/`Socket`, and `Workspace`/`Gap` types.
