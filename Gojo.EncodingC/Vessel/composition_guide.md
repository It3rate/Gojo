# Composition, decomposition and a library of small structures

*A development guide for `Gojo.EncodingC`, `VESSEL-3` and the promoted
`Gojo.Encoding/Core`. 30 November 2026, Round 3 revision.*

Status: **exploratory** design (canonical prompt §1). Claims about present
behaviour cite code and were checked against it. Every `vessel` block in this
file passes `python3 vessel_verify.py <this file> --check`. The traces quoted
under the blocks are copied from those runs. No `.cs` file was changed.

Labels used throughout:

- **implemented**: in code and protected by tests;
- **observed**: run here with the Python reference interpreter, not yet pinned
  by a test. This is not a claim of C# scheduler parity;
- **read**: seen in code, not run;
- **documented direction**: intended by current docs but not built;
- **exploratory**: proposed here.

---

## 0. Thesis

The critical path is **one turn, one optional continuation, one atomic seam,
one honest reopening**. Hundreds of library entries, focus, retrieval and
native lowering all exercise that contract. None of them replaces it.

1. **A corner is two locally distinguishable ordered legs sharing one actual
   site.** "Turned" requires two pieces of evidence: accepted flow on the
   departure, *and* a departure that lies off the approach order (after the
   move, the approach read is unread, `?`). Going straight leaves the approach
   reading `+`. Under an arrival-only read, corner and straight are siblings.
   That is the first degenerate pair.
2. **Control reads are local to the pivot. The path read only observes.** A
   corner whose turn is triggered by its own path read is blinded when the
   exit is occupied. The fix is to trigger and decide from the pivot's own
   count. That turns blinding into a proper, witnessed refusal (`b > 0`)
   (observed).
3. **The corner's port is a group**: site and arrival go out, and admission
   of *the same* departure comes in. A Decision is inserted by binding the
   admission. The corner's lines do not change.
4. **Optional means held, not split.** While admission is open, the unit
   stays at the pivot (observed). That is also the contract of Encoding
   Core's `RoutedPassage`. Holding, a settled decision to stay, declining, and
   a refused attempt are four different observations. Some of them have the
   same stock trace.
5. **Decisions take two physical forms.** A knowledge decision is an open
   word, reopened at every judgement. A material commitment is a unit that a
   pipe moves, and it persists until moved again.
6. **The one-taker law makes composition create something new.** A T is
   *corner ⊕ corner ⊕ an arbiter that the stem's owner provides*.
7. **Seam timing follows one rule, measured on six fixtures.**
   - A socket word that a receiver's pipe consumes costs nothing against the
     fused machine.
   - Each relay hop adds one tick.
   - Each *judged* read of a socket word adds one tick and coarsens the gap.
   - Proxies are same-tick.

   This is an observed rule over these fixtures, not an equivalence theorem.
8. **Decomposition has two contracts**: a *witnessed opening* from a
   correspondence retained in the world, and an *inferred factorization*
   verified by reassembly.
9. **Grow the library from a basis, after the contract exists.** Separate
   *legality* (validation) from *curation* (novelty, germ membership). Report
   attempted, invalid, open, distinct and grouped counts separately. Names
   live only in a key.

---

## 1. Three surfaces, and the roadmaps

### 1.1 Three representations that are not interchangeable

| Surface | What it is | Where composition stands |
| --- | --- | --- |
| **VESSEL-3** (`Gojo.EncodingC/Vessel`) | Text reference format. C# `VesselRuntime.cs` and Python `vessel_verify.py` run it as a standalone host scheduler, not an `Engine` lowering. | Proxies, sockets, one taker refused as data. No stitch, nesting or unbound socket. |
| **Packed EncodingC** (`Gojo.EncodingC`) | Bit-plane stores, ports, sockets, wirings, engines, workspaces, transport. | `Port`/`Socket`, `Engine.Fuse`, `Closure`, `Fork`. No split, no group plug, no position identification. |
| **Encoding Core** (`Gojo.Encoding/Core`) | Promoted reusable mechanisms: `Packed`, `Native` relation encoding, `Composition`. | `RoutedPassage` (exposed path ports, finite permission law, atomic packet transfer) and `ConstructionHistory` (continuous bend vs later attachment vs outward branch vs arriving stop). |

`AGENTS.md` says new encoding work starts with Encoding Core. Two of its
contracts already settle questions this guide would otherwise answer by
invention:

- **Permission under uncertainty** (`RoutedPassage`): "If one permits
  movement and the other stops it, the result remains unresolved and material
  stays where it is." VESSEL reaches the same behaviour on its own: an
  unsettled step word is a stay (`format_spec.md` §3).
- **History vs silhouette** (`ConstructionHistory`): the distinctions "are
  not recovered uniquely from the finished silhouette". That is why
  decomposition needs two contracts (§3.7).

Packed records and native relation graphs "are not silently interchangeable"
(Encoding Core README). This guide prototypes in VESSEL, cites Encoding Core
for contracts, and plans packed lowering last. Each step carries an explicit
correspondence.

### 1.2 What the three Round 0 roadmaps contributed

| Roadmap | Keep | Correct |
| --- | --- | --- |
| **Claude** | Existing VESSEL primitives cover most of the conversation. Focus can be an observer machine. Distance = the cheapest separating refinement and its first split. Brute-force canonical fragments. | Equal traces are finite, contextual sibling evidence, not substitutability under all inputs. A proxy reads an exported cell, not foreign pipe ledgers. |
| **Sol** | Last straw / spark first. Test the seam, not just the parts. Bind repeated roles to the same actual site. World history ≠ discovery order. | "Final Aperture in `Gojo.EncodingC/Proposals/`" is not in the tree, and `format_spec.md`'s last line points there too. Pull the composition fixtures before focus or search. |
| **Neon** | 12-pair contrast catalogue; decisive veto; one abstraction layer per match; open candidates kept open; request ≠ outcome. | `FocusReadRule`/`FocusAnchorKind` enums, a `TraversalStep` record and a `CarrierBinding` table would hold meaning in side tables (§9.1). Reversal does not prove revision. Event skipping needs parity proofs. |

All three leaned on a sibling check that is **not a discovery tool**. In both
verifiers it is an all-or-nothing assertion that every port trace of an
*uncoupled* block equals the first (`vessel_verify.py:903-907`,
`VesselRuntime.cs:1390-1396`). It returns no pairwise classes, does not
compare port shapes, and is skipped for coupled worlds, which is exactly the
composed case. A successful `--check` on a coupled fixture proves no sibling
relation. A **pairwise comparison read** (§3.6) is Phase 0.

### 1.3 One progression

```text
baseline + pairwise comparison read + edit refusal
  -> critical path: corner, optional continuation, atomic seam, honest reopening
  -> library v0 of single germs within the existing grammar (may run alongside)
  -> stitch and opening primitives
  -> stitched library; decomposition at scale; retrieval fragments = germ occurrences
  -> focus / trolley as compositions
  -> packed EncodingC lowering, with parity
```

The contrast pairs are the composition stage's acceptance tests. Last straw
is *buildup ∘ support ∘ load-adding event*. Spark is *buildup ∘ valve ∘
opening event*.

