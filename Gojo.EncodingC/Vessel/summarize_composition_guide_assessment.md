# Master Assessment of `summarize-composition-guide.md`

*Synthesized on 30 November 2026 from a 2-round adversarial cross-review across **Claude**, **Codex**, and **Antigravity** (independent Round 1 assessments followed by full peer cross-review and adjusted Round 2 assessments). No code or `VESSEL-3` encodings were added.*

> **Executive Verdict:** Your intuition was right. Roughly two-thirds of `summarize-composition-guide.md` either rediscovers mechanisms already built more physically in packed `Gojo.EncodingC` (`Closure.Of`, `Question.Cone`, `Fork`, `Workspace`, `Wiring.Rows`, `SelfRunningTests`) or proposes software/RPC bureaucracy (mode bits, opcodes, correlation packets, passive responder objects, subscription lifecycles) that violates Gojo's label-free physical design (`GojoSystemPrompt.md` §4.6, §9.1, §9.4).
>
> **Do not add a new architectural layer, a new primitive family, or a packet protocol.** Instead, harvest **five high-leverage upgrades**—most importantly **invariant placement** (*by construction* vs. *at admission* vs. *pending obligation*) and **inspectable-vs-runnable knowledge**—and land them as explicit curation rules, one canonical-prompt clarification, and five sharp contrast fixtures inside our existing stack.

---

## 1. Full Summarization of `summarize-composition-guide.md`

The 935-line voice conversation (268 messages / 196 turns) starts from the merged [`composition_guide.md`](composition_guide.md) and works through eight linked threads:

1. **Composition Guide Recap (ll. 11–29):** Summarizes the three-surface layout (`VESSEL-3`, packed `EncodingC`, `Encoding/Core`), the corner contrast (*nothing attempted* vs. *attempted and refused*), plugging a decision word into a corner, the T-junction requiring genuine new arbitration, witnessed reopening vs. inferred decomposition, pairwise divergence comparison, and the open question of withdrawing permission after grant.
2. **Focus as Selective Graph Expansion (ll. 33–52, 85–92):** Treats focus as a read-only, non-copying binding to an actual cell, relation, or small role tuple (e.g., approach, pivot, departure) paired with a **question-dependent boundary rule** that expands selectively and stops at published outcomes rather than pulling in the whole downstream graph. Separates **focus** (where a question is attached) from a **diff** (one reason to reattach focus, not focus itself).
3. **Selectors ("I") & Multi-Actor Trolleys Without Full Private World Copies (ll. 55–242):** Replaces a philosophical "I" with a **selector**—any local structure capable of swapping which question/read it attends to. Splits roles that may coincide or stay separate (falling rock: *watching*, *being in its path*, *releasing*; actor at a T: *position*, *attention*, *intended move*, *actual move*). Pushes back on *"only potential energy until focus"* (physics runs independently; goals plus available actions make a read into a decision). Proposes **one shared physical world** + **independent selector instances** (two insects/trolleys at one fork) carrying only per-actor focus, goals, and sparse private beliefs/memory—never full private world copies.
4. **Three-Layer World / Model / Focus & Topological Resolution Ladders (ll. 245–304):** Splits **(1) World** (high/infinite resolution, "just is"), **(2) Model** (coarse sketch with resolution ladders climbed on demand), and **(3) Focus binding** (which part of the model is consulted now). Notes that climbing a rung can expose a **new topological relation** (e.g., two supposedly independent backup routes actually share a bridge), bounded strictly by what exists in the available information pool.
5. **Six Basis Families & Expressive Gaps (ll. 307–314, 397–500):** Walks through the guide's six seed families with one-line discriminating tests and argues growth yields library composites, not a seventh flow family. Flags missing compound operations (all-or-none stitching, witnessed reopening, assumption-paired fork outcomes, self-redirecting selectors) and missing concept areas (**"same, different, and each"**, **violable permissions** that can be broken without physical blockage, **"again" vs. "still"**, **cause vs. sequence**, and **geometry beyond connectivity**). Recommends encoding undecided bridge identity via **open coreference** (*two references + an open equality question blocking independence claims until settled*) rather than inventing global IDs up front.
6. **Spatial vs. Temporal vs. Prescribed Orders (ll. 317–394):** Proposes shared relative-order machinery (`before–at–after` / `precedes`) whose **ordering context** distinguishes:
   - **Positional / spatial order** (oriented path or viewpoint — **flippable**),
   - **Temporal / history order** (recorded occurrences — **unflippable** by reading backwards, though knowledge of it remains revisable; distinct from *discovery order* and *states*, since `closed → open → closed` creates two distinct `closed` occurrences; same-tick events need not settle finer order),
   - **Prescribed / procedural order** (what counts as compliant, e.g., *"check gate before crossing"* — distinct from topology and history, because an unchecked crossing can physically happen while violating procedure).
   - Rejects "all order reduces to time" via non-traversal orders: **containment**, **betweenness**, and **nearness**.
