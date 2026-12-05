# Milestone 4B (Core `V 5`) Joint Design — Round 1 (Claude)

**Baseline:** `8e7fc892`. This is a design only: no code was edited.

**Grounding.** I read the following Core sources:
- `VesselRuntime.cs`: `Tick`, `Gather`, `Resolve`, `PathSide`, `Word/Step/Gated`;
- `VesselRuntimeV4.cs`: `TickGeneral` and the bridge asserts;
- `VesselV4Types.cs`;
- `VesselEdits.cs`: the `Plan` verb table;
- `VesselPressure.cs`: `Record` and the `Apply(t)` order;
- the `VesselModel.cs` parser.

I also read these EncodingC sources:
- `VesselCertify.IsFiatAction`;
- `VesselPlanner`, `VesselGoal` and `VesselSkeletons`;
- `Readings/`;
- `VesselM4aWallProbeTests.cs`.

**Status labels.** Everything below is **exploratory**: it proposes Core V5 law. Anything marked *(implemented)* already exists in V4.

## 0. Design stance (one paragraph)

Each wall becomes one small structural relation that reuses an existing V4 mechanism. None of them needs a new subsystem.
- **W1** is a *containment relation*: a cell rides on a tracked parcel. Where the contents are is a **calculated read** through the parcel's location; it is never copied or moved. So carrying anything is exactly one ordinary unit transfer of the carrier.
- **W2** is a *gate on a socket*: the same `?ref:set` gate grammar that pipes already use, evaluated in the observer's machine during `Gather`. When it fails, the socket reads `AllMask`, which is the honest form of "unread".
- **W3** is a *recipe*: one local, all-or-nothing exchange relation over a machine's own cells. It runs as a new phase **after** transfers settle, against settled stock, and it records its own ledger.

All three are opt-in and sparse. A V3 or V4 program runs exactly as it does today.

---

## 1. The three primitives

### W1 — Ride-along carriers (containment)

**Model.**
- `VesselMachine.Holds : Dictionary<int cell, int carrierId>` (sparse). An owned, finite cell `c` with `Holds[c] = P` is a **hold**: a compartment that rides on the tracked parcel `P > 0`.
- One carrier may have several holds: a box with two compartments, or a tray surface plus a drawer. Holds may be Bag or ordered.
- The carrier `P` sits in an ordered cell in any machine, like any V4 tracked parcel. Parcel IDs are already world-global and unique (*implemented*, by stitch rebase).
- **Location is a read, not state.** `Chain(c)` is the containment chain of cell `c`: the cell currently holding `Holds[c]`, then, if that cell is itself a hold, the cell holding *its* carrier, and so on.
  - "Cup 1 is in the kitchen" holds iff parcel 1's cell is the kitchen or has the kitchen in its `Chain`.
  - Nesting (cup on tray in box) needs nothing extra.

**Text (`V 5`).**
- A hold is declared with a suffix on any owned finite cell line: `C <cap> <stock> ^<carrierId>`. For example, `C 8 F [1,2] ^9` means "a FIFO surface holding cups 1 and 2, riding on parcel 9".
- **Where-read.** This reuses the existing path-witness landmark `L @<cell>` (*implemented*: `PathSide` returns Before/At/After along pipe order) with a selector: `L @<cell> ^<hold>`.
  - In `PathSide`, the set of "held cells" becomes *the local cells, resolved through `Gid` so proxies work, that lie in `Chain(hold)`*, instead of "cells with count > 0".
  - The read is At iff the carrier is, at any depth, in `<cell>`. Off-route gives `AllMask`.
  - A gate such as `?L3:0` therefore means "only while my carrier is at the freezer". No new atom or word semantics are needed, and order stays primitive (Axiom 3).

**Live edits** (`VesselEdits`):
- `hold <cell> <id>` and `hold <cell> -` (detach). Both are **Fiat**, because attaching a hold mid-run teleports its contents.