---

## 2. Turn a corner, and a Decision in its port

### 2.1 What a corner is

VESSEL has no geometry, and the canonical prompt keeps angles as derived reads
(Axiom 11). A turn needs evidence that the departure is a *different leg* from
the approach. There are three kinds of evidence:

- **Off the approach order.** The departure is a spare outlet `P~`. After the
  move the approach read is `?` (`format_spec.md` §4.2). This is the cheapest
  kind.
- **A different local structure.** The departure leg lives behind a cell lane.
- **Construction history.** `ConstructionHistory` separates a continuous bend
  from a later attachment, given the strokes.

The `?` read is *unread* evidence, not a settled outcome word. An empty
scope, mixed placements or a cyclic order produce it too. So "turned" also
requires **accepted flow on the departure**: the outlet's `f`/`t` shows the
move.

Control reads must be **local to the pivot**. In the germ below, landmark 0
is the path read and only observes. Landmark 1 reads the pivot's own count
and triggers the outlet. Landmark 2 is the departure's use slot.

## corner germ
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P~ 1-2 1 @L2 ^L1:+
L @1
L n1 0
L {+}
O L0 L1
```

## straight, for contrast
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P 1-2 1 @L2
L @1
L n1 0
L {+}
O L0 L1
```

```text
corner:    t1 n[0 1 0] L[-0 +]    t2 n[0 0 1] f[0 +1] L[? +0]    accepted, off the order
straight:  t1 n[0 1 0] L[-0 +]    t2 n[0 0 1] f[0 +1] L[+ +0]    accepted, still on it
```

**Occupied exit.** Preload the after-corner cell. A corner triggered by its
own path read (`^L0:0`, the Round 1–2 germ) is **blinded**. The occupied cell
is in scope but off the order, so the path read is `?` from t0, the trigger
never holds, and no refusal is ever witnessed. The pivot-local trigger turns
the same situation into an honest refusal:

## corner germ, exit occupied
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 1
P 0-1 1
P~ 1-2 1 @L2 ^L1:+
L @1
L n1 0
L {+}
O L0 L1
```

```text
t0 L[? {-0,+0} +]   observer blinded, as expected
t1 n[0 1 1] L[? + +]          arrival seen locally
t2 life[11] b[01]             outlet recruited, offered, refused
```

A two-machine corner, with the departure behind a cell lane, also avoids the
blinding (Candidate C, observed). It costs a second local structure, so it is
kept for when the legs really belong to different structures.

One more lesson: a `P~` with no trigger is never recruited (`life ~` stays).

### 2.2 The corner's port is a group

The corner exposes one conceptual opening in three parts. It need not be one
wire:

| Part | Direction | VESSEL | Bound by context as |
| --- | --- | --- | --- |
| **site** | out | `O c1`: the pivot cell, read same-tick by proxy | which street corner, which junction in a plan |
| **arrival** | out | the pivot's count (locally) and the path read `L @1` (observer) | what the decider observes |
| **admission** | in | `K0`, gating the departure **of the same leg** | constant, decision, guard, commitment |

Binding the admission is the insertion. A bare landmark is passive. Plugging
something into its *read* surface cannot make a turn optional. Only the
admission, which gates the actual departure, can.

The germ with its admission socket unplugged:

## corner germ, admission unplugged
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?K0~+,0
P~ 1-2 1 ^K0:+
P~ 1-0 1 ^K0:- ?K0:-
L @1
O c1 L0
K 9.0
```

```text
t1..t4 n[0 1 0] L[-0] K[?]        arrives and holds; an absent peer reads ?, never zero
```

What each line does:

- The approach runs while turning is still possible (`?K0~+,0`).
- `+` recruits the off-order turn outlet.
- `-` recruits a **separate return outlet** back along the approach.
- `±0` and `?` recruit nothing, so the unit holds.

The path read gates nothing. A return is its own opposed use, with its own
accounting. Running the departure pipe in reverse would come back *from the
exit*, not go from the pivot back to the approach.

`K 9.0` points at a machine that does not exist. That is the only way VESSEL
can write an unbound formal socket today (`VesselModel.cs:298`, `:409`; gap 5).

### 2.3 Inserting a Decision: the material form

The Decision is its own local structure. It observes arrival through a
same-tick proxy of the pivot (`C 0.0`), which is a pivot-local read. It holds
one commitment unit and moves it to *turn* or *decline* when the unit
arrives and its leaning allows. It publishes the comparison of its two
commitment cells:

- `{-0,+0}` while undecided;
- `+` for turn;
- `-` for decline.

That published word is step-shaped: it means "stay" until the decision is
made.

## corner with a material decision, leaning open
```vessel
V 3
T 5
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?K0~+,0
P~ 1-2 1 ^K0:+
P~ 1-0 1 ^K0:- ?K0:-
L @1
O c1 L0
K 1.0
M
C 0.0
C 1 1
C 1 0
C 1 0
P 1-2 1 ?L0:0 ?L1:+
P 1-3 1 ?L0:0 ?L1:-
L n0 1
L {+,-0}
L n2 n3
O L2
```

Only the Decision's leaning `L1`, or the preload of the exit, changes. All
four cases were observed:

| Variant | Corner (M0) | Reading |
| --- | --- | --- |
| leaning `{+,-0}` (shown) | t1 arrives `L[-0]`; t2–t5 holds, `K[{-0,+0}]` | optional: certainty removed, nothing moves, no second branch |
| leaning `{+}` | t2 `K[+]`; t3 `n[0 0 1] f[0 +1 0] L[?]` | turned after one tick of deliberation |
| leaning `{-}` | t2 `K[-]`; t3 `n[1 0 0] f[0 0 +1] L[-]` | turned around along the approach; `?K0~+,0` shuts, so it stays back |
| leaning `{+}`, exit preloaded | t3 outlet recruited, `b[010]` from t3 | decided to turn and was refused: an attempt, not a decline |

### 2.4 Inserting a Decision: the knowledge form

The admission can also be an open word with no unit behind it. On the germ,
replace the use slot `{+}` with an open support:

## corner with a knowledge decision on its use slot
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P~ 1-2 1 @L2 ^L1:+
L @1
L n1 0
L {+,-0,+0}
O L0 L1
```

## corner with a settled decision to stay
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1
P~ 1-2 1 @L2 ^L1:+
L @1
L n1 0
L {-0}
O L0 L1
```

```text
both:  t2..t4 n[0 1 0] life[11] b[00] port[-0,+]    outlet recruited, nothing offered
watch L0 L1 L2:  port[-0,+,{-0,+0,+}]  vs  port[-0,+,-0]
```

Holding with an open use and staying by a settled use have the **same stock
trace and different knowledge**. On the published port `O L0 L1` they are
**siblings**. One `watch` edit that adds the use word to the port separates
them (observed with `--edit "6:0:watch L0 L1 L2"` and `"7:0:…"`). That is the
smallest degenerate pair in the guide, split by a finer read.

A `-` in this use slot is *not* "turn around". It runs the departure against
its definition, from the exit back to the pivot. Turning around needs the
return outlet of §2.2.

The two decision forms are physically different:

- **Knowledge** (an open word) is reopened at every judgement (`format_spec.md`
  §4.3) and persists only while joins re-derive it. It means *still
  undecided*.
- **Material** (a unit) persists until a pipe moves it, and moving it is
  visible flow. It distinguishes *changed my mind* (the commitment unit
  moved) from *the rail forced me* (it did not move, and the route shows
  `b > 0`).

**Reading "maybe turned" over forks.** Run one fork per admission value. Keep
each outcome **paired with its assumption and witness**: an *outcome table*,
`(admission value → approach read, departure flow, refusal)`. Do **not**
union the forks' reads into one support. VESSEL writes an unread read as all
four words, so a union of "turned" (`?`, off-order) with "held" (`-0`) is
`?`. That erases exactly the distinction the forks were run for, and would
imply the unit occupied both results. A support may be read *from* the table
as a deliberately lossy projection. Material is always settled; only
knowledge is open (`format_spec.md` §14). No outcome table exists today
(gap 7).

### 2.5 Degeneracy all the way down: the corner family

A refinement R of a germ G must pass **two** tests:

1. **Correspondence.** R keeps G's pivot, approach, departure and carried
   complement as identified parts.
2. **Agreement.** With R's added slots re-held at G's values, R's trace on
   G's port equals G's trace.

A different machine that emits the same trace is a sibling, not a
refinement. At every level declare three things: the smallest read, the
perturbation that could split R from G, and what is deliberately not
promised. *T+1* means the next event, intervention, binding or change of
reading, not just the next scheduler tick.

| Entry | From the germ | Reduces back by | Signature | Checked |
| --- | --- | --- | --- | --- |
| **Straight** (sibling) | departure on the order | — | approach `+` after the move | observed |
| **Optional turn** | use → open support | use `{+}` | held, outlet recruited, nothing offered | observed |
| **Settled stay** (sibling of optional) | use → `{-0}` | — | same stock as optional, different use word | observed |
| **Deliberated turn** | admission → material Decision | Decision → constant `+` | turn one tick after commitment | observed |
| **Turn around** | Decision leaning `{-}` + return outlet | leaning `{+}` | return recruited, stays back | observed |
| **Refused turn** | exit preloaded | empty it | outlet recruited, `b > 0` | observed |
| **Guarded bend** | `gate` on the outlet | `ungate` | held while the guard is unmet | observed (Round 1) |
| **Narrow corner** (*pinch*) | width 1 against a width-2 approach | width 2 | persistent upstream `b` | sketch |
| **Rebounding corner** | a return triggered by the outlet's `b` | cut it | refused, then returns | sketch |
| **T-junction** | second departure + arbiter on the pivot (§3.3) | arbiter constant, second leg unselected | `o ≥ 2` at the pivot | observed |
| **Point of no return** | no return outlet; an `o`/`q` landmark on the approach drops | — | an option lost on an earlier cell | sketch |
| **Life decision** | site unselected; admission = material commitment | — | carrier-free: only the commitment unit moves | sketch |

A failed split within budget is **not a proof of equality**. Report it as "not
split within budget".

---

## 3. Composition and decomposition

### 3.1 Seamed and fused composition

| | **Seamed** | **Fused** |
| --- | --- | --- |
| How | the filler is its own machine; the slot becomes `K j` or a proxy `C m.lane` | the filler's lines are copied in, and the slot ref is rewritten to the filler's word |
| Local structures | two, settling separately (§4.7) | one |
| Timing | the seam rule (§3.5) | same tick |
| Resolution | a word crosses, not the count behind it | everything inside is visible |
| Contention | one taker per exported cell | several pipes can share one rotor |
| Packed EncodingC | `Socket` plugged into a `Port` | `Engine.Fuse` (`Flow/Engine.cs:104`), which does **not** identify positions |

The difference is settlement scope, timing, resolution and contention.
Round 1–2 also claimed that it is *agency* ("another structure decides").
Both peers rejected that, and this guide drops it. A fused T shares a rotor;
fusing does not change who decides anything.

### 3.2 The fused equivalent, and when it matches

Fold the material Decision into the corner. Its cells become 3–5, and its
comparison word `L3` replaces `K0`:

## corner and material decision, fused
```vessel
V 3
T 5
M
C 1 1
C 1 0
C 1 0
C 1 1
C 1 0
C 1 0
P 0-1 1 ?L3~+,0
P~ 1-2 1 ^L3:+
P~ 1-0 1 ^L3:- ?L3:-
P 3-4 1 ?L1:0 ?L2:+
P 3-5 1 ?L1:0 ?L2:-
L @1
L n1 1
L {+}
L n4 n5
O c1 L0
```

```text
coupled (§2.3, leaning {+}) and fused port:
  t0 [0,-]  t1 [1,-0]  t2 [1,-0]  t3 [0,?]  t4 [0,?]  t5 [0,?]
```

The match also holds for a decision with **no internal tick**, one that simply
publishes "arrived" as a step-shaped word:

## decision with no internal tick, seamed
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?K0~+,0
P~ 1-2 1 ^K0:+
P~ 1-0 1 ^K0:- ?K0:-
L @1
O c1 L0
K 1.0
M
C 0.0
L n0 0
O L0
```

## the same decision, fused
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?L1~+,0
P~ 1-2 1 ^L1:+
P~ 1-0 1 ^L1:- ?L1:-
L @1
L n1 0
O c1 L0
```

```text
both:  t1 [1,-0]   t2 [0,?]     tick for tick
```

### 3.3 Multi-port stitching: two corners make a T

## two corners on one stem, side by side
```vessel
V 3
T 4
M
C 1 1
C 1 0
P 0-1 1
O c1
M
C 0.0
C 1 0
P 0-1 1
M
C 0.0
C 1 0
P 0-1 1
```

```text
refused: M2 pipe 0: a second taker of M0 cell 1; refused, it never runs
```

This is implemented as data in VESSEL (`SecondTakerIsRefusedAsData`). The
resolver does not roll back the composite's other valid pipes. In packed
EncodingC, `Port.Claim` *throws* (`Substrate/Port.cs:78-80`). `Port.cs`'s
remark gives the remedy: the owner "splits what it has with its own law and
publishes a port for each". The split is an arbiter:

## T with the stem owner's arbiter
```vessel
V 3
T 6
M
C 2 2
C 1 0
C 1 0
P 0-1 1 ?L0:+
P 0-2 1 ?L0:-
L {+}
O c1 c2 L0
M
C 0.0
C 2 0
P 0-1 1
M
C 0.1
C 2 0
P 0-1 1
```

```text
M1 t4 n[0 2]      both units went left; the right leg was never fed
```

What this shows:

- **The arbiter is created by composition and required by physics.** With
  plain pipes, the owner's rotor alternates. That is a *splitter*, not a
  *choice*: one `gate` edit apart.
- **Two foreign takers contend at construction. They do not make a T.** The
  owner either splits into separate staged positions, which may add ticks,
  or the parts are fused with one shared pivot and local allocation.
- **Equal capacity and count do not authorise merging two cells' stock.**
  Identifying sites is a declared act with its own accounting.
  `Engine.Fuse` identifies nothing. "Identifying a position of one fused part
  with a position of another" is listed under README "Not built".

