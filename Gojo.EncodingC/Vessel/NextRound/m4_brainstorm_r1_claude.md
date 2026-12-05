# M4 Brainstorm, Round 1: Little Words, Deep Skeletons, Real Gaps (Claude)

**Baseline:** `98342eb5`.

**Short answer:** a systematic sweep confirms *carrying* and *selective seeing*. It also finds one gap that Rounds 1 and 2 wrongly left out: **things turning into other things**. Almost everything else is already reachable on V4, or collapses into one of those three.

---

## Q1. The deep skeletons

Nine shapes cover all seven families. Each is a small runnable pattern, not a word.

| Skeleton | Plain shape | Words and domains that reuse it |
|---|---|---|
| **1. Container** | An inside, an outside, and a boundary you cross | *in / into / out of / inside / through* (a box); *in an hour* (a time interval); *in trouble* (a region of states); *within budget*; *all / none* (the contents of a domain) |
| **2. Path** | A start, a route and a goal, plus how far along you are | *from / to / across / around*; *give / take / come / go*; *become* (a path through states); *finish*; *not yet*; *almost* |
| **3. Scale** | An amount on a line with marks on it | *more / less / most / enough / too much / barely / half / as…as*; *grow / shrink*; *one more* |
| **4. Push and barrier** | A tendency, something blocking it, and who adds or removes the block | *make / let / prevent / keep from / help / try / fail / despite / against / can / must / because* |
| **5. Ride-along link** | Two things that move as one; part and whole | *with* (accompaniment); *on*; *attached / apart*; *of*; *carry* |
| **6. Individual vs stuff** | Countable units with names versus anonymous amounts | *a / the / same / another / each / both / this / that*; mass vs count |
| **7. Access and view** | Who can reach or see what, from where | *show / hide*; *behind / between* (blocking); *open / close*; *here / there*; *near / far* (as "few hops away") |
| **8. Change of kind** | Inputs are used up and outputs appear by a fixed recipe | *become / turn into / mix into / split into / consume / produce / wear out / melt / freeze* |
| **9. Episode** | Before, start, ongoing, stop or finish, after, and repeats | *was / is / will be / still / already / just / since / while / again / starts to / keeps …-ing / stops* |

**Surprising unifications:**
- ***on* and *in*.** Both mean "a region that belongs to a carrier and rides along with it".
  - *in* has walls, so getting at the thing needs an opening.
  - *on* has no lid. Things are reachable from outside, and they fall off if the support goes away.
  - The difference is one access gate plus one "support removed → falls" rule.
- ***until* and *in time*.** They share the same boundary in time, with opposite roles.
  - *until* means a state holds up to the boundary.
  - *in time* means an event happens before it.
  - *just in time* is the narrow case, where the event lands in the last tick before the boundary.
- ***let / prevent / despite / try / against*** are all the push-and-barrier skeleton:
  - *prevent* adds a barrier, and *let* removes one.
  - *despite* means a barrier was present and lost.
  - *try* is a push whose outcome is unknown; *fail* is a push that a barrier won.
  - *against* (leaning against a door) is a push that produces no motion at all.
- ***with* as instrument and *with* as catalyst** are the same thing. The knife or the enzyme is a *required presence* that is not used up: a gate that reads "is it there?".
  - *with* meaning accompaniment ("walked with her dog") is a different skeleton altogether: a ride-along link.
- ***open / close* and *show / hide*** are the same gate. One controls the flow of stuff, the other the flow of information.
- ***almost* and *not yet*** are the same "before the mark" reading. *almost* adds "and within a small band of it".
- ***again* and *another*** are both "second one". *again* means a second occurrence of the same kind of event; *another* means a second individual.

## Q2. An honest audit of frozen V4

### Works today (by composing traces, counterfactual runs and small library machines)

- **Force dynamics: native, through the driven-vs-control harness.**
  - *make*: the outcome happens with the driver and not without it.
  - *prevent*: the reverse.
  - *keep from*: prevention that holds across a whole window.
  - *let* vs *make*: the driver only opened a gate or cut a blocker, and the units came from the patient's own pressure. Under *make*, the driver supplied the push or the units. V4 records both kinds of driver action, so this is a reading, not a new mechanism.
  - *try / fail / against*: V4 already records **pressure that was blocked** ("wanted to move, no room or gate shut"). That is exactly a push without motion.
  - *despite*: the outcome was met while a resisting pressure was present, and removing the resistance makes it happen sooner.
  - *help*: needs four runs (neither / A / B / both), which is a library recipe.
  - **Honest edge case:** *because* is a single counterfactual. When two causes are each sufficient on their own (two people push the same cart), removing either one changes nothing, so "because of A" fails. The right answer there is **Unknown**, not "no". The library must report that and not fake a verdict.