7. **Inspectable vs. Runnable Knowledge & `"Each"` / Three-Way Invariant Boundaries (ll. 501–640):** Advances the core thesis that running traces only yields instance evidence, whereas concept encodings should be **inspectable knowledge** whose wiring exposes what states are possible or owed without simulation. Splits `"each child gets a different box"` (over changing membership, without polling) into **three distinct placements**, discriminated by *"no boxes left — is the new child already a member?"*:
   - **Pair-as-entry (by construction):** the group *is* a collection of `(child, box)` pairs; a boxless member is unrepresentable.
   - **Admission-boundary guard:** entry atomically claims one child + one free box; no box → no admission.
   - **Interior pending obligation:** the child joins unassigned with a visible pending obligation bound to that member; assignment clears it; start exposes any deficit; departure needs an explicit cancel/retain rule.
   - Separates flavors of `"each"` (map, require evidence, allocate scarce resources exclusively, act per arrival) and notes that a trigger alone proves none of them.
8. **Noun/Verb → Observe/Attempt/Change → Request/Outcome Protocol & Modes (ll. 633–820):** Rejects a generic `noun/verb` flag and rejects *"outbound = action, inbound = read"*; shifts to **observe / attempt / change** (*learned it was locked* ≠ *tried to cross and was refused* ≠ *locked it*). Escalates into a **request/outcome protocol** on wirings between structures:
   - **Three request modes** (2 bits, 4th reserved) answering *"where can effects land?"*: **`read`** (target untouched), **`suppose`** (isolated workspace), **`apply`** (attempt live change).
   - Separate **operation** (declared roles, checks, effect), separate **lifecycle** (`one-shot` vs. `ongoing` subscription), passive reactive responders (e.g., a door returning first-class `refused`, distinct from *untouched*, *absent*, and *not yet answered*), and per-request outcome binding (implicit on dedicated lanes, explicit ID on shared channels).
9. **Construction-Order Partials & Minimal Complete-Thought Thresholds (ll. 823–935):** Warns against stale-read gaps (*"read unlocked, then cross"* must recheck at settlement) and premature publication (motivating atomic all-or-none stitching). Separates **finished structure**, **construction history**, and **what a probe can distinguish**, proposing to index partial builds (*"door then lock"* vs. *"locked door then route"*) by ***(established, owed, next separating move)*** to surface degeneracy (cautioning that halfway-built often means *more possible completions* but *fewer executable actions now*). Ends with *"she put"* vs. *"she put it down"* vs. *"she ate"*: completeness is not slot counting, but whether a structure accounts for the roles needed to say what counts as this event having happened at the chosen resolution—separating **unknown value (`?`)** from **missing role / still waiting to happen**.

---

## 2. Pros and Cons

