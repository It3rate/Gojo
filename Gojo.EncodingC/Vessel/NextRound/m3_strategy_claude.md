# Milestone 3 Strategy — Claude's Position

**My position in one line:** lead M3 with **`W-typed`**, built as anonymous integer kinds sharing a cell's capacity.
- Make it a strict extension: a world with one kind must behave exactly like VESSEL-3.
- Incubate it as a differential spike, then promote it into Core in **one** deliberate, re-hashed commit, not as a second permanent executor.
- Treat order and identity as a separate M3b, and only if a concrete benchmark item demands it.
- `W-mobile` waits for the M4 boundary work.

---

## 1. Sequencing: lead with `W-typed`, and do not merge the walls

**Why `W-typed` goes first:**
- It is the only wall that **leaked into T2** (B05 reject diverter, A10 mixed cargo).
- All three authors of the post-M2 blind items hit it independently.
- Its physics is **local**: it changes what a cell holds and what a pipe passes. Topology, time and the planner contract all stay the same.
- That makes it the cheapest wall to make exact, and the easiest to prove backwards-compatible.

**Why `W-identity` should not lead:** the identity items are really two different problems.
- **Exact-unit return** ("the same book"). This *falls out of `W-typed` for free* in a bounded form: a unit of its own kind with count 1 is a tracer. I would ship that only as a test of the typed substrate, not as an identity feature.
- **Order discipline** (FIFO vs LIFO, Recall vs Replenishment). This needs a *sequence* inside a cell, which is a different primitive with a different complexity class. It belongs to M3b.

**Why `W-mobile` waits:** it is about rewiring boundaries during a run (a cell changing owner or seam mid-run). That is exactly the boundary and scope machinery in the M4 roadmap (`WorldRevision`, observation seams). Doing it now would pull scope semantics forward half-designed.

**On one primitive for all three walls:** the tempting version is "tag every unit with an ID": kinds, identity and order all at once. That is the trap (§5).
- Per-unit tagging makes the state grow with the *number of units*.
- Kind vectors make it grow with *K*, which is small and bounded.

Conflating the walls would trade a bounded, provable extension for an unbounded one.

**Recommended sequence:**
- **M3a**: `W-typed`.
- **M3b**: order discipline. Start it only if B10 or A06/A07 still fail after M3a's tracer kinds, and keep the per-cell sequence bounded by capacity.
- **M4**: `W-mobile` together with the boundary scopes.

## 2. Incubate, then promote once. No permanent second judge.

The trade-off is real:

| Path | Benefit | Cost |
|---|---|---|
| **Incubate forever** (a typed executor in `EncodingC`) | The 18 Core files and their SHA lock stay untouched. | Two executors, which violates Axiom 1 in spirit: `VesselCertify.Path` would no longer be the *only* judge. The two will drift. |
| **Edit Core directly** | One judge. | The first substrate change is made under deadline pressure, with the SHA lock broken file by file and no reference model to diff against. |

**My recommendation, in three steps:**
1. **Spike** in `Gojo.EncodingC/Vessel/Typed/`.
   - Build a small reference executor for the typed tick: recruit, offer, accept, move, judge, gather.
   - Use it only in spike tests. Do not wire it into `Plan/` or `Nouns/`.
2. **Gate on degeneracy.** Each check below must be bit-identical between the spike with K=1 and Core:
   - all 899 tests, wherever the spike can host them;
   - the 36-item / 72-probe blind corpus;
   - a generated corpus of random VESSEL-3 programs, comparing traces, pressure reads and certificates.
3. **Promote once.** Fold the typed semantics into `VesselRuntime` and its siblings behind a `V 4` header.
   - Re-baseline the SHA lock in a single reviewed commit, with a ledger entry naming exactly which files changed.
   - `V 3` text must parse to K=1 machines and replay byte-identically. That is the backwards-compatibility proof, not a promise.
   - Then delete the spike executor. Keeping it "for comparison" is how two judges come back.

## 3. The minimal substrate for `W-typed`

**Kinds**
- Kinds are anonymous ordinals `0..K-1`, declared per world (for example `T 8 K 2`). The default is K=1.
- **No names, and no physical properties in Core.**
- A kind carries meaning only through what treats it differently: membranes, egress rank, and the goals or norms that reference it.

**Cells**
- `C <cap> <n0>,<n1>,…`: a count vector with **one shared capacity**, Σnₖ ≤ cap.
- `C 4 3` stays legal and means K=1.
- `C *` stays kindless and unbounded.

**Pipes**
- A pipe may add a **membrane mask**, `/k{0,2}`. The default is all kinds.
- **Width** stays a per-tick *total* across kinds. That keeps contention identical to today.

**Which kinds leave when a pipe draws from a mixed cell (egress)**
- This is the gravy-separator question, so the answer must be *structural*, not implicit.
- Minimal rule: a world-level integer **rank** per kind, plus a per-pipe **draw side**: `<` takes the lowest rank first, `>` the highest rank first.
- The default draws in kind-ordinal rotor order, which is deterministic.
- A "bottom spout" is then just a `>` draw side. Nobody writes "fat".