- **Instruments and catalysts.** The cutting pipe is gated on "knife count ≥ 1" and the knife never moves. *without a knife* is the control run. Wear-out (dull after 3 cuts) is a running count of uses that closes the gate. That is native, but only while the knife *stays the same kind* and only counts up to a gate. See the change-of-kind wall below.
- **Time and aspect: native.** Fixed windows, edges and counts cover:
  - *still* (held at both ends), *already* (earlier than a reference), *not yet*, *just* (within one tick);
  - *since*, *while* (overlap), *until*, *again* (second crossing);
  - *starts* / *stops* (flow begins or ends), *keeps -ing* (sustained flow), *finishes* (goal reached).
  - **Ongoing incomplete action works.** "She was crossing the street when the car came" means named person #3 is in a mid-street cell: she entered from curb A and has not yet reached curb B. It stays true even if she never finishes.
  - **Honest edge case:** "now" (was / is / will be) has to be supplied by whoever is asking. Nothing in V4 knows what "now" is.
- **Reference.**
  - *the*: a named unit in an ordered cell, or a named cell or machine.
  - *a*: some unit of the right kind.
  - *same*: same name, or same kind. These are two readings and must not be merged.
  - *another / one more*: a different name, or count + 1.
  - *each / both / every*: for a **fixed, fully observed** set this is a plain "and" over the members. If any member is unobserved, the answer is Unknown.
  - **Honest edge case:** *the* is impossible inside a mixed bag ("the drop of water"), because the bag erases names. That is correct physics, not a bug.