### Strengths (What Earns Its Place)
- **Three-way invariant placement is the clear breakthrough:** Separating *by construction* (invalid tuple absent from law/table), *at admission* (refused at entry), and *pending obligation* (admitted with visible owed deficit) exposes a structural distinction our catalog and guide previously blurred, with an immediately testable discriminator (*no boxes left: is the newcomer a member?*).
- **Re-centers static inspectability alongside behavioral traces:** `composition_guide.md` leaned heavily on finite-tick trace equivalence. Remembering that packed `EncodingC` laws (`RelationLaw` tables, `TransitionLaw.Accounting`, `Wiring.Writes`) are *statically inspectable* re-anchors our validation story.
- **Disciplined order and epistemic boundaries:** Refuses to collapse all order into time; keeps discovery order apart from event order and occurrences apart from repeating states; distinguishes *physically blocked* from *happened but non-compliant*, and *still* from *again*.
- **Open coreference (`same?` without global IDs):** Holding two route references as undecided coreference (`?`) and refusing to count them as independent backups until settled fits `Sides`/`Supports` cleanly.
- **Sharp negative results matching Gojo's axioms:** No `"I"` required for focus; focus alone does not create agency; arrow direction does not determine action; a trigger does not prove completion; *"didn't cross"* is not *"refused"*.
- **Clean completeness & partiality framing:** Distinguishing *unknown value (`?`)* from *missing structural role / still waiting* gives a sharper curation test for minimal primitives and workspace partials.

### Weaknesses, Hidden Costs & Tensions with Gojo
- **Reinvents existing packed `Gojo.EncodingC` machinery under new names:** `Closure.Of` (sealed at ports C7, settled values C8, depth `open`, plane coherence C5), `Question.Cone`, `Fork(isolatePorts: true)` + `Workspace`, `Wiring.Writes(role)`, `Wiring.Rows`, and `Tests/SelfRunningTests.cs:130` (`AWatcherMovesItsOwnAttentionUntilItFindsTheUnit`) already implement much of the first half—and more physically. Duplicating them violates `GojoSystemPrompt.md` §9.4 (*"one shared mechanism"*).
- **RPC / packet-mode bureaucracy fights Gojo's physical substrate (§4.6, §9.1, Deletion Test):** 2-bit `read`/`suppose`/`apply` headers, `operation_id` opcodes, correlation-ID buses, `one-shot`/`ongoing` subscription lifecycles, and passive RPC responder doors turn coupled local laws into a message-passing framework. Ports expose shape only—never a flag declaring copy vs. transfer or read vs. write (§4.6)—and `suppose` in `EncodingC` is **caller-local** (`Fork`), never a packet sent to a peer.
- **Structural inspection has explicit premises (it is not free global proof):** Pair projection proves projected members have a box, *not* that every arrival was admitted or that boxes are exclusive. An admission invariant also requires valid initial state and coverage of *every* mutation route (cancel, depart, release). A pending obligation does not prove eventual discharge.
- **Hides the real substrate wall for growing `"each"`:** Wrapping a verb in an `"each"` binder over a changing group requires **allocation by law**, which is explicitly unbuilt in `Gojo.EncodingC` (`composition_guide.md` Gap 15). Finite-domain `"each"` is already a `Wiring` over `Rows`; growing-domain `"each"` cannot be solved by prose wrappers.
- **Inaccurate assumptions about current code:** Claims self-redirecting selectors *"aren't shown yet"* (false for packed `EncodingC` `SelfRunningTests.cs:130`, true only for fixed-proxy `VESSEL-3`), and assumes a privileged `"world"` tier (which risks creating an oracle; inside Gojo the world is simply a source structure read through ports, §4.7 / §9.3).
- **Combinatorial and linguistic hazards:** Exhaustive construction-order enumeration explodes as $k!$; linguistic examples (*"she put"*) risk sliding into FrameNet valency tables if not kept strictly structural (language belongs in the external `Lens`).

---

## 3. What Changed Minds vs. What Was Rejected (3-Way Cross-Review Convergence)