The existing examples contain more multi-port stitches:

- **Two strips → cylinder or Möbius** by the face parity of one stitched seam
  (`examples/core_blind.md`, specimen 1).
- **Chamber + boat route → canal lock**, a four-word interlock (specimen 3).

These are the first decomposition targets.

### 3.4 The stitch protocol (exploratory)

A stitch is a correspondence σ over two or more exposed roles. What makes it
*one* stitch is **shared admissibility and publication**:

```text
stitch(A, B, σ):
  prepare  σ as ordinary relations over exposed sites, beside the unchanged source
  check    every lane against one stable boundary: shape (cell ↔ cell, word ↔ word),
           exact lane availability, one taker per material position (aliases included),
           orientation (Odv.ReadIn), each lane's phase and intended delay,
           capacity attachment, any claimed calibration
  publish  at a declared step boundary, after rechecking (a competitor may have taken
           the last endpoint since "check"): the whole group or none
  refuse   as data: per lane, wanted vs observed shape and any contested claim; a stale
           last lane leaves state, claims and bindings untouched
```

Rules:

- **Sequential `Plug` calls are not atomic**, and a workspace commit does not
  transact port claims.
- **Atomic connection is not atomic execution.** An all-or-none multi-unit
  transfer must be one shared transition with its accounting.
  `RoutedPassage`'s atomic packet transfer is the existing example.
- **Lane fit is necessary, not sufficient.** `Socket.Fits`
  (`Substrate/Socket.cs:55`) checks planes and constants only. A plain
  threshold reads `-` before its mark, and in an admission or use slot `-`
  means "go back". Probe the stitched pair's read agreement and failure modes.
  Never add semantic type names to ports.
- **Legality is not curation.** A legal stitch need not be novel. The
  library's curation step (§5) keeps only stitches that are not siblings of
  either part alone. Validation does not.
- **Start small.** Stopped host construction, or a single owner, first.
  Reservations across owners only when needed. No general colimit API or
  automatic site coalescing up front.

**Last straw vs spark as a three-lane stitch:**

- buildup cell → support load cell;
- support capacity word → outlet trigger;
- event cell → the *load cell* (last straw) or → the *valve gate's cell*
  (spark).

The two differ in **one entry of σ**, visible at t0 without running.

### 3.5 What a seam costs: one rule from six fixtures

| Fixture | Consumer of the crossing | Against fused |
| --- | --- | --- |
| material Decision → corner (§3.2) | pipe gate / trigger | identical |
| Decision with no internal tick → corner (§3.2) | pipe gate / trigger | identical |
| Decision → relay → corner (below) | pipe gate, via one relay | **+1 tick** |
| goal on a socket word (below) | the receiver's judgement | **+1 tick**, gap coarsened, heading lost |
| pivot → Decision (proxy) | judged count read | identical (same tick) |
| corner + preloaded exit (§2.3) | material through the pivot's own outlet | refusal witnessed in the owner |

## decision relayed through a third machine
```vessel
V 3
T 4
M
C 1 1
C 1 0
C 1 0
P 0-1 1 ?K0~+,0
P~ 1-2 1 ^K0:+
P~ 1-0 1 ^K0:- ?K0:-
L @1
O c1 L0
K 2.0
M
C 0.0
L n0 0
O L0
M
K 1.0
O K0
```

```text
t2 n[0 1 0] K[+]    t3 n[0 0 1] L[?]     one tick later than unrelayed
```

## goal on an internal word
```vessel
V 3
T 6
M
C *
C 6 0
P 0-1 1
L n1 2 2
G L0 +
L g0 0
O L1
```

## the same goal across a seam
```vessel
V 3
T 6
M
C *
C 6 0
P 0-1 1
L n1 2 2
O L0
M
K 0.0
G K0 +
L g0 0
O L0
```

```text
internal:  g0 = 5,4,3,2,1,0 (met at t5)      error word +
seamed:    g0 = 1,1,1,1,1,1,0 (met at t6)    error word {-,+}
```

The mechanism is the tick order: recruit and use, offer and settle, judge,
then gather (`format_spec.md` §5; `VesselWorld.Tick`).

- A socket word gathered at the end of t is used by pipes during t+1. That is
  exactly when a fused machine's pipes use a word judged at t. So a
  **pipe-consumed seam is free.**
- A relay republishes what it gathered a tick earlier: **+1 per hop**.
- A receiver's judgement runs before gather: **+1 per judged read**. It also
  sees a word instead of a count, so a goal's gap is 0/1 and its heading is
  lost.
- Proxies are same-tick for material and for count reads.

Removing a socket can also change orientation, metric access, feedback and
what a goal means. So this is a rule over these fixtures, not a general
equivalence. It rejects both Round 1's "word seams cost a tick" and the "iff
every boundary aligns with a stateful tick" law still claimed by Candidate C.

Consequences for decomposition:

- cut through cell lanes where the far side needs a metric;
- cut through word lanes into pipe gates freely;
- put no relay or judged read on a critical path unless its lag is recorded.

### 3.6 One comparison read, three uses

Build this before relying on any behavioural family. Its inputs are:

- two independently run or forked worlds;
- an ordered boundary mapping;
- the same versioned input scenarios;
- selected observations and observation phases;
- a horizon;
- and, declared before the run, any admitted lag alignment or metric erasure.

It returns one of four results, as data:

| Result | Meaning |
| --- | --- |
| **incompatible boundary** | the mapping does not fit |
| **unread** | a selected observation could not be read |
| **agree under these probes** | contextual evidence, not universal substitutability |
| **split** | first divergent tick, lane and values, with input and mapping |

Default to exact phase agreement. It has three uses:

- **Reduction** (§2.5): correspondence plus agreement.
- **Substitution** (the swap test): replace a part *inside the same world* with
  a boundary-equivalent stub, and compare the *whole* selected question,
  probing backpressure, return, competing stock and timing. A failed
  substitution calls for a finer *published* read or an owner-local opening,
  never for access to a peer's internals.
- **Separation** (distance): a bounded next perturbation or finer observation,
  reporting the first witnessed split. A capped search says "not split within
  budget", never "identical".

### 3.7 Construction, execution and calculation

| Act | Physically | Today |
| --- | --- | --- |
| **Construct** | a structural edit (publish, plug, proxy, fuse), never an assignment into a peer | host edits; VESSEL `plug`/`watch`; `Engine.Fuse` |
| **Execute** | each local structure ticks itself; material crosses a proxy cell in one shared rotor pass; words cross at gather | implemented in VESSEL. Packed `Engine` waves and `StepTogether` are different schedules: choose which one is being emulated before comparing traces |
| **Calculate** | a read: probe, then landmark words, ledgers and supports; a conclusion is a settled word, an open question a support (`Workspaces/Question.cs`) | implemented; no outcome table over forks |
| **Suppose** | a fork or workspace with peers isolated (`Engine.Fork(isolatePorts: true)`, `Engine.cs:63`) | packed EncodingC; VESSEL clones and edits |

### 3.8 Decomposition: two contracts

**Witnessed opening.** A composite built by stitching keeps a correspondence
**as structure in the world**, not only in a key file:

- body membership;
- ordered seam endpoints;
- owner and shared-position correspondences;
- intentional aliases;
- the carried complement;
- the boundary contract.

Opening lifts each crossing to an exposed end and rebinds from that map. An
exact-state promise also restores live stock once per owner, and any promised
rotor phase, pending words and ledgers. A live detach is a new act. It does
not retract delivered stock or split one stock into two copies. If flattening
dropped a seam, the loss is reported. A sidecar recipe may explain authorship,
but exact reopening cannot depend on it alone. This contract is needed because
history cannot be recovered: `Transport` cannot rediscover a cut that `Fuse`
erased, and `ConstructionHistory` says the same of strokes and silhouettes.

**Inferred factorization.** This proposes a cut. It does not recover
authorship.

1. **Seed** a bounded `Closure.Of(engine, seeds, reach, open)`
   (`Workspaces/Closure.cs:77`) from a selected boundary, a refusal or an
   unmet goal. The closure is sealed at ports unless `open` lets it cross.
2. **Try low-width cuts first.** *Signal cuts* are words read by gates with
   no shared material, such as the canal lock's interface. *Articulation
   cuts* are a single site whose incident pipes split into disjoint paths,
   such as the T's pivot.
3. **Classify every crossing** as material, read, history or feedback. Keep
   non-publishable dependencies and local arbitration on the owner's side.
4. **Build the parts in isolation** and compare the reassembled world with
   the comparison read (§3.6).
5. **Return several valid covers**, first mismatches and any uninspected
   scope. A T is corner ⊕ corner ⊕ arbiter, and also stem ⊕ crossbar ⊕ gate.
   Two overlapping corner reads share the pivot but not two material owners.
   Record the overlap graph so retrieval never counts it twice.

There are **three acceptance tests**, kept separate:

1. A witnessed assemble → open → reassemble preserves correspondence,
   ownership, timing and the relevant state.
2. An inferred cut respects published lanes and meets the stated behavioural
   contract.
3. An abstraction substitutes only within its declared probes and resolution.

**Byte equality is not the general round-trip test.** Transport order,
packing and grouping may differ. Conversely, equal projected traces prove
neither identical structure nor exact replay.

`Closure.Common` (`Closure.cs:155`) is formal-concept closure over
**positions by identity**. It finds what several engines reached from a shared
referent: one town, one junction. It is not subgraph matching across
independent stores. Recurring germs across library entries need the canonical
form of §5.4.

---

## 4. Code-grounded audit

### 4.1 What already works

| Capability | Packed EncodingC | VESSEL-3 | Encoding Core |
| --- | --- | --- | --- |
| Port exposes shape only | `Port`: ordered lanes + planes | `O` lanes | `RoutedPassage.Port(site)`: exposure ≠ passage |
| Read without taking | a role a law never writes is a reference | proxy reads (`ReaderIsNotATaker`) | non-draining observation |
| One taker per material position | `Port.Claim` (throws) | first declared taker; later refused as data, no rollback | packet ownership |
| Absent peer reads nowhere | `Socket.Reaches`; rows skipped | `K` reads `?` (`AbsentPeerIsUnreadNotZero`) | unresolved premises kept |
| Unresolved permission holds material | — | unsettled step = stay (observed) | **implemented contract** |
| Seam timing explicit | engines step independently | §5 order; rule in §3.5 | — |
| Merge structures | `Engine.Fuse` (no position identification) | — (flat worlds) | — |
| Seeded selection sealed at ports | `Closure.Of`, `open` | path scope only | — |
| Shared core from a shared referent | `Closure.Common` (identity) | — | `ParticipantIdentity` |
| Supposition | `Fork`, `Workspace`, `Gap`, `Differs` | clone + `--edit` | — |
| Dormant structure recruited by law | `Wiring.AddSpare` + `Rows.Life` | `P~` + `^` | — |
| History vs silhouette | — | — | `ConstructionHistory` |
| Save connected structures | `Transport.SaveLocals` keeps socket→port (order-sensitive, not an isomorphism key) | the text is the world | numeric graph round trips |

### 4.2 Gaps and blockers

| # | Gap | Evidence | Blocks |
| --- | --- | --- | --- |
| 1 | **No pairwise comparison read** | §1.2 | dedup, reduction, distance, swap test |
| 2 | **No group stitch, and stitch failures throw** | `Socket.Plug` (`Socket.cs:66`), `Port.Claim` (`Port.cs:78-80`); VESSEL `plug` is per socket | multi-port snapping; structure-driven composition (§9.3) |
| 3 | **Socket taker rule contradicts the Port remark** | `Port.cs:18-19` says a socket "can feed as many of its wirings as it likes"; `Socket.TakenByOther` (`Socket.cs:81`) refuses a second taking wiring (read) | fan-in through one plugged socket; fix the doc or the code |
| 4 | **`Fuse` identifies no positions; there is no split** | `Engine.cs:104`; README "Not built" | fused stitches and decomposition in packed EncodingC |
| 5 | **No unbound formal socket in VESSEL** | peer index hard-coded (`VesselModel.cs:298`, `:409`); `K 9.0` workaround | library entries as standalone templates |
| 6 | **Path reads stop at the machine, and blind on off-order occupancy** | `PathSide` (`VesselRuntime.cs:184`); §2.1 | cross-seam routes; path-triggered control (fixed by pivot-local control) |
| 7 | **No outcome table over forks** | forks settle apart | "maybe turned", optional structures read whole |
| 8 | **Material always settled** (by design) | `format_spec.md` §14 | — : optional structure = knowledge + forks; keep supports small |
| 9 | **Seam timing and coarsening** | §3.5 | naive swap tests |
| 10 | **Read fit ≠ lane fit** | §3.4 | blind stitching |
| 11 | **No nesting or instantiation** | flat machine lists; `SaveLocals` keeps only locals and sockets | hierarchical keys; opaque vs glass-box parts |
| 12 | **Rotor order and initial phase are meaning** | `format_spec.md` §5 | naive canonicalisation |
| 13 | **Loops have no order** | `Paths` reach throws on loops; VESSEL path reads `?` | square = four corners; cyclic routes |
| 14 | **Workspaces cannot suppose about rows**; fork rewiring is not committed | README "Workspaces in a machine", "Forks, further" | trying a stitch, then committing it |
| 15 | **No allocation by law** | README "Allocation by laws" | structures instantiating entries (workaround: a dormant library of spare rows) |
| 16 | **Edit input throws in both runtimes** | Python: `--edit "1:0:gate 1 ?L1:-"` raises `ValueError` at `vessel_verify.py:149` (observed). C#: unknown edit throws `FormatException` (`VesselRuntime.cs:1108`, read) | the generator (§9.3: input never throws) |
| 17 | **Relabel check is one seeded permutation, not a canonical form** | `RelabelCheck(seed = 7)` (`VesselRuntime.cs:1236`) | dedup |
| 18 | **Stale docs** | `format_spec.md` line 3 ("No C# implements it") and last line (`Proposals`) | — |
| 19 | **Two interpreters** | Python and C# | parity: compare selected traces; word-codec parity is not scheduler parity |

### 4.3 Missing primitives, smallest first