**Structural refusals** (new `VesselStructuralRefusalKind` values), checked at parse and edit time against the full scope:
- `InvalidHold`: a proxy, exterior, or out-of-range cell.
- `UnknownCarrier`: `P` is not a live tracked parcel in scope at tick 0.
- `CarrierCycle`: `P` lies inside its own hold chain.
- `ContainmentDepth`: depth above `VesselLimits.MaxCarrierDepth = 8`.

`StitchWithRebase` must alpha-rename `^id` together with the parcel lists.

**Tick semantics.** These are integer-only and deterministic. Everything is decided inside V4's existing Offer and Move phases. Only **carrier units** (IDs that appear in some `Holds`) get extra checks.
1. **Hold-at-rest rule (cycle prevention without search).**
   - After Offer, let `Moving` be the set of carrier IDs present in any offer sequence. This is the full offered set, computed before anything is held, so it does not depend on order.
   - A carrier unit whose destination cell `d` is a hold, and where `Chain(d)` at tick start contains a carrier in `Moving`, is held, truncating the ordered prefix exactly as `OrderHeld` does. This adds the `VesselIdPressureKind.HoldInMotion` witness.
   - **Consequence:** every hold that receives a carrier this tick has a static chain. A cycle would need `P ∈ Chain(d)`, which implies `P ∈ Moving`, which is already held. So **a cycle cannot form at runtime**, and no post-move repair is needed.
   - Also held: arrival depth above `MaxCarrierDepth` (`ContainmentDepth` pressure).
2. **No silent erasure of a carrier.** A carrier unit whose transfer would erase its identity (Rule B: into a Bag, into `*`, or through a coarsened seam) is not offered. This adds the `CarrierErasureHeld` witness. (What *should* happen instead is fork F1.)
3. Contents never move. Their counts, vectors and parcel lists are untouched. The transfer ledger for a carry is **one** `VesselUnitTransfer` for the carrier.

**Conservation and telemetry.**
- New bridge invariant (I-e): after Move and Recipes, every non-empty hold's carrier is live, and the containment graph is acyclic.
- `VesselMachineTopology` gains `Holds`, so live edits are captured per tick.
- A new Core static read, `VesselContainment.Chain(snapshot, machine, cell)` and `Members(snapshot, machine, cell)`, gives Readings and Certify a single shared implementation, so neither guesses.
- No per-content events are emitted: a carry is the carrier's transfer plus the static `Holds`.

**W1 probes become native passes:**
- **W1a.** A tray carrying N ∈ {1, 2, 4} cups shows **one** crossing, carrier 9, with zero descendant crossings.
- **W1a (narrow move).** A width-1 pipe still moves the whole tray. It is one unit, so it can never be in two rooms at once.
- **W1a (empty tray).** Moving an empty tray is visible: it is still a transfer of parcel 9.
- **W1b.** After the move, `VesselInRegion(kitchen, parcel 1)` is Met.
- **W1c.** "Every cup currently in the kitchen" quantifies over `Members(kitchen, t)`, so cup 7 arriving changes the domain.
- The **V4 wall tests stay** as V4-program regressions. They remain true under V5 because they use no V5 syntax. New `W1n*` tests sit beside them.

### W2 — Per-observer view gates

**Model.**
- `VesselMachine.SocketGates : Dictionary<int socket, List<VesselGate>>` (sparse). These are the same gate records pipes use (*implemented* `VesselGate`).
- Gate refs may name only the observer's **own** landmarks and goals (`L`, `G`), never a socket `K`. That keeps `Gather` free of dependence on evaluation order. Violations give the refusal `InvalidViewGate`.
- A screen is ordinary structure the observer senses, typically a **passive reader proxy** of the screen cell plus a gauge: `C 3.0` / `L n<proxy> 0` / `K 0.0 ?L0:0`.