**Allocation**
- Keep today's offer/accept rotors at **cell × pipe** granularity.
- Split each accepted amount into kinds afterwards, by the draw rule, using integers only.
- With K=1 this reduces exactly to the current code path.

**Landmarks**
- Add one atom form, a kind-restricted count (for example `n0.1`). Bare `n0` stays the total.
- Pipe atoms (`f`, `t`, `b`, `d`) stay totals in M3a.

**Reads**
- **Pressure reads:** each transfer gains `Kind`, and the per-kind amounts sum to today's `Amount`.
- **Diff:** each cell's count becomes a vector, compared per kind.
- **Body keys:** colour refinement over count vectors, and canonicalisation over **kind permutations that preserve rank**. Ranks break symmetry, and unranked kinds are interchangeable.
  - The relabel check grows a kind-permutation check, alongside the existing renumbering and reorientation checks.

**Keeping English out**
- Kinds are ordinals from a grammar point of view. There is no string-valued kind anywhere in Core, Plan or Nouns.
- Extend the M2 hygiene scan to forbid string literals in kind positions.
- Add a blind test: stripped typed items (separator vs jug) must be recoverable from rank and membrane alone.
- Lenses may name kinds for humans. Nothing may read them (the existing `.Lens` ban).

**Keeping search bounded**
- **Hard cap K ≤ 4** per world. Refuse anything larger as data, not with an exception.
- **M1:** the binder emits kind-specific edits (membrane set, draw side) only when a goal clause names a kind. Kind-blind goals plan exactly as today, with zero extra branching.
- **M2:**
  - Membrane hypotheses are at most 2^K = 16 per pipe.
  - The forward enumerator varies membranes only on pipes that touch a port whose slice clause is kind-restricted.
- **Unknown composition:** do *not* add distributions or intervals. A cell whose mix is unknown is unresolved (`Untested`) until the experiment chooser picks a probe that separates the hypotheses.

## 4. Payoff for M1 and M2

**What falls immediately:**
- **A10 mixed cargo:** shared capacity across kinds.
- **B05 reject diverter:** a kind-count landmark gating a membrane pipe.
- **Gravy separator vs jug:** rank plus draw side.
- **Selective coffee filter or sieve:** a membrane, which finally separates "passes the liquid, keeps the solid" from a plain hole.
- My own blind item L4, and X06-style identical-jar items, become distinguishable whenever the kinds differ.
- **Narrowly:** "exact same book", using a singleton tracer kind. Report this as bounded, not as general identity.

**What does not fall:** FIFO vs LIFO queues, a carried filled suitcase, and provenance across mixing for individual units.

**Changes needed in `Plan/`:**
- `VesselCountClause` and `VesselFlowTerm` gain an optional `KindMask`, where null means total. Every existing clause keeps its meaning.
- Skeleton routes and the binder gain membrane and draw-side edits, used only when a goal is kind-restricted.
- `VesselCertify` evaluates per-kind transfers.

**Changes needed in `Nouns/`:**
- `VesselBodyKey` needs kind-vector refinement and kind-permutation canonicalisation.
- Facet slices gain **kind-masked material ports**. The slice key serialises masks.
- The collateral classifier becomes per-kind:
  - "contamination": an unwanted kind reaches a protected cell;
  - "selective loss".
- Role atoms gain a kind argument, for example `Leak(k)` and `Passes(k)`.

**What should need no change:** `IVesselReplayMeter`, the profile store, the harness control-run logic and provenance. If any of these needs changes, that is a design smell worth stopping for.

## 5. The biggest trap, and what to forbid up front

**#1: per-unit identity tags sold as "one primitive for everything."**
- It looks elegant, and it turns a K-bounded state into a unit-bounded one.
- It breaks relabel-invariant keys, because every unit becomes distinguishable.
- It quietly drags order and identity into M3a. **Forbid it.**

**Also forbid:**
1. **Kinds with built-in semantics or physical properties in Core**: "liquid", density as a float, viscosity. Rank is an integer order and nothing more. Properties belong in Lens text that nothing reads.
2. **Any behaviour change at K=1.** If one existing certificate changes byte for byte, the design is wrong, not the test.
3. **A second permanent executor.** The spike must die at promotion.
4. **Proportional or "fair" splitting of mixed outflow.** It needs rounding policy, which in practice means floats. Use explicit ordering rules only.
5. **Typing signals.** Socket and landmark words stay four-valued. Typed *material* is the wall; typed *information* is not.
6. **Widening scope mid-milestone.** For example, "while we're in the runtime, let's add moving cells." Reopen the plan instead.

**My exit criteria for M3a:**
- The full test suite and the blind corpus are bit-identical at K=1.
- There are typed fixtures for A10, B05, the gravy separator and the sieve.
- A kind-permutation invariance suite passes.
- A fresh blind mini-bench recovers the typed meanings with zero English in the blocks.
- The wall items in that bench report an honest `Untested` for order and identity.