| Primitive | Shape | Where |
| --- | --- | --- |
| **Comparison read** | §3.6, four results as data | both verifiers |
| **Edit refusal** | a malformed edit → a refusal, and the run continues | both verifiers |
| **Unbound socket** | a socket or proxy with no peer until a stitch binds it | VESSEL grammar |
| **Group stitch** | prepare / check / publish / refuse (§3.4) | VESSEL host operation first; packed `Port`/`Socket` refusal results |
| **Opening map** | §3.8's correspondence as structure in the world | VESSEL world; packed EncodingC later |
| **Outcome table** | forks → (assumption → outcome, witness); supports only as a declared lossy read | VESSEL runner; `Fork` + `Supports` later |
| **Split / identify** | the inverse of `Fuse`, and position identification, verified by the three acceptance tests | `Engine` |

---

## 5. A library of hundreds, from a basis

### 5.1 Stance

Do not hand-write hundreds of specimens. Hand-written collections drift toward
nouns, hide near-duplicates, miss simple combinations, and cannot say how a T
relates to two corners. Write three things by hand:

- the **basis**;
- the **probe set**, which defines behavioural agreement;
- a short list of **named targets**: the contrast catalogue and the existing
  20 specimens. These test the generator.

Then generate, and report counts separately: **attempted, invalid, open
(partial), structurally distinct, behaviourally grouped, unresolved
equality**. A construction budget is a search budget, not a result count.
Aim for **at least 100 runnable distinct entries** after filtering, with
coverage by seam kind, constraint, approach and decisive contrast. Do not
gate progress on a guessed count of germs or entries. If growth saturates,
add a missing construction or scenario, not cosmetic permutations.

### 5.2 The basis: six families

| Family | Germs (smallest VESSEL lines) | Slots |
| --- | --- | --- |
| **Passage and incidence** | *pass* (`P a-b w`); *leave the order* (the corner, §2.1); *two faces* (`J a b`); *merge* (two pipes into one cell) | width, use, pivot-local trigger, pin |
| **Boundary and capacity** | *hold* (`C c n`); *wall* (pass into full); *pinch* (width 1 between wider); *source/sink* (`C *`) | capacity, count, width |
| **Dwell and feedback** | *wait* (capacity-1 chain or stay word); *gate* (`?L:S` / `?L~S`); *recruit* (`P~ ^`); *latch* (banded landmark gating its own cell) | length, word, set, polarity, band |
| **Direction and return** | *bounce* (use bound to a word that flips under blockage); *level* (step on `Sides.Compare`); *return* (a separate opposed outlet) | flipping word, compared counts |
| **Choice and replacement** | *choose* (open support on an admission or use); *commit* (a unit whose position gates routes); *arbitrate* (owner split by complementary gates) | support, commitment cell |
| **Observation and agreement** | *observe* (proxy + landmark); *relay* (`K m.lane`); *suppose* (`L {}` + `A`); *want* (`G ref S` and its error word) | lane, join roles, wanted set |

This gives about 18 germs, but the number is a starting point, not a target.
**Membership is a curation decision for a library version, not a proof.**
When a combination of other germs reproduces a germ on the probe set, it is
demoted to a *named degenerate entry*. Bounded probes cannot establish that a
germ is irreducible. Each seed is a germ plus three fixtures:

- a positive run;
- an open or unread case;
- a separating follow-up.

Partial seeds, with open roles, are first-class (canonical prompt §2.5).

### 5.3 Growth

The operators are existing T+1 edits (`format_spec.md` §8) plus stitch:

1. fill a slot: constant, open support, socket word, another germ's word;
2. polarity: `:` vs `~`;
3. use: `@`, `@!`, `@<ref>`;
4. resolution: `res`, a declared approach edge;
5. stitch: serial, shared-site with arbiter, signal interlock, face-twisted
   seam.

Grow one frontier at a time. Bound body size (≤ 6 cells, ≤ 6 pipes, ≤ 4
landmarks for germ-level entries), seam count and edit horizon (≤ 2).
Context and goal variants are **fixtures over the same body** unless they
add connected behaviour. Single-germ growth needs only the existing grammar,
so it may start alongside Phase 1. Stitched growth waits for Phase 2. A rough
budget, to be replaced by measurement:

```text
18 germs × ~5 fills × 2 polarities × 3 uses × 2 resolutions   ≈ 1,000 single attempts
18² germ pairs × ~3 admissible σ                               ≈ 1,000 stitch attempts
```

### 5.4 Validation, then curation

**Legality**, cheapest first:

1. parses and passes `--check`: renumbering, reorientation, accounting,
   `offered = accepted + refused`;
2. label-free: extend `NovelFilesHoldOnlyBareBlocksWithNoWordsOrComments`
   (`VesselTests.cs:145`) to the library's blind file;
3. keep intentional malformed-input fixtures separate from valid partial
   structures.

**Curation:**

1. **activity**: drop inert bodies unless they are kept deliberately as quiet
   or dormant examples whose boundary or a perturbation makes them useful;
2. **reduction** to the parent (§2.5);
3. **novelty**: a stitch that is a sibling of one of its parts alone adds
   nothing *to the library*;
4. a sample is deciphered blind.

**Deduplication** happens at three levels and is never one merge:

1. **Structural identity: merge.** The canonical form is the lexicographically
   smallest serialization over *admissible* renumberings. Cells permute
   freely. Landmarks, joins and goals permute with their refs rewritten.
   **Pipes keep every cell's rotor cyclic order and initial phase.**
   Rotating where a rotor starts changes the first winner. Neither a text
   round trip nor `RelabelCheck` computes a canonical key. Brute force is fine
   up to about 8 cells. Above that, refine rooted partitions and bound the
   remaining search. Record *unresolved equality* separately from a proved
   duplicate, and keep both entries.
2. **Reorientation: link.** A machine and its reorientation are a pair with
   an explicit `Reorient` correspondence. Axiom 3 keeps them distinct as
   definitions, and a read decides whether it admits the correspondence.
3. **Behaviour: link into sibling classes.** Members agree on every probe.
   They stay separate, each linked by its cheapest separating edit, which is
   the distance. Padding clones (`cap 7` vs `cap 8` when stock never exceeds
   3) are recorded as members and earn no entry of their own. A second copy of
   a template in a live machine still has independent stock unless sharing is
   explicit.

The **probe set** is versioned, because changing it re-partitions classes.
Per port shape it contains: empty; saturated; a single unit at the entry; a
one-tick pulse; the exit blocked; each word slot held `?`; and the
reorientation.

**Keys.** A hierarchical key (ordered boundary, constituent keys, seam/alias
graph) proposes matches within a retained cover. For small assemblies the
flattened ordered structure is compared separately, under an explicit
correspondence. Two equal flat machines can have different witnessed
openings. Neither key owns that history.

### 5.5 Organisation, storage and the deletion test

Organise by structural axes, never by noun:

- **grade**: G0 element; G1 + read; G2 + control slot; G3 one stitch; G4 two
  or more stitches;
- **what flows**: material, knowledge (carrier-free), or both;
- **seam kinds** with their §3.5 cost;
- **refinement edges**, which form a lattice. A T refines *leave the order*
  twice and *arbitrate* once.

Storage:

- `examples/library_blind.md`: bare blocks, checked label-free;
- `examples/library_key.md`: derivations, classes, separating edits, probe
  version, optional names. The key is the `Lens`.

**Deletion test.** Delete names, keys, renderers, indexes and builders. What
remains must still turn, hold, refuse, report why a stitch is open, and
reopen *if* opening was promised. Opening therefore needs its map in the
world (§3.8). A rebuilt index is allowed. A host map must never be the only
record of a seam, a commitment or the reason a read failed. The VESSEL
runtimes still compute rotor and settlement rules in host code. That makes
them a reference, not proof that packed structure computes the same thing.

---

## 6. Ordered execution plan

Each phase ends with something runnable: `--check`, focused xUnit, and
`dotnet test Gojo.slnx`.

| Phase | Deliverable | Exit evidence |
| --- | --- | --- |
| **0. Baseline** | Fix `format_spec.md` (status line, `Proposals` link). Record separate baselines for VESSEL C#, Python and packed EncodingC. Add the **comparison read** (§3.6) and **edit refusal** to both verifiers. Resolve gap 3. | Green solution. A malformed edit is refused per edit. Coupled vs fused comparisons return one of the four results as data. |
| **1. Critical path** (no substrate change) | Pin as tests: corner vs straight; occupied exit refused by the pivot-local germ and blinded by the path-triggered one; unplugged corner holds; the material Decision's four variants; knowledge hold vs settled stay; two takers refused; arbiter T; the six seam fixtures. Add last straw / spark as a σ pair, and changed-my-mind (commitment moved) vs rail-forced-me (`b > 0`). *In parallel:* library v0 of single germs within the existing grammar, with counts. | Each is an xUnit fact. Coupled = fused exactly where §3.5 says, +1 exactly where it says. v0 counts reported in all six categories. |
| **2. Stitch and opening** | Unbound sockets; the group-stitch host operation in VESSEL (prepare / check / publish / refuse); fused stitch with declared site identification; the opening map in the world; the outcome table. Then inferred cuts on the canal lock, the fused corner + Decision, and a T, including one non-unique and one opaque cut. | A bad or stale last lane cannot partly publish. No doubled stock under aliases. Contested claims visible. The three acceptance tests pass. |
| **3. Stitched library** | Stitch growth; canonical form (rotor order and phase); reorientation pairs; sibling classes; curation. | ≥ 100 runnable distinct entries; counts per category; every class linked by a separating edit; every refinement passes correspondence + agreement; label-free check extended. |
| **4. Retrieval** | Fragment index = germ occurrences from decomposition, at one active cover, with posting and verification budgets. Exact role binding and decisive relations decide admission before ranking by separation. Ask only questions that could change the next move. Keep world path apart from discovery order, and the Lens external. | Hidden trigger keeps last straw and spark; revealing load vs release splits them. A blocked-exit T stops offering that exit. Corner + Decision retrieves both without double counting. A useful recurring trace becomes a reusable pattern. Ticks are skipped only after phase, rotor and support parity is shown. |
| **5. Focus and trolley** | Focus = an observer stitched to a cell lane. Trolley = request, permitted continuation and actual passage bound separately over a commitment unit and existing ledgers. A carrier-free commitment binds lazily through a stitch. | One live T, different views, observed trace bit-identical. Same end position from a voluntary reversal and a refusal-driven rebound, with distinguishing evidence. Ahead/behind kept apart from distance. |
| **6. Packed EncodingC lowering** | `Port`/`Socket` refusal results, then group plug; `Engine` split and position identification; outcome table over `Fork`; dormant library as spare rows. Then `format_spec.md` §12's map, fragment by fragment: agreement → one gated passage → a conserved move → a delayed observation → a composed choice. Reuse Encoding Core where its contract fits; promote mechanisms after evidence. | Dense trace parity on declared fragments across contention, orientation, open support, edits and transport, with first divergence reported. Unsupported cases stay reference-only with a visible refusal. |

The stitch is built first as a **VESSEL host operation**. Packed EncodingC's
throws are converted to refusals in Phase 6, before any packed *structure*
can stitch. The reason: the contract should be settled where iteration is
cheap. Phase 0 still fixes the documentation contradiction (gap 3), because
it is small and affects every later reading.

---

## 7. Decisions for the user

1. **Corner evidence.** Is "off the approach order, with accepted departure
   flow" (or a separate leg structure, or construction history) the right
   test for a corner in a geometry-free substrate? A geometric quarter turn
   needs contour structure that the canonical prompt lists as unfinished.
2. **The probe set.** Behavioural classes are relative to it. Should it stay
   small and frozen per library version, or grow when a blind decipherment
   finds two "different" entries in one class?
3. **Where the stitch lives first.** The recommendation is a VESSEL host
   operation (Phase 2), with packed refusals in Phase 6. If packed structures
   need to stitch sooner, move the `Port.Claim`/`Socket.Plug` refusal work
   into Phase 2.

---

## 8. Raided / Rejected & Why (Round 3)

Candidate B was my Round 2 guide. This round is mostly refinement: both peers
converged on it, and their best contributions are corrections.

**Raided from Candidate A**

- **Pivot-local control.** A's suggestion to recruit from the pivot's own
  count, with the path landmark only observing, was **re-run and confirmed**.
  An occupied exit now yields a witnessed refusal (`b > 0`) instead of
  blinding. It replaces the two-machine fix as the default and became thesis
  point 2. The material-Decision corner drops its path-read approach gate for
  the same reason (all four variants re-run).
- **The off-order read is unread evidence, not an outcome.** "Turned" now
  also requires accepted departure flow.
- **Settled stay vs open hold**: same stock trace, different knowledge
  (re-run, two new blocks).
- **A return is not the departure reversed.** That corrects Round 2's "`-`
  backs out" wording for the knowledge form.
- **Do not union fork outcomes into one support.** A union of `?` and `-0` is
  `?`. Round 2's outcome *join* becomes an outcome *table*.
- **Reduction needs correspondence as well as agreement**, and a same-pulse
  machine is a sibling, not a refinement.
- **The comparison read's four results**, and its three uses (reduction,
  substitution, separation).
- T+1 as the next event or binding, not the next tick.
- **Byte equality is not the round-trip test.** There are now three separate
  acceptance tests.
- **Legality ≠ curation**: novelty is not a condition of a legal stitch.
- **Germ membership is curation, not proof**; do not gate on a guessed
  count.
- **Initial rotor phase** belongs in the canonical form; unresolved equality
  is recorded separately.
- **Exact reopening cannot live only in a key file.**
- **Start with stopped host construction or one owner**, not a general
  colimit API.
- The audit point that the resolver does not roll back a partly refused
  composite.

**Raided from Candidate C**

- **The two-machine safe corner**, re-run and confirmed, kept as the option
  when the legs belong to different structures.
- **The open decision on where the stitch lives first**, now answered with a
  recommendation (§6, §7.3).

**Rejected**

- **Candidate C's "Seam-Equivalence Law"** (equal iff every boundary aligns
  with a stateful tick; combinational reads incur lag). §3.2's no-internal-tick
  fixture contradicts it, and both A and this guide treat the observed rule as
  bounded to its fixtures.