### Genuine Shifts Adopted by All Three Models
1. **Invariant placement is a primary structural axis (co-equal with finer observation):** Before this transcript, we focused mainly on reopening and narrower reads. Now every invariant-bearing concept or composite should state *where its guarantee lives* (*by construction* / *at admission* / *pending*) along with its premises.
2. **Closed gates in `VESSEL-3` do NOT witness a caller's refusal (`b = 0`):** Cross-review surfaced a critical subtlety in [`format_spec.md`](format_spec.md) §5: only a *running* pipe makes an offer (`b = offered - accepted`). A door modeled as a closed gate (`?Llock:+`) emits `b = 0`, making *"tried to cross a locked door and was refused"* indistinguishable from *"never tried."* `b > 0` witnesses **room/wall refusal (`P013`)**, not **permission refusal**. Representing an attempted-but-forbidden move requires an explicit structural attempt (a waiting unit/lane witnessed at the gate) and guarding against stale prior outcomes on reused lanes.
3. **Histories need a stated non-reorientation rule & occurrence-vs-state discipline:** Reading a timeline backwards is discovery order, never reversal of what happened, and repeated states (`closed → open → closed`) are distinct occurrences. One crisp sentence in `GojoSystemPrompt.md` §6 closes this without adding an `"unflippable"` flag.
4. **Two-actor targeted revision & violable procedure need pinned contrast fixtures:** Packed `EncodingC` already demonstrates single-watcher endogenous attention retargeting (`SelfRunningTests.cs:130`), but no fixture yet demonstrates *two* actors sharing one pivot where one revises its question on refusal while the other actor and the shared source stay bit-identical—nor pinned contrasts for *physically blocked vs. happened-but-non-compliant* and *still vs. again*.
5. **Open coreference (`same?` bridge) must compare actual shared capacity/dependency—not merely `pin`:** A `VESSEL-3` `pin` (`J`) aggregates face occupancy without pooling material capacity. Modeling undecided bridge identity requires two candidate correspondence worlds (genuine shared capacity/failure vs. independent capacity) held open in the `OutcomeTable`, blocking independence claims until settled.
6. **Keep compound contrasts OUT of `primitives_catalog.md`:** The 3-placement scarce-box test, the door stale-lock protocol, the two-actor pivot, *still vs. again*, and *blocked vs. non-compliant* combine existing atoms. They belong in **`composition_guide.md` contrast fixtures**, not inflating our 193-primitive atomic catalog.

### Minor Remaining Nuances Across the Three Models
- **Seam outcome correlation scope:** Codex emphasizes keeping per-occurrence request/outcome correspondence explicit wherever a lane can be reused and an earlier reply could go stale; Claude agrees with starting narrow on a single outstanding request; Antigravity pushes back against generalizing this into an async messaging protocol and favors checking locks synchronously at settlement. *Resolution:* All three agree on the exact Phase 1–2 fixture—one dedicated lane with one outstanding attempt, testing lock change between read and crossing and verifying an older outcome cannot settle a new attempt, with **zero** RPC correlation-ID substrate.
- **What `Closure.Attend()` covers:** Claude highlighted `Closure.Of` + `Attend()` as already implementing selective focus; Codex rightly cautioned that `Closure.Attend()` gates *execution* (which rows run), not non-mutating observation, and that `open > 0` is an analysis view rather than a runtime peer right to read inside another owner. *Resolution:* Document `Closure.Of` per-question seeds for analysis/observation, and reserve `Attend()` strictly for execution gating.
- **Native `Gojo/Structures` vs. Packed `EncodingC`:** Codex noted strong conceptual precedents in the kernel (`FocusSurface`, `ResolutionLadder`, `StructuralLadderSurface`, `TransformSurface`, `ReadWitness`, `TimeStepSequence`); Antigravity reminded us (per `AGENTS.md` and `composition_guide.md` §1.1) never to treat native relation surfaces and packed `EncodingC` as silently interchangeable. *Resolution:* Section 6 below explicitly separates kernel precedents, live packed `EncodingC`, and `VESSEL-3`.

---

## 4. Unified Classification Against What We Already Have

*(Distinguishing **Packed `Gojo.EncodingC`**, **`VESSEL-3`**, and **Native `Gojo/Structures` / `Encoding/Core`**.)*