**Text.**
- `K <peer>.<lane> [?<ref>:<set>]...`. In V4 a `K` line has exactly two tokens, so the extra tokens cannot be mistaken for anything in an existing program.
- Edits reuse the pipe verbs with a `K` prefix: `gate K<j> <ref>:<set>` and `ungate K<j>`. Both are Rewire.

**Tick semantics (`Gather`, phase 7).**
- Port words are snapshotted first, as today.
- For each socket, the word is computed as today. Then, if any gate fails `VesselWords.Holds(Word(ref, observerState), mask, certain)` on the observer's **just-judged** state, the socket reads `AllMask`.
- An unread gate word (the screen state itself unknown) also fails, so "unsure whether screened" counts as "unseen". **It can never become a false zero.**
- The producer and other observers are untouched by construction, because the gate belongs to one socket.
- `Init` and `SampleSocket` apply the same rule.

**Telemetry.**
- New `VesselViewDetail(Tick, ObserverMachine, Socket, GateIndex, GateRef, GateSupport, GateUnread, PeerMachine, PeerLane)`, emitted for every occluded socket at every tick.
- Readings gain `VesselUnknownCause.Occluded`. This is EncodingC only, not Core. It is distinct from `Unobserved` (the producer is unread) and `OpenSlot` (the socket is unbound), so "the curtain hid it" is never confused with "nobody knew".

**W2 probes become native passes:**
- **W2a.** Alice is gated on the screen and Bob is not. While the screen is up, Alice reads `AllMask` with `Occluded`, and Bob still sees ≥ 2 distinct words.
- **W2b(3).** Blinding is now world-driven: a pump fills the screen. No host `plug K0 ?` edit is involved.
- **W2b(4).** The gated-relay false zero is replaced by a direct view gate. Alice's reading is `Unknown(Occluded)`, never Unmet.
- The V4 tests stay as V4 regressions.

### W3 — Atomic local recipes

**Model.**
- `VesselRecipeTerm(int Cell, int Kind, int Count)` with `Count ≥ 1`.
- `VesselRecipe { In, Out : List<Term>; Width; Gates; Active }`, stored in `VesselMachine.Recipes`.
- Terms name **owned finite cells only**. Proxy or exterior terms are refused (`RecipeOnProxy`), which keeps the change local and avoids any new taker law.
- Limits: `In.Count, Out.Count ≤ VesselLimits.MaxRecipeTerms = 4`, and `In` must be non-empty (`InvalidRecipe`).
  - A recipe with an empty input side would be an exterior source in disguise.
  - An empty output side is allowed: destruction or evaporation, with its ledger kept.
- New per-recipe state: `VesselMachineState.X[r]` (firings this tick) and `Z[r]` (firings wanted while the gates were open but held).
- They are readable as new atoms `x<r>` and `z<r>`, mirroring the pipe atoms `f` and `d`. So structure can react to a recipe that was blocked: "the jar cracks when its freezing is held".

**Text.**
- `R <in> > <out> [width] [?<ref>:<set>]...`, where a term is `<cell>[#<kind>][:<count>]`. Examples:
  - dough: `R 0:1,1:1 > 2:1 1`
  - freezing in a sealed jar (K = 2, kind 0 water, kind 1 ice): `R 0#0:1 > 0#1:2`
  - fracture in an ordered cell: `R 3:1 > 4:2`
- Edits:
  - `recipe <spec>` is **Fiat**, because it adds a law;
  - `cut R<r>` is Actuate;
  - `gate R<r> …` and `ungate R<r>` are Rewire;
  - `width R<r> <w>` is Rewire.

**Tick semantics (new phase 4, after Move, before Judge).**
1. A recipe is *open* iff it is `Active` and its gates hold on **tick-start** words. This is decided in phase 2, next to pipe gates, so pipes and recipes read the same moment.
2. On the post-transfer stock `n1`, for each machine in index order, a per-machine rotor `_rrot[mi]` round-robins over its open recipes, **one firing at a time**. A firing is admitted iff **all** of the following hold:
   - Every input term has `Count` units of `Kind` available. For an **ordered** cell, the units are taken from the head (FIFO front, LIFO top), and the head's kind must match, otherwise `InputHeadBlocked`.
   - For every touched cell, `n − in + out ≤ cap` (net room, so a cell can be both input and output).
   - No consumed unit is a carrier with a non-empty hold (`CarrierOccupied`; see F1).
   - The quantum-work budget allows `Σ counts`.