- **Candidate C's "reorientation canonicalized away"**. Pairs are linked, not
  merged.
- Candidate C's Mermaid diagram, its "150–400+" count as an exit gate, and
  its API names (`VesselCompose.Stitch`, `K ?`) ahead of the contract.
- **Candidate A's ordering of library v0 *before* the stitch** was taken
  only for single germs, which need no stitch. Stitched growth still waits for
  Phase 2, because the curation tests need the comparison read and the
  stitch.

**Dropped from my own Round 2**

- **"Seamed vs fused = agency."** Both peers rejected it. The port boundary
  governs settlement scope, timing, resolution and contention. Fusing does
  not change who decides.


---

## Addendum — Invariant Placement, Contrast Contracts & Structural Inspection (2026-11-30)

Synthesized from the three-agent cross-review of `summarize-composition-guide.md` (see [`summarize_composition_guide_assessment.md`](summarize_composition_guide_assessment.md)). These additions sharpen our contracts, curation rules, and Phase 1–2 probes **without adding any new architectural layer, primitive family, or RPC protocol**.

### A.1 Three-Way Invariant Placement (With Explicit Inspection Premises)

Every invariant-bearing composite or library rule must declare **where its guarantee lives**:

1. **By construction (pair-as-entry):** The invalid state is unrepresentable in the law table or tuple structure itself (e.g., membership is a projection of valid `(child, box)` pairs; lives natively in packed `EncodingC` `RelationLaw`/`TransitionLaw` tables rather than scalar `VESSEL-3`, which lacks atomic 2-to-2 transfers).
2. **At admission (boundary guard):** Entry atomically claims the required resource or check; when unavailable, admission is refused before membership changes.
3. **Pending inside (visible owed obligation):** Entry succeeds while recording an explicit unresolved obligation bound to the member/event; fulfillment clears it, start/use exposes any deficit, and departure specifies an explicit cancel/retain rule.

**Discriminator:** *"No boxes left — is the newcomer already a member?"* (No = by construction or admission; Yes with visible deficit = pending.)

**Inspection premises (never skip):** Local static inspection never gives free global proofs. Pair projection does not prove every arrival was admitted or that resources are exclusive; admission invariants require a valid initial state and coverage of *every* mutation route (cancel, depart, release); pending obligations do not guarantee eventual discharge.

### A.2 Six Phase 1–2 Contrast Contracts Added to the Probe Suite

These are multi-part **composition contrasts** (kept here rather than inflating the atomic 193-entry [`primitives_catalog.md`](primitives_catalog.md)):

1. **Three-placement scarce-box contrast:** Compare pair-entry, admission-boundary, and pending-obligation variants across full pool, failed admission, competing claims, cancel, depart, and rejoin—recording what follows by static inspection vs. what requires a run.
2. **Door attempt-under-permission & stale-lock contrast:** In `VESSEL-3`, a closed gate (`?Llock:+`) makes no physical offer (`b = 0`), so `b > 0` witnesses *wall/room refusal* rather than *permission refusal*. Pin five cases on one dedicated lane with one outstanding attempt: absent request, request present but unanswered, refused by lock (via an explicit structural attempt waiting at the gate), crossed, and read/suppose moving zero live stock—including a lock flip between observation and crossing and checking that a delayed outcome from an earlier attempt cannot settle a new attempt.
3. **Two-actor shared-pivot targeted-revision contrast:** One shared pivot, two independent observers/selectors. After one witnesses a failed expectation, it rebinds its read while the second actor and the shared source stay bit-identical (host-steered first in `VESSEL-3`; law-driven in packed `EncodingC`, building on `Tests/SelfRunningTests.cs:130`).
4. **Physically blocked vs. happened-but-non-compliant (*violable procedure*)** and **Still vs. Again (*excursion witness*):** Pin the difference between a hard gate blocking motion vs. a judging goal flagging an unchecked crossing that physically occurred, and show why two matching endpoint snapshots cannot separate unbroken continuity from interruption without explicit change-recording scope.
5. **Open coreference (`same?` bridge) in `OutcomeTable`:** Hold two candidate correspondence worlds—genuine shared capacity/failure vs. independent capacity (not merely a `VESSEL-3` `pin`, which aggregates face reads without pooling stock)—and refuse independence claims until a decisive relation settles them.
6. **Partial-publication stitch probe (Phase 2):** Compare private atomic construction against prematurely publishing a passage before its lock, verifying all-or-none visibility.

### A.3 History Non-Reorientation, Completeness & Bounded Partials

- **Timelines are evidence, never reoriented:** Reading a history backwards is discovery order, never reversal of what occurred; repeated states (`closed → open → closed`) are distinct occurrences.
- **Structural completeness:** Keep *unknown value (`?`)* distinct from *missing structural role / still waiting*. Test minimality by withdrawing one participating relation and checking which conclusion opens.
- **Bounded construction partials (Phase 3–4, deferred):** Index partial builds strictly along **recorded derivation prefixes** keyed by *(established relations, owed roles, next separating move)*—never exhaustive $k!$ build-order enumeration, and never splitting identical finished library entries solely by hidden recipe.
- **Finite vs. growing `"each"`:** In packed `EncodingC`, a `Wiring` over `Rows` already *is* finite-domain `"each"`. Growing-domain `"each"` remains gated on **allocation by law** (Gap 15; dormant spare rows meanwhile).

### A.4 Explicit Guardrails (Do Not Build)

Do **not** introduce 2-bit `read`/`suppose`/`apply` mode bits, `operation_id` opcodes, shared RPC packet/correlation-ID buses, passive RPC responder objects, `one-shot`/`ongoing` subscription layers, a privileged `"I"`/`Actor`/`FocusManager` class, a separate ground-truth `"world"` tier, generic `precedes`/order-kind tags, noun/verb/`run` bits, separate `"each"`/`map()` wrappers, or linguistic valency tables inside the substrate (natural-language framings stay in `Lens`).

---

## Peer-Review Suggestions for Follow-Up (Non-Binding)

During the final blind vote (`20261130-101713-comp-e991`), all three reviewers converged on three targeted follow-up suggestions. These are recorded as **suggestions to weigh during implementation**, not binding rules:

1. **Revocable departure gate & withdrawal-after-recruitment fixture** *(from Codex & Antigravity)*:
   Consider pairing the coupled *Corner + Decision* pivot-local recruitment (`^L1:+`) with a live forward-only permission gate (`?K0:+`) so a recruited turn stays revocable if permission is withdrawn afterward, alongside a small fixture explicitly distinguishing latched recruitment from revocable admission.
2. **Scope caveats on seamed vs. fused parity & initial rotor phase** *(from Codex & Antigravity)*:
   When testing direct-socket vs. internal-pipe parity, note explicitly that matching traces also depend on matching initialization, orientation, feedback loops, and allocation; in canonicalization/deduplication notes, cite that `VesselWorld` initializes `_orot` and `_irot` at `0`.
3. **Editorial trimming & inline two-machine proxied corner** *(from Claude & Antigravity)*:
   When revising this guide into implementation specs, consider trimming light overlap between the thesis and gap tables and optionally including the verified two-machine proxied corner block inline for side-by-side comparison.