| Transcript Proposal | Classification | Existing Evidence & Directness Verdict |
|---|---|---|
| **Static, non-draining read anchored at a cell or relation** | **Already covered directly** | `VESSEL-3` read-only proxies & landmarks (`P133`, `P134`, `P177`); packed read roles visible in `Flow/Wiring.cs`; kernel `FocusSurface` & `ReadWitness`. |
| **Selective graph expansion stopping at published outcomes** | **Already covered directly** *(Packed `EncodingC`)* / **Roundabout** *(question seeds)* | `Closure.Of(engine, seeds, reach, open)` seals at ports (C7) and settled values (C8) and trims planes (C5); wrapped by `Question.Cone`. Note: `open > 0` is an analysis view, and `Attend()` gates execution rather than passive reads. Per-question seeds (*"what next?"* vs. *"how did I get here?"*) only need documentation. |
| **Diff as motivation to move focus, not focus itself** | **Already covered directly** | `Workspace.Differs`, `Gap`. |
| **Self-rebinding attention (selector changing what it reads)** | **Already covered in Packed `EncodingC`; missing in `VESSEL-3`** | `Tests/SelfRunningTests.cs:130` (`AWatcherMovesItsOwnAttentionUntilItFindsTheUnit`) rewrites `ReferencePlanes` by law. `VESSEL-3` observers are fixed at declaration. |
| **Two actors sharing one world with independent targeted revision** | **Genuinely new & valuable (contract fixture)** | Shared-world overlays exist (`Fork`, `P134`, `P143`), but no fixture proves one actor revising its question after refusal while the other actor and shared source stay bit-identical. |
| **Role split: position / attention / intended move / actual move** | **Roundabout — transcript sharpens cleanly** | Implicit in the corner port and `perspective_and_synthesis.md` trolley split; worth stating as one explicit rule without creating an `Actor` class. |
| **Mandatory World / Model / Focus containers** | **Unnecessary structure — reject** *(roles already covered)* | Source store / `Workspace` + `Gap` / selection layers + `P175` Encapsulation already express this cleavage. A privileged `"world"` tier risks an oracle (§4.7, §9.3). |
| **Coarse-to-fine measurement & structural refinement bounded by available pool** | **Already covered directly** | Kernel `ResolutionLadder` & `StructuralLadderSurface`; Axiom 9 (never invent detail); `composition_guide.md` §3.8. |
| **Spatial / temporal / prescribed orders sharing one comparison algebra** | **Already covered** *(algebra)* / **Roundabout** *(occurrence & procedure)* | `Sides.cs` / `Sides.Agree`, `Paths` / `L @k`, `TimeStepSequence`, `ConstructionHistory`, `P027`, `P155`–`P161`; non-traversal orders via `Paths.Within`/`Outside` & `Sides.Compare`. |
| **Non-reorientable history; discovery ≠ event order; occurrence ≠ repeating state** | **Genuinely new (stated rule + gap in `VESSEL-3`)** | Tick order is never reoriented, but this rule isn't written in §6; `VESSEL-3` lacks first-class occurrence identity beyond ticks/runs/jumps. |
| **Generic `precedes` primitive, order-kind tags, or `"unflippable"` flag** | **Unnecessary structure — reject** | Order context lives structurally in its carrier or history, never in tagged side words. |
| **Physically blocked vs. happened-but-non-compliant; *still* vs. *again*** | **Roundabout — needs pinned contrasts** | Ingredients exist (judging goal `P156` vs. gate `P160`; latches, goal run `r`, jump evidence), but no pinned contrast fixtures make the splits explicit. |
| **Known identity vs. aliasing** | **Already covered directly** | Shared reference, `P008` Two-Faced Site, `P151` Repeated Reference, `P183` Cell Alias Overlap, `ParticipantIdentity`, `Closure.Common`. |
| **Open coreference (`same?` bridge) blocking independence claims** | **Genuinely new & valuable** | Expressible via candidate shared-capacity vs. separate-capacity worlds in a fork `OutcomeTable`, refusing to assert independent backup while open. |
| **Fixed-domain `"each"` (one law across many bound members)** | **Already covered directly in Packed `EncodingC`; roundabout in `VESSEL-3`** | A packed `Wiring` over `Rows` *is* "for each bound position," statically inspectable from its table. Scalar `VESSEL-3` hand-numbers cells. |
| **Growing-domain `"each"` (live membership with per-member obligations)** | **Genuinely new & valuable (known substrate wall)** | Blocked by unbuilt **allocation by law** (`EncodingC` README, `composition_guide.md` Gap 15). Dormant spare rows (`AddSpare` + `Rows.Life`) remain the interim workaround. |
| **Three-way invariant placement (pair-entry / admission / pending) & inspectable vs. runnable knowledge** | **Genuinely new & valuable** | Ingredients exist (`RelationLaw` tables, gates/`RoutedPassage`, goals + run `r`), but classifying *where guarantees live*, testing the *no-box* discriminator, and stating inspection premises is a major upgrade. |
| **Observe / Attempt / Change & first-class refusal** | **Covered for walls (`b > 0`); genuine gap for closed gates (`b = 0`)** | `b > 0` witnesses room refusal (`P013`), but a gated-off `VESSEL-3` pipe makes no offer (`b = 0`). Distinguishing absent request vs. closed-gate refusal requires an explicit structural attempt. |
| **Request-to-outcome correspondence per occurrence** | **Genuinely new (narrow seam contract)** | `P188` is request–grant, not completion, and reused lanes can suffer stale prior outcomes. Start narrow: prove one outstanding attempt on a dedicated lane first. |
| **2-bit `read`/`suppose`/`apply` modes, `operation_id` opcodes, RPC packets, responder doors, subscription lifecycle** | **Unnecessary structure — reject** | Read vs. write is structural (`Wiring.Writes(r)`); `suppose` is caller-local (`Fork(isolatePorts: true)`); operation vs. application lives in §7.2 / `TransformSurface`; demux is `P059`/`P142`; one-shot is `P~ ^`/latch. Violates §4.6, §9.1, and Deletion Test. |
| **Static *"what could this affect?"* inspection** | **Roundabout (tooling only)** | `Wiring.Writes(role)` + `Accounting` + `Closure` already carry this data; just lacks a thin read-only reader. |
| **Stale-read prevention & all-or-none publication** | **Already covered directly** | Gates evaluate at settlement; `Workspace.Commit` refuses stale writes (`Fork.cs`); `composition_guide.md` §3.4 atomic stitch. |
| **Construction-order partials as degeneracy probes (owed-role indexed)** | **Genuinely new & valuable (if bounded)** | Extends `ConstructionHistory` and guide §5.2. Valuable **only** when bounded to recorded derivation prefixes keyed by owed roles—never $k!$ build-order enumeration, and never splitting finished entries by hidden recipe. |
| **Minimal complete-thought test (*unknown value `?`* vs. *still waiting*)** | **Roundabout — sharpens curation** | Refines §2.5 placeholders and catalog minimality (*withdraw one relation and check which conclusion opens*). Keep strictly structural; no linguistic frame tables. |
| **Geometry beyond connectivity** | **Already covered as stated boundary** | Axiom 11 / maturity boundary. |