3. If a firing is admitted, it applies atomically:
   - consumed ordered units are removed (their IDs are **retired**, not erased);
   - produced units are appended to the tail in term order, as **anonymous** (`Id 0`, see F3);
   - Bag vectors are adjusted.
   - If it is not admitted, nothing changes and the first failing reason is recorded.
4. The rotor stops when no open recipe can fire or every open recipe has used its `Width`.
   - Recipes in different machines touch disjoint owned cells, so machine order does not affect results.
   - Inside one machine, the rotor is the same fairness device that pipes use.
5. **Classifying a shortfall** uses only stock, never heuristics:
   - `InputShort`: the tick-start stock was already insufficient.
   - `InputContested`: the tick-start stock was sufficient, but transfers took it this tick. Example: "the bird took the flour".
   - `RoomShort`, `InputHeadBlocked`, `CarrierOccupied`, `GateClosed`, `WorkCapped`.

**Conservation and telemetry.**
- New `VesselRecipeFiring(Tick, Machine, Recipe, Ordinal, IReadOnlyList<int> ConsumedParcelIds)`. The per-term amounts are the recipe's own declared terms, so the ledger is exact without copying them.
- New `VesselRecipeDetail(Tick, Machine, Recipe, VesselRecipePressureKind, Amount, Cell?, Kind?, BlockingParcelId?)`.
- The bridge asserts are extended in three ways:
  - total delta = transfer expectation + Σ over firings (Σout − Σin), checked per kind;
  - queue histograms are rechecked after phase 4;
  - invariant (I-d) allows an ID to vanish iff it was erased by a transfer **or** retired by a recorded firing.
- No `*` is involved anywhere, so there are **no fake exterior sources or sinks**.

**W3 probes become native passes:**
- **W3a.**
  - Undisturbed: `(2, 2, 2)`.
  - Water withheld at `@2`: flour consumed always equals water consumed, which always equals dough produced. The run ends at `(1, 1, 1)` or `(2, 2, 2)`, never `(2, 1, 2)`.
  - Raced: the rival pipe wins the last flour in Move. The recipe records `InputContested` with no dough, never "dough from water alone".
- **W3b.**
  - The jar (cap 3, 3 water, K = 2) records `RoomShort` and does not fire. Water expanding has no room, and the pressure is the witness.
  - With cap 4, it fires once, giving 2 water and 2 ice, then holds.
  - A dry jar produces no ice.
  - The 1:2 ratio is exact by construction.

---

## 2. Joint tick order and interactions

**Order** (✱ marks something new):
```text
Record loop:   Apply(t) timed edits  →  ✱ PreTick snapshot (post-edit, pre-tick)
world.Tick():  1 Recruit spares (tick-start words)
               2 Open pipes + ✱ open recipes (tick-start words; one moment for both)
               3 Offer → ✱ carrier checks (HoldInMotion, CarrierErasureHeld, depth) → Accept → Move   [V4 arbitration unchanged]
               4 ✱ Recipes on settled stock (atomic firings, rotor)
               5 Bridge invariants (+ I-e containment, + recipe ledger)
               6 Judge (marks incl. ✱ where-reads via Chain, ✱ x/z atoms)
               7 Gather (+ ✱ view gates on the observer's just-judged words)
```