- **Degree: native.**
  - *more / less / as…as*: compare two counts (a mark's threshold can be another count).
  - *enough / too much*: a threshold crossing, or overflow pressure.
  - *almost*: the "before" side within the mark's resolution band.
  - *barely*: just crossed.
  - *half*: count compared against room left.
  - *faster than*: compare flows over the same window.
- **Static space and access.**
  - *in / into / out of / through*, *around* (reached C without ever entering B), *across*, *between* as "on the route between".
  - *near / far* as hop counts in a fixed layout.
  - *give / take / come / go / from / to / by* between fixed places (the pipe's owner is the *by*).
  - *open / close* as gate edits.
  - Broadcasting a fact to many listeners: many sockets can read one lane.
  - Remembering a fact after the source changes: a latch.
- **Creating structure** ("dig a hole", "build a shelf") works if it is pre-allocated as spare cells and pipes that get recruited. It is bounded, which is fine.

### Genuine walls

1. **Ride-along motion.** A cup *in* a box and a cup *on* a tray, where the box or tray moves to another room.
   - V4 can only move the cup with its own transfers, or by re-wiring with edits.
   - That gives the cup a history of crossings it never made, and moving a box of 50 things costs 50 moves.
   - The same wall blocks:
     - *with* (accompaniment);
     - *attached* (staying together while moving);
     - *this / that* relative to someone who moves;
     - "every box **in the room**" when boxes come and go;
     - a named thing that has an amount ("half of *the* cake").
2. **One observer blind, another seeing.**
   - A V4 socket always delivers the current word once it is bound. There is no way to make one reader "can't see" while another still reads, without either faking a zero or copying stock that then goes stale.
   - **Identity perception is a second gap here.** Signals can say "something is in the drawer" but not "*key #7* is in the drawer". No reading looks up a specific name in a cell.
3. **Change of kind (new, missed in Rounds 1 and 2).** Ice → water; flour + water → dough; one board → two pieces; a sharp knife → a dull knife.
   - V4 can only fake these with "drain to the outside, then refill from the outside".
   - Those two steps are **not tied together**. If the water tank is full, the ice still vanishes, and stuff disappears. A 2:1 recipe can run half-way.
   - Names are lost: no "this piece came from that board".
   - Kinds are also capped at 4 per world, which a melt/boil chain or a recipe exhausts quickly.
4. **Dynamic group quantifiers** (*every box in the room*, *each person gets one*) are walls **only** because the room's membership moves. Once things can ride along, this becomes a reading over the room's current list of names, with an honest Unknown when observation is partial.

Things that only *look* like walls:
- **Fracture:** a latch.
- **Support / *on*:** a library rule, "support gone → slide down", plus ride-along.
- **Ongoing actions:** a named unit part-way along a path.
- **Cycles and rhythms:** fill/drain feedback with a threshold band.
- **Relative speeds:** comparing counts.
- **Nested if-then:** nested counterfactual runs. This is only a budget problem.
- **Intention behind *try*:** out of scope (minds). The physical reading of *try* above is enough for M4.

## Q3. The smallest set of new core pieces, ranked

1. **Ride-along carriers.**
   - What it is: a container gets a non-erasable token that ordinary pipes move. The contents never move.
   - It also needs a "*name N is in cell C*" check that gates *and* marks can read, which also closes the identity-perception gap.
   - **Why it can't be built from V4:** every emulation either fakes crossings or costs one move per item carried.
   - **Unlocks about 20 words across families 1, 2, 5, 6 and 7:**
     - *with, on, carry, attached, apart*;
     - *near / far* as they change, *come / go* with things;
     - *this / that* for a moving viewer;
     - *every / each* over changing groups, *the* for perceived names, *half of the cake*.
2. **Recipe-based change of kind.**
   - What it is: one atomic step that consumes fixed integer amounts and produces fixed integer amounts. It is all or nothing, gated like a pipe, and never runs half-way. It carries an **identity rule**:
     - *keep the name* (knife becomes dull, ice cube becomes a puddle that is still "the same one");
     - *new names with a parent link* (split into two pieces, combine into one dough);
     - *erase into bulk*.
   - **Why it can't be built from V4:** emulating it loses stuff when a step is blocked, and breaks lineage.
   - Conservation becomes "conservation up to declared recipes". That is still checkable.
   - **Unlocks about 15 words**, mostly in family 5 plus some in 3, 6 and 4:
     - *become, turn into, mix into, split into, consume→produce, grow from feed, wear out, melt, freeze, cook*;
     - *another piece* and *the same one after it changed*.
   - It probably forces K above 4, or kinds that can be reused per region.
3. **Per-observer view gate.**
   - What it is: a reading connection that can be switched to "can't see right now". That state is distinct from "zero" and from "unknown at the source".
   - **Why it can't be built from V4:** the socket copy in V4 is unconditional.
   - **Unlocks about 10 words, families 2, 4 and 7:** *show, hide, behind, between* (blocking), *visible, notice, doesn't see*, and honest *all / none* under partial view.
   - It is also the smallest of the three changes.

Everything else collapses into these three, a library machine, or the reading layer.

## Q4. Lookup signatures and the first build on frozen V4

**Skeletons as coarse keys.**
- Every runnable machine gets a tiny **skeleton fingerprint**: which of the nine shapes it contains. For example, it has a bounded interior with entry and exit seams, a blocked push, a threshold mark, a ride-along link, a recipe, a view gate, a feedback loop, or named units.
- The fingerprint is read straight from the machine's wiring plus one sample run. It needs no English.
- Lookup first keeps only cards whose fingerprint fits, e.g. "boundary crossing + blocked push + view loss". After that it checks ordered event pairs ("A happened, then later B"). Only the handful of survivors are actually run and certified.
- A word, written as a reading, compiles to the *same* fingerprint. That makes the little-word map and the memory index one thing.

**Build first: a reading layer plus a wall-test suite on frozen V4.** No Core changes. Each scenario runs against a brute-force reference checker, with Met, Unmet and Unknown kept distinct.

1. **Held back by a dam.**
   - Setup: a reservoir with a gated outlet.
   - Pass: *prevent* (dam in), *let* (the driver only removes the dam, and the water's own pressure does the rest), *make* (the driver pumps), *against* (pressure with no flow), *keep from* over a window. *let* and *make* must be told apart.
2. **Not yet full, almost, just in time.** A bucket fills toward a mark before a deadline. Pass: every tick's *not yet / almost / barely / enough / too much / just in time / until* matches the oracle.
3. **Moved despite resistance.** A cart is pushed through a narrow, back-pressured passage. Pass:
   - *despite* holds;
   - with resistance removed, the cart arrives earlier;
   - the two-pushers case returns **Unknown** for "because of A".
4. **She was crossing the street when the car came.** Named person #3 is on a three-cell street, and a car event blocks her at mid-street. Pass: *was crossing* holds even though she never *finishes*; *again* and *keeps* match on a second crossing.
5. **Cut with a knife.** Pass:
   - the knife gates the cut and is never consumed;
   - *without a knife* (the control run) fails;
   - the knife dulls after three uses.
6. **Wall probes, which must fail in the documented way:**
   - (a) cup on a tray moved to the kitchen: the only V4 encodings show cup crossings or per-item cost;
   - (b) ice → water with the water tank full: the emulation loses stuff (the conservation audit flags it);
   - (c) two observers with a screen between one of them and the target: V4 cannot blind only one;
   - (d) "every box in the room" as boxes move.
   
   Each failure is a recorded, reproducible fact. A wall only earns a new core piece if its probe fails *and* the same failure shows up in at least two unrelated domains.