---

## 5. Final Recommendations: Adopt Now / Defer / Reject Outright

### Adopt Now (Docs, Curation Rules & Contrast Fixtures — Zero New Substrate Layers)
1. **Invariant-placement taxonomy + 3-way scarce-box contrast:**
   - Add an **invariant-placement field** (*by construction* / *at admission* / *pending*) to invariant-bearing entries in [`primitives_catalog.md`](primitives_catalog.md) (no new family, no compound entries added).
   - Add a **3-placement scarce-box contrast fixture** to [`composition_guide.md`](composition_guide.md) (Phase 1–2) testing full pool, failed admission, competing claims, cancel, depart, and rejoin—explicitly stating the **inspection premises** (valid initial state, full mutation-route coverage, exclusivity) and what follows statically vs. by run. (Build the by-construction pair-entry variant in packed `EncodingC`, since `VESSEL-3` lacks atomic 2-to-2 transfers.)
2. **Door attempt-under-permission & stale-lock contrast fixture:**
   - Pin five distinct cases on one dedicated lane with one outstanding attempt: (a) absent request, (b) request present but unanswered, (c) refused by lock (explicit structural attempt, not a silent gated-off `b = 0` pipe), (d) crossed, and (e) read/suppose moving zero live stock.
   - Include a lock flip between observation and crossing and verify a delayed outcome from an earlier attempt cannot settle a new attempt—**without** introducing an RPC bus or mode bits.