**Why this order:**
- **Transfers come before recipes.** Recipes need settled stock to be atomic without a reservation protocol. V4's pairwise arbitration stays untouched, and every race leaves a witness (`InputContested`). F2 asks the user to confirm who wins races.
- **Containment is checked inside Offer.** It is the only place where a carrier unit can be held cleanly, as a prefix truncation, before Accept commits room.
- **View gates are applied last.** The observer's sight then reflects the world after everything that happened this tick, which matches how sockets already sample post-Judge words. Gates read only `L`/`G`, so Gather stays free of order dependence.
- **The PreTick snapshot** removes a Readings guess at its source. The M4A final audit (B1) showed that Readings judged tick-`t` pressure against `Snapshots[t−1]`, which is the stock *before* `Apply(t)`.

**Cross-primitive cases:**
- **A jar of water carried into a freezer, where it freezes and expands.**
  - The jar is carrier 5. Its hold `c7` (K = 2) holds water.
  - It has the recipe `R 7#0:1 > 7#1:2 ?L2:0`, where `L2 = L @<freezer> ^7`.
  - Tick t: the jar moves in during phase 3. The where-read becomes At in phase 6 of tick t, so the recipe opens at t+1. That is one tick of latency, consistent with pipe gates.
  - Phase 4 at t+1: it fires if there is room, otherwise `RoomShort`. `z0 > 0` can open a crack recipe at t+2.
  - The crack recipe: `R <jarParcelCell>:1 > <shardsCell>:2 ?…`. This consumes carrier 5, so it is held by `CarrierOccupied` while the hold is not empty. See F1.
- **A screen hides a moving tray or a recipe.**
  - Alice's socket is gated by the screen and Bob's is not.
  - "Did the tray arrive / did the dough form?" are ordinary `Word` reads on exported landmarks: the where-read, or `x<r>` through a gauge.
  - Alice gets `Unknown(Occluded)`; Bob gets Met or Unmet.
  - Material behaviour is identical in both cases (passivity is preserved, since a view gate drains nothing).
- **A recipe consumes or produces tracked parcels or containers.**
  - Consumed IDs are retired with lineage in `VesselRecipeFiring`.
  - Products are anonymous (F3).
  - Consuming a non-empty carrier is held (F1).
  - Consuming an *empty* carrier retires it. Its holds become empty and orphaned, so the where-read gives `AllMask`, and invariant I-e holds because empty orphans are allowed.
- **A container inside a container.**
  - The hold-at-rest rule prevents runtime cycles.
  - Parse and edit checks prevent static cycles.
  - Depth is bounded, and exceeding it is pressure, never an exception.
- **`VesselCertify.IsFiatAction`:**
  - Add `recipe` and `hold` as Fiat.
  - Recipe and view `gate`/`ungate`/`width` are Rewire, and `cut R<r>` is Actuate, matching how the same verbs are classed for pipes.
  - **Hook:** this classification should stop parsing verb text (cross-check A4). Proposal: `VesselEdits.TryPlan` returns a structural `VesselEditEffect` flags value (`ChangesStock | ChangesLaw | ChangesWiring | ChangesActuation`), computed inside the existing `Plan` switch. `IsFiatAction` becomes `(effect & (Stock | Law)) != 0`. That is about 20 lines in Core, and it closes the spelling loophole for every future verb.
- **`VesselSkeletonSignature`.** I propose four new static flags and five new event kinds. Both enums have spare bits.
  - Static flags: `CarrierHold`, `ViewGate`, `LocalRecipe`, `LocusGate`.
  - Event kinds: `Carried` (a carrier transfer with a non-empty hold), `Occluded` (onset), `Revealed`, `Transformed` (recipe fired), `TransformHeld`.
  - Motifs pair them within a component, exactly as M4A does. Examples:
    - `Carried → Transformed` means "took it somewhere and it changed";
    - `Occluded → (producer word change) → Revealed` means "it happened behind her back".

---

## 3. New experiments unlocked

1. **Moving house (physical).**
   - A box holds a tray, which holds cups.
   - Assert:
     - one carry moves everything;
     - "every cup in the kitchen" is a dynamic quantifier;
     - putting the box into the tray's own hold is held (`HoldInMotion` or a static refusal), never thrown;
     - a narrow doorway never splits a tray.
