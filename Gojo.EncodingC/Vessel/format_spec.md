# VESSEL-3: vessels, pipes and landmarks (final)

Status: **exploratory proposal**, 29 November 2026. No C# implements it. The
reference interpreter is [`vessel_verify.py`](vessel_verify.py), with its
regression suite in [`test_vessel.py`](test_vessel.py). §12 maps every
construct to the `Gojo.EncodingC` type it reuses.

## 1. Thesis

A VESSEL machine has **one physical law and one read**.

- **The law.** Conserved units sit in bounded cells and move along
  width-limited pipes. A tick is synchronous: a cell accepts only into the
  room it had when the tick began, and a cell with several exits takes turns
  through a visible rotor.
- **The read.** Everything that reads is a **landmark side word**, the
  four-state ODV word of `Laws/Sides.cs`: **`-`** before the mark, **`-0`** at
  it having come from before, **`+0`** at it having come from after, **`+`**
  after it. Gates, recruitment triggers, pipe direction, goals and their
  errors, option points, joins and port lanes are all this one 2-bit word.

Every word slot holds a **support**: the set of words still possible
(`Workspaces/Supports.cs`). A settled read is one word, an unread one is all
four (`?`), and a contradiction is none (`!`). A gate can ask whether a word
is **certainly** in a set or only **possibly** in it.

A step word and a side word share their code (`With == After`,
`Against == Before`). So the same word that says "which side of the mark"
also says "which way to move". A pipe that steps on a comparison of its two
cells levels them. A pipe that steps on a goal's error moves toward the
goal. A pipe that steps on a lever's word reverses when the lever moves.

## 2. Lexicon

A specimen is plain text, one record per line, whitespace-separated, with no
names, comments or tags. **Identity is declaration position.** Within one
machine, the k-th `C` is cell k, the k-th `P`/`P~` is pipe k, the k-th `L` is
landmark k, the k-th `A` is join k, the k-th `G` is goal k and the k-th `K` is
socket k, all counted from 0. Machines are numbered by position too.

```
V 3                            grammar version
T <ticks>                      observation window (default 12)
M [-]                          a machine (one local structure); "-" = it reads positive-left (O = 0)
C <cap> <n>                    cell: capacity, initial count 0 <= n <= cap
C *                            exterior: boundless source and sink, no count
C <m>.<lane>                   proxy cell: the cell machine m exports on that port lane
J <a> <b>                      pin: cells a and b are the two faces of one site
P  <a>-<b> <w> [k:1] [@[!]<ref>] [?<gate>]...    pipe defined from a to b
P~ <a>-<b> <w> ... [^<gate>]...                  spare pipe: an orthogonal outlet
L <atom> <mark> [<h>] [-0|+0]  landmark on a read; mark = integer or atom
L @<cell>                      landmark on a path order, at that cell
L {<set>}                      open landmark: a word only joins can narrow ({} = all four)
A <ref> <ref> <ref> [2]        join: Sides.Agree over three words (exact, or detection with 2)
G <ref> <set>                  goal: the wanted words of a word
O <lane> <lane> ...            port: ordered lanes, each a word ref or c<cell>
K <m>.<lane>                   socket: reads word lane <lane> of machine m's port
```