3. **Two-actor shared-pivot targeted-revision contrast fixture:**
   - One shared pivot, two independent observers/selectors. After one witnesses a failed expectation, it rebinds its read while the second actor and the shared source remain bit-identical. Host-steered first in `VESSEL-3`; law-driven in packed `EncodingC` (building on `SelfRunningTests.cs:130`).
4. **Three additional pinned contrasts in `composition_guide.md`:**
   - **Physically blocked vs. happened-but-non-compliant** (*violable procedure* using judging goal vs. hard gate),
   - **Still vs. Again** (*excursion witness* proving two matching snapshots cannot separate unbroken state from interruption without change-recording scope),
   - **Open coreference (`same?` bridge):** two candidate worlds (genuine shared capacity/failure vs. independent capacity) held open in a fork `OutcomeTable`, refusing independence claims until a decisive relation settles them.
5. **One-sentence history rule & structural completeness rule:**
   - Add to `GojoSystemPrompt.md` §6: *a timeline/history is evidence (not a definition), is never reoriented, reading backwards is discovery order, and repeated states are distinct occurrences.*
   - Add to catalog curation rules: every primitive states what counts as its event having happened (*withdraw one relation and check which conclusion opens*), and every partial distinguishes **unknown value (`?`)** from **missing role / waiting**.
   - Add a **partial-publication probe** (e.g., passage exposed before its lock vs. published atomically) to Phase 2 stitch tests.
6. **Documentation notes (zero code):**
   - Document per-question `Closure.Of` seeds (*"what next?"* vs. *"how did I get here?"*) while noting `Attend()` is execution gating,
   - Document the selector role split (*position / attention / intended move / actual move*),
   - Explicitly note that a packed `Wiring` already *is* finite-domain `"each"`, and keep kernel precedents (`FocusSurface`, `ResolutionLadder`, `TransformSurface`, `TimeStepSequence`) clearly distinguished from packed `EncodingC` and `VESSEL-3`.

### Defer to Later Stage
1. **Owed-role signature indexing over recorded derivation prefixes (Phase 3–4 Retrieval):** Wait until the stitched library has recorded derivations; index only recorded prefixes (never $k!$ permutations) and never split identical finished entries by hidden build recipe.
2. **Growing-domain `"each"` (Phase 6+ Packed `EncodingC`):** Waits on `EncodingC`'s unbuilt **allocation by law**; use dormant spare rows (`AddSpare` + `Rows.Life`) meanwhile.
3. **General multi-attempt occurrence correlation & concurrent handshakes:** Only design compact occurrence witnesses if the single-outstanding-attempt door probe exposes a concrete insufficiency.
4. **Static effect-footprint inspector (`Wiring.Writes` + `Accounting` + `Closure`):** Thin read-only tooling once composites are routine (noting the footprint is conditional on current bindings/scope).
5. **New `VESSEL-3` grammar (atomic paired-input transfer, dynamic observer proxy rebinding):** Only consider if Phase 2 stitching shows scalar workarounds are real blockers; packed `EncodingC` already handles both natively.

### Reject Outright (Do Not Build)
- 2-bit `read` / `suppose` / `apply` request modes, `operation_id` opcodes, shared packet channels, correlation-ID messaging protocols, passive RPC responder objects, and `one-shot` / `ongoing` subscription layers.
- A privileged `"I"`, `Selector`, `Actor`, or `FocusManager` class/type, or any requirement that focus be bound to an agent.
- A mandatory separate ground-truth `"world"` or information-pool tier.
- A generic `precedes` primitive, order-kind tags on before/after words, or an `"unflippable"` flag.
- Generic noun/verb, activation, or `"run"` bits.
- A separate `"each"` / `map()` wrapper construct or linguistic FrameNet valency dictionaries inside the encoding substrate.
- Exhaustive $k!$ construction-order enumeration, or splitting finished library entries solely by hidden construction history.
- Inflating `primitives_catalog.md` with multi-part contrast scenarios (keep those in `composition_guide.md`).