2. **Sally–Anne (occlusion + carriers).**
   - A marble moves basket → box while Sally's view is gated by the world (she "leaves the room").
   - Bob sees `Moved`, and Sally reads `Occluded` for that window.
   - With F4's hold-last option, Sally's *own* pipe still acts on the stale word: she goes to the basket. That is a false belief carried in structure, not in host code.
3. **The frozen jar (carrier + recipe + pressure).**
   - Readings: "The jar cracked **because** the water froze with no room".
   - The cause chain is: `Carried` to the freezer → `TransformHeld(RoomShort)` → the crack recipe fires.
   - The counterfactuals are a cap 4 jar (no crack) and a jar that never reaches the freezer (no freezing).
4. **Fracture and lineage.**
   - Vase #5 falls (moves to the floor cell), and a fracture recipe gated on the floor where-read turns it into 2 shards.
   - Readings: "broken", "the pieces of the vase" (products of the firing that retired #5), "already/not yet broken".
5. **Bakery under a curtain (all three).**
   - The bowl is carried to the oven, and dough becomes bread only when the oven where-read is At.
   - Alice is outside a curtain and Bob is inside.
   - Readings: "Alice doesn't know whether the bread is ready", "Bob saw it rise".
   - A rival who steals the flour causes `InputContested`, giving "there would have been bread if …".
6. **Two-state event-path generation.** Covered next.

### Two-state event-path generation

**What already works once V5 lands**, which is *implemented* machinery receiving new anchors:
- `VesselPlanner.Plan(machines, VesselPhysicalGoal, regime, budget)` already does bounded, cost-layered search over non-fiat edits. It certifies every fork through `VesselCertify.Path` and returns a **`MinimalClass`** (all minimal paths, kept as competing stories), plus `BestPartial`.
- An end state that can be written as count, word, parcel-at, delivery or order clauses already plans. V5 adds new physics for those clauses to talk about.

**Small hooks that make start → end clean.** None of these bloat Core.
1. **Event path = certified trace projection** (Readings, no Core change).
   - `VesselEventPath.Of(certificate)` lists the ordered events: transfers aggregated per pipe and tick, `Carried`, `Transformed`, `TransformHeld`, `Occluded`/`Revealed`, plus the action steps.
   - The *story* is the certified trace. The *plan* is the edit list.
2. **The end state as a reading or a snapshot** (EncodingC).
   - `VesselReadingClause(VesselReading)` lets any M4A reading be a goal term. It is evaluated on the same single certified replay.
   - `VesselStateGoal.From(snapshot, focus)` lowers a target snapshot into clauses, but only for the **selected** cells, parcels and holds. Unselected means "don't care", never zero (§7.1).
3. **Planner anchors for the new pressure** (EncodingC binder).
   - `CarrierElsewhere` → recruit, ungate or plug toward the carrier route.
   - `RecipeInputShort` / `InputContested` → supply the input or cut the rival.
   - `RecipeRoomShort` → drain the output.
   - `ViewOccluded` → lower the screen.
   - These come straight from V5's structured details, so the binder never parses text.
4. **A start state other than tick 0** (one Core hook).
   - `VesselProgram.FromSnapshot(trace, t)` crystallizes a snapshot (stock, vectors, parcels, holds, word latches) into a new initial program, so any observed state can be a start.
   - Caveat, stated honestly: rotor positions (`_orot`, `_irot`, `_krot`, `_rrot`) restart at 0. The rebased run is a *new* world with its own `WorldRevision`, not a continuation.
5. **The `VesselEditEffect` hook** from §2. It makes "non-fiat" a structural fact, which minimal path generation depends on.

**Limits.**
- Search stays bounded (`AbsoluteMaxSteps = 8`, fork and tick budgets).
- "Find what *happened*" (abduction with no actions) is the same search restricted to `recruit` and other actuations at chosen ticks. It is not a new solver.

---

## 4. Open design forks (need a user decision)

- **F1. What happens to a container's contents when the container is destroyed, leaves the world, or is dropped into a pile where things lose their identity?**
  - Example: a box of cups gets crushed, or is thrown into the bin.
  - Options:
    - **(a)** Not allowed while it holds anything. The world records "held: still full", so you empty it first.
    - **(b)** The contents spill into wherever the box was, if there is room, as one atomic step.
    - **(c)** The contents go with it.
  - **Recommend (a)** for V5. It is exact, needs no new placement rule, and still gives the pressure evidence. (b) can follow as a recipe extension.
- **F2. When a pipe and a recipe both want the last unit in the same tick, who gets it?**
  - Example: the bird and the mixer both reach for the last flour.
  - Options:
    - **(A)** Movement first, then recipes: the bird wins, and the mixer records "contested".
    - **(B)** Recipes first.
    - **(C)** One shared fair rotor for both.
  - **Recommend (A)**. It is simplest and fully witnessed. Priority can still be authored with gates. (C) needs multi-cell atomic offers inside the arbitration loop.
- **F3. Do the things a recipe makes get their own trackable identities?**
  - Example: can you follow "shard 2 of the vase" after it slides away?
  - Options:
    - **(a)** No: products are anonymous, and the firing records which IDs it consumed (lineage).
    - **(b)** Yes: Core mints fresh IDs from a deterministic world counter.
  - **Recommend (a)** for V5. (b) needs an ID authority that survives stitching and rebasing, which is a bigger design.
- **F4. When something is hidden from Alice, does her view go blank, or does she keep seeing what she last saw?**
  - Example: Sally leaves the room. Does she "not know where the marble is", or "still think it's in the basket"?
  - Options:
    - **(a)** Blank (`AllMask`) only.
    - **(b)** Keep the last-seen word (stale but usable, so the observer's own pipes can act on a false belief).
    - **(c)** Both, chosen per socket: `K 0.0 ?L1:0` blanks, and a trailing `~` holds the last word.
  - **Recommend (c)**, with the default blank. That is honest by default, and Sally–Anne can be expressed in structure. A held word is still marked `Occluded` in telemetry, so Readings never treat stale as current.

**Decided here, not forks:**
- the where-read is transitive (a jar in a box in the freezer still freezes);
- recipes are local to owned cells;
- view gates read only `L`/`G`;
- rooms that hold identified things remain FIFO/LIFO cells. An unordered cell that keeps identities is deferred: it needs a keyed-exit rule.

## 5. Backwards compatibility and cost summary

- **New syntax.** `V 5` adds three things: the `^id` cell suffix, `R` lines, and extra `K` gate tokens. None of them is valid V4, so every V3 or V4 program parses, runs and writes byte-identically.
- **Writer and executor.** `IsPlainV4` gates writing `V 5`. Phases 4 and 7 do nothing when there are no recipes or view gates, and the carrier checks only touch IDs that appear in `Holds`.
- **Core surface.** One new file, `VesselV5Types.cs`, holds the records, kinds and limits. The rest is additive edits to:
  - `VesselModel` (parse);
  - `VesselText` (write);
  - `VesselRuntime` (`Gather`, `PathSide` selector);
  - `VesselRuntimeV4` (carrier checks, phase 4, asserts);
  - `VesselEdits` (verbs, effect flags);
  - `VesselPressure` (PreTick snapshot, three new detail lists);
  - `VesselStitch` (rebase `^id`).
- The 21-file Core hash lock is re-cut at V5.
- **Tests:**
  - keep W1–W3 as V4 regressions;
  - add `W1n`/`W2n`/`W3n` native passes;
  - add bridge tests for I-e and the recipe ledger;
  - add relabel and reorient checks with holds and recipes;
  - add a "no exception reachable from data" fuzz over random V5 programs (§9.3).