- **ref** is `L<k>`, `G<j>` (a goal's error word) or `K<j>`.
- **set** is a comma list of `-`, `-0`, `+0`, `+`; `0` means `-0,+0`.
- **gate** is `<ref>:<set>` (the word is **certainly** in the set) or
  `<ref>~<set>` (it is **possibly** in it). A `?` gate must hold every tick
  for the pipe to run; a `^` trigger recruits a spare pipe the first tick it
  holds, and the pipe then stays active.
- `w` is the most quanta a pipe carries per tick. `k:1` makes a packet pipe:
  one quantum costs `k` at the source and delivers 1 (the only calibration).

### 2.1 Atoms (what a landmark reads)

| Atom | Reads |
| --- | --- |
| `n<i>` / `m<i>` | count / room of cell i (unread on the exterior) |
| `p<i>` | occupancy of the site of cell i: the sum over its pinned faces |
| `o<i>` / `q<i>` | **option points**: exits of cell i running now whose target has room / that the current count can also pay |
| `f<p>` / `t<p>` | signed flow last tick / signed total transfer of pipe p, on its definition (+ With, − Against) |
| `b<p>` / `d<p>` | **pressure** (offered but refused) / **debt** (open width its finite source could not fill) of pipe p |
| `g<j>` `r<j>` `s<j>` | goal j's gap, run (ticks in a row unmet) and sum of gaps |

A proxy cell reads as the exported cell itself, so `n` on a proxy is a
reference read of another machine's count.

## 3. Words, supports and gates

| Support | Shown | Meaning |
| --- | --- | --- |
| one word | `-`, `-0`, `+0`, `+` | settled |
| several words | `{-0,+0}` | some ruled out, more than one left |
| all four | `?` | unread: nothing known (an absent peer, an exterior count, an order that cannot place the material) |
| none | `!` | contradiction, kept visible |

`?L3:+,+0` opens only when every remaining possibility is `+` or `+0`.
`?L3~+` opens when `+` is still possible. An unread word is possibly
anything and certainly nothing: a certain gate on it stays shut unless the
set names all four words. A step word that is not settled is a stay.

## 4. Landmarks and joins

### 4.1 Reading a count

`L <atom> <mark> [<h>]` compares a read `x` with a mark `m`. The mark is a
number, or another atom, which makes it `Sides.Compare`. `h` is the
resolution (default 0).

| Condition | Word |
| --- | --- |
| `x < m − h` | `-` |
| `x > m + h` | `+` |
| inside the band, came in from below / from above | `-0` / `+0` |

- **Approach edge.** At the mark, V is 0 and D keeps the edge the trail came
  in by (`Sides.Continuous`, `Sides.Crosses`), computed from the previous word.
  A first reading inside the band takes its offset's sign, or the declared
  `-0`/`+0`, or, with neither, **both edges** `{-0,+0}`. Nothing is invented.
- **Resolution is a detection cliff.** `h` is the ODV threshold minus one. A
  band hides its interior; only its edge is known. That one rule gives
  hysteresis.
- **Jumps are evidence.** A read that goes from `-` to `+` between samples
  broke `Sides.Continuous`. It is counted and printed, never raised.

### 4.2 Reading a path

`L @k` reads the material's side of cell k along the order of the pipe
definitions (`Paths.SideOf`).

- **Scope** is every cell any `P` or `P~` pipe links to k: a closure from the
  seed k.
- **Order** comes from active `P` definitions only; a spare outlet is never
  part of it.

Each held cell in scope is read as at k, before k or after k. If any held cell
cannot be placed (it left through an outlet: orthogonal, Axiom 11), if
material lies on both sides, if nothing is held, or if the definitions loop,
the word is `?`. Otherwise it is "at" when k is held, else the one side. The
edge rule of §4.1 applies. Cells outside the scope are not this read's
material: they are unselected, not zero.

### 4.3 Open landmarks and joins

`L {<set>}` is a word with no reading of its own: a supposition. Every
judgement first reopens it to its declared support (Forget, the passing of
time). Then the joins narrow it.

`A r0 r1 r2` is `Sides.Agree` over the roles (B against A, B against C,
C against A): r1 must be what r0 less r2 can be, under the ODV addition table
(ported from `Odv.Addition`; exact by default, detection contract with `2`).
The joins run as **local arc consistency** until no support changes. A value
of an open landmark survives only if some admitted triple uses it. Readings,
goal words and sockets are samples: joins never narrow them. If no triple is
admitted, the join reports contradiction (`A[0]`) and its open roles empty to
`!`. Narrowing is polynomial: it never enumerates whole worlds.

Separately, any two exact landmarks on the same read must agree pairwise.
The interpreter checks this every tick as a guard on its own edge rule.

### 4.4 Definition and use

`P a-b` **defines** a pipe on one orientation. Its **use** each tick is a
step word: no `@` means always With; `@!` means always Against; `@<ref>`
follows a word (`+` With, `-` Against, `±0` stay); `@!<ref>` follows it
reoriented.

- `reverse p` (Reverse(use)) changes physics.
- `reorient p` (Reorient(definition): `a-b` becomes `b-a` and the use flips)
  moves the same sites the same way.

A lane written on a pin's opposed face is defined on the reversed order and
used `@!`. A pipe joining one site's forward face to another's opposed face
is a face-flipping join.

## 5. Execution (exact)

A specimen's machines form one **world**. Each machine owns its cells; a
proxy cell is an alias of another machine's exported cell. Before tick 1,
every machine is judged, sockets gather, and every machine is judged again.
Each tick then runs:

1. **Recruit.** A spare pipe whose triggers all hold becomes active.
2. **Open.** An active, unrefused pipe runs when its gates hold and its step
   is not a stay. Its source and target follow from the step.
3. **Offer**, per cell including exported ones, over every incident running
   pipe of every machine in (machine, pipe) order, from the cell's
   out-rotor. Each offer goes to the next pipe that runs out of the cell, is
   under its width and is affordable; then the rotor moves past it. The
   rotor advances on refused offers too. The exterior offers `w` per pipe.
4. **Accept**, per cell, from its in-rotor, one quantum at a time, into the
   room it had at the start of the tick. Then `b = offered − accepted`, and
   `d = w − offered` for a running pipe with a finite source.
5. **Move.** Each accepted quantum takes its cost from the source and adds 1
   to the target. The interpreter asserts that finite counts change exactly
   by the accepted transfers, stay within capacity, and that
   `offered = accepted + refused`.
6. **Judge each machine on the settled state, in order:**
   1. landmarks on physical reads and paths;
   2. landmarks on option reads (`o`, `q`);
   3. open landmarks reopened and joins narrowed;
   4. goals;
   5. landmarks on ledger reads (`g`, `r`, `s`).
7. **Gather.** Every socket takes the word its peer has just published,
   reoriented if the two machines face different ways (`Odv.ReadIn`).

**Timing across seams.**

| What crosses | When the receiver sees it |
| --- | --- |
| material through a proxy cell | the same tick: the exported cell is settled once, jointly, by owner and taker |
| a count read through a proxy cell | at the receiver's judgement of the same tick |
| a word through a socket | gathered at the end of tick t, read during tick t+1 (and in t+1's judgement) |

Consequences:

- **Order independence.** Offers depend only on the start state and source
  rotors, and acceptance only on start room and target rotors. Renumbering
  cells changes nothing. Pipe order is structure: it is the rotors' cyclic
  order.
- **Throughput.** A packed capacity-1 chain carries a unit every two ticks
  (the Rule 184 maximum). No unit moves twice in one tick, and nothing needs
  staging.

## 6. Goals and option points

`G <ref> <set>` wants a word to be in a set. Each tick its **ledger** holds:

- `g`, the gap. For a settled landmark on a count or a path, it is the
  distance the read must move to show a wanted word, and the edge counts. For
  any other word it is 0 (**held**: certainly wanted), 1 (**ruled out**:
  wanted is impossible) or `?` (**latent**: possibly).
- `r`, the run: ticks in a row with `g > 0`.
- `s`, the sum of gaps.
- the **error word** `G<j>`: `+` or `-` when unmet (which way the read must
  move; `{-,+}` when no way is known), and `±0` when met. The met word keeps
  the last heading, or shows both edges if none is known. Deficit and excess
  are the D bit; unmet is V.

A **judging** goal changes nothing. An **acting** goal acts only through a
pipe that names `G<j>` in a gate or as its step.

| Edit | Effect |
| --- | --- |
| `invert j` | reorients the wanted set (`-` ↔ `+`, `-0` ↔ `+0`): Axiom 4's Reorient applied to a goal |
| `negate j` | takes the complement, a different move |

Both are one-line edits over an untouched machine.

`o<i>` and `q<i>` count live exits. Individually live exits need not be
jointly feasible. A landmark on them turns an option point into a word that
goals, gates and ports read like any other.

## 7. Ports, proxies and sockets

A port `O` lists lanes: **word lanes** (`L<k>`, `G<j>`) and **cell lanes**
(`c<i>`). It exposes shape only.

- **Reading.** Any number of machines may declare a proxy `C <m>.<lane>` of
  a cell lane and read it through atoms. Reading is by reference and never
  takes.
- **Taking.** A machine whose pipes touch a proxy **takes** through it. Each
  exported cell has **one taker** (`Port.Claim`): the first machine in
  declaration order. Every later machine's pipes on that cell are
  **refused**: reported as data and never run. The owner's own pipes still
  act on the cell, and all of them are settled together in one rotor pass,
  so a unit can never be spent twice. A proxy can only reach an exported
  cell, so nothing private leaks. A proxy of a word lane or a missing lane
  reads nowhere, and its pipes are refused.
- **Sockets.** `K <m>.<lane>` reads a word lane. It is read-only, costs one
  tick (§5), and reads reoriented across `M` / `M -`. An absent peer, an
  absent lane or a cell lane reads `?`.

## Example A: a socket across orientations
```vessel
V 3
T 6
M
C *
C 6 0
P 0-1 1
L n1 3
O L0
M -
C *
C 6 0
K 0.0
P 0-1 1 ?K0:-
M
C *
C 6 0
K 5.0
P 0-1 1 ?K0:-
P 0-1 1 ?K0~-
```
Machine 0 passes 3 at t4. Machine 1 faces the other way, reads that word as
`-` one tick later, and starts filling at t5. Machine 2 has no peer. Its
certain gate stays shut, and its possible gate is open from t1.

## Example B: a join narrows a supposition
```vessel
V 3
T 5
M
C *
C 6 0
P 0-1 1
L n1 2
L {}
L {+}
A L0 L1 L2
```
`L1` supposes "the count against a second mark", and `L2` states that the
second mark lies after the first. While the count is below the first mark,
the join settles `L1` to `-`. Once the count has passed the first mark, `L1`
is open again (`?`): the two marks alone cannot place it.

## Example C: one taker, many readers
```vessel
V 3
T 4
M
C 3 3
O c0
M
C 0.0
C 9 0
P 0-1 1
M
C 0.0
C 9 0
P 0-1 1
M
C 0.0
L n0 2
O L0
```
Machine 1 takes the exported cell. Machine 2's pipe is refused and never
runs. Machine 3 only reads, and is not a taker.

## Example D: an orthogonal outlet
```vessel
V 3
T 3
M
C 1 1
C 1 0
C 1 0
C 1 0
P 0-1 1
P 1-2 1 ?L1:+
P~ 1-3 1 ^L0:-
L @2
L n2 5
```
With the route shut, the outlet is recruited. Once the unit is off the order,
the route word is `?`.

## 8. Degeneracy and T+1 edits

Machines that are not joined and have equal-shaped ports are **siblings**
when their port words agree tick for tick; the verifier reports it. A single
edit (often a finer read, `watch`) can separate them. Each edit is one
structural primitive, and a suffix `@t` applies it before tick t.

| Edit | Effect |
| --- | --- |
| `cut p`, `recruit p`, `reverse p`, `reorient p` | pipe life and orientation |
| `width p w`, `cost p k`, `ungate p`, `gate p <gate>`, `use p [!]<ref>`, `retarget p a-b`, `add a-b w` | wiring |
| `cap i c`, `fill i n`, `pin a b` | cells (a fill mid-run is an external input) |
| `mark k v`, `res k h`, `landmark <atom> <mark> [h]` | landmarks |
| `want j <set>`, `invert j`, `negate j` | goals |
| `watch <lane> ...`, `plug j <m>.<lane>` | port and socket wiring |

## 9. Checks (`--check`, exit code)

- **Renumbering.** Every machine's cells are permuted with a random
  permutation, keeping pipe order; the traces must map back exactly.
- **Reorientation.** Every pipe definition in every machine is reoriented,
  and every reader of an order-derived word (path landmarks, goals on them,
  sockets carrying them) reorients with it. Counts must match, signed flows
  negate, and order words come back reoriented.
- **Per tick.** `Sides.Agree` between exact landmarks on one read; accounting
  and capacity; `offered = accepted + refused`.
- **Siblings.** Unjoined siblings must share port words.
- **Refusal, not exception.** Malformed lines are refused per block, and the
  run continues with exit code 1. Second takers are refused as data.

## 10. Reading guide

1. Draw the cells, pins and the arrow of each pipe definition, and note
   which cells are proxies of another machine.
2. For each pipe, note its use: forward, back, or following a word. Pipes
   that share a step word turn together.
3. For each landmark, find its read and its mark. A band means edge memory:
   look for gates wanting `+0` or `-0`.
4. Goals say what side is wanted. A pipe stepping on `G<j>` is the goal's
   hand.
5. Joins say what can be inferred without being read.
6. Run it: `python3 vessel_verify.py FILE`.

## 11. Sizes

**Elements.** Each element is one line of 2–6 tokens:

| Element | Example | Rough bits |
| --- | --- | --- |
| cell | `C 1 0` | 2–6 |
| proxy | `C 0.1` | 6 |
| pipe | `P 1-2 2 @L1 ?L2:+0` | ends 8 + width 2 + use 4 + 8 per gate |
| landmark | `L n1 5 2` | about 14, plus 2 bits of state |
| join | `A L0 L1 L2` | 12 |
| goal | `G L2 +` | 8, plus small counters |
| port lane, socket | `O c1 L0`, `K 1.0` | 4–8 |

**Motifs:**

| Motif | Lines |
| --- | --- |
| levelling valve, reversible conduit, goal hand, hysteresis switch | 2 each |
| interlocked door | 1 |
| two-faced site | 3 |
| read-only observer through a proxy | 2–3 |
| one-taker transfer | 2 (a proxy and a pipe) |
| a join over an open word | 2 (the open word and the join) |

**Machines** are 5–25 lines, and a world of several machines is 10–40.

## 12. What is native Gojo, and where it lives

| Construct | EncodingC source | Here |
| --- | --- | --- |
| side word codes 1 0 2 3 | `Laws/Sides.cs` (V + 2D) | same codes |
| step word = side word | `Sides.With == After`, `Against == Before` | same identity |
| count against count | `Sides.Compare` | landmark with an atom mark |
| edge kept at the mark | `Sides.Continuous`, `Crosses` | edge rule, both edges when unknown, jump evidence |
| joins | `Sides.Agree` via `Odv.Addition` | arc consistency over open words |
| supports, possible vs certain | `Workspaces/Supports.cs` (1 = still possible) | every word slot; `:` and `~` gates |
| reopen each step | `Forget` | open landmarks reopened every judgement |
| resolution band | `Odv` detection threshold | `h` |
| path read | `Paths.SideOf`, `Paths` reach (refuses loops) | `L @k`, closure scope, off-order `?` |
| definition vs use | `Paths.Advance`, `Paths.Reorient` | `@`, `!`, `reverse`, `reorient` |
| reoriented reading | `Odv.Reorient`, `Flipped`, `Odv.ReadIn` | `invert`; sockets across `M` / `M -` |
| pressure / debt | `Flow/Tension.cs` Plus / Minus | `b` / `d`, never netted |
| ports, one taker | `Substrate/Port.cs` (`Claim`), `Socket.cs` | cell lanes, proxies, refusal of second takers |
| unplugged reads nowhere | `Socket` (rows through it skipped) | `?`, never zero |
| two-faced error | `Workspaces/Gap.cs` "a later direction" | goal error word |
| supposition on a copy | `Flow/Fork.cs` | `--edit` runs on a copy |
| scope from a seed | `Workspaces/Closure.cs` | path scope |

**Lowering (documented direction, not implemented).**

- A cell is a unary count field.
- A pipe is a `Paths.Advance` move row whose step role is bound to a word
  field.
- A rotor is a binary reference in the rows store.
- A landmark is a `Sides.Compare` row plus an edge transition.
- A support is a `Supports` plane set.
- A join is `Sides.Agree` wired to supports.
- A goal is `Counts.Shortfall` once each way.
- A proxy is a lane of a `Port` plugged into a `Socket`, and the taker is
  the one wiring that writes through it.

## 13. Raided / rejected, and why

| From | Took | Rejected | How it fits |
| --- | --- | --- | --- |
| TBC | conserved cross-machine transfer with one taker | rate syntax per bond; take through a socket endpoint | a proxy cell is the exported cell; owner and taker settle it in one rotor pass |
| TBC | `Sides.Agree` as narrowing, not enumeration | the `<->` relation zoo (`cont`, `moves`, `cmp` …) and event reads | one join line; continuity is the edge rule; compare is a landmark |
| TBC | separate traversal polarity, two-faced goal error, read-only plugs | `dir` sites, rung integers, axes as a primitive, all-halt contention, signal-op catalogue | all are words: step words, error words, socket words; resolution is `h`; orthogonal means off the order |
| Aperture | support masks separating possible from certain | bit-mask arithmetic in expressions | `:` certain and `~` possible gates over the same support |
| Aperture | explicit socket-gather timing; off-order path reads unread | arithmetic recurrences, row anchors, row-order priority | the §5 timing table; the path scope includes outlets and refuses to place off-order material |
| Aperture | "missing is not zero" | — | `?` is all four words, never a sample |
| VESSEL-2 | the single side word, approach edge, definition vs use, rotors, ledgers, edit algebra, checks | ensemble enumeration of open counts, evidence lines | material is always settled; only knowledge is open (open landmarks + joins) |

## 14. Comparison and honest gaps

**Over doc2 (GBM-Text v1).** VESSEL-3 has no tables to decode: one law and
one read. Direction, approach memory, uncertainty and goals are words in the
same medium. The synchronous tick needs no staging, rotors replace priority,
and every T+1 claim is a mechanical edit plus a run.

**Where doc2 is stronger.** It offers arbitrary finite relation laws and
packed binary transport. VESSEL-3's only relation law is `Sides.Agree`.

**Still open.**

- **Joins narrow words, not counts.** An unknown amount of material is not
  representable by design: it is supposed as an open word, not an open count.
- **Arc consistency is incomplete.** It can miss conclusions that need two
  joins taken together (`Supports` has the same limit).
- **Dynamics cannot run backwards.** The tick is forward-only, so inference
  from later evidence about earlier counts is not supported.
- **No rung ladder.** There is no general resolution ladder above a single
  band, and sibling switching is a pattern, not a primitive.

Run `python3 vessel_verify.py <file> --check` (exit 0) and
`python3 -m unittest discover -s Gojo.EncodingC/Proposals`.