---

## 6. Fit With Our Existing Layered Encoding Architecture

**Net structural delta: zero new layers and zero new primitive families.** Every surviving idea fits cleanly into an existing layer while respecting the boundary between kernel surfaces, packed `EncodingC`, and `VESSEL-3`:

```text
Gojo/docs/GojoSystemPrompt.md
  + §6:   timelines are evidence, never reoriented; reading backwards is discovery order;
          repeated states are distinct occurrences
  + §2.5: explicit split between unknown value (?) and missing structural role / waiting

Gojo/Structures (Kernel Conceptual Precedents — Not Silently Interchangeable with Packed)
  * FocusSurface, ResolutionLadder, StructuralLadderSurface, TransformSurface,
    ReadWitness, TimeStepSequence

Gojo.Encoding/Core (Promoted Reuse Contracts — Unchanged)
  * RoutedPassage (unresolved permission holds; atomic packet transfer)
  * ConstructionHistory (build history ≠ finished silhouette)
  * ParticipantIdentity (known referent identity)

Gojo.EncodingC (Packed Bit-Plane Engine — Already Holds Core Mechanisms)
  * Closure.Of + Question.Cone         == selective focus area, port sealing (C7/C8), plane trim (C5)
  * Closure.Attend()                   == explicit execution gating (not non-mutating observation)
  * Fork(isolatePorts: true)+Workspace == caller-local suppose + sparse per-actor private overlays
  * Wiring.Writes(r)+RelationLaw/Acc   == inspectable read/write & by-construction invariants
  * Wiring.Rows over Store positions   == finite-domain "each" (growing "each" waits on Allocation-by-Law)
  * ReferencePlanes rewiring           == endogenous attention retargeting (SelfRunningTests.cs:130)

Gojo.EncodingC/Vessel (VESSEL-3 Reference Surface)
  * Readable behavioral testbed for admission/pending placements, seam timing, and contrasts
  * Document scalar limits explicitly (gated-off pipes emit b = 0, no 2-to-2 atomic transfer,
    fixed proxies, no occurrence identity) rather than faking them with prose or RPC headers

primitives_catalog.md (193 Atomic Primitives — Stays Strictly Atomic)
  * Add per-entry invariant-placement metadata (by construction / at admission / pending)
  * Add structural completeness test ("withdraw one relation") to curation rules
  * Keep multi-part contrasts OUT of the catalog

composition_guide.md (Critical Path Unchanged; Contrasts & Probes Sharpened)
  * Phase 1–2 contrasts: (1) 3-placement scarce-box with premises, (2) door gated-refusal & stale-lock,
    (3) two-actor shared-pivot targeted revision, (4) blocked vs. unauthorized-but-happened &
    still vs. again, (5) open-coreference bridge in OutcomeTable, (6) partial-publication stitch probe
  * Phase 3–4 (deferred): owed-role indexing strictly along recorded derivation prefixes

perspective_and_synthesis.md
  * Ground Focus directly in Closure.Of per-question seeds (keeping Attend() for execution gating)
  * Update Trolley/Selector with the 4-role split (position / attention / intended / actual move)
    and the two-actor targeted-revision exit criterion

External Lens (Gojo.EncodingC/Lens)
  * Absorbs all linguistic framings ("she put it down", "each child gets a box", "is the door locked?")
    and maps them to label-free closures, forks, and stitches without leaking prose or opcodes into Gojo
```

---

## Provenance
Synthesized from the two-round cross-review arena (`20261130-101713-comp-e991`, Round 1 independent assessments + Round 2 peer-adjusted assessments across Claude, Codex, and Antigravity).
